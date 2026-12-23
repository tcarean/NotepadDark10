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

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using Microsoft.Win32;
using NotepadDark10.App.Controls;
using NotepadDark10.Core.Layout;
using Xunit;

namespace NotepadDark10.UiTests.Controls;

/// <summary>
/// <see cref="WpfTextMeasurer"/> against GDI, which Notepad draws with, and the assumption the
/// layout rests on: simple characters are as wide together as alone.
/// </summary>
[Collection(OnStaThread.Name)]
public partial class TextMetricsTests
{
    /// <summary>The characters every font tested has: Latin, Greek and Cyrillic.</summary>
    private static readonly char[] Letters = [.. Simple('\u0020', '\u00FF'), .. Simple('\u0391', '\u03CE'), .. Simple('\u0400', '\u045F')];

    /// <summary>What the six fonts mostly lack and WPF takes from others: punctuation, boxes, kana, ideographs, full width.</summary>
    private static readonly char[] Others =
        [.. Simple('\u0100', '\u021B'), .. Simple('\u2010', '\u25A0'), .. Simple('\u3001', '\u30FA'), .. Simple('\u4E00', '\u4EFF'), .. Simple('\uAC00', '\uACFF'), .. Simple('\uFF01', '\uFF5E')];

    private static IEnumerable<char> Simple(char first, char last) =>
        Enumerable.Range(first, last - first + 1).Select(c => (char)c).Where(CharClass.IsSimple);

    private static WpfTextMeasurer Measurer(string family, double points, double scale = 1) =>
        new(family, WpfTextMeasurer.PixelSizeOf(points, 100, scale), scale);

    private static int Width(WpfTextMeasurer measurer, string text)
    {
        using TextLine line = measurer.Formatter.Format(text, null);
        return (int)Math.Round(line.WidthIncludingTrailingWhitespace * measurer.PixelsPerDip);
    }

    private static int Advance(WpfTextMeasurer measurer, char c)
    {
        Assert.True(measurer.TryGetSimpleAdvance(c, out int advance));
        return advance;
    }

    [Fact]
    public void R006_Consolas11_Is8PixelsACharacterAnd18ALine()
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer consolas = Measurer("Consolas", 11);
            Assert.Equal((8, 18, 64), (Advance(consolas, 'a'), consolas.LineHeight, consolas.TabStopWidth));
        });
    }

    /// <summary>
    /// What a measurer made for another thread measures comes back to the one it was made of, so
    /// that the window does not measure again what a worker did; not to a measurer of another font.
    /// </summary>
    [Fact]
    public void WidthsMeasuredOnAnotherThread_ComeBackToTheSameFont()
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer consolas = Measurer("Consolas", 11);
            WpfTextMeasurer arial = Measurer("Arial", 11);
            Assert.True(consolas.KnowsAdvance('a'));
            Assert.True(consolas.KnowsAdvance('\u0634'));
            Assert.True(consolas.IsSimple('\u4E01'));
            Assert.False(consolas.KnowsAdvance('\u4E01'));

            Func<ITextMeasurer> make = consolas.ForOtherThreads();
            ITextMeasurer? other = null;
            int theirs = 0;
            Thread worker = new(() =>
            {
                other = make();
                Assert.True(other.TryGetSimpleAdvance('\u4E01', out theirs));
            });
            worker.Start();
            worker.Join();
            Assert.False(consolas.KnowsAdvance('\u4E01'));

            arial.TakeWidths(other!);
            Assert.False(arial.KnowsAdvance('\u4E01'));
            consolas.TakeWidths(other!);
            Assert.True(consolas.KnowsAdvance('\u4E01'));
            Assert.Equal(theirs, Advance(consolas, '\u4E01'));
        });
    }

    [Fact]
    public void R041_InArial11_TheTabStopsAre64PixelsApart()
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer arial = Measurer("Arial", 11);
            Assert.Equal((8, 64), (arial.AverageCharWidth, arial.TabStopWidth));
            Assert.Equal(64, new RowLayout("a\tb", arial).XOf(2));
        });
    }

    [Theory]
    [InlineData(11, 100, 1.0, 15)]
    [InlineData(10, 100, 1.0, 13)]
    [InlineData(11, 100, 1.5, 22)]
    [InlineData(11, 110, 1.0, 16)]
    [InlineData(1, 10, 1.0, 1)]
    public void ThePixelSize_IsRoundedAsGdiRoundsIt(double points, int zoom, double scale, int pixels)
    {
        Assert.Equal(pixels, WpfTextMeasurer.PixelSizeOf(points, zoom, scale));
    }

    [Theory]
    [InlineData("Consolas", 11, 1.0)]
    [InlineData("Consolas", 11, 1.5)]
    [InlineData("Lucida Console", 10, 1.0)]
    [InlineData("Courier New", 10, 1.0)]
    [InlineData("Arial", 11, 1.25)]
    [InlineData("Times New Roman", 12, 1.0)]
    public void TheWidthsAndTheLineHeight_AreGdis(string family, double points, double scale)
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer measurer = Measurer(family, points, scale);
            (int height, Dictionary<char, int> widths) = Gdi.Measure(family, WpfTextMeasurer.PixelSizeOf(points, 100, scale), Letters);
            Assert.Equal(height, measurer.LineHeight);
            Assert.True(widths.Count > 180, $"{family} has only {widths.Count} of the characters");
            string[] differing = [.. widths.Where(w => Advance(measurer, w.Key) != w.Value).Select(w => $"U+{(int)w.Key:X4}")];
            Assert.Empty(differing);
        });
    }

    /// <summary>The random texts are the same on each run; stages 06 and 14 rest on this too.</summary>
    [Theory]
    [InlineData("Consolas", 1.0)]
    [InlineData("Consolas", 1.5)]
    [InlineData("Courier New", 1.0)]
    [InlineData("Arial", 1.0)]
    [InlineData("Segoe UI", 1.0)]
    [InlineData("Times New Roman", 1.0)]
    [InlineData("Calibri", 1.0)]
    public void SimpleCharacters_AreAsWideTogetherAsAlone(string family, double scale)
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer measurer = Measurer(family, 11, scale);
            Random random = new(5);
            for (int i = 0; i < 1000; i++)
            {
                char[] from = i % 4 == 3 ? [.. Others, .. Letters] : Letters;
                string text = new([.. Enumerable.Range(0, random.Next(1, 80)).Select(_ => from[random.Next(from.Length)])]);
                Assert.True(Width(measurer, text) == text.Sum(c => Advance(measurer, c)), $"{family}: {text}");
            }
        });
    }

    [Fact]
    public void AComplexRun_GivesTheCaretBeforeEachCharacter()
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer consolas = Measurer("Consolas", 11);
            int[] edges = new int[2];
            int[] ends = new int[2];
            Assert.Equal(8, consolas.MeasureComplex("e\u0301", edges, ends));
            Assert.Equal((0, 8), (edges[0], ends[0]));

            // A NUL shows as a space (R-074); another control character shows, and ends nothing.
            Assert.Equal(8, Alone('\0'));
            foreach (char c in "\u0001\u000B\u000C\u007F\u2028")
            {
                Assert.True(Alone(c) > 0, $"U+{(int)c:X4}");
            }

            Assert.Equal(0, Alone('\u0085'));

            int Alone(char c) => consolas.MeasureComplex(c.ToString(), edges.AsSpan(0, 1), ends.AsSpan(0, 1));
        });
    }

    /// <summary>Shin, lamed, vav: the first letter is the one furthest right.</summary>
    [Fact]
    public void RightToLeftText_RunsFromTheRight()
    {
        Ui.Run(() =>
        {
            RowLayout row = new("a \u05E9\u05DC\u05D5 b", Measurer("Consolas", 11));
            RowSegment hebrew = Assert.Single(row.Segments, s => s.Kind == RowSegmentKind.Complex);
            Assert.True(row.XOf(2) > row.XOf(3) && row.XOf(3) > row.XOf(4), "the carets go left");
            Assert.Equal((hebrew.X, hebrew.X + hebrew.Width), row.ExtentOf(2, 5));
            Assert.Equal((row.XOf(3), row.XOf(2)), row.ExtentOf(2, 3));
            Assert.Equal((hebrew.X, row.XOf(4)), row.ExtentOf(4, 5));
            Assert.Equal(2, row.IndexAt(hebrew.X + hebrew.Width - 1));
            Assert.Equal(5, row.IndexAt(hebrew.X));
        });
    }

    /// <summary>
    /// Alef, bet, a space, gimel, a space and 45: on the screen 45, a space, gimel, a space, bet,
    /// alef. What parts the words is written from right to left as they are, the number is not.
    /// </summary>
    [Fact]
    public void ANumberAndASpaceAmongRightToLeftWords_AreSelectedWhereTheyStand()
    {
        Ui.Run(() =>
        {
            RowLayout row = new("\u05D0\u05D1 \u05D2 45", Measurer("Consolas", 11));
            Assert.Equal((0, 8), row.ExtentOf(5, 6));
            Assert.Equal((8, 16), row.ExtentOf(6, 7));
            (int Left, int Right)[] cells = [.. Enumerable.Range(0, 5).Reverse().Select(i => row.ExtentOf(i, i + 1))];
            Assert.Equal(16, cells[0].Left);
            Assert.Equal(row.Width, cells[^1].Right);
            Assert.All(cells.Zip(cells.Skip(1)), pair => Assert.Equal(pair.First.Right, pair.Second.Left));
            Assert.All(cells, cell => Assert.True(cell.Left < cell.Right));
            Assert.Equal((0, 16), row.ExtentOf(5, 7));
        });
    }

    /// <summary>The caret before the first letter of such a word is at the word's right, not at the end of what stands before it.</summary>
    [Fact]
    public void TheCharacterBeforeARightToLeftWord_EndsWhereTheWordBegins()
    {
        Ui.Run(() =>
        {
            RowLayout row = new("ab \u05D0\u05D1", Measurer("Consolas", 11));
            Assert.Equal((8, 24), row.ExtentOf(1, 3));
            Assert.Equal(2, row.IndexAt(17));
            Assert.NotEqual(2, row.IndexAt(23));
        });
    }

    /// <summary>As in Windows' edit control: the caret is beside the last character, on the side the next one would go.</summary>
    [Theory]
    [InlineData("\u05D0\u05D1", 0)]
    [InlineData("\u05D0\u05D1 12", 16)]
    [InlineData("\u05D0\u05D1 12 ", 51)]
    public void AtTheEndOfARightToLeftRow_TheCaretIsBesideTheLastCharacter(string text, int x)
    {
        Ui.Run(() =>
        {
            RowLayout row = new(text, Measurer("Consolas", 11));
            Assert.Equal(x, row.XOf(text.Length));
            Assert.True(row.Width >= x && row.Width > 16, $"the row is {row.Width} px wide");
        });
    }

    /// <summary>Between the words the number runs from the left, so its digits are not in the order of the characters around it.</summary>
    [Fact]
    public void AClickOnANumberBetweenRightToLeftWords_IsBesideTheDigitClicked()
    {
        Ui.Run(() =>
        {
            RowLayout row = new("\u05D0\u05D1 12 \u05D2\u05D3", Measurer("Consolas", 11));
            for (int i = 0; i < row.Text.Length; i++)
            {
                (int left, int right) = row.ExtentOf(i, i + 1);
                (int before, int after) = i is 3 or 4 ? (left, right - 1) : (right - 1, left);
                Assert.Equal((i, i + 1), (row.IndexAt(before), row.IndexAt(after)));
            }
        });
    }

    [Fact]
    public void AnEmojiAfterARightToLeftWord_StandsRightOfIt()
    {
        Ui.Run(() =>
        {
            RowLayout row = new("\u05D0\u05D1 \U0001F600", Measurer("Consolas", 11));
            Assert.True(row.ExtentOf(3, 5).Left >= row.ExtentOf(0, 2).Right + 8, "the word, the space, the emoji");
        });
    }

    /// <summary>WPF takes some of these from another font, whose glyph runs do not say that they go from right to left.</summary>
    [Theory]
    [InlineData("\u05D0\u00A0\u05D1")]
    [InlineData("\u05D0\U0001F600\u05D1")]
    [InlineData("\u05D0\u2764 \u263A\u05D1")]
    public void BetweenRightToLeftWords_EachCharacterStandsLeftOfTheOneBefore(string text)
    {
        Ui.Run(() =>
        {
            RowLayout row = new(text, Measurer("Consolas", 11));
            int[] starts = [.. StringInfo.ParseCombiningCharacters(text), text.Length];
            (int Left, int Right)[] cells = [.. starts.Zip(starts.Skip(1), row.ExtentOf)];
            Assert.Equal(row.Width, cells[0].Right);
            Assert.Equal(0, cells[^1].Left);
            Assert.All(cells.Zip(cells.Skip(1)), pair => Assert.Equal(pair.First.Left, pair.Second.Right));
        });
    }

    /// <summary>
    /// Asking WPF where a character is takes a walk along the line, so a row of 4,000 characters
    /// asked twice a character takes 0.2 to 0.5 s. The words of the rows are one glyph run each,
    /// and so is each space between them; WPF is asked where each run is, as adding up their
    /// widths drifts from where it draws them (docs/design/text-area.md).
    /// </summary>
    [Theory]
    [InlineData("\u0E2A\u0E27\u0E31\u0E2A\u0E14\u0E35 ")]
    [InlineData("\u0928\u092E\u0938\u094D\u0924\u0947 ")]
    [InlineData("\u05E9\u05DC\u05D5\u05DD ")]
    [InlineData("\u0645\u0631\u062D\u0628\u0627 ")]
    public void ALongRow_IsMeasuredWithoutAskingWpfForEachCharacter(string words)
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer consolas = Measurer("Consolas", 11);
            string text = string.Concat(Enumerable.Repeat(words, 4000 / words.Length));
            RowLayout row = new(text, consolas);
            Assert.True(consolas.PlacesAsked < text.Length / 2, $"{consolas.PlacesAsked} places asked");
            Assert.True(row.Width > 0);
        });
    }

    /// <summary>
    /// At some scalings WPF draws a glyph run a pixel away from where the widths of the runs before
    /// it add up to, now and then, and it adds up along a long row (seen at 175, 225 and 350 %).
    /// A character on a half pixel can still round to the other side of it.
    /// </summary>
    [Theory]
    [InlineData("\u0645\u0631\u062D\u0628\u0627 \u0627 ", 3.5, 1000)]
    [InlineData("\u05E9\u05DC\u05D5\u05DD ", 3.5, 600)]
    [InlineData("\u0E2A\u0E27\u0E31\u0E2A\u0E14\u0E35 ", 1.75, 1000)]
    [InlineData("\u0928\u092E\u0938\u094D\u0924\u0947 ", 2.25, 1000)]
    [InlineData("\u0928\u092E\u0938\u094D\u0924\u0947 ", 1.75, 1000)]
    public void ALongRow_HasTheEdgesWpfDrawsItWith(string words, double scale, int length)
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer measurer = Measurer("Consolas", 11, scale);
            string text = string.Concat(Enumerable.Repeat(words, (length / words.Length) + 1))[..length].TrimEnd();
            RowLayout row = new(text, measurer);
            using TextLine line = measurer.Formatter.Format(text, null);
            // The later parts of a sign WPF gives no width of their own; the layout gives them the sign's.
            int[] starts = [.. StringInfo.ParseCombiningCharacters(text).Where(i => Place(i, 0) != Place(i, 1))];
            int[] wrong = [.. starts.Where(i => row.XOf(i) != Place(i, 0))];
            Assert.True(
                wrong.Length <= starts.Length / 100 && wrong.All(i => Math.Abs(row.XOf(i) - Place(i, 0)) == 1),
                $"{wrong.Length} of {starts.Length} characters are elsewhere, the first at {wrong.FirstOrDefault()}");
            if (CharClass.IsRightToLeft(text[0]))
            {
                Assert.Equal(text.Length, row.IndexAt(-10));
            }

            int Place(int index, int trailing) => (int)Math.Round(line.GetDistanceFromCharacterHit(new CharacterHit(index, trailing)) * scale);
        });
    }

    /// <summary>Ka, the virama, ssa and the vowel e are drawn as one sign, and are two text elements or one by the version of Unicode.</summary>
    [Fact]
    public void ThePartsOfASignDrawnAsOne_AreSelectedAsTheWhole()
    {
        Ui.Run(() =>
        {
            RowLayout row = new("\u0915\u094D\u0937\u0947\u0924", Measurer("Consolas", 11));
            (int left, int right) = row.ExtentOf(0, 4);
            Assert.True(right > left);
            Assert.Equal((left, right), row.ExtentOf(2, 4));
            Assert.Equal((0, 4), (row.IndexAt(left), row.IndexAt(right - 1)));
        });
    }

    /// <summary>With no handle left, the device context would have given the sizes of another font.</summary>
    [FactWhereGdiHandlesRunOut]
    public void AFontWindowsCannotMake_IsAnErrorThatNamesIt()
    {
        Ui.Run(() =>
        {
            _ = Measurer("Consolas", 11);
            List<nint> regions = [];
            try
            {
                for (nint region = Gdi.CreateRectRgn(0, 0, 1, 1); region != 0; region = Gdi.CreateRectRgn(0, 0, 1, 1))
                {
                    regions.Add(region);
                    Assert.True(regions.Count <= FactWhereGdiHandlesRunOutAttribute.Most, "The handles did not run out.");
                }

                Assert.Contains("Consolas", Assert.Throws<Win32Exception>(() => Measurer("Consolas", 36)).Message, StringComparison.Ordinal);
            }
            finally
            {
                regions.ForEach(region => _ = Gdi.DeleteObject(region));
            }
        });
    }

    /// <summary>R-074's example, as it is drawn; that the byte is written back is Core's (<c>OpeningTests</c>).</summary>
    [Fact]
    public void R074_ANulByte_ShowsAsASpace()
    {
        Assert.Equal("hello world", PlainLineFormatter.Shown("hello\0world"));
    }

    [Fact]
    public void ASoftHyphen_ShowsAsAHyphen()
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer consolas = Measurer("Consolas", 11);
            Assert.Equal(8 * 5, new RowLayout("co\u00ADop", consolas).Width);
            Assert.Equal("co-op", PlainLineFormatter.Shown("co\u00ADop"));
        });
    }

    [Fact]
    public void AControlCharacter_ShowsAsABoxOfTheFont()
    {
        Ui.Run(() => Assert.Equal(8, new RowLayout("\u0001", Measurer("Consolas", 11)).Width));
    }

    /// <summary>
    /// A screenful, 60 rows of 200 characters, takes 4.6 ms on the reference machine
    /// (docs/design/text-area.md). The limit here is R-054's for a key, loose enough for a busy one.
    /// </summary>
    [Fact]
    public void AScreenfulOfText_IsFormattedAndDrawnWithin50Ms()
    {
        Ui.Run(() =>
        {
            WpfTextMeasurer consolas = Measurer("Consolas", 11);
            string[] rows = [.. Enumerable.Range(0, 60).Select(r => string.Concat(Enumerable.Range(0, 200).Select(i => (char)('a' + (((i * 7) + r) % 26)))))];
            double[] times = [.. Enumerable.Range(0, 21).Select(_ =>
            {
                long start = Stopwatch.GetTimestamp();
                DrawingVisual visual = new();
                using (DrawingContext context = visual.RenderOpen())
                {
                    for (int i = 0; i < rows.Length; i++)
                    {
                        using TextLine line = consolas.Formatter.Format(rows[i], null);
                        line.Draw(context, new Point(0, i * 18), InvertAxes.None);
                    }
                }

                return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }).Order()];
            Assert.True(times[10] < 50, $"the median is {times[10]:F1} ms");
        });
    }

    /// <summary>
    /// A test that uses up the program's GDI handles: skipped where Windows' settings give a
    /// program more than the 10,000 it gives by default, as it would take those of every other
    /// program on the desktop.
    /// </summary>
    private sealed class FactWhereGdiHandlesRunOutAttribute : FactAttribute
    {
        /// <summary>The handles a program may have by default.</summary>
        public const int Most = 10_000;

        /// <summary>Marks the test, skipped where the program may have more handles.</summary>
        public FactWhereGdiHandlesRunOutAttribute()
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Windows");
            if (key?.GetValue("GDIProcessHandleQuota") is int quota && quota > Most)
            {
                Skip = $"Windows gives this program {quota} GDI handles, more than the test may take.";
            }
        }
    }

    /// <summary>What GDI measures, as Notepad does.</summary>
    private static partial class Gdi
    {
        /// <summary>Measures characters in a font.</summary>
        /// <returns>The line's height, and the width of each character the font has.</returns>
        public static (int Height, Dictionary<char, int> Widths) Measure(string family, int pixelSize, char[] characters)
        {
            nint dc = CreateCompatibleDC(0);
            nint font = CreateFont(-pixelSize, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 0, 0, family);
            try
            {
                nint before = SelectObject(dc, font);
                ushort[] glyphs = new ushort[characters.Length];
                Assert.NotEqual(uint.MaxValue, GetGlyphIndices(dc, new string(characters), characters.Length, glyphs, 1));
                int[] metrics = new int[20];
                Assert.NotEqual(0, GetTextMetrics(dc, metrics));
                Dictionary<char, int> widths = [];
                foreach ((char c, ushort glyph) in characters.Zip(glyphs))
                {
                    if (glyph != ushort.MaxValue)
                    {
                        int[] width = new int[1];
                        Assert.NotEqual(0, GetCharWidth32(dc, c, c, width));
                        widths[c] = width[0];
                    }
                }

                SelectObject(dc, before);
                return (metrics[0], widths);
            }
            finally
            {
                _ = DeleteObject(font);
                _ = DeleteDC(dc);
            }
        }

        [LibraryImport("gdi32.dll", EntryPoint = "CreateFontW", StringMarshalling = StringMarshalling.Utf16)]
        private static partial nint CreateFont(
            int height, int width, int escapement, int orientation, int weight, uint italic, uint underline, uint strikeOut,
            uint charSet, uint outPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string faceName);

        [LibraryImport("gdi32.dll")]
        private static partial nint CreateCompatibleDC(nint dc);

        [LibraryImport("gdi32.dll")]
        private static partial nint SelectObject(nint dc, nint item);

        [LibraryImport("gdi32.dll")]
        public static partial int DeleteObject(nint item);

        [LibraryImport("gdi32.dll")]
        public static partial nint CreateRectRgn(int left, int top, int right, int bottom);

        [LibraryImport("gdi32.dll")]
        private static partial int DeleteDC(nint dc);

        [LibraryImport("gdi32.dll", EntryPoint = "GetTextMetricsW")]
        private static partial int GetTextMetrics(nint dc, [Out] int[] metrics);

        [LibraryImport("gdi32.dll", EntryPoint = "GetCharWidth32W")]
        private static partial int GetCharWidth32(nint dc, uint first, uint last, [Out] int[] widths);

        [LibraryImport("gdi32.dll", EntryPoint = "GetGlyphIndicesW", StringMarshalling = StringMarshalling.Utf16)]
        private static partial uint GetGlyphIndices(nint dc, string text, int length, [Out] ushort[] glyphs, uint flags);
    }
}
