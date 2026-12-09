# Carried review findings

Findings a review batch filed instead of spending a round on them, under the `review-budget` skill (this repo's phase is
public). Each row is fixed or deleted in the first commit of the next batch that touches its file. It is not a backlog:
work that needs a design of its own is an issue. Only Paul deletes a Minor; an agent may delete a Nit.

| ID | Date | Batch | Severity | File:line | Sentence | Who hits it | Status |
|---|---|---|---|---|---|---|---|
| C1 | 2026-11-23 | View-switch selection, 3adc5b1..7736fdf | Minor (test or prose) | `editor-src/test/line-align.test.mjs:111` | "a long line stays linear" times two sizes on the wall clock, and its ratio reached 7.11 against a limit of 8 with every core busy; fix: compare 64 KB with 1 MB and assert under 64. | A developer running `npm test` on a loaded machine sees a false failure. | Open |
| C2 | 2026-11-23 | View-switch selection, 3adc5b1..7736fdf | Nit | `editor-src/src/line-align.js:70` | `close()` rescans to the line's end for each `](` on a line with thousands that never close: 80 KB of such artificial text takes 7 s. | No one with real text; only a line built for it. | Open |
| C3 | 2026-11-23 | View-switch selection, 3adc5b1..7736fdf | Nit | `editor-src/test/line-align.test.mjs` | Nothing pins that a code span closes only on a backtick run of the same length. | No one today: the code is right, and a later change could break it unnoticed. | Open |
