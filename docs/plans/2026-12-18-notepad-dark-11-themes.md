# 2026-12-18 Notepad Dark, stage 11: the themes

Branch: `feature/Add-the-themes`. Needs: 10. Closes: R-008, R-013, R-014, R-016, R-017, R-018,
R-019; builds toward R-015.
Read first: R-013 to R-019 and the section "Theme colours" of `docs/requirements.md`; stage
01's fact 7 (the colours of Light); `docs/design/window-model.md`, `docs/design/app-windows.md`.

## Goal

Options > Theme offers Light and the eight dark themes; choosing one recolours at once
everything the program has drawn so far: the menu bar and menus, the text area, the scroll
bars, the status bar, the message boxes and the save prompt. The title bar is stage 12. Every
window built after this stage is born themed, and its stage checks it in Light and in one dark
theme.

## Measure first

1. Compute the derived colours and the nine ratios from the six base colours of each theme and
   compare them with the two tables of "Theme colours". A difference is a finding: stop and
   report it; the owner decides which side is wrong (the rule "No test edited to pass" covers
   the table too).
2. Check that fact 7 gave a Light colour for every key the templates of stages 05, 07 and 08
   use; sample again what is missing.

## Design

Core, `NotepadDark10.Core.Themes`:

- `ThemeId`: `Light`, `Carbon`, `Graphite`, `Ash`, `Midnight`, `Slate`, `Steel`, `Forest`,
  `Sage`, each with its menu text (`&Light` ... `Sag&e`) and its group.
- `Rgb`; `ThemeBase`: the six colours of a dark theme, as the first table gives them.
- `ThemeMath.Blend(a, b, t)`: channel by channel `a + (b - a) * t`, rounded half away from
  zero. `ThemeMath.Contrast(a, b)`: the WCAG 2 ratio.
- `ThemeKey`: one value per colour a template may name: the six base ones and one per row of
  the table of derived colours (item under the mouse, button, border, grey text, marks, scroll
  track, thumb, active thumb, caret, unfocused selection and its text, accent, field and its
  text), split further only where Light needs two colours for what a dark theme draws with
  one (the menu bar and the popup menu, say). `DarkPalette.Build(theme)` gives every key its
  colour by the table's rule; a test fails if a key has none.
- `ThemeContrast.Measure(theme)`: the nine ratios of R-016, in its order.
- `MenuDefinition.MenuBar` gains `O&ptions` between View and Help, holding `&Theme` with the
  nine items in four groups (R-013); `CommandId.Theme` carries the `ThemeId`.
- `WindowModel`: `Theme` (from the settings; Graphite for a user with none, R-018);
  `IsChecked` gives the radio mark; choosing a theme sets it, marks "this window's Theme menu
  was used" and writes the theme alone into the settings file at once, the other values of the
  file kept (R-013, R-019). `EffectivePalette`: high contrast when Windows says so, else the
  theme's (R-017); the App tells the model when Windows' high contrast turns on or off.

App:

- `Themes/Palettes/Light.xaml`: every key; the colours Windows lets the user set (window,
  window text, highlight, highlighted text, grey text) as dynamic system colours, the rest as
  fact 7 sampled them. `Themes/Palettes/HighContrast.xaml`: every key from the system colours
  alone. A dark palette is built in code from `DarkPalette.Build`.
- `ThemeManager`: puts the effective palette into the application's resources as one
  dictionary and swaps it on a change; every template names its colours by
  `DynamicResource`, so open windows, open menus and the open Find or Replace dialog follow at
  once. It listens to `SystemParameters.StaticPropertyChanged` for `HighContrast`.
- The radio mark of a menu item, as Windows draws it.
- A pass over every template written so far, in each theme: nothing keeps a Light colour.

## Steps

1. Core tests first, red: `R014_` the program's table equals the first table of "Theme
   colours", read from `docs/requirements.md` beside the tests; the derived colours equal the
   third table; `R016_` every theme meets the eight floors, and Steel measures 9.80, 8.84,
   5.27, 5.89, 6.45, 3.50, 3.07, 3.15 and 4.67; `R013_` the Options menu, item by item, with
   R-013's example (the command for Graphite sets it and moves the mark); `R018_` no settings
   gives Graphite; `R019_` two models over one settings file: choosing Ash in the first leaves
   the second's theme, a third model starts in Ash, closing the second leaves Ash in the file;
   `R017_` with high contrast on, the effective palette is high contrast whatever is chosen,
   the choice is saved, and it shows when high contrast goes off; `R008_` the menu bar's six
   menus.
2. In-process UI tests, red: for each of the nine themes, the main window with an open menu,
   a message box and the save prompt rendered to bitmaps: the text area, the menu bar, the
   popup, the status bar, the scroll track and thumb, a button and the box's background each
   show their key's colour at a sampled point, and R-014's example holds (Graphite: `#1E1E1E`,
   `#D4D4D4`, selected text `#FFFFFF` on `#2F5F93`). Swapping the theme with a menu open
   recolours the popup. The palette test of stage 05 still passes: no colour outside
   `Themes/Palettes/`.
3. The code.
4. `Category=Desktop`: Alt+P, T, G turns the window to Graphite and the mark is on Graphite
   (R-013's example); the settings file holds `Graphite` before the window closes; a second
   process started then shows Graphite.
5. `docs/design/themes.md` with its row: keys, the three kinds of palette, who swaps them,
   high contrast. `README.md` (the themes), `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- By hand: each theme on the main window with a menu open, a message box and the save prompt;
  a screenshot of each sent to the owner. With a Windows high-contrast theme turned on by the
  owner (it is the owner's setting): the window follows it, and returns to the chosen theme
  when it is turned off. Without the owner, say that R-017 was checked by its tests alone.
- Light beside Notepad again: nothing moved or changed colour since stage 08.
- The seven requirements set to `implemented`.

## What deviated

(filled at wrap-up)
