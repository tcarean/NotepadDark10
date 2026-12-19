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

namespace NotepadDark10.Core.Text;

/// <summary>What Auto-Detect decided: the encoding, and the length of the byte order mark the text starts after.</summary>
/// <param name="Kind">The encoding.</param>
/// <param name="MarkLength">The bytes of the mark: 3 for UTF-8, 2 for UTF-16, 0 without one.</param>
public readonly record struct EncodingDetection(TextEncodingKind Kind, int MarkLength);

/// <summary>R-028's Auto-Detect, as Notepad decides it (ADR 0046).</summary>
public static class EncodingDetector
{
    /// <summary><c>IS_TEXT_UNICODE_STATISTICS</c>: the one test Notepad does not trust in a file under 100 bytes.</summary>
    private const int StatisticsOnly = 0x0002;

    /// <summary>
    /// Decides a file's encoding: a byte order mark; else UTF-16 LE when Windows'
    /// <c>IsTextUnicode</c> says so, unless the only test it reports is the statistical one and the
    /// file is under 100 bytes; else UTF-8 when the bytes are valid UTF-8; else ANSI.
    /// </summary>
    /// <param name="examined">The file's bytes: all of them, or its first ones when it is larger than the size examined whole.</param>
    /// <param name="fileLength">The file's size in bytes.</param>
    /// <param name="textUnicodeTest">Windows' <c>IsTextUnicode</c>.</param>
    /// <returns>The encoding and the length of its mark.</returns>
    public static EncodingDetection Detect(ReadOnlySpan<byte> examined, long fileLength, ITextUnicodeTest textUnicodeTest)
    {
        if (examined.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
        {
            return new(TextEncodingKind.Utf8Bom, 3);
        }

        if (examined.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]))
        {
            return new(TextEncodingKind.Utf16LE, 2);
        }

        if (examined.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]))
        {
            return new(TextEncodingKind.Utf16BE, 2);
        }

        if (examined.IsEmpty)
        {
            return new(TextEncodingKind.Utf8, 0);
        }

        bool whole = examined.Length >= fileLength;
        ReadOnlySpan<byte> asked = examined;
        if (!whole && (asked.Length % 2) != (fileLength % 2))
        {
            // IsTextUnicode reads the first 512 bytes and the size: an odd size alone makes it say
            // no, so the bytes asked about keep the parity of the whole file's size.
            asked = asked[..^1];
        }

        if (textUnicodeTest.IsTextUnicode(asked, out int flags) && !(flags == StatisticsOnly && fileLength < 100))
        {
            return new(TextEncodingKind.Utf16LE, 0);
        }

        ReadOnlySpan<byte> checkedBytes = whole ? examined : examined[..Utf8Codec.Instance.AlignBack(examined, examined.Length)];
        return System.Text.Unicode.Utf8.IsValid(checkedBytes)
            ? new(TextEncodingKind.Utf8, 0)
            : new(TextEncodingKind.Ansi, 0);
    }
}
