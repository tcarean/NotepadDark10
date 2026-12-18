# 2026-12-18 Notepad Dark, stage 15: the large-file figures

Branch: `feature/Meet-the-large-file-figures`. Needs: 14. Closes: R-052, R-053, R-054, R-055,
R-056, R-058, R-059.
Read first: R-028, R-052 to R-059 and "How the figures are measured" in `docs/requirements.md`;
`docs/validation.md`; `docs/design/text-model.md`, `docs/design/text-area.md`,
`docs/design/search.md`, `docs/design/ui-tests.md`.

## Goal

Every figure of R-052 to R-059 is measured in the running program, as "How the figures are
measured" says, and holds. The earlier stages measured the model (V-001 to V-007); this one
measures the window, tunes what misses, and confirms or sends to the owner the four sizes the
requirements leave to measurement.

## Measure first

This stage is measuring. Its order:

1. Build the harness (Design), prove it on a small file, then run every case once and paste
   the table: case, limit, measured.
2. For each miss: profile (`dotnet-trace` is installed), find the cause, fix it in its own
   commit, measure again. Never a figure changed to pass (the rule "No test edited to pass").
   A figure that cannot be met goes to the owner with the profile and the options.
3. The cold-cache cases (first page, `one-line-100m.txt`): ask the owner for one of the two
   ways the requirements name, a restart before the run or RAMMap as administrator; run them
   right after. Until then they are reported warm, and marked so.
4. The four sizes, each with its measurement and a recommendation, to the owner:
   - 64 MiB examined for the encoding (R-028): the open time of `big-1g.txt`, cold, when 64,
     128 and 256 MiB are examined;
   - 256 MiB read whole (R-059): the time to the first page and the private memory for files
     of 128, 256 and 512 MiB read whole;
   - 536,870,912 characters copied (R-054): the time and the peak private memory of a Copy of
     128, 256 and 512 Mi characters, and what the clipboard then holds;
   - R-057's figure was settled in stage 14; run its case again here.

## Design

- `FrameProbe` (App, internal, off unless a test turns it on): stamps every key, character and
  mouse message when it reaches the window, and stamps again when the render pass that follows
  the model's change has been handed to WPF's compositor. A time is the second stamp less the
  first. `docs/validation.md` says so, and that the display's own delay, at most one frame,
  is not in it.
- In-process validation tests (`NotepadDark10.UiTests`, `Category=Validation`): the real
  `MainWindow` shown on the screen, the input sent with `SendInput`, the times read from the
  probe. They take the desktop.
- Out-of-process cases: `AppProcess` starts the program with the file on its command line and
  times from the start of the process to the first frame that shows text (the text area's
  rectangle copied from the screen every few milliseconds until it holds the text colour); it
  samples the process's private bytes every 100 ms until 10 s after the last action.
- Liveness (R-055, R-056): while a search, a Replace All or a save runs, a test thread calls
  `SendMessageTimeout(WM_NULL)` with 200 ms every 100 ms and `IsHungAppWindow`; no timeout and
  never hung.

The cases, added to `docs/validation.json` with the requirement's limit:

| Case | Requirement | What |
| --- | --- | --- |
| V-008 | R-053 | `big-1g.txt`, cold: the first page within 1.0 s of the process start, and a typed character shows |
| V-009 | R-053 | Ctrl+End shows the last line and `Ln ?, Col 65` within 1.0 s |
| V-010 | R-053 | `Ln 13421773, Col 65` within 10 s of the open |
| V-011 | R-053 | private bytes under 400 MB from the start to 10 s after Ctrl+End |
| V-012 | R-054 | a typed character, Backspace, Enter, Page Down, a click and one Undo, at line 1, at line 6,710,886 and at the last line: each within 50 ms |
| V-013 | R-055 | Find Next of `zzz` shows `Cannot find "zzz"` within 5 s, the window live |
| V-014 | R-055 | Replace All of `needle`: 1,000,000 replaced within 20 s, the window live |
| V-015 | R-056 | `x` at line 1, Ctrl+S: the title loses its `*` within 15 s, the window live |
| V-016 | R-058 | `one-line-100m.txt`, cold: opens within 2.0 s; End within 0.2 s shows `Col 104857601`; the horizontal bar reaches the end |

## Steps

1. `docs/validation.json` and `docs/validation.md`: the nine cases, `null`, and how a time and
   the memory are taken.
2. Tests first, red, `Category=Desktop`: `R052_` a sparse 5 GiB `big.log` shows string 8 with
   R-052's text and opens nothing; a file of 4 GiB exactly opens; `R054_` Select All then
   Ctrl+C on `big-1g.txt` shows string 7 and leaves the clipboard as it was; `R059_` with a
   sparse 2 GiB file open, deleting it fails as in use while another handle appends to it, and
   after Ctrl+N the delete succeeds; a 100 MiB file is deletable while it shows; `R053_` the
   status bar shows `Ln ?` then the line.
3. `FrameProbe`, the validation tests, the first run of the table.
4. The tuning loop of "Measure first" 2.
5. The cold runs and the four sizes, with the owner.
6. Record every figure with its date and pasted output in `docs/validation.md`; a size the
   owner changed changes its requirement row, and ADR 0042's line by a dated note or a new
   record (ADR 0024).
7. The design notes of whatever was tuned; `docs/design/ui-tests.md`: the probe and the
   out-of-process timing. `README.md` (large files, their limits), `CHANGELOG.md`.

## Verification

- The gate green. `Category=Desktop` green, pasted.
- `dotnet test NotepadDark10.sln -c Release --filter "Category=Validation"`: V-001 to V-016,
  each with limit and measured value, pasted; the cold ones marked cold or warm.
- The seven requirements set to `implemented`; a case still warm, or a figure with the owner,
  keeps its requirement `accepted` and is named in the Progress row.

## What deviated

(filled at wrap-up)
