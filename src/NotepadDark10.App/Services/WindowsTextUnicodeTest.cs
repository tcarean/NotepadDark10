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

using NotepadDark10.App.Interop;
using NotepadDark10.Core.Text;

namespace NotepadDark10.App.Services;

/// <summary>Core's <see cref="ITextUnicodeTest"/>, answered by Windows' own <c>IsTextUnicode</c>, as Notepad asks it (ADR 0046).</summary>
internal sealed class WindowsTextUnicodeTest : ITextUnicodeTest
{
    /// <inheritdoc/>
    public unsafe bool IsTextUnicode(ReadOnlySpan<byte> bytes, out int flags)
    {
        flags = Advapi32.AllTests;
        fixed (byte* buffer = bytes)
        {
            return Advapi32.IsTextUnicode(buffer, bytes.Length, ref flags);
        }
    }
}
