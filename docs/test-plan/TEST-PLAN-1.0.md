# Markdown Midget 1.0 test plan

This plan covers every user-facing change going into 1.0.0, 1.0.1, 1.0.2, 1.0.3 and 1.1.1, which adds Copy Picture and Ignore in This Document: everything in `CHANGELOG.md` since `1.0.0-beta1`, a few commits since then with no CHANGELOG bullet (the view pair and the opening card), and block-level source preservation, which applies from the first build that includes it.

Results are tracked by build number in the [run log](#4-run-log). Claude runs and checks off every test marked **Automated (Claude)** and the automated part of every **Both** test. Developers then run the **Human** tests and the human part of **Both** tests.

The test documents are in [`documents/`](documents/). Each test names the ones it uses.

## 1. Setup

### 1.1 Install the build

1. Close every Markdown Midget window.
2. In PowerShell, from the repository root, copy the published build over the installed copy:

   ```powershell
   Copy-Item .\src\MarkdownMidget\bin\Release\publish\framework-dependent\MarkdownMidget.exe "$env:LOCALAPPDATA\Programs\MarkdownMidget\MarkdownMidget.exe"
   ```

3. Start `%LOCALAPPDATA%\Programs\MarkdownMidget\MarkdownMidget.exe`.
4. Open **Help ▸ About Markdown Midget** and check the version and build number (`1.0.…+build.N`). Write them in the run log heading for this run.

### 1.2 Get the test documents

Work on **copies**. Several tests save, and a save from the formatted view can rewrite a file.

1. Copy the fixtures to a working folder. Run this again whenever you need clean copies:

   ```powershell
   Remove-Item "$env:TEMP\mdm-test-copies" -Recurse -Force -ErrorAction SilentlyContinue
   Copy-Item .\docs\test-plan\documents "$env:TEMP\mdm-test-copies" -Recurse
   ```

2. Generate the large documents (Node 18 or later, no packages needed):

   ```powershell
   node .\docs\test-plan\documents\make-large.mjs
   ```

   This writes these files to `%TEMP%\mdm-test-docs`. Don't commit them.
   - `large-600kb.md` (about 600 KB) and `large-3mb.md` (about 3 MB): table- and list-heavy documents with long cells. Every paragraph starts and ends with the misspelling `Qwzxvy`.
   - `drop-01.md` to `drop-12.md`: small documents for drop tests.
   - `picture.png`: a picture for the drop test.
   - `front-matter-bom-crlf.md`: front matter with a UTF-8 byte-order mark and CRLF line endings, for FM-02 and SRC-08. It's generated because the repository allows no committed file to start with a byte-order mark.

3. For the zip test, right-click `drop-01.md` in File Explorer and choose **Compress to ZIP file**.

### 1.3 Timing log

To record timings, start the app from a PowerShell window with `MDM_TIMING` set:

```powershell
$env:MDM_TIMING = '1'
& "$env:LOCALAPPDATA\Programs\MarkdownMidget\MarkdownMidget.exe"
```

Timings are appended to `%TEMP%\MarkdownMidget-timing.log`. Only windows started from that PowerShell window, and the windows they open, write to it. To stop logging, close every Markdown Midget window started from that PowerShell window, and that PowerShell window.

### 1.4 Before each run

- Unless a test says otherwise, start in the formatted view with **View ▸ Line Numbers ▸ Same Setting for Both Views** on.
- Note your saved settings for **View ▸ Line Numbers ▸ Show Line Numbers** and **View ▸ Spell Check**. The BIG tests check that they don't change.
- To compare two files byte for byte, run `fc.exe /b first.md second.md`. "FC: no differences encountered" means they are identical.

### 1.5 How Claude runs the automated items

```powershell
cd editor-src; npm ci; npm test                   # every jsdom test
node --test test\line-map.test.mjs               # one jsdom test file
dotnet test tests\MarkdownMidget.Tests --filter "FullyQualifiedName~LargeDocumentTests"
```

A **fixture round-trip check** loads a fixture into the shipped editor in jsdom (`mountEditor` in `editor-src/test/jsdom-editor.mjs`). It reads the document back as markdown with no edit, or with the one edit the test names, then compares the bytes. A second pass confirms the output is stable. The check runs from a script outside the repository; it adds nothing to the product test suites.

For the WEB tests, a **link replay** takes each link's address as the editor stores it for `links.md` and runs it through the checks in `LinkOpening.TryValidate` on .NET 10.

## 2. Legend

| Execution type | Meaning |
|---|---|
| **Automated (Claude)** | Checked without the app window, by a named jsdom test in `editor-src/test`, a named `dotnet test` in `tests/MarkdownMidget.Tests`, or a fixture round-trip check. |
| **Human** | Needs the real app. The test says why: a WPF menu or dialog, drag and drop, the real clipboard or WebView2 events, how something looks, or how long it feels. |
| **Both** | An automated part, which Claude runs, and a human confirmation in the app. Mark the test PASS only when both parts pass. |

| Result | Meaning |
|---|---|
| **PASS** | Every expected result was seen. |
| **FAIL** | Something differed. Say what in the note, with the case number or line. |
| **BLOCKED** | The test couldn't run, for example because an earlier failure stopped it. Say why. |
| **N/A** | The test doesn't apply to this build, for example SRC tests before source preservation is in. |

## 3. Tests

Areas: [LIN](#lin--line-numbers-go-to-line-and-the-status-bar-10) line numbers · [VIEW](#view--view-pair-and-opening-card) view pair · [SEL](#sel--selection-across-the-view-switch) selection across the switch · [FND](#fnd--find-and-replace-shortcuts) Find and Replace · [TIP](#tip--toolbar-tooltips) toolbar tooltips · [THM](#thm--light-and-dark-mode-themes) themes · [PRN](#prn--printing-with-a-theme) printing · [MRK](#mrk--formatting-marks) formatting marks · [ANC](#anc--heading-links) heading links · [LNK](#lnk--copy-link) Copy Link · [IMG](#img--copy-picture) Copy Picture · [WEB](#web--opening-web-links) web links · [MENU](#menu--submenu-arrows) submenus · [SPL](#spl--spell-check) spell check · [IGN](#ign--words-ignored-in-the-document) words ignored in the document · [PERF](#perf--opening-performance) performance · [SWT](#swt--switching-back-to-the-formatted-view) view switch · [FM](#fm--front-matter) front matter · [TBL](#tbl--tables) tables · [BR](#br--inline-line-breaks) line breaks · [LST](#lst--lists-11) lists · [OPN](#opn--opening-in-a-new-window) opening files · [BIG](#big--large-documents) large documents · [SRC](#src--block-level-source-preservation) source preservation · [INST](#inst--install-and-update) install and update · [DLG](#dlg--file-dialogs) file dialogs

### LIN — Line numbers, Go to Line and the status bar (#10)

#### LIN-01 The status bar shows the line and column
- **Change:** #10, Added: "The cursor's line and column in the status bar" · **Documents:** `line-numbers.md` · **Settings:** any
1. Open the document. Click in "A paragraph after a nested list." (line 25), then in the table cell `3` (line 40).
2. Press Ctrl+E and click the same two places in the source view.
- **Expected:** The status bar shows `Ln 25, Col …` and `Ln 40, Col …` in both views. In the formatted view, Col counts text only, not markdown symbols. An emoji counts as one character.
- **Type:** Both. Automated: `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `LineColumnTests.TheColumnCountsCharactersTheWayAReaderDoes`, and `line-map.test.mjs` "the caret's line in a nested list, a quote, a table and a code block, in both numberings". Human: the real status bar.

#### LIN-02 Margin numbers in both views, per-view setting and toolbar button
- **Change:** #10, Added: "View ▸ Line Numbers … together or per view" · **Documents:** `line-numbers.md` · **Settings:** Show Line Numbers off
1. Turn on **View ▸ Line Numbers ▸ Show Line Numbers**. Press Ctrl+E, then press it again.
2. Turn off **Same Setting for Both Views**. Click the **Line numbers** toolbar button in the source view only. Press Ctrl+E.
3. Close the app, start it again and open the document.
- **Expected:** In step 1, numbers show in both views and the menu tick matches the button. In step 2, the source view has no numbers and the formatted view keeps them. In step 3, both settings are as you left them. The numbers never print.
- **Type:** Both. Automated: `line-map.test.mjs` "the margin numbers top-level blocks and list items … and nothing when off" and "the margin redraws for a setting or a numbering that changed …". Human: the WPF menu, the toolbar button and saved settings.

#### LIN-03 The formatted margin shows block ranges and gap labels
- **Change:** #10, Added: "its margin shows every line once" · **Documents:** `line-numbers.md` · **Settings:** Show Line Numbers on
1. Open the document in the formatted view and read the margin from top to bottom.
- **Expected:** Every line from 1 to the end shows exactly once, in order. Examples: the paragraph is `3–4`, the gap `5–7` is labelled, the code block is `10–14`, the empty fence is `16–17`, the table is `37–40`, and the HTML block is `42–45`. Under the rule and the table, the gap's lines lead the next block's range. The nested quote item's range stops at its own last line, and the paragraph after it has its own. No two labels overlap.
- **Type:** Both. Automated: `line-map.test.mjs` "a block shows the lines it covers as a range …", "a gap with no room for a label …", "a block after a nested list in a quote or a list item has its own range …", and "the margin shows every line of … once and in order …". Human: the layout and overlap in WebView2.

#### LIN-04 Ctrl+G reaches every line, including blank lines and fences
- **Change:** #10, Added: "Go to Line reaches every line in the formatted view too" · **Documents:** `line-numbers.md` · **Settings:** formatted view
1. Press Ctrl+G, type `6` and press Enter. Repeat for lines 10, 17, 33, 38, 44, 52 and 59.
2. After each one, look at the status bar and the title bar.
- **Expected:** The status bar reads `Ln N, Col 1` for each line you asked for. It keeps that reading until you move, type or save. The caret sits in or next to the nearest block. The title gains no `*`.
- **Type:** Both. Automated: `line-map.test.mjs` "Go to Line N reads Ln N for every line …", "a line with no place of its own reads as itself …", "Go to Line on a rule selects the rule …", and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse`. Human: the dialog and the status bar.

#### LIN-05 Numbers match the file on disk until you edit
- **Change:** #10 · **Documents:** `line-numbers.md` · **Settings:** Show Line Numbers on
1. Open the document in Notepad and in the app. Compare the lines of "Three blank lines…", the table and "Last paragraph…".
2. In the app, add a word to the last paragraph and save. Reopen the saved file in Notepad and compare again.
- **Expected:** Before the edit, the app's numbers match Notepad's. After the save, they match the saved file.
- **Type:** Both. Automated: `line-map.test.mjs` "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save, the numbers are the saved markdown's". Human: the comparison with the real file.

#### LIN-06 End-of-file tables, fences and empty fences count right
- **Change:** #10 · **Documents:** `line-numbers-eof-table.md`, `line-numbers-eof-fence.md` · **Settings:** Show Line Numbers on
1. Open each document in the formatted view and read the margin. Press Ctrl+G to the last line.
- **Expected:** The table reads `5–7`. The empty fence reads `5–6`, and the last fence reads `8–10`. Go to Line reaches line 7 and line 10.
- **Type:** Both. Automated: `line-map.test.mjs` "a table or a code fence ending a file with no final newline, and an empty code fence, count their own lines …". Human: the margin in WebView2.

#### LIN-07 A theme's `position` on paragraphs and list items leaves the numbers in the margin
- **Change:** Fixed: "Line numbers now stay in the margin whatever `position` a theme gives the document's blocks" · **Documents:** `line-numbers.md` · **Settings:** formatted view; Show Line Numbers on; two custom themes written in step 1 and deleted in step 3; settings.json backed up in step 1 and restored in step 3, because View ▸ Theme saves a theme for the current mode
1. Close every Markdown Midget window. In PowerShell, back up your settings and write two custom themes, one that positions paragraphs and list items and one that puts a filter on them:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.lin7-backup")) { Copy-Item $p "$p.lin7-backup" }
   $c = "$env:LOCALAPPDATA\MarkdownMidget\themes\custom"
   New-Item -ItemType Directory -Force $c | Out-Null
   [IO.File]::WriteAllText("$c\gutter-position.css", ".mdm-prosemirror p, .mdm-prosemirror li { position: relative; }")
   [IO.File]::WriteAllText("$c\gutter-filter.css", ".mdm-prosemirror p, .mdm-prosemirror li { filter: blur(0); }")
   ```

2. Open `line-numbers.md` once, and do everything in that one window (a file open in one window can't open in a second). Turn on **View ▸ Line Numbers ▸ Show Line Numbers** if it is off. Pick **View ▸ Theme ▸ Default** and look at the margin beside the paragraph `3–4`, the list items and their nested items, the quoted items and "A paragraph after a nested list." Pick **Gutter Position** and look again, then **Gutter Filter**.
3. Close every Markdown Midget window, then delete the two themes and put your settings back. If you stop LIN-07 before this step, close every window and run these lines when you stop:

   ```powershell
   Remove-Item "$env:LOCALAPPDATA\MarkdownMidget\themes\custom\gutter-position.css", "$env:LOCALAPPDATA\MarkdownMidget\themes\custom\gutter-filter.css"
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.lin7-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** With **Default** and with **Gutter Position**, every number is in the left margin, right-aligned just short of the text, in the same place in both: none sits over a paragraph's or a list item's first words. With **Gutter Filter**, the numbers of the paragraphs and list items move in over the start of their text, about the width of the margin or more for nested items, while the headings', the code blocks' and the table's stay in the margin. That is the hazard Help's *Writing your own* names (effects belong on backgrounds and `text-shadow`), not a fault.
- **Type:** Both. Automated: `layers.test.mjs` "the line numbers are drawn against the editor, and a theme's position cannot move them off it", and `line-map.test.mjs` "with numbers on, nothing between a number and the editor can be positioned by a theme: …" (three documents). Human: where WebView2 draws the numbers under a real custom theme.

### VIEW — View pair and opening card

#### VIEW-01 The formatted and source buttons on the toolbar
- **Change:** commit 75a9e15 (no CHANGELOG bullet) · **Documents:** `br-forms.md` · **Settings:** formatted view
1. Look at the two view buttons on the toolbar. Click the one that is already pressed.
2. Click the other one. Then press Ctrl+E.
- **Expected:** The button for the showing view is pressed, and clicking it does nothing. Clicking the other one switches views exactly as Ctrl+E does. The buttons and the **View ▸ Edit Markdown Source** tick always agree. The icons are sharp, not blurred.
- **Type:** Human. WPF toolbar state and icon rendering have no test.

#### VIEW-02 The opening card names each phase and suggests the source view
- **Change:** commit 40710b9 (no CHANGELOG bullet) · **Documents:** `large-600kb.md`, `br-forms.md` · **Settings:** formatted view
1. From the "No document open" screen, open `large-600kb.md`. Watch the card.
2. Open `br-forms.md` in a new window.
- **Expected:** The card shows the phases in order: "Reading file…", "Checking encoding…", "Building formatted view…", "Drawing page…". (Opening into the source view shows "Preparing document…" and "Finishing up…" in place of the last two. This test doesn't cover that.) For the large file, it adds a line suggesting the Markdown source view (Ctrl+E), but nothing switches. When the formatted view is showing, the same text appears in the status bar. The small file shows no suggestion.
- **Type:** Both. Automated: `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered_the_source_view_at_or_over_the_threshold`, `A_file_opening_into_the_source_view_is_never_offered_it`. Human: the card and the status bar.

#### VIEW-03 The view pair sits in one faint box, with its icons unchanged
- **Change:** Changed: "The formatted view and Markdown source buttons now sit in one faint box" · **Documents:** `br-forms.md` · **Settings:** formatted view
1. Compare the toolbar with the previous build's, at 100% and 150% display scaling. Hover over and click both view buttons.
2. Switch **View ▸ Theme** between a light and a dark theme, then turn on Windows high contrast.
- **Expected:** A faint rounded box surrounds the two view buttons, with a thin line between them. The icons have the same size and spacing as before, the hover and pressed highlights fill the same area, and the toolbar is at most 2 pixels taller. The box and line stay faint but visible in every colour scheme.
- **Type:** Both. Automated: `ToolBarToggleTests.AGroupedButtonKeepsTheToolbarTemplateAndSize`. Human: how it looks.

### SEL — Selection across the view switch

Open `view-selection.md` from your working copy of the documents. Each case says what to select. Ctrl+E, **View ▸ Edit Markdown Source** and the toolbar's view pair all switch the same way; each row uses more than one of them.

#### SEL-01 The source view selects the same text, inside bold and inside link text, scrolled into view and ready to type
- **Change:** Changed: "Switching views now keeps your selection" · **Documents:** `view-selection.md`, cases 1, 2, 4, 9 and 10 · **Settings:** formatted view, word wrap off in the source view
1. Select the bold words in case 1. Press Ctrl+E.
2. Go back with the formatted-view button. Select the words of the link in case 2. Choose **View ▸ Edit Markdown Source**.
3. Go back. Click between "hea" and "ding" in case 4, selecting nothing, and press Ctrl+E.
4. Go back. Select the four bold words in case 9. Scroll to the top without clicking, and press Ctrl+E. Type `x`, then press Ctrl+Z.
5. Go back. Select "three last words" at the end of case 10, and press Ctrl+E. Turn **Word wrap** on, then go back, and press Ctrl+E again.
6. Close the window. From PowerShell, open the same copy with `& "$env:LOCALAPPDATA\Programs\MarkdownMidget\MarkdownMidget.exe" --source <path to your copy of view-selection.md>`.
- **Expected:** Step 1 selects `bold words`, inside `**bold words**`. Step 2 selects `the link text`, without the brackets or the address. In step 3 the cursor is between "hea" and "ding" in `## Case 4, a heading`. In step 4 the source view scrolls to case 9 with `these four words here` selected, and `x` replaces them: the source view has the focus. In step 5 `three last words` is selected and in view each time: scrolled right to the end of the line with wrap off, and down to the row it is on with wrap on. In step 6 the window opens in the source view with the cursor at Ln 1, Col 1, as it always did: only a switch you make carries a selection.
- **Type:** Both. Automated: `view-switch.test.mjs` "formatted to source: the characters selected are selected in the markdown, inside the markup around them (AC1)" and "a caret holds both ways (AC3)"; `line-align.test.mjs` "a selection inside markup covers the same characters, inside the markup around them"; `ViewSelectionTests.TheEditorsPlacesBecomeTheSameCharactersInTheTextShown`; `SourceEditorTests.SelectAndRevealPutsTheCaretAtTheHeadAndScrollsItIntoViewAcrossAndDown`. Human: the window's part, which no test runs: which switches carry the selection, the selection shown, and the focus.

#### SEL-02 The formatted view selects the same text; an end on symbols moves to the nearest text
- **Change:** Changed: "Switching views now keeps your selection" · **Documents:** `view-selection.md`, cases 1, 2, 3, 7 and 9 · **Settings:** Markdown source view
1. Select `**bold words**` in case 1, stars included. Press Ctrl+E.
2. Go back. Select just the address in case 2, `https://example.com/the-link-text`. Press Ctrl+E.
3. Go back. Select `Tom &amp; Jerry` in case 3, and press Ctrl+E. Go back, select `answer = 42` in case 7, and press Ctrl+E.
4. Go back. Select `these four words here` in case 9. Scroll to the top without clicking, and press Ctrl+E.
- **Expected:** Step 1 selects "bold words". In step 2 nothing is selected, and the cursor is just after "the link text". Step 3 selects "Tom & Jerry", then `answer = 42` in the code block. In step 4 the formatted view scrolls to case 9 with the four words selected.
- **Type:** Both. Automated: `view-switch.test.mjs` "source to formatted: the same characters; an end on markup moves to the nearest text; a range that collapses is a caret (AC2)"; `line-align.test.mjs` "a markdown place in markup moves to the nearest rendered place before it; a range on markup alone collapses" and "a place in a link or picture destination is markup: it moves to the text before it, and a range inside it collapses"; `ViewSelectionTests.TheSourceSelectionGoesToTheEditorAsLinesColumnsAndTheirChecks`. Human: the selection drawn, and the scroll.

#### SEL-03 Away and back returns the same selection, and edits made before a switch still land on the right text
- **Change:** Changed: "Switching views now keeps your selection" · **Documents:** `view-selection.md`, cases 5 and 6 · **Settings:** formatted view
1. Select "italic text" in case 5. Press Ctrl+E three times. Then, in the source view, select `1st place` in case 5 and press Ctrl+E twice.
2. Press Ctrl+E. In the formatted view, click at the end of the line that starts "For TEST-PLAN-1.0.md", press Enter and type `Added line`. Select "bold" in case 6. Press Ctrl+E.
3. In the source view, press Ctrl+Home, type `Another line` and press Enter twice. Select `bold` in case 6. Press Ctrl+E.
4. In the formatted view, click in "cell two" in case 8's table and press Ctrl+E. Then, in the source view, put the cursor in the middle of `cell two` and press Ctrl+E.
- **Expected:** In step 1 the same text is selected after every switch, in both views. In steps 2 and 3 "bold" in case 6 is selected after the switch, though every line below the edit has moved. In step 4 the source view puts the cursor at the start of the row's line, `| cell one | cell two |`, and the formatted view puts it at the start of "cell one", the row's first cell.
- **Type:** Both. Automated: `view-switch.test.mjs` "switching away and back with no edit and no movement returns the same selection (AC4)", "edits made before the switch map by the numbering of the text the source view shows (AC5)" and "best effort: a table cell, a rule and a picture are a caret at their line; code and front matter map exactly (AC7)"; `ViewSelectionTests.EverySourceSelectionComesBackFromTheEditorsAnswerAsItWas`. Human: the window's part of each switch.

#### SEL-04 A large document keeps the selection without slowing the switch
- **Change:** Changed: "Switching views now keeps your selection" · **Documents:** `large-600kb.md` · **Settings:** formatted view, the timing log on (section 1.3)
1. Open the document. Line numbers are off, as in BIG-01. Scroll about halfway down and select a few words of a paragraph. Press Ctrl+E.
2. Select a few words of another paragraph near the end. Press Ctrl+E.
3. Open `%TEMP%\MarkdownMidget-timing.log`.
- **Expected:** Steps 1 and 2 keep the selection as SEL-01 and SEL-02 do: turning line numbers off only hides the margin. Neither switch feels slower than before. In the log, each `toSource selection` line is a small part of the switch, far shorter than the `toSource getMarkdown` line before it. From the automated part: a document the editor can't number the lines of switches as it always did, with the cursor at the top; no hand step covers that.
- **Type:** Both. Automated: `view-switch.test.mjs` "with no numbering of the document, or a line that reads differently, the switch falls back (AC6)"; `ViewSelectionTests.AnAnswerForAnotherTextOrNoAnswerLeavesTheSwitchAsItWas` and `TheLineCheckIsTheEditorsFnv1aValueForValueAndTheAnswerStaysSmall`; `view-switch.test.mjs` "a place carries its line's length and hash, not its text: the answer is the same size however long the line (F4)"; `line-align.test.mjs` "a rendered character the markdown does not hold is passed over, and a long line stays linear". Human: timing on a real document.

### FND — Find and Replace shortcuts

#### FND-01 Ctrl+H opens Replace in both views
- **Change:** Added: "Ctrl+H now opens Replace" · **Documents:** `br-forms.md` · **Settings:** formatted view
1. Start Markdown Midget, open the document, click in the text and press Ctrl+H. Type `form` in **Find what**, close the dialog, press Ctrl+E, click in the text and press Ctrl+H again.
2. Click back in the document, leaving the dialog open, and press Ctrl+H.
- **Expected:** The first Ctrl+H puts the cursor in the empty **Find what**. After that, each time the Find and Replace dialog opens, or comes to the front, the cursor is in **Replace with** with its text selected, because **Find what** has text. Nothing is typed into the document, and neither the browser nor the Style box (Ctrl+Shift+H) reacts.
- **Type:** Both. Automated: `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun`. Human: the real keypress in WebView2 and in the source view.

#### FND-02 Edit ▸ Replace… sits under Find…
- **Change:** Added: "Edit ▸ Replace… now sits under Find…" · **Documents:** `br-forms.md` · **Settings:** any
1. Press Alt+E, then L.
- **Expected:** **Replace…** is directly under **Find…**, shows `Ctrl+H` and has its L underlined. L opens the dialog as in FND-01: the cursor is in **Replace with** when **Find what** has text, and in **Find what** when it's empty. No other Edit item takes L.
- **Type:** Human. A WPF menu; `MenuAccessKeysTests` covers Alt handling, not clashes between items.

#### FND-03 Read-only, Help and no document
- **Change:** Added: "Ctrl+H now opens Replace" · **Documents:** `br-forms.md` · **Settings:** any
1. Open Help (F1) and press Ctrl+H. Close the dialog and choose **Edit ▸ Replace…**.
2. In `br-forms.md`, turn on **Edit ▸ Read Only**, press Ctrl+H, type in both boxes and press Enter.
3. Press Ctrl+W. At "No document open", press Ctrl+F, close the dialog, then press Ctrl+H, then choose **Edit ▸ Replace…**.
4. Leave the dialog open, open `br-forms.md` and turn off **Edit ▸ Read Only**. Then press Ctrl+W.
- **Expected:** In steps 1 and 2 the cursor is in **Find what**, **Replace** and **Replace All** are greyed with the tooltip "The document is read-only.", and the document doesn't change. In step 3 Ctrl+H does exactly what Ctrl+F does: the cursor is in **Find what** and both Replace buttons are greyed with the tooltip "No document is open."; Enter still presses **Find Next**, which finds nothing. In step 4 both buttons work once the document is editable, and grey again after Ctrl+W.
- **Type:** Both. Automated: `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun`, `FindDialogFocusTests.ReplaceIsGreyedWhenReadOnlyOrNoDocument`. Human: the dialog, the menu and the keypress.

#### FND-05 The selected text fills Find what, in both views
- **Change:** Added: "Find and Replace now start with your selected text" · **Documents:** `br-forms.md` · **Settings:** formatted view, Normal search mode
1. Select one word and press Ctrl+F. Close the dialog, select a phrase that includes bold text, and choose **Edit ▸ Replace…**. Leave the dialog open, select another word and press Ctrl+H.
2. Select from one paragraph into the next and press Ctrl+F. Then click in the text without selecting and press Ctrl+F.
3. Type `a.b+c` on a new line. Choose **Regular expression**, select `a.b+c`, press Ctrl+F, then press **Find Next**. Type `a.b.c` in **Find what**, then choose **Edit ▸ Replace…** in the main window.
4. Choose **Normal** and type `cat one` and `cat two` on two new lines. Select `cat` in the second, press Ctrl+H, type `dog` and click **Replace All**, then press Ctrl+Z. Select from `one` to `two`, over the line break, and click **Replace All** again.
5. Press Ctrl+E and repeat steps 1 to 4 in the source view.
- **Expected:** In step 1, **Find what** shows exactly the selected text, as the page shows it (no `**`), with its text selected; Ctrl+F puts the cursor in **Find what**, and Replace puts it in **Replace with**. In step 2 **Find what** doesn't change. In step 3 it shows `a\.b\+c`, and Find Next finds the line you typed; Replace… then leaves `a.b.c` as it is, because the selection is Find's own match. In step 4 the first Replace All changes both lines, not only the selected word, and the second changes only `cat two`, and the status says "in the selection". The source view behaves the same, but **Find what** shows the Markdown you selected.
- **Type:** Both. Automated: `FindEngineTests.TheSelectionFillsFindWhatOnlyWhenItIsOneLineOfAtMostTheLimit`, `FindEngineTests.TheSeededQueryFindsTheSelectedTextItselfInEveryMode`, `FindEngineTests.OnlyASelectionOverALineBreakLimitsReplaceAll`, and `find.test.mjs` "is the text the page shows over marks, links and code, and nothing for Find's own current match" and "only matches wholly inside a selection over a line break are replaced …". Human: the keypresses, the menu and both views.

### TIP — Toolbar tooltips

#### TIP-01 A greyed-out toolbar button shows a tooltip that says when it's available
- **Change:** Changed: "Toolbar buttons now explain themselves when greyed out" · **Documents:** `br-forms.md` · **Settings:** formatted view
1. Hover over every toolbar button and the Style box: in the formatted view, in the source view (Ctrl+E), with no document open (Ctrl+W), and in Help (F1).
- **Expected:** Each one shows its tooltip, greyed out or not, with its shortcut where it had one. A greyed-out one says when it's available: **Word wrap (source view only)**, "editable documents only" on Save and the formatting controls, and Undo and Redo say when there is something to undo or redo. With a standard-size pointer, the tooltips open where they did before; with an enlarged pointer, see TIP-02.
- **Type:** Human. WPF tooltips on disabled controls have no test.

#### TIP-02 Toolbar tooltips open below an enlarged mouse pointer
- **Change:** Fixed: "Toolbar tooltips now open below an enlarged mouse pointer" · **Documents:** `br-forms.md`, the Help window · **Settings:** formatted view; Windows Settings ▸ Accessibility ▸ Mouse pointer and touch ▸ Size
1. Close every Markdown Midget window. Set the pointer **Size** to 1 (standard) and open `br-forms.md`. Hover over **Bold**, the **Style** box, the formatted/source view pair, the code-block chevron, and a greyed-out button in Help (F1). On each, rest the pointer near the top edge, move it off the control, then rest it near the bottom edge. Then close Help (an open Help window is reused, not reopened).
2. Set **Size** to 3. In the `br-forms.md` window that is still open, hover over **Bold** again. Then close that window, open `br-forms.md` again (a file open in one window can't open in a second), and repeat step 1's hovering, from **Bold** through closing Help, leaving **Size** at 3.
3. Close every Markdown Midget window, set **Size** back to 1, open `br-forms.md` and hover over **Bold**.
- **Expected:** In step 1 every tooltip opens just below the pointer, exactly as in rc2. In step 2 the window that was already open still places the **Bold** tooltip as in step 1; after reopening, each tooltip opens under its control, clear of the whole pointer, wherever the pointer rests on the control. In step 3 the tooltip opens below the pointer again, as in step 1.
- **Type:** Both. Automated: `ToolbarToolTipTests.AStandardPointerKeepsWpfsPlacementUnderThePointer`, `ToolbarToolTipTests.AnEnlargedPointerMovesTheTooltipUnderTheButtonByItsWholeSize`, `ToolbarToolTipTests.AMissingInvalidOrSmallSizeKeepsWpfsPlacement`, `ToolbarToolTipTests.AReadThatThrowsKeepsWpfsPlacement`, `ToolbarToolTipTests.TheStandardValuesAreWhatToolbarControlsAndTheirTooltipsHaveUnset`. Human: where the tooltips open in the window, which needs the app.

### THM — Light and dark mode themes

#### THM-01 The document theme follows Windows light and dark mode
- **Change:** Added: "The document theme now follows Windows light and dark mode" · **Documents:** `br-forms.md`, `tables.md` · **Settings:** Windows Settings ▸ Personalization ▸ Colors ▸ Choose your mode; View ▸ Mode on System (step 1's lines set it); formatted view; settings.json backed up in step 1 and restored in step 5
1. Close every Markdown Midget window. In PowerShell, back up your settings, then set them up the way an earlier version left them, with one saved theme, Dracula, and View ▸ Mode on System:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm-backup")) { Copy-Item $p "$p.thm-backup" }
   $s = Get-Content $p -Raw -Encoding utf8 | ConvertFrom-Json
   'ThemeLight','ThemeDark','SourceThemeLight','SourceThemeDark','AppearanceMode' | ForEach-Object { $s.PSObject.Properties.Remove($_) }
   $s.Theme = 'Dracula.css'; $s.LinkThemes = $true
   $s | ConvertTo-Json -Depth 5 | Set-Content $p -Encoding utf8
   ```

   Set Windows to **Light**, open `br-forms.md` and open View ▸ Theme. Set Windows to **Dark** and open View ▸ Theme again. Close the window, run the lines again with `''` in place of `'Dracula.css'` (the backup line keeps your first backup), and repeat.
2. In Dark, pick **Dracula**. Set Windows to Light and pick **One Light**. Set Windows to Dark, then Light.
3. Set Windows to Dark. In the `br-forms.md` window use **File ▸ Open…** to open `tables.md`, which opens in a second window. Pick **GitHub Dark Dimmed** in the `br-forms.md` window. In the `tables.md` window, turn **View ▸ Spell Check** off and on again. Set Windows to Light, then Dark, and look at the `tables.md` window. Close both windows, open `br-forms.md`, then set Windows to Light.
4. Set Windows to Dark. Turn off **View ▸ Theme ▸ Same Theme for Both Views**, press Ctrl+E and pick **Solarized Light**. Set Windows to Light, then Dark; after each switch, look at the source view, press Ctrl+E and look at the formatted view, then press Ctrl+E again. Turn **Same Theme for Both Views** back on, then press Ctrl+E.
5. Turn on a contrast theme (Settings ▸ Accessibility ▸ Contrast themes) and open View ▸ Theme. Turn the contrast theme off and open View ▸ Theme again. Close every Markdown Midget window and put your settings back. If you stop THM-01 before this step, close every window and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In step 1, with Dracula saved, light shows Midget Solarized and dark shows Dracula; with `''` (Default) saved, light shows Midget Solarized and dark shows Obsidiminutive. The greyed top line of View ▸ Theme names the current mode. Every switch recolours every open window within about a second, with no restart. In step 2 dark shows Dracula and light One Light. In step 3 the `tables.md` window shows GitHub Dark Dimmed after the switches, and after reopening dark shows GitHub Dark Dimmed and light One Light: turning spell check off and on didn't undo the pick. In step 4 the source view shows One Light in light and Solarized Light in dark, and the formatted view One Light in light and GitHub Dark Dimmed in dark; turning the setting back on gives the source view GitHub Dark Dimmed. In step 5, with the contrast theme on, the top line reads *For Windows light mode* and **One Light** is ticked (the contrast theme may override the page colours); with it off, the line reads *For Windows dark mode*, and GitHub Dark Dimmed is ticked and showing.
- **Type:** Both. Automated: `ThemeModesTests.TheSlotForTheModeWindowsIsInIsAppliedAndTicked`, `ThemeModesTests.APickWritesOnlyTheSlotForTheModeItWasMadeIn`, `ThemeModesTests.ASavedThemeMigratesToTheModeItMatches`, `ThemeModesTests.SwitchingWindowsModeAppliesTheOtherSlotAndWritesNothing`, `ThemeModesTests.AModeSwitchShowsWhatAnotherWindowPickedForThatMode`, `ThemeModesTests.AnotherSettingsSaveKeepsThemeFieldsAsTheyAreOnDisk`, `ThemeModesTests.TurningLinkingOnOrOffStartsTheSourceViewFromTheDocumentInBothModes`, `WindowsAppearanceTests.AppsUseLightThemeDecidesDarkMode`, `WindowsAppearanceTests.HighContrastCountsAsLight`, `WindowsAppearanceTests.ChangedIsRaisedOncePerFlipOfTheEffectiveMode`. Human: the Windows mode switch, the menu and the windows' colours, which need the app.

#### THM-02 The window chrome follows the mode
- **Change:** Added: "The menus, toolbar, status bar, dialogs and title bar now follow Windows light and dark mode" · **Documents:** `br-forms.md`, `tables.md` · **Settings:** Windows Settings ▸ Personalization ▸ Colors ▸ Choose your mode; View ▸ Mode on System; the built-in file picker, which is off by default and turned on in step 4; settings.json backed up in step 1 and restored in step 6
1. Close every Markdown Midget window. Back up your settings and set View ▸ Mode to System (the `if` line keeps the first backup if one is already there):

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm-backup")) { Copy-Item $p "$p.thm-backup" }
   $s = Get-Content $p -Raw -Encoding utf8 | ConvertFrom-Json
   $s.PSObject.Properties.Remove('AppearanceMode')
   $s | ConvertTo-Json -Depth 5 | Set-Content $p -Encoding utf8
   ```

   Set Windows to **Light**, start Markdown Midget and check that View ▸ Mode ticks **System**. Set Windows to **Dark**, maximise the window and close it. Start Markdown Midget again and watch its window appear. Restore it down, move and resize it, close it, start Markdown Midget again and watch. In that window open `br-forms.md` with File ▸ Open…, close the window, and start Markdown Midget with the document, watching the document area as the window appears: `& "$env:LOCALAPPDATA\Programs\MarkdownMidget\MarkdownMidget.exe" "$env:TEMP\mdm-test-copies\br-forms.md"`.
2. In Dark, look at: every top-level menu; the submenus File ▸ Open Recent, File ▸ Windows Integration, Style ▸ Code Block, View ▸ Line Numbers, View ▸ Document Width, View ▸ Mode and View ▸ Theme; a greyed item (the top line of View ▸ Theme); the Style dropdown; the dropdowns of the code-block chevron and **Document width** toolbar buttons; the tooltips on **Bold** and on the greyed **Word wrap** button; the status bar; the right-click menu on text. Narrow the window until the toolbar shows its overflow arrow, open it, then widen the window again. Use **File ▸ Open…** to open `tables.md`, which opens in a second window, and right-click in a table there.
3. In the `br-forms.md` window, open each dialog, look at it and close it: Edit ▸ Find… (Ctrl+F), Edit ▸ Replace… (Ctrl+H), Edit ▸ Go to Line… (Ctrl+G), Edit ▸ Settings… (close with Cancel), Insert ▸ Link… (Ctrl+K), Insert ▸ Table… and Help ▸ About Markdown Midget. Then press F1 for Help, go back to the `br-forms.md` window and press Ctrl+F, and leave both open. Set Windows to **Light**, then **Dark**, and look at every open window each time. Close Help and Find.
4. Open **Edit ▸ Settings…**, turn on **Always use the built-in file picker** and click OK. Open **File ▸ Open…** and look at the Back and Forward buttons (greyed), the Up button (pointed at), the folder tree, the address bar and the file list, with a row selected. With the picker still open, set Windows to **Light**, look again, set it back to **Dark**, and cancel the picker.
5. Turn on a contrast theme (Settings ▸ Accessibility ▸ Contrast themes) and look at both windows, a menu and a dialog. Turn it off. Set Windows to **Light** and do the same.
6. Close every Markdown Midget window and put your settings back. If you stop THM-02 before this step, close every window and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In light mode everything looks as it did in rc2, except the built-in file picker's left pane, which now draws each section on a card under a larger header (DLG-09). In dark mode every menu, submenu, dropdown, right-click menu, tooltip, dialog, the toolbar and its overflow, the status bar, the Help window and the built-in picker are dark with light text; greyed items are dimmer but readable; every title bar is dark. In step 1 each window is dark from its first frame, maximised or at its saved place and size, with no light flash of the title bar, the menus or the document area. In steps 3 and 4 each switch recolours every open window, title bars and the open picker included, within about a second. In step 5, with a contrast theme on, every window uses the contrast theme's colours in both modes, and turning it off gives back the mode's own look. Not failures: Windows' own message boxes and its Open and Save dialogs stay light, a toolbar button you point at shows Windows' own faint blue highlight, and a mode switch while a window is still starting can leave its document area in the old mode's colour for about a second.
- **Type:** Both. Automated: `WindowsAppearanceTests.TheChromeGetsTheEffectiveModeAtStartAndOnEveryChange`, `WindowsAppearanceTests.HighContrastWinsOverDark`, `AppearanceModeTests.TheEffectiveModeForEveryChoiceWindowsModeAndContrast`, `ChromePaletteTests.HighContrastTakesTheLightPathEvenWhenDarkIsAsked`, `ChromePaletteHookTests.TheLastCallWinsWhenAnEarlierOneWasQueuedFromAnotherThread`, `ChromeRenderTests.DarkModeLeavesNoControlLight`, `ChromeRenderTests.DarkModeReachesThePopupsThatAreNotDrawnUntilOpened`, `ChromeRenderTests.ThePickerNavButtonsFollowASwitchMadeWhileTheyAreOpen`, `DarkTitleBarTests.EveryWindowIsSetBeforeItIsShownAndFollowsASwitchWhileOpen`. Human: how each real window looks, the first frame of a starting window, and Windows' own switch and contrast themes, which need the app.

#### THM-03 View ▸ Mode overrides Windows in every window
- **Change:** Added: "View ▸ Mode now lets you choose Light, Dark or System" · **Documents:** `br-forms.md`, `tables.md` · **Settings:** Windows Settings ▸ Personalization ▸ Colors ▸ Choose your mode; formatted view; settings.json backed up in step 1, held open in step 6, and restored in step 7
1. Close every Markdown Midget window. Back up your settings and set View ▸ Mode to System:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm-backup")) { Copy-Item $p "$p.thm-backup" }
   $s = Get-Content $p -Raw -Encoding utf8 | ConvertFrom-Json
   $s.PSObject.Properties.Remove('AppearanceMode')
   $s | ConvertTo-Json -Depth 5 | Set-Content $p -Encoding utf8
   ```

   Set Windows to **Light**. Open `br-forms.md`, then use **File ▸ Open…** to open `tables.md`, which opens in a second window. In the `br-forms.md` window open View ▸ Mode, and View ▸ Theme.
2. In the `br-forms.md` window pick **View ▸ Mode ▸ Dark**. Look at both windows, then in the `tables.md` window open View ▸ Mode and View ▸ Theme. In the `tables.md` window pick **System**, then **Dark** again, looking at both windows after each pick.
3. In the `tables.md` window pick **Dracula** from View ▸ Theme. Set Windows to **Dark**, then **Light**.
4. Turn on a contrast theme (Settings ▸ Accessibility ▸ Contrast themes), look at both windows and open View ▸ Theme in one. Turn the contrast theme off.
5. Close both windows. Start Markdown Midget, watch its window appear, and open `br-forms.md` from File ▸ Open Recent. Open View ▸ Mode, then pick **System**, and open View ▸ Theme. Set Windows to **Dark** and open View ▸ Theme again. Pick **View ▸ Mode ▸ Light**, then **System**.
6. In PowerShell, hold settings.json open so that nothing can save it, with `$h = [IO.File]::Open("$env:LOCALAPPDATA\MarkdownMidget\settings.json", 'Open', 'Read', 'None')`. In the `br-forms.md` window pick **View ▸ Mode ▸ Light** and read the status bar. Run `$h.Dispose()`. Use **File ▸ Open…** to open `tables.md`, which opens in a second window, and in that window turn **View ▸ Spell Check** off and on again. Look at both windows.
7. Close every Markdown Midget window and put your settings back. If you stop THM-03 before this step, close every window, run `$h.Dispose()` if step 6 left the file held open, and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In step 1 View ▸ Mode ticks **System**, both windows are light, and View ▸ Theme's top line reads *For Windows light mode*. In step 2, within about a second of each pick, both windows switch together, menus, title bars and document theme: dark after Dark, light after System. The `tables.md` window ticks the mode picked in the other window, and its View ▸ Theme top line reads *For dark mode*. In step 3 Dracula shows in the `tables.md` window, and the Windows switches change nothing in either window. In step 4 both windows use the contrast theme's colours and the top line reads *For light mode*; with it off both are dark again. In step 5 the window opens dark, with no light flash, **Dark** is ticked, and `br-forms.md` shows Dracula; after System it is light and reads *For Windows light mode*; after Windows goes dark it shows Dracula and reads *For Windows dark mode*; Light makes it light with Windows still dark, and System makes it dark again. In step 6 the status bar says *Couldn't save the mode — this window uses it for now.* and the `br-forms.md` window turns light; `tables.md` opens dark, and the `br-forms.md` window stays light through that window's spell check saves.
- **Type:** Both. Automated: `AppearanceModeTests.TheEffectiveModeForEveryChoiceWindowsModeAndContrast`, `AppearanceModeTests.MissingOrUnknownValuesMeanSystem`, `AppearanceModeTests.APickWritesOnlyAppearanceMode`, `AppearanceModeTests.AnotherWindowsSaveKeepsTheModeAsItIsOnDisk`, `AppearanceModeTests.ASettingsFileIsReadForItsMode`, `AppearanceModeTests.TheModeAWindowWritesIsTheModeTheOthersRead`, `AppearanceModeTests.NoSettingsFileMeansSystem`, `AppearanceModeTests.AnUnreadableFileIsNoAnswerAndIsLeftExactlyAsItIs`, `AppearanceModeTests.ASaveWaitsOutAWindowReadingTheSettingsFile`, `AppearanceModeTests.AReplaceThatKeepsFailingGivesUpAfterAFewTries`, `AppearanceModeTests.TheThemeCaptionNamesWindowsOnlyUnderSystem`, `WindowsAppearanceTests.AModeReadFromSettingsRaisesChangedOnlyWhenTheEffectiveModeFlips`, `WindowsAppearanceTests.ThePickInThisWindowAppliesAtOnceAndRaisesOnlyOnAFlip`, `WindowsAppearanceTests.AnUnsavedPickSurvivesOtherSavesAndAPickElsewhereStillWins`, `WindowsAppearanceTests.AnUnsavedPickSurvivesWhenSettingsWereUnreadableAtLaunch`, `WindowsAppearanceTests.APickElsewhereThatLandsJustAfterThisWindowsSaveStillWins`, `AppearanceModeTests.TheSettingsWatcherSeesEveryWayTheFileChanges`, `AppearanceModeTests.AWatchedSaveIsFollowedAndNothingIsReadAfterDispose`, `ThemeModesTests.APickUnderAModeOverrideWritesThatModesSlot`, `ThemeModesTests.SwitchingTheModeOverrideAppliesTheOtherSlotAndWritesNothing`. Human: the menu clicks, the status note, the settings watcher between real windows and Windows' own switch, which need the app.

#### THM-04 Red Sparks and Red Sparks 2X are red only, and 2X is the same theme at twice the size
- **Change:** Added: "Two new dark themes, Red Sparks and Red Sparks 2X" · **Documents:** `theme-tester.md` (from Joe Sparks (@joesparks on X), who designed the themes) · **Settings:** formatted view; ¶ on in step 2; settings.json backed up in step 1 and restored in step 5, because View ▸ Theme saves a theme for the current mode
1. Close every Markdown Midget window and back up your settings:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm-backup")) { Copy-Item $p "$p.thm-backup" }
   ```

   Open `theme-tester.md` and pick **View ▸ Theme ▸ Red Sparks**. Read the checklist table near the top and work down the page against it: the six heading levels (the h4, h5 and h6 under *Frequencies*), the ordered and nested unordered lists, the task list, the aligned table, the fenced Python block, the two misspellings (*recieve* in the 143 kHz section, *occassionally* in the handover), and the two mermaid diagrams.
2. Click **¶** on the toolbar and look at the marks on the page, then press Ctrl+E and look at the Markdown source view. Press Ctrl+E back to the formatted view and click **¶** off. Drag a table column's edge, then click in a cell and drag across two cells.
3. Pick **View ▸ Theme ▸ Red Sparks 2X** and look at the same page again: the body text, the six heading levels, the list markers, the inline and fenced code, the table text and the line numbers. Note the numbers beside blank lines, and the page's margins. Look at both diagrams: every label in the `graph LR` flowchart, on a box, on the diamond and on an arrow, and the pie's title, percentages and legend.
4. With Red Sparks 2X still on, press Ctrl+P and look at the preview with **More settings ▸ Background graphics** unticked, then ticked: the page, the table, the list markers, the inline code and both diagrams. Close the preview, pick **View ▸ Theme ▸ Red Sparks** and press Ctrl+P again.
5. Close every Markdown Midget window and put your settings back. If you stop THM-04 before this step, close every window and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In step 1 both themes appear in View ▸ Theme, neither greyed out, and nothing on the page has any hue but red — no blue list markers, no blue inline code, no coloured mermaid shapes. (Selected text, Find's current match, the cursor and the outline round a clicked rule or picture are the theme's colour too: THM-06 checks them. Selected text in the Markdown source view stays blue.) Every heading level is readable and each of h4, h5 and h6 is a little dimmer than the one above. The body text is dimmer than in the other dark themes, which is the design. Both misspellings carry a red squiggle you can see. The fenced block's keywords, strings and comments are distinguishable reds. In step 2 the formatting marks are faint but visible, the same colour in both views, and the source view is red only too; the resize handle is bright red where you grab it, and a selected cell keeps its text readable under the tint. In step 3 everything textual is twice the size, including the line numbers, while the page's margins and width are unchanged and the small number beside a blank line stays small. Both diagrams render uncut: every flowchart label sits wholly inside its box, diamond or arrow label, none cut off at any edge, top or bottom — including the last line of "Day operator, furious", which wraps onto three. The flowchart's labels are larger than in step 1 but not twice the size (about 1.4 times, because the diagram is fitted to the page width), and "Bridge, at once", "Captain, awake" and "Day operator, furious" wrap onto two or three lines inside taller boxes. The pie is exactly as in step 1: mermaid keeps its own sizes for a pie's title, percentages and legend. In step 4 paper is white with black text, unticked or ticked: the table's header row keeps the theme's dark red with red text on it, the table's borders and the horizontal rule print in dark reds, the row stripe is white (no stripe), list markers and inline code print in their usual dark colours rather than red, the diagram prints in mermaid's own colours with no red cast, both diagrams print whole on one page each with every flowchart label inside its box, as on screen, and the text prints at the theme's size — 2X over about four times the pages of Red Sparks, because doubling the type halves the characters per line as well as doubling the line. The `pie` diagram loses its slice colours to the red tint, as any diagram built on saturated non-red fills does (`pie`, `gitGraph`, `journey`, class and state diagrams); the grey-on-grey `graph LR` survives it as readable reds. That is the theme's design, not a fault.
- **Type:** Both. Automated: `BuiltInThemeTests.TheThemesTheMenuPromisesAreAllHere`, `BuiltInThemeTests.TheirNamesSurviveTheTripThroughTheMenu`, `BuiltInThemeTests.TheRedSparksPairShipsAsDarkBuiltInsThroughTheStoreTheMenuReads`, `BuiltInThemeTests.TheRedSparksPairIsVariablesAndOneScreenRuleTheContractCannotExpress`, `BuiltInThemeTests.TheRedSparksPairSetsNoColourButRed`, `BuiltInThemeTests.TheOnlyDifferenceBetweenRedSparksAndItsTwoXIsTheSize`, `BuiltInThemeTests.EveryThemeSetsEveryVariable`, `BuiltInThemeTests.BodyTextIsReadable`, `BuiltInThemeTests.EveryBodyTextExemptionIsForAThemeThatShipsAndStillNeedsIt`, `BuiltInThemeTests.TheSquiggleAndTheResizeHandleClearTheNonTextFloor`, `BuiltInThemeTests.FormattingMarksAreFaintButNotAbsent`, `BuiltInThemeTests.TheSelectedCellTintStaysATint`, `BuiltInThemeTests.ThePrintHeaderPairIsLegibleOnPaper`, `BuiltInThemeTests.ThePrintRowStripeStaysLightBecausePrintedTextIsBlack`, `BuiltInThemeTests.HelpsCountOfBuiltInThemeFilesIsTheNumberThatShip`, `BuiltInThemeTests.HelpsThemeTableNamesEveryThemeThatShips`, `SourcePaletteContrastTests.MappedColoursAreNeverLessLegibleThanBodyText`, `SourcePaletteContrastTests.EveryNamedColourAppliedToTheDefinitionIsLegible`; `theme-parity.test.mjs` "the three new variables are inert: only the palettes written for them set one, and Default is what the editor already drew", "paper keeps the list marker it has always printed, and pins the variable to do it", "paper colours inline code itself, so --mdm-code-fg cannot reach it", "--mdm-font-size set once scales body text, headings, markers, code, tables and the gutter", "every built-in is sorted into dark or light by what it declares", "a dark built-in prints every heading and its links dark enough for paper, with Background graphics on or off", "a diagram's labels take the size and line height mermaid drew their boxes for, never the paragraph's"; `mermaid-look.test.mjs` "the document's size is --mdm-font-size as the editor sees it, or as the page does before there is one", "mermaid is handed the size as themeVariables.fontSize, beside the settings it always had", "mermaid 11 keeps that size in every theme we name, at 16px hands it exactly its own default, and leaves the pie's sizes alone", "a new size or a new theme is a new look, and the same pair is not", "seventeen diagram types are drawn at mermaid's own size, every other type at the document's", "every diagram type mermaid registers has been placed: kept at mermaid's size, or measured to grow and fit", "a drawing is cached under the look it was asked for"; `mermaid-first-render.test.mjs` "a journey opened first at double size is drawn at mermaid's own size"; `mermaid-render.test.mjs` "the same theme at the same size redraws nothing", "typing elsewhere in the document redraws nothing", "a new size redraws every diagram at that size, and then settles", "a journey, a radar chart and an event model are drawn at mermaid's own size, among flowcharts at the document's", "a diagram asked for at one size is drawn at that size, even when the size has moved on before its turn", "a render that fails after its look was superseded is not kept as that look's drawing". None of these can lay a diagram out — jsdom has no layout — so whether the labels fit their boxes is this check's to see, and was measured in headless Edge on the built bundle when it was written. Human: whether a one-hue page is legible and whether the diagram really arrives red-only, the resize handle and the cell tint, the print preview's Background graphics, and the page count at 2X, which need the app. The overlay that tints the diagram is the one rule in either file; no colour variable reaches inside a mermaid SVG, so jsdom has nothing to evaluate.

  **Diagram types at 2X**, measured 2026-09-21 in headless Edge on the built bundle, one small diagram of each type mermaid 11.16 ships, Red Sparks 2X against Red Sparks. *Grows* means the type's text is drawn at 32px with no label past its box, cut by the drawing's edge, or overlapping another; *keeps* means mermaid draws it exactly as before this change, at its own sizes. The two lists are mermaid-look.js `GROWING_TYPES` and `KEPT_SIZE_TYPES`, and every type mermaid registers has to be on exactly one of them ("every diagram type mermaid registers has been placed…"), so a type a mermaid upgrade adds fails the build until it is surveyed here. At 16px mermaid's drawing of every type is the same SVG as on master (class, er, gantt, requirement and gitGraph vary between runs anyway, so for those their text sizes and fit were compared instead); what differs on screen is the label paragraphs' size and line spacing, as the CHANGELOG entry says.

  | Type (mermaid id) | At 2X | Note |
  | --- | --- | --- |
  | flowchart, flowchart-v2, class, classDiagram, state, stateDiagram, er, mindmap, block, swimlane | grows | the drawing widens with its text and is scaled back to the page, so labels grow less than 2X (the tester's flowchart 1.44X); er's relationship labels keep mermaid's 14px |
  | timeline, kanban, architecture | grows | the drawing keeps its width, so labels come out exactly 2X |
  | flowchart-elk | grows | renders with mermaid's default layout here, as the ELK layout is a separate package |
  | railroad, railroadEbnf, railroadAbnf, railroadPeg | grows | the EBNF, ABNF and PEG forms sampled; railroad-beta's own syntax was not |
  | ishikawa | grows | the causes; the head label keeps 14px |
  | c4, gitGraph | grows, in part | only C4's title, and only a git graph's branch names |
  | journey, radar, eventmodeling, requirement | keeps | grown, a journey's task labels spilled out of their fixed boxes and its title was cut, a radar's title was cut and hit an axis label, an event model's event boxes kept their width, a requirement's rows ran into each other |
  | sequence, gantt, pie, quadrantChart, xychart, sankey, packet, treemap, venn, wardley, cynefin, treeView, info | keeps | sizes its text in settings of its own and never grew; kept so nothing in it can |

  Pre-existing at every size and unchanged: a radar chart's title is cut 3px at the top, and a treemap's section names overlap their values.

#### THM-05 Amber Phosphor sets no colour with blue in it
- **Change:** Added: "New dark theme: Amber Phosphor" · **Documents:** `theme-tester.md` (its checklist says red: read it as amber) · **Settings:** formatted view; ¶ on in step 2; settings.json backed up in step 1 and restored in step 4, because View ▸ Theme saves a theme for the current mode
1. Close every Markdown Midget window and back up your settings:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm5-backup")) { Copy-Item $p "$p.thm5-backup" }
   ```

   Open `theme-tester.md` and pick **View ▸ Theme ▸ Amber Phosphor**. Work down the page against its checklist table, as in THM-04 step 1, and point at a link.
2. Click **¶** on the toolbar and look at the marks, then press Ctrl+E and look at the Markdown source view. Press Ctrl+E back to the formatted view and click **¶** off. Drag a table column's edge, then click in a cell and drag across two cells.
3. Press Ctrl+P and look at the preview with **More settings ▸ Background graphics** unticked, then ticked.
4. Close every Markdown Midget window and put your settings back. If you stop THM-05 before this step, close every window and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm5-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In step 1 Amber Phosphor is in View ▸ Theme, not greyed out, and nothing on the page is blue or has a blue cast: amber, orange, yellow and yellow-green only, with list markers and inline code amber and both mermaid diagrams tinted amber. (Selected text, Find's current match, the cursor and the outline round a clicked rule or picture are the theme's colour too: THM-06 checks them. Selected text in the Markdown source view stays blue.) Body text is easy to read and clearly brighter than Red Sparks'; h4, h5 and h6 are each a little dimmer than the one above; a link gets brighter when you point at it. Both misspellings carry a red squiggle you can see. The fenced block's syntax colours are distinct hues, comments the dimmest. In step 2 the marks are faint but visible, the same colour in both views, and the source view has no blue either; the resize handle is bright amber where you grab it, and a selected cell keeps its text readable under its amber tint. In step 3 paper is white with black text, unticked or ticked; the table's header row keeps its dark brown with amber text, the table's borders and the horizontal rule print in dark amber, the row stripe is white, list markers and inline code print in their usual colours, and the diagrams print in mermaid's own colours with no amber cast.
- **Type:** Both. Automated: `BuiltInThemeTests.AmberPhosphorShipsAsADarkBuiltInThroughTheStoreTheMenuReads`, `BuiltInThemeTests.AmberPhosphorSetsNoColourWithBlueInIt`, `BuiltInThemeTests.AmberPhosphorIsItsPaletteAndTheOneScreenRuleThatKeepsDiagramsFreeOfBlue`, `BuiltInThemeTests.EveryThemeClearsItsOwnFloorOnEveryTextPairItDefines`, `BuiltInThemeTests.EveryRecordedDimPairIsOneThePaletteReallyDrawsAndStillNeeds`, and in `editor-src/test/theme-parity.test.mjs`, "a dark built-in prints every heading and its links dark enough for paper". Human: what the colours look like on a real screen, the overlay on the diagrams, and the print preview.

#### THM-06 A theme colours the cursor, the selection and a clicked picture's outline; Default keeps the browser's
- **Change:** Added: "A theme can now colour the text cursor, selected text and the outline round a clicked rule or picture" and "Red Sparks, Red Sparks 2X and Amber Phosphor now draw the cursor, the selection and a clicked picture's outline in their own colours" · **Documents:** `cursor-selection.md` · **Settings:** formatted view; settings.json backed up in step 1 and restored in step 4, because View ▸ Theme saves a theme for the current mode
1. Close every Markdown Midget window and back up your settings:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm6-backup")) { Copy-Item $p "$p.thm6-backup" }
   ```

   Open `cursor-selection.md` and pick **View ▸ Theme ▸ Default**.
2. Click in the paragraph and look at the cursor. Press Ctrl+A and look at the selection over the paragraph, the link, the inline code, the code block, the table and the list. Click another window so this one is inactive, look again, and click back. Press Ctrl+F, type `gpqy`, press **Find Next** twice and look at the current match; close Find. Click the picture, then the horizontal rule, and look at the outline round each. Click the picture again, press **Ctrl+P**, look at the picture in the preview, and close it.
3. Repeat step 2 with **Red Sparks**, then **Amber Phosphor**. In each, also press Ctrl+E, select a line in the Markdown source view, and press Ctrl+E again.
4. Close every Markdown Midget window and put your settings back. If you stop THM-06 before this step, close every window and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm6-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In Default everything looks as in earlier builds: the cursor is the colour of the text it sits in, the selection is blue with white text while the window is active and grey while it is inactive (Find's current match too, which is grey while the Find dialog has the focus), and the picture and the rule get a light blue outline. In Red Sparks the cursor is bright red, and the selection and Find's current match are bright red with the page's near-black text, active or inactive, over the link, the code, the table and the list alike; the outlines are bright red. Amber Phosphor is the same in its heading amber. Selected text is easy to read in all three. In the Markdown source view the selection is blue in all three, as before. In each print preview the clicked picture has no outline or frame round it. Nothing else on the page changes.
- **Type:** Both. Automated: `theme-parity.test.mjs` "the cursor, the selection and a clicked rule or picture take theme variables whose defaults draw what the editor drew", "each site reads its own variable, not a twin that matches today"; `BuiltInThemeTests.OptionalVariablesReallyAreInertInDefault`, `EveryShippedPaletteSetsExactlyTheNewestVariablesItIsNamedFor`, `EveryThemeClearsItsOwnFloorOnEveryTextPairItDefines`, `TheSquiggleAndTheResizeHandleClearTheNonTextFloor`, `AmberPhosphorSetsNoColourWithBlueInIt`, `TheRedSparksPairSetsNoColourButRed`, `TheOnlyDifferenceBetweenRedSparksAndItsTwoXIsTheSize`; theme-parity "a theme's own caret or selection rule still reaches the document until it names the variables" and "a clicked rule or picture prints no frame, whatever the theme". Human: jsdom draws no selection and has no inactive window, and a headless Chromium check is not WebView2 in the app.

#### THM-07 Link underlines sit clear of g, p, q and y at every size, on screen and on paper; a theme's own offset on links still wins
- **Change:** Fixed: "Link underlines now sit clear of the text at every size" · **Documents:** `link-underlines.md` · **Settings:** formatted view; spell check on; settings.json backed up and a custom theme created in step 1, both undone in step 5
1. Close every Markdown Midget window. Back up your settings and create a custom theme that sets its own underline offset on links:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.thm7-backup")) { Copy-Item $p "$p.thm7-backup" }
   $c = "$env:LOCALAPPDATA\MarkdownMidget\themes\custom"
   New-Item -ItemType Directory -Force $c | Out-Null
   [IO.File]::WriteAllText("$c\Underline-2px.css", ".mdm-prosemirror a { text-underline-offset: 2px; }")
   ```

2. Open `link-underlines.md` and pick **View ▸ Theme ▸ Default**. Look at each link's underline where it passes under g, p, q and y, and at the squiggles under the two misspelled words. Press **Ctrl+P**, look at the same links in the preview, and close it.
3. Repeat step 2 with **Red Sparks 2X**.
4. Pick **Underline 2px** and look at the links again.
5. Close every Markdown Midget window, then delete the theme and put your settings back. If you stop THM-07 before this step, close every window and run these lines when you stop:

   ```powershell
   Remove-Item "$env:LOCALAPPDATA\MarkdownMidget\themes\custom\Underline-2px.css"
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.thm7-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In steps 2 and 3 every link's underline is one unbroken line below the tails of g, p, q and y, on screen and in the preview, in the paragraph, the heading and the quote alike; at Red Sparks 2X's double size the gap under the letters is twice as large. On screen the squiggle under the misspelled word in a link sits lower than the one under the misspelled word outside it, down with the link's underline, and both are easy to see. In step 4 the links' underlines sit close under the text again and break around the tails, as in 1.0.0: the theme's own offset wins.
- **Type:** Both. Automated: `theme-parity.test.mjs` "a link's underline sits a quarter of the link's size below the text, on screen and on paper, where a theme can move it"; `layers.test.mjs` "the link underline offset ships in mdm-structure, normal, so a theme's own offset wins". Human: jsdom has no layout, so only the real view and print preview show the line clearing the letters.

### PRN — Printing with a theme

#### PRN-01 Dark themes print dark headings and links on a white page; light themes print as before
- **Change:** Fixed: "Dark themes now print with dark headings and links" · **Documents:** `print-themes.md` · **Settings:** formatted view; the print preview's **More settings ▸ Background graphics**, unticked then ticked in each step; settings.json backed up in step 1 and restored in step 5
1. Close every Markdown Midget window. View ▸ Theme saves a theme for the current mode, so back up your settings first. In PowerShell, back them up and create two custom themes. The script writes the files itself, because Notepad can save them as `print-dark.css.txt`:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.prn-backup")) { Copy-Item $p "$p.prn-backup" }
   $c = "$env:LOCALAPPDATA\MarkdownMidget\themes\custom"
   New-Item -ItemType Directory -Force $c | Out-Null
   $pale = '--mdm-heading: #eeeeee; --mdm-h4: #eeeeee; --mdm-h5: #eeeeee; --mdm-h6: #eeeeee; --mdm-link: #ddddff;'
   [IO.File]::WriteAllText("$c\print-dark.css", ":root { --mdm-color-scheme: dark; $pale }")
   [IO.File]::WriteAllText("$c\print-light.css", ":root { --mdm-color-scheme: light; $pale }")
   ```

2. Open `print-themes.md`. Choose **View ▸ Theme ▸ Dracula** and press **Ctrl+P**. With **More settings ▸ Background graphics** unticked, look at the page, the six heading levels, the heading in the quote, the four links (paragraph, quote, table cell, table header row) and the table. Tick **Background graphics** and look again. Close the preview.
3. Repeat step 2 with **GitHub Dark Dimmed**, **Obsidiminutive** and **Print Dark**. With Obsidiminutive, also use **File ▸ Print ▸ Export to PDF…** and open the PDF.
4. Repeat step 2 with **Default**, **Solarized Light** and **Print Light**.
5. Close every Markdown Midget window, then delete the two themes and put your settings back. If you stop PRN-01 before this step, close every window and run these lines when you stop:

   ```powershell
   Remove-Item "$env:LOCALAPPDATA\MarkdownMidget\themes\custom\print-dark.css", "$env:LOCALAPPDATA\MarkdownMidget\themes\custom\print-light.css"
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.prn-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** In steps 2 and 3, with Background graphics unticked or ticked, the page and its margins are white, body text is black, every heading (the one in the quote too) is near-black, and the paragraph, quote and cell links are dark blue and underlined. The table's header row keeps its theme's look (Default's grey for Print Dark), and its link is in the header's text colour and readable. The PDF looks like the unticked preview. In step 4 everything prints as it did before this build: headings and links in the theme's colours, which the preview may darken where they are very light while Background graphics is unticked. Ticked, Solarized Light's page is cream and Print Light's pale headings and link are hard to read, as before. After each preview closes, the page on screen is unchanged.
- **Type:** Both. Automated: `theme-parity.test.mjs` "every built-in is sorted into dark or light by what it declares", "a dark built-in prints every heading and its links dark enough for paper, with Background graphics on or off", "paper pins a dark theme's heading and link variables, not their colours", "Default and every light built-in print headings and links in their own colours, as before", "a custom theme prints dark headings and links by declaring --mdm-color-scheme: dark, and only then"; `layers.test.mjs` "print is the earliest layer, so nothing a theme writes reaches paper". Human: jsdom can't evaluate the style query that tells print a theme is dark, nor the print dialog's Background graphics option, so only the real print preview shows WebView2 applying them.

#### PRN-02 Printed code uses print's own colours for every kind of highlighted token, whatever the theme
- **Change:** Fixed: "Printed code now uses print colours for every kind of highlighted token" · **Documents:** `print-code.md` · **Settings:** formatted view; **File ▸ Print ▸ Color code blocks** ticked in steps 2 and 3, unticked in step 4; the print preview's **More settings ▸ Background graphics**, unticked then ticked in steps 2 and 3; settings.json backed up in step 1 and restored in step 5
1. Close every Markdown Midget window. View ▸ Theme and Color code blocks are both saved, so back up your settings first. In PowerShell:

   ```powershell
   $p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"
   if (-not (Test-Path "$p.prn2-backup")) { Copy-Item $p "$p.prn2-backup" }
   ```

2. Open `print-code.md` and make sure **File ▸ Print ▸ Color code blocks** is ticked. Choose **View ▸ Theme ▸ Amber Phosphor** and look at the code blocks on screen. Press **Ctrl+P**. With **More settings ▸ Background graphics** unticked, look at each code block; tick **Background graphics** and look again. Close the preview.
3. Repeat step 2 with **Dracula** and **Default**. With Dracula, also use **File ▸ Print ▸ Export to PDF…** and open the PDF.
4. Untick **File ▸ Print ▸ Color code blocks**, choose **View ▸ Theme ▸ Amber Phosphor** and press **Ctrl+P**. Close the preview.
5. Close every Markdown Midget window and put your settings back. If you stop PRN-02 before this step, close every window and run this line when you stop:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.prn2-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

- **Expected:** On screen the code blocks look as they always have in each theme. On paper in steps 2 and 3, unticked or ticked, the code blocks are white or light grey and every coloured word is dark enough to read easily, in the same colours whichever theme is picked: the CSS selector `a.link > p:hover` and the SCSS `a` purple, `!important` dark red, `paper.png` dark navy, `$accent` dark orange both times, the regular expression dark navy, `:ready` and `&amp;` blue, the removed diff line dark red and the added one green, and the XML declaration, the words `DOCTYPE note` and the CDATA section grey italic. Nothing in a code block is yellow, amber, pink or pale; before this build Amber Phosphor's selectors printed yellow-green. The PDF looks like the unticked preview. In step 4 all the code prints in one dark colour, none of it italic. After each preview closes, the page on screen is unchanged.
- **Type:** Both. Automated: `theme-parity.test.mjs` "paper prints every kind of highlighted token in a colour of its own, readable on the code block, whatever the theme", "with Color code blocks off, paper still prints every token in the code block's own colour", "print and chrome became authoritative, and nothing else changed importance"; `layers.test.mjs` "print is the earliest layer, so nothing a theme writes reaches paper". Human: jsdom can't cascade layers or print, so only the real print preview and PDF show WebView2 printing these colours.

### MRK — Formatting marks

#### MRK-01 Formatting marks show in the Markdown source view too
- **Change:** Added: "Formatting marks (¶) now show in the Markdown source view too" · **Documents:** `br-forms.md`, `front-matter-bom-crlf.md`, the Help window · **Settings:** formatted view, a light theme
1. Close every Markdown Midget window. Open `br-forms.md`, click **¶** on the toolbar and press Ctrl+E. Press Ctrl+End, then type `a`, a space, Tab, `b`, Enter and `c`.
2. Click **¶** off, then on again. Press Ctrl+E twice, to the formatted view and back.
3. Click just after the tab you typed and note Ln and Col in the status bar; click **¶** off, note them again, and click **¶** on. Select the two lines you typed, press Ctrl+C and paste into Notepad. Press Ctrl+F, choose **Extended**, find `\t` and close the dialog. Press Ctrl+G and go to the last line. Press Ctrl+P, look at the preview and cancel.
4. Switch **View ▸ Theme** to Dracula, press Ctrl+E to compare the formatted view's marks, press Ctrl+E again, then switch back to the light theme.
5. Press Ctrl+S and open the saved file in Notepad. Press Ctrl+W, then open `front-matter-bom-crlf.md` in the same window (a window with no document opens the file in place), and press Ctrl+E if it opens in the formatted view.
6. Press F1. In Help, press Ctrl+E, then click **¶**. Close Help (an open Help window is reused, not reopened).
- **Expected:** In step 1 every line but the last (`c`) ends in a faint **¶** and the tab shows **→**, so your first line reads `a →b¶`. The single space before the tab has no dot, and no `\n`, `\r` or `»` appears anywhere. In step 2 the marks go and come back with the button and stay on through both switches, and the formatted view shows its own marks. In step 3 Ln and Col are the same with **¶** on and off, Notepad gets the text without marks, Find says "Match 1 of 1", Go to Line lands on `c`, and the preview has no marks. In step 4 the source view's marks are the same colour as the formatted view's, a muted blue on Dracula, and the light theme's own mark colour again, the same in both views. In step 5 the saved file has no marks, and `front-matter-bom-crlf.md`, whose lines end in CRLF, shows one **¶** per line, with **¶** still on. In step 6 Help shows no marks until **¶** is clicked in its own window, then shows them although it's read-only.
- **Type:** Both. Automated: `SourceFormattingMarksTests.TurningMarksOnDrawsOurMarksNotAvalonEditsAndOffHidesThemAll`, `EachLineEndingGetsOnePilcrowAfterItsTextWhateverTheNewline`, `EachTabAndLineEndIsMarkedOnTheWrappedRowItIsOn`, `LinesScrolledOutOfViewAreNotMarked`, `MarksStayOnThroughANewDocumentAHiddenPaneAndReadOnly`, `TheMarkColourIsTheThemeTextFadedTowardItsPage`, `AFailedThemeReadBackGivesTheDefaultThemesMarkGrey`, `TheMarksBrushIsTheTextViewsNonPrintableCharacterBrush`, `TheThemesOwnMarkColourWinsOverTheMix`, `SourcePaletteTests.TheMarkColourIsKeptWhenThePageSendsOne`, `SourceFormattingMarksTests.MarksLeaveTheTextSavedBytesFindMatchesCopiedTextWordMovesCaretColumnAndLinesUnchanged`. Human: the toolbar button, view switches, theme changes, the clipboard, print and Help, which need the app.

#### MRK-02 Spaces that change the Markdown show a dot in the source view
- **Change:** Added: "Formatting marks (¶) now show in the Markdown source view too" · **Documents:** `space-marks.md`, `large-3mb.md` · **Settings:** formatted view, Word wrap off
1. Close every Markdown Midget window. Open `space-marks.md`, click **¶** on the toolbar and press Ctrl+E. Read each line: it says which of its spaces show a dot.
2. Click at the start of the line `- A list item, nothing dotted`, type three backticks and press Enter. Look at the lines below, then press Ctrl+Z once and look again. Press Ctrl+Z three more times, once for each backtick.
3. Click at the start of `Two spaces sit here:` and press Ctrl+Right six times, noting where the cursor stops and Col in the status bar. Press Ctrl+F, choose **Normal**, type two spaces in **Find what** and press **Find Next** until it wraps, noting the count. Close the dialog, press Ctrl+A and Ctrl+C, and paste into Notepad. Click **¶** off and repeat this step, then click **¶** on.
4. Press Ctrl+End, then paste `שלום  עולם  ` (two spaces between the words and two after them) on its own line. Turn on **Word wrap** and make the window narrow enough that the long lines wrap, then wide again, and turn **Word wrap** off.
5. Press Ctrl+W and choose not to save, then open `large-3mb.md` in the same window. Press Ctrl+E if it opens in the formatted view, press Ctrl+End and type a few words, then hold Page Up for a few seconds. Click **¶** off and do the same.
- **Expected:** In step 1 the dots are exactly where each line says: at the ends of the two lines that end in spaces, between `here:` and `between`, on the line of three spaces, on both leading spaces of the badly indented `- two spaces in` line, and on the space before the tab (which shows **→**). Nothing else has a dot: not the well-indented nested list or the quoted one, not the spaces after a list marker or a `>`, not the table's padding, and in the code block only the two spaces at the end of `padding  = 2`. In step 2 every line from the new backticks down to the old code block's end is code, so the dots on the badly indented and mixed lines go, and the two at the end of `padding  = 2` stay. The first Ctrl+Z takes back only the Enter, so the dots stay away: the line now starting with three backticks still opens a code block. After all four, the document and its dots are back as they were. In step 3 the cursor stops, Col and the Find count are the same with **¶** on and off, and Notepad gets plain spaces. In step 4 each dot stays on its own space, whichever row it lands on, and the Hebrew line shows 4 dots, two between its words and two after them, with **Word wrap** on and off. In step 5 typing and scrolling keep up as well with **¶** on as with it off.
- **Type:** Both. Automated: `SpaceMarksTests.TrailingSpacesRunsOfTwoAndWhitespaceOnlyLinesAreMarked`, `InCodeBlocksOnlyTrailingSpacesAreMarked`, `SuspectIndentationMarksItsLeadingSpaces`, `WellFormedIndentationIsNotMarked`, `BlockquoteMarkersAreNeitherIndentationNorRuns`, `FencesCommentsAndFrontMatterMarkOnlyTrailingSpaces`, `EachCorpusDocumentIsDottedExactlyWhereItsFileShows`, and `SourceFormattingMarksTests.SpacesAreDottedWhereTheRulesSayAndFollowAnEditAbove`, `TypedBackticksAndEnterUndoOneKeystrokeAtATime`, `OnlyTheMarksInViewArePlacedOnAVeryLongLine`, `AWrappedPictureSizedLineWalksOnlyTheRowsDownToTheViewsBottom`, `SourceFormattingMarksTests.EveryDotSitsWhereAvalonEditPutsItsSpaceInRightToLeftTextToo`, `AReversedOrOutOfRowHitTestReadsTheWholeRow`, `TurningMarksOnDrawsOurMarksNotAvalonEditsAndOffHidesThemAll`, `MarksLeaveTheTextSavedBytesFindMatchesCopiedTextWordMovesCaretColumnAndLinesUnchanged`. Human: how the dots look, typing into the real editor, wrapping, the clipboard and speed on a large document.

### ANC — Heading links

#### ANC-01 Ctrl+click jumps in the editable view; a plain click only places the caret
- **Change:** Added: "A `#link` to a heading in the same document jumps there" · **Documents:** `headings-anchors.md` · **Settings:** formatted view, editable
1. Click **Far away** without Ctrl.
2. Ctrl+click **Far away**, then **Setup and install**.
- **Expected:** In step 1, only the caret moves into the link text. In step 2, the view scrolls to each heading, the caret is at its start, and the status bar line follows.
- **Type:** Both. Automated: `anchor-links.test.mjs` "HELP's Known limits link: a plain click edits, Ctrl+click jumps and scrolls #app …". Human: real WebView2 scrolling.

#### ANC-02 A plain click jumps in read-only windows and in Help
- **Change:** Added: "click it in a read-only window such as Help" · **Documents:** `headings-anchors.md`, the Help window · **Settings:** Edit ▸ Read Only on
1. Click **Far away** and **Café menu, as written**.
2. Open **Help ▸ View Help** and click a link to **Known limits**.
- **Expected:** Each link jumps to its heading.
- **Type:** Both. Automated: the same `anchor-links.test.mjs` test (its read-only half). Human: the Help window.

#### ANC-03 Repeated, encoded, missing and malformed anchors
- **Change:** Added: `#link` · **Documents:** `headings-anchors.md` · **Settings:** formatted view
1. Ctrl+click each link in the list at the top of the document, in order.
- **Expected:** Each link does what its line says. The three **Repeat** links reach the first, second and third heading (`#repeat`, `#repeat-1`, `#repeat-2`). The percent-encoded **Café** link jumps. The missing and stray-percent links do nothing: no jump, no note, no error box.
- **Type:** Both. Automated: `anchor-links.test.mjs` "a repeated heading takes its numbered anchor, and a percent-encoded fragment is decoded" and "an unmatched or malformed fragment does nothing …". Human: the real click.

#### ANC-04 Every anchor link in Help lands on a heading
- **Change:** Added: `#link` · **Documents:** `HELP.md`, `README.md` · **Settings:** none
- **Expected:** Every `#` link in the shipped documents names a heading that exists, by GitHub's rules, and the editor's slug matches.
- **Type:** Automated (Claude). `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `DocAnchorLinksTests.ARepeatedHeadingGetsGitHubsNumberedAnchors`, and `anchor-links.test.mjs` "a slug is DocAnchorLinksTests' slug".

### LNK — Copy Link

#### LNK-01 Copy Link copies exactly the destination, in the editor and in Help
- **Change:** Added: "Right-click a link ▸ Copy Link" · **Documents:** `links.md` · **Settings:** formatted view
1. Right-click each link in cases 1–64 and choose **Copy Link**. Paste into Notepad and compare with the **Copy Link** column. Cover at least cases 1 (absolute), 62 (relative `.md`), 56 (`#`), 12 (www autolink), 54 (mailto with a query) and 14–16 (reference links).
2. In **Help ▸ View Help**, right-click any link and choose **Copy Link**.
- **Expected:** The pasted text is exactly the column's value. Case 12 pastes `http://www.example.com`. In Help, Copy Link is offered and copies the link's address.
- **Type:** Both. Automated: `link-at.test.mjs` "a right-click on a link reports its mark href: relative, absolute, #fragment, autolink, in a table, list or quote" and `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash`. The link replay confirmed each case's address for `links.md` on master a4577ae. Human: the real menu and clipboard.

#### LNK-02 Copy Link isn't offered off a link
- **Change:** Added: Copy Link · **Documents:** `links.md` · **Settings:** formatted view
1. Right-click plain words, then case 22 (a code span), 65 (block HTML) and 66 (inline HTML).
- **Expected:** The menu has no **Copy Link** item.
- **Type:** Both. Automated: `link-at.test.mjs` "a right-click off a link or on a raw-HTML <a> reports none …". Human: the WPF menu.

#### LNK-03 The spelling menu on a misspelled link word offers Copy Link
- **Change:** Added: Copy Link · **Documents:** `links.md`, gesture G5 · **Settings:** View ▸ Spell Check on
1. Right-click the squiggled word **Qwzxvy** in G5.
- **Expected:** The spelling menu has suggestions and **Copy Link**, which copies `https://example.com/spelling`.
- **Type:** Human. The spelling menu is built by WPF code that no test covers.

#### LNK-04 A linked picture shows Resize… and Copy Link
- **Change:** Added: Copy Link · **Documents:** `links.md`, case 28 · **Settings:** formatted view, editable
1. Right-click the blue picture in case 28.
- **Expected:** The menu shows **Resize…** and **Copy Link**. Copy Link copies `https://example.com/picture`.
- **Type:** Both. Automated: `link-at.test.mjs` "… a linked picture reports its link …". Human: the picture menu.

#### LNK-05 Copy Link's place in the table menu
- **Change:** Added: Copy Link · **Documents:** `links.md`, case 24 · **Settings:** formatted view, editable
1. Right-click the link in case 24, which is in a table.
- **Expected:** This is the table menu. **Copy Link** is its last item, after **Select**.
- **Type:** Human. The menu layout is XAML with no test.

#### LNK-06 The Menu key or Shift+F10 with the caret in a link
- **Change:** Added: Copy Link · **Documents:** `links.md`, gesture G4 · **Settings:** formatted view
1. Use the arrow keys to put the caret inside the text of case 1. Press Shift+F10, then Esc. Press the Menu key.
2. Move the caret into plain words and press Shift+F10.
- **Expected:** In step 1, each press opens one menu with **Copy Link**, which copies `https://example.com/`. In step 2, the menu has no Copy Link.
- **Type:** Both. Automated: `link-at.test.mjs` "… with no target the caret decides". Human: real keyboard events.

#### LNK-07 A locked clipboard gives a status note, not a crash
- **Change:** Added: Copy Link · **Documents:** `links.md`, case 1 · **Settings:** formatted view
1. In PowerShell, run this. It holds the clipboard open for 15 seconds:

   ```powershell
   Add-Type -Name Clip -Namespace W -MemberDefinition '[DllImport("user32.dll")] public static extern bool OpenClipboard(IntPtr h); [DllImport("user32.dll")] public static extern bool CloseClipboard();'
   [W.Clip]::OpenClipboard([IntPtr]::Zero); Start-Sleep 15; [W.Clip]::CloseClipboard()
   ```

2. Within those 15 seconds, right-click case 1 ▸ **Copy Link**.
- **Expected:** After about a second, the status bar says "The link wasn't copied: another program is using the clipboard. Try again." No error box appears, and the app keeps running.
- **Type:** Both. Automated: `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash`. Human: the real clipboard.

### IMG — Copy Picture

Open `copy-image.md` from your working copy of the documents, so the `copy-image` folder sits beside it. The document describes each picture. Paint's status bar shows a pasted picture's size in pixels.

#### IMG-01 An embedded PNG and a linked PNG paste into Paint and Word at their own size, and back into the document
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** `copy-image.md`, cases 1, 3 and 10 · **Settings:** formatted view, editable
1. Right-click the picture in case 1. Choose **Copy Picture**.
2. Open Paint and press Ctrl+V. Then open Word, or WordPad, and press Ctrl+V.
3. Repeat steps 1 and 2 for case 3, a linked PNG, and case 10, case 1's picture shown at twice its size.
4. Copy case 1 again. Click in the empty paragraph at the end of the document and press Ctrl+V. Switch to the Markdown source view, put the caret on an empty line and press Ctrl+V. Undo both pastes.
5. Leave `copy-image.md` open. In Paint, open `copy-image\opaque.png` from your working copy, crop it to its left half and save it. Don't reopen the document. Right-click case 3 ▸ **Copy Picture** and paste into Paint. Then run the copy in section 1.2 again, to get the whole picture back.
- **Expected:** In step 1 the menu shows **Resize…**, **Copy Picture** and nothing greyed out. Each paste in steps 2 and 3 is the blue picture with the white band and the orange square, 160 × 80 pixels, case 10's too. In step 4 each paste inserts the same picture at 160 × 80 pixels, in the source view as an `![](data:image/png;base64,…)` line. In step 5 the paste is the cropped picture, 80 × 80 pixels, the file as it is now, even though the document may still show the whole one. The status bar says nothing.
- **Type:** Both. Automated: `image-copy.test.mjs` "embedded and linked pictures that have loaded are offered Copy image; remote ones never are", "an embedded picture is drawn as shown, at its draw size, and handed over as PNG with the menu's token", "a linked picture on the document host is loaded again with CORS and that copy is drawn, so the canvas stays readable", "a reloaded picture is drawn at the reload's own size, and the canvas limits are checked on it", "a right-click's token names its picture until the next right-click; no other token names one" and "a raster picture is drawn at its natural size, whatever size it is shown at"; `ImageCopyTests.APngFromTheEditorGoesOnTheClipboardAsItsOwnBytesAndAsABitmap` and `DocumentPicturesAreServedWithTheCorsHeaderCopyImageReadsThemThrough`. Human: the menu, WebView2's canvas and cache, and the real clipboard.

#### IMG-02 A transparent PNG keeps its transparency where the program reads PNG, and is white, not black, where it doesn't
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** `copy-image.md`, cases 2 and 4 · **Settings:** formatted view
1. In Word, give the page a dark colour (**Design ▸ Page Color**).
2. Right-click case 2 ▸ **Copy Picture**. Paste into that Word page, then into Paint.
3. Repeat step 2 for case 4, a linked transparent PNG.
- **Expected:** In Word the page colour shows in the corners and, dimmed, through the blue ring: the picture is transparent there. In Paint the corners are white or transparent, never black. Both pastes are 96 × 96 pixels.
- **Type:** Both. Automated: `ImageCopyTests.TransparentPixelsStayInThePngAndTurnWhiteInTheBitmap`. Human: which clipboard format each program reads.

#### IMG-03 A linked SVG copies at its own size, or at the size it is shown when it has none
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** `copy-image.md`, cases 5 and 6 · **Settings:** formatted view
1. Right-click case 5 ▸ **Copy Picture** and paste into Paint. Do the same for case 6.
- **Expected:** Case 5 pastes 200 × 100 pixels, with the word SVG sharp. Case 6 pastes 300 × 300 pixels, the size it is shown at, with sharp edges.
- **Type:** Both. Automated: `image-copy.test.mjs` "an SVG with a size of its own is drawn at it; one with none (Chromium's 300x150 default box) at its displayed size". Human: the size Chromium reports for each SVG.

#### IMG-04 Copy Picture is greyed out for a picture from the web and for a broken picture
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** `copy-image.md`, cases 8 and 9 · **Settings:** formatted view, editable, online
1. Copy some text in Notepad, so the clipboard holds something.
2. Right-click case 8, the mascot from GitHub. Click the greyed **Copy Picture**, then press Esc.
3. Right-click case 9, the broken picture, and do the same.
4. Paste into Notepad.
- **Expected:** In steps 2 and 3, **Copy Picture** is greyed out and **Resize…** isn't. Clicking it does nothing. Step 4 pastes the text from step 1.
- **Type:** Both. Automated: `image-copy.test.mjs` "embedded and linked pictures that have loaded are offered Copy image; remote ones never are" and "a picture still loading, one that failed to load, or one gone from the document is not offered Copy image"; `ImageCopyTests.TheMenuOffersCopyImageOnlyWhenTheEditorSaysThePictureCanBeCopied` and `CopyImageShowsOnAPictureMenuOnlyAndIsEnabledOnlyWhenThePictureCanBeCopied`. Human: the WPF menu.

#### IMG-05 Copy Picture in Help and in a read-only window, on a picture only
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** the Help window, `copy-image.md`, case 1 · **Settings:** Edit ▸ Read Only for step 3
1. Open **Help ▸ View Help**. Right-click the mascot at the top ▸ **Copy Picture**, and paste into Paint.
2. In Help, right-click a word of plain text.
3. In `copy-image.md`, turn on **Edit ▸ Read Only**. Right-click case 1 ▸ **Copy Picture**, and paste into Paint.
- **Expected:** In steps 1 and 3 the menu is the text menu with **Copy Picture** after **Copy**, and the paste is the picture. In step 2 the menu has no **Copy Picture**.
- **Type:** Human. The read-only menu is XAML and window code with no test.

#### IMG-06 An animated GIF copies its first frame, embedded or linked
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** `copy-image.md`, cases 7 and 11 · **Settings:** formatted view
1. Wait until case 7, a linked GIF, shows blue, then right-click it ▸ **Copy Picture**, and paste into Paint.
2. Do the same for case 11, the same GIF embedded in the document.
- **Expected:** Both pastes are red, the first frame, 64 × 64 pixels. Help's *Known limits* says so. If either is blue, note which: Chromium then draws the frame on screen for that kind of picture, and Help and image-copy.js are wrong.
- **Type:** Human. Measured in headless Edge 155, not in WebView2.

#### IMG-07 A locked clipboard gives a status note, not a crash
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** `copy-image.md`, case 1 · **Settings:** formatted view
1. Run LNK-07's PowerShell, which holds the clipboard open for 15 seconds.
2. Within those 15 seconds, right-click case 1 ▸ **Copy Picture**.
- **Expected:** After about a second, the status bar says "The picture wasn't copied: another program is using the clipboard. Try again." No error box appears, and the app keeps running.
- **Type:** Both. Automated: `ImageCopyTests.AClipboardAnotherProgramHoldsIsANoteNotACrash`. Human: the real clipboard.

#### IMG-08 A picture too large to copy is refused with a note; a big one keeps the window responsive, and text copied meanwhile wins
- **Change:** Added: "Right-clicking a picture now offers Copy Picture" · **Documents:** a copy of `copy-image.md` with two pictures of your own beside it, `big.png`, a PNG of about 60 MB (a large photo saved as PNG), and `photo.jpg`, a 12-megapixel photo, and the lines `![big](big.png)` and `![photo](photo.jpg)` added at its end · **Settings:** formatted view
1. Right-click the photo ▸ **Copy Picture**. While it is copied, drag the window and open the File menu. Paste into Paint.
2. Right-click the big PNG ▸ **Copy Picture**, and do the same. Then paste into Word. Paint may paste nothing here: a picture over 25 megapixels goes on the clipboard as its PNG alone, without the plain bitmap Paint reads.
3. Right-click the big PNG ▸ **Copy Picture**, and straight away select a word in Notepad and press Ctrl+C. Wait ten seconds, then paste into Notepad.
- **Expected:** In steps 1 and 2 the window keeps responding while the picture is copied: it moves, and its menu opens. Step 1 pastes the photo at its own size. Step 2 pastes the big picture into Word, or the status bar says "The picture wasn't copied: as a PNG it is over 64 MB." and the clipboard keeps what it had. Step 3 pastes the word, not the picture. From the automated part: a picture wider or taller than 32,767 pixels, or more than 16,384 × 16,384 in all, isn't drawn; one over 64 MB as a PNG isn't handed over; anything that can't be loaded, drawn or read is refused too. Each gives its note and writes nothing to the clipboard. A picture over 25 megapixels goes as its PNG alone, without the plain bitmap: the automated test covers that, not a hand step.
- **Type:** Both. Automated: `image-copy.test.mjs` "the canvas limits: a side up to 32767 pixels and an area up to 16384 squared, as HELP states them", "past the canvas limits nothing is drawn and the size is reported", "a reloaded picture is drawn at the reload's own size, and the canvas limits are checked on it", "a PNG past the picture ceiling is refused; exactly the ceiling goes", "every failure on the way is a refusal the host can word, never a throw or a hang" and "a PNG the bridge refuses is followed by a small refusal, so the host always hears back"; `ImageCopyTests.APngPastThePictureCeilingIsRefusedAndTheClipboardIsLeftAlone`, `ADrawingTooLargeForTheCanvasIsRefusedWithItsSize`, `AnythingTheHostCannotReadIsANoteNotACrash`, `APictureOverTheBitmapCapIsCopiedAsAPngAlone`, `OnlyTheAnswerToTheNewestAskWritesOnceAndOnlyIfNothingElseWroteToTheClipboardMeanwhile` and `HelpStatesTheCeilingCopyImageApplies`. Human: how responsive the window stays, and the race with a real copy, which no test times.

### WEB — Opening web links

#### WEB-01 Ctrl+click an https link shows the full address, and Cancel is the default
- **Change:** Added: "Ctrl+click a web link to open it in your browser" · **Documents:** `links.md`, cases 1, 10, gesture G3 · **Settings:** formatted view
1. Ctrl+click case 1. Press Enter. Ctrl+click it again and press Esc. Ctrl+click it again and press Alt+O.
2. Ctrl+click case 10 and scroll the address box.
3. Ctrl+click case 1 and click **Open**.
- **Expected:** The **Open Link** dialog shows `https://example.com/`. Enter and Esc both cancel, and Alt+O does nothing. For case 10 the box holds all 2,048 characters. **Open** opens the page in your default browser.
- **Type:** Both. Automated: `web-links.test.mjs` "Ctrl+click posts openLink with the mark's href …" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole`. Human: the WPF dialog and launching the browser.

#### WEB-02 A plain click does nothing in the editor, and opens the dialog in Help
- **Change:** Added: "in a read-only window such as Help, just click" · **Documents:** `links.md`, gestures G1, G2, G7; the Help window · **Settings:** formatted view
1. Click case 1 without Ctrl. Ctrl+double-click case 1.
2. Turn on **Edit ▸ Read Only** and click cases 1, 33 and 56. In **Help ▸ View Help**, click an https link.
- **Expected:** In step 1, a plain click only places the caret, and a Ctrl+double-click opens one dialog. In step 2, a plain click gives the Ctrl+click result: a dialog for case 1, the note for case 33, and a jump for case 56. In Help, the dialog opens.
- **Type:** Both. Automated: `web-links.test.mjs` "Ctrl+click posts openLink … a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link". Human: real clicks and the Help window.

#### WEB-03 Mail, file and relative links are refused with the note
- **Change:** Added: "Email links don't open" · **Documents:** `links.md`, cases 43, 54, 55, 62–64 · **Settings:** formatted view
1. Ctrl+click each case.
- **Expected:** No dialog. The status bar shows "Only web links (http, https) open from here. Right-click a link to copy it."
- **Type:** Both. Automated: `web-links.test.mjs` "a relative, file:, javascript: or mailto: link is refused …" and `LinkOpeningTests.EverythingElseIsRefused`. Human: the status bar note.

#### WEB-04 A Unicode host is shown in punycode, and what's shown is what opens
- **Change:** Fixed (commit 23ad525): the link check · **Documents:** `links.md`, cases 29–31, 77–80 · **Settings:** formatted view
1. Ctrl+click each case and read the dialog.
- **Expected:** Case 29 shows `https://xn--mnchen-3ya.test/`, and case 30 shows `https://xn--ample-ywe6i.test/`. Case 77 shows `http://127.0.0.1/`. Cases 78–80 show their addresses unchanged. If you click **Open**, the browser's address bar shows exactly the dialog's address.
- **Type:** Both. Automated: `LinkOpeningTests.WebLinksAreAccepted`, `LinkOpeningTests.HostsThatCannotShowInPunycodeAreRefused`, and the link replay. Human: the dialog and the browser.

#### WEB-05 Risky addresses are refused with the note, never an error box
- **Change:** Fixed (commit 23ad525): the link check · **Documents:** `links.md`, cases 32–53 and 68–76 · **Settings:** formatted view
1. Ctrl+click every case in **Refused addresses** and **Hosts the link check refuses**, and case 32.
- **Expected:** Each case gives the note, except 50 and 77–80, which show their dialog. The refused cases cover a user name before the host (33, 34), hosts that aren't DNS names (68–70, 72), hosts ending in a number (73–75), a fullwidth digit (76) and hyphen-ending IDN labels (32, 71). No case shows the "hit an unexpected error" box.
- **Type:** Both. Automated: `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment`, `HostsThatCannotShowInPunycodeAreRefused`, and the link replay. Human: that no error box appears in the app.

#### WEB-06 Full sweep of the link document
- **Change:** Added: Ctrl+click and Copy Link · **Documents:** `links.md`, all 80 cases and G1–G7 · **Settings:** formatted view, then Edit ▸ Read Only
1. Follow **How to use** at the top of `links.md`.
- **Expected:** Every case matches its row. Case 66 (an inline raw-HTML `<a>`) does nothing; this is a known limit.
- **Type:** Both. Automated: the link replay confirmed every address and outcome on master a4577ae. Human: real clicks, dialogs and clipboard.

### MENU — Submenu arrows

#### MENU-01 Right and Left open and close the submenu you're on
- **Change:** Fixed: "Right on File ▸ Open Recent or View ▸ Theme opens it at its first entry" · **Documents:** any · **Settings:** at least two recent files
1. Press Alt+F, move down to **Open Recent** and press Right, then Left.
2. Press Alt+V, move to **Theme** and press Right, then Left.
- **Expected:** Right opens the submenu with the first item you can choose highlighted (in View ▸ Theme, **Default**, under the greyed *For Windows … mode* line). Left closes it and leaves you on the parent item. Neither key jumps to the next top-level menu.
- **Type:** Both. Automated: `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `MenuAccessKeysTests.ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn`. Human: WPF keyboard navigation.

### SPL — Spell check

#### SPL-01 Underlines sit on the right words across chunk boundaries
- **Change:** commit 8c82f9e, large documents are checked in chunks · **Documents:** `large-600kb.md` · **Settings:** turn on **View ▸ Spell Check** after opening, because a document this size opens with it off
1. Open the document and turn on spell check. Wait for the squiggles.
2. Scroll to the top, the middle and the end. At each place, check several paragraphs.
- **Expected:** Every `Qwzxvy` and `qwzxvy` is underlined, and nothing else is. No underline is shifted onto a neighbouring word, including on paragraphs about 16 KB apart.
- **Type:** Both. Automated: `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `SpellChunkTests.Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk`, and `SpellChunkTests.CheckInChunks_GivesTheRangesOfOneWholeTextCall`. Human: the Windows spell checker and squiggle placement.

#### SPL-02 Right-clicking a word in the source view offers suggestions for that word
- **Change:** Fixed: "Right-clicking a word in the Markdown source view now offers suggestions for that word" · **Documents:** `theme-tester.md` · **Settings:** View ▸ Spell Check on, Show Line Numbers off
1. Press Ctrl+E. Right-click the middle of **recieve**, in the *143 kHz* section, then of **occassionally**, under *Handing Over*.
2. Right-click the middle of **The** at the start of the line above **recieve**.
3. Turn on **View ▸ Line Numbers ▸ Show Line Numbers** and repeat steps 1 and 2.
- **Expected:** In step 1 each menu starts with suggestions for the word you clicked, such as *receive* and *occasionally*, then **Add to Dictionary**, **Ignore in This Document** and **Ignore All**. In step 2 the menu has only **Cut**, **Copy**, **Paste** and **Select All**. Step 3 gives the same menus.
- **Type:** Both. Automated: `SourceEditorTests.HitTestOverTextReturnsTheOffsetOfTheCharacterUnderThePoint`, `SourceEditorTests.ARightClickOnASquiggledWordInThePaddedSourceViewFindsThatWord` and `SourceEditorTests.APointInThePaddingOfAScrolledViewTakesTheNearestVisibleLine`. Human: the real pointer and the WPF menu.

### IGN — Words ignored in the document

Open a copy of `ignore-words.md`. View ▸ Spell Check is on for every row.

#### IGN-01 Ignore in This Document, in both views, clears the word at once and is one undo step
- **Change:** Added: "Right-clicking a misspelled word now offers Ignore in This Document" · **Documents:** a copy of `ignore-words.md` · **Settings:** formatted view, View ▸ Skip Spell Check in Code on
1. Open the copy. Right-click **Zorblax** in case 1 and hover over **Add to Dictionary**, **Ignore in This Document** and **Ignore All** in turn. Choose **Ignore in This Document**, then press Ctrl+Z and Ctrl+Y.
2. Press Ctrl+E. Right-click **Quibbleton** in case 2 and choose **Ignore in This Document**. Press Ctrl+Z and Ctrl+Y. Turn **View ▸ Skip Spell Check in Code** off, then on again.
3. In the source view, delete `Glimmerquay` from its comment, wait for the squiggles, then press Ctrl+Z.
4. Choose **File ▸ New**, which opens a new window, and in it type `Frobnitz grumple`. Right-click **Frobnitz** and choose **Ignore in This Document**. Press Ctrl+E.
- **Expected:** In step 1 the three items sit together under the suggestions in that order, and the tooltips say: the dictionary as before; saved in this document, so Markdown Midget and VS Code with Code Spell Checker skip it for anyone who opens the file, and other editors still flag it; and this window until it closes, not saved. Zorblax loses its squiggle at once and the title bar shows the document changed; Ctrl+Z brings the squiggle back and Ctrl+Y takes it away. In step 2 the source view's last comment reads `<!-- cspell:ignore Flumpwhistle Zorblax Quibbleton -->`, the other comments are as they were, and Ctrl+Z takes out only ` Quibbleton`. No text inside the three comments at the end is squiggled with the code setting on or off; with it off, the code block in case 4 is checked as before. In step 3 Glimmerquay in case 3 is squiggled once deleted and clear again after Ctrl+Z. In step 4 the new window's source view shows `Frobnitz grumple`, a blank line and `<!-- cspell:ignore Frobnitz -->`, and only "grumple" is squiggled.
- **Type:** Both. Automated: `ignore-words.test.mjs` "the word goes into the last comment as one undo step, the document is changed, and the save changes nothing else (AC2, AC4)", "with no comment, the word goes in a new one at the end after a blank line, in place of the trailing empty paragraph (AC2)", "after a fence left open at the end, the new comment and the next word stay outside the code (AC2)" and "typing just before, right beside the comment, stays a separate undo step (AC2)"; `IgnoreCommentsTests.ANewWordGoesAtTheEndOfTheLastIgnoreCommentOutsideCode`, `IgnoreCommentsTests.NoWordGoesIntoACommentThatDoesNotStartALine_TheCodeRangesMissCodeInQuotesListsAndIndents`, `IgnoreCommentsTests.WithNoIgnoreCommentTheWordGoesInANewOneAfterTheLastLineOfText_OutsideCode_AndTheNextWordJoinsIt`, `IgnoreCommentsTests.WhenTheTextEndsInAnOpenFenceOrComment_TheSourceViewLeavesItAsItIsAndSaysWhy` and `IgnoreCommentsTests.TheSourceViewDropsHitsInsideADirectiveComment_AndKeepsProseAndOtherComments`. Human: the menu, its tooltips, the bridge between the two halves, and undo in the window.

#### IGN-02 The words travel with the file, and the list follows the document open
- **Change:** Added: "Right-clicking a misspelled word now offers Ignore in This Document" · **Documents:** the copy from IGN-01, and the original `ignore-words.md` · **Settings:** formatted view
1. Close the new window from IGN-01 step 4 without saving. In the copy's window, press Ctrl+S, close that window, open the copy again, and press Ctrl+E.
2. Press Ctrl+W, then open the original `ignore-words.md` in the same window (a window with no document opens the file in place).
3. Open the saved copy in VS Code with the Code Spell Checker extension, if you have it. Otherwise put it in a GitHub repository or gist and view it there.
- **Expected:** In step 1 Zorblax and Quibbleton are clear in both views, as Glimmerquay, vexnoodle and Trundlewick are; Snorkfest is still squiggled, and the comments read exactly as they did before the save. In step 2 Zorblax and Quibbleton are squiggled again. In step 3 Code Spell Checker flags none of Zorblax, Quibbleton, Glimmerquay, vexnoodle and Trundlewick, which are all on the same line as their comment's `cspell:ignore` or other prefix; or GitHub shows nothing at all for the comments.
- **Type:** Both. Automated: `IgnoreCommentsTests.BothViewsReadTheSameWords_FourPrefixesAnyCase_NotFromCodeUnclosedOrOtherDirectives` (with `ignore-words.test.mjs` "the editor hands the host each comment as written, and none from code, with code checked or not (AC1)" on the same table), `IgnoreCommentsTests.TheSourceViewReadsWindowsLineEndingsAsItReadsUnixOnes`, `IgnoreCommentsTests.TheDocumentsWordsAreKnownInAnyCaseAndReplacedAtEachCheck_IgnoreAllAndTheDictionaryStayAsTheyWere`, and `ignore-words.test.mjs` "a directive comment survives an edit elsewhere and the save or switch after it, byte for byte (AC4)". Human: the save in the window, Code Spell Checker and GitHub.

#### IGN-03 A read-only document can't take the word; the other two items still work
- **Change:** Added: "Right-clicking a misspelled word now offers Ignore in This Document" · **Documents:** the original `ignore-words.md` · **Settings:** formatted view, **Edit ▸ Read Only** on
1. Right-click **Zorblax** and hover over **Ignore in This Document**. Press Ctrl+E and do the same.
2. Choose **Ignore All**.
- **Expected:** In both views **Ignore in This Document** is greyed out, and its tooltip ends by saying the document is read-only. **Ignore All** clears the squiggle, and the title bar does not show the document changed.
- **Type:** Human. Nothing automated drives the window's menu.

### PERF — Opening performance

#### PERF-01 No stall on the first edit after opening
- **Change:** commits 98e12d3, 6a891f5, 76bb8fd, 17df3fb · **Documents:** `large-600kb.md`, `tables.md` · **Settings:** start the app with `MDM_TIMING=1`
1. Open `large-600kb.md`. As soon as the page appears, type a letter.
2. Press Ctrl+Z. Repeat with `tables.md`.
- **Expected:** The letter appears with no noticeable pause, and the title gains `*` straight away. Ctrl+Z removes both the letter and the `*`. Opening doesn't mark the document modified. The timing log shows the open and the first edit.
- **Type:** Both. Automated: `load-state.test.mjs` (both tests), `marks.test.mjs` "a keystroke keeps every ¶ node already drawn …", and `parser-types.test.mjs`. Human: perceived timing.

#### PERF-02 The timing log is written only when asked for
- **Change:** commit 17df3fb · **Documents:** `br-forms.md` · **Settings:** none
1. Delete `%TEMP%\MarkdownMidget-timing.log` if it exists. Start the app normally, open the document, press Ctrl+E twice and close.
2. Repeat with `MDM_TIMING=1`, as in section 1.3.
- **Expected:** After step 1, there is no log file. After step 2, the log has one line per phase: time of day, sequence, phase and whole milliseconds.
- **Type:** Both. Automated: `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture`. Human: the environment variable in the real app.

### SWT — Switching back to the formatted view

#### SWT-01 A large file shows the busy box, then "Drawing page…"
- **Change:** Added: "Switching from the Markdown source view back to the formatted view shows the busy spinner" · **Documents:** `large-600kb.md` · **Settings:** open in the formatted view, press Ctrl+E and wait
1. Press Ctrl+E to go back to the formatted view. Watch the window.
- **Expected:** A busy box over the source view says "Switching to the formatted view…". When the formatted page replaces it, the status bar says "Drawing page…" until the page is drawn. There is no flicker and no blank flash.
- **Type:** Both. Automated: `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame`. Human: how it looks.

#### SWT-02 A small file switches with no busy box
- **Change:** Added: spinner · **Documents:** `br-forms.md` · **Settings:** source view
1. Press Ctrl+E several times.
- **Expected:** Each switch finishes with no busy box, no flash and no flicker.
- **Type:** Human. The 200 ms threshold and flashing are visual.

#### SWT-03 Typing and Ctrl+B are blocked during the switch, and nothing is lost
- **Change:** Added: "until the switch is done the source view can't be typed in" · **Documents:** `large-600kb.md` · **Settings:** source view
1. At the top, type `EDIT-MARK` on a new line.
2. Press Ctrl+E. While the busy box shows, type `abc` and press Ctrl+B.
- **Expected:** `abc` isn't typed and nothing turns bold. After the switch, `EDIT-MARK` is in the formatted view and `abc` isn't.
- **Type:** Human. Keyboard input during a real WebView2 load.

#### SWT-04 Pressing Ctrl+E twice gives one switch
- **Change:** Added: spinner · **Documents:** `large-600kb.md` · **Settings:** source view
1. Press Ctrl+E twice quickly.
- **Expected:** One switch to the formatted view. It doesn't bounce back to the source view, and the busy box and status note clear.
- **Type:** Both. Automated: `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator`. Human: real key presses.

#### SWT-05 Replace All during the switch replaces nothing
- **Change:** Added: spinner · **Documents:** `large-600kb.md` · **Settings:** source view
1. Press Ctrl+F. Search for `apple` and replace it with `pear`.
2. Press Ctrl+E, and click **Replace All** while the busy box shows.
- **Expected:** The Find dialog says "Switching views — nothing replaced." After the switch, the document still says `apple`.
- **Type:** Human. The Find dialog during a real switch.

#### SWT-06 Ctrl+E straight after the page appears leaves nothing behind
- **Change:** Added: spinner · **Documents:** `large-600kb.md` · **Settings:** source view
1. Press Ctrl+E. As soon as the formatted page appears, press Ctrl+E again.
- **Expected:** You're back in the source view, with no busy box and no "Drawing page…" left in the status bar. The text is unchanged.
- **Type:** Human. Timing against the real paint.

#### SWT-07 Read-only documents and Help stay read-only
- **Change:** Added: spinner · **Documents:** `large-600kb.md`, the Help window · **Settings:** Edit ▸ Read Only on
1. Press Ctrl+E twice. Try to type in each view.
2. Open **Help ▸ View Help** and try to type.
- **Expected:** You can't type in either view, and **Edit ▸ Read Only** stays ticked. Help stays read-only.
- **Type:** Human. The read-only state after a real switch.

### FM — Front matter

#### FM-01 Front matter shows as a grey block with a tooltip
- **Change:** Fixed: "YAML front matter survives a save from the formatted view" · **Documents:** `front-matter.md` · **Settings:** Spell Check on
1. Open the document. Hover over the grey block.
- **Expected:** The top of the document is a grey code block showing its `---` lines. The title has no `*`. Hovering shows the tooltip "Front matter". Words inside the block aren't underlined, but "misspeled" below it is.
- **Type:** Both. Automated: `front-matter.test.mjs` "front matter opens as no edit and saves byte for byte …" and "… its words are code to spell check". Human: the look and the tooltip.

#### FM-02 A save is byte-identical, including after editing a value
- **Change:** Fixed: front matter · **Documents:** `front-matter.md`, `front-matter-blank-lines.md`, `%TEMP%\mdm-test-docs\front-matter-bom-crlf.md` (generated, see 1.2), `front-matter-at-eof.md` · **Settings:** formatted view
1. Open each document, choose **File ▸ Save As…** and save under a new name. Compare with `fc.exe /b`.
2. In `front-matter.md`, change `draft: true` to `draft: false` and save. Compare with the original.
3. In `front-matter-at-eof.md`, add `, edited` to the end of the `title:` line. Save under a new name and compare. Reopen that file and save it again.
- **Expected:** In step 1, every file is identical, `front-matter-at-eof.md` included. The byte-order mark and CRLF endings are kept. In step 2, only the `draft:` line differs. In step 3, the `title:` line differs and the file gains a final newline. The second save changes nothing.
- **Type:** Both. Automated: the fixture round-trip check (byte-identical for all four on master 437ccc9) and `front-matter.test.mjs` "front matter opens as no edit and saves byte for byte …". Human: the host's save, byte-order mark and line endings.

#### FM-03 Enter after the closing `---` still saves as front matter
- **Change:** Fixed: front matter · **Documents:** `front-matter.md` · **Settings:** formatted view
1. Put the caret at the end of the closing `---` line in the grey block and press Enter. Save and reopen.
- **Expected:** The file still starts with the same front matter, and the new line is saved as a blank line after it. On reopen, the block is still grey front matter.
- **Type:** Both. Automated: `front-matter.test.mjs` "Enter and typing edit its text …". Human: the real key press.

#### FM-04 Heading, list and style commands are refused inside it
- **Change:** Fixed: front matter · **Documents:** `front-matter.md` · **Settings:** formatted view
1. Put the caret in the grey block. Press Ctrl+1, click the bullet list button and apply a style from the menus. Type `## ` at the start of a line.
- **Expected:** The block stays a grey front matter block. Nothing turns into a heading, list or quote. Typed text goes in as plain text.
- **Type:** Both. Automated: `front-matter.test.mjs` "… input rules and the toolbar cannot make it another block …". Human: the real toolbar and menus.

#### FM-05 Line numbers and Ctrl+G work inside and after it
- **Change:** Fixed: front matter; #10 · **Documents:** `front-matter.md` · **Settings:** Show Line Numbers on
1. Read the margin. Press Ctrl+G to lines 3, 6 and 8.
- **Expected:** The block reads `1–6` and the heading reads `8`. Go to Line reaches each line and reads `Ln N`.
- **Type:** Both. Automated: `front-matter.test.mjs` "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line …". Human: the margin.

### TBL — Tables

#### TBL-01 A no-edit save keeps each table's layout
- **Change:** Fixed: "Saving from the formatted view keeps each table's layout" · **Documents:** `tables.md` · **Settings:** formatted view
1. Open the document and save it under a new name with **File ▸ Save As…**. Compare with `fc.exe /b`.
- **Expected:** The file is identical, every table included. Tables change only after they're edited: TBL-02, TBL-03, TBL-06 and TBL-07 cover what an edit changes.
- **Type:** Both. Automated: `table-fidelity.test.mjs` "…: byte-identical; edited, saved, reopened and saved again" (aligned, unaligned, GitHub styles, empty cells, Prettier …) and the fixture round-trip check. Human: one save through the app.

#### TBL-02 Editing a cell changes only that row, unless the column widens
- **Change:** Fixed: tables · **Documents:** `tables.md` · **Settings:** formatted view
1. In **Aligned**, change `3` to `4`. Save and compare.
2. In **Prettier style**, change `Mercury` to `Mercury-long-name`. Save and compare.
- **Expected:** In step 1, only the `apple` row differs. In step 2, that column widens in every row of that table only, and the delimiter row widens to match.
- **Type:** Both. Automated: `table-fidelity.test.mjs` "aligned, a cell grows" and "Prettier, a cell grows past its width". Human: editing in the real view.

#### TBL-03 Old `| <br /> |` cells now open empty, and save as `| |` once their table is edited
- **Change:** Fixed: "an empty cell is no longer saved as `<br />`" · **Documents:** `tables.md` · **Settings:** formatted view
1. Open the document and save it under a new name with no edit.
2. In **Empty cells written by earlier versions**, change `h2` to `h2X`. Save, then reopen the saved file and save it again.
- **Expected:** In **Empty cells written by earlier versions**, the `<br />` cells show empty. In step 1, the file is identical. In step 2, only that table's header row and its two `<br />` rows change, to `| | text |` and `| text | |`. The second save changes nothing.
- **Type:** Automated (Claude). `roundtrip.test.mjs` InlineBreakSurvives "a cell holding only a break loads as an empty cell", and the fixture round-trip check.

#### TBL-04 A new table saves aligned, with columns at least 3 wide
- **Change:** Fixed: "a new table is lined up unless a cell is longer than 80 characters" · **Documents:** a new document · **Settings:** formatted view
1. Insert a table from the toolbar. Type `a`, `b` in the header and `1`, `2` in a row. Save and open the file in Notepad.
2. Type 81 characters into one cell and save again.
- **Expected:** In step 1, the table is lined up, with each column at least 3 characters wide (`| a   | b   |`) and empty cells saved empty. In step 2, the table is saved unaligned.
- **Type:** Both. Automated: `table-fidelity.test.mjs` "a new table: aligned, columns at least 3 wide, up to 80 characters in a cell; unaligned past it; empty cells stay empty". Human: inserting from the toolbar.

#### TBL-05 A large table-heavy document doesn't grow on save
- **Change:** Fixed: "A file with long table cells no longer grows several times over" · **Documents:** `large-600kb.md` · **Settings:** none
- **Expected:** A no-edit save is the same size as the file, and identical to it.
- **Type:** Automated (Claude). `table-fidelity.test.mjs` "wide-cell repro: the save is the size of the file …", and the fixture round-trip check on `large-600kb.md` (identical on master a4577ae).

#### TBL-06 A centred column written left-justified now keeps its layout until the table is edited
- **Change:** Fixed: tables ("stays lined up at the column widths it was written with") · **Documents:** `tables.md` · **Settings:** none
1. Save the document with no edit.
2. In **Aligned, a centred column written left-justified**, change `red` to `pink`. Save, then reopen and save again.
- **Expected:** In step 1, the table is identical. In step 2, the `Note` header and the edited row are re-centred: `| Note   |` becomes `|  Note  |`, and the cell saves as `|  pink  |`. The `fig` row is identical, and the second save changes nothing. Section 5 lists this re-centring as a candidate limitation.
- **Type:** Automated (Claude). Fixture round-trip check, with and without the edit.

#### TBL-07 Outer pipes and CJK tidying now happen only after an edit, and are stable
- **Change:** Fixed: tables · **Documents:** `tables.md` · **Settings:** none
1. Save the document with no edit.
2. In **No outer pipes**, change `2` to `3`. In **CJK**, change `3` to `4`. Save, then reopen and save again.
- **Expected:** In step 1, both tables are identical. In step 2, **No outer pipes** gains outer pipes (`|a|b|`, `|---|---|`, `|1|3|`), and the edited **CJK** row loses its extra padding (`| 3  |` becomes `| 4 |`). The second save changes nothing.
- **Type:** Automated (Claude). Fixture round-trip check, with the edits and a second pass.

### BR — Inline line breaks

#### BR-01 An inline `<br>` shows as a line break
- **Change:** Fixed: "An inline `<br>` … is no longer deleted when a document is opened" · **Documents:** `br-forms.md` · **Settings:** formatted view
1. Open the document.
- **Expected:** Each `<br>`, `<br/>` and `<br />` shows as a line break, in the paragraphs, the table cells, the list items and the quote. No text is joined.
- **Type:** Both. Automated: `roundtrip.test.mjs` InlineBreakSurvives "an inline break renders as a line break". Human: WebView2 rendering.

#### BR-02 Every form is kept on save, and so is a hard break before it
- **Change:** Fixed: inline `<br>` · **Documents:** `br-forms.md` · **Settings:** none
- **Expected:** A no-edit save is identical, including `line one<br>line two`, the backslash break before `<br>`, and the plain line ending before `<br>`. It is still identical after an edit elsewhere.
- **Type:** Automated (Claude). `roundtrip.test.mjs` InlineBreakSurvives "the line ending before an inline break is kept …", and the fixture round-trip check (identical on master a4577ae).

#### BR-03 An empty-line marker paragraph still works
- **Change:** Fixed: inline `<br>` · **Documents:** `br-forms.md` · **Settings:** none
- **Expected:** The paragraph that is only `<br />` opens as an empty line and saves as `<br />`.
- **Type:** Automated (Claude). `roundtrip.test.mjs` InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line".

### LST — Lists (#11)

#### LST-01 A list item that starts with a block keeps it
- **Change:** Fixed: "A list item that starts with a quote, code block, table, heading, rule or another list keeps it" · **Documents:** `list-leading-blocks.md` · **Settings:** none
- **Expected:** A no-edit save is identical. `- > quoted text` stays as written, not `- <br />`, and the task checkboxes survive.
- **Type:** Automated (Claude). `roundtrip.test.mjs` ListItemLeadingBlockSurvives, and the fixture round-trip check (identical on master a4577ae).

#### LST-02 A paragraph after a nested list keeps its blank line (#11)
- **Change:** #11, Fixed: "A paragraph after a nested list keeps its blank line" · **Documents:** `issue-11-list-paragraph.md` · **Settings:** none
- **Expected:** A no-edit save is identical, including the three cases inside quotes. Reopened, each paragraph is still a paragraph, not part of the list's last item.
- **Type:** Automated (Claude). `roundtrip.test.mjs` ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose, an item after, a quote tail, a table", and the fixture round-trip check (identical on master a4577ae).

#### LST-03 The same, when the list and paragraph are typed in the editor
- **Change:** #11 · **Documents:** a new document · **Settings:** formatted view
1. Type `- one`, Enter, Tab, `nested`, Enter, Enter, Enter, then `After the list.` Make sure it is a plain paragraph.
2. Save, close and reopen. Press Ctrl+E.
- **Expected:** "After the list." is still a separate paragraph, with a blank line before it in the source.
- **Type:** Both. Automated: `roundtrip.test.mjs` ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote". Human: real typing.

### OPN — Opening in a new window

#### OPN-01 Open, Open Recent and Ctrl+O start a new window when this one has a document
- **Change:** Changed: "File ▸ Open, Open Recent and dropping … open it in a new window" · **Documents:** `br-forms.md`, `tables.md` · **Settings:** `tables.md` in Open Recent
1. Open `br-forms.md`. Use **File ▸ Open…** to open `issue-11-list-paragraph.md`.
2. In the first window, use Ctrl+O, then **File ▸ Open Recent ▸ tables.md**.
- **Expected:** Each file opens in its own new window. The first window still shows `br-forms.md`, with no prompt about unsaved changes.
- **Type:** Both. Automated: `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document`. Human: starting real windows.

#### OPN-02 An empty window opens the file in place, and a window still loading doesn't
- **Change:** Changed: "A window showing 'No document open', or a blank untitled document … still opens the first file itself" · **Documents:** `br-forms.md`, `tables.md` · **Settings:** none
1. Press Ctrl+W to get "No document open", then open `br-forms.md`.
2. Press Ctrl+N. In the new blank window, open `tables.md`.
3. Press Ctrl+N, type a letter, and open `tables.md`.
4. Start the app with `large-3mb.md` on the command line. While it loads, use **File ▸ Open Recent** or drop `drop-01.md`.
- **Expected:** Steps 1 and 2 open in the same window. Step 3 opens a new window and keeps the typed letter. Step 4 opens a new window, and the large file still loads in the first one.
- **Type:** Both. Automated: `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way`. Human: real windows and timing.

#### OPN-03 A file dropped on the formatted view is the real file
- **Change:** Fixed: "A markdown file dropped on the formatted view opens as the file itself" · **Documents:** `drop-01.md` · **Settings:** a blank untitled window in the formatted view
1. Drag `drop-01.md` from File Explorer onto the editor.
2. Add a word and press Ctrl+S. Open the file in Notepad. Check **File ▸ Open Recent**.
- **Expected:** The title is `drop-01.md` with no `*`. Save writes to the dropped file, and the word is in Notepad. The file is on Open Recent.
- **Type:** Both. Automated: `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and `file-drop.test.mjs` "postWithFiles hands the host the dropped files …". Human: a real drop and WebView2's file path.

#### OPN-04 A drop opens at most 10 windows
- **Change:** Changed: "A drop opens at most 10 new windows; the status bar names the rest" · **Documents:** `drop-01.md` … `drop-12.md` · **Settings:** a window with a document
1. Select all 12 drop files in File Explorer and drop them on the editor.
- **Expected:** Ten new windows open. The status bar says "At most 10 new windows at once; not opened: drop-11.md, drop-12.md" (the names can be in a different order).
- **Type:** Both. Automated: `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note`. Human: a real multi-file drop.

#### OPN-05 A picture drop embeds, and a folder or zip gets a note
- **Change:** Changed: drops; beta1 picture routing · **Documents:** `picture.png`, `drop-01.zip`, any folder · **Settings:** a window with a document
1. Drop `picture.png`, then `drop-01.zip`, then a folder.
- **Expected:** The picture is inserted at the caret. The zip and the folder each give a status note naming them (for example "Not a picture or a markdown file: drop-01.zip"). No window opens and the document is unchanged.
- **Type:** Both. Automated: `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder`. Human: a real drop, and folders, which no test covers.

#### OPN-06 An encrypted `.mdenc` drop asks for the password
- **Change:** Changed: drops · **Documents:** an `.mdenc` file (see Help, *Secure Markdown*, to make one) · **Settings:** a blank untitled window
1. Drop the `.mdenc` file on the editor.
- **Expected:** The password prompt appears. The right password opens the document, and Cancel leaves the window as it was.
- **Type:** Human. The password dialog on the drop path has no test.

#### OPN-07 A file already open elsewhere brings that window forward
- **Change:** Changed: "Opening the file this window already has just brings it forward"; beta1 #1 · **Documents:** `drop-02.md`, `br-forms.md` · **Settings:** none
1. Open `drop-02.md` in window A and `br-forms.md` in window B.
2. From window B, open `drop-02.md` with File ▸ Open, then with Open Recent, then by dropping it. In window A, open `drop-02.md` again.
- **Expected:** Each time, window A comes to the front and no new window stays open.
- **Type:** Both. Automated: `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` (same-path case). Human: real windows coming to the front.

#### OPN-08 A drop during crash recovery goes to a new window
- **Change:** Changed: drops · **Documents:** a copy of `br-forms.md`, `drop-03.md` · **Settings:** Edit ▸ Settings, backups on
1. Open the copy, type a word, and wait 10 seconds without saving.
2. In Task Manager, end the MarkdownMidget task. Start the app again.
3. As soon as the recovered document appears, drop `drop-03.md` on it.
- **Expected:** `drop-03.md` opens in a new window. The recovered window keeps your word and stays marked unsaved.
- **Type:** Human. Crash recovery and process start-up.

#### OPN-09 Dropping an Outlook attachment or a file inside a zip
- **Change:** Changed: drops (exploratory) · **Documents:** a `.md` email attachment; a `.md` inside an opened zip in File Explorer · **Settings:** a window with a document
1. Drag the attachment from Outlook onto the editor. Note the title and where Save writes.
2. Open a zip in File Explorer and drag a `.md` from it onto the editor. Note the same.
- **Expected:** Record what happens. It's a FAIL if Save quietly writes to a temporary copy you can't find again.
- **Type:** Human. Outlook and zip shell drops can't be simulated.

#### OPN-10 File ▸ Open offers encrypted documents as their own type, in both dialogs
- **Change:** Changed: "File ▸ Open now always offers encrypted documents as their own type" · **Documents:** fresh copies in `%TEMP%\mdm-test-copies` (step 1), with `secret.mdenc` made from `br-forms.md` in step 1 and `secret2.mdenc` in step 5, both deleted in step 6 · **Settings:** Always use the built-in file picker and Also list encrypted documents (`*.mdenc`) under Markdown, both cleared in step 1 and set in the steps; settings.json backed up in step 1 and restored in step 6
1. Close every Markdown Midget window, back up your settings as in DLG-01 step 1, and make fresh copies of the test documents as in section 1.2 step 1, so the folder holds no `.mdenc` file. Open `br-forms.md` from `%TEMP%\mdm-test-copies`, and in **Edit ▸ Settings…** clear **Always use the built-in file picker** and **Also list encrypted documents (`*.mdenc`) under Markdown**, and click OK. Use **File ▸ Save As…**, pick the **Secure Markdown (\*.mdenc)** type, save as `secret.mdenc` in the same folder with a password you note down, then press Ctrl+W.
2. Click **File ▸ Open…** (Windows' dialog) and go to `%TEMP%\mdm-test-copies` if it isn't there. Look at the type list and at the files listed on the type it starts on, then pick **Secure Markdown (\*.mdenc)**, then **All files (\*.\*)**. Cancel.
3. In **Edit ▸ Settings…**, tick **Also list encrypted documents (`*.mdenc`) under Markdown**, read the text under it, and click OK. Do step 2 again.
4. In **Edit ▸ Settings…**, tick **Always use the built-in file picker** and click OK. Do step 2 again in the built-in picker, then open **File ▸ Open…** once more, pick **Secure Markdown (\*.mdenc)**, open `secret.mdenc` and type the password.
5. In **Edit ▸ Settings…**, clear **Also list encrypted documents (`*.mdenc`) under Markdown** and click OK. Do step 2 again in the built-in picker. Then use **File ▸ Save As…**, type `secret2` and save.
6. Close every window, put your settings back as in DLG-01 step 4, and delete the two files this test made: `Remove-Item "$env:TEMP\mdm-test-copies\secret.mdenc", "$env:TEMP\mdm-test-copies\secret2.mdenc"`.
- **Expected:** Every Open dialog in steps 2 to 5 lists four types in this order: Markdown, Secure Markdown (\*.mdenc), Text (\*.txt), All files (\*.\*), and starts on Markdown. With the setting cleared (steps 2 and 5) Markdown is "Markdown (\*.md;\*.markdown)" and doesn't list `secret.mdenc`; with it ticked (steps 3 and 4) Markdown is "Markdown (\*.md;\*.markdown;\*.mdenc)" and lists `secret.mdenc`. Secure Markdown always lists `secret.mdenc` and no other file, and All files lists every file in the folder. In step 3 the setting's name shows in full, not cut off, and the text under it says File ▸ Open always lists encrypted documents under their own type and under All files. In step 4 the password prompt appears and `secret.mdenc` opens. In step 5 Save As starts on Secure Markdown and saves `secret2.mdenc` in the same folder with no password prompt, and the title bar changes to `secret2.mdenc`.
- **Control:** on build 1126 (1.0.0-rc3), step 2 shows three types, with no Secure Markdown.
- **Type:** Both. Automated: `PickerParityTests.FileOpenOffersSaveAsEncryptedTypeSecondAndStillStartsOnMarkdown`, `PickerParityTests.EachSharedFilterOffersExactlyTheseTypes`, `PickerParityTests.TheBuiltInPickerOffersWindowsTypesInOrderWithTheSameDefault`, `PickerParityTests.TheListShowsMdencUnderTheTypesThatNameItAndUnderAllFiles`, `SecureUiTests.OnlyTheOpenFiltersMarkdownTypeIsOptIn`. Human: Windows' dialog, the built-in picker window, the password prompt and the Settings dialog, which need the app; no test can build the picker window, because its icon only loads inside the app.

### BIG — Large documents

#### BIG-01 A document over 512 KB opens with line numbers and spell check off
- **Change:** Added: "A document over 512 KB opens with line numbers and spell check off" · **Documents:** `large-600kb.md` · **Settings:** Show Line Numbers on, Spell Check on
1. Open the document. Read the status bar and the **View** menu. Press Ctrl+E and check again.
- **Expected:** The status bar says "Large document: line numbers and spell check are off. Turn them on from View ▸ Line Numbers ▸ Show Line Numbers and View ▸ Spell Check." It stays visible and isn't replaced within a few seconds. Both items are unticked, and the toolbar button isn't pressed, in both views. There are no squiggles.
- **Type:** Both. Automated: `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document`. Human: the note, ticks, margins and squiggles.

#### BIG-02 Saved settings don't change, and a small document follows them
- **Change:** Added: large documents ("your saved settings don't change") · **Documents:** `large-600kb.md`, `line-numbers.md` · **Settings:** as BIG-01
1. With the large document open, open `line-numbers.md` in a new window.
- **Expected:** The small document has line numbers and spell check on, as saved.
- **Type:** Both. Automated: `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again`. Human: the real settings.

#### BIG-03 Turning a feature on sticks across Ctrl+E
- **Change:** Added: large documents · **Documents:** `large-600kb.md` · **Settings:** as BIG-01
1. Turn on **Show Line Numbers**. Press Ctrl+E twice. Turn on **Spell Check** and press Ctrl+E.
2. Open `line-numbers.md` in a new window after changing the saved settings to off.
- **Expected:** In step 1, both stay on for the large document in both views. In step 2, the small document follows the saved settings.
- **Type:** Both. Automated: `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again`. Human: the menu wiring.

#### BIG-04 A load or switch over 5 seconds turns both off
- **Change:** Added: "A document whose opening or view switch takes more than 5 seconds gets the same" · **Documents:** none · **Settings:** none
- **Expected:** A document whose load or switch takes more than 5 seconds gets both off and the note from then on.
- **Type:** Automated (Claude). `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note`.

#### BIG-05 Reloading after an external change keeps the choices
- **Change:** Added: large documents ("A reload keeps it") · **Documents:** `large-copy.md`, a copy of `large-600kb.md` · **Settings:** as BIG-01
1. In PowerShell, make the copy: `Copy-Item "$env:TEMP\mdm-test-docs\large-600kb.md" "$env:TEMP\mdm-test-copies\large-copy.md"`. Open `large-copy.md` and turn on **Show Line Numbers**.
2. In PowerShell, append a line to the same file: `Add-Content "$env:TEMP\mdm-test-copies\large-copy.md" "External line."`
3. Reload when the app offers it.
- **Expected:** After the reload, line numbers are still on and spell check is still off. The new line is there.
- **Type:** Human. The commit notes the reload wiring as a manual check.

#### BIG-06 Ctrl+W resets the ticks
- **Change:** Added: large documents ("closing it" forgets the choice) · **Documents:** `large-600kb.md` · **Settings:** as BIG-01
1. Turn on **Show Line Numbers** and press Ctrl+W. Open the **View** menu.
- **Expected:** On the "No document open" screen, the ticks show your saved settings again.
- **Type:** Both. Automated: `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings`. Human: the close wiring.

#### BIG-07 Save As in the external-change conflict keeps the choices, and the name decides encryption
- **Change:** Added: large documents; Fixed: "Save your current version as… now encrypts a file you name .mdenc" · **Documents:** `large-copy.md`, made as in BIG-05 step 1; `br-forms.md` in `%TEMP%\mdm-test-copies` for steps 4 to 7 · **Settings:** as BIG-01
1. Open `large-copy.md`, turn on **Show Line Numbers**, and type a word without saving.
2. In PowerShell, append a line to the same file: `Add-Content "$env:TEMP\mdm-test-copies\large-copy.md" "External line."`
3. When the app reports the conflict, choose to save under a new name.
4. Open `br-forms.md` and type a word without saving. In PowerShell, run `Add-Content "$env:TEMP\mdm-test-copies\br-forms.md" "External line."`. When the app reports the conflict, choose to save under a new name, pick **All files (\*.\*)**, type `mine.mdenc`, and click **Cancel** in the password prompt.
5. Run the same `Add-Content` again. At the conflict, save under a new name again: **All files (\*.\*)**, `mine.mdenc`, and this time choose a password. Answer **Yes** to keep editing your saved version. Close the window and open `mine.mdenc` from **File ▸ Open Recent**.
6. In PowerShell, run `$d = "$env:TEMP\mdm-test-copies"; Copy-Item "$d\mine.mdenc" "$d\mine-old.mdenc"`. In the app, type a word and press Ctrl+S, then type another word without saving. Run `Copy-Item "$d\mine-old.mdenc" "$d\mine.mdenc" -Force`. At the conflict, save under a new name: **All files (\*.\*)**, `mine.md`. Read the warning and click **Yes**. When the next box asks "Keep editing your saved version (mine.md)?", click **Yes**. Open `mine.md` in Notepad.
7. Close every window and make fresh copies of the test documents as in section 1.2 step 1.
- **Expected:** In step 3 the document is saved under the new name, line numbers are still on, and spell check is still off. In step 4 nothing is saved: there is no `mine.mdenc`, and the window still shows your word, marked unsaved. In step 5 a password prompt appears, `mine.mdenc` is saved, the title bar shows `mine.mdenc` with 🔒, and opening it again asks for the password. In step 6 a warning says the copy will be readable by anyone; after Yes, `mine.md` is saved, and after Yes in the next box the title bar shows `mine.md` with no 🔒. Notepad shows your words as plain text.
- **Type:** Both. Automated: `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices`, `SecureUiTests.TheNameDecidesWhatASaveAsksAndThePasswordTheWindowKeeps`, `SecureUiTests.BackingOutOfThePasswordOrTheWarningWritesNothing`. Human: the conflict dialog, the password prompt, the warning and the files saved, which need the app.

#### BIG-08 A 3 MB document opens and switches without a long hang
- **Change:** Added: large documents (Ctrl+E on a 2.8 MB document used to hang for about 20 seconds) · **Documents:** `large-3mb.md` · **Settings:** start with `MDM_TIMING=1`
1. Open the document. Press Ctrl+E, wait, and press Ctrl+E again. Type a word.
- **Expected:** Line numbers and spell check are off, with the note. Each switch finishes, with the busy box on the way back. Typing is responsive. Attach the timing log lines to the note.
- **Type:** Human. Perceived timing on a real machine.

### SRC — Block-level source preservation

> **Applies from the first build that includes source-keep.** Before that build, mark every SRC test N/A. The design is as follows. Saving from the formatted view, Save As, backups, and Formatted → Source all write untouched top-level blocks byte for byte from the original text. Only edited blocks are re-serialised, and a no-edit save is byte-identical. On master a4577ae, `source-keep-roundtrip.md` comes back heavily rewritten, which is what these tests guard against.

#### SRC-01 A no-edit save is byte-identical
- **Change:** source preservation · **Documents:** `source-keep-roundtrip.md`, then every other fixture and `large-600kb.md` · **Settings:** formatted view
1. Open the document, click around without typing, and use **File ▸ Save As…** to save it under a new name.
2. Compare with `fc.exe /b`.
- **Expected:** "FC: no differences encountered" for every document. That includes `~ * [ _` text, both rules, the `*` and `+` lists, the `1)` list, the setext heading, reference definitions, the HTML comment and the indented code.
- **Type:** Both. Automated: fixture round-trip check on every fixture. Human: the host's save path.

#### SRC-02 Formatted → Source with no edit shows the original text
- **Change:** source preservation · **Documents:** `source-keep-roundtrip.md` · **Settings:** open in the formatted view
1. Press Ctrl+E. Compare the source view with the file in Notepad.
- **Expected:** The text is identical, with `* star bullet one`, `Setext heading level two` and its underline, and `~tilde~` as written.
- **Type:** Both. Automated: fixture round-trip check. Human: the real switch.

#### SRC-03 Editing one block changes only that block
- **Change:** source preservation · **Documents:** `source-keep-roundtrip.md` · **Settings:** formatted view
1. At the end of the last paragraph, type ` Edited.` Save As under a new name and compare with `fc.exe`.
- **Expected:** Only the last paragraph's line differs. Every other line is identical.
- **Type:** Both. Automated: fixture round-trip check with that one edit. Human: the host's save.

#### SRC-04 Editing a block in the middle leaves its neighbours alone
- **Change:** source preservation · **Documents:** `source-keep-roundtrip.md` · **Settings:** formatted view
1. In "Bold around code", change `now` to `today`. Save As and compare.
- **Expected:** Only that paragraph differs, and it may be written in the app's conventions. The `* star` list after it, the `+` list, the rules, the reference definitions and the HTML comment are identical.
- **Type:** Both. Automated: fixture round-trip check with that edit. Human: the host's save.

#### SRC-05 Adding and deleting blocks
- **Change:** source preservation · **Documents:** `source-keep-roundtrip.md` · **Settings:** formatted view
1. Add a paragraph `New paragraph.` after "Rule written with dashes:". Delete the "Rule written with stars:" paragraph. Save As and compare.
- **Expected:** The new paragraph appears and the deleted one is gone. Every other block is identical, including the blank lines between untouched blocks.
- **Type:** Both. Automated: fixture round-trip check with those edits. Human: the host's save.

#### SRC-06 Undoing back to the original saves identical bytes
- **Change:** source preservation · **Documents:** `source-keep-roundtrip.md`, `tables.md` · **Settings:** formatted view
1. Edit a word in two blocks and in one table cell. Undo every edit until the `*` goes. Save As and compare.
- **Expected:** Identical to the original.
- **Type:** Human. Real undo history.

#### SRC-07 Backups hold the preserved text
- **Change:** source preservation · **Documents:** a copy of `source-keep-roundtrip.md` · **Settings:** backups on
1. Edit the last paragraph and wait 10 seconds without saving.
2. Copy the newest file from `%LocalAppData%\MarkdownMidget\backup` to another folder, and compare the copy with the original.
- **Expected:** Only the last paragraph differs.
- **Type:** Human. The backup timer and folder.

#### SRC-08 Line endings and the byte-order mark are kept
- **Change:** source preservation · **Documents:** `%TEMP%\mdm-test-docs\front-matter-bom-crlf.md` (generated, see 1.2); a CRLF copy of the corpus made with the commands below · **Settings:** formatted view

  ```powershell
  $t = [IO.File]::ReadAllText("$env:TEMP\mdm-test-copies\source-keep-roundtrip.md") -replace "`n", "`r`n"
  [IO.File]::WriteAllText("$env:TEMP\mdm-test-copies\source-keep-crlf.md", $t)
  ```

1. Save As each document with no edit, and compare.
2. Edit the last paragraph of the CRLF copy, Save As and compare.
- **Expected:** In step 1, both are identical. In step 2, only the last paragraph differs, and every line still ends in CRLF.
- **Type:** Human. The host applies line endings and the byte-order mark.

### INST — Install and update

#### INST-01 Updating over an existing install keeps the .md default
- **Change:** Fixed: "Updating Markdown Midget now keeps your file associations" · **Documents:** a copy of `br-forms.md` · **Settings:** this build installed and registered; another app that opens `.md` files installed, such as Markdown Monster or Visual Studio Code
1. Right-click the copy ▸ **Open with** ▸ **Choose another app** ▸ **Choose an app on your PC**, pick `%LocalAppData%\Programs\MarkdownMidget\MarkdownMidget.exe`, then **Always**.
2. Run **File ▸ Windows Integration ▸ Register as .md editor…** again. Then, if **Help ▸ About Markdown Midget** offers an update, click **Update**; if not, write N/A for this part in the note.
3. After each step, double-click the copy and look at Windows **Settings ▸ Apps ▸ Default apps** for `.md`.
- **Expected:** The copy opens in Markdown Midget each time, Settings still names Markdown Midget for `.md`, and Windows shows no notice that an app default was reset.
- **Control:** on rc1 (build 328), step 1 then Register resets `.md` to the other app. If that doesn't happen, this test can't fail; say so in the note.
- **Type:** Human. Only a person can set a Windows default app, and no test may touch the real registry. An update is carried out by the version already installed, so it proves the fix only from a build that has it.

#### INST-02 Register with Move keeps a downloaded copy you chose working
- **Change:** Fixed: "Updating Markdown Midget now keeps your file associations" · **Documents:** a copy of `br-forms.md` · **Settings:** this build's exe in Downloads; another app that opens `.md` files installed
1. Right-click the copy ▸ **Open with** ▸ **Choose another app** ▸ **Choose an app on your PC**, pick the exe in Downloads, then **Always**.
2. From that exe, run **File ▸ Windows Integration ▸ Register as .md editor…** with **Move the downloaded file into the app folder** ticked.
3. Close every Markdown Midget window and double-click the copy.
- **Expected:** The download is gone from Downloads, and the copy opens in the installed Markdown Midget with no error and no app chooser.
- **Type:** Human. Windows decides what a default chosen that way runs, and no test may touch the real registry.

#### INST-03 Make default, and the notice after an update
- **Change:** Added: "Markdown Midget now helps you set it as the .md default" and "After an update, Markdown Midget now tells you if Windows doesn't open .md files with it"; Fixed: "Registering with "Make it my default for .md files" now opens Settings on Markdown Midget's page" · **Settings:** this build installed and registered; this build's exe in Downloads; another app that opens `.md` files installed. To stand in for an update, close Markdown Midget and set `"LastRunVersion"` to `"v0"` in `%LocalAppData%\MarkdownMidget\settings.json`.
1. On Windows 11, then on Windows 10, click **File ▸ Windows Integration ▸ Make Markdown Midget the default…**.
2. Unregister, keeping the installed copy; open **Register as .md editor…** and hover **Make Markdown Midget the default…**; then register again.
3. Set `.md` to Markdown Midget and start it once. Set `.md` to the other app, stand in for an update, and start it from the Start menu: click **Not now**. Start it again.
4. Repeat step 3, ticking **Don't show this again** before **Not now**. Then repeat step 3 once more.
5. Repeat step 3 with a copy of the exe outside `%LocalAppData%\Programs\MarkdownMidget\`.
6. Repeat step 3, but start it by opening a `.md` file with **Open with** ▸ **Markdown Midget**. If **Help ▸ About Markdown Midget** offers an update, also apply it with a document open.
7. Repeat step 3, and while the notice shows, start a second Markdown Midget from the Start menu.
8. Close Markdown Midget and delete the `"MdOpensWithUs"` entry from settings.json, as a copy updated from rc1 has none. With `.md` set to the other app (**Open with** ▸ **Choose another app** ▸ **Always**), stand in for an update and start it: click **Not now**. Start it again.
9. With rc1 (build 328) installed, registered and set as the `.md` default, apply the in-app update to this build (**Help ▸ About Markdown Midget** ▸ **Update**). While this build's first start is up, note in Windows Settings what `.md` opens with.
10. Unregister, then register with **Make it my default for .md files** ticked, and click **OK**.
11. Close every Markdown Midget window. Start this build's exe in Downloads and register it with **Move the downloaded file into the app folder** and **Make it my default for .md files** ticked.
- **Expected:** 1: Settings opens on Markdown Midget's page on Windows 11, and on Default apps on Windows 10. 2: the button is greyed out and its tooltip says to register first. 3: "Windows no longer opens .md files with Markdown Midget." shows on the first start only. 4: no notice in the last repeat. 5: no notice. 6: the notice appears once the document has loaded. 7: the second window shows no notice. 8: "Windows doesn't open .md files with Markdown Midget." on the first start only. 9: the note says what `.md` opened with; unless that is Markdown Midget, the notice says "Windows doesn't open .md files with Markdown Midget." 10: Settings opens on Markdown Midget's page (Windows 11 22H2+), as the message says. 11: after the installed copy starts, a message says it's registered and where Settings opens, then Settings opens on Markdown Midget's page (Windows 11 22H2+).
- **Type:** Human. Only a person can set a Windows default app, and no test may touch the real registry, open Settings or start the app.

### DLG — File dialogs

To see the crash notice without a real crash, start Markdown Midget from a PowerShell window with `MDM_SIMULATE_PICKER_CRASH` set to `1`. The helper that shows Windows' Open and Save dialog then dies of an access violation before the dialog appears, as a faulting add-on kills it. Only windows started from that PowerShell window, and the helpers they start, do this; close that PowerShell window to stop. It is a development aid: no menu or setting reaches it.

#### DLG-01 Cancel closes Windows' dialog and nothing else
- **Change:** Fixed: "Cancel in Windows' file dialog now just closes it" · **Documents:** `br-forms.md` · **Settings:** Always use the built-in file picker cleared in step 1; settings.json backed up in step 1 and restored in step 4
1. Close every Markdown Midget window and back up your settings: `$p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"; if (-not (Test-Path "$p.dlg-backup")) { Copy-Item $p "$p.dlg-backup" }`. Open `br-forms.md`, and in **Edit ▸ Settings…** clear **Always use the built-in file picker** and click OK.
2. Open each of these and press **Cancel** in Windows' dialog: **File ▸ Open…**, **File ▸ Save As…**, **File ▸ Export to PDF…**, **Insert ▸ Picture…**, and in **Edit ▸ Settings…** the **Import words from Word's custom dictionary…** button (then Cancel Settings).
3. Open **Edit ▸ Settings…** and look at **Always use the built-in file picker**; Cancel.
4. Close every window and put your settings back: `Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.dlg-backup" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force`.
- **Expected:** Every dialog in step 2 is Windows' own, and Cancel closes it with nothing after it: no notice, no built-in picker. In step 3 the setting is still clear.
- **Control:** on a build without this fix, such as build 864, the first Cancel in step 2 shows "Windows' file picker closed unexpectedly…", ticks the setting and opens the built-in picker. If it doesn't, this test can't fail; say so in the note.
- **Type:** Both. Automated: `PickerOutcomeTests.EveryExitCodeMeansWhatTheParentDoesWithIt`, `PickerOutcomeTests.AChosenPathComesBackTrimmed`. Human: the exit code the real helper returns, which needs the app. The cause was WPF ending the helper with code 0 when its anchor window closed, before `Shutdown(2)`; a test process can't host a second WPF application to show it.

#### DLG-02 A crash shows the notice with each clue, and the setting switches back
- **Change:** Added: "When Windows' Open or Save dialog crashes, Markdown Midget now says what it found"; Changed: "The file-dialog crash notice now saves a log you can open" · **Documents:** `br-forms.md` · **Settings:** `MDM_SIMULATE_PICKER_CRASH` (see above); Always use the built-in file picker cleared in step 1; settings.json backed up in step 1 and restored in step 5
1. Close every Markdown Midget window, back up your settings as in DLG-01 step 1, and in PowerShell run `$env:MDM_SIMULATE_PICKER_CRASH = '1'; & "$env:LOCALAPPDATA\Programs\MarkdownMidget\MarkdownMidget.exe" "$env:TEMP\mdm-test-copies\br-forms.md"`. In **Edit ▸ Settings…** clear **Always use the built-in file picker** and click OK.
2. Click **File ▸ Open…** and wait for the notice. Read it, and hover over **Open this folder in Explorer** and **Open the log**.
3. Click **Open the log** and read the log in the program that opens. Back in the notice, click **OK**, then Cancel the built-in picker that opens.
4. Open **Edit ▸ Settings…** and look at the setting. Clear it, click OK, close the window and the PowerShell window, start Markdown Midget from the Start menu, open `br-forms.md` from File ▸ Open Recent and click **File ▸ Open…**; Cancel it.
5. Close every window and put your settings back as in DLG-01 step 4.
- **Expected:** In step 2 Windows' dialog never appears; within a few seconds "Windows' file dialog crashed" opens over the window. It says the dialog closed unexpectedly, that the built-in picker takes over, and how to switch back. Under *What Windows recorded*: "Windows recorded the crash in coreclr.dll, a Microsoft file. That doesn't name the add-on…" (the simulated crash faults inside Windows, and .NET reports it; a self-contained build, rather than the framework-dependent one that section 1.1 installs, names `MarkdownMidget.exe` instead). Not a failure: "Windows has no record of this crash…" when Windows Error Reporting is off or suppressed for the shell you started from, as it is inside some automation harnesses; Windows then writes no Application Error event at all. Under the list heading, each add-on found on the list with its product, file name and what it hooks into, or "None of the add-ons on our list were found."; then a line counting the other add-ons found from outside Microsoft, which says the log names them. Once the clues are in, a line reads "The log was saved as C:\Users\…\AppData\Local\MarkdownMidget\logs\file-dialog-crash-…txt", the name being today's date and the crash's time (`file-dialog-crash-yyyy-MM-dd-HHmmss.txt`), and **Open the log** is enabled. The Explorer tooltip names `%TEMP%\mdm-test-copies`; the log's says it opens the saved log for a bug report. In step 3 the log opens in its own window, in the program Windows uses for `.txt` files (Notepad unless you changed it), and Markdown Midget and the notice are unaffected. Its first line is the crash's date and time with the offset from UTC, such as `2026-09-25 09:37:00 UTC-05:00`; the next starts "Markdown Midget 1.0.…: Windows' file dialog closed unexpectedly", then come the exit code `0xC0000005`, a line saying the built-in file picker was switched on (reason crash, this version and the time; DLG-08), a `Module coreclr.dll` line, the same add-ons with their paths, and every other add-on found that isn't Microsoft's. OK opens the built-in picker. In step 4 the setting is ticked; after clearing it, the new window shows Windows' own dialog.
- **Type:** Both. Automated: `PickerCrashCluesTests.ReadsTheFaultingModuleFromARealApplicationErrorEvent`, `AModuleWindowsHadAlreadyUnloadedIsNamedWithoutWindowsSuffix`, `AnEventThatIsNotAnApplicationErrorReadsAsNothing`, `PicksTheNewestRecordForThisHelperWithinTheWindow`, `ARecordFromAnotherHelperOrOlderThanTheWindowIsNoRecord`, `ALogThatCannotBeReadMeansNoRecordNotAnError`, `TheFaultingFileItselfDecidesWhetherItNamesTheCulprit`, `NoRecordIsItsOwnKind`, `TheFirstClueSaysHowFarTheRecordCanBeTrusted`, `FindsEveryKindOfHandlerOncePerDllWithWhatItDoes`, `AnEmptyOrUnreadableRegistryAndAFileReadThatThrowsFindNothingAndDoNotThrow`, `AScanOutOfTimeKeepsWhatItFoundContextMenusFirstAndStillLooksAtThumbnails`, `TheThumbnailStepStopsOnItsOwnDeadlineAndKeepsTheRest`, `MatchesTheCuratedListByFileNameOnly`, `EveryCuratedEntryNamesTheDllsItsRecordCites`, `TheOthersAreTheUnmatchedOnesNotFromMicrosoft`, `TheNoticeListsTheMatchesAndCountsTheRest`, `TheDetailsCarryEveryClueForABugReport`, `TheDetailsSayWhenWindowsRecordedNothingAndNothingIsInstalled`, `TheFolderIsTheDialogsOwnThenTheFirstRecentOneThenDocuments`, `TheLogHoldsTheDetailsUnderTheDateAndTime`, `TheLogIsNamedForTheLocalTimeOfTheCrashSoTheNamesSortByAge`, `TwoCrashesInOneSecondKeepBothLogs`, `OnlyTheNewestTwentyOfOurOwnLogsAreKeptAndNothingElseIsTouched`, `ALogFromBeforeTheClockWentBackIsNotKeptInPlaceOfTheNewOne`, `ALogThatCannotBeDeletedStaysAndNeitherStopsTheRestNorThrows`, `OpenTheLogHandsTheLogQuotedToExplorerItself`; `PickerChildTests.OnlyTheExactDevelopmentSwitchSimulatesACrash`. The log tests write to temp folders only. Human: the dialog, the log in the real `%LocalAppData%\MarkdownMidget\logs` and the program that opens it, and this machine's real event log and registry, which no test may read.

#### DLG-03 Explorer, the guide, dark mode, and a log that can't be saved
- **Change:** Added: "When Windows' Open or Save dialog crashes, Markdown Midget now says what it found"; Changed: "The file-dialog crash notice now saves a log you can open" · **Documents:** `br-forms.md` · **Settings:** as DLG-02; View ▸ Mode set to Dark in step 3 and back to what it was in step 5; the logs folder swapped for a file in step 4 and put back at its end
1. Do DLG-02 step 1, click **File ▸ Open…**, and in the notice click **Open this folder in Explorer**. Look at the badges on the files and right-click one. Also press F, H and L in the notice (no Alt).
2. Click **How to find the culprit**, and read the guide.
3. Click OK, Cancel the built-in picker, pick **View ▸ Mode ▸ Dark**, clear the setting again and click **File ▸ Open…**. Look at the notice, then click **How to find the culprit** with your browser in dark mode.
4. Click OK, Cancel the built-in picker and close every Markdown Midget window. Close any program that has a log open. In PowerShell, move the logs folder aside and put a file in its place: `if (-not (Test-Path "$env:LOCALAPPDATA\MarkdownMidget\logs.dlg-backup")) { Move-Item "$env:LOCALAPPDATA\MarkdownMidget\logs" "$env:LOCALAPPDATA\MarkdownMidget\logs.dlg-backup" -ErrorAction Stop }; if (-not (Test-Path "$env:LOCALAPPDATA\MarkdownMidget\logs")) { New-Item "$env:LOCALAPPDATA\MarkdownMidget\logs" -ItemType File }`. If Move-Item says the folder is in use, a program still has a log in it open: close it and run the line again. Do DLG-02 step 1 again, click **File ▸ Open…**, and in the notice click **Copy details** and paste into Notepad. Click OK, Cancel the built-in picker and close every Markdown Midget window. Then put the folder back, from any PowerShell window: `if (Test-Path "$env:LOCALAPPDATA\MarkdownMidget\logs" -PathType Leaf) { Remove-Item "$env:LOCALAPPDATA\MarkdownMidget\logs" }; if (-not (Test-Path "$env:LOCALAPPDATA\MarkdownMidget\logs")) { Move-Item "$env:LOCALAPPDATA\MarkdownMidget\logs.dlg-backup" "$env:LOCALAPPDATA\MarkdownMidget\logs" }`.
5. Put View ▸ Mode back, close every window and the PowerShell window, and put your settings back as in DLG-01 step 4.
- **Expected:** In step 1 Explorer opens on `%TEMP%\mdm-test-copies` in its own window, and Markdown Midget and the notice are unaffected; the letters open nothing. In step 2 the guide opens in your default browser from `%LocalAppData%\MarkdownMidget\file-dialog-crashes.html`: what a shell extension is, what we can and can't tell, how to read the clues, finding the culprit with ShellExView, program settings, updates, switching back and reporting; under Telling us it describes the log and Open the log. In step 3 the notice is dark with light text, the count line dimmer but readable, and a dark title bar; the guide is dark in a dark browser and light in a light one. In step 4 the notice shows the clues as in step 1, except that a count of other add-ons says Copy details names them; then "The log couldn't be saved (…). Copy details copies what it would have held.", and **Copy details** stands where **Open the log** was. The pasted text is what the log would have held: its first line is the crash's date and time, and the next starts "Markdown Midget 1.0.…: Windows' file dialog closed unexpectedly". Once the folder is back, the logs from DLG-02 and steps 1 and 3 are still in it. In every step, on a screen too short for the whole notice, the clues scroll and the log line and buttons stay visible; when it all fits there is no scroll bar.
- **Type:** Both. Automated: `PickerCrashCluesTests.ExplorerIsGivenTheFolderQuoted`, `PickerCrashCluesTests.TheGuideShipsSelfContainedAndFollowsDarkMode`, `PickerCrashCluesTests.TheGuideIsWrittenOnceAndRewrittenOnlyWhenItChanges`, `PickerCrashCluesTests.AnUnwritableLogsFolderFallsBackToCopyDetailsWithAMessage`, `PickerCrashCluesTests.CopyDetailsCopiesExactlyWhatTheLogHolds`, `PickerCrashCluesTests.WithoutALogTheCountLineSendsYouToCopyDetails`, `PickerCrashCluesTests.ALockedClipboardIsANoteNotACrash`. Human: Explorer, the browser, the clipboard and how the notice looks, on a short screen too, which need the app.

#### DLG-04 Settings, the main window and Help open fully on screen at every scale
- **Change:** Fixed: "Settings and every other dialog now open fully on screen" and "The main window and Help now open fully on screen when no size has been saved" · **Documents:** `br-forms.md` · **Settings:** a 1920×1080 screen; Windows Settings ▸ System ▸ Display ▸ Scale at 100%, 125%, 150% and 200%, changed only with every Markdown Midget window closed and put back in step 7; this build's exe in Downloads for step 4; settings.json moved aside and put back in step 5; a second monitor if you have one, ideally above or to the left of the main one, set in step 6 to a different scale from it
1. Set Scale to 100%. Open `br-forms.md`, maximise the window and open **Edit ▸ Settings…**. Drag the dialog by its title bar and drop it. If its sections scroll, scroll to the bottom; then click **OK**.
2. Close the window, set Scale to 125%, and repeat step 1. Then do the same at 150%.
3. Still at 150%, with the window maximised, open **Edit ▸ Find…**, **Insert ▸ Table…**, **Help ▸ About Markdown Midget** and **File ▸ Windows Integration ▸ Register as .md editor…** one at a time, drag each by its title bar and close it (Register with **Cancel**).
4. Close the window and set Scale to 200%, or to the largest scale Windows offers for this screen if 200% isn't there (at 175% Register still overflows, by a little). Start this build's exe from Downloads, not the installed copy: started from the app folder, Register leaves out its Move option and is short enough to fit. Open `br-forms.md` in it, maximise the window and open **File ▸ Windows Integration ▸ Register as .md editor…**. Scroll its contents to the bottom with the mouse wheel, drag the scroll bar back to the top, and close it with **Cancel**. Do the same with **Edit ▸ Settings…**.
5. Close every Markdown Midget window, set Scale to 150%, and stand in for a first start: in PowerShell, move your settings aside:

   ```powershell
   Rename-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json" settings.json.dlg04
   ```

   Start Markdown Midget from the Start menu, close any notice it shows, and look at the window. Press F1 and look at the Help window. Close every Markdown Midget window, put your settings back with the line below (`-Force` replaces the settings.json this start wrote; run it too if you stop DLG-04 during this step), and start Markdown Midget again:

   ```powershell
   Move-Item "$env:LOCALAPPDATA\MarkdownMidget\settings.json.dlg04" "$env:LOCALAPPDATA\MarkdownMidget\settings.json" -Force
   ```

6. If you have a second monitor: close every Markdown Midget window and set that monitor's Scale to something other than the main one's, for example 100% there and 150% on the main one. Open `br-forms.md` on the main monitor, maximise the window, open **Edit ▸ Settings…** and close it. Restore the window down, drag it onto the second monitor, maximise it there, and open and close **Edit ▸ Settings…** again. Then open **Edit ▸ Find…** and drag it slowly by its title bar from the second monitor to the main one and back, watching it as it crosses. If you have no second monitor, write N/A for this step in the note.
7. Close every window and set Scale back to what it was on each monitor.
- **Expected:** Every dialog opens with its whole title bar on the screen the window is on, below the top edge, and drags normally, and at every scale here no dialog's buttons are cut off at the bottom. At 100% Settings shows every section with no scroll bar, as in rc3. At 150%, and at any scale where it doesn't fit, it is as tall as the space above the taskbar: its sections scroll with the mouse wheel and the scroll bar, OK and Cancel stay in view below them, and OK closes it. In step 3 Register shows no scroll bar and looks as it did in rc3. In step 4 Register and Settings are each as tall as the space above the taskbar, with a scroll bar; their contents scroll, and their buttons stay in view below them the whole time. In step 5 the window and Help each open centred left to right, as tall as the space above the taskbar, with the whole title bar at the top of the screen; after the settings go back, the window opens where and at the size it was before step 5. In step 6 Settings opens fully on whichever monitor the window is on, and Find stays under the pointer as it crosses: it changes size once, as it reaches the monitor with the other scale, and never jumps away from the pointer; it stays where you drop it.
- **Control:** on rc3 (build 1126), step 2 at 150% opens Settings with its title bar above the top of the screen, step 4 opens Register with its buttons below the bottom of the screen, and step 5 opens the window with most of its title bar above it. If they don't, this test can't fail; say so in the note.
- **Type:** Both. Automated: `DialogPlacementTests.FitCentresOnTheOwnerShiftsInsideAndTheTopLeftWins`, `DialogPlacementTests.AMinimisedOwnerCentresTheDialogInTheWorkArea`, `DialogPlacementTests.FirstLaunchOn1080pAt150PercentShrinksToFitWithTheTitleBarOnScreen`, `DialogPlacementTests.FirstLaunchOnALargeWorkAreaKeepsThe1120By720DefaultCentred`, `DialogPlacementTests.FirstLaunchBelowTheMinimumSizeKeepsTheMinimumAndTheTopLeftWins`, `DialogPlacementTests.EveryDialogOpensInsideItsOwnersWorkAreaAndNoBiggerThanIt`, `DialogPlacementTests.AResizableDialogOpensShrunkIntoTheWorkAreaWithNoMaximum`, `DialogPlacementTests.ADialogThatFitsIsCentredOnItsOwner`, `DialogPlacementTests.SettingsScrollsItsSectionsAndKeepsOkAndCancelInView`, `DialogPlacementTests.ADialogThatGrowsKeepsItsTopLeftWhileItFitsAndIsPulledBackInsideWhenNot`, `DialogPlacementTests.ASizeChangeWhileTheUserDragsTheDialogMovesNothingButUpdatesTheCap`, `DialogPlacementTests.SettingsBringsItsFeedbackIntoViewWhenItAppearsOrChanges`, `DialogPlacementTests.AUserResizeAndAWindowWithoutAWpfOwnerAreLeftAlone`, `DialogPlacementTests.TheRealWorkAreaAndMoveSizeLookupsAnswerForAWindow`, `WindowPlacementTests.FullyOnScreen_IsKeptExactly`, `WindowPlacementTests.ASavedPlacementTakesTheUntouchedSanitizePath`, `WindowPlacementTests.AHelpWindowTakesNeitherTheSavedRectangleNorMaximised`. Human: real screens, display scaling, dragging a title bar and the main window's own start, which need the app; the tests place windows in a stand-in work area off screen.

#### DLG-05 The built-in picker sorts by every column, shows each file's type, and says how to switch back
- **Change:** Changed: "The built-in file picker now sorts by any column and shows each file's type"; Changed: "The built-in file picker now says it is Markdown Midget's own, and how to get Windows' dialog back"; Fixed: "A double-click in the built-in file picker now opens only the row it lands on" · **Documents:** `br-forms.md`; the folder `%TEMP%\mdm-picker-sort`, made in step 1 and deleted in step 7 · **Settings:** Always use the built-in file picker ticked in step 1; View ▸ Mode set to Dark in step 6 and back to what it was in step 7; settings.json backed up in step 1 and restored in step 7; picker-views.json moved aside in step 1 and put back in step 7
1. Close every Markdown Midget window, back up your settings as in DLG-01 step 1, and move the picker's remembered views aside, so it starts with none: `$v = "$env:LOCALAPPDATA\MarkdownMidget\picker-views.json"; if ((Test-Path $v) -and -not (Test-Path "$v.dlg-backup")) { Move-Item $v "$v.dlg-backup" }; Remove-Item $v -ErrorAction SilentlyContinue`. In PowerShell, make the test folder: `$d = "$env:TEMP\mdm-picker-sort"; New-Item "$d\Beta folder", "$d\alpha folder" -ItemType Directory -Force | Out-Null; @{ 'a-photo.jpeg' = 300; 'b-notes.md' = 2048; 'C-list.txt' = 90000; 'notes.mdtest' = 5; 'README' = 3 }.GetEnumerator() | ForEach-Object { [IO.File]::WriteAllText("$d\$($_.Key)", 'x' * $_.Value) }; @{ 'a-photo.jpeg' = '2025-12-31 23:00'; 'C-list.txt' = '2026-01-02 08:00'; 'notes.mdtest' = '2026-10-08 09:00'; 'README' = '2026-10-08 10:00'; 'b-notes.md' = '2026-10-08 11:00'; 'alpha folder' = '2026-01-01 12:00'; 'Beta folder' = '2026-02-01 12:00' }.GetEnumerator() | ForEach-Object { (Get-Item "$d\$($_.Key)").LastWriteTime = $_.Value }`. Open `br-forms.md` from `%TEMP%\mdm-test-copies`, tick **Always use the built-in file picker** in **Edit ▸ Settings…** and click OK. If asked whether to try Windows' dialog again, click **Keep the built-in picker**.
2. Click **File ▸ Open…**, type `%TEMP%\mdm-picker-sort` in the address bar and press Enter, and pick **All files (\*.\*)**. Look at the headers, the order and the Type column.
3. Click **Name**, then **Name** again. Do the same with **Date modified**, **Type** and **Size**, looking at the list and the headers after each click.
4. With the list sorted by **Size**, largest first, click any row, press Home, type `b` and press Enter. Press Backspace. Type `b`, wait two seconds and type `b` again. Click `C-list.txt`, double-click the **Date modified** header, and double-click the edge between the **Type** and **Size** headers. Then double-click `C-list.txt`, and close the window it opens in.
5. Click **File ▸ Open…** again, go to `%TEMP%\mdm-picker-sort` if it isn't there, pick **All files (\*.\*)**, and look at the headers and the order; Cancel. Click **File ▸ Save As…**, go to `%TEMP%\mdm-picker-sort`, pick **All files (\*.\*)**, click `b-notes.md`, click **Type**, and press Down. Click **New Folder**, name it `Gamma folder`, click OK, and press Alt+Left. Cancel.
6. Click **File ▸ Open…** and read the line under the buttons. Drag the picker's bottom edge up as far as it goes, then its right edge left as far as it goes. Cancel, open **Edit ▸ Settings…** and find the section the line names; Cancel. Pick **View ▸ Mode ▸ Dark**, click **File ▸ Open…**, click **Size**, and look at the headers and the line; Cancel.
7. Put View ▸ Mode back, close every window, delete the folder (`Remove-Item "$env:TEMP\mdm-picker-sort" -Recurse`), put the remembered views back (`$v = "$env:LOCALAPPDATA\MarkdownMidget\picker-views.json"; Remove-Item $v -ErrorAction SilentlyContinue; if (Test-Path "$v.dlg-backup") { Move-Item "$v.dlg-backup" $v }`) and put your settings back as in DLG-01 step 4.
- **Expected:** In step 2 the picker's columns are Name, Date modified, Type and Size, all readable without scrolling sideways, and only **Name** has an arrow, ▲. The list reads alpha folder, Beta folder, a-photo.jpeg, b-notes.md, C-list.txt, notes.mdtest, README. Type reads File folder for both folders, JPEG Image for `a-photo.jpeg` on English Windows, TXT File for `C-list.txt` on Windows 11 (Windows 10 may give Text Document), MDTEST File for `notes.mdtest` and File for `README`; no type starts with @. In step 3, after each click only the clicked header has an arrow: Name ▼ gives Beta folder, alpha folder, README, notes.mdtest, C-list.txt, b-notes.md, a-photo.jpeg, and Name ▲ the order of step 2. Date modified starts ▼, newest first: Beta folder, alpha folder, b-notes.md, README, notes.mdtest, C-list.txt, a-photo.jpeg; then ▲ reverses each group. Type ▲ and ▼ order the files A to Z and Z to A by their type, with alpha folder above Beta folder both times. Size ▲ gives alpha folder, Beta folder, README (3 B), notes.mdtest (5 B), a-photo.jpeg (300 B), b-notes.md (2.0 KB), C-list.txt (87.9 KB), and Size ▼ the files the other way round, folders still first and in the same order. In step 4, Home selects alpha folder, `b` selects Beta folder and Enter opens it, on Name ▼: no view is remembered for it, so it opens the way step 3's first click set for every folder (DLG-06). Backspace comes back to Size ▼ in the same order as before. The first `b` then selects Beta folder and the second b-notes.md, the row below C-list.txt. The double-clicks on the header and on the edge open nothing: `C-list.txt` stays selected, the list is on Date modified ▲ (the two clicks of a double-click), and Type fits its widest entry. The double-click on `C-list.txt` opens it. In step 5 the picker opens the folder on Date modified ▲, as step 4's double-click on that header left it. In Save As, after the Type click `b-notes.md` is still selected, and Down selects the row below it in the new order, its name filling File name. New Folder opens `Gamma folder`, on the view step 3's first click set for every folder, and Alt+Left comes back to the list on Type ▲, with Gamma folder in it. In step 6 the line reads "Markdown Midget's own file picker. To use Windows' dialog again: Edit ▸ Settings ▸ File dialogs, then restart Markdown Midget.", dimmer than the labels but easy to read. At the smallest size the File name box, the type list and the Open and Cancel buttons are all in full view and the line wraps or is cut below them, never over them. Settings has a **File dialogs** section holding **Always use the built-in file picker**. In dark mode the line is light grey on the dark background, and the arrow on Size is as light as the header text.
- **Type:** Both. Automated: `PickerSortTests.WithNothingRememberedAPickerOpensFoldersFirstThenNamesAToZ`, `PickerSortTests.EachColumnSortsBothWays`, `PickerSortTests.FoldersStayBeforeFilesInEverySort`, `PickerSortTests.TiesBreakByNameAToZWhicheverWayTheColumnRuns`, `PickerSortTests.SizesSortAsNumbersNotAsTheirText`, `PickerSortTests.DatesSortByTheirTimestampNotTheirText`, `PickerSortTests.ClickingAHeaderSortsByItAndClickingItAgainTurnsItRound`, `PickerSortTests.OnlyTheSortedColumnsHeaderShowsAnArrowPointingItsWay`, `PickerSortTests.NamesAndTypesCompareByCharacterCodeIgnoringCase`, `PickerRowsTests.OnlyALeftDoubleClickOnARowOpensIt`, `PickerRowsTests.AReSortKeepsTheSelectedRow`, `PickerSettingTests.TheNoteSaysHowToSwitchBackOnlyWhileTheSettingIsOn`, `FilePickerModelTests.SortsFoldersFirstThenByName`, `FileTypeNamesTests.AFolderIsFileFolderEvenWithADotInItsName`, `FileTypeNamesTests.AFileTakesItsProgIdsFriendlyTypeName`, `FileTypeNamesTests.AnIndirectOrBlankFriendlyTypeNameFallsBackToTheProgIdsDefaultValue`, `FileTypeNamesTests.OnWindows11ATextFileIsTxtFile`, `FileTypeNamesTests.WithNoPlainNameTheUpperCasedExtensionNamesIt`, `FileTypeNamesTests.AKeyThatCannotBeReadFallsBackToTheExtensionAndDoesNotThrow`, `FileTypeNamesTests.AFileWithNoExtensionIsJustFile`, `FileTypeNamesTests.EachExtensionIsLookedUpOnceForAsLongAsThePickerIsOpen`. The registry tests read a fake, never the real registry. Human: the picker window, its header clicks, keyboard and mouse, this machine's registered type names, and how the line looks in light and dark mode, which need the app; tests can't build the picker window.

#### DLG-06 The built-in picker remembers its sort and column widths, by folder
- **Change:** Changed: "The built-in file picker now remembers how you sort its list and how wide you make its columns" · **Documents:** `br-forms.md`; the folders `%TEMP%\mdm-views\One`, `Two` and `Three`, made in step 1 and deleted in step 8 · **Settings:** Always use the built-in file picker ticked in step 1; settings.json backed up in step 1 and restored in step 8; picker-views.json moved aside in step 1, made unreadable in step 6 and put back in step 8
1. Close every Markdown Midget window, back up your settings as in DLG-01 step 1, and move the remembered views aside as in DLG-05 step 1. Make the folders: `New-Item "$env:TEMP\mdm-views\One", "$env:TEMP\mdm-views\Two", "$env:TEMP\mdm-views\Three" -ItemType Directory -Force | Out-Null`. Open `br-forms.md` from `%TEMP%\mdm-test-copies`, tick **Always use the built-in file picker** in **Edit ▸ Settings…** and click OK. If asked whether to try Windows' dialog again, click **Keep the built-in picker**.
2. Click **File ▸ Open…** and go to `%TEMP%\mdm-views\One` with the address bar. Click **Date modified**, then drag the right edge of the **Name** header to make the column about twice as wide. Go to `%TEMP%\mdm-views\Two` and look at the headers, then click **Size**. Go to `%TEMP%\mdm-views\Three`, then back to `Two`, looking at the headers each time. Cancel.
3. Close every window. Start Markdown Midget from the Start menu, open `br-forms.md` from **File ▸ Open Recent**, click **File ▸ Open…**, go to `Two`, then `One`, and look at the headers each time. Then go to `%TEMP%\mdm-test-copies`, which has files in it, pick **All files (\*.\*)**, double-click the edge between the **Name** and **Date modified** headers, go to `Two` and back, and look at the Name column. Cancel.
4. Click **File ▸ New**, then click **File ▸ Open…** in both windows, so two pickers are open. In one, go to `Three` and click **Type**; in the other, go to `One` and click **Name**. Cancel both. Click **File ▸ Open…** in either window, go to `Three`, then `One`, and look at the headers; Cancel. Close the new window.
5. Close every window and delete `Three`: `Remove-Item "$env:TEMP\mdm-views\Three"`. Start Markdown Midget, open `br-forms.md` from Open Recent, click **File ▸ Open…** and Cancel. Wait five seconds, close every window, and read the file: `Get-Content "$env:LOCALAPPDATA\MarkdownMidget\picker-views.json"`.
6. Make the file unreadable as JSON: `Set-Content "$env:LOCALAPPDATA\MarkdownMidget\picker-views.json" 'not json'`. Start Markdown Midget, open `br-forms.md` from Open Recent, click **File ▸ Open…** and go to `One`. Click **Size**, Cancel, close every window, and read the file as in step 5.
7. If you have a USB stick: plug it in and make a folder on it. Open `br-forms.md`, click **File ▸ Open…**, go to that folder, click **Type** and Cancel. Close every window and unplug the stick. Start Markdown Midget, open `br-forms.md`, click **File ▸ Open…** and Cancel; wait five seconds, close every window, and read the file as in step 5. If you have no stick, write N/A for this step in the note.
8. Close every window, delete the folders (`Remove-Item "$env:TEMP\mdm-views" -Recurse`), put the remembered views back as in DLG-05 step 7, and put your settings back as in DLG-01 step 4.
- **Expected:** In step 2, `Two` opens on **Date modified ▼** with Name at its first width: the first change, the click in `One`, became how every folder opens, and the widening, a later change, belongs to `One` alone. After the click `Two` shows **Size ▲**; `Three` opens on Date modified ▼ at the first widths, and back in `Two` it is Size ▲ again. In step 3, after the restart, `Two` opens on Size ▲ and `One` on Date modified ▼ with the wide Name column; in `mdm-test-copies` the double-click fits the Name column to the longest name there, and it is still that width after going to `Two` and back. In step 4 `Three` opens on **Type ▲** and `One` on **Name ▲** with its wide Name column: neither window's change was lost. In step 5 the file has a `Default` entry and entries for `One`, `Two` and `mdm-test-copies`, each with its full path in `Folder`, and none for `Three`. In step 6 no message appears and `One` opens on Name ▲ at the first widths; afterwards the file is JSON again, with `Default` on `Size` and no folder entries. In step 7 the folder on the stick still has its entry after the stick was unplugged.
- **Type:** Both. Automated: `PickerViewsTests.WithNothingSavedEveryFolderGetsTheBuiltInDefault`, `PickerViewsTests.TheFirstChangeAnywhereBecomesHowEveryFolderOpens`, `PickerViewsTests.ALaterChangeBelongsToItsFolderOnly`, `PickerViewsTests.AFolderIsOneEntryHoweverItsPathIsSpelt`, `PickerViewsTests.ThreeHundredFoldersAreKeptAndTheLeastRecentlyUsedGoesFirst`, `PickerViewsTests.OpeningARememberedFolderMarksItUsedAtMostOnceADay`, `PickerViewsTests.EveryViewSurvivesAWriteAndARead`, `PickerViewsTests.TextThatIsNotAViewsFileReadsAsEmpty`, `PickerViewsTests.AnEntryThatMakesNoSenseIsDroppedAndTheRestAreKept`, `PickerViewsTests.ChangesFromTwoWindowsAreBothKeptAndTheLastWriterWinsAnEntry`, `PickerViewsTests.WritersAtTheSameTimeLoseNoEntry`, `PickerViewsTests.ACorruptFileIsRebuiltNotThrown`, `PickerViewsTests.AFileThatCannotBeReadIsLeftAloneAndNothingThrows`, `PickerViewsTests.AReplaceBlockedForAMomentIsTriedAgain`, `PickerViewsTests.ChangesQueuedFromTheWindowLandInOrder`, `PickerViewsTests.CleanupForgetsOnlyAMissingFolderOnAReadyLocalDrive`, `PickerViewsTests.AProbeThatFailsKeepsTheEntry`, `PickerViewsTests.CleanupRunsOnceAndKeepsAnEntryAnotherWindowChangedMeanwhile`, `PickerViewsTests.CleanupWalksDownToTheFolderAndKeepsItBehindALinkOrAFolderItCannotRead`, `PickerViewsTests.ANewerVersionsFileIsNeitherReadNorOverwritten`, `PickerViewsTests.AFileThatIsNotVersion1IsRefusedBeforeItIsReadWhateverItsShape`, `PickerViewsTests.AnEmptyFileIsStartedAgain`, `PickerRowsTests.ADoubleClickOnAHeaderEdgeIsAChangeOnceLayoutHasFittedTheColumn`, `PickerViewsTests.FolderViewsWithoutADefaultMeanTheFirstChangeWasMadeAndAChangeStillBelongsToItsFolder`, `PickerViewsTests.TheWindowsCopyBecomesTheFileAsWrittenWhereTheDefaultWasDecided`, `PickerRowsTests.AColumnEdgeDroppedAfterADragIsAChangeAndAClickOrAnEscapeIsNot`. They use temp folders and stand-in drive probes, never the real `%LocalAppData%\MarkdownMidget` or a real drive. Human: the picker window's header clicks and column drags, separate processes, the real file, and a real unplugged drive, which need the app.

#### DLG-07 Quick access in the built-in picker shows Explorer's pinned folders
- **Change:** Changed: "The built-in file picker now lists your Quick access folders"; Fixed: "The built-in file picker now shows Quick access on current Windows 11" · **Documents:** `br-forms.md`; the folders `%TEMP%\mdm-quick\Local`, `Doomed` and `Даля`, made in step 1 and deleted in step 6 · **Settings:** Always use the built-in file picker ticked in step 1; settings.json backed up in step 1 and restored in step 6; three folders pinned to Quick access in File Explorer in step 1 and unpinned in step 6, and a folder on a network share pinned too if you have one
1. Close every Markdown Midget window and back up your settings as in DLG-01 step 1. Make the folders and open them in Explorer: `New-Item "$env:TEMP\mdm-quick\Local", "$env:TEMP\mdm-quick\Doomed", "$env:TEMP\mdm-quick\Даля" -ItemType Directory -Force | Out-Null; explorer "$env:TEMP\mdm-quick"`. Right-click **Local**, then **Doomed**, then **Даля**, and pick **Pin to Quick access**. If you can reach a network share, open it in Explorer by its path, typing `\\server\share` (your server's and share's names) in the address bar rather than going through a mapped drive letter, and pin a folder on it the same way; otherwise write N/A for its parts in the note. Note the order of the pinned folders under Quick access (Home on Windows 11) in Explorer's navigation pane. Open `br-forms.md`, tick **Always use the built-in file picker** in **Edit ▸ Settings…** and click OK. If asked whether to try Windows' dialog again, click **Keep the built-in picker**.
2. Click **File ▸ Open…** and look at the left pane. Point at each entry under **Quick access**, then click **Local**. Cancel.
3. In Explorer, drag **Doomed** above **Local** under Quick access. Click **File ▸ Open…** and look at the order; Cancel.
4. Delete `Doomed`: `Remove-Item "$env:TEMP\mdm-quick\Doomed"`. Click **File ▸ Open…**, click **Doomed** under Quick access, and then the share's folder if you pinned one, with the share switched off or the network unplugged if you can. Cancel.
5. Click **File ▸ Save As…** and look at Quick access; Cancel.
6. In Explorer, right-click each folder you pinned in step 1 under Quick access and pick **Unpin from Quick access**. Close every window, delete the folders (`Remove-Item "$env:TEMP\mdm-quick" -Recurse`) and put your settings back as in DLG-01 step 4.
- **Expected:** In step 2 the left pane reads Places, **Quick access**, Recent folders (if any), Drives, on current Windows 11 as on Windows 10. Quick access lists your pinned folders in Explorer's order: Local, Doomed and Даля by their names, Даля with its own letters and no "?", the share's folder by its own name, and any folders that were pinned before, such as Desktop, Downloads and Documents, and any drive you pinned; no Home, Gallery, This PC, Recycle Bin, libraries, pinned or recent files. Each tooltip is the folder's full path: `C:\Users\…\AppData\Local\Temp\mdm-quick\Local`, and `\\server\share\…` for the share's folder (or `Z:\…` if pinned through a mapped drive letter). Clicking Local lists it. In step 3 Doomed is now above Local. In step 4 Doomed is still listed; clicking it shows "That folder doesn't exist.", and after OK the list stays on the folder it was showing. Clicking Doomed again shows the message again. The picker opens as quickly as before with the share offline. Clicking the share's folder shows "That folder doesn't exist." too, once Windows gives up on the share, which can take some seconds, and only once per click. Step 5 lists the same Quick access as Open.
- **Type:** Both. Automated: `QuickAccessTests.PinnedFoldersComeInPinOrderLocalAndOnAShare`, `QuickAccessTests.TheSameFolderListWhereverTheStreamsSit`, `QuickAccessTests.AVersion3FileIgnoresTheHighHalfOfAStreamSize`, `QuickAccessTests.ADestListIsReadByItsLayoutFromVersion3On`, `QuickAccessTests.APinnedCountThatDisagreesWithTheEntriesShowsNoSection`, `QuickAccessTests.AWindows11QuickAccessListGivesItsTenFoldersInPinOrder`, `QuickAccessTests.AFolderNameOutsideTheAnsiCodePageComesFromTheDestList`, `QuickAccessTests.ADestListPathIsKeptCodeUnitForCodeUnit`, `QuickAccessTests.ADestListNameThatIsNotAFullPathGivesTheLinkInfosPath`, `QuickAccessTests.AFullPathInTheDestListDoesNotMakeAFolderOfALinkThatIsNotOne`, `QuickAccessTests.HomeThisPcALibraryAndAPinnedFileAreLeftOut`, `QuickAccessTests.ALinkWithUnicodeStringsGivesTheUnicodePath`, `QuickAccessTests.APinnedEntryWhoseLinkIsMissingIsSkipped`, `QuickAccessTests.AnythingBrokenShowsNoSectionAndThrowsNothing`, `QuickAccessTests.AMissingFileShowsNoSection`, `QuickAccessTests.TheFileIsReadWhileExplorerHasItOpenForWriting`, `QuickAccessTests.OnlyPinnedEntriesShowInPinOrderAndAPropertyStoreIsSteppedOver`, `QuickAccessTests.OneBrokenLinkLeavesOutOnlyItsEntry`, `QuickAccessTests.AHundredPinnedFoldersAreReadEachEntryOnceAndAnOversizedLinkIsSkipped`, `QuickAccessTests.AChainThatLoopsOrARepeatedFatSectorIsRefusedAtOnce`, `QuickAccessTests.AReadPastItsDeadlineStops`, `QuickAccessTests.TheDeadlineIsCheckedInBothLoopsNotOnlyInsideAChain`, `QuickAccessTests.ARepeatedEntryNumberKeepsItsFirstPin`, `QuickAccessTests.AShareWithAUnicodeNameKeepsIt`, `QuickAccessTests.AStreamOfExactlyTheCutoffIsReadFromTheBigSectors`, `QuickAccessTests.AFileOverEightMegabytesIsNotRead`. They read jump lists written by the test from made-up paths, never the real one. Human: Explorer's real Quick access file, which no test may read, and the picker window. The tests' jump lists are written field by field from libyal's and Eric Zimmerman's published layouts, not from the reader, but this is still the only check against a file Windows wrote: if a recent folder you never pinned appears under Quick access, the layout is wrong; say so in the note.

#### DLG-08 The one-time offer of Windows' dialog, the recorded reason, and a stale window
- **Change:** Changed: "A file dialog now offers, once, to bring back Windows' dialog when the built-in picker may be on by mistake" · **Documents:** `br-forms.md` · **Settings:** settings.json backed up in step 1, edited by hand in steps 1, 3, 4 and 8 with every Markdown Midget window closed, and restored in step 9; `MDM_SIMULATE_PICKER_CRASH` in step 6 (see the DLG intro); View ▸ Mode set to Dark in step 4 and back in step 9
1. Close every Markdown Midget window and back up your settings as in DLG-01 step 1. Put the settings in the state an older version's Cancel left them in, the setting on with no reason recorded, with every window still closed: `$p = "$env:LOCALAPPDATA\MarkdownMidget\settings.json"; $j = Get-Content $p -Raw | ConvertFrom-Json; $j.UseBuiltInPicker = $true; $j.PSObject.Properties.Remove('BuiltInPickerSwitch'); $j.PSObject.Properties.Remove('BuiltInPickerOfferAnswered'); $j | ConvertTo-Json -Depth 10 | Set-Content $p`.
2. Open `br-forms.md` and click **File ▸ Open…**. Read the question, then press Esc. Cancel the picker that opens, and click **File ▸ Open…** again; Cancel. Close every window and read the settings: `Get-Content "$env:LOCALAPPDATA\MarkdownMidget\settings.json"`.
3. Run step 1's line again. Open `br-forms.md`, click **File ▸ Save As…**, and click **Use Windows' dialog**. Cancel the dialog that opens, click **File ▸ Open…** and Cancel it, then open **Edit ▸ Settings…** and look at **Always use the built-in file picker**; Cancel. Close every window and read the settings as in step 2.
4. Run step 1's line again. Open `br-forms.md`, pick **View ▸ Mode ▸ Dark**, and click **Insert ▸ Picture…**. Look at the question, drag it by its title bar, and press Enter. Cancel the dialog that opens.
5. In **Edit ▸ Settings…** tick **Always use the built-in file picker** and click OK. Close every window and read the settings as in step 2.
6. Start Markdown Midget with the crash simulated, as in DLG-02 step 1, and clear the setting there. Click **File ▸ Open…**; in the notice click **Open the log** and read it. Click OK and Cancel the built-in picker. Click **File ▸ Open…** again; Cancel. Close every window and the PowerShell window, and read the settings as in step 2.
7. Open `br-forms.md` and click **File ▸ New**, so two windows are open, both with the setting on. In the first, clear **Always use the built-in file picker** in **Edit ▸ Settings…** and click OK. In the second, click **View ▸ Skip Spell Check in Code** twice. Close every window and read the settings as in step 2.
8. Run step 1's line again. Open `br-forms.md` and open **Edit ▸ Settings…**, where **Always use the built-in file picker** is ticked. Click **Import words from Word's custom dictionary…**, click **Use Windows' dialog** in the question, and Cancel Windows' dialog. Leave the box as it is and click **OK**. Click **File ▸ Open…** and Cancel it. Close every window and read the settings as in step 2.
9. Put View ▸ Mode back and your settings as in DLG-01 step 4.
- **Expected:** In step 2 the question reads "Markdown Midget is using its own file picker. An older version could switch to it by mistake when you pressed Cancel. Try Windows' dialog again?", with **Use Windows' dialog** and **Keep the built-in picker**; after Esc the built-in picker opens, and the second Open goes straight to it with no question. The settings have `"UseBuiltInPicker":true`, `"BuiltInPickerOfferAnswered":true`, and a `BuiltInPickerSwitch` with `"Reason":"user"`: keeping it is recorded as your choice. In step 3, after **Use Windows' dialog**, Windows' own Save As opens; Open is Windows' too, with no question, and the Settings box is clear. The settings have `"UseBuiltInPicker":false`, `"BuiltInPickerOfferAnswered":true`, and a `BuiltInPickerSwitch` with `"Reason":"user"`, this build's version and the time in UTC. In step 4 the question is dark, with light text and a dark title bar, opens over the window and fully on screen, and Enter chooses **Use Windows' dialog**: Windows' Insert Picture dialog opens. In step 5 the settings have `"UseBuiltInPicker":true` and `"Reason":"user"` with a new time. In step 6 the log has a line "The built-in file picker was switched on: reason crash, by Markdown Midget 1.0.…, at … UTC"; no question appears before either Open, and the settings have `"Reason":"crash"` with the same time as the log. In step 7 the settings have `"UseBuiltInPicker":false` and `"Reason":"user"`: the second window's save didn't put the setting back on. In step 8 OK leaves the answer standing: File ▸ Open is Windows' own, and the settings have `"UseBuiltInPicker":false`, `"Reason":"user"` and `"BuiltInPickerOfferAnswered":true`.
- **Type:** Both. Automated: `PickerOfferTests.AsksOnlyWhenTheBuiltInPickerIsOnWithNoReasonAndTheQuestionWasNeverAnswered`, `PickerOfferTests.ARecordWithoutAReasonCountsAsNone`, `PickerOfferTests.EverySwitchRecordsItsReasonVersionAndTime`, `PickerOfferTests.KeepingTheBuiltInPickerRecordsItAsTheUsersChoice`, `PickerOfferTests.UsingWindowsDialogTurnsTheSettingOffAsTheUsersChoice`, `PickerOfferTests.OkInSettingsChangesTheSettingOnlyWhenTheBoxWasChanged`, `PickerOfferTests.ACrashSwitchesWithTheReasonCrash`, `PickerOfferTests.AnOfferThatFailsIsLoggedAndCountsAsNoAnswer`, `PickerOfferTests.AnotherWindowsUnrelatedSaveKeepsTheReasonAndTheAnswer`, `PickerOfferTests.TheReasonAndTheAnswerSurviveSettingsJsonAndAnOlderFileHasNeither`, `PickerOfferTests.OnlyAnOpenBuiltInPickerAsksAndUsingWindowsTurnsItOffForThisPick`, `PickerOfferTests.TheCrashLogSaysWhyAndWhenThePickerWasSwitchedOn`, `PickerSettingTests.AnotherWindowsUnrelatedSaveKeepsThePickerSettingAsItIsOnDisk`. Human: the dialog, real windows in separate processes, the real settings.json and the crash, which need the app.

#### DLG-09 The built-in picker's left pane groups its sections under headers you can collapse, and starts with Home
- **Change:** Changed: "The built-in file picker's left pane now groups its sections under larger headers you can collapse, and starts with Home" · **Documents:** `br-forms.md` · **Settings:** Always use the built-in file picker ticked in step 1; settings.json backed up in step 1 and restored in step 8; picker-views.json moved aside in step 1 and put back in step 8; View ▸ Mode set to Dark in step 5 and back in step 8; a contrast theme in step 5 if you can, and off again in that step; Narrator on in step 6 and off at its end; Scale changed in step 7 with every Markdown Midget window closed, and put back in step 8
1. Close every Markdown Midget window, back up your settings as in DLG-01 step 1, and move the remembered views aside as in DLG-05 step 1. Open `br-forms.md` from `%TEMP%\mdm-test-copies`, tick **Always use the built-in file picker** in **Edit ▸ Settings…** and click OK. If asked whether to try Windows' dialog again, click **Keep the built-in picker**.
2. Click **File ▸ Open…** and look at the left pane. Point at **Home**, then click it. Click the arrow beside **Documents**.
3. Click the **Quick access** header (if there is no Quick access section, use **Recent folders**), then the **Drives** header. Cancel, click **File ▸ Open…** again and look at the left pane; Cancel. Close every window, start Markdown Midget from the Start menu, open `br-forms.md` from **File ▸ Open Recent**, click **File ▸ Open…** and look again.
4. Click **Home**, then press Up once, then Left, Right, Enter and Space, one at a time, looking at the pane after each. Press Down, then * on the number pad. Double-click the **Places** header once, and look at it; then wait a moment and click it once more. Click once, then double-click, in the empty space to the right of **Home**, and then in the empty space at the bottom of the Places card. Click the **Places** header, wait a moment and click it again, so it closes and opens again, then click any file in the list and look at the Places header. Click **Home**, then a file in the list, and look at Home. Click the **Quick access** and **Drives** headers to open them again, and Cancel.
5. Pick **View ▸ Mode ▸ Dark**, click **File ▸ Open…** and look at the left pane; Cancel. If you can, turn on a contrast theme (Windows Settings ▸ Accessibility ▸ Contrast themes, such as Night sky), click **File ▸ Open…**, look at the left pane, Cancel, and turn contrast themes off again; otherwise write N/A for this part in the note.
6. Turn on Narrator (Ctrl+Windows+Enter). Click **File ▸ Open…**, click **Home**, press Up, and listen. Press Enter, listen, press Enter again, and listen. Turn Narrator off (Ctrl+Windows+Enter) and Cancel.
7. Close every Markdown Midget window and set Scale to the largest Windows offers for this screen, as in DLG-04 step 4. Open `br-forms.md` and click **File ▸ Open…**. Look at the left pane, scroll it with the mouse wheel, then drag the picker's bottom edge up as far as it goes and look again. Cancel.
8. Close every window, put Scale back, put View ▸ Mode back, put the remembered views back as in DLG-05 step 7, and put your settings back as in DLG-01 step 4.
- **Expected:** In step 2 the left pane reads Places, Quick access (if you have pinned folders), Recent folders (if any) and Drives. Each section is on its own white card with a thin grey border and rounded corners, with a gap between the cards. Each header sits on a light grey-blue band that runs the full width of its card, inside the card's rounded top corners; the folders below it are on white. Each header is larger and bolder than the folder names, in the same black, with a chevron pointing down at its left, and the folders sit indented under the header's text. Places lists **Home**, Desktop, Documents and Downloads, in that order. Home's tooltip is your user folder's full path, such as `C:\Users\you`, and clicking it lists that folder. The arrow beside Documents shows its subfolders. In step 3 each click hides that section's folders, leaves its header and card, and turns its chevron to point right; the reopened picker and the one after the restart show both sections still collapsed. In step 4 Up highlights the Places header; Left collapses Places, Right expands it, Enter collapses it and Space expands it, and neither Enter nor Space opens anything or closes the picker. Down highlights Home again and the list shows your user folder, and * on the number pad opens nothing out and the picker doesn't pause. The double-click collapses Places exactly once: it stays collapsed, rather than closing and opening again, and the single click after the pause opens it. The clicks in empty card space change nothing: Home stays highlighted and Places stays open. While a header is highlighted it is blue on its band, and with a file clicked it keeps a pale highlight with a grey outline that still stands out on the band; Home, with a file clicked, keeps a pale grey highlight on the white card. In step 5, in dark mode the cards are a little lighter than the pane, each header's band lighter again, with a lighter grey edge, and the headers and folder names are light and easy to read; with a contrast theme the cards take the pane's colour with an edge in the theme's text colour, each header's band takes the theme's button colour, and every header and folder is in the theme's colours. In step 6 Narrator reads the header's name and that it is expanded, then collapsed after the first Enter and expanded after the second. In step 7 the left pane scrolls when it doesn't fit, and the File name box, the type list and the Open and Cancel buttons stay in full view at every size.
- **Type:** Both. Automated: `PlacesPaneTests.PlacesStartsWithHomeAndTheSectionsComeInOrder`, `PlacesPaneTests.ASectionWithNothingInItIsLeftOutAndSoIsAPlaceThatIsNotThere`, `PlacesPaneTests.HeadersAreLargerAndSemiboldAndTheirEntriesSitIndentedWithSpaceBetweenSections`, `PlacesPaneTests.AHeaderTogglesOnAClickOrOnEnterOrSpaceAndItsChevronTurns`, `PlacesPaneTests.LeftCollapsesAndRightExpandsAHeaderAndUpAndDownAreLeftToTheTree`, `PlacesPaneTests.WithCtrlHeldAHeadersKeysAreLeftToTheTree`, `PlacesPaneTests.ADoubleClickOnAHeaderTogglesItOnceAndTheTreeNeverSeesIt`, `PlacesPaneTests.FastClicksOnAHeaderToggleItOnEveryOddCountAndWriteOnlyThen`, `PlacesPaneTests.AClickOrDoubleClickOnACardsBlankSpaceDoesNothing`, `PlacesPaneTests.NumpadStarOpensNothingOutUnderAHeaderOrAnEntry`, `PlacesPaneTests.ASelectedHeaderIsHighlightedAsTheKeyboardsPlace`, `PlacesPaneTests.AutomationReadsEachHeadersNameAndWhetherItIsExpanded`, `PlacesPaneTests.CollapsedSectionsAreKeptAfterARestartAndAStaleWindowsSavesDoNotEraseThem`, `PlacesPaneTests.TheCollapsedSectionsRideInVersion1AndTheVersionGuardIsUnchanged`, `PlacesPaneTests.ACollapsedListOfTheWrongShapeReadsAsNoneAndTheViewsSurviveTheNextWrite`, `PlacesPaneTests.TheCardBrushesAreInBothPalettesAndReadAgainstTheirSurfaces`, `PlacesPaneTests.TheCardsDrawWithThePaletteAndWithSystemColoursInHighContrast`, `PlacesPaneTests.ChoosingAnEntryOpensItAndOneThatCannotBeOpenedIsLetGo`, `PlacesPaneTests.AFolderEntryStillOpensOutToItsSubfoldersAndReadsThemOnce`, `PlacesPaneTests.AShortPaneScrollsItsSections`, `ChromePaletteTests.EveryKeyTheWindowsUseIsInBothPalettes`. They build the pane in a window off every screen, from made-up paths, never your real user folder, and keep picker-views.json in a temp folder. Human: the picker window itself, real folders, real keyboard focus, Narrator, a contrast theme and a short screen, which need the app.

## 4. Run log

For each build, copy the empty template below and paste it above the template. Fill in the heading, then record a result for every test. Automated and the automated half of Both are Claude's; developers record the rest. Tests marked `[TakesFocusFact]` skip on a developer machine, because they activate a window and can take the keyboard: they run on CI, and locally only with `MDM_TESTS_MAY_TAKE_FOCUS=1`. Unless a run sets that variable, record them as "skipped locally (CI)". For a Both test, write both parts in the note, for example `auto PASS; human PASS`.

### Build 284 (1.0.0-beta1+build.284) — 2026-09-15

Automated items only, run by Claude on 2026-09-15 in `C:\code\MarkdownMidget\.claude\worktrees\test-plan` (product code = master a4577ae = build 284). The branch moved from 3a02d04 to 0fb923a during the run. That commit changed one line of section 5 of the plan (the escaped-pipe limit) and nothing else, so the results are unaffected.

- `dotnet test tests/MarkdownMidget.Tests`: 1532 passed, 1 failed (`dotnet-284.trx`). The failure isn't a plan-named test: `SourceEncodingTests.NoTextFileStartsWithAByteOrderMark` reports "UTF-8 byte-order mark at the start of: docs/test-plan/documents/front-matter-bom-crlf.md", so the fixture itself trips the repo's no-BOM rule. All 36 plan-named C# tests passed.
- `npm test` (editor-src, spec reporter): 397 pass, 0 fail (`npm-284.txt`). Every plan-named jsdom title was found and passed.
- Fixture round-trip check: `roundtrip-284.mjs`, output in `roundtrip-284.txt`, saved bytes in `rt\`. It loads with a stripped BOM and folds endings to LF, then saves with the original endings and BOM, as `DocumentText.Detect`/`Encode` do. Pass 2 reopens pass 1's bytes.
- Not re-run: the WEB **link replay**. It needs a new .NET harness around `LinkOpening.TryValidate`, which this run doesn't build. The plan records it as confirmed on master a4577ae, the same commit as build 284.
- SRC: build 284 doesn't include source-keep, so every SRC test is N/A, as section 3 says.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-15) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` (6 cases), line-map "the caret's line in a nested list…" all pass. |
| LIN-02 | | Claude (2026-09-15) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-15) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-15) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` (9 cases) pass. |
| LIN-05 | | Claude (2026-09-15) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-15) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` (4 cases), `A_file_opening_into_the_source_view_is_never_offered_it` (2 cases) pass. |
| ANC-01 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-15) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-15) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists` (HELP, README, CHANGELOG, ROADMAP), `ARepeatedHeadingGetsGitHubsNumberedAnchors`, anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-15) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-15) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-15) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-15) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` (31 cases) pass. |
| WEB-04 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` (10 cases) and `HostsThatCannotShowInPunycodeAreRefused` (17 cases) pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` (2 cases), `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-15) | auto BLOCKED — human pending. This test's only automated part is the link replay (links.md addresses through `LinkOpening.TryValidate`). This run didn't re-run it because it needs a new .NET harness. The plan records it as confirmed on master a4577ae, the same commit as build 284. |
| MENU-01 | | Claude (2026-09-15) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `MenuAccessKeysTests+OnARealMenu.ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. |
| SPL-01 | | Claude (2026-09-15) | auto PASS — human pending. The three tests live in class `SpellChunkTests`, not `SpellingTests` as the plan says: `Chunks_BreakAtALineBreak_PreferringABlankLine` (LF, CRLF), `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk`, `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-15) | auto PASS — human pending. load-state.test.mjs, parser-types.test.mjs (whole files, 0 fail in the suite) and marks "a keystroke keeps every ¶ node already drawn…" pass. |
| PERF-02 | | Claude (2026-09-15) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B) and front-matter-bom-crlf.md (103 B, BOM + CRLF kept) are byte-identical. front-matter-at-eof.md gains only a final LF (72 → 73 B). All are stable on pass 2. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md 1158 → 1143 B. Differences are only in "Aligned, a centred column written left-justified", "Empty cells written by earlier versions", "No outer pipes" and "CJK", all expected. Stable on pass 2. |
| TBL-02 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. |
| TBL-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: `\| <br /> \| text \|` → `\| \| text \|` and `\| text \| <br /> \|` → `\| text \| \|`, and pass 2 is unchanged. |
| TBL-04 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-15) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save, and stable on pass 2 (3.3 s in jsdom). |
| TBL-06 | FAIL | Claude (2026-09-15) | Expected FAIL (section 5 candidate). The fixture check re-centres the centred column on the first save. L12 `\| Name  \| Note   \|` → `\| Name  \|  Note  \|`, and L14 `\| apple \| red    \|` → `\| apple \|   red  \|`. Pass 2 is stable (no further change). |
| TBL-07 | PASS | Claude (2026-09-15) | Fixture check. No outer pipes: `a \| b` / `--- \| ---` / `1 \| 2` → `\|a\|b\|` / `\|---\|---\|` / `\|1\|2\|`. CJK: `\| 林檎 \| 3  \|` → `\| 林檎 \| 3 \|`. Pass 2 changes nothing more. |
| BR-01 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, exactly one line differs. |
| BR-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-09-15) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical and stable on pass 2. |
| LST-02 | PASS | Claude (2026-09-15) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` (4 cases) passes. |
| OPN-02 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` (9 cases) passes. |
| OPN-03 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-15) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-15) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` (same-path case `c:\DOCS\A.md`) pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-15) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes (5000 ms → not off; 5001 ms → off). |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices` passes. |
| BIG-08 | | | |
| SRC-01 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-02 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-03 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-04 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-05 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-06 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-07 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |
| SRC-08 | N/A | Claude (2026-09-15) | Build 284 (a4577ae) predates source-keep. |

### Build 304 (1.0.0-beta1+build.304) — 2026-09-15

Automated items only, run by Claude on 2026-09-15 in `C:\code\MarkdownMidget\.claude\worktrees\source-keep` on branch `runlog-304`. The product code is master 437ccc9, which is build 304 and the first build with source-keep.

- `dotnet test tests/MarkdownMidget.Tests`: 1533 passed, 0 failed (`dotnet.trx`). All 38 plan-named C# tests were found and passed. Build 284's one failure (`SourceEncodingTests.NoTextFileStartsWithAByteOrderMark`) is gone, because the BOM fixture is now generated instead of committed.
- `npm test` (editor-src, spec reporter): 438 pass, 0 fail (`npm.txt`). All 47 plan-named jsdom titles were found and passed.
- Fixture round-trip check: `roundtrip-304.mjs`, output in `roundtrip-304.txt`. It loads the way `MDM.setMarkdown` does (beginLoad, replaceAll, `settleDocument`, endLoad) and saves the way the host does (`MDM.getMarkdown`, then `lineBaseSaved`). The BOM and line endings are handled as `DocumentText.Detect` and `Encode` do. Pass 2 reopens pass 1's bytes. It covers all 13 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md`. The CRLF copy is for information only, because SRC-08 is a human test. In jsdom its no-edit save is identical, and an edit to the last paragraph changes only that line and keeps CRLF throughout.
- Not re-run: the WEB **link replay**, for the same reason as build 284.
- Stale expectations: with source-keep, a no-edit save is byte-identical. FM-02 (`front-matter-at-eof.md`), TBL-01, TBL-03, TBL-06 and TBL-07 still expect changes on the first save that no longer happen. They are recorded as PASS, with notes. The test definitions are unchanged.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-15) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-09-15) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-15) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-15) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-09-15) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-15) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| ANC-01 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-15) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-15) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-15) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-15) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-15) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-15) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-15) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-09-15) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. |
| SPL-01 | | Claude (2026-09-15) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-15) | auto PASS — human pending. load-state.test.mjs and parser-types.test.mjs (whole files, 0 fail in the suite) and marks "a keystroke keeps every ¶ node already drawn…" pass. |
| PERF-02 | | Claude (2026-09-15) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are all byte-identical and stable on pass 2. Step 2's edit (`draft: true` → `draft: false`) changes only that line. The front-matter "opens as no edit and saves byte for byte…" test passes. **Stale expectation:** the plan says front-matter-at-eof.md gains a final newline, and section 5 lists that as a limit. With source-keep, it doesn't. |
| FM-03 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical and stable on pass 2. **Stale expectation:** the plan expects four sections to differ (TBL-03, TBL-06, TBL-07). With source-keep, none of them do on a no-edit save. |
| TBL-02 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. |
| TBL-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: a no-edit save keeps `\| <br /> \| text \|` as written. After a cell in that table is edited, the rows save as `\| \| text \|` and `\| textX \| \|`, and a reopen and save is stable. **Stale expectation:** the plan says the `<br />` cells save as `\| \|` on any save. With source-keep, that happens only once the table is edited. |
| TBL-04 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-15) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2 (2.6 s in jsdom). |
| TBL-06 | PASS | Claude (2026-09-15) | Fixture check: a no-edit save leaves the table unchanged, and pass 2 is stable. **Stale expectation:** the plan expects FAIL, with the cells re-centred. With source-keep, that happens only after the table is edited. Appending X to a cell still gives `\| Name  \|   Note  \|`, so the section 5 candidate still applies to edited tables. |
| TBL-07 | PASS | Claude (2026-09-15) | Fixture check: a second save changes nothing. **Stale expectation:** the plan says a first save adds outer pipes to **No outer pipes** and tidies **CJK**. With source-keep, a no-edit save leaves both as written. After an edit, **No outer pipes** gains them (`\|a\|b\|` / `\|---\|---\|` / `\|1\|2X\|`) and is stable when reopened and saved. An edit in **CJK** changed only its row, and was also stable. |
| BR-01 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | FAIL | Claude (2026-09-15) | roundtrip ListItemLeadingBlockSurvives (suite) passes, but the fixture check doesn't. A no-edit save of list-leading-blocks.md adds a `\n` at the end of the file (530 → 531 B): after the closing task list, `- [x] a done task item\n` becomes `…item\n\n`. Nothing else changes, and pass 2 is stable at 531 B. In jsdom the plain serialiser gives 530 B. After `settleDocument` (run by `MDM.setMarkdown`), the document ends in an empty paragraph, and the save writes a blank line for it. Build 284's check didn't run `settleDocument`, so it would not have shown this. |
| LST-02 | PASS | Claude (2026-09-15) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-15) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-15) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-15) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices` passes. |
| BIG-08 | | | |
| SRC-01 | FAIL | Claude (2026-09-15); Paul (2026-09-15) | human PASS: Paul saved his own spec document with no edit, and `git diff` was empty with no `*` in the title. auto FAIL, which keeps the overall result at FAIL until the trailing-list fix lands. Each document was saved with no edit through the host path: all 13 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md. 15 of the 16 are byte-identical and stable on pass 2, including source-keep-roundtrip.md (1225 B) and its CRLF copy (1281 B). The exception is list-leading-blocks.md, which gains a final `\n` (530 → 531 B; see LST-01). |
| SRC-02 | PASS | Claude (2026-09-15); Paul (2026-09-15) | human PASS: on Paul's own spec document, Ctrl+E with no edit showed the original text. auto PASS. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | PASS | Claude (2026-09-15); Paul (2026-09-15) | human PASS: on a copy of Paul's own spec document, editing one paragraph changed only that paragraph in the diff, and it stayed that way across edit, save, edit, save. Ctrl+G and the margin line numbers were correct after saving. auto PASS. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that change (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |

### Build 314 (1.0.0-beta1+build.314) — 2026-09-15

Automated items only, run by Claude on 2026-09-15 in `C:\code\MarkdownMidget\.claude\worktrees\trailing-para` on branch `runlog-314`. The product code is master a11c312, which is build 314: build 304 plus the fix for list items that open with a block or with nothing.

- `dotnet test tests/MarkdownMidget.Tests`: 1533 passed, 0 failed (`dotnet-314.trx`). All 36 plan-named C# tests were found and passed.
- `npm test` (editor-src): 450 pass, 0 fail (`npm-314.txt`). All 45 plan-named jsdom titles were found and passed, and so did the named suites and the two whole files PERF-01 names.
- Fixture round-trip check: `roundtrip-314.mjs`, output in `roundtrip-314.txt`. It is build 304's script, with each edit step the plan now names added. Loading, saving, the BOM and line endings are handled as in build 304. All 13 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md` are byte-identical after a no-edit save and stable on pass 2. `list-leading-blocks.md` is now identical, so build 304's LST-01 and SRC-01 failures are gone. Every edit step gives the expected change and is stable when reopened and saved.
- Not re-run: the WEB **link replay**, for the same reason as builds 284 and 304.
- Stale expectations: none found. The expectations rewritten at 531bfba match this build.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-15) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-09-15) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-15) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-15) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-09-15) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-15) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| ANC-01 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-15) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-15) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-15) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-15) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-15) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-15) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-15) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-09-15) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. The second is in the nested class `MenuAccessKeysTests+OnARealMenu`. |
| SPL-01 | | Claude (2026-09-15) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-15) | auto PASS — human pending. Every test in load-state.test.mjs and parser-types.test.mjs passes, and so does marks "a keystroke keeps every ¶ node already drawn…". |
| PERF-02 | | Claude (2026-09-15) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are byte-identical after a no-edit save and stable on pass 2. Step 2 (`draft: true` → `draft: false`) changes only that line. Step 3 (`, edited` at the end of the `title:` line) changes only that line and adds a final newline (72 → 81 B), and a reopen and save changes nothing. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical after a no-edit save, every table included, and stable on pass 2. |
| TBL-02 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. Fixture check: step 1 changes only the `apple` row. Step 2 widens that column in every row of **Prettier style** only, delimiter row included. Both are stable when reopened and saved. |
| TBL-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: step 1 is byte-identical. Step 2 (`h2` → `h2X`) changes only that table's header row and its two `<br />` rows, to `\| h1 \| h2X \|`, `\| \| text \|` and `\| text \| \|`. A reopen and save changes nothing. |
| TBL-04 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-15) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2 (3.5 s in jsdom). |
| TBL-06 | PASS | Claude (2026-09-15) | Fixture check: step 1 leaves the table identical. Step 2 (`red` → `pink`) re-centres the header and the edited row: `\| Note   \|` becomes `\|  Note  \|`, and the cell saves as `\|  pink  \|`. The `fig` row is identical, and a reopen and save changes nothing. |
| TBL-07 | PASS | Claude (2026-09-15) | Fixture check: step 1 leaves both tables identical. In step 2, **No outer pipes** gains outer pipes (`\|a\|b\|`, `\|---\|---\|`, `\|1\|3\|`), and the edited **CJK** row `\| 林檎 \| 3  \|` saves as `\| 林檎 \| 4 \|`. A reopen and save changes nothing. |
| BR-01 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-09-15) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical after a no-edit save and stable on pass 2, so `- > quoted text` and the task checkboxes are kept. Build 304's extra final `\n` is gone. For information: with `X` typed at the end of the last task item, only that line changes, and the file still ends with one newline. |
| LST-02 | PASS | Claude (2026-09-15) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-15) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-15) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-15) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices` passes. |
| BIG-08 | | | |
| SRC-01 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: all 13 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md are byte-identical after a no-edit save and stable on pass 2. That includes source-keep-roundtrip.md (1225 B), its CRLF copy (1281 B), and list-leading-blocks.md (530 B), which failed on build 304. |
| SRC-02 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that line changed (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |

### Build 328 (1.0.0-rc1+build.328) — 2026-09-15

Automated items only, run by Claude on 2026-09-15 in `C:\code\MarkdownMidget\.claude\worktrees\release-1.0.0` on branch `runlog-328`. Build 328 is master e050543, published as 1.0.0-rc1+build.328. Its product code is the same as build 314 (a11c312). Since then only docs have changed (this run log, CHANGELOG `[1.0.0-rc1]`, HELP, README and ROADMAP), plus the project version, which is now `1.0.0-rc1`.

- `dotnet test tests/MarkdownMidget.Tests`: 1533 passed, 0 failed (`b328-pre.trx`). All 36 plan-named C# tests were found and passed. The version checks pass with `1.0.0-rc1`: `EmbeddedReaderDocsTests.TheChangelogHasAnEntryForThisBuild`, `TheVersionThisProjectCarriesHasTheChangelogSectionTheReleaseWorkflowCuts`, `TheChangelogsNewestEntryComesFirst` and `BuildNumberVersionTests.ThisVeryBuildCarriesItsNumberInBothVersions`. No test in section 3 names them. The local test build is numbered 329.
- `npm test` (editor-src): 450 pass, 0 fail, 0 skipped, 0 todo. The full log wasn't kept, so each of the 45 plan-named jsdom titles was found in `editor-src/test` (`map-328.mjs`). Since nothing failed or was skipped, each one ran and passed. The named suites and the two whole files PERF-01 names were found too. TBL-02's two titles are cases of the table-fidelity "…: byte-identical; edited, saved, reopened and saved again" loop.
- Fixture round-trip check: `roundtrip-328.mjs`, output in `roundtrip-328.txt`. It is build 314's script, pointed at this worktree. Loading, saving, the BOM and line endings are handled as the host does. `make-large.mjs` regenerated the large documents and `front-matter-bom-crlf.md`, which are byte-identical to build 314's. With timings removed, the output is identical to build 314's line for line. All 13 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md` are byte-identical after a no-edit save and stable on pass 2. Every edit step gives the same change as in build 314 and is stable when reopened and saved.
- Not re-run: the WEB **link replay**, for the same reason as builds 284, 304 and 314.
- Stale expectations: none found.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-15) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-09-15) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-15) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-15) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-09-15) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-15) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| ANC-01 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-15) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-15) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-15) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-15) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-15) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-15) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-15) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-15) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-15) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-15) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-15) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-09-15) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. The second is in the nested class `MenuAccessKeysTests+OnARealMenu`. |
| SPL-01 | | Claude (2026-09-15) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-15) | auto PASS — human pending. Every test in load-state.test.mjs and parser-types.test.mjs passes, and so does marks "a keystroke keeps every ¶ node already drawn…". |
| PERF-02 | | Claude (2026-09-15) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-15) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are byte-identical after a no-edit save and stable on pass 2. Step 2 (`draft: true` → `draft: false`) changes only that line. Step 3 (`, edited` at the end of the `title:` line) changes only that line and adds a final newline (72 → 81 B), and a reopen and save changes nothing. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-15) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical after a no-edit save, every table included, and stable on pass 2. |
| TBL-02 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. Fixture check: step 1 changes only the `apple` row. Step 2 widens that column in every row of **Prettier style** only, delimiter row included. Both are stable when reopened and saved. |
| TBL-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: step 1 is byte-identical. Step 2 (`h2` → `h2X`) changes only that table's header row and its two `<br />` rows, to `\| h1 \| h2X \|`, `\| \| text \|` and `\| text \| \|`. A reopen and save changes nothing. |
| TBL-04 | | Claude (2026-09-15) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-15) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2. |
| TBL-06 | PASS | Claude (2026-09-15) | Fixture check: step 1 leaves the table identical. Step 2 (`red` → `pink`) re-centres the header and the edited row: `\| Note   \|` becomes `\|  Note  \|`, and the cell saves as `\|  pink  \|`. The `fig` row is identical, and a reopen and save changes nothing. |
| TBL-07 | PASS | Claude (2026-09-15) | Fixture check: step 1 leaves both tables identical. In step 2, **No outer pipes** gains outer pipes (`\|a\|b\|`, `\|---\|---\|`, `\|1\|3\|`), and the edited **CJK** row `\| 林檎 \| 3  \|` saves as `\| 林檎 \| 4 \|`. A reopen and save changes nothing. |
| BR-01 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-09-15) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-09-15) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical after a no-edit save and stable on pass 2, so `- > quoted text` and the task checkboxes are kept. For information: with `X` typed at the end of the last task item, only that line changes, and the file still ends with one newline. |
| LST-02 | PASS | Claude (2026-09-15) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-15) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-15) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-15) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-15) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-15) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-15) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices` passes. |
| BIG-08 | | | |
| SRC-01 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: all 13 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md are byte-identical after a no-edit save and stable on pass 2. That includes source-keep-roundtrip.md (1225 B), its CRLF copy (1281 B) and list-leading-blocks.md (530 B). |
| SRC-02 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that line changed (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-09-15) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |

### Build 350 (1.0.0-rc1+build.350) — 2026-09-15

Human results only, from Paul on 2026-09-15. No automated run on this interim RC2 build; the full automated run comes on the rc2 candidate build.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | | |
| LIN-02 | | | |
| LIN-03 | | | |
| LIN-04 | | | |
| LIN-05 | | | |
| LIN-06 | | | |
| VIEW-01 | | | |
| VIEW-02 | | | |
| ANC-01 | | | |
| ANC-02 | | | |
| ANC-03 | | | |
| ANC-04 | | | |
| LNK-01 | | | |
| LNK-02 | | | |
| LNK-03 | | | |
| LNK-04 | | | |
| LNK-05 | | | |
| LNK-06 | | | |
| LNK-07 | | | |
| WEB-01 | | | |
| WEB-02 | | | |
| WEB-03 | | | |
| WEB-04 | | | |
| WEB-05 | | | |
| WEB-06 | | | |
| MENU-01 | | | |
| SPL-01 | | | |
| PERF-01 | | | |
| PERF-02 | | | |
| SWT-01 | | | |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | | |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | | |
| FM-02 | | | |
| FM-03 | | | |
| FM-04 | | | |
| FM-05 | | | |
| TBL-01 | | | |
| TBL-02 | | | |
| TBL-03 | | | |
| TBL-04 | | | |
| TBL-05 | | | |
| TBL-06 | | | |
| TBL-07 | | | |
| BR-01 | | | |
| BR-02 | | | |
| BR-03 | | | |
| LST-01 | | | |
| LST-02 | | | |
| LST-03 | | | |
| OPN-01 | | | |
| OPN-02 | | | |
| OPN-03 | | | |
| OPN-04 | | | |
| OPN-05 | | | |
| OPN-06 | | | |
| OPN-07 | | | |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | | |
| BIG-02 | | | |
| BIG-03 | | | |
| BIG-04 | | | |
| BIG-05 | | | |
| BIG-06 | | | |
| BIG-07 | | | |
| BIG-08 | | | |
| SRC-01 | | | |
| SRC-02 | | | |
| SRC-03 | | | |
| SRC-04 | | | |
| SRC-05 | | | |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| FND-01 | | | |
| FND-02 | | | |
| FND-03 | | Paul (2026-09-15) | Step 4 PASS: with no document open, Ctrl+F, Ctrl+H and Edit ▸ Replace… each grey Replace and Replace All with "No document is open." and Enter runs Find Next. With the dialog open, opening a document and turning read-only off enables them. Ctrl+W greys them again. Steps 1–3 not reported. |
| VIEW-03 | | | |
| TIP-01 | | | |

### Build 442 (1.0.0-rc1+build.442) — 2026-09-16

Human results only, from Paul on 2026-09-16. There was no automated run on this interim RC2 build; the full automated run is on the rc2 build.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | | |
| LIN-02 | | | |
| LIN-03 | | | |
| LIN-04 | | | |
| LIN-05 | | | |
| LIN-06 | | | |
| VIEW-01 | | | |
| VIEW-02 | | | |
| ANC-01 | | | |
| ANC-02 | | | |
| ANC-03 | | | |
| ANC-04 | | | |
| LNK-01 | | | |
| LNK-02 | | | |
| LNK-03 | | | |
| LNK-04 | | | |
| LNK-05 | | | |
| LNK-06 | | | |
| LNK-07 | | | |
| WEB-01 | | | |
| WEB-02 | | | |
| WEB-03 | | | |
| WEB-04 | | | |
| WEB-05 | | | |
| WEB-06 | | | |
| MENU-01 | | | |
| SPL-01 | | | |
| PERF-01 | | | |
| PERF-02 | | | |
| SWT-01 | | | |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | | |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | | |
| FM-02 | | | |
| FM-03 | | | |
| FM-04 | | | |
| FM-05 | | | |
| TBL-01 | | | |
| TBL-02 | | | |
| TBL-03 | | | |
| TBL-04 | | | |
| TBL-05 | | | |
| TBL-06 | | | |
| TBL-07 | | | |
| BR-01 | | | |
| BR-02 | | | |
| BR-03 | | | |
| LST-01 | | | |
| LST-02 | | | |
| LST-03 | | | |
| OPN-01 | | | |
| OPN-02 | | | |
| OPN-03 | | | |
| OPN-04 | | | |
| OPN-05 | | | |
| OPN-06 | | | |
| OPN-07 | | | |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | | |
| BIG-02 | | | |
| BIG-03 | | | |
| BIG-04 | | | |
| BIG-05 | | | |
| BIG-06 | | | |
| BIG-07 | | | |
| BIG-08 | | | |
| SRC-01 | | | |
| SRC-02 | | | |
| SRC-03 | | | |
| SRC-04 | | | |
| SRC-05 | | | |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| FND-01 | | | |
| FND-02 | | | |
| FND-03 | | | |
| FND-05 | | | |
| VIEW-03 | | | |
| TIP-01 | | | |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | PASS | Paul (2026-09-16) | Paul reports the INST-03 checks passed on build 442. |

### Build 450 (1.0.0-rc2+build.450) — 2026-09-16

Automated items only, run by Claude on 2026-09-16 in `C:\code\MarkdownMidget\.claude\worktrees\release-rc2` on branch `runlog-450`. Build 450 is master c2d1c35, published as 1.0.0-rc2+build.450, and is the candidate for the `v1.0.0-rc2` tag. It is build 328 plus the RC2 changes: Ctrl+H and Edit ▸ Replace…, the grouped view pair, tooltips on greyed-out controls, Find and Replace starting from the selection (with the single-line Replace All scope), Register keeping file associations, and the default-app button and post-update notice. The project version is now `1.0.0-rc2`.

- `dotnet test tests/MarkdownMidget.Tests`: 1583 passed, 0 failed (`b450-pre.trx`). All 42 plan-named C# tests were found and passed, including the 6 new ones that VIEW-03, FND-01, FND-03 and FND-05 name. The version checks pass with `1.0.0-rc2`: `EmbeddedReaderDocsTests.TheChangelogHasAnEntryForThisBuild`, `TheVersionThisProjectCarriesHasTheChangelogSectionTheReleaseWorkflowCuts`, `TheChangelogsNewestEntryComesFirst` and `BuildNumberVersionTests.ThisVeryBuildCarriesItsNumberInBothVersions`. No test in section 3 names them. The local test build is numbered 451.
- `npm test` (editor-src): 453 pass, 0 fail, 0 cancelled, 0 skipped, 0 todo. This time the full log was kept (`npm-450.txt`), and each of the 47 plan-named jsdom titles is in it as passed, from the file the plan names (`map-450.mjs`). So are the three roundtrip suites named whole (ListItemLeadingBlockSurvives, InlineBreakSurvives and ParagraphAfterNestedListKeepsItsBlankLine) and every test in the two files PERF-01 names. TBL-02's two titles are cases of the table-fidelity "…: byte-identical; edited, saved, reopened and saved again" loop.
- Fixture round-trip check: `roundtrip-450.mjs`, output in `roundtrip-450.txt`. It is build 328's script, pointed at this worktree. Loading, saving, the BOM and line endings are handled as the host does. Since build 328 the editor source has changed only in Find (`find.js`, and `MDM.findSelectionText` in `main.js`), and the fixtures haven't changed. `make-large.mjs` regenerated the large documents and `front-matter-bom-crlf.md`, which are byte-identical to build 328's. All 13 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md` are byte-identical after a no-edit save and stable on pass 2, and each save is byte-identical to build 328's. Every edit step gives the same change as in build 328 and is stable when reopened and saved.
- Not re-run: the WEB **link replay**, for the same reason as builds 284, 304, 314 and 328.
- Stale expectations: none found. FND-05 names a jsdom title with a straight apostrophe where the test has a typographic one (see FND-05).

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-16) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-09-16) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-16) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-16) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-09-16) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-16) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-16) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| ANC-01 | | Claude (2026-09-16) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-16) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-16) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-16) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-16) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-16) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-16) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-16) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-16) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-16) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-16) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-16) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-09-16) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-16) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-16) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-09-16) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. The second is in the nested class `MenuAccessKeysTests+OnARealMenu`. |
| SPL-01 | | Claude (2026-09-16) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-16) | auto PASS — human pending. Every test in load-state.test.mjs and parser-types.test.mjs passes, and so does marks "a keystroke keeps every ¶ node already drawn…". |
| PERF-02 | | Claude (2026-09-16) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-16) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-16) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-16) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-16) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are byte-identical after a no-edit save and stable on pass 2. Step 2 (`draft: true` → `draft: false`) changes only that line. Step 3 (`, edited` at the end of the `title:` line) changes only that line and adds a final newline (72 → 81 B), and a reopen and save changes nothing. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-09-16) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-16) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-16) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-16) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical after a no-edit save, every table included, and stable on pass 2. |
| TBL-02 | | Claude (2026-09-16) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. Fixture check: step 1 changes only the `apple` row. Step 2 widens that column in every row of **Prettier style** only, delimiter row included. Both are stable when reopened and saved. |
| TBL-03 | PASS | Claude (2026-09-16) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: step 1 is byte-identical. Step 2 (`h2` → `h2X`) changes only that table's header row and its two `<br />` rows, to `\| h1 \| h2X \|`, `\| \| text \|` and `\| text \| \|`. A reopen and save changes nothing. |
| TBL-04 | | Claude (2026-09-16) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-16) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2. |
| TBL-06 | PASS | Claude (2026-09-16) | Fixture check: step 1 leaves the table identical. Step 2 (`red` → `pink`) re-centres the header and the edited row: `\| Note   \|` becomes `\|  Note  \|`, and the cell saves as `\|  pink  \|`. The `fig` row is identical, and a reopen and save changes nothing. |
| TBL-07 | PASS | Claude (2026-09-16) | Fixture check: step 1 leaves both tables identical. In step 2, **No outer pipes** gains outer pipes (`\|a\|b\|`, `\|---\|---\|`, `\|1\|3\|`), and the edited **CJK** row `\| 林檎 \| 3  \|` saves as `\| 林檎 \| 4 \|`. A reopen and save changes nothing. |
| BR-01 | | Claude (2026-09-16) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-16) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-09-16) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-09-16) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical after a no-edit save and stable on pass 2, so `- > quoted text` and the task checkboxes are kept. For information: with `X` typed at the end of the last task item, only that line changes, and the file still ends with one newline. |
| LST-02 | PASS | Claude (2026-09-16) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-16) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-16) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-09-16) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-09-16) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-16) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-16) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-16) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | Claude (2026-09-16) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-16) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-16) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-16) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-16) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-16) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices` passes. |
| BIG-08 | | | |
| SRC-01 | | Claude (2026-09-16) | auto PASS — human pending. Fixture check: all 13 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md are byte-identical after a no-edit save and stable on pass 2. That includes source-keep-roundtrip.md (1225 B), its CRLF copy (1281 B) and list-leading-blocks.md (530 B). |
| SRC-02 | | Claude (2026-09-16) | auto PASS — human pending. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | | Claude (2026-09-16) | auto PASS — human pending. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that line changed (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-09-16) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-09-16) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| FND-01 | | Claude (2026-09-16) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` passes. |
| FND-02 | | | |
| FND-03 | | Claude (2026-09-16) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` and `ReplaceIsGreyedWhenReadOnlyOrNoDocument` pass. |
| FND-05 | | Claude (2026-09-16) | auto PASS — human pending. `FindEngineTests.TheSelectionFillsFindWhatOnlyWhenItIsOneLineOfAtMostTheLimit`, `TheSeededQueryFindsTheSelectedTextItselfInEveryMode` and `OnlyASelectionOverALineBreakLimitsReplaceAll` pass, and so do find "is the text the page shows over marks, links and code, and nothing for Find’s own current match" and "only matches wholly inside a selection over a line break are replaced …". The first title is written with a typographic apostrophe (Find’s) in find.test.mjs, and with a straight one in this plan. |
| VIEW-03 | | Claude (2026-09-16) | auto PASS — human pending. `ToolBarToggleTests.AGroupedButtonKeepsTheToolbarTemplateAndSize` passes. |
| TIP-01 | | | |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | | | |

### Build 1126 (1.0.0-rc3+build.1126) — 2026-09-24

Automated items only, run by Claude on 2026-09-24 in `C:\code\MarkdownMidget\.claude\worktrees\agent-a6cda7ba2ef429488` on branch `runlog-1126`. Build 1126 is master c0e5f3b, published as 1.0.0-rc3+build.1126, and is the candidate for the `v1.0.0-rc3` tag. It is build 450 plus the rc3 changes: the menus, toolbar, status bar, dialogs and title bar following Windows light and dark mode, View ▸ Mode, a document theme for each mode, the new dark themes Obsidiminutive, Red Sparks, Red Sparks 2X and Amber Phosphor, a theme's own text size, list-marker and inline-code colours, formatting marks in the Markdown source view, and the notice with clues when Windows' Open or Save dialog crashes. The fixes are dark themes printing dark headings and links, toolbar tooltips opening below an enlarged pointer, registering as the .md default opening Settings on Markdown Midget's page, Cancel in Windows' file dialog just closing it (#12), and line numbers staying in the margin whatever `position` a theme gives the blocks. The project version is now `1.0.0-rc3`.

- `dotnet test tests/MarkdownMidget.Tests`: 2041 passed, 0 failed (`b1126-pre.trx`). All 158 plan-named C# tests were found and passed, including the 116 new ones that TIP-02, THM-01 to THM-05, MRK-01, MRK-02 and DLG-01 to DLG-03 name. The version checks pass with `1.0.0-rc3`: `EmbeddedReaderDocsTests.TheChangelogHasAnEntryForThisBuild`, `TheVersionThisProjectCarriesHasTheChangelogSectionTheReleaseWorkflowCuts`, `TheChangelogsNewestEntryComesFirst` and `BuildNumberVersionTests.ThisVeryBuildCarriesItsNumberInBothVersions`. No test in section 3 names them. The local test build is numbered 1127.
- `npm test` (editor-src): 501 pass, 0 fail, 0 cancelled, 0 skipped, 0 todo. The full log was kept (`npm-1126.txt`), and each of the 75 plan-named jsdom titles is in it as passed, from the file the plan names (`map-1126.mjs`, adapted from `map-450.mjs`). They are 74 tests, because THM-05 names one of THM-04's, cut short. The 28 new titles are the ones LIN-07, THM-04, THM-05 and PRN-01 name. The three roundtrip suites named whole (ListItemLeadingBlockSurvives, InlineBreakSurvives and ParagraphAfterNestedListKeepsItsBlankLine) pass, and so does every test in the two files PERF-01 names. TBL-02's two titles are cases of the table-fidelity "…: byte-identical; edited, saved, reopened and saved again" loop.
- Fixture round-trip check: `roundtrip-1126.mjs`, output in `roundtrip-1126.txt`. It is build 450's script, pointed at this worktree, and it also compares each no-edit save with build 450's. Loading, saving, the BOM and line endings are handled as the host does. Since build 450 the editor source has changed only in themes and diagrams (the theme read-back in `main.js`, `mermaid.js`, the new `mermaid-look.js` and four stylesheets), not in loading or saving. Three fixtures are new (`print-themes.md`, `space-marks.md` and `theme-tester.md`), and the rest haven't changed. `make-large.mjs` regenerated the large documents and `front-matter-bom-crlf.md`, which are byte-identical to build 450's. All 16 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md` are byte-identical after a no-edit save and stable on pass 2. Each save of a document build 450 also checked is byte-identical to build 450's. Every edit step gives the same change as in build 450 and is stable when reopened and saved.
- Not re-run: the WEB **link replay**, for the same reason as builds 284, 304, 314, 328 and 450.
- Stale expectations: none found. FND-05 still names a jsdom title with a straight apostrophe where the test has a typographic one (see FND-05), and THM-05 names a theme-parity title without its last words (see THM-05).

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-24) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-09-24) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-24) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-24) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-09-24) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-24) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| LIN-07 | | Claude (2026-09-24) | auto PASS — human pending. layers "the line numbers are drawn against the editor, and a theme's position cannot move them off it" and line-map "with numbers on, nothing between a number and the editor can be positioned by a theme: …" (all three documents) pass. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-24) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| ANC-01 | | Claude (2026-09-24) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-24) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-24) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-24) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-24) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-24) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-24) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-24) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-24) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-24) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-24) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-24) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-09-24) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-24) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-24) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-09-24) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. The second is in the nested class `MenuAccessKeysTests+OnARealMenu`. |
| SPL-01 | | Claude (2026-09-24) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-24) | auto PASS — human pending. Every test in load-state.test.mjs and parser-types.test.mjs passes, and so does marks "a keystroke keeps every ¶ node already drawn…". |
| PERF-02 | | Claude (2026-09-24) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-24) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-24) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-24) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-24) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are byte-identical after a no-edit save and stable on pass 2. Step 2 (`draft: true` → `draft: false`) changes only that line. Step 3 (`, edited` at the end of the `title:` line) changes only that line and adds a final newline (72 → 81 B), and a reopen and save changes nothing. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-09-24) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-24) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-24) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-24) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical after a no-edit save, every table included, and stable on pass 2. |
| TBL-02 | | Claude (2026-09-24) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. Fixture check: step 1 changes only the `apple` row. Step 2 widens that column in every row of **Prettier style** only, delimiter row included. Both are stable when reopened and saved. |
| TBL-03 | PASS | Claude (2026-09-24) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: step 1 is byte-identical. Step 2 (`h2` → `h2X`) changes only that table's header row and its two `<br />` rows, to `\| h1 \| h2X \|`, `\| \| text \|` and `\| text \| \|`. A reopen and save changes nothing. |
| TBL-04 | | Claude (2026-09-24) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-24) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2. |
| TBL-06 | PASS | Claude (2026-09-24) | Fixture check: step 1 leaves the table identical. Step 2 (`red` → `pink`) re-centres the header and the edited row: `\| Note   \|` becomes `\|  Note  \|`, and the cell saves as `\|  pink  \|`. The `fig` row is identical, and a reopen and save changes nothing. |
| TBL-07 | PASS | Claude (2026-09-24) | Fixture check: step 1 leaves both tables identical. In step 2, **No outer pipes** gains outer pipes (`\|a\|b\|`, `\|---\|---\|`, `\|1\|3\|`), and the edited **CJK** row `\| 林檎 \| 3  \|` saves as `\| 林檎 \| 4 \|`. A reopen and save changes nothing. |
| BR-01 | | Claude (2026-09-24) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-24) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-09-24) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-09-24) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical after a no-edit save and stable on pass 2, so `- > quoted text` and the task checkboxes are kept. For information: with `X` typed at the end of the last task item, only that line changes, and the file still ends with one newline. |
| LST-02 | PASS | Claude (2026-09-24) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-24) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-24) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-09-24) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-09-24) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-24) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-24) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-24) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| BIG-01 | | Claude (2026-09-24) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-24) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-24) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-24) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-24) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-24) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices` passes. |
| BIG-08 | | | |
| SRC-01 | | Claude (2026-09-24) | auto PASS — human pending. Fixture check: all 16 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md are byte-identical after a no-edit save and stable on pass 2. That includes source-keep-roundtrip.md (1225 B), its CRLF copy (1281 B), list-leading-blocks.md (530 B), and the three fixtures new in rc3: print-themes.md (499 B), space-marks.md (996 B) and theme-tester.md (6431 B). |
| SRC-02 | | Claude (2026-09-24) | auto PASS — human pending. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | | Claude (2026-09-24) | auto PASS — human pending. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that line changed (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-09-24) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-09-24) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| FND-01 | | Claude (2026-09-24) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` passes. |
| FND-02 | | | |
| FND-03 | | Claude (2026-09-24) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` and `ReplaceIsGreyedWhenReadOnlyOrNoDocument` pass. |
| FND-05 | | Claude (2026-09-24) | auto PASS — human pending. `FindEngineTests.TheSelectionFillsFindWhatOnlyWhenItIsOneLineOfAtMostTheLimit`, `TheSeededQueryFindsTheSelectedTextItselfInEveryMode` and `OnlyASelectionOverALineBreakLimitsReplaceAll` pass, and so do find "is the text the page shows over marks, links and code, and nothing for Find’s own current match" and "only matches wholly inside a selection over a line break are replaced …". The first title is written with a typographic apostrophe (Find’s) in find.test.mjs, and with a straight one in this plan. |
| VIEW-03 | | Claude (2026-09-24) | auto PASS — human pending. `ToolBarToggleTests.AGroupedButtonKeepsTheToolbarTemplateAndSize` passes. |
| TIP-01 | | | |
| TIP-02 | | Claude (2026-09-24) | auto PASS — human pending. `ToolbarToolTipTests.AStandardPointerKeepsWpfsPlacementUnderThePointer`, `AnEnlargedPointerMovesTheTooltipUnderTheButtonByItsWholeSize`, `AMissingInvalidOrSmallSizeKeepsWpfsPlacement`, `AReadThatThrowsKeepsWpfsPlacement` and `TheStandardValuesAreWhatToolbarControlsAndTheirTooltipsHaveUnset` pass. |
| THM-01 | | Claude (2026-09-24) | auto PASS — human pending. All 10 C# tests the plan names pass: 7 in `ThemeModesTests` and 3 in `WindowsAppearanceTests`. |
| THM-02 | | Claude (2026-09-24) | auto PASS — human pending. All 9 C# tests the plan names pass: 2 in `WindowsAppearanceTests`, 3 in `ChromeRenderTests`, and one each in `AppearanceModeTests`, `ChromePaletteTests`, `ChromePaletteHookTests` and `DarkTitleBarTests`. |
| THM-03 | | Claude (2026-09-24) | auto PASS — human pending. All 20 C# tests the plan names pass: 13 in `AppearanceModeTests`, 5 in `WindowsAppearanceTests` and 2 in `ThemeModesTests`. |
| THM-04 | | Claude (2026-09-24) | auto PASS — human pending. All 17 C# tests the plan names pass: 15 in `BuiltInThemeTests` and 2 in `SourcePaletteContrastTests`. So do its 21 jsdom titles: 7 in theme-parity, 7 in mermaid-look, 1 in mermaid-first-render and 6 in mermaid-render. The headless Edge survey of diagram types at 2X in this test wasn't re-run; jsdom has no layout, so whether labels fit their boxes is for the human part. |
| THM-05 | | Claude (2026-09-24) | auto PASS — human pending. `BuiltInThemeTests.AmberPhosphorShipsAsADarkBuiltInThroughTheStoreTheMenuReads`, `AmberPhosphorSetsNoColourWithBlueInIt`, `AmberPhosphorIsItsPaletteAndTheOneScreenRuleThatKeepsDiagramsFreeOfBlue`, `EveryThemeClearsItsOwnFloorOnEveryTextPairItDefines` and `EveryRecordedDimPairIsOneThePaletteReallyDrawsAndStillNeeds` pass, and so does theme-parity "a dark built-in prints every heading and its links dark enough for paper, with Background graphics on or off". This plan names that title without its last words (", with Background graphics on or off"), which THM-04 and PRN-01 include. |
| PRN-01 | | Claude (2026-09-24) | auto PASS — human pending. theme-parity "every built-in is sorted into dark or light by what it declares", "a dark built-in prints every heading and its links…", "paper pins a dark theme's heading and link variables, not their colours", "Default and every light built-in print headings and links in their own colours, as before" and "a custom theme prints dark headings and links by declaring --mdm-color-scheme: dark, and only then" pass, and so does layers "print is the earliest layer, so nothing a theme writes reaches paper". |
| MRK-01 | | Claude (2026-09-24) | auto PASS — human pending. All 11 C# tests the plan names pass: 10 in `SourceFormattingMarksTests` and `SourcePaletteTests.TheMarkColourIsKeptWhenThePageSendsOne`. |
| MRK-02 | | Claude (2026-09-24) | auto PASS — human pending. All 15 C# tests the plan names pass: 7 in `SpaceMarksTests`, including `EachCorpusDocumentIsDottedExactlyWhereItsFileShows`, and 8 in `SourceFormattingMarksTests`. |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | | | |
| DLG-01 | | Claude (2026-09-24) | auto PASS — human pending. `PickerOutcomeTests.EveryExitCodeMeansWhatTheParentDoesWithIt` and `AChosenPathComesBackTrimmed` pass. |
| DLG-02 | PASS | Claude (2026-09-24); Paul (2026-09-25) | human PASS: Paul ran DLG-02 on the released v1.0.0-rc3, which the release workflow built from c0e5f3b, the same source as build 1126. The notice named coreclr.dll. auto PASS. All 22 C# tests the plan names pass: 21 in `PickerCrashCluesTests` and `PickerChildTests.OnlyTheExactDevelopmentSwitchSimulatesACrash`. |
| DLG-03 | | Claude (2026-09-24) | auto PASS — human pending. `PickerCrashCluesTests.ExplorerIsGivenTheFolderQuoted`, `TheGuideShipsSelfContainedAndFollowsDarkMode` and `TheGuideIsWrittenOnceAndRewrittenOnlyWhenItChanges` pass. |

### Build 1282 (1.0.0-rc4+build.1282) — 2026-09-25

Automated items only, run by Claude on 2026-09-25 in `C:\code\MarkdownMidget\.claude\worktrees\agent-af7e7503e28ded05a` on branch `runlog-1282`. Build 1282 is master f13c98a, published as 1.0.0-rc4+build.1282, and is the candidate for the `v1.0.0-rc4` tag. It was published to `src\MarkdownMidget\bin\Release\publish\framework-dependent-next\MarkdownMidget.exe` (SHA-256 `D5F84C800EDE5D3BE70AF35308AA49BF20C061311D52A2CF19C77D9E4295EF4A`), because a copy was running from the `framework-dependent` folder that section 1.1 copies from, so copy it from `framework-dependent-next` instead. It is build 1126 plus the rc4 changes: File ▸ Open always offering encrypted documents as their own type, Secure Markdown, in Windows' dialog and the built-in picker, with the setting renamed **Also list encrypted documents (`*.mdenc`) under Markdown**, and the file-dialog crash notice saving a log that **Open the log** opens. The fixes are "Save your current version as…" encrypting a file you name .mdenc, Settings and every other dialog opening fully on screen, with Settings, Register, Unregister and the crash notice scrolling when they don't fit, and the main window and Help opening fully on screen when no size has been saved. The project version is now `1.0.0-rc4`. One change is to the tests only: they no longer show windows on the screen or take the keyboard focus on a developer machine, and the 9 tests that need real focus are marked `[TakesFocusFact]` and skip locally. DLG-02's human part is blank: Paul's human PASS was recorded on build 1126, the released rc3, and the crash notice has changed since. It now saves a log, and **Open the log** takes the place of **Copy details**, which shows only when the log can't be saved.

- `dotnet test tests/MarkdownMidget.Tests`: 2107 passed, 0 failed, 9 skipped locally (CI) (`b1282-pre.trx`). The 9 are the `[TakesFocusFact]` tests: 6 in `AltF4NoDocumentTests+OnARealWindow`, 2 in `ContextMenuFocusTests` and `MenuAccessKeysTests+OnARealMenu.FocusingTheFirstItemEntersTheMenu`. No test in section 3 names them. CI run 36201311788, on f13c98a, ran all 2116 tests with 0 skipped, and all 2116 passed, these 9 included. All 192 plan-named C# tests were found and passed, here and on CI, including the 34 new ones that OPN-10, BIG-07 and DLG-02 to DLG-04 name. The version checks pass with `1.0.0-rc4`: `EmbeddedReaderDocsTests.TheChangelogHasAnEntryForThisBuild`, `TheVersionThisProjectCarriesHasTheChangelogSectionTheReleaseWorkflowCuts`, `TheChangelogsNewestEntryComesFirst` and `BuildNumberVersionTests.ThisVeryBuildCarriesItsNumberInBothVersions`. No test in section 3 names them. The local test build is numbered 1283.
- `npm test` (editor-src): 501 pass, 0 fail, 0 cancelled, 0 skipped, 0 todo. The full log was kept (`npm-1282.txt`), and each of the 75 plan-named jsdom titles is in it as passed, from the file the plan names (`map-1282.mjs`, adapted from `map-1126.mjs`). They are 74 tests, because THM-05 names one of THM-04's, cut short. No title is new since build 1126. The three roundtrip suites named whole (ListItemLeadingBlockSurvives, InlineBreakSurvives and ParagraphAfterNestedListKeepsItsBlankLine) pass, and so does every test in the two files PERF-01 names. TBL-02's two titles are cases of the table-fidelity "…: byte-identical; edited, saved, reopened and saved again" loop.
- Fixture round-trip check: `roundtrip-1282.mjs`, output in `roundtrip-1282.txt`. It is build 1126's script, pointed at this worktree, and it compares each no-edit save with build 1126's. Loading, saving, the BOM and line endings are handled as the host does. Since build 1126 neither the editor source nor the fixtures have changed. `make-large.mjs` regenerated the large documents and `front-matter-bom-crlf.md`, which are byte-identical to build 1126's. All 16 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md` are byte-identical after a no-edit save and stable on pass 2, and each save is byte-identical to build 1126's. Every edit step gives the same change as in build 1126 and is stable when reopened and saved.
- Not re-run: the WEB **link replay**, for the same reason as builds 284, 304, 314, 328, 450 and 1126.
- Stale expectations: none found. FND-05 still names a jsdom title with a straight apostrophe where the test has a typographic one (see FND-05), and THM-05 names a theme-parity title without its last words (see THM-05).

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-09-25) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-09-25) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-09-25) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-09-25) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-09-25) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-09-25) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| LIN-07 | | Claude (2026-09-25) | auto PASS — human pending. layers "the line numbers are drawn against the editor, and a theme's position cannot move them off it" and line-map "with numbers on, nothing between a number and the editor can be positioned by a theme: …" (all three documents) pass. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-09-25) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| ANC-01 | | Claude (2026-09-25) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-09-25) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-09-25) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-09-25) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-09-25) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-09-25) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-09-25) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-09-25) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-09-25) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-09-25) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-09-25) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-09-25) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-09-25) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-09-25) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-09-25) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-09-25) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. The second is in the nested class `MenuAccessKeysTests+OnARealMenu`. |
| SPL-01 | | Claude (2026-09-25) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| PERF-01 | | Claude (2026-09-25) | auto PASS — human pending. Every test in load-state.test.mjs and parser-types.test.mjs passes, and so does marks "a keystroke keeps every ¶ node already drawn…". |
| PERF-02 | | Claude (2026-09-25) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-09-25) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-09-25) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-09-25) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-09-25) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are byte-identical after a no-edit save and stable on pass 2. Step 2 (`draft: true` → `draft: false`) changes only that line. Step 3 (`, edited` at the end of the `title:` line) changes only that line and adds a final newline (72 → 81 B), and a reopen and save changes nothing. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-09-25) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-09-25) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-09-25) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-09-25) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical after a no-edit save, every table included, and stable on pass 2. |
| TBL-02 | | Claude (2026-09-25) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. Fixture check: step 1 changes only the `apple` row. Step 2 widens that column in every row of **Prettier style** only, delimiter row included. Both are stable when reopened and saved. |
| TBL-03 | PASS | Claude (2026-09-25) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: step 1 is byte-identical. Step 2 (`h2` → `h2X`) changes only that table's header row and its two `<br />` rows, to `\| h1 \| h2X \|`, `\| \| text \|` and `\| text \| \|`. A reopen and save changes nothing. |
| TBL-04 | | Claude (2026-09-25) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-09-25) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2. |
| TBL-06 | PASS | Claude (2026-09-25) | Fixture check: step 1 leaves the table identical. Step 2 (`red` → `pink`) re-centres the header and the edited row: `\| Note   \|` becomes `\|  Note  \|`, and the cell saves as `\|  pink  \|`. The `fig` row is identical, and a reopen and save changes nothing. |
| TBL-07 | PASS | Claude (2026-09-25) | Fixture check: step 1 leaves both tables identical. In step 2, **No outer pipes** gains outer pipes (`\|a\|b\|`, `\|---\|---\|`, `\|1\|3\|`), and the edited **CJK** row `\| 林檎 \| 3  \|` saves as `\| 林檎 \| 4 \|`. A reopen and save changes nothing. |
| BR-01 | | Claude (2026-09-25) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-09-25) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-09-25) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-09-25) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical after a no-edit save and stable on pass 2, so `- > quoted text` and the task checkboxes are kept. For information: with `X` typed at the end of the last task item, only that line changes, and the file still ends with one newline. |
| LST-02 | PASS | Claude (2026-09-25) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-09-25) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-09-25) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-09-25) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-09-25) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-09-25) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-09-25) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-09-25) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| OPN-10 | PASS | Claude (2026-09-25); Paul (2026-10-02) | human PASS: Paul reports OPN-10 passed on rc4 (source f13c98a, build 1282 and the released v1.0.0-rc4). auto PASS. `PickerParityTests.FileOpenOffersSaveAsEncryptedTypeSecondAndStillStartsOnMarkdown`, `EachSharedFilterOffersExactlyTheseTypes`, `TheBuiltInPickerOffersWindowsTypesInOrderWithTheSameDefault`, `TheListShowsMdencUnderTheTypesThatNameItAndUnderAllFiles` and `SecureUiTests.OnlyTheOpenFiltersMarkdownTypeIsOptIn` pass. |
| BIG-01 | | Claude (2026-09-25) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-09-25) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-09-25) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-09-25) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-09-25) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-09-25); Paul (2026-10-02) | human: steps 4–7 PASS — Paul reports the "Save your version" encryption checks passed on rc4 (source f13c98a, build 1282 and the released v1.0.0-rc4); steps 1–3 not reported. auto PASS. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices`, `SecureUiTests.TheNameDecidesWhatASaveAsksAndThePasswordTheWindowKeeps` and `BackingOutOfThePasswordOrTheWarningWritesNothing` pass. |
| BIG-08 | | | |
| SRC-01 | | Claude (2026-09-25) | auto PASS — human pending. Fixture check: all 16 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md are byte-identical after a no-edit save and stable on pass 2, and each save is byte-identical to build 1126's. That includes source-keep-roundtrip.md (1225 B), its CRLF copy (1281 B), list-leading-blocks.md (530 B), print-themes.md (499 B), space-marks.md (996 B) and theme-tester.md (6431 B). |
| SRC-02 | | Claude (2026-09-25) | auto PASS — human pending. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | | Claude (2026-09-25) | auto PASS — human pending. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that line changed (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-09-25) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-09-25) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| FND-01 | | Claude (2026-09-25) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` passes. |
| FND-02 | | | |
| FND-03 | | Claude (2026-09-25) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` and `ReplaceIsGreyedWhenReadOnlyOrNoDocument` pass. |
| FND-05 | | Claude (2026-09-25) | auto PASS — human pending. `FindEngineTests.TheSelectionFillsFindWhatOnlyWhenItIsOneLineOfAtMostTheLimit`, `TheSeededQueryFindsTheSelectedTextItselfInEveryMode` and `OnlyASelectionOverALineBreakLimitsReplaceAll` pass, and so do find "is the text the page shows over marks, links and code, and nothing for Find’s own current match" and "only matches wholly inside a selection over a line break are replaced …". The first title is written with a typographic apostrophe (Find’s) in find.test.mjs, and with a straight one in this plan. |
| VIEW-03 | | Claude (2026-09-25) | auto PASS — human pending. `ToolBarToggleTests.AGroupedButtonKeepsTheToolbarTemplateAndSize` passes. |
| TIP-01 | | | |
| TIP-02 | | Claude (2026-09-25) | auto PASS — human pending. `ToolbarToolTipTests.AStandardPointerKeepsWpfsPlacementUnderThePointer`, `AnEnlargedPointerMovesTheTooltipUnderTheButtonByItsWholeSize`, `AMissingInvalidOrSmallSizeKeepsWpfsPlacement`, `AReadThatThrowsKeepsWpfsPlacement` and `TheStandardValuesAreWhatToolbarControlsAndTheirTooltipsHaveUnset` pass. |
| THM-01 | | Claude (2026-09-25) | auto PASS — human pending. All 10 C# tests the plan names pass: 7 in `ThemeModesTests` and 3 in `WindowsAppearanceTests`. |
| THM-02 | | Claude (2026-09-25) | auto PASS — human pending. All 9 C# tests the plan names pass: 2 in `WindowsAppearanceTests`, 3 in `ChromeRenderTests`, and one each in `AppearanceModeTests`, `ChromePaletteTests`, `ChromePaletteHookTests` and `DarkTitleBarTests`. |
| THM-03 | | Claude (2026-09-25) | auto PASS — human pending. All 20 C# tests the plan names pass: 13 in `AppearanceModeTests`, 5 in `WindowsAppearanceTests` and 2 in `ThemeModesTests`. |
| THM-04 | | Claude (2026-09-25) | auto PASS — human pending. All 17 C# tests the plan names pass: 15 in `BuiltInThemeTests` and 2 in `SourcePaletteContrastTests`. So do its 21 jsdom titles: 7 in theme-parity, 7 in mermaid-look, 1 in mermaid-first-render and 6 in mermaid-render. The headless Edge survey of diagram types at 2X in this test wasn't re-run; jsdom has no layout, so whether labels fit their boxes is for the human part. |
| THM-05 | | Claude (2026-09-25) | auto PASS — human pending. `BuiltInThemeTests.AmberPhosphorShipsAsADarkBuiltInThroughTheStoreTheMenuReads`, `AmberPhosphorSetsNoColourWithBlueInIt`, `AmberPhosphorIsItsPaletteAndTheOneScreenRuleThatKeepsDiagramsFreeOfBlue`, `EveryThemeClearsItsOwnFloorOnEveryTextPairItDefines` and `EveryRecordedDimPairIsOneThePaletteReallyDrawsAndStillNeeds` pass, and so does theme-parity "a dark built-in prints every heading and its links dark enough for paper, with Background graphics on or off". This plan names that title without its last words (", with Background graphics on or off"), which THM-04 and PRN-01 include. |
| PRN-01 | | Claude (2026-09-25) | auto PASS — human pending. theme-parity "every built-in is sorted into dark or light by what it declares", "a dark built-in prints every heading and its links…", "paper pins a dark theme's heading and link variables, not their colours", "Default and every light built-in print headings and links in their own colours, as before" and "a custom theme prints dark headings and links by declaring --mdm-color-scheme: dark, and only then" pass, and so does layers "print is the earliest layer, so nothing a theme writes reaches paper". |
| MRK-01 | | Claude (2026-09-25) | auto PASS — human pending. All 11 C# tests the plan names pass: 10 in `SourceFormattingMarksTests` and `SourcePaletteTests.TheMarkColourIsKeptWhenThePageSendsOne`. |
| MRK-02 | | Claude (2026-09-25) | auto PASS — human pending. All 15 C# tests the plan names pass: 7 in `SpaceMarksTests`, including `EachCorpusDocumentIsDottedExactlyWhereItsFileShows`, and 8 in `SourceFormattingMarksTests`. |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | | | |
| DLG-01 | | Claude (2026-09-25) | auto PASS — human pending. `PickerOutcomeTests.EveryExitCodeMeansWhatTheParentDoesWithIt` and `AChosenPathComesBackTrimmed` pass. |
| DLG-02 | PASS | Claude (2026-09-25); Paul (2026-10-02) | human PASS: Paul reports the crash-log checks passed on rc4 (source f13c98a, build 1282 and the released v1.0.0-rc4). auto PASS. All 28 C# tests the plan names pass: 27 in `PickerCrashCluesTests`, including the 7 log tests new in rc4, and `PickerChildTests.OnlyTheExactDevelopmentSwitchSimulatesACrash`. Paul's human PASS on build 1126 isn't carried over, because the notice has changed since (see the intro). |
| DLG-03 | PASS | Claude (2026-09-25); Paul (2026-10-02) | human PASS: Paul reports the crash-log checks passed on rc4 (source f13c98a, build 1282 and the released v1.0.0-rc4). auto PASS. All 7 C# tests the plan names pass, all in `PickerCrashCluesTests`: `ExplorerIsGivenTheFolderQuoted`, `TheGuideShipsSelfContainedAndFollowsDarkMode`, `TheGuideIsWrittenOnceAndRewrittenOnlyWhenItChanges`, `AnUnwritableLogsFolderFallsBackToCopyDetailsWithAMessage`, `CopyDetailsCopiesExactlyWhatTheLogHolds`, `WithoutALogTheCountLineSendsYouToCopyDetails` and `ALockedClipboardIsANoteNotACrash`. |
| DLG-04 | PASS | Claude (2026-09-25); Paul (2026-10-02) | human PASS: Paul reports DLG-04 passed on rc4 (source f13c98a, build 1282 and the released v1.0.0-rc4). auto PASS. All 17 C# tests the plan names pass: 14 in `DialogPlacementTests` and 3 in `WindowPlacementTests`. |

### Build 1706 (1.0.1-beta1+build.1706) — 2026-10-08

Automated items only, run by Claude on 2026-10-08 in `C:\code\MarkdownMidget\.claude\worktrees\agent-a4a8ecd018b249ac8` on branch `runlog-1706`. Build 1706 is master 51b9b60, published as 1.0.1-beta1+build.1706, and is the candidate for the `v1.0.1-beta1` tag. It was published to `src\MarkdownMidget\bin\Release\publish\framework-dependent\MarkdownMidget.exe` (SHA-256 `6F8713AFCCF7A807CAE0612A9F76C28907CA30F8F0CA21C9D18DDF24FE8BB329`), the folder section 1.1 copies from. It is build 1282, whose source shipped as 1.0.0, plus the 1.0.1 set in `CHANGELOG.md` `[1.0.1-beta1]`:

- Added: a theme can colour the text cursor, selected text and the outline round a clicked rule or picture, with four new variables, and the outline no longer prints (THM-06).
- Added: Red Sparks, Red Sparks 2X and Amber Phosphor draw the cursor, the selection and that outline in their own colours (THM-06).
- Changed: the built-in file picker sorts by any column and shows each file's type (DLG-05).
- Changed: the built-in file picker remembers how you sort its list and how wide you make its columns, by folder (DLG-06).
- Changed: the built-in file picker lists your Quick access folders (DLG-07).
- Changed: the built-in file picker says it is Markdown Midget's own, and how to get Windows' dialog back (DLG-05).
- Changed: a file dialog offers, once, to bring back Windows' dialog when the built-in picker may be on by mistake. Why the setting is on is recorded, in the settings and in the crash log, and another window can no longer undo the setting (DLG-08, and DLG-02's log).
- Fixed: right-clicking a word in the Markdown source view offers suggestions for that word (SPL-02).
- Fixed: printed code uses print colours for every kind of highlighted token (PRN-02).
- Fixed: link underlines sit clear of the text at every size (THM-07).
- Fixed: a double-click in the built-in file picker opens only the row it lands on (DLG-05).

The project version is now `1.0.1-beta1`. Since build 1282 the editor source has changed only in its style sheets, for the print, theme and link-underline changes above; its scripts, the code that loads and saves documents included, haven't changed. THM-04 names one more test, and DLG-02 now expects the log's line about the built-in picker. Every human part is blank. Paul recorded human results on build 1282 (rc4, whose source shipped as 1.0.0): PASS for OPN-10, DLG-02, DLG-03 and DLG-04, and BIG-07 steps 4–7. Section 4 says nothing about carrying a result to a later build, so they aren't carried over here.

- `dotnet test tests/MarkdownMidget.Tests`: 2272 passed, 0 failed, 9 skipped locally (CI) (`b1706-pre.trx`). The 9 are the `[TakesFocusFact]` tests: 6 in `AltF4NoDocumentTests+OnARealWindow`, 2 in `ContextMenuFocusTests` and `MenuAccessKeysTests+OnARealMenu.FocusingTheFirstItemEntersTheMenu`. No test in section 3 names them. CI run 37849207168, on 51b9b60, ran all 2281 tests with 0 skipped, and all 2281 passed, these 9 included. All 278 plan-named C# tests were found and passed, here and on CI, including the 86 that the plan has named since build 1282, in THM-04, THM-06, SPL-02 and DLG-05 to DLG-08. The version checks pass with `1.0.1-beta1`: `EmbeddedReaderDocsTests.TheChangelogHasAnEntryForThisBuild`, `TheVersionThisProjectCarriesHasTheChangelogSectionTheReleaseWorkflowCuts`, `TheChangelogsNewestEntryComesFirst` and `BuildNumberVersionTests.ThisVeryBuildCarriesItsNumberInBothVersions`. No test in section 3 names them. The local test build is numbered 1707.
- `npm test` (editor-src): 509 pass, 0 fail, 0 cancelled, 0 skipped, 0 todo. The full log was kept (`npm-1706.txt`), and each of the 84 plan-named jsdom titles is in it as passed, from the file the plan names (`map-1706.mjs`, adapted from `map-1282.mjs`). They are 83 tests, because THM-05 names one of THM-04's, cut short. Nine titles are new to the plan since build 1282: four for THM-06, two for THM-07 and three for PRN-02. The three roundtrip suites named whole (ListItemLeadingBlockSurvives, InlineBreakSurvives and ParagraphAfterNestedListKeepsItsBlankLine) pass, and so does every test in the two files PERF-01 names. TBL-02's two titles are cases of the table-fidelity "…: byte-identical; edited, saved, reopened and saved again" loop.
- Fixture round-trip check: `roundtrip-1706.mjs`, output in `roundtrip-1706.txt`. It is build 1282's script, pointed at this worktree, and it compares each no-edit save with build 1282's. Loading, saving, the BOM and line endings are handled as the host does. Three fixtures are new since build 1282: `cursor-selection.md`, `link-underlines.md` and `print-code.md`; the others haven't changed. `make-large.mjs` regenerated the large documents and `front-matter-bom-crlf.md`, which are byte-identical to build 1282's. All 19 committed fixtures, the generated `front-matter-bom-crlf.md` and `large-600kb.md`, and a CRLF copy of `source-keep-roundtrip.md` are byte-identical after a no-edit save and stable on pass 2, and the save of each file that build 1282 also saved is byte-identical to build 1282's. Every edit step gives the same change as in build 1282 and is stable when reopened and saved.
- Not re-run: the WEB **link replay**, for the same reason as builds 284, 304, 314, 328, 450, 1126 and 1282.
- Stale expectations: none found. FND-05 still names a jsdom title with a straight apostrophe where the test has a typographic one (see FND-05), and THM-05 names a theme-parity title without its last words (see THM-05).

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | Claude (2026-10-08) | auto PASS — human pending. `LineColumnTests.TheStatusTextNamesTheLineAndColumn`, `TheColumnCountsCharactersTheWayAReaderDoes` and line-map "the caret's line in a nested list…" pass. |
| LIN-02 | | Claude (2026-10-08) | auto PASS — human pending. line-map "the margin numbers top-level blocks…" and "the margin redraws…" pass. |
| LIN-03 | | Claude (2026-10-08) | auto PASS — human pending. line-map range, gap-label, nested-list range and "every line … once and in order" tests pass. |
| LIN-04 | | Claude (2026-10-08) | auto PASS — human pending. line-map Go to Line tests (3 titles) and `LineColumnTests.GoToLineClampsANumberAndRefusesAnythingElse` pass. |
| LIN-05 | | Claude (2026-10-08) | auto PASS — human pending. line-map "an untouched document is numbered by the text it was loaded from" and "after an edit, and after a save…" pass. |
| LIN-06 | | Claude (2026-10-08) | auto PASS — human pending. line-map "a table or a code fence ending a file with no final newline…" passes. |
| LIN-07 | | Claude (2026-10-08) | auto PASS — human pending. layers "the line numbers are drawn against the editor, and a theme's position cannot move them off it" and line-map "with numbers on, nothing between a number and the editor can be positioned by a theme: …" (all three documents) pass. |
| VIEW-01 | | | |
| VIEW-02 | | Claude (2026-10-08) | auto PASS — human pending. `LargeFileTests.The_threshold_is_250_KB`, `A_file_opening_formatted_is_offered…` and `A_file_opening_into_the_source_view_is_never_offered_it` pass. |
| VIEW-03 | | Claude (2026-10-08) | auto PASS — human pending. `ToolBarToggleTests.AGroupedButtonKeepsTheToolbarTemplateAndSize` passes. |
| FND-01 | | Claude (2026-10-08) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` passes. |
| FND-02 | | | |
| FND-03 | | Claude (2026-10-08) | auto PASS — human pending. `FindDialogFocusTests.CtrlHFocusesReplaceWithOnlyWhenFindWhatHasTextAndReplaceCanRun` and `ReplaceIsGreyedWhenReadOnlyOrNoDocument` pass. |
| FND-05 | | Claude (2026-10-08) | auto PASS — human pending. `FindEngineTests.TheSelectionFillsFindWhatOnlyWhenItIsOneLineOfAtMostTheLimit`, `TheSeededQueryFindsTheSelectedTextItselfInEveryMode` and `OnlyASelectionOverALineBreakLimitsReplaceAll` pass, and so do find "is the text the page shows over marks, links and code, and nothing for Find’s own current match" and "only matches wholly inside a selection over a line break are replaced …". The first title is written with a typographic apostrophe (Find’s) in find.test.mjs, and with a straight one in this plan. |
| TIP-01 | | | |
| TIP-02 | | Claude (2026-10-08) | auto PASS — human pending. `ToolbarToolTipTests.AStandardPointerKeepsWpfsPlacementUnderThePointer`, `AnEnlargedPointerMovesTheTooltipUnderTheButtonByItsWholeSize`, `AMissingInvalidOrSmallSizeKeepsWpfsPlacement`, `AReadThatThrowsKeepsWpfsPlacement` and `TheStandardValuesAreWhatToolbarControlsAndTheirTooltipsHaveUnset` pass. |
| THM-01 | | Claude (2026-10-08) | auto PASS — human pending. All 10 C# tests the plan names pass: 7 in `ThemeModesTests` and 3 in `WindowsAppearanceTests`. |
| THM-02 | | Claude (2026-10-08) | auto PASS — human pending. All 9 C# tests the plan names pass: 2 in `WindowsAppearanceTests`, 3 in `ChromeRenderTests`, and one each in `AppearanceModeTests`, `ChromePaletteTests`, `ChromePaletteHookTests` and `DarkTitleBarTests`. |
| THM-03 | | Claude (2026-10-08) | auto PASS — human pending. All 20 C# tests the plan names pass: 13 in `AppearanceModeTests`, 5 in `WindowsAppearanceTests` and 2 in `ThemeModesTests`. |
| THM-04 | | Claude (2026-10-08) | auto PASS — human pending. All 18 C# tests the plan names pass: 16 in `BuiltInThemeTests` and 2 in `SourcePaletteContrastTests`. So do its 21 jsdom titles: 7 in theme-parity, 7 in mermaid-look, 1 in mermaid-first-render and 6 in mermaid-render. One C# test is new to this row since build 1282: `BuiltInThemeTests.TheRedSparksPairSetsNoColourButRed`. The headless Edge survey of diagram types at 2X in this test wasn't re-run; jsdom has no layout, so whether labels fit their boxes is for the human part. |
| THM-05 | | Claude (2026-10-08) | auto PASS — human pending. `BuiltInThemeTests.AmberPhosphorShipsAsADarkBuiltInThroughTheStoreTheMenuReads`, `AmberPhosphorSetsNoColourWithBlueInIt`, `AmberPhosphorIsItsPaletteAndTheOneScreenRuleThatKeepsDiagramsFreeOfBlue`, `EveryThemeClearsItsOwnFloorOnEveryTextPairItDefines` and `EveryRecordedDimPairIsOneThePaletteReallyDrawsAndStillNeeds` pass, and so does theme-parity "a dark built-in prints every heading and its links dark enough for paper, with Background graphics on or off". This plan names that title without its last words (", with Background graphics on or off"), which THM-04 and PRN-01 include. |
| THM-06 | | Claude (2026-10-08) | auto PASS — human pending. All 7 C# tests the plan names pass, all in `BuiltInThemeTests`: `OptionalVariablesReallyAreInertInDefault`, `EveryShippedPaletteSetsExactlyTheNewestVariablesItIsNamedFor`, `EveryThemeClearsItsOwnFloorOnEveryTextPairItDefines`, `TheSquiggleAndTheResizeHandleClearTheNonTextFloor`, `AmberPhosphorSetsNoColourWithBlueInIt`, `TheRedSparksPairSetsNoColourButRed` and `TheOnlyDifferenceBetweenRedSparksAndItsTwoXIsTheSize`. So do theme-parity "the cursor, the selection and a clicked rule or picture take theme variables whose defaults draw what the editor drew", "each site reads its own variable, not a twin that matches today", "a theme's own caret or selection rule still reaches the document until it names the variables" and "a clicked rule or picture prints no frame, whatever the theme". |
| THM-07 | | Claude (2026-10-08) | auto PASS — human pending. theme-parity "a link's underline sits a quarter of the link's size below the text, on screen and on paper, where a theme can move it" and layers "the link underline offset ships in mdm-structure, normal, so a theme's own offset wins" pass. |
| PRN-01 | | Claude (2026-10-08) | auto PASS — human pending. theme-parity "every built-in is sorted into dark or light by what it declares", "a dark built-in prints every heading and its links…", "paper pins a dark theme's heading and link variables, not their colours", "Default and every light built-in print headings and links in their own colours, as before" and "a custom theme prints dark headings and links by declaring --mdm-color-scheme: dark, and only then" pass, and so does layers "print is the earliest layer, so nothing a theme writes reaches paper". |
| PRN-02 | | Claude (2026-10-08) | auto PASS — human pending. theme-parity "paper prints every kind of highlighted token in a colour of its own, readable on the code block, whatever the theme", "with Color code blocks off, paper still prints every token in the code block's own colour" and "print and chrome became authoritative, and nothing else changed importance" pass, and so does layers "print is the earliest layer, so nothing a theme writes reaches paper". |
| MRK-01 | | Claude (2026-10-08) | auto PASS — human pending. All 11 C# tests the plan names pass: 10 in `SourceFormattingMarksTests` and `SourcePaletteTests.TheMarkColourIsKeptWhenThePageSendsOne`. |
| MRK-02 | | Claude (2026-10-08) | auto PASS — human pending. All 15 C# tests the plan names pass: 7 in `SpaceMarksTests`, including `EachCorpusDocumentIsDottedExactlyWhereItsFileShows`, and 8 in `SourceFormattingMarksTests`. |
| ANC-01 | | Claude (2026-10-08) | auto PASS — human pending. anchor-links "HELP's Known limits link: a plain click edits, Ctrl+click jumps…" passes. |
| ANC-02 | | Claude (2026-10-08) | auto PASS — human pending. Same anchor-links test (read-only half) passes. |
| ANC-03 | | Claude (2026-10-08) | auto PASS — human pending. anchor-links "a repeated heading takes its numbered anchor…" and "an unmatched or malformed fragment does nothing…" pass. |
| ANC-04 | PASS | Claude (2026-10-08) | `DocAnchorLinksTests.EveryAnchorLinkLandsOnAHeadingThatExists`, `ARepeatedHeadingGetsGitHubsNumberedAnchors` and anchor-links "a slug is DocAnchorLinksTests' slug" pass. |
| LNK-01 | | Claude (2026-10-08) | auto PASS — human pending. link-at "a right-click on a link reports its mark href…" and `CopyLinkTests.CopyLinkWritesExactlyTheHref…` pass. Link replay not re-run (see WEB-06). |
| LNK-02 | | Claude (2026-10-08) | auto PASS — human pending. link-at "a right-click off a link or on a raw-HTML <a> reports none…" passes. |
| LNK-03 | | | |
| LNK-04 | | Claude (2026-10-08) | auto PASS — human pending. link-at "… a linked picture reports its link …" passes. |
| LNK-05 | | | |
| LNK-06 | | Claude (2026-10-08) | auto PASS — human pending. link-at "… with no target the caret decides" passes. |
| LNK-07 | | Claude (2026-10-08) | auto PASS — human pending. `CopyLinkTests.CopyLinkWritesExactlyTheHrefAndAClipboardAnotherProgramHoldsIsANoteNotACrash` passes. |
| WEB-01 | | Claude (2026-10-08) | auto PASS — human pending. web-links "Ctrl+click posts openLink with the mark's href…" and `LinkOpeningTests.AnOverlongUrlIsRefusedAndALongOneIsShownWhole` pass. |
| WEB-02 | | Claude (2026-10-08) | auto PASS — human pending. web-links "… a plain click in the editable view posts nothing" and "… in a read-only view a plain click posts the web link" pass. |
| WEB-03 | | Claude (2026-10-08) | auto PASS — human pending. web-links "a relative, file:, javascript: or mailto: link is refused…" and `LinkOpeningTests.EverythingElseIsRefused` pass. |
| WEB-04 | | Claude (2026-10-08) | auto PASS — human pending. `LinkOpeningTests.WebLinksAreAccepted` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-05 | | Claude (2026-10-08) | auto PASS — human pending. `LinkOpeningTests.EverythingElseIsRefused`, `PaddingCannotHideAHostOrAnAttachment` and `HostsThatCannotShowInPunycodeAreRefused` pass. Link replay not re-run (see WEB-06). |
| WEB-06 | | Claude (2026-10-08) | auto BLOCKED — human pending. This test's only automated part is the link replay, which runs the links.md addresses through `LinkOpening.TryValidate`. It needs a new .NET harness, which this run doesn't build. The plan last records it as confirmed on master a4577ae. |
| MENU-01 | | Claude (2026-10-08) | auto PASS — human pending. `MenuAccessKeysTests.OnlyAMenusOwnOpeningIsItsOwn` and `ANestedSubmenuOpeningReachesTheParentButIsNotItsOwn` pass. The second is in the nested class `MenuAccessKeysTests+OnARealMenu`. |
| SPL-01 | | Claude (2026-10-08) | auto PASS — human pending. `SpellChunkTests.Chunks_BreakAtALineBreak_PreferringABlankLine`, `Chunks_KeepALongLineWhole_UseAbout16KB_AndLeaveNoEmptyChunk` and `CheckInChunks_GivesTheRangesOfOneWholeTextCall` pass. |
| SPL-02 | | Claude (2026-10-08) | auto PASS — human pending. `SourceEditorTests.HitTestOverTextReturnsTheOffsetOfTheCharacterUnderThePoint`, `ARightClickOnASquiggledWordInThePaddedSourceViewFindsThatWord` and `APointInThePaddingOfAScrolledViewTakesTheNearestVisibleLine` pass. |
| PERF-01 | | Claude (2026-10-08) | auto PASS — human pending. Every test in load-state.test.mjs and parser-types.test.mjs passes, and so does marks "a keystroke keeps every ¶ node already drawn…". |
| PERF-02 | | Claude (2026-10-08) | auto PASS — human pending. `TimingLogTests.A_line_is_the_time_of_day_sequence_phase_and_whole_milliseconds_in_any_culture` passes. |
| SWT-01 | | Claude (2026-10-08) | auto PASS — human pending. `SwitchBusyTests.TheLightboxShowsOnlyOverAStillInstallingSourceViewNoOpenHasCovered` and `EditorScriptsTests.ASwitchsPaintWaitAsksForItsOwnLoadsPaintedAfterAFrame` pass. |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | Claude (2026-10-08) | auto PASS — human pending. `SwitchBusyTests.OnlyTheSwitchUnderWayOwnsTheIndicator` passes. |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | Claude (2026-10-08) | auto PASS — human pending. front-matter "front matter opens as no edit and saves byte for byte…" and "… its words are code to spell check" pass. |
| FM-02 | | Claude (2026-10-08) | auto PASS — human pending. Fixture check: front-matter.md (242 B), front-matter-blank-lines.md (77 B), front-matter-bom-crlf.md (103 B, BOM and CRLF kept) and front-matter-at-eof.md (72 B) are byte-identical after a no-edit save and stable on pass 2. Step 2 (`draft: true` → `draft: false`) changes only that line. Step 3 (`, edited` at the end of the `title:` line) changes only that line and adds a final newline (72 → 81 B), and a reopen and save changes nothing. The front-matter "opens as no edit and saves byte for byte…" test passes. |
| FM-03 | | Claude (2026-10-08) | auto PASS — human pending. front-matter "Enter and typing edit its text…" passes. |
| FM-04 | | Claude (2026-10-08) | auto PASS — human pending. front-matter "… input rules and the toolbar cannot make it another block…" passes. |
| FM-05 | | Claude (2026-10-08) | auto PASS — human pending. front-matter "its lines, and the lines of the blocks after it, are numbered and reached by Go to Line…" passes. |
| TBL-01 | | Claude (2026-10-08) | auto PASS — human pending. table-fidelity "…: byte-identical; edited, saved, reopened and saved again" (12 cases) pass. Fixture check: tables.md (1158 B) is byte-identical after a no-edit save, every table included, and stable on pass 2. |
| TBL-02 | | Claude (2026-10-08) | auto PASS — human pending. table-fidelity "aligned, a cell grows" and "Prettier, a cell grows past its width" pass. Fixture check: step 1 changes only the `apple` row. Step 2 widens that column in every row of **Prettier style** only, delimiter row included. Both are stable when reopened and saved. |
| TBL-03 | PASS | Claude (2026-10-08) | roundtrip InlineBreakSurvives "a cell holding only a break loads as an empty cell" passes. Fixture check: step 1 is byte-identical. Step 2 (`h2` → `h2X`) changes only that table's header row and its two `<br />` rows, to `\| h1 \| h2X \|`, `\| \| text \|` and `\| text \| \|`. A reopen and save changes nothing. |
| TBL-04 | | Claude (2026-10-08) | auto PASS — human pending. table-fidelity "a new table: aligned, columns at least 3 wide…" passes. |
| TBL-05 | PASS | Claude (2026-10-08) | table-fidelity "wide-cell repro: the save is the size of the file…" passes. Fixture check: large-600kb.md (generated, 619,574 B) is byte-identical after a no-edit save and stable on pass 2. |
| TBL-06 | PASS | Claude (2026-10-08) | Fixture check: step 1 leaves the table identical. Step 2 (`red` → `pink`) re-centres the header and the edited row: `\| Note   \|` becomes `\|  Note  \|`, and the cell saves as `\|  pink  \|`. The `fig` row is identical, and a reopen and save changes nothing. |
| TBL-07 | PASS | Claude (2026-10-08) | Fixture check: step 1 leaves both tables identical. In step 2, **No outer pipes** gains outer pipes (`\|a\|b\|`, `\|---\|---\|`, `\|1\|3\|`), and the edited **CJK** row `\| 林檎 \| 3  \|` saves as `\| 林檎 \| 4 \|`. A reopen and save changes nothing. |
| BR-01 | | Claude (2026-10-08) | auto PASS — human pending. roundtrip InlineBreakSurvives "an inline break renders as a line break" passes. |
| BR-02 | PASS | Claude (2026-10-08) | roundtrip InlineBreakSurvives "the line ending before an inline break is kept…" passes. Fixture check: br-forms.md (534 B) is byte-identical and stable on pass 2. With "Edited " typed at the first text, only that line differs. |
| BR-03 | PASS | Claude (2026-10-08) | roundtrip InlineBreakSurvives "guard: a whole-paragraph <br /> is still an empty line" passes. |
| LST-01 | PASS | Claude (2026-10-08) | roundtrip ListItemLeadingBlockSurvives (suite) passes. Fixture check: list-leading-blocks.md (530 B) is byte-identical after a no-edit save and stable on pass 2, so `- > quoted text` and the task checkboxes are kept. For information: with `X` typed at the end of the last task item, only that line changes, and the file still ends with one newline. |
| LST-02 | PASS | Claude (2026-10-08) | roundtrip ParagraphAfterNestedListKeepsItsBlankLine "inside a quote: the issue…", "outside a quote" and "inside a quote: ordered, deeper, loose…" pass. Fixture check: issue-11-list-paragraph.md (336 B) is byte-identical and stable on pass 2. |
| LST-03 | | Claude (2026-10-08) | auto PASS — human pending. roundtrip ParagraphAfterNestedListKeepsItsBlankLine "made in the editor outside a quote" passes. |
| OPN-01 | | Claude (2026-10-08) | auto PASS — human pending. `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` passes. |
| OPN-02 | | Claude (2026-10-08) | auto PASS — human pending. `OpenRoutingTests.A_window_has_no_document_only_when_nothing_is_in_it_or_on_its_way` passes. |
| OPN-03 | | Claude (2026-10-08) | auto PASS — human pending. `OpenRoutingTests.Only_dropped_documents_open_each_as_the_path_the_drop_carried_under_its_own_name` and file-drop "postWithFiles hands the host the dropped files…" pass. |
| OPN-04 | | Claude (2026-10-08) | auto PASS — human pending. `OpenRoutingTests.A_drop_starts_at_most_ten_instances_names_the_rest_and_a_failed_start_is_a_status_note` passes. |
| OPN-05 | | Claude (2026-10-08) | auto PASS — human pending. `DropRoutingTests.OtherAndUnreadableFilesAreRefused` and `DropRoutingTests.PicturesInsertInDropOrder` pass. |
| OPN-06 | | | |
| OPN-07 | | Claude (2026-10-08) | auto PASS — human pending. `OpenGuardTests.SecondAcquireSeesTheHolder` and `OpenRoutingTests.The_first_file_opens_here_only_when_the_window_has_no_document` pass. |
| OPN-08 | | | |
| OPN-09 | | | |
| OPN-10 | | Claude (2026-10-08) | auto PASS — human pending. `PickerParityTests.FileOpenOffersSaveAsEncryptedTypeSecondAndStillStartsOnMarkdown`, `EachSharedFilterOffersExactlyTheseTypes`, `TheBuiltInPickerOffersWindowsTypesInOrderWithTheSameDefault`, `TheListShowsMdencUnderTheTypesThatNameItAndUnderAllFiles` and `SecureUiTests.OnlyTheOpenFiltersMarkdownTypeIsOptIn` pass. |
| BIG-01 | | Claude (2026-10-08) | auto PASS — human pending. `LargeDocumentTests.Over_512_KB_of_UTF8_both_start_off_in_both_views_and_the_note_naming_the_menus_shows_once_per_document` passes. |
| BIG-02 | | Claude (2026-10-08) | auto PASS — human pending. `LargeDocumentTests.Exactly_512_KB_follows_the_saved_settings` and `Turning_one_on_is_the_documents_own_choice_and_sticks…` pass. |
| BIG-03 | | Claude (2026-10-08) | auto PASS — human pending. `LargeDocumentTests.Turning_one_on_is_the_documents_own_choice_and_sticks_and_a_small_document_follows_the_saved_settings_again` passes. |
| BIG-04 | PASS | Claude (2026-10-08) | `LargeDocumentTests.A_load_or_switch_over_5_seconds_turns_both_off_with_the_note` passes. |
| BIG-05 | | | |
| BIG-06 | | Claude (2026-10-08) | auto PASS — human pending. `LargeDocumentTests.Closing_forgets_the_document_so_the_no_document_screen_follows_the_saved_settings` passes. |
| BIG-07 | | Claude (2026-10-08) | auto PASS — human pending. `LargeDocumentTests.Keeping_the_document_under_a_new_name_keeps_its_choices`, `SecureUiTests.TheNameDecidesWhatASaveAsksAndThePasswordTheWindowKeeps` and `BackingOutOfThePasswordOrTheWarningWritesNothing` pass. |
| BIG-08 | | | |
| SRC-01 | | Claude (2026-10-08) | auto PASS — human pending. Fixture check: all 19 committed fixtures, front-matter-bom-crlf.md, large-600kb.md and a CRLF copy of source-keep-roundtrip.md are byte-identical after a no-edit save and stable on pass 2, and the save of each file that build 1282 also saved is byte-identical to build 1282's. That includes source-keep-roundtrip.md (1225 B), its CRLF copy (1281 B), list-leading-blocks.md (530 B), print-themes.md (499 B), space-marks.md (996 B) and theme-tester.md (6431 B), and the three fixtures new since build 1282: cursor-selection.md (602 B), link-underlines.md (426 B) and print-code.md (682 B). |
| SRC-02 | | Claude (2026-10-08) | auto PASS — human pending. Fixture check: with no edit, `MDM.getMarkdown` (what Ctrl+E shows) returns source-keep-roundtrip.md's text exactly, including `* star bullet one`, the setext underline and `~tilde~`. |
| SRC-03 | | Claude (2026-10-08) | auto PASS — human pending. Fixture check: ` Edited.` typed at the end of the last paragraph. The save is the original with only that line changed (L56; 1225 → 1233 B), and a reopen and save is stable. |
| SRC-04 | | Claude (2026-10-08) | auto PASS — human pending. Fixture check: `now` → `today` in "Bold around code". Only L10 differs, rewritten in the app's conventions: the bold is split around the code span. The lists, rules, reference definitions and HTML comment are identical, and a reopen and save is stable. |
| SRC-05 | | Claude (2026-10-08) | auto PASS — human pending. Fixture check: `New paragraph.` inserted after "Rule written with dashes:", and the "Rule written with stars:" paragraph deleted. The save is exactly the original with that paragraph and its blank line added and that one removed (1225 → 1215 B). Blank lines between untouched blocks are kept, and a reopen and save is stable. |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | | | |
| DLG-01 | | Claude (2026-10-08) | auto PASS — human pending. `PickerOutcomeTests.EveryExitCodeMeansWhatTheParentDoesWithIt` and `AChosenPathComesBackTrimmed` pass. |
| DLG-02 | | Claude (2026-10-08) | auto PASS — human pending. All 28 C# tests the plan names pass: 27 in `PickerCrashCluesTests` and `PickerChildTests.OnlyTheExactDevelopmentSwitchSimulatesACrash`. The log's new line saying when the built-in picker was switched on is checked by `PickerOfferTests.TheCrashLogSaysWhyAndWhenThePickerWasSwitchedOn`, which DLG-08 names, and it passes too. |
| DLG-03 | | Claude (2026-10-08) | auto PASS — human pending. All 7 C# tests the plan names pass, all in `PickerCrashCluesTests`: `ExplorerIsGivenTheFolderQuoted`, `TheGuideShipsSelfContainedAndFollowsDarkMode`, `TheGuideIsWrittenOnceAndRewrittenOnlyWhenItChanges`, `AnUnwritableLogsFolderFallsBackToCopyDetailsWithAMessage`, `CopyDetailsCopiesExactlyWhatTheLogHolds`, `WithoutALogTheCountLineSendsYouToCopyDetails` and `ALockedClipboardIsANoteNotACrash`. |
| DLG-04 | | Claude (2026-10-08) | auto PASS — human pending. All 17 C# tests the plan names pass: 14 in `DialogPlacementTests` and 3 in `WindowPlacementTests`. |
| DLG-05 | | Claude (2026-10-08) | auto PASS — human pending. All 21 C# tests the plan names pass: 9 in `PickerSortTests`, 8 in `FileTypeNamesTests`, 2 in `PickerRowsTests`, `PickerSettingTests.TheNoteSaysHowToSwitchBackOnlyWhileTheSettingIsOn` and `FilePickerModelTests.SortsFoldersFirstThenByName`. |
| DLG-06 | | Claude (2026-10-08) | auto PASS — human pending. All 26 C# tests the plan names pass: 24 in `PickerViewsTests` and 2 in `PickerRowsTests`. |
| DLG-07 | | Claude (2026-10-08) | auto PASS — human pending. All 20 C# tests the plan names pass, all in `QuickAccessTests`. |
| DLG-08 | | Claude (2026-10-08) | auto PASS — human pending. All 13 C# tests the plan names pass: 12 in `PickerOfferTests` and `PickerSettingTests.AnotherWindowsUnrelatedSaveKeepsThePickerSettingAsItIsOnDisk`. |

### Build 1827 (1.0.2+build.1827) — 2026-10-14

DLG-09 only: Paul's human result from 2026-10-14, and its automated half, run by Claude on 2026-10-14 on the same source. Build 1827 is master 1f49539, built locally as 1.0.2+build.1827 before the version became 1.0.3. It is 1.0.2 plus the one change in `CHANGELOG.md` `[1.0.3]`, to the built-in file picker's left pane (DLG-09), and v1.0.3 is the same code with the version, and the CHANGELOG it carries, moved to 1.0.3. No other result was recorded on this build. The automated half ran in `C:\code\MarkdownMidget\.claude\worktrees\agent-a62c39568ff2ddc91` with 1f49539 checked out; the local test build is numbered 1835.

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | | |
| LIN-02 | | | |
| LIN-03 | | | |
| LIN-04 | | | |
| LIN-05 | | | |
| LIN-06 | | | |
| LIN-07 | | | |
| VIEW-01 | | | |
| VIEW-02 | | | |
| VIEW-03 | | | |
| FND-01 | | | |
| FND-02 | | | |
| FND-03 | | | |
| FND-05 | | | |
| TIP-01 | | | |
| TIP-02 | | | |
| THM-01 | | | |
| THM-02 | | | |
| THM-03 | | | |
| THM-04 | | | |
| THM-05 | | | |
| THM-06 | | | |
| THM-07 | | | |
| PRN-01 | | | |
| PRN-02 | | | |
| MRK-01 | | | |
| MRK-02 | | | |
| ANC-01 | | | |
| ANC-02 | | | |
| ANC-03 | | | |
| ANC-04 | | | |
| LNK-01 | | | |
| LNK-02 | | | |
| LNK-03 | | | |
| LNK-04 | | | |
| LNK-05 | | | |
| LNK-06 | | | |
| LNK-07 | | | |
| WEB-01 | | | |
| WEB-02 | | | |
| WEB-03 | | | |
| WEB-04 | | | |
| WEB-05 | | | |
| WEB-06 | | | |
| MENU-01 | | | |
| SPL-01 | | | |
| SPL-02 | | | |
| PERF-01 | | | |
| PERF-02 | | | |
| SWT-01 | | | |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | | |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | | |
| FM-02 | | | |
| FM-03 | | | |
| FM-04 | | | |
| FM-05 | | | |
| TBL-01 | | | |
| TBL-02 | | | |
| TBL-03 | | | |
| TBL-04 | | | |
| TBL-05 | | | |
| TBL-06 | | | |
| TBL-07 | | | |
| BR-01 | | | |
| BR-02 | | | |
| BR-03 | | | |
| LST-01 | | | |
| LST-02 | | | |
| LST-03 | | | |
| OPN-01 | | | |
| OPN-02 | | | |
| OPN-03 | | | |
| OPN-04 | | | |
| OPN-05 | | | |
| OPN-06 | | | |
| OPN-07 | | | |
| OPN-08 | | | |
| OPN-09 | | | |
| OPN-10 | | | |
| BIG-01 | | | |
| BIG-02 | | | |
| BIG-03 | | | |
| BIG-04 | | | |
| BIG-05 | | | |
| BIG-06 | | | |
| BIG-07 | | | |
| BIG-08 | | | |
| SRC-01 | | | |
| SRC-02 | | | |
| SRC-03 | | | |
| SRC-04 | | | |
| SRC-05 | | | |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | | | |
| DLG-01 | | | |
| DLG-02 | | | |
| DLG-03 | | | |
| DLG-04 | | | |
| DLG-05 | | | |
| DLG-06 | | | |
| DLG-07 | | | |
| DLG-08 | | | |
| DLG-09 | PASS | Claude (2026-10-14); Paul (2026-10-14) | human PASS: Paul reports DLG-09 passed on build 1827 (source 1f49539, 1.0.2+build.1827). auto PASS. All 21 C# tests the plan names pass on source 1f49539: 20 in `PlacesPaneTests` and `ChromePaletteTests.EveryKeyTheWindowsUseIsInBothPalettes`. |

### Build 1914 (1.0.3+build.1914) — 2026-11-23

IMG-01 to IMG-08 only: Paul's human results, reported 2026-11-23. Build 1914 is master 3adc5b1, built locally as 1.0.3+build.1914: v1.0.3 plus Copy Picture, the one entry in `CHANGELOG.md` `[Unreleased]` at that commit. No other result was recorded on this build, and the automated halves were not run again for this entry.

| ID | Result | By | Note |
|---|---|---|---|
| IMG-01 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-01 passed on build 1914 (source 3adc5b1, 1.0.3+build.1914). |
| IMG-02 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-02 passed on build 1914. |
| IMG-03 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-03 passed on build 1914. |
| IMG-04 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-04 passed on build 1914. |
| IMG-05 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-05 passed on build 1914. |
| IMG-06 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-06 passed on build 1914. |
| IMG-07 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-07 passed on build 1914. |
| IMG-08 | PASS | Paul (2026-11-23) | human PASS: Paul reports IMG-08 passed on build 1914. |

### Build 1957 (1.0.3+build.1957) — 2026-12-08

SEL-01 to SEL-04 only: Paul's human results, reported 2026-12-08. Build 1957 is master 7736fdf, built locally as 1.0.3+build.1957: v1.0.3 plus Copy Picture and the view switch keeping the selection, the entries in `CHANGELOG.md` `[Unreleased]` at that commit. No other result was recorded on this build, and the automated halves were not run again for this entry.

| ID | Result | By | Note |
|---|---|---|---|
| SEL-01 | PASS | Paul (2026-12-08) | human PASS: Paul reports SEL-01 passed on build 1957 (source 7736fdf, 1.0.3+build.1957). |
| SEL-02 | PASS | Paul (2026-12-08) | human PASS: Paul reports SEL-02 passed on build 1957. |
| SEL-03 | PASS | Paul (2026-12-08) | human PASS: Paul reports SEL-03 passed on build 1957. |
| SEL-04 | PASS | Paul (2026-12-08) | human PASS: Paul reports SEL-04 passed on build 1957. |

### Build ___ (1.0.…+build.N) — date

| ID | Result | By | Note |
|---|---|---|---|
| LIN-01 | | | |
| LIN-02 | | | |
| LIN-03 | | | |
| LIN-04 | | | |
| LIN-05 | | | |
| LIN-06 | | | |
| LIN-07 | | | |
| VIEW-01 | | | |
| VIEW-02 | | | |
| VIEW-03 | | | |
| SEL-01 | | | |
| SEL-02 | | | |
| SEL-03 | | | |
| SEL-04 | | | |
| FND-01 | | | |
| FND-02 | | | |
| FND-03 | | | |
| FND-05 | | | |
| TIP-01 | | | |
| TIP-02 | | | |
| THM-01 | | | |
| THM-02 | | | |
| THM-03 | | | |
| THM-04 | | | |
| THM-05 | | | |
| THM-06 | | | |
| THM-07 | | | |
| PRN-01 | | | |
| PRN-02 | | | |
| MRK-01 | | | |
| MRK-02 | | | |
| ANC-01 | | | |
| ANC-02 | | | |
| ANC-03 | | | |
| ANC-04 | | | |
| LNK-01 | | | |
| LNK-02 | | | |
| LNK-03 | | | |
| LNK-04 | | | |
| LNK-05 | | | |
| LNK-06 | | | |
| LNK-07 | | | |
| IMG-01 | | | |
| IMG-02 | | | |
| IMG-03 | | | |
| IMG-04 | | | |
| IMG-05 | | | |
| IMG-06 | | | |
| IMG-07 | | | |
| IMG-08 | | | |
| WEB-01 | | | |
| WEB-02 | | | |
| WEB-03 | | | |
| WEB-04 | | | |
| WEB-05 | | | |
| WEB-06 | | | |
| MENU-01 | | | |
| SPL-01 | | | |
| SPL-02 | | | |
| IGN-01 | | | |
| IGN-02 | | | |
| IGN-03 | | | |
| PERF-01 | | | |
| PERF-02 | | | |
| SWT-01 | | | |
| SWT-02 | | | |
| SWT-03 | | | |
| SWT-04 | | | |
| SWT-05 | | | |
| SWT-06 | | | |
| SWT-07 | | | |
| FM-01 | | | |
| FM-02 | | | |
| FM-03 | | | |
| FM-04 | | | |
| FM-05 | | | |
| TBL-01 | | | |
| TBL-02 | | | |
| TBL-03 | | | |
| TBL-04 | | | |
| TBL-05 | | | |
| TBL-06 | | | |
| TBL-07 | | | |
| BR-01 | | | |
| BR-02 | | | |
| BR-03 | | | |
| LST-01 | | | |
| LST-02 | | | |
| LST-03 | | | |
| OPN-01 | | | |
| OPN-02 | | | |
| OPN-03 | | | |
| OPN-04 | | | |
| OPN-05 | | | |
| OPN-06 | | | |
| OPN-07 | | | |
| OPN-08 | | | |
| OPN-09 | | | |
| OPN-10 | | | |
| BIG-01 | | | |
| BIG-02 | | | |
| BIG-03 | | | |
| BIG-04 | | | |
| BIG-05 | | | |
| BIG-06 | | | |
| BIG-07 | | | |
| BIG-08 | | | |
| SRC-01 | | | |
| SRC-02 | | | |
| SRC-03 | | | |
| SRC-04 | | | |
| SRC-05 | | | |
| SRC-06 | | | |
| SRC-07 | | | |
| SRC-08 | | | |
| INST-01 | | | |
| INST-02 | | | |
| INST-03 | | | |
| DLG-01 | | | |
| DLG-02 | | | |
| DLG-03 | | | |
| DLG-04 | | | |
| DLG-05 | | | |
| DLG-06 | | | |
| DLG-07 | | | |
| DLG-08 | | | |
| DLG-09 | | | |

## 5. Known limitations not being fixed for 1.0

- An inline raw-HTML `<a>` isn't clickable and has no Copy Link (`links.md` case 66).
- Copy Link and Ctrl+click aren't available in the Markdown source view.
- Email (`mailto:`) and file links never open. Copy them instead.
- A table with no outer pipes gains them once that table is edited in the formatted view.
- A CJK table is tidied once that table is edited.
- A table whose pipes don't line up byte for byte (for example because a tool counted `\|` as one character) is saved unaligned once that table is edited; one that lines up byte for byte, as in `tables.md`, keeps its padding.
- A repeated word that straddles two spell-check chunks (about 16 KB each) isn't flagged.
- A list directly after another list, whose item starts with a rule (`- a` then `+ ***`), saves as `* ***`, which reads as a rule.
- A list item that starts with a block (a quote, fence or table) has no margin line number.
- A file that ends at front matter's closing `---` gains a final newline once its front matter is edited.
- Formatted → Source has no busy box. It measured 50–600 ms.
- The opening card can't draw over the formatted view, so there its phases go to the status bar.
- Candidate, not yet decided: a centred table column written left-justified has its cells re-centred once that table is edited in the formatted view. TBL-06 step 2 checks this behaviour.
- A save through the formatted view writes only the top-level blocks you edited in Markdown Midget's conventions, apart from the cases listed in Help, *Markdown conventions*.
