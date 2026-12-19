# Test data

Two kinds, one manifest.

- `fixtures/` is in the repo: small files, hand-checked, each listed in `manifest.json` with its
  SHA-256, where it came from and which requirement or validation case it demonstrates.
  `RepoInvariantTests` fails if a fixture is not in the manifest. `.gitattributes` marks them
  `-text`: git never converts their line endings, so the hash holds in every clone and worktree,
  and a fixture that needs CRLF keeps it (ADR 0014).
- `large/` is git-ignored: masters, raw captures, anything over a few hundred kilobytes. The
  manifest lists them too, with `"location": "large"`. `scripts/check-testdata.ps1` reports an
  absent large file as a warning locally and as an error in CI only when `requiredInCi` is true.
  `NOTEPADDARK10_TESTDATA_LARGE` overrides the directory. Tests reach them through `TestData.Large(name)`
  and skip with a clear message when the file is absent.

## The Notepad reference

Windows 10 Notepad as measured in stage 01 of the plan (2026-12-18), the reference that R-006 and
the requirements that say "as Notepad" compare with; `docs/notepad-reference.md` holds the facts
and says how they were measured.

- `fixtures/notepad-<window>.json`, one per window Notepad shows: the main window, the menu bar,
  each menu and the text area's context menu, each dialog, the save prompt and each message box.
  Each holds the window's size, its client area's size and where that starts in the window,
  and every control: its Win32 class and ID, its UI Automation control type and name, its text
  (`null` for the main window's text area, which was not read), its rectangle in px relative to
  the client area at 96 DPI, and whether it is visible and enabled. A menu holds its items
  instead: ID, text, grey, checked, separator, and rectangle. `note` says the state the window
  was in. The Open and Save As fixtures keep only the boxes, Notepad's `&Encoding:` list and the
  buttons: the rest is Windows' dialog showing the owner's folders.
- `fixtures/notepad-font-families.json`: the Font dialog's whole Font list on the reference
  machine (226 families, raster and Type 1 included), its sizes, and the styles and scripts of
  Consolas, Arial and Segoe UI, for stage 16.
- `large/notepad-reference/*.png`: `PrintWindow` screenshots of the same windows and of the
  states the facts were read from. They stay out of git because they show Microsoft's program
  and the owner's folders; copy them from the owner's machine to use them.

How they were made: a byte-identical copy of `notepad.exe`, run from a scratch folder so that the
owner's Windhawk dark-mode mod did not load into it, was driven with posted window messages and
read through Win32 and UI Automation by a measuring program kept outside the repository. They
change only with a new measurement of Notepad, never to make a test pass.

## The files of the figures

`large/big-1g.txt` and `large/one-line-100m.txt`, the files of "How the figures are measured" in
`docs/requirements.md`, are never copied: `LargeFiles` in the tests' support code writes them
byte for byte as defined there when a validation case finds them absent or of the wrong size,
and the manifest holds their hashes (`docs/validation.md`).

After changing a fixture on purpose:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/check-testdata.ps1 -Update
```

Then explain the change in the commit and, if a validation case depends on it, in `docs/validation.md`.
Generating data in the test (a synthetic writer) beats a stored file whenever the generator is
simpler than the file is large.
