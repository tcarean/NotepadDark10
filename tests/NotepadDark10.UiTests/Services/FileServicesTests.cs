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
using System.Windows.Threading;
using NotepadDark10.App.Services;
using Xunit;

namespace NotepadDark10.UiTests.Services;

/// <summary>The runner of long work and the stock file dialogs, as far as they go without showing anything.</summary>
[Collection(OnStaThread.Name)]
public class FileServicesTests
{
    /// <summary>The work runs on another thread while this one takes its messages, and its result comes back here (R-056).</summary>
    [Fact]
    public void R056_TheRunner_WorksOnAnotherThread_WhileTheDispatcherRuns()
    {
        Ui.Run(() =>
        {
            using ManualResetEventSlim taken = new();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, taken.Set);

            int thread = new DispatcherRunner().Run(() =>
            {
                Assert.True(taken.Wait(TimeSpan.FromSeconds(10)), "the dispatcher took nothing meanwhile");
                return Environment.CurrentManagedThreadId;
            });

            Assert.NotEqual(Environment.CurrentManagedThreadId, thread);
        });
    }

    [Fact]
    public void TheRunner_ThrowsWhatTheWorkThrew()
    {
        Ui.Run(() => Assert.Throws<IOException>(() => new DispatcherRunner().Run<int>(() => throw new IOException("full"))));
    }

    /// <summary>The two file types of Notepad's dialogs, the first selected (R-022).</summary>
    [Fact]
    public void R022_TheDialogsFilters_AreNotepads()
    {
        Assert.Equal("Text Documents (*.txt)|*.txt|All Files  (*.*)|*.*", StockFileDialogs.Filter);
    }
}
