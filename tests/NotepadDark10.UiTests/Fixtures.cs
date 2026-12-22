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

namespace NotepadDark10.UiTests;

/// <summary>The fixtures of the Notepad reference, one JSON file a window (<c>tests/testdata/README.md</c>).</summary>
internal static class Fixtures
{
    /// <summary>Reads a fixture.</summary>
    /// <param name="name">Its file's name.</param>
    /// <returns>The window it holds.</returns>
    public static JsonElement Read(string name)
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
    /// <param name="value">The array, or the item.</param>
    /// <returns>The rectangle.</returns>
    public static Rect RectOf(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            return RectOf(value.GetProperty("rect"));
        }

        int[] n = [.. value.EnumerateArray().Select(v => v.GetInt32())];
        return n.Length == 4 ? new Rect(n[0], n[1], n[2], n[3]) : new Rect(n[0], n[1], 0, 0);
    }

    /// <summary>A fixture's <c>[width, height]</c>.</summary>
    /// <param name="value">The array.</param>
    /// <returns>The size.</returns>
    public static Size Size(JsonElement value) => new(value[0].GetInt32(), value[1].GetInt32());
}
