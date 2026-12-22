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

using System.Text;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// A file in memory whose reads fail when a test says so, as a held file's do once another program
/// has cut it short or its drive has gone away.
/// </summary>
internal sealed class FailingSource(byte[] bytes) : IByteSource
{
    /// <summary>The reads that succeed before one fails; negative while none is to fail.</summary>
    private int left = -1;

    /// <summary>Whether one read alone fails.</summary>
    private bool isOnce;

    /// <summary>Whether a read has failed since <see cref="FailAfter"/>.</summary>
    public bool HasFailed { get; private set; }

    public long Length => bytes.Length;

    /// <summary>Has reads fail after some more.</summary>
    /// <param name="reads">The reads that still succeed.</param>
    /// <param name="once">Whether one alone fails, else every one from there on.</param>
    public void FailAfter(int reads, bool once = false) => (left, isOnce, HasFailed) = (reads, once, false);

    /// <summary>Has every read succeed again; <see cref="HasFailed"/> stays.</summary>
    public void Mend() => left = -1;

    public void Read(long offset, Span<byte> destination)
    {
        if (left == 0)
        {
            left = isOnce ? -1 : 0;
            HasFailed = true;
            throw new EndOfStreamException();
        }

        left = Math.Max(left - 1, -1);
        bytes.AsSpan((int)offset, destination.Length).CopyTo(destination);
    }

    /// <summary>A scanned UTF-8 document over a file that can fail.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="path">The file's path, or null.</param>
    /// <param name="source">The file.</param>
    /// <returns>The document.</returns>
    public static TextDocument Document(string text, string? path, out FailingSource source)
    {
        source = new FailingSource(Encoding.UTF8.GetBytes(text));
        FileText file = new(source, TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);
        file.Scan(long.MaxValue);
        return TextDocument.FromFile(file, path, 1252);
    }
}
