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
/// What an ANSI code page writes for a character it cannot hold: the one Windows'
/// <c>WideCharToMultiByte</c> gives in its place, as <c>a</c> for <c>ă</c>, or a question mark, one
/// for each half of a surrogate pair (ADR 0056). The framework's code pages know most of these; the
/// tables here hold those Windows adds.
/// </summary>
/// <param name="codePage">The code page's encoding with the framework's own stand-ins, as <see cref="Encoding.GetEncoding(int)"/> gives it.</param>
internal sealed class LookAlikeFallback(Encoding codePage) : EncoderFallback
{
    /// <summary>What Windows gives in a single-byte code page and the framework does not: each character, then the one in its place.</summary>
    private const string InSingleByte =
        "\u2000\u0020\u2001\u0020\u2002\u0020\u2003\u0020\u2004\u0020\u2005\u0020\u2006\u0020\u2007\u00A0\u2008\u0020"
        + "\u2009\u0020\u200A\u0020\u2010\u002D\u2011\u002D\u2012\u002D\u2015\u002D\u201A\u002C\u201B\u0027\u201E\u0022"
        + "\u201F\u0022\u2024\u002E\u202F\u00A0\u2032\u0027\u2033\u0022\u2035\u0027\u2036\u0022\u2044\u002F\u20A4\u00A3"
        + "\u2236\u003A";

    /// <summary>The same in 932, for the two marks of the kana; the framework misses none of the other double-byte code pages.</summary>
    private const string InShiftJis = "\u3099\u309B\u309A\u309C";

    /// <summary>The stand-in of each UTF-16 unit, made when the first is asked for: some 10 ms, which most texts never need.</summary>
    private readonly Lazy<char[]> standIns = new(() => MakeStandIns(codePage));

    /// <inheritdoc/>
    public override int MaxCharCount => 2;

    /// <inheritdoc/>
    public override EncoderFallbackBuffer CreateFallbackBuffer() => new Buffer(standIns);

    /// <inheritdoc/>
    public override bool Equals(object? value) => value is LookAlikeFallback other && other.CodePage == CodePage;

    /// <inheritdoc/>
    public override int GetHashCode() => CodePage;

    /// <summary>The code page's number.</summary>
    private int CodePage { get; } = codePage.CodePage;

    /// <summary>Asks the framework for every unit's stand-in, and adds Windows' own where it has none.</summary>
    /// <param name="codePage">The code page's encoding with the framework's own stand-ins.</param>
    /// <returns>The stand-ins, by unit.</returns>
    private static char[] MakeStandIns(Encoding codePage)
    {
        char[] made = new char[char.MaxValue + 1];
        Span<byte> bytes = stackalloc byte[8];
        Span<char> back = stackalloc char[8];
        for (int unit = 0; unit < made.Length; unit++)
        {
            made[unit] = Through(codePage, (char)unit, bytes, back);
        }

        string windowsOwn = codePage.IsSingleByte ? InSingleByte : codePage.CodePage == 932 ? InShiftJis : string.Empty;
        for (int i = 0; i < windowsOwn.Length; i += 2)
        {
            // Only where the code page has the character in place: another one still writes a question mark.
            if (made[windowsOwn[i]] == '?' && Through(codePage, windowsOwn[i + 1], bytes, back) == windowsOwn[i + 1])
            {
                made[windowsOwn[i]] = windowsOwn[i + 1];
            }
        }

        return made;
    }

    /// <summary>The character a unit becomes when a code page writes it and reads it back.</summary>
    /// <param name="codePage">The code page.</param>
    /// <param name="unit">The unit; half a surrogate pair becomes a question mark.</param>
    /// <param name="bytes">Room for its bytes.</param>
    /// <param name="back">Room for what they read as.</param>
    /// <returns>The character.</returns>
    private static char Through(Encoding codePage, char unit, Span<byte> bytes, Span<char> back)
    {
        int size = codePage.GetBytes(new ReadOnlySpan<char>(in unit), bytes);
        return codePage.GetChars(bytes[..size], back) == 1 ? back[0] : '?';
    }

    /// <summary>Gives the encoder the stand-in of one character, or a question mark for each half of a pair.</summary>
    /// <param name="standIns">The stand-ins, by unit.</param>
    private sealed class Buffer(Lazy<char[]> standIns) : EncoderFallbackBuffer
    {
        /// <summary>What is left to give, the next one last.</summary>
        private int left;

        /// <summary>The character given.</summary>
        private char standIn;

        /// <summary>How many it has given.</summary>
        private int given;

        /// <inheritdoc/>
        public override int Remaining => left;

        /// <inheritdoc/>
        public override bool Fallback(char charUnknown, int index) => Start(standIns.Value[charUnknown], 1);

        /// <inheritdoc/>
        public override bool Fallback(char charUnknownHigh, char charUnknownLow, int index) => Start('?', 2);

        /// <inheritdoc/>
        public override char GetNextChar()
        {
            if (left == 0)
            {
                return '\0';
            }

            left--;
            given++;
            return standIn;
        }

        /// <inheritdoc/>
        public override bool MovePrevious()
        {
            if (given == 0)
            {
                return false;
            }

            given--;
            left++;
            return true;
        }

        /// <inheritdoc/>
        public override void Reset() => (left, given) = (0, 0);

        /// <summary>Starts to give a character.</summary>
        /// <param name="character">The character.</param>
        /// <param name="times">How many times.</param>
        /// <returns>True: there is always something to give.</returns>
        private bool Start(char character, int times)
        {
            (standIn, left, given) = (character, times, 0);
            return true;
        }
    }
}
