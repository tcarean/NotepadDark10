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

namespace NotepadDark10.Core.Shell;

/// <summary>What the Encoding list of the Open and Save As dialogs holds, in Notepad's order (R-022, R-025).</summary>
public static class EncodingList
{
    /// <summary>Save As's: the encodings.</summary>
    public static IReadOnlyList<TextEncodingKind?> ForSaveAs { get; } =
    [
        TextEncodingKind.Ansi, TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE, TextEncodingKind.Utf8, TextEncodingKind.Utf8Bom,
    ];

    /// <summary>Open's: <c>Auto-Detect</c>, which is null, then the encodings.</summary>
    public static IReadOnlyList<TextEncodingKind?> ForOpen { get; } = [null, .. ForSaveAs];

    /// <summary>The text of an item.</summary>
    /// <param name="encoding">The item; null for <c>Auto-Detect</c>.</param>
    /// <returns>Its text, as <c>UTF-8 with BOM</c>.</returns>
    public static string NameOf(TextEncodingKind? encoding) => encoding?.DisplayName() ?? Strings.EncodingAutoDetect;
}
