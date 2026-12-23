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

using System.Globalization;
using NotepadDark10.Core.Editing;

namespace NotepadDark10.Core.Shell;

/// <summary>What the window does outside itself: the browser, the program started again and the recent files.</summary>
public interface IShell
{
    /// <summary>Opens an address in the default browser, as Search with Bing does (R-034).</summary>
    /// <param name="address">The whole address.</param>
    void OpenUrl(string address);

    /// <summary>Starts another process of the program with an empty window (R-021).</summary>
    void StartNewWindow();

    /// <summary>Adds a file to Windows' recent files (R-079), which leaves it out when the user has turned them off.</summary>
    /// <param name="path">The file's full path.</param>
    void AddToRecentFiles(string path);
}

/// <summary>The time now, which Time/Date types (R-039).</summary>
public interface IClock
{
    /// <summary>The local date and time now.</summary>
    DateTime Now { get; }
}

/// <summary>The services <see cref="WindowModel"/> reaches the outside through; the App gives Windows', the tests fakes.</summary>
/// <param name="Clipboard">The clipboard of Cut, Copy and Paste.</param>
/// <param name="Shell">The browser, New Window and the recent files.</param>
/// <param name="Clock">The time of Time/Date.</param>
/// <param name="Culture">The user's region, whose short time and date Time/Date types.</param>
/// <param name="MessageBoxes">Shows the messages.</param>
/// <param name="Files">What New, Open, Save, Save As and closing the window need.</param>
public sealed record WindowServices(
    IClipboard Clipboard, IShell Shell, IClock Clock, CultureInfo Culture, IMessageBoxes MessageBoxes, FileServices Files);
