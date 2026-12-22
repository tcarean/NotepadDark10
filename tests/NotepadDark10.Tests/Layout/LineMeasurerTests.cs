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

using System.Globalization;
using System.Text;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using Xunit;

namespace NotepadDark10.Tests.Layout;

/// <summary>
/// <see cref="LineMeasurer"/> and <see cref="LongLineMap"/> against <see cref="RowLayout"/> on the
/// same text, in the widths of <see cref="FixedMeasurer"/>: the walk places every character where
/// the layout of the whole line does.
/// </summary>
public class LineMeasurerTests
{
    /// <summary>What the random lines are made of: plain text, tabs, simple letters of other scripts, and what is shaped together.</summary>
    private static readonly string[] Pieces =
    [
        "abc ", "word ", "\t", "é", "Ωμέγα ", "Привет ", "שלום ", "مرحبا 123 ", "e\u0301", "x\u0303y", "中文",
        "\U0001F600", "\U0001F44D\U0001F3FB", "\u00A0", "a\u200Db", "`", "\0", "\u0640", "\u3000", "한국어",
        "\u0915\u094D\u0937", "1\u20E3", "\u202Ezy", "\u00AD",
    ];

    private readonly FixedMeasurer measurer = new();

    /// <summary>A line of random pieces, now and then a run of plain letters thousands long.</summary>
    private static string RandomLine(int seed, int length)
    {
        Random random = new(seed);
        StringBuilder line = new();
        while (line.Length < length)
        {
            line.Append(random.Next(20) == 0 ? new string(random.Next(2) == 0 ? 'a' : 'm', random.Next(1, 300)) : Pieces[random.Next(Pieces.Length)]);
        }

        return line.ToString();
    }

    /// <summary>The places of a line where the caret can stand: between its text elements.</summary>
    private static List<int> Stops(string line)
    {
        List<int> stops = [0];
        for (int i = 0; i < line.Length;)
        {
            i += StringInfo.GetNextTextElementLength(line.AsSpan(i));
            stops.Add(i);
        }

        return stops;
    }

    /// <summary>Where a place of the walk stands in the layout: the left edge of the stretch that starts there, or of the character in a run of simple ones.</summary>
    private static long PlaceX(RowLayout row, long index) =>
        index == row.Text.Length ? row.Width
        : row.Segments.First(s => s.End > index) is { } segment && segment.Start == index ? segment.X
        : row.XOf((int)index);

    private static TextDocument Typed(string line)
    {
        Editor editor = new(TextDocument.CreateEmpty(1252));
        editor.TypeText(line);
        return editor.Document;
    }

    /// <summary>The documents a line is read from: a UTF-8 file, a UTF-16 file and typed text.</summary>
    private static IEnumerable<(TextDocument Doc, Func<int, long> Offset)> Documents(string line)
    {
        yield return (Docs.FromUtf8(line), i => Encoding.UTF8.GetByteCount(line.AsSpan(0, i)));
        yield return (Docs.FromBytes(Encoding.Unicode.GetBytes(line), TextEncodingKind.Utf16LE), i => 2L * i);
        yield return (Typed(line), i => i);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    public void TheWalk_PlacesEveryCharacterAsTheLayoutOfTheWholeLine(int seed, bool proportional)
    {
        FixedMeasurer measurer = new() { Proportional = proportional };
        string line = RandomLine(seed, 20_000);
        RowLayout row = new(line, measurer, 0, cappedRuns: true);
        List<int> stops = Stops(line);
        Random random = new(seed);
        foreach ((TextDocument doc, Func<int, long> offsetOf) in Documents(line))
        {
            DocumentReader reader = new(doc);
            LongLineMap map = LongLineMap.Build(reader, measurer, 0, doc.Length, null, default);
            Assert.Equal(new LinePlace(doc.Length, line.Length, row.Width), map.End);
            Assert.True(map.Checkpoints.Count > 1, "the runs shaped together end a chunk");
            foreach (LinePlace place in map.Checkpoints)
            {
                Assert.Equal(offsetOf((int)place.Index), place.Offset);
                Assert.Equal(PlaceX(row, (int)place.Index), place.X);
            }

            LineMeasurer walker = new(reader, measurer);
            for (int k = 0; k < 1000; k++)
            {
                int stop = stops[random.Next(stops.Count)];
                LinePlace from = map.AtOrBefore(offsetOf(stop));
                LinePlace at = walker.Walk(from, doc.Length, WalkTo.Offset, offsetOf(stop), out LinePlace next);
                Assert.InRange(stop, at.Index, Math.Max(at.Index, next.Index - 1));
                Assert.Equal((offsetOf((int)at.Index), PlaceX(row, (int)at.Index)), (at.Offset, at.X));
                Assert.Equal((offsetOf((int)next.Index), PlaceX(row, (int)next.Index)), (next.Offset, next.X));

                long x = random.NextInt64(row.Width + 20);
                at = walker.Walk(map.AtOrBeforeX(x), doc.Length, WalkTo.X, x, out next);
                Assert.True(at.X <= x && (x < next.X || next.Index == line.Length), $"{x} is not in {at.X} to {next.X}");
                Assert.Equal((offsetOf((int)next.Index), PlaceX(row, (int)next.Index)), (next.Offset, next.X));
            }
        }
    }

    /// <summary>A chunk of 64 KiB ends inside a UTF-8 sequence, inside a run shaped together, and inside a pair.</summary>
    [Fact]
    public void AChunkCutInsideACharacterOrARun_GoesOnAsTheWholeLine()
    {
        string line = new string('a', 65_535) + "€" + new string('b', 65_536 - 2 - 50) + new string('ש', 100)
            + new string('c', 65_536 - 102) + "\U0001F600" + "\t" + new string('d', 100);
        RowLayout row = new(line, measurer, 0, cappedRuns: true);
        foreach ((TextDocument doc, Func<int, long> offsetOf) in Documents(line))
        {
            LongLineMap map = LongLineMap.Build(new DocumentReader(doc), measurer, 0, doc.Length, null, default);
            Assert.Equal(new LinePlace(doc.Length, line.Length, row.Width), map.End);
            Assert.All(map.Checkpoints, p => Assert.Equal((offsetOf((int)p.Index), PlaceX(row, (int)p.Index)), (p.Offset, p.X)));
        }
    }

    /// <summary>
    /// Chunks of plain ASCII are counted without being decoded; the last character of each is
    /// left to the next chunk, as a mark there makes it part of a run shaped together.
    /// </summary>
    [Theory]
    [InlineData(65_535)]
    [InlineData(65_536)]
    [InlineData(131_071)]
    [InlineData(131_072)]
    public void PlainChunks_LeaveTheirLastCharacterToWhatFollows(int plain)
    {
        string line = new string('a', plain) + "\u0301" + new string('b', 40) + "\t" + new string('c', 70_000);
        RowLayout row = new(line, measurer, 0, cappedRuns: true);
        foreach ((TextDocument doc, Func<int, long> offsetOf) in Documents(line))
        {
            LongLineMap map = LongLineMap.Build(new DocumentReader(doc), measurer, 0, doc.Length, null, default);
            Assert.Equal(new LinePlace(doc.Length, line.Length, row.Width), map.End);
            Assert.All(map.Checkpoints, p => Assert.Equal((offsetOf((int)p.Index), PlaceX(row, p.Index)), (p.Offset, p.X)));

            LineMeasurer walker = new(new DocumentReader(doc), measurer);
            foreach (int index in new[] { 0, 1, plain - 2, plain - 1, plain + 1, plain + 41, line.Length - 1 })
            {
                LinePlace at = walker.Walk(map.AtOrBefore(offsetOf(index)), doc.Length, WalkTo.Offset, offsetOf(index), out LinePlace next);
                Assert.InRange(index, at.Index, next.Index - 1);
                Assert.Equal((offsetOf((int)at.Index), PlaceX(row, at.Index)), (at.Offset, at.X));
                Assert.Equal((offsetOf((int)next.Index), PlaceX(row, next.Index)), (next.Offset, next.X));

                long x = PlaceX(row, index) + 3;
                at = walker.Walk(map.AtOrBeforeX(x), doc.Length, WalkTo.X, x, out next);
                Assert.True(at.X <= x && x < next.X, $"{x} is not in {at.X} to {next.X}");
            }
        }
    }

    /// <summary>A walk from a place a map keeps, after the text before the line changed, still counts from the line's start.</summary>
    [Fact]
    public void AMap_KeepsItsPlacesFromTheLinesStart()
    {
        string line = RandomLine(7, 200_000);
        TextDocument doc = Docs.FromUtf8("first\r\n" + line + "\r\nlast");
        LongLineMap map = LongLineMap.Build(new DocumentReader(doc), measurer, 7, 7 + Encoding.UTF8.GetByteCount(line), null, default);
        LongLineMap alone = LongLineMap.Build(new DocumentReader(Docs.FromUtf8(line)), measurer, 0, Encoding.UTF8.GetByteCount(line), null, default);
        Assert.Equal(alone.Checkpoints, map.Checkpoints);
        Assert.Equal(alone.End, map.End);

        LongLineMap resumed = LongLineMap.Build(new DocumentReader(doc), measurer, 7, 7 + Encoding.UTF8.GetByteCount(line), map.Before(150_000, 1024), default);
        Assert.Equal(map.Checkpoints, resumed.Checkpoints);
        Assert.Equal(map.End, resumed.End);
    }

    /// <summary>A line of plain ASCII in a font of one width is counted, not added up, and keeps a place every 64 KiB.</summary>
    [Fact]
    public void PlainText_KeepsAPlaceEvery64KiB()
    {
        TextDocument doc = Docs.FromUtf8(new string('a', 1 << 20));
        LongLineMap map = LongLineMap.Build(new DocumentReader(doc), measurer, 0, doc.Length, null, default);
        Assert.Equal(new LinePlace(1 << 20, 1 << 20, 8 << 20), map.End);
        Assert.InRange(map.Checkpoints.Count, 16, 17);
        Assert.All(map.Checkpoints.Zip(map.Checkpoints.Skip(1)), p => Assert.InRange(p.Second.Offset - p.First.Offset, 60_000, 65_536));
    }
}
