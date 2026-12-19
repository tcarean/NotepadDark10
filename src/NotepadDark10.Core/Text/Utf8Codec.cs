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

using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace NotepadDark10.Core.Text;

/// <summary>
/// UTF-8, decoded as Windows' <c>MultiByteToWideChar</c> decodes it (ADR 0046): valid text through
/// the framework's vectorised decoder, each invalid sequence by Windows' rule of which bytes make
/// one U+FFFD (<c>docs/notepad-reference.md</c>, "Encodings without a byte order mark").
/// </summary>
internal sealed class Utf8Codec : TextCodec
{
    /// <summary>The one instance.</summary>
    public static readonly Utf8Codec Instance = new();

    /// <summary>Makes the one instance.</summary>
    private Utf8Codec()
    {
    }

    /// <inheritdoc/>
    public override int UnitBytes => 1;

    /// <inheritdoc/>
    public override int MaxBytesPerUtf16Unit => 3;

    /// <inheritdoc/>
    public override void Decode(ReadOnlySpan<byte> bytes, Span<char> chars, bool isEnd, out int bytesUsed, out int charsWritten)
    {
        int b = 0;
        int c = 0;
        while (b < bytes.Length && c < chars.Length)
        {
            OperationStatus status = Utf8.ToUtf16(bytes[b..], chars[c..], out int read, out int written, replaceInvalidSequences: false, isFinalBlock: false);
            b += read;
            c += written;
            if (status is OperationStatus.Done or OperationStatus.DestinationTooSmall)
            {
                break;
            }

            if ((status == OperationStatus.NeedMoreData && !isEnd) || c >= chars.Length)
            {
                break;
            }

            int length = SegmentLength(bytes, b, isEnd);
            if (length == 0)
            {
                break;
            }

            chars[c++] = '�';
            b += length;
        }

        bytesUsed = b;
        charsWritten = c;
    }

    /// <inheritdoc/>
    public override int CountChars(ReadOnlySpan<byte> bytes, int limit, bool isEnd, out int bytesUsed)
    {
        int start = AlignBack(bytes, limit);
        int count = CountWhole(bytes[..start]);
        if (start == limit)
        {
            bytesUsed = start;
            return count;
        }

        int length = SegmentLength(bytes, start, isEnd);
        if (length == 0)
        {
            bytesUsed = start;
            return count;
        }

        bytesUsed = start + length;
        return count + Utf16Units(bytes.Slice(start, length));
    }

    /// <inheritdoc/>
    public override int IndexOfLineBreak(ReadOnlySpan<byte> bytes) => bytes.IndexOfAny((byte)'\r', (byte)'\n');

    /// <inheritdoc/>
    public override int LastIndexOfLineBreak(ReadOnlySpan<byte> bytes) => bytes.LastIndexOfAny((byte)'\r', (byte)'\n');

    /// <inheritdoc/>
    public override int AlignBack(ReadOnlySpan<byte> bytes, int index)
    {
        if (index <= 0)
        {
            return 0;
        }

        if (index < bytes.Length && !IsContinuation(bytes[index]))
        {
            return index;
        }

        // A byte that is not a continuation byte always starts a segment, and a segment holds at
        // most 3 continuation bytes after its first: decode forward from the nearest such byte.
        for (int j = index - 1; j >= Math.Max(0, index - 3); j--)
        {
            if (!IsContinuation(bytes[j]))
            {
                int segment = j;
                while (segment < index)
                {
                    int length = SegmentLength(bytes, segment, isEnd: false);
                    if (length == 0 || segment + length > index)
                    {
                        return segment;
                    }

                    segment += length;
                }

                return segment;
            }
        }

        return index;
    }

    /// <inheritdoc/>
    public override int AlignForward(ReadOnlySpan<byte> bytes, int index)
    {
        int start = AlignBack(bytes, index);
        if (start == index)
        {
            return index;
        }

        int length = SegmentLength(bytes, start, isEnd: true);
        return Math.Min(bytes.Length, start + length);
    }

    /// <inheritdoc/>
    public override int Encode(ReadOnlySpan<char> chars, Span<byte> bytes) => Encoding.UTF8.GetBytes(chars, bytes);

    /// <inheritdoc/>
    public override int GetByteCount(ReadOnlySpan<char> chars) => Encoding.UTF8.GetByteCount(chars);

    /// <inheritdoc/>
    internal override int UnitAt(ReadOnlySpan<byte> bytes, int index) => bytes[index];

    /// <summary>Whether a byte can only continue a sequence: <c>80</c> to <c>BF</c>.</summary>
    /// <param name="b">The byte.</param>
    /// <returns>True for a continuation byte.</returns>
    private static bool IsContinuation(byte b) => (b & 0xC0) == 0x80;

    /// <summary>
    /// The length of the character, valid or not, that starts at a byte index, by Windows' rule:
    /// a lead byte takes the continuation bytes that follow it up to its length; a second byte
    /// outside the narrow range of <c>E0</c>, <c>ED</c>, <c>F0</c> or <c>F4</c> ends the sequence
    /// after two bytes; any other byte is a character of one byte.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="index">Where the character starts, inside the bytes.</param>
    /// <param name="isEnd">Whether the bytes end where the text ends.</param>
    /// <returns>The character's length in bytes, or 0 when the bytes cut it and <paramref name="isEnd"/> is false.</returns>
    internal static int SegmentLength(ReadOnlySpan<byte> bytes, int index, bool isEnd)
    {
        byte lead = bytes[index];
        int need = lead switch
        {
            < 0x80 => 0,
            >= 0xC2 and <= 0xDF => 1,
            >= 0xE0 and <= 0xEF => 2,
            >= 0xF0 and <= 0xF4 => 3,
            _ => 0,
        };
        for (int k = 1; k <= need; k++)
        {
            if (index + k >= bytes.Length)
            {
                return isEnd ? k : 0;
            }

            byte next = bytes[index + k];
            if (!IsContinuation(next))
            {
                return k;
            }

            if (k == 1 && IsOutsideNarrowRange(lead, next))
            {
                return 2;
            }
        }

        return need + 1;
    }

    /// <summary>Whether a second byte, a continuation byte, is outside the range its lead byte allows.</summary>
    /// <param name="lead">The first byte.</param>
    /// <param name="second">The second byte.</param>
    /// <returns>True when the two bytes can start no valid character.</returns>
    private static bool IsOutsideNarrowRange(byte lead, byte second) => lead switch
    {
        0xE0 => second < 0xA0,
        0xED => second > 0x9F,
        0xF0 => second < 0x90,
        0xF4 => second > 0x8F,
        _ => false,
    };

    /// <summary>The UTF-16 code units of one character's bytes: 2 for a valid 4-byte sequence, else 1.</summary>
    /// <param name="segment">The bytes of one character, as <see cref="SegmentLength"/> cut them.</param>
    /// <returns>1 or 2.</returns>
    private static int Utf16Units(ReadOnlySpan<byte> segment) =>
        segment.Length == 4 && System.Text.Unicode.Utf8.IsValid(segment) ? 2 : 1;

    /// <summary>The UTF-16 code units of bytes that hold whole characters only.</summary>
    /// <param name="bytes">Bytes from one boundary to another.</param>
    /// <returns>The code units.</returns>
    private int CountWhole(ReadOnlySpan<byte> bytes)
    {
        if (System.Text.Unicode.Utf8.IsValid(bytes))
        {
            return Encoding.UTF8.GetCharCount(bytes);
        }

        Span<char> scratch = stackalloc char[1024];
        int count = 0;
        while (!bytes.IsEmpty)
        {
            Decode(bytes, scratch, isEnd: true, out int used, out int written);
            count += written;
            bytes = bytes[used..];
        }

        return count;
    }
}
