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

namespace NotepadDark10.Core.Layout;

/// <summary>
/// The width of a text's longest line, for the range of the horizontal scroll bar, without laying
/// every line out: a character that is not simple counts as an average one, and a combining mark
/// as nothing. An ideograph counts as the first of them and so does a Hangul syllable,
/// since a text can hold thousands, each of which the App would have to measure.
/// </summary>
internal static class LineWidths
{
    /// <summary>The characters read at a time.</summary>
    private const int ReadLength = 16 * 1024;

    /// <summary>The width of the longest line.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="measurer">The font.</param>
    /// <param name="charsOfLine">How many characters of a line count.</param>
    /// <returns>The width in device pixels.</returns>
    public static long Longest(DocumentReader reader, ITextMeasurer measurer, int charsOfLine)
    {
        char[] chars = new char[ReadLength];
        long longest = 0;
        long width = 0;
        int count = 0;
        long at = 0;
        while (true)
        {
            int n = reader.ReadChars(at, chars, out long end);
            if (n == 0)
            {
                return Math.Max(longest, width);
            }

            foreach (char c in chars.AsSpan(0, n))
            {
                if (c is '\r' or '\n')
                {
                    longest = Math.Max(longest, width);
                    (width, count) = (0, 0);
                }
                else if (count++ < charsOfLine)
                {
                    width = After(c, width, measurer);
                }
            }

            at = end;
        }
    }

    /// <summary>The width of a line once a character is added to it.</summary>
    /// <param name="c">The character.</param>
    /// <param name="width">The width before it.</param>
    /// <param name="measurer">The font.</param>
    /// <returns>The width with it.</returns>
    private static long After(char c, long width, ITextMeasurer measurer)
    {
        char measured = c switch
        {
            >= '\u4E00' and <= '\u9FA5' => '\u4E00',
            >= '\uAC00' and <= '\uD7A3' => '\uAC00',
            _ => c,
        };
        if (measurer.TryGetSimpleAdvance(measured, out int advance))
        {
            return width + advance;
        }

        if (c == '\t')
        {
            return ((width / measurer.TabStopWidth) + 1) * measurer.TabStopWidth;
        }

        return CharClass.IsMark(c) || char.IsLowSurrogate(c) ? width : width + measurer.AverageCharWidth;
    }
}
