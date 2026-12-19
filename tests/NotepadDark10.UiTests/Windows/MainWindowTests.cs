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

using NotepadDark10.App.Windows;
using Xunit;

namespace NotepadDark10.UiTests.Windows;

/// <summary>The main window, built on the STA thread and never shown.</summary>
[Collection(OnStaThread.Name)]
public class MainWindowTests
{
    [Fact]
    public void MainWindow_HasTheUntitledTitle()
    {
        string title = Ui.Run(() =>
        {
            MainWindow window = new();
            try
            {
                return window.Title;
            }
            finally
            {
                window.Close();
            }
        });

        Assert.Equal("Untitled - Notepad Dark for Windows 10", title);
    }
}
