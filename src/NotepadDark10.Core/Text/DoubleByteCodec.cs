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

using System.Text;

namespace NotepadDark10.Core.Text;

/// <summary>
/// A double-byte ANSI code page (932, 936, 949, 950): a lead byte and whatever byte follows it make
/// one character, as Windows' <c>MultiByteToWideChar</c> decodes them, a CR or an LF after a lead
/// byte included; any other byte is one. A byte that cannot lead always ends a character, so the
/// bytes that can lead before a byte, back to one that cannot, say whether it is a trail byte: an
/// odd run of them is. A line break is a CR or LF that is not a trail byte.
/// </summary>
internal sealed class DoubleByteCodec : TextCodec
{
    /// <summary>The code page, which decodes and encodes.</summary>
    private readonly Encoding encoding;

    /// <summary>Whether each byte starts a character of two bytes.</summary>
    private readonly bool[] isLead = new bool[256];

    /// <summary>The character of each byte that stands alone.</summary>
    private readonly char[] single = new char[256];

    /// <summary>The character of each lead byte and trail byte, indexed lead * 256 + trail; made on first use.</summary>
    private char[]? pairs;

    /// <summary>Makes the codec of a double-byte code page.</summary>
    /// <param name="encoding">The code page's encoding, with replacement fallbacks.</param>
    public DoubleByteCodec(Encoding encoding)
    {
        this.encoding = encoding;
        Decoder decoder = encoding.GetDecoder();
        Span<byte> one = stackalloc byte[1];
        Span<char> decoded = stackalloc char[4];
        for (int b = 0; b < 256; b++)
        {
            one[0] = (byte)b;
            decoder.Reset();
            isLead[b] = b >= 0x80 && decoder.GetCharCount(one, flush: false) == 0;
            int n = encoding.GetChars(one, decoded);
            single[b] = n == 1 ? decoded[0] : '�';
        }
    }

    /// <inheritdoc/>
    public override int UnitBytes => 1;

    /// <inheritdoc/>
    public override int MaxBytesPerUtf16Unit => 2;

    /// <inheritdoc/>
    public override bool IsSelfSynchronizing => false;

    /// <inheritdoc/>
    public override void Decode(ReadOnlySpan<byte> bytes, Span<char> chars, bool isEnd, out int bytesUsed, out int charsWritten)
    {
        char[] table = Pairs();
        int b = 0;
        int c = 0;
        while (b < bytes.Length && c < chars.Length)
        {
            byte lead = bytes[b];
            if (!isLead[lead])
            {
                chars[c++] = single[lead];
                b++;
            }
            else if (b + 1 < bytes.Length)
            {
                chars[c++] = table[(lead << 8) | bytes[b + 1]];
                b += 2;
            }
            else if (isEnd)
            {
                chars[c++] = '�';
                b++;
            }
            else
            {
                break;
            }
        }

        bytesUsed = b;
        charsWritten = c;
    }

    /// <inheritdoc/>
    public override int CountChars(ReadOnlySpan<byte> bytes, int limit, bool isEnd, out int bytesUsed)
    {
        int b = 0;
        int count = 0;
        while (b < limit && b < bytes.Length)
        {
            if (!isLead[bytes[b]])
            {
                b++;
            }
            else if (b + 1 < bytes.Length)
            {
                b += 2;
            }
            else if (isEnd)
            {
                b++;
            }
            else
            {
                break;
            }

            count++;
        }

        bytesUsed = b;
        return count;
    }

    /// <inheritdoc/>
    public override int IndexOfLineBreak(ReadOnlySpan<byte> bytes)
    {
        int i = 0;
        while (i < bytes.Length)
        {
            int at = bytes[i..].IndexOfAny((byte)'\r', (byte)'\n');
            if (at < 0)
            {
                return -1;
            }

            int p = i + at;
            if (!IsTrail(bytes, p))
            {
                return p;
            }

            i = p + 1;
        }

        return -1;
    }

    /// <inheritdoc/>
    public override int LastIndexOfLineBreak(ReadOnlySpan<byte> bytes)
    {
        int end = bytes.Length;
        while (end > 0)
        {
            int p = bytes[..end].LastIndexOfAny((byte)'\r', (byte)'\n');
            if (p < 0 || !IsTrail(bytes, p))
            {
                return p;
            }

            end = p;
        }

        return -1;
    }

    /// <inheritdoc/>
    public override int AlignBack(ReadOnlySpan<byte> bytes, int index)
    {
        int b = 0;
        while (b < index && b < bytes.Length)
        {
            int length = isLead[bytes[b]] ? 2 : 1;
            if (b + length > index)
            {
                return b;
            }

            b += length;
        }

        return Math.Min(b, bytes.Length);
    }

    /// <inheritdoc/>
    public override int AlignForward(ReadOnlySpan<byte> bytes, int index)
    {
        int b = 0;
        while (b < index && b < bytes.Length)
        {
            b += isLead[bytes[b]] && b + 1 < bytes.Length ? 2 : 1;
        }

        return Math.Min(b, bytes.Length);
    }

    /// <inheritdoc/>
    public override int Encode(ReadOnlySpan<char> chars, Span<byte> bytes) => encoding.GetBytes(chars, bytes);

    /// <inheritdoc/>
    public override int GetByteCount(ReadOnlySpan<char> chars) => encoding.GetByteCount(chars);

    /// <inheritdoc/>
    internal override int UnitAt(ReadOnlySpan<byte> bytes, int index) => bytes[index];

    /// <summary>Whether a byte starts a character of two bytes.</summary>
    /// <param name="b">The byte.</param>
    /// <returns>True for a lead byte.</returns>
    internal bool IsLeadByte(byte b) => isLead[b];

    /// <summary>Whether the byte at a position of a source is the trail byte of a pair.</summary>
    /// <param name="bytes">The source's bytes.</param>
    /// <param name="at">The byte's position.</param>
    /// <param name="floor">A character boundary at or before it: the text's start or a piece's.</param>
    /// <returns>True when a lead byte on a boundary comes just before it.</returns>
    internal bool IsTrail(IByteSource bytes, long at, long floor) => ((at - LeadRunStart(bytes, at, floor)) & 1) == 1;

    /// <summary>The character boundary at or before a position of a source.</summary>
    /// <param name="bytes">The source's bytes.</param>
    /// <param name="position">The position, from <paramref name="floor"/> to the source's end.</param>
    /// <param name="floor">A character boundary at or before it.</param>
    /// <returns>The position, or the one before it when it falls between a lead byte and its trail.</returns>
    internal long BoundaryAtOrBefore(IByteSource bytes, long position, long floor)
    {
        long run = LeadRunStart(bytes, position, floor);
        return run + ((position - run) & ~1L);
    }

    /// <summary>Whether the byte at an index is a trail byte.</summary>
    /// <param name="bytes">Bytes that start on a character boundary.</param>
    /// <param name="index">The byte's index.</param>
    /// <returns>True when the bytes that can lead just before it, back to the start or to one that cannot, are odd in number.</returns>
    private bool IsTrail(ReadOnlySpan<byte> bytes, int index)
    {
        int b = index - 1;
        while (b >= 0 && isLead[bytes[b]])
        {
            b--;
        }

        return ((index - 1 - b) & 1) == 1;
    }

    /// <summary>
    /// Where the run of bytes that can lead, which ends just before a position, starts: after the
    /// last byte before it that cannot lead, which ends a character, or at the floor. The run's
    /// bytes pair up from there.
    /// </summary>
    /// <param name="bytes">The source's bytes.</param>
    /// <param name="position">The position the run ends at.</param>
    /// <param name="floor">A character boundary at or before it.</param>
    /// <returns>A character boundary at or before the position.</returns>
    private long LeadRunStart(IByteSource bytes, long position, long floor)
    {
        Span<byte> chunk = stackalloc byte[256];
        long high = position;
        while (high > floor)
        {
            int take = (int)Math.Min(high - floor, chunk.Length);
            Span<byte> read = chunk[..take];
            bytes.Read(high - take, read);
            for (int i = take - 1; i >= 0; i--)
            {
                if (!isLead[read[i]])
                {
                    return high - take + i + 1;
                }
            }

            high -= take;
        }

        return floor;
    }

    /// <summary>The table of two-byte characters, made on first use from the framework's encoding.</summary>
    /// <returns>The table, lead * 256 + trail.</returns>
    private char[] Pairs()
    {
        char[]? table = Volatile.Read(ref pairs);
        if (table is not null)
        {
            return table;
        }

        table = new char[65536];
        Span<byte> two = stackalloc byte[2];
        Span<char> decoded = stackalloc char[4];
        for (int lead = 0x80; lead < 256; lead++)
        {
            if (!isLead[lead])
            {
                continue;
            }

            for (int trail = 0; trail < 256; trail++)
            {
                two[0] = (byte)lead;
                two[1] = (byte)trail;
                int n = encoding.GetChars(two, decoded);
                table[(lead << 8) | trail] = n == 1 ? decoded[0] : '�';
            }
        }

        Volatile.Write(ref pairs, table);
        return table;
    }
}
