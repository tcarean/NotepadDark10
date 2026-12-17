# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in `Directory.Build.props`.

## [Unreleased]

### Added

- NotepadDark10, a completely empty console application for now, on .NET 8 (ADR 0038): `notepaddark10`,
  run with or without arguments, writes nothing and exits with code 0 (R-001). `NotepadDark10.Core`
  will hold the logic; `NotepadDark10.Cli` is the entry point.
- The development process, NotepadDark10's own (ADR 0037): the gate `scripts/verify.ps1`; the git
  hooks `pre-commit`, `pre-merge-commit` and `commit-msg`, installed by
  `scripts/install-hooks.ps1`; the Claude Code commit gate, edit tracking and Stop gate; the
  skills `/new-feature`, `/wrap-up`, `/validate`, `/docs-health`, `/mutate` and `/release`; the
  `docs-auditor` agent; decision records 0001 to 0038; and the tests of the scripts,
  `tests/NotepadDark10.ProcessTests`, which the gate runs when the scripts change, in CI and at a
  release.

### Internal

- Task branches are named after the kind of task, `feature/`, `fix/` or `chore/`, instead of
  `claude/`; the Claude commit gate lets the assistant commit on those three, and `pre-commit`
  refuses a session's commit on them in the main checkout (ADR 0039).
