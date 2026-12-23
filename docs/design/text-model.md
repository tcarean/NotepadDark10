# The text model

**Covers:** `src/NotepadDark10.Core/Text/`, and `src/NotepadDark10.App/Services/WindowsTextUnicodeTest.cs` with
`src/NotepadDark10.App/Interop/Advapi32.cs`.

`NotepadDark10.Core.Text` holds a text without a window: the file's bytes as they were opened,
what is typed, the order of the two, and the counts of lines and characters, which a background
scan fills. Stage 03 of the plan built it; the editing model (stage 04) and the text area
(stage 05) build on it. Why it is cut this way is ADR 0044; how Auto-Detect asks Windows is
ADR 0046.

## Sources and units

A text reads from two sources, each a `TextSource` with its `TextCodec` and its `SourceIndex`:

- `FileText`, the opened file. Its bytes are an `IByteSource`: `MemoryByteSource` for a file of
  up to 256 MiB, read whole and released, or `FileByteSource` for a larger one, held through
  its handle with `FileShare.ReadWrite` and no `FileShare.Delete` (R-059), its length fixed when
  opened, with a cache of eight 64 KiB blocks for short reads. Its positions are its bytes; its
  text starts at `Origin`, after the byte order mark. A save over the held file needs it open to
  deletes: `AllowReplace` opens a second handle that shares them and swaps it in, the two
  overlapping, so that the file is held throughout; `ForbidReplace` goes back after a save that
  failed. Neither swaps when the path names another file by now (`TrySwap`), as it does after a
  save that replaced the file and could not open it again: the pieces are places in the old
  bytes, which only the old handle still reads. A read that meets the handle just swapped
  out reads again through the new one.
- `AddBuffer`, everything typed, pasted or replaced: UTF-16 in chunks of 32 Ki code units that
  never move. Its positions are its code units (`UnitSize` 2). One thread appends; a reader of
  an older snapshot reads only below the length it saw.

A `Piece` is a range of one source in that source's positions; a document position is an offset
into the pieces laid end to end, so it counts a file's bytes and the add buffer's code units
alike. A position is always on a character boundary and never between a CR and its LF; the
callers keep it so (`TextDocument.Replace` does not check). `TextSource.PositionsPerUnit` is
what one code unit takes: 2 in a UTF-16 file, else 1.

## Codecs

`TextCodec.For(kind, ansiCodePage)` gives a shared, stateless codec. Every span given to it
starts on a character boundary; `isEnd` says whether the span reaches the text's end, so that a
sequence it cuts is invalid rather than incomplete.

- `Utf8Codec` decodes valid text with `Utf8.ToUtf16` and an invalid sequence by Windows' rule
  (`SegmentLength`): a lead byte takes the continuation bytes after it up to its length; a second
  byte outside the narrow range of `E0`, `ED`, `F0`, `F4` ends the sequence after two bytes;
  each such segment is one U+FFFD. A byte that is not a continuation byte always starts a
  segment, so `AlignBack` decodes forward from the nearest one, at most 3 bytes back.
  `CountChars` counts with `Utf8.IsValid` and `Encoding.UTF8.GetCharCount` when the span is
  valid, and by decoding when it is not.
- `Utf16Codec`, either order, copies units (`BinaryPrimitives.ReverseEndianness` for BE). A
  lone surrogate is kept; an odd last byte decodes to nothing but stays in the file. A position
  between the halves of a pair is not a boundary. Line breaks are searched on whole units. The
  odd byte is no unit: the readers' unit reads give -1 at it and at a position inside a unit
  (off the grid), and the index reads no unit off the grid. It decodes to nothing, so it is seen
  through, as Notepad, which drops the byte, shows the text: a CR before it and an LF typed after
  it are one CR LF. A range ending in it ends in that CR; a range of it alone has a known summary
  of no unit, which `Summary.Join` and the tree's break search see through (`IsWithoutUnits`);
  the readers' end of a CR's break looks past it for the LF (`AfterLfOfCr`), and the unit before a
  position just after it is the last whole unit before it (`PreviousUnitStart`). A pair typed in two appends can straddle a block
  start of the add buffer's index; `OffsetOfColumn` steps back before it.
- `SingleByteCodec`: a table of 256 characters made from the framework's encoding.
- `DoubleByteCodec` (932, 936, 949, 950): a lead-byte table and a 64 Ki table of pairs made on
  first use. A lead byte takes whatever byte follows it, a CR or LF included, as
  `MultiByteToWideChar` does (`docs/notepad-reference.md`), so such a CR or LF is no line break.
  It is not self-synchronising, but a byte that cannot lead always ends a character: the bytes
  that can lead before a position, back to one that cannot or to a known boundary (a piece's
  start), pair up from there. An odd run makes the next byte a trail byte (`IsTrail`), and
  `BoundaryAtOrBefore` gives the boundary at or one byte before a position. The codec's
  line-break searches take spans that start on a boundary and skip a CR or LF that is a trail
  byte; the forward reads of the reader and the index start each chunk on a boundary, the
  index's check of the unit before a position (`UnitIs`) asks `IsTrail` too, and `LineStart`
  reads back in raw chunks and settles a CR or LF from the run before it in the chunk, following
  the run into the source only when it reaches the chunk's start (`LastDoubleByteBreak`), so a
  long run is walked once.

Both ANSI codecs encode through `LookAlikeFallback`: a character the code page cannot hold becomes the one
Windows' `WideCharToMultiByte` gives in its place, or `?` (ADR 0056). It asks the framework's own code
page for each of the 65,536 units, once, when the first such character comes, and adds from a table the
few Windows gives and the framework does not: 28 in the single-byte pages, two in 932. A character is
lost, for string 27, when it does not read back as itself (`DocumentSaver.HasCharactersAnsiCannotHold`),
which is what Windows' flag `WC_NO_BEST_FIT_CHARS` tells Notepad.

`TextEncodingKinds.DisplayName` gives strings 32 to 35 and 58.

## Auto-Detect

`EncodingDetector.Detect(examined, fileLength, test)`: a mark (`EF BB BF`, `FF FE`, `FE FF`)
decides and is not part of the text; an empty file is UTF-8; else `ITextUnicodeTest` is asked,
and its yes counts unless the flags it reports are `0x0002` alone and the file is under 100
bytes; else valid UTF-8 is UTF-8 and anything else ANSI. `FileOpener` examines a file of up to
256 MiB whole and a larger one by its first 64 MiB: then the bytes asked about keep the parity
of the file's size, since an odd size alone makes `IsTextUnicode` say no and it reads only the
first 512 bytes, and the UTF-8 check stops at the last boundary. The App's
`WindowsTextUnicodeTest` calls `IsTextUnicode` with every test (`-1`), through
`Interop/Advapi32.cs`.

An encoding given, by the Open dialog's list or a switch of the command line, is the file's whatever its
bytes (`FileOpener.Given`). A mark is left out only when it is that encoding's own: in `UTF-8`, which has
none, `EF BB BF` is text, as in Notepad.

## The index

`SourceIndex` cuts its source into blocks of 64 KiB from `Origin`. At each block start it keeps
the line breaks, the UTF-16 code units and, for the add buffer, the UTF-8 and ANSI bytes of the
characters that start before it, and how far after the start the block's first character starts
(0 to 3: a character cut by the block edge belongs to the block it starts in). The line breaks
are counted as a prefix of the source: every CR, LF and CR LF is one, a CR LF counted at its CR,
so a CR just before a block counts there and the LF after it does not.

One writer calls `Extend` with the bytes after what it has counted; `Publish` makes them visible.
Readers read `indexed` first and the arrays after it; the arrays are replaced whole when the add
buffer's grow, never changed below what was published, so a reader's copy stays valid.

`TrySummarize(start, length)` answers from the counts at the two ends: the count at a block
start plus a scan of at most one block (`TryPrefix`). A range read standing alone counts an LF
first even after a CR before it, so the difference of the two prefixes gains one there.
`FindLineBreak` and `FindUtf16` search the block starts by bisection, then scan one block.

## Summaries and the piece tree

`Summary` is the monoid of a stretch of text: its length, line breaks and UTF-16 length (each -1
while not known), the typed text's length and its size in UTF-8 and ANSI (for R-052's 4 GiB),
and whether it starts with LF or ends with CR. `Join` adds the counts and takes one break away
when a CR ends the left and an LF starts the right, so a CR in the file and an LF typed after it
are one break.

`PieceTree` is an immutable B-tree, at most 32 pieces a leaf and 32 children a node. A node
caches its summary, boxed, once every count of it is known; while the scan has not passed it,
it is recomputed when asked, from its children's caches. That is safe from any thread, since an
index only grows. `Replace` is a split at each end of the range and two joins: `Split` copies
the path to the position, cutting a piece in two there; `Join` descends the taller tree's edge
to the other's height and `MergeSame` merges the two nodes there and the nodes of the seam all
the way down, splitting a node of more than 32 into halves. Adjacent pieces that continue each
other in one source become one, so typing at one place extends one piece. Every node off the
two paths is shared with the old tree. `FromPieces` builds a tree level by level. `Slice` is the
two splits alone, and `Replace` also takes a tree over the same sources: with them the undo step
takes text out and puts it back in a time that does not grow with the text.

Lookups descend by length (`PiecesFrom`, `PiecesBefore`, `Summarize`), by line breaks
(`FindLineBreak`, carrying whether the text before a node ends in CR) and by UTF-16 code units
(`FindUtf16`).

## Reading

`DocumentReader` reads one snapshot; it keeps a buffer, so one reader belongs to one thread.
`ReadChars` and `ReadCharsBack` decode piece by piece in chunks of at most 64 KiB, never
splitting a surrogate pair. `LineStart`, `LineEnd` and `NextLineStart` scan the raw bytes for
the nearest CR or LF with the codec, without the index; `LineEnd` can stop at a limit, so that
the view learns that a line is long without reading it to its end. `TryCountChars` and
`TryCountLineBreaks` answer from the index alone, or not at all. `LineEnd` takes the end of a
line that has no break in its first chunk from the index, when the scan has passed it, so End on
a long line reads nothing along it. `CountLeading` counts the positions from one on whose raw
bytes or typed code units an `ICodeUnitScan` passes, without decoding them, where each code unit
is one position; a UTF-16 file ends the count. `NextCaretStop` and `PreviousCaretStop` step one
text element (`StringInfo`), which makes a base and its combining marks, a surrogate
pair and CR LF one step, as stage 01 measured; the previous stop reads 32 characters back, so a
cluster longer than that is cut. `CountChars` and `OffsetOfColumn` use the index where it is
known and decode where it is not.

## Not known yet

`TryGetLineNumber`, `TryGetLineStart`, `TryGetLineCount` answer only when the scan has published
past every piece before the position: for a file piece, its source's `indexed` covers it; the add
buffer is always counted. Until then they return false, which the status bar shows as `Ln ?`
(R-053). `IndexScanner` clears it: it reads the file from its origin in steps of 1 MiB, extends
the index, publishes at most every 50 ms and at the end, and raises `FileText.Progress` each
time, on its own thread. It notes the line end of the first break it meets (R-029); until one
is met, and for a file with none, the text's line end is CRLF. It also counts the longest line in
UTF-16 code units (`FileText.LongestLine`), which the horizontal scroll bar of a long text
follows: a line is counted only when its bytes could make it the longest, as no encoding takes
fewer bytes than code units, and the part of a line a step ends in always, so that a line across
steps is counted whole. The typed text is not in it. `FileOpener` scans a file under
4 MiB before it returns and starts the scan on a background task otherwise. `Dispose` cancels
the scan, waits for its step, and closes the file.

## The document after a save

A text read whole stays over its bytes: `SavedTo` gives the same pieces the new path, encoding
and identity, so `Encoding` can differ from the file's codec, which still reads the pieces. A
text over a held file, or saved to one over 256 MiB, becomes a new document of one piece over the
saved file, with a scan of its own and a new add buffer (`docs/design/editing.md`, which also says
when it has to stay over its old bytes instead). `FromFile`
then takes the line end the text had, which a save does not change even when the first line break
is another one by now (R-029); `SettledLineEnding` is null while the scan that would find it is
still under way, and the new file's scan decides.

## What was measured (2026-12-19, reference machine, warm cache)

- Reading `big-1g.txt` in 1 MiB steps: by handle (`RandomAccess.Read`) 0.540 to 0.689 s, by a
  memory-mapped view 0.699 to 0.829 s; private bytes about 10 MB either way. The handle is kept:
  a read error there is an exception, in a mapped view it ends the process.
- Counting `big-1g.txt` read by handle: line breaks with `IndexOfAny` 0.56 to 0.58 s, the UTF-16
  length with `Encoding.UTF8.GetCharCount` 0.44 to 0.59 s, both in one pass 0.59 to 0.69 s; in
  memory, 1 GiB counted in 0.15 s (breaks) and 0.09 s (UTF-16).
- `Utf8.IsValid`: 64 MiB of ASCII 5.5 to 6.0 ms, of Cyrillic 22.5 ms; 256 MiB of ASCII 27 to
  31 ms, of Cyrillic 73 ms: what R-028's examination adds to an open, at most.
- The whole scan through `FileOpener` (V-001 and V-002 of `docs/validation.md`): `big-1g.txt`
  counted in 1.53 to 1.71 s, `one-line-100m.txt` in 0.14 to 0.20 s.
