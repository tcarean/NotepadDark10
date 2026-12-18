# NotepadDark10

One paragraph, written by the owner: what NotepadDark10 does, who uses it, what it is not. Not
written yet: for now NotepadDark10 is a completely empty console application on .NET 8; it writes
nothing and exits with code 0 (R-001, ADR 0038).

## Commands

- Gate (what pre-commit, pre-merge-commit and the Claude commit hook run):
  `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1`. The tests of the
  scripts (`Category=Process`, minutes) run in it only when `scripts/` or
  `tests/NotepadDark10.ProcessTests/` differ from `main`, when git cannot tell (as before the first
  commit, with no `main` to compare with), with `CI=true`, or with `-All`; the line
  `process tests:` says which (ADR 0037).
- Fast loop, no tests: `... scripts/verify.ps1 -SkipTests`
- Build: `dotnet build NotepadDark10.sln -c Release --nologo`
- Test: `dotnet test NotepadDark10.sln -c Release --nologo` (every test; without the process tests:
  `--filter "Category!=Process"`)
- One test: `dotnet test NotepadDark10.sln --filter "FullyQualifiedName~R001"`
- Format: `dotnet format NotepadDark10.sln` (check only: `--verify-no-changes`)
- Run: `dotnet run --project src/NotepadDark10.Cli -- <arguments>`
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

- `src/NotepadDark10.Core` - all logic. No Console, no UI, no entry point. This is a compile
  boundary, keep it one. No code yet.
- `src/NotepadDark10.Cli` - thin entry point, binary `notepaddark10`. `Program.Run(args, stdout, stderr)`
  is what tests drive.
- `tests/NotepadDark10.Tests` - black-box acceptance (`AcceptanceTests`), repository rules
  (`RepoInvariantTests`); unit tests of Core join it with the first logic.
- `tests/NotepadDark10.ProcessTests` - the tests of `scripts/`: they run the real scripts and git in
  throwaway folders under `%TEMP%` and reference no project (ADR 0037).
- `tests/testdata/` - fixtures in repo, `manifest.json` with hashes; large files outside, see its
  README. Empty for now.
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

## Read before touching

- `docs/design/README.md` lists the areas that have a design note. Read the note before editing
  that area (the rule "Design notes").
- A script or a hook: its header, which says what it does and who calls it, and its tests in
  `tests/NotepadDark10.ProcessTests/` (the rule "Process files", ADR 0037).

## Style

- `.editorconfig` and the analyzers enforce style at build time; do not restate style here.
- Nullable enabled, warnings are errors, `AnalysisLevel` latest-recommended. Fix, do not suppress,
  unless the suppression carries a comment with the reason.
