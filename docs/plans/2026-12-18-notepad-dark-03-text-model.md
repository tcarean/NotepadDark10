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

(filled at wrap-up)
