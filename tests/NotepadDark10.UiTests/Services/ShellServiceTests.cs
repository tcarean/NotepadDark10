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

using System.IO;
using NotepadDark10.App.Services;
using Xunit;

namespace NotepadDark10.UiTests.Services;

/// <summary>
/// The shell when Windows starts nothing, as with a browser that fails to start or a program moved
/// away: nothing leaves the service, so the window stays with its text. A path nothing is at makes
/// Windows fail without a dialog. No window: it runs in the gate.
/// </summary>
public sealed class ShellServiceTests
{
    /// <summary>A path nothing is at.</summary>
    private static readonly string Nowhere = Path.Combine(Path.GetTempPath(), "NotepadDark10.Tests", Guid.NewGuid().ToString("N"), "nothing");

    [Fact]
    public void R034_AnAddressWindowsCannotOpen_EndsNothing()
    {
        Assert.Null(Record.Exception(() => new ShellService().OpenUrl(Nowhere)));
    }

    [Fact]
    public void R021_AProgramWindowsCannotStart_EndsNothing()
    {
        Assert.Null(Record.Exception(() => new ShellService(Nowhere).StartNewWindow()));
    }
}
