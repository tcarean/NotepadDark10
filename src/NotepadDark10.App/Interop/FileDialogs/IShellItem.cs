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

/// <summary>Windows' <c>IShellItem</c>: a file, a folder or anything else Explorer shows. Its last two methods are left out.</summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
internal partial interface IShellItem
{
    /// <summary>Not called.</summary>
    /// <param name="context">A bind context.</param>
    /// <param name="handler">Which handler.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <returns>The handler.</returns>
    nint BindToHandler(nint context, in Guid handler, in Guid interfaceId);

    /// <summary>Not called.</summary>
    /// <returns>The folder the item is in.</returns>
    nint GetParent();

    /// <summary>The item's name in one of its forms.</summary>
    /// <param name="form">The form, as <see cref="FileDialogApi.FileSystemPath"/>.</param>
    /// <returns>The name.</returns>
    string GetDisplayName(uint form);
}
