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
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Tests.Editing;

/// <summary>Documents made from bytes or text, and read back whole, for the tests of the editing model.</summary>
internal static class Docs
{
    /// <summary>A scanned document over a file's bytes in memory, without a byte order mark.</summary>
    public static TextDocument FromBytes(byte[] bytes, TextEncodingKind kind, int codePage = 1252)
    {
        FileText file = new(new MemoryByteSource(bytes), TextCodec.For(kind, codePage), kind, 0);
        file.Scan(long.MaxValue);
        return TextDocument.FromFile(file, path: null, codePage);
    }

    /// <summary>A scanned document over a UTF-8 file that holds <paramref name="text"/>.</summary>
    public static TextDocument FromUtf8(string text) => FromBytes(Encoding.UTF8.GetBytes(text), TextEncodingKind.Utf8);

    /// <summary>The whole text.</summary>
    public static string Text(TextDocument doc)
    {
        char[] chars = new char[(doc.Length * 2) + 8];
        int n = new DocumentReader(doc).ReadChars(0, chars, out _);
        return new string(chars, 0, n);
    }
}

/// <summary>A clipboard in memory that can refuse, as one another program holds open does.</summary>
internal sealed class FakeClipboard : IClipboard
{
    public string? Held { get; set; }

    public bool Refuses { get; set; }

    public bool HasText => Held is not null;

    public string? GetText() => Refuses ? null : Held;

    public bool SetText(string text)
    {
        if (Refuses)
        {
            return false;
        }

        Held = text;
        return true;
    }
}
