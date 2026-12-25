using System;
using System.Windows.Input;
using MarkdownMidget.Source;

namespace MarkdownMidget;

/// <summary>
/// Format ▸ Page Break: the source view's edit and when the item is enabled. The formatted view's half, and what counts as a page break
/// when printing, is editor-src/src/pagebreak.js.
/// </summary>
internal static class PageBreak
{
    /// <summary>The only form Midget writes.</summary>
    public const string Marker = "<!-- pagebreak -->";

    /// <summary>The menu's shortcut text, which <see cref="Gesture"/> must match.</summary>
    public const string GestureText = "Ctrl+Shift+Enter";

    /// <summary>The window's binding: Word's Ctrl+Enter is the editor's way out of a code block.</summary>
    public static readonly KeyGesture Gesture = new(Key.Enter, ModifierKeys.Control | ModifierKeys.Shift, GestureText);

    /// <summary>Whether the item may run: never in a locked window (read-only, Help, no document, a view switch installing the text); in
    /// the source view where <see cref="Insertion"/> has an edit; in the formatted view where the editor said it may go.</summary>
    public static bool CanInsert(bool locked, bool sourceMode, string sourceText, int caret, bool formattedAllows) =>
        !locked && (sourceMode ? Insertion(sourceText, caret) is not null : formattedAllows);

    /// <summary>
    /// The source view's edit: <see cref="Marker"/> on a line of its own after the caret's line, with a blank line before it unless the
    /// document starts there or one is there already, and after it likewise. Null when the caret's line is in code or a table, which
    /// the marker would split.
    /// </summary>
    public static (int At, string Text, int Caret)? Insertion(string text, int caret)
    {
        caret = Math.Clamp(caret, 0, text.Length);
        var eol = text.IndexOf('\n', caret);
        var at = eol < 0 ? text.Length : eol + 1;
        if (OpenAfter(text, at)) return null;
        var nl = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var head = text[..at];
        var tail = text[at..];
        var before = string.IsNullOrWhiteSpace(head) ? 0 : Math.Max(0, 2 - TrailingLineEnds(head));
        var firstEnd = tail.IndexOf('\n', StringComparison.Ordinal);
        var blankNext = string.IsNullOrWhiteSpace(tail) || (firstEnd >= 0 && string.IsNullOrWhiteSpace(tail[..firstEnd]));
        var insert = string.Concat(Repeat(nl, before), Marker, nl, blankNext ? "" : nl);
        return (at, insert, at + insert.Length);
    }

    // Whether the line ending at `end` is in code (a fence, indented code, front matter, an open comment) or a table, where the formatted
    // view refuses too. SpaceMarks reads fences in quotes and lists.
    private static bool OpenAfter(string text, int end)
    {
        var state = SpaceMarks.State.Start;
        bool table = false, header = false;   // in a table block; the line before could be its header
        for (var start = 0; start < end;)
        {
            var nl = text.IndexOf('\n', start);
            var stop = nl < 0 || nl >= end ? end : nl;
            var line = text[start..stop].TrimEnd('\r');
            state = SpaceMarks.Step(line, state).Next;
            table = !string.IsNullOrWhiteSpace(line) && (table || (header && IsDelimiterRow(line)));
            header = !table && state.Fence == '\0' && !state.InCode && !string.IsNullOrWhiteSpace(line);
            start = stop + 1;
        }
        var nextEnd = text.IndexOf('\n', end);
        var next = text[end..(nextEnd < 0 ? text.Length : nextEnd)].TrimEnd('\r');
        return state.Fence != '\0' || state.InCode || table || (header && IsDelimiterRow(next));
    }

    private static bool IsDelimiterRow(string line) =>
        line.Contains('|', StringComparison.Ordinal) && line.Contains('-', StringComparison.Ordinal) && !line.AsSpan().ContainsAnyExcept("|:- \t");

    private static int TrailingLineEnds(string s)
    {
        var n = 0;
        for (var i = s.Length - 1; i >= 0 && s[i] is '\n' or '\r' or ' ' or '\t'; i--)
            if (s[i] == '\n') n++;
        return n;
    }

    private static string Repeat(string s, int count) => count switch { 0 => "", 1 => s, _ => s + s };
}
