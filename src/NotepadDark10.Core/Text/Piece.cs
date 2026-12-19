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

namespace NotepadDark10.Core.Text;

/// <summary>A range of one source: the file's bytes, or the add buffer's code units. It starts and ends on character boundaries.</summary>
/// <param name="Source">The source.</param>
/// <param name="Start">The first position, in the source's units.</param>
/// <param name="Length">The positions, in the source's units.</param>
public readonly record struct Piece(PieceSource Source, long Start, long Length)
{
    /// <summary>The position after the piece, in the source's units.</summary>
    public long End => Start + Length;

    /// <summary>Whether another piece continues this one in the same source, so that the two can be one.</summary>
    /// <param name="next">The piece that follows this one in the text.</param>
    /// <returns>True when <paramref name="next"/> starts where this one ends.</returns>
    public bool IsContinuedBy(in Piece next) => next.Source == Source && next.Start == End;
}

/// <summary>The two sources the pieces of a text read from.</summary>
/// <param name="file">The opened file; null for a new text.</param>
/// <param name="added">The add buffer.</param>
public sealed class TextSources(FileText? file, AddBuffer added)
{
    /// <summary>The opened file; null for a new text.</summary>
    public FileText? File { get; } = file;

    /// <summary>The add buffer.</summary>
    public AddBuffer Added { get; } = added;

    /// <summary>The source of a piece.</summary>
    /// <param name="source">Which source.</param>
    /// <returns>The source.</returns>
    /// <exception cref="InvalidOperationException">A file piece in a text with no file.</exception>
    public TextSource Get(PieceSource source) => source == PieceSource.Added
        ? Added
        : File ?? throw new InvalidOperationException("A piece of a file in a text without one.");
}
