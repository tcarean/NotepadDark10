# 2026-12-18 Notepad Dark, stage 22: the installer and Explorer

Branch: `feature/Build-the-installer`. Needs: 21. Closes: R-002, R-003, R-005, R-062 to R-070.
Read first: R-002, R-003, R-005, R-062 to R-070; ADR 0041, ADR 0034, ADR 0036, ADR 0029; in
`docs/notepad-reference.md`: "Where Notepad appears in Explorer"; the header of
`scripts/release.ps1` and `tests/NotepadDark10.ProcessTests/ReleaseTests.cs`.

## Goal

`scripts/release.ps1 -Version X.Y.Z` also writes `artifacts/X.Y.Z/NotepadDark10-X.Y.Z-setup.<ext>`,
which installs, reinstalls, upgrades and uninstalls the program as R-063 to R-069 say, tested
in a virtual machine.

## The owner's part, before the stage

- VirtualBox, and a machine with Windows 10 22H2 x64, no .NET runtime, the Guest Additions, one
  administrator account and a snapshot named `clean`. Neither was on this computer on
  2026-12-18. The machine's name, the account and its password reach the tests through the
  environment (`NOTEPADDARK10_VM`, `NOTEPADDARK10_VM_USER`, `NOTEPADDARK10_VM_PASSWORD`), never
  through a file of the repository.
- Leave to download the tool of the chosen installer technology, once it is chosen.

## Measure first

1. `scripts/release.ps1 -Version <current> -PublishOnly` three ways, each timed in the virtual
   machine from the start of the process to the first frame, cold: framework-dependent (with
   the .NET Desktop Runtime installed in a second snapshot), self-contained, and
   self-contained with ReadyToRun. For each: the folder's size, the number of files, the start
   time. For the framework-dependent way, the size of the runtime's installer the setup would
   carry.
2. The installer technologies, at least Inno Setup, WiX and NSIS: for each, its licence and
   cost, how it is obtained and pinned, the setup's extension and size, and how it meets each
   hard point: the refusal of R-002 with its exact text; one UAC prompt and no licence page
   (R-063); the message of R-064 with the installed version in it; asking for open windows to
   be closed and waiting, never forcing (R-065); a quiet mode that changes nothing and returns
   one code per case (R-067). A small prototype of the front-runner proves R-064, R-065 and
   R-067 in the machine.
3. Put 1 and 2 to the owner with a recommendation and wait (ADR 0041, R-062). The answers go
   in one ADR.
4. In the machine, with registry entries made by hand under `HKLM\Software\Classes`: one verb
   under `SystemFileAssociations\text\shell` and the same verb under
   `SystemFileAssociations\<extension>\shell` for each extension of R-068 that is not `text`
   shows `Edit with Notepad Dark` once for `.txt`, `.ini`, `.log`, `.ps1` and `.bat`, also
   after another program is made the default for `.txt`; and what makes the program appear
   under Open with and in `Choose another app` (R-069). Write what Explorer needs into the
   reference; its "To measure" list is then empty but for what stage 18 left.
5. In the machine with no printer installed: Page Setup and Print in Notepad (stage 18's
   open facts).

## Design

- The program: a named mutex held while any window is open, for the installer to see (or
  what the chosen technology uses to find running programs); `WM_CLOSE` already asks to save.
- `installer/`: the setup's source for the chosen technology, taking the version, the publish
  folder and the output path as parameters. It installs for all users into
  `%ProgramFiles%\Notepad Dark for Windows 10\`, with `LICENSE.txt`, the Start menu shortcut,
  the entry of Settings > Apps (name, version, publisher `Tudor Carean`, icon), the registry
  entries of measure 4, and removes exactly those at uninstall, leaving
  `%APPDATA%\NotepadDark10\` and every entry of Notepad's.
- `scripts/release.ps1`: after the publish it builds the setup when `process.json` has
  `release.installer` (the source, the tool, the output name with `{version}`); without the
  key it does what it does now. A missing tool is an error that names it. This is a change to
  the process: its tests in `ReleaseTests` come first, and its ADR says why (the rule "Process
  files").
- `process.json`: `release.publish` with the arguments the owner chose; `release.installer`.
- The installer's tests, `Category=Installer`, in `NotepadDark10.UiTests` or a project of
  their own if they need none of WPF: each restores the snapshot with `VBoxManage`, copies
  the setup in, runs it and reads the result with `VBoxManage guestcontrol`.

## Steps

1. The ADR of the owner's choices. `docs/requirements.md`: R-062's extension, R-067's switch
   and codes.
2. Process tests first, red: `release.ps1` with `release.installer` runs the tool after the
   publish and puts the setup in `artifacts/<version>/`; without the key, nothing changes;
   with the tool missing, it fails before the publish, naming it; `-WhatIf` lists the setup.
3. Installer tests, red, named after their requirements: `R062_` the file's name and place;
   `R002_` in the clean machine, a quiet install returns 0 and the program started from its
   folder shows its window; `R063_` the folder, the shortcut, the Apps entry's three values
   and icon, no licence page in the setup's pages; `R064_` none, the same, an older and a
   newer version installed, with R-064's message and one Apps entry; `R065_`, `R067_` a quiet
   install with a window open returns its code, changes nothing and leaves the window; each
   other refusal its own code; a quiet uninstall returns 0; `R066_` what is gone and what
   stays; `R068_`, `R069_` the registry entries, each extension of R-068; `R070_`
   `LICENSE.txt` in the folder with the bytes of `LICENSE`; `R003_`, `R005_` the names and
   the icon of the shortcut and the Apps entry.
4. The mutex, the setup's source, the script, `process.json`.
5. By hand in the machine, with pictures: the UAC prompt (`Unknown publisher`); the setup's
   pages; an upgrade with an `Untitled` window holding text (R-065's example); the context
   menu on `list.txt` and on `app.log`, Open with, and a double click still opening Notepad
   (R-066, R-068, R-069); the refusal of R-002, on a 32-bit or older Windows if the owner has
   one, otherwise read from the setup's source and said to be unmeasured.
6. `docs/design/installer.md` with its row. `README.md`: installing, upgrading, uninstalling,
   the quiet switches and their codes; what `README.md` says of `scripts/release.ps1`,
   quoted and corrected (ADR 0011). `CLAUDE.md`: the release command. `CHANGELOG.md`.

## Verification

- The gate green with the process tests run (`process tests: run`), pasted.
- `dotnet test ... --filter "Category=Installer"` in full, pasted.
- `scripts/release.ps1 -Version <current> -PublishOnly`: the setup exists, its size and
  SHA-256 reported; `git status --short` shows no lock file changed (ADR 0034).
- The twelve requirements set to `implemented`; what could not be measured is named.

## What deviated

(filled at wrap-up)
