# Turn the kit copy into NotepadDark10

Approved by the owner on 2026-11-11. The work is done in place, with no branch (answer B4).

## Context

`D:\Tudor\CSharpCode\NotepadDark10` holds a copy of ClaudeCodeStarterKit: `kit.json` says
`"kit": "."` (the folder *is* the kit), the `Starter` sample (Core + Cli + Tests), the kit's 36
ADRs, `GHID.md`, `monorepo/`, the kit's 18 plans and changelog, a Romanian README. `git init` is
done, no commit yet, no hooks installed. The owner wants NotepadDark10: a completely empty console
application for now, every mechanism and gate of the kit working, no reference to "kit"; from
now on the folder is an application.

The same job was done on 2026-11-10 for MindfulnessReminder (MR), plan
`docs/plans/2026-11-10-absorb-the-kit-into-the-project.md` there, approved by the owner with
answers A1 to A5, reviewed twice and merged into MR's `main` on 2026-11-11 (merge `51204bb`).
This copy's `scripts/`, `.claude/skills/`, `.claude/agents/` and `.claude/rules/` are
byte-identical with MR's copies before that work (`1330a04`; only `rename.ps1` differs). So
this plan reuses MR's end state, read from git (`git show 51204bb:<path>`), adapted to NotepadDark10.
What differs here: no project ADRs (the kit's 0001-0036 are already one sequence, nothing is
renumbered), the kit's tests of the scripts are already here (in `Starter.Tests`, beside the
sample), and the sample's code goes while its layout stays.

## The owner's answers (2026-11-11, do not ask again)

| # | Question | Answer |
| --- | --- | --- |
| B1 | Target framework | **.NET 8**, knowing its support ended on 2026-11-10: `net8.0` |
| B2 | CI | **None for now**: `bitbucket-pipelines.yml` is deleted, no GitHub workflow is added |
| B3 | Approach | **MR's decisions, and the bodies of the 36 old ADRs rewritten** so "kit" leaves them too, accepting that this rewrites accepted records once |
| B4 | Workflow | **In place, one commit at the end**: no base commit, no branch, no commit by the assistant; the owner makes the first commit, of the finished NotepadDark10 |
| B5 | The application | **A completely empty console application for now**, not WPF (the owner changed this on 2026-11-11) |

Assumptions stated, not asked:
- The SDK stays `9.0.318` `latestPatch` in `global.json`, as in the kit and in MR (no SDK 8 is
  installed; SDK 9 builds `net8.0`).
- "Completely empty" keeps the kit's layout: an empty `NotepadDark10.Core` (the compile boundary of
  ADR 0002, Stryker's target) and a `NotepadDark10.Cli` whose `Program.Run` does nothing.
- B2 stands. B2 was asked with WPF in view, which only a Windows runner builds; a console app
  also builds on Linux, where the kit's `bitbucket-pipelines.yml` ran the gate under `pwsh`.
  Adding a CI later is a task of its own; ADR 0038 says what it takes.

## Facts measured (2026-11-10, re-checked 2026-11-11; do not re-derive)

- NotepadDark10: unchanged since 2026-11-10; no commit, no `core.hooksPath`, one worktree.
- Tools: SDKs 9.0.320 and 10.0.403; runtimes `NETCore.App` 8.0.33 and 9.0.22; Windows
  PowerShell 5.1, no `pwsh`; git 2.55.
- `D:\Tudor` is synced by Google Drive for desktop: its upload folder `D:\Tudor\.tmp.driveupload`
  holds hard links to 353 of NotepadDark10's files. A file may be locked for a moment during an
  upload.
- The README names `.github/workflows/ci.yml`, which this copy lacks, so
  `KitGuideAndReadme_NameOnlyPathsThatExist` should be red today (to confirm in step 0).
- The 36 records: 2059 lines; the word "kit" about 250 times in 31 of them, most in 0025 (40),
  0017 (28), 0028 (26), 0018 (20), 0035 (15), 0030 (12), 0015 (11); four file names carry it
  (0006, 0017, 0018, 0025). Also: FlatCheck 32, monorepo 26, photo 24, GHID 14, Starter 8.
- MR at `51204bb`: `tests/MindfulnessReminder.ProcessTests/` holds ten test files and its
  csproj, 112 tests, written under MR's settings (its analyzers are off, NotepadDark10's are on). The
  second review added a release named after the repository folder (`Get-ProjectName`), the
  newer of the merge bases with `main` and `origin/main`, git errors handled in
  `install-hooks.ps1`, and 10-minute timeouts in the skills.
- MR's gate: about 20 s without the process tests; 155 to 195 s with them, 290 to 371 s on a
  slower run. Here, with no commit yet, `Test-ProcessPathsChanged` answers "changed", so every
  gate run includes them until the owner's first commit.
- The MR worktree switching branches on 2026-11-10 at 20:13 was MR's second-review subagent,
  which put everything back (MR's plan records it). Nothing to do.

## Decisions this plan makes (the owner's, by approving it)

| # | Decision |
| --- | --- |
| D1 | **Gone: whatever needs a kit folder or a second project** (MR P1): `sync.ps1`, verify's step 0, the `kit` key, the Stop hook's shared-folder check, "the kit's ADR NNNN" in `check-decisions.ps1`, the monorepo branch of `install-hooks.ps1`, the `<folder>-vX.Y.Z` tag and sibling components in `release.ps1`, `rename.ps1`, `SyncTests`, the kit-only `RepoInvariantTests`. Also gone: `GHID.md`, `monorepo/`, `AI Prompt to Generate Starter Project.md`, `docs/skills.md` (its sections are empty), the kit's 18 plans, its changelog entries, `bitbucket-pipelines.yml` (B2). |
| D2 | **Stays: whatever works on one project** (MR P2): the hooks find the project of a commit or an edit by walking up; `release.json` keeps its shape with one component; the gate's `CI=true` branch stays for when there is a CI. |
| D3 | **Names** (MR A4): `process.json`, `scripts/process-config.ps1`, `.claude/rules/process.md`; `Read-ProcessConfig`, `Find-Project`, `ConvertTo-ConfigFolder`, `Get-ConfigFolderPath`, `Get-ScriptShell`. |
| D4 | **Process tests** (MR A2, P4, P5): `tests/NotepadDark10.ProcessTests/`, no project reference, trait `Category=Process`; the gate runs them when `processTests.paths` differ from `main`, in CI, at a release and with `-All`. Ported from MR `51204bb`; changed only: namespace, temp prefixes, MR's GPL banner removed, ADR numbers mapped (rules below), analyzer findings fixed in syntax with assertions unchanged. |
| D5 | **The 36 records are rewritten once** (B3), by the rules below, and ADR 0037 supersedes what no longer holds, as MR's ADR 0075 did. New: **ADR 0037** (the process is NotepadDark10's own; why the records predate NotepadDark10; the one-time rewrite; ADR 0024 holds from here on) and **ADR 0038** (NotepadDark10 for now: an empty console application on .NET 8, Core and Cli, no CI yet and what one needs). |
| D6 | **Words**: "kit" leaves every file. Provenance stays in two places only, as a name: ADR 0037's context and one README sentence ("NotepadDark10 started on 2026-11-11 from a copy of ClaudeCodeStarterKit"). Two process tests keep the old form as data, because they check that it is gone or refused; their names and data are reworded without the word where the assertion allows. |
| D7 | **English everywhere**, README included (MR). |
| D8 | **The sample's code goes**: `Stats`, `NumberFile`, the CLI's statistics, the fixtures, R-001..R-004, V-001, `StatsTests`, `PropertyTests`, `AcceptanceTests`' cases, `ValidationTests`, the FsCheck package. The mechanisms stay, empty: `manifest.json` lists no file, `validation.json` no case (`/validate` says so; `ValidationTests` returns with the first case). NotepadDark10's requirements start at R-001. |
| D9 | **The application**: `src/NotepadDark10.Core` (no code yet), `src/NotepadDark10.Cli` (`Exe`, binary `notepaddark10`, as the kit's lower-case name rule makes it; `Main` calls `Program.Run(args, stdout, stderr)`, which writes nothing and returns 0), `tests/NotepadDark10.Tests` (references Core and Cli): **R-001** "run with or without arguments, NotepadDark10 writes nothing to standard output or standard error and exits with code 0", an acceptance test through `Program.Run`; plus `RepoInvariantTests`. Every project `net8.0`, set once in `Directory.Build.props`; `LangVersion latest` goes (C# 12, .NET 8's own); the kit's strictness stays. Stryker keeps targeting Core; the release publishes `src/NotepadDark10.Cli/NotepadDark10.Cli.csproj`. |
| D10 | Version stays 0.1.0, copyright 2026, licence GPL-3.0-or-later (`LICENSE` kept). The `[0.1.0]` placeholder section of the changelog goes, as it says. No package added. |
| D11 | **In place** (B4): the history starts at the owner's first commit, the finished NotepadDark10; ADR 0037 says so. The git hooks are installed at the end (`scripts/install-hooks.ps1`), so that first commit runs `pre-commit` and `commit-msg`. |

## How the 36 records are rewritten (D5)

1. A record keeps its number, date, decision and reasons; only words change. A title or file
   name with "kit" is reworded; the file is renamed (every citation is by number).
2. "the kit" becomes what it meant in that sentence: the process (rules, scripts, skills,
   settings), "the source folder the scripts were copied from", "every project that used them",
   or nothing where it only qualified a name ("the kit's ADR 0013" -> "ADR 0013", "the kit's
   rule "Gate"" -> "the rule "Gate"").
3. A renamed path takes its present name (`kit.json` -> `process.json`, `kit-config.ps1` ->
   `process-config.ps1`, `.claude/rules/kit/` -> `.claude/rules/`, `Starter.Core` ->
   `NotepadDark10.Core`, `Starter.Cli` -> `NotepadDark10.Cli`), as ADR 0024 allows; a file this
   repository no longer has (`GHID.md`, `sync.ps1`, the sample's code) is named as what it was.
4. FlatCheck, photo and monorepo stay where they carry a reason or are the record's subject.
5. Status and Supersedes lines get ADR 0037's clauses, each confirmed by reading the record in
   full (expected, as in MR: 0004, 0006, 0015, 0016, 0025 whole; 0011, 0012, 0017, 0018, 0024,
   0027, 0028, 0036 in part; 0010 if its tag text says monorepo).
6. Done record by record (subagents may draft in parallel with these rules); every rewritten
   record is read against its original before the next step.

## Rules for this task

- `D:\Tudor\CSharpCode\MindfulnessReminder` and `E:\` are read only.
- In place, the session's Claude Code hooks are this folder's own scripts, so they change with
  them: the scripts are swapped as one set, never half.
- Until the first commit every gate run includes the process tests: minutes each; run in the
  background.
- Every ADR number in a file taken from MR is mapped by hand: MR 0001-0034 stay; 0069 -> 0035;
  0071 -> 0036; 0074, 0075 and 0038 (English everywhere) -> 0037; MR's other records (0035-0068,
  0070, 0072, 0073) have no counterpart and are dropped or reworded. The numbers are listed
  before and after; `Every_cited_decision_exists` catches a number with no record.
- A "file in use" error during a build or a git command is Google Drive uploading: retry it.
- A ported test that fails, or a test this plan does not name that has to change: stop, report.

## Steps (checkpoints; no commit until the owner's)

0. Save this plan; measure the gate as it is (expected red at the README path test).
1. **The empty console application replaces the sample.** `NotepadDark10.sln`; `Starter.Core` ->
   `NotepadDark10.Core` (`Stats.cs`, `NumberFile.cs` out); `Starter.Cli` -> `NotepadDark10.Cli` (`Run`
   does nothing); `Starter.Tests` -> `NotepadDark10.Tests` (sample tests out, the R-001 test in, the
   script tests stay for now and find `NotepadDark10.sln`); fixtures out, empty manifest;
   requirements and validation docs; FsCheck out; `net8.0`; `kit.json` values (solution,
   `NOTEPADDARK10_TESTDATA_LARGE`, `tests/NotepadDark10.Tests/`, the publish entry);
   `stryker-config.json`; lock files; leftover `bin/`, `obj/`, `StrykerOutput/` of the old
   names deleted. Gate green, every test.
2. **The process becomes NotepadDark10's.** From MR `51204bb`: every script in `scripts/`,
   `process.json` (with `processTests`), `.claude/rules/process.md`, `.claude/settings.json`
   (process keys unchanged; `$comment`; no `sync.ps1` entry), `tests/NotepadDark10.ProcessTests/`;
   `NotepadDark10.Tests` drops the script tests, `SyncTests` and the kit-only invariants, gains
   `Every_cited_decision_exists`; texts reworded for NotepadDark10, with no MR feature in them.
   Gate green: record the counts and the time.
3. **Decisions and words.** The 36 records (rules above), ADR 0037 and 0038; the six skills,
   `docs-auditor.md`, `CLAUDE.md` (first paragraph left for the owner), `README.md` (English:
   what NotepadDark10 is, build and run, the development process and what is enforced),
   `docs/design/README.md`, `docs/plans/README.md`, `0000-template.md`, `CHANGELOG.md` (a fresh
   `[Unreleased]`), `.editorconfig`, `.gitattributes`, `Directory.Build.props` comments; the
   deletions of D1. Checks: `git grep -n -i -w -e kit -e starter -e monorepo -e GHID` and
   `git grep -n -e kit.json -e kit-config -e rules/kit -e sync.ps1 -e skills.md` print only what
   D6 names; every hit read.
4. **Hooks and wrap-up.** `scripts/install-hooks.ps1`; the verification below; "What deviated"
   in this plan; `/wrap-up`, which on `main` proposes the commit message and leaves the commit to
   the owner (it runs `pre-commit`, the gate with the process tests, and `commit-msg`).

## Verification

1. `scripts/verify.ps1 -All` green in place: decisions 38, design notes 0, the counts of both
   test projects, the time.
2. A scratch repository holding a copy of the finished folder, on a `claude/` branch: one
   `git commit` there runs the Claude commit hook (verify), git's `pre-commit` (verify) and
   `commit-msg`, seen in the output. Then on `main` there: the gate says
   `process tests: left out` (its time); `scripts/release.ps1 -Version 0.1.0 -WhatIf` prints
   `tag v0.1.0`; `-PublishOnly` publishes `notepaddark10.exe` and `release.json` (named after the
   folder) into its `artifacts/`; `scripts/check-design.ps1 -Since main` on a branch.
3. The refusals (a commit on `main`, `--no-verify`, a two-line message, a red merge) are covered
   by `HookTests` and `GitHookTests`.
4. `scripts/mutate.ps1` on `NotepadDark10.Core`: what Stryker does with an empty Core, reported.
5. The docs-auditor run once (`/docs-health`) on the end state.
6. `dotnet run --project src/NotepadDark10.Cli` and the published `notepaddark10.exe`: nothing printed,
   exit code 0.
7. Not verifiable here: a CI run (there is none, B2) and the owner's first commit.

## Out of scope

NotepadDark10's features; any change to MindfulnessReminder or to `photo`;
`.claude/settings.local.json` (machine-local, git-ignored; holds three stale grants for
`E:/Photografie/Code`, for the owner to delete).

## What deviated

The owner approved this plan on 2026-11-11, after changing WPF to an empty console application.

- Step 0, measured on the copy as it was: 150 tests, 149 passed, one failed,
  `KitGuideAndReadme_NameOnlyPathsThatExist`: `GHID.md` and `README.md` named
  `.github/workflows/ci.yml`, which the copy lacked. The gate took 3 min 41 s, the tests 3 min 4 s.
- Steps 1 and 2 were one checkpoint. The tests of the scripts left `NotepadDark10.Tests` in step 1
  instead of being renamed there, since the ported ones replaced them a step later; step 1 was
  checked by build, format and `NotepadDark10.Tests` alone (17 tests, two red as expected until the
  README and ADR 0038 existed). The plan file was saved under a first name that carried the
  word and renamed `2026-11-11-make-notepaddark10-a-real-application.md`; its text keeps the word, as
  the record of the change.
- The port: no build warning under NotepadDark10's analyzers, no syntax change. The first run of the
  ported tests passed 110 of 112 in 4 min 24 s; the two `VerifyTests` failed because a .NET SDK
  update ran during the run (SDK 10.0.403 replaced by 10.0.404 between 09:48 and 09:52, two
  workload manifests briefly out of step), and passed at the re-run once it was done.
- `RepoInvariantTests`, beyond MR's P10: two invariants of the starter stay, made for one
  repository, because they guard rules that still hold: the README names only paths that exist
  (ADR 0011), and the process files cite no rule by its number. `ValidationCases_ParseAndHaveUniqueIds`
  comes from MR, since without `ValidationTests` nothing else reads `validation.json`. The
  manifest test accepts a missing `fixtures/` folder.
- D6 expected two process tests to keep the old word as data; both were reworded with no word
  left, the assertions unchanged in meaning: `ACitationOfAnotherProjectsAdr_IsNotAReference`
  refuses "FlatCheck's ADR 0007" as a reference, and
  `AGreenRun_RunsEveryStepAndNoOther_AndWritesTheStamp` counts the lines that start with `== `,
  eight (the seven steps and the OK line), where MR's
  test asserted the absence of the old step's line: a stronger check of the same thing.
- The records ADR 0037 supersedes, after reading each: as expected, with 0015 in part rather
  than whole (each project's own `.gitignore` line holds), and 0010 in part (the monorepo tag)
  and 0022 in part (the hook kept only in the source folder) added. ADR 0035 and 0036 cited two
  plans that were not carried; they now say the plans are in the source folder's history. The
  edits left 25 body lines over 100 characters; a script re-wrapped those paragraphs, and a
  word-by-word comparison with the edited text found the same words in the same order.
- The checks of step 3 print, beside ADR 0037 and the README's sentence, `monorepo`, `GHID.md`,
  `sync.ps1`, `docs/skills.md` and `photo` in the records, where rewrite rules 3 and 4 keep
  them, and this plan's own lines. No file outside `docs/plans/` holds the word itself.
- Gate with every test, at 10:13: `Passed: 17` and `Passed: 112` (4 min 42 s),
  `== OK in 323s`.
- Verification 2, in a scratch copy under the session's temporary folder: the first commit, on
  `claude/Base` with no git hook installed yet, went through the Claude commit hook, whose gate
  wrote the stamp 19 s before the commit. With `main` created and the hooks installed, a commit
  from the worktree of `claude/Check-the-gates` ran the Claude hook, then `pre-commit`
  (`process tests: left out`, `== OK in 22s`) and `commit-msg`. A commit on `claude/Base` in the
  main checkout was refused by `pre-commit` (ADR 0026); one on `main` was blocked by the Claude
  hook before anything ran (ADR 0021). `git merge --no-ff` asked first, then `pre-merge-commit`
  gated the merged tree (`== OK in 20s`). `release.ps1 -Version 0.1.0 -WhatIf` printed
  `tag v0.1.0` and changed nothing; `-PublishOnly` published 10 files (0.2 MB) and a
  `release.json` named `NotepadDark10`; the published `notepaddark10.exe one --two 3` printed nothing and
  exited 0. `check-design.ps1 -Since main` listed nothing in the worktree and refused to run on
  `main` itself. `commit-msg`, run on four messages, took one line and refused two lines, a
  trailer and 101 characters.
- Verification 4: `scripts/mutate.ps1` on the scratch copy restored Stryker.NET 4.16.0, found
  `NotepadDark10.Core` and its 17 tests, created 0 mutants ("It's a mutant-free world, nothing to
  test.") and exited 0 in 28 s; `/mutate` says there is nothing to mutate while Core is empty.
- Verification 5: the `docs-auditor`, launched as `/docs-health` says, opened no code and
  answered "mostly", with 18 gaps. Taken in this task, as errors of its own text: `CLAUDE.md`
  promised a zip that `process.json` does not ask for, and its "Read before touching" now names
  the rules it extends; the README's rule-number check names the files it reads; ADR 0038 points
  at R-001 instead of restating it, so the first feature changes a requirement and not a record,
  and records the licence and the binary's lower-case name; ADR 0026 says where the hooks are
  installed now (a path, in place); ADR 0003's "both CI files" is superseded in part by ADR 0038.
  The re-wrap script had also left two spaces after five list markers, fixed. The machine facts
  (Google Drive, the SDK update) went to the assistant's memory, not to the repository. The
  other gaps are for the owner.
- Verification 6: `dotnet run --project src/NotepadDark10.Cli -- one --two 3` printed nothing and
  exited 0, as the published `notepaddark10.exe` did.
- Final gate, after the audit's fixes, at 11:29: `ok 38 decisions`, `ok 0 design notes`,
  `Passed: 17` and `Passed: 112` (2 min 45 s), `== OK in 186s`. `check-design.ps1 -Since main`
  cannot run in place before the first commit; there is no design note.
- Review, at the owner's request, by a subagent with a clean context, against the copy as it was
  (the same files survive in `MindfulnessReminder-backup-2026-11-10\ClaudeCodeStarterKit`), MR at
  `51204bb` and this plan: no bug, thirteen inconsistencies and nits, each checked against the
  files and all taken:
  - `/wrap-up` step 2 had lost two duties ADR 0033 gives it (say that no golden changed; record
    an approved change to a confirmed golden where `CLAUDE.md` says): put back.
  - `Manifest_ListsEveryFixtureInRepo` read the copy of the fixtures next to the tests, so a
    broken copy would have passed it empty: it now reads the repository's folder, and also
    asserts that each fixture is copied, stronger than the starter's version.
  - Five Decision sentences still spoke of the removed sync and guide as present (ADR 0024 and
    0031, "synced like every script"; ADR 0031, the guide; ADR 0034, `GHID.md`; ADR 0035, the
    rule arriving through the sync): ADR 0037 now supersedes each in part, both sides recorded.
    ADR 0036's sentence on the rule "Shared folders" is in "Alternatives rejected", history, and
    stays.
  - The README and ADR 0038 now say the tests need the .NET 8 runtime beside the SDK (they do
    not roll forward); `CLAUDE.md` says the process tests also run where git cannot tell, as
    before the first commit.
  - Smaller: the table header of `docs/validation.md` is back; ADR 0037 lists what the port
    changed in full and the measured range of the process tests' time; ADR 0038 dates its
    runtime figure (8.0.33, then 8.0.34 after the day's update); the citation floor is `> 100`
    again, with 140 counted; a test comment cited the wrong rule; the README, ADR 0037 and the
    memory say the copy was made on 2026-11-10 and converted on 2026-11-11; the comment of
    `NotepadDark10.Cli.csproj` no longer describes work it does not do; `/release` cites ADR 0010 for
    the `vX.Y.Z` tag. The re-wrap script's doubled space after a list marker came back once and
    was fixed, in the file and in the script.
- Gate after the review's fixes, at 13:05: `ok 38 decisions`, `ok 0 design notes`,
  `Passed: 17` and `Passed: 112` (2 min 54 s), `== OK in 200s`. Ending that turn early, the
  Stop hook refused it ("verify has not run green with tests since the last code edit") until
  this run had written its stamp: the hook seen working in this session.
- Not done here: the owner's first commit, which runs `pre-commit` (the gate with the process
  tests, as there is no `main` to compare with yet) and `commit-msg`; a CI run (there is none).
