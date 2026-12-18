# 2026-12-18 Notepad Dark, stage 23: acceptance

Branch: `chore/Accept-Notepad-Dark`. Needs: 22. Closes: R-071.
Read first: `docs/requirements.md` whole; the Progress table and the owner's table of the
overview; `docs/validation.md`; `README.md`; `CLAUDE.md`.

## Goal

Everything the specification asks for is shown to hold, in one report, and the repository is
ready for the owner's first release. Nothing new is built; what fails here is fixed here only
when it is small, and otherwise becomes a `fix/` task of its own, listed for the owner.

## Steps

1. **Privacy** (R-071). `Category=Desktop` test `R071_ASessionMakesNoConnection`: the program
   opens `list.txt`, edits, finds, prints to the XPS or PDF printer and saves, while the test
   reads the process's TCP and UDP endpoints (`GetExtendedTcpTable`, `GetExtendedUdpTable`)
   every 50 ms; none ever appears. With stage 07's two tests (no network assembly referenced;
   no address in the sources but the two allowed), R-071 is `implemented`.
2. **Requirements.** For every row of `docs/requirements.md`: its status, the tests that carry
   its ID and where they run (gate, Desktop, Validation, Installer). A row still `accepted`
   is either closed here, or listed with what it waits for. A "(to measure)" left anywhere is
   a finding.
3. **Every test, once more**, each run pasted: `scripts/verify.ps1 -All`;
   `--filter "Category=Desktop"`; `--filter "Category=Validation"` (`/validate`), the cold
   cases after the owner's restart; `--filter "Category=Installer"` in the virtual machine.
4. **Notepad, side by side.** One pass through every menu item, key and dialog of the
   reference against the program in Light, at 100 %: a table of what differs. Each row is in
   ADR 0042's list, or is a bug for a `fix/` task, or goes to the owner as a departure to
   accept (a new ADR; ADR 0042 changes only as ADR 0024 allows).
5. **The tests' strength.** `/mutate` on Core; the score and the survivors reported, the
   proposed tests added when the owner says so.
6. **The documentation.** `/docs-health`. `README.md` as the user's documentation: what the
   program is, installing, the themes, large files and their limits, the settings file, the
   command line, what differs from Notepad. `CLAUDE.md`: commands and layout as they are now;
   a proposal for its first paragraph, which is the owner's to write. Every design note read
   against its code (`scripts/check-design.ps1`). `docs/notepad-reference.md`: "To measure"
   empty or gone.
7. **The release, rehearsed.** `CHANGELOG.md` read through as a user would.
   `scripts/release.ps1 -Version <next> -WhatIf` on a clean `main` after the merge is the
   owner's; here, `-PublishOnly` in the worktree and the setup installed once more in the
   machine. Say that the work warrants a version (the rule "Version and year are the owner's")
   and which the CHANGELOG suggests; do not bump it.
8. The overview's "What deviated": one paragraph per stage that deviated, from the stage
   files, and what the plan would do differently.

## Verification

- The report holds: the table of step 2 with no row open, or each open row with its reason;
  the four pasted runs of step 3; the table of step 4; the list of `fix/` tasks proposed.
- The gate green on the branch.
- R-071 set to `implemented`.

## What deviated

(filled at wrap-up)
