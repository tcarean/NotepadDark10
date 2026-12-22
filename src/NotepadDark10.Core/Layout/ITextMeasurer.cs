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

namespace NotepadDark10.Core.Layout;

/// <summary>
/// The widths and heights of text in one font, size, zoom and display scaling, in whole device
/// pixels. The App implements it; another font is another measurer. It belongs to the UI thread.
/// </summary>
public interface ITextMeasurer
{
    /// <summary>The height of a row.</summary>
    int LineHeight { get; }

    /// <summary>The average character width as Windows counts a dialog base unit (R-041): what the horizontal scroll bar steps by.</summary>
    int AverageCharWidth { get; }

    /// <summary>The distance between two tab stops: 8 average character widths (R-041).</summary>
    int TabStopWidth { get; }

    /// <summary>Gives the width of a character whose neighbours do not change it.</summary>
    /// <param name="c">A UTF-16 code unit.</param>
    /// <param name="advance">Its width; 0 when it is not simple.</param>
    /// <returns>False when the character has to be measured with its run: see <see cref="MeasureComplex"/>.</returns>
    bool TryGetSimpleAdvance(char c, out int advance);

    /// <summary>Whether a character is simple in this font, as <see cref="TryGetSimpleAdvance"/> answers, without measuring it.</summary>
    /// <param name="c">A UTF-16 code unit.</param>
    /// <returns>True when its width alone places it, wherever its neighbours let it stand alone.</returns>
    bool IsSimple(char c);

    /// <summary>
    /// Whether <see cref="TryGetSimpleAdvance"/> answers for a character without measuring it:
    /// false only for a simple one whose width was never measured, which costs WPF as much as
    /// shaping some 30 characters (docs/design/text-area.md).
    /// </summary>
    /// <param name="c">A UTF-16 code unit.</param>
    /// <returns>True for a character measured already and for one that is not simple.</returns>
    bool KnowsAdvance(char c);

    /// <summary>
    /// Takes on the widths of simple characters that a measurer made by <see cref="ForOtherThreads"/>
    /// measured, so that they are not measured again here. Called on this measurer's thread, once
    /// the other's thread is done with it.
    /// </summary>
    /// <param name="other">The other measurer; one of another font changes nothing.</param>
    void TakeWidths(ITextMeasurer other);

    /// <summary>Measures a run of characters that are shaped together.</summary>
    /// <param name="run">The characters, without a tab or a line break.</param>
    /// <param name="leadingEdges">As long as the run: gets the x of the caret before each code unit, from the run's left edge.</param>
    /// <param name="trailingEdges">
    /// As long: gets the x of the other side of each code unit's character, left of the leading
    /// edge when it is written from right to left. It need not be the next one's leading edge.
    /// </param>
    /// <returns>The run's width.</returns>
    int MeasureComplex(ReadOnlySpan<char> run, Span<int> leadingEdges, Span<int> trailingEdges);

    /// <summary>
    /// Gives what makes, on another thread, a measurer of the same font that gives the same
    /// widths: the walk along a long line runs on a worker. Called on this measurer's thread.
    /// </summary>
    /// <returns>A function that any thread may call once, to make a measurer that belongs to it.</returns>
    Func<ITextMeasurer> ForOtherThreads();
}
