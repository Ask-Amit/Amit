# AmitInstall - Design (tables first, then how it is built)

## Tables
None. This project has no database tables.

## What Amit needs on a person's computer (research, 2026-12-02, from the providers' own pages)
What the Helper's coding connection checks before it says "ready": (1) the Amit sign-in; (2) Claude Code, the command-line program, runnable and signed in to a paid claude.ai account whose email is the Hub login or a linked Claude email; (3) the Amit folder setting, `%LOCALAPPDATA%\AmitComputerHealth\AmitCoder\config.json` with {"amitFolder": "<path>"} and a CLAUDE.md inside that path; (4) Node.js (the coding engine needs it for now). The Helper finds Claude Code in this order: `%USERPROFILE%\.local\bin\claude.exe`, `%APPDATA%\npm\claude.cmd`, `claude` on PATH, then the VS Code extension's copy.

| Program | Why | Cost | Silent install | Notes |
|---|---|---|---|---|
| Claude Code (command line) | the Helper runs it | free; needs the person's own paid Claude plan | `irm https://claude.ai/install.ps1 \| iex` (no admin needed) | from Anthropic; the native install updates itself; a winget install does not |
| Node.js | the coding engine needs it for now | free, MIT licence | `msiexec /i <file>.msi /qn` (needs admin) | switches are from third-party guides: test before relying on them |
| Git for Windows | maybe not needed | free, GPLv2 | `/VERYSILENT /NORESTART` | official flags on gitforwindows.org; bundling it would mean shipping the licence and offering the source |

Findings: Anthropic's setup page says Git for Windows is optional on Windows; without it Claude Code uses PowerShell as its shell tool. Claude Code needs Windows 10 1809 or newer, 64-bit, 4 GB RAM and internet. winget exists on Windows 10 1809 and newer but may be missing until a first sign-in, or blocked by policy; some installers show a permission prompt the person must accept. Cost at any number of people: zero per person, because each program downloads from its maker (bundling inside our installer would put the bandwidth on our own site: GitHub Pages limits NOT verified). Risks: download addresses and package names change; winget missing or blocked; a failed download needs a plain message and a manual link. Not verified: Node.js installer size and current address; the Claude Code version that made Git optional.

Sources: https://code.claude.com/docs/en/setup , https://gitforwindows.org/silent-or-unattended-installation , https://learn.microsoft.com/en-us/windows/package-manager/winget/ , https://silentinstallhq.com/node-js-silent-install-how-to-guide/

## How it is built (planned, not built)
- One published prerequisites list in this folder (JSON), read by the installer: add or change a program in ONE place and every computer draws from it. Third-party programs come from their makers' official sources, installed only when missing.
- The Helper's own files stay in `ComputerHealth\Watchers` and keep updating from the published manifest (that folder cannot be renamed or moved).
- The installer also creates the Amit folder setting (config.json).
- Rough size: one detect-and-install step in the Helper, a Get Started fix and a test on a clean Windows computer; a guess of one to two sessions.
