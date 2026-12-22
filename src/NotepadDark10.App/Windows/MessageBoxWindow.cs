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
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Windows;

/// <summary>A message box laid out as Windows lays out Notepad's (R-006, R-015).</summary>
internal sealed class MessageBoxWindow : BoxWindow
{
    /// <summary>Makes the box of a message.</summary>
    /// <param name="message">The message.</param>
    public MessageBoxWindow(Message message)
        : base(message.Caption, new Vector(8, 11))
    {
        Answer = message.EscapeAnswer;
        MessageBoxLayout layout = MessageBoxLayout.For(message, WidthIn(MessageBoxLayout.FontSize));
        SetClient(layout.Width, layout.Height, MessageBoxLayout.StripHeight);
        if (layout.Icon is { } icon)
        {
            IconImage = new Image { Source = IconOf(message.Icon) };
            Place(IconImage, icon);
        }

        Text = AddText(layout.Lines, message.Text, layout.Text, MessageBoxLayout.FontSize, MessageBoxLayout.LineHeight, ThemeKeys.BoxText);
        for (int i = 0; i < message.Buttons.Count; i++)
        {
            MessageButton button = message.Buttons[i];
            AddButton(
                Message.TextOf(button), layout.Buttons[i], MessageBoxLayout.FontSize, button == message.EscapeAnswer, () => Answer = button);
        }
    }

    /// <summary>The button pressed, or what Esc answers until one is.</summary>
    internal MessageButton Answer { get; private set; }

    /// <summary>The text.</summary>
    internal TextBlock Text { get; }

    /// <summary>The icon; null when the message has none.</summary>
    internal Image? IconImage { get; }

    /// <summary>Windows' own icon, 32 x 32 px.</summary>
    /// <param name="icon">Which.</param>
    /// <returns>Its picture; null when Windows gives none.</returns>
    private static BitmapSource? IconOf(MessageIcon icon)
    {
        nint handle = Shell32.GetStockIcon(icon == MessageIcon.Warning ? Shell32.StockWarning : Shell32.StockInformation);
        if (handle == 0)
        {
            return null;
        }

        try
        {
            return Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        }
        finally
        {
            User32.DestroyIcon(handle);
        }
    }
}
