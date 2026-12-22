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

namespace NotepadDark10.Core.Shell;

/// <summary>One entry of a menu: an item with its command, a submenu, or a separator.</summary>
public sealed class MenuEntry
{
    /// <summary>Makes an entry.</summary>
    /// <param name="text">The text, <c>&amp;</c> before the access key; empty for a separator.</param>
    /// <param name="shortcut">The shortcut shown right-aligned; empty for none.</param>
    /// <param name="command">The command; null for a separator or a submenu.</param>
    /// <param name="items">The submenu's entries; empty for anything else.</param>
    private MenuEntry(string text, string shortcut, CommandId? command, IReadOnlyList<MenuEntry> items)
    {
        Text = text;
        Shortcut = shortcut;
        Command = command;
        Items = items;
    }

    /// <summary>A separator.</summary>
    public static MenuEntry Separator { get; } = new(string.Empty, string.Empty, null, []);

    /// <summary>The text, with <c>&amp;</c> before the access key, as <c>Cu&amp;t</c>; empty for a separator.</summary>
    public string Text { get; }

    /// <summary>The shortcut shown right-aligned, as <c>Ctrl+X</c>; empty when there is none.</summary>
    public string Shortcut { get; }

    /// <summary>What the item does; null for a separator or a submenu.</summary>
    public CommandId? Command { get; }

    /// <summary>The entries of a submenu, in order; empty for an item or a separator.</summary>
    public IReadOnlyList<MenuEntry> Items { get; }

    /// <summary>Whether it is a separator.</summary>
    public bool IsSeparator => Text.Length == 0;

    /// <summary>Whether it opens a submenu.</summary>
    public bool IsSubmenu => Items.Count > 0;

    /// <summary>Makes an item.</summary>
    /// <param name="text">Its text, <c>&amp;</c> before the access key.</param>
    /// <param name="command">What it does.</param>
    /// <param name="shortcut">The shortcut shown; empty for none.</param>
    /// <returns>The item.</returns>
    public static MenuEntry Item(string text, CommandId command, string shortcut = "") => new(text, shortcut, command, []);

    /// <summary>Makes a submenu.</summary>
    /// <param name="text">Its text, <c>&amp;</c> before the access key.</param>
    /// <param name="items">Its entries, at least one.</param>
    /// <returns>The submenu.</returns>
    public static MenuEntry Submenu(string text, params MenuEntry[] items) => new(text, string.Empty, null, items);
}
