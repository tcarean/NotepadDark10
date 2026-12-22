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

namespace NotepadDark10.Core.Editing;

/// <summary>What of an <see cref="Editor"/> changed.</summary>
[Flags]
public enum EditorChanges
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary><see cref="Editor.Document"/>.</summary>
    Document = 1,

    /// <summary><see cref="Editor.Caret"/> or <see cref="Editor.Anchor"/>.</summary>
    Selection = 2,

    /// <summary><see cref="Editor.IsModified"/>.</summary>
    Modified = 4,
}

/// <summary>Where an edit changed the text: a range of the text before it replaced by one of the text after it.</summary>
/// <param name="Start">The range's start, the same in both texts.</param>
/// <param name="RemovedLength">The positions of the text before that were taken out.</param>
/// <param name="InsertedLength">The positions of the text after that were put in; both 0 when the text is the same, as after a save that goes on over the same pieces.</param>
public readonly record struct TextEdit(long Start, long RemovedLength, long InsertedLength);

/// <summary>Tells what changed, once for a whole edit or move.</summary>
/// <param name="changes">What changed.</param>
/// <param name="edit">Where the text changed, with <see cref="EditorChanges.Document"/>; null when it may have changed anywhere.</param>
/// <param name="viewTop">After a save, where the line at the top of the view as the save began was and is; null otherwise.</param>
public sealed class EditorChangedEventArgs(EditorChanges changes, TextEdit? edit = null, (long Before, long After)? viewTop = null) : EventArgs
{
    /// <summary>What changed, never <see cref="EditorChanges.None"/>.</summary>
    public EditorChanges Changes { get; } = changes;

    /// <summary>Where the text changed when <see cref="Changes"/> has <see cref="EditorChanges.Document"/>; null when it may have changed anywhere, or every position with it, as when another text was loaded or a save read the text anew from the saved file.</summary>
    public TextEdit? Edit { get; } = edit;

    /// <summary>
    /// After a save, where the line that was at the top of the view as it began started
    /// (<see cref="SaveRequest.ViewTop"/>) and where it starts in <see cref="Editor.Document"/>
    /// (<see cref="SaveResult.ViewTop"/>); null otherwise.
    /// </summary>
    public (long Before, long After)? ViewTop { get; } = viewTop;
}
