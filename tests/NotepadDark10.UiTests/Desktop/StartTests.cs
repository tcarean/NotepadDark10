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

using Xunit;

namespace NotepadDark10.UiTests.Desktop;

/// <summary>The real program, started on the desktop: outside the gate (Category=Desktop).</summary>
[Trait("Category", "Desktop")]
public class StartTests
{
    [Fact]
    public void R004_TheStartedProgramShowsTheUntitledTitle()
    {
        using AppProcess program = AppProcess.Start();

        Assert.Equal("Untitled - Notepad Dark for Windows 10", program.MainWindow.Current.Name);
    }
}
