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

using NotepadDark10.Core.Layout;

namespace NotepadDark10.Core.Shell;

/// <summary>
/// Where Windows puts the parts of a message box, in pixels of its client area at 100 % scaling:
/// the rule of <c>docs/notepad-reference.md</c>, "Message boxes".
/// </summary>
/// <param name="Width">The client area's width.</param>
/// <param name="Height">Its height.</param>
/// <param name="Lines">The lines of the text.</param>
/// <param name="Text">The text's rectangle, its first line at its top.</param>
/// <param name="Icon">The icon's; null without one.</param>
/// <param name="Buttons">The buttons', from the left.</param>
public sealed record MessageBoxLayout(
    int Width, int Height, IReadOnlyList<string> Lines, PixelRect Text, PixelRect? Icon, IReadOnlyList<PixelRect> Buttons)
{
    /// <summary>The size of the text's font, Segoe UI 8 pt.</summary>
    public const int FontSize = 11;

    /// <summary>The height of a line of the text.</summary>
    public const int LineHeight = 13;

    /// <summary>The height of the strip of the buttons, at the client area's bottom.</summary>
    public const int StripHeight = 42;

    /// <summary>The width and height of the icon.</summary>
    private const int IconSize = 32;

    /// <summary>The widest line beside an icon; without one, <see cref="IconSpace"/> more.</summary>
    private const int WidestLine = 319;

    /// <summary>What an icon takes of the width.</summary>
    private const int IconSpace = 50;

    /// <summary>What the client area is wider than what is in it: the icon and the text, or the buttons.</summary>
    private const int SideSpace = 42;

    /// <summary>From one button to the next, and the size of one.</summary>
    private const int ButtonStep = 83;
    private const int ButtonWidth = 75;
    private const int ButtonHeight = 23;

    /// <summary>From the last button to the client area's right edge.</summary>
    private const int ButtonsRight = 15;

    /// <summary>From the text or the icon to the buttons, and from the buttons' top to the client area's bottom.</summary>
    private const int ButtonsBelow = 32;
    private const int ButtonsBottom = 33;

    /// <summary>The top edge of the icon, and of a text as high as it.</summary>
    private const int TopSpace = 23;

    /// <summary>The icon's left edge, and the text's without an icon.</summary>
    private const int IconLeft = 21;
    private const int TextLeft = 11;

    /// <summary>Lays out a message box.</summary>
    /// <param name="message">The message.</param>
    /// <param name="width">Gives the width of a text on one line, in pixels, in the box's font.</param>
    /// <returns>The layout.</returns>
    public static MessageBoxLayout For(Message message, Func<string, int> width)
    {
        bool hasIcon = message.Icon != MessageIcon.None;
        int iconSpace = hasIcon ? IconSpace : 0;
        IReadOnlyList<string> lines = BoxText.Wrap(message.Text, WidestLine + IconSpace - iconSpace, width, shorten: false);

        // Added up in pixels, then each number made whole dialog units and those pixels again. The
        // text takes the width there is beside the icon.
        int count = message.Buttons.Count;
        int buttonsWidth = (count * ButtonStep) - (ButtonStep - ButtonWidth);
        int client = SideSpace + Math.Max(lines.Max(width) + iconSpace, buttonsWidth);
        int textHeight = lines.Count * LineHeight;
        int height = Math.Max(textHeight, hasIcon ? IconSize : 0);
        int textTop = TopSpace + ((height - textHeight) / 2);

        // The rectangle of the text is a dialog unit wider and higher than the text.
        PixelRect text = new(
            Across(hasIcon ? TextLeft + iconSpace + 1 : TextLeft), Down(textTop), Across(client - SideSpace - iconSpace, extra: 1), Down(textHeight, extra: 1));
        int firstButton = client - ButtonWidth - ButtonsRight - ((count - 1) * ButtonStep);
        int buttonTop = Down(height + TopSpace + ButtonsBelow);
        return new MessageBoxLayout(
            Across(client),
            Down(height + TopSpace + ButtonsBelow + ButtonsBottom),
            lines,
            text,
            hasIcon ? new PixelRect(IconLeft, TopSpace, IconSize, IconSize) : null,
            [.. Enumerable.Range(0, count).Select(i => new PixelRect(Across(firstButton + (i * ButtonStep)), buttonTop, ButtonWidth, ButtonHeight))]);
    }

    /// <summary>A length across in whole dialog units, 1.5 px each, and back in pixels, each time to the nearest.</summary>
    /// <param name="pixels">The length.</param>
    /// <param name="extra">Dialog units to add.</param>
    /// <returns>Pixels.</returns>
    private static int Across(int pixels, int extra = 0) => Scale(Scale(pixels, 4, 6) + extra, 6, 4);

    /// <summary>A length down in whole dialog units, 1.625 px each, and back in pixels.</summary>
    /// <param name="pixels">The length.</param>
    /// <param name="extra">Dialog units to add.</param>
    /// <returns>Pixels.</returns>
    private static int Down(int pixels, int extra = 0) => Scale(Scale(pixels, 8, 13) + extra, 13, 8);

    /// <summary>A number times a fraction, to the nearest whole number, a half up: Windows' <c>MulDiv</c>.</summary>
    /// <param name="number">The number, not negative.</param>
    /// <param name="numerator">The fraction's numerator.</param>
    /// <param name="denominator">Its denominator.</param>
    /// <returns>The product.</returns>
    private static int Scale(int number, int numerator, int denominator) => ((number * numerator) + (denominator / 2)) / denominator;
}
