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

/// <summary>The functions of shell32.dll the program calls.</summary>
internal static partial class Shell32
{
    /// <summary>SIID_WARNING: the icon of a warning.</summary>
    public const int StockWarning = 78;

    /// <summary>SIID_INFO: the icon of an information.</summary>
    public const int StockInformation = 79;

    /// <summary>SHGSI_ICON, with the large size, which is 0.</summary>
    private const uint LargeIcon = 0x0100;

    /// <summary>SHARD_PATHW: a recent file given by its path.</summary>
    private const uint PathInUtf16 = 3;

    /// <summary>
    /// An icon of Windows' own as its message boxes show it, 32 x 32 px at 100 %. <c>LoadIcon</c>
    /// gives an older drawing of the same.
    /// </summary>
    /// <param name="which"><see cref="StockWarning"/> or <see cref="StockInformation"/>.</param>
    /// <returns>The icon, which the caller destroys; 0 when Windows gives none.</returns>
    public static nint GetStockIcon(int which)
    {
        StockIconInfo info = new() { Size = (uint)Marshal.SizeOf<StockIconInfo>() };
        return SHGetStockIconInfo(which, LargeIcon, ref info) == 0 ? info.Icon : 0;
    }

    /// <summary>Adds a file to Windows' recent files, which leaves it out when the user has turned them off.</summary>
    /// <param name="path">The file's full path.</param>
    public static void AddToRecentFiles(string path) => SHAddToRecentDocs(PathInUtf16, path);

    /// <summary>Windows' <c>SHAddToRecentDocs</c>.</summary>
    /// <param name="form">What <paramref name="file"/> is, as <see cref="PathInUtf16"/>.</param>
    /// <param name="file">The file.</param>
    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial void SHAddToRecentDocs(uint form, string file);

    /// <summary>Windows' <c>SHGetStockIconInfo</c>.</summary>
    /// <param name="which">The icon.</param>
    /// <param name="flags">What to give, and its size.</param>
    /// <param name="info">What was given; its size set by the caller.</param>
    /// <returns>0 when it worked.</returns>
    [LibraryImport("shell32.dll")]
    private static partial int SHGetStockIconInfo(int which, uint flags, ref StockIconInfo info);

    /// <summary>Windows' <c>SHSTOCKICONINFO</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct StockIconInfo
    {
        public uint Size;
        public nint Icon;
        public int SystemImage;
        public int Index;
        public fixed char Path[260];
    }
}
