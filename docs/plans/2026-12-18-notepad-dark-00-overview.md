# 2026-12-18 Build Notepad Dark for Windows 10: overview

## Context

The owner asked (in chat, 2026-12-18) for the implementation plan of the specification merged the
same day: `docs/requirements.md` (R-002 to R-071), `docs/notepad-reference.md`, ADR 0041, ADR 0042
and ADR 0043. The plan must be detailed enough for Opus to implement it, one session after
another, each started with the same short prompt.

The work is 23 stages. Each stage is one task: one session, one branch, one merge. This file is
what every session reads first; `2026-12-18-notepad-dark-NN-<slug>.md` is the plan of stage NN.
ADR 0044 records why the work is cut this way.

The prompt that starts every session:

> Read `docs/plans/2026-12-18-notepad-dark-00-overview.md` and carry out the first stage its
> Progress table does not mark done, as its stage file says.

The owner picks the model when starting the session: the Progress table names it beside each stage.

## How a stage runs

1. **Read**, in the main checkout: this file; the stage's file; the rows of
   `docs/requirements.md` the stage names; the sections of `docs/notepad-reference.md` it names;
   the design notes it names. Not the other stage files: what an earlier stage left for later
   ones is in the Progress table below and in the design notes.
2. **Branch**: `git worktree add .claude/worktrees/<Name> -b <kind>/<Name> main`, with the name
   the stage table gives. Everything below happens in that worktree.
3. **Measure first.** The stage file lists what is measured before anything is built: facts of
   Notepad, feasibility tests, figures. The facts go into `docs/notepad-reference.md` or the
   stage's design note, with the output that shows them. Then:
   - a result the stage file expected: go on without asking;
   - a result that changes the stage's design, or a choice the stage file gives to the owner:
     present the facts, the options and a recommendation, and wait (the rules "Two readings" and
     "Questions to the owner").
4. **Requirements, tests, code**, in that order (the rules "Requirements first" and "Test before
   fix"). A measured fact that fills a "(to measure)" in a requirement is written into its row; a
   fact that adds behaviour no row covers becomes a new row, `draft`, put to the owner. Tests
   are written red first, and the red run is pasted.
5. **Verify**: the gate, and the runs outside the gate the stage file lists (the categories
   below), each with its pasted output.
6. **`/wrap-up`**, which here also: sets to `implemented` the requirements the stage closes;
   writes or updates the stage's design notes; fills "What deviated" in the stage file; fills
   the stage's row in the Progress table, with what later stages must know. Then the commit, the
   stop before the first code review (the owner's global rule), and the merge proposal.

The stage file is the approved plan of its task (the rule "Plan first"): the owner approved it
by merging this plan. A session enters plan mode again only when step 3 changed the plan, and
then it presents the change alone.

## Architecture

ADR 0044 holds the reasons; the stage that builds a part measures it first and records what it
found in the part's design note (and in an ADR when the measurement changes the design).

### Projects

| Project | Target | Holds |
| --- | --- | --- |
| `src/NotepadDark10.Core` | `net10.0` | Everything that can be decided without a window: the text, editing, layout arithmetic, search, files, the window's behaviour as a model, strings, settings, the theme table, the page model. No WPF, no Console (ADR 0002). |
| `src/NotepadDark10.App` | `net10.0-windows`, WPF, x64, `NotepadDark10.exe` | Views and Windows: the text area control, the windows and dialogs, control templates, Win32 and COM interop, the services Core asks for. Replaces `src/NotepadDark10.Cli` (stage 02). |
| `tests/NotepadDark10.Tests` | `net10.0` | Core's unit tests, the acceptance tests on the window model, `RepoInvariantTests`. |
| `tests/NotepadDark10.UiTests` | `net10.0-windows` | Tests that need WPF: in-process ones in the gate; the categories below outside it. |
| `tests/NotepadDark10.ProcessTests` | as now | The tests of `scripts/`. |

### Core, by namespace

- `Text`: the document. The file's bytes stay as they are (`IByteSource`: a whole file of up to
  256 MiB in memory, a larger one read through its open handle); typed and pasted text goes to
  an append-only buffer of UTF-16; a persistent B-tree of pieces (`PieceTree`) orders ranges of
  the two. A position is a `long` offset into that sequence, always on a character boundary.
  Lines and characters are counted by a background scan into a per-block index; until the scan
  reaches a position, its line number is unknown (`Ln ?`, R-053). A `TextDocument` is an
  immutable snapshot, safe to read from another thread. Stage 03.
- `Editing`: `Editor` (caret, selection, typing, deleting, clipboard, one-level undo) and
  `DocumentSaver` (the new file put in the original's place, R-031). Stage 04.
- `Layout`: rows, tab stops, columns, hit testing, scrolling and word wrap, in whole device
  pixels, over an `ITextMeasurer` the App implements. Stages 05, 06 and 14.
- `Search`: Find, Replace All and Go To over a snapshot. Stage 13.
- `Shell`: `WindowModel`, the window without a window: commands, what is enabled and checked,
  the title, the status bar's texts, the flows of New, Open, Save and Exit with their prompts,
  the command line, `Strings`. It reaches the outside through interfaces (`IFileDialogs`,
  `IMessageBoxes`, `IClipboard`, `IShell`, `IClock`, `IPrinting`) that the App implements and
  the tests fake. Stages 07 to 09.
- `Settings`, `Themes`, `Printing`: the settings file, the theme table with its derived colours
  and contrast ratios, the page setup and the header and footer codes. Stages 10, 11 and 18.

### App

- `Controls/`: `TextArea` (draws the rows Core lays out, with WPF's `TextFormatter` in display
  mode), `DluCanvas` (places a dialog's controls by the dialog units of the reference),
  `StatusStrip`.
- `Windows/`: `MainWindow`, and one window per dialog the program draws (R-015).
- `Themes/`: one palette of brushes per theme, and one set of control templates, written here,
  for every control class the program uses. Light takes Windows' colours, a high-contrast
  Windows takes its system colours, a dark theme its table. No colour is written anywhere else.
- `Interop/`: every P/Invoke and COM interface, with `LibraryImport` and `GeneratedComInterface`.
- `Services/`: the implementations of Core's interfaces.

### Tests and the gate

| Kind | Where | In the gate | What |
| --- | --- | --- | --- |
| Core tests | `NotepadDark10.Tests` | yes | Unit tests; acceptance tests `R###_...` that drive `WindowModel` with fake services and compare titles, texts, states and files. |
| In-process UI tests | `NotepadDark10.UiTests`, no category | yes | WPF objects on one STA thread, never activated, never given the keyboard: layouts, templates, palettes, the text area's drawing and geometry. Under 20 s in all. |
| `Category=Desktop` | `NotepadDark10.UiTests` | no | Start `NotepadDark10.exe` and drive it through UI Automation and `SendInput`. They take the keyboard and the mouse: the session says so before it runs them. |
| `Category=Validation` | both test projects | no | The figures of `docs/validation.json`; `/validate` runs them. |
| `Category=Assets` | `NotepadDark10.UiTests` | no | Generators run on purpose: the icon. |
| `Category=Installer` | stage 22 decides | no | The installer, in the virtual machine. |

`process.json`'s `testFilter` keeps the last four out of the gate. A test named `R###_...` may
live in either test project; from stage 02 `RepoInvariantTests` reads the names of both. A
requirement whose only tests are outside the gate becomes `implemented` with their pasted run.

## Rules of this work

These add to `CLAUDE.md` and `.claude/rules/process.md`; they bind every stage.

- **No new package.** Everything named in this plan is in .NET 10 or in Windows. A stage that
  wants a NuGet package, a dotnet tool or a download stops and asks (the rule "Packages").
- **Positions are `long`.** No document position, length or line number is ever an `int`.
- **Text is in `Core.Shell.Strings`.** Every text the program shows is a member there, with the
  string ID of the reference in its comment. XAML and code-behind hold no text of their own.
- **Colours are in the palettes.** A template or a control names a theme key, never a colour.
  A test scans the App's sources for colour literals outside `Themes/Palettes/`.
- **Snapshots cross threads, nothing else does.** `Editor`, `WindowModel` and every view belong
  to the UI thread. Background work reads a `TextDocument` snapshot and posts its result back.
- **Layout is in whole device pixels**, as GDI's is; the App converts to WPF's units at the edge.
- **Every source file starts with the licence notice** (ADR 0043), and every type and method
  has its documentation comment (the rule "Documentation comments").
- **Notepad is measured, not remembered.** A stage that needs a fact of Notepad the reference
  lacks measures it and adds it there first. The owner's Notepad settings are never changed:
  Notepad is started on scratch files and killed, so that it writes nothing back.
- **Nothing is installed or changed on the owner's Windows** outside the repository, `%TEMP%`
  and, from stage 10, `%APPDATA%\NotepadDark10\`: no registry key, no font, no keyboard layout,
  no printer. What needs that is the owner's part, below.

## The stages

Kind and name give the branch (`feature/Build-the-text-model`) and the worktree
(`.claude/worktrees/Build-the-text-model`). "Closes" lists the requirements the stage sets to
`implemented`; a requirement built over several stages closes in the last one. "Model" names the
model its session is started on.

| No. | File | Branch | Closes | Needs | Model |
| --- | --- | --- | --- | --- | --- |
| 01 | `-01-measure-notepad.md` | `chore/Measure-the-open-facts-of-Notepad` | none | none | Opus |
| 02 | `-02-wpf-application.md` | `feature/Make-the-solution-a-WPF-application` | drops R-001 | none | Opus |
| 03 | `-03-text-model.md` | `feature/Build-the-text-model` | none | 01, 02 | Opus |
| 04 | `-04-editing-model.md` | `feature/Build-the-editing-model-and-save` | none | 03 | Opus |
| 05 | `-05-text-area.md` | `feature/Build-the-text-area` | R-040, R-041 | 04 | Opus |
| 06 | `-06-long-lines.md` | `feature/Lay-out-long-lines` | none | 05 | Opus |
| 07 | `-07-main-window.md` | `feature/Build-the-main-window` | R-009, R-012, R-032, R-033, R-034, R-039, R-045, R-075 | 06 | Opus |
| 08 | `-08-message-boxes-and-file-flows.md` | `feature/Add-the-message-boxes-and-file-flows` | R-004, R-020, R-026, R-029, R-030, R-031, R-077, R-078 | 07 | Opus |
| 09 | `-09-open-and-save-dialogs.md` | `feature/Add-the-Encoding-list-to-Open-and-Save-As` | R-021, R-022, R-024, R-025, R-028, R-072, R-073, R-074 | 08 | Opus |
| 10 | `-10-settings.md` | `feature/Keep-the-settings` | R-027, R-050, R-051 | 09 | Opus |
| 11 | `-11-themes.md` | `feature/Add-the-themes` | R-008, R-013, R-014, R-016, R-017, R-018, R-019 | 10 | Opus |
| 12 | `-12-title-bar.md` | `feature/Darken-the-title-bar` | none | 11 | Opus |
| 13 | `-13-find-replace-go-to.md` | `feature/Add-Find-Replace-and-Go-To` | R-035, R-036, R-037, R-038, R-046 | 12 | **Fable** |
| 14 | `-14-word-wrap.md` | `feature/Add-Word-Wrap` | R-011, R-043, R-057 | 13 | **Fable** |
| 15 | `-15-large-files.md` | `feature/Meet-the-large-file-figures` | R-052, R-053, R-054, R-055, R-056, R-058, R-059 | 14 | **Fable** |
| 16 | `-16-font-dialog.md` | `feature/Add-the-Font-dialog` | R-044 | 12 | Opus |
| 17 | `-17-about-and-icon.md` | `feature/Add-About-and-the-icon` | R-047 | 12 | Opus |
| 18 | `-18-printing.md` | `feature/Add-Page-Setup-and-printing` | R-010, R-015, R-023, R-048, R-049 | 16 | Opus |
| 19 | `-19-scaling-and-fidelity.md` | `feature/Match-Notepad-at-every-scaling` | R-006, R-060 | 18 | Opus |
| 20 | `-20-narrator-and-keyboard.md` | `feature/Make-the-text-area-readable-by-Narrator` | R-061 | 19 | Opus |
| 21 | `-21-input-methods.md` | `feature/Type-with-input-methods` | R-042, R-076 | 19 | Opus |
| 22 | `-22-installer.md` | `feature/Build-the-installer` | R-002, R-003, R-005, R-062 to R-070 | 21 | Opus |
| 23 | `-23-acceptance.md` | `chore/Accept-Notepad-Dark` | R-071 | 22 | Opus |

The stages run in this order. "Needs" says what a stage builds on, for the day one is moved.

ADR 0042 asks for a stage of its own, feasibility test first, for five parts: the Encoding list
(09), the widths of a 100 MiB line (06), the dark title bar (12), Narrator's text provider (20)
and input methods (21).

### Which model runs a stage

Added on 2026-12-24, when the owner asked which of the stages left need the strongest model, Fable
(5.2 that day), and which are fine on Opus (5.6). The prompt is the same for both.

Opus is the default: it carried out stages 01 to 09, with the tests, the gate and the review loops
finding its mistakes. Fable takes the three stages whose hard part is still to be worked out, not
only built:

- **13, Find, Replace and Go To.** The search its stage file designs no longer holds: Notepad
  matches by Windows' locale comparison, so a match can be longer or shorter than the search text
  (stage 01 in "Progress"). The session designs another, which finds exactly what one search of
  the whole text finds, within the 5 s and 20 s of R-055 on 1 GiB. A wrong match in Replace All
  changes the user's text without a sign.
- **14, Word Wrap.** `EditorView` steps by lines, and the walk along a long line gives no rows yet
  (stages 05 and 06 in "Progress"). Both change, with the rows counted on a worker while the text
  is edited and the window resized. The nearest work so far, stage 06, took nine rounds of review,
  and stages 18 and 20 build on this one.
- **15, Large files.** The limits are fixed, and some are close already in the model alone: 7.9 s
  of 10 to count the lines of a file not read since the day before, 14.6 s of 15 to save on a busy
  machine (`docs/validation.md`). The cause of a miss can be anywhere in the program, and its fix
  must not break the text model.

If the Fable limit does not reach for all three, 15 starts on Opus: its first step is a harness and
a table of measurements, and Fable is needed once the table shows a miss.

The other stages stay on Opus: their design holds, with the corrections in "Progress", and
fixtures, tables, a printed page or the virtual machine show whether the result is right. 20 and 21
move to Fable if the feasibility test that opens them fails, where their sessions stop and report
anyway.

A session started from another one cannot get a stronger model than that one's, so the owner starts
stage 13 by hand, with Fable picked. A session that runs on another model than the one named says
so before it starts, and waits.

## The owner's part

What only the owner can do or decide, by stage, so that it can be prepared ahead.

| Stage | What |
| --- | --- |
| 01 | Leave the desktop alone while Notepad is being measured. Decide whether the reference screenshots, which show Microsoft's program, are committed or kept outside git (recommended: outside, under `tests/testdata/large/`, with their hashes in the manifest; the measured numbers are committed). |
| 02 | Once: `scripts/install-hooks.ps1` in this clone (`core.hooksPath` was not set on 2026-12-18, so git's own hooks did not run). |
| 04 | Accept or change: after a save of a file over 256 MiB the window reads the new file, so an undo step is kept only when what it would put back is small enough to copy (the stage measures the size and proposes the figure). Notepad keeps its undo across a save. |
| 07 | Accept or change draft R-075, the input method items of the context menu (recommended: leave them out, as a departure an ADR lists). |
| 09 | Nothing any more: drag and drop in Notepad (R-024) was measured in the stage. |
| 10 | Notepad's saved window state (R-051), as "To measure" says: it writes the owner's Notepad settings, so only the owner decides to do it. |
| 13 | F3 in Notepad with no saved search text (R-036), as "To measure" says; it writes the owner's Notepad settings too. |
| 15 | For the figures on a cold cache (R-053, R-058): a restart before the run, or RAMMap run as administrator. Decide on any figure of R-028, R-054, R-057 and R-059 the measurements would change. |
| 16 | Decide what a typed font size outside 1 to 5000 does (R-044), once the stage has measured the largest size Notepad draws as typed: Notepad takes 0, negative numbers and larger ones (in Consolas, 0: a 19 px line, -3: a 4 px line, 99999: a 16 px line) (recommended: refused with a message box captioned `Font`, the dialog staying open, a departure an ADR lists). |
| 17 | Approve the icon from its previews (R-005). |
| 19 | A display at 150 % for an hour, or the virtual machine of stage 22 made early. |
| 20 | Listen to Narrator on the cases the stage lists. |
| 21 | An input method (Japanese, Chinese or Korean) on this Windows or in the virtual machine. |
| 22 | VirtualBox with a Windows 10 22H2 x64 machine and no .NET runtime (not installed on 2026-12-18). Choose the installer technology, and a self-contained build or the .NET Desktop Runtime beside it, from the stage's measurements (ADR 0041). |
| 23 | The version, the first paragraph of `CLAUDE.md`, and the release itself. |

## Verification

The work is done when stage 23's checklist holds: every requirement `implemented` or `dropped`,
the gate green, every `Category=Desktop`, `Validation` and `Installer` test green with its
output pasted, `docs/notepad-reference.md` with an empty "To measure" list, and
`scripts/release.ps1 -Version <X.Y.Z> -WhatIf` clean on `main`.

## Progress

Filled at each stage's wrap-up, on its branch. "For later stages" holds only what a later
session must know and would not find in a design note: a measured figure that moved, a part
left for a later stage, a choice the owner took. "Model" repeats the column of "The stages", so
that this table is enough to start a session; a change of model goes into both.

| No. | Stage | Model | Done on | For later stages |
| --- | --- | --- | --- | --- |
| 01 | Measure Notepad | Opus | 2026-12-18 | The owner's Windhawk mod darkens every `notepad.exe`: measure Notepad's look on a copy run under another name (stage 01's "What deviated"). Every "(to measure)" is filled but R-023's `/p` and `/pt`, R-048's and R-049's (stage 18), R-030's string 14 (stage 08), R-024's drag and drop (stage 09), R-034's escaping (stage 07), R-028's rule for UTF-16 LE without a mark (stage 03), R-032's undo of cut, paste and replace (stage 04), R-025's `All Files` names (stage 09), R-036's F3 with no saved search text (stage 13, the owner's) and R-044's largest size and a size the zoom brings under 1 px (stage 16); R-030, R-036, R-040, R-043, R-048 and R-049 changed beyond that; R-072 to R-074 are new and close in stage 09, R-073 and R-074 departing from Notepad (ADR 0045, which adds them to ADR 0042's list). Where later plans predate the facts: stage 03 checks for UTF-16 LE before UTF-8 (R-028), keeps a NUL byte as `00` (R-074), though fact 19's table says Notepad writes `20`, and its `InUse` shows Windows' text (R-030), not string 1; stage 04's undo step joins a deletion and the typing that follows it at the same place (R-032), not only edits of one kind, and its edits need a forward word delete for Ctrl+Delete (R-040), beside `DeleteWordBack()`; stage 05's keys include Ctrl+Delete, and its Light palette gives the selection without the focus the focused colour, as Notepad's stays `#0078D7` while Find has it (the dark themes keep their unfocused colour, R-014); stage 07's status bar puts one more space before string 37 and shows the encoding through string 60, ` %s`, and its `notepad-main-window.json` is the fixtures `notepad-main-empty.json`, `notepad-main-text.json`, `notepad-menu-bar.json`, `notepad-menu-<menu>.json` and `notepad-context-menu-*.json`; stage 08's R-030 cases show Windows' text (a file held without sharing) and open Save As (Ctrl+S on a file that cannot be written), so its tests read no string 1 or 14 there; stage 09's Save As offers no name for a file named by a path written with `/`, and adds `.txt` also to a name whose extension Windows does not know (R-025: `notes.bak`); stage 10's Page Setup defaults are an empty header and footer (R-048), not its plan's `&f` and `Page &p`, and its font sizes are 1 to 5000 until the owner decides the others, a size the zoom brings under 1 px drawn at 1 px until stage 16 has measured what Notepad draws (R-044); stage 16's link is the SysLink `Show more fonts`, 397 x 17 px, with no access key (R-044), not the template's `Show &more fonts` button, and a typed whole number from 1 to 5000 is taken, one that is not a whole number shows `Size must be a number.`, and the owner decides what a size outside 1 to 5000 does once the stage has measured the largest size Notepad draws as typed and what it draws when the zoom brings a size under 1 px (R-044); stage 13 matches by the locale comparison with Match case on as well (R-036: `ß` finds `ss`, a soft hyphen is skipped), not ordinally, and a search of the raw bytes cannot give that, so a match can be longer or shorter than the search text (`ßß` finds `ssss`, soft hyphens inside a match are skipped, combining sequences compose), and its plan's windows overlapping by the text's length less one miss such a match across a window's edge: the stage designs its windows so that they give exactly the hits one search of the whole text gives (none missed, none found twice, none the whole text does not hold, as a window edge between `e` and U+0301 could make), and tests the two against each other with an edge at every offset, with expansions, ignorable characters and combining sequences; a hit and a Replace All slice take the length the comparison matched, and a hit of length 0 never makes a search (Find Next, Find Previous, Replace) or Replace All hang: each returns, Replace All ends, and where the caret goes is what the measurement says (should Notepad hang there, the hang is not copied: a departure an ADR lists, with where the caret goes put to the owner); the stage measures what Notepad shows for a search text the comparison ignores whole (a lone soft hyphen), and whether .NET's default comparison (ICU) matches as Windows' does or Windows' own is needed; stage 13 also shows strings 55 and 54 (R-046, which closes there, not in stage 10), and tests the undo of a replace and of Replace All (R-037), which stage 07's `R032_` cannot; stage 14's row holds one space past the width and further spaces start the next row (R-043), not every space after a word, and a second End at the end of a row that is not its line's last goes on to the next row's end; stage 18's Page Setup has no `Printer...` (R-048), so no `PD_PRINTSETUP`; stage 21 leaves `Open IME` and `Reconversion` out only if the owner accepts R-075, with the ADR it needs, not by ADR 0042. R-075, the input method items of the context menu, waits as a draft for the owner and closes in stage 07. Strings 1, 13, 14 and 15 were never provoked, and string 7 never tried; drag and drop, the saved window state and F3 with no saved search text are the owner's to measure ("The owner's part"). Screenshots: `tests/testdata/large/notepad-reference/`, outside git. |
| 02 | WPF application | Opus | 2026-12-19 | `core.hooksPath` was still unset in the main checkout on 2026-12-19, so git's `pre-commit` and `pre-merge-commit` do not run there until the owner runs `scripts/install-hooks.ps1` (the Claude commit hook runs the gate all the same). The runtime and `PlatformTarget` x64 go on every project whose name does not end in `Tests` (`Directory.Build.props`), so a new test project's name ends in `Tests`; Core and the App are x64, the test projects AnyCPU, with no warning. `App.xaml` opens `Windows/MainWindow.xaml` through `StartupUri`; the stage that reads the command line moves the start into code. The in-process tests' collection is `OnStaThread` (the analyzer refuses a name ending in `Collection`), and no `Application` is made on the STA thread yet: the stage that first needs the App's resources (11) makes it there. A `string.Format` over a constant format of `Strings` needs a cached `CompositeFormat` (CA1863), as `TitleFormatter` has. `TitleFormatter.Format` takes the file's path or its name. The release's publish ships the `.pdb` and `.xml` files of Core and the App beside `NotepadDark10.exe` (FlatCheck turns `PublishDocumentationFiles` off): stage 22 decides. Stryker 4.16.0 runs under the 10.0 SDK. The licence notice is FlatCheck's as it is: it holds no program name. |
| 03 | Text model | Opus | 2026-12-19 | Auto-Detect's UTF-16 LE test is Windows' `IsTextUnicode`, which the App gives Core as `ITextUnicodeTest` (`App/Services/WindowsTextUnicodeTest.cs`) in `FileOpenOptions`, beside the code page from `GetACP`: the stage that first opens a file from the App (07 or 08) passes both; ADR 0046 is accepted (2026-12-19). UTF-8 is decoded by Windows' rule (fewer `�` than .NET). A document position counts a file's bytes after its mark (2 a character in a UTF-16 file) and the typed text's UTF-16 units; it is never between a CR and its LF, which `TextDocument.Replace` does not check: the editing model keeps it so. `TextDocument.Replace` appends to the add buffer from one thread; `TextDocument.Dispose` releases the file for every snapshot (R-059's "until the window opens another"). `DocumentReader` belongs to one thread; `FileText.Progress` is raised on the scanner's thread; `TextDocument.LineEnding` is CRLF until the scan meets a break, so a file whose first break lies past the first MiB can change it once. Lines are numbered from 1. Caret stops are `StringInfo` text elements; Backspace after `e` + U+0301 deleting U+0301 alone (stage 01) is the editing model's to do. An odd last byte of a UTF-16 file decodes to nothing and stays in the file. With an encoding given, a mark of that encoding is skipped (unmeasured in Notepad). V-001 and V-002 are on a warm cache (1.65 s, 0.17 s); stage 15 measures them cold. Mutation: PieceTree 77.8 %, SourceIndex 60.7 %, the survivors proposed as tests in stage 03's "What deviated"; `stryker-config.json` leaves `Category=Validation` out, and a run takes about an hour a file. |
| 04 | Editing model and save | Opus | 2026-12-20 | The owner's answers (2026-12-20): undo across the save of a file over 256 MiB is kept up to 128 MiB (ADR 0047); word stops at ideographs, kana, emoji and Thai words are the draft R-076, for stage 21, and until then such a run is one word. A save is `Editor.PrepareSave`, `DocumentSaver.Save` on any thread, with the App's `WindowsFilePermissions` in its `SaveOptions` (stage 08 passes it), `Editor.CompleteSave`; meanwhile the window lets nothing edit the text or move the caret (stages 07 and 08). `SaveError` `AccessDenied` and `InUse` are the cases in which Ctrl+S opens Save As (R-030, stage 08), `AccessDenied` also for a file that can be written but not replaced as it was (ADR 0049), and either for one that cannot be replaced at all, which Notepad saves (ADR 0050); `TooLarge`, a file that would be over 4 GiB in the encoding chosen, shows string 7, the owner's answer after the code review (R-052, ADR 0048, stage 08). Before a save in ANSI, stage 09 asks `DocumentSaver.HasCharactersAnsiCannotHold` (string 27); a character Windows would turn into a look-alike (`ă` to `a`) counts as one ANSI cannot hold and is written as `?`, and what Notepad does with such a character alone is not measured: stage 09 measures it. `IClipboard` is in `Core.Editing`; `SetText` gives false when the clipboard is held, and Cut then keeps the text. Stage 05's double click gives `SelectWordAt` the position nearest the click, which at a word's start selects the word before it, as Notepad does. Stage 13: a single Replace leaves the new text selected when there is no next match, after string 6; `Editor.ReplaceAll` takes the new text's `PieceTree`. V-003 is 7.0 s, the disk's own time, on a warm cache. On 2026-12-20 the first V-001 and V-002 of the day took 7.9 s and 0.97 s, the files probably not cached, which stage 15 should know. |
| 05 | Text area | Opus | 2026-12-20 | Whoever puts another text in the editor (stages 08 and 09) calls `EditorView.EnsureCaretVisible` after it, or the view keeps the line it showed; while a text goes on over a file just saved whose scan has not passed the top line, the view keeps its place by position, which typed text saved in another size can move by some lines (stage 08). `TextArea.Press` drops the `EditResult` of an edit: string 7 for `TooLarge` is stage 08's to show (R-052, R-054). A read of the held file that fails while the rows are drawn is caught nowhere yet (stage 08). `TextArea` takes Ctrl+A, C, V, X and Z itself, which stage 07 gives its menu's commands; Alt+Backspace, Ctrl with the wheel (zoom, `TextArea.SetFont`) and the tilted wheel (`EditorView.ScrollColumns`, 3 a notch) are stage 07's. The palette `Light.xaml` is merged in `App.xaml`; a new colour is a key in `ThemeKeys`, in every palette and in `ThePaletteLight_HoldsEveryKey_InWindowsColours`. Stage 06 replaces `EditorView.MaxRowChars`, and finds that a row's `ReadRow` scans its whole line for the end on each edit. The horizontal range of a text over 1 Mi positions is the widest row shown so far, not the longest line (stage 06 or 15). Stage 14: a wrapped row ends where no line does, while `ViewRow.Next` and `EditorView.Back` go by lines. Stage 19 settles the differences from Notepad in `docs/design/text-area.md`, "Where it differs from Notepad". The owner's answer after the code review (2026-12-21): WPF is asked where each glyph run starts, as adding up widths drifts a pixel at 175, 225 and 350 % (ADR 0051); a row of 4,000 characters of many short runs then takes up to 820 ms, which stage 06 may shorten. Right-to-left text inside a row stays as it is, and a difference from Windows' order of it is a departure (ADR 0052). |
| 06 | Long lines | Opus | 2026-12-21 | A line over 8,192 positions is long: its row holds a stretch around the view (`ViewRow.IsLong`, `LayoutStart`, `LayoutX`), which `TextArea` places at `LayoutX - HorizontalOffset`; `EditorView.MaxRowChars` is gone. `EditorView.CaretColumn` gives the status bar's column (stage 07). `TextArea` sets `EditorView.Post` to `Dispatcher.BeginInvoke`: the map of a line over 1 MiB, or with much text to shape, is made on a worker, and meanwhile `EditorView.IsWaiting` shows the wait cursor; a click on a row that waits does nothing, and the moves by rows pressed meanwhile are done when the maps come: stage 08 calls `EditorView.ForgetWaitingMoves` before `Editor.PrepareSave`. `Editor.Changed` now says where the text changed (`EditorChangedEventArgs.Edit`); whoever adds an edit to `Editor` passes its range, or null when the text may have changed anywhere or, as after a save that reads it anew, has other positions. `FileText.LongestLine` (the scan) sets the horizontal range of a text over 1 Mi positions. Stage 14: Word Wrap needs rows of a long line that the walk does not give yet; `LineMeasurer` walks by position and by x. Stage 15: V-004 is in-process, warm, in Consolas; the program's End, a cold cache and a proportional font are its own; `Back` and `LineStart` still read a long line back to its start (Page Up below a 100 MiB line, Home on it: about 25 ms); the scan now counts the longest line, and V-001 stayed within its figure (1.57 to 1.90 s under load); V-003 drifted on `main` as on this branch under another session's load (`docs/validation.md`, 2026-12-21). In a long line right-to-left words are ordered word by word, a departure under ADR 0052, not for stage 19. The first map in a process ran 4 to 8 times as slowly while the JIT had not optimised the framework's scans: hot loops that run before the user waits are compiled optimised at once (`PlainAscii`). |
| 07 | Main window | Opus | 2026-12-22 | `WindowModel` makes the window's `Editor` and `EditorView` and takes the services as `WindowServices`, to which stage 08 adds `IFileDialogs` and `IMessageBoxes`; `MainWindow(WindowServices)` is the tests' constructor. `Execute` drops each edit's `EditResult` (string 7 is stage 08's), and New, Open, Save, Save As, Page Setup, Print, Find, Find Next, Find Previous, Replace, Go To, Word Wrap, Font and About do nothing until their stages add their cases; Exit raises `CloseRequested`, which closes at once until stage 08 puts the save prompt before it; New Window already starts the program again. The zoom and the status bar's visibility are the model's (`Zoom`, `IsStatusBarVisible`), not saved until stage 10; the zoom reaches the text area as `TextArea.SetZoom`, the font stays `SetFont`'s (stage 16). The status bar's first part is `StatusBarTexts.Message`, empty until stage 13 puts strings 54 and 55 there. `IsWordWrapOn` (stage 14) greys Go To. The Options menu goes into `MenuDefinition.MenuBar` between View and Help (stage 11), and every palette needs the 34 keys this stage added to `ThemeKeys` (menus, status bar, scroll bars, `HitArea`, transparent, for parts the mouse must hit), which `ThePaletteLight_HoldsEveryKey_InWindowsColours` lists. `MenuPlacement` and the templates count in pixels at 100 % (stage 19). The text area is a document named `Text Editor` for UI Automation, without a text pattern, and a menu opened from the keyboard highlights its first enabled item, not a grey one as Notepad's (stage 20). The owner accepted R-075 (2026-12-22): the context menu leaves out `Open IME` and `Reconversion`, a departure ADR 0054 lists, so stage 21 adds no item to it. Search with Bing's escaping is measured (R-034, the reference). Stage 05's tilted wheel scrolls across over the text area (`WM_MOUSEHWHEEL`, `TextArea.Tilt`). Stage 19 takes the menus' drop shadow, and a menu with no room below or right of its item, which slides over it where Windows' opens above or left (`docs/design/window-model.md`, "Where it differs from Notepad"). The owner's desktop has another program's window over part of the screen: `DesktopInput` refuses a mouse action where the program's window is not on top, and the desktop tests place the window where the fixtures put Notepad's. |
| 08 | Message boxes and file flows | Opus | 2026-12-22 | The flows are `WindowModel.Files.cs`, one at a time (`InFlow`): a stage that adds one (a dropped file, stage 09; the command line; Word Wrap or Replace All with the runner, stages 13 to 15) runs it through `InFlow`, and long work through `TryWork`, which shows string 7 when memory runs out. `IBackgroundRunner.Run(work)` gives the result back and takes the window's messages meanwhile; while `IsBusy` the text area takes no input. Every message of the plan has its factory in `Messages` but `Size must be a number.` (stage 16), strings 11, 12, 25 and 28 (stage 18); the first button of a `Message` is the default one. Notepad never shows strings 1 and 14 for a file error: string 26, or Windows' text (`Messages.WindowsError`). Stage 09: `StockFileDialogs` is WPF's; Notepad's Save As asks about an existing file in Windows' `Confirm Save As`, and neither of its dialogs refuses a file another program holds, as WPF's Open does; `ShowOpen` and `SaveAsRequest` carry no folder, as Notepad's dialogs open where Windows last used them; `R073_` exists already in `FileFlowTests`; what a full disk shows in Notepad was not measured. Stage 11: every palette needs the 17 keys of the boxes and buttons (`Box.*`, `Button.*`), and `Buttons.xaml` is the template of every button. Stage 12: a `BoxWindow` has a title bar to darken too. Stage 19: the boxes' layouts are at 100 %, and how far off the monitor's centre they open was measured on 1920 x 1080 alone. Stage 20: Ctrl+C in a message box copies its text in Windows'. A scratch program can measure Windows' own dialogs, and Notepad's copy, on a desktop of its own (`CreateDesktop`), with nothing on the owner's; WPF runs there but draws nothing. The desktop tests answer the save prompt when they end (`AppProcess.Dispose`), and read fixtures through `Fixtures`. |
| 09 | Open and Save As | Opus | 2026-12-23 | `dumpbin -disasm` on `notepad.exe` shows in a second what it calls: read it before measuring, as stage 18 for printing. `App.OnStartup` opens the window and gives it `CommandLine.Parse(Kernel32.GetCommandLine())` (`WindowModel.StartWith`); `/p` and `/pt` give `StartAction.Print` and `PrintTo` with the path, whether it was quoted, the encoding and the printer, and end the program until stage 18, which resolves the path as `PathAtStart` does and finds in the reference what Notepad's code does with them. The stage that reads the settings (10) puts the window's place before `window.Show()`; string 2's Cancel closes the window through `CloseRequested`, as Exit does, while Notepad ends without writing its settings. `IShell.AddToRecentFiles` is called for every file that shows (R-079), and one that starts with `.LOG` gets the time and date there (R-081). `SaveRequest.LosesCharacters` has the text read anew from the saved file (R-025, ADR 0056). R-080, the text kept when Windows restarts the program, is a draft for a stage of its own after these: until it has one, stage 23 finds a requirement neither `implemented` nor `dropped`. Windows' dialogs always start in Documents on the reference machine, where the list of recent files is off; elsewhere Windows remembers the last folder. The real mouse has dropped nothing on the window yet. The 22 desktop tests passed in one run, `R033_`, red once in stage 08, among them; a new one goes through `FileDialogs.Choose` to name a file in a dialog, and reads a list's selection while it is closed. Stage 19: the file dialogs at other scalings. |
| 10 | Settings | Opus | | |
| 11 | Themes | Opus | | |
| 12 | Title bar | Opus | | |
| 13 | Find, Replace, Go To | **Fable** | | |
| 14 | Word Wrap | **Fable** | | |
| 15 | Large files | **Fable** | | |
| 16 | Font dialog | Opus | | |
| 17 | About and icon | Opus | | |
| 18 | Printing | Opus | | |
| 19 | Scaling and fidelity | Opus | | |
| 20 | Narrator and keyboard | Opus | | |
| 21 | Input methods | Opus | | |
| 22 | Installer | Opus | | |
| 23 | Acceptance | Opus | | |

## What deviated

(filled at the wrap-up of stage 23; each stage file has its own)
