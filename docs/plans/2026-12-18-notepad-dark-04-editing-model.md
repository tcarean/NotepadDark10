# 2026-12-18 Notepad Dark, stage 04: the editing model and save

Branch: `feature/Build-the-editing-model-and-save`. Needs: 03. Closes: no requirement; builds
toward R-025, R-029, R-031, R-032, R-033, R-040, R-052, R-054 and R-056.
Read first: those rows; `docs/design/text-model.md`; in `docs/notepad-reference.md`, what stage
01 wrote on caret stops, words, undo runs and line ends.

## Goal

`NotepadDark10.Core.Editing` changes a document as a user would, with one level of undo, and
writes it to a file that replaces the original only when it is complete. Still no window.

## Measure first

1. `File.Replace` (Windows' `ReplaceFile`) over a file this process holds open for reading
   with `FileShare.ReadWrite | FileShare.Delete`: does it succeed, do the bytes stay readable
   through the held handle afterwards, and do the target's attributes, permissions and creation
   time survive? A hard link to the target: does it go on showing the old bytes (R-031)?
   This decides how a file over 256 MiB is saved over itself (below).
2. Saving a read-only file, a file in a folder without write permission and a file on a full
   volume (a small VHD is the owner's to make; without one, say so and test by fault
   injection): which call fails, with which error.
3. After step 4: the time to save `big-1g.txt` after one edit, warm (R-056's 15 s), and how
   much of the last edit's removed text can be copied at a save in under 0.5 s; that figure is
   the proposal for the owner's question below.

## Design

`Editor` (UI thread; one per window):

- State: the current `TextDocument`, `Caret` and `Anchor` (the selection is between them),
  `IsModified`, and at most one `UndoStep`.
- `UndoStep`: where the edit was, how long what it inserted is, the pieces it removed, the
  selection before and after, and its kind (typing, backspacing, deleting forward, other).
  `Undo()` puts the removed pieces back in place of the inserted ones and becomes its own
  inverse, so a second Undo redoes (R-032). An edit of the same kind right at the caret extends
  the step, as far as stage 01 measured that a run goes; anything else replaces it.
- Edits, each returning done, nothing to do, or too large: `TypeText(text)` in place of the
  selection; `InsertLineBreak()` (the document's line end, R-029); `Backspace()`;
  `DeleteForward()`; `DeleteWordBack()`; `Paste(clipboard)` with every CR LF, CR and LF of the
  clipboard's text made the document's line end (R-033); `Cut` and `Copy`;
  `ReplaceSelection(text)`; `ReplaceAll(tree)` for stage 13. Tab is `TypeText("\t")`; Insert
  does nothing (R-040).
- Limits: an edit after which the text, in the encoding it saves in, would be over
  4,294,967,296 bytes is refused (string 7, R-052); the size is the file's pieces in bytes plus
  the added text's size from the summary. `Cut` and `Copy` of more than 536,870,912 UTF-16 code
  units are refused (string 7, R-054) and change nothing.
- Moves, each with `extend` for Shift: by caret stop; by word (stage 01's rule); to the line's
  start and end; to the document's start and end; `MoveTo(offset)`; `SelectWordAt(offset)`;
  `SelectAll()`. Up, Down and the page keys need the layout and come in stage 05.
- `IClipboard` (`HasText`, `GetText`, `SetText`) is declared here; the App implements it.
- Events: `Changed` (document, selection or modified flag), read by the layout and the window.

`DocumentSaver` (any thread, on a snapshot):

- `HasCharactersAnsiCannotHold(document)`: the check behind string 27 (R-025).
- `Save(document, path, encoding, progress)` returns the new file's identity or `SaveError`:
  1. The folder must exist; a read-only target is refused (as Notepad, fact 24 of stage 01).
  2. A new file `<name>.<8 hex digits>.tmp` in the target's folder, sized first to the text's
     size when that is known, so that a full disk fails before a byte is written (R-031).
  3. The encoding's byte order mark, then the pieces in order: a piece of the file whose codec
     is the encoding to save in is copied byte for byte (what R-028 asks of an invalid
     sequence); anything else is decoded and encoded, 1 MiB at a time.
  4. Flushed to the disk and closed; then `File.Replace` over an existing target, `File.Move`
     to a new one. Any failure deletes the new file and leaves the target as it was.
- After a save:
  - a document read whole from memory stays as it is, with its new path, encoding and
    `IsModified` false; its undo step stays;
  - a document over a held file, or one whose new file is over 256 MiB, becomes a document
    over the new file: one piece, a fresh scan, the new file held as R-059 says. How the old
    handle is let go without a moment in which nothing is held follows "Measure first" 1: if
    `ReplaceFile` works under a second handle that shares deletes, use that; if not, close,
    replace, reopen, and when the reopen fails keep the new file as the source and report
    string 14. The caret and the selection are carried over by their distance from the start
    in the saved encoding, or by line and column when the encoding changed.
  - The undo step across such a save: kept when the text it would put back is at most the
    figure of "Measure first" 3 (it is copied to the add buffer before the old file is let
    go), dropped when larger. **The owner's choice** (overview): Notepad keeps undo across a
    save. Put the measured figure and this recommendation to the owner before building it; the
    answer goes in an ADR as a departure beside ADR 0042's list.

## Steps

1. `docs/validation.json`: V-003, `big-1g.txt`, one `x` typed at line 1 and saved within 15 s
   (R-056), figure `null`.
2. Tests first, red, then code:
   - `Editor`: each edit and each move on `alpha beta` / `gamma` / `delta alpha`, the examples
     of R-032, R-033 and R-040 as `R032_`, `R033_`, `R040_` tests; Enter and Paste in an LF
     document (R-029's example as `R029_`); undo runs as measured; undo and redo of each edit
     kind; the two limits, with a fake summary instead of 4 GiB of text; caret stops across a
     surrogate pair, a combining sequence and CR LF; a seeded random run of 5,000 edits and
     undos against a naive string.
   - `DocumentSaver` on temporary folders: each encoding with and without a mark; invalid
     bytes written back unchanged; R-025's example (`ăîș` as 6 bytes of UTF-8; string 27's
     check in ANSI); a read-only target, a missing folder and a failure injected at each of
     steps 2 to 4, each leaving the target's bytes, attributes and creation time as they were
     and no `.tmp` behind (`R031_`); a hard link that keeps the old bytes; a save of a held
     file over itself, then the old path deletable only after `Dispose`.
3. The after-save rebuild, once the owner has answered.
4. `docs/design/editing.md` with its row: the undo step and when it extends, the line end
   rules, the save's order and what each failure leaves. `docs/design/text-model.md`: the
   document after a save.
5. Run V-003; paste; record the figure.

## Verification

- The gate green; the red runs pasted.
- V-001 to V-003 within their limits, output pasted.
- `scripts/mutate.ps1 -Mutate "**/Editing/Editor.cs"`: score and survivors reported.
- The ADR for the undo step across a save exists and is `accepted` by the owner's answer, or
  the question is listed as open in the Progress row and the rebuild drops the step meanwhile.

## What deviated

- **Measured in Notepad first**, beyond the plan's list: what one Undo reverts after Cut, Paste
  and Replace (R-032's "(to measure)"), runs of Backspace, the characters that part words, and
  double clicks by position. `docs/notepad-reference.md` holds them, the tests their cases.
- **The undo step has no kind.** Two rules, text put in at the step's end and a deletion that
  touches a step that only took text out, give every case measured; a paste joins typing.
- **No fake summary for the limits**: `EditorLimits` takes small figures in the tests.
- **The caret after a save in another encoding** is carried over exactly, by marks the writer
  follows, not by line and column.
- **`DeleteWordForward`** (Ctrl+Delete) beside `DeleteWordBack`, as the overview asked.
- **Added to the save**: an existing file is opened for writing first, since `ReplaceFile` would
  replace one the user may not write; a symbolic link is followed (not tested here: making one
  needs a privilege); a replace another program holds up is tried again for 1.8 s, after one such
  failure was met while measuring; a target `ReplaceFile` lost gets the new file.
- **No full volume at hand**: `SetLength` past the free space of the real disk gives error 112,
  and the other stages of a save are failed by injection.
- **Draft R-076**, word stops at ideographs, kana, emoji and Thai words, which Notepad has and
  R-040 does not: put to the owner, who left it to stage 21.
- **The red runs** (2026-12-20): `Failed: 151, Passed: 0` for the editor's tests on stubs,
  `Failed: 48, Passed: 0` for the saver's.
- **Mutation testing** of `**/Editing/Editor.cs`: 85.1 % (202 mutants: 149 killed, 23 timeouts,
  20 survived, 10 not covered), 46 minutes. Tests were added after it, and the run not repeated,
  for the survivors that showed a gap: the size after a save in another encoding, the file
  released by `Load`, a Replace All that changes nothing, and line ends at the end of a pasted
  text. The others change nothing a caller sees (a shortcut that gives the same string, the text
  of an exception) or need a string of 1 Gi characters.
