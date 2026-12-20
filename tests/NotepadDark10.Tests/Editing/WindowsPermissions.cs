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
using Microsoft.Win32.SafeHandles;
using NotepadDark10.Core.Editing;

namespace NotepadDark10.Tests.Editing;

/// <summary>Writes a file's permissions as Windows does, for Core's tests; the App has its own.</summary>
internal sealed partial class WindowsPermissions : IFilePermissions
{
    /// <summary>DACL_SECURITY_INFORMATION.</summary>
    private const uint Dacl = 4;

    public bool Write(SafeFileHandle file, ReadOnlySpan<byte> descriptor) => SetKernelObjectSecurity(file, Dacl, descriptor);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetKernelObjectSecurity(SafeFileHandle handle, uint information, ReadOnlySpan<byte> descriptor);
}
