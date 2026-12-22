using TalkativeToon.Audio.Models;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Audio.Dsp;

/// <summary>
/// Real-time spectral phoneme classifier using cosine similarity against calibrated MFCC centroids,
/// with Noise Gate, Hold Time, Hysteresis Margin, and Silence Release Time to eliminate mouth flicker.
/// </summary>
public sealed class PhonemeClassifier
{
    private const double ZcrWeight = 6.0;

    private string _activePhonemeId;
    private string _activePhonemeName;
    private double _lastSwitchMs = double.NegativeInfinity;
    private double _silenceStartMs = double.NegativeInfinity;

    public PhonemeClassifier(VoiceProfile? initialProfile = null)
    {
        var silence = (initialProfile ?? VoiceProfile.CreateDefault()).GetSilencePhoneme();
        _activePhonemeId = silence.PhonemeId;
        _activePhonemeName = silence.PhonemeName;
    }

    public void Reset(VoiceProfile profile)
    {
        var silence = profile.GetSilencePhoneme();
        _activePhonemeId = silence.PhonemeId;
        _activePhonemeName = silence.PhonemeName;
        _lastSwitchMs = double.NegativeInfinity;
        _silenceStartMs = double.NegativeInfinity;
    }

    public PhonemeDetectionResult Classify(
        SpectralFeatures features,
        VoiceProfile profile,
        AudioDetectorConfig config,
        double timestampMs)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(config);

        var silence = profile.GetSilencePhoneme();
        bool isAboveGate = features.Decibels >= config.NoiseGateThresholdDb;
        double normalizedVol = MfccExtractor.NormalizeDbToUnit(features.Decibels);

        var scores = new List<PhonemeScore>(profile.Phonemes.Count);
        var calibratedNonSilence = profile.Phonemes
            .Where(p => !p.IsSilence && p.IsCalibrated)
            .ToList();

        if (!isAboveGate)
        {
            if (double.IsNegativeInfinity(_silenceStartMs))
            {
                _silenceStartMs = timestampMs;
            }

            double silenceElapsed = timestampMs - _silenceStartMs;
            double releaseProgress = config.SilenceReleaseTimeMs > 0
                ? Math.Clamp(silenceElapsed / config.SilenceReleaseTimeMs, 0.0, 1.0)
                : 1.0;

            bool alreadyClosed = string.Equals(_activePhonemeId, silence.PhonemeId, StringComparison.OrdinalIgnoreCase);
            if (silenceElapsed >= config.SilenceReleaseTimeMs || alreadyClosed)
            {
                _activePhonemeId = silence.PhonemeId;
                _activePhonemeName = silence.PhonemeName;
                _lastSwitchMs = timestampMs;
                releaseProgress = alreadyClosed ? 0.0 : 1.0;
            }

            foreach (var p in profile.Phonemes)
            {
                scores.Add(new PhonemeScore(
                    p.PhonemeId,
                    p.PhonemeName,
                    p.IsSilence ? 1.0 : 0.0,
                    p.IsCalibrated));
            }

            return new PhonemeDetectionResult(
                _activePhonemeId,
                _activePhonemeName,
                features.Decibels,
                normalizedVol,
                false,
                scores,
                HoldRemainingRatio: 0.0,
                SilenceReleaseProgress: releaseProgress,
                HysteresisLead: 0.0);
        }

        // Above noise gate: clear pending silence timer
        _silenceStartMs = double.NegativeInfinity;

        string bestId = silence.PhonemeId;
        string bestName = silence.PhonemeName;
        double bestScore = -1.0;
        double currentActiveScore = 0.0;

        if (calibratedNonSilence.Count > 0)
        {
            foreach (var phoneme in profile.Phonemes)
            {
                if (phoneme.IsSilence)
                {
                    scores.Add(new PhonemeScore(phoneme.PhonemeId, phoneme.PhonemeName, 0.0, true));
                    continue;
                }

                double sim = phoneme.IsCalibrated
                    ? ComputeFeatureSimilarity(features.Mfcc, features.ZeroCrossingRate, phoneme.MfccCentroid, phoneme.AverageZcr)
                    : 0.0;

                scores.Add(new PhonemeScore(phoneme.PhonemeId, phoneme.PhonemeName, sim, phoneme.IsCalibrated));

                if (string.Equals(phoneme.PhonemeId, _activePhonemeId, StringComparison.OrdinalIgnoreCase))
                {
                    currentActiveScore = sim;
                }

                if (phoneme.IsCalibrated && sim > bestScore)
                {
                    bestScore = sim;
                    bestId = phoneme.PhonemeId;
                    bestName = phoneme.PhonemeName;
                }
            }
        }
        else
        {
            // Fallback heuristic when no phonemes are calibrated yet so users can test immediately
            (bestId, bestName, bestScore) = ClassifyUncalibratedFallback(features, profile, scores);
            currentActiveScore = scores.FirstOrDefault(s =>
                string.Equals(s.PhonemeId, _activePhonemeId, StringComparison.OrdinalIgnoreCase))?.Similarity ?? 0.0;
        }

        bool isCurrentlySilence = string.Equals(_activePhonemeId, silence.PhonemeId, StringComparison.OrdinalIgnoreCase);
        double elapsedSinceSwitch = double.IsNegativeInfinity(_lastSwitchMs) ? config.PhonemeHoldTimeMs : Math.Max(0.0, timestampMs - _lastSwitchMs);
        bool holdElapsed = elapsedSinceSwitch >= config.PhonemeHoldTimeMs;
        double lead = Math.Max(0.0, bestScore - currentActiveScore);
        bool beatsHysteresis = isCurrentlySilence || lead >= config.HysteresisMargin;

        if (!string.Equals(bestId, _activePhonemeId, StringComparison.OrdinalIgnoreCase) &&
            (isCurrentlySilence || (holdElapsed && beatsHysteresis)))
        {
            _activePhonemeId = bestId;
            _activePhonemeName = bestName;
            _lastSwitchMs = timestampMs;
            elapsedSinceSwitch = 0.0;
        }

        double holdRemainingRatio = config.PhonemeHoldTimeMs > 0
            ? Math.Clamp(1.0 - (elapsedSinceSwitch / config.PhonemeHoldTimeMs), 0.0, 1.0)
            : 0.0;

        return new PhonemeDetectionResult(
            _activePhonemeId,
            _activePhonemeName,
            features.Decibels,
            normalizedVol,
            true,
            scores,
            HoldRemainingRatio: holdRemainingRatio,
            SilenceReleaseProgress: 0.0,
            HysteresisLead: lead);
    }

    public static double ComputeFeatureSimilarity(
        double[] liveMfcc,
        double liveZcr,
        double[] targetMfcc,
        double targetZcr)
    {
        int len = Math.Min(liveMfcc.Length, targetMfcc.Length);
        if (len == 0)
            return 0.0;

        double dot = 0.0;
        double normA = 0.0;
        double normB = 0.0;

        for (int i = 0; i < len; i++)
        {
            double a = liveMfcc[i];
            double b = targetMfcc[i];
            dot += a * b;
            normA += a * a;
            normB += b * b;
        }

        double zA = liveZcr * ZcrWeight;
        double zB = targetZcr * ZcrWeight;
        dot += zA * zB;
        normA += zA * zA;
        normB += zB * zB;

        double denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        if (denom <= 1e-12)
            return 0.0;

        // Map cosine similarity [-1, 1] -> [0, 1]
        return Math.Clamp((dot / denom + 1.0) * 0.5, 0.0, 1.0);
    }

    private static (string Id, string Name, double Score) ClassifyUncalibratedFallback(
        SpectralFeatures features,
        VoiceProfile profile,
        List<PhonemeScore> scores)
    {
        var nonSilence = profile.Phonemes.Where(p => !p.IsSilence).ToList();
        if (nonSilence.Count == 0)
        {
            var silence = profile.GetSilencePhoneme();
            scores.Add(new PhonemeScore(silence.PhonemeId, silence.PhonemeName, 1.0, true));
            return (silence.PhonemeId, silence.PhonemeName, 1.0);
        }

        // Heuristic: high ZCR -> fricative (FV / CDGKNSTXYZ), louder mid -> AE, medium -> CDGKNSTXYZ / O
        string targetId = features.ZeroCrossingRate > 0.24
            ? "fv"
            : features.Decibels > -22.0
                ? "ae"
                : features.ZeroCrossingRate > 0.12
                    ? "cdgknstxyz"
                    : "o";

        var matched = nonSilence.FirstOrDefault(p => string.Equals(p.PhonemeId, targetId, StringComparison.OrdinalIgnoreCase))
                      ?? nonSilence[0];

        foreach (var p in profile.Phonemes)
        {
            double s = string.Equals(p.PhonemeId, matched.PhonemeId, StringComparison.OrdinalIgnoreCase) ? 0.75 : 0.1;
            if (p.IsSilence) s = 0.0;
            scores.Add(new PhonemeScore(p.PhonemeId, p.PhonemeName, s, p.IsCalibrated));
        }

        return (matched.PhonemeId, matched.PhonemeName, 0.75);
    }
}
