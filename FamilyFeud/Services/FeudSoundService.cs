// Edited on Dec 8, 2026 @ 17:44:00 -> Read embedded Assets/*.mp3 directly from FamilyFeud.g.resources for deterministic resolution
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Resources;
using System.Windows.Media;
using System.Windows.Threading;
using Lyracist.Shared;

namespace FamilyFeud.Services;

public interface IFeudSoundService : IDisposable
{
    bool IsEnabled { get; set; }
    double Volume { get; set; }
    bool IsThemePlaying { get; }
    event EventHandler? ThemeStateChanged;
    void PlayThemeSong();
    void FadeOutThemeSong(int durationMs = 950);
    void StopThemeSong();
    void PlayDing();
    void PlayStrike();
    void PlayTimeUp();
    void PlayFaceOff();
    void PlayRoundWin();
    void PlayWinnerFanfare();
    void StopAll();
}

public sealed class FeudSoundService : IFeudSoundService
{
    private static readonly object CacheWriteLock = new();
    private readonly string _cacheDir;
    private readonly string _soundsDir;
    private readonly ConcurrentDictionary<string, string> _resolvedPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MediaPlayer> _cuePlayers = new(StringComparer.OrdinalIgnoreCase);
    private MediaPlayer? _themePlayer;
    private DispatcherTimer? _themeFadeTimer;
    private bool _isEnabled = true;
    private double _volume = 0.85;

    public event EventHandler? ThemeStateChanged;
    public bool IsThemePlaying { get; private set; }

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            _isEnabled = value;
            if (!value) StopAll();
        }
    }

    public double Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0.0, 1.0);
            if (_themePlayer != null && (_themeFadeTimer == null || !_themeFadeTimer.IsEnabled))
            {
                try { _themePlayer.Volume = _volume; } catch { }
            }
        }
    }

    public FeudSoundService(string? customSoundsDir = null)
    {
        _cacheDir = Path.Combine(Path.GetTempPath(), $"FamilyFeud_AudioCache_{Environment.ProcessId}");
        Directory.CreateDirectory(_cacheDir);
        _soundsDir = string.IsNullOrWhiteSpace(customSoundsDir)
            ? Path.Combine(Globals.StartupPath, "Sounds")
            : customSoundsDir;
    }

    public void PlayThemeSong()
    {
        if (!IsEnabled) return;
        StopThemeSong();
        try
        {
            string path = ResolveCueFilePath("family_feud_theme", [(523.25, 160, 0.45), (659.25, 160, 0.45), (783.99, 160, 0.45), (1046.5, 420, 0.50)]);
            var player = new MediaPlayer { Volume = _volume };
            player.MediaEnded += (_, _) =>
            {
                if (ReferenceEquals(_themePlayer, player))
                {
                    StopThemeSong();
                }
            };
            player.Open(new Uri(path, UriKind.Absolute));
            _themePlayer = player;
            IsThemePlaying = true;
            ThemeStateChanged?.Invoke(this, EventArgs.Empty);
            player.Play();
        }
        catch
        {
            StopThemeSong();
        }
    }

    public void FadeOutThemeSong(int durationMs = 950)
    {
        if (_themePlayer == null || !IsThemePlaying)
        {
            StopThemeSong();
            return;
        }

        if (durationMs <= 0)
        {
            StopThemeSong();
            return;
        }

        _themeFadeTimer?.Stop();
        var playerToFade = _themePlayer;
        double startVolume = playerToFade.Volume;
        var startedUtc = DateTime.UtcNow;

        _themeFadeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(35) };
        _themeFadeTimer.Tick += (_, _) =>
        {
            double t = (DateTime.UtcNow - startedUtc).TotalMilliseconds / durationMs;
            if (t >= 1.0 || !ReferenceEquals(_themePlayer, playerToFade))
            {
                _themeFadeTimer?.Stop();
                if (ReferenceEquals(_themePlayer, playerToFade))
                {
                    StopThemeSong();
                }
                return;
            }
            double remaining = 1.0 - t;
            try { playerToFade.Volume = startVolume * remaining * remaining; } catch { }
        };
        _themeFadeTimer.Start();
    }

    public void StopThemeSong()
    {
        _themeFadeTimer?.Stop();
        var p = _themePlayer;
        _themePlayer = null;
        bool wasPlaying = IsThemePlaying;
        IsThemePlaying = false;
        if (p != null)
        {
            try { p.Stop(); p.Close(); } catch { }
        }
        if (wasPlaying)
        {
            ThemeStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void PlayDing() => PlayCue("yes_ding", [(1046.5, 110, 0.45), (1318.5, 220, 0.45)]);
    public void PlayStrike() => PlayCue("buzzer", [(130.0, 420, 0.55)]);
    public void PlayTimeUp() => PlayCue("timeup", [(155.0, 220, 0.55), (125.0, 380, 0.55)], fileAlias: "buzzer");
    public void PlayFaceOff() => PlayCue("faceoff", [(523.25, 120, 0.40), (659.25, 120, 0.40), (783.99, 240, 0.45)]);
    public void PlayRoundWin() => PlayCue("roundwin", [(523.25, 100, 0.40), (659.25, 100, 0.40), (783.99, 100, 0.40), (1046.5, 320, 0.50)]);
    public void PlayWinnerFanfare() => PlayThemeSong();

    public string ResolveCueFilePath(string cueBaseName, (double Freq, int Ms, double Amp)[] fallbackNotes, string? fileAlias = null)
    {
        return _resolvedPaths.GetOrAdd(cueBaseName, key =>
        {
            // Real audio files may come from an alias (e.g. Time's Up shares buzzer.mp3); the synthesized
            // fallback stays unique per cue so Strike and Time's Up sound different without audio files.
            string[] fileNames = fileAlias == null ? [key] : [key, fileAlias];

            // 1. Check runtime <AppDir>\Sounds\<cue>.mp3 or .wav
            foreach (string name in fileNames)
            foreach (string ext in new[] { ".mp3", ".wav" })
            {
                string external = Path.Combine(_soundsDir, name + ext);
                if (File.Exists(external)) return external;
            }

            // 2. Check embedded WPF resource Assets/<cue>.mp3 or .wav in FamilyFeud.g.resources
            foreach (string name in fileNames)
            foreach (string ext in new[] { ".mp3", ".wav" })
            {
                byte[]? data = TryReadBundledAsset($"assets/{name}{ext}");
                if (data is { Length: > 0 })
                {
                    string cachedAsset = Path.Combine(_cacheDir, name + ext);
                    lock (CacheWriteLock)
                    {
                        if (!File.Exists(cachedAsset))
                        {
                            string tmp = Path.Combine(_cacheDir, $"{name}_{Guid.NewGuid():N}{ext}");
                            File.WriteAllBytes(tmp, data);
                            try
                            {
                                File.Move(tmp, cachedAsset);
                            }
                            catch
                            {
                                try { File.Delete(tmp); } catch { }
                            }
                        }
                    }
                    return cachedAsset;
                }
            }

            // 3. Synthesize fallback WAV
            string fallbackWav = Path.Combine(_cacheDir, key + "_synth.wav");
            if (!File.Exists(fallbackWav))
            {
                WriteWav(fallbackWav, fallbackNotes);
            }
            return fallbackWav;
        });
    }

    private static byte[]? TryReadBundledAsset(string relativeResourceKey)
    {
        try
        {
            var asm = typeof(FeudSoundService).Assembly;
            string resContainer = (asm.GetName().Name ?? "FamilyFeud") + ".g.resources";
            using var resStream = asm.GetManifestResourceStream(resContainer);
            if (resStream == null) return null;

            using var reader = new ResourceReader(resStream);
            foreach (DictionaryEntry entry in reader)
            {
                if (entry.Key is string entryKey &&
                    string.Equals(Uri.UnescapeDataString(entryKey), relativeResourceKey, StringComparison.OrdinalIgnoreCase) &&
                    entry.Value is Stream s)
                {
                    using var ms = new MemoryStream();
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
        catch { }

        return null;
    }

    public void StopAll()
    {
        StopThemeSong();
        foreach (var p in _cuePlayers.Values)
        {
            try { p.Stop(); } catch { }
        }
    }

    /// <summary>Pre-opens the short sound-effect players so the first ding/buzzer has no load delay.</summary>
    public void Warmup()
    {
        try
        {
            GetCuePlayer("yes_ding", [(1046.5, 110, 0.45), (1318.5, 220, 0.45)]);
            GetCuePlayer("buzzer", [(130.0, 420, 0.55)]);
            GetCuePlayer("faceoff", [(523.25, 120, 0.40), (659.25, 120, 0.40), (783.99, 240, 0.45)]);
            GetCuePlayer("roundwin", [(523.25, 100, 0.40), (659.25, 100, 0.40), (783.99, 100, 0.40), (1046.5, 320, 0.50)]);
        }
        catch { }
    }

    private MediaPlayer GetCuePlayer(string cueBaseName, (double Freq, int Ms, double Amp)[] fallbackNotes, string? fileAlias = null)
    {
        if (_cuePlayers.TryGetValue(cueBaseName, out var existing)) return existing;
        string path = ResolveCueFilePath(cueBaseName, fallbackNotes, fileAlias);
        var player = new MediaPlayer();
        player.Open(new Uri(path, UriKind.Absolute));
        _cuePlayers[cueBaseName] = player;
        return player;
    }

    private void PlayCue(string cueBaseName, (double Freq, int Ms, double Amp)[] fallbackNotes, string? fileAlias = null)
    {
        if (!IsEnabled) return;
        try
        {
            var player = GetCuePlayer(cueBaseName, fallbackNotes, fileAlias);
            player.Volume = _volume;
            player.Stop();
            player.Position = TimeSpan.Zero;
            player.Play();
        }
        catch { }
    }

    private static void WriteWav(string path, (double Freq, int Ms, double Amp)[] notes)
    {
        const int sampleRate = 22050;
        var samples = new List<short>();
        foreach (var (freq, ms, amp) in notes)
        {
            int count = sampleRate * ms / 1000;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Min(1.0, Math.Min(i / 120.0, (count - i) / 300.0));
                double val = Math.Sin(2.0 * Math.PI * freq * t) * amp * env;
                samples.Add((short)(val * short.MaxValue));
            }
        }

        using var fs = File.Create(path);
        using var bw = new BinaryWriter(fs);
        int dataBytes = samples.Count * 2;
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
        foreach (short s in samples) bw.Write(s);
    }

    public void Dispose()
    {
        StopAll();
        foreach (var p in _cuePlayers.Values)
        {
            try { p.Close(); } catch { }
        }
        _cuePlayers.Clear();
        try { Directory.Delete(_cacheDir, recursive: true); } catch { }
    }
}
