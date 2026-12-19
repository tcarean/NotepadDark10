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

using NotepadDark10.Core.Shell;

namespace NotepadDark10.Core.Text;

/// <summary>The encodings a text is read and saved in (R-028), as the Encoding lists name them.</summary>
public enum TextEncodingKind
{
    /// <summary>The Windows ANSI code page, string 32.</summary>
    Ansi,

    /// <summary>UTF-16 little-endian, string 33; a file starts with <c>FF FE</c> when saved.</summary>
    Utf16LE,

    /// <summary>UTF-16 big-endian, string 34; a file starts with <c>FE FF</c> when saved.</summary>
    Utf16BE,

    /// <summary>UTF-8 without a byte order mark, string 35.</summary>
    Utf8,

    /// <summary>UTF-8 that starts with <c>EF BB BF</c>, string 58.</summary>
    Utf8Bom,
}

/// <summary>The names and byte order marks of <see cref="TextEncodingKind"/>.</summary>
public static class TextEncodingKinds
{
    /// <summary>The name the program shows for an encoding: strings 32 to 35 and 58.</summary>
    /// <param name="kind">The encoding.</param>
    /// <returns>Its name, as <c>UTF-8 with BOM</c>.</returns>
    public static string DisplayName(this TextEncodingKind kind) => kind switch
    {
        TextEncodingKind.Ansi => Strings.EncodingAnsi,
        TextEncodingKind.Utf16LE => Strings.EncodingUtf16LE,
        TextEncodingKind.Utf16BE => Strings.EncodingUtf16BE,
        TextEncodingKind.Utf8 => Strings.EncodingUtf8,
        TextEncodingKind.Utf8Bom => Strings.EncodingUtf8Bom,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>The byte order mark a file in this encoding starts with.</summary>
    /// <param name="kind">The encoding.</param>
    /// <returns>The mark's bytes; empty for ANSI and UTF-8.</returns>
    public static ReadOnlySpan<byte> Mark(this TextEncodingKind kind) => kind switch
    {
        TextEncodingKind.Utf16LE => [0xFF, 0xFE],
        TextEncodingKind.Utf16BE => [0xFE, 0xFF],
        TextEncodingKind.Utf8Bom => [0xEF, 0xBB, 0xBF],
        _ => [],
    };
}
