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
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Editing;

/// <summary>
/// The collection of tests that keep a core busy for seconds: they run after the others, one at a
/// time, so that a test that waits for a thread of the pool does not wait for them.
/// </summary>
[CollectionDefinition(nameof(RunsAlone), DisableParallelization = true)]
public sealed class RunsAlone;

/// <summary>
/// <see cref="Editor"/> against a naive string: 5,000 seeded random edits, moves and undos over
/// text with characters of every width, combining marks and mixed line ends.
/// </summary>
[Collection(nameof(RunsAlone))]
public class RandomEditsTests
{
    private static readonly string[] Pool = ["a", "b", " ", "\t", "\u00E9", "\u4E2D", "\U0001F600", "\u0301", "\r", "\n", "\r\n", "xyz"];

    private static string RandomText(Random random, int parts) =>
        string.Concat(Enumerable.Range(0, parts).Select(_ => Pool[random.Next(Pool.Length)]));

    /// <summary>A text as a string, its caret and anchor as indexes, and its undo step as a place and two strings.</summary>
    private sealed class Naive(string text)
    {
        private int start = -1;
        private string inserted = string.Empty;
        private string removed = string.Empty;

        public string Text { get; private set; } = text;

        public int Caret { get; set; }

        public int Anchor { get; set; }

        public void Replace(int from, int to, string with)
        {
            if (from == to && with.Length == 0)
            {
                return;
            }

            if (to > from)
            {
                string gone = Text[from..to];
                if (start >= 0 && inserted.Length == 0 && to == start)
                {
                    (start, removed) = (from, gone + removed);
                }
                else if (start >= 0 && inserted.Length == 0 && from == start)
                {
                    removed += gone;
                }
                else
                {
                    (start, inserted, removed) = (from, string.Empty, gone);
                }

                Text = Text.Remove(from, to - from);
            }

            if (with.Length > 0)
            {
                if (start >= 0 && from == start + inserted.Length)
                {
                    inserted += with;
                }
                else
                {
                    (start, inserted, removed) = (from, with, string.Empty);
                }

                Text = Text.Insert(from, with);
            }

            Caret = Anchor = OutOfCrLf(from + with.Length);
        }

        public void Undo()
        {
            if (start < 0)
            {
                return;
            }

            Text = Text.Remove(start, inserted.Length).Insert(start, removed);
            (inserted, removed) = (removed, inserted);
            Anchor = OutOfCrLf(start);
            Caret = OutOfCrLf(start + inserted.Length);
        }

        private int OutOfCrLf(int at) => at > 0 && at < Text.Length && Text[at - 1] == '\r' && Text[at] == '\n' ? at + 1 : at;
    }

    /// <summary>The position of a UTF-16 index.</summary>
    private static long Position(Editor editor, int index)
    {
        Assert.Equal(1, editor.Document.Tree.FindUtf16(index, out long position));
        return position;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void FiveThousandRandomEditsAndUndos_MatchANaiveString(int seed)
    {
        Random random = new(seed);
        Naive naive = new(RandomText(random, 120));
        Editor editor = new(Docs.FromUtf8(naive.Text));
        string lineEnd = editor.Document.LineEnding switch { LineEnding.Crlf => "\r\n", LineEnding.Lf => "\n", _ => "\r" };
        for (int t = 0; t < 5000; t++)
        {
            int from = Math.Min(naive.Anchor, naive.Caret);
            int to = Math.Max(naive.Anchor, naive.Caret);
            switch (random.Next(naive.Text.Length > 300 ? 5 : 8))
            {
                case 0:
                    int[] stops = [.. StringInfo.ParseCombiningCharacters(naive.Text), naive.Text.Length];
                    int at = random.Next(stops.Length);
                    naive.Anchor = stops[at];
                    naive.Caret = random.Next(3) == 0 ? stops[Math.Min(stops.Length - 1, at + random.Next(12))] : naive.Anchor;
                    editor.MoveTo(Position(editor, naive.Anchor), extend: false);
                    editor.MoveTo(Position(editor, naive.Caret), extend: true);
                    break;
                case 1:
                    if (from == to && to > 0)
                    {
                        from -= to > 1 && (naive.Text[(to - 2)..to] == "\r\n" || char.IsSurrogatePair(naive.Text, to - 2)) ? 2 : 1;
                    }

                    naive.Replace(from, to, string.Empty);
                    editor.Backspace();
                    break;
                case 2:
                    to += from == to ? StringInfo.GetNextTextElementLength(naive.Text.AsSpan(to)) : 0;
                    naive.Replace(from, to, string.Empty);
                    editor.DeleteForward();
                    break;
                case 3:
                    naive.Undo();
                    editor.Undo();
                    break;
                case 4:
                    naive.Replace(from, to, lineEnd);
                    editor.InsertLineBreak();
                    break;
                default:
                    string text = RandomText(random, 1 + random.Next(3));
                    naive.Replace(from, to, text);
                    editor.TypeText(text);
                    break;
            }

            // A fault stays in the text and the selection, so a check every few steps finds it too.
            if (t % 8 != 7)
            {
                continue;
            }

            DocumentReader reader = new(editor.Document);
            Assert.True(naive.Text == Docs.Text(editor.Document), $"step {t}: the texts differ");
            (int, int) selection = ((int)reader.CountChars(0, editor.Anchor), (int)reader.CountChars(0, editor.Caret));
            Assert.True((naive.Anchor, naive.Caret) == selection, $"step {t}: the selection is {selection}, not {(naive.Anchor, naive.Caret)}");
        }
    }
}
