# AmitInstall - Sessions Start (read this file first)

## HOW TO READ
Read this file first; it is all you need to begin. Read Sessions_ToDo.md only when asked about to-dos. Read the Daily Sessions folder (or the original Claude session) only when asked about history. Sessions_Design.md only when working on the plan or the build.

## DIRECTORY
- Sessions_Start.md: this file.
- Sessions_ToDo.md: open items.
- Sessions_Design.md: the research on what Amit needs on a computer (with sources), and the plan.
- Daily Sessions\: one text file per session (never pushed).

## CURRENT STATE
Created 2026-12-02 (Ryan). Planning only: the folder, notes and findings. Nothing built, nothing linked, nothing pushed. Registered in root Sessions_Start.md and the planned list of living_testimony_apps.json (the Living Testimony page rebuilds locally from that list; not pushed). NOT yet in the root CLAUDE.md path table: that file needs Ryan's authorization, so the exact line was proposed to him and is waiting.

## RESUME (2026-12-02, how this started)
- Where it came from: making AmitCoder work for a second person (Robin) on a second computer. Found, in order: (1) the coding connection was owner-only in three places (page, connection file, Helper connect check); all three removed and released (AmitCoder v7.27, amit_coder_link v0.11, Helper 2.71, installer 5.78, commit 0162404; reasons and how to restore are written beside each switch); (2) on the second computer the page then showed "coding not ready"; its Helper reported that `%LOCALAPPDATA%\AmitComputerHealth\AmitCoder\config.json` (the Amit folder setting) does not exist there. Claude Code (an older 2.1.158, signed in), Node.js and the sign-in passed. A person cannot be expected to create that file by hand: the installer must.
- Ryan's decision: whoever uses AmitCoder must get Claude Code, Node.js, and Git (if needed) as part of the install, so all of it is made part of this project.
- Open question: is Git for Windows needed at all? Anthropic's current setup page says Git is optional on Windows (Claude Code falls back to PowerShell). The second computer's Claude Code is old (2.1.158) and gave a "requires Git for Windows" error. Git was installed there and the connection still said "not ready", but the missing config.json explains that on its own. Not verified: when Anthropic made Git optional.
- Not yet checked on the second computer: whether any Amit folder (a folder with CLAUDE.md) exists there at all.
