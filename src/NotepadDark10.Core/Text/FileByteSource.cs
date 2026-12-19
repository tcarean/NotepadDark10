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

using Microsoft.Win32.SafeHandles;

namespace NotepadDark10.Core.Text;

/// <summary>
/// A file larger than 256 MiB, read through its open handle while it shows (R-059). Its length
/// is fixed when it is opened: what another program appends later is not seen. A few blocks of
/// 64 KiB are kept for the short reads of the UI thread; a read longer than a block goes past
/// them.
/// </summary>
public sealed class FileByteSource : IByteSource, IDisposable
{
    /// <summary>The size of a cached block.</summary>
    private const int BlockSize = 64 * 1024;

    /// <summary>How many blocks are kept.</summary>
    private const int CachedBlocks = 8;

    /// <summary>The open handle, which this source owns.</summary>
    private readonly SafeFileHandle handle;

    /// <summary>The blocks kept, most recently read last; guarded by itself.</summary>
    private readonly List<(long Index, byte[] Bytes)> cache = [];

    /// <summary>Takes an open handle and the length the file had when it was opened.</summary>
    /// <param name="handle">A handle opened for reading; the source closes it when disposed.</param>
    /// <param name="length">The file's length when it was opened.</param>
    public FileByteSource(SafeFileHandle handle, long length)
    {
        this.handle = handle;
        Length = length;
    }

    /// <inheritdoc/>
    public long Length { get; }

    /// <inheritdoc/>
    public void Read(long offset, Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset + destination.Length, Length);
        long block = offset / BlockSize;
        if (destination.Length <= BlockSize && (offset + destination.Length - 1) / BlockSize == block && destination.Length > 0)
        {
            byte[] bytes = Block(block);
            bytes.AsSpan((int)(offset - (block * BlockSize)), destination.Length).CopyTo(destination);
            return;
        }

        ReadExactly(offset, destination);
    }

    /// <summary>Closes the handle: from then on another program may delete or rename the file.</summary>
    public void Dispose() => handle.Dispose();

    /// <summary>A cached block, read first when it is not kept.</summary>
    /// <param name="index">The block's number from the file's start.</param>
    /// <returns>The block's bytes, shorter at the file's end.</returns>
    private byte[] Block(long index)
    {
        lock (cache)
        {
            int at = cache.FindIndex(b => b.Index == index);
            if (at >= 0)
            {
                (long Index, byte[] Bytes) hit = cache[at];
                cache.RemoveAt(at);
                cache.Add(hit);
                return hit.Bytes;
            }
        }

        byte[] bytes = new byte[(int)Math.Min(BlockSize, Length - (index * BlockSize))];
        ReadExactly(index * BlockSize, bytes);
        lock (cache)
        {
            if (cache.Count == CachedBlocks)
            {
                cache.RemoveAt(0);
            }

            cache.Add((index, bytes));
        }

        return bytes;
    }

    /// <summary>Reads until the destination is full.</summary>
    /// <param name="offset">The first byte.</param>
    /// <param name="destination">Where the bytes go.</param>
    /// <exception cref="EndOfStreamException">The file ended first: it was cut short by another program.</exception>
    private void ReadExactly(long offset, Span<byte> destination)
    {
        while (!destination.IsEmpty)
        {
            int read = RandomAccess.Read(handle, destination, offset);
            if (read == 0)
            {
                throw new EndOfStreamException("The file was shortened while it was open.");
            }

            offset += read;
            destination = destination[read..];
        }
    }
}
