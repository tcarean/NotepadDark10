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
using System.Windows.Input;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Services;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;

namespace NotepadDark10.App.Windows;

/// <summary>The main window: for now the text area on a new text, under the title of a new window (R-004).</summary>
public partial class MainWindow : Window
{
    /// <summary>Creates the window, titled as a new, untitled text with no changes.</summary>
    public MainWindow()
    {
        InitializeComponent();
        Title = TitleFormatter.Format(modified: false, fileName: null);
        TextHost.Attach(new Editor(TextDocument.CreateEmpty(Kernel32.GetAnsiCodePage())), new WpfClipboard());
        FocusManager.SetFocusedElement(this, TextHost.TextArea);
    }
}
