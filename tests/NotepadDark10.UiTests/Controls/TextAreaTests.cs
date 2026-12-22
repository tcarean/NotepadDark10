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
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using NotepadDark10.App.Controls;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.UiTests.Controls;

/// <summary><see cref="TextArea"/> and <see cref="TextAreaHost"/>: what they draw, and what keys, text and the mouse do.</summary>
[Collection(OnStaThread.Name)]
public class TextAreaTests
{
    /// <summary>100 lines, the first of 200 characters.</summary>
    private static readonly string Long = new string('x', 200) + string.Concat(Enumerable.Range(2, 99).Select(i => $"\r\nline {i:000}"));

    private static Color Of(string key) => TextAreaStage.Colors[key];

    /// <summary>The pixels of a rectangle that differ from a colour.</summary>
    private static int Differing(Func<int, int, Color> pixel, Color from, int x, int y, int width, int height) =>
        Enumerable.Range(x, width).Sum(i => Enumerable.Range(y, height).Count(j => pixel(i, j) != from));

    [Fact]
    public void TheText_IsDrawnInItsCells_OnTheBackground()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("HH\r\n\tH");
            stage.Area.Active = false;
            Func<int, int, Color> pixel = stage.Draw();
            Color back = Of(ThemeKeys.TextAreaBackground);
            Assert.True(Differing(pixel, back, 4, 0, 8, 18) > 10, "the first cell");
            Assert.True(Differing(pixel, back, 12, 0, 8, 18) > 10, "the second cell");
            Assert.True(Differing(pixel, back, 68, 18, 8, 18) > 10, "the cell after the tab");
            Assert.Equal(0, Differing(pixel, back, 0, 0, 4, 524));
            Assert.Equal(0, Differing(pixel, back, 20, 0, 747, 18));
            Assert.Equal(0, Differing(pixel, back, 4, 18, 64, 18));
            Assert.Equal(0, Differing(pixel, back, 4, 36, 763, 488));
        });
    }

    [Theory]
    [InlineData(true, ThemeKeys.TextAreaSelection)]
    [InlineData(false, ThemeKeys.TextAreaInactiveSelection)]
    public void TheSelection_IsDrawnWhereCoreSays_InTheThemesColours(bool active, string key)
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha beta");
            stage.Area.Active = active;
            stage.Select(10, 6);
            Func<int, int, Color> pixel = stage.Draw();
            Color selection = Of(key);

            // Cells 6 to 9 and the pixel after them; the caret is on the first pixel.
            Assert.Equal(active ? Of(ThemeKeys.TextAreaCaret) : selection, pixel(52, 0));
            for (int x = 53; x < 85; x++)
            {
                Assert.Equal(selection, pixel(x, 0));
            }

            Assert.Equal(Of(ThemeKeys.TextAreaBackground), pixel(51, 0));
            Assert.Equal(Of(ThemeKeys.TextAreaBackground), pixel(85, 0));
            Assert.Equal(Of(ThemeKeys.TextAreaBackground), pixel(60, 18));

            // The selected letters are a mix of the selection and its text's yellow: never darker than both.
            Assert.Contains(Enumerable.Range(53, 32), x => Enumerable.Range(0, 18).Any(y => pixel(x, y).R > 200 && pixel(x, y).G > 200));
        });
    }

    [Fact]
    public void TheCaret_IsDrawnWhileTheControlHasTheKeyboard()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("ab\r\ncd");
            stage.Press(Key.End, ModifierKeys.Control);
            Func<int, int, Color> pixel = stage.Draw();
            Color caret = Of(ThemeKeys.TextAreaCaret);
            Assert.All(Enumerable.Range(18, 18), y => Assert.Equal(caret, pixel(20, y)));
            Assert.NotEqual(caret, pixel(21, 18));
            Assert.NotEqual(caret, pixel(20, 17));
            Assert.NotEqual(caret, pixel(20, 36));

            stage.Area.Active = false;
            stage.Area.InvalidateArrange();
            Assert.NotEqual(caret, stage.Draw()(20, 18));
        });
    }

    [Fact]
    public void AtAnotherScaling_TheTextIsLaidOutForIt()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("HH\r\nH", scale: 1.5);
            Assert.Equal(1.5, stage.Area.Measurer.PixelsPerDip);
            stage.Press(Key.End);
            Assert.True(stage.Area.Measurer.TryGetSimpleAdvance('H', out int advance));
            Assert.Equal(12, advance);
            Func<int, int, Color> pixel = stage.Draw();
            Assert.Equal(Of(ThemeKeys.TextAreaCaret), pixel(6 + 24, 5));
            Assert.Equal(Of(ThemeKeys.TextAreaCaret), pixel(6 + 24, stage.Area.Measurer.LineHeight - 1));
        });
    }

    [Fact]
    public void ATypedCharacter_IsShownInOneLayoutPass_AndDrawsItsRowAlone()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(Long);
            ContainerVisual rows = (ContainerVisual)VisualTreeHelper.GetChild(stage.Area, 0);
            Visual[] before = [.. rows.Children];
            int updates = 0;
            stage.Area.Updated += (_, _) => updates++;
            stage.Type("y");
            Assert.Equal(1, updates);
            Visual[] after = [.. rows.Children];
            Assert.Equal(29, after.Length);
            Assert.Equal(1, before.Zip(after).Count(p => !ReferenceEquals(p.First, p.Second)));
        });
    }

    /// <summary>What each key does to <c>alpha beta</c>, <c>gamma</c>, with the caret or the selection as the state shows it.</summary>
    [Theory]
    [InlineData(Key.Left, ModifierKeys.None, 8, 8, "alpha b|eta\r\ngamma")]
    [InlineData(Key.Right, ModifierKeys.None, 8, 8, "alpha bet|a\r\ngamma")]
    [InlineData(Key.Right, ModifierKeys.Shift, 8, 8, "alpha be[t]a\r\ngamma")]
    [InlineData(Key.Left, ModifierKeys.Control, 8, 8, "alpha |beta\r\ngamma")]
    [InlineData(Key.Right, ModifierKeys.Control, 2, 2, "alpha |beta\r\ngamma")]
    [InlineData(Key.Right, ModifierKeys.Control | ModifierKeys.Shift, 0, 0, "[alpha ]beta\r\ngamma")]
    [InlineData(Key.Home, ModifierKeys.None, 8, 8, "|alpha beta\r\ngamma")]
    [InlineData(Key.End, ModifierKeys.Shift, 8, 8, "alpha be[ta]\r\ngamma")]
    [InlineData(Key.Home, ModifierKeys.Control, 14, 14, "|alpha beta\r\ngamma")]
    [InlineData(Key.End, ModifierKeys.Control, 2, 2, "alpha beta\r\ngamma|")]
    [InlineData(Key.Down, ModifierKeys.None, 2, 2, "alpha beta\r\nga|mma")]
    [InlineData(Key.Up, ModifierKeys.None, 14, 14, "al|pha beta\r\ngamma")]
    [InlineData(Key.Down, ModifierKeys.Shift, 2, 2, "al[pha beta\r\nga]mma")]
    [InlineData(Key.Down, ModifierKeys.Control, 2, 2, "al|pha beta\r\ngamma")]
    [InlineData(Key.PageDown, ModifierKeys.None, 2, 2, "al|pha beta\r\ngamma")]
    [InlineData(Key.PageUp, ModifierKeys.None, 14, 14, "alpha beta\r\nga|mma")]
    [InlineData(Key.Back, ModifierKeys.None, 8, 8, "alpha b|ta\r\ngamma")]
    [InlineData(Key.Back, ModifierKeys.Shift, 8, 8, "alpha b|ta\r\ngamma")]
    [InlineData(Key.Back, ModifierKeys.Control, 8, 8, "alpha |ta\r\ngamma")]
    [InlineData(Key.Delete, ModifierKeys.None, 8, 8, "alpha be|a\r\ngamma")]
    [InlineData(Key.Delete, ModifierKeys.Shift, 8, 8, "alpha be|a\r\ngamma")]
    [InlineData(Key.Delete, ModifierKeys.Control, 2, 2, "al|beta\r\ngamma")]
    [InlineData(Key.Delete, ModifierKeys.Control | ModifierKeys.Shift, 0, 6, "|beta\r\ngamma")]
    [InlineData(Key.Enter, ModifierKeys.None, 5, 6, "alpha\r\n|beta\r\ngamma")]
    [InlineData(Key.Enter, ModifierKeys.Shift, 5, 6, "alpha\r\n|beta\r\ngamma")]
    [InlineData(Key.Enter, ModifierKeys.Control, 5, 6, "alpha\r\n|beta\r\ngamma")]
    [InlineData(Key.Tab, ModifierKeys.None, 5, 6, "alpha\t|beta\r\ngamma")]
    [InlineData(Key.Tab, ModifierKeys.Shift, 5, 6, "alpha\t|beta\r\ngamma")]
    [InlineData(Key.Insert, ModifierKeys.None, 8, 8, "alpha be|ta\r\ngamma")]
    [InlineData(Key.A, ModifierKeys.Control, 8, 8, "[alpha beta\r\ngamma]")]
    public void R040_AKey_DoesWhatItDoesInNotepad(Key key, ModifierKeys held, long anchor, long caret, string after)
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha beta\r\ngamma");
            stage.Select(anchor, caret);
            Assert.True(stage.Press(key, held), "the key was not taken");
            Assert.Equal(after, stage.State);
        });
    }

    [Theory]
    [InlineData(Key.X, ModifierKeys.Control, "|beta", "alpha ")]
    [InlineData(Key.Delete, ModifierKeys.Shift, "|beta", "alpha ")]
    [InlineData(Key.C, ModifierKeys.Control, "[alpha ]beta", "alpha ")]
    [InlineData(Key.Insert, ModifierKeys.Control, "[alpha ]beta", "alpha ")]
    [InlineData(Key.V, ModifierKeys.Control, "held|beta", "held")]
    [InlineData(Key.Insert, ModifierKeys.Shift, "held|beta", "held")]
    [InlineData(Key.Delete, ModifierKeys.None, "|beta", "held")]
    public void TheClipboardsKeys_CutCopyAndPaste(Key key, ModifierKeys held, string after, string clipboard)
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha beta");
            stage.Clipboard.Held = "held";
            stage.Select(0, 6);
            Assert.True(stage.Press(key, held), "the key was not taken");
            Assert.Equal((after, clipboard), (stage.State, stage.Clipboard.Held));
        });
    }

    [Fact]
    public void CtrlZ_UndoesAndDoesAgain()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new();
            stage.Type("a");
            stage.Type("b");
            stage.Press(Key.Z, ModifierKeys.Control);
            Assert.Equal("|", stage.State);
            stage.Press(Key.Z, ModifierKeys.Control);
            Assert.Equal("[ab]", stage.State);
        });
    }

    /// <summary>AltGr is Ctrl and Alt: the key makes a character, which comes as text.</summary>
    [Theory]
    [InlineData(Key.V, ModifierKeys.Control | ModifierKeys.Alt)]
    [InlineData(Key.Back, ModifierKeys.Alt)]
    [InlineData(Key.B, ModifierKeys.Control)]
    [InlineData(Key.A, ModifierKeys.None)]
    [InlineData(Key.Tab, ModifierKeys.Control)]
    [InlineData(Key.Escape, ModifierKeys.None)]
    public void AKeyOfSomethingElse_IsLeft(Key key, ModifierKeys held)
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha");
            stage.Clipboard.Held = "held";
            Assert.False(stage.Press(key, held));
            Assert.Equal("|alpha", stage.State);
        });
    }

    /// <summary>Windows gives the text whole: of a dead key and a letter, <c>é</c>; of AltGr, <c>€</c>; of the Romanian layout, <c>ș</c>.</summary>
    [Theory]
    [InlineData("é", "", "é|")]
    [InlineData("€", "", "€|")]
    [InlineData("\u0219", "", "\u0219|")]
    [InlineData("\U0001F600", "", "\U0001F600|")]
    [InlineData("\u0007", "", "|")]
    [InlineData("", "\u001B", "|")]
    [InlineData("", "\u0002", "|")]
    [InlineData("", "\u007F", "|")]
    [InlineData("", "\t", "\t|")]
    [InlineData("", "\n", "\r\n|")]
    [InlineData("", "\r", "\r\n|")]
    [InlineData("", "\u001E", "\u001E|")]
    [InlineData("", "\u001F", "\u001F|")]
    public void TypedText_GoesIn_WithoutTheControlCharactersNotepadDrops(string text, string control, string after)
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new();
            stage.Type(text, control);
            Assert.Equal(after, stage.State);
        });
    }

    [Fact]
    public void ASurrogatePairSentInHalves_IsTypedWhole()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new();
            stage.Type("\uD83D");
            Assert.Equal("|", stage.State);
            stage.Type("\uDE00");
            Assert.Equal("\U0001F600|", stage.State);
        });
    }

    [Fact]
    public void R040_AClickPlacesTheCaret_ADragSelects_AndShiftClickExtends()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha beta\r\ngamma");
            stage.Area.PointerDown(new Point(4 + (8 * 2), 9), 1, shift: false);
            Assert.Equal("al|pha beta\r\ngamma", stage.State);
            stage.Area.PointerMove(new Point(4 + (8 * 3), 27));
            Assert.Equal("al[pha beta\r\ngam]ma", stage.State);
            stage.Area.PointerUp();
            stage.Area.PointerMove(new Point(4, 9));
            Assert.Equal("al[pha beta\r\ngam]ma", stage.State);
            stage.Area.PointerDown(new Point(4, 9), 1, shift: true);
            stage.Area.PointerUp();
            Assert.Equal("[al]pha beta\r\ngamma", stage.State);
            stage.Area.PointerDown(new Point(4 + (8 * 3), 9), 2, shift: false);
            Assert.Equal("[alpha ]beta\r\ngamma", stage.State);
            stage.Area.PointerMove(new Point(4 + (8 * 8), 9));
            Assert.Equal("[alpha beta]\r\ngamma", stage.State);
            stage.Area.PointerUp();
            stage.Area.PointerDown(new Point(4 + (8 * 3), 9), 3, shift: false);
            Assert.Equal("alp|ha beta\r\ngamma", stage.State);
        });
    }

    /// <summary>
    /// A theme's brush can follow Windows' colours, so it changes in place and cannot be frozen,
    /// and a page of text takes WPF several times as long to draw with such a brush.
    /// </summary>
    [Fact]
    public void TheText_IsDrawnWithFrozenBrushes_AndFollowsAColourThatChangesInPlace()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha");
            SolidColorBrush brush = Assert.IsType<SolidColorBrush>(stage.Area.FindResource(ThemeKeys.TextAreaText));
            Assert.False(brush.IsFrozen);
            GlyphRunDrawing[] glyphs = [.. Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(stage.Area))
                .Select(i => VisualTreeHelper.GetChild(stage.Area, i)).OfType<ContainerVisual>().SelectMany(v => v.Children.OfType<DrawingVisual>())
                .SelectMany(v => v.Drawing.Children.SelectMany(GlyphsOf))];
            Assert.NotEmpty(glyphs);
            Assert.All(glyphs, g => Assert.True(g.ForegroundBrush.IsFrozen));

            Assert.Equal(0, Pixels(Colors.Red));
            brush.Color = Colors.Red;
            Assert.True(Pixels(Colors.Red) > 10, "the text is red");

            int Pixels(Color color)
            {
                Func<int, int, Color> pixel = stage.Draw();
                return Enumerable.Range(10, 40).Sum(x => Enumerable.Range(0, 18).Count(y => pixel(x, y) == color));
            }
        });

        static IEnumerable<GlyphRunDrawing> GlyphsOf(Drawing drawing) => drawing switch
        {
            GlyphRunDrawing glyph => [glyph],
            DrawingGroup group => group.Children.SelectMany(GlyphsOf),
            _ => [],
        };
    }

    [Fact]
    public void DeletingTheWordDoubleClicked_WithTheButtonStillDown_LeavesNothingToSelectAfterIt()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new("alpha beta");
            stage.Area.PointerDown(new Point(4 + (8 * 8), 9), 2, shift: false);
            stage.Press(Key.Delete);
            stage.Area.PointerMove(new Point(5 + (8 * 8), 9));
            stage.Type("x");
            Assert.Equal("alpha x|", stage.State);
        });
    }

    /// <summary>Notepad scrolls a row for each move outside it, and nothing while the mouse is held still there.</summary>
    [Fact]
    public void R040_ADragBelowTheTextArea_ScrollsARowAMove()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(Long);
            stage.Area.PointerDown(new Point(20, 9), 1, shift: false);
            stage.Area.PointerMove(new Point(20, 600));
            Assert.Equal(1, stage.Area.View!.Vertical.Value);
            stage.Area.PointerMove(new Point(20, 600));
            Assert.Equal(1, stage.Area.View.Vertical.Value);
            stage.Area.PointerMove(new Point(21, 600));
            Assert.Equal(2, stage.Area.View.Vertical.Value);
        });
    }

    [Fact]
    public void TheWheel_ScrollsByWindowsLines_AWholeNotchAtATime()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(Long);
            int lines = SystemParameters.WheelScrollLines;
            stage.Area.Wheel(-60);
            Assert.Equal(0, stage.Area.View!.Vertical.Value);
            stage.Area.Wheel(-60);
            Assert.Equal(lines, stage.Area.View.Vertical.Value);
            stage.Area.Wheel(-240);
            Assert.Equal(3 * lines, stage.Area.View.Vertical.Value);
            stage.Area.Wheel(360);
            Assert.Equal(0, stage.Area.View.Vertical.Value);
        });
    }

    /// <summary>A tilt of the wheel scrolls across by Windows' characters a notch, 3 average characters on the reference machine (R-010).</summary>
    [Fact]
    public void TiltingTheWheel_ScrollsAcrossByWindowsCharacters_AWholeNotchAtATime()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(Long);
            Assert.True(User32.GetWheelScrollChars(out uint chars));
            long notch = chars * stage.Area.Measurer.AverageCharWidth;
            stage.Area.Tilt(60);
            Assert.Equal(0, stage.Area.View!.HorizontalOffset);
            stage.Area.Tilt(60);
            Assert.Equal(notch, stage.Area.View.HorizontalOffset);
            stage.Area.Tilt(240);
            Assert.Equal(3 * notch, stage.Area.View.HorizontalOffset);
            stage.Area.Tilt(-360);
            Assert.Equal(0, stage.Area.View.HorizontalOffset);
        });
    }

    [Fact]
    public void AnotherFontOrZoom_LaysTheTextOutAgain()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(Long);
            stage.Area.SetFont("Consolas", 11, 200);
            stage.Update();
            Assert.Equal(WpfTextMeasurer.PixelSizeOf(22, 100, 1), WpfTextMeasurer.PixelSizeOf(11, 200, 1));
            Assert.Equal(524 / stage.Area.Measurer.LineHeight, stage.Area.View!.Rows.Count);
            Assert.True(stage.Area.Measurer.LineHeight > 30, "twice the size");
        });
    }

    /// <summary>The mouse asks for the font to turn its place into pixels, which can come before the layout pass.</summary>
    [Fact]
    public void AnotherFont_ReachesTheView_AlsoWhenTheMouseComesFirst()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(Long);
            stage.Area.SetFont("Consolas", 11, 200);
            stage.Area.PointerDown(new Point(20, 9), 1, shift: false);
            stage.Update();
            Assert.Same(stage.Area.Measurer, stage.Area.View!.Measurer);
            Assert.Equal(524 / stage.Area.Measurer.LineHeight, stage.Area.View.Rows.Count);
        });
    }

    [Fact]
    public void HalfASurrogatePair_IsForgottenAtTheNextCharacter()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new();
            stage.Type("\uD83D");
            stage.Type("a");
            stage.Type("\uDE00");
            Assert.Equal("a|", stage.State);
        });
    }

    [Fact]
    public void AScanThatGoesOn_BringsTheScrollBarUpToDate()
    {
        Ui.Run(() =>
        {
            string path = System.IO.Path.GetTempFileName();
            try
            {
                System.IO.File.WriteAllText(path, Long);
                FileOpenOptions options = new(1252, new App.Services.WindowsTextUnicodeTest()) { SynchronousScanLimit = 0 };
                using TextAreaStage stage = new();
                stage.Editor.Load(FileOpener.Open(path, null, options).Document!);
                stage.Update();
                stage.Editor.Document.File!.Completion.Wait();
                System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                stage.Update();
                Assert.Equal(71, stage.Area.View!.Vertical.LargestValue);
                stage.Editor.Document.Dispose();
            }
            finally
            {
                System.IO.File.Delete(path);
            }
        });
    }

    [Fact]
    public void TheScrollBars_AreAlwaysThere_AndDisabledWhileTheTextFits()
    {
        Ui.Run(() =>
        {
            Editor editor = new(TextDocument.CreateEmpty(1252));
            TextAreaHost host = new();
            host.Attach(editor, new TextAreaStage.MemoryClipboard());
            ScrollBar[] bars = [.. host.Children.OfType<ScrollBar>()];
            Assert.Equal([Orientation.Vertical, Orientation.Horizontal], bars.Select(b => b.Orientation));
            Layout();
            Assert.All(bars, b => Assert.Equal((false, Visibility.Visible), (b.IsEnabled, b.Visibility)));

            editor.TypeText(Long);
            editor.MoveToStart(extend: false);
            Layout();
            Assert.All(bars, b => Assert.True(b.IsEnabled));
            Assert.Equal((0, host.TextArea.View!.Vertical.LargestValue), (bars[0].Value, bars[0].Maximum));
            Assert.Equal(host.TextArea.View.Horizontal.LargestValue, bars[1].Maximum);

            bars[0].RaiseEvent(new ScrollEventArgs(ScrollEventType.SmallIncrement, 1));
            Assert.Equal((1, 1), (host.TextArea.View.Vertical.Value, bars[0].Value));
            bars[0].RaiseEvent(new ScrollEventArgs(ScrollEventType.LargeIncrement, 99));
            Assert.Equal(host.TextArea.View.RowsPerPage, host.TextArea.View.Vertical.Value);
            bars[0].RaiseEvent(new ScrollEventArgs(ScrollEventType.ThumbTrack, 12.4));
            Assert.Equal((12, 12), (host.TextArea.View.Vertical.Value, bars[0].Value));
            bars[1].RaiseEvent(new ScrollEventArgs(ScrollEventType.SmallIncrement, 1));
            Assert.Equal((8, 8), (host.TextArea.View.HorizontalOffset, bars[1].Value));

            void Layout()
            {
                host.Measure(new Size(784, 541));
                host.Arrange(new Rect(0, 0, 784, 541));
                host.UpdateLayout();
            }
        });
    }

    /// <summary>While a large file is saved nothing edits the text or moves the caret (R-056); the wheel scrolls.</summary>
    [Fact]
    public void R056_WhileItTakesNoInput_TheTextAndTheCaretStay()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(string.Concat(Enumerable.Repeat("alpha\r\n", 200)));
            stage.Select(0, 3);
            string before = stage.State;
            stage.Area.PointerDown(new Point(20, 20), 1, shift: false);
            stage.Select(0, 3);
            stage.Area.TakesInput = false;

            stage.Area.PointerMove(new Point(60, 60));
            stage.Area.PointerDown(new Point(60, 60), 1, shift: false);
            stage.Type("x");
            Assert.All(new[] { Key.Delete, Key.Enter, Key.Right, Key.Down, Key.PageDown, Key.Tab }, k => Assert.True(stage.Press(k), k.ToString()));
            stage.Press(Key.V, ModifierKeys.Control);
            Assert.Equal(before, stage.State);

            stage.Area.Wheel(-120);
            Assert.NotEqual(0, stage.Area.View!.TopOffset);
            stage.Area.TakesInput = true;
            stage.Type("x");
            Assert.StartsWith("x|ha", stage.State, StringComparison.Ordinal);
        });
    }

    /// <summary>An edit or a copy over a limit, by any key, is told once and changes nothing (R-052, R-054).</summary>
    [Fact]
    public void R052_AnEditOverTheLimit_IsTold()
    {
        Ui.Run(() =>
        {
            using TextAreaStage stage = new(TextDocument.CreateEmpty(1252), new EditorLimits { MaxFileBytes = 3, MaxClipboardUnits = 2 });
            int refused = 0;
            stage.Area.EditRefused += (_, _) => refused++;
            stage.Type("abc");
            Assert.Equal(0, refused);

            stage.Type("d");
            stage.Press(Key.Enter);
            stage.Clipboard.Held = "xy";
            stage.Press(Key.V, ModifierKeys.Control);
            stage.Press(Key.A, ModifierKeys.Control);
            stage.Press(Key.C, ModifierKeys.Control);
            stage.Press(Key.X, ModifierKeys.Control);

            Assert.Equal((5, "[abc]", "xy"), (refused, stage.State, stage.Clipboard.Held));
        });
    }

    /// <summary>A file that cannot be read while it is drawn is told once, until it can be drawn again; the control stays (R-078).</summary>
    [Fact]
    public void R078_AFileThatCannotBeRead_IsToldOnce_UntilItCanBeDrawnAgain()
    {
        Ui.Run(() =>
        {
            FailingSource source = new(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("alpha\r\n", 5000))));
            FileText file = new(source, TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
            file.Scan(long.MaxValue);
            using TextAreaStage stage = new(TextDocument.FromFile(file, "big.log", 1252));
            List<Exception> told = [];
            stage.Area.ReadFailed += told.Add;

            // Another font has the layout pass read the rows again.
            source.Fails = true;
            stage.Area.SetZoom(110);
            stage.Update();
            Assert.Empty(told);
            RunWhatWaits();
            stage.Area.InvalidateArrange();
            stage.Update();
            RunWhatWaits();
            Assert.IsType<IOException>(Assert.Single(told));

            source.Fails = false;
            stage.Area.InvalidateArrange();
            stage.Update();
            source.Fails = true;
            stage.Area.SetZoom(120);
            stage.Update();
            RunWhatWaits();
            Assert.Equal(2, told.Count);
        });

        static void RunWhatWaits() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
    }

    /// <summary>A file in memory whose reads fail when the test says so.</summary>
    private sealed class FailingSource(byte[] bytes) : IByteSource
    {
        public bool Fails { get; set; }

        public long Length => bytes.Length;

        public void Read(long offset, Span<byte> destination)
        {
            if (Fails)
            {
                throw new IOException("gone");
            }

            bytes.AsSpan((int)offset, destination.Length).CopyTo(destination);
        }
    }

    /// <summary>Light is Windows' colours, not copies of them, or its visual style's where Notepad's are those (R-014).</summary>
    [Fact]
    public void ThePaletteLight_HoldsEveryKey_InWindowsColours()
    {
        Ui.Run(() =>
        {
            Grid holder = new();
            holder.Resources.MergedDictionaries.Add(
                (ResourceDictionary)Application.LoadComponent(new Uri("/NotepadDark10;component/Themes/Palettes/Light.xaml", UriKind.Relative)));
            Dictionary<string, Color> expected = new()
            {
                [ThemeKeys.TextAreaBackground] = SystemColors.WindowColor,
                [ThemeKeys.TextAreaText] = SystemColors.WindowTextColor,
                [ThemeKeys.TextAreaCaret] = SystemColors.WindowTextColor,
                [ThemeKeys.TextAreaSelection] = SystemColors.HighlightColor,
                [ThemeKeys.TextAreaInactiveSelection] = SystemColors.HighlightColor,
                [ThemeKeys.TextAreaSelectedText] = SystemColors.HighlightTextColor,
                [ThemeKeys.ScrollBarCorner] = SystemColors.ControlColor,
                [ThemeKeys.MenuText] = SystemColors.MenuTextColor,
                [ThemeKeys.MenuGreyText] = SystemColors.GrayTextColor,
                [ThemeKeys.MenuBarEdge] = SystemColors.MenuColor,
                [ThemeKeys.StatusBarBackground] = SystemColors.ControlColor,
                [ThemeKeys.StatusBarText] = SystemColors.ControlTextColor,
                [ThemeKeys.ScrollBarEdge] = SystemColors.WindowColor,

                // Where Windows' visual style draws in its own colours, not the system's
                // (docs/notepad-reference.md, "Light colours").
                [ThemeKeys.MenuBarBackground] = Rgb(0xFFFFFF),
                [ThemeKeys.MenuBarLine] = Rgb(0xF2F2F2),
                [ThemeKeys.MenuBarItemHotBackground] = Rgb(0xE5F3FF),
                [ThemeKeys.MenuBarItemHotBorder] = Rgb(0xCCE8FF),
                [ThemeKeys.MenuBarItemOpenBackground] = Rgb(0xCCE8FF),
                [ThemeKeys.MenuBarItemOpenBorder] = Rgb(0x99D1FF),
                [ThemeKeys.MenuBackground] = Rgb(0xF2F2F2),
                [ThemeKeys.MenuBorder] = Rgb(0xCCCCCC),
                [ThemeKeys.MenuSeparator] = Rgb(0xD7D7D7),
                [ThemeKeys.MenuItemHighlight] = Rgb(0x91C9F7),
                [ThemeKeys.MenuGreyItemHighlight] = Rgb(0xE6E6E6),
                [ThemeKeys.MenuGutter] = Rgb(0xF0F0F0),
                [ThemeKeys.MenuGutterHighlight] = Rgb(0x90C8F6),
                [ThemeKeys.MenuCheckBackground] = Rgb(0x90C8F6),
                [ThemeKeys.MenuCheckMark] = Rgb(0x333333),
                [ThemeKeys.StatusBarLine] = Rgb(0xD7D7D7),
                [ThemeKeys.StatusBarGrip] = Rgb(0xBFBFBF),
                [ThemeKeys.ScrollBarTrack] = Rgb(0xF0F0F0),
                [ThemeKeys.ScrollBarThumb] = Rgb(0xCDCDCD),
                [ThemeKeys.ScrollBarThumbHot] = Rgb(0xA6A6A6),
                [ThemeKeys.ScrollBarThumbDragged] = Rgb(0x606060),
                [ThemeKeys.ScrollBarArrow] = Rgb(0x606060),
                [ThemeKeys.ScrollBarArrowHot] = Rgb(0x000000),
                [ThemeKeys.ScrollBarArrowHotBackground] = Rgb(0xDADADA),
                [ThemeKeys.ScrollBarArrowPressed] = Rgb(0xFFFFFF),
                [ThemeKeys.ScrollBarArrowPressedBackground] = Rgb(0x606060),
                [ThemeKeys.ScrollBarArrowDisabled] = Rgb(0xBFBFBF),
                [ThemeKeys.HitArea] = Colors.Transparent,

                // The message boxes and the save prompt.
                [ThemeKeys.BoxBackground] = SystemColors.WindowColor,
                [ThemeKeys.BoxText] = SystemColors.WindowTextColor,
                [ThemeKeys.BoxInstruction] = Rgb(0x003399),
                [ThemeKeys.BoxStrip] = SystemColors.ControlColor,
                [ThemeKeys.BoxStripLine] = Rgb(0xDFDFDF),
                [ThemeKeys.ButtonBackground] = Rgb(0xE1E1E1),
                [ThemeKeys.ButtonBorder] = Rgb(0xADADAD),
                [ThemeKeys.ButtonText] = SystemColors.ControlTextColor,
                [ThemeKeys.ButtonHotBackground] = Rgb(0xE5F1FB),
                [ThemeKeys.ButtonHotBorder] = Rgb(0x0078D7),
                [ThemeKeys.ButtonPressedBackground] = Rgb(0xCCE4F7),
                [ThemeKeys.ButtonPressedBorder] = Rgb(0x005499),
                [ThemeKeys.ButtonDefaultBorder] = Rgb(0x0078D7),
                [ThemeKeys.ButtonDisabledBackground] = Rgb(0xCCCCCC),
                [ThemeKeys.ButtonDisabledBorder] = Rgb(0xBFBFBF),
                [ThemeKeys.ButtonDisabledText] = Rgb(0x838383),
                [ThemeKeys.ButtonFocus] = SystemColors.ControlTextColor,
            };
            string[] keys = [.. typeof(ThemeKeys).GetFields().Select(f => (string)f.GetRawConstantValue()!)];
            Assert.Equal(keys.Order(), expected.Keys.Order());
            Assert.All(expected, e => Assert.Equal(e.Value, Assert.IsType<SolidColorBrush>(holder.FindResource(e.Key)).Color));
        });

        static Color Rgb(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }
}
