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
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using Xunit;

namespace NotepadDark10.UiTests.Desktop;

/// <summary>
/// The real program with Windows' Open and Save As dialogs and their Encoding list, started from
/// the command line and by New Window: outside the gate (Category=Desktop). The files are in a folder
/// under %TEMP%.
/// </summary>
[Trait("Category", "Desktop")]
public sealed class FileDialogTests : IDisposable
{
    private const string Title = " - Notepad Dark for Windows 10";
    private const ushort Control = 0x11;
    private const ushort Shift = 0x10;

    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.UiTests", Guid.NewGuid().ToString("N"));

    /// <summary>Makes the folder.</summary>
    public FileDialogTests() => Directory.CreateDirectory(folder);

    /// <summary>Deletes the folder.</summary>
    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>
    /// The Encoding list and its label, the boxes and the buttons stand in both dialogs where they do in
    /// Notepad's, and hold the same; Open starts on Auto-Detect, Save As on the text's encoding and <c>*.txt</c>.
    /// </summary>
    [Fact]
    public void R022_BothDialogs_HoldTheEncodingList_WhereNotepadsDo()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput.To(program.MainWindow).Press('O', Control);
        AutomationElement open = program.WaitForDialog("Open");
        CheckPlaces(open, "notepad-open.json");
        Assert.Equal(
            ["Auto-Detect", "ANSI", "UTF-16 LE", "UTF-16 BE", "UTF-8", "UTF-8 with BOM"], Items(Box(open, "Encoding:"), out string selected));
        Assert.Equal("Auto-Detect", selected);
        Assert.Equal(["Text Documents (*.txt)", "All Files  (*.*)"], Items(Box(open, "Files of type:"), out selected));
        Assert.Equal("Text Documents (*.txt)", selected);
        AppProcess.Press(open, "Cancel");

        DesktopInput.To(program.MainWindow).Press('S', Control, Shift);
        AutomationElement save = program.WaitForDialog("Save As");
        CheckPlaces(save, "notepad-save-as.json");
        Assert.Equal(["ANSI", "UTF-16 LE", "UTF-16 BE", "UTF-8", "UTF-8 with BOM"], Items(Box(save, "Encoding:"), out selected));
        Assert.Equal("UTF-8", selected);
        Assert.Equal("*.txt", FileDialogs.NameBox(save).Current.Value);
        AppProcess.Press(save, "Cancel");
    }

    /// <summary>A UTF-8 file opened as ANSI, the encoding chosen in the list; the status bar says so.</summary>
    [Fact]
    public void R022_TheEncodingChosenInOpen_IsTheFiles()
    {
        string path = Write("u8.txt", [0x61, 0xC3, 0xA9]);
        using AppProcess program = AppProcess.Start();
        DesktopInput.To(program.MainWindow).Press('O', Control);
        AutomationElement dialog = program.WaitForDialog("Open");
        Select(Box(dialog, "Encoding:"), "ANSI");
        FileDialogs.Choose(dialog, path, "Open");
        program.WaitForTitle("u8.txt" + Title);

        Assert.Equal(" ANSI", EncodingPart(program));
    }

    /// <summary>
    /// R-025's example: <c>ro</c>, typed under the first file type, becomes <c>ro.txt</c>; saved again in
    /// ANSI over itself, Windows asks to replace it and string 27 about the characters.
    /// </summary>
    [Fact]
    public void R025_SaveAs_AddsTxt_AndSavesInTheEncodingChosen()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput.To(program.MainWindow).Type("\u0103\u00EE\u0219");
        DesktopInput.To(program.MainWindow).Press('S', Control);
        FileDialogs.Choose(program.WaitForDialog("Save As"), Path.Combine(folder, "ro"), "Save");
        program.WaitForTitle("ro.txt" + Title);
        Assert.Equal("C483C3AEC899", Convert.ToHexString(File.ReadAllBytes(Path.Combine(folder, "ro.txt"))));

        DesktopInput.To(program.MainWindow).Press('S', Control, Shift);
        AutomationElement dialog = program.WaitForDialog("Save As");
        Assert.Equal("ro.txt", FileDialogs.NameBox(dialog).Current.Value);
        Select(Box(dialog, "Encoding:"), "ANSI");
        FileDialogs.Choose(dialog, Path.Combine(folder, "ro"), "Save");
        AppProcess.Press(program.WaitForDialog("Confirm Save As"), "Yes");
        AppProcess.Press(program.WaitForDialog("Notepad Dark for Windows 10"), "OK");
        program.WaitFor(() => EncodingPart(program) == " ANSI", "the text shows as ANSI");

        Assert.Equal("61EE3F", Convert.ToHexString(File.ReadAllBytes(Path.Combine(folder, "ro.txt"))));
        Assert.Equal("ro.txt" + Title, program.MainWindow.Current.Name);
    }

    /// <summary>A file whose extension Windows does not know, or that has none, is offered by its own name.</summary>
    [Theory]
    [InlineData("notes.bak")]
    [InlineData("hosts")]
    public void R025_SaveAs_OffersAFilesName_WithNothingAdded(string name)
    {
        string path = Write(name, "abc"u8);
        using AppProcess program = AppProcess.Start($"\"{path}\"");
        program.WaitForTitle(name + Title);

        DesktopInput.To(program.MainWindow).Press('S', Control, Shift);
        AutomationElement dialog = program.WaitForDialog("Save As");

        Assert.Equal(name, FileDialogs.NameBox(dialog).Current.Value);
        AppProcess.Press(dialog, "Cancel");
    }

    /// <summary>R-021's example: a second process with an empty window, the first as it was.</summary>
    [Fact]
    public void R021_NewWindow_IsAnotherProcess()
    {
        string path = Write("list.txt", "abc"u8);
        using AppProcess program = AppProcess.Start($"\"{path}\"");
        program.WaitForTitle("list.txt" + Title);

        DesktopInput.To(program.MainWindow).Press('N', Control, Shift);
        using AppProcess second = program.WaitForNewWindow();

        Assert.Equal(("list.txt" + Title, "Untitled" + Title), (program.MainWindow.Current.Name, second.MainWindow.Current.Name));
    }

    /// <summary>R-023's example, a path with spaces and no quotes, two of them together; and R-072's, with <c>/a</c>.</summary>
    [Fact]
    public void R023_AFileOfTheCommandLine_Opens_WithoutQuotesToo()
    {
        string path = Write("a  b.txt", [0x61, 0xC3, 0xA9]);
        using (AppProcess program = AppProcess.Start(path))
        {
            program.WaitForTitle("a  b.txt" + Title);
            Assert.Equal(" UTF-8", EncodingPart(program));
        }

        using (AppProcess program = AppProcess.Start($"/a \"{path}\""))
        {
            program.WaitForTitle("a  b.txt" + Title);
            Assert.Equal(" ANSI", EncodingPart(program));
        }
    }

    /// <summary>A file that is not there asks string 2 over the empty window; Cancel ends the program and Yes makes the file.</summary>
    [Fact]
    public void R023_AFileThatIsNotThere_AsksString2()
    {
        string path = Path.Combine(folder, "new.txt");
        string asked = $"Cannot find the {path} file.\n\nDo you want to create a new file?";
        using (AppProcess program = AppProcess.Start(path[..^4]))
        {
            AutomationElement box = program.WaitForDialog("Notepad Dark for Windows 10");
            Assert.Equal(("Untitled" + Title, asked), (program.MainWindow.Current.Name, FileDialogs.TextOf(box)));
            AppProcess.Press(box, "Cancel");
            Assert.True(program.WaitForExit(), "the program goes on after Cancel");
            Assert.False(File.Exists(path));
        }

        using (AppProcess program = AppProcess.Start(path))
        {
            AppProcess.Press(program.WaitForDialog("Notepad Dark for Windows 10"), "Yes");
            program.WaitForTitle("new.txt" + Title);
        }

        Assert.Equal(0, new FileInfo(path).Length);
    }

    /// <summary>Asked to print, the program ends at once, without a window, until stage 18 prints.</summary>
    [Fact]
    public void AskedToPrint_TheProgramEndsWithoutAWindow()
    {
        using Process program = Process.Start(new ProcessStartInfo(AppProcess.ExePath, $"/p {Write("list.txt", "abc"u8)}") { UseShellExecute = false })!;

        Assert.True(program.WaitForExit(TimeSpan.FromSeconds(10)), "the program goes on");
        Assert.Equal(0, program.ExitCode);
    }

    /// <summary>Checks that every control of a dialog's fixture stands where it does in Notepad's, within 2 px, in a dialog of the same size.</summary>
    private static void CheckPlaces(AutomationElement dialog, string fixture)
    {
        JsonElement notepads = Fixtures.Read(fixture);
        FileDialogs.NameBox(dialog);
        Rect window = dialog.Current.BoundingRectangle;
        JsonElement offset = notepads.GetProperty("clientOffsetInWindow");
        Point client = window.TopLeft + new Vector(offset[0].GetDouble(), offset[1].GetDouble());
        Assert.Equal(Fixtures.Size(notepads.GetProperty("windowRect")), window.Size);
        foreach (JsonElement control in notepads.GetProperty("controls").EnumerateArray())
        {
            string name = control.GetProperty("uiaName").GetString()!;
            ControlType type = control.GetProperty("type").GetString() switch
            {
                "ComboBox" => ControlType.ComboBox,
                "Text" => ControlType.Text,
                _ => ControlType.Button,
            };
            Rect ours = dialog.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                new PropertyCondition(AutomationElement.NameProperty, name))).Current.BoundingRectangle;
            ours.Offset(-client.X, -client.Y);
            Rect theirs = Fixtures.RectOf(control.GetProperty("rect"));
            Assert.True(
                Math.Abs(ours.X - theirs.X) <= 2 && Math.Abs(ours.Y - theirs.Y) <= 2 && Math.Abs(ours.Width - theirs.Width) <= 2 && Math.Abs(ours.Height - theirs.Height) <= 2,
                $"{fixture}, {name}: {ours}, in Notepad's {theirs}");
        }
    }

    /// <summary>A drop-down list of a dialog.</summary>
    private static AutomationElement Box(AutomationElement dialog, string name)
    {
        FileDialogs.NameBox(dialog);
        return dialog.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox),
            new PropertyCondition(AutomationElement.NameProperty, name)));
    }

    /// <summary>
    /// The items of a drop-down list, opened to read them and closed again, and the one selected,
    /// read before: in an open list the item under the mouse counts as selected.
    /// </summary>
    private static string[] Items(AutomationElement box, out string selected)
    {
        selected = ((SelectionPattern)box.GetCurrentPattern(SelectionPattern.Pattern)).Current.GetSelection().Single().Current.Name;
        ExpandCollapsePattern list = (ExpandCollapsePattern)box.GetCurrentPattern(ExpandCollapsePattern.Pattern);
        list.Expand();
        AutomationElement[] items =
        [
            .. box.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)).Cast<AutomationElement>(),
        ];
        string[] names = [.. items.Select(i => i.Current.Name)];
        list.Collapse();
        return names;
    }

    /// <summary>Selects an item of a drop-down list.</summary>
    private static void Select(AutomationElement box, string item)
    {
        ExpandCollapsePattern list = (ExpandCollapsePattern)box.GetCurrentPattern(ExpandCollapsePattern.Pattern);
        list.Expand();
        ((SelectionItemPattern)box.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
            new PropertyCondition(AutomationElement.NameProperty, item))).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        list.Collapse();
    }

    /// <summary>The encoding the status bar shows, its last part.</summary>
    private static string EncodingPart(AppProcess program) => program.MainWindow.FindFirst(
        TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "StatusBar.Pane4")).Current.Name;

    /// <summary>Writes a file in the folder.</summary>
    /// <returns>Its path.</returns>
    private string Write(string name, ReadOnlySpan<byte> bytes)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }
}
