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
using System.Text;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// <see cref="FileOpener"/> on real files in a scratch folder under %TEMP%: what opens, each
/// <see cref="OpenError"/>, and how long the file stays held (R-030, R-052, R-059).
/// </summary>
public sealed class FileOpenerTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.Tests", Guid.NewGuid().ToString("N"));

    /// <summary>The options of the reference machine, with Windows' IsTextUnicode answering no.</summary>
    private static readonly FileOpenOptions Options = new(1252, new NeverUnicode());

    /// <summary>Makes the scratch folder.</summary>
    public FileOpenerTests() => Directory.CreateDirectory(folder);

    /// <summary>Removes the scratch folder and whatever the tests left in it.</summary>
    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>An <see cref="ITextUnicodeTest"/> that always answers no.</summary>
    private sealed class NeverUnicode : ITextUnicodeTest
    {
        public bool IsTextUnicode(ReadOnlySpan<byte> bytes, out int flags)
        {
            flags = 0;
            return false;
        }
    }

    private string Write(string name, byte[] bytes)
    {
        string path = Path.Combine(folder, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private static string Text(TextDocument doc)
    {
        char[] chars = new char[(doc.Length * 2) + 8];
        int n = new DocumentReader(doc).ReadChars(0, chars, out _);
        return new string(chars, 0, n);
    }

    [Fact]
    public void AUtf8FileWithAMark_OpensWithoutTheMark()
    {
        OpenResult result = FileOpener.Open(Write("bom.txt", [0xEF, 0xBB, 0xBF, 0x61, 0x0A, 0x62, 0x0A]), null, Options);
        using TextDocument doc = result.Document!;
        Assert.Equal(OpenError.None, result.Error);
        Assert.Equal(TextEncodingKind.Utf8Bom, doc.Encoding);
        Assert.Equal("a\nb\n", Text(doc));
        Assert.Equal(LineEnding.Lf, doc.LineEnding);
    }

    [Fact]
    public void R029_AFileWithoutALineEnd_IsWindowsCrlf()
    {
        using TextDocument doc = FileOpener.Open(Write("none.txt", "abc"u8.ToArray()), null, Options).Document!;
        Assert.Equal(LineEnding.Crlf, doc.LineEnding);
    }

    [Fact]
    public void R029_TheFirstLineEndDecides()
    {
        using TextDocument doc = FileOpener.Open(Write("mixed.txt", "a\n\rb"u8.ToArray()), null, Options).Document!;
        Assert.Equal(LineEnding.Lf, doc.LineEnding);
        Assert.True(new DocumentReader(doc).TryGetLineCount(out long lines));
        Assert.Equal(3, lines);
    }

    [Fact]
    public void R072_AnEncodingGiven_IsUsedWhateverTheBytes()
    {
        using TextDocument doc = FileOpener.Open(Write("u8.txt", [0x61, 0xC3, 0xA9]), TextEncodingKind.Ansi, Options).Document!;
        Assert.Equal(TextEncodingKind.Ansi, doc.Encoding);
        Assert.Equal("aÃ©", Text(doc));
    }

    [Fact]
    public void AMissingFile_IsNotFound()
    {
        Assert.Equal(OpenError.NotFound, FileOpener.Open(Path.Combine(folder, "absent.txt"), null, Options).Error);
    }

    [Fact]
    public void R030_AFileHeldWithoutSharing_IsInUse()
    {
        string path = Write("held.txt", "x"u8.ToArray());
        using FileStream held = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        OpenResult result = FileOpener.Open(path, null, Options);
        Assert.Equal(OpenError.InUse, result.Error);
        Assert.Equal(32, result.Win32Error);
    }

    [Fact]
    public void R030_AFileTheUserMayNotRead_IsAccessDenied()
    {
        string path = Write("denied.txt", "x"u8.ToArray());
        Icacls(path, "/deny", $"{Environment.UserDomainName}\\{Environment.UserName}:(R)");
        try
        {
            Assert.Equal(OpenError.AccessDenied, FileOpener.Open(path, null, Options).Error);
        }
        finally
        {
            Icacls(path, "/remove:d", $"{Environment.UserDomainName}\\{Environment.UserName}");
        }
    }

    [Fact]
    public void R030_AFileAnotherProgramIsWriting_Opens_AsItWasWhenOpened()
    {
        string path = Path.Combine(folder, "log.txt");
        using FileStream writer = new(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        writer.Write("first\r\n"u8);
        writer.Flush();
        using TextDocument doc = FileOpener.Open(path, null, Options).Document!;
        writer.Write("second\r\n"u8);
        writer.Flush();
        Assert.Equal("first\r\n", Text(doc));
    }

    [Fact]
    public void R052_AFileOf4GiBAndOneByte_IsTooLarge()
    {
        string path = Sparse("big.txt", (4L << 30) + 1);
        Assert.Equal(OpenError.TooLarge, FileOpener.Open(path, null, Options).Error);
    }

    [Fact]
    public void R052_AFileOf4GiBExactly_Opens()
    {
        string path = Sparse("four.txt", 4L << 30);
        using TextDocument doc = FileOpener.Open(path, null, Options).Document!;
        Assert.Equal(4L << 30, doc.Length);
        char[] last = new char[1];
        Assert.Equal(1, new DocumentReader(doc).ReadCharsBack(doc.Length, last, out long start));
        Assert.Equal((4L << 30) - 1, start);
        Assert.Equal('\0', last[0]);
    }

    [Fact]
    public void R059_AFileOfUpTo256MiB_IsReleased_OtherProgramsMayDeleteIt()
    {
        string path = Write("small.txt", "abc"u8.ToArray());
        using TextDocument doc = FileOpener.Open(path, null, Options).Document!;
        File.Delete(path);
        Assert.Equal("abc", Text(doc));
    }

    [Fact]
    public void R059_ALargerFile_CannotBeDeletedWhileOpen_AndCanAfter()
    {
        string path = Sparse("held-large.txt", (256L << 20) + 1);
        TextDocument doc = FileOpener.Open(path, null, Options).Document!;
        Assert.Throws<IOException>(() => File.Delete(path));
        using (FileStream other = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            other.Seek(0, SeekOrigin.End);
            other.Write("more"u8);
        }

        Assert.Equal((256L << 20) + 1, doc.Length);
        doc.Dispose();
        File.Delete(path);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void AFileUnder4MiB_IsCountedBeforeOpenReturns()
    {
        StringBuilder text = new();
        for (int i = 0; i < 1000; i++)
        {
            text.Append("line\r\n");
        }

        using TextDocument doc = FileOpener.Open(Write("count.txt", Encoding.ASCII.GetBytes(text.ToString())), null, Options).Document!;
        Assert.True(new DocumentReader(doc).TryGetLineCount(out long lines));
        Assert.Equal(1001, lines);
    }

    private string Sparse(string name, long length)
    {
        string path = Path.Combine(folder, name);
        using FileStream stream = new(path, FileMode.CreateNew, FileAccess.ReadWrite);
        SparseFile.MarkSparse(stream.SafeFileHandle);
        stream.SetLength(length);
        return path;
    }

    private static void Icacls(string path, string verb, string who)
    {
        using Process icacls = Process.Start(new ProcessStartInfo("icacls", [path, verb, who])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        })!;
        icacls.StandardOutput.ReadToEnd();
        icacls.WaitForExit();
        Assert.Equal(0, icacls.ExitCode);
    }
}
