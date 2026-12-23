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

    /// <summary>WM_MOUSEHWHEEL: the wheel was tilted; the high word of wParam is the tilt, a notch to the right 120.</summary>
    public const int WmMouseHWheel = 0x020E;

    /// <summary>MB_OK, MB_ICONWARNING and MB_ICONINFORMATION: the sounds Windows plays for a message box without an icon and with each.</summary>
    public const uint SoundDefault = 0;
    public const uint SoundWarning = 0x30;
    public const uint SoundInformation = 0x40;

    /// <summary>GWL_EXSTYLE, and the extended style of a dialog's frame, WS_EX_DLGMODALFRAME.</summary>
    private const int ExtendedStyle = -20;
    private const nint DialogModalFrame = 0x0001;

    /// <summary>WM_SETICON.</summary>
    private const uint SetIcon = 0x0080;

    /// <summary>MONITOR_DEFAULTTONEAREST.</summary>
    private const uint NearestMonitor = 2;

    /// <summary>SWP_NOSIZE, SWP_NOZORDER and SWP_NOACTIVATE.</summary>
    private const uint MoveAlone = 0x0001 | 0x0004 | 0x0010;

    /// <summary>SPI_GETWHEELSCROLLCHARS: how many characters a notch of the wheel's tilt scrolls.</summary>
    private const uint SpiGetWheelScrollChars = 0x006C;

    /// <summary>How many characters Windows scrolls across a notch of the wheel's tilt, a setting of the mouse.</summary>
    /// <param name="chars">The characters; 0 when Windows did not answer.</param>
    /// <returns>Whether Windows answered.</returns>
    public static bool GetWheelScrollChars(out uint chars) => SystemParametersInfo(SpiGetWheelScrollChars, 0, out chars, 0);

    /// <summary>Gives a window the frame of a dialog, without an icon in its caption.</summary>
    /// <param name="window">The window.</param>
    public static void MakeDialogFrame(nint window)
    {
        SetWindowLongPtr(window, ExtendedStyle, GetWindowLongPtr(window, ExtendedStyle) | DialogModalFrame);
        SendMessage(window, SetIcon, 0, 0);
        SendMessage(window, SetIcon, 1, 0);
    }

    /// <summary>Moves a window to where it will be near the centre of a monitor, taskbar and all, once its client area has the size given.</summary>
    /// <param name="window">The window, its frame the one it will have.</param>
    /// <param name="shownOn">A window on that monitor.</param>
    /// <param name="client">The width and height its client area will have, in pixels.</param>
    /// <param name="offset">How far right of the exact centre and below it, in pixels.</param>
    public static void CentreOnMonitor(nint window, nint shownOn, (int Width, int Height) client, (int X, int Y) offset)
    {
        MonitorInfo monitor = new() { Size = Marshal.SizeOf<MonitorInfo>() };
        if (GetMonitorInfo(MonitorFromWindow(shownOn, NearestMonitor), ref monitor)
            && GetWindowRect(window, out Rectangle whole) && GetClientRect(window, out Rectangle inside))
        {
            int width = client.Width + (whole.Right - whole.Left) - inside.Right;
            int height = client.Height + (whole.Bottom - whole.Top) - inside.Bottom;
            Rectangle on = monitor.Whole;
            int x = on.Left + ((on.Right - on.Left - width) / 2) + offset.X;
            int y = on.Top + ((on.Bottom - on.Top - height) / 2) + offset.Y;
            SetWindowPos(window, 0, x, y, 0, 0, MoveAlone);
        }
    }

    /// <summary>Windows' <c>MessageBeep</c>: plays the sound of a message box, as the user has set it.</summary>
    /// <param name="type">Which, <see cref="SoundWarning"/> for one.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool MessageBeep(uint type);

    /// <summary>Windows' <c>SetActiveWindow</c>: makes a window the program's active one, in front only when the program is.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The one active before.</returns>
    [LibraryImport("user32.dll")]
    public static partial nint SetActiveWindow(nint window);

    /// <summary>Windows' <c>DestroyIcon</c>.</summary>
    /// <param name="icon">An icon made for the caller.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(nint icon);

    /// <summary>Windows' <c>GetCaretBlinkTime</c>: how long the caret is shown, and then hidden.</summary>
    /// <returns>Milliseconds; 0 when it failed.</returns>
    [LibraryImport("user32.dll")]
    public static partial uint GetCaretBlinkTime();

    /// <summary>Windows' <c>SystemParametersInfoW</c>, for a setting that is a whole number.</summary>
    /// <param name="action">The setting to read, an <c>SPI_GET</c> value.</param>
    /// <param name="parameter">What the setting asks for beside it; 0 for the settings read here.</param>
    /// <param name="value">The setting.</param>
    /// <param name="change">For a setting written, whether to save it; 0 for a read.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SystemParametersInfo(uint action, uint parameter, out uint value, uint change);

    /// <summary>Windows' <c>GetWindowLongPtrW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">What to read, <see cref="ExtendedStyle"/> for one.</param>
    /// <returns>Its value.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint window, int index);

    /// <summary>Windows' <c>SetWindowLongPtrW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">What to write.</param>
    /// <param name="value">Its new value.</param>
    /// <returns>The value before.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint window, int index, nint value);

    /// <summary>Windows' <c>SendMessageW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wParam">Its first parameter.</param>
    /// <param name="lParam">Its second.</param>
    /// <returns>The answer.</returns>
    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessage(nint window, uint message, nint wParam, nint lParam);

    /// <summary>Windows' <c>MonitorFromWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="otherwise">What to give for a window on no monitor.</param>
    /// <returns>The monitor.</returns>
    [LibraryImport("user32.dll")]
    private static partial nint MonitorFromWindow(nint window, uint otherwise);

    /// <summary>Windows' <c>GetMonitorInfoW</c>.</summary>
    /// <param name="monitor">The monitor.</param>
    /// <param name="info">Where it is; its size set by the caller.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    /// <summary>Windows' <c>GetWindowRect</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rectangle">Where it is on the screen, its invisible border included.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Rectangle rectangle);

    /// <summary>Windows' <c>GetClientRect</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rectangle">Its client area, from 0,0.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetClientRect(nint window, out Rectangle rectangle);

    /// <summary>Windows' <c>SetWindowPos</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="after">The window it goes behind; unused with <see cref="MoveAlone"/>.</param>
    /// <param name="x">Its left edge.</param>
    /// <param name="y">Its top edge.</param>
    /// <param name="width">Its width; unused with <see cref="MoveAlone"/>.</param>
    /// <param name="height">Its height; unused with it too.</param>
    /// <param name="flags">What to leave as it is.</param>
    /// <returns>Whether it worked.</returns>
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    /// <summary>Windows' <c>RECT</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>Windows' <c>MONITORINFO</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rectangle Whole;
        public Rectangle WithoutTaskbar;
        public uint Flags;
    }
}
