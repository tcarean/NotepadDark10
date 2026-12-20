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

namespace NotepadDark10.Core.Text;

/// <summary>What a file was when it was opened, or written by the last save, to tell later whether it is still the same file.</summary>
/// <param name="Length">Its size in bytes.</param>
/// <param name="LastWriteTimeUtc">When it was last written.</param>
public readonly record struct FileIdentity(long Length, DateTime LastWriteTimeUtc);

/// <summary>
/// A text at one moment: its pieces, the file and add buffer they read from, the encoding it is
/// saved in, its line end, and the file's path. Immutable: a change returns a new document that
/// shares the sources, so a document is a snapshot any thread may read with a
/// <see cref="DocumentReader"/>.
/// </summary>
public sealed class TextDocument : IDisposable
{
    /// <summary>The line end kept from before a save made this file the source (R-029); null to take the file's own.</summary>
    private readonly LineEnding? keptLineEnding;

    /// <summary>Makes a document.</summary>
    /// <param name="tree">The pieces.</param>
    /// <param name="encoding">The encoding the text is saved in.</param>
    /// <param name="path">The file's path; null for a new text.</param>
    /// <param name="identity">The file as it was opened, or written by the last save; null for a new text.</param>
    /// <param name="ansiCodePage">The Windows ANSI code page.</param>
    /// <param name="keptLineEnding">The line end the text had before it was saved to this file; null to take the file's own.</param>
    private TextDocument(
        PieceTree tree, TextEncodingKind encoding, string? path, FileIdentity? identity, int ansiCodePage, LineEnding? keptLineEnding)
    {
        this.keptLineEnding = keptLineEnding;
        Tree = tree;
        Encoding = encoding;
        Path = path;
        Identity = identity;
        AnsiCodePage = ansiCodePage;
    }

    /// <summary>The pieces.</summary>
    public PieceTree Tree { get; }

    /// <summary>The opened file the text reads from; null for a new text.</summary>
    public FileText? File => Tree.Sources.File;

    /// <summary>The add buffer, shared by every snapshot of the text.</summary>
    public AddBuffer Added => Tree.Sources.Added;

    /// <summary>The encoding the text is saved in (R-028): the file's, until the user picks another in Save As.</summary>
    public TextEncodingKind Encoding { get; }

    /// <summary>The file's path; null for a new text.</summary>
    public string? Path { get; }

    /// <summary>The file as it was when opened, or as the last save wrote it; null for a new text.</summary>
    public FileIdentity? Identity { get; }

    /// <summary>The Windows ANSI code page the text's ANSI is read and saved in.</summary>
    public int AnsiCodePage { get; }

    /// <summary>The text's positions: a file's bytes after its mark and the typed text's code units.</summary>
    public long Length => Tree.Length;

    /// <summary>
    /// The line end Enter inserts and the status bar shows (R-029): the first line break of the
    /// file once the scan has met one, else Windows (CRLF). A save does not change it.
    /// </summary>
    public LineEnding LineEnding => keptLineEnding ?? File?.FirstLineEnding ?? LineEnding.Crlf;

    /// <summary>The line end when it is settled; null while the scan has not met a line break and goes on.</summary>
    internal LineEnding? SettledLineEnding
    {
        get
        {
            // Asked first: the scan can meet the first line break and end between the two questions.
            bool scanned = File is null || File.Completion.IsCompletedSuccessfully;
            return keptLineEnding ?? File?.FirstLineEnding ?? (scanned ? LineEnding.Crlf : null);
        }
    }

    /// <summary>A new, empty text: <c>Untitled</c>, UTF-8, Windows (CRLF).</summary>
    /// <param name="ansiCodePage">The Windows ANSI code page.</param>
    /// <returns>The document.</returns>
    public static TextDocument CreateEmpty(int ansiCodePage)
    {
        TextSources sources = new(null, new AddBuffer(TextCodec.Ansi(ansiCodePage)));
        return new TextDocument(PieceTree.FromPieces(sources, []), TextEncodingKind.Utf8, null, null, ansiCodePage, null);
    }

    /// <summary>The document of an opened file: one piece, from after its mark to its end.</summary>
    /// <param name="file">The file.</param>
    /// <param name="path">Its path, or null.</param>
    /// <param name="ansiCodePage">The Windows ANSI code page.</param>
    /// <param name="identity">The file as it was opened or saved, or null.</param>
    /// <param name="keptLineEnding">The line end of the text this file was saved from; null for an opened file.</param>
    /// <returns>The document.</returns>
    internal static TextDocument FromFile(
        FileText file, string? path, int ansiCodePage, FileIdentity? identity = null, LineEnding? keptLineEnding = null)
    {
        TextSources sources = new(file, new AddBuffer(TextCodec.Ansi(ansiCodePage)));
        Piece[] pieces = file.Length > file.Origin ? [new Piece(PieceSource.File, file.Origin, file.Length - file.Origin)] : [];
        return new TextDocument(PieceTree.FromPieces(sources, pieces), file.Encoding, path, identity, ansiCodePage, keptLineEnding);
    }

    /// <summary>The text with a range replaced; the new text goes to the add buffer.</summary>
    /// <param name="offset">The range's start, a position never inside a character nor between a CR and its LF.</param>
    /// <param name="removeLength">The range's positions; 0 to insert.</param>
    /// <param name="text">The text put in its place; empty to delete.</param>
    /// <returns>The new document; this one is unchanged.</returns>
    public TextDocument Replace(long offset, long removeLength, ReadOnlySpan<char> text)
    {
        Piece[] pieces = [];
        if (!text.IsEmpty)
        {
            long start = Added.Append(text);
            pieces = [new Piece(PieceSource.Added, start, text.Length)];
        }

        return WithTree(Tree.Replace(offset, removeLength, pieces));
    }

    /// <summary>The same text with other pieces of the same sources: an undo, or a Replace All.</summary>
    /// <param name="tree">The pieces.</param>
    /// <returns>The new document; this one is unchanged.</returns>
    internal TextDocument WithTree(PieceTree tree) => new(tree, Encoding, Path, Identity, AnsiCodePage, keptLineEnding);

    /// <summary>The same pieces after they were saved to a file, which they do not read from.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="encoding">The encoding it was saved in.</param>
    /// <param name="identity">The file as it was written.</param>
    /// <returns>The new document; this one is unchanged.</returns>
    internal TextDocument SavedTo(string path, TextEncodingKind encoding, FileIdentity identity) =>
        new(Tree, encoding, path, identity, AnsiCodePage, keptLineEnding);

    /// <summary>Releases the file for every snapshot of this text (R-059): what reads it afterwards fails.</summary>
    public void Dispose() => File?.Dispose();
}
