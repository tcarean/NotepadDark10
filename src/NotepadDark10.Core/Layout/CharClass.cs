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

using System.Globalization;

namespace NotepadDark10.Core.Layout;

/// <summary>Which characters a layout may place one by one, by adding up their widths.</summary>
public static class CharClass
{
    /// <summary>
    /// Whether a code unit is one glyph that neither combines with its neighbours nor reorders,
    /// so that a run of such characters is as wide as the sum of them. A wrong no costs speed
    /// alone; a wrong yes puts the caret in the wrong place.
    /// </summary>
    /// <param name="c">The code unit.</param>
    /// <returns>True for the ranges measured so (docs/design/text-area.md).</returns>
    public static bool IsSimple(char c) => c switch
    {
        // The grave accent, the diaeresis and the acute accent combine with each other and with
        // Greek letters.
        '`' or '\u00A8' or '\u00B4' => false,
        >= ' ' and <= '~' => true,
        '\u00AD' => false,
        >= '\u00A1' and <= '\u017F' => true,             // Latin-1, Latin Extended-A
        >= '\u0218' and <= '\u021B' => true,             // Romanian, of Latin Extended-B
        '\u03A2' => false,
        >= '\u0391' and <= '\u03CE' => true,             // Greek
        >= '\u0400' and <= '\u0482' => true,             // Cyrillic
        >= '\u048A' and <= '\u04FF' => true,
        >= '\u2010' and <= '\u2015' => true,             // dashes
        >= '\u2018' and <= '\u2026' => true,             // quotation marks, bullets
        >= '\u2030' and <= '\u203A' => true,
        '\u20AC' or '\u2116' or '\u2122' => true,        // euro, numero, trade mark
        >= '\u2190' and <= '\u2195' => true,             // arrows
        >= '\u2200' and <= '\u2265' => true,             // mathematics
        >= '\u2500' and <= '\u25A0' => true,             // box drawing, blocks
        '\u3001' or '\u3002' => true,
        >= '\u3041' and <= '\u3094' => true,             // kana
        >= '\u30A1' and <= '\u30FA' => true,
        >= '\u4E00' and <= '\u9FA5' => true,             // ideographs
        >= '\uAC00' and <= '\uD7A3' => true,             // Hangul syllables
        >= '\uFF01' and <= '\uFF5E' => true,             // full-width forms
        _ => false,
    };

    /// <summary>Whether a character adds no width of its own: a combining mark, a joiner or another format character but the soft hyphen.</summary>
    /// <param name="c">The code unit.</param>
    /// <returns>True for a character that shows on the one before it, or not at all.</returns>
    public static bool IsMark(char c) => c > '\u00AD' && char.GetUnicodeCategory(c)
        is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark
        or UnicodeCategory.EnclosingMark or UnicodeCategory.Format;

    /// <summary>
    /// Whether a character belongs to the text element of the one before it: a mark, the vowel am
    /// of Thai and Lao, a half-width voice mark, the later letters of a Hangul syllable.
    /// </summary>
    /// <param name="c">The code unit.</param>
    /// <returns>True when the character before it has to be measured with it.</returns>
    public static bool Attaches(char c) => IsMark(c) || c is '\u0E33' or '\u0EB3' or '\uFF9E' or '\uFF9F'
        or (>= '\u1160' and <= '\u11FF') or (>= '\uD7B0' and <= '\uD7FB');

    /// <summary>
    /// Whether a character takes the one after it into its text element: the joiner, the first
    /// letter of a Hangul syllable, the Arabic and Syriac signs written before a number and the
    /// Malayalam dot reph.
    /// </summary>
    /// <param name="c">The code unit.</param>
    /// <returns>True when the character after it has to be measured with it.</returns>
    public static bool JoinsNext(char c) => c is '\u200D' or (>= '\u1100' and <= '\u115F') or (>= '\uA960' and <= '\uA97C')
        or (>= '\u0600' and <= '\u0605') or '\u06DD' or '\u070F' or '\u0890' or '\u0891' or '\u08E2' or '\u0D4E';

    /// <summary>Whether a character is a digit of those written from left to right everywhere (class EN of UAX #9).</summary>
    /// <param name="c">A simple character.</param>
    /// <returns>True for 0 to 9, their full-width forms and the three superscripts of Latin-1.</returns>
    public static bool IsDigit(char c) =>
        c is (>= '0' and <= '9') or (>= '\uFF10' and <= '\uFF19') or '\u00B2' or '\u00B3' or '\u00B9';

    /// <summary>Whether a sign right after a number is written as part of it (class ET of UAX #9).</summary>
    /// <param name="c">A simple character.</param>
    /// <returns>True for the per cent and currency signs, the degree sign and those like them.</returns>
    public static bool IsNumberSign(char c) =>
        c is (>= '#' and <= '%') or (>= '\u00A2' and <= '\u00A5') or '\u00B0' or '\u00B1' or (>= '\u2030' and <= '\u2034')
            or '\u20AC' or '\u2213' or (>= '\uFF03' and <= '\uFF05');

    /// <summary>Whether a character is written from right to left: Hebrew, Arabic and the scripts beside them, but for their digits, and the right-to-left mark.</summary>
    /// <param name="c">The code unit.</param>
    /// <returns>True for a character of such a script and for U+200F.</returns>
    public static bool IsRightToLeft(char c) => !char.IsDigit(c)
        && c is '\u200F' or (>= '\u0590' and <= '\u08FF') or (>= '\uFB1D' and <= '\uFDFF') or (>= '\uFE70' and <= '\uFEFC');
}
