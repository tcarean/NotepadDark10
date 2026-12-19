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

namespace NotepadDark10.Core.Shell;

/// <summary>The main window's title (R-004).</summary>
public static class TitleFormatter
{
    /// <summary><see cref="Strings.TitleFormat"/>, parsed once.</summary>
    private static readonly CompositeFormat Title = CompositeFormat.Parse(Strings.TitleFormat);

    /// <summary>
    /// Formats the title of the main window, string 5: <c>*</c> while the text has changes not
    /// saved, then the file's name, then <c> - Notepad Dark for Windows 10</c>. Example:
    /// <c>*list.txt - Notepad Dark for Windows 10</c>.
    /// </summary>
    /// <param name="modified">
    /// Whether the text has changes not saved. An Undo that brings back the saved text leaves it
    /// true (R-004); the caller keeps that state.
    /// </param>
    /// <param name="fileName">
    /// The file's path, or its name alone; the title shows the name with its extension and
    /// without its folder. Null before the text is first saved, which shows <c>Untitled</c>.
    /// </param>
    /// <returns>The title.</returns>
    public static string Format(bool modified, string? fileName) =>
        string.Format(
            CultureInfo.InvariantCulture,
            Title,
            modified ? Strings.ModifiedMark : string.Empty,
            fileName is null ? Strings.Untitled : Path.GetFileName(fileName));
}
