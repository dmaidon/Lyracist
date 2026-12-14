<!-- Edited on Dec 14, 2026 @ 16:30:00 -> Document KnownSingers performer autocomplete sync across singers.db, saved rotation reports, duet column, and dj.html -->

# KSRotation

KSRotation ("Karaoke Singer Rotation") is a WPF (.NET, C#, Material Design in XAML) desktop app for running karaoke nights, built and used by Dennis for Maidon Woodworking-adjacent DJ/karaoke hosting.

## Tabs

- **Rotation** — Manages the singer rotation queue for the night, including live performer and duet-partner name autocomplete automatically synced with `Data/singers.db` and saved rotation reports (`Reports/*.csv`), current performer floating (with top-slot `▲`/`▼` boundary protection), linked singers, round anchor designation, dynamic round completion estimation and duration notices, singer pause/inactive states, round-scoped Singer Skip, one-time Special Singers, Scaryoke challenge wheel spins or manual category assignments with a distinct 12-color category palette, and a race-hardened Remote DJ tablet console (`dj.html`) with PIN-protected performer `<datalist>` autocomplete (deleted or renamed performers stay removed even when old reports name them), serialized action dispatch, `⤒` Move to Top, `🔗` Linked Singer badges, and cyclic `Step Next ▶` / `◀ Previous` stepping.
- **Users** — Centralized user, performer, and staff management with high-DPI quick-search, profile management, and history.
- **Settings** — Venue, DJ, banner, target monitor display & TV overscan guidance, and general app settings (theme, etc.).
- **Display** — Controls the audience-facing display window(s)/monitor output, themed projection views, Holiday Rotation Screens (Off, Auto by show-night date, or explicit holiday themes with full-color Twemoji particles, glow halos, and drifting fog), live synth bars, and special event banners.
- **Trivia** — Live "Game Master" controls for running a trivia round (question packs, questions-per-game, live question navigation, timer controls, scoring reveal, patron mobile portal status).
- **Trivia Settings** — Configuration for trivia gameplay: question timers & flow, scoring & bonus multipliers, active venue/host (inherited from app settings), intermission/pre-game timing, and local network/Wi-Fi access for the mobile buzzer/patron portal.
- **Help** / **About** — In-app help and version/about information.

## Theming

The app supports Light/Dark/System theme selection (`Services/ThemeService.cs`), built on MaterialDesignInXaml's `BundledTheme`, with additional app-specific brush overrides (card backgrounds, header colors, split-flap display colors, etc.) applied at runtime based on the selected theme.

See `CHANGELOG.md` for recent fixes and changes.
