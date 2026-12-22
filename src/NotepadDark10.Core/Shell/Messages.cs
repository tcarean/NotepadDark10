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
using System.Runtime.InteropServices;
using System.Text;

namespace NotepadDark10.Core.Shell;

/// <summary>
/// The messages Notepad shows, one factory each, with the caption, icon and buttons measured
/// (<c>docs/notepad-reference.md</c>, "Message boxes"). Strings 1, 13, 14 and 15 were never seen in
/// Notepad: theirs are taken as those of its other errors, a warning with <c>OK</c>.
/// </summary>
public static class Messages
{
    /// <summary>The buttons of a message that only tells.</summary>
    private static readonly MessageButton[] Ok = [MessageButton.Ok];

    /// <summary>The formats that take a path or a text, parsed once.</summary>
    private static readonly CompositeFormat CannotOpenFormat = CompositeFormat.Parse(Strings.CannotOpenFormat);
    private static readonly CompositeFormat CreateNewFileFormat = CompositeFormat.Parse(Strings.CreateNewFileFormat);
    private static readonly CompositeFormat CannotFindFormat = CompositeFormat.Parse(Strings.CannotFindFormat);
    private static readonly CompositeFormat FileTooLargeFormat = CompositeFormat.Parse(Strings.FileTooLargeFormat);
    private static readonly CompositeFormat CannotCreateFormat = CompositeFormat.Parse(Strings.CannotCreateFormat);
    private static readonly CompositeFormat NoPermissionFormat = CompositeFormat.Parse(Strings.NoPermissionFormat);
    private static readonly CompositeFormat LosesUnicodeFormat = CompositeFormat.Parse(Strings.LosesUnicodeFormat);

    /// <summary>String 1: a file that does not open for no reason Windows gives.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The message.</returns>
    public static Message CannotOpen(string path) => Warning(With(CannotOpenFormat, path));

    /// <summary>String 2: a path on the command line that does not exist (R-023); Yes makes the file.</summary>
    /// <param name="path">The path as typed.</param>
    /// <returns>The message.</returns>
    public static Message CreateNewFile(string path) =>
        Warning(With(CreateNewFileFormat, path)) with { Buttons = [MessageButton.Yes, MessageButton.No, MessageButton.Cancel] };

    /// <summary>String 6: a search that found nothing (R-035).</summary>
    /// <param name="text">The text searched for.</param>
    /// <returns>The message.</returns>
    public static Message CannotFind(string text) =>
        new(Strings.ProgramName, With(CannotFindFormat, text), MessageIcon.Information, Ok);

    /// <summary>String 7: an edit, a copy or a save over a limit (R-052, R-054), or memory that ran out.</summary>
    /// <returns>The message.</returns>
    public static Message NotEnoughMemory() => Warning(Strings.NotEnoughMemory);

    /// <summary>String 8: a file over the largest that opens (R-052).</summary>
    /// <param name="path">The file.</param>
    /// <returns>The message.</returns>
    public static Message FileTooLarge(string path) => Warning(With(FileTooLargeFormat, path));

    /// <summary>String 13.</summary>
    /// <returns>The message.</returns>
    public static Message InvalidFileName() => Warning(Strings.InvalidFileName);

    /// <summary>String 14: a file that is not saved for no reason Windows gives.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The message.</returns>
    public static Message CannotCreate(string path) => Warning(With(CannotCreateFormat, path));

    /// <summary>String 15: Word Wrap on a text over its limit (R-057).</summary>
    /// <returns>The message.</returns>
    public static Message TooMuchTextToWrap() => Warning(Strings.TooMuchTextToWrap);

    /// <summary>String 26: a file Windows denies access to, on opening it and on saving over it (R-030).</summary>
    /// <param name="path">The file.</param>
    /// <returns>The message.</returns>
    public static Message NoPermission(string path) => Warning(With(NoPermissionFormat, path));

    /// <summary>String 27: a text saved in ANSI that ANSI cannot hold (R-025); OK saves it all the same.</summary>
    /// <param name="path">The file it is saved as.</param>
    /// <returns>The message.</returns>
    public static Message LosesUnicode(string path) =>
        Warning(With(LosesUnicodeFormat, path)) with { Buttons = [MessageButton.Ok, MessageButton.Cancel] };

    /// <summary>String 31, captioned with string 30: a line number past the last line (R-038).</summary>
    /// <returns>The message.</returns>
    public static Message LineBeyondTheEnd() => new(Strings.GoToLineCaption, Strings.LineBeyondTheEnd, MessageIcon.None, Ok);

    /// <summary>Windows' own text for an error, without the file's name, as Notepad shows most file errors (R-030).</summary>
    /// <param name="win32Error">Windows' error code; 0 when there is none.</param>
    /// <param name="otherwise">What to show when there is no code, whose text would say that all went well.</param>
    /// <returns>The message.</returns>
    public static Message WindowsError(int win32Error, Message otherwise) =>
        win32Error == 0 ? otherwise : Warning(Marshal.GetPInvokeErrorMessage(win32Error));

    /// <summary>A warning with <c>OK</c>, captioned with the program's name.</summary>
    /// <param name="text">Its text.</param>
    /// <returns>The message.</returns>
    private static Message Warning(string text) => new(Strings.ProgramName, text, MessageIcon.Warning, Ok);

    /// <summary>A text with a path or a searched text put in.</summary>
    /// <param name="format">The text, <c>{0}</c> where it goes.</param>
    /// <param name="value">What goes there.</param>
    /// <returns>The whole text.</returns>
    private static string With(CompositeFormat format, string value) => string.Format(CultureInfo.InvariantCulture, format, value);
}
