using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace MarkdownMidget.Tests;

/// <summary>
/// The host's half of the selection carried across the view switch (<see cref="ViewSelection"/>): a source-box selection as markdown
/// lines, columns and line texts for the editor, and the editor's answer back as a source-box selection, checked against the text the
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
    private static (int, int, string) Of(JsonElement p) => (p.GetProperty("line").GetInt32(), p.GetProperty("col").GetInt32(), p.GetProperty("text").GetString()!);

    [Fact]
    public void TheSourceSelectionGoesToTheEditorAsLinesColumnsAndTheirText()
    {
        var bold = Text.IndexOf("bold", StringComparison.Ordinal);
        var forward = ViewSelection.ForEditor(Text, bold, 4, caret: bold + 4);
        Assert.Equal((3, 7, "Some **bold** text"), Of(Place(forward, "anchor")));
        Assert.Equal((3, 11, "Some **bold** text"), Of(Place(forward, "head")));

        var backward = ViewSelection.ForEditor(Text, bold, 4, caret: bold);   // selected right to left: the anchor is the far end
        Assert.Equal((3, 11, "Some **bold** text"), Of(Place(backward, "anchor")));
        Assert.Equal((3, 7, "Some **bold** text"), Of(Place(backward, "head")));

        var caret = ViewSelection.ForEditor(Text, Text.Length, 0, caret: Text.Length);
        Assert.Equal((4, 4, "last"), Of(Place(caret, "anchor")));
        Assert.Equal((4, 4, "last"), Of(Place(caret, "head")));

        Assert.Equal((2, 0, ""), Of(Place(ViewSelection.ForEditor(Text, 9, 0, 9), "head")));          // just past a CRLF: the next line's start
        Assert.Equal((1, 7, "# Title"), Of(Place(ViewSelection.ForEditor(Text, 8, 0, 8), "head")));   // between its CR and LF: the line's end
        Assert.Equal((4, 4, "last"), Of(Place(ViewSelection.ForEditor(Text, 999, 5, 999), "head")));   // clamped to the text
    }

    [Fact]
    public void TheEditorsPlacesBecomeTheSameCharactersInTheTextShown()
    {
        const string shown = "Intro\n\nSome **bold** text\n";
        const string line = "\"text\":\"Some **bold** text\"";
        Assert.Equal((shown.IndexOf("bold", StringComparison.Ordinal), 4),
            ViewSelection.FromEditor($"{{\"lines\":4,\"anchor\":{{\"line\":3,\"col\":7,{line}}},\"head\":{{\"line\":3,\"col\":11,{line}}}}}", shown));
        Assert.Equal((shown.IndexOf("bold", StringComparison.Ordinal), 4),   // right to left: the same characters
            ViewSelection.FromEditor($"{{\"lines\":4,\"anchor\":{{\"line\":3,\"col\":11,{line}}},\"head\":{{\"line\":3,\"col\":7,{line}}}}}", shown));
        var crlf = shown.Replace("\n", "\r\n", StringComparison.Ordinal);   // the same lines with CRLF breaks: indices move past each CR
        Assert.Equal((crlf.IndexOf("bold", StringComparison.Ordinal), 4),
            ViewSelection.FromEditor($"{{\"lines\":4,\"anchor\":{{\"line\":3,\"col\":7,{line}}},\"head\":{{\"line\":3,\"col\":11,{line}}}}}", crlf));
        Assert.Equal((shown.IndexOf("Some", StringComparison.Ordinal) + 18, 0),   // a column past its line: the line's end
            ViewSelection.FromEditor($"{{\"lines\":4,\"anchor\":{{\"line\":3,\"col\":99,{line}}},\"head\":{{\"line\":3,\"col\":99,{line}}}}}", shown));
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
                    Assert.Equal((start, length), ViewSelection.FromEditor(answer.ToJsonString(), Text));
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
    [InlineData("{\"lines\":3,\"anchor\":{\"line\":1,\"col\":0,\"text\":\"a\"},\"head\":{\"line\":1,\"col\":0,\"text\":\"a\"}}")]    // another text's numbering: 3 lines, not 2
    [InlineData("{\"lines\":2,\"anchor\":{\"line\":1,\"col\":1.5,\"text\":\"a\"},\"head\":{\"line\":1,\"col\":0,\"text\":\"a\"}}")]  // not a column
    [InlineData("{\"lines\":2,\"anchor\":{\"line\":7,\"col\":0,\"text\":\"a\"},\"head\":{\"line\":7,\"col\":0,\"text\":\"a\"}}")]    // no such line
    [InlineData("{\"lines\":2,\"anchor\":{\"line\":-1,\"col\":0,\"text\":null},\"head\":{\"line\":0,\"col\":0,\"text\":null}}")]
    [InlineData("{\"lines\":2,\"head\":{\"line\":1,\"col\":0,\"text\":\"a\"}}")]                                                     // one end missing
    public void AnAnswerForAnotherTextOrNoAnswerLeavesTheSwitchAsItWas(string? answer) =>
        Assert.Null(ViewSelection.FromEditor(answer, "a\nb"));

    [Fact]
    public void AnEndOnALineThatReadsDifferentlyHereIsTheHeadsLineOnly()
    {
        const string answer = "{\"lines\":2,\"anchor\":{\"line\":1,\"col\":1,\"text\":\"a\"},\"head\":{\"line\":2,\"col\":3,\"text\":\"bee\"}}";
        Assert.Equal((2, 0), ViewSelection.FromEditor(answer, "a\nb"));
    }

    [Fact]
    public void TheSwitchScriptsAskForTheSelectionAndHandItBack()
    {
        Assert.Equal("JSON.stringify(window.MDM.selectionForSource())", EditorScripts.SelectionForSource);
        var places = ViewSelection.ForEditor("a \"b\"\u2028", 0, 1, 1);
        Assert.Equal($"window.MDM.selectFromSource({places})", EditorScripts.SelectFromSource(places));
        Assert.DoesNotContain("\u2028", places, StringComparison.Ordinal);   // escaped: a raw line separator would end the script's line in an older engine
        using var parsed = JsonDocument.Parse(places);
        Assert.Equal("a \"b\"\u2028", parsed.RootElement.GetProperty("anchor").GetProperty("text").GetString());
    }
}
