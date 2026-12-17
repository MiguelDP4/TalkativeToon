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

        // Calibrate "a" ignoring silence frames
        calibrator.BeginCalibration("a");
        calibrator.IsCalibrating.Should().BeTrue();
        calibrator.TargetPhonemeId.Should().Be("a");

        var silence = extractor.Extract(new float[512]);
        calibrator.TryAddFrame(silence, -45.0).Should().BeFalse();

        var toneA = extractor.Extract(MfccExtractorTests.GenerateTone(730, 1150, amplitude: 0.6f));
        calibrator.TryAddFrame(toneA, -45.0).Should().BeTrue();
        calibrator.TryAddFrame(toneA, -45.0).Should().BeTrue();
        calibrator.CapturedFrameCount.Should().Be(2);

        calibrator.CompleteCalibration(profile).Should().BeTrue();
        calibrator.IsCalibrating.Should().BeFalse();

        var sampleA = profile.Phonemes.First(p => p.PhonemeId == "a");
        sampleA.IsCalibrated.Should().BeTrue();
        sampleA.FrameCount.Should().Be(2);
        sampleA.MfccCentroid.Length.Should().Be(13);

        // Cannot calibrate silence phoneme
        calibrator.BeginCalibration("closed");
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

        calibrator.BeginCalibration("a");
        calibrator.TryAddFrame(featA, -45.0);
        calibrator.CompleteCalibration(profile);

        calibrator.BeginCalibration("i");
        calibrator.TryAddFrame(featI, -45.0);
        calibrator.CompleteCalibration(profile);

        calibrator.BeginCalibration("sf");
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

        // 1. Silence stays closed
        var r0 = classifier.Classify(featSilence, profile, config, timestampMs: 0);
        r0.DetectedPhonemeId.Should().Be("closed");
        r0.IsAboveNoiseGate.Should().BeFalse();

        // 2. Vowel A opens immediately from silence
        var r1 = classifier.Classify(featA, profile, config, timestampMs: 20);
        r1.DetectedPhonemeId.Should().Be("a");
        r1.IsAboveNoiseGate.Should().BeTrue();

        // 3. Vowel I before HoldTime (20 + 20 < 60ms) is held on A
        var r2 = classifier.Classify(featI, profile, config, timestampMs: 40);
        r2.DetectedPhonemeId.Should().Be("a");

        // 4. Vowel I after HoldTime (>= 80ms) switches to I
        var r3 = classifier.Classify(featI, profile, config, timestampMs: 100);
        r3.DetectedPhonemeId.Should().Be("i");

        // 5. Fricative S/F after HoldTime switches to sf
        var r4 = classifier.Classify(featSf, profile, config, timestampMs: 180);
        r4.DetectedPhonemeId.Should().Be("sf");

        // 6. Brief silence shorter than SilenceReleaseTimeMs keeps sf
        var r5 = classifier.Classify(featSilence, profile, config, timestampMs: 200);
        r5.DetectedPhonemeId.Should().Be("sf");

        // 7. Silence lasting >= SilenceReleaseTimeMs closes mouth
        var r6 = classifier.Classify(featSilence, profile, config, timestampMs: 290);
        r6.DetectedPhonemeId.Should().Be("closed");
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
        r1.DetectedPhonemeId.Should().Be("a");

        var r2 = classifier.Classify(fricative, profile, config, timestampMs: 100);
        r2.DetectedPhonemeId.Should().Be("sf");

        PhonemeClassifier.ComputeFeatureSimilarity(Array.Empty<double>(), 0, Array.Empty<double>(), 0).Should().Be(0.0);
    }
}
