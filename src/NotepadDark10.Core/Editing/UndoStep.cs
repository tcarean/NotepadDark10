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
/// The one step Undo reverts (R-032): at one place, what was put in and what was taken out. Undo
/// swaps the two, which makes the step its own inverse.
/// </summary>
/// <param name="Start">Where the edit is.</param>
/// <param name="InsertedLength">The positions of what it put in, from <paramref name="Start"/>.</param>
/// <param name="Removed">What it took out, empty when nothing.</param>
internal sealed record UndoStep(long Start, long InsertedLength, PieceTree Removed)
{
    /// <summary>The step after text is put in: the same one when the text goes on at the end of what the step put in, else a new one.</summary>
    /// <param name="step">The step so far, or null.</param>
    /// <param name="at">Where the text goes.</param>
    /// <param name="length">Its positions.</param>
    /// <param name="tree">The text's pieces, of which an empty range is taken.</param>
    /// <returns>The step.</returns>
    public static UndoStep Insert(UndoStep? step, long at, long length, PieceTree tree) =>
        step is not null && at == step.Start + step.InsertedLength
            ? step with { InsertedLength = step.InsertedLength + length }
            : new UndoStep(at, length, tree.Slice(0, 0));

    /// <summary>The step after text is taken out: the same one when that step put nothing in and the text touches its place, else a new one.</summary>
    /// <param name="step">The step so far, or null.</param>
    /// <param name="from">Where the text starts.</param>
    /// <param name="removed">The text.</param>
    /// <returns>The step.</returns>
    public static UndoStep Remove(UndoStep? step, long from, PieceTree removed)
    {
        if (step is { InsertedLength: 0 })
        {
            if (from + removed.Length == step.Start)
            {
                return new UndoStep(from, 0, removed.Replace(removed.Length, 0, step.Removed));
            }

            if (from == step.Start)
            {
                return step with { Removed = step.Removed.Replace(step.Removed.Length, 0, removed) };
            }
        }

        return new UndoStep(from, 0, removed);
    }
}
