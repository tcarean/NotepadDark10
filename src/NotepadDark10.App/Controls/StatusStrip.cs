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

using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Controls;

/// <summary>
/// The status bar, drawn as Windows' draws Notepad's (R-046): five parts with Notepad's widths,
/// right-aligned, the line along its top, the dividers and the size grip
/// (docs/design/window-model.md).
/// </summary>
public sealed class StatusStrip : FrameworkElement
{
    /// <summary>Its height at 100 %.</summary>
    internal const double BarHeight = 23;

    /// <summary>The width of the size grip at its right end, where the bar sizes the window.</summary>
    internal const double GripWidth = 16;

    /// <summary>The right edges of the parts, from the bar's right edge: Notepad's widths 140, 50, 120 and 121, and the grip's 16.</summary>
    private static readonly double[] RightsFromEnd = [430, 290, 240, 120, GripWidth];

    private static readonly DependencyProperty BackgroundProperty = RegisterBrush("Background");
    private static readonly DependencyProperty LineProperty = RegisterBrush("Line");
    private static readonly DependencyProperty GripProperty = RegisterBrush("Grip");

    /// <summary>The parts' texts, from the left.</summary>
    private readonly TextBlock[] parts = new TextBlock[5];

    /// <summary>The parts as visuals.</summary>
    private readonly VisualCollection children;

    /// <summary>Makes the bar, its texts empty.</summary>
    public StatusStrip()
    {
        children = new VisualCollection(this);
        for (int i = 0; i < parts.Length; i++)
        {
            TextBlock part = new() { TextWrapping = TextWrapping.NoWrap, ClipToBounds = true, Padding = new Thickness(2, 3, 0, 0) };
            part.SetResourceReference(TextBlock.FontFamilyProperty, SystemFonts.StatusFontFamilyKey);
            part.SetResourceReference(TextBlock.FontSizeProperty, SystemFonts.StatusFontSizeKey);
            part.SetResourceReference(TextBlock.ForegroundProperty, ThemeKeys.StatusBarText);
            AutomationProperties.SetAutomationId(part, "StatusBar.Pane" + i);
            parts[i] = part;
            children.Add(part);
            AddLogicalChild(part);
        }

        SetResourceReference(BackgroundProperty, ThemeKeys.StatusBarBackground);
        SetResourceReference(LineProperty, ThemeKeys.StatusBarLine);
        SetResourceReference(GripProperty, ThemeKeys.StatusBarGrip);
        Height = BarHeight;
        SnapsToDevicePixels = true;
    }

    /// <summary>The parts' texts, as UI Automation and the tests read them.</summary>
    internal IReadOnlyList<TextBlock> Parts => parts;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => children.Count;

    /// <inheritdoc/>
    protected override System.Collections.IEnumerator LogicalChildren => parts.GetEnumerator();

    /// <summary>Shows the model's texts.</summary>
    /// <param name="texts">The five parts' texts.</param>
    public void Show(StatusBarTexts texts)
    {
        string[] shown = [texts.Message, texts.Position, texts.Zoom, texts.LineEnding, texts.Encoding];
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Text != shown[i])
            {
                parts[i].Text = shown[i];
            }
        }
    }

    /// <summary>
    /// Where each part is in a bar of a width, as Windows' status bar puts Notepad's: from the
    /// right edge of the one before and 2 px, to its own, both from the bar's right edge; a part
    /// that would start left of the bar starts at its left edge, and one that would end there is
    /// gone.
    /// </summary>
    /// <param name="width">The bar's width.</param>
    /// <returns>The left and right edges of the five parts; equal for a part that is gone.</returns>
    internal static (double Left, double Right)[] PartEdges(double width)
    {
        (double Left, double Right)[] edges = new (double, double)[RightsFromEnd.Length];
        double left = 0;
        for (int i = 0; i < edges.Length; i++)
        {
            double right = width - RightsFromEnd[i];
            edges[i] = right <= 0 ? (0, 0) : (Math.Max(0, left), right);
            left = right + 2;
        }

        return edges;
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index) => children[index];

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new StatusStripAutomationPeer(this);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (TextBlock part in parts)
        {
            part.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        return new Size(0, BarHeight);
    }

    /// <summary>
    /// Places each text in its part: its rectangle from 2 px below the top line to the bar's
    /// last row, the text 2 px in and 3 px down, where Windows draws Notepad's.
    /// </summary>
    /// <param name="finalSize">The bar's size.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        (double Left, double Right)[] edges = PartEdges(finalSize.Width);
        for (int i = 0; i < parts.Length; i++)
        {
            (double left, double right) = edges[i];
            parts[i].Arrange(new Rect(left, 2, right - left, finalSize.Height - 2));
        }

        return finalSize;
    }

    /// <summary>Draws the background, the line along the top, the dividers and the grip's six dots.</summary>
    /// <param name="drawingContext">Where to draw.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        double width = RenderSize.Width;
        Brush? line = (Brush?)GetValue(LineProperty);
        Brush? grip = (Brush?)GetValue(GripProperty);
        drawingContext.DrawRectangle((Brush?)GetValue(BackgroundProperty), null, new Rect(RenderSize));
        drawingContext.DrawRectangle(line, null, new Rect(0, 0, width, 1));
        foreach (double fromEnd in RightsFromEnd.SkipLast(1))
        {
            double x = width - fromEnd - 1;
            if (x >= 0)
            {
                drawingContext.DrawRectangle(line, null, new Rect(x, 2, 1, 20));
            }
        }

        // A triangle of 2 px dots 3 px apart, 2 px from the right and the bottom.
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column <= row; column++)
            {
                drawingContext.DrawRectangle(grip, null, new Rect(width - 4 - (3 * column), 13 + (3 * row), 2, 2));
            }
        }
    }

    /// <summary>Declares the property a theme's brush comes in through.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The property.</returns>
    private static DependencyProperty RegisterBrush(string name) => DependencyProperty.Register(
        name, typeof(Brush), typeof(StatusStrip), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>What UI Automation sees of the bar: a status bar named as Windows names Notepad's, its parts its children.</summary>
    /// <param name="owner">The bar.</param>
    private sealed class StatusStripAutomationPeer(StatusStrip owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc/>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.StatusBar;

        /// <inheritdoc/>
        protected override string GetClassNameCore() => nameof(StatusStrip);

        /// <inheritdoc/>
        protected override string GetNameCore() => Strings.StatusBarName;
    }
}
