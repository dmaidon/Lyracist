<!-- Edited on Dec 11, 2026 @ 08:25:00 -> Final Two opens contestant's choice first, then shows button to open last remaining case -->
# Deal or No Deal — Host Edition: Changelog

All notable changes to `DealOrNoDeal` are documented here. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
Suite-wide entries (shared code, other apps) live in the repository root `CHANGELOG.md`; DOND changes are mirrored there too.

## [1.0.3] - Unreleased

### 2026-12-11 — Two-Step Final Two Case Reveal

#### Changed

- **Final Two opens contestant's chosen case first, then unlocks leftover case reveal (`DealGameEngine.cs`, `GameHostViewModel.cs`, `AudienceDisplayViewModel.cs`, `GameHostView.xaml`)**: when only 2 cases remain, choosing **Keep** or **Swap** opens only the contestant's chosen case first (leaving the other case sealed and keeping the Audience `FinalResult` summary spoiler-free). Once the contestant's chosen case reveal animation and dollar-badge clear finish (`!IsCaseRevealSequenceActive`), **`💼 Open Last Remaining Case #<N> (See Leftover Prize)`** (or **`💼 Open Swapped-Away Case #<N> (See Leftover Prize)`**) appears on the Host Console (and the remaining sealed case tile becomes clickable) so the host can open the last remaining case for the crowd.

### 2026-12-08 — Required Contestant Name & Contestant Draw UI

#### Changed

- **Required Contestant Name before starting a new game (`GameHostViewModel.cs`, `GameHostView.xaml`)**: **`🚀 New Game`** stays disabled (with an amber border prompt on the Contestant Name box) until a non-blank Contestant Name is entered or sent from the Contestant Draw, and `StartNewGame()` / `LaunchWithPreset()` refuse to launch a game without a Contestant Name.

#### Fixed

- **Contestant Draw Phone Sign-In checkbox wrapping (`ContestantDrawView.xaml`)**: widened Column 2 (`360px`) and enabled text wrapping on **`📱 Allow Phone Sign-In (shows QR & steps on Pre-Game Screen)`** and **`🔓 Accepting New Phone Entries Right Now`** so neither label is truncated.

### 2026-12-07 — Rounding, recovery tools and reports

- Deal or No Deal AI data files are now named `<Venue>_MMMdyyyy.json`, with `-i` while the game is unfinished.
- **Added**: Banker offer rounding option (cents, $1, $5, $10), Replay Ring and Board/Auto buttons, Sound Check, and Banker Report.
- **Changed**: an early Banker call now resumes the same round after No Deal; AI data files no longer include contestant names or notes, and stay open during Proveout.
- **Fixed**: Wildcard offers survive Undo and recovery; Undo keeps the Proveout Boost setting; host banner updates when the badge clears; title screen case number matches the board.

### 2026-12-07 — Review fixes

#### Fixed

- **Proveout "What If?" offers keep the Dramatic Proveout Boost** when shown from the Host Console.
- **A finished game keeps its contestant name** when the next player's name is typed.
- **Skip Animation no longer silences the Banker** on a round-ending case.
- **Clicking an opened or personal case on a "What If?" screen no longer advances Proveout.**
- **`Consume-DealAiData.ps1`** checks the show PC first and no longer removes game files before they are saved.

### 2026-12-04 — Cases, Delayed Side-Badge Elimination, Briefcase / Barrel Option & Contestant Draw

#### Changed

- **Replaced `"Barrel"` / `"Barrels"` with `"Case"` / `"Cases"`** across all screens, built-in preset names (auto-migrating existing `dealornodeal.db` built-in preset names and default banner text on startup), Banker quips, Cheat Sheet export, History/CSV headers, Contestant Draw, and Help topics.
- **Delayed side dollar-badge elimination & pulsing spotlight (Auto `X` seconds or Manual by Host)**: opening a case highlights its dollar badge with a **pulsing crimson-and-gold spotlight and `▶` / `◀` (`✖`) markers (`IsPendingElimination`) on both the Host Console and Audience Display / Smart TV BrowserCast (`/board`)** until cleared — either **automatically after a configurable `0.5s`–`15.0s` delay (`BadgeAutoRemoveSeconds`, default `2.5s`) OR manually when the Host clicks `✖ Remove Dollar Badge` / clicks the pulsing dollar badge on the Host's Prize Board (`BadgeRemovalMode.ManualByHost`)** — holding briefly on the cleared board before transitioning to Banker Calling / Proveout / Final Result on round-ending cases.
- **Selectable Stage Case Visual Style (`Settings -> Stage Case Visual Style`)**: defaults to **`💼 Classic Metallic TV Briefcases`** (brushed silver-chrome cases with top carry handle, twin gold latches & gold Contestant Case) alongside **`🥃 Charred-Oak Barrel-Wood Briefcases`** (Irish-pub charred oak staves, blackened-iron bands, twin brass latches, briefcase silhouette, and top briefcase carry handles on Audience Display & Smart TV BrowserCast `/board`, with clean handle-free case tiles on the Host Console — and all barrel wording completely removed outside of Settings).

#### Added

- **Standalone Deal or No Deal User Manual (`Documentation/DealOrNoDeal_User_Manual.md`, `.docx`, `.pdf`)**: created dedicated standalone **Deal or No Deal — Host Edition** user manuals covering Quick Start, Contestant Draw & `/apply` QR portal, Opening Screen crossfade, Auto/Manual dollar-badge removal, Mulligan's Banker Algorithm, Proveout Mode & `🎭 Dramatic Proveout Boost`, DJ Soundboard & `Sounds/`, Prize Boards, Casting, Venue Branding, Crash Recovery, and `Data\AiData` telemetry.
- **Optional Dramatic Proveout Boost (`BankerEngine.cs`, `DealGameEngine.cs`, `SettingsView.xaml`, `MainViewModel.cs`, `AiTelemetryService.cs`)**: added **`🎭 Dramatic Proveout Boost`** in Settings (`DramaticProveoutOffers`, default ON, toggleable anytime). After a player accepts **DEAL**, boosts Proveout `"What If?"` offers by `+18%`–`+25%` (capped at `90%` of Expected Value) while prizes `>= 50%` of Top Prize remain unopened, leaving Proveout unboosted when big money is gone and never affecting real live offers.
- **Automatic Live AI Telemetry (`Data\AiData`) with 30-Day & Post-AI-Read Cleanup (`AiTelemetryService.cs`, `Globals.cs`, `GameHostViewModel.cs`, `SettingsView.xaml`, `Deploy/Consume-DealAiData.ps1`)**: automatically writes and updates `Data\AiData\game_<SessionId>.json` in the background as each game progresses (case rounds, EV, suggested vs. actual Banker offers, `% of EV` ratios, host overrides, Deal/No Deal/Proveout decisions, and payouts), auto-purging files older than 30 days and deleting completed `.json` files immediately once read by AI (`ReadAndConsumeForAi` / `Consume-DealAiData.ps1`). Added **`🤖 Open AI Data Folder`** in Settings.
- **Developer-Supplied Show Audio Suite, Looping BGM Control & Synthesized Fallbacks (`Assets/SOUNDS_README.md`, `.gitignore`, `DealSoundService.cs`, `GameHostViewModel.cs`, `AudienceDisplayViewModel.cs`, `GameHostView.xaml`, `SettingsView.xaml`)**: `.mp3`/`.wav` audio files are git-ignored and not distributed on GitHub — developers supply their own audio files in `Sounds/` (runtime) or `DealOrNoDeal/Assets/` (compile-time wildcard glob) for `opening_theme`, `choose_case` (played on Opening Screen release until personal case selection), looping `game_bgm` (auto-paused during Banker Calling / Offer / Blackout with live **`🎵 BGM`** toggles on the DJ Soundboard and in Settings), `open_case`, `banker_ring`, `deal_yes` + `accept_offer`, `no_deal`, and `groan`, falling back automatically to synthesized PCM tones when absent, plus an expanded 8-button DJ Soundboard (`🎯 Pick`, `📞 Ring`, `🥁 Roll`, `😬 Groan`, `🤝 Deal`, `🔥 No Deal`, `🎉 Win`, `⏹ Stop`).
- **Host-Held Opening Screen & Winner Photo Backdrop (`Assets/opening_*`, `AudienceWindow.xaml`, `AudienceWindow.xaml.cs`, `AudienceDisplayViewModel.cs`, `DealSoundService.cs`, `DealWebCastServer.cs`, `GameHostView.xaml`)**: clicking **`🚀 New Game`** plays the Slide 1 opening animation + theme music (golden studio light-wall zoom, bouncing `DEAL OR NO DEAL` banner, Contestant & Top Prize pill, and `🎙️ HOSTED BY ...` pill) and **holds it on screen until released by the Host** (`▶ Release Opening Screen`, smoothly crossfading both the Opening Screen overlay and opening theme audio onto the live Game Board). At game end, clicking **`📸 Show Winner Photo Backdrop`** (or the **`📸 Photo`** TV Scene button) displays the stage light-wall + `DEAL OR NO DEAL` banner with the **Winner's Name**, **Amount Won**, and **Host Name** for photo sessions across Audience Monitors and Smart TV BrowserCast (`/board`).
- **Mulligan's Banker Algorithm & Universal Minimum-Case Floor (`BankerEngine.cs`, `GameEnums.cs`, `DealGameEngine.cs`, `GameHostViewModel.cs`, `SettingsView.xaml`)**: 9-round EV generosity & momentum curve calibrated directly against **2,174 live offers** sampled from `Deal Or No Deal - Mulligans.pptm` (`15.4%` → `17.7%` → `26.5%` → `35.2%` → `48.1%` → `60.0%..67.5%` of EV), permanently locked to `Mulligan's Game - 26 cases ($1 - $1000)` (`IsMulliganAlgorithmLocked`), plus a strict `>= MinRemainingAmount` floor across all AI calculations, `-10%` nudges, manual custom offers, and Proveout offers so the Banker never offers less than the lowest remaining case on the board.
- **Previous Banker Offers on Audience Screens (`AudienceWindow.xaml`, `AudienceDisplayViewModel.cs`, `DealWebCastServer.cs`)**: chronological `RD 1`, `RD 2`, ... offer strip displayed on the Live Game Board, Banker Calling, Banker Offer, Proveout Offer, and Final Result screens across Audience Monitors and Smart TV BrowserCast (`/board`).
- **Venue Branding (`Settings -> Venue Branding`)**: master `Enable Venue Branding` toggle, custom **Venue Logo** image picker (rendered on Welcome Screen, Live Game Board, Winner Screen, Smart TV BrowserCast `/board`, and Mobile `/apply` portal), **Venue Tagline / Sponsor Line**, and **Venue Brand Accent Color** (*Classic Gold, Irish / Pub Emerald, Electric Blue, Crimson Jackpot, Neon Lounge Purple*). Removed text badges from the Welcome Screen barrels.
- **`"Mulligan's Game - 26 cases ($1 - $1000)"` built-in board** (`1, 3, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 60, 70, 80, 90, 100, 125, 150, 175, 200, 300, 400, 500, 750, 1000`), auto-seeded/migrated into existing SQLite databases on startup, plus **`$00.00` dollar-and-cent Banker offers** (`BankerEngine.RoundForShow` + `CurrencyFormatter.FormatOffer`).
- **Contestant Draw & Phone QR Sign-Ups (`🎟️ Contestants` + `/apply`)**: manual/bulk applicant entry, **`🧪 Add 25 Test Names`** button, mobile QR sign-up portal (auto-displayed with 1-2-3 login steps on the Pre-Game Announcement screen when Phone Sign-In is active), randomized **5–10s "Computer Thinking"** Audience light show, and 1-click Send Winner to Game.
- **`$1,000` Venue Jackpot built-in board** (`$0.01` – `$1,000` across 26 cases), auto-seeded into existing SQLite databases on startup.

### 2026-12-02 — Power-failure recovery

#### Added

- **Crash / power-failure auto-recovery (`GameRecoveryService.cs`, `GameHostViewModel.cs`, `App.xaml.cs`)**: every state change (including Undo, name/notes edits and TV scene changes) writes `Data\dealornodeal_recovery.json` atomically (temp file → flush to disk → rename). On the next launch an unfinished game triggers a restore prompt showing contestant, board, round, barrels left and last-saved time. **Yes** restores the exact board, offers, event log and TV scene; **No** saves the game to History & Saves and starts fresh. The checkpoint clears when a game finishes.
- **Barrel opening backdrop dimming** setting (`RevealBackdropOpacity`, default 55%) so the remaining dollar amounts show behind the barrel during a reveal.

#### Changed

- Checkpoints are written on a background thread (latest-wins), so clicks are never delayed by a disk flush; the last write is awaited on exit.
- Saving a game whose History row was deleted now stores it as a new record instead of silently saving nothing.
- Undo history and the Wildcard roll are not part of a checkpoint, so Undo is empty after a restore.

### 2026-12-02 — Review pass: bugs, slowdowns, polish

#### Fixed

- **Banker crash on close-valued prizes (`BankerEngine.cs`)**: the offer clamp threw when the lowest remaining prizes were within 2% of each other (e.g. $99 and $100), leaving the round half-advanced.
- **Smart TV / BrowserCast race (`DealDisplayManager.cs`)**: the broadcast payload is now built on the UI thread instead of a background thread, removing intermittent "collection modified" errors and torn boards.
- **BrowserCast board stutter (`DealWebCastServer.cs`)**: the page redraws only when the game state actually changes, so pulse animations no longer restart every poll. Remaining "Case" wording changed to "Barrel".
- **Stale state after Undo / Load (`DealGameEngine.cs`, `GameRecords.cs`)**: the last-revealed barrel is now stored in snapshots, so the banker's "top prize is gone" line and the just-revealed highlight are correct after Undo or loading a save.
- **Undone finished game stayed "completed" (`GameHostViewModel.cs`)**: Undo now updates the saved record.
- **Duplicate save at game end**: `RejectDeal` no longer saves twice when it ends the game.
- **Esc closed the live audience window (`AudienceWindow.xaml.cs`)**: Esc now only leaves fullscreen.
- **Error pop-ups mid-show (`App.xaml.cs`)**: unexpected errors go to the status bar (logged), with at most one dialog per 10 seconds. CSV export now catches write failures.
- **Wildcard banker flicker**: the Wildcard multiplier is rolled once per opened barrel, so the host's suggested-offer preview matches the real offer.
- **Volume slider not remembered**: volume is now saved to settings (debounced).

#### Changed

- **Confirmations** before starting a new game or loading a save over an unsaved live game, and before deleting a prize board or saved game.
- **Sound (`DealSoundService.cs`)**: each effect is synthesized once and cached as a temp WAV, and plays through `MediaPlayer` so effects overlap instead of cutting each other off. Effects may start a few milliseconds later than before.
- **Performance**:
  - Undo history capped at 50 steps.
  - History list queries no longer load each game's snapshot (read on demand), and History reloads only when its tab opens.
  - Prize slots and barrels update in place instead of being rebuilt on every state change; host collections re-copy only when they actually change.
  - The hidden capture window closes when the web cast stops.

### 2026-12-01 — Bourbon Barrel theme, animated reveals, Proveout offers

#### Added

- **Bourbon Barrel visual theme** across the Audience Display, Host Console, BrowserCast board, reveal overlay and app icon (`Assets/dond.ico`, `dond_128.png`); all UI text, preset names, banker quips, CSV headers and event logs say Barrel / Barrels. Built-in preset names in existing `dealornodeal.db` files migrate non-destructively.
- **Animated barrel opening (~4.1 s, 60 fps)** on every Audience Display monitor and the BrowserCast board: barrel zooms to center, clasps pop with latch/whoosh SFX, lid swings open, dollar placard rises, crowd-reaction banner holds ~2.4 s, then fades back. Host Console gets a **⏭ Skip Animation** button; next click, Undo, New Game or Blackout cancel it cleanly.
- **Proveout "What If?" offers**: after a Deal, Proveout follows the round schedule and shows *"If you had said 'No Deal', then your offer would have been $XXX"* (no banker phone call), compares it to the accepted Deal, logs `WHAT IF` entries, and adds **💰 Show 'What If?' Offer** and **▶ Continue Proveout** controls.
- **Contestant name capitalization** via shared `NameFormatting` (keeps `McLamb`, `DeaR`, `O'Neal`) on the host console, TV, results, BrowserCast and history.

#### Fixed

- **Instant 1-click opening is the default**; **🎭 2-Step Suspense** is opt-in. In 2-Step mode a second click on the spotlighted barrel reveals it, clicking another barrel moves the spotlight, and turning the mode off reveals any staged barrel.
- **Banker Calling screen** shows the last opened barrel's amount.
- **Blackout and scene buttons are true toggles** (clicking an active override restores the previous screen; active scene is highlighted).

### 2026-11-30 — Initial build

#### Added

- **Standalone WPF + WPF-UI (FluentUI) Deal or No Deal host app** matching the Lyracist dark venue theme, with single-instance guard and centralized logging.
- **SQLite persistence (`Data/dealornodeal.db`)**: prize board presets (amounts, currency, custom labels, 6–26 barrels, round schedules, default board), in-progress saves, completed-game history and stats, CSV export, DJ/venue settings.
- **DJ command console**: Host Peek, Suspense reveal, unlimited Undo, Banker AI (Stingy / Classic / Generous / Wildcard) with live EV math and offer/message overrides, anytime Banker calls, TV scene switcher, Final Two keep-or-swap, Proveout mode, packing cheat sheet, pre-start swap, synthesized SFX soundboard.
- **Multi-monitor and wireless casting**: multiple local monitors with per-monitor DPI, Monitor ID overlays, Miracast launcher, Chromecast discovery and casting, Smart TV / tablet BrowserCast server (default port 8088: `/board`, `/mjpeg`, QR code).
