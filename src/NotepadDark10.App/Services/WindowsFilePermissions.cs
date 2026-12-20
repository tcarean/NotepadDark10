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
using NotepadDark10.App.Interop;
using NotepadDark10.Core.Editing;

namespace NotepadDark10.App.Services;

/// <summary>Core's <see cref="IFilePermissions"/>, by Windows' own <c>SetKernelObjectSecurity</c>, which writes the entries as they are.</summary>
internal sealed class WindowsFilePermissions : IFilePermissions
{
    /// <inheritdoc/>
    public bool Write(SafeFileHandle file, ReadOnlySpan<byte> descriptor) =>
        Advapi32.SetKernelObjectSecurity(file, Advapi32.AccessList, descriptor);
}
