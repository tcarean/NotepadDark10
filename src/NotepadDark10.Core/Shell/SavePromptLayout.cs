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

using System.Globalization;
using System.Text;
using NotepadDark10.Core.Layout;

namespace NotepadDark10.Core.Shell;

/// <summary>
/// Where Windows puts the parts of the save prompt, a task dialog, in pixels of its client area at
/// 100 % scaling: <c>docs/notepad-reference.md</c>, "The save prompt".
/// </summary>
/// <param name="Height">The client area's height; its width is <see cref="Width"/>.</param>
/// <param name="Lines">The lines of the instruction as they are drawn, a path too wide shortened.</param>
/// <param name="Buttons">The rectangles of Save, Don't Save and Cancel.</param>
public sealed record SavePromptLayout(int Height, IReadOnlyList<string> Lines, IReadOnlyList<PixelRect> Buttons)
{
    /// <summary>The client area's width, whatever the path.</summary>
    public const int Width = 350;

    /// <summary>The instruction's left and top edges.</summary>
    public const int Margin = 10;

    /// <summary>The size of the instruction's font, Segoe UI 12 pt.</summary>
    public const int FontSize = 16;

    /// <summary>The height of a line of the instruction.</summary>
    public const int LineHeight = 21;

    /// <summary>The height of the strip of the buttons, at the client area's bottom, without the line above it.</summary>
    public const int StripHeight = 40;

    /// <summary>The client area's height but for the lines, and where the buttons' top is above its bottom.</summary>
    private const int FixedHeight = 81;
    private const int ButtonsFromBottom = 32;

    /// <summary>The height of a button.</summary>
    private const int ButtonHeight = 23;

    /// <summary>The instruction's format, parsed once.</summary>
    private static readonly CompositeFormat Format = CompositeFormat.Parse(Strings.SavePromptFormat);

    /// <summary>The instruction, whole.</summary>
    /// <param name="name">The file's full path, or <c>Untitled</c>.</param>
    /// <returns>String 3001 with the name in it.</returns>
    public static string InstructionFor(string name) => string.Format(CultureInfo.InvariantCulture, Format, name);

    /// <summary>Lays out the prompt.</summary>
    /// <param name="name">The file's full path, or <c>Untitled</c>.</param>
    /// <param name="width">Gives the width of a text on one line, in pixels, in the instruction's font.</param>
    /// <returns>The layout.</returns>
    public static SavePromptLayout For(string name, Func<string, int> width)
    {
        IReadOnlyList<string> lines = BoxText.Wrap(InstructionFor(name), Width - (2 * Margin), width, shorten: true);
        int height = (lines.Count * LineHeight) + FixedHeight;
        int top = height - ButtonsFromBottom;
        return new SavePromptLayout(
            height, lines, [new PixelRect(92, top, 72, ButtonHeight), new PixelRect(170, top, 92, ButtonHeight), new PixelRect(268, top, 72, ButtonHeight)]);
    }
}
