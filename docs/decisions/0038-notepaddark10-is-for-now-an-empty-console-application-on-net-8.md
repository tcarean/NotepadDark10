# 0038. NotepadDark10 is, for now, an empty console application on .NET 8, with no CI yet

Date: 2026-11-11
Status: accepted 2026-11-11; the empty console application, .NET 8 and the release of the console project superseded by 0041; no licence header in a source file superseded by 0043
Supersedes: 0003 in part (both CI files)

## Context

The owner asked on 2026-11-10 for a real application named NotepadDark10, an empty WPF application
for a start, and on 2026-11-11 changed that to a completely empty console application for now.
What NotepadDark10 will do is not written yet; `CLAUDE.md` leaves its first paragraph to the owner.
Asked for the framework, the owner chose .NET 8, told that its support ended on 2026-11-10, the
same day as .NET 9's, and that .NET 10 is supported until November 2028. Asked for the CI host,
with WPF in view, which only a Windows runner builds, the owner chose none for now. The copy the
application started from (ADR 0037) carried a sample: a statistics CLI, its fixtures, four
requirements, one validation case and their tests, on .NET 9.

## Decision

- **The layout of the sample stays, its code goes.** `src/NotepadDark10.Core` holds the logic, with
  no UI and no code yet: the compile boundary of ADR 0002 and the project Stryker mutates
  (ADR 0008). `src/NotepadDark10.Cli` is the entry point, binary `notepaddark10`, in lower case as the
  copy's CLI was: `Program.Run(args, stdout, stderr)` is the whole program, and the requirements
  say what it does (R-001 for now). `tests/NotepadDark10.Tests` references both: the acceptance tests
  named after the requirements,
  driving `Program.Run`, and `RepoInvariantTests`. `tests/NotepadDark10.ProcessTests` tests the
  scripts (ADR 0037).
- **.NET 8**: every project is `net8.0`, set once in `Directory.Build.props`, with C# 12, .NET
  8's own language version. The SDK stays `9.0.318` with `latestPatch` in `global.json`: no SDK
  8 is installed, and SDK 9 builds `net8.0`. The strictness of `Directory.Build.props` stays as
  it was.
- **No test data and no validation case yet.** `tests/testdata/manifest.json` lists no file and
  `docs/validation.json` no case; `RepoInvariantTests` keeps both well formed. The first case
  brings back `ValidationTests`, as `docs/validation.md` says. The property-test package went
  with the sample's numeric code.
- **The release publishes `src/NotepadDark10.Cli`, framework-dependent,** into `artifacts/X.Y.Z/`;
  no runtime is declared, so ADR 0034 does not apply, and `process.json` sets no `release.zip`.
- **The licence is GPL-3.0-or-later**, the copy's `LICENSE`, which already covered its scripts
  (ADR 0017); a source file carries no licence header of its own.
- **No CI file**, so the "both CI files" of ADR 0003 do not exist here. When the repository gets
  a host, its CI runs `scripts/verify.ps1` with `CI=true`, which runs the process tests too, on
  a runner with the SDK of `global.json` and the .NET 8 runtime: the tests run on it and do not
  roll forward to a newer one. A console application also builds on Linux, under `pwsh`, but the
  hook tests run only on Windows, so a Windows runner (GitHub's `windows-latest`, or a
  self-hosted one on Bitbucket) runs every test, and a Linux runner skips those.

## Alternatives rejected

- **An empty WPF application.** The owner's first wording; changed by the owner before any code
  was written.
- **.NET 10.** Recommended, for its support until November 2028; the owner chose .NET 8.
- **.NET 9, as the copy had.** Its support ended on 2026-11-10 too.
- **Keep the sample until the first feature**, as the copy's README suggested. The owner asked
  for an empty application; the sample's statistics have nothing to do with NotepadDark10.
- **No `NotepadDark10.Core` until there is logic.** The boundary costs nothing empty, and the first
  feature would have to create it in the middle of a change.
- **A CI file now.** No host is chosen; a file for the wrong one is untested weight.

## Consequences

- NotepadDark10's tests need the .NET 8 runtime beside the SDK, on every machine that runs the gate
  (this one had 8.0.33 when the work began and 8.0.34 after an update the same day). Moving to a
  supported .NET is a task of its own, at the owner's word.
- The first feature replaces "does nothing" in R-001 and puts its logic in `NotepadDark10.Core`;
  `/mutate` has nothing to mutate until then.
- Nothing runs the gate outside this machine until a CI exists; `pre-commit` and the Claude
  commit hook still run it at every commit.
