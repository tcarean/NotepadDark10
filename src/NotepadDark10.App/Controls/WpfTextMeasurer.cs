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
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using NotepadDark10.App.Interop;
using NotepadDark10.Core.Layout;

namespace NotepadDark10.App.Controls;

/// <summary>
/// The widths of text as WPF draws it in one font, in whole device pixels, and the height of its
/// lines as GDI gives it, which WPF's differs from by up to 4 px in some fonts. It belongs to the
/// thread that made it. How it was measured against GDI: docs/design/text-area.md.
/// </summary>
internal sealed class WpfTextMeasurer : ITextMeasurer
{
    /// <summary>What a character's width is until it is measured.</summary>
    private const short Unknown = -1;

    /// <summary>Text whose width differs from its characters' in a font that joins or kerns them all the same.</summary>
    private const string Probe = "AVATo fi ffl tt -> == != www \u0106\u0219 \u0391\u03A5 \u0413\u0410";

    /// <summary>The width of each simple character, or <see cref="Unknown"/>.</summary>
    private readonly short[] advances;

    /// <summary>False for a font in which the widths of characters do not add up: then none is simple.</summary>
    private readonly bool addsUp;

    /// <summary>WPF's formatter of the font, made when it is first needed: it belongs to the thread that made it.</summary>
    private PlainLineFormatter? formatter;

    /// <summary>Makes the measurer of a font.</summary>
    /// <param name="family">The font's family.</param>
    /// <param name="pixelSize">Its size in whole device pixels, as <see cref="PixelSizeOf"/> gives it.</param>
    /// <param name="pixelsPerDip">Device pixels in one of WPF's units: the display's scaling.</param>
    public WpfTextMeasurer(string family, int pixelSize, double pixelsPerDip)
    {
        (Family, PixelSize, PixelsPerDip) = (family, pixelSize, pixelsPerDip);
        advances = new short[char.MaxValue + 1];
        Array.Fill(advances, Unknown);
        (LineHeight, Ascent) = GdiLine(family, pixelSize);

        int letters = 0;
        for (char c = 'a'; c <= 'z'; c++)
        {
            letters += SimpleAdvance(c) + SimpleAdvance(char.ToUpperInvariant(c));
        }

        AverageCharWidth = Math.Max(1, (letters + 26) / 52);
        addsUp = Width(Probe) == Probe.Sum(c => SimpleAdvance(c));
    }

    /// <summary>
    /// Makes a measurer of the font another measured, for another thread: it takes that one's
    /// sizes and widths, and asks WPF nothing until it meets a character not measured yet, so
    /// that a walk along plain text uses no WPF on the worker.
    /// </summary>
    /// <param name="sizes">The other measurer's font and sizes.</param>
    /// <param name="measured">Its widths, by character, <see cref="Unknown"/> for those not measured; this measurer keeps the array.</param>
    private WpfTextMeasurer(Sizes sizes, short[] measured)
    {
        (Family, PixelSize, PixelsPerDip, LineHeight, Ascent, AverageCharWidth, addsUp) = sizes;
        advances = measured;
    }

    /// <inheritdoc/>
    public int LineHeight { get; }

    /// <summary>What of <see cref="LineHeight"/> is above the baseline.</summary>
    public int Ascent { get; }

    /// <inheritdoc/>
    public int AverageCharWidth { get; }

    /// <inheritdoc/>
    public int TabStopWidth => 8 * AverageCharWidth;

    /// <summary>Device pixels in one of WPF's units.</summary>
    public double PixelsPerDip { get; }

    /// <summary>The font's family.</summary>
    public string Family { get; }

    /// <summary>The font's size in device pixels.</summary>
    public int PixelSize { get; }

    /// <summary>How many places WPF has been asked for in measured lines; each question walks the whole line.</summary>
    internal int PlacesAsked { get; private set; }

    /// <summary>Formats the lines measured, and those drawn.</summary>
    public PlainLineFormatter Formatter => formatter ??= new PlainLineFormatter(Family, PixelSize, PixelsPerDip);

    /// <summary>The size of a font in device pixels, rounded as GDI rounds it (R-006).</summary>
    /// <param name="points">Its size in points.</param>
    /// <param name="zoomPercent">The zoom (R-045).</param>
    /// <param name="pixelsPerDip">The display's scaling.</param>
    /// <returns>At least 1.</returns>
    public static int PixelSizeOf(double points, int zoomPercent, double pixelsPerDip) =>
        Math.Max(1, (int)Math.Round(points * zoomPercent / 100 * pixelsPerDip * 96 / 72, MidpointRounding.AwayFromZero));

    /// <inheritdoc/>
    public bool TryGetSimpleAdvance(char c, out int advance)
    {
        bool simple = IsSimple(c);
        advance = simple ? SimpleAdvance(c) : 0;
        return simple;
    }

    /// <inheritdoc/>
    public bool IsSimple(char c) => addsUp && CharClass.IsSimple(c);

    /// <inheritdoc/>
    public bool KnowsAdvance(char c) => !IsSimple(c) || advances[c] != Unknown;

    /// <inheritdoc/>
    public void TakeWidths(ITextMeasurer other)
    {
        if (other is not WpfTextMeasurer from || from.advances == advances
            || (from.Family, from.PixelSize, from.PixelsPerDip, from.addsUp) != (Family, PixelSize, PixelsPerDip, addsUp))
        {
            return;
        }

        for (int c = 0; c < advances.Length; c++)
        {
            if (advances[c] == Unknown)
            {
                advances[c] = from.advances[c];
            }
        }
    }

    /// <inheritdoc/>
    /// <remarks>WPF's formatter belongs to the thread that made it, so the other thread makes its own, with the widths measured here so far.</remarks>
    public Func<ITextMeasurer> ForOtherThreads()
    {
        short[] measured = (short[])advances.Clone();
        Sizes sizes = new(Family, PixelSize, PixelsPerDip, LineHeight, Ascent, AverageCharWidth, addsUp);
        return () => new WpfTextMeasurer(sizes, measured);
    }

    /// <inheritdoc/>
    public int MeasureComplex(ReadOnlySpan<char> run, Span<int> leadingEdges, Span<int> trailingEdges)
    {
        // A glyph run says how wide each of its signs is and which characters each stands for, but
        // not where the run is, and WPF is asked: at some scalings it draws a run a pixel away from
        // where the widths before it add up to. It is asked once a run, and not once a character,
        // since every question costs it a walk along the line. A run at an odd level goes from
        // right to left; one of another font among right-to-left words reports an even level
        // whichever way it goes, so where its last character ends tells.
        using TextLine line = Formatter.Format(run.ToString(), null);
        IndexedGlyphRun[] glyphRuns = [.. line.GetIndexedGlyphRuns()];
        bool anyLeftwards = glyphRuns.Any(r => r.GlyphRun.BidiLevel % 2 == 1);
        foreach (IndexedGlyphRun part in glyphRuns)
        {
            int start = part.TextSourceCharacterIndex;
            int length = part.TextSourceLength;
            double from = PlaceOf(line, start, 0);
            bool leftwards = part.GlyphRun.BidiLevel % 2 == 1
                || (anyLeftwards && PlaceOf(line, start + length - 1, 1) < from);
            PlaceCharacters(part.GlyphRun, from, leftwards, leadingEdges.Slice(start, length), trailingEdges.Slice(start, length));
        }

        return Pixels(line.WidthIncludingTrailingWhitespace);
    }

    /// <summary>Asks WPF where an edge of a character is.</summary>
    /// <param name="line">The line.</param>
    /// <param name="index">The character.</param>
    /// <param name="trailing">0 for its leading edge, 1 for its trailing one.</param>
    /// <returns>The edge's x in WPF's units.</returns>
    private double PlaceOf(TextLine line, int index, int trailing)
    {
        PlacesAsked++;
        return line.GetDistanceFromCharacterHit(new CharacterHit(index, trailing));
    }

    /// <summary>Gives each character of a glyph run the two edges of its sign; those that share a sign share its edges.</summary>
    /// <param name="glyphs">The run.</param>
    /// <param name="from">Where its first character begins, in WPF's units.</param>
    /// <param name="leftwards">Whether it goes from right to left.</param>
    /// <param name="leading">Gets the edge each character begins at, in device pixels; as long as the run's text.</param>
    /// <param name="trailing">Gets the edge it ends at.</param>
    private void PlaceCharacters(GlyphRun glyphs, double from, bool leftwards, Span<int> leading, Span<int> trailing)
    {
        IList<ushort>? clusters = glyphs.ClusterMap is { Count: > 0 } map ? map : null;
        double width = 0;
        int glyph = 0;
        int next;
        for (int i = 0; i < leading.Length; i = next)
        {
            next = i + 1;
            while (clusters is not null && next < leading.Length && clusters[next] == clusters[i])
            {
                next++;
            }

            int begin = At(width);
            int end = next == leading.Length ? glyphs.AdvanceWidths.Count : clusters?[next] ?? next;
            for (; glyph < end; glyph++)
            {
                width += glyphs.AdvanceWidths[glyph];
            }

            leading[i..next].Fill(begin);
            trailing[i..next].Fill(At(width));
        }

        int At(double passed) => Pixels(leftwards ? from - passed : from + passed);
    }

    /// <summary>The height and the ascent of a line, as GDI gives them.</summary>
    /// <param name="family">The font's family.</param>
    /// <param name="pixelSize">Its size.</param>
    /// <returns>Both in pixels.</returns>
    /// <exception cref="Win32Exception">Windows made no font, as when the program's handles have run out.</exception>
    private static (int Height, int Ascent) GdiLine(string family, int pixelSize)
    {
        nint dc = Gdi32.CreateCompatibleDC(0);
        nint font = Gdi32.CreateFont(-pixelSize, 0, 0, 0, Gdi32.NormalWeight, 0, 0, 0, Gdi32.DefaultCharSet, 0, 0, 0, 0, family);
        try
        {
            // Without a font the device context would give the sizes of its own. GDI sets no
            // error code for most of its failures, so the exception says what failed instead.
            nint before = font == 0 ? 0 : Gdi32.SelectObject(dc, font);
            if (before == 0)
            {
                throw new Win32Exception(0, $"Windows made no font of {family}, {pixelSize} px.");
            }

            bool given = Gdi32.GetTextMetrics(dc, out Gdi32.TextMetrics metrics);
            Gdi32.SelectObject(dc, before);
            return given
                ? (Math.Max(1, metrics.Height), metrics.Ascent)
                : throw new Win32Exception(0, $"Windows gave no sizes of {family}, {pixelSize} px.");
        }
        finally
        {
            Gdi32.DeleteObject(font);
            Gdi32.DeleteDC(dc);
        }
    }

    /// <summary>
    /// A character's width, measured once. WPF has been seen to give another width the first time
    /// it meets a character, so two measurements in a row have to agree.
    /// </summary>
    /// <param name="c">The character.</param>
    /// <returns>Device pixels.</returns>
    private int SimpleAdvance(char c)
    {
        if (advances[c] == Unknown)
        {
            string text = c.ToString();
            int width = Width(text);
            for (int again = Width(text); again != width; again = Width(text))
            {
                width = again;
            }

            advances[c] = (short)Math.Min(width, short.MaxValue);
        }

        return advances[c];
    }

    /// <summary>A text's width.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Device pixels.</returns>
    private int Width(string text)
    {
        using TextLine line = Formatter.Format(text, null);
        return Pixels(line.WidthIncludingTrailingWhitespace);
    }

    /// <summary>Turns a length in WPF's units into whole device pixels.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The pixels.</returns>
    private int Pixels(double length) => (int)Math.Round(length * PixelsPerDip);

    /// <summary>What a measurer of another thread takes from the one that made it.</summary>
    /// <param name="Family">The font's family.</param>
    /// <param name="PixelSize">Its size in device pixels.</param>
    /// <param name="PixelsPerDip">Device pixels in one of WPF's units.</param>
    /// <param name="LineHeight">The height of a row.</param>
    /// <param name="Ascent">What of it is above the baseline.</param>
    /// <param name="AverageCharWidth">The average character width.</param>
    /// <param name="AddsUp">Whether the widths of characters add up in the font.</param>
    private readonly record struct Sizes(
        string Family, int PixelSize, double PixelsPerDip, int LineHeight, int Ascent, int AverageCharWidth, bool AddsUp);
}
