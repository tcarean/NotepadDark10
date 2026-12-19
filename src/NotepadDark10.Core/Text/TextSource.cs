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

/// <summary>Which source a piece takes its text from.</summary>
public enum PieceSource
{
    /// <summary>The file, in its bytes.</summary>
    File,

    /// <summary>The add buffer, in UTF-16 code units.</summary>
    Added,
}

/// <summary>
/// Where a piece's text lives: the file's bytes or the add buffer, with its codec and its index.
/// A source's positions are its bytes for a file and its UTF-16 code units for the add buffer; a
/// piece's start and length count them.
/// </summary>
public abstract class TextSource
{
    /// <summary>Makes a source.</summary>
    /// <param name="codec">The codec of its bytes.</param>
    /// <param name="unitSize">The bytes of one of its positions: 1 for a file, 2 for the add buffer.</param>
    /// <param name="origin">The position where its text starts, after a byte order mark.</param>
    private protected TextSource(TextCodec codec, int unitSize, long origin)
    {
        Codec = codec;
        UnitSize = unitSize;
        Origin = origin;
    }

    /// <summary>The codec of the source's bytes.</summary>
    public TextCodec Codec { get; }

    /// <summary>The bytes of one position: 1 for a file, 2 for the add buffer.</summary>
    public int UnitSize { get; }

    /// <summary>The position where the text starts: after the byte order mark of a file.</summary>
    public long Origin { get; }

    /// <summary>The positions of the source, the mark included.</summary>
    public long Length => Bytes.Length / UnitSize;

    /// <summary>The source's bytes.</summary>
    internal abstract IByteSource Bytes { get; }

    /// <summary>The source's index.</summary>
    internal SourceIndex Index { get; private protected set; } = null!;

    /// <summary>The positions one code unit takes: 2 for a UTF-16 file, else 1.</summary>
    internal int PositionsPerUnit => Codec.UnitBytes / UnitSize;

    /// <summary>Reads the bytes of a range of positions.</summary>
    /// <param name="position">The first position.</param>
    /// <param name="destination">Filled whole; its length is a whole number of positions.</param>
    internal void Read(long position, Span<byte> destination) => Bytes.Read(position * UnitSize, destination);
}
