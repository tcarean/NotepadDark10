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

using System.Text;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using NotepadDark10.Tests.Text;
using Xunit;

namespace NotepadDark10.Tests.Layout;

/// <summary>
/// <see cref="EditorView"/> in the window Notepad was measured in: 767 x 524 px, margins of 4 and
/// 3 px, so 760 px and 29 rows of text. The expected places are Notepad's ("Moving and scrolling
/// the view" of docs/notepad-reference.md) unless a test says otherwise.
/// </summary>
public class EditorViewTests
{
    /// <summary>200 lines: 1000, 300, 10 and 50 characters, an empty one, then <c>line 006</c> and so on.</summary>
    private static readonly string Long = string.Join("\r\n", Enumerable.Range(1, 200).Select(i => i switch
    {
        1 => new string('x', 1000),
        2 => new string('a', 300),
        3 => new string('b', 10),
        4 => new string('c', 50),
        5 => string.Empty,
        _ => $"line {i:000}",
    }));

    private static EditorView Open(string text, int width = 767, int height = 524) =>
        Open(new Editor(Docs.FromUtf8(text)), width, height);

    private static EditorView Open(Editor editor, int width = 767, int height = 524)
    {
        EditorView view = new(editor, new FixedMeasurer());
        view.Resize(width, height, 4, 3);
        return view;
    }

    private static long Offset(EditorView view, long line, int column)
    {
        Assert.True(new DocumentReader(view.Editor.Document).TryGetLineStart(line, out long start));
        return start + column - 1;
    }

    private static (long Line, long Column) Place(EditorView view, long offset)
    {
        DocumentReader reader = new(view.Editor.Document);
        Assert.True(reader.TryGetLineNumber(offset, out long line));
        return (line, offset - reader.LineStart(offset) + 1);
    }

    private static (long Line, long Column) Caret(EditorView view) => Place(view, view.Editor.Caret);

    private static long Top(EditorView view) => Place(view, view.TopOffset).Line;

    /// <summary>Puts the caret at a place and the view at a top line, whether or not the caret is in it.</summary>
    private static void Put(EditorView view, long line, int column, long top)
    {
        view.Editor.MoveTo(Offset(view, line, column), extend: false);
        view.ScrollTo(top - 1);
        view.ScrollAcrossTo(0);
    }

    private static void Press(EditorView view, string key, bool shift = false)
    {
        switch (key)
        {
            case "Down": view.MoveDown(shift); break;
            case "Up": view.MoveUp(shift); break;
            case "PageDown": view.PageDown(shift); break;
            case "PageUp": view.PageUp(shift); break;
            case "Right": view.Editor.MoveRight(shift); view.EnsureCaretVisible(); break;
            case "Left": view.Editor.MoveLeft(shift); view.EnsureCaretVisible(); break;
            case "Home": view.Editor.MoveToLineStart(shift); view.EnsureCaretVisible(); break;
            case "End": view.Editor.MoveToLineEnd(shift); view.EnsureCaretVisible(); break;
            default: throw new InvalidOperationException(key);
        }
    }

    [Fact]
    public void TheRowsThatFitWhole_AreShown()
    {
        EditorView view = Open(Long);
        Assert.Equal(29, view.RowsPerPage);
        Assert.Equal(29, view.Rows.Count);
        Assert.Equal("line 029", view.Rows[28].Layout.Text);
        Assert.Equal(new PixelRect(4, 0, 1, 18), view.CaretRectangle);
    }

    [Fact]
    public void AViewLowerThanARow_StillShowsOne()
    {
        EditorView view = Open(Long, height: 5);
        Assert.Equal(1, view.RowsPerPage);
        view.PageDown(extend: false);
        Assert.Equal(2, Top(view));
    }

    [Fact]
    public void TextThatEndsInALineBreak_HasAnEmptyLastRow()
    {
        EditorView view = Open("a\r\n");
        Assert.Equal(["a", ""], view.Rows.Select(r => r.Layout.Text));
        view.MoveDown(extend: false);
        Assert.Equal((2, 1), Caret(view));
    }

    /// <summary>As in Notepad, the caret does not come back to the column it started from.</summary>
    [Fact]
    public void R040_UpAndDown_KeepTheCaretsXOfTheLineItIsOn()
    {
        EditorView view = Open(Long);
        Put(view, 2, 41, 1);
        List<(long, long)> seen = [];
        foreach (string key in new[] { "Down", "Down", "Down", "Down", "Up", "Up", "Up" })
        {
            Press(view, key);
            seen.Add(Caret(view));
        }

        Assert.Equal([(3, 11), (4, 11), (5, 1), (6, 1), (5, 1), (4, 1), (3, 1)], seen);
    }

    [Fact]
    public void UpOnTheFirstLineAndDownOnTheLast_StayWhereTheyAre()
    {
        EditorView view = Open("ab\r\ncd");
        Put(view, 1, 2, 1);
        Press(view, "Up");
        Assert.Equal((1, 2), Caret(view));
        Put(view, 2, 2, 1);
        Press(view, "Down");
        Assert.Equal((2, 2), Caret(view));
    }

    [Fact]
    public void Shift_ExtendsTheSelectionByRows()
    {
        EditorView view = Open(Long);
        Put(view, 50, 4, 40);
        Press(view, "Down", shift: true);
        Press(view, "Down", shift: true);
        Assert.Equal((50, 4), Place(view, view.Editor.Anchor));
        Assert.Equal((52, 4), Caret(view));
        Press(view, "Up");
        Assert.False(view.Editor.HasSelection);
        Assert.Equal((51, 4), Caret(view));
    }

    /// <summary>Where the caret and the view go, from a caret in the view, just outside it and far from it; 29 rows are shown from the top line.</summary>
    [Theory]
    [InlineData(98, 100, "Down", 99, 99)]
    [InlineData(98, 100, "Up", 99, 99)]
    [InlineData(99, 100, "Down", 100, 100)]
    [InlineData(99, 100, "Up", 99, 99)]
    [InlineData(100, 100, "Down", 101, 100)]
    [InlineData(100, 100, "Up", 99, 99)]
    [InlineData(128, 100, "Down", 129, 101)]
    [InlineData(128, 100, "Up", 127, 100)]
    [InlineData(129, 100, "Down", 129, 101)]
    [InlineData(129, 100, "Up", 128, 100)]
    [InlineData(130, 100, "Down", 129, 101)]
    [InlineData(130, 100, "Up", 129, 101)]
    [InlineData(100, 20, "PageDown", 77, 49)]
    [InlineData(20, 100, "PageDown", 127, 127)]
    [InlineData(100, 20, "PageUp", 30, 2)]
    [InlineData(20, 100, "PageUp", 71, 71)]
    [InlineData(100, 20, "Right", 100, 72)]
    [InlineData(20, 100, "Right", 20, 20)]
    [InlineData(50, 40, "PageDown", 78, 68)]
    [InlineData(4, 1, "PageDown", 32, 29)]
    [InlineData(172, 169, "PageDown", 175, 172)]
    [InlineData(175, 172, "PageDown", 175, 172)]
    [InlineData(7, 4, "PageUp", 4, 1)]
    [InlineData(4, 1, "PageUp", 4, 1)]
    [InlineData(200, 172, "PageUp", 172, 144)]
    public void R040_TheVerticalKeys_MoveTheCaretAndTheViewAsInNotepad(long caret, long top, string key, long caretAfter, long topAfter)
    {
        EditorView view = Open(Long);
        Put(view, caret, 1, top);
        Press(view, key);
        Assert.Equal((caretAfter, topAfter), (Caret(view).Line, Top(view)));
    }

    [Fact]
    public void CtrlEnd_ShowsTheLastLineAtTheBottom()
    {
        EditorView view = Open(Long);
        view.Editor.MoveToEnd(extend: false);
        view.EnsureCaretVisible();
        Assert.Equal(172, Top(view));
        Assert.Equal(new PixelRect(68, 504, 1, 18), view.CaretRectangle);
    }

    /// <summary>The first two jumps of Right, then of Left, along the line of 1000 characters, at five widths of the view.</summary>
    [Theory]
    [InlineData(767, 96, 256, 128, 512, 63, 256, 31, 0)]
    [InlineData(667, 83, 224, 111, 448, 55, 224, 27, 0)]
    [InlineData(470, 58, 152, 77, 304, 37, 144, 17, 0)]
    [InlineData(376, 47, 128, 63, 256, 31, 128, 15, 0)]
    [InlineData(267, 33, 88, 44, 176, 21, 88, 10, 0)]
    public void R040_ACaretThatLeavesTheView_BringsItAThirdOfTheWidthFurther(
        int width, int right1, long to1, int right2, long to2, int left1, long back1, int left2, long back2)
    {
        EditorView view = Open(Long, width);
        List<(int, long)> jumps = [];
        Walk("Right");
        Walk("Left");
        Assert.Equal([(right1, to1), (right2, to2), (left1, back1), (left2, back2)], jumps);

        void Walk(string key)
        {
            int seen = 0;
            while (seen < 2)
            {
                long before = view.HorizontalOffset;
                Press(view, key);
                if (view.HorizontalOffset != before)
                {
                    jumps.Add(((int)view.Editor.Caret, view.HorizontalOffset));
                    seen++;
                }
            }
        }
    }

    [Theory]
    [InlineData(767, 1888)]
    [InlineData(667, 1960)]
    [InlineData(470, 2088)]
    [InlineData(267, 2224)]
    public void End_BringsTheLinesEndIntoTheView(int width, long horizontal)
    {
        EditorView view = Open(Long, width);
        Put(view, 2, 1, 1);
        Press(view, "End");
        Assert.Equal(horizontal, view.HorizontalOffset);
        Press(view, "Home");
        Assert.Equal(0, view.HorizontalOffset);
    }

    [Fact]
    public void End_OfTheLongestLine_StopsAtTheEndOfTheRange()
    {
        EditorView view = Open(Long);
        Press(view, "End");
        Assert.Equal(7241, view.HorizontalOffset);
        Assert.Equal(new PixelRect(763, 0, 1, 18), view.CaretRectangle);
    }

    /// <summary>The range shrinks only when the view leaves its end, so that deleting there does not move the text.</summary>
    [Fact]
    public void DeletingTheEndOfTheLongestLine_LeavesTheViewWhereItIs()
    {
        EditorView view = Open(Long);
        Press(view, "End");
        view.Editor.Backspace();
        view.EnsureCaretVisible();
        Assert.Equal(7241, view.HorizontalOffset);
        Assert.Equal(7241, view.Horizontal.LargestValue);
        Press(view, "Home");
        Assert.Equal(7233, view.Horizontal.LargestValue);
    }

    [Theory]
    [InlineData(4 + (8 * 5) + 3, 9, 1, 6)]
    [InlineData(4 + (8 * 5) + 4, 9, 1, 7)]
    [InlineData(1, 27, 2, 1)]
    [InlineData(167, 41, 3, 11)]
    [InlineData(900, 9, 1, 113)]
    [InlineData(20, 523, 30, 3)]
    [InlineData(20, 9000, 30, 3)]
    [InlineData(20, -50, 1, 3)]
    public void HitTest_GivesTheNearestCharacterOfTheRow(int x, int y, long line, long column)
    {
        EditorView view = Open(Long);
        Assert.Equal((line, column), Place(view, view.HitTest(x, y)));
    }

    [Theory]
    [InlineData(29, 3, 4)]
    [InlineData(700, 3, 6)]
    public void HitTest_BelowTheLastLine_IsOnIt(int x, long line, long column)
    {
        EditorView view = Open("one\r\ntwo two\r\nthree");
        Assert.Equal((line, column), Place(view, view.HitTest(x, 300)));
    }

    [Fact]
    public void R040_ADragPastTheEdges_ScrollsOnEachMove()
    {
        EditorView view = Open(Long);
        Put(view, 60, 1, 40);
        view.MoveToPoint(20, 90, extend: false);
        view.MoveToPoint(100, 700, extend: true);
        Assert.Equal((69, 41), (Caret(view).Line, Top(view)));
        view.MoveToPoint(100, 700, extend: true);
        Assert.Equal((70, 42), (Caret(view).Line, Top(view)));
        view.MoveToPoint(100, -50, extend: true);
        Assert.Equal((41, 41), (Caret(view).Line, Top(view)));
        Assert.Equal(45, Place(view, view.Editor.Anchor).Line);

        Put(view, 1, 1, 1);
        view.MoveToPoint(20, 9, extend: false);
        (int X, long Caret, long Horizontal)[] moves =
            [(900, 112, 384), (901, 160, 768), (902, 208, 1152), (903, 256, 1536), (904, 305, 1928), (780, 338, 2192), (766, 369, 2192)];
        foreach ((int x, long caret, long horizontal) in moves)
        {
            view.MoveToPoint(x, 9, extend: true);
            Assert.Equal((caret, horizontal), (view.Editor.Caret, view.HorizontalOffset));
        }
    }

    [Fact]
    public void R040_ADoubleClick_SelectsAWordWithItsSpaces_AndADragThenGoesByWords()
    {
        EditorView view = Open("alpha beta gamma\r\ndelta");
        view.SelectWordAtPoint(4 + (8 * 8), 5);
        Assert.Equal((6, 11), (view.Editor.Anchor, view.Editor.Caret));
        view.ExtendWordsToPoint(4 + (8 * 9), 5);
        Assert.Equal((6, 11), (view.Editor.Anchor, view.Editor.Caret));
        view.ExtendWordsToPoint(4 + (8 * 13), 5);
        Assert.Equal((6, 16), (view.Editor.Anchor, view.Editor.Caret));
        view.ExtendWordsToPoint(4 + (8 * 2), 5);
        Assert.Equal((11, 0), (view.Editor.Anchor, view.Editor.Caret));
    }

    /// <summary>The word's place is of the text before the edit; in the text after it, it may be past the end.</summary>
    [Fact]
    public void AnEditDuringADragByWords_EndsTheDrag()
    {
        EditorView view = Open("alpha beta");
        view.SelectWordAtPoint(4 + (8 * 8), 5);
        view.Editor.DeleteForward();
        view.ExtendWordsToPoint(4 + (8 * 9), 5);
        Assert.Equal((6, 6), (view.Editor.Anchor, view.Editor.Caret));
        view.ExtendWordsToPoint(4, 5);
        Assert.Equal((6, 6), (view.Editor.Anchor, view.Editor.Caret));
        view.SelectWordAtPoint(4 + (8 * 2), 5);
        view.ExtendWordsToPoint(4, 5);
        Assert.Equal((0, 6), (view.Editor.Anchor, view.Editor.Caret));
    }

    [Fact]
    public void R040_CtrlShiftRight_SelectsTheWordAndTheSpaceAfterIt()
    {
        EditorView view = Open("alpha beta");
        view.Editor.MoveWordRight(extend: true);
        view.EnsureCaretVisible();
        Assert.Equal((0, 6), (view.Editor.SelectionStart, view.Editor.SelectionEnd));
        Assert.Equal([new PixelRect(4, 0, (8 * 6) + 1, 18)], view.SelectionRectangles);
        Assert.Equal(new PixelRect(52, 0, 1, 18), view.CaretRectangle);
    }

    /// <summary>A line end adds nothing to the selection's width, so an empty line shows nothing of it; what is outside the margins is cut.</summary>
    [Fact]
    public void TheSelection_IsARectangleARow()
    {
        EditorView view = Open(Long);
        view.Editor.MoveTo(Offset(view, 2, 1), extend: false);
        view.Editor.MoveTo(Offset(view, 6, 3), extend: true);
        Assert.Equal(
            [new PixelRect(4, 18, 760, 18), new PixelRect(4, 36, 81, 18), new PixelRect(4, 54, 401, 18), new PixelRect(4, 90, 17, 18)],
            view.SelectionRectangles);
        view.ScrollAcrossTo(24);
        Assert.Equal(new PixelRect(4, 36, 57, 18), view.SelectionRectangles[1]);
    }

    [Fact]
    public void ACaretOutsideTheView_IsNotShown()
    {
        EditorView view = Open(Long);
        view.ScrollLines(1);
        Assert.Null(view.CaretRectangle);
        view.ScrollLines(-1);
        Assert.NotNull(view.CaretRectangle);
        view.ScrollColumns(1);
        Assert.Null(view.CaretRectangle);
    }

    [Fact]
    public void TheScrollBars_StepAsNotepads()
    {
        EditorView view = Open(Long);
        Assert.Equal(new ScrollRange(0, 29, 171), view.Vertical);
        Assert.Equal(new ScrollRange(0, 760, 7241), view.Horizontal);
        view.ScrollLines(1);
        Assert.Equal(1, view.Vertical.Value);
        view.ScrollPages(1);
        Assert.Equal(29, view.Vertical.Value);
        view.ScrollPages(-1);
        Assert.Equal(1, view.Vertical.Value);
        view.ScrollTo(long.MaxValue);
        Assert.Equal(171, view.Vertical.Value);
        view.ScrollLines(1);
        Assert.Equal(171, view.Vertical.Value);
        view.ScrollTo(0);
        view.ScrollLines(-1);
        Assert.Equal(0, view.Vertical.Value);

        view.ScrollColumns(2);
        Assert.Equal(16, view.HorizontalOffset);
        view.ScrollPagesAcross(1);
        Assert.Equal(775, view.HorizontalOffset);
        view.ScrollPagesAcross(-1);
        Assert.Equal(16, view.HorizontalOffset);
        view.ScrollAcrossTo(long.MaxValue);
        Assert.Equal(7241, view.HorizontalOffset);
    }

    [Fact]
    public void CtrlPageDown_ScrollsAcross_AndCtrlPageUpGoesToTheRightEnd()
    {
        EditorView view = Open(Long);
        view.ScrollColumns(10);
        view.ScrollAcrossByCtrlPageDown();
        Assert.Equal(832, view.HorizontalOffset);
        view.ScrollAcrossByCtrlPageUp();
        Assert.Equal(7241, view.HorizontalOffset);
        Assert.Equal(0, view.Editor.Caret);
    }

    [Fact]
    public void TextThatFits_LeavesBothBarsDisabled()
    {
        EditorView view = Open("one\r\ntwo two\r\nthree");
        Assert.False(view.Vertical.IsEnabled);
        Assert.False(view.Horizontal.IsEnabled);
        view.PageDown(extend: false);
        Assert.Equal((1, 1), Caret(view));
    }

    /// <summary>Until the scan has counted the lines, the vertical bar goes by the position in the file.</summary>
    [Fact]
    public void UntilTheScanIsDone_TheVerticalBarGoesByPosition()
    {
        byte[] bytes = Encoding.UTF8.GetBytes(Long);
        FileText file = new(new MemoryByteSource(bytes), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        EditorView view = Open(new Editor(TextDocument.FromFile(file, path: null, 1252)));
        long last = bytes.Length - "line 200".Length - (28 * 10);
        Assert.Equal(0, view.Vertical.Value);
        Assert.Equal(last, view.Vertical.LargestValue);

        view.ScrollTo(last / 2);
        Assert.InRange(view.Vertical.Value, (last / 2) - 1000, last / 2);
        Assert.Equal(new DocumentReader(view.Editor.Document).LineStart(view.TopOffset), view.TopOffset);
        view.ScrollTo(long.MaxValue);
        Assert.Equal(last, view.TopOffset);
        view.Editor.MoveToEnd(extend: false);
        view.Editor.InsertLineBreak();
        view.EnsureCaretVisible();
        Assert.Equal(last + 10, view.TopOffset);

        int raised = 0;
        view.Changed += (_, _) => raised++;
        file.Scan(long.MaxValue);
        view.Refresh();
        Assert.Equal(1, raised);
        Assert.Equal(new ScrollRange(172, 29, 172), view.Vertical);
    }

    [Fact]
    public void AnEditAboveTheView_KeepsTheLinesShown()
    {
        EditorView view = Open(Long);
        Put(view, 6, 1, 100);
        view.Editor.TypeText("éé");
        Assert.Equal(100, Top(view));
        Assert.Equal("line 100", view.Rows[0].Layout.Text);
    }

    [Fact]
    public void TextTakenAwayBelow_PullsTheViewBack()
    {
        EditorView view = Open(Long);
        view.ScrollTo(long.MaxValue);
        view.Editor.MoveTo(Offset(view, 181, 1), extend: false);
        view.Editor.MoveToEnd(extend: true);
        view.Editor.DeleteForward();
        view.EnsureCaretVisible();
        Assert.Equal(153, Top(view));
    }

    [Fact]
    public void AnEditedRow_IsLaidOutAgain_AndTheOthersAreKept()
    {
        EditorView view = Open(Long);
        RowLayout[] before = [.. view.Rows.Select(r => r.Layout)];
        view.Editor.MoveTo(Offset(view, 7, 1), extend: false);
        view.Editor.TypeText("x");
        RowLayout[] after = [.. view.Rows.Select(r => r.Layout)];
        Assert.Equal("xline 007", after[6].Text);
        Assert.Equal(1, before.Zip(after).Count(p => !ReferenceEquals(p.First, p.Second)));
    }

    /// <summary>
    /// After a save that reads the text anew, before its lines are counted, the view goes on from
    /// where the saver found its top line: what was typed above has other positions in the file. The
    /// view can have been scrolled while the file was written, further down or back to the start.
    /// </summary>
    [Theory]
    [InlineData(100, "line 101")]
    [InlineData(150, "line 151")]
    [InlineData(0, "xxxxxxxx")]
    public void ASaveThatReadsTheTextAnew_KeepsTheTopLine_BeforeTheLinesAreCounted(long scrolledTo, string top)
    {
        string typed = new('\u0103', 30);
        EditorView view = Open(Long);
        view.Editor.MoveTo(Offset(view, 3, 1), extend: false);
        view.Editor.TypeText(typed);
        view.ScrollTo(100);
        Assert.Equal("line 101", view.Rows[0].Layout.Text);
        SaveRequest request = view.Editor.PrepareSave("saved.txt", TextEncodingKind.Utf8) with { ViewTop = view.TopOffset };
        view.ScrollTo(scrolledTo);

        // Each of the 30 characters is one position typed and 2 bytes in the file.
        byte[] saved = Encoding.UTF8.GetBytes(Docs.Text(view.Editor.Document));
        FileText file = new(new MemoryByteSource(saved), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        view.Editor.CompleteSave(request, new SaveResult(TextDocument.FromFile(file, "saved.txt", 1252), SaveError.None, 0, null)
        {
            Caret = request.Caret + 30,
            Anchor = request.Anchor + 30,
            ViewTop = request.ViewTop + 30,
        });

        Assert.Equal(top, view.Rows[0].Layout.Text[..8]);
    }

    /// <summary>
    /// Whichever read of a held file fails while the editor takes on an edit or another text, for
    /// once or from then on, the view goes on with the text the editor has: its top is a line's
    /// start there, its rows are that text's, and it has said that it changed (R-078).
    /// </summary>
    [Theory]
    [InlineData("type", true)]
    [InlineData("type", false)]
    [InlineData("enter", true)]
    [InlineData("enter", false)]
    [InlineData("type above", true)]
    [InlineData("type above", false)]
    [InlineData("type in the long line", true)]
    [InlineData("type in the long line", false)]
    [InlineData("delete across the top", true)]
    [InlineData("delete across the top", false)]
    [InlineData("undo", true)]
    [InlineData("undo", false)]
    [InlineData("type over all", true)]
    [InlineData("type over all", false)]
    [InlineData("load", true)]
    [InlineData("load", false)]
    public void R078_WhicheverReadFails_TheViewGoesOnWithTheEditorsText(string what, bool once)
    {
        string lines = string.Concat(Enumerable.Range(1, 400).Select(i => $"line {i:000}\r\n"));
        string text = lines + new string('a', 20000) + "\r\n" + lines;
        int failures = 0;
        for (int reads = 0; ; reads++)
        {
            Assert.True(reads < 10000, "the reads never end");
            Editor editor = new(FailingSource.Document(text, null, out FailingSource source));
            EditorView view = Open(editor);
            Put(view, 390, 3, top: 380);
            Assert.Contains(view.Rows, r => r.IsLong);
            Action action = Prepare(view, what);
            TextDocument before = editor.Document;
            long caret = editor.Caret;
            bool told = false;
            view.Changed += (_, _) => told = true;

            source.FailAfter(reads, once);
            try
            {
                action();
            }
            catch (EndOfStreamException)
            {
                // The dispatcher tells the user, and the window goes on.
            }

            source.Mend();
            if (!source.HasFailed)
            {
                Assert.NotEqual(0, failures);
                return;
            }

            failures++;
            Assert.True(told || (ReferenceEquals(before, editor.Document) && caret == editor.Caret), $"{reads}: the view says nothing of the change");
            DocumentReader reader = new(editor.Document);
            Assert.Equal((reads, view.TopOffset), (reads, Editor.OutOfCrLf(reader, reader.LineStart(view.TopOffset))));
            long start = view.TopOffset;
            foreach (ViewRow row in view.Rows)
            {
                char[] shown = new char[row.Layout.Text.Length];
                reader.ReadChars(row.IsLong ? row.LayoutStart : row.Start, shown, out _);
                Assert.Equal((reads, start, reader.LineEnd(start), new string(shown)), (reads, row.Start, row.End, row.Layout.Text));
                start = row.Next;
            }

            view.SelectWordAtPoint(20, 5);
            Assert.InRange(editor.SelectionEnd, 0, editor.Document.Length);
        }
    }

    /// <summary>Makes ready for one of the actions of <see cref="R078_WhicheverReadFails_TheViewGoesOnWithTheEditorsText"/>.</summary>
    /// <returns>The action.</returns>
    private static Action Prepare(EditorView view, string what)
    {
        Editor editor = view.Editor;
        switch (what)
        {
            case "type": return () => editor.TypeText("x");
            case "enter": return () => editor.InsertLineBreak();
            case "type above":
                Put(view, 3, 2, top: 380);
                return () => editor.TypeText("x\r\ny");
            case "type in the long line":
                Put(view, 401, 9000, top: 380);
                return () => editor.TypeText("x");
            case "delete across the top":
                Put(view, 370, 3, top: 380);
                editor.MoveTo(Offset(view, 385, 4), extend: true);
                return () => editor.DeleteForward();
            case "undo":
                Put(view, 370, 3, top: 380);
                editor.MoveTo(Offset(view, 385, 4), extend: true);
                editor.DeleteForward();
                view.ScrollTo(375);
                return () => editor.Undo();
            case "type over all":
                editor.SelectAll();
                return () => editor.TypeText("notes");
            case "load":
                return () => editor.Load(Docs.FromUtf8("another\r\ntext"));
            default: throw new InvalidOperationException(what);
        }
    }

    /// <summary>A line of up to 8,192 positions is laid out whole; a longer one around the view (LongLineViewTests).</summary>
    [Fact]
    public void ALineOf8192Positions_IsLaidOutWhole()
    {
        EditorView view = Open(new string('a', 8192) + "\r\nb");
        Assert.Equal(8192, view.Rows[0].Layout.Text.Length);
        Assert.False(view.Rows[0].IsLong);
        Press(view, "End");
        Assert.Equal((8192 * 8) - 759, view.HorizontalOffset);
        Press(view, "Down");
        Assert.Equal((2, 2), Caret(view));
    }

    [Fact]
    public void AnotherFont_LaysTheRowsOutAnew()
    {
        EditorView view = Open(Long);
        int raised = 0;
        view.Changed += (_, _) => raised++;
        view.Measurer = new FixedMeasurer { LineHeight = 36 };
        Assert.Equal(1, raised);
        Assert.Equal(14, view.Rows.Count);
    }
}
