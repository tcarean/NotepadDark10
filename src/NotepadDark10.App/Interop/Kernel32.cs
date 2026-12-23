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

namespace NotepadDark10.App.Interop;

/// <summary>The functions of kernel32.dll the program calls.</summary>
internal static partial class Kernel32
{
    /// <summary>Windows' <c>GetACP</c>: the ANSI code page, which Core reads and saves ANSI in.</summary>
    /// <returns>Its number, such as 1252.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GetACP")]
    public static partial int GetAnsiCodePage();

    /// <summary>The command line as the program was started with it: <see cref="Environment.CommandLine"/> is put together again from its arguments, and has lost its spaces and quotes.</summary>
    /// <returns>The whole line, the program's own path first.</returns>
    public static string GetCommandLine() => Marshal.PtrToStringUni(GetCommandLineW()) ?? string.Empty;

    /// <summary>Windows' <c>GetCommandLineW</c>.</summary>
    /// <returns>The line, which stays Windows'.</returns>
    [LibraryImport("kernel32.dll")]
    private static partial nint GetCommandLineW();
}
