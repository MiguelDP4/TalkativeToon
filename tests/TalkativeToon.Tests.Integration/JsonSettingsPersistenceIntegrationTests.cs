using FluentAssertions;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;

namespace TalkativeToon.Tests.Integration;

public sealed class JsonSettingsPersistenceIntegrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public JsonSettingsPersistenceIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonTests_" + Guid.NewGuid().ToString("N"));
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    [Fact]
    public void SaveAndReload_AcrossServiceInstances_ShouldPersistAllSettings()
    {
        var writer = new JsonSettingsService(_settingsPath);
        AppSettings? eventPayload = null;
        writer.SettingsChanged += (_, updated) => eventPayload = updated;

        writer.Update(s =>
        {
            s.Theme = AppThemePreference.Light;
            s.Language = LanguagePreference.Spanish;
            s.NoiseGateThresholdDb = -38.5;
            s.PhonemeHoldTimeMs = 65;
            s.StageBackgroundMode = StageBackgroundMode.ChromaMagenta;
            s.StageFlipHorizontal = true;
            s.MainWindowWidth = 1200;
            s.MainWindowHeight = 760;
        });

        File.Exists(_settingsPath).Should().BeTrue();
        eventPayload.Should().NotBeNull();
        eventPayload!.Theme.Should().Be(AppThemePreference.Light);

        var reader = new JsonSettingsService(_settingsPath);
        var reloaded = reader.Load();

        reloaded.Theme.Should().Be(AppThemePreference.Light);
        reloaded.Language.Should().Be(LanguagePreference.Spanish);
        reloaded.NoiseGateThresholdDb.Should().Be(-38.5);
        reloaded.PhonemeHoldTimeMs.Should().Be(65);
        reloaded.StageBackgroundMode.Should().Be(StageBackgroundMode.ChromaMagenta);
        reloaded.StageFlipHorizontal.Should().BeTrue();
        reloaded.MainWindowWidth.Should().Be(1200);
        reloaded.MainWindowHeight.Should().Be(760);
    }

    [Fact]
    public void Load_WhenFileIsMissingOrCorrupted_ShouldReturnSafeDefaults()
    {
        var service = new JsonSettingsService(_settingsPath);
        var fromMissing = service.Load();
        fromMissing.Theme.Should().Be(AppThemePreference.Dark);

        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(_settingsPath, "{ invalid json !!!");

        var fromCorrupt = service.Load();
        fromCorrupt.Theme.Should().Be(AppThemePreference.Dark);
        fromCorrupt.Language.Should().Be(LanguagePreference.Auto);
    }

    [Fact]
    public void ResetToDefaults_ShouldOverwritePersistedFileWithDefaults()
    {
        var service = new JsonSettingsService(_settingsPath);
        service.Update(s => s.Theme = AppThemePreference.Light);
        service.ResetToDefaults();

        var reloaded = new JsonSettingsService(_settingsPath).Load();
        reloaded.Theme.Should().Be(AppThemePreference.Dark);
        JsonSettingsService.GetDefaultSettingsPath().Should().EndWith(Path.Combine("TalkativeToon", "settings.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
