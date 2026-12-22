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
    private const uint RightDown = 8;
    private const uint RightUp = 16;
    private const uint NoZOrder = 4;
    private const uint WheelTurned = 0x0800;
    private const uint WheelTilted = 0x1000;
    private const uint RootWindow = 2;

    /// <summary>The window typed into.</summary>
    private readonly nint window;

    /// <summary>The same, as UI Automation sees it.</summary>
    private readonly AutomationElement element;

    /// <summary>Wraps a window that is in front.</summary>
    /// <param name="element">The window.</param>
    private DesktopInput(AutomationElement element)
    {
        this.element = element;
        window = element.Current.NativeWindowHandle;
    }

    /// <summary>The screen position of the first character's cell: the text area's corner, below the menu bar, and the left margin.</summary>
    public (int X, int Y) TextOrigin
    {
        get
        {
            System.Windows.Rect area = element.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document)).Current.BoundingRectangle;
            return ((int)area.X + 4, (int)area.Y);
        }
    }

    /// <summary>Brings a window to the front and waits until it is there.</summary>
    /// <param name="element">The window.</param>
    /// <returns>Its input.</returns>
    /// <exception cref="InvalidOperationException">Windows kept another window in front, as when the workstation is locked.</exception>
    public static DesktopInput To(AutomationElement element)
    {
        nint handle = element.Current.NativeWindowHandle;
        DesktopInput input = new(element);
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
        CheckOnTop(from);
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

    /// <summary>Clicks the right button, then puts the mouse back where it was.</summary>
    /// <param name="at">Where, on the screen.</param>
    public void RightClick((int X, int Y) at)
    {
        CheckOnTop(at);
        GetCursorPos(out Point before);
        SetCursorPos(at.X, at.Y);
        Send(Mouse(RightDown), Mouse(RightUp));
        Settle();
        SetCursorPos(before.X, before.Y);
    }

    /// <summary>Turns the wheel over a point with keys held, then puts the mouse back.</summary>
    /// <param name="at">Where, on the screen.</param>
    /// <param name="delta">The turn: a notch away from the user is 120.</param>
    /// <param name="held">The virtual keys held meanwhile.</param>
    public void Wheel((int X, int Y) at, int delta, params ushort[] held)
    {
        CheckOnTop(at);
        GetCursorPos(out Point before);
        SetCursorPos(at.X, at.Y);
        Input wheel = new() { Type = MouseInput, Data = new InputData { Mouse = new MouseData { Flags = WheelTurned, Wheel = unchecked((uint)delta) } } };

        // Held first and let go after, each taken in turn: WPF asks for the keys held when it
        // takes the turn, by which time keys sent with it would be up again.
        Send([.. held.Select(h => Key(h, 0, 0))]);
        Settle();
        try
        {
            Send(wheel);
            Settle();
        }
        finally
        {
            SendInput((uint)held.Length, [.. held.Reverse().Select(h => Key(h, 0, KeyUp))], Marshal.SizeOf<Input>());
            Settle();
            SetCursorPos(before.X, before.Y);
        }
    }

    /// <summary>Tilts the wheel over a point, then puts the mouse back.</summary>
    /// <param name="at">Where, on the screen.</param>
    /// <param name="delta">The tilt: a notch to the right is 120.</param>
    public void Tilt((int X, int Y) at, int delta)
    {
        CheckOnTop(at);
        GetCursorPos(out Point before);
        SetCursorPos(at.X, at.Y);
        try
        {
            // The window asks WPF whether the mouse is over the text, which it is once the move is taken.
            Settle();
            Send(new Input { Type = MouseInput, Data = new InputData { Mouse = new MouseData { Flags = WheelTilted, Wheel = unchecked((uint)delta) } } });
            Settle();
        }
        finally
        {
            SetCursorPos(before.X, before.Y);
        }
    }

    /// <summary>Moves and sizes the window, as a fixture of the reference measured Notepad's.</summary>
    /// <param name="x">Its left edge on the screen, invisible resize border included.</param>
    /// <param name="y">Its top edge.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    public void Place(int x, int y, int width, int height)
    {
        CheckInFront();
        SetWindowPos(window, 0, x, y, width, height, NoZOrder);
        Settle();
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

    /// <summary>Makes sure that a point of the screen shows the program's window, not another program's on top of it, before the mouse acts there.</summary>
    /// <param name="at">The point.</param>
    private void CheckOnTop((int X, int Y) at)
    {
        if (GetAncestor(WindowFromPoint(new Point { X = at.X, Y = at.Y }), RootWindow) != window)
        {
            throw new InvalidOperationException($"Another window covers the program's at {at.X},{at.Y}: nothing is clicked there.");
        }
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
    private static partial bool GetCursorPos(out Point point);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetCursorPos(int x, int y);

    [LibraryImport("user32.dll")]
    private static partial nint WindowFromPoint(Point point);

    [LibraryImport("user32.dll")]
    private static partial nint GetAncestor(nint window, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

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
