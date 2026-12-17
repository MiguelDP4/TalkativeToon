using Avalonia.Media;
using Avalonia.Styling;
using FluentAssertions;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;

namespace TalkativeToon.Tests.Unit;

public sealed class MainWindowViewModelTests
{
    private sealed class InMemorySettingsService : ISettingsService
    {
        public string SettingsFilePath => "memory://settings.json";
        public AppSettings Current { get; private set; } = new();
        public event EventHandler<AppSettings>? SettingsChanged;
        public int SaveCount { get; private set; }

        public AppSettings Load() => Current.Clone();

        public void Save(AppSettings settings)
        {
            Current = settings.Clone();
            Current.Normalize();
            SaveCount++;
            SettingsChanged?.Invoke(this, Current.Clone());
        }

        public void Update(Action<AppSettings> mutator)
        {
            var copy = Current.Clone();
            mutator(copy);
            Save(copy);
        }

        public void ResetToDefaults() => Save(new AppSettings());
    }

    [Fact]
    public void ThemeService_ShouldMapPreferencesToAvaloniaThemeVariants()
    {
        ThemeVariant? applied = null;
        var themeService = new ThemeService(v => applied = v);

        themeService.ResolveVariant(AppThemePreference.Dark).Should().Be(ThemeVariant.Dark);
        themeService.ResolveVariant(AppThemePreference.Light).Should().Be(ThemeVariant.Light);
        themeService.ResolveVariant(AppThemePreference.System).Should().Be(ThemeVariant.Default);

        themeService.ApplyTheme(AppThemePreference.Light);
        themeService.CurrentPreference.Should().Be(AppThemePreference.Light);
        applied.Should().Be(ThemeVariant.Light);
    }

    [Fact]
    public void ChangingSettingsProperties_ShouldPersistAndApplyThemeAndLanguage()
    {
        var settings = new InMemorySettingsService();
        var loc = new LocalizationService(LanguagePreference.English);
        ThemeVariant? appliedTheme = null;
        var theme = new ThemeService(v => appliedTheme = v);

        var vm = new MainWindowViewModel(settings, loc, theme);

        vm.SelectedThemeIndex = (int)AppThemePreference.Light;
        appliedTheme.Should().Be(ThemeVariant.Light);
        settings.Current.Theme.Should().Be(AppThemePreference.Light);

        vm.SelectedLanguageIndex = (int)LanguagePreference.Spanish;
        loc.EffectiveLanguageCode.Should().Be("es");
        vm.ActiveLanguageDisplay.Should().Contain("Español");
        settings.Current.Language.Should().Be(LanguagePreference.Spanish);

        vm.SelectedStageBackgroundModeIndex = (int)StageBackgroundMode.Custom;
        vm.IsCustomStageColor.Should().BeTrue();
        vm.StageCustomBackgroundHex = "#1C7293";
        ((SolidColorBrush)vm.StageBackgroundBrush).Color.Should().Be(Color.Parse("#1C7293"));

        vm.SelectedStageBackgroundMode = StageBackgroundMode.Transparent;
        vm.IsStageTransparent.Should().BeTrue();
        vm.StageBackgroundBrush.Should().Be(Brushes.Transparent);

        vm.StageAlwaysOnTop = true;
        vm.StageBorderless = true;
        vm.StageFlipHorizontal = true;
        vm.StageCharacterScaleX.Should().Be(-1.0);
        vm.AdjustStageAvatarScale(0.75);
        vm.StageAvatarScale.Should().Be(1.75);
        vm.StageAvatarScaleX.Should().Be(-1.75);
        vm.NudgeStageAvatarPosition(40, -25);
        vm.StageAvatarOffsetX.Should().Be(40);
        vm.StageAvatarOffsetY.Should().Be(-25);

        settings.Current.StageAvatarScale.Should().Be(1.75);
        settings.Current.StageAvatarOffsetX.Should().Be(40);
        settings.Current.StageAvatarOffsetY.Should().Be(-25);

        vm.ResetStageAvatarTransformCommand.Execute(null);
        vm.StageAvatarScale.Should().Be(1.0);
        vm.StageAvatarOffsetX.Should().Be(0.0);
        vm.StageAvatarOffsetY.Should().Be(0.0);

        vm.NoiseGateThresholdDb = -35.0;
        vm.PhonemeHoldTimeMs = 70;
        vm.SilenceReleaseTimeMs = 120;
        vm.HysteresisMargin = 0.15;

        settings.Current.StageAlwaysOnTop.Should().BeTrue();
        settings.Current.StageBorderless.Should().BeTrue();
        settings.Current.StageFlipHorizontal.Should().BeTrue();
        settings.Current.NoiseGateThresholdDb.Should().Be(-35.0);
        settings.Current.PhonemeHoldTimeMs.Should().Be(70);
        settings.Current.SilenceReleaseTimeMs.Should().Be(120);
        settings.Current.HysteresisMargin.Should().Be(0.15);
    }

    [Fact]
    public void Commands_ToggleStage_SelectPhoneme_SaveWindowDimensions_AndReset_ShouldWork()
    {
        var settings = new InMemorySettingsService();
        var loc = new LocalizationService(LanguagePreference.English);
        var theme = new ThemeService(_ => { });
        var vm = new MainWindowViewModel(settings, loc, theme);

        bool? requestedVisibility = null;
        vm.StageVisibilityRequested += (_, visible) => requestedVisibility = visible;

        vm.ToggleStageWindowCommand.Execute(null);
        vm.IsStageOpen.Should().BeTrue();
        requestedVisibility.Should().BeTrue();
        vm.StageButtonLabel.Should().Be(loc["Header.CloseStage"]);
        vm.StageStatusLabel.Should().Be(loc["Header.StageRunning"]);

        foreach (var phoneme in vm.SamplePhonemes)
        {
            vm.SelectPreviewPhonemeCommand.Execute(phoneme);
            vm.ActivePreviewPhoneme.Should().Be(phoneme);
            vm.MouthWidth.Should().BeGreaterThan(0);
            vm.MouthHeight.Should().BeGreaterThan(0);
        }

        vm.SaveWindowDimensions(1280, 800);
        settings.Current.MainWindowWidth.Should().Be(1280);
        settings.Current.MainWindowHeight.Should().Be(800);

        vm.SelectedTheme = AppThemePreference.Light;
        vm.ResetSettingsCommand.Execute(null);
        vm.SelectedTheme.Should().Be(AppThemePreference.Dark);
        settings.Current.Theme.Should().Be(AppThemePreference.Dark);
    }
}
