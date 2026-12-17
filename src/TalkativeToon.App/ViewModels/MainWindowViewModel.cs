using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TalkativeToon.App.Services;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Core.Theme;

namespace TalkativeToon.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private bool _isInitializing;

    public ILocalizationService Loc { get; }

    public event EventHandler<bool>? StageVisibilityRequested;

    public string SettingsFilePath => _settingsService.SettingsFilePath;

    public IReadOnlyList<string> SamplePhonemes { get; } = new[] { "Cerrada", "A", "E", "I", "O", "U", "S/F" };

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private bool _isStageOpen;

    [ObservableProperty]
    private string _activePreviewPhoneme = "Cerrada";

    [ObservableProperty]
    private AppThemePreference _selectedTheme;

    [ObservableProperty]
    private LanguagePreference _selectedLanguage;

    [ObservableProperty]
    private StageBackgroundMode _selectedStageBackgroundMode;

    [ObservableProperty]
    private string _stageCustomBackgroundHex = KromaPalette.ChromaGreen;

    [ObservableProperty]
    private bool _stageAlwaysOnTop;

    [ObservableProperty]
    private bool _stageBorderless;

    [ObservableProperty]
    private bool _stageFlipHorizontal;

    [ObservableProperty]
    private double _noiseGateThresholdDb = -45.0;

    [ObservableProperty]
    private int _phonemeHoldTimeMs = 55;

    [ObservableProperty]
    private int _silenceReleaseTimeMs = 80;

    [ObservableProperty]
    private double _hysteresisMargin = 0.08;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public bool IsCustomStageColor => SelectedStageBackgroundMode == StageBackgroundMode.Custom;
    public bool IsStageTransparent => SelectedStageBackgroundMode == StageBackgroundMode.Transparent;
    public double StageCharacterScaleX => StageFlipHorizontal ? -1.0 : 1.0;

    public int SelectedThemeIndex
    {
        get => (int)SelectedTheme;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(AppThemePreference), value))
                SelectedTheme = (AppThemePreference)value;
        }
    }

    public int SelectedLanguageIndex
    {
        get => (int)SelectedLanguage;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(LanguagePreference), value))
                SelectedLanguage = (LanguagePreference)value;
        }
    }

    public int SelectedStageBackgroundModeIndex
    {
        get => (int)SelectedStageBackgroundMode;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(StageBackgroundMode), value))
                SelectedStageBackgroundMode = (StageBackgroundMode)value;
        }
    }

    public IBrush StageBackgroundBrush
    {
        get
        {
            var hex = KromaPalette.ResolveStageBackgroundHex(SelectedStageBackgroundMode, StageCustomBackgroundHex);
            if (hex is null)
                return Brushes.Transparent;

            return Color.TryParse(hex, out var parsed)
                ? new SolidColorBrush(parsed)
                : new SolidColorBrush(Color.Parse(KromaPalette.ChromaGreen));
        }
    }

    public double MouthWidth => ActivePreviewPhoneme switch
    {
        "A" => 54,
        "E" => 66,
        "I" => 58,
        "O" => 40,
        "U" => 28,
        "S/F" => 56,
        _ => 46
    };

    public double MouthHeight => ActivePreviewPhoneme switch
    {
        "A" => 42,
        "E" => 22,
        "I" => 14,
        "O" => 40,
        "U" => 26,
        "S/F" => 12,
        _ => 6
    };

    public string ActiveLanguageDisplay =>
        string.Equals(Loc.EffectiveLanguageCode, TranslationCatalog.SpanishCode, StringComparison.OrdinalIgnoreCase)
            ? "Español (es)"
            : "English (en)";

    public string StageButtonLabel => IsStageOpen ? Loc["Header.CloseStage"] : Loc["Header.OpenStage"];
    public string StageStatusLabel => IsStageOpen ? Loc["Header.StageRunning"] : Loc["Header.StageStopped"];

    public MainWindowViewModel(
        ISettingsService settingsService,
        ILocalizationService localizationService,
        IThemeService themeService)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        Loc = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));

        Loc.LanguageChanged += OnLanguageChanged;

        var loaded = _settingsService.Load();
        ApplyFromSettings(loaded);
        StatusMessage = Loc["Status.Ready"];
    }

    private void ApplyFromSettings(AppSettings settings)
    {
        _isInitializing = true;
        try
        {
            SelectedTheme = settings.Theme;
            SelectedLanguage = settings.Language;
            SelectedStageBackgroundMode = settings.StageBackgroundMode;
            StageCustomBackgroundHex = settings.StageCustomBackgroundHex;
            StageAlwaysOnTop = settings.StageAlwaysOnTop;
            StageBorderless = settings.StageBorderless;
            StageFlipHorizontal = settings.StageFlipHorizontal;
            NoiseGateThresholdDb = settings.NoiseGateThresholdDb;
            PhonemeHoldTimeMs = settings.PhonemeHoldTimeMs;
            SilenceReleaseTimeMs = settings.SilenceReleaseTimeMs;
            HysteresisMargin = settings.HysteresisMargin;

            _themeService.ApplyTheme(settings.Theme);
            Loc.ApplyPreference(settings.Language);
        }
        finally
        {
            _isInitializing = false;
        }

        RaiseDerivedStageProperties();
        OnPropertyChanged(nameof(SelectedThemeIndex));
        OnPropertyChanged(nameof(SelectedLanguageIndex));
        OnPropertyChanged(nameof(SelectedStageBackgroundModeIndex));
        OnPropertyChanged(nameof(ActiveLanguageDisplay));
        OnPropertyChanged(nameof(StageButtonLabel));
        OnPropertyChanged(nameof(StageStatusLabel));
    }

    private void PersistCurrentSettings()
    {
        if (_isInitializing)
            return;

        _settingsService.Update(s =>
        {
            s.Theme = SelectedTheme;
            s.Language = SelectedLanguage;
            s.StageBackgroundMode = SelectedStageBackgroundMode;
            s.StageCustomBackgroundHex = StageCustomBackgroundHex;
            s.StageAlwaysOnTop = StageAlwaysOnTop;
            s.StageBorderless = StageBorderless;
            s.StageFlipHorizontal = StageFlipHorizontal;
            s.NoiseGateThresholdDb = NoiseGateThresholdDb;
            s.PhonemeHoldTimeMs = PhonemeHoldTimeMs;
            s.SilenceReleaseTimeMs = SilenceReleaseTimeMs;
            s.HysteresisMargin = HysteresisMargin;
        });

        StatusMessage = Loc["Settings.SavedToast"];
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(ActiveLanguageDisplay));
        OnPropertyChanged(nameof(StageButtonLabel));
        OnPropertyChanged(nameof(StageStatusLabel));
        StatusMessage = Loc["Status.Ready"];
    }

    private void RaiseDerivedStageProperties()
    {
        OnPropertyChanged(nameof(IsCustomStageColor));
        OnPropertyChanged(nameof(IsStageTransparent));
        OnPropertyChanged(nameof(StageBackgroundBrush));
        OnPropertyChanged(nameof(StageCharacterScaleX));
    }

    partial void OnSelectedThemeChanged(AppThemePreference value)
    {
        OnPropertyChanged(nameof(SelectedThemeIndex));
        if (_isInitializing) return;
        _themeService.ApplyTheme(value);
        PersistCurrentSettings();
    }

    partial void OnSelectedLanguageChanged(LanguagePreference value)
    {
        OnPropertyChanged(nameof(SelectedLanguageIndex));
        if (_isInitializing) return;
        Loc.ApplyPreference(value);
        PersistCurrentSettings();
    }

    partial void OnSelectedStageBackgroundModeChanged(StageBackgroundMode value)
    {
        OnPropertyChanged(nameof(SelectedStageBackgroundModeIndex));
        RaiseDerivedStageProperties();
        PersistCurrentSettings();
    }

    partial void OnStageCustomBackgroundHexChanged(string value)
    {
        RaiseDerivedStageProperties();
        PersistCurrentSettings();
    }

    partial void OnStageAlwaysOnTopChanged(bool value) => PersistCurrentSettings();
    partial void OnStageBorderlessChanged(bool value) => PersistCurrentSettings();

    partial void OnStageFlipHorizontalChanged(bool value)
    {
        OnPropertyChanged(nameof(StageCharacterScaleX));
        PersistCurrentSettings();
    }

    partial void OnNoiseGateThresholdDbChanged(double value) => PersistCurrentSettings();
    partial void OnPhonemeHoldTimeMsChanged(int value) => PersistCurrentSettings();
    partial void OnSilenceReleaseTimeMsChanged(int value) => PersistCurrentSettings();
    partial void OnHysteresisMarginChanged(double value) => PersistCurrentSettings();

    partial void OnIsStageOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(StageButtonLabel));
        OnPropertyChanged(nameof(StageStatusLabel));
    }

    partial void OnActivePreviewPhonemeChanged(string value)
    {
        OnPropertyChanged(nameof(MouthWidth));
        OnPropertyChanged(nameof(MouthHeight));
    }

    [RelayCommand]
    private void ToggleStageWindow()
    {
        IsStageOpen = !IsStageOpen;
        StageVisibilityRequested?.Invoke(this, IsStageOpen);
    }

    [RelayCommand]
    private void SelectPreviewPhoneme(string phoneme)
    {
        if (!string.IsNullOrWhiteSpace(phoneme))
        {
            ActivePreviewPhoneme = phoneme;
        }
    }

    [RelayCommand]
    private void ResetSettings()
    {
        _settingsService.ResetToDefaults();
        ApplyFromSettings(_settingsService.Current);
        StatusMessage = Loc["Settings.SavedToast"];
    }

    public void SaveWindowDimensions(double mainWidth, double mainHeight)
    {
        if (mainWidth <= 0 || mainHeight <= 0)
            return;

        _settingsService.Update(s =>
        {
            s.MainWindowWidth = mainWidth;
            s.MainWindowHeight = mainHeight;
        });
    }
}
