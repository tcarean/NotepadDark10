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

using System.Windows;
using Xunit;

namespace NotepadDark10.UiTests.Desktop;

/// <summary>The real program, typed into with a real keyboard's input: outside the gate (Category=Desktop).</summary>
[Trait("Category", "Desktop")]
[Collection(OnStaThread.Name)]
public class TypingTests
{
    private const ushort Shift = 0x10;
    private const ushort Control = 0x11;
    private const ushort Enter = 0x0D;
    private const ushort Left = 0x25;
    private const ushort End = 0x23;
    private const ushort Home = 0x24;
    private const ushort Alt = 0x12;

    /// <summary>The formats of plain text, which Windows makes of one another.</summary>
    private static readonly string[] PlainText =
        [DataFormats.UnicodeText, DataFormats.Text, DataFormats.OemText, DataFormats.Locale, DataFormats.StringFormat];

    /// <summary>
    /// Types two lines, cuts the last word of the first and pastes it at the end, and reads the
    /// text back through the clipboard, whose text is put back at the end.
    /// </summary>
    [Fact]
    public void R040_TextIsTyped_Cut_AndPasted()
    {
        Assert.Equal("alpha \r\ngammabeta", Edited(input =>
        {
            input.Type("alpha beta");
            input.Press(Enter);
            input.Type("gamma");
            input.Press(0x26); // Up
            input.Press(End);
            input.Press(Left, Shift, Control);
            input.Press('X', Control);
            input.Press(End, Control);
            input.Press('V', Control);
        }));
    }

    /// <summary>A drag across the first row, from its third cell to its sixth, then Delete.</summary>
    [Fact]
    public void R040_TextIsSelectedWithTheMouse()
    {
        Assert.Equal("alta", Edited(input =>
        {
            input.Type("alpha beta");
            (int x, int y) = input.TextOrigin;
            input.Drag((x + (8 * 2) + 1, y + 9), (x + (8 * 8) + 1, y + 9));
            input.Press(0x2E); // Delete
        }));
    }

    /// <summary>
    /// Types, then cuts and pastes through the Edit menu opened with its access key: Alt+E, T
    /// cuts the last word, and Alt+E, P pastes it at the start (R-033).
    /// </summary>
    [Fact]
    public void R033_TheEditMenu_CutsAndPastes_ByItsAccessKeys()
    {
        Assert.Equal("betaalpha ", Edited(input =>
        {
            input.Type("alpha beta");
            input.Press(Left, Shift, Control);
            input.Press('E', Alt);
            input.Press('T');
            input.Press(Home);
            input.Press('E', Alt);
            input.Press('P');
        }));
    }

    /// <summary>Starts the program, does something in it, and gives its text.</summary>
    private static string Edited(Action<DesktopInput> edit)
    {
        // Only text can be put back, so a picture, files or text with its formatting, as a
        // browser or Word copies it, are not overwritten.
        string[] formats = Ui.Run(() => Clipboard.GetDataObject()?.GetFormats(autoConvert: false) ?? []);
        Assert.True(formats.All(PlainText.Contains),
            "The clipboard holds more than plain text, which the test could not put back: copy some text in Notepad, and run it again.");
        string? before = Ui.Run(ReadClipboard);
        try
        {
            // So that a failure never shows the user's own text.
            Ui.Run(Clipboard.Clear);
            using AppProcess program = AppProcess.Start();
            DesktopInput input = DesktopInput.To(program.MainWindow);
            edit(input);
            input.Press('A', Control);
            input.Press('C', Control);
            input.Settle();
            return Ui.Run(ReadClipboard) ?? string.Empty;
        }
        finally
        {
            Ui.Run(() =>
            {
                if (before is null)
                {
                    Clipboard.Clear();
                }
                else
                {
                    Clipboard.SetText(before);
                }
            });
        }
    }

    /// <summary>The clipboard's text, or null.</summary>
    private static string? ReadClipboard() =>
        Clipboard.ContainsText() ? Clipboard.GetText() : null;
}
