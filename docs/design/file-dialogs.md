# The Open and Save As dialogs

**Covers:** `src/NotepadDark10.App/Services/ShellFileDialogs.cs`, `src/NotepadDark10.App/Interop/FileDialogs/`
and `src/NotepadDark10.Core/Shell/EncodingList.cs`.

Open and Save As are Windows' own dialogs (ADR 0042) with Notepad's `Encoding:` list in them. Stage 09
of the plan built them, after a feasibility test. What Notepad's hold and do is in
`docs/notepad-reference.md`, "Open and Save As"; when they open, and what follows, is the window's
model (`window-model.md`, "The files").

## The COM pieces

`Interop/FileDialogs/` declares Windows' interfaces with `GeneratedComInterface`; nothing else knows
COM. A method's place in the interface is its place in Windows' table, so every method up to the last
one called is declared, in the order of Windows' header (`ShObjIdl_core.h`), those not called with plain
handles. Leaving one out, or two in the wrong order, calls another method without a warning.

- `IFileDialog` serves both dialogs; `IFileSaveDialog`, declared as far as `SetSaveAsItem`, what Save As
  alone has.
- `IFileSaveDialog` and `IFileDialogCustomize` are asked of the same object by a cast.
- The objects belong to the UI thread, and the garbage collector would release them on its own. So
  they are made unique (`UniqueComInterfaceMarshaller`) and `FileDialogApi.Release` lets go of them
  as soon as the dialog has answered.

`Show` gives an HRESULT back rather than throw, since Cancel is one. Any other failure becomes an
`IOException` (or stays an `UnauthorizedAccessException`), which the flow that asked for the dialog tells
the user and stops at (`InFlow`): the text stays, where another exception would end the program with it.
The framework makes many kinds of exceptions of Windows' answers, so the code names none of them.

## Set up as Notepad does

`ShellFileDialogs.SetUp` makes the calls `notepad.exe` makes, but for one, in an order of its own: Notepad
adds the Encoding list first, then gives Save As the file, and sets the title, the extension, the file
types and the options last. The names and the file types come out the same. The call left out is Save As's
`SetCollectedProperties` for `System.Security.EncryptionOwners`, of which nothing shows on the reference
machine (ADR 0059). Three of the calls decide more than they seem to:

- **The extension.** Notepad listens to no event of the dialogs: `SetDefaultExtension("txt")` is all.
  Windows then adds `.txt` by the file type selected: with `*.txt` to every name whose extension it does
  not know, with `*.*` only to a name without one. Our names came out as Notepad's in all 12 cases.
- **The file types** are strings 20 and 21 as they are. Windows adds the pattern to the second, which has
  none in its text, and shows `All Files  (*.*)`.
- **The Encoding list** is a visual group: its label is the group's, which puts it left of the list, and
  the group left of the buttons, on the pixel where Notepad's stands. An item's number is its index
  in `EncodingList.ForOpen` or `ForSaveAs`. Open starts on `Auto-Detect` each time, Save As on the text's
  encoding.

The name offered is the file's own when Windows is given the file (`SetSaveAsItem`), as Notepad does when
the path has a folder: `notes.bak` and `hosts` show so. The same name set as a text (`SetFileName`) gets
the default extension as if it had been typed, `notes.bak.txt` and `hosts.txt`; that is left for what has
no file to give: `*.txt`, a path without a folder, and a file that is gone (`SaveAsRequest.File` and
`Name`). Both calls leave the folder and the question before replacing as they are.

Windows finds a file only by a path as it writes it, and not by the prefix `\\?\`, which the model takes
off. Of a path of over 259 characters on a share it takes the first ones alone (measured on `\\localhost`;
one on a drive it takes whole), and may find a folder by them. So what it finds is offered only when it has
the file's name (`SavedFile.Name`). The name of such a file goes in as a text, `notes.bak.txt` included.

Given a file, the dialog goes by it until it is told that the name changed, which typing does. A text put in
the box without that, as UI Automation's `SetValue` does, is shown and not taken: Save saves under the
offered name in the folder shown. Notepad's Save As does the same.

The dialogs ask and refuse by themselves: to replace a file (`Confirm Save As`), for one that is not there
or that another program holds, for a folder the user may not write in. They follow Windows' app mode,
dark or light, not the program's theme (R-015).

## What comes back

The path is the file's own (`SIGDN_FILESYSPATH`). Over 260 characters it has short names where the disk
keeps them, the file's own included (`FOLDER~1\ADOCUM~1.TXT`), and else the prefix `\\?\`, which .NET
takes as it is. `Path.GetFullPath` makes the short names whole, so the title shows the file's name; a
message about a file that does not open names the short path.

## What was measured (2026-12-23, reference machine)

- A WPF program with these very files, on a desktop of its own, beside Notepad's copy: both dialogs
  960 x 540 px, and the label, the list, the boxes and the buttons on the same pixels as in the fixtures
  `notepad-open.json` and `notepad-save-as.json`; the owner disabled meanwhile and enabled again after.
- Six names typed in Save As (`n1`, `n2.log`, `n4.bak`, `n5.`, `n6 `, `n7.txt.bak`), under both file
  types: the same files as Notepad's.
- The names offered for `notes.bak`, `hosts`, `.gitignore`, a name in other letters, `hosts` without its
  folder and a path in quotes with `/`, in the program itself: the same as Notepad's.
- `R022_BothDialogs_HoldTheEncodingList_WhereNotepadsDo` checks the places and the items in the real
  program, on the desktop.
- All at 100 %: the dialogs scale by themselves, as the program's thread is aware of each monitor's
  scaling (`app.manifest`); stage 19 looks at the others.
