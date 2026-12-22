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

namespace NotepadDark10.Core.Shell;

/// <summary>
/// What a menu item or an accelerator does: one value for each item of Notepad's menus and
/// accelerator tables (<c>docs/notepad-reference.md</c>, "Menus" and "Accelerators"), but View
/// Help and Send Feedback, which the program has not (R-009).
/// </summary>
public enum CommandId
{
    /// <summary>File, New (R-020).</summary>
    New,

    /// <summary>File, New Window (R-021).</summary>
    NewWindow,

    /// <summary>File, Open (R-022).</summary>
    Open,

    /// <summary>File, Save (R-025).</summary>
    Save,

    /// <summary>File, Save As (R-025).</summary>
    SaveAs,

    /// <summary>File, Page Setup (R-048).</summary>
    PageSetup,

    /// <summary>File, Print (R-049).</summary>
    Print,

    /// <summary>File, Exit, and Ctrl+W (R-027).</summary>
    Exit,

    /// <summary>Edit, Undo, and Alt+Backspace (R-032).</summary>
    Undo,

    /// <summary>Edit, Cut (R-033).</summary>
    Cut,

    /// <summary>Edit, Copy, and Ctrl+Insert (R-033).</summary>
    Copy,

    /// <summary>Edit, Paste (R-033).</summary>
    Paste,

    /// <summary>Edit, Delete (R-033).</summary>
    Delete,

    /// <summary>Edit, Search with Bing (R-034).</summary>
    SearchWithBing,

    /// <summary>Edit, Find (R-035).</summary>
    Find,

    /// <summary>Edit, Find Next (R-036).</summary>
    FindNext,

    /// <summary>Edit, Find Previous (R-036).</summary>
    FindPrevious,

    /// <summary>Edit, Replace (R-037).</summary>
    Replace,

    /// <summary>Edit, Go To (R-038).</summary>
    GoTo,

    /// <summary>Edit, Select All (R-033).</summary>
    SelectAll,

    /// <summary>Edit, Time/Date (R-039).</summary>
    TimeDate,

    /// <summary>Format, Word Wrap (R-043).</summary>
    WordWrap,

    /// <summary>Format, Font (R-044).</summary>
    Font,

    /// <summary>View, Zoom, Zoom In (R-045).</summary>
    ZoomIn,

    /// <summary>View, Zoom, Zoom Out (R-045).</summary>
    ZoomOut,

    /// <summary>View, Zoom, Restore Default Zoom (R-045).</summary>
    RestoreDefaultZoom,

    /// <summary>View, Status Bar (R-046).</summary>
    StatusBar,

    /// <summary>Help, About Notepad Dark for Windows 10 (R-047).</summary>
    About,
}
