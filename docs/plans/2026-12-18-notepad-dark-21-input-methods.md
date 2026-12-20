# 2026-12-18 Notepad Dark, stage 21: input methods

Branch: `feature/Type-with-input-methods`. Needs: 19. Closes: R-042, R-076.
Read first: R-042; R-076 (word stops at ideographs, added in stage 04: the App gives Core
Windows' `ScriptBreak`, as it gives `IsTextUnicode`, and `WordStops` of `docs/design/editing.md`
asks it); ADR 0042 (the departure: composition in Windows' floating window; the
consequence: input methods through IMM32); `docs/design/text-area.md`.

## Goal

A Chinese, Japanese or Korean input method types into the text area: its composition shows in
Windows' own window at the caret, and the composed text arrives as typed text. ADR 0042 gives
this part a stage of its own, feasibility first.

## Measure first

The owner's part first: an input method on this Windows or in the virtual machine (the
overview). Adding one is a change to Windows' settings, so the session does not do it.

In a scratch WPF program with a custom focusable element, with the Japanese IME (and the
Chinese Pinyin and Korean ones if present):

1. What WPF does by itself: where the composition shows, and whether `TextInput` delivers the
   committed text.
2. A window message hook (`HwndSource.AddHook`) on `WM_IME_STARTCOMPOSITION`: placing the
   composition window at the caret with `ImmSetCompositionWindow` and giving it the text
   area's font with `ImmSetCompositionFont`; the candidate list with `ImmSetCandidateWindow`.
   Does the window follow the caret, at 100 % and at 150 %?
3. Whether WPF's own text services get in the way, and what turns that off for this element.
4. Korean, which composes one syllable at a time: what shows, and where.

Outcomes: the composition floats at the caret and commits (go on); it floats but in the wrong
place whatever is called (report with pictures; the owner decides whether that is enough);
nothing arrives (stop: the owner chooses between a hidden native child window that takes the
input and the inline composition ADR 0042 rejected).

## Design

App:

- `Interop/Imm.cs`: the IMM32 calls and structures.
- `ImeSupport`, owned by `TextArea`: the hook; on a composition's start, and on every caret
  move during one, the composition window is put at the caret's rectangle (client pixels of
  the window, from `EditorView`) with the measurer's font. The committed text reaches
  `Editor.TypeText` through `OnTextInput` as one run of typing.
- The context menu gains nothing: `Open IME` and `Reconversion` are the native edit control's
  (ADR 0042).

Core: `Editor.TypeText` already takes a text of several characters; one committed composition
is one undo step with the typing around it, as stage 01 measured a run.

## Steps

1. Tests first, red. In-process UI: the point `ImeSupport` computes equals the caret's
   rectangle for a scrolled view and at 150 %; a `TextInput` of `日本語` inserts three
   characters at the caret, and one Undo removes them; a composition's start with a selection
   replaces the selection when it commits.
2. The code.
3. By hand, with each input method there is: type a word, watch the composition at the caret,
   pick a candidate, commit; move the caret mid-composition; type at the right edge of the
   window and on the last row. Pictures in the report.
4. The rest of R-042, by hand with the layouts the owner has (Romanian (Standard): the key
   right of L types `ș`; a dead key; AltGr; an Alt+numpad code), since loading a layout for a
   test would change Windows' list. What stage 05's tests cover is said beside each.
5. `docs/design/input-methods.md` with its row: what WPF does, what the hook adds, what was
   tried. `README.md`, `CHANGELOG.md`.

## Verification

- The gate green; red runs pasted.
- The table of steps 3 and 4: input method or layout, what was typed, what showed.
- R-042 set to `implemented`; without an input method to try, it stays `accepted` and the
  Progress row says so.

## What deviated

(filled at wrap-up)
