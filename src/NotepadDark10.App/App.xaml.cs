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
using System.Windows.Threading;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Windows;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App;

/// <summary>
/// The application: it opens the main window at start, with the file of the command line, and ends
/// when that window closes (App.xaml), or when Windows ends the session and the window lets it.
/// </summary>
public partial class App : Application
{
    /// <summary>Makes the application; a file it can no longer read ends in a message, not in the program's end.</summary>
    public App() => DispatcherUnhandledException += OnUnhandledException;

    /// <summary>
    /// Shows the main window and opens the file of the command line in it (R-023). Asked to print, the
    /// program ends at once, without a window, until stage 18 of the plan prints.
    /// </summary>
    /// <param name="e">The arguments, not used: Windows has the line as it was typed.</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        StartRequest request = CommandLine.Parse(Kernel32.GetCommandLine());
        if (request.Action is StartAction.Print or StartAction.PrintTo)
        {
            Shutdown();
            return;
        }

        MainWindow window = new();
        MainWindow = window;
        window.Show();
        window.Model.StartWith(request);
    }

    /// <summary>Asks the window before the session ends, which it may hold to save its changes (R-026).</summary>
    /// <param name="e">Cancelled to hold the session.</param>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        e.Cancel = e.Cancel || (MainWindow is MainWindow window && !window.ConfirmSessionEnd());
    }

    /// <summary>
    /// Tells the user of a file that a key or a command could not read (R-078), and the window goes on:
    /// the editor has done the whole of an edit or nothing of it (docs/design/editing.md), and the view
    /// shows the text it has. Any other error ends the program.
    /// </summary>
    /// <param name="sender">The dispatcher.</param>
    /// <param name="e">The error.</param>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) =>
        e.Handled = MainWindow is MainWindow window && window.Model.ReportReadError(e.Exception);
}
