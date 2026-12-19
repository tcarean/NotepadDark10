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

using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace NotepadDark10.Tests;

/// <summary>
/// Marks a file sparse, so that a test can make a file of gigabytes of zeros that takes no room
/// on the disk and no time to write.
/// </summary>
internal static partial class SparseFile
{
    /// <summary>FSCTL_SET_SPARSE.</summary>
    private const uint SetSparse = 0x000900C4;

    /// <summary>Marks the file open on <paramref name="handle"/> sparse; set its length afterwards.</summary>
    /// <param name="handle">A handle opened for writing.</param>
    /// <exception cref="Win32Exception">Windows refused.</exception>
    public static void MarkSparse(SafeFileHandle handle)
    {
        if (!DeviceIoControl(handle, SetSparse, 0, 0, 0, 0, out _, 0))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>kernel32's DeviceIoControl, with no buffers.</summary>
    /// <param name="device">The file.</param>
    /// <param name="code">The control code.</param>
    /// <param name="inBuffer">No input buffer: 0.</param>
    /// <param name="inSize">0.</param>
    /// <param name="outBuffer">No output buffer: 0.</param>
    /// <param name="outSize">0.</param>
    /// <param name="returned">The bytes returned, none.</param>
    /// <param name="overlapped">0: synchronous.</param>
    /// <returns>Whether it succeeded.</returns>
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle device, uint code, nint inBuffer, uint inSize, nint outBuffer, uint outSize, out uint returned, nint overlapped);
}
