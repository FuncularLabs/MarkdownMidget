# Notes for agents

- Read `CONVENTIONS.md` before writing code: it has the glossary, the house rules and the test rules that no tool checks.
- Analyzer settings: `Directory.Build.props` turns the .NET analyzers on, and `.editorconfig` sets the severities. Fix a warning; don't
  suppress it. A suppression that is truly needed is a scoped `#pragma warning disable`/`restore` with a reason.
- Carried review findings: `docs/CARRIED.md`.
- Every change goes on a feature branch and reaches `master` by a pull request.
- Verify, from the repo root:
  - `cd editor-src && npm ci && npm run build && npm test`
  - `dotnet build MarkdownMidget.slnx -c Release`
  - `dotnet test tests/MarkdownMidget.Tests/MarkdownMidget.Tests.csproj -c Release`. The tests target .NET 10; on a machine with
    only a newer runtime, add `-e DOTNET_ROLL_FORWARD=Major`.
