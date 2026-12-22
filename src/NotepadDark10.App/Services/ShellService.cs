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

using System.Diagnostics;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Services;

/// <summary>Windows' shell: the default browser, and the program started again.</summary>
public sealed class ShellService : IShell
{
    /// <inheritdoc/>
    public void OpenUrl(string address)
    {
        // Windows opens the address in the default browser; the program waits for nothing.
        using Process? started = Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
    }

    /// <inheritdoc/>
    public void StartNewWindow()
    {
        string program = Environment.ProcessPath ?? throw new InvalidOperationException("The program's path is not known.");
        using Process? started = Process.Start(new ProcessStartInfo(program) { UseShellExecute = false });
    }
}
