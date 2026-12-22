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

using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Layout;

/// <summary>
/// The places of a long line a walk can start from, one at each chunk of
/// <see cref="LineMeasurer"/>, about every 64 KiB, with the line's length and width, so that
/// anything along it is found by a walk of one chunk at most. The places' positions count from the
/// line's start, so that an edit before the line leaves the map as it is. Immutable.
/// </summary>
internal sealed class LongLineMap
{
    /// <summary>The places, in order; the first is the line's start.</summary>
    private readonly LinePlace[] checkpoints;

    /// <summary>Makes a map.</summary>
    /// <param name="checkpoints">The places, from the line's start.</param>
    /// <param name="end">The line's end, from its start.</param>
    private LongLineMap(LinePlace[] checkpoints, LinePlace end)
    {
        this.checkpoints = checkpoints;
        End = end;
    }

    /// <summary>The line's end: its length in positions and in UTF-16 code units, and its width.</summary>
    public LinePlace End { get; }

    /// <summary>The places, from the line's start.</summary>
    public IReadOnlyList<LinePlace> Checkpoints => checkpoints;

    /// <summary>Walks a line whole and keeps its places.</summary>
    /// <param name="reader">The text, read on the calling thread.</param>
    /// <param name="measurer">The font, of the calling thread.</param>
    /// <param name="lineStart">The line's start.</param>
    /// <param name="lineEnd">Its end.</param>
    /// <param name="kept">Places of the line known still to hold, from its start, which the walk starts after; null or empty to walk it all.</param>
    /// <param name="cancel">Stops the walk.</param>
    /// <returns>The map.</returns>
    public static LongLineMap Build(
        DocumentReader reader, ITextMeasurer measurer, long lineStart, long lineEnd,
        IReadOnlyList<LinePlace>? kept, CancellationToken cancel) =>
        Build(new LineMeasurer(reader, measurer), lineStart, lineEnd, kept, cancel);

    /// <summary>Walks a line whole with a walker of the calling thread and keeps its places.</summary>
    /// <param name="walker">The walker, over the text and in the font.</param>
    /// <param name="lineStart">The line's start.</param>
    /// <param name="lineEnd">Its end.</param>
    /// <param name="kept">Places of the line known still to hold, from its start, which the walk starts after; null or empty to walk it all.</param>
    /// <param name="cancel">Stops the walk.</param>
    /// <returns>The map.</returns>
    public static LongLineMap Build(LineMeasurer walker, long lineStart, long lineEnd, IReadOnlyList<LinePlace>? kept, CancellationToken cancel) =>
        TryBuild(walker, lineStart, lineEnd, kept, int.MaxValue, out _, cancel)!;

    /// <summary>Walks a line and keeps its places, but gives up once it has shaped much text.</summary>
    /// <param name="walker">The walker, over the text and in the font.</param>
    /// <param name="lineStart">The line's start.</param>
    /// <param name="lineEnd">Its end.</param>
    /// <param name="kept">Places of the line known still to hold, from its start, which the walk starts after; null or empty to walk it all.</param>
    /// <param name="mostComplex">The code units measured as runs shaped together after which it gives up.</param>
    /// <param name="places">The places found, those kept included, from the line's start; as far as the walk came.</param>
    /// <param name="cancel">Stops the walk.</param>
    /// <returns>The map; null when it gave up.</returns>
    public static LongLineMap? TryBuild(
        LineMeasurer walker, long lineStart, long lineEnd, IReadOnlyList<LinePlace>? kept, int mostComplex,
        out IReadOnlyList<LinePlace> places, CancellationToken cancel)
    {
        List<LinePlace> found = kept is { Count: > 0 } ? [.. kept] : [new LinePlace(0, 0, 0)];
        LinePlace start = found[^1];
        found.RemoveAt(found.Count - 1);
        bool whole = walker.TryWalk(
            start with { Offset = lineStart + start.Offset }, lineEnd, WalkTo.End, 0, long.MaxValue, mostComplex,
            out LinePlace end, out _, p => found.Add(FromStart(p)), cancel);
        if (!whole && FromStart(end).Offset > found[^1].Offset)
        {
            found.Add(FromStart(end));
        }

        places = found;
        return whole ? new LongLineMap([.. found], FromStart(end)) : null;

        LinePlace FromStart(LinePlace place) => place with { Offset = place.Offset - lineStart };
    }

    /// <summary>Makes a map of places found by walks that came to the line's end.</summary>
    /// <param name="places">The places, from the line's start, a chunk or less apart.</param>
    /// <param name="end">The line's end, from its start.</param>
    /// <returns>The map.</returns>
    public static LongLineMap Of(IReadOnlyList<LinePlace> places, LinePlace end) => new([.. places], end);

    /// <summary>The last place at or before a position.</summary>
    /// <param name="offset">The position from the line's start.</param>
    /// <returns>The place, from the line's start.</returns>
    public LinePlace AtOrBefore(long offset) => AtOrBefore(checkpoints, offset);

    /// <summary>The last place at or before an x.</summary>
    /// <param name="x">The x from the line's start.</param>
    /// <returns>The place, from the line's start.</returns>
    public LinePlace AtOrBeforeX(long x) => checkpoints[Last(checkpoints, p => p.X <= x)];

    /// <summary>The places that an edit at a position leaves as they are.</summary>
    /// <param name="offset">Where the edit starts, from the line's start.</param>
    /// <param name="margin">How far before it a place may still depend on what follows it, in positions.</param>
    /// <returns>The places, from the line's start; at least the first.</returns>
    public IReadOnlyList<LinePlace> Before(long offset, long margin) => Before(checkpoints, offset, margin);

    /// <summary>The last of some places at or before a position.</summary>
    /// <param name="places">Places of a line in order, from its start; the first is its start.</param>
    /// <param name="offset">The position from the line's start.</param>
    /// <returns>The place.</returns>
    public static LinePlace AtOrBefore(IReadOnlyList<LinePlace> places, long offset) => places[Last(places, p => p.Offset <= offset)];

    /// <summary>The first of some places that an edit at a position leaves as they are.</summary>
    /// <param name="places">Places of a line in order, from its start; the first is its start.</param>
    /// <param name="offset">Where the edit starts, from the line's start.</param>
    /// <param name="margin">How far before it a place may still depend on what follows it, in positions.</param>
    /// <returns>The places; at least the first.</returns>
    public static IReadOnlyList<LinePlace> Before(IReadOnlyList<LinePlace> places, long offset, long margin) =>
        [.. places.Take(Last(places, p => p.Offset <= Math.Max(0, offset - margin)) + 1)];

    /// <summary>The index of the last place that meets a condition their order keeps.</summary>
    /// <param name="places">The places.</param>
    /// <param name="holds">True for the places up to some one, false after it; true for the first.</param>
    /// <returns>The index.</returns>
    private static int Last(IReadOnlyList<LinePlace> places, Func<LinePlace, bool> holds)
    {
        int low = 0;
        int high = places.Count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (holds(places[middle]))
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }
}
