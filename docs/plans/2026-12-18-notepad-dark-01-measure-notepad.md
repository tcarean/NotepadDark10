# 2026-12-18 Notepad Dark, stage 01: measure the open facts of Notepad

Branch: `chore/Measure-the-open-facts-of-Notepad`. Needs: nothing. Closes: no requirement.
Read first: `docs/notepad-reference.md` whole; in `docs/requirements.md`, every row with
"(to measure)".

## Goal

Every fact of Notepad the later stages build on is in `docs/notepad-reference.md`, measured on
the reference machine, and the requirements no longer say "(to measure)" for it. The facts of
printing wait for stage 18 and those of Explorer for stage 22: they need a printer and the
virtual machine.

## How to measure

- Notepad (`C:\Windows\System32\notepad.exe`) is started on scratch files in the session's
  scratch folder and **killed** at the end of each run, never closed: closing writes its
  settings (`HKCU\Software\Microsoft\Notepad`), which are the owner's. Nothing under that key is
  written, exported or restored.
- Read through UI Automation, from a small console program kept in the scratch folder, not in
  the repository: `System.Windows.Automation` gives each control's name, automation ID (the
  Win32 control ID), bounding rectangle, enabled state and text, and menu items through
  ExpandCollapse and Invoke. Do not read another process's memory and do not send it
  cross-process messages that need a buffer (`SB_GETTEXT`, `EM_GETLINE`): Windows Defender
  blocked that on 2026-12-18.
- Screenshots: `PrintWindow` on Notepad's own windows only, saved as PNG. Colours and pixel
  distances are read from them.
- Keys and clicks go through `SendInput` when UI Automation cannot do the action. Tell the owner
  before the first one: the desktop is in use for the length of the run.
- A fact that cannot be measured this way is listed for the owner to read off the screen, with
  the exact steps; it stays in "To measure" until then.

## What to measure

Each line becomes a sentence or a table row in `docs/notepad-reference.md`, in the section it
belongs to, with the date. The requirement that waits for it is named.

Main window and text area:

1. The reference screenshots and rectangles at 100 %: the main window (empty; with the test
   text `alpha beta` / `gamma` / `delta alpha`; with every menu open), and each dialog: Find,
   Replace, Go To Line, Font, Page Setup, About, the save prompt, and each message box below.
   For every window: its size, its client size, and each control's rectangle relative to the
   client area, text, control type and automation ID (R-006; stage 20 reads the types).
2. The face and size the dialogs are drawn in (Microsoft Sans Serif 8 pt expected), and the
   status bar's and menus' font.
3. In the text area with Consolas 11: the character advance and the line height in pixels, the
   left and top margins before the first character, the caret's width, how the end of a line
   shows when the line end is selected, and the selection's colours with and without focus
   (while the Find dialog has the focus).
4. The scroll bars: which are shown with Word Wrap off and on, and how they look when the text
   fits (hidden or disabled); the wheel's step; the horizontal bar's range against the longest
   line.
5. The status bar: its parts' widths, their order, what the first part shows, where strings 54
   and 55 appear, and how the parts behave in a narrow window (R-046).
6. Zoom: the percentages reached by Ctrl+Plus and Ctrl+Minus from 100 %, the least and the
   most, and the wheel's step with Ctrl (R-045).
7. The colours of Light, sampled from the screenshots on the default Windows theme: menu bar,
   menu bar item under the mouse and open, popup menu, its border, item under the mouse, grey
   item, separator, check and radio marks, status bar and its dividers, scroll bar track, thumb
   (idle, under the mouse, dragged) and arrows, dialog background, button (idle, under the
   mouse, pressed, default, disabled), edit box and its border (idle and focused), check box,
   radio button, group box, link (R-014, stage 11).

Keys and editing:

8. Caret stops: by a combining sequence (`e` then U+0301), by a surrogate pair, by CR LF.
   Ctrl+Left and Ctrl+Right on `alpha.beta, gamma  delta`; what a double click selects there
   (R-040). Ctrl+Delete. What Home does on an indented line.
9. Undo: what one "run of typing" is (whether a space, Enter, Backspace or a caret move ends
   it), whether Backspace runs and Delete runs are one step, and whether the title's `*` goes
   away when Undo brings the saved text back (R-032, R-004).
10. Tab stops in a proportional font (Arial 11): the x of `b` in `a`, tab, `b`, and the width a
    tab stop is counted in (R-041).
11. Time/Date: what F5 types, with the Windows region as it is (R-039).
12. The context menu: its items, which are grey with no selection, with a selection and with
    everything selected, and whether `Search with Bing...` is there (R-012).
13. Search with Bing: the address, read from the command line of the process Notepad starts (or
    from the strings of `notepad.exe`) (R-034, R-071).

Find, Replace, Go To:

14. Find and Replace with `Match whole word only` hidden: do the rows below move up; the
    prefill of `Find what` (the selection, its longest length, a selection of several lines).
15. Without Match case, which pairs match: `é` and `É`, `ß` and `SS`, `i` and `İ`, `ǆ` and `ǅ`
    (R-036).
16. Replace All: where it starts (the caret or the top), what Wrap around changes, where the
    caret and the view are afterwards, and what Undo restores (R-037). Replace with a selection
    that does not match.
17. Go To Line with 0, with an empty box, with a number of 10 digits; where the caret's column
    and the view end up (R-038).
18. With Word Wrap on: what `Ln` and `Col` count, rows or lines (R-043); where a line breaks:
    after spaces only or after other characters too, what happens to the spaces at the break,
    and to a word longer than the width.

Files:

19. Encodings without a byte order mark: what `Auto-Detect` shows for an empty file, ASCII
    alone, valid UTF-8, invalid UTF-8, UTF-16 LE and UTF-16 BE of ASCII text, and one NUL byte
    in ASCII text (R-028). How many `�` an invalid UTF-8 sequence of 1, 2 and 3 bytes shows.
20. Line ends: a file that mixes CRLF, LF and CR, what the status bar shows, where lines break,
    what Enter inserts and what Save writes (R-029).
21. The command line: a name without an extension that does not exist, and one that does; a
    path with spaces, quoted and not; a path that does not exist, and what Yes, No and Cancel
    do to string 2; whether `/a` and `/w` still pick an encoding (R-023).
22. Save As: the Encoding list (`Auto-Detect` expected absent), the name offered for an
    `Untitled` text and for a named one, and which names get `.txt` with each filter (R-025).
    Where the Encoding list sits in Open and in Save As (screenshots, stage 09).
23. Drag and drop: one file; two files at once (R-024).
24. Every message box that can be provoked: strings 1 (a file held without sharing), 2, 6, 8 (a
    sparse scratch file larger than Notepad opens), 13, 14 (a read-only file), 15, 26 (a scratch
    file whose permissions deny reading), 27 and 31. For each: icon, buttons, default button,
    sound, its size for a short and for a long path, and where the text wraps (R-006, R-015).
25. The window: what is saved when it closes maximised or minimised; where New Window opens
    (R-051, R-021).

About and Font:

26. The About window: the banner's size, and the position, size and colour of what is in it
    (R-047).
27. The Font dialog: the sizes listed, the least and the most accepted when typed, the families
    listed (the whole list, kept as a fixture for stage 16), the style names of Consolas, Arial
    and Segoe UI, and the Script names of Consolas (R-044).

## Steps

1. Build the scratch measuring program; prove it on fact 1 for the main window.
2. Measure facts 1 to 27; for each, keep the raw output in the scratch folder until the stage
   is merged.
3. Write `docs/notepad-reference.md`: each fact in its section, "How each part was measured"
   extended, and the "To measure" list cut down to what stages 18 and 22 measure.
4. `docs/requirements.md`: replace each "(to measure)" the facts settle with the fact. A fact
   that contradicts what a row assumed (the format of R-039, the `Ln` of R-043) changes the
   row's wording and its example; list every such change in the report. A fact that adds
   behaviour no row has (`/a` and `/w`, for one) is a new row, `draft`, for the owner.
5. Fixtures, with `scripts/check-testdata.ps1 -Update`: under `tests/testdata/fixtures/`, one
   JSON file per window, `notepad-<window>.json`, with the rectangles of fact 1, and
   `notepad-font-families.json`. The manifest's entry says which requirement each demonstrates.
   The screenshots go where the owner decides (the overview's table): by default
   `tests/testdata/large/notepad-reference/`, listed in the manifest as `large`.
6. `tests/testdata/README.md`: say what the `notepad-*` fixtures are and how they were made.

## Verification

- The gate green (`RepoInvariantTests` reads the manifest; `check-testdata.ps1` the hashes).
- Every item of the old "To measure" list is either answered in the reference, with the method
  and the date, or named in the list that remains with the stage that measures it.
- `Grep` for "(to measure" in `docs/requirements.md` finds only R-023's `/p` and `/pt`, R-048
  and R-049.
- The report lists: every requirement row whose wording changed and why; every fact that could
  not be measured; every difference between a fact and what this plan assumed, with the stage
  file it touches.

## What deviated

- **A copy of Notepad.** The owner's Windhawk loads a mod, `notepad-dark-mode`, into every
  `notepad.exe` and redraws it dark, so the windows and colours were measured on a byte-identical
  copy run from the scratch folder under another name. The copy differs in one case found:
  Search with Bing starts nothing, so its address was read from `System32\notepad.exe`; the
  checks repeated on both agreed.
- **No `SendInput`.** The workstation was locked for the whole run, so every key, click and
  menu went to Notepad as posted window messages (`docs/notepad-reference.md` says how); the
  desktop was never taken. Hover, pressed and dragged colours, which need a real mouse, were
  drawn from the same visual style with `DrawThemeBackground` instead of sampled from Notepad.
- **Not measured** (in "To measure", each with the stage that needs it): drag and drop (fact 23)
  and what Notepad saves when it closes (fact 25), both for the owner; strings 1, 13, 14 and 15,
  which no case tried provoked; the escaping of the Bing address; which names get `.txt` with
  `All Files`. Printing and Explorer wait for stages 18 and 22, as planned.
- **Facts that contradict the requirements or this plan:** a file held without sharing shows
  Windows' own text, not string 1, and Ctrl+S on a file that cannot be written opens Save As,
  not string 14 (R-030, stage 08); Page Setup hides `&Printer...` and starts with an empty
  header and footer, not `&f` and `Page &p` (R-048, R-049, stage 18); Notepad refuses files of
  1 GiB and more (string 8), while R-052 keeps 4 GiB for Notepad Dark; Find matches by Windows'
  locale comparison (`ß` finds `ss`), more than letter case (R-036, stage 13); the context menu
  greys Select All when all is selected and has no Search with Bing (R-012, stage 07).
- **New behaviour, put to the owner as draft rows:** `/a` and `/w` (R-072), the box Notepad
  shows after Cancel in string 27 (R-073), and NUL bytes written back as spaces (R-074). The
  owner took the recommendations on 2026-12-18: all three accepted, R-073 and R-074 as
  departures from Notepad (ADR 0045).
- **After the code review:** R-022's filter text took Notepad's two spaces; R-030's string 14
  and R-034's escaping, unmeasured, carry "(to measure)" for stages 08 and 07, so the grep of
  "Verification" finds them too; the matching rules with Match case on were measured; and the
  input method items of the context menu went to the owner as draft R-075 (recommended: leave
  them out).
- **After the review loop:** the menu bar was read again, since `GetMenuState` gives a
  submenu's item count in its high byte and File's 10 items had read as a separator; `/W` was
  measured (as `/w`); fact 19 asked for no rule of UTF-16 LE without a mark, so R-028 says the
  check comes first and leaves the rule "(to measure)" for stage 03, as R-024, R-025's
  `All Files` and R-032's cut, paste and replace now do for theirs; string 37 shows after one
  more space; the Font dialog's link has no access key; R-025 offers no name for a path written
  with `/`, as Notepad; the main window fixtures mark the text area's text as not read.
- **After the second review loop:** the context menu's items in order are back under their own
  heading, which stage 07 reads; string 7's box went to "To measure"; Home had been measured
  with the owner's Word Wrap on, so it was measured again with Word Wrap off, and Home and End
  on wrapped rows (a middle row, a line's last row, a line of one row, Home after End) were
  measured for R-043; R-015 no longer names a printer dialog Page Setup
  does not have, and ADR 0042 carries a dated note on it; the after-Cancel box's fixture
  demonstrates R-073; the overview's Progress row names the later plans the facts contradict
  (stages 03, 04, 05, 07, 08, 09, 10, 13, 14, 16 and 18).
- **After the third review loop:** R-046 closes in stage 13, which shows strings 54 and 55, not
  in stage 10; stages 07 and 09 close R-075 and R-072 to R-074 in their own files too; R-044
  takes a typed size of 1 to 5000 as Notepad, and what a size outside that range does went to
  the owner (overview, "The owner's part"), after stage 16 measures Notepad's largest size and
  a size the zoom brings under 1 px, as did F3 with no saved search text (R-036), so R-036
  (stage 13) and R-044 (stage 16) carry a "(to measure" note again, listed with the others in
  the overview's Progress row; that row names stage 13's match lengths, windows and empty
  hits, stage 03's `InUse`, stage 09's unknown extensions and stage 21's R-075; R-073 keeps a
  file the save would have replaced, and R-074's example uses the measured bytes.
- **Screenshots** are outside git, in `tests/testdata/large/notepad-reference/`, the default the
  overview recommends, which the owner took (ADR 0045).
