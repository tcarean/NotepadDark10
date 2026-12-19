# 2026-12-18 Notepad Dark, stage 03: the text model

Branch: `feature/Build-the-text-model`. Needs: 01, 02. Closes: no requirement; builds toward
R-028, R-029, R-030, R-052, R-053 and R-059.
Read first: R-028, R-029, R-030, R-052, R-053, R-058, R-059 and "How the figures are measured"
in `docs/requirements.md`; in `docs/notepad-reference.md`, what stage 01 wrote on encodings and
line ends; `docs/validation.md`.

## Goal

`NotepadDark10.Core.Text` opens a file of up to 4 GiB in any encoding of R-028 and answers,
without a window: what are the characters from this position on, where does this line start
and end, which line is this, how many characters are between these two positions. It does so
before the whole file has been read, and it never changes a byte it was not asked to change.

## Measure first

1. Generate `big-1g.txt` and `one-line-100m.txt` (step 2) and measure, on a warm cache, reading
   the 1 GiB sequentially in 1 MiB steps two ways: `RandomAccess.Read` on a file handle, and a
   memory-mapped view. Record seconds and the process's private bytes for each. The design
   below takes the handle unless the mapped view is the only one to reach the figures: a read
   error on a handle is an exception the program can show (string 1), on a mapped view it ends
   the process.
2. Counting on the 1 GiB: the line breaks with `IndexOfAny`, and the UTF-16 length of the
   UTF-8 bytes. Both together must leave room in R-053's 10 s on a cold cache (about 2 s of
   reading at 500 MB/s); record the figures.
3. `Utf8.IsValid` over 64 MiB and over 256 MiB: the time R-028's examination adds to an open.

## Design

Sources:

- `IByteSource`: `long Length`, `void Read(long offset, Span<byte> destination)`, `Dispose`.
  `MemoryByteSource` holds a whole file of up to 256 MiB (R-059) in one array.
  `FileByteSource` holds a handle opened for reading with `FileShare.ReadWrite` and no
  `FileShare.Delete`, so that other programs may append and none may delete or rename (R-059);
  its length is fixed when it opens, and what is appended later is not seen. It keeps a small
  cache of 64 KiB blocks for the UI thread's short reads; long scans read past the cache.
- `AddBuffer`: append-only UTF-16, in chunks, never moved. Everything typed, pasted or put in
  by Replace goes here.

Encodings:

- `TextEncodingKind`: `Ansi`, `Utf16LE`, `Utf16BE`, `Utf8`, `Utf8Bom`, with the names of
  strings 32 to 35 and 58.
- `TextCodec`, one per kind, working on raw bytes with no state kept between calls:
  `Decode(bytes, chars, isEnd, out bytesUsed, out charsWritten)` (it stops before a sequence
  cut by the end of the span unless `isEnd`, and writes U+FFFD for an invalid sequence, as many
  as stage 01 measured); `CountChars`; `IndexOfLineBreak` and `LastIndexOfLineBreak` on the raw
  bytes; `AlignForward` and `AlignBack` to a character boundary; `Encode` and `GetByteCount`.
  UTF-8 and UTF-16 are written here, over the framework's vectorised primitives. ANSI is the
  code page the App passes in (`GetACP`; 1252 on the reference machine): a 256-entry table for
  a single-byte code page, the UTF-8 codec when the code page is 65001, and the framework's
  `Encoding` (with `CodePagesEncodingProvider`) for a double-byte one, which is decoded from a
  line start or a block start the index marks as a character boundary. A codec for the add
  buffer (UTF-16, native order) lets every reader treat the two sources alike.
- `EncodingDetector` (R-028): the byte order marks; else valid UTF-8 means `Utf8`, anything
  else `Ansi`; plus the rule stage 01 measured for UTF-16 without a mark. A file of up to
  256 MiB is examined whole, a larger one by its first 64 MiB, cut back to a character boundary.
  The mark is not part of the text: the document starts after it.

The index:

- `SourceIndex`, one for the file and one for the add buffer: per block of 64 KiB, the line
  breaks that start in it, the UTF-16 code units of the characters that start in it, whether
  its first unit is LF and its last CR, and, for a double-byte code page, whether it starts on
  a character boundary; with running totals. A lone CR, a lone LF and CR LF are each one line
  break (stage 01's fact 20 confirms or changes this). `TrySummarize(start, length)` answers
  for any range from the totals and two partial-block scans, or says "not known yet".
- `IndexScanner`: a background task that reads the file once, start to end, in 1 MiB steps,
  fills the index, publishes how far it is (`ScannedLength`) at most 20 times a second, reports
  the first line break it meets (R-029: the file's line end; CRLF until one is found, and for
  a file with none) and then completion. A file under 4 MiB is scanned before `Open` returns.
  The add buffer's index is filled as text is appended.

The pieces:

- `Piece`: source (file or add buffer), start, length, in the source's units: bytes of the
  file, code units of the add buffer.
- `Summary`, a monoid: length; line breaks and UTF-16 length, each known or not; the added
  text's size in UTF-8 and in ANSI; starts-with-LF and ends-with-CR. Two summaries join with
  one line break fewer when the left ends in CR and the right starts with LF.
- `PieceTree`: an immutable B-tree (32 to a node) of pieces, each node caching its summary;
  an unknown part is recomputed when asked and cached once known, which is safe from any thread
  since the index only grows. `Replace(offset, removeLength, pieces)` returns a new tree that
  shares every untouched node; `FromPieces` builds one from a list in one pass (Replace All).
  Lookups by offset, by line break count and by UTF-16 count go down the tree.
- A document position is a `long` offset into the pieces laid end to end, always on a character
  boundary and never between a CR and its LF.

The document:

- `TextDocument` (immutable): tree, sources, the file's codec, the encoding to save in, the line
  end, the file's path and identity. `DocumentReader` over it: `ReadChars(offset, span)` forward
  and backward across pieces; `LineStart(offset)`, `LineEnd(offset)`, `NextLineStart(offset)` by
  scanning raw bytes for the nearest line break; `NextCaretStop` and `PreviousCaretStop` (the
  stops stage 01 measured); `TryGetLineNumber(offset)`, `TryGetLineStart(line)`,
  `TryGetLineCount()`, which fail while the scan has not passed the pieces before the position;
  `CountChars(from, to)` and `OffsetOfColumn(lineStart, column)`, from the index where it is
  known and by decoding where it is not.
- `FileOpener.Open(path, encoding or detect, options)`: the options are the ANSI code page and
  the three sizes (256 MiB read whole, 64 MiB examined, 4 GiB at most). It returns a document
  with its scanner started, or `OpenError`: `NotFound`, `AccessDenied` (string 26),
  `InUse` (string 1), `TooLarge` (string 8: a file of more than 4,294,967,296 bytes), `Failed`.
  A file is first opened sharing reads, writes and deletes; one over 256 MiB is then held as
  `FileByteSource` says.

## Steps

1. `docs/validation.md`, `docs/validation.json`: the first cases, their figures `null`: V-001,
   `big-1g.txt`, the index is complete and counts 13,421,773 lines within 10 s (R-053); V-002,
   `one-line-100m.txt`, opens and counts 104,857,600 characters within 2.0 s (R-058). Each case
   carries the requirement's limit and, once measured, the measured value and its tolerance.
   `ValidationTests` (`Category=Validation`) as `docs/validation.md` describes; rewrite the
   "no case yet" paragraphs of `.claude/skills/validate/SKILL.md`, `/new-feature` step 6 and
   `/wrap-up` step 2.
2. `LargeFiles` in the tests' support code: writes the two files of "How the figures are
   measured", byte for byte as defined, into the folder `TestData.Large` resolves, when they
   are absent or of the wrong size. A unit test checks the generator on a 3-line variant.
3. Tests first, red, in `NotepadDark10.Tests`, then the code, in this order:
   codecs (round trips; every invalid UTF-8 form of stage 01; a cut sequence at a span's end;
   `AlignBack` in the middle of a 4-byte sequence and of a surrogate pair); the detector (the
   table of stage 01's fact 19, and R-028's two examples as `R028_` tests); `SourceIndex`
   against a naive count, on seeded random bytes with CR, LF and CR LF across block edges;
   `PieceTree` against a naive string, 10,000 seeded random replaces, with summaries compared
   after each, and CR and LF joined from two pieces; the reader's navigation; `TryGet...`
   answering "not known" behind a scanner stopped half way; `FileOpener` on temporary files:
   each `OpenError` (a handle held without sharing; `icacls` denying reads; a sparse file of
   4 GiB + 1 byte), a file of 4 GiB exactly, a file another handle is appending to (R-030), a
   file over 256 MiB that cannot be deleted while open and can be after `Dispose` (R-059).
4. `docs/design/text-model.md`, with its row in the index: the units, the summary, how a
   position is found, what "not known yet" means and who clears it, and the figures of
   "Measure first" with their date.
5. Run the two validation cases, paste the output, write the figures into `validation.json`
   and the date into `validation.md`.

## Verification

- The gate green; the red runs pasted.
- `dotnet test NotepadDark10.sln -c Release --filter "Category=Validation"`: V-001 and V-002
  within their limits, output pasted.
- `scripts/mutate.ps1 -Mutate "**/Text/PieceTree.cs"` and `"**/Text/SourceIndex.cs"`: the score
  and the survivors reported; survivors become proposed tests (`/mutate`), not changes here
  unless one shows a bug.
- No `int` holds a position: `Grep` the folder for `int offset`, `int position`, `int line`.

## What deviated

Filled at wrap-up, 2026-12-19.

- **Measure first, as expected.** Reading by handle beat a mapped view (0.54 to 0.69 s against
  0.70 to 0.83 s for 1 GiB, about 10 MB private bytes either way), so the handle is kept;
  counting both figures in one pass took 0.59 to 0.69 s; `Utf8.IsValid` took 6 to 22 ms on 64 MiB
  and 27 to 73 ms on 256 MiB. The figures are in `docs/design/text-model.md`.
- **The UTF-16 rule, measured: Windows' own function.** Notepad asks `IsTextUnicode` with every
  test and rejects its yes only for the statistical test alone in a file under 100 bytes (read
  from its disassembly, confirmed on 49 files; `docs/notepad-reference.md`). The statistics are
  undocumented, so Core does not copy them: `EncodingDetector` applies Notepad's rule to the
  answer of an `ITextUnicodeTest` that the App implements (`Services/WindowsTextUnicodeTest.cs`,
  `Interop/Advapi32.cs`), and `FileOpenOptions` carries it beside the code page. ADR 0046, accepted
  on 2026-12-19, records it; an in-process test of `NotepadDark10.UiTests` runs the real function
  over the measured table. This added a type the design did not name; it changes no other part.
- **UTF-8 decoded by Windows' rule.** Windows' `MultiByteToWideChar`, which Notepad uses, gives
  fewer `�` than .NET for 25,128 of 509,704 short sequences (`ED A0 80`: two, .NET three); the
  codec follows Windows', checked against it on every sequence. Also measured: an odd last byte
  in UTF-16 shows nothing, a lone surrogate is kept, and .NET's code page 1252 equals Windows'.
- **`IByteSource` is not `IDisposable`.** Only `FileByteSource` holds something to release; with
  `Dispose` on the interface the add buffer would own a disposable it never releases (CA1001).
- **The index keeps where each block's first character starts** (0 to 3 bytes after the block
  start) in place of the planned flags "first unit LF, last unit CR" and "starts on a boundary":
  the flags are read from the bytes when needed, and the offset serves UTF-8, UTF-16 and the
  double-byte code pages alike.
- **`TextDocument` has `Replace` and `Dispose`.** `Replace` puts text in the add buffer and the
  tree, which the tests needed to build texts of several pieces; stage 04's `Editor` builds on
  it. `Dispose` releases the file for every snapshot of the text (R-059).
- **Lines are numbered from 1** in `TryGetLineNumber` and `TryGetLineStart`, as the status bar
  shows them.
- **Caret stops are text elements** (`StringInfo`): they give the three stops stage 01 measured;
  stops Notepad makes in other scripts were not measured.
- **An encoding given** (the Open dialog's list, `/a`, `/w`) skips a byte order mark only when it
  is that encoding's own; what Notepad does there was not measured.
- **The figures are on a warm cache**: V-001 1.53 to 1.71 s, V-002 0.14 to 0.20 s. The cold
  cache needs a restart or RAMMap (stage 15, the owner's part). The two generated files are in
  the manifest with their hashes.
- **The typed text's UTF-8 size** counts a surrogate pair appended in two calls (as `WM_CHAR`
  delivers it) as two lone surrogates, 6 bytes instead of 4; the figure serves only R-052's
  4 GiB limit.
- **Two rules settled in the review** (2026-12-19), both as Windows reads the text. In a
  double-byte code page a CR or LF after a lead byte is its trail byte, so no line break
  (measured, `docs/notepad-reference.md`). The odd last byte of a UTF-16 file is seen through: a
  CR before it and an LF typed after it are one break. `docs/design/text-model.md` says how.
- **Three fixes of `FileOpener` have no test**, by the owner's decision of 2026-12-19, an
  exception to the rule "Test before fix": the write time read from the handle before the
  content; the length and write time of a file over 256 MiB read from the handle that stays open;
  that handle released when reading them fails. Each needs the file replaced, or the disk
  failing, between two calls, which a test could only do through a hook made for it.
- **The figures after the review**, four runs alternating with the code before it, on a warm
  cache: V-001 0.91 to 1.02 s (before 0.94 to 1.03 s), V-002 0.08 to 0.11 s (before 0.09 to
  0.11 s, and 0.41 s in its first run). The fixes cost no time; the recorded values stay.
- **Mutation testing** (`scripts/mutate.ps1`, 2026-12-19; `tests/NotepadDark10.Tests/stryker-config.json`
  now leaves `Category=Validation` out, as the gate does: under Stryker's instrumentation the
  two cases rescan 1 GiB, and the first run had not finished its coverage pass after 30
  minutes). `**/Text/PieceTree.cs`: 77.8 % (257 mutants: 163 killed, 37 timeouts, 8 survived,
  49 not covered), 63 minutes. `**/Text/SourceIndex.cs`: 60.7 % (280: 111 killed, 59 timeouts,
  79 survived, 31 not covered), 72 minutes. No survivor shows a bug; they are proposed tests,
  not changes here:
  - the lookups by line break and by UTF-16 unit through inner nodes (`FindBreak`, `FindUnits`
    on a tree of several levels) and in a piece that is not the first of its leaf or does not
    start at 0 (`found - p.Start`, `remaining -= fewer`), and on an empty text;
  - a text that starts with LF (`FindLineBreak`'s first `crBefore`), and `PiecesBefore` on an
    empty text and at a position where a piece starts;
  - `SourceIndex.FindLineBreak` and `FindUtf16` on the add buffer (2 bytes a position) from a
    start above 0, from the scanned length exactly, with an LF first whose CR is in the range
    before (`adjust`), with a CR ending a 64 KiB read and its LF starting the next, and with
    the n-th break a CR whose LF is the range's last unit;
  - the bisection over block starts in both lookups: its mutants survive because the forward
    scan from an earlier block finds the same answer, only later; a test can catch them only
    through the number of bytes read.
