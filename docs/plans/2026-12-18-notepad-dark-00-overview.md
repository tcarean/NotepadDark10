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
`implemented`; a requirement built over several stages closes in the last one.

| No. | File | Branch | Closes | Needs |
| --- | --- | --- | --- | --- |
| 01 | `-01-measure-notepad.md` | `chore/Measure-the-open-facts-of-Notepad` | none | none |
| 02 | `-02-wpf-application.md` | `feature/Make-the-solution-a-WPF-application` | drops R-001 | none |
| 03 | `-03-text-model.md` | `feature/Build-the-text-model` | none | 01, 02 |
| 04 | `-04-editing-model.md` | `feature/Build-the-editing-model-and-save` | none | 03 |
| 05 | `-05-text-area.md` | `feature/Build-the-text-area` | R-040, R-041 | 04 |
| 06 | `-06-long-lines.md` | `feature/Lay-out-long-lines` | none | 05 |
| 07 | `-07-main-window.md` | `feature/Build-the-main-window` | R-009, R-012, R-032, R-033, R-034, R-039, R-045 | 06 |
| 08 | `-08-message-boxes-and-file-flows.md` | `feature/Add-the-message-boxes-and-file-flows` | R-004, R-020, R-026, R-029, R-030, R-031 | 07 |
| 09 | `-09-open-and-save-dialogs.md` | `feature/Add-the-Encoding-list-to-Open-and-Save-As` | R-021, R-022, R-024, R-025, R-028 | 08 |
| 10 | `-10-settings.md` | `feature/Keep-the-settings` | R-027, R-046, R-050, R-051 | 09 |
| 11 | `-11-themes.md` | `feature/Add-the-themes` | R-008, R-013, R-014, R-016, R-017, R-018, R-019 | 10 |
| 12 | `-12-title-bar.md` | `feature/Darken-the-title-bar` | none | 11 |
| 13 | `-13-find-replace-go-to.md` | `feature/Add-Find-Replace-and-Go-To` | R-035, R-036, R-037, R-038 | 12 |
| 14 | `-14-word-wrap.md` | `feature/Add-Word-Wrap` | R-011, R-043, R-057 | 13 |
| 15 | `-15-large-files.md` | `feature/Meet-the-large-file-figures` | R-052, R-053, R-054, R-055, R-056, R-058, R-059 | 14 |
| 16 | `-16-font-dialog.md` | `feature/Add-the-Font-dialog` | R-044 | 12 |
| 17 | `-17-about-and-icon.md` | `feature/Add-About-and-the-icon` | R-047 | 12 |
| 18 | `-18-printing.md` | `feature/Add-Page-Setup-and-printing` | R-010, R-015, R-023, R-048, R-049 | 16 |
| 19 | `-19-scaling-and-fidelity.md` | `feature/Match-Notepad-at-every-scaling` | R-006, R-060 | 18 |
| 20 | `-20-narrator-and-keyboard.md` | `feature/Make-the-text-area-readable-by-Narrator` | R-061 | 19 |
| 21 | `-21-input-methods.md` | `feature/Type-with-input-methods` | R-042 | 19 |
| 22 | `-22-installer.md` | `feature/Build-the-installer` | R-002, R-003, R-005, R-062 to R-070 | 21 |
| 23 | `-23-acceptance.md` | `chore/Accept-Notepad-Dark` | R-071 | 22 |

The stages run in this order. "Needs" says what a stage builds on, for the day one is moved.

ADR 0042 asks for a stage of its own, feasibility test first, for five parts: the Encoding list
(09), the widths of a 100 MiB line (06), the dark title bar (12), Narrator's text provider (20)
and input methods (21).

## The owner's part

What only the owner can do or decide, by stage, so that it can be prepared ahead.

| Stage | What |
| --- | --- |
| 01 | Leave the desktop alone while Notepad is being measured. Decide whether the reference screenshots, which show Microsoft's program, are committed or kept outside git (recommended: outside, under `tests/testdata/large/`, with their hashes in the manifest; the measured numbers are committed). |
| 02 | Once: `scripts/install-hooks.ps1` in this clone (`core.hooksPath` was not set on 2026-12-18, so git's own hooks did not run). |
| 04 | Accept or change: after a save of a file over 256 MiB the window reads the new file, so an undo step is kept only when what it would put back is small enough to copy (the stage measures the size and proposes the figure). Notepad keeps its undo across a save. |
| 15 | For the figures on a cold cache (R-053, R-058): a restart before the run, or RAMMap run as administrator. Decide on any figure of R-028, R-054, R-057 and R-059 the measurements would change. |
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
left for a later stage, a choice the owner took.

| No. | Stage | Done on | For later stages |
| --- | --- | --- | --- |
| 01 | Measure Notepad | | |
| 02 | WPF application | | |
| 03 | Text model | | |
| 04 | Editing model and save | | |
| 05 | Text area | | |
| 06 | Long lines | | |
| 07 | Main window | | |
| 08 | Message boxes and file flows | | |
| 09 | Open and Save As | | |
| 10 | Settings | | |
| 11 | Themes | | |
| 12 | Title bar | | |
| 13 | Find, Replace, Go To | | |
| 14 | Word Wrap | | |
| 15 | Large files | | |
| 16 | Font dialog | | |
| 17 | About and icon | | |
| 18 | Printing | | |
| 19 | Scaling and fidelity | | |
| 20 | Narrator and keyboard | | |
| 21 | Input methods | | |
| 22 | Installer | | |
| 23 | Acceptance | | |

## What deviated

(filled at the wrap-up of stage 23; each stage file has its own)
