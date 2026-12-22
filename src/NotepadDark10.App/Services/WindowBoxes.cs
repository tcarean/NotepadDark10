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
using System.Windows.Interop;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Windows;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Services;

/// <summary>Shows the program's own message boxes and save prompt over a window, which takes no input meanwhile.</summary>
/// <param name="owner">The window; not shown yet, it owns nothing.</param>
internal sealed class WindowBoxes(Window owner) : IMessageBoxes, ISavePrompt
{
    /// <inheritdoc/>
    public MessageButton Show(Message message)
    {
        MessageBoxWindow window = new(message);
        User32.MessageBeep(message.Icon switch
        {
            MessageIcon.Warning => User32.SoundWarning,
            MessageIcon.Information => User32.SoundInformation,
            _ => User32.SoundDefault,
        });
        ShowOver(window);
        return window.Answer;
    }

    /// <inheritdoc/>
    public SaveAnswer Ask(string name)
    {
        SavePromptWindow window = new(name);
        ShowOver(window);
        return window.Answer;
    }

    /// <summary>Shows a box until it is answered.</summary>
    /// <param name="window">The box.</param>
    private void ShowOver(BoxWindow window)
    {
        // WPF refuses as an owner a window that was never shown.
        if (new WindowInteropHelper(owner).Handle != 0)
        {
            window.Owner = owner;
        }

        window.ShowDialog();
    }
}
