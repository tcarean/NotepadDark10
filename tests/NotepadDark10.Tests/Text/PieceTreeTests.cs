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

using System.Text;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// <see cref="PieceTree"/> against a naive model: 10,000 seeded random replaces over a UTF-8 file
/// and the add buffer, with the summaries compared after each, and CR and LF joined from two
/// pieces.
/// </summary>
public class PieceTreeTests
{
    private static readonly string[] Pool = ["a", "b", " ", "é", "中", "😀", "\r", "\n", "\r\n", "xyz"];

    /// <summary>One character of the naive model and how many positions it takes in the document.</summary>
    private readonly record struct Rune(string Text, int Width);

    private static TextDocument FromUtf8(string text, out List<Rune> model)
    {
        model = [.. text.EnumerateRunes().Select(r => new Rune(r.ToString(), Encoding.UTF8.GetByteCount(r.ToString())))];
        FileText file = new(new MemoryByteSource(Encoding.UTF8.GetBytes(text)), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        file.Scan(long.MaxValue);
        return TextDocument.FromFile(file, path: null, 1252);
    }

    private static string ReadAll(TextDocument doc)
    {
        DocumentReader reader = new(doc);
        char[] chars = new char[(doc.Length * 2) + 8];
        int n = reader.ReadChars(0, chars, out long end);
        Assert.Equal(doc.Length, end);
        return new string(chars, 0, n);
    }

    private static long NaiveBreaks(string s)
    {
        long n = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\r' || (s[i] == '\n' && (i == 0 || s[i - 1] != '\r')))
            {
                n++;
            }
        }

        return n;
    }

    private static string RandomText(Random random, int runes)
    {
        StringBuilder text = new();
        for (int i = 0; i < runes; i++)
        {
            text.Append(Pool[random.Next(Pool.Length)]);
        }

        return text.ToString();
    }

    /// <summary>A rune index where a position may be: never between a CR and its LF.</summary>
    private static int Boundary(List<Rune> model, int index)
    {
        while (index > 0 && index < model.Count && model[index - 1].Text == "\r" && model[index].Text == "\n")
        {
            index--;
        }

        return index;
    }

    [Fact]
    public void TenThousandRandomReplaces_MatchANaiveModel()
    {
        Random random = new(42);
        TextDocument doc = FromUtf8(RandomText(random, 3000), out List<Rune> model);
        for (int t = 0; t < 10_000; t++)
        {
            int a = Boundary(model, random.Next(model.Count + 1));
            int b = Boundary(model, Math.Min(model.Count, a + random.Next(t % 50 == 0 ? 200 : 8)));
            string inserted = random.Next(4) == 0 ? string.Empty : RandomText(random, random.Next(1, 6));
            long offset = model.Take(a).Sum(r => r.Width);
            long remove = model.Skip(a).Take(b - a).Sum(r => r.Width);

            doc = doc.Replace(offset, remove, inserted);
            model.RemoveRange(a, b - a);
            model.InsertRange(a, inserted.EnumerateRunes().Select(r => new Rune(r.ToString(), r.Utf16SequenceLength)));

            string expected = string.Concat(model.Select(r => r.Text));
            Assert.Equal(model.Sum(r => r.Width), doc.Length);
            Summary whole = doc.Tree.Summary;
            Assert.Equal(NaiveBreaks(expected), whole.LineBreaks);
            Assert.Equal(expected.Length, whole.Utf16Length);
            Assert.Equal(expected.Length > 0 && expected[0] == '\n', whole.StartsWithLF);
            Assert.Equal(expected.Length > 0 && expected[^1] == '\r', whole.EndsWithCR);

            if (t % 100 == 0)
            {
                Assert.Equal(expected, ReadAll(doc));
                int x = Boundary(model, random.Next(model.Count + 1));
                int y = Boundary(model, random.Next(x, model.Count + 1));
                string part = string.Concat(model.Skip(x).Take(y - x).Select(r => r.Text));
                Summary s = doc.Tree.Summarize(model.Take(x).Sum(r => r.Width), model.Take(y).Sum(r => r.Width));
                Assert.Equal(NaiveBreaks(part), s.LineBreaks);
                Assert.Equal(part.Length, s.Utf16Length);
                Assert.True(doc.Tree.Height <= 6, $"height {doc.Tree.Height} with {doc.Tree.PieceCount} pieces");
            }
        }
    }

    [Fact]
    public void ACrInTheFileAndAnLfTyped_AreOneLineBreak()
    {
        TextDocument doc = FromUtf8("a\r", out _);
        doc = doc.Replace(2, 0, "\nb");
        Assert.Equal(1, doc.Tree.Summary.LineBreaks);
        Assert.Equal(2, doc.Tree.PieceCount);
        Assert.Equal(1, doc.Tree.Summarize(1, 3).LineBreaks);
        Assert.Equal(1, doc.Tree.Summarize(2, 4).LineBreaks);
    }

    [Fact]
    public void DeletingWhatStandsBetweenACrAndAnLf_JoinsThemIntoOneLineBreak()
    {
        TextDocument doc = FromUtf8("a\rX\nb", out _);
        Assert.Equal(2, doc.Tree.Summary.LineBreaks);
        doc = doc.Replace(2, 1, string.Empty);
        Assert.Equal(1, doc.Tree.Summary.LineBreaks);
        Assert.Equal("a\r\nb", ReadAll(doc));
    }

    [Fact]
    public void TypingAtTheEndOfTheLastTyping_ExtendsOnePiece()
    {
        TextDocument doc = TextDocument.CreateEmpty(1252);
        for (int i = 0; i < 100; i++)
        {
            doc = doc.Replace(doc.Length, 0, "x");
        }

        Assert.Equal(1, doc.Tree.PieceCount);
        Assert.Equal(100, doc.Length);
    }

    [Fact]
    public void AnEditSharesTheNodesItDidNotTouch()
    {
        Random random = new(7);
        TextDocument doc = TextDocument.CreateEmpty(1252);
        for (int i = 0; i < 2000; i++)
        {
            doc = doc.Replace(random.Next((int)doc.Length + 1), 0, "ab");
        }

        TextDocument after = doc.Replace(0, 0, "z");
        Assert.True(doc.Tree.SharedNodeCount(after.Tree) >= doc.Tree.NodeCount - (2 * doc.Tree.Height) - 2);
    }

    [Fact]
    public void FromPieces_BuildsTheSameTextAsReplacesDo()
    {
        Random random = new(9);
        TextDocument doc = FromUtf8(RandomText(random, 500), out _);
        List<Piece> pieces = [];
        long length = doc.Length;
        foreach ((Piece piece, long _) in doc.Tree.PiecesFrom(0))
        {
            pieces.Add(piece);
        }

        for (int i = 0; i < 300; i++)
        {
            pieces.Insert(random.Next(pieces.Count + 1), pieces[random.Next(pieces.Count)]);
        }

        PieceTree built = PieceTree.FromPieces(doc.Tree.Sources, pieces);
        Assert.Equal(pieces.Sum(p => p.Length), built.Length);
        Assert.True(built.Length > length);
    }
}
