using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace MarkdownMidget.Tests;

/// <summary>
/// The host's half of the selection carried across the view switch (<see cref="ViewSelection"/>): a source-box selection as markdown
/// lines, columns and line checks for the editor, and the editor's answer back as a source-box selection, checked against the text the
/// box shows. The editor's half, a rendered line against its markdown line, is editor-src/test/line-align.test.mjs and
/// view-switch.test.mjs; the window's wiring is on the manual-check list (TEST-PLAN SEL rows).
/// </summary>
public class ViewSelectionTests
{
    [Theory]
    [InlineData("", 1)]
    [InlineData("a", 1)]
    [InlineData("a\n", 2)]
    [InlineData("a\r\nb", 2)]
    [InlineData("a\rb\nc\r\n", 4)]
    [InlineData("\r\n\r\n", 3)]
    [InlineData("\n\r", 3)]                 // LF then a lone CR: two breaks, as the editor's /\r\n|\r|\n/ reads them
    public void LinesAreCountedAsTheEditorCountsThem(string text, int lines) => Assert.Equal(lines, ViewSelection.LineCount(text));

    private const string Text = "# Title\r\n\r\nSome **bold** text\rlast";

    private static JsonElement Place(string json, string end) => JsonDocument.Parse(json).RootElement.GetProperty(end);
    private static (int, int, int, uint) Of(JsonElement p) =>
        (p.GetProperty("line").GetInt32(), p.GetProperty("col").GetInt32(), p.GetProperty("len").GetInt32(), p.GetProperty("hash").GetUInt32());
    private static (int, int, int, uint) At(int line, int col, string text) => (line, col, text.Length, ViewSelection.Hash(text));
    private static object P(int line, int col, string text) => new { line, col, len = text.Length, hash = ViewSelection.Hash(text) };
    private static string Answer(int lines, object anchor, object head) => JsonSerializer.Serialize(new { lines, anchor, head });

    [Fact]
    public void TheSourceSelectionGoesToTheEditorAsLinesColumnsAndTheirChecks()
    {
        var bold = Text.IndexOf("bold", StringComparison.Ordinal);
        var forward = ViewSelection.ForEditor(Text, bold, 4, caret: bold + 4);
        Assert.Equal(At(3, 7, "Some **bold** text"), Of(Place(forward, "anchor")));
        Assert.Equal(At(3, 11, "Some **bold** text"), Of(Place(forward, "head")));

        var backward = ViewSelection.ForEditor(Text, bold, 4, caret: bold);   // selected right to left: the anchor is the far end
        Assert.Equal(At(3, 11, "Some **bold** text"), Of(Place(backward, "anchor")));
        Assert.Equal(At(3, 7, "Some **bold** text"), Of(Place(backward, "head")));

        var caret = ViewSelection.ForEditor(Text, Text.Length, 0, caret: Text.Length);
        Assert.Equal(At(4, 4, "last"), Of(Place(caret, "anchor")));
        Assert.Equal(At(4, 4, "last"), Of(Place(caret, "head")));

        Assert.Equal(At(2, 0, ""), Of(Place(ViewSelection.ForEditor(Text, 9, 0, 9), "head")));          // just past a CRLF: the next line's start
        Assert.Equal(At(1, 7, "# Title"), Of(Place(ViewSelection.ForEditor(Text, 8, 0, 8), "head")));   // between its CR and LF: the line's end
        Assert.Equal(At(4, 4, "last"), Of(Place(ViewSelection.ForEditor(Text, 999, 5, 999), "head")));   // clamped to the text
    }

    [Fact]
    public void TheLineCheckIsTheEditorsFnv1aValueForValueAndTheAnswerStaysSmall()
    {
        // The same values editor-src/test/line-align.test.mjs pins for lineHash: FNV-1a over UTF-16 code units.
        var zwj = char.ConvertFromUtf32(0x1F469) + (char)0x200D + char.ConvertFromUtf32(0x1F4BB);
        Assert.Equal(new uint[] { 2166136261, 57478624, 2625711493, 1505793045 },
            new[] { "", "# Title", "a" + zwj, "x" + (char)0xD83D + "y" }.Select(s => ViewSelection.Hash(s)).ToArray());
        Assert.Equal(1043048946u, Of(Place(ViewSelection.ForEditor("a\r\nbc", 5, 0, 5), "head")).Item4);   // "bc", split at the CRLF
        var picture = "![](data:image/png;base64," + new string('A', 1_000_000) + ")";
        Assert.True(ViewSelection.ForEditor(picture, 3, 500_000, 3).Length < 200);   // no line's text crosses the bridge (F4)
    }

    [Fact]
    public void TheEditorsPlacesBecomeTheSameCharactersInTheTextShown()
    {
        const string shown = "Intro\n\nSome **bold** text\n", line = "Some **bold** text";
        var bold = shown.IndexOf("bold", StringComparison.Ordinal);
        Assert.Equal((bold, bold + 4), ViewSelection.FromEditor(Answer(4, P(3, 7, line), P(3, 11, line)), shown));
        Assert.Equal((bold + 4, bold), ViewSelection.FromEditor(Answer(4, P(3, 11, line), P(3, 7, line)), shown));   // right to left
        var crlf = shown.Replace("\n", "\r\n", StringComparison.Ordinal);   // the same lines with CRLF breaks: indices move past each CR
        Assert.Equal((bold + 2, bold + 6), ViewSelection.FromEditor(Answer(4, P(3, 7, line), P(3, 11, line)), crlf));
        Assert.Equal((bold + 11, bold + 11), ViewSelection.FromEditor(Answer(4, P(3, 99, line), P(3, 99, line)), shown));   // past its line: the end
    }

    [Fact]
    public void EverySourceSelectionComesBackFromTheEditorsAnswerAsItWas()
    {
        for (var start = 0; start <= Text.Length; start++)
        {
            for (var length = 0; start + length <= Text.Length; length++)
            {
                if (InsideCrLf(start) || InsideCrLf(start + length)) continue;   // AvalonEdit never puts a caret there
                foreach (var caret in new[] { start, start + length })
                {
                    var answer = JsonNode.Parse(ViewSelection.ForEditor(Text, start, length, caret))!.AsObject();
                    answer["lines"] = ViewSelection.LineCount(Text);   // an answer is the same places with the numbering's line count
                    Assert.Equal((caret == start ? start + length : start, caret), ViewSelection.FromEditor(answer.ToJsonString(), Text));
                }
            }
        }
        static bool InsideCrLf(int i) => i > 0 && i < Text.Length && Text[i - 1] == '\r' && Text[i] == '\n';
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("[1,2]")]
    [InlineData("{\"lines\":3,\"anchor\":{\"line\":1,\"col\":0,\"len\":1,\"hash\":0},\"head\":{\"line\":1,\"col\":0,\"len\":1,\"hash\":0}}")]    // another text's numbering: 3 lines, not 2
    [InlineData("{\"lines\":2,\"anchor\":{\"line\":1,\"col\":1.5,\"len\":1,\"hash\":0},\"head\":{\"line\":1,\"col\":0,\"len\":1,\"hash\":0}}")]  // not a column
    [InlineData("{\"lines\":2,\"anchor\":{\"line\":7,\"col\":0,\"len\":1,\"hash\":0},\"head\":{\"line\":7,\"col\":0,\"len\":1,\"hash\":0}}")]    // no such line
    [InlineData("{\"lines\":2,\"anchor\":{\"line\":-1,\"col\":0,\"len\":0,\"hash\":0},\"head\":{\"line\":0,\"col\":0,\"len\":0,\"hash\":0}}")]
    [InlineData("{\"lines\":2,\"head\":{\"line\":1,\"col\":0,\"len\":1,\"hash\":0}}")]                                                         // one end missing
    public void AnAnswerForAnotherTextOrNoAnswerLeavesTheSwitchAsItWas(string? answer) =>
        Assert.Null(ViewSelection.FromEditor(answer, "a\nb"));

    [Fact]
    public void AnEndOnALineThatReadsDifferentlyHereFallsBackToTheHead()
    {
        Assert.Equal((2, 2), ViewSelection.FromEditor(Answer(2, P(1, 1, "a"), P(2, 3, "bee")), "a\nb"));      // the head's line differs: its start
        Assert.Equal((4, 4), ViewSelection.FromEditor(Answer(2, P(1, 1, "z"), P(2, 2, "bee")), "a\nbee"));    // only the anchor's: the head, exactly
    }

    private static readonly string[] AnchorFields = { "line", "col", "len", "hash" };

    [Fact]
    public void TheSwitchScriptsAskForTheSelectionAndHandItBack()
    {
        Assert.Equal("JSON.stringify(window.MDM.selectionForSource())", EditorScripts.SelectionForSource);
        var places = ViewSelection.ForEditor("a \"b\"", 0, 1, 1);
        Assert.Equal($"window.MDM.selectFromSource({places})", EditorScripts.SelectFromSource(places));
        using var parsed = JsonDocument.Parse(places);
        Assert.Equal(AnchorFields, parsed.RootElement.GetProperty("anchor").EnumerateObject().Select(p => p.Name));
    }
}
