# The program's own boxes

**Covers:** `src/NotepadDark10.App/Windows/BoxWindow.cs`, `src/NotepadDark10.App/Windows/MessageBoxWindow.cs`,
`src/NotepadDark10.App/Windows/SavePromptWindow.cs`, `src/NotepadDark10.App/Services/WindowBoxes.cs`,
`src/NotepadDark10.App/Themes/Controls/Buttons.xaml`, `src/NotepadDark10.App/Interop/Shell32.cs`,
`src/NotepadDark10.App/Interop/User32.cs`,
`src/NotepadDark10.Core/Shell/Message.cs`, `src/NotepadDark10.Core/Shell/Messages.cs`,
`src/NotepadDark10.Core/Shell/MessageBoxLayout.cs`, `src/NotepadDark10.Core/Shell/SavePromptLayout.cs`
and `src/NotepadDark10.Core/Shell/BoxText.cs`.

Notepad shows Windows' message boxes and, for the save prompt, a task dialog. Neither can be
themed, so the program draws its own (R-015), as Windows would have drawn them for the same text.
The rules they follow are measured, not guessed: `docs/notepad-reference.md`, "Message boxes" and
"The save prompt". Stage 08 of the plan built them; the dialogs of later stages (Find, Font, About
and the others) join this note.

## Who does what

- `Messages` (Core) makes a `Message`, the caption, text, icon and buttons, for each text of
  Notepad's string table and for Windows' own text of an error. The first button is the default
  one. `Message.EscapeAnswer` is what Esc and the close button give: Cancel, or the only button.
- `MessageBoxLayout` and `SavePromptLayout` (Core) say where everything goes, in pixels at 100 %, from
  the width of a text, which they ask for: arithmetic, tested in the gate against boxes measured
  with a text of `x`s, whose width is known.
- `BoxText` (Core) breaks the text into lines and shortens a path too wide for one.
- `BoxWindow` (App) is the dialog both windows are: Windows' caption without an icon, a `Canvas` of the
  layout's size, the strip of the buttons, one `TextBlock` for the lines and WPF `Button`s. It gives
  the layouts their widths (`WidthIn`), measured by WPF in Display mode, with which every fixture
  comes out within the 2 px R-006 allows.
- `WindowBoxes` (App) shows them over the main window and plays the sound of the icon.

## How they are laid out

A message box follows Windows in adding its size up in pixels and only then turning each number into
whole dialog units and back (`Across`, `Down`), each by itself. The rounding shows: the three buttons
of a short box stand 83 and 84 px apart. So a new number goes through the same two functions, and is
never adjusted by a pixel to fit one fixture.

The lines are broken before WPF sees them, and the `TextBlock` holds them joined by line breaks, since
WPF breaks elsewhere: it never cuts a long word by the same rule, and it cannot shorten a path in the
middle. What UI Automation reads is the whole text, set as the block's name. Lines are 13 and 21 px
high, less than the fonts' own height in WPF; `BlockLineHeight` puts the baselines where GDI has them.

A path's middle goes only when more than three characters of it would: GDI's rule, found by comparing
with `DrawTextEx` on random paths. It differs from ours in some 3 of 1,000 paths, where GDI keeps one
character more than fits, by a pixel.

## Where they open

`CentreOnMonitor` puts a box near the centre of the monitor that shows its owner, off the exact centre
as Windows' own are: 8 px right and 11 below for a message box, 8 left and 51 above for the prompt.
It is called when the window's handle is made: later the box would be seen to jump, and WPF has not
sized the window by then, so the size is reckoned from the layout's and the frame's.

## The buttons

`Buttons.xaml` draws every `Button` of the program as Windows' visual style draws a dialog's: 1 px
inside its rectangle, the blue border of 2 px on the button that Enter presses, the dotted rectangle
while the keyboard is used. `IsFocused` rather than `IsKeyboardFocused` keeps the blue border on it
while another program is in front, as Windows does. The dots start half a pixel in, or each would be
spread over two pixels in grey. The icon is Windows' stock icon (`SHGetStockIconInfo`), the drawing its
message boxes use; `LoadIcon` gives an older one. Every colour is a key of `ThemeKeys`.

## Where it differs from Notepad

Known on 2026-12-22:

- Ctrl+C in a Windows message box copies its text; ours do nothing. For stage 20, with the keyboard.
- The numbers are at 100 %: stage 19 settles the other scalings, and how far off the centre a box opens
  on a monitor of another size, measured on 1920 x 1080 alone.
- The sound of a box without an icon is taken as Windows' default one: no sound was heard while
  measuring.

## What was measured (2026-12-22, reference machine)

- The prompt for `Untitled` and the box of string 26, read from the screen beside Notepad's
  screenshots: the instruction, the buttons' texts, the icon and the message's text stand on the same
  pixels; the colours of the areas are the same. What differs is the text's antialiasing, the caption's
  name and the path.
- `R006_AMessageBox_IsLaidOutAsNotepads` and `R006_TheSavePrompt_IsLaidOutAsNotepads`, in the gate: every
  part of ten message boxes and of the prompt within 2 px of the fixtures, in the real font.
  `R006_TheBoxes_AreFramedAndPlacedAsNotepads`, on the desktop: the frame, the prompt's size and
  the place of both.
