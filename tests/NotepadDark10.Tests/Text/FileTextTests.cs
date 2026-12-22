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

using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// <see cref="FileText"/>: its background scan and its release, which every snapshot of a text
/// shares.
/// </summary>
public class FileTextTests
{
    private static FileText Large() =>
        new(new MemoryByteSource(new byte[5 * 1024 * 1024]), TextCodec.For(TextEncodingKind.Utf8, 1252), TextEncodingKind.Utf8, 0);

    [Fact]
    public void Dispose_TwiceThroughTwoSnapshots_DoesNotThrow()
    {
        TextDocument first = TextDocument.FromFile(Large(), path: null, 1252);
        TextDocument second = first.Replace(1, 0, "x");
        second.Dispose();
        first.Dispose();
    }

    [Fact]
    public void Completion_FailsWhenAProgressHandlerThrows_InsteadOfWaitingForever()
    {
        FileText file = Large();
        file.Progress += (_, _) => throw new InvalidOperationException("handler");
        file.StartScan();
        Assert.True(((IAsyncResult)file.Completion).AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(10)));
        Assert.True(file.Completion.IsFaulted);
        file.Dispose();
    }

    /// <summary>The scan counts the longest line in UTF-16 code units, across its steps of 1 MiB and in every encoding.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8)]
    [InlineData(TextEncodingKind.Utf16LE)]
    [InlineData(TextEncodingKind.Utf16BE)]
    [InlineData(TextEncodingKind.Ansi)]
    public void TheScan_CountsTheLongestLine(TextEncodingKind kind)
    {
        string text = "ab\r\n" + new string('é', 1_500_000) + "\r\n" + new string('x', 1_499_999) + "\nlast\rline \u00E9";
        System.Text.Encoding encoding = kind switch
        {
            TextEncodingKind.Utf8 => new System.Text.UTF8Encoding(false),
            TextEncodingKind.Utf16LE => System.Text.Encoding.Unicode,
            TextEncodingKind.Utf16BE => System.Text.Encoding.BigEndianUnicode,
            _ => System.Text.Encoding.Latin1,
        };
        FileText file = new(new MemoryByteSource(encoding.GetBytes(text)), TextCodec.For(kind, 1252), kind, 0);
        file.Scan(long.MaxValue);
        Assert.Equal(1_500_000, file.LongestLine);

        FileText last = new(new MemoryByteSource(encoding.GetBytes("a\r\n" + new string('b', 3_000_000))), TextCodec.For(kind, 1252), kind, 0);
        last.Scan(long.MaxValue);
        Assert.Equal(3_000_000, last.LongestLine);
    }

    [Fact]
    public void Completion_EndsWhenTheFileIsReleasedAtOnce()
    {
        FileText file = Large();
        file.StartScan();
        file.Dispose();
        Assert.True(((IAsyncResult)file.Completion).AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(10)));
    }
}
