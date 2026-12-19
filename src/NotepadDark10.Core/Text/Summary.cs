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

/// <summary>
/// What is known of a stretch of text, read as if it stood alone: its length in positions, its
/// line breaks and UTF-16 length (each -1 while the scan has not passed it), the size of its typed
/// text, and whether it starts with LF or ends with CR. Two summaries join into the summary of
/// the two stretches laid end to end, a CR at the end of the first and an LF at the start of the
/// second making one break.
/// </summary>
/// <param name="Length">The positions it spans.</param>
/// <param name="LineBreaks">Its line breaks, every CR LF, LF and CR one; -1 when not known yet.</param>
/// <param name="Utf16Length">Its UTF-16 code units; -1 when not known yet.</param>
/// <param name="AddedLength">The positions of it that are typed text, in the add buffer.</param>
/// <param name="AddedUtf8Bytes">The typed text's size in UTF-8.</param>
/// <param name="AddedAnsiBytes">The typed text's size in the ANSI code page.</param>
/// <param name="StartsWithLF">Whether its first character is LF.</param>
/// <param name="EndsWithCR">Whether its last character is CR.</param>
public readonly record struct Summary(
    long Length,
    long LineBreaks,
    long Utf16Length,
    long AddedLength,
    long AddedUtf8Bytes,
    long AddedAnsiBytes,
    bool StartsWithLF,
    bool EndsWithCR)
{
    /// <summary>The summary of no text.</summary>
    public static readonly Summary Empty = new(0, 0, 0, 0, 0, 0, false, false);

    /// <summary>Whether the line breaks and the UTF-16 length are both known.</summary>
    public bool IsKnown => LineBreaks >= 0 && Utf16Length >= 0;

    /// <summary>The summary of two stretches laid end to end.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The stretch that follows it.</param>
    /// <returns>Their summary; a count is not known when either side's is not.</returns>
    public static Summary Join(in Summary left, in Summary right)
    {
        if (left.Length == 0)
        {
            return right;
        }

        if (right.Length == 0)
        {
            return left;
        }

        long breaks = left.LineBreaks < 0 || right.LineBreaks < 0
            ? -1
            : left.LineBreaks + right.LineBreaks - (left.EndsWithCR && right.StartsWithLF ? 1 : 0);
        long utf16 = left.Utf16Length < 0 || right.Utf16Length < 0 ? -1 : left.Utf16Length + right.Utf16Length;

        // A stretch of no code unit (the odd last byte of a UTF-16 file, which decodes to
        // nothing) is seen through: a CR before it and an LF after it still meet.
        return new Summary(
            left.Length + right.Length,
            breaks,
            utf16,
            left.AddedLength + right.AddedLength,
            left.AddedUtf8Bytes + right.AddedUtf8Bytes,
            left.AddedAnsiBytes + right.AddedAnsiBytes,
            left.IsWithoutUnits ? right.StartsWithLF : left.StartsWithLF,
            right.IsWithoutUnits ? left.EndsWithCR : right.EndsWithCR);
    }

    /// <summary>Whether the stretch holds positions but no code unit: the odd last byte of a UTF-16 file.</summary>
    public bool IsWithoutUnits => Length > 0 && Utf16Length == 0;
}
