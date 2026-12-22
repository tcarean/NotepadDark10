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

    /// <summary>The menu bar's background.</summary>
    public const string MenuBarBackground = "Menu.Bar.Background";

    /// <summary>The line along the menu bar's bottom, the last row of its items.</summary>
    public const string MenuBarLine = "Menu.Bar.Line";

    /// <summary>The row between the menu bar and the text area.</summary>
    public const string MenuBarEdge = "Menu.Bar.Edge";

    /// <summary>A menu bar item under the mouse.</summary>
    public const string MenuBarItemHotBackground = "Menu.Bar.ItemHot.Background";

    /// <summary>Its border.</summary>
    public const string MenuBarItemHotBorder = "Menu.Bar.ItemHot.Border";

    /// <summary>A menu bar item whose menu is open.</summary>
    public const string MenuBarItemOpenBackground = "Menu.Bar.ItemOpen.Background";

    /// <summary>Its border.</summary>
    public const string MenuBarItemOpenBorder = "Menu.Bar.ItemOpen.Border";

    /// <summary>The text of the menu bar and of every menu.</summary>
    public const string MenuText = "Menu.Text";

    /// <summary>The text of a grey (disabled) item.</summary>
    public const string MenuGreyText = "Menu.GreyText";

    /// <summary>An open menu's background.</summary>
    public const string MenuBackground = "Menu.Background";

    /// <summary>An open menu's border.</summary>
    public const string MenuBorder = "Menu.Border";

    /// <summary>A separator in an open menu.</summary>
    public const string MenuSeparator = "Menu.Separator";

    /// <summary>An item under the mouse or the keyboard, and the row under an open menu bar item.</summary>
    public const string MenuItemHighlight = "Menu.Item.Highlight";

    /// <summary>A grey item under the mouse or the keyboard.</summary>
    public const string MenuGreyItemHighlight = "Menu.GreyItem.Highlight";

    /// <summary>The 28 px at the left of an open menu's items and separators, where a check mark goes.</summary>
    public const string MenuGutter = "Menu.Gutter";

    /// <summary>The gutter of an item under the mouse or the keyboard.</summary>
    public const string MenuGutterHighlight = "Menu.Gutter.Highlight";

    /// <summary>The square behind a check mark.</summary>
    public const string MenuCheckBackground = "Menu.Check.Background";

    /// <summary>A check mark, and a submenu's arrow.</summary>
    public const string MenuCheckMark = "Menu.Check.Mark";

    /// <summary>The status bar's background.</summary>
    public const string StatusBarBackground = "StatusBar.Background";

    /// <summary>Its text.</summary>
    public const string StatusBarText = "StatusBar.Text";

    /// <summary>The line along its top and the dividers between its parts.</summary>
    public const string StatusBarLine = "StatusBar.Line";

    /// <summary>The dots of its size grip.</summary>
    public const string StatusBarGrip = "StatusBar.Grip";

    /// <summary>The row or column of a scroll bar on the side of the text.</summary>
    public const string ScrollBarEdge = "ScrollBar.Edge";

    /// <summary>A scroll bar's track.</summary>
    public const string ScrollBarTrack = "ScrollBar.Track";

    /// <summary>Its thumb.</summary>
    public const string ScrollBarThumb = "ScrollBar.Thumb";

    /// <summary>The thumb under the mouse.</summary>
    public const string ScrollBarThumbHot = "ScrollBar.ThumbHot";

    /// <summary>The thumb dragged.</summary>
    public const string ScrollBarThumbDragged = "ScrollBar.ThumbDragged";

    /// <summary>An arrow's glyph.</summary>
    public const string ScrollBarArrow = "ScrollBar.Arrow";

    /// <summary>An arrow's glyph under the mouse.</summary>
    public const string ScrollBarArrowHot = "ScrollBar.ArrowHot";

    /// <summary>An arrow's background under the mouse.</summary>
    public const string ScrollBarArrowHotBackground = "ScrollBar.ArrowHot.Background";

    /// <summary>An arrow's glyph pressed.</summary>
    public const string ScrollBarArrowPressed = "ScrollBar.ArrowPressed";

    /// <summary>An arrow's background pressed.</summary>
    public const string ScrollBarArrowPressedBackground = "ScrollBar.ArrowPressed.Background";

    /// <summary>An arrow's glyph while the bar is disabled.</summary>
    public const string ScrollBarArrowDisabled = "ScrollBar.ArrowDisabled";

    /// <summary>
    /// No colour: what a template fills a part with that the mouse must hit, as an item's empty
    /// space or a scroll bar's track, so that what is behind it shows.
    /// </summary>
    public const string HitArea = "HitArea";

    /// <summary>The background of a message box and of the save prompt.</summary>
    public const string BoxBackground = "Box.Background";

    /// <summary>The text of a message box.</summary>
    public const string BoxText = "Box.Text";

    /// <summary>The save prompt's instruction.</summary>
    public const string BoxInstruction = "Box.Instruction";

    /// <summary>The strip under both, where the buttons are.</summary>
    public const string BoxStrip = "Box.Strip";

    /// <summary>The line above the save prompt's strip.</summary>
    public const string BoxStripLine = "Box.StripLine";

    /// <summary>A button.</summary>
    public const string ButtonBackground = "Button.Background";

    /// <summary>Its border.</summary>
    public const string ButtonBorder = "Button.Border";

    /// <summary>Its text.</summary>
    public const string ButtonText = "Button.Text";

    /// <summary>A button under the mouse.</summary>
    public const string ButtonHotBackground = "Button.Hot.Background";

    /// <summary>Its border.</summary>
    public const string ButtonHotBorder = "Button.Hot.Border";

    /// <summary>A button pressed.</summary>
    public const string ButtonPressedBackground = "Button.Pressed.Background";

    /// <summary>Its border.</summary>
    public const string ButtonPressedBorder = "Button.Pressed.Border";

    /// <summary>The border, 2 px, of the default button and of the one with the keyboard.</summary>
    public const string ButtonDefaultBorder = "Button.Default.Border";

    /// <summary>A disabled button.</summary>
    public const string ButtonDisabledBackground = "Button.Disabled.Background";

    /// <summary>Its border.</summary>
    public const string ButtonDisabledBorder = "Button.Disabled.Border";

    /// <summary>Its text.</summary>
    public const string ButtonDisabledText = "Button.Disabled.Text";

    /// <summary>The dotted rectangle in the button with the keyboard, shown while the keyboard is used.</summary>
    public const string ButtonFocus = "Button.Focus";
}
