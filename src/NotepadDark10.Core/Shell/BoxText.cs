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

namespace NotepadDark10.Core.Shell;

/// <summary>
/// Breaks the text of a message box and of the save prompt into lines where Windows does
/// (<c>docs/notepad-reference.md</c>, "The save prompt" and "Message boxes").
/// </summary>
public static class BoxText
{
    /// <summary>What stands for the characters left out of a word too wide for a line.</summary>
    private const string Dots = "...";

    /// <summary>A path is shortened before its name only when more than this many characters go.</summary>
    private const int FewestLeftOut = 3;

    /// <summary>Breaks a text into lines.</summary>
    /// <param name="text">The text, its line breaks <c>\n</c>; one at the very end adds no line.</param>
    /// <param name="max">The widest a line may be, in pixels.</param>
    /// <param name="width">Gives the width of a text on one line, in pixels.</param>
    /// <param name="shorten">Whether a word wider than a line is shortened, as the save prompt's, or else cut where the line ends, as a message box's.</param>
    /// <returns>The lines, at least one.</returns>
    public static IReadOnlyList<string> Wrap(string text, int max, Func<string, int> width, bool shorten)
    {
        List<string> lines = [];
        foreach (string paragraph in (text.EndsWith('\n') ? text[..^1] : text).Split('\n'))
        {
            int at = 0;
            do
            {
                string rest = paragraph[at..];
                int fits = Fitting(rest, max, width);
                if (fits == rest.Length)
                {
                    lines.Add(rest);
                    break;
                }

                int lastSpace = rest.LastIndexOf(' ', Math.Max(0, fits - 1), fits);
                if (rest[fits] == ' ')
                {
                    // The space that does not fit is dropped, one alone.
                    lines.Add(rest[..fits]);
                    at += fits + 1;
                }
                else if (lastSpace >= 0)
                {
                    lines.Add(rest[..(lastSpace + 1)]);
                    at += lastSpace + 1;
                }
                else if (shorten)
                {
                    int end = rest.IndexOf(' ', StringComparison.Ordinal);
                    string word = end < 0 ? rest : rest[..end];
                    lines.Add(ShortenPath(word, max, width));
                    at += word.Length + 1;
                }
                else
                {
                    // At least one character a line, and never half a surrogate pair.
                    int cut = fits > 1 && char.IsLowSurrogate(rest[fits]) ? fits - 1 : Math.Max(1, fits);
                    lines.Add(rest[..cut]);
                    at += cut;
                }
            }
            while (at < paragraph.Length);
        }

        return lines;
    }

    /// <summary>
    /// Shortens a word wider than a line as Windows does: of a path, <c>...</c> takes the place of
    /// what is before its name, when more than three characters go; what is still too wide loses its
    /// end.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <param name="max">The widest it may be, in pixels.</param>
    /// <param name="width">Gives the width of a text, in pixels.</param>
    /// <returns>The word, or what is drawn of it.</returns>
    public static string ShortenPath(string word, int max, Func<string, int> width)
    {
        if (width(word) <= max)
        {
            return word;
        }

        string shorter = word;
        int name = word.LastIndexOf('\\');
        if (name >= 0)
        {
            int kept = Fitting(word[..name], max - width(Dots) - width(word[name..]), width);
            if (name - kept > FewestLeftOut)
            {
                shorter = string.Concat(word.AsSpan(0, kept), Dots, word.AsSpan(name));
                if (width(shorter) <= max)
                {
                    return shorter;
                }
            }
        }

        return string.Concat(shorter.AsSpan(0, Fitting(shorter, max - width(Dots), width)), Dots);
    }

    /// <summary>How many characters of a text fit in a width.</summary>
    /// <param name="text">The text.</param>
    /// <param name="max">The width; nothing fits in a negative one.</param>
    /// <param name="width">Gives the width of a text.</param>
    /// <returns>The characters from the start; the text's length when all of it fits.</returns>
    private static int Fitting(string text, int max, Func<string, int> width)
    {
        // Doubled first, so that a long text is never measured whole.
        int fits = 0;
        int over = 16;
        while (over < text.Length && width(text[..over]) <= max)
        {
            fits = over;
            over *= 2;
        }

        if (over >= text.Length)
        {
            if (width(text) <= max)
            {
                return text.Length;
            }

            over = text.Length;
        }

        while (over - fits > 1)
        {
            int middle = (fits + over) / 2;
            if (width(text[..middle]) <= max)
            {
                fits = middle;
            }
            else
            {
                over = middle;
            }
        }

        return fits;
    }
}
