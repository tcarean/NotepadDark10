# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in `Directory.Build.props`.

## [Unreleased]

### Added

- NotepadDark10, a completely empty console application for now, on .NET 8 (ADR 0038): `notepaddark10`,
  run with or without arguments, writes nothing and exits with code 0 (R-001). `NotepadDark10.Core`
  will hold the logic; `NotepadDark10.Cli` is the entry point.
- The development process, NotepadDark10's own (ADR 0037): the gate `scripts/verify.ps1`; the git
  hooks `pre-commit`, `pre-merge-commit` and `commit-msg`, installed by
  `scripts/install-hooks.ps1`; the Claude Code commit gate, edit tracking and Stop gate; the
  skills `/new-feature`, `/wrap-up`, `/validate`, `/docs-health`, `/mutate` and `/release`; the
  `docs-auditor` agent; decision records 0001 to 0038; and the tests of the scripts,
  `tests/NotepadDark10.ProcessTests`, which the gate runs when the scripts change, in CI and at a
  release.
- The text model, `NotepadDark10.Core.Text`, not yet shown by a window: files of up to 4 GiB in
  ANSI, UTF-8 and UTF-16, their encoding detected as Notepad does (Windows' `IsTextUnicode` with
  Notepad's own rule, ADR 0046), invalid UTF-8 shown with as many `�` as Windows gives, typed text
  in a piece tree, and lines and characters counted by a background scan (R-028, R-029, R-052,
  R-053, R-059 in part). The first validation cases, V-001 and V-002, measure the scan of
  `big-1g.txt` (1.65 s) and `one-line-100m.txt` (0.17 s) on a warm cache.
- The editing model, `NotepadDark10.Core.Editing`, not yet shown by a window: typing, deleting,
  word moves, cut, copy and paste, and one level of undo, each as measured in Notepad, and a save
  that replaces the file only once the new one is whole (R-025, R-029, R-031 to R-033, R-040,
  R-052, R-054 and R-056 in part). After saving a file over 256 MiB, an edit that took out more
  than 128 MiB can no longer be undone (ADR 0047). A save that would write more than 4 GiB is
  refused (ADR 0048), and so is one that cannot replace the file with the permissions it had, or
  that names a stream of a file (ADR 0049), or whose file can be written but not replaced: the user
  may not delete it or add files to its folder, or another program holds it (ADR 0050). V-003
  measures the save of `big-1g.txt` after one edit (7.0 s).
- The text area: the window shows an untitled text and edits it with the keyboard and the mouse as
  Notepad does with Word Wrap off, in Consolas 11, with both scroll bars (R-040, R-041; R-006,
  R-010, R-042 and R-054 in part). Nothing opens or saves a file yet.
- Lines of any length: a line over 8,192 positions is laid out only around what is shown and found
  along through places kept every 64 KiB, so End, clicks, the selection and the horizontal scroll
  bar reach anywhere along it (R-058 in part, which stage 15 closes in the program). The map of a
  line over 1 MiB, or with much text to shape, is made on a worker while the window stays live,
  with the wait cursor. The
  horizontal bar of a long text follows the file's longest line, which the scan now counts. V-004
  measures End on `one-line-100m.txt` (0.045 s). In such a line, words written from right to left are
  ordered word by word.
- The main window: Notepad's menu bar (File, Edit, Format, View, Help with About alone), the text
  area's context menu, every accelerator but F1, and the status bar with the line, column, zoom,
  line end and encoding, in Notepad's sizes and Light colours to the pixel at 100 %. Undo, Cut,
  Copy, Paste, Delete, Select All, Time/Date, Search with Bing, the zoom (keys, menu and Ctrl with
  the wheel, 10 % to 500 %), View > Status Bar, New Window and Exit work; the other commands do
  nothing yet (R-009, R-012, R-032 to R-034, R-039, R-045, R-075; R-006, R-008, R-010, R-011,
  R-046 and R-071 in part). Search with Bing escapes the selection as Notepad does, measured. The
  context menu leaves out the input method items Windows adds to Notepad's (ADR 0054).
- Files: New, Open, Save and Save As work, and closing a window with changes, or Windows ending the
  session, first asks to save them (R-004, R-020, R-026, R-029 to R-031, R-077, R-078; R-015, R-022,
  R-025, R-052, R-054, R-056 and R-073 in part). The save prompt and Notepad's messages are
  the program's own windows, sized by the rules measured for Windows' and within 2 px of Notepad's.
  A file that cannot be opened or saved shows what Notepad shows, string 26 or Windows' text for the
  error; a save that fails while it writes, as on a full disk, shows the real error, where Notepad
  shows the text of none (ADR 0055). Files over 16 MiB are
  opened and saved while the window stays live. V-003 now measures the window's own Save (9.0 s).
- Notepad's Encoding list in Windows' Open and Save As dialogs, in the same place and with the same
  items, and `.txt` added to a name as in Notepad (R-022, R-025, R-028). A file opens from the command
  line, its path with quotes or without, with `/a` and `/w` for its encoding, and is offered to be created
  when it does not exist (R-072; R-023 in part, printing being left); so does a file dropped on the window
  (R-024). Each file opened joins Windows' recent files (R-079), and one that starts with `.LOG` gets the time
  and date at its end, as in Notepad (R-081). Saving in ANSI a text ANSI cannot hold
  writes the look-alikes Windows gives, `a` for `ă`, and the window then shows what was saved (R-025,
  ADR 0056). Open examines the whole file for its encoding, where Notepad's goes by the first 1,024 bytes
  (ADR 0057). R-021, R-073 and R-074 are complete.

### Changed

- NotepadDark10 is a WPF application on .NET 10 for x64 Windows (ADR 0041): `NotepadDark10.exe`
  shows one window titled `Untitled - Notepad Dark for Windows 10` (R-004), and closing it
  ends the program. The release publishes it for `win-x64`, framework-dependent for now.

### Removed

- The console program `notepaddark10` and its project `NotepadDark10.Cli`; R-001 is dropped.

### Internal

- Task branches are named after the kind of task, `feature/`, `fix/` or `chore/`, instead of
  `claude/`; the Claude commit gate lets the assistant commit on those three, and `pre-commit`
  refuses a session's commit on them in the main checkout (ADR 0039).
- Every C# and XAML source file starts with the licence notice, which `LicenceNoticeTests` checks
  (ADR 0043). The tests that need WPF are in `tests/NotepadDark10.UiTests`; those that start the
  program on the desktop, and the figures, generators and installer tests, stay out of the gate
  (ADR 0044).
