# 2026-12-18 Notepad Dark, stage 02: make the solution a WPF application

Branch: `feature/Make-the-solution-a-WPF-application`. Needs: nothing. Drops R-001; builds
toward R-002 and R-004.
Read first: ADR 0041, ADR 0043, ADR 0034, ADR 0044; `process.json`; `Directory.Build.props`;
`tests/NotepadDark10.Tests/RepoInvariantTests.cs`.

## Goal

The solution builds a WPF application on .NET 10 that shows one empty window titled
`Untitled - Notepad Dark for Windows 10`, with the projects, the test tiers and the checks every
later stage relies on. No behaviour beyond the window.

## Measure first

1. `dotnet --list-sdks`: a 10.0 SDK is there (10.0.405 on 2026-12-18). `global.json` takes that
   version with `rollForward: latestPatch`.
2. After step 3 below: `scripts/release.ps1 -Version 0.1.0 -PublishOnly` in the worktree, then
   `git status --short`. It must list nothing: ADR 0034 says the publish for `win-x64` may not
   change a lock file. If it does, the runtime is declared wrongly; fix that, not the lock file.
3. `scripts/mutate.ps1` once: Stryker 4.16.0 under the 10.0 SDK. If it fails, try the newest
   Stryker (ADR 0008 expects the retry), and report the version change to the owner; if no
   version works, say so and leave `/mutate` broken with a line in the report, not a workaround.

## Design

- `Directory.Build.props`: `<TargetFramework>net10.0</TargetFramework>` (C# 14 comes with it),
  the comment citing ADR 0041; `<RuntimeIdentifiers>win-x64</RuntimeIdentifiers>` and
  `<PlatformTarget>x64</PlatformTarget>` as ADR 0034 says, on every project that is not a test
  project. The strictness stays as it is.
- `src/NotepadDark10.App/NotepadDark10.App.csproj`: `Microsoft.NET.Sdk`, `OutputType` `WinExe`,
  `TargetFramework` `net10.0-windows`, `UseWPF`, `AssemblyName` `NotepadDark10`, `RootNamespace`
  `NotepadDark10.App`, `ApplicationManifest` `app.manifest`, a reference to Core,
  `InternalsVisibleTo` `NotepadDark10.UiTests`. Folders as the overview lists them, made when
  their first file is.
- `app.manifest`: `dpiAwareness` `PerMonitorV2` (with `dpiAware` `true/pm` for the fallback),
  the Windows 10 `supportedOS` ID, `longPathAware` `true`, `asInvoker`.
- `App.xaml` with `ShutdownMode="OnMainWindowClose"`; `MainWindow` empty, its title from Core.
- Core, namespace `NotepadDark10.Core.Shell`: `Strings.ProgramName`
  (`Notepad Dark for Windows 10`), `Strings.Untitled` (string 4) and
  `TitleFormatter.Format(bool modified, string? fileName)` (string 5, R-004).
- `tests/NotepadDark10.UiTests`: `net10.0-windows`, `UseWPF`, references Core and App, the same
  test packages as `NotepadDark10.Tests` (no new one).
  - `StaThread`: one STA thread with a `Dispatcher` for the whole assembly, started by a
    collection fixture; `Ui.Run(() => ...)` runs a test body on it and rethrows. The assembly
    turns test parallelism off.
  - `AppProcess`: starts the built `NotepadDark10.exe` (its path handed to the test assembly at
    build time as assembly metadata, not searched for), waits for its main window through
    `System.Windows.Automation`, and closes or kills it when disposed. It starts the program
    with `APPDATA` pointing at a temporary folder, so that no test ever reads or writes the
    owner's settings (stage 10). Used only by `Category=Desktop` tests.
- `process.json`: `release.publish` names the App project with `-r win-x64` and
  `--self-contained false` (stage 22 decides the last); `testFilter` is
  `Category!=Desktop&Category!=Validation&Category!=Assets&Category!=Installer`; the `$comment`
  says what changed.
- `RepoInvariantTests`: `TestMethodIds` also reads the `.cs` files of
  `tests/NotepadDark10.UiTests/` for methods named `R\d{3}_...`, since that assembly cannot be
  loaded here; `TextExtensions` gains `.xaml` and `.manifest`. This is an intended change of
  what the invariant covers, approved with this plan (the rule "No test edited to pass").
- `LicenceNoticeTests` in `NotepadDark10.Tests` (ADR 0043): every `.cs` and `.xaml` under `src/`
  and `tests/`, build output aside, starts with the notice; `LICENSE` holds the GPL's version 3
  text. The notice is FlatCheck's (`E:\Photografie\Code\FlatCheck`, the top of any source file
  there), with this project's name and the copyright of `Directory.Build.props`. If that folder
  is not readable, use the GPL's "How to Apply These Terms" text and say so.

## Steps

1. `docs/requirements.md`: move R-001 to "Dropped" with the date and the reason (ADR 0041); the
   section "Now" goes. Delete the two `R001_` tests and `AcceptanceTests.cs` with them.
2. Tests first, red: `R004_` tests of `TitleFormatter` (the three titles of R-004's example);
   `LicenceNoticeTests`; in `UiTests`, `MainWindow_HasTheUntitledTitle` (in-process) and
   `R004_TheStartedProgramShowsTheUntitledTitle` (`Category=Desktop`).
3. `global.json`, `Directory.Build.props`, the App project, `git rm -r src/NotepadDark10.Cli`,
   the solution (`dotnet sln`), `process.json`, the `UiTests` project; `dotnet restore` to
   write the lock files; the notice on every source file, the existing tests included.
4. Core's `Strings` and `TitleFormatter`; `MainWindow`.
5. `RepoInvariantTests` as above.
6. The files that name the console application: `CLAUDE.md` (the opening sentence after the
   owner's placeholder, Commands, Layout), `README.md` (what the program is, Requirements, Build
   and run, the table), `.claude/skills/new-feature/SKILL.md` and
   `.claude/skills/wrap-up/SKILL.md` (where they say `Program.Run` and `NotepadDark10.Cli`: the
   acceptance tests now drive Core's models, and the change is run once with
   `dotnet run --project src/NotepadDark10.App`), `tests/testdata/README.md` if it names the
   CLI. Quote in the report what `README.md` said about each touched piece (ADR 0011).
7. `docs/design/ui-tests.md`, with a row in the index: the STA thread, `AppProcess`, the
   categories and what each may do to the desktop. Covers `tests/NotepadDark10.UiTests/`
   support files by path.
8. `CHANGELOG.md`: Changed (a WPF application on .NET 10, ADR 0041), Removed (the console
   program `notepaddark10`).

## Verification

- The gate green, with the line `test filter:` showing the four categories left out.
- `dotnet test NotepadDark10.sln -c Release --filter "Category=Desktop"`: 1 test, green, pasted.
- `dotnet run --project src/NotepadDark10.App`: the window shows, titled as above; closing it
  ends the process (check with `Get-Process NotepadDark10`).
- Measure-first items 2 and 3, with their output.
- `Grep` for `NotepadDark10.Cli`, `notepaddark10 ` and `net8.0` outside `docs/decisions/`,
  `docs/plans/` and `CHANGELOG.md` finds nothing.

## What deviated

(filled at wrap-up)
