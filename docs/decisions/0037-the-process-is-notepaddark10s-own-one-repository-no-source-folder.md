# 0037. The process is NotepadDark10's own: one repository, no source folder, the scripts tested here

Date: 2026-11-11
Status: accepted 2026-11-11
Supersedes: 0004; 0006; 0010 in part (the <folder>-vX.Y.Z tag inside a monorepo); 0011 in part (the guide and a test that runs only beside it); 0012 in part (Romanian for what only people read); 0015 in part (the root line of a monorepo); 0016; 0017 in part (the source folder and its key, sync.ps1, step 0, a project never editing scripts/, the tests kept in the source folder); 0018 in part (the mirrored skills and agent, the project steps in docs/skills.md); 0022 in part (the hook kept only in the source folder); 0024 in part (a qualified reference to the source folder's records, the check synced like every script); 0025; 0027 in part (the absolute core.hooksPath of the main checkout's .githooks/); 0028 in part (the synced rules subfolder, the process keys compared by sync.ps1, the shared-folder list); 0031 in part (the check synced like every script, the guide explaining the scripts); 0034 in part (GHID.md's Release section); 0035 in part (the rule's arrival through the sync of the rules file); 0036 in part (sibling projects as components of a release)

## Context

NotepadDark10 began as a copy of ClaudeCodeStarterKit, the owner's starting point for .NET projects
worked on with Claude Code, which lives in the owner's `photo` repository; the copy was made on
2026-11-10 and turned into this application on 2026-11-11. The copy carried a sample (a statistics
CLI), its own process (the gate, the git and Claude Code hooks, six skills, an agent, the rules)
and records 0001 to 0036, made there between 2026-09-24 and 2026-10-24, before NotepadDark10 existed.
Those records describe a process kept in one source folder and copied into several projects:
`scripts/sync.ps1` mirrored the shared folders, step 0 of the gate compared them, and a project
cited the source folder's records with a qualifier. The copy's configuration named itself as that
source folder, so step 0 was skipped and `sync.ps1` had nothing to copy. On 2026-11-10 the owner
asked for the folder to become a real application named NotepadDark10, with every mechanism and gate
working and no reference left to the starter it came from. MindfulnessReminder had been through
the same change the day before (its ADR 0075), reviewed twice and merged on 2026-11-11 at
`51204bb`; this copy's scripts, skills, agent and rules were byte for byte the ones it started
from. The plan is `docs/plans/2026-11-11-make-notepaddark10-a-real-application.md`.

## Decision

- **Nothing that needs a source folder or a second project stays.** `scripts/sync.ps1`, step 0
  of `scripts/verify.ps1`, the configuration's key for the source folder, the Stop hook's check
  of shared folders, qualified references in `scripts/check-decisions.ps1`, the `.githooks/`
  branch of `scripts/install-hooks.ps1` (a project below the root of its repository is refused),
  the `<folder>-vX.Y.Z` tag and the components of `scripts/release.ps1`, and `rename.ps1` are
  gone. The git hooks live in `scripts/hooks/`, and `install-hooks.ps1` sets
  `core.hooksPath = scripts/hooks`. What works on one project stays, even where it was written
  for several: the hooks find the project of a commit or an edit by walking up to its
  `scripts/verify.ps1` or its `process.json`, which is how a commit in a worktree runs that
  worktree's gate.
- **The scripts are tested here.** Their tests are a project of their own,
  `tests/NotepadDark10.ProcessTests/`, which references no project of the solution; every class carries
  the trait `Category=Process`. They are MindfulnessReminder's at `51204bb`, which are the
  starter's own tests of its scripts adapted to one repository, with three of its own added. What
  changed in the port: the namespace, the temporary folders' prefix, the solution name the tests
  look for (`Repo.cs`), the numbers of the records cited in comments (mapped to this
  repository's), and that project's licence banner, removed. Two tests named the starter: one now
  refuses another project's record ("FlatCheck's ADR 0007") as a reference, and the other counts
  the lines of the gate's steps, eight, where it looked for the old step's line, a stronger check
  of the same thing. `process.json`'s `processTests` names the category and the paths they test
  (`scripts/` and their own project): `verify.ps1` leaves them out unless one of those paths
  differs from where the branch left `main`, CI is `"true"` or it runs with `-All`, which
  `release.ps1` passes; where git cannot tell, as before the first commit, they run. The Stop hook
  judges an edit under those paths like an edit of code.
- **The names say what the files are.** The configuration is `process.json`, read by
  `scripts/process-config.ps1` (`Read-ProcessConfig`, `Find-Project`, `ConvertTo-ConfigFolder`,
  `Get-ConfigFolderPath`, `Get-ScriptShell`); the process rules are `.claude/rules/process.md`.
- **One sequence of decisions, cited by number.** Records 0001 to 0036 keep their numbers,
  dates, decisions and reasons. On 2026-11-11, at the owner's word, their wording was rewritten
  once, so that the starter's name for itself leaves them too: it became what it meant in each
  sentence (the process, the source folder, a project that uses the process); a renamed path
  took its present name; FlatCheck, `photo` and the monorepo stay where they carry a reason.
  This is a one-time exception to ADR 0024, which holds from here on; the earlier wording is in
  the starter's own history. What no longer holds is superseded here, as the Supersedes line
  lists. A new record takes the next number.
- **The rules and the skills are NotepadDark10's.** `.claude/rules/process.md` holds the process
  rules, with no source folder and no project to tell apart; its rule "Process files" says the
  process is changed like code, its tests first. `docs/skills.md`, whose sections were empty, is
  gone, and the skills read only `process.json`. `GHID.md` (the starter's guide, in Romanian),
  `monorepo/`, the prompt that regenerates the starter, `bitbucket-pipelines.yml`, the
  starter's 18 plans and its changelog entries were not carried; they stay in the starter.
  Everything in the repository is in English, the README included.
- **NotepadDark10's history starts at the owner's first commit**, of the finished conversion; the
  copy itself never entered it, at the owner's word. The provenance is named twice, here and in
  one sentence of the README.

## Alternatives rejected

- **Keep the copy as its own source folder.** Step 0 printed a skip line at every gate run, a
  343-line `sync.ps1` had nothing to copy, and the rules forbade editing what only this
  repository holds.
- **Keep the old records' text as history, as MindfulnessReminder did.** Put to the owner,
  recommended; the owner chose to reword them, so that no file keeps the word.
- **Renumber the records.** There are no records of NotepadDark10's own before this one: the
  starter's 36 are already one sequence by date.
- **Run the process tests at every commit, as the starter did.** Measured on 2026-11-11: the
  112 tests took from 2 min 45 s to 4 min 42 s in the day's runs, and the gate without them
  about 20 s.
- **Commit the copy first and work on a task branch.** Recommended; the owner chose to work in
  place and commit once, so that the copy is not in the history.

## Consequences

- A later version of the starter can no longer be copied over these files: they differ, and the
  starter is a source of ideas, not of files.
- Every commit of a branch that changes `scripts/` or the process tests runs them, which takes
  minutes, and a commit of the assistant runs the gate twice, in its hook and in `pre-commit`;
  a branch that changes neither keeps the gate's short time. Until the first commit there is no
  `main` to compare with, so every gate run includes them.
- The first run of the process tests in a CI is the first push of a repository with a CI, which
  NotepadDark10 does not have yet (ADR 0038).
- `RepoInvariantTests` guards what can be guarded: every cited record exists, no rule is cited
  by number, the README names only paths that exist.
