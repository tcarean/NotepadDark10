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

using System.Collections.Concurrent;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using Xunit;

namespace NotepadDark10.Tests.Layout;

/// <summary>
/// <see cref="EditorView"/> on lines too long to lay out whole, in the window of
/// <see cref="EditorViewTests"/>: 760 px of text, 29 rows, 8 px a simple character.
/// </summary>
public sealed class LongLineViewTests : IDisposable
{
    /// <summary>The views of the test, whose maps still being made are stopped at its end.</summary>
    private readonly List<EditorView> views = [];

    /// <inheritdoc/>
    public void Dispose() => views.ForEach(v => v.Editor.Load(TextDocument.CreateEmpty(1252)));

    /// <summary>Has a view's maps stopped at the end of the test.</summary>
    private EditorView Track(EditorView view)
    {
        views.Add(view);
        return view;
    }

    private EditorView Open(TextDocument doc)
    {
        EditorView view = Track(new(new Editor(doc), new FixedMeasurer()));
        view.Resize(767, 524, 4, 3);
        return view;
    }

    private static void End(EditorView view)
    {
        view.Editor.MoveToLineEnd(extend: false);
        view.EnsureCaretVisible();
    }

    [Fact]
    public void R058_EndOnA10MiBLine_PutsTheCaretOnTheTextsLastPixel_WhereAClickFindsIt()
    {
        const int n = 10 << 20;
        EditorView view = Open(Docs.FromUtf8(new string('a', n)));
        End(view);
        Assert.Equal((8L * n) - 759, view.HorizontalOffset);
        Assert.Equal(new PixelRect(763, 0, 1, 18), view.CaretRectangle);
        Assert.Equal(n, view.HitTest(763, 0));
        Assert.Equal(n, view.HitTest(759, 0));
        Assert.Equal(n - 1, view.HitTest(758, 0));
        Assert.Equal(n - 1, view.HitTest(755, 0));
        Assert.Equal(n - 95, view.HitTest(4, 0));
        Assert.InRange(view.Rows[0].Layout.Text.Length, 95, 400);
    }

    [Fact]
    public void R058_TheCaretsColumn_ComesFromTheMap()
    {
        const int n = 10 << 20;
        EditorView view = Open(Docs.FromUtf8("é" + new string('a', n)));
        End(view);
        Assert.Equal(n + 2L, view.CaretColumn);
        view.Editor.MoveTo(n - 1000, extend: false);
        Assert.Equal(n - 1000L, view.CaretColumn);
    }

    [Fact]
    public void ASelectionAcrossAFarStretch_IsDrawnWhereTheCharactersAre()
    {
        const int n = 3 << 20;
        EditorView view = Open(Docs.FromUtf8(new string('a', n)));
        End(view);
        view.Editor.MoveTo(n - 10, extend: true);
        Assert.Equal([new PixelRect(763 - 80, 0, 81, 18)], view.SelectionRectangles);
        view.Editor.MoveTo(0, extend: true);
        Assert.Equal([new PixelRect(4, 0, 760, 18)], view.SelectionRectangles);
    }

    [Fact]
    public void UpAndDown_KeepTheCaretsXAlongALongLine()
    {
        string line = new('a', 100_000);
        EditorView view = Open(Docs.FromUtf8(line + "\r\n" + line));
        view.Editor.MoveTo(90_000, extend: false);
        view.EnsureCaretVisible();
        view.MoveDown(extend: false);
        Assert.Equal(100_002 + 90_000, view.Editor.Caret);
        view.MoveUp(extend: false);
        Assert.Equal(90_000, view.Editor.Caret);
    }

    /// <summary>In a text over 1 Mi positions, the horizontal range follows the file's longest line before it is shown.</summary>
    [Fact]
    public void TheHorizontalRange_FollowsTheFilesLongestLine()
    {
        string text = string.Join("\r\n", Enumerable.Range(1, 40).Select(i => $"line {i}")) + "\r\n" + new string('a', 2 << 20) + "\r\nend";
        EditorView view = Open(Docs.FromUtf8(text));
        Assert.Equal((8L << 21) - 759, view.Horizontal.LargestValue);
    }

    /// <summary>Until a long line is mapped its width counts each character as an average one; then it is its map's.</summary>
    [Fact]
    public void TheHorizontalRange_IsTheMapsWidth_OnceTheLineIsMapped()
    {
        EditorView view = Open(Docs.FromUtf8(string.Concat(Enumerable.Repeat("aaaaaaaaa\u05E9", 200_000))));
        Assert.Equal((2_000_000L * 8) - 759, view.Horizontal.LargestValue);
        End(view);
        long width = 200_000L * ((9 * 8) + 10);
        Assert.Equal(width - 759, view.Horizontal.LargestValue);
        Assert.Equal(width - 759, view.HorizontalOffset);
    }

    [Fact]
    public void AnEdit_KeepsThePlacesOfTheMapBeforeIt_AndMovesTheMapsAfterIt()
    {
        string line = string.Concat(Enumerable.Repeat("abcdefghi\u05E9", 20_000));
        EditorView view = Open(Docs.FromUtf8("first\r\n" + line + "\r\nlast"));
        view.Editor.MoveTo(7, extend: false);
        End(view);
        LongLineMap map = view.MapOf(7)!;
        Assert.NotNull(map);

        view.Editor.MoveTo(2, extend: false);
        view.Editor.TypeText("xy");
        Assert.Same(map, view.MapOf(9));
        view.Editor.MoveToEnd(extend: false);
        view.Editor.TypeText("z");
        Assert.Same(map, view.MapOf(9));

        const int inside = 11 * 13_000;
        view.Editor.MoveTo(9 + inside, extend: false);
        view.Editor.TypeText("\u05E9"); // one position: typed text counts UTF-16 code units
        LongLineMap after = view.MapOf(9)!;
        IReadOnlyList<LinePlace> kept = map.Before(inside, EditorView.EditMargin);
        Assert.True(kept.Count > 1);
        Assert.Equal(kept, after.Checkpoints.Take(kept.Count));
        Assert.Equal(new LinePlace(map.End.Offset + 1, map.End.Index + 1, map.End.X + 10), after.End);

        view.Editor.InsertLineBreak();
        Assert.Null(view.MapOf(9));
    }

    /// <summary>A map of a line over 1 MiB is made on a worker; the move waits for it, and the view meanwhile shows what it can.</summary>
    [Fact]
    public void TheMapOfALongerLine_IsMadeOnAWorker_AndTheMoveWaitsForIt()
    {
        const int n = 3 << 20;
        using BlockingCollection<Action> posted = [];
        EditorView view = Open(Docs.FromUtf8(new string('a', n)));
        view.Post = posted.Add;
        End(view);
        Assert.True(view.IsWaiting);
        Assert.Equal(0, view.HorizontalOffset);
        Assert.Null(view.CaretRectangle);
        Assert.Equal(n + 1L, view.CaretColumn);

        Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "the map came back");
        arrived!();
        Assert.False(view.IsWaiting);
        Assert.Equal((8L * n) - 759, view.HorizontalOffset);
        Assert.Equal(new PixelRect(763, 0, 1, 18), view.CaretRectangle);
    }

    /// <summary>Scrolled to the end of a long line before its map is made, its row waits, empty, and shows when the map comes.</summary>
    [Fact]
    public void ARowScrolledPastWhatIsMapped_WaitsForTheMap()
    {
        const int n = 3 << 20;
        using BlockingCollection<Action> posted = [];
        EditorView view = Open(Docs.FromUtf8(new string('a', n)));
        view.Post = posted.Add;
        view.ScrollAcrossTo(long.MaxValue);
        Assert.True(view.IsWaiting);
        Assert.True(view.Rows[0].IsWaiting);
        Assert.Equal(view.Editor.Caret, view.HitTest(100, 0));

        Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "the map came back");
        arrived!();
        Assert.False(view.Rows[0].IsWaiting);
        Assert.Equal(n, view.HitTest(763, 0));
    }

    /// <summary>A drag can go on far left of the window, past the line's start, while the view is scrolled across.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APointLeftOfTheLinesStart_IsTheLinesStart(bool proportional)
    {
        EditorView view = Track(new(new Editor(Docs.FromUtf8("\t" + new string('a', 200_000))), new FixedMeasurer { Proportional = proportional }));
        view.Resize(767, 524, 4, 3);
        view.ScrollAcrossTo(5000);
        Assert.Equal(0, view.HitTest(-6000, 0));

        view = Track(new(new Editor(Docs.FromUtf8("abc\t" + new string('a', 200_000))), new FixedMeasurer { Proportional = proportional }));
        view.Resize(767, 524, 4, 3);
        view.ScrollAcrossTo(5000);
        Assert.Equal(0, view.HitTest(-6000, 0));
    }

    /// <summary>A save can put the text over the saved file, where typed text takes other positions: nothing kept by position holds.</summary>
    [Fact]
    public void ASaveThatReadsTheTextAnew_ForgetsTheMaps()
    {
        string line = new('a', 200_000);
        EditorView view = Open(Docs.FromUtf8(line + "\r\nb"));
        view.Editor.MoveTo(5, extend: false);
        view.Editor.TypeText("éé");
        End(view);
        Assert.NotNull(view.MapOf(0));

        TextDocument saved = Docs.FromUtf8("aaaaaéé" + line[5..] + "\r\nb");
        SaveRequest request = view.Editor.PrepareSave("x.txt", TextEncodingKind.Utf8);
        view.Editor.CompleteSave(request, new SaveResult(saved, SaveError.None, 0, null) { Caret = 200_004, Anchor = 200_004 });
        Assert.Equal(200_004, view.Rows[0].End);
        Assert.Equal(200_003, view.CaretColumn);
        Assert.Equal(new PixelRect(763, 0, 1, 18), view.CaretRectangle);
    }

    /// <summary>A save that keeps the text's pieces keeps its maps too.</summary>
    [Fact]
    public void ASaveThatKeepsThePieces_KeepsTheMaps()
    {
        EditorView view = Open(Docs.FromUtf8(new string('a', 200_000)));
        End(view);
        LongLineMap map = view.MapOf(0)!;
        SaveRequest request = view.Editor.PrepareSave("x.txt", TextEncodingKind.Utf8);
        TextDocument saved = view.Editor.Document.SavedTo("x.txt", TextEncodingKind.Utf8, default);
        view.Editor.CompleteSave(request, new SaveResult(saved, SaveError.None, 0, null) { Caret = 200_000, Anchor = 200_000 });
        Assert.Same(map, view.MapOf(0));
    }

    /// <summary>A move that waits for a map still scrolls to the caret when the text is read anew meanwhile.</summary>
    [Fact]
    public void AMoveThatWaits_GoesOnAfterTheTextIsReadAnew()
    {
        const int n = 3 << 20;
        using BlockingCollection<Action> posted = [];
        EditorView view = Open(Docs.FromUtf8(new string('a', n)));
        view.Post = posted.Add;
        End(view);
        SaveRequest request = view.Editor.PrepareSave("x.txt", TextEncodingKind.Utf8);
        TextDocument saved = Docs.FromUtf8(new string('a', n));
        view.Editor.CompleteSave(request, new SaveResult(saved, SaveError.None, 0, null) { Caret = n, Anchor = n });
        Assert.True(view.IsWaiting);
        for (int i = 0; view.IsWaiting && i < 2; i++)
        {
            Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "the map came back");
            arrived!();
        }

        Assert.False(view.IsWaiting);
        Assert.Equal((8L * n) - 759, view.HorizontalOffset);
    }

    /// <summary>
    /// WPF takes some 20 ms to shape 1,000 characters, so the view's thread shapes only a few
    /// thousand of them for one key: the rest of the map is a worker's, however short the line.
    /// </summary>
    [Theory]
    [InlineData(30_000)]
    [InlineData(200_000)]
    public void TextShapedTogether_IsMappedOnAWorker_AndTypedInWithoutShapingTheLineAgain(int n)
    {
        FixedMeasurer measurer = new();
        using BlockingCollection<Action> posted = [];
        EditorView view = Track(new(new Editor(Docs.FromUtf8(new string('\u05E9', n))), measurer) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        End(view);
        Assert.True(view.IsWaiting);
        Assert.InRange(Shaped(), 0, 6_000);
        Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "the map came back");
        arrived!();
        Assert.Equal((10L * n) - 759, view.HorizontalOffset);

        foreach (long at in new[] { view.Editor.Caret, n, 0 })
        {
            view.Editor.MoveTo(at, extend: false);
            view.EnsureCaretVisible();
            _ = (view.Rows, view.CaretRectangle, view.Horizontal);
            measurer.ComplexRuns.Clear();
            view.Editor.TypeText("\u05E9");
            view.EnsureCaretVisible();
            Assert.NotNull(view.CaretRectangle);
            _ = (view.Rows, view.Horizontal);
            Assert.InRange(Shaped(), 0, 5_000);
            Assert.False(view.IsWaiting);
        }

        int Shaped() => measurer.ComplexRuns.Sum(r => r.Length);
    }

    /// <summary>
    /// WPF takes some 0.3 ms to measure a character the first time, as long as it takes to shape
    /// 30: a line of thousands of ideographs not measured yet is measured on a worker, whatever
    /// stands between them, and what the worker measured is not measured again for the window.
    /// </summary>
    [Theory]
    [InlineData("", "")]
    [InlineData("", "\u3000")]
    [InlineData("\u300C", "")]
    [InlineData("", "\u0301")]
    public void IdeographsNotMeasuredYet_AreMeasuredOnAWorker_AndNotAgainHere(string before, string after)
    {
        FixedMeasurer measurer = new();
        using BlockingCollection<Action> posted = [];
        string line = string.Concat(Ideographs(60_000).Select(c => before + c + after));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(line)), measurer) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);

        // The horizontal bar measures one ideograph for all (LineWidths).
        _ = (view.Rows, view.Horizontal);
        int shown = measurer.FirstMeasured;
        End(view);
        Assert.True(view.IsWaiting);
        int walked = measurer.FirstMeasured;
        Assert.InRange(walked - shown, 0, 200);

        Deliver(posted, () => !view.IsWaiting);
        _ = (view.Rows, view.CaretRectangle, view.Horizontal);
        Assert.Equal(new RowLayout(line, new FixedMeasurer(), 0, cappedRuns: true).Width - 759, view.HorizontalOffset);
        Assert.Equal(walked, measurer.FirstMeasured);
    }

    /// <summary>A map given up, here for another text, still gives the window the widths its worker measured: they are of the same font.</summary>
    [Fact]
    public void AMapGivenUp_StillGivesBackTheWidthsItsWorkerMeasured()
    {
        using ManualResetEventSlim reached = new();
        using ManualResetEventSlim go = new();
        int measured = 0;
        FixedMeasurer measurer = new()
        {
            WorkersMeasuringFirst = () =>
            {
                if (Interlocked.Increment(ref measured) == 1_000)
                {
                    reached.Set();
                    go.Wait();
                }
            },
        };
        using BlockingCollection<Action> posted = [];
        EditorView view = Track(new(new Editor(Docs.FromUtf8(new string([.. Ideographs(100_000)]))), measurer) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        End(view);
        Assert.True(reached.Wait(TimeSpan.FromSeconds(30)), "the worker measured");
        Assert.True(measurer.SimpleMeasured.Count(c => c >= '\u4E00') < 1_000);

        view.Editor.Load(Docs.FromUtf8("another text"));
        go.Set();
        Assert.True(posted.TryTake(out Action? came, TimeSpan.FromSeconds(10)), "the widths came back");
        came!();
        Assert.Equal(3_000, measurer.SimpleMeasured.Count(c => c >= '\u4E00'));
    }

    /// <summary>Ideographs of 3,000 kinds, each after another kind.</summary>
    private static IEnumerable<char> Ideographs(int count) =>
        Enumerable.Range(0, count).Select(i => (char)('\u4E00' + (i * 7919 % 3000)));

    /// <summary>The bar follows the scan: the longest line can lie past what was scanned when it was first drawn.</summary>
    [Fact]
    public void TheHorizontalRange_FollowsTheScan()
    {
        string text = string.Concat(Enumerable.Repeat("short\r\n", 200_000)) + new string('a', 300_000);
        FileText file = new(new MemoryByteSource(System.Text.Encoding.UTF8.GetBytes(text)), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        EditorView view = Open(TextDocument.FromFile(file, path: null, 1252));
        Assert.Equal(0, view.Horizontal.LargestValue);
        file.Scan(long.MaxValue);
        view.Refresh();
        Assert.Equal((300_000 * 8) - 759, view.Horizontal.LargestValue);
    }

    /// <summary>Until the scan has counted a line its width is guessed from its positions, 2 a character here; the guess does not stay.</summary>
    [Fact]
    public void TheHorizontalRange_DropsAGuessFromPositions()
    {
        const int n = 1 << 20;
        FileText file = new(new MemoryByteSource(new byte[2 * n]), TextCodec.For(TextEncodingKind.Utf16LE, 1252), TextEncodingKind.Utf16LE, 0);
        EditorView view = Open(TextDocument.FromFile(file, path: null, 1252));
        Assert.True(view.Horizontal.LargestValue > 0);
        file.Scan(long.MaxValue);
        view.Refresh();
        Assert.Equal((8L * n) - 759, view.Horizontal.LargestValue);
    }

    [Fact]
    public void TheHorizontalRange_ComesDownWhenALongLineIsCut()
    {
        EditorView view = Open(Docs.FromUtf8(new string('a', 400_000)));
        End(view);
        view.Editor.MoveTo(10_000, extend: false);
        view.Editor.MoveTo(390_000, extend: true);
        view.Editor.DeleteForward();
        view.EnsureCaretVisible();
        Assert.Equal((20_000 * 8) - 759, view.Horizontal.LargestValue);
    }

    /// <summary>
    /// The caret before a word written from right to left stands at its right, and at the line's
    /// end at the left of the last one, whether or not the place was shown when the caret went there.
    /// </summary>
    [Fact]
    public void TheCaretOutsideTheStretch_StandsWhereTheLayoutPutsIt()
    {
        string line = string.Concat(Enumerable.Repeat("\u05E9\u05DC\u05D5\u05DD ab \u05DB\u05DF ", 4000));
        line = line.TrimEnd();
        FixedMeasurer measurer = new() { RightToLeft = true };
        EditorView view = Track(new(new Editor(Docs.FromUtf8(line)), measurer));
        view.Resize(767, 524, 4, 3);
        RowLayout whole = new(line, measurer, 0, cappedRuns: true);
        long Position(int index) => System.Text.Encoding.UTF8.GetByteCount(line.AsSpan(0, index));
        foreach (int index in new[] { 0, 1, 4, 5, 8, 11_000, 11_005, 11_008, 21_999, line.Length - 1, line.Length })
        {
            foreach (long from in new[] { 0L, 100_000, long.MaxValue })
            {
                view.Editor.MoveTo(Position(index == 0 ? 20_000 : 0), extend: false);
                view.ScrollAcrossTo(from);
                view.Editor.MoveTo(Position(index), extend: false);
                view.EnsureCaretVisible();
                Assert.Equal((index, 4 + whole.XOf(index) - view.HorizontalOffset), (index, (long)view.CaretRectangle!.Value.X));
            }
        }
    }

    /// <summary>The same at the very end of the stretch laid out, where the next word begins.</summary>
    [Fact]
    public void TheCaretAtTheEndOfTheStretch_StandsBeforeTheNextWord()
    {
        string line = string.Concat(Enumerable.Repeat("\u05E9\u05DC\u05D5\u05DD ab \u05DB\u05DF ", 4000));
        FixedMeasurer measurer = new() { RightToLeft = true };
        EditorView view = Track(new(new Editor(Docs.FromUtf8(line)), measurer));
        RowLayout whole = new(line, measurer, 0, cappedRuns: true);
        for (int width = 700; width < 800; width += 3)
        {
            view.Resize(width, 524, 4, 3);
            view.ScrollAcrossTo(50_000);
            ViewRow row = view.Rows[0];
            int index = (int)row.LayoutIndex + row.Layout.Text.Length;
            view.Editor.MoveTo(row.LayoutEnd, extend: false);
            view.EnsureCaretVisible();
            Assert.Equal(4 + whole.XOf(index) - view.HorizontalOffset, view.CaretRectangle!.Value.X);
        }
    }

    /// <summary>A view whose maps come back through <paramref name="posted"/>, each line of it Hebrew letters.</summary>
    private EditorView Shaped(BlockingCollection<Action> posted, FixedMeasurer measurer, int letters, int lines = 1)
    {
        string text = string.Join("\r\n", Enumerable.Repeat(new string('\u05E9', letters), lines));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), measurer) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        return view;
    }

    /// <summary>Takes on the maps made until something holds.</summary>
    private static void Deliver(BlockingCollection<Action> posted, Func<bool> until)
    {
        while (!until())
        {
            Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "a map came back");
            arrived!();
        }
    }

    /// <summary>What is on the screen needs no place after the edit: a key shows at once, with the map made again behind it.</summary>
    [Fact]
    public void AKeyInAMappedLineOfShapedText_ShowsAtOnce()
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 60_000);
        End(view);
        Deliver(posted, () => !view.IsWaiting);
        for (int letter = 1500; letter < 60_000; letter += 1237)
        {
            Deliver(posted, () => view.MapOf(0) is not null);
            view.Editor.MoveTo(new DocumentReader(view.Editor.Document).OffsetOfColumn(0, letter), extend: false);
            view.EnsureCaretVisible();
            view.Editor.TypeText("\u05E9");
            view.EnsureCaretVisible();
            Assert.False(view.Rows[0].IsWaiting, $"the row waits after a key at {letter}");
            Assert.NotNull(view.CaretRectangle);
            view.Editor.Backspace();
            view.EnsureCaretVisible();
            Assert.False(view.Rows[0].IsWaiting, $"the row waits after Backspace at {letter}");
        }
    }

    /// <summary>Keys that come faster than the maps leave the line mapped in the end.</summary>
    [Fact]
    public void KeysBeforeTheMapIsBack_AreMappedToo()
    {
        const int n = 60_000;
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), n);
        End(view);
        Deliver(posted, () => !view.IsWaiting);
        view.Editor.MoveTo(0, extend: false);
        view.EnsureCaretVisible();
        for (int i = 0; i < 300; i++)
        {
            view.Editor.TypeText("\u05E9");
            view.EnsureCaretVisible();
        }

        Deliver(posted, () => view.MapOf(0) is not null);
        Assert.Equal((10L * (n + 300)) - 759, view.Horizontal.LargestValue);
    }

    /// <summary>
    /// With many lines of shaped text in view the budget is the whole view's, and a map that comes
    /// back has its own row read alone; an edit reads the row it changed.
    /// </summary>
    [Fact]
    public void ManyLinesOfShapedText_ShareOneBudget()
    {
        FixedMeasurer measurer = new();
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, measurer, 20_000, lines: 40);
        _ = view.Rows;
        measurer.ComplexRuns.Clear();
        End(view);
        Deliver(posted, () => view.HorizontalOffset > 0);
        measurer.ComplexRuns.Clear();
        _ = view.Rows;
        Assert.InRange(Units(), 0, 12_000);
        while (view.IsWaiting)
        {
            measurer.ComplexRuns.Clear();
            Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "a map came back");
            arrived!();
            _ = view.Rows;
            Assert.InRange(Units(), 0, 5_000);
        }

        measurer.ComplexRuns.Clear();
        view.Editor.TypeText("\u05E9");
        view.EnsureCaretVisible();
        _ = view.Rows;
        Assert.InRange(Units(), 0, 6_000);

        int Units() => measurer.ComplexRuns.Sum(r => r.Length);
    }

    /// <summary>Page Down and Down to a line whose map is being made put the caret there when it comes.</summary>
    [Fact]
    public void AMoveToARowThatWaits_GoesOnWhenItsMapComes()
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 5_000, lines: 100);
        long line = (2 * 5_000) + 2;
        view.Editor.MoveTo(3 * line, extend: false);
        End(view);
        Deliver(posted, () => !view.IsWaiting);

        view.PageDown(extend: false);
        Assert.Equal(28 * line, view.TopOffset);
        Deliver(posted, () => !view.IsWaiting);
        Assert.Equal((28 * line, (32 * line) - 2), (view.TopOffset, view.Editor.Caret));

        view.PageDown(extend: false);
        view.PageDown(extend: false);
        Deliver(posted, () => !view.IsWaiting);
        Assert.Equal((71 * line, (75 * line) - 2), (view.TopOffset, view.Editor.Caret));

        view.Editor.MoveTo((58 * line) - 2, extend: false);
        view.EnsureCaretVisible();
        Deliver(posted, () => !view.IsWaiting);
        for (int down = 1; down <= 20; down++)
        {
            view.MoveDown(extend: false);
            Deliver(posted, () => !view.IsWaiting);
            Assert.Equal(((58 + down) * line) - 2, view.Editor.Caret);
        }
    }

    /// <summary>Before a save nothing is left that would move the caret by itself.</summary>
    [Fact]
    public void MovesThatWait_CanBeGivenUp()
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 20_000, lines: 100);
        End(view);
        Deliver(posted, () => !view.IsWaiting);
        view.PageDown(extend: false);
        view.PageDown(extend: false);
        long caret = view.Editor.Caret;
        view.ForgetWaitingMoves();
        Deliver(posted, () => !view.IsWaiting);
        Assert.Equal(caret, view.Editor.Caret);
    }

    /// <summary>
    /// However many maps are asked for, half the processors stay free for the window and for other
    /// work in the background, as a file's scan.
    /// </summary>
    [Fact]
    public void ManyMaps_LeaveProcessorsForOtherWork()
    {
        using ManualResetEventSlim go = new();
        using BlockingCollection<Action> posted = [];
        CountingMeasurer font = new(go);
        string text = string.Join("\r\n", Enumerable.Repeat(new string('\u05E9', 20_000), 40));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), font) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        view.ScrollAcrossTo(100_000);
        Assert.True(view.Rows.Count(r => r.IsWaiting) > 20);
        Assert.True(SpinWait.SpinUntil(() => font.Working > 0, TimeSpan.FromSeconds(30)), "a map is being made");
        Assert.False(SpinWait.SpinUntil(() => font.Working > Math.Max(1, Environment.ProcessorCount / 2), TimeSpan.FromSeconds(2)));
        go.Set();
        Deliver(posted, () => !view.IsWaiting);
    }

    /// <summary>A font whose measurers on other threads count themselves and wait to be let go on.</summary>
    private sealed class CountingMeasurer(ManualResetEventSlim go) : ITextMeasurer
    {
        private readonly FixedMeasurer font = new();
        private int working;

        /// <summary>The workers that came to make a map.</summary>
        public int Working => Volatile.Read(ref working);

        public int LineHeight => font.LineHeight;

        public int AverageCharWidth => font.AverageCharWidth;

        public int TabStopWidth => font.TabStopWidth;

        public bool TryGetSimpleAdvance(char c, out int advance) => font.TryGetSimpleAdvance(c, out advance);

        public bool IsSimple(char c) => font.IsSimple(c);

        public bool KnowsAdvance(char c) => font.KnowsAdvance(c);

        public void TakeWidths(ITextMeasurer other) => font.TakeWidths(other);

        public int MeasureComplex(ReadOnlySpan<char> run, Span<int> leadingEdges, Span<int> trailingEdges) =>
            font.MeasureComplex(run, leadingEdges, trailingEdges);

        public Func<ITextMeasurer> ForOtherThreads() => () =>
        {
            Interlocked.Increment(ref working);
            go.Wait();
            return new FixedMeasurer();
        };
    }

    /// <summary>In a text over 1 Mi positions a line walked to its end keeps its width, though it is found without a map.</summary>
    [Fact]
    public void TheHorizontalRange_KeepsTheWidthOfALineWalkedToItsEnd()
    {
        string text = new string('m', 20_000) + "\r\n" + string.Concat(Enumerable.Repeat("short\r\n", 200_000));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer { Proportional = true }));
        view.Resize(767, 524, 4, 3);
        End(view);
        Assert.Equal((12 * 20_000) - 759, view.HorizontalOffset);
        view.Editor.MoveToLineStart(extend: false);
        view.EnsureCaretVisible();
        Assert.Equal((12 * 20_000) - 759, view.Horizontal.LargestValue);
    }

    /// <summary>Down from far along a longer line, the view more than a page past the end of the line it goes to.</summary>
    [Fact]
    public void TheCaretAtTheEndOfALineLeftOfTheView_StandsWhereTheLayoutPutsIt()
    {
        string second = string.Concat(Enumerable.Repeat("\u05E9\u05DC\u05D5\u05DD ab \u05DB\u05DF ", 1500)).TrimEnd();
        FixedMeasurer measurer = new() { RightToLeft = true };
        EditorView view = Track(new(new Editor(Docs.FromUtf8(new string('a', 60_000) + "\r\n" + second)), measurer));
        view.Resize(767, 524, 4, 3);
        End(view);
        view.MoveDown(extend: false);
        Assert.Equal(view.Editor.Document.Length, view.Editor.Caret);
        RowLayout whole = new(second, measurer, 0, cappedRuns: true);
        Assert.Equal(4 + whole.XOf(second.Length) - view.HorizontalOffset, view.CaretRectangle!.Value.X);
    }

    /// <summary>The row typed in shows at once also while the rows above it wait for their maps.</summary>
    [Fact]
    public void AKeyBelowRowsThatWait_ShowsAtOnce()
    {
        using BlockingCollection<Action> posted = [];
        FixedMeasurer measurer = new();
        EditorView view = Shaped(posted, measurer, 20_000, lines: 40);
        view.Editor.MoveTo(new DocumentReader(view.Editor.Document).NextLineStart(14L * 40_002), extend: false);
        End(view);
        Deliver(posted, () => view.CaretRectangle is not null);
        Assert.True(view.Rows.Count(r => r.IsWaiting) > 5);
        for (int key = 0; key < 20; key++)
        {
            measurer.ComplexRuns.Clear();
            view.Editor.TypeText("\u05E9");
            view.EnsureCaretVisible();
            Assert.False(view.Rows[15].IsWaiting, $"the row waits after key {key}");
            Assert.True(measurer.ComplexRuns.Sum(r => r.Length) < 3_000, $"the rows that wait are walked again at key {key}: {measurer.ComplexRuns.Sum(r => r.Length)}");
            Assert.NotNull(view.CaretRectangle);
        }
    }

    /// <summary>Plain text needs no shaping, so no budget another row used up keeps it from showing.</summary>
    [Fact]
    public void PlainRowsBetweenRowsThatWait_ShowAtOnce()
    {
        using BlockingCollection<Action> posted = [];
        string text = string.Join("\r\n", Enumerable.Range(0, 40).Select(i => new string(i % 2 == 0 ? '\u05E9' : 'a', 20_000)));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        view.Editor.MoveTo(new DocumentReader(view.Editor.Document).LineEnd(40_002), extend: false);
        view.EnsureCaretVisible();
        Assert.True(view.HorizontalOffset > 0);
        Assert.Contains(view.Rows, r => r.IsWaiting);
        Assert.All(view.Rows.Where((_, i) => i % 2 == 1), r => Assert.False(r.IsWaiting));
    }

    /// <summary>The maps of rows scrolled past are given up, so that those shown come first.</summary>
    [Fact]
    public void MapsOfRowsScrolledPast_AreGivenUp()
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 10_000, lines: 400);
        view.ScrollAcrossTo(50_000);
        for (int page = 0; page < 10; page++)
        {
            _ = view.Rows;
            view.ScrollPages(1);
        }

        _ = view.Rows;
        Assert.InRange(view.MapsBeingMade, 1, view.RowsPerPage + 1);
    }

    /// <summary>Text without spaces, typed, in which a place can be a chunk and more before the key.</summary>
    [Fact]
    public void AKeyInAMappedLineOfLongRuns_ShowsAtOnce()
    {
        const int n = 60_000;
        using BlockingCollection<Action> posted = [];
        Editor editor = new(TextDocument.CreateEmpty(1252));
        editor.TypeText(string.Concat(Enumerable.Range(0, n / 701).Select(_ => new string('\u05E9', 700) + " ")));
        EditorView view = Track(new(editor, new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        End(view);
        Deliver(posted, () => !view.IsWaiting);
        for (int letter = 1500; letter < editor.Document.Length; letter += 337)
        {
            Deliver(posted, () => view.MapOf(0) is not null);
            view.Editor.MoveTo(letter, extend: false);
            view.EnsureCaretVisible();
            view.Editor.TypeText("\u05E9");
            view.EnsureCaretVisible();
            Assert.False(view.Rows[0].IsWaiting, $"the row waits after a key at {letter}");
        }
    }

    /// <summary>The walk along the stretch laid out can be the one that comes to the line's end.</summary>
    [Fact]
    public void TheHorizontalRange_KeepsTheWidthOfALineWhoseEndWasLaidOut()
    {
        string text = new string('m', 9000) + " " + new string('m', 9000) + " mm mm mm mm\r\n" + string.Concat(Enumerable.Repeat("short\r\n", 200_000));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer { Proportional = true }));
        view.Resize(767, 524, 4, 3);
        foreach (Action<Editor> key in new Action<Editor>[] { e => e.MoveWordRight(false), e => e.MoveWordRight(false), e => e.MoveToLineEnd(false) })
        {
            key(view.Editor);
            view.EnsureCaretVisible();
            _ = view.Rows;
        }

        long widest = view.Horizontal.LargestValue;
        view.Editor.MoveToLineStart(extend: false);
        view.EnsureCaretVisible();
        Assert.Equal(widest, view.Horizontal.LargestValue);
    }

    /// <summary>The moves pressed ahead are done one at a time, so that the window paints and takes input between them.</summary>
    [Fact]
    public void MovesPressedAhead_AreDoneOneAtATime()
    {
        using BlockingCollection<Action> posted = [];
        string text = new string('\u05E9', 60_000) + string.Concat(Enumerable.Range(2, 400).Select(i => $"\r\nline {i}"));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        End(view);
        for (int i = 0; i < 6; i++)
        {
            view.PageDown(extend: false);
        }

        int callbacks = 0;
        while (view.IsWaiting)
        {
            long before = view.Editor.Caret;
            Assert.True(posted.TryTake(out Action? next, TimeSpan.FromSeconds(30)), "something comes");
            next!();
            callbacks++;
            Assert.InRange(LineOf(view, view.Editor.Caret) - LineOf(view, before), 0, 28);
        }

        Assert.Equal(1 + (6 * 28), LineOf(view, view.Editor.Caret));
        Assert.InRange(callbacks, 6, 7);
    }

    /// <summary>Page Down after End scrolls at once, though the caret's x is not known yet.</summary>
    [Fact]
    public void PageDownWhileEndWaits_ScrollsAtOnce()
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 20_000, lines: 100);
        End(view);
        view.PageDown(extend: false);
        Assert.Equal(29, LineOf(view, view.TopOffset));
        Deliver(posted, () => !view.IsWaiting);
        Assert.Equal((29, 29), (LineOf(view, view.TopOffset), LineOf(view, view.Editor.Caret)));
        Assert.Equal((20_000 * 10) - 759, view.HorizontalOffset);
    }

    /// <summary>
    /// A scroll made while a key waits for a map stays, and the caret goes where the key leads; the
    /// next key goes on from both, as in a view that makes its maps itself.
    /// </summary>
    [Theory]
    [InlineData("End,Lines,Down")]
    [InlineData("PageDown,Lines,PageDown")]
    [InlineData("Thumb,Last,Down,Lines up,Down")]
    [InlineData("End,Thumb,PageDown")]
    [InlineData("End,All,Down")]
    [InlineData("End,Across,Down")]
    [InlineData("PageDown,Across,Lines,Shift")]
    public void AScrollWhileAKeyWaits_Stays(string keys)
    {
        using BlockingCollection<Action> posted = [];
        string text = string.Join("\r\n", Enumerable.Repeat(new string('\u05E9', 20_000), 200));
        FixedMeasurer Font() => new() { ComplexWidth = 8 };
        EditorView with = Track(new(new Editor(Docs.FromUtf8(text)), Font()) { Post = posted.Add });
        EditorView without = Track(new(new Editor(Docs.FromUtf8(text)), Font()));
        foreach (EditorView view in new[] { with, without })
        {
            view.Resize(767, 524, 4, 3);
            view.Editor.MoveTo(2000, extend: false);
            view.EnsureCaretVisible();
        }

        Deliver(posted, () => !with.IsWaiting && !with.IsMapping);
        foreach (string key in keys.Split(','))
        {
            foreach (EditorView view in new[] { with, without })
            {
                switch (key)
                {
                    case "End": End(view); break;
                    case "Lines": view.ScrollLines(60); break;
                    case "Lines up": view.ScrollLines(-15); break;
                    case "Last":
                        view.Editor.MoveTo(view.Rows[^1].Start, extend: false);
                        End(view);
                        break;
                    case "Thumb": view.ScrollTo(70); break;
                    case "Across": view.ScrollAcrossTo(90_000); break;
                    case "All": view.Editor.SelectAll(); break;
                    case "PageDown": view.PageDown(extend: false); break;
                    case "Shift": view.MoveDown(extend: true); break;
                    default: view.MoveDown(extend: false); break;
                }
            }

            if (key == "Last")
            {
                Deliver(posted, () => !with.IsWaiting && !with.IsMapping);
            }
        }

        Deliver(posted, () => !with.IsWaiting && !with.IsMapping);
        Assert.Equal(
            (LineOf(without, without.Editor.Caret), LineOf(without, without.Editor.Anchor), LineOf(without, without.TopOffset)),
            (LineOf(with, with.Editor.Caret), LineOf(with, with.Editor.Anchor), LineOf(with, with.TopOffset)));
        if (keys != "End,All,Down")
        {
            Assert.Equal((without.Editor.Caret, without.HorizontalOffset), (with.Editor.Caret, with.HorizontalOffset));
        }
    }

    /// <summary>A scroll is done at once however many row moves are pressed ahead, and gives up those not begun.</summary>
    [Fact]
    public void AScroll_IsNotKeptBehindTheMovesPressedAhead()
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 20_000, lines: 300);
        End(view);
        Deliver(posted, () => !view.IsWaiting && !view.IsMapping);
        for (int i = 0; i < 3; i++)
        {
            view.PageDown(extend: false);
        }

        long top = LineOf(view, view.TopOffset);
        view.ScrollLines(60);
        view.ScrollAcrossTo(20_000);
        Assert.Equal((top + 60, 20_000), (LineOf(view, view.TopOffset), view.HorizontalOffset));
        Deliver(posted, () => !view.IsWaiting && !view.IsMapping);
        Assert.Equal((top + 60, 20_000), (LineOf(view, view.TopOffset), view.HorizontalOffset));
    }

    /// <summary>End's scroll across is done when the map of its own line comes, whatever the next key waits for.</summary>
    [Fact]
    public void EndsScroll_DoesNotWaitForTheRowOfTheNextKey()
    {
        using BlockingCollection<Action> posted = [];
        string text = new string('\u05E9', 20_000) + "\r\n" + new string('\u05E9', 1_000_000);
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        End(view);
        Assert.True(posted.TryTake(out Action? first, TimeSpan.FromSeconds(30)), "the first line's map came back");
        view.MoveDown(extend: false);
        first!();
        Assert.True(view.IsMoveWaiting);

        // What the caret is outside the view by and a third of its width, in whole average characters.
        Assert.Equal(((3 * (200_000 - 760)) + 760) / 24 * 8, view.HorizontalOffset);
        Assert.NotNull(view.CaretRectangle);
        Deliver(posted, () => !view.IsWaiting);
        Assert.Equal(2, LineOf(view, view.Editor.Caret));
    }

    /// <summary>A walk that gave up past the place looked for has found it, also when it used up what the rows share.</summary>
    [Theory]
    [InlineData("", 400_000, 2_800_000)]
    [InlineData("short\r\n", 200_000, 1_605_760)]
    public void ARowWithinWhatWasWalked_IsShown(string before, int plain, int across)
    {
        using BlockingCollection<Action> posted = [];
        string text = before + new string('a', plain) + new string('\u05E9', 100_000);
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        view.ScrollAcrossTo(across);
        Assert.False(view.Rows[^1].IsWaiting);
    }

    /// <summary>The caret put on a row left blank shows it: the walk that found the place found the row.</summary>
    [Theory]
    [InlineData(1_500)]
    [InlineData(2_500)]
    public void TheCaretMovedToABlankRow_ShowsIt(int letter)
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 110_000, lines: 60);
        view.Editor.MoveTo(2 * letter, extend: false);
        view.EnsureCaretVisible();
        Assert.True(view.Rows.Count(r => r.IsWaiting) > 10);
        for (int line = 2; line <= 9 && !view.IsMoveWaiting; line++)
        {
            view.MoveDown(extend: true);
            if (view.CaretRectangle is { } caret)
            {
                Assert.False(view.Rows[caret.Y / 18].IsWaiting, $"the caret stands on a blank row on line {line}");
            }
        }
    }

    /// <summary>Asserts that the caret is drawn, and on a row that shows its text.</summary>
    private static void AssertCaretsRowShows(EditorView view)
    {
        Assert.NotNull(view.CaretRectangle);
        Assert.False(view.Rows[view.CaretRectangle!.Value.Y / 18].IsWaiting, "the caret stands on a blank row");
    }

    /// <summary>The same when the move scrolls up to the text's first line, by a key or by a drag above the window.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCaretMovedUpToABlankFirstLine_ShowsIt(bool dragged)
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 110_000, lines: 40);
        view.ScrollLines(1);
        view.Editor.MoveTo(220_002 + (2 * 3_500), extend: false);
        view.EnsureCaretVisible();
        Deliver(posted, () => view.CaretRectangle is not null);
        if (dragged)
        {
            view.MoveToPoint(view.CaretRectangle!.Value.X, -5, extend: true);
        }
        else
        {
            view.MoveUp(extend: false);
        }

        Assert.Equal(0, view.TopOffset);
        AssertCaretsRowShows(view);
    }

    /// <summary>The same when the user scrolled across while the move waited, so that it scrolls across no more.</summary>
    [Fact]
    public void TheCaretMovedToABlankRow_AfterAScrollAcross_ShowsIt()
    {
        using BlockingCollection<Action> posted = [];
        string text = string.Join("\r\n", Enumerable.Repeat(new string('\u05E9', 5_000), 2));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer { ComplexWidth = 8 }) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        End(view);
        view.MoveDown(extend: false);
        Assert.True(view.IsMoveWaiting);
        view.ScrollAcrossTo(long.MaxValue);
        Deliver(posted, () => !view.IsMoveWaiting);
        Assert.Equal(2, LineOf(view, view.Editor.Caret));
        AssertCaretsRowShows(view);
    }

    /// <summary>The same when the move scrolls down and across at once.</summary>
    [Fact]
    public void TheCaretMovedToABlankRow_ScrollingBothWays_ShowsIt()
    {
        using BlockingCollection<Action> posted = [];
        string text = string.Join("\r\n", Enumerable.Range(0, 40).Select(i => i < 29 ? new string('a', 9_000) : new string('\u05E9', 110_000)));
        EditorView view = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        view.Editor.MoveTo((28 * 9_002) + 4_800, extend: false);
        view.EnsureCaretVisible();
        view.ScrollAcrossTo((4_800 * 8) - 760 - 300);
        view.MoveDown(extend: false);
        AssertCaretsRowShows(view);
    }

    private static long LineOf(EditorView view, long offset)
    {
        Assert.True(new DocumentReader(view.Editor.Document).TryGetLineNumber(offset, out long line));
        return line;
    }

    /// <summary>A row left blank when the others had used up the budget shows once a walk reaches it, before its map comes.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARowBlankForTheSharedBudget_ShowsAsSoonAsAWalkReachesIt(bool typedFirst)
    {
        using BlockingCollection<Action> posted = [];
        EditorView view = Shaped(posted, new FixedMeasurer(), 110_000, lines: 60);
        view.Editor.MoveTo(2 * 3_000, extend: false);
        view.EnsureCaretVisible();
        _ = view.Rows;
        if (typedFirst)
        {
            view.Editor.TypeText("\u05E9");
            view.EnsureCaretVisible();
        }

        int blank = view.Rows.Count(r => r.IsWaiting);
        Assert.True(blank > 0);
        for (int i = 0; i < 40; i++)
        {
            view.ScrollLines(1);
            _ = view.Rows;
            view.ScrollLines(-1);
            _ = view.Rows;
        }

        Assert.Equal(0, view.Rows.Count(r => r.IsWaiting));
    }

    /// <summary>The caret's row shows as soon as a move along it has walked there.</summary>
    [Fact]
    public void TheCaretsRow_ShowsWhenTheCaretIsWalkedTo()
    {
        using BlockingCollection<Action> posted = [];
        FixedMeasurer measurer = new();
        EditorView view = Shaped(posted, measurer, 110_000);
        view.ScrollAcrossTo(60_000);
        Assert.True(view.Rows[0].IsWaiting);
        for (int letter = 1000; letter <= 9000; letter += 1000)
        {
            view.Editor.MoveTo(2 * letter, extend: false);
            view.EnsureCaretVisible();
            Assert.False(view.Rows[0].IsWaiting, $"the row waits with the caret at {letter}");
            Assert.NotNull(view.CaretRectangle);
        }
    }

    /// <summary>The caret's line has a budget of its own: the rows below it still have theirs.</summary>
    [Fact]
    public void TheCaretsLine_TakesNothingFromTheOtherRows()
    {
        using BlockingCollection<Action> posted = [];
        string plain = new string('a', 9_000) + "\u05E9" + new string('a', 9_000);
        EditorView view = Track(new(new Editor(Docs.FromUtf8(new string('\u05E9', 20_000) + "\r\n" + plain + "\r\n" + plain)), new FixedMeasurer()) { Post = posted.Add });
        view.Resize(767, 524, 4, 3);
        view.ScrollAcrossTo(100_000);
        Assert.Equal([true, false, false], view.Rows.Select(r => r.IsWaiting));
    }
}
