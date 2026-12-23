# The main window

**Covers:** `src/NotepadDark10.Core/Shell/`, `src/NotepadDark10.App/App.xaml.cs`,
`src/NotepadDark10.App/Windows/MainWindow.xaml`, `src/NotepadDark10.App/Windows/MainWindow.xaml.cs`,
`src/NotepadDark10.App/Controls/StatusStrip.cs`, `src/NotepadDark10.App/Themes/Controls/Menus.xaml`,
`src/NotepadDark10.App/Themes/Controls/ScrollBars.xaml`, `src/NotepadDark10.App/Themes/MenuPlacement.cs`,
`src/NotepadDark10.App/Services/ShellService.cs`, `src/NotepadDark10.App/Services/SystemClock.cs`
and `src/NotepadDark10.App/Services/DispatcherRunner.cs`.

The window around the text area: its menus, keys, status bar and commands, the opening, saving
and closing of files, and the program's start. Stages 07 to 09 of the plan built it on the text area
(`text-area.md`) and the editing model (`editing.md`); its message boxes and save prompt are in
`app-windows.md`, Windows' Open and Save As dialogs in `file-dialogs.md`. What
Notepad does, which it copies, is in `docs/notepad-reference.md`: "Menus", "Accelerators", "Enabled
and checked", "Strings", "Files", and "Main window and text area" for the sizes and colours.

## The model

`WindowModel` is the window without a window, on the UI thread. It makes the `Editor` and the
`EditorView` of its text, the view in the font the App gives it first, and reaches the outside
through `WindowServices`: the clipboard (`IClipboard`, the editing model's), the browser, the
program started again and the recent files (`IShell`), the time (`IClock`), the user's region, the message boxes
(`IMessageBoxes`) and what the files need (`FileServices`). The App gives Windows' and its own
(`WpfClipboard`, `ShellService`, `SystemClock`, the current culture, `WindowBoxes`), made for the
window they open over; the tests give fakes.
`ShellService` leaves at that what Windows fails to start (no browser for the address, the program
moved away): a failure there never ends the program with its text. What Notepad shows then is not
measured.

- `CanExecute` and `IsChecked` are the table "Enabled and checked"; `CanExecuteFromContextMenu`
  differs from it in Select All alone, grey while the selection runs from 0 to the text's end, an
  empty text included, as Windows' edit control greys it.
- `Execute` does nothing for a command that is not enabled, as Notepad's accelerators do nothing
  then, and nothing for a command whose stage has not come (Find, Font and the others) or while a
  flow of the files is under way. An edit or a copy over a limit shows string 7 (`Report`), those of
  the text area's own keys too, which it passes on as `TextArea.EditRefused`. The edits but Copy and
  Select All end in `EditorView.EnsureCaretVisible`, as a key does (Notepad's Select All does not
  scroll).
- `PressKey` looks a key up in `Accelerators` and executes its command; it says the key is taken
  whenever it is an accelerator, enabled or not, so that the text area never sees Ctrl+C with
  nothing selected. A row matches only with exactly its keys held, as Windows matches an
  accelerator: Ctrl+Shift+Z is no Undo.
- `ZoomByWheel` adds up the turns of the wheel and zooms a step a whole notch.
- `Changed` passes on each `Editor.Changed`, and is raised once by a change of the zoom or of
  the status bar's visibility: one action, one event. A command that changes nothing raises
  none. `CloseRequested` is Exit's and Ctrl+W's: the window closes, which asks `RequestClose`.
- `StatusBar` reads the caret's line from the index, `?` until the scan has counted it, and its
  column from `EditorView.CaretColumn`, which counts from a place of a long line's map. It keeps
  a `DocumentReader` while the document stays the same: each one takes 64 KiB.

Search with Bing (`BingSearch`) reads the selection's first 127 code units and makes the address
as Notepad does, measured: a NUL as a space, spaces, tabs, CR and LF trimmed, every UTF-8 byte but
a letter's, a digit's and `-._~` escaped in capitals. It writes the escapes itself rather than
call `Uri.EscapeDataString`, which gives the same for any whole text, so that a surrogate pair cut
at 127 gives `%EF%BF%BD` as Notepad's does. The model reads the selection with room for 128 code
units, since `DocumentReader` never splits a pair: a pair across the 127th is read whole, and
`AddressFor` cuts it. Its address and Page Setup's of stage 18 are the only ones the sources may
hold (`NetworkTests`).

`MenuDefinition` holds the menus as data, `&` before the access key as Notepad's resources write
it; the App turns `&` into WPF's `_`. The texts are members of `Strings`.

## The files

`WindowModel.Files.cs` holds New, Open, Save, Save As and closing. Each is a plain method that asks,
works and answers whether it was done, since a dialog and the runner both come back to their caller:
`ConfirmDiscard` can go through Save, Save As, string 27 and a message, and New, Open or closing goes on
only on its true.

- **Changes.** `HasChanges` is the title's `*` and what the prompt asks about: the editor's
  `IsModified`, but not for an empty text that was never saved (R-077).
- **One flow at a time.** While a dialog, a box or the runner is up, the window's messages are taken,
  so another command, the close button or the end of the session can come. `InFlow` refuses each:
  `Execute` does nothing and `RequestClose` says no. So Windows ending the session behind a save prompt
  is held, without a second prompt. `RequestSessionEnd` lets the session end behind a dialog, a box or a
  large file being opened when there are no changes to lose, but never while a large file is saved.
- **A large file** (`BackgroundLimit`, 16 MiB) is opened and saved by the `IBackgroundRunner`, and looked
  through for string 27 too. `DispatcherRunner` runs the work on the thread pool and a dispatcher frame
  meanwhile, as a dialog does, with the wait cursor; it waits for a save even when the program is
  shutting down, so that none is cut short, and gives up an open, which would only hold Windows up
  (`mayGiveUp`; the flow then ends without a word). The model is `IsBusy` then: the window makes the text area
  take no input (`TextArea.TakesInput`), which would be lost or would move the caret the save holds
  (`editing.md`); it repaints and scrolls. A smaller file is dealt with on the UI thread, where what is
  typed meanwhile waits its turn instead of being refused.
- **A save** gives up the moves that wait for a long line's map, then takes the text as it is with the
  place of the view's top line, which comes back in the saved text's positions, so that the view does not
  move while the new file's lines are not counted yet.
- **What fails.** On opening: string 8, string 26 when Windows denies access, else Windows' text for the
  error. On saving: string 7 for a file over 4 GiB; for any other failure of Ctrl+S but a full disk, Save
  As on the file's name with no message; once the name is chosen, and on a full disk, string 26 or
  Windows' text (R-030, ADR 0055). A text that would lose characters in ANSI has its file tried first
  (`DocumentSaver.CanWrite`, `editing.md`), so that Save As opens before string 27 asks; it opens after
  string 27's OK only for what the save alone can meet. An error without a code of Windows' shows string 1
  or 14, as the text of code 0 says that all went well. Memory that runs out in the work shows string 7,
  and the text stays.
- **A file that can no longer be read** while it shows, which only a held one can be (R-059), meets the
  program in three places. A layout pass that cannot read keeps what was drawn and tells once
  (`TextArea.ReadFailed`), after the pass, since no window may open during it. A key or a command throws up
  to the dispatcher: `App` gives the error to `ReportReadError`, which shows it, and the program goes on. The
  editor has then done the whole of an edit or nothing of it (`editing.md`), and the view shows the text it
  has (`text-area.md`, "The view"). A flow tells it itself and stops (`InFlow`): were the error to leave
  the window's closing or the session's end, WPF would close the window or let the session end, the
  changes lost. Only errors of files are taken so; any other still ends the program.

The end of the session comes to `App.OnSessionEnding`, which asks the window (`ConfirmSessionEnd`, the
model's `RequestSessionEnd`). After a yes WPF shuts the program down and closes the window, whose
`OnClosing` must not ask again.

- **After OK in string 27** the save says so (`SaveRequest.LosesCharacters`), and the text comes back read
  anew from the file, as it was saved (`editing.md`, "After the save"; ADR 0056).
- **A dropped file** (`OpenPath`) is one more flow. The window takes files alone, and only while no flow is
  under way (`TakesFiles`), and offers a copy or a link: after a move Explorer would delete the file. It
  opens the first file once the drop is answered (`Dispatcher.BeginInvoke`): Explorer waits for the
  answer, and the save prompt would hold it. WPF cuts a dropped path at 260 characters, which Explorer does
  not give, but another program may: such a file is then not found.
- **Recent files.** Every file that shows goes to `IShell.AddToRecentFiles` (R-079), whichever way it
  came; a file saved under a new name was added by the Save As dialog.
- **A file that starts with `.LOG`** gets the time and date in the same place (`ShowOrTell`), as text typed at
  its end (R-081): so Undo, the `*` and the save prompt need nothing of their own. `SaveTo` does the same after
  a save that lost characters, once the text read anew is in the window, and puts the selection back.

## The start

`App.OnStartup` parses the command line, shows the window and then gives it the request
(`WindowModel.StartWith`): string 2 and the errors stand over the window, as Notepad's do. A small file is
read before the window is first drawn, so no `Untitled` flashes. A request to print ends the program at
once until stage 18.

The line is Windows' own (`Kernel32.GetCommandLine`). `Environment.CommandLine` is put together again from
the arguments: two spaces in a path become one, and its quotes are gone.

- `CommandLine.Parse` takes the line apart as Notepad does, without touching a file: a switch is its
  letters, whatever follows; what is not understood is a path.
- `PathAtStart` makes a path whole when it names a folder and stood without quotes, and adds `.txt` to one
  without an extension when there is no such file. `HasExtension` sees what Windows' `PathFindExtension`
  does, which `Path.GetExtension` does not: `a.` has one, `a.b c` has none.
- Only error 2, the file missing in a folder that is there, asks string 2. Cancel closes the window
  after the flow has ended, during which it would refuse to.
- String 2 and the errors of the start name the path as typed; the file itself is opened by its name as the
  disk has it (`NameOnDisk`), as every file is, and the title and the save prompt show that.
- The path as it was typed decides the name Save As offers (`typedPath`): the dialog is given the file by
  it, and Windows finds none by `C:/a.txt`, so that none is offered, as in Notepad (`NameToOffer`). A path
  without a folder is offered itself. Another text, or a Save As, forgets it.

## The view stays thin

`MainWindow` builds its `Menu` and the text area's `ContextMenu` from the definitions, each item's
command in its `Tag`, and gives the model's view to the text area (`TextAreaHost.Attach`), which
then lays it out in its own font. On `Changed` it shows the title, the status bar's texts and
visibility, and the zoom (`TextArea.SetZoom`, which makes a new measurer and leaves the font as it
is); on the text area's `Updated`, after each layout pass, the status bar again, since the scan
and the maps of long lines change the line and the column without an edit.

- A menu greys and checks its items as it opens (`SubmenuOpened`), the context menu its own
  (`ContextMenuOpening`); a click executes the item's command.
- `PreviewKeyDown` gives every key to `PressKey` before the text area sees it, as Notepad's
  accelerators come first, and takes F1, which does nothing (R-009). It takes Ctrl+Tab and
  Ctrl+Shift+Tab too, which no keyboard layout here makes a character and no accelerator of
  Notepad's takes, so that they do nothing (not measured in Notepad: the reference's "To
  measure"): the text area leaves them (stage 05), and WPF would move the keyboard to the menu
  bar, whose letters would then run its commands. The arrows the text area leaves, with Ctrl
  and Alt (AltGr), WPF would move the keyboard by too, up or down to the menu bar: the text
  area's host keeps them inside it (`KeyboardNavigation.DirectionalNavigation` `Contained`). A
  key with Alt comes as `Key.System`, its key in `SystemKey`. While a menu has the keyboard the
  keys are the menu's.
  The text area still takes Ctrl+A, C, V, X and Z itself (`TextArea.Press`), as stage 05 built
  it, for a text area hosted alone; in the window they never reach it.
- The context menu opens where WPF puts it after a right-click, at the mouse; after Shift+F10 or
  the Menu key, which WPF raises as the same event with the point -1, -1, from the text area's
  centre, as Notepad's. WPF gives the menu its owner after the event, then sets the menu's own
  placement, centred from the keyboard; the owner's `ContextMenuService` values win over the
  menu's, so the window sets those on the text area: `RelativePoint` to the host, scroll bars
  included, half its size in whole pixels. After a right-click it clears them. The menu takes
  them from its owner when the owner is set, and WPF lets go of the owner only once the menu's
  window is gone, on a timer after it closes (some 150 ms with menu fade): an opening before
  that, as a right-click while the menu fades or keys sent together, keeps the owner, so the
  window coerces the menu's values again itself.
- Ctrl with the wheel is the window's (`PreviewMouseWheel`): the text area leaves it.
- A tilt of the wheel comes as `WM_MOUSEHWHEEL`, for which WPF raises no event: the window
  gives it to `TextArea.Tilt` while the mouse is over the text area or its scroll bars, which
  are Notepad's edit control, and the text scrolls across by Windows' characters a notch
  (`SPI_GETWHEELSCROLLCHARS`), whole notches at a time, as the vertical wheel scrolls. The
  setting is 3 on the reference machine, where Notepad's scrolled 3; that Notepad follows
  another setting is not measured (the reference's "To measure").
- The status bar's grip sizes the window: the window answers `WM_NCHITTEST` over the grip with
  `HTBOTTOMRIGHT`, as a Win32 status bar's grip makes Windows do, while the bar shows and the
  window is not maximised.

## Drawn as Notepad's

The templates in `Themes/Controls/` and `StatusStrip` draw what the fixtures and screenshots of
stage 01 show, in whole pixels at 100 %, every colour a key of `ThemeKeys`. Text is drawn in
WPF's Display mode, whose widths of Segoe UI 9 pt are GDI's but for `Go To...` (40 against 39 px).

- **Menu bar.** 20 px: the items, 19 px high and as wide as their text and 14 px, then a row of
  `MenuBarEdge` under the last row of the items, which is `MenuBarLine`, or `MenuItemHighlight`
  under an open item.
- **Open menus.** A frame of 1 px border and 2 px of the menu's colour; an item is a grid of 32 px
  (the gutter, 28 px of `MenuGutter`, with a check mark's square of 22 px), the text column, 34 px,
  the shortcut column, right-aligned, and 18 px with a submenu's arrow, the text and shortcut
  columns shared by the menu's items (`SharedSizeGroup`), so that a menu is 84 px wider than its
  longest text and shortcut together, as Windows draws it (File: 71 + 68 + 84 = 223 px). The
  highlight is `MenuItemHighlight` with `MenuGutterHighlight` over the gutter: Windows' highlight
  is translucent. The check mark and the arrow are Windows' glyphs pixel by pixel, each pixel a
  path at the opacity the glyph covers it with.
- **Where a menu opens.** WPF turns its own placements right-aligned when Windows is set to drop
  menus to the left of the hand, as on the reference machine, where Notepad's menu bar menus still
  open on the item's left edge. So `MenuPlacement` places them by hand: below the item, and a
  submenu 3 px into its item's right edge and 3 px above its top. The context menu keeps WPF's
  placement at the mouse, which follows the setting as Windows' does: Notepad's ends at the click.
  From the keyboard, `RelativePoint` does the same: the menu ends at the text area's centre, and
  opens above it where the work area's bottom leaves no room, as both placements at a point do
  and Windows' menus do (`Relative` would slide the menu up over the centre instead).
- **Status bar.** 23 px: a line of `StatusBarLine` along the top; the parts' right edges 430,
  290, 240, 120 and 16 px from the right edge, each part 2 px after the edge before it, a part
  that would start left of the bar starting at 0 and one that would end there gone, as Windows'
  status bar cuts Notepad's in a narrow window; dividers of 1 px from 2 to 21 px down, left of
  each edge; the text 2 px into its part and 3 px down; the grip's six dots. Its parts are
  `TextBlock`s named for UI Automation as Notepad's panes are.
- **Scroll bars.** 17 px, of which the row or column on the text's side is `ScrollBarEdge`, as
  Windows leaves it in the edit control's colour; the thumb leaves one pixel of the track on the
  other side; the arrows' glyphs are written out pixel by pixel.

## Where it differs from Notepad

Known on 2026-12-22:

- A menu opened from the keyboard highlights its first enabled item; Notepad's highlights the
  first item, a grey one too, in `#E6E6E6`, and its arrow keys stop on grey items, which WPF's
  skip (a disabled `MenuItem` cannot have the focus). For stage 20, with the keyboard.
- The open menus have no drop shadow; Windows draws one around Notepad's. For stage 19, with
  the other differences from the screenshots.
- A menu with no room below its menu bar item, or a submenu with none right of its item, slides
  onto the screen over its item (`MenuPlacement` gives WPF one place); Windows opens a menu
  above or left of its item then, which was not measured on Notepad's. For stage 19.
- `MenuPlacement` and the templates count in pixels at 100 %: stage 19 settles the other
  scalings.

## What was measured (2026-12-22, reference machine)

- The window at 800 x 600 px at 100,100, beside `main-empty.png`, read from the screen: the
  menu bar, the text area, both scroll bars and the status bar differ in no pixel. The menus
  opened from the keyboard beside `menu-<menu>.png`: File, Format and Zoom differ in no pixel,
  View in one of the check mark; Edit in its states alone (the text and the clipboard differed)
  and in the first item highlighted, above.
- `R006_TheMainWindowMatchesNotepad`: every menu bar item, every item of every open menu (Help's
  first, not its width), every status bar part and the text area within 2 px of the fixtures;
  every open menu's window on Notepad's rectangle to the pixel.
- The owner's desktop has another program's window over part of the screen: the desktop tests'
  mouse refuses a point where another window is on top (`DesktopInput`).
