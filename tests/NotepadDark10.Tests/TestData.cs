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

namespace NotepadDark10.Tests;

/// <summary>Where the fixtures are at run time. Large files are resolved through NOTEPADDARK10_TESTDATA_LARGE.</summary>
internal static class TestData
{
    public static string Root => Path.Combine(AppContext.BaseDirectory, "testdata");

    public static string Fixture(string name) => Path.Combine(Root, "fixtures", name);

    /// <summary>
    /// A large file that is not in the repo. Returns null when it is absent, so the test can
    /// Skip with a clear message instead of failing on a machine that does not have the data.
    /// </summary>
    public static string? Large(string name)
    {
        string path = Path.Combine(LargeFolder, name);
        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// The folder of the large files: NOTEPADDARK10_TESTDATA_LARGE when it is set, else
    /// tests/testdata/large/ of the checkout the tests were built in.
    /// </summary>
    public static string LargeFolder =>
        Environment.GetEnvironmentVariable("NOTEPADDARK10_TESTDATA_LARGE")
        ?? Path.Combine(FindRepoRoot(), "tests", "testdata", "large");

    /// <summary>The folder holding NotepadDark10.sln; the build output folder when there is none.</summary>
    public static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "NotepadDark10.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
