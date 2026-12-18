# 0042. Notepad Dark copies Windows 10 Notepad as measured, and departs from it only where listed

Date: 2026-12-18
Status: accepted 2026-12-18

## Context

The owner asked for a copy of the Notepad of Windows 10 "identical in everything except" five
points: a menu of dark themes, the copyright in the About window, the window's name, no View Help
and Send Feedback, and files of any size. "Identical" needs a reference, and parts of Notepad's
look are Windows', not Notepad's: Find, Replace and Font are the common dialogs of `comdlg32`,
the About window is the shell's, the text area is Windows' edit control. On Windows 10 those
cannot be drawn dark: the common dialogs and the edit control have no public dark mode there.
The edit control holds the whole text in memory as one buffer, and Notepad refuses a file that
does not fit (its string 8). On 2026-12-18 Notepad 10.0.19041.4522 was measured on the owner's
machine: its resources, its menu states and its default font (`docs/notepad-reference.md`).

## Decision

- **The reference is `docs/notepad-reference.md`**: Notepad 10.0.19041.4522, en-GB strings, as
  measured. A fact it lacks is measured and added before it is built (R-007). The strings are
  the en-GB ones the owner's Windows shows.
- **The program draws its own copies** of the windows Notepad takes from Windows, so that a theme
  reaches them: Find, Replace, Go To Line, Font, Page Setup, Printing, About, the save prompt and
  the message boxes (R-015).
- **Windows' own dialogs stay** for Open and Save As, with Notepad's Encoding list added as
  Notepad adds it, for Print, and for the printer dialog of Page Setup: they hold the shell's
  file browser and the printer drivers' own pages.
- **The text area is the program's own control**, not Windows' edit control: it reads files of
  up to 4 GiB (R-052) and takes the theme's colours. WPF draws its text.
- **The departures from Notepad** are these, and only these:
  - asked by the owner: the name (R-003, R-004), Options > Theme (R-013 to R-019), the Help menu
    without help (R-009), the About window with its own copyright (R-047), files of up to 4 GiB
    (R-052 to R-059);
  - following from them: the program's own icon (R-005); no Microsoft name, logo or trademark
    text in the About window, which shows the licence notice instead (R-047, R-070); the
    context menu without the right-to-left reading order and Unicode control character items
    (R-012); an input method's composition in Windows' floating window, not in the line (R-042);
    a file over 256 MiB held open while it shows (R-059); Copy and Cut refused above 512 MiB
    (R-054); Word Wrap refused above 64 MiB (R-057); no telemetry (R-071).
- **Two readings of the request**, put to the owner and not contested: "a new menu in Options"
  is a new menu `Options` on the menu bar, holding `Theme`, with the access key P because
  Format already has O (R-013); "overwrite when the same version or a newer one is installed"
  compares the setup's version with the installed one, and an installed newer version is never
  replaced by an older one (R-064).
- **Choices the owner took at the review**, on 2026-12-18, each the recommendation put to them:
  the first theme is Graphite, since the program is named for its dark themes (R-018); Undo has
  Notepad's one level, since the request asks for Notepad identical (R-032); the context menu
  item is `Edit with Notepad Dark`, short, and the verb Notepad itself uses there (R-068); the
  install is for every user of the machine, with one UAC prompt, as Notepad is (R-063); and the
  figures for large files are R-052 to R-059's.

## Alternatives rejected

- **Windows' common dialogs for Find, Replace, Font and Page Setup.** They stay light in a dark
  theme on Windows 10.
- **Copies of Open, Save As and Print.** A copy would lose what the shell and the printer
  drivers put there: navigation, previews, the drivers' settings.
- **Windows' edit control as the text area.** It holds the whole text in one buffer of UTF-16,
  2 bytes a character, which a file of a few GiB does not fit, and it has no dark mode on
  Windows 10.
- **Notepad's icon and Windows' About content.** They are Microsoft's, not this program's to
  ship.
- **Right-to-left reading order, Unicode control characters and inline input method
  composition in the text area.** Windows' edit control gives them for free; the program's own
  control would need its own bidirectional layout and a Text Services Framework text store, for
  features the owner does not use.
- **Light as the first theme.** It is Notepad's look, but a user of a program named Notepad Dark
  would change it at the first start.
- **Undo of many levels, with Ctrl+Y.** Better than Notepad's, and not identical to it.
- **An install for the current user alone, without UAC.** Notepad is there for every user.
- **Releasing a large file as Notepad does.** Reading a 4 GiB file whole needs at least 4 GiB of
  memory and its whole reading time before the first page shows (R-053 asks for 1.0 s).

## Consequences

- Every look and behaviour is checkable against `docs/notepad-reference.md` and its reference
  screenshots (R-006); a difference not listed above is a bug.
- The plan measures each "to measure" fact before the stage that builds it.
- The program carries more of its own UI than Notepad: nine windows and the text area, each
  themed and each with its tests.
