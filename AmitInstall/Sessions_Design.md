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

## THE REQUIRED ORDER ON A NEW COMPUTER (learned the hard way on the second computer, 2026-12-02; the installer must follow it and check each step before the next)
1. **The person's Amit account** (Hub sign-in). If their Claude account uses a different email than their Hub login, link that Claude email in the Hub (About Me, Security, Claude emails; one Claude email can be linked to only one Hub login).
2. **The Helper** (`install-Amit.exe`, then it updates itself). Coding needs Helper 2.71 or newer (the owner-only gate was removed in 2.71).
3. **Claude Code, the command-line program, at a minimum version**, from Anthropic's own installer (`irm https://claude.ai/install.ps1 | iex`, no administrator rights), signed in with the person's own paid Claude account (`claude auth status`). 2.1.158 is too old (rejects `--permission-mode manual`, does not know `--permission-prompts` or `--permission-prompt-tool`); 2.1.266 works; the exact minimum is NOT yet known. Install it BEFORE the first connect: a running coding engine keeps the Claude Code path it was started with, so any later install or update needs the engine restarted (to-do 11).
4. **Node.js** (the coding engine needs it for now).
5. **Git for Windows: only if it proves necessary.** Not verified. Anthropic's setup page says it is optional; the older 2.1.158 demanded it. If the Helper was already running when Git was installed, it may not see it until restarted (not verified).
6. **The Amit folder and its setting.** A folder with a CLAUDE.md directly inside it must exist, and `%LOCALAPPDATA%\AmitComputerHealth\AmitCoder\config.json` must contain {"amitFolder": "<full path>"} (plain UTF-8, no byte-order mark, backslashes doubled). Without it the Helper reports "coding not ready" and nothing else is checked. No person can be expected to create this by hand, so the installer creates it.
7. **Only then open AmitCoder** and connect. After a failed check the page waits 2 minutes before asking again: reload (F5) after fixing something.
8. **Verify the end, not just each step:** the line under the version number reads "On this computer: <name>" with no "coding not ready", and one real test message gets an answer.

**CLAUDE'S OWN LOCATIONS STAY OUTSIDE C:\Amit (Ryan, 2026-12-02, with the plan to move everything to C:\Amit; these must be logged in the layout map as "outside C:\Amit, set by Anthropic"):** Claude Code decides them, not Amit. Seen on the second computer: the program `%USERPROFILE%\.local\bin\claude.exe`; the sign-in and settings folder `%USERPROFILE%\.claude` (the sign-in is the single file `.credentials.json`; no Windows Credential Manager entry); saved sessions `%USERPROFILE%\.claude\projects` (also keyed by folder path, so moving a project folder to C:\Amit has to carry them). RULES: (1) the sign-out / sign-in button never types a path: it runs Claude Code's own `auth logout` and `auth login`, so it always acts on the right file wherever Claude put it; (2) the Helper finds the program through its lookup order (As-ClaudeExe), and `claude auth status` itself reports `configDirectory` and `projectsDirectory`, so those are read from it, never hard-coded; (3) the button does not change when the Amit folder moves: only `config.json` (the Amit folder setting) and the Helper's own files do. Whether Claude Code can be told to keep its folder elsewhere is NOT verified and is not planned.

**Where things go** (so removal can be complete, see AmitFix): the Helper's program files in `%LOCALAPPDATA%\AmitComputerHealth\Watchers\`; the coding state and `config.json` in `%LOCALAPPDATA%\AmitComputerHealth\AmitCoder\`; Claude Code (Anthropic's installer) at `%USERPROFILE%\.local\bin\claude.exe` (older npm copies live in `%APPDATA%\npm\`); Node.js in `%ProgramFiles%\nodejs\`; Git in `%ProgramFiles%\Git\`; the person's Amit folder wherever it is created. Every one of these is recorded in the install ledger (below), with whether it was already there before Amit.

## The test computer and the install ledger (decided 2026-12-02, Ryan; nothing built, the test is not scheduled)
- **The test computer:** a new, blank Lenovo. Tested like a real subscriber: nothing installed, the installer downloaded from the site, all else comes from it. A person may reset it and repeat several times.
- **The install ledger (planned):** a local file on the computer (not published, not in this folder) that records, for every step: what was installed, its version, its source, the path it went to, the time, how it was installed, how to remove it, AND whether it was already on the computer before Amit (so removal takes out ONLY what Amit installed and never a person's own copy of Git, Node.js or Claude Code). It also records everything Amit creates: files, the config file, startup entries, shortcuts, scheduled tasks, protocol handlers.
- **The baseline:** before the first install, a read-only snapshot of the blank computer (programs, startup items, scheduled tasks, folders). Kept local, never pushed (it is specific to that computer).
- **The pass test:** after a full removal the computer must match the baseline with nothing left over. Each cycle gets a dated result file, kept local.
- **An independent check:** Computer Health's install snapshot (install_snapshot_watcher.ps1) compares before and after, so anything Amit installed but did not write in the ledger shows up. Used only as a test tool, never inside the Helper (the Helper stays small).
- **Faster resets:** a restore point or system image of the blank computer gives a one-step reset between runs; the ledger-driven removal is tested separately. Best method on this model NOT checked.
- **AmitFix:** removal and the "What's On My Computer" table live in AmitFix (`Amit_Fix.ps1`, `Remove-Amit.exe`). Rule there: whenever the installer adds anything, update the remover, the table and the handout in the same pass. This test is the first real run of the remover on a second computer.
- **Privacy:** the ledger and the baseline stay on the test computer or in a local-only folder; the published AmitInstall folder holds only the format and the rules.

## How it is built (planned, not built)
- One published prerequisites list in this folder (JSON), read by the installer: add or change a program in ONE place and every computer draws from it. Third-party programs come from their makers' official sources, installed only when missing.
- The Helper's own files stay in `ComputerHealth\Watchers` and keep updating from the published manifest (that folder cannot be renamed or moved).
- The installer also creates the Amit folder setting (config.json).
- Rough size: one detect-and-install step in the Helper, a Get Started fix and a test on a clean Windows computer; a guess of one to two sessions.
