using TalkativeToon.Audio.Models;

namespace TalkativeToon.Audio.Dsp;

/// <summary>
/// Pure C# spectral feature extractor (RMS, dB, Zero-Crossing Rate, and MFCC)
/// using a pre-computed Hann window, Radix-2 Cooley-Tukey FFT, Mel filterbank, and DCT-II.
/// Zero local AI models; designed for &lt;1ms per frame CPU overhead.
/// </summary>
public sealed class MfccExtractor
{
    public int SampleRate { get; }
    public int FrameSize { get; }
    public int MfccCount { get; }
    public int MelFilterCount { get; }

    private readonly double[] _hannWindow;
    private readonly double[][] _melFilterbank;
    private readonly double[,] _dctMatrix;

    public MfccExtractor(int sampleRate = 16000, int frameSize = 512, int mfccCount = 13, int melFilterCount = 26)
    {
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (frameSize <= 0 || (frameSize & (frameSize - 1)) != 0)
            throw new ArgumentException("Frame size must be a positive power of 2.", nameof(frameSize));
        if (mfccCount <= 0 || mfccCount > melFilterCount)
            throw new ArgumentOutOfRangeException(nameof(mfccCount));

        SampleRate = sampleRate;
        FrameSize = frameSize;
        MfccCount = mfccCount;
        MelFilterCount = melFilterCount;

        _hannWindow = BuildHannWindow(frameSize);
        _melFilterbank = BuildMelFilterbank(sampleRate, frameSize, melFilterCount, 80.0, sampleRate / 2.0);
        _dctMatrix = BuildDctMatrix(mfccCount, melFilterCount);
    }

    public SpectralFeatures Extract(ReadOnlySpan<float> samples)
    {
        if (samples.Length == 0)
        {
            return new SpectralFeatures(0.0, -90.0, 0.0, new double[MfccCount]);
        }

        var n = Math.Min(samples.Length, FrameSize);

        // 1. RMS, dB, and Zero-Crossing Rate
        double sumSquares = 0.0;
        int zeroCrossings = 0;
        for (int i = 0; i < n; i++)
        {
            double s = samples[i];
            sumSquares += s * s;
            if (i > 0 && ((samples[i - 1] >= 0f && samples[i] < 0f) || (samples[i - 1] < 0f && samples[i] >= 0f)))
            {
                zeroCrossings++;
            }
        }

        double rms = Math.Sqrt(sumSquares / n);
        double db = rms > 1e-9 ? Math.Max(-90.0, 20.0 * Math.Log10(rms)) : -90.0;
        double zcr = n > 1 ? (double)zeroCrossings / (n - 1) : 0.0;

        // 2. Pre-emphasis + Hann Window
        var real = new double[FrameSize];
        var imag = new double[FrameSize];
        for (int i = 0; i < n; i++)
        {
            double preEmphasized = i == 0 ? samples[0] : samples[i] - 0.97 * samples[i - 1];
            real[i] = preEmphasized * _hannWindow[i];
        }

        // 3. In-place Radix-2 FFT
        ComputeFft(real, imag);

        // 4. Power spectrum (first N/2 + 1 bins)
        int spectrumLength = FrameSize / 2 + 1;
        var powerSpectrum = new double[spectrumLength];
        for (int i = 0; i < spectrumLength; i++)
        {
            powerSpectrum[i] = (real[i] * real[i] + imag[i] * imag[i]) / FrameSize;
        }

        // 5. Mel Filterbank log energies
        var logMel = new double[MelFilterCount];
        for (int m = 0; m < MelFilterCount; m++)
        {
            double energy = 0.0;
            var filter = _melFilterbank[m];
            for (int k = 0; k < spectrumLength; k++)
            {
                energy += powerSpectrum[k] * filter[k];
            }

            logMel[m] = Math.Log(Math.Max(energy, 1e-12));
        }

        // 6. DCT-II -> MFCC coefficients (skipping c0 energy term by using indices 1..MfccCount)
        var mfcc = new double[MfccCount];
        for (int c = 0; c < MfccCount; c++)
        {
            double sum = 0.0;
            for (int m = 0; m < MelFilterCount; m++)
            {
                sum += logMel[m] * _dctMatrix[c, m];
            }

            mfcc[c] = sum;
        }

        return new SpectralFeatures(rms, db, zcr, mfcc);
    }

    public static double NormalizeDbToUnit(double db, double minDb = -60.0, double maxDb = 0.0) =>
        Math.Clamp((db - minDb) / (maxDb - minDb), 0.0, 1.0);

    private static double[] BuildHannWindow(int size)
    {
        var window = new double[size];
        for (int i = 0; i < size; i++)
        {
            window[i] = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (size - 1)));
        }

        return window;
    }

    private static double HzToMel(double hz) => 2595.0 * Math.Log10(1.0 + hz / 700.0);
    private static double MelToHz(double mel) => 700.0 * (Math.Pow(10.0, mel / 2595.0) - 1.0);

    private static double[][] BuildMelFilterbank(int sampleRate, int frameSize, int filterCount, double lowHz, double highHz)
    {
        int spectrumLength = frameSize / 2 + 1;
        double lowMel = HzToMel(lowHz);
        double highMel = HzToMel(highHz);

        var binPoints = new int[filterCount + 2];
        for (int i = 0; i < binPoints.Length; i++)
        {
            double mel = lowMel + (highMel - lowMel) * i / (filterCount + 1);
            double hz = MelToHz(mel);
            binPoints[i] = (int)Math.Floor((frameSize + 1) * hz / sampleRate);
            binPoints[i] = Math.Clamp(binPoints[i], 0, spectrumLength - 1);
        }

        var bank = new double[filterCount][];
        for (int m = 0; m < filterCount; m++)
        {
            var filter = new double[spectrumLength];
            int left = binPoints[m];
            int center = binPoints[m + 1];
            int right = binPoints[m + 2];

            if (center > left)
            {
                for (int k = left; k < center; k++)
                    filter[k] = (double)(k - left) / (center - left);
            }

            if (right > center)
            {
                for (int k = center; k <= right; k++)
                    filter[k] = (double)(right - k) / (right - center);
            }

            bank[m] = filter;
        }

        return bank;
    }

    private static double[,] BuildDctMatrix(int mfccCount, int melFilterCount)
    {
        var matrix = new double[mfccCount, melFilterCount];
        double scale = Math.Sqrt(2.0 / melFilterCount);
        for (int c = 0; c < mfccCount; c++)
        {
            int coeffIndex = c + 1; // Skip c0 (overall volume) for volume-invariant phoneme matching
            for (int m = 0; m < melFilterCount; m++)
            {
                matrix[c, m] = scale * Math.Cos(Math.PI * coeffIndex * (m + 0.5) / melFilterCount);
            }
        }

        return matrix;
    }

    private static void ComputeFft(double[] real, double[] imag)
    {
        int n = real.Length;
        int j = 0;
        for (int i = 0; i < n; i++)
        {
            if (i < j)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imag[i], imag[j]) = (imag[j], imag[i]);
            }

            int m = n >> 1;
            while (m >= 1 && j >= m)
            {
                j -= m;
                m >>= 1;
            }

            j += m;
        }

        for (int size = 2; size <= n; size <<= 1)
        {
            int halfSize = size >> 1;
            double angleStep = -2.0 * Math.PI / size;
            for (int i = 0; i < n; i += size)
            {
                for (int k = 0; k < halfSize; k++)
                {
                    double angle = k * angleStep;
                    double cos = Math.Cos(angle);
                    double sin = Math.Sin(angle);

                    int even = i + k;
                    int odd = even + halfSize;

                    double tReal = cos * real[odd] - sin * imag[odd];
                    double tImag = sin * real[odd] + cos * imag[odd];

                    real[odd] = real[even] - tReal;
                    imag[odd] = imag[even] - tImag;
                    real[even] += tReal;
                    imag[even] += tImag;
                }
            }
        }
    }
}
