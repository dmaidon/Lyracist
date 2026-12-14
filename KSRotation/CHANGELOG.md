<!-- Edited on Dec 14, 2026 @ 16:30:00 -> Document KnownSingers performer autocomplete sync from singers.db, saved rotation reports, duet partners, and dj.html -->

# Changelog

## 2026-12-14

- **Performer Name Autocomplete Synchronization Across Database, Saved Rotations, Duet Partners & Remote DJ Tablet (`ViewModels/MainViewModel.KnownSingers.cs`, `ViewModels/MainViewModel.Users.cs`, `ViewModels/MainViewModel.cs`, `ViewModels/MainViewModel.SavedRotations.cs`, `ViewModels/MainViewModel.Requests.cs`, `MainWindow.xaml/.cs`, `Resources/dj.html`, `Models/VenueInfoResponseDto.cs`)**:
  - **Automatic Sync with `Data/singers.db` & Saved Rotation Reports (`Reports/*.csv`)**: `KnownSingers` (and `Settings/ksrotation_singers.json`) previously only loaded whatever names had been directly written to `ksrotation_singers.json` while `IsTestMode` was off, ignoring all historical performers in `Data/singers.db` (`AllUsers`) and `Reports/*.csv`. `LoadAllUsersAsync()` and `RefreshSavedReportsAsync()` now automatically merge every qualifying performer (including distinct single-name performers with `IsDistinctName = true`) into `KnownSingers` and persist them when not in Test Mode.
  - **Immediate Persistence on `SaveRotation`, Session Restore, Handoff & Accepted Requests**: `SaveRotation()` now snapshots `DuetPartnerName` and `IsMusic` and syncs all qualifying performers and duet partners from the active rotation and completed performance history into `KnownSingers` before clearing the queue. Restored sessions (`LoadDatabaseNow`), LAN session handoffs (`ImportSessionHandoffPayloadInternal`), `TryAddPerformer`, and `AcceptRequest` also record both primary performers and duet partners, and `FilterKnownSingers` now shows the full roster for `"Special Guest"` rows as well as `"New Singer"` rows.
  - **Duet Partner Column & Remote DJ Tablet (`dj.html`) Autocomplete + Clean Test Mode Transitions**: Added the live `KnownSingers` suggestion popup to the **Duet Partner** column in `MainWindow.xaml` (`DuetPartnerInput`), served the list from a PIN-protected `/api/dj/singers` endpoint to power `<datalist>` autocomplete on `dj.html` (`#add-name`, `#add-duet`, and `#birthday-name-input`), stopped `LoadTestData` from polluting `KnownSingers` with sample names, reloaded real singers + saved `IsTestMode` when turning Test Mode off, and removed old/deleted names from `KnownSingers` when profiles are renamed, merged, or deleted in the **Users** tab. Deleted, renamed and merged-away names are recorded in a `RemovedSingers` table in `Data/singers.db`, so saved reports can no longer bring them back (adding the name again restores it).

- **Remote DJ Board (`dj.html`)**: Requests time out after 10 seconds so one stalled call cannot freeze the board, and rejected or unanswered actions now show a message.

- **Remote DJ Tablet (`dj.html`) Rotation Order Integrity Fixes, Cyclic Step Next/Previous & Action Queue Serialization (`Resources/dj.html`, `ViewModels/MainViewModel.Requests.cs`, `ViewModels/MainViewModel.cs`, `Shared/RotationHelpers.cs`, `KSRotation.Maui/MainPage.xaml.cs`, `Models/RotationItemDto.cs`, `Models/VenueInfoResponseDto.cs`)**:
  - **Cyclic `StepNextSinger` / `StepPreviousSinger` (Fixes Top-Two Ping-Ponging)**: Fixed `next-singer` (`Step Next ▶`) and `previous-singer` (`◀ Previous`) on `dj.html` scrambling queue order when `FloatCurrentSingerToTop` is enabled. Stepping forward now rotates the active prefix cleanly to the bottom of the active partition (preserving the entire rotation's cyclic ring order without recording a completed round), and stepping backward reverses the rotation cleanly instead of pulling the bottom singer out of sequence.
  - **Canonical `MainViewModel` Dispatch for Remote DJ Actions**: Routed `set-current` (`🎙`), `set-rotation-start` (`⚓`), `toggle-inactive` / `toggle-pause` (`Pause`/`Resume`), `delete` (`🗑`), and `restore` (`↺`) in `ExecuteDjActionOnUi` (and `OnToggleSingerPausedClicked` in `KSRotation.Maui`) through unified `MainViewModel` commands so `FloatCurrentSingerToTop`, `_isFinishingSong` reentrancy guards, `EnsureRotationStartFlag` (reassigning the round anchor if a paused singer held it), `EnforceLinkedAdjacency`, wait-time recalculations, and TV/billboard display updates always stay in sync.
  - **Anchor Toggle Preserves Current Singer**: Toggling the `⚓ Anchor` (`SetRotationStartSinger`) now strictly sets or clears the round-start anchor without hijacking `IsCurrent` or floating the newly anchored singer over the active performer.
  - **`FloatCurrentSingerToTop` Boundary Guards on `MoveSingerUp` / `MoveSingerDown`**: Protected index `0` in `RotationHelpers.MoveSingerUp` and `MoveSingerDown` when `FloatCurrentSingerToTop` is enabled so row `▲` / `▼` buttons cannot push a waiting singer above the active Current Singer at index `0` or push the active Current Singer down into the queue, and added `⤒` (Move to Top / Next Up) and `🔗` Linked Partner badges to `dj.html` singer cards.
  - **Serialized Tablet Action Queue & Stale-Poll Race Protection (`dj.html`)**: Added `enqueueDjMutation` and a monotonic `dataMutationSeq` guard in `dj.html` so overlapping 3-second `/api/rotation` background polls cannot overwrite the tablet DOM mid-tap and rapid consecutive taps execute strictly in order.

## 2026-11-09

- **Crowd Emoji Reactions with 7 Performer Vibe Sets & DJ Show Theme Override (`EmojiReactionThemes.cs`, `Shared/ProjectionEffects.cs`, `PatronRequestServer.cs`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `SingerDisplayWindow.xaml/.cs`, `PatronPortal.html`, `billboard.html`, `dj.html`, `KSRotation.Maui`)**:
  - Added live smartphone audience emoji reactions to `KSRotation` and `KSRotation.Maui` across native WPF (`SingerDisplayWindow`), native MAUI HDMI/Wireless displays (`BillboardView`), and Chromecast/Smart TV web browsers (`billboard.html`).
  - Added 7 curated 6-emoji Performer Vibe Sets (`🌟 Classic`, `🤠 Country / Honky-Tonk`, `🎸 Rock & Metal`, `🎤 Hip-Hop / Rap`, `🕯️ Ballad / Slow Jam`, `🕺 Party / Dance`, `🏆 Superstar / Encore`) on `PatronPortal.html` so guests can pick emojis matching the current singer's genre.
  - Added a **🎭 Crowd Emoji Reactions (Show Theme)** control on the `KSRotation` Display tab, `KSRotation.Maui` Billboard/Cast overlays, and the Remote DJ Board (`dj.html`), allowing the DJ to leave all 7 sets open (`PatronChoice`), lock patron phones to a single evening Show Theme, or turn reactions `Off`.

## 2026-10-30

- **Trivia Integration Bug Fixes, Slowdown Optimizations & UX Enhancements (`MainViewModel.Trivia.cs`, `MainViewModel.cs`, `MainWindow.xaml`, `Lyracist.Trivia.Core`, `Shared/TriviaDisplayViewModel.cs`)**:
  - Guarded `UpdateTriviaCategoryPreview` while `IsTriviaGameRunning` is true so checking/unchecking category packs for the next game does not overwrite the live TV category header.
  - Added pre-game countdown quick controls (`+1m`, `+5m`, `Reset`, `⏯`), dynamic `ProgressBar.Maximum` scaling (`TriviaMaxDistributionCount`), and `✓ CORRECT` badges on the 4 host option cards in `MainWindow.xaml`.
  - Debounced all Trivia settings property changes through `_saveTriviaSettingsDebounceTimer` instead of writing synchronously to disk on every keystroke, live-restarted `_triviaWebServer` when `TriviaPort` changes, updated the TV display Wi-Fi QR live when `TriviaWifiSsid` / `TriviaWifiPassword` change, and added `ShutdownTrivia()` called from `MainViewModel.Shutdown()`.
  - Fixed core Trivia engine eliminated-option submission validation, live elimination countdown snapshot, zero-point void rollback, `/api/trivia/state` 1-second poll overhead, and `TriviaDisplayViewModel.SyncWithEngine()` thread safety.

- **Distinct 12-Color Scaryoke Category Palette (`MainViewModel.Scaryoke.cs`, `MainViewModel.cs`, `ScaryokeWheelViewModel.cs`, `dj.html`)**:
  - Replaced the repeating 4-color-family Scaryoke palette with 12 distinct, high-contrast colors (`#7C3AED` Royal Purple, `#FF6D00` Blaze Orange, `#0284C7` Sky Blue, `#DC2626` Crimson Red, `#0D9488` Emerald Teal, `#D97706` Golden Amber, `#DB2777` Hot Pink, `#2563EB` Cobalt Royal Blue, `#65A30D` Acid Lime Green, `#C026D3` Fuchsia Magenta, `#B45309` Copper Bronze, `#4338CA` Deep Indigo) and collision-free automatic color assignment (`PickDistinctPaletteColor`) so no two categories on the wheel share the same color.
  - Color-coded the quick-pick category chips in `#manual-scaryoke-modal` (`Resources/dj.html`).
- **Manual Scaryoke Category Assignment to Singers (`MainWindow.xaml/.cs`, `ScaryokeControlWindow.xaml`, `MainViewModel.Scaryoke.cs`, `MainViewModel.Requests.cs`, `Resources/dj.html`, `KSRotation.Maui`)**:
  - Added right-click `🎃 Scaryoke: Set Category Manually...`, clickable `🎃 {Category}` singer badges, and a `Manual:` category selector (`ComboBox`) + `📌 Set Singer` / `✕` buttons in `ScaryokeControlWindow` and `ScaryokeWheelPage` (`KSRotation.Maui`).
  - Added inline `📌 Set` buttons and `#manual-scaryoke-modal` to `dj.html` (`scaryoke-assign` and `scaryoke-clear`), an optional `🎃 Scaryoke Challenge` field to `#add-performer-modal`, and an `Assign Category Manually` bar in `#scaryoke-tablet-modal`.
- **Compact DJ Portal Singer Listings (`Resources/dj.html`)**:
  - Restructured `.singer-card` into a compact two-row layout so singer name, duet partner, single-line `- Song Title (Artist)` (`white-space: nowrap; text-overflow: ellipsis`), and badges appear on Row 1, and all 10 song completion checkboxes (`1`–`10`) sit on a single non-wrapping line on the left of Row 2 alongside the action buttons on the right.
- **Enhanced Rotation Screen Transmission in `KSRotation.Maui` (`billboard.html`, `BillboardView.xaml/.cs`, `MainPage.xaml`, `ScaryokeWheelPage.xaml.cs`, `MainViewModel.cs`)**:
  - Added all 12 themed rotation views, Holiday Rotation Screens (floating characters, glow halos, vignette, fog, and `Auto` late-night show-date resolution), Scaryoke `🎃 {Category}` challenge badges, and live Scaryoke Wheel spin projection across Chromecast/Smart TV browsers (`billboard.html`) and native HDMI/Wireless Display output (`BillboardView.xaml`).

## 2026-10-29

- **Holiday Rotation Screen fixes & additions (`HolidayThemes.cs`, `DisplayWindowService.cs`, `SingerDisplayWindow.xaml/.cs`, `MainViewModel.Scaryoke.cs`)**:
  - Added **Labor Day** (1st Monday of September, Fri–Mon window) and **Veterans Day** (Nov 9–11) themes, and updated **New Year's** display name to fit both New Year's Eve and New Year's Day.
  - Late-night karaoke shows crossing midnight (until 6:00 AM) now keep the evening's holiday in `Auto` mode (`HolidayThemes.ShowDate`), with a periodic 15-minute re-evaluation timer so long-running sessions transition cleanly.
  - Replaced per-particle `DropShadowEffect` blur shaders with cached, frozen `RadialGradientBrush` glow halos, stopped running `Opacity` and `TranslateTransform` animation clocks on floating holiday particles when clearing or switching themes, and replaced `CursedFrame`'s perpetual XAML storyboard with an on-demand animation.
  - Respected `ReducedEffects` on holiday screens (disables glow halos, fog/vignette animations, and lowers max particle counts), added `BitmapCache` to fog, vignette, cursed frame, and particle elements, and shared a frozen `SineEase` across wobble keyframes.
  - Placed `HolidayLayer` (`ZIndex=95`) below the floating QR code overlay (`ZIndex=99`) so patron scan codes stay crisp, and completely suspended the holiday layer (timers, fog/vignette animations, and particles) while full-screen overlays (Last Song banner, Scaryoke wheel, pre-show/empty-rotation invite) cover the rotation screen.
  - Persisted legacy `HauntedScreen` -> `HolidayTheme` migration on startup so `StartScaryoke` reloads do not revert it.

## 2026-10-28

- **Halloween Scaryoke additions (`ScaryokeFlavor.cs`, `MainViewModel.Scaryoke.cs`, `SingerDisplayWindow.xaml/.cs`, `DisplayViewModel.cs`, `MainWindow.xaml`)**:
  - Curse Round: after the category lands, a second mini-spin cycles twists (Monster voice, Eyes closed, ...) and stores one on the singer; it shows on the badge until they finish. Toggle in Scaryoke Settings.
  - Fortune-Teller reading on the audience wheel screen after each landing. Toggle in Scaryoke Settings.
  - DJ's Choice reveal now adds a white lightning strobe and violent shake of the overlay.
  - Cursed singers (curse or DJ's Choice) get a pulsing red frame around the whole rotation screen until they finish.
  - Holiday Rotation Screens (new "🎉 Holiday Rotation Screens" box on the Display & Projection tab): Halloween, Christmas, Thanksgiving, New Year's Day, Valentine's Day, St. Patrick's Day, Easter (Thu through Easter Monday), Mother's Day, Father's Day, Independence Day, Memorial Day and Brenda's Birthday (Nov 1: purple theme with cake, flowers, balloons and hearts), plus Off and Auto (by date). Each adds a seasonal vignette, drifting fog, characters that cross the screen and falling/rising particles. Halloween now has 12 characters that appear every ~5 seconds. At most 7 characters show at once (4 ambient), and each gets a random holiday-palette glow. Characters are full-color Twemoji images (CC-BY 4.0, graphics by Twitter/jdecked, license in Resources\Emoji) instead of flat system-font glyphs. Halloween's falling background is now leaves only (no spiders) and the black cat (which showed a stray box on some Windows versions) is a plain cat. Works with Scaryoke off.
  - Built-in "🎃 Halloween" category preset (Monster Mash, Ghostbusters, Thriller, Addams Family, Spooky Rock, Villain Songs, ...), auto-added to the preset list.

## 2026-10-27

- **Scaryoke review fixes (`MainViewModel.Scaryoke.cs`, `ScaryokeControlWindow.xaml.cs`, `SingerDisplayWindow.xaml.cs`, `DisplayWindowService.cs`, `SingerEntry.cs`)**:
  - Maui build restored; stopping mid-spin skips results; wheel rebuilds coalesced; no focus steal on projected spins; "SPINNING..." label instead of dead STOP SPIN; Booth Only projected spins auto-hide the overlay; batch spins save settings once.

- **Multi-Singer & Entire Rotation Sequential Spin Targeting (`MainWindow.xaml`, `MainWindow.xaml.cs`, `ViewModels/MainViewModel.Scaryoke.cs`, `Windows/ScaryokeControlWindow.xaml`, `Resources/dj.html`)**:
  - Restored multi-singer targeting buttons: `Next 3`, `Next 5`, `Next 10`, and `Entire Rotation (All Active)`.
  - Wheel spins sequentially for each targeted singer one-by-one, keeping category challenges hidden until the wheel decelerates and lands for that specific singer.
  - Added an in-flight `⏹ Stop Spin` button on the primary toolbar and `⏹ Stop` on the Scaryoke Controller window to halt remaining spins at any moment.
- **Scaryoke Post-Spin Category Reveal & Pre-Assignment Decommissioning (`SingerDisplayWindow.xaml.cs`, `Services/DisplayWindowService.cs`, `MainWindow.xaml`, `ViewModels/MainViewModel.Scaryoke.cs`, `ScaryokeControlWindow.xaml`, `dj.html`)**:
  - Enforced strict post-spin category reveal: challenge categories are determined, assigned, and shown only AFTER the Scaryoke Wheel completes its spin animation and lands on a slice.
  - While spinning, the audience screen, stage banner, and result card display "SPINNING..." so the category is not prematurely revealed.
  - Decommissioned batch spin-ahead controls (`Next 3`, `Next 5`, `Entire Rotation`) to eliminate accidental pre-assignment.
  - Fixed toolbar `🎲 Spin` button binding to `SpinScaryokeWheelCommand` (with `SpinScaryokeCommand` alias).
  - Streamlined `ScaryokeControlWindow` options bar with an instant `✕ Clear All` reset button.
- **Scaryoke Challenge Category Badges Across All Rotation Screens & Themed Views (`SingerDisplayWindow.xaml`, `SingerDisplayWindow.xaml.cs`, `MainWindow.xaml`)**:
  - Added color-coded Scaryoke category badges (`🎃 {Category}`) for Current Singer and Next Singers across all 11 themed projection styles: Normal, Marquee, Curtain, Jumbotron, Vinyl, Disco, Synthwave, Festival, Slot Reels, Jukebox, and Scoreboard.
  - Dynamically appended `[🎃 {Category}]` to Star Wars 3D crawl perspective scrolling entries.
  - Added matching category badges to singer row items on the primary DJ console rotation list.
- **Performer Scaryoke Challenge Badge Auto-Clearing on Finish (`ViewModels/MainViewModel.cs`, `KSRotation.Tests/ScaryokeModeTests.cs`)**:
  - Automatically resets and clears a performer's assigned `ScaryokeCategory` and `ScaryokeColor` when their performance completes and they are marked finished/done via `FinishSingerSong` or `AdvanceRotationAfterFinished`.
  - Keeps the performer's badge clean while they wait for their next turn in the queue until another spin is triggered.
  - Added unit test verification in `KSRotation.Tests/ScaryokeModeTests.cs`.
- **Dedicated Audience Wheel Display Monitor Routing (`MainWindow.xaml`, `ViewModels/MainViewModel.Scaryoke.cs`, `Services/DisplayWindowService.cs`)**:
  - Added an 'Audience Wheel Display & Monitor Routing' section in the Scaryoke Settings tab.
  - Allows selecting which physical screen or projection display presents the interactive Scaryoke Wheel to the audience.
  - Restores and preserves the selected Scaryoke monitor device setting across system monitor re-scans.
- **Display Page Column Layout Optimizations & Button Alignment (`MainWindow.xaml`)**:
  - Re-proportioned Display settings tab columns to optimize UI density on standard 1920x1080 screens:
    * Column 1 (`🔀 Screen Rotation`) narrowed from `1.0*` to `0.7*` to trim empty space.
    * Columns 3 & 4 (`DJ & Special Event Banners`) expanded from `1.0*` each to `1.25*` each (a combined 25% width expansion).
    * Re-aligned the Special Event Banners Mapping header grid to vertically center the title and action buttons ('Upload Banner' and 'Add Event') on a clean single row, eliminating button clipping, overlapping, and text truncation.
- **Scaryoke Mode: Upcoming Singer Wheel Spin Ahead, Booth vs Project Spin Modes, and Category Badges (`MainWindow.xaml`, `ScaryokeControlWindow.xaml`, `SingerDisplayWindow.xaml`, `MainViewModel.Scaryoke.cs`, `Resources/dj.html`)**:
  - **Spin Ahead for Upcoming Performers**: DJs can select and spin the Scaryoke wheel for singers 4–5+ spots ahead in the queue so they have time to pick and prepare songs matching their category challenge.
  - **Automated Batch Spin Ahead & Entire Rotation**:
    - Added multi-singer batch spin controls to spin for `Next 3`, `Next 5`, `Next 10`, or `Entire Rotation` all at once in milliseconds.
    - Added '⚡ Batch Spin Ahead' panel in `ScaryokeControlWindow` with quick buttons, unassigned filter toggle, and '✕ Clear All' reset button.
    - Added `⚡ Batch ▾` button on the main rotation toolbar in `MainWindow.xaml` and '⚡ Scaryoke: Batch Spin Ahead' sub-menu on singer row context menus.
    - Added batch spin buttons and clear-all controls to `dj.html` with Wi-Fi remote dispatching.
  - **Category Badge Projection in Wheel Color**: Assigned category text badges display in the singer's queue listing, the audience rotation billboard (`NormalPanel`, `MarqueePanel`, `CurtainPanel`), and the large "Now Singing" / "Up Next" performer stage banners using the wheel slice's exact color.
  - **Dual Spin Execution**:
    - **Booth Spin (Quiet)**: Fast, silent spin on host laptop or DJ tablet (`dj.html`) that assigns the challenge without interrupting the live rotation billboard or stage performer.
    - **Project Spin**: Full animated roulette wheel on the projection screen with singer target banner, deceleration physics, audio effects, and an automatic 4.5-second reveal dismiss timer returning smoothly to the live rotation queue.
  - **Host & Remote Tablet Controls**:
    - Added target singer dropdown selector to `ScaryokeControlWindow` and `dj.html`.
    - Added inline `🎃 Spin` / `🎃 Re-Spin` row buttons in `MainWindow.xaml` and singer cards in `dj.html`.
    - Added singer context menu commands: "🎃 Scaryoke: Spin for Singer (Booth / Quiet)", "🎃 Scaryoke: Spin & Project to Screen", and "✕ Clear Scaryoke Challenge".
  - **Unit Testing**: Added full test coverage in `KSRotation.Tests/ScaryokeModeTests.cs`.

## 2026-10-06

- **New Singer Welcome Screen Trigger on Name Entry Lost Focus (`MainWindow.xaml.cs`, `ViewModels/MainViewModel.Welcome.cs`, `ViewModels/MainViewModel.cs`)**:
  - Replaced the previous 2.5-second settle timer after typing with immediate welcome screen triggering when the singer name entry box loses focus (`LostFocus`).
  - Ensures the "Welcome to our new performer" screen is displayed only after the DJ has finished entering the performer's name and moved away from the input box, eliminating untimely interruptions while typing.
  - Added unit test coverage in `KSRotation.Tests/RotationTests.cs`.

- **Mouse Drag-and-Drop Rotation Queue Reordering (`MainWindow.xaml`, `MainWindow.xaml.cs`, `ViewModels/MainViewModel.cs`)**:
  - Full Mouse Drag-and-Drop Reordering: Hosts can grab and move any performer row directly within the rotation queue using the mouse to reposition singers instantly.
  - Dedicated Drag Grip Handle (⋮⋮): Added a dedicated drag handle column on the left edge with a 4-way move cursor (`SizeAll`) and tooltip hint ("Drag to reorder singer in rotation").
  - Protected Interactive Controls: Textboxes (Name, Duet Partner, Song, Artist) and buttons/checkboxes remain protected for standard editing and typing, while dragging from the grip handle or row background smoothly initiates reordering.
  - Midpoint Precision: Dropping on the top half of a target row inserts the singer above that row; dropping on the bottom half inserts them below. Dropping into empty list space below the queue moves the singer to the end of the rotation.
  - Partition & Partner Safety: Enforces active/inactive boundaries so inactive performers cannot enter the active queue, and keeps linked duet partners strictly adjacent via `EnforceLinkedAdjacency`.
  - Instant System Sync: Automatically recalculates estimated wait times, updates next-singer highlights, triggers TV display window updates, rebuilds the rotation JSON cache for mobile devices, and marks the database dirty for saving.
  - Unit Tests: Added comprehensive test coverage in `KSRotation.Tests/RotationTests.cs`.

- **Test Mode Settings GroupBox & Performer Count Options (3, 5, 10, 15) (`MainWindow.xaml`, `ViewModels/MainViewModel.cs`, `Models/AppSettings.cs`, `Shared/RotationHelpers.cs`)**:
  - Added dedicated "Test Mode Settings" GroupBox (GBX) in the Settings tab, separating test controls from general session rotation settings.
  - Added performer count dropdown selector supporting 3, 5, 10, and 15 sample singers.
  - Replaced sample singers with 18 realistic performer names (Brenda Bumps, James Smith, Raymond Carter, Sharon Roberts, Ami Anderson, Ali Davis, Randy Davis, Larry Strickland, Robert Roberts, Cynthis Nix, David Wayne, Danny Hinnant, Cerrina Culbert, Julia Stanton, Carol Henderson, Joe Bob Briggs, Craven Counts, and Dennis Starling) randomly selected and paired with popular songs.
  - Added 1-click "Load Test Singers Now" button to instantly populate the rotation queue on demand.
  - Added unit test suite in `KSRotation.Tests/RotationTests.cs`.

- **New Singer Placeholder Cleanup & Automatic Orphan Row Removal (`MainWindow.xaml.cs`, `Models/SingerEntry.cs`, `ViewModels/MainViewModel.cs`, `Shared/NameFormatting.cs`)**:
  - Automatically deletes a newly added performer row from the rotation queue if focus leaves the name field while the placeholder text remains unchanged ("New Singer") or empty/whitespace, avoiding clutter without prompting for confirmation.
  - Automatically cleans and strips "New Singer" if entered with additional text (e.g., transforming "New Singertom" into "Tom") and applies ProperCase formatting.
  - Pressing Enter in the singer name field now cleanly commits the name and shifts focus to the next input field.
  - Added unit test coverage in `KSRotation.Tests/RotationTests.cs`.

- **Single-Instance Application Enforcement (`App.xaml.cs`, `KSRotation.csproj`, `Shared/SingleInstanceHelper.cs`)**:
  - Enforced single-instance application execution for KSRotation.
  - Automatically brings the existing running KSRotation window to the front and restores it from minimized state if the user launches a second instance, then closes the duplicate instance immediately.
  - Added unit test coverage in `KSRotation.Tests/SingleInstanceHelperTests.cs`.

- **Duet Partner Remote Sync & DJ Tablet Display (`Models/RotationItemDto.cs`, `ViewModels/MainViewModel.Requests.cs`, `ViewModels/MainViewModel.cs`, `Resources/dj.html`, `Resources/kiosk.html`, `Resources/PatronPortal.html`, `Resources/billboard.html`)**:
  - Fixed an issue where duet partners added or edited on performers showed up on the desktop grid and TV screens (`billboard.html`), but did not appear on the DJ tablet (`dj.html`).
  - Added `duetPartnerName` alongside `partner` in `RotationItemDto` and `RebuildRotationJsonCacheNow()`.
  - Added `DuetPartnerName` and `Partner` handling to `Singer_PropertyChanged` in `MainViewModel.cs` so desktop edits immediately trigger dirty state, TV window display refresh, and JSON cache invalidation.
  - Updated `dj.html`, `kiosk.html`, `PatronPortal.html`, and `billboard.html` with dual-property fallback (`duetPartnerName || partner`).
  - Added unit test in `RotationTests.cs` verifying serialization of both duet partner properties.

## 2026-10-05

- **"Move to Top of Rotation" Performer Priority & Anchor Preservation (`MainWindow.xaml`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `KSRotation.Maui/MainPage.xaml`, `Shared/RotationHelpers.cs`)**:
  - Added "Move to Top of Rotation" option to each performer across KSRotation desktop and KSRotation.Maui.
  - Re-queues the performer at slot 1 when an active singer is currently singing, or at index 0 when no one is singing.
  - Strict Anchor Preservation: Moving a performer to the top does not in any way change, reassign, or clear the rotation anchor (`IsRotationStart`). The anchor singer marks round progression and remains strictly preserved; re-anchoring still requires manual assignment if desired.
  - Automatically clears skipped (`IsSkipped`), paused (`IsPaused`), inactive (`IsInactive`), and last-round completed (`HasSungInLastRound`) flags upon moving so the performer is restored to active eligibility. Duet partners remain adjacent.
  - Added "Move to Top of Rotation" to performer ContextMenu in `MainWindow.xaml`, added a dedicated `⤒` button on each performer row, and added a dedicated `⤒` button on Maui performer cards.
  - Added `move-to-top` and `move-top` action handling in `MainViewModel.Requests.cs` for remote DJ requests.
  - Added unit test coverage in `RotationTests.cs`.

- **DJ & Special Event Banner Monitor Selection Persistence (`MainWindow.xaml`, `MainViewModel.cs`)**:
  - Resolved an issue where the selected monitor device in the "DJ & Special Event Banners" settings ComboBox did not stay visible.
  - Added explicit two-way binding (`Mode=TwoWay`) on `DjBannerMonitorDevice` in `MainWindow.xaml`.
  - Updated `RefreshAvailableMonitors()` in `MainViewModel.cs` to capture, preserve, and restore `DjBannerMonitorDevice` (as well as `ConnectInstructionsScreen`) across monitor re-scans, preventing collection clears from resetting the selection to blank.
  - Implemented intelligent fallback defaulting to `SelectedMonitorDevice` or the primary/secondary monitor when unassigned or unavailable.
  - Added monitor refresh guard (`_isRefreshingMonitors`) across both WPF and MAUI compilation paths to suppress transient `null` values and unwanted settings overrides while monitor devices are enumerated.

- **Clear "Last Round Done" Flag & Restore Accidental Finished Singers (`MainWindow.xaml`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `KSRotation.Maui`, `dj.html`)**:
  - Added the ability to clear the `HasSungInLastRound` completion flag when a singer was marked finished on the last round by accident.
  - Interactive Singer Badge: Replaced the static "DONE (LAST ROUND)" badge with a clickable button badge (`DONE (LAST ROUND) ✕`) in the rotation queues of KSRotation desktop, KSRotation.Maui, and the Remote DJ portal (`dj.html`). Clicking or tapping this badge immediately removes the last-round done flag, restores the singer to active eligibility, recalculates wait times and round estimations, updates Next Singer highlights, and syncs to audience billboard and remote devices.
  - Singer Context Menu: Added "↩ Clear 'Last Round Done' Status" to singer row context menu in KSRotation desktop.
  - Remote DJ Board Action: Added `clear-last-round-done` request action in KSRotation's remote DJ web handler (`PatronRequestServer`) and bound it to the interactive badge in `dj.html`.
  - Edit Performer Dialog (Maui): Added "Done in Last Round (uncheck to restore)" checkbox in KSRotation.Maui's `EditSingerOverlay`.

## 2026-10-04

- **Dynamic Special Event Announcement Banner Studio (`MainWindow.xaml`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `dj.html`, `Shared/DjBannerFileManager.cs`)**:
  - Added 'Announcement' as a standard special event banner option in KSRotation, allowing DJs to author custom, high-definition full-screen celebration graphics dynamically on demand.
  - Interactive Host Modal: Selecting 'Announcement' immediately opens an intuitive dialog (`ShowDynamicAnnouncementPrompt`) on the host laptop where the DJ can type any custom greeting (e.g. *"Welcome to Jill & Robert, 1st timers tonight"*). Clicking 'Launch Banner' dynamically renders a 16:9 graphic into `EventBanners/Announcement.png` with midnight/deep purple gradient, ambient radial glow, corner fireworks, floating music notes, and auto-scaled typography.
  - Remote DJ Board Modal (`dj.html`): Mobile DJs operating from phones or tablets can tap 'Announcement' to bring up a responsive modal overlay and launch custom announcements remotely without physical access to the host laptop.
  - Cancellation Safety: Cancelling or closing the announcement prompt cleanly preserves the previously selected banner without switching displays prematurely.

- **Pre-Show Screen Mode & Stacked Wi-Fi / Sign-Up QR Codes (`MainWindow.xaml`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `DisplayWindowService.cs`, `SingerDisplayWindow.xaml.cs`, `DisplayViewModel.cs`, `Shared/WelcomeScreen.cs`)**:
  - Added dedicated **Pre-Show Screen** toggle ("📺 Pre-Show Screen") to the main rotation toolbar and projection screen settings.
  - When active, keeps the audience welcome and sign-up screen held on the singer display window even when singers are queued up before showtime.
  - Right ~20% of display width stacks cards for venue Wi-Fi ("📶 1. CONNECT WI-FI" with SSID and password) and song sign-up ("📱 2. SCAN TO SIGN UP" with URL).
  - If no venue Wi-Fi is detected or configured, automatically falls back to showing only the single sign-up QR code card.
  - While Pre-Show Screen is active, individual new singer welcome screens are held in queue and remain hidden; when Pre-Show mode is closed, all queued welcome screens display one by one in exact sequence.
  - Resolved an issue where typing or editing a Wi-Fi password did not update the pre-show screen: `OnWifiPasswordChanged` regenerates `WifiQrCodeImage`, refreshes `WifiPasswordDisplay`, and pushes the updated credentials to `DisplayWindowService.SetWifiInfo(...)` live as the host types (`UpdateSourceTrigger=PropertyChanged`).

- **Line-In Audio Spectrum Visualizer (`LineInSpectrumService.cs`, `Controls/`, `MainWindow.xaml`, `AppSettings.cs`)**:
  - Added real-time line-in audio spectrum analysis powered by shared FFT analyzer for the singer display and DJ banner windows.

## 2026-10-02

- **Dedicated "New Performer Welcome Screen" GroupBox (`MainWindow.xaml`)**:
  - Separated the Welcome Screen configuration controls out of the "DJ & Special Event Banners" groupbox into their own dedicated `New Performer Welcome Screen` groupbox card.
  - Positioned in Column 1 below Screen Rotation, balancing layout density and making welcome screen settings much easier to find.

- **Welcome Screen Style / Model Selector (`MainWindow.xaml`, `MainViewModel.Welcome.cs`, `AppSettings.cs`, `WelcomeScreen.cs`)**:
  - Added a "Welcome Screen Style" dropdown selection to the Display tab.
  - Allows DJs to choose a specific welcome screen design to always display (`Spotlight`, `Neon Night`, `Sunset Stage`, `Confetti Party`, `Disco Rays`, or `Red Velvet Curtain`), or choose `All (Random)` to automatically rotate through all models.
  - Preview button instantly shows the selected style on the audience display.
  - Settings are persisted across sessions.

- **Purple Velvet Curtain Projection View Mode (`SingerDisplayWindow.xaml(.cs)`, `MainViewModel.cs`, `MainWindow.xaml`)**:
  - Added a 12th projection view mode inspired by the "Welcome to our new performer" `RedCurtain` design, featuring a full-screen royal purple velvet theater curtain with procedural drapery folds and soft specular highlights (`VelvetCurtainEffect`).
  - Screen perimeter lined with warm champagne-gold bulbs (`#FFE08A`) and amber halo (`#FFC400`) pulsing in a 700ms 2-phase theatrical alternation (`CurtainMarqueeBulbChase`).
  - Floating theatrical stage typography with deep drop shadows directly on the velvet without framing boxes.
  - Integrated into settings view mode dropdowns, help documentation, and auto-rotate projection sequence.

## 2026-09-29

- **Consolidated Banners Folder (`AppPaths.cs`, `KSRotation.csproj`)**:
  - Banners now live directly under `Banners/` (`DJBanners`, `EventBanners`, `Announcements`) instead of `Banners/KSRotation/`. Move existing DJ banners and announcements into the new folders on installed copies.

## 2026-09-27

- **DJ Banner Target Monitor Overscan Warning Tooltip (`MainWindow.xaml`)**:
  - Added a help icon (``) and warning tooltip next to the Target Monitor combo box in the DJ Banner settings card.
  - Warns DJs that older TVs may crop and zoom into the banner due to hardware overscan, guiding them to disable overscan or choose *Just Scan*, *Screen Fit*, or *1:1 Pixel Mapping* in TV picture settings.

## 2026-09-25

- **Concurrent Banner File Generation (`Shared/DjBannerFileManager.cs`)**:
  - Added synchronization lock (`_bannerInitLock`) around `EnsureStandardEventBanners` with fallback handling to prevent file contention when multiple components initialize event banners concurrently.
- **Reference Cleanup (`KSRotation.csproj`)**:
  - Cleaned up duplicate project references.

## 2026-09-24

- **Shared Projection Effects (`Shared/ProjectionEffects.cs`)**: All themed-view canvas effects now live in one file shared with Lyracist; `SingerDisplayWindow.xaml.cs` went from ~2,600 to ~1,100 lines. The Star Wars crawl starfield switched to the optimized version (no per-star/per-galaxy blur, 100-300 stars).
- **Display Window Leak Fix**: Closing the projection display now stops every view's animations; the film strip and slot reels previously kept the closed window alive and rendering every frame.
- **Reduced Projection Effects Setting** (Screen Rotation settings): fewer particles and no per-element glow effects for slower PCs; saved in settings.
- **View Crossfade**: switching projection views fades out the old view and fades in the new one; view-change requests collapse into a single rebuild.
- **Auto-Rotation Empty Queue**: skips the Star Wars Crawl while no one is queued and moves on immediately if the queue empties while it's showing.
- **Casino Slot Reels Lucky 7s**: the anchor singer lands 7️⃣ with a "LUCKY 7s! ⚓ NEW ROUND ⚓" banner; others land 💎 with "JACKPOT!".

- **Projection Screen Performance (`SingerDisplayWindow.xaml(.cs)`, `DisplayViewModel.cs`, `MainViewModel.cs`)**:
  - A rotation update used to rebuild the ticker, Star Wars crawl, and film strip 20+ times (once per view-model property change and `NextSingers` event); these now coalesce into one refresh after the update, and the ticker/crawl only restart when their text actually changes (no more ticker jumping back to the start).
  - `NextSingers` is diffed by value instead of cleared and refilled, so unchanged queues no longer regenerate item templates in all eight themed panels.
  - Display updates are skipped mid-reorder (`_isFinishingSong`); each such operation pushes one final update itself.
  - Vegas Marquee bulbs use one frozen glow gradient instead of ~100 `DropShadowEffect` shaders.
  - Film strip and slot reel strips use `CacheMode="BitmapCache"`.
  - Synthwave grid lines animate via render transforms (no per-frame layout) with shared frozen brushes/glows.
  - Current-singer avatar: SQLite lookup cached for one minute; decoded/downloaded images cached (no more re-decoding or re-downloading Gravatars on every update).

## 2026-09-23

- **Casino Slot Reels Rework (`SingerDisplayWindow.xaml(.cs)`)**:
  - Fixed reel symbols rendering as slivers (reel strips switched from `StackPanel` to `Canvas`).
  - Reels spin together at a readable speed, stop left-to-right, and land all three 💎 on the payline; symbols are individually tinted.
  - Added a sparkle/shockwave jackpot celebration, clipped to the reel row.
  - Resized the Next Spins ticket chips and added a DJ sponsor banner box that reuses the Jumbotron banner selection.

## 2026-09-21

- **Active Singer Count on Vegas Billboard & Vinyl Record Banners (`SingerDisplayWindow.xaml`, `DisplayViewModel.cs`)**:
  - Added glowing gold badge pills (`🎤 {ActiveSingerCountText}`) displaying the count of active singers in the current rotation on the Broadway / Vegas Marquee and Vinyl Turntable projection screens.
  - Positioned in both the top header (alongside now-spinning and venue marquee headers) and beside the "UP NEXT" / "ON DECK" section banners.
  - Dynamically calculates active non-music singers (`!s.IsMusic`), handles singular/plural phrasing (`1 Singer in Rotation` vs `{N} Singers in Rotation`), and respects Last Round mode.
- **Dynamic Round Completion Estimation & Full Round Duration Notice (`dj.html`, `MainWindow.xaml`, `MainViewModel.cs`, `KSRotation.Maui`)**:
  - Added live estimation of remaining round time, performer count, projected completion clock time, and full round duration.
  - **Remote DJ Portal (`dj.html`)**: Integrated a styled, color-accented status banner directly below the Last Round banner displaying performers left in round, remaining minutes, projected finish time (e.g. `ends ~11:42 PM`), and full round duration. Automatically refreshes every 15 seconds and recalculates immediately upon queue additions, reorders, or status changes.
  - **Desktop App (`MainWindow.xaml`)**: Added a styled badge (`⏱️ {Binding RoundEstimateNoticeText}`) directly beside the active singer count in the Rotation tab header toolbar.
  - **Mobile Tablet App (`KSRotation.Maui/MainPage.xaml`)**: Added a pinned estimation banner above the singer rotation list on Android and Windows tablets.
  - **End-of-Night Planning**: Enables the DJ to immediately determine if there is sufficient time remaining for another full rotation before venue closing or last call.
  - **Smart Calculation**: Respects circular rotation to the round anchor (`IsRotationStart`), handles Last Round mode (`!HasSungInLastRound`), and excludes paused, skipped, inactive performers, and filler music tracks.
  - **Venue Info API**: Added `defaultSongLengthMinutes` to `/api/info` response.

## 2026-09-18

- **Special Singer (One-Time Performance) Lifecycle (`MainWindow.xaml`, `MainViewModel.cs`, `KSRotation.Maui`, Web Portals)**:
  - Added ability to add one-time guest/special singers who perform once and are automatically marked inactive upon song conclusion.
  - **Instant Top of Queue & Current Performer**: When added or toggled as Special, the singer is immediately placed at the top of the queue (index 0) and promoted to Current singer, accommodating spur-of-the-moment guest performances.
  - **Displaced Singer Preservation**: Preserves the previous current/next singer as 'Up Next' so that rotation resumes with them seamlessly after the special singer finishes.
  - While singing, the performer displays a `⭐ SPECIAL` badge on the DJ screen, detached display, MAUI app, and web portals.
  - Added "Add Special" button, context menu item `⭐ Mark as Special (One-Time)`, and violet `⭐ SPECIAL` badge in `MainWindow.xaml`.
  - Added Special checkbox in `AddSingerOverlay` and `EditSingerOverlay`, `⭐` toggle button in row actions, and badges in `MainPage.xaml` and `BillboardView.xaml` (KSRotation.Maui).
  - Updated remote DJ portal (`dj.html`) with special checkbox in Add modal and `⭐ Special` toggle button in performer cards.
  - Rotation immediately resumes with the displaced on-deck performer or next sequential singer once the special singer finishes.
  - Anchor selection ignores special performers to prevent transitory singers from anchoring rounds.

- **Singer Skip Round-Scoped Rotation Bypass (`MainWindow.xaml`, `MainViewModel.cs`, `MainViewModel.Requests.cs`, `KSRotation.Maui`, Web Portals)**:
  - Added single-round Singer Skip capability to bypass performers temporarily stepping away without losing rotation order.
  - Added `ToggleSkipSingerCommand` to `MainViewModel` and wired context menu and list item buttons in `MainWindow.xaml`.
  - Added Skip/Unskip action button, amber `SKIP` badge, and row opacity triggers in `KSRotation.Maui` (`MainPage.xaml`, `MainPage.xaml.cs`, `BillboardView.xaml`).
  - Added `toggle-skip` action to web request handler in `MainViewModel.Requests.cs`.
  - Added visual amber `⏭ SKIP` badges, row styling, and controls to Remote DJ board (`dj.html`), Billboard (`billboard.html`), Kiosk (`kiosk.html`), and Patron Request Portal (`PatronPortal.html`).
  - Implemented automatic clearing of `IsSkipped` upon round completion when reaching/crossing the rotation anchor (`IsRotationStart`).

## 2026-09-08

- **User Search Input Sizing & Usability Fix (`MainWindow.xaml`, `MainViewModel.Users.cs`)**:
  - Replaced the Material Design outlined text box style on the **Users** tab (which had an incompatible 56px minimum height and 16px internal vertical padding that squeezed user input down into an unusable thin slit when placed inside constrained containers on 1920x1080 laptops) with a responsive, modern custom ControlTemplate.
  - Implemented 36px height, vertically centered text alignment, theme-adaptive stroke and background brushes, 6px corner radii, an integrated magnifying glass icon, and an interactive clear button (`✕`) bound to `ClearUserSearchCommand` that activates whenever text is entered.
- **Compiler Cleanliness (`DisplayViewModel.cs`)**:
  - Removed erroneous `private` modifiers from `partial void OnHasDesignatedCurrentSingerChanged` and `partial void OnIsCurrentMusicChanged` to resolve `CS8799` partial method accessibility mismatches.

## 2026-09-04

- Fixed low-contrast (dark-on-dark) label text on the **Trivia** and **Trivia Settings** pages when running in Dark mode. Labels such as "Questions Per Game", the question timer fields (Time/Warn/Fade/Reveal), scoring fields (Base Points, Wrong Answer Deduction, tiered option percentages), venue/host display, Pre-Game Welcome Banner, and the Wi-Fi/network fields (Port, SSID, Password) were bound to `MaterialDesignBody`, which was not resolving to the Dark-mode override for plain `TextBlock` elements (confirmed live in the running app — the same labels rendered correctly once switched).
  - Switched 21 `TextBlock` `Foreground` bindings in `MainWindow.xaml` from `{DynamicResource MaterialDesignBody}` to `{DynamicResource MaterialDesignBodyLight}`, which was already rendering correctly in Dark mode elsewhere in the app (e.g. "GAME MASTER CONTROLS", "LIVE QUESTION CONTROLS" headers).
  - Left `CheckBox` content bindings using `MaterialDesignBody` untouched — those were already rendering correctly.
  - This is theme-aware (keeps following Light/Dark/System selection) rather than a hardcoded color.
  - Note: this same `MaterialDesignBody`-on-`TextBlock` pattern likely exists on other tabs (Rotation, Settings, Display) too, since it's the same underlying app resource — not changed here since this pass was scoped to the Trivia pages.
