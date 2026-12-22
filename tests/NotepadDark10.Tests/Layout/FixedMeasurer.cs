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

    /// <summary>The simple characters whose width was asked for, or taken from a measurer of another thread.</summary>
    public HashSet<char> SimpleMeasured { get; private init; } = [];

    /// <summary>How many simple characters were asked for the first time: what WPF would have measured.</summary>
    public int FirstMeasured { get; private set; }

    /// <summary>Whether <c>i</c> and <c>l</c> are 4 px wide and <c>m</c> and <c>w</c> 12 px, as in a proportional font.</summary>
    public bool Proportional { get; init; }

    /// <summary>The width of a complex character; 8 px is what the horizontal bar guesses.</summary>
    public int ComplexWidth { get; init; } = 10;

    /// <summary>Whether what is shaped together is written from right to left.</summary>
    public bool RightToLeft { get; init; }

    /// <summary>Called on its thread each time a measurer made by <see cref="ForOtherThreads"/> asks for a character the first time; null for nothing.</summary>
    public Action? WorkersMeasuringFirst { get; init; }

    /// <summary>Called each time this measurer asks for a character the first time.</summary>
    private Action? measuringFirst;

    public bool TryGetSimpleAdvance(char c, out int advance)
    {
        bool simple = CharClass.IsSimple(c);
        if (simple && SimpleMeasured.Add(c))
        {
            FirstMeasured++;
            measuringFirst?.Invoke();
        }

        advance = !simple ? 0 : !Proportional ? 8 : c switch
        {
            'i' or 'l' => 4,
            'm' or 'w' => 12,
            _ => 8,
        };
        return simple;
    }

    public bool IsSimple(char c) => CharClass.IsSimple(c);

    public bool KnowsAdvance(char c) => !CharClass.IsSimple(c) || SimpleMeasured.Contains(c);

    public void TakeWidths(ITextMeasurer other)
    {
        if (other is FixedMeasurer from && from != this)
        {
            SimpleMeasured.UnionWith(from.SimpleMeasured);
        }
    }

    /// <summary>Starts the other thread's measurer with the characters measured here, as the App's does.</summary>
    public Func<ITextMeasurer> ForOtherThreads()
    {
        HashSet<char> known = [.. SimpleMeasured];
        Action? hook = WorkersMeasuringFirst;
        return () => new FixedMeasurer
        {
            LineHeight = LineHeight,
            Proportional = Proportional,
            RightToLeft = RightToLeft,
            ComplexWidth = ComplexWidth,
            SimpleMeasured = known,
            measuringFirst = hook,
        };
    }

    public int MeasureComplex(ReadOnlySpan<char> run, Span<int> leadingEdges, Span<int> trailingEdges)
    {
        ComplexRuns.Add(run.ToString());
        if (RightToLeft)
        {
            int width = 0;
            foreach (char c in run)
            {
                width += CharClass.Attaches(c) || char.IsLowSurrogate(c) ? 0 : ComplexWidth;
            }

            int right = width;
            for (int i = 0; i < run.Length; i++)
            {
                bool shares = CharClass.Attaches(run[i]) || char.IsLowSurrogate(run[i]);
                leadingEdges[i] = shares ? right + ComplexWidth : right;
                right -= shares ? 0 : ComplexWidth;
                trailingEdges[i] = right;
            }

            return width;
        }

        int x = 0;
        for (int i = 0; i < run.Length; i++)
        {
            bool attached = CharClass.Attaches(run[i]) || char.IsLowSurrogate(run[i]);
            leadingEdges[i] = attached ? x - ComplexWidth : x;
            x += attached ? 0 : ComplexWidth;
            trailingEdges[i] = x;
        }

        return x;
    }
}
