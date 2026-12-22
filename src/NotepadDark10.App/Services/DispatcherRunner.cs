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

using System.Windows.Input;
using System.Windows.Threading;
using NotepadDark10.Core.Shell;

namespace NotepadDark10.App.Services;

/// <summary>
/// Runs work on the thread pool while the calling UI thread takes its messages, as it does while a
/// dialog shows, with the wait cursor over the whole program.
/// </summary>
internal sealed class DispatcherRunner : IBackgroundRunner
{
    /// <inheritdoc/>
    public T Run<T>(Func<T> work, bool mayGiveUp = false)
    {
        DispatcherFrame frame = new();
        Task<T> task = Task.Run(work);
        task.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
        Cursor? before = Mouse.OverrideCursor;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            // Ends early when the program shuts down: a save is still waited for below, so that it is
            // never cut short; an open would only keep Windows waiting.
            Dispatcher.PushFrame(frame);
            return mayGiveUp && frame.Dispatcher.HasShutdownStarted
                ? throw new OperationCanceledException("The program shuts down.")
                : task.GetAwaiter().GetResult();
        }
        finally
        {
            Mouse.OverrideCursor = before;
        }
    }
}
