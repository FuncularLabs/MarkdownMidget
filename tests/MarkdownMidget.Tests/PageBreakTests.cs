using System.IO;
using System.Linq;
using System.Windows.Input;
using System.Xml.Linq;
using Xunit;

namespace MarkdownMidget.Tests;

/// <summary>
/// Format ▸ Page Break (PageBreak): the source view's edit, where it is refused, when the item is enabled, and the menu item and
/// shortcut. The formatted view's insert, its marker and printing are editor-src/test/pagebreak.test.mjs; the undo unit in the real
/// source editor is in SourceFormatTests.
/// </summary>
public class PageBreakTests
{
    private static string Apply(string text, int caret) =>
        PageBreak.Insertion(text, caret) is { } edit ? text.Insert(edit.At, edit.Text) : throw new Xunit.Sdk.XunitException("no edit");

    [Theory]
    [InlineData("a\nb\n", 0, "a\n\n<!-- pagebreak -->\n\nb\n")]
    [InlineData("abc\ndef\n", 1, "abc\n\n<!-- pagebreak -->\n\ndef\n")]
    [InlineData("a\n\nb\n", 0, "a\n\n<!-- pagebreak -->\n\nb\n")]
    [InlineData("a\n\nb\n", 2, "a\n\n<!-- pagebreak -->\n\nb\n")]
    [InlineData("a", 1, "a\n\n<!-- pagebreak -->\n")]
    [InlineData("a\n", 2, "a\n\n<!-- pagebreak -->\n")]
    [InlineData("a\n\n", 3, "a\n\n<!-- pagebreak -->\n")]
    [InlineData("", 0, "<!-- pagebreak -->\n")]
    [InlineData("\n\nb\n", 0, "\n<!-- pagebreak -->\n\nb\n")]
    [InlineData("a\r\nb\r\n", 0, "a\r\n\r\n<!-- pagebreak -->\r\n\r\nb\r\n")]
    [InlineData("```\ncode\n```\nafter\n", 12, "```\ncode\n```\n\n<!-- pagebreak -->\n\nafter\n")]
    [InlineData("Some `<!-- x -->` code\nnext\n", 3, "Some `<!-- x -->` code\n\n<!-- pagebreak -->\n\nnext\n")]
    public void SourceInsert_GoesOnItsOwnLineAfterTheCaretLine_WithBlankLinesAround(string text, int caret, string expected) =>
        Assert.Equal(expected, Apply(text, caret));

    [Fact]
    public void SourceInsert_PutsTheCaretAfterTheMarkerAndItsBlankLine()
    {
        var edit = PageBreak.Insertion("a\nb\n", 0)!.Value;
        Assert.Equal(edit.At + edit.Text.Length, edit.Caret);
        Assert.Equal("b\n", "a\n\n<!-- pagebreak -->\n\nb\n"[edit.Caret..]);
    }

    [Theory]
    [InlineData("```\ncode\nmore\n```\n", 5)]               // in the body
    [InlineData("```js\ncode\n```\n", 2)]                    // on the opening line: the line after it is code
    [InlineData("text\n```\ncode never closed\n", 12)]       // a fence left open runs to the end
    [InlineData("~~~\ncode\n~~~\n", 5)]
    [InlineData("- item\n\n  ```\n  code\n  ```\n", 17)]     // a fence in a list item
    [InlineData("> ```\n> code\n> ```\n", 8)]                // a fence in a quote
    [InlineData("---\ntitle: x\n---\nbody\n", 5)]            // front matter
    [InlineData("<!--\na comment\n-->\n", 6)]                // a comment left open on the line
    [InlineData("para\n\n    code\n    more\n\nafter\n", 8)] // indented code
    [InlineData("| a |\n| - |\n| b |\n| c |\n", 1)]          // a table's header row
    [InlineData("| a |\n| - |\n| b |\n| c |\n", 7)]          // its delimiter row
    [InlineData("| a |\n| - |\n| b |\n| c |\n", 13)]         // a middle row
    [InlineData("| a |\n| - |\n| b |\n| c |\n", 19)]         // the last row, still in the table
    [InlineData("plain\n| - |\nrow\n", 1)]                  // a header with no pipe heads a table too
    public void SourceInsert_IsRefusedInsideCode_OrATable(string text, int caret) =>
        Assert.Null(PageBreak.Insertion(text, caret));

    [Theory]
    [InlineData("| a |\n| - |\n| b |\n\nafter\n", 18, "| a |\n| - |\n| b |\n\n<!-- pagebreak -->\n\nafter\n")]
    [InlineData("| a |\n| - |\n| b |\n\nafter\n", 20, "| a |\n| - |\n| b |\n\nafter\n\n<!-- pagebreak -->\n")]
    [InlineData("    code\nafter\n", 10, "    code\nafter\n\n<!-- pagebreak -->\n")]
    [InlineData("a | b\n\nnext\n", 1, "a | b\n\n<!-- pagebreak -->\n\nnext\n")]   // a pipe in text is no table
    public void SourceInsert_AfterATableOrIndentedCode_StillInserts(string text, int caret, string expected) =>
        Assert.Equal(expected, Apply(text, caret));

    [Fact]
    public void CanInsert_IsFalseInALockedWindow_InBothViews()
    {
        Assert.False(PageBreak.CanInsert(locked: true, sourceMode: true, "a\n", 0, formattedAllows: true));
        Assert.False(PageBreak.CanInsert(locked: true, sourceMode: false, "", 0, formattedAllows: true));
    }

    [Fact]
    public void CanInsert_SourceView_FollowsTheFenceRule()
    {
        Assert.True(PageBreak.CanInsert(locked: false, sourceMode: true, "a\n", 0, formattedAllows: false));
        Assert.False(PageBreak.CanInsert(locked: false, sourceMode: true, "```\ncode\n```\n", 5, formattedAllows: true));
    }

    [Fact]
    public void CanInsert_FormattedView_FollowsTheEditorsAnswer()
    {
        Assert.True(PageBreak.CanInsert(locked: false, sourceMode: false, "", 0, formattedAllows: true));
        Assert.False(PageBreak.CanInsert(locked: false, sourceMode: false, "", 0, formattedAllows: false));
    }

    [Fact]
    public void Shortcut_IsCtrlShiftEnter()
    {
        Assert.Equal(Key.Enter, PageBreak.Gesture.Key);
        Assert.Equal(ModifierKeys.Control | ModifierKeys.Shift, PageBreak.Gesture.Modifiers);
        Assert.Equal("Ctrl+Shift+Enter", PageBreak.Gesture.DisplayString);
    }

    [Fact]
    public void MenuItem_SitsRightAfterHorizontalRule_WithTheShortcutAndHandler()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var xaml = XDocument.Parse(RepoSources.Read("src", "MarkdownMidget", "MainWindow.xaml"));
        var format = xaml.Descendants().Single(e => e.Name.LocalName == "MenuItem" && (string?)e.Attribute(x + "Name") == "FormatMenu");
        var items = format.Elements().ToList();
        var rule = items.FindIndex(e => (string?)e.Attribute("Header") == "_Horizontal Rule");
        Assert.True(rule >= 0, "no Format ▸ Horizontal Rule");
        var next = items[rule + 1];
        Assert.Equal("MenuItem", next.Name.LocalName);
        Assert.Equal("_Page Break", (string?)next.Attribute("Header"));
        Assert.Equal(PageBreak.GestureText, (string?)next.Attribute("InputGestureText"));
        Assert.Equal("PageBreak_Click", (string?)next.Attribute("Click"));
        Assert.Equal("MenuPageBreakItem", (string?)next.Attribute(x + "Name"));
        Assert.Equal("FormatMenu_Opened", (string?)format.Attribute("SubmenuOpened"));
    }
}
