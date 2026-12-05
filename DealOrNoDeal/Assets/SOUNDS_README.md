<!-- Created on Dec 5, 2026 @ 13:52:00 -> Document optional developer-supplied show audio files (not distributed in Git) -->
# Deal or No Deal — Developer & Host Audio Guide

Audio files (`.mp3` and `.wav`) are **not distributed in this GitHub repository** (`.gitignore` excludes `DealOrNoDeal/Assets/*.mp3`, `DealOrNoDeal/Assets/*.wav`, and `Sounds/`). Developers and hosts are responsible for supplying their own licensed or custom audio files.

When custom audio files are not present, `DealSoundService` automatically falls back to built-in synthesized PCM game-show chimes, drumrolls, and dual-tone telephone rings — so a clean clone from GitHub builds and runs out-of-the-box with zero missing-file errors.

## Supplying Custom Audio Files

You can supply `.mp3` or `.wav` files in either location:

1. **Runtime Folder (no recompile needed)**: Place files in `<AppDir>\Sounds\` (next to `DealOrNoDeal.exe` or inside the Lyracist suite root `Sounds\` folder). Runtime files take top priority over compiled assets.
2. **Compile-Time Bundling (optional)**: Place files in `DealOrNoDeal\Assets\` before building (`<Resource Include="Assets\*.mp3" />` and `<Resource Include="Assets\*.wav" />` embed any local audio files automatically).

## Supported Cue Filenames (`.mp3` or `.wav`)

| Base Filename | Trigger / Game Phase | Fallback When Omitted |
| :--- | :--- | :--- |
| `opening_theme` | Opening Screen Intro when clicking **New Game** | Synthesized ascending fanfare |
| `choose_case` | **Pick Your Case** cue when releasing the Opening Screen (stops once personal case is picked) | Synthesized 3-note prompt chime |
| `game_bgm` | Looping background tension music during active rounds (`🎵 BGM` toggleable) | Silent (no background music loop) |
| `open_case` | Case latch / opening animation (`PlayCaseLatch`) | Synthesized twin-latch & whoosh |
| `banker_ring` | Banker Calling telephone ring (`📞 Ring`, auto-stopped when showing offer) | Synthesized 440/480 Hz dual-tone ring |
| `accept_offer` | **DEAL** celebration & Final Case / Grand Winner theme (`🎉 Win`) | Synthesized victory fanfare |
| `deal_yes` | Immediate **DEAL** accepted applause / stinger (`🤝 Deal`) | Synthesized celebration arpeggio |
| `no_deal` | **NO DEAL** dramatic sting (`🔥 No Deal`) | Synthesized tension chord |
| `groan` | Crowd groan on high-value / top-prize eliminations (`😬 Groan`) | Synthesized descending trombone |
