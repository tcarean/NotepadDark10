# 2026-12-18 Notepad Dark, stage 18: Page Setup and printing

Branch: `feature/Add-Page-Setup-and-printing`. Needs: 16. Closes: R-010, R-015, R-023, R-048,
R-049.
Read first: R-010, R-015, R-023, R-048, R-049, R-071; in `docs/notepad-reference.md`: the
templates "Page Setup" and "Printing", strings 11, 12, 25, 28 and 36, and "To measure";
`docs/design/text-area.md` (wrap), `docs/design/window-model.md`, `docs/design/app-windows.md`.

## Goal

File > Page Setup... and File > Print... work as Notepad's, the first in a dialog the program
draws, the second through Windows' Print dialog; `/p` and `/pt` print without a window.

## Measure first

In Notepad, printing to `Microsoft XPS Document Writer` (or `Microsoft Print to PDF`) into the
scratch folder, so that nothing reaches paper; an XPS file is a zip whose pages give the
position of every run of text. `Get-Printer` says which of the two is installed.

1. The header and footer codes: what each of `&f`, `&p`, `&d`, `&t`, `&l`, `&c`, `&r` and `&&`
   prints, where, and in what format; an unknown code; upper and lower case (R-048).
2. The default margins as the dialog shows them in millimetres, the unit's precision, what a
   margin that leaves no room does (string 28), and the dialog's checks on a typed margin.
3. Where the header, the first and last text line and the footer stand on an A4 page with the
   default setup, in Consolas 11; how a long line wraps; how wide a tab is; how many lines a
   page holds; whether the zoom or Word Wrap changes anything (R-049).
4. The address `Input Values` opens (the command line of the process it starts) (R-071).
5. The Printing window while a long file prints: its texts, and what Cancel does.
6. `/p <path>` and `/pt <path> <printer> <driver> <port>`: whether a window shows, what is
   printed with which setup, and what happens for a missing file (R-023).
7. Which error shows which of strings 11, 12, 25 and 28, as far as each can be provoked
   without changing the owner's printers (a printer name that does not exist for `/pt`; a
   page too small). What cannot be provoked here is measured in the virtual machine of stage
   22 (no printer installed: string 25) or stays in "To measure" with the reason.

Write the facts into the reference; fill the "(to measure)" of R-023, R-048 and R-049.

## Design

Core, `NotepadDark10.Core.Printing`:

- `PageSetup`: paper size and source by the printer's own identifiers, orientation, the four
  margins in hundredths of a millimetre, header, footer; its defaults are the measured ones
  (they replace stage 10's placeholders).
- `HeaderFooter.Render(format, fileName, pageNumber, now, culture)`: the left, centre and
  right texts, by the measured codes.
- `PrintLayout.Pages(document, page, measurer)`: the rows of each page, one page at a time,
  wrapped at the page's width with stage 14's `LineWrapper` whatever Word Wrap says, in the
  document's font at its size in points, the zoom ignored (R-049). The measurer here works on
  a grid of 1/1200 inch.
- `IPrinting`: the default printer or none; a printer's paper sizes and sources;
  `ShowPrintDialog`; `ShowPrinterSetup`; `Print(target, setup, pages, progress, cancel)`.
- `WindowModel`: Page Setup (with no printer, string 25); Print: Windows' dialog, then the
  job on the runner while `IDialogs.ShowPrinting` shows the file's name and the page, its
  Cancel stopping the job; errors as measured. `StartWith` carries out `Print` and `PrintTo`
  from stage 09's parser: no main window, the saved setup, then exit.

App:

- `PageSetupWindow : ThemedWindow`, modal, by `DluCanvas` from the template: the paper lists
  from the printer, the orientation, the margins in the region's unit, header, footer, the
  `Input Values` link (the measured address, the second and last one in the sources, R-071),
  the preview drawing of the page with its margins, `Printer...`.
- `PrintingWindow : ThemedWindow`: `Now Printing`, the name, the page, `Cancel`.
- `WpfPrinting` implements `IPrinting`: `System.Printing` for the queues and their
  capabilities; WPF's `PrintDialog` for Windows' Print dialog; `PrintDlg` with
  `PD_PRINTSETUP` (in `Interop/`) for `Printer...`; the job as a `DocumentPaginator` whose
  pages are drawn with `TextFormatter`, written with `XpsDocumentWriter.WriteAsync`, cancelled
  with `CancelAsync`.

## Steps

1. Core tests first, red: `R048_` the defaults; each code of the header and footer; Left set
   to 30 and OK, then the dialog's model again shows 30 (R-048's example); no printer shows
   string 25; the margins' checks. `R049_` a text of two pages gives the file's name at the
   top of each and `Page 1`, `Page 2` at the bottom (R-049's example); a long line wraps at
   the page's width with Word Wrap off; the zoom changes no page; Cancel stops after the
   current page; each error to its string. `R023_` `Print` and `PrintTo` reach the printing
   service with the path, the printer and the saved setup, and no window is asked for.
   `R010_` every command of the accelerator table now does something. `R015_` every class
   that derives from `ThemedWindow` appears in a theme test.
2. In-process UI tests, red: `R006_` Page Setup and Printing within 2 px of their fixture and
   template, Light; one dark theme on each; the preview follows the margins and the
   orientation.
3. The code.
4. `Category=Desktop`: print the two-page text to the XPS or PDF printer into a temporary
   folder, through Ctrl+P and Windows' dialog; the file exists and holds 2 pages; the same
   through `NotepadDark10.exe /pt <path> "<printer>"`, with no window having appeared.
5. Compare with Notepad's XPS of the same text (measure 3): the same lines on the same pages,
   the header, text and footer within 1 mm. Report every difference.
6. `docs/design/printing.md` with its row. `README.md` (printing, `/p`, `/pt`),
   `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted. `Category=Desktop` green, pasted.
- The comparison of step 5, as a table.
- `docs/notepad-reference.md`: "To measure" holds only what stage 22 measures.
- The five requirements set to `implemented`.

## What deviated

(filled at wrap-up)
