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

using System.Runtime.InteropServices;
using System.Text;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Text;

/// <summary>
/// The codecs of <c>Core.Text</c>: round trips, the replacement of invalid UTF-8 as Windows does it
/// (docs/notepad-reference.md, "Encodings without a byte order mark"), sequences cut by the end of
/// a span, and alignment to a character boundary.
/// </summary>
public partial class CodecTests
{
    private static readonly TextCodec Utf8 = TextCodec.For(TextEncodingKind.Utf8, 1252);
    private static readonly TextCodec Utf16LE = TextCodec.For(TextEncodingKind.Utf16LE, 1252);
    private static readonly TextCodec Utf16BE = TextCodec.For(TextEncodingKind.Utf16BE, 1252);
    private static readonly TextCodec Ansi1252 = TextCodec.For(TextEncodingKind.Ansi, 1252);

    private static string Decode(TextCodec codec, byte[] bytes)
    {
        char[] chars = new char[bytes.Length * 2 + 4];
        codec.Decode(bytes, chars, isEnd: true, out int used, out int written);
        Assert.Equal(bytes.Length, used);
        return new string(chars, 0, written);
    }

    private static byte[] Hex(string hex) => Convert.FromHexString(hex.Replace(" ", string.Empty, StringComparison.Ordinal));

    [Theory]
    [InlineData("hello")]
    [InlineData("aéb")]
    [InlineData("привет мир")]
    [InlineData("中文测试文本")]
    [InlineData("😀 é \r\n\n\r end")]
    public void EveryUnicodeCodec_RoundTripsText(string text)
    {
        foreach (TextCodec codec in new[] { Utf8, Utf16LE, Utf16BE })
        {
            byte[] bytes = new byte[codec.GetByteCount(text)];
            Assert.Equal(bytes.Length, codec.Encode(text, bytes));
            Assert.Equal(text, Decode(codec, bytes));
        }
    }

    [Fact]
    public void Utf8_EncodesAsUtf8WithoutAMark()
    {
        byte[] bytes = new byte[Utf8.GetByteCount("aé")];
        Utf8.Encode("aé", bytes);
        Assert.Equal(Hex("61 C3 A9"), bytes);
    }

    [Fact]
    public void Utf16BE_EncodesTheHighByteFirst()
    {
        byte[] bytes = new byte[4];
        Utf16BE.Encode("hп", bytes);
        Assert.Equal(Hex("00 68 04 3F"), bytes);
    }

    /// <summary>The measured table: how many U+FFFD Notepad shows for each invalid sequence.</summary>
    [Theory]
    [InlineData("80 62", "�b")]
    [InlineData("C3 62", "�b")]
    [InlineData("E2 82 62", "�b")]
    [InlineData("F0 9F 98 62", "�b")]
    [InlineData("C3 C3", "��")]
    [InlineData("ED A0 80", "��")]
    [InlineData("ED A0 80 62", "��b")]
    [InlineData("E0 80 80 62", "��b")]
    [InlineData("F4 90 80 80 62", "���b")]
    [InlineData("C0 80 62", "��b")]
    [InlineData("F5 80 62", "��b")]
    [InlineData("61 C3 A9 62", "aéb")]
    [InlineData("F0 9F 98 80", "😀")]
    public void Utf8_ReplacesInvalidSequencesAsWindowsDoes(string hex, string expected)
    {
        Assert.Equal(expected, Decode(Utf8, Hex(hex)));
    }

    /// <summary>
    /// Windows' rule written out, checked on every sequence of up to 3 bytes over telling byte
    /// values: the decoder gives what the rule gives (measured against MultiByteToWideChar on
    /// 509,704 sequences, docs/notepad-reference.md).
    /// </summary>
    [Fact]
    public void Utf8_FollowsWindowsRuleOnEveryShortSequence()
    {
        byte[] alphabet = [0x00, 0x41, 0x7F, 0x80, 0x8F, 0x90, 0x9F, 0xA0, 0xBF, 0xC0, 0xC1, 0xC2, 0xDF, 0xE0, 0xE1, 0xEC, 0xED, 0xEE, 0xEF, 0xF0, 0xF1, 0xF3, 0xF4, 0xF5, 0xF8, 0xFF];
        foreach (byte a in alphabet)
        {
            foreach (byte b in alphabet)
            {
                foreach (byte c in alphabet)
                {
                    byte[] bytes = [a, b, c, 0x62];
                    Assert.Equal(WindowsRule(bytes), Decode(Utf8, bytes));
                }
            }
        }
    }

    /// <summary>The rule of docs/notepad-reference.md, written as plainly as it reads.</summary>
    private static string WindowsRule(byte[] s)
    {
        StringBuilder text = new();
        int i = 0;
        while (i < s.Length)
        {
            int need = s[i] switch
            {
                < 0x80 => 0,
                >= 0xC2 and <= 0xDF => 1,
                >= 0xE0 and <= 0xEF => 2,
                >= 0xF0 and <= 0xF4 => 3,
                _ => -1,
            };
            if (need == 0)
            {
                text.Append((char)s[i++]);
                continue;
            }

            if (need < 0)
            {
                text.Append('�');
                i++;
                continue;
            }

            int k = 1;
            bool valid = true;
            while (k <= need)
            {
                if (i + k >= s.Length || s[i + k] < 0x80 || s[i + k] > 0xBF)
                {
                    valid = false;
                    break;
                }

                bool narrow = k == 1 && ((s[i] == 0xE0 && s[i + 1] < 0xA0) || (s[i] == 0xED && s[i + 1] > 0x9F)
                    || (s[i] == 0xF0 && s[i + 1] < 0x90) || (s[i] == 0xF4 && s[i + 1] > 0x8F));
                k++;
                if (narrow)
                {
                    valid = false;
                    break;
                }
            }

            text.Append(valid ? Encoding.UTF8.GetString(s, i, k) : "�");
            i += k;
        }

        return text.ToString();
    }

    [Theory]
    [InlineData("61 C3", 1)]
    [InlineData("61 E2 82", 1)]
    [InlineData("61 F0 9F 98", 1)]
    [InlineData("61 62", 2)]
    public void Utf8_StopsBeforeASequenceCutByTheEnd_UnlessItIsTheEnd(string hex, int bytesBeforeTheCut)
    {
        byte[] bytes = Hex(hex);
        char[] chars = new char[8];
        Utf8.Decode(bytes, chars, isEnd: false, out int used, out int written);
        Assert.Equal(bytesBeforeTheCut, used);
        Assert.Equal("a", new string(chars, 0, 1));

        Utf8.Decode(bytes, chars, isEnd: true, out used, out written);
        Assert.Equal(bytes.Length, used);
        Assert.Equal(bytes.Length == 2 && bytesBeforeTheCut == 2 ? "ab" : "a�", new string(chars, 0, written));
    }

    [Fact]
    public void Decode_StopsWhenTheCharactersAreFull_NeverHalfAPair()
    {
        byte[] bytes = Hex("61 F0 9F 98 80 62");
        char[] chars = new char[2];
        Utf8.Decode(bytes, chars, isEnd: true, out int used, out int written);
        Assert.Equal(1, used);
        Assert.Equal(1, written);
    }

    [Fact]
    public void Utf8_AlignsBackToTheStartOfAFourByteSequence()
    {
        byte[] bytes = Hex("61 F0 9F 98 80 62");
        Assert.Equal(1, Utf8.AlignBack(bytes, 1));
        Assert.Equal(1, Utf8.AlignBack(bytes, 2));
        Assert.Equal(1, Utf8.AlignBack(bytes, 3));
        Assert.Equal(1, Utf8.AlignBack(bytes, 4));
        Assert.Equal(5, Utf8.AlignBack(bytes, 5));
        Assert.Equal(5, Utf8.AlignForward(bytes, 2));
        Assert.Equal(1, Utf8.AlignForward(bytes, 1));
    }

    /// <summary>Windows takes <c>E0 80</c> as one character: the second <c>80</c> starts another.</summary>
    [Fact]
    public void Utf8_AlignsByWindowsSegments()
    {
        byte[] bytes = Hex("E0 80 80 62");
        Assert.Equal(0, Utf8.AlignBack(bytes, 1));
        Assert.Equal(2, Utf8.AlignBack(bytes, 2));
        Assert.Equal(3, Utf8.AlignBack(bytes, 3));
    }

    [Fact]
    public void Utf16_AlignsBackToTheStartOfASurrogatePair()
    {
        byte[] bytes = Encoding.Unicode.GetBytes("a😀b");
        Assert.Equal(2, Utf16LE.AlignBack(bytes, 3));
        Assert.Equal(2, Utf16LE.AlignBack(bytes, 4));
        Assert.Equal(2, Utf16LE.AlignBack(bytes, 5));
        Assert.Equal(6, Utf16LE.AlignBack(bytes, 6));
        Assert.Equal(6, Utf16LE.AlignForward(bytes, 3));
    }

    [Fact]
    public void Utf16_DropsAnOddLastByte_AndKeepsALoneSurrogate()
    {
        Assert.Equal("a", Decode(Utf16LE, Hex("61 00 62")));
        Assert.Equal("a", Decode(Utf16BE, Hex("00 61 00")));
        Assert.Equal("a\uD83Db", Decode(Utf16LE, Hex("61 00 3D D8 62 00")));
    }

    [Fact]
    public void Ansi1252_ShowsTheUndefinedBytesAsTheControlCharactersOfTheSameNumber()
    {
        Assert.Equal("a\u0081\u008D\u008F\u0090\u009D", Decode(Ansi1252, Hex("61 81 8D 8F 90 9D")));
        Assert.Equal("aéb", Decode(Ansi1252, Hex("61 E9 62")));
        Assert.Equal("€", Decode(Ansi1252, Hex("80")));
    }

    [Fact]
    public void Ansi932_DecodesDoubleByteCharactersFromABoundary()
    {
        TextCodec sjis = TextCodec.For(TextEncodingKind.Ansi, 932);
        byte[] bytes = Hex("61 82 A0 0D 0A 83 41");
        Assert.Equal("aあ\r\nア", Decode(sjis, bytes));
        Assert.Equal(1, sjis.AlignBack(bytes, 2));
        Assert.Equal(3, sjis.AlignForward(bytes, 2));
        char[] chars = new char[4];
        sjis.Decode(Hex("61 82"), chars, isEnd: false, out int used, out int written);
        Assert.Equal(1, used);
        Assert.Equal(1, written);
    }

    /// <summary>
    /// What a code page cannot hold becomes the character Windows gives in its place, for every UTF-16
    /// unit, and each half of a pair a question mark: the framework's own best fit misses some 30.
    /// </summary>
    [Theory]
    [InlineData(874)]
    [InlineData(932)]
    [InlineData(936)]
    [InlineData(949)]
    [InlineData(950)]
    [InlineData(1250)]
    [InlineData(1251)]
    [InlineData(1252)]
    [InlineData(1253)]
    [InlineData(1254)]
    [InlineData(1255)]
    [InlineData(1256)]
    [InlineData(1257)]
    [InlineData(1258)]
    public void R025_EveryAnsiCodePage_EncodesEachCharacterAsWindowsDoes(int codePage)
    {
        TextCodec codec = TextCodec.Ansi(codePage);
        byte[] ours = new byte[16];
        byte[] windows = new byte[16];
        List<string> differ = [];
        for (int unit = 0; unit <= char.MaxValue; unit++)
        {
            string text = ((char)unit).ToString();
            int size = codec.Encode(text, ours);
            int expected = WideCharToMultiByte((uint)codePage, 0, text, 1, windows, windows.Length, 0, 0);
            if (size != codec.GetByteCount(text) || !ours.AsSpan(0, size).SequenceEqual(windows.AsSpan(0, expected)))
            {
                differ.Add($"U+{unit:X4}");
            }
        }

        Assert.Empty(differ);
        Assert.Equal("a??b"u8.ToArray(), ours[..codec.Encode("a\U0001F600b", ours)]);
        Assert.Equal(4, codec.GetByteCount("a\U0001F600b"));
    }

    /// <summary>
    /// The size of a text in a single-byte code page is its length, found without asking what stands
    /// in for each character: the index of what was typed counts it at every edit, 64 KiB at a time.
    /// </summary>
    [Fact]
    public void ASingleByteCodePage_CountsAByteForEachUnit_WithoutEncoding()
    {
        SingleByteCodec codec = new(CodePagesEncodingProvider.Instance.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ReplacementFallback)!);

        Assert.Throws<EncoderFallbackException>(() => codec.Encode("\u043F", new byte[1]));
        Assert.Equal(5, codec.GetByteCount("a\u043F\U0001F600b"));
    }

    [Theory]
    [InlineData("61 0D 0A 62", 1, 2)]
    [InlineData("0A", 0, 0)]
    [InlineData("61 62", -1, -1)]
    [InlineData("0D 61 0A", 0, 2)]
    public void LineBreaks_AreFoundOnTheRawBytes(string hex, int first, int last)
    {
        byte[] bytes = Hex(hex);
        Assert.Equal(first, Utf8.IndexOfLineBreak(bytes));
        Assert.Equal(last, Utf8.LastIndexOfLineBreak(bytes));
    }

    [Fact]
    public void Utf16LineBreaks_AreWholeUnits()
    {
        byte[] le = Encoding.Unicode.GetBytes("ഊa\rb\n");
        Assert.Equal(4, Utf16LE.IndexOfLineBreak(le));
        Assert.Equal(8, Utf16LE.LastIndexOfLineBreak(le));
        byte[] be = Encoding.BigEndianUnicode.GetBytes("਍a\r");
        Assert.Equal(4, Utf16BE.IndexOfLineBreak(be));
    }

    [Fact]
    public void CountChars_CountsTheCharactersThatStartBeforeTheLimit()
    {
        byte[] bytes = Hex("61 F0 9F 98 80 62");
        Assert.Equal(1, Utf8.CountChars(bytes, 1, isEnd: false, out int used));
        Assert.Equal(1, used);
        Assert.Equal(3, Utf8.CountChars(bytes, 2, isEnd: false, out used));
        Assert.Equal(5, used);
        Assert.Equal(1, Utf8.CountChars(bytes.AsSpan(0, 3), 2, isEnd: false, out used));
        Assert.Equal(1, used);
        Assert.Equal(2, Utf8.CountChars(bytes.AsSpan(0, 3), 2, isEnd: true, out used));
        Assert.Equal(3, used);
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int WideCharToMultiByte(
        uint codePage, uint flags, string text, int length, [Out] byte[] bytes, int size, nint standIn, nint standInUsed);
}
