// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copyright (C) 2026 Tudor Carean
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Globalization;
using System.Runtime.InteropServices;

namespace NotepadDark10.Core.Text;

/// <summary>
/// Reads a <see cref="TextDocument"/>: its characters forward and backward across pieces, its
/// lines by scanning the raw bytes for the nearest break, the caret stops, and the counts the
/// index answers once the scan has passed them. Every position given and returned is a document
/// position on a character boundary.
/// </summary>
/// <param name="document">The snapshot read.</param>
public sealed class DocumentReader(TextDocument document)
{
    /// <summary>The bytes one read of a source takes at most.</summary>
    private const int ChunkBytes = 64 * 1024;

    /// <summary>The characters read around a position to find a caret stop.</summary>
    private const int CaretWindow = 32;

    /// <summary>The pieces read.</summary>
    private readonly PieceTree tree = document.Tree;

    /// <summary>A buffer for raw bytes, reused by the reads of this reader.</summary>
    private readonly byte[] buffer = new byte[ChunkBytes + 16];

    /// <summary>The document read.</summary>
    public TextDocument Document { get; } = document;

    /// <summary>Reads characters forward.</summary>
    /// <param name="offset">Where to start.</param>
    /// <param name="destination">Where the UTF-16 code units go; the read stops when it is full, never after half a pair.</param>
    /// <param name="end">The position after the last character read.</param>
    /// <returns>The code units read.</returns>
    public int ReadChars(long offset, Span<char> destination, out long end) => Decode(offset, tree.Length, destination, out end);

    /// <summary>Reads characters forward, up to a position.</summary>
    /// <param name="offset">Where to start.</param>
    /// <param name="limit">The position not to pass.</param>
    /// <param name="destination">Where the UTF-16 code units go.</param>
    /// <param name="end">The position after the last character read.</param>
    /// <returns>The code units read.</returns>
    internal int ReadChars(long offset, long limit, Span<char> destination, out long end) =>
        Decode(offset, Math.Min(limit, tree.Length), destination, out end);

    /// <summary>Reads the characters that end at a position.</summary>
    /// <param name="offset">Where the characters end.</param>
    /// <param name="destination">Filled from its start with the characters in order; the read stops when it is full or at the text's start.</param>
    /// <param name="start">The position of the first character read.</param>
    /// <returns>The code units read.</returns>
    public int ReadCharsBack(long offset, Span<char> destination, out long start)
    {
        int filled = 0;
        long position = offset;
        bool stopped = false;
        foreach ((Piece piece, long pieceStart) in tree.PiecesBefore(offset))
        {
            TextSource source = tree.Sources.Get(piece.Source);
            TextCodec codec = source.Codec;
            long low = piece.Start;
            long high = piece.Start + (position - pieceStart);
            while (high > low && filled < destination.Length)
            {
                int need = destination.Length - filled;
                long window = Math.Min(high - low, Math.Min(ChunkBytes, ((long)need * codec.MaxBytesPerUtf16Unit) + 4) / source.UnitSize);
                long from = AlignForward(source, high - window, low, high);
                if (from == high)
                {
                    from = AlignBack(source, high - 1, low);
                }

                char[] chars = new char[(int)((high - from) * source.UnitSize) + 2];
                int count = DecodeSource(source, from, high, chars);
                int take = Math.Min(count, need);
                long takenFrom = from;
                if (count > take)
                {
                    // Find where the characters not taken end; decoding them again writes the
                    // same code units into the same places. A pair across that point is left out.
                    int skip = count - take;
                    int skipped = DecodeSource(source, from, high, chars.AsSpan(0, skip), out long after);
                    if (skipped < skip)
                    {
                        skipped = DecodeSource(source, from, high, chars.AsSpan(0, skipped + 2), out after);
                    }

                    take = count - skipped;
                    takenFrom = after;
                }

                chars.AsSpan(count - take, take).CopyTo(destination[(destination.Length - filled - take)..]);
                filled += take;
                high = takenFrom;
                position = pieceStart + (high - piece.Start);
                if (take == 0 && count > 0)
                {
                    // A pair that does not fit: the read ends here, inside this piece. A window
                    // of no character (the odd last byte of a UTF-16 file) is passed instead.
                    stopped = true;
                    break;
                }
            }

            if (stopped || filled == destination.Length)
            {
                break;
            }
        }

        destination[(destination.Length - filled)..].CopyTo(destination);
        start = position;
        return filled;
    }

    /// <summary>The start of the line that holds a position: after the last line break before it.</summary>
    /// <param name="offset">The position.</param>
    /// <returns>The line's start.</returns>
    public long LineStart(long offset)
    {
        foreach ((Piece piece, long pieceStart) in tree.PiecesBefore(offset))
        {
            TextSource source = tree.Sources.Get(piece.Source);
            long low = piece.Start;
            long high = piece.Start + (Math.Min(offset, pieceStart + piece.Length) - pieceStart);

            // The odd last byte of a UTF-16 file is no unit: the units end before it.
            high -= (high - source.Origin) % source.PositionsPerUnit;
            while (high > low)
            {
                long take = Math.Min(high - low, ChunkBytes / source.UnitSize);
                take -= take % source.PositionsPerUnit;
                if (take == 0)
                {
                    break;
                }

                long from = high - take;
                Span<byte> bytes = buffer.AsSpan(0, (int)(take * source.UnitSize));
                source.Read(from, bytes);
                int at = source.Codec is DoubleByteCodec doubleByte
                    ? LastDoubleByteBreak(doubleByte, source, bytes, from, low)
                    : source.Codec.LastIndexOfLineBreak(bytes);
                if (at >= 0)
                {
                    return pieceStart + (from + (at / source.UnitSize) + source.PositionsPerUnit - piece.Start);
                }

                high = from;
            }
        }

        return 0;
    }

    /// <summary>
    /// The last line break in bytes of a double-byte code page that need not start on a
    /// character boundary: a CR or LF is a trail byte when the bytes that can lead just before it
    /// are odd in number. Only a run that reaches the bytes' start is followed into the source,
    /// once a read at most, so a long run costs one walk.
    /// </summary>
    /// <param name="codec">The code page.</param>
    /// <param name="source">The source read.</param>
    /// <param name="bytes">The bytes read.</param>
    /// <param name="from">The source position they start at.</param>
    /// <param name="floor">A character boundary at or before it: the piece's start.</param>
    /// <returns>The index of the last CR or LF that is no trail byte, or -1.</returns>
    private static int LastDoubleByteBreak(DoubleByteCodec codec, TextSource source, ReadOnlySpan<byte> bytes, long from, long floor)
    {
        int end = bytes.Length;
        while (end > 0)
        {
            int p = bytes[..end].LastIndexOfAny((byte)'\r', (byte)'\n');
            if (p < 0)
            {
                return -1;
            }

            int b = p - 1;
            while (b >= 0 && codec.IsLeadByte(bytes[b]))
            {
                b--;
            }

            bool trail = b >= 0 ? ((p - 1 - b) & 1) == 1 : codec.IsTrail(source.Bytes, from + p, floor);
            if (!trail)
            {
                return p;
            }

            end = p;
        }

        return -1;
    }

    /// <summary>
    /// The end of the line that holds a position: the position of its line break, or the text's
    /// end. A break further than a chunk away is found through the index when the scan has passed
    /// it, so End on a long line does not read it to its end.
    /// </summary>
    /// <param name="offset">The position.</param>
    /// <returns>The line's end, before its break.</returns>
    public long LineEnd(long offset)
    {
        long limit = offset + ChunkBytes;
        long near = LineEnd(offset, limit);
        if (near != limit || near >= tree.Length)
        {
            return near;
        }

        if (TryGetLineNumber(offset, out long line))
        {
            if (TryGetLineStart(line + 1, out long next))
            {
                // A line break, CR LF too, is one caret stop.
                return PreviousCaretStop(next);
            }

            if (TryGetLineCount(out long count) && count == line)
            {
                return tree.Length;
            }
        }

        return LineEnd(offset, long.MaxValue);
    }

    /// <summary>The end of the line that holds a position, looked for up to a limit.</summary>
    /// <param name="offset">The position.</param>
    /// <param name="limit">The position not to look past; the search may read a chunk beyond it.</param>
    /// <returns>The line's end, before its break, which can lie past the limit when a read found it there; else the limit or the text's end, whichever comes first.</returns>
    internal long LineEnd(long offset, long limit)
    {
        foreach ((Piece piece, long pieceStart) in tree.PiecesFrom(offset))
        {
            if (pieceStart >= limit)
            {
                return limit;
            }

            TextSource source = tree.Sources.Get(piece.Source);
            long low = piece.Start + (Math.Max(offset, pieceStart) - pieceStart);
            long high = piece.End;
            while (low < high)
            {
                long take = Math.Min(high - low, ChunkBytes / source.UnitSize);
                Span<byte> bytes = buffer.AsSpan(0, (int)(take * source.UnitSize));
                source.Read(low, bytes);
                int at = source.Codec.IndexOfLineBreak(bytes);
                if (at >= 0)
                {
                    return pieceStart + (low + (at / source.UnitSize) - piece.Start);
                }

                // The next read starts on a character boundary: before a pair the read cut.
                if (!source.Codec.IsSelfSynchronizing && low + take < high)
                {
                    int whole = source.Codec.AlignBack(bytes, bytes.Length);
                    take = whole > 0 ? whole : take;
                }

                low += take;
                if (pieceStart + (low - piece.Start) >= limit)
                {
                    return limit;
                }
            }
        }

        return Math.Min(tree.Length, limit);
    }

    /// <summary>
    /// Counts the positions from one on whose code units are all among some values, reading the
    /// raw bytes without decoding them: where each code unit is one position, a byte of a file in
    /// UTF-8 or an ANSI code page, or a typed one. A UTF-16 file, whose code units take two
    /// positions, ends the count.
    /// </summary>
    /// <param name="offset">Where to start, on a character boundary.</param>
    /// <param name="limit">The position not to pass.</param>
    /// <param name="scan">Finds the first unit outside the values, all below 0x80, so that none leads a sequence in any encoding.</param>
    /// <returns>The positions counted, up to the first unit that is not among the values.</returns>
    internal long CountLeading(long offset, long limit, ICodeUnitScan scan)
    {
        long counted = 0;
        foreach ((Piece piece, long pieceStart) in tree.PiecesFrom(offset))
        {
            if (pieceStart >= limit)
            {
                break;
            }

            TextSource source = tree.Sources.Get(piece.Source);
            if (source.Codec.UnitBytes != source.UnitSize)
            {
                return counted;
            }

            long low = piece.Start + (Math.Max(offset, pieceStart) - pieceStart);
            long high = piece.Start + (Math.Min(limit, pieceStart + piece.Length) - pieceStart);
            while (low < high)
            {
                int take = (int)Math.Min(high - low, ChunkBytes / source.UnitSize);
                Span<byte> raw = buffer.AsSpan(0, take * source.UnitSize);
                source.Read(low, raw);
                int at = source.UnitSize == 1 ? scan.IndexOfOther(raw) : scan.IndexOfOther(MemoryMarshal.Cast<byte, char>(raw));
                if (at >= 0)
                {
                    return counted + at;
                }

                counted += take;
                low += take;
            }
        }

        return counted;
    }

    /// <summary>The line breaks between two positions, if the index knows them: a range read alone, so an LF first counts.</summary>
    /// <param name="from">The first position.</param>
    /// <param name="to">The position after the last.</param>
    /// <param name="count">The breaks.</param>
    /// <returns>Whether the index knows them.</returns>
    internal bool TryCountLineBreaks(long from, long to, out long count)
    {
        count = from < to ? tree.Summarize(from, to).LineBreaks : 0;
        return count >= 0;
    }

    /// <summary>The UTF-16 code units between two positions, if the index knows them; nothing is decoded.</summary>
    /// <param name="from">The first position.</param>
    /// <param name="to">The position after the last.</param>
    /// <param name="count">The code units.</param>
    /// <returns>Whether the index knows them.</returns>
    internal bool TryCountChars(long from, long to, out long count)
    {
        count = tree.Summarize(from, to).Utf16Length;
        return count >= 0;
    }

    /// <summary>The start of the line after the one that holds a position; the text's end on the last line.</summary>
    /// <param name="offset">The position.</param>
    /// <returns>The next line's start.</returns>
    public long NextLineStart(long offset)
    {
        long end = LineEnd(offset);
        if (end >= tree.Length)
        {
            return tree.Length;
        }

        int unit = UnitAt(end, out int width);
        long after = end + width;
        if (unit == '\r')
        {
            after = AfterLfOfCr(after);
        }

        return after;
    }

    /// <summary>
    /// The caret stop after a position: past one text element, so that a base and its combining
    /// marks, a surrogate pair and CR LF are each one step (as stage 01 measured Notepad).
    /// </summary>
    /// <param name="offset">The position.</param>
    /// <returns>The next stop; the text's end at the end.</returns>
    public long NextCaretStop(long offset)
    {
        if (offset >= tree.Length)
        {
            return tree.Length;
        }

        Span<char> chars = stackalloc char[CaretWindow];
        int n = ReadChars(offset, chars, out long end);
        if (n == 0)
        {
            return end;
        }

        int element = StringInfo.GetNextTextElementLength(chars[..n]);
        return Advance(offset, element);
    }

    /// <summary>The caret stop before a position: back one text element.</summary>
    /// <param name="offset">The position.</param>
    /// <returns>The previous stop; 0 at the start.</returns>
    public long PreviousCaretStop(long offset)
    {
        if (offset <= 0)
        {
            return 0;
        }

        Span<char> chars = stackalloc char[CaretWindow];
        int n = ReadCharsBack(offset, chars, out long start);
        int last = 0;
        int i = 0;
        while (i < n)
        {
            last = i;
            i += StringInfo.GetNextTextElementLength(chars[i..n]);
        }

        return Advance(start, last);
    }

    /// <summary>The character boundary at or before a place, as every position of a text has to be one.</summary>
    /// <param name="offset">A place in the text, from 0 to its length.</param>
    /// <returns>The start of the character the place is inside, within its piece; the place itself between two.</returns>
    internal long CharacterStart(long offset)
    {
        foreach ((Piece piece, long pieceStart) in tree.PiecesFrom(offset))
        {
            return pieceStart + AlignBack(tree.Sources.Get(piece.Source), piece.Start + (offset - pieceStart), piece.Start) - piece.Start;
        }

        return offset;
    }

    /// <summary>The character boundary at or after a place.</summary>
    /// <param name="offset">A place in the text, from 0 to its length.</param>
    /// <returns>The end of the character the place is inside, within its piece; the place itself between two.</returns>
    internal long CharacterEnd(long offset)
    {
        foreach ((Piece piece, long pieceStart) in tree.PiecesFrom(offset))
        {
            return pieceStart + AlignForward(tree.Sources.Get(piece.Source), piece.Start + (offset - pieceStart), piece.Start, piece.End) - piece.Start;
        }

        return offset;
    }

    /// <summary>The number of the line that holds a position, from 1; not known until the scan has passed the text before it (R-053).</summary>
    /// <param name="offset">The position.</param>
    /// <param name="line">The line's number.</param>
    /// <returns>Whether it is known.</returns>
    public bool TryGetLineNumber(long offset, out long line)
    {
        long breaks = tree.Summarize(0, offset).LineBreaks;
        line = breaks + 1;
        return breaks >= 0;
    }

    /// <summary>The start of a line, by its number from 1; not known until the scan has passed it.</summary>
    /// <param name="line">The line's number.</param>
    /// <param name="offset">The line's start.</param>
    /// <returns>Whether the line is known to exist; false past the last line too.</returns>
    public bool TryGetLineStart(long line, out long offset)
    {
        offset = 0;
        if (line <= 1)
        {
            return line == 1;
        }

        if (tree.FindLineBreak(line - 1, out long position) != 1)
        {
            return false;
        }

        // The index ends a CR's break after the CR when the LF is in a later piece.
        if (position > 0 && UnitAt(PreviousUnitStart(position), out _) == '\r')
        {
            position = AfterLfOfCr(position);
        }

        offset = position;
        return true;
    }

    /// <summary>The number of lines: line breaks plus one; not known until the scan is complete.</summary>
    /// <param name="count">The lines.</param>
    /// <returns>Whether it is known.</returns>
    public bool TryGetLineCount(out long count)
    {
        long breaks = tree.Summary.LineBreaks;
        count = breaks + 1;
        return breaks >= 0;
    }

    /// <summary>The UTF-16 code units between two positions: from the index where it is known, else by decoding.</summary>
    /// <param name="from">The first position.</param>
    /// <param name="to">The position after the last.</param>
    /// <returns>The code units.</returns>
    public long CountChars(long from, long to)
    {
        long known = tree.Summarize(from, to).Utf16Length;
        if (known >= 0)
        {
            return known;
        }

        long count = 0;
        char[] chars = new char[16 * 1024];
        long at = from;
        while (at < to)
        {
            count += Decode(at, to, chars, out long end);
            if (end == at)
            {
                break;
            }

            at = end;
        }

        return count;
    }

    /// <summary>The position of a column of a line: after that many UTF-16 code units, at most the line's end.</summary>
    /// <param name="lineStart">The line's start.</param>
    /// <param name="column">The code units from the line's start, from 0.</param>
    /// <returns>The position; before a surrogate pair the column falls inside.</returns>
    public long OffsetOfColumn(long lineStart, long column)
    {
        long lineEnd = LineEnd(lineStart);
        long before = tree.Summarize(0, lineStart).Utf16Length;
        long result = -1;
        if (before >= 0)
        {
            int found = tree.FindUtf16(before + column, out long position);
            if (found >= 0)
            {
                result = found == 1 ? Math.Min(position, lineEnd) : lineEnd;
            }
        }

        if (result < 0)
        {
            result = Math.Min(Advance(lineStart, column), lineEnd);
        }

        // A pair typed in two appends can straddle a block start of the index, which the index
        // takes for a boundary: step back before the pair.
        return IsInsidePair(result) ? PreviousUnitStart(result) : result;
    }

    /// <summary>
    /// The end of a CR's line break: after the LF that follows it, past the odd last byte of a
    /// UTF-16 file between them, which decodes to nothing; else just after the CR.
    /// </summary>
    /// <param name="afterCr">The position just after a CR.</param>
    /// <returns>Where the line after the break starts.</returns>
    private long AfterLfOfCr(long afterCr)
    {
        long at = afterCr;
        if (at < tree.Length && UnitAt(at, out int oddWidth) < 0)
        {
            at += oddWidth;
        }

        return at < tree.Length && UnitAt(at, out int lfWidth) == '\n' ? at + lfWidth : afterCr;
    }

    /// <summary>Whether a position falls between the two halves of a surrogate pair.</summary>
    /// <param name="position">The position.</param>
    /// <returns>True when a high surrogate ends at it and a low one starts there.</returns>
    private bool IsInsidePair(long position)
    {
        if (position <= 0 || position >= tree.Length)
        {
            return false;
        }

        // The odd last byte of a UTF-16 file decodes to nothing: the unit after it follows.
        int next = UnitAt(position, out int width);
        if (next < 0 && position + width < tree.Length)
        {
            next = UnitAt(position + width, out _);
        }

        return next >= 0
            && char.IsLowSurrogate((char)next)
            && char.IsHighSurrogate((char)UnitAt(PreviousUnitStart(position), out _));
    }

    /// <summary>The position after a number of UTF-16 code units from a position.</summary>
    /// <param name="offset">The position.</param>
    /// <param name="units">The code units; a pair they end inside is not passed.</param>
    /// <returns>The position.</returns>
    private long Advance(long offset, long units)
    {
        char[] chars = new char[(int)Math.Min(units, 16 * 1024)];
        long at = offset;
        while (units > 0)
        {
            int n = Decode(at, tree.Length, chars.AsSpan(0, (int)Math.Min(units, chars.Length)), out long end);
            if (n == 0)
            {
                break;
            }

            units -= n;
            at = end;
        }

        return at;
    }

    /// <summary>Decodes forward from a position, stopping at a limit or when the destination is full.</summary>
    /// <param name="offset">Where to start.</param>
    /// <param name="limit">The position not to pass.</param>
    /// <param name="destination">Where the code units go.</param>
    /// <param name="end">The position after the last character decoded.</param>
    /// <returns>The code units written.</returns>
    private int Decode(long offset, long limit, Span<char> destination, out long end)
    {
        int total = 0;
        long position = offset;
        foreach ((Piece piece, long pieceStart) in tree.PiecesFrom(offset))
        {
            if (pieceStart >= limit || total == destination.Length)
            {
                break;
            }

            TextSource source = tree.Sources.Get(piece.Source);
            long low = piece.Start + (position - pieceStart);
            long high = piece.Start + (Math.Min(limit, pieceStart + piece.Length) - pieceStart);
            bool stuck = false;
            while (low < high && total < destination.Length)
            {
                int written = DecodeChunk(source, low, high, destination[total..], out long next);
                if (next == low)
                {
                    stuck = true;
                    break;
                }

                total += written;
                low = next;
                position = pieceStart + (low - piece.Start);
            }

            if (stuck)
            {
                break;
            }
        }

        end = position;
        return total;
    }

    /// <summary>Decodes one chunk of a source's range.</summary>
    /// <param name="source">The source.</param>
    /// <param name="low">The first source position, a boundary.</param>
    /// <param name="high">The range's end, a boundary.</param>
    /// <param name="destination">Where the code units go.</param>
    /// <param name="next">The source position after the last character decoded.</param>
    /// <returns>The code units written.</returns>
    private int DecodeChunk(TextSource source, long low, long high, Span<char> destination, out long next)
    {
        TextCodec codec = source.Codec;
        long most = Math.Min(ChunkBytes, ((long)destination.Length * codec.MaxBytesPerUtf16Unit) + 4) / source.UnitSize;
        long take = Math.Min(high - low, most);
        Span<byte> bytes = buffer.AsSpan(0, (int)(take * source.UnitSize));
        source.Read(low, bytes);
        codec.Decode(bytes, destination, isEnd: low + take >= high, out int used, out int written);
        next = low + (used / source.UnitSize);
        return written;
    }

    /// <summary>Decodes a whole range of one source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="from">The first source position, a boundary.</param>
    /// <param name="to">The end, a boundary.</param>
    /// <param name="destination">Large enough for the whole range.</param>
    /// <returns>The code units written.</returns>
    private int DecodeSource(TextSource source, long from, long to, Span<char> destination) =>
        DecodeSource(source, from, to, destination, out _);

    /// <summary>Decodes a range of one source until the destination is full.</summary>
    /// <param name="source">The source.</param>
    /// <param name="from">The first source position, a boundary.</param>
    /// <param name="to">The end, a boundary.</param>
    /// <param name="destination">Where the code units go.</param>
    /// <param name="end">The source position after the last character decoded.</param>
    /// <returns>The code units written.</returns>
    private int DecodeSource(TextSource source, long from, long to, Span<char> destination, out long end)
    {
        int total = 0;
        long at = from;
        while (at < to && total < destination.Length)
        {
            int written = DecodeChunk(source, at, to, destination[total..], out long next);
            if (next == at)
            {
                break;
            }

            total += written;
            at = next;
        }

        end = at;
        return total;
    }

    /// <summary>The character boundary of a source at or after a position, within a range.</summary>
    /// <param name="source">The source.</param>
    /// <param name="position">The source position.</param>
    /// <param name="floor">A boundary at or before it: the piece's start.</param>
    /// <param name="ceiling">A boundary after it: the piece's end.</param>
    /// <returns>The boundary.</returns>
    private long AlignForward(TextSource source, long position, long floor, long ceiling)
    {
        if (position <= floor)
        {
            return floor;
        }

        if (position >= ceiling)
        {
            return ceiling;
        }

        long from = KnownBoundaryBefore(source, position, floor);
        long to = Math.Min(ceiling, position + 4);
        Span<byte> bytes = buffer.AsSpan(0, (int)((to - from) * source.UnitSize));
        source.Read(from, bytes);
        int at = source.Codec.AlignForward(bytes, (int)((position - from) * source.UnitSize));
        return from + (at / source.UnitSize);
    }

    /// <summary>The character boundary of a source at or before a position, within a range.</summary>
    /// <param name="source">The source.</param>
    /// <param name="position">The source position.</param>
    /// <param name="floor">A boundary at or before it.</param>
    /// <returns>The boundary.</returns>
    private long AlignBack(TextSource source, long position, long floor)
    {
        if (position <= floor)
        {
            return floor;
        }

        long from = KnownBoundaryBefore(source, position, floor);
        long to = Math.Min(source.Length, position + 4);
        Span<byte> bytes = buffer.AsSpan(0, (int)((to - from) * source.UnitSize));
        source.Read(from, bytes);
        int at = source.Codec.AlignBack(bytes, (int)((position - from) * source.UnitSize));
        return from + (at / source.UnitSize);
    }

    /// <summary>
    /// A place to start reading bytes before a position so that the codec can find boundaries:
    /// a few bytes back for a self-synchronising codec, on the unit grid for UTF-16; for a
    /// double-byte code page, the boundary at or before the position itself.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <param name="position">The source position.</param>
    /// <param name="floor">A boundary at or before it.</param>
    /// <returns>The source position to read from, at most a few bytes before the position.</returns>
    private static long KnownBoundaryBefore(TextSource source, long position, long floor)
    {
        if (source.Codec is DoubleByteCodec doubleByte)
        {
            // A double-byte code page is read only from a file, whose positions are its bytes.
            return doubleByte.BoundaryAtOrBefore(source.Bytes, position, floor);
        }

        long from = Math.Max(floor, position - 4);
        return from - ((from - floor) % source.PositionsPerUnit);
    }

    /// <summary>The code unit at a document position, and the positions it takes.</summary>
    /// <param name="position">A position before the text's end.</param>
    /// <param name="width">The positions the unit takes: 2 in a UTF-16 file, else 1; for the odd last byte, the positions left in its piece.</param>
    /// <returns>The unit's value; -1 for the odd last byte of a UTF-16 file, which is no unit, and for a position inside a unit, off the unit grid.</returns>
    private int UnitAt(long position, out int width)
    {
        foreach ((Piece piece, long pieceStart) in tree.PiecesFrom(position))
        {
            TextSource source = tree.Sources.Get(piece.Source);
            width = source.PositionsPerUnit;
            long at = piece.Start + (position - pieceStart);
            if ((at - source.Origin) % width != 0)
            {
                return -1;
            }

            if (position - pieceStart + width > piece.Length)
            {
                width = (int)(piece.Length - (position - pieceStart));
                return -1;
            }

            Span<byte> unit = stackalloc byte[2];
            source.Read(at, unit[..source.Codec.UnitBytes]);
            return source.Codec.UnitAt(unit, 0);
        }

        width = 1;
        return -1;
    }

    /// <summary>
    /// The position of the code unit that ends at a position; just after the odd last byte of a
    /// UTF-16 file, which decodes to nothing, the last whole unit before that byte.
    /// </summary>
    /// <param name="position">A position after the text's start.</param>
    /// <returns>Where that unit starts; 0 when none comes before.</returns>
    private long PreviousUnitStart(long position)
    {
        foreach ((Piece piece, long pieceStart) in tree.PiecesBefore(position))
        {
            TextSource source = tree.Sources.Get(piece.Source);
            long odd = (piece.Start + (position - pieceStart) - source.Origin) % source.PositionsPerUnit;
            return odd != 0 ? PreviousUnitStart(position - odd) : Math.Max(0, position - source.PositionsPerUnit);
        }

        return 0;
    }
}
