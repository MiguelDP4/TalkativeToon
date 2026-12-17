using FluentAssertions;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Theme;

namespace TalkativeToon.Tests.Unit;

public sealed class AppSettingsTests
{
    [Fact]
    public void Defaults_ShouldMatchExpectedInitialConfiguration()
    {
        var settings = new AppSettings();

        settings.Theme.Should().Be(AppThemePreference.Dark);
        settings.Language.Should().Be(LanguagePreference.Auto);
        settings.NoiseGateThresholdDb.Should().Be(-45.0);
        settings.PhonemeHoldTimeMs.Should().Be(55);
        settings.SilenceReleaseTimeMs.Should().Be(80);
        settings.HysteresisMargin.Should().Be(0.08);
        settings.StageBackgroundMode.Should().Be(StageBackgroundMode.ChromaGreen);
        settings.StageCustomBackgroundHex.Should().Be("#00FF00");
        settings.StageAlwaysOnTop.Should().BeFalse();
        settings.StageBorderless.Should().BeFalse();
        settings.StageFlipHorizontal.Should().BeFalse();
    }

    [Fact]
    public void Normalize_ShouldClampOutOfRangeValuesAndFixInvalidEnumsAndHex()
    {
        var settings = new AppSettings
        {
            Theme = (AppThemePreference)99,
            Language = (LanguagePreference)99,
            StageBackgroundMode = (StageBackgroundMode)99,
            NoiseGateThresholdDb = -150.0,
            PhonemeHoldTimeMs = 1,
            SilenceReleaseTimeMs = 9999,
            HysteresisMargin = 2.5,
            MainWindowWidth = 100,
            MainWindowHeight = 9000,
            StageWindowWidth = 50,
            StageWindowHeight = 5000,
            StageCustomBackgroundHex = "not-a-color"
        };

        settings.Normalize();

        settings.Theme.Should().Be(AppThemePreference.Dark);
        settings.Language.Should().Be(LanguagePreference.Auto);
        settings.StageBackgroundMode.Should().Be(StageBackgroundMode.ChromaGreen);
        settings.NoiseGateThresholdDb.Should().Be(-90.0);
        settings.PhonemeHoldTimeMs.Should().Be(10);
        settings.SilenceReleaseTimeMs.Should().Be(1000);
        settings.HysteresisMargin.Should().Be(0.5);
        settings.MainWindowWidth.Should().Be(720);
        settings.MainWindowHeight.Should().Be(2160);
        settings.StageWindowWidth.Should().Be(240);
        settings.StageWindowHeight.Should().Be(2160);
        settings.StageCustomBackgroundHex.Should().Be("#00FF00");
    }

    [Fact]
    public void Normalize_ShouldUppercaseValidHexColor()
    {
        var settings = new AppSettings { StageCustomBackgroundHex = "#1c7293" };
        settings.Normalize();
        settings.StageCustomBackgroundHex.Should().Be("#1C7293");
    }

    [Fact]
    public void Clone_ShouldProduceIndependentCopy()
    {
        var original = new AppSettings
        {
            Theme = AppThemePreference.Light,
            Language = LanguagePreference.Spanish,
            AudioDeviceId = "mic-1",
            LastAvatarPath = "avatar.ttoon",
            LastVoiceProfilePath = "lesly.voice",
            StageAlwaysOnTop = true,
            StageBorderless = true,
            StageFlipHorizontal = true
        };

        var copy = original.Clone();
        copy.Theme = AppThemePreference.Dark;

        original.Theme.Should().Be(AppThemePreference.Light);
        copy.Language.Should().Be(LanguagePreference.Spanish);
        copy.AudioDeviceId.Should().Be("mic-1");
        copy.LastAvatarPath.Should().Be("avatar.ttoon");
        copy.LastVoiceProfilePath.Should().Be("lesly.voice");
        copy.StageAlwaysOnTop.Should().BeTrue();
        copy.StageBorderless.Should().BeTrue();
        copy.StageFlipHorizontal.Should().BeTrue();
    }

    [Theory]
    [InlineData(StageBackgroundMode.Transparent, null, null)]
    [InlineData(StageBackgroundMode.ChromaGreen, null, "#00FF00")]
    [InlineData(StageBackgroundMode.ChromaMagenta, null, "#FF00FF")]
    [InlineData(StageBackgroundMode.ChromaBlue, null, "#0000FF")]
    [InlineData(StageBackgroundMode.Custom, "#1c7293", "#1C7293")]
    [InlineData(StageBackgroundMode.Custom, "  ", "#00FF00")]
    [InlineData((StageBackgroundMode)999, null, "#00FF00")]
    public void KromaPalette_ResolveStageBackgroundHex_ShouldReturnExpectedHex(
        StageBackgroundMode mode, string? customHex, string? expected)
    {
        KromaPalette.ResolveStageBackgroundHex(mode, customHex).Should().Be(expected);
    }
}
