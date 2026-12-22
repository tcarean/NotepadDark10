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
/// R-071: the only addresses the program opens are Search with Bing's and, from stage 18 of the
/// plan, that of Page Setup's <c>Input Values</c>. The sources hold no other address but the
/// licence notice's and XAML's own namespaces; the assemblies' references are checked in
/// NotepadDark10.UiTests, which loads the App.
/// </summary>
public partial class NetworkTests
{
    /// <summary>The addresses a source may hold.</summary>
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        // Search with Bing (R-034), before the search text.
        "https://go.microsoft.com/fwlink/?linkid=873217&q=",

        // The licence notice of every file (ADR 0043).
        "https://www.gnu.org/licenses/",

        // XAML's namespaces: names, never opened.
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation",
        "http://schemas.microsoft.com/winfx/2006/xaml",
    };

    [Fact]
    public void R071_TheSources_HoldNoAddressButBingsAndTheLicences()
    {
        string src = Path.Combine(TestData.FindRepoRoot(), "src");
        string[] sources = [.. Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".xaml", StringComparison.Ordinal))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))];
        Assert.Contains(sources, f => f.EndsWith("BingSearch.cs", StringComparison.Ordinal));

        string[] found = [.. sources
            .SelectMany(f => Address().Matches(File.ReadAllText(f)).Select(m => (File: Path.GetRelativePath(src, f), m.Value)))
            .Where(a => !Allowed.Contains(a.Value))
            .Select(a => $"{a.File}: {a.Value}")];

        Assert.True(found.Length == 0, $"Addresses outside R-071's: {string.Join(", ", found)}");
    }

    [Theory]
    [InlineData("\"https://example.com/a?b=c\"", "https://example.com/a?b=c")]
    [InlineData("see <https://www.gnu.org/licenses/>.", "https://www.gnu.org/licenses/")]
    [InlineData("xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml\"", "http://schemas.microsoft.com/winfx/2006/xaml")]
    public void Address_IsFoundAsTheSourcesWriteIt(string source, string address)
    {
        Assert.Equal(address, Address().Match(source).Value);
    }

    [GeneratedRegex("""https?://[^\s"'<>)]+""")]
    private static partial Regex Address();
}
