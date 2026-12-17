# 0039. Task branches are named feature/, fix/ or chore/ after the kind of task

Date: 2026-12-18
Status: accepted 2026-12-18
Supersedes: 0013 in part (the claude/ prefix); 0019 in part (the claude/ prefix in the command and the folder name); 0021 in part (claude/ as the mark of the branches the assistant commits on); 0026 in part (the claude/ prefix of the branch condition)

## Context

Since ADR 0013 every task branch has been named `claude/` plus its task, and two hooks read the
prefix: `claude-commit-gate.ps1` lets the assistant commit only on a `claude/` branch
(ADR 0021), and `pre-commit` refuses a session's commit on one in the main checkout (ADR 0026).
ADR 0013 had rejected a category prefix as one more choice per branch, for no reader. On
2026-12-18 the owner asked, in chat, that a branch start with `feature/` or `fix/` after the kind
of task instead, and answered, the same day, the two questions this raised: a task that is
neither gets a third prefix, `chore/`; and the assistant may commit on any branch with one of the
three prefixes. People name their own branches that way too, so the prefix no longer tells the
assistant's branches from the owner's.

## Decision

- A task branch is named after the kind of task, then the task in English as before (an
  imperative phrase, words joined by hyphens, first letter capital):
  - `feature/` for new or changed behaviour;
  - `fix/` for a bug fix, which starts with a failing test (the rule "Test before fix");
  - `chore/` for everything else: documentation, a refactor, tests alone, the process, the
    preparation of a release.

  A task that mixes kinds takes the kind of its main purpose. The owner's example of ADR 0013
  becomes `chore/Document-the-console-extension-contract-and-goldens`. `claude/` is no longer
  used.
- The worktree folder is the branch name without its kind:
  `git worktree add .claude/worktrees/<Task-name> -b <kind>/<Task-name> main`. A kind found wrong
  before the first commit is fixed with `git branch -m`, and the folder stays where it is.
- `claude-commit-gate.ps1` lets the assistant commit only on a branch whose name starts with
  `feature/`, `fix/` or `chore/`, in lower case, followed by a name; `main`, any other branch and
  a detached HEAD stay the owner's (ADR 0021). Any branch with one of these prefixes is open to
  the assistant's commits, the owner's own included.
- `pre-commit` refuses a Claude Code session's commit on a branch with one of the three prefixes
  in the main checkout (ADR 0026), and the way out it prints names the worktree folder without
  the kind.

## Alternatives rejected

- **Two prefixes only, `feature/` for everything that is not a fix.** The owner chose a third: a
  documentation or process task named `feature/` would claim to add behaviour.
- **Keep `claude/` as the mark of the assistant's branches, or put it inside the name
  (`feature/claude-...`).** The owner asked for the kind to lead the name; a marker inside it
  lengthens every name to keep a protection the owner chose to give up.
- **Commit only in worktrees under `.claude/worktrees/`, so the owner's own `feature/` branches
  stay the owner's.** Offered; the owner chose the prefix alone. In the main checkout,
  `pre-commit` already refuses a session's commit on these branches.
- **The prefixes as a `process.json` key.** They are the process's convention, the same in every
  project that follows it, not a fact about NotepadDark10; and `pre-commit`, a POSIX sh script, would
  need a JSON reader to get them.

## Consequences

`HookTests` guards the commit gate: a commit on `feature/`, `fix/` or `chore/` runs the gate; one
on `main`, `master`, `claude/...`, `release/...` or `Fix/...` is refused before it. `GitHookTests`
guards `pre-commit`: a session's commit on each of the three in the main checkout is refused, and
the message names `.claude/worktrees/<Task-name>`. A branch still named `claude/...` is from now
on the owner's: the assistant can no longer commit on it, and `pre-commit` no longer refuses a
session's commit on it in the main checkout. There was none in NotepadDark10, which had no git
repository yet when this was decided. The rules "Commits and merges", "Branches" and
"Worktrees", `/wrap-up` step 11, the README and the comment of `.claude/settings.json` say the
same. Older ADRs that name `claude/` in their Context or Consequences stay as they are, as
history (ADR 0024).
