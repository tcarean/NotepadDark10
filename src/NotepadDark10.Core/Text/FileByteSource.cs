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

    /// <summary>The path the file was opened by.</summary>
    private readonly string path;

    /// <summary>The open handle, which this source owns; a save puts another in its place for a while.</summary>
    private SafeFileHandle handle;

    /// <summary>Whether <see cref="handle"/> shares deletes; the file can then have lost its path to another one. The saving thread's alone.</summary>
    private bool sharesDeletes;

    /// <summary>The blocks kept, most recently read last; guarded by itself.</summary>
    private readonly List<(long Index, byte[] Bytes)> cache = [];

    /// <summary>Takes an open handle and the length the file had when it was opened.</summary>
    /// <param name="handle">A handle opened for reading; the source closes it when disposed.</param>
    /// <param name="length">The file's length when it was opened.</param>
    /// <param name="path">The path it was opened by.</param>
    public FileByteSource(SafeFileHandle handle, long length, string path)
    {
        this.handle = handle;
        this.path = path;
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

    /// <summary>
    /// Lets the file be replaced while its bytes stay readable: a handle that shares deletes
    /// takes the place of the one that does not. The two overlap, so the file is held throughout.
    /// Nothing changes when the handle shares them already, as after a save whose file could not be
    /// opened again: the path then names that file, not the one read here.
    /// </summary>
    /// <exception cref="IOException">The file could not be opened a second time.</exception>
    internal void AllowReplace()
    {
        if (!sharesDeletes)
        {
            TrySwap(FileShare.ReadWrite | FileShare.Delete);
        }
    }

    /// <summary>
    /// Holds the file against deletes again after a save that did not replace it. When the path
    /// cannot be opened or names another file by now, the source goes on as it is.
    /// </summary>
    internal void ForbidReplace()
    {
        try
        {
            TrySwap(FileShare.ReadWrite);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The text stays readable through the handle it has.
        }
    }

    /// <summary>
    /// Opens the path again and reads through that handle from then on, unless the path names
    /// another file than the one read. The old handle is closed once the reads under way are done.
    /// </summary>
    /// <param name="share">What the new handle shares.</param>
    private void TrySwap(FileShare share)
    {
        SafeFileHandle other = File.OpenHandle(path, FileMode.Open, FileAccess.Read, share);
        try
        {
            if (IsTheOneRead(other))
            {
                other = Interlocked.Exchange(ref handle, other);
                sharesDeletes = share.HasFlag(FileShare.Delete);
            }
        }
        finally
        {
            other.Dispose();
        }
    }

    /// <summary>Whether a handle is of the file read here, by its length and times.</summary>
    /// <param name="other">The handle.</param>
    /// <returns>True when they are the same.</returns>
    private bool IsTheOneRead(SafeFileHandle other) =>
        RandomAccess.GetLength(other) == RandomAccess.GetLength(handle)
        && File.GetLastWriteTimeUtc(other) == File.GetLastWriteTimeUtc(handle)
        && File.GetCreationTimeUtc(other) == File.GetCreationTimeUtc(handle);

    /// <summary>Whether the path names another file than the one read here, whose bytes other programs then no longer find there.</summary>
    /// <returns>True when it does; false also when the path cannot be opened.</returns>
    internal bool IsReplaced()
    {
        try
        {
            using SafeFileHandle other = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return !IsTheOneRead(other);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Drops the blocks kept, so that the next read goes to the file.</summary>
    internal void ForgetBlocks()
    {
        lock (cache)
        {
            cache.Clear();
        }
    }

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
            SafeFileHandle current = Volatile.Read(ref handle);
            int read;
            try
            {
                read = RandomAccess.Read(current, destination, offset);
            }
            catch (ObjectDisposedException) when (!ReferenceEquals(current, Volatile.Read(ref handle)))
            {
                // Swapped between the two lines above: read through the new one.
                continue;
            }

            if (read == 0)
            {
                throw new EndOfStreamException("The file was shortened while it was open.");
            }

            offset += read;
            destination = destination[read..];
        }
    }
}
