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

using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace NotepadDark10.Core.Text;

/// <summary>
/// UTF-16 in either byte order. Its code units are copied as they are, a lone surrogate
/// included, and an odd last byte decodes to nothing, as Notepad shows it
/// (<c>docs/notepad-reference.md</c>). Positions inside a surrogate pair are not boundaries.
/// </summary>
internal sealed class Utf16Codec : TextCodec
{
    /// <summary>UTF-16 LE, also the add buffer's order.</summary>
    public static readonly Utf16Codec LittleEndian = new(bigEndian: false);

    /// <summary>UTF-16 BE.</summary>
    public static readonly Utf16Codec BigEndian = new(bigEndian: true);

    /// <summary>Whether the high byte of a unit comes first.</summary>
    private readonly bool bigEndian;

    /// <summary>Makes the codec of one byte order.</summary>
    /// <param name="bigEndian">True for UTF-16 BE.</param>
    private Utf16Codec(bool bigEndian) => this.bigEndian = bigEndian;

    /// <inheritdoc/>
    public override int UnitBytes => 2;

    /// <inheritdoc/>
    public override int MaxBytesPerUtf16Unit => 2;

    /// <inheritdoc/>
    public override void Decode(ReadOnlySpan<byte> bytes, Span<char> chars, bool isEnd, out int bytesUsed, out int charsWritten)
    {
        int available = bytes.Length / 2;
        int n = Math.Min(available, chars.Length);
        if (n > 0 && char.IsHighSurrogate((char)UnitAt(bytes, (n - 1) * 2)))
        {
            bool pairCut = n == available ? !isEnd : char.IsLowSurrogate((char)UnitAt(bytes, n * 2));
            if (pairCut)
            {
                n--;
            }
        }

        ReadOnlySpan<ushort> units = MemoryMarshal.Cast<byte, ushort>(bytes[..(n * 2)]);
        Span<ushort> target = MemoryMarshal.Cast<char, ushort>(chars[..n]);
        if (bigEndian)
        {
            BinaryPrimitives.ReverseEndianness(units, target);
        }
        else
        {
            units.CopyTo(target);
        }

        bytesUsed = n * 2;
        if (isEnd && n == available && bytes.Length % 2 == 1)
        {
            bytesUsed++;
        }

        charsWritten = n;
    }

    /// <inheritdoc/>
    public override int CountChars(ReadOnlySpan<byte> bytes, int limit, bool isEnd, out int bytesUsed)
    {
        int available = bytes.Length / 2;
        int n = Math.Min(available, (limit + 1) / 2);
        if (n > 0 && char.IsHighSurrogate((char)UnitAt(bytes, (n - 1) * 2)))
        {
            if (n < available)
            {
                if (char.IsLowSurrogate((char)UnitAt(bytes, n * 2)))
                {
                    n++;
                }
            }
            else if (!isEnd)
            {
                n--;
            }
        }

        bytesUsed = n * 2;
        if (isEnd && n == available && bytes.Length % 2 == 1 && limit >= bytes.Length)
        {
            bytesUsed++;
        }

        return n;
    }

    /// <inheritdoc/>
    public override int IndexOfLineBreak(ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<ushort> units = MemoryMarshal.Cast<byte, ushort>(bytes[..(bytes.Length & ~1)]);
        int at = bigEndian ? units.IndexOfAny((ushort)0x0D00, (ushort)0x0A00) : units.IndexOfAny((ushort)'\r', (ushort)'\n');
        return at < 0 ? -1 : at * 2;
    }

    /// <inheritdoc/>
    public override int LastIndexOfLineBreak(ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<ushort> units = MemoryMarshal.Cast<byte, ushort>(bytes[..(bytes.Length & ~1)]);
        int at = bigEndian ? units.LastIndexOfAny((ushort)0x0D00, (ushort)0x0A00) : units.LastIndexOfAny((ushort)'\r', (ushort)'\n');
        return at < 0 ? -1 : at * 2;
    }

    /// <inheritdoc/>
    public override int AlignBack(ReadOnlySpan<byte> bytes, int index)
    {
        if (index >= bytes.Length)
        {
            return bytes.Length;
        }

        int i = index & ~1;
        return i >= 2 && i + 1 < bytes.Length && IsInsidePair(bytes, i) ? i - 2 : i;
    }

    /// <inheritdoc/>
    public override int AlignForward(ReadOnlySpan<byte> bytes, int index)
    {
        int i = (index + 1) & ~1;
        if (i >= bytes.Length)
        {
            return bytes.Length;
        }

        return i >= 2 && i + 1 < bytes.Length && IsInsidePair(bytes, i) ? i + 2 : i;
    }

    /// <inheritdoc/>
    public override int Encode(ReadOnlySpan<char> chars, Span<byte> bytes)
    {
        ReadOnlySpan<ushort> units = MemoryMarshal.Cast<char, ushort>(chars);
        Span<ushort> target = MemoryMarshal.Cast<byte, ushort>(bytes[..(chars.Length * 2)]);
        if (bigEndian)
        {
            BinaryPrimitives.ReverseEndianness(units, target);
        }
        else
        {
            units.CopyTo(target);
        }

        return chars.Length * 2;
    }

    /// <inheritdoc/>
    public override int GetByteCount(ReadOnlySpan<char> chars) => chars.Length * 2;

    /// <inheritdoc/>
    internal override int UnitAt(ReadOnlySpan<byte> bytes, int index) =>
        bigEndian ? (bytes[index] << 8) | bytes[index + 1] : bytes[index] | (bytes[index + 1] << 8);

    /// <summary>Whether the unit at a byte index is the low half of a pair whose high half comes before it.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="i">An even byte index of a whole unit, after the first.</param>
    /// <returns>True inside a surrogate pair.</returns>
    private bool IsInsidePair(ReadOnlySpan<byte> bytes, int i) =>
        char.IsLowSurrogate((char)UnitAt(bytes, i)) && char.IsHighSurrogate((char)UnitAt(bytes, i - 2));
}
