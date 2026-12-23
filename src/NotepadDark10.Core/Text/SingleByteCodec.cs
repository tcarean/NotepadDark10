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
/// A single-byte ANSI code page, 1252 on the reference machine: one character a byte, through a
/// table of 256 entries made from the framework's encoding, which agrees with Windows' on all of
/// 1252's bytes (<c>docs/notepad-reference.md</c>).
/// </summary>
internal sealed class SingleByteCodec : TextCodec
{
    /// <summary>The character of each byte.</summary>
    private readonly char[] table = new char[256];

    /// <summary>The code page, which encodes.</summary>
    private readonly Encoding encoding;

    /// <summary>Makes the codec of a single-byte code page.</summary>
    /// <param name="encoding">The code page's encoding, with replacement fallbacks.</param>
    public SingleByteCodec(Encoding encoding)
    {
        this.encoding = encoding;
        Span<byte> one = stackalloc byte[1];
        Span<char> decoded = stackalloc char[4];
        for (int b = 0; b < 256; b++)
        {
            one[0] = (byte)b;
            int n = encoding.GetChars(one, decoded);
            table[b] = n == 1 ? decoded[0] : '�';
        }
    }

    /// <inheritdoc/>
    public override int UnitBytes => 1;

    /// <inheritdoc/>
    public override int MaxBytesPerUtf16Unit => 1;

    /// <inheritdoc/>
    public override void Decode(ReadOnlySpan<byte> bytes, Span<char> chars, bool isEnd, out int bytesUsed, out int charsWritten)
    {
        int n = Math.Min(bytes.Length, chars.Length);
        int i = 0;
        while (i < n)
        {
            System.Text.Ascii.ToUtf16(bytes[i..n], chars[i..n], out int widened);
            i += widened;
            if (i < n)
            {
                chars[i] = table[bytes[i]];
                i++;
            }
        }

        bytesUsed = n;
        charsWritten = n;
    }

    /// <inheritdoc/>
    public override int CountChars(ReadOnlySpan<byte> bytes, int limit, bool isEnd, out int bytesUsed)
    {
        bytesUsed = Math.Min(limit, bytes.Length);
        return bytesUsed;
    }

    /// <inheritdoc/>
    public override int IndexOfLineBreak(ReadOnlySpan<byte> bytes) => bytes.IndexOfAny((byte)'\r', (byte)'\n');

    /// <inheritdoc/>
    public override int LastIndexOfLineBreak(ReadOnlySpan<byte> bytes) => bytes.LastIndexOfAny((byte)'\r', (byte)'\n');

    /// <inheritdoc/>
    public override int AlignBack(ReadOnlySpan<byte> bytes, int index) => Math.Clamp(index, 0, bytes.Length);

    /// <inheritdoc/>
    public override int AlignForward(ReadOnlySpan<byte> bytes, int index) => Math.Clamp(index, 0, bytes.Length);

    /// <inheritdoc/>
    public override int Encode(ReadOnlySpan<char> chars, Span<byte> bytes) => encoding.GetBytes(chars, bytes);

    /// <inheritdoc/>
    public override int GetByteCount(ReadOnlySpan<char> chars)
    {
        // What stands in for a character is one byte too, and for a surrogate pair one for each half.
        // The encoding would look each of them up to say so.
        return chars.Length;
    }

    /// <inheritdoc/>
    internal override int UnitAt(ReadOnlySpan<byte> bytes, int index) => bytes[index];
}
