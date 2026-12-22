namespace TalkativeToon.Audio.Models;

public sealed record AudioInputDevice(string Id, string Name, bool IsDefault);

public sealed record SpectralFeatures(
    double Rms,
    double Decibels,
    double ZeroCrossingRate,
    double[] Mfcc);

public sealed record PhonemeScore(
    string PhonemeId,
    string PhonemeName,
    double Similarity,
    bool IsCalibrated);

public sealed record PhonemeDetectionResult(
    string DetectedPhonemeId,
    string DetectedPhonemeName,
    double VolumeDb,
    double VolumeNormalized,
    bool IsAboveNoiseGate,
    IReadOnlyList<PhonemeScore> Scores,
    double HoldRemainingRatio = 0.0,
    double SilenceReleaseProgress = 0.0,
    double HysteresisLead = 0.0);

public sealed class AudioDetectorConfig
{
    public double NoiseGateThresholdDb { get; set; } = -45.0;
    public int PhonemeHoldTimeMs { get; set; } = 55;
    public int SilenceReleaseTimeMs { get; set; } = 80;
    public double HysteresisMargin { get; set; } = 0.08;
}
