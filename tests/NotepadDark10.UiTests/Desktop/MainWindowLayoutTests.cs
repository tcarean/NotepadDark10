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

using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using Xunit;

namespace NotepadDark10.UiTests.Desktop;

/// <summary>
/// The real program beside the fixtures of Notepad's main window, its menus and its status bar
/// (R-006), read through UI Automation at the fixtures' window size: outside the gate
/// (Category=Desktop).
/// </summary>
[Trait("Category", "Desktop")]
public class MainWindowLayoutTests
{
    /// <summary>How far a rectangle may be from Notepad's (R-006).</summary>
    private const double Tolerance = 2;

    private const ushort Alt = 0x12;
    private const ushort Escape = 0x1B;

    /// <summary>Where the fixtures put Notepad's window on the screen.</summary>
    private static readonly Point NotepadWindow = new(100, 100);

    /// <summary>Notepad's client area in its window: below the caption and the menu bar.</summary>
    private static readonly Vector NotepadClient = new(8, 51);

    /// <summary>
    /// Each menu bar item, each item of each open menu (Help's first alone, and not its width:
    /// R-006 leaves the Help menu out), each status bar part and the text area, within 2 px of
    /// Notepad's, in a window of 800 x 600 px at 100,100; and the context menu's six items, which
    /// stand where Notepad's first six do from the click, as wide as their texts make them.
    /// </summary>
    [Fact]
    public void R006_TheMainWindowMatchesNotepad()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput input = DesktopInput.To(program.MainWindow);
        input.Place((int)NotepadWindow.X, (int)NotepadWindow.Y, 800, 600);
        AutomationElement window = program.MainWindow;
        Point origin = window.Current.BoundingRectangle.TopLeft;
        List<string> differences = [];

        Rect Relative(AutomationElement e)
        {
            Rect r = e.Current.BoundingRectangle;
            return new Rect(r.X - origin.X, r.Y - origin.Y, r.Width, r.Height);
        }

        void Compare(string what, Rect expected, Rect actual, bool width = true)
        {
            bool off = Math.Abs(expected.X - actual.X) > Tolerance || Math.Abs(expected.Y - actual.Y) > Tolerance
                || Math.Abs(expected.Height - actual.Height) > Tolerance || (width && Math.Abs(expected.Width - actual.Width) > Tolerance);
            if (off)
            {
                differences.Add($"{what}: Notepad {expected}, ours {actual}");
            }
        }

        // The menu bar.
        AutomationElement menuBar = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "MenuBar"));
        AutomationElement[] barItems = [.. MenuItems(menuBar)];
        JsonElement[] barFixture = [.. Fixture("notepad-menu-bar.json").GetProperty("items").EnumerateArray()];
        Assert.Equal(barFixture.Length, barItems.Length);
        for (int i = 0; i < barItems.Length; i++)
        {
            Compare($"menu bar item {i}", Moved(RectOf(barFixture[i]), NotepadClient), Relative(barItems[i]));
        }

        // Each menu, opened from the keyboard.
        (char Key, string Fixture, int Item)[] menus = [('F', "file", 0), ('E', "edit", 1), ('O', "format", 2), ('V', "view", 3), ('H', "help", 4)];
        foreach ((char key, string name, int index) in menus)
        {
            input.Press(key, Alt);
            JsonElement fixture = Fixture($"notepad-menu-{name}.json");
            CompareMenu(name, fixture, [.. Entries(barItems[index])], help: name == "help");
            if (name == "view")
            {
                input.Press('Z');
                AutomationElement zoom = MenuItems(barItems[index]).First();
                CompareMenu("zoom", Fixture("notepad-menu-zoom.json"), [.. Entries(zoom)], help: false);
                input.Press(Escape);
            }

            input.Press(Escape);
            input.Press(Escape);
        }

        // The status bar and the text area, against the empty window's fixture.
        JsonElement main = Fixture("notepad-main-empty.json");
        foreach (JsonElement part in main.GetProperty("uiaElements").EnumerateArray()
            .Where(e => e.GetProperty("automationId").GetString()!.StartsWith("StatusBar.Pane", StringComparison.Ordinal)))
        {
            string id = part.GetProperty("automationId").GetString()!;
            AutomationElement ours = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));
            Compare(id, Moved(RectOf(part), NotepadClient), Relative(ours));
        }

        JsonElement edit = main.GetProperty("controls").EnumerateArray().Single(c => c.GetProperty("class").GetString() == "Edit");
        AutomationElement textArea = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
        Compare("text area", Moved(RectOf(edit), NotepadClient), Relative(textArea));

        // The context menu, after a right-click where Notepad's was measured.
        JsonElement context = Fixture("notepad-context-menu-nothing-selected.json");
        Rect area = textArea.Current.BoundingRectangle;
        Point click = new(area.X + 300, area.Y + 200);
        input.RightClick(((int)click.X, (int)click.Y));
        AutomationElement? menu = null;
        for (int i = 0; i < 20 && menu is null; i++)
        {
            Thread.Sleep(100);
            menu = OpenContextMenu(window);
        }

        Assert.NotNull(menu);
        AutomationElement[] contextItems = [.. Entries(menu)];
        Rect frame = RectOf(context.GetProperty("windowRect"));
        Point notepadClick = new(NotepadWindow.X + 8 + 300, NotepadWindow.Y + 51 + 200);
        JsonElement[] contextFixture = [.. context.GetProperty("items").EnumerateArray().Take(contextItems.Length)];
        for (int i = 0; i < contextItems.Length; i++)
        {
            // Measured from the click: Notepad's menu ends at it (Windows drops menus to the left of
            // the hand here) and starts at its height; ours is as wide as its own texts.
            Rect expected = Moved(RectOf(contextFixture[i]), RectOf(context.GetProperty("clientOrigin")).TopLeft - notepadClick);
            Rect actual = contextItems[i].Current.BoundingRectangle;
            actual.Offset(-click.X, -click.Y);
            double expectedRight = frame.Right - 3 - notepadClick.X;
            if (Math.Abs(expected.Y - actual.Y) > Tolerance || Math.Abs(expected.Height - actual.Height) > Tolerance
                || Math.Abs(expectedRight - actual.Right) > Tolerance)
            {
                differences.Add($"context menu item {i}: Notepad {expected} right {expectedRight}, ours {actual}");
            }
        }

        input.Press(Escape);
        Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));

        void CompareMenu(string name, JsonElement fixture, AutomationElement[] entries, bool help)
        {
            Vector menuClient = RectOf(fixture.GetProperty("clientOrigin")).TopLeft - NotepadWindow;
            JsonElement[] items = [.. fixture.GetProperty("items").EnumerateArray()];
            if (help)
            {
                // Ours holds About alone, where Notepad's View Help is.
                Compare($"{name} item 0", Moved(RectOf(items[0]), menuClient), Relative(entries.Single()), width: false);
                return;
            }

            // UI Automation may leave the separators out of its view.
            if (entries.Length < items.Length)
            {
                items = [.. items.Where(i => !i.GetProperty("separator").GetBoolean())];
            }

            Assert.Equal(items.Length, entries.Length);
            for (int i = 0; i < items.Length; i++)
            {
                Compare($"{name} item {i}", Moved(RectOf(items[i]), menuClient), Relative(entries[i]));
            }
        }
    }

    /// <summary>
    /// Shift+F10 and the Menu key open the text area's context menu, as right-click does (R-012),
    /// where Notepad's opens: from the text area's centre, whole pixels, to its left where Windows
    /// drops menus to the left of the hand, below it, or above it where the work area's bottom
    /// leaves no room (`docs/notepad-reference.md`, "Where a menu opens"). A right-click while that
    /// menu is open opens it again at the mouse.
    /// </summary>
    [Fact]
    public void R012_ShiftF10AndTheMenuKey_OpenTheContextMenu()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput input = DesktopInput.To(program.MainWindow);
        int bottom = (int)SystemParameters.WorkArea.Bottom;

        // Where Notepad's window was measured; then low, the centre some 90 px above the bottom.
        foreach ((int top, bool above) in new[] { ((int)NotepadWindow.Y, false), (bottom - 400, true) })
        {
            input.Place((int)NotepadWindow.X, top, 800, 600);
            Rect area = TextAreaOf(program.MainWindow);
            Point centre = new(area.X + Math.Floor(area.Width / 2), area.Y + Math.Floor(area.Height / 2));
            foreach ((ushort key, ushort[] held) in new[] { ((ushort)0x79, new ushort[] { 0x10 }), ((ushort)0x5D, Array.Empty<ushort>()) })
            {
                input.Press(key, held);
                input.Settle();
                CheckMenuFrom(centre, above);
                input.Press(Escape);
                input.Settle();
                Assert.Null(OpenContextMenu(program.MainWindow));
            }
        }

        // WPF opens the menu again on the right button's release, before it has let go of the
        // keyboard's opening (it does so only once the menu's window is gone).
        input.Place((int)NotepadWindow.X, (int)NotepadWindow.Y, 800, 600);
        Rect text = TextAreaOf(program.MainWindow);
        input.Press(0x5D);
        input.Settle();
        Assert.NotNull(OpenContextMenu(program.MainWindow));
        Point click = new(text.X + 100, text.Y + 100);
        input.RightClick(((int)click.X, (int)click.Y));
        input.Settle();
        CheckMenuFrom(click, above: false);
        input.Press(Escape);
        input.Settle();

        void CheckMenuFrom(Point point, bool above)
        {
            AutomationElement? menu = OpenContextMenu(program.MainWindow);
            Assert.NotNull(menu);
            Rect frame = menu.Current.BoundingRectangle;
            double x = SystemParameters.MenuDropAlignment ? frame.Right : frame.Left;
            double y = above ? frame.Bottom : frame.Top;
            Assert.True(
                Math.Abs(x - point.X) <= Tolerance && Math.Abs(y - point.Y) <= Tolerance,
                $"the menu {frame}, from {point}");
        }
    }

    /// <summary>The text area's rectangle on the screen, its scroll bars included.</summary>
    private static Rect TextAreaOf(AutomationElement window) =>
        window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document)).Current.BoundingRectangle;

    /// <summary>Ctrl with the wheel zooms a step a notch, and the status bar shows it (R-045).</summary>
    [Fact]
    public void R045_CtrlWithTheWheel_Zooms()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput input = DesktopInput.To(program.MainWindow);
        input.Place((int)NotepadWindow.X, (int)NotepadWindow.Y, 800, 600);
        AutomationElement window = program.MainWindow;
        AutomationElement zoom = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "StatusBar.Pane2"));
        Rect area = window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document)).Current.BoundingRectangle;
        (int X, int Y) point = ((int)area.X + 300, (int)area.Y + 200);

        input.Wheel(point, 120, 0x11);
        input.Wheel(point, 120, 0x11);
        Assert.Equal(" 120%", zoom.Current.Name);
        input.Wheel(point, -120, 0x11);
        Assert.Equal(" 110%", zoom.Current.Name);
    }

    /// <summary>
    /// A tilt of the wheel over the text area scrolls it across a notch at a time, 3 average
    /// characters of 8 px, Windows' setting on the reference machine, as Notepad's (R-010).
    /// </summary>
    [Fact]
    public void R010_TiltingTheWheel_ScrollsAcross()
    {
        using AppProcess program = AppProcess.Start();
        DesktopInput input = DesktopInput.To(program.MainWindow);
        input.Place((int)NotepadWindow.X, (int)NotepadWindow.Y, 800, 600);
        AutomationElement area = program.MainWindow.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
        AutomationElement bar = area.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ScrollBar),
            new PropertyCondition(AutomationElement.OrientationProperty, OrientationType.Horizontal)));
        RangeValuePattern across = (RangeValuePattern)bar.GetCurrentPattern(RangeValuePattern.Pattern);
        Rect box = area.Current.BoundingRectangle;
        (int X, int Y) point = ((int)box.X + 300, (int)box.Y + 200);

        input.Type(new string('x', 200));
        input.Press(0x24); // Home
        input.Settle();
        Assert.Equal(0, across.Current.Value);
        input.Tilt(point, 120);
        Assert.Equal(24, across.Current.Value);
        input.Tilt(point, 60);
        Assert.Equal(24, across.Current.Value);
        input.Tilt(point, -180);
        Assert.Equal(0, across.Current.Value);
    }

    /// <summary>The context menu, if one of the program's is open.</summary>
    private static AutomationElement? OpenContextMenu(AutomationElement window)
    {
        PropertyCondition ofTheProgram = new(AutomationElement.ProcessIdProperty, window.Current.ProcessId);
        // A closed popup stays in the tree, hidden.
        AndCondition aMenu = new(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Menu),
            new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
            new NotCondition(new PropertyCondition(AutomationElement.AutomationIdProperty, "MenuBar")));
        return AutomationElement.RootElement.FindAll(TreeScope.Children, ofTheProgram).Cast<AutomationElement>()
            .Select(w => w.FindFirst(TreeScope.Subtree, aMenu))
            .FirstOrDefault(m => m is not null);
    }

    /// <summary>A fixture of the reference.</summary>
    private static JsonElement Fixture(string name)
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "NotepadDark10.sln")))
        {
            dir = dir.Parent;
        }

        string path = Path.Combine(dir?.FullName ?? throw new InvalidOperationException("No NotepadDark10.sln above the tests."), "tests", "testdata", "fixtures", name);
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
    }

    /// <summary>A fixture's <c>[x, y, width, height]</c> or <c>[x, y]</c>, or an item's or an element's <c>rect</c>.</summary>
    private static Rect RectOf(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            return RectOf(value.GetProperty("rect"));
        }

        int[] n = [.. value.EnumerateArray().Select(v => v.GetInt32())];
        return n.Length == 4 ? new Rect(n[0], n[1], n[2], n[3]) : new Rect(n[0], n[1], 0, 0);
    }

    /// <summary>A rectangle moved.</summary>
    private static Rect Moved(Rect rect, Vector by) => Rect.Offset(rect, by);

    /// <summary>The menu items under an element.</summary>
    private static IEnumerable<AutomationElement> MenuItems(AutomationElement parent) =>
        parent.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)).Cast<AutomationElement>();

    /// <summary>The items and separators of an open menu, in order.</summary>
    private static IEnumerable<AutomationElement> Entries(AutomationElement parent) =>
        parent.FindAll(TreeScope.Children, new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Separator))).Cast<AutomationElement>();
}
