# Validation

The project's memory of "how well it works, measured on what". Every case lives in
`validation.json` and is explained here. A number changes only after a re-measurement, with a
dated line below saying old value, new value and why.

## Cases

| ID | Fixture | Measured on | What it guards |
| --- | --- | --- | --- |

None yet: NotepadDark10 shows an empty window and computes no figure, so there is nothing to
measure (ADR 0038).
`RepoInvariantTests` keeps `validation.json` well formed and its IDs unique until then.

## The first case

The first feature with a measurable output adds, in the same task (`/new-feature`, step 6):

- an entry in `validation.json`: `id` (`V-001`), the fixture or large file it reads, `measuredOn`,
  `expected` and `tolerance`, the expected figures left `null` until they are measured;
- a row in the table above;
- `tests/NotepadDark10.Tests/ValidationTests.cs`, a theory over the cases of `validation.json`, with
  the trait `Category=Validation`, which `/validate` selects and `process.json`'s `testFilter`
  keeps out of the gate, every case of it (ADR 0044).

## How to re-measure

```bash
dotnet test NotepadDark10.sln -c Release --filter "Category=Validation"
```

Or `/validate` in Claude Code, which prints expected versus measured for every case and stops on
drift instead of editing the figures.

## History

None yet.
