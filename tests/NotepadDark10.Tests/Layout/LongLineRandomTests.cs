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

using System.Collections.Concurrent;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using Xunit;

namespace NotepadDark10.Tests.Layout;

/// <summary>
/// <see cref="EditorView"/> on long lines under random keys, clicks and scrolls: what a worker's
/// maps, the places kept and the stretches kept give is what a view made anew gives.
/// </summary>
public sealed class LongLineRandomTests : IDisposable
{
    /// <summary>The views of the test, whose maps still being made are stopped at its end.</summary>
    private readonly List<EditorView> views = [];

    /// <inheritdoc/>
    public void Dispose() => views.ForEach(v => v.Editor.Load(TextDocument.CreateEmpty(1252)));

    /// <summary>Has a view's maps stopped at the end of the test.</summary>
    private EditorView Track(EditorView view)
    {
        views.Add(view);
        return view;
    }

    /// <summary>The moves of a run; more of them, and more seeds, are worth a run by hand after a change here.</summary>
    private const int Steps = 60;

    /// <summary>
    /// The same keys, clicks and scrolls in a view whose maps a worker makes and in one that makes
    /// them itself leave the same caret, selection and screen, which a view made anew shows too.
    /// </summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    public void RandomMovesAndEdits_GiveTheSameWithAWorker_AndInAViewMadeAnew(int seed, bool rightToLeft)
    {
        Random random = new(seed);
        string[] pieces = ["\u05E9\u05DC\u05D5\u05DD ", "abc def ", "\t", "\u05E9e\u0301", "xyz", "\U0001F600", "\u05D0\u05D1"];
        string text = string.Join("\r\n", Enumerable.Range(0, 45).Select(i => (i % 5) switch
        {
            0 => "short " + i,
            1 => new string('a', 9_000 + (100 * i)),
            2 => string.Empty,
            _ => string.Concat(Enumerable.Range(0, 5_000).Select(_ => pieces[random.Next(pieces.Length)])),
        }));
        using BlockingCollection<Action> posted = [];
        FixedMeasurer Font() => new() { RightToLeft = rightToLeft, ComplexWidth = 8 };
        EditorView Make() => Track(new(new Editor(Docs.FromUtf8(text)), Font()));
        EditorView with = Make();
        with.Post = posted.Add;
        EditorView without = Make();
        List<string> done = [];
        foreach (EditorView view in new[] { with, without })
        {
            view.Resize(767, 524, 4, 3);
        }

        for (int step = 0; step < Steps; step++)
        {
            (string name, Action<EditorView> action) = Next();
            done.Add(name);
            action(without);
            action(with);
            while (with.IsWaiting || with.IsMapping)
            {
                Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "a map came back");
                arrived!();
            }

            string trail = string.Join(", ", done.TakeLast(6));
            Assert.Equal((trail, without.Editor.Caret, without.Editor.Anchor, without.TopOffset), (trail, with.Editor.Caret, with.Editor.Anchor, with.TopOffset));
            Assert.Equal((trail, without.HorizontalOffset), (trail, with.HorizontalOffset));
            EditorView anew = Track(new(new Editor(with.Editor.Document), Font()));
            anew.Resize(767, 524, 4, 3);
            anew.Editor.MoveTo(with.Editor.Anchor, extend: false);
            anew.Editor.MoveTo(with.Editor.Caret, extend: true);
            anew.ScrollTo(with.Vertical.Value);
            anew.ScrollAcrossTo(with.HorizontalOffset);
            if (anew.HorizontalOffset < with.HorizontalOffset)
            {
                // The view stays where it is when the end of the longest line is deleted; a new one cannot go there.
                Assert.Equal(anew.HorizontalOffset, anew.Horizontal.LargestValue);
                continue;
            }

            Same(trail, anew, with);
            Same(trail, anew, without);
        }

        (string Name, Action<EditorView> Action) Next()
        {
            bool shift = random.Next(3) == 0;
            int x = random.Next(-900, 1700);
            int y = random.Next(-40, 560);
            string typed = pieces[random.Next(pieces.Length)];
            return random.Next(16) switch
            {
                0 => ($"End {shift}", v => Key(v, () => v.Editor.MoveToLineEnd(shift))),
                1 => ($"Home {shift}", v => Key(v, () => v.Editor.MoveToLineStart(shift))),
                2 => ($"Down {shift}", v => v.MoveDown(shift)),
                3 => ($"Up {shift}", v => v.MoveUp(shift)),
                4 => ($"PageDown {shift}", v => v.PageDown(shift)),
                5 => ($"PageUp {shift}", v => v.PageUp(shift)),
                6 or 7 => ($"click {x} {y} {shift}", v => v.MoveToPoint(x, y, shift)),
                8 => ($"across {x}", v => v.ScrollAcrossTo(v.HorizontalOffset + (40L * x))),
                9 => ($"lines {y}", v => v.ScrollLines(y / 20)),
                10 or 11 => ("type", v => Key(v, () => v.Editor.TypeText(typed))),
                12 => ("Backspace", v => Key(v, () => v.Editor.Backspace())),
                13 => ("Undo", v => Key(v, () => v.Editor.Undo())),
                14 => ("Enter", v => Key(v, () => v.Editor.InsertLineBreak())),
                _ => ("Right", v => Key(v, () => v.Editor.MoveRight(shift))),
            };
        }

        static void Key(EditorView view, Action edit)
        {
            edit();
            view.EnsureCaretVisible();
        }

        static void Same(string trail, EditorView expected, EditorView view)
        {
            Assert.Equal((trail, expected.TopOffset, expected.HorizontalOffset), (trail, view.TopOffset, view.HorizontalOffset));
            Assert.Equal((trail, expected.CaretRectangle, expected.CaretColumn), (trail, view.CaretRectangle, view.CaretColumn));
            Assert.Equal(expected.SelectionRectangles, view.SelectionRectangles);
            Assert.Equal(expected.Rows.Select(r => (r.Start, r.End, r.Next)), view.Rows.Select(r => (r.Start, r.End, r.Next)));
            for (int x = 0; x < 767; x += 97)
            {
                Assert.Equal(expected.HitTest(x, x % 500), view.HitTest(x, x % 500));
            }
        }
    }

    /// <summary>
    /// Row moves pressed faster than the maps come leave the caret and the view where they would
    /// be had each waited for the one before it.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RowMovesPressedAhead_AreDoneInTurn(int seed)
    {
        Random random = new(seed);
        string text = string.Join("\r\n", Enumerable.Range(0, 90).Select(i => new string('\u05E9', (i % 7) == 3 ? 40 : 9_000 + (10 * i))));
        using BlockingCollection<Action> posted = [];
        EditorView with = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer { ComplexWidth = 8 }) { Post = posted.Add });
        EditorView without = Track(new(new Editor(Docs.FromUtf8(text)), new FixedMeasurer { ComplexWidth = 8 }));
        List<string> done = [];
        foreach (EditorView view in new[] { with, without })
        {
            view.Resize(767, 524, 4, 3);
        }

        for (int burst = 0; burst < 25; burst++)
        {
            if (random.Next(2) == 0)
            {
                long at = new DocumentReader(with.Editor.Document).LineEnd(random.NextInt64(with.Editor.Document.Length) / 2 * 2);
                Press("place", v => v.Editor.MoveTo(at, extend: false));
                Press(string.Empty, v => v.EnsureCaretVisible());
            }

            for (int i = random.Next(1, 8); i > 0; i--)
            {
                bool shift = random.Next(3) == 0;
                switch (random.Next(4))
                {
                    case 0: Press($"Down {shift}", v => v.MoveDown(shift)); break;
                    case 1: Press($"Up {shift}", v => v.MoveUp(shift)); break;
                    case 2: Press($"PageDown {shift}", v => v.PageDown(shift)); break;
                    default: Press($"PageUp {shift}", v => v.PageUp(shift)); break;
                }

                for (int maps = random.Next(4); maps > 0 && posted.TryTake(out Action? one, random.Next(3)); maps--)
                {
                    one();
                }
            }

            while (with.IsWaiting || with.IsMapping)
            {
                Assert.True(posted.TryTake(out Action? arrived, TimeSpan.FromSeconds(30)), "a map came back");
                arrived!();
            }

            string trail = string.Join(", ", done);
            Assert.Equal(
                (trail, without.Editor.Caret, without.Editor.Anchor, without.TopOffset, without.HorizontalOffset),
                (trail, with.Editor.Caret, with.Editor.Anchor, with.TopOffset, with.HorizontalOffset));
            done.Clear();
        }

        void Press(string name, Action<EditorView> key)
        {
            done.Add(name);
            key(without);
            key(with);
        }
    }
}
