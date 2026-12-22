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

/// <summary>The keys held with another, as an accelerator asks for them.</summary>
[Flags]
public enum KeyModifiers
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>Ctrl.</summary>
    Control = 1,

    /// <summary>Shift.</summary>
    Shift = 2,

    /// <summary>Alt.</summary>
    Alt = 4,
}

/// <summary>The Windows virtual keys of the accelerators: a key's place, not the character a keyboard layout gives it (R-010).</summary>
public static class VirtualKeys
{
    /// <summary>Backspace.</summary>
    public const int Back = 0x08;

    /// <summary>Insert.</summary>
    public const int Insert = 0x2D;

    /// <summary>The key 0 of the main keyboard; the letters are <c>'A'</c> to <c>'Z'</c>.</summary>
    public const int D0 = 0x30;

    /// <summary>The numeric keypad's 0.</summary>
    public const int NumPad0 = 0x60;

    /// <summary>The numeric keypad's +.</summary>
    public const int Add = 0x6B;

    /// <summary>The numeric keypad's -.</summary>
    public const int Subtract = 0x6D;

    /// <summary>F1.</summary>
    public const int F1 = 0x70;

    /// <summary>F3.</summary>
    public const int F3 = 0x72;

    /// <summary>F5.</summary>
    public const int F5 = 0x74;

    /// <summary>The + key of the main keyboard, whatever its layout puts on it (<c>=</c> on a US keyboard).</summary>
    public const int OemPlus = 0xBB;

    /// <summary>The - key of the main keyboard.</summary>
    public const int OemMinus = 0xBD;
}

/// <summary>One accelerator: a key with the keys held, and its command.</summary>
/// <param name="VirtualKey">The key's virtual key.</param>
/// <param name="Modifiers">Exactly the keys held with it.</param>
/// <param name="Command">What it does.</param>
public readonly record struct Accelerator(int VirtualKey, KeyModifiers Modifiers, CommandId Command);

/// <summary>
/// Notepad's accelerator tables (<c>docs/notepad-reference.md</c>, "Accelerators") without F1
/// (R-009), by virtual key so that the keyboard layout does not matter (R-010).
/// </summary>
public static class Accelerators
{
    /// <summary>Every accelerator.</summary>
    public static IReadOnlyList<Accelerator> All { get; } =
    [
        new('N', KeyModifiers.Control, CommandId.New),
        new('N', KeyModifiers.Control | KeyModifiers.Shift, CommandId.NewWindow),
        new('O', KeyModifiers.Control, CommandId.Open),
        new('S', KeyModifiers.Control, CommandId.Save),
        new('S', KeyModifiers.Control | KeyModifiers.Shift, CommandId.SaveAs),
        new('P', KeyModifiers.Control, CommandId.Print),
        new('W', KeyModifiers.Control, CommandId.Exit),
        new(VirtualKeys.F3, KeyModifiers.None, CommandId.FindNext),
        new(VirtualKeys.F3, KeyModifiers.Shift, CommandId.FindPrevious),
        new('F', KeyModifiers.Control, CommandId.Find),
        new('H', KeyModifiers.Control, CommandId.Replace),
        new('G', KeyModifiers.Control, CommandId.GoTo),
        new('E', KeyModifiers.Control, CommandId.SearchWithBing),
        new(VirtualKeys.OemPlus, KeyModifiers.Control, CommandId.ZoomIn),
        new(VirtualKeys.Add, KeyModifiers.Control, CommandId.ZoomIn),
        new(VirtualKeys.OemMinus, KeyModifiers.Control, CommandId.ZoomOut),
        new(VirtualKeys.Subtract, KeyModifiers.Control, CommandId.ZoomOut),
        new(VirtualKeys.D0, KeyModifiers.Control, CommandId.RestoreDefaultZoom),
        new(VirtualKeys.NumPad0, KeyModifiers.Control, CommandId.RestoreDefaultZoom),
        new('Z', KeyModifiers.Control, CommandId.Undo),
        new(VirtualKeys.Back, KeyModifiers.Alt, CommandId.Undo),
        new('X', KeyModifiers.Control, CommandId.Cut),
        new('C', KeyModifiers.Control, CommandId.Copy),
        new(VirtualKeys.Insert, KeyModifiers.Control, CommandId.Copy),
        new('V', KeyModifiers.Control, CommandId.Paste),
        new('A', KeyModifiers.Control, CommandId.SelectAll),
        new(VirtualKeys.F5, KeyModifiers.None, CommandId.TimeDate),
    ];

    /// <summary>The command of a key, as Windows' accelerators match it: the same key with exactly the same keys held.</summary>
    /// <param name="virtualKey">The key's virtual key.</param>
    /// <param name="modifiers">The keys held with it.</param>
    /// <returns>The command; null when the key is no accelerator.</returns>
    public static CommandId? Find(int virtualKey, KeyModifiers modifiers)
    {
        foreach (Accelerator accelerator in All)
        {
            if (accelerator.VirtualKey == virtualKey && accelerator.Modifiers == modifiers)
            {
                return accelerator.Command;
            }
        }

        return null;
    }
}
