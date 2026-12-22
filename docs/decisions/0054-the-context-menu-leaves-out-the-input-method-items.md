# 0054. The text area's context menu leaves out the input method items

Date: 2026-12-22
Status: accepted 2026-12-22; the list of departures superseded by 0055
Supersedes: 0052 in part (the list of departures)

## Context

On a Windows with an input method installed, as the reference machine, Windows adds two items to
the context menu of Notepad's edit control: `Open IME` and a grey `Reconversion`
(`docs/notepad-reference.md`, "The text area's context menu"). They belong to Windows' edit
control, which the program does not use: its text area is its own (ADR 0044), and its context
menu a WPF menu, to which Windows adds nothing. ADR 0042 already leaves out the menu's other items
of Windows', the reading order and the Unicode control characters, but not these, so R-075 waited
as a draft. Asked in stage 07 of the plan, the owner accepted the recommendation to leave them
out, on 2026-12-22, in chat.

## Decision

The text area's context menu holds Notepad's six items alone, with no `Open IME` and no
`Reconversion`, whatever input method is installed (R-075). This is a departure from Notepad,
added to the lists of ADR 0042, ADR 0045, ADR 0047, ADR 0049, ADR 0050 and ADR 0052, which
otherwise stay as they are.

## Alternatives rejected

- **Adding the two items.** `Open IME` would have to open the input method's own window and
  `Reconversion` reconvert the selection through the Text Services Framework, which the text area
  speaks only as far as stage 21 builds it, for items the owner does not use.

## Consequences

- Stage 21 builds typing with an input method (R-042, R-076) and adds no item to the context menu.
- `R075_TheContextMenu_HasNoInputMethodItems` checks the menu's definition, and
  `R012_TheContextMenu_HoldsSixItemsInNotepadsGroups` its six items.
