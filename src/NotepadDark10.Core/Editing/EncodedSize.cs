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

using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Editing;

/// <summary>
/// The size of a text in the encoding it is saved in, from its summary, without reading it: the
/// file's pieces count their bytes, the typed text the sizes its index keeps.
/// </summary>
internal static class EncodedSize
{
    /// <summary>The most bytes one byte of a file becomes in another encoding: an ANSI character of 3 bytes in UTF-8.</summary>
    private const int MostGrowth = 3;

    /// <summary>The characters <see cref="OfText"/> counts at a time.</summary>
    private const int Block = 1 << 20;

    /// <summary>Whether <see cref="OfSummary"/> is exact for a document: its file, when it has one, is in the encoding asked for.</summary>
    /// <param name="document">The text.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>False when the file's pieces are only bounded from above.</returns>
    public static bool IsExact(TextDocument document, TextEncodingKind encoding) =>
        document.File is null || ReferenceEquals(document.File.Codec, TextCodec.For(encoding, document.AnsiCodePage));

    /// <summary>The bytes a stretch of a document takes, or at most takes (<see cref="IsExact"/>), without a byte order mark.</summary>
    /// <param name="document">The text it is of.</param>
    /// <param name="summary">The stretch's summary.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>The bytes.</returns>
    public static long OfSummary(TextDocument document, in Summary summary, TextEncodingKind encoding)
    {
        long file = (summary.Length - summary.AddedLength) * (IsExact(document, encoding) ? 1 : MostGrowth);
        return file + encoding switch
        {
            TextEncodingKind.Utf16LE or TextEncodingKind.Utf16BE => summary.AddedLength * 2,
            TextEncodingKind.Ansi => summary.AddedAnsiBytes,
            _ => summary.AddedUtf8Bytes,
        };
    }

    /// <summary>Whether a document saved in an encoding is within a size, its byte order mark included; it is encoded to know only when the bound is over the size.</summary>
    /// <param name="document">The text.</param>
    /// <param name="encoding">The encoding.</param>
    /// <param name="limit">The most bytes.</param>
    /// <returns>False when the file would be larger.</returns>
    public static bool Fits(TextDocument document, TextEncodingKind encoding, long limit) =>
        encoding.Mark().Length + OfSummary(document, document.Tree.Summary, encoding) <= limit
        || (!IsExact(document, encoding) && EncodedTextWriter.CountBytes(document, encoding) <= limit);

    /// <summary>The bytes of a string, which may be more than an <see cref="int"/> holds.</summary>
    /// <param name="text">The string.</param>
    /// <param name="codec">The codec of the encoding.</param>
    /// <returns>The bytes, without a byte order mark.</returns>
    public static long OfText(string text, TextCodec codec)
    {
        long total = 0;
        for (int at = 0; at < text.Length;)
        {
            int take = Math.Min(Block, text.Length - at);
            if (at + take < text.Length && char.IsHighSurrogate(text[at + take - 1]))
            {
                take--;
            }

            total += codec.GetByteCount(text.AsSpan(at, take));
            at += take;
        }

        return total;
    }
}
