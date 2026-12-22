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
using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Text;
using NotepadDark10.UiTests.Controls;
using Xunit;
using Xunit.Abstractions;

namespace NotepadDark10.UiTests;

/// <summary>
/// The figures of docs/validation.json that need WPF's text, measured with the real font on the
/// STA thread (docs/validation.md); the others are NotepadDark10.Tests' ValidationTests. Each run
/// prints <c>V-NNN measured X s (limit L s, expected E s +/- T)</c>, which /validate reads.
/// </summary>
[Collection(OnStaThread.Name)]
[Trait("Category", "Validation")]
public class ValidationTests(ITestOutputHelper output)
{
    /// <summary>The size of one-line-100m.txt: 104,857,600 bytes of <c>a</c> (docs/requirements.md, "How the figures are measured").</summary>
    private const long OneLineLength = 100L << 20;

    [Theory]
    [InlineData("V-004")]
    public void Case_IsWithinItsLimit(string id)
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "validation.json")));
        JsonElement c = doc.RootElement.GetProperty("cases").EnumerateArray().Single(e => e.GetProperty("id").GetString() == id);
        double limit = c.GetProperty("limit").GetDouble();
        double measured = id switch
        {
            "V-004" => SecondsFromEndToTheCaretAtTheEndOfOneLine(),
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

    /// <summary>
    /// V-004: one-line-100m.txt read into memory and indexed, shown in a text area in Consolas 11
    /// and drawn once; from End until the caret is drawn at the line's end, column 104,857,601. Then the
    /// horizontal bar dragged to its end shows the line's last character.
    /// </summary>
    private static double SecondsFromEndToTheCaretAtTheEndOfOneLine()
    {
        using TextDocument document = FileOpener.Open(OneLine(), null, new FileOpenOptions(1252, new NeverUnicode())).Document!;
        Assert.True(document.File!.Completion.Wait(TimeSpan.FromSeconds(30)));
        return Ui.Run(() =>
        {
            using TextAreaStage stage = new(document);
            Color caret = TextAreaStage.Colors[ThemeKeys.TextAreaCaret];
            Color back = TextAreaStage.Colors[ThemeKeys.TextAreaBackground];

            // The window has shown the file's start before End is pressed.
            stage.Draw();
            Stopwatch clock = Stopwatch.StartNew();
            stage.Press(Key.End);
            stage.WaitForMaps(TimeSpan.FromSeconds(30));
            long column = stage.Area.View!.CaretColumn;
            double seconds = clock.Elapsed.TotalSeconds;

            // The layout pass drew the caret into the control; WPF's render thread puts it on the
            // screen. The bitmap the test reads it from is made after the clock, as making one
            // took 140 ms once in a while, which the program never spends.
            Func<int, int, Color> pixel = stage.Draw();
            Assert.Equal(OneLineLength + 1, column);
            Assert.Equal(caret, pixel(763, 5));

            stage.Press(Key.Home);
            stage.Area.View.ScrollAcrossTo(stage.Area.View.Horizontal.LargestValue);
            pixel = stage.Draw();
            Assert.Equal(stage.Area.View.Horizontal.LargestValue, stage.Area.View.HorizontalOffset);
            Assert.Contains(Enumerable.Range(755, 8), x => Enumerable.Range(0, 18).Any(y => pixel(x, y) != back));
            Assert.All(Enumerable.Range(764, 3), x => Assert.Equal(back, pixel(x, 5)));
            return seconds;
        });
    }

    /// <summary>The path of one-line-100m.txt, written first when it is absent or of another size.</summary>
    /// <returns>The file's full path.</returns>
    private static string OneLine()
    {
        string folder = Environment.GetEnvironmentVariable("NOTEPADDARK10_TESTDATA_LARGE") ?? Path.Combine(RepoRoot(), "tests", "testdata", "large");
        string path = Path.Combine(folder, "one-line-100m.txt");
        if (!File.Exists(path) || new FileInfo(path).Length != OneLineLength)
        {
            Directory.CreateDirectory(folder);
            byte[] bytes = new byte[OneLineLength];
            Array.Fill(bytes, (byte)'a');
            File.WriteAllBytes(path, bytes);
        }

        return path;
    }

    /// <summary>The folder holding NotepadDark10.sln.</summary>
    /// <returns>Its path.</returns>
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "NotepadDark10.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("No NotepadDark10.sln above the tests.");
    }

    /// <summary>An <see cref="ITextUnicodeTest"/> that always answers no: the file is ASCII.</summary>
    private sealed class NeverUnicode : ITextUnicodeTest
    {
        public bool IsTextUnicode(ReadOnlySpan<byte> bytes, out int flags)
        {
            flags = 0;
            return false;
        }
    }
}
