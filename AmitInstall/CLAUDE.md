# AmitInstall — Project Context

## SESSION LOCATION CHECK — Read First, Every Session

If a session starts in this folder, before anything else: stop and tell Ryan plainly —

"You're in AmitInstall, not the main Amit folder. Please close this and reopen VS Code at `C:\Users\user1\OneDrive\Documents - onedrive\Amit\` — that's where all development happens. Nothing has been built yet; this is just a heads-up before we start."

Do not proceed with any build request until Ryan confirms he wants to continue here anyway, or has switched folders. Read-only actions (reading files, answering questions) are fine either way. (A session started from the root by saying this project's name is already at the root: this warning does not apply.)

## Folder Confirmation
If you are reading this file, you are in: `C:\Users\user1\OneDrive\Documents - onedrive\Amit\AmitInstall\`
All AmitInstall files belong here. Development happens from the root Amit folder.

## What This Project Is
AmitInstall is the one place for everything about putting Amit on a person's computer and keeping it working: which programs Amit needs besides itself, how each is checked and installed, and the setup the coding connection needs. A person who signs up should reach a working AmitCoder without installing anything by hand or knowing what a config file is. Ryan, 2026-12-02: "whoever is using Amit Coder needs to have that as part of the install package."

## CURRENT SCOPE
- Planning stage (2026-12-02). The folder, notes and the first findings exist; nothing is built.
- The plan: one small published list of what Amit needs on a computer (each program's name, how to check it is installed, the minimum version, its official source and its silent-install switches), read by the installer, so a change is made in ONE place and every computer draws from it.
- Third-party programs (Claude Code command line, Node.js, and Git for Windows only if it proves necessary) come from their makers' official sources and are installed only when missing. They are NOT copied into this repo (they update themselves, and Git is GPLv2).
- The Helper's own files stay where they are (`ComputerHealth\Watchers`, delivered by the published manifest). That folder cannot be renamed or moved: the updater and installers read it. This project does not move them.
- An install page (planned), linked from the Living Testimony list, published at askamit.org/AmitInstall/.

## SESSION RECORD
Current state, to-dos and history live in this folder's Sessions files, not here. A new session reads Sessions_Start.md first (short). Read Sessions_ToDo.md only when asked about to-dos; read the Daily Sessions folder or the original Claude session only when asked; Sessions_Design.md (the research and the plan) only when working on that part. The root `Backups\AmitInstall` folder is for research only.

## Rules and procedures for this folder
- **Read the Helper release rules before touching the installer or the Helper:** `AmitHelper\HELPER_RELEASE_RULES.md`. Any change to the Helper or `install-Amit.exe` follows them and is checked by `AmitHelper\verify_helper_release.ps1`. The Helper is not Computer Health.
- **No hard-coded paths.** Ryan is moving the whole Amit folder system. Everything here finds its location from the root Amit folder or the person's own profile folders, never from a fixed OneDrive path.
- **Research before figures and procedures** (root CLAUDE.md): any cost, limit or install step involving an outside provider is researched from the provider's own pages first, and anything not verified is marked "not verified".
- **Never install on a person's computer without telling them what and why**, in plain words, first. Nothing silent that changes their computer.
- **Nothing private in this folder.** Its files are published: no keys, credentials, emails, computer names or personal details.

## Pursuit Attribution — Permanent
This project's canonical name, for any pursuit created from within it, is: **AmitInstall**

Any pursuit written to `hub_entries` from this project is stamped `program='AmitInstall'`, using this exact spelling every time, and the person is never asked which program a pursuit belongs to. If the name changes, that is one deliberate rename: update this line and every existing pursuit stamped with the old name.

## Connections
- AmitCoder (needs Claude Code, Node.js and the Amit folder setting here), AmitHelper (its installer and updater; follow its release rules), AmitFix (a health check that compares a computer with the list could live there), Living Testimony (links to this project through `living_testimony_apps.json`), Hub (sign-in and the Claude email link).
