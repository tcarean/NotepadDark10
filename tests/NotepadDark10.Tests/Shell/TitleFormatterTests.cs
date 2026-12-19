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

using NotepadDark10.Core.Shell;
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>The window's title, R-004: the three titles of its example.</summary>
public class TitleFormatterTests
{
    [Fact]
    public void R004_ANewWindow_IsTitledUntitled()
    {
        Assert.Equal("Untitled - Notepad Dark for Windows 10", TitleFormatter.Format(modified: false, fileName: null));
    }

    [Fact]
    public void R004_AfterTypingInANewWindow_TheTitleStartsWithAStar()
    {
        Assert.Equal("*Untitled - Notepad Dark for Windows 10", TitleFormatter.Format(modified: true, fileName: null));
    }

    [Fact]
    public void R004_AfterSavingAsCNotesListTxt_TheTitleIsTheFileNameWithoutItsFolder()
    {
        Assert.Equal("list.txt - Notepad Dark for Windows 10", TitleFormatter.Format(modified: false, fileName: @"C:\Notes\list.txt"));
    }
}
