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
using Xunit;

namespace NotepadDark10.Tests.Shell;

/// <summary>The menus as data and the accelerators: R-008, R-009, R-010, R-012 and R-075.</summary>
public class MenuAndKeyTests
{
    /// <summary>A separator, as the expected lists below write it.</summary>
    private const string Line = "-----";

    [Fact]
    public void R008_TheMenuBar_HoldsFileEditFormatViewAndHelp()
    {
        Assert.Equal(["&File", "&Edit", "F&ormat", "&View", "&Help"], MenuDefinition.MenuBar.Select(m => m.Text));
        Assert.All(MenuDefinition.MenuBar, m => Assert.True(m.IsSubmenu));
    }

    [Theory]
    [InlineData("&File", new[] { "&New\tCtrl+N", "New &Window\tCtrl+Shift+N", "&Open...\tCtrl+O", "&Save\tCtrl+S", "Save &As...\tCtrl+Shift+S", Line, "Page Set&up...", "&Print...\tCtrl+P", Line, "E&xit" })]
    [InlineData("&Edit", new[] { "&Undo\tCtrl+Z", Line, "Cu&t\tCtrl+X", "&Copy\tCtrl+C", "&Paste\tCtrl+V", "De&lete\tDel", Line, "&Search with Bing...\tCtrl+E", "&Find...\tCtrl+F", "Find &Next\tF3", "Find Pre&vious\tShift+F3", "&Replace...\tCtrl+H", "&Go To...\tCtrl+G", Line, "Select &All\tCtrl+A", "Time/&Date\tF5" })]
    [InlineData("F&ormat", new[] { "&Word Wrap", "&Font..." })]
    [InlineData("&View", new[] { "&Zoom>", "&Status Bar" })]
    [InlineData("&Help", new[] { "&About Notepad Dark for Windows 10" })]
    public void R008_EachMenu_HoldsNotepadsItems_InOrder(string menu, string[] items)
    {
        Assert.Equal(items, MenuDefinition.MenuBar.Single(m => m.Text == menu).Items.Select(Describe));
    }

    [Fact]
    public void R008_TheZoomSubmenu_HoldsItsThreeItems()
    {
        MenuEntry zoom = MenuDefinition.MenuBar.Single(m => m.Text == "&View").Items[0];

        Assert.Equal(["Zoom &In\tCtrl+Plus", "Zoom &Out\tCtrl+Minus", "&Restore Default Zoom\tCtrl+0"], zoom.Items.Select(Describe));
    }

    /// <summary>R-008's example: the Edit menu holds 13 items in 4 groups; its 7th is Find, with Ctrl+F.</summary>
    [Fact]
    public void R008_TheEditMenu_Holds13ItemsIn4Groups_The7thFind()
    {
        IReadOnlyList<MenuEntry> edit = MenuDefinition.MenuBar.Single(m => m.Text == "&Edit").Items;
        MenuEntry[] items = [.. edit.Where(e => !e.IsSeparator)];

        Assert.Equal(13, items.Length);
        Assert.Equal(3, edit.Count(e => e.IsSeparator));
        Assert.Equal(("&Find...", "Ctrl+F", CommandId.Find), (items[6].Text, items[6].Shortcut, items[6].Command));
    }

    [Fact]
    public void R008_EveryItem_HasTheCommandOfItsText()
    {
        Dictionary<string, CommandId> expected = new()
        {
            ["&New"] = CommandId.New,
            ["New &Window"] = CommandId.NewWindow,
            ["&Open..."] = CommandId.Open,
            ["&Save"] = CommandId.Save,
            ["Save &As..."] = CommandId.SaveAs,
            ["Page Set&up..."] = CommandId.PageSetup,
            ["&Print..."] = CommandId.Print,
            ["E&xit"] = CommandId.Exit,
            ["&Undo"] = CommandId.Undo,
            ["Cu&t"] = CommandId.Cut,
            ["&Copy"] = CommandId.Copy,
            ["&Paste"] = CommandId.Paste,
            ["De&lete"] = CommandId.Delete,
            ["&Search with Bing..."] = CommandId.SearchWithBing,
            ["&Find..."] = CommandId.Find,
            ["Find &Next"] = CommandId.FindNext,
            ["Find Pre&vious"] = CommandId.FindPrevious,
            ["&Replace..."] = CommandId.Replace,
            ["&Go To..."] = CommandId.GoTo,
            ["Select &All"] = CommandId.SelectAll,
            ["Time/&Date"] = CommandId.TimeDate,
            ["&Word Wrap"] = CommandId.WordWrap,
            ["&Font..."] = CommandId.Font,
            ["Zoom &In"] = CommandId.ZoomIn,
            ["Zoom &Out"] = CommandId.ZoomOut,
            ["&Restore Default Zoom"] = CommandId.RestoreDefaultZoom,
            ["&Status Bar"] = CommandId.StatusBar,
            ["&About Notepad Dark for Windows 10"] = CommandId.About,
        };

        MenuEntry[] items = [.. Flatten(MenuDefinition.MenuBar).Where(e => e.Command is not null)];

        Assert.Equal(expected.Count, items.Length);
        Assert.All(items, i => Assert.Equal(expected[i.Text], i.Command));
    }

    [Fact]
    public void R009_TheHelpMenu_HoldsAboutAlone()
    {
        MenuEntry help = MenuDefinition.MenuBar.Single(m => m.Text == "&Help");

        Assert.Equal((CommandId?)CommandId.About, Assert.Single(help.Items).Command);
    }

    [Theory]
    [InlineData(KeyModifiers.None)]
    [InlineData(KeyModifiers.Control)]
    [InlineData(KeyModifiers.Shift)]
    public void R009_F1_IsNoAccelerator(KeyModifiers modifiers)
    {
        Assert.Null(Accelerators.Find(VirtualKeys.F1, modifiers));
    }

    /// <summary>Every row of Notepad's accelerator table but F1, by virtual key.</summary>
    [Theory]
    [InlineData((int)'N', KeyModifiers.Control, CommandId.New)]
    [InlineData((int)'N', KeyModifiers.Control | KeyModifiers.Shift, CommandId.NewWindow)]
    [InlineData((int)'O', KeyModifiers.Control, CommandId.Open)]
    [InlineData((int)'S', KeyModifiers.Control, CommandId.Save)]
    [InlineData((int)'S', KeyModifiers.Control | KeyModifiers.Shift, CommandId.SaveAs)]
    [InlineData((int)'P', KeyModifiers.Control, CommandId.Print)]
    [InlineData((int)'W', KeyModifiers.Control, CommandId.Exit)]
    [InlineData(VirtualKeys.F3, KeyModifiers.None, CommandId.FindNext)]
    [InlineData(VirtualKeys.F3, KeyModifiers.Shift, CommandId.FindPrevious)]
    [InlineData((int)'F', KeyModifiers.Control, CommandId.Find)]
    [InlineData((int)'H', KeyModifiers.Control, CommandId.Replace)]
    [InlineData((int)'G', KeyModifiers.Control, CommandId.GoTo)]
    [InlineData((int)'E', KeyModifiers.Control, CommandId.SearchWithBing)]
    [InlineData(VirtualKeys.OemPlus, KeyModifiers.Control, CommandId.ZoomIn)]
    [InlineData(VirtualKeys.Add, KeyModifiers.Control, CommandId.ZoomIn)]
    [InlineData(VirtualKeys.OemMinus, KeyModifiers.Control, CommandId.ZoomOut)]
    [InlineData(VirtualKeys.Subtract, KeyModifiers.Control, CommandId.ZoomOut)]
    [InlineData(VirtualKeys.D0, KeyModifiers.Control, CommandId.RestoreDefaultZoom)]
    [InlineData(VirtualKeys.NumPad0, KeyModifiers.Control, CommandId.RestoreDefaultZoom)]
    [InlineData((int)'Z', KeyModifiers.Control, CommandId.Undo)]
    [InlineData(VirtualKeys.Back, KeyModifiers.Alt, CommandId.Undo)]
    [InlineData((int)'X', KeyModifiers.Control, CommandId.Cut)]
    [InlineData((int)'C', KeyModifiers.Control, CommandId.Copy)]
    [InlineData(VirtualKeys.Insert, KeyModifiers.Control, CommandId.Copy)]
    [InlineData((int)'V', KeyModifiers.Control, CommandId.Paste)]
    [InlineData((int)'A', KeyModifiers.Control, CommandId.SelectAll)]
    [InlineData(VirtualKeys.F5, KeyModifiers.None, CommandId.TimeDate)]
    public void R010_EveryAcceleratorOfNotepad_ReachesItsCommand(int key, KeyModifiers modifiers, CommandId command)
    {
        Assert.Equal(command, Accelerators.Find(key, modifiers));
        Assert.Contains(new Accelerator(key, modifiers, command), Accelerators.All);
    }

    [Fact]
    public void R010_TheTable_HoldsNotepadsRowsAndNoOthers()
    {
        Assert.Equal(27, Accelerators.All.Count);
        Assert.Equal(Accelerators.All.Count, Accelerators.All.Select(a => (a.VirtualKey, a.Modifiers)).Distinct().Count());
    }

    /// <summary>Windows matches an accelerator with exactly its keys held, so Ctrl+Shift+Z is not Undo.</summary>
    [Theory]
    [InlineData((int)'Z', KeyModifiers.Control | KeyModifiers.Shift)]
    [InlineData((int)'N', KeyModifiers.Control | KeyModifiers.Alt)]
    [InlineData((int)'Z', KeyModifiers.None)]
    [InlineData(VirtualKeys.Back, KeyModifiers.None)]
    [InlineData(VirtualKeys.F5, KeyModifiers.Shift)]
    [InlineData(VirtualKeys.Insert, KeyModifiers.Shift)]
    public void R010_AKeyWithOtherKeysHeld_IsNoAccelerator(int key, KeyModifiers modifiers)
    {
        Assert.Null(Accelerators.Find(key, modifiers));
    }

    [Fact]
    public void R012_TheContextMenu_HoldsSixItemsInNotepadsGroups()
    {
        Assert.Equal(
            ["&Undo", Line, "Cu&t", "&Copy", "&Paste", "&Delete", Line, "Select &All"],
            MenuDefinition.TextAreaContextMenu.Select(Describe));
        Assert.Equal(
            [CommandId.Undo, CommandId.Cut, CommandId.Copy, CommandId.Paste, CommandId.Delete, CommandId.SelectAll],
            MenuDefinition.TextAreaContextMenu.Where(e => !e.IsSeparator).Select(e => e.Command!.Value));
    }

    [Fact]
    public void R012_TheContextMenu_HasNoSearchWithBing_NorWindowsReadingOrderItems()
    {
        string[] texts = [.. MenuDefinition.TextAreaContextMenu.Select(e => e.Text)];

        Assert.DoesNotContain("&Search with Bing...", texts);
        Assert.DoesNotContain("&Right to left Reading order", texts);
        Assert.DoesNotContain("&Show Unicode control characters", texts);
        Assert.DoesNotContain("&Insert Unicode control character", texts);
    }

    [Fact]
    public void R075_TheContextMenu_HasNoInputMethodItems()
    {
        string[] texts = [.. MenuDefinition.TextAreaContextMenu.Select(e => e.Text)];

        Assert.DoesNotContain("&Open IME", texts);
        Assert.DoesNotContain("&Reconversion", texts);
    }

    /// <summary>An entry as the expected lists write it: the text, a tab and the shortcut; <c>&gt;</c> after a submenu; dashes for a separator.</summary>
    private static string Describe(MenuEntry entry) =>
        entry.IsSeparator ? Line
        : entry.IsSubmenu ? entry.Text + ">"
        : entry.Shortcut.Length > 0 ? $"{entry.Text}\t{entry.Shortcut}"
        : entry.Text;

    /// <summary>Every entry of some menus and their submenus.</summary>
    private static IEnumerable<MenuEntry> Flatten(IEnumerable<MenuEntry> entries) =>
        entries.SelectMany(e => Flatten(e.Items).Prepend(e));
}
