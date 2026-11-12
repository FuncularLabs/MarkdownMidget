using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MarkdownMidget.Source;

namespace MarkdownMidget;

/// <summary>
/// Copy Picture, on a picture's right-click menu in the formatted view: the host's half.
/// The editor draws the picture to a canvas and posts its PNG (editor-src/src/image-copy.js);
/// this turns that into clipboard data, a "PNG" stream that keeps transparency and, up
/// to <see cref="MaxBitmapPixels"/>, a standard bitmap for programs that don't read PNG,
/// or into a status note that leaves the clipboard as it was. Kept apart from the window
/// and the clipboard so both halves are tested without either (ImageCopyTests).
/// </summary>
internal static class ImageCopy
{
    /// <summary>The web message the editor answers MDM.copyImage with.</summary>
    public const string MessageType = "imageCopy";

    public static string TooLargeNote { get; } = string.Create(CultureInfo.InvariantCulture,
        $"The picture wasn't copied: as a PNG it is over {PictureLimit.MaxBytes / (1024 * 1024)} MB.");

    public const string UnreadableNote = "The picture wasn't copied: it couldn't be read.";

    private const string BusyNote = "The picture wasn't copied: another program is using the clipboard. Try again.";

    /// <summary>What the editor's answer came to: the PNG and the bitmap made from it (none
    /// over <see cref="MaxBitmapPixels"/>), or the note to show instead. <see cref="Token"/>
    /// is the right-click's, echoed back, so the window can drop an answer to a copy it no
    /// longer waits for.</summary>
    public sealed record Answer(int Token, byte[]? Png, BitmapSource? Bitmap, string? Note);

    /// <summary>What the image menu's message says about Copy Picture: the token to ask for it
    /// with, and whether the picture can be copied. Enabled only by a real <c>true</c>.</summary>
    public static (int Token, bool CanCopy) MenuState(JsonElement message)
    {
        var token = message.TryGetProperty("copyToken", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var n) ? n : 0;
        return (token, token != 0 && message.TryGetProperty("canCopy", out var c) && c.ValueKind == JsonValueKind.True);
    }

    /// <summary>The Copy Picture item on the menu a right-click opened: shown on a picture's
    /// menu only (the image menu, or a read-only window's text menu), and enabled only
    /// when the editor said the picture can be copied.</summary>
    public static (Visibility Visibility, bool Enabled) MenuItem(string menu, (int Token, bool CanCopy) state) =>
        menu == "image" ? (Visibility.Visible, state.CanCopy) : (Visibility.Collapsed, false);

    /// <summary>
    /// A window's Copy Picture asks. Only the answer to the newest ask is put on the
    /// clipboard, once, and only when nothing else wrote to the clipboard while the
    /// picture was drawn (text copied meanwhile is not overwritten). The clipboard's
    /// sequence number comes from <paramref name="clipboardSequence"/>:
    /// <see cref="ClipboardSequence"/> outside tests.
    /// </summary>
    internal sealed class Asks(Func<uint> clipboardSequence)
    {
        private int _token;
        private uint _sequence;

        /// <summary>Ask for the picture an image menu opened on; false, asking nothing, when it can't be copied.</summary>
        public bool Ask((int Token, bool CanCopy) menu)
        {
            if (!menu.CanCopy || menu.Token == 0) return false;
            (_token, _sequence) = (menu.Token, clipboardSequence());
            return true;
        }

        /// <summary>Whether the answer for <paramref name="token"/> may be written. It takes
        /// the ask, so the same answer twice writes once.</summary>
        public bool TryTake(int token)
        {
            if (token == 0 || token != _token) return false;
            _token = 0;
            return clipboardSequence() == _sequence;
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    /// <summary>The clipboard's sequence number, which every write to the clipboard moves
    /// on. It reads nothing on the clipboard.</summary>
    public static uint ClipboardSequence() => GetClipboardSequenceNumber();

    /// <summary>The largest picture, in pixels, also put on the clipboard as a bitmap. A
    /// bigger one goes as its PNG alone: as a bitmap it is gigabytes on its way to the
    /// clipboard, decoded, drawn over white and rendered on the UI thread.</summary>
    public const long MaxBitmapPixels = 25_000_000;

    /// <summary>
    /// Read the editor's answer: decode the PNG and make the bitmap. Heavy for a large
    /// picture, so the window runs it off the UI thread; the bitmap comes back frozen.
    /// Never throws. A PNG over <paramref name="ceiling"/> is refused as the editor
    /// refuses it, so the one picture ceiling (<see cref="PictureLimit"/>) holds here too.
    /// Over <paramref name="maxBitmapPixels"/> no bitmap is made, and only the PNG's size
    /// is read from it.
    /// </summary>
    public static Answer Read(string json, long ceiling = PictureLimit.MaxBytes, long maxBitmapPixels = MaxBitmapPixels)
    {
        var token = 0;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("token", out var t) && t.ValueKind == JsonValueKind.Number) token = t.GetInt32();
            if (root.TryGetProperty("refused", out var refused)) return new(token, null, null, RefusalNote(refused.GetString(), root));
            var png = ImagePaste.UsablePng(Convert.FromBase64String(root.GetProperty("png").GetString()!));
            if (png is null) return new(token, null, null, UnreadableNote);
            if (PictureLimit.IsTooLarge(png.LongLength, ceiling)) return new(token, null, null, TooLargeNote);
            using var stream = new MemoryStream(png);
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.None).Frames[0];
            var bitmap = (long)frame.PixelWidth * frame.PixelHeight > maxBitmapPixels ? null : OnWhite(frame);
            return new(token, png, bitmap, null);
        }
        catch (Exception)
        {
            return new(token, null, null, UnreadableNote);
        }
    }

    private static string RefusalNote(string? reason, JsonElement message)
    {
        int Get(string k) => message.TryGetProperty(k, out var v) && v.TryGetInt32(out var n) ? n : 0;
        return reason switch
        {
            "tooLarge" => TooLargeNote,
            "canvas" => string.Create(CultureInfo.InvariantCulture,
                $"The picture wasn't copied: at {Get("width")} × {Get("height")} pixels it is too large to draw."),
            _ => UnreadableNote,
        };
    }

    /// <summary>
    /// Put the picture on the clipboard through <paramref name="setClipboard"/>
    /// (Clipboard.SetDataObject with copy on, outside tests): the editor's PNG bytes under
    /// "PNG", as Chrome and Office write it, and the bitmap when there is one, as
    /// Clipboard.SetImage writes it. Returns null when copied, otherwise the note to show;
    /// with a note nothing is written. WPF tries a clipboard another program holds open
    /// ten times, 100 ms apart, before it throws, and the throw becomes a note.
    /// </summary>
    public static string? Put(Answer answer, Action<IDataObject> setClipboard)
    {
        if (answer.Note is not null || answer.Png is null) return answer.Note ?? UnreadableNote;
        var data = new DataObject();
        data.SetData(ImagePaste.PngFormat, new MemoryStream(answer.Png), autoConvert: false);
        if (answer.Bitmap is not null) data.SetImage(answer.Bitmap);
        try { setClipboard(data); return null; }
        catch (ExternalException) { return BusyNote; }
        catch (Exception) { return UnreadableNote; }
    }

    /// <summary>
    /// <paramref name="image"/> drawn over white, frozen, with no alpha: the bitmap for
    /// programs that read only it. They ignore alpha, and a transparent pixel would show
    /// as the black its colour bytes hold. The PNG beside it keeps the transparency.
    /// </summary>
    internal static BitmapSource OnWhite(BitmapSource image)
    {
        var (width, height) = (image.PixelWidth, image.PixelHeight);
        var pixels = new byte[checked(width * height * 4)];
        new FormatConvertedBitmap(image, PixelFormats.Pbgra32, null, 0).CopyPixels(pixels, width * 4, 0);
        for (var p = 0; p < pixels.Length; p += 4)
        {
            var clear = 255 - pixels[p + 3];   // premultiplied: colour + (1 - alpha) x white
            for (var c = p; c < p + 3; c++) pixels[c] = (byte)Math.Min(255, pixels[c] + clear);
            pixels[p + 3] = 255;
        }
        var flat = BitmapSource.Create(width, height, image.DpiX, image.DpiY, PixelFormats.Bgr32, null, pixels, width * 4);
        flat.Freeze();
        return flat;
    }
}
