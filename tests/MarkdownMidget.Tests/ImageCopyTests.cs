using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MarkdownMidget.Source;
using Xunit;

namespace MarkdownMidget.Tests;

/// <summary>
/// Copy image, the host's half (<see cref="ImageCopy"/>): the editor's PNG becomes a "PNG"
/// stream and a bitmap on the clipboard, or a status note with the clipboard left alone.
/// Every clipboard write goes to a lambda that records it; no test here touches the real
/// clipboard. The editor's half is editor-src/test/image-copy.test.mjs.
/// </summary>
public class ImageCopyTests
{
    /// <summary>A PNG of <paramref name="width"/> pixels by one row, from straight-alpha
    /// blue, green, red, alpha bytes: what a canvas's toBlob hands the host.</summary>
    private static byte[] Png(int width, params byte[] bgra)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, 1, 96, 96, PixelFormats.Bgra32, null, bgra, width * 4)));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static string Message(int token, byte[] png) => $"{{\"type\":\"imageCopy\",\"token\":{token},\"png\":\"{Convert.ToBase64String(png)}\"}}";

    private static byte[] Pixels(BitmapSource image)
    {
        var bgra = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
        bgra.CopyPixels(pixels, image.PixelWidth * 4, 0);
        return pixels;
    }

    /// <summary>Puts <paramref name="answer"/> through a recording stand-in for the clipboard:
    /// the note, and what was written (null when nothing was).</summary>
    private static (string? Note, IDataObject? Written) Put(ImageCopy.Answer answer)
    {
        IDataObject? written = null;
        var note = ImageCopy.Put(answer, data => written = data);
        return (note, written);
    }

    [Fact]
    public void TheMenuOffersCopyImageOnlyWhenTheEditorSaysThePictureCanBeCopied()
    {
        static (int, bool) State(string json) { using var d = JsonDocument.Parse(json); return ImageCopy.MenuState(d.RootElement); }
        Assert.Equal((3, true), State("{\"menu\":\"image\",\"copyToken\":3,\"canCopy\":true}"));
        Assert.Equal((4, false), State("{\"menu\":\"image\",\"copyToken\":4,\"canCopy\":false}"));
        Assert.Equal((5, false), State("{\"menu\":\"image\",\"copyToken\":5,\"canCopy\":\"yes\"}"));   // only a real true enables it
        Assert.Equal((0, false), State("{\"menu\":\"image\"}"));
        Assert.Equal((0, false), State("{\"menu\":\"image\",\"copyToken\":\"7\",\"canCopy\":true}"));   // no token, nothing to copy
    }

    [Fact]
    public void CopyImageShowsOnAPictureMenuOnlyAndIsEnabledOnlyWhenThePictureCanBeCopied()
    {
        Assert.Equal((Visibility.Visible, true), ImageCopy.MenuItem("image", (3, true)));
        Assert.Equal((Visibility.Visible, false), ImageCopy.MenuItem("image", (3, false)));
        Assert.Equal((Visibility.Collapsed, false), ImageCopy.MenuItem("text", (3, true)));   // a read-only window's menu, off a picture
        Assert.Equal((Visibility.Collapsed, false), ImageCopy.MenuItem("table", (3, true)));
    }

    [Fact]
    public void OnlyTheAnswerToTheNewestAskWritesOnceAndOnlyIfNothingElseWroteToTheClipboardMeanwhile()
    {
        uint sequence = 5;   // the clipboard's sequence number, which every write to it moves on
        var asks = new ImageCopy.Asks(() => sequence);
        Assert.False(asks.Ask((4, false)));   // a picture that can't be copied asks for nothing
        Assert.False(asks.TryTake(4));
        Assert.False(asks.Ask((0, true)));
        Assert.True(asks.Ask((7, true)));
        Assert.True(asks.Ask((8, true)));     // a second Copy image before the first answer
        Assert.False(asks.TryTake(7));        // the first answer, late: dropped
        Assert.True(asks.TryTake(8));
        Assert.False(asks.TryTake(8));        // the same answer again writes nothing
        Assert.False(asks.TryTake(0));
        Assert.True(asks.Ask((9, true)));
        sequence++;                           // something else was copied while the picture was drawn
        Assert.False(asks.TryTake(9));
    }

    [Fact]
    public void APictureOverTheBitmapCapIsCopiedAsAPngAlone()
    {
        var png = Png(3, 1, 2, 3, 255, 4, 5, 6, 255, 7, 8, 9, 255);
        var (_, within) = Put(ImageCopy.Read(Message(1, png), maxBitmapPixels: 3));
        Assert.True(within!.GetDataPresent(DataFormats.Bitmap));
        var (note, over) = Put(ImageCopy.Read(Message(1, png), maxBitmapPixels: 2));
        Assert.Null(note);
        Assert.Equal(png, ((MemoryStream)over!.GetData(ImagePaste.PngFormat)!).ToArray());
        Assert.False(over.GetDataPresent(DataFormats.Bitmap));
        Assert.Equal(25_000_000, ImageCopy.MaxBitmapPixels);
    }

    [Fact]
    public void APngFromTheEditorGoesOnTheClipboardAsItsOwnBytesAndAsABitmap()
    {
        var png = Png(2, 255, 0, 0, 255, 0, 255, 0, 255);
        var answer = ImageCopy.Read(Message(9, png));
        Assert.Equal(9, answer.Token);
        var (note, written) = Put(answer);
        Assert.Null(note);
        Assert.NotNull(written);
        // "PNG" as a stream of exactly the editor's bytes: the shape Chrome and Office write,
        // and the one this app's own source-view paste reads back.
        var stream = Assert.IsType<MemoryStream>(written!.GetData(ImagePaste.PngFormat));
        Assert.Equal(png, stream.ToArray());
        Assert.Equal(png, ImagePaste.UsablePng(written.GetData(ImagePaste.PngFormat)));
        var bitmap = Assert.IsAssignableFrom<BitmapSource>(written.GetData(DataFormats.Bitmap));
        Assert.Equal((2, 1), (bitmap.PixelWidth, bitmap.PixelHeight));
        Assert.Equal(new byte[] { 255, 0, 0, 255, 0, 255, 0, 255 }, Pixels(bitmap));
    }

    [Fact]
    public void TransparentPixelsStayInThePngAndTurnWhiteInTheBitmap()
    {
        // Transparent, half-transparent red, opaque blue.
        var png = Png(3, 0, 0, 0, 0, 0, 0, 255, 128, 255, 0, 0, 255);
        var (_, written) = Put(ImageCopy.Read(Message(1, png)));
        // The PNG keeps its alpha: programs that read it keep the transparency.
        Assert.Equal(png, ((MemoryStream)written!.GetData(ImagePaste.PngFormat)!).ToArray());
        // The bitmap is drawn over white, because programs that read only it ignore alpha and
        // would show black there.
        var pixels = Pixels((BitmapSource)written.GetData(DataFormats.Bitmap)!);
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, pixels[0..4]);
        Assert.Equal(255, pixels[7]);
        Assert.InRange(pixels[4], 126, 128);   // blue and green: half white
        Assert.InRange(pixels[5], 126, 128);
        Assert.Equal(255, pixels[6]);          // red: half red plus half white
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, pixels[8..12]);
    }

    [Fact]
    public void APngPastThePictureCeilingIsRefusedAndTheClipboardIsLeftAlone()
    {
        var png = Png(1, 1, 2, 3, 255);
        Assert.Null(ImageCopy.Read(Message(2, png), ceiling: png.Length).Note);   // exactly the ceiling goes
        var over = ImageCopy.Read(Message(2, png), ceiling: png.Length - 1);
        Assert.Equal((2, ImageCopy.TooLargeNote), (over.Token, over.Note));
        Assert.Equal((ImageCopy.TooLargeNote, null), Put(over));
        Assert.Equal("The picture wasn't copied: as a PNG it is over 64 MB.", ImageCopy.TooLargeNote);
        // The editor's own refusal at the same ceiling says the same.
        Assert.Equal(ImageCopy.TooLargeNote, ImageCopy.Read("{\"token\":2,\"refused\":\"tooLarge\"}").Note);
    }

    [Fact]
    public void ADrawingTooLargeForTheCanvasIsRefusedWithItsSize()
    {
        var answer = ImageCopy.Read("{\"type\":\"imageCopy\",\"token\":6,\"refused\":\"canvas\",\"width\":40000,\"height\":30}");
        Assert.Equal("The picture wasn't copied: at 40000 × 30 pixels it is too large to draw.", answer.Note);
        Assert.Equal((answer.Note, null), Put(answer));
    }

    [Theory]
    [InlineData("{\"token\":8,\"refused\":\"unreadable\"}", 8)]
    [InlineData("{\"token\":8,\"refused\":\"something new\"}", 8)]
    [InlineData("{\"token\":8}", 8)]
    [InlineData("{\"token\":8,\"png\":\"not base64!\"}", 8)]
    [InlineData("{\"token\":8,\"png\":\"R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7\"}", 8)]   // a whole GIF: decodable, not a PNG
    [InlineData("{\"token\":8,\"png\":\"iVBORw0KGgoAAAANSUhEUg==\"}", 8)]    // a PNG cut short
    [InlineData("{\"token\":8,\"png\":12}", 8)]
    [InlineData("not json", 0)]
    public void AnythingTheHostCannotReadIsANoteNotACrash(string json, int token)
    {
        var answer = ImageCopy.Read(json);
        Assert.Equal((token, ImageCopy.UnreadableNote), (answer.Token, answer.Note));
        Assert.Equal((ImageCopy.UnreadableNote, null), Put(answer));
    }

    [Fact]
    public void AClipboardAnotherProgramHoldsIsANoteNotACrash()
    {
        var answer = ImageCopy.Read(Message(1, Png(1, 1, 2, 3, 255)));
        // CLIPBRD_E_CANT_OPEN, after WPF's own ten tries 100 ms apart.
        Assert.Equal("The picture wasn't copied: another program is using the clipboard. Try again.",
            ImageCopy.Put(answer, _ => throw new COMException("in use", unchecked((int)0x800401D0))));
        Assert.Equal(ImageCopy.UnreadableNote, ImageCopy.Put(answer, _ => throw new OutOfMemoryException()));
        // An answer carrying a note writes nothing, whatever else it carries.
        Assert.Equal(("a note", null), Put(answer with { Note = "a note" }));
    }

    [Fact]
    public void HelpStatesTheCeilingCopyImageApplies()
    {
        // HELP's Known limits states the number; this ties it to the constant the note is built from.
        var help = Regex.Replace(RepoSources.Read("HELP.md"), @"\s+", " ");
        Assert.Contains($"would be over **{PictureLimit.MaxBytes / (1024 * 1024)} MB** as a PNG", help, StringComparison.Ordinal);
        Assert.Contains($"more than **{ImageCopy.MaxBitmapPixels / 1_000_000} megapixels** is copied as a PNG only", help, StringComparison.Ordinal);
    }

    [Fact]
    public void DocumentPicturesAreServedWithTheCorsHeaderCopyImageReadsThemThrough()
    {
        // The editor loads a linked picture a second time with crossOrigin="anonymous" to draw
        // it on a canvas it can read; without this header that load fails (image-copy.js).
        Assert.Equal("Content-Type: image/svg+xml\r\nAccess-Control-Allow-Origin: *\r\nCache-Control: no-cache",
            DocAsset.ResponseHeaders(".svg"));
        Assert.StartsWith("Content-Type: application/octet-stream\r\n", DocAsset.ResponseHeaders(".exe"), StringComparison.CurrentCulture);
        // The reload's own query (mdm-copy=<token>) is no part of the file it asks for.
        Assert.Equal(@"C:\docs\img\x.png", DocAsset.ResolveWithinRoot(@"C:\docs", "https://mdm-doc.invalid/img/x.png?mdm-copy=3"));
    }
}
