# 0042. Notepad Dark copies Windows 10 Notepad as measured, and departs from it only where listed

Date: 2026-12-18
Status: accepted 2026-12-18; the list of departures superseded by 0045

## Context

The owner asked for a copy of the Notepad of Windows 10 "identical in everything except": a menu
of dark themes, the copyright in the About window, the window's name, no View Help and Send
Feedback, and that it work with large files too. "Identical" needs a reference, and parts of
Notepad's look are Windows', not Notepad's: Find, Replace and Font are the common dialogs of
`comdlg32`, the About window is the shell's, the text area is Windows' edit control. On Windows
10 those cannot be drawn dark: the common dialogs and the edit control have no public dark mode
there. The edit control holds the whole text in memory as one buffer, and Notepad refuses a file
that does not fit (its string 8). On 2026-12-18 Notepad 10.0.19041.4522 was measured on the
owner's machine: its resources, its menu states, its default font and the registry entries that
put it in Explorer's menus (`docs/notepad-reference.md`). An independent review of the
specification the same day found contradictions and gaps, which the owner settled by taking
every recommendation put to them.

## Decision

- **The reference is `docs/notepad-reference.md`**: Notepad 10.0.19041.4522, en-GB strings, as
  measured. Behaviour the requirements do not specify is Notepad's: a fact the reference lacks
  is measured and added before it is built, and a difference from Notepad found later is a bug
  unless this record lists it.
- **The program draws its own copies** of the windows Notepad takes from Windows, so that a theme
  reaches them: Find, Replace, Go To Line, Font, Page Setup, Printing, About, the save prompt and
  the message boxes (R-015).
- **Windows' own dialogs stay** for Open and Save As, with Notepad's Encoding list added as
  Notepad adds it, for Print, and for the printer dialog of Page Setup: they hold the shell's
  file browser and the printer drivers' own pages.
- **The text area is the program's own control**, not Windows' edit control: it reads files of
  up to 4 GiB (R-052) and takes the theme's colours. WPF draws its text, with display text
  formatting and whole-pixel font sizes, so that its characters are as wide as Notepad's (R-006).
- **The departures from Notepad** are these, and only these:
  - asked by the owner: the name (R-003, R-004), Options > Theme (R-013 to R-019), the Help menu
    without help (R-009), the About window with its own copyright (R-047), and large files
    (R-052 to R-059), whose limit of 4 GiB and figures are this specification's, accepted by the
    owner at the review;
  - following from them: the program's own icon (R-005); no Microsoft name, logo or trademark
    text in the About window, which shows the licence notice instead (R-047, R-070); English
    (en-GB) only, not following Windows' display language, by the rule "Languages"; the context
    menu without the right-to-left reading order and Unicode control character items (R-012);
    an input method's composition in Windows' floating window, not in the line (R-042); only
    TrueType and OpenType fonts, with a Script choice that changes nothing on screen (R-044);
    a save that writes a new file and puts it in the original's place (R-031); a file over
    256 MiB kept open while it shows, shown as it was when opened (R-059), its encoding decided
    from its first 64 MiB (R-028); `Ln ?` while the lines are still being counted (R-053); a text
    no larger than 4 GiB (R-052); Copy and Cut refused above 512 Mi characters (R-054); Word Wrap
    refused above 64 Mi characters (R-057); no telemetry (R-071).
- **Two readings of the request**, put to the owner and not contested: "a new menu in Options"
  is a new menu `Options` on the menu bar, holding `Theme`, with the access key P because
  Format already has O (R-013); "overwrite when the same version or a newer one is installed"
  compares the setup's version with the installed one, and an installed newer version is never
  replaced by an older one (R-064).
- **Choices the owner took at the review**, on 2026-12-18, each the recommendation put to them:
  - the first theme is Graphite, since the program is named for its dark themes (R-018);
  - Undo has Notepad's one level, since the request asks for Notepad identical (R-032);
  - the context menu item is `Edit with Notepad Dark`, short, and the verb Notepad itself uses
    there (R-068);
  - the install is for every user of the machine, with one UAC prompt, as Notepad is (R-063);
  - the installer is not signed: no certificate exists, and Windows shows `Unknown publisher`
    (R-062);
  - a quiet setup that cannot go on changes nothing, closes no window and returns a non-zero
    code (R-067);
  - borders, focus and links get contrast floors of 3.0, 3.0 and 4.5 (R-016);
  - the dark title bar is redrawn at once on a theme change, and Windows' accent colour, when
    the user turned it on for title bars, wins (R-015);
  - the Page Setup link `Input Values` stays, as in Notepad, and its address joins Bing's as the
    only ones the program opens (R-048, R-071).

## Alternatives rejected

(Corrected 2026-12-18, on the Decision above: "for the printer dialog of Page Setup" names a
dialog Notepad does not open: stage 01 measured that its Page Setup hides `&Printer...`
(`docs/notepad-reference.md`, R-048), so Windows' own dialogs that stay are those of Open, Save
As and Print.)

- **Windows' common dialogs for Find, Replace, Font and Page Setup.** They stay light in a dark
  theme on Windows 10.
- **Copies of Open, Save As and Print.** A copy would lose what the shell and the printer
  drivers put there: navigation, previews, the drivers' settings.
- **Windows' edit control as the text area.** It holds the whole text in one buffer of UTF-16,
  2 bytes a character, which a file of a few GiB does not fit, and it has no dark mode on
  Windows 10.
- **Notepad's icon and Windows' About content.** They are Microsoft's, not this program's to
  ship.
- **Strings in Windows' display language.** The rule "Languages" keeps everything in English;
  the reference's strings are the en-GB ones the owner's Windows shows.
- **Right-to-left reading order, Unicode control characters and inline input method
  composition in the text area.** Windows' edit control gives them for free; the program's own
  control would need its own bidirectional layout and a Text Services Framework text store, for
  features the owner does not use.
- **Raster and Type 1 fonts.** WPF cannot draw them.
- **Saving in place, as Notepad likely does.** A save that fails halfway would leave the file
  cut, and a file over 256 MiB, read from disk while it shows, cannot be overwritten while it is
  being read.
- **Releasing a large file as Notepad does, or locking it against writers.** Reading a 4 GiB
  file whole needs at least 4 GiB of memory and its whole reading time before the first page
  shows (R-053 asks for 1.0 s); refusing other writers would refuse the logs still being
  written, the large files most often opened.
- **Light as the first theme.** It is Notepad's look, but a user of a program named Notepad Dark
  would change it at the first start.
- **Undo of many levels, with Ctrl+Y.** Better than Notepad's, and not identical to it.
- **An install for the current user alone, without UAC.** Notepad is there for every user.

## Consequences

- Every look and behaviour is checkable against `docs/notepad-reference.md` and its reference
  screenshots (R-006); a difference not listed above is a bug.
- The plan measures each "to measure" fact before the stage that builds it.
- The program carries more of its own UI than Notepad: nine windows and the text area, each
  themed and each with its tests.
- These parts cost more than they seem, and the plan gives each a stage of its own, with a
  feasibility test first: the Encoding list in Windows' Open and Save As dialogs, which WPF's
  dialog classes do not expose (it needs the COM `IFileDialogCustomize`); a UI Automation text
  provider for Narrator over a text of up to 4 GiB, past `int` positions (R-061); input methods
  through IMM32 (R-042); the widths of a 100 MiB line within 0.2 s (R-058); and the dark title
  bar, which Windows 10 supports without documenting it (attribute 20 of
  `DwmSetWindowAttribute`, documented from Windows 11).
