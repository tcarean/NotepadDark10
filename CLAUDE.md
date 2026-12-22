# NotepadDark10

One paragraph, written by the owner: what NotepadDark10 does, who uses it, what it is not. Not
written yet: for now NotepadDark10 is a WPF application on .NET 10 that shows one window, titled
`Untitled - Notepad Dark for Windows 10`, with Notepad's menus and status bar, whose text area
edits an untitled text (ADR 0041); the plan `docs/plans/2026-12-18-notepad-dark-00-overview.md`
builds the rest, one stage per task (ADR 0044).

## Commands

- Gate (what pre-commit, pre-merge-commit and the Claude commit hook run):
  `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1`. The tests of the
  scripts (`Category=Process`, minutes) run in it only when `scripts/` or
  `tests/NotepadDark10.ProcessTests/` differ from `main`, when git cannot tell (as before the first
  commit, with no `main` to compare with), with `CI=true`, or with `-All`; the line
  `process tests:` says which (ADR 0037).
- Fast loop, no tests: `... scripts/verify.ps1 -SkipTests`
- Build: `dotnet build NotepadDark10.sln -c Release --nologo`
- Test: `dotnet test NotepadDark10.sln -c Release --nologo` (every test, those outside the gate
  included, so the desktop tests below too: say so before running it; the gate leaves out the
  categories `process.json`'s `testFilter` names, and the process tests as above)
- The tests that start the program on the desktop, outside the gate (they take the keyboard
  and the mouse: say so before running them):
  `dotnet test NotepadDark10.sln -c Release --nologo --filter "Category=Desktop"`
- One test: `dotnet test NotepadDark10.sln --filter "FullyQualifiedName~R004&Category!=Desktop"`
  (without `&Category!=Desktop` it also starts that requirement's desktop tests)
- Format: `dotnet format NotepadDark10.sln` (check only: `--verify-no-changes`)
- Run: `dotnet run --project src/NotepadDark10.App`
- Test data hashes after an intentional fixture change: `scripts/check-testdata.ps1 -Update`
- Design notes a branch touched (the index and Covers paths are a gate step):
  `scripts/check-design.ps1 -Since main`
- Mutation score of Core (minutes, not in the gate): `scripts/mutate.ps1 [-Mutate "**/File.cs"] [-BreakAt 80]`
- Release (verify with every test, version, CHANGELOG, publish, `release.json`; a zip only when
  `process.json` sets `release.zip`, which it does not; no commit, no tag):
  `scripts/release.ps1 -Version X.Y.Z [-WhatIf]`; the publish alone again: `-PublishOnly`
- Git hooks, once in every clone (sets `core.hooksPath` to `scripts/hooks`):
  `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/install-hooks.ps1`

## Layout

- `src/NotepadDark10.Core` - all logic, `net10.0`. No Console, no UI, no entry point. This is a
  compile boundary, keep it one. Every text the program shows is a member of `Core.Shell.Strings`.
- `src/NotepadDark10.App` - the WPF application, `NotepadDark10.exe`, `net10.0-windows`, x64: the
  windows, controls and templates, the interop, the services Core asks for. It shows what Core
  decides (ADR 0044).
- `tests/NotepadDark10.Tests` - Core's unit tests, the acceptance tests named after the
  requirements, which drive Core's models, and the repository rules (`RepoInvariantTests`,
  `LicenceNoticeTests`).
- `tests/NotepadDark10.UiTests` - the tests that need WPF: in-process ones on one STA thread, in
  the gate; `Category=Desktop`, `Validation`, `Assets` and `Installer` outside it
  (`docs/design/ui-tests.md`).
- `tests/NotepadDark10.ProcessTests` - the tests of `scripts/`: they run the real scripts and git in
  throwaway folders under `%TEMP%` and reference no project (ADR 0037).
- `tests/testdata/` - fixtures in repo, `manifest.json` with hashes; large files outside, see its
  README. For now the Notepad reference measured in stage 01 of the plan.
- `docs/requirements.md` - the behaviour, with IDs. Source of truth. Code follows it, not the reverse.
- `docs/notepad-reference.md` - Windows 10 Notepad as measured: what "as Notepad" means in the
  requirements, and the facts still to measure (ADR 0042).
- `docs/decisions/` - ADRs, one sequence. Why things are the way they are, and what was rejected.
- `docs/validation.md` + `validation.json` - acceptance figures; none yet.
- `docs/plans/` - approved plans, one per task. `docs/design/` - per-area notes, read on demand.
- `process.json` - what the scripts, skills and agent need to know about this project: the
  solution, the code and test folders, the test data, the release, the process tests
  (`scripts/process-config.ps1` describes every key).
- The process: `scripts/` (the git hooks in `scripts/hooks/` included), `.claude/skills/`,
  `.claude/agents/`, `.claude/rules/process.md` (the process rules, loaded with this file) and
  the process keys of `.claude/settings.json` (the rule "Process files").
- `README.md` - the user documentation, and how the process works.

## Rules

The process rules are in `.claude/rules/process.md`, loaded with this file. These are NotepadDark10's
own:

- **Core has no UI.** `NotepadDark10.Core` never references Console, WPF, file dialogs or anything with
  a UI (ADR 0002).
- **Licence notice.** Every `.cs` and `.xaml` file under `src/` and `tests/` starts with the
  licence notice, as the existing files do; `LicenceNoticeTests` checks it (ADR 0043).

## Read before touching

- `docs/design/README.md` lists the areas that have a design note. Read the note before editing
  that area (the rule "Design notes").
- A script or a hook: its header, which says what it does and who calls it, and its tests in
  `tests/NotepadDark10.ProcessTests/` (the rule "Process files", ADR 0037).

## Style

- `.editorconfig` and the analyzers enforce style at build time; do not restate style here.
- Nullable enabled, warnings are errors, `AnalysisLevel` latest-recommended. Fix, do not suppress,
  unless the suppression carries a comment with the reason.
