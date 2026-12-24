# Conventions

This file holds only the rules a tool cannot check. The analyzers and their severities live in `Directory.Build.props` and
`.editorconfig`.

## Glossary: one term for each concept

| Term | Means | Don't say |
|---|---|---|
| formatted view | The WYSIWYG Milkdown surface in WebView2. | rich view, preview, WYSIWYG mode |
| source view | The AvalonEdit markdown text editor (Ctrl+E). | raw view, text mode, markdown view |
| view switch | Moving between the formatted view and the source view. | toggle, mode change |
| ignore comment | A `<!-- cspell:ignore word ... -->` comment that keeps words to ignore in the document. | spell directive, ignore list |
| theme | A CSS file, built-in or custom, that styles the formatted view and sets the source view's palette. | skin, style sheet |
| carried finding | A review finding filed as a row in `docs/CARRIED.md` instead of spending a review round on it. | backlog item, TODO |

## Markdown Midget specifics

- **The editor bundle.** `editor-src/` is built by `npm run build` into `src/MarkdownMidget/wwwroot/editor.bundle.{js,css}`. The app
  embeds those files as resources. The bundle is tracked in git, so commit a rebuilt bundle only when the change means to ship it.
- **Round-trip fidelity.** Opening and saving a document with no edits writes back the same bytes. Blocks that an edit in the formatted
  view changed are saved in the pinned serialiser forms in `editor-src/src/conventions.js`. Each form is pinned by a test in
  `editor-src/test/roundtrip.test.mjs`. If you change a form, change its pin in the same commit, on purpose.
- **Reading markdown structure in C#.** Reuse an existing reader rather than writing another regex.
  - `Source/SpaceMarks.cs` tracks block quotes, list items, fences and HTML blocks.
  - `Spelling/MarkdownCodeRanges.cs` finds fenced and inline code only. It does not see fences inside quotes or lists, or indented code.
  - Pick the one whose blind spots your feature can live with, and say which in a comment.
- **Atomic writes.** A store file is written to `"{target}.{ProcessId}.tmp"` and then moved over the target with
  `File.Move(tmp, target, overwrite: true)`. `Backup/BackupStore.cs` and `Spelling/SpellService.cs` are examples. New stores follow the
  same pattern.
- **Branches.** Every change goes on a feature branch and reaches `master` by a pull request. Never commit directly to `master`.
- **`docs/CARRIED.md`.**
  - A finding a review batch files instead of fixing gets a row there.
  - The first commit of the next batch that touches the row's file fixes or deletes the row.
  - It is not a backlog: work that needs its own design is an issue.
  - Only Paul deletes a Minor.
- **`build/LocalBuildNumber.targets`.** It writes the local build counter, which lives under the repository's git directory or in
  `.local-build-number*`. Never commit anything it writes.

## Tests

- **No upper bounds on wall-clock time.** Don't assert that something finishes within N ms; a loaded machine fails it. Count the
  operations instead, and count the operation the fix changed, not a proxy for it (carried findings C1 and C12). A lower bound that holds
  under load, such as "waited at least the grace period", is fine.
- **No fixed sleeps to let things settle.** Wait on the event or condition, with a bounded timeout.
- **Windows.** A test that needs a real WPF window uses `OffscreenWindow.Create`. A test that needs keyboard focus is a
  `[TakesFocusFact]`, which runs only on CI or with `MDM_TESTS_MAY_TAKE_FOCUS=1`. A class that shows windows joins `WpfStaCollection`.
- **The machine.** Tests never write the registry, `%LocalAppData%\MarkdownMidget` or the real install folder. Use the fakes
  (`RegistrationService.IRegistryValues`) and temp directories.

## Libraries

Paul's standing preference (2026-12-16) is the official Microsoft .NET libraries: YARP, HybridCache, Microsoft.FeatureManagement,
System.Threading.RateLimiting, Microsoft.IO.RecyclableMemoryStream, the ModelContextProtocol C# SDK, Kiota, Garnet, System.CommandLine
and Microsoft.Extensions.ServiceDiscovery.

- It applies to **touched code only**, when you add a dependency or rewrite the code that uses one.
- No standalone audit, and no swapping a library that works.
