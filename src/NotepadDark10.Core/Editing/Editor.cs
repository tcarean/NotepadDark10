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

using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Editing;

/// <summary>
/// The text of one window as its user changes it: the document, the caret and the selection, one
/// level of undo, and whether there are changes to save. It belongs to the UI thread. Every
/// position it takes and gives is a caret stop of <see cref="Document"/>.
/// </summary>
public sealed class Editor
{
    /// <summary>The longest string .NET makes, in UTF-16 code units.</summary>
    private const int LongestString = 0x3FFFFFDF;

    /// <summary>The sizes past which an edit is refused.</summary>
    private readonly EditorLimits limits;

    /// <summary>The edit Undo reverts; null when there is none.</summary>
    private UndoStep? step;

    /// <summary>Reads <see cref="Document"/>; made anew when it changes.</summary>
    private DocumentReader reader;

    /// <summary>Makes an editor with the caret at the text's start.</summary>
    /// <param name="document">The text; the editor releases its file when another text takes its place.</param>
    /// <param name="limits">The sizes past which an edit is refused; null for the requirements'.</param>
    public Editor(TextDocument document, EditorLimits? limits = null)
    {
        Document = document;
        reader = new DocumentReader(document);
        this.limits = limits ?? EditorLimits.Default;
    }

    /// <summary>Raised once after each edit, move or save that changed something.</summary>
    public event EventHandler<EditorChangedEventArgs>? Changed;

    /// <summary>The text now; an edit puts a new document in its place.</summary>
    public TextDocument Document { get; private set; }

    /// <summary>Where the caret is.</summary>
    public long Caret { get; private set; }

    /// <summary>The selection's other end; the caret's position when nothing is selected.</summary>
    public long Anchor { get; private set; }

    /// <summary>Whether anything is selected.</summary>
    public bool HasSelection => Caret != Anchor;

    /// <summary>The selection's start.</summary>
    public long SelectionStart => Math.Min(Caret, Anchor);

    /// <summary>The selection's end.</summary>
    public long SelectionEnd => Math.Max(Caret, Anchor);

    /// <summary>Whether the text has changes since it was opened or saved; an Undo back to the saved text is a change too, as in Notepad.</summary>
    public bool IsModified { get; private set; }

    /// <summary>Whether there is an edit to undo.</summary>
    public bool CanUndo => step is not null;

    /// <summary>Shows another text: nothing to undo, no changes, the caret at its start. The file of the text before is released (R-059).</summary>
    /// <param name="document">The text.</param>
    public void Load(TextDocument document)
    {
        TextDocument before = Document;
        try
        {
            Set(document, null, 0, 0, modified: false);
        }
        finally
        {
            // Also when a listener fails: the text before shows no more.
            LetGo(before);
        }
    }

    /// <summary>
    /// What <see cref="DocumentSaver"/> needs to save the text as it is now, on any thread. Until
    /// <see cref="CompleteSave"/> the editor takes no edit and no move.
    /// </summary>
    /// <param name="path">The file to write.</param>
    /// <param name="encoding">The encoding to write it in.</param>
    /// <returns>The request.</returns>
    public SaveRequest PrepareSave(string path, TextEncodingKind encoding) =>
        new(Document, path, encoding) { Caret = Caret, Anchor = Anchor, Undo = step };

    /// <summary>Takes on the text a save gives back, with no changes to save; after a save that failed, nothing changes.</summary>
    /// <param name="request">What <see cref="PrepareSave"/> gave.</param>
    /// <param name="result">What the save gave back.</param>
    /// <exception cref="InvalidOperationException">The text was edited since <see cref="PrepareSave"/>; the saved file is let go.</exception>
    public void CompleteSave(SaveRequest request, SaveResult result)
    {
        if (!ReferenceEquals(request.Document, Document))
        {
            LetGo(result.Document);
            throw new InvalidOperationException("The text was edited while it was being saved.");
        }

        if (result.Document is null)
        {
            return;
        }

        // A text read anew from the saved file has other positions: what was typed takes there the
        // bytes of the encoding.
        TextDocument before = Document;
        TextEdit? edit = ReferenceEquals(result.Document.Tree, before.Tree) ? new TextEdit(0, 0, 0) : null;
        try
        {
            Set(result.Document, result.Undo, result.Anchor, result.Caret, modified: false, edit, (request.ViewTop, result.ViewTop));
        }
        finally
        {
            // The saved text may not have been taken on, and a listener may have edited it or
            // loaded another since: whichever file the editor does not read from now is let go.
            LetGo(before);
            LetGo(result.Document);
        }
    }

    /// <summary>Types text in place of the selection; a tab is typed so too.</summary>
    /// <param name="text">The characters as typed, whole surrogate pairs.</param>
    /// <returns>What was done.</returns>
    public EditResult TypeText(string text) => ReplaceSelection(text);

    /// <summary>Puts the text's line end in place of the selection: Enter (R-029).</summary>
    /// <returns>What was done.</returns>
    public EditResult InsertLineBreak() => ReplaceSelection(LineEnd());

    /// <summary>Puts text in place of the selection, the caret after it.</summary>
    /// <param name="text">The text, put in as it is; empty to delete the selection.</param>
    /// <returns>What was done.</returns>
    public EditResult ReplaceSelection(string text) => Edit(SelectionStart, SelectionEnd, text);

    /// <summary>Deletes the selection, or else the last code point before the caret; a surrogate pair and CR LF go whole (R-040).</summary>
    /// <returns>What was done.</returns>
    public EditResult Backspace() =>
        HasSelection ? ReplaceSelection(string.Empty) : Edit(PreviousCodePoint(Caret), Caret, string.Empty);

    /// <summary>Deletes the selection, or else the whole character after the caret, its combining marks included (R-040).</summary>
    /// <returns>What was done.</returns>
    public EditResult DeleteForward() =>
        HasSelection ? ReplaceSelection(string.Empty) : Edit(Caret, reader.NextCaretStop(Caret), string.Empty);

    /// <summary>Deletes the selection, or else back to the previous word stop: Ctrl+Backspace.</summary>
    /// <returns>What was done.</returns>
    public EditResult DeleteWordBack() =>
        HasSelection ? ReplaceSelection(string.Empty) : Edit(WordStops.Previous(reader, Caret), Caret, string.Empty);

    /// <summary>Deletes the selection, or else up to the next word stop: Ctrl+Delete.</summary>
    /// <returns>What was done.</returns>
    public EditResult DeleteWordForward() =>
        HasSelection ? ReplaceSelection(string.Empty) : Edit(Caret, WordStops.Next(reader, Caret), string.Empty);

    /// <summary>Puts the clipboard's text in place of the selection, each of its line ends made the text's (R-033).</summary>
    /// <param name="clipboard">The clipboard.</param>
    /// <returns>What was done; <see cref="EditResult.Nothing"/> when it holds no text.</returns>
    public EditResult Paste(IClipboard clipboard)
    {
        string? text = clipboard.GetText();
        if (string.IsNullOrEmpty(text))
        {
            return EditResult.Nothing;
        }

        string? pasted = WithLineEnds(text, LineEnd());
        return pasted is null ? EditResult.TooLarge : ReplaceSelection(pasted);
    }

    /// <summary>Puts the selection on the clipboard, a NUL as the space it shows as (R-074).</summary>
    /// <param name="clipboard">The clipboard.</param>
    /// <returns>What was done; <see cref="EditResult.Nothing"/> when nothing is selected or the clipboard did not take it.</returns>
    public EditResult Copy(IClipboard clipboard)
    {
        long from = SelectionStart;
        long to = SelectionEnd;

        // A code unit takes at most 3 positions, so that a selection far over the limit is
        // refused without counting it.
        if ((to - from) / 3 > limits.MaxClipboardUnits)
        {
            return EditResult.TooLarge;
        }

        long units = reader.CountChars(from, to);
        if (units > limits.MaxClipboardUnits)
        {
            return EditResult.TooLarge;
        }

        if (units == 0)
        {
            return EditResult.Nothing;
        }

        string text = string.Create((int)units, (reader, from, to), static (chars, range) =>
        {
            Span<char> rest = chars;
            long at = range.from;
            while (!rest.IsEmpty)
            {
                int n = range.reader.ReadChars(at, range.to, rest, out at);
                if (n == 0)
                {
                    throw new InvalidOperationException("The selection is shorter than its count.");
                }

                rest = rest[n..];
            }

            chars.Replace('\0', ' ');
        });
        return clipboard.SetText(text) ? EditResult.Done : EditResult.Nothing;
    }

    /// <summary>Puts the selection on the clipboard and deletes it.</summary>
    /// <param name="clipboard">The clipboard.</param>
    /// <returns>What was done; the text stays when the clipboard did not take it.</returns>
    public EditResult Cut(IClipboard clipboard)
    {
        EditResult copied = Copy(clipboard);
        return copied == EditResult.Done ? ReplaceSelection(string.Empty) : copied;
    }

    /// <summary>Puts other pieces in place of the whole text as one edit, the caret at the start: Replace All (R-037).</summary>
    /// <param name="tree">The new text's pieces, over the document's sources.</param>
    /// <returns>What was done.</returns>
    public EditResult ReplaceAll(PieceTree tree)
    {
        if (ReferenceEquals(tree, Document.Tree))
        {
            return EditResult.Nothing;
        }

        TextDocument after = Document.WithTree(tree);
        if (!Fits(after))
        {
            return EditResult.TooLarge;
        }

        Set(after, new UndoStep(0, tree.Length, Document.Tree), 0, 0, modified: true);
        return EditResult.Done;
    }

    /// <summary>Reverts the last edit and selects what came back; done again, puts the edit back (R-032).</summary>
    /// <returns>What was done.</returns>
    public EditResult Undo()
    {
        if (step is null)
        {
            return EditResult.Nothing;
        }

        TextDocument after = Document.WithTree(Document.Tree.Replace(step.Start, step.InsertedLength, step.Removed));
        if (!Fits(after))
        {
            return EditResult.TooLarge;
        }

        PieceTree inserted = Document.Tree.Slice(step.Start, step.Start + step.InsertedLength);
        UndoStep back = new(step.Start, step.Removed.Length, inserted);
        Set(after, back, back.Start, back.Start + back.InsertedLength, modified: true, new TextEdit(step.Start, step.InsertedLength, back.InsertedLength));
        return EditResult.Done;
    }

    /// <summary>Moves one character left; with a selection and no Shift, to the selection's start.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveLeft(bool extend) => MoveTo(HasSelection && !extend ? SelectionStart : reader.PreviousCaretStop(Caret), extend);

    /// <summary>Moves one character right; with a selection and no Shift, to the selection's end.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveRight(bool extend) => MoveTo(HasSelection && !extend ? SelectionEnd : reader.NextCaretStop(Caret), extend);

    /// <summary>Moves to the previous word stop: Ctrl+Left.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveWordLeft(bool extend) => MoveTo(WordStops.Previous(reader, Caret), extend);

    /// <summary>Moves to the next word stop: Ctrl+Right.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveWordRight(bool extend) => MoveTo(WordStops.Next(reader, Caret), extend);

    /// <summary>Moves to column 1 of the caret's line, whatever the indent: Home with Word Wrap off.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveToLineStart(bool extend) => MoveTo(reader.LineStart(Caret), extend);

    /// <summary>Moves to the end of the caret's line, before its line break: End with Word Wrap off.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveToLineEnd(bool extend) => MoveTo(reader.LineEnd(Caret), extend);

    /// <summary>Moves to the text's start: Ctrl+Home.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveToStart(bool extend) => MoveTo(0, extend);

    /// <summary>Moves to the text's end: Ctrl+End.</summary>
    /// <param name="extend">Whether Shift is down, so that the selection grows.</param>
    public void MoveToEnd(bool extend) => MoveTo(Document.Length, extend);

    /// <summary>Moves the caret to a position: a click, or with <paramref name="extend"/> a drag or Shift and a click.</summary>
    /// <param name="offset">A caret stop of the text.</param>
    /// <param name="extend">Whether the selection grows to it.</param>
    public void MoveTo(long offset, bool extend)
    {
        long caret = Math.Clamp(offset, 0, Document.Length);
        Set(Document, step, extend ? Anchor : caret, caret, IsModified);
    }

    /// <summary>
    /// Selects a word and the spaces after it: a double click. As in Notepad, a position at a
    /// word's start belongs to the word before it, unless it starts the line.
    /// </summary>
    /// <param name="offset">The caret stop nearest the click.</param>
    public void SelectWordAt(long offset)
    {
        bool itself = WordStops.IsStopAt(reader, offset) && reader.LineStart(offset) == offset;
        long start = itself ? offset : WordStops.Previous(reader, offset);
        Set(Document, step, start, WordStops.Next(reader, start), IsModified);
    }

    /// <summary>
    /// Selects whole words from one a double click selected to a position, as a drag after it
    /// does: the word itself while the position is on it, else up to the far end of the word there.
    /// </summary>
    /// <param name="wordStart">The start of the word double-clicked.</param>
    /// <param name="wordEnd">Its end, the spaces after it included.</param>
    /// <param name="offset">The caret stop nearest the mouse.</param>
    public void SelectWordsTo(long wordStart, long wordEnd, long offset)
    {
        bool stop = WordStops.IsStopAt(reader, offset);
        (long anchor, long caret) = offset < wordStart
            ? (wordEnd, stop ? offset : WordStops.Previous(reader, offset))
            : (wordStart, offset <= wordEnd ? wordEnd : stop ? offset : WordStops.Next(reader, offset));
        Set(Document, step, anchor, caret, IsModified);
    }

    /// <summary>Selects the whole text, the caret at its end.</summary>
    public void SelectAll() => Set(Document, step, 0, Document.Length, IsModified);

    /// <summary>Releases the file of a text unless the editor's text reads from it.</summary>
    /// <param name="document">The text, or null.</param>
    private void LetGo(TextDocument? document)
    {
        if (!ReferenceEquals(document?.File, Document.File))
        {
            document?.Dispose();
        }
    }

    /// <summary>A text with every CR LF, CR and LF made one line end.</summary>
    /// <param name="text">The text.</param>
    /// <param name="lineEnd">The line end.</param>
    /// <returns>The text, the same string when nothing changes; null when it would be too long for a string.</returns>
    private static string? WithLineEnds(string text, string lineEnd)
    {
        long length = 0;
        bool same = true;
        for (ReadOnlySpan<char> rest = text; !rest.IsEmpty;)
        {
            int line = NextLine(rest, out int width);
            length += line + (width > 0 ? lineEnd.Length : 0);
            same &= width == 0 || rest.Slice(line, width).SequenceEqual(lineEnd);
            rest = rest[(line + width)..];
        }

        if (same || length > LongestString)
        {
            return same ? text : null;
        }

        return string.Create((int)length, (text, lineEnd), static (chars, state) =>
        {
            ReadOnlySpan<char> rest = state.text;
            while (!rest.IsEmpty)
            {
                int line = NextLine(rest, out int width);
                rest[..line].CopyTo(chars);
                chars = chars[line..];
                if (width > 0)
                {
                    state.lineEnd.CopyTo(chars);
                    chars = chars[state.lineEnd.Length..];
                }

                rest = rest[(line + width)..];
            }
        });
    }

    /// <summary>Finds the first line break of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="width">The code units of the break: 2 for CR LF, 0 when there is none.</param>
    /// <returns>The code units before it: all of them when there is none.</returns>
    private static int NextLine(ReadOnlySpan<char> text, out int width)
    {
        int at = text.IndexOfAny('\r', '\n');
        if (at < 0)
        {
            width = 0;
            return text.Length;
        }

        width = text[at] == '\r' && at + 1 < text.Length && text[at + 1] == '\n' ? 2 : 1;
        return at;
    }

    /// <summary>The characters of the text's line end (R-029).</summary>
    /// <returns>CR LF, LF or CR.</returns>
    private string LineEnd() => Document.LineEnding switch
    {
        LineEnding.Lf => "\n",
        LineEnding.Cr => "\r",
        _ => "\r\n",
    };

    /// <summary>Replaces a range and puts the caret after the new text: what every edit but Undo and Replace All does.</summary>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <param name="text">The text put in; empty to delete.</param>
    /// <returns>What was done.</returns>
    private EditResult Edit(long from, long to, string text)
    {
        if (from == to && text.Length == 0)
        {
            return EditResult.Nothing;
        }

        if (text.Length > 0 && !Fits(from, to, text))
        {
            return EditResult.TooLarge;
        }

        // Taken out, then put in: each extends the undo step or starts one by its own rule. The
        // editor takes the result on only whole: memory can run out, or a held file be cut short.
        TextDocument after = Document;
        UndoStep? undo = step;
        if (to > from)
        {
            undo = UndoStep.Remove(undo, from, after.Tree.Slice(from, to));
            after = after.Replace(from, to - from, []);
        }

        if (text.Length > 0)
        {
            undo = UndoStep.Insert(undo, from, text.Length, after.Tree);
            after = after.Replace(from, 0, text);
        }

        Set(after, undo, from + text.Length, from + text.Length, modified: true, new TextEdit(from, to - from, text.Length));
        return EditResult.Done;
    }

    /// <summary>Whether the text still fits a file after a range is replaced (R-052), found before anything is kept of the new text.</summary>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <param name="text">The text put in.</param>
    /// <returns>False when it would be too large.</returns>
    private bool Fits(long from, long to, string text)
    {
        TextEncodingKind encoding = Document.Encoding;
        long added = EncodedSize.OfText(text, TextCodec.For(encoding, Document.AnsiCodePage));
        long size = encoding.Mark().Length
            + EncodedSize.OfSummary(Document, Document.Tree.Summary, encoding)
            - EncodedSize.OfSummary(Document, Document.Tree.Summarize(from, to), encoding)
            + added;
        return size <= limits.MaxFileBytes
            || (!EncodedSize.IsExact(Document, encoding)
                && EncodedTextWriter.CountBytes(Document.Replace(from, to - from, []), encoding) + added <= limits.MaxFileBytes);
    }

    /// <summary>Whether a text fits a file (R-052).</summary>
    /// <param name="document">The text.</param>
    /// <returns>False when it is too large.</returns>
    private bool Fits(TextDocument document) => EncodedSize.Fits(document, document.Encoding, limits.MaxFileBytes);

    /// <summary>The start of the code point that ends at a position; a surrogate pair and CR LF are one.</summary>
    /// <param name="offset">The position.</param>
    /// <returns>Its start; the position itself at the text's start.</returns>
    private long PreviousCodePoint(long offset)
    {
        Span<char> chars = stackalloc char[2];
        int n = reader.ReadCharsBack(offset, chars, out long start);
        if (n == 2 && !char.IsSurrogatePair(chars[0], chars[1]) && chars is not ['\r', '\n'])
        {
            reader.ReadCharsBack(offset, chars[..1], out start);
        }

        return start;
    }

    /// <summary>A position moved after the LF when an edit left it between a CR and an LF, which are one line break.</summary>
    /// <param name="reader">The text after the edit.</param>
    /// <param name="offset">The position.</param>
    /// <returns>The position, or the one after the LF.</returns>
    internal static long OutOfCrLf(DocumentReader reader, long offset)
    {
        Span<char> one = stackalloc char[1];
        return reader.ReadCharsBack(offset, one, out _) == 1 && one[0] == '\r'
            && reader.ReadChars(offset, one, out long end) == 1 && one[0] == '\n' ? end : offset;
    }

    /// <summary>Takes on a new state and tells what changed, once. When the text cannot be read, it throws and the editor is as it was.</summary>
    /// <param name="document">The text.</param>
    /// <param name="undo">The edit Undo reverts, or null.</param>
    /// <param name="anchor">The selection's other end.</param>
    /// <param name="caret">The caret.</param>
    /// <param name="modified">Whether there are changes to save.</param>
    /// <param name="edit">Where the text changed when <paramref name="document"/> is another; null when it may have changed anywhere.</param>
    /// <param name="viewTop">After a save, where the view's top line was and is.</param>
    private void Set(
        TextDocument document,
        UndoStep? undo,
        long anchor,
        long caret,
        bool modified,
        TextEdit? edit = null,
        (long Before, long After)? viewTop = null)
    {
        EditorChanges changes = EditorChanges.None;
        if (!ReferenceEquals(document, Document))
        {
            DocumentReader read = new(document);
            anchor = OutOfCrLf(read, anchor);
            caret = OutOfCrLf(read, caret);
            Document = document;
            reader = read;
            changes |= EditorChanges.Document;
        }

        step = undo;
        if ((anchor, caret) != (Anchor, Caret))
        {
            (Anchor, Caret) = (anchor, caret);
            changes |= EditorChanges.Selection;
        }

        if (modified != IsModified)
        {
            IsModified = modified;
            changes |= EditorChanges.Modified;
        }

        if (changes != EditorChanges.None)
        {
            Changed?.Invoke(this, new EditorChangedEventArgs(changes, edit, viewTop));
        }
    }
}
