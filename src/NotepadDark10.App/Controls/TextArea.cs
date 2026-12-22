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

using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using System.Windows.Threading;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Text;

namespace NotepadDark10.App.Controls;

/// <summary>
/// Draws the rows, the selection and the caret an <see cref="EditorView"/> gives, and turns keys,
/// typed text and the mouse into its moves and the editor's edits. Where things are is decided in
/// Core, in device pixels; this control turns those into WPF's units (docs/design/text-area.md).
/// </summary>
public class TextArea : FrameworkElement
{
    /// <summary>The blank left of the text at 100 % scaling, in pixels, as Notepad's.</summary>
    internal const int LeftMargin = 4;

    /// <summary>The blank right of it.</summary>
    internal const int RightMargin = 3;

    /// <summary>One notch of the mouse wheel, as Windows counts it.</summary>
    private const int WheelNotch = 120;

    private static readonly DependencyProperty BackgroundProperty = RegisterBrush("Background");
    private static readonly DependencyProperty TextBrushProperty = RegisterBrush("TextBrush");
    private static readonly DependencyProperty CaretBrushProperty = RegisterBrush("CaretBrush");
    private static readonly DependencyProperty SelectionBrushProperty = RegisterBrush("SelectionBrush");
    private static readonly DependencyProperty InactiveSelectionBrushProperty = RegisterBrush("InactiveSelectionBrush");
    private static readonly DependencyProperty SelectedTextBrushProperty = RegisterBrush("SelectedTextBrush");

    /// <summary>The rows' visuals, cut at the margins.</summary>
    private readonly ContainerVisual rowsLayer = new();

    /// <summary>The selection and the text on it, over the rows.</summary>
    private readonly DrawingVisual selectionLayer = new();

    /// <summary>The caret, over both; its opacity blinks.</summary>
    private readonly DrawingVisual caretLayer = new();

    /// <summary>The three layers, from the bottom.</summary>
    private readonly VisualCollection layers;

    /// <summary>The selected rows' text in the selection's colour, kept while they are shown.</summary>
    private Dictionary<RowLayout, DrawingGroup> selectedText = [];

    /// <summary>Shows and hides the caret.</summary>
    private readonly DispatcherTimer blink = new();

    /// <summary>The font's family.</summary>
    private string fontFamily = "Consolas";

    /// <summary>The font's size in points.</summary>
    private double fontPoints = 11;

    /// <summary>The zoom in percent (R-045).</summary>
    private int zoom = 100;

    /// <summary>The font as it is drawn now; null until something is shown, or when the font, the zoom or the scaling has changed.</summary>
    private WpfTextMeasurer? measurer;

    /// <summary>The clipboard.</summary>
    private IClipboard? clipboard;

    /// <summary>The file whose scan is watched.</summary>
    private FileText? scanned;

    /// <summary>1 while a refresh asked for by the scan waits for its turn.</summary>
    private int refreshing;

    /// <summary>What a drag does, if there is one.</summary>
    private DragMode drag;

    /// <summary>Where the mouse was last during a drag, in device pixels.</summary>
    private (int X, int Y) dragPoint;

    /// <summary>What the wheel turned and did not scroll yet, less than a notch.</summary>
    private int wheelRest;

    /// <summary>What the wheel tilted and did not scroll across yet, less than a notch.</summary>
    private int tiltRest;

    /// <summary>Whether the last layout pass could not read the file.</summary>
    private bool readFailed;

    /// <summary>The first half of a surrogate pair that Windows sends in two characters.</summary>
    private char highSurrogate;

    /// <summary>Makes the control, its colours those of the theme.</summary>
    public TextArea()
    {
        layers = new VisualCollection(this) { rowsLayer, selectionLayer, caretLayer };
        Focusable = true;
        FocusVisualStyle = null;
        Cursor = Cursors.IBeam;
        SetResourceReference(BackgroundProperty, ThemeKeys.TextAreaBackground);
        SetResourceReference(TextBrushProperty, ThemeKeys.TextAreaText);
        SetResourceReference(CaretBrushProperty, ThemeKeys.TextAreaCaret);
        SetResourceReference(SelectionBrushProperty, ThemeKeys.TextAreaSelection);
        SetResourceReference(InactiveSelectionBrushProperty, ThemeKeys.TextAreaInactiveSelection);
        SetResourceReference(SelectedTextBrushProperty, ThemeKeys.TextAreaSelectedText);

        // Each layer is drawn over an opaque background, so its text can have ClearType.
        RenderOptions.SetClearTypeHint(selectionLayer, ClearTypeHint.Enabled);
        blink.Tick += (_, _) => caretLayer.Opacity = 1 - caretLayer.Opacity;
    }

    /// <summary>What a mouse move does.</summary>
    private enum DragMode
    {
        /// <summary>Nothing: the button is up.</summary>
        None,

        /// <summary>Extends the selection by characters.</summary>
        Characters,

        /// <summary>Extends it by words, after a double click.</summary>
        Words,
    }

    /// <summary>Raised when what is shown has been brought up to date.</summary>
    internal event EventHandler? Updated;

    /// <summary>Raised when an edit or a copy was refused as over a limit: string 7 (R-052, R-054).</summary>
    internal event EventHandler? EditRefused;

    /// <summary>
    /// Raised when the text shown could not be read from its file (R-078), once until it can be
    /// again; not during the layout pass that met it, so that a message can show.
    /// </summary>
    internal event Action<Exception>? ReadFailed;

    /// <summary>Whether keys, typed text and the mouse reach the text; not while a large file is opened or saved. The view scrolls all the same.</summary>
    internal bool TakesInput { get; set; } = true;

    /// <summary>What is on the screen; null until <see cref="Attach(EditorView, IClipboard)"/>.</summary>
    internal EditorView? View { get; private set; }

    /// <summary>The font as it is drawn, for what has to match it.</summary>
    internal WpfTextMeasurer Measurer => measurer ??= MakeMeasurer();

    /// <summary>Whether the caret shows and the selection has its active colour: while the control has the keyboard.</summary>
    internal virtual bool IsActive => IsKeyboardFocused;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => layers.Count;

    /// <summary>Shows an editor's text, once for the life of the control.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="clipboard">The clipboard of Cut, Copy and Paste.</param>
    /// <exception cref="InvalidOperationException">The control shows an editor already.</exception>
    public void Attach(Editor editor, IClipboard clipboard) => Attach(new EditorView(editor, Measurer), clipboard);

    /// <summary>Shows a view of an editor's text, once for the life of the control; the view takes this control's font.</summary>
    /// <param name="view">The view, which nothing else lays out from now on.</param>
    /// <param name="clipboard">The clipboard of Cut, Copy and Paste.</param>
    /// <exception cref="InvalidOperationException">The control shows an editor already.</exception>
    public void Attach(EditorView view, IClipboard clipboard)
    {
        if (View is not null)
        {
            throw new InvalidOperationException("The text area shows an editor already.");
        }

        this.clipboard = clipboard;
        View = view;

        // After what the user does meanwhile: many maps can come at once.
        view.Post = action => Dispatcher.BeginInvoke(DispatcherPriority.Background, action);
        view.Changed += (_, _) => InvalidateArrange();
        InvalidateArrange();
    }

    /// <summary>Changes the zoom alone (R-045): the text's size, never the font.</summary>
    /// <param name="zoomPercent">The zoom, from 10 to 500.</param>
    public void SetZoom(int zoomPercent)
    {
        if (zoomPercent != zoom)
        {
            SetFont(fontFamily, fontPoints, zoomPercent);
        }
    }

    /// <summary>Changes the font (R-044) and the zoom (R-045).</summary>
    /// <param name="family">The font's family.</param>
    /// <param name="points">Its size in points.</param>
    /// <param name="zoomPercent">The zoom.</param>
    public void SetFont(string family, double points, int zoomPercent)
    {
        (fontFamily, fontPoints, zoom) = (family, points, zoomPercent);
        measurer = null;
        InvalidateArrange();
    }

    /// <summary>Does what a key does in Notepad's text area.</summary>
    /// <param name="key">The key, by its virtual key, so that the keyboard layout does not matter.</param>
    /// <param name="modifiers">What is held with it.</param>
    /// <param name="isRepeat">Whether it is held down and repeats.</param>
    /// <returns>Whether the key is the text area's.</returns>
    internal bool Press(Key key, ModifierKeys modifiers, bool isRepeat = false)
    {
        // With Alt a key is a menu's, or with Ctrl, as AltGr, a character to come.
        if (View is not { } view || (modifiers & (ModifierKeys.Alt | ModifierKeys.Windows)) != 0)
        {
            return false;
        }

        if (!TakesInput)
        {
            return true;
        }

        Editor editor = view.Editor;
        bool control = modifiers.HasFlag(ModifierKeys.Control);
        bool shift = modifiers.HasFlag(ModifierKeys.Shift);

        // A held key goes on as fast as the maps of long lines come, and stops when it is let go.
        if (isRepeat && !control && view.IsMoveWaiting && key is Key.Up or Key.Down or Key.PageUp or Key.PageDown)
        {
            return true;
        }

        EditResult result = EditResult.Done;
        switch (key)
        {
            case Key.Left when control: editor.MoveWordLeft(shift); break;
            case Key.Left: editor.MoveLeft(shift); break;
            case Key.Right when control: editor.MoveWordRight(shift); break;
            case Key.Right: editor.MoveRight(shift); break;
            case Key.Home when control: editor.MoveToStart(shift); break;
            case Key.Home: editor.MoveToLineStart(shift); break;
            case Key.End when control: editor.MoveToEnd(shift); break;
            case Key.End: editor.MoveToLineEnd(shift); break;
            case Key.Up or Key.Down when control: return true;
            case Key.Up: view.MoveUp(shift); return true;
            case Key.Down: view.MoveDown(shift); return true;
            case Key.PageUp when control: view.ScrollAcrossByCtrlPageUp(); return true;
            case Key.PageUp: view.PageUp(shift); return true;
            case Key.PageDown when control: view.ScrollAcrossByCtrlPageDown(); return true;
            case Key.PageDown: view.PageDown(shift); return true;

            case Key.Back when control: result = editor.DeleteWordBack(); break;
            case Key.Back: result = editor.Backspace(); break;
            case Key.Delete when control: result = editor.DeleteWordForward(); break;
            case Key.Delete when shift && editor.HasSelection: result = editor.Cut(clipboard!); break;
            case Key.Delete: result = editor.DeleteForward(); break;
            case Key.Enter: result = editor.InsertLineBreak(); break;
            case Key.Tab when !control: result = editor.TypeText("\t"); break;

            case Key.Insert when control && !shift: Report(editor.Copy(clipboard!)); return true;
            case Key.Insert when shift && !control: result = editor.Paste(clipboard!); break;
            case Key.Insert: return true;
            case Key.A when control && !shift: editor.SelectAll(); return true;
            case Key.C when control && !shift: Report(editor.Copy(clipboard!)); return true;
            case Key.X when control && !shift: result = editor.Cut(clipboard!); break;
            case Key.V when control && !shift: result = editor.Paste(clipboard!); break;
            case Key.Z when control && !shift: result = editor.Undo(); break;
            default: return false;
        }

        view.EnsureCaretVisible();
        Report(result);
        return true;
    }

    /// <summary>Takes the left button pressed.</summary>
    /// <param name="point">Where, in WPF's units from the control's corner.</param>
    /// <param name="clicks">How many clicks in a row it is.</param>
    /// <param name="shift">Whether Shift is down.</param>
    internal void PointerDown(Point point, int clicks, bool shift)
    {
        if (View is not { } view || !TakesInput)
        {
            return;
        }

        dragPoint = ToPixels(point);
        if (clicks % 2 == 0)
        {
            drag = DragMode.Words;
            view.SelectWordAtPoint(dragPoint.X, dragPoint.Y);
        }
        else
        {
            drag = DragMode.Characters;
            view.MoveToPoint(dragPoint.X, dragPoint.Y, shift);
        }
    }

    /// <summary>
    /// Takes a move of the mouse; with the button down it selects. Outside the control each move
    /// scrolls a row, and a mouse held still there scrolls nothing, as in Notepad.
    /// </summary>
    /// <param name="point">Where the mouse is.</param>
    internal void PointerMove(Point point)
    {
        (int X, int Y) to = ToPixels(point);

        // WPF repeats a move when the layout changes under a still mouse.
        if (drag == DragMode.None || to == dragPoint || !TakesInput)
        {
            return;
        }

        dragPoint = to;
        if (drag == DragMode.Words)
        {
            View?.ExtendWordsToPoint(to.X, to.Y);
        }
        else
        {
            View?.MoveToPoint(to.X, to.Y, extend: true);
        }
    }

    /// <summary>Takes the button released, or the mouse lost to another window.</summary>
    internal void PointerUp() => drag = DragMode.None;

    /// <summary>Scrolls by a turn of the wheel, whole notches at a time (R-010).</summary>
    /// <param name="delta">The turn; a notch away from the user is 120.</param>
    internal void Wheel(int delta)
    {
        wheelRest += delta;
        int notches = wheelRest / WheelNotch;
        wheelRest -= notches * WheelNotch;
        if (notches == 0)
        {
            return;
        }

        // Windows gives -1 for a page a notch.
        int lines = SystemParameters.WheelScrollLines;
        if (lines < 0)
        {
            View?.ScrollPages(-notches);
        }
        else
        {
            View?.ScrollLines(-(long)notches * lines);
        }
    }

    /// <summary>Scrolls across by a tilt of the wheel, whole notches at a time (R-010).</summary>
    /// <param name="delta">The tilt; a notch to the right is 120.</param>
    internal void Tilt(int delta)
    {
        tiltRest += delta;
        int notches = tiltRest / WheelNotch;
        tiltRest -= notches * WheelNotch;
        if (notches != 0 && User32.GetWheelScrollChars(out uint chars))
        {
            View?.ScrollColumns(notches * (long)chars);
        }
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index) => layers[index];

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext) =>
        drawingContext.DrawRectangle((Brush?)GetValue(BackgroundProperty), null, new Rect(RenderSize));

    /// <summary>
    /// Brings the rows, the selection and the caret up to date in the same layout pass that places
    /// the control. A file that cannot be read leaves on the screen what was drawn before.
    /// </summary>
    /// <param name="finalSize">The control's size.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        try
        {
            BringUpToDate(finalSize);
            readFailed = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (!readFailed)
            {
                readFailed = true;
                Dispatcher.BeginInvoke(() => ReadFailed?.Invoke(e));
            }
        }

        return finalSize;
    }

    /// <summary>Lays the view out in a size and draws what changed.</summary>
    /// <param name="finalSize">The control's size.</param>
    private void BringUpToDate(Size finalSize)
    {
        if (View is { } view)
        {
            if (measurer?.PixelsPerDip != VisualTreeHelper.GetDpi(this).PixelsPerDip)
            {
                measurer = null;
            }

            // The mouse may have asked for the new font's measurer since the font changed.
            if (!ReferenceEquals(view.Measurer, Measurer))
            {
                Forget();
                view.Measurer = Measurer;
            }

            double scale = Measurer.PixelsPerDip;
            view.Resize(
                (int)Math.Round(finalSize.Width * scale), (int)Math.Round(finalSize.Height * scale),
                Scaled(LeftMargin), Scaled(RightMargin));
            WatchScan(view.Editor.Document.File);
            ShowRows(view, finalSize);
            ShowSelection(view);
            ShowCaret(view);
            Cursor = view.IsWaiting ? Cursors.Wait : Cursors.IBeam;
            Updated?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        InvalidateArrange();
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        e.Handled = e.Handled || Press(e.Key, e.KeyboardDevice.Modifiers, e.IsRepeat);
    }

    /// <summary>
    /// Types the characters Windows made of the keys: of the keyboard layout, with AltGr, a dead
    /// key or Alt and a number (R-042). Of the control characters it takes those Notepad does.
    /// </summary>
    /// <param name="e">The characters.</param>
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        string text = e.Text.Length > 0 ? e.Text : e.ControlText;
        if (View is not { } view || e.Handled || text.Length == 0)
        {
            return;
        }

        e.Handled = true;
        if (!TakesInput)
        {
            return;
        }

        StringBuilder typed = new();
        foreach (char c in text)
        {
            if (char.IsHighSurrogate(c))
            {
                highSurrogate = c;
            }
            else if (char.IsLowSurrogate(c))
            {
                if (highSurrogate != '\0')
                {
                    typed.Append(highSurrogate).Append(c);
                }

                highSurrogate = '\0';
            }
            else
            {
                highSurrogate = '\0';
                if (IsTyped(c))
                {
                    typed.Append(c);
                }
            }
        }

        EditResult result;
        if (text is "\r" or "\n")
        {
            // Ctrl+M and Ctrl+J; Enter comes as a key.
            result = view.Editor.InsertLineBreak();
        }
        else if (typed.Length > 0)
        {
            result = view.Editor.TypeText(typed.ToString());
        }
        else
        {
            return;
        }

        view.EnsureCaretVisible();
        Report(result);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        CaptureMouse();
        PointerDown(e.GetPosition(this), e.ClickCount, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        PointerMove(e.GetPosition(this));
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture();
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        PointerUp();
    }

    /// <summary>Scrolls; with Ctrl the wheel zooms, which is the window's to do (R-045).</summary>
    /// <param name="e">The turn.</param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!e.Handled && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            Wheel(e.Delta);
            e.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        InvalidateArrange();
    }

    /// <inheritdoc/>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        InvalidateArrange();
    }

    /// <summary>Whether a character Windows sends is typed: not a control character, but for the tab and the two Notepad takes.</summary>
    /// <param name="c">The character.</param>
    /// <returns>True for U+001E and U+001F, Ctrl+Shift+6 and Ctrl+Shift+- on a US keyboard.</returns>
    private static bool IsTyped(char c) => c is (>= ' ' and not '\u007F') or '\t' or '\u001E' or '\u001F';

    /// <summary>Declares the property a theme's brush comes in through.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The property.</returns>
    private static DependencyProperty RegisterBrush(string name) => DependencyProperty.Register(
        name, typeof(Brush), typeof(TextArea), new FrameworkPropertyMetadata(
            null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange, (d, _) => ((TextArea)d).Forget()));

    /// <summary>Makes the measurer of the font at the zoom and the display's scaling.</summary>
    /// <returns>The measurer.</returns>
    private WpfTextMeasurer MakeMeasurer()
    {
        double scale = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        return new WpfTextMeasurer(fontFamily, WpfTextMeasurer.PixelSizeOf(fontPoints, zoom, scale), scale);
    }

    /// <summary>Says that an edit was refused.</summary>
    /// <param name="result">What it did.</param>
    private void Report(EditResult result)
    {
        if (result == EditResult.TooLarge)
        {
            EditRefused?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Drops what is drawn, since the font or a colour has changed.</summary>
    private void Forget()
    {
        rowsLayer.Children.Clear();
        selectedText.Clear();
    }

    /// <summary>A length at 100 % scaling, at the display's.</summary>
    /// <param name="pixels">The length.</param>
    /// <returns>Device pixels.</returns>
    private int Scaled(int pixels) => (int)Math.Round(pixels * Measurer.PixelsPerDip);

    /// <summary>Turns a point into device pixels.</summary>
    /// <param name="point">The point in WPF's units.</param>
    /// <returns>The pixel it is on.</returns>
    private (int X, int Y) ToPixels(Point point) =>
        ((int)Math.Floor(point.X * Measurer.PixelsPerDip), (int)Math.Floor(point.Y * Measurer.PixelsPerDip));

    /// <summary>Turns a rectangle of Core's into WPF's units.</summary>
    /// <param name="r">The rectangle in device pixels.</param>
    /// <returns>The rectangle.</returns>
    private Rect ToUnits(PixelRect r)
    {
        double scale = Measurer.PixelsPerDip;
        return new Rect(r.X / scale, r.Y / scale, r.Width / scale, r.Height / scale);
    }

    /// <summary>
    /// Where the origin of a row's layout is, in WPF's units. Of a long line it is the stretch's,
    /// whose distance from the view's left edge is found in whole pixels first, so that a row far
    /// along the line is drawn as sharply as at its start.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <param name="row">The row, from the top.</param>
    /// <returns>The point.</returns>
    private Vector OriginOf(EditorView view, int row) =>
        new Vector(Scaled(LeftMargin) + (view.Rows[row].LayoutX - view.HorizontalOffset), (double)row * Measurer.LineHeight) / Measurer.PixelsPerDip;

    /// <summary>Places a visual for each row, drawing only the rows that were not shown before.</summary>
    /// <param name="view">The view.</param>
    /// <param name="size">The control's size.</param>
    private void ShowRows(EditorView view, Size size)
    {
        double left = Scaled(LeftMargin) / Measurer.PixelsPerDip;
        double right = Scaled(RightMargin) / Measurer.PixelsPerDip;
        rowsLayer.Clip = new RectangleGeometry(new Rect(left, 0, Math.Max(0, size.Width - left - right), size.Height));

        ILookup<RowLayout, RowVisual> before = rowsLayer.Children.Cast<RowVisual>().ToLookup(v => v.Layout);
        Dictionary<RowLayout, int> used = [];
        List<RowVisual> now = [];
        for (int i = 0; i < view.Rows.Count; i++)
        {
            // Rows of the same text share a layout, not a visual.
            RowLayout layout = view.Rows[i].Layout;
            int nth = used.GetValueOrDefault(layout);
            used[layout] = nth + 1;
            RowVisual visual = before[layout].ElementAtOrDefault(nth) ?? DrawRow(layout);
            visual.Offset = OriginOf(view, i);
            now.Add(visual);
        }

        if (!now.SequenceEqual(rowsLayer.Children.Cast<RowVisual>()))
        {
            rowsLayer.Children.Clear();
            now.ForEach(v => rowsLayer.Children.Add(v));
        }
    }

    /// <summary>Draws a row in a visual of its own.</summary>
    /// <param name="layout">The row.</param>
    /// <returns>The visual, its origin the row's.</returns>
    private RowVisual DrawRow(RowLayout layout)
    {
        RowVisual visual = new(layout);
        RenderOptions.SetClearTypeHint(visual, ClearTypeHint.Enabled);
        using DrawingContext context = visual.RenderOpen();
        DrawText(layout, (Brush?)GetValue(TextBrushProperty), context);
        return visual;
    }

    /// <summary>Draws a row's text, each stretch where Core placed it and on GDI's baseline.</summary>
    /// <param name="layout">The row.</param>
    /// <param name="brush">The text's colour.</param>
    /// <param name="context">Where to draw, its origin the row's.</param>
    private void DrawText(RowLayout layout, Brush? brush, DrawingContext context)
    {
        // WPF draws several times as slowly with a brush that is not frozen, and one that follows
        // Windows' colours cannot be. When such a brush changes in place, WPF calls the
        // property's callback, which forgets what was drawn with the copy.
        Brush? frozen = (Brush?)brush?.GetCurrentValueAsFrozen();
        double scale = Measurer.PixelsPerDip;
        foreach (RowSegment segment in layout.Segments.Where(s => s.Kind != RowSegmentKind.Tab))
        {
            using TextLine line = Measurer.Formatter.Format(layout.Text.Substring(segment.Start, segment.Length), frozen);
            double top = Math.Round(Measurer.Ascent - (line.Baseline * scale), MidpointRounding.AwayFromZero);
            line.Draw(context, new Point(segment.X / scale, top / scale), InvertAxes.None);
        }
    }

    /// <summary>Draws the selection over the rows: its rectangles, and in them the rows' text in its own colour.</summary>
    /// <param name="view">The view.</param>
    private void ShowSelection(EditorView view)
    {
        Brush? back = (Brush?)GetValue(IsActive ? SelectionBrushProperty : InactiveSelectionBrushProperty);
        Dictionary<RowLayout, DrawingGroup> kept = [];
        using (DrawingContext context = selectionLayer.RenderOpen())
        {
            foreach (PixelRect pixels in view.SelectionRectangles)
            {
                int row = pixels.Y / Measurer.LineHeight;
                RowLayout layout = view.Rows[row].Layout;
                if (!selectedText.TryGetValue(layout, out DrawingGroup? text) && !kept.TryGetValue(layout, out text))
                {
                    text = new DrawingGroup();
                    using DrawingContext inner = text.Open();
                    DrawText(layout, (Brush?)GetValue(SelectedTextBrushProperty), inner);
                }

                kept[layout] = text;
                Rect rectangle = ToUnits(pixels);
                Vector origin = OriginOf(view, row);
                context.DrawRectangle(back, null, rectangle);
                context.PushClip(new RectangleGeometry(rectangle));
                context.PushTransform(new TranslateTransform(origin.X, origin.Y));
                context.DrawDrawing(text);
                context.Pop();
                context.Pop();
            }
        }

        selectedText = kept;
    }

    /// <summary>Draws the caret where it is now, shown, and starts its blinking anew.</summary>
    /// <param name="view">The view.</param>
    private void ShowCaret(EditorView view)
    {
        blink.Stop();
        using DrawingContext context = caretLayer.RenderOpen();
        if (!IsActive || view.CaretRectangle is not { } caret)
        {
            return;
        }

        int width = Math.Max(1, (int)Math.Round(SystemParameters.CaretWidth * Measurer.PixelsPerDip));
        context.DrawRectangle((Brush?)GetValue(CaretBrushProperty), null, ToUnits(caret with { Width = width }));
        caretLayer.Opacity = 1;
        uint interval = User32.GetCaretBlinkTime();
        if (interval is not 0 and not User32.NoBlink)
        {
            blink.Interval = TimeSpan.FromMilliseconds(interval);
            blink.Start();
        }
    }

    /// <summary>Follows the scan of the file shown, whose counts the scroll bars show.</summary>
    /// <param name="file">The file; null for a new text.</param>
    private void WatchScan(FileText? file)
    {
        if (!ReferenceEquals(file, scanned))
        {
            scanned?.Progress -= OnScanProgress;
            scanned = file;
            scanned?.Progress += OnScanProgress;
        }
    }

    /// <summary>Passes the scan's progress on from its thread to this control's.</summary>
    /// <param name="sender">The file.</param>
    /// <param name="e">Nothing.</param>
    private void OnScanProgress(object? sender, EventArgs e)
    {
        if (Interlocked.Exchange(ref refreshing, 1) == 0)
        {
            Dispatcher.BeginInvoke(() =>
            {
                Interlocked.Exchange(ref refreshing, 0);
                View?.Refresh();
            });
        }
    }

    /// <summary>The visual of one row.</summary>
    /// <param name="layout">The row it draws.</param>
    private sealed class RowVisual(RowLayout layout) : DrawingVisual
    {
        /// <summary>The row it draws.</summary>
        public RowLayout Layout { get; } = layout;
    }
}
