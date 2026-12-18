# 2026-12-18 Notepad Dark, stage 12: the title bar

Branch: `feature/Darken-the-title-bar`. Needs: 11. Closes: no requirement; builds R-015's
title bar.
Read first: R-015, R-017; ADR 0042 ("Consequences", the dark title bar);
`docs/design/themes.md`.

## Goal

In a dark theme every window the program draws has Windows' dark title bar, switched at once
when the theme changes. ADR 0042 gives this part a stage of its own, feasibility first: Windows
10 supports the attribute without documenting it.

## Measure first

A scratch WPF program on this Windows (build 19045):

1. `DwmSetWindowAttribute(hwnd, 20, 1)` (the attribute documented from Windows 11 as
   `DWMWA_USE_IMMERSIVE_DARK_MODE`) before the window shows: the title bar is dark. Read it
   back with `DwmGetWindowAttribute`.
2. The same on a window already shown: what makes the title bar repaint at once. Try, from the
   least visible: `SetWindowPos` with `SWP_FRAMECHANGED`; `RedrawWindow` with `RDW_FRAME`; a
   `WM_NCACTIVATE` pair; a resize by one pixel and back. Keep the first that works for an
   active and for an inactive window, and say what flicker it shows.
3. An owned dialog and a modeless one: the same call works for them.
4. With `Show accent colour on title bars` on: read
   `HKCU\Software\Microsoft\Windows\DWM\ColorPrevalence` (read only). If the owner's setting is
   off, describe what Windows documents and ask the owner to turn it on for one look; the
   program does nothing for it either way (R-015: the accent colour wins, as on every window).
5. In high contrast: the attribute is off and Windows draws its own.

If 1 or 2 fails on this build, stop and report: R-015's title bar then needs the owner's
decision between a light title bar in dark themes and a title bar drawn by the program.

## Design

App:

- `Interop/Dwm.cs`: the two calls.
- `ThemedWindow : Window`: the base of every window the program draws. At `SourceInitialized`
  and on every palette change it sets the attribute (on for a dark palette, off for Light and
  for high contrast) through `IWindowChrome`, and repaints the frame the way step 2 found.
  `MainWindow`, `MessageBoxWindow` and `SavePromptWindow` derive from it now; each later
  dialog does from birth.
- `IWindowChrome` with `DwmWindowChrome`: the seam the tests fake.

## Steps

1. Tests first, red. In `NotepadDark10.Tests`: every class of the App that derives from
   `Window`, found in the sources, derives from `ThemedWindow`. In-process UI tests: a
   `ThemedWindow` with a fake chrome is told "dark" for each of the eight dark themes, "light"
   for Light and for high contrast, and again on each change.
2. The code.
3. `Category=Desktop`: `R015_TheTitleBarFollowsTheTheme`: with Graphite chosen,
   `DwmGetWindowAttribute(20)` on the main window is 1 and the title bar's pixels, copied from
   the screen, are dark; after choosing Light, 0 and light, without the window being moved or
   clicked in between; the same for an open message box.
4. `docs/design/themes.md`: the title bar, the repaint and what was tried. `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- By hand: switch Light, Graphite, Light with the window active and with another window in
  front; say what was seen at each switch.
- The figures and the choice of "Measure first" 2 in the design note, with their date.

## What deviated

(filled at wrap-up)
