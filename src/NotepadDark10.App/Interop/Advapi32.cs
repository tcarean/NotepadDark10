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

namespace NotepadDark10.App.Interop;

/// <summary>The functions of advapi32.dll the program calls.</summary>
internal static partial class Advapi32
{
    /// <summary>Every test of <c>IsTextUnicode</c>: the value Notepad passes in its flags.</summary>
    public const int AllTests = -1;

    /// <summary>DACL_SECURITY_INFORMATION: the list of who may do what.</summary>
    public const uint AccessList = 4;

    /// <summary>
    /// Windows' <c>IsTextUnicode</c>: whether a buffer is likely UTF-16 LE. On input the flags name
    /// the tests to run; on output, the tests the buffer passed.
    /// </summary>
    /// <param name="buffer">The bytes.</param>
    /// <param name="size">Their number.</param>
    /// <param name="flags">The tests in, the results out.</param>
    /// <returns>Windows' answer.</returns>
    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool IsTextUnicode(byte* buffer, int size, ref int flags);

    /// <summary>Windows' <c>SetKernelObjectSecurity</c>: writes parts of an object's security descriptor as they are given.</summary>
    /// <param name="handle">The object, opened with the rights the parts need.</param>
    /// <param name="information">Which parts, as <see cref="AccessList"/>.</param>
    /// <param name="descriptor">A self-relative security descriptor.</param>
    /// <returns>Whether it wrote them.</returns>
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetKernelObjectSecurity(SafeFileHandle handle, uint information, ReadOnlySpan<byte> descriptor);
}
