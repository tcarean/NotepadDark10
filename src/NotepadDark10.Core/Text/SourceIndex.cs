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

using System.Runtime.InteropServices;
using System.Text;

namespace NotepadDark10.Core.Text;

/// <summary>
/// The counts of one source by block of 64 KiB: at the start of each block, the line breaks, the
/// UTF-16 code units and, for the add buffer, the UTF-8 and ANSI bytes of the characters that
/// start before it, and where the first character that starts in the block starts. One writer
/// fills it in order (the scanner for a file, <see cref="AddBuffer.Append"/> for the add buffer);
/// any thread reads what has been published. A range is answered from the counts and two scans of
/// at most a block, or "not known yet" when it reaches past what is published.
/// <c>docs/design/text-model.md</c> says how.
/// </summary>
internal sealed class SourceIndex
{
    /// <summary>The bytes of a block.</summary>
    public const int BlockSize = 64 * 1024;

    /// <summary>The source indexed, whose bytes the partial scans read.</summary>
    private readonly TextSource source;

    /// <summary>The source's codec.</summary>
    private readonly TextCodec codec;

    /// <summary>The bytes of one position of the source.</summary>
    private readonly int unitSize;

    /// <summary>The byte where the text starts, after a byte order mark.</summary>
    private readonly long origin;

    /// <summary>The ANSI codec whose sizes are kept, for the add buffer; null for a file.</summary>
    private readonly TextCodec? ansi;

    /// <summary>The counts at each block start; replaced whole when it grows, so a reader's copy stays valid.</summary>
    private volatile Blocks blocks;

    /// <summary>How many entries of <see cref="blocks"/> are filled.</summary>
    private volatile int entries;

    /// <summary>The byte up to which the counts are published; read and written with <see cref="Volatile"/>.</summary>
    private long indexed;

    /// <summary>The writer's place: the byte where the next character starts.</summary>
    private long cursor;

    /// <summary>The writer's running counts up to <see cref="cursor"/>.</summary>
    private long breaks;

    /// <summary>The writer's running UTF-16 code units.</summary>
    private long utf16;

    /// <summary>The writer's running UTF-8 bytes of the add buffer.</summary>
    private long utf8;

    /// <summary>The writer's running ANSI bytes of the add buffer.</summary>
    private long ansiBytes;

    /// <summary>Whether the writer's last unit was CR.</summary>
    private bool precededByCR;

    /// <summary>Makes an empty index of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="ansi">For the add buffer, the ANSI codec whose sizes are kept; null for a file.</param>
    /// <param name="expectedLength">The source's length in bytes when known, to size the counts once.</param>
    public SourceIndex(TextSource source, TextCodec? ansi, long expectedLength)
    {
        this.source = source;
        codec = source.Codec;
        unitSize = source.UnitSize;
        origin = source.Origin * unitSize;
        this.ansi = ansi;
        int capacity = (int)Math.Max(4, ((expectedLength - origin) / BlockSize) + 2);
        blocks = new Blocks(capacity);
        blocks.StartDelta[0] = 0;
        entries = 1;
        cursor = origin;
        indexed = origin;
    }

    /// <summary>The source position up to which ranges are answered.</summary>
    public long IndexedLength => Volatile.Read(ref indexed) / unitSize;

    /// <summary>The source position up to which the writer has counted, published or not; the writer's thread only.</summary>
    public long Counted => cursor / unitSize;

    /// <summary>
    /// Counts bytes that follow what is counted: the writer's one call. Stops before a character
    /// the bytes cut, unless <paramref name="isEnd"/>.
    /// </summary>
    /// <param name="bytes">The source's bytes from where the last call stopped.</param>
    /// <param name="isEnd">Whether the bytes reach the source's end.</param>
    /// <returns>How many of the bytes were counted; the next call starts after them.</returns>
    public int Extend(ReadOnlySpan<byte> bytes, bool isEnd)
    {
        int at = 0;
        while (at < bytes.Length)
        {
            long nextBlock = origin + ((long)entries * BlockSize);
            int limit = (int)Math.Min(bytes.Length - at, nextBlock - cursor);
            ReadOnlySpan<byte> rest = bytes[at..];
            int count = codec.CountChars(rest, limit, isEnd, out int used);
            if (used == 0)
            {
                break;
            }

            ReadOnlySpan<byte> counted = rest[..used];
            breaks += codec.CountLineBreaks(counted, ref precededByCR);
            utf16 += count;
            if (ansi is not null)
            {
                ReadOnlySpan<char> chars = MemoryMarshal.Cast<byte, char>(counted);
                utf8 += Encoding.UTF8.GetByteCount(chars);
                ansiBytes += ansi.GetByteCount(chars);
            }

            at += used;
            cursor += used;
            while (cursor >= origin + ((long)entries * BlockSize))
            {
                Record(cursor - (origin + ((long)entries * BlockSize)));
            }

            if (used < limit)
            {
                break;
            }
        }

        return at;
    }

    /// <summary>Makes what has been counted visible to readers.</summary>
    public void Publish() => Volatile.Write(ref indexed, cursor);

    /// <summary>The summary of a range of the source, standing alone.</summary>
    /// <param name="start">The range's first position.</param>
    /// <param name="length">Its positions.</param>
    /// <param name="summary">Its summary; the counts are -1 when the range reaches past what is published.</param>
    /// <returns>Whether the counts are known.</returns>
    public bool TrySummarize(long start, long length, out Summary summary)
    {
        long s = start * unitSize;
        long e = (start + length) * unitSize;

        // The last whole unit: the odd last byte of a UTF-16 file is none and decodes to nothing,
        // so a CR before it still meets an LF after it, as the text reads.
        long lastUnit = e - ((e - origin) % codec.UnitBytes) - codec.UnitBytes;
        bool startsWithLF = length > 0 && UnitIs(s, '\n');
        bool endsWithCR = length > 0 && lastUnit >= s && UnitIs(lastUnit, '\r');
        long added = ansi is null ? 0 : length;
        if (length == 0)
        {
            summary = Summary.Empty;
            return true;
        }

        if (lastUnit < s)
        {
            // The odd last byte alone: no unit, known without the scan; Join sees through it.
            summary = new Summary(length, 0, 0, added, 0, 0, false, false);
            return true;
        }

        if (!TryPrefix(s, out Counts a) || !TryPrefix(e, out Counts b))
        {
            summary = new Summary(length, -1, -1, added, 0, 0, startsWithLF, endsWithCR);
            return false;
        }

        long lineBreaks = b.Breaks - a.Breaks + (startsWithLF && s > origin && UnitIs(s - codec.UnitBytes, '\r') ? 1 : 0);
        summary = new Summary(length, lineBreaks, b.Utf16 - a.Utf16, added, b.Utf8 - a.Utf8, b.Ansi - a.Ansi, startsWithLF, endsWithCR);
        return true;
    }

    /// <summary>
    /// Finds where the <paramref name="n"/>th line break of a range ends: after its LF, or after
    /// its CR when no LF of the range follows it.
    /// </summary>
    /// <param name="start">The range's first position.</param>
    /// <param name="length">Its positions.</param>
    /// <param name="n">Which break, from 1.</param>
    /// <param name="precededByCR">Whether the character before the range is CR, so that an LF first is not a break of its own.</param>
    /// <param name="position">Where the break ends, a position of the source.</param>
    /// <returns>Whether it was found; false also when the scan has not reached it yet.</returns>
    public bool TryFindLineBreak(long start, long length, long n, bool precededByCR, out long position) =>
        FindLineBreak(start, length, n, precededByCR, out position, out _) > 0;

    /// <summary>
    /// <see cref="TryFindLineBreak"/>, telling apart a range with fewer breaks from one not
    /// scanned yet.
    /// </summary>
    /// <param name="start">The range's first position.</param>
    /// <param name="length">Its positions.</param>
    /// <param name="n">Which break, from 1.</param>
    /// <param name="precededByCR">Whether the character before the range is CR.</param>
    /// <param name="position">Where the break ends, when found.</param>
    /// <param name="found">The breaks of the range, when it has fewer than <paramref name="n"/>.</param>
    /// <returns>1 when found; 0 when the range is scanned and has fewer; -1 when not known yet.</returns>
    public int FindLineBreak(long start, long length, long n, bool precededByCR, out long position, out long found)
    {
        position = 0;
        found = 0;
        long s = start * unitSize;
        long e = (start + length) * unitSize;
        long known = Math.Min(e, Volatile.Read(ref indexed));
        if (s > known || !TryPrefix(s, out Counts atStart))
        {
            return -1;
        }

        int u = codec.UnitBytes;
        bool lfFirst = length > 0 && UnitIs(s, '\n');
        bool crBefore = s > origin && UnitIs(s - u, '\r');
        long adjust = lfFirst ? (crBefore && !precededByCR ? 1 : 0) - (!crBefore && precededByCR ? 1 : 0) : 0;

        // The last block start in (s, known] whose count before it is still under n.
        Blocks bl = blocks;
        int first = (int)((s - origin) / BlockSize) + 1;
        int last = (int)Math.Min(entries - 1, (known - origin) / BlockSize);
        long from = s;
        long counted = 0;
        bool crBeforeFrom = precededByCR;
        int lo = first;
        int hi = last;
        while (lo <= hi)
        {
            int mid = (lo + hi) >>> 1;
            if (bl.Breaks[mid] - atStart.Breaks + adjust < n)
            {
                from = origin + ((long)mid * BlockSize) + bl.StartDelta[mid];
                counted = bl.Breaks[mid] - atStart.Breaks + adjust;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        if (from != s)
        {
            // The count before a block includes a CR just before it, so an LF first is not a break.
            crBeforeFrom = UnitIs(from - u, '\r');
        }

        byte[] buffer = new byte[BlockSize + 8];
        while (from < known)
        {
            int take = (int)Math.Min(BlockSize, known - from);
            Span<byte> span = buffer.AsSpan(0, take);
            source.Bytes.Read(from, span);
            int i = 0;
            while (i < take)
            {
                int at = codec.IndexOfLineBreak(span[i..]);
                if (at < 0)
                {
                    crBeforeFrom = false;
                    break;
                }

                int p = i + at;
                bool isCR = codec.UnitAt(span, p) == '\r';
                bool isBreak = isCR || !(crBeforeFrom && at == 0);
                crBeforeFrom = isCR;
                i = p + u;
                if (!isBreak)
                {
                    continue;
                }

                counted++;
                if (counted == n)
                {
                    long end = from + i;
                    if (isCR && end + u <= e && UnitIs(end, '\n'))
                    {
                        end += u;
                    }

                    position = end / unitSize;
                    return 1;
                }
            }

            // The next read starts on a character boundary: before a pair this read cut.
            if (!codec.IsSelfSynchronizing && from + take < known)
            {
                int whole = codec.AlignBack(span, take);
                take = whole > 0 ? whole : take;
            }

            from += take;
        }

        if (known < e)
        {
            return -1;
        }

        found = counted;
        return 0;
    }

    /// <summary>
    /// Finds the position where <paramref name="n"/> UTF-16 code units from a range's start have
    /// passed; inside a surrogate pair, the position before the pair.
    /// </summary>
    /// <param name="start">The range's first position.</param>
    /// <param name="length">Its positions.</param>
    /// <param name="n">The code units to pass, from 0.</param>
    /// <param name="position">The position, a position of the source.</param>
    /// <returns>1 when found; 0 when the range is scanned and is shorter; -1 when not known yet.</returns>
    public int FindUtf16(long start, long length, long n, out long position)
    {
        position = start;
        long s = start * unitSize;
        long e = (start + length) * unitSize;
        long known = Math.Min(e, Volatile.Read(ref indexed));
        if (s > known || !TryPrefix(s, out Counts atStart))
        {
            return -1;
        }

        if (n == 0)
        {
            return 1;
        }

        Blocks bl = blocks;
        int lo = (int)((s - origin) / BlockSize) + 1;
        int hi = (int)Math.Min(entries - 1, (known - origin) / BlockSize);
        long from = s;
        long counted = 0;
        while (lo <= hi)
        {
            int mid = (lo + hi) >>> 1;
            if (bl.Utf16[mid] - atStart.Utf16 <= n)
            {
                from = origin + ((long)mid * BlockSize) + bl.StartDelta[mid];
                counted = bl.Utf16[mid] - atStart.Utf16;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        Span<char> chars = stackalloc char[512];
        byte[] buffer = new byte[BlockSize + 8];
        bool beforePair = false;
        while (counted < n && from < known && !beforePair)
        {
            int take = (int)Math.Min(BlockSize, known - from);
            Span<byte> span = buffer.AsSpan(0, take);
            source.Bytes.Read(from, span);
            int i = 0;
            while (i < take && counted < n)
            {
                int want = (int)Math.Min(chars.Length, n - counted);
                codec.Decode(span[i..], chars[..want], isEnd: from + take >= e, out int used, out int written);
                if (used == 0)
                {
                    // One code unit was wanted and a pair comes next: the units end inside it.
                    beforePair = want == 1 && from + i + codec.MaxBytesPerUtf16Unit < known;
                    break;
                }

                i += used;
                counted += written;
            }

            from += i;
            if (i == 0)
            {
                break;
            }
        }

        position = from / unitSize;
        if (counted >= n || beforePair)
        {
            return 1;
        }

        return known < e ? -1 : 0;
    }

    /// <summary>The counts of the characters that start before a byte of the source.</summary>
    /// <param name="x">A byte at a character boundary, at or after the text's start.</param>
    /// <param name="counts">The counts.</param>
    /// <returns>False when <paramref name="x"/> is past what is published.</returns>
    private bool TryPrefix(long x, out Counts counts)
    {
        counts = default;
        if (x > Volatile.Read(ref indexed))
        {
            return false;
        }

        Blocks bl = blocks;
        int k = (int)((x - origin) / BlockSize);
        long blockStart = origin + ((long)k * BlockSize);
        long first = blockStart + bl.StartDelta[k];
        counts = new Counts(bl.Breaks[k], bl.Utf16[k], bl.Utf8[k], bl.Ansi[k]);
        if (x <= first)
        {
            return true;
        }

        int u = codec.UnitBytes;
        bool before = first > origin;
        long readFrom = before ? first - u : first;
        byte[] bytes = new byte[(int)(x - readFrom)];
        source.Bytes.Read(readFrom, bytes);
        ReadOnlySpan<byte> span = before ? bytes.AsSpan(u) : bytes;
        bool cr = before && UnitIs(first - u, '\r');
        long lineBreaks = counts.Breaks + codec.CountLineBreaks(span, ref cr);
        long units = counts.Utf16 + codec.CountChars(span, span.Length, isEnd: true, out _);
        long u8 = counts.Utf8;
        long a = counts.Ansi;
        if (ansi is not null)
        {
            ReadOnlySpan<char> chars = MemoryMarshal.Cast<byte, char>(span);
            u8 += Encoding.UTF8.GetByteCount(chars);
            a += ansi.GetByteCount(chars);
        }

        counts = new Counts(lineBreaks, units, u8, a);
        return true;
    }

    /// <summary>Whether the code unit at a byte of the source is a given character, and not the trail byte of a pair.</summary>
    /// <param name="at">The unit's first byte; nothing is read outside the source.</param>
    /// <param name="c">CR or LF.</param>
    /// <returns>True when it is.</returns>
    private bool UnitIs(long at, char c)
    {
        int u = codec.UnitBytes;
        if (at < origin || at + u > source.Bytes.Length || (at - origin) % u != 0)
        {
            // Outside the source, or off the unit grid (just after the odd last byte of a UTF-16 file).
            return false;
        }

        Span<byte> unit = stackalloc byte[2];
        source.Bytes.Read(at, unit[..u]);
        return codec.UnitAt(unit, 0) == c && !(codec is DoubleByteCodec doubleByte && doubleByte.IsTrail(source.Bytes, at, origin));
    }

    /// <summary>Records the counts at the next block start, growing the arrays when they are full.</summary>
    /// <param name="startDelta">How far after the block start its first character starts.</param>
    private void Record(long startDelta)
    {
        Blocks bl = blocks;
        int k = entries;
        if (k == bl.Breaks.Length)
        {
            bl = bl.Grow();
            blocks = bl;
        }

        bl.Breaks[k] = breaks;
        bl.Utf16[k] = utf16;
        bl.Utf8[k] = utf8;
        bl.Ansi[k] = ansiBytes;
        bl.StartDelta[k] = (byte)startDelta;
        entries = k + 1;
    }

    /// <summary>The counts before a byte.</summary>
    /// <param name="Breaks">Line breaks, read as a prefix of the source: a CR LF is counted at its CR.</param>
    /// <param name="Utf16">UTF-16 code units.</param>
    /// <param name="Utf8">UTF-8 bytes of the add buffer.</param>
    /// <param name="Ansi">ANSI bytes of the add buffer.</param>
    private readonly record struct Counts(long Breaks, long Utf16, long Utf8, long Ansi);

    /// <summary>The arrays of counts at the block starts.</summary>
    /// <param name="capacity">How many block starts they hold.</param>
    private sealed class Blocks(int capacity)
    {
        /// <summary>Line breaks before each block start.</summary>
        public long[] Breaks { get; } = new long[capacity];

        /// <summary>UTF-16 code units before each block start.</summary>
        public long[] Utf16 { get; } = new long[capacity];

        /// <summary>UTF-8 bytes before each block start (add buffer).</summary>
        public long[] Utf8 { get; } = new long[capacity];

        /// <summary>ANSI bytes before each block start (add buffer).</summary>
        public long[] Ansi { get; } = new long[capacity];

        /// <summary>How far after each block start its first character starts: 0 to 3.</summary>
        public byte[] StartDelta { get; } = new byte[capacity];

        /// <summary>A copy twice as large.</summary>
        /// <returns>The copy.</returns>
        public Blocks Grow()
        {
            Blocks bigger = new(Breaks.Length * 2);
            Breaks.CopyTo(bigger.Breaks, 0);
            Utf16.CopyTo(bigger.Utf16, 0);
            Utf8.CopyTo(bigger.Utf8, 0);
            Ansi.CopyTo(bigger.Ansi, 0);
            StartDelta.CopyTo(bigger.StartDelta, 0);
            return bigger;
        }
    }
}
