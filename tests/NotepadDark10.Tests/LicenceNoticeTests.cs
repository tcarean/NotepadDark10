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
/// The licence as ADR 0043 applies it: every C# and XAML file under src/ and tests/ starts with
/// FlatCheck's notice, whose copyright line is the &lt;Copyright&gt; of Directory.Build.props,
/// and LICENSE is the text of the GPL, version 3.
/// </summary>
public partial class LicenceNoticeTests
{
    /// <summary>The notice's lines after its copyright line, without the comment markers.</summary>
    private static readonly string[] Paragraphs =
    [
        "",
        "This program is free software: you can redistribute it and/or modify",
        "it under the terms of the GNU General Public License as published by",
        "the Free Software Foundation, either version 3 of the License, or",
        "(at your option) any later version.",
        "",
        "This program is distributed in the hope that it will be useful,",
        "but WITHOUT ANY WARRANTY; without even the implied warranty of",
        "MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the",
        "GNU General Public License for more details.",
        "",
        "You should have received a copy of the GNU General Public License",
        "along with this program.  If not, see <https://www.gnu.org/licenses/>.",
    ];

    /// <summary>Folders whose files are not sources written by hand: build output, reports.</summary>
    private static readonly HashSet<string> NotSource = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "StrykerOutput", "TestResults",
    };

    [Fact]
    public void EverySourceFile_StartsWithTheNotice()
    {
        string root = TestData.FindRepoRoot();
        string[] notice = Notice();
        string[] withoutIt = SourceFiles(root)
            .Where(file => !StartsWithNotice(file, notice))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .ToArray();

        Assert.True(withoutIt.Length == 0,
            $"Source files that do not start with the licence notice (ADR 0043): {string.Join(", ", withoutIt)}");
    }

    /// <summary>Without this, a scan that found no file, or missed a project, would pass.</summary>
    [Fact]
    public void TheScan_SeesEveryProject()
    {
        string[] names = SourceFiles(TestData.FindRepoRoot()).Select(f => Path.GetFileName(f)).ToArray();

        Assert.Contains("TitleFormatter.cs", names);      // src/NotepadDark10.Core
        Assert.Contains("MainWindow.xaml", names);        // src/NotepadDark10.App
        Assert.Contains("MainWindow.xaml.cs", names);     // src/NotepadDark10.App
        Assert.Contains("LicenceNoticeTests.cs", names);  // tests/NotepadDark10.Tests
        Assert.Contains("StaThread.cs", names);           // tests/NotepadDark10.UiTests
        Assert.Contains("ScriptRunner.cs", names);        // tests/NotepadDark10.ProcessTests
        Assert.True(names.Length > 20, $"{names.Length} source files scanned: the scan is broken");
    }

    [Fact]
    public void License_IsTheTextOfTheGplVersion3()
    {
        string license = File.ReadAllText(Path.Combine(TestData.FindRepoRoot(), "LICENSE"));

        Assert.Contains("GNU GENERAL PUBLIC LICENSE", license, StringComparison.Ordinal);
        Assert.Contains("Version 3, 29 June 2007", license, StringComparison.Ordinal);
        Assert.Contains("TERMS AND CONDITIONS", license, StringComparison.Ordinal);
        Assert.Contains("How to Apply These Terms to Your New Programs", license, StringComparison.Ordinal);
    }

    /// <summary>The notice's lines, without comment markers: the SPDX line, the copyright of Directory.Build.props, the three paragraphs.</summary>
    /// <returns>The lines, in order; an empty string stands for an empty line.</returns>
    private static string[] Notice()
    {
        string props = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Directory.Build.props"));
        Match copyright = CopyrightElement().Match(props);
        Assert.True(copyright.Success, "Directory.Build.props has no <Copyright>");
        return ["SPDX-License-Identifier: GPL-3.0-or-later", "", copyright.Groups[1].Value, .. Paragraphs];
    }

    /// <summary>Every .cs and .xaml file under src/ and tests/, build output aside.</summary>
    /// <param name="root">The repository's folder.</param>
    /// <returns>Full paths.</returns>
    private static IEnumerable<string> SourceFiles(string root)
    {
        Stack<string> pending = new([Path.Combine(root, "src"), Path.Combine(root, "tests")]);
        while (pending.Count > 0)
        {
            string folder = pending.Pop();
            foreach (string file in Directory.EnumerateFiles(folder))
            {
                string extension = Path.GetExtension(file);
                if (extension is ".cs" or ".xaml")
                {
                    yield return file;
                }
            }

            foreach (string sub in Directory.EnumerateDirectories(folder))
            {
                if (!NotSource.Contains(Path.GetFileName(sub)))
                {
                    pending.Push(sub);
                }
            }
        }
    }

    /// <summary>
    /// Whether the file starts with the notice: in C#, each line behind "// " ("//" alone for an
    /// empty one); in XAML, one comment whose first and last lines hold "&lt;!--" and "--&gt;",
    /// after the XML declaration when there is one.
    /// </summary>
    /// <param name="file">The source file's full path.</param>
    /// <param name="notice">The lines of <see cref="Notice"/>.</param>
    /// <returns>True when the file's first lines are the notice.</returns>
    private static bool StartsWithNotice(string file, string[] notice)
    {
        List<string> lines = [.. File.ReadAllText(file).ReplaceLineEndings("\n").Split('\n')];
        string[] expected;
        if (Path.GetExtension(file) == ".cs")
        {
            expected = notice.Select(line => line.Length == 0 ? "//" : "// " + line).ToArray();
        }
        else
        {
            if (lines.Count > 0 && lines[0].StartsWith("<?xml", StringComparison.Ordinal))
            {
                lines.RemoveAt(0);
            }

            expected = ["<!--", .. notice, "-->"];
        }

        return lines.Count >= expected.Length && lines.Take(expected.Length).SequenceEqual(expected, StringComparer.Ordinal);
    }

    [GeneratedRegex(@"<Copyright>([^<]+)</Copyright>")]
    private static partial Regex CopyrightElement();
}
