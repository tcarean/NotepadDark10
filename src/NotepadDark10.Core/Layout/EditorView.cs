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
/// (docs/notepad-reference.md, "Moving and scrolling the view").
/// </summary>
public sealed class EditorView
{
    /// <summary>How many characters of a line are laid out; stage 06 of the plan draws the rest.</summary>
    internal const int MaxRowChars = 4096;

    /// <summary>The longest text whose every line is measured for the horizontal scroll bar, in positions.</summary>
    private const long MeasureAllLimit = 1L << 20;

    /// <summary>The characters the layouts kept for other rows than those shown may hold together.</summary>
    private const int KeptChars = 256 * 1024;

    /// <summary>The layouts made in this font, by their text, so that an edit lays out only the rows it changes.</summary>
    private readonly Dictionary<string, RowLayout> layouts = new(StringComparer.Ordinal);

    /// <summary>The characters <see cref="layouts"/> holds.</summary>
    private int layoutChars;

    /// <summary>The font.</summary>
    private ITextMeasurer measurer;

    /// <summary>Reads the text shown; made anew when it changes.</summary>
    private DocumentReader reader;

    /// <summary>The rows shown; null until they are asked for.</summary>
    private List<ViewRow>? rows;

    /// <summary>The caret's line, for the caret it was read for; null until it is asked for.</summary>
    private (long Caret, ViewRow Row)? caretRow;

    /// <summary>The last top the text can be scrolled to; null until it is asked for.</summary>
    private long? lastTop;

    /// <summary>The width of the longest line as far as it is measured; null until it is asked for.</summary>
    private long? longest;

    /// <summary>The widest row laid out so far in a text too long to measure whole.</summary>
    private long widestSeen;

    /// <summary>The width of the text between the margins.</summary>
    private int textWidth = 1;

    /// <summary>The view's height.</summary>
    private int height = 1;

    /// <summary>The margin left of the text.</summary>
    private int leftMargin;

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
            OnResized();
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

    /// <summary>Where the caret is drawn, one pixel wide; null when it is outside the view.</summary>
    public PixelRect? CaretRectangle
    {
        get
        {
            int row = RowOfCaret();
            long x = CaretX() - HorizontalOffset;
            return row >= 0 && row < ShownRows().Count && x >= 0 && x <= textWidth
                ? new PixelRect(leftMargin + (int)x, row * measurer.LineHeight, 1, measurer.LineHeight)
                : null;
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

    /// <summary>The horizontal scroll bar, in device pixels: the longest line and a pixel for the caret after it.</summary>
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
    /// <returns>The document position.</returns>
    public long HitTest(int x, int y)
    {
        int row = (int)Math.Clamp(Math.Floor((double)y / measurer.LineHeight), -1, RowsPerPage);
        ViewRow hit = RowFromTop(row) ?? (row < 0 ? ShownRows()[0] : ShownRows()[^1]);
        return OffsetAt(hit, (long)x - leftMargin + HorizontalOffset);
    }

    /// <summary>Moves the caret a row up, at the x it is drawn at: Up.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveUp(bool extend) => MoveByRow(-1, extend);

    /// <summary>Moves the caret a row down, at the x it is drawn at: Down.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveDown(bool extend) => MoveByRow(1, extend);

    /// <summary>Scrolls a page up and takes the caret along: Page Up.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void PageUp(bool extend) => MoveByPage(-1, extend);

    /// <summary>Scrolls a page down and takes the caret along: Page Down.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void PageDown(bool extend) => MoveByPage(1, extend);

    /// <summary>Moves the caret to a point and scrolls to it: a click, or with <paramref name="extend"/> a drag or Shift and a click.</summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    /// <param name="extend">Whether the selection grows to it.</param>
    public void MoveToPoint(int x, int y, bool extend)
    {
        Editor.MoveTo(HitTest(x, y), extend);
        EnsureCaretVisible();
    }

    /// <summary>Selects the word at a point and the spaces after it: a double click.</summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    public void SelectWordAtPoint(int x, int y)
    {
        Editor.SelectWordAt(HitTest(x, y));
        clickedWord = (Editor.SelectionStart, Editor.SelectionEnd);
        EnsureCaretVisible();
    }

    /// <summary>
    /// Extends the selection by whole words to a point: a drag that began with a double click. It
    /// does nothing once the text has changed since the click, as the word is no longer there.
    /// </summary>
    /// <param name="x">The point's x in device pixels.</param>
    /// <param name="y">Its y.</param>
    public void ExtendWordsToPoint(int x, int y)
    {
        if (clickedWord is { } word)
        {
            Editor.SelectWordsTo(word.Start, word.End, HitTest(x, y));
            EnsureCaretVisible();
        }
    }

    /// <summary>Scrolls by lines; the caret stays where it is in the text, as with every scroll.</summary>
    /// <param name="lines">The lines, down when positive.</param>
    public void ScrollLines(long lines) => ScrollRows(lines);

    /// <summary>Scrolls by pages, each a row less than the view shows.</summary>
    /// <param name="pages">The pages, down when positive.</param>
    public void ScrollPages(int pages) => ScrollRows((long)pages * RowsOfPage);

    /// <summary>Scrolls to a value of <see cref="Vertical"/>.</summary>
    /// <param name="value">The value; one outside the range goes to its end.</param>
    public void ScrollTo(long value)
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
    public void ScrollAcrossTo(long value) => SetHorizontal(Math.Clamp(value, 0, Horizontal.LargestValue));

    /// <summary>What Ctrl+Page Down does in Notepad: scrolls a page less an average character to the right; the caret stays.</summary>
    public void ScrollAcrossByCtrlPageDown() => ScrollAcrossTo(HorizontalOffset + textWidth - measurer.AverageCharWidth);

    /// <summary>What Ctrl+Page Up does in Notepad, odd as it is: scrolls to the right end; the caret stays.</summary>
    public void ScrollAcrossByCtrlPageUp() => ScrollAcrossTo(long.MaxValue);

    /// <summary>
    /// Scrolls until the caret is in the view: by as few rows as it takes, and across by what it
    /// is outside and a third of the width, in whole average characters.
    /// </summary>
    public void EnsureCaretVisible()
    {
        ViewRow row = CaretRow();
        if (row.Start < TopOffset)
        {
            SetTop(row.Start);
        }
        else if (RowOfCaret() >= RowsPerPage)
        {
            SetTop(Back(row.Start, RowsPerPage - 1));
        }

        long x = CaretX();
        if (x < HorizontalOffset)
        {
            SetHorizontal(Math.Max(0, HorizontalOffset - Jump(HorizontalOffset - x)));
        }
        else if (x > HorizontalOffset + textWidth)
        {
            SetHorizontal(Math.Min(LargestHorizontal(), HorizontalOffset + Jump(x - HorizontalOffset - textWidth)));
        }

        long Jump(long outside) => ((3 * outside) + textWidth) / (3 * measurer.AverageCharWidth) * measurer.AverageCharWidth;
    }

    /// <summary>The rows Page Up, Page Down and a click beside the thumb scroll by.</summary>
    private int RowsOfPage => Math.Max(1, RowsPerPage - 1);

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
            Editor.MoveTo(Editor.Caret, extend);
            EnsureCaretVisible();
        }
    }

    /// <summary>Puts the caret on a row at the x it is drawn at now, and scrolls to it.</summary>
    /// <param name="row">The row from the view's top; one the text does not have leaves the caret.</param>
    /// <param name="extend">Whether the selection grows.</param>
    private void MoveToRow(int row, bool extend)
    {
        Editor.MoveTo(RowFromTop(row) is { } to ? OffsetAt(to, CaretX()) : Editor.Caret, extend);
        EnsureCaretVisible();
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

    /// <summary>Scrolls across.</summary>
    /// <param name="value">The new offset, in the range.</param>
    private void SetHorizontal(long value)
    {
        if (value != HorizontalOffset)
        {
            HorizontalOffset = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The largest horizontal offset: the caret after the longest line is then the last pixel of the text's width.</summary>
    /// <returns>The offset; 0 when every line fits.</returns>
    private long LargestHorizontal()
    {
        longest ??= reader.Document.Length <= MeasureAllLimit
            ? LineWidths.Longest(reader, measurer, MaxRowChars)
            : 0;
        long width = Math.Max(longest.Value, CaretRow().Layout.Width);
        foreach (ViewRow row in ShownRows())
        {
            width = Math.Max(width, row.Layout.Width);
        }

        if (reader.Document.Length > MeasureAllLimit)
        {
            width = widestSeen = Math.Max(widestSeen, width);
        }

        return Math.Max(0, width - textWidth + 1);
    }

    /// <summary>Takes on another height or another font.</summary>
    private void OnResized()
    {
        rows = null;
        lastTop = null;
        PullBack();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Takes on an edit: the lines shown keep their numbers.</summary>
    /// <param name="sender">The editor.</param>
    /// <param name="e">What changed.</param>
    private void OnEditorChanged(object? sender, EditorChangedEventArgs e)
    {
        if (e.Changes.HasFlag(EditorChanges.Document))
        {
            bool known = reader.TryGetLineNumber(TopOffset, out long line);
            if (!ReferenceEquals(reader.Document.Added, Editor.Document.Added))
            {
                widestSeen = 0;
            }

            reader = new DocumentReader(Editor.Document);
            rows = null;
            caretRow = null;
            lastTop = null;
            longest = null;
            clickedWord = null;
            TopOffset = known && reader.TryGetLineStart(line, out long start) ? start : LineStartNear(TopOffset);
            PullBack();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The rows shown, read when they are not.</summary>
    /// <returns>At least one row.</returns>
    private List<ViewRow> ShownRows()
    {
        if (rows is null)
        {
            rows = [ReadRow(TopOffset)];
            while (rows.Count < RowsPerPage && rows[^1].Next > rows[^1].End)
            {
                rows.Add(ReadRow(rows[^1].Next));
            }
        }

        return rows;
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
    /// <returns>Its row; -1 just above the view and -2 further up; <see cref="RowsPerPage"/> just below it and one more further down.</returns>
    private int RowOfCaret()
    {
        long start = CaretRow().Start;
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
            known = (caret, shown ?? ReadRow(reader.LineStart(caret)));
            caretRow = known;
        }

        return known.Row;
    }

    /// <summary>The caret's x from its row's origin.</summary>
    /// <returns>Device pixels.</returns>
    private long CaretX()
    {
        ViewRow row = CaretRow();
        return row.Layout.XOf(IndexOf(row, Editor.Caret));
    }

    /// <summary>What of the selection a row shows.</summary>
    /// <param name="row">The row.</param>
    /// <returns>Its left and right edges from the row's origin; null when the row holds no selected character.</returns>
    private (int Left, int Right)? SelectionOn(ViewRow row)
    {
        long from = Math.Max(Editor.SelectionStart, row.Start);
        long to = Math.Min(Editor.SelectionEnd, row.End);
        if (from >= to)
        {
            return null;
        }

        int first = IndexOf(row, from);
        int last = IndexOf(row, to);
        return first < last ? row.Layout.ExtentOf(first, last) : null;
    }

    /// <summary>The place in a row's text of a document position.</summary>
    /// <param name="row">The row.</param>
    /// <param name="offset">A position on it.</param>
    /// <returns>The code unit; the end of what is laid out for a position past it.</returns>
    private int IndexOf(ViewRow row, long offset)
    {
        int length = row.Layout.Text.Length;

        // A code unit takes at most 3 positions, so a place far past the layout is not counted.
        return offset - row.Start > 3L * length ? length : (int)Math.Min(length, reader.CountChars(row.Start, offset));
    }

    /// <summary>The document position of the caret stop nearest an x on a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="x">The x from the row's origin.</param>
    /// <returns>The position.</returns>
    private long OffsetAt(ViewRow row, long x)
    {
        int index = row.Layout.IndexAt(x);
        if (index == 0)
        {
            return row.Start;
        }

        reader.ReadChars(row.Start, new char[index], out long end);
        return end;
    }

    /// <summary>Reads a line and lays it out, or takes the layout of the same text.</summary>
    /// <param name="start">The line's start.</param>
    /// <returns>The row.</returns>
    private ViewRow ReadRow(long start)
    {
        char[] chars = new char[MaxRowChars];
        int n = reader.ReadChars(start, chars, out _);
        int lineBreak = chars.AsSpan(0, n).IndexOfAny('\r', '\n');
        string text = new(chars, 0, lineBreak >= 0 ? lineBreak : n);
        long end = reader.LineEnd(start);
        long next = end < reader.Document.Length ? reader.NextLineStart(end) : end;
        return new ViewRow(start, end, next, LayOut(text));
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
}
