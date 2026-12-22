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

/// <summary>
/// Finds the first code unit outside a set of characters below 0x80, in raw bytes or in typed
/// code units: what <see cref="DocumentReader.CountLeading"/> asks along a text without decoding it.
/// </summary>
internal interface ICodeUnitScan
{
    /// <summary>Finds the first byte outside the set.</summary>
    /// <param name="bytes">Bytes of a file in UTF-8 or an ANSI code page.</param>
    /// <returns>Its index, or -1 when every byte is in the set.</returns>
    int IndexOfOther(ReadOnlySpan<byte> bytes);

    /// <summary>Finds the first code unit outside the set.</summary>
    /// <param name="units">UTF-16 code units.</param>
    /// <returns>Its index, or -1 when every unit is in the set.</returns>
    int IndexOfOther(ReadOnlySpan<char> units);
}
