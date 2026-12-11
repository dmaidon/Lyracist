<!-- Edited on Dec 11, 2026 @ 08:25:00 -> Document two-step Final Two reveal (open contestant's choice first, then open last remaining case) -->
# Deal or No Deal — Host Edition: User Manual

**Version:** 1.0.3  
**Author:** Dennis N. Maidon — PAROLE Software  
**Platform:** Windows 10 / Windows 11 (`win-x64`, self-contained)

---

## 1. Overview & 60-Second Quick Start

**Deal or No Deal — Host Edition** (`DealOrNoDeal.exe`) is a standalone, broadcast-grade live game-show hosting console designed for DJs, KJs, pubs, bars, and live event hosts. It replaces brittle PowerPoint decks with full real-time show control, SQLite persistence, multi-monitor & Smart TV casting, smartphone contestant sign-ups, and an intelligent Banker AI.

### Quick Start Checklist
1. **Project the Audience Screen**: Click **`📺 Audience Screen`** in the top bar (or open **`📺 Monitors & Casting`**) to send the `16:9` Audience Display to any secondary monitor, projector, Chromecast, Miracast display, or Smart TV browser (`/board`).
2. **Draw or Enter Your Contestant**:
   - Open **`🎟️ Contestants`** to type names manually, paste a list, or start the **Phone Sign-Up Server** (`http://<ip>:8088/apply`) so guests scan a QR code on venue Wi-Fi.
   - Click **`🎲 SHUFFLE & DRAW WINNER`** for the 5–10 second "Computer Thinking" Audience light show, then click **`🚀 Send Winner to Game & Open Host Console`**.
3. **Start the Show**:
   - Choose your Prize Board preset (e.g., *Mulligan's Game - 26 cases ($1 - $1000)*, *Classic 26-Case TV ($0.01 - $1M)*, *Venue Jackpot ($0.01 - $1,000)*, or *Bar & Pub Night ($0.01 - $100)*).
   - Enter or confirm the Contestant's Name (**required** before **`🚀 New Game`** becomes active) and click **`🚀 New Game`**.
   - Audience Monitors and Smart TVs launch the **Opening Screen Animation** with theme music and hold it on screen until you click **`▶ Release Opening Screen (Show Board)`** (which smoothly crossfades the screen and theme music onto the live Game Board and plays the *Pick Your Case* cue).
4. **Play Through the Rounds**:
   - Have the contestant pick their **Personal Case** (highlighted in gold).
   - Click cases to open each round. Each opened case zooms onto center stage, reveals its amount, returns to the Game Board with its side dollar badge pulsing in crimson & gold, and clears either automatically after `X` seconds or manually when you click **`✖ Remove Dollar Badge`** (or click the pulsing badge itself).
   - At the end of each round, the Banker phone rings. Review, nudge, or override the suggested offer, click **`💰 SHOW OFFER ON SCREEN`**, and click **`✅ DEAL!`** or **`❌ NO DEAL!`**.
5. **Post-Game Photo Session**:
   - Click **`📸 Show Winner Photo Backdrop`** (or **`📸 Photo`** on the TV Scene switcher) to display the golden studio light-wall, **DEAL OR NO DEAL** banner, Winner's Name, Amount Won, and Host Name for photos.

---

## 2. Contestant Draw & Smartphone QR Sign-Up Portal (`🎟️ Contestants`)

- **Adding Applicants**: Add names one-by-one (press Enter), click **`📋 Bulk`** to paste a comma/line-separated list, or click **`🧪 Add 25 Test Names`** to populate test entries. Duplicate names are filtered automatically.
- **Phone Sign-Up Server (`/apply`)**: Click **`📡 Start Phone Sign-Up Server`** (default port `8088`). When **`📱 Allow Phone Sign-In`** is enabled in Settings, Audience Monitors and Smart TVs automatically display the Pre-Game Announcement Screen with a scannable **QR Code**, direct URL, **1-2-3 phone login steps**, and a live entered-player counter.
- **Accepting / Locking Entries**: Uncheck **`🔓 Accepting New Phone Entries Right Now`** anytime to close entries right before drawing.
- **Animated Winner Draw**: **`🎲 SHUFFLE & DRAW WINNER`** runs a 5–10 second Audience light show with chasing marquee bulbs, tumbling stage props, a 3-slot rolling name drum, 8-channel analyzer bars, and live RNG telemetry before locking onto a cryptographically random winner.
- **Redraw / Send to Stage**: Click **`🚀 Send Winner to Game & Open Host Console`** (marks the winner as drawn so future rounds draw from remaining players) or **`🔄 No-Show — Draw Again`**.

---

## 3. Running a Live Game (`🎮 Game Host`)

### Case Selection, Opening Animation & Suspense Mode
- **1-Click Opening (Default)**: Clicking any unopened board case immediately plays the ~4.1-second 3D opening animation with rising dollar placard, backdrop dimming (`0%`–`95%`), and crowd reaction SFX.
- **2-Step Suspense Mode (`🎭 2-Step Suspense`)**: When checked, the first click spotlights **`OPENING CASE #...`** on Audience screens with a drumroll; clicking the case again (or clicking **`💥 REVEAL CASE`**) opens it.
- **Host Peek (`👁️ Host Peek`)**: Secretly displays every unopened case's dollar value on the Host Console only — never shown on Audience Monitors or Smart TVs.
- **Undo (`↩ Undo`)**: Multi-step undo stack rolls back accidental case clicks, swaps, or Banker decisions cleanly.
- **Physical Case Support**: Click **`📄 Cheat Sheet`** to copy the shuffled `Case # → Dollar Value` list, or use the pre-start **Manual Swap** boxes to match pre-stuffed physical cases.

### Side Dollar-Badge Highlight & Removal (Auto `X` Seconds vs. Manual)
- When a case finishes opening and returns to the live Game Board, its corresponding dollar amount on the Prize Board lights up in a **pulsing crimson-and-gold spotlight with `▶` / `◀` target markers** on both the Host Console and Audience Display / BrowserCast.
- Configure removal behavior in **Settings -> Opened Dollar-Badge Removal on Prize Board**:
  - **`⏱️ Automatic — Remove badge after X seconds`** *(Default `2.5 sec`, adjustable `0.5s`–`15.0s`)*: Keeps the badge spotlighted for `X` seconds so the crowd spots it on the ladder, then clears it automatically (you can also click it early to clear immediately).
  - **`🖱️ Manual by Host`**: Holds the badge lit indefinitely until you click **`✖ Remove Dollar Badge`** on the top action banner or click the pulsing dollar badge directly on your Prize Board.

### Banker AI, Offers, Minimum-Case Floor & Previous Offers Strip
- **Cents Precision (`$00.00`)**: Banker offers calculate and display to exact dollars and cents (e.g., `$147.83`).
- **Universal Minimum-Case Floor**: The Banker can **never** offer less than the lowest unopened case remaining on the board — enforced across all AI personalities, `-10%` host nudges, manual custom offers, and Proveout `"What If?"` offers.
- **Mulligan's Game (`Mulligan's Game - 26 cases ($1 - $1000)`)**: Automatically and exclusively locked to the calibrated **Mulligan 9-Round Banker Algorithm** (derived from 2,174 live offers across Mulligan's show deck). Other boards use your selected personality (*Stingy*, *Classic TV*, *Generous*, or *Wildcard*).
- **Host Offer Controls**: Use **`-10%`**, **`+10%`**, **`= EV`**, or type any custom dollar amount and Banker message before clicking **`💰 SHOW OFFER ON SCREEN`**, or trigger **`📞 Call Banker Now`** anytime mid-round.
- **Previous Banker Offers Strip**: Audience Monitors and Smart TV BrowserCast (`/board`) automatically display a chronological strip (`RD 1`, `RD 2`, ...) across the Live Game Board, Banker Calling, Offer, Proveout, and Final Result screens (gold trim for highest offer, emerald for `DEAL`, purple for `WHAT IF`).

### Final Two, Proveout Mode & `🎭 Dramatic Proveout Boost`
- **Final Two Keep-or-Swap & Two-Step Leftover Reveal**: When 2 cases remain (if enabled in Settings), the contestant chooses whether to **Keep** their personal case or **Swap** with the last remaining board case. Choosing Keep or Swap opens **only the contestant's chosen case** first (locking in their payout while keeping the other case sealed and spoiler-free on Audience screens). Once the contestant's case reveal finishes, **`💼 Open Last Remaining Case #<N> (See Leftover Prize)`** (or **`💼 Open Swapped-Away Case #<N> (See Leftover Prize)`**) appears on the Host Console (and the remaining sealed case tile can also be clicked directly) so you can open the last remaining case and show everyone the prize left over.
- **Proveout (`"What If?"`) Mode**: After a contestant accepts **`✅ DEAL!`**, click **`🎬 Start Proveout Mode (What If?)`** to keep opening remaining cases and show *"If you had said No Deal, your offer would have been $..."* after each round (without ringing the Banker phone), then reveal the contestant's personal case.
- **What `🎭 Dramatic Proveout Boost` Accomplishes (Settings, ON by Default)**:
  - **Zero Cost to the Venue (`$0.00` Risk)**: Real pre-Deal Banker offers are **never** affected. It only runs on hypothetical `"What If?"` offers *after* a Deal has already been accepted.
  - **Big-Money Crowd Drama**: Whenever at least one major prize (`>= 50%` of Top Prize, e.g., `$500`, `$750`, or `$1,000` on a `$1,000` board) remains unopened during Proveout, hypothetical `"What If?"` offers are nudged **`+18%` to `+25%` higher** — sparking loud crowd groans/laughs (*"LOOK WHAT YOU LEFT ON THE TABLE!"*) and hyping up patrons watching for the next game.
  - **90% of Average Guardrail**: Boosted offers are strictly capped at **`90%` of Expected Value** (and `95%` of Max Remaining) so sharp players doing mental math still believe them 100%.
  - **Honest Celebration When Big Money Is Gone / Turning It Off**: If big prizes (`< 50%` of Top Prize left) are eliminated, **zero boost** is applied for an honest *"YOU BEAT THE BANKER!"* moment. Uncheck in Settings anytime for unboosted Proveout math.

### DJ Soundboard & Custom Show Audio
- **8-Button Soundboard**: **`🎯 Pick`** (*Pick Your Case*), **`📞 Ring`** (*Banker Phone Ring*), **`🥁 Roll`** (*Drumroll*), **`😬 Groan`** (*Crowd Groan*), **`🤝 Deal`** (*Deal Accepted + Celebration*), **`🔥 No Deal`**, **`🎉 Win`**, **`⏹ Stop`**, plus **`🎵 BGM`** (looping tension bed during active rounds, auto-paused during Banker Calls/Offers), **`SFX On`**, and **Master Volume**.
- **Supplying Custom Audio**: Drop `.mp3` or `.wav` files into `<AppDir>\Sounds\` (`opening_theme`, `choose_case`, `game_bgm`, `open_case`, `banker_ring`, `accept_offer`, `deal_yes`, `no_deal`, `groan`). Built-in synthesized chimes/rings play automatically whenever custom audio files are not present.

### Offer Rounding, Recovery Buttons & Sound Check
- **Banker offer rounding (Settings)**: dollars and cents (default), or nearest `$1`, `$5` or `$10`. Rounded offers stay between the lowest and highest cases left. Offers you type yourself are not rounded.
- **`🔁 Replay Ring`**: rings the Banker phone again while the Banker is calling.
- **`↩ Board / Auto`**: puts the TV back on the Game Board; click again for automatic screens.
- **Early Banker call**: after **No Deal**, the same round resumes with the picks still owed.
- **`🔊 Sound Check` (Settings)**: lists which of the 9 cues use your files, built-in tones, or are silent.
- **`📊 Banker Report` (History)**: offers by round, percent of average, deals taken and your overrides, from saved games. The report is also copied to the clipboard.
- **Contestant names** cannot be changed once a game has a result, and are left out of the AI data files.

---

## 4. Prize Boards (`💵 Prize Boards`), Projection (`📺 Monitors & Casting`) & Settings (`⚙️ Settings`)

- **Prize Board Editor**: Create, duplicate, edit, or delete boards (`6`–`26` cases), add custom non-cash/bar-tab labels per slot, customize round schedules, proportionally **Scale Board** to any new top prize, and click **`⭐ Set as Default`**.
- **Multi-Monitor & Wireless Casting**:
  - Select one or more HDMI/DP monitors and click **`Project to Selected`** (use **`🔍 Identify Monitors`** to flash Monitor 1 / 2 / 3 overlays).
  - Start **Smart TV / BrowserCast** (`http://<your-ip>:8088/board`) for any Smart TV, Fire TV, iPad, or secondary browser, or scan for **Google Chromecast** / **Miracast (`Win+K`)** displays.
- **Venue Branding Suite**: Configure **`Enable Venue Branding`** (uncheck for private unbranded events without deleting saved assets), **Custom Venue Logo Image**, **Venue Tagline**, and **Venue Brand Accent Color** (*Classic Gold, Irish/Pub Emerald, Electric Blue, Crimson Jackpot, Neon Lounge Purple*).
- **Stage Case Visual Styles**: Switch between **`💼 Classic Metallic TV Briefcases`** (default) and **`🥃 Charred-Oak Barrel-Wood Briefcases`** (oak staves, iron bands, twin brass latches, briefcase handles on Audience/BrowserCast, compact handle-free tiles on Host Console, and zero barrel text outside Settings).

---

## 5. History, Crash Recovery, Updates & AI Telemetry (`Data\AiData`)

- **SQLite Persistence (`Data\dealornodeal.db`)**: Stores all prize boards, saved/resumable games, completed history with *"Beat The Banker"* stats, CSV export, contestant draw pools, and settings.
- **Power-Failure Auto-Recovery (`Data\dealornodeal_recovery.json`)**: Atomically checkpoints every move on disk; if power cuts out mid-game, relaunching offers 1-click restoration right where you left off.
- **Automatic Live AI Telemetry (`Data\AiData\<Venue>_MMMdyyyy.json`)**: Writes live round-by-round JSON telemetry (EV, suggested vs. actual offers, `% of EV`, host overrides, decisions, and payouts — with Proveout rounds tagged separately) for ongoing Banker AI calibration. Unfinished games end in `-i` (for example `Rusty Anchor_Dec72026-i.json`), and a second game at the same venue that day adds `(2)`. Files older than **30 days** are purged automatically, and completed files are deleted immediately after AI reads them. Use **`🤖 Open AI Data Folder`** in Settings to inspect the folder.
- **Website Auto-Updates (`maidonww.com`)**: Silently checks `dond-version.json` on startup (failing silently if offline) and supports 1-click SHA-256-verified upgrades from **About** or **Settings** while preserving `dealornodeal.db`.
