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

/// <summary>Why a save wrote nothing.</summary>
public enum SaveError
{
    /// <summary>It was saved.</summary>
    None,

    /// <summary>The folder does not exist.</summary>
    NotFound,

    /// <summary>The file is read-only, the user may not write or delete it or write to its folder, the path names a folder or a stream of a file, or the new file would let in users the original does not.</summary>
    AccessDenied,

    /// <summary>Another program holds the file.</summary>
    InUse,

    /// <summary>The disk has no room for the whole new file.</summary>
    DiskFull,

    /// <summary>The file would be over <see cref="SaveOptions.MaxFileBytes"/>: string 7 (R-052).</summary>
    TooLarge,

    /// <summary>Anything else; <see cref="SaveResult.Win32Error"/> and <see cref="SaveResult.Message"/> say what.</summary>
    Failed,
}

/// <summary>The text after a save, or why there is none; then the file that was to be replaced is as it was.</summary>
/// <param name="Document">The text, unmodified in its file: over the same bytes as before, or read anew from the saved file. Null when nothing was saved.</param>
/// <param name="Error">Why nothing was saved; <see cref="SaveError.None"/> when it was.</param>
/// <param name="Win32Error">Windows' error code, or 0.</param>
/// <param name="Message">The framework's message, for a log; never shown, since it may name the path.</param>
public sealed record SaveResult(TextDocument? Document, SaveError Error, int Win32Error, string? Message)
{
    /// <summary>The caret's place in <see cref="Document"/>.</summary>
    public long Caret { get; init; }

    /// <summary>The place of the selection's other end.</summary>
    public long Anchor { get; init; }

    /// <summary>The place of <see cref="SaveRequest.ViewTop"/>.</summary>
    public long ViewTop { get; init; }

    /// <summary>The edit Undo reverts in <see cref="Document"/>; null when there is none or it was too large to keep.</summary>
    internal UndoStep? Undo { get; init; }
}
