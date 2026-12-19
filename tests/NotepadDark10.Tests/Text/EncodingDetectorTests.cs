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
using Xunit;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// R-028's Auto-Detect: the byte order marks, Notepad's rule over Windows' <c>IsTextUnicode</c>,
/// then UTF-8 or ANSI. Windows' answer is played by a fake here; NotepadDark10.UiTests runs the
/// App's real one over the measured table.
/// </summary>
public class EncodingDetectorTests
{
    /// <summary>An <see cref="ITextUnicodeTest"/> that gives one answer, and records what it was asked.</summary>
    private sealed class FakeTextUnicodeTest(bool answer, int flags) : ITextUnicodeTest
    {
        public int AskedLength { get; private set; } = -1;

        public bool IsTextUnicode(ReadOnlySpan<byte> bytes, out int resultFlags)
        {
            AskedLength = bytes.Length;
            resultFlags = flags;
            return answer;
        }
    }

    private static readonly FakeTextUnicodeTest No = new(false, 0);

    private static (TextEncodingKind Kind, int MarkLength) Detect(byte[] bytes, ITextUnicodeTest test) =>
        Detect(bytes, bytes.Length, test);

    private static (TextEncodingKind Kind, int MarkLength) Detect(byte[] examined, long fileLength, ITextUnicodeTest test)
    {
        EncodingDetection d = EncodingDetector.Detect(examined, fileLength, test);
        return (d.Kind, d.MarkLength);
    }

    [Fact]
    public void R028_TheBytes61E962_OpenAsAnsi()
    {
        Assert.Equal((TextEncodingKind.Ansi, 0), Detect([0x61, 0xE9, 0x62], No));
    }

    [Fact]
    public void R028_TheBytes61C3A962_OpenAsUtf8()
    {
        Assert.Equal((TextEncodingKind.Utf8, 0), Detect([0x61, 0xC3, 0xA9, 0x62], No));
    }

    [Theory]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF, 0x61 }, TextEncodingKind.Utf8Bom, 3)]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x61, 0x00 }, TextEncodingKind.Utf16LE, 2)]
    [InlineData(new byte[] { 0xFE, 0xFF, 0x00, 0x61 }, TextEncodingKind.Utf16BE, 2)]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF }, TextEncodingKind.Utf8Bom, 3)]
    public void AByteOrderMark_DecidesAndIsNotPartOfTheText(byte[] bytes, TextEncodingKind kind, int markLength)
    {
        Assert.Equal((kind, markLength), Detect(bytes, new FakeTextUnicodeTest(false, 0)));
    }

    [Fact]
    public void AnEmptyFile_IsUtf8()
    {
        Assert.Equal((TextEncodingKind.Utf8, 0), Detect([], No));
    }

    /// <summary>Stage 01's fact 19, with Windows' answers as measured.</summary>
    [Fact]
    public void Fact19_AsciiInUtf16LE_IsUtf16LE_EvenThoughItIsValidUtf8()
    {
        byte[] bytes = Encoding.Unicode.GetBytes("hello world");
        Assert.Equal((TextEncodingKind.Utf16LE, 0), Detect(bytes, new FakeTextUnicodeTest(true, 0x1006)));
    }

    [Fact]
    public void Fact19_AsciiInUtf16BE_IsUtf8()
    {
        byte[] bytes = Encoding.BigEndianUnicode.GetBytes("hello world");
        Assert.Equal((TextEncodingKind.Utf8, 0), Detect(bytes, new FakeTextUnicodeTest(false, 0x1070)));
    }

    [Fact]
    public void Fact19_ANulByte_IsUtf8()
    {
        Assert.Equal((TextEncodingKind.Utf8, 0), Detect("hello\0world"u8.ToArray(), new FakeTextUnicodeTest(false, 0x1200)));
    }

    /// <summary>
    /// Notepad's own rule over IsTextUnicode's answer: a yes on statistics alone (flags 2) counts
    /// from 100 bytes on (measured: 98 bytes opened as UTF-8, 100 as UTF-16 LE).
    /// </summary>
    [Theory]
    [InlineData(98, 0x0002, false)]
    [InlineData(99, 0x0002, false)]
    [InlineData(100, 0x0002, true)]
    [InlineData(18, 0x0002, false)]
    [InlineData(18, 0x1000, true)]
    [InlineData(4, 0x0003, true)]
    public void AYesOnStatisticsAlone_CountsFrom100Bytes(int size, int flags, bool isUtf16)
    {
        byte[] bytes = new byte[size];
        Array.Fill(bytes, (byte)0x61);
        TextEncodingKind expected = isUtf16 ? TextEncodingKind.Utf16LE : TextEncodingKind.Utf8;
        Assert.Equal(expected, Detect(bytes, new FakeTextUnicodeTest(true, flags)).Kind);
    }

    [Fact]
    public void ANo_FromIsTextUnicode_LeavesUtf8OrAnsi()
    {
        Assert.Equal(TextEncodingKind.Ansi, Detect([0x2D, 0x4E, 0x87, 0x65], No).Kind);
    }

    /// <summary>
    /// A file larger than the bytes examined is asked about by the bytes examined; an odd size is
    /// passed as an odd number of bytes, since IsTextUnicode reads the size and the first 512
    /// bytes alone (ADR 0046).
    /// </summary>
    [Theory]
    [InlineData(300_000_001L, 999)]
    [InlineData(300_000_000L, 1000)]
    public void ALargerFile_IsAskedAboutByItsExaminedBytes_KeepingTheParityOfItsSize(long fileLength, int asked)
    {
        FakeTextUnicodeTest test = new(false, 0);
        Detect(new byte[1000], fileLength, test);
        Assert.Equal(asked, test.AskedLength);
    }

    [Fact]
    public void ExaminedBytesCutInsideASequence_AreStillValidUtf8()
    {
        byte[] examined = [0x61, 0xC3, 0xA9, 0xE2, 0x82];
        Assert.Equal(TextEncodingKind.Utf8, Detect(examined, 10_000, No).Kind);
    }
}
