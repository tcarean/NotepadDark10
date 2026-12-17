# 2026-12-18 Name task branches by their kind: feature/, fix/ or chore/

## Context

The owner asked (in chat, 2026-12-18) that the assistant's task branches stop starting with
`claude/` and start with `feature/` or `fix/`, after the kind of task. Answers to the follow-up
questions, same day:

- A task that is neither (docs, refactor, tests alone, the process, this task) gets `chore/`.
- The assistant may commit on any `feature/`, `fix/` or `chore/` branch. `claude/` no longer
  marks "the assistant's branch"; `main` and every other branch stay the owner's. The owner's
  own branches with these prefixes are no longer protected from the assistant's commits.
- The project folder has no `.git`: work in place, run the full gate, no branch, no worktree,
  no commit; the owner commits later. (Had git existed, the branch would have been
  `chore/Name-task-branches-by-kind`.)

`claude/` is not just a convention: `scripts/hooks/claude-commit-gate.ps1` (step 3) refuses an
assistant commit off `claude/`, and `scripts/hooks/pre-commit` (step 0) refuses a session's
commit on `claude/` in the main checkout. Both change, test first (the rule "Process files").

Assumption: the three prefixes stay literals in the two hooks, as `claude/` was. They are the
process's convention, not a fact about NotepadDark10, so they are not a `process.json` key; the sh
hook also cannot read JSON without a new dependency.

## Steps

1. **Tests first** (`tests/NotepadDark10.ProcessTests/`), then run them to see them red:
   - `HookTests.cs`: the throwaway repo starts on `feature/Test-the-hooks`; the blocked theory
     becomes `CommitGate_OnABranchWithoutATaskPrefix_IsBlocked` (`main`, `master`,
     `claude/Old-task`, `release/1.0`, `Fix/Upper-case`); the old `feature/claude-x` case goes,
     because that behaviour is the one the owner changed; new theory
     `CommitGate_OnATaskBranch_RunsTheGate` (`feature/`, `fix/`, `chore/`); the worktree test
     uses `fix/Other-task`; summaries cite ADR 0039.
   - `GitHookTests.cs`: task branch `feature/Task`; the session-commit refusal becomes a theory
     over `feature/Task`, `fix/Task`, `chore/Task` and asserts the move instructions name
     `.claude/worktrees/Task` (prefix stripped); "Claude branch" test names become "task branch".
   - `DesignCheckTests.cs`, `ReleaseTests.cs`, `VerifyScopeTests.cs`: the sample branch
     `claude/Task` becomes `feature/Task` (any non-main branch; no behaviour change).
   - Red run: `dotnet test tests/NotepadDark10.ProcessTests -c Release --filter "FullyQualifiedName~HookTests"`.
2. **Scripts**:
   - `claude-commit-gate.ps1` step 3: case-sensitive `-cnotmatch '^(feature|fix|chore)/.'`;
     message "the assistant commits only on the feature/, fix/ or chore/ branch of its task";
     header step 3 says the same, citing ADR 0039.
   - `pre-commit` step 0: `case` on `feature/?*|fix/?*|chore/?*`, folder name `${branch#*/}`;
     header updated. `pre-merge-commit` header line updated.
3. **Decision**: new `docs/decisions/0039-task-branches-are-named-feature-fix-or-chore.md`
   (context: the owner's request and answers; decision: the three kinds, the worktree folder
   without the prefix so a kind renamed before the first commit needs no folder move, a mixed
   task takes the kind of its main purpose, the commit gate's and pre-commit's checks;
   rejected: two prefixes only, keeping `claude/`, a `claude/` marker inside the name, a
   `process.json` key; consequences: old `claude/` branches become the owner's, the tests that
   guard it). Supersedes `0013 in part`, `0019 in part`, `0021 in part`, `0026 in part`; each of
   those gets only a `; <part> superseded by 0039` clause on its Status line (ADR 0024).
4. **Rules and docs** that state the prefix:
   - `.claude/rules/process.md`: rules "Commits and merges", "Branches" (the three kinds, the
     owner's example as `chore/Document-the-console-extension-contract-and-goldens`),
     "Worktrees" (`git worktree add .claude/worktrees/<Task-name> -b <kind>/<Task-name> main`).
   - `.claude/skills/wrap-up/SKILL.md` step 11; `.claude/settings.json` `$comment` (two places);
     `README.md` "What is enforced".
   - `CHANGELOG.md`: an `### Internal` line under `[Unreleased]`.
   - Save this plan as `docs/plans/2026-12-18-name-task-branches-by-kind.md`.
5. **Gate**: `scripts/verify.ps1` with a 10-minute timeout; with no git it runs the process
   tests too. No commit.

Left as history (ADR 0024): the Context and Consequences of older ADRs and the 2026-11-11 plan
that mention `claude/`; `.claude/settings.local.json` (machine-local).

## Verification

- Red, then green: the filtered `HookTests`/`GitHookTests` run before and after step 2.
- Full gate green: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1`,
  last lines pasted, `process tests:` showing they ran; `check-decisions` accepts 0039 and the
  four Status clauses.
- `Grep` for a branch-prefix `claude/` (not `.claude/`) outside ADR history, the old plan and
  `bin`/`obj` finds nothing.

## What deviated

- `scripts/verify.ps1` could not go green: its step 3, `check-design.ps1`, lists the project's
  files through git and fails in a folder with no `.git` ("cannot list the files ... the check
  reads them from git"). That holds without this change too. Steps 1 and 2 passed; steps 4 to 7
  (restore, format, build, every test, the process tests included) were run by hand with the
  gate's own commands.
- Red before green as planned: with the old hooks, 26 of the 56 `HookTests` and `GitHookTests`
  failed; with the new ones all 56 passed.
