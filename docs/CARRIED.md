# Carried review findings

Findings a review batch filed instead of spending a round on them, under the `review-budget` skill (this repo's phase is
public). Each row is fixed or deleted in the first commit of the next batch that touches its file. It is not a backlog:
work that needs a design of its own is an issue. Only Paul deletes a Minor; an agent may delete a Nit.

| ID | Date | Batch | Severity | File:line | Sentence | Who hits it | Status |
|---|---|---|---|---|---|---|---|
| C1 | 2026-11-23 | View-switch selection, 3adc5b1..7736fdf | Minor (test or prose) | `editor-src/test/line-align.test.mjs:111` | "a long line stays linear" times two sizes on the wall clock, and its ratio reached 7.11 against a limit of 8 with every core busy; fix: compare 64 KB with 1 MB and assert under 64. | A developer running `npm test` on a loaded machine sees a false failure. | Closed (d82d48d) |
| C2 | 2026-11-23 | View-switch selection, 3adc5b1..7736fdf | Nit | `editor-src/src/line-align.js:70` | `close()` rescans to the line's end for each `](` on a line with thousands that never close: 80 KB of such artificial text takes 7 s. | No one with real text; only a line built for it. | Closed (d82d48d) |
| C3 | 2026-11-23 | View-switch selection, 3adc5b1..7736fdf | Nit | `editor-src/test/line-align.test.mjs` | Nothing pins that a code span closes only on a backtick run of the same length. | No one today: the code is right, and a later change could break it unnoticed. | Closed (d82d48d) |
| C4 | 2026-12-08 | Ignore in This Document, 7736fdf..21bc352 | Nit | `src/MarkdownMidget/MainWindow.Spell.cs:502-508` | An Ignore in This Document chosen in the first moment of a view switch is dropped, because the view the menu was built in has gone. | Someone who picks the item as the view switches: the word stays flagged, and choosing it again works. | Open (below) |
| C5 | 2026-12-08 | Ignore in This Document, 7736fdf..21bc352 | Nit | `src/MarkdownMidget/Spelling/IgnoreComments.cs:21` | The views read differently for a multi-line comment in a quote with the prefix on a `> ` continuation line, for `\<!--`, for a multi-paragraph comment in a list or quote, and for comments inside indented code, front matter, or fences inside quotes or lists, which only the source view reads. | Someone with such a comment: its words are ignored in one view and flagged in the other. | Open (below) |
| C6 | 2026-12-08 | Ignore in This Document, 7736fdf..21bc352 | Nit | `editor-src/src/spell-ignore.js:18` | No test pins `closeHistory` on the append path, where a new comment is added at the end. | No one today: the code is right, and a later change could merge the edit into the typing before it unnoticed. | Closed (8c2c5dc) |
| C7 | 2026-12-08 | Ignore in This Document, 7736fdf..21bc352 | Nit | `src/MarkdownMidget/Spelling/IgnoreComments.cs:60`, `src/MarkdownMidget/MainWindow.Spell.cs:506` | A document ending in an unclosed comment takes the new comment into it, and a parse failure of the editor's comment list is swallowed; both judged harmless. | Someone whose document ends in an unclosed comment: the word stays flagged until a second Ignore. | Unclosed comment: Closed (9394a5b). Parse failure: Open (below) |
| C8 | 2026-12-08 | Ignore in This Document, 7736fdf..21bc352 | Nit | `src/MarkdownMidget/MainWindow.Spell.cs:476-478` | The item is greyed out with no reason given for a word that can't be written, one holding a comma or `>`. | Someone right-clicking such a word: the tooltip doesn't say why the item is greyed out. | Closed (9394a5b) |
| C9 | 2026-12-08 | Ignore in This Document, 7736fdf..60bd3ec | Nit | `src/MarkdownMidget/Spelling/IgnoreComments.cs:65` | When the last `cspell:ignore` comment is inline or indented, the formatted view adds the word to it and the source view adds a second comment at the end; both are valid and nothing is lost. | Someone who ignores words from both views: the words end up in two comments. | Open (below) |
| C10 | 2026-12-08 | Ignore in This Document, 60bd3ec..01b9f88 | Nit | `src/MarkdownMidget/Spelling/IgnoreComments.cs:68` | When the source text ends in a fence that isn't closed, the item stays enabled and does nothing, with no status message; HELP and the CHANGELOG say so. | Someone right-clicking a word while an unfinished code block ends the document in the source view: the word stays flagged until the block is closed, or they use the formatted view. | Closed (9394a5b) |
| C11 | 2026-12-08 | Ignore in This Document, 60bd3ec..01b9f88 | Nit | `src/MarkdownMidget/Spelling/IgnoreComments.cs:68`, `src/MarkdownMidget/Spelling/MarkdownCodeRanges.cs:17-26` | Three documents that do not end inside an open block still get no edit in the source view: a `~~~` fence closed by `~~~~`, a line starting with triple-backtick inline code followed later by a bare fence, and front matter with a line starting with three backticks. | Someone with one of those rare documents: the word stays flagged in the source view; the formatted view works. | Closed (9394a5b) |
| C12 | 2026-12-09 | 1.1.1 cleanup, 285ccc7..5bc4f00 | Minor (test or prose) | `editor-src/test/line-align.test.mjs:131-135` | The C1 test counts only `RegExp.prototype.exec`, so reintroducing N2's `lastIndexOf('![')` per `](`, or a slow loop in `greedy()`'s dead-range walk, leaves it green, though its comment says it covers N2. | A developer who reintroduces the quadratic scan gets green tests. | Open |
| C13 | 2026-12-09 | 1.1.1 cleanup, 285ccc7..5bc4f00 | Nit | `src/MarkdownMidget/Spelling/IgnoreComments.cs:74`, `:87` | A `<!--` left open inside a list item, quote or `<div>`, with text after it, now gets no edit, and the status note wrongly says the document ends inside it. | Someone with such an unclosed comment: the word stays flagged and the note misleads. | Open |
| C14 | 2026-12-09 | 1.1.1 cleanup, 285ccc7..5bc4f00 | Nit | `src/MarkdownMidget/Spelling/MarkdownCodeRanges.cs:27-39` | A document that starts with a `---` rule and has another `---` later is read as front matter, so a code block between them is spell-checked as prose in the source view. | Someone whose document starts with a rule: words in that code block are flagged in the source view. | Open |
| C15 | 2026-12-09 | 1.1.1 cleanup, 285ccc7..5bc4f00 (older code) | Nit | `editor-src/src/spell-extract.js:7` | With Skip Spell Check in Code on, the source view still spell-checks YAML front matter, which the formatted view skips. | Someone with front matter: its words are flagged in the source view only. | Open |

## Still open after 1.1.1

**C4.** Acting in whichever view is showing when the click lands would not be enough: a click in the middle of a switch can arrive
while the text is moving between the views, when an edit in either one can be overwritten. Doing it safely means holding the click
until the switch has finished, which is new machinery for a Nit, and no test can drive a context menu across a view switch without a
real window. Choosing the item again works.

**C5.** Reading those comments the same way in both views needs the source view to read block structure (quotes, lists, indented
code, front matter) the way the editor does: a Markdown block parser in C#, which is a design of its own and not a fix. 1.1.1 does
stop front matter from opening a code block in the source view (C11).

**C7.** The unclosed-comment half is closed. Still open: a parse failure of the editor's comment list
(`JsonSerializer.Deserialize` in `MainWindow.Spell.cs:516`) is swallowed inside the fire-and-forget `IgnoreInDocumentAsync`.

**C9.** The source view adds a word only to a comment that starts a line, because its code ranges can't tell a comment inside a
quote, list or indented code from one in the text, and the formatted view's list of comments doesn't say where each one sits. Making
the two agree needs the parser C5 needs, or a change to what the editor hands the host. Nothing is lost: the words land in two comments.
