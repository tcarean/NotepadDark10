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

using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Shell;
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>
/// The rules by which Windows sizes a message box and the save prompt, against boxes measured on
/// 2026-12-22 (<c>docs/notepad-reference.md</c>, "Message boxes"), whose texts were <c>x</c>s, 5 px
/// each in the box's font. The fixtures, in the real font, are the UI tests'.
/// </summary>
public class BoxLayoutTests
{
    /// <summary>Each row a box Windows drew: its text, icon and buttons, and its client area, text and first button.</summary>
    [Theory]
    [InlineData(1, false, 1, 117, 101, "11,23,77,15", 27, 68)]
    [InlineData(16, false, 1, 122, 101, "11,23,81,15", 32, 68)]
    [InlineData(17, false, 1, 128, 101, "11,23,87,15", 38, 68)]
    [InlineData(18, false, 1, 132, 101, "11,23,92,15", 42, 68)]
    [InlineData(20, false, 1, 143, 101, "11,23,102,15", 53, 68)]
    [InlineData(50, false, 1, 293, 101, "11,23,252,15", 203, 68)]
    [InlineData(70, false, 1, 392, 101, "11,23,351,15", 302, 68)]
    [InlineData(100, false, 1, 407, 114, "11,23,366,28", 317, 81)]
    [InlineData(200, false, 1, 407, 127, "11,23,366,41", 317, 94)]
    [InlineData(1, true, 1, 117, 120, "62,33,27,15", 27, 88)]
    [InlineData(10, true, 1, 143, 120, "62,33,51,15", 53, 88)]
    [InlineData(50, true, 1, 342, 120, "62,33,252,15", 252, 88)]
    [InlineData(100, true, 1, 407, 120, "62,26,317,28", 317, 88)]
    [InlineData(5, false, 2, 200, 101, "11,23,159,15", 27, 68)]
    [InlineData(5, false, 3, 284, 101, "11,23,243,15", 27, 68)]
    [InlineData(50, false, 3, 293, 101, "11,23,252,15", 36, 68)]
    public void AMessageBox_IsSizedAsWindowsSizesIt(int length, bool icon, int buttons, int width, int height, string text, int buttonX, int buttonY)
    {
        MessageBoxLayout layout = MessageBoxLayout.For(Box(new string('x', length), icon, buttons), FivePixels);

        Assert.Equal((width, height), (layout.Width, layout.Height));
        Assert.Equal(text, $"{layout.Text.X},{layout.Text.Y},{layout.Text.Width},{layout.Text.Height}");
        Assert.Equal(new PixelRect(buttonX, buttonY, 75, 23), layout.Buttons[0]);
        Assert.Equal(icon ? new PixelRect(21, 23, 32, 32) : (PixelRect?)null, layout.Icon);
        Assert.Equal(buttons, layout.Buttons.Count);
    }

    /// <summary>The buttons of boxes with two and three, each rounded by itself as Windows rounds them.</summary>
    [Fact]
    public void AMessageBoxsButtons_StandWhereWindowsPutsThem()
    {
        Assert.Equal([27, 110], MessageBoxLayout.For(Box("xxxxx", icon: false, 2), FivePixels).Buttons.Select(b => b.X));
        Assert.Equal([27, 110, 194], MessageBoxLayout.For(Box("xxxxx", icon: false, 3), FivePixels).Buttons.Select(b => b.X));
        Assert.Equal([36, 119, 203], MessageBoxLayout.For(Box(new string('x', 50), icon: false, 3), FivePixels).Buttons.Select(b => b.X));
    }

    /// <summary>The heights of 1 to 8 lines, as measured, without an icon and with one.</summary>
    [Theory]
    [InlineData(1, false, 101, 15, 23)]
    [InlineData(1, true, 120, 15, 33)]
    [InlineData(2, false, 114, 28, 23)]
    [InlineData(2, true, 120, 28, 26)]
    [InlineData(3, true, 127, 41, 23)]
    [InlineData(4, false, 140, 54, 23)]
    [InlineData(5, true, 153, 67, 23)]
    [InlineData(6, false, 166, 80, 23)]
    [InlineData(7, true, 179, 93, 23)]
    [InlineData(8, false, 192, 106, 23)]
    [InlineData(40, false, 608, 522, 23)]
    public void AMessageBox_GrowsByItsLines(int lines, bool icon, int height, int textHeight, int textY)
    {
        MessageBoxLayout layout = MessageBoxLayout.For(Box(string.Join('\n', Enumerable.Repeat("line", lines)), icon, 1), FivePixels);

        Assert.Equal((lines, height, textHeight, textY), (layout.Lines.Count, layout.Height, layout.Text.Height, layout.Text.Y));
    }

    /// <summary>The prompt is 350 px wide for every path, and 21 px higher for each line.</summary>
    [Theory]
    [InlineData("a", 1, 102, 70)]
    [InlineData(@"C:\folder\folder\folder\folder\folder.txt", 2, 123, 91)]
    [InlineData(@"C:\a b c d e f g h i j k l m n o p q r s t u v w x y z a b c d e f.txt", 3, 144, 112)]
    public void TheSavePrompt_IsSizedAsWindowsSizesIt(string name, int lines, int height, int buttonY)
    {
        // 8 px a character: 41 fit in 330 px.
        SavePromptLayout layout = SavePromptLayout.For(name, s => s.Length * 8);

        Assert.Equal((lines, height), (layout.Lines.Count, layout.Height));
        Assert.Equal([new PixelRect(92, buttonY, 72, 23), new PixelRect(170, buttonY, 92, 23), new PixelRect(268, buttonY, 72, 23)], layout.Buttons);
        Assert.Equal($"Do you want to save changes to {name}?", SavePromptLayout.InstructionFor(name));
    }

    [Theory]
    [InlineData("alpha beta gamma", 10, "alpha beta|gamma")]
    [InlineData("alpha beta gamma", 9, "alpha |beta |gamma")]
    [InlineData("alpha beta  gamma", 10, "alpha beta| gamma")]
    [InlineData("alphabet", 3, "alp|hab|et")]
    [InlineData("to alphabet", 5, "to |alpha|bet")]
    [InlineData("a\n\nb", 5, "a||b")]
    [InlineData("a\n", 5, "a")]
    [InlineData("", 5, "")]
    [InlineData("ab\U0001F600c", 3, "ab|\U0001F600c")]
    [InlineData("abc", 0, "a|b|c")]
    public void AMessageBoxsText_BreaksWhereWindowsBreaksIt(string text, int max, string lines)
    {
        Assert.Equal(lines, string.Join('|', BoxText.Wrap(text, max, s => s.Length, shorten: false)));
    }

    /// <summary>A path is shortened before its name when more than three characters go, else at its end.</summary>
    [Theory]
    [InlineData(@"C:\folder\name.txt", 18, @"C:\folder\name.txt")]
    [InlineData(@"C:\folder\name.txt", 17, @"C:\fo...\name.txt")]
    [InlineData(@"C:\folder\name.txt", 16, @"C:\f...\name.txt")]
    [InlineData(@"C:\folder\name.txt", 12, @"...\name.txt")]
    [InlineData(@"C:\folder\name.txt", 10, @"...\nam...")]
    [InlineData(@"C:\name.txt", 9, @"C:\nam...")]
    [InlineData("name.txt", 6, "nam...")]
    public void APathTooWide_IsShortenedAsWindowsShortensIt(string path, int max, string drawn)
    {
        Assert.Equal(drawn, BoxText.ShortenPath(path, max, s => s.Length));
    }

    /// <summary>With dots narrower than letters fewer than four characters can be enough, and then the end is cut.</summary>
    [Fact]
    public void APathThatWouldLoseThreeCharactersOrFewer_LosesItsEnd()
    {
        Assert.Equal(@"C:\folder\name.t...", BoxText.ShortenPath(@"C:\folder\name.txt", 34, s => s.Sum(c => c == '.' ? 1 : 2)));
        Assert.Equal(@"C:\fold...\name.txt", BoxText.ShortenPath(@"C:\folderxy\name.txt", 34, s => s.Sum(c => c == '.' ? 1 : 2)));
    }

    [Fact]
    public void ThePromptsInstruction_GoesOnAfterAWordItShortened()
    {
        Assert.Equal(["to ", @"C:\...\name", "and on"], BoxText.Wrap(@"to C:\long-folder\name and on", 11, s => s.Length, shorten: true));
    }

    /// <summary>What Esc and the close button answer.</summary>
    [Fact]
    public void Esc_AnswersCancel_OrTheOnlyButton()
    {
        Assert.Equal(MessageButton.Ok, Messages.NotEnoughMemory().EscapeAnswer);
        Assert.Equal(MessageButton.Cancel, Messages.LosesUnicode("p").EscapeAnswer);
        Assert.Equal(MessageButton.Cancel, Messages.CreateNewFile("p").EscapeAnswer);
    }

    /// <summary>The caption, icon and buttons of each message, as measured, the program's name in Notepad's place (R-003).</summary>
    [Fact]
    public void EachMessage_HasNotepadsCaptionIconAndButtons()
    {
        const string program = "Notepad Dark for Windows 10";
        (Message Message, string Caption, MessageIcon Icon, string Buttons)[] measured =
        [
            (Messages.CreateNewFile("p"), program, MessageIcon.Warning, "&Yes &No Cancel"),
            (Messages.CannotFind("zzz"), program, MessageIcon.Information, "OK"),
            (Messages.NotEnoughMemory(), program, MessageIcon.Warning, "OK"),
            (Messages.FileTooLarge("p"), program, MessageIcon.Warning, "OK"),
            (Messages.NoPermission("p"), program, MessageIcon.Warning, "OK"),
            (Messages.LosesUnicode("p"), program, MessageIcon.Warning, "OK Cancel"),
            (Messages.LineBeyondTheEnd(), program + " - Goto Line", MessageIcon.None, "OK"),
            (Messages.CannotOpen("p"), program, MessageIcon.Warning, "OK"),
            (Messages.CannotCreate("p"), program, MessageIcon.Warning, "OK"),
            (Messages.InvalidFileName(), program, MessageIcon.Warning, "OK"),
            (Messages.TooMuchTextToWrap(), program, MessageIcon.Warning, "OK"),
        ];

        Assert.All(measured, m => Assert.Equal(
            (m.Caption, m.Icon, m.Buttons),
            (m.Message.Caption, m.Message.Icon, string.Join(' ', m.Message.Buttons.Select(Message.TextOf)))));
        Assert.Equal("Cannot find \"zzz\"", Messages.CannotFind("zzz").Text);
    }

    /// <summary>A message with an icon or without, and 1 to 3 buttons.</summary>
    private static Message Box(string text, bool icon, int buttons) =>
        new("caption", text, icon ? MessageIcon.Warning : MessageIcon.None, [.. Enumerable.Repeat(MessageButton.Ok, buttons)]);

    /// <summary>The width of a text of <c>x</c>s in Segoe UI 11 px.</summary>
    private static int FivePixels(string text) => text.Length * 5;
}
