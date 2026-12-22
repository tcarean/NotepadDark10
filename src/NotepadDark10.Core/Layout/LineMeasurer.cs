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

using System.Runtime.CompilerServices;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Layout;

/// <summary>A place in a line where a walk along it can stop and start again.</summary>
/// <param name="Offset">The document position, or the positions from the line's start where a <see cref="LongLineMap"/> keeps it.</param>
/// <param name="Index">The UTF-16 code units from the line's start.</param>
/// <param name="X">The x from the line's start, in device pixels.</param>
internal readonly record struct LinePlace(long Offset, long Index, long X);

/// <summary>Where a walk along a line stops.</summary>
internal enum WalkTo
{
    /// <summary>At the line's end.</summary>
    End,

    /// <summary>At the last place at or before a document position.</summary>
    Offset,

    /// <summary>At the last place whose x is at or before an x: the character there starts at it.</summary>
    X,
}

/// <summary>
/// Walks along a line of any length and adds up where its characters stand, as
/// <see cref="RowLayout"/> would place them, without laying the line out: whole runs of plain
/// ASCII by their count, other simple characters by their widths, tabs to their stops, and what
/// is shaped together in runs of at most <see cref="RowLayout.MostComplexUnits"/> code units. It
/// reads in chunks of <see cref="ChunkPositions"/> and starts each at a place where its runs part,
/// so that a walk can start again there. It belongs to one thread, as its reader does.
/// </summary>
internal sealed class LineMeasurer
{
    /// <summary>The most positions of a line read at a time: a chunk.</summary>
    internal const int ChunkPositions = 64 * 1024;

    /// <summary>The most code units a chunk measures as runs shaped together, unless one run has more, so that a line of such text has places close enough together.</summary>
    internal const int ChunkComplexUnits = 1024;

    /// <summary>
    /// What a simple character measured for the first time counts as, in code units shaped
    /// together: WPF takes as long for it as for some 30 of those (docs/design/text-area.md).
    /// </summary>
    internal const int FirstMeasureUnits = 32;

    /// <summary>The code units at a chunk's end that no run starts in, since whether a character is simple can depend on those after it.</summary>
    private const int LookAhead = 32;

    /// <summary>The font.</summary>
    private readonly ITextMeasurer measurer;

    /// <summary>The characters of the chunk read.</summary>
    private readonly char[] chars = new char[ChunkPositions];

    /// <summary>Where the characters are decoded again to find a position.</summary>
    private readonly char[] scratch = new char[ChunkPositions];

    /// <summary>The leading edges of a run shaped together.</summary>
    private readonly int[] leading = new int[ChunkPositions];

    /// <summary>Its trailing edges.</summary>
    private readonly int[] trailing = new int[ChunkPositions];

    /// <summary>The width of each <see cref="PlainAscii"/> character, by its code; null when one of them is not simple in this font.</summary>
    private readonly int[]? plainAdvances;

    /// <summary>The width every <see cref="PlainAscii"/> character has, as in a fixed-pitch font; 0 when they differ.</summary>
    private readonly int plainAdvance;

    /// <summary>The code units the walk under way may measure as runs shaped together, a character measured for the first time counted as <see cref="FirstMeasureUnits"/>.</summary>
    private int complexAllowed;

    /// <summary>Whether the walk under way stopped before a run or a character it may not measure any more.</summary>
    private bool outOfShaping;

    /// <summary>Makes the walker of a text in a font.</summary>
    /// <param name="reader">The text; the walker reads with it, so both belong to one thread.</param>
    /// <param name="measurer">The font, of the same thread.</param>
    public LineMeasurer(DocumentReader reader, ITextMeasurer measurer)
    {
        Reader = reader;
        this.measurer = measurer;
        int[] advances = new int[128];
        for (char c = ' '; c <= '~'; c++)
        {
            if (PlainAscii.Is(c))
            {
                if (!measurer.TryGetSimpleAdvance(c, out advances[c]))
                {
                    return;
                }
            }
        }

        plainAdvances = advances;
        plainAdvance = advances[' '];
        for (char c = ' '; c <= '~'; c++)
        {
            if (PlainAscii.Is(c) && advances[c] != plainAdvance)
            {
                plainAdvance = 0;
            }
        }
    }

    /// <summary>
    /// The code units the last walk measured as runs shaped together, and <see cref="FirstMeasureUnits"/>
    /// for each simple character whose width it measured for the first time: what it asked of WPF.
    /// </summary>
    public int ComplexWalked { get; private set; }

    /// <summary>The text walked; another snapshot of it may take its place, of the same thread.</summary>
    public DocumentReader Reader { get; set; }

    /// <summary>
    /// Walks from a place where runs part towards the end of its line, and stops at the target:
    /// on the last such place at or before it.
    /// </summary>
    /// <param name="from">Where to start: the line's start, or a place a walk gave.</param>
    /// <param name="lineEnd">The position of the line's break, or the text's end.</param>
    /// <param name="to">What the walk stops at.</param>
    /// <param name="target">The position or the x of <paramref name="to"/>; ignored for <see cref="WalkTo.End"/>.</param>
    /// <param name="next">The place after the one returned, where the character or run at it ends; the line's end at its end.</param>
    /// <param name="chunkStarted">Called with the place each chunk starts at, the first one included; null for none.</param>
    /// <param name="cancel">Stops the walk between two chunks.</param>
    /// <returns>The place.</returns>
    public LinePlace Walk(
        LinePlace from, long lineEnd, WalkTo to, long target, out LinePlace next,
        Action<LinePlace>? chunkStarted = null, CancellationToken cancel = default)
    {
        TryWalk(from, lineEnd, to, target, long.MaxValue, int.MaxValue, out LinePlace at, out next, chunkStarted, cancel);
        return at;
    }

    /// <summary>
    /// Walks as <see cref="Walk"/> does, but gives up at a chunk that starts at or past a position,
    /// or once it has shaped much text, which takes WPF some 20 ms for 1,000 code units, or
    /// measured many characters for the first time, as a line of ideographs can ask.
    /// </summary>
    /// <param name="from">Where to start: the line's start, or a place a walk gave.</param>
    /// <param name="lineEnd">The position of the line's break, or the text's end.</param>
    /// <param name="to">What the walk stops at.</param>
    /// <param name="target">The position or the x of <paramref name="to"/>.</param>
    /// <param name="giveUpAt">The position at which to give up.</param>
    /// <param name="mostComplex">The code units measured as runs shaped together (<see cref="ComplexWalked"/>) after which to give up, before the next such run or character not measured yet; plain text is walked on.</param>
    /// <param name="at">The place the walk stopped at: the target's, or the one it gave up at.</param>
    /// <param name="next">The place after it; the same when the walk gave up.</param>
    /// <param name="chunkStarted">Called with the place each chunk starts at; null for none.</param>
    /// <param name="cancel">Stops the walk between two chunks.</param>
    /// <returns>Whether the target was reached.</returns>
    public bool TryWalk(
        LinePlace from, long lineEnd, WalkTo to, long target, long giveUpAt, int mostComplex, out LinePlace at, out LinePlace next,
        Action<LinePlace>? chunkStarted = null, CancellationToken cancel = default)
    {
        LinePlace place = from;
        ComplexWalked = 0;
        complexAllowed = mostComplex;
        outOfShaping = false;
        while (true)
        {
            if (place.Offset >= lineEnd || place.Offset >= giveUpAt || outOfShaping)
            {
                at = next = place;
                return place.Offset >= lineEnd;
            }

            cancel.ThrowIfCancellationRequested();
            chunkStarted?.Invoke(place);
            long limit = Math.Min(lineEnd, place.Offset + ChunkPositions);
            long chunkStart = place.Offset;
            if (plainAdvance > 0 && WalkPlainChunk(ref place, limit, lineEnd, to, target, out at, out next))
            {
                return true;
            }

            if (place.Offset != chunkStart)
            {
                continue;
            }

            int n = Reader.ReadChars(place.Offset, limit, chars, out long chunkEnd);
            if (n == 0)
            {
                // The odd last byte of a UTF-16 file decodes to nothing, and nothing follows it.
                place = place with { Offset = lineEnd };
                continue;
            }

            if (WalkChunk(place, n, chunkEnd, chunkEnd >= lineEnd, to, target, out at, out next))
            {
                return true;
            }

            place = at;
        }
    }

    /// <summary>
    /// Walks a chunk that is plain ASCII through and through in a font of one width for it,
    /// without decoding it: its characters are counted from the raw bytes or code units, each of
    /// them one position. Its last is left to the next chunk, which tells whether anything
    /// attaches to it, unless the line ends there.
    /// </summary>
    /// <param name="place">The place the chunk starts at; on return, where the walk goes on, which is the place itself when the chunk is not all plain.</param>
    /// <param name="limit">The chunk's end.</param>
    /// <param name="lineEnd">The line's end.</param>
    /// <param name="to">What the walk stops at.</param>
    /// <param name="target">Its position or x.</param>
    /// <param name="at">With the target reached, the place at or before it.</param>
    /// <param name="next">With the target reached, the place after it.</param>
    /// <returns>Whether the target was reached.</returns>
    private bool WalkPlainChunk(ref LinePlace place, long limit, long lineEnd, WalkTo to, long target, out LinePlace at, out LinePlace next)
    {
        at = next = place;
        long run = Reader.CountLeading(place.Offset, limit, PlainAscii.Instance);
        if (run != limit - place.Offset || run <= LookAhead)
        {
            return false;
        }

        long sure = limit == lineEnd ? run : run - 1;
        long count = to switch
        {
            WalkTo.Offset when target < place.Offset + sure => Math.Max(0, target - place.Offset),
            WalkTo.X when target < place.X + (sure * plainAdvance) => Math.Max(0, (target - place.X) / plainAdvance),
            _ => -1,
        };
        if (count >= 0)
        {
            at = AfterPlain(place, count);
            next = AfterPlain(place, count + 1);
            return true;
        }

        place = AfterPlain(place, sure);
        return false;
    }

    /// <summary>The place a number of plain ASCII characters after another, each one position.</summary>
    /// <param name="from">The place.</param>
    /// <param name="count">The characters.</param>
    /// <returns>The place after them.</returns>
    private LinePlace AfterPlain(LinePlace from, long count) =>
        new(from.Offset + count, from.Index + count, from.X + (count * plainAdvance));

    /// <summary>Walks the characters of one chunk.</summary>
    /// <param name="start">The place the chunk starts at.</param>
    /// <param name="n">Its code units, in <see cref="chars"/>.</param>
    /// <param name="chunkEnd">The position after them.</param>
    /// <param name="isLineEnd">Whether they reach the line's end.</param>
    /// <param name="to">What the walk stops at.</param>
    /// <param name="target">Its position or x.</param>
    /// <param name="stop">The place the walk stopped at: the target's, or where the next chunk starts.</param>
    /// <param name="next">With the target reached, the place after it.</param>
    /// <returns>Whether the target was reached.</returns>
    /// <remarks>Compiled optimised at once: the first walk of a long line runs it 1,600 times, too soon for the JIT's later tier.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private bool WalkChunk(
        LinePlace start, int n, long chunkEnd, bool isLineEnd, WalkTo to, long target, out LinePlace stop, out LinePlace next)
    {
        ReadOnlySpan<char> text = chars.AsSpan(0, n);
        int last = isLineEnd ? n : Math.Max(1, n - LookAhead);
        long targetIndex = to == WalkTo.Offset && (target < chunkEnd || isLineEnd)
            ? Reader.CountChars(start.Offset, Math.Clamp(target, start.Offset, chunkEnd))
            : long.MaxValue;
        bool uniform = chunkEnd - start.Offset == n;
        int complex = 0;
        int i = 0;
        long x = start.X;
        while (i < last)
        {
            if (plainAdvances is not null && PlainAscii.Is(text[i]))
            {
                int run = PlainAscii.Instance.IndexOfOther(text[i..last]);
                int end = run < 0 ? last : i + run;

                // The last of them is simple only if nothing after it attaches to it.
                int sure = end == n && isLineEnd ? end : end - 1;
                if (sure > i)
                {
                    int count = sure - i;
                    if (to == WalkTo.Offset && targetIndex < sure)
                    {
                        count = (int)(targetIndex - i);
                    }
                    else if (to == WalkTo.X && target < x + Width(text, i, sure))
                    {
                        // An x left of the line's start is at its first character.
                        count = plainAdvance > 0 ? (int)Math.Max(0, (target - x) / plainAdvance) : CountWithin(text, i, target - x);
                    }

                    long after = x + Width(text, i, i + count);
                    if (i + count < sure)
                    {
                        stop = Place(start, i + count, after, uniform);
                        next = Place(start, i + count + 1, after + plainAdvances[text[i + count]], uniform);
                        return true;
                    }

                    x = after;
                    i = sure;
                    continue;
                }
            }

            // A character measured for the first time costs WPF as much as a short run shaped. This
            // is the walk's only such measurement: where a run ends is found without measuring.
            bool simple = text[i] != '\t' && RowLayout.IsSimpleHere(text, i, measurer);
            bool first = simple && !measurer.KnowsAdvance(text[i]);
            if (first && ComplexWalked >= complexAllowed)
            {
                outOfShaping = true;
                break;
            }

            int j;
            long xj;
            if (text[i] == '\t')
            {
                j = i + 1;
                xj = RowLayout.NextTabStop(x, measurer);
            }
            else if (simple)
            {
                _ = measurer.TryGetSimpleAdvance(text[i], out int advance);
                ComplexWalked += first ? FirstMeasureUnits : 0;
                j = i + 1;
                xj = x + advance;
            }
            else
            {
                j = RowLayout.EndOfCappedComplex(text, i, measurer);

                // A run that may go on past what was read is read again with the next chunk.
                if (!isLineEnd && j > n - LookAhead && i > 0)
                {
                    break;
                }

                if (complex > 0 && complex + (j - i) > ChunkComplexUnits)
                {
                    break;
                }

                if (ComplexWalked >= complexAllowed)
                {
                    outOfShaping = true;
                    break;
                }

                xj = x + measurer.MeasureComplex(text[i..j], leading.AsSpan(0, j - i), trailing.AsSpan(0, j - i));
                complex += j - i;
                ComplexWalked += j - i;
            }

            if ((to == WalkTo.Offset && targetIndex < j) || (to == WalkTo.X && target < xj))
            {
                stop = Place(start, i, x, uniform);
                next = Place(start, j, xj, uniform);
                return true;
            }

            i = j;
            x = xj;
        }

        stop = i == n ? new LinePlace(chunkEnd, start.Index + n, x) : Place(start, i, x, uniform);
        next = stop;
        return isLineEnd && i == n;
    }

    /// <summary>The width of plain ASCII characters.</summary>
    /// <param name="text">The chunk.</param>
    /// <param name="from">The first of them.</param>
    /// <param name="to">The one after the last.</param>
    /// <returns>Device pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private long Width(ReadOnlySpan<char> text, int from, int to)
    {
        if (plainAdvance > 0)
        {
            return (long)(to - from) * plainAdvance;
        }

        long width = 0;
        foreach (char c in text[from..to])
        {
            width += plainAdvances![c];
        }

        return width;
    }

    /// <summary>How many plain ASCII characters from a place fit in a width without reaching past it.</summary>
    /// <param name="text">The chunk.</param>
    /// <param name="from">The first of them.</param>
    /// <param name="width">The width, less than theirs together.</param>
    /// <returns>The characters whose right edge is at most <paramref name="width"/>.</returns>
    private int CountWithin(ReadOnlySpan<char> text, int from, long width)
    {
        int count = 0;
        for (long passed = plainAdvances![text[from]]; passed <= width; passed += plainAdvances[text[from + count]])
        {
            count++;
        }

        return count;
    }

    /// <summary>The place before a code unit of the chunk.</summary>
    /// <param name="start">The place the chunk starts at.</param>
    /// <param name="index">The code unit, from the chunk's start.</param>
    /// <param name="x">Its x.</param>
    /// <param name="uniform">Whether each code unit of the chunk is one position.</param>
    /// <returns>The place, its position found by decoding the chunk again unless it is uniform.</returns>
    private LinePlace Place(LinePlace start, int index, long x, bool uniform)
    {
        long offset = start.Offset + index;
        if (!uniform && index > 0)
        {
            Reader.ReadChars(start.Offset, scratch.AsSpan(0, index), out offset);
        }

        return new LinePlace(offset, start.Index + index, x);
    }
}
