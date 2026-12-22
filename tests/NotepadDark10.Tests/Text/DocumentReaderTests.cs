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
/// <see cref="DocumentReader"/>: reading forward and backward across pieces, lines, the caret
/// stops stage 01 measured, and the answers that wait for the scan.
/// </summary>
public class DocumentReaderTests
{
    private static TextDocument Doc(string text, TextEncodingKind kind = TextEncodingKind.Utf8, bool scan = true)
    {
        TextCodec codec = TextCodec.For(kind, 1252);
        int mark = kind == TextEncodingKind.Utf16LE ? 2 : 0;
        byte[] body = new byte[codec.GetByteCount(text)];
        codec.Encode(text, body);
        byte[] bytes = mark == 0 ? body : [0xFF, 0xFE, .. body];
        FileText file = new(new MemoryByteSource(bytes), codec, kind, mark);
        if (scan)
        {
            file.Scan(long.MaxValue);
        }

        return TextDocument.FromFile(file, path: null, 1252);
    }

    /// <summary>The same text with its middle typed: a file piece, an add piece, a file piece.</summary>
    private static TextDocument Split(string before, string typed, string after)
    {
        TextDocument doc = Doc(before + after);
        return doc.Replace(Encoding.UTF8.GetByteCount(before), 0, typed);
    }

    private static string Read(DocumentReader reader, long offset, int count, out long end)
    {
        char[] chars = new char[count];
        int n = reader.ReadChars(offset, chars, out end);
        return new string(chars, 0, n);
    }

    /// <summary>The end of a line longer than a chunk is the same whether the index gives it or a read along the line finds it.</summary>
    [Theory]
    [InlineData("\r\n", TextEncodingKind.Utf8)]
    [InlineData("\n", TextEncodingKind.Utf8)]
    [InlineData("\r", TextEncodingKind.Utf8)]
    [InlineData("\r\n", TextEncodingKind.Utf16LE)]
    [InlineData("", TextEncodingKind.Utf8)]
    public void LineEnd_OfALongLine_IsTheSameFromTheIndex(string lineBreak, TextEncodingKind kind)
    {
        string text = "first\r\n" + new string('é', 100_000) + "e\u0301" + lineBreak + (lineBreak.Length > 0 ? "next" : string.Empty);
        long expected = new DocumentReader(Doc(text, kind, scan: false)).LineEnd(20);
        Assert.Equal(expected, new DocumentReader(Doc(text, kind)).LineEnd(20));
        long start = kind == TextEncodingKind.Utf8 ? 7 : 14;
        Assert.Equal(start + Encoding.GetEncoding(kind == TextEncodingKind.Utf8 ? "utf-8" : "utf-16").GetByteCount(text.AsSpan(7, 100_002)), expected);
    }

    /// <summary>A CR in the file and an LF typed after it are one break for the index too.</summary>
    [Fact]
    public void LineEnd_OfALongLine_BeforeACrAndATypedLf_IsTheCr()
    {
        string line = new('a', 100_000);
        TextDocument doc = Doc(line + "\rnext").Replace(100_001, 0, "\n");
        Assert.Equal(100_000, new DocumentReader(doc).LineEnd(5));
    }

    [Fact]
    public void ReadChars_GoesAcrossPieces()
    {
        TextDocument doc = Split("ab\r", "\nпр", "ив😀");
        DocumentReader reader = new(doc);
        Assert.Equal("ab\r\nприв😀", Read(reader, 0, 64, out long end));
        Assert.Equal(doc.Length, end);
        Assert.Equal("ab\r\n", Read(reader, 0, 4, out end));
        Assert.Equal(4, end);
    }

    [Fact]
    public void ReadCharsBack_GoesAcrossPieces()
    {
        TextDocument doc = Split("ab\r", "\nпр", "ив😀");
        DocumentReader reader = new(doc);
        char[] chars = new char[5];
        int n = reader.ReadCharsBack(doc.Length, chars, out long start);
        Assert.Equal("ив😀", new string(chars, 0, n)[^4..]);
        Assert.Equal("р", new string(chars, 0, n)[..1]);
        Assert.Equal(doc.Length - 4 - Encoding.UTF8.GetByteCount("ив") - 1, start);
    }

    [Fact]
    public void Lines_EndAtEveryCrLfLfAndCr()
    {
        TextDocument doc = Doc("a\r\nbb\ncc\rd");
        DocumentReader reader = new(doc);
        Assert.Equal(0, reader.LineStart(1));
        Assert.Equal(1, reader.LineEnd(0));
        Assert.Equal(3, reader.NextLineStart(0));
        Assert.Equal(3, reader.LineStart(5));
        Assert.Equal(5, reader.LineEnd(3));
        Assert.Equal(6, reader.NextLineStart(3));
        Assert.Equal(8, reader.LineEnd(6));
        Assert.Equal(9, reader.NextLineStart(6));
        Assert.Equal(10, reader.LineEnd(9));
        Assert.Equal(10, reader.NextLineStart(9));
        Assert.True(reader.TryGetLineCount(out long count));
        Assert.Equal(4, count);
    }

    [Fact]
    public void ACrTypedBeforeAnLfInTheFile_EndsOneLine()
    {
        TextDocument doc = Split("a", "\r", "\nb");
        DocumentReader reader = new(doc);
        Assert.Equal(3, reader.NextLineStart(0));
        Assert.Equal(3, reader.LineStart(4));
        Assert.True(reader.TryGetLineStart(2, out long second));
        Assert.Equal(3, second);
        Assert.True(reader.TryGetLineNumber(3, out long line));
        Assert.Equal(2, line);
    }

    [Theory]
    [InlineData("éx", 0, 3)]
    [InlineData("😀x", 0, 4)]
    [InlineData("\r\nx", 0, 2)]
    [InlineData("ab", 0, 1)]
    [InlineData("ab", 2, 2)]
    public void NextCaretStop_StepsOverWhatNotepadStepsOver(string text, long from, long expected)
    {
        Assert.Equal(expected, new DocumentReader(Doc(text)).NextCaretStop(from));
    }

    [Theory]
    [InlineData("xé", 4, 1)]
    [InlineData("x😀", 5, 1)]
    [InlineData("x\r\n", 3, 1)]
    [InlineData("ab", 0, 0)]
    public void PreviousCaretStop_StepsOverWhatNotepadStepsOver(string text, long from, long expected)
    {
        Assert.Equal(expected, new DocumentReader(Doc(text)).PreviousCaretStop(from));
    }

    [Fact]
    public void CaretStops_WorkInUtf16Too()
    {
        // Positions in a UTF-16 file are its bytes after the mark: a 0, 😀 2, CR 6, LF 8, b 10.
        DocumentReader reader = new(Doc("a😀\r\nb", TextEncodingKind.Utf16LE));
        Assert.Equal(2, reader.NextCaretStop(0));
        Assert.Equal(6, reader.NextCaretStop(2));
        Assert.Equal(10, reader.NextCaretStop(6));
        Assert.Equal(12, reader.NextCaretStop(10));
        Assert.Equal(10, reader.PreviousCaretStop(12));
        Assert.Equal(6, reader.PreviousCaretStop(10));
        Assert.Equal(2, reader.PreviousCaretStop(6));
    }

    [Fact]
    public void CountChars_AndOffsetOfColumn_AgreeWithTheText()
    {
        TextDocument doc = Split("ab\r\nпр", "😀", "ив");
        DocumentReader reader = new(doc);
        long lineStart = reader.LineStart(doc.Length);
        Assert.Equal(4, lineStart);
        Assert.Equal(6, reader.CountChars(lineStart, doc.Length));
        long column3 = reader.OffsetOfColumn(lineStart, 2);
        Assert.Equal(8, column3);
        Assert.Equal(10, reader.OffsetOfColumn(lineStart, 4));
        Assert.Equal(doc.Length, reader.OffsetOfColumn(lineStart, 100));
    }

    [Fact]
    public void BehindAScanStoppedHalfWay_LineNumbersAreNotKnownYet()
    {
        StringBuilder text = new();
        for (int i = 0; i < 20_000; i++)
        {
            text.Append("line ").Append(i).Append("\r\n");
        }

        TextDocument doc = Doc(text.ToString(), scan: false);
        doc.File!.Scan(SourceIndex.BlockSize);
        DocumentReader reader = new(doc);
        Assert.True(reader.TryGetLineNumber(1000, out long early));
        Assert.True(early > 1);
        Assert.False(reader.TryGetLineNumber(doc.Length - 2, out _));
        Assert.False(reader.TryGetLineCount(out _));
        Assert.False(reader.TryGetLineStart(19_000, out _));
        Assert.True(reader.TryGetLineStart(10, out long tenth));
        Assert.Equal(reader.LineStart(tenth), tenth);
        Assert.Equal("line 19999".Length, reader.CountChars(reader.LineStart(doc.Length - 3), doc.Length - 2));

        doc.File.Scan(long.MaxValue);
        Assert.True(reader.TryGetLineCount(out long count));
        Assert.Equal(20_001, count);
        Assert.True(reader.TryGetLineNumber(doc.Length - 2, out long last));
        Assert.Equal(20_000, last);
    }

    /// <summary>A document over raw bytes in a code page, scanned whole.</summary>
    private static TextDocument Raw(byte[] bytes, int codePage, TextEncodingKind kind = TextEncodingKind.Ansi, int mark = 0)
    {
        FileText file = new(new MemoryByteSource(bytes), TextCodec.For(kind, codePage), kind, mark);
        file.Scan(long.MaxValue);
        return TextDocument.FromFile(file, path: null, codePage);
    }

    [Fact]
    public void ReadCharsBack_StopsAtAPairThatDoesNotFit_WithoutReadingTheEarlierPieces()
    {
        // The typed text is 33 code units after the file's first byte; 32 are asked for, so the
        // pair before the 31 letters does not fit and the read stops there.
        TextDocument doc = Raw("YZWQRS"u8.ToArray(), 1252, TextEncodingKind.Utf8).Replace(1, 0, "😀" + new string('a', 31));
        DocumentReader reader = new(doc);
        char[] chars = new char[32];
        int n = reader.ReadCharsBack(34, chars, out long start);
        Assert.Equal(new string('a', 31), new string(chars, 0, n));
        Assert.Equal(3, start);

        TextDocument one = Raw("Y"u8.ToArray(), 1252, TextEncodingKind.Utf8).Replace(1, 0, "😀" + new string('a', 31));
        Assert.Equal(33, new DocumentReader(one).PreviousCaretStop(34));
    }

    [Fact]
    public void DoubleByteCodePage_CaretStopsWorkOnALineLongerThanTheReadBuffer()
    {
        byte[] bytes = [0x82, 0xA0, .. Enumerable.Repeat((byte)'A', 100_000)];
        DocumentReader reader = new(Raw(bytes, 932));
        Assert.Equal(100_001, reader.PreviousCaretStop(100_002));
        Assert.Equal(2, reader.PreviousCaretStop(3));
        Assert.Equal(0, reader.PreviousCaretStop(2));
        Assert.Equal(2, reader.NextCaretStop(0));
    }

    [Fact]
    public void DoubleByteCodePage_ALineBreakAfterALeadByteIsItsTrailByte_AsWindowsDecodesIt()
    {
        // Windows' MultiByteToWideChar (code page 932) decodes 41 E9 0A 62 as A, U+30FB, b: the
        // LF is the trail byte of E9, so the text is one line.
        TextDocument doc = Raw([0x41, 0xE9, 0x0A, 0x62], 932);
        DocumentReader reader = new(doc);
        Assert.Equal(3, Read(reader, 0, 16, out _).Length);
        Assert.DoesNotContain('\n', Read(reader, 0, 16, out _));
        Assert.True(reader.TryGetLineCount(out long lines));
        Assert.Equal(1, lines);
        Assert.Equal(4, reader.LineEnd(0));
        Assert.Equal(0, reader.LineStart(4));
        Assert.Equal(3, reader.NextCaretStop(1));
        Assert.Null(doc.File!.FirstLineEnding);

        // 63 61 66 E9 0D 0A 62: E9 0D is one character, the LF a line break of its own.
        TextDocument cafe = Raw([0x63, 0x61, 0x66, 0xE9, 0x0D, 0x0A, 0x62], 932);
        DocumentReader cafeReader = new(cafe);
        Assert.True(cafeReader.TryGetLineCount(out long cafeLines));
        Assert.Equal(2, cafeLines);
        Assert.Equal(5, cafeReader.LineEnd(0));
        Assert.Equal(6, cafeReader.LineStart(7));
        Assert.True(cafeReader.TryGetLineStart(2, out long second));
        Assert.Equal(6, second);
        Assert.Equal(6, cafeReader.CountChars(0, 7));
        Assert.Equal(LineEnding.Lf, cafe.File!.FirstLineEnding);

        // A pair whose trail byte is CR does not join an LF typed after it into one break.
        TextDocument typed = Raw([0x41, 0xE9, 0x0D], 932).Replace(3, 0, "\n");
        Assert.True(new DocumentReader(typed).TryGetLineCount(out long typedLines));
        Assert.Equal(2, typedLines);
    }

    [Fact]
    public void DoubleByteCodePage_APairCutByTheReadBuffer_HidesNoLineBreak()
    {
        // The pair E9 0A starts on the last byte of a 64 KiB read.
        byte[] bytes = [.. Enumerable.Repeat((byte)'A', (64 * 1024) - 1), 0xE9, 0x0A, 0x62];
        TextDocument doc = Raw(bytes, 932);
        DocumentReader reader = new(doc);
        Assert.Equal(doc.Length, reader.LineEnd(0));
        Assert.Equal(0, reader.LineStart(doc.Length));
        Assert.True(reader.TryGetLineCount(out long lines));
        Assert.Equal(1, lines);
        Assert.False(reader.TryGetLineStart(2, out _));
    }

    [Fact]
    public void Utf16FileOfOddSize_LinesStayOnTheUnitGrid()
    {
        // A 0, LF 2, B 4, the odd last byte 6; the text ends at 7.
        DocumentReader reader = new(Raw([0xFF, 0xFE, 0x41, 0x00, 0x0A, 0x00, 0x42, 0x00, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2));
        Assert.Equal(4, reader.LineStart(7));
        Assert.Equal(4, reader.LineStart(6));

        // A CR before the odd byte and an LF typed after it: the text reads A CR LF, as Notepad,
        // which drops the odd byte, shows it, so they are one break for the index, the lines and
        // the caret alike.
        TextDocument doc = Raw([0xFF, 0xFE, 0x41, 0x00, 0x0D, 0x00, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(5, 0, "\n");
        DocumentReader typed = new(doc);
        Assert.Equal("A\r\n", Read(typed, 0, 16, out _));
        Assert.True(typed.TryGetLineCount(out long lines));
        Assert.Equal(2, lines);
        Assert.Equal(6, typed.NextLineStart(0));
        Assert.True(typed.TryGetLineStart(2, out long second));
        Assert.Equal(6, second);
        Assert.Equal(6, typed.LineStart(6));
        Assert.True(typed.TryGetLineNumber(6, out long secondNumber));
        Assert.Equal(2, secondNumber);
        Assert.Equal(6, typed.NextCaretStop(2));
    }

    [Fact]
    public void Utf16FileOfOddSize_TheOddByteInAPieceOfItsOwnStaysBetweenACrAndItsLf()
    {
        // A 0, CR typed 2, the odd byte 3, LF typed 4.
        TextDocument typed = Raw([0xFF, 0xFE, 0x41, 0x00, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(2, 0, "\r");
        typed = typed.Replace(4, 0, "\n");
        AssertOneBreak(new DocumentReader(typed), 5);

        // A 0, CR 2, X removed, the odd byte 4, LF typed 5.
        TextDocument removed = Raw([0xFF, 0xFE, 0x41, 0x00, 0x0D, 0x00, 0x58, 0x00, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(7, 0, "\n");
        removed = removed.Replace(4, 2, "");
        AssertOneBreak(new DocumentReader(removed), 6);

        static void AssertOneBreak(DocumentReader reader, long secondLine)
        {
            Assert.Equal("A\r\n", Read(reader, 0, 16, out _));
            Assert.True(reader.TryGetLineCount(out long lines));
            Assert.Equal(2, lines);
            Assert.True(reader.TryGetLineStart(2, out long second));
            Assert.Equal(secondLine, second);
            Assert.Equal(secondLine, reader.NextLineStart(0));
            Assert.True(reader.TryGetLineNumber(secondLine, out long number));
            Assert.Equal(2, number);
        }
    }

    [Fact]
    public void Utf16FileOfOddSize_RandomEdits_IndexAndReaderAgreeWithTheText()
    {
        string[] typed = ["a", "\r", "\n", "\r\n", "😀"];
        for (int seed = 0; seed < 300; seed++)
        {
            Random random = new(seed);
            List<byte> bytes = [0xFF, 0xFE];
            int units = random.Next(0, 12);
            for (int i = 0; i < units; i++)
            {
                char c = "A\r\n"[random.Next(3)];
                bytes.Add((byte)c);
                bytes.Add(0);
            }

            bytes.Add(0x0D);
            TextDocument doc = Raw([.. bytes], 1252, TextEncodingKind.Utf16LE, mark: 2);
            for (int edit = 0; edit < 12; edit++)
            {
                List<long> stops = CaretStops(new DocumentReader(doc));
                long from = stops[random.Next(stops.Count)];
                long to = random.Next(3) == 0 ? stops[random.Next(stops.IndexOf(from), stops.Count)] : from;
                doc = doc.Replace(from, to - from, random.Next(4) == 0 ? "" : typed[random.Next(typed.Length)]);
                AssertAgree(new DocumentReader(doc), $"seed {seed}, edit {edit}");
            }
        }

        static List<long> CaretStops(DocumentReader reader)
        {
            List<long> stops = [0];
            while (stops[^1] < reader.Document.Length)
            {
                stops.Add(reader.NextCaretStop(stops[^1]));
            }

            return stops;
        }

        static void AssertAgree(DocumentReader reader, string where)
        {
            char[] chars = new char[4096];
            string text = new(chars, 0, reader.ReadChars(0, chars, out _));
            int breaks = text.Replace("\r\n", "\n", StringComparison.Ordinal).Count(c => c is '\r' or '\n');
            Assert.True(reader.TryGetLineCount(out long lines), where);
            Assert.True(breaks + 1 == lines, $"{where}: {breaks + 1} lines in the text, {lines} counted");
            long start = 0;
            for (long line = 2; line <= lines; line++)
            {
                long next = reader.NextLineStart(start);
                Assert.True(reader.TryGetLineStart(line, out long indexed), where);
                Assert.True(next == indexed, $"{where}: line {line} starts at {next} for the reader, {indexed} for the index");
                Assert.True(reader.TryGetLineNumber(next, out long number), where);
                Assert.True(number == line, $"{where}: line {line} numbered {number}");
                start = next;
            }
        }
    }

    [Fact]
    public void Utf16FileOfOddSize_APairTheOddByteSplitsIsNotCutByAColumn()
    {
        // A 0, a high surrogate 2, the odd byte 4; the low surrogate pasted at 5.
        TextDocument doc = Raw([0xFF, 0xFE, 0x41, 0x00, 0x3D, 0xD8, 0x00], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(5, 0, "\uDE00");
        Assert.Equal(2, new DocumentReader(doc).OffsetOfColumn(0, 2));

        // The column lands before the odd byte: A 0, a high surrogate 2, X removed, the odd byte 4,
        // the low surrogate pasted at 5.
        TextDocument before = Raw([0xFF, 0xFE, 0x41, 0x00, 0x3D, 0xD8, 0x58, 0x00, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(4, 2, "");
        before = before.Replace(5, 0, "\uDE00");
        Assert.Equal(2, new DocumentReader(before).OffsetOfColumn(0, 2));

        // Both halves typed: the high surrogate 0, the odd byte 1, the low surrogate 2.
        TextDocument typed = Raw([0xFF, 0xFE, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(0, 0, "\uD83D");
        typed = typed.Replace(2, 0, "\uDE00");
        Assert.Equal(0, new DocumentReader(typed).OffsetOfColumn(0, 1));
    }

    [Fact]
    public void Utf16FileOfOddSize_AUnitIsNeverReadAcrossTheOddByte()
    {
        // A 0, B 2, the odd byte D8 4; a lone low surrogate and c pasted at 5.
        TextDocument doc = Raw([0xFF, 0xFE, 0x41, 0x00, 0x42, 0x00, 0xD8], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(5, 0, "\uDC00c");
        Assert.Equal(5, new DocumentReader(doc).OffsetOfColumn(0, 2));
    }

    [Fact]
    public void DoubleByteCodePage_LineStartOnALongLineTakesLinearTime()
    {
        // 16 MiB of pairs on one line: 1.5 s when each read walked the whole run back, a few ms now.
        byte[] bytes = new byte[16 * 1024 * 1024];
        for (int i = 0; i < bytes.Length; i += 2)
        {
            bytes[i] = 0xB0;
            bytes[i + 1] = 0xA1;
        }

        DocumentReader reader = new(Raw(bytes, 936));
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(0, reader.LineStart(bytes.Length));
        Assert.True(watch.ElapsedMilliseconds < 500, $"LineStart took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Utf16FileOfOddSize_TheOddByteIsReadAsNoUnit()
    {
        // A 0, CR 2, LF 4, the odd byte 6.
        DocumentReader crlf = new(Raw([0xFF, 0xFE, 0x41, 0x00, 0x0D, 0x00, 0x0A, 0x00, 0x1A], 1252, TextEncodingKind.Utf16LE, mark: 2));
        Assert.True(crlf.TryGetLineStart(2, out long second));
        Assert.Equal(6, second);

        // A 0, CR 2, the odd byte 4.
        TextDocument cut = Raw([0xFF, 0xFE, 0x41, 0x00, 0x0D, 0x00, 0x0A], 1252, TextEncodingKind.Utf16LE, mark: 2);
        DocumentReader cutReader = new(cut);
        Assert.Equal(4, cutReader.NextLineStart(0));
        Assert.True(cutReader.TryGetLineStart(2, out long cutSecond));
        Assert.Equal(4, cutSecond);
        Assert.Equal(4, cutReader.LineStart(5));
        Assert.Equal(6, new DocumentReader(cut.Replace(4, 0, "xy")).OffsetOfColumn(4, 2));
    }

    [Fact]
    public void Utf16FileOfOddSize_ReadingBackPassesAPieceOfTheOddByteAlone()
    {
        // A 0, CR 2, x typed at 4, the odd byte 5.
        TextDocument doc = Raw([0xFF, 0xFE, 0x41, 0x00, 0x0D, 0x00, 0x43], 1252, TextEncodingKind.Utf16LE, mark: 2).Replace(4, 0, "x");
        DocumentReader reader = new(doc);
        char[] chars = new char[32];
        int n = reader.ReadCharsBack(6, chars, out long start);
        Assert.Equal("A\rx", new string(chars, 0, n));
        Assert.Equal(0, start);
        Assert.Equal(4, reader.PreviousCaretStop(6));
    }

    [Fact]
    public void DoubleByteCodePage_LineStartFindsBreaksAcrossLongRunsOfLeadBytes()
    {
        // An LF, then 200,000 pairs: the line starts after the LF.
        byte[] pairs = [0x41, 0x0A, .. Enumerable.Range(0, 400_000).Select(i => (byte)(i % 2 == 0 ? 0xB0 : 0xA1))];
        DocumentReader reader = new(Raw(pairs, 936));
        Assert.Equal(2, reader.LineStart(pairs.Length));

        // An odd run of lead bytes longer than two reads makes the LF after it a trail byte.
        byte[] odd = [0x41, .. Enumerable.Repeat((byte)0xB0, (2 * 65_536) + 1), 0x0A, 0x62];
        DocumentReader oddReader = new(Raw(odd, 936));
        Assert.Equal(0, oddReader.LineStart(odd.Length));
        Assert.True(oddReader.TryGetLineCount(out long lines));
        Assert.Equal(1, lines);
    }

    [Fact]
    public void OffsetOfColumn_NeverFallsBetweenTheHalvesOfAPairTypedInTwo()
    {
        // The high surrogate fills the add buffer's first 64 KiB block; the low one starts the next.
        TextDocument doc = TextDocument.CreateEmpty(1252);
        doc = doc.Replace(0, 0, new string('a', 32_767));
        doc = doc.Replace(doc.Length, 0, "\uD83D");
        doc = doc.Replace(doc.Length, 0, "\uDE00");
        doc = doc.Replace(doc.Length, 0, "b");
        Assert.Equal(32_767, new DocumentReader(doc).OffsetOfColumn(0, 32_768));
    }
}
