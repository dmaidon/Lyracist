// Edited on Dec 19, 2026 -> Dual FFT (4096 for bass), gravity release, faster auto-gain recovery, gentler expansion, optional idle shimmer, peak-cap tracker
using System;

namespace Lyracist.Shared;

/// <summary>
/// Turns a stream of mono audio samples into smoothed, 0..1 logarithmic frequency bands for a
/// bar-graph visualizer. Capture-agnostic: callers feed it samples (WASAPI loopback in Lyracist,
/// a line-in/mic in KSRotation) and poll <see cref="GetBands"/> once per rendered frame.
/// </summary>
public sealed class SpectrumAnalyzer
{
    private const int FftSize = 1024;
    private const int LongFftSize = 4096;
    private const int BufferSize = 4096;
    private const float DbFloor = 60f;
    private const double CrossoverHz = 500.0;
    private const float FallAccel = 0.004f;

    private readonly float[] _sampleBuffer = new float[BufferSize];
    private int _writePos;
    private readonly Lock _bufferLock = new();

    private readonly float[] _fftReal = new float[FftSize];
    private readonly float[] _fftImag = new float[FftSize];
    private readonly float[] _hannWindow = new float[FftSize];
    private readonly float[] _longReal = new float[LongFftSize];
    private readonly float[] _longImag = new float[LongFftSize];
    private readonly float[] _longHann = new float[LongFftSize];
    private float[] _fallVelocity = [];
    private float[] _targets = [];
    private long _frame;
    private float[] _smoothedBars = [];
    private float[] _bandLevels = [];
    private float _gainRef = 0.35f;
    private long _lastDataTicks = long.MinValue;

    /// <summary>Higher values make quiet input fill more of the display (0.25 - 4, default 1).</summary>
    public float Sensitivity { get; set; } = 1f;

    /// <summary>When true, a faint moving ripple keeps the bars alive during silence (off by default).</summary>
    public bool IdleShimmer { get; set; }

    public SpectrumAnalyzer()
    {
        for (int i = 0; i < LongFftSize; i++)
        {
            _longHann[i] = (float)(0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (LongFftSize - 1))));
        }

        for (int i = 0; i < FftSize; i++)
        {
            _hannWindow[i] = (float)(0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (FftSize - 1))));
        }
    }

    /// <summary>Appends mono samples (-1..1). Safe to call from the capture thread.</summary>
    public void WriteSamples(ReadOnlySpan<float> mono)
    {
        if (mono.IsEmpty) return;
        lock (_bufferLock)
        {
            foreach (float s in mono)
            {
                _sampleBuffer[_writePos] = s;
                _writePos = (_writePos + 1) % BufferSize;
            }
            _lastDataTicks = Environment.TickCount64;
        }
    }

    /// <summary>Clears buffered audio so the bars fall away (e.g. when capture stops).</summary>
    public void Reset()
    {
        lock (_bufferLock)
        {
            Array.Clear(_sampleBuffer);
            _lastDataTicks = long.MinValue;
        }
    }

    public float[] GetBands(int count, int sampleRate)
    {
        if (count <= 0) return [];

        if (_smoothedBars.Length != count)
        {
            _smoothedBars = new float[count];
            _bandLevels = new float[count];
            _fallVelocity = new float[count];
            _targets = new float[count];
        }
        _frame++;

        float sensitivity = Math.Clamp(Sensitivity, 0.25f, 4f);
        bool stale = _lastDataTicks == long.MinValue || Environment.TickCount64 - _lastDataTicks > 250;
        if (stale)
        {
            Decay(count);
            return _smoothedBars;
        }

        float rms = LoadWindowedSamplesAndComputeRms();
        if (rms < 0.0005f / sensitivity)
        {
            Decay(count);
            return _smoothedBars;
        }

        ComputeFft(_fftReal, _fftImag);
        LoadLongWindow();
        ComputeFft(_longReal, _longImag);
        PopulateLogarithmicBandLevels(count, sampleRate, sensitivity);
        ApplyAutoGainAndSmoothing(count, sensitivity);

        return _smoothedBars;
    }

    private float LoadWindowedSamplesAndComputeRms()
    {
        float sumSquares = 0f;
        lock (_bufferLock)
        {
            int readIdx = (_writePos - FftSize + BufferSize) % BufferSize;
            for (int i = 0; i < FftSize; i++)
            {
                float s = _sampleBuffer[(readIdx + i) % BufferSize];
                sumSquares += s * s;
                _fftReal[i] = s * _hannWindow[i];
                _fftImag[i] = 0f;
            }
        }
        return (float)Math.Sqrt(sumSquares / FftSize);
    }

    private void LoadLongWindow()
    {
        lock (_bufferLock)
        {
            int readIdx = _writePos; // oldest sample; the ring holds exactly LongFftSize samples
            for (int i = 0; i < LongFftSize; i++)
            {
                _longReal[i] = _sampleBuffer[(readIdx + i) % BufferSize] * _longHann[i];
                _longImag[i] = 0f;
            }
        }
    }

    private void PopulateLogarithmicBandLevels(int count, int sampleRate, float sensitivity)
    {
        // Sensitivity shifts the whole display up or down in dB (4x = +24 dB, 0.25x = -24 dB) so a
        // weak source such as a distant mic can rise above the display floor, not just fill the height.
        float sensitivityDb = 40f * (float)Math.Log10(sensitivity);
        int effectiveRate = sampleRate > 0 ? sampleRate : 48000;
        const double minFreq = 32.0;
        const double maxFreq = 16000.0;

        for (int b = 0; b < count; b++)
        {
            double fStart = minFreq * Math.Pow(maxFreq / minFreq, (double)b / count);
            double fEnd = minFreq * Math.Pow(maxFreq / minFreq, (double)(b + 1) / count);

            // Bass bands use the 4096-point FFT (about 12 Hz bins) so low bars move independently;
            // everything above the crossover keeps the short, snappy 1024-point window.
            bool useLong = fEnd <= CrossoverHz;
            int size = useLong ? LongFftSize : FftSize;
            double bw = (double)effectiveRate / size;
            int top = (size / 2) - 1;
            int binStart = Math.Clamp((int)(fStart / bw), 1, top);
            int binEnd = Math.Clamp((int)(fEnd / bw), binStart, top);

            float peakMag = useLong
                ? PeakBinMagnitude(_longReal, _longImag, binStart, binEnd)
                : PeakBinMagnitude(_fftReal, _fftImag, binStart, binEnd);
            float amplitude = peakMag * 4f / size;
            float db = 20f * (float)Math.Log10(Math.Max(amplitude, 1e-6f));
            float tilt = (float)b / count * 9f; // +dB tilt: highs carry less energy than bass
            _bandLevels[b] = Math.Clamp((db + tilt + sensitivityDb + DbFloor) / DbFloor, 0f, 1.5f);
        }
    }

    private static float PeakBinMagnitude(float[] real, float[] imag, int binStart, int binEnd)
    {
        float peakMag = 0f;
        for (int k = binStart; k <= binEnd; k++)
        {
            float r = real[k];
            float im = imag[k];
            float m = (float)Math.Sqrt((r * r) + (im * im));
            if (m > peakMag) peakMag = m;
        }
        return peakMag;
    }

    private void ApplyAutoGainAndSmoothing(int count, float sensitivity)
    {
        float frameMax = 0f;
        for (int b = 0; b < count; b++)
        {
            frameMax = Math.Max(frameMax, _bandLevels[b]);
        }
        _gainRef = frameMax > _gainRef ? frameMax : (_gainRef * 0.97f) + (frameMax * 0.03f);
        _gainRef = Math.Max(_gainRef, 0.35f / sensitivity);
        float norm = 0.95f / _gainRef;

        for (int b = 0; b < count; b++)
        {
            float level = Math.Clamp(_bandLevels[b] * norm, 0f, 1f);
            // Gentle expansion (^1.5) separates beats from the sustained floor without crushing quiet detail.
            _targets[b] = level * (float)Math.Sqrt(level);
        }
        ApplyAttackAndGravity(count);
    }

    /// <summary>Bars jump up almost instantly and fall under accelerating gravity, which reads livelier than an ease-out.</summary>
    private void ApplyAttackAndGravity(int count)
    {
        for (int b = 0; b < count; b++)
        {
            float t = _targets[b];
            float cur = _smoothedBars[b];
            if (t >= cur)
            {
                cur += (t - cur) * 0.9f;
                _fallVelocity[b] = 0f;
            }
            else
            {
                _fallVelocity[b] += FallAccel;
                cur = Math.Max(t, cur - _fallVelocity[b]);
            }
            _smoothedBars[b] = cur < 0.002f ? 0f : cur;
        }
    }

    private void Decay(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _targets[i] = IdleShimmer
                ? 0.03f + (0.025f * (float)Math.Sin((_frame * 0.08) + (i * 0.45)))
                : 0f;
        }
        ApplyAttackAndGravity(count);
    }

    private static void ComputeFft(float[] real, float[] imag)
    {
        int n = real.Length;
        int j = 0;

        for (int i = 0; i < n - 1; i++)
        {
            if (i < j)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imag[i], imag[j]) = (imag[j], imag[i]);
            }
            int k = n / 2;
            while (k <= j)
            {
                j -= k;
                k /= 2;
            }
            j += k;
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double angle = -2.0 * Math.PI / len;
            double wStepReal = Math.Cos(angle);
            double wStepImag = Math.Sin(angle);

            for (int i = 0; i < n; i += len)
            {
                double wReal = 1.0;
                double wImag = 0.0;
                int halfLen = len / 2;

                for (int k = 0; k < halfLen; k++)
                {
                    int u = i + k;
                    int v = i + k + halfLen;

                    double tr = wReal * real[v] - wImag * imag[v];
                    double ti = wReal * imag[v] + wImag * real[v];

                    real[v] = (float)(real[u] - tr);
                    imag[v] = (float)(imag[u] - ti);
                    real[u] = (float)(real[u] + tr);
                    imag[u] = (float)(imag[u] + ti);

                    double nextWReal = wReal * wStepReal - wImag * wStepImag;
                    double nextWImag = wReal * wStepImag + wImag * wStepReal;
                    wReal = nextWReal;
                    wImag = nextWImag;
                }
            }
        }
    }
}

/// <summary>
/// Floating peak-hold caps for a bar display: each cap rides the bar up, holds briefly, then falls
/// under gravity. Call <see cref="Update"/> once per rendered frame with the current 0..1 bands.
/// </summary>
public sealed class SpectrumPeakCaps
{
    private const int HoldFrames = 22;
    private const float FallAccel = 0.0012f;

    private float[] _caps = [];
    private float[] _velocity = [];
    private int[] _hold = [];

    public float[] Update(float[] bands)
    {
        if (_caps.Length != bands.Length)
        {
            _caps = new float[bands.Length];
            _velocity = new float[bands.Length];
            _hold = new int[bands.Length];
        }

        for (int i = 0; i < bands.Length; i++)
        {
            if (bands[i] >= _caps[i])
            {
                _caps[i] = bands[i];
                _hold[i] = HoldFrames;
                _velocity[i] = 0f;
            }
            else if (_hold[i] > 0)
            {
                _hold[i]--;
            }
            else
            {
                _velocity[i] += FallAccel;
                _caps[i] = Math.Max(bands[i], _caps[i] - _velocity[i]);
            }
        }
        return _caps;
    }

    /// <summary>Average of the lowest bars (0..1): drives a brightness pulse on kicks and bass hits.</summary>
    public static float BassEnergy(float[] bands)
    {
        int n = Math.Min(6, bands.Length);
        if (n == 0) return 0f;
        float sum = 0f;
        for (int i = 0; i < n; i++) sum += bands[i];
        return sum / n;
    }
}
