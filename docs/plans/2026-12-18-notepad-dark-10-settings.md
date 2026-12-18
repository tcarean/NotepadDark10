# 2026-12-18 Notepad Dark, stage 10: the settings

Branch: `feature/Keep-the-settings`. Needs: 09. Closes: R-027, R-050, R-051; builds toward
R-018, R-019, R-035, R-043, R-044, R-046 (closed in stage 13, which shows strings 54 and 55)
and R-048.
Read first: R-019, R-027, R-046, R-050, R-051; in `docs/notepad-reference.md`: "Settings" and
stage 01's fact 25; `docs/design/window-model.md`, `docs/design/ui-tests.md`.

## Goal

A window starts with what the last one left in `%APPDATA%\NotepadDark10\settings.json` and
writes it back when it closes. Every setting of R-050 has its place in the file now, also those
whose menu or dialog comes in a later stage.

## Measure first

Nothing in Notepad beyond fact 25. Before any `Category=Desktop` test of this stage runs: the
program reads `%APPDATA%` from the environment, and `AppProcess` starts it with `APPDATA` set to
a temporary folder. Check on a scratch run that the owner's own
`%APPDATA%\NotepadDark10\` is neither created nor touched by the tests.

## Design

Core, `NotepadDark10.Core.Settings`:

- `AppSettings` (immutable) and `AppSettings.Defaults`:
  - `font`: family, style name, weight, italic, size in points, script (Consolas, Regular, 11,
    Western);
  - `wordWrap` (false), `statusBar` (true);
  - `window`: left, top, width, height in pixels, and what else fact 25 showed Notepad keeps
    (absent: Windows places the window);
  - `find`: the Find text, the Replace text, match case, wrap around, direction;
  - `pageSetup`: header (`&f`), footer (`Page &p`), the four margins in hundredths of a
    millimetre (Notepad's defaults, which stage 18 measures; until then the reference's);
  - `theme` (`Graphite`).
- `SettingsJson.Parse(text)`: never throws and never reports. Text that is not a JSON object
  gives every default; each value is read alone, and one of the wrong type or out of its range
  falls back alone (R-050). Ranges: a theme is one of the nine names; a font size is within
  what stage 01 measured the Font dialog accepts; a width and a height are at least the
  smallest window Windows allows; a margin is 0 or more and under the largest paper side; a
  text is at most the length Find accepts. Unknown properties are ignored and not kept.
  `SettingsJson.Write(settings)`: the whole file, indented, the property names above.
- `ISettingsFile`: `Read()` (the text, or nothing) and `Write(text)`.
- `WindowPlacement.Decide(saved, screens)`: the saved rectangle when part of it is on a screen;
  otherwise Windows' place with the saved size; with nothing saved, Windows' place and size
  (R-051).
- `WindowModel`: takes the settings when it starts (font, Word Wrap flag, status bar, the Find
  texts, the page setup, the theme's name) and, when the window closes, writes them whole with
  the window's place (R-027): the last window closed wins. The theme is the exception (R-019):
  at close the model reads the file again and keeps the file's theme, unless this window's
  Theme menu was used; stage 11 adds the write at the moment of choosing.

App:

- `SettingsFile` implements `ISettingsFile`: `%APPDATA%\NotepadDark10\settings.json`, the
  folder made on the first write, the write through a temporary file put in its place. A
  failure to read or write is swallowed: no message (R-050).
- `MainWindow`: applies the place before it shows (`SetWindowPlacement` at `SourceInitialized`,
  in device pixels, so that a screen with another scaling is right) and reads it with
  `GetWindowPlacement` when closing; the screens come from `EnumDisplayMonitors`.
- The font of the settings reaches the text area's measurer now; the dialog that changes it is
  stage 16.

## Steps

1. Core tests first, red: `R050_` no file; the text `{` (R-050's example: Consolas 11, Word
   Wrap off, the status bar shown, Graphite); the theme `Purple` with the other values kept; a
   wrong type and an out-of-range value for each property, each falling back alone; a round
   trip of every property; two models over one fake file, the last closed winning; the theme
   kept from the file at close. `R051_` `WindowPlacement.Decide` for R-051's example, for a
   rectangle half on a screen, for no settings. `R027_` Exit with and without changes writes
   the settings once, after the prompt. `R046_` the status bar shown for a user with no
   settings, hidden and shown through the command, the choice in the file.
2. The code, Core then App.
3. `Category=Desktop`: start (no file), move and size the window through UI Automation, hide
   the status bar, close; the file holds the place and `statusBar: false`; start again: the
   same rectangle within 1 px, no status bar. Start with a file holding only `{`: the defaults.
4. `docs/design/window-model.md`: settings in and out, the theme's exception.
   `README.md`: where the settings are and what the file holds. `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- The owner's `%APPDATA%\NotepadDark10\` untouched by the test run (its listing before and
  after, pasted, or "does not exist" twice).
- The three requirements set to `implemented`.

## What deviated

(filled at wrap-up)
