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

namespace NotepadDark10.Tests;

/// <summary>
/// The two files of "How the figures are measured" in docs/requirements.md, written byte for byte
/// as defined there into <see cref="TestData.LargeFolder"/> when they are absent or of the wrong
/// size. They are never committed (tests/testdata/README.md).
/// </summary>
internal static class LargeFiles
{
    /// <summary>The name of the 1 GiB file of numbered lines.</summary>
    public const string Big = "big-1g.txt";

    /// <summary>The name of the 100 MiB file of one line.</summary>
    public const string OneLine = "one-line-100m.txt";

    /// <summary>The size of <see cref="Big"/>: 1,073,741,824 bytes.</summary>
    public const long BigLength = 1L << 30;

    /// <summary>The size of <see cref="OneLine"/>: 104,857,600 bytes.</summary>
    public const long OneLineLength = 100L << 20;

    /// <summary>The lines of <see cref="Big"/> that end in CRLF; one more line follows them.</summary>
    public const int BigFullLines = 13_421_772;

    /// <summary>Returns the path of <paramref name="name"/>, writing the file first when it is absent or of the wrong size.</summary>
    /// <param name="name"><see cref="Big"/> or <see cref="OneLine"/>.</param>
    /// <returns>The file's full path.</returns>
    public static string Ensure(string name)
    {
        string path = Path.Combine(TestData.LargeFolder, name);
        long length = name == Big ? BigLength : OneLineLength;
        if (File.Exists(path) && new FileInfo(path).Length == length)
        {
            return path;
        }

        Directory.CreateDirectory(TestData.LargeFolder);
        using FileStream stream = new(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
        if (name == Big)
        {
            WriteBig(stream, BigFullLines, lastLineLength: 64, needleLines: 1_000_000);
        }
        else
        {
            WriteOneLine(stream, OneLineLength);
        }

        return path;
    }

    /// <summary>
    /// Writes the lines of <see cref="Big"/>: line n is n in 10 digits, a space, then the letters
    /// <c>a</c> to <c>z</c> over and over up to 78 characters, followed by CRLF; the last 6 letters
    /// are <c>needle</c> on lines 1 to <paramref name="needleLines"/>; then one last line with no
    /// line end.
    /// </summary>
    /// <param name="stream">Where the bytes go.</param>
    /// <param name="fullLines">The number of lines that end in CRLF.</param>
    /// <param name="lastLineLength">The length of the last line, at least 17.</param>
    /// <param name="needleLines">How many of the first lines end in <c>needle</c>.</param>
    public static void WriteBig(Stream stream, int fullLines, int lastLineLength, int needleLines)
    {
        byte[] buffer = new byte[80 * 4096];
        int k = 0;
        for (long n = 1; n <= fullLines + 1L; n++)
        {
            int length = n <= fullLines ? 78 : lastLineLength;
            Span<byte> line = buffer.AsSpan(k, length);
            n.TryFormat(line, out _, "D10", System.Globalization.CultureInfo.InvariantCulture);
            line[10] = (byte)' ';
            for (int j = 11; j < length; j++)
            {
                line[j] = (byte)('a' + ((j - 11) % 26));
            }

            if (n <= needleLines)
            {
                "needle"u8.CopyTo(line[(length - 6)..]);
            }

            k += length;
            if (n <= fullLines)
            {
                buffer[k++] = (byte)'\r';
                buffer[k++] = (byte)'\n';
            }

            if (k == buffer.Length)
            {
                stream.Write(buffer, 0, k);
                k = 0;
            }
        }

        stream.Write(buffer, 0, k);
    }

    /// <summary>Writes <paramref name="length"/> bytes of the letter <c>a</c>, with no line end.</summary>
    /// <param name="stream">Where the bytes go.</param>
    /// <param name="length">How many bytes.</param>
    public static void WriteOneLine(Stream stream, long length)
    {
        byte[] buffer = new byte[1 << 20];
        Array.Fill(buffer, (byte)'a');
        for (long left = length; left > 0; left -= buffer.Length)
        {
            stream.Write(buffer, 0, (int)Math.Min(buffer.Length, left));
        }
    }
}
