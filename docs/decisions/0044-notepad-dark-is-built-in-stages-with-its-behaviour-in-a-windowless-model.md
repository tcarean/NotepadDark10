# 0044. Notepad Dark is built in stages from one plan, with its behaviour in a windowless model

Date: 2026-12-18
Status: accepted 2026-12-18

## Context

The specification (R-002 to R-071, ADR 0041, ADR 0042, ADR 0043) asks for a text area of the
program's own, nine windows drawn by the program, nine themes, files of up to 4 GiB with
measured figures, printing and an installer. The owner asked for an implementation plan
detailed enough for Opus to carry out, one session after another from the same short prompt,
and the owner's rule is one task per session. ADR 0041 left the projects' names and the move of
the tests to the plan; ADR 0042 asked for a stage of its own, feasibility first, for five
parts. `RepoInvariantTests` reads the `R###_` names of its own assembly alone, and the gate
runs every test at every commit, twice for the assistant's. A test that drives a real window
takes the keyboard and the mouse of the one desktop the owner works on. No design below was
measured yet: this record fixes how the work is cut and where the code goes, not what the
measurements will say.

## Decision

- **23 stages, one plan file each** (`docs/plans/2026-12-18-notepad-dark-NN-<slug>.md`), and an
  overview every session reads first, which holds the order, what each stage closes, the
  owner's part and a Progress table filled at each wrap-up. A stage is one task: one session,
  one branch, one merge. Its file is its approved plan, so a session plans again only what its
  measurements changed.
- **Each stage measures before it builds**: the facts of Notepad it needs, and a feasibility
  test for a part that may not work. The designs in the stage files are proposals; the stage
  that builds one records what it measured in a design note, and writes an ADR when the
  measurement changes the design or the owner takes a choice.
- **The window's behaviour is a model in `NotepadDark10.Core`**, as ADR 0002 foresaw: the
  text, editing, layout arithmetic, search, the flows of the File menu, what is enabled, the
  title and the status bar's texts, with the outside world behind interfaces. The acceptance
  tests named after the requirements drive that model with fakes.
- **`src/NotepadDark10.App`** is the WPF project (`NotepadDark10.exe`), in place of
  `src/NotepadDark10.Cli`: views, control templates, Win32 and COM interop, and the
  implementations of Core's interfaces.
- **`tests/NotepadDark10.UiTests`** holds the tests that need WPF. Those that never take the
  keyboard or the focus run in the gate. The categories `Desktop` (the real program driven
  through UI Automation), `Validation` (the figures), `Assets` (generators) and `Installer`
  (the virtual machine) are kept out of the gate by `process.json`'s `testFilter`, and each
  stage runs the ones it names and pastes their output. A test named `R###_...` may live in
  either test project, and `RepoInvariantTests` reads both.
- **No new package**: UI Automation's client, printing, COM and JSON are in .NET 10 for
  Windows; a stage that wants a package or a tool asks first.

## Alternatives rejected

- **One task for the whole program, or one per menu.** The first cannot be reviewed or merged
  in pieces and would run for weeks in one conversation; the second splits what must be
  designed together (the text model, the text area) and joins nothing the owner can try.
- **All of Core first, then all of the windows.** The parts most likely to fail are in the
  windows (text widths, the Encoding list, the title bar, Narrator, input methods); they would
  be met last. The stages alternate, and each risky part starts with its feasibility test.
- **The behaviour in the windows' code-behind, tested through the windows.** Every acceptance
  test would then need the desktop, could not run at a commit, and would break with each
  change of a template.
- **A view-model framework or a UI test library** (CommunityToolkit.Mvvm, FlaUI, Appium). Each
  is a package for what a few classes over the framework's own types do here.
- **Every UI test in the gate.** Minutes at each commit, and the owner's keyboard taken at
  each; **none in the gate** would let a template or a layout break unseen until a stage's end.
- **The plan in one file.** Every session would read all 23 stages to carry out one.

## Consequences

- A session reads the overview and one stage file. What an earlier stage changed reaches a
  later one through the Progress table and the design notes, since plans are not rewritten.
- A requirement built over several stages stays `accepted` until its last stage, though tests
  named after it exist earlier.
- A requirement whose only tests are outside the gate (the figures, the installer) is guarded
  by runs someone must start: `/validate`, and the stage's own verification.
- `process.json`, `RepoInvariantTests`, `CLAUDE.md`, `README.md` and two skills change in
  stage 02, where the projects are made.
