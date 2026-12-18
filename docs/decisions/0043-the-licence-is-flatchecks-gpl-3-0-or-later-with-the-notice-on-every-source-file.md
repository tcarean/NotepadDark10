# 0043. The licence is FlatCheck's, GPL-3.0-or-later, with the notice on every source file and in the About window

Date: 2026-12-18
Status: accepted 2026-12-18
Supersedes: 0038 in part (no licence header in a source file)

## Context

On 2026-12-18 the owner asked for Notepad Dark to have the same licence as FlatCheck
(`E:\Photografie\Code\FlatCheck`). FlatCheck is GPL-3.0-or-later; its `LICENSE` and NotepadDark10's
are the same file, byte for byte (the same MD5, `1ebbd3e34237af26da5dc08a4e440464`). FlatCheck
also starts every source file, C# and XAML, with the notice (an SPDX line, the copyright and the
three paragraphs of the GNU "How to apply"), which a test checks, and shows the notice in its
About window (its ADR 0040). ADR 0038 said a source file here carries no notice of its own. The
GPL, version 3, section 5(d), asks a program with an interactive user interface to show
"Appropriate Legal Notices", which its section 0 defines: the copyright, that there is no
warranty, that licensees may convey the work under the licence, and how to view a copy of it.

## Decision

- **GPL-3.0-or-later**, the `LICENSE` already in the repository; the installer puts it in the
  program's folder as `LICENSE.txt` (R-070).
- **The About window is the legal notice** of section 5(d): the copyright, the warranty
  disclaimer and a link to `LICENSE.txt` (R-047, R-070).
- **Every source file starts with the notice**, as FlatCheck's do: `.cs` with `//`, `.xaml` with
  one `<!-- -->` block; a test in `NotepadDark10.Tests` checks every source file of the projects it
  lists, and that `LICENSE` is the GPL's text.
- **One source for the copyright**: `<Copyright>` in `Directory.Build.props`, which the About
  window reads back from the assembly. The year and the author change only at the owner's word
  (the rule "Version and year are the owner's").

## Alternatives rejected

- **No notice in the source files, as ADR 0038 had it.** The licence would be the same, but not
  applied as FlatCheck applies it, which is what the owner pointed at.
- **A licence the installer asks the user to accept.** The GPL is not an end-user agreement: it
  governs copying and changing, not use.

## Consequences

- A new source file starts with the notice, and the test fails until it does.
- The scripts already start with an SPDX line; the notice test reads the projects' source
  files, not the scripts.
- A third-party package the program ships, if the plan adds one, needs its licence shown beside
  this one in the About window, as FlatCheck's ADR 0040 does for its components.
