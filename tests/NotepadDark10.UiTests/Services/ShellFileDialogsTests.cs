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
using NotepadDark10.App.Interop.FileDialogs;
using NotepadDark10.App.Services;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.UiTests.Services;

/// <summary>
/// Windows' Open and Save As dialogs as the program sets them up, made and never shown: what they
/// look like and give back is the desktop tests' (<c>FileDialogTests</c>).
/// </summary>
[Collection(OnStaThread.Name)]
public class ShellFileDialogsTests
{
    /// <summary>FOS_OVERWRITEPROMPT, FOS_FORCEFILESYSTEM, FOS_PATHMUSTEXIST and FOS_FILEMUSTEXIST.</summary>
    private const uint AsksToReplace = 0x2;
    private const uint OnlyFiles = 0x40;
    private const uint FolderMustExist = 0x800;
    private const uint FileMustExist = 0x1000;

    /// <summary>The two file types of Notepad's dialogs, the first selected; Windows adds the second's pattern to its name.</summary>
    [Fact]
    public void R022_TheDialogsFilters_AreNotepads()
    {
        Assert.Equal([("Text Documents (*.txt)", "*.txt"), ("All Files ", "*.*")], ShellFileDialogs.FileTypes);
    }

    [Fact]
    public void R022_Open_StartsOnAutoDetect()
    {
        Ui.Run(() =>
        {
            IFileDialog dialog = ShellFileDialogs.MakeOpen();
            try
            {
                Assert.Null(ShellFileDialogs.Chosen(dialog, EncodingList.ForOpen));
                Assert.Equal(OnlyFiles | FolderMustExist | FileMustExist, dialog.GetOptions() & (OnlyFiles | FolderMustExist | FileMustExist));
            }
            finally
            {
                FileDialogApi.Release(dialog);
            }
        });
    }

    /// <summary>Save As starts on the text's encoding and the name offered; Windows asks before it replaces a file.</summary>
    [Theory]
    [InlineData("*.txt", TextEncodingKind.Utf8)]
    [InlineData("list.txt", TextEncodingKind.Ansi)]
    [InlineData("list.txt", TextEncodingKind.Utf8Bom)]
    [InlineData("", TextEncodingKind.Utf16BE)]
    public void R025_SaveAs_StartsOnTheTextsEncoding_AndTheNameOffered(string name, TextEncodingKind encoding)
    {
        Ui.Run(() =>
        {
            IFileDialog dialog = ShellFileDialogs.MakeSaveAs(new SaveAsRequest(name, encoding));
            try
            {
                Assert.Equal(encoding, ShellFileDialogs.Chosen(dialog, EncodingList.ForSaveAs));

                // Windows answers with an error for the name of a dialog that was given none.
                Assert.Equal(name, name.Length > 0 ? dialog.GetFileName() : string.Empty);
                Assert.Equal(OnlyFiles | AsksToReplace, dialog.GetOptions() & (OnlyFiles | AsksToReplace));
            }
            finally
            {
                FileDialogApi.Release(dialog);
            }
        });
    }

    /// <summary>
    /// The name of a file comes from the file itself, which its letters show: given as a text, the
    /// dialog would add <c>.txt</c> to it (<c>FileDialogTests</c>). A file Windows does not find leaves
    /// the text, and so does another it finds in its place: it cuts a path of over 259 characters on a
    /// share, which can leave a folder's.
    /// </summary>
    [Theory]
    [InlineData("NOTES.BAK", "notes.bak", "notes.bak")]
    [InlineData("HOSTS", "hosts", "hosts")]
    [InlineData("gone.bak", "gone.bak", "offered")]
    [InlineData("*.bak", "notes.bak", "offered")]
    [InlineData("", "notes.bak", "offered")]
    [InlineData("notes.bak.", "notes.bak.", "offered")]
    public void R025_SaveAs_OffersTheNameOfTheFileItself(string file, string name, string offered)
    {
        string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.UiTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "notes.bak"), "x");
        File.WriteAllText(Path.Combine(folder, "hosts"), "x");
        try
        {
            Ui.Run(() =>
            {
                SaveAsRequest request = new("offered", TextEncodingKind.Utf8, new SavedFile(Path.Combine(folder, file), name));
                IFileDialog dialog = ShellFileDialogs.MakeSaveAs(request);
                try
                {
                    Assert.Equal(offered, dialog.GetFileName());
                }
                finally
                {
                    FileDialogApi.Release(dialog);
                }
            });
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Whatever Windows answers in place of a dialog comes back as an error the flow tells, the text
    /// kept; the framework makes another exception of each, which would end the program.
    /// </summary>
    /// <param name="error">Windows' answer: E_FAIL, E_INVALIDARG, E_NOINTERFACE, E_NOTIMPL, E_POINTER, E_OUTOFMEMORY, REGDB_E_CLASSNOTREG, E_UNEXPECTED.</param>
    [Theory]
    [InlineData(0x80004005)]
    [InlineData(0x80070057)]
    [InlineData(0x80004002)]
    [InlineData(0x80004001)]
    [InlineData(0x80004003)]
    [InlineData(0x8007000E)]
    [InlineData(0x80040154)]
    [InlineData(0x8000FFFF)]
    public void R030_ADialogWindowsCannotShow_IsAnErrorTheFlowTells(uint error)
    {
        int code = unchecked((int)error);
        IOException? told = null;

        Ui.Run(() =>
        {
            ShellFileDialogs dialogs = new(new Window());
            told = Assert.Throws<IOException>(() => dialogs.Show(() => throw Marshal.GetExceptionForHR(code)!, EncodingList.ForOpen));
        });

        Assert.Equal(code, told!.HResult);
    }
}
