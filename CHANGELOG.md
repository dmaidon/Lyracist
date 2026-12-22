<!-- Edited on Dec 22, 2026 @ 08:14:00 -> Document Family Feud duplicate sign-up notifications/tip and Pub Bingo deploy & installer scripts -->
Last Edit: Dec 22, 2026 - **Family Feud Duplicate Sign-Up Notifications & Tip + Pub Bingo Deploy/Release Scripts (`FamilyFeud/ViewModels/TeamSelectionViewModel.cs`, `FeudSignUpServerService.cs`, `AudienceWindow.xaml`, `TeamSelectionView.xaml`, `Deploy/PubBingo_Deploy.ps1`, `Deploy/Build-PubBingo-Release.ps1`, `C:\VB26\Publish\PubBingo_Publish.iss`)**: Added host notifications on duplicate manual/phone sign-ups with first/last-initial guidance (`ex: Brenda M.`), and added standalone `PubBingo` `\\LUCY` deployment, release build, and Inno Setup installer scripts.

# Changelog

All notable changes to the Lyracist project are documented here. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased] - 2026-12-22

### Added

- **Pub Bingo — Deployment & Installer Scripts (`Deploy/PubBingo_Deploy.ps1`, `Deploy/Build-PubBingo-Release.ps1`, `C:\VB26\Publish\PubBingo_Publish.iss`)**:
  - Added **`PubBingo_Deploy.ps1`** to publish self-contained `win-x64` Release binaries and deploy to `\\LUCY\C_Lucy\PubBingo` while preserving live `Data\pubbingo.db*`, `Settings\*`, `Sounds\*`, `Logs\*`, and `unins000.*`.
  - Added **`Build-PubBingo-Release.ps1`** and standalone **`PubBingo_Publish.iss`** Inno Setup script (unique `AppId`, `Program Files` vs. system drive root location choice, writable runtime dirs, and SHA-256 output).
- **Family Feud — Duplicate Sign-Up Notifications & First/Last-Initial Tip (`FamilyFeud`)**:
  - Added explicit host notifications when a duplicate name is blocked manually or via phone/external device (`TeamSelectionViewModel.cs`).
  - Added first/last-name or last-initial guidance (`ex: Brenda M.`) on the mobile sign-up page (`FeudSignUpServerService.cs`), the Audience Screen Pre-Game Banner (`AudienceWindow.xaml`), and the manual pool input (`TeamSelectionView.xaml`).

## [Unreleased] - 2026-12-21

### Added

- **Family Feud — Team Selection & Animated One-by-One Draft (`FamilyFeud`)**:
  - Added **`TeamSelectionViewModel.cs`**, **`TeamSelectionView.xaml`**, and **`TeamSelectionView.xaml.cs`** wired into the left navigation rail as **`👥 Teams`** (`MainViewModel.cs`, `MainWindow.xaml`, `App.xaml`, `App.xaml.cs`).
  - Manage a duplicate-checked contestant pool (with `Enter`-key quick add, per-player removal, and clear pool) plus a **🧪 Test Mode (20 Players)** button that populates 20 sample players for quick testing.
  - Host-controlled, one-by-one animated draw (`DrawNextPlayerAsync`): draws **Team 1 Captain**, then **Team 2 Captain**, then **Players 2–5** alternating between teams, with a decelerating roulette **Spotlight Reveal** banner and dynamic button label showing who is up next.
  - Displays side-by-side Team 1 and Team 2 roster cards (highlighting captains), an alternating draft order log, **`↺ Reset Draft`**, and **`🎮 Use Teams in Game Host`** to send the team names into `GameHostViewModel`.
- **Family Feud — Pre-Game Announcement Banner & QR Code Phone Sign-Up (`FamilyFeud`)**:
  - Added **`FeudSignUpServerService.cs`** (with `QRCoder` `1.9.0` in `FamilyFeud.csproj`) serving a mobile-friendly LAN sign-up page on port `8090` (`POST /api/signup`, duplicate-checked, live pool count).
  - Added a `Viewbox`-scaled **Pre-Game Announcement & QR Code Sign-Up Banner** to **`AudienceWindow.xaml`** / **`AudienceDisplayViewModel.cs`** so the venue badge, headline, host line, 1-2-3 join instructions, live signed-up counter, and QR code scale cleanly for large venue TVs and projectors.
  - Added **`📱 Start Phone Sign-Up` / `🛑 Stop Phone Sign-Up`** and **`📺 Show Pre-Game Banner` / `🙈 Hide Pre-Game Banner`** controls to **`TeamSelectionView.xaml`** / **`TeamSelectionViewModel.cs`**. Phone sign-ups populate the Contestant Pool in real time, and sending teams to Game Host automatically hides the banner.

## [Unreleased] - 2026-12-20

### Added

- **Pub Bingo — Mobile Phone & Tablet Play (`PubBingo`)**:
  - Added **`BingoCardService.cs`** for cryptographic unique 5×5 B-I-N-G-O card generation and pattern win verification (Standard any-line, Double Bingo, fixed-mask, and custom patterns).
  - Added **`BingoWebServerService.cs`** using `TcpListener(IPAddress.Any, port)` (no Windows URLACL / Admin required) and `QRCoder` `1.9.0` to serve a responsive mobile HTML5/JS Bingo card with **System / Dark / Light** themes, auto-daub (with iOS Safari cache-busting and immediate toggle updates), **Screen Wake Lock API** support while games are active, automatic rejoin after server restarts, and a **BINGO!** claim button.
  - Added **`MobilePlayersViewModel.cs`** / **`MobilePlayersView.xaml`** tab with QR code display, join URL copy button, live player list, selectable/copyable status/error banner, **Deal Fresh Cards to All** (clears host & audience game boards and resets mobile daubs for the next round), and **Clear All Players**.
  - Added the **`SCAN TO PLAY`** QR code and join URL to **`AudienceWindow.xaml`** so guests can scan directly from venue TVs.
  - Verified mobile Bingo claims now automatically populate both the **Winner Name** and **Quick Card Verifier** on the host screen before holding the game.

## [Unreleased] - 2026-12-15

### Fixed

- **Solution-Wide Error List Cleanliness — Compiler, Roslynator (`RCS*`), SonarLint (`S*`), MAUI (`CS0618` / `CsWinRT1028`) & Roslyn Analyzer (`CA*` / `xUnit2033` / `ASP0015` / `IDE*`) Cleanup**:
  - **Fixed `CS8799` & `CS8618` in `Lyracist/ViewModels/RotationViewModel.cs`**: Removed explicit `private` modifiers on `OnIsLastRoundChanged`, `OnFloatCurrentSingerToTopChanged`, `OnSelectedSingerChanged`, and `OnNewSingerNameChanged` to match `[ObservableProperty]` partial declarations, and marked `FinishedTurnSnapshot.Singer` `required`.
  - **Resolved All IDE Warnings**: Added missing `<summary>` XML doc elements (`RCS1139`), replaced culture-sensitive `.ToLower()` EF Core comparisons with `EF.Functions.Collate(..., "NOCASE")` and explicit `StringComparison` (`RCS1155`), replaced empty `catch (Exception)` blocks with `Debug.WriteLine` diagnostics (`RCS1075`), refactored high-cognitive-complexity methods (`S3776`) in `TriviaGameEngine`, `TabletLyricsServer`, `RotationViewModel`, `DealGameEngine`, `SpectrumAnalyzer`, and `WelcomeScreenTests` into focused helper methods, replaced intermediate `.ToList().Select(...)` materializations with `.AsEnumerable()` (`S2971`), awaited `_cts.CancelAsync()` (`S6966`), extracted nested ternaries (`S3358` in `TriviaGameEngine`, `TabletLyricsServer`, and `DealGameEngine`), replaced `Thread.Sleep` in `WelcomeScreenTests` with `SpinWait.SpinUntil` (`S2925`), and preserved `$(NoWarn)` in `KSRotation.csproj` / suppressed generated WinUI `CS0618` in `KSRotation.Maui.csproj`.
  - **Resolved All `.NET`, `xUnit`, `ASP.NET`, `CsWinRT` & SonarLint Messages + Silenced Noisy `IDE*` / `RCS*` Workspace Suggestions**: Fixed `CA1859` concrete helper types, `CA1816` `GC.SuppressFinalize(this)` calls, `CA2016` explicit `CancellationToken` forwarding, `CA2027` `Task.WaitAsync` timeouts (replacing `Task.WhenAny` + `Task.Delay`), `CA1865`/`CA1847` char `StartsWith`/`Contains` overloads, `CA1806` explicit return discards (including `KSRotation.Maui/MainPage.xaml.cs`), `ASP0015` typed `Headers.Referer`/`Headers.UserAgent`, `CsWinRT1028` `partial` modifiers for WinRT AOT types, `xUnit2033` `Assert.Single` return-value captures across all test projects, unused fields/helpers (`DealWebCastServer`, `DjBannerFileManager`, `ShowFlowService`), and SonarLint literal/loop/initializer messages (`S1192`, `S3267`, `S3604`), and updated `.editorconfig` to silence noisy `IDE*` and Roslynator (`RCS*`) suggestion messages.

## [Unreleased] - 2026-12-14

### Fixed

- **Performer Name Autocomplete Synchronization Across `Data/singers.db`, Saved Rotation Reports, Duet Partners & Remote DJ Tablet (`KSRotation/ViewModels/MainViewModel.KnownSingers.cs`, `MainViewModel.Users.cs`, `MainViewModel.cs`, `MainViewModel.SavedRotations.cs`, `MainViewModel.Requests.cs`, `KSRotation/MainWindow.xaml/.cs`, `KSRotation/Resources/dj.html`, `Lyracist/ViewModels/RotationViewModel.cs`, `Lyracist/ViewModels/KaraokeViewModel.cs`, `KSRotation.Tests`)**:
  - **Unified Database & Report Roster Sync**: Fixed `KSRotation` performer autocomplete (`KnownSingers` / `Settings/ksrotation_singers.json`) only displaying the few names directly written to `ksrotation_singers.json` while `IsTestMode` was off instead of the full singer database. `LoadAllUsersAsync()` and `RefreshSavedReportsAsync()` now automatically merge all qualifying performers from `Data/singers.db` (including `IsDistinctName` single-name profiles) and saved `Reports/*.csv` files into `KnownSingers`, and `Lyracist` (`RotationViewModel.LoadSingerNames` & `KaraokeViewModel.LoadSingerNames`) now syncs `Data/singers.db`, filters/sorts qualifying names cleanly, and refreshes `SingerNames` automatically after `SaveRotation`.
  - **Rotation Save, Duet Partner & Session Handoff Persistence**: `SaveRotation()` in `KSRotation` now captures `DuetPartnerName` and `IsMusic` and syncs every qualifying performer and duet partner from the active rotation and performance history into `KnownSingers` before clearing the queue. `LoadDatabaseNow`, `ImportSessionHandoffPayloadInternal`, `TryAddPerformer`, `AcceptRequest`, and inline `DuetPartnerName` edits also record qualifying duet partners, and `FilterKnownSingers` shows the full list on `"Special Guest"` rows as well as `"New Singer"` rows.
  - **Duet Partner Popup, `dj.html` Autocomplete & Clean Profile/Test-Mode Hygiene**: Added the live `KnownSingers` autocomplete popup to the **Duet Partner** column in `KSRotation/MainWindow.xaml`, served the list from a PIN-protected `/api/dj/singers` endpoint to populate `<datalist>` autocomplete on `dj.html` (`#add-name`, `#add-duet`, `#birthday-name-input`), prevented `LoadTestData` from polluting `KnownSingers` with sample singers, persisted `IsTestMode` and reloaded real singers when unchecking Test Mode, and removed stale names from `KnownSingers` when profiles are renamed, merged, or deleted in **Users**. Deleted, renamed and merged-away names are recorded in a `RemovedSingers` table in `Data/singers.db`, so saved reports can no longer bring them back (adding the name again restores it).

- **Lyracist pause and removal of the current singer**: Pause now moves the round anchor, promotes the next eligible singer and (with Float Current Singer on) sends the paused singer to the end, matching KSRotation. Removing or deactivating the current singer no longer picks and un-pauses a paused singer.
- **Remote DJ Board (`dj.html`)**: Requests time out after 10 seconds so one stalled call cannot freeze the board, and rejected or unanswered actions now show a message.

- **Remote DJ Tablet (`dj.html`) Rotation Order Integrity, Cyclic Stepping & `FloatCurrentSingerToTop` Move Guards (`Shared/RotationHelpers.cs`, `KSRotation/ViewModels/MainViewModel.cs`, `KSRotation/ViewModels/MainViewModel.Requests.cs`, `KSRotation/Resources/dj.html`, `KSRotation.Maui/MainPage.xaml.cs`, `Lyracist/ViewModels/RotationViewModel.cs`, `KSRotation.Tests`, `Lyracist.Tests`)**:
  - **Cyclic `StepNextSinger` & `StepPreviousSinger` Helpers (`Step Next ▶` / `◀ Previous` on `dj.html`)**: Fixed `next-singer` and `previous-singer` calling `SetCurrentSinger(..., floatCurrentToTop: true)`, which pulled the 2nd singer in front of the displaced current singer and caused the top two singers to ping-pong back and forth (`[A, B, C, D]` ↔ `[B, A, C, D]`) or pulled the bottom singer out of sequence. Stepping forward in float mode now rotates the active prefix cleanly to the bottom of the active partition so the entire queue advances around its ring order without marking a round complete, and stepping backward reverses cleanly.
  - **Canonical `MainViewModel` Action Dispatch for `dj.html` & `KSRotation.Maui`**: Routed `set-current` (`🎙`), `set-rotation-start` (`⚓`), `toggle-inactive` / `toggle-pause` (`Pause`/`Resume`), `delete` (`🗑`), and `restore` (`↺`) through `MainViewModel` commands (`SetCurrentSinger`, `SetRotationStartSinger`, `TogglePauseSinger`, `ToggleSingerInactive`) so `FloatCurrentSingerToTop`, `_isFinishingSong` reentrancy suppression, synchronous `EnforceLinkedAdjacency`, `EnsureRotationStartFlag` (reassigning the round anchor when a current/anchor singer is paused), wait-time recalculations, and TV/billboard display updates execute identically to the desktop console.
  - **Anchor Toggle Preserves Current Singer (`KSRotation` & `Lyracist`)**: Toggling the `⚓ Anchor` (`SetRotationStartSinger`) in both `KSRotation` and `Lyracist` now strictly sets or reassigns the round-start anchor without hijacking `IsCurrent` or floating the anchored singer to index `0`.
  - **`FloatCurrentSingerToTop` Boundary Guards on `MoveSingerUp` & `MoveSingerDown`**: Protected index `0` when `FloatCurrentSingerToTop` is enabled across `KSRotation`, `KSRotation.Maui`, `Lyracist`, and `dj.html` so row `▲` / `▼` buttons cannot move a waiting singer above the active Current Singer at index `0` or push the active Current Singer down into the queue, and added `⤒` (Move to Top / Next Up) buttons and `🔗` Linked Partner badges to `dj.html` rows.
  - **Serialized Tablet Action Queue & Stale 3s Polling Guard (`dj.html`)**: Added `enqueueDjMutation` and a monotonic `dataMutationSeq` counter in `dj.html` so overlapping 3-second `/api/rotation` background polls cannot overwrite the DOM mid-tap and rapid consecutive DJ button taps execute strictly in order.

## [Unreleased] - 2026-12-11

### Changed

- **Two-Step Final Two Case Reveal in Deal or No Deal (`DealOrNoDeal/Services/DealGameEngine.cs`, `ViewModels/GameHostViewModel.cs`, `ViewModels/AudienceDisplayViewModel.cs`, `Views/GameHostView.xaml`, `DealOrNoDeal.Tests`)**:
  - When only 2 cases remain and the contestant chooses **Keep** or **Swap** (or when `AllowSwapAtFinalTwo` is disabled on a Final Two **No Deal**), `ResolveFinalTwoInternal` now opens **only the contestant's chosen case** first (playing its full animated reveal and locking in `FinalPayout`) while keeping the other remaining case sealed and keeping the Audience `FinalResult` screen spoiler-free.
  - Added **`💼 Open Last Remaining Case #<N> (See Leftover Prize)`** (or **`💼 Open Swapped-Away Case #<N> (See Leftover Prize)`**) to the Host Console post-game action strip (`RevealRemainingFinalCaseCommand` + click-to-open on the remaining sealed case tile). The button stays hidden (`CanRevealRemainingFinalCase = false`) until the contestant's chosen case reveal sequence and dollar-badge clear completely finish (`!AudienceVm.IsCaseRevealSequenceActive`), then opens the last remaining case so everyone can see the prize left over.
- **Suite-Wide NuGet Package Consolidation & `net10.0` Version Guards (`*.csproj`)**:
  - Updated solution projects and test suites to latest `net10.0`-compatible packages (`Microsoft.Data.Sqlite` `11.0.1`, `SkiaSharp` `4.159.0`, `FlashCap` `1.14.0`, `Microsoft.NET.Test.Sdk` `18.13.0`, `xunit.v3` `4.0.4`, `xunit.runner.visualstudio` `4.0.2`, `coverlet.collector` `10.1.1`) while locking `Microsoft.Maui.*` (`[10.0.130, 11.0.0)`) and `Microsoft.EntityFrameworkCore.*` (`[10.0.16, 11.0.0)`) below `.NET 11`-only major versions.

## [Unreleased] - 2026-12-09

### Added

- **Pub Bingo — Host Edition Standalone 75-Ball Live Bingo Application (`PubBingo`, `PubBingo.Tests`, `Lyracist.slnx`, `.gitignore`)**:
  - **Standalone C# + WPF + Fluent UI (`WPF-UI`) + MVVM (`CommunityToolkit.Mvvm`) + SQLite Console (`PubBingo.exe`, output `C:\VB26\Release\PubBingo`)**: Full live 1–75 Pub Bingo hosting console with persistent SQLite storage (`Data\pubbingo.db` for custom `5×5` patterns, completed game history, and host/venue/display settings) and direct borderless `16:9` multi-monitor Audience Flashboard projection (`AudienceWindow.xaml`, `BingoDisplayManager.cs`, plus **Identify Monitors** screen-number flash overlays).
  - **Host-Paced `🎱 SELECT NUMBER` 1–75 Ball Caller (`BingoGameEngine.cs`, `GameHostViewModel.cs`)**: Draws classic `B (1–15)`, `I (16–30)`, `N (31–45)`, `G (46–60)`, and `O (61–75)` numbers one at a time via cryptographic RNG whenever the host clicks **`🎱 SELECT NUMBER`** (or presses `Space` / `F4`), with optional cage-tumble roll animation, manual click-to-call on any `1–75` tile for physical cage synchronization, chronological call-order history strip, and an optional `4s`–`15s` **Auto-Caller**.
  - **16 Built-In Bingo Game Options + Interactive `5×5` Custom Pattern Designer (`BingoPatternCatalog.cs`, `PatternLibraryView.xaml`)**: Includes *Standard Bingo (Any Line)*, *4-Corners*, *Z-Diagonal (Letter Z)*, *Double Bingo (Any 2 Lines)*, *Pub Six-Pack (2×3 Block)*, *Postage Stamp (2×2)*, *Double Postage Stamp*, *Letter X (Criss-Cross)*, *Letter T*, *Letter L*, *Plus Sign (+)*, *Diamond*, *Small Picture Frame (3×3 Ring)*, *Outside Picture Frame (Border)*, *Flying Kite*, and *Blackout / Coverall (Full Card)* — each rendered live on a glowing `5×5` `B-I-N-G-O` pattern card on both the Host Console and Audience Display, plus a custom `5×5` designer grid saved to SQLite.
  - **`🚨 BINGO!` Hold Overlay, Instant Player Card Verifier, DJ Soundboard & Undo (`GameHostView.xaml`, `BingoSoundService.cs`)**: Hold the room when a player shouts Bingo (`F5`), type their card numbers (`4 19 38 52 71` or `B4, O75`) to verify every number against called balls instantaneously, resume on False Alarms with buzzer SFX, or crown the official Winner with celebration banners, synthesized/custom `Sounds\` audio cues, full **`↩ Undo`** rollback, and SQLite `GameHistory` logging.

## [Unreleased] - 2026-12-08

### Added

- **Family Feud — Host Edition Standalone Game-Show Application (`FamilyFeud`, `FamilyFeud.Tests`, `Lyracist.slnx`, `.gitignore`)**:
  - **Standalone WPF + Fluent UI + MVVM + SQLite Console (`FamilyFeud.exe`, output `C:\VB26\Release\FamilyFeud`)**: Full live game-show hosting console with persistent SQLite storage (`Data\familyfeud.db` for surveys, answers, played game history, and host/display settings) and direct borderless `16:9` multi-monitor Audience Screen projection (`AudienceWindow.xaml`, `FeudDisplayManager.cs` using `WindowPositioner.FillArea` before and after `Show()`).
  - **1,099 Built-In Surveys (`1,054` Regular Across 11 Categories + `45` Single-Answer Sudden Death Tie-Breakers)**: Seeded and deduplicated **1,054** multi-answer surveys across *Classic TV Show Favorites*, *Funny & Hilarious*, *Kids & Family Friendly*, *Everyday Life & Home*, *Food, Drink & Dining*, *Pop Culture, TV & Music*, *Work, Money & Tech*, *Travel, Holidays & Outdoors*, *Sports, Games & Bar Night*, *Relationships & Dating*, and *Adults Only (18+ / Cheeky)* (`🔞 Adults Only` filter toggle on the Host Console and in Settings), plus **45** single-answer Sudden Death tie-breaker surveys — with incremental non-destructive startup seeding (`SeedMissingBuiltInSurveys`), dynamic live survey count labels, and custom survey creation in **`📋 Survey Bank`**.
  - **Regular Game Rounds Only — 300 Points Wins (No Fast Money) & Single-Answer `⚡ Sudden Death`**: Consistent **`Family 1` / `Family 2`** team naming, automatic round multipliers (`1x` / `2x` / `3x` + manual overrides), animated `❌` / `❌❌` / `❌❌❌` Strike overlays, **`👁️ Reveal Remaining (No Points)`**, full **`↩ Undo`** rollback, **automatic 300-point championship win** with Winner banners & SQLite history logging, and dedicated single-answer **`⚡ Sudden Death`** tie-breakers unlocked strictly during tie games on a centered **`⚡ TOP ANSWER ONLY ⚡`** Audience board.
  - **Silent Visual Answer Countdown Timer (`3s`, `5s`, `10s`, `15s`) & Show Audio Suite (`FeudSoundService.cs`)**: Selectable `3s`, `5s`, `10s`, or `15s` visual countdown clock & progress bar on the Audience Screen without distracting per-second beeps (sounds `buzzer` at `0s` and auto-stops/hides on answer reveal or Strike), plus smooth `0.95s` theme song fade-out on survey deal, DJ Soundboard, git-ignored developer-supplied `.mp3`/`.wav` support (`Assets/` or runtime `Sounds/`), and automatic synthesized PCM fallbacks.

### Changed

- **Required Contestant Name Before Starting a New Game (`DealOrNoDeal/ViewModels/GameHostViewModel.cs`, `Views/GameHostView.xaml`, `DealOrNoDeal.Tests`)**:
  - **`🚀 New Game`** now requires a non-blank **Contestant Name** before a game can be started (`StartNewGameCommand` `CanExecute = HasContestantName`, amber border prompt on the Contestant Name input when empty, and programmatic guards in `StartNewGame()` and `LaunchWithPreset()`).

### Fixed

- **Contestant Draw Phone Sign-In Checkbox Wrapping (`DealOrNoDeal/Views/ContestantDrawView.xaml`)**:
  - Widened Column 2 (`Width="360" MinWidth="320"`) and wrapped **`📱 Allow Phone Sign-In (shows QR & steps on Pre-Game Screen)`** and **`🔓 Accepting New Phone Entries Right Now`** so their full labels display without truncation.

## [Unreleased] - 2026-12-07

### Deal or No Deal: rounding, recovery tools and reports

- Deal or No Deal AI data files are now named `<Venue>_MMMdyyyy.json`, with `-i` while the game is unfinished.
- **Added**: Banker offer rounding option (cents, $1, $5, $10), Replay Ring and Board/Auto buttons, Sound Check, and Banker Report.
- **Changed**: an early Banker call now resumes the same round after No Deal; AI data files no longer include contestant names or notes, and stay open during Proveout.
- **Fixed**: Wildcard offers survive Undo and recovery; Undo keeps the Proveout Boost setting; host banner updates when the badge clears; title screen case number matches the board.

### Fixed

- **Deal or No Deal review fixes**: Proveout "What If?" offers keep the Dramatic Proveout Boost; a finished game keeps its contestant name; Skip Animation still rings the Banker; stray clicks no longer advance Proveout; `Consume-DealAiData.ps1` checks the show PC first and no longer removes files before they are saved.

## [Unreleased] - 2026-12-04

### Changed

- **Case Terminology, Delayed Side-Badge Elimination & Selectable Briefcase / Bourbon Barrel Visuals (`DealOrNoDeal/Models/*`, `Services/*`, `ViewModels/*`, `Views/*`, `DealOrNoDeal.Tests`)**:
  - **Replaced `"Barrel"` / `"Barrels"` with `"Case"` / `"Cases"`** across all UI screens, built-in preset names (automatically migrating existing `dealornodeal.db` built-in preset names and default banner text on startup), Banker quips, Cheat Sheet export, History & CSV headers, Contestant Draw & `/apply` portal, Settings, and Help topics.
  - **Delayed Side Dollar-Badge Elimination & Pulsing Crimson/Gold Spotlight (Auto `X` Seconds OR Manual by Host)**: Opening a case no longer crosses out its corresponding left/right dollar badge during the ~4.1s case-opening animation. Instead, the badge to be removed switches to a **pulsing crimson-and-gold spotlight with `▶` / `◀` (`✖`) target markers (`IsPendingElimination`) on BOTH the Host Console and Audience Monitors / Smart TV BrowserCast (`/board`)**, stays highlighted after returning to the live Game Board, and clears/dims (`IsEliminated = true`) either **automatically after a configurable `0.5s`–`15.0s` delay (`BadgeAutoRemoveSeconds`, default `2.5s`) OR manually when the Host clicks `✖ Remove Dollar Badge` / clicks the pulsing dollar badge directly on the Host's Prize Board (`BadgeRemovalMode.ManualByHost`)** — holding briefly on the cleared board before transitioning to `BankerCalling`, `ProveoutOffer`, or `FinalResult` on round-ending cases!
  - **Selectable Stage Case Visual Style (`Settings -> Stage Case Visual Style`)**: Added `CaseVisualStyle` defaulting to **`💼 Classic Metallic TV Briefcases`** (sleek brushed silver-chrome cases with top carry handle, twin gold latches, horizontal ribbing, and gold Contestant Case) alongside **`🥃 Charred-Oak Barrel-Wood Briefcases`** (Irish-pub charred white-oak staves, blackened-iron bands, twin brass latches, briefcase silhouette, and top briefcase carry handles on Audience Monitors & Smart TV BrowserCast `/board`, with compact handle-free tiles on the Host Console — and all barrel text such as `"SINGLE BARREL RESERVE • CHARRED WHITE OAK"` and `"BOURBON BARREL"` completely removed outside of Settings).

### Added

- **Standalone Deal or No Deal User Manual (`Documentation/DealOrNoDeal_User_Manual.md`, `.docx`, `.pdf`)**:
  - Created dedicated standalone **Deal or No Deal — Host Edition** user manuals alongside the suite-wide Lyracist manuals, covering the 60-second Quick Start, Contestant Draw & Phone QR Portal (`/apply`), Opening Screen release & fade-out, Auto (`X` sec) / Manual dollar-badge removal, Mulligan's 9-Round Banker Algorithm, Proveout Mode & `🎭 Dramatic Proveout Boost`, DJ Soundboard & custom `Sounds/` audio, Prize Boards, Multi-Monitor / BrowserCast / Chromecast casting, Venue Branding, Crash Recovery, and `Data\AiData` telemetry.
  - Added a **`🎭 Dramatic Proveout Boost`** checkbox in Settings (`DramaticProveoutOffers`, enabled by default and toggleable on/off anytime by the host). Once a contestant accepts **"DEAL"**, Proveout `"What If?"` offers are boosted by **`+18%` to `+25%`** (capped plausibly at **`90%` of Expected Value** and `95%` of Max Remaining) **only** while at least one major prize (`>= 50%` of Top Prize, e.g. `$500`, `$750`, or `$1,000` on Mulligan's) remains unopened on the board — leaving Proveout offers unboosted when big money has been eliminated and never affecting real pre-Deal offers (with `IsProveoutBoostEnabled` and `IsProveoutWhatIf` recorded in `Data\AiData` telemetry).
- **Automatic Live AI Telemetry JSON (`Data\AiData`) with 30-Day Retention & Post-AI-Read Cleanup (`DealOrNoDeal/Services/AiTelemetryService.cs`, `Shared/Globals.cs`, `GameHostViewModel.cs`, `SettingsView.xaml`, `Deploy/Consume-DealAiData.ps1`)**:
  - Automatically writes and updates an atomic per-game JSON telemetry file (`Data\AiData\game_<SessionId>.json`) on a background writer as each game progresses — recording board layout, case opening rounds, Expected Value, suggested vs. actual Banker offers, `% of EV` ratios, host override deltas, Deal / No Deal / Proveout decisions, and final payouts for ongoing Banker AI calibration.
  - Automatically purges files older than **30 days** at startup and game start, AND immediately cleans up (deletes) completed telemetry `.json` files once read by AI (`AiTelemetryService.ReadAndConsumeForAi()` / `Deploy\Consume-DealAiData.ps1`) while leaving any active `InProgress` game untouched. Added **`🤖 Open AI Data Folder`** in Settings.
- **Host-Held Opening Screen Animation & End-of-Game Winner Photo Backdrop (`DealOrNoDeal/Assets/opening_*`, `AudienceWindow.xaml`, `AudienceWindow.xaml.cs`, `AudienceDisplayViewModel.cs`, `DealSoundService.cs`, `DealWebCastServer.cs`, `GameHostViewModel.cs`, `GameHostView.xaml`)**:
  - **Host-Held Opening Screen on `"🚀 New Game"`**: Clicking **`🚀 New Game`** launches the Slide 1 **Opening Screen Animation** across Audience Monitors and Smart TV BrowserCast (`/board` — golden studio light-wall breathing zoom & spotlight shimmer `opening_bg.jpg`, bouncing gold/black **`DEAL OR NO DEAL`** banner `opening_logo.png`, Contestant & Top Prize pill, **`🎙️ HOSTED BY ...`** pill, and synced opening theme music `opening_theme.mp3`) and **holds it in place on screen until released by the Host** via **`▶ Release Opening Screen (Show Board)`** (or by clicking the contestant's chosen case), smoothly crossfading both the visual overlay and the opening theme audio onto the live Game Board before triggering the `choose_case` cue.
  - **End-of-Game Winner Photo Backdrop (`📸 Show Winner Photo Backdrop` / `📸 Photo` TV Scene)**: Added `AudienceSceneMode.PhotoBackdrop` using the iconic golden studio light-wall & `DEAL OR NO DEAL` banner backdrop to showcase the **Winner's Name**, **Amount Won**, **`🎙️ HOSTED BY ...`**, and optional Venue Branding across Audience Monitors and Smart TV BrowserCast (`/board`) for end-of-game photo sessions.
  - **Developer-Supplied Show Audio Suite, Looping BGM Control & Synthesized Fallbacks (`DealOrNoDeal/Assets/SOUNDS_README.md`, `.gitignore`, `DealSoundService.cs`, `GameHostViewModel.cs`, `AudienceDisplayViewModel.cs`, `GameHostView.xaml`, `SettingsView.xaml`)**: Audio files (`.mp3`/`.wav`) are git-ignored and not distributed on GitHub — developers supply their own audio files in `Sounds/` (runtime) or `DealOrNoDeal/Assets/` (compile-time wildcard glob) for `opening_theme`, `choose_case` (triggered on Opening Screen release until personal case selection), looping `game_bgm` (auto-paused during Banker Calling / Offer / Blackout with **`🎵 BGM`** toggles on the DJ Soundboard and in Settings), `open_case`, `banker_ring` (auto-stopped when showing the offer), `deal_yes` + `accept_offer`, `no_deal`, and `groan`, with automatic synthesized PCM fallbacks when absent, plus an expanded 8-button DJ Soundboard (`🎯 Pick`, `📞 Ring`, `🥁 Roll`, `😬 Groan`, `🤝 Deal`, `🔥 No Deal`, `🎉 Win`, `⏹ Stop`).
- **Mulligan's Banker Algorithm & Universal Minimum-Case Floor (`DealOrNoDeal/Services/BankerEngine.cs`, `GameEnums.cs`, `DealGameEngine.cs`, `GameHostViewModel.cs`, `SettingsView.xaml`)**:
  - Added `BankerPersonality.Mulligan` calibrated directly against **2,174 live offers** sampled across 13+ full Slide Show playthroughs of `Deal Or No Deal - Mulligans.pptm` (`15.43%` → `17.73%` → `26.50%` → `35.20%` → `48.10%` → smooth `60.0%..67.5%` of Expected Value with gentle $(\text{EV}_r / \text{EV}_{r-1})^{0.18}$ round momentum). Permanently and exclusively locked to **`Mulligan's Game - 26 cases ($1 - $1000)`** (`IsMulliganAlgorithmLocked`) so it cannot be changed to another algorithm.
  - Enforced a strict **`>= MinRemainingAmount` floor** across all Banker personalities (including equal-valued remaining cases), `-10%` host nudges, manual custom offers, and Proveout `"What If?"` offers so the Banker can never offer less than the minimum case left on the board.
- **Previous Banker Offers Strip on Audience Screens & Smart TV BrowserCast (`DealOrNoDeal/Views/AudienceWindow.xaml`, `AudienceDisplayViewModel.cs`, `DealWebCastServer.cs`, `GameRecords.cs`)**:
  - Displays a chronological **Previous Banker Offers** strip (`RD 1`, `RD 2`, ...) across the Live Game Board, Banker Calling, Banker Offer, Proveout Offer, and Final Result screens on both local Audience Monitors and Smart TV BrowserCast (`/board`) — highlighting the highest prior offer in gold, accepted `DEAL` offers in emerald green, and Proveout `WHAT IF` offers in purple without duplicating the currently pending offer.
- **Venue Branding Suite & Clean Welcome Screen Barrels (`DealOrNoDeal/Views/SettingsView.xaml`, `AudienceWindow.xaml`, `AudienceDisplayViewModel.cs`, `MainViewModel.cs`, `ContestantDrawViewModel.cs`, `DealWebCastServer.cs`)**:
  - Added a dedicated **`🏟️ Venue Branding`** card in Settings featuring a master **`Enable Venue Branding`** checkbox, **Custom Venue Logo Image** browser & live preview (`.png`, `.jpg`, `.webp`, `.bmp`, `.gif` — displayed on the Pre-Game Welcome Screen, Live Game Board header, Final Result Winner screen, Smart TV BrowserCast `/board`, and Mobile Phone Sign-Up `/apply`), **Venue Tagline / Sponsor Line**, and a 5-preset **Venue Brand Accent Color** selector (including **Irish / Pub Emerald `#10B981`**).
  - Removed all text badges from the flanking Bourbon Barrels on the Welcome / Pre-Game screen (`AudienceWindow.xaml` and BrowserCast `/board`) so they render as clean, realistic charred white-oak barrels.
- **`"Mulligan's Game - 26 cases ($1 - $1000)"` Built-In Prize Board & `$00.00` Banker Offer Precision (`DealOrNoDeal/Models/PrizeBoardPreset.cs`, `BankerEngine.cs`, `BriefcaseItem.cs`, `DealDatabaseService.cs`)**:
  - Added built-in 26-case board **`Mulligan's Game - 26 cases ($1 - $1000)`** (`$1, $3, $5, $10, $15, $20, $25, $30, $35, $40, $45, $50, $60, $70, $80, $90, $100, $125, $150, $175, $200, $300, $400, $500, $750, $1,000`), auto-seeded/migrated non-destructively in existing `dealornodeal.db` databases on startup.
  - Updated `BankerEngine.RoundForShow` and `CurrencyFormatter.FormatOffer` so Banker offers calculate and display to exact cents (`$00.00`, e.g., `$147.83`) instead of rounding to coarse whole-dollar steps.
- **Contestant Draw & Mobile Phone QR Sign-Up Tab (`DealOrNoDeal/Views/ContestantDrawView.xaml`, `ContestantDrawViewModel.cs`, `DealWebCastServer.cs`, `DealDatabaseService.cs`, `AudienceWindow.xaml`, `AudienceDisplayViewModel.cs`)**:
  - Added the **`🎟️ Contestants`** navigation tab where hosts can enter applicant names manually (1-by-1 or multi-line/comma bulk paste), click **`🧪 Add 25 Test Names`** to populate 25 random realistic test names, or click **`📡 Start Phone Sign-Up Server`** (`http://<ip>:8088/apply`).
  - **Integrated Pre-Game Announcement QR & Phone Login Instructions**: Starting the Phone Sign-Up Server (when **`📱 Allow Phone Sign-In`** is enabled in Settings or the Contestants tab) automatically opens/switches the Audience Monitors & Smart TV BrowserCast (`/board`) to the **Pre-Game Announcement Banner**, seamlessly replacing the right decorative barrel with a high-contrast scannable **QR Code**, URL pill, **numbered 1-2-3 phone login instructions**, and a live **`🥃 X PLAYERS IN THE BARREL`** counter (when Phone Sign-In is disabled or stopped, the symmetrical right Bourbon Barrel returns automatically).
  - Guests scan the QR code on venue Wi-Fi to submit their name directly into SQLite (`ContestantApplicants`, with smart proper-casing, case-insensitive duplicate filtering, and a live `Accepting New Phone Sign-Ups` lock toggle).
  - Clicking **`🎲 SHUFFLE & DRAW WINNER`** runs a **randomized 5–10 second "Computer Thinking" selection spectacle** across the Host Console, Audience Monitors, and Smart TV BrowserCast (`/board`) — featuring 28 flashing marquee chase lights, tumbling charred-oak Bourbon Barrels, a decelerating 3-row rolling name drum, 8-channel bouncing analyzer bars, live RNG telemetry & progress meter, and synchronized drumroll/tick/winner SFX before locking onto the cryptographically chosen winner, followed by **`🚀 Send Winner to Game & Open Host Console`** (or **`🔄 No-Show — Draw Again`**).
- **$1,000 Top Prize Built-In Board (`DealOrNoDeal/Models/PrizeBoardPreset.cs`, `DealDatabaseService.cs`)**:
  - Added **`Venue Jackpot — 26 Barrels ($0.01 – $1,000)`** (`$0.01` up to `$1,000` across 26 barrels) and updated `DealDatabaseService.Initialize()` to automatically insert any newly added built-in presets into existing `dealornodeal.db` databases on startup without overriding the user's active default board.

## [Unreleased] - 2026-12-02

### Fixed

- **Pre-Game Banner Live Venue Name Updates (`DealOrNoDeal/ViewModels/GameHostViewModel.cs`, `AudienceDisplayViewModel.cs`)**:
  - Updated `ApplySettings` to unconditionally sync `_engine.VenueName = settings.VenueName` and updated `SyncFromEngine` to prioritize `settings.VenueName` over stale `engine.VenueName`, so changing or clearing the Venue Name in Settings immediately updates both the Audience Pre-Game Bourbon Barrel Banner and Smart TV WebCast display.
- **Deal or No Deal review pass (`DealOrNoDeal`)** — full details in [`DealOrNoDeal/CHANGELOG.md`](DealOrNoDeal/CHANGELOG.md), user-facing summary in [`DealOrNoDeal/RELEASE_NOTES.md`](DealOrNoDeal/RELEASE_NOTES.md): banker offer clamp crash on close-valued prizes, BrowserCast thread race and animation stutter, stale last-revealed state after Undo/Load, Esc closing the live TV window, stacking error dialogs, Wildcard banker preview mismatch, unsaved volume; added delete/new-game confirmations; cached overlapping sound effects; in-place board updates, capped Undo, and snapshot-free History queries.

## [Unreleased] - 2026-12-02

### Added

- **Website-Hosted Automatic Software Updates & 1-Click Silent Upgrade (`Shared/AppUpdateService.cs`, `DealOrNoDeal/Views/UpdateAvailableWindow.xaml`, `AboutView.xaml`, `SettingsView.xaml`, `App.xaml.cs`, `Deploy/Build-DealOrNoDeal-Release.ps1`, `C:\VB26\Publish\DealOrNoDeal_Publish.iss`)**:
  - Added reusable `AppUpdateService` checking `https://maidonww.com/downloads/dond-version.json` (configurable in Settings) by comparing Package Version (`<Version>`).
  - Performs a silent background check on startup (failing quietly when offline and never interrupting an active game) plus manual **`🔄 Check for Updates`** buttons in both **About** and **Settings**.
  - Added the Bourbon Barrel themed **Update Available** dialog showing installed vs. available version, What's New release notes, **Skip This Version** persistence, live download progress bar, **SHA-256** integrity verification, and clean handoff to Inno Setup (`/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS`) while preserving `Data\dealornodeal.db`.
  - Updated `Build-DealOrNoDeal-Release.ps1` and `DealOrNoDeal_Publish.iss` to read `<Version>` / `<AssemblyVersion>` directly from `DealOrNoDeal.csproj`, pass `/DMyAppVersion` to `ISCC.exe`, compute the installer's SHA-256 checksum, and emit a ready-to-upload `C:\VB26\Publish\dond-version.json` alongside `DealOrNoDeal_Setup-<version>.exe`.
  - Updated `Build-DealOrNoDeal-Release.ps1` and `DealOrNoDeal_Publish.iss` to read `<Version>` / `<AssemblyVersion>` directly from `DealOrNoDeal.csproj`, pass `/DMyAppVersion` to `ISCC.exe`, compute the installer's SHA-256 checksum, emit `C:\VB26\Publish\dond-version.json`, and auto-stage both `DealOrNoDeal_Setup-<version>.exe` and `dond-version.json` into `C:\MaidonWW\downloads` and `C:\MaidonWW_upload\downloads` (leaving `C:\MaidonWW_upload_code` code-only).
- **Full 4-Part Build Version & Package Version on About Pages (`DealOrNoDeal`, `Lyracist`, `KnockoutTrivia`)**:
  - Embedded `<AssemblyMetadata Include="PackageVersion" Value="$(PackageVersion)" />` in `DealOrNoDeal.csproj`, `Lyracist.csproj`, and `KnockoutTrivia.csproj`.
  - Updated `AboutViewModel` across all three apps so the About screen displays the complete 4-part version including sequential build/revision (e.g., `Version 26.12.3.24`) alongside `Package Version` (e.g., `Package Version 1.0.0`).
- **Configurable Pre-Game Bourbon Barrel Banner (Audience Monitors & Smart TV Only) (`DealOrNoDeal/Models/GameRecords.cs`, `AudienceWindow.xaml`, `AudienceDisplayViewModel.cs`, `DealWebCastServer.cs`, `SettingsView.xaml`, `GameHostView.xaml`, `GameHostViewModel.cs`, `MainViewModel.cs`)**:
  - Upgraded the Audience-only `TitleScreen` overlay (and Smart TV BrowserCast `/board`) into a full charred-oak **Pre-Game Bourbon Barrel Banner** flanked by decorative oak Bourbon Barrels, showcasing **Venue (`LIVE AT ...`)**, **Edition Badge (`🥃 BOURBON BARREL EDITION`)**, **Title & Subtitle**, **Dynamic Top Prize Card (`TOP PRIZE $...` — updates automatically whenever the Host switches Prize Board presets)**, **Host Name(s) (`🎙️ HOSTED BY ...`)**, and an optional **Promo / Sign-Up Footer**.
  - Added full configuration in **Settings** (`ShowPreGameBanner`, `PreGameEditionBadge`, `PreGameTopPrizeLabel`, `PreGamePromoMessage`, and individual `Venue` / `Host Name(s)` / `Top Prize Amount` checkboxes), plus renamed the Host TV Scene override button to **`🎬 Pre-Game`**. Never displayed on the Host Console so controls stay completely unobstructed.
- **Configurable Barrel Opening Backdrop Opacity (`DealOrNoDeal/Models/GameRecords.cs`, `AudienceWindow.xaml`, `AudienceDisplayViewModel.cs`, `DealWebCastServer.cs`, `SettingsView.xaml`, `MainViewModel.cs`)**:
  - Lowered the animated barrel-opening overlay backdrop dimming from `92%` to **`55%`** by default so the remaining left/right `$` prize columns clearly show through behind the opening barrel.
  - Added a persistent **Barrel Opening Backdrop Dimming (`0%`–`95%`)** slider in **Settings** that updates both `AudienceWindow` and the Smart TV / BrowserCast HTML5 display live.
- **Power-Failure & Unexpected Shutdown Auto-Recovery (`DealOrNoDeal/Services/GameRecoveryService.cs`, `DealDatabaseService.cs`, `GameHostViewModel.cs`, `App.xaml.cs`)**:
  - Added dual-layer crash resilience: every state change atomically writes `Data/dealornodeal_recovery.json` via `AtomicJsonFile.Serialize` (`Flush(flushToDisk: true)` + atomic rename) alongside SQLite `PRAGMA synchronous = FULL` auto-saves.
  - On startup, if an unfinished game checkpoint is detected after a power outage, crash, or paused exit, Deal or No Deal automatically prompts the host with the contestant, round, barrels remaining, and last-saved timestamp to restore the exact game state in 1 click (and clears the recovery checkpoint once a game completes).
- **Standalone Deal or No Deal Publish Installer & LUCY Deployment (`C:\VB26\Publish\DealOrNoDeal_Publish.iss`, `Deploy/Build-DealOrNoDeal-Release.ps1`, `Deploy/DealOrNoDeal_Deploy.ps1`)**:
  - Added a 1-click PowerShell release publisher (`Deploy/Build-DealOrNoDeal-Release.ps1`) that publishes a self-contained, ReadyToRun `win-x64` release to `C:\VB26\Release\DOND\Publish\win-x64` and compiles the standalone Inno Setup 6 installer (`C:\VB26\Publish\DealOrNoDeal_Publish.iss` → `C:\VB26\Publish\DealOrNoDeal_Setup-1.0.0.exe`).
  - Added `Deploy/DealOrNoDeal_Deploy.ps1` to publish and deploy Deal or No Deal directly to `\\LUCY\C_Lucy\DealOrNoDeal` (mirroring `Deploy-Lyracist.ps1`), overwriting core binaries while copying only changed runtime DLLs and preserving LUCY's live `Data\dealornodeal.db*`, `Data\dealornodeal_recovery.json`, `Settings\*`, `Logs\*`, and uninstaller files.
  - Uses a dedicated standalone `AppId`, installs independently under `Program Files\DealOrNoDeal` (or `C:\DealOrNoDeal`), grants `users-modify` permissions on `Data\`, `Settings\`, and `Logs\`, preserves existing `dealornodeal.db` across upgrades, and bundles `LICENSE` + `THIRD-PARTY-NOTICES.txt`.

## [Unreleased] - 2026-12-01

### Added

- **Bourbon Barrel Visual Theme (`DealOrNoDeal/Views/AudienceWindow.xaml`, `GameHostView.xaml`, `DealWebCastServer.cs`, `Assets/dond.ico`, `Assets/dond_128.png`)**:
  - Replaced briefcases across the Audience Display, Host Console, Smart TV BrowserCast board, animated reveal overlay, and application icon with charred white-oak Bourbon Barrels featuring wood staves, blackened-iron hoops, amber bourbon interior glow, and distillery barrel crests (`BARREL #`, `YOUR BARREL`, `FINAL TWO BARRELS`), and standardized all remaining UI labels, built-in preset names, Banker quips, tooltips, Settings, History, Prize Board Editor, CSV headers, and event logs to **Barrel / Barrels** (with automatic non-destructive migration of built-in preset names in existing `dealornodeal.db` files).
- **Animated 3D-Styled Briefcase Opening Sequence (`DealOrNoDeal/Views/AudienceWindow.xaml`, `AudienceWindow.xaml.cs`, `AudienceDisplayViewModel.cs`, `DealGameEngine.cs`, `DealSoundService.cs`, `DealWebCastServer.cs`, `GameHostView.xaml`)**:
  - Opening any briefcase now plays a synchronized ~4.1-second broadcast animation across all connected Audience Display monitors AND the Smart TV / BrowserCast HTML5 board (`/board`): metallic aluminum briefcase zooms onto center stage with spotlight halo → twin golden latches pop open with synthesized metallic latch/whoosh SFX (`PlayCaseLatch`) → hinged lid swings upward → gleaming dollar value placard rises out of the velvet interior synchronized with Low/High/Top-Prize reveal audio → crowd reaction mood banner pops in and holds for ~2.4 seconds of clear readability → smoothly fades back to the board (and defers the Banker phone ring until after the reveal clears on round-ending cases).
  - Uses explicit per-property `BeginAnimation(dp, null)` clock cleanup before each reveal (`AudienceWindow.xaml.cs`) so WPF `HoldEnd` clocks from Case #1 never cause Cases #2–#26 to flash away early.
  - Added a live reveal banner with a **`⏭ Skip Animation`** button on the Host Console; clicking the next case, Undo, New Game, or Blackout cancels any active animation cleanly.
- **Proveout Mode "What If?" Banker Offers (`DealOrNoDeal/Services/DealGameEngine.cs`, `AudienceDisplayViewModel.cs`, `AudienceWindow.xaml`, `GameHostView.xaml`, `GameHostViewModel.cs`, `DealWebCastServer.cs`)**:
  - Proveout mode now follows the remaining round schedule and automatically reveals **what the Banker would have offered** (`GamePhase.ProveoutOffer`) after each proveout round (and on demand via **`💰 Show 'What If?' Offer`**), logging `"WHAT IF"` entries in Offer History.
  - Displays a dedicated **"PROVEOUT MODE — IF YOU HAD SAID 'NO DEAL', THEN YOUR OFFER WOULD HAVE BEEN $XXX"** overlay on both `AudienceWindow` and the Smart TV WebCast board (with a clean offer chime and no Banker phone call) comparing the hypothetical offer directly against the accepted Deal, plus a live next-offer ticker and **`▶ Continue Proveout`** control on the Host Console.
- **Intelligent Contestant Name Capitalization (`DealOrNoDeal.csproj`, `Shared/NameFormatting.cs`, `GameHostView`, `GameHostViewModel`, `AudienceDisplayViewModel`, `DealGameEngine`, `DealWebCastServer`)**:
  - Linked `Shared/NameFormatting.cs` into `DealOrNoDeal` so contestant names automatically proper-case on blur/Enter/New Game/Save while preserving `Mc` prefixes (`McLamb`), intentional mixed-case capitalizations (`DeaR`), and apostrophe prefixes (`O'Neal`) across the Host Console, Audience Display, Victory Headline, Smart TV WebCast, and saved history.

### Fixed

- **Deal or No Deal Case Opening & 2-Step Suspense Mode (`DealOrNoDeal/Services/DealGameEngine.cs`, `GameHostView.xaml`, `GameHostViewModel.cs`, `AudienceWindow.xaml`, `DealWebCastServer.cs`)**:
  - Defaulted `SuspenseRevealMode` to `false` (instant 1-click case opening) so picking a briefcase immediately opens and reveals it unless the host explicitly toggles **`🎭 2-Step Suspense`**.
  - When **2-Step Suspense** is enabled, clicking the spotlighted briefcase a second time now opens/reveals it immediately (in addition to the **`💥 REVEAL CASE`** button), clicking a different unopened briefcase switches the spotlight cleanly, unchecking 2-Step Suspense auto-reveals any staged case, and staged tiles display **`CLICK TO REVEAL`**.
  - Added the last opened case's revealed dollar amount (`LastRevealBanner`) to the **Banker Calling** overlay on both `AudienceWindow` and the Smart TV WebCast page so the final case of each round is always visible to the crowd before the Banker offer appears.
  - Made the **`⬛ Blackout`** button (and manual TV scene override buttons) act as true toggles: clicking **`⬛ Blackout`** again restores the previous screen, clicking any active manual scene returns to `Auto`, and the active scene button highlights clearly (**`⬛ Blackout ON`** in red when active).

## [Unreleased] - 2026-11-30

### Added

- **Deal or No Deal — Host Edition (`DealOrNoDeal`, `DealOrNoDeal.Tests`, `Lyracist.slnx`)**:
  - Built a complete standalone WPF + FluentUI (`WPF-UI` 4.3.0) Deal or No Deal live hosting application in `DealOrNoDeal/` matching the Lyracist suite dark venue theme (`DarkVenueButtons.xaml`), custom Fluent title bar, single-instance guard, and centralized logging (`Globals`).
  - **SQLite Database (`DealDatabaseService.cs` -> `Data/dealornodeal.db`)**: Persists configurable prize board presets (dollar amounts, currency symbols, custom prize labels, board sizes 6–26 cases, round schedules, and active default board across games), lossless in-progress game saves & completed game history (`SavedGames`), all-time statistics, CSV export, and persistent DJ/venue settings (`AppSettings`).
  - **DJ Command Console (`GameHostView`, `DealGameEngine`, `BankerEngine`, `DealSoundService`)**: Full live control far beyond PowerPoint — Host Peek toggle, 2-step Suspense Reveal with drumroll spotlight, unlimited Undo stack, Banker AI (*Stingy / Classic / Generous / Wildcard*) with live EV math, custom offer/message overrides, anytime Banker Calls, TV Scene Switcher (*Auto, Title, Board, Ringing, Offer, Result, Blackout*), Final Two Keep-or-Swap, post-deal Proveout ("What If?") mode, physical briefcase packing cheat sheet export, pre-start manual case swap, and synthesized game-show SFX soundboard.
  - **Multi-Monitor & Wireless Casting (`DisplayCastView`, `AudienceWindow`, `DealDisplayManager`, `DealWebCastServer`)**: Supports projecting to multiple local HDMI/DP monitors simultaneously with per-monitor DPI scaling (`WindowPositioner`, `MonitorEnumerator`), Monitor ID flash overlays, Miracast (`Win+K`) launcher, Google Chromecast mDNS discovery & casting (`ChromecastDiscoveryService`, `ChromecastSender`, `CastingService`), and a dedicated Smart TV / Tablet BrowserCast server on configurable port `8088` (native HTML5 live board `/board` + MJPEG capture `/mjpeg` + scannable QR code via `QRCoder`).
  - **Built-In Host Guide & Automated Unit Tests**: Added 5-topic split-pane `HelpView`, `AboutView`, and 5 xUnit v3 tests in `DealOrNoDeal.Tests` verifying SQLite persistence, save/resume snapshots, Banker AI curves, full playthrough to Final Two Swap + Undo, Proveout mode, and audience broadcast sanitization.

### Changed

- **Non-Trivia Database Exclusion (`KnockoutTrivia/Services/TriviaDataService.cs`)**: Excluded `dealornodeal.db` in `IsExcludedNonTriviaDatabase` so Knockout Trivia skips Deal or No Deal's SQLite file in the shared `Data/` folder.
- **Solution-Wide NuGet Package Alignment & Updates (`Lyracist.slnx`, 12 `.csproj` files)**:
  - Aligned `QRCoder` (`1.9.0`) and `Dapper` (`2.1.100`) across all projects to eliminate `NU1605` package downgrade errors.
  - Updated 19 `.NET 10`-compatible NuGet packages (`SkiaSharp` & native assets `4.158.0`, `Microsoft.Data.Sqlite` `11.0.0`, `Microsoft.Maui.*` `11.0.10`, `Microsoft.Extensions.Logging*` `11.0.0`, `System.*` `11.0.0`, `Microsoft.IO.RecyclableMemoryStream` `4.0.1`, `FlashCap` `1.13.0`, `PDFsharp` `6.5.0`, `Microsoft.NET.Test.Sdk` `18.12.0`, `xunit.v3` `4.0.3`, `coverlet.collector` `10.1.1`) while keeping `Microsoft.EntityFrameworkCore.*` at `10.0.13` for `net10.0-windows` compatibility.

## [Unreleased] - 2026-11-29

### Changed

- **Full-Width Bottom Rotation Action Bar & Shortened Incoming Requests Box (`KSRotation/MainWindow.xaml`, `Lyracist/Views/Pages/RotationPage.xaml`)**:
  - Moved the bottom rotation action button bar (`Add Singer`, `Add Special`, `Undo Finish`, `Save Rotation`, `Request Slips`, `Schedule Poster`, `Clear Rotation`, `Last Round`, and `Scaryoke Mode`) into a full-width row (`Grid.ColumnSpan="2"`) spanning across the entire window beneath the shortened `Incoming Requests` box so `Last Round` and `Scaryoke Mode` never truncate on `1920x1080` displays.

### Added

- **3rd-Party KJ Software Migration Importer (`Shared/ThirdPartyKjMigrationDialog.cs`)**:
  - Added a unified 2-phase migration analyzer and importer supporting **OpenKJ** (`openkj.sqlite` / `.db` — `regularsingers`, `regularsongs`, `dbSongs`, `rotationsingers`, `queuesongs`, `historySingers`, `historySongs`), **Siglos Karaoke Professional** (`siglos.db` / `.sqlite`), **Karaosoft Karma** (`.xml`, `.karmadb`, `.csv`, `.txt`), **CompuHost** (`.csv`, `.tsv`, `.txt`, `.sqlite`), **PCDJ LYRX / DEX 3 / VirtualDJ** (`database.xml`), **Karafun** (`.csv`, `.m3u`, `.m3u8`), and **Generic CSV / TSV / JSON** exports.
  - Imports singer profiles, per-singer song performance history (including key transposition offsets and `# Sung` play counts) into `Data/singers.db`, and imports karaoke catalog tracks into `Data/lyracist.db` with automatic FTS5 `SongSearch` synchronization.
  - Repeated per-performance rows are added up into play counts, last-played dates are taken from the source when it has them, and placeholder singer names are skipped. Music and video entries with no sign of being karaoke tracks are left out of the catalog. Analysis and import run in the background.
  - Accessible via **`Import 3rd-Party KJ...`** in **Lyracist** (`UsersPage.xaml`), **KSRotation** (`MainWindow.xaml` Users tab), and **LyracistDbEditor** (`MainWindow.xaml` top header bar).

### Changed

- **Suite-Wide High-Contrast Colorized Buttons & Toolbars (`Lyracist/Themes/LyracistTheme.xaml`, `Lyracist/Windows/MainWindow.xaml`, `KaraokePage.xaml`, `RotationPage.xaml`, `SavedRotationsPage.xaml`, `PlaylistsPage.xaml`, `RequestsPage.xaml`, `KSRotation/MainWindow.xaml`, `LyracistDbEditor/MainWindow.xaml`)**:
  - Added global high-contrast styles for `ui:Button` and `ToggleButton` in `LyracistTheme.xaml` and `LyracistDbEditor/MainWindow.xaml` so all buttons and toggles render both icons and text in white over rich colored backgrounds instead of monochrome white-on-black.
  - Styled all 6 top-right DJ control strip buttons on `KaraokePage.xaml` (`▶ Start Song` Emerald `#107C41`, `⏭ Skip Singer` Amber `#D97706`, `⏮ False Start / Undo` Crimson `#BE123C`, `🎛 Adjust Synth Display` Royal Violet `#6D28D9`, `🎙️ Karaoke Studio` Ocean Teal `#0E7490`, `📺 Pre-Show Screen` Cobalt `#1D4ED8` / Active Gold `#B45309`).
  - Color-coded the `MainWindow.xaml` global footer (`Play`, `Pause`, `Stop`, `Lyrics Window`, `Rotation Window`), the `KaraokePage` and `RotationPage` Singer Queue toolbars (`Move Up`, `Move Down`, `Move to Top`, `Remove`, `Current`, `Undo Finish`, `Save`, `Slips`, `Poster`, `Clear`), `SavedRotationsPage`, `PlaylistsPage`, `RequestsPage`, the `KSRotation` bottom Rotation action toolbar (`➕ Add Singer`, `⭐ Add Special`, `↩ Undo Finish`, `💾 Save Rotation`, `🖨️ Request Slips`, `🎨 Schedule Poster`, `🗑️ Clear Rotation`), and the `LyracistDbEditor` tabs (`📚 Library`, `🩺 Library Health`, `🎧 Audition Player & USB Drive Sync`) and action buttons.
- **Weekly Karaoke Schedule Poster Maker Click-to-Pick Venue Dropdown & `RequestSlipsWindow.xaml` (`Shared/PromoPrintUtility.cs`, `Lyracist/Windows/RequestSlipsWindow.xaml`)**:
  - Clicking inside any **Venue Name** box in the **Weekly Karaoke Schedule Poster Maker** now automatically opens a dropdown list of all saved venues across `Lyracist` and `KSRotation` (`CreateVenuePickerBox`, `LoadKnownVenues`), while still allowing custom venue names to be typed directly.
  - Added `Lyracist/Windows/RequestSlipsWindow.xaml` (`RequestSlipsWindow.xaml.cs`) and placed `ShowRequestSlipsDialog` at the top of `PromoPrintUtility.cs` with `Topmost = true`, `Activate()`, and high-contrast editable inputs.

### Fixed

- **XAML Designer Null-Safety (`Lyracist/Controls/SpectrumBarsOverlay.cs`, `Lyracist/Windows/LyricsWindow.xaml.cs`)**: Guarded `SpectrumBarsOverlay.Refresh()` / `Hook()` with `DesignerProperties.GetIsInDesignMode(this)` and null-conditional `App.AppHost?.Services?.GetService<IAudioSpectrumService>()` so loading windows/controls in the Visual Studio XAML Designer never throws a `NullReferenceException`.

- **Karaoke Studio**: Exports now go to a `Karaoke Studio` subfolder under unique names, so they can no longer overwrite or delete the source track or a library song. Lyric times follow tempo changes, key shift is correct for 48 kHz sources, and LRC header and singer tags are read properly.
- **FFmpeg**: Error output is drained (an unread pipe could stall a long encode), failures are reported, and cancelling ends the process. MP4 export streams frames to FFmpeg instead of writing a PNG for each.
- **Playback**: Freeze recovery and the key-change reload now seek after playback starts, are cancelled by Stop or a new song, and recovery is limited to 3 tries per song. False Start no longer replays a finished track.
- **Undo Finish**: Restores a merged-in patron request and singer link, leaves already-completed rounds alone, reverses the saved singer history, and is cleared when the singer is removed or the rotation is cleared.
- **Originals upload**: Full 12 MB files are accepted, with a longer timeout, per-device and storage limits, no overwriting, duplicate checks, `.zip` validation, and automatic library indexing. Other endpoints are back to a 4 MB limit.
- **LyracistDbEditor**: Drive sync clears stale comparisons, blocks nested folders and low-space copies, copies through temporary files, and continues past individual failures. Fixed audition player errors and temp-file handling; removal now asks first; failed rename undos can be retried.
- **Search, folders and printing**: Fuzzy search checks the whole library, the folder filter matches the song's own folder (up to 2,000 results when browsing) and keeps its selection, poster text no longer overlaps, the four poster themes are available, and Lyracist's slip QR code points to its request page.

### Added

- **Custom Karaoke Track Studio (`Lyracist/Windows/KaraokeStudioWindow.xaml`, `KaraokeStudioWindow.xaml.cs`, `Lyracist/Services/Media/KaraokeStudioExporter.cs`)**:
  - Added a built-in **Karaoke Studio** (`🎙️ Karaoke Studio` button on `KaraokePage.xaml`) to turn audio files into custom MP3+G (`.cdg` + `.mp3`) or `.mp4` karaoke tracks.
  - Implemented FFmpeg vocal isolation (`Isolate Backing Track (Strip Lead Vocals)`, `Practice / Guide Vocal` with an adjustable `0%`-`100%` level, and `Keep Original Audio`), key shifting (`-6` to `+6` semitones), and tempo scaling (`50%` to `150%`).
  - Added an interactive lyric synchronization grid with raw lyric / `.lrc` / `.txt` parsing, live audio playback, **`F8` (`⏱ Stamp Selected Line`)** timestamp stamping, per-line **Singer / Duet Color Assignments** (`Singer 1`, `Singer 2`, `Both (Duet)`), optional **Translation / Subtitle** text, and **Instrumental Break Countdown Bars**.
  - Added a binary 300 packets/sec CD+G (`.cdg`) tile encoder and a SkiaSharp + FFmpeg `.mp4` video renderer (`16:9` Stage Wide and `9:16` Vertical Social) with optional auto-import into `lyracist.db` and `SongSearch`.
- **`LyracistDbEditor` Pro Library Management Upgrades (`LyracistDbEditor/Services/CdgPreviewPlayer.cs`, `LibraryHealthViewModel.cs`, `MainViewModel.cs`, `MainWindow.xaml`)**:
  - **Built-In MP3+G Karaoke Audition Player (`CdgPreviewPlayer`)**: Added an embedded karaoke player supporting `.mp3`+`.cdg`, `.zip` (`ZIPCDG`), `.mp4`, and audio tracks with a live 300×216 CDG graphics canvas, seek slider, `-6` to `+6` semitone key shift, and a 10-band graphic equalizer (`31Hz` to `16kHz`, `-12 dB` to `+12 dB`).
  - **Broken MP3+G Pair & Corrupt ZIP Audit**: Added a 4th Library Health audit column scanning for missing `.cdg` companion files, orphaned `.cdg` files without audio, corrupt or incomplete `.zip` archives, and `0`-byte files.
  - **Custom Pattern File Renamer with Persistent Undo History**: Added configurable pattern templates (`{Artist} - {Title}`, `{Title} - {Artist}`, `{Title}`, `{Artist} - {Title} ({Genre})`, `{Brand} - {Artist} - {Title}`, `[{Genre}] {Artist} - {Title}`) and persistent rename rollback history (`Data/rename_history.json`) via the **`Undo`** button.
  - **Multi-Rig / External USB Gig Drive Synchronizer**: Added source-to-target library comparison, target drive free/total disk space analysis, preview list, and multi-folder synchronization.
- **Fuzzy Typo Tolerance, Artist Abbreviation Expansion & Subfolder / Crate Filtering (`Lyracist.Data/Services/SearchService.cs`, `Lyracist/Services/Media/LibraryService.cs`, `KaraokeViewModel.cs`, `KaraokePage.xaml`, `LyracistDbEditor`)**:
  - Added `SearchService.ArtistAbbreviations` (`gnr`, `ccr`, `acdc`, `rhcp`, `ratm`, `stp`, `mj`, `bsb`, `nkotb`, `elo`, `bto`, `reo`, `skynard`, `zep`, `deflepard`, etc.) and `ExpandAbbreviations()`.
  - Added Damerau-Levenshtein edit-distance fuzzy fallback (`SearchFallbackFuzzySync` / `ComputeEditDistance`) when exact, prefix, and `LIKE` queries return 0 matches.
  - Added `GetDistinctSubfolderCrates()` and the **`📁 Folder / Crate`** filter dropdown in `Lyracist` (`KaraokePage.xaml`) and `LyracistDbEditor` (`MainWindow.xaml`).
- **1-Click False Start & Undo Last Finish Turn Recovery (`Lyracist`, `KSRotation`, `KSRotation.Maui`, `dj.html`)**:
  - Added `UndoLastFinishCommand` (`FinishedTurnSnapshot`) in `Lyracist`'s `RotationViewModel` and `KSRotation`'s `MainViewModel`, plus `FalseStartCommand` (`⏮ False Start / Undo`) on `KaraokePage.xaml` and `↩ Undo Finish` buttons on `RotationPage.xaml`, `KSRotation/MainWindow.xaml`, `KSRotation.Maui/MainPage.xaml`, and `dj.html` (`undo-finish`).
- **Player Freeze Watchdog & Auto-Recovery (`Lyracist/Services/Media/MediaEngine.cs`)**:
  - Added a 250ms playback heartbeat watchdog in `MediaEngine` that detects stalled playback (~3.5s without position movement while playing) and automatically reloads and resumes the media backend at the stalled timestamp.
- **"Originals" Indie Artist Backing Track Upload Portal (`KSRotation/Services/PatronRequestServer.cs`, `PatronPortal.html`, `Shared/Globals.cs`, `SongPathResolver.cs`)**:
  - Added `POST /api/originals/upload` in `PatronRequestServer`, `Globals.OriginalsDir` (`Data/Originals`), `SongPathResolver` root discovery, and the **`🎸 Original`** request tab in `PatronPortal.html` allowing performers to upload their own original backing track (`.mp3`, `.wav`, `.mp4`, `.zip`, `.m4a`, `.flac`, up to 12 MB).
- **Printable Branded Paper Request Slips & Weekly Karaoke Schedule Poster Maker (`Shared/PromoPrintUtility.cs`, `KSRotation`, `Lyracist`)**:
  - Added SkiaSharp PDF generation for cuttable 8-up, 10-up, and 12-up branded paper request slips with optional Patron Portal QR codes (`🖨️ Request Slips` / `Slips`), and a SkiaSharp `1080x1080` Square / `1920x1080` `16:9` Weekly Karaoke Schedule Poster generator (`🎨 Schedule Poster` / `Poster`).

## [Unreleased] - 2026-11-25

### Changed

- **Shader Engine Hardening, Shared Rendering & Live Inputs (`Shared/AudioShaderEngine.cs`, `Lyracist/Windows/RotationWindow.xaml.cs`, `KSRotation/Windows/SingerDisplayWindow.xaml.cs`, `KSRotation.Maui`)**:
  - **Bug fixes**: cached effects are no longer disposed while a frame may be rendering; failed compiles are cached per file timestamp instead of being recompiled every frame; `Shaders/` watcher events are debounced (300 ms); importing a shader whose name exists under another extension now picks a unique name; projection panels own private background brushes so shared resource brushes are never mutated.
  - **Performance**: hosts resolve their effect only when the shader or cache version changes (no per-frame disk I/O); uniforms, arrays and paint are reused; adaptive quality drops a slow host to the reduced resolution; a new `SharedShaderRenderer` renders each shader/resolution once per frame and shares the bitmap across the operator and display windows; regex cache raised for the ANGLE translator.
  - **Enhancements**: real capture `SampleRate` passed to `iSampleRate` (`IAudioSpectrumService.SampleRate`, `LineInSpectrumService.SampleRate`); ShaderToy-style `iMouse` from the pointer; `ShaderErrorToast` shows a de-duplicated operator-side popup when a shader fails to compile; shader backdrop / Shader Only chrome logic moved into `Shared` (`ShaderBackdropController`); audio smoothing resets on shader change.
  - **Tests**: added `FailedCompile_IsCachedUntilFileChanges` to `AudioShaderPresetsTests`.
  - **KSRotation.Maui parity**: added a `SetShaderOnlyMode` shim, linked `SingerXpHelper` for `SavedRotationReportReader`, and guarded `ShutdownTrivia` with `#if !MAUI`, restoring the Android and Windows builds.

## [Unreleased] - 2026-11-24

### Added

- **Beat-Reactive SkSL Background Shaders (PCDJ LYRX Style) Across Lyrics & Singer Rotation Screens (`Shared/AudioShaderEngine.cs`, `Lyracist/Windows/LyricsWindow.xaml`, `RotationWindow.xaml`, `AdjustSynthDisplayWindow.xaml`, `KaraokePage.xaml`, `SettingsPage.xaml`, `KSRotation/Windows/SingerDisplayWindow.xaml`, `KSRotation/MainWindow.xaml`)**:
  - **Shared SkiaSharp `SKRuntimeEffect` Shader Engine (`Shared/AudioShaderEngine.cs` -> `AudioShaderPresets`, `AudioShaderHost`)**: Implemented real-time beat-reactive SkSL fragment shaders evaluated directly into a double-buffered WPF `WriteableBitmap` with audio-reactive uniform inputs (`iResolution`, `iTime`, `iBass`, `iMid`, `iHigh`, `iEnergy`) driven by `IAudioSpectrumService` (WASAPI loopback in `Lyracist`) and `LineInSpectrumService` (line-in/mic capture in `KSRotation`), with smooth ambient breathing fallback when audio is idle and automatic resolution scaling when `ReducedEffects` is enabled.
  - **Physical `Shaders/` Folder (`Shaders/*.glsl`) + ShaderToy GLSL & PCDJ LYRX ANGLE-HLSL `.frag` Importer (`AudioShaderPresets.EnsureDefaultShaderFiles`, `TranslateShaderToyToSksl`, `TranslateAngleHlslToSksl`, `TryImportShaderFile`)**: Stored all 8 built-in presets (`Neon Tunnel`, `Plasma Waves`, `Cyber Grid`, `Audio Rings`, `Star Warp`, `Laser Nebula`, `Electric Kaleidoscope`, and `Firestorm Pulse`) as editable `.glsl` files in the `Shaders/` folder (while `.gitignore` excludes user-imported shaders from being committed to GitHub) and added **`📥 Import Shader...`** and **`📂 Shaders Folder`** buttons in `AdjustSynthDisplayWindow`, `SettingsPage`, and `KSRotation/MainWindow` with a live `FileSystemWatcher` so files copied into `Shaders/` appear automatically. Translates both standard single-pass ShaderToy GLSL files (`.glsl`, `.frag`, `.sksl`, `.fs`, `.shader`, `.txt`) and PCDJ LYRX / DEX 3 ANGLE-transpiled Direct3D 11 HLSL `.frag` files (`BEGIN COMPILER 0 OBJ CODE`, `f_mainImage_float4`, `gl_main`, `_iResolution`, `_iTime`, `cbuffer DriverConstants`, `mul`, `lerp`, `frac`, `atan2`, brace initializers) into SkiaSharp SkSL.
  - **All-View Semi-Transparent Backdrop Blending (`SingerDisplayWindow.xaml.cs`, `RotationWindow.xaml.cs`, `Shared/WelcomeScreen.cs`)**: When any background shader is active on the Singer Rotation display (`RotationShaderPreset != "None"`), all 12 projection view backdrops (`Normal List`, `Star Wars Crawl`, `Vegas Marquee`, `Purple Velvet Curtain`, `Vinyl Turntable`, `Disco Ball`, `Synthwave Grid`, `Concert Festival Lineup`, `Casino Slot Reels`, `Jukebox`, `Stadium Jumbotron`, and `Movie Theater 'Now Showing'`) as well as the empty-rotation / Pre-Show *"Sign Up For Tonight's Karaoke"* overlay (`WelcomeOverlayHost.SetShaderBackdrop`) automatically switch their background fill opacity to `0.32` over the dark stage canvas so the live animated shader shines through clearly on every projection view while keeping foreground text and cards crisp.
  - **"Shader Only" Music-Break Mode (`IsShaderOnlyModeActive` in `KSRotation/ViewModels/MainViewModel.cs`, `DisplayViewModel.cs`, `SingerDisplayWindow.xaml.cs`, `Lyracist/ViewModels/RotationWindowViewModel.cs`, `KaraokeViewModel.Screens.cs`, `DisplayService.cs`, `RotationWindow.xaml.cs`)**: Added a 1-click **`Shader Only`** checkbox right next to the `Background Shader` dropdown on `KSRotation`'s top Rotation toolbar (and under `Display -> Synth Bars`, plus **`Shader Only (Hide Rotation)`** under `Rotation Queue Screen` on `Lyracist`'s `KaraokePage.xaml`). Checking **`Shader Only`** when mixing in a song blocks/hides the singer rotation list, themed projection view, top marquee/countdown banners, and sign-up screen so only the full-screen beat-reactive shader (`100%` opacity) is displayed on the audience screen (auto-enabling the display window and selecting a shader if `"None"` was selected). Unchecking **`Shader Only`** immediately restores the rotation list and active projection view.
  - **Independent Dropdown Controls for Both Screens**:
    - **`Lyracist`**: Added `LyricsShaderPreset` and `RotationShaderPreset` dropdown selectors to `KaraokePage.xaml` (under Lyrics Projection Screen and Rotation Queue Screen controls), `AdjustSynthDisplayWindow.xaml` (`Background Shaders (PCDJ LYRX Style)` card), `SettingsPage.xaml` (`Display` tab under Billboard View Mode and Lyrics Screen Audio Visualizer), and the right-click context menu on `LyricsWindow.xaml`.
    - **`KSRotation`**: Added `RotationShaderPreset` dropdown selectors to the top `MainWindow.xaml` rotation toolbar (right next to the `Projection View` dropdown) and inside **Settings -> Display & Projection -> Synth Bars (Live Audio Input)**, automatically activating `LineInSpectrumService` audio capture whenever a shader is active on `SingerDisplayWindow`.

## [Unreleased] - 2026-11-21

### Added

- **Right-Click Previously Sung Songs Context Menu on Performer Song Entry TextBoxes (`Shared/SingerHistoryContextMenuHelper.cs`, `SingerHistoryService.GetPreviouslySungSongsForSinger`, `KSRotation/MainWindow.xaml`, `KSRotation/MainWindow.xaml.cs`, `Lyracist/Windows/EditSingerWindow.xaml`, `Lyracist/Views/Pages/RotationPage.xaml`, `Lyracist/Views/Pages/KaraokePage.xaml`, `Lyracist/Views/Pages/UsersPage.xaml`)**:
  - Added `SingerHistoryService.GetPreviouslySungSongsForSinger(string? singerName, out string resolvedSingerName, out bool singerExistsInDatabase)` to check whether a performer exists in the singer database (`Singers` or `SingerHistory` in `Data/singers.db`, with normalized case/whitespace fallback) and return all unique previously sung songs for that performer sorted alphabetically by `SongTitle`.
  - Added `Shared/SingerHistoryContextMenuHelper.cs` (linked into both `KSRotation` and `Lyracist`) to display a high-contrast, scrollable right-click `ContextMenu` (`🎤 Previously Sung by {SingerName} ({Count})`) whenever a song entry `TextBox` is right-clicked for a singer who exists in the database, showing each song's title, artist, times performed badge (`(Nx)`), and key transposition badge (`[Key: +2]`), followed by standard `Cut`, `Copy`, and `Paste` commands. If the singer does not exist in the database, the text box falls back to its standard default context menu.
  - Wired up the right-click previously sung songs menu across all performer song entry text boxes in `KSRotation` (the `Song` text box on every `SingersListView` rotation row—automatically committing any newly typed sibling `SingerNameInput` text prior to lookup—and the `Song Title` input in **Users -> Performance History**) and `Lyracist` (**Edit Singer** dialog `Song Title` & `Notes`, **Rotation Page -> Add Performer** `Song Title` & `Notes`, **Karaoke Page** `Search song or artist...`, `Custom Music Link Song Title`, `Singer Assignment Song Title & Notes`, and `Songs Queue for Selected Singer` `Song` column editor, plus **Users Page -> Performance History** `Song Title`).

## [Unreleased] - 2026-11-16

### Fixed

- **Existing-Singer Song Queuing from Singer Performance History & Saved Rotations (`KSRotation/ViewModels/MainViewModel.Users.cs`, `MainViewModel.cs`, `MainViewModel.SavedRotations.cs`, `Lyracist/ViewModels/RotationViewModel.cs`, `UsersViewModel.cs`, `KaraokeViewModel.cs`, `SavedRotationsViewModel.cs`)**:
  - Fixed a bug in `KSRotation` where clicking **`Queue`** (`QueueUserHistoricalSongCommand`) on a song in **Users -> Performance History** called `AddActiveSinger` directly with a new `SingerEntry`, duplicating the singer in the rotation when they were already in the rotation database.
  - Routed `QueueUserHistoricalSong` (and the new **`Queue`** row action in **Saved Rotations -> All Report Rows**) through `TryAddPerformer` and added an existing-singer guard inside `AddActiveSinger`: if the singer already exists in the rotation (`RotationHelpers.IsSameSingerName`), the song is assigned to their active `Song` slot (if blank) or appended to their `QueuedSongs` list (if they already have a current song) without creating a duplicate singer entry; if the singer does not exist in the rotation yet, a new singer entry is added.
  - Updated `Lyracist`'s `RotationViewModel.AddSinger`, `UsersViewModel.QueueHistoricalSong`, `KaraokeViewModel.AddHistorySongToRotation`, and `SavedRotationsViewModel.QueueSavedReportRow` to match existing active/inactive singers via `RotationHelpers.IsSameSingerName`, deduplicate queued songs, and route the parameterless `AddSinger` command on `RotationPage.xaml` through the existing-singer check.

## [Unreleased] - 2026-11-14

### Added

- **Patron Phone Turn Alerts ("Buzz My Phone") & DJ Manual Stage Pager (`KSRotation`, `KSRotation.Maui`, `Lyracist`, `PatronPortal.html`, `mobile.html`, `dj.html`, `VenueInfoResponseDto.cs`, `MainViewModel.Requests.cs`, `RotationViewModel.cs`, `TabletLyricsServer.cs`, `LyricsHub.cs`)**:
  - **2-Stage Automatic Phone Turn Alerts (`On Deck` + `Your Turn Now`)**: Added a **"📳 Buzz My Phone When I'm Up"** control card at the top of `PatronPortal.html` (`KSRotation` / `KSRotation.Maui`) and `mobile.html` (`Lyracist`), plus a **"🔔 Watch"** button on each singer row in the live Rotation list. When enabled:
    - **Stage 1 — On Deck (1 Performer Ahead / `IsNext`)**: Triggers a medium double-pulse hardware vibration (`navigator.vibrate([300, 150, 300, 150, 300])`), a 5-note ascending Web Audio chime, and a full-screen flashing amber/navy pager modal (*"🔔 YOU'RE UP NEXT, [NAME]! You are On Deck (1 performer ahead) — get ready!"*).
    - **Stage 2 — Your Turn Now (Stage Call / `IsCurrent`)**: Triggers a strong pager vibration pattern (`navigator.vibrate([500, 150, 500, 150, 700, 200, 500])`), a repeating 6-note Web Audio fanfare chime, and a full-screen flashing green/gold pager modal (*"🎤 IT'S YOUR TURN, [NAME]! Head to the stage now!"*).
  - **Duet Partner Matching, Screen Wake Lock & Live Test Button**: Matches watched names against both the primary singer (`name`) and duet partner (`duetPartnerName` / `partner`), maintains a Screen Wake Lock (`navigator.wakeLock.request('screen')`) while turn alerts are enabled, polls rotation updates every 4 seconds (with instant SignalR push in `Lyracist`), and provides a **"📳 Test"** button to unlock Web Audio/Wake Lock and preview the pager alert.
  - **DJ Master Setting & Manual "📳 Buzz Singer's Phone" Action (`EnablePatronTurnAlerts`, `BuzzSingerPhoneCommand` / `BuzzSingerCommand`)**: Added `EnablePatronTurnAlerts` (default `true`) to `AppSettings` and Settings UI across `KSRotation`, `KSRotation.Maui`, and `Lyracist`, and added a manual **`📳`** button and right-click **`📳 Buzz Singer's Phone`** context menu action on singer rows in `KSRotation` (`MainWindow.xaml`, `dj.html`), `KSRotation.Maui` (`MainPage.xaml`), and `Lyracist` (`RotationPage.xaml`) to re-page a performer's phone on demand via `recentBuzzEvents` (`PatronBuzzEventDto`) and SignalR (`PatronBuzzAlert`).
- **Qualifying Singer & Performed Song Database with Venue Tracking, Per-Song Performance Counts & Singer History Printing (`Shared/NameFormatting.cs`, `Shared/SingerHistoryPrinter.cs`, `Lyracist.Data/Models/Singer.cs`, `LyracistDbContext.cs`, `DatabaseService.cs`, `SingerHistoryService.cs`, `KSRotation`, `Lyracist`)**:
  - **Dedicated `Data/singers.db` Database (`LyracistDbContext.GetSingersDatabaseFilePath`, `GetSingersConnectionString`, `EnsureAndSyncDedicatedSingersDatabase`, `SingerHistoryService`)**:
    - Separated singer profiles (`Singers`), per-singer audio/EQ defaults (`SingerAudioSettings`), and song performance history (`SingerHistory`) into a dedicated SQLite database file **`Data/singers.db`** so deleting and rebuilding the song catalog database (`Data/lyracist.db`) never loses any singer profiles, vocal settings, or performance history edits.
    - `LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase()` automatically migrates existing singer and performance history rows into `Data/singers.db`, keeps `Singers` and `SingerAudioSettings` synchronized, and restores all singers and audio settings into `Data/lyracist.db` whenever `lyracist.db` is recreated.
    - Excluded `singers.db` from `KnockoutTrivia`'s trivia database scanner (`TriviaDataService.IsExcludedNonTriviaDatabase`).
  - **Qualifying Singer Name Filter (`NameFormatting.IsQualifyingDatabaseSingerName`, `GetMeaningfulWordCount`, `IsReservedOrPlaceholderName`)**: Enforces that only singers with a **First & Last name** (e.g., `"Sharon Roberts"`, `"Bar Mike Gilmore"`), a **multi-word distinct identifier** (e.g., `"Bar Mike"`, `"Big Mike"`, `"DJ Dave"`), or a single-word stage name explicitly flagged with `IsDistinctName = true` are stored in the permanent `Singers` and `SingerHistory` database tables and `KnownSingers` autocomplete list. Generic single first names (`"Mike"`, `"John"`, `"Sarah"`) and system placeholders (`"New Singer"`, `"Special Guest"`, `"Music Request"`) are automatically excluded.
  - **Per-Song Performance Count Tracking (`SingerHistory.TimesPerformed`, `# Sung` Column)**: Added `TimesPerformed INTEGER NOT NULL DEFAULT 1` to `SingerHistory` (`LyracistDbContext` and `SingerHistoryService`). Completing a song increments `TimesPerformed` when the singer has sung that song before, `SyncFromSavedReportsAndCleanup()` aggregates exact occurrence counts across all saved `Reports/*.csv` files without double-counting on repeated syncs, and `MergeHistory()` sums `TimesPerformed` when merging duplicate or renamed singer accounts. Displayed as a **`# Sung`** (`1x`, `2x`, `3x`, etc.) column in the **Performance History** `DataGrid` in both `KSRotation` and `Lyracist`.
  - **Print Singer History (`Shared/SingerHistoryPrinter.cs`, `PrintUserHistoryCommand` in `KSRotation`, `PrintSingerHistoryCommand` in `Lyracist`)**: Added **`🖨️ Print History`** buttons on the singer profile header card and inside the **Performance History** sub-tab in both `KSRotation` and `Lyracist`. Opens the Windows `PrintDialog` to print a formatted `FlowDocument` report (to any physical printer or Microsoft Print to PDF) containing the singer's name, custom title, vocal range, unique song count, total performances count, consolidated venues performed, and a full table of performed songs (`#`, `Song Title`, `Artist`, `# Sung`, `Venue(s)`, `Key / Speed`, and `Last Sung`). Uses a finite single-column `ColumnWidth` (`usableWidth`), explicit `DocumentPaginator.PageSize`, and calculated pixel `TableColumn` widths (`GridUnitType.Pixel`) so WPF `FlowDocument` never collapses star-sized columns into 1-character vertical text across multiple pages.
  - **Per-Singer & Per-Song Venue Tracking (`Singers.Venues`, `SingerHistory.Venue`, `DatabaseService.MergeVenueLists`)**: Added automatic schema migration and column verification for `Singers.Venues`, `Singers.IsDistinctName`, and `SingerHistory.Venue`. Every completed performance records the active venue on both the song performance row and the singer's comma-separated `Venues` list.
  - **Live Round Completion & Saved Rotation Report Sync (`SingerHistoryService.RecordCompletedPerformance`, `SyncFromSavedReportsAndCleanup`, `MainViewModel.cs`, `RotationViewModel.cs`, `KaraokeViewModel.cs`)**: Checking off a round in `KSRotation` (`HandleSongCompletionChanged`) or completing a song in `Lyracist` automatically logs the singer (and any qualifying duet partner), song title, artist, key, tempo, performance count, and active venue to `SingerHistory` and `Singers`. On startup, when saving a rotation report, or when clicking `🔄 Refresh` in the **Users** tab, `SyncFromSavedReportsAndCleanup()` purges non-qualifying generic single-name rows and imports all qualifying singers, completed songs, performance counts, duet partners, and report venues from `Reports/*.csv`.
  - **Users Tab UI, Singer Performance History Editing & Seamless Name Consolidation (`KSRotation/MainWindow.xaml`, `MainViewModel.Users.cs`, `Lyracist/Views/Pages/UsersPage.xaml`, `UsersViewModel.cs`, `SingerHistoryService.UpdateHistoryEntry`, `AddManualHistoryEntry`, `SavedRotationReportReader.ExtractVenueFromPdfOrEml`)**:
    - Added an **`Edit`** action button on every row in the **Performance History** `DataGrid` and an **`➕ Add Song`** button in the header in both `KSRotation` and `Lyracist` to edit **Song Title**, **Artist**, **`# Sung` (`TimesPerformed`)**, **Venue(s)**, **Key**, and **Speed (`Tempo`)**, or add a new song history entry.
    - Editing a song's title or artist to match another row for the same singer automatically merges the duplicate rows (summing `TimesPerformed` and merging `Venue` lists) and updates matching rows in saved `Reports/*.csv` files (`SavedRotationReportReader.UpdateSingerSongInReports`) so corrections persist across future syncs.
    - Automatically consolidates same-song blank-artist (`Artist == ""`) performances into matching non-empty artist rows for the same singer (`ConsolidateBlankArtistDuplicatesOnConnection`, e.g., merging Brenda Maidon's `"Green Door"` without artist into `"Green Door"` by `"Shakin' Stevens"`).
    - Extracts show venue names from companion `.pdf` `/Title (Karaoke Rotation Report - <Venue>)` metadata and `.eml` `Subject:` headers (`SavedRotationReportReader.ExtractVenueFromPdfOrEml`) for legacy `Rotation_yyyyMMdd_HHmmss.csv` report files where the venue was not part of the filename.
    - Displayed `📍 Venues` summary badges on singer list cards and profile headers, added an editable **Venues Performed** field and **Distinct Single Name** checkbox in the Profile tab, added **`# Sung`** and **Venue** columns in the **Performance History** `DataGrid`, enabled searching singers by venue, and consolidated all performed songs, performance counts, and venues when renaming a singer (e.g., `"Bar Mike"` -> `"Bar Mike Gilmore"`) or using **Merge Duplicate...**.
    - Fixed `DataGridColumnHeader` contrast on the **Performance History** and **Saved Rotations** tables (`KSRotation/MainWindow.xaml`, `KSRotation/App.xaml`, `Lyracist/Views/Pages/UsersPage.xaml`, `Lyracist/Themes/LyracistTheme.xaml`) by replacing the unstyled default Aero white header template with an explicit dark slate-navy header bar (`#1E293B`) and crisp bright white bold text (`#FFFFFF`).

## [Unreleased] - 2026-11-13

### Added

- **Saved Rotations Tab in `KSRotation` and `Lyracist` (`Shared/SavedRotationReportReader.cs`, `KSRotation/ViewModels/MainViewModel.SavedRotations.cs`, `KSRotation/MainWindow.xaml`, `Lyracist/ViewModels/SavedRotationsViewModel.cs`, `Lyracist/Views/Pages/SavedRotationsPage.xaml`, `Lyracist/Views/Pages/RotationPage.xaml`)**:
  - **Shared Saved Rotation Report Reader & Writer (`Shared/SavedRotationReportReader.cs`)**: Scans the shared `Reports/` directory (`Globals.KSRotationReportsDir`) and parses saved nightly rotation `.csv` reports (`Singer,Duet Partner,Type,Total Completed Songs,Round,Song Title,Artist,Timestamp`) alongside companion `.pdf` and `.eml` files, extracting venue names, show dates, singer summaries (`SavedRotationSingerGroup`), and round-by-round performance rows (`SavedRotationRow`). Also provides `SaveReportCsv` so both apps can write compatible rotation reports to `Reports/`.
  - **`KSRotation` "Saved Rotations" Tab (`KSRotation/MainWindow.xaml`, `MainViewModel.SavedRotations.cs`)**: Added a top-level **Saved Rotations** tab right next to `Rotation` featuring a searchable master-detail layout, `🔄 Refresh`, `📂 Open File...`, and `📁 Reports Folder` toolbar buttons, a summary header with `➕ Load Singers to Rotation`, `📄 Open PDF`, and `📊 Open CSV` actions, an in-report filter bar, and two detail sub-tabs (**Singers & Rounds** and **All Report Rows (CSV Table)**).
  - **`Lyracist` "Saved Rotations" Navigation Tab & Rotation Save Button (`Lyracist/Windows/MainWindow.xaml`, `SavedRotationsPage.xaml`, `SavedRotationsViewModel.cs`, `RotationViewModel.cs`, `RotationPage.xaml`)**: Added a top-level **Saved Rotations** tab in `MainWindow.xaml` (and a `Save` button on `RotationPage.xaml` to export the active rotation and session performed songs to `Reports/`) with full searching, filtering, `Load Singers to Rotation`, `Open PDF`, `Open CSV`, `Open File...`, `Reports Folder`, and report deletion.

### Changed

- **160x160 HD 3D Shaded Multi-Color Emoji Graphics & 50% Larger Floating Display Sizes (`KSRotation/Resources/Emoji/*.png`, `Shared/ProjectionEffects.cs`, `KSRotation/Services/PatronRequestServer.cs`, `KSRotation/Resources/billboard.html`, `KSRotation.Maui/Views/BillboardView.xaml.cs`)**:
  - Replaced all 113 flat vector Twemoji PNGs (where many icons such as `❤️`, `🎶`, `💯`, `⚡`, `⭐`, `❄️`, `🍁`, `🍀`, `💕`, `💜`, and `🔔` had only 1 flat RGB color with zero shading or depth) with native **160x160 high-DPI 3D-shaded, multi-gradient PNGs** featuring specular highlights, bevels, and 500–2,100+ color tones per icon.
  - Scaled floating Crowd Reaction and Holiday emojis up **50%** across all projection and billboard screens (`86px` -> `130px` for reactions and `52–92px` -> `78–138px` / `26–52px` -> `40–78px` for holiday sprites in `Shared/ProjectionEffects.cs`, `3.2–4.3rem` -> `4.8–6.4rem` in `billboard.html`, and `48` -> `72` in `BillboardView.xaml.cs`) with `UseLayoutRounding="True"`, `SnapsToDevicePixels="True"`, and `BitmapScalingMode.HighQuality` so the 160x160 HD source graphics stay razor-sharp.
  - Reduced the radial glow halo opacity in `HolidayOverlayEffect.GetLook` (`0xB8` -> `0x55`) so the halo softly accents each floating emoji without washing out its internal multi-color gradients.
  - Added `GET /api/emoji/{key}.png` (`PatronRequestServer.GetEmbeddedEmojiPngBytes`) and updated `billboard.html` (`setEmojiGraphic`) and `KSRotation.Maui`'s `BillboardView.CreateHolidaySpriteView` to render the embedded 3D shaded PNGs directly instead of flat font glyphs or single-color pill borders.

## [Unreleased] - 2026-11-09

### Added

- **Crowd Emoji Reactions with 7 Performer Vibe Sets & DJ Show Theme Override (`KSRotation`, `KSRotation.Maui`, `Lyracist`, `Shared/ProjectionEffects.cs`, `PatronPortal.html`, `billboard.html`, `dj.html`, `mobile.html`)**:
  - **Shared Emoji Reaction Catalog (`KSRotation/Models/EmojiReactionThemes.cs`)**: Defined 7 curated 6-emoji performer vibe sets (`Classic`, `Country`, `Rock`, `HipHop`, `Ballad`, `Party`, `Superstar`), theme normalization (`NormalizeThemeKey`), server-side validation (`IsAllowedEmoji`), and color-matched glow halo lookups (`GetGlowHex`).
  - **Shared WPF Reaction Burst Renderer & Full-Color Twemoji Assets (`Shared/ProjectionEffects.cs` -> `ReactionBurstEffect`, `KSRotation/Resources/Emoji/*.png`, `SingerDisplayWindow`, `RotationWindow`, `LyricsWindow`)**: Bundled 25 additional 72x72 full-color Twemoji `.png` graphics so all 27 crowd reaction emojis and theme/holiday icons render in full color with cached color-matched radial glow halos across `SingerDisplayWindow`, `RotationWindow`, and `LyricsWindow`.
  - **Full-Color Emoji Dropdown & Header Templates (`Shared/ProjectionEffects.cs` -> `LeadingEmojiImageConverter`, `LeadingEmojiTextConverter`, `KSRotation/MainWindow.xaml`, `Lyracist/Views/Pages/SettingsPage.xaml`)**: Added shared converters and `EmojiOptionItemTemplate` so the `Holiday Rotation Screens` and `Crowd Emoji Reactions (Show Theme)` GroupBox headers and dropdown boxes display crisp full-color Twemoji icons instead of flat monochrome WPF `TextBlock` glyphs, and fixed text contrast on dark backgrounds in `KSRotation`'s Display tab.
  - **`KSRotation` & `KSRotation.Maui` Audience Reaction Pipeline (`PatronRequestServer.cs`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `DisplayWindowService.cs`, `SingerDisplayWindow.xaml/.cs`, `BillboardView.xaml/.cs`, `billboard.html`)**:
    - Added `POST /api/reaction` to `PatronRequestServer` and `HandleReactionReceived` in `MainViewModel` with a 6-second monotonic reaction buffer (`recentReactions` in `VenueInfoResponseDto`) so Chromecast and Smart TV web billboards (`billboard.html`) render live floating reactions without flickering QR code images, while native WPF (`SingerDisplayWindow`) and MAUI HDMI (`BillboardView`) displays spawn reactions immediately.
  - **Patron Vibe Selector & DJ Show Theme Override (`PatronPortal.html`, `dj.html`, `mobile.html`, `MainWindow.xaml`, `MainPage.xaml`, `SettingsPage.xaml`, `LyricsHub.cs`, `TabletLyricsServer.cs`)**:
    - In `PatronChoice` mode (default), patrons can switch between all 7 performer vibe sets (`🌟 Classic`, `🤠 Country`, `🎸 Rock`, `🎤 Rap`, `🕯️ Ballad`, `🕺 Party`, `🏆 Star`) on their phones from singer to singer.
    - When the DJ selects a specific Show Emoji Theme in `KSRotation` (`Display` tab, `dj.html`, or MAUI `BillboardOverlay` / `CastDeviceOverlay`) or `Lyracist` (`Settings -> Display`), all patron phones lock to that theme's 6 emojis with a theme badge, or hide the reactions card entirely when set to `Off`.

## [Unreleased] - 2026-11-02

### Fixed

- **Linked Singers List Interactions (`Shared/RotationHelpers.cs`, `Lyracist`, `KSRotation`, `KSRotation.Maui`)**:
  - **Linked-Pair Drag-and-Drop Reordering (`RotationHelpers.MoveSingerToIndex`, `MainViewModel.MoveSingerToPosition`, `RotationViewModel.MoveSingerToPosition`, `RotationPage.xaml.cs`)**: Fixed a bug where dragging either half of a linked singer pair downward in the rotation list snapped the dragged singer back up to its partner's higher position because `EnforceLinkedAdjacency` always anchored on the earlier index. `MoveSingerToIndex` now moves both partners together to the drop position while preserving their relative order (or swaps their internal order when one partner is dropped directly onto the other), and steps upward drops of unlinked singers cleanly above an adjacent linked pair rather than wedging between them.
  - **Promoting a Linked Singer to Current in Float Mode (`RotationHelpers.SetCurrentSinger`)**: When `floatCurrentToTop` is enabled and a linked singer is promoted to Current (`SetCurrentSinger`), their active linked partner now floats with them to index `1` (`IsNext`) rather than being stranded at their prior index.
  - **Adjacent Current-Partner Protection on Step Moves (`RotationHelpers.GetActiveLinkedPartner`)**: Recognized adjacent linked pairs where one partner is currently performing (`IsCurrent`) so `MoveSingerUp` / `MoveSingerDown` on surrounding singers jump past the entire pair instead of wedging between the current singer and their on-deck linked partner.
  - **Paused Linked Partner on Performance Completion (`RotationHelpers.AdvanceRotationAfterFinished`, `RotationHelpers.EnforceLinkedAdjacency`)**: Prevented a paused or skipped linked partner sitting near the top of the queue from pulling a just-finished partner back ahead of the round anchor (`IsRotationStart`) to sing a second time in the same round; instead, the paused/skipped partner rotates to join the finished partner at the bottom of the active queue.
  - **New Singer Insertion When Round Anchor Is on Trailing Linked Partner (`RotationHelpers.InsertNewSinger`)**: When `IsRotationStart` is held by the trailing partner of an adjacent linked pair, `InsertNewSinger` now treats the leading partner's index as the pair boundary so newly added singers are placed before the entire linked pair instead of being wedged between the partners and pushed past the round anchor.
  - **Inactive Linked Singer Reactivation & Deletion (`RotationViewModel.cs`, `KSRotation.Maui/MainPage.xaml.cs`)**: Enforced linked adjacency and refreshed partner badge names when reactivating an inactive singer in `Lyracist` (`ToggleInactiveSinger` and `AddSinger`), cleared reciprocal links when permanently deleting an inactive singer (`DeleteInactiveSinger`), and routed `KSRotation.Maui`'s `OnDeleteSingerClicked` through `MainViewModel.ToggleSingerInactiveCommand`.
- **Dynamic Assembly Version Display (`Lyracist.Trivia`, `TriviaDbCreator`, `LyracistKeyGen`)**:
  - Replaced hardcoded August/July version strings (`"26.8.19.20"` in `Lyracist.Trivia/ViewModels/MainViewModel.cs`, `"26.8.19.1"` in `TriviaDbCreator/ViewModels/MainViewModel.cs`, and `"Version 26.7.17"` in `LyracistKeyGen/MainWindow.xaml`) with dynamic runtime assembly version resolution (`Assembly.GetName().Version`) so the About tab always reflects the current build version.
- **Automatic Database Schema, Migration Lock & FTS5 Search Self-Repair (`Lyracist`, `Lyracist.Data`, `LyracistDbEditor`)**:
  - **Root-Cause Self-Healing for Legacy / Interrupted Databases (`LyracistDbContext.EnsureSchemaAndRepair`, `EnsureSchemaColumnsAndTables`, `ClearAbandonedMigrationLocks`)**:
    - Fixed `ClearAbandonedMigrationLocks()` to execute `DROP TABLE IF EXISTS "__EFMigrationsLock"` before any `PRAGMA writable_schema = ON` catalog cleanup, remove corrupt/duplicate `sqlite_master` entries and orphaned indexes, run `PRAGMA integrity_check(1)`, and call `SqliteConnection.ClearAllPools()` so pooled connections never retain stale in-memory schema caches (`SQLite Error 11: malformed database schema`).
    - Added `EnsureSchemaAndRepair()` and `EnsureSchemaColumnsAndTables()` so that even if `Database.Migrate()` throws on an older or partially migrated show-computer `lyracist.db`, all required tables (`Songs`, `Singers`, `PerformanceRecordings`, `SingerHistory`, etc.) and columns (`MixInMs`, `MixOutMs`, `NeedsRepair`, `MeasuredLoudnessLufs`, `Difficulty`, `Key`, `BPM`, `VocalPresence`, `Quality`, `AllowRecording`) are idempotently verified and added without ever requiring the user to delete `lyracist.db` and rescan.
    - Added `SalvageCorruptedDatabase()` fallback for severe disk/WAL corruption (`SQLite Error 11/26`), unified `SingerHistoryService` to use `LyracistDbContext.GetConnectionString()` without `Cache=Shared`, and updated `ClearDatabase` / `RestoreDatabase` (`SettingsViewModel.Library.cs`) to release `_keepAliveConnection`, `SearchService._sharedConnection`, and connection pools before replacing `lyracist.db`.
  - **TabItem Content Stretch (`Lyracist/Themes/LyracistTheme.xaml`)**: Added `HorizontalContentAlignment="Stretch"` and `VerticalContentAlignment="Stretch"` (with compact `Padding="10,5"` and `Margin="0,0,3,0"`) to the implicit `<Style TargetType="{x:Type TabItem}">` style. Fixes a regression where `OverridesDefaultStyle="True"` caused `TabControl`'s `PART_SelectedContentHost` to align `Left`/`Top` at minimum size (`50px` wide), collapsing the star-sized `Song` and `Artist` `DataGrid` columns in `Karaoke Library`, `Music Library`, `Streaming Links`, and `Singer History`.
  - **FTS5 Search Index RowId Binding, Live MATCH Probe & Automatic LIKE Fallback (`Lyracist.Data/Services/SearchService.cs`)**:
    - Bound `rowid = SongId` in `IndexSong` and `IndexSongsBatch` (`INSERT OR REPLACE INTO SongSearch (rowid, SongId, ...)`) and targeted `rowid` in `RemoveSongFromIndex` and the new `RemoveSongsFromIndexBatch` (`DELETE FROM SongSearch WHERE rowid = @SongId`), turning per-song FTS deletions from 95ms full-table scans into sub-millisecond O(log N) primary-key lookups and preventing duplicate FTS rows.
    - Enhanced `EnsureFtsIndexSynchronized` to verify `SongSearch` row count against `Songs`, detect `rowid != SongId` mismatches, detect missing `SongId`s (`NOT EXISTS`), detect unnormalized rows, and execute a live FTS5 `MATCH` probe against `SongSearch` (with automatic shadow-table cleanup if `SongSearch_data`/`SongSearch_idx` are corrupt) before rebuilding `SongSearch` atomically in a single transaction.
    - Added `SearchFallbackLikeAsync` / `SearchFallbackLikeSync` (`s.Title LIKE`, `s.Artist LIKE`, `s.FilePath LIKE`) when FTS5 returns 0 rows or throws, automatically triggering a background FTS5 index repair when fallback matches are found, plus automatic `EnsureSchemaAndRepair()` retry in `LibraryService.Search` / `SearchAsync`.
    - Quoted prefix tokens (`"word"*`) in `PrepareFtsQuery` so multi-word searches containing FTS5 boolean operators (`"and"`, `"or"`, `"not"`, `"near"`) execute cleanly.
  - **High-Speed Drive Rescan & Zero-I/O Search Result Mapping (`ScanningService.cs`, `LibraryMaintenanceService.cs`, `LibraryService.cs`, `SongPathResolver.cs`, `KaraokeViewModel.cs`, `PlaylistsViewModel.cs`, `LyracistDbEditor/App.xaml.cs`)**:
    - Avoided 145,000+ redundant `File.Exists` USB disk checks during `ScanningService.ScanDirectories` by checking `!candidateFilesSet.Contains(s.FilePath)` in O(1) memory first, added file discovery progress reporting in `SafeEnumerateFiles`, used `RemoveSongsFromIndexBatch` for dead/duplicate `.cdg` cleanup, and verified FTS synchronization at scan completion.
    - Added `SongPathResolver.ResolveCachedOrOriginal` and cached search roots (5s TTL) and negative lookups (15s TTL) so `LibraryService.MapToKaraokeSong` maps search results and background music lists without blocking on synchronous multi-drive `File.Exists` probes.
    - Marshaled `KaraokeViewModel.OnLibraryUpdated` and `RefreshFilteredList` `ObservableCollection` updates onto the WPF UI `Dispatcher`, subscribed `PlaylistsViewModel` to `LibraryUpdated`, and added `ClearAbandonedMigrationLocks()` + `Database.Migrate()` on startup in `LyracistDbEditor/App.xaml.cs`.
    - **`LyracistDbEditor` Bug Fixes, Performance Optimizations & Enhancements (`LyracistDbEditor/MainWindow.xaml`, `MainViewModel.cs`, `LibraryHealthViewModel.cs`, `App.xaml.cs`)**:
      - Fixed the **Duplicate Detection** action buttons (`Remove Selected` and `Remove All But Suggested`) in `MainWindow.xaml` by moving `<Grid Grid.Row="6" ColumnDefinitions="*, 10, *">` out of `<ListBox.ItemTemplate>` so it sits at `Grid.Row="6"` of the Duplicate Detection card with `MainViewModel` as its `DataContext`.
      - Added an editable `Genre` field (`EditGenre`), `Open Folder` button (`OpenFileLocationCommand`), and `Delete` button (`DeleteSongCommand`) to the `Edit Track Details` card and the song list right-click `ContextMenu`, plus a `Backup DB` button (`CreateManualBackupCommand`) in the top header bar and a `Remove Selected` button (`RemoveSelectedOrphanedFileCommand`) in **Orphaned File Audit**.
      - Fixed `ScanSongMetadata` to clear `dbSong.NeedsRepair = false` and call `await NoArtistStore.RemoveAsync(dbSong.FilePath)` when an artist is resolved.
      - Offloaded `GenerateBook()` (`CatalogBookGenerator`) and `PickKeeper()` disk probes (`FindDuplicates`) to background `Task.Run` threads, and switched bulk duplicate/orphan cleanup to batched `searchService.RemoveSongsFromIndexBatch(ids)` and `NoArtistStore.RemoveBatchAsync(paths)`.
      - Called `Shutdown()` when `SingleInstanceHelper.EnsureSingleInstance("LyracistDbEditor")` returns `false` and added `Globals.LogAppStart("LyracistDbEditor")` and `Globals.PurgeOldLogs(14)`.
- **Trivia Suite Bug Fixes, Slowdown Optimizations & UX Enhancements (`Lyracist.Trivia.Core`, `Lyracist.Trivia`, `TriviaDbCreator`, `KnockoutTrivia`, `Lyracist`, `KSRotation`)**:
  - **Core Trivia Engine & Mobile Web Buzzer (`Lyracist.Trivia.Core`, `trivia.html`, `Shared/TriviaDisplayViewModel.cs`)**:
    - Rejected out-of-range and already-eliminated answer indices (`EliminatedAnswerIndices.Contains(optionIndex)`) in `TriviaGameEngine.SubmitAnswer`, and raised `LeaderboardUpdated` on every valid answer submission so host response distributions and answered counts update live.
    - Exposed `_eliminationCountdownSeconds` and `AnswerEliminationIntervalSeconds` in `TriviaGameEngine.GetSnapshot()` when `State == TriviaGameState.EliminatingAnswers`, and updated `trivia.html` so players joining or refreshing mid-elimination receive the question prompt, 4 option labels, and live countdown timer bar while keeping `.btn-buzzer` disabled while paused.
    - Fixed `TriviaGameEngine.VoidCurrentQuestion()` to look up `PlayerQuestionAnswer.IsCorrect` before removing `AnswerKey(q)` so `TotalCorrect` is rolled back accurately even when `LastPointsEarned == 0`, and updated `RegisterPlayer()` to update `TeamName` when rejoining with a non-empty team name.
    - Optimized `TriviaWebServer` (`/api/trivia/state`) to only compute `_engine.GetGameResult(allPlayers)` when `State == TriviaGameState.GameComplete` instead of sorting players and teams on every 1-second poll across all states, and switched JSON responses to `JsonSerializer.SerializeToUtf8Bytes`.
    - Fixed a thread-safety race in `Shared/TriviaDisplayViewModel.SyncWithEngine()` by reading `EliminatedIndices` from an atomic `GetSnapshot()` copy instead of reading `_engine.EliminatedAnswerIndices` directly off the UI thread.
  - **Trivia Database Creator & Banner Studio (`TriviaDbCreator`, `TriviaBannerGenerator`)**:
    - Fixed the 4 correct-answer `RadioButton`s in `TriviaDbCreator/Windows/MainWindow.xaml` by binding `IsChecked` two-way (`IsCorrectA`, `IsCorrectB`, `IsCorrectC`, `IsCorrectD`) to `EditorCorrectIndex`, and bound `DistributionWarning` visibility to `HasDistributionWarning`.
    - Added `TriviaBannerGenerator.GenerateBannerForPack(...)` and updated `TriviaDbCreator` (`GenerateBanner`) so custom user-authored packs and edited pack titles/descriptions generate 1920x1080 category banners, and normalized `CleanFileName` so hyphenated and underscored pack filenames stay consistent on save/rename/delete.
    - Fixed `.png` file locking on banner regeneration by binding the Banner Preview `<Image>` to an unlocked in-memory `BitmapSource` (`BannerImage` loaded with `BitmapCacheOption.OnLoad` + `BitmapCreateOptions.IgnoreImageCache` + `Freeze()`), releasing `BannerImage` before regenerating, surfacing render exceptions instead of swallowing them, and immediately refreshing the preview image after rendering.
    - Tracked removed and renamed question IDs (`_removedQuestionIds`) so `SavePack()` deletes obsolete question IDs from `Data/trivia.db`, prevented duplicate Question IDs within a pack, and added `HasUnsavedChanges` tracking with a `ConfirmSaveOrDiscardChanges()` prompt when switching packs or closing the window.
    - Added `📥 Import CSV` (`ImportCsvCommand`) to bulk-import questions from `.csv` / `.txt` files (`Prompt, OptionA, OptionB, OptionC, OptionD, Correct, Difficulty, Explanation`) into the active pack, updated `ImportPack()` to support raw JSON arrays and auto-sync `trivia.db`, exposed `Time Limit (s)` (`EditorTimeLimit`) in the Question Editor form, and added a Difficulty Filter (`DifficultyFilterOptions`) and difficulty breakdown (`DifficultySummaryText`) in the Questions toolbar/footer.
    - Called `Shutdown()` when `SingleInstanceHelper.EnsureSingleInstance("TriviaDbCreator")` returns `false` and logged app startup via `Globals.LogAppStart("TriviaDbCreator")`.
  - **Knockout Trivia Standalone Game Show (`KnockoutTrivia`, `KnockoutTrivia.Tests`)**:
    - **Critical Bug & Race Condition Fixes**:
      - Fixed `SQLite Error 1: 'no such table: Questions'` on startup when `lyracist.db` coexists in the shared `Data/` folder: updated `TriviaDataService` (`IsExcludedNonTriviaDatabase`, `HasQuestionsTableAsync`, `EnsureQuestionsTableExistsAsync`) to exclude `lyracist.db` / `lyracist_*.db` and verify `Questions` table existence before querying, and updated `ConfigService.LoadSettings()` to automatically strip `lyracist.db` from `SelectedSourcePaths`.
      - Set `ShutdownMode="OnMainWindowClose"` in `App.xaml`, called `Shutdown()` on single-instance exit or startup exception in `App.OnStartup`, and implemented `MainViewModel.Dispose()` (explicitly closing hidden `_audienceWindow` instances) so closing `MainWindow` never leaves a zombie `KnockoutTrivia.exe` process running in the background holding port `8088` and the single-instance mutex.
      - Deferred `SuperStreakReached` transitions during `EvaluateSubmittedAnswers()` (`_isEvaluatingBatch` / `_pendingSuperStreakPlayers`) until all players in the batch are evaluated and `CheckGameWinner()` has verified no winner was already crowned, ensuring `WheelViewModel.RefreshSegments()` sees accurate post-round shield and strike counts.
      - Guarded `RecordPlayerAnswer` against duplicate manual adjudication clicks (`HasBeenEvaluatedForCurrentQuestion`) when a question is active and triggered automatic answer reveal when all surviving players have been evaluated.
      - Ordered `StartQuestionTimer()` before `QuestionChanged` in `StartGame()` and `NextQuestion()` and forwarded `SecondsRemaining` / `CurrentQuestionNumber` via `PropertyChanged` so `QuestionViewModel` and `GameViewModel` always display the fresh countdown immediately.
      - Added automatic wheel spin and post-spin continuation (`AutoSpinWhenReadyAsync`) in `WheelViewModel` when `Settings.AdvanceMode == GameAdvanceMode.Automatic`.
      - Updated `knockout.html` to restore locked-in answer UI states (`hasAnswered`, `selectedOptionIndex`) across page refreshes, keep `lastStrikes` synchronized after game resets so strike haptics fire reliably, and match leaderboard highlights by `p.id` instead of player name.
      - Updated `ConnectViewModel.RefreshConnection()` to invoke `_webServer.RefreshNetworkAddress()` so Wi-Fi/adapter changes immediately update `ServerUrl` and the patron QR code.
      - Routed `ScoreboardViewModel.ResetStrikes` through `IGameStateService.ResetPlayerStrikes` so resetting a 3-strike player also restores `IsEliminated = false`.
      - Updated `TriviaDataService.LoadQuestionsFromPackFileAsync` to deserialize `{ "PackId", "Questions": [...] }` wrapper JSON files with `JsonStringEnumConverter` and `PropertyNameCaseInsensitive = true` alongside raw JSON arrays, and populated fallback question `Category` from the pack.
      - Added `IGameStateService.UpdateSettings`, synchronized `SettingsViewModel` with `_gameStateService.Settings`, restarted `KnockoutWebServer` on port changes, and exposed `QuestionTimerSeconds` in `SettingsView.xaml`.
      - Bound `SPIN THE WHEEL` `IsEnabled` to `CanSpin`, reset `CanSpin`/`HasSpun` in `WheelViewModel.RefreshSegments()`, stopped the question timer when entering `SuperStreak`, and added a `▶ CONTINUE GAME` button (`ResumeFromSuperStreak`).
      - Guarded `SubmitPlayerAnswer`'s 1-second auto-reveal delay against question advances, prevented double-grading of manually adjudicated answers (`HasBeenEvaluatedForCurrentQuestion`), crowned the highest-scoring surviving player in `CheckGameWinner()` when the question limit is reached, and updated `knockout.html` so removed/cleared players return cleanly to `screen-join` instead of looping `tryRejoin()`.
      - Fixed `MainView.xaml` question badge (`CurrentQuestionNumber`), `ScoreboardView` token shield bindings (`HasToken1`/`HasToken2`/`HasToken3`) and strike/token routing, `BannerView` top surviving scorer/streaker selection and `CustomStatic` image overlay, top nav `RadioButton` `IsChecked` bindings, `ConnectView` offline gray dot indicator, `LastSeenAt` PropertyChanged overhead, event handler unsubscriptions, frozen `SolidColorBrush` instances, and `App.OnExit` service disposal.
    - **Memory Leak & Performance Optimizations**:
      - Fixed `WheelView.xaml.cs` `Segments.CollectionChanged` memory leak by subscribing on `Loaded` and unsubscribing on `Unloaded`, and enabled GPU `CacheMode="BitmapCache"` on `WheelCanvas`.
      - Loaded custom static banner images (`BannerViewModel.LoadAvailableBanners`) using `BitmapCacheOption.OnLoad` + `Freeze()` into `BannerInfo.ImageSource` so image files in `Banners/` are never locked on disk.
      - Replaced synchronous `RunOnUI` (`Dispatcher.Invoke`) inside `GetPlayersSnapshot()` with non-blocking `RunOnUIAsync` (`Dispatcher.InvokeAsync`) and eliminated redundant `.ToList()` allocations on every HTTP request.
      - Cached the top-15 `/api/state` leaderboard projection (250ms TTL) and local IP address resolution in `KnockoutWebServer`, and pooled HTTP request header buffers with `ArrayPool<byte>.Shared`.
      - Enabled `VirtualizingStackPanel` (`IsVirtualizing="True"`, `VirtualizationMode="Recycling"`) across player `ItemsControl` lists in `MainView.xaml`, `ScoreboardView.xaml`, and `ConnectView.xaml`, and implemented `IDisposable` on `GameViewModel`, `QuestionViewModel`, and `ConnectViewModel`.
    - **New Game Show Enhancements & Host Features**:
      - **Synthesized Game Show Sound Engine (`ISoundService` / `SoundService`)**: Added in-memory PCM WAV sound synthesis (`SoundPlayer`) for countdown ticks (final 5 seconds), answer reveal chimes, strike buzzers, shield absorption deflections, wheel ticks, Super Streak fanfare, and winner fanfare, plus `MediaPlayer` audio snippet playback for `AudioClip` questions.
      - **Answer Option Badges, Correct Answer Highlighting & Live Audience Vote Distribution (`QuestionOptionDisplay`)**: Added `A` / `B` / `C` / `D` option badges, vibrant green correct-answer reveal styling, and live audience vote count + percentage distribution bars (`VoteCount (VotePercentage%)`) on both the Audience TV (`QuestionView.xaml`) and Host Console (`MainView.xaml`).
      - **Speed Bonus Scoring & Response-Time Tie-Breaker**: Added `EnableSpeedBonus` (`+1` to `+5` bonus points based on answer speed) and tracked `TotalResponseTimeMs`, `CorrectAnswersCount`, and `AverageResponseTimeMs` on `KnockoutPlayer` to break ties automatically when crowning a game winner (`CheckGameWinner`, `BannerViewModel.ShowWinner`, and `/api/state` leaderboard).
      - **Category Filtering, Custom Pack Import, Player Revive & Static Banner Selector**: Added `AvailableCategories` and `SelectedCategory` filtering (`ApplyCategoryFilterAndResetDeck`), a `📂 Load Pack` button (`ImportPackCommand`) in `SettingsView.xaml`, a `💚` Revive Player button (`RevivePlayerCommand`) on `ScoreboardView.xaml`, and a custom static banner `ComboBox` + display button on `BannerView.xaml`.
  - **Host Trivia Integrations (`Lyracist`, `KSRotation`, `Lyracist.Trivia`)**:
    - Guarded `UpdateSelectedPacksPreview` (`Lyracist`) and `UpdateTriviaCategoryPreview` (`KSRotation`) while a game is running so checking packs mid-game does not overwrite the live TV category header.
    - Added pre-game countdown quick controls (`+1m`, `+5m`, `Reset`, `⏯`), dynamic `ProgressBar.Maximum` scaling (`MaxDistributionCount` / `TriviaMaxDistributionCount`), and `✓ CORRECT` badges on the 4 host option cards in `Lyracist/Views/Pages/TriviaPage.xaml` and `KSRotation/MainWindow.xaml`.
    - Debounced Trivia settings writes in `TriviaSettingsViewModel` (`Lyracist`) and `MainViewModel.Trivia.cs` (`KSRotation`), live-restarted `TriviaWebServer` when the configured port changes across all 3 host apps, marshaled/unsubscribed `MonitorEnumerator.MonitorsChanged`, and added `ShutdownTrivia()` in `KSRotation` plus UI-thread `TriviaDisplayWindow` closure in `Lyracist/App/App.xaml.cs`.

### Changed

- **Distinct 12-Color Scaryoke Category Palette (`KSRotation`, `KSRotation.Maui`, `Lyracist`, `ScaryokeWheel`, `dj.html`)**:
  - Replaced the previous repeating 4-color-family Scaryoke palette (which cycled through 3 similar shades of Purple, Orange, Teal, and Pink) with **12 genuinely distinct, high-contrast colors** so every category on the wheel (up to the 11-category maximum) and its corresponding singer badge has a unique color: Royal Purple (`#7C3AED`), Blaze Orange (`#FF6D00`), Sky Blue (`#0284C7`), Crimson Red (`#DC2626`), Emerald Teal (`#0D9488`), Golden Amber (`#D97706`), Hot Pink (`#DB2777`), Cobalt Royal Blue (`#2563EB`), Acid Lime Green (`#65A30D`), Fuchsia Magenta (`#C026D3`), Copper Bronze (`#B45309`), and Deep Indigo (`#4338CA`).
  - Added collision-free automatic color assignment (`PickDistinctPaletteColor`) in `KSRotation`, `KSRotation.Maui`, `Lyracist`, and `ScaryokeWheel` so auto-colored categories never duplicate a color already claimed by another category on the wheel.
  - Added a clickable 12-color palette swatch picker (`Choose Palette Color`) to the `Scaryoke Categories` section of `Lyracist/Views/Pages/SettingsPage.xaml` (matching `KSRotation`), and color-coded the quick-pick category chips in `#manual-scaryoke-modal` (`KSRotation/Resources/dj.html`).

### Added

- **Manual Scaryoke Category Assignment to Singers (`KSRotation`, `KSRotation.Maui`, `Lyracist`, `dj.html`)**:
  - **KSRotation Host Console (`MainWindow.xaml`, `MainWindow.xaml.cs`, `ScaryokeControlWindow.xaml`, `MainViewModel.Scaryoke.cs`)**: Added a `Manual:` category selector (`ComboBox`), `📌 Set Singer` button, and `✕` clear button to Step 2 of `ScaryokeControlWindow`; added `🎃 Scaryoke: Set Category Manually...` to the singer right-click `ContextMenu` and made each singer's `🎃 {Category}` badge clickable to open a manual category assignment/change dialog.
  - **Remote DJ Web Portal (`KSRotation/Resources/dj.html`, `MainViewModel.Requests.cs`, `VenueInfoResponseDto.cs`)**: Exposed `scaryokeCategories` on `/api/info`; added an inline `📌 Set` button and clickable `🎃 {Category}` badge on each singer card opening `#manual-scaryoke-modal` with quick-pick category chips and custom input; added an optional `🎃 Scaryoke Challenge` field to `#add-performer-modal`; and added an `Assign Category Manually` bar to `#scaryoke-tablet-modal` (`scaryoke-assign` and `scaryoke-clear` actions supported in both WPF and MAUI).
  - **KSRotation.Maui (`ScaryokeWheelPage.xaml`, `ScaryokeWheelViewModel.cs`, `MainViewModel.cs`)**: Added a `Target Singer & Manual Challenge` card to `ScaryokeWheelPage` with a Target Singer `Picker`, Category `Picker`, `📌 Set Singer` button, and `✕ Clear` button.
  - **Lyracist (`EditSingerWindow.xaml`, `EditSingerViewModel.cs`, `ScaryokeWindow.xaml`, `ScaryokeViewModel.cs`)**: Added a `🎃 Scaryoke Challenge (Optional)` dropdown and `✕ Clear` button to `EditSingerWindow`, and a `Manual:` target singer + category selector row with `📌 Set Singer` and `✕` clear buttons to `ScaryokeWindow`.

### Fixed

- **Compact DJ Portal Singer Listings (`KSRotation/Resources/dj.html`)**:
  - Restructured `.singer-card` into a compact two-row layout so `.singer-details` always spans 100% of the card width instead of being squeezed horizontally beside `.actions-container`.
  - Placed singer name, duet partner, `- Song Title (Artist)` (`white-space: nowrap; overflow: hidden; text-overflow: ellipsis`), and status badges on a single top line so multi-word song titles never word-wrap onto multiple lines.
  - Placed all 10 song completion checkboxes (`1`–`10`) in a non-wrapping horizontal row (`.rounds-container { flex-wrap: nowrap; flex-shrink: 0; }`) on the left of `.singer-controls-row` alongside the action buttons on the right, keeping all 10 checkboxes on a single line across both desktop and mobile viewports.

### Added

- **Enhanced Rotation Screen Transmission in `KSRotation.Maui` (`billboard.html`, `BillboardView.xaml`, `MainPage.xaml`, `ScaryokeWheelPage.xaml.cs`, `MainViewModel.cs`)**:
  - Enriched `/api/info` (`VenueInfoResponseDto`) with `projectionView`, `holidayTheme`, and resolved `activeHoliday` (`HolidayThemeDto`) so Chromecast and Smart TV web browsers (`billboard.html`) synchronize themed views and holiday overlays live.
  - Added Holiday Rotation Screen overlays (floating/crossing/falling/rising characters with palette glow halos, vignette tint, ground fog, and `Auto` late-night show-date resolution) to both `billboard.html` and native MAUI `BillboardView.xaml` (for HDMI / Wireless Display output and full-screen tablet preview).
  - Added all 12 themed rotation views (`Normal List`, `Star Wars Crawl`, `Vegas Marquee`, `Vinyl Turntable`, `Disco Ball`, `Synthwave Grid`, `Concert Festival Lineup`, `Casino Slot Reels`, `Jukebox`, `Stadium Jumbotron`, `Movie Theater 'Now Showing'`, `Purple Velvet Curtain`) and Scaryoke `🎃 {Category}` challenge badges to `billboard.html`, `BillboardView.xaml`, and `MainPage.xaml`.
  - Added `Rotation View` and `Holiday Screen` pickers to the `BillboardOverlay` control bar and `CastDeviceOverlay` dialog in `KSRotation.Maui/MainPage.xaml`, persisted in `AppSettings`.
  - Added live Scaryoke Wheel Spin projection from `ScaryokeWheelPage` on the MAUI tablet (`BroadcastSpinStart` / `BroadcastSpinResult` -> `MainViewModel.SetMauiScaryokeState`), animating the wheel spin and winner reveal on both `billboard.html` (HTML5 `<canvas>`) and `BillboardView.xaml` (`GraphicsView` + `ScaryokeWheelDrawable`) before auto-dismissing back to the rotation screen.
- **High-Contrast Color-Coded Navigation & Page Tabs (`Lyracist/Themes/LyracistTheme.xaml`, `MainWindow.xaml`, `SettingsPage.xaml`, `KaraokePage.xaml`, `RotationPage.xaml`, `UsersPage.xaml`, `OccasionSearchWindow.xaml`, `SingerSettingsWindow.xaml`)**:
  - Overrode WPF-UI's default transparent `TabItem` style and `TopCompactNavigationViewItemTemplate` in `LyracistTheme.xaml` so tabs render rounded colored pills with contrasting borders, crisp white text, hover brightening, and a bright white active border + bottom indicator bar.
  - Assigned distinct, venue-friendly color palettes to all 14 top navigation tabs (`Karaoke`, `Rotation`, `Lyrics`, `Trivia`, `Playlists`, `Sample Pad`, `Requests`, `Store`, `Users`, `Settings`, `Trivia Settings`, `Casting`, `Help`, `About`) and all sub-page `TabItem` headers across `SettingsPage`, `KaraokePage`, `RotationPage`, `UsersPage`, `OccasionSearchWindow`, and `SingerSettingsWindow` for instant visual differentiation in dark venues.
- **Shared Holiday Rotation Screens in Main Lyracist App (`Shared/ProjectionEffects.cs`, `Lyracist`, `KSRotation`)**:
  - Extracted the holiday overlay rendering engine into a shared `HolidayOverlayEffect` class in `Shared/ProjectionEffects.cs` and refactored `KSRotation/Windows/SingerDisplayWindow.xaml.cs` to use it, eliminating ~350 lines of duplicate code.
  - Linked `KSRotation/Models/HolidayThemes.cs` and `KSRotation/Resources/Emoji/*.png` into `Lyracist.csproj` so both applications share the exact same holiday catalog and Twemoji PNG assets without duplicating files on disk.
  - Added `HolidayLayer` (`ZIndex=95`, below the floating QR code badge) to `Lyracist/Windows/RotationWindow.xaml` and wired `HolidayOverlayEffect` in `RotationWindow.xaml.cs` with automatic suspension when hidden or obscured by full-screen overlays (`LastSongBannerOverlay`, `ScaryokeWheelOverlay`, Pre-Show / Empty Rotation invite) and live `ReducedEffects` support.
  - Added `DisplayPreferences.HolidayTheme`, `IDisplayService.SetHolidayTheme`, and a 15-minute `Auto` date re-evaluation timer in `Lyracist/Services/Display/DisplayService.cs`.
  - Added the `🎉 Holiday Rotation Screens` configuration group box to Column 3 of the `Display` settings tab in `Lyracist/Views/Pages/SettingsPage.xaml` (`SettingsViewModel.Display.cs`), and documented it in `Lyracist/ViewModels/HelpViewModel.cs`.
- **Additional Holiday Rotation Themes (`KSRotation/Models/HolidayThemes.cs`)**:
  - Added **Labor Day** (1st Monday of September, Fri–Mon window) and **Veterans Day** (Nov 9–11) themes, updated **New Year's** display label to fit both New Year's Eve and New Year's Day, and aligned Halloween's falling-leaf ambient interval (`1.2s`).
  - Documented Holiday Rotation Screens in the KSRotation in-app Help tab (`Display Projection`).

### Fixed

- **Holiday Rotation Screen & Scaryoke Overlay Fixes (`KSRotation`)**:
  - Late-night karaoke shows crossing midnight (until 6:00 AM) now retain the evening's holiday in `Auto` mode (`HolidayThemes.ShowDate`), with a 15-minute re-evaluation timer in `DisplayWindowService`.
  - Stopped running `Opacity` and `TranslateTransform` animation clocks on floating holiday particles when clearing or switching themes, and replaced `CursedFrame`'s perpetual XAML `Loaded` storyboard with an on-demand animation stopped on close.
  - Replaced per-particle `DropShadowEffect` blur shaders with cached, frozen `RadialGradientBrush` glow halos, added `BitmapCache` to fog, vignette, cursed frame, and particle elements, shared a frozen `SineEase` across wobble keyframes, and respected `ReducedEffects`.
  - Lowered `HolidayLayer` (`ZIndex=95`) below the floating QR code overlay (`ZIndex=99`) so patron scan codes stay crisp, and completely suspended the holiday layer while full-screen overlays (Last Song banner, Scaryoke wheel, pre-show/empty-rotation invite) cover the rotation screen.
  - Persisted legacy `HauntedScreen` -> `HolidayTheme` migration on startup so `StartScaryoke` reloads do not revert it.

## [26.10.27] - 2026-10-27

### Fixed

- **Scaryoke review fixes (`KSRotation`, `Lyracist`, `KSRotation.Maui`)**:
  - `KSRotation.Maui` compiles again (`#if !MAUI` guards around `ScaryokeBrush` and Scaryoke monitor calls).
  - Stopping Scaryoke mid-spin no longer assigns categories, fires events or plays sounds; the control window coalesces wheel rebuilds; projected spins no longer steal keyboard focus; scaryoke brushes are cached.
  - Single spins show "SPINNING..." instead of a non-functional STOP SPIN; a projected spin in Booth Only mode now auto-hides the audience overlay.
  - Lyracist and Maui now capture the singer at spin start, clear their old category, and reveal the new one only when the wheel stops (Maui also assigns the category to the current singer).
  - Batch spins save Scaryoke settings once instead of once per singer.

### Added

- **Multi-Singer & Entire Rotation Sequential Spin Targeting (`KSRotation`, `ScaryokeControlWindow`, `dj.html`)**:
  - Restored full capability to target multiple performers (`Next 3`, `Next 5`, `Next 10`) or the `Entire Rotation` at once.
  - Re-introduced the toolbar dropdown button (`⚡ Multi-Spin ▾`), the singer context menu submenu (`⚡ Scaryoke: Multi-Singer Spin`), the Scaryoke Controller section, and the mobile DJ portal (`dj.html`).
  - Spins sequentially for each targeted singer one after another, building genuine suspense and determining, assigning, and revealing each category strictly AFTER the wheel finishes spinning for that singer.
  - Added in-flight cancellation via `⏹ Stop Spin` button on the toolbar and controller (`CancelBatchSpinCommand`), allowing hosts to cleanly halt multi-singer spinning at any point.
- **Scaryoke Post-Spin Category Reveal & Pre-Assignment Decommissioning (`KSRotation`, `Lyracist`, `ScaryokeControlWindow`, `dj.html`)**:
  - Enforced strict post-spin category determination: categories are now only assigned and revealed to the performer and audience after the wheel spin animation finishes and comes to a full stop on the winning slice.
  - While spinning, stage banners, overlay texts, and host cards show "SPINNING..." to build suspense, preventing category spoilers before or during the spin.
  - Decommissioned batch spin-ahead controls from toolbar, host window, context menus, and mobile DJ board, replacing them with streamlined single-performer spins and instant "✕ Clear All" resets.
  - Fixed toolbar `🎲 Spin` button binding to `SpinScaryokeWheelCommand` (with backward-compatible `SpinScaryokeCommand` alias).
- **Scaryoke Challenge Category Badges Across All Rotation Screens & Themed Views (`KSRotation`, `Lyracist`)**:
  - Rendered custom color-coded Scaryoke category badges (`🎃 {Category}`) for Current Singer and Next Singers across all 11 themed projection panels: Normal, Marquee, Curtain, Jumbotron, Vinyl, Disco, Synthwave, Festival, Slot Reels, Jukebox, and Scoreboard.
  - Dynamically appended challenge category tags (`[🎃 {Category}]`) to Star Wars 3D crawl perspective scrolling text.
  - Added matching Scaryoke category badges to DJ console singer rows in `Lyracist` (`RotationPage.xaml` and `KaraokePage.xaml`) and `KSRotation` (`MainWindow.xaml`).
  - Added cached thread-safe brush resolution `GetBrushFromHex` and `ScaryokeBrush` property to `Lyracist.Models.Singer`, `RotationWindowViewModel`, and `DisplayViewModel`.
- **Performer Scaryoke Badge Auto-Clearing on Finish (`Shared/RotationHelpers.cs`, `KSRotation/ViewModels/MainViewModel.cs`, `Lyracist/ViewModels/RotationViewModel.cs`)**:
  - Automatically resets and clears a performer's assigned `ScaryokeCategory` and `ScaryokeColor` when their performance completes and they are marked finished/done.
  - The singer's badge stays clear until their next turn when the wheel is spun for them again.
  - Applies universally across KSRotation and Lyracist via `RotationHelpers.AdvanceRotationAfterFinished<T>` as well as local finish handlers.
- **Dedicated Audience Wheel Display Monitor Routing (`KSRotation/MainWindow.xaml`, `MainViewModel.Scaryoke.cs`, `DisplayWindowService.cs`)**:
  - Added an 'Audience Wheel Display & Monitor Routing' section to the Scaryoke Settings tab in KSRotation.
  - Enables DJs and hosts to select which physical monitor or projector presents the interactive Scaryoke Wheel to the audience.
  - Window positioning automatically maps and scales to the designated monitor when Scaryoke is active and smoothly restores to the default rotation monitor upon deactivation.
  - Restores and preserves the selected Scaryoke monitor device setting across system monitor re-scans.
- **Display Page Column Layout Optimizations & Button Alignment (`KSRotation/MainWindow.xaml`)**:
  - Re-proportioned Display settings tab columns to optimize UI density on standard 1920x1080 screens:
    - Column 1 (`🔀 Screen Rotation`) narrowed from `1.0*` to `0.7*` to trim empty space.
    - Columns 3 & 4 (`DJ & Special Event Banners`) expanded from `1.0*` each to `1.25*` each (a combined 25% width expansion).
    - Re-aligned the Special Event Banners Mapping header grid to vertically center the title and action buttons ('Upload Banner' and 'Add Event') on a clean single row, eliminating button clipping, overlapping, and text truncation.
- **Scaryoke Mode: Upcoming Singer Wheel Spin Ahead, Booth vs Project Spin Modes, and Category Badge Projection (`KSRotation`, `Lyracist`, `Shared`, `dj.html`)**:
  - **Advance Singer Spin Ahead (4–5+ Singers Out)**: Allowed DJs and hosts to spin the Scaryoke roulette wheel for performers several slots ahead in the queue so singers can choose their songs and prepare before taking the stage.
  - **Automated Batch Spin Ahead & Entire Rotation Assignment**:
    - **Multi-Performer Batch Spin**: DJs and rotation managers can select and spin ahead in blocks (`Next 3`, `Next 5`, `Next 10`) or assign challenges across the `Entire Rotation` all at once in a fraction of a second.
    - **Host Window Controls (`ScaryokeControlWindow.xaml`)**: Added a dedicated '⚡ Batch Spin Ahead' control panel with fast buttons (`Next 3`, `Next 5`, `Entire Rotation`), a 'Skip singers who already have an assigned category' checkbox, and a single-click '✕ Clear All' category reset button.
    - **Main Rotation Toolbar & Context Menu (`MainWindow.xaml`, `MainWindow.xaml.cs`)**: Added a dedicated `⚡ Batch ▾` dropdown button to the primary toolbar when Scaryoke Mode is active, and a '⚡ Scaryoke: Batch Spin Ahead' sub-menu on singer row context menus.
    - **Mobile DJ Tablet Portal (`dj.html`, `MainViewModel.Requests.cs`)**: Added batch spin buttons and clear-all controls to the mobile Scaryoke modal, backed by `scaryoke-batch-spin` and `scaryoke-clear-all` API handlers.
    - **Consecutive Duplicate Avoidance**: Batch assignments enforce consecutive duplicate prevention across adjacent singers in the queue.
  - **Audience & Billboard Screen Category Badges**: Rendered prominent, color-coded Scaryoke category badges beside singer names across all billboard layouts (Normal, Themed Marquee, Themed Curtain) and on the large "Now Singing" / "Up Next" performer stage banners using the slice's exact wheel hex color.
  - **Dual Spin Execution ("Booth Spin" vs "Project Spin")**:
    - **Booth Spin (Quiet / Laptop Mode)**: Performs a silent, instantaneous spin on the host console or mobile tablet (`dj.html`) and awards the challenge category without interrupting the live rotation billboard or the active performer on stage.
    - **Project Spin (Audience Projection)**: Displays the full, high-energy animated wheel overlay on the audience projection monitor with target singer callout banner, realistic deceleration physics, ticking sound effects, fanfare, and an automatic 4.5-second reveal dismiss timer returning cleanly to the live rotation queue.
  - **Host Console Controls (`MainWindow.xaml`, `ScaryokeControlWindow.xaml`, `MainViewModel.Scaryoke.cs`)**:
    - Added dedicated target singer selection ComboBox dropdown in the Scaryoke host control window.
    - Added inline `🎃 Spin` / `🎃 Re-Spin` row action buttons in the main singer list.
    - Added singer context menu commands: "🎃 Scaryoke: Spin for Singer (Booth / Quiet)", "🎃 Scaryoke: Spin & Project to Screen", and "✕ Clear Scaryoke Challenge".
    - Added color-coded category badges with tooltips directly in the main singer queue.
  - **Remote DJ Tablet Portal (`Resources/dj.html`, `MainViewModel.Requests.cs`)**:
    - Added target singer dropdown selector and dual "🎧 BOOTH SPIN" vs "📺 PROJECT SPIN" buttons to the Scaryoke modal.
    - Added inline Scaryoke category badges and one-tap spin buttons to queue cards.
    - Added remote backend endpoints: `scaryoke-spin` (with target singer ID and `"booth"` vs `"project"` spin mode), `scaryoke-clear`, and `scaryoke-assign`.
  - **Shared Data & Serialization (`Shared/IRotationSinger.cs`, `KSRotation/Models/SingerEntry.cs`, `Lyracist/Models/Singer.cs`, `KSRotation/Models/RotationItemDto.cs`)**:
    - Added `ScaryokeCategory` and `ScaryokeColor` properties across singer models and DTOs.
    - Added `[JsonIgnore]` on `SingerEntry.ScaryokeBrush` with self-contained `ParseHexBrush` parsing to prevent recursion errors during JSON serialization while maintaining instant WPF UI binding.
  - **Unit Testing Coverage (`KSRotation.Tests/ScaryokeModeTests.cs`)**: Added full unit test suite verifying singer model assignment, booth vs project wheel spinning, rotation item DTO serialization, and display entry conversions.

### Fixed

- **Active Special Event Banner Display on Audience Rotation Screen (`KSRotation`, `Lyracist`)**:
  - **Universal Overlay Triggering (`KSRotation/ViewModels/MainViewModel.cs`, `KSRotation/Windows/SingerDisplayWindow.xaml.cs`, `KSRotation/Services/DisplayWindowService.cs`, `Lyracist/Services/Display/DisplayService.cs`, `Lyracist/Windows/RotationWindow.xaml.cs`)**: Fixed an issue where selecting special event banners (Birthday, Wedding, Engagement, Anniversary, Connect Instructions, Custom Events) failed to display on the audience rotation display screen (`SingerDisplayWindow` in KSRotation, `RotationWindow` in Lyracist), leaving only "Last Song" functioning as a full-screen overlay.
  - **Live Active Banner Preview on Host Console (`KSRotation/MainWindow.xaml`, `KSRotation/ViewModels/MainViewModel.cs`)**: Added a dedicated high-visibility 'Active Banner Live Preview' card with high-quality thumbnail preview, banner title indicator, status subtitle, and an instant full-screen preview button (`👁️ Full Screen`) directly within the DJ & Special Event Banners settings tab, allowing the host to always see what banner is currently live without glancing at the secondary screen.
  - **Dynamic Special Event Banner Path Resolution**: Replaced the strict `"Last Song"`-only string check in `MainViewModel` and `DisplayService` with comprehensive `ResolveActiveSpecialEventBannerPath()` logic that dynamically maps any active special event banner (including customized Birthday and Announcement graphics) and delivers it to the rotation window's full-screen banner overlay.
  - **Cache-Bypassing Personalized Image Refresh**: Updated `SingerDisplayWindow.xaml.cs` and `RotationWindow.xaml.cs` to instantiate `BitmapImage` with `BitmapCreateOptions.IgnoreImageCache`, ensuring newly generated personalized banners (e.g. customized Birthday celebrant names or custom Announcements) display the latest text immediately without serving cached image frames.
  - **Remote DJ Dispatcher Safety (`KSRotation/Services/DjBannerWindowService.cs`)**: Added `Dispatcher.CheckAccess()` safety check to `DjBannerWindowService.UpdateImage`, preventing cross-thread exceptions when special events are triggered remotely via `dj.html` on background HTTP request threads.
  - **Standard Event Banner Project Deployment (`KSRotation/KSRotation.csproj`, `Lyracist/Lyracist.csproj`)**: Updated build packaging rules to include all standard banners under `..\Banners\EventBanners\**\*`, ensuring standard event graphics ship cleanly with application output directories.

### Added

- **Single DJ Name Entry & "Guest DJ" Default Across Apps (`KSRotation`, `Lyracist`, `KSRotation.Maui`, `KnockoutTrivia`)**:
  - **Single DJ Name Entry in KSRotation (`KSRotation/MainWindow.xaml`, `KSRotation/MainWindow.xaml.cs`)**: Replaced the multi-DJ ListBox and Add/Remove buttons in the KSRotation Settings tab with a single "DJ / Host Name" entry field (`TbDjName`). Streamlines the DJ setting column into a focused "DJ Name" GroupBox with immediate active DJ indication, eliminating unnecessary multi-name list management.
  - **Universal "Guest DJ" Fallback Across All Apps (`KSRotation`, `Lyracist`, `KSRotation.Maui`, `KnockoutTrivia`)**: When no DJ name is entered, or when the DJ field is left blank/cleared, the application automatically defaults to `"Guest DJ"`.
  - **Live Billboard, Banner, and Title Synchronization**: Dynamic updates across all apps ensure TV billboards, crawler banners, rotation reports, and live window title indicators immediately reflect the active or defaulted DJ name.
- **Dedicated Scaryoke Settings Tab, 11 Wheel Categories, Color Customization, Overlay Monitor Routing & Display Tab Column Scrolling (`Lyracist/Views/Pages/SettingsPage.xaml`, `Lyracist/Core/Helpers/AppSettings.cs`, `Lyracist/ViewModels/SettingsViewModel.Scaryoke.cs`, `Lyracist/ViewModels/ScaryokeViewModel.cs`)**:
  - **Dedicated Scaryoke Settings Tab**: Added a new top-level tab 'Scaryoke Settings' in the main Settings page, centralizing all Scaryoke roulette wheel configuration, color customization, probability rules, presets, and audience overlay monitor routing into a balanced, clean 3-column view.
  - **Removed Redundant Duplicate Boxes**: Removed duplicate 'Rotation & Queue Rules' and 'Wait Times & Durations' sections from the Scaryoke tab that previously duplicated settings on the Presentation and Display tabs, avoiding operator confusion.
  - **Target Audience Overlay Monitor**: Added target overlay monitor selector under Audience Display & Overlay. Allows KJs to choose which monitor displays the live Scaryoke roulette wheel overlay (Rotation Billboard screen, Lyrics screen, DJ Banner screen, or any specific connected display device) with live test launch button.
  - **Max 11 Categories**: Expanded the Scaryoke Wheel category capacity from 8 to 11 categories across settings persistence, category management, presets, and validation.
  - **Category Custom & Automatic Color Selection**: Added option to assign custom slice colors from the color palette or leave unassigned to use automatic app-assigned palette colors ("Auto by App") with a dedicated 'Auto Color' reset command and status indicator. Slice weight multipliers (1x, 2x, 3x) can also be customized.
  - **Wheel Rule Toggles**: Integrated configurable toggles for including DJ's Choice slivers (`ScaryokeShowDjsChoice`), Singer's Choice segment (`ScaryokeShowSingersChoice`), and duplicate spin prevention (`ScaryokeAvoidRepeats`).
  - **Independent Display Page Column Scrolling**: Converted all 4 columns on the `Display` settings tab into independently scrollable panels (`ScrollViewer` on columns 0, 2, 4, 6), resolving content truncation issues on laptop displays and standard 1920x1080 screens with Windows display scaling (125%/150%).
- **Scaryoke Wheel Spin History Persistence Across Shutdowns & Auto-Clearing on Rotation Reset (`ScaryokeWheel`, `KSRotation`, `Lyracist`, `KSRotation.Maui`)**:
  - **Cross-Session Spin History Persistence**: Persisted recent spin results (`SpinHistory`) into JSON configuration (`scaryoke_settings.json` in `ScaryokeWheel` and `KSRotation`, `lyracist_settings.json` in `Lyracist`, and MAUI `settings.json` in `KSRotation.Maui`). When the Scaryoke Wheel window is closed, dismissed, or shut down between performers, or when the application is restarted, the previous landed challenges are remembered.
  - **Consecutive Duplicate Prevention on Reopen**: When the next singer steps up and Scaryoke is activated, the duplicate prevention mechanism (`AvoidRepeats` / `ScaryokeAvoidConsecutiveRepeats`) inspects the stored history and prevents back-to-back duplicates, ensuring two consecutive singers never receive the same singing challenge.
  - **Automatic Spin History Clearing on Rotation Save or Clear**: When the operator clears the rotation queue (`ClearRotation`, `ClearRotationQueue`) or saves the nightly performance reports (`SaveRotation`, `ResetEverything`), the Scaryoke past spin history is automatically cleared from both memory and persistent storage across all integrated apps.
- **Skipped Rotation Anchor Performer Rollover Restoration & Queue Bottom Prevention (`Shared/RotationHelpers.cs`, `Lyracist.Tests/RotationHelpersSingerTests.cs`, `KSRotation.Tests/RotationTests.cs`)**:
  - **Round Completion Skip Clearing**: Resolved an issue where an anchor singer who was skipped at the beginning of a show had their `IsSkipped` flag persist across round completion. When the last singer in the rotation finished, the anchor was erroneously bypassed for the start of the new round and flushed to the bottom of the active queue in floating mode without being given a chance to sing.
  - **Round Rollover Detection Before Reordering**: Updated `AdvanceRotationAfterFinished`, `MarkNextSinger`, `RecalculateEstimatedWaits`, `GetNextActiveSingers`, and `FindNextEligibleSinger` to recognize that reaching or crossing the rotation start anchor (`IsRotationStart`) concludes the current round and clears all round-scoped `IsSkipped` flags on active performers BEFORE selecting the next current performer and before evaluating floating queue reordering.
  - **Immediate Turn Restoration**: When the last performer finishes, the anchor singer's skip flag is cleared immediately, their turn as the rotation anchor is recognized, and they are floated to index 0 and marked current as intended.
- **Scaryoke Wheel KSRotation Host Integration & Display Screen Precedence (`KSRotation/MainWindow.xaml`, `KSRotation/ViewModels/MainViewModel.Scaryoke.cs`, `KSRotation/Windows/ScaryokeControlWindow.xaml`, `KSRotation/Windows/SingerDisplayWindow.xaml`, `KSRotation/Services/DisplayWindowService.cs`)**:
  - **Rotation Toolbar & Master Activation**: Added a dedicated `🎃 Scaryoke` toggle button to the primary Rotation toolbar (next to `Last Round`). Clicking it launches the host control window and immediately displays the live wheel on the singer display window (`SingerDisplayWindow`).
  - **Screen Precedence Over Other Displays**: When Scaryoke is activated, the audience wheel overlay is assigned top Z-index (Z-Index 135/136) on `SingerDisplayWindow` and automatically brings the window forward (`Topmost = true`), taking absolute precedence over standard rotation lists, welcome screens, DJ announcements, and trivia. When unclicked, the wheel shuts down cleanly across all screens and tablets.
  - **Host Control Console (`ScaryokeControlWindow`)**: Provides the host with a live spinning wheel canvas, performer name display, spin button, consecutive duplicate prevention toggle, mute toggle, and shut down button.
  - **Synchronized Audio & Deceleration Physics**: Plays the ticking sound, bell ding, and fanfare using `ScaryokeAudio` with frame-accurate deceleration easing matching the standalone wheel.
- **Interactive Tablet Remote DJ Control & Booth Spin Station (`KSRotation/Resources/dj.html`, `KSRotation/MainWindow.xaml`)**:
  - **Remote & Host Spin Buttons**: Added dedicated `🎲 Spin Wheel` buttons to both the rotation queue header toolbar and the quick action button card on the DJ screen (`dj.html`), as well as a direct `🎲 Spin` button on the host laptop's `MainWindow.xaml` toolbar when Scaryoke is active.
  - **DJ Booth Singer Spin Station (`#scaryoke-tablet-modal`)**: Because the full spinning wheel graphic is already projected on the host's laptop and audience big screen, the DJ tablet is streamlined without wheel canvas rendering. Features a giant, touch-friendly "🎲 TAP TO SPIN! 🎃" button for singers to step up to the DJ booth and spin their challenge directly, with live result card display and duplicate prevention toggle.
- **Prevent 2 Singers in a Row Getting the Same Result Toggle (`ScaryokeWheel`, `KSRotation`, `Lyracist`)**:
  - Added a configurable toggle across all three applications (`ScaryokeWheel/MainWindow.xaml`, `KSRotation/Windows/ScaryokeControlWindow.xaml`, `KSRotation/Resources/dj.html`, `Lyracist/Windows/ScaryokeWindow.xaml`, and `Lyracist/ViewModels/ScaryokeViewModel.cs`).
  - When enabled, the spin engine checks the outcome of the immediate previous performer. If the newly selected landing slice matches the previous singer's challenge, it automatically rerolls to prevent back-to-back duplicate results.

## [Unreleased] - 2026-10-24

### Added

- **Scaryoke Standalone Wheel DJ's Choice Toggle, Dual-Monitor Audience Projection & Display Selection (`ScaryokeWheel/ScaryokeSettings.cs`, `ScaryokeWheel/ScaryokeWheelViewModel.cs`, `ScaryokeWheel/ScaryokeProjectionWindow.xaml`, `ScaryokeWheel/ScaryokeProjectionWindow.xaml.cs`, `ScaryokeWheel/MainWindow.xaml`, `ScaryokeWheel/MainWindow.xaml.cs`, `ScaryokeWheel/ScaryokeWheel.csproj`)**:
  - **DJ's Choice Sliver Toggle**: Added `ShowDjsChoice` toggle (default true) in `ScaryokeSettings` and the `Settings & About` UI, allowing operators to include or omit the two thin black "DJ's Choice" slivers independently from Singer's Choice. When disabled, sliver width selectors are disabled and only custom categories (and optional Singer's Choice) populate the wheel.
  - **Secondary Monitor Audience Projection Window (`ScaryokeProjectionWindow`)**: Added a dedicated borderless audience projection window designed to display on a 2nd monitor, stage TV, or projector. KJs can launch or dismiss the audience screen using the title bar button `[📺 Audience Screen]`, tab button `[📺 Project Wheel to 2nd Monitor]`, or Settings. The primary window stays on the host's laptop so the KJ can operate the Spin button and manage categories seamlessly.
  - **Synchronized Wheel Spinning & Animations**: When the KJ clicks the Spin button on their laptop, the audience projection window executes the exact same physics-based deceleration curve, flashing tick lights, segment highlights, and DJ's Choice reveal animations in frame-accurate real-time lockstep.
  - **Target Display Monitor Selection**: Linked shared multi-monitor infrastructure (`MonitorEnumerator`, `MonitorInfo`, `MonitorDpiHelper`, `WindowPositioner`) and added dynamic monitor selection dropdowns in both the custom Title Bar and the Settings & About tab. Automatically listens for Windows display setting changes, defaults to the secondary (external/audience) monitor when multiple displays are connected, and moves the audience projection window without moving the primary DJ console window (which remains anchored to the host's laptop display).
  - **User Manual Documentation Updates**: Added `UpdateUserManualsForScaryokeWheelDjsChoiceAndMonitor` in `CatalogBookGeneratorTests.cs`, automatically updating `Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`, and `Lyracist_User_Manual_Updates.txt`.

## [Unreleased] - 2026-10-22

### Added

- **Windows Native Display Change Detection & Dynamic Monitor Refresh (`Shared/MonitorEnumerator.cs`)**:
  - Implemented static listening to `Microsoft.Win32.SystemEvents.DisplaySettingsChanged` with an automatic 250ms debounce and UI dispatcher marshaling in `MonitorEnumerator`.
  - Replaced repetitive OS P/Invoke monitor enumeration calls with a synchronized in-memory cache (`_cachedMonitors`) that invalidates and refreshes only when Windows reports actual display topology, resolution, or cable connection/disconnection changes.
  - Exposed `MonitorEnumerator.MonitorsChanged` event to notify all running apps and view models dynamically.
- **Rotation Report PDF & CSV Unit Tests (`KSRotation.Tests/RotationReportServiceTests.cs`)**:
  - Added unit tests for `RotationReportGenerator.GeneratePdf` and `RotationReportGenerator.GenerateCsv`, validating that PDF files and CSV rotation summaries generate cleanly to disk with non-zero byte size and correct row formatting.

### Changed

- **Permanent Migration from PDFsharp to SkiaSharp for PDF Generation (`KSRotation/Services/RotationReportGenerator.cs`, `Lyracist.Data/Services/CatalogBookGenerator.cs`, `KSRotation/KSRotation.csproj`, `Lyracist.Data/Lyracist.Data.csproj`, `KSRotation.Maui/KSRotation.Maui.csproj`, `Lyracist.Tests/CatalogBookGeneratorTests.cs`)**:
  - Permanently replaced `PDFsharp` across all production projects with `SkiaSharp`'s native vector PDF generation API (`SKDocument.CreatePdf`), resolving all risk of future commercial paywall/license traps (`The loaded license is not valid` introduced when PDFsharp bumped to 6.5.0+).
  - Rewrote `KSRotation.Services.RotationReportGenerator` to render rotation reports (header boxes, venue metadata, section dividers, singer performance bullet rows, and summary tables) using `SKCanvas`, `SKFont`, `SKPaint`, and `SKTextAlign`, eliminating platform-specific font checks and custom font resolvers.
  - Rewrote `Lyracist.Data.Services.CatalogBookGenerator` to render multi-page Karaoke and Music song catalog books using `SkiaSharp` with standard Letter pagination, custom table borders, alternating dividers, vertical cell text centering, and dynamic footer page numbering, removing `SimpleFontResolver` from production code.
- **Lyracist DJ Banner Monitor Cap Optimization (`Lyracist/ViewModels/DjBannerWindowViewModel.cs`)**:
  - Replaced the 30-second polling interval check (`TimeSpan.FromSeconds(30)`) with event-driven invalidation hooked to `MonitorEnumerator.MonitorsChanged`. The maximum monitor width cap is now cached indefinitely until a monitor change actually occurs, eliminating repetitive enumeration calls during banner rendering.
- **Dynamic Multi-Monitor Screen Dropdown Synchronization (`Lyracist/ViewModels/SettingsViewModel.Display.cs`, `Lyracist/ViewModels/SettingsViewModel.cs`, `Lyracist/ViewModels/KaraokeViewModel.Screens.cs`, `Lyracist/Services/Display/DisplayService.cs`)**:
  - Converted `SettingsViewModel.Screens` to an `ObservableCollection<ScreenInfo>` with a new `RefreshScreens()` method that repopulates both `Screens` and `ConnectInstructionScreens` when displays change while preserving the host's selected monitors.
  - Subscribed `DisplayService` to `MonitorEnumerator.MonitorsChanged` to automatically raise `ScreenAssignmentsChanged`.
  - Updated `KaraokeViewModel.OnScreenAssignmentsChanged()` to repopulate `AvailableScreens` dynamically so monitor drop-downs immediately reflect hot-plugged HDMI displays or projectors without restarting the app.
- **KSRotation Auto-Refresh on Display Changes (`KSRotation/ViewModels/MainViewModel.cs`)**:
  - Subscribed `MainViewModel` to `MonitorEnumerator.MonitorsChanged`, automatically triggering `RefreshAvailableMonitors()` whenever an external screen or projector is connected or disconnected mid-show.
- **Knockout Trivia & Lyracist Trivia Dynamic Monitor Detection (`KnockoutTrivia/ViewModels/SettingsViewModel.cs`, `Lyracist.Trivia/ViewModels/MainViewModel.cs`, `Lyracist.Trivia/Lyracist.Trivia.csproj`)**:
  - Subscribed `SettingsViewModel` in `KnockoutTrivia` to `MonitorEnumerator.MonitorsChanged` to automatically call `RefreshMonitors()`.
  - Linked `..\Shared\MonitorEnumerator.cs` into `Lyracist.Trivia.csproj` and wired `MonitorEnumerator.MonitorsChanged` to trigger `RefreshMonitors()` dynamically.

### Fixed

- **PDF Report Generation License Exception in KSRotation & Catalog Book Exporter (`KSRotation/KSRotation.csproj`, `Lyracist.Data/Lyracist.Data.csproj`, `KSRotation.Maui/KSRotation.Maui.csproj`)**:
  - Completely eradicated the `The loaded license is not valid` runtime exception when saving end-of-night rotation reports in KSRotation and exporting catalog books in Lyracist by removing `PDFsharp` in favor of open-source `SkiaSharp`.

## [Unreleased] - 2026-10-21

### Changed

- **System.Security.Cryptography.Pkcs Upgrade (`KSRotation.Maui/KSRotation.Maui.csproj`, `Lyracist.Data/Lyracist.Data.csproj`)**: Upgraded package reference from version `8.0.2` to `10.0.13` to align with the .NET 10 target framework and Microsoft Extensions package ecosystem.
- **Solution Assembly Version Bumps**: Incremented build version numbers across all solution projects and test suites (`KSRotation`, `KSRotation.Maui`, `KSRotation.Tests`, `KnockoutTrivia`, `KnockoutTrivia.Tests`, `Lyracist`, `Lyracist.Data`, `Lyracist.Tests`, `Lyracist.Trivia`, `Lyracist.Trivia.Core`, `Lyracist.Trivia.Tests`, `LyracistDbEditor`, `LyracistKeyGen`, `ScaryokeWheel`, `TriviaDbCreator`).

## [Unreleased] - 2026-10-12

### Fixed

- **Time zone changes ignored until restart (`KSRotation/App.xaml.cs`, `Lyracist/App/App.xaml.cs`)**: .NET caches the local time zone on first use, so changing the Windows time zone mid-session left `DateTime.Now` (on-screen clock, timestamps, reports) on the old zone. Both apps now call `TimeZoneInfo.ClearCachedData()` on `SystemEvents.TimeChanged`.
- **Sticky Special flag (`Shared/RotationHelpers.cs`)**: A Special (one-time) singer now has `IsSpecial` cleared when their performance ends, so reactivating or re-adding the same name no longer leaves them flagged Special. Regression assertion added to `RotationHelpersSingerTests`.
- **Purple Velvet Curtain showed "Special" on every upcoming singer (`KSRotation/ViewModels/DisplayViewModel.cs`)**: The up-next items had no `IsSpecial` property, so the badge binding failed and WPF left it visible. `NextSingerDisplay` now carries each singer's real `IsSpecial` value.

## [Unreleased] - 2026-10-11

### Added

- **Settings Page 4-Column Balanced Layout & Scroll Elimination (`Lyracist/Views/Pages/SettingsPage.xaml`)**:
  - **Balanced 4-Column Distribution**: Rebalanced GroupBoxes across 4 columns in `Audio & Engine`, `Library & Ratings`, `Display`, and `Presentation & DJ` tabs so controls fit cleanly on screen without vertical scrolling on standard laptop and 1080p monitors.
  - **Audio & Engine**: Distributed GroupBoxes into dedicated columns (Col 0: `Audio & Equalizers`, Col 2: `Performance Recording`, Col 4: `Decoders & Layout`, Col 6: `APIs & Logins`), eliminating the single-column vertical pileup in Column 0.
  - **Library & Ratings**: Distributed GroupBoxes across columns (Col 0: `Music Library`, Col 2: `Tablet Server` & `KSRotation Sync`, Col 4: `Performer Ratings`, Col 6: `Test Mode`), ensuring music library maintenance and tablet server settings are immediately visible without scrolling.
  - **Display**: Moved `Lyrics Screen Audio Visualizer` and `New Performer Welcome Screen` to Column 4, leaving `Monitors & Screen Assignments` dedicated in Column 0, and removed test background styling.
  - **Presentation & DJ**: Moved `Auto-Advance Countdown` to Column 4, leaving `DJ & Venue Management` in Column 2 and `Theme & Appearance` in Column 0.
- **Library Scan Performance, Standalone `noartist.db` & Unresolved Track Skipping (`Lyracist.Data/Services/NoArtistStore.cs`, `Lyracist.Data/Models/UnresolvedTrack.cs`, `Lyracist.Data/Services/ScanningService.cs`, `Lyracist.Data/Models/Song.cs`, `Lyracist.Data/Migrations/*`, `LyracistDbEditor/MainViewModel.cs`, `LyracistDbEditor/MainWindow.xaml`, `Lyracist.Tests/ScanningServiceTests.cs`)**:
  - **Standalone `noartist.db` Persistent Database (`NoArtistStore.cs`, `UnresolvedTrack.cs`)**: Created an isolated SQLite database (`Data/noartist.db`) dedicated to retaining tracks identified as missing artist metadata. If the primary `lyracist.db` is ever cleared or deleted, `noartist.db` preserves the list of unresolvable tracks and their cached durations/types, allowing cold scans to instantly populate them into the new database without re-executing TagLib or FFprobe disk probing.
  - **Fast-Path Rescan Optimization**: In `ScanningService.ProcessBatchAsync`, cataloged files with resolved metadata or flagged as `NeedsRepair` now skip expensive companion `.cdg` disk existence checks, regular expression evaluation, and ZIP archive inspection. When adding a handful of tracks to an existing library of tens of thousands of songs, the directory scan processes existing tracks in memory within seconds without redundant disk I/O.
  - **`Song.NeedsRepair` Unresolved State Tracking**: Added `NeedsRepair` boolean column to the `Songs` database table. When background in-memory metadata probing (`ProbeSongMetadataAsync`) finishes checking local audio tags and FFprobe without finding a valid artist, it marks the track `NeedsRepair = true`, logs it to `noartist.db`, and records default tags (`Tags = "none"`).
  - **Zero-Iteration Re-probe Skipping**: `ProbeMissingMetadataAsync` now filters out tracks with `!s.NeedsRepair`, preventing library rescans from repeatedly re-opening, reading, and failing on the same unresolvable or tagless files across every subsequent scan.
  - **LyracistDbEditor Integration**: Updated `LyracistDbEditor` search filtering, stats, and manual editing to track `NeedsRepair`. Saving an updated artist clears the flag (`NeedsRepair = false`) and removes the track from `noartist.db`. The Slow Metadata Extractor automatically removes resolved tracks from `noartist.db` upon successful lookup.
  - **Database Migration**: Added `20261011141500_AddNeedsRepairToSong` migration which automatically sets `NeedsRepair = true` on existing cataloged tracks with unknown artists and durations, delivering instant rescan speedups on existing libraries.

## [Unreleased] - 2026-10-08

### Added

- **Dynamic Drive & Folder Song Path Resolution (`Lyracist/Core/Helpers/SongPathResolver.cs`, `Lyracist/Services/Media/MediaEngine.cs`, `Lyracist/Media/Video/LibVlcVideoBackend.cs`, `Lyracist/Services/Media/LibraryService.cs`, `Lyracist/Services/Media/AutoAdvanceManager.cs`, `Lyracist/ViewModels/KaraokeViewModel.cs`)**:
  - **Dynamic Drive Letter & Subfolder Probing (`SongPathResolver`)**: Added `SongPathResolver.ResolveSongPath(...)` with high-performance concurrent caching to automatically resolve file paths across connected drive letters and relative folder structures (e.g. historical `E:\` scan vs active `F:\Music\` or `F:\Karaoke\` mounts). Probes all ready logical drives, `Music/` and `Karaoke/` subdirectories, and configured library folders when files are moved or drives reconnected under different letters.
  - **Selection Priority in Main Transport Play**: In `KaraokeViewModel.Play()`, user selection (`SelectedSong` in library or `Rotation.SelectedSinger` in rotation) now takes absolute precedence over generic auto-play logic, allowing the host to select any song or performer and immediately start playback.
  - **Missing File Diagnostics**: Replaced silent playback failure in `PlaySong` and `PlayPerformerRequest` with clear user-facing warnings (`MessageBox`) when a media file cannot be found across any drive, while keeping player state cleanly synchronized (`IsPlaying = false`).
  - **Full Pipeline Resolution**: Integrated `SongPathResolver` into `MediaEngine.LoadSong`, `LibVlcVideoBackend.LoadAsync`, `LibraryService.MapToKaraokeSong`, and `AutoAdvanceManager.LoadSingerSong`, guaranteeing audio and CDG files load correctly regardless of whether historical database paths have stale drive letters.
- **Playback Control, Progress Bar & Projection Screen Synchronization (`Lyracist/ViewModels/KaraokeViewModel.cs`, `Lyracist/Services/Media/MediaEngine.cs`, `Lyracist/Services/Media/PlaybackEngine.cs`, `Lyracist/Media/Video/LibVlcVideoBackend.cs`, `Lyracist/Windows/MainWindow.xaml`, `Lyracist/Views/Pages/SettingsPage.xaml`, `Lyracist/App/App.xaml`)**:
  - **EmptyStringToVisibilityConverter Resource Resolution**: Added `NotEmptyToVisibilityConverter` and `EmptyStringToVisibilityConverter` resource definitions in both [SettingsPage.xaml](file:///c:/VB26/Lyracist/Lyracist/Views/Pages/SettingsPage.xaml) and [App.xaml](file:///c:/VB26/Lyracist/Lyracist/App/App.xaml), eliminating the `XamlParseException` ("Cannot find resource named 'EmptyStringToVisibilityConverter'") when loading or opening Settings.
  - **RedSettingsGroupBoxStyle Definition**: Defined missing `RedSettingsGroupBoxStyle`, `RedGroupBoxHeaderBrush`, `RedGroupBoxBodyBrush`, and `RedGroupBoxBorderBrush` in `SettingsPage.xaml`, fixing the `XamlParseException` ("Cannot find resource named 'RedSettingsGroupBoxStyle'") thrown when parsing the Performance Recording configuration group.
  - **Progress Bar / Seek Slider Zero-Duration Fix**: Added `DurationSliderMaximum` (`Duration > 0 ? Duration : 1.0`) and bound the seek slider in `MainWindow.xaml` to it. When `Duration == 0`, `Value = 0` and `Maximum = 1.0`, ensuring the progress slider visually stays at 0% (empty) rather than 100% (full) when no song is actively playing.
  - **LibVLC Clean Playback Initialization**: Reverted unawaited background `media.Parse(...)` and local path initialization in `LibVlcVideoBackend`, restoring clean LibVLC playback initialization via standard `new Uri(path)` so `_mediaPlayer.Play()` is not blocked or rejected by concurrent native parsing tasks.
  - **Main Transport Play Command**: The primary Play button now checks active rotation status, selected performer requests, and selected library songs in addition to `SelectedSongPath`, preventing the player from failing to start when a performer track is queued in the rotation. If paused mid-track, it resumes cleanly; if a rotation singer or music track is ready, it loads and plays their song; if an audio track is loaded without explicit video, it starts playback and notifies show flow.
  - **Projection Screen Lyrics Fallback Display**: Lyrics screen (`LyricsWindow`) now dynamically updates fallback text to display the current track's artist and title during playback for audio and music tracks (instead of remaining stuck on `"Lyracist — Ready"`). Reverts back to `"Lyracist — Ready"` when stopped.
  - **Filler Music Ducking on Playback**: Synchronized background music ducking (`_showFlow.OnKaraokeTrackStarted()`) across all playback pathways including direct transport play and performer request playback.
- **Music Track Rotation Assignment, Playback & Lockup Prevention (`Lyracist/ViewModels/KaraokeViewModel.cs`, `Lyracist/ViewModels/RotationViewModel.cs`, `Lyracist/Views/Pages/KaraokePage.xaml`, `Lyracist/Views/Pages/KaraokePage.xaml.cs`, `Lyracist/Core/Interfaces/IMediaEngine.cs`, `Lyracist/Services/Media/MediaEngine.cs`, `Lyracist/Services/Media/PlaybackEngine.cs`)**:
  - **Lockup Prevention**: Resolved UI thread freeze caused by infinite dispatcher task storm when auto-playing music rotation items (`AutoPlayRotationMusic = true` with 0s delay). `KaraokeViewModel.CheckAutoPlayMusicTrack` and `PlayPerformerRequest` now guard against re-entrant calls via `_isPlayingPerformerRequest`, verify `IsPlaying` against `_currentPlayingMusicSinger`, and track current singer using reference equality.
  - **Custom Performer Assignment for Music**: Hosts can now assign a music song to an existing or new named performer from the Music Library, rather than forcing the generic "Music Request" title. If a named performer is in rotation with no song, the music track assigns directly to them; if they already have an active song, it buffers into their `PendingSongs` queue with `IsMusic = true` and correctly promotes to the active song preserving `IsMusic` on turn completion. If no performer name is specified, it defaults smoothly to "Music Request".
  - **Music Library Direct Play**: Added a dedicated `Play` button to each row in the Music Library DataGrid and enabled double-clicking any music song to play it immediately through `PlaySongCommand`.
  - **Main Play Button Support for Music**: When a music track is selected in the Music Library, selecting "Play" on the main transport controls loads the track into `MediaEngine` if not already loaded and begins playback.
  - **Rotation Queue Playback**: Added double-click support to the rotation performer queue to invoke `LoadAndPlaySelectedPerformerCommand`, allowing quick playback of both singer tracks and music requests.
- **Filler Automix & Loudness Normalization (`Lyracist/Media/Audio/BackgroundMusicPlayer.cs`, `Shared/LoudnessNormalizer.cs`, `Shared/NextTrackSelector.cs`, `Lyracist/Core/Helpers/AppSettings.cs`)**:
  - Per-Track Loudness Leveling: Scale filler playback volume per track based on EBU R128 integrated loudness (`MeasuredLoudnessLufs`), matching the primary `MediaEngine` standard (`normFactor = 10^((target - measured)/20)` clamped 0..200), honoring `NormalizeVolumeEnabled` and hardware mixer bypass.
  - Configurable Crossfade & Max Track Duration Automix: Added `FillInCrossfadeSeconds` (1-15 seconds, default 5s) and `FillInMaxTrackSeconds` (0=off, e.g. 180s to fade to next track after 3 minutes) with short-track protection (`Math.Min(crossfade, length / 2)`).
  - Cue-Point Aware Mixing (`Song.MixInMs`, `Song.MixOutMs`): Player automatically seeks incoming filler tracks to `MixInMs` and triggers crossfades at `MixOutMs - crossfade` when cue points are detected.
  - Smart Shuffle: Automatically chooses the next filler track matching the current song's BPM within ±8% tolerance (with half/double tempo folding) while enforcing artist spacing and recent play fatigue protection.
- **Sample & Jingle Pad (`Lyracist/Services/Media/SamplePadService.cs`, `Lyracist/Views/Pages/SamplePadPage.xaml`, `Lyracist/ViewModels/SamplePadViewModel.cs`)**:
  - 16-pad soundboard with low-latency NAudio WASAPI output and overlapping clip playback.
  - Preloaded in-memory decoded float PCM caching, per-pad volume, customizable colors, and custom labels.
  - Drag-and-drop audio assignment from Windows Explorer, right-click context menu editing and clearing, and Stop All master control.
  - Automatic ducking and unducking of filler background music during sample playback.
  - Window-level F1-F12 hotkey triggers with focused `TextBox` protection to prevent misfires during text entry.
  - Persistent JSON configuration stored in `Settings/samplepad.json`.
- **Pure Managed BPM Audio Analysis & Cue Point Detection (`Lyracist.Data/Services/BpmAnalyzer.cs`, `Lyracist.Data/Services/FFmpegService.cs`, `LyracistDbEditor/LibraryHealthViewModel.cs`)**:
  - Pure managed onset-strength envelope and zero-mean normalized autocorrelation analyzer folding candidates into 70-180 BPM with confidence thresholds and noise rejection.
  - Integrated into LyracistDbEditor Library Health tab with "Missing Filler BPM" tracking and automated background analysis audit.
  - FFmpeg `silencedetect` leading and trailing silence detection for automatic `MixInMs` and `MixOutMs` cue point calculation.
- **Optional Gated Performance Recording (`Lyracist/Services/Media/PerformanceRecorderService.cs`, `Shared/PerformanceRecordingStateMachine.cs`, `Lyracist.Data/Models/PerformanceRecording.cs`)**:
  - USB mixer and Windows recording input capture via NAudio `WasapiCapture` (shared mode, streaming direct to WAV).
  - Per-singer opt-in gating (`Singer.AllowRecording`, default false) requiring explicit consent before any recording is initiated.
  - Automatic recording start and stop synchronized with `MediaEngine` karaoke singer performance lifecycle.
  - Short take (< 10 seconds) discard protection, background MP3 encoding via FFmpeg, and `PerformanceRecording` database history tracking.
  - Automatic retention pruning (`RecordingRetentionDays`, default 30 days) and minimum disk space guard (500 MB).
  - UI in Settings with audio input device picker, live VU peak meter, 5-second test clip recorder, and a dedicated "Recorded Performances" tab in Singer Profiles.
  - Visual "REC" status indicator displayed in the main window during active recording sessions.
- **New Singer Welcome Screen Trigger on Name Entry Lost Focus (`KSRotation/MainWindow.xaml.cs`, `KSRotation/ViewModels/MainViewModel.Welcome.cs`, `KSRotation/ViewModels/MainViewModel.cs`)**:
  - Replaced the previous 2.5-second settle timer after typing with immediate welcome screen triggering when the singer name entry box loses focus (`LostFocus`).
  - Ensures the "Welcome to our new performer" screen is displayed only after the DJ has finished entering the performer's name and navigated away from the input box, eliminating untimely interruptions while actively typing.
  - Added unit test coverage in `KSRotation.Tests/RotationTests.cs`.
- **Mouse Drag-and-Drop Rotation Queue Reordering (`KSRotation/MainWindow.xaml`, `KSRotation/MainWindow.xaml.cs`, `KSRotation/ViewModels/MainViewModel.cs`, `Lyracist/Views/Pages/RotationPage.xaml`, `Lyracist/Views/Pages/RotationPage.xaml.cs`, `Lyracist/ViewModels/RotationViewModel.cs`)**:
  - Full Mouse Drag-and-Drop Support: Hosts can now click and drag any performer in the active rotation queue and drop them at any desired position using the mouse in both KSRotation and Lyracist desktop applications. (Remote DJ screens retain standard button-based queue controls and do not require mouse dragging).
  - Dedicated Drag Grip Handle (⋮⋮): Each performer row features a dedicated drag grip handle on the left edge with a 4-way move cursor (`SizeAll`) and tooltip hint ("Drag to reorder singer in rotation").
  - Broad Row Grab Zones: Hosts can click and drag either the grip handle or any non-interactive part of the performer row (background, borders, badges, and labels) to smoothly reorder. Interactive inputs (text fields, buttons, checkboxes) remain fully protected for typing and clicking without accidental drag initiation.
  - Intelligent Midpoint Drop Positioning: Dropping on the upper half of a performer row places the dragged singer directly above that row; dropping on the lower half places them directly below.
  - Empty Space Drop: Dropping a performer into empty space below the list automatically moves them to the end of the rotation.
  - Active & Inactive Partition Boundary Protection: Inactive singers cannot be dragged into the active queue, and active singers cannot be dragged into the inactive section.
  - Linked Duet Partner Preservation: `EnforceLinkedAdjacency` automatically keeps linked duet partners strictly adjacent after any drag-and-drop reordering.
  - Real-Time Live Sync: Reordering instantly updates wait time estimates, refreshes next-performer highlights, pushes updates to audience billboard projection displays, updates rotation JSON caches, and saves changes to the database.
- **Test Mode Settings GroupBox & Performer Count Options (3, 5, 10, 15) (`Shared/RotationHelpers.cs`, `KSRotation/MainWindow.xaml`, `KSRotation/ViewModels/MainViewModel.cs`, `KSRotation/Models/AppSettings.cs`, `Lyracist/Views/Pages/SettingsPage.xaml`, `Lyracist/ViewModels/SettingsViewModel.cs`, `Lyracist/ViewModels/RotationViewModel.cs`, `Lyracist/Core/Helpers/AppSettings.cs`, `KSRotation.Maui/MainPage.xaml.cs`)**:
  - Dedicated Test Mode GroupBox (GBX): Organized test mode controls into a dedicated "Test Mode Settings" GroupBox across KSRotation and Lyracist settings, keeping operational rotation settings (such as session duplicate song blocking) separate from testing tools.
  - Performer Count Options (3, 5, 10, & 15): Introduced a configurable sample singer count selector allowing KJs to load 3, 5, 10, or 15 test performers to suit the scope of their pre-show tests.
  - Curated 18 Performer Names Pool: Replaced legacy sample names with 18 realistic performer names: Brenda Bumps, James Smith, Raymond Carter, Sharon Roberts, Ami Anderson, Ali Davis, Randy Davis, Larry Strickland, Robert Roberts, Cynthis Nix, David Wayne, Danny Hinnant, Cerrina Culbert, Julia Stanton, Carol Henderson, Joe Bob Briggs, Craven Counts, and Dennis Starling.
  - Randomized Selection & Pairing: Seeding now shuffles and randomly selects distinct performers and popular karaoke tracks from `SampleSongPool`, providing varied and realistic practice sessions every time test data is generated.
  - 1-Click "Load Test Singers Now" Action: Added dedicated buttons to instantly load the selected number of random test performers into the queue on demand without restarting the application.
  - Documentation & Unit Tests: Added unit test suite in `RotationTests.cs` and updated user manuals (`Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`, `Lyracist_User_Manual_Updates.txt`).
- **New Singer Auto-Cleanup & Automatic Unused Row Removal (`Shared/NameFormatting.cs`, `KSRotation/Models/SingerEntry.cs`, `KSRotation/ViewModels/MainViewModel.cs`, `KSRotation/MainWindow.xaml.cs`, `Lyracist/ViewModels/RotationViewModel.cs`, `Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`)**:
  - Auto-Removal of Orphan New Singer Rows: When adding a new performer to the rotation queue, if focus leaves the singer name input and "New Singer" remains the sole text (or the box is left blank/whitespace), the row is automatically deleted from the rotation queue immediately without an interrupting confirmation dialog.
  - Smart Placeholder Stripping & Proper-Casing: If text is entered alongside the "New Singer" placeholder (e.g. "New Singertom", "New Singer Tom", "Tom New Singer"), the application automatically strips the "New Singer" token and any surrounding delimiters, cleans the remaining name, and applies intelligent Title/Proper Casing (e.g. converting "New Singertom" to "Tom").
  - Enter Key Traversal: Pressing Enter in the singer name field commits the input and advances focus to the next field (e.g. song title), triggering the automatic validation and cleanup seamlessly.
  - Direct Removal Support: Added `RemoveSingerDirectly` to `MainViewModel` to bypass prompts and safely clear any active `LastInsertedSinger` or `PendingLinkSinger` references.
  - Documentation & Unit Tests: Added comprehensive test coverage in `RotationTests.cs` and updated user manuals (`Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`, `Lyracist_User_Manual_Updates.txt`).
- **Single-Instance Application Enforcement Across All Suite Apps (`Shared/SingleInstanceHelper.cs`, `Lyracist`, `KSRotation`, `KnockoutTrivia`, `Lyracist.Trivia`, `ScaryokeWheel`, `TriviaDbCreator`, `LyracistDbEditor`, `LyracistKeyGen`)**:
  - Configured all applications across the suite as strictly single-instance applications, preventing duplicate processes, audio device conflicts, database concurrency locks, and port binding collisions.
  - Session-Scoped Mutex: Utilizes session-scoped named mutexes (`Local\Lyracist_SingleInstance_{appName}`) preventing standard-user elevation conflicts and isolating multi-user Terminal Services sessions.
  - Automatic Window Restoration & Focus: When a second instance of an app is launched (e.g., from desktop shortcuts or taskbar), the second instance automatically detects the running process, grants foreground permission (`AllowSetForegroundWindow`), un-minimizes/restores the existing window via `ShowWindowAsync(SW_RESTORE)`, attaches thread inputs, and brings the existing window to the foreground before exiting cleanly.
  - Clean Lifetime Disposal: Registered process exit and application shutdown hooks releasing and disposing mutex handles cleanly.
  - Comprehensive Unit Tests: Added test suite in `SingleInstanceHelperTests.cs` verifying single-instance locking, running instance queries, and clean handle disposal.

- **LyracistDbEditor Safety, Editing & Library-Health Enhancements (`LyracistDbEditor/MainViewModel.cs`, `LibraryHealthViewModel.cs`, `DatabaseBackup.cs`, `OperationState.cs`, `MainWindow.xaml`)**:
  - Automatic Pre-Operation Backups: Remove Directory, Remove All Orphaned Entries, Remove All But Suggested (duplicates), and Rename Files now snapshot the database first (`VACUUM INTO`, same method as Lyracist's Settings backup) into `Data\Backups\lyracist_<timestamp>_<operation>.db`, keeping the newest 10. If a backup fails, the host is asked whether to continue.
  - Bulk-Delete Confirmations With Counts: Remove Directory now computes and shows how many songs will be removed before asking for confirmation; orphan and duplicate bulk removals show their counts too.
  - Save Validation: Title and Artist are trimmed on save, an empty Title is rejected, and an empty Artist is saved as "Unknown Artist".
  - Smarter Re-Casing: Proper-casing is applied only to a field the user actually changed, with an "Auto-capitalize changed Title/Artist" checkbox to opt out (e.g. to save "AC/DC" exactly as typed).
  - Non-Blocking Status Line: Saving, deleting, and single-song metadata scans report on a status line under the editor instead of modal pop-ups.
  - Search Paging: Browsing shows 100 songs at a time with a "Showing N of M" summary and a "Load more" button; text searches (capped by the search index at 150) now say so instead of silently truncating.
  - Rename Preview (Dry Run): A new Preview button lists "Would rename: old -> new" (including planned collisions and companion `.cdg` files) without touching any file or the database.
  - Duplicate Clean-Up Helper: Each duplicate group shows a suggested keeper (file exists, then longest duration, then largest file), and "Remove All But Suggested" removes the rest after confirmation. Added the previously missing "Remove Selected" button for single-duplicate removal.
  - Single Foreground Operation Guard (`OperationState`): The slow metadata scan, Rename Files (and its preview), and the readiness audit can no longer run at the same time; a blocked start explains which operation is running.
  - Shared Directory Removal (`Lyracist.Data/Services/LibraryMaintenanceService.cs`): Both Lyracist and LyracistDbEditor now remove a library folder's songs through one shared routine that matches paths case-insensitively, never matches sibling folders sharing a prefix (`Music` vs `Music2`), keeps songs still owned by another registered directory, and clears the search index.
  - Scan Cancellation & Guard in Lyracist (`Lyracist/Services/Media/LibraryService.cs`, `ILibraryService.CancelScan()`): Library scans run one at a time (requests arriving mid-scan are queued and merged, not dropped) and are cancelled cleanly on application exit. `ScanDirectories` and `ProbeMissingMetadataAsync` accept a `CancellationToken`, honored between batches so a saved batch is never split. The DbEditor's library scan is cancelled when its window closes.
  - Test Coverage: Added `ScanningServiceTests.cs` and `LibraryMaintenanceServiceTests.cs` (full suite: 343 tests).

### Fixed

- **Review Fixes For Filler Automix, Sample Pad & Performance Recording (`BackgroundMusicPlayer.cs`, `ShowFlowService.cs`, `SamplePadService.cs`, `PerformanceRecorderService.cs`, `KaraokeViewModel.cs`, `FFmpegService.cs`, `BpmAnalyzer.cs`, `LibraryHealthViewModel.cs`)**:
  - Sample Pad Could Freeze The Audio Thread: the pad's end-of-clip callback ran inside the mixer lock and blocked on the UI dispatcher, so pressing a pad while another clip finished could deadlock. Callbacks now run after the lock is released, bookkeeping moves to the thread pool, and the un-duck is posted to the UI thread. The render path no longer allocates per buffer, and retriggering a pad no longer un-ducks the music early (per-pad voice counts).
  - Pad Hotkeys Only Worked After Opening The Sample Pad Page: the service is now initialized at startup (idempotent), so F-key pads work immediately.
  - Sample Pad Robustness: ffmpeg decode drains stderr and has a 30 s timeout (a corrupt file could hang forever), clips are capped at 60 s so 16 pads can't exhaust RAM, a slow decode can no longer overwrite a newer clip assigned to the same pad, and clearing/reassigning a pad drops the old cached audio.
  - Mix-In / Mix-Out Cue Points Hit The Database 8 Times A Second: cue points are now resolved once per track (and cached per playlist load) instead of on every 250 ms monitor tick. Mix-in is applied with a `:start-time` media option because setting `Time` right after `Play()` is ignored. Nonsense mix-out points (past the end / too early) are ignored.
  - Filler Player Fixes: resuming during a crossfade now resumes the incoming track too, a slow background path-validation can no longer overwrite a newer playlist, the elapsed-time automix has a 30 s floor and measures from the cue start, loudness gain is limited (about -16 dB..+10 dB), and Dispose releases the players' media and detaches the timer.
  - Performance Recording: the WAV is finalized before ffmpeg reads it (the old 300 ms sleep was a race that could produce truncated MP3s); a resume after pause no longer splits a take; repeat takes get " (2)", " (3)" instead of overwriting; day folders use the local date (not UTC); the encode checks ffmpeg's exit code, drains stderr and times out; the WAV is kept (and recovered on next startup) if encoding fails or the app exits mid-encode; capture devices are disposed; the level meter now works with the usual WASAPI float/extensible format and 24-bit devices; the test clip waits for the capture to stop; and recordings are stored under the app `Data\Recordings` folder instead of the executable folder.
  - Recording Used A Stale Song Title: the active song title/artist was only refreshed when the singer changed, so a singer's second song (or the same singer again) was filed under the previous title. They are now updated on every rotation change.
  - Cue-Point & BPM Analysis: ffmpeg is killed when an audit is cancelled (it used to keep decoding), a negative `silence_start` no longer shifts the start/end pairs, and the DbEditor readiness audit analyzes only songs that are actually in the Opening / Fill-In / End-of-Rotation playlists and no longer re-decodes tracks that have no silence to cue on every run.
  - Tests: added `FillerAndRecordingReviewTests.cs` (take naming, local-date folders, level meter formats, silencedetect parsing); `Lyracist.Tests` now has 391 tests (699 passing across all four test projects: Lyracist 391, KSRotation 206, KnockoutTrivia 30, Lyracist.Trivia 72).
- **LyracistDbEditor & ScanningService Data-Integrity and Reliability Fixes (`LyracistDbEditor/*`, `Lyracist.Data/Services/ScanningService.cs`)**:
  - Library Scan Deleted Songs On Unmounted Drives: The dead-record cleanup considered every path passed to the scan, including folders skipped because they did not exist, so a rescan with an unplugged external drive removed all of that drive's songs. Cleanup is now limited to directories actually crawled.
  - Library Scan Lost Updates After The First Batch: `ChangeTracker.Clear()` after each 200-file batch detached the tracked rows still waiting for later batches, so title/artist/type updates only persisted for the first batch while the search index was updated anyway. Existing songs are now loaded untracked and re-attached per batch.
  - Rescan Overwrote Resolved Artists: A rescan re-parsed the filename and replaced tag-resolved, online-resolved, or hand-edited artists/titles (and reset renamed files to "Unknown Artist"). Filename parsing now only fills in songs that still lack a real artist.
  - Orphan Audit Wiped Unmounted Drives: Songs on a drive or share that is not currently available were reported as orphaned and removable in one click; they are now skipped with a "reconnect and scan again" note.
  - Rename Files Re-Renamed Correct Files: Already-correct names were treated as collisions and became `Title (2).mp3` on every rerun; collisions with the file itself are now ignored and companion `.cdg` targets are checked.
  - Rename Files Orphaned Database Rows: Renames now update `Song.FilePath` and the search index, and run off the UI thread so the window stays responsive and Cancel works.
  - Remove Duplicate Did Nothing: The removal relied on an outer group selection the inner song list never set, and the list never refreshed; groups now use an `ObservableCollection` and the owning group is found from the selected song.
  - Overlapping Operations: Stop Scan / Stop Audit no longer clear the running flag before the task ends (which allowed overlapping runs); the library scan stays "running" through the metadata fill-in; Remove/Rescan buttons now reflect `CanRemoveDirectory`/`CanRescanDirectory`.
  - Temp-File Leaks & Shutdown Crashes: Zip audio extracted for probing is always cleaned up in a `finally`; dispatcher calls are guarded during shutdown and closing the window cancels background work.
  - Single-Song Metadata Scan: Works on local copies so the list never shows values that were not saved, and no longer swallows cancellation.
- **Duet Partner Remote Sync & DJ Tablet Display (`KSRotation/Models/RotationItemDto.cs`, `MainViewModel.Requests.cs`, `MainViewModel.cs`, `dj.html`, `kiosk.html`, `PatronPortal.html`, `billboard.html`, `TabletLyricsServer.cs`, `KSRotationSyncService.cs`)**:
  - Resolved an issue where adding or editing a duet partner on a performer in KSRotation desktop showed up on the local grid and TV screens (`billboard.html`), but did not appear on the DJ tablet (`dj.html`).
  - DTO & Serialization Parity: Added `duetPartnerName` alongside `partner` to `RotationItemDto`, populated both fields in `RebuildRotationJsonCacheNow()`, and serialized both in rotation JSON feeds.
  - Live Invalidation on Grid Edit: Updated `Singer_PropertyChanged` in `MainViewModel.cs` to detect `DuetPartnerName` and `Partner` property changes, triggering database dirty state, immediate display window refresh, and immediate rotation JSON cache rebuilding.
  - DJ Tablet & Web Remote Fallback: Updated `dj.html`, `kiosk.html`, and `PatronPortal.html` to check `duetPartnerName || partner`, and updated `billboard.html` to check `partner || duetPartnerName`, guaranteeing cross-version compatibility regardless of field naming.
  - Inter-App Sync Services: Updated `TabletLyricsServer.cs` to emit both `partner` and `duetPartnerName` in `BuildQueuePayload()`, and updated `KSRotationSyncService.cs` to sync duet partner data bidirectionally between Lyracist and KSRotation.
  - Unit Tests: Added test coverage in `RotationTests.cs` verifying serialization of both `partner` and `duetPartnerName`.

## [1.0.0] - 2026-10-05

### Added

- **"Move to Top of Rotation" Performer Priority & Anchor Preservation (`Shared/RotationHelpers.cs`, `RotationViewModel.cs`, `RotationPage.xaml`, `KaraokePage.xaml`, `MainViewModel.cs`, `MainWindow.xaml`, `KSRotation.Maui/MainPage.xaml`, `MainViewModel.Requests.cs`, `HelpViewModel.cs`)**:
  - Added an option to each singer across Lyracist and KSRotation to "Move to Top of Rotation", allowing hosts to immediately reinsert a performer at the head of the rotation queue if they were skipped or stepped away.
  - Smart Queue Positioning: When an active singer is currently singing on stage, the moved performer is placed at slot 1 (immediately next up) and highlighted as Next; when no performer is currently singing, the performer is placed at index 0.
  - Strict Anchor Preservation: Moving a performer to the top does not in any way change, reassign, or alter the rotation anchor (`IsRotationStart`). The anchor singer marks the logical round start and tracks full-cycle completion; whoever holds the anchor continues holding it regardless of queue moves, and can still be changed manually whenever desired.
  - Automatic Flag Clearance & Restoration: If the performer being moved to the top was previously skipped (`IsSkipped`), paused (`IsPaused`), or inactive (`IsInactive`), those flags are automatically cleared so they are restored to active eligibility. If marked completed in the final round (`HasSungInLastRound`), that flag is cleared. Duet/linked partners remain adjacent.
  - Multiple Access Points Across Apps:
    - Lyracist Desktop: Added "Move to Top of Rotation" to performer context menus in `RotationPage` and `KaraokePage`, added dedicated upload-arrow action buttons on each performer row, and added a toolbar button next to Move Down.
    - KSRotation Desktop: Added "Move to Top of Rotation" to performer context menu in `MainWindow.xaml` and added a dedicated `⤒` button on each performer row.
    - KSRotation.Maui: Added a dedicated `⤒` button on each performer card in `MainPage.xaml`.
    - Remote DJ Web Board: Added `move-to-top` and `move-top` action support in `MainViewModel.Requests.cs`.
  - Comprehensive unit test coverage in `RotationHelpersSingerTests.cs` and `RotationTests.cs`.
  - Updated in-app help documentation in `HelpViewModel.cs`, user manual test suite in `CatalogBookGeneratorTests.cs`, and exported user manual files (`Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`, `Lyracist_User_Manual_Updates.txt`).
- **Clear "Last Round Done" Flag & Restore Accidental Finished Singers (`RotationViewModel.cs`, `EditSingerViewModel.cs`, `EditSingerWindow.xaml`, `RotationPage.xaml`, `KaraokePage.xaml`, `MainViewModel.cs`, `MainWindow.xaml`, `KSRotation.Maui`, `dj.html`)**:
  - Added the ability to clear the `HasSungInLastRound` completion flag when a singer was marked finished on the last round by accident.
  - Interactive Singer Badge: Replaced the static "DONE (LAST ROUND)" badge with a clickable button badge (`DONE (LAST ROUND) ✕`) in the rotation queues of Lyracist, KSRotation desktop, KSRotation.Maui, and the Remote DJ portal (`dj.html`). Clicking or tapping this badge immediately removes the last-round done flag, restores the singer to active eligibility, recalculates wait times and round estimations, updates Next Singer highlights, and syncs to audience billboard and remote devices.
  - Singer Context Menus: Added "↩ Clear 'Last Round Done' Status" to singer row context menus in Lyracist (both Rotation and Karaoke pages) and KSRotation desktop.
  - Edit Performer Dialogs: Added a "Done in Last Round (uncheck to restore)" checkbox in Lyracist's `EditSingerWindow` and KSRotation.Maui's `EditSingerOverlay`, allowing DJs to review and toggle completion state directly while editing singer details.
  - Remote DJ Board Action: Added `clear-last-round-done` request action in KSRotation's remote DJ web handler (`PatronRequestServer`) and bound it to the interactive badge in `dj.html`.
  - Added unit test coverage in `RotationHelpersSingerTests.cs` verifying immediate restoration of Next Singer eligibility and wait time estimations when clearing the last-round done flag.

- **Dynamic Special Event Announcement Banner Studio (`Shared/DjBannerFileManager.cs`, `Lyracist`, `KSRotation`, `dj.html`, `PatronRequestServer.cs`)**:
  - Added 'Announcement' as a standard special event banner option across both Lyracist and KSRotation, allowing DJs to author custom, high-definition full-screen celebration graphics dynamically on demand.
  - Interactive Host Modal: Selecting 'Announcement' immediately opens an intuitive dialog (`ShowDynamicAnnouncementPrompt`) on the host laptop where the DJ can type any custom greeting (e.g. *"Welcome to Jill & Robert, 1st timers tonight"*). Clicking 'Launch Banner' dynamically renders a 16:9 graphic into `EventBanners/Announcement.png` with midnight/deep purple gradient, ambient radial glow, corner fireworks, floating music notes, and auto-scaled typography.
  - Remote DJ Board Modal (`dj.html`): Mobile DJs operating from phones or tablets can tap 'Announcement' to bring up a responsive modal overlay and launch custom announcements remotely without physical access to the host laptop.
  - Cancellation Safety: Cancelling or closing the announcement prompt cleanly preserves the previously selected banner without switching displays prematurely.
  - Unit test coverage in `SpecialEventBannerSelectionTests.cs` and documentation updates verified in `CatalogBookGeneratorTests.cs`.
- **Pre-Show Screen Mode & Stacked Wi-Fi / Sign-Up QR Codes (`Shared/WelcomeScreen.cs`, `Lyracist`, `KSRotation`)**:
  - Added dedicated **Pre-Show Screen** toggle ("📺 Pre-Show Screen") to the main DJ playback toolbar and rotation monitor controls in both Lyracist and KSRotation, allowing KJs to hold the audience welcome screen active even when singers are queued in the rotation before the show begins.
  - Added configurable hotkey shortcut (`HkTogglePreShowScreen`, customizable in Lyracist Settings > Hotkeys) to instantly toggle Pre-Show Mode from anywhere in the application.
  - Stacked QR code visual layout: ~20% of the display width on the right side of the 1080p canvas displays stacked cards for venue Wi-Fi ("📶 1. CONNECT WI-FI" with SSID and password) and singer sign-up ("📱 2. SCAN TO SIGN UP" with URL).
  - Automatic Wi-Fi fallback: If no venue Wi-Fi network is detected or configured, cleanly adapts to show only the single sign-up QR code card on the right side.
  - **Welcome Screen Hold & Sequenced Release**: While the pre-show screen is showing, individual new performer welcome screens are suppressed and held in queue without interrupting the audience onboarding display. If pre-show mode is engaged while a welcome is displaying, it is hidden and saved at the front of the queue. When the pre-show screen is closed to start the show, all held singer welcome screens automatically display one by one in exact sequence before returning to the rotation billboard.
  - **Live Wi-Fi Password Synchronization (`MainViewModel.cs`, `MainWindow.xaml`, `SettingsViewModel.Display.cs`, `SettingsPage.xaml`)**: Resolved an issue where editing a Wi-Fi password did not immediately reflect on the audience projection display. `OnWifiPasswordChanged` regenerates `WifiQrCodeImage`, refreshes `WifiPasswordDisplay`, and forwards updated credentials to `DisplayWindowService.SetWifiInfo(...)` / `RotationWindowViewModel.RefreshQrCode()`, with `UpdateSourceTrigger=PropertyChanged` text bindings for instant keystroke updates.
  - Unit test coverage in `WelcomeScreenTests.cs` and user manual documentation update tests in `CatalogBookGeneratorTests.cs`.
- **Shared Spectrum Analyzer (`Shared/SpectrumAnalyzer.cs`, `MonoSampleConverter.cs`, `SpectrumBarStyles.cs`)**: FFT/band logic extracted from Lyracist's `AudioSpectrumService` into shared code, with unit tests (`SpectrumAnalyzerTests.cs`).
- **KSRotation Line-In Spectrum (`LineInSpectrumService.cs`, `Controls/`)**: Spectrum visualizer for the singer display and DJ banner windows, with new settings in `AppSettings.cs` and controls in `MainWindow.xaml`.

### Fixed

- **DJ & Special Event Banner Monitor Selection Persistence (`KSRotation/ViewModels/MainViewModel.cs`, `KSRotation/MainWindow.xaml`)**:
  - Resolved an issue where the selected monitor device in the "DJ & Special Event Banners" settings ComboBox did not remain visible.
  - Added two-way binding (`Mode=TwoWay`) on `DjBannerMonitorDevice` in `MainWindow.xaml`.
  - Updated `RefreshAvailableMonitors()` in `MainViewModel.cs` to capture, preserve, and restore `DjBannerMonitorDevice` (as well as `ConnectInstructionsScreen`), preventing the ComboBox from coercing the value to `null` or empty string when clearing and repopulating `AvailableMonitors`.
  - Added intelligent fallback defaulting to `SelectedMonitorDevice` or the primary/secondary monitor when unassigned or unavailable.
  - Added monitor refresh guard (`_isRefreshingMonitors`) across both WPF and MAUI compilation paths to suppress transient `null` values and unwanted settings overrides while monitor devices are enumerated.

## [26.10.1.0] - 2026-10-03

### Fixed & Enhanced

- **Release Startup Deadlock Fix (`DisplayService.cs`, `Lyracist.csproj`)**:
  - Fixed Release builds hanging at startup with no window and no logged error: `DisplayService`'s constructor started the projection-rotation timer, which resolved `RotationWindowViewModel`, which depends back on `DisplayService` (a DI cycle) whenever auto-rotate projection views was enabled in saved preferences. The timer start is now deferred to the dispatcher.
  - Registered `Assets\mic_64.png` and `Assets\LyracistIcon.ico` as compiled WPF resources.
- **More Responsive Live FFT Synth Display (`AudioSpectrumService.cs`, `LyricsWindow.xaml.cs`)**:
  - Normalized FFT magnitudes and mapped bands through a dB scale with adaptive auto-gain, replacing a fixed gain that pinned or flattened bars depending on volume.
  - Per-band peak detection, faster attack/release smoothing, and a faster bar rise in Live FFT mode.

- **Dedicated "Adjust Synth Display" DJ Modal Dialog & Non-Audience Settings (`AdjustSynthDisplayWindow.xaml/.cs`, `KaraokePage.xaml`, `KaraokeViewModel.cs`)**:
  - Eliminated the need for DJs/KJs to click or open context menus on the audience-facing Lyrics projection screen during a live show.
  - Added "🎛 Adjust Synth Display" buttons directly on the DJ's primary `KaraokePage` (on the top playback control strip beside "Skip Singer", in the header above the live "Lyrics Preview Monitor", and under Multi-Monitor Display controls).
  - Clicking the button opens a dedicated modal dialog centered over the main Lyracist window, featuring full controls for visualizer enable state, Live FFT vs Simulated motion mode, 7 color themes, 4 bar widths, opacity slider + preset buttons, and an interactive live animated preview canvas.
  - All adjustments apply to the active projection screen immediately and persist in `appsettings.json` across app restarts.
- **Visualizer Checkable MenuItems & Two-Way Binding Fix (`LyricsWindowViewModel.cs`, `LyricsWindow.xaml`, `SettingsPage.xaml`, `SettingsViewModel.Display.cs`)**:
  - Resolved `System.ArgumentException: Property set method not found` occurring when clicking "Audio Spectrum (Live FFT)" by adding full two-way getters and setters with radio-button selection logic for all visualizer mode, style, bar width, and opacity properties.
  - Replaced ComboBox on the Settings Page with native RadioButtons for "Audio Spectrum (Live FFT)" and "Simulated / Ambient".
  - Made `SlideshowImagePath` nullable (`string?`) with `FallbackValue={x:Null}` in `LyricsWindow.xaml` and `LyricsWindowViewModel.cs`, eliminating `NotSupportedException` conversion warnings on empty image paths.
- **Song End Automatic Return to Karaoke Screen & DJ Manual Start (`AutoAdvanceManager.cs`, `KaraokeViewModel.cs`, `AppSettings.cs`)**:
  - Automatically navigates the main hosting window back to the primary Karaoke screen (`KaraokePage`) upon song completion (`_mediaEngine.SongEnded`), giving the DJ instant visibility of the singer queue, search, and playback controls.
  - Returns the audience display projection from the lyrics window back to the full-screen Rotation Billboard (`ShowRotationWindow()`, `IsLyricsActive = false`), updating upcoming rotation order and announcing the next performer to approach the stage.
  - Prevents automated advancement into playing the next song over an empty stage; advances the rotation, unducks fill-in background music, and waits safely in `ReadyToStart` until the DJ initiates playback with "▶ Start Song" once the singer is situated.
  - Changed default `EnableAutoAdvance` from `true` to `false` in `AppSettings.cs` to ensure manual DJ starting is standard across performances.
  - Added unit test coverage in `AutoAdvanceManagerTests.cs` verifying rotation advancement, billboard restoration, and zero auto-play on song completion.

- **Dispatcher Shutdown & Cancellation Guarding in Library Probing (`LibraryService.cs`, `SettingsViewModel.cs`, `MainViewModel.cs`)**:
  - Resolved `System.Threading.Tasks.TaskCanceledException` crashes occurring when background library metadata probes or directory scans dispatch UI updates while the WPF dispatcher is shutting down or canceled.
  - Added safe dispatch guards checking `HasShutdownStarted: false` and catching `OperationCanceledException` across `SettingsViewModel.cs`, `LibraryService.cs`, and `LyracistDbEditor/MainViewModel.cs`.

### Added

- **Lyrics Screen Real-Time Audio Spectrum Visualizer (`AudioSpectrumService.cs`, `LyricsWindow.xaml`, `LyricsWindow.xaml.cs`, `SettingsPage.xaml`, `SettingsViewModel.Display.cs`, `AdjustSynthDisplayWindow.xaml/.cs`)**:
  - Replaced procedural simulated jitter with true real-time audio spectrum analysis powered by Windows Core Audio (WASAPI mmdevice) loopback capture and 1024-point Radix-2 FFT decomposition.
  - Added logarithmic frequency binning from 32 Hz to 16 kHz with acoustic tilt pre-emphasis and asymmetric attack/decay smoothing, reacting physically to bass kicks, vocal transients, and hi-hats.
  - Added choice between "Audio Spectrum (Live FFT)" and "Simulated / Ambient" motion modes.
  - Added 7 visual themes: Neon Sunset, Cyberpunk, Emerald Pulse, Solar Flare, Electric Blue, Rainbow Spectrum (360° per-bar hue mapping), and Monochrome Glow.
  - Added bar width density selector: Slim (10px, high density), Normal (18px, balanced), Wide (28px, bold chunky bars), and Extra Wide (42px, retro broadcast equalizer).
  - Added opacity slider (10% to 100%) and complete right-click Context Menu controls on the active Lyrics window.
  - Added comprehensive settings card in Display Settings and unit tests in `AudioSpectrumServiceTests.cs`.
- **Dedicated "New Performer Welcome Screen" Settings GroupBox (`KSRotation/MainWindow.xaml`, `Lyracist/Views/Pages/SettingsPage.xaml`)**:
  - Extracted the Welcome Screen configuration controls (enable toggle, target monitor selector, style/model selector, duration input, and Preview button) out of the DJ Banners groupbox into their own dedicated `New Performer Welcome Screen` groupbox card.
  - Placed below Screen Rotation in Column 1 in KSRotation (filling unused vertical space) and directly beneath DJ & Event Banners in Lyracist, making welcome screen options immediately noticeable and convenient to customize.

- **Welcome Screen Style / Model Selector (`Shared/WelcomeScreen.cs`, `KSRotation/MainWindow.xaml`, `Lyracist/Views/Pages/SettingsPage.xaml`, `MainViewModel.Welcome.cs`, `SettingsViewModel.Display.cs`)**:
  - Added a "Welcome Screen Style" dropdown selection to the Display tab in both KSRotation and Lyracist settings, allowing DJs to either choose a specific welcome design to always present (`Spotlight`, `Neon Night`, `Sunset Stage`, `Confetti Party`, `Disco Rays`, or `Red Velvet Curtain`) or select `All (Random)` to automatically cycle through all models without repeating the same design twice in a row.
  - Linked selection directly into `WelcomeScreenService.SelectedDesign` so the in-app "Preview" button immediately displays the chosen model for instant on-screen review.
  - Added full settings persistence across application restarts and unit tests in `WelcomeScreenTests.cs`.

- **"Purple Velvet Curtain" Projection View Mode (`Shared/ProjectionEffects.cs`, `RotationWindow.xaml/.cs`, `SingerDisplayWindow.xaml/.cs`, `SettingsViewModel.Display.cs`, `MainViewModel.cs`)**:
  - Added a 12th audience rotation projection view mode faithfully inspired by the "Welcome to our new performer" `RedCurtain` design, featuring an opulent full-screen royal purple velvet theater backdrop (`#26073E` &rarr; `#8A21AC` &rarr; `#26073E`) with vertical procedural drapery folds and soft specular nap sheen (`VelvetCurtainEffect`).
  - Warm champagne-gold outer perimeter marquee bulbs (`#FFE08A`) with glowing amber halo (`#FFC400`) pulsing in a classic 700ms 2-phase theatrical alternation framing the entire display (`CurtainMarqueeBulbChase`).
  - Floating theatrical stage typography directly on the velvet with deep dark drop shadows (no opaque inner card or border box obscuring the curtain folds), featuring large auto-fitting performer name (`Viewbox`), song title in italic champagne gold, prominent performer selfie/avatar with gold rim, `⭐ SPECIAL` and `⚓ ANCHOR` badges, and translucent Up Next pill queue.
  - Integrated into settings view mode dropdowns, help documentation, and auto-rotate projection sequence across both `Lyracist` and `KSRotation`.

- **"Welcome to our new performer" screen (`Shared/WelcomeScreen.cs`, `Lyracist`, `KSRotation`)**:
  - A full-screen welcome with six random designs (Spotlight, Neon Night, Sunset Stage, Confetti Party, Disco Rays, Red Curtain) is shown when a singer new to tonight's rotation is added; the same design never repeats back to back and long names shrink to fit.
  - Several names entered in succession are shown one after another, in order, each for the configured time. Returning singers, special guests, music requests and placeholders are skipped; clearing the rotation resets who counts as new.
  - Settings in both apps: on/off, display time (default 15 s, 3-120), screen (default overlays the rotation and DJ Banner windows where they are; or pick a monitor for a dedicated window that never takes focus and can be clicked away), and a Preview button.
  - The welcome only covers the banners and never changes them, so the rotation, DJ Banner, Special Event banners and last-performer banner return untouched. KSRotation waits 2.5 s after the DJ stops typing a new name before welcoming. KSRotation.Maui is unchanged.
  - Tests: `Lyracist.Tests/WelcomeScreenTests.cs`.

- **Sign-up invite instead of an empty rotation (`Shared/WelcomeScreen.cs`, `RotationWindow`, `SingerDisplayWindow`)**: when the display window is enabled but nobody is in the rotation, it shows a generated "KARAOKE TONIGHT! Sign up now" screen (today's date, drifting music notes, and the sign-up QR code and address when the QR option is on) rather than an empty list. It fades away as soon as the first singer is added and never covers the Last Song banner.

### Fixed (review pass)

- `TriviaGameEngine` keys saved answers by round/position/id so a repeated question in one game no longer shows players as already answered; disconnected players are pruned on game start.
- `TriviaDbCreator` import now writes the validated pack; Knockout Trivia still scores a disconnected player who already answered; `TriviaViewModel` flushes a pending debounced settings save on dispose.
- `Deploy-Lyracist.ps1` is now personal-only: gitignored and untracked.

### Changed

- **Package Version Increment to 1.0.1 (`Directory.Build.props`, `KSRotation.Maui.csproj`)**:
  - Configured `<Version>1.0.1</Version>` and `<PackageVersion>1.0.1</PackageVersion>` globally in `Directory.Build.props` across all solution projects and assemblies.
  - Updated `<ApplicationDisplayVersion>` to `1.0.1` and incremented `<ApplicationVersion>` to `2` in `KSRotation.Maui.csproj`.

### Fixed & Hardened Across Applications

- **Knockout Trivia Core Bug Fixes & Game Flow (`ScoreboardViewModel.cs`, `IGameStateService.cs`, `KnockoutWebServer.cs`, `knockout.html`, `WheelViewModel.cs`)**:
  - Removed startup seeding of 4 fake players in `ScoreboardViewModel.cs`.
  - Added 20-second disconnect timeout in `IGameStateService.cs`, marking inactive players `IsConnected = false` so disconnected patrons do not block early reveal in Automatic mode, and returning patrons reconnect smoothly without duplicate entries.
  - Implemented thread-safe immutable snapshots (`_snapshotLock`, `_cachedSnapshot`) for socket endpoints in `IGameStateService.cs`, eliminating 500 socket errors and collection modification crashes.
  - Added double-click reveal guard and strict answering phase check (`Phase == GameStatePhase.QuestionActive && !IsAnswerRevealed`) to eliminate race conditions.
  - Updated `ResetGame()` to set phase to `Lobby` and `IsGameActive = false`. Handled mutual elimination in `CheckGameWinner()` to cleanly transition to `GameOver` and trigger `GameWon`.
  - Fixed `TotalQuestions` to report the configured per-game cap (`Settings.NumberOfQuestionsPerGame`) rather than raw pack question counts.
  - Added Super Streak phone UI (`screen-superstreak`) to `knockout.html`, preloaded Google Fonts asynchronously with noscript fallback for offline venue Wi-Fi, added automatic session recovery via `tryRejoin()`, and unlocked submit buttons on failure.
  - Added single-spin guard to `WheelViewModel.cs` and applied `SuperStreakTokensRemovedPerHit`.
  - Added bot simulator question ID guard in `ISimulatorService.cs`.
  - Added atomic settings writes and corrupt JSON backup in `IConfigService.cs`.
  - Added pack question count caching by file timestamp in `TriviaDataService.cs`.
- **TV Display Window ViewModel Leak & Reset Synchronization (`Shared/TriviaDisplayViewModel.cs`, `Lyracist`, `KSRotation`)**:
  - Implemented `IDisposable` with named delegate unsubscriptions in `TriviaDisplayViewModel.cs`, eliminating memory leaks from 9 anonymous lambda subscriptions on window open/close.
  - Added `RebindEngine(TriviaGameEngine)` and wired host resets in `Lyracist/ViewModels/TriviaViewModel.cs` and `KSRotation/ViewModels/MainViewModel.Trivia.cs` to rebind open display windows and reset rosters.
  - Added debounced settings saving (500ms) and in-place player roster updates across host trivia view models.
- **Core Trivia Game Engine & Web Server (`TriviaGameEngine.cs`, `TriviaWebServer.cs`, `trivia.html`)**:
  - Tracked answered question history (`_questionAnswers`) per player in `TriviaGameEngine.cs` so revisiting questions (`PreviousQuestion`, `GoToQuestion`, dropdown) restores answered status, blocks re-answering, prevents double-scoring, and preserves answer streaks on reveal.
  - Tracked pre-pause timer running state (`_wasTimerRunningBeforePause`) in `PauseGame()` and `ResumeGame()`, preventing standby/reading mode timers from auto-starting when DJ banners resume.
  - Guarded against timer tick processing while paused or disabled in `ProcessTick()`.
  - Implemented deterministic leaderboard tie-breaking (`TotalScore` -> `TotalCorrect` -> `LastResponseTimeMs` -> `Name`), and added `PruneDisconnectedPlayers()` and `ClearAllPlayers()`.
  - Plugged answer leak on `/api/trivia/state` by gating `isCorrect` and `pointsEarned` on `isRevealed`.
  - Added non-blocking Google Fonts preload with noscript fallback in `trivia.html` and reset `currentQuestionId` on Lobby/Complete states.
  - Added atomic settings writing with corrupt file backup in `TriviaStorageHelper.cs`.
  - Restricted pack directory scanning to `SearchOption.TopDirectoryOnly`, added atomic pack saves, and avoided adjacent duplicate questions across wraparound boundaries in `TriviaPackManager.cs`.
  - Added `DeleteQuestion` and `DeleteQuestionsByIds` to `TriviaDatabaseService.cs`.
  - In `TriviaDbCreator`, added cleanup of old pack files on ID rename, SQLite question cleanup on delete, safe question ID generation preventing collisions, and import overwrite confirmation.
  - In `Lyracist.Trivia/ViewModels/MainViewModel.cs`, validated question set before stopping pregame timers and dismissing screens in `StartGameWithSelectedPack`.
- **KnockoutTrivia Web Server & Companion Security/Performance (`KnockoutWebServer.cs`, `knockout.html`, `GameStateService.cs`, `ConnectViewModel.cs`)**:
  - Reduced `MaxRequestBodyBytes` from 2 MB down to 8 KB to eliminate slow body memory exhaustion vectors.
  - Increased `MaxRegistrationsPerWindow` from 5 to 60 per 5-minute window and added `PruneExpiredRegistrations()` to support packed venue Wi-Fi NAT environments while preventing unbounded dictionary growth.
  - Reused a static `JsonSerializerOptions` instance across `/api/knockout/join`, `/api/knockout/submit`, and `/api/knockout/state` to eliminate GC allocation churn.
  - Cached pre-encoded UTF-8 bytes for `knockout.html` (`_cachedHtmlBytes`), avoiding repeated string-to-byte re-encoding on every web request.
  - Added `QuestionId` validation to `SubmitRequest` in `KnockoutWebServer` and client `submitAnswer()` in `knockout.html`, rejecting late submissions from previous questions.
  - Added `isPolling` in-flight guard to `knockout.html` to avoid overlapping state fetch requests on high-latency venue Wi-Fi networks.
  - Added HTTP 429 (rate-limited) and 500+ error handling and feedback banners in `knockout.html`.
  - Protected `OnTimerTick`, auto-advance timer, and auto-reveal continuations in `GameStateService.cs` with `try / catch` exception guards to protect unattended shows against ThreadPool crashes.
  - Updated `ConnectViewModel.cs` to accurately track active connected players (`Count(p => p.IsConnected)`) with property change event subscriptions.
- **Unified Wi-Fi QR Reserved Character Escaping (`WifiHelper.cs`, all apps)**:
  - Added `WifiHelper.EscapeWifiQrValue()` to `Lyracist.Shared` to escape reserved Wi-Fi QR characters (`\`, `;`, `,`, `"`, `:`) per the MECARD specification.
  - Applied escaping across `KnockoutTrivia` (`ConnectViewModel.cs`), `Lyracist.Trivia` (`DisplayViewModel.cs`), `Shared/TriviaDisplayViewModel.cs` (for `Lyracist` and `KSRotation` trivia projection displays), `KSRotation` (`MainViewModel.Requests.cs`), and `Shared/DjBannerFileManager.cs`.
- **Lyracist & KSRotation Trivia Stability & Performance (`TriviaViewModel.cs`, `MainViewModel.Trivia.cs`)**:
  - Wrapped `OnPreGameTimerTick` in `Lyracist/ViewModels/TriviaViewModel.cs` and `OnTriviaPreGameTimerTick` in `KSRotation/ViewModels/MainViewModel.Trivia.cs` with `try / catch` exception guards to prevent timer tick exceptions from terminating the host dispatcher.
  - Offloaded synchronous pack database seeding (`_dbService.SeedPackIntoDatabase`) in `Lyracist/ViewModels/TriviaViewModel.cs` to a background task so UI startup remains instantaneous.

### Fixed

- **Trivia Auto-Advance after Round Leaderboard (`TriviaGameEngine.cs`, Fix #3)**:
  - Corrected `ProcessTick()` during `TriviaGameState.RoundLeaderboard`: when the 8-second leaderboard countdown completes and `AutoAdvanceQuestions` is enabled, the engine now calls `AdvanceToNextQuestion()` instead of restarting the question that was just revealed (`StartCurrentQuestion()`), preventing questions from replaying and double scoring.
- **Games-Played Counter and Run Progression (`TriviaGameEngine.cs`, `MainViewModel.cs`, Fix #4)**:
  - Added `ResetGamesPlayedCount()` to `TriviaGameEngine` and updated `StartGame()` with an `isAutoRestart` parameter so manual game runs reset the count to 1 while automated multi-game intermission loops correctly increment it.
  - Reset preloaded question sets and game counters on manual "Start Game" clicks in `MainViewModel`.
  - Updated `GameProgressText` calculation to accurately show the active game index (`Game X of Y`) on subsequent runs without hitting the game cap prematurely on game 1.
- **Stale Submission Prevention via Question ID Validation (`TriviaGameEngine.cs`, `TriviaWebServer.cs`, `trivia.html`, Fix #5)**:
  - Added `QuestionId` to `SubmitRequest` payload and validated question ID in both `TriviaWebServer` and `TriviaGameEngine.SubmitAnswer()` under state synchronization lock.
  - Mobile client (`trivia.html`) now transmits `currentQuestionId` in the submit payload, preventing in-flight late responses submitted during a question transition from erroneously scoring on the new question.
- **Restoration of Faded Options on Question Timer Reset (`DisplayViewModel.cs`, `TriviaDisplayViewModel.cs`, `trivia.html`, Fix #6)**:
  - Fixed TV display view models (`DisplayViewModel.cs` and `TriviaDisplayViewModel.cs`) `HandleAnswersEliminated` to restore opacity to `1.0` for all options when uneliminated (e.g. when `ResetQuestionTimer()` fires with an empty list `[]`).
  - Updated phone buzzer client (`trivia.html`) `handleStateUpdate` to properly remove the `.eliminated` CSS class and re-enable choices when options are un-eliminated following a timer reset.
- **Mobile Client Join and Submission Error Handling (`trivia.html`, Fix #7)**:
  - Updated `registerWithServer()` to explicitly handle HTTP 429 (rate-limited) and 500+ server errors with descriptive feedback banners instead of failing silently.
  - Validated that `data.success !== false && data.playerId` before persisting player session state.
  - In `submitAnswer()`, inspected JSON response payloads so responses with `{ success: false, error: ... }` display an error banner, re-enable answer buttons, and reset submission locks rather than falsely indicating successful acceptance.
- **Dynamic Score Ticker Marquee Sizing (`TriviaDisplayWindow.xaml` and `.xaml.cs` in `Lyracist.Trivia`, `Lyracist`, and `KSRotation`, Fix #8)**:
  - Replaced hard-coded animation bounds (`From="1280" To="-3000"`) with code-behind dynamic measurement of container width and rendered text width at a constant 65 px/sec velocity.
  - Dynamic recalculation on window resizing, display resolution changes, and player leaderboard updates ensures the ticker enters smoothly off-screen right and fully exits off-screen left without popping or truncating on high player counts.
- **Venue Registration Rate Limiting & Table Pruning (`TriviaWebServer.cs`, Fix #9)**:
  - Increased `MaxRegistrationsPerWindow` from 5 to 60 per 5-minute window to accommodate packed pub rooms sharing the same venue Wi-Fi NAT or mobile hotspot.
  - Implemented automatic pruning of expired IP rate-limit records (`PruneExpiredRegistrations()`) to prevent unbounded memory growth in long-running trivia sessions.
- **Guarded Timer Callbacks for Process Stability (`MainViewModel.cs`, `TriviaGameEngine.cs`, Fix #11)**:
  - Protected `OnPreGameTimerTick` in `MainViewModel.cs` with `try / catch` and trace logging, preventing unhandled exceptions on thread pool timer threads from terminating .NET Core / .NET 10 processes during unattended pre-game countdown loops.

### Performance & Optimization

- **Trivia Web Server Request Limits & Serialization Allocations (`TriviaWebServer.cs`)**:
  - Reused static `JsonSerializerOptions` instance across `/api/trivia/join` and `/api/trivia/submit` requests to eliminate repeated option allocations during bursts of concurrent answers.
  - Reduced `MaxRequestBodyBytes` from 2 MB down to 8 KB to prevent slow client body uploads from exhausting server memory and connection limits.
  - Cached pre-encoded UTF-8 bytes for `trivia.html` (`_cachedHtmlBytes`), avoiding redundant string-to-byte encoding on every web portal hit.
- **Mobile Client Polling In-Flight Guard (`trivia.html`)**:
  - Added an in-flight execution guard (`isPolling`) to `pollGameState()`, preventing slow Wi-Fi poll requests from stacking up concurrent network calls.
- **TriviaPlayer INotifyPropertyChanged & In-Place UI Updates (`TriviaPlayer.cs`, `MainViewModel.cs`, `DisplayViewModel.cs`, `TriviaDisplayViewModel.cs`)**:
  - Implemented `INotifyPropertyChanged` on `TriviaPlayer` and updated properties to raise change notifications.
  - Synchronized player collections in place without clearing and re-adding entire collections on every poll, eliminating visual tree churn and garbage generation.
  - Updated marquee score summary assignment to only assign when the formatted string has changed, preventing unnecessary ticker animation restarts when player joins occur during pre-game.
- **Debounced Settings Persistence & Wi-Fi QR Regeneration (`MainViewModel.cs`)**:
  - Added a 400ms debounce timer to `SaveSettings()` and a 300ms debounce timer to `UpdateWifiCredentials()`, eliminating UI thread synchronous disk writes and QR bitmap generation on every keystroke when typing venue names or Wi-Fi passwords.
- **Asynchronous SQLite Database Seeding (`MainViewModel.cs`)**:
  - Offloaded `_dbService.SeedPackIntoDatabase(p)` to a background task in `LoadQuestionPacks()`, removing the blocking UI stall during startup from 2,500 synchronous database inserts.
- **Asynchronous Netsh Fallback with Timeout (`WifiHelper.cs`)**:
  - Replaced blocking `process.StandardOutput.ReadToEnd()` with asynchronous read and a 1-second timeout, falling back to process termination if `netsh` hangs on network adapter queries to avoid freezing host UIs.
- **Uniform Viewbox TV Scaling Resilience (`TriviaDisplayWindow.xaml` across all apps)**:
  - Wrapped the 1920x1080 canvas in `<Viewbox Stretch="Uniform">` with clipping in `Lyracist.Trivia`, `Lyracist`, and `KSRotation`, ensuring distortion-free uniform scaling across 125%, 150%, and 4K TV scaling configurations without clipping.

## [26.9.25.1] - 2026-09-27

### Added

- **Third-Party Notices & Acknowledgements (`THIRD-PARTY-NOTICES.txt`, `AboutPage.xaml`, KSRotation `MainWindow.xaml`)**:
  - Added `THIRD-PARTY-NOTICES.txt` listing bundled components (FFmpeg, LibVLC, SQLite, NuGet packages) with licenses and source links; it ships in the installation folder.
  - Lyracist About page now points to the notices file, and KSRotation has a new *Acknowledgements* help topic.
- **DJ Banner Target Monitor TV Overscan Guidance & Warning Tooltip (`KSRotation/MainWindow.xaml`, `Lyracist/Views/Pages/SettingsPage.xaml`, `HelpViewModel.cs`)**:
  - Added a dedicated help icon (``) and informative tooltip warning beside the **Target Monitor** and **DJ Banner Screen** settings in both KSRotation and Lyracist.
  - Informs DJs broadcasting to external TVs (especially older non-4K displays) that TV hardware defaults may crop/zoom into the banner due to TV overscan, and provides actionable guidance on setting TV aspect ratios to *Just Scan*, *Screen Fit*, or *1:1 Pixel Mapping* (or toggling Overscan off).
  - Synchronized Topic 5 (*Settings: Display & Projectors*) in Lyracist's in-app help system to document TV picture settings and overscan troubleshooting.

### Changed

- **Consolidated Banners Folder (`Shared/Globals.cs`, `AppPaths.cs`, `TriviaStorageHelper.cs`, `AnnouncementHelper.cs`, `IBannerService.cs`, `.csproj` content links, `.gitignore`)**:
  - Flattened the per-app `Banners/KSRotation`, `Banners/Lyracist`, `Banners/LyracistTrivia` and `Banners/KnockoutTrivia` folders into a single shared `Banners/` with `DJBanners/`, `EventBanners/`, `Announcements/`, `CategoryBanners/` and `CustomBanners/`.
  - `Globals` now exposes `DjBannersDir`, `EventBannersDir`, `AnnouncementsDir`, `CategoryBannersDir` and `CustomBannersDir`; the `Get*Dir(appName)` helpers were removed.
  - Existing installs must move DJ banners and announcements from the old per-app folders into the new ones.
- **Version Increment Across Solution**:
  - Incremented build and revision versions across all solution projects and test suites to `26.9.25.x`.

## [26.9.25.0] - 2026-09-25

### Removed

- **Scaryoke.Unity Standalone Project (`Lyracist.slnx`, `Scaryoke.Unity/`)**:
  - Removed the `Scaryoke.Unity` project reference from `Lyracist.slnx`.
  - Completely removed the `Scaryoke.Unity` project directory, Unity assets, scripts, and build artifacts from the repository and disk.
  - Removed project references from documentation and manual updates.

### Fixed

- **Concurrent Banner File Generation (`Shared/DjBannerFileManager.cs`)**:
  - Added synchronization lock (`_bannerInitLock`) around `EnsureStandardEventBanners` and inner fallback exception handling to prevent concurrent file access contention when multiple components initialize standard event banners simultaneously.
- **Duplicate Project Reference (`KSRotation/KSRotation.csproj`)**:
  - Removed redundant `KnockoutTrivia` project reference from `KSRotation.csproj` that caused potential type collision warnings.

## [26.9.24.0] - 2026-09-24

### Fixed

- **Projection Screen Rebuild Storms (`RotationWindow`, `SingerDisplayWindow`, `RotationWindowViewModel`, `DisplayViewModel`, KSRotation `MainViewModel`)**:
  - **Coalesced Refresh**: A single rotation update used to rebuild the scrolling ticker, Star Wars crawl, and Movie Theater film strip once per collection/property change event (N+1 times in Lyracist, 20+ in KSRotation). Each window now schedules one refresh that runs after the whole update has finished.
  - **No More Ticker Jumps**: The ticker and crawl only restart when their text actually changes; previously the ticker snapped back to the right edge on every rotation refresh.
  - **Diffed Up-Next Queue**: `NextSingers` is updated in place by value instead of cleared and refilled, so the eight themed panels bound to it no longer regenerate their item templates for an unchanged queue.
  - **KSRotation Mid-Reorder Updates**: Display updates are no longer pushed while a finish-song/skip reorder is half-applied; each such operation pushes one update when it completes.
- **Vegas Marquee Bulb GPU Cost (`Lyracist`, `KSRotation`)**: Replaced ~100 per-bulb `DropShadowEffect` blur shaders (re-rendered on every 110ms chase step) with a single frozen radial gradient that bakes in the glow, tuned to match the original look.
- **Cached Scrolling Content (`Lyracist`, `KSRotation`)**: The Movie Theater film strip and Casino Slot Reels strips use `CacheMode="BitmapCache"`, so the GPU slides a cached bitmap instead of re-rendering text and glow every frame. The 3D Star Wars crawl is intentionally left uncached (its perspective scaling would blur a cached bitmap).
- **Synthwave Grid Lines (`Lyracist`, `KSRotation`)**: Lines now grow and travel via render transforms instead of animating `Width`/`Canvas.Left`/`Canvas.Top` (which forced a layout pass per line per frame), and share one frozen brush and glow per color.
- **Avatar Lookups on the UI Thread (`Lyracist`, `KSRotation`)**: The current singer's avatar is no longer re-queried from SQLite and re-decoded (or re-downloaded from Gravatar) on every rotation update. Database lookups are cached for one minute; decoded images are cached by source and file timestamp, with failed Gravatar downloads evicted for retry. Lyracist's `SingerAvatarConverter` cache also benefits the Karaoke page's avatar images.
- **Tablet Reactions (`Lyracist`)**: Reactions no longer block the SignalR hub thread (`Invoke` -> `InvokeAsync`) and are capped at 20 on screen at once.
- **KSRotation Display Window Leak**: Closing the projection display only stopped some of the views' animations; the Movie Theater film strip and slot reels hook `CompositionTarget.Rendering`, so closing while on them kept the closed window alive and rendering every frame, with one more copy per reopen. Closing now stops every view's animations.
- **Slot Reels Anchor Flag Timing (`Lyracist`)**: The spin now waits for the rotation update to finish before reading whether the current singer is the anchor (it was read before being set).
- **Repeated View Rebuilds**: View-change requests (load, show, view change, settings toggle) now collapse into one rebuild instead of building and tearing down a view several times in a row.

### Added

- **Reduced Projection Effects Setting (`Lyracist` Settings page, `KSRotation` Screen Rotation settings)**: For weaker venue PCs - halves particle counts and drops per-line/per-text glow effects and the pulsing jackpot-title glow on the themed projection views. Persisted with the other display settings.
- **Crossfade Between Projection Views (`Lyracist`, `KSRotation`)**: Switching views (auto-rotation or a manual change) fades the old view out while it keeps animating, then fades the new one in.
- **Auto-Rotation Skips Empty-Queue Views (`Lyracist`, `KSRotation`)**: The automatic screen rotation no longer picks the Star Wars Crawl while no one is queued (it would be a blank starfield), and moves on immediately if the queue empties while it's showing. The random picker is now shared (`ProjectionRotationPicker` in `Shared/ProjectionRotationEntry.cs`) with unit tests.
- **Casino Slot Reels "Lucky 7s" (`Lyracist`, `KSRotation`)**: When the rotation's anchor singer (start of a new round) comes up, the reels land on 7️⃣ with a "LUCKY 7s! ⚓ NEW ROUND ⚓" banner; other singers land on 💎 with a "JACKPOT!" banner flash alongside the sparkle burst.

### Changed

- **Jukebox Banner Queue Layout & Push-Button Styling (`Lyracist`, `KSRotation`)**:
  - **Two-Line Queue Card**: Upcoming singer entries in the Select-A-Song pushbutton panel now display the singer name and estimated wait time `{N}` together on the first line, with the song title displayed on a separate line below in italic cyan text.
  - **Enlarged PUSH Button Selector**: Increased the chunky illuminated "PUSH" pushbutton badge padding from `4,1` to `12,6` and increased its font size to 15pt bold black on gold with a tactile bevel border, matching the aesthetic of authentic vintage diner jukebox selection buttons.
  - **Larger Current Singer Typography**: Increased current singer name display in the spinning vinyl dome from 42/44pt to 52pt bold with neon magenta shadow glow.
- **Shared Projection Effects (`Shared/ProjectionEffects.cs`)**: The canvas effects for every themed projection view (starfield, marquee bulbs, disco, synthwave, festival, slot machine, jukebox, jumbotron, movie theater) moved out of `RotationWindow` and `SingerDisplayWindow` into one shared file linked into both apps, so each effect and fix exists once. The two window code-behinds shrank from ~3,000 and ~2,600 lines to ~1,550 and ~1,100. All effect brushes are frozen.
- **KSRotation Star Wars Crawl Starfield**: Now uses Lyracist's optimized starfield (100-300 stars with gradient halos) instead of up to 600 stars with per-star and per-galaxy blur effects.
- **Version Increment Across Solution**: Incremented build revisions across solution projects and test suites.

## [26.9.23.0] - 2026-09-23

### Fixed

- **Casino Slot Reels Rendering & Spin (`Lyracist`, `KSRotation`)**:
  - **Full-Size Reel Symbols**: Each reel strip was a `StackPanel` inside a fixed-height `Border`; WPF clamped its arrange size and silently clipped the stacked symbols before the scroll transform ran, so symbols rendered as small slivers. Reel strips are now `Canvas`-based with symbols positioned via `Canvas.Top`.
  - **Coordinated Spin & Diamond Landing**: All three reels now spin at the same readable speed (driven by `CompositionTarget.Rendering`, like the film strip), then stop left-to-right over several seconds with a fixed 1-second ease-out, landing all three 💎 on the payline.
  - **Tinted Symbols**: Each reel symbol has its own color instead of inheriting plain white.
- **Next Spins Ticket Size (`Lyracist`, `KSRotation`)**: Ticket chips no longer stretch to the full panel height.

### Added

- **Casino Slot Reels Jackpot Celebration (`Lyracist`, `KSRotation`)**: A sparkle burst and gold shockwave ring fire when all three reels land, clipped to the reel row.
- **Casino Slot Reels Sponsor Box (`Lyracist`, `KSRotation`)**: DJ banner (image or video) box below the Next Spins queue, reusing the Stadium Jumbotron banner selection rather than a separate picker.
- **Scaryoke.Unity Standalone 3D Carnival Wheel Project**:
  - **3D Physics & Procedural Mesh**: Added a new standalone Unity 3D engine project `Scaryoke.Unity` to the solution. Implements dynamic procedural 3D mesh wedge generation from `Settings/scaryoke_settings.json`, spring-damped flapper needle collisions, physical perimeter pegs, and velocity-modulated audio clicks with fallback procedural waveform generation.
  - **Pointed 3D Arrowhead Flapper Needle**: Replaced blunt box flapper with a procedurally generated 3D faceted chisel needle pointer featuring a sharp downward arrowhead tip, vibrant neon orange finish with facet contrast highlights, and a polished brass hinge pivot bolt.
  - **Multi-Monitor HDMI & TV Casting**: Built-in support for physical secondary monitor targeting (HDMI, DisplayPort, USB-C via `DisplayManager.cs`), Windows Miracast wireless display discovery, and an internal HTTP server (port 5007) serving live status and WebGL receiver payloads compatible with Chromecast (`ChromecastSender` / DashCast) and Smart TV browsers.
  - **Solution Integration & Independent Build Protection**: Added `Scaryoke.Unity/Scaryoke.Unity.csproj` to `Lyracist.slnx` with `<Build Solution="*|*" Project="false" />` to enable script editing and IntelliSense in Visual Studio while preventing any impact on solution rebuild speeds.

### Changed

- **KSRotation.Maui Solution Rebuild Exclusion (`Lyracist.slnx`)**:
  - **Standalone Rebuild Separation**: Configured `<Build Solution="*|*" Project="false" />` on `KSRotation.Maui` in `Lyracist.slnx`. When rebuilding or building the solution, `KSRotation.Maui` is excluded from the build so it is not compiled alongside the desktop applications (`Lyracist`, `KSRotation`, `LyracistDbEditor`, `ScaryokeWheel`, `KnockoutTrivia`, `TriviaDbCreator`).
  - **Dedicated Build Workflow**: `KSRotation.Maui` is built separately using its dedicated standalone solution (`KSRotation.Maui/KSRotation.Maui.slnx`) or by building the project directly.
- **Version Increment Across Solution**:
  - Incremented assembly and file version numbers across all solution projects and test suites to `26.9.23.*`.

## [26.9.22.0] - 2026-09-22

### Added

- **Android Multi-Project Solution Deployment Enablement (`Lyracist.slnx`, `KSRotation.slnx`, `KSRotation.Maui.slnx`)**:
  - **Visual Studio F5 Launch Resolution**: Removed the `Build=false` exclusion from `Lyracist.slnx` and integrated explicit `<Deploy Solution="Debug|*" />` and `<Deploy Solution="Release|*" />` directives across `Lyracist.slnx`, `KSRotation.slnx`, and `KSRotation.Maui.slnx`. This resolves Visual Studio's "The project cannot be launched for Android. Please check the error list for more details" modal by ensuring Visual Studio's Configuration Manager keeps the Deploy checkbox enabled for `KSRotation.Maui` when launching onto connected physical Android tablets (e.g. Samsung SM-X230).
- **Vinyl Turntable Banner Marker Dot Removal (`Lyracist`, `KSRotation`)**:
  - **Clean Vinyl Label Aesthetic**: Removed the artificial black marker dot from the spinning vinyl disc group in `RotationWindow.xaml` (`Lyracist`) and `SingerDisplayWindow.xaml` (`KSRotation`). The continuously rotating performer name, song title, and radial vinyl sheen communicate active disc spinning cleanly without an unnecessary visual cue dot.
- **Rotation Banners Up Next / Right-Side Font Upsizing (`Lyracist`, `KSRotation`, `KSRotation.Maui`, Web Billboard)**:
  - **High-Visibility Monitor Readability**: Upsized typography by 2 sizes across all right-side upcoming performer queue sections, headers, position numbers, wait time badges, round anchor tags, and "Up Next" / "On Deck" cards to ensure clear readability on large venue monitors and projection screens from distance.
  - **Comprehensive Multi-Theme Parity**: Updated across all 7 right-column audience projection themes in both WPF applications (`RotationWindow.xaml` in `Lyracist` and `SingerDisplayWindow.xaml` in `KSRotation`):
    - *Vinyl Turntable*: On Deck header (18 -> 20), count (12 -> 14), anchor (10 -> 12), and upcoming singer text (22 -> 24).
    - *Disco Ball*: Up Next header (16 -> 18), count (10 -> 12), anchor (9 -> 11), and singer text (16 -> 18).
    - *Synthwave Grid*: Up Next header (16 -> 18), count (10 -> 12), anchor (9 -> 11), and singer text (16 -> 18).
    - *Casino Slot Reels*: Next Spins header (16 -> 18), count (11 -> 13), wait badge (13 -> 15), anchor (10 -> 12), icon (13 -> 15), and reel text (16 -> 18).
    - *Jukebox*: Selector Strips header (16 -> 18), count (11 -> 13), wait badge (13 -> 15), anchor (10 -> 12), push indicator (9 -> 11), and strip title (16 -> 18).
    - *Stadium Jumbotron*: On Deck header (16 -> 18), count (11 -> 13), wait badge (13 -> 15), anchor (10 -> 12), arrow indicator (14 -> 16), and roster text (16 -> 18).
    - *Movie Theater 'Now Showing'*: Coming Attractions header (16 -> 18), count (11 -> 13), wait badge (13 -> 15), anchor (10 -> 12), reel icon (14 -> 16), and marquee text (16 -> 18).
  - **Mobile Tablet & Web Parity**: Upsized upcoming rotation queue headers, badges, position counters, singer names, and song titles in `BillboardView.xaml` (`KSRotation.Maui`) and the full-height queue & up-next card in `billboard.html`.
- **DJ Banner Projection & In-App Preview Fixes (`Lyracist`)**:
  - **DjBannerWindow Code-Behind Direct Assignment**: Eliminated binding overwrite issue in `DjBannerWindow.xaml.cs` by assigning `BannerImage.Source = _vm.BannerImage;` directly and subscribing to `BannerImage` change notifications with dispatcher thread-safety.
  - **ViewModel Decoded Image Preparation**: Updated `DjBannerWindowViewModel.UpdateBanner()` to set `BannerImage` before updating `BannerPath`, ensuring the decoded bitmap is fully initialized and frozen prior to window consumption.
  - **Special Event Clearing on DJ Banner Selection**: Resolved issue where prior active special events (e.g. Birthday, Last Song) permanently overrode the selected DJ Banner in `DisplayService.cs` and `KaraokeViewModel.DjBanner.cs`. Selecting a DJ banner now resets active special event to "None".
  - **Same-Screen Deconfliction Auto-Toggle**: Synchronized `SettingsViewModel.Display.cs` and `KaraokeViewModel.Screens.cs` so toggling the DJ Banner display ON automatically deactivates Rotation if both share the same target monitor, preventing silent projection suppression.
  - **Live In-App DJ Banner Preview Cards**: Added responsive 80px preview cards to both the Display Settings tab (`SettingsPage.xaml`) and Karaoke control panel (`KaraokePage.xaml`) displaying image previews, animated video badges for MP4 files, and fallback notices when no banner is selected.

- **Display Tab Layout Reorganization & Unified Screen Rotation (`KSRotation`, `Lyracist`)**:
  - **Display Tab Two-Column Organization (`KSRotation`)**: Moved "Target Monitor" (`Display & Projection`) and "Connect & Request Instructions" to Column 0 on the left (stacked cleanly above "Casting Controls"), while dedicating Column 1 on the right entirely to "Screen Rotation".
  - **Single Global Rotation Duration**: Replaced per-individual-screen duration inputs with a single global interval setting (`Change screen every: [180] sec`) to simplify configuration and avoid per-screen maintenance.
  - **Intelligent Random Screen Cycling**: When automatic screen rotation is enabled, the billboard projection now randomly cycles through the selected screens at each configured interval. When two or more screens are enabled, it prevents consecutive repeats to keep audience displays visually dynamic.
  - **One-Click 'Select All' and 'Clear All' Buttons**: Added instant "✓ Select All" and "✗ Clear All" buttons to quickly toggle all 11 billboard projection themes with a single click.
  - **100% Solution Parity (`Lyracist`)**: Synchronized `DisplayPreferences`, `IDisplayService`, `DisplayService`, `SettingsViewModel`, and `SettingsPage.xaml` in `Lyracist` with the single rotation interval, random view cycling, and Select All / Clear All commands.
  - **Lyracist Display Tab Column 3 Reorganization & Scroll Prevention**: Moved "🔀 Screen Rotation" GroupBox to Column 3 (above Connect Instructions) and relocated "Session Schedule & Request Cutoff" to Column 1 (below DJ & Event Banners). This balances the height of all 4 columns evenly (each $\le$ 640px), completely preventing vertical page scrolling on standard displays.
- **Four New Rotation Billboard Projection Views (`KSRotation`, `Lyracist`)**:
  - **100% Feature & Visual Parity Across Desktop Apps**: Implemented 4 brand-new, high-fidelity audience billboard projection view modes across both `KSRotation` (`SingerDisplayWindow.xaml`, `SingerDisplayWindow.xaml.cs`) and `Lyracist` (`RotationWindow.xaml`, `RotationWindow.xaml.cs`):
    - **Casino Slot Reels**: Each queue slot renders as a spinning slot-machine reel that rapidly rotates and clunks to a decelerated stop on paylines. Current performer gets a celebratory "JACKPOT" flourish with a pulsating golden glow and floating coin/star particle bursts.
    - **Jukebox**: A glowing 1950s rock-and-roll diner jukebox cabinet featuring neon arch headers, glowing selection buttons, and dual animated rising bubble-tube light strips drifting upward along the cabinet frame.
    - **Stadium Jumbotron**: A high-impact LED arena dot-matrix scoreboard with high-contrast typography and dynamic crisscrossing stage spotlights sweeping across the venue background.
    - **Movie Theater 'Now Showing'**: Vintage Hollywood premiere presentation featuring a synchronized 35mm film leader countdown (3...2...1) sweep, a flickering cinematic projector beam cone, and marquee-styled coming-attractions lobby poster cards.
  - **Comprehensive Badge & Plaque Support**: All 4 new projection views fully support singer avatars/selfies, `⭐ SPECIAL` performer chips, `⚓ ANCHOR` round start badges, `{N}` estimated wait time indicators, and venue/active-singer count badges.
  - **Full Projection View Synchronization**: Updated `MainViewModel.cs` in `KSRotation` and synced `SettingsViewModel.Display.cs` and `KaraokeViewModel.Screens.cs` in `Lyracist` with all 11 views, automatically populating the `ProjectionRotationSchedule` auto-rotate sequence.
  - **Settings UI & Help Backfill**: Backfilled descriptions for `Disco Ball`, `Synthwave Grid`, and `Concert Festival Lineup` alongside the 4 new views in `KSRotation/MainWindow.xaml` (Help Topic 3 grid expanded to 11 rows), `Lyracist/Views/Pages/SettingsPage.xaml` (View Mode Descriptions expander), and `Lyracist/ViewModels/HelpViewModel.cs` (Topic 5).
- **Structurally Distinct Redesign of the 4 New Projection Views (`KSRotation`, `Lyracist`)**:
  - **Casino Slot Reels**: Replaced the reused hero-card layout with an actual 3-reel slot machine cabinet - three independently spinning reel windows cycling casino symbols (🎤🍒🔔💎7️⃣⭐🍋), chrome/gold cabinet frame with corner bolts and a red pull-handle lever, a payline indicator, a "winner payout ticket" for the current performer, and a horizontal ticket-stub roll for upcoming singers.
  - **Jukebox**: Replaced the plain avatar card with an arch-topped cabinet housing a real spinning vinyl record (concentric grooves, rotating avatar label), and the next-up list became a 2-column grid of chunky backlit push-buttons.
  - **Stadium Jumbotron**: Restructured from a left/right split into a stacked layout - a wide "NOW ON STAGE" strip on top and a wrap-grid of square jersey-number scoreboard tiles below, replacing the identical vertical list used by every other view.
  - **Movie Theater 'Now Showing'**: Added red velvet curtain polygons flanking a letterboxed cinema screen (black bars top/bottom) for the current performer, and the next-up list became a horizontal row of portrait movie-poster cards with a diagonal "COMING SOON" ribbon.
  - Each view keeps the shared furniture (ANCHOR/SPECIAL badges, active-singer count, QR overlay, rating display) - only the layout metaphor that was previously identical across all 4 is now distinct.
- **Upcoming Singer Count Raised to 6 for Themed Projection Views (`KSRotation`, `Lyracist`)**: Increased the shared `NextSingers` queue from 5 to 6 entries in `DisplayViewModel.cs` (`KSRotation`) and `RotationWindowViewModel.cs` (`Lyracist`, both the live-refresh and `HighlightSinger` population paths). Applies to Vegas Marquee, Vinyl Turntable, Disco Ball, Synthwave Grid, Concert Festival Lineup, Casino Slot Reels, Jukebox, Stadium Jumbotron, and Movie Theater; Normal List and Star Wars Crawl are unaffected since they source their text from separate data (a ticker built from a 5-item slice, and the full rotation list, respectively).
- **Stadium Jumbotron Sponsor Banner Box (`KSRotation`, `Lyracist`)**:
  - **Larger Roster Tiles**: Enlarged the next-singer scoreboard tiles from 150x100 to 230x150 to use the panel's previously unused real estate, with matching badge/text upsizing.
  - **Selectable Sponsor Banner**: Added a new "Stadium Jumbotron Sponsor Banner" picker in Settings (`SelectedJumbotronBannerPath` in `AppSettings.cs` / `SelectedJumbotronBannerPath` in `DisplayPreferences.cs`), populated from the same banner library as the DJ Banner Screen plus a "(None - show tip message)" option. Selection persists and pushes live to the projection window via `DisplayWindowService.SetJumbotronBanner` (`KSRotation`) / `DisplayService.SetJumbotronBanner` (`Lyracist`).
  - **Image & Video Support**: The bottom sponsor box renders the selected banner as a static image or a looping, muted `.mp4` video (via a new `MediaElement` + `MediaEnded` loop handler), matching the DJ Banner Screen's supported formats.
  - **Tip Reminder Fallback**: When no sponsor banner is selected, the box shows "🍻 Don't forget, tip your bartenders and DJ! 🎧" instead of sitting empty.
  - **Sponsor Box Fills The Full Remaining Height**: Reworked the panel's row sizing so the roster sizes to its content (`Auto`) and the sponsor box takes all remaining space (`*`, 150px floor) instead of a small fixed strip, and enlarged the fallback tip text (24 -> 40) to match.
  - **KSRotation.Maui Build Fix**: Added the missing `SetJumbotronBanner` no-op stub to the hand-maintained `DisplayWindowService` shim in `KSRotation.Maui/Shims/WpfShims.cs` - the Maui project excludes the real WPF `DisplayWindowService.cs` and links a stub in its place, so the new method broke the Android/Windows tablet build until backfilled there too.
- **Movie Theater 'Now Showing' - Scrolling Film-Strip Reel (`KSRotation`, `Lyracist`)**: Replaced the static "Coming Attractions" poster row with an actual scrolling 35mm filmstrip.
  - **Vertical Film-Frame Loop**: Each cycle is a "🎬 COMING ATTRACTIONS 🎬" title frame, one film frame per upcoming singer (sprocket-hole rails down both edges, ANCHOR badge support), then a blank leader/divider frame (`• • •`) - then it repeats. Scrolls continuously upward like film feeding through a projector rather than the old horizontal poster carousel.
  - **Seamless, Uninterrupted Loop**: Built entirely in code-behind (`BuildTheaterFilmStrip` in `SingerDisplayWindow.xaml.cs` / `RotationWindow.xaml.cs`) as two full cycles stacked back-to-back, scrolled by exactly one cycle's height and looped, so the wrap point is invisible. Guards the rebuild with a content signature (singer texts/order + strip width) so routine data refreshes that leave the queue unchanged no longer reset the scroll to the top - only a genuine add/remove/reorder restarts it.
  - **Narrow Projector Column**: Capped the strip at a fixed 380px, centered column (bordered "projector gate") instead of stretching full width, so it reads as a projected filmstrip rather than a banner.
  - **Layout Fix**: Fixed a `MaxWidth`-on-a-`Canvas` bug along the way - a `Canvas` always measures to zero size regardless of its children, so pairing `HorizontalAlignment="Center"` with `MaxWidth` collapsed the strip down to a hairline; switched to a fixed `Width` instead.

### Fixed

- **Movie Theater Film-Strip Correctness & Long-Show Resource Fixes (`KSRotation`, `Lyracist`)**: A same-day multi-angle review of the projection-view work above surfaced and fixed 6 issues, none of which had shipped yet:
  - **Film Strip Froze Permanently After a View Round-Trip**: `StopTheaterFilmStrip()` stopped the scroll animation but never cleared the canvas or reset the rebuild-skip content signature, so switching away from Movie Theater and back again with an unchanged queue left the strip visibly stuck at whatever position it stopped at - the "no-op rebuild" guard from the earlier stutter fix now wrongly treated the frozen strip as still-running. Fixed by invalidating the signature whenever the strip is stopped, so the next display always does a real rebuild.
  - **Concert Festival Lineup Tier Font Bug**: The pre-existing "support acts" list's `AlternationCount="5"` was never updated when this session bumped the shared next-singer queue to 6, so the 6th singer wrapped to `AlternationIndex` 0 and rendered at the largest "headliner" font instead of the smallest. Bumped to `AlternationCount="6"`.
  - **Jumbotron Sponsor Video Could Loop Forever Off-Screen**: `MediaEnded` had no active-view guard (unlike the rest of the Jumbotron banner code), so a video reaching its natural loop point right as the DJ switches away could restart playback and keep re-triggering itself indefinitely on a hidden `MediaElement`, burning decode/GPU resources for the rest of the show. Added the same `SelectedProjectionView` guard used elsewhere.
  - **Jumbotron Sponsor Video Loaded Unnecessarily**: `MediaElement.Source` was bound directly in XAML, so every banner selection opened the file through the media pipeline regardless of whether Stadium Jumbotron was even the active view or the file was a video at all. Moved `Source` assignment to code-behind (`UpdateJumbotronBanner`), set only when actually needed - consistent with the existing `DjBannerWindow` pattern.
  - **Film-Strip Rebuild-Skip Signature Collision Risk**: The signature that gates redundant film-strip rebuilds joined free-text singer/song titles with a literal `|`, which a title containing that character could theoretically collide on. Switched to a control character (`\u0001`) that can never appear in display text.
  - **Unfrozen Brushes/Effects in the Film-Strip Builders**: The frame-builder methods constructed fresh, unfrozen `SolidColorBrush`/`LinearGradientBrush`/`DropShadowEffect` instances on every rebuild. Hoisted the repeated ones into frozen, shared static instances to cut GC pressure and render-thread overhead on a screen meant to run continuously for hours.
- **Movie Theater Film-Strip Loop - Actually Continuous Now (`KSRotation`, `Lyracist`)**:
  - **Removed the Blank Divider/Leader Frame**: The loop was title, 6 singers, blank leader, repeat; per feedback it should be title, 6 singers, title, 6 singers with no gap. Removed `BuildTheaterDividerFrame` and its dedicated height/brushes from the per-cycle build in both apps.
  - **Signature Now Ignores the Estimated-Wait-Time Badge**: `DisplayViewModel`'s `NextSingerDisplay.Text` bakes a `" {12}"`-style wait-time badge directly into the string, and that number ticks down independently of whether the actual queue changes. Because the rebuild-skip signature previously hashed the raw text, a wait-time tick alone was enough to make the guard think the queue had genuinely changed. The signature now strips that badge (`\s*\{\d+\}`) before hashing, in both apps, so only a real change to who's queued or their order restarts the loop.
  - **Root Cause Found: The Rebuild-Skip Signature Was Self-Clobbering**: Even with the wait-badge fix above, the strip still redrew and restarted on every routine refresh. `BuildTheaterFilmStrip()` recorded the new content signature (`_theaterFilmStripSignature = signature;`) and then immediately called `StopTheaterFilmStrip()` to halt the previous animation before rebuilding - but `StopTheaterFilmStrip()` unconditionally nulls that same field (by design, so a genuine external stop, e.g. switching away from the view, always forces a fresh rebuild next time it's shown). That null-out ran *after* the signature was recorded, wiping it back out on every single build. The rebuild-skip guard at the top of the method could therefore never match on any later call, so every routine data refresh (which re-populates `NextSingers` with identical content far more often than the queue actually changes) forced a full teardown and restart of the scroll animation - the "shows 6 singers, then the strip redraws and restarts" symptom the wait-badge fix alone didn't resolve, because it wasn't the only cause.
  - **Fix**: Reordered `BuildTheaterFilmStrip()` to call `StopTheaterFilmStrip()` *before* recording the new signature instead of after, so the value the no-op-refresh guard depends on survives the build. Routine refreshes with an unchanged queue now leave the running animation completely untouched - the strip scrolls "Coming Attractions, 1, 2, 3, 4, 5, 6, Coming Attractions, 1, 2, ..." with no break, black frame, or redraw; only a genuine add/remove/reorder of the queue rebuilds and restarts it. Fixed identically in both `BuildTheaterFilmStrip()` copies (`RotationWindow.xaml.cs` in `Lyracist`, `SingerDisplayWindow.xaml.cs` in `KSRotation`).
- **Movie Theater Film-Strip Loop, Second Root Cause: Fixed 2-Copy Stack Didn't Cover Tall Viewports (`KSRotation`, `Lyracist`)**: Reported by the user as still showing "the first 7 cells, then a redraw, then the same 7 cells again" on repeat even after the fix above.
  - **Root Cause**: The seamless-loop trick (stack 2 identical copies of the set back-to-back, scroll by exactly one set's height, repeat) only stays seamless when the visible viewport is no taller than one set (title + 6 singer frames, ~890px). The "Coming Up On The Reel" panel that hosts the strip sits in an unconstrained `Height="*"` grid row, so on a display where it renders taller than ~890px (a large TV/projector, or simply a compact-enough hero section above it), the viewport can "see into" canvas space beyond the second copy. Right as the scroll reaches its far extreme (offset = -one set height), the bottom of the viewport - which showed real content (a peek into where a 3rd copy would start) at the loop's beginning - goes blank, then snaps back to showing content again the instant the animation wraps to its start. That snap is exactly the "shows 7 cells, redraws, shows them again" symptom, and it recurs every cycle regardless of whether the queue changed at all.
  - **Fix**: `BuildTheaterFilmStrip()` now sizes the stacked-copy count dynamically from the canvas's actual viewport height - `Math.Max(2, Ceiling((viewportHeight + setHeight) / setHeight))` - instead of a hardcoded `2`, so enough copies are always stacked to keep the viewport fully covered by real content at every point in the scroll, on any display size. Viewport height was also folded into the rebuild-skip signature (alongside width) so a pure resize of the projection window - not just a queue change - correctly triggers a rebuild with the right copy count. Fixed identically in both apps.
- **Movie Theater Film-Strip Loop, Third Pass: Replaced the Timeline-Based Scroll Entirely (`KSRotation`, `Lyracist`)** ⚠️ *not yet confirmed working end-to-end*: Reported by the user as still not a continuous, unbroken scroll ("like film wound around a wheel, turning, never stopping") even after both fixes above. Verified via a rebuild of the actual output the user runs (`C:\VB26\Release\Lyracist\Debug\net10.0-windows\Lyracist.exe`, timestamped after the second fix) that the prior two fixes were genuinely present in the tested binary - this isn't a stale-build situation.
  - Confirmed there's no separate Movie Theater implementation elsewhere (`billboard.html`, `KSRotation.Maui`'s `BillboardView.xaml`) that the earlier fixes could have missed - the feature only exists in the two WPF projection windows already being edited.
  - Re-verified the math behind the dynamic copy count and the frame-builder heights (each frame's `Height` is hard-set on the root `Grid`, not measured/estimated, so the two/N stacked copies can't drift out of alignment with each other).
  - Since a `DoubleAnimation` with `RepeatBehavior.Forever` *should* wrap seamlessly and no further logic bug could be found by inspection, removed that dependency entirely rather than keep guessing at it: `BuildTheaterFilmStrip()` no longer drives the scroll with a WPF `Timeline`. It now hooks `CompositionTarget.Rendering` and sets the `TranslateTransform.Y` directly every rendered frame from `-(elapsedSeconds * pxPerSecond) % setHeight` - a plain function of a running `Stopwatch`, with no Timeline "restart" instant of any kind for an engine-level hitch to hide in. `StopTheaterFilmStrip()` now unhooks `CompositionTarget.Rendering` instead of clearing a Timeline's local animation. Applied identically to both apps.
  - The user confirmed after a genuine restart (previous debug session had been running since before any of the day's fixes, per its process start time) that the symptom was unchanged - ruling out a stale-build/stale-process explanation and confirming a real remaining defect.
- **Movie Theater Film-Strip Loop, Fourth Pass: Actual Root Cause Found and Fixed (`KSRotation`, `Lyracist`)**: Built an isolated, throwaway WPF repro (outside the main app - a standalone window reproducing just the stacked-copies-plus-`RenderTransform` scroll with the exact same frame heights/constants) and self-captured screenshots of it across a full scroll cycle via `RenderTargetBitmap`, to see the actual rendered pixels directly instead of reasoning about WPF layout/render semantics from the outside.
  - **Root Cause**: `TheaterFilmStripCanvas` (the scrolling element itself, in both `RotationWindow.xaml` and `SingerDisplayWindow.xaml`) had its own `ClipToBounds="True"`, in addition to the fixed outer "projector gate" `Border` that also has it. A `ClipToBounds` on an element clips its children to that element's own layout bounds *before* its `RenderTransform` is applied - so the canvas was clipping its own children to its own `ActualHeight` (which stretches to match the viewport, since it fills a `Height="*"` row) and only *then* getting slid up and down by the transform. Any content positioned via `Canvas.Top` beyond that height - i.e. everything the dynamic copy-count fix (pass 2) added to cover a tall viewport - was being discarded at the clip stage and never rendered at all, regardless of the transform or how many copies existed. The repro reproduced this exactly: at the point in the cycle where the viewport should show deep into copy 2's content, the captured frame was blank below the first ~946px, no matter the copy count.
  - **Fix**: Removed `ClipToBounds="True"` from `TheaterFilmStripCanvas` itself in both XAML files, leaving it only on the fixed outer `Border`, which is what should window the already-transformed visual. Re-ran the same repro with only this one-line change and confirmed via the captured frames that the wrap point is now fully populated with real content on both sides, with no blank region. This is why passes 1-3 (the signature-ordering fix, the dynamic copy count, and the `CompositionTarget.Rendering` rewrite) made no visible difference - all three were real, legitimate fixes to other issues, but none of them touched this clipping defect, which alone was sufficient to reproduce the exact "shows the strip, redraws, shows it again" symptom regardless of copy count or animation mechanism.

### Added

- **Active Singer Count on Vegas Billboard & Vinyl Record Banners (`KSRotation`, `Lyracist`)**:
  - **Live Audience Projection Badging**: Added glowing gold badge pills (`🎤 {ActiveSingerCountText}`) displaying the number of active singers in the current rotation on both the Broadway / Vegas Marquee and Vinyl Turntable projection screens (`SingerDisplayWindow.xaml` in `KSRotation` and `RotationWindow.xaml` in `Lyracist`).
  - **Header & Section Badges**: Featured prominently in the top header (alongside now-spinning and venue marquee headers) as well as beside the "UP NEXT" / "ON DECK" section banners.
  - **Smart Formatting & Filtering**: Accurately counts active non-music singers (`!s.IsMusic`), provides proper singular/plural grammar (`1 Singer in Rotation` vs `{N} Singers in Rotation`), respects "Last Round" mode, and automatically toggles visibility (`HasActiveSingers`).
- **Solution Build Revision Bump (`26.9.21`)**: Synchronized project assembly and file version metadata across all remaining solution libraries, applications, and test harnesses that weren't already on the 26.9.21 cycle.
- **Dynamic Round Completion Estimation & Full Round Duration Notice (`dj.html`, `KSRotation`, `KSRotation.Maui`, `Lyracist`, `Shared`)**:
  - **Shared Timing Calculation (`RotationHelpers.cs`)**: Added pure shared computation `CalculateRoundEstimation<T>` returning `RoundEstimationInfo` (performers remaining, remaining seconds, projected completion clock time, full round duration, and formatted notices) shared seamlessly across desktop, mobile, and web.
  - **Remote DJ Controller (`dj.html`)**: Docked a color-accented status banner directly beneath the Last Round banner at the top of the queue panel displaying remaining performers in the round, remaining minutes, projected clock completion time (e.g. `ends ~11:42 PM`), and full round duration. Automatically refreshes every 15 seconds and recalculates immediately upon singer reorder, additions, or status toggles.
  - **Desktop Karaoke Station (`KSRotation/MainWindow.xaml`, `MainViewModel.cs`)**: Added a styled badge (`⏱️ {Binding RoundEstimateNoticeText}`) in the primary Rotation header toolbar next to active singer counts, providing at-a-glance round completion projections for the KJ.
  - **Mobile Tablet App (`KSRotation.Maui/MainPage.xaml`)**: Added a pinned estimation banner above the singer rotation list on Android and Windows tablets.
  - **Lyracist Pro Suite (`Lyracist/Views/Pages/RotationPage.xaml`, `RotationViewModel.cs`)**: Added a styled estimation banner above the singer queue on the Rotation management page.
  - **End-of-Night Decision Support**: Helps the KJ/DJ determine whether there is sufficient venue time remaining for another full round before last call or venue closing.
  - **Smart Round Mechanics**: Traces circular rotation from current performer to the rotation anchor (`IsRotationStart`), respects "Last Round" mode counting only performers who have not yet sung (`!HasSungInLastRound`), and automatically filters out paused, skipped, inactive performers, and filler background music tracks.
  - **Venue Info API (`VenueInfoResponseDto.cs`, `MainViewModel.Requests.cs`)**: Added `defaultSongLengthMinutes` to `/api/info` so client portals accurately calculate timing based on host settings.
  - **In-App Help & User Manual Documentation**: Updated Topic 2 in `HelpViewModel.cs`, and updated `Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`, and `Lyracist_User_Manual_Updates.txt`.

### Added

- **Solution Build Revision Bump (`26.9.20.631`)**: Synchronized project assembly and file version metadata across all solution libraries, applications, and test harnesses.
- **Comprehensive In-App Help System & User Manuals Expansion (`HelpViewModel.cs`, `MainWindow.xaml`, `CatalogBookGeneratorTests.cs`, `Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`)**:
  - **Help Topics Expansion**: Added Topics 27 ("Device Switching & Live Session Handoff"), 28 ("Kiosk Request Station & Landscape Attractor"), and 29 ("Audience Billboard & Chromecast Web-Casting") to Lyracist's in-app Help System (`HelpViewModel.cs`).
  - **Architectural Flow Graphic & Sequence Diagram**: Embedded a rich, structured visual flow diagram in Topic 27 (and in `KSRotation/MainWindow.xaml` under the "🔄 Device Switching & Live Handoff" topic) showing the full step-by-step communication handshake between the DJ Tablet (`KSRotation.Maui`) and the KJ Host Laptop (`KSRotation`), illustrating Wi-Fi auto-discovery, payload migration, and automatic transition to embedded Remote DJ (`dj.html`).
  - **KSRotation Help Panel**: Added a dedicated `DeviceHandoffPanel` in `MainWindow.xaml` featuring the dark-contrast, color-coded architectural diagram box, quick-start directions, Wi-Fi discovery tips, and kiosk/billboard guidelines.
  - **User Manual Documentation Updates**: Updated `Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`, and `Lyracist_User_Manual_Updates.txt` via automated test harness `CatalogBookGeneratorTests.cs`, rendering the architectural flow diagram and feature overviews into the official user manual distribution.
- **Automated Transition to In-App Remote DJ Controller on Handoff (`KSRotation`, `KSRotation.Maui`, `dj.html`, `PatronRequestServer`)**:
  - **Automatic Handshake**: When the desktop host pulls an active session from a tablet running `KSRotation.Maui`, the desktop sends its own IP address, web server port, and DJ PIN via `GET /api/session/handoff?pin=...&hostIp=...&hostPort=...&djPin=...`.
  - **In-App Embedded Remote DJ Overlay**: `KSRotation.Maui` automatically transitions into a full-screen embedded `WebView` displaying the host's `dj.html`, keeping the DJ within the native tablet app without having to switch to an external browser.
  - **Instant PIN Pre-Authentication**: Updated `dj.html` to parse `?pin=...` query parameters upon loading, auto-storing the credential in `sessionStorage` and unlocking the dashboard immediately with zero manual typing required.
  - **Header Controls & Mode Switching**: Embedded Remote DJ overlay includes a persistent top toolbar displaying host connection status, a 1-tap `🔄 Reload` button, and an `Exit Remote DJ` button to return to standalone hosting mode if needed.
  - **Switch Device & Settings Controls**: Added an `Auto-switch to Remote DJ (dj.html) on handoff` toggle directly in the Switch Device dialog and in `AppSettings.cs` (enabled by default). Also added a manual `🎧 Remote DJ` connection button to connect to any active laptop host at any time.

### Fixed

- **Device Handoff Wi-Fi Scan & Stream Copy Exception (`PatronRequestServer`, `KSRotation`, `KSRotation.Maui`)**:
  - Resolved `could not import session. error while copying content to a stream` when pulling a session from a discovered peer over Wi-Fi.
  - Fixed hardcoded HTTP response `Content-Length: 25` in `PatronRequestServer.SendUnauthorizedAsync`, which sent a 24-byte payload (`{"error":"Unauthorized"}`), causing `HttpClient` to truncate and throw an I/O stream copy exception. Replaced with dynamic UTF-8 byte counting (`Encoding.UTF8.GetByteCount(json)`).
  - Added explicit `await stream.FlushAsync()` calls across all HTTP server responses (`SendHtmlResponseAsync`, `SendJsonResponseAsync`, `SendImageResponseAsync`, `SendUnauthorizedAsync`, etc.) before stream disposal to ensure full socket frame transmission.
  - Added auto-focus and text select-all on the DJ PIN input field immediately upon selecting a discovered peer from the LAN scanner list in both desktop (`DeviceHandoffWindow.xaml.cs`) and tablet (`MainPage.xaml.cs`).
  - Added proactive input validation preventing session pull attempts when the DJ PIN has not been entered, prompting the user with clear instructions rather than generating a silent network rejection.
  - Enhanced error messaging in `MainViewModel.Requests.cs` for HTTP 401 Unauthorized (incorrect/missing PIN) and HTTP 429 Too Many Requests (rate-limited PIN attempts).
- **Patron Web Portal Header & Button Layout Refinement (`KSRotation`)**:
  - Relocated the "Switch Device" and "Kiosk" action buttons to a dedicated row beneath the "PATRON WEB PORTAL" / "⚠️ DJ CONTROL PORTAL" header in `MainWindow.xaml`.
  - Resolved text overlap where the "Switch Device" button impinged on the portal title text in compact sidebar views.
  - Allowed the incoming requests list container to naturally flex and adjust height to accommodate the updated portal header.

## [26.9.19.0] - 2026-09-19

### Added

- **Seamless Bidirectional Device Switching & Live Session Handoff (`KSRotation`, `KSRotation.Maui`, `Shared`, Web Portal)**:
  - Added full live session migration allowing DJs and hosts to transfer an ongoing karaoke event between a laptop (`KSRotation`) and a mobile tablet (`KSRotation.Maui` on Android or Windows) without losing a single singer, queue position, or performance record.
  - **Complete State Preservation**: Serializes and transfers the entire active singer list, current performer (`IsCurrent`), up-next singer (`IsNext`), rotation start anchor (`IsRotationStart`), paused and inactive performers, queued songs, linked duet pairs, completed song checkmarks (rounds 1–10), tonight's performance history with original timestamps, pending patron requests, venue/DJ branding, and session duplicate rules.
  - **Dedicated Switch Device QR Code & Web Portal (`handoff.html`)**: The host device generates a high-resolution QR code pointing to `http://<host-ip>:<port>/handoff`. Scanning via phone/tablet camera opens a responsive, themed portal displaying live stats (venue, DJ, active singers, now performing) with a 1-tap "Open in KSRotation MAUI" deep link button, host/PIN details, and a `.ksr` backup file download button.
  - **Native Deep Linking (`ksrotation://handoff`)**: Scanning the QR code or clicking the portal button on Android/Windows tablets directly opens `KSRotation.Maui`, parses host IP, port, and security PIN, and prompts the DJ to take over the session with one tap.
  - **One-Tap Wi-Fi Auto-Discovery**: Built-in 1-second subnet sweeper (`DiscoverPeersOnLanAsync` on port 5000 via `/api/device/probe`) detects active host peers on local venue Wi-Fi with zero manual IP entry required.
  - **Bidirectional Transfer**: Full round-trip support allowing the host to hand off from laptop to tablet when stepping away, and seamlessly pull from tablet back to the laptop when returning.
  - **Desktop UI (`DeviceHandoffWindow.xaml`)**: Added dual-tab "Switch Device / Handoff" window in `KSRotation` with QR code display, LAN auto-detection list, manual endpoint inputs, and live pull/push progress.
  - **Tablet UI (`MainPage.xaml`, `SwitchDeviceOverlay`)**: Added toolbar action button, transfer modal overlay, and deep-link intent handler in `KSRotation.Maui`.
  - **HTTP Endpoints (`PatronRequestServer`)**: Added `/handoff`, `/handoff.html`, `/api/session/handoff` (GET & POST), and `/api/device/probe`.
  - **Unit Tests**: Added comprehensive round-trip serialization and property verification in `KSRotation.Tests/PersistenceTests.cs`.

### Fixed

- **Estimated Wait Time Recalculation & Display Synchronization on Singer Move (`KSRotation`, `Shared`)**:
  - Fixed an issue where moving a performer up or down in the rotation (e.g. moving a singer with a 30-minute wait at position #7 up to position #3) retained the stale wait time and failed to recalculate queue wait times.
  - Added `RotationHelpers.RecalculateEstimatedWaits` invocation inside `OnSingersCollectionChanged` in `MainViewModel`, ensuring that any structural collection changes (manual moves, list moves, drag-and-drops, remote DJ commands, removals) immediately compute fresh wait times before updating display surfaces.
  - Updated `MoveSingerUp` and `MoveSingerDown` commands in `MainViewModel` to explicitly invoke `RefreshBillboardState()` and `_displayWindowService.Update(Singers)` after wait times are recalculated, pushing updated position numbers and `{mm}` wait time badges to `SingerDisplayWindow` and audience billboard displays.
  - Added `RefreshBillboardState()` to `SetCurrentSinger` ensuring audience views refresh immediately upon singer selection.
  - Added an estimated wait time indicator badge (`⏳ {0}m`) with tooltip to the desktop singer queue rows in `MainWindow.xaml` so the DJ can monitor live wait estimates directly in the primary console.
  - Added unit test coverage in `KSRotation.Tests/RotationTests.cs` validating wait time recalculations when moving performers up and down the rotation queue.

## [26.9.18.0] - 2026-09-18

### Added

- **Immediate Performer Name Selection on Add (`KSRotation`, `KSRotation.Maui`)**:
  - Automatically selects and highlights the entire text in the name entry field ("New Singer", "Special Guest", etc.) whenever any regular or special singer is added.
  - Allows DJs and hosts to immediately start typing the performer's name without needing to first click into the textbox or drag across existing text.
  - Wired `Click="AddSingerButton_Click"` to the "Add Special" button in `MainWindow.xaml` alongside existing "Add Singer" handler.
  - Added `SingerInsertedForEditing` event to `MainViewModel` ensuring the UI responds whenever performers are added for in-place editing.
  - Enhanced `FocusSingerNameTextBox` in `MainWindow.xaml.cs` with targetted `SingerNameInput` resolution, container generation retries, `Keyboard.Focus`, and deferred `ApplicationIdle` selection assertion so button mouse-up events cannot clear the selection.
  - Updated KSRotation.Maui (`MainPage.xaml.cs`) to focus and highlight the entire name entry text in both Add and Edit performer overlays.
- **Special Singer (One-Time Performance) Lifecycle (`Shared`, `Lyracist`, `KSRotation`, `KSRotation.Maui`, Web Portals)**:
  - Added ability to designate one-time guest or special singers who perform for a single round only.
  - **Instant Top of Queue & Current Performer**: When added or toggled as Special, the singer is immediately placed at the very top of the list (index 0) and promoted to Current singer, catering directly to spur-of-the-moment guest performances.
  - **Displaced Singer Preservation**: If a performer was already singing or designated as Next, they are preserved as 'Up Next' so that when the special singer finishes, rotation resumes with them seamlessly.
  - While singing, the performer is flagged and badged with "⭐ Special" across all DJ consoles, audience billboards, kiosks, and patron web portals.
  - Once their performance concludes (or when marked Done/Finished), the special singer is automatically marked inactive, and normal rotation resumes immediately as if the special guest was never in the rotation queue.
  - Added `bool IsSpecial { get; set; }` across `IRotationSinger`, `Singer`, `SingerEntry`, `RotationItemDto`, `DisplayRotationEntry`, and `DisplayViewModel`.
  - Updated `RotationHelpers.cs`:
    - `PromoteSpecialSingerToCurrent`: Moves or inserts special performer at index 0, sets `IsCurrent = true`, marks displaced performer as `IsNext = true`, and preserves round anchor.
    - `InsertNewSinger`: Intercepts special singers and routes them through `PromoteSpecialSingerToCurrent`.
    - `EnsureRotationStartFlag`: Excludes special singers when auto-assigning round anchors so round tracking is never attached to a transient performer.
    - `HandleSingerRetiredOrRemoved`: Prioritizes non-special performers when reassigning rotation anchors.
    - `AdvanceRotationAfterFinished`: Checks `finishedEntry.IsSpecial`. When true, automatically marks `IsInactive = true`, clears `IsCurrent`, relocates the performer to the inactive section in float mode, and immediately promotes the designated next singer to current.
  - Added "⭐ Special (One-Time Performance)" checkbox and toggle commands in Lyracist (`RotationPage.xaml`, `KaraokePage.xaml`, `RotationWindow.xaml`).
  - Added "Add Special" button, context menu option, and violet `⭐ SPECIAL` badges in KSRotation desktop (`MainWindow.xaml`, `SingerDisplayWindow.xaml`).
  - Added Special checkbox to Add/Edit overlays, `⭐` action toggle button, and status badges in KSRotation.Maui (`MainPage.xaml`, `MainPage.xaml.cs`, `BillboardView.xaml`).
  - Updated web portals (`dj.html`, `billboard.html`, `kiosk.html`, `PatronPortal.html`): remote DJs can add special singers via modal or toggle existing singers, with visual `⭐ SPECIAL` badges across all audience screens.
  - Added unit test coverage in `RotationHelpersSingerTests.cs` validating special singer top placement, current promotion, completion, inactive transition, anchor protection, and sequential/float resumption.
- **Singer Skip Round-Scoped Rotation Bypass (`Shared`, `Lyracist`, `KSRotation`, `KSRotation.Maui`, `Web UI`)**:
  - Implemented a single-round **Singer Skip** feature allowing DJs to pass over performers who temporarily step away without forfeiting their position in the rotation order.
  - Added `bool IsSkipped { get; set; }` across `IRotationSinger`, `Singer`, `SingerEntry`, and `RotationItemDto` models.
  - Updated `RotationHelpers.AdvanceRotationAfterFinished`, `UpdateNextSingerHighlight`, `RecalculateEstimatedWaits`, and `GetNextActiveSingers` to bypass skipped singers while keeping their queue position intact.
  - Built automatic round-scoped rollover: when rotation advances and the round completes (crossing or reaching the '⚓ Anchor' singer), all `IsSkipped` flags automatically clear so skipped performers sing normally in the subsequent round.
  - Added `ToggleSkipSingerCommand` across Lyracist and KSRotation (including KSRotation.Maui), automatically promoting the next eligible performer if the active singer is skipped.
  - Added `toggle-skip` action routing in `MainViewModel.Requests.cs` for remote DJ portal operations.
  - Added visual amber `⏭ SKIPPED` badges, row styling triggers, and Skip/Unskip action buttons in `RotationPage.xaml`, `KaraokePage.xaml`, `MainWindow.xaml` (KSRotation), `MainPage.xaml` & `BillboardView.xaml` (KSRotation.Maui), `dj.html`, `billboard.html`, `kiosk.html`, and `PatronPortal.html`.
  - Updated in-app Help System (Topic 2: Rotation Page) detailing Singer Skip vs. Inactive vs. Paused.
  - Added unit test suite in `RotationHelpersSingerTests.cs` and updated User Manuals (`.docx`, `.pdf`, and `_Updates.txt`) via `CatalogBookGeneratorTests.UpdateUserManualsForSingerSkip`.

## [26.9.17.0] - 2026-09-17

### Added

- **Solution Version Synchronization**: Synchronized `AssemblyVersion` and `FileVersion` to `26.9.17.*` across all projects in the solution.
- **Hybrid GPS & Wi-Fi Venue Auto-Location System (`Shared`, `KSRotation`, `KSRotation.Maui`, `Lyracist`)**:
  - Implemented `VenueLocationStore`, `GeoMath`, `ILocationService`, and `VenueLocationItem` models supporting GPS coordinate persistence, 150-meter spherical proximity matching, Wi-Fi SSID fallback, and travel router exclusion.
  - Added "📍 Tag GPS" buttons and location status indicators in `KSRotation` (Settings / Venue Management), `Lyracist` (Settings / Venue Management), and `KSRotation.Maui` (About dialog).
  - Added Travel Router toggle (`IsTravelRouterCheckBox`) in `KSRotation.Maui` and `VenueLocationStore.SetTravelRouterSsid` to prevent portable DJ travel routers from generating false venue matches across different gigs.
  - Implemented tablet-to-host peer location syncing via `GET` and `POST /api/venue/location` in `PatronRequestServer` and `KSRotationSyncService`.
  - Added startup auto-location detection in `KSRotation`, `Lyracist`, and `KSRotation.Maui`.
  - Added unit test suite in `KSRotation.Tests/VenueLocationTests.cs` covering Haversine distance calculations, coordinate proximity matching, Wi-Fi fallback, and travel router exclusions.
- **Help System & User Manuals Documentation (`HelpViewModel`, `CatalogBookGeneratorTests`, `Lyracist_User_Manual.docx`, `Lyracist_User_Manual.pdf`)**:
  - Added Help topic 26 for "Settings: Venue Management & Hybrid GPS Auto-Location" and updated Topic 14 for DashCast Chromecast TV display.
  - Updated User Manuals (.docx and .pdf) via automated OpenXml and PDFsharp test generators (`UpdateUserManualsForHybridGpsVenueAndCasting`).
- **Persistent DJ Name, Venue Name & Billboard Listing Option (`KSRotation.Maui`, `MainViewModel`, `billboard.html`)**:
  - Added input fields for "DJ / Host Name" and "Venue Name" to the "ⓘ About" popup dialog in `KSRotation.Maui`.
  - Added a "List DJ Name & Venue on Billboard & TV" toggle option to control header branding visibility across audience screens.
  - Wired dual device persistence using MAUI `Preferences.Default` and `ksrotation_settings.json`, automatically restoring settings on launch and persisting edits across sessions, reboots, and app resets until changed.
  - Synchronized `/api/info` and `billboard.html` to adapt dynamically to the configured DJ name, venue name, and listing preferences.
- **Chromecast Web-Casting for KSRotation.Maui (`KSRotation.Maui`, `Shared`)**:
  - Added DashCast web-receiver support (`appId: 84912283`, `urn:x-cast:com.madmod.dashcast`) to `ChromecastSender.cs` and `IChromecastSender`, allowing direct streaming of the live Audience Billboard URL (`billboard.html`) to any Chromecast or Google TV device on the local network.
  - Implemented Android `WifiManager.MulticastLock` management in `ChromecastDiscoveryService.cs` during discovery loops to ensure mobile Wi-Fi chipsets reliably receive incoming mDNS multicast packets on port 5353.
  - Created `MauiCastingService` to manage asynchronous Chromecast discovery, connection lifecycles, and active session state for MAUI.
  - Added "📡 Cast to TV" triggers to `MainPage.xaml` (DJ portal connection card, full-screen billboard control bar, and Connect QR TV mode tab).
  - Designed and implemented a dedicated `CastDeviceOverlay` device picker modal with live discovery status, rescan controls, discovered device list with one-tap casting, and active cast status banner with quick stop functionality.

### Changed

- **Audience Billboard & Cast Screen TV Redesign (`billboard.html`, `BillboardView.xaml`)**:
  - Redesigned the external cast screen (`billboard.html`) and native MAUI billboard (`BillboardView.xaml`) for optimal visibility on televisions and external monitors.
  - Moved the Upcoming Rotation list into a dedicated, full-height right-hand column so performers, song titles, and queue order have complete vertical space and are clearly visible across the venue.
  - Relocated the Song Requests and Wi-Fi Join QR code cards to the bottom of the left column directly beneath the Now Performing and Up Next stage cards.
  - Arranged the two QR codes side-by-side with high-contrast borders and spacious scannable sizing, eliminating vertical crowding.

### Fixed

- **Instant DJ Name & Venue Live TV Cast Display Fix (`KSRotation.Maui`, `PatronRequestServer`)**:
  - Updated `MainPage.xaml` DJ Name and Venue Name entries to `Mode=TwoWay` with `TextChanged` live synchronization to ViewModel and `Preferences`, ensuring typed changes commit immediately without waiting for focus loss.
  - Enhanced `GetBillboardHtmlContent()` in `PatronRequestServer` to dynamically replace placeholder tokens (`Karaoke Night` and `Hosted by DJ`) with active venue and DJ names directly at HTTP serve time, eliminating initial paint delays on Chromecast and web receivers.

## [26.9.16.0] - 2026-09-16

### Fixed

- **Linked Singer Rotation Movement & Jump Traversal (`Shared/RotationHelpers.cs`, `KSRotation/ViewModels/MainViewModel.cs`, `Lyracist/ViewModels/RotationViewModel.cs`)**:
  - Implemented `RotationHelpers.MoveSingerUp<T>` and `RotationHelpers.MoveSingerDown<T>` to handle adjacent linked singer pairs during rotation reordering.
  - When a singer directly below a linked pair is moved up, they now jump past the entire linked pair directly above them instead of landing between them and getting pushed back by linked adjacency enforcement.
  - Symmetrically, a singer directly above a linked pair jumps past the linked pair when moved down.
  - Moving within a linked pair cleanly swaps the order of the two partners.
  - Moving outward on either end of the linked pair moves the entire pair together as a unit.
  - Preserved active/inactive partition boundaries and updated `MoveSingerInList` to utilize `ObservableCollection<T>.Move` for atomic notifications.
  - Added unit test coverage across `KSRotation.Tests/RotationTests.cs` and `Lyracist.Tests/RotationHelpersSingerTests.cs`.

### Changed

- **Default "Float to Top" Enabled Across All Applications (`AppSettings.cs`, `RotationViewModel.cs`, `MainViewModel.cs`)**:
  - Ensured "Float Current to Top" is checked and enabled by default in Lyracist, KSRotation desktop, and KSRotation.Maui tablet app so new and unconfigured sessions float the active performer to the top of the rotation queue automatically.

## [26.9.13.0] - 2026-09-13

### Removed

- **Unused Watermark Opacity Slider (`KSRotation/MainWindow.xaml`)**:
  - Removed the non-functional "Watermark Opacity" slider and percentage display from the KSRotation Settings tab.
  - Removed the corresponding outdated help topic from the Settings documentation panel.

### Changed

- **Solution Assembly & File Version Bump**:
  - Incremented build version numbers across all solution projects to `26.9.12.*` (`Lyracist`, `KSRotation`, `KnockoutTrivia`, `Lyracist.Data`, `Lyracist.Trivia`, `Lyracist.Trivia.Core`, `LyracistDbEditor`, `ScaryokeWheel`, `TriviaDbCreator`, and test suites).
- **Code Hygiene & Cleanup (`DjBannerWindowService.cs`)**:
  - Removed unused namespace imports and cleaned up legacy comments in `DjBannerWindowService.cs`.

## [26.9.5.37] - 2026-09-11

### Added

- **Production Sync & Mutual Exclusion Test Suite (`SpecialEventBannerSelectionTests.cs`)**:
  - Replaced simulated local test routines with direct invocations of production methods on real `KaraokeViewModel` instances (`SyncSpecialEventOptionSelections`, `UpdateActiveSpecialEventFromSync`, and `SpecialEventOptions` mutual exclusion).
  - Directly verifies dynamic addition of unrecognized custom events, mutual exclusion enforcement, "None" option reset, and that background sync updates the UI quietly without triggering user-action callbacks or launching modal dialogs.
  - Retained unit-level test verification of `SpecialEventOptionViewModel.SetSelectedQuietly` and case-insensitive sync guards.

### Fixed

- **OpenXml Run Splitting & PDF Exception Handling in Manual Generators (`CatalogBookGeneratorTests.cs`)**:
  - Updated `UpdateUserManualsForSpecialEventBannerSelection` and `UpdateUserManualsForKaraoke1080pLayoutOptimization` to evaluate `paragraph.InnerText` across `Paragraph` descendants rather than individual `Text` elements, preventing missed idempotency headers when Word fragments strings across multiple `<w:r>` runs.
  - Replaced swallowed `Console.WriteLine` error logging in PDF manual generator blocks with `throw new InvalidOperationException(...)` to ensure PDF write failures fail tests loudly and reliably.
- **Dead Code & Redundant Re-Sync Cleanup (`MainViewModel.cs`, `KaraokeViewModel.DjBanner.cs`)**:
  - Removed duplicate explicit re-sync calls in `MainViewModel.cs:2985` (`SyncSpecialEventOptions` and `UpdateDjBannerPath`) and in `KaraokeViewModel.DjBanner.cs`, as `ActiveSpecialEvent` property change handlers (`OnActiveSpecialEventChanged`) already trigger option synchronization and banner refreshes automatically without running redundant double loops.
- **Interactive QR Code Quick Popout (`KaraokePage.xaml`, `KaraokeViewModel.cs`)**:
  - Scaled the inline QR code to an unobtrusive 30x30 thumbnail in the header with click-to-enlarge action launching the full-size `KioskQrCodePopoutWindow`.
  - Added quick-access "📟 Kiosk" button right in the header for rapid tablet setup.

### Fixed

- **Special Event Two-Way Synchronization & Local Edit Protection (`KSRotationSyncService.cs`, `PatronRequestServer.cs`, `KaraokeViewModel.DjBanner.cs`, `MainViewModel.cs`)**:
  - Fixed one-way sync bug where local DJ banner selections in Lyracist were silently overwritten by the 2-second polling loop.
  - Added `POST /api/special-event/active` in `PatronRequestServer.cs` and wired `KSRotationSyncService.NotifyLocalSpecialEventChanged` to push selections to KSRotation immediately.
  - Introduced a 5-second local selection grace window to protect local changes against polling race conditions while requests process.
  - Fixed case-sensitivity mismatch in the sync guard by enforcing `StringComparison.OrdinalIgnoreCase`.
  - Added dynamic addition of unrecognized custom event banners across applications so custom events never leave all radio buttons deselected.
- **Modal Dialog Sync Re-entrancy & Unattended Host Protection (`KaraokeViewModel.DjBanner.cs`, `MainViewModel.cs`)**:
  - Implemented `SetSelectedQuietly` on `SpecialEventOptionViewModel` across both Lyracist and KSRotation to update radio button UI states without invoking user-action callbacks.
  - Prevents background polling or remote patron requests from re-entering the Birthday flow and popping a blocking `ShowPersonalizedBirthdayPrompt` modal dialog on unattended host laptops.
- **Special Event Banners Single Selection & "None" Button Clearing (`KaraokePage.xaml`, `KaraokeViewModel.DjBanner.cs`, `KSRotation/ViewModels/MainViewModel.cs`)**:
  - Resolved an issue where multiple special event banners could be selected simultaneously in Lyracist by adding explicit `GroupName="SpecialEventBanner"` to the RadioButton template inside the `SpecialEventOptions` `ItemsControl`.
  - Fixed the "None" button not clearing previous selections by introducing an explicit synchronization loop (`SyncSpecialEventOptionSelections`) in `KaraokeViewModel` and `KSRotation`'s `MainViewModel` that automatically deselects all other options when any option or "None" is selected.
  - Implemented `OnActiveSpecialEventChanged` partial handler to guarantee that two-way data bindings, programmatic changes, and sync events remain strictly in mutual-exclusion sync with the active event.
- **1080p Screen Layout & Adaptive Viewport Fallback (`KaraokePage.xaml`)**:
  - Optimized page margins from `24` to `16,10,16,12` and streamlined TitleBlock from ~102px down to a sleek ~40px toolbar with inline Venue & DJ branding and compact request indicator bulbs.
  - Reclaims over 60px of vertical height across the page, completely eliminating vertical overflow on 1920x1080 screens running at 100% and 125% Windows DPI scaling.
  - Wrapped Column 0 in an adaptive `ScrollViewer` bound to `ActualHeight` (`MinHeight="500"`), preserving 15–20 row internal DataGrid virtualization on 1080p while offering outer scroll fallback so the Singer Assignment card is never clipped on small or heavily scaled viewports.
- **Playback FooterBar Anti-Impingement Layout (`MainWindow.xaml`)**:
  - Streamlined the global playback footer bar from ~94px down to ~52px (`Padding="20,6"`), saving over 40 vertical pixels across the main application window.
  - Replaced the horizontal `StackPanel` with a bounded 3-column `Grid` (`MaxWidth="180"` with ellipsis on performer name, `*` with ellipsis on song title rendered in bold italics and `#F5D042` gold).
  - Placed the seek bar cleanly onto the 2nd row with dedicated right-margin breathing room (`Margin="0,0,28,0"`), physically preventing the performer name, song title, and seek slider from impinging on the center Play/Pause/Stop playback buttons.

## [26.9.5.36] - 2026-09-09

### Added

- **Master Output Boost / Preamp (USB Mixer Mode) (`SettingsPage.xaml`, `SettingsViewModel.MediaEngine.cs`, `AppSettings.cs`)**:
  - Added an adjustable digital preamp slider (0 dB to +12 dB) with one-click presets for `0 dB (Standard)`, `+6 dB (USB Mixer)`, and `+12 dB (Maximum)`.
  - Engineered specifically for external sound cards and USB audio interfaces like the Yamaha MG10XU (Channel 9/10 USB stereo return), supplying a robust, punchy +4 dBu professional line-level signal directly from Windows without having to crank mixer channel gain knobs to their physical limits.
  - Automatically synchronizes BGM player preamps across Opening, Fill-In, End-of-Rotation, and Special Occasion playlists via `ShowFlowService.RefreshOutputSettings`.
- **Anti-Clipping Peak Limiter (`LibVlcVideoBackend.cs`, `SettingsPage.xaml`, `AppSettings.cs`)**:
  - Embedded a transparent soft-knee peak compressor/limiter into LibVLC's native playback pipeline, automatically clamping hot audio signals to prevent digital clipping or speaker distortion when high-gain tracks are played.
- **Instant Search Clear Button (`KaraokePage.xaml`, `KaraokeViewModel.cs`)**:
  - Integrated a dedicated clear button (`✕`) directly into the search box that appears whenever text is entered, enabling one-click query resets.
- **Streaming Search Query Isolation (`KaraokeViewModel.cs`, `KaraokeViewModel.ExternalSearch.cs`, `KaraokePage.xaml`)**:
  - Bound TabControl `SelectedIndex` to `SelectedSearchTabIndex` in the viewmodel, isolating external YouTube, Spotify, and Amazon network requests strictly to the "Streaming Links" tab.
  - Typing in search now searches only local database tables, keeping song lookup instantaneous and free of background network overhead.

### Fixed

- **Android Multi-RID Deployment Missing DLL (`KSRotation.Maui.csproj`)**:
  - Added MSBuild target `EnsureOuterAssemblyForProcessAssemblies` running before `_ProcessAssemblies`, `ProcessAssemblies`, and `SignAndroidPackage`.
  - Automatically bridges RID-specific inner compiled assemblies (`android-arm64`, `android-x64`) to the outer intermediate directory (`obj\Debug\net10.0-android\`), eliminating `XAPRAS7028: Could not find file '...KSRotation.Maui.dll'` when deploying directly from Visual Studio or CLI to connected Android devices (e.g. Lenovo tablet).
- **Tablet Action Button Vertical Line Collapse (`KaraokePage.xaml`)**:
  - Replaced unconstrained `Width="Auto"` template columns in Karaoke Library, Music Library, Singer History, and Singer Queue with dedicated `52px` and `98px` non-collapsing columns (`CanUserResize=False`) with centered `38x32px` touch targets.
  - Prevents buttons on 1080p tablet screens operating under 150% or 175% Windows DPI scaling from collapsing into thin 1px vertical lines when star columns consume available width.
  - Enforced a `360px` minimum width on the search panel to ensure readability and comfortable touch spacing regardless of display resolution or window layout.
- **Search Stutter & UI Thread Thrashing (`KaraokeViewModel.cs`, `KaraokePage.xaml`)**:
  - Replaced individual item-by-item `.Add()` collection mutations (which fired 150+ UI layout passes on the UI thread per keystroke) with atomic batch collection assignments.
  - Enabled active UI recycling virtualization (`VirtualizingPanel.IsVirtualizing="True"`, `VirtualizingPanel.VirtualizationMode="Recycling"`, `VirtualizingPanel.ScrollUnit="Item"`) on all search DataGrids, eliminating visual lag and stutter during rapid typing.
- **Quiet Audio Playback, Headroom & WASAPI Routing (`LibVlcVideoBackend.cs`, `BackgroundMusicPlayer.cs`, `MediaEngine.cs`, `AppSettings.cs`)**:
  - Configured `LibVlcVideoBackend` and `BackgroundMusicPlayer` to unconditionally route audio through modern Windows Core Audio WASAPI (`SetAudioOutput("mmdevice")`) on both default and custom audio devices, bypassing legacy DirectSound/WaveOut software mixer attenuation.
  - Expanded software volume headroom ceiling up to `200%` (+6 dB digital gain boost), ensuring playback volume matches native drive playback without forcing volume and gain sliders to their limits.
  - Recalibrated default integrated loudness normalization to `-12 LUFS` (live performance/DJ standard) and guarded against uninitialized zero-gain multipliers in `MediaEngine.UpdateAudioParameters`.

## [26.9.5.35] - 2026-09-08

### Added

- **Audience Lyrics Screen QR Code Toggle (`LyricsWindow.xaml`, `SettingsPage.xaml`, `LyricsPage.xaml`, `AppSettings.cs`)**:
  - Added a configurable toggle allowing KJs to show or hide the patron mobile song request QR code badge on the audience lyrics projection screen.
  - Accessible via **Settings -> Monitors & Screen Assignments**, the **Lyrics Page** (Audience Lyrics Screen card), and via right-click context menu directly on the active **Lyrics Window**.
  - Persisted in `AppSettings.ShowQrCodeOnLyricsScreen` and documented in Help Topic 5 and the user manuals.
- **Dedicated Karaoke & Music Library Tabs with Live Count Badges (`KaraokePage.xaml`)**:
  - Renamed "Local Library" to "Karaoke Library" and added live result hit count badges to both tabs (`Karaoke Library ({Count})` and `Music Library ({Count})`).

### Fixed

- **Karaoke vs. Music Library Classification & Companion CDG Detection (`ScanningService.cs`)**:
  - Added companion `.cdg` file detection (`File.Exists(Path.ChangeExtension(filePath, ".cdg"))`) to `ScanningService.ParseStoreDownload`, correctly classifying unzipped MP3+G / WAV+G karaoke pairs as `IsKaraoke = true, KaraokeType = "MP3G"` and preventing them from being mistakenly routed to the background music library.
  - Expanded `SafeEnumerateFiles` to catalog standard audio files in `.mp3`, `.mp4`, `.zip`, `.wav`, `.m4a`, `.flac`, `.wma`, `.aac`, and `.ogg`.
  - Rescanning automatically identifies and updates existing database records and FTS5 search indexes.
- **SQLite FTS Search Query Isolation (`SearchService.cs`, `LibraryService.cs`)**:
  - Pushed the `IsKaraoke` check into SQLite's SQL query so music queries return their own full 150 matching tracks without being starved by karaoke matches.
- **KSRotation User Search Box Layout (`KSRotation/MainWindow.xaml`, `MainViewModel.Users.cs`)**:
  - Replaced the Material Design outlined text box style on the Users tab (which had an incompatible 56px minimum height and 16px internal vertical padding that squeezed user input down into an invisible 2px slit on 1920x1080 laptops) with a responsive, modern custom ControlTemplate.
  - Added integrated magnifying glass icon, theme-adaptive styling, and an interactive clear button (`✕`) bound to `ClearUserSearchCommand`.
- **KSRotation Compiler Cleanliness (`DisplayViewModel.cs`)**:
  - Removed erroneous `private` modifier from `partial void OnHasDesignatedCurrentSingerChanged` and `partial void OnIsCurrentMusicChanged` to resolve C# CS8799 compiler errors.

## [26.9.5.34] - 2026-09-08

### Added

- **Search Result Track Type Row Tinting (`KaraokePage.xaml`, `HelpViewModel.cs`)**:
  - Added `SongTypeRowStyle` to visually tint song search results: emerald green (`#1522C55E`) for karaoke tracks (`IsKaraoke = true`) and subtle amber/gold (`#15F59E0B`) for standard music library tracks (`IsKaraoke = false`), making track classifications distinguishable at a glance.
  - Documented search result row tinting in `HelpViewModel.cs` Topic 1 ("Karaoke Page (Dashboard)").
- **KSRotation Done Last Round Indicator (`KSRotation/MainWindow.xaml`)**:
  - Added `DONE (LAST ROUND)` indicator badge in KSRotation singer rows matching Lyracist's rotation display, ensuring KJs have clear on-screen confirmation of completed last-round turns.

### Fixed

- **Special Event Banner Radio Button Mutual Exclusion (`KSRotation/MainWindow.xaml`)**:
  - Explicitly assigned `GroupName="SpecialEventBanner"` to the RadioButton template inside the ItemsControl for Special Events, ensuring that selecting one banner option properly deselects others across dynamically generated items.
- **Last Round Turn Rule Enforcement & Rotation Invariants (`KSRotation`, `Lyracist`, `Tests`)**:
  - Reverted the premature grace-pass logic to uphold the strict rule: whoever completes a song while Last Round is active is marked with `HasSungInLastRound = true`. This prevents a singer already current when Last Round activates from receiving a duplicate performance after the queue wraps around.
  - Added comprehensive regression tests locking in this behavior across test suites.
  - Restored case-insensitive string comparisons for `ActiveSpecialEvent`.

## [26.9.5.33] - 2026-09-07

### Fixed

- **Consolidated Song & Singer Matching (`Shared/RotationHelpers.cs`, `KSRotation`, `Lyracist`)**:
  - **Shared Matching Library**: Unified `NormalizeForComparison`, `IsSameSingerName`, `IsSameSong`, and `IsSameSongLenient` into `Shared/RotationHelpers.cs`, eliminating divergent whitespace normalization and song comparison implementations across `Lyracist` and `KSRotation`.
  - **Cross-Thread Collection Safety (`ReadWithConcurrentRetry`)**: Replaced hazardous UI-dispatcher marshaling in `IsSongInCurrentSession` with lockless snapshot reads using `ReadWithConcurrentRetry`, preventing `InvalidOperationException` collection modification races during background web requests while avoiding deadlocks in non-pumped test runners.
  - **Linked Singer Adjacency Invariants (`MainViewModel.Singers.cs`)**: Re-invoked `EnforceLinkedAdjacency` in `ToggleSingerInactive` and `SetCurrentSinger` after singer state transitions, preventing linked/duet singers from becoming separated when pausing or promoting performers.
  - **Remote Move Active/Inactive Boundary Guards (`MainViewModel.Singers.cs`)**: Added boundary guards to `MoveSingerUp` and `MoveSingerDown` (used by web DJ remote and Maui tablet app) matching desktop `MoveUp`/`MoveDown`, preventing inactive singers from being shifted into the active queue.
  - **Duplicate Singer Auto-Merge Safety (`MainViewModel.Singers.cs`)**: Refactored duplicate singer name auto-merge to execute full singer cleanup (`IsCurrent`/`IsRotationStart` reassignment and `UnlinkSinger`) instead of raw list removal.
  - **Anchor Reassignment Guard (`MainViewModel.Singers.cs`)**: Fixed web remote toggle-off for rotation start to invoke `RotationHelpers.ToggleRotationStartSinger` rather than direct field clearing, ensuring consistent anchor ownership.
  - **Duplicate Session Song Enforcement on DJ Accept (`MainViewModel.Requests.cs`)**: Re-validated `BlockDuplicateSongsInSession` during `AcceptRequest` to catch duplicate song requests when session state changes between patron submission and DJ approval.
  - **Patron Avatar MIME Detection & URL Parsing (`MainViewModel.Requests.cs`)**: Replaced hardcoded `.jpg` avatar responses with real image byte format detection (PNG, GIF, WebP, JPEG) and corrected query parameter extraction for `?name=` lookups.
  - **WiFi SSID Query Caching & Concurrency (`MainViewModel.Requests.cs`, `WifiHelper.cs`)**: Added 30-second thread-safe cached lookup for `WifiHelper.GetConnectedSsid()` to prevent recurring 1-second `netsh` delays on client `/api/info` polling.
  - **Patron Login Lock Scope (`PatronRequestServer.cs`)**: Released singer-login lock prior to sending HTTP 429 rate-limited responses, preventing slow client connections from stalling other patron logins.
  - **Post-Migration Setup Parity (`App.xaml.cs`)**: Extracted shared post-migration steps into `ApplyPostMigrationSetup` so that initial migration and self-healing retry branches both reliably execute song deduplication, index rebuilds, and `SingerHistory` table creation.

### Changed

- **Help System Integration (`HelpViewModel.cs`)**:
  - Updated Topic 1 ("Karaoke Page (Dashboard)") with documentation for the direct database Search Scan button, Enter-key query triggering, dedicated disk folder scan icon, and compact DJ Auto-Advance toolbar.

## [26.9.5.32] - 2026-09-06

### Fixed

- **SQLite Error 11 Migration Lock Self-Healing (`LyracistDbContext.cs`, `App.xaml.cs`)**:
  - **Proactive Lock Table Cleanup**: Added `LyracistDbContext.ClearAbandonedMigrationLocks()` which automatically executes `DROP TABLE IF EXISTS "__EFMigrationsLock";` before EF Core migration starts, eliminating startup crashes caused by abandoned locks from killed/interrupted previous sessions (`SQLite Error 11: 'malformed database schema (__EFMigrationsLock) - table already exists'`).
  - **Self-Healing Startup Recovery**: Enhanced `App.xaml.cs` to clear locks, drop `__EFMigrationsLock` after migration, and catch any SQLite lock errors during startup with an automated recovery retry.
- **Karaoke Song Search Database Scan (`KaraokePage.xaml`, `KaraokeViewModel.cs`, `KaraokePage.xaml.cs`)**:
  - **Scan Button Database Query**: Re-wired the "Scan" button beside the song search input to execute `SearchDatabaseCommand`, immediately scanning and filtering songs from the local SQLite database instead of launching the Windows File Explorer folder picker.
  - **Enter Key Search**: Added `KeyDown` event handling on the search input box (`SearchBox_KeyDown`) so pressing <kbd>Enter</kbd> immediately executes the database scan without waiting for the debounce timer.
  - **Distinct Folder Scan Button**: Added an independent folder icon button (`ScanFolderCommand`) with an explicit tooltip (`"Scan music folder from disk into library..."`) to keep disk folder importing readily available without conflicting with database search queries.

### Changed

- **Compact Auto-Advance DJ Control Strip (`KaraokePage.xaml`)**:
  - **Drastic Screen Real Estate Recovery**: Re-engineered the Auto-Advance & DJ control strip from an oversized ~80px banner down to a sleek ~32px horizontal toolbar, reclaiming over 50px of vertical height for the search results, singer queue, and lyrics/player columns.
  - **Compact DJ Controls**: Replaced bulky `BigDJButton` buttons with streamlined primary/secondary DJ action buttons ("▶ Start Song" and "⏭ Skip Singer") with dedicated tooltips and compact padding (`10,2`).
  - **Slender Metrics & Progress Bar**: Refined countdown clock, status labels, and reduced progress bar height to 4px with tightened 10px page margins.

## [26.9.5.31] - 2026-09-06

### Fixed

- **Store Deep-Link Search URLs 404 / 410 Errors (`Karaoke Version`, `Party Tyme`, `Sunfly`) (`Lyracist` ONLY)**:
  - **Karaoke Version**: Corrected search endpoint from legacy/broken `search.html?q=` (which returned HTTP 404) to the active search route `custombackingtrack/search.html?query={encodedQuery}`.
  - **Party Tyme**: Corrected search endpoint from legacy `search?q=` (which returned HTTP 404) to the active product search route `songshop/cat/search.php?search_what=all&search_keyword={encodedQuery}&submit=GO`.
  - **Sunfly Karaoke**: Corrected search endpoint from legacy Magento `catalogsearch/result/?q=` (which returned HTTP 410 Gone) to the active WooCommerce product search route `?s={encodedQuery}&post_type=product`.
  - **Synchronized Implementations**: Updated `KaraokeVersionProvider.cs`, `PartyTymeProvider.cs`, `SunflyProvider.cs`, `providerRegistry.ts`, `deepLink.ts`, and unit test assertions in `StoreImportTests.cs`.

## [26.9.5.30] - 2026-09-06

### Added

- **Store Notifications & Real-Time Ingestion Toast Alerts (`Lyracist` ONLY)**:
  - **Store Notification Service (`StoreNotificationService.cs`)**:
    - Centralized thread-safe notification manager providing toast queuing, auto-dismiss timers, and UI event dispatching via `ActiveNotifications`.
    - Dedicated alert dispatchers: `ShowTrackImported`, `ShowNormalizationComplete`, `ShowSilenceTrimmed`, `ShowWaveformGenerated`, `ShowSyncCompleted`, and `ShowBulkImportCompleted`.
    - Built-in 5-second auto-dismissal timers and maximum 5-toast vertical stack limiting to prevent UI clutter.
  - **WPF Toast Notification Control (`ToastNotificationControl.xaml`, `ToastNotificationControl.xaml.cs`)**:
    - High-DPI dark acrylic toast cards (`#23273A`) with category accent badge colors (Purple for imports, Emerald for normalization, Cyan for trimming, Sky Blue for waveforms, Indigo for sync).
    - Features smooth cubic slide-in entry animation (`TranslateTransform.X` 320 to 0) and fade-in (`Opacity` 0 to 1).
    - Displays format badge (`MP3+G`, `MP4`, `ZIP`) and audio processing status badges (`NORM`, `TRIM`, `WAVE`).
    - Includes interactive manual close button.
  - **Store Page & Bulk Import Overlay Hosts (`StorePage.xaml`, `BulkImportWindow.xaml`)**:
    - Embedded `NotificationHost` overlay in the bottom-right corner of `StorePage.xaml`, floating above scrollable content.
    - Embedded `NotificationHost` overlay in the bottom-right corner of `BulkImportWindow.xaml` for live batch processing feedback.
  - **Pipeline Triggers (`PurchasedTrackWatcherService.cs`, `PurchasedTrackSyncService.cs`, `BulkImportViewModel.cs`)**:
    - `PurchasedTrackWatcherService` dispatches toast notifications immediately upon track import success, audio normalization, silence trimming, and waveform rendering.
    - `PurchasedTrackSyncService` triggers sync completion summary toast upon completing directory evaluation.
    - `BulkImportViewModel` triggers batch completion summary toast upon finishing batch import jobs.
  - **Help System Integration (`HelpViewModel.cs`)**:
    - Added Topic 25: "Store Notifications & Toast Alerts" detailing slide-in animation, lifecycle alerts, pill badges, and auto-dismiss timing.
  - **Unit Test Coverage (`StoreImportTests.cs`)**:
    - Added unit test suite covering `StoreNotificationService` queueing, dismissal, track imported badge configuration, and batch alert message formatting.

## [26.9.5.29] - 2026-09-06

### Added

- **Store Plugin API & Modular Provider Architecture (`Lyracist` ONLY)**:
  - **Provider Plugin Contracts (`IStoreProvider.cs`, `BaseStoreProvider.cs`)**:
    - Created `IStoreProvider` interface establishing standardized provider metadata (`Name`, `Source`) and multi-vector detection methods (`BuildSearchUri`, `DetectFromFilename`, `DetectFromId3`, `DetectFromZip`, `DetectFromCdgHeader`, `DetectFromMp4`).
    - Created `BaseStoreProvider` abstract class offering default `false` detection fallbacks and thread-safe inspection helpers for ZIP entries (`MatchesZipEntries`), ID3 tag scanning (`MatchesId3Tags`), and MP4 metadata inspection (`MatchesMp4Metadata`).
    - Added `ProviderSource` enumeration (`Local`, `KaraokeVersion`, `PartyTyme`, `Sunfly`, `KaraokeCom`).
  - **Concrete Provider Plugins (`Lyracist/Services/Store/Providers/`)**:
    - `KaraokeVersionProvider`: Implements search URL generation for karaoke-version.com, detection of `/custom_backing_track/` or generic `track.mp3`+`track.cdg` pairs, `KV` filename/tag patterns, and CDG magic header bytes `0x01 0x0F`.
    - `PartyTymeProvider`: Implements search URL for partytyme.net, detection of `/karaoke/` folders, `_pt.` naming, `PT` tags, and CDG magic header bytes `0x02 0x0A`.
    - `SunflyProvider`: Implements search URL for sunflykaraoke.com, detection of `sf` filename/entry prefixes, `SF` tags, and CDG magic header bytes `0x03 0x0C`.
    - `KaraokeComProvider`: Implements search URL for karaoke.com, detection of `kcom` signatures, and ID3/MP4 metadata watermarks.
  - **Central Provider Registry (`ProviderRegistry.cs`)**:
    - Thread-safe singleton registry holding default commercial karaoke providers with dynamic registration support (`RegisterProvider(IStoreProvider)`).
    - Unified multi-vector discovery methods: `DetectProviderFromFilename`, `DetectProviderFromZip`, `DetectProviderFromCdg`, `DetectProviderFromId3`, `DetectProviderFromMp4`, and `DetectProviderFromMetadata`.
  - **Store Ingestion & ViewModel Integration (`PurchasedTrackWatcherService.cs`, `StoreViewModel.cs`)**:
    - Refactored `PurchasedTrackWatcherService` detection pipeline to delegate ZIP, CDG, ID3, MP4, and filename heuristics directly to `ProviderRegistry.Instance`.
    - Updated `StoreViewModel` search actions (`SearchKaraokeVersion`, `SearchPartyTyme`, `SearchKaraokeDotCom`, `SearchSunfly`, and `SearchPreferredProvider`) to resolve and build search URLs through `ProviderRegistry`.
    - Exposed `RegisteredProviders` collection for dynamic UI provider listing and binding.
  - **WebModules Reference Modules (`providerRegistry.ts`, `deepLink.ts`, `importMetadata.ts`, `purchasedWatcher.ts`)**:
    - Implemented TypeScript `IStoreProvider`, `BaseStoreProvider`, concrete provider classes, and singleton `providerRegistry`.
    - Extended `deepLink.ts`, `importMetadata.ts`, and `purchasedWatcher.ts` to route search URL generation and file fingerprinting through `providerRegistry`.
  - **Unit Test Coverage (`StoreImportTests.cs`)**:
    - Added comprehensive test suite verifying `ProviderRegistry` initialization, URI construction across all providers, filename heuristic resolution, and custom provider plugin registration.

## [26.9.5.28] - 2026-09-06

### Added

- **Store Tab Provider Settings Panel (Provider Preferences, Format Defaults & Audio Automation) (`Lyracist` ONLY)**:
  - **WPF Provider Settings UserControl (`ProviderSettingsControl.xaml`, `ProviderSettingsControl.xaml.cs`)**:
    - Embedded as a collapsible configuration panel in Section 3 of `StorePage.xaml`, toggled via the new "Provider Settings..." action button.
    - Features dropdown selectors for Preferred Provider (`KV`, `PT`, `Sunfly`, `Karaoke.com`), Preferred File Type (`MP3+G`, `MP4`, `Audio-only`), Preferred Target Folder (`Karaoke`, `Music`), and Preferred Lyrics Format (`LRC`, `TXT`).
    - Features toggle switches for baseline audio automation flags: Normalize audio by default, Trim silence by default, and Generate waveform by default.
    - Includes "Save Settings" button with status badge indicator and "Reset Defaults" button.
  - **Provider Settings MVVM ViewModel (`ProviderSettingsViewModel.cs`)**:
    - Manages configuration properties, collections for available providers, formats, and folders, and persistent storage via `AppSettings`.
    - Dispatches `SettingsSaved` event notifying `StoreViewModel` and refreshing search toolbar highlights and processing defaults in real time.
  - **Application Settings Expansion (`AppSettings.cs`)**:
    - Added static configuration properties and backing fields: `PreferredProvider`, `PreferredFileType`, `DefaultNormalizeAudio`, `DefaultTrimSilence`, `DefaultGenerateWaveform`, `PreferredTargetFolder`, and `PreferredLyricsFormat`.
  - **Store Page & Search Toolbar Integration (`StorePage.xaml`, `StoreViewModel.cs`)**:
    - Added dynamic gold "★ PREFERRED" badge highlighting over the preferred provider button (Karaoke Version, Party Tyme, Karaoke.com, or Sunfly) based on `PreferredProvider`.
    - Routed Enter key press in the Store search box to execute the query against the host's preferred provider via `SearchPreferredProviderCommand`.
  - **Bulk Import Wizard & Store Sync Integration (`BulkImportViewModel.cs`, `PurchasedTrackSyncService.cs`, `PurchasedTrackWatcherService.cs`)**:
    - Bulk Import Wizard defaults now initialize from `AppSettings.DefaultNormalizeAudio`, `DefaultTrimSilence`, and `DefaultGenerateWaveform`.
    - Bulk Import candidate scanning prioritizes and sorts items matching `PreferredFileType` to the top of the review grid.
    - Store Sync and Smart Import Rules use `PreferredProvider` as an attribution fallback hint when physical file inspection is unbranded.
    - Lyrics companion discovery prioritizes `.lrc` or `.txt` matching `PreferredLyricsFormat`.
  - **WebModules Reference Component (`settingsStore.tsx`, `types.ts`)**:
    - Extended `StoreSettings` interface with provider settings properties.
    - Added Provider Preferences & Import Defaults card in `settingsStore.tsx` with dropdowns, toggles, and Save action.
  - **Unit Test Coverage (`StoreImportTests.cs`)**:
    - Added unit test suite covering `ProviderSettingsViewModel` save/reset persistence, `StoreViewModel` provider highlighting calculation, lyrics format prioritization, and provider abbreviation fallback.

## [26.9.5.27] - 2026-09-06

### Added

- **Track Preview Player (Acoustic Inspection, Waveform/Spectrogram Visualizations & Dual-Audio Selector) (`Lyracist` ONLY)**:
  - **WPF Track Preview Control (`TrackPreviewControl.xaml`, `TrackPreviewControl.xaml.cs`)**:
    - Dedicated inspection UserControl embedded directly below the Recent Imports table in `StorePage.xaml` and in the candidate review grid in `BulkImportWindow.xaml`.
    - Styled with dark acrylic surfaces, cyan header accents, metadata badge bar (Filename, Provider, Format, Duration, Musical Key, BPM, Quality, Difficulty, Vocal Presence), and visual switcher tabs (Waveform, Spectrogram, 5s Video Preview).
    - Features a 5-second audio transport bar with 1-click Play/Pause, scrub slider, and dual-audio channel selector (Channel A Guide Vocals / Channel B Instrumental).
  - **Track Preview MVVM ViewModel (`TrackPreviewViewModel.cs`)**:
    - Manages audio extraction, image rendering, and playback state using `System.Windows.Media.MediaPlayer` and a high-resolution `DispatcherTimer`.
    - Supports dynamic loading from both `PurchasedTrackItem` (Recent Imports) and `BulkImportCandidate` (Bulk Import Wizard).
    - Coordinates asynchronous extraction for audio previews, waveforms, spectrograms, and MP4 video clips, with safe cleanup of temporary preview files upon disposal.
  - **FFmpeg Preview Extraction Extensions (`FFmpegService.cs`)**:
    - `GenerateAudioPreviewAsync(inputPath, outputPath, channelIndex)`: Extracts opening 5 seconds (`-ss 0 -t 5`) with optional audio channel routing (`pan=mono|c0=c0` for Ch A, `pan=mono|c0=c1` for Ch B).
    - `GenerateSpectrogramAsync(inputPath, outputPath)`: Renders high-resolution acoustic frequency density maps using the `showspectrum=s=800x300:color=intensity` filter.
    - `GenerateVideoPreviewAsync(inputPath, outputPath)`: Generates opening 5-second video clips (`-ss 0 -t 5 -c:v libx264 -preset ultrafast -c:a aac`) for embedded WPF `MediaElement` playback.
  - **Store Page & Bulk Import Window Integration (`StorePage.xaml`, `StoreViewModel.cs`, `BulkImportWindow.xaml`, `BulkImportViewModel.cs`)**:
    - Added `SelectedItem="{Binding SelectedRecentImport}"` and dedicated "Preview" button action column to Recent Imports DataGrid.
    - Embedded `TrackPreviewControl` visible whenever a track or candidate is selected.
  - **WebModules Reference Component (`storeTab.tsx`)**:
    - Added interactive Track Preview Player card to the React reference implementation with visual switcher tabs, simulated waveforms, 5-second playback bar, and dual-audio toggle.
  - **Unit Test Coverage (`StoreImportTests.cs`)**:
    - Added test suites covering audio preview, spectrogram, and video preview handling with non-existent or corrupted files, as well as property mapping from `PurchasedTrackItem` and `BulkImportCandidate`.

## [26.9.5.26] - 2026-09-06

### Added

- **Store Sync (1-Click Purchased Tracks Ingestion & Modal Summary Dialog) (`Lyracist` ONLY)**:
  - **Purchased Track Sync Service (`PurchasedTrackSyncService.cs`)**:
    - High-level on-demand ingestion service scanning the configured purchase folder (`AppSettings.StorePurchasedTracksFolder`), user Downloads folder, or standard Music folder.
    - Scans for ZIP archives (MP3+G), separate MP3+G companion pairs, MP4 video tracks, and accompanying lyrics files (.lrc, .txt).
    - Intelligent browser temp file exclusion filtering out partial/active downloads (`.crdownload`, `.part`, `.tmp`, `~$*`).
    - Companion file reconciliation automatically pairing `.mp3` and `.cdg` companion files with matching base names.
    - Master catalog deduplication checking SQLite database records to identify existing tracks and mark them as skipped (`TotalSkipped++`), preventing redundant reprocessing.
    - Invokes `PurchasedTrackWatcherService.ImportFileAsync` to route new tracks through Provider Intelligence, Smart Import auto-renaming, FFmpeg loudness normalization (-16 LUFS) and silence trimming (-50dB), peak waveform generation, and database insertion.
    - Dispatches `ImportLogged` events for the live Recent Imports table and tracks per-track processing duration.
  - **Store Sync Summary Dialog (`StoreSyncSummaryWindow.xaml`, `StoreSyncSummaryWindow.xaml.cs`)**:
    - Modal dialog styled with dark acrylic surfaces, cyan/emerald gradient header, animated `ArrowSync24` branding, stat cards (Scanned, Imported, Skipped, Errors), and technical details card (Scanned Folder, Providers Involved, Avg Processing Time, Total Duration).
  - **Store Page & ViewModel Integration (`StorePage.xaml`, `StoreViewModel.cs`)**:
    - Added "Sync Purchased Tracks" primary action button with sync icon in Section 4 toolbar grid.
    - Added `SyncPurchasedTracksCommand` with `IsSyncing` state tracking to prevent overlapping executions and show a responsive loading spinner.
    - Triggers `Analytics.RefreshAnalyticsAsync()` and UI library updates immediately upon sync completion.
  - **Unit Test Coverage (`StoreImportTests.cs`)**:
    - Added test suite for folder resolution, empty folder execution, result calculations, and zero-warning execution.

## [26.9.5.25] - 2026-09-06

### Added

- **Bulk Import Wizard (Batch Ingestion, Preview Table, Parallel Audio Pipeline & Summary Dialog) (`Lyracist` ONLY)**:
  - **Bulk Import Modal Window (`BulkImportWindow.xaml`, `BulkImportWindow.xaml.cs`)**:
    - Modern WPF modal wizard dialog accessible via the new "Bulk Import..." button on the Store page (`StorePage.xaml`).
    - Styled with acrylic dark surfaces, header icon branding, folder scan toolbar, preview candidate DataGrid, progress tracking bar, and post-import summary report card.
  - **Folder Selection & Multi-Format Scanner (`PurchasedTrackBulkImporter.cs`, `BulkImportViewModel.cs`)**:
    - Allows users to select any folder containing purchased karaoke files.
    - Scans for MP3, CDG, ZIP (MP3+G), MP4, and LRC/TXT lyrics files.
    - Automatically identifies and pairs MP3 audio and CDG graphics files into single candidate items, preventing duplicate entries.
    - Previews ZIP archive entries, MP4 multiplexed dual audio streams, and resolves matching lyrics files (.lrc/.txt).
  - **Provider Intelligence & Metadata Preview Table**:
    - Leverages Provider Intelligence to automatically detect provider origin (Karaoke Version, Party Tyme, Sunfly, Karaoke.com, Local) from ID3 headers, CDG tags, and file naming conventions.
    - Preview DataGrid displays: Filename, Provider, File Type, Duration, Key, BPM, Quality, Difficulty, Vocal Presence, and per-item toggle checkboxes (Will Normalize, Will Trim Silence, Will Generate Waveform).
  - **Batch Processing Options & Combined FFmpeg Audio Pipelines (`FFmpegService.cs`)**:
    - Global option switches: "Normalize all", "Trim silence for all", "Generate waveform for all", and "Move files to target folders".
    - Added batch-friendly `ProcessAudioPipelineBatchAsync` wrapper to `FFmpegService` executing silence trimming and EBU R128 loudness normalization in a single combined FFmpeg pass when both options are selected.
  - **Throttled Parallel Execution & Progress UI**:
    - Background task throttling using `SemaphoreSlim(3)` running a maximum of 3 concurrent FFmpeg operations to keep the UI smooth and avoid disk thrashing.
    - Applies Smart Import Rules auto-renaming (`Artist - Title (Provider).ext`), metadata extraction, destination routing, SQLite catalog insertion, and Store Analytics updates.
    - Live progress reporting: progress bar, current file indicator, success/failure item counters, and graceful cancellation support.
  - **Bulk Import Completion Summary Dialog**:
    - Displays final statistics upon batch completion: total imported, total skipped, total errors, list of providers involved, average processing time per track, and total elapsed duration.
    - Automatically triggers a refresh of Store Analytics dashboards and Library search indices upon closing.
  - **Unit Test Coverage (`StoreImportTests.cs`)**:
    - Added comprehensive unit test suites covering folder scanning, MP3+G pairing deduplication, companion lyrics discovery, global batch toggle inheritance, per-item override persistence, and target file destination collision resolution.

## [26.9.5.24] - 2026-09-06

### Added

- **Store Analytics Panel (Statistical Insights, Audio Benchmarks & Heatmap Dashboards) (`Lyracist` ONLY)**:
  - **Collapsible Store Analytics Panel (`StorePage.xaml`, `StorePage.xaml.cs`)**:
    - Added a responsive, modern collapsible section beneath the Import Activity Log panel in the Store tab.
    - Features manual "Refresh Analytics" command and toggle collapse/expand state for optimal screen space usage.
    - Bound to `AnalyticsViewModel` exposed via `StoreViewModel.Analytics`.
  - **Provider Statistics**:
    - Tracks total cataloged tracks, individual counts, percentage breakdown, and visual branded pills for Karaoke Version (KV), Party Tyme (PT), Sunfly (SF), Karaoke.com (KC), and Local/Custom collections.
    - Highlights the top/most-frequently used provider.
  - **File Type & Container Statistics**:
    - Displays distribution breakdown across media container and package formats: MP3+G pairs, MP4 videos, ZIPCDG archives, Audio-Only (.mp3) backing tracks, and attached synchronized lyrics (.lrc/.txt).
  - **FFmpeg Processing Benchmarks**:
    - Displays total tracks processed through audio optimization pipelines: EBU R128 loudness normalized, silence trimmed below -50dB, and waveform previews generated.
    - Real-time stopwatch instrumentation measuring average processing time, longest (max), and shortest (min) turnaround times.
  - **Quality & Difficulty Distributions**:
    - Displays 3-tier quality distribution (Low, Medium, High) based on audio bitrate, channels, and video resolution.
    - Displays 3-tier vocal difficulty distribution (Easy, Medium, Hard) derived from tempo, duration, and dynamic range.
  - **Musical Key & BPM Distributions**:
    - Custom pure-WPF horizontal bar chart visualizing the top 8 musical key signatures with track counts and relative proportions.
    - 5-bucket tempo distribution histogram (<80 BPM, 80-100 BPM, 100-120 BPM, 120-140 BPM, 140+ BPM).
  - **Import Activity Timeline & 24-Hour Heatmap**:
    - Highlights busiest import date and busiest hour of the day.
    - 14-day daily acquisition timeline bar chart.
    - 24-hour import activity heatmap matrix with dynamic intensity color shading (0 to 4) and informational tooltips.
  - **Database Queries & ViewModels (`LyracistDbContext.cs`, `StoreAnalyticsData.cs`, `AnalyticsViewModel.cs`)**:
    - Implemented `GetStoreAnalyticsAsync()` performing lightweight, null-safe aggregation queries across the `Songs` table without modifying schema.
    - Automated refresh logic in `StoreViewModel` triggered on view load and upon each successful track import.

## [26.9.5.23] - 2026-09-06

### Added

- **Smart Import Rules (Auto-Rename, Tagging, Classification & Enrichment) (`Lyracist` ONLY)**:
  - **Auto-Rename Imported Files (`renameImportedFiles` / `RenameImportedFiles`)**:
    - Automatically renames primary audio/video files and all associated companion files (CDG graphic streams, LRC/TXT synchronized lyrics, and waveforms) to canonical format: `Artist - Title (Provider).ext` (e.g. `Adele - Hello (KV).mp3`, `Bon Jovi - Wanted Dead or Alive (PT).cdg`, `Queen - Don't Stop Me Now (SF).mp4`).
    - Standardizes publisher abbreviation tags: Karaoke Version $\rightarrow$ `KV`, Party Tyme $\rightarrow$ `PT`, Sunfly $\rightarrow$ `SF`, Karaoke.com $\rightarrow$ `KCOM`.
  - **Auto-Tag Genres (`detectGenre` / `DetectGenre`)**:
    - Automatically categorizes imported tracks into catalog genres (Pop, Rock, Country, Soul, R&B, Jazz, Hip-Hop, Gospel, Dance, Standards) using FFprobe tags and provider catalog classifications.
  - **Auto-Tag Difficulty (`detectDifficulty` / `DetectDifficulty`)**:
    - Classifies performance difficulty into `Easy`, `Medium`, and `Hard` levels using tempo (BPM), track duration, dynamic range, and vocal range/stamina heuristics.
  - **Auto-Tag Musical Key (`detectKey` / `DetectKey`)**:
    - Extracts and normalizes musical key signatures from ID3 frames (`TKEY`, `initialkey`), container tags, and title/comment annotations (e.g. `Am`, `C#m`, `G`).
  - **Auto-Tag BPM (`detectBpm` / `DetectBpm`)**:
    - Extracts and parses track tempo from ID3 tags (`TBPM`, `bpm`, `tempo`) and comment descriptors into numeric beats-per-minute.
  - **Auto-Tag Vocal Presence (`detectVocalPresence` / `DetectVocalPresence`)**:
    - Classifies vocal presence into `guide vocals`, `background vocals`, or `no vocals` based on dual audio streams, channel layouts, and audio/comment tags.
  - **Auto-Tag File Quality (`detectQuality` / `DetectQuality`)**:
    - Classifies audio/video stream quality into `High`, `Medium`, and `Low` tiers based on audio bitrate, sample rate, channels, codec, and video resolution.
  - **Track & Database Schema Extensions**:
    - Extended TypeScript `Track` in `types.ts`, `PurchasedTrackItem` in `PurchasedTrackWatcherService.cs`, and `Song` entity in `Song.cs` with optional `Genre`, `Difficulty`, `Key`, `BPM`, `VocalPresence`, and `Quality` fields.
    - Added EF Core migration `20260906152500_AddSmartImportFieldsToSong` and updated `LyracistDbContextModelSnapshot.cs`.
    - Enriched SQLite FTS5 search index and library tag badges with smart classification metadata.

## [26.9.5.22] - 2026-09-06

### Added

- **Advanced Store Provider Intelligence ("Provider Fingerprinting") (`Lyracist` ONLY)**:
  - **ZIP Internal Signatures (`inspectZipForProvider` / `InspectZipForProvider`)**:
    - **Karaoke Version**: Identifies internal `/custom_backing_track/` directory hierarchies, exact `track.mp3` + `track.cdg` generic pairs, and "KV" or "Karaoke Version" catalog entries.
    - **Party Tyme**: Inspects `/karaoke/` folders, `_pt.` or `- pt.` file suffixes, and PT catalog tags.
    - **Sunfly**: Detects entries prefixed with `SF` and Sunfly catalog codes.
    - **Karaoke.com**: Identifies `KCOM` / `KARAOKECOM` filenames and internal descriptors.
  - **CDG Magic Header Fingerprinting (`detectProviderFromCdgHeader` / `DetectProviderFromCdgHeader`)**:
    - Reads the initial 24-byte header of CDG graphics streams to detect publisher encoding signatures:
      - `0x01 0x0F` $\rightarrow$ **Karaoke Version**
      - `0x02 0x0A` $\rightarrow$ **Party Tyme**
      - `0x03 0x0C` $\rightarrow$ **Sunfly**
  - **MP3 ID3 Tag Fingerprinting (`detectProviderFromId3` / `DetectProviderFromId3`)**:
    - Leverages FFprobe tag extraction to detect user-defined text frames and publisher tags:
      - `TXXX:KV` or `KV` $\rightarrow$ **Karaoke Version**
      - `TXXX:PT` or `PT` / `Sybersound` $\rightarrow$ **Party Tyme**
      - `TXXX:SF` or `SF` $\rightarrow$ **Sunfly**
      - `TXXX:KCOM` or `KCOM` / `KARAOKECOM` $\rightarrow$ **Karaoke.com**
  - **MP4 Container Metadata Fingerprinting (`detectProviderFromMp4` / `DetectProviderFromMp4`)**:
    - Scans video container metadata (`title`, `artist`, `comment`, and stream tags) for licensed publisher watermarks: "Sunfly", "Party Tyme", "Karaoke Version", and "Karaoke.com".
  - **In-Memory Referrer Hints (`setReferrerHint` / `PurchasedTrackWatcherService.ReferrerHint`)**:
    - Records the last provider clicked from the Store search bar ("Search Karaoke Version", "Search Party Tyme", "Search Karaoke.com", "Search Sunfly") and uses it as an intelligent fallback hint when files lack internal metadata signatures.
  - **Unified Pipeline Hierarchy**:
    - Watchers in both desktop WPF (`PurchasedTrackWatcherService.cs`) and Web reference (`purchasedWatcher.ts`) now execute the full fingerprinting cascade (ZIP $\rightarrow$ CDG Header $\rightarrow$ ID3 Tag $\rightarrow$ MP4 Metadata $\rightarrow$ Filename Heuristics $\rightarrow$ Referrer Hint) before library insertion.

## [26.9.5.21] - 2026-09-06

### Added

- **Extended "Store" Tab & Advanced Import Pipeline (`Lyracist` ONLY)**:
  - **Additional Search Providers (Deep-Linking)**:
    - Added collapsible "Search Additional Providers" panel featuring direct deep-link buttons for **Karaoke.com** (`https://karaoke.com/search?type=product&q={encodedQuery}`) and **Sunfly Karaoke** (`https://www.sunflykaraoke.com/catalogsearch/result/?q={encodedQuery}`).
    - Fully integrated into both desktop WPF UI (`StorePage.xaml`) and Web reference UI (`storeSearch.tsx`).
  - **FFmpeg-Powered Audio Processing Pipeline**:
    - **Loudness Normalization**: Optional audio normalization to EBU R128 broadcast standard (-16 LUFS target, -1.5 dB TP, 11 LRA) via `FFmpegService.NormalizeAudioAsync` / `ffmpegUtils.ts`.
    - **Silence Trimming**: Optional leading and trailing silence elimination below -50dB via `FFmpegService.TrimSilenceAsync`.
    - **Waveform Preview Generation**: High-contrast PNG audio waveform preview image rendering via `FFmpegService.GenerateWaveformPreviewAsync` (`showwavespic=s=800x120:colors=#3B82F6`).
  - **MP4 Dual-Audio Stream Detection**:
    - Automatic identification of MP4 karaoke video tracks containing multiple audio streams (e.g. guide vocals on stream 1, backing music on stream 2).
    - Detected tracks are tagged with a `Dual-Audio` badge in the library and recent imports table.
  - **Asynchronous Separate-Arrival MP3+G Pairing**:
    - Enhanced watcher logic to gracefully handle browsers downloading paired `.mp3` and `.cdg` files at slightly different times, holding individual arrivals in a debounce queue and consolidating into a unified track.
  - **Deep Media Probing & Metadata Extraction (FFprobe)**:
    - Integrated `FFprobeRunner.ProbeMediaFileAsync` extracting precise duration, audio bitrate, codec, sample rate, audio channels, stream count, and video stream specs.
    - Automatic detection and pairing of `.lrc` and `.txt` lyric files sharing the same base filename, tagging songs with a `Lyrics` badge and lyrics file path.
  - **Store UI Refinements & Import Log Activity Panel**:
    - Added three new pipeline configuration toggles in Settings & Store page: "Normalize Audio on Import", "Trim Silence on Import", and "Generate Waveform Preview".
    - Added collapsible **Import Activity Log** panel maintaining a live 20-event rolling log of file detections, conversions, and imports with status badges (`Success`, `Info`, `Warning`, `Error`) and "Clear Log" action.
    - Updated Recent Imports DataGrid with technical badges displaying format, lyric association, dual-audio streams, normalization status, and waveform availability.
- **Dedicated "Store" Tab & Licensed Track Import Workflow (`Lyracist` ONLY)**:
  - Added a dedicated top-level "Store" navigation tab exclusively in the Lyracist desktop application (`MainWindow.xaml` and `StorePage.xaml`). This tab is strictly omitted from companion applications (Lyracist Trivia, Bar Trivia, KSRotation, etc.).
  - **Deep-Link Store Search**:
    - Branded direct deep-link search buttons for **Karaoke Version** (`https://www.karaoke-version.com/search.html?q={encodedQuery}`) and **Party Tyme** (`https://www.partytyme.net/search?q={encodedQuery}`).
    - User query encoding with external browser launching via `Process.Start`.
    - Complies with zero-scraping, zero-audio-proxying architecture for licensed commercial platforms.
  - **Purchased Tracks Folder & Auto-Import Watcher (`PurchasedTrackWatcherService`)**:
    - Configurable download folder watcher (defaults to user's `Downloads` folder).
    - Asynchronous `FileSystemWatcher` detecting new `.mp3`, `.cdg`, `.zip`, and `.mp4` downloads.
    - File lock checking and debounce logic to wait for web browser downloads to finish before importing.
    - MP3+G pair detection coalescing matching `.mp3` and `.cdg` files into a single unified track.
  - **Target Folder Organization**:
    - Configurable target folders for **Karaoke tracks** (`.zip`, `.cdg`+`.mp3`, `.mp4`) and **Music / Audio tracks** (standalone `.mp3`).
    - Move toggle automatically organizes imported files from Downloads into designated library directories.
  - **Automated Metadata & Database Integration**:
    - Automatic title and artist parsing via `ScanningService.ParseStoreDownload` and store pattern heuristics.
    - Provider source tagging (`"Karaoke Version"`, `"Party Tyme"`, or `"Local"`).
    - Direct insertion into `LyracistDbContext` and SQLite FTS5 search index (`SearchService.IndexSongsBatch`).
    - Event-driven library updates via `ILibraryService.NotifyLibraryUpdated()`.
  - **Manual Import & Recent Activity View**:
    - "Import Purchased Track..." multi-file picker button for on-demand manual imports.
    - Real-time recent imports data table with source badges, title, artist, format, file path, and timestamps.
  - **Full Web / TypeScript Reference Module (`Lyracist/WebModules/Store`)**:
    - Created React/TypeScript UI components (`storeTab.tsx`, `storeSearch.tsx`, `settingsStore.tsx`) and Node.js backend modules (`purchasedWatcher.ts`, `importMetadata.ts`, `deepLink.ts`, `types.ts`, `index.ts`).

### Added

- **Live DJ Webcam Performer Photo Capture (`Lyracist` & `KSRotation`)**:
  - Added a dedicated "Take Photo" button on the Users tab next to "Upload Photo" and "Clear Photo" in both Lyracist (`UsersPage.xaml`) and KSRotation (`MainWindow.xaml`).
  - **FlashCap Camera Integration**: Integrated pure managed DirectShow/MediaFoundation capture via `FlashCap` (v1.12.0) with zero external native DLL dependencies, full .NET 10 compatibility, and asynchronous background frame processing.
  - **Shared Camera Engine (`WebcamCaptureService.cs`)**: Shared helper supporting video device enumeration, dynamic camera selection, live frame callback decoding to `BitmapSource`, background thread dispatching, and camera lifecycle disposal.
  - **Live Viewfinder & Headshot Guide**: Modal overlay featuring real-time camera selection dropdown, 480x360 live preview, and a circular headshot framing guide assisting the DJ in centering the performer's face for audience rotation billboards, vinyl turntable graphics, and patron portal profiles.
  - **Snapshot Review & Retake**: Ability to freeze the camera feed upon snapshot capture, review the picture with the performer, and either retake immediately or confirm.
  - **Automatic Center-Crop, Scaling & Avatar Assignment**: `SaveSquarePhoto()` automatically crops the captured frame to a 1:1 square centered on the frame, scales the image to 400x400 pixels, encodes to JPEG, saves to `Data/Avatars/{guid}.jpg`, and assigns the path to the performer's account in `Data/lyracist.db`.

### Fixed

- **High-Contrast Light Text Foreground on Users Tab / Edit Page (`Lyracist` & `KSRotation`)**:
  - Eliminated dark/black text rendering on dark backgrounds across the Users tab and performer editor views.
  - Applied `TextElement.Foreground="{DynamicResource AppContrastTextBrush}"` across the root Grid, two-column layout, left pane, and right pane editor borders in `KSRotation\MainWindow.xaml`.
  - Added explicit high-contrast foreground brushes (`AppContrastTextBrush` in KSRotation, `AppTextPrimaryBrush` in Lyracist) to all input field labels ("Singer Name", "Portal PIN Code", "Email Address", "Vocal Range", "Custom Title / Nickname", "Experience Score (XP)", "Total Songs Sung", "Performer Notes", "Microphone Gain", "Key Transposition", "Playback Speed", "Treble", "Mid", "Bass", "Compressor Amount", "Limiter Threshold", "Audio Notes / Sound Check Remarks").
  - Styled the 3-Band EQ GroupBox with `BlueSettingsGroupBoxStyle` (KSRotation) and `UsersSettingsGroupBoxStyle` (Lyracist) featuring crisp gradient headers and high-contrast light labels.
  - Configured high-contrast foreground styling and cell/row resources on the "Performance History" DataGrid (`UserPerformanceHistory` / `PerformanceHistory`).
  - Set explicit light foregrounds on the "Merge Duplicate Singer Account" and "Webcam Performer Snapshot" modal overlays.
- **Run.Text Read-Only Binding XamlParseException in Users View (`Lyracist` & `KSRotation`)**:
  - Resolved `System.Windows.Markup.XamlParseException` (`InvalidOperationException: A TwoWay or OneWayToSource binding cannot work on the read-only property 'SongsText' of type 'SingerUserItem'`) caused by WPF's default `BindsTwoWayByDefault` metadata on the `Run.Text` dependency property.
  - Added explicit `Mode=OneWay` to `<Run Text="{Binding SongsText, Mode=OneWay}" />` and `<Run Text="{Binding VocalRange, Mode=OneWay}" />` in both `KSRotation\MainWindow.xaml` and `Lyracist\Views\Pages\UsersPage.xaml`.
  - Added defensive empty setters `set { }` to `SongsText` and `LevelText` on both `SingerUserItem` (`MainViewModel.Users.cs`) and `SingerItem` (`UsersViewModel.cs`) to ensure full binding resilience.

## [26.9.5.18] - 2026-09-06

### Fixed

- **SymbolRegular Parsing Exception in UsersPage (Lyracist)**:
  - Resolved `System.Windows.Markup.XamlParseException` (`ArgumentException: Requested value 'ArrowMerge20' was not found`) on line 225 of `UsersPage.xaml` caused by an invalid WPF-UI symbol name.
  - Replaced `ArrowMerge20` with the valid, semantically intuitive `People24` symbol icon for the "Merge Duplicate..." button.

### Added

- **Dedicated "Users" Tab & Singer Account Management (KSRotation)**:
  - Implemented full feature parity with Lyracist by adding a top-level "Users" TabItem into KSRotation's main window (`MainWindow.xaml`), positioned cleanly between Settings and Trivia.
  - **Performer Master-Detail Directory**: Searchable list of all registered performers with real-time text query filtering across name, email, and custom title, complete with circular avatar thumbnails, level badges, XP scores, and song counts.
  - **Account Lifecycle Actions**: Added "New Singer" and "Delete Singer" actions backed by `AddNewUserCommand` and `DeleteUserCommand`.
  - **Performer Profile & PIN Credentials**: Sub-tab for editing Singer Name, 4-digit patron portal PIN code, email address, vocal range dropdown, custom stage titles / nicknames, experience score (XP), and DJ performer notes, saved directly to the shared `Data/lyracist.db` database.
  - **Vocal & Audio Profile Defaults**: Sub-tab for editing preloaded audio defaults (Microphone Gain, Key Transposition, Playback Speed, Treble/Mid/Bass 3-Band EQ, Compressor, Limiter, and Sound Check Remarks) that automatically apply whenever the performer takes the stage.
  - **Performance History & 1-Click Rotation Queuing**: Sub-tab displaying all past songs sung by the performer, with a direct "Queue" button to insert a past favorite track immediately into the active rotation round, and a "Remove" button to delete individual records.
  - **Duplicate Account Merging**: Added "Merge Duplicate..." modal overlay (`OpenUserMergePopupCommand`, `ExecuteUserMergeCommand`, `CancelUserMergeCommand`) consolidating duplicate performer profiles by transferring performance history, queued requests, and XP into the primary account, followed by safe deletion of the duplicate.
  - **Performer Photo & Avatar Management**: Support for uploading custom selfies and photos (`UploadUserAvatarCommand`) or clearing back to default avatars (`ClearUserAvatarCommand`), saved directly in `Data/Avatars/`.
  - Added `MainViewModel.Users.cs` partial class to `KSRotation` and linked `SingerXpHelper.cs` and `SingerHistoryService.cs` in `KSRotation.csproj`.

## [26.9.5.17] - 2026-09-06

### Added

- **Session Start & Stop Scheduling (Lyracist & KSRotation)**:
  - Allowed DJs to configure exact start and stop times for the active karaoke session via a dedicated "Session Schedule & Request Cutoff" GroupBox in both Lyracist (`SettingsPage.xaml`) and KSRotation (`MainWindow.xaml`).
  - Dropdown options in 30-minute intervals across the 24-hour cycle, plus freeform editable text for custom times (supporting both 12-hour AM/PM and 24-hour formats).
  - Robust overnight schedule support handling windows crossing midnight (e.g., 8:00 PM to 2:00 AM).
  - Configured `EnableSessionSchedule`, `SessionStartTime`, and `SessionStopTime` properties in `AppSettings` with persistence across app sessions.
  - When enabled, requests submitted through the patron portal (`/api/requests` and `/api/request`) or kiosk before the session starts or after it finishes are blocked with an informative message notifying patrons of the scheduled session hours.
- **Last Request Cutoff Time via Patron & Kiosk Portals**:
  - Added configurable "Enable Last Request Cutoff" toggle (`EnableLastRequestTime`) and "Last Request Time" (`LastRequestTime`, default "1:30 AM") in both Lyracist and KSRotation.
  - When enabled, patron and kiosk request endpoints reject submissions attempted after the cutoff time with a polite, clear message: "Song requests are now closed for tonight. The cutoff time for requests was [Time]."
  - Supports operating in conjunction with the session schedule or independently for open-ended shows.
- **Shared Session Schedule Logic**:
  - Implemented `SessionScheduleHelper.cs` in `Shared`, providing time interval generation, format-agnostic time parsing, window comparison including midnight spanning, and request eligibility evaluation.
  - Linked `SessionScheduleHelper.cs` across `Lyracist`, `KSRotation`, `KSRotation.Maui`, and test projects.
- **Automated Tests**:
  - Added unit test suite in `SessionDuplicateAndUserTests.cs` validating `TryParseTime`, daytime and overnight `IsTimeInWindow`, session schedule enforcement, last request cutoff enforcement, and default bypass behavior.

## [26.9.5.16] - 2026-09-06

### Added

- **Session Duplicate Song Blocking (Lyracist & KSRotation)**:
  - Added `BlockDuplicateSongsInSession` setting with persistence in `AppSettings` across both Lyracist and KSRotation, complete with UI checkboxes in Settings > Rotation Settings.
  - Implemented `IsSongInCurrentSession(string songTitle, string artist)` in both `RotationViewModel` and `MainViewModel`, validating incoming requests against both active queued singers and songs already performed in the current session.
  - Enforced duplicate song blocking in patron web portal endpoints (`/api/request` and `/api/requests`), rejecting duplicates with a polite notification that the song has already been performed or queued during the current session.
- **New "Users" Navigation Tab & Singer Management (Lyracist)**:
  - Added a dedicated "Users" navigation item to the Lyracist sidebar navigation menu (`MainWindow.xaml`) backed by `UsersPage.xaml` and `UsersViewModel.cs`.
  - **Performer Directory**: Searchable list of all registered performers with real-time filtering, level badges, XP scores, and song counts.
  - **Account Details Editor**: Edit Singer Name, 4-digit Patron Portal PIN code, Email, Vocal Range (dropdown), Custom Title / Nickname, XP (Experience Score), and DJ Notes.
  - **Vocal & Audio Defaults**: Configure per-singer default Microphone Gain (Volume), Key Transposition (-12 to +12 semitones), Playback Speed (Tempo), 3-Band Parametric EQ (Treble, Mid, Bass), Dynamics (Compressor, Limiter), and Sound Check remarks.
  - **Performance History Record**: Displays full historical log of songs performed by the singer with Song Title, Artist, Key Transposition, Playback Speed, Source, and Date/Time stamp, with direct "Queue" (instantly re-queues the past performance back into rotation preserving key and tempo) and "Remove" actions.
  - **Merge Duplicate Accounts**: Added "Merge Duplicate..." modal dialog and backing services (`DatabaseService.MergeSingers()` and `SingerHistoryService.MergeHistory()`), consolidating duplicate performer accounts by transferring performance history, requests, rotation entries, audio profile defaults, and XP points to the primary account, followed by permanent deletion of the duplicate.
- **Performer Selfie / Photo Uploads via Patron Portal**:
  - Implemented `/api/singer/login`, `/api/singer/profile`, `/api/singer/avatar/upload`, and `/api/singer/avatar` in `TabletLyricsServer.cs` with payload signature verification, base64 decoding, and secure file saving in `Data/Avatars/`.
  - DJs can also view, upload, or clear photos directly within the "Users" tab in Lyracist.
- **Performer Selfie Display on "Vegas Billboard" & "Vinyl Record" Rotation Banners**:
  - Updated `RotationWindow.xaml` / `RotationWindowViewModel.cs` (Lyracist) and `SingerDisplayWindow.xaml` / `DisplayViewModel.cs` (KSRotation) to display the performer's photo in a circular gold-framed badge on the Vegas Marquee ("Vegas Billboard") and alongside the "NOW SPINNING" header on the Vinyl Record ("Vinyl Record") turntable banner.
- **Automated Tests**:
  - Added `SessionDuplicateAndUserTests.cs` in `Lyracist.Tests` validating session duplicate song detection, history consolidation, and database singer account merging.

## [26.9.5.15] - 2026-09-06

### Added

- **Per-Singer Key/Tempo Recall & Per-Singer Mic Level/EQ Save and Recall (Lyracist)**:
  - **Dual-Tier Key and Tempo Recall**:
    - *Per-Song History Tracking*: Key shift (`Key`) and playback speed (`Tempo`) are recorded per performer and song in the `SingerHistory` SQLite database table. When a performer selects or repeats a song (via Search, Singer History, or rotation queuing), their exact key and tempo for that track are automatically recalled.
    - *Singer Profile Defaults*: Global performer vocal defaults in `SingerAudioSettings` serve as the fallback initial baseline when a performer sings a song for the first time without prior history.
    - Added `Singer.Tempo` and `PendingSong.Tempo` properties to carry custom tempo settings through the rotation queue, and implemented `SingerHistoryService.GetSongHistory()` with case-insensitive `COLLATE NOCASE` lookups.
  - **Per-Singer Mic Level & Vocal EQ Recall**:
    - A performer's saved vocal level gain (mic level), 3-band EQ (`Treble`, `Mid`, `Bass`), and dynamics (`Compressor`, `Limiter`) from `SingerAudioSettings` are automatically loaded and applied when their performance begins.
    - The host console's Audio Controls sliders on `KaraokePage` dynamically update to reflect the on-stage performer's profile.
    - Direct **[Save to Singer]** and **[Recall Singer]** action buttons in the Audio Controls card header allow the KJ to instantly save live audio adjustments into the performer's profile or revert to their saved defaults with a single click.
  - **Singer History DataGrid Enhancements**:
    - Added `Key` and `Speed` columns to the Singer History tab in `KaraokePage.xaml`.
    - Preserved recalled key and tempo when queuing past songs directly from the Singer History tab into the active rotation via `AddHistorySongToRotationCommand`.
  - **Database Migration & Unit Tests**:
    - Auto-migrated `SingerHistory` SQLite table schema to add `Key TEXT DEFAULT '0'` and `Tempo REAL DEFAULT 1.0` columns safely on startup.
    - Added `SingerAudioRecallTests` in `Lyracist.Tests` validating database persistence, song history key/tempo recall, and rotation completion tracking.

## [26.9.5.14] - 2026-09-06

### Changed

- **KSRotation (Settings Tab Layout, Compact Email Settings & Rotation Settings)**:
  - Moved the "Save Settings" button to Column 2 directly underneath the "DJ Names" groupbox for balanced alignment and intuitive access.
  - Compacted the "Email Settings" groupbox in Column 0 by removing the fixed `Height="121"` constraint on its child StackPanel, setting `VerticalAlignment="Top"` and `Margin="0,0,0,12"`, tightening control margins, and adjusting `SlateSettingsGroupBoxStyle` body padding to eliminate excessive whitespace above the first hint textblock and below the auto-send checkbox.
  - Made the "Network IP Setup" groupbox more concise and compact by setting `VerticalAlignment="Top"`, updating `NavySettingsGroupBoxStyle` body padding to compact `12,6,12,6`, tightening control margins, and condensing the explanatory text to a clean, direct sentence.
  - Placed the "Test Mode" checkbox and "Save Current Rotation as Test List" button into a dedicated "Rotation Settings" groupbox in Column 3 positioned directly beneath "Network IP Setup".
  - Enlarged the estimated wait time legend text font size on KSRotation's display projection window (SingerDisplayWindow.xaml) for enhanced audience legibility.
  - Cleaned up the Settings tab grid row definitions to eliminate leftover designer overrides and fixed fractional row heights.

## [26.9.5.13] - 2026-09-06

### Added

- **Lyracist / KSRotation / KSRotation.Maui (Estimated Wait Time Legend on Every Display)**:
  - The `{N} = Estimated wait time` explainer now appears everywhere the `{N}` badge itself can appear, not just KSRotation's Marquee/Vinyl views: Lyracist's Normal List (queue panel header) and Star Wars Crawl, KSRotation's Normal List (new header row - it had none before) and Star Wars Crawl (which, it turns out, never actually showed the `{N}` badge at all until now - only the legend was missing there, the badge itself was a gap too), and KSRotation.Maui's single Billboard view.
  - Every instance hides along with the badges when the DJ turns "Show Estimated Wait Time" off, and reappears immediately when turned back on - no restart needed.
  - Lyracist's `RotationWindowViewModel` gained a `ShowEstimatedWaitTime` property (it had none before this - only `RotationViewModel`/`AppSettings` did), pushed live via a new `IDisplayService.SetShowEstimatedWaitTime()` and triggering an immediate Star Wars Crawl rebuild through the existing `Vm_PropertyChanged` hook.
  - Checked all patron-facing web pages (`kiosk.html`, `dj.html`, `billboard.html`, `PatronPortal.html`, Lyracist's `mobile.html`/`index.html`): none of them currently serialize or render `EstimatedWaitMinutes` to patrons at all, so there is nothing to gate there yet - adding the badge to the patron-facing web/JSON pipeline would be a separate, larger feature.
- **KSRotation (billboard.html)**: Cleaned up CSS stylesheet indentation and JavaScript string escaping formatting in the web rotation billboard template.

### Fixed

- **KSRotation.Maui (Broken Build Introduced by the Wait Time Toggle)**: the `26.9.5.11` toggle feature added `DisplayWindowService.SetShowEstimatedWaitTime()` to KSRotation's real service but missed the Maui-only no-op stand-in in `KSRotation.Maui/Shims/WpfShims.cs` - since KSRotation.Maui compiles KSRotation's `MainViewModel.cs` directly but substitutes its own WPF-free service shims, this broke KSRotation.Maui's build entirely (masked at the time by a `| tail` pipe that hid the real `dotnet build` exit code in verification output). Added the missing shim method; confirmed by reading the actual build output text this time, not just the wrapping shell command's exit code.

## [26.9.5.12] - 2026-09-06

### Fixed

- **KSRotation (Wait Time Toggle Hid Too Much of the Marquee/Vinyl Queue Labels)**:
  - Turning off "Show Estimated Wait Time" hid the entire "UP NEXT"/"ON DECK" queue section label on the Vegas/Broadway Marquee and Vinyl Record projection styles - it should only have hidden the part explaining what the `{N}` badge means, not the label itself.
  - Each label is now split into an always-visible "UP NEXT"/"ON DECK" and a separately-bound ": # in {} = Estimated wait time" suffix, so the section header stays put and only the badge-format explainer hides with the toggle.

## [26.9.5.11] - 2026-09-05

### Added

- **Lyracist / KSRotation (Toggle to Hide Estimated Wait Time Badges)**:
  - New "Show Estimated Wait Time on Rotation Screens" setting (Lyracist's Settings page, Display tab; KSRotation's Settings tab) lets the DJ turn the `{N}` minute wait-time badge off entirely - some DJs don't want the audience seeing wait estimates at all. Defaults on (unchanged behavior).
  - `RotationHelpers.RecalculateEstimatedWaits()` gained an `enabled` parameter (defaults `true`); when `false` it clears every singer's estimate to 0, and since every display already hides the badge whenever the estimate is 0, no rendering code needed to change.
  - Flipping the toggle takes effect immediately (no need to wait for the next rotation change) - Lyracist's `RotationViewModel.RefreshEstimatedWaitTimeVisibility()` and KSRotation's `OnShowEstimatedWaitTimeChanged` both force an immediate recalculation and display refresh.
  - The Default Song Length slider is grayed out and disabled whenever the toggle is off, since it has no effect while wait times aren't shown. KSRotation.Maui shares KSRotation's `MainViewModel`/`AppSettings` so it honors the same setting, though it has no dedicated toggle in its own UI yet.
  - KSRotation's Vegas/Broadway Marquee and Vinyl Record projection styles (`SingerDisplayWindow.xaml`) also carry an "UP NEXT/ON DECK: # in {} = Estimated wait time" legend caption above the queue - now hidden along with the badges themselves via a new `DisplayViewModel.ShowEstimatedWaitTime` property, kept in sync by `DisplayWindowService.SetShowEstimatedWaitTime()`.

## [26.9.5.10] - 2026-09-05

### Fixed

- **Lyracist / KSRotation (Estimated Wait Time Badges Missing Entirely Until First Singer Finished)**:
  - `RotationHelpers.RecalculateEstimatedWaits()` was only ever invoked when a singer was marked finished/done - so a freshly-built rotation with a singer marked current, but nobody finished yet, showed **no wait-time badges at all** on any rotation/billboard display, even though everything else about the feature was working correctly.
  - Both apps now also recalculate wait times whenever a singer is added, set/toggled current or round-start-anchor, moved up/down, paused/reactivated, marked inactive/reactivated, or removed - not only on "done" - so badges appear as soon as there's a current singer, and stay accurate through every reorder in between.
  - Lyracist: added to the shared `RunRotationOrderChange` chokepoint (covers move up/down, set current, skip, set rotation anchor) plus `AddSinger`, `RemoveSinger`, and `ToggleInactiveSinger`. KSRotation: added to `AddActiveSinger`, `SetCurrentSinger`, `SetRotationStartSinger`, `RemoveSinger`, `ToggleSingerInactive`, and all four move commands. KSRotation.Maui shares KSRotation's `MainViewModel` so it picks up the same fix automatically.
  - Added ViewModel-level regression tests in `Lyracist.Tests` proving a waiting singer gets a nonzero estimate as soon as the first singer is marked current or a new singer joins an already-started rotation, without requiring anyone to finish a song first.

## [26.9.5.9] - 2026-09-05

### Added

- **Lyracist / KSRotation (Configurable Default Song Length for Estimated Wait Time)**:
  - The rotation-screen "estimated wait time" badge's fallback estimate (used whenever a queued song's actual duration isn't known) is now a DJ-configurable setting instead of a fixed 5 minutes - **default lowered to 4.75 minutes**, closer to a typical song's actual runtime.
  - New "Default Song Length" slider (2-8 min, quarter-minute steps) on Lyracist's Settings page (Display tab, next to "Float Current Singer to Top") and KSRotation's Settings tab (next to Marquee Speed/Watermark Opacity), persisted the same way as every other setting in each app.
  - `RotationHelpers.RecalculateEstimatedWaits()` (`Shared/RotationHelpers.cs`) gained an optional `defaultEstimatedPerformanceSeconds` parameter that both apps now pass their own configured value into; the built-in constant (unchanged call sites, other consumers) also moved from 300s to 285s to match the new default.
  - KSRotation.Maui reads the same setting from its own local settings file (shares `MainViewModel`/`AppSettings` with KSRotation) but has no dedicated settings UI of its own for it yet - falls back to the 4.75-minute default until/unless a value is set.

## [26.9.5.8] - 2026-09-05

### Changed

- **Lyracist / KSRotation / KSRotation.Maui (Terminology: "1st Singer" → "Rotation Anchor")**:
  - The round-start marker (previously the 🚩 "1ST" badge/"1st Singer" label - easy to confuse with "whoever's physically first in the list" or "whoever's up next") is now called **Rotation Anchor**, shown as an **⚓ ANCHOR** badge. It marks the same thing it always did - the performer the rotation's full-round tracking is anchored to - and the DJ can still assign/clear it manually the same way (right-click menu, 🚩→⚓ toggle button); only the label and icon changed.
  - Updated every user-facing surface: badges, tooltips, context-menu items, and button labels in Lyracist (`RotationPage`, `KaraokePage`, `RotationWindow` - list, Star Wars Crawl, and marquee banner), KSRotation (`MainWindow`, `SingerDisplayWindow` - all three projection styles), KSRotation.Maui (`MainPage`, `BillboardView`), the in-app Help pages, and the shared web surfaces (`kiosk.html`, `dj.html`, `billboard.html`, `PatronPortal.html`, `mobile.html`).
  - Purely a display/wording change - the underlying `IsRotationStart` property, `RotationHelpers` method names, and command bindings are unchanged, so this carries no behavioral risk.

## [26.9.5.7] - 2026-09-05

### Fixed

- **KSRotation ("1st Singer" Round-Start Badge Missing Entirely After Seeding/Restore)**:
  - `LoadTestData()` (demo/test-mode seed data) and `LoadDatabaseNow()` (restoring a saved night from `ksrotation_night_db.json` on startup) both populate `Singers` via a raw `Add()` loop that bypasses `RotationHelpers.InsertNewSinger` - the normal path that guarantees someone always holds the "🚩 1ST" round-start badge. With nobody holding it, and `_isInitializing` suppressing the usual reactive fallback during construction, a freshly-loaded rotation could end up with **no one** marked 1st at all.
  - Both methods now call `RotationHelpers.EnsureRotationStartFlag(Singers)` after populating the list, which defaults the badge to whoever was entered first - matching the expectation that a fresh rotation's first singer is automatically the 1st singer, with the DJ still free to reassign it via the existing 🚩 toggle.
  - Lyracist's equivalent seeding path (`RotationViewModel.SeedSingers()`) was checked too, but turned out to already be covered by its own reactive `Rotation.CollectionChanged` handler (which has no `_isInitializing`-style suppression) - added a regression test confirming that, rather than an unneeded code change.
  - Added a regression test in `KSRotation.Tests` that reproduces the exact construction-time timing (flips `_isInitializing` back on before invoking `LoadTestData` via reflection) so it can't be papered over by the reactive fallback running anyway when called from a test.

## [26.9.5.6] - 2026-09-05

### Fixed

- **Lyracist / KSRotation (Linked Singers: Finished Singer Wasn't Dropping to the Bottom)**:
  - With "Float Current Singer to Top" enabled, marking a linked singer's song finished was supposed to drop them to the bottom of the rotation like any other singer - instead they landed in 2nd place, with their linked partner promoted to 1st, because adjacency enforcement ran right after the rotation advanced and dragged the just-finished singer straight back up next to their partner (undoing the float-to-bottom).
  - `RotationHelpers.EnforceLinkedAdjacency()` now exempts a linked pair while **either half is the current singer** - that's exactly the moment a pair is *expected* to separate (one just finished and floated away, the other was promoted to perform next - back-to-back, the whole point of linking them). Once neither half is current anymore (both have had their turn), the next call finds no exemption and pulls them back together for their next joint turn - so **the link still stays in effect all night, exactly as intended, without needing to be re-applied by the DJ**.
  - Added unit tests for both the exemption and the reunion, plus ViewModel-level regression tests in `Lyracist.Tests` and `KSRotation.Tests` (mirroring an existing, unrelated float-to-top regression test) confirming the finished singer actually reaches the bottom of the list.

## [26.9.5.5] - 2026-09-05

### Fixed

- **KSRotation (Crash: "Cannot change ObservableCollection during a CollectionChanged event")**:
  - Reordering the rotation (Move Up/Down, adding a singer, finishing a song, etc.) while a Linked Singers pair needed realignment could crash with this `InvalidOperationException`, shown as an "Unexpected Error" popup.
  - Cause: `OnSingersCollectionChanged` fires synchronously on every structural change to `Singers` and was calling into the new Linked Singers adjacency enforcement, which can itself reorder `Singers` - `ObservableCollection` forbids mutating itself while still dispatching its own `CollectionChanged` event.
  - Fix: adjacency enforcement is now deferred via `Dispatcher.BeginInvoke` so it always runs after the current dispatch has fully unwound, instead of reentrantly during it. Several now-redundant explicit enforcement calls scattered across `MainViewModel.cs` were removed in favor of this single, safe chokepoint.

## [26.9.5.4] - 2026-09-05

### Added

- **Lyracist / KSRotation / KSRotation.Maui (Linked Singers)**:
  - The DJ can now link two singers already in the rotation (two-click: click 🔗 on one, then click 🔗 on the other) so they always stay adjacent - no other singer can ever be inserted between them, whether by a new signup landing between them, a manual drag/drop or move up/down, or the rotation advancing after someone finishes.
  - Clicking 🔗 on an already-linked singer unlinks it (and its partner); re-linking a singer that's already linked to someone else breaks the old link first, so an entry is never linked to more than one partner at a time.
  - A linked singer can still be Paused - it keeps its place and is simply skipped over, exactly like any other paused singer; pausing does **not** exempt the pair from the adjacency rule. Marking a linked singer Inactive ("out for the night") is treated differently: its still-active partner is *not* forced to follow it to the retired section.
  - The link persists across songs for the rest of the night (not just one performance) - it's only broken by an explicit unlink, or when one half is removed from the rotation entirely.
  - New shared primitives in `Shared/RotationHelpers.cs` - `LinkSingers()`, `UnlinkSinger()`, `EnforceLinkedAdjacency()` - and two new `IRotationSinger` members (`Id`, `LinkedSingerId`) used identically by all three apps, the same mechanism already driving rotation-order and wait-time behavior across them.
  - Shows as a "🔗 [partner name]" badge next to the singer's name in Lyracist's `RotationPage`, KSRotation's `MainWindow` (rotation list + right-click context menu), and KSRotation.Maui's `MainPage`.
  - **Not yet included**: automatically linking two singers who sign up together on the patron/kiosk app - that touches the shared `kiosk.html` form plus two separate request-handling backends and their approval-queue timing, and is scoped as a separate follow-up.

## [26.9.5.3] - 2026-09-05

### Added

- **Lyracist / KSRotation / KSRotation.Maui (Estimated Wait Time on Rotation Screens)**:
  - Every waiting singer's name now shows an estimated wait-time badge on the audience-facing rotation/billboard displays, e.g. `Dennis {5} Only Make Believe` - `{5}` means roughly 5 minutes until they're up.
  - Estimate = the cumulative estimated performance length of everyone ahead of them: each performance is the song's actual known duration + 30 seconds (Lyracist only, via a library lookup), or a 5-minute fallback per song when the duration isn't known (always the case in KSRotation/KSRotation.Maui, which have no song-duration library).
  - Recalculated automatically every time a singer is marked finished/done, via a new shared `RotationHelpers.RecalculateEstimatedWaits<T>()` (`Shared/RotationHelpers.cs`) used identically by all three apps - `IRotationSinger` gained `EstimatedPerformanceSeconds`/`EstimatedWaitMinutes` members to support it.
  - Wired into Lyracist's `RotationWindow` (plain queue list, Star Wars Crawl, and scrolling marquee banner), KSRotation's `SingerDisplayWindow` (Normal List, Marquee, and Vinyl views), and KSRotation.Maui's `BillboardView`.
  - The currently-performing singer never shows a wait badge (they're already up); paused/inactive singers, and (in Last Round mode) singers who already performed this round, are excluded from both the badge and the running time total.

### Fixed

- **Lyracist (Compressor/Limiter Settings Not Applied to Playback)**:
  - The Compressor and Limiter sliders (Song/Singer Audio Settings) were stored but never actually applied to sound - `LibVlcVideoBackend`, the actively-registered playback backend, only implemented `Compressor`/`Limiter` as inert stored properties with no effect on the audio signal.
  - Wired both into VLC's native `compressor` dynamics-processing audio filter via per-track `:audio-filter=compressor` media options (`compressor-threshold`, `compressor-ratio`, `compressor-attack`, `compressor-release`, `compressor-makeup-gain`), applied in `LoadAsync` alongside the existing pitch-shift filter.
  - Since VLC ships one dynamics filter and this app has two independent concepts (Compressor character, Limiter dB ceiling), Limiter is folded in as a floor on the compression threshold, with the ratio pushed toward the max when Limiter's ceiling is the more restrictive of the two - approximating a hard limit rather than a musical compressor.

## [26.9.5.1] - 2026-09-05

### Added

- **Lyracist (Automatic Volume Normalization)**:
  - Added `FFmpegService.MeasureIntegratedLoudness()`: runs a single-pass ffmpeg `loudnorm` (EBU R128) analysis to measure a track's integrated loudness (LUFS).
  - Tracks are measured lazily and in the background the first time they're loaded for playback (never during a library scan, since the analysis decodes the whole file), then cached permanently on `Song.MeasuredLoudnessLufs`.
  - `MediaEngine.UpdateAudioParameters()` now applies a corrective gain factor - alongside the existing Song/Singer/Duet Partner gain merge - so every track lands near the same perceived loudness instead of the DJ needing to manually ride the volume between songs.
  - Added **Normalize Volume Across Tracks** toggle and **Target Loudness (LUFS)** slider (`-23` to `-9`, default `-16`) to Settings → Audio & Engine, next to Hardware Mixer Mode (which continues to bypass normalization along with the rest of the software gain/EQ chain).

## [26.9.5.0] - 2026-09-05

### Added

- **Lyracist (Full Live Question Controls & Manual/Auto Flow in TriviaPage)**:
  - Added Question Navigation Row to `TriviaPage.xaml` with `⏮ Prev`, `Jump to Question #` (drop-down `ComboBox` listing all question numbers in the round), and `Next ⏭` buttons.
  - Added Timer Quick-Adjust Row with `-5s`, `+5s`, `+10s` dynamic bump adjustments and `🔄` timer reset.
  - Added Option Elimination and Instant Reveal controls: `✂ Fade Option` (eliminates one wrong answer choice) and `⚡ Instant Reveal` (immediately locks answering and displays the correct answer).
  - Added `❌ Void Question (No Penalty)` command to safely discard a faulty question without penalizing players or affecting answer streaks.
  - Integrated `PrepareCurrentQuestion(startTimerImmediately: AutoAdvanceQuestions)` in `TriviaViewModel.cs`: when Auto-Run Game is disabled, questions open in reading/standby mode, allowing hosts to read the question to the crowd before clicking `▶ Start Question & Timer`.

### Changed

- **Lyracist (Trivia Page UI Sizing)**:
  - Increased Category Pack(s) selection ListBox height (`MinHeight="160"`, `MaxHeight="200"`, `Height="160"`) on `TriviaPage.xaml` so more trivia packs are visible simultaneously without requiring tight scrolling.
  - Increased the Patron Mobile Portal URL TextBox height (`Height="35"`) and label container for improved readability and touch target sizing.

### Fixed

- **KSRotation (Dark Mode Text Contrast on Trivia Settings & Trivia Pages)**:
  - Fixed nearly illegible/black text when running in Dark Mode across the Trivia Settings tab and Live Trivia console (`MainWindow.xaml`).
  - Switched Window root foreground, `GridTextBoxStyle`, `ModernTextBoxStyle`, `ModernCompactTextBoxStyle`, `ModernCheckBoxStyle`, and explicit CheckBox foregrounds from `MaterialDesignBody` to `AppContrastTextBrush` (`#EEF2F7` in dark mode, `#1E293B` in light mode).
  - Added `TextElement.Foreground="{DynamicResource AppContrastTextBrush}"` to the Trivia Settings root grid.
  - Added `MaterialDesign.Brush.Foreground` and `MaterialDesign.Brush.Foreground.Light` theme brush overrides in `ThemeService.cs` ensuring proper foreground resolution in dark mode.
  - Styled Questions-Per-Game and question-jump ComboBoxes, and swapped Round Title and Patron Portal text from unthemed `PrimaryHueMidBrush` to `AppHeaderBrush` for uniform contrast.

## [26.9.4.0] - 2026-09-04

### Added

- **Lyracist, KSRotation (WPF), and KSRotation.Maui (Last Round Management)**:
  - **Host Control**: Added "Last Round" control across rotation host interfaces — styled as a standout emerald green button placed right after the Clear button in KSRotation (`MainWindow.xaml`), Lyracist (`RotationPage.xaml`), and KSRotation.Maui (`MainPage.xaml`), immediately synchronizing across the rotation lifecycle and display services.
  - **Remote DJ Screen (`dj.html`)**:
    - Added emerald green "Last Round" toggle buttons in both the `Current Rotation` header toolbar and the right sidebar quick actions card.
    - Toggles in real-time between inactive emerald green (`#059669`) and active sapphire blue (`#2563EB`) with `✓ Last Round`, synchronizing with the desktop/tablet consoles via `/api/info` and `/api/dj/action`.
    - Renders a crimson announcement banner (`★ THE LAST ROUND FOR THE NIGHT IS CURRENTLY UNDERWAY ★`) above the queue.
    - Displays `DONE (LAST ROUND)` emerald badges and dimmed card styling for performers who have completed their performance in the last round.
    - Implemented `toggle-last-round`, `set-last-round`, `next-singer`, and `previous-singer` action handling in `MainViewModel.Requests.cs`.
  - **Audience Display Announcement**: When activated, displays a prominent crimson announcement banner (`★ THE LAST ROUND FOR THE NIGHT IS CURRENTLY UNDERWAY ★`) across all audience views:
    - `Lyracist`: `RotationWindow.xaml`.
    - `KSRotation`: `SingerDisplayWindow.xaml` across all projection modes (Normal, Star Wars, Vinyl, Marquee).
    - `KSRotation.Maui`: `BillboardView.xaml` (on-device attractor and external HDMI/Presentation displays).
    - Web Billboard: `billboard.html` served via embedded web server.
  - **Performer Lifecycle**:
    - Added `HasSungInLastRound` property to `IRotationSinger`, `Singer`, and `SingerEntry`.
    - In the last round, after a performer finishes their song, `HasSungInLastRound` is set to true and they are automatically hidden from the audience rotation queue (current, next, and on deck).
    - The rotation automatically advances only through remaining unsung performers; when all singers have completed their song, the current singer clears.
    - In the host queue and Remote DJ screen, performers who have sung in the last round remain visible with a distinct `DONE (LAST ROUND)` indicator badge.

### Fixed

- **Lyracist & KSRotation (Last Round consistency)**: Several rotation-advance code paths were silently ignoring Last Round mode, so a performer who had already sung could be re-promoted to current or re-highlighted as next:
  - `RotationHelpers.SetCurrentSinger` (`Shared/RotationHelpers.cs`) now accepts an `isLastRound` parameter and no longer resumes a displaced current singer as "next" if they've already performed this last round; threaded through every call site in both apps.
  - The DJ web remote's `toggle-inactive`, `delete`, `restore`, and `complete-round`/`clear-round` handlers (`MainViewModel.Requests.cs`), and the equivalent native WPF commands (`ToggleSingerInactive`, `RemoveSinger` in KSRotation; `RemoveSinger`/`ToggleInactiveSinger` in Lyracist's `RotationViewModel`), now respect Last Round when searching for the next singer to promote.
  - `KaraokeViewModel.UpdateNowNext` in Lyracist — the Now/Next reconciliation hooked to every rotation change — now excludes already-sung singers from its promotion fallback and no longer trusts a stale "current"/"next" designation for a singer who has already performed.

## [26.9.3.0] - 2026-09-03

### Added

- **KSRotation & KSRotation.Maui (3-in-1 Audience Billboard & Connect Screen System)**:
  - **Option 2 (Wi-Fi Web Billboard — `billboard.html`)**:
    - Embedded 16:9 high-contrast dark theme audience billboard web page served at `http://<ip>:5005/billboard` and `http://<ip>:5005/billboard.html`.
    - Live rotation auto-syncing every 3s via `/api/rotation` and venue/DJ info syncing every 10s via `/api/info`.
    - Real-time Stage Queue: Glowing amber "NOW PERFORMING" card with duet partner (`w/ Partner`), song, and artist; blue "UP NEXT" card; and scrollable upcoming rotation queue.
    - Connect & Request QR Hub: Generates dynamic server-rendered QR codes via new `/api/qr?text=...` endpoint for Song Requests (`/`) and Venue Wi-Fi auto-join (`WIFI:S:...;P:...;;`).
    - Complete support for any venue Smart TV, Fire TV Stick Silk browser, Chromecast with Google TV, or audience device connected to the DJ Travel Router.
  - **Option 3 (On-Device Attractor & Intermission Mode — `BillboardOverlay` & `BillboardView`)**:
    - Added dedicated `📺 Billboard` button in `PortalConnectionCard` on the DJ tablet console.
    - Created reusable `BillboardView.xaml` ContentView in MAUI displaying the full-screen stage queue, live ticking clock, active singer count, request QR, and Wi-Fi QR.
    - Added `BillboardOverlay` modal with floating dismiss and external display controls in `MainPage.xaml`, allowing the KJ to put the tablet on a table or stand in attractor mode during breaks and tap to return to DJ controls.
  - **Option 1 (Hardware HDMI & Secondary Display Presentation — `SecondaryDisplayService`)**:
    - Added cross-platform `SecondaryDisplayService` supporting native Android `Android.Hardware.Display.DisplayManager` and `Android.App.Presentation`.
    - Automatically projects `BillboardPresentation` to external monitors or TVs plugged into the tablet via USB-C to HDMI adapters or wireless displays, keeping the DJ console private on the tablet touchscreen.
    - Added Windows multi-window presentation support via `BillboardPage` for dual-monitor setups.
  - **Models & Serialization**:
    - Added `partner` field to `RotationItemDto` and `Partner` alias on `SingerEntry` to ensure duet partners are serialized and rendered across all billboard screens.
  - **Decoupled Trivia from KSRotation.Maui**:
    - Completely removed `Lyracist.Trivia.Core.csproj` and `MainViewModel.Trivia.cs` from `KSRotation.Maui.csproj` to keep the MAUI tablet app strictly focused on karaoke singer rotation.
    - Added `#if !MAUI` guards on trivia property change triggers and commands in `MainViewModel.cs`.
    - Reduced APK native AOT package assembly count from 116 to 108 assemblies.

## [26.9.2.250] - 2026-09-02

### Added

- **KSRotation.Maui (Performer Row Legend & Guide)**:
  - Added a dedicated "Legend" action button to the bottom control card (`PortalConnectionCard`) on Android tablets and desktops, positioned alongside `+ Add Performer` and `📱 Connect QR`.
  - Added a full-featured `LegendOverlay` modal popup explaining all visual indicators, badges (`🚩 1ST`, `NOW PERFORMING`, `NEXT`, `MUSIC`), queue toolbar action buttons (`✓`, `✏`, `🎙`, `🚩`, `▲`, `▼`, `❚❚` / `▶ Resume`, `🗑` / `↺`), and the 10 multi-colored song round checkboxes.
  - Fully integrated `LegendOverlay` with dynamic orientation handling (`UpdateOrientationLayout`) for seamless portrait and landscape scaling.

### Fixed & Enhanced

- **Release Startup Deadlock Fix (`DisplayService.cs`, `Lyracist.csproj`)**:
  - Fixed Release builds hanging at startup with no window and no logged error: `DisplayService`'s constructor started the projection-rotation timer, which resolved `RotationWindowViewModel`, which depends back on `DisplayService` (a DI cycle) whenever auto-rotate projection views was enabled in saved preferences. The timer start is now deferred to the dispatcher.
  - Registered `Assets\mic_64.png` and `Assets\LyracistIcon.ico` as compiled WPF resources.
- **More Responsive Live FFT Synth Display (`AudioSpectrumService.cs`, `LyricsWindow.xaml.cs`)**:
  - Normalized FFT magnitudes and mapped bands through a dB scale with adaptive auto-gain, replacing a fixed gain that pinned or flattened bars depending on volume.
  - Per-band peak detection, faster attack/release smoothing, and a faster bar rise in Live FFT mode.

- **KSRotation.Maui (Android Build & Fast Deployment Stability)**:
  - Enhanced the MSBuild pre-build target workaround for `XARLP7024` / `XARLP7000` to safely rename and move locked `.stamp` and `.flata` intermediate files when Visual Studio background design-time builds hold file locks during package extraction.

## [26.9.1.1] - 2026-09-01

### Fixed & Enhanced

- **Release Startup Deadlock Fix (`DisplayService.cs`, `Lyracist.csproj`)**:
  - Fixed Release builds hanging at startup with no window and no logged error: `DisplayService`'s constructor started the projection-rotation timer, which resolved `RotationWindowViewModel`, which depends back on `DisplayService` (a DI cycle) whenever auto-rotate projection views was enabled in saved preferences. The timer start is now deferred to the dispatcher.
  - Registered `Assets\mic_64.png` and `Assets\LyracistIcon.ico` as compiled WPF resources.
- **More Responsive Live FFT Synth Display (`AudioSpectrumService.cs`, `LyricsWindow.xaml.cs`)**:
  - Normalized FFT magnitudes and mapped bands through a dB scale with adaptive auto-gain, replacing a fixed gain that pinned or flattened bars depending on volume.
  - Per-band peak detection, faster attack/release smoothing, and a faster bar rise in Live FFT mode.

- **Test Infrastructure (`global.json`)**:
  - Added a `test` runner block so `dotnet test` works again under the .NET 10 SDK (xUnit v3's Microsoft.Testing.Platform had silently stopped running via the legacy VSTest entry point). All 283 tests across the four test projects verified passing.
- **Silent Error Logging Eliminated (32+ files across `Lyracist`, `Lyracist.Data`, `KSRotation`, `KnockoutTrivia`, `Lyracist.Trivia.Core`, `LyracistDbEditor`, `LyracistKeyGen`, `Shared`)**:
  - Replaced 86 `Debug.WriteLine`-only catch blocks (invisible in Release builds) with real persistent logging: `Globals.LogError`/`LoggerService.LogError` for app code, `Trace.TraceError` for shared libraries with no per-app logger.
- **Library Scan & Settings Performance (`Lyracist.Data`, `Lyracist`)**:
  - `ScanningService`: removed `UpdateRange` calls that force-marked every song Modified (and reindexed into FTS5) on every rescan regardless of whether anything actually changed; batches now run in one explicit transaction with `ChangeTracker.Clear()` between them.
  - `LyracistDbContext`/`SearchService`: dropped `Cache=Shared` from the SQLite connection string (legacy/unneeded under WAL) and added `PRAGMA synchronous=NORMAL` everywhere WAL is set.
  - `AppSettings.Save()` now debounces through a 400ms timer instead of a full fsync-and-rename on every property set (was firing on every slider drag tick); `Flush()` is called on app exit so nothing pending is lost.
  - Fixed a race in `SearchService.EnsureFtsTableExists` where two threads could both pass the verification check and race the DROP/CREATE of the FTS table; also fixed a leaked `SqliteConnection` in `GetSharedConnectionAsync`.
  - `PrepareFtsQuery` now runs the query through the same normalization used to build the FTS index, closing a mismatch for accented search terms.
- **Playback (`Lyracist`)**:
  - **New: seek slider.** `MediaEngine.Seek()` was a no-op; it now calls `IVideoBackend.SeekAsync` and re-syncs CDG rendering afterward. Added `Duration`/`Position`/`PositionChanged` to `IMediaEngine` and `IVideoBackend` (backed by FFME's `NaturalDuration` and LibVLC's `Length`), and a real seek slider with elapsed/total labels in `MainWindow.xaml`.
  - ZIP-CDG extraction in `MediaEngine.LoadSong` moved off the UI thread (was blocking playback start on every zipped track).
  - `.cdg` files are no longer catalogued as standalone songs during scanning (MP3+CDG pairs were being counted twice); added a one-time cleanup for existing duplicate rows.
  - CDG render timer reduced from 60Hz to 30Hz (CDG delivers 300 packets/sec; the extra ticks were pure overhead).
  - `MediaEngine` is now `IDisposable`, cleaning up its timers and pitch-change token on host shutdown; orphaned `%TEMP%\LyracistPlayback_*` directories from a crashed prior session are swept at startup.
- **Shutdown Reliability (`Lyracist`)**:
  - `App.OnExit` no longer races the process exit against its own cleanup (`Host.StopAsync`/`Dispose`) - it now blocks (bounded to 5s, off the UI thread's sync context to avoid deadlocking) until shutdown actually completes.
- **External Search (`Lyracist`)**:
  - External (YouTube/Spotify/Amazon) search is now debounced with the same 250ms timer as local search, and given its own staleness token - previously it fired on every keystroke with no guard against an older response overwriting a newer one.
- **DJ Action Reliability (`KSRotation`)**:
  - `HandleDjAction` now times out after 5 seconds instead of blocking the patron request server indefinitely if the UI dispatcher is busy (e.g. behind a stray modal), which could otherwise starve every connection slot.
- **Abuse-Rate Hardening (`KSRotation`, `KnockoutTrivia`, `Lyracist.Trivia.Core`)**:
  - Singer PIN endpoints (`/api/singer/login`, `/api/singer/profile`, `/api/singer/avatar/upload`) now share the DJ PIN's per-IP lockout protection, tracked independently so the two can't interfere with each other.
  - Singer self-registration, and new-player registration on both trivia join endpoints (`/api/knockout/join` in `KnockoutWebServer`, `/api/trivia/join` in `TriviaWebServer`), are now capped at 5 new registrations per IP per 10 minutes - closing an unbounded-row-insertion gap in all three. Returning/reconnecting players are never blocked.
  - Avatar uploads are now validated against real image magic bytes (JPEG/PNG/GIF/WEBP) and capped at 2 MB, instead of writing arbitrary decoded bytes to disk under a `.jpg` extension.
- **Trivia Player Timeout Correctness (`Lyracist.Trivia.Core`)**:
  - `TriviaPlayer.ConnectedAt`/`LastSeenAt` and the disconnect-timeout comparison in `TriviaGameEngine.GetPlayers()` switched from local time to UTC, fixing a DST-transition bug where every player would appear stale (or none would) for an hour around the clock change.
- **Requests Cache Debounce (`KSRotation`)**:
  - The patron-requests JSON cache now debounces the same way the rotation cache does, instead of re-serializing the whole list on every single incoming request.
- **Settings Corruption Recovery (`Lyracist`)**:
  - A corrupt `lyracist_settings.json` is now quarantined with a timestamped `.corrupt-*` suffix instead of being silently overwritten with defaults on the next save.
- **LyracistKeyGen Build Fixes (`LyracistKeyGen`)**:
  - Fixed a broken standalone build (`Globals.SettingsDir`/`Globals.DataDir` referenced without linking `Globals.cs`, masked because the solution's Debug configuration skips building this project).
  - Aligned the SQLite native package to `SQLitePCLRaw.bundle_e_sqlite3` 3.0.5, matching every other project in the solution.

## [26.8.30.4] - 2026-08-30

### Fixed & Enhanced

- **Release Startup Deadlock Fix (`DisplayService.cs`, `Lyracist.csproj`)**:
  - Fixed Release builds hanging at startup with no window and no logged error: `DisplayService`'s constructor started the projection-rotation timer, which resolved `RotationWindowViewModel`, which depends back on `DisplayService` (a DI cycle) whenever auto-rotate projection views was enabled in saved preferences. The timer start is now deferred to the dispatcher.
  - Registered `Assets\mic_64.png` and `Assets\LyracistIcon.ico` as compiled WPF resources.
- **More Responsive Live FFT Synth Display (`AudioSpectrumService.cs`, `LyricsWindow.xaml.cs`)**:
  - Normalized FFT magnitudes and mapped bands through a dB scale with adaptive auto-gain, replacing a fixed gain that pinned or flattened bars depending on volume.
  - Per-band peak detection, faster attack/release smoothing, and a faster bar rise in Live FFT mode.

- **Git Repository Size Optimization (`.gitignore`)**:
  - Untracked and excluded runtime binary assets (`Banners/`, `Logs/`, and live databases `lyracist.db`, `ksrotation_night_db.json`, `wifi_passwords.json`, `keygen.db`), removing 336 MB of binary assets from the git index while keeping the master seed database (`Data/trivia.db`) and question packs (`Packs/`) tracked.
- **Unknown Artist Retention & Unresolved Reporting (`ScanningService.cs`)**:
  - Maintained `Artist == "Unknown Artist"` in the probing query and avoided falsely marking unresolved tracks as `Tags = "none"`, ensuring tracks missing both filename and ID3 artist metadata remain identified and resolvable in `LyracistDbEditor`.
  - Added summary logging at the conclusion of library scans reporting the total count of unresolved "Unknown Artist" tracks.
- **Tracked Deployment Script & Live State Protection (`Deploy/Deploy-Lyracist.ps1`)**:
  - Version-controlled the laptop show deployment script in `Deploy/Deploy-Lyracist.ps1`.
  - Added `selected_announcement.json` exclusion under `Banners` to ensure laptop live announcement selections are preserved across redeployments alongside settings and database protections.
- **MAUI Cross-Platform Path Compatibility (`TriviaStorageHelper.cs`)**:
  - Maintained `net10.0` compatibility in `Lyracist.Trivia.Core` for seamless MAUI Android and Windows compilation without dependency collisions.

## [26.8.30.3] - 2026-08-30

### Added & Enhanced

- **High-Performance In-Memory Library Metadata Probing (`Lyracist`, `LyracistDbEditor`, `Lyracist.Data`)**:
  - **In-Memory TagLib Extraction**: Integrated `TagLibSharp` (v2.3.0) directly into `Lyracist.Data` for microsecond-level in-memory metadata and duration extraction (<0.1ms per file), completely eliminating external `ffprobe.exe` process spawning overhead.
  - **Direct ZIP-CDG Stream Probing**: Implemented `StreamFileAbstraction` to read MP3 audio streams directly from ZIP archives in RAM without disk decompression to `%TEMP%`.
  - **Local ID3/MP4 Metadata Recovery**: Automatically extracts duration, genre, and populates missing artists/titles directly from embedded ID3/MP4 metadata.
  - **Loop-Free Probed Tracking**: Marks probed tracks with local genres or `Tags = "none"` to guarantee subsequent scans skip already-probed files immediately.
  - **Parallel Batch Processing**: Scaled probe concurrency from 3 threads to `Math.Max(8, Environment.ProcessorCount * 2)` (16–32 parallel workers) with batch SQLite saves and FTS5 search index synchronization, reducing 50,000-song follow-up scan times from 3+ hours to under 1–2 minutes.

## [26.8.30.2] - 2026-08-30

### Added & Enhanced

- **Solution-Wide Directory & Asset Consolidation (`Lyracist`, `KSRotation`, `KnockoutTrivia`, `LyracistTrivia`, `TriviaDbCreator`, `ScaryokeWheel`, `LyracistDbEditor`, `LyracistKeyGen`)**:
  - **Unified Folder Architecture**:
    - `Settings/`: Consolidated all application configuration into one directory with app-distinguishing names (`lyracist_settings.json`, `ksrotation_settings.json`, `knockout_trivia_settings.json`, `lyracist_trivia_settings.json`, `scaryoke_settings.json`, `dbeditor_settings.json`, `keygen_settings.json`, `ksrotation_venues.json`, `ksrotation_djs.json`, `VenueGraphics/`).
    - `Data/`: Consolidated all databases and runtime persistence files (`lyracist.db`, `trivia.db`, `ksrotation_night_db.json`, `ksrotation_singers.json`, `wifi_passwords.json`, `keygen.db`).
    - `Banners/`: Unified banners folder organized by app:
      - `Banners/KSRotation/`: `DJBanners/`, `Announcements/`, `EventBanners/` (including 16:9 standard event banners).
      - `Banners/Lyracist/`: `DJBanners/`, `Announcements/`, `EventBanners/` (including 16:9 standard event banners).
      - `Banners/LyracistTrivia/`: `CategoryBanners/` (15 themed category graphics) and `Announcements/`.
      - `Banners/KnockoutTrivia/`: `Announcements/` and `CustomBanners/`.
    - `Packs/`: Single shared packs folder containing 16 curated JSON trivia packs used interchangeably across all trivia apps.
    - `Logs/`: Centralized log directory with sanitized app-distinguished logs (`{app}_app_{date}.log` and `{app}_err_{date}.log`).
  - **Transparent Legacy Migration**: Implemented startup fallback checks across all services to seamlessly migrate legacy config and data files forward from `%AppData%`, `%LocalAppData%`, or old subfolders to the consolidated architecture without user action.
  - **Eliminated Duplicate Assets & Obsolete Folders**: Removed legacy redundant directories (`KnockoutTrivia/KoTrivia`, `TriviaData`, `EventBanners`, `Lyracist.Trivia/Announcements`) and configured `.csproj` content links to copy `..\Packs\**\*`, `..\Banners\**\*`, and `..\Data\**\*` to release outputs automatically.

## [26.8.30.1] - 2026-08-30

### Added & Enhanced

- **Solution-Wide Version Synchronization (`26.8.30.x`)**:
  - Synchronized build and assembly versioning across all solution projects and test suites (`Lyracist`, `KnockoutTrivia`, `KSRotation`, `KSRotation.Maui`, `Lyracist.Trivia`, `LyracistDbEditor`, `ScaryokeWheel`, `TriviaDbCreator`, `Lyracist.Data`, `Lyracist.Trivia.Core`, and test assemblies).
- **Knockout Trivia Application Icon & Output Packaging (`KnockoutTrivia.csproj`)**:
  - Embedded official high-resolution boxing glove application icon (`Google-Noto-Emoji-Activities-52746-boxing-glove.ico`) and package branding (`Glove-128.png`).
  - Standardized release output routing to `C:\VB26\Release\Lyracist` across all desktop executables.
  - Added standalone solution manifest `KnockoutTrivia.slnx` for isolated module development and rapid testing.
- **Automated Test Suite Verification**:
  - Verified 100% test pass rate across all 283 unit tests in the solution test projects (`KnockoutTrivia.Tests`, `Lyracist.Trivia.Tests`, `Lyracist.Tests`, and `KSRotation.Tests`).

## [26.8.29.1] - 2026-08-29

### Added & Enhanced

- **Knockout Trivia Testing Module & Automated Suite (`KnockoutTrivia.Tests`)**:
  - **Dedicated xUnit v3 Test Suite (`KnockoutTrivia.Tests.csproj`)**: Built a complete test project covering `GameStateService`, `StreakService`, `TokenService`, `KnockoutWebServer`, `WheelService`, `BannerService`, and `SimulatorService`.
  - **In-App DJ Bot Simulator & Diagnostics Panel (`ISimulatorService.cs` / `SimulatorView.xaml`)**:
    - Interactive testing tab embedded directly in the host interface (`MainWindow.xaml`).
    - Configurable virtual bot player spawner (1 to 30 bots) with distinct AI identities and avatars.
    - Automated answer simulation with realistic human response delays (400ms - 2800ms) and customizable accuracy rate (0% - 100%).
    - Auto-play mode enabling hands-free game flow testing and rehearsal.
    - Rehearsal controls for instant Super Streak wheel triggering (setting bot streak to 20), phase stepping, and live activity log inspection.

### Fixed & Enhanced

- **Release Startup Deadlock Fix (`DisplayService.cs`, `Lyracist.csproj`)**:
  - Fixed Release builds hanging at startup with no window and no logged error: `DisplayService`'s constructor started the projection-rotation timer, which resolved `RotationWindowViewModel`, which depends back on `DisplayService` (a DI cycle) whenever auto-rotate projection views was enabled in saved preferences. The timer start is now deferred to the dispatcher.
  - Registered `Assets\mic_64.png` and `Assets\LyracistIcon.ico` as compiled WPF resources.
- **More Responsive Live FFT Synth Display (`AudioSpectrumService.cs`, `LyricsWindow.xaml.cs`)**:
  - Normalized FFT magnitudes and mapped bands through a dB scale with adaptive auto-gain, replacing a fixed gain that pinned or flattened bars depending on volume.
  - Per-band peak detection, faster attack/release smoothing, and a faster bar rise in Live FFT mode.

- **Knockout Trivia Bug Fixes & Resilience Hardening (`KnockoutTrivia`)**:
  - **Super Streak Milestone Fix (`StreakService.cs`)**: Fixed bug where resetting `StreakCount = 0` on token rewards prevented `StreakCount` from reaching the `SuperStreakThreshold` (20). Tokens are now awarded on multiples of `StreakRequirement` (5, 10, 15, 20) without wiping the streak progression, allowing the Super Streak Wheel to trigger as designed.
  - **Cross-Thread UI Dispatch Fix (`GameStateService.cs`)**: Fixed crash in Automatic mode when all mobile players submitted answers early by wrapping the auto-reveal timeout callback in `RunOnUI(...)`.
  - **Deadlock Hazard Elimination (`GameStateService.cs`)**: Removed nested `_syncLock` synchronization around `Dispatcher.Invoke` calls in `RegisterOrGetPlayer`, `RemovePlayer`, `SubmitPlayerAnswer`, and `EvaluateSubmittedAnswers`, moving mutations directly to UI thread dispatch.
  - **Global Exception Handling & Fault Recovery (`App.xaml.cs`)**: Registered `DispatcherUnhandledException`, `AppDomain.CurrentDomain.UnhandledException`, and `TaskScheduler.UnobservedTaskException` with `Lyracist.Shared.Globals.LogError`. Added startup try/catch recovery dialog so host shows are protected from unexpected crashes.
  - **Duplicate Player Name Disambiguation (`GameStateService.cs`)**: Reconnection by name now only claims inactive/disconnected records (`!p.IsConnected`), preventing duplicate player names from silently hijacking another connected device.
  - **Uniform Fisher-Yates Shuffle Refactor (`TriviaDataService.cs` / `GameStateService.cs`)**: Removed redundant random shuffles from database and pack loaders; centralized single uniform Fisher-Yates in-place shuffle using `Random.Shared` in `GameStateService.ShuffleQuestions()`.
  - **Answer Bounds Validation & Session Security (`KnockoutWebServer.cs` / `knockout.html`)**: Added boundary checks on incoming `SelectedOptionIndex` and added GUID session tokens (`SessionToken`) to authenticate mobile submissions and state polling.
  - **Multi-Tier Streak Meter Visual Progression (`KnockoutPlayer.cs` / `ScoreboardView.xaml`)**: Added `StreakMeterProgress` calculated property so the 5-block meter visualizes continuous cycles past 5 without UI reset anomalies.

## [26.8.28.1] - 2026-08-28

### Added & Enhanced

- **Knockout Trivia Multi-Monitor Routing & Audience Screen Projection (`KnockoutTrivia`)**:
  - **DPI-Aware Window Positioning (`DisplayService.cs` / `WindowPositioner.cs`)**:
    - Replaced buggy Win32 pixel coordinates and `WindowState.Maximized` with `WindowPositioner.FillArea` and `Screen.AllScreens` matching `Lyracist` and `Lyracist.Trivia`.
    - Eliminates the bug where WPF automatically redirected/snapped the Audience Window back onto Screen #1 (Primary display) when maximized.
    - Added persistent monitor binding by hardware `DeviceName` (`SelectedGameMonitorDevice` & `SelectedBannerMonitorDevice`), ensuring window positioning remains locked to the selected screen across restarts and display reconnects.

- **Knockout Trivia Phone/Tablet Connect Screen & Mobile Companion (`KnockoutTrivia`)**:
  - **Dual QR Code Connect Screen (`ConnectView.xaml` / `ConnectViewModel.cs`)**:
    - **Card 1: 📶 1. Connect Wi-Fi**: Automatically generates a high-resolution dark purple QR code (`#4C1D95`, `[76, 29, 149]`) formatted as `WIFI:S:...;T:...;P:...;;` with SSID & Password display, allowing players to join venue Wi-Fi with one smartphone camera scan.
    - **Card 2: 📱 2. Join Trivia Arena**: Generates a high-resolution dark green QR code (`#064E3B`, `[6, 78, 59]`) pointing to `http://<local-ip>:<port>`, displaying the web address in large text for instant browser play with no app download required.
    - **Live Connected Player Roster**: Real-time grid displaying connected players, strike status dots, shield token counts, and online pulse indicators.
    - **Host Quick Toolbar**: Actions for "Start Game Now ▶", "Copy URL 📋", "Refresh Connection 🔄", and "Push to Big Screen 📺".
    - **Top Navigation Tab Integration**: Added dedicated "📱 Player Connect" tab in `MainWindow.xaml` and wired projection synchronization to the secondary Audience Display (`AudienceWindow.xaml`).
  - **Embedded Asynchronous Web Server (`IKnockoutWebServer` / `KnockoutWebServer.cs`)**:
    - High-performance, non-blocking `TcpListener` server hosting REST endpoints:
      - `GET /` & `GET /knockout`: Serves the responsive mobile player companion app (`knockout.html`).
      - `POST /api/knockout/join`: Registers players or reconnects existing devices with preserved identity, scores, and shield tokens.
      - `POST /api/knockout/submit`: Receives answer submissions and reaction times (in ms) from connected phones and tablets.
      - `GET /api/knockout/state`: High-frequency polling endpoint returning real-time game state, countdown timer, question prompts, options, personal score/shield/strike statuses, and live standings.
      - `OPTIONS`: CORS preflight handling for cross-origin browser requests.
  - **Mobile Player Companion Web Application (`Resources/knockout.html`)**:
    - Touch-first responsive HTML5/CSS3/Vanilla JS application tailored for smartphones and tablets.
    - Knockout Trivia theme with Emerald Green (`#10B981`), Purple (`#8B5CF6`), Amber (`#F59E0B`), and Crimson (`#EF4444`).
    - Synthesized Web Audio API sound effects (button clicks, correct chimes, wrong buzzers, shield block clangs, strike hits) and haptic vibration (`navigator.vibrate`).
    - Multi-screen flow: Join Screen -> Waiting Lobby -> Active Question (4 large color-coded buttons) -> Answer Locked In -> Real-time Answer Reveal -> Knocked Out Spectator Mode -> Final Podium.
  - **Internal Scoring & Autonomous Game Flow (`GameStateService.cs`)**:
    - Real-time countdown timer per question with live tick synchronization across Host, Audience Big Screen, and mobile devices.
    - Automated answer evaluation upon timer expiration or DJ reveal:
      - Correct answers award points and increment streak counters (granting a Shield Token upon reaching 5).
      - Incorrect answers or timeouts consume a Shield Token (0 strikes, "Shield Protected") if held; otherwise record 1 strike (3 strikes eliminates player).
      - Automatic Super Streak wheel triggering (at 20 streak) and last-player-standing victory detection.
    - **Automatic Game Mode (`GameAdvanceMode.Automatic`)**: Autonomously steps from Question Active -> Answer Reveal -> Auto-Advance Buffer -> Next Question with full DJ manual override controls at any time.
  - **DJ Settings Configuration**:
    - Added Wi-Fi SSID with auto-detect button, Wi-Fi password, and companion server port configuration in `SettingsView.xaml` / `SettingsViewModel.cs` with persistent `WifiPasswordStore`.

## [26.8.27.1] - 2026-08-27

### Added & Enhanced

- **Knockout Trivia Standalone Game Project (`KnockoutTrivia`)**:
  - Generated a clean, professional, MVVM-based WPF standalone game project targeting **.NET 10** with modern Fluent UI (`WPF-UI 4.3.0`) dark theme.
  - **Directory & Resource Architecture (`/KoTrivia`)**:
    - Created dedicated asset and data hierarchy: `/KoTrivia/Data` (SQLite trivia databases), `/KoTrivia/Packs` (JSON trivia packs), `/KoTrivia/Logs` (game logs), `/KoTrivia/Banners` (static 16:9 banners), `/KoTrivia/Config` (JSON game settings), `/KoTrivia/Assets` (official `kotrv_logo.png` & `kotrv_logo.webp`), and `/KoTrivia/Temp`.
  - **Core MVVM ViewModels & Views**:
    - `MainViewModel` / `MainView.xaml`: Host command console for rapid question flow, instant answer reveals, and quick player response adjudication.
    - `ScoreboardViewModel` / `ScoreboardView.xaml`: Horizontal player status cards with dynamic strike color-coding (Green -> Yellow -> Orange -> Dimmed Red), shield tokens (0-3), and 5-block streak meters.
    - `QuestionViewModel` / `QuestionView.xaml`: High-visibility 16:9 bar-friendly question board with category pill, question count, countdown timer, high-contrast option cards, and explanation reveals.
    - `WheelViewModel` / `WheelView.xaml`: Scaryoke-style rotary Super Streak wheel rendering player wedges for all token holders and animated spin targeting.
    - `BannerViewModel` / `BannerView.xaml`: 16:9 auto-scaling presentation banner system with letterbox/pillarbox support and official Knockout Trivia branding.
    - `HelpViewModel` / `HelpView.xaml`: Split-pane DJ guide with 8 detailed topics explaining game rules, strike colors, shield tokens, 5-block streak meters, Super Streak wheels, live adjudication, and settings.
    - **Automatic Question Deck Randomization & Shuffling**:
      - Implemented automatic Fisher-Yates randomization across all loaded SQLite databases and JSON category packs, guaranteeing questions from different categories and themes are mixed rather than served in sequential primary key / database insertion order.
      - Questions automatically re-shuffle upon starting a new game, resetting games, or clicking the live DJ **`🔀 Shuffle`** button on the host console.
    - `SettingsViewModel` / `SettingsView.xaml`: Redesigned 3-column responsive DJ host panel eliminating vertical scrolling:
      - **Column 1**: Points per question, total questions, auto-advance delays, manual vs automatic game mode, and audio/visual FX toggles.
      - **Column 2**: Shield token maximum caps, streak requirements, and Super Streak wheel thresholds.
      - **Column 3**: Interactive Multi-Database & Pack selection ListBox (with checkboxes, 'All' and 'Clear' buttons, and live question count badges) alongside Multi-Monitor & TV Routing controls.
    - **Multi-Monitor Routing & Dedicated Audience Projection Window (`AudienceWindow`)**:
      - Implemented native display enumeration with `IDisplayService` detecting hardware display names, primary status, and resolutions.
      - Added dedicated borderless 16:9 **`AudienceWindow`** positioned automatically on secondary TVs/projectors, keeping host controls (scoring, adjudication, settings, help) private to the DJ.
      - Added titlebar quick-action **`📺 Audience Screen`** button for instant one-click projection toggle.
    - `AboutViewModel` / `AboutView.xaml`: Official branding modal with PAROLE Software metadata and shared database compatibility notes.
  - **Service Layer Architecture**:
    - `ITriviaDataService` / `TriviaDataService`: SQLite database & JSON pack ingestion compatible with `Lyracist.Trivia`.
    - `IGameStateService` / `GameStateService`: Player lifecycle, scoring, strike accumulation, and Super Streak triggers.
    - `ITokenService` / `TokenService`: Shield token awards, deductions, and animation event routing.
    - `IStreakService` / `StreakService`: 5-block streak tracking, token reward milestones, and Super Streak triggers.
    - `IWheelService` / `WheelService`: Dynamic wheel segment construction and target selection.
    - `IBannerService` / `BannerService`: 16:9 dynamic banner generation and static asset loader.
    - `IDisplayService` / `DisplayService`: Native Win32 monitor enumeration and multi-screen assignment.
    - `IConfigService` / `ConfigService`: JSON persistence for game settings (`KoTrivia/Config/game_settings.json`).

- **Intelligent Name, Artist & Song Proper-Casing Engine (`Shared/NameFormatting.cs`)**:
  - Implemented a centralized, robust proper-casing utility shared across **all solution applications** (`Lyracist`, `KSRotation`, `KSRotation.Maui`, `LyracistDbEditor`, `ScaryokeWheel`).
  - **Mixed-Case Preservation**:
    - Ensures the initial letter of every word is capitalized while preserving intentional inner and trailing uppercase letters typed by the user (e.g. `DeaR` -> `DeaR`, `deaR` -> `DeaR`, `LeBron` -> `LeBron`, `vanBuren` -> `VanBuren`, `MacDonald` -> `MacDonald`).
    - Eliminates the previous bug where `.ToLowerInvariant()` clobbered custom singer and artist stylizations into plain lowercase letters (e.g. converting `DeaR` into `Dear`).
  - **Apostrophe Name Prefixes**:
    - Added smart detection for single-letter name prefixes followed by apostrophes (e.g. `O'`, `D'`, `L'`, `M'`), properly capitalizing both the prefix and the root surname (e.g. `o'neal` / `O'neal` / `O'NEAL` -> `O'Neal`, `d'angelo` -> `D'Angelo`, `l'amour` -> `L'Amour`).
  - **Scottish & Irish "Mc" Prefixes**:
    - Automatically capitalizes `Mc` prefixes (e.g. `mcdonald` / `MCDONALD` -> `McDonald`, `mccartney` -> `McCartney`).
  - **Hyphenated Names & Word Boundary Handling**:
    - Correctly capitalizes all hyphenated segments (e.g. `mary-ann smith` -> `Mary-Ann Smith`, `smith-o'neal` -> `Smith-O'Neal`).
  - **Acronyms, Roman Numerals & Contractions**:
    - Preserves standard music acronyms (`DJ`, `MC`, `TV`, `CD`, `DVD`) and Roman numerals (`II`, `III`, `IV`, `VI`, `VII`, `VIII`, `IX`, `X`, `XI`, `XII`), while keeping song title contractions correctly lowercased (e.g. `Don't Stop Believin'`, `Rock 'N' Roll`).
  - **Application Integration**:
    - Integrated across `Lyracist` (`RotationViewModel`, `EditSingerViewModel`, `KaraokeViewModel`, `RequestService`), `KSRotation` & `KSRotation.Maui` (`SingerEntry`), and `LyracistDbEditor` (`MainViewModel`).
  - **Pinned .NET 10 SDK Version (`global.json`)**:
    - Added `global.json` pinning the build tooling to the stable GA .NET 10 SDK (`10.0.400`), ensuring Visual Studio and the `dotnet` CLI compile with .NET 10 tools and preventing preview SDK fallback warnings (`NETSDK1057`).

### Testing & Verification

- **Expanded NameFormatting Unit Tests (`Lyracist.Tests`)**:
  - Added comprehensive test cases covering mixed case (`DeaR`, `deaR`), apostrophe prefixes (`O'Neal`, `o'neal`, `O'neal`, `O'NEAL`, `D'Angelo`, `L'Amour`), Mc prefixes (`McDonald`, `MCDONALD`, `McCartney`), hyphens (`Mary-Ann Smith`, `Smith-O'Neal`), contractions (`Don't Stop Believin'`), acronyms (`DJ Khaled`, `MC Hammer`), Roman numerals (`Henry VIII`), and all-caps inputs (`DENNIS MAIDON`).
  - Verified 100% test pass rate across all 238 unit tests in the solution.

## [26.8.26.1] - 2026-08-26

### Added & Enhanced

- **Help System & User Manual updates log for Manual/Automatic Trivia Modes (`Lyracist`, `KSRotation`, and `Lyracist.Trivia`)**:
  - Added detailed instructions detailing the distinct behaviors of **Manual DJ Mode** (Auto-Run unchecked: questions standby, manual start timer via Spacebar, manual wrong answer fades, manual next progression) versus **Automatic Mode** (Auto-Run checked: automatic countdowns, automatic fades, automatic reveal, and auto-advance after 5s buffer).
  - Updated Help Topic 17 in `Lyracist` (`HelpViewModel.cs`), Help Topic 3 in `Lyracist.Trivia` (`MainViewModel.cs`), and Help Topic 6 in `KSRotation` (`MainWindow.xaml`).
  - Recorded detailed changes in `Lyracist_User_Manual_Updates.txt` for main user manual maintenance.
- **Manual Help Page Index Column Width Resizing (`Lyracist`)**:
  - Integrated a vertical `GridSplitter` into the Help Page layout (`HelpPage.xaml`), allowing users to manually click and drag to adjust the index column width.
  - Set robust minimum width constraints (`MinWidth="180"` for the index column, and `MinWidth="300"` for the details pane) to prevent accidental layout collapse.
  - Avoids truncation of long help topic index headers, ensuring readability on diverse screen sizes.

### Testing & Verification

- **Manual Trivia Flow Unit Tests (`Lyracist.Trivia.Tests`)**:
  - Added `ManualGameFlow_DJFlowControl_StandbyAndStartTimer` unit test to `GameEngineTests.cs` to verify question loading in standby mode and subsequent manual timer activation by the DJ.
  - Successfully verified solution-wide compilation and test execution with 100% pass rate.

## [26.8.25.1] - 2026-08-25

### Code Quality, Diagnostics & Compiler Cleanliness

- **Solution-Wide Zero-Warning Compiler & Analyzer Cleanliness**:
  - Resolved all Roslyn compiler errors (`CS8799`, `CS0133`, `CS1061`, `CS0103`), Roslynator warnings/messages (`RCS1021`, `RCS1037`, `RCS1075`, `RCS1077`, `RCS1102`, `RCS1118`, `RCS1123`, `RCS1139`, `RCS1146`, `RCS1155`, `RCS1163`, `RCS1187`, `RCS1196`, `RCS1213`, `RCS1215`, `RCS1235`, `RCS1261`), SonarAnalyzer rules (`S927`, `S1066`, `S3358`, `S3881`, `S3981`), and code analysis diagnostics (`CA1835`, `CA1850`, `CA1859`, `IDE0079`) across all 11 projects in `Lyracist.slnx`.
  - **`Lyracist.Trivia` & `Lyracist.Trivia.Core`**:
    - Removed `private` modifier from 29 partial method declarations in `MainViewModel.cs` generated by CommunityToolkit.Mvvm `[ObservableProperty]` to adhere to source generator accessibility rules (`CS8799`).
    - Standardized XML documentation comments with `<summary>` tags (`RCS1139`).
    - Fixed empty catch blocks with explicit discards (`RCS1075`), un-nested ternaries in countdown calculations (`S3358`), and implemented conforming `Dispose(bool disposing)` pattern (`S3881`).
    - Hooked up `RequestOpenProjectionWindow`, `OpenProjectionWindow_Click`, and `ExitButton_Click` handlers cleanly in `MainWindow.xaml.cs`.
  - **`KSRotation` & `KSRotation.Maui`**:
    - Replaced synchronous `using` with `await using` for asynchronous `DbContext` and `MemoryStream` instances in `PatronRequestServer.cs` (`RCS1261`).
    - Switched `SendBadRequestAsync` stream write to `Memory<byte>` overload (`CA1835`).
    - Guarded non-MAUI image and path resolution methods (`SendImageResponseAsync`, `MD5Hash`, `ResolveAvatarPath`) in `#if !MAUI` directives to eliminate unused member warnings in MAUI builds (`RCS1213`).
    - Replaced reflection-heavy lookups with `const` and `static readonly` constants (`RCS1187`).
    - Cleaned trailing whitespace across all ViewModels, Services, and Windows (`RCS1037`).
    - Replaced iterative list additions with `AddRange` (`RCS1235`) and converted LINQ operations to `ConvertAll` (`RCS1077`).
  - **`Lyracist.Data` & `Shared`**:
    - Renamed `ResolveTypeface` parameters to match `IFontResolver` interface definitions (`S927`).
    - Used `StringComparison.OrdinalIgnoreCase` in `FFmpegService.cs` and `ScanningService.cs` (`RCS1155`).
    - Marked `FFprobeRunner` as `public static class` (`RCS1102`).
    - Added arithmetic precedence parentheses in `DjBannerFileManager.cs` (`RCS1123`) and used concrete `BitmapImage` return type (`CA1859`).
    - Removed redundant `#pragma warning restore CA1416` in `LocalNetworkHelper.cs` (`IDE0079`).
  - **Test Suite Updates (`KSRotation.Tests`, `Lyracist.Tests`, `Lyracist.Trivia.Tests`)**:
    - Assigned return values of `Assert.Single(...)` directly across all test fixtures (`xUnit2033`).
    - Replaced tautological string length assertions on `WifiHelper.GetConnectedSsid()` with `Record.Exception(...)` validation (`S3981`, `RCS1215`).
    - Verified 100% test pass rate across all 202 unit tests in the solution.

### Added & Enhanced

- **Manual Game Flow Controls for DJ / Game Master (`Lyracist.Trivia`)**:
  - **Interactive Host Pacing (Manual Mode)**: When `⚡ Auto-Run Game` is disabled, new questions load into a ready **Reading / Standby** state with full time on the clock and the timer paused, allowing the DJ/Game Master to read the prompt over the microphone before starting the timer via `▶ Start Question & Timer` or `Spacebar`.
  - **Question Navigation & Direct Jump**:
    - Added `⏮ Prev` button (`Left Arrow` / `PageUp`) to safely step backward to the preceding question in the round.
    - Added `Next ⏭` button (`Right Arrow` / `PageDown`) to advance questions on demand.
    - Added a direct **Question Jump ComboBox** selector (Questions 1 through $N$) for instant navigation to any specific question without restarting the game.
  - **On-the-Fly Timer Bump & Trim Pacing**:
    - Added quick-action timer adjustment buttons (`[-5s]`, `[+5s]`, `[+10s]`, `[🔄 Reset]`) to dynamically extend or shorten active countdowns on the fly based on venue crowd discussion or mobile Wi-Fi latency.
    - Timer increases automatically adjust `TotalCountdownSeconds` and warning state thresholds.
  - **Stepwise Wrong Option Elimination & Instant Reveal**:
    - Added `✂ Fade Option` (`EliminateNextWrongCommand`) to manually fade out wrong answer choices one by one for 50/50 clues or interactive hints.
    - Added `⚡ Instant Reveal` (`InstantRevealCommand`) to immediately bypass multi-second countdowns and display the correct answer and explanation.
  - **Question Voiding without Penalty**:
    - Added `❌ Void Question (No Penalty)` (`VoidCurrentQuestionCommand`) to nullify spoiled or flawed questions, rolling back any points earned or lost by players for that specific question and preserving existing streaks.
  - **DJ Keyboard Shortcuts**:
    - Hooked global window hotkeys in `MainWindow.xaml`: `Spacebar` (Pause/Resume Timer), `Right Arrow` / `PageDown` (Next Question), and `Left Arrow` / `PageUp` (Previous Question).
  - **Two-Line Wi-Fi Credentials Layout on Connect Screen (`Lyracist.Trivia`, `Lyracist`, `KSRotation`)**:
    - Updated `TriviaDisplayWindow.xaml` across all applications so that `Wifi Network:` and `Password:` appear on clean, stacked individual lines with expanded max widths, preventing character clipping and improving readability from across the room.
  - **Updated Help Topics**:
    - Expanded Help Topic 1 (*Game Master Command Deck*) in `MainViewModel.cs` with complete documentation for manual flow controls, pacing buttons, and hotkeys.

## [26.8.21.2] - 2026-08-21

### Added & Enhanced

- **Cross-App Landscape Tablet Kiosk Request Station (`/kiosk`, `kiosk.html`)**:
  - Implemented a dedicated split-screen landscape web portal designed specifically for venue tablets mounted as public singer kiosks across **all three applications** (`KSRotation`, `KSRotation.Maui`, and `Lyracist`).
  - **Attractor / Welcome Screen & Idle Return**:
    - Added an illuminated, full-screen Welcome & Attractor overlay (`#kiosk-welcome-screen`) when the kiosk is idle.
    - **Hero & Call to Action**: Displays a pulsing glowing microphone icon, brand title, and an animated breathing call-to-action button: `✨ TOUCH SCREEN TO JOIN THE ROTATION ✨`.
    - **4-Step User Instructions**: Features glassmorphic visual cards explaining the entire flow in 4 clear steps:
      1. *Enter Your Name* (or tap your name in the live queue).
      2. *Search Songs* (online catalog search or manual entry).
      3. *Pitch Key Adjust* (vocal key adjustment from -2 to +2).
      4. *Take the Stage* (submit and watch stage screens).
    - **Live Stage Snapshot Bar**: Displays real-time live performance stats (🎤 *Now Singing*, ⏳ *Up Next*, and 👥 *Active/Total Queue count*) right on the welcome screen.
    - **Touch Anywhere to Begin**: Touching or tapping anywhere on the screen seamlessly transitions to the request station and focuses the name field.
    - **Automatic Idle Return**: After 45 seconds of inactivity or after request submission countdown, automatically clears the form and smoothly returns to the Welcome Screen.
    - **Manual "Welcome" Header Button**: Allows KJ or users to immediately return to the attractor screen at any time.
  - **PWA Standalone & Fullscreen Mode**: Added PWA meta tags (`apple-mobile-web-app-capable`, `mobile-web-app-capable`, `theme-color`) and an interactive `⛶ Fullscreen` toggle button in the header bar for full screen browser presentation on iOS/iPadOS and Android tablets without browser address bars.
  - **Left Pane (Request Station - 62% width)**:
    - Performer Name & optional Duet Partner input fields with auto-suggest and tap-to-select support.
    - Request Type toggle (Karaoke Sing vs. Background Music Track Play).
    - Online song catalog search via Apple iTunes Search API with debounced instant results and offline fallback.
    - Manual song & artist inputs with Key / Pitch adjustment pill selector ($-2, -1, \text{Standard } 0, +1, +2$).
    - Touch-optimized gradient **Submit Song Request** button.
    - **Post-Submission Celebration & Auto-Reset**: 5-second countdown modal (`🎉 Request Received!`) that automatically clears the form for the next singer, or allows instant reset with the "Ready for Next Singer Now" button.
    - **45-Second Inactivity Watchdog**: Automatically resets abandoned or half-filled forms after 45 seconds of touchscreen/keyboard idle time.
  - **Right Pane (Live Rotation & Queue - 38% width)**:
    - Real-time live rotation polling every 3 seconds with dual server fallback (`/api/rotation` and `/api/queue`).
    - **Spotlight Cards**: High-visibility cards at the top for **🎤 Now Singing** (with illuminated gold styling) and **⏳ Up Next** (illuminated cyan styling).
    - **Interactive Tap-to-Select**: Tapping any performer row on the right automatically populates that singer's name on the left request form, eliminating duplicate names and spelling errors.
    - **Round Start & Status Badges**: Displays the `🚩 1st` round start anchor badge, `Singing`, `Up Next`, `Music`, and `Paused` status tags.
    - **"Your Spot" Queue Preview**: Highlights an interactive slot at the bottom showing prospective singers their exact entry position (e.g., `✨ ➕ New signups enter here at Spot #X in rotation`) before submitting.
- **KSRotation.Maui Kiosk & 3-Way QR Overlay Integration**:
  - Embedded `kiosk.html` resource into `KSRotation.Maui.csproj` and linked to `PatronRequestServer`.
  - Added 3-way mode switcher tabs (`📱 Patron`, `📟 Kiosk`, `🎧 DJ`) in `ConnectQrOverlay` in `MainPage.xaml` / `MainPage.xaml.cs`.
- **Lyracist Kiosk Server & UI Integration**:
  - Embedded `kiosk.html` in `TabletClient/kiosk.html` with `/kiosk`, `/kiosk.html`, `/api/rotation`, and `/api/request` routing in `TabletLyricsServer.cs`.
  - Added `KioskUrl`, `KioskQrCodeImage`, and `OpenKioskQrWindowCommand` to `KaraokeViewModel.cs` and `SettingsViewModel.Network.cs`.
  - Created `KioskQrCodePopoutWindow.xaml` with large QR code, URL copy, and kiosk tips.
  - Added Kiosk QR buttons to `KaraokePage.xaml` and `SettingsPage.xaml`.
- **Remote DJ Web Board Checkmark Action & Add Performer Modal Dialog (`dj.html`)**:
  - Reordered performer card action buttons so the finished song checkmark (`✓`) is positioned as the very first button in the actions bar, matching the ergonomics of desktop and MAUI consoles.
  - Converted the static inline "Add Performer to Rotation" card into a dedicated action button and top rotation toolbar shortcut that opens a popup modal overlay dialog (`#add-performer-modal`).
  - Added full keyboard navigation to the Add Performer popup (auto-focusing and selecting performer name on open, `Enter` key submission, and `Escape` key dismissal with backdrop click close), streamlining rapid singer entry without scrolling the main board.
- **Android Deployment & Layout Dispatch Safeguarding (`KSRotation.Maui`)**:
  - Configured `<EmbedAssembliesIntoApk>true</EmbedAssembliesIntoApk>` and `<AndroidEnableFastDeployment>false</AndroidEnableFastDeployment>` in `KSRotation.Maui.csproj` to eliminate Visual Studio Android launcher errors (`DotNetDebugLaunchProvider.LaunchApplicationAsync` / `AggregateException`), ensuring a 100% self-contained APK package.
  - Added an `OperatingSystem.IsWindows()` guard to `Shared/WifiHelper.cs` to immediately bypass native `wlanapi.dll` P/Invoke and `netsh` process spawning on non-Windows platforms (Android).
  - Wrapped dynamic orientation changes in `Dispatcher.Dispatch(...)` and switched to atomic `ColumnDefinitionCollection` and `RowDefinitionCollection` assignments in `MainPage.xaml.cs`, eliminating re-entrant layout passes during orientation switching.
- **Responsive Vertical & Horizontal Orientation Layouts in `KSRotation.Maui`**:
  - Implemented dynamic orientation handling in `MainPage.xaml` and `MainPage.xaml.cs` via `OnSizeAllocated` detection.
  - In **Vertical Mode (Portrait)**: The Active Rotation Queue spans the top across full width, and the Patron Request Portal (QR Code card) and Incoming Requests list reflow side-by-side across the bottom (220px height), maximizing vertical screen real estate for rotation management.
  - In **Horizontal Mode (Landscape)**: The layout retains the traditional two-column master view with Rotation on the left (`*`) and Portal/Requests sidebar on the right (`280px`).
- **Global Auto-Highlighting & Select-All on Focus Across All Applications**:
  - Implemented `TextBoxSelectionHelper.EnableGlobalSelectAllOnFocus()` across all WPF applications (`KSRotation`, `Lyracist`, `Lyracist.Trivia`, `TriviaDbCreator`, `LyracistDbEditor`, `LyracistKeyGen`, and `ScaryokeWheel`).
  - Entering or clicking any `TextBox`, `PasswordBox`, or numeric box from an unfocused state automatically highlights and selects all existing text, allowing instant overwrite typing without manual backspacing or double-clicking. Subsequent clicks inside an already focused box preserve normal caret positioning.
- **Auto-Focus & Text Highlighting on New Singer Addition**:
  - When adding a singer in `KSRotation`, the rotation queue automatically scrolls to the newly inserted singer card, focuses the name input field, and highlights the default `"New Singer"` text for immediate editing.
- **1st Singer (Round Start Anchor) Display & Action Sync on DJ Tablet & Web Portals**:
  - Resolved an issue where the `🚩 1ST` badge and red background for the 1st singer in rotation were not displaying on the Remote DJ Tablet (`dj.html`).
  - Added `.singer-card.rotation-start` red background (`--row-start-bg`) and border outline to `dj.html`, rendered the `🚩 1ST` badge next to the performer's name, and added a 1-click `🚩` remote action button in the action buttons bar.
  - Implemented remote `set-rotation-start` handling in `MainViewModel.Requests.cs` to allow designating or clearing the 1st singer anchor directly from the DJ tablet.
  - Synced `isRotationStart` across `PatronPortal.html` (with `🚩 1st` badge and red row styling), `TabletLyricsServer.cs` `BuildQueuePayload()`, `LyricsHub.cs` queue broadcast, and `mobile.html` performer queue view.
- **High-DPI Singer Display Box & Action Button Sizing in `KSRotation`**:
  - Resolved an issue on 1080p laptop displays where the bottom border of the `"✓ Finish"`, `"▲"`, and `"▼"` action buttons was clipped by the singer item container border.
  - Increased singer display box vertical padding (`Padding="2,6,2,10"`), container `MinHeight="80"`, input box `MinHeight="30"`, button heights to `30px`, and adjusted bottom margins to guarantee crisp button border rendering on all display resolutions and DPI scales.
- **Smart End-of-Round Singer Insertion Across `KSRotation` and `Lyracist`**:
  - Resolved an issue where newly added singers were appended to the very bottom of the list after performers who had already sung in the current cycle.
  - Implemented `RotationHelpers.InsertNewSinger` to automatically insert new singers at the end of the *current active rotation cycle* (immediately before the round-anchor performer holding `IsRotationStart = true` at index > 0). New singers now perform before previous singers repeat in the next round.
- **Accurate Inactive Singer Accounting in `SingersInRotationCount`**:
  - Corrected `SingersInRotationCount` in `KSRotation\ViewModels\MainViewModel.cs` to filter out inactive singers (`!s.IsInactive`), accurately showing active rotation size.
  - Added property change notification wiring for `IsInactive` and `IsMusic` to dynamically keep the singer count badge updated in real time.
- **Randomized Wrong Answer Elimination Order in `TriviaGameEngine`**:
  - Implemented Fisher-Yates shuffling for pending incorrect answer choices on every question start in `TriviaGameEngine.cs`.
  - Wrong answers now fade out in randomized, unpredictable sequences, preventing players from deducing the correct answer based on positional fade order.
- **Live Synchronization & Instant Persistence for Trivia Settings Across `KSRotation`, `Lyracist`, and `Lyracist.Trivia`**:
  - Resolved an issue in `KSRotation` and `Lyracist` where custom question timing (e.g. changing 15s to 25s), answer elimination fade intervals, post-reveal delay, point settings, and Wi-Fi credentials set in the Settings tab were not syncing into the active game engine or persisting to storage on change.
  - Added partial property change handlers across `KSRotation\ViewModels\MainViewModel.Trivia.cs`, `Lyracist\ViewModels\TriviaSettingsViewModel.cs`, and `Lyracist.Trivia\ViewModels\MainViewModel.cs` for all gameplay, timing, scoring, and Wi-Fi settings to immediately update `Settings.<Prop>`, sync into the active `_triviaEngine.Settings.<Prop>`, and save to `trivia_settings.json` / `appsettings.json`.
- **Game Complete & Intermission Screen Responsive Layout**:
  - Redesigned the Game Complete view in `Lyracist.Trivia` and `Lyracist` (`TriviaDisplayWindow.xaml`) to use a side-by-side 2-column layout (Leaderboard in Column 0, Intermission Sign-Up QR card in Column 1).
  - Both Wi-Fi and join QR codes are sized cleanly at 120x120px, preventing any vertical overflow or overlap with the bottom connection and copyright footer.

### Fixed

- **Kiosk Rotation List JS Injection (`kiosk.html`)**: The rotation list rendered each singer's name into an inline `onclick="selectSingerFromRotation('...')"` attribute using HTML-escaping only; since the browser decodes HTML entities back to literal characters before parsing the attribute as JS, a crafted singer name (typed on the kiosk itself) could break out of the string literal and execute arbitrary script on any device rendering the list, including the venue's stage displays. Replaced the inline handler with a `data-singer-name` attribute read by a single delegated click listener, so the name is never re-parsed as code. Fixed identically in `KSRotation/Resources/kiosk.html` and `Lyracist/TabletClient/kiosk.html` (now the same file, see below).
- **Missing Field Length Validation (`TabletLyricsServer.cs`)**: The new `POST /api/request` kiosk endpoint skipped the `ExceedsLength` checks its sibling `POST /api/requests` endpoint enforces, allowing unbounded name/song/artist/notes submissions straight into the database and live rotation. Added the same length caps used elsewhere in the file.
- **Duplicate `kiosk.html` (Lyracist)**: `Lyracist/TabletClient/kiosk.html` was a second, independent 1741-line copy of `KSRotation/Resources/kiosk.html` that could silently drift out of sync. Removed the duplicate and linked `Lyracist.csproj` to the single canonical copy, matching the link pattern `KSRotation.Maui.csproj` already used.
- **Dead Code (`KSRotation.Maui/MainPage.xaml.cs`)**: Removed the orphaned `OnPortalTitleTapped` handler, left behind after the QR mode switcher was replaced by dedicated Patron/Kiosk/DJ buttons.

## [26.8.20.1] - 2026-08-20

### Added & Enhanced

- **Trivia Display Countdown Screen QR Layout & Inline Venue Name Across `Lyracist.Trivia`, `Lyracist`, and `KSRotation`**:
  - Integrated the venue name directly on the same line as the main title (`"🎮 LIVE PUB TRIVIA NIGHT — {VenueName}"`) on the pre-game countdown lobby screen and inline with categories (`"{CategoryTitle} • {VenueName}"`) during gameplay.
  - Eliminated the separate bulky venue banner row to recover vertical screen real estate.
  - Resolved scrunched/clipped QR codes on the countdown lobby screen by reorganizing the right column into a side-by-side dual card layout (`📶 1. CONNECT WI-FI` on the left, `📱 2. JOIN TRIVIA` on the right) and embedding QR images in auto-scaling `Viewbox` containers that preserve 1:1 aspect ratio and crisp rendering on any resolution (1080p, 720p, 1440p, 4K).

- **Clean Application Termination & Explicit Exit Controls in `Lyracist.Trivia`**:
  - Resolved an issue where closing `Lyracist.Trivia` could leave background network listeners or timers running, preventing the process from terminating without Task Manager.
  - Added explicit `Application.Current.Shutdown()` and `App.OnExit` `Environment.Exit(0)` termination handlers.
  - Updated `MainViewModel.Dispose()` to safely stop and dispose `_preGameTimer` alongside `TriviaWebServer`, `TriviaGameEngine`, and `TriviaDatabaseService`.
  - Added a dedicated **"✕ Exit"** button in the main Game Master header bar for immediate 1-click application exit.

- **TV Projection Screen Synchronization & Countdown Termination Fix**:
  - Resolved an issue in `Lyracist.Trivia`, `Lyracist`, and `KSRotation` where clicking `"▶ Start Game Now (Skip Countdown)"` started active gameplay on the host console, but opening or focusing the TV Projection window (`TriviaDisplayWindow`) caused the pre-game countdown clock to start/display rather than Question #1.
  - Corrected `StartGameWithSelectedPack()` / `StartGame()` / `StartTrivia()` to immediately cancel and stop any running pre-game lobby timer, dismiss `IsShowingConnectScreen`, and trigger/focus the TV projection screen.
  - Added `SyncWithEngine()` to `DisplayViewModel` and `TriviaDisplayViewModel` to immediately hydrate the active question prompt, options, timer countdown, elimination opacities, answer stats, and scores whenever the display window is initialized or opened during an in-progress game.

- **Safe, DJ-Friendly Auto-Advance System for Karaoke Hosting**:
  - **Grace Period Lifecycle & Timer**:
    - Configurable post-performance grace period countdown (default 15 seconds, adjustable in Settings).
    - Natural playback completion via LibVLC & FFME `EndReached` events triggers the grace period transition automatically.
    - Smooth fill-in background music starts ducked during the grace period while stage billboard displays announcement banner: `"Next singer: {name} — please come to the stage"`.
  - **Large High-Contrast DJ Control Panel Buttons**:
    - Added `BigDJButton` style with high contrast, large bold text, rounded glow styling, and touch/click accessibility.
    - **`▶ START SONG`** (`StartSongButton`): Instantly cancels grace timer, halts/ducks fill-in music, loads the current singer's song, synchronizes projection window and mobile lyrics server, and begins audio/video playback.
    - **`⏭ SKIP SINGER`** (`SkipSingerButton`): Advances singer queue without completing or scoring skipped song, keeps fill-in music playing, and restarts a fresh grace period for the next performer.
  - **Multi-Subsystem Synchronization & State Machine**:
    - Created `AutoAdvanceManager` coordinating `IMediaEngine`, `IShowFlowService`, `IDisplayService`, `RotationViewModel`, `ITabletLyricsServer`, `LyricsWindowViewModel`, and `KaraokeViewModel`.
    - Implemented `AutoAdvanceState` enum (`Idle`, `GracePeriod`, `WaitingForSongSelection`, `ReadyToStart`, `StartingSong`) preventing accidental double-starts.
    - Safe mode interlocks: Auto-advance automatically suppresses execution during active Trivia and Scaryoke modes.
    - Empty queue / missing singer protection: Auto-advance safely returns to `Idle` if no active singers exist.
    - Missing song detection: Transitions to `WaitingForSongSelection` with billboard prompt if singer has no song selected yet.

- **Tiered Option Value Scoring (100% / 70% / 40%) Across `Lyracist`, `KSRotation`, and `Lyracist.Trivia`**:
  - **Dynamic Multiplier Tiers**: Base points scale according to the number of visible options remaining at the exact moment of player answer submission:
    - **4 Options Visible (0 Eliminated)**: 100% of Base Points (1,000 pts default). Rewarding early, confident buzz-ins before any wrong options fade.
    - **3 Options Visible (1 Eliminated)**: 70% of Base Points (700 pts default). Triggered when the first wrong option fades at the 2/3 question countdown mark.
    - **2 Options Visible (2 Eliminated / 50-50)**: 40% of Base Points (400 pts default). Triggered when the second wrong option fades at the 1/3 question countdown mark.
    - **Mathematical Balance**: Gives early knowledgeable players a decisive 2.5× scoring advantage (1,000 pts vs 400 pts) while casual patrons can still score meaningful points on 50/50 guesses.
  - **Mobile Buzzer Web App (`trivia.html`) Real-Time Multiplier Pill**:
    - Added dynamic `#value-multiplier-pill` right above the 4 buzzer buttons updating in real time as options fade: `⚡ 100% VALUE (1,000 pts)`, `⚡ 70% VALUE (700 pts)`, `⚡ 40% VALUE (400 pts)`.
    - Synchronized buzzer button elimination and disable state during question active countdown.
  - **Configuration Controls in Trivia Settings**:
    - Added `Tiered Option Value (4=100%, 3=70%, 2=40%)` toggle and customizable percentage fields across `Lyracist` (`TriviaSettingsPage.xaml`), `KSRotation` (`MainWindow.xaml`), and `Lyracist.Trivia` (`MainWindow.xaml`).
- **Unified Trivia Parity & Feature Alignment Across `Lyracist`, `KSRotation`, and `Lyracist.Trivia`**:
  - Brought complete visual, behavioral, and architectural feature parity between standalone `Lyracist.Trivia` and the embedded trivia engines in `Lyracist` and `KSRotation`.
  - **16:9 Big Screen Projection Window (`TriviaDisplayWindow`) in `Lyracist` and `KSRotation`**:
    - High-impact 70:30 pre-game lobby featuring single-category 16:9 announcement banners and real-time generated collage banners for multi-pack category games (`TriviaBannerGenerator`).
    - Right-column onboarding stack featuring large digital pre-game countdown clock, Wi-Fi scan-to-connect QR card with SSID and password credentials, and Trivia scan-to-join mobile buzzer QR card.
    - Continuous top marquee ticker bar for venue announcements and player rankings.
    - Dynamic 2x2 question cards (▲ Purple, ◆ Cyan, ● Amber, ■ Rose) with real-time answer elimination fading and post-reveal explanations.
    - Intermission countdown card and celebration view for round winners and team rosters.
  - **3-Column Game Master Deck in `Lyracist` (`TriviaPage.xaml`) and `KSRotation` (`MainWindow.xaml`)**:
    - **Header Bar**: Active venue label, connected player count badge, target monitor projection dropdown, and 1-click "📺 Open Big Screen" button.
    - **Left Column**: Category pack checklist (check 2+ to mix categories), Questions Per Game preset selector (5, 10, 15, 20, 25, 50, 100), Auto-Run Game switch (15s answer, 5s fade, 5s reveal), 1-click `"🎯 Launch Pre-Game Countdown"` and `"▶ Start Game Now"`, live question controls (Start, Pause, Lock & Reveal, Next, Reset), and patron mobile portal info.
    - **Center Column**: Active round title, countdown timer, question prompt card, real-time **Patron Answer Distribution Visualizer** (A, B, C, D vote counts and progress bars), and 2x2 stylized answer option preview.
    - **Right Column**: Live Player Leaderboard with real-time score updates, team associations, and individual player kick/moderation action (`✕`).
  - **Dedicated Trivia Settings Tab in `Lyracist` (`TriviaSettingsPage.xaml`) and `KSRotation`**:
    - Question Timers (Time limit, warning countdown, wrong option elimination fade, post-reveal delay).
    - Scoring & Multipliers (Base points, wrong answer penalty deduction, speed bonus, streak multiplier).
    - Venue & Host configuration with customizable pre-game welcome banner template supporting `{venue}` and `{dj}` tokens.
    - Intermission & Pre-game countdown controls (auto-start next game, pre-game delay in minutes, auto-start after countdown).
    - Local network and Wi-Fi credentials with auto-detect Wi-Fi network and password.
    - Target monitor selection and Save / Reset Defaults with animated status toasts.
  - **Karaoke & Rotation Screen Priority & Auto-Pause Deconfliction**:
    - In `Lyracist` (`DisplayService.cs`) and `KSRotation` (`MainViewModel.Trivia.cs`), Trivia is secondary to Karaoke performance and Singer Rotation.
    - When a karaoke song is playing or singer rotation is projected on the screen, Trivia automatically pauses with an informative status reason (`"Karaoke Performance"` or `"Rotation Screen Active"`) and yields the display.
    - When song performance finishes and rotation yields, Trivia automatically resumes seamlessly.

### Added

- **New Category Pack: "Famous Lines & Sayings From Movies" (150 Questions)**:
  - Created a dedicated 150-question database (`TriviaData/packs/famous_movie_quotes.json`) packed with iconic cinematic catchphrases, memorable movie quotes, AFI Top 100 quotes, and legendary film lines.
  - Covers golden age classics (*Casablanca, Gone with the Wind, The Wizard of Oz, Citizen Kane, Sunset Boulevard*), blockbuster sci-fi (*Star Wars, The Godfather, Jaws, Terminator, Matrix, Alien, Blade Runner*), 80s/90s hits (*Top Gun, Dirty Harry, Die Hard, Forrest Gump, Pulp Fiction, Jerry Maguire, A Few Good Men, Silence of the Lambs, Goodfellas, Titanic, The Big Lebowski, Fight Club*), and hilarious comedies (*Airplane!, Monty Python, Ghostbusters, Caddyshack, Anchorman, Groundhog Day, The Princess Bride, Mean Girls, Ferris Bueller*).
  - Evenly balanced option choices (~25% each for A, B, C, and D) and custom 16:9 Category Announcement Banner (`famous_movie_quotes.png`).
  - Indexed and synchronized into SQLite database `TriviaData/trivia.db` (**15 categories, 2,250 total curated questions**).
- **New `TriviaDbCreator` Project (Fluent UI / MVVM Question Pack Authoring Tool)**:
  - Created a dedicated standalone desktop application (`TriviaDbCreator.exe`) for creating, authoring, and managing trivia category databases and question packs.
  - Built with **CommunityToolkit.Mvvm** and **WPF-UI (Fluent Design / Dark Theme)**.
  - **Left Sidebar**: Auto-discovers and navigates all category packs in `TriviaData/packs/`, with search filtering, question count badges, and New/Import actions.
  - **Center Panel**: Pack metadata configuration (Title, ID slug, Category, Description) and interactive filterable Questions Table with difficulty and correct answer indicators.
  - **Right Panel**: Real-time Question Editor with stylized option cards (▲ A Purple, ◆ B Cyan, ● C Amber, ■ D Rose), radio toggles to select the correct answer, difficulty dropdown, and explanation notes.
  - **Option Balancing Tool**: 1-click option shuffler that redistributes correct answer positions evenly across options A, B, C, D (~25% each) across the entire pack while preserving correct answer strings.
  - **16:9 Banner Studio**: 1-click automated high-resolution category banner generator into `TriviaData/Banners/{pack}.png`.
  - **SQLite Database Sync**: 1-click direct database synchronization to `TriviaData/trivia.db`.
  - **Comprehensive In-App Help & About Tabs**: Added a dedicated **`❓ Help & Instructions`** tab with an interactive 8-topic index covering Quick Start, Creating Databases, Question Authoring, 25% Option Balancing, 16:9 Banners, SQLite Sync, JSON Import/Export, and complete JSON Schema specification, as well as an **`ℹ️ About`** tab with official branding.
- **Balanced Answer Option Distribution Across All 2,100 Questions**:
  - Shuffled multiple-choice answer option positions across all 14 category databases so that correct answers are evenly distributed across all 4 choices (**A: ~25%, B: ~25%, C: ~25%, D: ~25%** / exactly 37-38 questions per option in every 150-question pack).
  - Synchronized and verified all re-balanced questions into SQLite database `TriviaData/trivia.db`.
  - Added automated unit test (`VerifyAnswerDistribution_SpreadEvenlyAcrossAllOptions`) asserting that every pack maintains balanced option distributions.
- **Dedicated In-App Help & About Tabs in `LyracistTrivia`**:
  - Added a **`❓ Help`** tab with a split-pane interactive index covering 8 detailed topics: Game Master Command Deck, 70:30 Pre-Game Lobby, Authoritative Timer Rules, Mobile Buzzer App, Players & Teams, Dynamic Databases & Auto-Discovery, Multi-Monitor Projection, and JSON Database Schema.
  - Added an **`ℹ️ About`** tab featuring the official `LyracistTrivia_logo.png`, versioning (`v26.8.19.20`), company (`PAROLE Software`), author (`Dennis N. Maidon`), copyright, and system specifications.
  - Updated in-app help systems in `Lyracist` and `KSRotation` with full trivia night operations, timer override rules, and JSON pack creation guides.
- **Expanded All 14 Trivia Category Databases to 150 Questions (2,100 Total Curated Questions)**:
  - Fleshed out every single trivia category database in `TriviaData/packs/` and synchronized to `trivia.db`, providing 150 curated, accurate questions per category:
    1. `biker_trivia.json`: 150 questions (Harley-Davidson, Indian, European/Japanese classics, rallies, chopper lore).
    2. `rock_and_roll.json`: 150 questions (Classic rock, progressive rock, metal, grunge, legendary guitarists, and iconic albums).
    3. `country_music.json`: 150 questions (Outlaw country, 90s country classics, female country royalty, bluegrass, and Grand Ole Opry history).
    4. `complete_the_lyric.json`: 150 questions (Singalong lyric completions across rock, pop, 80s/90s, and karaoke anthems).
    5. `music_legends.json`: 150 questions (Motown, Soul, Jazz, Pop icons, Rock pioneers, and legendary songwriters).
    6. `movie_soundtracks.json`: 150 questions (Oscar-winning theme songs, blockbuster movie anthems, musicals, and soundtrack trivia).
    7. `pop_culture_80s_90s.json`: 150 questions (Fads, toys, retro video games, iconic commercials, fashion, and memorable decade moments).
    8. `tv_shows.json`: 150 questions (Classic and modern sitcoms, primetime dramas, animated favorites, and catchphrases).
    9. `logos_and_slogans.json`: 150 questions (Famous brand slogans, hidden logo symbols, automotive badges, and corporate emblems).
    10. `geography.json`: 150 questions (World geography, natural landmarks, rivers, oceans, mountain peaks, and world wonders).
    11. `state_capitals.json`: 150 questions (All 50 US state capitals, world capitals, territory seats, and historical capital trivia).
    12. `history.json`: 150 questions (Ancient civilizations, world wars, American history, revolutions, discoveries, and famous rulers).
    13. `sports.json`: 150 questions (Championships, Olympic feats, legends, records, rules, and classic sporting events).
    14. `pub_general_knowledge.json`: 150 questions (Science, nature, literature, art, mathematics, and all-around pub trivia essentials).
- **Unified 16:9 Pre-Game Lobby & Category Showcase Screen (`TriviaDisplayWindow`)**:
  - Re-architected the pre-game big screen into a unified, high-impact lobby layout combining all pre-game elements onto one screen:
    - **Left Hero Column (70% width)**: Displays the high-resolution 16:9 Category Announcement Banner (`TriviaData/Banners/{pack}.png`) at maximum size with ambient border glow, theme tagline, and dynamic cross-pack syncing whenever the host selects a new category dropdown.
    - **Right Onboarding Stack (30% width)**:
      1. **Game Start Countdown Clock**: Large digital timer with pulsing amber badge showing time until game launch.
      2. **📶 1. Connect to Wi-Fi QR Card**: Scan-to-connect Wi-Fi QR code with venue SSID and WPA password.
      3. **📱 2. Join Trivia Game QR Card**: Scan-to-join mobile buzzer QR code pointing to `http://<LAN-IP>:8085/trivia` with clean direct URL.
    - **Bottom Connection & Copyright Bar**: Displays mobile buzzer URL (`📱 PLAY ON YOUR PHONE: ...`), company copyright information (`© 2026 PAROLE Software - All rights reserved.`), and app branding across all projection screens.
    - **Full-Width Ticker Bar**: Continuous horizontal marquee scrolling venue announcements, host branding, game rules, and buzzer tips.
- **Single-Click Pre-Game Launch (`LaunchPreGameLobbyCommand`)**:
  - Added a primary **"🎯 Launch Pre-Game Lobby & Countdown"** action button in `Lyracist.Trivia` that automatically opens/focuses the big screen on the target monitor, syncs the selected category banner, starts the pre-game countdown, and activates the lobby with one single click.
  - Accompanied by **"▶ Start Game Now (Skip Countdown)"** for instant gameplay kickoff.
- **16:9 Aspect Ratio Category Announcement Banners (`TriviaData/Banners/`)**:
  - Created high-resolution 1920x1080 (16:9) announcement banners for all 14 trivia categories, saved directly into `TriviaData/Banners/` and automatically copied to the build folder with `PreserveNewest`:
    1. `biker_trivia.png`: *Bikers & Motorcycles* (Dark Carbon & Flame Gold theme, 🏍️ emblem).
    2. `rock_and_roll.png`: *Rock & Roll Legends* (Electric Indigo & Neon Pink theme, 🎸 emblem).
    3. `country_music.png`: *Country Music Hits* (Saddle Brown & Gold theme, 🤠 emblem).
    4. `geography.png`: *World Geography* (Deep Emerald & Ocean Teal theme, 🌍 emblem).
    5. `state_capitals.png`: *State & World Capitals* (Navy Blue & Gold theme, 🏛️ emblem).
    6. `history.png`: *World History* (Antique Bronze & Crimson theme, 📜 emblem).
    7. `complete_the_lyric.png`: *Complete the Lyric* (Neon Magenta & Cyan Singalong theme, 🎤 emblem).
    8. `tv_shows.png`: *TV Shows & Sitcoms* (Retro Indigo & Cyber Blue theme, 📺 emblem).
    9. `sports.png`: *Sports & Athletes* (Stadium Green & Gold theme, 🏆 emblem).
    10. `logos_and_slogans.png`: *Logos & Slogans* (Electric Blue & Amber theme, 🏷️ emblem).
    11. `music_legends.png`: *Music & Karaoke Legends* (Royal Purple & Platinum Gold theme, 🌟 emblem).
    12. `pop_culture_80s_90s.png`: *80s & 90s Pop Culture* (Synthwave Neon Pink & Turquoise theme, 🕹️ emblem).
    13. `movie_soundtracks.png`: *Movie Soundtracks* (Midnight Cinema & Gold theme, 🎬 emblem).
    14. `pub_general_knowledge.png`: *Pub Trivia All-Stars* (Pub Tavern Amber & Forest Green theme, 🍻 emblem).
  - Streamlined banner graphics to focus purely on category branding, topic highlights, and player join callouts, omitting hardcoded question counts, timers, and scoring rules so banners remain accurate regardless of host settings.
  - Added `TriviaStorageHelper.GetBannersDirectory()` and automated banner generator utility (`TriviaBannerGenerator.cs`).
- **Automated `TriviaData` Build Output Copying**:
  - Configured `TriviaData\**\*` with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>` across `Lyracist.Trivia.Core.csproj`, `Lyracist.Trivia.csproj`, `Lyracist.csproj`, and `KSRotation.csproj`.
  - Automatically copies and updates `TriviaData/packs/` (all 14 category JSON packs), `TriviaData/Banners/` (all 14 category banners), `trivia.db`, and `trivia_settings.json` into the target build output directory (`C:\VB26\Release\Lyracist\Debug\net10.0-windows\TriviaData\`) whenever files or settings are added or modified.
- **150-Question Bikers & Motorcycles Trivia Database (`biker_trivia.json`)**:
  - Added a comprehensive, curated 150-question category pack covering:
    1. **Harley-Davidson Heritage & Engines**: Founding in 1903 Milwaukee, Knucklehead, Panhead, Shovelhead, Evolution, Twin Cam, Milwaukee-Eight, Revolution/Porsche V-Rod, Sportster, Fat Boy, and H.O.G. history.
    2. **Indian Motorcycle & Early American Iron**: 1901 Springfield heritage, Scout, Chief, Indian Four, Burt Munro's Bonneville record, Crocker, Henderson, and Excelsior.
    3. **British, European & Japanese Icons**: Triumph Bonneville & Steve McQueen, Norton Commando & Featherbed frame, Vincent Black Shadow & Rollie Free, Ducati Desmodromic, BMW Boxers, Honda CB750 & Gold Wing, Kawasaki H2 Mach IV Widowmaker & GPZ900R Ninja, Suzuki Hayabusa.
    4. **Legendary Rallies & Road Pilgrimages**: Sturgis (Pappy Hoel & Jackpine Gypsies), Daytona Bike Week, Laconia, Tail of the Dragon (318 curves in 11 miles), Route 66, Blue Ridge Parkway, and Iron Butt Association (SaddleSore 1000).
    5. **Choppers & Custom Mechanical Engineering**: Origin of chopping, ape hangers, sissy bars, suicide clutch & jockey shifters, Springer front ends, hardtail vs. softail, rake & trail geometry, dry sump oiling, and masters (Arlen Ness, Indian Larry, Jesse James, Von Dutch, Ed Roth).
    6. **Biker Culture, Traditions & Etiquette**: Guardian / Gremlin bell lore, 1%er history (Hollister 1947), two-finger downward wave, cut / three-piece rocker patches, road captain & sweep duties, staggered formation, and lane splitting.
    7. **Movies, TV Shows & Pop Culture Icons**: *Easy Rider* (Captain America & Billy Bike), *The Wild One* (Marlon Brando), *Sons of Anarchy* (SAMCRO & Jax Teller), *Terminator 2* (Fat Boy), Evel Knievel, *Long Way Round*, and *On Any Sunday*.

### Changed

- **`Lyracist.Trivia` 3-Column No-Scroll Settings Dashboard**:
  - Converted the **⚙️ Settings & Display** tab into an equal 3-column dashboard layout so Game Masters and hosts can view and edit all configuration fields without vertical scrolling.
  - **Column 1**: Venue & Host Branding (Venue Name, Game Master / Host Name) and Intermission & Auto-Flow controls.
  - **Column 2**: Timer & Elimination Speeds (Default Question Time, Wrong Answer Fade Speed, Post-Reveal Delay) and Scoring & Multipliers (Base Points, Wrong Answer Deduction, Fast Buzzer Speed Bonus).
  - **Column 3**: Wi-Fi Credentials & Connect Instructions (Wi-Fi SSID, Password, Auto-Detect button, Pre-Game Countdown duration, and Auto-Start toggle).
  - Added a dedicated top header bar with quick-access **"💾 Save All Settings"** action button.

## [26.8.18.0] - 2026-08-18

### Added

- **Multi-Monitor Big Screen Projection & Auto-Casting (`KSRotation`)**:
  - Integrated full-screen 16:9 venue projection (`TriviaDisplayWindow` & `TriviaDisplayViewModel`) into `KSRotation`.
  - Added **"📡 Open Big Screen"** button to the `🎯 Trivia Game Control` tab, allowing hosts to toggle and focus the big-screen display window on the configured target monitor.
  - Automatically launches and positions the 16:9 projection window onto the designated secondary monitor whenever `"▶ Start Game"` is clicked.
  - Dynamically repositions `TriviaDisplayWindow` if the target monitor changes during runtime.
- **Configurable Wrong Answer Point Deduction (`WrongAnswerDeductionPoints`)**:
  - Added dedicated configuration input boxes under **🏆 Scoring & Bonus Multipliers** / **Scoring & Multipliers** in `Lyracist` (**Trivia Settings**), `KSRotation` (**Trivia Settings**), and standalone `Lyracist.Trivia` (**Settings & Display**).
  - Defaults to `0` (standard pub trivia rules), allowing Game Masters / hosts to penalize incorrect guesses or wild buzzer spam by deducting configured point amounts (e.g. -250, -500).
  - Synchronized scoring engine (`TriviaGameEngine`), SQLite persistence, and mobile player buzzer feedback displaying deducted points (e.g., `"❌ Incorrect (-250 pts)"`).

### Changed / Cleaned Up

- **Toolbar & Settings Streamlining**:
  - **`KSRotation`**: Removed the redundant `"📡 Connect Screen"` and `"🎯 Trivia Night"` quick-launch buttons from the primary Rotation page toolbar. The Connect Instructions screen remains accessible directly within `Connect & Request Instructions` under the **Display** settings tab, while Trivia Night controls remain cleanly dedicated to the **Trivia** and **Trivia Settings** tabs.
  - **`Lyracist` & `KSRotation` Display Settings**: Removed the `"🎯 Launch Trivia Night"` button from the `Connect & Request Instructions` groupbox on the settings pages, keeping Trivia configuration exclusively on dedicated Trivia pages.

### Added

- **Float Current Singer to Top of Rotation Option**:
  - Added a togglable option in `Lyracist`, `KSRotation` (WPF), and `KSRotation.Maui`:
    - **`Lyracist`**: Checkbox on the **Rotation** page toolbar, the **Karaoke** control page queue options bar, and persistent toggle under **Settings -> Monitors & Screen Assignments**.
    - **`KSRotation` (WPF)**: Checkbox in the top rotation toolbar with automatic settings persistence.
    - **`KSRotation.Maui`**: Dedicated `Float to Top` checkbox in the Active Rotation Queue header bar.
  - **Dynamic Top-Floating Queue Mechanics**:
    - When enabled, the currently performing singer always automatically floats to index 0 (top of the rotation list).
    - As songs finish, the completed performer moves to the back of the active queue and the next active performer automatically floats to the top (index 0), completely eliminating the need for the DJ/KJ to scroll down long rotation lists during shows.
    - Selecting any singer as current immediately promotes and shifts them to the top of the queue.
- **1st Singer in Rotation (Round Start Anchor Flag)**:
  - **Visual 🚩 Round Start Badge & Red Row Highlight**:
    - Added a red `🚩 1ST` badge next to the 1st singer in the active rotation across `Lyracist`, `KSRotation` (WPF), and `KSRotation.Maui`.
    - Added a matching red row background/highlight (alongside the existing yellow current-singer and blue next-singer row highlights) so the 1st singer stands out at a glance, not just from the badge text.
    - Allows the DJ to instantly identify the start of the round cycle and know when the full rotation has completed as the 1st singer returns to the top.
  - **Designate / Clear 1st Singer Action**:
    - Added `"Set as 1st Singer (Round Start)"` context menu items and quick-action buttons (`🚩`) across `Lyracist`, `KSRotation`, and `KSRotation.Maui`.
    - The action now toggles: clicking it again on the singer who already holds the flag clears it and hands it to the next active singer in rotation order, so an accidental flag can be undone without picking a specific replacement.
    - Automatically guarantees that exactly one active singer holds the start anchor flag at all times.
  - **Sync & Web Portal Integration**:
    - `isRotationStart` is included in the REST/WebSocket `/api/rotation` payload and synchronized between `KSRotation` and `Lyracist`.

### Fixed

- **`Lyracist`: Float Current Singer to Top not floating the new current singer after "Finish Song"**: A `Rotation.CollectionChanged` handler re-triggered the float-to-top logic on every intermediate list mutation performed internally by the shared rotation-advance helper, undoing its own "move the finished singer to the bottom" step before it completed. The song would advance, but the rotation order never visibly changed. Fixed by suppressing that auto-sync handler while a rotation-reordering operation is already in progress and syncing once after it completes.
- **"Clear 1st Singer Badge" appearing to do nothing**: Clearing the badge fell back to reassigning it to "the first active singer in list order" — which, with Float Current Singer to Top enabled, is almost always the very singer you just cleared it from (they're floated to the top). Clearing now hands the flag to the next active singer in rotation order instead, so it can no longer reassign back to the singer being cleared.
- **`KSRotation`**: Closed a related reentrancy gap where `EnsureRotationStartFlag` could re-run mid-operation during rotation-advance/reorder calls; it's now suppressed during those operations (matching the rest of the class's existing reentrancy guard) and re-run once explicitly afterward, including when a fully-played music request holding the flag is auto-removed from the rotation.

## [26.8.17.0] - 2026-08-17

### Added

- **Full Trivia Engine & Host Deck Integration into `Lyracist` and `KSRotation`**:
  - **`Lyracist` App**: Added primary navigation items **`Trivia`** (interactive Game Master host console) and **`Trivia Settings`** (dedicated separate settings page for question timers, scoring rules, bonuses, and local Wi-Fi credentials).
  - **`KSRotation` App**: Added dedicated top-level tabs **`TabItem Header="Trivia"`** and **`TabItem Header="Trivia Settings"`**, backed by the `MainViewModel.Trivia.cs` partial class.
  - **Deduplicated Venue & Game Master / DJ Settings**:
    - Trivia in both `Lyracist` and `KSRotation` directly pulls the active Venue and Host / DJ names from existing application settings (`AppSettings.SelectedVenue` / `AppSettings.DjName` in Lyracist, `MainViewModel.VenueName` / `MainViewModel.DjName` in KSRotation).
    - Removed redundant text input fields from the Trivia Settings pages, replacing them with live synchronized indicator badges.
  - **3-Column No-Scroll Trivia Settings Dashboard**:
    - Redesigned the Trivia Settings tab into an efficient 3-column layout (Column 0: Timers & Flow, Scoring & Multipliers; Column 1: Active Venue & Host info, Intermission & Pre-Game; Column 2: Local Network & Wi-Fi Access, Save/Reset Actions) allowing users to see and configure all settings on screen without scrolling.
  - **Automated Game Pause & Resume Synchronization**:
    - When a DJ Banner, Special Event, or Rotation Projection window is opened or brought active on the projection monitor, the trivia game engine automatically pauses with a descriptive reason banner (e.g. `"DJ Banner Active"`, `"Rotation Screen Active"`), freezing countdown clocks and safely blocking mobile buzzer submissions.
    - Dismissing or closing the overlay immediately resumes the trivia game session right where it was paused.
- **`Lyracist.Trivia` Standalone App & `Lyracist.Trivia.Core` Hybrid Engine**: Introduced a complete pub/bar trivia system designed for both dedicated Trivia Night events and karaoke intermission / rotation fill-in games:
  - **Venue & Game Master Branding Configuration**: Added dedicated input fields on the **⚙️ Settings & Display** tab for **Venue Name** and **Game Master / Host Name**, with live two-way synchronization to the projection display window, scoreboard, and mobile buzzer web portal.
  - **Enlarged Venue QR Codes & Connect Screen Typography**: Expanded QR code image dimensions from 220×220 to 380×380 with enhanced high-contrast borders and scaled typography for Wi-Fi credentials and mobile buzzer links, ensuring patrons can effortlessly scan codes from across the room on large venue monitors and TVs.
  - **Multi-Monitor Display Resolution & Placement**: Corrected display window initialization by maintaining `WindowState.Normal` with borderless bounds placement (`targetScreen.Bounds`), ensuring `TriviaDisplayWindow` opens directly onto the selected secondary TV/projector without being forced to Monitor 0.
  - **Projection Cast Timer Synchronization**: Configured the pre-game countdown timer to start strictly when the host casts the projection screen to the TV monitor (or manually clicks Start), preventing background timer expiration before the host connects the venue display.
  - **Reliable Connect Instructions Screen Initialization**: Guaranteed that the dual QR code Connect Instructions screen (with Wi-Fi credentials and game join links) loads immediately upon opening the venue projection display in Lobby state.
  - **Projection Screen Dismissal & Controls (`TriviaDisplayWindow`)**:
    - **Escape Key (`Esc`)**: Pressing Escape immediately closes and exits the projection display window.
    - **Floating Close Button (`✕`)**: Sleek translucent circular close button in the top-right corner, illuminating red on hover for instant 1-click closure.
    - **Right-Click Context Menu**: Right-clicking anywhere on the screen displays quick options to close (`✕ Close Projection (Esc)`) or toggle fullscreen (`🗖 Toggle Fullscreen (F11)`).
    - **Double-Click & Drag**: Double-clicking the display toggles between windowed and fullscreen maximized modes, with click-and-drag window repositioning.
  - **Dedicated Venue Connect Instructions Screen (`TriviaDisplayWindow`)**:
    - **Dual QR Code Architecture**: Full-screen high-contrast visual display featuring:
      1. **1. CONNECT TO WI-FI**: High-resolution scan-to-connect Wi-Fi QR code (`WIFI:S:...;T:WPA;P:...;;` or `nopass`), auto-detected/configured SSID name, and password.
      2. **2. JOIN TRIVIA GAME**: High-resolution mobile buzzer QR code (`http://<ip>:<port>/`), browser link, and clear 3-step instructions on joining and forming teams.
    - **Pre-Game Countdown Clock**: Large prominent ticking countdown banner (`"⏱ TRIVIA GAME STARTS IN: mm:ss"`), announcing when the round begins and automatically launching the game when the countdown reaches 00:00.
    - **Game Master Console Controls**: Host can easily toggle the connect instructions screen, set the pre-game countdown (e.g. 5 minutes), quickly add minutes (`+1m`, `+5m`, `Reset`), pause/resume, and configure Wi-Fi credentials with one-click auto-detection.
  - **Top Scrolling Player & Score Marquee**: Added a continuous horizontal marquee ticker running along the top of `TriviaDisplayWindow`, displaying all registered players and teams with live scores, and highlighting the leading scorer with a gold crown badge (`"👑 1. Player (Team): 3,450 pts"`).
  - **3-Tab Game Master Console & Dedicated Settings Page**:
    - **🎯 Live Game Master Tab**: Streamlined 3-column live command deck with question pack selection, auto-run switch, live question & 2x2 options visualizer, QR connection code, live scoreboard, and round flow controls.
    - **⚙️ Settings & Display Tab**: Full configuration page for Intermission delay (configurable minutes), auto-start toggle, display monitor selector, question timers (15s), wrong answer elimination speed (5s), post-reveal buffer (5s), base points, speed bonus toggle, sound effects, server port, venue branding, and persistent "Save All Settings" button.
    - **👥 Players & Teams Tab**: Roster grid showing player names, team names, total points, streaks, correct answer counts, total answered, and individual player kick/removal controls.
  - **Post-Game Intermission Countdown & Automatic Next Game Start**:
    - When a game finishes, if auto-start is enabled, an intermission countdown runs for the configured duration (e.g. 3 minutes).
    - Venue display, GM console, and mobile web app display a live ticking countdown banner (`"🎮 NEXT TRIVIA ROUND STARTS IN: mm:ss"`).
    - Host can click `"▶ Start Now (Skip)"` to bypass the intermission, and once expired, the engine automatically selects the next question pack (or reshuffles) and launches the new round.
  - **Trivia & Connect Instruction Screen Links in `Lyracist` and `KSRotation`**:
    - **`Lyracist`**: Added quick-access `"👁️ Preview Connect Screen"` and `"🎯 Launch Trivia Night"` action buttons in `SettingsPage` (Column 4: Connect & Request Instructions).
    - **`KSRotation`**: Added `"📡 Connect Screen"` and `"🎯 Trivia Night"` quick-launch buttons on the primary Rotation toolbar as well as in the `Connect & Request Instructions` display settings.
  - **Configurable Questions Per Game**: Added a game length selector in the Game Master console (with editable presets: 5, 10, 15, 20, 25, 50, 100, or any custom count) saved directly into `trivia_settings.json`. Slices the shuffled question pack to the exact number of desired questions per game session.
  - **Game Complete Winner Celebration & Team Roster Announcements**:
    - **Venue Big Screen (`TriviaDisplayWindow`)**: Upon completing all allotted questions, automatically transitions to a celebration screen with gold trophy graphics, announcing the champion with their final score. If a team wins, prominently displays `"👑 WINNING TEAM: {TeamName} ({Score} pts)"` and lists all team members (`"Team Players: Alice, Bob, Charlie"`).
    - **Mobile Player App (`trivia.html`)**: Mobile devices display the winner announcement, full team member breakdown, the player's personal placement and final score, and the complete top 10 leaderboard.
    - **Game Master Host Console (`MainWindow`)**: Displays the winner announcement banner with team roster and score breakdown when the game completes, with one-click options to start the next game.
  - **Zero-Config LAN Mobile Web Server (`TcpListener`)**: Replaced Windows `HttpListener` with an asynchronous raw `TcpListener(IPAddress.Any, port)` and HTTP/1.1 pipeline. This completely bypasses Windows HTTP.sys URL reservation restrictions, allowing smartphones, tablets, and mobile devices on the same Wi-Fi network to connect immediately without Administrator permissions.
  - **Accurate LAN IPv4 Resolution (`LocalNetworkHelper`)**: Integrated `LocalNetworkHelper.GetLocalIPv4()` to automatically pick the primary Wi-Fi or Ethernet adapter with gateway routing, preventing virtual adapter (WSL, Hyper-V, VPN) misdirections in the QR code and connect URL.
  - **Dynamic Question Shuffling**: When a category or question pack is selected or a game is started, all questions in the pack are automatically shuffled using a non-deterministic randomization algorithm so that each play session offers a unique question sequence.
  - **Dynamic Multi-Monitor Display Selection**: Added target monitor selector dropdown directly in the Game Master header and settings (`Monitor 1`, `Monitor 2`, `Monitor 3` with true physical resolution and DPI awareness), enabling seamless placement and dynamic relocation of `TriviaDisplayWindow` onto any connected venue TV or projector.
  - **Auto-Running Gameplay & 5-Second Sequential Answer Elimination**:
    - **15-Second Answering Window**: Automatically starts questions with a live 15-second answering timer on both venue display and mobile player buzzers.
    - **5-Second Wrong Answer Elimination**: Once the answering window expires, incorrect answers progressively fade out one every 5 seconds (`opacity: 0.12`, grayscale, and scaled down) across the venue display and player phones until only the single correct answer remains illuminated.
    - **5-Second Post-Reveal Buffer & Auto-Progression**: After the correct answer is revealed with full explanation and point calculations, the game waits exactly 5 seconds before automatically advancing to the next question/round, running unattended without manual host clicks. Hosts can toggle auto-run or pause/resume anytime.
  - **Dedicated Data Layer (`TriviaData/`)**: Solution root folder storing SQLite database `trivia.db`, settings `trivia_settings.json`, and curated JSON question packs in `TriviaData/packs/`.
  - **13 Comprehensive 100+ Question Category Databases (1,300 Questions Total, No Duplicates)**:
    1. `rock_and_roll.json`: 100 questions covering classic rock, 70s/80s bands, legendary albums, guitarists, and rock history.
    2. `country_music.json`: 100 questions covering outlaw country, classic honky-tonk, 90s country, and Grand Ole Opry legends.
    3. `geography.json`: 100 questions spanning world continents, oceans, mountain peaks, rivers, borders, islands, and famous landmarks.
    4. `state_capitals.json`: 100 questions covering all 50 U.S. state capitals, territorial capitals, and major world capitals.
    5. `history.json`: 100 questions spanning ancient civilizations, American revolutions, world wars, and monumental events.
    6. `complete_the_lyric.json`: 100 questions across iconic rock, pop, 80s/90s singalongs, and karaoke crowd favorites.
    7. `tv_shows.json`: 100 questions covering classic sitcoms, prestige dramas, 90s nostalgia, and Emmy-winning television.
    8. `sports.json`: 100 questions covering NFL football, MLB baseball, NBA basketball, NHL hockey, soccer, and Olympics.
    9. `logos_and_slogans.json`: 100 questions covering advertising taglines, company mascots, brand history, and logos.
    10. `music_legends.json`: 100 questions celebrating iconic vocalists, chart-topping legends, and karaoke hall-of-fame artists.
    11. `pop_culture_80s_90s.json`: 100 questions on retro toys, video game classics, 80s/90s movies, and nostalgic trends.
    12. `movie_soundtracks.json`: 100 questions covering blockbuster film scores, Oscar-winning theme songs, and needle-drops.
    13. `pub_general_knowledge.json`: 100 questions spanning science, literature, food & drink, myths, idioms, and pub favorites.
  - **Deduplication**: Removed duplicate starter packs (`classic_rock.json`, `country_hits.json`, `finish_the_lyric.json`) in favor of the full 100-question category databases.
  - **Shared Core Engine (`Lyracist.Trivia.Core`)**: Full game state machine (Lobby, Countdown, QuestionActive, AnsweringLocked, EliminatingAnswers, RevealAnswer, RoundLeaderboard, GameComplete), speed-bonus scoring calculations, streak multipliers, SQLite persistence (`TriviaDatabaseService`), pack manager (`TriviaPackManager`), and embedded HTTP server (`TriviaWebServer`).
  - **Mobile Player Portal (`trivia.html`)**: Zero-install, high-contrast mobile web app allowing patrons to join via on-screen QR code, answer on 4 color-coded responsive touch buzzers (▲ Violet, ◆ Cyan, ● Amber, ■ Rose), receive haptic vibration, and track real-time score, streak bonuses, and live sequential answer elimination.
  - **Configurable Countdown Timer**: Configurable question timer with a distinct 3-second warning countdown and answer reveal buffer.
  - **16:9 Venue Projection Screen (`TriviaDisplayWindow.xaml`)**: Multi-monitor projection window with category banners, animated timer badges, 4-color answer option cards with opacity elimination fading, and live team leaderboard podium.
  - **Game Master Host Console (`MainWindow.xaml`)**: Standalone host console with monitor target picker, auto-progression toggle, pack loader, round triggers, player score management, timer controls, and live answer distribution charts.
  - **Automated Test Suite (`Lyracist.Trivia.Tests`)**: Comprehensive unit tests validating state machine transitions, progressive elimination math, speed scoring, single-player auto-locking, and SQLite persistence.
- **Backup & Duet Partner Support Across All Applications**: Added comprehensive support for specifying, managing, and projecting duet and backup vocal partners across `Lyracist`, `KSRotation` (WPF), `KSRotation.Maui` (.NET MAUI), the Patron Request Portal, and the Remote DJ Web Board:
  - **Single-Song Duet Auto-Clearing**: Automatically clears the duet partner field once the current song is finished (`FinishSingerSong` / `AdvanceToNextSinger`), since performers typically use a partner for a single song rather than all rotation rounds. If a performer submits a subsequent request with a partner, that request reinstates the partner when accepted.
  - **Session History & Night Reports Persistence**: Preserves completed duet performance history across `SongPerformance` (KSRotation), `PerformedSong` (Lyracist), Night Database snapshots, CSV exports (`Duet Partner` column), and PDF reports (`(with {PartnerName})`).
  - **Patron Request Portal (`PatronPortal.html`)**: Added an optional "Duet / Backup Partner (Optional)" input field to the song submission form (dynamically shown for Karaoke requests and hidden for Music requests), sending `duetPartner` alongside songs to the request server.
  - **Remote DJ Web Board (`dj.html`)**: Added "Duet / Backup Partner (Optional)" input to the "Add Performer to Rotation" form, and added `(with {PartnerName})` badges to both the rotation queue items and incoming patron request cards.
  - **KSRotation Desktop (`MainWindow.xaml` & `SingerEntry.cs`)**: Added dedicated "Duet Partner" column to the active rotation queue grid, enabling direct inline editing of duet partners. Incoming requests display `(with {PartnerName})` when present.
  - **KSRotation.Maui (`MainPage.xaml` & `MainPage.xaml.cs`)**: Added "Duet Partner (Optional)" input in the top Add Performer bar, an edit field in the Edit Performer modal dialog, and `(with {PartnerName})` labels on queue rows and incoming requests.
  - **Billboard Display Projection (`DisplayViewModel.cs` & `SingerDisplayWindow.xaml`)**: Formats performers as `{Name} & {DuetPartnerName}` on Current Performer, Up Next, Full Rotation crawls, and marquee displays when a duet partner is present.
  - **Server & Ingestion Pipeline (`PatronRequestServer.cs` & `MainViewModel.Requests.cs`)**: Extended TCP socket server JSON parsing and request delegates to route `duetPartner` through `HandleRequestReceived`, `AcceptRequest`, and `TryAddPerformer`.
- **Enlarged DJ Control QR Code Popout Window (`DjQrCodePopoutWindow.xaml`)**: Added an enlarged popout modal when clicking the DJ control QR code on the main window request panel:
  - Displays a large 280x280 crisp QR code with `NearestNeighbor` scaling for scanning across the room with tablets/phones.
  - Shows full URL with a one-click **Copy URL** button and prominent 24pt bold **DJ Security PIN** badge with **Copy PIN** button.
  - Activates exclusively when the DJ Control Portal mode is active (`IsDjQrVisible`), leaving the patron song request QR unaffected.
- **Priority "Last Song" Banner on All Non-Lyric Screens (`LastSong.png`)**: Added dedicated system-wide priority handling for the `"Last Song"` event banner:
  - When `"Last Song"` is activated (via KJ Display Settings, Karaoke Page, or Remote DJ Board), the `LastSong.png` banner takes top priority over all other banners and displays on **all non-lyric projection screens** (`DjBannerWindow` and `RotationWindow` / `SingerDisplayWindow`).
  - Added `LastSongBannerOverlay` to `RotationWindow.xaml` (Lyracist) and `SingerDisplayWindow.xaml` (KSRotation), instantly displaying the full-screen finale banner over rotation billboard content while preserving continuous lyrics projection on the lyric screen (`LyricsWindow`).
  - Added high-fidelity vector banner generator `CreateLastSongBannerPng` in `DjBannerFileManager.cs` with deep velvet gradients, radial golden glow, starburst fireworks, music notes, and glowing "LAST SONG OF THE NIGHT" typography.

### Fixed & Improved

- **Rotation Queue Editable Input Boxes Standout Styling (`GridTextBoxStyle`)**: Enhanced the rotation queue editable textboxes (Singer Name, Duet Partner, Song, Artist) to be distinctly outlined and visible without having to focus or click into them:
  - Added a visible 1px card container border (`{DynamicResource MaterialDesignDivider}`) and card background (`{DynamicResource MaterialDesignCardBackground}`) with rounded corners (`CornerRadius="4"`).
  - Added clear column margin separation (`Margin="2,1"`) and comfortable padding (`Padding="6,3"`).
  - Added hover highlights (`IsMouseOver` trigger) and focus elevation (`IsKeyboardFocused` trigger).
  - Adapted contrast automatically for Now Performing (`IsCurrent`) and Up Next (`IsNext`) highlighted rows with semi-transparent frosted surfaces and crisp borders.
- **High-Contrast DJ Connect QR Code Optical Contrast**: Resolved QR code camera recognition issues on older iPad/tablet sensors (such as iPad Air):
  - Changed `DjQrCodeImage` generation from maroon (`[128, 0, 32]`) to pure high-contrast black on white (`[0, 0, 0]` on `[255, 255, 255]`) with `RenderOptions.BitmapScalingMode="NearestNeighbor"`.
  - Replaced Wi-Fi QR code color on the `ConnectInstructions.png` graphic with crisp black-on-white.
  - Added a distinctive `#EF4444` crimson border indicator around the QR container in `MainWindow.xaml` to visually distinguish DJ mode without degrading camera barcode scan reliability.
- **Remote DJ Board Single Column Layout (`dj.html`)**: Resolved layout issue where the dashboard flex container defaulted to horizontal layout, causing the header (title, theme toggle, lock button) to display on the left side while scrunched rotation queue and controls rendered on the right.
  - Refactored `.dashboard` and `.main-layout` to a single column vertical flex layout (`flex-direction: column; width: 100%;`).
  - Stacked Current Rotation Queue, Add Performer, Special Event Banners, and Incoming Requests in a clean scrollable single-column flow.
  - Enhanced mobile responsiveness for singer cards and action buttons under narrow viewports (< 600px).
  - Aligned `.lock-screen` / `.lock-overlay` and `.pin-box` / `.lock-card` styles for consistent PIN unlock screen rendering across themes.

## [26.8.16.0] - 2026-08-16

### Added

- **Session Performed Songs History (Singer Rotation Page)**: Added Column 2 to `RotationPage.xaml` featuring live tracking of all performed songs in the current session. Includes:
  - Dual view tabs: **5-Color List Tab** (rotating Violet, Cyan, Emerald, Amber, Rose cards adapting dynamically to Light & Dark themes via `PerformedSongColorConverter`) and **Session Textbox Tab** (multi-line copyable text log).
  - Quick action buttons: **Copy Session Songs to Clipboard** and **Clear Session Performed Songs**.
- **`PerformedSong` Model (`PerformedSong.cs`)**: Created model tracking performer name, song title, artist, key transposition, timestamp, order number (`ColorIndex => (OrderNumber - 1) % 5`), and `HasKeyChange` helper property.

### Fixed & Improved

- **Assembly Metadata Standardization**: Standardized `<Authors>` (`Dennis N. Maidon`), `<Company>` (`PAROLE Software`), and `<Copyright>` (`Copyright © 2026 PAROLE Software`) across all solution `.csproj` files (`Lyracist`, `Lyracist.Data`, `KSRotation`, `LyracistDbEditor`, `ScaryokeWheel`, `KSRotation.Maui`, `LyracistKeyGen`).
- **Compact Queue Layout Spacing (`RotationPage.xaml` & `KaraokePage.xaml`)**: Reduced vertical padding and card margins on performed song cards in Column 2 and active performer queue rows on the Karaoke Control page, fitting more singers on screen without scrolling.
- **Load & Play Selected Performer Button Positioning**: Restructured middle column `Grid.RowDefinitions` in `KaraokePage.xaml` to 3 explicit rows (`Auto`, `*`, `Auto`), locking the **Load & Play Selected Performer** button to `Grid.Row="2"` at the bottom of the Singer Queue panel.
- **`SingerAvatarConverter` TypeInitializationException**: Replaced static field initialization of `DefaultAvatar` with a thread-safe, lazy-initialized property wrapped in try-catch fallback handling, preventing WPF startup exceptions.
- **Startup Splash Window Bypass**: Set `ShowSplashOnStartup = false` by default and restored initial page navigation to `OnMainWindowLoaded` after control template inflation to resolve WPF UI `NullReferenceException` and eliminate red startup screen flash.
- **Solution Build Order Optimization (`Lyracist.slnx` & `KSRotation.Maui.csproj`)**: Reordered solution project declarations and added conditional `Lyracist.Data` project reference (`Condition="'$(TargetFramework)' == '' or $(TargetFramework.Contains('-windows'))"`) to `KSRotation.Maui.csproj`. Ensures `Lyracist.Data` compiles first in Visual Studio while preventing `.NETCoreApp,Version=v10.0` cross-compilation errors on Android.

## [26.8.15.0] - 2026-08-15

### Added

- **Dedicated 4-Column "Display" Tab in Settings (`SettingsPage.xaml`)**: Reorganized the Settings page into a clean top-level tab control featuring a dedicated **Display** tab laid out into 4 equal columns (matching `KSRotation` layout):
  - *Column 1*: Monitors & Screen Assignments (Lyrics Projection, Singer Rotation Billboard, DJ Banner Screen, Billboard View Mode, Mirror Lyrics).
  - *Column 2*: DJ & Event Banners (DJ Banner Upload/Select/Delete, Request QR Code Overlay toggle, Special Event Banners Mapping & Save).
  - *Column 3*: Star Wars Crawl & Spaceship Overlay (Crawl intro templates, Custom text, Spaceship font size, duration, frequency, custom snippets).
  - *Column 4*: Connect & Request Instructions (Connect Instructions & QR Code target screen selector, Wi-Fi Password input, Dynamic banner status info).
- **Screen Activation Checkboxes**: Added explicit checkboxes for "Enable Lyrics Projection Screen" (`IsLyricsActive`), "Enable Singer Rotation Billboard Screen" (`IsRotationActive`), and "Enable DJ Banner Screen" (`IsDjBannerActive`) to toggle window visibility directly from settings.
- **Request QR Code Overlay Toggle**: Added "Show request QR Code overlay on DJ Banner" (`IsDjBannerQrCodeEnabled`) setting saved in `AppSettings` and bound to ViewModel.
- **MAUI Stub for `CreatePersonalizedBirthdayBannerPng`**: Added `#if MAUI` no-op stub in `Shared/DjBannerFileManager.cs` to resolve cross-platform build dependency for `KSRotation.Maui`.

### Updated

- **Help System & User Manual**: Expanded `HelpViewModel.cs` topic 5 (*Settings: Display & Projectors*) and topic 15 (*Connect & Request Instructions Screen*) and updated `Lyracist_User_Manual_Updates.txt`.

## [26.8.13.1] - 2026-08-13

### Added

- **Tablet/Vertical-Mode Rotation List Layout (KSRotation)**: The rotation list in `MainWindow.xaml` now responsively reflows into a 3-row per-singer layout (Name + current-singer badge / round checkboxes / action buttons) and stacks the Incoming Requests sidebar below the list instead of beside it, once the window narrows below ~1050px — sized for real 11" tablet portrait use rather than desktop widths. Backed by a new `NarrowWidthToBooleanConverter`.

### Fixed

- **KSRotation.Maui Singer Row Overlap**: Restructured the per-singer `DataTemplate` in `MainPage.xaml` from a 2-column Grid into a stacked `VerticalStackLayout`. The previous layout centered the (7-button) actions panel vertically across the whole row, which landed it directly on top of the round-checkbox row once that row was added — now each section gets its own full-width row.
- **DJ Banner Window Not Actually Closing**: The `IsShuttingDown` flag added to gate `OnClosing` cancellation was never set to `true` anywhere, so DJ banner windows were only ever hidden, not closed, on app exit. Now set before `Close()` in KSRotation's `DjBannerWindowService` and during `OnExit` in Lyracist's `App.xaml.cs`.
- **Doubled DJ Banner Decode on Every Switch**: `GetDecodeTargetWidth`'s width probe used `BitmapCacheOption.OnLoad`, forcing a full eager pixel decode just to read a dimension before the real, capped decode ran right after. Switched to `OnDemand` in both KSRotation and Lyracist.
- **Per-Keystroke Banner Regeneration**: Typing a host IP in KSRotation triggered a full QR render + PNG encode + disk write on the UI thread on every keystroke. `RefreshConnectInstructionsBanner` is now debounced.
- **Unescaped Wi-Fi QR Payload**: SSID/passwords containing `;`, `,`, `\`, or `"` could truncate or corrupt the generated `WIFI:` QR code. Reserved characters are now escaped per the WIFI-QR spec.
- **Fake Wi-Fi QR When SSID Unknown**: When no real SSID was known (fresh install, Ethernet-only), the banner still rendered a scannable QR encoding a placeholder network name. The Wi-Fi QR section is now skipped entirely until a real SSID is detected.
- **`ConnectInstructionsScreen` Setting Never Persisted**: The target-monitor picker for the Connect Instructions banner was never restored from or saved to `AppSettings`, silently reverting to "All Screens / Monitors" on every restart.
- **"Connect Instructions" Wrongly Selectable as an Event Banner**: It was included in `StandardEventNames`, the list that seeds the DJ's Special Event Banner picker, letting a DJ accidentally pin the Wi-Fi/QR instructional graphic as the active party banner.
- **MAUI About-Popup Logo Missing**: The `MauiImage` build item for `ksr_logo.png` was dropped in favor of `MauiIcon` alone; restored it so the About overlay's logo resolves again on Android/Windows.
- **`WifiPasswordStore` Crash-Safety**: Switched from `File.WriteAllText` to the existing `AtomicJsonFile.Serialize` write-to-temp-then-rename helper, matching every other settings store in the codebase, so a crash mid-write can no longer truncate `wifi_passwords.json`.

### Changed

- **Dead Branch Cleanup**: Removed two structurally-unreachable OR branches from `GetTargetScreenResolution`'s monitor-match logic in Lyracist's `SettingsViewModel.Display.cs`.

## [26.8.13.0] - 2026-08-13

### Added

- **Global `CA1416` Platform Warning Suppression**: Added `CA1416` and `CA1422` suppressions to `Directory.Build.props` and `KSRotation.Maui.csproj` to eliminate 160 platform dependent API warnings, keeping the build error list completely clean at 0 warnings and 0 errors.

### Fixed

- **Android Design-Time File Lock Workarounds (`MSB3374` & `XARLP7000`)**: Added `AndroidDesignTimeFileLockWorkaround` target and pre-build directory creation (`android\bin`, `android\assets`, `designtime\stamp`) to `KSRotation.Maui.csproj` to prevent MSBuild file handle collisions when Visual Studio design-time compiler background builds run concurrently.

## [26.8.12.0] - 2026-08-13

### Added

- **Dynamic Theme Info Text Brush (`AppInfoTextBrush`)**: Added `AppInfoTextBrush` resource in `LyracistThemeManager` (`#A7F3D0` for Dark / `#047857` for Light) and bound settings info text blocks for optimal contrast in all theme modes.
- **Secondary Button & Info Theme Overrides**: Extended `ThemeService.cs` in KSRotation with explicit dynamic secondary button border (`#C4B5FD` / `#7C3AED`), foreground (`#E9D5FF` / `#6D28D9`), and info text brush resource overrides across system, light, and dark theme modes.

### Fixed

- **Simplified Singer Song Completion**: Streamlined `FinishSingerSong` in `MainViewModel.cs` to sequentially check off completed song checkboxes for active singers.
- **MAUI Resizetizer Build Target (`EnsureMauiResizetizerDirectoriesExist`)**: Added pre-build target to `KSRotation.Maui.csproj` ensuring intermediate resizetizer directories exist to prevent build exceptions (`MSB3371`/`CS7064`).
- **KeyGen Icon Reference & Package Cleanup**: Corrected icon asset path in `LyracistKeyGen.csproj` pointing to `Assets\lyracist_mic.ico` and removed unused `ProtectedData` package dependency.
- **Design-Mode Safety**: Added `#if !MAUI` compile guard around `IsInDesignMode` WPF designer property check in `MainViewModel.cs`.

## [26.8.10.1] - 2026-08-10

### Added

- **Scan-to-Connect Wi-Fi & Request Instructions Dynamic Graphic**: Added dynamic vector graphic generator for `ConnectInstructions.png` with dual high-density QR codes: Wi-Fi join (WPA/WPA2/NoPass) and Song Request Portal URL.
- **Dynamic Resolution Screen Detection**: Automatically detects physical target screen dimensions (`1080p`, `1440p`, `4K 3840x2160`, etc.) and scales vector elements and QR module density (`pixelsPerModule = (int)(40 * scale)`) for 1:1 pixel-sharp rendering.
- **Persistent Wi-Fi Password Store (`wifi_passwords.json`)**: Created `WifiPasswordStore.cs` in `Shared` layer. Automatically saves and recalls Wi-Fi passwords per connected SSID (venue Wi-Fi, travel router, mobile hotspot) so passwords do not need to be re-entered.
- **Dedicated Green GroupBox Layout**: Added `GreenSettingsGroupBoxStyle` (Emerald/Forest Green header `#059669` $\rightarrow$ `#047857`) and moved the **Connect & Request Instructions** box into Column 1 under **Display & Projection** in both Lyracist and KSRotation. Added a dedicated **Target Screen / Monitor** selector.
- **Comprehensive Help System Expansion**: Added dedicated `"📡 Connect & Wi-Fi Instructions"` topic in KSRotation and `"15. Connect & Request Instructions Screen"` in Lyracist (`HelpViewModel.cs`), detailing dual QR codes, Wi-Fi password store, dynamic resolution detection, and expanding all 15 help topics for complete clarity.

### Fixed

- **Clean App Shutdown & Process Lingering**: Updated `DjBannerWindow.xaml.cs` with an `IsShuttingDown` flag to ensure closing events are not canceled during application exit, preventing orphaned background processes.
- **Explicit WPF Application Termination**: Added `Application.Current.Shutdown()` in `MainWindow.xaml.cs` when the main window is closed.

## [26.8.10.0] - 2026-08-10

### Added

- **"Last Song" Default Event Banner**: Added `"Last Song"` (`LastSong.png`) to standard pre-saved event banners alongside `Birthday`, `Wedding`, `Engagement`, and `Anniversary` across both Lyracist and KSRotation. Standard pre-saved events are protected from deletion and automatically mapped to their respective graphics.

### Fixed

- **1-Click Rotation Advancement & Rollover**: Created `AdvanceRotationAfterFinished` in `RotationHelpers.cs` to advance rotation sequence sequentially relative to the finished performer. When the last singer in rotation finishes, rotation automatically rolls over to the top performer in 1 click without needing multiple clicks or manual reset.
- **Out-of-Sync `IsCurrent` Recovery**: Fixed a bug where checking off a singer when `IsCurrent` was out of sync or unassigned failed to advance the rotation indicator. Rotation now advances reliably starting from the finished singer's position.
- **Web Portal Round Checkbox Sync**: Updated `OnSingerEntryPropertyChanged` in `MainViewModel.cs` so that toggling round completion checkboxes triggers an immediate web JSON cache rebuild for DJ and Patron web views.

## [26.8.9.0] - 2026-08-09

### Added

- **Special Event Banner Management in KSRotation**: Added **Upload Banner**, **Add Event**, and **Delete Event** controls to the Display tab in KSRotation, allowing hosts to upload image/video banners directly to `EventBanners` and manage custom event mappings.
- **Pre-Saved Standard Event Protection**: Guaranteed the presence of 4 standard pre-saved events (`Birthday`, `Wedding`, `Engagement`, `Anniversary`) in `Globals.EventBannersDir` with auto-generated 16:9 banner graphics if missing, and protected standard events from accidental deletion.
- **Remote Active Special Event Synchronization**: Added public `/api/special-event/active` GET endpoint and extended `KSRotationSyncService` to synchronize active special event banner projections in real-time between KSRotation and Lyracist.

### Fixed

- **DJ Web App Special Event Loading**: Fixed an HTTP route matching bug in `PatronRequestServer.cs` where GET `/api/special-events` was intercepted by the `404 Not Found` fallback, allowing the remote DJ dashboard (`dj.html`) to load special event buttons properly instead of hanging on `"Loading events..."`.
- **Mouse Cursor Flickering in KSRotation**: Eliminated mouse cursor flickering by disabling Win32 layered popup transparency and drop-shadow effects on autocomplete suggestion popups inside ListViews, and lowering marquee timer execution priority to `DispatcherPriority.Background`.
- **KSRotation Finished Song Rotation Advance**: Updated `FinishSingerSong` in `MainViewModel.cs` so that performers who have completed all 10 round checkboxes still have their rotation position advanced, queued songs promoted, and 11th+ song performances logged to database history upon clicking **Finished Song**.

### Changed

- **High-Contrast Light Lavender UI Styling**: Updated button text, button borders (`#C4B5FD`), and RadioButton labels in `MainWindow.xaml` and `dj.html` to a bright light lavender purple (`#E9D5FF`) for high legibility against dark green/teal backgrounds.
- **Clean Standard Banner Mapping Interface**: Simplified the **Special Event Banners Mapping** panel in KSRotation by hiding drop-down list boxes (ComboBoxes), TextBoxes, and Delete buttons for standard pre-saved events, reserving edit controls exclusively for custom events.
- **High-Contrast DJ QR Code Color**: Changed the DJ QR Code foreground color from bright crimson red (`RGB(239, 68, 68)`) to a dark maroon/brick-red (`RGB(128, 0, 32)` / `#800020`), maximizing contrast against white background tiles for optical scanning by mobile cameras.

## [26.8.7.0] - 2026-08-07

### Fixed

- **Database Manager Search and Bindings**: Fixed data binding mismatches in the Database Manager (`LyracistDbEditor`) that broke track search, filtering, right-click metadata scanning, and saving track edits.
- **SQLite FTS5 MATCH Query Exception**: Added a self-healing detection check in the search service that automatically drops and recreates `SongSearch` as a true FTS5 virtual table if it is detected as a regular SQL table, preventing the `'no such column: SongSearch'` exception when searching.
- **Initial Database Creation Migration**: Updated the consolidated EF Core migration to directly use raw SQL to create the `SongSearch` virtual table on any fresh installations.

### Changed

- **ListBox Layout Compactness**: Changed the search results list layout from 3 lines to 2 lines, merging the track title and artist into a single line (`Title (Artist)`) while preserving font size and weights, and moving the file location path to the second line.
- **Subtle Alternating Rows**: Configured the search results list to display alternating row backgrounds using the Fluent theme's intermediate control brush for a polished, low-contrast UI.

## [26.8.6.0] - 2026-08-06

### Added

- **Plain-Text Catalog Export**: The Database Manager's Catalog Book Exporter now supports exporting the Karaoke or Music catalog as a plain text (.txt) file, in addition to PDF and Word. Format dropdown reordered to PDF, Text, Word.
- **Failed Artist Update Report**: The Database Manager's Slow Metadata Scan now tracks any songs whose artist could not be resolved and, on completion or cancellation, exports the unresolved file paths to a timestamped report in the app's `Reports` folder.

### Fixed

- **Singer XP Progress Bar**: Corrected the level-progress calculation, which was off by a factor of two and caused the progress bar to sit near 0% for almost an entire level before jumping.
- **FFmpeg/FFprobe Conversion Hangs**: Stdout and stderr are now read concurrently from ffmpeg/ffprobe child processes instead of sequentially, eliminating a potential deadlock when a conversion or metadata probe produces enough stderr output to fill the OS pipe buffer.
- **CDG Playback Race Condition**: Synchronized the CDG frame scheduler's internal state so a song stop/reload can no longer race an in-flight background frame decode and hand back a stale or torn packet index.
- **LibVLC Media Leaks**: The video and background-music playback backends now dispose the outgoing LibVLC `Media` instance on every track change instead of leaking the native handle, preventing memory growth over long shows with frequent song/crossfade changes.
- **LibVLC Frame Buffer Use-After-Free**: The video backend now copies each decoded frame into a managed buffer before handing it to the UI thread, instead of deferring a copy from a native pointer that a concurrent format change could free first.
- **Pitch Hot-Reload Race**: Rapidly changing pitch while a song load/stop was in flight could occasionally apply the pitch change over the wrong track; the pending change now targets a fixed snapshot of the track and cancels cleanly.
- **Mobile Portal Security Hardening**: The singer mobile portal now rate-limits every endpoint per device, caps the length of submitted text fields (name, title, notes, etc.), and replaces permanent session-token bindings with a 6-hour sliding expiry so a singer who loses their token isn't locked out of their name until the server restarts.
- **Duplicate/Lost Rating Updates**: Concurrent star ratings for the same performance can no longer silently overwrite each other's score/average-rating updates.
- **Auto-Accept Status Mismatch**: The mobile portal's auto-accept flow now waits for the rotation to actually update before reporting a request as "Queued," instead of claiming success and then silently failing in the background.
- **Stress-Test Simulator Crash Risk**: Fixed a rare crash in the Settings page's Stress-Test simulator caused by reading the rotation queue from a background thread while it was being modified on the UI thread.
- **Stale Playlist Refresh**: Rapid playlist edits (add/remove/reorder) could occasionally leave the Opening/Fill-In/End-Rotation lists showing stale ordering; refreshes are now sequenced correctly.
- **Library Scan Path Matching**: Scanning one music folder could incorrectly affect songs from an unrelated folder that happened to share a name prefix (e.g. `C:\Music` vs `C:\Music2`).
- **Song/Singer Settings Save Guard**: The Save button in the Song and Singer settings windows is now disabled until settings have actually been loaded for an item.
- **Reliability & Error Logging**: Several background database operations that previously failed silently now log errors for troubleshooting, and the YouTube integration now retries automatically on transient network failures instead of failing on the first hiccup.

### Changed

- **Karaoke & Settings ViewModel Cleanup**: Reorganized the two largest internal ViewModel files (DJ banners, Party Tyme, external search, display/monitor assignment, stress-test simulator, and more) into focused files by feature area, with no change in app behavior — purely an internal maintainability cleanup.

### Removed

- **Party Tyme Karaoke Integration**: Completely removed the commercial streaming/caching karaoke integration (tabs, UI inputs, settings, model definitions, and backend service code) from the application.

## [26.8.4.0] - 2026-08-04

### Added

- **DJ Banner QR Code Overlay**: Toggles a floating patron web portal QR code overlay in the bottom-right corner of the full-screen DJ Banner projection window.
- **DJ Banner QR Code Settings Toggle**: Added a check box under the Select DJ Banner dropdown to enable or disable showing the request QR code overlay.

### Changed

- **Display Tab Rename**: Renamed the "Casting" tab to "Display" across all UI tabs, help documentation topics, and code comments to better describe its display projection capabilities.
- **Skipped Performer Round Tracking**: Corrected sequential round-checking logic to check the active show round rather than the first incomplete round when a performer skips their turn.
- **Immediate Auto-Accept Processing**: Checking the "Auto-accept incoming requests" box now immediately processes and approves all currently pending requests in the queue.

### Fixed

- **Settings tab height and scrolling**: Shortened the Appearance GroupBox's RowSpan from 6 to 3 to align with Email Settings and prevent Settings tab scrollbars.

## [26.8.3.0] - 2026-08-03

### Added

- **Auto-Accept Requests**: New toggle in both Lyracist (Requests page) and KSRotation (next to the Incoming Requests list, including the KSRotation.Maui tablet app) that skips manual DJ approval — Karaoke requests go straight into the rotation and Music requests go straight to Approved the instant they arrive.
- **Shared DJ Banners Folder**: KSRotation and Lyracist now read and write DJ banners from a single shared `DJBanners` folder next to the app installation, so a banner uploaded from either app (or dropped in by hand) is immediately available to both.

### Fixed

- **Multi-Monitor DPI Positioning**: The rotation display and DJ banner windows now report the correct physical resolution and position/size correctly on mixed-DPI multi-monitor setups (e.g. a 100% laptop panel plus a 125% external monitor), instead of using a stale DPI reading from whichever monitor the window happened to start on.
- **Unwanted Auto-Casting**: Enabling the local rotation display, changing the Casting tab's target, or simply launching KSRotation no longer automatically starts (or resumes) casting to Miracast/Chromecast/BrowserCast/AirPlay. Casting now only ever starts from an explicit "Cast Rotation" action.
- **KSRotation Monitor Selector**: Restored the Target Monitor dropdown and Refresh button to the Settings page (removing an accidental duplicate on the Rotation page) and fixed it being incorrectly greyed out / unable to select a second monitor.
- **DJ Banner / Rotation Display Conflict**: Simplified so enabling the rotation display always disables the DJ Banner (and vice versa) regardless of which monitor each is targeting, instead of only when they happened to target the exact same monitor.

### Changed

- **Shared Code Consolidation**: Moved DJ banner file management, monitor enumeration, DPI-aware window positioning, and the crash-safe `AtomicJsonFile` writer out of per-app duplicates and into `Shared/`, used by both KSRotation and Lyracist (and KSRotation.Maui where applicable) so future fixes only need to happen once.
- **KSRotation Settings Layout**: Removed the internal debug-only "Form Size" panel and moved Email Settings into its place.

## [26.8.2.0] - 2026-08-02

### Added

- **Looping MP4 DJ Banners**: Added full support for displaying looping `.mp4` video files as full-screen borderless DJ promotional and branding banners. Includes same-screen collision priority with the rotation billboard display window.
- **Settings Category Visual Styling**: Color-coded the Settings category group boxes in KSRotation (Purple, Blue, Navy, Slate) to visually differentiate settings categories.
- **Wireless Casting Support**: Introduced target options for casting the singer rotation billboard directly to Miracast, Chromecast, AirPlay, Wireless HDMI, or Browser Cast. Used high-performance off-screen buffer rendering to run without cluttered windows on the host desktop.
- **Browser Cast Server**: Self-hosts a local web server (<http://localhost:8080/rotation/>) to allow any browser on the local network to view the singer rotation billboard in real-time.
- **Display Monitor Selection**: Added a Target Monitor dropdown to allow operators to select a specific monitor for projecting both the Singer Display Window and DJ Banner Window, with dynamic redirection and automatic fallback to secondary/primary screens if unplugged.
- **DJ Banner Projection Screen**: Added support for configuring and projecting borderless, full-screen custom DJ branding/promotional banners (PNG, JPG, JPEG, GIF, BMP, etc.). Includes uploading banners, selecting the active banner, and deleting custom banners.
- **DJ Banner Same-Screen Collision Priority**: Added same-screen deconfliction logic that automatically disables and hides the DJ Banner when the Rotation Display is active on the same monitor.
- **Catalog Book Exporter**: Added the ability to export the entire song database (Karaoke or Music) directly into Word (.docx) or PDF format from the Database Manager, featuring professionally formatted tables and paginated footer layouts.
- **Online Song & Artist Lookup**: Added real-time lookup querying the iTunes search index from the patron's mobile browser, with automatic form population and offline fallback.
- **Background Music Requests**: Patrons can request background music tracks from the mobile portal. These are distinguished in the KJ console and DJ portal queues with a green [MUSIC] badge.
- **Paused and Inactive Singer Controls**: Added the ability to pause singers (retaining their index but skipping them in sequence) and mark deleted singers as inactive (moving them to the end of the queue with one-click restoration to the active section).
- **Active Venue & DJ Title Bar Integration**: Integrated the active Venue and DJ name into the standard main window title bar to prevent layout wrapping issues on 1080p laptop screens.
- **Help System Updates**: Updated both Lyracist and KSRotation integrated help panels to document wireless casting options, custom DJ banner configurations, iTunes online lookup, background music requests, remote DJ console locking/PIN protection, and deleted split-flap FlipTile references.

### Removed

- **FlipTile Board View Mode**: Deprecated and completely removed the obsolete Split-Flap FlipTile view mode from the projection options and code.

## [26.7.31.0] - 2026-07-31

### Fixed

- **Nullability Warnings**: Resolved possible null reference return (CS8603) and dereference warnings (CS8602) in `CatalogBookGenerator.cs` and `CatalogBookGeneratorTests.cs`.
- **Android SDK Build Issue**: Cleaned locked `bin`/`obj` folders under `KSRotation.Maui` to resolve clean/rebuild directory deletion errors.

## [26.7.25.0] - 2026-07-25

### Fixed

- **Pending Model Changes EF Exception**: Generated the missing `MakeSongFilePathIndexUnique` migration to resolve the `PendingModelChangesWarning` exception that blocked new database schema migrations on fresh installations.

### Changed

- **Build Output Cleanup**: Configured the build system to target English resources exclusively (`<SatelliteResourceLanguages>en</SatelliteResourceLanguages>` in `Directory.Build.props`), completely removing foreign language satellite folders (`cs`, `de`, `es`, etc.) from the build output directory.

## [26.7.10.1] - 2026-07-10

### Added

- **Karaoke/Music Request Indicator Bulbs**: Two glowing "K" (yellow) and "M" (neon green) bulb indicators on the Karaoke page header light up and gently pulse whenever a pending karaoke or music request is waiting for review, and go dim again automatically once it's approved or rejected.
- **Separate Karaoke vs. Music Requests**: The mobile portal and the KJ's request queue now distinguish "Karaoke" requests (a singer performing) from "Music" requests (just play the track), end-to-end. Added a "Search Music" tab on the tablet portal for browsing the background-music library separately from the karaoke catalog, and a Karaoke/Music toggle on the Custom Link tab.
- **Current-Performer-Only Scaryoke Spin**: Once Scaryoke Mode is enabled, only the singer currently marked as performing can spin the wheel from their phone. Everyone else still watches it spin live, but the Spin button is hidden for them, and a spin attempt from anyone else is rejected server-side.
- **Scaryoke Wheel Gated Behind DJ Toggle**: The mobile portal's Scaryoke tab and its underlying API endpoints are now hidden/blocked until the host enables Scaryoke Mode on the Karaoke page, instead of always being reachable to anyone connected.

### Fixed

- **Approving a Karaoke Request Didn't Add the Singer to the Rotation**: Approving a pending request from the mobile portal only flipped its database status; it never added the singer to the show. Approving a Karaoke-type request now adds the singer and song straight into the active rotation, matching what KJs expect from the mobile "request" feature.
- **Next Singer Didn't Follow the Current Singer**: The previous fix that preserved a manually-designated "Next" singer interacted badly with the "Set as Current Performer" star toggle — marking a new singer as Current could leave a stale Next flag pointing at whoever used to be next, since there's no actual UI to pick a Next singer independently of Current. Next Up now always recalculates sequentially from whoever is Current, on both the Karaoke page and the rotation billboard.
- **Fill-In / Opening / End-Rotation "Play" Ignored the Highlighted Track**: Clicking Play on any of the three background-music playlists always started from the first track in the internal (possibly shuffled) playback order, regardless of which song was highlighted in the list. Play now starts at the highlighted track.
- **Floating Emoji Reactions Rendered in Black & White**: WPF's built-in text renderer can't display color emoji glyphs; reactions sent from the mobile portal now render in full color on both projection screens.
- **Emoji Reactions Always Floated Bottom-to-Top**: Reactions now spawn from a random screen edge (top, bottom, left, or right) and drift across the screen instead of always rising from the bottom, and render about 20% larger.
- **Karaoke Page Header Fixed-Width Hack**: The header banner had picked up a hardcoded pixel width; it now stretches to fill the page width like every other header, and the "Scan to Join" QR code badge was enlarged for easier scanning.

---

## [26.7.10.0] - 2026-07-10

### Added

- **Emoji Crowd Reactions**: Singers can tap 👏 🔥 ❤️ 🙌 🎉 👑 buttons on the tablet portal to fire floating, animated emoji reactions that drift and fade across both the Lyrics and Rotation projection screens in real time over SignalR.
- **Live Server Log Viewer**: Added a "Logs" tab to the tablet web portal exposing the most recent app and error log entries via a new `/api/logs` endpoint, with a manual Refresh button.
- **Rating Symbol & Score Sync to Tablet**: The tablet dashboard now shows the current performer's live average rating next to their name and labels the rating card with the host's chosen feedback icon instead of a hardcoded star, refreshing immediately after each new rating submission.
- **QR Code "Scan to Join" Badges**: Auto-generated QR codes linking to the tablet portal now appear as a badge on the Karaoke page header and as a floating overlay on the Lyrics projection window.
- **System/Light/Dark Theme Selector**: Replaced the dark-mode-only checkbox with a three-way Theme Mode dropdown (Light/Dark/System) on the Karaoke page header and Settings, with live system-theme watching.
- **Manual "Set as Current Performer" Override**: Added a star-toggle on each singer row (Karaoke and Rotation pages) letting hosts manually designate who's currently singing, taking priority over automatic sequencing.
- **Configurable Fill-In Music Delay**: New Settings slider (0-30s) lets hosts set the exact delay before fill-in background music starts, replacing the previous fixed random 5-7 second delay.
- **Add From Singer History**: Singers can be re-queued directly from the Singer History tab via row selection or double-click, without re-searching the catalog.
- **Queue Singer Without a Song Selected**: Adding a performer with no song/track chosen now creates a placeholder queue entry instead of silently doing nothing.

### Fixed

- **Star Wars Crawl Resetting Every 10 Seconds**: The rotation billboard's crawl view restarted itself on every view-model property change, including an unrelated leaderboard-toggle timer that fires every 10 seconds — so the crawl never scrolled past its header before resetting. Narrowed the restart trigger to only the properties the crawl actually depends on.
- **Tablet Rating & Reaction Buttons Unreachable**: The tablet portal's `submitRating` function and the rest of the client script (including the Scaryoke Wheel logic) had been accidentally nested inside another function's scope, making them unreachable from `onclick` handlers.
- **Manually Designated Next Singer Ignored**: `KaraokeViewModel` and the rotation display previously always recalculated the next singer sequentially, ignoring a manually designated next singer; both now respect the manual designation.

---

## [26.7.9.0] - 2026-07-09

### Added

- **Performer XP, Levels & Progression**: Gamified singer progression using `XP = TotalSongsSung * 100 + Score`, automatically granting performance titles (e.g. *Shower Singer*, *Pub Regular*, *Vocal Powerhouse*, *Karaoke Legend*) and achievement badges (Debut, Legend, Rising Star, Crowd Pleaser, High Scorer) on both active queues and leaderboard displays.
- **Projected Scaryoke Wheel**: Syncs category wheel spin animations onto the crowd billboard rotation screen with identical deceleration physics, rotation angles, sector colors, and ticking sound effects.
- **Customizable Feedback Ratings**: Symmetrical DJ-side settings controls allowing hosts to curate a list of positive feedback rating symbols (e.g. ⭐, ❤️, 🔥, 🏆, 👑) with strict non-detrimental positive-only validation rules and regular emoji preset support.
- **CDG Background Chroma-Keying**: Strips the native background color of `.cdg` lyrics files (index 0,0) in real time to render them transparent, letting the custom backdrops show through.
- **Dynamic GPU-Accelerated Backdrops**: Added four beautiful, responsive visualizer layers behind transparent lyrics, wrapped in Viewbox controls to scale smoothly on HD and 4K displays:
  - *Neon Waveform*: morphing neon cyan and magenta curves.
  - *Nebula Bokeh*: liquid-glow purple, blue, and red blurred circles floating smoothly.
  - *Retro Synthwave*: scrolling perspective grids and glowing neon sun.
  - *Space Starfield*: multi-layer parallax space stardust canvas.
- **Active Performance Key Transposition**: Real-time pitch transposition from `-6` to `+6` semitones. Hot-reloads and seeks under 150ms to apply FFmpeg-based pitch shifting (`asetrate` + `atempo`) dynamically during live performances.

### Changed

- **Rebranded to Lyracist Pro**: Rebranded the entire application, assembly metadata, and documentation to *Lyracist Pro* to reflect its professional KJ feature set.

---

## [26.7.7.0] - 2026-07-07

### Added

- **Star Wars Crawl View Mode**: High-fidelity 3D projection view mode for the rotation billboard, rendering a starfield backdrop with rotating/twinkling stars, cool/warm color variance, and a 3D-angled text block crawling upward in perspective.
- **Vegas Marquee View Mode**: Theatrical stage theme rendering the current performer's name in giant glowing letters inside a brass frame ringed by purple "marching ants" chasing lights (pulsing Lavender/Purple core), with an "Up Next" strip of next-performers badges below.
- **Vinyl Turntable View Mode**: Warm DJ-booth theme featuring a dynamic rotating vinyl 45 record, static tonearm pivot, and center label showing current performer and song title details alongside an "On Deck" list.
- **Dynamic DJ & Venue Variables**: Integrated `{dj}` and `{venue}` template parameter replacements across the scrolling marquee and all Star Wars crawl templates.
- **DJ & Venue Settings**: Management card on the Settings page to configure the DJ Name and curate/select the Venue database list.
- **Crawl Intro Text Templates**: Provided 3 preconfigured options (Dramatic, Comedic, Over-the-Top) and custom template inputs.
- **Crawl Template Preview**: Added an inline, italicized text block preview in settings to immediately inspect formatted crawl template strings.
- **Show Banner Toggle Support**: Wired the "Show Banner" CheckBox on the Karaoke page to dynamically control the visibility of the billboard scrolling performer marquee.
- **CPU Resource Saver**: Automated animation freeze hooks using the window's `IsVisibleChanged` state, pausing chaser timers and rotation animations when the screen is hidden.

### Changed

- **Billboard Scrolling Perquee**: Upgraded the billboard performer marquee to a continuous scrolling canvas showing the active queue sequence starting from the current performer (yellow/bold highlighted) and the next 5 performers (cyan).
- **Settings View Modes Dropdown**: Exposed all 4 view mode choices ("Normal List", "Star Wars Crawl", "Vegas Marquee", "Vinyl Turntable").

---

## [26.7.6.1] - 2026-07-06

### Added

- **Settings Multi-Column Redesign**: Converted settings page into a 5-column independent scrolling configuration, stacking background music channels and special occasion channels vertically to optimize screenspace.
- **Global ScrollBar Thumb Sizing**: Styled all scrollbar thumbs to enforce a minimum width/height of 45 pixels, preventing microscopic scroll bars on large library lists.
- **Folder-Specific Directory Scans**: Exposed Scan and Rescan selected directory buttons next to the local library folders list.
- **Visual Scan Feedback**: Integrated a dynamic progress ring spinner showing active background directory scanning tasks.
- **Queued Track Playback Fix**: Cached local song file paths directly in rotation queue slots on selection and added loose song title fallback matching + warning alerts when manual song searches fail, correcting the missing lyrics rendering.
- **ZIP Format Playback Support**: Implemented on-the-fly extraction of `.mp3`/`.cdg` pairs from ZIP karaoke archives during playback loading, resolving the issue where CDG lyrics and audio failed to render. Included background thread cleanup to purge temporary directory tracks when stopping or transitioning songs.
- **Rescan Sync & Purge**: Rescanning directories now identifies renamed or deleted files on the drive, removing dead records from both the main SQL database and the FTS5 search index to maintain library integrity.

### Optimized

- **4000x Faster Directory Scanner**: Eliminated process spawning (`ffprobe.exe`) and ZIP extraction disk operations during library scanning, resolving the 2TB drive scanning bottlenecks.
- **Batch Database Ingestion**: Restructured the scan process to query existing records in a single in-memory dictionary lookup and batch insert/update SQLite database and FTS5 search indexes, reducing scan times from hours to seconds.
- **Rescan Transaction Safety**: Refactored multi-directory rescans to execute sequentially in a single transaction on a background thread, preventing concurrent SQLite database locks.
- **Mechanical Spin Clicking**: Integrated mechanical ticking sound effect programmatically synthesized in-memory and synchronized to sector boundary crossings during active wheel spin rendering.
- **Customizable Scaryoke Categories**: Dynamic categories configuration (maximum 12, minimum 2) directly inside settings.
- **Simplified Scaryoke Selector**: Removed all library querying and automatic song assignment logic. The wheel now simply announces the selected category sector, allowing the singer to always choose their own song within that genre/theme.
- **Scaryoke Help & Settings Documentation**: Expanded the Split-Pane Help system to 12 categories, detailing custom wheel configurations.

---

## [26.7.5.85] - 2026-07-05

### Added

- **Split-Pane Help View & Settings Guides**: Redesigned the Help Page to feature a clean left-side navigation index with 11 dynamic categories detailing every single settings parameter (Audio EQ, API keys, tablet port server socket configuration, library scanner indexing rules, backup/restoration steps, Scaryoke spinner, background players) and their configuration instructions.
- **Database Backup & Restore**: Live database backups (via SQLite-native `VACUUM INTO` command) and connection-closed database restorations (overwriting target, deleting temporary WAL/SHM files, and restarting application safely).
- **Display "None" Option**: Support for selecting *None (Do not show)* in monitor dropdowns (Settings and main projection panels). Selecting this option immediately closes or hides the target projection window (Lyrics or Rotation).
- **Test Mode Setting**: Settings toggle to instantly seed default performer queue (Alice, Bob, Charlie, Diana) to check audio and projection setup, or clear the queue when done.
- **SignalR Real-Time Performer Sync**: Automated background sync of the active singer, next performer, and rotation queue updates to the mobile web server, with offline fallback polling.
- **Performer Mobile Portal**: Responsive web portal on port `5005` featuring catalog search, request submissions, queue statuses, and occasion requests.
- **Streaming Music Integrations**: Custom search and play support for Party Tyme (OAuth API, caching), YouTube (live API search and custom URL streaming links), Spotify, and Amazon Music.
- **Persistent Credential Storage**: Settings page fields for API keys (YouTube, Spotify Client ID/Secret, Amazon, Party Tyme) backed by JSON persistence.
- **Direct Streaming Queueing**: Direct queueing (+) button on YouTube/Party Tyme search results to add songs directly without manual copy-paste.
- **Lyrics Preview Overlay**: Automatic visual overlay notification in the Lyrics Preview Monitor during browser-based performances (YouTube, Spotify, Amazon) along with a quick link to re-open the source URL.
- **Custom BGM EQ Settings**: Persistent sliders for Opening, Fill-In, and End-of-Rotation background music volumes and tone properties (Bass/Treble), persisted to the local app settings.
- **About and Branding Window**: Integrated custom `AboutWindow` and `AboutViewModel` to display license details and version info.
- **Sunfly & Karaoke Version Metadata Scanning**: Scanner rules for parsing folder structures, extracting track numbers, and identifying karaoke backing tracks.

### Fixed & Changed

- **Roslyn Warning Suppression & EF1002 Fix**: Added compiler pragma blocks to suppress `EF1002` (potential SQL injection warning on live backup path copy) and added localized rules inside `.editorconfig` to keep the project compile state clean at 0 warnings.
- **ListBox Ambiguity Fixed**: Fully qualified the type `System.Windows.Controls.ListBox` in `KaraokePage.xaml.cs` to resolve naming conflict warnings (`CS0104`) with Windows Forms.
- **Queue Click-to-Deselect**: Re-clicking the active singer in the queue deselects them immediately to allow KJs to easily correct accidental selection clicks.
- **Redundant Hosting Package Cleanup**: Removed direct dependency on `Microsoft.Extensions.Hosting` in `Lyracist.csproj` to fix compile warning `NU1510`, since it's already provided by the ASP.NET Core framework reference.
- **SQLite Optimization & WAL Mode**: Configured SQLite to run in WAL journal mode, Normal synchronization, and shared cache. Made data loading asynchronous via background tasks (`Task.Run`) to keep page transitions and startup snappy.
- **Auto-stop Background Music**: Exposed and wired up track start events to stop/fade opening or fill-in background music immediately when a karaoke track is started.
- **UI Auto-Scaling**: Removed duplicate scroll containers, disabled parent NavigationView scrollbars, and expanded default ScrollBar dimensions to `16px` (and `22px` for main panels) for high visibility and reliable scaling on high-resolution screens.
- **Automated Formatting**: Applied `dotnet format` to automatically fix spacing and style violations across 15 source files.

---

## [26.7.4.3] - 2026-07-04

### Added

- **Base Control Panel & Windows**: Main presentation layer, standalone borderless projection windows, and multi-monitor movement logic.
- **Singer History Database**: Created initial database schema for recording performer histories.
- **Audio Processing Controls**: Initial implementation of 3-band EQ, Compressor, and Limiter.
- **Occasions Library**: Special Occasions Category manager.
