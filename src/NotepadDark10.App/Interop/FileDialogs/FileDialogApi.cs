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

/// <summary>Windows' <c>COMDLG_FILTERSPEC</c>: a file type of a file dialog, two texts the caller keeps in place.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct FileType
{
    /// <summary>What the list shows.</summary>
    public char* Name;

    /// <summary>The names of its files, as <c>*.txt</c>.</summary>
    public char* Pattern;
}

/// <summary>
/// Makes Windows' file dialogs. What they give belongs to the thread that made it and is let go of
/// with <see cref="Release"/>, there: the garbage collector would let go of it on its own thread.
/// </summary>
internal static partial class FileDialogApi
{
    /// <summary>What <see cref="IFileDialog.Show"/> gives after Cancel: <c>ERROR_CANCELLED</c> as an HRESULT.</summary>
    public const int Cancelled = unchecked((int)0x800704C7);

    /// <summary>FOS_FORCEFILESYSTEM: only what has a path can be chosen.</summary>
    public const uint ForceFileSystem = 0x40;

    /// <summary>SIGDN_FILESYSPATH: an item's name as its path.</summary>
    public const uint FileSystemPath = 0x80058000;

    /// <summary>SIGDN_PARENTRELATIVEPARSING: a file's name with its extension, whatever Explorer hides.</summary>
    public const uint NameInItsFolder = 0x80018001;

    /// <summary>CLSCTX_INPROC_SERVER.</summary>
    private const uint InThisProcess = 1;

    /// <summary>CLSID_FileOpenDialog and CLSID_FileSaveDialog.</summary>
    private static readonly Guid OpenDialog = new("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7");
    private static readonly Guid SaveDialog = new("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B");

    /// <summary>Makes Windows' Open dialog, not shown yet.</summary>
    /// <returns>The dialog.</returns>
    public static IFileDialog CreateOpenDialog() => Create(OpenDialog);

    /// <summary>Makes Windows' Save As dialog, not shown yet.</summary>
    /// <returns>The dialog.</returns>
    public static IFileDialog CreateSaveDialog() => Create(SaveDialog);

    /// <summary>
    /// Finds a file, for a dialog to offer. Of a path of over 259 characters on a share Windows takes
    /// the first ones alone, and can find a folder by them: the caller checks the name.
    /// </summary>
    /// <param name="path">Its full path, written as Windows writes it.</param>
    /// <returns>What was found, for the caller to release; null when Windows finds nothing by that path, as by one with <c>/</c>, <c>..</c> or the prefix <c>\\?\</c>.</returns>
    public static IShellItem? FindFile(string path) =>
        SHCreateItemFromParsingName(path, 0, typeof(IShellItem).GUID, out IShellItem? file) >= 0 ? file : null;

    /// <summary>Lets go of a dialog or of what it gave, on the thread that made the dialog.</summary>
    /// <param name="made">The object; null for none.</param>
    public static void Release(object? made) => (made as ComObject)?.FinalRelease();

    /// <summary>Makes a dialog.</summary>
    /// <param name="which">Its class.</param>
    /// <returns>The dialog.</returns>
    private static IFileDialog Create(in Guid which)
    {
        Marshal.ThrowExceptionForHR(CoCreateInstance(which, 0, InThisProcess, typeof(IFileDialog).GUID, out IFileDialog dialog));
        return dialog;
    }

    /// <summary>Windows' <c>CoCreateInstance</c>.</summary>
    /// <param name="classId">What to make.</param>
    /// <param name="outer">0: it is no part of another object.</param>
    /// <param name="context">Where it runs.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="made">The object.</param>
    /// <returns>Whether it worked, as an HRESULT.</returns>
    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(
        in Guid classId, nint outer, uint context, in Guid interfaceId, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IFileDialog>))] out IFileDialog made);

    /// <summary>Windows' <c>SHCreateItemFromParsingName</c>.</summary>
    /// <param name="path">What to find.</param>
    /// <param name="context">0: no bind context.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="item">What was found; null when nothing was.</param>
    /// <returns>Whether it was found, as an HRESULT.</returns>
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SHCreateItemFromParsingName(
        string path, nint context, in Guid interfaceId, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IShellItem>))] out IShellItem? item);
}
