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

namespace NotepadDark10.Core.Editing;

/// <summary>The sizes past which an edit is refused.</summary>
public sealed record EditorLimits
{
    /// <summary>The limits of the requirements.</summary>
    public static readonly EditorLimits Default = new();

    /// <summary>The largest file the text may save to, its byte order mark included (R-052): 4 GiB.</summary>
    public long MaxFileBytes { get; init; } = 4L << 30;

    /// <summary>The most UTF-16 code units Cut and Copy put on the clipboard (R-054): 512 Mi.</summary>
    public long MaxClipboardUnits { get; init; } = 512L << 20;
}
