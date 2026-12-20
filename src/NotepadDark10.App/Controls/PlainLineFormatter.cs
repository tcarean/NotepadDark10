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
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace NotepadDark10.App.Controls;

/// <summary>
/// Formats plain text in one font with WPF's <see cref="TextFormatter"/>, hinted to whole pixels
/// as GDI does (R-006), with no kerning, ligature or contextual form, so that the characters of a
/// line are as wide together as alone.
/// </summary>
internal sealed class PlainLineFormatter
{
    /// <summary>WPF's formatter; it belongs to the thread that made it.</summary>
    private readonly TextFormatter formatter = TextFormatter.Create(TextFormattingMode.Display);

    /// <summary>The font.</summary>
    private readonly Typeface typeface;

    /// <summary>The font's size in WPF's units.</summary>
    private readonly double size;

    /// <summary>Device pixels in one of WPF's units.</summary>
    private readonly double pixelsPerDip;

    /// <summary>Makes the formatter of a font.</summary>
    /// <param name="family">The font's family.</param>
    /// <param name="pixelSize">Its size in whole device pixels.</param>
    /// <param name="pixelsPerDip">Device pixels in one of WPF's units.</param>
    public PlainLineFormatter(string family, int pixelSize, double pixelsPerDip)
    {
        typeface = new Typeface(family);
        size = pixelSize / pixelsPerDip;
        this.pixelsPerDip = pixelsPerDip;
    }

    /// <summary>Formats a text as one line, whatever its width.</summary>
    /// <param name="text">The text, without a tab or a line break.</param>
    /// <param name="brush">What it is drawn with; null to measure it alone.</param>
    /// <returns>The line, for the caller to dispose.</returns>
    public TextLine Format(string text, Brush? brush)
    {
        RunProperties run = new(typeface, size, pixelsPerDip, brush);
        return formatter.FormatLine(new PlainText(Shown(text), run), 0, 0, new ParagraphProperties(run), null);
    }

    /// <summary>
    /// The text with each character that would end WPF's line, or show nothing, made one that
    /// shows as much as in Notepad: a NUL is a space (R-074), another control character a box, one
    /// of those Notepad gives no width a zero-width space, a soft hyphen a hyphen.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>A text as long.</returns>
    internal static string Shown(string text)
    {
        return text.AsSpan().ContainsAnyInRange('\0', '\u001F') || text.AsSpan().ContainsAnyInRange('\u007F', '\u009F')
            || text.AsSpan().ContainsAny('\u00AD', '\u2028', '\u2029')
            ? string.Create(text.Length, text, static (shown, source) =>
            {
                for (int i = 0; i < shown.Length; i++)
                {
                    shown[i] = Shown(source[i]);
                }
            })
            : text;
    }

    /// <summary>What is drawn for one character.</summary>
    /// <param name="c">The character.</param>
    /// <returns>It, or what stands for it.</returns>
    private static char Shown(char c) => c switch
    {
        '\0' => ' ',
        < '\u001C' or '\u007F' or '\u2028' => '\u25A1',
        < ' ' or (> '\u007F' and <= '\u009F') or '\u2029' => '\u200B',
        '\u00AD' => '-',
        _ => c,
    };

    /// <summary>The characters of a line, in one run.</summary>
    private sealed class PlainText : TextSource
    {
        private readonly string text;
        private readonly RunProperties run;

        /// <summary>Makes the source of a line.</summary>
        /// <param name="text">Its characters.</param>
        /// <param name="run">How they are drawn.</param>
        public PlainText(string text, RunProperties run)
        {
            this.text = text;
            this.run = run;
            PixelsPerDip = run.PixelsPerDip;
        }

        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) =>
            textSourceCharacterIndex < text.Length
                ? new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, run)
                : new TextEndOfParagraph(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(textSourceCharacterIndexLimit, new CultureSpecificCharacterBufferRange(
                run.CultureInfo, new CharacterBufferRange(text, 0, textSourceCharacterIndexLimit)));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>The font and the brush of a line.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>The same for every run.</summary>
        private static readonly NoTypography Plain = new();

        /// <summary>Makes the properties.</summary>
        /// <param name="typeface">The font.</param>
        /// <param name="size">Its size in WPF's units.</param>
        /// <param name="pixelsPerDip">Device pixels in one of those.</param>
        /// <param name="brush">What the text is drawn with, or null.</param>
        public RunProperties(Typeface typeface, double size, double pixelsPerDip, Brush? brush)
        {
            Typeface = typeface;
            FontRenderingEmSize = size;
            ForegroundBrush = brush;
            PixelsPerDip = pixelsPerDip;
        }

        /// <inheritdoc/>
        public override Typeface Typeface { get; }

        /// <inheritdoc/>
        public override double FontRenderingEmSize { get; }

        /// <inheritdoc/>
        public override double FontHintingEmSize => FontRenderingEmSize;

        /// <inheritdoc/>
        public override Brush? ForegroundBrush { get; }

        /// <inheritdoc/>
        public override Brush? BackgroundBrush => null;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.CurrentUICulture;

        /// <inheritdoc/>
        public override TextDecorationCollection? TextDecorations => null;

        /// <inheritdoc/>
        public override TextEffectCollection? TextEffects => null;

        /// <inheritdoc/>
        public override TextRunTypographyProperties TypographyProperties => Plain;
    }

    /// <summary>One line, left to right, never wrapped.</summary>
    /// <param name="run">The font and the brush.</param>
    private sealed class ParagraphProperties(RunProperties run) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties { get; } = run;

        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.NoWrap;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override double Indent => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => false;

        /// <inheritdoc/>
        public override TextMarkerProperties? TextMarkerProperties => null;
    }

    /// <summary>Every feature of OpenType turned off.</summary>
    private sealed class NoTypography : TextRunTypographyProperties
    {
        /// <inheritdoc/>
        public override bool StandardLigatures => false;

        /// <inheritdoc/>
        public override bool ContextualLigatures => false;

        /// <inheritdoc/>
        public override bool DiscretionaryLigatures => false;

        /// <inheritdoc/>
        public override bool HistoricalLigatures => false;

        /// <inheritdoc/>
        public override bool ContextualAlternates => false;

        /// <inheritdoc/>
        public override bool HistoricalForms => false;

        /// <inheritdoc/>
        public override bool Kerning => false;

        /// <inheritdoc/>
        public override bool CapitalSpacing => false;

        /// <inheritdoc/>
        public override bool CaseSensitiveForms => false;

        /// <inheritdoc/>
        public override bool StylisticSet1 => false;

        /// <inheritdoc/>
        public override bool StylisticSet2 => false;

        /// <inheritdoc/>
        public override bool StylisticSet3 => false;

        /// <inheritdoc/>
        public override bool StylisticSet4 => false;

        /// <inheritdoc/>
        public override bool StylisticSet5 => false;

        /// <inheritdoc/>
        public override bool StylisticSet6 => false;

        /// <inheritdoc/>
        public override bool StylisticSet7 => false;

        /// <inheritdoc/>
        public override bool StylisticSet8 => false;

        /// <inheritdoc/>
        public override bool StylisticSet9 => false;

        /// <inheritdoc/>
        public override bool StylisticSet10 => false;

        /// <inheritdoc/>
        public override bool StylisticSet11 => false;

        /// <inheritdoc/>
        public override bool StylisticSet12 => false;

        /// <inheritdoc/>
        public override bool StylisticSet13 => false;

        /// <inheritdoc/>
        public override bool StylisticSet14 => false;

        /// <inheritdoc/>
        public override bool StylisticSet15 => false;

        /// <inheritdoc/>
        public override bool StylisticSet16 => false;

        /// <inheritdoc/>
        public override bool StylisticSet17 => false;

        /// <inheritdoc/>
        public override bool StylisticSet18 => false;

        /// <inheritdoc/>
        public override bool StylisticSet19 => false;

        /// <inheritdoc/>
        public override bool StylisticSet20 => false;

        /// <inheritdoc/>
        public override bool SlashedZero => false;

        /// <inheritdoc/>
        public override bool MathematicalGreek => false;

        /// <inheritdoc/>
        public override bool EastAsianExpertForms => false;

        /// <inheritdoc/>
        public override FontVariants Variants => FontVariants.Normal;

        /// <inheritdoc/>
        public override FontCapitals Capitals => FontCapitals.Normal;

        /// <inheritdoc/>
        public override FontFraction Fraction => FontFraction.Normal;

        /// <inheritdoc/>
        public override FontNumeralStyle NumeralStyle => FontNumeralStyle.Normal;

        /// <inheritdoc/>
        public override FontNumeralAlignment NumeralAlignment => FontNumeralAlignment.Normal;

        /// <inheritdoc/>
        public override FontEastAsianWidths EastAsianWidths => FontEastAsianWidths.Normal;

        /// <inheritdoc/>
        public override FontEastAsianLanguage EastAsianLanguage => FontEastAsianLanguage.Normal;

        /// <inheritdoc/>
        public override int StandardSwashes => 0;

        /// <inheritdoc/>
        public override int ContextualSwashes => 0;

        /// <inheritdoc/>
        public override int StylisticAlternates => 0;

        /// <inheritdoc/>
        public override int AnnotationAlternates => 0;
    }
}
