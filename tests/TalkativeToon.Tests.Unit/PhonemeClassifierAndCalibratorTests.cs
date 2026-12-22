using FluentAssertions;
using TalkativeToon.Audio.Dsp;
using TalkativeToon.Audio.Models;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Tests.Unit;

public sealed class PhonemeClassifierAndCalibratorTests
{
    [Fact]
    public void Calibrator_ShouldAverageFramesAboveNoiseGateAndRejectInvalidCases()
    {
        var extractor = new MfccExtractor();
        var calibrator = new VoiceCalibrator();
        var profile = VoiceProfile.CreateDefault();

        Action badId = () => calibrator.BeginCalibration(" ");
        badId.Should().Throw<ArgumentException>();

        // Complete without starting -> false
        calibrator.CompleteCalibration(profile).Should().BeFalse();

        // Calibrate "ae" ignoring silence frames
        calibrator.BeginCalibration("ae");
        calibrator.IsCalibrating.Should().BeTrue();
        calibrator.TargetPhonemeId.Should().Be("ae");

        var silence = extractor.Extract(new float[512]);
        calibrator.TryAddFrame(silence, -45.0).Should().BeFalse();

        var toneA = extractor.Extract(MfccExtractorTests.GenerateTone(730, 1150, amplitude: 0.6f));
        calibrator.TryAddFrame(toneA, -45.0).Should().BeTrue();
        calibrator.TryAddFrame(toneA, -45.0).Should().BeTrue();
        calibrator.CapturedFrameCount.Should().Be(2);

        calibrator.CompleteCalibration(profile).Should().BeTrue();
        calibrator.IsCalibrating.Should().BeFalse();

        var sampleAe = profile.Phonemes.First(p => p.PhonemeId == "ae");
        sampleAe.IsCalibrated.Should().BeTrue();
        sampleAe.FrameCount.Should().Be(2);
        sampleAe.MfccCentroid.Length.Should().Be(13);

        // Cannot calibrate silence phoneme
        calibrator.BeginCalibration("bmp");
        calibrator.TryAddFrame(toneA, -45.0);
        calibrator.CompleteCalibration(profile).Should().BeFalse();
    }

    [Fact]
    public void Classifier_ShouldDistinguishCalibratedPhonemesAndRespectHoldAndReleaseTimes()
    {
        var extractor = new MfccExtractor();
        var profile = VoiceProfile.CreateDefault();
        var calibrator = new VoiceCalibrator();

        var featA = extractor.Extract(MfccExtractorTests.GenerateTone(750, 1200, amplitude: 0.6f));
        var featI = extractor.Extract(MfccExtractorTests.GenerateTone(300, 2400, amplitude: 0.6f));
        var featSf = extractor.Extract(MfccExtractorTests.GenerateTone(4500, 6000, amplitude: 0.5f));
        var featSilence = extractor.Extract(new float[512]);

        calibrator.BeginCalibration("ae");
        calibrator.TryAddFrame(featA, -45.0);
        calibrator.CompleteCalibration(profile);

        calibrator.BeginCalibration("cdgknstxyz");
        calibrator.TryAddFrame(featI, -45.0);
        calibrator.CompleteCalibration(profile);

        calibrator.BeginCalibration("fv");
        calibrator.TryAddFrame(featSf, -45.0);
        calibrator.CompleteCalibration(profile);

        var classifier = new PhonemeClassifier(profile);
        var config = new AudioDetectorConfig
        {
            NoiseGateThresholdDb = -45.0,
            PhonemeHoldTimeMs = 60,
            SilenceReleaseTimeMs = 80,
            HysteresisMargin = 0.05
        };

        // 1. Silence stays closed (bmp)
        var r0 = classifier.Classify(featSilence, profile, config, timestampMs: 0);
        r0.DetectedPhonemeId.Should().Be("bmp");
        r0.IsAboveNoiseGate.Should().BeFalse();

        // 2. Vowel AE opens immediately from silence
        var r1 = classifier.Classify(featA, profile, config, timestampMs: 20);
        r1.DetectedPhonemeId.Should().Be("ae");
        r1.IsAboveNoiseGate.Should().BeTrue();

        // 3. CDGKNSTXYZ before HoldTime (20 + 20 < 60ms) is held on AE
        var r2 = classifier.Classify(featI, profile, config, timestampMs: 40);
        r2.DetectedPhonemeId.Should().Be("ae");
        r2.HoldRemainingRatio.Should().BeGreaterThan(0.0);
        r2.HysteresisLead.Should().BeGreaterThan(0.0);

        // 4. CDGKNSTXYZ after HoldTime (>= 80ms) switches
        var r3 = classifier.Classify(featI, profile, config, timestampMs: 100);
        r3.DetectedPhonemeId.Should().Be("cdgknstxyz");

        // 5. Fricative FV after HoldTime switches to fv
        var r4 = classifier.Classify(featSf, profile, config, timestampMs: 180);
        r4.DetectedPhonemeId.Should().Be("fv");

        // 6. Brief silence shorter than SilenceReleaseTimeMs keeps fv and reports release progress
        var r5 = classifier.Classify(featSilence, profile, config, timestampMs: 200);
        r5.DetectedPhonemeId.Should().Be("fv");
        r5.SilenceReleaseProgress.Should().BeGreaterThanOrEqualTo(0.0);

        var r5Mid = classifier.Classify(featSilence, profile, config, timestampMs: 240);
        r5Mid.DetectedPhonemeId.Should().Be("fv");
        r5Mid.SilenceReleaseProgress.Should().BeApproximately(0.5, 0.05);

        // 7. Silence lasting >= SilenceReleaseTimeMs closes mouth to bmp
        var r6 = classifier.Classify(featSilence, profile, config, timestampMs: 290);
        r6.DetectedPhonemeId.Should().Be("bmp");
    }

    [Fact]
    public void Classifier_UncalibratedFallback_ShouldRespondToVoiceImmediately()
    {
        var extractor = new MfccExtractor();
        var profile = VoiceProfile.CreateDefault();
        var classifier = new PhonemeClassifier(profile);
        var config = new AudioDetectorConfig { NoiseGateThresholdDb = -45.0, PhonemeHoldTimeMs = 10, HysteresisMargin = 0.01 };

        var loudVowel = extractor.Extract(MfccExtractorTests.GenerateTone(700, 1200, amplitude: 0.7f));
        var fricative = extractor.Extract(MfccExtractorTests.GenerateTone(4800, 6200, amplitude: 0.5f));

        var r1 = classifier.Classify(loudVowel, profile, config, timestampMs: 20);
        r1.DetectedPhonemeId.Should().Be("ae");

        var r2 = classifier.Classify(fricative, profile, config, timestampMs: 100);
        r2.DetectedPhonemeId.Should().Be("fv");

        PhonemeClassifier.ComputeFeatureSimilarity(Array.Empty<double>(), 0, Array.Empty<double>(), 0).Should().Be(0.0);
    }
}
