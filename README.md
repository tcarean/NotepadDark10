# NotepadDark10

Notepad Dark for Windows 10 is to be a copy of the Notepad of Windows 10 with dark themes, as
`docs/requirements.md` specifies it. For now it is a WPF application that shows one empty window
titled `Untitled - Notepad Dark for Windows 10`; the plan
`docs/plans/2026-12-18-notepad-dark-00-overview.md` builds the rest, stage by stage.

## Requirements

- To run: x64 Windows 10 version 22H2 and the .NET 10 Desktop Runtime. The installer, once there
  is one, brings what the program needs (R-002).
- To build and test: Windows, the .NET SDK 10.0.4xx pinned in `global.json`, which brings the
  .NET 10 runtimes the program and the tests run on, Windows PowerShell 5.1 or `pwsh`, and git.

## Build and run

```bash
dotnet build NotepadDark10.sln -c Release --nologo
```

```bash
dotnet run --project src/NotepadDark10.App
```

A release (`scripts/release.ps1`, see below) publishes `NotepadDark10.exe` for x64 Windows,
framework-dependent (it needs the .NET 10 Desktop Runtime), into `artifacts/X.Y.Z/`.

## Development

NotepadDark10 is worked on mostly with Claude Code, under a process whose rules are mechanisms where
they can be. Every session loads `CLAUDE.md` (the commands, the layout, NotepadDark10's own rules)
and `.claude/rules/process.md` (the process rules); the reasons behind them are the decision
records in `docs/decisions/`.

In a new clone, once:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/install-hooks.ps1
```

Then the gate, which every commit runs:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1
```

In Claude Code: `/new-feature` for any new behaviour, `/wrap-up` at the end of every task,
`/validate` after a change to numeric code, `/docs-health` monthly and after a model change,
`/mutate` to measure the tests of Core, `/release` to cut a tagged version.

### Where things are

| Path | Role |
| --- | --- |
| `CLAUDE.md` | commands, layout, NotepadDark10's own rules; under 200 lines |
| `.claude/rules/process.md` | the process rules, each with a name; loaded with `CLAUDE.md` |
| `docs/requirements.md` | requirements with an ID and a status; the source of truth for behaviour |
| `docs/notepad-reference.md` | Windows 10 Notepad as measured, the reference the requirements copy |
| `docs/decisions/` | one record per decision, one sequence, cited by number |
| `docs/validation.md`, `docs/validation.json` | acceptance figures, read by the tests; none yet |
| `docs/plans/`, `docs/design/` | approved plans; design notes, the only place that says how code works |
| `tests/testdata/` | fixtures and their manifest with hashes; large files outside git; for now the measured Notepad reference (`notepad-*` fixtures, screenshots outside git) |
| `process.json` | what the scripts, skills and agent need to know about NotepadDark10 |
| `scripts/verify.ps1` | the gate: test data manifest, decisions, design notes, restore, format, build with warnings as errors, tests |
| `scripts/process-config.ps1` | reads `process.json` for the other scripts |
| `scripts/check-testdata.ps1`, `scripts/check-decisions.ps1`, `scripts/check-design.ps1` | the gate's checks of the test data, the decision records and the design notes |
| `scripts/hooks/` | the git hooks `pre-commit`, `pre-merge-commit` and `commit-msg`; the Claude Code hooks: commit gate, edit tracking, Stop gate |
| `scripts/install-hooks.ps1` | points git at `scripts/hooks/` |
| `scripts/release.ps1`, `scripts/merge-publish.ps1` | the mechanical part of a release, on `main` only |
| `scripts/mutate.ps1`, `.config/dotnet-tools.json` | mutation testing of Core with Stryker.NET, on demand, never in the gate |
| `.claude/settings.json` | permissions and hooks, versioned; `settings.local.json` stays on its machine |
| `.claude/skills/`, `.claude/agents/` | the six skills and the `docs-auditor` agent |
| `src/NotepadDark10.Core/` | the logic: everything decided without a window |
| `src/NotepadDark10.App/` | the WPF application, `NotepadDark10.exe`: the windows and what Windows provides |
| `tests/NotepadDark10.Tests/` | Core's unit tests, acceptance tests named after the requirements, repository rules, the licence notice |
| `tests/NotepadDark10.UiTests/` | the tests that need WPF; those that start the program on the desktop run outside the gate |
| `tests/NotepadDark10.ProcessTests/` | the tests of the scripts; the gate runs them when the scripts change |

### What is enforced, not just written

- A commit without a green `scripts/verify.ps1`: refused by git's `pre-commit` and by the Claude
  Code commit hook; `--no-verify` is blocked.
- A merge without conflicts whose result is not green: refused by `pre-merge-commit`, which runs
  the same gate (ADR 0022).
- A Claude Code turn that edited code (`src/`, `tests/`, `scripts/`) without a green gate after
  the last edit: refused by the Stop hook, which points at `/wrap-up`.
- A git commit by the assistant on `main`, on any branch other than a task branch
  (`feature/...`, `fix/...` or `chore/...`, after the kind of task) or on a detached HEAD:
  refused by the Claude Code commit hook; commits there are the owner's (ADR 0021, ADR 0039).
  A Claude Code session's commit on a task branch in the main checkout: refused by
  `pre-commit` (ADR 0026).
- A commit message on more than one line, with trailers or over 100 characters: refused by
  `commit-msg`, for everyone.
- Any `git merge`, `push`, `rebase`, `tag` or `branch -D` by the assistant: asks the owner
  first, through the `ask` list of `.claude/settings.json`.
- An `implemented` requirement without a test named `R###_...`, or a test named after an ID that
  does not exist; a decision cited that has no record; a rule cited by its number in `CLAUDE.md`,
  the rules, the skills, the agent or the scripts; a path named in this README that does not
  exist: `RepoInvariantTests` fails. It reads the `R###_` names of `tests/NotepadDark10.UiTests/`
  from their sources.
- A `.cs` or `.xaml` file under `src/` or `tests/` that does not start with the licence notice,
  or a `LICENSE` that is not the GPL's text: `LicenceNoticeTests` fails (ADR 0043).
- A decision record whose header is out of format, a number used twice, a supersession written
  on one side only: `scripts/check-decisions.ps1` fails the gate (ADR 0024).
- A design note missing from its index, without a `Covers:` sentence, or covering a path git
  does not have: `scripts/check-design.ps1` fails the gate (ADR 0031).
- A test data file missing or changed: `scripts/check-testdata.ps1` fails the gate.
- A release outside `main`, of a version already released, not above the newest CHANGELOG
  heading or below `<Version>`: `scripts/release.ps1` refuses it before it changes anything
  (ADR 0029).

What stays judgement: whether a change deserves a decision record, whether a requirement is well
written, whether every type and method has its documentation comment (ADR 0035), whether a
design note still describes its code, and whether this README still explains the scripts
correctly; `/wrap-up` asks each of these.

### Where it came from

NotepadDark10 began as a copy of ClaudeCodeStarterKit, the owner's starting point for .NET projects,
made on 2026-11-10 and turned into this application on 2026-11-11; ADR 0037 records what
changed.

## License

GPL-3.0-or-later; see `LICENSE`.
