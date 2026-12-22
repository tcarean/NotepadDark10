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
/// The window's menus as data, which the App builds its menus from: Notepad's
/// (<c>docs/notepad-reference.md</c>, "Menus", "The text area's context menu") with the
/// departures of R-009 and R-012.
/// </summary>
public static class MenuDefinition
{
    /// <summary>
    /// The menu bar: File, Edit, Format, View and Help, each a submenu (R-008). Help holds About
    /// alone (R-009); the Options menu of R-013 joins in stage 11 of the plan.
    /// </summary>
    public static IReadOnlyList<MenuEntry> MenuBar { get; } =
    [
        MenuEntry.Submenu(
            Strings.MenuFile,
            MenuEntry.Item(Strings.MenuNew, CommandId.New, Strings.ShortcutNew),
            MenuEntry.Item(Strings.MenuNewWindow, CommandId.NewWindow, Strings.ShortcutNewWindow),
            MenuEntry.Item(Strings.MenuOpen, CommandId.Open, Strings.ShortcutOpen),
            MenuEntry.Item(Strings.MenuSave, CommandId.Save, Strings.ShortcutSave),
            MenuEntry.Item(Strings.MenuSaveAs, CommandId.SaveAs, Strings.ShortcutSaveAs),
            MenuEntry.Separator,
            MenuEntry.Item(Strings.MenuPageSetup, CommandId.PageSetup),
            MenuEntry.Item(Strings.MenuPrint, CommandId.Print, Strings.ShortcutPrint),
            MenuEntry.Separator,
            MenuEntry.Item(Strings.MenuExit, CommandId.Exit)),
        MenuEntry.Submenu(
            Strings.MenuEdit,
            MenuEntry.Item(Strings.MenuUndo, CommandId.Undo, Strings.ShortcutUndo),
            MenuEntry.Separator,
            MenuEntry.Item(Strings.MenuCut, CommandId.Cut, Strings.ShortcutCut),
            MenuEntry.Item(Strings.MenuCopy, CommandId.Copy, Strings.ShortcutCopy),
            MenuEntry.Item(Strings.MenuPaste, CommandId.Paste, Strings.ShortcutPaste),
            MenuEntry.Item(Strings.MenuDelete, CommandId.Delete, Strings.ShortcutDelete),
            MenuEntry.Separator,
            MenuEntry.Item(Strings.MenuSearchWithBing, CommandId.SearchWithBing, Strings.ShortcutSearchWithBing),
            MenuEntry.Item(Strings.MenuFind, CommandId.Find, Strings.ShortcutFind),
            MenuEntry.Item(Strings.MenuFindNext, CommandId.FindNext, Strings.ShortcutFindNext),
            MenuEntry.Item(Strings.MenuFindPrevious, CommandId.FindPrevious, Strings.ShortcutFindPrevious),
            MenuEntry.Item(Strings.MenuReplace, CommandId.Replace, Strings.ShortcutReplace),
            MenuEntry.Item(Strings.MenuGoTo, CommandId.GoTo, Strings.ShortcutGoTo),
            MenuEntry.Separator,
            MenuEntry.Item(Strings.MenuSelectAll, CommandId.SelectAll, Strings.ShortcutSelectAll),
            MenuEntry.Item(Strings.MenuTimeDate, CommandId.TimeDate, Strings.ShortcutTimeDate)),
        MenuEntry.Submenu(
            Strings.MenuFormat,
            MenuEntry.Item(Strings.MenuWordWrap, CommandId.WordWrap),
            MenuEntry.Item(Strings.MenuFont, CommandId.Font)),
        MenuEntry.Submenu(
            Strings.MenuView,
            MenuEntry.Submenu(
                Strings.MenuZoom,
                MenuEntry.Item(Strings.MenuZoomIn, CommandId.ZoomIn, Strings.ShortcutZoomIn),
                MenuEntry.Item(Strings.MenuZoomOut, CommandId.ZoomOut, Strings.ShortcutZoomOut),
                MenuEntry.Item(Strings.MenuRestoreDefaultZoom, CommandId.RestoreDefaultZoom, Strings.ShortcutRestoreDefaultZoom)),
            MenuEntry.Item(Strings.MenuStatusBar, CommandId.StatusBar)),
        MenuEntry.Submenu(
            Strings.MenuHelp,
            MenuEntry.Item(Strings.MenuAbout, CommandId.About)),
    ];

    /// <summary>
    /// The text area's context menu (R-012): Undo; Cut, Copy, Paste, Delete; Select All. Notepad's
    /// reading order and Unicode control character items are left out (ADR 0042).
    /// </summary>
    public static IReadOnlyList<MenuEntry> TextAreaContextMenu { get; } =
    [
        MenuEntry.Item(Strings.MenuUndo, CommandId.Undo),
        MenuEntry.Separator,
        MenuEntry.Item(Strings.MenuCut, CommandId.Cut),
        MenuEntry.Item(Strings.MenuCopy, CommandId.Copy),
        MenuEntry.Item(Strings.MenuPaste, CommandId.Paste),
        MenuEntry.Item(Strings.ContextMenuDelete, CommandId.Delete),
        MenuEntry.Separator,
        MenuEntry.Item(Strings.MenuSelectAll, CommandId.SelectAll),
    ];
}
