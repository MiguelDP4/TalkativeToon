using FluentAssertions;
using TalkativeToon.Audio.Dsp;

namespace TalkativeToon.Tests.Unit;

public sealed class MfccExtractorTests
{
    public static float[] GenerateTone(double freq1Hz, double freq2Hz, int length = 512, int sampleRate = 16000, float amplitude = 0.5f)
    {
        var buffer = new float[length];
        for (int i = 0; i < length; i++)
        {
            double t = (double)i / sampleRate;
            double v = 0.6 * Math.Sin(2.0 * Math.PI * freq1Hz * t) + 0.4 * Math.Sin(2.0 * Math.PI * freq2Hz * t);
            buffer[i] = (float)(amplitude * v);
        }

        return buffer;
    }

    [Fact]
    public void Constructor_ShouldValidateArguments()
    {
        Action badRate = () => _ = new MfccExtractor(sampleRate: 0);
        Action badFrame = () => _ = new MfccExtractor(frameSize: 500);
        Action badMfcc = () => _ = new MfccExtractor(mfccCount: 30, melFilterCount: 26);

        badRate.Should().Throw<ArgumentOutOfRangeException>();
        badFrame.Should().Throw<ArgumentException>();
        badMfcc.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Extract_EmptyOrSilence_ShouldReturnSilenceFloorAndZeroRms()
    {
        var extractor = new MfccExtractor();

        var empty = extractor.Extract(ReadOnlySpan<float>.Empty);
        empty.Rms.Should().Be(0.0);
        empty.Decibels.Should().Be(-90.0);
        empty.ZeroCrossingRate.Should().Be(0.0);
        empty.Mfcc.Length.Should().Be(13);

        var zeros = extractor.Extract(new float[512]);
        zeros.Rms.Should().Be(0.0);
        zeros.Decibels.Should().Be(-90.0);
    }

    [Fact]
    public void Extract_ShouldDistinguishLowVowelFromHighFricativeAndBeVolumeInvariant()
    {
        var extractor = new MfccExtractor(sampleRate: 16000, frameSize: 512, mfccCount: 13);

        var vowelQuiet = GenerateTone(700, 1200, amplitude: 0.2f);
        var vowelLoud = GenerateTone(700, 1200, amplitude: 0.8f);
        var fricative = GenerateTone(4200, 5600, amplitude: 0.5f);

        var fQuiet = extractor.Extract(vowelQuiet);
        var fLoud = extractor.Extract(vowelLoud);
        var fFric = extractor.Extract(fricative);

        fLoud.Decibels.Should().BeGreaterThan(fQuiet.Decibels);
        fFric.ZeroCrossingRate.Should().BeGreaterThan(fLoud.ZeroCrossingRate * 2.0);

        double sameVowelSim = PhonemeClassifier.ComputeFeatureSimilarity(fQuiet.Mfcc, fQuiet.ZeroCrossingRate, fLoud.Mfcc, fLoud.ZeroCrossingRate);
        double vowelVsFricSim = PhonemeClassifier.ComputeFeatureSimilarity(fLoud.Mfcc, fLoud.ZeroCrossingRate, fFric.Mfcc, fFric.ZeroCrossingRate);

        sameVowelSim.Should().BeGreaterThan(0.95);
        sameVowelSim.Should().BeGreaterThan(vowelVsFricSim);
    }

    [Theory]
    [InlineData(-90.0, 0.0)]
    [InlineData(-60.0, 0.0)]
    [InlineData(-30.0, 0.5)]
    [InlineData(0.0, 1.0)]
    [InlineData(10.0, 1.0)]
    public void NormalizeDbToUnit_ShouldClampBetweenZeroAndOne(double db, double expected)
    {
        MfccExtractor.NormalizeDbToUnit(db).Should().BeApproximately(expected, 1e-6);
    }
}
