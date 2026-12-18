# 2026-12-18 Notepad Dark, stage 16: the Font dialog

Branch: `feature/Add-the-Font-dialog`. Needs: 12. Closes: R-044.
Read first: R-044; in `docs/notepad-reference.md`: the template "Font" and stage 01's fact 27;
`docs/design/app-windows.md`, `docs/design/text-area.md`.

## Goal

Format > Font... opens the program's copy of Notepad's Font dialog, and OK shows the whole
text in the chosen font and saves it.

## Measure first

1. In Notepad's Font dialog: the line under the lists for an OpenType and for a TrueType font;
   what typing in each of the three boxes does to its list; the messages for a font name that
   is not in the list and for a size that is not a number or is out of range, with their
   captions; what `Show more fonts` opens; the largest typed size Notepad draws as typed, and
   what the text area draws when the zoom brings a size under 1 px (1 pt at 10 %), for the
   owner's decision on the sizes outside 1 to 5000 (R-044).
2. A scratch program that lists the fonts through GDI's `EnumFontFamiliesEx` (every character
   set), keeps the TrueType and OpenType ones and drops the vertical `@` names: compare the
   families with the fixture `notepad-font-families.json`. Report the names on one side only;
   if Notepad hides families that are installed, R-044 ("every installed ... family") and
   Notepad disagree, and the owner decides which the dialog follows (recommended: Notepad's
   list, since a hidden font is hidden by Windows' own setting).
3. For every family of the list: `new FontFamily(name)` with the style's weight and slant
   gives a WPF typeface of that font, not a fallback (`GlyphTypeface.Win32FamilyNames` holds
   the name). Report the families that fail and how each can be reached; one that cannot be
   is left out of the list, as R-044 leaves out the fonts WPF cannot draw.

## Design

Core, `NotepadDark10.Core.Shell`:

- `FontChoice`: family, style name, weight, italic, size in points, script; it is the `font`
  of the settings.
- `IFontCatalog`: the families; the styles and the scripts of a family; implemented by the App
  over GDI, faked in tests.
- `FontDialogModel`: the three lists and their selections, the sizes fact 27 listed, the
  sample's font, the script. Choosing a family keeps the style when the family has it and
  takes its first otherwise, and fills the scripts; typing selects as measured; `Accept()`
  validates the name and the size as measured and gives a `FontChoice` or the message to show.
- `WindowModel`: the Font command shows the dialog through `IDialogs.ShowFont(current)`; on OK
  the font goes to the measurer and to the settings (R-044); Cancel changes nothing. The zoom
  stays what it was.

App:

- `Interop/Gdi.cs` and `GdiFontCatalog`.
- `FontWindow : ThemedWindow`, modal, laid out by `DluCanvas` in Segoe UI 9 pt units from the
  template, `Effects`, `Apply` and `Help` left out: the three boxes with their lists, `Sample`
  showing `AaBbYyZz` in the chosen font and size, the line under them, `Script`,
  `Show &more fonts` (it opens Windows' Settings at Fonts through `IShell`), `OK`, `Cancel`.
- Templates for `ListBox`, its items and `ComboBox` (the drop-down list of Script) in
  `Themes/Controls/`; Light from fact 7.

## Steps

1. Core tests first, red, with a fake catalog: `R044_` the default is Consolas, Regular, 11;
   choosing Lucida Console, Bold, 14 and OK gives that choice to the measurer and the settings,
   and a new model starts with it (R-044's example); Cancel keeps the font; the sizes listed;
   a typed size at each end of the range and just outside it; a name not in the list; the
   script saved and nothing else changed by it; a family without the current style.
2. In-process UI tests, red: `R006_` the dialog within 2 px of `notepad-font.json`, in Light;
   the lists filled from the catalog; the sample in the chosen font; a dark theme on every
   control of it.
3. The code.
4. `Category=Desktop`: Alt+O, F; choose Courier New, Bold, 14 through UI Automation; OK; the
   text area's advance changes to that font's; restart: the font is kept.
5. `docs/design/app-windows.md`: the font catalog and the mapping to WPF. `README.md`,
   `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- By hand, beside Notepad: the two dialogs in Light; the same families in the same order, or
  the differences step 2 of "Measure first" reported and the owner settled.
- R-044 set to `implemented`.

## What deviated

(filled at wrap-up)
