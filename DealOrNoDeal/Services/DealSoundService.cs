// Created on Nov 30, 2026 @ 22:43:00 -> Synthesized zero-dependency game-show soundboard for Deal or No Deal
using System.IO;
using System.Media;

namespace DealOrNoDeal.Services;

public interface IDealSoundService : IDisposable
{
    bool IsEnabled { get; set; }
    double Volume { get; set; }
    void PlayCaseSelect();
    void PlaySuspenseDrumroll();
    void PlayLowReveal();
    void PlayHighReveal();
    void PlayTopPrizeEliminated();
    void PlayBankerRing();
    void PlayOfferReveal();
    void PlayDealAccepted();
    void PlayNoDeal();
    void PlayGrandWinner();
}

public sealed class DealSoundService : IDealSoundService
{
    private bool _disposed;
    private double _volume = 0.85;

    public bool IsEnabled { get; set; } = true;

    public double Volume
    {
        get => _volume;
        set => _volume = Math.Clamp(value, 0.0, 1.0);
    }

    public void PlayCaseSelect() => PlayAsync(() => GenerateToneSequence([(660.0, 55, 0.30), (880.0, 80, 0.32)]));

    public void PlaySuspenseDrumroll() => PlayAsync(GenerateDrumroll);

    public void PlayLowReveal() => PlayAsync(() => GenerateToneSequence([
        (523.25, 75, 0.30),
        (659.25, 75, 0.32),
        (783.99, 150, 0.34)
    ]));

    public void PlayHighReveal() => PlayAsync(() => GenerateToneSequence([
        (220.0, 150, 0.38),
        (185.0, 170, 0.38),
        (146.83, 280, 0.40)
    ]));

    public void PlayTopPrizeEliminated() => PlayAsync(() => GenerateToneSequence([
        (293.66, 140, 0.40),
        (261.63, 140, 0.40),
        (220.00, 160, 0.40),
        (130.81, 380, 0.44)
    ]));

    public void PlayBankerRing() => PlayAsync(GeneratePhoneRing);

    public void PlayOfferReveal() => PlayAsync(() => GenerateToneSequence([
        (392.00, 110, 0.32),
        (493.88, 110, 0.34),
        (587.33, 120, 0.36),
        (783.99, 260, 0.40)
    ]));

    public void PlayDealAccepted() => PlayAsync(() => GenerateToneSequence([
        (523.25, 95, 0.36),
        (659.25, 95, 0.36),
        (783.99, 95, 0.36),
        (1046.50, 140, 0.40),
        (783.99, 85, 0.34),
        (1046.50, 320, 0.42)
    ]));

    public void PlayNoDeal() => PlayAsync(() => GenerateToneSequence([
        (196.00, 90, 0.40),
        (261.63, 110, 0.40),
        (329.63, 200, 0.42)
    ]));

    public void PlayGrandWinner() => PlayAsync(() => GenerateToneSequence([
        (523.25, 90, 0.38),
        (659.25, 90, 0.38),
        (783.99, 90, 0.38),
        (1046.50, 120, 0.42),
        (987.77, 80, 0.36),
        (1046.50, 120, 0.42),
        (1318.51, 360, 0.45)
    ]));

    private void PlayAsync(Func<byte[]> wavFactory)
    {
        if (!IsEnabled || _disposed || _volume <= 0.001) return;

        _ = Task.Run(() =>
        {
            try
            {
                byte[] wav = wavFactory();
                using var ms = new MemoryStream(wav, writable: false);
                using var player = new SoundPlayer(ms);
                player.PlaySync();
            }
            catch
            {
                // Ignore audio output errors on headless or muted systems
            }
        });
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
                double scaled = wave * gain * attack * release * _volume * short.MaxValue;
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
            double scaled = carrier * mod * 0.42 * _volume * short.MaxValue;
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
            double scaled = ((noise * 0.55) + (lowTom * 0.45)) * beatEnv * crescendo * 0.36 * _volume * short.MaxValue;
            samples[i] = (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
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
    }
}
