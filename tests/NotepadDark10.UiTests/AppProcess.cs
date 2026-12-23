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
using System.IO;
using System.Reflection;
using System.Windows.Automation;

namespace NotepadDark10.UiTests;

/// <summary>
/// The real program, started for a <c>Category=Desktop</c> test: the NotepadDark10.exe this build
/// made, with <c>APPDATA</c> pointing at a new folder under %TEMP%, so that no test reads or
/// writes the owner's settings. Disposing it closes the program, or kills it after 5 s, and
/// deletes that folder.
/// </summary>
internal sealed class AppProcess : IDisposable
{
    /// <summary>How long the program may take to show its main window.</summary>
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

    /// <summary>How long it may take to end once asked to close.</summary>
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);

    /// <summary>How long a dialog may take to show; Windows' file dialogs are slow the first time.</summary>
    private static readonly TimeSpan DialogTimeout = TimeSpan.FromSeconds(10);

    private readonly Process process;
    private readonly string appData;

    /// <summary>Wraps a started program.</summary>
    /// <param name="process">The program's process.</param>
    /// <param name="appData">The folder its <c>APPDATA</c> points at, deleted on dispose.</param>
    /// <param name="mainWindow">Its main window, as UI Automation sees it.</param>
    private AppProcess(Process process, string appData, AutomationElement mainWindow)
    {
        this.process = process;
        this.appData = appData;
        MainWindow = mainWindow;
    }

    /// <summary>The program's main window, as UI Automation sees it.</summary>
    public AutomationElement MainWindow { get; }

    /// <summary>The full path of the NotepadDark10.exe this build made, written into this assembly at build time.</summary>
    public static string ExePath => typeof(AppProcess).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(a => a.Key == "NotepadDark10Exe").Value
        ?? throw new InvalidOperationException("The metadata NotepadDark10Exe has no value: see NotepadDark10.UiTests.csproj.");

    /// <summary>Starts the program and waits, up to 30 s, for its main window.</summary>
    /// <param name="line">What follows the program on its command line, as typed.</param>
    /// <returns>The started program; dispose it to close it.</returns>
    /// <exception cref="InvalidOperationException">The program ended before it showed a window.</exception>
    /// <exception cref="TimeoutException">No window showed within 30 s; the program is killed.</exception>
    public static AppProcess Start(string line = "")
    {
        string appData = Path.Combine(Path.GetTempPath(), "NotepadDark10.UiTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(appData);
        ProcessStartInfo info = new(ExePath, line) { UseShellExecute = false };
        info.Environment["APPDATA"] = appData;
        Process process = Process.Start(info) ?? throw new InvalidOperationException($"{ExePath} did not start.");
        try
        {
            return new AppProcess(process, appData, WaitForMainWindow(process));
        }
        catch
        {
            Stop(process);
            process.Dispose();
            DeleteFolder(appData);
            throw;
        }
    }

    /// <summary>Waits, up to 10 s, for a window of the program over its main one: a message box, the save prompt, or one of Windows' dialogs.</summary>
    /// <param name="title">Its title.</param>
    /// <returns>The window.</returns>
    /// <exception cref="TimeoutException">None showed.</exception>
    public AutomationElement WaitForDialog(string title)
    {
        Stopwatch waited = Stopwatch.StartNew();
        while (waited.Elapsed < DialogTimeout)
        {
            if (FindDialog(title) is { } dialog)
            {
                return dialog;
            }

            Thread.Sleep(50);
        }

        throw new TimeoutException($"No window titled \"{title}\" showed within {DialogTimeout.TotalSeconds} s.");
    }

    /// <summary>The window of the program over its main one with a title.</summary>
    /// <param name="title">The title.</param>
    /// <returns>The window; null when there is none.</returns>
    public AutomationElement? FindDialog(string title)
    {
        // UI Automation shows an owned window under its owner, one under another dialog included.
        AndCondition titled = new(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
            new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id),
            new PropertyCondition(AutomationElement.NameProperty, title));
        return MainWindow.FindFirst(TreeScope.Descendants, titled);
    }

    /// <summary>Presses a button of a window through UI Automation, wherever the keyboard and the mouse are.</summary>
    /// <param name="dialog">The window.</param>
    /// <param name="button">The button's name.</param>
    public static void Press(AutomationElement dialog, string button) =>
        ((InvokePattern)dialog.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
            new PropertyCondition(AutomationElement.NameProperty, button))).GetCurrentPattern(InvokePattern.Pattern)).Invoke();

    /// <summary>Waits, up to 10 s, for the main window's title.</summary>
    /// <param name="title">The title.</param>
    /// <exception cref="TimeoutException">It has another.</exception>
    public void WaitForTitle(string title) =>
        WaitFor(() => MainWindow.Current.Name == title, $"The window is titled \"{title}\"");

    /// <summary>Waits, up to 10 s, for something to hold.</summary>
    /// <param name="holds">Whether it does by now.</param>
    /// <param name="what">What it is, for the error.</param>
    /// <exception cref="TimeoutException">It does not.</exception>
    public void WaitFor(Func<bool> holds, string what)
    {
        Stopwatch waited = Stopwatch.StartNew();
        while (!holds())
        {
            if (waited.Elapsed > DialogTimeout)
            {
                throw new TimeoutException($"Not so within {DialogTimeout.TotalSeconds} s: {what}. The window's title is \"{MainWindow.Current.Name}\".");
            }

            Thread.Sleep(50);
        }
    }

    /// <summary>Waits, up to 10 s, for the process New Window starts, and for its window.</summary>
    /// <returns>The other program; dispose it too.</returns>
    /// <exception cref="TimeoutException">None started.</exception>
    public AppProcess WaitForNewWindow()
    {
        Process? started = null;
        WaitFor(
            () => (started ??= Process.GetProcessesByName(process.ProcessName).FirstOrDefault(p => p.Id != process.Id && p.StartTime > process.StartTime)) is not null,
            "a second process runs");
        return new AppProcess(started!, appData, WaitForMainWindow(started!));
    }

    /// <summary>Waits, up to 5 s, for the program to end.</summary>
    /// <returns>Whether it has.</returns>
    public bool WaitForExit() => process.WaitForExit(CloseTimeout);

    /// <summary>
    /// Closes the program as its close button would, answering the save prompt with Don't Save,
    /// kills it if it is still running after 5 s, and deletes its <c>APPDATA</c> folder.
    /// </summary>
    public void Dispose()
    {
        try
        {
            if (!process.HasExited)
            {
                process.CloseMainWindow();
                Stopwatch waited = Stopwatch.StartNew();
                while (!process.WaitForExit(100) && waited.Elapsed < CloseTimeout)
                {
                    GiveUpChanges();
                }

                Stop(process);
            }
        }
        finally
        {
            process.Dispose();
            DeleteFolder(appData);
        }
    }

    /// <summary>Presses Don't Save when the save prompt shows.</summary>
    private void GiveUpChanges()
    {
        try
        {
            if (FindDialog("Notepad Dark for Windows 10") is { } prompt)
            {
                Press(prompt, "Don't Save");
            }
        }
        catch (Exception e) when (e is ElementNotAvailableException or NullReferenceException or InvalidOperationException)
        {
            // The window went away meanwhile, or it is a message box: the program is killed in the end.
        }
    }

    /// <summary>Looks for the process's top-level window every 100 ms, up to <see cref="StartTimeout"/>.</summary>
    /// <param name="process">The started program.</param>
    /// <returns>Its first top-level window.</returns>
    private static AutomationElement WaitForMainWindow(Process process)
    {
        PropertyCondition ofTheProcess = new(AutomationElement.ProcessIdProperty, process.Id);
        Stopwatch waited = Stopwatch.StartNew();
        while (waited.Elapsed < StartTimeout)
        {
            if (process.HasExited)
            {
                throw new InvalidOperationException($"NotepadDark10.exe ended with code {process.ExitCode} before it showed a window.");
            }

            AutomationElement? window = AutomationElement.RootElement.FindFirst(TreeScope.Children, ofTheProcess);
            if (window is not null)
            {
                return window;
            }

            Thread.Sleep(100);
        }

        throw new TimeoutException($"NotepadDark10.exe showed no window within {StartTimeout.TotalSeconds} s.");
    }

    /// <summary>Kills the process and what it started, if it still runs, and waits for it to end.</summary>
    /// <param name="process">The program's process.</param>
    private static void Stop(Process process)
    {
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
        }
    }

    /// <summary>Deletes a folder and its files; one still held open is left for %TEMP%'s own cleanup.</summary>
    /// <param name="folder">The folder's full path.</param>
    private static void DeleteFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
