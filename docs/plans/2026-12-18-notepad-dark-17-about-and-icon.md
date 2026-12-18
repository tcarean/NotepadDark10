# 2026-12-18 Notepad Dark, stage 17: About and the icon

Branch: `feature/Add-About-and-the-icon`. Needs: 12. Closes: R-047; builds R-005 and R-070,
which close with the installer.
Read first: R-003, R-005, R-047, R-070; ADR 0043; in `docs/notepad-reference.md`: the template
"About" and stage 01's fact 26; `docs/design/app-windows.md`.

## Goal

The program has its own icon, approved by the owner, and Help > About shows the program's name,
version, copyright and the licence notice, laid out as Windows' About.

## Measure first

Nothing in Notepad beyond fact 26. The icon is drawn first, since the owner's approval may
take a round or two:

1. Draw two or three variants of "a notepad page in the Graphite colours" (R-005): the page in
   the text area's `#1E1E1E` with a border that shows on a light and on a dark taskbar, lines
   of text in `#D4D4D4`, one accent in the selection's `#2F5F93`. Each variant at 16, 32, 48
   and 256 px, on white, on Windows' light taskbar colour and on its dark one.
2. Send the previews to the owner with a recommendation; go on with About meanwhile, and with
   the chosen variant when the answer comes.

## Design

The icon:

- `IconBuilder` in `NotepadDark10.UiTests`, `Category=Assets`: the drawing as code (the 16, 20
  and 24 px images drawn on the pixel grid by hand, the larger ones from one drawing), rendered
  with `RenderTargetBitmap` and written as one `.ico` with images of 16, 20, 24, 32, 40, 48, 64
  and 256 px, 32 bits each, the 256 px one as PNG. It writes
  `src/NotepadDark10.App/Assets/NotepadDark10.ico`, which is committed.
- The App project names it as `ApplicationIcon`; every `ThemedWindow` with a title bar icon
  uses it.

About:

- Core: `AboutInfo` (the name; `Version <X.Y.Z>` and the copyright line, both read by the App
  from its own assembly, which the build fills from `Directory.Build.props`); the texts of
  R-047 in `Strings`.
- `AboutWindow : ThemedWindow`, modal, titled `About Notepad Dark for Windows 10`: the banner
  in the size fact 26 measured, with the program's name in Segoe UI Light on the window's
  background; below it, by `DluCanvas`, the positions of R-047: the line, the icon, the name,
  the version, the copyright, the warranty paragraph, the licence sentence with its link, `OK`.
  No name, logo or text of Microsoft's.
- The link opens `LICENSE.txt` from the program's folder through `IShell.OpenFile`; the build
  copies `LICENSE` beside the program as `LICENSE.txt` (R-070).
- A template for the link in `Themes/Controls/`, in the accent colour.

## Steps

1. Tests first, red. Core: `R047_` built as 0.1.0 with the copyright of
   `Directory.Build.props`, the window's model shows `Version 0.1.0` and
   `Copyright (C) 2026 Tudor Carean` (R-047's example), and every text of R-047, none holding
   "Microsoft"; `R070_` the warranty sentence is shown, the link's target is `LICENSE.txt` in
   the program's folder, and that file in the build output has the bytes of `LICENSE`.
   `NotepadDark10.Tests`: `R005_` the committed `.ico` holds exactly the eight sizes, 32 bits.
   In-process UI: each control of About within 2 px of the pixels R-047's dialog units give;
   the title; Light and one dark theme; the link asks the shell for the file.
2. The About window; the build's copy of the licence.
3. With the owner's choice: `IconBuilder`, run with
   `dotnet test NotepadDark10.sln -c Release --filter "Category=Assets"`; commit the `.ico`.
4. `Category=Desktop`: Alt+H, A opens the window with its title; Enter closes it; the main
   window's title bar shows the icon (the window's small icon handle is not the default one).
5. `docs/design/app-windows.md`: About and where its texts come from; how the icon is made
   again. `README.md`, `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- The icon's previews at every size, sent; the owner's approval quoted in the report. Without
  it the placeholder stays, R-005 is named in the Progress row, and the stage still ends.
- By hand: About beside Notepad's, Light: the same places; ours without Microsoft's content.
- R-047 set to `implemented`.

## What deviated

(filled at wrap-up)
