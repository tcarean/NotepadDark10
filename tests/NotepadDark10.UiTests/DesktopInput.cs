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
using System.Windows.Automation;

namespace NotepadDark10.UiTests;

/// <summary>
/// The keyboard and the mouse of the desktop (<c>SendInput</c>), sent to one window of a
/// <c>Category=Desktop</c> test. Before each input it makes sure the window is the one in front, so
/// that nothing is typed into another program.
/// </summary>
internal sealed partial class DesktopInput
{
    private const uint MouseInput = 0;
    private const uint KeyboardInput = 1;
    private const uint ExtendedKey = 1;
    private const uint KeyUp = 2;
    private const uint UnicodeKey = 4;
    private const uint LeftDown = 2;
    private const uint LeftUp = 4;

    /// <summary>The window typed into.</summary>
    private readonly nint window;

    /// <summary>Wraps a window that is in front.</summary>
    /// <param name="window">Its handle.</param>
    private DesktopInput(nint window) => this.window = window;

    /// <summary>The screen position of the first character's cell: the client area's corner and the left margin.</summary>
    public (int X, int Y) TextOrigin
    {
        get
        {
            Point corner = default;
            ClientToScreen(window, ref corner);
            return (corner.X + 4, corner.Y);
        }
    }

    /// <summary>Brings a window to the front and waits until it is there.</summary>
    /// <param name="element">The window.</param>
    /// <returns>Its input.</returns>
    /// <exception cref="InvalidOperationException">Windows kept another window in front, as when the workstation is locked.</exception>
    public static DesktopInput To(AutomationElement element)
    {
        nint handle = element.Current.NativeWindowHandle;
        DesktopInput input = new(handle);
        for (int i = 0; i < 50 && GetForegroundWindow() != handle; i++)
        {
            SetForegroundWindow(handle);
            Thread.Sleep(100);
        }

        input.CheckInFront();
        input.Settle();
        return input;
    }

    /// <summary>Types characters, whatever the keyboard layout.</summary>
    /// <param name="text">The characters.</param>
    public void Type(string text)
    {
        foreach (char c in text)
        {
            Send(Key(0, c, UnicodeKey), Key(0, c, UnicodeKey | KeyUp));
        }
    }

    /// <summary>Presses a key with others held.</summary>
    /// <param name="key">Its virtual key.</param>
    /// <param name="held">The virtual keys held meanwhile.</param>
    public void Press(ushort key, params ushort[] held) => Send(
    [
        .. held.Select(h => Key(h, 0, 0)), Key(key, 0, 0), Key(key, 0, KeyUp), .. held.Reverse().Select(h => Key(h, 0, KeyUp)),
    ]);

    /// <summary>Drags with the left button.</summary>
    /// <param name="from">Where it is pressed, on the screen.</param>
    /// <param name="to">Where it is released.</param>
    public void Drag((int X, int Y) from, (int X, int Y) to)
    {
        GetCursorPos(out Point before);
        SetCursorPos(from.X, from.Y);
        Send(Mouse(LeftDown));
        try
        {
            SetCursorPos(to.X, to.Y);
            Settle();
        }
        finally
        {
            // Let go wherever the window is by now: a button held down would stay so.
            SendInput(1, [Mouse(LeftUp)], Marshal.SizeOf<Input>());
            SetCursorPos(before.X, before.Y);
        }
    }

    /// <summary>Waits until the window has taken what was sent.</summary>
    public void Settle()
    {
        Thread.Sleep(100);
        SendMessageTimeout(window, 0, 0, 0, 0, 5000, out _);
        Thread.Sleep(100);
    }

    private static Input Key(ushort key, ushort character, uint flags)
    {
        // Page Up to Down, Insert and Delete: without the flag they are the numeric keypad's keys,
        // for which Windows lets go of Shift.
        uint extended = key is (>= 0x21 and <= 0x28) or 0x2D or 0x2E ? ExtendedKey : 0;
        return new() { Type = KeyboardInput, Data = new InputData { Keyboard = new KeyboardData { Key = key, Scan = character, Flags = flags | extended } } };
    }

    private static Input Mouse(uint flags) =>
        new() { Type = MouseInput, Data = new InputData { Mouse = new MouseData { Flags = flags } } };

    private void Send(params Input[] inputs)
    {
        CheckInFront();
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) != inputs.Length)
        {
            throw new InvalidOperationException("Windows did not take the input.");
        }

        Thread.Sleep(20);
    }

    private void CheckInFront()
    {
        if (GetForegroundWindow() != window)
        {
            throw new InvalidOperationException("The program's window is not in front: nothing is typed.");
        }
    }

    [LibraryImport("user32.dll")]
    private static partial uint SendInput(uint count, [In] Input[] inputs, int size);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ClientToScreen(nint window, ref Point point);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out Point point);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetCursorPos(int x, int y);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageTimeoutW")]
    private static partial nint SendMessageTimeout(nint window, uint message, nint w, nint l, uint flags, uint milliseconds, out nint result);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)]
        public MouseData Mouse;

        [FieldOffset(0)]
        public KeyboardData Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseData
    {
        public int X;
        public int Y;
        public uint Wheel;
        public uint Flags;
        public uint Time;
        public nint Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardData
    {
        public ushort Key;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public nint Extra;
    }
}
