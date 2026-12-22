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

using System.Diagnostics;

namespace NotepadDark10.Core.Text;

/// <summary>
/// Reads a file once, start to end, in steps of 1 MiB, and fills its index; publishes how far it
/// is at most 20 times a second and once at the end, and notes the first line break it meets
/// (R-029). It runs on a background task, or on the caller's thread for a small file and in
/// tests.
/// </summary>
internal sealed class IndexScanner
{
    /// <summary>The bytes read in one step.</summary>
    private const int Step = 1 << 20;

    /// <summary>The least time between two publications: 20 a second.</summary>
    private static readonly TimeSpan PublishEvery = TimeSpan.FromMilliseconds(50);

    /// <summary>The file scanned.</summary>
    private readonly FileText file;

    /// <summary>Held while a step runs, so that a synchronous scan and the task never overlap.</summary>
    private readonly Lock gate = new();

    /// <summary>The buffer of one step, and a few bytes more for a character a step cuts.</summary>
    private byte[]? buffer;

    /// <summary>The next byte to read.</summary>
    private long position;

    /// <summary>The line end of the first break met; -1 before one is met.</summary>
    private int firstLineEnding = -1;

    /// <summary>The UTF-16 code units of the longest line met so far.</summary>
    private long longestLine;

    /// <summary>The bytes of the line the last step ended in, up to where it ended.</summary>
    private long lineBytes;

    /// <summary>Its UTF-16 code units up to there.</summary>
    private long lineUnits;

    /// <summary>Makes the scanner of a file, at the start of its text.</summary>
    /// <param name="file">The file.</param>
    public IndexScanner(FileText file)
    {
        this.file = file;
        position = file.Origin;
    }

    /// <summary>Whether the whole file has been counted and published.</summary>
    public bool IsComplete { get; private set; }

    /// <summary>The first line break's line end, once one has been met.</summary>
    public LineEnding? FirstLineEnding
    {
        get
        {
            int value = Volatile.Read(ref firstLineEnding);
            return value < 0 ? null : (LineEnding)value;
        }
    }

    /// <summary>The UTF-16 code units of the longest line met so far: of the whole file once the scan is complete.</summary>
    public long LongestLine => Volatile.Read(ref longestLine);

    /// <summary>Scans on the caller's thread until the index reaches a position or the end, then publishes.</summary>
    /// <param name="until">The byte the index must reach; <see cref="long.MaxValue"/> for the whole file.</param>
    public void ScanUntil(long until)
    {
        lock (gate)
        {
            while (!IsComplete && file.Index.Counted < until)
            {
                int most = (int)Math.Clamp(until - position, 8, Step);
                StepOnce(most);
            }

            file.Index.Publish();
        }
    }

    /// <summary>Scans to the end, publishing as it goes; the background task's body.</summary>
    /// <param name="progress">Called after each publication, on the scanning thread.</param>
    /// <param name="cancel">Stops the scan between two steps.</param>
    public void ScanAll(Action progress, CancellationToken cancel)
    {
        Stopwatch since = Stopwatch.StartNew();
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            lock (gate)
            {
                if (IsComplete)
                {
                    break;
                }

                StepOnce(Step);
                if (since.Elapsed >= PublishEvery || IsComplete)
                {
                    file.Index.Publish();
                    since.Restart();
                    progress();
                }
            }
        }
    }

    /// <summary>Reads and counts up to <paramref name="most"/> bytes from where the last step stopped.</summary>
    /// <param name="most">The most bytes to read.</param>
    private void StepOnce(int most)
    {
        long length = file.Bytes.Length;
        buffer ??= new byte[Step + 8];
        int take = (int)Math.Min(most, length - position);
        bool isEnd = position + take >= length;
        Span<byte> span = buffer.AsSpan(0, take);
        file.Bytes.Read(position, span);
        int used = file.Index.Extend(span, isEnd);
        if (used == 0 && !isEnd)
        {
            // A character longer than the step: read a few bytes more.
            take = (int)Math.Min(take + 8, length - position);
            isEnd = position + take >= length;
            span = buffer.AsSpan(0, take);
            file.Bytes.Read(position, span);
            used = file.Index.Extend(span, isEnd);
        }

        if (firstLineEnding < 0)
        {
            NoteFirstLineEnding(span[..used], position);
        }

        NoteLongestLine(span[..used], position + used >= length);

        position += used;
        IsComplete = position >= length;
    }

    /// <summary>
    /// Notes the longest line in counted bytes. A line is counted in UTF-16 code units only when
    /// its bytes could make it the longest, as no encoding takes fewer bytes than code units; the
    /// part of a line a step ends in is always counted.
    /// </summary>
    /// <param name="counted">Bytes the index has just counted, from a character boundary.</param>
    /// <param name="isEnd">Whether they reach the file's end, which ends its last line.</param>
    private void NoteLongestLine(ReadOnlySpan<byte> counted, bool isEnd)
    {
        TextCodec codec = file.Codec;
        int unit = codec.UnitBytes;
        long longest = longestLine;
        int i = 0;
        while (true)
        {
            ReadOnlySpan<byte> rest = counted[i..];
            int at = codec.IndexOfLineBreak(rest);
            if (at < 0)
            {
                lineUnits += codec.CountChars(rest, rest.Length, isEnd: true, out _);
                lineBytes += rest.Length;
                if (isEnd)
                {
                    longest = Math.Max(longest, lineUnits);
                }

                break;
            }

            if ((lineBytes + at) / unit > longest)
            {
                longest = Math.Max(longest, lineUnits + codec.CountChars(rest[..at], at, isEnd: true, out _));
            }

            (lineBytes, lineUnits) = (0, 0);
            i += at + unit;
        }

        Volatile.Write(ref longestLine, longest);
    }

    /// <summary>Notes the line end of the first break in counted bytes.</summary>
    /// <param name="counted">Bytes the index has just counted.</param>
    /// <param name="at">The byte of the file where they start.</param>
    private void NoteFirstLineEnding(ReadOnlySpan<byte> counted, long at)
    {
        TextCodec codec = file.Codec;
        int i = codec.IndexOfLineBreak(counted);
        if (i < 0)
        {
            return;
        }

        LineEnding ending = LineEnding.Lf;
        if (codec.UnitAt(counted, i) == '\r')
        {
            int u = codec.UnitBytes;
            long next = at + i + u;
            bool lf = false;
            if (next + u <= file.Bytes.Length)
            {
                Span<byte> unit = stackalloc byte[2];
                file.Bytes.Read(next, unit[..u]);
                lf = codec.UnitAt(unit, 0) == '\n';
            }

            ending = lf ? LineEnding.Crlf : LineEnding.Cr;
        }

        Volatile.Write(ref firstLineEnding, (int)ending);
    }
}
