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

using Microsoft.Win32.SafeHandles;

namespace NotepadDark10.Core.Editing;

/// <summary>
/// Windows' raw write of a file's permissions, which the App gives: what .NET writes, Windows
/// completes with what the file's folder hands down now, so a file could never get back exactly
/// what it had.
/// </summary>
public interface IFilePermissions
{
    /// <summary>Writes who may do what with a file, each entry as it is, inherited ones too.</summary>
    /// <param name="file">The file, opened with the right to change its permissions.</param>
    /// <param name="descriptor">A self-relative security descriptor, of which the access list is taken.</param>
    /// <returns>False when Windows refused.</returns>
    bool Write(SafeFileHandle file, ReadOnlySpan<byte> descriptor);
}
