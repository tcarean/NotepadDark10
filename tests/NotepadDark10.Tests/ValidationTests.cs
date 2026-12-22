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

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;
using NotepadDark10.Tests.Layout;
using NotepadDark10.Tests.Shell;
using Xunit;
using Xunit.Abstractions;

namespace NotepadDark10.Tests;

/// <summary>
/// The figures of docs/validation.json, one theory case each (docs/validation.md). Each run prints
/// <c>V-NNN measured X s (limit L s, expected E s +/- T)</c>, which /validate reads, and fails when
/// the figure passes the requirement's limit or drifts above its recorded value by more than the
/// tolerance. Out of the gate: process.json's testFilter leaves the category out.
/// </summary>
[Trait("Category", "Validation")]
public class ValidationTests(ITestOutputHelper output)
{
    /// <summary>The options of the reference machine; the generated files are ASCII, so Windows' answer plays no part.</summary>
    private static readonly FileOpenOptions Options = new(1252, new NeverUnicode());

    /// <summary>An <see cref="ITextUnicodeTest"/> that always answers no.</summary>
    private sealed class NeverUnicode : ITextUnicodeTest
    {
        public bool IsTextUnicode(ReadOnlySpan<byte> bytes, out int flags)
        {
            flags = 0;
            return false;
        }
    }

    /// <summary>The cases that need WPF's text, which NotepadDark10.UiTests' own ValidationTests measures.</summary>
    private static readonly string[] MeasuredWithWpf = ["V-004"];

    /// <summary>The IDs of the cases in docs/validation.json measured here.</summary>
    public static TheoryData<string> Cases()
    {
        TheoryData<string> ids = [];
        foreach (JsonElement c in Load().RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = c.GetProperty("id").GetString()!;
            if (!MeasuredWithWpf.Contains(id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    private static JsonDocument Load() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "validation.json")));

    [Theory]
    [MemberData(nameof(Cases))]
    public void Case_IsWithinItsLimit(string id)
    {
        using JsonDocument doc = Load();
        JsonElement c = doc.RootElement.GetProperty("cases").EnumerateArray().Single(e => e.GetProperty("id").GetString() == id);
        double limit = c.GetProperty("limit").GetDouble();
        double measured = id switch
        {
            "V-001" => SecondsToCountTheLinesOfBig(),
            "V-002" => SecondsToCountTheCharactersOfOneLine(),
            "V-003" => SecondsToSaveBigAfterOneEdit(),
            _ => throw new InvalidOperationException($"{id} has no measurement in ValidationTests"),
        };

        JsonElement expected = c.GetProperty("expected");
        JsonElement tolerance = c.GetProperty("tolerance");
        string recorded = expected.ValueKind == JsonValueKind.Number
            ? string.Create(CultureInfo.InvariantCulture, $"expected {expected.GetDouble()} s +/- {tolerance.GetDouble()}")
            : "expected not recorded";
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{id} measured {measured:F3} s (limit {limit} s, {recorded})"));

        Assert.True(measured <= limit, $"{id}: {measured:F3} s is over the limit of {limit} s");
        if (expected.ValueKind == JsonValueKind.Number)
        {
            Assert.True(measured <= expected.GetDouble() + tolerance.GetDouble(),
                $"{id}: {measured:F3} s drifted above the recorded {expected.GetDouble()} s +/- {tolerance.GetDouble()}");
        }
    }

    /// <summary>V-001: from Open until the index of big-1g.txt is complete and counts its 13,421,773 lines.</summary>
    private static double SecondsToCountTheLinesOfBig()
    {
        string path = LargeFiles.Ensure(LargeFiles.Big);
        Stopwatch clock = Stopwatch.StartNew();
        using TextDocument doc = FileOpener.Open(path, null, Options).Document!;
        doc.File!.Completion.Wait();
        Assert.True(new DocumentReader(doc).TryGetLineCount(out long lines));
        double seconds = clock.Elapsed.TotalSeconds;
        Assert.Equal(LargeFiles.BigFullLines + 1L, lines);
        return seconds;
    }

    /// <summary>V-002: from Open until one-line-100m.txt is counted, 104,857,600 characters on one line.</summary>
    private static double SecondsToCountTheCharactersOfOneLine()
    {
        string path = LargeFiles.Ensure(LargeFiles.OneLine);
        Stopwatch clock = Stopwatch.StartNew();
        using TextDocument doc = FileOpener.Open(path, null, Options).Document!;
        doc.File!.Completion.Wait();
        DocumentReader reader = new(doc);
        long chars = reader.CountChars(0, doc.Length);
        Assert.True(reader.TryGetLineCount(out long lines));
        double seconds = clock.Elapsed.TotalSeconds;
        Assert.Equal(LargeFiles.OneLineLength, chars);
        Assert.Equal(1, lines);
        return seconds;
    }

    /// <summary>V-003: a copy of big-1g.txt saved over itself by the window's Save after one x typed at line 1, until the title has lost its *.</summary>
    private static double SecondsToSaveBigAfterOneEdit()
    {
        string copy = Path.Combine(TestData.LargeFolder, $"save-{Guid.NewGuid():N}.txt");
        File.Copy(LargeFiles.Ensure(LargeFiles.Big), copy);
        try
        {
            // On the disk before the clock starts, as a file the user opens is: else the save
            // also waits for the copy's own gigabyte.
            using (FileStream settled = new(copy, FileMode.Open, FileAccess.ReadWrite))
            {
                settled.Flush(flushToDisk: true);
            }

            FakeFiles files = new();
            WindowModel model = new(FileOpener.Open(copy, null, Options).Document!, new FixedMeasurer(), files.Services(new FakeClipboard(), null!, null!));
            model.View.Resize(767, 524, 4, 3);
            Editor editor = model.Editor;
            editor.Document.File!.Completion.Wait();
            editor.TypeText("x");
            Assert.StartsWith("*", model.Title, StringComparison.Ordinal);
            Stopwatch clock = Stopwatch.StartNew();
            model.Execute(CommandId.Save);
            double seconds = clock.Elapsed.TotalSeconds;
            Assert.Equal(["background"], files.Log);
            Assert.False(model.Title.StartsWith('*'), "the title keeps its * after Save");
            Assert.Equal((LargeFiles.BigLength + 1, 1L), (editor.Document.Length, editor.Caret));
            editor.Document.Dispose();
            Assert.Equal(LargeFiles.BigLength + 1, new FileInfo(copy).Length);
            return seconds;
        }
        finally
        {
            File.Delete(copy);
        }
    }
}
