using System.Text.Json;

namespace MarkdownMidget;

/// <summary>
/// The host's half of keeping the selection across the view switch. The editor speaks of each end of a selection as a place in the
/// markdown its line numbers count: a line (from 1), a column in it (UTF-16, from 0) and that line's check, its length and
/// <see cref="Hash"/>, never its text, which can be an 85 MB picture (editor-src/src/line-map.js sourcePlaces and sourceSelection, which
/// align the rendered line with it in line-align.js). This turns a source-box selection into those places, and the editor's places back
/// into a source-box selection, checked against the text the box shows: the answer carries the line count of the text it was numbered
/// from and each end's check, and the box takes an end only where both match there (a stale numbering, or the file's own spelling where
/// its lines differ, places nothing). Lines split at \r\n, \r or \n, as AvalonEdit and the editor split them. Pure, so tested here.
/// </summary>
internal static class ViewSelection
{
    private sealed record Place(int Line, int Col, int Len, uint Hash);
    private sealed record Answer(int Lines, Place? Anchor, Place? Head);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The number of lines in <paramref name="text"/>: one more than its line breaks.</summary>
    public static int LineCount(string text)
    {
        var lines = 1;
        for (var i = 0; i < text.Length; i++)
            if (text[i] == '\n' || (text[i] == '\r' && (i + 1 == text.Length || text[i + 1] != '\n'))) lines++;
        return lines;
    }

    /// <summary>The source box's selection, from <paramref name="start"/> for <paramref name="length"/> with the caret at
    /// <paramref name="caret"/> (one end or the other), as the places MDM.selectFromSource takes.</summary>
    public static string ForEditor(string text, int start, int length, int caret)
    {
        start = Math.Clamp(start, 0, text.Length);
        var end = Math.Clamp(start + Math.Max(0, length), start, text.Length);
        var head = caret == start ? start : end;
        var h = PlaceAt(text, head);   // a caret's line is read once
        return JsonSerializer.Serialize(new { anchor = end == start ? h : PlaceAt(text, head == start ? end : start), head = h }, Json);
    }

    /// <summary>The editor's answer to MDM.selectionForSource as a selection of <paramref name="shown"/>, anchor and head: the same
    /// characters when each end's line matches there; a caret at the head when only the anchor's line does not; the head's line start
    /// when the head's does not; null (the box as the switch left it) for no answer, or one numbered from a text with another number of lines.</summary>
    public static (int Anchor, int Head)? FromEditor(string? answer, string shown)
    {
        Answer? a;
        try { a = string.IsNullOrEmpty(answer) ? null : JsonSerializer.Deserialize<Answer>(answer, Json); }
        catch (JsonException) { return null; }
        if (a?.Anchor is not { } anchor || a.Head is not { } head || a.Lines != LineCount(shown)) return null;
        if (IndexOf(shown, head) is not { } to) return Line(shown, head.Line) is { } line ? (line.Start, line.Start) : null;
        return (anchor == head ? to : IndexOf(shown, anchor) ?? to, to);   // places compare by value: a caret's line is checked once
    }

    /// <summary>A line's check: FNV-1a over its UTF-16 code units, the same as line-align.js lineHash value for value.</summary>
    public static uint Hash(ReadOnlySpan<char> line)
    {
        var h = 2166136261u;
        foreach (var c in line) h = unchecked((h ^ c) * 16777619u);
        return h;
    }

    private static Place PlaceAt(string text, int index)
    {
        var line = 1;
        for (var i = 0; i < index; i++)
        {
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') { if (i + 1 == index) break; i++; }   // between CR and LF: its line's end
            else if (text[i] != '\r' && text[i] != '\n') continue;
            line++;
        }
        var (start, length) = Line(text, line)!.Value;
        return new Place(line, Math.Min(index - start, length), length, Hash(text.AsSpan(start, length)));
    }

    private static int? IndexOf(string shown, Place p) =>
        Line(shown, p.Line) is { } line && line.Length == p.Len && Hash(shown.AsSpan(line.Start, line.Length)) == p.Hash
            ? line.Start + Math.Clamp(p.Col, 0, line.Length) : null;

    /// <summary>Where line <paramref name="number"/> (from 1) starts in <paramref name="text"/> and how long it is without its break; null past either end.</summary>
    private static (int Start, int Length)? Line(string text, int number)
    {
        if (number < 1) return null;
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '\r' && text[i] != '\n') continue;
            if (--number == 0) return (start, i - start);
            if (text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
            start = i + 1;
        }
        return number == 1 ? (start, text.Length - start) : null;
    }
}
