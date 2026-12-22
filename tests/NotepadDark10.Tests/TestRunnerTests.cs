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

using Xunit;

namespace NotepadDark10.Tests;

/// <summary>
/// How xUnit runs these tests (ADR 0053): each on a thread of its own, as the window's thread is in
/// the program, so a test that waits for work in the background, a file's scan or the map of a long
/// line, never holds a thread of the pool that work needs.
/// </summary>
public class TestRunnerTests
{
    [Fact]
    public void ATest_RunsOffThePool_SoTheWorkItWaitsForFindsAThread()
    {
        Assert.False(Thread.CurrentThread.IsThreadPoolThread);
    }
}
