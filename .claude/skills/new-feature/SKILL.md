---
name: new-feature
description: Start a new feature the project way - requirement first, acceptance test second, plan third, code last. Use when the user asks for new behaviour or says /new-feature.
---

# New feature

Follow the order. Do not write implementation code before step 4 is approved.

1. **Requirement.** Read `docs/requirements.md`. Draft the new entries with the next free IDs,
   status `draft`: observable behaviour, one concrete example with numbers, error behaviour,
   the exit code when there is one. Show the draft to the user and wait for it to be accepted
   before going on.
2. **Acceptance test.** Write the test(s) named after the requirement IDs (`R###_...`), in
   `tests/NotepadDark10.Tests`: they drive Core's models (the window's model with fake services
   for what Windows provides) and compare what the requirement shows, titles, texts, states and
   files; a rule of `NotepadDark10.Core` gets its own unit tests beside them. What needs WPF goes
   to `tests/NotepadDark10.UiTests` (`docs/design/ui-tests.md`). A change to a script gets its test
   in `tests/NotepadDark10.ProcessTests` instead (the rule "Process files"). If the feature has measurable output, add a case to
   `docs/validation.json` with `expected` left as `null` and a note in `docs/validation.md`
   saying it is unmeasured. The tests must fail now. Run them and paste the failing output.
3. **Decision.** If the feature needs a design choice with more than one reasonable answer,
   write `docs/decisions/NNNN-slug.md` (copy `0000-template.md`) with status `proposed`, the
   alternatives and your recommendation, and ask. Only the owner's explicit yes in this session
   makes it `accepted` (with the date); then, and not before, go on to the plan and the code
   without re-asking. A choice the owner answered in an earlier session is not asked again: the
   plan names its ADR, and the owner's approval of the plan is that yes. Measure before you
   design: a choice made on a guess is the kind an ADR later records as rejected.
4. **Plan.** Enter plan mode. List the files to touch, the order, and how each step is verified.
   After approval save the plan to `docs/plans/YYYY-MM-DD-slug.md`.
5. **Code.** Implement in `NotepadDark10.Core` first (the compile boundary CLAUDE.md names), then
   `NotepadDark10.App`, which shows what Core decides. Keep `scripts/verify.ps1 -SkipTests` green
   while editing; run the full gate before claiming done (on a branch that changes `scripts/` or
   the process tests, several minutes: give it a 10-minute timeout).
6. **Figures and golden files.** There is no golden file yet (ADR 0038). A feature that measures
   something adds its case here: an entry in `docs/validation.json` and its measurement in
   `tests/NotepadDark10.Tests/ValidationTests.cs`, as `docs/validation.md` describes, which
   `/validate` runs. If the change touched numeric code, run `/validate` and paste its drift table. A
   golden file, once there is one, is regenerated only for an intended change of its output:
   read its whole diff and carry each changed line, with the change the task meant to make, into
   the wrap-up report. A line the task did not mean to change, or any changed line of a golden
   `CLAUDE.md` names as carrying confirmed figures, is a finding: say so and stop (the rule "No
   test edited to pass", ADR 0033).
7. **Measure.** If step 6 added a case, fill in the `validation.json` figures from real
   output, paste the output in the session, and record the date in `validation.md`.
8. **Record.** Set the requirement status to `implemented`, add the CHANGELOG line, and update
   `README.md` (the user documentation) if the behaviour is user-visible; then `/wrap-up`.
