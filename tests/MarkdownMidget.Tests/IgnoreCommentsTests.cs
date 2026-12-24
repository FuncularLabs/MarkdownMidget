using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using MarkdownMidget.Spelling;
using Xunit;

namespace MarkdownMidget.Tests;

/// <summary>
/// Words to ignore kept in the document (IgnoreComments): the one reader both views use, the edits Ignore in This Document makes, and
/// the spell filter. The editor's half reads the same table (editor-src/test/ignore-words.test.mjs); the menu and the bridge are IGN rows.
/// </summary>
public class IgnoreCommentsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "mm-ignore-tests-" + Guid.NewGuid().ToString("N"));

    public IgnoreCommentsTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    private static List<string> SourceWords(string md) =>
        IgnoreComments.Words(md, IgnoreComments.Find(md, MarkdownCodeRanges.Find(md))).ToList();

    private static string Apply(string md, (int At, string Text)? add) =>
        add is { } a ? md.Insert(a.At, a.Text) : throw new Xunit.Sdk.XunitException("no edit");

    public static TheoryData<string, string, string[], string[]> SharedCases()
    {
        // Linked from editor-src/test/fixtures, which the editor's test reads too: a case only one view reads right is the divergence.
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ignore-comments.json")));
        var data = new TheoryData<string, string, string[], string[]>();
        foreach (var c in doc.RootElement.GetProperty("cases").EnumerateArray())
            data.Add(c.GetProperty("name").GetString()!, c.GetProperty("md").GetString()!,
                     c.GetProperty("html").EnumerateArray().Select(e => e.GetString()!).ToArray(),
                     c.GetProperty("words").EnumerateArray().Select(e => e.GetString()!).ToArray());
        return data;
    }

    [Theory]
    [MemberData(nameof(SharedCases))]
    public void BothViewsReadTheSameWords_FourPrefixesAnyCase_NotFromCodeUnclosedOrOtherDirectives(string name, string md, string[] html, string[] words)
    {
        Assert.True(words.SequenceEqual(SourceWords(md)), $"{name}: the source view reads [{string.Join(", ", SourceWords(md))}]");
        Assert.True(words.SequenceEqual(IgnoreComments.Words(html)), $"{name}: the formatted view reads [{string.Join(", ", IgnoreComments.Words(html))}]");
    }

    [Fact]
    public void TheDocumentsWordsAreKnownInAnyCaseAndReplacedAtEachCheck_IgnoreAllAndTheDictionaryStayAsTheyWere()
    {
        var path = Path.Combine(_dir, "dictionary.txt");
        var spell = new SpellService(path);
        spell.AddToDictionary("Funcular");
        spell.IgnoreAll("Pelorus");

        spell.SetDocumentWords(SourceWords("Text\n\n<!-- cspell:ignore Hamill -->\n"));
        Assert.True(spell.IsKnown("HAMILL"));
        Assert.True(spell.IsKnown("hamill"));

        spell.SetDocumentWords(SourceWords("Text\n\n<!-- cspell:ignore Hamil -->\n"));   // the comment edited, or another document opened
        Assert.False(spell.IsKnown("Hamill"));
        Assert.True(spell.IsKnown("Hamil"));
        spell.SetDocumentWords([]);
        Assert.False(spell.IsKnown("Hamil"));

        Assert.True(spell.IsKnown("Funcular"));
        Assert.True(spell.IsKnown("Pelorus"));
        Assert.Equal(["Funcular"], File.ReadAllLines(path));   // the document's words never reach the dictionary
    }

    [Theory]
    [InlineData("<!-- cspell:ignore b1 -->", "<!-- cspell:ignore b1 zork -->")]
    [InlineData("<!--cspell:ignore b1-->", "<!--cspell:ignore b1 zork-->")]
    [InlineData("<!-- CSPELL:IGNORE -->", "<!-- CSPELL:IGNORE zork -->")]
    [InlineData("<!--\n  cspell:ignore b1,\n  b2\n-->", "<!--\n  cspell:ignore b1,\n  b2 zork\n-->")]
    public void ANewWordGoesAtTheEndOfTheLastIgnoreCommentOutsideCode(string last, string after)
    {
        var md = $"<!-- cspell:ignore a1 -->\n\nText\n\n{last}\n\n<!-- cspell:words w1 -->\n\n```\n<!-- cspell:ignore fenced -->\n```\n";
        Assert.Equal(md.Replace(last, after, StringComparison.Ordinal), Apply(md, IgnoreComments.Insertion(md, MarkdownCodeRanges.Find(md), "zork")));
    }

    [Theory]   // code the code ranges miss: the word goes into a comment that starts a line, or a new one, never into the code
    [InlineData("> ```\n> <!-- cspell:ignore x -->\n> ```\n", "> ```\n> <!-- cspell:ignore x -->\n> ```\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("- item\n\n      ```\n      <!-- cspell:ignore x -->\n      ```\n", "- item\n\n      ```\n      <!-- cspell:ignore x -->\n      ```\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("    <!-- cspell:ignore x -->\n", "    <!-- cspell:ignore x -->\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("<!-- cspell:ignore a1 -->\n\n> <!-- cspell:ignore x -->\n", "<!-- cspell:ignore a1 zork -->\n\n> <!-- cspell:ignore x -->\n")]
    public void NoWordGoesIntoACommentThatDoesNotStartALine_TheCodeRangesMissCodeInQuotesListsAndIndents(string md, string expected) =>
        Assert.Equal(expected, Apply(md, IgnoreComments.Insertion(md, MarkdownCodeRanges.Find(md), "zork")));

    [Theory]
    [InlineData("", "<!-- cspell:ignore zork -->\n")]
    [InlineData("Para", "Para\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("Para\n", "Para\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("- item\n\n", "- item\n\n<!-- cspell:ignore zork -->\n\n")]
    [InlineData("- item\n  \n", "- item\n\n<!-- cspell:ignore zork -->\n  \n")]
    [InlineData("- item\n\n    ", "- item\n\n<!-- cspell:ignore zork -->\n\n    ")]   // the last line indented, as Enter leaves it
    [InlineData("Text\n\n<!-- cspell:words w1 -->\n", "Text\n\n<!-- cspell:words w1 -->\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("Text\n\n```\n<!-- cspell:ignore fenced -->\n```\n", "Text\n\n```\n<!-- cspell:ignore fenced -->\n```\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("1. Step one\n\n   ```bash\n   npm i\n   ```\n", "1. Step one\n\n   ```bash\n   npm i\n   ```\n\n<!-- cspell:ignore zork -->\n")]
    [InlineData("A\r\nB\r\n", "A\r\nB\r\n\r\n<!-- cspell:ignore zork -->\r\n")]
    [InlineData("A\r\nB", "A\r\nB\r\n\r\n<!-- cspell:ignore zork -->\r\n")]
    public void WithNoIgnoreCommentTheWordGoesInANewOneAfterTheLastLineOfText_OutsideCode_AndTheNextWordJoinsIt(string md, string expected)
    {
        var after = Apply(md, IgnoreComments.Insertion(md, MarkdownCodeRanges.Find(md), "zork"));
        Assert.Equal(expected, after);
        var again = Apply(after, IgnoreComments.Insertion(after, MarkdownCodeRanges.Find(after), "blorp"));
        Assert.Equal(after.Replace("zork", "zork blorp", StringComparison.Ordinal), again);
        Assert.Equal(["zork", "blorp"], SourceWords(again).TakeLast(2));
    }

    [Theory]   // what the code ranges take for a fence left open at the end, nested or not, real or not: a comment anywhere could move text
    [InlineData("Text\n\n```js\nx\n")]
    [InlineData("```\nx")]
    [InlineData("1. Step one\n\n   ```bash\n   npm i\n")]
    [InlineData("- item\n  ```\n  code")]
    [InlineData("```\nx\n```\n\n~~~\n")]
    [InlineData("Text\n\n<!-- open\n")]                 // a comment left open would take the new one into it (C7)
    [InlineData("Text\r\n\r\n<!-- open\r\nstill open")]
    public void WhenTheTextEndsInAnOpenFenceOrComment_TheSourceViewLeavesItAsItIsAndSaysWhy(string md)
    {
        var code = MarkdownCodeRanges.Find(md);
        Assert.Null(IgnoreComments.Insertion(md, code, "zork"));
        Assert.Equal(IgnoreComments.NotReadNote, IgnoreComments.NoEditNote(IgnoreComments.Words(md, IgnoreComments.Find(md, code)), "zork"));
    }

    [Theory]   // none of these ends in an open block, as the formatted view reads them (C11)
    [InlineData("Run this:\n```npm i```\nthen zork.\n")]                     // backticks in the info string: inline code, no fence
    [InlineData("```npm i``` first\n\n```\ncode\n```\n")]                   // and a bare fence after it opens, not closes
    [InlineData("~~~\ncode\n~~~~\nThen zork.\n")]                            // a longer closer closes
    [InlineData("---\ntitle: x\n```\n---\n\nText zork\n")]                   // front matter is not markdown
    [InlineData("---\r\ntitle: x\r\n```\r\n---\r\n\r\nText zork\r\n")]
    [InlineData("a <!-- b\n")]                                               // running text: the blank line ends it
    public void TextThatEndsOutsideAnyBlock_GetsTheNewComment(string md)
    {
        var nl = md.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        Assert.Equal(md + nl + "<!-- cspell:ignore zork -->" + nl, Apply(md, IgnoreComments.Insertion(md, MarkdownCodeRanges.Find(md), "zork")));
    }

    [Fact]
    public void TheFormattedViewAddsNoCommentAfterOneLeftOpen_AndSaysWhy()
    {
        string[] html = ["<!-- cspell:ignore a1 -->", "<!-- open\n\nmore\n"];   // an html block left open runs to the end
        Assert.Equal(("<!-- cspell:ignore a1 -->", "<!-- cspell:ignore a1 zork -->"), IgnoreComments.Update(html, "zork"));
        Assert.Null(IgnoreComments.Update(["<!-- cspell:words w1 -->", "<!-- open\n"], "zork"));
        Assert.Equal(IgnoreComments.NotReadNote, IgnoreComments.NoEditNote(IgnoreComments.Words(["<!-- open\n"]), "zork"));
        Assert.Equal((null, "<!-- cspell:ignore zork -->"), IgnoreComments.Update(["<!-- closed -->", "<br>"], "zork"));
    }

    [Theory]   // the item is greyed out for a word that can't be written, and its tooltip says why (C8)
    [InlineData("a,b", false, true)]
    [InlineData("x>", false, true)]
    [InlineData("zork", false, false)]
    [InlineData("zork", true, false)]
    public void TheItemsTooltipSaysWhyItIsGreyedOut(string word, bool readOnly, bool unwritable)
    {
        var tip = MainWindow.IgnoreInDocumentTip(word, readOnly);
        Assert.StartsWith("Saved in this document", tip, StringComparison.CurrentCulture);
        Assert.Equal(unwritable, tip.Contains("a comma or a >", StringComparison.Ordinal));
        Assert.Equal(readOnly, tip.EndsWith("The document is read-only.", StringComparison.Ordinal));
    }

    [Theory]   // the item is greyed out for these, and a word already listed is not flagged: no note
    [InlineData("a,b")]
    [InlineData("x>")]
    [InlineData("Hamill")]
    public void NoNoteWhenTheWordCantBeWrittenOrIsListedAlready(string word) =>
        Assert.Null(IgnoreComments.NoEditNote(["hamill"], word));

    [Theory]
    [MemberData(nameof(SharedCases))]
    public void TheSourceViewReadsWindowsLineEndingsAsItReadsUnixOnes(string name, string md, string[] html, string[] words)
    {
        _ = html;
        Assert.True(words.SequenceEqual(SourceWords(md.Replace("\n", "\r\n", StringComparison.Ordinal))), name);
    }

    [Fact]
    public void TheFormattedViewChangesTheLastValueWithAnIgnoreComment_OrAddsANewOne()
    {
        string[] html = ["<!-- cspell:ignore a1 -->", "<!-- cspell:ignore b1 --><!-- note -->", "<!-- cspell:words w1 -->", "<br>"];
        Assert.Equal(("<!-- cspell:ignore b1 --><!-- note -->", "<!-- cspell:ignore b1 zork --><!-- note -->"), IgnoreComments.Update(html, "zork"));
        Assert.Equal((null, "<!-- cspell:ignore zork -->"), IgnoreComments.Update(["<!-- cspell:words w1 -->"], "zork"));
        Assert.Equal((null, "<!-- cspell:ignore zork -->"), IgnoreComments.Update([], "zork"));
    }

    [Theory]
    [InlineData("O'Brien")]
    [InlineData("O’Brien")]
    [InlineData("don’t")]
    [InlineData("‘tis")]
    [InlineData("state-of-the-artz")]
    [InlineData("re-")]
    [InlineData("naïve")]
    public void TheWordAsWrittenReadsBackAsTheWordFlagged_ApostrophesCurlyQuotesAndHyphensIncluded(string word)
    {
        Assert.Equal([word], SourceWords(Apply("Text\n", IgnoreComments.Insertion("Text\n", [], word))));
        const string tight = "<!--cspell:ignore a1-->";   // no space before the close: a trailing hyphen meets it
        Assert.Equal(["a1", word], SourceWords(Apply(tight, IgnoreComments.Insertion(tight, [], word))));
        Assert.Equal(["a1", word], IgnoreComments.Words([IgnoreComments.Update([tight], word)!.Value.Value]));
    }

    [Theory]
    [InlineData("two words")]
    [InlineData("a,b")]
    [InlineData("x-->")]
    [InlineData("")]
    [InlineData("hamill")]   // listed already, in another case
    public void AWordAlreadyListedOrThatCouldNotReadBackMakesNoEdit(string word)
    {
        const string md = "<!-- cspell:words Hamill -->\n\n<!-- cspell:ignore a1 -->\n";
        Assert.Null(IgnoreComments.Insertion(md, [], word));
        Assert.Null(IgnoreComments.Update(["<!-- cspell:words Hamill -->", "<!-- cspell:ignore a1 -->"], word));
    }

    [Fact]
    public void TheSourceViewDropsHitsInsideADirectiveComment_AndKeepsProseAndOtherComments()
    {
        const string md = "Teh <!-- cspell:ignore Hamill --> and <!-- a nother note --> end";
        List<(int Start, int Length)> hits = [(0, 3), (md.IndexOf("cspell", StringComparison.CurrentCulture), 6), (md.IndexOf("Hamill", StringComparison.CurrentCulture), 6), (md.IndexOf("nother", StringComparison.CurrentCulture), 6)];
        Assert.Equal([hits[0], hits[3]], IgnoreComments.Outside(hits, IgnoreComments.Find(md, [])));
        Assert.Same(hits, IgnoreComments.Outside(hits, []));
    }
}
