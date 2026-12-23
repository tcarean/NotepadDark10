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

using System.Windows.Automation;
using Xunit;

namespace NotepadDark10.UiTests.Desktop;

/// <summary>What the desktop tests do in Windows' file dialogs and the program's message boxes, through UI Automation and the keyboard.</summary>
internal static class FileDialogs
{
    private const ushort End = 0x23;

    /// <summary>
    /// Puts a path in the name box of a file dialog and presses its button. The last character is
    /// typed: the dialog is not told of a text UI Automation sets, and Save As, given a file, then
    /// saves under that file's name in the folder it shows, the user's own.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="path">The path.</param>
    /// <param name="button">The button that ends it, <c>Open</c> or <c>Save</c>.</param>
    public static void Choose(AutomationElement dialog, string path, string button)
    {
        AutomationElement box = NameEdit(dialog);
        ValuePattern name = (ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern);
        name.SetValue(path[..^1]);
        DesktopInput keys = DesktopInput.To(dialog);
        box.SetFocus();
        keys.Press(End);
        keys.Type(path[^1..]);
        keys.Settle();
        Assert.Equal(path, name.Current.Value);
        ((InvokePattern)dialog.FindFirst(TreeScope.Children, new AndCondition(
            new PropertyCondition(AutomationElement.AutomationIdProperty, "1"),
            new PropertyCondition(AutomationElement.NameProperty, button))).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    }

    /// <summary>The text of a file dialog's name box, once the dialog has its controls.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>Its text, to read; <see cref="Choose"/> says why not to set it.</returns>
    public static ValuePattern NameBox(AutomationElement dialog) => (ValuePattern)NameEdit(dialog).GetCurrentPattern(ValuePattern.Pattern);

    /// <summary>The name box of a file dialog, 1001 in Save As and 1148 in Open, once the dialog has its controls.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The box.</returns>
    private static AutomationElement NameEdit(AutomationElement dialog)
    {
        AndCondition edit = new(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
            new OrCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1001"),
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1148")));
        for (int i = 0; ; i++)
        {
            // The dialog shows before its controls are there.
            if (dialog.FindFirst(TreeScope.Descendants, edit) is { } box)
            {
                return box;
            }

            Assert.True(i < 50, "the dialog shows no name box");
            Thread.Sleep(100);
        }
    }

    /// <summary>The text of a message box.</summary>
    /// <param name="box">The box.</param>
    /// <returns>The text, whole.</returns>
    public static string TextOf(AutomationElement box) =>
        box.FindFirst(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Current.Name;
}
