# AmitFill - Sessions Start

## HOW TO READ
Read this file first; it is all a new session needs. Read Sessions_ToDo.md only when asked about to-dos. Read the Daily Sessions folder only when asked.

## DIRECTORY
- `Sessions_Start.md` - this file: current state.
- `Sessions_ToDo.md` - open items.
- `Sessions_Design.md` - design reference.
- `Daily Sessions\` - one text file per session (never pushed).

## CURRENT STATE
Freshly created 2026-12-04. Design stage only, nothing built, nothing pushed. No database tables.

Ryan's idea (2026-12-04): any form gets a button; the person shows Amit something with Show Amit (first example: a Google Maps card for 804 Main St, Smelterville, ID 83868, into the Add Job form in AmitBooks); Amit reads it and fills the fields; anything it does not understand opens Ask Amit with the original shown. Decided: the picture is never handed into the page (the page lists its fields, Amit returns values); the premium Claude-account connection is already built (Security tab, About Me page) and is used as is; the project name is AmitFill.

BUILT LOCALLY 2026-12-04 (NOT released, NOT pushed beyond the icon): `amit_fill.js` v1.01 (icon, Show Amit with origin tag `amit-fill`, send, fill, mark, Undo, original picture shown beside what Amit could not read); Helper routes `own-fill` and `own-fill-state` in `ComputerHealth\Watchers\amit_script_routes.ps1` v0.2 (same own-Claude gate as the button builder, no tools, values only); AmitBooks NEW.html v3.30 registers the three Add Job fields (job name, street address, ZIP). Tested with stand-ins only (fake Helper, fake form, stand-in Claude); a real capture on the real Helper with real Claude is NOT tested. Needs a Helper release (rules in AmitHelper\HELPER_RELEASE_RULES.md) before it works on any computer.

(Superseded) Next step: a working preview of the button and pop-up using the Add Job screen, then Ryan's yes, then the build. Open to check before building: how Show Amit's capture reaches Amit (read the Helper code first).

## LAST CLEAN-UP
None yet.
