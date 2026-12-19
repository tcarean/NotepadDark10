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

/// <summary>A text's line end (R-029): the first one in its file, Windows (CRLF) for a file without one and a new text.</summary>
public enum LineEnding
{
    /// <summary>CR LF, <c>Windows (CRLF)</c>.</summary>
    Crlf,

    /// <summary>LF, <c>Unix (LF)</c>.</summary>
    Lf,

    /// <summary>CR, <c>Macintosh (CR)</c>.</summary>
    Cr,
}
