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

using System.Text.Json;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using NotepadDark10.App.Windows;
using NotepadDark10.Core.Shell;
using Xunit;

namespace NotepadDark10.UiTests.Windows;

/// <summary>
/// The message boxes and the save prompt, built on the STA thread and never shown, against the
/// fixtures of Notepad's, in the real font: each part within 2 px (R-006).
/// </summary>
[Collection(OnStaThread.Name)]
public class BoxWindowTests
{
    /// <summary>How far a rectangle may be from Notepad's (R-006).</summary>
    private const double Tolerance = 2;

    /// <summary>Every message box measured: with a short and a long path, without an icon, with one to three buttons.</summary>
    [Theory]
    [InlineData("msg-2-short-path", MessageIcon.Warning)]
    [InlineData("msg-2-long-path", MessageIcon.Warning)]
    [InlineData("msg-6", MessageIcon.Information)]
    [InlineData("msg-8", MessageIcon.Warning)]
    [InlineData("msg-26", MessageIcon.Warning)]
    [InlineData("msg-27", MessageIcon.Warning)]
    [InlineData("msg-31", MessageIcon.None)]
    [InlineData("msg-font-size", MessageIcon.Information)]
    [InlineData("msg-invalid-name", MessageIcon.Warning)]
    [InlineData("msg-sharing-violation", MessageIcon.Warning)]
    public void R006_AMessageBox_IsLaidOutAsNotepads(string name, MessageIcon icon)
    {
        JsonElement fixture = Fixtures.Read($"notepad-{name}.json");
        JsonElement[] controls = [.. fixture.GetProperty("controls").EnumerateArray()];
        JsonElement[] buttons = [.. controls.Where(c => c.GetProperty("class").GetString() == "Button")];
        JsonElement text = controls.Single(c => c.GetProperty("id").GetInt32() == 65535);
        Message message = new(
            fixture.GetProperty("title").GetString()!,
            text.GetProperty("text").GetString()!.Replace("\r\n", "\n", StringComparison.Ordinal),
            icon,
            [.. buttons.Select(b => ButtonOf(b.GetProperty("text").GetString()!))]);

        Ui.Run(() =>
        {
            MessageBoxWindow window = new(message);
            Lay(window.Root);

            Rect client = new(default, Fixtures.Size(fixture.GetProperty("clientSize")));
            Near(client, new Rect(window.Root.RenderSize), "client area");
            Near(Fixtures.RectOf(text), RectOf(window.Text, window.Root), "text");
            if (icon != MessageIcon.None)
            {
                Near(Fixtures.RectOf(controls.Single(c => c.GetProperty("id").GetInt32() == 20)), RectOf(window.IconImage!, window.Root), "icon");
            }

            Assert.Equal(buttons.Length, window.Buttons.Count);
            for (int i = 0; i < buttons.Length; i++)
            {
                Near(Fixtures.RectOf(buttons[i]), RectOf(window.Buttons[i], window.Root), $"button {i}");
                Assert.Equal(MainWindow.ToAccessText(buttons[i].GetProperty("text").GetString()!), window.Buttons[i].Content);
            }

            Assert.Equal(message.Caption, window.Title);
            Assert.Equal(message.Text, NameOf(window.Text));
        });
    }

    [Theory]
    [InlineData("save-prompt-untitled")]
    [InlineData("save-prompt")]
    public void R006_TheSavePrompt_IsLaidOutAsNotepads(string name)
    {
        JsonElement fixture = Fixtures.Read($"notepad-{name}.json");
        JsonElement[] buttons = [.. fixture.GetProperty("controls").EnumerateArray().Where(c => c.GetProperty("class").GetString() == "Button")];
        JsonElement instruction = fixture.GetProperty("uiaElements").EnumerateArray().Single(e => e.GetProperty("automationId").GetString() == "MainInstruction");
        string whole = instruction.GetProperty("name").GetString()!;
        string path = whole["Do you want to save changes to ".Length..^1];

        Ui.Run(() =>
        {
            SavePromptWindow window = new(path);
            Lay(window.Root);

            Near(new Rect(default, Fixtures.Size(fixture.GetProperty("clientSize"))), new Rect(window.Root.RenderSize), "client area");
            Near(Fixtures.RectOf(instruction), RectOf(window.Instruction, window.Root), "instruction");
            Assert.Equal(whole, NameOf(window.Instruction));
            for (int i = 0; i < buttons.Length; i++)
            {
                Near(Fixtures.RectOf(buttons[i]), RectOf(window.Buttons[i], window.Root), $"button {i}");
                Assert.Equal(MainWindow.ToAccessText(buttons[i].GetProperty("text").GetString()!), window.Buttons[i].Content);
            }

            Assert.Equal("Notepad Dark for Windows 10", window.Title);
        });
    }

    /// <summary>The path of the fixture is drawn as the screenshot shows it, and read whole.</summary>
    [Fact]
    public void R026_APathTooWide_IsDrawnShortened()
    {
        Ui.Run(() =>
        {
            SavePromptWindow window = new(@"C:\Users\User\AppData\Local\Temp\claude\s\522601452940\scratchpad\files\test.txt");

            Assert.Equal("Do you want to save changes to \n" + @"C:\Users\User\AppData\Local\Temp\c...\test.txt?", window.Instruction.Text);
        });
    }

    /// <summary>The first button is the default one and has the keyboard; Esc presses Cancel, or the only button.</summary>
    [Fact]
    public void R015_TheFirstButton_IsTheDefault_AndEscCancels()
    {
        Ui.Run(() =>
        {
            foreach (BoxWindow window in new BoxWindow[]
            {
                new MessageBoxWindow(Messages.CreateNewFile("p")), new MessageBoxWindow(Messages.NotEnoughMemory()), new SavePromptWindow("p"),
            })
            {
                IReadOnlyList<Button> buttons = window.Buttons;
                Assert.True(buttons[0].IsDefault);
                Assert.Same(buttons[0], System.Windows.Input.FocusManager.GetFocusedElement(window));
                Assert.Equal([buttons[^1]], buttons.Where(b => b.IsCancel));
            }
        });
    }

    /// <summary>Each button gives its answer; a box closed without one, by its close button, gives Cancel's.</summary>
    [Fact]
    public void R026_EachButton_GivesItsAnswer()
    {
        Ui.Run(() =>
        {
            SaveAnswer[] answers = [.. Enumerable.Range(0, 3).Select(i =>
            {
                SavePromptWindow window = new("p");
                Click(window.Buttons[i]);
                return window.Answer;
            })];
            Assert.Equal([SaveAnswer.Save, SaveAnswer.DontSave, SaveAnswer.Cancel], answers);
            Assert.Equal(SaveAnswer.Cancel, new SavePromptWindow("p").Answer);

            MessageBoxWindow box = new(Messages.CreateNewFile("p"));
            Assert.Equal(MessageButton.Cancel, box.Answer);
            Click(box.Buttons[1]);
            Assert.Equal(MessageButton.No, box.Answer);
            Assert.Equal(MessageButton.Ok, new MessageBoxWindow(Messages.NotEnoughMemory()).Answer);
        });

        static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    /// <summary>The button of a fixture's text.</summary>
    private static MessageButton ButtonOf(string text) =>
        Enum.GetValues<MessageButton>().Single(b => Message.TextOf(b) == text);

    /// <summary>Lays a window's content out, as the window would.</summary>
    private static void Lay(FrameworkElement root)
    {
        root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        root.Arrange(new Rect(root.DesiredSize));
        root.UpdateLayout();
    }

    /// <summary>Where an element is in the client area.</summary>
    private static Rect RectOf(FrameworkElement element, Visual root) =>
        element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));

    /// <summary>What UI Automation reads of an element.</summary>
    private static string NameOf(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element).GetName();

    /// <summary>Asserts that two rectangles are within the tolerance, edge by edge.</summary>
    private static void Near(Rect notepads, Rect ours, string what) => Assert.True(
        Math.Abs(notepads.X - ours.X) <= Tolerance && Math.Abs(notepads.Y - ours.Y) <= Tolerance
            && Math.Abs(notepads.Width - ours.Width) <= Tolerance && Math.Abs(notepads.Height - ours.Height) <= Tolerance,
        $"{what}: Notepad {notepads}, ours {ours}");
}
