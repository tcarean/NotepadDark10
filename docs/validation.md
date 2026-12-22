# Validation

The project's memory of "how well it works, measured on what". Every case lives in
`validation.json` and is explained here. A number changes only after a re-measurement, with a
dated line below saying old value, new value and why.

## Cases

| ID | Fixture | Measured on | What it guards |
| --- | --- | --- | --- |
| V-001 | `big-1g.txt` | 2026-12-19, warm cache | R-053: from `FileOpener.Open` until the line index is complete and counts 13,421,773 lines, within 10 s |
| V-002 | `one-line-100m.txt` | 2026-12-19, warm cache | R-058: from `FileOpener.Open` until the file is indexed and counts 104,857,600 characters on 1 line, within 2.0 s |
| V-003 | `big-1g.txt` | 2026-12-20, warm cache | R-056: a copy of the file saved over itself after one `x` typed at line 1, from the window model's Save until the text reads from the saved file and the title has lost its `*`, within 15 s |
| V-004 | `one-line-100m.txt` | 2026-12-21, warm cache | R-058: from End in a text area showing the file, read into memory, indexed and drawn once, until the layout pass has drawn the caret at the line's end and the column is 104,857,601, within 0.2 s; the horizontal bar dragged to its end then shows the last character |

Each case in `validation.json` carries its requirement, the large file it reads, what it
measures and in which unit, the requirement's `limit`, and, once measured, the `expected` value
and the `tolerance` above it that counts as drift, with `measuredOn`. A figure is a time: lower is
better, so only a rise is drift.

The large files are generated, never committed: `LargeFiles` in the tests' support code writes
them byte for byte as `docs/requirements.md` ("How the figures are measured") defines them, into
`tests/testdata/large/` (or the folder `NOTEPADDARK10_TESTDATA_LARGE` names) when they are absent
or of the wrong size; the manifest lists their hashes. The first run on a machine writes 1.1 GB
and takes some seconds more.

`tests/NotepadDark10.Tests/ValidationTests.cs` is a theory over the cases of `validation.json`
but those that need WPF's text (V-004), which `tests/NotepadDark10.UiTests/ValidationTests.cs`
measures with the real font on its STA thread; both carry the trait `Category=Validation`, which `/validate` selects and `process.json`'s `testFilter`
keeps out of the gate (ADR 0044). For each case it prints a line
`V-NNN measured X s (limit L s, expected E s +/- T)` and fails when the figure passes the limit,
or the recorded value by more than the tolerance. `RepoInvariantTests` keeps `validation.json`
well formed and its IDs unique.

The figures so far are on a warm cache: the file had just been written or read. R-053 and R-058
hold on a cold cache ("How the figures are measured"), which needs a restart or RAMMap run as
administrator; stage 15 of the plan measures them so (the owner's part).

V-003 makes its copy beside the large files, flushes it to the disk before the clock starts, as
a file the user opens is, and deletes it: it needs 2 GiB of free space there. Its time is the
disk's, hence its wide tolerance.

## How to re-measure

```bash
dotnet test NotepadDark10.sln -c Release --filter "Category=Validation"
```

Add `--logger "console;verbosity=detailed"` to see the measured lines. Or `/validate` in Claude
Code, which prints expected versus measured for every case and stops on drift instead of editing
the figures.

## History

- 2026-12-19: V-001 and V-002 added and measured on the text model of stage 03, four runs each on
  a warm cache: V-001 1.707, 1.621, 1.676, 1.530 s (recorded 1.65 s, tolerance 0.5 s); V-002
  0.197, 0.178, 0.138, 0.157 s (recorded 0.17 s, tolerance 0.1 s).
- 2026-12-20: V-003 added and measured on the editing model of stage 04: 7.095, 6.966, 6.734,
  7.889 s (recorded 7.0 s, tolerance 4.0 s). Four runs before them, with the copy not flushed
  first, took 12.848, 11.910, 15.324 and 15.564 s: the save waited for the copy's gigabyte too.
  Writing and flushing 1 GiB to that disk with nothing else took 7.8 to 10.5 s. V-001 and V-002
  in the same four runs: 0.922 to 0.978 s and 0.080 to 0.101 s; their recorded values stay. The
  day's first run, the files not read since the day before, gave V-001 7.879 s and V-002
  0.970 s: within the limits, and a first sign of the cold figures of stage 15.
- 2026-12-21: V-004 added and measured on the long lines of stage 06, four runs with the processor
  35 to 76 % busy with another session's builds: 0.032, 0.047, 0.066, 0.028 s (recorded 0.045 s,
  tolerance 0.1 s). Its clock stops when the layout pass has drawn the caret: making the test's
  own bitmap once took 140 ms after the first End of a process, which the program never spends.
  In the same session, with the scan now counting the longest line: V-001 1.603, 1.621, 1.898,
  1.569 s; V-002 0.122, 0.130, 0.137, 0.136 s; their recorded values stay. V-003 gave 10.537,
  11.121, 11.549, 10.025 s, two runs above 7.0 s + 4.0, the processor 37 to 98 % busy; run in turn
  with `main`'s build under the same load it gave 14.627, 12.072, 9.214 s and `main`'s 10.478,
  11.708, 10.072 s: the load's, not this change's, whose save path is the same. Its figure stays,
  a finding for the owner.
- 2026-12-22: V-003 measured from the window model's Save instead of `DocumentSaver.Save`, in stage 08:
  8.998 s, one run. The model adds nothing that takes time to the save it calls; the recorded value
  stays.
