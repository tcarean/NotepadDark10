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

using System.Text;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// <see cref="SourceIndex"/> against a naive count: seeded random text with CR, LF and CR LF,
/// some of them across the edges of the index's 64 KiB blocks, in UTF-8, UTF-16 and ANSI.
/// </summary>
public class SourceIndexTests
{
    /// <summary>A text, its bytes in a file, and where each of its characters starts there.</summary>
    private sealed record Sample(string Text, byte[] Bytes, long[] Starts, FileText File);

    private static readonly string[] Pool = ["a", "b", " ", "é", "п", "中", "😀", "\r", "\n", "\r\n", "x"];

    /// <summary>
    /// A random text of about <paramref name="chars"/> characters whose bytes put a CR at the end
    /// of every block and an LF at the start of the next, written in <paramref name="kind"/>.
    /// </summary>
    private static Sample Make(int seed, int chars, TextEncodingKind kind)
    {
        Random random = new(seed);
        TextCodec codec = TextCodec.For(kind, 1252);
        int mark = kind == TextEncodingKind.Utf16LE ? 2 : 0;
        StringBuilder text = new();
        List<long> starts = [];
        List<byte> bytes = [];
        if (mark > 0)
        {
            bytes.AddRange([0xFF, 0xFE]);
        }

        byte[] scratch = new byte[16];
        while (text.Length < chars)
        {
            string piece = Pool[random.Next(Pool.Length)];
            if (kind == TextEncodingKind.Ansi && piece is "п" or "中" or "😀")
            {
                piece = "é";
            }

            long next = bytes.Count;
            long blockEnd = ((next - mark) / SourceIndex.BlockSize + 1) * SourceIndex.BlockSize + mark;
            int unit = kind == TextEncodingKind.Utf16LE ? 2 : 1;
            if (blockEnd - next == unit && random.Next(2) == 0)
            {
                piece = "\r\n";
            }

            foreach (string c in piece.EnumerateRunes().Select(r => r.ToString()))
            {
                starts.Add(bytes.Count);
                int n = codec.Encode(c, scratch);
                bytes.AddRange(scratch.AsSpan(0, n).ToArray());
                text.Append(c);
            }
        }

        starts.Add(bytes.Count);
        byte[] all = [.. bytes];
        FileText file = new(new MemoryByteSource(all), codec, kind, mark);
        file.Scan(long.MaxValue);
        return new Sample(text.ToString(), all, [.. starts], file);
    }

    /// <summary>Line breaks in a text standing alone: every CR LF, LF and CR is one.</summary>
    private static long NaiveBreaks(string s)
    {
        long n = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\r' || (s[i] == '\n' && (i == 0 || s[i - 1] != '\r')))
            {
                n++;
            }
        }

        return n;
    }

    [Theory]
    [InlineData(TextEncodingKind.Utf8, 1)]
    [InlineData(TextEncodingKind.Utf8, 2)]
    [InlineData(TextEncodingKind.Utf16LE, 3)]
    [InlineData(TextEncodingKind.Ansi, 4)]
    public void Summaries_OfRandomRanges_MatchANaiveCount(TextEncodingKind kind, int seed)
    {
        Sample s = Make(seed, 200_000, kind);
        Random random = new(seed + 100);
        string[] runes = s.Text.EnumerateRunes().Select(r => r.ToString()).ToArray();
        int[] charStart = new int[runes.Length + 1];
        for (int i = 0; i < runes.Length; i++)
        {
            charStart[i + 1] = charStart[i] + runes[i].Length;
        }

        for (int t = 0; t < 500; t++)
        {
            int a = random.Next(runes.Length + 1);
            int b = random.Next(runes.Length + 1);
            (a, b) = (Math.Min(a, b), Math.Max(a, b));
            if (t % 5 == 0)
            {
                a = Math.Max(0, Array.FindIndex(s.Starts, x => x >= ((s.Starts[a] / SourceIndex.BlockSize) + 1) * SourceIndex.BlockSize) - 1);
                a = Math.Min(a, b);
            }

            string range = s.Text[charStart[a]..charStart[b]];
            Assert.True(s.File.Index.TrySummarize(s.Starts[a], s.Starts[b] - s.Starts[a], out Summary sum));
            Assert.Equal(s.Starts[b] - s.Starts[a], sum.Length);
            Assert.Equal(NaiveBreaks(range), sum.LineBreaks);
            Assert.Equal(range.Length, sum.Utf16Length);
            Assert.Equal(range.Length > 0 && range[0] == '\n', sum.StartsWithLF);
            Assert.Equal(range.Length > 0 && range[^1] == '\r', sum.EndsWithCR);
        }
    }

    [Theory]
    [InlineData(TextEncodingKind.Utf8, 5)]
    [InlineData(TextEncodingKind.Utf16LE, 6)]
    public void TheNthLineBreak_IsFoundWhereANaiveSearchFindsIt(TextEncodingKind kind, int seed)
    {
        Sample s = Make(seed, 150_000, kind);
        string[] runes = s.Text.EnumerateRunes().Select(r => r.ToString()).ToArray();
        List<long> lineStarts = [];
        for (int i = 0; i < runes.Length; i++)
        {
            bool crlf = runes[i] == "\r" && i + 1 < runes.Length && runes[i + 1] == "\n";
            if (runes[i] == "\r" && !crlf)
            {
                lineStarts.Add(s.Starts[i + 1]);
            }
            else if (runes[i] == "\n")
            {
                lineStarts.Add(s.Starts[i + 1]);
            }
        }

        long origin = s.Starts[0];
        long length = s.Starts[^1] - origin;
        for (int n = 1; n <= lineStarts.Count; n += Math.Max(1, lineStarts.Count / 300))
        {
            Assert.True(s.File.Index.TryFindLineBreak(origin, length, n, precededByCR: false, out long position));
            Assert.Equal(lineStarts[n - 1], position);
        }

        Assert.False(s.File.Index.TryFindLineBreak(origin, length, lineStarts.Count + 1, precededByCR: false, out _));
    }

    [Fact]
    public void AnLfAfterACrOutsideTheRange_CountsInTheRangeAlone_AndNotInThePrefix()
    {
        byte[] bytes = "a\r\nb"u8.ToArray();
        FileText file = new(new MemoryByteSource(bytes), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        file.Scan(long.MaxValue);
        Assert.True(file.Index.TrySummarize(2, 2, out Summary tail));
        Assert.Equal(1, tail.LineBreaks);
        Assert.True(tail.StartsWithLF);
        Assert.True(file.Index.TrySummarize(0, 4, out Summary whole));
        Assert.Equal(1, whole.LineBreaks);
        Assert.False(file.Index.TryFindLineBreak(2, 2, 1, precededByCR: true, out _));
        Assert.True(file.Index.TryFindLineBreak(2, 2, 1, precededByCR: false, out long afterLf));
        Assert.Equal(3, afterLf);
    }

    [Fact]
    public void ARangeBeyondTheScan_IsNotKnownYet()
    {
        byte[] bytes = new byte[5 * SourceIndex.BlockSize];
        Array.Fill(bytes, (byte)'a');
        FileText file = new(new MemoryByteSource(bytes), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        file.Scan(2 * SourceIndex.BlockSize);
        Assert.True(file.Index.TrySummarize(0, 2 * SourceIndex.BlockSize, out _));
        Assert.False(file.Index.TrySummarize(0, (2 * SourceIndex.BlockSize) + 1, out Summary partial));
        Assert.Equal(-1, partial.LineBreaks);
        Assert.Equal((2 * SourceIndex.BlockSize) + 1, partial.Length);
    }
}
