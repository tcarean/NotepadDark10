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
using System.Windows;
using Microsoft.Win32;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Services;

/// <summary>
/// Windows' Open and Save As dialogs as WPF gives them, without Notepad's Encoding list: a file
/// opens with Auto-Detect and is saved in the encoding it has. Stage 09 of the plan replaces it.
/// </summary>
/// <param name="owner">The window they open over.</param>
internal sealed class StockFileDialogs(Window owner) : IFileDialogs
{
    /// <summary>The two file types, as WPF takes them: each its text and its pattern.</summary>
    internal static string Filter => $"{Strings.FilterTextDocuments}|*.txt|{Strings.FilterAllFiles}|*.*";

    /// <inheritdoc/>
    public OpenChoice? ShowOpen()
    {
        OpenFileDialog dialog = new() { Title = Strings.OpenTitle, Filter = Filter };
        return dialog.ShowDialog(owner) == true ? new OpenChoice(Path.GetFullPath(dialog.FileName), Encoding: null) : null;
    }

    /// <inheritdoc/>
    public SaveAsChoice? ShowSaveAs(SaveAsRequest request)
    {
        SaveFileDialog dialog = new() { Title = Strings.SaveAsTitle, Filter = Filter, FileName = request.Name };
        return dialog.ShowDialog(owner) == true ? new SaveAsChoice(Path.GetFullPath(dialog.FileName), request.Encoding) : null;
    }
}
