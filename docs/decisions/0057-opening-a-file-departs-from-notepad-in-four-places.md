# 0057. Opening a file departs from Notepad in four places

Date: 2026-12-23
Status: accepted 2026-12-23; the list of departures superseded by 0058
Supersedes: 0056 in part (the list of departures)

## Context

Stage 09 of the plan built the Open dialog and the command line, and read how Notepad does both from
its disassembly and from the running program (`docs/notepad-reference.md`, "Command line" and "Open
and Save As"). Most of it is copied. Four things found on the way are not: the requirements already
ask for something else, or nobody would miss them.

When Windows restarts, Notepad also keeps the text that was not saved and shows it again afterwards.
The requirements did not name that. The owner, asked on 2026-12-23, keeps it for a stage of its own:
it is the draft R-080, not a departure. They accepted the four below the same day, the second first for a
file marked `FF FE` alone and then, after a review of the code, for every file of UTF-16.

## Decision

The program differs from Notepad in these, which join the lists of ADR 0042, ADR 0045, ADR 0047,
ADR 0049, ADR 0050, ADR 0052, ADR 0054, ADR 0055 and ADR 0056; those otherwise stay as they are:

1. **Open with `Auto-Detect` examines the file as R-028 says**, whole up to 256 MiB, as Notepad itself
   does for a file of the command line. Notepad's Open goes by the first 1,024 bytes and holds to what
   they say: a file whose first `é` comes later shows `�` for it, or wrong characters when the 1,024th
   byte falls inside a character.
2. **Of the two orders of UTF-16, the one chosen is the one read**, as R-022 and R-072 say, whatever the
   file's mark. Notepad reads a marked file in the order of its mark, and one without a mark as
   little-endian, and only saves in the order chosen. So a file marked `FF FE` opened as `UTF-16 BE`, or
   one marked `FE FF` opened as `UTF-16 LE` or with `/w`, shows its text in Notepad and other characters
   here; and a big-endian file without a mark opened as `UTF-16 BE` shows its text here and never in
   Notepad.
3. **The switch `/.SETUP`**, which `notepad.exe` holds for Windows' own setup (read from its
   disassembly, not tried), is a path like any other.
4. **The item `GB18030`**, which Notepad adds to both Encoding lists on a Windows whose ANSI code page is
   936 (read from its disassembly), is left out: R-022 and R-025 name every item.

## Alternatives rejected

- **The first 1,024 bytes in Open, as Notepad.** Four of the six files tried opened wrong through it,
  and all six right from the command line.
- **`GB18030` on a Chinese Windows.** A sixth encoding for the text model, with characters of four
  bytes, which nobody asked for and this machine cannot test.

## Consequences

- `R028_AutoDetect_ThroughOpen_ExaminesTheWholeFile` holds the four files Notepad opens wrong.
