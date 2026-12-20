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
using System.Text;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Editing;

/// <summary>
/// <see cref="Editor"/>: every edit and move, what one Undo reverts, the limits and the clipboard,
/// each expected value as measured in Notepad ("Keys and editing" of docs/notepad-reference.md).
/// The texts are in a UTF-8 file unless a test says otherwise.
/// </summary>
public class EditorTests
{
    /// <summary>The text the Notepad reference was measured on.</summary>
    private const string Sample = "alpha beta\r\ngamma\r\ndelta alpha";

    private static Editor Open(string text, EditorLimits? limits = null) => new(Docs.FromUtf8(text), limits);

    /// <summary>The text, with [ at the selection's start and ] at its end, or | at the caret when nothing is selected.</summary>
    private static string State(Editor editor)
    {
        string text = Docs.Text(editor.Document);
        DocumentReader reader = new(editor.Document);
        int from = (int)reader.CountChars(0, Math.Min(editor.Anchor, editor.Caret));
        int to = (int)reader.CountChars(0, Math.Max(editor.Anchor, editor.Caret));
        return from == to ? text.Insert(to, "|") : text.Insert(to, "]").Insert(from, "[");
    }

    /// <summary>Opens the text of a <see cref="State"/> with its caret, or with its selection, the caret at its end.</summary>
    private static Editor At(string state, EditorLimits? limits = null)
    {
        int bar = state.IndexOf('|', StringComparison.Ordinal);
        int from = bar >= 0 ? bar : state.IndexOf('[', StringComparison.Ordinal);
        int to = bar >= 0 ? bar : state.IndexOf(']', StringComparison.Ordinal) - 1;
        string text = bar >= 0 ? state.Remove(bar, 1) : state.Remove(to + 1, 1).Remove(from, 1);
        Editor editor = Open(text, limits);
        editor.MoveTo(Encoding.UTF8.GetByteCount(text[..from]), extend: false);
        editor.MoveTo(Encoding.UTF8.GetByteCount(text[..to]), extend: true);
        return editor;
    }

    private static void Type(Editor editor, string text)
    {
        foreach (char c in text)
        {
            Assert.Equal(EditResult.Done, editor.TypeText(c.ToString()));
        }
    }

    /// <summary>Runs the steps of a case, parted by semicolons: a key's name, <c>type:</c> or <c>paste:</c> and the text, <c>sel:</c> and two positions.</summary>
    private static void Run(Editor editor, string steps)
    {
        foreach (string step in steps.Split(';'))
        {
            string[] parts = step.Split(':');
            switch (parts[0])
            {
                case "bksp": editor.Backspace(); break;
                case "del": editor.DeleteForward(); break;
                case "ctrl+bksp": editor.DeleteWordBack(); break;
                case "ctrl+del": editor.DeleteWordForward(); break;
                case "enter": editor.InsertLineBreak(); break;
                case "undo": editor.Undo(); break;
                case "left": editor.MoveLeft(extend: false); break;
                case "right": editor.MoveRight(extend: false); break;
                case "home": editor.MoveToLineStart(extend: false); break;
                case "cut": editor.Cut(new FakeClipboard()); break;
                case "type": Type(editor, parts[1]); break;
                case "paste": editor.Paste(new FakeClipboard { Held = parts[1] }); break;
                case "sel":
                    long[] range = [.. parts[1].Split('-').Select(p => long.Parse(p, CultureInfo.InvariantCulture))];
                    editor.MoveTo(range[0], extend: false);
                    editor.MoveTo(range[1], extend: true);
                    break;
                default: throw new InvalidOperationException(step);
            }
        }
    }

    [Fact]
    public void ANewEditor_HasItsCaretAtTheStart_NothingToUndoAndNoChanges()
    {
        Editor editor = Open(Sample);
        Assert.Equal("|" + Sample, State(editor));
        Assert.False(editor.IsModified);
        Assert.False(editor.CanUndo);
        Assert.False(editor.HasSelection);
        Assert.Equal(EditResult.Nothing, editor.Undo());
    }

    [Fact]
    public void R032_TypingAbcThenUndo_EmptiesTheText_AndUndoAgainShowsIt()
    {
        Editor editor = new(TextDocument.CreateEmpty(1252));
        Type(editor, "abc");
        Assert.Equal(EditResult.Done, editor.Undo());
        Assert.Equal("|", State(editor));
        Assert.Equal(EditResult.Done, editor.Undo());
        Assert.Equal("[abc]", State(editor));
    }

    /// <summary>Each row as measured in Notepad on 2026-12-20: the start, the steps, then what one Undo and a second one show.</summary>
    [Theory]
    [InlineData("alpha| beta", "type:x;enter;type:y", "alpha| beta", "alpha[x\r\ny] beta")]
    [InlineData("[alpha] beta", "type:xy", "[alpha] beta", "[xy] beta")]
    [InlineData("alpha| beta", "type:xy;left;right;type:k", "alpha| beta", "alpha[xyk] beta")]
    [InlineData("alpha| beta", "type:xyz;left;type:k", "alphaxy|z beta", "alphaxy[k]z beta")]
    [InlineData("|alpha beta", "type:xy;home;type:k", "|xyalpha beta", "[k]xyalpha beta")]
    [InlineData("alpha| beta", "type:xyz;bksp", "alphaxy[z] beta", "alphaxy| beta")]
    [InlineData("alpha| beta", "type:xy;bksp;type:k", "alphax[y] beta", "alphax[k] beta")]
    [InlineData("alpha| beta", "type:xy;bksp;bksp", "alpha[xy] beta", "alpha| beta")]
    [InlineData("alpha| beta", "type:xy;bksp;bksp;type:k", "alpha[xy] beta", "alpha[k] beta")]
    [InlineData("alpha| beta", "type:xy;bksp;bksp;bksp", "alph[axy] beta", "alph| beta")]
    [InlineData("alpha| beta", "bksp;bksp", "alp[ha] beta", "alp| beta")]
    [InlineData("alpha| beta", "bksp;bksp;type:xy", "alp[ha] beta", "alp[xy] beta")]
    [InlineData("alpha| beta", "bksp;type:xy;bksp", "alphx[y] beta", "alphx| beta")]
    [InlineData("alpha| beta", "bksp;left;right;bksp", "alp[ha] beta", "alp| beta")]
    [InlineData("alpha| beta", "bksp;del", "alph[a ]beta", "alph|beta")]
    [InlineData("alpha| beta", "del;bksp", "alph[a ]beta", "alph|beta")]
    [InlineData("alpha| beta", "del;del", "alpha[ b]eta", "alpha|eta")]
    [InlineData("alpha| beta", "del;del;type:xy", "alpha[ b]eta", "alpha[xy]eta")]
    [InlineData("alpha| beta", "type:xy;del", "alphaxy[ ]beta", "alphaxy|beta")]
    [InlineData("alpha| beta", "del;type:x;del", "alphax[b]eta", "alphax|eta")]
    [InlineData("alpha beta|", "ctrl+bksp;ctrl+bksp", "[alpha beta]", "|")]
    [InlineData("alpha beta|", "bksp;ctrl+bksp", "alpha [beta]", "alpha |")]
    [InlineData("alpha beta|", "type:xy;ctrl+bksp", "alpha [betaxy]", "alpha |")]
    [InlineData("|alpha beta", "ctrl+del;ctrl+del", "[alpha beta]", "|")]
    [InlineData("alpha| beta", "bksp;sel:0-4;bksp", "[alpha] beta", "| beta")]
    [InlineData("alpha| beta", "bksp;sel:2-6;del", "al[ph b]eta", "al|eta")]
    [InlineData("alpha| beta", "bksp;sel:4-6;type:k", "alph[a b]eta", "alph[k]eta")]
    [InlineData("[al]pha beta", "del;sel:0-2;del", "[alph]a beta", "|a beta")]
    [InlineData("|alpha beta", "del;sel:5-5;del", "lpha [b]eta", "lpha |eta")]
    [InlineData("alpha [beta]", "cut;type:xy", "alpha [beta]", "alpha [xy]")]
    [InlineData("alpha [beta]", "cut;paste:beta", "alpha [beta]", "alpha [beta]")]
    [InlineData("alpha| beta", "paste:PQ", "alpha| beta", "alpha[PQ] beta")]
    [InlineData("[alpha] beta", "paste:PQ", "[alpha] beta", "[PQ] beta")]
    [InlineData("alpha| beta", "type:xy;paste:PQ", "alpha| beta", "alpha[xyPQ] beta")]
    [InlineData("alpha| beta", "paste:PQ;type:xy", "alpha| beta", "alpha[PQxy] beta")]
    [InlineData("alpha| beta", "paste:PQ;paste:PQ", "alpha| beta", "alpha[PQPQ] beta")]
    [InlineData("[alpha] beta", "del;paste:PQ", "[alpha] beta", "[PQ] beta")]
    [InlineData("|alpha beta", "type:xy;sel:0-2;cut", "[xy]alpha beta", "|alpha beta")]
    [InlineData("alpha| beta", "type:xy;undo;bksp", "alph[axy] beta", "alph| beta")]
    [InlineData("|alpha beta", "type:xy;undo;type:k", "[xy]alpha beta", "[k]alpha beta")]
    [InlineData("alpha| beta", "bksp;undo;bksp", "alph[a] beta", "alph| beta")]
    [InlineData("|alpha beta", "type:xy;undo;undo;type:k", "[xy]alpha beta", "[k]alpha beta")]
    [InlineData("alpha| beta", "type:xy;undo;undo;right;type:k", "alpha| beta", "alpha[xyk] beta")]
    [InlineData("|alpha", "type:x;home;bksp;type:y", "|xalpha", "[y]xalpha")]
    [InlineData("alpha|", "type:x;del;type:y", "alpha|", "alpha[xy]")]
    public void R032_OneUndo_RevertsWhatNotepadReverts(string start, string steps, string undone, string redone)
    {
        Editor editor = At(start);
        Run(editor, steps);
        string done = Docs.Text(editor.Document);
        editor.Undo();
        Assert.Equal(undone, State(editor));
        editor.Undo();
        Assert.Equal(redone, State(editor));
        Assert.Equal(done, Docs.Text(editor.Document));
        editor.Undo();
        Assert.Equal(undone, State(editor));
    }

    [Fact]
    public void R032_AfterUndo_TheCaretIsAtTheEndOfWhatCameBack()
    {
        Editor editor = At("[alpha] beta");
        editor.DeleteForward();
        editor.Undo();
        editor.MoveRight(extend: true);
        Assert.Equal("[alpha ]beta", State(editor));
    }

    [Fact]
    public void R032_ReplaceAll_IsOneEdit_AndItsUndoSelectsTheWholeText()
    {
        Editor editor = At("a a |a");
        PieceTree replaced = editor.Document.Replace(0, 1, "bb").Tree;
        Assert.Equal(EditResult.Done, editor.ReplaceAll(replaced));
        Assert.Equal("|bb a a", State(editor));
        editor.Undo();
        Assert.Equal("[a a a]", State(editor));
        editor.Undo();
        Assert.Equal("[bb a a]", State(editor));
    }

    [Fact]
    public void UndoBackToTheOpenedText_KeepsTheTextModified()
    {
        Editor editor = At("alpha|");
        Type(editor, "x");
        Assert.True(editor.IsModified);
        editor.Undo();
        Assert.True(editor.IsModified);
    }

    [Fact]
    public void R033_CutOfBeta_LeavesAlpha_AndPutsItOnTheClipboard()
    {
        FakeClipboard clipboard = new();
        Editor editor = At("alpha [beta]");
        Assert.Equal(EditResult.Done, editor.Cut(clipboard));
        Assert.Equal("alpha |", State(editor));
        Assert.Equal("beta", clipboard.Held);
    }

    [Fact]
    public void R033_Delete_WithNothingSelected_DeletesTheCharacterAfterTheCaret()
    {
        Editor editor = At("al|pha");
        Assert.Equal(EditResult.Done, editor.DeleteForward());
        Assert.Equal("al|ha", State(editor));
    }

    [Fact]
    public void R033_Copy_PutsTheSelectionOnTheClipboard_AndChangesNothing()
    {
        FakeClipboard clipboard = new();
        Editor editor = At("alpha beta\r\nga[mma\r\ndel]ta");
        Assert.Equal(EditResult.Done, editor.Copy(clipboard));
        Assert.Equal("mma\r\ndel", clipboard.Held);
        Assert.False(editor.IsModified);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void Copy_OfASelectionLongerThanOneRead_TakesItWhole()
    {
        FakeClipboard clipboard = new();
        string text = string.Concat(Enumerable.Range(0, 30_000).Select(i => i.ToString(CultureInfo.InvariantCulture) + "\u00E9\U0001F600"));
        Editor editor = Open(text);
        editor.SelectAll();
        Assert.Equal(EditResult.Done, editor.Copy(clipboard));
        Assert.Equal(text, clipboard.Held);
    }

    [Fact]
    public void CutAndCopy_WithNothingSelected_LeaveTheClipboardAlone()
    {
        FakeClipboard clipboard = new() { Held = "kept" };
        Editor editor = At("al|pha");
        Assert.Equal(EditResult.Nothing, editor.Cut(clipboard));
        Assert.Equal(EditResult.Nothing, editor.Copy(clipboard));
        Assert.Equal("kept", clipboard.Held);
        Assert.Equal("al|pha", State(editor));
    }

    [Fact]
    public void Cut_WhenTheClipboardRefuses_KeepsTheText()
    {
        Editor editor = At("[alpha] beta");
        Assert.Equal(EditResult.Nothing, editor.Cut(new FakeClipboard { Refuses = true }));
        Assert.Equal("[alpha] beta", State(editor));
        Assert.False(editor.IsModified);
    }

    [Fact]
    public void Paste_OfNoText_KeepsTheSelection()
    {
        Editor editor = At("[alpha] beta");
        Assert.Equal(EditResult.Nothing, editor.Paste(new FakeClipboard()));
        Assert.Equal(EditResult.Nothing, editor.Paste(new FakeClipboard { Held = "x", Refuses = true }));
        Assert.Equal("[alpha] beta", State(editor));
    }

    [Fact]
    public void ANulByte_GoesToTheClipboardAsTheSpaceItShowsAs()
    {
        FakeClipboard clipboard = new();
        Editor editor = Open("hello\0world");
        editor.SelectAll();
        editor.Copy(clipboard);
        Assert.Equal("hello world", clipboard.Held);
    }

    [Theory]
    [InlineData("x\r\ny", "1\r\n2\r\n3\r\n\r\n4")]
    [InlineData("x\ny", "1\n2\n3\n\n4")]
    [InlineData("x\ry", "1\r2\r3\r\r4")]
    [InlineData("xy", "1\r\n2\r\n3\r\n\r\n4")]
    public void R033_PastedLineEnds_BecomeTheTexts(string text, string pasted)
    {
        Editor editor = Open(text);
        editor.Paste(new FakeClipboard { Held = "1\n2\r3\r\n\r4" });
        Assert.Equal(pasted + text, Docs.Text(editor.Document));
        Assert.Equal(pasted.Length, editor.Caret);
    }

    [Theory]
    [InlineData("1\r", "1\r\n")]
    [InlineData("1\n\n2", "1\r\n\r\n2")]
    [InlineData("1\r\r\n2", "1\r\n\r\n2")]
    [InlineData("1\r\n2", "1\r\n2")]
    public void EveryLineEndPasted_IsOneOfTheTexts(string held, string pasted)
    {
        Editor editor = Open(string.Empty);
        editor.Paste(new FakeClipboard { Held = held });
        Assert.Equal(pasted, Docs.Text(editor.Document));
    }

    [Fact]
    public void R029_EnterInAnLfText_InsertsLf()
    {
        Editor editor = At("a\nb|\n");
        Assert.Equal(EditResult.Done, editor.InsertLineBreak());
        Assert.Equal("a\nb\n|\n", State(editor));
    }

    [Theory]
    [InlineData("a", "a\r\n")]
    [InlineData("a\r\nb\nc", "a\r\nb\nc\r\n")]
    [InlineData("a\rb", "a\rb\r")]
    public void R029_Enter_InsertsTheFirstLineEndOfTheFile(string text, string expected)
    {
        Editor editor = Open(text);
        editor.MoveToEnd(extend: false);
        editor.InsertLineBreak();
        Assert.Equal(expected, Docs.Text(editor.Document));
    }

    [Fact]
    public void Tab_IsTypedAsAnyCharacter()
    {
        Editor editor = At("a|b");
        editor.TypeText("\t");
        Assert.Equal("a\t|b", State(editor));
    }

    [Fact]
    public void R040_CtrlShiftRight_FromTheStartOfAlphaBeta_SelectsAlphaAndTheSpace()
    {
        Editor editor = Open("alpha beta");
        editor.MoveWordRight(extend: true);
        Assert.Equal("[alpha ]beta", State(editor));
    }

    /// <summary>The word stops of Notepad, forward and back, as measured on 2026-12-18 and 2026-12-20.</summary>
    [Theory]
    [InlineData("alpha.beta, gamma  delta", "12,19,24")]
    [InlineData("  one,two  three\tfour \t five\r\n\r\n  six\r\nseven  ", "2,11,17,22,24,28,30,34,37,39,46")]
    [InlineData("a\tb", "2,3")]
    [InlineData("a \tb", "2,3,4")]
    [InlineData("a\t\tb", "3,4")]
    [InlineData("a \t\tb", "2,4,5")]
    [InlineData("a\t b", "3,4")]
    [InlineData("\ta", "1,2")]
    [InlineData(" \ta", "1,2,3")]
    [InlineData("a \t \t b", "2,4,6,7")]
    [InlineData("a  b", "3,4")]
    [InlineData("a \r\nb", "2,4,5")]
    [InlineData("a\t\r\nb", "2,4,5")]
    [InlineData("\r\n\r\na", "2,4,5")]
    [InlineData("a\r\n \r\nb", "1,4,6,7")]
    [InlineData("a\r  b\n  c", "1,4,5,8,9")]
    [InlineData("a\rb\nc", "1,2,3,4,5")]
    [InlineData("a\n\n b", "1,2,4,5")]
    [InlineData("a\r\r b", "1,2,4,5")]
    [InlineData("a\r\n\tb", "1,4,5")]
    [InlineData("a\r\n \tb", "1,4,5,6")]
    [InlineData("a-b/c (d)", "6,9")]
    [InlineData("a\u00A0b c", "4,5")]
    [InlineData("a \uFEFFb c", "2,5,6")]
    [InlineData("a\u3000b c", "2,4,5")]
    [InlineData("a \u3000b c", "2,3,5,6")]
    [InlineData("a\u3000\tb", "3,4")]
    [InlineData("a\u2009b c", "2,4,5")]
    [InlineData("a\u00ADb c", "2,4,5")]
    [InlineData("a \u200Bb c", "2,3,5,6")]
    [InlineData("\u0430\u0431 \u0432", "3,4")]
    public void R040_CtrlRightAndCtrlLeft_StopWhereNotepadStops(string text, string stops)
    {
        int[] expected = [.. stops.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture))];
        Editor editor = new(Docs.FromBytes(Encoding.Unicode.GetBytes(text), TextEncodingKind.Utf16LE));
        List<int> right = [];
        while (editor.Caret < editor.Document.Length)
        {
            editor.MoveWordRight(extend: false);
            right.Add((int)(editor.Caret / 2));
        }

        Assert.Equal(expected, right);
        List<int> left = [];
        while (editor.Caret > 0)
        {
            editor.MoveWordLeft(extend: false);
            left.Add((int)(editor.Caret / 2));
        }

        Assert.Equal([.. expected[..^1].Reverse(), 0], left);
    }

    [Fact]
    public void CtrlLeft_FromInsideAWord_GoesToItsStart()
    {
        Editor editor = At("alpha beta ga|mma");
        editor.MoveWordLeft(extend: false);
        Assert.Equal("alpha beta |gamma", State(editor));
    }

    [Theory]
    [InlineData("w")]
    [InlineData("\U00010428")]
    public void AWordOfManyThousandCharacters_IsOneStep(string letter)
    {
        string word = string.Concat(Enumerable.Repeat(letter, 50_000));
        int bytes = Encoding.UTF8.GetByteCount(word);
        Editor editor = Open("a " + word + " b");
        editor.MoveWordRight(extend: false);
        Assert.Equal(2, editor.Caret);
        editor.MoveWordRight(extend: false);
        Assert.Equal(bytes + 3, editor.Caret);
        editor.MoveWordLeft(extend: false);
        Assert.Equal(2, editor.Caret);
    }

    [Theory]
    [InlineData("|alpha.beta, gamma  delta", "ctrl+del", "|gamma  delta")]
    [InlineData("alpha.|beta, gamma  delta", "ctrl+del", "alpha.|gamma  delta")]
    [InlineData("alpha.beta, gamma  delta|", "ctrl+bksp", "alpha.beta, gamma  |")]
    [InlineData("a|b\r\n  cd", "ctrl+del;ctrl+del", "a|cd")]
    [InlineData("ab\r\n  cd|", "ctrl+bksp;ctrl+bksp", "ab|")]
    [InlineData("ab cd  |", "ctrl+bksp", "ab |")]
    [InlineData("ab cd|ef", "ctrl+bksp;ctrl+bksp", "|ef")]
    [InlineData("alpha b[et]a", "ctrl+bksp", "alpha b|a")]
    [InlineData("alpha b[et]a", "ctrl+del", "alpha b|a")]
    public void R040_CtrlDeleteAndCtrlBackspace_DeleteByWords(string start, string steps, string expected)
    {
        Editor editor = At(start);
        Run(editor, steps);
        Assert.Equal(expected, State(editor));
    }

    /// <summary>The word a double click selects, by the position nearest to it, as measured on 2026-12-20.</summary>
    [Theory]
    [InlineData(0, 0, 2)]
    [InlineData(2, 0, 2)]
    [InlineData(3, 2, 11)]
    [InlineData(11, 2, 11)]
    [InlineData(12, 11, 17)]
    [InlineData(17, 11, 17)]
    [InlineData(22, 17, 22)]
    [InlineData(23, 22, 23)]
    [InlineData(24, 23, 24)]
    [InlineData(26, 26, 30)]
    [InlineData(28, 26, 30)]
    [InlineData(30, 26, 30)]
    [InlineData(31, 30, 34)]
    public void R040_ADoubleClick_SelectsTheWordAndTheSpacesAfterIt(long at, long from, long to)
    {
        Editor editor = Open("  one,two  three\tfour \tx\r\n\r\n  six ");
        editor.SelectWordAt(at);
        Assert.Equal((from, to), (editor.Anchor, editor.Caret));
    }

    [Fact]
    public void ADoubleClick_AtTheStartOfALine_SelectsItsFirstWord()
    {
        Editor editor = Open("ab\r\ncd");
        editor.SelectWordAt(4);
        Assert.Equal("ab\r\n[cd]", State(editor));
    }

    [Theory]
    [InlineData("a|e\u0301b", "ae\u0301|b")]
    [InlineData("a|\U0001F600b", "a\U0001F600|b")]
    [InlineData("a|\r\nb", "a\r\n|b")]
    public void R040_OneStepRight_PassesAWholeCharacter_AndOneLeftComesBack(string start, string after)
    {
        Editor editor = At(start);
        editor.MoveRight(extend: false);
        Assert.Equal(after, State(editor));
        editor.MoveLeft(extend: false);
        Assert.Equal(start, State(editor));
    }

    [Theory]
    [InlineData("a|e\u0301b", "del", "a|b")]
    [InlineData("ae\u0301|b", "bksp", "ae|b")]
    [InlineData("e\u0301\u0302|x", "bksp;bksp;bksp", "|x")]
    [InlineData("a|\U0001F600b", "del", "a|b")]
    [InlineData("a\U0001F600|b", "bksp", "a|b")]
    [InlineData("a|\r\nb", "del", "a|b")]
    [InlineData("a\r\n|b", "bksp", "a|b")]
    [InlineData("a\r\r\n|b", "bksp;bksp", "a|b")]
    public void R040_DeleteTakesAWholeCharacter_BackspaceItsLastCodePoint(string start, string steps, string expected)
    {
        Editor editor = At(start);
        Run(editor, steps);
        Assert.Equal(expected, State(editor));
    }

    [Fact]
    public void R040_HomeGoesToColumnOne_WhateverTheIndent_AndEndToTheLinesEnd()
    {
        Editor editor = At("x\r\n\t  ab|c\r\ny");
        editor.MoveToLineStart(extend: false);
        Assert.Equal("x\r\n|\t  abc\r\ny", State(editor));
        editor.MoveToLineStart(extend: false);
        Assert.Equal("x\r\n|\t  abc\r\ny", State(editor));
        editor.MoveToLineEnd(extend: true);
        Assert.Equal("x\r\n[\t  abc]\r\ny", State(editor));
    }

    [Theory]
    [InlineData(2, 8)]
    [InlineData(8, 2)]
    public void LeftAndRight_WithASelection_GoToItsEnds(long anchor, long caret)
    {
        Editor editor = Open("alpha beta");
        editor.MoveTo(anchor, extend: false);
        editor.MoveTo(caret, extend: true);
        editor.MoveLeft(extend: false);
        Assert.Equal("al|pha beta", State(editor));
        editor.MoveTo(anchor, extend: false);
        editor.MoveTo(caret, extend: true);
        editor.MoveRight(extend: false);
        Assert.Equal("alpha be|ta", State(editor));
    }

    [Fact]
    public void CtrlLeftAndCtrlRight_WithASelection_GoFromTheCaret()
    {
        Editor editor = At("al[pha be]ta");
        editor.MoveWordLeft(extend: false);
        Assert.Equal("alpha |beta", State(editor));
        editor = At("al[pha be]ta");
        editor.MoveWordRight(extend: false);
        Assert.Equal("alpha beta|", State(editor));
    }

    [Fact]
    public void MovesToTheEndsOfTheText_AndSelectAll()
    {
        Editor editor = Open(Sample);
        editor.MoveToEnd(extend: false);
        Assert.Equal(Sample + "|", State(editor));
        editor.MoveToStart(extend: true);
        Assert.Equal((Sample.Length, 0), (editor.Anchor, editor.Caret));
        editor.SelectAll();
        Assert.Equal((0, Sample.Length), (editor.Anchor, editor.Caret));
    }

    [Fact]
    public void BackspaceAtTheStart_AndDeleteAtTheEnd_DoNothing()
    {
        Editor editor = Open("a");
        Assert.Equal(EditResult.Nothing, editor.Backspace());
        Assert.Equal(EditResult.Nothing, editor.DeleteWordBack());
        editor.MoveToEnd(extend: false);
        Assert.Equal(EditResult.Nothing, editor.DeleteForward());
        Assert.Equal(EditResult.Nothing, editor.DeleteWordForward());
        Assert.Equal(EditResult.Nothing, editor.TypeText(string.Empty));
        Assert.False(editor.IsModified);
    }

    [Fact]
    public void ACaretLeftBetweenACrAndAnLf_MovesAfterThem()
    {
        Editor editor = At("a\rX|\nb");
        editor.Backspace();
        Assert.Equal("a\r\n|b", State(editor));
        editor.Undo();
        Assert.Equal("a\r[X]\nb", State(editor));
    }

    [Fact]
    public void R052_AnEditPastTheLimit_ChangesNothing()
    {
        Editor editor = At("12345|678", new EditorLimits { MaxFileBytes = 10 });
        Assert.Equal(EditResult.Done, editor.TypeText("ab"));
        Assert.Equal(EditResult.TooLarge, editor.TypeText("c"));
        Assert.Equal(EditResult.TooLarge, editor.Paste(new FakeClipboard { Held = "c" }));
        Assert.Equal(EditResult.TooLarge, editor.InsertLineBreak());
        Assert.Equal("12345ab|678", State(editor));
        editor.Undo();
        Assert.Equal("12345|678", State(editor));
    }

    [Fact]
    public void R052_TheLimitCountsTheTextInItsEncoding_AndWhatTheEditRemoves()
    {
        Editor editor = At("1234[567]8", new EditorLimits { MaxFileBytes = 10 });
        Assert.Equal(EditResult.TooLarge, editor.TypeText("\u4E2D\u4E2D"));
        Assert.Equal(EditResult.Done, editor.TypeText("\u4E2Dab"));
        Assert.Equal(EditResult.TooLarge, editor.TypeText("c"));

        Editor wide = new(Docs.FromBytes(Encoding.Unicode.GetBytes("abc"), TextEncodingKind.Utf16LE), new EditorLimits { MaxFileBytes = 10 });
        Assert.Equal(EditResult.Done, wide.TypeText("d"));
        Assert.Equal(EditResult.TooLarge, wide.TypeText("e"));
    }

    [Fact]
    public void R052_AReplaceAllPastTheLimit_ChangesNothing()
    {
        Editor editor = At("a a |a", new EditorLimits { MaxFileBytes = 6 });
        Assert.Equal(EditResult.TooLarge, editor.ReplaceAll(editor.Document.Replace(0, 1, "bbb").Tree));
        Assert.Equal("a a |a", State(editor));
        Assert.False(editor.CanUndo);
    }

    /// <summary>A text saved in another encoding than its file's is measured by encoding it once its upper bound is over the limit.</summary>
    [Fact]
    public void R052_TheLimitIsExact_AfterASaveInAnotherEncoding()
    {
        TextDocument utf8 = Docs.FromUtf8("\u00E9\u00E9\u00E9");
        TextDocument ansi = utf8.SavedTo("a.txt", TextEncodingKind.Ansi, default);
        Editor editor = new(ansi, new EditorLimits { MaxFileBytes = 5 });
        Assert.Equal(EditResult.Done, editor.TypeText("ab"));
        Assert.Equal(EditResult.TooLarge, editor.TypeText("c"));
        Assert.Equal("ab|\u00E9\u00E9\u00E9", State(editor));
        Assert.Equal(EditResult.Done, editor.Undo());
        Assert.Equal(EditResult.TooLarge, editor.ReplaceAll(editor.Document.Replace(0, 0, "abc").Tree));
        Assert.Equal(EditResult.Done, editor.ReplaceAll(editor.Document.Replace(0, 2, "abc").Tree));

        Editor wider = new(utf8, new EditorLimits { MaxFileBytes = 7 });
        wider.MoveTo(2, extend: true);
        wider.DeleteForward();
        SaveRequest request = wider.PrepareSave("b.txt", TextEncodingKind.Utf16LE);
        wider.CompleteSave(request, new SaveResult(wider.Document.SavedTo("b.txt", TextEncodingKind.Utf16LE, default), SaveError.None, 0, null) { Undo = request.Undo });
        Assert.Equal(EditResult.TooLarge, wider.Undo());
        Assert.Equal("|\u00E9\u00E9", State(wider));
    }

    [Fact]
    public void AnEditRefusedAsTooLarge_KeepsNothingOfItsText()
    {
        TextDocument ansi = Docs.FromUtf8("\u00E9\u00E9\u00E9").SavedTo("a.txt", TextEncodingKind.Ansi, default);
        Editor editor = new(ansi, new EditorLimits { MaxFileBytes = 5 });
        Assert.Equal(EditResult.TooLarge, editor.TypeText("abc"));
        Assert.Equal(0, editor.Document.Added.Length);
        Assert.Equal(EditResult.Done, editor.TypeText("ab"));
        Assert.Equal(2, editor.Document.Added.Length);
    }

    [Fact]
    public void AReplaceAllThatChangesNothing_IsNoEdit_AndOneThatDoesIs()
    {
        Editor editor = Open("a a");
        Assert.Equal(EditResult.Nothing, editor.ReplaceAll(editor.Document.Tree));
        Assert.False(editor.IsModified);
        Assert.Equal(EditResult.Done, editor.ReplaceAll(editor.Document.Replace(0, 1, "b").Tree));
        Assert.True(editor.IsModified);
    }

    [Fact]
    public void R054_CutAndCopyPastTheLimit_ChangeNeitherTheClipboardNorTheText()
    {
        FakeClipboard clipboard = new() { Held = "kept" };
        Editor editor = At("[12345]678", new EditorLimits { MaxClipboardUnits = 4 });
        Assert.Equal(EditResult.TooLarge, editor.Copy(clipboard));
        Assert.Equal(EditResult.TooLarge, editor.Cut(clipboard));
        Assert.Equal("kept", clipboard.Held);
        Assert.Equal("[12345]678", State(editor));
        editor.MoveTo(0, extend: false);
        editor.MoveTo(4, extend: true);
        Assert.Equal(EditResult.Done, editor.Copy(clipboard));
        Assert.Equal("1234", clipboard.Held);
    }

    [Fact]
    public void Changed_IsRaisedOnceAnEdit_AndSaysWhat()
    {
        Editor editor = At("[alpha] beta");
        List<EditorChanges> seen = [];
        editor.Changed += (_, e) => seen.Add(e.Changes);
        editor.TypeText("x");
        editor.TypeText("y");
        editor.MoveLeft(extend: false);
        editor.MoveTo(editor.Caret, extend: false);
        Assert.Equal(
            [
                EditorChanges.Document | EditorChanges.Selection | EditorChanges.Modified,
                EditorChanges.Document | EditorChanges.Selection,
                EditorChanges.Selection,
            ],
            seen);
    }

    [Fact]
    public void Load_ShowsTheNewText_WithNothingToUndo()
    {
        Editor editor = At("alpha|");
        Type(editor, "x");
        editor.Load(Docs.FromUtf8("other"));
        Assert.Equal("|other", State(editor));
        Assert.False(editor.IsModified);
        Assert.False(editor.CanUndo);
    }
}
