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
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using Xunit;

namespace NotepadDark10.UiTests.Desktop;

/// <summary>
/// The real program opening, saving and closing files through Windows' dialogs, its own message
/// boxes and the save prompt: outside the gate (Category=Desktop). The files are in a folder under
/// %TEMP%.
/// </summary>
[Trait("Category", "Desktop")]
public sealed partial class FileFlowTests : IDisposable
{
    private const string Program = "Notepad Dark for Windows 10";
    private const string Title = " - " + Program;
    private const ushort Control = 0x11;
    private const ushort Escape = 0x1B;
    private const ushort End = 0x23;

    /// <summary>WM_QUERYENDSESSION, and the ENDSESSION_LOGOFF of its second parameter.</summary>
    private const uint QueryEndSession = 0x0011;
    private static readonly nint LogOff = unchecked((nint)0x80000000);

    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.UiTests", Guid.NewGuid().ToString("N"));

    /// <summary>Makes the folder.</summary>
    public FileFlowTests() => Directory.CreateDirectory(folder);

    /// <summary>Called for each window of a process.</summary>
    /// <param name="window">The window.</param>
    /// <param name="parameter">Unused.</param>
    /// <returns>True to go on.</returns>
    private delegate bool WindowFound(nint window, nint parameter);

    /// <summary>Deletes the folder.</summary>
    public void Dispose()
    {
        foreach (string file in Directory.GetFiles(folder))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }

    /// <summary>
    /// Text is typed and saved through Save As, changed and given up at the save prompt, then opened
    /// again through Ctrl+O and saved with Ctrl+S; the file's bytes say what was saved each time.
    /// </summary>
    [Fact]
    public void R025_TextIsSaved_GivenUpAtThePrompt_AndOpenedAgain()
    {
        string path = Path.Combine(folder, "list.txt");
        using (AppProcess program = AppProcess.Start())
        {
            DesktopInput input = DesktopInput.To(program.MainWindow);
            input.Type("alpha");
            Assert.Equal("*Untitled" + Title, program.MainWindow.Current.Name);
            input.Press('S', Control);
            AutomationElement dialog = program.WaitForDialog("Save As");
            Assert.Equal("*.txt", NameBox(dialog).Current.Value);
            Choose(dialog, path, "Save");
            WaitForTitle(program, "list.txt" + Title);
            Assert.Equal("alpha"u8.ToArray(), File.ReadAllBytes(path));

            input = DesktopInput.To(program.MainWindow);
            input.Type("beta");
            Assert.Equal("*list.txt" + Title, program.MainWindow.Current.Name);
            input.Press('W', Control);
            AppProcess.Press(program.WaitForDialog(Program), "Don't Save");
            Assert.True(program.WaitForExit(), "the program goes on after Don't Save");
        }

        Assert.Equal("alpha"u8.ToArray(), File.ReadAllBytes(path));
        using (AppProcess program = AppProcess.Start())
        {
            DesktopInput input = DesktopInput.To(program.MainWindow);
            input.Press('O', Control);
            Choose(program.WaitForDialog("Open"), path, "Open");
            WaitForTitle(program, "list.txt" + Title);
            input = DesktopInput.To(program.MainWindow);
            input.Press(End, Control);
            input.Type("!");
            input.Press('S', Control);
            WaitForTitle(program, "list.txt" + Title);
        }

        Assert.Equal("alpha!"u8.ToArray(), File.ReadAllBytes(path));
    }

    /// <summary>R-030's example, the read-only file; then Save As over a file the user may not write, which shows string 26.</summary>
    [Fact]
    public void R030_AFileThatCannotBeWritten_OpensSaveAs_AndOnceChosenShowsString26()
    {
        string readOnly = Write("ro.txt", "alpha"u8);
        string denied = Write("denied.txt", "old"u8);
        File.SetAttributes(readOnly, FileAttributes.ReadOnly);
        using (new DeniedToWrite(denied))
        {
            using AppProcess program = Opened(readOnly);
            DesktopInput input = DesktopInput.To(program.MainWindow);
            input.Type("x");
            input.Press('S', Control);
            AutomationElement dialog = program.WaitForDialog("Save As");
            Assert.Equal("ro.txt", NameBox(dialog).Current.Value);
            Choose(dialog, denied, "Save");
            program.PressWhenShown("Yes");

            AutomationElement box = program.WaitForDialog(Program);
            Assert.Equal(
                $"{denied}\nYou do not have permission to open this file. See the owner of the file or an administrator to obtain permission.",
                TextOf(box));
            AppProcess.Press(box, "OK");
            WaitForTitle(program, "*ro.txt" + Title);
        }

        Assert.Equal(("alpha", "old"), (File.ReadAllText(readOnly), File.ReadAllText(denied)));
    }

    /// <summary>
    /// The save prompt and a message box have the frame of Notepad's and open where Notepad's do,
    /// the prompt as large; how large a message box is, its text decides, and the tests in the gate
    /// check. Esc answers both.
    /// </summary>
    [Fact]
    public void R006_TheBoxes_AreFramedAndPlacedAsNotepads()
    {
        string denied = Write("denied.txt", "old"u8);
        using AppProcess program = AppProcess.Start();
        DesktopInput input = DesktopInput.To(program.MainWindow);
        input.Place(100, 100, 800, 600);
        input.Type("a");
        input.Press('N', Control);
        Size prompt = Check(program.WaitForDialog(Program), "notepad-save-prompt-untitled.json", new Vector(-8, -51));
        Assert.Equal(Fixtures.Size(Fixtures.Read("notepad-save-prompt-untitled.json").GetProperty("windowRect")), prompt);

        using (new DeniedToWrite(denied))
        {
            DesktopInput.To(program.MainWindow).Press('S', Control);
            Choose(program.WaitForDialog("Save As"), denied, "Save");
            program.PressWhenShown("Yes");
            Check(program.WaitForDialog(Program), "notepad-msg-26.json", new Vector(8, 11));
        }

        Assert.Equal("*Untitled" + Title, program.MainWindow.Current.Name);

        Size Check(AutomationElement box, string fixture, Vector offCentre)
        {
            JsonElement notepads = Fixtures.Read(fixture);
            Vector frame = (Point)Fixtures.Size(notepads.GetProperty("windowRect")) - (Point)Fixtures.Size(notepads.GetProperty("clientSize"));
            nint handle = box.Current.NativeWindowHandle;
            GetWindowRect(handle, out Rectangle ours);
            GetClientRect(handle, out Rectangle client);
            Size size = new(ours.Right - ours.Left, ours.Bottom - ours.Top);
            Assert.Equal(frame, new Vector(size.Width - client.Right, size.Height - client.Bottom));

            // The window at 100,100 is on the primary monitor.
            double left = ((SystemParameters.PrimaryScreenWidth - size.Width) / 2) + offCentre.X;
            double top = ((SystemParameters.PrimaryScreenHeight - size.Height) / 2) + offCentre.Y;
            Assert.InRange(ours.Left, left - 2, left + 2);
            Assert.InRange(ours.Top, top - 2, top + 2);
            DesktopInput.To(box).Press(Escape);
            for (int i = 0; i < 50 && program.FindDialog(Program) is not null; i++)
            {
                Thread.Sleep(50);
            }

            Assert.Null(program.FindDialog(Program));
            return size;
        }
    }

    /// <summary>Windows asks each window before the session ends: Cancel at the prompt holds the session, Don't Save lets it end, and the program with it.</summary>
    [Fact]
    public async Task R026_TheSessionEnding_WaitsForThePrompt()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput.To(program.MainWindow).Type("a");
        int id = program.MainWindow.Current.ProcessId;

        Task<bool> ending = Task.Run(() => MayEndSession(id));
        AppProcess.Press(program.WaitForDialog(Program), "Cancel");
        Assert.False(await ending);
        Assert.Equal("*Untitled" + Title, program.MainWindow.Current.Name);

        ending = Task.Run(() => MayEndSession(id));
        AppProcess.Press(program.WaitForDialog(Program), "Don't Save");
        Assert.True(await ending);
        Assert.True(program.WaitForExit(), "the program goes on after the session's end");
    }

    /// <summary>R-078's example: a file held open and cut short by another program; the window stays, with what was typed.</summary>
    [Fact]
    public void R078_AHeldFileCutShort_IsTold_AndTheWindowStays()
    {
        string log = Path.Combine(folder, "big.log");
        byte[] block = Encoding.ASCII.GetBytes(string.Concat(Enumerable.Repeat("a line of a log, sixty-four characters with its line end ......\n", 16384)));
        using (FileStream stream = File.Create(log))
        {
            for (int i = 0; i < 300; i++)
            {
                stream.Write(block);
            }
        }

        using AppProcess program = Opened(log);
        DesktopInput input = DesktopInput.To(program.MainWindow);
        input.Type("x");
        Thread.Sleep(3000); // The scan of its lines ends.
        using (FileStream cut = new(log, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
        {
            cut.SetLength(0);
        }

        input.Press(End, Control);
        AutomationElement box = program.WaitForDialog(Program);
        Assert.Equal("Reached the end of the file.", TextOf(box));
        AppProcess.Press(box, "OK");
        Thread.Sleep(500);
        Assert.Null(program.FindDialog(Program));
        Assert.Equal("*big.log" + Title, program.MainWindow.Current.Name);
    }

    /// <summary>Starts the program and opens a file through its Open dialog.</summary>
    private static AppProcess Opened(string path)
    {
        AppProcess program = AppProcess.Start();
        try
        {
            DesktopInput.To(program.MainWindow).Press('O', Control);
            Choose(program.WaitForDialog("Open"), path, "Open");
            WaitForTitle(program, Path.GetFileName(path) + Title);
            return program;
        }
        catch
        {
            program.Dispose();
            throw;
        }
    }

    /// <summary>Puts a path in the name box of one of Windows' file dialogs and presses its button.</summary>
    private static void Choose(AutomationElement dialog, string path, string button)
    {
        NameBox(dialog).SetValue(path);
        ((InvokePattern)dialog.FindFirst(TreeScope.Children, new AndCondition(
            new PropertyCondition(AutomationElement.AutomationIdProperty, "1"),
            new PropertyCondition(AutomationElement.NameProperty, button))).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    }

    /// <summary>The name box of a file dialog: 1001 in Save As, 1148 in Open.</summary>
    private static ValuePattern NameBox(AutomationElement dialog)
    {
        AndCondition edit = new(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
            new OrCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1001"),
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1148")));
        for (int i = 0; ; i++)
        {
            // The dialog shows before its controls are there.
            if (dialog.FindFirst(TreeScope.Descendants, edit) is { } box)
            {
                return (ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern);
            }

            Assert.True(i < 50, "the dialog shows no name box");
            Thread.Sleep(100);
        }
    }

    /// <summary>The text of a message box.</summary>
    private static string TextOf(AutomationElement box) =>
        box.FindFirst(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Current.Name;

    /// <summary>Waits, up to 10 s, for the main window's title.</summary>
    private static void WaitForTitle(AppProcess program, string title)
    {
        for (int i = 0; i < 100 && program.MainWindow.Current.Name != title; i++)
        {
            Thread.Sleep(100);
        }

        Assert.Equal(title, program.MainWindow.Current.Name);
    }

    /// <summary>Asks a process's windows whether the session may end, as Windows does, until one says no.</summary>
    private static bool MayEndSession(int processId)
    {
        List<nint> windows = [];
        EnumWindows(
            (window, unused) =>
            {
                _ = GetWindowThreadProcessId(window, out int owner);
                if (owner == processId)
                {
                    windows.Add(window);
                }

                return true;
            },
            0);
        foreach (nint window in windows)
        {
            // A window that is gone by now, as the program ends, answers nothing.
            if (SendMessageTimeout(window, QueryEndSession, 0, LogOff, 0, 15000, out nint may) != 0 && may == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes a file in the folder.</summary>
    /// <returns>Its path.</returns>
    private string Write(string name, ReadOnlySpan<byte> bytes)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Rectangle rectangle);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetClientRect(nint window, out Rectangle rectangle);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumWindows(WindowFound found, nint parameter);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out int processId);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    private static partial nint SendMessageTimeout(nint window, uint message, nint w, nint l, uint flags, uint milliseconds, out nint result);

    /// <summary>Denies the user writing to a file until disposed.</summary>
    private sealed class DeniedToWrite : IDisposable
    {
        private readonly FileSystemAccessRule rule = new(WindowsIdentity.GetCurrent().User!, FileSystemRights.WriteData, AccessControlType.Deny);
        private readonly FileInfo file;

        public DeniedToWrite(string path)
        {
            file = new FileInfo(path);
            FileSecurity security = file.GetAccessControl();
            security.AddAccessRule(rule);
            file.SetAccessControl(security);
        }

        public void Dispose()
        {
            FileSecurity security = file.GetAccessControl();
            security.RemoveAccessRule(rule);
            file.SetAccessControl(security);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
