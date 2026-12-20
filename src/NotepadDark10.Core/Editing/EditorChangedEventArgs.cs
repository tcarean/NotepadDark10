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

/// <summary>Tells what changed, once for a whole edit or move.</summary>
/// <param name="changes">What changed.</param>
public sealed class EditorChangedEventArgs(EditorChanges changes) : EventArgs
{
    /// <summary>What changed, never <see cref="EditorChanges.None"/>.</summary>
    public EditorChanges Changes { get; } = changes;
}
