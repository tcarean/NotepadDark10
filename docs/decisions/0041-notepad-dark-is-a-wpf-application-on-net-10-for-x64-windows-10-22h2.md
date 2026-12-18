# 0041. Notepad Dark is a WPF application on .NET 10, for x64 Windows 10 22H2

Date: 2026-12-18
Status: accepted 2026-12-18
Supersedes: 0038 in part (the empty console application, .NET 8 and the release of the console project)

## Context

On 2026-12-18 the owner asked, in chat, for NotepadDark10 to become a copy of the Notepad of
Windows 10 with dark themes, written in WPF on .NET 10; `docs/requirements.md` specifies it
(R-002 to R-071). ADR 0038 had made it an empty console application on .NET 8 for now, published
framework-dependent with no runtime declared, and had recorded .NET 10 as recommended and not
chosen then. .NET 8's support ended on 2026-11-10; .NET 10 is supported until November 2028.
This machine has the SDKs 9.0.321, 10.0.405 and 11.0.101 and the Windows Desktop runtimes
8.0.34, 9.0.23, 10.0.16 and 11.0.1. The owner's Windows is 10 Home 22H2, build 19045, which has
no Windows Sandbox and no Hyper-V; the owner has no Windows 11 to test on.

## Decision

- **WPF on .NET 10**: the program is a WPF application targeting `net10.0-windows`, built for
  x64; the SDK of `global.json` becomes a 10.0 SDK, and the language C# 14, .NET 10's own.
- **x64 Windows 10 22H2 (build 19045)**, the build the program is measured and tested on
  (R-002). The installer refuses an older build, 32-bit Windows and ARM64 Windows. It does not
  refuse a later build, Windows 11 among them, but nothing is tested there.
- **Nothing to install beforehand**: the installer brings what the program needs (R-002, R-062).
  Whether that is a self-contained build or the .NET Desktop Runtime installed beside it is
  chosen in the plan, from measured sizes and start times.
- **The installer is tested in a virtual machine**: VirtualBox with Windows 10 22H2 x64 and no
  .NET runtime, outside the gate (R-067), since a per-machine install needs administrator rights
  and a clean Windows.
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
- **Windows 11 as a supported system.** Nothing to test it on.

## Consequences

- Until the plan's first stage lands, the code is still ADR 0038's console application, and
  R-001 stays `implemented`; that stage drops R-001.
- Every machine that builds NotepadDark10 needs a .NET 10 SDK, and its tests the .NET 10 runtime;
  the .NET 8 runtime is no longer needed.
- The release publishes the WPF project for `win-x64`, so ADR 0034 applies: the runtime is
  declared where that record says, and the lock files carry it.
- A WPF project builds only on Windows, so a future CI needs a Windows runner, as ADR 0038 said.
