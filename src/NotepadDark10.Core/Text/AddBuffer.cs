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

using System.Runtime.InteropServices;

namespace NotepadDark10.Core.Text;

/// <summary>
/// Everything typed, pasted or put in by Replace, as UTF-16 appended in chunks that never move.
/// One thread appends (the UI thread); any thread reads what was appended before a snapshot was
/// taken. Its index is counted as text is appended.
/// </summary>
public sealed class AddBuffer : TextSource
{
    /// <summary>The UTF-16 code units of a chunk.</summary>
    private const int ChunkChars = 32 * 1024;

    /// <summary>The bytes of the chunks, as the index and the readers see them.</summary>
    private readonly ChunkBytes bytes;

    /// <summary>Makes an empty add buffer.</summary>
    /// <param name="ansi">The ANSI code page's codec, whose size of the typed text the index keeps (R-052).</param>
    public AddBuffer(TextCodec ansi)
        : base(TextCodec.AddBuffer, unitSize: 2, origin: 0)
    {
        bytes = new ChunkBytes();
        Index = new SourceIndex(this, ansi, 0);
    }

    /// <inheritdoc/>
    internal override IByteSource Bytes => bytes;

    /// <summary>Appends text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The position of its first code unit in the buffer.</returns>
    public long Append(ReadOnlySpan<char> text)
    {
        long start = bytes.Append(text);
        Index.Extend(MemoryMarshal.AsBytes(text), isEnd: true);
        Index.Publish();
        return start;
    }

    /// <summary>The chunks, read as bytes.</summary>
    private sealed class ChunkBytes : IByteSource
    {
        /// <summary>The chunks; replaced whole when a chunk is added, so a reader's copy stays valid.</summary>
        private volatile char[][] chunks = [];

        /// <summary>The code units appended; read and written with <see cref="Volatile"/>.</summary>
        private long length;

        /// <inheritdoc/>
        public long Length => Volatile.Read(ref length) * 2;

        /// <summary>Copies text after what is there, then publishes the new length.</summary>
        /// <param name="text">The text.</param>
        /// <returns>Where it starts, in code units.</returns>
        public long Append(ReadOnlySpan<char> text)
        {
            long start = length;
            long at = start;
            while (!text.IsEmpty)
            {
                int chunk = (int)(at / ChunkChars);
                if (chunk == chunks.Length)
                {
                    chunks = [.. chunks, new char[ChunkChars]];
                }

                int within = (int)(at % ChunkChars);
                int take = Math.Min(text.Length, ChunkChars - within);
                text[..take].CopyTo(chunks[chunk].AsSpan(within));
                text = text[take..];
                at += take;
            }

            Volatile.Write(ref length, at);
            return start;
        }

        /// <inheritdoc/>
        public void Read(long offset, Span<byte> destination)
        {
            char[][] all = chunks;
            while (!destination.IsEmpty)
            {
                int chunk = (int)(offset / (ChunkChars * 2));
                int within = (int)(offset % (ChunkChars * 2));
                ReadOnlySpan<byte> source = MemoryMarshal.AsBytes(all[chunk].AsSpan())[within..];
                int take = Math.Min(source.Length, destination.Length);
                source[..take].CopyTo(destination);
                destination = destination[take..];
                offset += take;
            }
        }
    }
}
