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

/// <summary>The Windows clipboard as the editor sees it: text alone (R-033). The App implements it.</summary>
public interface IClipboard
{
    /// <summary>Whether it holds text, so that Paste has something to insert.</summary>
    bool HasText { get; }

    /// <summary>Reads its text.</summary>
    /// <returns>The text; null when it holds none or another program keeps the clipboard open.</returns>
    string? GetText();

    /// <summary>Puts text on it in place of what it holds.</summary>
    /// <param name="text">The text, not empty.</param>
    /// <returns>Whether it took the text; false when another program keeps the clipboard open.</returns>
    bool SetText(string text);
}
