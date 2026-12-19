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

using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using Xunit;

namespace NotepadDark10.UiTests;

/// <summary>
/// The one STA thread of the test assembly, running a <see cref="Dispatcher"/> loop, on which the
/// in-process tests build WPF objects. xUnit makes it once, as the fixture of
/// <see cref="OnStaThread"/>, and shuts it down after the collection's last test.
/// </summary>
public sealed class StaThread : IDisposable
{
    /// <summary>The thread the fixture made, while it runs; <see cref="Ui"/> reaches it here.</summary>
    private static StaThread? current;

    private readonly Thread thread;
    private readonly Dispatcher dispatcher;

    /// <summary>Starts the thread and waits until its dispatcher runs.</summary>
    public StaThread()
    {
        Dispatcher? started = null;
        using ManualResetEventSlim ready = new();
        thread = new Thread(() =>
        {
            started = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "UiTests STA",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        dispatcher = started!;
        current = this;
    }

    /// <summary>The running thread.</summary>
    /// <exception cref="InvalidOperationException">No test class of <see cref="OnStaThread"/> is running.</exception>
    internal static StaThread Current => current
        ?? throw new InvalidOperationException($"No STA thread: put the test class in [Collection(OnStaThread.Name)].");

    /// <summary>Runs <paramref name="body"/> on the thread, waits for it, and rethrows what it threw.</summary>
    /// <typeparam name="T">What the body returns.</typeparam>
    /// <param name="body">The code to run; it may create and read WPF objects.</param>
    /// <returns>What the body returned.</returns>
    internal T Run<T>(Func<T> body)
    {
        T result = default!;
        ExceptionDispatchInfo? thrown = null;
        dispatcher.Invoke(() =>
        {
            try
            {
                result = body();
            }
            catch (Exception e)
            {
                thrown = ExceptionDispatchInfo.Capture(e);
            }
        });
        thrown?.Throw();
        return result;
    }

    /// <summary>Stops the dispatcher loop and waits up to 10 s for the thread to end.</summary>
    public void Dispose()
    {
        current = null;
        dispatcher.InvokeShutdown();
        thread.Join(TimeSpan.FromSeconds(10));
    }
}

/// <summary>The collection of the in-process tests: they share the <see cref="StaThread"/>.</summary>
[CollectionDefinition(Name)]
public sealed class OnStaThread : ICollectionFixture<StaThread>
{
    /// <summary>The collection's name, for <c>[Collection(OnStaThread.Name)]</c>.</summary>
    public const string Name = "Ui";
}

/// <summary>Runs a test's body on the <see cref="StaThread"/>: <c>Ui.Run(() => ...)</c>.</summary>
internal static class Ui
{
    /// <summary>Runs <paramref name="body"/> on the STA thread and rethrows what it threw.</summary>
    /// <param name="body">The code to run.</param>
    public static void Run(Action body) => StaThread.Current.Run(() =>
    {
        body();
        return true;
    });

    /// <summary>Runs <paramref name="body"/> on the STA thread and rethrows what it threw.</summary>
    /// <typeparam name="T">What the body returns.</typeparam>
    /// <param name="body">The code to run.</param>
    /// <returns>What the body returned.</returns>
    public static T Run<T>(Func<T> body) => StaThread.Current.Run(body);
}
