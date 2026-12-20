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

using System.Text.RegularExpressions;
using Xunit;

namespace NotepadDark10.Tests;

/// <summary>
/// The colours of the App are in its palettes alone, <c>Themes/Palettes/</c>: any other source
/// names a key of <c>ThemeKeys</c>, so that a theme changes everything (R-014).
/// </summary>
public partial class AppColoursTests
{
    [Fact]
    public void NoSourceOfTheApp_HoldsAColourOutsideThePalettes()
    {
        string app = Path.Combine(TestData.FindRepoRoot(), "src", "NotepadDark10.App");
        string[] sources = [.. Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(app, f).Replace('\\', '/'))
            .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".xaml", StringComparison.Ordinal))
            .Where(f => !f.StartsWith("bin/", StringComparison.Ordinal) && !f.StartsWith("obj/", StringComparison.Ordinal))];
        Assert.Contains("Controls/TextArea.cs", sources);
        Assert.Contains("Themes/Palettes/Light.xaml", sources);

        string[] found = [.. sources
            .Where(f => !f.StartsWith("Themes/Palettes/", StringComparison.Ordinal))
            .SelectMany(f => Colour().Matches(File.ReadAllText(Path.Combine(app, f))).Select(m => $"{f}: {m.Value}"))];
        Assert.True(found.Length == 0, $"Colours outside Themes/Palettes/: {string.Join(", ", found)}");
    }

    [Theory]
    [InlineData("Background=\"#1E1E1E\"", true)]
    [InlineData("<Setter Property=\"Foreground\" Value=\"#FFF\" />", true)]
    [InlineData("Background=\"White\"", true)]
    [InlineData("<SolidColorBrush Color=\"Red\" />", true)]
    [InlineData("Brush b = Brushes.Black;", true)]
    [InlineData("Color c = Colors.Black;", true)]
    [InlineData("SystemColors.WindowBrush", true)]
    [InlineData("Color.FromRgb(1, 2, 3)", true)]
    [InlineData("Background=\"{DynamicResource {x:Static themes:ThemeKeys.TextAreaBackground}}\"", false)]
    [InlineData("#pragma warning disable", false)]
    [InlineData("the theme's colours", false)]
    public void Colour_FindsAColourHoweverItIsWritten(string source, bool found)
    {
        Assert.Equal(found, Colour().IsMatch(source));
    }

    [GeneratedRegex("""
        "\#[0-9A-Fa-f]{3,8}"
        |\b(Background|Foreground|Fill|Stroke|BorderBrush|CaretBrush|SelectionBrush|Color)="[^{"]+"
        |\b(Colors|Brushes|SystemColors|SystemBrushes)\.
        |\bColor\.From
        """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Colour();
}
