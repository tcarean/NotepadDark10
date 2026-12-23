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

using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>What the command line asks for, read as Notepad reads it (R-023, R-072).</summary>
public class CommandLineTests
{
    private const string Program = @"""C:\Program Files\Notepad Dark\NotepadDark10.exe""";

    [Theory]
    [InlineData(Program)]
    [InlineData(Program + " \t ")]
    [InlineData(@"C:\NotepadDark10.exe")]
    [InlineData("")]
    public void R023_NoArgument_AsksForNothing(string line)
    {
        Assert.Equal(new StartRequest(StartAction.None), CommandLine.Parse(line));
    }

    /// <summary>R-023's example, a path with spaces and no quotes; every space of it is kept.</summary>
    [Theory]
    [InlineData(Program + @" C:\My Notes\a b.txt", @"C:\My Notes\a b.txt")]
    [InlineData(@"C:\NotepadDark10.exe C:\My Notes\a b.txt", @"C:\My Notes\a b.txt")]
    [InlineData(Program + "\t  a  b.txt  ", "a  b.txt  ")]
    [InlineData(Program + @" C:\a ""b.txt""", @"C:\a ""b.txt""")]
    public void R023_TheRestOfTheLine_IsOnePath(string line, string path)
    {
        Assert.Equal(new StartRequest(StartAction.Open, path), CommandLine.Parse(line));
    }

    [Theory]
    [InlineData(@" ""C:\My Notes\a b.txt""")]
    [InlineData(@" 'C:\My Notes\a b.txt'")]
    [InlineData(@" ""C:\My Notes\a b.txt"" ""and more""")]
    [InlineData(@" ""C:\My Notes\a b.txt")]
    public void R023_BetweenQuotes_IsThePath_AndNothingAfterThem(string arguments)
    {
        Assert.Equal(new StartRequest(StartAction.Open, @"C:\My Notes\a b.txt", IsQuoted: true), CommandLine.Parse(Program + arguments));
    }

    /// <summary>The switches before the path, in either case, with a space after them or without.</summary>
    [Theory]
    [InlineData(@" /a C:\Notes\u8.txt", TextEncodingKind.Ansi)]
    [InlineData(@" /A   C:\Notes\u8.txt", TextEncodingKind.Ansi)]
    [InlineData(@" /aC:\Notes\u8.txt", TextEncodingKind.Ansi)]
    [InlineData(@" /w C:\Notes\u8.txt", TextEncodingKind.Utf16LE)]
    [InlineData(@" /W C:\Notes\u8.txt", TextEncodingKind.Utf16LE)]
    public void R072_TheSwitchesAAndW_GiveTheEncoding(string arguments, TextEncodingKind encoding)
    {
        Assert.Equal(new StartRequest(StartAction.Open, @"C:\Notes\u8.txt", Encoding: encoding), CommandLine.Parse(Program + arguments));
    }

    [Fact]
    public void R072_OnlyOneSwitch_BeforeThePath_IsOne()
    {
        Assert.Equal(new StartRequest(StartAction.None), CommandLine.Parse(Program + " /a "));
        Assert.Equal(new StartRequest(StartAction.Open, "/w u8.txt", Encoding: TextEncodingKind.Ansi), CommandLine.Parse(Program + " /a /w u8.txt"));
        Assert.Equal(new StartRequest(StartAction.Open, "u8.txt /a"), CommandLine.Parse(Program + " u8.txt /a"));
        Assert.Equal(
            new StartRequest(StartAction.Open, "u 8.txt", IsQuoted: true, TextEncodingKind.Utf16LE), CommandLine.Parse(Program + " /w \"u 8.txt\""));
    }

    /// <summary>The commands Windows runs to print a text file, and a <c>/p</c> with nothing to print, which is a path as in Notepad.</summary>
    [Fact]
    public void R023_PAndPt_AskForPrinting()
    {
        Assert.Equal(new StartRequest(StartAction.Print, @"C:\a b.txt"), CommandLine.Parse(Program + @" /p C:\a b.txt"));
        Assert.Equal(
            new StartRequest(StartAction.Print, "a.txt", IsQuoted: true, TextEncodingKind.Ansi), CommandLine.Parse(Program + " /a /P \"a.txt\""));
        Assert.Equal(
            new StartRequest(StartAction.PrintTo, @"C:\a b.txt", IsQuoted: true, Printer: "HP Laser"),
            CommandLine.Parse(Program + @" /pt ""C:\a b.txt"" ""HP Laser"" ""driver"" ""port:"""));
        Assert.Equal(new StartRequest(StartAction.Open, "/p"), CommandLine.Parse(Program + " /p"));
        Assert.Equal(new StartRequest(StartAction.Open, "/pt \"a.txt\" HP"), CommandLine.Parse(Program + " /pt \"a.txt\" HP"));
    }
}
