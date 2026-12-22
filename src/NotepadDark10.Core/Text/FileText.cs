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
/// An opened file as a source of text: its bytes as they were when it was opened, its encoding,
/// and its index with the scan that fills it. Disposing it stops the scan and releases the file
/// (R-059); every snapshot of the text that reads it then fails.
/// </summary>
public sealed class FileText : TextSource, IDisposable
{
    /// <summary>The file's bytes.</summary>
    private readonly IByteSource bytes;

    /// <summary>The scan that fills the index.</summary>
    private readonly IndexScanner scanner;

    /// <summary>Stops the background scan.</summary>
    private readonly CancellationTokenSource cancel = new();

    /// <summary>Completes when the scan has counted the whole file, or fails with what stopped it.</summary>
    private readonly TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The background scan, once started.</summary>
    private Task? background;

    /// <summary>1 once <see cref="Dispose"/> has run.</summary>
    private int disposed;

    /// <summary>Makes the source of a file whose encoding is decided, without scanning it yet.</summary>
    /// <param name="bytes">The file's bytes; the source owns and disposes them.</param>
    /// <param name="codec">The codec of the encoding the file is read in.</param>
    /// <param name="encoding">That encoding.</param>
    /// <param name="markLength">The bytes of the byte order mark the text starts after.</param>
    internal FileText(IByteSource bytes, TextCodec codec, TextEncodingKind encoding, int markLength)
        : base(codec, unitSize: 1, origin: markLength)
    {
        this.bytes = bytes;
        Encoding = encoding;
        Index = new SourceIndex(this, ansi: null, bytes.Length);
        scanner = new IndexScanner(this);
    }

    /// <summary>
    /// Raised on the scanning thread each time the scan publishes how far it is, at most 20 times
    /// a second, and once when it completes. A view posts it to its own thread.
    /// </summary>
    public event EventHandler? Progress;

    /// <summary>The encoding the file is read in.</summary>
    public TextEncodingKind Encoding { get; }

    /// <summary>The first line break's line end, once the scan has met one (R-029).</summary>
    public LineEnding? FirstLineEnding => scanner.FirstLineEnding;

    /// <summary>The UTF-16 code units of the longest line the scan has met so far, which the horizontal scroll bar follows.</summary>
    public long LongestLine => scanner.LongestLine;

    /// <summary>The file position up to which the index answers.</summary>
    public long ScannedLength => Index.IndexedLength;

    /// <summary>Completes when the whole file is counted; fails with the error that stopped the scan.</summary>
    public Task Completion => completion.Task;

    /// <inheritdoc/>
    internal override IByteSource Bytes => bytes;

    /// <summary>The bytes as a file held open; null for a file read whole.</summary>
    internal FileByteSource? Held => bytes as FileByteSource;

    /// <summary>Stops the scan and releases the file; every snapshot shares the file, so a later call does nothing.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        cancel.Cancel();
        try
        {
            background?.Wait();
        }
        catch (AggregateException)
        {
            // The scan stopped: cancelled, or failed and recorded in Completion.
        }

        (bytes as IDisposable)?.Dispose();
        cancel.Dispose();
    }

    /// <summary>Scans on the caller's thread until the index reaches a position or the end.</summary>
    /// <param name="until">A file position; <see cref="long.MaxValue"/> for the whole file.</param>
    internal void Scan(long until)
    {
        scanner.ScanUntil(until);
        if (scanner.IsComplete)
        {
            completion.TrySetResult();
            Progress?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Starts the scan of the rest of the file on a background task.</summary>
    internal void StartScan()
    {
        CancellationToken token = cancel.Token;

        // The token is not given to Task.Run: a task cancelled before it starts would never run
        // the body, and Completion would never end.
        background = Task.Run(() =>
        {
            try
            {
                scanner.ScanAll(() => Progress?.Invoke(this, EventArgs.Empty), token);
                completion.TrySetResult();
            }
            catch (OperationCanceledException)
            {
                completion.TrySetCanceled(token);
            }
            catch (Exception e)
            {
                // Whatever stops the scan, a failing Progress handler included, ends Completion with it.
                completion.TrySetException(e);
            }
        });
    }
}
