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

/// <summary>What to save, and what of the editor has to find its place again in the saved text.</summary>
/// <param name="Document">The text.</param>
/// <param name="Path">The file to write.</param>
/// <param name="Encoding">The encoding to write it in.</param>
public sealed record SaveRequest(TextDocument Document, string Path, TextEncodingKind Encoding)
{
    /// <summary>The caret.</summary>
    public long Caret { get; init; }

    /// <summary>The selection's other end.</summary>
    public long Anchor { get; init; }

    /// <summary>The start of the line at the top of the view, whose place in the saved text the view goes on from.</summary>
    public long ViewTop { get; init; }

    /// <summary>
    /// Whether the encoding cannot hold all of the text and the user agreed to lose the rest: the text
    /// is then read anew from the saved file, and nothing is left to undo (R-025).
    /// </summary>
    public bool LosesCharacters { get; init; }

    /// <summary>The edit Undo reverts, or null.</summary>
    internal UndoStep? Undo { get; init; }
}

/// <summary>What <see cref="DocumentSaver.Save"/> needs besides the request: a service of Windows', and the sizes it goes by.</summary>
/// <param name="Permissions">Windows' raw write of a file's permissions, which the App gives.</param>
public sealed record SaveOptions(IFilePermissions Permissions)
{
    /// <summary>The largest file a save writes, its byte order mark included (R-052): 4 GiB.</summary>
    public long MaxFileBytes { get; init; } = 4L << 30;

    /// <summary>A saved file of more than this many bytes is read through its open handle afterwards (R-059): 256 MiB.</summary>
    public long ReadWholeLimit { get; init; } = 256L << 20;

    /// <summary>A saved file under this many bytes that is read anew is counted before Save returns: 4 MiB, as when it is opened.</summary>
    public long SynchronousScanLimit { get; init; } = 4L << 20;

    /// <summary>The most positions of removed text an undo step keeps when the text is read anew from the saved file (ADR 0047): 128 Mi, the bytes of it in the file.</summary>
    public long MaxUndoCopy { get; init; } = 128L << 20;

    /// <summary>Called before each stage of a save, for a test to fail there; null outside the tests.</summary>
    internal Action<SaveStage>? Before { get; init; }
}

/// <summary>The stages of a save, in order.</summary>
internal enum SaveStage
{
    /// <summary>The new file is made.</summary>
    Create,

    /// <summary>It takes the text's size.</summary>
    Size,

    /// <summary>A block was written to it and the next one follows.</summary>
    Write,

    /// <summary>It is flushed to the disk.</summary>
    Flush,

    /// <summary>It takes the original's place.</summary>
    Replace,

    /// <summary>It is opened to be read from.</summary>
    Reopen,

    /// <summary>What the undo step took out is copied to the text read from it.</summary>
    CopyUndo,
}
