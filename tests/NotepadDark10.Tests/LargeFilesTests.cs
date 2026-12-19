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
using Xunit;

namespace NotepadDark10.Tests;

/// <summary>The generator of the large files, on a variant small enough to read whole.</summary>
public class LargeFilesTests
{
    private const string Az = "abcdefghijklmnopqrstuvwxyz";

    [Fact]
    public void TheBigFile_OnThreeLines_IsWrittenByteForByteAsDefined()
    {
        using MemoryStream stream = new();
        LargeFiles.WriteBig(stream, fullLines: 2, lastLineLength: 20, needleLines: 1);
        string expected =
            "0000000001 " + Az + Az + "abcdefghi" + "needle" + "\r\n" +
            "0000000002 " + Az + Az + "abcdefghijklmno" + "\r\n" +
            "0000000003 abcdefghi";
        Assert.Equal(expected, Encoding.ASCII.GetString(stream.ToArray()));
        Assert.Equal(180, stream.Length);
    }

    [Fact]
    public void TheBigFile_HasTheSizeOfItsDefinition()
    {
        Assert.Equal(LargeFiles.BigLength, (LargeFiles.BigFullLines * 80L) + 64);
    }

    [Fact]
    public void TheOneLineFile_IsLettersAWithoutALineEnd()
    {
        using MemoryStream stream = new();
        LargeFiles.WriteOneLine(stream, (1 << 20) + 3);
        byte[] bytes = stream.ToArray();
        Assert.Equal((1 << 20) + 3, bytes.Length);
        Assert.True(bytes.All(b => b == (byte)'a'));
    }
}
