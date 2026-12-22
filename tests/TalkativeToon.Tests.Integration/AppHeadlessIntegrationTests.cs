using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using FluentAssertions;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.App.Views;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;

[assembly: AvaloniaTestApplication(typeof(TalkativeToon.Tests.Integration.TestAppBuilder))]

namespace TalkativeToon.Tests.Integration;

public sealed class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TalkativeToon.App.App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

public sealed class AppHeadlessIntegrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public AppHeadlessIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonHeadless_" + Guid.NewGuid().ToString("N"));
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    [AvaloniaFact]
    public void MainWindowAndStageWindow_ShouldOpenSwitchThemeLanguageAndPersistSettings()
    {
        var settingsService = new JsonSettingsService(_settingsPath);
        var localizationService = new LocalizationService();
        var themeService = new ThemeService();
        var viewModel = new MainWindowViewModel(settingsService, localizationService, themeService);

        var mainWindow = new MainWindow { DataContext = viewModel };
        mainWindow.Show();

        // Verify Kroma Lab resources loaded in Application
        var app = Application.Current!;
        app.Should().NotBeNull();
        app.TryFindResource("BgPageBrush", ThemeVariant.Dark, out var darkBg).Should().BeTrue();
        darkBg.Should().NotBeNull();
        app.TryFindResource("BgPageBrush", ThemeVariant.Light, out var lightBg).Should().BeTrue();
        lightBg.Should().NotBeNull();

        // Switch Theme & Language live
        viewModel.SelectedTheme = AppThemePreference.Light;
        app.RequestedThemeVariant.Should().Be(ThemeVariant.Light);

        viewModel.SelectedLanguage = LanguagePreference.Spanish;
        mainWindow.Title.Should().Be("TalkativeToon");
        localizationService["Nav.Stage"].Should().Be("Escenario (Stage)");

        // Open Stage Window via command & toggle borderless + phoneme
        viewModel.ToggleStageWindowCommand.Execute(null);
        viewModel.IsStageOpen.Should().BeTrue();

        viewModel.StageBorderless = true;
        viewModel.SelectPreviewPhonemeCommand.Execute("A");
        viewModel.ActivePreviewPhoneme.Should().Be("A");

        // Close Stage via command
        viewModel.ToggleStageWindowCommand.Execute(null);
        viewModel.IsStageOpen.Should().BeFalse();

        // Close MainWindow and verify settings persisted for next session
        mainWindow.Close();

        var nextSessionSettings = new JsonSettingsService(_settingsPath);
        var nextSessionVm = new MainWindowViewModel(
            nextSessionSettings,
            new LocalizationService(),
            new ThemeService());

        nextSessionVm.SelectedTheme.Should().Be(AppThemePreference.Light);
        nextSessionVm.SelectedLanguage.Should().Be(LanguagePreference.Spanish);
        nextSessionVm.StageBorderless.Should().BeTrue();
    }

    [AvaloniaFact]
    public void StageWindow_ShouldReflectBorderlessChromeAndResetIsStageOpenOnClose()
    {
        var settingsService = new JsonSettingsService(_settingsPath);
        var viewModel = new MainWindowViewModel(settingsService, new LocalizationService(), new ThemeService())
        {
            IsStageOpen = true
        };

        var stage = new StageWindow { DataContext = viewModel };
        stage.Show();

        stage.SystemDecorations.Should().Be(SystemDecorations.Full);
        viewModel.StageBorderless = true;
        stage.SystemDecorations.Should().Be(SystemDecorations.None);

        foreach (var viseme in viewModel.SamplePhonemes)
        {
            viewModel.SelectPreviewPhonemeCommand.Execute(viseme);
            viewModel.ActivePreviewPhoneme.Should().Be(viseme);
        }

        stage.Close();
        viewModel.IsStageOpen.Should().BeFalse();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
