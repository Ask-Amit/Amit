# Watchman — Project Context

## SESSION LOCATION CHECK — Read First, Every Session

If a session starts in this folder, before anything else: stop and tell Ryan plainly —

"You're in Watchman, not the main Amit folder. Please close this and reopen VS Code at `C:\Amit\` — that's where all development happens. Nothing has been built yet; this is just a heads-up before we start."

Do not proceed with any build request until Ryan confirms he wants to continue here anyway, or has switched folders. Read-only actions (reading files, answering questions) are fine either way. (A session started from the root by saying this project's name is already at the root: this warning does not apply.)

## Folder Confirmation
If you are reading this file, you are in: `C:\Amit\Watchman\`
All Watchman files belong here. Development happens from the root Amit folder.

## What This Project Is
Watchman is an accountability partner inside Amit: with the person's knowledge it notices visits to harmful places on their computer and helps them talk about it, with a partner they choose, with a parent, or with Amit only. The name comes from the watchman of Ezekiel 33, who warns because he cares what happens to people.

## CURRENT SCOPE
Design and brainstorming only. Nothing is built. Windows first; phones later.

## SESSION RECORD
Current state, to-dos and history live in this folder's Sessions files, not here. A new session reads Sessions_Start.md first (short). Read Sessions_ToDo.md only when asked about to-dos; read the Daily Sessions folder or the original Claude session only when asked; Sessions_Design.md (tables first, then how it is built) only when working with the database or on that part of the build. The root `Backups\Watchman` folder is for research only.

## Rules and procedures for this folder
- The person being watched always knows it is on. No hidden monitoring.
- A partner gets the category and time, never screenshots or page contents.
- Danger to self or others is answered at once, written ahead of time, free, and never counted against a message limit.
- A flag starts a conversation, not a verdict. No shaming.
- Watchman is its own program. It may ship with the Helper and use the shared local bridge, but its logic never goes into the Helper.
- Watchman records are never stored under the Amit account, which is publicly readable.

## Database tables
None yet. When there are, they use the prefix `Wat_` and are recorded in Sessions_Design.md (section 'Tables'). Connection details: see the root CLAUDE.md and Database\CLAUDE.md.

## Pursuit Attribution — Permanent
This project's canonical name, for any pursuit created from within it, is: **Watchman**

Any pursuit written to `hub_entries` from this project is stamped `program='Watchman'`, using this exact spelling every time, and the person is never asked which program a pursuit belongs to. If the name changes, that is one deliberate rename: update this line and every existing pursuit stamped with the old name.

## Connections
- Hub: the private accountability page and the About Me family member logins.
- AmitChat: messages between partners.
- AmitHelper: Amit Keyboard secure code, installer and local bridge.
- AskAmit: talking with Amit as the partner.
- ComputerHealth: has its own "Watch" switch for crashes; unrelated.
