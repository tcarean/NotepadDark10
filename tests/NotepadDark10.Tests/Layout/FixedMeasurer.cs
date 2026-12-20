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

using NotepadDark10.Core.Layout;

namespace NotepadDark10.Tests.Layout;

/// <summary>
/// A font for the tests: the sizes of Consolas 11 at 100 %, 8 px a simple character and 18 px a
/// line; a complex character is 10 px wide and one that attaches to the one before it 0.
/// </summary>
internal sealed class FixedMeasurer : ITextMeasurer
{
    public int LineHeight { get; init; } = 18;

    public int AverageCharWidth => 8;

    public int TabStopWidth => 64;

    /// <summary>The runs measured so far.</summary>
    public List<string> ComplexRuns { get; } = [];

    /// <summary>The simple characters whose width was asked for.</summary>
    public HashSet<char> SimpleMeasured { get; } = [];

    public bool TryGetSimpleAdvance(char c, out int advance)
    {
        bool simple = CharClass.IsSimple(c);
        if (simple)
        {
            SimpleMeasured.Add(c);
        }

        advance = simple ? 8 : 0;
        return simple;
    }

    public int MeasureComplex(ReadOnlySpan<char> run, Span<int> leadingEdges, Span<int> trailingEdges)
    {
        ComplexRuns.Add(run.ToString());
        int x = 0;
        for (int i = 0; i < run.Length; i++)
        {
            bool attached = CharClass.Attaches(run[i]) || char.IsLowSurrogate(run[i]);
            leadingEdges[i] = attached ? x - 10 : x;
            x += attached ? 0 : 10;
            trailingEdges[i] = x;
        }

        return x;
    }
}
