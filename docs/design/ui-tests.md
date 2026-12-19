# The tests that need WPF

**Covers:** `tests/NotepadDark10.UiTests/StaThread.cs`, `tests/NotepadDark10.UiTests/AppProcess.cs`,
`tests/NotepadDark10.UiTests/AssemblyInfo.cs` and `tests/NotepadDark10.UiTests/NotepadDark10.UiTests.csproj`.

`NotepadDark10.UiTests` holds the tests that cannot run without WPF or the desktop. Why they are a
project of their own, and why some stay out of the gate, is ADR 0044; this note says how the
support files work and what each kind of test may do.

## The kinds of test

| Kind | Category | In the gate | What it may do |
| --- | --- | --- | --- |
| In-process | none | yes | Build WPF objects on the STA thread below: windows, controls, templates, palettes. Never show a window, activate it or give it the keyboard, so the owner's desktop is untouched. Under 20 s in all. |
| Desktop | `Desktop` | no | Start `NotepadDark10.exe` through `AppProcess` and drive it with UI Automation and `SendInput`. Its window comes to the front and takes the keyboard and the mouse while the test runs: the session says so before it runs them. |
| Validation | `Validation` | no | Measure a figure of `docs/validation.json`; `/validate` runs them. |
| Assets | `Assets` | no | Generators run on purpose, such as the icon. |
| Installer | `Installer` | no | The installer, in the virtual machine (stage 22 of the plan decides where they live). |

`process.json`'s `testFilter` is what keeps the last four out of the gate; a category is put on
the test class or the method with `[Trait("Category", "...")]`. `AssemblyInfo.cs` turns test
parallelism off for the whole assembly: the in-process tests share one thread, and the desktop
tests one desktop.

## The STA thread

WPF objects belong to the thread that made them, which must be STA and should run a dispatcher
loop, so that work a test queues on it (a layout pass, a `Dispatcher.InvokeAsync`) runs. xUnit
runs tests on pool threads, which are MTA. `StaThread` is one STA thread running
`Dispatcher.Run()`; it is the collection fixture of `OnStaThread`, so xUnit makes it once, before
the first test of a class marked `[Collection(OnStaThread.Name)]`, and shuts its dispatcher down
after the collection's last test. One thread for the assembly, not one per test, because WPF
keeps state per thread and per process (the `Application`, once there is one, is unique to the
process and bound to its thread).

A test runs its body there with `Ui.Run(() => ...)`, which waits for the body and returns its
value. An exception the body throws is caught on the STA thread and rethrown on the test's thread
with its original stack (`ExceptionDispatchInfo`), so it fails the test as any assertion does,
and the dispatcher never sees it. `Ui.Run` outside the collection throws, saying which attribute
is missing.

No `Application` is made yet: a `Window` and its XAML load without one. The stage that first
needs the App's resources (the themes) makes it here, once, on this thread.

## AppProcess

`AppProcess.Start(arguments)` starts the `NotepadDark10.exe` the build made, in the App's own
output folder. The test project finds it without searching: a target in
`NotepadDark10.UiTests.csproj`, run after the project references resolve, takes the App's
`NotepadDark10.dll` from them and writes the path of the `.exe` beside it into the test assembly
as the metadata `NotepadDark10Exe`; `AppProcess.ExePath` reads it back. A test run with
`--no-build` therefore starts what the last build made.

The program starts with `APPDATA` set to a new folder under `%TEMP%\NotepadDark10.UiTests\`, so
that it reads and writes no settings of the owner's (stage 10 keeps them in
`%APPDATA%\NotepadDark10\`). `Start` waits, polling every 100 ms for up to 30 s, until UI
Automation shows a top-level window of the process, and returns with it as `MainWindow`; a
program that ends first, or shows nothing in time, fails the test and is killed.

Disposing closes the program as its close button would (`CloseMainWindow`, a `WM_CLOSE`), kills
it and what it started if it is still running 5 s later (a save prompt, once there is one,
would hold it), and deletes the `APPDATA` folder; a folder still held open is left to `%TEMP%`.
