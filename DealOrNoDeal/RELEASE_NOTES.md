# Deal or No Deal — Host Edition: Release Notes

## Version 1.0.0

A live game-show hosting console for DJs, KJs and venue hosts: run a full Deal or No Deal night from your laptop and put the board on any TV, projector or phone.

### Highlights

- **Bourbon Barrel theme.** Charred-oak barrels instead of briefcases, with a ~4-second animated opening for every barrel on the TV and the Smart TV browser board. A Skip Animation button is always on hand.
- **Total host control.** Edit the Banker's offer and message, ring the Banker any time, Undo any mistake (up to 50 steps), peek at hidden amounts, switch the TV scene, and black out the screen with one click.
- **Four Banker personalities** (Stingy, Classic, Generous, Wildcard) with live expected-value math. Wildcard now previews the same offer you actually present.
- **Proveout mode.** After a Deal, open the rest of the barrels and show "If you had said No Deal, your offer would have been…".
- **Your own prize boards.** Dollar amounts, bar-tab prizes with custom labels, 6–26 barrels, saved in the Prize Boards tab. Four built-in boards (TV show, Bar & Pub, Quick Pub Blitz, High-Roller).
- **Saves and history.** Auto-save, resume any game, stats, and CSV export.
- **Casting.** Multiple monitors, Chromecast, Miracast, or any browser via the built-in web board and QR code (default port 8088).

### New in this release

- **Power-failure recovery.** Every move is checkpointed to disk. If the laptop loses power or the app crashes, the next launch offers to restore the game exactly where you left off (choosing No saves it to History instead). Undo history doesn't carry over a restore.
- **Barrel backdrop dimming** slider in Settings, so the remaining dollar amounts stay visible behind the opening barrel.
- Safer live-show behavior: Esc no longer closes the TV window, error pop-ups can't stack up, and starting a new game or deleting a board or save asks you first.
- Sound effects now overlap properly, and your volume setting is remembered.
- Faster: the board updates in place instead of rebuilding on every click, and History opens quickly even with many saved games.

### Fixed

- Banker offer could crash the round when the last prizes were nearly equal in value.
- Smart TV board could glitch or show a half-updated board, and its animations stuttered.
- Undo or loading a save could show the wrong "last opened" barrel and banker message.
- Undoing a finished game left it marked as completed in History.

### Known notes

- Sound effects may start a few milliseconds later than in the pre-release builds.
- Windows may ask to allow the web cast port through the firewall the first time you start the Smart TV board. Anyone on your network can view the board while it is running.
- Not yet run through a full multi-TV live show test; casting to several screens at once is heavier on the laptop.
