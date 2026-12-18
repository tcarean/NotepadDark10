# 2026-12-18 Notepad Dark, stage 19: scaling and fidelity

Branch: `feature/Match-Notepad-at-every-scaling`. Needs: 18. Closes: R-006, R-060.
Read first: R-005, R-006, R-060; `docs/notepad-reference.md` whole; `docs/design/text-area.md`,
`docs/design/app-windows.md`, `docs/design/themes.md`, `docs/design/ui-tests.md`.

## Goal

At 100, 125, 150, 175 and 200 % the program draws for that scaling, and in Light every window
it draws matches Notepad's within 2 px at 100 %, checked window by window against the fixtures
and the reference screenshots of stage 01.

## Measure first

1. How another scaling is reached without changing the owner's display: in process,
   `VisualTreeHelper.SetRootDpi` on a root visual; for the running program, `WM_DPICHANGED`
   sent to its window with a suggested rectangle, which a per-monitor aware WPF window obeys.
   Prove both on the Go To Line dialog (R-060's example). The real thing, a display at 150 %,
   is the owner's part (the overview): an hour of one monitor, or the virtual machine.
2. GDI's numbers at each scaling, taken in a memory device context, without a display at that
   scaling: for Consolas 11, Lucida Console 10 and Arial 11, the font height in pixels, the
   advance of `a` and the line height, at 96, 120, 144, 168 and 192 DPI. They are the
   reference the text area's measurer is tested against.
3. Run every `R006_` test written so far and list what fails or was left open by its stage.

## Design

No new part; this stage closes what the others left:

- The text area: the measurer at every scaling gives GDI's numbers of measure 2; the caret's
  width, the margins and the scroll bars' thickness follow Windows' metrics for the window's
  DPI; a DPI change rebuilds the measurer and keeps the top row and the caret.
- `StatusStrip`, the menus and every dialog: sizes in WPF units scale by themselves; anything
  taken from Windows in pixels (system metrics, icon sizes) is taken for the window's DPI. The
  title bar's icon is the image of that scaling (16 px at 100 %, 20 at 125 %, 24 at 150 %,
  R-005).
- The process is per-monitor aware (the manifest of stage 02); a test reads it from the
  running window.
- Fidelity: each difference from the fixtures or the screenshots is fixed in the template or
  the window that has it. A difference that cannot be removed (antialiasing of glyphs, which
  R-006 allows; something WPF cannot draw) is listed for the owner, with both pictures.

## Steps

1. Tests first, red. In-process UI: `R060_` the Go To Line dialog at 150 % is 1.5 times its
   size at 100 % within 2 px (R-060's example), and so is every other dialog at each of the
   five scalings; the measurer equals measure 2's numbers for the three fonts at the five
   scalings; a DPI change keeps the caret's line on screen. `R006_` for every window the
   program draws: each control's rectangle, text and access key against its fixture; a test
   fails when a window class has no such test.
2. `Category=Desktop`: `R060_` the running window reports per-monitor awareness; after
   `WM_DPICHANGED` to 144 DPI its client size and the status bar's height are 1.5 times what
   they were, within 2 px, and the text's advance is GDI's for that DPI; `R006_` the main
   window with each menu open, again, after all the stages.
3. The fixes, one commit per window.
4. Side by side, Light, at 100 %: each of the program's windows over Notepad's screenshot;
   the list of what still differs, with pictures, for the owner.
5. With the owner's display at 150 % (or the virtual machine): the main window, a menu, Find
   and Font, looked at for blur and for clipped text; a window dragged between a 100 % and a
   150 % screen.
6. The design notes of what changed. `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- The table of step 4: window, difference, fixed or left with the reason.
- R-006 and R-060 set to `implemented`; a difference the owner has to judge keeps R-006
  `accepted` and is named in the Progress row.

## What deviated

(filled at wrap-up)
