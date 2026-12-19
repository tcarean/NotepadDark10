# 0046. Auto-Detect asks Windows' IsTextUnicode, and UTF-8 is decoded as Windows decodes it

Date: 2026-12-19
Status: accepted 2026-12-19

## Context

R-028 takes a file without a byte order mark for UTF-16 LE "when Notepad reads the file so",
and shows as many `�` for an invalid sequence as Notepad shows. Stage 03 of the plan measured
both (`docs/notepad-reference.md`, "Encodings without a byte order mark", 2026-12-19). Notepad
asks Windows' `IsTextUnicode` for every test and rejects its yes only when the test reported is
`IS_TEXT_UNICODE_STATISTICS` alone and the file is under 100 bytes: read from the disassembly
of `notepad.exe` and confirmed on 49 files, `Bush hid the facts` and 98 bytes of Cyrillic in
UTF-16 LE opening as `UTF-8`, 100 bytes of it as `UTF-16 LE`. `IsTextUnicode`'s statistics are
not documented; it reads the first 512 bytes and the size. Notepad decodes UTF-8 with
`MultiByteToWideChar`, which gives one `�` for two bytes where .NET's `Encoding.UTF8` gives two
(`ED A0 80` shows two `�`, .NET three): 25,128 of 509,704 short sequences differ. The stage's
design keeps every decision in Core (`net10.0`, ADR 0002) and every P/Invoke in the App
(ADR 0044).

## Decision

Core's `EncodingDetector` applies Notepad's rule to the answer of an `ITextUnicodeTest` it is
given, which the App implements with Windows' `IsTextUnicode`, as the App passes the ANSI code
page; Core's UTF-8 codec is written to Windows' rule of replacement, checked against
`MultiByteToWideChar`, not .NET's.

## Alternatives rejected

- **`IsTextUnicode`'s statistics written again in Core.** They are undocumented, so a copy could
  only be compared with Windows on the cases tried, and a file that differs opens in another
  encoding than Notepad's, which R-028 forbids.
- **A P/Invoke in Core.** Core would then call Windows, which every other outside service does
  through the App (ADR 0044), and Core's tests could not choose the answer.
- **.NET's `Encoding.UTF8` for decoding.** It gives more `�` than Notepad for the 25,128
  sequences above.

## Consequences

- Core's tests drive the detector with a fake `ITextUnicodeTest`; an in-process test of
  `NotepadDark10.UiTests` runs the App's implementation through the detector over the measured
  table of `docs/notepad-reference.md`.
- A file over 256 MiB is examined by its first 64 MiB (R-028): an odd size is passed as an odd
  number of bytes, so `IsTextUnicode` answers for the whole file as it reads only the first 512
  bytes and the size.
- The UTF-8 codec keeps a test of the replacement table measured against Windows; a change to
  the decoder that alters it is a finding, not a test to edit.
