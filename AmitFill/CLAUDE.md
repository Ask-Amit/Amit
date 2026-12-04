# AmitFill — Project Context

## SESSION LOCATION CHECK — Read First, Every Session

If a session starts in this folder, before anything else: stop and tell Ryan plainly —

"You're in AmitFill, not the main Amit folder. Please close this and reopen VS Code at `C:\Users\user1\OneDrive\Documents - onedrive\Amit\` — that's where all development happens. Nothing has been built yet; this is just a heads-up before we start."

Do not proceed with any build request until Ryan confirms he wants to continue here anyway, or has switched folders. Read-only actions (reading files, answering questions) are fine either way. (A session started from the root by saying this project's name is already at the root: this warning does not apply.)

## Folder Confirmation
If you are reading this file, you are in: `C:\Users\user1\OneDrive\Documents - onedrive\Amit\AmitFill\`
All AmitFill files belong here. Development happens from the root Amit folder.

## What This Project Is
AmitFill is one shared feature that any form anywhere in Amit can use: the person shows Amit something (a Show Amit capture such as a Google Maps card, or pasted text) and Amit fills in the form's fields from it. It is for anyone who enters data by hand from something they are looking at. It is a global module, never a feature of one form.

## CURRENT SCOPE
Design stage only. Nothing is built. First example form: the Add Job screen in AmitBooks (`AmitBooks\NEW.html`: client, job name, street address, city/state, zip, status).

## How it works (Ryan's design, 2026-12-04)
1. A form gets one small button. Pressing it starts Show Amit as it already works.
2. The picture is NEVER handed into the page. The page gives Amit the list of its fields (names, labels, hints). Amit reads what was shown and sends back only values, field by field. The page fills them in and marks them so the person can check or undo them.
3. Anything Amit does not understand is left empty. The Ask Amit pop-up opens, shows the original beside the form, and says what Amit filled and what it could not tell.
4. Sensitive fields (PIN-encrypted ones, SSNs) are never auto-filled. Names, numbers and amounts are confirmed before filling.
5. It runs on the person's own connected Claude account (Security tab, About Me page). That connection is built and working (root CLAUDE.md, PREMIUM FEATURES): use it as is; do not rebuild or re-research it.

## SESSION RECORD
Current state, to-dos and history live in this folder's Sessions files, not here. A new session reads Sessions_Start.md first (short). Read Sessions_ToDo.md only when asked about to-dos; read the Daily Sessions folder or the original Claude session only when asked; Sessions_Design.md only when working on how it is built.

## Rules and procedures for this folder
- Before any look-and-feel work, make a working preview first (Visual Preview Standard in the root CLAUDE.md).
- One shared module: a new form needs about one line of setup, never custom fill code.

## Pursuit Attribution — Permanent
This project's canonical name, for any pursuit created from within it, is: **AmitFill**

Any pursuit written to `hub_entries` from this project is stamped `program='AmitFill'`, using this exact spelling every time, and the person is never asked which program a pursuit belongs to. If the name changes, that is one deliberate rename: update this line and every existing pursuit stamped with the old name.

## Connections
- Show Amit capture and the Helper: how the capture reaches Amit (not yet checked; read the Helper code before promising anything).
- Ask Amit: the pop-up for what Amit cannot understand (see AskAmit\ and Amit_Ask_Live.js).
- Claude account connection: root CLAUDE.md, PREMIUM FEATURES.
- AmitBooks: first example form (Add Job).
