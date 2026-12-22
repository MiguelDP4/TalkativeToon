using TalkativeToon.Audio.Models;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Audio.Dsp;

/// <summary>
/// Accumulates spectral frames above the Noise Gate during guided calibration
/// and produces an averaged MFCC + ZCR centroid for a target phoneme.
/// </summary>
public sealed class VoiceCalibrator
{
    private readonly List<SpectralFeatures> _capturedFrames = new();
    private string? _targetPhonemeId;

    public bool IsCalibrating => _targetPhonemeId is not null;
    public string? TargetPhonemeId => _targetPhonemeId;
    public int CapturedFrameCount => _capturedFrames.Count;

    public void BeginCalibration(string phonemeId)
    {
        if (string.IsNullOrWhiteSpace(phonemeId))
            throw new ArgumentException("Phoneme ID is required.", nameof(phonemeId));

        _targetPhonemeId = phonemeId;
        _capturedFrames.Clear();
    }

    public bool TryAddFrame(SpectralFeatures features, double noiseGateThresholdDb)
    {
        ArgumentNullException.ThrowIfNull(features);

        if (!IsCalibrating || features.Decibels < noiseGateThresholdDb || features.Mfcc.Length == 0)
        {
            return false;
        }

        _capturedFrames.Add(features);
        return true;
    }

    public bool CompleteCalibration(VoiceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (!IsCalibrating || _capturedFrames.Count == 0)
        {
            Cancel();
            return false;
        }

        var phoneme = profile.Phonemes.FirstOrDefault(p =>
            string.Equals(p.PhonemeId, _targetPhonemeId, StringComparison.OrdinalIgnoreCase));

        if (phoneme is null || phoneme.IsSilence)
        {
            Cancel();
            return false;
        }

        int mfccLen = _capturedFrames[0].Mfcc.Length;
        var centroid = new double[mfccLen];
        double sumZcr = 0.0;

        foreach (var frame in _capturedFrames)
        {
            for (int i = 0; i < mfccLen && i < frame.Mfcc.Length; i++)
            {
                centroid[i] += frame.Mfcc[i];
            }

            sumZcr += frame.ZeroCrossingRate;
        }

        int count = _capturedFrames.Count;
        for (int i = 0; i < mfccLen; i++)
        {
            centroid[i] /= count;
        }

        phoneme.MfccCentroid = centroid;
        phoneme.AverageZcr = sumZcr / count;
        phoneme.FrameCount = count;

        Cancel();
        return true;
    }

    public void Cancel()
    {
        _targetPhonemeId = null;
        _capturedFrames.Clear();
    }
}
