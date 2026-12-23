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

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace NotepadDark10.App.Interop.FileDialogs;

/// <summary>Windows' <c>IFileSaveDialog</c>, what Save As has beside <see cref="IFileDialog"/>. The methods after its first are left out.</summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("84BCCD23-5FDE-4CDB-AEA4-AF64B83D78AB")]
internal unsafe partial interface IFileSaveDialog : IFileDialog
{
    /// <summary>Offers a file to be saved again: its name goes in the name box as it is on the disk, with no extension added.</summary>
    /// <param name="file">The file.</param>
    /// <returns>Whether it worked, as an HRESULT.</returns>
    [PreserveSig]
    int SetSaveAsItem(IShellItem file);
}
