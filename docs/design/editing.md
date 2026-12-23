# The editing model

**Covers:** `src/NotepadDark10.Core/Editing/`, and `src/NotepadDark10.App/Services/WindowsFilePermissions.cs`.

`NotepadDark10.Core.Editing` changes a text as its user does and saves it, without a window.
Stage 04 of the plan built it on the text model (`text-model.md`, whose positions and pieces it
uses). What Notepad does, which it copies, is in `docs/notepad-reference.md`, "Keys and editing".

## The editor

`Editor` holds the state of one window's text, on the UI thread: the `TextDocument`, `Caret` and
`Anchor`, `IsModified` and at most one `UndoStep`. Every change goes through `Set`, which raises
`Changed` once with what changed, and with a new text where it changed (`TextEdit`: the range
taken out and the length put in, so that the view keeps what an edit elsewhere leaves as it was):
an edit and an Undo give their range, a save that goes on over the same pieces an empty one;
`Load` and Replace All give none, as the text may have changed anywhere, and neither does a save
that reads the text anew from the saved file, where typed text takes other positions. `Load`
puts another text in and releases the file of the one before.

Every edit but Undo and Replace All is `Edit(from, to, text)`: a range taken out, then a text put
in. `Fits` is asked first, so a refused edit leaves nothing behind. `Set` takes on the document,
the undo step and the selection together, and only after the last read of the new text: an edit
that memory or a held file cut short by another program stops half way changes nothing. The caret
goes after the new text. An edit can bring a CR and an LF together at the caret; they are one
line break, so `OutOfCrLf` moves the caret after the LF. The step keeps the real place, and what
is typed next, being elsewhere, starts a new one.

- Enter and Paste use the text's line end (`TextDocument.LineEnding`, R-029). `WithLineEnds`
  turns each CR LF, CR and LF of the clipboard into it, and gives the same string back when there
  is nothing to turn.
- Backspace takes one code point, a surrogate pair or CR LF whole; Delete takes the text element
  up to the next caret stop.
- Copy refuses a selection whose length over 3 passes the limit before it counts the code units,
  since a unit takes at most 3 positions, and gives a NUL as a space: on the clipboard it would
  end the text.
- Cut deletes only what the clipboard took.

## The undo step

`UndoStep` is a place, the length of what was put in there, and the tree of what was taken out.
Undo swaps the two, which makes the step its own inverse, and selects what came back.

- `Insert` at the end of what the step put in makes it longer, whatever put the text in: typing,
  Enter, Paste. Anywhere else it starts a step.
- `Remove` joins a step that has put nothing in when the range touches its place: before it
  (Backspace) or after it (Delete). Anything else starts a step, so Backspace over typed text
  does.

Text typed over a selection is both, in that order, so it joins a deletion just beside it. The
step has no kind, as the plan had foreseen: the two rules give every case measured in Notepad.
The tree taken out shares its nodes with the document, so a step over 1 GiB costs no copy.

## Word stops

`WordStops` decides between each two characters whether a word starts there:

| Before | After | A word starts |
| --- | --- | --- |
| CR | LF | no |
| anything | CR, LF | yes |
| anything | space, NUL | no |
| space, NUL | anything else | yes |
| CR, LF, a blank | a blank | no |
| CR, LF, a blank | any other character | yes |
| any other character | a blank or any other character | no |

A blank is a tab or another character of `IsBlank`. A search reads 256 characters, then four
times as many each time up to 16 Ki, so a long word costs its length. `SelectWordAt` takes a
position at a word's start for the word before it, unless it starts the line. `SelectWordsTo` goes
on from the word selected, as a drag after a double click: to the far end of the word at the mouse,
the anchor at the word's other end.

## Limits

`EditorLimits` holds the 4 GiB of a file (R-052) and the 512 Mi code units of the clipboard
(R-054). `EncodedSize` gives the size of the text from its summary: the bytes of the file's
pieces and the typed text's size in the encoding, which the add buffer's index keeps. That is
exact while the file is in the encoding saved in. After a save in another encoding of a text read
whole, a file byte counts as 3, and only when that bound passes the limit does
`EncodedTextWriter.CountBytes` encode the text to know. A save asks the same of the encoding it
writes (`EncodedSize.Fits`, `SaveOptions.MaxFileBytes`), since another encoding can make the file
larger than any edit did (ADR 0048).

## The save

`Editor.PrepareSave` gives a `SaveRequest`; `DocumentSaver.Save` runs on any thread; its
`SaveResult` goes back through `Editor.CompleteSave`. Between the two the editor takes no edit
and no move: `CompleteSave` refuses an edited text, and a move would be lost. A move by rows that
waits for the map of a long line is such a move, so the window gives it up before `PrepareSave`
(`EditorView.ForgetWaitingMoves`, `text-area.md`).

1. `CheckTarget`: the folder is there, and an existing file opens for writing. `ReplaceFile` asks
   only for the right to delete, so without this a file the user may not write would be replaced.
   A symbolic link is followed (`FollowLink`) and the file it leads to is saved; a file that is
   none is not asked about, as that takes the right to list the folder, without which a link is
   refused, as `AccessDenied`. `CheckDeletable` asks for the
   right to delete too, before the whole text is written for a replace that must fail, and
   `AsOnDisk` takes the name in the letters the disk has, since the replaced file gets the name
   `ReplaceFile` is called with. A stream of a file (`a.txt:note`) is refused: `ReplaceFile` takes
   none (ADR 0049). ADR 0050 lists the files that can be written but not replaced. Then a file
   that would be over 4 GiB is refused, `SaveError.TooLarge`.
2. A new file `<name>.<8 hex digits>.tmp` in the target's folder, the name cut when it would be
   too long, takes the text's size at once when `EncodedSize` is exact, so that a full disk
   fails before a byte is written. Over an existing target it gets the target's
   permissions (`FilePermissions.Give`) while it is still empty and held, so that nobody can read
   in it what the target would not show them, also when a crash leaves it behind.
3. `EncodedTextWriter` writes the mark and the pieces, 1 MiB at a time; smaller pieces, of which
   a Replace All can leave millions, are gathered into one write and one progress report. A piece
   in the encoding saved in is copied byte for byte (R-028, R-074), typed text too in UTF-16 LE.
   The rest is decoded and encoded; a high surrogate at the end of a block or a piece is held
   back for its other half. The odd last byte of a UTF-16 file is left out when text follows it,
   which it would put off the grid. Two invalid sequences that an edit brought together are
   copied too, and can make one character of the file: `C3 62 A9` without its `b` is `é`.
4. The file is flushed to the disk and closed, then `File.Replace` puts it over the target, or
   `File.Move` names it when there was none. Error 32 or 1175, another program on either file,
   is tried again for 1.8 s: one of the 7 bare replaces of 1 GiB measured met such a hold,
   just after the new file was closed. `FilePermissions.Keep` is around each try, as below.

`CanWrite` tells beforehand whether a save would be refused the file, so that the window opens Save As
before string 27 asks (`window-model.md`, "The files"). It goes through the same `CheckTarget` and
`MakeNewFile` as steps 1 and 2, on a new file that Windows deletes as it is closed, then waits for a hold
on the target as step 4 does. A new reason to refuse a save belongs in one of those, or string 27 comes
first again. It cannot tell what only the writing or the replace meets, nor a hold on a file the text
holds too; a full disk it leaves to the save.

| What fails | What is left |
| --- | --- |
| anything up to the replace | the target untouched, the new file deleted, a held file held as before; the new file is deleted also when somebody took the target away meanwhile, being no whole text |
| `ReplaceFile` with the target gone (its error 1176) | the new file, whole by then, is moved to the target's name; if that fails too, it is kept, being the only copy |
| opening the saved file afterwards, or the memory for it or for the undo copy | the save stands; the text goes on over its old bytes, with its undo step, and nothing holds the new file; but a text that lost characters, of up to 256 MiB, is made anew when the file cannot be opened ("After the save") |

### The permissions

`ReplaceFile` gives the new file the entries set on the target and takes the inherited ones anew
from the folder. A file moved there from another folder of the disk had others, and so had one
another user made where the folder hands each maker an entry (CREATOR OWNER); .NET's
`SetAccessControl` takes them anew too. So Core writes them back through `IFilePermissions`, which
the App gives in `SaveOptions` (`SetKernelObjectSecurity`; P/Invoke is the App's, ADR 0044), each
entry as it was, the mark that it is inherited included: a later change of the folder still reaches
the file.

- `Give` writes the target's to the new file. It tells by what the two inherit whether
  `ReplaceFile` would let others in.
- `Keep` reads them again at each try, since the text may have taken seconds to write. When others
  would be let in, the target is closed to its folder while it is replaced: the new text showed to
  them for about 16 ms otherwise. The old file is opened again through its handle, also after a
  replace that worked, as it may go on under another name, a hard link.
- Then whatever is at the target's name gets them, unless it has them, as an ordinary file does.

Where the user may not change permissions, as OWNER RIGHTS or a share can have it, less can be done:

- The new file cannot get the target's, and the folder's let in somebody the target does not, or
  leave out a denial (`LetsInMore`): the save is refused before a byte is written, as
  `AccessDenied`, so that Save As opens (ADR 0049). The user who saves does not count, nor the account a
  server has for them, which owns the new file. `Keep` asks again, as the target's may have become
  stricter since; not when the target is gone, for then the new file is the only copy.
- The folder's let in nobody more: the save goes on, the file has the folder's afterwards, and an
  entry only the target had, as another maker's, is lost. `ReplaceFile` is told to go on without
  (`ignoreMetadataErrors`), or it would refuse.
- The target's own forbid the change: the new file got them, and keeps them the same way.
- The new file can be changed and the target cannot, as another user's that was moved there: the
  target cannot be closed to its folder, whose users may see the new text until the last write.

A crash between the first and the last write leaves the target closed to its folder, with the same
users let in.

## After the save

A text read whole whose file is at most 256 MiB goes on as it is, with its undo step. A text that lost
characters in ANSI (`SaveRequest.LosesCharacters`) is read anew whatever its size, by the same way as
below but without its undo step, so that the window shows what the file holds (ADR 0056); should another
program hold the file by then, or have written it, `OpenSaved` makes the bytes anew from the text, up to
256 MiB. Otherwise
`ReadFrom` opens the saved file as R-059 says, checks by its size and time that it is the one
written, and makes a new document over it. The time is read right after the replace, not before:
`ReplaceFile` copies the target's named streams, as a download's `Zone.Identifier`, into the new
file, which counts as a write. The caret, the anchor, the two ends of what the
step put in and the start of the view's top line (`SaveRequest.ViewTop`, which the window adds) are
marks `EncodedTextWriter` followed while it wrote, so their places are exact in
any encoding. The view finds its place by how far that line moved (`EditorChangedEventArgs.ViewTop`),
since it can be scrolled while the file is written, when the new file's lines are not counted that far
yet and the line's number does not tell. What the step took out is copied into the new add buffer, as
text, when it spans at most `SaveOptions.MaxUndoCopy` positions, and the step is dropped otherwise
(ADR 0047). All of that happens on the saving thread; `CompleteSave` only takes the result on and
releases the old file.

A place can come to lie inside a character of the new file, where an edit brought two invalid
halves together, and no position may (`text-model.md`). The caret and the anchor go to the
character's start. For an end of the undo step:

- The old bytes are in memory, or this save replaced the very file they are in
  (`FileByteSource.IsReplaced`): nobody else finds them under that name, and the text goes on over
  them, the step exact, as when the saved file cannot be opened.
- Else they are a file that still has its name, after a Save As, which others may write to and
  which has to be let go: the step is widened to the whole character, and its two halves go into
  the copy (`Around`), each `�` in UTF-8, as ADR 0047 has it of invalid bytes.

Known gaps of this case alone, a held file whose last edit joined two halves, found by review on
2026-12-20 and left as they are:

- `IsReplaced` compares lengths and times read one after the other: a log appended to between two
  of them passes for replaced, and after a Save As the text stays on the original.
- The old bytes can have another name, a hard link, through which a program can still change them.
- After a widened step the caret is before the character and the step's end after it, so typing
  or deleting on starts a new step, against R-032.
- Saved in place in another encoding, the text stays on bytes of the old one, and past a third of
  the 4 GiB each typed letter encodes the whole text ("Limits" above), until the next save that
  reads the file anew.
- In a double-byte code page, a lone lead byte at the file's end pairs with the first byte typed
  after it and shifts the characters that follow: the halves `Around` copies are then no halves of
  one character, and Undo gives wrong ones.

## What was measured (2026-12-20, reference machine)

- `File.Replace` over a file this process holds: with `FileShare.ReadWrite | FileShare.Delete`
  it succeeds and the old bytes stay readable through the handle; without `Delete` it fails with
  error 32 and changes nothing. It also fails while the new file is open, whatever it shares.
- The replaced file keeps its attributes (hidden, system, not indexed), creation time, named
  streams and the permissions set on it; those it inherits become its folder's. A hard link to it
  keeps the old bytes. `File.Replace` needs the right to change the new file's permissions, and
  without it fails with error 5 unless it is told to ignore such errors.
- A read-only target: error 5. A missing folder: 3. A folder without the right to add files: 5,
  though the file itself could be written. `SetLength` past the free space: error 112 at once,
  the length staying 0; that stood in for a full disk, no small volume being at hand.
- A 1 GiB text saved after one edit: V-003 of `docs/validation.md`, about 7 s, the disk's time:
  writing 1 GiB and flushing it took 7.8 to 10.5 s by itself, with or without the size set first
  or write-through.
- Copying what an undo step took out, the dearest of three kinds of text: 16 MiB 0.10 s, 64 MiB
  0.18 s, 128 MiB 0.31 s, 256 MiB 0.63 s, keeping 2 bytes of memory for each ASCII character.
- 80 MB of which 1,000,000 words were replaced, 2,000,000 pieces: 74 s with a write for each
  piece, 1.8 s gathered.
- `File.Replace` over a file another program has mapped into memory, its handle sharing deletes:
  it succeeds, but Windows leaves the old bytes in the folder as `<name>~RF<hex digits>.TMP`, also
  once that program lets go. The save does not look for it: nothing tells it from another program's.
- Following a symbolic link is not tested where Windows refuses to make one, as on the reference
  machine: that needs a privilege. What the framework gives was seen on a junction instead, which
  needs none: reached through `\\localhost\C$` it led to a relative path, and to the right one when
  asked by its extended path, as `FollowLink` does.
