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
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Layout;

namespace NotepadDark10.App.Windows;

/// <summary>
/// What the message boxes and the save prompt share: a dialog with Windows' own caption and no
/// icon in it, its client area a canvas of a fixed size with a strip of buttons along its bottom,
/// opened near the centre of its owner's monitor (docs/design/app-windows.md).
/// </summary>
internal abstract class BoxWindow : Window
{
    /// <summary>The buttons, from the left.</summary>
    private readonly List<Button> buttons = [];

    /// <summary>How far from the exact centre of the monitor the window opens, in pixels at 100 %.</summary>
    private readonly Vector offCentre;

    /// <summary>Makes an empty box.</summary>
    /// <param name="caption">Its title.</param>
    /// <param name="offCentre">How far from the exact centre of the monitor it opens, as Windows' own.</param>
    protected BoxWindow(string caption, Vector offCentre)
    {
        this.offCentre = offCentre;
        Title = caption;
        Content = Root;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        SetResourceReference(BackgroundProperty, ThemeKeys.BoxBackground);
        SetResourceReference(FontFamilyProperty, SystemFonts.MessageFontFamilyKey);
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
    }

    /// <summary>The client area.</summary>
    internal Canvas Root { get; } = new();

    /// <summary>The buttons, from the left.</summary>
    internal IReadOnlyList<Button> Buttons => buttons;

    /// <summary>Gives the widths by which Windows lays a box out: of a text on one line, in the font its boxes are drawn in.</summary>
    /// <param name="fontSize">The font's size in pixels.</param>
    /// <returns>The width of a text in whole pixels, the spaces at its end included.</returns>
    protected static Func<string, int> WidthIn(double fontSize)
    {
        Typeface typeface = new(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        return text => (int)Math.Round(new FormattedText(
            text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, fontSize, foreground: null,
            numberSubstitution: null, TextFormattingMode.Display, pixelsPerDip: 1).WidthIncludingTrailingWhitespace);
    }

    /// <summary>Sets the client area's size and draws the strip of the buttons along its bottom.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="stripHeight">The strip's height.</param>
    protected void SetClient(int width, int height, int stripHeight)
    {
        (Root.Width, Root.Height) = (width, height);
        AddBand(ThemeKeys.BoxStrip, height - stripHeight, stripHeight);
    }

    /// <summary>Draws a band across the client area.</summary>
    /// <param name="colour">Its theme key.</param>
    /// <param name="top">Its top edge.</param>
    /// <param name="height">Its height.</param>
    protected void AddBand(string colour, int top, int height)
    {
        Rectangle band = new() { SnapsToDevicePixels = true };
        band.SetResourceReference(Shape.FillProperty, colour);
        Place(band, new PixelRect(0, top, (int)Root.Width, height));
    }

    /// <summary>Puts a text in the client area, broken into lines already.</summary>
    /// <param name="lines">The lines as they are drawn.</param>
    /// <param name="whole">The text as UI Automation reads it.</param>
    /// <param name="at">Its rectangle.</param>
    /// <param name="fontSize">The font's size.</param>
    /// <param name="lineHeight">The height of a line.</param>
    /// <param name="colour">Its theme key.</param>
    /// <returns>The text.</returns>
    protected TextBlock AddText(IReadOnlyList<string> lines, string whole, PixelRect at, int fontSize, int lineHeight, string colour)
    {
        TextBlock text = new()
        {
            Text = string.Join('\n', lines),
            FontSize = fontSize,
            LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, colour);
        AutomationProperties.SetName(text, whole);
        Place(text, at);
        return text;
    }

    /// <summary>Adds a button; the first is the default one and has the keyboard.</summary>
    /// <param name="text">Its text, <c>&amp;</c> before the access key.</param>
    /// <param name="at">Its rectangle.</param>
    /// <param name="fontSize">The size of its font.</param>
    /// <param name="isCancel">Whether Esc presses it.</param>
    /// <param name="pressed">What it does before the box closes.</param>
    protected void AddButton(string text, PixelRect at, int fontSize, bool isCancel, Action pressed)
    {
        Button button = new()
        {
            Content = MainWindow.ToAccessText(text),
            FontSize = fontSize,
            IsDefault = buttons.Count == 0,
            IsCancel = isCancel,
        };
        button.Click += (_, _) =>
        {
            pressed();
            Close();
        };
        Place(button, at);
        buttons.Add(button);
        if (button.IsDefault)
        {
            FocusManager.SetFocusedElement(this, button);
        }
    }

    /// <summary>Puts an element in the client area.</summary>
    /// <param name="element">The element.</param>
    /// <param name="at">Its rectangle.</param>
    protected void Place(FrameworkElement element, PixelRect at)
    {
        (element.Width, element.Height) = (at.Width, at.Height);
        Canvas.SetLeft(element, at.X);
        Canvas.SetTop(element, at.Y);
        Root.Children.Add(element);
    }

    /// <summary>
    /// Takes the icon off the caption, as a dialog of Windows' has none, and places the window
    /// before it shows. WPF gives it its size only afterwards, which the layout knows already.
    /// </summary>
    /// <param name="e">Nothing.</param>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowInteropHelper helper = new(this);
        User32.MakeDialogFrame(helper.Handle);
        double scale = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        User32.CentreOnMonitor(
            helper.Handle,
            helper.Owner != 0 ? helper.Owner : helper.Handle,
            (InPixels(Root.Width), InPixels(Root.Height)),
            (InPixels(offCentre.X), InPixels(offCentre.Y)));

        int InPixels(double length) => (int)Math.Round(length * scale);
    }
}
