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

namespace NotepadDark10.Core.Layout;

/// <summary>What a <see cref="RowSegment"/> holds.</summary>
public enum RowSegmentKind
{
    /// <summary>Characters placed by adding up their widths.</summary>
    Simple,

    /// <summary>Characters shaped and measured together.</summary>
    Complex,

    /// <summary>One tab, which draws nothing.</summary>
    Tab,
}

/// <summary>A stretch of a row measured, and drawn, on its own.</summary>
/// <param name="Kind">What it holds.</param>
/// <param name="Start">Its first code unit in the row's text.</param>
/// <param name="Length">Its code units.</param>
/// <param name="X">Its left edge from the row's origin, in device pixels.</param>
/// <param name="Width">Its width in device pixels.</param>
public readonly record struct RowSegment(RowSegmentKind Kind, int Start, int Length, int X, int Width)
{
    /// <summary>The code unit after its last.</summary>
    public int End => Start + Length;
}

/// <summary>
/// The layout of one row of text: where each character stands, in whole device pixels from the
/// row's origin, the left edge of its first character. Immutable.
/// </summary>
public sealed class RowLayout
{
    /// <summary>The x of the caret before each code unit, and at the row's end.</summary>
    private readonly int[] edges;

    /// <summary>The x of the other side of each code unit's character, which is the next one's edge only where both are written the same way.</summary>
    private readonly int[] trailing;

    /// <summary>The stretches, from left to right.</summary>
    private readonly List<RowSegment> segments = [];

    /// <summary>Lays a row out.</summary>
    /// <param name="text">The row's characters, without its line break.</param>
    /// <param name="measurer">The font.</param>
    public RowLayout(string text, ITextMeasurer measurer)
    {
        Text = text;
        edges = new int[text.Length + 1];
        trailing = new int[text.Length];
        int x = 0;
        int at = 0;
        while (at < text.Length)
        {
            int start = at;
            int left = x;
            RowSegmentKind kind;
            if (text[at] == '\t')
            {
                // The next multiple of the tab width from the row's origin (R-041).
                kind = RowSegmentKind.Tab;
                edges[at] = x;
                x = ((x / measurer.TabStopWidth) + 1) * measurer.TabStopWidth;
                trailing[at++] = x;
            }
            else if (IsSimpleAt(text, at, measurer, out int advance))
            {
                kind = RowSegmentKind.Simple;
                do
                {
                    edges[at] = x;
                    x += advance;
                    trailing[at++] = x;
                }
                while (at < text.Length && IsSimpleAt(text, at, measurer, out advance));
            }
            else
            {
                kind = RowSegmentKind.Complex;
                at = EndOfComplex(text, at, measurer);
                int length = at - start;
                x += measurer.MeasureComplex(text.AsSpan(start, length), edges.AsSpan(start, length), trailing.AsSpan(start, length));
                for (int i = start; i < at; i++)
                {
                    edges[i] += left;
                    trailing[i] += left;
                }
            }

            segments.Add(new RowSegment(kind, start, at - start, left, x - left));
        }

        Width = x;

        // The caret at the end is beside the last character, left of it in a word written from
        // right to left, as in Windows' edit control.
        edges[text.Length] = text.Length == 0 ? 0 : trailing[^1];
    }

    /// <summary>The row's characters.</summary>
    public string Text { get; }

    /// <summary>The stretches the row is drawn in, from left to right.</summary>
    public IReadOnlyList<RowSegment> Segments => segments;

    /// <summary>The row's width.</summary>
    public int Width { get; }

    /// <summary>Where the caret stands before a character.</summary>
    /// <param name="index">The code unit, from 0 to the text's length, which is the row's end.</param>
    /// <returns>The x from the row's origin.</returns>
    public int XOf(int index) => edges[index];

    /// <summary>
    /// The caret stop nearest an x; halfway between two it is the later one, as in Notepad. Inside
    /// a run shaped together it is on the nearer side of the character drawn at x, which may stand
    /// far from it among words written from right to left.
    /// </summary>
    /// <param name="x">The x from the row's origin; it may lie outside the row.</param>
    /// <returns>The code unit the stop is before, or the text's length.</returns>
    public int IndexAt(long x)
    {
        foreach (RowSegment segment in segments)
        {
            if (x >= segment.X + segment.Width)
            {
                continue;
            }

            if (segment.Kind == RowSegmentKind.Complex)
            {
                return IndexInComplex(segment, x);
            }

            for (int i = segment.Start; i < segment.End; i++)
            {
                if (2 * x < (long)edges[i] + trailing[i])
                {
                    return i;
                }
            }

            return segment.End;
        }

        return Text.Length;
    }

    /// <summary>The stretch of the row that shows a range of its characters.</summary>
    /// <param name="from">The first code unit.</param>
    /// <param name="to">The code unit after the last; more than <paramref name="from"/>.</param>
    /// <returns>Its left and right edges; what is written from right to left can show characters between them outside the range.</returns>
    public (int Left, int Right) ExtentOf(int from, int to)
    {
        int left = int.MaxValue;
        int right = 0;
        foreach (RowSegment segment in segments)
        {
            int first = Math.Max(from, segment.Start);
            int last = Math.Min(to, segment.End);
            if (first >= last)
            {
                continue;
            }

            (int l, int r) = last - first == segment.Length ? (segment.X, segment.X + segment.Width)
                : segment.Kind == RowSegmentKind.Complex ? ExtentInComplex(first, last)
                : (edges[first], trailing[last - 1]);
            left = Math.Min(left, l);
            right = Math.Max(right, r);
        }

        return (left, right);
    }

    /// <summary>Whether the character at a place can be placed by its width alone: simple, and one text element by itself.</summary>
    /// <param name="text">The row's characters.</param>
    /// <param name="at">The code unit.</param>
    /// <param name="measurer">The font.</param>
    /// <param name="advance">Its width.</param>
    /// <returns>False for a tab too.</returns>
    private static bool IsSimpleAt(string text, int at, ITextMeasurer measurer, out int advance) =>
        measurer.TryGetSimpleAdvance(text[at], out advance)
        && (at + 1 == text.Length || !(CharClass.Attaches(text[at + 1]) || (char.IsHighSurrogate(text[at + 1]) && IsInsideElement(text, at + 1))))
        && (at == 0 || !((CharClass.JoinsNext(text[at - 1]) || char.IsLowSurrogate(text[at - 1])) && IsInsideElement(text, at)));

    /// <summary>Whether a place is inside a text element, judged by the code point before it.</summary>
    /// <param name="text">The row's characters.</param>
    /// <param name="at">The place, more than 0.</param>
    /// <returns>True when the two code points beside it are of one element.</returns>
    private static bool IsInsideElement(string text, int at)
    {
        int before = at > 1 && char.IsSurrogatePair(text[at - 2], text[at - 1]) ? 2 : 1;
        return CharClass.JoinsNext(text[at - 1]) || StringInfo.GetNextTextElementLength(text.AsSpan(at - before)) > before;
    }

    /// <summary>
    /// Where a run of characters shaped together ends. The words of one are one run with the
    /// spaces, signs and numbers between them: among words written from right to left their order
    /// on the screen depends on it, and a row of words costs one measurement, not one a word. What
    /// is not written from right to left, as an emoji, ends a run of such words unless the run
    /// goes on after it: it stands right of them, where WPF would put it left.
    /// </summary>
    /// <param name="text">The row's characters.</param>
    /// <param name="start">The run's first code unit.</param>
    /// <param name="measurer">The font.</param>
    /// <returns>The code unit after its last.</returns>
    private static int EndOfComplex(string text, int start, ITextMeasurer measurer)
    {
        int end = start;
        bool rightToLeft = false;
        while (true)
        {
            while (end < text.Length && text[end] != '\t' && !IsSimpleAt(text, end, measurer, out _))
            {
                if (rightToLeft && EndsRightToLeft(text, end))
                {
                    return end;
                }

                rightToLeft |= CharClass.IsRightToLeft(text[end]);
                end++;
            }

            // A number after a word written from right to left stands left of it, with the signs
            // that belong to it and what parts the two; what follows the number does not.
            int afterNumber = end;
            int next = end;
            while (next < text.Length && !char.IsLetter(text[next]) && IsSimpleAt(text, next, measurer, out _))
            {
                if (CharClass.IsDigit(text[next])
                    || (afterNumber == next && next > end && CharClass.IsNumberSign(text[next])))
                {
                    afterNumber = next + 1;
                }

                next++;
            }

            if (next == text.Length || text[next] == '\t' || IsSimpleAt(text, next, measurer, out _))
            {
                return rightToLeft ? afterNumber : end;
            }

            if (rightToLeft && EndsRightToLeft(text, next))
            {
                return afterNumber;
            }

            end = next;
        }
    }

    /// <summary>Whether words written from right to left end before a character that is not simple.</summary>
    /// <param name="text">The row's characters.</param>
    /// <param name="at">The character, after at least one such word.</param>
    /// <returns>
    /// True when it is not written so, nor a letter with a right-to-left mark, and neither another
    /// such word nor a number follows before the next letter or tab.
    /// </returns>
    private static bool EndsRightToLeft(string text, int at)
    {
        if (CharClass.IsRightToLeft(text[at]) || char.IsDigit(text[at]) || CharClass.IsMark(text[at]) || IsInsideElement(text, at))
        {
            return false;
        }

        for (int i = at; i < text.Length && text[i] != '\t'; i++)
        {
            if (CharClass.IsRightToLeft(text[i]) || char.IsDigit(text[i]) || CharClass.IsDigit(text[i]))
            {
                return false;
            }

            // A right-to-left mark after the letter asked about makes it part of the right-to-left
            // words; a letter further on ends them.
            if (char.IsLetter(text, i))
            {
                if (i > at)
                {
                    return true;
                }

                int mark = i + (char.IsSurrogatePair(text, i) ? 2 : 1);
                while (mark < text.Length && CharClass.IsMark(text[mark]) && !CharClass.IsRightToLeft(text[mark]))
                {
                    mark++;
                }

                return mark == text.Length || !CharClass.IsMark(text[mark]);
            }
        }

        return true;
    }

    /// <summary>
    /// The caret stop nearest an x inside a run shaped together, whose stops need not stand in
    /// order: the one on the nearer side of the text element that is there.
    /// </summary>
    /// <param name="segment">The run.</param>
    /// <param name="x">The x from the row's origin, left of the run's right edge.</param>
    /// <returns>The code unit the stop is before.</returns>
    private int IndexInComplex(RowSegment segment, long x)
    {
        // WPF can leave a pixel between two signs; an x there goes to the nearer of them.
        long inside = Math.Max(x, segment.X);
        int after = segment.Start;
        (long Distance, int Index) nearest = (long.MaxValue, segment.Start);
        int next;
        for (int i = segment.Start; i < segment.End; i = next)
        {
            next = i + ElementLength(segment, i);
            (int left, int right) = ExtentInComplex(i, next);
            bool nearLeading = Math.Abs(inside - edges[i]) < Math.Abs(inside - trailing[next - 1]);
            if (inside < left || inside >= right)
            {
                long distance = inside < left ? left - inside : inside - right + 1;
                if (distance < nearest.Distance)
                {
                    nearest = (distance, nearLeading ? i : next);
                }

                continue;
            }

            // Several elements can share one sign: its near half is before the first of them,
            // its far half after the last.
            if (nearLeading)
            {
                return after > segment.Start ? after : i;
            }

            after = next;
        }

        return after > segment.Start ? after : nearest.Index;
    }

    /// <summary>The stretch that shows a part of a run shaped together.</summary>
    /// <param name="from">The first code unit of the part.</param>
    /// <param name="to">The code unit after its last.</param>
    /// <returns>Its left and right edges.</returns>
    private (int Left, int Right) ExtentInComplex(int from, int to)
    {
        int left = int.MaxValue;
        int right = 0;
        for (int i = from; i < to; i++)
        {
            left = Math.Min(left, Math.Min(edges[i], trailing[i]));
            right = Math.Max(right, Math.Max(edges[i], trailing[i]));
        }

        return (left, right);
    }

    /// <summary>The code units of the text element at a place of a run: what the caret passes in one step.</summary>
    /// <param name="segment">The run.</param>
    /// <param name="at">The code unit.</param>
    /// <returns>At least 1.</returns>
    private int ElementLength(RowSegment segment, int at) =>
        StringInfo.GetNextTextElementLength(Text.AsSpan(at, segment.End - at));
}
