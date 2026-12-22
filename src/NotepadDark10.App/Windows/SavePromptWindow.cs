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
using System.Windows.Controls;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Windows;

/// <summary>The save prompt laid out as Notepad's, which is a task dialog of Windows' (R-006, R-026).</summary>
internal sealed class SavePromptWindow : BoxWindow
{
    /// <summary>The size of the buttons' font, Segoe UI 9 pt.</summary>
    private const int ButtonFontSize = 12;

    /// <summary>Makes the prompt.</summary>
    /// <param name="name">The file's full path, or <c>Untitled</c>.</param>
    public SavePromptWindow(string name)
        : base(Strings.ProgramName, new Vector(-8, -51))
    {
        Func<string, int> width = WidthIn(SavePromptLayout.FontSize);
        SavePromptLayout layout = SavePromptLayout.For(name, width);
        SetClient(SavePromptLayout.Width, layout.Height, SavePromptLayout.StripHeight);
        AddBand(ThemeKeys.BoxStripLine, layout.Height - SavePromptLayout.StripHeight - 1, 1);
        PixelRect at = new(
            SavePromptLayout.Margin, SavePromptLayout.Margin, layout.Lines.Max(width), layout.Lines.Count * SavePromptLayout.LineHeight);
        Instruction = AddText(
            layout.Lines, SavePromptLayout.InstructionFor(name), at, SavePromptLayout.FontSize, SavePromptLayout.LineHeight, ThemeKeys.BoxInstruction);

        AddButton(Strings.ButtonSave, layout.Buttons[0], ButtonFontSize, isCancel: false, () => Answer = SaveAnswer.Save);
        AddButton(Strings.ButtonDontSave, layout.Buttons[1], ButtonFontSize, isCancel: false, () => Answer = SaveAnswer.DontSave);
        AddButton(Strings.ButtonCancel, layout.Buttons[2], ButtonFontSize, isCancel: true, () => Answer = SaveAnswer.Cancel);
    }

    /// <summary>The answer; Cancel until a button is pressed.</summary>
    internal SaveAnswer Answer { get; private set; } = SaveAnswer.Cancel;

    /// <summary>The instruction.</summary>
    internal TextBlock Instruction { get; }
}
