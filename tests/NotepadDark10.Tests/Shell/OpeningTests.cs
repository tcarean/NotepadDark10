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

using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using NotepadDark10.Tests.Layout;
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>
/// A file that comes from the command line or is dropped on the window, the encodings a file is
/// opened and saved in through the dialogs, the recent files, and the files that start with <c>.LOG</c>:
/// R-022 to R-025, R-028, R-072 to R-074, R-079 and R-081, on real files in a scratch folder.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class OpeningTests : IDisposable
{
    private const string Title = " - Notepad Dark for Windows 10";

    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.Tests", Guid.NewGuid().ToString("N"));
    private readonly FakeFiles files = new();
    private readonly RecordingShell shell = new();
    private readonly WindowModel model;

    /// <summary>How often the window was asked to close.</summary>
    private int closed;

    /// <summary>Makes the scratch folder and a new window.</summary>
    public OpeningTests()
    {
        Directory.CreateDirectory(folder);
        model = new WindowModel(TextDocument.CreateEmpty(1252), new FixedMeasurer(), files.Services(new FakeClipboard(), shell, new FixedClock()));
        model.CloseRequested += (_, _) => closed++;
    }

    /// <summary>Lets the file go and removes the scratch folder.</summary>
    public void Dispose()
    {
        model.Editor.Document.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    /// <summary>R-023's example, a path with spaces and no quotes, and the same in quotes.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R023_AStartWithAPath_OpensIt(bool quoted)
    {
        string path = Write("a b.txt", "spaced"u8);

        model.StartWith(new StartRequest(StartAction.Open, path, quoted));

        Assert.Equal(("a b.txt" + Title, "spaced", path), (model.Title, Text, model.Editor.Document.Path));
        Assert.Equal((0, 0), (files.Log.Count, closed));
    }

    [Fact]
    public void R023_ANameWithoutAnExtension_OpensItself_OrTheTxtFile()
    {
        Write("only.txt", "with"u8);
        model.StartWith(new StartRequest(StartAction.Open, In("only")));
        Assert.Equal("only.txt" + Title, model.Title);

        Write("both.txt", "with"u8);
        Write("both", "without"u8);
        model.StartWith(new StartRequest(StartAction.Open, In("both")));
        Assert.Equal(("both" + Title, "without"), (model.Title, Text));
    }

    /// <summary>What string 2 names: the path as typed, a <c>.txt</c> added to a name without an extension; without quotes, a path that names a folder made whole.</summary>
    [Theory]
    [InlineData("nothing-91c7", false, "nothing-91c7.txt")]
    [InlineData("nothing-91c7.log", false, "nothing-91c7.log")]
    [InlineData("nothing-91c7.", false, "nothing-91c7.")]
    [InlineData("nothing.91c7 b", false, "nothing.91c7 b.txt")]
    [InlineData(@"?\sub\..\x", false, @"?\x.txt")]
    [InlineData(@"?\sub\..\x", true, @"?\sub\..\x.txt")]
    [InlineData("?/x.txt", false, @"?\x.txt")]
    [InlineData("?/x.txt", true, "?/x.txt")]
    public void R023_AFileThatDoesNotExist_IsNamedAsTyped(string typed, bool quoted, string named)
    {
        // The ? stands for the scratch folder.
        Directory.CreateDirectory(In("sub"));
        files.MessageAnswers.Enqueue(MessageButton.No);

        model.StartWith(new StartRequest(StartAction.Open, typed.Replace("?", folder, StringComparison.Ordinal), quoted));

        Assert.Equal(Messages.CreateNewFile(named.Replace("?", folder, StringComparison.Ordinal)).Text, files.Messages.Single().Text);
    }

    [Fact]
    public void R023_YesToString2_MakesTheFile_AndOpensIt()
    {
        files.MessageAnswers.Enqueue(MessageButton.Yes);

        model.StartWith(new StartRequest(StartAction.Open, In("new"), Encoding: TextEncodingKind.Ansi));

        Assert.Equal(("new.txt" + Title, " ANSI"), (model.Title, model.StatusBar.Encoding));
        Assert.Equal(0, new FileInfo(In("new.txt")).Length);
        Assert.Equal((1, 0), (files.Messages.Count, closed));
    }

    [Theory]
    [InlineData(MessageButton.No, 0)]
    [InlineData(MessageButton.Cancel, 1)]
    public void R023_NoToString2_LeavesAnUntitledWindow_AndCancelClosesIt(MessageButton answer, int closes)
    {
        files.MessageAnswers.Enqueue(answer);

        // The window closes as the model asks for it, which asks the model back.
        bool mayClose = false;
        model.CloseRequested += (_, _) => mayClose = model.RequestClose();
        model.StartWith(new StartRequest(StartAction.Open, In("new.txt")));

        Assert.Equal(("Untitled" + Title, closes, closes == 1), (model.Title, closed, mayClose));
        Assert.Empty(Directory.GetFiles(folder));
    }

    /// <summary>A file Yes cannot make, in a folder that takes no new files, leaves the window as it is, without a word, as in Notepad.</summary>
    [Fact]
    public void R023_YesToString2_WhereNoFileCanBeMade_LeavesAnUntitledWindow()
    {
        Directory.CreateDirectory(In("closed"));
        files.MessageAnswers.Enqueue(MessageButton.Yes);
        DirectoryInfo closedFolder = new(In("closed"));
        FileSystemAccessRule rule = new(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        DirectorySecurity security = closedFolder.GetAccessControl();
        security.AddAccessRule(rule);
        closedFolder.SetAccessControl(security);
        try
        {
            model.StartWith(new StartRequest(StartAction.Open, Path.Combine(closedFolder.FullName, "new.txt")));
        }
        finally
        {
            security.RemoveAccessRule(rule);
            closedFolder.SetAccessControl(security);
        }

        Assert.Equal((1, "Untitled" + Title, 0), (files.Messages.Count, model.Title, closed));
    }

    /// <summary>Every other error is told as when a file is opened, over an empty window that stays: a missing folder, a folder in place of a file, a name Windows forbids.</summary>
    [Fact]
    public void R023_AnyOtherError_IsTold_AndTheWindowStays()
    {
        Directory.CreateDirectory(In("sub"));

        model.StartWith(new StartRequest(StartAction.Open, Path.Combine(folder, "gone", "x.txt")));
        model.StartWith(new StartRequest(StartAction.Open, In("sub")));
        model.StartWith(new StartRequest(StartAction.Open, In("a|b.txt")));

        Assert.Equal(
            [
                "The system cannot find the path specified.",
                Messages.NoPermission(In("sub")).Text,
                "The filename, directory name, or volume label syntax is incorrect.",
            ],
            files.Messages.Select(m => m.Text));
        Assert.Equal(("Untitled" + Title, 0), (model.Title, closed));
    }

    [Fact]
    public void R023_AStartWithNothing_DoesNothing()
    {
        model.StartWith(new StartRequest(StartAction.None));

        Assert.Equal(("Untitled" + Title, 0, 0), (model.Title, files.Log.Count, closed));
    }

    /// <summary>R-072's example, a UTF-8 file with <c>/a</c>, and with <c>/w</c>.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Ansi, "a\u00C3\u00A9b", " ANSI")]
    [InlineData(TextEncodingKind.Utf16LE, "\uC361\u62A9", " UTF-16 LE")]
    public void R072_AStartWithASwitch_OpensTheFileInItsEncoding(TextEncodingKind encoding, string shown, string status)
    {
        model.StartWith(new StartRequest(StartAction.Open, Write("u8.txt", [0x61, 0xC3, 0xA9, 0x62]), Encoding: encoding));

        Assert.Equal((shown, status), (Text, model.StatusBar.Encoding));
    }

    /// <summary>
    /// The name Save As offers for a file from the command line: none when it was named, in quotes, by
    /// a path Windows would write otherwise. Another text in the window, or a save under a name,
    /// brings the name back.
    /// </summary>
    [Theory]
    [InlineData(@"?\a.txt", true, "a.txt")]
    [InlineData("?/a.txt", false, "a.txt")]
    [InlineData("?/a.txt", true, "")]
    [InlineData(@"?\sub\..\a.txt", true, "")]
    public void R025_SaveAs_OffersTheNameOfAFileFromTheCommandLine_AsNotepad(string typed, bool quoted, string offered)
    {
        Write("a.txt", "abc"u8);
        Directory.CreateDirectory(In("sub"));
        model.StartWith(new StartRequest(StartAction.Open, typed.Replace("?", folder, StringComparison.Ordinal), quoted));
        Assert.Equal("a.txt" + Title, model.Title);
        files.SaveAsAnswers.Enqueue(null);
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("b.txt"), TextEncodingKind.Utf8));
        files.SaveAsAnswers.Enqueue(null);

        model.Execute(CommandId.SaveAs);
        model.Execute(CommandId.SaveAs);
        model.Execute(CommandId.SaveAs);

        Assert.Equal([$"save as {offered} Utf8", $"save as {offered} Utf8", "save as b.txt Utf8"], files.Log);
    }

    [Fact]
    public void R025_SaveAs_OffersTheNameOfTheNextFile_AfterOneNamedWithSlashes()
    {
        model.StartWith(new StartRequest(StartAction.Open, Write("a.txt", "abc"u8).Replace('\\', '/'), IsQuoted: true));
        Assert.True(model.OpenPath(Write("b.txt", "abc"u8)));
        files.SaveAsAnswers.Enqueue(null);

        model.Execute(CommandId.SaveAs);

        Assert.Equal(["save as b.txt Utf8"], files.Log);
    }

    /// <summary>
    /// Save As is given the file itself, for Windows to offer its name with nothing added: by the path
    /// as the command line had it, without the prefix of a long one, which Windows does not find it by.
    /// </summary>
    [Theory]
    [InlineData(@"?\notes.bak", true, @"?\notes.bak")]
    [InlineData("?/notes.bak", false, @"?\notes.bak")]
    [InlineData("?/notes.bak", true, "?/notes.bak")]
    [InlineData(@"\\?\?\notes.bak", true, @"?\notes.bak")]
    public void R025_SaveAs_IsGivenTheFileItself(string typed, bool quoted, string given)
    {
        Write("notes.bak", "abc"u8);
        model.StartWith(new StartRequest(StartAction.Open, InFolder(typed), quoted));
        files.SaveAsAnswers.Enqueue(null);

        model.Execute(CommandId.SaveAs);

        Assert.Equal([new SavedFile(InFolder(given), "notes.bak")], files.SaveAsFiles);

        // The first ? of a long path's prefix is its own.
        string InFolder(string path) =>
            path.StartsWith(@"\\?\", StringComparison.Ordinal) ? @"\\?\" + InFolder(path[4..]) : path.Replace("?", folder, StringComparison.Ordinal);
    }

    /// <summary>A new text has no file, and one named without a folder is offered by the name typed, as in Notepad.</summary>
    [Fact]
    public void R025_SaveAs_IsGivenNoFile_ForANewText_OrANameTypedWithoutAFolder()
    {
        string name = $"{Guid.NewGuid():N}.bak";
        File.WriteAllText(name, "abc");
        try
        {
            files.SaveAsAnswers.Enqueue(null);
            files.SaveAsAnswers.Enqueue(null);

            model.Execute(CommandId.SaveAs);
            model.StartWith(new StartRequest(StartAction.Open, name));
            model.Execute(CommandId.SaveAs);

            Assert.Equal(["save as *.txt Utf8", $"save as {name} Utf8"], files.Log);
            Assert.Equal([null, null], files.SaveAsFiles);
        }
        finally
        {
            model.Editor.Document.Dispose();
            File.Delete(name);
        }
    }

    /// <summary>R-004's example of a file named in other letters than the disk's; one that is not there is still named as typed.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R004_TheTitle_ShowsTheNameTheDiskHas(bool quoted)
    {
        string path = Write("list.txt", "abc"u8);

        model.StartWith(new StartRequest(StartAction.Open, In("LIST.TXT"), quoted));

        Assert.Equal(("list.txt" + Title, path), (model.Title, model.Editor.Document.Path));
    }

    /// <summary>A name that is a pattern, or a device's, opens no file beside it and ends nothing.</summary>
    [Theory]
    [InlineData("*.txt")]
    [InlineData("lis?.txt")]
    [InlineData("NUL")]
    [InlineData("NUL.txt")]
    [InlineData("list.txt:none")]
    public void R023_ANameThatIsNoFiles_OpensNone(string name)
    {
        Write("list.txt", "abc"u8);
        files.MessageAnswers.Enqueue(MessageButton.No);

        model.StartWith(new StartRequest(StartAction.Open, In(name), IsQuoted: true));

        Assert.NotEqual("list.txt" + Title, model.Title);
        Assert.Equal((string.Empty, 0), (Text, closed));
    }

    /// <summary>A device named alone has no folder to look for its name in.</summary>
    [Fact]
    public void R023_ADevice_OpensNoFile()
    {
        files.MessageAnswers.Enqueue(MessageButton.No);

        model.StartWith(new StartRequest(StartAction.Open, "NUL"));
        model.StartWith(new StartRequest(StartAction.Open, @"\\.\NUL"));

        Assert.Equal((string.Empty, 0), (Text, closed));
    }

    /// <summary>
    /// A named stream of a file opens like any file (R-030); that of a file with a name of one letter
    /// looks as a path on a drive to the framework, which refuses to look for it.
    /// </summary>
    [Theory]
    [InlineData("a:note.txt")]
    [InlineData("ab:note.txt")]
    public void R023_ANamedStreamOfAFile_Opens(string name)
    {
        // Not Path.Combine, which takes the first name for a path on a drive too.
        string path = $@"{folder}\{name}";
        Write(name[..name.IndexOf(':', StringComparison.Ordinal)], "abc"u8);
        File.WriteAllText(path, "stream");

        model.StartWith(new StartRequest(StartAction.Open, path));

        Assert.Equal((name + Title, "stream", 0), (model.Title, Text, files.Log.Count));
    }

    /// <summary>A program other than Explorer can drop a file under other letters than the disk's.</summary>
    [Fact]
    public void R004_TheTitle_ShowsTheNameTheDiskHas_OfADroppedFile()
    {
        string path = Write("list.txt", "abc"u8);

        Assert.True(model.OpenPath(In("LIST.TXT")));

        Assert.Equal(("list.txt" + Title, path), (model.Title, model.Editor.Document.Path));
    }

    /// <summary>R-024's example.</summary>
    [Fact]
    public void R024_ADroppedFile_Opens()
    {
        string path = Write("list.txt", [0x61, 0xC3, 0xA9]);

        Assert.True(model.OpenPath(path));

        Assert.Equal(("list.txt" + Title, "a\u00E9"), (model.Title, Text));
        Assert.Empty(files.Log);
    }

    [Theory]
    [InlineData(SaveAnswer.Save, true, "xabc")]
    [InlineData(SaveAnswer.DontSave, true, "abc")]
    [InlineData(SaveAnswer.Cancel, false, "abc")]
    public void R024_WithChanges_ADroppedFile_WaitsForThePrompt(SaveAnswer answer, bool opens, string left)
    {
        string before = Write("before.txt", "abc"u8);
        model.OpenPath(before);
        model.Editor.TypeText("x");
        files.PromptAnswers.Enqueue(answer);

        Assert.Equal(opens, model.OpenPath(Write("list.txt", "list"u8)));

        Assert.Equal([$"prompt {before}"], files.Log);
        Assert.Equal((opens ? "list.txt" + Title : "*before.txt" + Title, left), (model.Title, File.ReadAllText(before)));
    }

    [Fact]
    public void R024_ADroppedFolder_ShowsString26()
    {
        Assert.False(model.OpenPath(folder));

        Assert.Equal([Messages.NoPermission(folder).Text], files.Messages.Select(m => m.Text));
    }

    /// <summary>While a dialog shows the window takes no dropped file, as Notepad's, which Windows disables then.</summary>
    [Fact]
    public void R024_WhileADialogShows_NoFileIsTaken()
    {
        string path = Write("list.txt", "list"u8);
        List<(bool, bool)> meanwhile = [];
        files.WhileOpenShows = () => meanwhile.Add((model.TakesFiles, model.OpenPath(path)));
        files.OpenAnswers.Enqueue(null);

        model.Execute(CommandId.Open);

        Assert.Equal([(false, false)], meanwhile);
        Assert.Equal(("Untitled" + Title, true), (model.Title, model.TakesFiles));
    }

    /// <summary>What the Encoding lists hold, in Notepad's order; Open's starts with Auto-Detect.</summary>
    [Fact]
    public void R022_TheEncodingLists_AreNotepads()
    {
        Assert.Equal(
            ["Auto-Detect", "ANSI", "UTF-16 LE", "UTF-16 BE", "UTF-8", "UTF-8 with BOM"], EncodingList.ForOpen.Select(EncodingList.NameOf));
        Assert.Null(EncodingList.ForOpen[0]);
        Assert.Equal(["ANSI", "UTF-16 LE", "UTF-16 BE", "UTF-8", "UTF-8 with BOM"], EncodingList.ForSaveAs.Select(e => EncodingList.NameOf(e)));
        Assert.Equal("&Encoding:", Strings.EncodingLabel);
    }

    /// <summary>Each mark, and R-028's two examples, through Open with Auto-Detect.</summary>
    [Theory]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF, 0x61, 0xC3, 0xA9 }, " UTF-8 with BOM", "a\u00E9")]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x61, 0x00, 0xE9, 0x00 }, " UTF-16 LE", "a\u00E9")]
    [InlineData(new byte[] { 0xFE, 0xFF, 0x00, 0x61, 0x00, 0xE9 }, " UTF-16 BE", "a\u00E9")]
    [InlineData(new byte[] { 0x61, 0xE9, 0x62 }, " ANSI", "a\u00E9b")]
    [InlineData(new byte[] { 0x61, 0xC3, 0xA9, 0x62 }, " UTF-8", "a\u00E9b")]
    public void R028_AutoDetect_ThroughOpen_FindsTheEncoding_AndSaveKeepsIt(byte[] bytes, string status, string shown)
    {
        string path = Write("a.txt", bytes);

        Open(path, encoding: null);

        Assert.Equal((status, shown), (model.StatusBar.Encoding, Text));
        model.Execute(CommandId.Save);
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    /// <summary>The whole file is examined, where Notepad's Open goes by the first 1024 bytes (ADR 0057): these four it shows wrong.</summary>
    [Fact]
    public void R028_AutoDetect_ThroughOpen_ExaminesTheWholeFile()
    {
        byte[] start = [.. Enumerable.Repeat((byte)'a', 2000)];

        Open(Write("late.txt", [.. start, 0xE9]), encoding: null);
        Assert.Equal((" ANSI", '\u00E9'), (model.StatusBar.Encoding, Text[^1]));

        Open(Write("across.txt", [.. start[..1023], 0xC3, 0xA9]), encoding: null);
        Assert.Equal((" UTF-8", '\u00E9'), (model.StatusBar.Encoding, Text[^1]));

        Open(Write("early.txt", [.. start[..500], 0xE9, .. start[..1500]]), encoding: null);
        Assert.Equal((" ANSI", '\u00E9'), (model.StatusBar.Encoding, Text[500]));

        Open(Write("one.txt", [0xE9]), encoding: null);
        Assert.Equal((" ANSI", "\u00E9"), (model.StatusBar.Encoding, Text));
    }

    /// <summary>The encoding chosen in Open is the file's, whatever its bytes: a mark that is not that encoding's is text, as in Notepad.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8, " UTF-8", "\uFEFFa\u00E9", "78EFBBBF61C3A9")]
    [InlineData(TextEncodingKind.Utf8Bom, " UTF-8 with BOM", "a\u00E9", "EFBBBF7861C3A9")]
    [InlineData(TextEncodingKind.Ansi, " ANSI", "\u00EF\u00BB\u00BFa\u00C3\u00A9", "78EFBBBF61C3A9")]
    public void R022_TheEncodingChosen_IsTheFiles_WhateverItsMark(TextEncodingKind encoding, string status, string shown, string saved)
    {
        string path = Write("bom.txt", [0xEF, 0xBB, 0xBF, 0x61, 0xC3, 0xA9]);

        Open(path, encoding);

        Assert.Equal((status, shown), (model.StatusBar.Encoding, Text));
        model.Editor.TypeText("x");
        model.Execute(CommandId.Save);
        Assert.Equal(saved, Convert.ToHexString(File.ReadAllBytes(path)));
    }

    /// <summary>A path of more than 260 characters, as the dialogs give it, with the prefix that has Windows take it whole.</summary>
    [Fact]
    public void R022_APathOver260Characters_OpensAndIsSaved()
    {
        string deep = @"\\?\" + folder;
        while (deep.Length < 300)
        {
            deep = Path.Combine(deep, "folder-with-a-long-name-0123456789");
        }

        Directory.CreateDirectory(deep);
        string path = Path.Combine(deep, "long.txt");
        File.WriteAllText(path, "deep");

        Open(path, encoding: null);
        Assert.Equal(("long.txt" + Title, "deep"), (model.Title, Text));
        model.Editor.TypeText("x");
        model.Execute(CommandId.Save);

        Assert.Equal(("long.txt" + Title, "xdeep"), (model.Title, File.ReadAllText(path)));
    }

    /// <summary>
    /// After OK at string 27 the window shows the text as it was saved, with Windows' look-alikes:
    /// the caret where it was, nothing to undo, and the file's name, where Notepad leaves <c>Untitled</c>.
    /// </summary>
    [Fact]
    public void R025_AfterOkInString27_TheWindowShowsWhatWasSaved()
    {
        model.Editor.TypeText("\u0103\u00EE\u0219");
        model.Editor.MoveTo(2, extend: false);
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("ro.txt"), TextEncodingKind.Ansi));
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        Assert.Equal("61EE3F", Convert.ToHexString(File.ReadAllBytes(In("ro.txt"))));
        Assert.Equal(("ro.txt" + Title, "a\u00EE?", " ANSI"), (model.Title, Text, model.StatusBar.Encoding));
        Assert.Equal((2L, false, false), (model.Editor.Caret, model.Editor.CanUndo, model.HasChanges));
        model.Execute(CommandId.Save);
        Assert.Equal(2, files.Log.Count);
    }

    /// <summary>The same after Ctrl+S, in a file that was ANSI: a second save asks nothing.</summary>
    [Fact]
    public void R025_AfterOkInString27_ACtrlSAsksNothingMore()
    {
        string path = Write("ansi.txt", [0xE9, 0x62, 0x63, 0x0D, 0x0A, 0x64]);
        Open(path, encoding: null);
        files.Log.Clear();
        model.Editor.MoveTo(2, extend: false);
        model.Editor.TypeText("\u0103");
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);
        Assert.Equal(("\u00E9bac\r\nd", 3L, false), (Text, model.Editor.Caret, model.Editor.CanUndo));
        model.Editor.TypeText("z");
        model.Execute(CommandId.Save);

        Assert.Equal("E962617A630D0A64", Convert.ToHexString(File.ReadAllBytes(path)));
        Assert.Single(files.Log);
    }

    /// <summary>R-073's example over an existing file: its bytes, size and times stay, and nothing is left beside it.</summary>
    [Fact]
    public void R073_CancelInString27_OverAnExistingFile_LeavesItAsItWas()
    {
        string path = Write("ro.txt", "old text"u8);
        DateTime made = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetCreationTimeUtc(path, made);
        File.SetLastWriteTimeUtc(path, made.AddDays(1));
        model.Editor.TypeText("\u0103\u00EE\u0219");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(path, TextEncodingKind.Ansi));
        files.MessageAnswers.Enqueue(MessageButton.Cancel);

        model.Execute(CommandId.Save);

        Assert.Equal(["save as *.txt Utf8", $"message {Messages.LosesUnicode(path).Text}"], files.Log);
        Assert.Equal(("*Untitled" + Title, "old text"), (model.Title, File.ReadAllText(path)));
        Assert.Equal((made, made.AddDays(1)), (File.GetCreationTimeUtc(path), File.GetLastWriteTimeUtc(path)));
        Assert.Equal([path], Directory.GetFiles(folder));
    }

    /// <summary>R-074's example: the NUL is written back as it was. That it shows as a space is the App's (<c>TextMetricsTests</c>).</summary>
    [Fact]
    public void R074_ANulByte_OpensAndIsWrittenBack()
    {
        string path = Write("zero.txt", "hello\0world"u8);
        Open(path, encoding: null);
        Assert.Equal((" UTF-8", "hello\0world"), (model.StatusBar.Encoding, Text));

        model.Editor.MoveToEnd(extend: false);
        model.Editor.TypeText("x");
        model.Execute(CommandId.Save);

        Assert.Equal("hello\0worldx"u8.ToArray(), File.ReadAllBytes(path));
    }

    /// <summary>Every file opened is told to Windows, whichever way it came; a save, New and a file that does not open are not.</summary>
    [Fact]
    public void R079_EachFileOpened_IsAddedToTheRecentFiles()
    {
        string a = Write("a.txt", "a"u8);
        string b = Write("b.txt", "b"u8);
        string c = Write("c.txt", "c"u8);
        model.StartWith(new StartRequest(StartAction.Open, a.Replace('\\', '/'), IsQuoted: true));
        Open(b, encoding: null);
        model.OpenPath(c);
        model.OpenPath(In("gone.txt"));
        model.Editor.TypeText("x");
        model.Execute(CommandId.Save);
        model.Execute(CommandId.New);

        Assert.Equal([a, b, c], shell.Recent);
    }

    /// <summary>
    /// R-081's example and the other files Notepad was tried with: what was in the file, then CR LF whatever
    /// its line end, the time and date, and CR LF. Only the first four characters count.
    /// </summary>
    [Theory]
    [InlineData(".LOG")]
    [InlineData(".LOG\r\nold")]
    [InlineData(".LOG\nold\n")]
    [InlineData(".LOG\rold")]
    [InlineData(".LOGS old")]
    public void R081_AFileThatStartsWithDotLog_GetsTheTimeAndDateAtItsEnd(string text)
    {
        Open(Write("diary.txt", Encoding.UTF8.GetBytes(text)), encoding: null);

        Assert.Equal(("*diary.txt" + Title, text + "\r\n13:53 23/12/2026\r\n"), (model.Title, Text));
        Assert.Equal((model.Editor.Document.Length, model.Editor.Document.Length), (model.Editor.Caret, model.Editor.Anchor));
    }

    /// <summary>Small letters, a space before, or fewer characters: the file as it is, with no changes.</summary>
    [Theory]
    [InlineData(".log\r\nold")]
    [InlineData(" .LOG\r\n")]
    [InlineData("LOG")]
    [InlineData(".LO")]
    [InlineData("")]
    public void R081_AnyOtherFile_OpensAsItIs(string text)
    {
        Open(Write("diary.txt", Encoding.UTF8.GetBytes(text)), encoding: null);

        Assert.Equal(("diary.txt" + Title, text, 0L), (model.Title, Text, model.Editor.Caret));
    }

    /// <summary>The characters count, not the bytes: the file can be in any encoding, and a mark comes before them.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Ansi)]
    [InlineData(TextEncodingKind.Utf8Bom)]
    [InlineData(TextEncodingKind.Utf16LE)]
    [InlineData(TextEncodingKind.Utf16BE)]
    public void R081_DotLog_IsSeenInEveryEncoding(TextEncodingKind encoding)
    {
        byte[] text = new byte[32];
        int length = TextCodec.For(encoding, 1252).Encode(".LOG\r\n\u00E9", text);
        Open(Write("diary.txt", [.. encoding.Mark(), .. text[..length]]), encoding);

        Assert.Equal(".LOG\r\n\u00E9\r\n13:53 23/12/2026\r\n", Text);
    }

    /// <summary>From the command line and from a drop as from Open; the next file then asks about the changes.</summary>
    [Fact]
    public void R081_EveryWayAFileOpens_PutsTheTimeAndDateIn()
    {
        string path = Write("diary.txt", ".LOG"u8);
        files.PromptAnswers.Enqueue(SaveAnswer.DontSave);

        model.StartWith(new StartRequest(StartAction.Open, path));
        Assert.Equal(".LOG\r\n13:53 23/12/2026\r\n", Text);
        model.OpenPath(path);

        Assert.Equal(".LOG\r\n13:53 23/12/2026\r\n", Text);
        Assert.Equal([$"prompt {path}"], files.Log);
        Assert.Equal([path, path], shell.Recent);
        Assert.Equal(".LOG", File.ReadAllText(path));
    }

    /// <summary>One edit, and what is typed right after it belongs to it: Undo brings back the file's text, still with its <c>*</c> (R-004).</summary>
    [Fact]
    public void R081_Undo_TakesTheTimeAndDateOut_WithWhatWasTypedAfterThem()
    {
        Open(Write("diary.txt", ".LOG\r\nold"u8), encoding: null);
        model.Editor.TypeText("x");
        model.Editor.TypeText("y");

        model.Execute(CommandId.Undo);
        Assert.Equal(("*diary.txt" + Title, ".LOG\r\nold"), (model.Title, Text));
        model.Execute(CommandId.Undo);

        Assert.Equal(".LOG\r\nold\r\n13:53 23/12/2026\r\nxy", Text);
    }

    /// <summary>
    /// After OK in string 27 Notepad reads the file as if it were opened, so the time and date come
    /// again: in the window and not in the file, the caret where it was, one Undo from what was saved.
    /// </summary>
    [Fact]
    public void R081_ASaveThatLosesCharacters_PutsTheTimeAndDateInAgain()
    {
        const string Once = ".LOG\r\n\u00E9\r\n13:53 23/12/2026\r\n";
        string path = Write("diary.txt", [.. ".LOG\r\n"u8, 0xE9]);
        Open(path, encoding: null);
        model.Editor.TypeText("\u0103");
        long caret = model.Editor.Caret;
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        Assert.Equal(("*diary.txt" + Title, Once + "a\r\n13:53 23/12/2026\r\n"), (model.Title, Text));
        Assert.Equal((caret, caret), (model.Editor.Anchor, model.Editor.Caret));
        Assert.Equal(Once + "a", Encoding.Latin1.GetString(File.ReadAllBytes(path)));
        model.Execute(CommandId.Undo);
        Assert.Equal(Once + "a", Text);
    }

    /// <summary>The same for a new text saved through Save As.</summary>
    [Fact]
    public void R081_ANewTextThatLosesCharacters_GetsTheTimeAndDate()
    {
        model.Editor.TypeText(".LOG\r\n\u0103");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("new.txt"), TextEncodingKind.Ansi));
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        Assert.Equal(("*new.txt" + Title, ".LOG\r\na\r\n13:53 23/12/2026\r\n"), (model.Title, Text));
        Assert.Equal(".LOG\r\na", File.ReadAllText(In("new.txt")));
    }

    /// <summary>The selection and the view stay where the user left them, far from the end.</summary>
    [Fact]
    public void R081_TheTimeAndDateOfASave_MoveNeitherTheSelectionNorTheView()
    {
        model.View.Resize(767, 524, 4, 3);
        Open(Write("diary.txt", [.. ".LOG\r\n"u8, 0xE9, .. Encoding.ASCII.GetBytes(string.Concat(Enumerable.Range(1, 200).Select(i => $"\r\nline {i}")))]), encoding: null);
        model.Editor.MoveTo(7, extend: false);
        model.Editor.TypeText("\u0103");
        model.Editor.MoveTo(30, extend: false);
        model.Editor.MoveTo(12, extend: true);
        model.View.ScrollTo(50);
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        Assert.EndsWith("line 200\r\n13:53 23/12/2026\r\n\r\n13:53 23/12/2026\r\n", Text, StringComparison.Ordinal);
        Assert.Equal((30L, 12L, "line 49"), (model.Editor.Anchor, model.Editor.Caret, model.View.Rows[0].Layout.Text));
    }

    /// <summary>A save that loses nothing adds nothing, and one asked for at the close lets the window close.</summary>
    [Fact]
    public void R081_ASaveThatLosesNothing_AddsNothing_AndAWindowThatCloses_Closes()
    {
        Open(Write("diary.txt", ".LOG"u8), TextEncodingKind.Ansi);
        model.Execute(CommandId.Save);
        Assert.Equal(("diary.txt" + Title, ".LOG\r\n13:53 23/12/2026\r\n"), (model.Title, Text));

        model.Editor.TypeText("\u0103");
        files.PromptAnswers.Enqueue(SaveAnswer.Save);
        files.MessageAnswers.Enqueue(MessageButton.Ok);
        Assert.True(model.RequestClose());
        Assert.Equal(".LOG\r\n13:53 23/12/2026\r\na", File.ReadAllText(In("diary.txt")));
    }

    /// <summary>The line after the time and date, where the user goes on writing, is in view.</summary>
    [Fact]
    public void R081_TheEndOfALongFile_IsInView()
    {
        model.View.Resize(767, 524, 4, 3);
        Open(Write("diary.txt", Encoding.UTF8.GetBytes(".LOG\r\n" + string.Concat(Enumerable.Range(1, 200).Select(i => $"line {i}\r\n")))), encoding: null);

        Assert.Equal("13:53 23/12/2026", model.View.Rows[^2].Layout.Text);
        Assert.Equal((model.Editor.Caret, string.Empty), (model.View.Rows[^1].Start, model.View.Rows[^1].Layout.Text));
    }

    /// <summary>The whole text.</summary>
    private string Text => Docs.Text(model.Editor.Document);

    /// <summary>Opens a file through the Open dialog.</summary>
    private void Open(string path, TextEncodingKind? encoding)
    {
        files.OpenAnswers.Enqueue(new OpenChoice(path, encoding));
        model.Execute(CommandId.Open);
        Assert.Equal(path, model.Editor.Document.Path);
    }

    /// <summary>A path in the scratch folder.</summary>
    private string In(string name) => Path.Combine(folder, name);

    /// <summary>Writes a file in the scratch folder.</summary>
    /// <returns>Its path.</returns>
    private string Write(string name, ReadOnlySpan<byte> bytes)
    {
        File.WriteAllBytes(In(name), bytes);
        return In(name);
    }

    /// <summary>A shell that records the recent files it was given.</summary>
    private sealed class RecordingShell : IShell
    {
        public List<string> Recent { get; } = [];

        public void OpenUrl(string address) => throw new InvalidOperationException();

        public void StartNewWindow() => throw new InvalidOperationException();

        public void AddToRecentFiles(string path) => Recent.Add(path);
    }

    private sealed class FixedClock : IClock
    {
        public DateTime Now => new(2026, 12, 23, 13, 53, 0);
    }
}
