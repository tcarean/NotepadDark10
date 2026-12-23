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

using System.ComponentModel;
using System.Diagnostics;
using NotepadDark10.App.Interop;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Services;

/// <summary>
/// Windows' shell: the default browser, the program started again, and the recent files. What
/// Windows fails to start is left at that: the window stays, with its text.
/// </summary>
/// <param name="program">The program New Window starts; null when its path is not known.</param>
public sealed class ShellService(string? program) : IShell
{
    /// <summary>Makes the shell of this program, which New Window starts again.</summary>
    public ShellService()
        : this(Environment.ProcessPath)
    {
    }

    /// <inheritdoc/>
    public void OpenUrl(string address)
    {
        // Windows opens the address in the default browser; the program waits for nothing.
        Start(new ProcessStartInfo(address) { UseShellExecute = true });
    }

    /// <inheritdoc/>
    public void StartNewWindow()
    {
        if (program is not null)
        {
            Start(new ProcessStartInfo(program) { UseShellExecute = false });
        }
    }

    /// <inheritdoc/>
    public void AddToRecentFiles(string path) => Shell32.AddToRecentFiles(path);

    /// <summary>
    /// Starts a process and lets it run; a failure to start it (no browser for the address, the
    /// program moved away) does nothing, so that it never ends this program and its text.
    /// </summary>
    /// <param name="start">What to start.</param>
    private static void Start(ProcessStartInfo start)
    {
        try
        {
            using Process? started = Process.Start(start);
        }
        catch (Win32Exception)
        {
            // Windows started nothing; .NET asked it to show no message of its own.
        }
    }
}
