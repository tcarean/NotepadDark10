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

namespace NotepadDark10.App.Interop;

/// <summary>The functions of user32.dll the program calls.</summary>
internal static partial class User32
{
    /// <summary>INFINITE: what <see cref="GetCaretBlinkTime"/> gives when the caret does not blink.</summary>
    public const uint NoBlink = uint.MaxValue;

    /// <summary>WM_NCHITTEST: Windows asks what part of a window a point is on.</summary>
    public const int WmNcHitTest = 0x0084;

    /// <summary>HTBOTTOMRIGHT: the corner from which a window is sized down and right.</summary>
    public const int HtBottomRight = 17;

    /// <summary>Windows' <c>GetCaretBlinkTime</c>: how long the caret is shown, and then hidden.</summary>
    /// <returns>Milliseconds; 0 when it failed.</returns>
    [LibraryImport("user32.dll")]
    public static partial uint GetCaretBlinkTime();
}
