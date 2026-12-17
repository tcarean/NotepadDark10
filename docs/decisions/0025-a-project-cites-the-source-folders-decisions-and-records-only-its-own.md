# 0025. A project cites the source folder's process decisions and records only its own

Date: 2026-09-30
Status: superseded by 0037
Supersedes: 0009 in part (the list of inputs); 0018 in part (the auditor's extra inputs)

## Context

The process decisions recorded in the source folder, the folder the process is maintained in
(branches, commits, the gate, sync, hooks), apply to every project that adopts the process. The
first adopter recorded some of them again as short ADRs of its own that point back at the
source folder, because the owner wanted the rules found from the project's own decisions, and
others not: of the eleven process decisions taken since it adopted the process, 0014, 0020 and
0022 have none. The cost showed within a week: one project ADR per process change, written only
when someone remembered; numbers clashing between parallel branches, so that three accepted
process ADRs (0013, 0015, 0021) were edited to follow the adopter's renumbering; the decision
text in two places. Separately, the synced files cited bare "ADR NNNN" and "rule N", which in an
adopter resolve to its own, unrelated decisions and rules: `/wrap-up` called the shared folders
"the source folder's (rule 15)", and the adopter's rule 15 is about metrics. On 2026-09-30 the
owner decided, in chat, to stop mirroring.

## Decision

- A process decision lives only in the source folder's `docs/decisions/`. A project that adopts
  the process follows every one of those ADRs unless one of its own ADRs records a deviation. A
  project writes an ADR only for its own choice: a deviation, or a value or step of its own
  (`process.json`, `docs/skills.md`). A decision that reaches a project through
  `scripts/sync.ps1` gets no project ADR.
- Outside the source folder, one of its decisions is cited with a qualifier naming the source
  folder before the number. Its synced files (`scripts/`, `.claude/skills/`, `.claude/agents/`)
  and its git hooks, which run in every folder of a monorepo, cite every ADR that way, and cite
  a rule by the ADR that records it or by its words, never by its number: each project numbers
  its `CLAUDE.md` rules its own way.
- A new ADR of the source folder names no adopter's ADR numbers; those that already do are not
  rewritten. When such an ADR supersedes part of what a project ADR says, the task adds
  `; <part> superseded by <the qualified number>` to that project ADR's Status, on the task
  branch.
- The `docs-auditor` also reads the source folder's `docs/decisions/`, found through the
  configuration's key for that folder: titles and Status first, bodies when a question needs
  them. ADR 0011 kept the guide out of the audit because it is not part of a project. The source
  folder's ADRs are not part of it either, but the project follows them as its own process
  decisions, so a model rebuilding it from its docs needs them; the guide only explains them.
  This also changes the auditor's extra inputs, which ADR 0018 limited to `audit.alsoRead`.
- Project ADRs that already restate process decisions stay as they are; nothing is backfilled.

## Alternatives rejected

- **Keep a pointer ADR in each project for each process decision.** One ADR per process change
  per project, number clashes between branches, the decision text twice; and several process
  decisions had none anyway.
- **An index of the source folder's ADRs in the project's adoption ADR.** An accepted ADR is not
  rewritten (ADR 0024), and a list kept by hand goes stale with every new ADR there.
- **A synced copy of the source folder's decisions inside each project.** Findable with a grep in
  the project, but every process ADR twice, which is what this decision removes; kept as the
  fallback if the auditor's route proves not enough.
- **Qualify the ADR references and keep rule numbers.** The source folder and its first adopter
  already number their rules differently.

## Consequences

A test in `RepoInvariantTests` fails on a bare ADR number or a rule number in the synced folders
or the git hooks. `/wrap-up` step 6 carries the rule when an ADR is written, step 9 the Status
update when an ADR of the source folder supersedes part of a project ADR. A project with no
source folder beside it (no such key) gives its auditor no decisions from there, as step 0 of
the gate skips the sync check there.
