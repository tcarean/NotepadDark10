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

using System.Windows;
using System.Windows.Controls.Primitives;

namespace NotepadDark10.App.Themes;

/// <summary>
/// Where an open menu goes, as Windows places Notepad's: below a menu bar item, its left edge on
/// the item's, and a submenu over the right edge of its item by the 3 px of its frame. Placed by
/// hand, since WPF's own placements turn right-aligned where Windows is set to drop menus to the
/// left of the hand (SystemParameters.MenuDropAlignment), and Windows does not for these.
/// </summary>
public static class MenuPlacement
{
    /// <summary>The frame of an open menu, its border and the gap inside it, in pixels at 100 %.</summary>
    private const double SubmenuOverlap = 3;

    /// <summary>The menu bar's: the menu's top-left corner on the item's bottom-left.</summary>
    public static readonly CustomPopupPlacementCallback BelowItem = (_, target, _) =>
        [new CustomPopupPlacement(new Point(0, target.Height), PopupPrimaryAxis.Horizontal)];

    /// <summary>A submenu's: 3 px into its item's right edge and 3 px above its top, so that the first items line up.</summary>
    public static readonly CustomPopupPlacementCallback BesideItem = (_, target, _) =>
        [new CustomPopupPlacement(new Point(target.Width - SubmenuOverlap, -SubmenuOverlap), PopupPrimaryAxis.Vertical)];
}
