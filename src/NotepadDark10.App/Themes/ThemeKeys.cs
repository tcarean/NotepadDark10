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

namespace NotepadDark10.App.Themes;

/// <summary>
/// The names under which every palette of <c>Themes/Palettes/</c> holds its brushes. A control or a
/// template names a key through <c>DynamicResource</c>, never a colour.
/// </summary>
public static class ThemeKeys
{
    /// <summary>The text area's background.</summary>
    public const string TextAreaBackground = "TextArea.Background";

    /// <summary>Its text.</summary>
    public const string TextAreaText = "TextArea.Text";

    /// <summary>Its caret.</summary>
    public const string TextAreaCaret = "TextArea.Caret";

    /// <summary>The background of selected text while the text area has the keyboard.</summary>
    public const string TextAreaSelection = "TextArea.Selection";

    /// <summary>The background of selected text while it has not.</summary>
    public const string TextAreaInactiveSelection = "TextArea.InactiveSelection";

    /// <summary>Selected text.</summary>
    public const string TextAreaSelectedText = "TextArea.SelectedText";

    /// <summary>The square where the two scroll bars meet.</summary>
    public const string ScrollBarCorner = "ScrollBar.Corner";
}
