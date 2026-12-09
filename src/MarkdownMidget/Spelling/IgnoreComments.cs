using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MarkdownMidget.Spelling;

/// <summary>
/// Words to ignore kept in the document, in cSpell's comment syntax (<c>&lt;!-- cspell:ignore Hamill kubectl --&gt;</c>), so they
/// travel with the file. One reader for both views: the source view's text, and the formatted view's html values, which hold no code.
/// </summary>
internal static class IgnoreComments
{
    /// <summary>A closed directive comment: [Start, End) is all of it, [From, To) its words.</summary>
    internal readonly record struct Directive(int Start, int End, int From, int To, bool Ignore);

    private static readonly string[] Prefixes = ["cspell:ignore", "cspell:words", "spell-checker:ignore", "spellchecker:ignore"];
    private static readonly Regex BlankLine = new(@"\n[ \t]*\r?\n", RegexOptions.Compiled);

    /// <summary>The directive comments outside <paramref name="code"/> (sorted, as <see cref="MarkdownCodeRanges.Find"/> gives it).</summary>
    public static List<Directive> Find(string text, IReadOnlyList<(int Start, int End)> code)
    {
        var found = new List<Directive>();
        int close = -1, blank = -1, c = 0;   // each search resumes past the last, so the scan stays linear
        for (var i = text.IndexOf("<!--", StringComparison.Ordinal); i >= 0; i = text.IndexOf("<!--", i, StringComparison.Ordinal))
        {
            while (c < code.Count && code[c].End <= i) c++;
            if (c < code.Count && code[c].Start <= i) { i = code[c].End; continue; }
            if (close < i + 2 && (close = text.IndexOf("-->", i + 2, StringComparison.Ordinal)) < 0) break;   // nothing after it closes
            var k = i;
            while (k > 0 && k > i - 3 && text[k - 1] == ' ') k--;
            var inline = k > 0 && text[k - 1] != '\n';
            if (inline && blank < i) blank = BlankLine.Match(text, i) is { Success: true } m ? m.Index : text.Length;
            // Escaped, or in running text across a blank line, which ends a paragraph: not a comment, as the formatted view reads it.
            if ((i > 0 && text[i - 1] == '\\') || (inline && blank < close)) { i += 4; continue; }
            var from = i + 4;
            while (from < close && char.IsWhiteSpace(text[from])) from++;
            var p = Array.FindIndex(Prefixes, x => from + x.Length <= close
                && string.Compare(text, from, x, 0, x.Length, StringComparison.OrdinalIgnoreCase) == 0
                && (from + x.Length == close || IsSeparator(text[from + x.Length])));
            if (p >= 0) found.Add(new(i, close + 3, from + Prefixes[p].Length, close, p == 0));
            i = close + 3;
        }
        return found;
    }

    /// <summary>The words <paramref name="found"/> lists, separated by spaces, commas or line breaks.</summary>
    public static IEnumerable<string> Words(string text, IEnumerable<Directive> found) =>
        found.SelectMany(d => text[d.From..d.To].Replace(',', ' ').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The words of the formatted view's html values.</summary>
    public static IEnumerable<string> Words(IEnumerable<string> html) => html.SelectMany(v => Words(v, Find(v, [])));

    /// <summary>The source view's hits less those inside a directive comment, whose text is not prose.</summary>
    public static List<(int Start, int Length)> Outside(List<(int Start, int Length)> hits, List<Directive> found) =>
        found.Count == 0 ? hits : hits.Where(h => !found.Any(d => h.Start >= d.Start && h.Start < d.End)).ToList();

    /// <summary>The source view's edit listing <paramref name="word"/>: after the words of the last cspell:ignore comment that starts a line,
    /// else a new comment after the last line of text and a blank line, so it joins no list or paragraph. Null when listed already, when it
    /// would not read back, or when the new comment would not be read: in a fence or comment left open at the end.</summary>
    public static (int At, string Text)? Insertion(string text, IReadOnlyList<(int Start, int End)> code, string word)
    {
        var found = Find(text, code);
        if (!Writable(word) || Words(text, found).Contains(word, StringComparer.OrdinalIgnoreCase)) return null;
        // Only one that starts a line is surely not code: the code ranges miss fences in quotes and lists, and indented code.
        if (found.FindLast(d => d.Ignore && (d.Start == 0 || text[d.Start - 1] == '\n')) is { Ignore: true } last) return (WordsEnd(text, last), " " + word);
        var end = text.Length;   // above blank or indented last lines, which would indent it
        while (end > 0 && char.IsWhiteSpace(text[end - 1])) end--;
        var nl = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var line = end == 0 ? -1 : text.IndexOf('\n', end);
        (int At, string Text) add = end == 0 ? (0, Comment(word) + nl) : line < 0 ? (text.Length, nl + nl + Comment(word) + nl) : (line + 1, nl + Comment(word) + nl);
        // Anywhere but the end it could move the user's text, so where the comment wouldn't be read there, no edit.
        var after = text.Insert(add.At, add.Text);
        return Words(after, Find(after, MarkdownCodeRanges.Find(after))).Contains(word, StringComparer.OrdinalIgnoreCase) ? add : null;
    }

    /// <summary>The formatted view's edit: the last html value with a cspell:ignore comment, and that value listing
    /// <paramref name="word"/>; else no value and a new comment. Null as for <see cref="Insertion"/>.</summary>
    public static (string? Expected, string Value)? Update(IReadOnlyList<string> html, string word)
    {
        if (!Writable(word) || Words(html).Contains(word, StringComparer.OrdinalIgnoreCase)) return null;
        for (var i = html.Count - 1; i >= 0; i--)
            if (Find(html[i], []).FindLast(d => d.Ignore) is { Ignore: true } last)
                return (html[i], html[i].Insert(WordsEnd(html[i], last), " " + word));
        // An html block left open runs to the end of the document, and would take the new comment into it.
        var added = Comment(word);
        return Words([string.Join("\n\n", [.. html, added])]).Contains(word, StringComparer.OrdinalIgnoreCase) ? (null, added) : null;
    }

    /// <summary>The status bar's note when a word that could be listed gets no edit.</summary>
    public const string NotReadNote = "Not added to this document: it ends inside a code block or comment that isn't closed, where the word's"
                                      + " list wouldn't be read. Close it, then try again.";

    /// <summary><see cref="NotReadNote"/>, after <see cref="Insertion"/> or <see cref="Update"/> made no edit; null for a word already in
    /// <paramref name="listed"/> or one that can't be written, for which the item is greyed out.</summary>
    public static string? NoEditNote(IEnumerable<string> listed, string word) =>
        !Writable(word) || listed.Contains(word, StringComparer.OrdinalIgnoreCase) ? null : NotReadNote;

    /// <summary>A word that reads back as itself: nothing that separates words, and no <c>&gt;</c> to close the comment.</summary>
    public static bool Writable(string word) => word.Length > 0 && !word.Any(ch => IsSeparator(ch) || ch == '>');

    private static bool IsSeparator(char ch) => char.IsWhiteSpace(ch) || ch == ',';

    private static int WordsEnd(string text, Directive d)
    {
        var at = d.To;
        while (at > d.From && char.IsWhiteSpace(text[at - 1])) at--;
        return at;
    }

    private static string Comment(string word) => $"<!-- cspell:ignore {word} -->";
}
