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

namespace NotepadDark10.Core.Shell;

/// <summary>
/// Every text the program shows, one member each. A member's comment gives the ID of the text in
/// the Strings table of <c>docs/notepad-reference.md</c>, or says where Notepad shows it when the
/// table does not hold it. Where Notepad's text names Notepad, the program's name stands in its
/// place (R-003). XAML and code-behind hold no text of their own.
/// </summary>
public static class Strings
{
    /// <summary>The program's name, wherever Notepad calls itself <c>Notepad</c> (R-003).</summary>
    public const string ProgramName = "Notepad Dark for Windows 10";

    /// <summary>String 4: the name of a text not saved yet.</summary>
    public const string Untitled = "Untitled";

    /// <summary>
    /// String 5, <c>%1%2 - Notepad</c>: the window's title. <c>{0}</c> is
    /// <see cref="ModifiedMark"/> or nothing, <c>{1}</c> the file's name.
    /// </summary>
    public const string TitleFormat = "{0}{1} - " + ProgramName;

    /// <summary>
    /// The <c>%1</c> of string 5 while the text has changes not saved; Notepad's code supplies it,
    /// not its string table.
    /// </summary>
    public const string ModifiedMark = "*";

    /// <summary>String 32: the encoding of the Windows ANSI code page.</summary>
    public const string EncodingAnsi = "ANSI";

    /// <summary>String 33: UTF-16, little-endian.</summary>
    public const string EncodingUtf16LE = "UTF-16 LE";

    /// <summary>String 34: UTF-16, big-endian.</summary>
    public const string EncodingUtf16BE = "UTF-16 BE";

    /// <summary>String 35: UTF-8 without a byte order mark.</summary>
    public const string EncodingUtf8 = "UTF-8";

    /// <summary>String 58: UTF-8 with a byte order mark.</summary>
    public const string EncodingUtf8Bom = "UTF-8 with BOM";
}
