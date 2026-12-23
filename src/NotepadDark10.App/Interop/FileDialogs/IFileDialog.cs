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

/// <summary>
/// Windows' <c>IFileDialog</c>, what its Open and Save As dialogs have in common. Every method is
/// declared, in Windows' order, since each stands at its place in the table; those the program does
/// not call take and give plain handles.
/// </summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("42F85136-DB7E-439C-85F1-E4075D135FC8")]
internal unsafe partial interface IFileDialog
{
    /// <summary>Shows the dialog until it is answered.</summary>
    /// <param name="owner">The window it opens over, which takes no input meanwhile.</param>
    /// <returns>0 after Open or Save, <see cref="FileDialogApi.Cancelled"/> after Cancel, else an error.</returns>
    [PreserveSig]
    int Show(nint owner);

    /// <summary>Sets the file types of the dialog's list; the first is selected.</summary>
    /// <param name="count">How many.</param>
    /// <param name="types">The types.</param>
    void SetFileTypes(uint count, FileType* types);

    /// <summary>Not called.</summary>
    /// <param name="index">The type to select, from 1.</param>
    void SetFileTypeIndex(uint index);

    /// <summary>Not called.</summary>
    /// <returns>The type selected, from 1.</returns>
    uint GetFileTypeIndex();

    /// <summary>Not called.</summary>
    /// <param name="events">Who is told of what happens in the dialog.</param>
    /// <returns>What <see cref="Unadvise"/> takes.</returns>
    uint Advise(nint events);

    /// <summary>Not called.</summary>
    /// <param name="cookie">What <see cref="Advise"/> gave.</param>
    void Unadvise(uint cookie);

    /// <summary>Sets how the dialog behaves.</summary>
    /// <param name="options">All its options, those it had included.</param>
    void SetOptions(uint options);

    /// <summary>How the dialog behaves: Windows' own choice for each kind until <see cref="SetOptions"/>.</summary>
    /// <returns>Its options.</returns>
    uint GetOptions();

    /// <summary>Not called.</summary>
    /// <param name="folder">The folder it opens in when Windows remembers none.</param>
    void SetDefaultFolder(nint folder);

    /// <summary>Not called.</summary>
    /// <param name="folder">The folder it opens in.</param>
    void SetFolder(nint folder);

    /// <summary>Not called.</summary>
    /// <returns>The folder it shows.</returns>
    nint GetFolder();

    /// <summary>Not called.</summary>
    /// <returns>What is selected in it.</returns>
    nint GetCurrentSelection();

    /// <summary>Puts a text in the name box.</summary>
    /// <param name="name">The text.</param>
    void SetFileName(string name);

    /// <summary>Not called.</summary>
    /// <returns>The text of the name box.</returns>
    string GetFileName();

    /// <summary>Sets the dialog's title.</summary>
    /// <param name="title">The title.</param>
    void SetTitle(string title);

    /// <summary>Not called.</summary>
    /// <param name="text">The text of the button that ends the dialog.</param>
    void SetOkButtonLabel(string text);

    /// <summary>Not called.</summary>
    /// <param name="label">The label of the name box.</param>
    void SetFileNameLabel(string label);

    /// <summary>What was chosen, once <see cref="Show"/> gave 0.</summary>
    /// <returns>The file, which the caller releases.</returns>
    [return: MarshalUsing(typeof(UniqueComInterfaceMarshaller<IShellItem>))]
    IShellItem GetResult();

    /// <summary>Not called.</summary>
    /// <param name="folder">A folder for the dialog's list of places.</param>
    /// <param name="where">At its top or its bottom.</param>
    void AddPlace(nint folder, int where);

    /// <summary>Sets the extension a name typed without one gets; the dialog changes it with the type selected.</summary>
    /// <param name="extension">The extension, without its dot.</param>
    void SetDefaultExtension(string extension);

    /// <summary>Not called.</summary>
    /// <param name="result">What <see cref="Show"/> is to give.</param>
    void Close(int result);

    /// <summary>Not called.</summary>
    /// <param name="client">Under what name Windows remembers the dialog's folder and size.</param>
    void SetClientGuid(in Guid client);

    /// <summary>Not called.</summary>
    void ClearClientData();

    /// <summary>Not called.</summary>
    /// <param name="filter">Who chooses what the dialog lists.</param>
    void SetFilter(nint filter);
}
