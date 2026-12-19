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

using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace NotepadDark10.Tests;

/// <summary>
/// Tests about the repository itself: things a rule in CLAUDE.md or in .claude/rules/process.md
/// asks for and a test can enforce instead. Cheap to write, and they never get "forgotten" in a
/// long session.
/// </summary>
public partial class RepoInvariantTests
{
    [Fact]
    public void Version_IsDeclaredOnceInDirectoryBuildProps()
    {
        string props = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Directory.Build.props"));
        MatchCollection versions = VersionElement().Matches(props);
        Assert.Single(versions);
        Assert.Matches(@"^\d+\.\d+\.\d+$", versions[0].Groups[1].Value);
    }

    /// <summary>
    /// Every fixture in the repository is in the manifest and is copied next to the tests. The
    /// repository's folder is read, not the copy, so a broken copy cannot make the check pass
    /// empty.
    /// </summary>
    [Fact]
    public void Manifest_ListsEveryFixtureInRepo()
    {
        string manifestPath = Path.Combine(AppContext.BaseDirectory, "testdata", "manifest.json");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
        HashSet<string> listed = doc.RootElement.GetProperty("files").EnumerateArray()
            .Select(f => f.GetProperty("name").GetString()!)
            .ToHashSet(StringComparer.Ordinal);

        string inRepo = Path.Combine(TestData.FindRepoRoot(), "tests", "testdata", "fixtures");
        string[] onDisk = Directory.Exists(inRepo)
            ? Directory.GetFiles(inRepo).Select(f => Path.GetFileName(f)).ToArray()
            : [];

        foreach (string file in onDisk)
        {
            Assert.Contains(file, listed);
            Assert.True(File.Exists(TestData.Fixture(file)),
                $"{file} is not copied next to the tests: check the fixtures' Content line in NotepadDark10.Tests.csproj");
        }
    }

    /// <summary>
    /// docs/validation.json lists no case yet (ADR 0038), and the skills read it: it stays well
    /// formed, and its case IDs unique, for the day the first case arrives.
    /// </summary>
    [Fact]
    public void ValidationCases_ParseAndHaveUniqueIds()
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "validation.json")));
        JsonElement cases = doc.RootElement.GetProperty("cases");
        Assert.Equal(JsonValueKind.Array, cases.ValueKind);

        string[] duplicates = cases.EnumerateArray()
            .Select(c => c.GetProperty("id").GetString()!)
            .GroupBy(id => id, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToArray();
        Assert.True(duplicates.Length == 0, $"Duplicate validation case IDs: {string.Join(", ", duplicates)}");
    }

    /// <summary>The rule "Requirements first" made checkable: an implemented requirement has at least one test named after it.</summary>
    [Fact]
    public void EveryImplementedRequirement_HasATestCarryingItsId()
    {
        Dictionary<string, string> requirements = ReadRequirements();
        HashSet<string> testedIds = TestMethodIds();

        string[] missing = requirements
            .Where(r => r.Value == "implemented" && !testedIds.Contains(r.Key))
            .Select(r => r.Key)
            .ToArray();

        Assert.True(missing.Length == 0,
            $"Implemented requirements without a test named R###_...: {string.Join(", ", missing)}");
    }

    /// <summary>The reverse: a test cannot claim a requirement ID that requirements.md does not know.</summary>
    [Fact]
    public void EveryTestId_ExistsInRequirements()
    {
        Dictionary<string, string> requirements = ReadRequirements();
        string[] unknown = TestMethodIds().Where(id => !requirements.ContainsKey(id)).ToArray();
        Assert.True(unknown.Length == 0,
            $"Tests named after requirement IDs that are not in docs/requirements.md: {string.Join(", ", unknown)}");
    }

    /// <summary>
    /// The README names scripts, folders and files; a rename leaves it pointing at nothing, and no
    /// other check notices (ADR 0011).
    /// </summary>
    [Fact]
    public void Readme_NamesOnlyPathsThatExist()
    {
        string root = TestData.FindRepoRoot();
        HashSet<string> fileNames = FileNamesOutsideBuildOutput(root);
        List<string> missing = [];
        foreach (string path in PathReferences(File.ReadAllText(Path.Combine(root, "README.md"))))
        {
            bool exists = IsUnderTopLevelFolder(path)
                ? File.Exists(Path.Combine(root, path)) || Directory.Exists(Path.Combine(root, path))
                : fileNames.Contains(path);
            if (!exists && !AbsentOnPurpose.Contains(path))
            {
                missing.Add(path);
            }
        }

        Assert.True(missing.Count == 0,
            $"Paths named in README.md that do not exist: {string.Join(", ", missing)}");
    }

    /// <summary>
    /// A rule is cited by its name in quotes, never by its number, which changes when the list
    /// does (the opening of .claude/rules/process.md, ADR 0028). Checked in the files a session reads for its rules
    /// and its steps. Lines are joined first, comment markers dropped, so a citation that wraps is
    /// read whole.
    /// </summary>
    [Fact]
    public void ProcessFiles_CiteNoRuleByItsNumber()
    {
        string root = TestData.FindRepoRoot();
        List<string> numbered = [];
        foreach (string file in ProcessFiles(root))
        {
            string text = LineBreak().Replace(File.ReadAllText(file).ReplaceLineEndings("\n"), " ");
            foreach (Match m in RuleNumber().Matches(text))
            {
                numbered.Add($"{Path.GetRelativePath(root, file)}: '{m.Value}'");
            }
        }

        Assert.True(numbered.Count == 0,
            $"Rules cited by their number: {string.Join(", ", numbered)}");
    }

    [Theory]
    [InlineData("(rule 15)", true)]
    [InlineData("RULE 4", true)]
    [InlineData("rule-15", true)]
    [InlineData("rule #15", true)]
    [InlineData("rules 3 and 4", true)]
    [InlineData("the rules of the process", false)]
    [InlineData("overrule 5", false)]
    public void RuleNumber_FlagsARuleCitedByItsNumber(string text, bool flagged)
    {
        Assert.Equal(flagged, RuleNumber().IsMatch(text));
    }

    /// <summary>
    /// Every decision a living file cites, "ADR NNNN" alone, in a list or a range, broken across
    /// lines or not, is a record in docs/decisions/. The records themselves are left out, since
    /// they also cite FlatCheck's records by FlatCheck's numbers, and so are the plans, which are
    /// history.
    /// </summary>
    [Fact]
    public void EveryCitedDecision_IsARecord()
    {
        string root = TestData.FindRepoRoot();
        HashSet<string> recorded = Directory.EnumerateFiles(Path.Combine(root, "docs", "decisions"), "*.md")
            .Select(f => DecisionFile().Match(Path.GetFileName(f)))
            .Where(m => m.Success)
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
        List<string> missing = [];
        int cited = 0;
        foreach (string file in LivingTextFiles(root))
        {
            string text = File.ReadAllText(file);
            if (Path.GetRelativePath(root, file) == "CHANGELOG.md")
            {
                text = UnreleasedSection().Match(text).Value;
            }

            foreach (Match citation in Citation().Matches(text))
            {
                cited += citation.Groups["n"].Captures.Count;
                missing.AddRange(citation.Groups["n"].Captures
                    .Where(n => !recorded.Contains(n.Value))
                    .Select(n => Path.GetRelativePath(root, file).Replace('\\', '/') + ": ADR " + n.Value));
            }
        }

        // Without this, a scan that reads no file, or misses a whole kind of file, would pass:
        // 140 citations were counted on 2026-11-11.
        Assert.True(recorded.Count > 1 && cited > 100, $"{recorded.Count} records, {cited} citations: the scan is broken");
        Assert.True(missing.Count == 0, $"Decisions cited but not in docs/decisions/: {string.Join(", ", missing)}");
    }

    /// <summary>Table rows of docs/requirements.md: "| R-001 | implemented | ..." => R001 => implemented.</summary>
    private static Dictionary<string, string> ReadRequirements()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "docs", "requirements.md");
        Dictionary<string, string> result = new(StringComparer.Ordinal);
        foreach (string line in File.ReadLines(path))
        {
            Match m = RequirementRow().Match(line);
            if (m.Success)
            {
                result["R" + m.Groups[1].Value] = m.Groups[2].Value;
            }
        }

        Assert.NotEmpty(result);
        return result;
    }

    /// <summary>
    /// Every test method whose name starts with R### followed by an underscore: those of this
    /// assembly, by reflection, and those of NotepadDark10.UiTests, from its .cs files, since an
    /// assembly built for Windows' desktop cannot be loaded here (ADR 0044).
    /// </summary>
    private static HashSet<string> TestMethodIds()
    {
        HashSet<string> ids = typeof(RepoInvariantTests).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Select(m => TestName().Match(m.Name))
            .Where(m => m.Success)
            .Select(m => "R" + m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        string uiTests = Path.Combine(TestData.FindRepoRoot(), "tests", "NotepadDark10.UiTests");
        Assert.True(Directory.Exists(uiTests), $"{uiTests} is missing: the R### names of the UI tests are read there");
        IEnumerable<string> sources = Directory.EnumerateFiles(uiTests, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(uiTests, file).Split(Path.DirectorySeparatorChar)
                .Any(folder => NotRepositoryFiles.Contains(folder)));
        foreach (string file in sources)
        {
            ids.UnionWith(TestMethodDeclaration().Matches(File.ReadAllText(file)).Select(m => "R" + m.Groups[1].Value));
        }

        return ids;
    }

    /// <summary>First segments that make a code span a path relative to the repository root.</summary>
    private static readonly string[] TopLevelFolders =
        ["scripts/", "docs/", "tests/", "src/", ".claude/", ".github/", ".config/"];

    /// <summary>Folders holding build output or local copies: bin/ has copies of docs that would hide a rename.</summary>
    private static readonly HashSet<string> NotRepositoryFiles = new(StringComparer.Ordinal)
    {
        "bin", "obj", "StrykerOutput", "artifacts", "TestResults", ".vs", ".git", "worktrees",
    };

    /// <summary>Named in the README on purpose although absent. A new entry is the owner's decision (ADR 0011).</summary>
    private static readonly HashSet<string> AbsentOnPurpose = new(StringComparer.Ordinal)
    {
        "settings.local.json",   // machine-local, git-ignored
        "tests/testdata/large/", // git-ignored; exists only where the large data is
    };

    /// <summary>The folders whose files are not living text: build output, history, other checkouts.</summary>
    private static readonly string[] NotLiving =
    [
        "bin", "obj", ".git", ".vs", "artifacts", "TestResults", "StrykerOutput",
        Path.Combine(".claude", "worktrees"), Path.Combine("docs", "plans"), Path.Combine("docs", "decisions"),
        Path.Combine("tests", "testdata", "large"),
    ];

    private static readonly string[] TextExtensions =
    [
        ".md", ".cs", ".xaml", ".manifest", ".ps1", ".json", ".props", ".yml", ".csproj", ".editorconfig", ".gitattributes",
        ".gitignore",
    ];

    /// <summary>
    /// Inline code spans without spaces or placeholders, plus the script after each -File, kept
    /// when they look like a path: under a top-level folder of the repository, or a bare file name.
    /// </summary>
    private static IEnumerable<string> PathReferences(string markdown)
    {
        string text = markdown.ReplaceLineEndings("\n");
        string prose = FencedBlock().Replace(text, string.Empty);
        IEnumerable<string> spans = InlineCode().Matches(prose).Select(m => m.Groups[1].Value);
        IEnumerable<string> scripts = FileArgument().Matches(text).Select(m => m.Groups[1].Value);
        return spans.Concat(scripts)
            .Where(s => !NotAPath().IsMatch(s))
            .Where(s => IsUnderTopLevelFolder(s) || BareFileName().IsMatch(s))
            .Distinct(StringComparer.Ordinal);
    }

    private static bool IsUnderTopLevelFolder(string path) =>
        TopLevelFolders.Any(folder => path.StartsWith(folder, StringComparison.Ordinal));

    private static HashSet<string> FileNamesOutsideBuildOutput(string root)
    {
        HashSet<string> names = new(StringComparer.Ordinal);
        Stack<string> folders = new();
        folders.Push(root);
        while (folders.Count > 0)
        {
            string folder = folders.Pop();
            foreach (string file in Directory.EnumerateFiles(folder))
            {
                names.Add(Path.GetFileName(file));
            }

            foreach (string sub in Directory.EnumerateDirectories(folder))
            {
                if (!NotRepositoryFiles.Contains(Path.GetFileName(sub)))
                {
                    folders.Push(sub);
                }
            }
        }

        return names;
    }

    /// <summary>The files a session reads for its rules and steps: CLAUDE.md, the rules, the skills, the agents and the scripts.</summary>
    private static IEnumerable<string> ProcessFiles(string root)
    {
        yield return Path.Combine(root, "CLAUDE.md");
        foreach (string folder in new[] { "scripts", Path.Combine(".claude", "rules"), Path.Combine(".claude", "skills"), Path.Combine(".claude", "agents") })
        {
            foreach (string file in Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
            {
                yield return file;
            }
        }
    }

    /// <summary>The text files of the repository a session reads and edits, the git hooks included.</summary>
    private static IEnumerable<string> LivingTextFiles(string root)
    {
        Stack<string> pending = new();
        pending.Push(root);
        while (pending.Count > 0)
        {
            string folder = pending.Pop();
            foreach (string file in Directory.EnumerateFiles(folder))
            {
                string name = Path.GetFileName(file);
                bool inHooks = Path.GetFileName(folder) == "hooks" && Path.GetExtension(name).Length == 0;
                if (inHooks || TextExtensions.Contains(Path.GetExtension(name)) || TextExtensions.Contains(name))
                {
                    yield return file;
                }
            }

            foreach (string sub in Directory.EnumerateDirectories(folder))
            {
                string relative = Path.GetRelativePath(root, sub);
                if (!NotLiving.Contains(Path.GetFileName(sub)) && !NotLiving.Contains(relative))
                {
                    pending.Push(sub);
                }
            }
        }
    }

    [GeneratedRegex(@"<Version>([^<]+)</Version>")]
    private static partial Regex VersionElement();

    [GeneratedRegex(@"^\|\s*R-(\d{3})\s*\|\s*(draft|accepted|implemented|dropped)\s*\|")]
    private static partial Regex RequirementRow();

    [GeneratedRegex(@"^R(\d{3})_")]
    private static partial Regex TestName();

    /// <summary>"void R004_Name(" or "Task R004_Name(": a method named after a requirement, in C# source.</summary>
    [GeneratedRegex(@"\b(?:void|Task)\s+R(\d{3})_\w*\s*\(")]
    private static partial Regex TestMethodDeclaration();

    [GeneratedRegex(@"^[ \t]*```.*?^[ \t]*```[ \t]*$", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex FencedBlock();

    [GeneratedRegex(@"(?<!`)`([^`\n]+)`(?!`)")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"-File\s+([^\s`]+)")]
    private static partial Regex FileArgument();

    [GeneratedRegex(@"[\s<>*\[\]|]")]
    private static partial Regex NotAPath();

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.-]*\.(md|ps1|json|props|yml|sln|csproj|cs)$")]
    private static partial Regex BareFileName();

    /// <summary>A line break with the next line's indentation and comment marker.</summary>
    [GeneratedRegex(@"\n[ \t]*(?:#[ \t]*)?")]
    private static partial Regex LineBreak();

    /// <summary>"rule 15", "RULE 15", "rule-15", "rule #15", "rules 3 and 4": a rule cited by its number.</summary>
    [GeneratedRegex(@"(?i)\brules?[-\s#]{0,2}\d+\b")]
    private static partial Regex RuleNumber();

    /// <summary>"ADR 0013", "ADRs 0017, 0018 and 0028", "ADR 0019 to 0021", with any white space or comment marker between the words.</summary>
    [GeneratedRegex(@"\bADRs?(?:\s|#|/)+(?<n>\d{4})\b(?:(?:,(?:\s|#|/)*(?:(?:and|or|to)(?:\s|#|/)+)?|(?:\s|#|/)+(?:and|or|to)(?:\s|#|/)+)(?<n>\d{4})\b)*")]
    private static partial Regex Citation();

    [GeneratedRegex(@"^(\d{4})-.+\.md$")]
    private static partial Regex DecisionFile();

    [GeneratedRegex(@"^## \[Unreleased\]\s*$.*?(?=^## \[|\z)", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex UnreleasedSection();
}
