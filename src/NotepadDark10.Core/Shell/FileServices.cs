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

using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Shell;

/// <summary>What the user chose in the Open dialog.</summary>
/// <param name="Path">The file.</param>
/// <param name="Encoding">The encoding to read it in; null for <c>Auto-Detect</c>.</param>
public sealed record OpenChoice(string Path, TextEncodingKind? Encoding);

/// <summary>What the Save As dialog offers. It opens in the folder Windows last used it in, as Notepad's.</summary>
/// <param name="Name">The name in its name box when Windows finds no <paramref name="File"/>, as <c>*.txt</c> for a new text; the dialog may add an extension to it. Empty for none (R-025).</param>
/// <param name="Encoding">The encoding its list is set to.</param>
/// <param name="File">The file whose own name it offers; null to offer <paramref name="Name"/>.</param>
public sealed record SaveAsRequest(string Name, TextEncodingKind Encoding, SavedFile? File = null);

/// <summary>A file Save As offers by its own name, which Windows is asked for.</summary>
/// <param name="Path">The path to ask by.</param>
/// <param name="Name">The file's name: whatever else Windows finds by the path is not the file.</param>
public sealed record SavedFile(string Path, string Name);

/// <summary>What the user chose in the Save As dialog.</summary>
/// <param name="Path">The file to write; the user agreed to replace it when it exists.</param>
/// <param name="Encoding">The encoding to write it in.</param>
public sealed record SaveAsChoice(string Path, TextEncodingKind Encoding);

/// <summary>Windows' Open and Save As dialogs.</summary>
public interface IFileDialogs
{
    /// <summary>Shows the Open dialog (R-022).</summary>
    /// <returns>The choice; null after Cancel.</returns>
    OpenChoice? ShowOpen();

    /// <summary>Shows the Save As dialog (R-025).</summary>
    /// <param name="request">What it offers.</param>
    /// <returns>The choice; null after Cancel.</returns>
    SaveAsChoice? ShowSaveAs(SaveAsRequest request);
}

/// <summary>An answer to the save prompt.</summary>
public enum SaveAnswer
{
    /// <summary>Save, then go on.</summary>
    Save,

    /// <summary>Go on and lose the changes.</summary>
    DontSave,

    /// <summary>Do nothing.</summary>
    Cancel,
}

/// <summary>The save prompt (R-026).</summary>
public interface ISavePrompt
{
    /// <summary>Asks whether to save the changes.</summary>
    /// <param name="name">The file's full path, or <c>Untitled</c>.</param>
    /// <returns>The answer; Esc and the close button cancel.</returns>
    SaveAnswer Ask(string name);
}

/// <summary>Runs long work off the UI thread while the window goes on repainting (R-055, R-056).</summary>
public interface IBackgroundRunner
{
    /// <summary>
    /// Runs work on another thread and comes back with its result once it is done. Meanwhile the UI
    /// thread takes its messages, so the caller can be called again; what the work throws is thrown
    /// here.
    /// </summary>
    /// <typeparam name="T">What the work gives.</typeparam>
    /// <param name="work">The work, which touches nothing of the UI thread's.</param>
    /// <param name="mayGiveUp">
    /// Whether the work is left to itself when the program shuts down meanwhile, as opening a file
    /// is; a save is waited for all the same, so that it is never cut short.
    /// </param>
    /// <returns>Its result.</returns>
    /// <exception cref="OperationCanceledException">The program shuts down and the work was given up.</exception>
    T Run<T>(Func<T> work, bool mayGiveUp = false);
}

/// <summary>What New, Open, Save, Save As and closing the window need.</summary>
/// <param name="Dialogs">The Open and Save As dialogs.</param>
/// <param name="SavePrompt">The save prompt.</param>
/// <param name="Runner">Runs the opening and saving of large files.</param>
/// <param name="Open">How files are opened: the ANSI code page, Windows' test and the sizes.</param>
/// <param name="Save">How files are saved: Windows' write of permissions and the sizes.</param>
public sealed record FileServices(
    IFileDialogs Dialogs, ISavePrompt SavePrompt, IBackgroundRunner Runner, FileOpenOptions Open, SaveOptions Save);
