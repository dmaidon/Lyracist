// Edited on Dec 7, 2026 @ 14:00:00 -> Add cue source list for the sound check panel
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using DealOrNoDeal.Models;
using Lyracist.Shared;

namespace DealOrNoDeal.Services;

public interface IDealSoundService : IDisposable
{
    bool IsEnabled { get; set; }
    bool IsBgmEnabled { get; set; }
    double Volume { get; set; }
    void PlayCaseSelect();
    void PlayCaseLatch();
    void PlaySuspenseDrumroll();
    void PlayLowReveal();
    void PlayHighReveal();
    void PlayTopPrizeEliminated();
    void PlayBankerRing();
    void StopBankerRing();
    void PlayOfferReveal();
    void PlayDealAccepted();
    void PlayNoDeal();
    void PlayGrandWinner();
    void PlayOpeningIntro();
    void FadeOutOpeningIntro(int durationMs = 1150);
    void StopOpeningIntro();
    void PlayChooseCase();
    void StopChooseCase();
    void SyncGameAudioState(GamePhase phase, AudienceSceneMode effectiveScene, bool isOpeningIntroVisible);
    void StopAll();
}

public sealed class DealSoundService : IDealSoundService
{
    // WAVs are synthesized once at full gain and cached on disk; playback volume is applied per player.
    private const double GenGain = 1.0;
    private const double BgmGainFactor = 0.34;
    private static readonly ConcurrentDictionary<string, byte[]> BundledAssetCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _cachedFiles = new();
    private readonly string _cacheDir = Path.Combine(Path.GetTempPath(), $"DealOrNoDeal_sfx_{Environment.ProcessId}");
    private readonly string? _customSoundsDir;
    private readonly List<MediaPlayer> _activeOneShots = [];
    private readonly List<MediaPlayer> _fadingPlayers = [];
    private MediaPlayer? _cuePlayer;
    private string? _activeCueKey;
    private MediaPlayer? _bgmPlayer;
    private bool _bgmIsPlaying;
    private GamePhase _lastPhase = GamePhase.Ready;
    private AudienceSceneMode _lastScene = AudienceSceneMode.TitleScreen;
    private bool _lastOpeningIntroVisible;
    private bool _disposed;
    // UI-thread state for cues still loading in the background, so a Stop/Fade/Blackout can cancel them
    private string? _pendingCueKey;
    private int _cueTicket;
    private int _silenceEpoch;
    private bool _isEnabled = true;
    private bool _isBgmEnabled = true;
    private double _volume = 0.85;

    public DealSoundService(string? customSoundsDir = null)
    {
        _customSoundsDir = customSoundsDir;
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value) return;
            _isEnabled = value;
            DispatchUi(() =>
            {
                if (!value)
                {
                    CancelPendingAudioOnUi();
                    CloseCuePlayerOnUi();
                    CloseFadingPlayersOnUi();
                    PauseBgmOnUi();
                    CloseAllOneShotsOnUi();
                }
                else
                {
                    ApplyBgmStateOnUi();
                }
            });
        }
    }

    public bool IsBgmEnabled
    {
        get => _isBgmEnabled;
        set
        {
            if (_isBgmEnabled == value) return;
            _isBgmEnabled = value;
            DispatchUi(ApplyBgmStateOnUi);
        }
    }

    public double Volume
    {
        get => _volume;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 1.0);
            _volume = clamped;
            DispatchUi(() =>
            {
                if (_cuePlayer != null) _cuePlayer.Volume = clamped;
                if (_bgmPlayer != null) _bgmPlayer.Volume = clamped * BgmGainFactor;
                foreach (var p in _activeOneShots)
                {
                    try { p.Volume = clamped; } catch { }
                }
                ApplyBgmStateOnUi();
            });
        }
    }

    public void PlayCaseSelect()
    {
        StopChooseCase();
        PlayAsync(() => GenerateToneSequence([(660.0, 55, 0.30), (880.0, 80, 0.32)]));
    }

    public void PlayCaseLatch() => PlayOptionalAudio(
        "open_case",
        "OpenCaseCue",
        GenerateCaseLatch);

    public void PlaySuspenseDrumroll() => PlayAsync(GenerateDrumroll);

    public void PlayLowReveal() => PlayAsync(() => GenerateToneSequence([
        (523.25, 75, 0.30),
        (659.25, 75, 0.32),
        (783.99, 150, 0.34)
    ]));

    public void PlayHighReveal() => PlayOptionalAudio(
        "groan",
        "GroanCue",
        () => GenerateToneSequence([
            (220.0, 150, 0.38),
            (185.0, 170, 0.38),
            (146.83, 280, 0.40)
        ]));

    public void PlayTopPrizeEliminated() => PlayOptionalAudio(
        "groan",
        "GroanCue",
        () => GenerateToneSequence([
            (293.66, 140, 0.40),
            (261.63, 140, 0.40),
            (220.00, 160, 0.40),
            (130.81, 380, 0.44)
        ]));

    public void PlayBankerRing() => PlayExclusiveCue(
        "banker_ring",
        "BankerRingCue",
        pauseBgm: true,
        stopBgm: false,
        fallbackWavFactory: GeneratePhoneRing);

    public void StopBankerRing() => StopExclusiveCue("BankerRingCue");

    public void PlayOfferReveal()
    {
        StopBankerRing();
        PlayAsync(() => GenerateToneSequence([
            (392.00, 110, 0.32),
            (493.88, 110, 0.34),
            (587.33, 120, 0.36),
            (783.99, 260, 0.40)
        ]));
    }

    public void PlayDealAccepted()
    {
        PlayOptionalAudio(
            "deal_yes",
            "DealYesCue",
            () => GenerateToneSequence([
                (523.25, 95, 0.36),
                (659.25, 95, 0.36),
                (783.99, 95, 0.36),
                (1046.50, 140, 0.40),
                (783.99, 85, 0.34),
                (1046.50, 320, 0.42)
            ]));

        // Only layer accept_offer celebration music if user supplied accept_offer (.mp3/.wav)
        if (HasCustomAudio("accept_offer"))
        {
            PlayExclusiveCue(
                "accept_offer",
                "AcceptOfferCue",
                pauseBgm: false,
                stopBgm: true);
        }
        else
        {
            DispatchUi(CloseBgmPlayerOnUi);
        }
    }

    public void PlayNoDeal() => PlayOptionalAudio(
        "no_deal",
        "NoDealCue",
        () => GenerateToneSequence([
            (196.00, 90, 0.40),
            (261.63, 110, 0.40),
            (329.63, 200, 0.42)
        ]));

    public void PlayGrandWinner() => PlayExclusiveCue(
        "accept_offer",
        "AcceptOfferCue",
        pauseBgm: false,
        stopBgm: true,
        fallbackWavFactory: () => GenerateToneSequence([
            (523.25, 90, 0.38),
            (659.25, 90, 0.38),
            (783.99, 90, 0.38),
            (1046.50, 120, 0.42),
            (987.77, 80, 0.36),
            (1046.50, 120, 0.42),
            (1318.51, 360, 0.45)
        ]));

    public void PlayOpeningIntro() => PlayExclusiveCue(
        "opening_theme",
        "OpeningThemeCue",
        pauseBgm: false,
        stopBgm: true,
        fallbackWavFactory: () => GenerateToneSequence([
            (392.00, 140, 0.36),
            (523.25, 140, 0.38),
            (659.25, 160, 0.40),
            (783.99, 340, 0.44)
        ]));

    public void StopOpeningIntro() => StopExclusiveCue("OpeningThemeCue");

    public void FadeOutOpeningIntro(int durationMs = 1150)
    {
        if (durationMs <= 0)
        {
            StopOpeningIntro();
            return;
        }

        DispatchUi(() =>
        {
            CancelPendingCueOnUi("OpeningThemeCue");
            if (!string.Equals(_activeCueKey, "OpeningThemeCue", StringComparison.Ordinal) || _cuePlayer == null)
            {
                return;
            }

            var fading = _cuePlayer;
            _cuePlayer = null;
            _activeCueKey = null;
            _fadingPlayers.Add(fading);

            double startVolume = Math.Max(0.0, fading.Volume);
            _ = RampDownAndCloseAsync(fading, startVolume, durationMs);
        });
    }

    private async Task RampDownAndCloseAsync(MediaPlayer player, double startVolume, int durationMs)
    {
        const int stepMs = 40;
        int steps = Math.Max(1, durationMs / stepMs);

        try
        {
            for (int i = 1; i <= steps; i++)
            {
                await Task.Delay(stepMs);
                if (_disposed) break;

                double progress = (double)i / steps;
                double curved = Math.Pow(Math.Max(0.0, 1.0 - progress), 1.35);
                double nextVol = startVolume * curved;

                DispatchUi(() =>
                {
                    if (_fadingPlayers.Contains(player))
                    {
                        try { player.Volume = nextVol; } catch { }
                    }
                });
            }
        }
        catch
        {
            // Ignore delay interruptions
        }

        DispatchUi(() =>
        {
            if (_fadingPlayers.Remove(player))
            {
                try { player.Stop(); } catch { }
                try { player.Close(); } catch { }
            }
        });
    }

    public void PlayChooseCase() => PlayExclusiveCue(
        "choose_case",
        "ChooseCaseCue",
        pauseBgm: true,
        stopBgm: false,
        fallbackWavFactory: () => GenerateToneSequence([
            (440.00, 110, 0.34),
            (554.37, 110, 0.36),
            (659.25, 220, 0.38)
        ]));

    public void StopChooseCase() => StopExclusiveCue("ChooseCaseCue");

    public void SyncGameAudioState(GamePhase phase, AudienceSceneMode effectiveScene, bool isOpeningIntroVisible)
    {
        _lastPhase = phase;
        _lastScene = effectiveScene;
        _lastOpeningIntroVisible = isOpeningIntroVisible;

        DispatchUi(() =>
        {
            if (effectiveScene == AudienceSceneMode.Blackout)
            {
                CancelPendingAudioOnUi();
                CloseCuePlayerOnUi();
                CloseFadingPlayersOnUi();
            }
            ApplyBgmStateOnUi();
        });
    }

    public void StopAll()
    {
        DispatchUi(() =>
        {
            CancelPendingAudioOnUi();
            CloseCuePlayerOnUi();
            CloseFadingPlayersOnUi();
            CloseBgmPlayerOnUi();
            CloseAllOneShotsOnUi();
        });
    }

    /// <summary>
    /// Resolves an external audio file (<c>.mp3</c> or <c>.wav</c>) from the configured custom directory,
    /// <c>&lt;AppBase&gt;\Sounds</c>, or <c>&lt;StartupPath&gt;\Sounds</c> when supplied by the developer/host.
    /// </summary>
    public string? ResolveExternalAudioPath(string cueBaseName)
    {
        if (string.IsNullOrWhiteSpace(cueBaseName)) return null;

        string[] dirs =
        [
            _customSoundsDir ?? string.Empty,
            Path.Combine(AppContext.BaseDirectory, "Sounds"),
            Path.Combine(Globals.StartupPath, "Sounds")
        ];

        string[] exts = [".mp3", ".wav"];
        foreach (string dir in dirs)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) continue;
            foreach (string ext in exts)
            {
                string candidate = Path.Combine(dir, cueBaseName + ext);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>Says where each show cue will come from, so a missing file is found before the show.</summary>
    public static IReadOnlyList<string> DescribeCueSources(string? customSoundsDir = null)
    {
        (string Name, string Missing)[] cues =
        [
            ("opening_theme", "built-in tone"), ("choose_case", "built-in tone"), ("game_bgm", "SILENT (no music)"),
            ("open_case", "built-in tone"), ("banker_ring", "built-in tone"), ("deal_yes", "built-in tone"),
            ("accept_offer", "built-in tone (winner only)"), ("no_deal", "built-in tone"), ("groan", "built-in tone")
        ];

        // Not disposed: Dispose would delete the live service's temp cache folder
        var probe = new DealSoundService(customSoundsDir);
        return cues.Select(cue =>
        {
            string? file = probe.ResolveExternalAudioPath(cue.Name);
            string source = file != null ? $"✅ {file}"
                : probe.HasCustomAudio(cue.Name) ? "✅ built into the app"
                : $"⚠ {cue.Missing}";
            return $"{cue.Name}:  {source}";
        }).ToList();
    }

    public bool HasCustomAudio(string cueBaseName)
    {
        if (ResolveExternalAudioPath(cueBaseName) != null) return true;
        return ReadBundledAsset($"assets/{cueBaseName}.mp3") != null
            || ReadBundledAsset($"assets/{cueBaseName}.wav") != null;
    }

    private string? ResolveOrCachePlayableFile(string cueBaseName, string cacheKey, Func<byte[]>? fallbackWavFactory)
    {
        // 1. External Sounds/ folder (.mp3 or .wav) takes top priority so hosts/developers can drop files in without rebuilding
        string? external = ResolveExternalAudioPath(cueBaseName);
        if (!string.IsNullOrWhiteSpace(external))
        {
            return external;
        }

        // 2. Optional embedded Assets/<cueBaseName>.mp3 or .wav (present when developer built with local Assets)
        byte[]? mp3Bytes = ReadBundledAsset($"assets/{cueBaseName}.mp3");
        if (mp3Bytes is { Length: > 0 })
        {
            return _cachedFiles.GetOrAdd(cacheKey + "_mp3", _ =>
            {
                Directory.CreateDirectory(_cacheDir);
                string file = Path.Combine(_cacheDir, cueBaseName + ".mp3");
                File.WriteAllBytes(file, mp3Bytes);
                return file;
            });
        }

        byte[]? wavBytes = ReadBundledAsset($"assets/{cueBaseName}.wav");
        if (wavBytes is { Length: > 0 })
        {
            return _cachedFiles.GetOrAdd(cacheKey + "_wav", _ =>
            {
                Directory.CreateDirectory(_cacheDir);
                string file = Path.Combine(_cacheDir, cueBaseName + ".wav");
                File.WriteAllBytes(file, wavBytes);
                return file;
            });
        }

        // 3. Built-in synthesized WAV fallback when no audio files are supplied
        if (fallbackWavFactory != null)
        {
            return _cachedFiles.GetOrAdd(cacheKey + "_synth", _ =>
            {
                Directory.CreateDirectory(_cacheDir);
                string file = Path.Combine(_cacheDir, cacheKey + "_synth.wav");
                File.WriteAllBytes(file, fallbackWavFactory());
                return file;
            });
        }

        return null;
    }

    private void ApplyBgmStateOnUi()
    {
        if (_disposed) return;

        if (_lastPhase is GamePhase.Ready or GamePhase.GameOver)
        {
            CloseBgmPlayerOnUi();
            return;
        }

        bool shouldPlayBgm = _isEnabled
            && _isBgmEnabled
            && _volume > 0.001
            && !_lastOpeningIntroVisible
            && _lastScene == AudienceSceneMode.GameBoard
            && _lastPhase is GamePhase.OpenCases or GamePhase.CaseStaged or GamePhase.FinalTwoDecision or GamePhase.Proveout;

        if (!shouldPlayBgm)
        {
            PauseBgmOnUi();
            return;
        }

        if (_bgmPlayer != null)
        {
            _bgmPlayer.Volume = _volume * BgmGainFactor;
            if (!_bgmIsPlaying)
            {
                try
                {
                    _bgmPlayer.Play();
                    _bgmIsPlaying = true;
                }
                catch { }
            }
            return;
        }

        _ = Task.Run(() =>
        {
            try
            {
                string? path = ResolveOrCachePlayableFile("game_bgm", "GameBgmCue", fallbackWavFactory: null);
                if (string.IsNullOrWhiteSpace(path)) return;

                DispatchUi(() =>
                {
                    if (_disposed || _bgmPlayer != null) return;

                    bool stillShouldPlay = _isEnabled
                        && _isBgmEnabled
                        && _volume > 0.001
                        && !_lastOpeningIntroVisible
                        && _lastScene == AudienceSceneMode.GameBoard
                        && _lastPhase is GamePhase.OpenCases or GamePhase.CaseStaged or GamePhase.FinalTwoDecision or GamePhase.Proveout;

                    if (!stillShouldPlay) return;

                    var player = new MediaPlayer { Volume = _volume * BgmGainFactor };
                    player.MediaEnded += (_, _) =>
                    {
                        if (_disposed || !ReferenceEquals(_bgmPlayer, player)) return;
                        try
                        {
                            player.Position = TimeSpan.Zero;
                            player.Play();
                        }
                        catch { }
                    };
                    player.MediaFailed += (_, _) =>
                    {
                        if (ReferenceEquals(_bgmPlayer, player))
                        {
                            CloseBgmPlayerOnUi();
                        }
                    };
                    _bgmPlayer = player;
                    player.Open(new Uri(path));
                    player.Play();
                    _bgmIsPlaying = true;
                });
            }
            catch
            {
                // Ignore audio output errors on headless or muted systems
            }
        });
    }

    private void PlayExclusiveCue(
        string cueBaseName,
        string cacheKey,
        bool pauseBgm,
        bool stopBgm,
        Func<byte[]>? fallbackWavFactory = null)
    {
        if (!_isEnabled || _disposed || _volume <= 0.001) return;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;
        double volume = _volume;

        int ticket = 0;
        var registered = new TaskCompletionSource<bool>();
        DispatchUi(() =>
        {
            _pendingCueKey = cacheKey;
            ticket = ++_cueTicket;
            registered.SetResult(true);
        });

        _ = Task.Run(async () =>
        {
            try
            {
                await registered.Task;
                string? path = ResolveOrCachePlayableFile(cueBaseName, cacheKey, fallbackWavFactory);
                if (string.IsNullOrWhiteSpace(path)) return;

                _ = dispatcher.BeginInvoke(() =>
                {
                    if (_disposed || !_isEnabled || ticket != _cueTicket) return;
                    _pendingCueKey = null;
                    if (stopBgm) CloseBgmPlayerOnUi();
                    else if (pauseBgm) PauseBgmOnUi();

                    CloseCuePlayerOnUi();
                    var player = new MediaPlayer { Volume = volume };
                    player.MediaEnded += (_, _) =>
                    {
                        player.Close();
                        if (ReferenceEquals(_cuePlayer, player))
                        {
                            _cuePlayer = null;
                            _activeCueKey = null;
                        }
                    };
                    player.MediaFailed += (_, _) =>
                    {
                        player.Close();
                        if (ReferenceEquals(_cuePlayer, player))
                        {
                            _cuePlayer = null;
                            _activeCueKey = null;
                        }
                    };
                    _cuePlayer = player;
                    _activeCueKey = cacheKey;
                    player.Open(new Uri(path));
                    player.Play();
                });
            }
            catch
            {
                // Ignore audio output errors on headless or muted systems
            }
        });
    }

    private void StopExclusiveCue(string cueKey)
    {
        DispatchUi(() =>
        {
            CancelPendingCueOnUi(cueKey);
            if (string.Equals(_activeCueKey, cueKey, StringComparison.Ordinal))
            {
                CloseCuePlayerOnUi();
            }
        });
    }

    private void CancelPendingCueOnUi(string cueKey)
    {
        if (string.Equals(_pendingCueKey, cueKey, StringComparison.Ordinal))
        {
            _pendingCueKey = null;
            _cueTicket++;
        }
    }

    private void CancelPendingAudioOnUi()
    {
        _pendingCueKey = null;
        _cueTicket++;
        _silenceEpoch++;
    }

    private static void DispatchUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;
        if (dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.BeginInvoke(action);
        }
    }

    private void CloseCuePlayerOnUi()
    {
        if (_cuePlayer != null)
        {
            try { _cuePlayer.Stop(); } catch { }
            try { _cuePlayer.Close(); } catch { }
            _cuePlayer = null;
            _activeCueKey = null;
        }
    }

    private void PauseBgmOnUi()
    {
        if (_bgmPlayer != null && _bgmIsPlaying)
        {
            try { _bgmPlayer.Pause(); } catch { }
            _bgmIsPlaying = false;
        }
    }

    private void CloseBgmPlayerOnUi()
    {
        if (_bgmPlayer != null)
        {
            try { _bgmPlayer.Stop(); } catch { }
            try { _bgmPlayer.Close(); } catch { }
            _bgmPlayer = null;
            _bgmIsPlaying = false;
        }
    }

    private void CloseAllOneShotsOnUi()
    {
        foreach (var p in _activeOneShots.ToArray())
        {
            try { p.Stop(); } catch { }
            try { p.Close(); } catch { }
        }
        _activeOneShots.Clear();
    }

    private void CloseFadingPlayersOnUi()
    {
        foreach (var p in _fadingPlayers.ToArray())
        {
            try { p.Stop(); } catch { }
            try { p.Close(); } catch { }
        }
        _fadingPlayers.Clear();
    }

    public static byte[]? ReadBundledAsset(string resourceKey)
    {
        string normalized = resourceKey.Replace('\\', '/').TrimStart('/').ToLowerInvariant();
        if (BundledAssetCache.TryGetValue(normalized, out var cached))
        {
            return cached;
        }

        try
        {
            var asm = typeof(DealSoundService).Assembly;
            string resContainer = (asm.GetName().Name ?? "DealOrNoDeal") + ".g.resources";
            using var resStream = asm.GetManifestResourceStream(resContainer);
            if (resStream != null)
            {
                using var reader = new ResourceReader(resStream);
                foreach (DictionaryEntry entry in reader)
                {
                    if (entry.Key is string key &&
                        string.Equals(key, normalized, StringComparison.OrdinalIgnoreCase) &&
                        entry.Value is Stream s)
                    {
                        using var ms = new MemoryStream();
                        s.CopyTo(ms);
                        byte[] data = ms.ToArray();
                        BundledAssetCache[normalized] = data;
                        return data;
                    }
                }
            }
        }
        catch
        {
            // Ignore resource lookup errors
        }

        return null;
    }

    private void PlayOptionalAudio(string cueBaseName, string cacheKey, Func<byte[]> fallbackWavFactory)
    {
        if (!_isEnabled || _disposed || _volume <= 0.001) return;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;
        double volume = _volume;
        int epoch = _silenceEpoch;

        _ = Task.Run(() =>
        {
            try
            {
                string? path = ResolveOrCachePlayableFile(cueBaseName, cacheKey, fallbackWavFactory);
                if (string.IsNullOrWhiteSpace(path)) return;

                dispatcher.BeginInvoke(() =>
                {
                    if (_disposed || !_isEnabled || epoch != _silenceEpoch) return;
                    StartTrackedOneShotOnUi(path, volume);
                });
            }
            catch
            {
                // Ignore audio output errors on headless or muted systems
            }
        });
    }

    // The caller's method name is the cache key (PlayCaseSelect, PlayLowReveal, ...).
    private void PlayAsync(Func<byte[]> wavFactory, [CallerMemberName] string cacheKey = "")
    {
        if (!_isEnabled || _disposed || _volume <= 0.001) return;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;
        double volume = _volume;
        int epoch = _silenceEpoch;

        _ = Task.Run(() =>
        {
            try
            {
                string path = _cachedFiles.GetOrAdd(cacheKey, key =>
                {
                    Directory.CreateDirectory(_cacheDir);
                    string file = Path.Combine(_cacheDir, key + ".wav");
                    File.WriteAllBytes(file, wavFactory());
                    return file;
                });

                dispatcher.BeginInvoke(() =>
                {
                    if (_disposed || !_isEnabled || epoch != _silenceEpoch) return;
                    StartTrackedOneShotOnUi(path, volume);
                });
            }
            catch
            {
                // Ignore audio output errors on headless or muted systems
            }
        });
    }

    private void StartTrackedOneShotOnUi(string path, double volume)
    {
        var player = new MediaPlayer { Volume = volume };
        _activeOneShots.Add(player);
        player.MediaEnded += (_, _) =>
        {
            _activeOneShots.Remove(player);
            player.Close();
        };
        player.MediaFailed += (_, _) =>
        {
            _activeOneShots.Remove(player);
            player.Close();
        };
        player.Open(new Uri(path));
        player.Play();
    }

    private byte[] GenerateToneSequence((double FrequencyHz, int DurationMs, double Gain)[] notes)
    {
        const int sampleRate = 22050;
        int totalSamples = 0;
        foreach (var n in notes)
        {
            totalSamples += (sampleRate * n.DurationMs) / 1000;
        }

        var samples = new short[totalSamples];
        int offset = 0;

        foreach (var (freq, durationMs, gain) in notes)
        {
            int count = (sampleRate * durationMs) / 1000;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double attack = Math.Min(1.0, i / 70.0);
                double release = Math.Pow(1.0 - ((double)i / Math.Max(1, count)), 0.72);
                double wave = (0.72 * Math.Sin(2.0 * Math.PI * freq * t))
                            + (0.20 * Math.Sin(2.0 * Math.PI * freq * 2.0 * t))
                            + (0.08 * Math.Sin(2.0 * Math.PI * freq * 3.0 * t));
                double scaled = wave * gain * attack * release * GenGain * short.MaxValue;
                samples[offset++] = (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
            }
        }

        return BuildWav(samples, sampleRate);
    }

    private byte[] GeneratePhoneRing()
    {
        const int sampleRate = 22050;
        // Two classic dual-tone ring bursts: 440Hz + 480Hz modulated at 20Hz
        const double totalSec = 1.25;
        int totalSamples = (int)(sampleRate * totalSec);
        var samples = new short[totalSamples];

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / sampleRate;
            bool inRing = (t >= 0.0 && t <= 0.45) || (t >= 0.65 && t <= 1.15);
            if (!inRing)
            {
                samples[i] = 0;
                continue;
            }

            double carrier = (0.5 * Math.Sin(2.0 * Math.PI * 440.0 * t))
                           + (0.5 * Math.Sin(2.0 * Math.PI * 480.0 * t));
            double mod = 0.5 + (0.5 * Math.Sin(2.0 * Math.PI * 20.0 * t));
            double scaled = carrier * mod * 0.42 * GenGain * short.MaxValue;
            samples[i] = (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
        }

        return BuildWav(samples, sampleRate);
    }

    private byte[] GenerateDrumroll()
    {
        const int sampleRate = 22050;
        const double durationSec = 0.95;
        int totalSamples = (int)(sampleRate * durationSec);
        var samples = new short[totalSamples];
        var rng = new Random(42);

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / sampleRate;
            double progress = t / durationSec;
            double beatFreq = 12.0 + (18.0 * progress);
            double beatEnv = 0.45 + (0.55 * Math.Abs(Math.Sin(Math.PI * beatFreq * t)));
            double noise = (rng.NextDouble() * 2.0) - 1.0;
            double lowTom = Math.Sin(2.0 * Math.PI * (95.0 + (35.0 * progress)) * t);
            double crescendo = 0.25 + (0.75 * progress);
            double scaled = ((noise * 0.55) + (lowTom * 0.45)) * beatEnv * crescendo * 0.36 * GenGain * short.MaxValue;
            samples[i] = (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
        }

        return BuildWav(samples, sampleRate);
    }

    private byte[] GenerateCaseLatch()
    {
        const int sampleRate = 22050;
        const double durationSec = 0.72;
        int totalSamples = (int)(sampleRate * durationSec);
        var samples = new short[totalSamples];
        var rng = new Random(19);

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / sampleRate;
            double val = 0.0;

            // Twin metallic latch clicks at 0.24s and 0.36s
            if (t >= 0.24 && t <= 0.29)
            {
                double dt = t - 0.24;
                double env = Math.Exp(-dt * 90.0);
                val += (Math.Sin(2.0 * Math.PI * 1680.0 * dt) + (0.6 * Math.Sin(2.0 * Math.PI * 2420.0 * dt))) * env * 0.42;
            }
            if (t >= 0.36 && t <= 0.41)
            {
                double dt = t - 0.36;
                double env = Math.Exp(-dt * 85.0);
                val += (Math.Sin(2.0 * Math.PI * 1920.0 * dt) + (0.6 * Math.Sin(2.0 * Math.PI * 2760.0 * dt))) * env * 0.45;
            }

            // Rising hydraulic/spotlight whoosh as lid swings open (0.40s -> 0.72s)
            if (t >= 0.40)
            {
                double p = (t - 0.40) / 0.32;
                double freq = 220.0 + (540.0 * p * p);
                double whooshEnv = Math.Sin(Math.PI * p);
                double noise = ((rng.NextDouble() * 2.0) - 1.0) * 0.22;
                val += ((0.35 * Math.Sin(2.0 * Math.PI * freq * t)) + noise) * whooshEnv * 0.42;
            }

            samples[i] = (short)Math.Clamp(val * GenGain * short.MaxValue, short.MinValue, short.MaxValue);
        }

        return BuildWav(samples, sampleRate);
    }

    private static byte[] BuildWav(short[] samples, int sampleRate)
    {
        int dataBytes = samples.Length * 2;
        using var ms = new MemoryStream(44 + dataBytes);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataBytes);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(sampleRate);
        bw.Write(sampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data"u8);
        bw.Write(dataBytes);

        foreach (short s in samples)
        {
            bw.Write(s);
        }

        return ms.ToArray();
    }

    public void Dispose()
    {
        _disposed = true;
        StopAll();
        try { if (Directory.Exists(_cacheDir)) Directory.Delete(_cacheDir, recursive: true); } catch { }
    }
}
