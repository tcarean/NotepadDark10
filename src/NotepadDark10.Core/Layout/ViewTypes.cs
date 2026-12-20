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

namespace NotepadDark10.Core.Layout;

/// <summary>A rectangle in device pixels, from the text area's top left corner.</summary>
/// <param name="X">Its left edge.</param>
/// <param name="Y">Its top edge.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
public readonly record struct PixelRect(int X, int Y, int Width, int Height);

/// <summary>A row of the view.</summary>
/// <param name="Start">The document position of its first character.</param>
/// <param name="End">The position of its line break, or the text's end.</param>
/// <param name="Next">The position after its line break; <paramref name="End"/> on the last line.</param>
/// <param name="Layout">Where its characters stand.</param>
public sealed record ViewRow(long Start, long End, long Next, RowLayout Layout);

/// <summary>What a scroll bar shows.</summary>
/// <param name="Value">Where the view is, from 0.</param>
/// <param name="Page">How much of the range the view shows.</param>
/// <param name="LargestValue">The largest <paramref name="Value"/>; 0 when everything fits.</param>
public readonly record struct ScrollRange(long Value, long Page, long LargestValue)
{
    /// <summary>Whether there is anywhere to scroll; a bar without is shown disabled.</summary>
    public bool IsEnabled => LargestValue > 0;
}
