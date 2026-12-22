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

using System.Globalization;
using System.Text;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using NotepadDark10.Tests.Layout;
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>
/// The window's model driven through its commands and keys, with fake services: R-004, R-011,
/// R-012, R-021, R-027, R-032, R-033, R-034, R-039, R-045 and R-046.
/// </summary>
public class WindowModelTests
{
    /// <summary>The test text of the reference's "Enabled and checked".</summary>
    private const string TestText = "alpha beta\r\ngamma\r\ndelta alpha";

    private readonly FakeClipboard clipboard = new();
    private readonly FakeShell shell = new();
    private readonly FakeClock clock = new() { Now = new DateTime(2026, 12, 18, 14, 5, 9) };

    [Fact]
    public void R004_TheTitle_IsUntitled_AndStarredOnceTyped()
    {
        WindowModel model = Model(TextDocument.CreateEmpty(1252));
        Assert.Equal("Untitled - Notepad Dark for Windows 10", model.Title);

        model.Editor.TypeText("a");

        Assert.Equal("*Untitled - Notepad Dark for Windows 10", model.Title);
    }

    /// <summary>R-011's first example, and the caret alone.</summary>
    [Fact]
    public void R011_WithAlphaSelected_CutCopyDeleteAndSearchWithBingAreEnabled()
    {
        WindowModel model = Opened(TestText);
        CommandId[] selectionCommands = [CommandId.Cut, CommandId.Copy, CommandId.Delete, CommandId.SearchWithBing];
        Assert.All(selectionCommands, c => Assert.False(model.CanExecute(c), $"{c} with the caret alone"));

        model.Editor.MoveTo(5, extend: true);

        Assert.All(selectionCommands, c => Assert.True(model.CanExecute(c), $"{c} with alpha selected"));
    }

    /// <summary>R-011's third example.</summary>
    [Fact]
    public void R011_WithAnEmptyText_FindFindNextAndFindPreviousAreGrey_ReplaceIsEnabled()
    {
        WindowModel model = Opened(TestText);
        Assert.True(model.CanExecute(CommandId.Find));

        model.Editor.SelectAll();
        model.Editor.Backspace();

        Assert.False(model.CanExecute(CommandId.Find));
        Assert.False(model.CanExecute(CommandId.FindNext));
        Assert.False(model.CanExecute(CommandId.FindPrevious));
        Assert.True(model.CanExecute(CommandId.Replace));
    }

    /// <summary>Of R-011's second example the half Word Wrap off allows: stage 14 of the plan turns it on.</summary>
    [Fact]
    public void R011_GoTo_IsEnabledWithWordWrapOff()
    {
        WindowModel model = Opened(TestText);

        Assert.False(model.IsWordWrapOn);
        Assert.True(model.CanExecute(CommandId.GoTo));
    }

    [Fact]
    public void R011_Undo_IsGreyAfterOpening_AndEnabledOnceThereIsAnEditToUndo()
    {
        WindowModel model = Opened(TestText);
        Assert.False(model.CanExecute(CommandId.Undo));

        model.Editor.TypeText("x");
        Assert.True(model.CanExecute(CommandId.Undo));

        model.Execute(CommandId.Undo);
        Assert.True(model.CanExecute(CommandId.Undo));
    }

    [Fact]
    public void R011_Paste_IsEnabledWhileTheClipboardHoldsText()
    {
        WindowModel model = Opened(TestText);
        Assert.False(model.CanExecute(CommandId.Paste));

        clipboard.Held = "x";

        Assert.True(model.CanExecute(CommandId.Paste));
    }

    [Fact]
    public void R011_WordWrapAndStatusBar_AreAlwaysEnabled_AndCheckedWhileOn()
    {
        WindowModel model = Opened(string.Empty);
        Assert.True(model.CanExecute(CommandId.WordWrap));
        Assert.False(model.IsChecked(CommandId.WordWrap));
        Assert.True(model.CanExecute(CommandId.StatusBar));
        Assert.True(model.IsChecked(CommandId.StatusBar));

        model.Execute(CommandId.StatusBar);

        Assert.True(model.CanExecute(CommandId.StatusBar));
        Assert.False(model.IsChecked(CommandId.StatusBar));
        Assert.False(model.IsStatusBarVisible);
    }

    [Theory]
    [InlineData("")]
    [InlineData(TestText)]
    public void R011_EveryOtherItem_IsAlwaysEnabled_AndNoneChecked(string text)
    {
        WindowModel model = Opened(text);
        CommandId[] always =
        [
            CommandId.New, CommandId.NewWindow, CommandId.Open, CommandId.Save, CommandId.SaveAs,
            CommandId.PageSetup, CommandId.Print, CommandId.Exit, CommandId.Replace, CommandId.SelectAll,
            CommandId.TimeDate, CommandId.Font, CommandId.ZoomIn, CommandId.ZoomOut,
            CommandId.RestoreDefaultZoom, CommandId.About,
        ];

        Assert.All(always, c => Assert.True(model.CanExecute(c), c.ToString()));
        Assert.All(Enum.GetValues<CommandId>().Where(c => c != CommandId.StatusBar), c => Assert.False(model.IsChecked(c), c.ToString()));
    }

    /// <summary>The context menu's states as measured in Notepad's, with the clipboard empty.</summary>
    [Fact]
    public void R012_TheContextMenu_IsEnabledAsNotepads()
    {
        WindowModel model = Opened(TestText);
        Assert.Equal("Undo- Cut- Copy- Paste- Delete- SelectAll+", ContextStates(model));

        model.Editor.MoveTo(5, extend: true);
        Assert.Equal("Undo- Cut+ Copy+ Paste- Delete+ SelectAll+", ContextStates(model));

        model.Editor.SelectAll();
        Assert.Equal("Undo- Cut+ Copy+ Paste- Delete+ SelectAll-", ContextStates(model));
        Assert.True(model.CanExecute(CommandId.SelectAll), "the Edit menu's Select All stays enabled");

        model.Editor.MoveToEnd(extend: false);
        model.Editor.TypeText("x");
        Assert.Equal("Undo+ Cut- Copy- Paste- Delete- SelectAll+", ContextStates(model));

        clipboard.Held = "y";
        Assert.Equal("Undo+ Cut- Copy- Paste+ Delete- SelectAll+", ContextStates(model));
    }

    /// <summary>R-012's example: Cut enabled with <c>beta</c> selected, grey with nothing, Select All grey after Ctrl+A.</summary>
    [Fact]
    public void R012_CutAndSelectAll_FollowTheSelection_AsTheExampleSays()
    {
        WindowModel model = Opened(TestText);
        model.Editor.MoveTo(6, extend: false);
        model.Editor.MoveTo(10, extend: true);
        Assert.True(model.CanExecuteFromContextMenu(CommandId.Cut));

        model.Editor.MoveTo(6, extend: false);
        Assert.False(model.CanExecuteFromContextMenu(CommandId.Cut));

        Assert.True(model.PressKey('A', KeyModifiers.Control));
        Assert.False(model.CanExecuteFromContextMenu(CommandId.SelectAll));
    }

    /// <summary>R-032's example, through the menu and both keys.</summary>
    [Theory]
    [InlineData("menu")]
    [InlineData("Ctrl+Z")]
    [InlineData("Alt+Backspace")]
    public void R032_TypingAbcThenUndo_EmptiesTheText_AndUndoAgainShowsAbcSelected(string how)
    {
        WindowModel model = Opened(string.Empty);
        model.Editor.TypeText("abc");

        Undo(model, how);
        Assert.Equal("|", State(model));

        Undo(model, how);
        Assert.Equal("[abc]", State(model));
    }

    /// <summary>R-033's example: Ctrl+X on <c>beta</c> of <c>alpha beta</c>.</summary>
    [Fact]
    public void R033_CtrlXOnBeta_LeavesAlpha_AndPutsBetaOnTheClipboard()
    {
        WindowModel model = Opened("alpha beta");
        model.Editor.MoveTo(6, extend: false);
        model.Editor.MoveTo(10, extend: true);

        Assert.True(model.PressKey('X', KeyModifiers.Control));

        Assert.Equal("alpha |", State(model));
        Assert.Equal("beta", clipboard.Held);
    }

    [Fact]
    public void R033_CopyAndPaste_ThroughTheMenu_MakePastedLineEndsTheTexts()
    {
        WindowModel model = Opened("a\nb");
        model.Editor.MoveTo(1, extend: true);
        model.Execute(CommandId.Copy);
        Assert.Equal("a", clipboard.Held);

        clipboard.Held = "x\r\ny";
        model.Editor.MoveToEnd(extend: false);
        model.Execute(CommandId.Paste);

        Assert.Equal("a\nbx\ny|", State(model));
    }

    [Fact]
    public void R033_DeleteAndSelectAll_ThroughTheMenu()
    {
        WindowModel model = Opened("alpha beta");
        model.Execute(CommandId.SelectAll);
        Assert.Equal("[alpha beta]", State(model));

        model.Editor.MoveTo(5, extend: false);
        model.Editor.MoveTo(10, extend: true);
        model.Execute(CommandId.Delete);

        Assert.Equal("alpha|", State(model));
    }

    [Fact]
    public void R033_CtrlInsert_Copies_AndCtrlC_WithNothingSelected_DoesNothing()
    {
        WindowModel model = Opened("alpha");
        clipboard.Held = "kept";

        Assert.True(model.PressKey('C', KeyModifiers.Control));
        Assert.Equal("kept", clipboard.Held);

        model.Editor.SelectAll();
        Assert.True(model.PressKey(VirtualKeys.Insert, KeyModifiers.Control));
        Assert.Equal("alpha", clipboard.Held);
    }

    /// <summary>R-034's example.</summary>
    [Fact]
    public void R034_WithWeatherClujSelected_CtrlE_OpensBingOnIt()
    {
        WindowModel model = Opened("weather Cluj");
        model.Editor.SelectAll();

        Assert.True(model.PressKey('E', KeyModifiers.Control));

        Assert.Equal(["https://go.microsoft.com/fwlink/?linkid=873217&q=weather%20Cluj&form=NPCTXT"], shell.Opened);
    }

    [Fact]
    public void R034_WithNothingSelected_SearchWithBingIsGrey_AndCtrlEOpensNothing()
    {
        WindowModel model = Opened("weather Cluj");

        Assert.False(model.CanExecute(CommandId.SearchWithBing));
        Assert.True(model.PressKey('E', KeyModifiers.Control));
        model.Execute(CommandId.SearchWithBing);

        Assert.Empty(shell.Opened);
    }

    /// <summary>The measured addresses of <c>docs/notepad-reference.md</c>, "Search with Bing, the text in the address".</summary>
    [Theory]
    [InlineData("alpha", "alpha")]
    [InlineData("weather Cluj", "weather%20Cluj")]
    [InlineData("a+b&c=d#e%f/g?h:i@j!k$l'm(n)o*p,q;r~s\"t<u>v[w]x\\y^z`{|}_.-", "a%2Bb%26c%3Dd%23e%25f%2Fg%3Fh%3Ai%40j%21k%24l%27m%28n%29o%2Ap%2Cq%3Br~s%22t%3Cu%3Ev%5Bw%5Dx%5Cy%5Ez%60%7B%7C%7D_.-")]
    [InlineData("\u00E9\u4E2D\U0001F600", "%C3%A9%E4%B8%AD%F0%9F%98%80")]
    [InlineData("a\tb\r\n  two  spaces  ", "a%09b%0D%0A%20%20two%20%20spaces")]
    [InlineData("\t tab and space \t", "tab%20and%20space")]
    [InlineData("   ", "")]
    [InlineData("\r\n", "")]
    [InlineData("\r\nend", "end")]
    [InlineData("\u00A0nbsp\u00A0", "%C2%A0nbsp%C2%A0")]
    [InlineData("\u3000ideographic\u3000", "%E3%80%80ideographic%E3%80%80")]
    [InlineData("\u0000nul", "nul")]
    [InlineData("a\u0000b", "a%20b")]
    public void R034_TheSelection_IsEscapedAsNotepadEscapesIt(string selected, string query)
    {
        Assert.Equal($"https://go.microsoft.com/fwlink/?linkid=873217&q={query}&form=NPCTXT", BingSearch.AddressFor(selected));
    }

    [Fact]
    public void R034_TheSelection_IsCutAt127CodeUnits_BeforeItsEndsAreTrimmed()
    {
        Assert.Equal(Address(new string('x', 127)), BingSearch.AddressFor(new string('x', 3000)));
        Assert.Equal(Address(new string('x', 124)), BingSearch.AddressFor("   " + new string('x', 130)));
        Assert.Equal(Address(new string('x', 126) + "%EF%BF%BD"), BingSearch.AddressFor(new string('x', 126) + "\U0001F600z"));

        static string Address(string query) => $"https://go.microsoft.com/fwlink/?linkid=873217&q={query}&form=NPCTXT";
    }

    [Fact]
    public void R034_ALongSelection_GivesItsFirst127CodeUnits()
    {
        WindowModel model = Opened(new string('y', 10_000));
        model.Editor.SelectAll();

        model.Execute(CommandId.SearchWithBing);

        Assert.Equal([$"https://go.microsoft.com/fwlink/?linkid=873217&q={new string('y', 127)}&form=NPCTXT"], shell.Opened);
    }

    /// <summary>A pair the 127th code unit splits gives Notepad's <c>%EF%BF%BD</c> through the model too.</summary>
    [Fact]
    public void R034_APairSplitAt127_GivesItsFirstHalf_AsNotepadDoes()
    {
        WindowModel model = Opened(new string('x', 126) + "\U0001F600z");
        model.Editor.SelectAll();

        model.Execute(CommandId.SearchWithBing);

        Assert.Equal([$"https://go.microsoft.com/fwlink/?linkid=873217&q={new string('x', 126)}%EF%BF%BD&form=NPCTXT"], shell.Opened);
    }

    /// <summary>R-039's example.</summary>
    [Fact]
    public void R039_F5_On18December2026At1405_TypesTheEnGbTimeAndDate_InPlaceOfTheSelection()
    {
        WindowModel model = Opened("[sel]");
        model.Editor.SelectAll();

        Assert.True(model.PressKey(VirtualKeys.F5, KeyModifiers.None));

        Assert.Equal("14:05 18/12/2026|", State(model));
    }

    [Fact]
    public void R039_TheFormat_IsTheShortTimeASpaceAndTheShortDate()
    {
        DateTime when = new(2026, 12, 18, 14, 5, 9);

        Assert.Equal("14:05 18/12/2026", TimeDateFormatter.Format(when, new CultureInfo("en-GB", useUserOverride: false)));
        Assert.Equal("14:05 18.12.2026", TimeDateFormatter.Format(when, new CultureInfo("de-DE", useUserOverride: false)));
    }

    /// <summary>A pattern of one letter, which Windows' region settings take, is that letter's field, as Windows reads it, not one of .NET's standard formats.</summary>
    [Fact]
    public void R039_APatternOfOneLetter_IsThatField()
    {
        CultureInfo culture = (CultureInfo)new CultureInfo("en-GB", useUserOverride: false).Clone();
        culture.DateTimeFormat.ShortTimePattern = "H";
        culture.DateTimeFormat.ShortDatePattern = "M";

        Assert.Equal("14 12", TimeDateFormatter.Format(new DateTime(2026, 12, 18, 14, 5, 9), culture));
    }

    /// <summary>Every step up to 500 % and down to 10 %, and the ends that change nothing.</summary>
    [Fact]
    public void R045_ZoomInAndOut_GoBy10Points_From10To500()
    {
        WindowModel model = Opened(string.Empty);
        Assert.Equal(100, model.Zoom);

        for (int expected = 110; expected <= 500; expected += 10)
        {
            model.Execute(CommandId.ZoomIn);
            Assert.Equal(expected, model.Zoom);
        }

        model.Execute(CommandId.ZoomIn);
        Assert.Equal(500, model.Zoom);
        Assert.Equal(" 500%", model.StatusBar.Zoom);

        for (int expected = 490; expected >= 10; expected -= 10)
        {
            model.Execute(CommandId.ZoomOut);
            Assert.Equal(expected, model.Zoom);
        }

        model.Execute(CommandId.ZoomOut);
        Assert.Equal(10, model.Zoom);
        Assert.Equal(" 10%", model.StatusBar.Zoom);
    }

    [Theory]
    [InlineData(VirtualKeys.OemPlus, 110)]
    [InlineData(VirtualKeys.Add, 110)]
    [InlineData(VirtualKeys.OemMinus, 90)]
    [InlineData(VirtualKeys.Subtract, 90)]
    public void R045_CtrlPlusAndMinus_OnEitherKeyboard_StepTheZoom(int key, int zoom)
    {
        WindowModel model = Opened(string.Empty);

        Assert.True(model.PressKey(key, KeyModifiers.Control));

        Assert.Equal(zoom, model.Zoom);
    }

    [Theory]
    [InlineData(VirtualKeys.D0)]
    [InlineData(VirtualKeys.NumPad0)]
    public void R045_Ctrl0_RestoresTheZoomTo100(int key)
    {
        WindowModel model = Opened(string.Empty);
        model.Execute(CommandId.ZoomIn);
        model.Execute(CommandId.ZoomIn);

        Assert.True(model.PressKey(key, KeyModifiers.Control));

        Assert.Equal(100, model.Zoom);
        Assert.Equal(" 100%", model.StatusBar.Zoom);
    }

    [Fact]
    public void R045_TheWheel_ZoomsAStepAWholeNotch()
    {
        WindowModel model = Opened(string.Empty);

        model.ZoomByWheel(120);
        Assert.Equal(110, model.Zoom);
        model.ZoomByWheel(240);
        Assert.Equal(130, model.Zoom);
        model.ZoomByWheel(-60);
        Assert.Equal(130, model.Zoom);
        model.ZoomByWheel(-60);
        Assert.Equal(120, model.Zoom);
    }

    [Fact]
    public void R045_ANewWindow_StartsAt100()
    {
        WindowModel first = Opened(string.Empty);
        first.Execute(CommandId.ZoomIn);

        Assert.Equal(100, Opened(string.Empty).Zoom);
    }

    /// <summary>R-046's example: the caret after <c>gam</c> on line 2 of a UTF-8 CRLF file.</summary>
    [Fact]
    public void R046_TheStatusBar_ShowsLineColumnZoomLineEndAndEncoding()
    {
        WindowModel model = Opened(TestText);
        model.Editor.MoveTo(15, extend: false);

        Assert.Equal(new StatusBarTexts(string.Empty, "  Ln 2, Col 4", " 100%", " Windows (CRLF)", " UTF-8"), model.StatusBar);
    }

    [Fact]
    public void R046_TheStatusBar_OfAnLfFile_InUtf16()
    {
        WindowModel model = Model(Docs.FromBytes(Encoding.Unicode.GetBytes("ab\ncd"), TextEncodingKind.Utf16LE));
        model.Editor.MoveToEnd(extend: false);

        Assert.Equal(new StatusBarTexts(string.Empty, "  Ln 2, Col 3", " 100%", " Unix (LF)", " UTF-16 LE"), model.StatusBar);
    }

    [Fact]
    public void R046_ANewWindow_ShowsLn1Col1_WindowsCrlf_Utf8()
    {
        WindowModel model = Model(TextDocument.CreateEmpty(1252));

        Assert.Equal(new StatusBarTexts(string.Empty, "  Ln 1, Col 1", " 100%", " Windows (CRLF)", " UTF-8"), model.StatusBar);
    }

    /// <summary>R-053: until the scan has counted the caret's line, the status bar shows <c>Ln ?</c>.</summary>
    [Fact]
    public void R053_WhileTheScanHasNotReachedTheCaret_TheLineIsAQuestionMark()
    {
        byte[] bytes = Encoding.UTF8.GetBytes("ab\r\ncde");
        FileText file = new(new MemoryByteSource(bytes), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        WindowModel model = Model(TextDocument.FromFile(file, path: null, 1252));
        model.Editor.MoveToEnd(extend: false);

        Assert.Equal("  Ln ?, Col 4", model.StatusBar.Position);
    }

    [Theory]
    [InlineData("menu")]
    [InlineData("Ctrl+W")]
    public void R027_ExitAndCtrlW_CloseTheWindow(string how)
    {
        WindowModel model = Opened(string.Empty);
        int closes = 0;
        model.CloseRequested += (_, _) => closes++;

        if (how == "menu")
        {
            model.Execute(CommandId.Exit);
        }
        else
        {
            Assert.True(model.PressKey('W', KeyModifiers.Control));
        }

        Assert.Equal(1, closes);
    }

    [Fact]
    public void R021_NewWindow_StartsTheProgramAgain()
    {
        WindowModel model = Opened(string.Empty);

        Assert.True(model.PressKey('N', KeyModifiers.Control | KeyModifiers.Shift));

        Assert.Equal(1, shell.NewWindows);
    }

    [Fact]
    public void WindowModel_RaisesChangedOncePerAction_AndNotForNothing()
    {
        WindowModel model = Opened("alpha beta");
        int changes = 0;
        model.Changed += (_, _) => changes++;

        model.Editor.SelectAll();
        Assert.Equal(1, changes);
        model.Execute(CommandId.Cut);
        Assert.Equal(2, changes);
        model.Execute(CommandId.ZoomIn);
        Assert.Equal(3, changes);
        model.Execute(CommandId.StatusBar);
        Assert.Equal(4, changes);
        model.Execute(CommandId.Copy);
        model.Execute(CommandId.RestoreDefaultZoom);
        model.Execute(CommandId.RestoreDefaultZoom);
        Assert.Equal(5, changes);
    }

    /// <summary>The commands of later stages do nothing yet, and say nothing changed.</summary>
    [Theory]
    [InlineData(CommandId.New)]
    [InlineData(CommandId.Open)]
    [InlineData(CommandId.Save)]
    [InlineData(CommandId.SaveAs)]
    [InlineData(CommandId.PageSetup)]
    [InlineData(CommandId.Print)]
    [InlineData(CommandId.Find)]
    [InlineData(CommandId.FindNext)]
    [InlineData(CommandId.FindPrevious)]
    [InlineData(CommandId.Replace)]
    [InlineData(CommandId.GoTo)]
    [InlineData(CommandId.WordWrap)]
    [InlineData(CommandId.Font)]
    [InlineData(CommandId.About)]
    public void WindowModel_ACommandOfALaterStage_DoesNothing(CommandId command)
    {
        WindowModel model = Opened(TestText);
        int changes = 0;
        model.Changed += (_, _) => changes++;

        model.Execute(command);

        Assert.Equal((0, "|" + TestText), (changes, State(model)));
        Assert.Empty(shell.Opened);
    }

    [Fact]
    public void WindowModel_AKeyThatIsNoAccelerator_IsLeftToTheTextArea()
    {
        WindowModel model = Opened(TestText);

        Assert.False(model.PressKey('Q', KeyModifiers.Control));
        Assert.False(model.PressKey(VirtualKeys.F1, KeyModifiers.None));
    }

    /// <summary>A model over a file's text, opened and scanned, the caret at its start.</summary>
    private WindowModel Opened(string text) => Model(Docs.FromUtf8(text));

    /// <summary>A model over a document, its view of Notepad's measured size.</summary>
    private WindowModel Model(TextDocument document)
    {
        WindowModel model = new(document, new FixedMeasurer(), new WindowServices(clipboard, shell, clock, new CultureInfo("en-GB", useUserOverride: false)));
        model.View.Resize(767, 524, 4, 3);
        return model;
    }

    /// <summary>Undoes through the menu, Ctrl+Z or Alt+Backspace.</summary>
    private static void Undo(WindowModel model, string how)
    {
        switch (how)
        {
            case "menu": model.Execute(CommandId.Undo); break;
            case "Ctrl+Z": Assert.True(model.PressKey('Z', KeyModifiers.Control)); break;
            default: Assert.True(model.PressKey(VirtualKeys.Back, KeyModifiers.Alt)); break;
        }
    }

    /// <summary>The context menu's items, each with + when enabled and - when grey.</summary>
    private static string ContextStates(WindowModel model) => string.Join(' ', MenuDefinition.TextAreaContextMenu
        .Where(e => !e.IsSeparator)
        .Select(e => e.Command!.Value)
        .Select(c => c + (model.CanExecuteFromContextMenu(c) ? "+" : "-")));

    /// <summary>The whole text, with [ and ] around the selection or | at the caret.</summary>
    private static string State(WindowModel model)
    {
        Editor editor = model.Editor;
        string text = Docs.Text(editor.Document);
        return editor.HasSelection
            ? text.Insert((int)editor.SelectionEnd, "]").Insert((int)editor.SelectionStart, "[")
            : text.Insert((int)editor.Caret, "|");
    }

    /// <summary>A shell that records what it was asked.</summary>
    private sealed class FakeShell : IShell
    {
        public List<string> Opened { get; } = [];

        public int NewWindows { get; private set; }

        public void OpenUrl(string address) => Opened.Add(address);

        public void StartNewWindow() => NewWindows++;
    }

    /// <summary>A clock that stands still.</summary>
    private sealed class FakeClock : IClock
    {
        public DateTime Now { get; set; }
    }
}
