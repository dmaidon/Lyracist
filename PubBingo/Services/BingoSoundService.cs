// Created on Dec 9, 2026 @ 12:18:00 -> Sound effect service for Pub Bingo with runtime Sounds\ overrides and synthesized WAV fallbacks
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Resources;
using System.Windows.Media;
using Lyracist.Shared;

namespace PubBingo.Services;

public interface IBingoSoundService : IDisposable
{
    bool IsEnabled { get; set; }
    double Volume { get; set; }
    void Warmup();
    void PlayBallRollTick();
    void PlayBallPop();
    void PlayBingoClaimAlert();
    void PlayFalseAlarmBuzzer();
    void PlayWinnerFanfare();
    void PlayNewGameChime();
    void PlayNearWinAlert();
    void StopAll();
}

public sealed class BingoSoundService : IBingoSoundService
{
    private static readonly object CacheWriteLock = new();
    private readonly string _cacheDir;
    private readonly string _soundsDir;
    private readonly ConcurrentDictionary<string, string> _resolvedPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MediaPlayer> _cuePlayers = new(StringComparer.OrdinalIgnoreCase);
    private bool _isEnabled = true;
    private double _volume = 0.85;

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
        set => _volume = Math.Clamp(value, 0.0, 1.0);
    }

    public BingoSoundService(string? customSoundsDir = null)
    {
        _cacheDir = Path.Combine(Path.GetTempPath(), $"PubBingo_AudioCache_{Environment.ProcessId}");
        Directory.CreateDirectory(_cacheDir);
        _soundsDir = string.IsNullOrWhiteSpace(customSoundsDir)
            ? Path.Combine(Globals.StartupPath, "Sounds")
            : customSoundsDir;
    }

    public void Warmup()
    {
        try
        {
            GetCuePlayer("ball_tick", [(740.0, 38, 0.25)]);
            GetCuePlayer("ball_pop", [(659.25, 85, 0.42), (987.77, 175, 0.48)]);
            GetCuePlayer("bingo_claim", [(783.99, 110, 0.48), (1046.5, 110, 0.48), (1318.5, 220, 0.52)]);
            GetCuePlayer("false_alarm", [(165.0, 200, 0.52), (130.81, 360, 0.55)]);
            GetCuePlayer("bingo_winner", [(523.25, 120, 0.45), (659.25, 120, 0.45), (783.99, 120, 0.45), (1046.5, 160, 0.50), (1318.5, 420, 0.55)]);
            GetCuePlayer("new_game", [(523.25, 95, 0.38), (659.25, 95, 0.40), (783.99, 210, 0.42)]);
            GetCuePlayer("near_win", NearWinNotes);
        }
        catch { }
    }

    public void PlayBallRollTick() => PlayCue("ball_tick", [(740.0, 38, 0.25)]);
    public void PlayBallPop() => PlayCue("ball_pop", [(659.25, 85, 0.42), (987.77, 175, 0.48)]);
    public void PlayBingoClaimAlert() => PlayCue("bingo_claim", [(783.99, 110, 0.48), (1046.5, 110, 0.48), (1318.5, 220, 0.52)]);
    public void PlayFalseAlarmBuzzer() => PlayCue("false_alarm", [(165.0, 200, 0.52), (130.81, 360, 0.55)]);
    public void PlayWinnerFanfare() => PlayCue("bingo_winner", [(523.25, 120, 0.45), (659.25, 120, 0.45), (783.99, 120, 0.45), (1046.5, 160, 0.50), (1318.5, 420, 0.55)]);
    // Quick rising "sparkle" (distinct from the claim alert); drop Sounds\near_win.mp3/.wav to override.
    private static readonly (double Freq, int Ms, double Amp)[] NearWinNotes =
        [(880.0, 60, 0.36), (1108.73, 60, 0.38), (1318.51, 60, 0.40), (1760.0, 60, 0.42), (2093.0, 220, 0.40)];

    public void PlayNearWinAlert() => PlayCue("near_win", NearWinNotes);
    public void PlayNewGameChime() => PlayCue("new_game", [(523.25, 95, 0.38), (659.25, 95, 0.40), (783.99, 210, 0.42)]);

    public string ResolveCueFilePath(string cueBaseName, (double Freq, int Ms, double Amp)[] fallbackNotes)
    {
        return _resolvedPaths.GetOrAdd(cueBaseName, key =>
        {
            foreach (string ext in new[] { ".mp3", ".wav" })
            {
                string external = Path.Combine(_soundsDir, key + ext);
                if (File.Exists(external)) return external;
            }

            foreach (string ext in new[] { ".mp3", ".wav" })
            {
                byte[]? data = TryReadBundledAsset($"assets/{key}{ext}");
                if (data is { Length: > 0 })
                {
                    string cachedAsset = Path.Combine(_cacheDir, key + ext);
                    lock (CacheWriteLock)
                    {
                        if (!File.Exists(cachedAsset))
                        {
                            string tmp = Path.Combine(_cacheDir, $"{key}_{Guid.NewGuid():N}{ext}");
                            File.WriteAllBytes(tmp, data);
                            try { File.Move(tmp, cachedAsset); }
                            catch { try { File.Delete(tmp); } catch { } }
                        }
                    }
                    return cachedAsset;
                }
            }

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
            var asm = typeof(BingoSoundService).Assembly;
            string resContainer = (asm.GetName().Name ?? "PubBingo") + ".g.resources";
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

    private MediaPlayer GetCuePlayer(string cueBaseName, (double Freq, int Ms, double Amp)[] fallbackNotes)
    {
        if (_cuePlayers.TryGetValue(cueBaseName, out var existing)) return existing;
        string path = ResolveCueFilePath(cueBaseName, fallbackNotes);
        var player = new MediaPlayer();
        player.Open(new Uri(path, UriKind.Absolute));
        _cuePlayers[cueBaseName] = player;
        return player;
    }

    private void PlayCue(string cueBaseName, (double Freq, int Ms, double Amp)[] fallbackNotes)
    {
        if (!IsEnabled) return;
        try
        {
            var player = GetCuePlayer(cueBaseName, fallbackNotes);
            player.Volume = _volume;
            player.Stop();
            player.Position = TimeSpan.Zero;
            player.Play();
        }
        catch { }
    }

    public void StopAll()
    {
        foreach (var p in _cuePlayers.Values)
        {
            try { p.Stop(); } catch { }
        }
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
                double env = Math.Min(1.0, Math.Min(i / 80.0, (count - i) / 220.0));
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
