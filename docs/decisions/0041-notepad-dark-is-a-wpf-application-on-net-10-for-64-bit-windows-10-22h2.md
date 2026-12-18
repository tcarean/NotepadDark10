# 0041. Notepad Dark is a WPF application on .NET 10, for 64-bit Windows 10 22H2 and later

Date: 2026-12-18
Status: accepted 2026-12-18
Supersedes: 0038 in part (the empty console application and .NET 8)

## Context

On 2026-12-18 the owner asked, in chat, for NotepadDark10 to become a copy of the Notepad of
Windows 10 with dark themes, written in WPF on .NET 10; `docs/requirements.md` specifies it
(R-002 to R-071). ADR 0038 had made it an empty console application on .NET 8 for now, and had
recorded .NET 10 as recommended and not chosen then. .NET 8's support ended on 2026-11-10; .NET 10
is supported until November 2028. This machine has the SDKs 9.0.321, 10.0.405 and 11.0.101 and
the Windows Desktop runtimes 8.0.34, 9.0.23, 10.0.16 and 11.0.1. The owner's Windows is 10 Home
22H2, build 19045.

## Decision

- **WPF on .NET 10**: the program is a WPF application targeting `net10.0-windows`, built for
  x64; the SDK of `global.json` becomes a 10.0 SDK, and the language C# 14, .NET 10's own.
- **Windows 10 22H2 (build 19045) or later, 64-bit**, Windows 11 included (R-002): the build the
  program is measured and tested on. The installer refuses an older build and 32-bit Windows.
- **Nothing to install beforehand**: the installer brings what the program needs (R-002, R-062).
  Whether that is a self-contained build or the .NET Desktop Runtime installed beside it is
  chosen in the plan, from measured sizes and start times.
- **The layout of ADR 0002 stays**: `NotepadDark10.Core` holds the logic and references no UI; the
  WPF project is the entry point in place of `NotepadDark10.Cli`. The plan names the projects and
  moves the tests.

## Alternatives rejected

- **The console application of ADR 0038.** The owner now asks for a window.
- **.NET 8.** Its support ended on 2026-11-10.
- **.NET 11.** Installed here, but the owner asked for .NET 10, whose support runs as long.
- **WinForms.** The owner asked for WPF; WinForms draws with Windows' own controls, which offer
  Windows 10 no dark mode for menus, scroll bars and dialogs, while WPF draws every control itself.
- **WinUI 3.** The owner asked for WPF, and its controls look like Windows 11's, not Notepad's.

## Consequences

- Until the plan's first stage lands, the code is still ADR 0038's console application, and
  R-001 stays `implemented`; that stage drops R-001.
- Every machine that builds NotepadDark10 needs a .NET 10 SDK, and its tests the .NET 10 runtime;
  the .NET 8 runtime is no longer needed.
- A WPF project builds only on Windows, so a future CI needs a Windows runner, as ADR 0038 said.
