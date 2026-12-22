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

namespace NotepadDark10.Core.Shell;

/// <summary>The address Search with Bing opens (R-034), one of the two the program ever opens (R-071).</summary>
public static class BingSearch
{
    /// <summary>The most of the selection that goes into the address, in UTF-16 code units, as Notepad cuts it.</summary>
    public const int MaxChars = 127;

    /// <summary>The address before the text: Notepad's, read from the browser it started.</summary>
    private const string Prefix = "https://go.microsoft.com/fwlink/?linkid=873217&q=";

    /// <summary>The address after the text.</summary>
    private const string Suffix = "&form=NPCTXT";

    /// <summary>The hexadecimal digits of an escape, in capitals.</summary>
    private const string Hex = "0123456789ABCDEF";

    /// <summary>What Notepad takes off both ends of the text.</summary>
    private static readonly char[] Trimmed = [' ', '\t', '\r', '\n'];

    /// <summary>
    /// The address for a selected text, as Notepad makes it: the text cut to
    /// <see cref="MaxChars"/>, a NUL as a space, spaces, tabs, CR and LF taken off both ends, and
    /// every UTF-8 byte but those of letters, digits and <c>-._~</c> escaped.
    /// </summary>
    /// <param name="selected">The selected text, as much of it as the caller read; only its first <see cref="MaxChars"/> code units count.</param>
    /// <returns>The address.</returns>
    public static string AddressFor(string selected)
    {
        // Notepad cuts first, so a pair cut in two leaves its first half, which UTF-8 writes as
        // U+FFFD, and the trim counts only what is left. Its text shows a NUL as a space.
        string text = selected[..Math.Min(selected.Length, MaxChars)].Replace('\0', ' ').Trim(Trimmed);
        StringBuilder address = new(Prefix);
        foreach (byte b in Encoding.UTF8.GetBytes(text))
        {
            if (IsUnreserved(b))
            {
                address.Append((char)b);
            }
            else
            {
                address.Append('%').Append(Hex[b >> 4]).Append(Hex[b & 0xF]);
            }
        }

        return address.Append(Suffix).ToString();
    }

    /// <summary>Whether a byte stands in a query as it is: a letter, a digit, <c>-</c>, <c>.</c>, <c>_</c> or <c>~</c>.</summary>
    /// <param name="b">The byte.</param>
    /// <returns>True when it is not escaped.</returns>
    private static bool IsUnreserved(byte b) => char.IsAsciiLetterOrDigit((char)b) || b is (byte)'-' or (byte)'.' or (byte)'_' or (byte)'~';
}
