# 0059. Save As does not encrypt the new file of an encrypted one

Date: 2026-12-23
Status: accepted 2026-12-23
Supersedes: 0058 in part (the list of departures)

## Context

Windows can keep a file encrypted for its user (EFS, `FILE_ATTRIBUTE_ENCRYPTED`); Windows 10 Pro has it,
Windows 10 Home does not. When a text comes from such a file, Notepad's Save As gives the new file the
same encryption before it writes it (`DuplicateEncryptionInfoFile`), and has the dialog ask for the
property `System.Security.EncryptionOwners`. Both were read from its disassembly in the second review of
stage 09's code (`docs/notepad-reference.md`, "Saving and opening errors" and "Open and Save As"). Neither
could be tried: the reference machine has Windows 10 Home.

Save keeps a file encrypted: by Windows' documentation, `ReplaceFile` keeps the encryption of the file it
replaces. But until then the text is in a new file beside it (R-031), which is not encrypted unless its folder
is, while Notepad writes into the file itself.

## Decision

The program differs from Notepad in this, which joins the lists of ADR 0042, ADR 0045, ADR 0047, ADR 0049,
ADR 0050, ADR 0052, ADR 0054, ADR 0055, ADR 0056, ADR 0057 and ADR 0058; those otherwise stay as they are:

**A text opened from a file that Windows keeps encrypted is saved by Save As, under a new name, as any other
text:** encrypted only where the folder it goes to encrypts its files, and without a word about it.

So is the new file that a Save writes beside an encrypted one before it takes its place: a crash or a power cut
between the two leaves the text there without encryption.

The owner, asked on 2026-12-23, accepted both: few people encrypt text files so.

## Alternatives rejected

- **A requirement for later**, built and tried in a virtual machine with Windows 10 Pro, since the text can
  be read without its key from then on. Put to the owner as the recommendation; they chose the departure.
- **The same call as Notepad's, or a new file made encrypted for Save, not tried.** Code that writes files and
  that nobody has seen work.

## Consequences

- No test holds this: the reference machine cannot encrypt a file.
