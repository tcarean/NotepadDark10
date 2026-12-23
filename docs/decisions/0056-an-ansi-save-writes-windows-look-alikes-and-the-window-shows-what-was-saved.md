# 0056. An ANSI save writes Windows' look-alikes, and the window shows what was saved

Date: 2026-12-23
Status: accepted 2026-12-23; the list of departures superseded by 0057
Supersedes: 0055 in part (the list of departures)

## Context

String 27 warns that a text saved in ANSI would lose characters. What OK then writes was not
measured before stage 09 of the plan, and the program wrote a question mark for each such character
and went on showing the text as typed. Measured in stage 09 (`docs/notepad-reference.md`, "Saving in
ANSI"): Notepad writes the character Windows gives in its place, `a` for `ă`, `s` for `ş`, `-` for
the minus sign U+2212, and `?` where there is none; then it reads the file again, so that the window
shows what was saved, the caret where it was and nothing to undo. After such a Save As of an
`Untitled` text its title stays `Untitled`, though the file is there: the next Ctrl+S opens Save As
again, with no name.

A test of stage 08 expected the question marks. Asked in the session, the owner chose Notepad's
behaviour without its title, and the new expected bytes of that test, on 2026-12-23.

## Decision

- OK in string 27 writes what Windows' `WideCharToMultiByte` writes for every character, whatever the
  ANSI code page. A lone character with a look-alike still asks string 27 first, as in Notepad.
- After it the window shows the text read anew from the saved file, the caret and the view in their
  places, with nothing to undo but the time and date a `.LOG` text gets again, as in Notepad (R-081).
- The title then shows the file's name, and the view stays where it was, while Notepad's goes to the start of
  the text and leaves the caret (measured after the code review; the owner, asked again on 2026-12-23, keeps
  the place). These are two more departures from Notepad, added to the lists of ADR 0042, ADR 0045,
  ADR 0047, ADR 0049, ADR 0050, ADR 0052, ADR 0054 and ADR 0055, which otherwise stay as they are.

## Alternatives rejected

- **Question marks for all, the typed text still shown.** More is lost in the file than in Notepad's,
  and the window hides it until the file is opened again.
- **Notepad's title.** It says that a saved text was never saved.
- **Windows' function called through the App.** Core encodes on any thread and in its tests without the
  App. The framework's own code pages give the same for every character but 30, which
  `LookAlikeFallback` holds in a table.

## Consequences

- `R025_EveryAnsiCodePage_EncodesEachCharacterAsWindowsDoes` compares the 65,536 UTF-16 units with
  Windows in each of its 14 ANSI code pages, so that a change of the framework's tables shows.
- An emoji still takes two question marks, one for each half of its pair.
- `R025_SavingInAnsi_WhatAnsiCannotHold_Asks_AndOkSaves` expects `61 EE 3F` for `ăîș`, not `3F EE 3F`.
