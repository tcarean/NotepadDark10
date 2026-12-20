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

/// <summary>Why a file did not open.</summary>
public enum OpenError
{
    /// <summary>It opened.</summary>
    None,

    /// <summary>The file or its folder does not exist.</summary>
    NotFound,

    /// <summary>The user may not read it: string 26 (R-030).</summary>
    AccessDenied,

    /// <summary>Another program holds it so that it cannot be read: Windows' text for the error (R-030).</summary>
    InUse,

    /// <summary>It holds more than 4,294,967,296 bytes: string 8 (R-052).</summary>
    TooLarge,

    /// <summary>Anything else; <see cref="OpenResult.Win32Error"/> and <see cref="OpenResult.Message"/> say what.</summary>
    Failed,
}

/// <summary>What <see cref="FileOpener.Open"/> needs besides the path.</summary>
/// <param name="AnsiCodePage">The Windows ANSI code page, which the App reads with <c>GetACP</c>.</param>
/// <param name="TextUnicodeTest">Windows' <c>IsTextUnicode</c>, which the App gives (ADR 0046).</param>
public sealed record FileOpenOptions(int AnsiCodePage, ITextUnicodeTest TextUnicodeTest)
{
    /// <summary>A file of up to this many bytes is read whole and released (R-059): 256 MiB.</summary>
    public long ReadWholeLimit { get; init; } = 256L << 20;

    /// <summary>A larger file's encoding is decided on its first this many bytes (R-028): 64 MiB.</summary>
    public int ExamineLimit { get; init; } = 64 << 20;

    /// <summary>The largest file that opens (R-052): 4 GiB.</summary>
    public long MaxLength { get; init; } = 4L << 30;

    /// <summary>A file under this many bytes is counted before Open returns: 4 MiB.</summary>
    public long SynchronousScanLimit { get; init; } = 4L << 20;
}

/// <summary>A document, or why there is none.</summary>
/// <param name="Document">The opened text; null when it did not open.</param>
/// <param name="Error">Why it did not open; <see cref="OpenError.None"/> when it did.</param>
/// <param name="Win32Error">Windows' error code, for the text Windows gives it; 0 when there is none.</param>
/// <param name="Message">The framework's message, for a log; never shown, since it may name the path.</param>
public sealed record OpenResult(TextDocument? Document, OpenError Error, int Win32Error, string? Message);

/// <summary>Opens a file as a <see cref="TextDocument"/> (R-028, R-030, R-052, R-059).</summary>
public static class FileOpener
{
    /// <summary>
    /// Opens a file: decides its encoding unless one is given, reads it whole when it is small
    /// enough and otherwise holds it open, and starts the scan of its lines.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <param name="encoding">The encoding to read it in (R-072, the Open dialog's list); null for Auto-Detect.</param>
    /// <param name="options">The code page, Windows' test and the sizes.</param>
    /// <returns>The document with its scan started, or the error.</returns>
    public static OpenResult Open(string path, TextEncodingKind? encoding, FileOpenOptions options)
    {
        SafeFileHandle first;
        try
        {
            first = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }
        catch (Exception e) when (IsFileError(e))
        {
            return Failure(e);
        }

        IByteSource? bytes = null;
        SafeFileHandle? held = null;
        try
        {
            long length = RandomAccess.GetLength(first);

            // From the handle, before the content is read: the identity is the file that was read.
            DateTime written = File.GetLastWriteTimeUtc(first);
            if (length > options.MaxLength)
            {
                first.Dispose();
                return new OpenResult(null, OpenError.TooLarge, 0, null);
            }

            byte[] examined;
            if (length <= options.ReadWholeLimit)
            {
                examined = new byte[length];
                ReadExactly(first, 0, examined);
                first.Dispose();
                bytes = new MemoryByteSource(examined);
            }
            else
            {
                // Held so that others may read and write it, as a log is appended to, but not
                // delete or rename it, until the window lets it go (R-059).
                held = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                first.Dispose();

                // The path may name another file by now: the identity is the one held and read.
                length = RandomAccess.GetLength(held);
                written = File.GetLastWriteTimeUtc(held);
                if (length > options.MaxLength)
                {
                    held.Dispose();
                    return new OpenResult(null, OpenError.TooLarge, 0, null);
                }

                bytes = new FileByteSource(held, length, Path.GetFullPath(path));
                examined = new byte[Math.Min(length, options.ExamineLimit)];
                bytes.Read(0, examined);
            }

            EncodingDetection detection = encoding is { } given
                ? Given(given, examined)
                : EncodingDetector.Detect(examined, length, options.TextUnicodeTest);
            FileText file = new(bytes, TextCodec.For(detection.Kind, options.AnsiCodePage), detection.Kind, detection.MarkLength);
            FileIdentity identity = new(length, written);
            TextDocument document = TextDocument.FromFile(file, Path.GetFullPath(path), options.AnsiCodePage, identity);
            if (length < options.SynchronousScanLimit)
            {
                file.Scan(long.MaxValue);
            }
            else
            {
                file.StartScan();
            }

            return new OpenResult(document, OpenError.None, 0, null);
        }
        catch (Exception e) when (IsFileError(e))
        {
            first.Dispose();

            // The bytes own the held handle once made; before, it is released here.
            if (bytes is IDisposable owned)
            {
                owned.Dispose();
            }
            else
            {
                held?.Dispose();
            }

            return Failure(e);
        }
    }

    /// <summary>The encoding given, skipping a byte order mark only when it is that encoding's own.</summary>
    /// <param name="kind">The encoding given.</param>
    /// <param name="examined">The file's first bytes.</param>
    /// <returns>The encoding and the mark to skip.</returns>
    private static EncodingDetection Given(TextEncodingKind kind, ReadOnlySpan<byte> examined)
    {
        if (kind is TextEncodingKind.Utf8 or TextEncodingKind.Utf8Bom && examined.StartsWith(TextEncodingKind.Utf8Bom.Mark()))
        {
            return new(TextEncodingKind.Utf8Bom, 3);
        }

        ReadOnlySpan<byte> mark = kind.Mark();
        return new(kind, !mark.IsEmpty && examined.StartsWith(mark) ? mark.Length : 0);
    }

    /// <summary>Whether an exception is one opening or reading a file can throw.</summary>
    /// <param name="e">The exception.</param>
    /// <returns>True for the file system's exceptions.</returns>
    internal static bool IsFileError(Exception e) =>
        e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

    /// <summary>The result of a file that did not open.</summary>
    /// <param name="e">What was thrown.</param>
    /// <returns>The error, with Windows' code when the exception carries one.</returns>
    private static OpenResult Failure(Exception e)
    {
        int win32 = Win32Error(e);
        OpenError error = e switch
        {
            FileNotFoundException or DirectoryNotFoundException => OpenError.NotFound,
            UnauthorizedAccessException => OpenError.AccessDenied,
            IOException when win32 is 32 or 33 => OpenError.InUse,
            _ => OpenError.Failed,
        };
        return new OpenResult(null, error, win32, e.Message);
    }

    /// <summary>Windows' error code of an exception.</summary>
    /// <param name="e">The exception.</param>
    /// <returns>The code; 0 when the exception carries none.</returns>
    internal static int Win32Error(Exception e) =>
        (e.HResult & unchecked((int)0xFFFF0000)) == unchecked((int)0x80070000) ? e.HResult & 0xFFFF : 0;

    /// <summary>Reads until the destination is full.</summary>
    /// <param name="handle">The file.</param>
    /// <param name="offset">The first byte.</param>
    /// <param name="destination">Where the bytes go.</param>
    /// <exception cref="EndOfStreamException">The file was shortened while it was read.</exception>
    private static void ReadExactly(SafeFileHandle handle, long offset, Span<byte> destination)
    {
        while (!destination.IsEmpty)
        {
            int read = RandomAccess.Read(handle, destination, offset);
            if (read == 0)
            {
                throw new EndOfStreamException("The file was shortened while it was read.");
            }

            offset += read;
            destination = destination[read..];
        }
    }
}
