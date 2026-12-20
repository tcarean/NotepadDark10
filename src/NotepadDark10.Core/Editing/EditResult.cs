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

/// <summary>What an edit did.</summary>
public enum EditResult
{
    /// <summary>It was done.</summary>
    Done,

    /// <summary>There was nothing to do: nothing changed.</summary>
    Nothing,

    /// <summary>It is over a limit of <see cref="EditorLimits"/>: nothing changed, and string 7 says so (R-052, R-054).</summary>
    TooLarge,
}
