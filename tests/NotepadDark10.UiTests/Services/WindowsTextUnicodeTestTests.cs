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
using NotepadDark10.App.Services;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.UiTests.Services;

/// <summary>
/// R-028's Auto-Detect with Windows' own IsTextUnicode, as the App gives it to Core (ADR 0046),
/// over the table measured on Notepad in stage 03 (docs/notepad-reference.md, "Encodings without
/// a byte order mark"). No window: these run in the gate.
/// </summary>
public class WindowsTextUnicodeTestTests
{
    private static byte[] Le(string s) => Encoding.Unicode.GetBytes(s);

    private static byte[] Be(string s) => Encoding.BigEndianUnicode.GetBytes(s);

    private static byte[] Ascii(string s) => Encoding.ASCII.GetBytes(s);

    /// <summary>Each file of the table, and what Notepad opened it as.</summary>
    public static TheoryData<string, byte[], TextEncodingKind> Measured() => new()
    {
        { "hello world in UTF-16 LE", Le("hello world"), TextEncodingKind.Utf16LE },
        { "привет мир in UTF-16 LE", Le("привет мир"), TextEncodingKind.Utf16LE },
        { "привет in UTF-16 LE", Le("привет"), TextEncodingKind.Utf8 },
        { "приветa in UTF-16 LE", Le("приветa"), TextEncodingKind.Utf8 },
        { "п 49 times in UTF-16 LE", Le(new string('п', 49)), TextEncodingKind.Utf8 },
        { "п 50 times in UTF-16 LE", Le(new string('п', 50)), TextEncodingKind.Utf16LE },
        { "Bush hid the facts", Ascii("Bush hid the facts"), TextEncodingKind.Utf8 },
        { "Bush hid the facts 6 times", Ascii(string.Concat(Enumerable.Repeat("Bush hid the facts ", 6))), TextEncodingKind.Utf8 },
        { "中文测试文本 in UTF-16 LE", Le("中文测试文本"), TextEncodingKind.Ansi },
        { "abcdefgh中 in UTF-16 LE", Le("abcdefgh中"), TextEncodingKind.Utf16LE },
        { "hello привет in UTF-16 LE", Le("hello привет"), TextEncodingKind.Utf16LE },
        { "two lines in UTF-16 LE", Le("line one\r\nстрока два\r\n"), TextEncodingKind.Utf16LE },
        { "ab in UTF-16 LE", Le("ab"), TextEncodingKind.Utf16LE },
        { "h in UTF-16 LE", Le("h"), TextEncodingKind.Utf8 },
        { "п in UTF-16 LE", Le("п"), TextEncodingKind.Utf8 },
        { "hello world in UTF-16 LE and !", [.. Le("hello world"), (byte)'!'], TextEncodingKind.Utf8 },
        { "U+0000 inside UTF-16 LE", [.. Le("hello"), 0, 0, .. Le("world")], TextEncodingKind.Utf8 },
        { "U+0000 at byte 300", [.. Le(new string('x', 150)), 0, 0, .. Le(new string('x', 50))], TextEncodingKind.Utf8 },
        { "U+0000 at byte 5000", [.. Le(new string('x', 2500)), 0, 0, .. Le(new string('x', 50))], TextEncodingKind.Utf16LE },
        { "hello world in UTF-16 BE", Be("hello world"), TextEncodingKind.Utf8 },
        { "привет мир in UTF-16 BE", Be("привет мир"), TextEncodingKind.Utf8 },
        { "hello, NUL, world", [.. Ascii("hello"), 0, .. Ascii("world")], TextEncodingKind.Utf8 },
        { "a, E9, b", [0x61, 0xE9, 0x62], TextEncodingKind.Ansi },
    };

    [Theory]
    [MemberData(nameof(Measured))]
    public void R028_AutoDetect_OpensWhatNotepadOpened(string file, byte[] bytes, TextEncodingKind opened)
    {
        Assert.True(opened == EncodingDetector.Detect(bytes, bytes.Length, new WindowsTextUnicodeTest()).Kind, file);
    }
}
