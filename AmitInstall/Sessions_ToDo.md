# AmitInstall - To-Do (open items; read only when asked)

1. The installer creates `%LOCALAPPDATA%\AmitComputerHealth\AmitCoder\config.json` with the Amit folder, finding or creating the folder (one that holds CLAUDE.md), so nobody makes it by hand.
2. Check on the second computer whether any Amit folder exists (read-only) before creating the file there for now.
3. Test whether updating Claude Code on the second computer (Anthropic's own install line) removes the need for Git; record the answer, including which version made Git optional.
4. Build the "install what is missing" step: Claude Code (command line, from Anthropic), Node.js (silent installer), and Git only if item 3 says it is needed; plain-language prompts; a manual-link fallback when a download or winget fails.
5. Write the prerequisites list (one published file the installer reads): name, check, minimum version, official source, silent switches.
6. Fix AmitCoder's Get Started checklist: it names Claude Code but not Git, Node.js or the Amit folder.
7. The install page at askamit.org/AmitInstall/, linked from the Living Testimony list (the planned entry becomes a real one when it exists).
8. Look up what is still not verified: Node.js installer size and current download address, GitHub Pages limits if anything big were ever published there, winget on locked-down computers.
