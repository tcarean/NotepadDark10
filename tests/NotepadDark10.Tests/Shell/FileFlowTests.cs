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
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using NotepadDark10.Tests.Layout;
using NotepadDark10.Tests.Text;
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>
/// New, Open, Save, Save As and closing the window, driven through the window's model on real files
/// in a scratch folder, the dialogs and boxes answered by <see cref="FakeFiles"/>: R-004, R-020,
/// R-022, R-025, R-026, R-029, R-030, R-031, R-052, R-073, R-077 and R-078.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class FileFlowTests : IDisposable
{
    private const string Title = " - Notepad Dark for Windows 10";
    private const string InUse = "The process cannot access the file because it is being used by another process.";

    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.Tests", Guid.NewGuid().ToString("N"));
    private readonly FakeFiles files = new();
    private readonly List<WindowModel> models = [];

    /// <summary>Makes the scratch folder.</summary>
    public FileFlowTests() => Directory.CreateDirectory(folder);

    /// <summary>The ways a window is asked to close or to show another text while it has changes.</summary>
    public enum Leaving
    {
        /// <summary>File > New.</summary>
        New,

        /// <summary>File > Open.</summary>
        Open,

        /// <summary>The window closed, or Windows ending the session.</summary>
        Close,
    }

    /// <summary>Lets the files go and removes the scratch folder.</summary>
    public void Dispose()
    {
        models.ForEach(m => m.Editor.Document.Dispose());
        foreach (string file in Directory.GetFiles(folder))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }

    /// <summary>R-004's example, whole: a new window, a letter typed, the text saved.</summary>
    [Fact]
    public void R004_TheTitle_FollowsTypingAndSaveAs()
    {
        WindowModel model = NewWindow();
        Assert.Equal("Untitled" + Title, model.Title);
        model.Editor.TypeText("a");
        Assert.Equal("*Untitled" + Title, model.Title);

        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("list.txt"), TextEncodingKind.Utf8));
        model.Execute(CommandId.Save);

        Assert.Equal("list.txt" + Title, model.Title);
        Assert.Equal("a", File.ReadAllText(In("list.txt")));
    }

    /// <summary>R-020's example: Ctrl+N after an edit, then Don't Save.</summary>
    [Fact]
    public void R020_NewAfterAnEdit_ThenDontSave_IsAnEmptyUntitledText()
    {
        WindowModel model = Opened("list.txt", "a\nb"u8);
        model.Editor.MoveToEnd(extend: false);
        model.Editor.TypeText("c");
        files.PromptAnswers.Enqueue(SaveAnswer.DontSave);

        Assert.True(model.PressKey('N', KeyModifiers.Control));

        Assert.Equal("Untitled" + Title, model.Title);
        Assert.Equal(new StatusBarTexts("", "  Ln 1, Col 1", " 100%", " Windows (CRLF)", " UTF-8"), model.StatusBar);
        Assert.Equal((0L, false), (model.Editor.Document.Length, model.Editor.CanUndo));
        Assert.Equal("a\nb", File.ReadAllText(In("list.txt")));
        Assert.Equal([$"prompt {In("list.txt")}"], files.Log);
    }

    [Fact]
    public void R020_New_WithNoChanges_AsksNothing()
    {
        WindowModel model = Opened("list.txt", "abc"u8);

        model.Execute(CommandId.New);

        Assert.Equal("Untitled" + Title, model.Title);
        Assert.Empty(files.Log);
    }

    [Fact]
    public void R020_New_ThenSave_SavesFirst()
    {
        WindowModel model = Opened("list.txt", "abc"u8);
        model.Editor.TypeText("x");
        files.PromptAnswers.Enqueue(SaveAnswer.Save);

        model.Execute(CommandId.New);

        Assert.Equal("Untitled" + Title, model.Title);
        Assert.Equal("xabc", File.ReadAllText(In("list.txt")));
    }

    [Fact]
    public void R020_New_ThenCancel_LeavesEverythingAsItWas()
    {
        WindowModel model = Opened("list.txt", "abc"u8);
        model.Editor.TypeText("x");
        files.PromptAnswers.Enqueue(SaveAnswer.Cancel);

        model.Execute(CommandId.New);

        Assert.Equal(("*list.txt" + Title, "xabc", 1L), (model.Title, Docs.Text(model.Editor.Document), model.Editor.Caret));
        Assert.True(model.Editor.CanUndo);
    }

    /// <summary>R-022's example: an ANSI file of 3 lines, opened with Auto-Detect.</summary>
    [Fact]
    public void R022_Open_ShowsTheChosenFile_InTheDetectedEncoding()
    {
        WindowModel model = NewWindow();
        files.OpenAnswers.Enqueue(new OpenChoice(Write("list.txt", [.. "one\r\n"u8, 0xE9, .. "\r\nthree"u8]), Encoding: null));

        Assert.True(model.PressKey('O', KeyModifiers.Control));

        Assert.Equal("list.txt" + Title, model.Title);
        Assert.Equal("one\r\n\u00E9\r\nthree", Docs.Text(model.Editor.Document));
        Assert.Equal(new StatusBarTexts("", "  Ln 1, Col 1", " 100%", " Windows (CRLF)", " ANSI"), model.StatusBar);
        Assert.Equal(["open"], files.Log);
    }

    [Fact]
    public void R022_Open_InTheEncodingChosen_AndCancelled()
    {
        WindowModel model = NewWindow();
        files.OpenAnswers.Enqueue(new OpenChoice(Write("u8.txt", [0x61, 0xC3, 0xA9]), TextEncodingKind.Ansi));
        model.Execute(CommandId.Open);
        Assert.Equal("a\u00C3\u00A9", Docs.Text(model.Editor.Document));

        files.OpenAnswers.Enqueue(null);
        model.Execute(CommandId.Open);
        Assert.Equal("u8.txt" + Title, model.Title);
    }

    /// <summary>The view goes to the start of the text opened, wherever the one before was scrolled.</summary>
    [Fact]
    public void R022_Open_ShowsTheFilesFirstLine()
    {
        WindowModel model = Opened("long.txt", Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("line\r\n", 500))));
        model.Editor.MoveToEnd(extend: false);
        model.View.EnsureCaretVisible();
        Assert.NotEqual(0, model.View.TopOffset);

        files.OpenAnswers.Enqueue(new OpenChoice(Write("other.txt", Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("other\r\n", 500)))), null));
        model.Execute(CommandId.Open);

        Assert.Equal((0L, 0L), (model.View.TopOffset, model.Editor.Caret));
    }

    /// <summary>Save writes to the text's file in its encoding, its line ends as they were.</summary>
    [Fact]
    public void R025_Save_WritesTheFile_InItsEncoding_WithoutAsking()
    {
        WindowModel model = Opened("ansi.txt", [0xE9, (byte)'\n']);
        model.Editor.TypeText("\u00FC");

        Assert.True(model.PressKey('S', KeyModifiers.Control));

        Assert.Equal([0xFC, 0xE9, (byte)'\n'], File.ReadAllBytes(In("ansi.txt")));
        Assert.Equal("ansi.txt" + Title, model.Title);
        Assert.Empty(files.Log);
    }

    /// <summary>R-025's example: <c>ăîș</c>, saved as UTF-8, 6 bytes; the name offered is <c>*.txt</c>.</summary>
    [Fact]
    public void R025_SaveOfAnUntitledText_GoesThroughSaveAs()
    {
        WindowModel model = NewWindow();
        model.Editor.TypeText("\u0103\u00EE\u0219");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("ro.txt"), TextEncodingKind.Utf8));

        model.Execute(CommandId.Save);

        Assert.Equal(["save as *.txt Utf8"], files.Log);
        Assert.Equal(6, new FileInfo(In("ro.txt")).Length);
    }

    [Fact]
    public void R025_SaveAs_OffersTheFilesName_AndTheTextGoesOnInTheNewFile()
    {
        WindowModel model = Opened("a.txt", "abc"u8);
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("b.txt"), TextEncodingKind.Utf16LE));

        Assert.True(model.PressKey('S', KeyModifiers.Control | KeyModifiers.Shift));

        Assert.Equal(["save as a.txt Utf8"], files.Log);
        Assert.Equal(("b.txt" + Title, " UTF-16 LE"), (model.Title, model.StatusBar.Encoding));
        Assert.Equal([0xFF, 0xFE, (byte)'a', 0, (byte)'b', 0, (byte)'c', 0], File.ReadAllBytes(In("b.txt")));
        Assert.Equal("abc", File.ReadAllText(In("a.txt")));
    }

    /// <summary>String 27, with OK: saved, each character ANSI cannot hold as the one Windows gives in its place, or a question mark (ADR 0056).</summary>
    [Fact]
    public void R025_SavingInAnsi_WhatAnsiCannotHold_Asks_AndOkSaves()
    {
        WindowModel model = NewWindow();
        model.Editor.TypeText("\u0103\u00EE\u0219");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("ro.txt"), TextEncodingKind.Ansi));
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        Assert.Equal(Messages.LosesUnicode(In("ro.txt")), files.Messages.Single(), MessageComparer.Instance);
        Assert.Equal([(byte)'a', 0xEE, (byte)'?'], File.ReadAllBytes(In("ro.txt")));
    }

    /// <summary>
    /// The window shows the text as it was saved even when the file cannot be read again by then:
    /// another program holds it, or has written it since.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R025_AfterOkInString27_TheWindowShowsWhatWasSaved_WhateverBecomesOfTheFile(bool held)
    {
        FileStream? other = null;
        files.Save = files.Save with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Reopen && held)
                {
                    other = new FileStream(In("ro.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                }
                else if (stage == SaveStage.Reopen)
                {
                    File.WriteAllText(In("ro.txt"), "another text");
                }
            },
        };
        WindowModel model = NewWindow();
        model.Editor.TypeText("\u0103\u00EE\u0219");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("ro.txt"), TextEncodingKind.Ansi));
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        other?.Dispose();
        Assert.Equal(("ro.txt" + Title, "a\u00EE?"), (model.Title, Docs.Text(model.Editor.Document)));
        Assert.Equal((3L, false, false), (model.Editor.Caret, model.Editor.CanUndo, model.HasChanges));
    }

    /// <summary>R-073's example: Cancel in string 27 shows nothing more and makes no file.</summary>
    [Fact]
    public void R073_CancelInString27_SavesNothing_AndShowsNothingMore()
    {
        WindowModel model = NewWindow();
        model.Editor.TypeText("\u0103\u00EE\u0219");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("ro.txt"), TextEncodingKind.Ansi));
        files.MessageAnswers.Enqueue(MessageButton.Cancel);

        model.Execute(CommandId.Save);

        Assert.Single(files.Messages);
        Assert.Equal("*Untitled" + Title, model.Title);
        Assert.Empty(Directory.GetFiles(folder));
    }

    /// <summary>The prompt names the full path, or Untitled, for each action that would lose the changes.</summary>
    [Theory]
    [InlineData(Leaving.New)]
    [InlineData(Leaving.Open)]
    [InlineData(Leaving.Close)]
    public void R026_WithChanges_ThePromptNamesTheFile_AndCancelStopsTheAction(Leaving how)
    {
        foreach (WindowModel model in new[] { Opened("list.txt", "abc"u8), NewWindow() })
        {
            files.Log.Clear();
            model.Editor.TypeText("x");
            string title = model.Title;
            files.PromptAnswers.Enqueue(SaveAnswer.Cancel);

            Assert.False(Leave(model, how));

            Assert.Equal([$"prompt {model.Editor.Document.Path ?? "Untitled"}"], files.Log);
            Assert.Equal(title, model.Title);
        }
    }

    [Theory]
    [InlineData(Leaving.New)]
    [InlineData(Leaving.Open)]
    [InlineData(Leaving.Close)]
    public void R026_Save_SavesThenGoesOn_AndDontSave_GoesOnAlone(Leaving how)
    {
        foreach ((SaveAnswer answer, string left) in new[] { (SaveAnswer.Save, "xabc"), (SaveAnswer.DontSave, "abc") })
        {
            WindowModel model = Opened("list.txt", "abc"u8);
            model.Editor.TypeText("x");
            files.PromptAnswers.Enqueue(answer);

            Assert.True(Leave(model, how));

            Assert.Equal(left, File.ReadAllText(In("list.txt")));
        }
    }

    /// <summary>Save As cancelled, and a save that fails, stop the action, and the text keeps its changes.</summary>
    [Theory]
    [InlineData(Leaving.New)]
    [InlineData(Leaving.Open)]
    [InlineData(Leaving.Close)]
    public void R026_ASaveCancelledOrFailed_StopsTheAction(Leaving how)
    {
        WindowModel model = NewWindow();
        model.Editor.TypeText("x");
        files.PromptAnswers.Enqueue(SaveAnswer.Save);
        files.SaveAsAnswers.Enqueue(null);
        Assert.False(Leave(model, how));
        Assert.Equal(["prompt Untitled", "save as *.txt Utf8"], files.Log);

        files.Log.Clear();
        files.PromptAnswers.Enqueue(SaveAnswer.Save);
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(Path.Combine(folder, "gone", "x.txt"), TextEncodingKind.Utf8));
        Assert.False(Leave(model, how));

        Assert.Equal(["prompt Untitled", "save as *.txt Utf8", "message The system cannot find the path specified."], files.Log);
        Assert.Equal("*Untitled" + Title, model.Title);
    }

    [Fact]
    public void R026_WithNoChanges_TheWindowClosesAtOnce()
    {
        Assert.True(Opened("list.txt", "abc"u8).RequestClose());
        Assert.True(NewWindow().RequestClose());
        Assert.Empty(files.Log);
    }

    /// <summary>Windows ends the session while the prompt shows: the window is not asked twice, and holds the session.</summary>
    [Fact]
    public void R026_TheSessionEndingWhileThePromptShows_IsHeld_WithoutASecondPrompt()
    {
        SessionEndingPrompt prompt = new();
        WindowServices services = files.Services(new FakeClipboard(), new NoShell(), new NoClock());
        WindowModel model = Track(new WindowModel(
            TextDocument.CreateEmpty(1252), new FixedMeasurer(), services with { Files = services.Files with { SavePrompt = prompt } }));
        prompt.Model = model;
        model.Editor.TypeText("x");

        Assert.False(model.RequestClose());

        Assert.Equal((1, false), (prompt.Asked, prompt.Second));
    }

    /// <summary>
    /// Windows ends the session while the Open dialog shows: a text with no changes does not hold it,
    /// one whose changes were given up only to open another file does, as they are still there.
    /// </summary>
    [Fact]
    public void R026_TheSessionEndingWhileADialogShows_IsHeldByChangesAlone()
    {
        WindowModel model = Opened("list.txt", "abc"u8);
        List<(bool Close, bool SessionEnd)> answers = [];
        files.WhileOpenShows = () => answers.Add((model.RequestClose(), model.RequestSessionEnd()));
        files.OpenAnswers.Enqueue(null);
        model.Execute(CommandId.Open);

        model.Editor.TypeText("x");
        files.PromptAnswers.Enqueue(SaveAnswer.DontSave);
        files.OpenAnswers.Enqueue(null);
        model.Execute(CommandId.Open);

        Assert.Equal([(false, true), (false, false)], answers);
        Assert.Equal(["open", $"prompt {In("list.txt")}", "open"], files.Log);
    }

    /// <summary>A large file being written holds the session though its text has no changes, so that it is not cut short.</summary>
    [Fact]
    public void R026_TheSessionEndingWhileALargeFileIsWritten_IsHeld()
    {
        WindowModel model = Opened("large.txt", LargeText());
        bool? ends = null;
        files.Meanwhile = () => ends = model.RequestSessionEnd();

        model.Execute(CommandId.Save);

        Assert.False(ends);
        Assert.True(model.RequestSessionEnd());
    }

    /// <summary>
    /// A large file being opened holds the session only for changes; the program then shuts down, and
    /// what was being opened is given up without a word.
    /// </summary>
    [Fact]
    public void R026_TheSessionEndingWhileALargeFileIsOpened_IsHeldByChangesAlone()
    {
        string large = Write("large.txt", LargeText());
        WindowModel model = Opened("list.txt", "abc"u8);
        List<bool> ends = [];
        files.Meanwhile = () => ends.Add(model.RequestSessionEnd());
        files.ShutsDown = true;
        files.OpenAnswers.Enqueue(new OpenChoice(large, null));
        model.Execute(CommandId.Open);
        Assert.Equal(("list.txt" + Title, false), (model.Title, model.IsBusy));

        model.Editor.TypeText("x");
        files.PromptAnswers.Enqueue(SaveAnswer.DontSave);
        files.OpenAnswers.Enqueue(new OpenChoice(large, null));
        model.Execute(CommandId.Open);

        Assert.Equal([true, false], ends);
        Assert.Empty(files.Messages);
    }

    /// <summary>
    /// A file that fails in the middle of a flow, as one cut short just after it was saved, is told by
    /// the flow, which stops: the window stays, and the session with it.
    /// </summary>
    [Fact]
    public void R078_AFileThatFailsInAFlow_IsTold_AndTheFlowStops()
    {
        WindowServices services = files.Services(new FakeClipboard(), new NoShell(), new NoClock());
        WindowModel model = Track(new WindowModel(
            TextDocument.CreateEmpty(1252), new FixedMeasurer(), services with { Files = services.Files with { SavePrompt = new FailingPrompt() } }));
        model.Editor.TypeText("x");

        Assert.False(model.RequestSessionEnd());
        Assert.False(model.RequestClose());
        model.Execute(CommandId.New);

        Assert.Equal(Enumerable.Repeat("message Reached the end of the file.", 3), files.Log);
        Assert.Equal(("*Untitled" + Title, 1L), (model.Title, model.Editor.Document.Length));
    }

    /// <summary>The status bar of a file with each line end, and of one that mixes them.</summary>
    [Theory]
    [InlineData("a\r\nb", " Windows (CRLF)")]
    [InlineData("a\nb", " Unix (LF)")]
    [InlineData("a\rb", " Macintosh (CR)")]
    [InlineData("a\n\rb", " Unix (LF)")]
    [InlineData("ab", " Windows (CRLF)")]
    public void R029_TheStatusBar_ShowsTheFilesFirstLineEnd(string text, string shown)
    {
        Assert.Equal(shown, Opened("a.txt", Encoding.UTF8.GetBytes(text)).StatusBar.LineEnding);
    }

    /// <summary>R-029's example: Enter after <c>b</c>, and Save.</summary>
    [Fact]
    public void R029_EnterInAnLfFile_ThenSave_WritesLf_AndKeepsTheOthers()
    {
        WindowModel model = Opened("a.txt", "a\nb\n"u8);
        Assert.Equal(" Unix (LF)", model.StatusBar.LineEnding);

        model.Editor.MoveTo(3, extend: false);
        model.Editor.InsertLineBreak();
        model.Execute(CommandId.Save);

        Assert.Equal("a\nb\n\n"u8.ToArray(), File.ReadAllBytes(In("a.txt")));
    }

    [Fact]
    public void R030_AFileTheUserMayNotRead_ShowsString26_AndTheTextBeforeStays()
    {
        WindowModel model = Opened("before.txt", "abc"u8);
        string path = Write("denied.txt", "secret"u8);
        using (Denied(path, FileSystemRights.ReadData))
        {
            files.OpenAnswers.Enqueue(new OpenChoice(path, null));
            model.Execute(CommandId.Open);
        }

        Message message = files.Messages.Single();
        Assert.Equal(
            $"{path}\nYou do not have permission to open this file. See the owner of the file or an administrator to obtain permission.",
            message.Text);
        Assert.Equal(("Notepad Dark for Windows 10", MessageIcon.Warning), (message.Caption, message.Icon));
        Assert.Equal(("before.txt" + Title, "abc"), (model.Title, Docs.Text(model.Editor.Document)));
    }

    [Fact]
    public void R030_AFileHeldWithoutSharing_OrGone_ShowsWindowsText_WithoutThePath()
    {
        WindowModel model = NewWindow();
        string held = Write("held.txt", "abc"u8);
        using (new FileStream(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            files.OpenAnswers.Enqueue(new OpenChoice(held, null));
            model.Execute(CommandId.Open);
        }

        files.OpenAnswers.Enqueue(new OpenChoice(In("gone.txt"), null));
        model.Execute(CommandId.Open);

        Assert.Equal([InUse, "The system cannot find the file specified."], files.Messages.Select(m => m.Text));
        Assert.All(files.Messages, m => Assert.Equal(("Notepad Dark for Windows 10", MessageIcon.Warning), (m.Caption, m.Icon)));
        Assert.Equal("Untitled" + Title, model.Title);
    }

    [Fact]
    public void R030_ALogBeingWritten_Opens()
    {
        string log = Write("app.log", "one\r\n"u8);
        using FileStream writer = new(log, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        WindowModel model = NewWindow();
        files.OpenAnswers.Enqueue(new OpenChoice(log, null));

        model.Execute(CommandId.Open);

        Assert.Equal(("app.log" + Title, "one\r\n"), (model.Title, Docs.Text(model.Editor.Document)));
        Assert.Empty(files.Messages);
    }

    /// <summary>R-030's example, and the other files Ctrl+S cannot write: Save As opens on their name, with no message.</summary>
    [Theory]
    [InlineData("read-only")]
    [InlineData("denied")]
    [InlineData("held")]
    [InlineData("folder gone")]
    public void R030_CtrlSOnAFileThatCannotBeWritten_OpensSaveAs_OfferingItsName(string why)
    {
        Directory.CreateDirectory(In("sub"));
        string path = Write(Path.Combine("sub", "ro.txt"), "abc"u8);
        WindowModel model = Open(path);
        model.Editor.TypeText("x");
        files.Log.Clear();
        files.SaveAsAnswers.Enqueue(null);
        using IDisposable? unwritable = why switch
        {
            "denied" => Denied(path, FileSystemRights.WriteData),
            "held" => new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read),
            _ => null,
        };
        if (why == "read-only")
        {
            File.SetAttributes(path, FileAttributes.ReadOnly);
        }
        else if (why == "folder gone")
        {
            Directory.Delete(In("sub"), recursive: true);
        }

        model.Execute(CommandId.Save);

        Assert.Equal(["save as ro.txt Utf8"], files.Log);
        Assert.Equal("*ro.txt" + Title, model.Title);
        if (why == "read-only")
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    /// <summary>
    /// A file that cannot be written opens Save As before string 27 asks about its characters, as
    /// Notepad opens the file before it asks.
    /// </summary>
    [Theory]
    [InlineData("read-only")]
    [InlineData("in a folder that takes no new files")]
    [InlineData("held by a reader that shares no deletes")]
    public void R030_CtrlSOnAnAnsiFileThatCannotBeWritten_OpensSaveAs_BeforeItAsksAboutItsCharacters(string why)
    {
        string inner = In("sub");
        Directory.CreateDirectory(inner);
        string path = Write(Path.Combine("sub", "ro.txt"), [0xE9]);
        WindowModel model = Open(path);
        Assert.Equal(TextEncodingKind.Ansi, model.Editor.Document.Encoding);
        model.Editor.TypeText("\u0103");
        files.Log.Clear();
        files.MessageAnswers.Enqueue(MessageButton.Cancel);
        files.SaveAsAnswers.Enqueue(null);
        if (why == "read-only")
        {
            File.SetAttributes(path, FileAttributes.ReadOnly);
        }

        using (IDisposable? unwritable = why switch
        {
            "in a folder that takes no new files" => DeniedNewFiles(inner),
            "held by a reader that shares no deletes" => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite),
            _ => null,
        })
        {
            model.Execute(CommandId.Save);
        }

        File.SetAttributes(path, FileAttributes.Normal);
        Assert.Equal(["save as ro.txt Ansi"], files.Log);
        Assert.Equal("*ro.txt" + Title, model.Title);
        Assert.Equal([path], Directory.GetFiles(inner));
    }

    /// <summary>A file that can be written is asked about, and nothing is left beside it after Cancel (R-025, R-073).</summary>
    [Fact]
    public void R073_CancelInString27_AfterCtrlS_LeavesTheFileAloneInItsFolder()
    {
        string path = Write("a.txt", [0xE9]);
        WindowModel model = Open(path);
        model.Editor.TypeText("\u0103");
        files.Log.Clear();
        files.MessageAnswers.Enqueue(MessageButton.Cancel);

        model.Execute(CommandId.Save);

        Assert.Equal([$"message {Messages.LosesUnicode(path).Text}"], files.Log);
        Assert.Equal([path], Directory.GetFiles(folder));
        Assert.Equal([0xE9], File.ReadAllBytes(path));
    }

    /// <summary>A disk with no room is no reason for Save As: string 27 asks, and the save then tells (ADR 0055).</summary>
    [Fact]
    public void R031_AFullDisk_IsToldAfterString27()
    {
        files.Save = files.Save with { Before = stage => { if (stage == SaveStage.Create) { throw new IOException("full", unchecked((int)0x80070070)); } } };
        string path = Write("a.txt", [0xE9]);
        WindowModel model = Open(path);
        model.Editor.TypeText("\u0103");
        files.Log.Clear();
        files.MessageAnswers.Enqueue(MessageButton.Ok);

        model.Execute(CommandId.Save);

        Assert.Equal([$"message {Messages.LosesUnicode(path).Text}", "message There is not enough space on the disk."], files.Log);
    }

    /// <summary>Whether a large text's file can be written is asked by the runner, as a share that does not answer takes half a minute.</summary>
    [Fact]
    public void R056_WhetherALargeAnsiFileCanBeWritten_IsAskedInTheBackground()
    {
        byte[] text = LargeText();
        text[0] = 0xE9;
        string path = Write("large.txt", text);
        WindowModel model = Open(path);
        Assert.Equal(TextEncodingKind.Ansi, model.Editor.Document.Encoding);
        model.Editor.TypeText("\u0103");
        files.Log.Clear();
        files.SaveAsAnswers.Enqueue(null);
        files.MessageAnswers.Enqueue(MessageButton.Cancel);

        // Writable until the runner is at work: asked before, it would be found so.
        files.Meanwhile = () => File.SetAttributes(path, FileAttributes.ReadOnly);

        model.Execute(CommandId.Save);

        Assert.Equal(["background", "save as large.txt Ansi"], files.Log);
    }

    /// <summary>
    /// Trying the file leaves nothing behind where the user may add files and not delete them: the
    /// text's file is gone, and Cancel in string 27 makes none (R-073).
    /// </summary>
    [Fact]
    public void R073_CancelInString27_LeavesNoNewFile_WhereNoneMayBeDeleted()
    {
        string inner = In("sub");
        Directory.CreateDirectory(inner);
        string path = Write(Path.Combine("sub", "a.txt"), [0xE9]);
        WindowModel model = Open(path);
        model.Editor.TypeText("\u0103");
        files.Log.Clear();
        files.MessageAnswers.Enqueue(MessageButton.Cancel);
        File.Delete(path);

        using (DeniedDeletes(inner))
        {
            model.Execute(CommandId.Save);
        }

        Assert.Equal([$"message {Messages.LosesUnicode(path).Text}"], files.Log);
        Assert.Empty(Directory.GetFiles(inner));
    }

    /// <summary>
    /// How large a file is, is known without opening it: an open can have to wait, for another computer
    /// or a virus scanner, and here it fails, as another program holds the file.
    /// </summary>
    [Fact]
    public void ALargeFileThatDoesNotOpen_IsTriedInTheBackground()
    {
        string path = Write("large.txt", LargeText());
        WindowModel model = NewWindow();
        files.OpenAnswers.Enqueue(new OpenChoice(path, null));
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            model.Execute(CommandId.Open);
        }

        Assert.Equal(["open", "background", $"message {InUse}"], files.Log);
    }

    /// <summary>A large file opened through a symbolic link is opened in the background too: the link's own size is 0.</summary>
    [SymbolicLinkFact]
    public void ALargeFileThroughALink_IsOpenedInTheBackground()
    {
        string link = In("link.txt");
        File.CreateSymbolicLink(link, Write("large.txt", LargeText()));

        Open(link);

        Assert.Equal(["open", "background"], files.Log);
    }

    /// <summary>Once the name is chosen a failure is told: string 26 where Windows denies access, else Windows' text.</summary>
    [Fact]
    public void R030_ASaveAsThatFails_TellsWhy_AndTheTextKeepsItsChanges()
    {
        WindowModel model = NewWindow();
        model.Editor.TypeText("x");
        string denied = Write("denied.txt", "old"u8);
        using (Denied(denied, FileSystemRights.WriteData))
        {
            files.SaveAsAnswers.Enqueue(new SaveAsChoice(denied, TextEncodingKind.Utf8));
            model.Execute(CommandId.SaveAs);
        }

        files.SaveAsAnswers.Enqueue(new SaveAsChoice(Path.Combine(folder, "gone", "x.txt"), TextEncodingKind.Utf8));
        model.Execute(CommandId.SaveAs);

        Assert.Equal([Messages.NoPermission(denied).Text, "The system cannot find the path specified."], files.Messages.Select(m => m.Text));
        Assert.Equal(("*Untitled" + Title, "old"), (model.Title, File.ReadAllText(denied)));
    }

    /// <summary>R-031 through the flow: a disk that fills while the text is written, after Ctrl+S.</summary>
    [Fact]
    public void R031_AFullDisk_ShowsWindowsText_AndLeavesTheFileAsItWas()
    {
        files.Save = files.Save with { Before = stage => { if (stage == SaveStage.Flush) { throw new IOException("full", unchecked((int)0x80070070)); } } };
        WindowModel model = Opened("list.txt", "abc"u8);
        model.Editor.TypeText("x");

        model.Execute(CommandId.Save);

        Assert.Equal(["message There is not enough space on the disk."], files.Log);
        Assert.Equal(("*list.txt" + Title, "abc"), (model.Title, File.ReadAllText(In("list.txt"))));
        Assert.Equal([In("list.txt")], Directory.GetFiles(folder));
    }

    /// <summary>An error without Windows' code never shows its text for no error, which says that all went well.</summary>
    [Fact]
    public void R030_AnErrorWithoutACode_ShowsStrings1And14()
    {
        Assert.Equal(Messages.CannotCreate("p").Text, Messages.WindowsError(0, Messages.CannotCreate("p")).Text);
        Assert.Equal("Cannot open the p file.\n\nMake sure that there is a disk in the drive you specified.", Messages.WindowsError(0, Messages.CannotOpen("p")).Text);
        Assert.Equal("The system cannot find the path specified.", Messages.WindowsError(3, Messages.CannotOpen("p")).Text);
    }

    [Fact]
    public void R052_AFileOverTheLimit_ShowsString8_AndASaveOverIt_String7()
    {
        files.Open = files.Open with { MaxLength = 4 };
        files.Save = files.Save with { MaxFileBytes = 4 };
        WindowModel model = NewWindow();
        files.OpenAnswers.Enqueue(new OpenChoice(Write("big.log", "12345"u8), null));
        model.Execute(CommandId.Open);
        Assert.Equal($"The {In("big.log")} file is too large for Notepad Dark for Windows 10.\n\nUse another editor to edit the file.", files.Messages.Single().Text);

        model.Editor.TypeText("12345");
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("new.txt"), TextEncodingKind.Utf8));
        model.Execute(CommandId.Save);

        Assert.Equal(Messages.NotEnoughMemory().Text, files.Messages[1].Text);
        Assert.Equal("*Untitled" + Title, model.Title);
        Assert.False(File.Exists(In("new.txt")));
    }

    /// <summary>An edit and a copy over the limits show string 7 and change nothing (R-052, R-054).</summary>
    [Fact]
    public void R052_AnEditOverTheLimit_ShowsString7()
    {
        FakeClipboard clipboard = new() { Held = "123456" };
        EditorLimits limits = new() { MaxFileBytes = 5, MaxClipboardUnits = 2 };
        WindowModel model = Track(new WindowModel(TextDocument.CreateEmpty(1252), new FixedMeasurer(), files.Services(clipboard, new NoShell(), new NoClock()), limits));

        model.Execute(CommandId.Paste);
        Assert.Equal((1, 0L), (files.Messages.Count, model.Editor.Document.Length));

        model.Editor.TypeText("abc");
        model.Editor.SelectAll();
        model.Execute(CommandId.Copy);
        model.Execute(CommandId.Cut);
        Assert.Equal((3, 3L, "123456"), (files.Messages.Count, model.Editor.Document.Length, clipboard.Held));
        Assert.All(files.Messages, m => Assert.Equal(Messages.NotEnoughMemory().Text, m.Text));

        model.Report(EditResult.Nothing);
        model.Report(EditResult.Done);
        Assert.Equal(3, files.Messages.Count);
    }

    /// <summary>A large file is saved by the runner; meanwhile the model takes no command, and does not let the window close.</summary>
    [Fact]
    public void R056_WhileALargeFileIsSaved_NoCommandIsTaken()
    {
        byte[] lines = new byte[WindowModel.BackgroundLimit + 1];
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = i % 64 == 63 ? (byte)'\n' : (byte)'a';
        }

        string path = Write("large.txt", lines);
        WindowModel model = Open(path);
        Assert.Equal(["open", "background"], files.Log);
        files.Log.Clear();
        model.Editor.TypeText("x");
        List<bool> busy = [];
        model.BusyChanged += (_, _) => busy.Add(model.IsBusy);
        files.Meanwhile = () =>
        {
            Assert.True(model.IsBusy);
            Assert.False(model.RequestClose());
            Assert.True(model.PressKey('Z', KeyModifiers.Control));
            model.Execute(CommandId.New);
            Assert.Equal(WindowModel.BackgroundLimit + 2, model.Editor.Document.Length);
        };

        model.Execute(CommandId.Save);

        Assert.Equal(["background"], files.Log);
        Assert.Equal([true, false], busy);
        Assert.Equal(("large.txt" + Title, WindowModel.BackgroundLimit + 2), (model.Title, new FileInfo(path).Length));
    }

    /// <summary>Memory that runs out while a file is opened or saved shows string 7, and the text stays.</summary>
    [Fact]
    public void R052_MemoryRunningOut_WhileSaving_ShowsString7()
    {
        files.Save = files.Save with { Before = _ => throw new InsufficientMemoryException() };
        WindowModel model = Opened("list.txt", "abc"u8);
        model.Editor.TypeText("x");

        model.Execute(CommandId.Save);

        Assert.Equal([Messages.NotEnoughMemory().Text], files.Messages.Select(m => m.Text));
        Assert.Equal("*list.txt" + Title, model.Title);
    }

    /// <summary>R-077's example, and a named text emptied.</summary>
    [Fact]
    public void R077_AnEmptyUntitledText_HasNoChanges_AndANamedOneDoes()
    {
        WindowModel model = NewWindow();
        model.Editor.TypeText("a");
        Assert.Equal("*Untitled" + Title, model.Title);
        model.Execute(CommandId.Undo);
        Assert.Equal("Untitled" + Title, model.Title);
        Assert.True(model.RequestClose());
        Assert.Empty(files.Log);

        WindowModel named = Opened("list.txt", "a"u8);
        named.Editor.DeleteForward();
        Assert.Equal("*list.txt" + Title, named.Title);
        files.PromptAnswers.Enqueue(SaveAnswer.Cancel);
        Assert.False(named.RequestClose());
    }

    /// <summary>R-078: Windows' text of the error; another program's error is not the model's to show.</summary>
    [Fact]
    public void R078_AFileThatCanNoLongerBeRead_ShowsWindowsText()
    {
        WindowModel model = NewWindow();

        Assert.True(model.ReportReadError(new EndOfStreamException()));
        Assert.False(model.ReportReadError(new InvalidOperationException()));

        Message message = files.Messages.Single();
        Assert.Equal(("Reached the end of the file.", MessageIcon.Warning), (message.Text, message.Icon));
    }

    /// <summary>New and Open let go of a file that can no longer be read, and the window shows the other text.</summary>
    [Theory]
    [InlineData(CommandId.New, "", "Untitled")]
    [InlineData(CommandId.Open, "other", "other.txt")]
    public void R078_OnceTheFileCannotBeRead_AnotherTextShowsAllTheSame(CommandId command, string text, string name)
    {
        WindowModel model = Failing(out FailingSource source);
        files.OpenAnswers.Enqueue(new OpenChoice(Write("other.txt", "other"u8), null));
        bool told = false;
        model.Changed += (_, _) => told = true;
        source.FailAfter(0);

        model.Execute(command);

        Assert.Equal((text, name + Title, true), (TopLine(model), model.Title, told));
        Assert.Empty(files.Messages);
    }

    /// <summary>What is typed over the whole text of such a file is there to see, to select and to save.</summary>
    [Fact]
    public void R078_OnceTheFileCannotBeRead_WhatIsTypedOverItAll_ShowsAndIsSaved()
    {
        WindowModel model = Failing(out FailingSource source);
        source.FailAfter(0);
        model.Execute(CommandId.SelectAll);

        model.Editor.TypeText("notes");
        model.View.SelectWordAtPoint(20, 5);

        Assert.Equal(("notes", "*big.log" + Title), (TopLine(model), model.Title));
        Assert.Equal((0L, 5L), (model.Editor.SelectionStart, model.Editor.SelectionEnd));
        model.Execute(CommandId.Save);
        Assert.Equal("notes", File.ReadAllText(In("big.log")));
    }

    /// <summary>
    /// Closing, then Save, then Save As in ANSI, which looks through the text for characters ANSI
    /// cannot hold: what cannot be read is told, and the window stays with its changes.
    /// </summary>
    [Fact]
    public void R078_OnceTheFileCannotBeRead_SavingItInAnsi_TellsWhy_AndTheWindowStays()
    {
        WindowModel model = Failing(out FailingSource source);
        model.Editor.TypeText("x");
        source.FailAfter(0);
        files.PromptAnswers.Enqueue(SaveAnswer.Save);
        files.SaveAsAnswers.Enqueue(new SaveAsChoice(In("ansi.txt"), TextEncodingKind.Ansi));

        Assert.False(model.RequestClose());

        Assert.Equal([$"prompt {In("big.log")}", "save as big.log Utf8", "message Reached the end of the file."], files.Log);
        Assert.Equal((true, false), (model.HasChanges, File.Exists(In("ansi.txt"))));
    }

    /// <summary>
    /// The view keeps its top line across a save that reads the text anew before its lines are
    /// counted, though what was typed above it takes other positions in the file.
    /// </summary>
    [Fact]
    public void R059_TheView_KeepsItsTopLine_AcrossASaveOfAHeldFile()
    {
        files.Open = files.Open with { ReadWholeLimit = 8, SynchronousScanLimit = 0 };
        files.Save = files.Save with { ReadWholeLimit = 8, SynchronousScanLimit = 0 };
        WindowModel model = Opened("held.txt", Encoding.UTF8.GetBytes(string.Concat(Enumerable.Range(0, 400).Select(i => $"line {i:000}\r\n"))));
        model.Editor.TypeText(new string('\u0103', 30));
        model.View.ScrollTo(200);
        string before = TopLine(model);

        model.Execute(CommandId.Save);

        Assert.Equal((before, "held.txt" + Title), (TopLine(model), model.Title));
    }

    /// <summary>The text of the view's top row.</summary>
    private static string TopLine(WindowModel model) => model.View.Rows[0].Layout.Text;

    /// <summary>Does what would lose the changes.</summary>
    /// <returns>Whether it was done.</returns>
    private bool Leave(WindowModel model, Leaving how)
    {
        TextDocument before = model.Editor.Document;
        switch (how)
        {
            case Leaving.New:
                model.Execute(CommandId.New);
                return !ReferenceEquals(before, model.Editor.Document) && model.Editor.Document.Path is null;
            case Leaving.Open:
                int opened = files.Log.Count(l => l == "open");
                files.OpenAnswers.Clear();
                files.OpenAnswers.Enqueue(null);
                model.Execute(CommandId.Open);
                return files.Log.Count(l => l == "open") > opened;
            default:
                return model.RequestClose();
        }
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

    /// <summary>A new window.</summary>
    private WindowModel NewWindow() =>
        Track(new WindowModel(TextDocument.CreateEmpty(1252), new FixedMeasurer(), files.Services(new FakeClipboard(), new NoShell(), new NoClock())));

    /// <summary>A window on a file whose reads can fail, <c>big.log</c>, scrolled down.</summary>
    private WindowModel Failing(out FailingSource source)
    {
        string text = string.Concat(Enumerable.Range(0, 4000).Select(i => $"line {i:0000}\r\n"));
        WindowModel model = Track(new WindowModel(
            FailingSource.Document(text, In("big.log"), out source), new FixedMeasurer(), files.Services(new FakeClipboard(), new NoShell(), new NoClock())));
        model.View.ScrollTo(3000);
        Assert.Equal("line 3000", TopLine(model));
        return model;
    }

    /// <summary>A window on a new file, opened through its command; what that asked is taken off the log.</summary>
    private WindowModel Opened(string name, ReadOnlySpan<byte> bytes)
    {
        WindowModel model = Open(Write(name, bytes));
        files.Log.Clear();
        return model;
    }

    /// <summary>A window on a file, opened through its command.</summary>
    private WindowModel Open(string path)
    {
        WindowModel model = NewWindow();
        files.OpenAnswers.Enqueue(new OpenChoice(path, null));
        model.Execute(CommandId.Open);
        Assert.Equal(path, model.Editor.Document.Path);
        return model;
    }

    /// <summary>Gives a model a view of Notepad's size, and lets its file go at the test's end.</summary>
    private WindowModel Track(WindowModel model)
    {
        model.View.Resize(767, 524, 4, 3);
        models.Add(model);
        return model;
    }

    /// <summary>The bytes of a text just large enough for the runner, in lines of 100.</summary>
    private static byte[] LargeText()
    {
        byte[] lines = new byte[WindowModel.BackgroundLimit + 1];
        Array.Fill(lines, (byte)'a');
        for (int i = 99; i < lines.Length; i += 100)
        {
            lines[i] = (byte)'\n';
        }

        return lines;
    }

    /// <summary>Denies the user new files in a folder until disposed; those in it stay writable.</summary>
    private static Undo DeniedNewFiles(string path) => DeniedInFolder(
        path, new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny));

    /// <summary>Denies the user until disposed to delete what is in a folder or comes into it.</summary>
    private static Undo DeniedDeletes(string path) => DeniedInFolder(
        path,
        new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.DeleteSubdirectoriesAndFiles, AccessControlType.Deny),
        new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!, FileSystemRights.Delete, InheritanceFlags.ObjectInherit, PropagationFlags.InheritOnly, AccessControlType.Deny));

    /// <summary>Adds rules to a folder's permissions until disposed.</summary>
    private static Undo DeniedInFolder(string path, params FileSystemAccessRule[] rules)
    {
        DirectoryInfo directory = new(path);
        DirectorySecurity security = directory.GetAccessControl();
        Array.ForEach(rules, security.AddAccessRule);
        directory.SetAccessControl(security);
        return new Undo(() =>
        {
            DirectorySecurity after = directory.GetAccessControl();
            Array.ForEach(rules, rule => after.RemoveAccessRule(rule));
            directory.SetAccessControl(after);
        });
    }

    /// <summary>Denies the user a right on a file until disposed.</summary>
    private static Undo Denied(string path, FileSystemRights right)
    {
        FileInfo file = new(path);
        FileSystemAccessRule rule = new(WindowsIdentity.GetCurrent().User!, right, AccessControlType.Deny);
        FileSecurity security = file.GetAccessControl();
        security.AddAccessRule(rule);
        file.SetAccessControl(security);
        return new Undo(() =>
        {
            FileSecurity after = file.GetAccessControl();
            after.RemoveAccessRule(rule);
            file.SetAccessControl(after);
        });
    }

    /// <summary>Does something when disposed.</summary>
    private sealed class Undo(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }

    /// <summary>Compares messages by what they show: a record compares its list of buttons by reference.</summary>
    private sealed class MessageComparer : IEqualityComparer<Message>
    {
        public static readonly MessageComparer Instance = new();

        public bool Equals(Message? x, Message? y) =>
            x is not null && y is not null && (x.Caption, x.Text, x.Icon) == (y.Caption, y.Text, y.Icon) && x.Buttons.SequenceEqual(y.Buttons);

        public int GetHashCode(Message obj) => obj.Text.GetHashCode(StringComparison.Ordinal);
    }

    /// <summary>A prompt during which Windows ends the session.</summary>
    private sealed class SessionEndingPrompt : ISavePrompt
    {
        public WindowModel? Model { get; set; }

        public int Asked { get; private set; }

        public bool Second { get; private set; }

        public SaveAnswer Ask(string name)
        {
            Asked++;
            Second = Asked == 1 && Model!.RequestSessionEnd();
            return SaveAnswer.Cancel;
        }
    }

    /// <summary>A prompt in place of what meets a file that fails in the middle of a flow.</summary>
    private sealed class FailingPrompt : ISavePrompt
    {
        public SaveAnswer Ask(string name) => throw new EndOfStreamException();
    }

    /// <summary>A fact that runs only where Windows lets the user make a symbolic link: an administrator, or with developer mode on.</summary>
    private sealed class SymbolicLinkFactAttribute : FactAttribute
    {
        public SymbolicLinkFactAttribute()
        {
            string link = Path.Combine(Path.GetTempPath(), $"NotepadDark10.{Guid.NewGuid():N}.link");
            try
            {
                File.CreateSymbolicLink(link, "nothing");
                File.Delete(link);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Skip = $"Windows makes no symbolic link for this user: {e.Message}";
            }
        }
    }

    private sealed class NoShell : IShell
    {
        public void OpenUrl(string address) => throw new InvalidOperationException();

        public void StartNewWindow() => throw new InvalidOperationException();

        public void AddToRecentFiles(string path)
        {
        }
    }

    private sealed class NoClock : IClock
    {
        public DateTime Now => throw new InvalidOperationException();
    }
}
