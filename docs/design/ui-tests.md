# The tests that need WPF

**Covers:** `tests/NotepadDark10.UiTests/StaThread.cs`, `tests/NotepadDark10.UiTests/AppProcess.cs`,
`tests/NotepadDark10.UiTests/DesktopInput.cs`, `tests/NotepadDark10.UiTests/Fixtures.cs`,
`tests/NotepadDark10.UiTests/Desktop/FileDialogs.cs`,
`tests/NotepadDark10.UiTests/Controls/TextAreaStage.cs`,
`tests/NotepadDark10.UiTests/AssemblyInfo.cs`, `tests/NotepadDark10.UiTests/ValidationTests.cs` and `tests/NotepadDark10.UiTests/NotepadDark10.UiTests.csproj`.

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

`AppProcess.Start(line)` starts the `NotepadDark10.exe` the build made, the line after it on the command
line as a test types it, quotes and spaces included, in the App's own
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

`WaitForDialog(title)` gives a window of the program over its main one, a box of its own or one of
Windows' dialogs, which UI Automation shows under the window that owns it; `Press` presses a button
through UI Automation, so that a test takes the keyboard only for what it tests. `WaitForNewWindow`
gives the process New Window started, with its window. `FileDialogs` puts a path in the name box of one
of Windows' file dialogs and presses its button. It types the last character: a text only set there is not
taken (`file-dialogs.md`), and a test once saved its file in the owner's Documents so.

Disposing closes the program as its close button would (`CloseMainWindow`, a `WM_CLOSE`), answers
the save prompt with Don't Save, kills the program and what it started if it is still running 5 s
later (another dialog holds it), and deletes the `APPDATA` folder; a folder still held open is left to
`%TEMP%`.

## Fixtures

`Fixtures.Read(name)` reads a fixture of the Notepad reference from the repository above the tests, and
`RectOf` and `Size` turn its arrays into WPF's: the layout tests compare the program with them, in the
gate and on the desktop.

## DesktopInput

`DesktopInput.To(window)` brings the program's window to the front and sends it keys, characters,
drags, right-clicks, turns and tilts of the wheel with `SendInput`, and moves and sizes it as a
fixture of the reference measured Notepad's (`Place`). Before each input it checks that the window is
still in front and throws otherwise, so that nothing is typed into the owner's other programs;
before the mouse acts at a point, that the window there is the program's, as another program's
window can stand over part of the screen (the owner's does). The keys held with a turn of the
wheel are sent before it and let go after it, each taken in turn: WPF asks for the keys held when
it takes the turn. `TextOrigin`, the first character's cell, is the text area's corner, read
through UI Automation, and the left margin. The keys from Page Up to
Down, Insert and Delete are sent as extended keys: as the numeric keypad's, Windows lets go of
Shift for them. A test that uses the clipboard puts the owner's text back, refuses to run when
the clipboard holds anything but text, and empties it first, so that no failure prints it.
Run from a command left in the background, the tests once found no window of the program let to the
front (2026-12-22): 12 of 13 stopped at that check. Run in the foreground right after, none did. That
failure says nothing of the program.

## TextAreaStage

A `TextArea` laid out at 767 x 524 units, the size Notepad's was measured in, and never shown. It
gives each theme key a colour of its own, so that a pixel says what drew it (`Draw`), and sets the
scaling with `VisualTreeHelper.SetRootDpi`, whatever the machine's. Keys and text are raised as
WPF events from a `KeyboardDevice` of the stage's, whose Ctrl, Shift and Alt the test holds; the
control therefore asks the event for the modifiers, never `Keyboard`. WPF lets no test place the
mouse, so the stage's tests call `PointerDown`, `PointerMove`, `PointerUp` and `Wheel`, which the
control's mouse events call; the real events are the desktop test's. The control says whether it
has the keyboard through `IsActive`, which the stage overrides.
A stage shows typed text, or a document of the test's, such as a file opened with `FileOpener`.
`MainWindowTests` presses keys on a main window, never shown, through the same keyboard
(`TextAreaStage.HeldKeys`): a key tunnels from the window down to the text area, as Windows'
would. Without an `Application` that window has WPF's own templates, not the program's: the
desktop tests see those.
The map of a line over 1 MiB comes back from a worker through the dispatcher (`EditorView.Post`),
which cannot run while the test's body holds the STA thread: `WaitForMaps` pushes dispatcher
frames until the view waits for no map, then lays the control out again.

## Validation tests

`ValidationTests` here measures the cases of `docs/validation.json` that need WPF's text (V-004),
with the real font on the STA thread; the project copies `validation.json` beside its binaries,
as `NotepadDark10.Tests` does, whose own `ValidationTests` leaves those cases out. It writes the
large file it needs into the folder `NOTEPADDARK10_TESTDATA_LARGE` names, or
`tests/testdata/large/` of the checkout, when the file is absent.
