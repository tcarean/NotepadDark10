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

/// <summary>
/// A row of the view. Its layout holds the whole line, or of a long line the stretch around what
/// the view shows, which starts at <see cref="LayoutStart"/>, <see cref="LayoutX"/> pixels from
/// the line's start.
/// </summary>
/// <param name="Start">The document position of its first character.</param>
/// <param name="End">The position of its line break, or the text's end.</param>
/// <param name="Next">The position after its line break; <paramref name="End"/> on the last line.</param>
/// <param name="Layout">Where the characters of its layout stand, from <see cref="LayoutX"/>.</param>
public sealed record ViewRow(long Start, long End, long Next, RowLayout Layout)
{
    /// <summary>Whether the row is a long line, of which the layout holds a stretch.</summary>
    public bool IsLong { get; init; }

    /// <summary>Whether the stretch to show is not known yet: the line's map is being made, and the layout is empty.</summary>
    public bool IsWaiting { get; init; }

    /// <summary>The document position of the layout's first character.</summary>
    public long LayoutStart { get; init; } = Start;

    /// <summary>The position after the layout's last character.</summary>
    public long LayoutEnd { get; init; } = End;

    /// <summary>The UTF-16 code units of the line before the layout's first character.</summary>
    public long LayoutIndex { get; init; }

    /// <summary>The x of the layout's origin from the line's start, in device pixels.</summary>
    public long LayoutX { get; init; }
}

/// <summary>What a scroll bar shows.</summary>
/// <param name="Value">Where the view is, from 0.</param>
/// <param name="Page">How much of the range the view shows.</param>
/// <param name="LargestValue">The largest <paramref name="Value"/>; 0 when everything fits.</param>
public readonly record struct ScrollRange(long Value, long Page, long LargestValue)
{
    /// <summary>Whether there is anywhere to scroll; a bar without is shown disabled.</summary>
    public bool IsEnabled => LargestValue > 0;
}
