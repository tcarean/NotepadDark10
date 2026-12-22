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

namespace NotepadDark10.Core.Shell;

/// <summary>The icon of a message box, whose sound Windows plays as it opens.</summary>
public enum MessageIcon
{
    /// <summary>None.</summary>
    None,

    /// <summary>The exclamation mark on a yellow triangle.</summary>
    Warning,

    /// <summary>The <c>i</c> on a blue circle.</summary>
    Information,
}

/// <summary>A button of a message box, and the answer it gives.</summary>
public enum MessageButton
{
    /// <summary><c>OK</c>.</summary>
    Ok,

    /// <summary><c>Cancel</c>.</summary>
    Cancel,

    /// <summary><c>&amp;Yes</c>.</summary>
    Yes,

    /// <summary><c>&amp;No</c>.</summary>
    No,
}

/// <summary>A message box as Notepad shows it (<c>docs/notepad-reference.md</c>, "Message boxes"); <see cref="Messages"/> makes them.</summary>
/// <param name="Caption">The window's title.</param>
/// <param name="Text">The text, a line break as <c>\n</c>.</param>
/// <param name="Icon">The icon.</param>
/// <param name="Buttons">The buttons from the left; the first is the default one.</param>
public sealed record Message(string Caption, string Text, MessageIcon Icon, IReadOnlyList<MessageButton> Buttons)
{
    /// <summary>
    /// What Esc and the close button answer: Cancel, or the only button of a box that has one, as
    /// in Windows' message boxes.
    /// </summary>
    public MessageButton EscapeAnswer => Buttons.Contains(MessageButton.Cancel) ? MessageButton.Cancel : Buttons[0];

    /// <summary>The text of a button.</summary>
    /// <param name="button">The button.</param>
    /// <returns>Its text, <c>&amp;</c> before the access key.</returns>
    public static string TextOf(MessageButton button) => button switch
    {
        MessageButton.Ok => Strings.ButtonOk,
        MessageButton.Yes => Strings.ButtonYes,
        MessageButton.No => Strings.ButtonNo,
        _ => Strings.ButtonCancel,
    };
}

/// <summary>Shows message boxes over the window that asks; the App draws them, the tests answer them.</summary>
public interface IMessageBoxes
{
    /// <summary>Shows a message and waits for its answer.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The button pressed, or <see cref="Message.EscapeAnswer"/>.</returns>
    MessageButton Show(Message message);
}
