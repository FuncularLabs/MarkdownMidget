using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Rendering;
using MarkdownMidget.Source;
using MarkdownMidget.Spelling;
using Xunit;

namespace MarkdownMidget.Tests;

/// <summary>
/// The adapter that lets the rest of the app keep speaking TextBox to an AvalonEdit
/// control. What is worth testing here is precisely the translation: 0-based lines,
/// character indices, control-relative geometry, and the one measured behavioural
/// difference (a hit test below the text). AvalonEdit itself is not under test.
///
/// Anything that reads glyph geometry needs a laid-out control, so those cases show a
/// real window on an STA thread and force a layout pass. The window never reaches a
/// screen and is never activated (<see cref="OffscreenWindow"/>).
/// </summary>
[Collection("WpfSta")]
public class SourceEditorTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(30);

    /// <summary>Run <paramref name="body"/> against a SourceEditor. When
    /// <paramref name="laidOut"/> is set the control is shown in a sized window and a
    /// layout pass is forced first, so visible-line and rect queries have an answer.</summary>
    private static T On<T>(Func<SourceEditor, T> body, string text, bool laidOut, double height = 400)
    {
        var result = default(T)!;
        Exception? error = null;
        var done = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            Window? win = null;
            try
            {
                var ed = new SourceEditor
                {
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 14,
                    Text = text,
                };
                if (laidOut)
                {
                    win = OffscreenWindow.Create(ed, 300, height);
                    win.Show();
                    ed.UpdateLayout();
                    ed.TextArea.TextView.EnsureVisualLines();
                    Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
                }
                result = body(ed);
            }
            catch (Exception ex) { error = ex; }
            finally
            {
                try { win?.Close(); } catch { /* best effort */ }
                done.Set();
            }
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Assert.True(done.Wait(Budget), "SourceEditor harness timed out.");
        if (error is not null) throw error;
        return result;
    }

    // ===== the view switch's selection (F2, round 1: Select then ScrollToLine, the old wiring, leaves this caret out of view both ways) =====

    [Fact]
    public void SelectAndRevealPutsTheCaretAtTheHeadAndScrollsItIntoViewAcrossAndDown()
    {
        var text = "top\n" + new string('x', 3000) + " target";
        var start = text.IndexOf("target", StringComparison.Ordinal);
        var (across, caret, from, length) = On(ed =>
        {
            ed.SelectAndReveal(start + 6, start);   // right to left: the caret at the head, the start
            return (CaretInView(ed), ed.CaretIndex, ed.SelectionStart, ed.SelectionLength);
        }, text, laidOut: true);
        Assert.True(across, "the word far to the right is scrolled into view");
        Assert.Equal((start, start, 6), (caret, from, length));
        var down = On(ed =>
        {
            ed.WordWrap = true;
            ed.SelectAndReveal(start, start + 6);
            return CaretInView(ed);
        }, text, laidOut: true);
        Assert.True(down, "wrapped, the row the word is on is scrolled to, not the line's first row");
    }

    /// <summary>Whether the caret is inside the viewport, to a pixel, once every scroll asked for has been laid out (a ScrollViewer's
    /// waits for layout). Scrolled to the end, the caret's bottom is the viewport's, in sums that differ in their last digits.</summary>
    private static bool CaretInView(SourceEditor ed)
    {
        ed.UpdateLayout();
        var tv = ed.TextArea.TextView;
        var r = ed.TextArea.Caret.CalculateCaretRectangle();
        return r.Left >= tv.HorizontalOffset - 1 && r.Right <= tv.HorizontalOffset + tv.ActualWidth + 1
            && r.Top >= tv.VerticalOffset - 1 && r.Bottom <= tv.VerticalOffset + tv.ActualHeight + 1;
    }

    // ===== 1.1 line / offset mapping =====

    [Fact]
    public void LineAndOffsetRoundTrip()
    {
        var (m0, mMid, mLast, offLine0, offLine2, empty) = On(ed =>
        {
            // "a\nbb\nccc" — lines 0,1,2 start at 0,2,5.
            var line0 = ed.GetLineIndexFromCharacterIndex(0);   // 'a'
            var lineMid = ed.GetLineIndexFromCharacterIndex(3); // inside "bb"
            var lineLast = ed.GetLineIndexFromCharacterIndex(ed.Text.Length); // end
            var startOf0 = ed.GetCharacterIndexFromLineIndex(0);
            var startOf2 = ed.GetCharacterIndexFromLineIndex(2);
            var emptyStart = 0;
            return (line0, lineMid, lineLast, startOf0, startOf2, emptyStart);
        }, "a\nbb\nccc", laidOut: false);

        Assert.Equal(0, m0);
        Assert.Equal(1, mMid);
        Assert.Equal(2, mLast);
        Assert.Equal(0, offLine0);
        Assert.Equal(5, offLine2);
        Assert.Equal(0, empty);
    }

    [Fact]
    public void OutOfRangeMappingReturnsMinusOne()
    {
        var (badChar, badLine, lineCountEmpty) = On(ed =>
            (ed.GetLineIndexFromCharacterIndex(9999),
             ed.GetCharacterIndexFromLineIndex(9999),
             new SourceEditor { Text = "" }.LineCount),
            "hi", laidOut: false);

        Assert.Equal(-1, badChar);
        Assert.Equal(-1, badLine);
        // An empty document is one line in AvalonEdit, never -1 (TextBox's pre-layout
        // answer); the scroll-anchor guard that checked <= 0 simply never trips now.
        Assert.Equal(1, lineCountEmpty);
    }

    // ===== 1.2 visible-line indices are DOCUMENT lines =====

    [Fact]
    public void VisibleLineIndicesAreDocumentLines()
    {
        // 200 short lines in a 400px window: the first visible line is 0 and the last
        // is well before 199, so the window genuinely clipped the document.
        var text = string.Join("\n", System.Linq.Enumerable.Range(0, 200));
        var (first, last, count) = On(ed =>
            (ed.GetFirstVisibleLineIndex(), ed.GetLastVisibleLineIndex(), ed.LineCount),
            text, laidOut: true);

        Assert.Equal(0, first);
        Assert.True(last is > 0 and < 199, $"last visible line {last} should be a clipped document line");
        Assert.Equal(200, count);
    }

    [Fact]
    public void WrapMakesOneLongLineSpanTheViewport()
    {
        // A single very long line, wrapped: it is document line 0 top and bottom, even
        // though it occupies many DISPLAY rows. Proves the methods report document
        // lines, not display rows — the distinction the scroll anchor depends on.
        var longLine = string.Join(" ", System.Linq.Enumerable.Repeat("wordy", 400));
        var (first, last) = On(ed =>
        {
            ed.WordWrap = true;
            ed.UpdateLayout();
            ed.TextArea.TextView.EnsureVisualLines();
            return (ed.GetFirstVisibleLineIndex(), ed.GetLastVisibleLineIndex());
        }, longLine, laidOut: true);

        Assert.Equal(0, first);
        Assert.Equal(0, last);
    }

    // ===== 1.3 the measured behavioural gap =====

    [Fact]
    public void HitTestBelowTextFallsBackToEnd()
    {
        // A point far below the last line: TextBox with snapToText:true returns the
        // end index; AvalonEdit alone returns null. The spell menu needs the index.
        var (snapped, unsnapped, end) = On(ed =>
            (ed.GetCharacterIndexFromPoint(new Point(4, ed.ActualHeight + 500), snapToText: true),
             ed.GetCharacterIndexFromPoint(new Point(4, ed.ActualHeight + 500), snapToText: false),
             ed.Text.Length),
            "one\ntwo\nthree", laidOut: true);

        Assert.Equal(end, snapped);
        Assert.Equal(-1, unsnapped);
    }

    /// <summary>The left quarter of the character at <paramref name="offset"/>, in the
    /// editor's own coordinates, as Mouse.GetPosition(SourceBox) gives the spell menu a
    /// pointer; at the control's <paramref name="y"/> instead, when one is given.</summary>
    private static Point PointOver(SourceEditor ed, int offset, double? y = null)
    {
        var tv = ed.TextArea.TextView;
        var at = tv.GetVisualPosition(new TextViewPosition(ed.Document.GetLocation(offset)), VisualYPosition.LineMiddle) - tv.ScrollOffset;
        var point = tv.TranslatePoint(new Point(at.X + tv.WideSpaceWidth / 4, at.Y), ed);
        return new Point(point.X, y ?? point.Y);
    }

    [Theory]
    [InlineData(0, false, 14, null)]
    [InlineData(12, false, 14, null)]   // MainWindow.xaml's SourceBox: the text view starts 12 in from the control's edges
    [InlineData(12, true, 14, null)]    // View ▸ Line Numbers: the margin moves the text view further right
    [InlineData(12, false, 3, 5.0)]     // in the top padding, above the "l": the first line is nearest, not the end
    public void HitTestOverTextReturnsTheOffsetOfTheCharacterUnderThePoint(double padding, bool lineNumbers, int offset, double? y)
    {
        // The left quarter of a character inside a line, so the snap to the end (23) or a
        // neighbour fails it: the "c" in "second" (14), or the "l" at 3 from the padding
        // above it. The point is in control coordinates, as the spell menu passes it.
        var (inset, idx) = On(ed =>
        {
            (ed.Padding, ed.ShowLineNumbers) = (new Thickness(padding), lineNumbers);
            ed.UpdateLayout();
            return (ed.TextArea.TextView.TranslatePoint(new Point(), ed), ed.GetCharacterIndexFromPoint(PointOver(ed, offset, y), snapToText: true));
        }, "hello world\nsecond line", laidOut: true);
        Assert.Equal(padding, inset.Y);   // the padding and the margin do move the text view
        Assert.True(lineNumbers ? inset.X > padding : inset.X == padding, $"the text view is at {inset}");
        Assert.Equal(offset, idx);
    }

    [Theory]   // SourceBox_ContextMenuOpening's lookup: the pointer's index, then the engine's range there
    [InlineData(10, null, 9, 3)]   // on the "e" of "teh": read without the padding, a line lower and 1.5 characters right, in "wrod"
    [InlineData(1, 5.0, 0, 4)]     // in the top padding above "helo": not the snap to the end, where "wrod" ends
    public void ARightClickOnASquiggledWordInThePaddedSourceViewFindsThatWord(int offset, double? y, int start, int length)
    {
        var hit = On(ed =>
        {
            ed.Padding = new Thickness(12);   // MainWindow.xaml's SourceBox
            ed.UpdateLayout();
            var squiggles = new SquiggleRenderer(ed);
            squiggles.SetRanges([(0, 4), (9, 3), (13, 3), (20, 4)]);   // "helo", "teh", "dgo" and "wrod", as the engine flags them
            return SpellHitTest.RangeAt(squiggles.Ranges, ed.GetCharacterIndexFromPoint(PointOver(ed, offset, y), snapToText: true), ed.Text.Length);
        }, "helo cat\nteh dgo\nxx wrod", laidOut: true);
        Assert.Equal((start, length), hit);
    }

    [Fact]   // scrolled: the padding above and below the text takes the nearest visible line, not line 0 or the end
    public void APointInThePaddingOfAScrolledViewTakesTheNearestVisibleLine()
    {
        var (first, top, last, bottom) = On(ed =>
        {
            ed.Padding = new Thickness(12);
            ed.UpdateLayout();
            ed.ScrollToLine(150);
            ed.UpdateLayout();
            int LineAt(double y) => ed.GetLineIndexFromCharacterIndex(ed.GetCharacterIndexFromPoint(new Point(20, y), snapToText: true));
            return (ed.GetFirstVisibleLineIndex(), LineAt(5), ed.GetLastVisibleLineIndex(), LineAt(ed.ActualHeight - 5));
        }, string.Join("\n", System.Linq.Enumerable.Range(0, 300).Select(i => "word" + i)), laidOut: true);
        Assert.True(first > 0, $"the view did not scroll: first visible line {first}");
        Assert.Equal((first, last), (top, bottom));
    }

    [Fact]   // scrolled sideways, word wrap off: the horizontal scroll offset counts as the vertical one does
    public void HitTestInAViewScrolledSidewaysReturnsTheOffsetUnderThePoint()
    {
        var (scrolled, idx) = On(ed =>
        {
            (ed.Padding, ed.WordWrap) = (new Thickness(12), false);
            ed.UpdateLayout();
            ed.ScrollToHorizontalOffset(500);
            ed.UpdateLayout();
            return (ed.TextArea.TextView.ScrollOffset.X, ed.GetCharacterIndexFromPoint(PointOver(ed, 80), snapToText: true));
        }, new string('x', 200), laidOut: true);   // 80 is in view: about 65 to 98 show
        Assert.Equal(500, scrolled);
        Assert.Equal(80, idx);
    }

    [Fact]   // the doc comment's promise: without snapping, a point with no line under it is -1
    public void WithoutSnappingAPointInThePaddingFindsNothing() =>
        Assert.Equal(-1, On(ed =>
        {
            ed.Padding = new Thickness(12);
            ed.UpdateLayout();
            return ed.GetCharacterIndexFromPoint(new Point(40, 5), snapToText: false);   // in the top padding
        }, "hello world\nsecond line", laidOut: true));

    // ===== 1.5 the TextBox property shims =====

    [Fact]
    public void CaretIndexClampsAndRoundTrips()
    {
        var (mid, clampedHigh, clampedLow) = On(ed =>
        {
            ed.CaretIndex = 3;
            var m = ed.CaretIndex;
            ed.CaretIndex = 9999;
            var hi = ed.CaretIndex;
            ed.CaretIndex = -5;
            var lo = ed.CaretIndex;
            return (m, hi, lo);
        }, "abcdef", laidOut: false);

        Assert.Equal(3, mid);
        Assert.Equal(6, clampedHigh);   // clamped to text length
        Assert.Equal(0, clampedLow);
    }

    [Fact]
    public void TextWrappingMapsToWordWrap()
    {
        var (wrapOn, wrapOff) = On(ed =>
        {
            ed.TextWrapping = TextWrapping.Wrap;
            var on = (ed.WordWrap, ed.TextWrapping);
            ed.TextWrapping = TextWrapping.NoWrap;
            var off = (ed.WordWrap, ed.TextWrapping);
            return (on, off);
        }, "x", laidOut: false);

        Assert.True(wrapOn.WordWrap);
        Assert.Equal(TextWrapping.Wrap, wrapOn.TextWrapping);
        Assert.False(wrapOff.WordWrap);
        Assert.Equal(TextWrapping.NoWrap, wrapOff.TextWrapping);
    }

    [Fact]
    public void CaretBrushRoundTrips()
    {
        var brush = On(ed =>
        {
            ed.CaretBrush = Brushes.Red;
            return ed.CaretBrush;
        }, "x", laidOut: false);
        Assert.Equal(Brushes.Red, brush);
    }

    // ===== 1.8 (partial) the edit event carries real offsets =====

    [Fact]
    public void TextEditedReportsOffsetInsertionAndRemoval()
    {
        var events = On(ed =>
        {
            var seen = new System.Collections.Generic.List<(int off, int add, int rem)>();
            ed.TextEdited += (o, a, r) => seen.Add((o, a, r));
            ed.Document.Insert(2, "XY");           // insert 2 at offset 2
            ed.Document.Remove(0, 1);              // remove 1 at offset 0
            return seen;
        }, "abcdef", laidOut: false);

        Assert.Equal((2, 2, 0), events[0]);
        Assert.Equal((0, 0, 1), events[1]);
    }

    [Fact]
    public void GetLineTextReturnsTheLineWithoutTerminator()
    {
        var (l0, l1, outOfRange) = On(ed =>
            (ed.GetLineText(0), ed.GetLineText(1), ed.GetLineText(99)),
            "first\nsecond", laidOut: false);

        Assert.Equal("first", l0);
        Assert.Equal("second", l1);
        Assert.Equal("", outOfRange);
    }

    // ===== 2. pasting a picture (#7) =====
    //
    // AvalonEdit's paste is text-only, so an image on the clipboard used to insert
    // nothing. The editor's TryPasteImage is the seam: it takes an IDataObject, so
    // these build one in memory and never touch the real clipboard. The last case
    // drives the actual Paste command through the injected clipboard read, which is
    // what proves the command is enabled at all for an image-only clipboard —
    // AvalonEdit's own CanPaste says no to anything without text.

    private const string PngPrefix = "![](data:image/png;base64,";

    /// <summary>A 2×2 opaque bitmap: the smallest thing the PNG encoder will take.
    /// Built on the calling (STA) thread, as a DispatcherObject must be.</summary>
    private static BitmapSource TinyBitmap()
    {
        var wb = new WriteableBitmap(2, 2, 96, 96, PixelFormats.Bgra32, null);
        var pixels = new byte[16];
        for (var i = 0; i < pixels.Length; i += 4) { pixels[i] = 0x10; pixels[i + 1] = 0x80; pixels[i + 2] = 0xF0; pixels[i + 3] = 0xFF; }
        wb.WritePixels(new Int32Rect(0, 0, 2, 2), pixels, 8, 0);
        return wb;
    }

    /// <summary>A data object carrying only an image — what a screenshot leaves on
    /// the clipboard.</summary>
    private static DataObject ImageOnly()
    {
        var d = new DataObject();
        d.SetImage(TinyBitmap());
        return d;
    }

    [Fact]
    public void ImagePasteInsertsDataUri()
    {
        var (handled, after, caret, restored) = On(ed =>
        {
            ed.Select(4, 3);                                  // "def"
            var h = ed.TryPasteImage(ImageOnly());
            var text = ed.Text;
            var c = ed.CaretOffset;
            ed.Undo();
            return (h, text, c, ed.Text);
        }, "abc def", laidOut: false);

        Assert.True(handled);
        Assert.StartsWith("abc " + PngPrefix, after, StringComparison.CurrentCulture);
        Assert.EndsWith(")", after, StringComparison.CurrentCulture);
        Assert.DoesNotContain("def", after, StringComparison.CurrentCulture);                 // the selection was replaced
        // The payload is a real PNG, not the bitmap's bytes: check the signature.
        var payload = Convert.FromBase64String(after[("abc " + PngPrefix).Length..^1]);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, payload[..4]);
        Assert.Equal(after.Length, caret);                   // caret after the picture, like a text paste
        Assert.Equal("abc def", restored);                   // ONE undo takes the whole paste back
    }

    [Fact]
    public void TextPasteIsUntouched()
    {
        var (textOnly, textAndImage, after) = On(ed =>
        {
            var text = new DataObject(DataFormats.UnicodeText, "plain");
            var both = ImageOnly();
            both.SetText("caption");                          // a browser copy: picture AND text
            return (ed.TryPasteImage(text), ed.TryPasteImage(both), ed.Text);
        }, "abc", laidOut: false);

        Assert.False(textOnly);
        Assert.False(textAndImage);
        Assert.Equal("abc", after);
    }

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    public void ShouldHandleOnlyAnImageWithoutText(bool hasText, bool hasImage, bool expected) =>
        Assert.Equal(expected, ImagePaste.ShouldHandle(hasText, hasImage));

    [Fact]
    public void MarkdownForIsTheSameShapeAsInsertPicture()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var md = ImagePaste.MarkdownFor(png);

        // Insert ▸ Picture builds its fragment through the same helper; a pasted
        // image is that fragment with no name to put in the alt text...
        Assert.Equal(ImageMarkdown.Fragment("", "image/png", png), md);
        // ...and the helper's shape is the one documents have always carried.
        Assert.Equal($"![](data:image/png;base64,{Convert.ToBase64String(png)})", md);
    }

    [Fact]
    public void EncodePngProducesAPng()
    {
        var bytes = On(_ => ImagePaste.EncodePng(TinyBitmap()), "", laidOut: false);
        Assert.True(bytes.Length > 8, "an encoded PNG has a signature and chunks");
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, bytes[..4]);
    }

    [Fact]
    public void ReadOnlyIgnoresImagePaste()
    {
        var (handled, after) = On(ed =>
        {
            ed.IsReadOnly = true;
            return (ed.TryPasteImage(ImageOnly()), ed.Text);
        }, "abc", laidOut: false);

        Assert.False(handled);
        Assert.Equal("abc", after);
    }

    [Fact]
    public void PasteCommandRoutesAnImageIntoTheEditor()
    {
        // The real route: TextEditor.Paste() executes the Paste command against the
        // TextArea (no CanExecute first - the menu route runs straight to Executed,
        // which tunnels down through the editor on its way there). This test proves
        // the PreviewExecuted hook; the PreviewCanExecute hook, which only the key
        // gestures consult, is PasteCommandIsEnabledForAnImageOnlyClipboard's job.
        // Laid out, so the TextArea sits inside the editor's template as it does in
        // the app. Only the clipboard read is substituted.
        var after = On(ed =>
        {
            ed.ClipboardSource = () => ImageOnly();
            ed.CaretOffset = 3;
            ed.Paste();
            return ed.Text;
        }, "abc", laidOut: true);

        Assert.StartsWith("abc" + PngPrefix, after, StringComparison.CurrentCulture);
        Assert.EndsWith(")", after, StringComparison.CurrentCulture);
    }

    [Fact]
    public void PasteCommandIsEnabledForAnImageOnlyClipboard()
    {
        // AvalonEdit enables Paste only when the clipboard has text, so this is the
        // assertion that the editor's own CanExecute hook is wired and load-bearing.
        // Asked of the editor (not the TextArea), the route never reaches AvalonEdit's
        // binding, which keeps the answer independent of the real clipboard — so
        // the text-only case must come back false from OUR hook declining, too.
        var (image, text) = On(ed =>
        {
            ed.ClipboardSource = () => ImageOnly();
            var forImage = ApplicationCommands.Paste.CanExecute(null, ed);
            ed.ClipboardSource = () => new DataObject(DataFormats.UnicodeText, "plain");
            var forText = ApplicationCommands.Paste.CanExecute(null, ed);
            return (forImage, forText);
        }, "abc", laidOut: false);

        Assert.True(image);
        Assert.False(text);
    }

    // ----- the clipboard's real shapes (#7, found dogfooding) -----
    //
    // Every paste above uses a Bgra32 bitmap with full alpha, which is not what a
    // screenshot is. A Windows screenshot tool leaves a 32-bit DIB whose fourth
    // byte is padding and always 0; WPF reads it back as an InteropBitmap in Bgra32
    // and takes that byte as alpha, so the PNG encoded from it was transparent on
    // every pixel and the document showed an empty frame. Other programs (Chrome,
    // Office) offer a registered "PNG" format as well. ClipboardFixtures builds
    // those shapes in memory. Nothing here reads or writes the real clipboard: the
    // one case driven through ed.Paste() is one the editor's own hook takes both
    // before and after this fix, so AvalonEdit's text paste, which does read the
    // real clipboard, is never reached; every other case calls TryPasteImage or
    // asks CanExecute of the editor, neither of which reaches it.

    /// <summary>BGRA bytes for a small picture: every pixel a different colour, none
    /// of them black, and its fourth byte whatever <paramref name="alpha"/> says for
    /// its index.</summary>
    private static byte[] Bgra(int pixels, Func<int, byte> alpha)
    {
        var bytes = new byte[pixels * 4];
        for (var i = 0; i < pixels; i++)
        {
            bytes[i * 4] = (byte)(0x10 + 0x20 * i);
            bytes[i * 4 + 1] = (byte)(0xF0 - 0x10 * i);
            bytes[i * 4 + 2] = (byte)(0x40 + 0x08 * i);
            bytes[i * 4 + 3] = alpha(i);
        }
        return bytes;
    }

    /// <summary>The picture a paste put in the text, as bytes. The text must be
    /// <paramref name="before"/> and then one image fragment, nothing after it.</summary>
    private static byte[] PastedBytes(string text, string before)
    {
        Assert.StartsWith(before + PngPrefix, text, StringComparison.CurrentCulture);
        Assert.EndsWith(")", text, StringComparison.CurrentCulture);
        return Convert.FromBase64String(text[(before + PngPrefix).Length..^1]);
    }

    /// <summary>A PNG's pixels as Bgra32, read back by WPF's own PNG decoder, which
    /// also proves the bytes are a PNG at all.</summary>
    private static byte[] DecodeToBgra(byte[] png)
    {
        var frame = new PngBitmapDecoder(new MemoryStream(png), BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad).Frames[0];
        var bgra = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[bgra.PixelWidth * bgra.PixelHeight * 4];
        bgra.CopyPixels(pixels, bgra.PixelWidth * 4, 0);
        return pixels;
    }

    /// <summary>A real PNG that neither re-encoding path could reproduce byte for
    /// byte: interlaced, which WPF's encoder never is unless asked, and of a picture
    /// no bitmap in these tests shows.</summary>
    private static byte[] InterlacedPng()
    {
        var encoder = new PngBitmapEncoder { Interlace = PngInterlaceOption.On };
        encoder.Frames.Add(BitmapFrame.Create(
            BitmapSource.Create(3, 1, 96, 96, PixelFormats.Bgra32, null, Bgra(3, _ => 0xFF), 12)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    [Fact]
    public void PastedScreenshotKeepsItsColoursAndIsOpaque()
    {
        // The dogfood defect, through the real Paste command: a screenshot-shaped
        // bitmap (alpha 0 on every pixel, colour on every pixel) must paste as the
        // same colours, opaque.
        var shot = Bgra(6, _ => 0x00);
        var (type, format, pasted) = On(ed =>
        {
            var image = ClipboardFixtures.Dib(3, 2, shot);
            var data = new DataObject();
            data.SetImage(image);
            ed.ClipboardSource = () => data;
            ed.CaretOffset = 3;
            ed.Paste();
            return (image.GetType().Name, image.Format, DecodeToBgra(PastedBytes(ed.Text, "abc")));
        }, "abc", laidOut: true);

        Assert.Equal("InteropBitmap", type);           // the fixture has the clipboard's shape,
        Assert.Equal(PixelFormats.Bgra32, format);     // padding byte read as alpha and all
        var opaque = (byte[])shot.Clone();
        for (var i = 3; i < opaque.Length; i += 4) opaque[i] = 0xFF;
        Assert.Equal(opaque, pasted);
    }

    /// <summary>Paste <paramref name="bgra"/>, a 3×2 picture, the way a screenshot
    /// arrives (a 32-bit DIB that WPF reads back), and return the pasted PNG's
    /// pixels.</summary>
    private static byte[] PasteDib(byte[] bgra) => On(ed =>
    {
        var data = new DataObject();
        data.SetImage(ClipboardFixtures.Dib(3, 2, bgra));
        Assert.True(ed.TryPasteImage(data));
        return DecodeToBgra(PastedBytes(ed.Text, ""));
    }, "", laidOut: false);

    /// <summary><paramref name="bgra"/> with full alpha on every pixel and the colour
    /// untouched: what a picture made opaque decodes to.</summary>
    private static byte[] Opaque(byte[] bgra)
    {
        var opaque = (byte[])bgra.Clone();
        for (var i = 3; i < opaque.Length; i += 4) opaque[i] = 0xFF;
        return opaque;
    }

    /// <summary>Pixels the same but for rounding: every alpha byte exactly, every colour
    /// byte within 1.</summary>
    private static void AssertWithinOne(byte[] expected, byte[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var close = i % 4 == 3 ? expected[i] == actual[i] : Math.Abs(expected[i] - actual[i]) <= 1;
            Assert.True(close,
                $"byte {i} (pixel {i / 4}, {"BGRA"[i % 4]}): expected {expected[i]}, got {actual[i]}\n" +
                $"expected [{string.Join(", ", expected)}]\ngot      [{string.Join(", ", actual)}]");
        }
    }

    /// <summary>The straight colours that premultiplied BGRA bytes stand for: each
    /// colour byte times 255 over its alpha, rounded, and black where the alpha is
    /// 0.</summary>
    private static byte[] Unpremultiplied(byte[] pbgra)
    {
        var straight = (byte[])pbgra.Clone();
        for (var i = 0; i < straight.Length; i += 4)
        {
            var alpha = pbgra[i + 3];
            for (var c = 0; c < 3; c++)
                straight[i + c] = alpha == 0 ? (byte)0 : (byte)Math.Round(pbgra[i + c] * 255.0 / alpha);
        }
        return straight;
    }

    /// <summary>A 3×2 picture with real transparency: every colour byte at or below its
    /// pixel's alpha, alpha from 0 to 255, transparent pixels black, and several colour
    /// bytes equal to their alpha, where "above" and "at or above" part company.</summary>
    private static readonly byte[] RealTransparency =
    [
        60, 40, 20, 128,          0x10, 0x40, 0x20, 0x40,   0x80, 0x00, 0x7F, 0x80,
        0x30, 0xC0, 0x60, 0xC0,   0xFF, 0x80, 0x10, 0xFF,   0x00, 0x00, 0x00, 0x00,
    ];

    [Fact]
    public void PastedPictureWithRealTransparencyKeepsItsAlphaAndGetsChromiumsColours()
    {
        // Real alpha survives exactly, and the colour is read as premultiplied, which
        // is how Chromium's clipboard code reads a 32-bit DIB, so the two views paste
        // the same picture: 60,40,20 at alpha 128 stands for about 120,80,40 at alpha
        // 128. WPF labels the DIB Bgra32, straight alpha, and encoding the bytes under
        // that label would paste 60,40,20, a picture half as bright as the formatted
        // view's. Colour within 1, for rounding.
        var pasted = PasteDib(RealTransparency);

        AssertWithinOne([120, 80, 40, 128], pasted[..4]);
        AssertWithinOne(Unpremultiplied(RealTransparency), pasted);
    }

    [Fact]
    public void PastedOpaquePictureIsByteForByteTheSame()
    {
        // Full alpha: straight and premultiplied are the same bytes, so reading a kept
        // Bgra32 bitmap as premultiplied must not move a single colour. Every byte value
        // appears in every colour channel, 0 and 255 included.
        var picture = new byte[16 * 16 * 4];
        for (var i = 0; i < 256; i++)
        {
            picture[i * 4] = (byte)i;
            picture[i * 4 + 1] = (byte)(255 - i);
            picture[i * 4 + 2] = (byte)(i * 7);
            picture[i * 4 + 3] = 0xFF;
        }
        var pasted = On(ed =>
        {
            var data = new DataObject();
            data.SetImage(ClipboardFixtures.Dib(16, 16, picture));
            Assert.True(ed.TryPasteImage(data));
            return DecodeToBgra(PastedBytes(ed.Text, ""));
        }, "", laidOut: false);

        Assert.Equal(picture, pasted);
    }

    [Fact]
    public void Pbgra32WithTheSameBytesEncodesToTheSamePicture()
    {
        // The bytes above labelled Pbgra32, which ForEncoding leaves as they are: the
        // encoder un-premultiplies them, and the Bgra32 paste of the same bytes must
        // come out exactly the same, since it is read as premultiplied too.
        var pasted = PasteDib(RealTransparency);
        var encoded = On(_ => DecodeToBgra(ImagePaste.EncodePng(
            BitmapSource.Create(3, 2, 96, 96, PixelFormats.Pbgra32, null, RealTransparency, 12))),
            "", laidOut: false);

        AssertWithinOne(Unpremultiplied(RealTransparency), encoded);
        Assert.Equal(encoded, pasted);
    }

    [Fact]
    public void PastedScreenshotWithAStrayAlphaByteIsOpaque()
    {
        // A screenshot whose padding byte is 0 on every pixel but one, which holds 1.
        // One stray byte is not transparency: Chromium makes the picture opaque (colour
        // above an alpha of 0 shows the fourth byte is not alpha), so the source view
        // must too, or the formatted view shows the screenshot and this one a blank.
        var shot = Bgra(6, i => i == 5 ? (byte)0x01 : (byte)0x00);
        Assert.Equal(Opaque(shot), PasteDib(shot));
    }

    [Fact]
    public void PastedOnePixelScreenshotIsOpaque()
    {
        // A screenshot one pixel big, its colour above the padding byte's 0. The only
        // pixel there is proves the fourth byte is not alpha, so the answer depends on
        // the scan judging the first pixel; skip it and this pastes blank, #7 again.
        byte[] shot = [10, 20, 30, 0];
        var pasted = On(ed =>
        {
            var data = new DataObject();
            data.SetImage(ClipboardFixtures.Dib(1, 1, shot));
            Assert.True(ed.TryPasteImage(data));
            return DecodeToBgra(PastedBytes(ed.Text, ""));
        }, "", laidOut: false);

        Assert.Equal(new byte[] { 10, 20, 30, 0xFF }, pasted);
    }

    [Fact]
    public void PastedPictureBlackAndTransparentEverywhereStaysTransparent()
    {
        // Black and alpha 0 on every pixel: no colour is above its alpha, so Chromium
        // keeps the transparency (its own comment names this as the case its test gets
        // wrong), and the source view does the same, so both views paste the same
        // picture rather than one of them showing a black box.
        var black = new byte[6 * 4];
        Assert.Equal(black, PasteDib(black));
    }

    [Fact]
    public void PastedStraightAlphaPictureWithColourAboveItsAlphaIsFlattened()
    {
        // A straight-alpha picture at half opacity, its colour well above its alpha.
        // WPF labels it Bgra32, straight alpha, but the clipboard route cannot tell
        // straight from premultiplied (a 32-bit DIB carries no flag saying which), and
        // Chromium reads the bytes as premultiplied, finds colour above alpha, and makes
        // the picture opaque. I2 asks for the formatted view's result, so this view
        // flattens it too, the colour kept exactly, rather than keep a transparency the
        // other view throws away.
        var halfOpaque = Bgra(6, _ => 0x80);
        Assert.Equal(Opaque(halfOpaque), PasteDib(halfOpaque));
    }

    [Theory]
    [InlineData(true)]    // a MemoryStream: what WPF hands over for a registered format read through OLE
    [InlineData(false)]   // a byte[]: what arrives when the data object holding the PNG kept it as one
    public void ClipboardPngGoesInByteForByte(bool asStream)
    {
        // Chrome, Office and others offer a registered "PNG" format beside the
        // bitmap: the picture as its owner encoded it. Those bytes go in untouched.
        // The bitmap alongside is a different picture, so a fallback to it shows.
        var (png, text) = On(ed =>
        {
            var bytes = InterlacedPng();
            var data = new DataObject();
            data.SetImage(TinyBitmap());
            data.SetData("PNG", asStream ? new MemoryStream(bytes) : (object)bytes);
            Assert.True(ed.TryPasteImage(data));
            return (bytes, ed.Text);
        }, "", laidOut: false);

        Assert.Equal(png, PastedBytes(text, ""));
    }

    [Fact]
    public void ClipboardPngReadThroughOleArrivesAsAStreamAndGoesInAsIs()
    {
        // The route another program's PNG takes: WPF's OLE converter fetches the
        // format into an HGLOBAL and hands it back as a MemoryStream. ComOnly sends
        // an in-memory data object that way. PNG only, no bitmap: the registered
        // format is a picture on its own.
        var (arrived, png, text) = On(ed =>
        {
            var bytes = InterlacedPng();
            var owner = new DataObject();
            owner.SetData("PNG", new MemoryStream(bytes));
            var data = new DataObject(new ClipboardFixtures.ComOnly(owner));
            var type = data.GetData("PNG")?.GetType();
            Assert.True(ed.TryPasteImage(data));
            return (type, bytes, ed.Text);
        }, "", laidOut: false);

        Assert.Equal(typeof(MemoryStream), arrived);
        Assert.Equal(png, PastedBytes(text, ""));
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 })]  // a JPEG under the PNG name
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00 })]  // CR LF turned to LF: what the signature exists to catch
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A })]                    // seven of the eight signature bytes
    [InlineData(new byte[0])]                                                                   // nothing at all
    public void ClipboardPngWithoutTheSignatureFallsBackToTheBitmap(byte[] notPng)
    {
        var picture = Bgra(6, _ => 0xFF);
        var pasted = On(ed =>
        {
            var data = new DataObject();
            data.SetImage(ClipboardFixtures.Dib(3, 2, picture));
            data.SetData("PNG", new MemoryStream(notPng));
            Assert.True(ed.TryPasteImage(data));
            return DecodeToBgra(PastedBytes(ed.Text, ""));
        }, "", laidOut: false);

        Assert.Equal(picture, pasted);
    }

    [Fact]
    public void PngOnlyClipboardIsAPicture()
    {
        // No Bitmap, only the registered PNG. The Paste command must be enabled for
        // it (Ctrl+V and Shift+Insert ask first), and the paste must insert it.
        var (enabled, png, text) = On(ed =>
        {
            var bytes = InterlacedPng();
            ed.ClipboardSource = () => new DataObject("PNG", new MemoryStream(bytes));
            var canPaste = ApplicationCommands.Paste.CanExecute(null, ed);
            ed.CaretOffset = 3;
            var handled = ed.TryPasteImage(ed.ClipboardSource()!);
            return (canPaste, bytes, handled ? ed.Text : "(not handled) " + ed.Text);
        }, "abc", laidOut: false);

        Assert.True(enabled);
        Assert.Equal(png, PastedBytes(text, "abc"));
    }

    [Fact]
    public void TextStillWinsOverAClipboardPng()
    {
        var (handled, enabled, text) = On(ed =>
        {
            var data = new DataObject("PNG", new MemoryStream(InterlacedPng()));
            data.SetText("caption");
            ed.ClipboardSource = () => data;
            return (ed.TryPasteImage(data), ApplicationCommands.Paste.CanExecute(null, ed), ed.Text);
        }, "abc", laidOut: false);

        Assert.False(handled);
        Assert.False(enabled);         // our hook declines, leaving the paste to AvalonEdit's text path
        Assert.Equal("abc", text);
    }

    [Fact]
    public void PngOnlyClipboardWithoutTheSignatureIsNotPasted()
    {
        // Nothing usable and no bitmap to fall back to: the paste is declined and the
        // text left alone, rather than a broken picture going in.
        var (handled, text) = On(ed =>
            (ed.TryPasteImage(new DataObject("PNG", new MemoryStream([0xFF, 0xD8, 0xFF, 0xE0]))), ed.Text),
            "abc", laidOut: false);

        Assert.False(handled);
        Assert.Equal("abc", text);
    }

    // ===== the picture ceiling on a pasted picture =====
    //
    // The ceiling the drop, Insert ▸ Picture and the formatted view's paste already
    // apply (PictureLimit) reaches this route too. It is measured on the PNG that
    // would actually go in — the clipboard's own when it offers one, otherwise the
    // one encoded from the bitmap — so both paths are held to it. This editor has no
    // status bar, so a refusal is raised as PictureRefused and the window says it.

    [Fact]
    public void APastedPicturePastTheCeilingIsRefusedAndNothingGoesIn()
    {
        var (handled, text, notices) = On(ed =>
        {
            var seen = new System.Collections.Generic.List<string>();
            ed.PictureRefused += seen.Add;
            ed.PictureCeiling = 16;                        // under any PNG there is
            var h = ed.TryPasteImage(ImageOnly());
            return (h, ed.Text, seen);
        }, "abc", laidOut: false);

        // Handled, and nothing inserted: the paste is ours and it goes nowhere.
        // Returning false would hand it back to AvalonEdit, which pastes the
        // clipboard's TEXT — and a picture-only clipboard has none, so a refusal
        // would land as silence.
        Assert.True(handled);
        Assert.Equal("abc", text);
        Assert.Equal(PictureLimit.Notice(null, ceiling: 16), Assert.Single(notices));
    }

    [Fact]
    public void AClipboardPngPastTheCeilingIsRefusedOnItsOwnBytes()
    {
        // The pass-through path: the clipboard's own PNG goes into the document
        // untouched, so the ceiling is measured on those bytes and not on some
        // re-encoding of them.
        var (handled, text, notices, ceiling) = On(ed =>
        {
            var bytes = InterlacedPng();
            var seen = new System.Collections.Generic.List<string>();
            ed.PictureRefused += seen.Add;
            ed.PictureCeiling = bytes.LongLength - 1;      // one byte under what arrived
            var h = ed.TryPasteImage(new DataObject("PNG", new MemoryStream(bytes)));
            return (h, ed.Text, seen, ed.PictureCeiling);
        }, "abc", laidOut: false);

        Assert.True(handled);
        Assert.Equal("abc", text);
        Assert.Equal(PictureLimit.Notice(null, ceiling), Assert.Single(notices));
    }

    [Fact]
    public void ExactlyAtTheCeilingThePastedPictureGoesIn()
    {
        // The boundary, on bytes that cannot drift: the clipboard's PNG is inserted
        // as it is, so "exactly the ceiling" is exactly its own length.
        var (text, png, notices) = On(ed =>
        {
            var bytes = InterlacedPng();
            var seen = new System.Collections.Generic.List<string>();
            ed.PictureRefused += seen.Add;
            ed.PictureCeiling = bytes.LongLength;
            ed.TryPasteImage(new DataObject("PNG", new MemoryStream(bytes)));
            return (ed.Text, bytes, seen);
        }, "", laidOut: false);

        Assert.Equal(png, PastedBytes(text, ""));
        Assert.Empty(notices);
    }

    [Fact]
    public void TheCeilingThisEditorRunsWithIsTheSharedOne()
    {
        // Nothing in the app sets PictureCeiling: it is the ceiling every other route
        // applies, and only a test lowers it.
        Assert.Equal(PictureLimit.MaxBytes, On(ed => ed.PictureCeiling, "abc", laidOut: false));
    }

    [Fact]
    public void ThePasteCommandRefusesAPicturePastTheCeilingToo()
    {
        // The route a user takes (Ctrl+V, Edit ▸ Paste), not only the seam: the
        // command runs, nothing goes in, and the notice is raised once.
        var (text, notices) = On(ed =>
        {
            var seen = new System.Collections.Generic.List<string>();
            ed.PictureRefused += seen.Add;
            ed.PictureCeiling = 16;
            ed.ClipboardSource = () => ImageOnly();
            ed.CaretOffset = 3;
            ed.Paste();
            return (ed.Text, seen);
        }, "abc", laidOut: true);

        Assert.Equal("abc", text);
        Assert.Equal(PictureLimit.Notice(null, ceiling: 16), Assert.Single(notices));
    }

    [Fact]
    public void TheWindowShowsWhatThisEditorRefuses()
    {
        // The editor has no status bar; the window subscribes. Nothing else would
        // notice if that line went, so it is pinned in the method that wires the
        // source view — a scan, because MainWindow needs a real window.
        var body = RepoSources.MethodBody(
            RepoSources.Read("src", "MarkdownMidget", "MainWindow.Spell.cs"),
            "private void InitSource()");
        Assert.Contains("SourceBox.PictureRefused += FlashStatus", body, StringComparison.Ordinal);
    }

    [Fact]
    public void AFailingClipboardPngReadThroughOleFallsBackToTheBitmap()
    {
        // The real route: another program's data reaches the editor as a WPF
        // DataObject over that program's OLE data object. When the "PNG" it
        // advertises fails to render (CLIPBRD_E_BAD_DATA here, as the clipboard
        // reports it), WPF's OLE converter returns null rather than throwing, and the
        // paste falls back through UsablePng(null) to the bitmap, which comes over the
        // same route.
        var picture = Bgra(6, _ => 0xFF);
        var (advertised, read, pasted) = On(ed =>
        {
            var owner = new DataObject();
            owner.SetImage(ClipboardFixtures.Dib(3, 2, picture));
            owner.SetData("PNG", new MemoryStream(InterlacedPng()));
            var data = new DataObject(new ClipboardFixtures.ComOnly(owner, failing: "PNG"));
            var present = data.GetDataPresent("PNG");
            var png = data.GetData("PNG");
            Assert.True(ed.TryPasteImage(data));
            return (present, png, DecodeToBgra(PastedBytes(ed.Text, "")));
        }, "", laidOut: false);

        Assert.True(advertised);          // the PNG is on offer...
        Assert.Null(read);                // ...its read fails, and WPF hands back null, not an exception
        Assert.Equal(picture, pasted);    // ...so the bitmap pasted
    }

    [Fact]
    public void APngReadThatThrowsFallsBackToTheBitmap()
    {
        // A data object that throws from its own GetData for the PNG, which the real
        // route does not do (see the test above): ReadPng's catch is the second line
        // of defence, and the bitmap must still paste.
        var picture = Bgra(6, _ => 0xFF);
        var pasted = On(ed =>
        {
            var inner = new DataObject();
            inner.SetImage(ClipboardFixtures.Dib(3, 2, picture));
            inner.SetData("PNG", new MemoryStream(InterlacedPng()));
            Assert.True(ed.TryPasteImage(new ClipboardFixtures.PngReadFails(inner)));
            return DecodeToBgra(PastedBytes(ed.Text, ""));
        }, "", laidOut: false);

        Assert.Equal(picture, pasted);
    }

    [Fact]
    public void TheSameClipboardPngPastesTwice()
    {
        // A second paste of the same data must insert the same picture: reading the
        // stream the first time does not use it up.
        var (png, text) = On(ed =>
        {
            var bytes = InterlacedPng();
            var data = new DataObject("PNG", new MemoryStream(bytes));
            Assert.True(ed.TryPasteImage(data));
            Assert.True(ed.TryPasteImage(data));
            return (bytes, ed.Text);
        }, "", laidOut: false);

        var once = ImagePaste.MarkdownFor(png);
        Assert.Equal(once + once, text);
    }

    // ----- ImagePaste's alpha rule and PNG pass-through, on their own -----

    /// <summary>Where each WPF format with an alpha channel keeps it: bytes a pixel,
    /// the alpha's byte offset within the pixel, and its width in bytes. In all six
    /// the three colour channels come first, each as wide as the alpha. The table is
    /// checked against WPF itself by <see cref="AlphaSitsWhereTheseTestsSayItDoes"/>.</summary>
    private static (PixelFormat Format, int PixelBytes, int Offset, int Width) AlphaFormat(string name) => name switch
    {
        "Bgra32" => (PixelFormats.Bgra32, 4, 3, 1),
        "Pbgra32" => (PixelFormats.Pbgra32, 4, 3, 1),
        "Rgba64" => (PixelFormats.Rgba64, 8, 6, 2),
        "Prgba64" => (PixelFormats.Prgba64, 8, 6, 2),
        "Rgba128Float" => (PixelFormats.Rgba128Float, 16, 12, 4),
        "Prgba128Float" => (PixelFormats.Prgba128Float, 16, 12, 4),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    /// <summary>Four pixels in one of the alpha formats: colour channels non-zero and
    /// different on every pixel (real floats in the float formats), the alpha slot
    /// holding the low bytes of <paramref name="alphaBits"/>(pixel), little-endian.</summary>
    private static byte[] AlphaPixels(string name, Func<int, uint> alphaBits)
    {
        var (_, size, offset, width) = AlphaFormat(name);
        var bytes = new byte[4 * size];
        for (var p = 0; p < 4; p++)
        {
            var pixel = bytes.AsSpan(p * size, size);
            for (var c = 0; c < 3; c++)
            {
                var channel = pixel.Slice(c * width, width);
                switch (width)
                {
                    case 1: channel[0] = (byte)(0x10 + 0x20 * p + 0x08 * c); break;
                    case 2: BinaryPrimitives.WriteUInt16LittleEndian(channel, (ushort)(0x1000 + 0x2000 * p + 0x0300 * c)); break;
                    default: BinaryPrimitives.WriteSingleLittleEndian(channel, 0.1f + 0.2f * p + 0.03f * c); break;
                }
            }
            var a = alphaBits(p);
            for (var b = 0; b < width; b++) pixel[offset + b] = (byte)(a >> (8 * b));
        }
        return bytes;
    }

    /// <summary>Full alpha's bits in a format's alpha slot.</summary>
    private static uint FullAlpha(int width) => width switch
    {
        1 => 0xFFu,
        2 => 0xFFFFu,
        _ => BitConverter.SingleToUInt32Bits(1f),
    };

    [Theory]
    [InlineData("Bgra32")]
    [InlineData("Pbgra32")]
    [InlineData("Rgba64")]
    [InlineData("Prgba64")]
    [InlineData("Rgba128Float")]
    [InlineData("Prgba128Float")]
    public void AlphaSitsWhereTheseTestsSayItDoes(string name)
    {
        // WPF converts a pixel whose alpha is 0x80; the slot the table names must hold
        // that alpha. The colours (0x10, 0xF0, 0x40) cannot land on 0x80/255 in any of
        // these formats, premultiplied or linear, so the slot is not found by chance.
        var (format, size, offset, width) = AlphaFormat(name);
        var pixel = On(_ =>
        {
            var one = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 0x10, 0xF0, 0x40, 0x80 }, 4);
            var bytes = new byte[size];
            new FormatConvertedBitmap(one, format, null, 0).CopyPixels(bytes, size, 0);
            return bytes;
        }, "", laidOut: false);

        var slot = pixel.AsSpan(offset, width);
        var alpha = width switch
        {
            1 => slot[0] / 255.0,
            2 => BinaryPrimitives.ReadUInt16LittleEndian(slot) / 65535.0,
            _ => BinaryPrimitives.ReadSingleLittleEndian(slot),
        };
        Assert.Equal(0x80 / 255.0, alpha, 3);
    }

    private static readonly string[] AlphaFormats = { "Bgra32", "Pbgra32", "Prgba128Float", "Prgba64", "Rgba128Float", "Rgba64" };

    [Fact]
    public void TheSixAlphaFormatsAreEveryWpfFormatThatKeepsAlpha()
    {
        // "Any format with an alpha channel WPF can hand over": every WPF format is
        // tried with a pixel whose alpha is 0x80, there and back, and the formats that
        // keep that alpha must be exactly the six the tests above name and
        // ForEncoding handles. Indexed formats are left out, as the rule leaves them
        // out: whatever alpha they have lives in a palette, not in the pixels.
        var keepsAlpha = On(_ =>
        {
            var one = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 0x10, 0xF0, 0x40, 0x80 }, 4);
            var found = new List<string>();
            foreach (var property in typeof(PixelFormats).GetProperties(
                         System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (property.Name == "Default" || property.Name.StartsWith("Indexed", StringComparison.Ordinal)) continue;
                var format = (PixelFormat)property.GetValue(null)!;
                var back = new FormatConvertedBitmap(new FormatConvertedBitmap(one, format, null, 0), PixelFormats.Bgra32, null, 0);
                var pixel = new byte[4];
                back.CopyPixels(pixel, 4, 0);
                if (pixel[3] != 0xFF) found.Add(property.Name);
            }
            found.Sort(StringComparer.Ordinal);
            return found;
        }, "", laidOut: false);

        Assert.Equal(AlphaFormats, keepsAlpha);
    }

    [Theory]
    [InlineData("Bgra32")]
    [InlineData("Pbgra32")]
    [InlineData("Rgba64")]
    [InlineData("Prgba64")]
    [InlineData("Rgba128Float")]
    [InlineData("Prgba128Float")]
    public void ForEncodingMakesAllZeroAlphaOpaqueAndKeepsTheColour(string name)
    {
        // Alpha zero on every pixel and colour on every pixel: opaque in every format
        // with an alpha channel, the colour channels exactly as they went in, the
        // alpha full, the format unchanged. In Bgra32 and Pbgra32 that is Chromium's
        // test at work (colour above an alpha of 0); in the four wide formats it is
        // the all-zero rule ForEncoding keeps for them.
        var (format, size, _, width) = AlphaFormat(name);
        var source = AlphaPixels(name, _ => 0);
        var (same, outFormat, result) = On(_ =>
        {
            var image = BitmapSource.Create(2, 2, 96, 96, format, null, source, 2 * size);
            var prepared = ImagePaste.ForEncoding(image);
            var bytes = new byte[4 * size];
            prepared.CopyPixels(bytes, 2 * size, 0);
            return (ReferenceEquals(prepared, image), prepared.Format, bytes);
        }, "", laidOut: false);

        Assert.False(same);
        Assert.Equal(format, outFormat);
        Assert.Equal(AlphaPixels(name, _ => FullAlpha(width)), result);
    }

    /// <summary>ForEncoding of a 2×2 bitmap in <paramref name="format"/>, whose pixels
    /// are <paramref name="size"/> bytes each: whether it came back as the same
    /// instance, its format, and its pixels.</summary>
    private static (bool Same, PixelFormat Format, byte[] Pixels) Prepared(PixelFormat format, int size, byte[] pixels) =>
        On(_ =>
        {
            var image = BitmapSource.Create(2, 2, 96, 96, format, null, pixels, 2 * size);
            var prepared = ImagePaste.ForEncoding(image);
            var bytes = new byte[4 * size];
            prepared.CopyPixels(bytes, 2 * size, 0);
            return (ReferenceEquals(prepared, image), prepared.Format, bytes);
        }, "", laidOut: false);

    [Theory]
    [InlineData("Bgra32", 0x01)]
    [InlineData("Bgra32", 0x80)]
    [InlineData("Pbgra32", 0x01)]
    public void ForEncodingMakesAStrayAlphaByteOpaque(string name, byte stray)
    {
        // Bgra32 and Pbgra32 are judged by Chromium's test: colour above an alpha of 0
        // on the first three pixels shows the fourth byte is not alpha, whatever the
        // last pixel's holds. Opaque, the colour kept, the format unchanged.
        var (format, size, _, _) = AlphaFormat(name);
        var (same, outFormat, result) = Prepared(format, size, AlphaPixels(name, p => p == 3 ? stray : 0u));

        Assert.False(same);
        Assert.Equal(format, outFormat);
        Assert.Equal(AlphaPixels(name, _ => 0xFFu), result);
    }

    [Theory]
    [InlineData("Bgra32", 0)]
    [InlineData("Bgra32", 1)]
    [InlineData("Bgra32", 2)]
    [InlineData("Pbgra32", 0)]
    [InlineData("Pbgra32", 1)]
    [InlineData("Pbgra32", 2)]
    public void ForEncodingMakesOpaqueWhenAnyOneColourByteIsAboveItsAlpha(string name, int channel)
    {
        // Blue, green or red: one byte one above its alpha, on the last pixel, after
        // three pixels whose colour never exceeds their alpha (one transparent black,
        // one with every colour byte equal to its alpha). That one byte is enough,
        // whichever channel it is in, and the scan has to reach the last pixel to
        // find it.
        byte[] pixels = [0x00, 0x00, 0x00, 0x00, 0x40, 0x50, 0x60, 0x80, 0x80, 0x80, 0x80, 0x80, 0x40, 0x50, 0x60, 0x80];
        pixels[12 + channel] = 0x81;
        var (format, size, _, _) = AlphaFormat(name);
        var (same, outFormat, result) = Prepared(format, size, pixels);

        Assert.False(same);
        Assert.Equal(format, outFormat);
        Assert.Equal(Opaque(pixels), result);
    }

    [Theory]
    [InlineData("Bgra32")]
    [InlineData("Pbgra32")]
    public void ForEncodingMakesOpaqueWhenOnlyTheFirstPixelHasColourAboveItsAlpha(string name)
    {
        // Two pixels, and only the first proves the alpha is not real (blue 1 above an
        // alpha of 0); the second, black and transparent, proves nothing. So the answer
        // depends on the scan judging the first pixel.
        byte[] pixels = [0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
        var format = AlphaFormat(name).Format;
        var (same, outFormat, result) = On(_ =>
        {
            var image = BitmapSource.Create(2, 1, 96, 96, format, null, pixels, 8);
            var prepared = ImagePaste.ForEncoding(image);
            var bytes = new byte[8];
            prepared.CopyPixels(bytes, 8, 0);
            return (ReferenceEquals(prepared, image), prepared.Format, bytes);
        }, "", laidOut: false);

        Assert.False(same);
        Assert.Equal(format, outFormat);
        Assert.Equal(Opaque(pixels), result);
    }

    /// <summary>Four pixels whose colour never exceeds their alpha, by name: "valid"
    /// (alpha 0, 0x40, 0x80 and 0xFE, several colour bytes equal to their alpha, where
    /// "above" and "at or above" part company), "black" (every byte zero: the case
    /// Chromium's own comment names as the one its test gets wrong, kept transparent
    /// here as there, where the all-zero rule would make it opaque black) and "opaque"
    /// (alpha 255 everywhere, colour from 0 to 255).</summary>
    private static byte[] KeptPixels(string name) => name switch
    {
        "valid" => [0x00, 0x00, 0x00, 0x00, 0x40, 0x20, 0x10, 0x40, 0x7F, 0x80, 0x01, 0x80, 0xFE, 0x01, 0xFE, 0xFE],
        "black" => new byte[16],
        "opaque" => [0x00, 0x01, 0xFE, 0xFF, 0x10, 0x80, 0xF0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x7F, 0x40, 0x20, 0xFF],
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [InlineData("valid")]
    [InlineData("black")]
    [InlineData("opaque")]
    public void ForEncodingLeavesPbgra32ThatKeepsItsAlphaAlone(string pixels)
    {
        // No colour above its alpha, so Chromium's test keeps the alpha, and the format
        // already says premultiplied: the bitmap comes back as it is, the same instance.
        Assert.True(Prepared(PixelFormats.Pbgra32, 4, KeptPixels(pixels)).Same);
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("black")]
    [InlineData("opaque")]
    public void ForEncodingRelabelsBgra32ThatKeepsItsAlphaAsPbgra32(string pixels)
    {
        // No colour above its alpha, so the alpha is kept, and the bytes are read as
        // premultiplied, as Chromium reads a 32-bit clipboard DIB: the same bytes,
        // labelled Pbgra32, in a frozen copy of the same size and DPI. Not made opaque,
        // and not converted (a conversion to Pbgra32 would premultiply them again).
        var source = KeptPixels(pixels);
        var (same, format, bytes, geometry, frozen) = On(_ =>
        {
            var image = BitmapSource.Create(2, 2, 120, 144, PixelFormats.Bgra32, null, source, 8);
            var prepared = ImagePaste.ForEncoding(image);
            var copied = new byte[16];
            prepared.CopyPixels(copied, 8, 0);
            return (ReferenceEquals(prepared, image), prepared.Format, copied,
                (prepared.PixelWidth, prepared.PixelHeight, prepared.DpiX, prepared.DpiY), prepared.IsFrozen);
        }, "", laidOut: false);

        Assert.False(same);
        Assert.Equal(PixelFormats.Pbgra32, format);
        Assert.Equal(source, bytes);
        Assert.Equal((2, 2, 120.0, 144.0), geometry);
        Assert.True(frozen);
    }

    [Theory]
    [InlineData("Rgba64", 0x0001u)]           // only the low byte of the 16-bit alpha
    [InlineData("Rgba64", 0x0100u)]           // only the high byte
    [InlineData("Prgba64", 0x0001u)]
    [InlineData("Rgba128Float", 0x00000001u)] // the smallest float above zero
    [InlineData("Rgba128Float", 0x3F800000u)] // 1.0: only the top two bytes set
    [InlineData("Prgba128Float", 0x00000001u)]
    public void ForEncodingLeavesAnyNonZeroAlphaAloneInTheWideFormats(string name, uint alphaBits)
    {
        // The wide formats (16 bits or a float a channel), which no clipboard DIB
        // arrives in, keep the conservative all-zero rule. Real alpha on one pixel,
        // however faint, and on the last pixel so the whole bitmap is scanned first:
        // the bitmap is left exactly as it is, the same instance, although the other
        // three pixels have colour above an alpha of 0. (Chromium's test, which is not
        // applied to these formats, would flatten it.)
        var (format, size, _, _) = AlphaFormat(name);
        var same = On(_ =>
        {
            var image = BitmapSource.Create(2, 2, 96, 96, format, null,
                AlphaPixels(name, p => p == 3 ? alphaBits : 0), 2 * size);
            return ReferenceEquals(ImagePaste.ForEncoding(image), image);
        }, "", laidOut: false);

        Assert.True(same);
    }

    [Theory]
    [InlineData("Bgr32")]
    [InlineData("Bgr24")]
    [InlineData("Gray8")]
    [InlineData("Rgb48")]
    [InlineData("Indexed8")]
    public void ForEncodingLeavesFormatsWithoutAlphaAlone(string name)
    {
        // Every byte zero, so Bgr32's fourth byte is zero too, and it is not alpha:
        // there is nothing to decide, and the bitmap comes back as it went in.
        var same = On(_ =>
        {
            var format = (PixelFormat)typeof(PixelFormats).GetProperty(name)!.GetValue(null)!;
            var stride = (2 * format.BitsPerPixel + 7) / 8;
            var palette = format == PixelFormats.Indexed8 ? BitmapPalettes.Gray256 : null;
            var image = BitmapSource.Create(2, 2, 96, 96, format, palette, new byte[stride * 2], stride);
            return ReferenceEquals(ImagePaste.ForEncoding(image), image);
        }, "", laidOut: false);

        Assert.True(same);
    }

    [Theory]
    [InlineData("Bgra32")]
    [InlineData("Pbgra32")]
    [InlineData("Rgba64")]
    [InlineData("Prgba64")]
    [InlineData("Rgba128Float")]
    [InlineData("Prgba128Float")]
    public void EncodePngOfAnAllZeroAlphaBitmapIsOpaque(string name)
    {
        // EncodePng applies ForEncoding itself, whatever the format: from a bitmap
        // with colour and alpha 0 on every pixel, every pixel of the PNG it writes
        // reads back fully opaque.
        var (format, size, _, _) = AlphaFormat(name);
        var decoded = On(_ => DecodeToBgra(ImagePaste.EncodePng(
            BitmapSource.Create(2, 2, 96, 96, format, null, AlphaPixels(name, _ => 0), 2 * size))),
            "", laidOut: false);

        for (var i = 3; i < decoded.Length; i += 4) Assert.Equal(0xFF, decoded[i]);
    }

    [Fact]
    public void EncodePngKeepsThePremultipliedColourOfAnAllZeroAlphaBitmap()
    {
        // A Pbgra32 bitmap with alpha 0 must not come out black: opaque is made by
        // writing full alpha, never by converting to a format without alpha, which
        // would un-premultiply the colour by dividing it by that zero.
        var source = Bgra(4, _ => 0x00);
        var decoded = On(_ => DecodeToBgra(ImagePaste.EncodePng(
            BitmapSource.Create(2, 2, 96, 96, PixelFormats.Pbgra32, null, source, 8))),
            "", laidOut: false);

        var opaque = (byte[])source.Clone();
        for (var i = 3; i < opaque.Length; i += 4) opaque[i] = 0xFF;
        Assert.Equal(opaque, decoded);
    }

    [Fact]
    public void MustBeMadeOpaqueComparesEachColourByteWithItsAlphaInBgra32AndPbgra32()
    {
        // Chromium's test, byte for byte: a blue, green or red byte above its pixel's
        // alpha, on any pixel, first or last, and the answer is opaque; a colour byte
        // equal to its alpha is not above it.
        byte[] screenshot = [0x10, 0x20, 0x30, 0x00, 0xFF, 0xFF, 0xFF, 0x00];   // alpha zero everywhere
        byte[] strayByte = [0x10, 0x20, 0x30, 0x01, 0xFF, 0xFF, 0xFF, 0x00];    // one alpha byte of 1
        byte[] lastRed = [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x81, 0x80];      // one red byte one above, last pixel
        byte[] firstBlue = [0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];    // one blue byte one above, first pixel only
        byte[] black = [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];        // black and transparent
        byte[] atAlpha = [0x40, 0x40, 0x40, 0x40, 0xFF, 0xFF, 0xFF, 0xFF];      // every colour byte equal to its alpha
        foreach (var format in new[] { PixelFormats.Bgra32, PixelFormats.Pbgra32 })
        {
            Assert.True(ImagePaste.MustBeMadeOpaque(screenshot, format));
            Assert.True(ImagePaste.MustBeMadeOpaque(strayByte, format));
            Assert.True(ImagePaste.MustBeMadeOpaque(lastRed, format));
            Assert.True(ImagePaste.MustBeMadeOpaque(firstBlue, format));
            Assert.False(ImagePaste.MustBeMadeOpaque(black, format));
            Assert.False(ImagePaste.MustBeMadeOpaque(atAlpha, format));
        }
        // A format without alpha has none to judge: Bgr32's fourth byte is padding.
        Assert.False(ImagePaste.MustBeMadeOpaque(screenshot, PixelFormats.Bgr32));
    }

    [Fact]
    public void MustBeMadeOpaqueReadsOnlyTheAlphaInTheWideFormats()
    {
        // The all-zero rule: colour above an alpha of 0 does not count; one alpha
        // anywhere, on the last pixel here, does.
        var allZero = AlphaPixels("Rgba64", _ => 0u);
        var lastHasAlpha = AlphaPixels("Rgba64", p => p == 3 ? 1u : 0u);

        Assert.True(ImagePaste.MustBeMadeOpaque(allZero, PixelFormats.Rgba64));
        Assert.False(ImagePaste.MustBeMadeOpaque(lastHasAlpha, PixelFormats.Rgba64));
    }

    [Fact]
    public void MustBeMadeOpaqueCountsNegativeZeroAsZero()
    {
        // -0 is a zero alpha in the float formats although its sign bit is set; the
        // smallest negative float is not.
        var negativeZero = AlphaPixels("Rgba128Float", _ => 0x80000000u);
        var negativeTiny = AlphaPixels("Rgba128Float", p => p == 3 ? 0x80000001u : 0x80000000u);

        Assert.True(ImagePaste.MustBeMadeOpaque(negativeZero, PixelFormats.Rgba128Float));
        Assert.True(ImagePaste.MustBeMadeOpaque(negativeZero, PixelFormats.Prgba128Float));
        Assert.False(ImagePaste.MustBeMadeOpaque(negativeTiny, PixelFormats.Rgba128Float));
    }

    [Fact]
    public void UsablePngTakesAPngFromAStreamOrAnArray()
    {
        var png = On(_ => InterlacedPng(), "", laidOut: false);

        Assert.Equal(png, ImagePaste.UsablePng(new MemoryStream(png)));
        Assert.Equal(png, ImagePaste.UsablePng(png));
        // The whole stream, wherever its position was left: a second paste of the
        // same data reads the same picture.
        var read = new MemoryStream(png) { Position = png.Length };
        Assert.Equal(png, ImagePaste.UsablePng(read));
        // A MemoryStream can be a window on a larger buffer; only the window is the
        // PNG (GetBuffer would hand back the whole buffer).
        var buffer = new byte[png.Length + 7];
        png.CopyTo(buffer, 7);
        Assert.Equal(png, ImagePaste.UsablePng(new MemoryStream(buffer, 7, png.Length)));
        // The check is the signature and nothing more: eight bytes of it pass.
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Assert.Equal(signature, ImagePaste.UsablePng(signature));
    }

    [Fact]
    public void UsablePngTurnsDownAnythingElse()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
        byte[] signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        Assert.Null(ImagePaste.UsablePng(null));
        Assert.Null(ImagePaste.UsablePng(jpeg));
        Assert.Null(ImagePaste.UsablePng(new MemoryStream(jpeg)));
        Assert.Null(ImagePaste.UsablePng(signature[..7]));                        // one byte short
        Assert.Null(ImagePaste.UsablePng(Convert.ToBase64String(signature)));     // text, not the bytes
        using var buffered = new BufferedStream(new MemoryStream(signature));
        Assert.Null(ImagePaste.UsablePng(buffered)); // only a MemoryStream is read
    }

    // ===== 3. Replace All (#5 F4): the planned edits land as one undo unit =====

    [Fact]
    public void ReplaceAllIsOneUndoUnit()
    {
        const string original = "cat one cat two cat";
        var (after, count, afterUndo, canUndo, afterRedo) = On(ed =>
        {
            var spec = FindEngine.Prepare("cat", FindEngine.Mode.Normal, false, false, "tiger");
            var n = ed.ApplyEdits(spec!.ReplaceAllEdits(ed.Text));
            var replaced = ed.Text;
            ed.Undo();                       // ONE undo
            var undone = ed.Text;
            var more = ed.CanUndo;           // nothing left of the replace to undo
            ed.Redo();
            return (replaced, n, undone, more, ed.Text);
        }, original, laidOut: false);

        Assert.Equal("tiger one tiger two tiger", after);
        Assert.Equal(3, count);
        Assert.Equal(original, afterUndo);
        Assert.False(canUndo);
        Assert.Equal("tiger one tiger two tiger", afterRedo);
    }

    [Fact]
    public void ApplyEditsHandlesGrowingShrinkingAndEmptyPlans()
    {
        // Edits are planned against the text as it was: a longer first replacement
        // must not shift the later ones (they are applied last to first), and an
        // empty plan touches neither the text nor the undo stack.
        var (mixed, emptyCount, emptyCanUndo) = On(ed =>
        {
            var spec = FindEngine.Prepare(@"(\w+)@", FindEngine.Mode.Regex, false, false, "[$1]");
            ed.ApplyEdits(spec!.ReplaceAllEdits(ed.Text));
            var text = ed.Text;
            ed.Undo();
            var n = ed.ApplyEdits(System.Array.Empty<FindEngine.Edit>());
            return (text, n, ed.CanUndo);
        }, "a@ bb@ c", laidOut: false);

        Assert.Equal("[a] [bb] c", mixed);
        Assert.Equal(0, emptyCount);
        Assert.False(emptyCanUndo);
    }

    // ===== 4. a document installed over another leaves nothing to undo =====

    [Fact]
    public void ReplacingTheWholeTextTwiceLeavesNothingToUndo()
    {
        // A load while the source view is showing writes the box twice: the install's
        // settled serialisation (SetDocumentMarkdownAsync), then the file's own text
        // (LoadDocumentAsync, via SourceText.AfterLoad). Ctrl+Z straight after must
        // bring back neither the editor's rewrite nor the document that was open
        // before, and the caret starts at the top as it does for any opened file.
        // That is the Text setter's contract; the adapter inherits it and has to keep it.
        var (text, canUndo, caret) = On(ed =>
        {
            ed.Document.Insert(0, "typed in the old document ");
            Assert.True(ed.CanUndo);
            ed.Text = "# Title\n";
            ed.Text = "Title\n=====\n";
            return (ed.Text, ed.CanUndo, ed.CaretOffset);
        }, "old document\n", laidOut: false);

        Assert.Equal("Title\n=====\n", text);
        Assert.False(canUndo);
        Assert.Equal(0, caret);
    }

    // ===== 5. the caret's line and column, for the status bar (#10) =====

    [Fact]
    public void TheCaretsLineAndColumnAreOneBasedAndEveryMoveIsReported()
    {
        var (start, moved, raised) = On(ed =>
        {
            var start = ed.CaretLineColumn();
            var raised = 0;
            ed.CaretMoved += (_, _) => raised++;
            ed.CaretIndex = 5;   // "ab\n\tc|d": line 2, after a tab and a letter
            return (start, ed.CaretLineColumn(), raised);
        }, "ab\n\tcd", laidOut: false);

        Assert.Equal((1, 1), start);
        Assert.Equal((2, 3), moved);
        Assert.NotEqual(0, raised);
    }
}
