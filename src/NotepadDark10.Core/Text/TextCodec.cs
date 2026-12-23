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

using System.Collections.Concurrent;
using System.Text;

namespace NotepadDark10.Core.Text;

/// <summary>
/// One encoding's rules over raw bytes, with no state kept between calls: decoding, counting,
/// finding line breaks and character boundaries, encoding. Every span a caller passes starts on a
/// character boundary, as a document position always is. <c>docs/design/text-model.md</c> says how
/// the readers and the index use it.
/// </summary>
public abstract class TextCodec
{
    /// <summary>The codecs of the ANSI code pages asked for so far, by code page.</summary>
    private static readonly ConcurrentDictionary<int, TextCodec> AnsiCodecs = new();

    /// <summary>The bytes of one code unit: 1, or 2 for UTF-16. A line break is one unit.</summary>
    public abstract int UnitBytes { get; }

    /// <summary>The most bytes one UTF-16 code unit of text takes in this encoding: 3 for UTF-8.</summary>
    public abstract int MaxBytesPerUtf16Unit { get; }

    /// <summary>
    /// Whether a character boundary can be found from the bytes around a position alone. False for
    /// a double-byte code page, whose trail bytes can look like lead bytes: there a boundary is
    /// found by decoding forward from one already known.
    /// </summary>
    public virtual bool IsSelfSynchronizing => true;

    /// <summary>The UTF-16 codec of the add buffer: native order, little-endian on x64.</summary>
    internal static TextCodec AddBuffer => Utf16Codec.LittleEndian;

    /// <summary>
    /// Decodes bytes to UTF-16, writing U+FFFD for an invalid sequence as Windows does. Stops
    /// when <paramref name="chars"/> is full (never after half a surrogate pair it decodes) and,
    /// unless <paramref name="isEnd"/>, before a sequence cut by the end of the bytes.
    /// </summary>
    /// <param name="bytes">The bytes, starting on a character boundary.</param>
    /// <param name="chars">Where the characters go.</param>
    /// <param name="isEnd">Whether the bytes end where the text ends, so that a cut sequence is invalid.</param>
    /// <param name="bytesUsed">How many bytes were decoded; the next call starts there.</param>
    /// <param name="charsWritten">How many UTF-16 code units were written.</param>
    public abstract void Decode(ReadOnlySpan<byte> bytes, Span<char> chars, bool isEnd, out int bytesUsed, out int charsWritten);

    /// <summary>
    /// Counts the UTF-16 code units of the characters that start before <paramref name="limit"/>;
    /// the bytes may go on past it, so that a character that starts before it and ends after it
    /// is counted whole.
    /// </summary>
    /// <param name="bytes">The bytes, starting on a character boundary.</param>
    /// <param name="limit">The byte index before which a character must start to count, at most the bytes' length.</param>
    /// <param name="isEnd">Whether the bytes end where the text ends.</param>
    /// <param name="bytesUsed">Where the last character counted ends; less than <paramref name="limit"/> when a character is cut by the end of the bytes and <paramref name="isEnd"/> is false.</param>
    /// <returns>The UTF-16 code units counted.</returns>
    public abstract int CountChars(ReadOnlySpan<byte> bytes, int limit, bool isEnd, out int bytesUsed);

    /// <summary>Finds the first CR or LF.</summary>
    /// <param name="bytes">The bytes, starting on a character boundary: in a double-byte code page a CR or LF after a lead byte is its trail, no break.</param>
    /// <returns>The byte index of the first unit that is CR or LF, or -1.</returns>
    public abstract int IndexOfLineBreak(ReadOnlySpan<byte> bytes);

    /// <summary>Finds the last CR or LF.</summary>
    /// <param name="bytes">The bytes, starting on a character boundary: in a double-byte code page a CR or LF after a lead byte is its trail, no break.</param>
    /// <returns>The byte index of the last unit that is CR or LF, or -1.</returns>
    public abstract int LastIndexOfLineBreak(ReadOnlySpan<byte> bytes);

    /// <summary>The character boundary at or before a byte index.</summary>
    /// <param name="bytes">Bytes around the index: those before it give the context, and for a codec that is not <see cref="IsSelfSynchronizing"/> the first byte is a boundary.</param>
    /// <param name="index">A byte index from 0 to the bytes' length.</param>
    /// <returns>The largest boundary not after <paramref name="index"/>; the start of a character the bytes cut, when <paramref name="index"/> is their end.</returns>
    public abstract int AlignBack(ReadOnlySpan<byte> bytes, int index);

    /// <summary>The character boundary at or after a byte index.</summary>
    /// <param name="bytes">Bytes around the index, as for <see cref="AlignBack"/>.</param>
    /// <param name="index">A byte index from 0 to the bytes' length.</param>
    /// <returns>The smallest boundary not before <paramref name="index"/>, at most the bytes' length.</returns>
    public abstract int AlignForward(ReadOnlySpan<byte> bytes, int index);

    /// <summary>Encodes text, without a byte order mark.</summary>
    /// <param name="chars">The text.</param>
    /// <param name="bytes">Where the bytes go, at least <see cref="GetByteCount"/> long.</param>
    /// <returns>The bytes written.</returns>
    public abstract int Encode(ReadOnlySpan<char> chars, Span<byte> bytes);

    /// <summary>The size of text in this encoding.</summary>
    /// <param name="chars">The text.</param>
    /// <returns>Its bytes, without a byte order mark.</returns>
    public abstract int GetByteCount(ReadOnlySpan<char> chars);

    /// <summary>Reads the code unit at a byte index: a byte, or two in the codec's order.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="index">The unit's first byte; the unit lies wholly inside the bytes.</param>
    /// <returns>The unit's value.</returns>
    internal abstract int UnitAt(ReadOnlySpan<byte> bytes, int index);

    /// <summary>
    /// Counts the line breaks in bytes: every CR LF, LF and CR is one, a CR LF counted at its CR.
    /// </summary>
    /// <param name="bytes">The bytes, starting on a character boundary: in a double-byte code page a CR or LF after a lead byte is its trail, no break.</param>
    /// <param name="precededByCR">Whether the unit before the bytes was CR, so that an LF first is not a break of its own; on return, whether the bytes end in CR.</param>
    /// <returns>The breaks counted.</returns>
    internal long CountLineBreaks(ReadOnlySpan<byte> bytes, ref bool precededByCR)
    {
        long count = 0;
        int unit = UnitBytes;
        int i = 0;
        while (true)
        {
            int at = IndexOfLineBreak(bytes[i..]);
            if (at < 0)
            {
                if (bytes.Length - i >= unit)
                {
                    precededByCR = false;
                }

                return count;
            }

            if (at > 0)
            {
                precededByCR = false;
            }

            int p = i + at;
            bool isCR = UnitAt(bytes, p) == '\r';
            if (isCR || !precededByCR)
            {
                count++;
            }

            precededByCR = isCR;
            i = p + unit;
            if (i >= bytes.Length)
            {
                return count;
            }
        }
    }

    /// <summary>The codec of an encoding.</summary>
    /// <param name="kind">The encoding.</param>
    /// <param name="ansiCodePage">The Windows ANSI code page, which the App reads with <c>GetACP</c>: 1252 on the reference machine.</param>
    /// <returns>The codec, shared and stateless.</returns>
    public static TextCodec For(TextEncodingKind kind, int ansiCodePage) => kind switch
    {
        TextEncodingKind.Utf8 or TextEncodingKind.Utf8Bom => Utf8Codec.Instance,
        TextEncodingKind.Utf16LE => Utf16Codec.LittleEndian,
        TextEncodingKind.Utf16BE => Utf16Codec.BigEndian,
        TextEncodingKind.Ansi => Ansi(ansiCodePage),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>The codec of an ANSI code page: a table for a single-byte one, UTF-8 for 65001.</summary>
    /// <param name="codePage">The code page.</param>
    /// <returns>The codec, shared and stateless.</returns>
    public static TextCodec Ansi(int codePage) => AnsiCodecs.GetOrAdd(codePage, static cp =>
    {
        if (cp == 65001)
        {
            return Utf8Codec.Instance;
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Encoding encoding = Encoding.GetEncoding(cp, new LookAlikeFallback(Encoding.GetEncoding(cp)), new DecoderReplacementFallback("�"));
        return encoding.IsSingleByte ? new SingleByteCodec(encoding) : new DoubleByteCodec(encoding);
    });
}
