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

using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Layout;

/// <summary>
/// What of an <see cref="Editor"/>'s text is on the screen, with Word Wrap off: the rows, the
/// caret and the selection in device pixels, the two scroll bars, and the moves that depend on
/// them. It belongs to the UI thread. How far each move goes is Notepad's
/// (docs/notepad-reference.md, "Moving and scrolling the view"). A long line is laid out only
/// around what is shown, and found along through its <see cref="LongLineMap"/> (docs/design/text-area.md).
/// </summary>
public sealed class EditorView
{
    /// <summary>The positions past which a line is long: laid out only around what is shown.</summary>
    internal const long LongLinePositions = 8192;

    /// <summary>The longest line whose map is made on the UI thread, in positions; a longer one's is made on a worker.</summary>
    internal const long MapHereLimit = 1L << 20;

    /// <summary>
    /// The code units one walk shapes on the UI thread at most, but for the run it is in: WPF
    /// takes some 20 ms for 1,000, so the map of a line with more of them is made on a worker too.
    /// It reaches from the last place an edit leaves, <see cref="EditMargin"/> and a chunk before
    /// it at most, past the run at the view's edge.
    /// </summary>
    internal const int ShapeHereLimit = 3 * LineMeasurer.ChunkComplexUnits;

    /// <summary>
    /// The code units the walks to all the rows of the view but the caret's may shape together;
    /// past it a line that needs more waits for a worker's map.
    /// </summary>
    internal const int ShapeRowsLimit = ShapeHereLimit;

    /// <summary>How far before an edit the places of a long line's map are dropped, as they may depend on what follows them.</summary>
    internal const long EditMargin = 1024;

    /// <summary>The longest text whose every line is measured for the horizontal scroll bar, in positions.</summary>
    private const long MeasureAllLimit = 1L << 20;

    /// <summary>The characters the layouts kept for other rows than those shown may hold together.</summary>
    private const int KeptChars = 256 * 1024;

    /// <summary>
    /// Where the workers make maps: on half the processors at most, as a view of long lines asks
    /// for one a row, and the window and other work in the background need the rest.
    /// </summary>
    private static readonly TaskScheduler Mappers =
        new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, Math.Max(1, Environment.ProcessorCount / 2)).ConcurrentScheduler;

    /// <summary>The layouts made in this font, by their text, so that an edit lays out only the rows it changes.</summary>
    private readonly Dictionary<string, RowLayout> layouts = new(StringComparer.Ordinal);

    /// <summary>The long lines met so far, by their start in the text now.</summary>
    private readonly Dictionary<long, LongLine> longLines = [];

    /// <summary>The stretches of the long lines shown, so that only the row an edit changed is laid out again.</summary>
    private Dictionary<LongLine, Stretch> stretches = [];

    /// <summary>What is left of <see cref="ShapeRowsLimit"/> while the rows of the view are read; null at other times.</summary>
    private int? shapingLeft;

    /// <summary>The characters <see cref="layouts"/> holds.</summary>
    private int layoutChars;

    /// <summary>The font.</summary>
    private ITextMeasurer measurer;

    /// <summary>Reads the text shown; made anew when it changes.</summary>
    private DocumentReader reader;

    /// <summary>Walks long lines on this thread; null until one is walked.</summary>
    private LineMeasurer? walker;

    /// <summary>The rows shown; null until they are asked for.</summary>
    private List<ViewRow>? rows;

    /// <summary>Whether nothing but an edit, and the scroll across to the caret after it, came since the rows were read, so that what was left blank would be again.</summary>
    private bool rowsAfterEdit;

    /// <summary>The caret's line, for the caret it was read for; null until it is asked for.</summary>
    private (long Caret, ViewRow Row)? caretRow;

    /// <summary>The caret's x, for the caret it was found for, null in it while its line's map is being made.</summary>
    private (long Caret, long? X)? caretX;

    /// <summary>The last top the text can be scrolled to; null until it is asked for.</summary>
    private long? lastTop;

    /// <summary>The width of the longest line of a text short enough to measure whole; null until it is asked for.</summary>
    private long? longest;

    /// <summary>The widest row laid out whole so far in a text too long to measure whole.</summary>
    private long widestSeen;

    /// <summary>The width of the text between the margins.</summary>
    private int textWidth = 1;

    /// <summary>The view's height.</summary>
    private int height = 1;

    /// <summary>The margin left of the text.</summary>
    private int leftMargin;

    /// <summary>Whether the view is to scroll across to the caret once its line's map arrives.</summary>
    private bool ensurePending;

    /// <summary>
    /// The row a move is to put the caret on once the maps it needs arrive: the line's start, the
    /// x, null while the caret's own line waits, and whether the selection grows.
    /// </summary>
    private (long Start, long? X, bool Extend)? pendingRow;

    /// <summary>Whether the view then scrolls across to the caret, which a scroll of the user's meanwhile takes the place of. Down or up it has scrolled already.</summary>
    private bool pendingScrollsAcross;

    /// <summary>The moves by rows pressed while one waits, done after it in turn; a scroll of the user's gives them up.</summary>
    private readonly Queue<Action> movesAfter = new();

    /// <summary>Whether the next of <see cref="movesAfter"/> has been posted, to be done after the user's input.</summary>
    private bool nextPosted;

    /// <summary>Whether the caret is being moved by a move by rows, which leaves those after it.</summary>
    private bool movingByRows;

    /// <summary>The word a double click selected, from which a drag goes on by words; null once the text has changed since.</summary>
    private (long Start, long End)? clickedWord;

    /// <summary>Makes the view of an editor, at the text's start.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="measurer">The font.</param>
    public EditorView(Editor editor, ITextMeasurer measurer)
    {
        Editor = editor;
        this.measurer = measurer;
        reader = new DocumentReader(editor.Document);
        editor.Changed += OnEditorChanged;
    }

    /// <summary>Raised when something this view gives may have changed; several times for one key at most.</summary>
    public event EventHandler? Changed;

    /// <summary>The editor shown.</summary>
    public Editor Editor { get; }

    /// <summary>
    /// Runs an action later on the view's thread: how the map of a line over
    /// <see cref="MapHereLimit"/>, or with much text to shape, comes back from the worker that
    /// makes it. Null, as in most tests, makes every map on the view's thread when it is needed.
    /// </summary>
    public Action<Action>? Post { get; set; }

    /// <summary>Whether a move or a row waits for the map of a long line, which a worker is making.</summary>
    public bool IsWaiting
    {
        get
        {
            // Asked for first, the rows and the caret's place start the maps they need.
            bool asked = pendingRow is not null || (ensurePending && CaretX() is null) || ShownRows().Exists(r => r.IsWaiting);
            return nextPosted || (asked && IsMapping);
        }
    }

    /// <summary>Whether a move by rows waits for a map: a key held down is not to press more of them.</summary>
    public bool IsMoveWaiting => nextPosted || (pendingRow is not null && IsMapping);

    /// <summary>The font the text is laid out in; the top line stays when it changes.</summary>
    public ITextMeasurer Measurer
    {
        get => measurer;
        set
        {
            measurer = value;
            layouts.Clear();
            layoutChars = 0;
            longest = null;
            widestSeen = 0;
            caretRow = null;
            caretX = null;
            walker = null;
            ForgetWaitingMoves();
            ForgetLongLines();
            OnResized();
            ResumePendingMove();
        }
    }

    /// <summary>The start of the first line shown.</summary>
    public long TopOffset { get; private set; }

    /// <summary>How far the text is scrolled to the left, in device pixels.</summary>
    public long HorizontalOffset { get; private set; }

    /// <summary>The rows that fit whole, at least 1; one that fits in part is left blank, as in Notepad.</summary>
    public int RowsPerPage => Math.Max(1, height / measurer.LineHeight);

    /// <summary>The rows shown, from the top; fewer than <see cref="RowsPerPage"/> when the text is shorter.</summary>
    public IReadOnlyList<ViewRow> Rows => ShownRows();

    /// <summary>The caret's column, from 1, as the status bar shows it (R-039): the UTF-16 code units before it on its line, counted from a place of the line's map, not from its start.</summary>
    public long CaretColumn
    {
        get
        {
            ViewRow row = CaretRow();
            long caret = Editor.Caret;
            LinePlace from = row.IsLong && longLines.TryGetValue(row.Start, out LongLine? line)
                ? Absolute(row.Start, LongLineMap.AtOrBefore(line.Kept, caret - row.Start))
                : new LinePlace(row.Start, 0, 0);
            return from.Index + reader.CountChars(from.Offset, caret) + 1;
        }
    }

    /// <summary>Where the caret is drawn, one pixel wide; null when it is outside the view, or while its line's map is being made.</summary>
    public PixelRect? CaretRectangle
    {
        get
        {
            int row = RowOfCaret();
            if (row < 0 || row >= ShownRows().Count || CaretX() is not { } caret)
            {
                return null;
            }

            long x = caret - HorizontalOffset;
            return x >= 0 && x <= textWidth ? new PixelRect(leftMargin + (int)x, row * measurer.LineHeight, 1, measurer.LineHeight) : null;
        }
    }

    /// <summary>
    /// The selection on each row that shows some of it, cut at the margins. It reaches one pixel
    /// past the last character, and a line break adds nothing to it, as in Notepad.
    /// </summary>
    public IReadOnlyList<PixelRect> SelectionRectangles
    {
        get
        {
            List<PixelRect> rectangles = [];
            if (!Editor.HasSelection)
            {
                return rectangles;
            }

            List<ViewRow> shown = ShownRows();
            for (int i = 0; i < shown.Count; i++)
            {
                if (SelectionOn(shown[i]) is not { } extent)
                {
                    continue;
                }

                long left = Math.Max(extent.Left - HorizontalOffset, 0);
                long right = Math.Min(extent.Right + 1 - HorizontalOffset, textWidth);
                if (left < right)
                {
                    rectangles.Add(new PixelRect(
                        leftMargin + (int)left, i * measurer.LineHeight, (int)(right - left), measurer.LineHeight));
                }
            }

            return rectangles;
        }
    }

    /// <summary>The vertical scroll bar: in lines once the scan has counted them, by the position in the text until then (R-053).</summary>
    public ScrollRange Vertical
    {
        get
        {
            if (reader.TryGetLineCount(out long count) && reader.TryGetLineNumber(TopOffset, out long line))
            {
                return new ScrollRange(line - 1, RowsPerPage, Math.Max(0, count - RowsPerPage));
            }

            return new ScrollRange(TopOffset, Math.Max(1, ShownRows()[^1].Next - TopOffset), LastTop());
        }
    }

    /// <summary>The horizontal scroll bar, in device pixels: the widest line known and a pixel for the caret after it.</summary>
    public ScrollRange Horizontal => new(HorizontalOffset, textWidth, Math.Max(LargestHorizontal(), HorizontalOffset));

    /// <summary>Gives the view its size. The caret need not stay in it.</summary>
    /// <param name="width">Its width in device pixels.</param>
    /// <param name="height">Its height in device pixels.</param>
    /// <param name="leftMargin">The blank at its left, which scrolls nothing.</param>
    /// <param name="rightMargin">The blank at its right.</param>
    public void Resize(int width, int height, int leftMargin, int rightMargin)
    {
        int text = Math.Max(1, width - leftMargin - rightMargin);
        if ((text, height, leftMargin) != (textWidth, this.height, this.leftMargin))
        {
            (textWidth, this.height, this.leftMargin) = (text, height, leftMargin);
            OnResized();
        }
    }

    /// <summary>Takes on what the background scan has counted since.</summary>
    public void Refresh() => Changed?.Invoke(this, EventArgs.Empty);

    /// <summary>The caret stop nearest a point. A point above or below the view is on the row just outside it.</summary>
    /// <param name="x">The point's x in device pixels; it may lie outside the view.</param>
    /// <param name="y">Its y.</param>
    /// <returns>The document position; the caret's while the map of a long line there is being made.</returns>
    public long HitTest(int x, int y) => TryHitTest(x, y) ?? Editor.Caret;

    /// <summary>Moves the caret a row up, at the x it is drawn at: Up.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveUp(bool extend) => InTurn(() => MoveByRow(-1, extend));

    /// <summary>Moves the caret a row down, at the x it is drawn at: Down.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveDown(bool extend) => InTurn(() => MoveByRow(1, extend));

    /// <summary>Scrolls a page up and takes the caret along: Page Up.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void PageUp(bool extend) => InTurn(() => MoveByPage(-1, extend));

    /// <summary>Scrolls a page down and takes the caret along: Page Down.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void PageDown(bool extend) => InTurn(() => MoveByPage(1, extend));

    /// <summary>
    /// Moves the caret to a point and scrolls to it: a click, or with <paramref name="extend"/> a
    /// drag or Shift and a click. Nothing happens while the map of a long line there is being made.
    /// </summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    /// <param name="extend">Whether the selection grows to it.</param>
    public void MoveToPoint(int x, int y, bool extend)
    {
        if (TryHitTest(x, y) is { } at)
        {
            Editor.MoveTo(at, extend);
            EnsureCaretVisible();
        }
    }

    /// <summary>Selects the word at a point and the spaces after it: a double click.</summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    public void SelectWordAtPoint(int x, int y)
    {
        if (TryHitTest(x, y) is { } at)
        {
            Editor.SelectWordAt(at);
            clickedWord = (Editor.SelectionStart, Editor.SelectionEnd);
            EnsureCaretVisible();
        }
    }

    /// <summary>
    /// Extends the selection by whole words to a point: a drag that began with a double click. It
    /// does nothing once the text has changed since the click, as the word is no longer there.
    /// </summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    public void ExtendWordsToPoint(int x, int y)
    {
        if (clickedWord is { } word && TryHitTest(x, y) is { } at)
        {
            Editor.SelectWordsTo(word.Start, word.End, at);
            EnsureCaretVisible();
        }
    }

    /// <summary>Scrolls by lines; the caret stays where it is in the text, as with every scroll.</summary>
    /// <param name="lines">The lines, down when positive.</param>
    public void ScrollLines(long lines) => ScrollByUser(() => ScrollRows(lines));

    /// <summary>Scrolls by pages, each a row less than the view shows.</summary>
    /// <param name="pages">The pages, down when positive.</param>
    public void ScrollPages(int pages) => ScrollByUser(() => ScrollRows((long)pages * RowsOfPage));

    /// <summary>Scrolls to a value of <see cref="Vertical"/>.</summary>
    /// <param name="value">The value; one outside the range goes to its end.</param>
    public void ScrollTo(long value) => ScrollByUser(() => ScrollToValue(value));

    /// <summary>Scrolls to a value of <see cref="Vertical"/>, as <see cref="ScrollTo"/>.</summary>
    /// <param name="value">The value; one outside the range goes to its end.</param>
    private void ScrollToValue(long value)
    {
        ScrollRange range = Vertical;
        long to = Math.Clamp(value, 0, range.LargestValue);
        if (to == range.Value)
        {
            return;
        }

        // The last top is asked for by its place, as the count of lines may not be known.
        if (to == range.LargestValue)
        {
            SetTop(LastTop());
        }
        else if (reader.TryGetLineCount(out _) && reader.TryGetLineStart(to + 1, out long start))
        {
            SetTop(start);
        }
        else
        {
            SetTop(LineStartNear(to));
        }
    }

    /// <summary>Scrolls across by average characters: the arrows of the horizontal scroll bar.</summary>
    /// <param name="columns">The characters, to the right when positive.</param>
    public void ScrollColumns(long columns) => ScrollAcrossTo(HorizontalOffset + (columns * measurer.AverageCharWidth));

    /// <summary>Scrolls across by pages, each a pixel less than the text's width: a click beside the thumb.</summary>
    /// <param name="pages">The pages, to the right when positive.</param>
    public void ScrollPagesAcross(int pages) => ScrollAcrossTo(HorizontalOffset + ((long)pages * (textWidth - 1)));

    /// <summary>Scrolls across to a value of <see cref="Horizontal"/>.</summary>
    /// <param name="value">The value; one outside the range goes to its end.</param>
    public void ScrollAcrossTo(long value)
    {
        // The user's scroll takes the place of one across to the caret that still waits, and of
        // the moves pressed ahead, which would scroll on.
        movesAfter.Clear();
        ensurePending = false;
        pendingScrollsAcross = false;
        rowsAfterEdit = false;
        SetHorizontal(Math.Clamp(value, 0, Horizontal.LargestValue));
    }

    /// <summary>What Ctrl+Page Down does in Notepad: scrolls a page less an average character to the right; the caret stays.</summary>
    public void ScrollAcrossByCtrlPageDown() => ScrollAcrossTo(HorizontalOffset + textWidth - measurer.AverageCharWidth);

    /// <summary>What Ctrl+Page Up does in Notepad, odd as it is: scrolls to the right end; the caret stays.</summary>
    public void ScrollAcrossByCtrlPageUp() => ScrollAcrossTo(long.MaxValue);

    /// <summary>
    /// Scrolls until the caret is in the view: by as few rows as it takes, and across by what it
    /// is outside and a third of the width, in whole average characters. While the map of the
    /// caret's long line is being made, the scroll across waits for it. Moves by rows that wait
    /// are given up: the caret is where the user wants it.
    /// </summary>
    public void EnsureCaretVisible()
    {
        ForgetWaitingMoves();
        ScrollToCaret();
    }

    /// <summary>
    /// Gives up the moves by rows that wait for a map, so that nothing moves the caret by itself:
    /// before a save, which holds the caret where it is until it is done.
    /// </summary>
    public void ForgetWaitingMoves()
    {
        pendingRow = null;
        movesAfter.Clear();
    }

    /// <summary>Scrolls to the caret, as <see cref="EnsureCaretVisible"/>, and leaves the moves that wait.</summary>
    private void ScrollToCaret()
    {
        ScrollDownToCaret();
        ScrollAcrossToCaret();
    }

    /// <summary>Scrolls down or up until the caret's row is in the view.</summary>
    private void ScrollDownToCaret() => ScrollDownTo(CaretRow().Start);

    /// <summary>Scrolls down or up by as few rows as it takes until a line is in the view.</summary>
    /// <param name="start">The line's start.</param>
    private void ScrollDownTo(long start)
    {
        if (start < TopOffset)
        {
            SetTop(start);
        }
        else if (RowOf(start) >= RowsPerPage)
        {
            SetTop(Back(start, RowsPerPage - 1));
        }
    }

    /// <summary>Scrolls across until the caret is in the view, now or when the map of its line comes.</summary>
    private void ScrollAcrossToCaret()
    {
        if (CaretX() is not { } x)
        {
            ensurePending = true;
            return;
        }

        ensurePending = false;
        if (x < HorizontalOffset)
        {
            SetHorizontal(Math.Max(0, HorizontalOffset - Jump(HorizontalOffset - x)));
        }
        else if (x > HorizontalOffset + textWidth)
        {
            SetHorizontal(Math.Min(LargestHorizontal(), HorizontalOffset + Jump(x - HorizontalOffset - textWidth)));
        }

        ShowCaretsRow(x);

        long Jump(long outside) => ((3 * outside) + textWidth) / (3 * measurer.AverageCharWidth) * measurer.AverageCharWidth;
    }

    /// <summary>Whether a worker is making a map, though nothing may wait for it.</summary>
    internal bool IsMapping => MapsBeingMade > 0;

    /// <summary>The maps workers are making.</summary>
    internal int MapsBeingMade => longLines.Values.Count(l => l.Building is not null);

    /// <summary>Has the caret's row read again when it was left blank and the caret is in the view: the walk that found the caret's place reaches it.</summary>
    /// <param name="x">The caret's x.</param>
    private void ShowCaretsRow(long x)
    {
        long start = CaretRow().Start;
        if (x < HorizontalOffset || x > HorizontalOffset + textWidth || !longLines.TryGetValue(start, out LongLine? line))
        {
            return;
        }

        // The rows may be still to be read, after a scroll: then this one is walked again with them.
        line.BlankFrom = line.BlankAt = null;
        int blank = rows?.FindIndex(r => r.IsWaiting && r.Start == start) ?? -1;
        if (blank >= 0)
        {
            rows![blank] = ReadRow(start);
            KeepStretches();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The map of a long line, for the tests.</summary>
    /// <param name="lineStart">The line's start in the text now.</param>
    /// <returns>The map; null when the line has none, whole and up to date.</returns>
    internal LongLineMap? MapOf(long lineStart) => longLines.TryGetValue(lineStart, out LongLine? line) ? line.Map : null;

    /// <summary>A place of a long line, from the line's start, made a place of the text.</summary>
    /// <param name="lineStart">The line's start.</param>
    /// <param name="place">The place, its position from the line's start.</param>
    /// <returns>The place, its position a document position.</returns>
    private static LinePlace Absolute(long lineStart, LinePlace place) => place with { Offset = lineStart + place.Offset };

    /// <summary>The rows Page Up, Page Down and a click beside the thumb scroll by.</summary>
    private int RowsOfPage => Math.Max(1, RowsPerPage - 1);

    /// <summary>The walker of long lines on this thread.</summary>
    private LineMeasurer Walker => walker ??= new LineMeasurer(reader, measurer);

    /// <summary>The caret stop nearest a point, as <see cref="HitTest"/>.</summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    /// <returns>The position; null while the map of a long line there is being made.</returns>
    private long? TryHitTest(int x, int y)
    {
        int row = (int)Math.Clamp(Math.Floor((double)y / measurer.LineHeight), -1, RowsPerPage);
        ViewRow hit = RowFromTop(row) ?? (row < 0 ? ShownRows()[0] : ShownRows()[^1]);
        return OffsetAt(hit, (long)x - leftMargin + HorizontalOffset);
    }

    /// <summary>Does a move by rows, after those that wait for a map, if any do.</summary>
    /// <param name="move">The move.</param>
    private void InTurn(Action move)
    {
        if (IsMoveWaiting)
        {
            movesAfter.Enqueue(move);
            return;
        }

        // What waits though no map is being made waits in vain: the file could not be read.
        ForgetWaitingMoves();
        move();
    }

    /// <summary>
    /// Does a scroll of the user's down or up: at once, and it stays when the row that waits gets
    /// the caret. The moves pressed ahead and not begun are given up, as they would scroll on.
    /// </summary>
    /// <param name="scroll">The scroll.</param>
    private void ScrollByUser(Action scroll)
    {
        movesAfter.Clear();
        scroll();
    }

    /// <summary>Has the next move made ahead done after what the user does meanwhile, so that the window paints and takes input between two.</summary>
    private void PostNextMove()
    {
        if (movesAfter.Count > 0 && !nextPosted && Post is { } post)
        {
            nextPosted = true;
            post(DoNextMove);
        }
    }

    /// <summary>Does the next move made ahead, unless they were given up or one waits again.</summary>
    private void DoNextMove()
    {
        nextPosted = false;
        if ((pendingRow is null || !IsMapping) && movesAfter.TryDequeue(out Action? move))
        {
            pendingRow = null;
            move();
        }

        if (pendingRow is null)
        {
            PostNextMove();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Moves the caret to the row above or below. A caret outside the view goes no further than
    /// the row just outside it, so that the view moves by one row.
    /// </summary>
    /// <param name="step">-1 or 1.</param>
    /// <param name="extend">Whether the selection grows.</param>
    private void MoveByRow(int step, bool extend) =>
        MoveToRow(Math.Clamp(RowOfCaret() + step, -1, RowsPerPage), extend);

    /// <summary>Scrolls a page and puts the caret on the row of the view it was on, or just outside it.</summary>
    /// <param name="step">-1 or 1.</param>
    /// <param name="extend">Whether the selection grows.</param>
    private void MoveByPage(int step, bool extend)
    {
        int row = Math.Clamp(RowOfCaret(), -1, RowsPerPage);
        if (ScrollRows((long)step * RowsOfPage))
        {
            MoveToRow(row, extend);
        }
        else
        {
            MoveByRowsTo(Editor.Caret, extend);
        }
    }

    /// <summary>
    /// Puts the caret on a row at the x it is drawn at now, and scrolls to it. While a worker makes
    /// a map this needs, the move waits for it: the view scrolls to the row at once, and stays there.
    /// </summary>
    /// <param name="row">The row from the view's top; one the text does not have leaves the caret.</param>
    /// <param name="extend">Whether the selection grows.</param>
    private void MoveToRow(int row, bool extend)
    {
        if (RowFromTop(row) is not { } target)
        {
            MoveByRowsTo(Editor.Caret, extend);
            return;
        }

        pendingRow = (target.Start, CaretX(), extend);
        pendingScrollsAcross = true;
        if (!FinishPendingRow(scrollDown: true))
        {
            // The row is scrolled to at once, so that a scroll of the user's goes on from there.
            ScrollDownTo(target.Start);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Puts the caret on the row a move waits to put it on, if the maps it needs are there.</summary>
    /// <param name="scrollDown">Whether to scroll down or up to it; not so once it has waited, as that was done when it began to.</param>
    /// <returns>Whether it is done; false when it goes on waiting, or none waits.</returns>
    private bool FinishPendingRow(bool scrollDown)
    {
        if (pendingRow is not { } move || (move.X ?? CaretX()) is not { } x)
        {
            return false;
        }

        // The scroll across of a key before this one comes first, and waits for no other map.
        if (ensurePending)
        {
            ScrollAcrossToCaret();
        }

        pendingRow = move with { X = x };
        ViewRow row = ShownRows().Find(r => r.Start == move.Start) ?? ReadRow(move.Start);
        if (OffsetAt(row, x) is not { } to)
        {
            return false;
        }

        pendingRow = null;
        MoveByRowsTo(to, move.Extend, scrollDown, pendingScrollsAcross);
        return true;
    }

    /// <summary>Puts the caret where a move by rows leads and scrolls to it; the moves pressed after it stay to be done.</summary>
    /// <param name="offset">The caret stop.</param>
    /// <param name="extend">Whether the selection grows.</param>
    /// <param name="down">Whether to scroll down or up to it.</param>
    /// <param name="across">Whether to scroll across to it.</param>
    private void MoveByRowsTo(long offset, bool extend, bool down = true, bool across = true)
    {
        movingByRows = true;
        try
        {
            Editor.MoveTo(offset, extend);
        }
        finally
        {
            movingByRows = false;
        }

        if (down)
        {
            ScrollDownToCaret();
        }

        if (across)
        {
            ScrollAcrossToCaret();
        }
        else if (CaretX() is { } x)
        {
            ShowCaretsRow(x);
        }
    }

    /// <summary>Scrolls by rows.</summary>
    /// <param name="count">The rows, down when positive.</param>
    /// <returns>Whether the view moved.</returns>
    private bool ScrollRows(long count)
    {
        long before = TopOffset;
        if (count < 0)
        {
            SetTop(Back(TopOffset, -count));
        }
        else
        {
            long top = TopOffset;
            for (long i = 0; i < count && top < LastTop(); i++)
            {
                top = reader.NextLineStart(top);
            }

            SetTop(top);
        }

        return TopOffset != before;
    }

    /// <summary>The start of the line a number of lines before another.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="count">The lines; the text's first line when it has fewer before it.</param>
    /// <returns>The start.</returns>
    private long Back(long start, long count)
    {
        for (long i = 0; i < count && start > 0; i++)
        {
            start = reader.LineStart(reader.PreviousCaretStop(start));
        }

        return start;
    }

    /// <summary>The last top line: with it, the text's last line is the last row of the view.</summary>
    /// <returns>The line's start.</returns>
    private long LastTop() => lastTop ??= Back(reader.LineStart(reader.Document.Length), RowsPerPage - 1);

    /// <summary>The start of the line at or near a place that need not be between two characters.</summary>
    /// <param name="place">The place.</param>
    /// <returns>The line's start.</returns>
    private long LineStartNear(long place)
    {
        long offset = reader.CharacterStart(Math.Clamp(place, 0, reader.Document.Length));
        return reader.LineStart(Editor.OutOfCrLf(reader, offset));
    }

    /// <summary>Puts a line at the top, or the last top line when it comes before it.</summary>
    /// <param name="start">The line's start.</param>
    private void SetTop(long start)
    {
        long before = TopOffset;
        TopOffset = start;
        rows = null;
        rowsAfterEdit = false;
        PullBack();
        if (TopOffset != before)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Scrolls back when the view shows blank rows below the text while there is text above.</summary>
    private void PullBack()
    {
        if (TopOffset > 0 && ShownRows().Count < RowsPerPage)
        {
            TopOffset = LastTop();
            rows = null;
        }
    }

    /// <summary>Scrolls across; the rows of long lines whose stretch does not cover the view any more are read again.</summary>
    /// <param name="value">The new offset, in the range.</param>
    private void SetHorizontal(long value)
    {
        if (value != HorizontalOffset)
        {
            HorizontalOffset = value;
            if (rows is not null && rows.Exists(r => r.IsLong && !Covers(r)))
            {
                rows = null;
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Whether the stretch of a long line a row holds covers the view.</summary>
    /// <param name="row">The row.</param>
    /// <returns>True when nothing more of the line is shown.</returns>
    private bool Covers(ViewRow row) => !row.IsWaiting
        && (row.LayoutStart == row.Start || row.LayoutX <= HorizontalOffset)
        && (row.LayoutEnd == row.End || row.LayoutX + row.Layout.Width >= HorizontalOffset + textWidth);

    /// <summary>
    /// The largest horizontal offset: the caret after the widest line known is then the last pixel
    /// of the text's width. The widest line known is the widest of every line of a short text, of
    /// the rows shown and the caret's, of the long lines mapped, and of the file's longest line in
    /// characters times the average width.
    /// </summary>
    /// <returns>The offset; 0 when every line fits.</returns>
    private long LargestHorizontal()
    {
        bool measuredWhole = reader.Document.Length <= MeasureAllLimit;
        long width = Math.Max(CaretX() ?? 0, measuredWhole
            ? longest ??= LineWidths.Longest(reader, measurer)
            : (reader.Document.File?.LongestLine ?? 0) * measurer.AverageCharWidth);
        foreach (LongLine line in longLines.Values)
        {
            width = Math.Max(width, line.Width);
        }

        long widestShort = 0;
        foreach (ViewRow row in ShownRows().Append(CaretRow()))
        {
            if (row.IsLong)
            {
                width = Math.Max(width, LongRowWidth(row));
            }
            else
            {
                widestShort = Math.Max(widestShort, row.Layout.Width);
            }
        }

        // Only what was laid out is remembered: a long line's width is its map's, or a guess.
        if (!measuredWhole)
        {
            widestShort = widestSeen = Math.Max(widestSeen, widestShort);
        }

        return Math.Max(0, Math.Max(width, widestShort) - textWidth + 1);
    }

    /// <summary>The width of a long row's line: its last map's, or its characters times the average width until it has had one.</summary>
    /// <param name="row">The row.</param>
    /// <returns>Device pixels.</returns>
    private long LongRowWidth(ViewRow row)
    {
        if (longLines.TryGetValue(row.Start, out LongLine? line) && line.Width > 0)
        {
            return line.Width;
        }

        long units = reader.TryCountChars(row.Start, row.End, out long counted) ? counted : row.End - row.Start;
        return units * measurer.AverageCharWidth;
    }

    /// <summary>Takes on another height or another font.</summary>
    private void OnResized()
    {
        rows = null;
        rowsAfterEdit = false;
        lastTop = null;
        PullBack();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Takes on an edit: the lines shown keep their numbers, and the maps of long lines what still
    /// holds of them. The editor has the new text already, so the view goes on with it whatever of a
    /// held file cannot be read here (R-078): the next layout pass or key that needs it tells.
    /// </summary>
    /// <param name="sender">The editor.</param>
    /// <param name="e">What changed.</param>
    private void OnEditorChanged(object? sender, EditorChangedEventArgs e)
    {
        // An edit, or another place of the caret, takes the place of the moves that wait, and of
        // the scroll to where it was; not so the same text at other positions, as after a save.
        if (!movingByRows)
        {
            ForgetWaitingMoves();
            ensurePending &= e.Changes.HasFlag(EditorChanges.Document) && e.Edit is null or { RemovedLength: 0, InsertedLength: 0 };
        }

        rowsAfterEdit = e.Changes.HasFlag(EditorChanges.Document);
        if (rowsAfterEdit)
        {
            // What the text before left goes first, before any read, which can fail.
            DocumentReader before = reader;
            reader = new DocumentReader(Editor.Document);
            walker?.Reader = reader;
            if (!ReferenceEquals(before.Document.Added, reader.Document.Added))
            {
                widestSeen = 0;
            }

            rows = null;
            caretRow = null;
            caretX = null;
            lastTop = null;
            longest = null;
            clickedWord = null;
            if (e.Edit is not { } edit
                || ((edit.RemovedLength != 0 || edit.InsertedLength != 0) && !TryRead(() => UpdateLongLines(edit, before))))
            {
                ForgetLongLines();
            }

            TopOffset = TopAfter(e, before);
            TryRead(PullBack);
            if (e.Edit is null)
            {
                TryRead(ResumePendingMove);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The view's top in the text after a change: the line of the same number, or the one near the
    /// same place while the lines are not counted. When neither can be read it is the same place if
    /// the change left that a line's start, else the text's start.
    /// </summary>
    /// <param name="e">What changed.</param>
    /// <param name="before">The text before.</param>
    /// <returns>The start of a line of the text now.</returns>
    private long TopAfter(EditorChangedEventArgs e, DocumentReader before)
    {
        // While a large file was saved the view may have been scrolled: further down it moved by
        // as much as the line it showed as the save began; above that line, what was typed is
        // more likely below it.
        long near = e.ViewTop is { } moved && TopOffset >= moved.Before ? TopOffset + moved.After - moved.Before : TopOffset;
        bool stays = e.Edit is { } edit && (edit.Start > TopOffset || edit is { RemovedLength: 0, InsertedLength: 0 });
        long? top = null;
        TryRead(() => top = before.TryGetLineNumber(TopOffset, out long line) && reader.TryGetLineStart(line, out long start) ? start : null);
        if (top is null)
        {
            TryRead(() => top = LineStartNear(near));
        }

        return top ?? (stays ? TopOffset : 0);
    }

    /// <summary>Does what reads the text, which a held file can stop.</summary>
    /// <param name="read">What reads.</param>
    /// <returns>False when the file could not be read; any other error goes on.</returns>
    private static bool TryRead(Action read)
    {
        try
        {
            read();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Goes on with a move that waited for a map, and has those made after it done.</summary>
    private void ResumePendingMove()
    {
        if (pendingRow is not null)
        {
            FinishPendingRow(scrollDown: false);
        }
        else if (ensurePending)
        {
            ScrollAcrossToCaret();
        }

        if (pendingRow is null)
        {
            PostNextMove();
        }
    }

    /// <summary>
    /// Takes an edit on in the long lines met: one before a line moves its start, one after it
    /// nothing; one inside it keeps the places of its map before the edit, and its map is made
    /// again from there, unless the edit took or put a line break, which drops the line.
    /// </summary>
    /// <param name="edit">Where the text changed.</param>
    /// <param name="before">The text before the edit.</param>
    private void UpdateLongLines(TextEdit edit, DocumentReader before)
    {
        long delta = edit.InsertedLength - edit.RemovedLength;
        long editEnd = edit.Start + edit.RemovedLength;
        List<(long Start, LongLine Line)> kept = [];
        List<(long Start, LongLine Line)> remap = [];
        foreach ((long start, LongLine line) in longLines)
        {
            if (editEnd < start)
            {
                line.End += delta;
                kept.Add((start + delta, line));
                continue;
            }

            if (edit.Start > line.End)
            {
                kept.Add((start, line));
                continue;
            }

            // A line whose map an edit before this one asked for is still to be mapped.
            bool mapped = line.Map is not null || line.Building is not null;
            line.Building?.Cancel();
            line.Building = null;
            line.BlankFrom = line.BlankAt = null;
            stretches.Remove(line);
            bool reshaped = !before.TryCountLineBreaks(edit.Start, editEnd, out long removed) || removed != 0
                || !reader.TryCountLineBreaks(edit.Start, edit.Start + edit.InsertedLength, out long inserted) || inserted != 0
                || (edit.RemovedLength > 0 && edit.Start == start && editEnd == line.End);
            if (reshaped || line.End + delta - start <= LongLinePositions)
            {
                continue;
            }

            line.End += delta;
            line.Kept = LongLineMap.Before(line.Kept, edit.Start - start, EditMargin);
            line.Map = null;
            kept.Add((start, line));
            if (mapped)
            {
                remap.Add((start, line));
            }
        }

        longLines.Clear();
        foreach ((long start, LongLine line) in kept)
        {
            longLines[start] = line;
        }

        foreach ((long start, LongLine line) in remap)
        {
            MapLine(start, line);
        }
    }

    /// <summary>Forgets every long line, and stops the making of their maps: the text or the font is another.</summary>
    private void ForgetLongLines()
    {
        foreach (LongLine line in longLines.Values)
        {
            line.Building?.Cancel();
        }

        longLines.Clear();
        stretches.Clear();
    }

    /// <summary>The rows shown, read when they are not.</summary>
    /// <returns>At least one row.</returns>
    private List<ViewRow> ShownRows()
    {
        if (rows is null)
        {
            shapingLeft = ShapeRowsLimit;
            try
            {
                List<ViewRow> read = [ReadRow(TopOffset)];
                while (read.Count < RowsPerPage && read[^1].Next > read[^1].End)
                {
                    read.Add(ReadRow(read[^1].Next));
                }

                rows = read;
            }
            finally
            {
                shapingLeft = null;
            }

            KeepStretches();
        }

        return rows;
    }

    /// <summary>
    /// Keeps the stretches of the long lines shown, and lets go of those scrolled away, and of
    /// their maps being made, so that the workers come to those shown. A line that had a map keeps
    /// the one being made after an edit, for the horizontal bar.
    /// </summary>
    private void KeepStretches()
    {
        HashSet<long> starts = [.. rows!.Select(r => r.Start)];
        foreach ((long start, LongLine line) in longLines)
        {
            if (line.Building is not null && line.Width == 0 && !starts.Contains(start) && pendingRow?.Start != start && !HoldsCaret(start, line))
            {
                line.Building.Cancel();
                line.Building = null;
                line.BlankFrom = line.BlankAt = null;
            }
        }

        Dictionary<LongLine, Stretch> shown = [];
        foreach (ViewRow row in rows!)
        {
            if (row is { IsLong: true, IsWaiting: false } && longLines.TryGetValue(row.Start, out LongLine? line))
            {
                shown[line] = new Stretch(
                    new LinePlace(row.LayoutStart - row.Start, row.LayoutIndex, row.LayoutX), row.LayoutEnd - row.Start, row.Layout);
            }
        }

        stretches = shown;
    }

    /// <summary>A row by its place from the view's top.</summary>
    /// <param name="row">From -1, the row above the view, to <see cref="RowsPerPage"/>, the one below it.</param>
    /// <returns>The row; null when the text has none there.</returns>
    private ViewRow? RowFromTop(int row)
    {
        List<ViewRow> shown = ShownRows();
        if (row < 0)
        {
            return TopOffset > 0 ? ReadRow(Back(TopOffset, 1)) : null;
        }

        if (row < shown.Count)
        {
            return shown[row];
        }

        ViewRow last = shown[^1];
        return row == shown.Count && last.Next > last.End ? ReadRow(last.Next) : null;
    }

    /// <summary>Where the caret's line is from the view's top.</summary>
    /// <returns>Its row, as <see cref="RowOf"/> gives it.</returns>
    private int RowOfCaret() => RowOf(CaretRow().Start);

    /// <summary>Where a line is from the view's top.</summary>
    /// <param name="start">The line's start.</param>
    /// <returns>Its row; -1 just above the view and -2 further up; <see cref="RowsPerPage"/> just below it and one more further down.</returns>
    private int RowOf(long start)
    {
        if (start < TopOffset)
        {
            return start == Back(TopOffset, 1) ? -1 : -2;
        }

        List<ViewRow> shown = ShownRows();
        int row = shown.FindIndex(r => r.Start == start);
        return row >= 0 ? row : start == shown[^1].Next ? shown.Count : shown.Count + 1;
    }

    /// <summary>The caret's line, whether or not it is shown.</summary>
    /// <returns>Its row.</returns>
    private ViewRow CaretRow()
    {
        long caret = Editor.Caret;
        if (caretRow is not { } known || known.Caret != caret)
        {
            ViewRow? shown = ShownRows().Find(r => r.Start <= caret && caret <= r.End);
            known = (caret, shown ?? ReadRow(LineStartOf(caret)));
            caretRow = known;
        }

        return known.Row;
    }

    /// <summary>The caret's x from its line's start.</summary>
    /// <returns>Device pixels; null while the map of its long line is being made.</returns>
    private long? CaretX()
    {
        long caret = Editor.Caret;
        if (caretX is not { } known || known.Caret != caret)
        {
            known = (caret, XOf(CaretRow(), caret));
            caretX = known;
        }

        return known.X;
    }

    /// <summary>Where the caret stands before a position of a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="offset">A caret stop on it.</param>
    /// <returns>The x from the line's start; null while the map of its long line is being made.</returns>
    private long? XOf(ViewRow row, long offset)
    {
        if (!row.IsLong)
        {
            return row.Layout.XOf(IndexOf(row, offset));
        }

        // Before a character the caret is at its leading edge, which is right of a word written
        // from right to left, and at the line's end at the trailing edge of the last one: the
        // layout that holds that character tells, not where its run begins or ends.
        bool atEnd = offset == row.End;
        if (!row.IsWaiting && offset >= row.LayoutStart && (offset < row.LayoutEnd || (atEnd && row.LayoutEnd == row.End && row.LayoutStart < row.End)))
        {
            return row.LayoutX + row.Layout.XOf(CharsBetween(row.LayoutStart, offset));
        }

        if (Find(row.Start, WalkTo.Offset, atEnd ? reader.PreviousCaretStop(offset) : offset) is not { } found)
        {
            return null;
        }

        RowLayout run = LayOut(found.At, found.Next);
        return found.At.X + run.XOf(Math.Min(run.Text.Length, CharsBetween(found.At.Offset, offset)));
    }

    /// <summary>What of the selection a row shows.</summary>
    /// <param name="row">The row.</param>
    /// <returns>Its left and right edges from the line's start; null when the row's layout holds no selected character.</returns>
    private (long Left, long Right)? SelectionOn(ViewRow row)
    {
        long from = Math.Max(Editor.SelectionStart, row.LayoutStart);
        long to = Math.Min(Editor.SelectionEnd, row.LayoutEnd);
        if (from >= to || row.IsWaiting)
        {
            return null;
        }

        int first = row.IsLong ? CharsBetween(row.LayoutStart, from) : IndexOf(row, from);
        int last = row.IsLong ? CharsBetween(row.LayoutStart, to) : IndexOf(row, to);
        if (first >= last)
        {
            return null;
        }

        (int left, int right) = row.Layout.ExtentOf(first, last);
        return (row.LayoutX + left, row.LayoutX + right);
    }

    /// <summary>The place in a short row's text of a document position.</summary>
    /// <param name="row">The row.</param>
    /// <param name="offset">A position on it.</param>
    /// <returns>The code unit; the end of what is laid out for a position past it.</returns>
    private int IndexOf(ViewRow row, long offset)
    {
        int length = row.Layout.Text.Length;

        // A code unit takes at most 3 positions, so a place far past the layout is not counted.
        return offset - row.Start > 3L * length ? length : (int)Math.Min(length, reader.CountChars(row.Start, offset));
    }

    /// <summary>The code units between two positions of a stretch laid out.</summary>
    /// <param name="from">The first.</param>
    /// <param name="to">The second, at most a stretch further.</param>
    /// <returns>The code units.</returns>
    private int CharsBetween(long from, long to) => (int)reader.CountChars(from, to);

    /// <summary>The document position of the caret stop nearest an x on a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="x">The x from the line's start.</param>
    /// <returns>The position; null while the map of its long line is being made.</returns>
    private long? OffsetAt(ViewRow row, long x)
    {
        if (!row.IsLong)
        {
            return PositionAfter(row.Start, row.Layout.IndexAt(x));
        }

        if (!row.IsWaiting
            && (x >= row.LayoutX || row.LayoutStart == row.Start)
            && (x < row.LayoutX + row.Layout.Width || row.LayoutEnd == row.End))
        {
            return PositionAfter(row.LayoutStart, row.Layout.IndexAt(x - row.LayoutX));
        }

        if (Find(row.Start, WalkTo.X, x) is not { } found)
        {
            return null;
        }

        return PositionAfter(found.At.Offset, LayOut(found.At, found.Next).IndexAt(x - found.At.X));
    }

    /// <summary>The position after some code units.</summary>
    /// <param name="from">Where they start.</param>
    /// <param name="units">The code units, which end on a caret stop.</param>
    /// <returns>The position.</returns>
    private long PositionAfter(long from, int units)
    {
        if (units == 0)
        {
            return from;
        }

        reader.ReadChars(from, new char[units], out long end);
        return end;
    }

    /// <summary>The start of the line that holds a position: from a long line met, from the index, or by reading back.</summary>
    /// <param name="offset">The position.</param>
    /// <returns>The line's start.</returns>
    private long LineStartOf(long offset)
    {
        foreach ((long start, LongLine line) in longLines)
        {
            if (start <= offset && offset <= line.End)
            {
                return start;
            }
        }

        return reader.TryGetLineNumber(offset, out long number) && reader.TryGetLineStart(number, out long known)
            ? known
            : reader.LineStart(offset);
    }

    /// <summary>
    /// The end of the line that starts at a position. A long line is looked for no further than
    /// it takes to know it is long; its end then comes from the index, or from one read along it,
    /// and is kept.
    /// </summary>
    /// <param name="start">The line's start.</param>
    /// <returns>The line's end.</returns>
    private long LineEndOf(long start)
    {
        if (longLines.TryGetValue(start, out LongLine? met))
        {
            return met.End;
        }

        long limit = start + LongLinePositions + 1;
        long end = reader.LineEnd(start, limit);
        if (end == limit && end < reader.Document.Length)
        {
            end = reader.TryGetLineNumber(start, out long number) && reader.TryGetLineStart(number + 1, out long next)
                ? reader.PreviousCaretStop(next)
                : reader.LineEnd(start);
        }

        if (end - start > LongLinePositions)
        {
            longLines[start] = new LongLine(end);
        }

        return end;
    }

    /// <summary>Reads a line and lays it out, or takes the layout of the same text; of a long line, the stretch around the view.</summary>
    /// <param name="start">The line's start.</param>
    /// <returns>The row.</returns>
    private ViewRow ReadRow(long start)
    {
        long end = LineEndOf(start);
        long next = end < reader.Document.Length ? reader.NextLineStart(end) : end;
        if (end - start > LongLinePositions)
        {
            return LongRow(start, end, next);
        }

        char[] chars = new char[(int)(end - start)];
        int n = reader.ReadChars(start, end, chars, out _);
        return new ViewRow(start, end, next, LayOut(new string(chars, 0, n)));
    }

    /// <summary>The row of a long line: the stretch from a page left of the view to a page right of it.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="end">Its end.</param>
    /// <param name="next">The next line's start.</param>
    /// <returns>The row; empty and waiting while the line's map is being made.</returns>
    private ViewRow LongRow(long start, long end, long next)
    {
        if (stretches.TryGetValue(longLines[start], out Stretch? kept))
        {
            ViewRow again = new(start, end, next, kept.Layout)
            {
                IsLong = true,
                LayoutStart = start + kept.From.Offset,
                LayoutEnd = start + kept.End,
                LayoutIndex = kept.From.Index,
                LayoutX = kept.From.X,
            };
            if (Covers(again))
            {
                return again;
            }
        }

        // The line's start is known without a walk, and one that had all it may shape and left
        // this row blank would again, until the map or other places come. One that had only what
        // other rows left goes on from there when the user scrolls, not at every key.
        LongLine line = longLines[start];
        bool allowed = ShapingAllowed(start, line) >= ShapeHereLimit;
        long target = Math.Max(0, HorizontalOffset - textWidth);
        bool skipped = line.Building is not null && (target >= line.BlankFrom || (rowsAfterEdit && target >= line.BlankAt));
        LinePlace? first = target == 0 ? new LinePlace(start, 0, 0) : skipped ? null : Find(start, WalkTo.X, target)?.At;
        if (first is not { } left)
        {
            if (!skipped)
            {
                line.BlankFrom = allowed ? Math.Min(line.BlankFrom ?? target, target) : line.BlankFrom;
                line.BlankAt = Math.Min(line.BlankAt ?? target, target);
            }

            return new ViewRow(start, end, next, LayOut(string.Empty)) { IsLong = true, IsWaiting = true, LayoutEnd = start };
        }

        List<LinePlace> passed = [];
        Walker.Walk(left, end, WalkTo.X, HorizontalOffset + (2L * textWidth), out LinePlace right, passed.Add);
        Keep(start, line, passed, right);
        return new ViewRow(start, end, next, LayOut(left, right))
        {
            IsLong = true,
            LayoutStart = left.Offset,
            LayoutEnd = right.Offset,
            LayoutIndex = left.Index,
            LayoutX = left.X,
        };
    }

    /// <summary>Lays out a stretch of a long line between two places a walk gave.</summary>
    /// <param name="from">Its start.</param>
    /// <param name="to">Its end.</param>
    /// <returns>The layout, its origin at <paramref name="from"/>.</returns>
    private RowLayout LayOut(LinePlace from, LinePlace to)
    {
        char[] chars = new char[to.Index - from.Index];
        int n = reader.ReadChars(from.Offset, to.Offset, chars, out _);
        return new RowLayout(new string(chars, 0, n), measurer, from.X, cappedRuns: true);
    }

    /// <summary>
    /// Finds a position or an x on a long line met: by a walk from the nearest place its map
    /// keeps. Without a whole map the walk goes two chunks at most and keeps the places it passes,
    /// which make the map when it comes to the line's end; further on, the map is made, here or on
    /// a worker.
    /// </summary>
    /// <param name="start">The line's start.</param>
    /// <param name="to">What is looked for.</param>
    /// <param name="target">The position or the x.</param>
    /// <param name="shaping">The code units it may shape at least, whatever the rows being read have left.</param>
    /// <returns>The last place at or before it and the next; null while a worker makes the map.</returns>
    private (LinePlace At, LinePlace Next)? Find(long start, WalkTo to, long target, int shaping = 0)
    {
        LongLine line = longLines[start];
        IReadOnlyList<LinePlace> places = line.Kept;
        LinePlace from = Absolute(start, to == WalkTo.X
            ? (line.Map?.AtOrBeforeX(target) ?? places.Last(p => p.X <= target || p.Offset == 0))
            : LongLineMap.AtOrBefore(places, target - start));
        if (line.Map is not null)
        {
            LinePlace mapped = Walker.Walk(from, line.End, to, target, out LinePlace after);
            return (mapped, after);
        }

        int most = Math.Max(ShapingAllowed(start, line), shaping);
        long giveUpAt = from.Offset + (2L * LineMeasurer.ChunkPositions);
        List<LinePlace> passed = [];
        bool found = Walker.TryWalk(from, line.End, to, target, giveUpAt, most, out LinePlace at, out LinePlace next, passed.Add);
        TakeShaping(start, line);
        if (!found)
        {
            passed.Add(at);

            // It gave up for the text it had to shape: the rest is a worker's.
            line.IsSlow |= at.Offset < giveUpAt && Walker.ComplexWalked >= ShapeHereLimit;
        }

        Keep(start, line, passed, found ? next : at);
        if (found)
        {
            return (at, next);
        }

        // The walk for the map can give up past the place looked for: then it is found from the
        // last place kept before it, a chunk away at most.
        LinePlace before = line.Kept[^1];
        return MapLine(start, line) || (line.Kept[^1].Offset > before.Offset
            && (to == WalkTo.X ? line.Kept[^1].X > target : line.Kept[^1].Offset > target - start))
            ? Find(start, to, target, LineMeasurer.ChunkComplexUnits) : null;
    }

    /// <summary>Keeps the places a walk along a long line without a map passed, and makes the map of them when it came to the line's end.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="line">The line.</param>
    /// <param name="passed">The places, the one the walk began at first: one kept, or one found by a walk from the last kept.</param>
    /// <param name="reached">Where the walk came.</param>
    private static void Keep(long start, LongLine line, List<LinePlace> passed, LinePlace reached)
    {
        if (line.Map is not null)
        {
            return;
        }

        long last = line.Kept[^1].Offset;
        LinePlace[] beyond = [.. passed.Select(p => p with { Offset = p.Offset - start }).Where(p => p.Offset > last)];
        if (beyond.Length > 0)
        {
            line.Kept = [.. line.Kept, .. beyond];
            line.BlankFrom = line.BlankAt = null;
        }

        // A map a worker is making is left to come: what waits goes on when it does.
        if (reached.Offset >= line.End && line.Building is null)
        {
            Mapped(line, LongLineMap.Of(line.Kept, reached with { Offset = reached.Offset - start }));
        }
    }

    /// <summary>
    /// Makes the map of a long line: here for a line of up to <see cref="MapHereLimit"/> that takes
    /// no more shaping than <see cref="ShapeHereLimit"/>, or without <see cref="Post"/>; else on a
    /// worker, from where the walk here came.
    /// </summary>
    /// <param name="start">The line's start.</param>
    /// <param name="line">The line.</param>
    /// <returns>Whether the map is made; false while a worker makes it.</returns>
    private bool MapLine(long start, LongLine line)
    {
        if (line.Map is not null)
        {
            return true;
        }

        if (Post is null)
        {
            Mapped(line, LongLineMap.Build(Walker, start, line.End, line.Kept, default));
            return true;
        }

        if (line.Building is not null || line.Failed)
        {
            return false;
        }

        int most = ShapingAllowed(start, line);
        if (!line.IsSlow && line.End - start <= MapHereLimit)
        {
            LongLineMap? map = LongLineMap.TryBuild(Walker, start, line.End, line.Kept, most, out IReadOnlyList<LinePlace> places, default);
            TakeShaping(start, line);
            if (map is not null)
            {
                Mapped(line, map);
                return true;
            }

            line.Kept = places;
            line.IsSlow = Walker.ComplexWalked >= ShapeHereLimit;
        }

        StartMapping(start, line);
        return false;
    }

    /// <summary>How many code units a walk along a line may shape here now.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="line">The line.</param>
    /// <returns>At most <see cref="ShapeHereLimit"/>, all of it for the caret's line; 0 or less when the rows being read have used up theirs; no limit without <see cref="Post"/>.</returns>
    private int ShapingAllowed(long start, LongLine line) => Post is null ? int.MaxValue
        : HoldsCaret(start, line) ? ShapeHereLimit
        : Math.Min(shapingLeft ?? ShapeHereLimit, ShapeHereLimit);

    /// <summary>Takes what the last walk shaped from what the rows being read share, but for the caret's line, which has its own.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="line">The line walked.</param>
    private void TakeShaping(long start, LongLine line)
    {
        if (!HoldsCaret(start, line))
        {
            shapingLeft -= Walker.ComplexWalked;
        }
    }

    /// <summary>Whether the caret is on a long line.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="line">The line.</param>
    /// <returns>True from its start to its end.</returns>
    private bool HoldsCaret(long start, LongLine line) => start <= Editor.Caret && Editor.Caret <= line.End;

    /// <summary>Takes a long line's map on.</summary>
    /// <param name="line">The line.</param>
    /// <param name="map">Its map, up to date.</param>
    private static void Mapped(LongLine line, LongLineMap map)
    {
        line.Map = map;
        line.BlankFrom = line.BlankAt = null;
        line.Kept = map.Checkpoints;
        line.Width = map.End.X;
    }

    /// <summary>Starts making the map of a long line on a worker, over the text as it is, in a measurer of the font made there.</summary>
    /// <param name="start">The line's start.</param>
    /// <param name="line">The line.</param>
    private void StartMapping(long start, LongLine line)
    {
        CancellationTokenSource cancel = new();
        line.Building = cancel;
        TextDocument document = Editor.Document;
        Func<ITextMeasurer> font = measurer.ForOtherThreads();
        ITextMeasurer madeFor = measurer;
        (long end, IReadOnlyList<LinePlace> kept) = (line.End, line.Kept);
        Action<Action> post = Post!;
        _ = Task.Factory.StartNew(() =>
        {
            if (cancel.IsCancellationRequested)
            {
                return;
            }

            LongLineMap? map = null;
            ITextMeasurer? worker = null;
            try
            {
                worker = font();
                map = LongLineMap.Build(new DocumentReader(document), worker, start, end, kept, cancel.Token);
            }
            catch (OperationCanceledException)
            {
                // The map is given up, but what the worker measured holds for the font: the walks
                // here and the workers started once it is taken on do not measure it again. The
                // one an edit starts at once, as it cancels this one, begins without it.
                if (worker is not null)
                {
                    post(() => TakeWidthsOf(madeFor, worker));
                }

                return;
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException or UnauthorizedAccessException)
            {
                // The file could not be read: the line stays without a map.
            }

            post(() => OnMapped(line, cancel, madeFor, worker, map));
        }, CancellationToken.None, TaskCreationOptions.DenyChildAttach, Mappers);
    }

    /// <summary>
    /// Takes on the widths of the characters a worker measured, unless the font changed since it
    /// started: measuring a character for the first time takes WPF as long as shaping some 30, and
    /// what the worker measured is not measured again for the rows and the walks here.
    /// </summary>
    /// <param name="madeFor">The font the worker's measurer was made of.</param>
    /// <param name="worker">That measurer, done with; null when the worker made none.</param>
    private void TakeWidthsOf(ITextMeasurer madeFor, ITextMeasurer? worker)
    {
        if (worker is not null && ReferenceEquals(madeFor, measurer))
        {
            measurer.TakeWidths(worker);
        }
    }

    /// <summary>
    /// Takes on a map a worker made, unless the line or the font changed since it started, and
    /// the widths of the characters the worker measured, unless the font changed.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="cancel">What stops that making, by which it is known.</param>
    /// <param name="madeFor">The font it was made in.</param>
    /// <param name="worker">The measurer the worker made of that font, done with; null when it made none.</param>
    /// <param name="map">The map; null when the text could not be read.</param>
    private void OnMapped(LongLine line, CancellationTokenSource cancel, ITextMeasurer madeFor, ITextMeasurer? worker, LongLineMap? map)
    {
        TakeWidthsOf(madeFor, worker);
        if (!ReferenceEquals(line.Building, cancel))
        {
            return;
        }

        line.Building = null;
        cancel.Dispose();
        if (map is null)
        {
            line.Failed = true;
        }
        else if (ReferenceEquals(madeFor, measurer) && longLines.ContainsValue(line))
        {
            Mapped(line, map);
        }

        // Only the line's own row waited for this map: what is on the screen stays as it is, and a
        // map made again after an edit changes nothing but the bar.
        int waiting = rows?.FindIndex(r => r.IsWaiting && longLines.GetValueOrDefault(r.Start) == line) ?? -1;
        if (waiting >= 0)
        {
            rows![waiting] = ReadRow(rows[waiting].Start);
            KeepStretches();
        }

        if (caretRow is { Row.IsWaiting: true })
        {
            caretRow = null;
        }

        if (caretX is { X: null })
        {
            caretX = null;
        }

        ResumePendingMove();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lays a text out, or gives the layout kept of the same text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The layout.</returns>
    private RowLayout LayOut(string text)
    {
        if (!layouts.TryGetValue(text, out RowLayout? layout))
        {
            if (layoutChars > KeptChars)
            {
                layouts.Clear();
                layoutChars = 0;
            }

            layout = new RowLayout(text, measurer);
            layouts.Add(text, layout);
            layoutChars += text.Length + 1;
        }

        return layout;
    }


    /// <summary>What a row of a long line has laid out, with places from the line's start.</summary>
    /// <param name="From">Where the layout begins.</param>
    /// <param name="End">The position after it.</param>
    /// <param name="Layout">The layout.</param>
    private sealed record Stretch(LinePlace From, long End, RowLayout Layout);

    /// <summary>A long line met: its end, and its map as far as it is known.</summary>
    /// <param name="end">The line's end.</param>
    private sealed class LongLine(long end)
    {
        /// <summary>The line's end, before its break.</summary>
        public long End { get; set; } = end;

        /// <summary>The whole map, up to date; null until it is made, and after an edit inside the line until it is made again.</summary>
        public LongLineMap? Map { get; set; }

        /// <summary>The places known to hold, from the line's start: the map's, or those an edit left; at least the line's start.</summary>
        public IReadOnlyList<LinePlace> Kept { get; set; } = [new LinePlace(0, 0, 0)];

        /// <summary>The line's width when it was last mapped, kept after an edit until it is mapped again; 0 before its first map.</summary>
        public long Width { get; set; }

        /// <summary>Whether the line holds more to shape than the UI thread takes on, so that a worker makes its maps.</summary>
        public bool IsSlow { get; set; }

        /// <summary>Stops the making of its map on a worker; null when none is under way.</summary>
        public CancellationTokenSource? Building { get; set; }

        /// <summary>The least x a row was left blank for, by a walk that had all it may shape, since places were last kept; null when none was.</summary>
        public long? BlankFrom { get; set; }

        /// <summary>The least x a row was left blank for by any walk, likewise.</summary>
        public long? BlankAt { get; set; }

        /// <summary>Whether a worker could not read the line, so that its map is not asked for again.</summary>
        public bool Failed { get; set; }
    }
}
