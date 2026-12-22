# 0053. The tests of Core run each on a thread of its own, not one of the pool

Date: 2026-12-22
Status: accepted 2026-12-22

## Context

xUnit 2.9 runs tests, by its default algorithm, `conservative`, on the threads of .NET's pool,
which starts with one thread a processor, 8 on the owner's machine. Stage 06 added tests that block
their thread while the map of a long line is made on a worker, itself a task of the pool, and one
that holds four workers on purpose. In a full run of the gate the tests then held every thread of
the pool for seconds, and the pool added threads only every few seconds while the processors were
busy: the squash commit of stage 06 failed the gate when
`FileTextTests.Completion_FailsWhenAProgressHandlerThrows_InsteadOfWaitingForever` waited 10 s for
a scan that had not started. Measured on 2026-12-22, in six runs of the gate's tests each, the scan
waited 0.03 s to 11.5 s to start on the branch, 0.05 s to 1.1 s on `main`, and 0.015 s to 0.023 s
on the branch with its tests on threads of their own. The owner chose the last, in chat.

## Decision

`tests/NotepadDark10.Tests/xunit.runner.json` sets xUnit's `parallelAlgorithm` to `aggressive`:
each test of Core runs on a thread xUnit makes for it, as the code it drives runs on the window's
thread in the program, and the pool is left to the work in the background, the scans and the maps.

## Alternatives rejected

- **Raising the pool's minimum for the tests (`ThreadPoolMinThreads`).** The tests would still
  hold threads of the pool while they wait for work on it, and the number would be a guess to
  tune as tests are added.
- **Running the long-line tests alone, after the rest.** A longer run, and other slow tests can
  still take every thread of the pool.
- **A longer wait in the test that failed.** It would hide the wait for a thread, not end it, and
  a test is not edited to pass.

## Consequences

- `TestRunnerTests` fails when a test of Core runs on a thread of the pool again, as it would if
  the file were left out of the build output.
- With this algorithm xUnit may start more tests than it has threads while tests await. The tests
  of Core have no async test, so as many run at once as before; an async test added later is
  weighed against that.
- The tests that need WPF, in `NotepadDark10.UiTests`, keep their own STA thread
  (`docs/design/ui-tests.md`) and do not change.
- In those runs the tests of Core took 25 s to 30 s, against 31 s to 80 s before.
