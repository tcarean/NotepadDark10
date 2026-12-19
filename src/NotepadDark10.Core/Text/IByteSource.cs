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

namespace NotepadDark10.Core.Text;

/// <summary>
/// Bytes that never change once read: a file's, as they were when it was opened, or the add
/// buffer's. A source that holds a file open is also <see cref="IDisposable"/>.
/// </summary>
public interface IByteSource
{
    /// <summary>The number of bytes, fixed for a file when it was opened.</summary>
    long Length { get; }

    /// <summary>Reads bytes; safe from any thread.</summary>
    /// <param name="offset">The first byte, from 0.</param>
    /// <param name="destination">Filled whole; <paramref name="offset"/> plus its length is at most <see cref="Length"/>.</param>
    /// <exception cref="IOException">The file could not be read.</exception>
    void Read(long offset, Span<byte> destination);
}
