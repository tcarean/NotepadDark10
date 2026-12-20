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

/// <summary>The functions of gdi32.dll the program calls.</summary>
internal static partial class Gdi32
{
    /// <summary>FW_NORMAL: the weight of regular text.</summary>
    public const int NormalWeight = 400;

    /// <summary>DEFAULT_CHARSET: the character set of the user's locale.</summary>
    public const uint DefaultCharSet = 1;

    /// <summary>Windows' <c>CreateFontW</c>.</summary>
    /// <param name="height">The font's size in pixels, negative for the size of its characters without the space above them.</param>
    /// <param name="width">0 for the font's own.</param>
    /// <param name="escapement">0.</param>
    /// <param name="orientation">0.</param>
    /// <param name="weight">As <see cref="NormalWeight"/>.</param>
    /// <param name="italic">1 for italic.</param>
    /// <param name="underline">0.</param>
    /// <param name="strikeOut">0.</param>
    /// <param name="charSet">As <see cref="DefaultCharSet"/>.</param>
    /// <param name="outPrecision">0 for the default.</param>
    /// <param name="clipPrecision">0 for the default.</param>
    /// <param name="quality">0 for the default.</param>
    /// <param name="pitchAndFamily">0 for any.</param>
    /// <param name="faceName">The font's family.</param>
    /// <returns>The font, to delete with <see cref="DeleteObject"/>; 0 when it failed.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "CreateFontW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint CreateFont(
        int height, int width, int escapement, int orientation, int weight, uint italic, uint underline, uint strikeOut,
        uint charSet, uint outPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string faceName);

    /// <summary>Windows' <c>CreateCompatibleDC</c>: a device context in memory.</summary>
    /// <param name="dc">The one it is like; 0 for the screen's.</param>
    /// <returns>The device context, to delete with <see cref="DeleteDC"/>; 0 when it failed.</returns>
    [LibraryImport("gdi32.dll")]
    public static partial nint CreateCompatibleDC(nint dc);

    /// <summary>Windows' <c>SelectObject</c>.</summary>
    /// <param name="dc">The device context.</param>
    /// <param name="item">The font to use in it.</param>
    /// <returns>The object it replaces.</returns>
    [LibraryImport("gdi32.dll")]
    public static partial nint SelectObject(nint dc, nint item);

    /// <summary>Windows' <c>DeleteObject</c>.</summary>
    /// <param name="item">The font, selected in no device context.</param>
    /// <returns>Whether it was deleted.</returns>
    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeleteObject(nint item);

    /// <summary>Windows' <c>DeleteDC</c>.</summary>
    /// <param name="dc">The device context.</param>
    /// <returns>Whether it was deleted.</returns>
    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeleteDC(nint dc);

    /// <summary>Windows' <c>GetTextMetricsW</c>: the sizes of the font selected.</summary>
    /// <param name="dc">The device context.</param>
    /// <param name="metrics">The sizes, in pixels.</param>
    /// <returns>Whether it gave them.</returns>
    [LibraryImport("gdi32.dll", EntryPoint = "GetTextMetricsW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetTextMetrics(nint dc, out TextMetrics metrics);

    /// <summary>Windows' <c>TEXTMETRICW</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TextMetrics
    {
        /// <summary>The height of a line of text.</summary>
        public int Height;

        /// <summary>What of it is above the baseline.</summary>
        public int Ascent;

        /// <summary>What of it is below the baseline.</summary>
        public int Descent;

        /// <summary>What of the ascent is for accents.</summary>
        public int InternalLeading;

        /// <summary>The space the font asks for between two lines, which Notepad does not add.</summary>
        public int ExternalLeading;

        /// <summary>The width of <c>x</c>.</summary>
        public int AverageCharWidth;

        /// <summary>The width of the widest character.</summary>
        public int MaxCharWidth;

        /// <summary>The weight.</summary>
        public int Weight;

        /// <summary>What a made-up bold or italic adds.</summary>
        public int Overhang;

        /// <summary>The horizontal resolution the font was made for.</summary>
        public int DigitizedAspectX;

        /// <summary>The vertical one.</summary>
        public int DigitizedAspectY;

        /// <summary>The font's first character.</summary>
        public ushort FirstChar;

        /// <summary>Its last character.</summary>
        public ushort LastChar;

        /// <summary>The character shown for one it lacks.</summary>
        public ushort DefaultChar;

        /// <summary>The character that parts words.</summary>
        public ushort BreakChar;

        /// <summary>Not 0 for italic.</summary>
        public byte Italic;

        /// <summary>Not 0 for underlined.</summary>
        public byte Underlined;

        /// <summary>Not 0 for struck out.</summary>
        public byte StruckOut;

        /// <summary>The pitch, the technology and the family.</summary>
        public byte PitchAndFamily;

        /// <summary>The character set.</summary>
        public byte CharSet;
    }
}
