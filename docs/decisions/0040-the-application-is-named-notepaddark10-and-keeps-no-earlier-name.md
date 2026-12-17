# 0040. The application is named NotepadDark10, and no earlier name is kept

Date: 2026-12-18
Status: accepted 2026-12-18

## Context

On 2026-12-18 the owner asked, in chat, for the application to be renamed NotepadDark10, the
name of its folder, and for no reference to its earlier name to remain. The repository had no
commit yet, so no record and no plan had been merged into `main`, and ADR 0024 lets such a
record be edited freely.

## Decision

- The application, its solution, its projects, their folders, files and namespaces are named
  NotepadDark10: `NotepadDark10.sln`, `src/NotepadDark10.Core`, `src/NotepadDark10.Cli`,
  `tests/NotepadDark10.Tests`, `tests/NotepadDark10.ProcessTests`.
- In lower case the name is `notepaddark10`: the binary (ADR 0038), the NuGet lock files and
  the prefix of the process tests' folders under `%TEMP%`. In upper case it is `NOTEPADDARK10`,
  as in `NOTEPADDARK10_TESTDATA_LARGE`.
- Every text that named the earlier name, the records and the plans included, was rewritten in
  place to say NotepadDark10, with no note.

## Alternatives rejected

- **Supersede ADR 0037 and ADR 0038, or add a dated note to them.** Either would keep the
  earlier name, which the owner asked to remove, and ADR 0024 asks for neither before a merge.

## Consequences

- ADR 0037, ADR 0038 and `docs/plans/2026-11-11-make-notepaddark10-a-real-application.md` call
  the application NotepadDark10 from 2026-11-10 on; this record is the only trace that its
  name changed.
- Nothing checks that the earlier name stays out: a test that looked for it would have to name it.
