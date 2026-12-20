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

namespace NotepadDark10.Core.Editing;

/// <summary>
/// Writes a text in an encoding: its byte order mark, then the pieces in order, 1 MiB at a time.
/// A piece already in that encoding is copied byte for byte, so that its invalid sequences stay
/// as they were (R-028); anything else is decoded and encoded. Small pieces, of which a Replace All
/// can leave millions, are gathered and written together. It also says where given positions of the
/// text come to lie in what it wrote.
/// </summary>
/// <param name="document">The text.</param>
/// <param name="encoding">The encoding to write.</param>
/// <param name="stream">Where the bytes go.</param>
/// <param name="marks">Positions of the text to follow, in any order.</param>
/// <param name="wrote">Called after each block with the bytes written so far; null for none.</param>
internal sealed class EncodedTextWriter(
    TextDocument document, TextEncodingKind encoding, Stream stream, IReadOnlyList<long> marks, Action<long>? wrote)
{
    /// <summary>The bytes copied, or the characters encoded, at a time.</summary>
    private const int Block = 1 << 20;

    /// <summary>The codec written in.</summary>
    private readonly TextCodec codec = TextCodec.For(encoding, document.AnsiCodePage);

    /// <summary>The indexes of the marks, by rising position.</summary>
    private readonly int[] order = [.. Enumerable.Range(0, marks.Count).OrderBy(i => marks[i])];

    /// <summary>How many of <see cref="order"/> have their place.</summary>
    private int placed;

    /// <summary>The bytes of the blocks, made on first use.</summary>
    private byte[] bytes = [];

    /// <summary>The characters to encode: first the high surrogate held back, then those just read.</summary>
    private char[] chars = [];

    /// <summary>1 while a high surrogate waits at the start of <see cref="chars"/> for its other half, which may be in the next piece.</summary>
    private int held;

    /// <summary>The bytes gathered for the next write, made on first use.</summary>
    private byte[] gathered = [];

    /// <summary>How many of <see cref="gathered"/> wait to be written.</summary>
    private int waiting;

    /// <summary>The bytes written, the byte order mark and those still gathered included.</summary>
    public long Written { get; private set; }

    /// <summary>For each mark, its position in the text written, counted in bytes after the byte order mark.</summary>
    public long[] Positions { get; } = new long[marks.Count];

    /// <summary>
    /// For each mark, whether it was between the halves of a surrogate pair that an edit brought
    /// together and that were encoded as one character: its position is then that character's start.
    /// </summary>
    public bool[] InsidePair { get; } = new bool[marks.Count];

    /// <summary>The size of a text in an encoding, its byte order mark included, found by encoding it.</summary>
    /// <param name="document">The text.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>The bytes.</returns>
    public static long CountBytes(TextDocument document, TextEncodingKind encoding)
    {
        EncodedTextWriter writer = new(document, encoding, Stream.Null, [], null);
        writer.Write();
        return writer.Written;
    }

    /// <summary>Writes the whole text.</summary>
    public void Write()
    {
        Put(encoding.Mark());
        DocumentReader reader = new(document);
        foreach ((Piece piece, long start) in document.Tree.PiecesFrom(0))
        {
            TextSource source = document.Tree.Sources.Get(piece.Source);
            if (ReferenceEquals(source.Codec, codec))
            {
                Release();
                Copy(source, piece, start);
            }
            else
            {
                Encode(reader, start, start + piece.Length);
            }
        }

        Release();
        Place(long.MaxValue, _ => TextWritten);
        WriteGathered();
    }

    /// <summary>The bytes written after the byte order mark.</summary>
    private long TextWritten => Written - encoding.Mark().Length;

    /// <summary>Copies a piece byte for byte.</summary>
    /// <param name="source">Its source, in the encoding written.</param>
    /// <param name="piece">The piece.</param>
    /// <param name="start">Its position in the text.</param>
    private void Copy(TextSource source, in Piece piece, long start)
    {
        long end = piece.End;
        if (start + piece.Length < document.Length)
        {
            // The odd last byte of a UTF-16 file is no character: with text after it, it would
            // put every unit of that text off the grid.
            end -= (end - source.Origin) % source.PositionsPerUnit;
        }

        long origin = TextWritten;
        long size = (end - piece.Start) * source.UnitSize;
        Place(start + piece.Length, mark => origin + Math.Min((mark - start) * source.UnitSize, size));
        if (bytes.Length < Block)
        {
            bytes = new byte[Block];
        }

        for (long at = piece.Start; at < end;)
        {
            int take = (int)Math.Min(Block / source.UnitSize, end - at);
            Span<byte> block = bytes.AsSpan(0, take * source.UnitSize);
            source.Read(at, block);
            Put(block);
            at += take;
        }
    }

    /// <summary>Decodes and encodes a range of the text.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    private void Encode(DocumentReader reader, long from, long to)
    {
        if (chars.Length == 0)
        {
            chars = new char[Block + 1];
        }

        long at = from;
        while (at < to)
        {
            if (held == 1 && placed < order.Length && marks[order[placed]] == at)
            {
                if (IsLowSurrogateAt(reader, at))
                {
                    for (int i = placed; i < order.Length && marks[order[i]] == at; i++)
                    {
                        InsidePair[order[i]] = true;
                    }
                }
                else
                {
                    // The mark is after a lone high surrogate: that is written first.
                    Release();
                }
            }

            Place(at + 1, _ => TextWritten);
            long limit = placed < order.Length ? Math.Min(to, marks[order[placed]]) : to;
            int count = held + reader.ReadChars(at, limit, chars.AsSpan(held, Block), out long end);
            if (end == at)
            {
                break;
            }

            at = end;
            held = count > 0 && char.IsHighSurrogate(chars[count - 1]) ? 1 : 0;
            char last = count > 0 ? chars[count - 1] : '\0';
            EncodeBlock(chars.AsSpan(0, count - held));
            chars[0] = held == 1 ? last : chars[0];
        }
    }

    /// <summary>Whether the text goes on with the second half of a surrogate pair.</summary>
    /// <param name="reader">The text.</param>
    /// <param name="at">The position.</param>
    /// <returns>True for a low surrogate.</returns>
    private static bool IsLowSurrogateAt(DocumentReader reader, long at)
    {
        Span<char> one = stackalloc char[1];
        return reader.ReadChars(at, one, out _) == 1 && char.IsLowSurrogate(one[0]);
    }

    /// <summary>Writes the high surrogate held back, whose other half did not come.</summary>
    private void Release()
    {
        if (held == 1)
        {
            held = 0;
            EncodeBlock(chars.AsSpan(0, 1));
        }
    }

    /// <summary>Encodes characters and writes them.</summary>
    /// <param name="text">At most <see cref="Block"/> characters.</param>
    private void EncodeBlock(ReadOnlySpan<char> text)
    {
        int size = codec.GetByteCount(text);
        if (bytes.Length < size)
        {
            bytes = new byte[size];
        }

        Put(bytes.AsSpan(0, codec.Encode(text, bytes.AsSpan(0, size))));
    }

    /// <summary>Takes bytes to write: gathers them, and writes what is gathered when they do not fit beside it.</summary>
    /// <param name="block">The bytes.</param>
    private void Put(ReadOnlySpan<byte> block)
    {
        if (waiting + block.Length > Block)
        {
            WriteGathered();
        }

        Written += block.Length;
        if (block.Length >= Block)
        {
            stream.Write(block);
            wrote?.Invoke(Written);
            return;
        }

        if (gathered.Length == 0)
        {
            gathered = new byte[Block];
        }

        block.CopyTo(gathered.AsSpan(waiting));
        waiting += block.Length;
    }

    /// <summary>Writes the bytes gathered, if any, and reports them.</summary>
    private void WriteGathered()
    {
        if (waiting > 0)
        {
            stream.Write(gathered.AsSpan(0, waiting));
            waiting = 0;
            wrote?.Invoke(Written);
        }
    }

    /// <summary>Gives the marks before a position of the text their place.</summary>
    /// <param name="before">The position.</param>
    /// <param name="place">The place of a mark, by its position in the text.</param>
    private void Place(long before, Func<long, long> place)
    {
        while (placed < order.Length && marks[order[placed]] < before)
        {
            Positions[order[placed]] = place(marks[order[placed]]);
            placed++;
        }
    }
}
