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

using System.Windows.Input;
using System.Windows.Media;
using NotepadDark10.App.Themes;
using Xunit;

namespace NotepadDark10.UiTests.Controls;

/// <summary>
/// <see cref="NotepadDark10.App.Controls.TextArea"/> on lines too long to lay out whole, in
/// Consolas 11 at 100 %: 8 px a character and 64 px a tab. Their maps are made on a worker and
/// come back through the dispatcher.
/// </summary>
[Collection(OnStaThread.Name)]
public class LongLineTests
{
    /// <summary>What stands after the tabs; the view is scrolled to its first character.</summary>
    private static readonly string Tail = "Hello, World! " + new string('x', 120);

    private static TimeSpan MapTime => TimeSpan.FromSeconds(30);

    /// <summary>The colours of the first row's text, between the margins.</summary>
    private static Color[] FirstRow(Func<int, int, Color> pixel) =>
        [.. Enumerable.Range(4, 760).SelectMany(x => Enumerable.Range(0, 18).Select(y => pixel(x, y)))];

    /// <summary>12,500,000 tabs end at 800,000,000 px: the row drawn there is drawn as at the line's start.</summary>
    [Fact]
    public void ARowFarAlongALine_IsDrawnAsTheSameCharactersAtItsStart()
    {
        Ui.Run(() =>
        {
            Color[] near;
            using (TextAreaStage stage = new(Tail))
            {
                stage.Area.Active = false;
                stage.Area.InvalidateArrange();
                near = FirstRow(stage.Draw());
            }

            using TextAreaStage far = new(new string('\t', 12_500_000) + Tail);
            far.Area.Active = false;
            far.Area.InvalidateArrange();
            far.Area.View!.ScrollAcrossTo(long.MaxValue);
            far.WaitForMaps(MapTime);
            far.Area.View.ScrollAcrossTo(800_000_000);
            far.Update();
            Assert.Equal(800_000_000, far.Area.View.HorizontalOffset);
            Color[] seen = FirstRow(far.Draw());
            Assert.Contains(near, c => c != TextAreaStage.Colors[ThemeKeys.TextAreaBackground]);
            Assert.Equal(near, seen);
        });
    }

    /// <summary>End, Home, End again and Ctrl+Right at the end of a line of 3 MiB.</summary>
    [Fact]
    public void R058_EndHomeAndCtrlRight_OnALongLine()
    {
        Ui.Run(() =>
        {
            const int n = 3 << 20;
            using TextAreaStage stage = new(new string('a', n));
            Color caret = TextAreaStage.Colors[ThemeKeys.TextAreaCaret];

            stage.Press(Key.End);
            stage.WaitForMaps(MapTime);
            Assert.Equal((8L * n) - 759, stage.Area.View!.HorizontalOffset);
            Assert.Equal(caret, stage.Draw()(763, 5));

            stage.Press(Key.Home);
            Assert.Equal((0, 0L), (stage.Area.View.HorizontalOffset, stage.Editor.Caret));
            Assert.Equal(caret, stage.Draw()(4, 5));

            stage.Press(Key.End);
            Assert.False(stage.Area.View.IsWaiting);
            Assert.Equal((8L * n) - 759, stage.Area.View.HorizontalOffset);

            stage.Press(Key.Right, ModifierKeys.Control);
            Assert.Equal(((long)n, (8L * n) - 759), (stage.Editor.Caret, stage.Area.View.HorizontalOffset));
            Assert.Equal(n + 1L, stage.Area.View.CaretColumn);
            Assert.Equal(caret, stage.Draw()(763, 5));
        });
    }

    /// <summary>A key held down goes on as fast as the maps come, and stops when it is let go.</summary>
    [Fact]
    public void AHeldRowKey_IsNotKeptForLater()
    {
        Ui.Run(() =>
        {
            // The lines the caret comes to are long, and the others short.
            string line = string.Concat(Enumerable.Repeat("\u05E9\u05DC\u05D5\u05DD ", 4000));
            using TextAreaStage stage = new(string.Join("\r\n", Enumerable.Range(0, 120).Select(i => i % 28 == 0 ? line : "short")));
            stage.Press(Key.End);
            stage.WaitForMaps(MapTime);

            // The first page ends on the last row shown before, whose line is mapped.
            stage.Press(Key.PageDown);
            Assert.False(stage.Area.View!.IsMoveWaiting);
            stage.Press(Key.PageDown);
            Assert.True(stage.Area.View.IsMoveWaiting);
            for (int i = 0; i < 20; i++)
            {
                Assert.True(stage.Area.Press(Key.PageDown, ModifierKeys.None, isRepeat: true));
            }

            stage.WaitForMaps(MapTime);
            Assert.Equal((3 * line.Length) + (2 * 27 * "short".Length) + (2 * 28 * 2), stage.Editor.Caret);
        });
    }
}
