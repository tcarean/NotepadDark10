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
/// Where Ctrl+Right and Ctrl+Left stop, as measured in Notepad (R-040): a word ends after the
/// spaces that follow it, and a line break is a word of its own that takes the spaces after it.
/// <c>docs/design/editing.md</c> gives the rule.
/// </summary>
internal static class WordStops
{
    /// <summary>The characters of the first read of a search; a longer word reads more at a time.</summary>
    private const int FirstRead = 256;

    /// <summary>The most characters of one read.</summary>
    private const int MostRead = 16 * 1024;

    /// <summary>The word stop after a position.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="offset">The position.</param>
    /// <returns>The next stop; the text's end when no word starts after the position.</returns>
    public static long Next(DocumentReader reader, long offset)
    {
        long at = offset;
        char before = '\0';
        bool started = false;
        for (int size = FirstRead; ; size = Math.Min(size * 4, MostRead))
        {
            char[] chars = new char[size];
            int n = reader.ReadChars(at, chars, out long end);
            if (n == 0)
            {
                return reader.Document.Length;
            }

            for (int i = 0; i < n; i++)
            {
                if (started && IsStop(before, chars[i]))
                {
                    return After(reader, at, i);
                }

                before = chars[i];
                started = true;
            }

            at = end;
        }
    }

    /// <summary>The word stop before a position.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="offset">The position.</param>
    /// <returns>The previous stop; 0 when there is none after the text's start.</returns>
    public static long Previous(DocumentReader reader, long offset)
    {
        long at = offset;
        char after = '\0';
        bool started = false;
        for (int size = FirstRead; ; size = Math.Min(size * 4, MostRead))
        {
            char[] chars = new char[size];
            int n = reader.ReadCharsBack(at, chars, out long start);
            if (n == 0)
            {
                return 0;
            }

            for (int i = n - 1; i >= 0; i--)
            {
                if (started && IsStop(chars[i], after))
                {
                    return After(reader, start, i + 1);
                }

                after = chars[i];
                started = true;
            }

            at = start;
        }
    }

    /// <summary>Whether a position is a word stop; both ends of the text are.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="offset">The position.</param>
    /// <returns>True at a stop.</returns>
    public static bool IsStopAt(DocumentReader reader, long offset)
    {
        Span<char> chars = stackalloc char[4];
        int before = reader.ReadCharsBack(offset, chars[..2], out _);
        int after = reader.ReadChars(offset, chars[2..], out _);
        return before == 0 || after == 0 || IsStop(chars[before - 1], chars[2]);
    }

    /// <summary>The position after a number of characters.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="from">The position they start at.</param>
    /// <param name="units">Their UTF-16 code units, which end on a character boundary.</param>
    /// <returns>The position.</returns>
    private static long After(DocumentReader reader, long from, int units)
    {
        if (units == 0)
        {
            return from;
        }

        reader.ReadChars(from, new char[units], out long end);
        return end;
    }

    /// <summary>Whether a word starts between two characters.</summary>
    /// <param name="before">The character before.</param>
    /// <param name="after">The character after.</param>
    /// <returns>True at a word's start.</returns>
    private static bool IsStop(char before, char after)
    {
        if (after is '\r' or '\n')
        {
            return after != '\n' || before != '\r';
        }

        if (IsSpace(after))
        {
            return false;
        }

        return IsSpace(before) || ((before is '\r' or '\n' || IsBlank(before)) && !IsBlank(after));
    }

    /// <summary>A space, or the NUL that shows as one (R-074).</summary>
    /// <param name="c">The character.</param>
    /// <returns>True for either.</returns>
    private static bool IsSpace(char c) => c is ' ' or '\0';

    /// <summary>
    /// A character that parts words as a space does, but starts a word of its own after a space:
    /// the tab, the other white space but the no-break space, the soft hyphen and the zero width
    /// space.
    /// </summary>
    /// <param name="c">The character, no CR or LF.</param>
    /// <returns>True for such a character.</returns>
    private static bool IsBlank(char c) => c is '\t' or '\v' or '\f' or '\u0085' or '\u00AD' or '\u1680'
        or (>= '\u2000' and <= '\u200B') or '\u2028' or '\u2029' or '\u202F' or '\u205F' or '\u3000';
}
