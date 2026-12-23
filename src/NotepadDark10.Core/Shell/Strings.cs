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
/// Every text the program shows, one member each. A member's comment gives the ID of the text in
/// the Strings table of <c>docs/notepad-reference.md</c>, or says where Notepad shows it when the
/// table does not hold it. Where Notepad's text names Notepad, the program's name stands in its
/// place (R-003). XAML and code-behind hold no text of their own.
/// </summary>
public static class Strings
{
    /// <summary>The program's name, wherever Notepad calls itself <c>Notepad</c> (R-003).</summary>
    public const string ProgramName = "Notepad Dark for Windows 10";

    /// <summary>String 4: the name of a text not saved yet.</summary>
    public const string Untitled = "Untitled";

    /// <summary>
    /// String 5, <c>%1%2 - Notepad</c>: the window's title. <c>{0}</c> is
    /// <see cref="ModifiedMark"/> or nothing, <c>{1}</c> the file's name.
    /// </summary>
    public const string TitleFormat = "{0}{1} - " + ProgramName;

    /// <summary>
    /// The <c>%1</c> of string 5 while the text has changes not saved; Notepad's code supplies it,
    /// not its string table.
    /// </summary>
    public const string ModifiedMark = "*";

    /// <summary>String 1. <c>{0}</c> is the file's path.</summary>
    public const string CannotOpenFormat = "Cannot open the {0} file.\n\nMake sure that there is a disk in the drive you specified.";

    /// <summary>String 2. <c>{0}</c> is the path as typed.</summary>
    public const string CreateNewFileFormat = "Cannot find the {0} file.\n\nDo you want to create a new file?";

    /// <summary>String 6. <c>{0}</c> is the text searched for.</summary>
    public const string CannotFindFormat = "Cannot find \"{0}\"";

    /// <summary>String 7.</summary>
    public const string NotEnoughMemory =
        "Not enough memory available to complete this operation. Quit one or more applications to increase available memory, then try again.";

    /// <summary>String 8. <c>{0}</c> is the file's path.</summary>
    public const string FileTooLargeFormat = "The {0} file is too large for " + ProgramName + ".\n\nUse another editor to edit the file.";

    /// <summary>String 13.</summary>
    public const string InvalidFileName = "Not a valid file name.";

    /// <summary>String 14. <c>{0}</c> is the file's path.</summary>
    public const string CannotCreateFormat = "Cannot create the {0} file.\n\nMake sure that the path and file name are correct.";

    /// <summary>String 15.</summary>
    public const string TooMuchTextToWrap = "Cannot carry out the Word Wrap command because there is too much text in the file.";

    /// <summary>String 20: the first file type of the Open and Save As dialogs.</summary>
    public const string FilterTextDocuments = "Text Documents (*.txt)";

    /// <summary>String 21, the second: Windows' dialogs add its pattern, and show <c>All Files  (*.*)</c>.</summary>
    public const string FilterAllFiles = "All Files ";

    /// <summary>String 22: the title of the Open dialog.</summary>
    public const string OpenTitle = "Open";

    /// <summary>String 23: the title of the Save As dialog.</summary>
    public const string SaveAsTitle = "Save As";

    /// <summary>String 26. <c>{0}</c> is the file's path.</summary>
    public const string NoPermissionFormat =
        "{0}\nYou do not have permission to open this file. See the owner of the file or an administrator to obtain permission.";

    /// <summary>String 27, its second line starting with a space as Notepad's. <c>{0}</c> is the file's path.</summary>
    public const string LosesUnicodeFormat =
        "{0}\n This file contains characters in Unicode format which will be lost if you save this file as an ANSI encoded text file. "
        + "To keep the Unicode information, click Cancel below and then select one of the Unicode options from the Encoding drop down list. "
        + "Do you want to continue?";

    /// <summary>String 30: the caption of <see cref="LineBeyondTheEnd"/>.</summary>
    public const string GoToLineCaption = ProgramName + " - Goto Line";

    /// <summary>String 31.</summary>
    public const string LineBeyondTheEnd = "The line number is beyond the total number of lines";

    /// <summary>String 3001: the save prompt. <c>{0}</c> is the file's full path or <see cref="Untitled"/>.</summary>
    public const string SavePromptFormat = "Do you want to save changes to {0}?";

    /// <summary>String 3002: the save prompt's first button.</summary>
    public const string ButtonSave = "&Save";

    /// <summary>String 3003: its second.</summary>
    public const string ButtonDontSave = "Do&n't Save";

    /// <summary>The button <c>OK</c> of Windows' message boxes.</summary>
    public const string ButtonOk = "OK";

    /// <summary>The button <c>Cancel</c> of Windows' message boxes and of the save prompt.</summary>
    public const string ButtonCancel = "Cancel";

    /// <summary>The button <c>Yes</c> of Windows' message boxes.</summary>
    public const string ButtonYes = "&Yes";

    /// <summary>The button <c>No</c> of Windows' message boxes.</summary>
    public const string ButtonNo = "&No";

    /// <summary>The name Save As offers for a new text, which its file type makes a pattern (R-025).</summary>
    public const string NewFileName = "*.txt";

    /// <summary>What a name without an extension gets, in Save As (R-025) and on the command line (R-023); Notepad's code supplies it.</summary>
    public const string TextExtension = ".txt";

    /// <summary>String 32: the encoding of the Windows ANSI code page.</summary>
    public const string EncodingAnsi = "ANSI";

    /// <summary>String 33: UTF-16, little-endian.</summary>
    public const string EncodingUtf16LE = "UTF-16 LE";

    /// <summary>String 34: UTF-16, big-endian.</summary>
    public const string EncodingUtf16BE = "UTF-16 BE";

    /// <summary>String 35: UTF-8 without a byte order mark.</summary>
    public const string EncodingUtf8 = "UTF-8";

    /// <summary>String 58: UTF-8 with a byte order mark.</summary>
    public const string EncodingUtf8Bom = "UTF-8 with BOM";

    /// <summary>String 57: the first item of Open's Encoding list, the encoding found from the file.</summary>
    public const string EncodingAutoDetect = "Auto-Detect";

    /// <summary>String 46: the label of the Encoding list in the Open and Save As dialogs.</summary>
    public const string EncodingLabel = "&Encoding:";

    /// <summary>
    /// The status bar's second part: a space, which Notepad's code puts before it, then string 37,
    /// <c> Ln %d, Col %d</c>. <c>{0}</c> is the line or <see cref="UnknownLine"/>, <c>{1}</c> the column.
    /// </summary>
    public const string StatusPositionFormat = "  Ln {0}, Col {1}";

    /// <summary>The line in the status bar while the scan has not counted it (R-053); Notepad has no such case.</summary>
    public const string UnknownLine = "?";

    /// <summary>String 56, <c> %d%%</c>: the zoom in the status bar. <c>{0}</c> is the percentage.</summary>
    public const string StatusZoomFormat = " {0}%";

    /// <summary>String 51: the line end CR LF in the status bar.</summary>
    public const string StatusLineEndingCrlf = " Windows (CRLF)";

    /// <summary>String 52: the line end LF in the status bar.</summary>
    public const string StatusLineEndingLf = " Unix (LF)";

    /// <summary>String 53: the line end CR in the status bar.</summary>
    public const string StatusLineEndingCr = " Macintosh (CR)";

    /// <summary>String 60, <c> %s</c>: the encoding in the status bar. <c>{0}</c> is its name.</summary>
    public const string StatusEncodingFormat = " {0}";

    /// <summary>The menu bar's <c>File</c> (Notepad's menu 1, "Menus" in <c>docs/notepad-reference.md</c>).</summary>
    public const string MenuFile = "&File";

    /// <summary>File, <c>New</c>: command 1.</summary>
    public const string MenuNew = "&New";

    /// <summary>File, <c>New Window</c>: command 8.</summary>
    public const string MenuNewWindow = "New &Window";

    /// <summary>File, <c>Open</c>: command 2.</summary>
    public const string MenuOpen = "&Open...";

    /// <summary>File, <c>Save</c>: command 3.</summary>
    public const string MenuSave = "&Save";

    /// <summary>File, <c>Save As</c>: command 4.</summary>
    public const string MenuSaveAs = "Save &As...";

    /// <summary>File, <c>Page Setup</c>: command 5.</summary>
    public const string MenuPageSetup = "Page Set&up...";

    /// <summary>File, <c>Print</c>: command 6.</summary>
    public const string MenuPrint = "&Print...";

    /// <summary>File, <c>Exit</c>: command 7.</summary>
    public const string MenuExit = "E&xit";

    /// <summary>The menu bar's <c>Edit</c>.</summary>
    public const string MenuEdit = "&Edit";

    /// <summary>Edit, <c>Undo</c>: command 16; also the context menu's first item (user32 menu 1).</summary>
    public const string MenuUndo = "&Undo";

    /// <summary>Edit, <c>Cut</c>: command 768; also the context menu's.</summary>
    public const string MenuCut = "Cu&t";

    /// <summary>Edit, <c>Copy</c>: command 769; also the context menu's.</summary>
    public const string MenuCopy = "&Copy";

    /// <summary>Edit, <c>Paste</c>: command 770; also the context menu's.</summary>
    public const string MenuPaste = "&Paste";

    /// <summary>Edit, <c>Delete</c>: command 771.</summary>
    public const string MenuDelete = "De&lete";

    /// <summary>The context menu's <c>Delete</c>, with another access key than Edit's (user32 menu 1).</summary>
    public const string ContextMenuDelete = "&Delete";

    /// <summary>Edit, <c>Search with Bing</c>: command 28.</summary>
    public const string MenuSearchWithBing = "&Search with Bing...";

    /// <summary>Edit, <c>Find</c>: command 21.</summary>
    public const string MenuFind = "&Find...";

    /// <summary>Edit, <c>Find Next</c>: command 22.</summary>
    public const string MenuFindNext = "Find &Next";

    /// <summary>Edit, <c>Find Previous</c>: command 29.</summary>
    public const string MenuFindPrevious = "Find Pre&vious";

    /// <summary>Edit, <c>Replace</c>: command 23.</summary>
    public const string MenuReplace = "&Replace...";

    /// <summary>Edit, <c>Go To</c>: command 24.</summary>
    public const string MenuGoTo = "&Go To...";

    /// <summary>Edit, <c>Select All</c>: command 25; also the context menu's.</summary>
    public const string MenuSelectAll = "Select &All";

    /// <summary>Edit, <c>Time/Date</c>: command 26.</summary>
    public const string MenuTimeDate = "Time/&Date";

    /// <summary>The menu bar's <c>Format</c>.</summary>
    public const string MenuFormat = "F&ormat";

    /// <summary>Format, <c>Word Wrap</c>: command 32.</summary>
    public const string MenuWordWrap = "&Word Wrap";

    /// <summary>Format, <c>Font</c>: command 33.</summary>
    public const string MenuFont = "&Font...";

    /// <summary>The menu bar's <c>View</c>.</summary>
    public const string MenuView = "&View";

    /// <summary>View, the submenu <c>Zoom</c>.</summary>
    public const string MenuZoom = "&Zoom";

    /// <summary>Zoom, <c>Zoom In</c>: command 34.</summary>
    public const string MenuZoomIn = "Zoom &In";

    /// <summary>Zoom, <c>Zoom Out</c>: command 35.</summary>
    public const string MenuZoomOut = "Zoom &Out";

    /// <summary>Zoom, <c>Restore Default Zoom</c>: command 36.</summary>
    public const string MenuRestoreDefaultZoom = "&Restore Default Zoom";

    /// <summary>View, <c>Status Bar</c>: command 27.</summary>
    public const string MenuStatusBar = "&Status Bar";

    /// <summary>The menu bar's <c>Help</c>.</summary>
    public const string MenuHelp = "&Help";

    /// <summary>Help, Notepad's <c>About Notepad</c> (command 65) with the program's name (R-003, R-009).</summary>
    public const string MenuAbout = "&About " + ProgramName;

    /// <summary>The shortcut shown beside New.</summary>
    public const string ShortcutNew = "Ctrl+N";

    /// <summary>The shortcut shown beside New Window.</summary>
    public const string ShortcutNewWindow = "Ctrl+Shift+N";

    /// <summary>The shortcut shown beside Open.</summary>
    public const string ShortcutOpen = "Ctrl+O";

    /// <summary>The shortcut shown beside Save.</summary>
    public const string ShortcutSave = "Ctrl+S";

    /// <summary>The shortcut shown beside Save As.</summary>
    public const string ShortcutSaveAs = "Ctrl+Shift+S";

    /// <summary>The shortcut shown beside Print.</summary>
    public const string ShortcutPrint = "Ctrl+P";

    /// <summary>The shortcut shown beside Undo.</summary>
    public const string ShortcutUndo = "Ctrl+Z";

    /// <summary>The shortcut shown beside Cut.</summary>
    public const string ShortcutCut = "Ctrl+X";

    /// <summary>The shortcut shown beside Copy.</summary>
    public const string ShortcutCopy = "Ctrl+C";

    /// <summary>The shortcut shown beside Paste.</summary>
    public const string ShortcutPaste = "Ctrl+V";

    /// <summary>The shortcut shown beside Delete, the text area's own key.</summary>
    public const string ShortcutDelete = "Del";

    /// <summary>The shortcut shown beside Search with Bing.</summary>
    public const string ShortcutSearchWithBing = "Ctrl+E";

    /// <summary>The shortcut shown beside Find.</summary>
    public const string ShortcutFind = "Ctrl+F";

    /// <summary>The shortcut shown beside Find Next.</summary>
    public const string ShortcutFindNext = "F3";

    /// <summary>The shortcut shown beside Find Previous.</summary>
    public const string ShortcutFindPrevious = "Shift+F3";

    /// <summary>The shortcut shown beside Replace.</summary>
    public const string ShortcutReplace = "Ctrl+H";

    /// <summary>The shortcut shown beside Go To.</summary>
    public const string ShortcutGoTo = "Ctrl+G";

    /// <summary>The shortcut shown beside Select All.</summary>
    public const string ShortcutSelectAll = "Ctrl+A";

    /// <summary>The shortcut shown beside Time/Date.</summary>
    public const string ShortcutTimeDate = "F5";

    /// <summary>The shortcut shown beside Zoom In.</summary>
    public const string ShortcutZoomIn = "Ctrl+Plus";

    /// <summary>The shortcut shown beside Zoom Out.</summary>
    public const string ShortcutZoomOut = "Ctrl+Minus";

    /// <summary>The shortcut shown beside Restore Default Zoom.</summary>
    public const string ShortcutRestoreDefaultZoom = "Ctrl+0";

    /// <summary>
    /// The name UI Automation gives the text area, as Windows' edit control gives Notepad's
    /// (<c>notepad-main-empty.json</c>); Narrator reads it.
    /// </summary>
    public const string TextAreaName = "Text Editor";

    /// <summary>The name UI Automation gives the status bar, as Windows gives Notepad's.</summary>
    public const string StatusBarName = "Status Bar";
}
