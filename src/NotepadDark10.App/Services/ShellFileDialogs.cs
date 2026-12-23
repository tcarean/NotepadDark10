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

using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using NotepadDark10.App.Interop.FileDialogs;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;

namespace NotepadDark10.App.Services;

/// <summary>
/// Windows' Open and Save As dialogs with Notepad's Encoding list in them, set up with the calls
/// Notepad makes, but for one (docs/design/file-dialogs.md).
/// </summary>
/// <param name="owner">The window they open over.</param>
internal sealed class ShellFileDialogs(Window owner) : IFileDialogs
{
    /// <summary>The numbers of the Encoding list and of its group in the dialogs, Notepad's.</summary>
    private const uint List = 1;
    private const uint Group = 2;

    /// <summary>The two file types, each its text and its pattern, the first selected.</summary>
    internal static IReadOnlyList<(string Name, string Pattern)> FileTypes { get; } =
        [(Strings.FilterTextDocuments, "*" + Strings.TextExtension), (Strings.FilterAllFiles, "*.*")];

    /// <inheritdoc/>
    public OpenChoice? ShowOpen() =>
        Show(MakeOpen, EncodingList.ForOpen) is var (path, encoding) ? new OpenChoice(path, encoding) : null;

    /// <inheritdoc/>
    public SaveAsChoice? ShowSaveAs(SaveAsRequest request) =>
        Show(() => MakeSaveAs(request), EncodingList.ForSaveAs) is var (path, encoding) ? new SaveAsChoice(path, encoding ?? request.Encoding) : null;

    /// <summary>The Open dialog, set up and not shown.</summary>
    /// <returns>The dialog, for the caller to release.</returns>
    internal static IFileDialog MakeOpen() =>
        SetUp(FileDialogApi.CreateOpenDialog(), Strings.OpenTitle, EncodingList.ForOpen, selected: null);

    /// <summary>The Save As dialog, set up and not shown.</summary>
    /// <param name="request">What it offers.</param>
    /// <returns>The dialog, for the caller to release.</returns>
    internal static IFileDialog MakeSaveAs(SaveAsRequest request)
    {
        IFileDialog dialog = SetUp(FileDialogApi.CreateSaveDialog(), Strings.SaveAsTitle, EncodingList.ForSaveAs, request.Encoding);
        if (!Offer(dialog, request.File) && request.Name.Length > 0)
        {
            dialog.SetFileName(request.Name);
        }

        return dialog;
    }

    /// <summary>
    /// Has a Save As dialog offer a file by its own name. The same name set as a text would get the
    /// default extension when Windows does not know its own: <c>notes.bak.txt</c>.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="saved">The file; null for none.</param>
    /// <returns>Whether it is offered; false when Windows does not find it, or finds another in its place.</returns>
    private static bool Offer(IFileDialog dialog, SavedFile? saved)
    {
        IShellItem? file = saved is null ? null : FileDialogApi.FindFile(saved.Path);
        try
        {
            // Windows cuts a long path on a share, and finds a folder by what is left of it.
            return file is not null
                && string.Equals(file.GetDisplayName(FileDialogApi.NameInItsFolder), saved!.Name, StringComparison.OrdinalIgnoreCase)
                && ((IFileSaveDialog)dialog).SetSaveAsItem(file) >= 0;
        }
        finally
        {
            FileDialogApi.Release(file);
        }
    }

    /// <summary>The encoding selected in a dialog's list.</summary>
    /// <param name="dialog">The dialog, closed or not shown yet.</param>
    /// <param name="encodings">What its list holds.</param>
    /// <returns>The encoding; null for Auto-Detect.</returns>
    internal static TextEncodingKind? Chosen(IFileDialog dialog, IReadOnlyList<TextEncodingKind?> encodings) =>
        encodings[(int)((IFileDialogCustomize)dialog).GetSelectedControlItem(List)];

    /// <summary>Sets a dialog up as Notepad does. An extension is added to a name by Windows, by the default one and the file type selected.</summary>
    /// <param name="dialog">The dialog, new.</param>
    /// <param name="title">Its title.</param>
    /// <param name="encodings">What its Encoding list holds.</param>
    /// <param name="selected">The item selected.</param>
    /// <returns>The dialog.</returns>
    private static unsafe IFileDialog SetUp(IFileDialog dialog, string title, IReadOnlyList<TextEncodingKind?> encodings, TextEncodingKind? selected)
    {
        dialog.SetTitle(title);
        dialog.SetDefaultExtension(Strings.TextExtension[1..]);
        fixed (char* firstName = FileTypes[0].Name, firstPattern = FileTypes[0].Pattern, secondName = FileTypes[1].Name, secondPattern = FileTypes[1].Pattern)
        {
            FileType* types = stackalloc FileType[]
            {
                new() { Name = firstName, Pattern = firstPattern },
                new() { Name = secondName, Pattern = secondPattern },
            };
            dialog.SetFileTypes(2, types);
        }

        dialog.SetOptions(dialog.GetOptions() | FileDialogApi.ForceFileSystem);

        IFileDialogCustomize controls = (IFileDialogCustomize)dialog;
        controls.StartVisualGroup(Group, Strings.EncodingLabel);
        controls.AddComboBox(List);
        for (int i = 0; i < encodings.Count; i++)
        {
            controls.AddControlItem(List, (uint)i, EncodingList.NameOf(encodings[i]));
            if (encodings[i] == selected)
            {
                controls.SetSelectedControlItem(List, (uint)i);
            }
        }

        controls.EndVisualGroup();
        return dialog;
    }

    /// <summary>Shows a dialog until it is answered.</summary>
    /// <param name="make">Makes it.</param>
    /// <param name="encodings">What its Encoding list holds.</param>
    /// <returns>The file and the encoding chosen; null after Cancel.</returns>
    /// <exception cref="IOException">Windows cannot make or show the dialog; the flow tells it and stops, the text kept.</exception>
    /// <exception cref="UnauthorizedAccessException">The same, when Windows denies access.</exception>
    internal (string Path, TextEncodingKind? Encoding)? Show(Func<IFileDialog> make, IReadOnlyList<TextEncodingKind?> encodings)
    {
        IFileDialog? dialog = null;
        IShellItem? file = null;
        try
        {
            dialog = make();
            int result = dialog.Show(new WindowInteropHelper(owner).Handle);
            if (result == FileDialogApi.Cancelled)
            {
                return null;
            }

            Marshal.ThrowExceptionForHR(result);
            file = dialog.GetResult();
            return (file.GetDisplayName(FileDialogApi.FileSystemPath), Chosen(dialog, encodings));
        }
        catch (Exception e) when (e is not (IOException or UnauthorizedAccessException))
        {
            // The framework makes an exception of its own of many of Windows' answers, as
            // ArgumentException of E_INVALIDARG, and the flow takes a file's errors alone.
            throw new IOException(e.Message, e.HResult);
        }
        finally
        {
            FileDialogApi.Release(file);
            FileDialogApi.Release(dialog);
        }
    }
}
