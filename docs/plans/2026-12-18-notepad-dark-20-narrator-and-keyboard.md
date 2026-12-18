# 2026-12-18 Notepad Dark, stage 20: Narrator and the keyboard

Branch: `feature/Make-the-text-area-readable-by-Narrator`. Needs: 19. Closes: R-061.
Read first: R-061; ADR 0042 ("Consequences": the UI Automation text provider);
`docs/design/text-area.md`, `docs/design/text-model.md`, `docs/design/app-windows.md`.

## Goal

Every command is reachable from the keyboard, and Narrator reads the menus, the dialogs'
controls and the line at the caret, also in a text of 4 GiB. ADR 0042 gives the text provider
a stage of its own, feasibility first.

## Measure first

A scratch WPF program with a custom element over three lines of text, whose automation peer
implements `ITextProvider` and `ITextRangeProvider` with ranges that hold `long` positions:

1. A UI Automation client (the calls a screen reader makes) gets the selection, expands it to
   the line and reads `gamma`; it is told when the caret moves
   (`AutomationEvents.TextPatternOnTextSelectionChanged`).
2. Narrator, turned on by the owner or by the session with the owner's word: it reads the line
   when the caret moves up and down, the character when it moves left and right, and the word
   with Ctrl. If it needs more than the text pattern (a value pattern, a system caret made
   with `CreateCaret`), find out what and add it.
3. A range at a position above 2^31, and `GetText(-1)` on a range of 3 GiB: the provider
   answers with a bounded text (at most 1,048,576 code units) and never builds the whole.

If Narrator cannot be made to read the line this way, stop and report what it does read.

## Design

Core, `NotepadDark10.Core.Editing`:

- `TextRangeModel`: two positions over a document, with the moves a text range needs, by
  character (caret stop), word, line, page and document: expand to a unit, move by a count of
  units, move one end, compare, find a text (stage 13's searcher), the text of the range up to
  a limit. Lines are the document's lines, or the rows when Word Wrap is on.

App:

- `TextAreaAutomationPeer`: control type and name as Notepad's text area reports them
  (`Inspect`-like reading in stage 01's fixture), the text pattern over `TextRangeModel`:
  the selection as one range, the visible ranges and the bounding rectangles from
  `EditorView`, `RangeFromPoint` through `HitTest`, `ScrollIntoView`, `Select`; attributes:
  the font's name and size, read-only false, the rest not supported. It raises the selection
  and text-changed events from `Editor.Changed`.
- Dialogs and menus: every control has its name (from its label), its access key and the
  automation ID of the reference's template; the status bar's parts are readable texts.
- Access keys are underlined as Windows says (while Alt is held, by default): the templates
  follow WPF's keyboard cues, which follow Windows' setting.

## Steps

1. Tests first, red. Core: `TextRangeModel` on `alpha beta` / `gamma` / `delta alpha`: each
   unit expanded from each position, moves by 1, -1 and past the ends, across CR LF, with a
   position above 2^31 on a fake document, the bounded text. `R061_` every item of every menu
   has an access key, unique in its menu; every control of every dialog has an access key or
   a place in the tab order, and a name.
2. In-process UI tests, red: the peer's pattern on the sample text: the selection, the line
   at the caret, the rectangles of a selection of two lines equal to `EditorView`'s.
3. The code.
4. `Category=Desktop`, as a UI Automation client: R-061's example (the caret moved to line 2,
   the line read is `gamma`); the selection event arrives after an arrow key; each menu's
   items and each dialog's controls are read with their names; the status bar's parts.
5. With the owner listening to Narrator: the cases of measure 2 in the program, a menu, the
   Find dialog, a message box. The answers quoted in the report.
6. `docs/design/accessibility.md` with its row. `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- The owner's listening, case by case; without it R-061 stays `accepted` and the Progress row
  says what waits.
- R-061 set to `implemented`.

## What deviated

(filled at wrap-up)
