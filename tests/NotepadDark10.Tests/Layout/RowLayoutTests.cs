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
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using Xunit;

namespace NotepadDark10.Tests.Layout;

/// <summary><see cref="RowLayout"/> and <see cref="CharClass"/>, in the widths of <see cref="FixedMeasurer"/>.</summary>
public class RowLayoutTests
{
    private readonly FixedMeasurer measurer = new();

    private RowLayout Row(string text) => new(text, measurer);

    [Fact]
    public void R041_AfterACharacterAndATab_TheTextGoesOnInTheNinthCell()
    {
        RowLayout row = Row("a\tb");
        Assert.Equal(64, row.XOf(2));
        Assert.Equal(72, row.Width);
    }

    [Theory]
    [InlineData(0, 64)]
    [InlineData(7, 64)]
    [InlineData(8, 128)]
    [InlineData(9, 128)]
    public void R041_ATab_EndsAtTheNextStop(int charactersBefore, int x)
    {
        Assert.Equal(x, Row(new string('a', charactersBefore) + "\t").Width);
    }

    [Fact]
    public void AnEmptyRow_HasOneStopAtItsOrigin()
    {
        RowLayout row = Row(string.Empty);
        Assert.Equal(0, row.Width);
        Assert.Equal(0, row.XOf(0));
        Assert.Equal(0, row.IndexAt(50));
        Assert.Empty(row.Segments);
    }

    [Theory]
    [InlineData(-30, 0)]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(11, 1)]
    [InlineData(12, 2)]
    [InlineData(24, 3)]
    [InlineData(5_000_000_000, 3)]
    public void IndexAt_GivesTheNearerStop_TheLaterOneAtHalfACell(long x, int index)
    {
        Assert.Equal(index, Row("abc").IndexAt(x));
    }

    [Theory]
    [InlineData(31, 0)]
    [InlineData(32, 1)]
    public void IndexAt_HalvesATabToo(long x, int index)
    {
        Assert.Equal(index, Row("\tb").IndexAt(x));
    }

    [Fact]
    public void ACombiningMark_IsMeasuredWithItsBase_AndIsNoStop()
    {
        RowLayout row = Row("abe\u0301c");
        Assert.Equal(["e\u0301"], measurer.ComplexRuns);
        Assert.Equal(
            [(RowSegmentKind.Simple, 0, 2, 0), (RowSegmentKind.Complex, 2, 2, 16), (RowSegmentKind.Simple, 4, 1, 26)],
            row.Segments.Select(s => (s.Kind, s.Start, s.Length, s.X)));
        Assert.Equal(34, row.Width);
        Assert.Equal(2, row.IndexAt(20));
        Assert.Equal(4, row.IndexAt(21));
    }

    [Fact]
    public void ASurrogatePair_IsOneStop()
    {
        RowLayout row = Row("\U0001F600b");
        Assert.Equal(0, row.IndexAt(4));
        Assert.Equal(2, row.IndexAt(5));
        Assert.Equal(10, row.XOf(2));
    }

    [Fact]
    public void RightToLeftWords_AreMeasuredTogetherWithWhatPartsThem()
    {
        Row("a \u05D0\u05D1 \u05D2, b");
        Assert.Equal(["\u05D0\u05D1 \u05D2"], measurer.ComplexRuns);
    }

    /// <summary>
    /// A number after such a word stands left of it, with what parts them and the signs that
    /// belong to the number; what follows the number does not (UAX #9, N1 and W5).
    /// </summary>
    [Theory]
    [InlineData("\u05D0\u05D1 123", "\u05D0\u05D1 123")]
    [InlineData("\u05D0\u05D1 123 abc", "\u05D0\u05D1 123")]
    [InlineData("a \u05D0\u05D1 45, b", "\u05D0\u05D1 45")]
    [InlineData("\u05D0\u05D1 (1,5 2) b", "\u05D0\u05D1 (1,5 2")]
    [InlineData("\u05D0\u05D1 50%. b", "\u05D0\u05D1 50%")]
    [InlineData("\u05D0\u05D1 $5 \u05D2!", "\u05D0\u05D1 $5 \u05D2")]
    [InlineData("12 \u05D0\u05D1, b 3", "\u05D0\u05D1")]
    [InlineData("\u05D0\u05D1\t12", "\u05D0\u05D1")]
    [InlineData("1 \u0661\u0662:3", "\u0661\u0662")]
    public void ANumberAfterARightToLeftWord_IsMeasuredWithIt(string text, string run)
    {
        Row(text);
        Assert.Equal([run], measurer.ComplexRuns);
    }

    /// <summary>What is not written from right to left stands right of such words, unless another of them or a number follows it.</summary>
    [Theory]
    [InlineData("\u05D0\u05D1 \U0001F600", "\u05D0\u05D1", "\U0001F600")]
    [InlineData("\u05D0\u05D1\U0001F600 b", "\u05D0\u05D1", "\U0001F600")]
    [InlineData("\u05D0\u05D1 \u0E01\u0E02 \u05D2", "\u05D0\u05D1", "\u0E01\u0E02 \u05D2")]
    [InlineData("\u05D0\u05D1 3 \U0001F600\t4", "\u05D0\u05D1 3", "\U0001F600")]
    [InlineData("\u05D0\u05D1 \U0001F600, \u05D2 b", "\u05D0\u05D1 \U0001F600, \u05D2")]
    [InlineData("\u05D0\u05D1 \U0001F600 45 b", "\u05D0\u05D1 \U0001F600 45")]
    [InlineData("\u05D0\u05D1\u05B0 \u0661", "\u05D0\u05D1\u05B0 \u0661")]
    [InlineData("\u05D0\U0001F3FD b", "\u05D0\U0001F3FD")]
    [InlineData("\u05D0 !\u200F b", "\u05D0 !\u200F")]
    [InlineData("\u05D3\u05D2 X\u200F+5", "\u05D3\u05D2 X\u200F+5")]
    [InlineData("\u05E9\u05DC \U0001F600 X\u200F", "\u05E9\u05DC", "\U0001F600 X\u200F")]
    [InlineData("\u05D0\U0001D400\u200F+0", "\u05D0\U0001D400\u200F+0")]
    [InlineData("\u05D3 \u00E9\u200F (2) b", "\u05D3 \u00E9\u200F (2")]
    public void AnEmojiAfterARightToLeftWord_IsMeasuredApart(string text, params string[] runs)
    {
        Row(text);
        Assert.Equal(runs, measurer.ComplexRuns);
    }

    /// <summary>A row of such words is then measured once, and drawn once, instead of twice for each word.</summary>
    [Fact]
    public void ComplexWords_AreOneRunWithWhatPartsThem()
    {
        Row("a \u0E01\u0E02, (\u0E03) 12 \u0E04 b\t\u0905 c \u0906");
        Assert.Equal(["\u0E01\u0E02, (\u0E03) 12 \u0E04", "\u0905", "\u0906"], measurer.ComplexRuns);
    }

    /// <summary>What is one text element, so that the caret passes it in one step, is never in two segments.</summary>
    [Theory]
    [InlineData("a\u304B\uFF9Eb", "\u304B\uFF9E")]
    [InlineData("a\uAC00\u11A8b", "\uAC00\u11A8")]
    [InlineData("a\u1100\uAC00b", "\u1100\uAC00")]
    [InlineData("\u0600a b", "\u0600a")]
    [InlineData("\u0D4Ea b", "\u0D4Ea")]
    [InlineData("a1\u0E33b", "1\u0E33")]
    [InlineData("\U0001F642\u200D\u2194b", "\U0001F642\u200D\u2194")]
    [InlineData("\u845B\U000E0100\u57CE", "\u845B\U000E0100")]
    [InlineData("a\U000110BD1b", "\U000110BD1")]
    [InlineData("\u0600\U0001F468\u200D\U0001F469a", "\u0600\U0001F468\u200D\U0001F469")]
    public void ATextElement_IsMeasuredWhole(string text, string run)
    {
        RowLayout row = Row(text);
        Assert.Equal([run], measurer.ComplexRuns);
        int[] stops = [.. System.Globalization.StringInfo.ParseCombiningCharacters(text), text.Length];
        Assert.All(Enumerable.Range(-5, row.Width + 10), x => Assert.Contains(row.IndexAt(x), stops));
    }

    /// <summary>
    /// WPF can leave a pixel between two signs written from right to left; a click there goes to
    /// the caret stop beside it, and not to the run's start, which stands at its far end.
    /// </summary>
    [Fact]
    public void AClickBetweenTwoSigns_GoesToTheStopBesideIt()
    {
        RowLayout row = new("\u05D0\u05D1\u05D2\u05D3", new GapMeasurer());
        Assert.Equal((21, 31), row.ExtentOf(1, 2));
        Assert.Equal((10, 20), row.ExtentOf(2, 3));
        Assert.Equal(2, row.IndexAt(20));
        Assert.Equal(4, row.IndexAt(-5));
    }

    /// <summary>It shows as a hyphen, and not as nothing like the other format characters.</summary>
    [Fact]
    public void ASoftHyphen_CountsInTheLongestLine()
    {
        Assert.Equal(8 * 3, LineWidths.Longest(new DocumentReader(Docs.FromUtf8("a\u00ADb\r\na")), measurer));
    }

    /// <summary>Measuring each of the thousands of ideographs of a text takes seconds in WPF.</summary>
    [Fact]
    public void TheLongestLine_IsFoundWithoutMeasuringEachIdeograph()
    {
        string ideographs = new([.. Enumerable.Range(0x4E00, 3000).Concat(Enumerable.Range(0xAC00, 3000)).Select(c => (char)c)]);
        DocumentReader reader = new(Docs.FromUtf8("abc\r\n" + ideographs));
        Assert.Equal(6000 * 8, LineWidths.Longest(reader, measurer));
        Assert.True(measurer.SimpleMeasured.Count < 10, $"{measurer.SimpleMeasured.Count} characters were measured");
    }

    /// <summary>Every character complex, 10 px wide and written from right to left, with a pixel left between the second and the third.</summary>
    private sealed class GapMeasurer : ITextMeasurer
    {
        public int LineHeight => 18;

        public int AverageCharWidth => 8;

        public int TabStopWidth => 64;

        public bool TryGetSimpleAdvance(char c, out int advance)
        {
            advance = 0;
            return false;
        }

        public bool IsSimple(char c) => false;

        public bool KnowsAdvance(char c) => true;

        public void TakeWidths(ITextMeasurer other)
        {
        }

        public int MeasureComplex(ReadOnlySpan<char> run, Span<int> leadingEdges, Span<int> trailingEdges)
        {
            int width = (10 * run.Length) + 1;
            int x = width;
            for (int i = 0; i < run.Length; i++)
            {
                leadingEdges[i] = x;
                x -= 10;
                trailingEdges[i] = x;
                x -= i == 1 ? 1 : 0;
            }

            return width;
        }

        public Func<ITextMeasurer> ForOtherThreads() => () => new GapMeasurer();
    }

    [Theory]
    [InlineData('a', true)]
    [InlineData(' ', true)]
    [InlineData('\u0219', true)]
    [InlineData('\u03A9', true)]
    [InlineData('\u0416', true)]
    [InlineData('\u4E2D', true)]
    [InlineData('\uAC00', true)]
    [InlineData('\uD7A3', true)]
    [InlineData('\uD7A4', false)]
    [InlineData('\u1100', false)]
    [InlineData('\t', false)]
    [InlineData('\0', false)]
    [InlineData('`', false)]
    [InlineData('\u00A8', false)]
    [InlineData('\u00B4', false)]
    [InlineData('\u00AD', false)]
    [InlineData('\u0181', false)]
    [InlineData('\u0301', false)]
    [InlineData('\u05D0', false)]
    [InlineData('\u2028', false)]
    [InlineData('\uD83D', false)]
    public void IsSimple_LeavesOutWhatCombines(char c, bool simple)
    {
        Assert.Equal(simple, CharClass.IsSimple(c));
    }
}
