using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TalkativeToon.App.Services;
using TalkativeToon.Audio.Models;
using TalkativeToon.Audio.Pipeline;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Core.Theme;

namespace TalkativeToon.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly IVoiceProfileService? _voiceProfileService;
    private readonly PhonemeAudioEngine? _audioEngine;
    private readonly Action<Action> _uiDispatcher;
    private readonly int _calibrationDurationMs;

    private bool _isInitializing;
    private bool _disposed;

    public ILocalizationService Loc { get; }

    public event EventHandler<bool>? StageVisibilityRequested;

    public string SettingsFilePath => _settingsService.SettingsFilePath;

    public ObservableCollection<AudioInputDevice> AvailableMicrophones { get; } = new();
    public ObservableCollection<PhonemeCalibrationItemViewModel> PhonemeItems { get; } = new();
    public IReadOnlyList<string> SamplePhonemes { get; } = new[]
    {
        "BMP", "AE", "CDGKNSTXYZ", "R", "TH", "O", "QW", "L", "FV"
    };

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private bool _isStageOpen;

    [ObservableProperty]
    private string _activePreviewPhoneme = "BMP";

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
    private AudioInputDevice? _selectedMicrophone;

    [ObservableProperty]
    private bool _isMicRunning;

    [ObservableProperty]
    private double _currentVolumeDb = -90.0;

    [ObservableProperty]
    private double _currentVolumePercent;

    [ObservableProperty]
    private bool _isAboveNoiseGate;

    [ObservableProperty]
    private string _newPhonemeName = string.Empty;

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

    public double MouthWidth => ActivePreviewPhoneme.ToUpperInvariant() switch
    {
        "A" => 54,
        "E" => 66,
        "I" => 58,
        "O" => 40,
        "U" => 28,
        "S/F" => 56,
        "CERRADA" => 46,
        _ => 50
    };

    public double MouthHeight => ActivePreviewPhoneme.ToUpperInvariant() switch
    {
        "A" => 42,
        "E" => 22,
        "I" => 14,
        "O" => 40,
        "U" => 26,
        "S/F" => 12,
        "CERRADA" => 6,
        _ => 28
    };

    public string ActiveLanguageDisplay =>
        string.Equals(Loc.EffectiveLanguageCode, TranslationCatalog.SpanishCode, StringComparison.OrdinalIgnoreCase)
            ? "Español (es)"
            : "English (en)";

    public string StageButtonLabel => IsStageOpen ? Loc["Header.CloseStage"] : Loc["Header.OpenStage"];
    public string StageStatusLabel => IsStageOpen ? Loc["Header.StageRunning"] : Loc["Header.StageStopped"];
    public string MicButtonLabel => IsMicRunning ? Loc["Audio.StopMic"] : Loc["Audio.StartMic"];
    public string MicStatusLabel => IsMicRunning ? Loc["Audio.MicRunning"] : Loc["Audio.MicStopped"];

    public MainWindowViewModel(
        ISettingsService settingsService,
        ILocalizationService localizationService,
        IThemeService themeService,
        PhonemeAudioEngine? audioEngine = null,
        IVoiceProfileService? voiceProfileService = null,
        Action<Action>? uiDispatcher = null,
        int calibrationDurationMs = 1200)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        Loc = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
        _audioEngine = audioEngine;
        _voiceProfileService = voiceProfileService;
        _uiDispatcher = uiDispatcher ?? (action => Dispatcher.UIThread.Post(action));
        _calibrationDurationMs = Math.Clamp(calibrationDurationMs, 20, 5000);

        Loc.LanguageChanged += OnLanguageChanged;

        var loaded = _settingsService.Load();
        ApplyFromSettings(loaded);

        if (_audioEngine is not null)
        {
            if (_voiceProfileService is not null)
            {
                var profile = _voiceProfileService.LoadOrCreateDefault(loaded.LastVoiceProfilePath);
                _audioEngine.SetVoiceProfile(profile);
            }

            SyncAudioDetectorConfig();
            RebuildPhonemeItems();
            RefreshMicrophones(loaded.AudioDeviceId);
            _audioEngine.PhonemeDetected += OnPhonemeDetected;
        }
        else
        {
            PopulateDefaultPhonemeItems();
        }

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
        SyncAudioDetectorConfig();
        OnPropertyChanged(nameof(SelectedThemeIndex));
        OnPropertyChanged(nameof(SelectedLanguageIndex));
        OnPropertyChanged(nameof(SelectedStageBackgroundModeIndex));
        OnPropertyChanged(nameof(ActiveLanguageDisplay));
        OnPropertyChanged(nameof(StageButtonLabel));
        OnPropertyChanged(nameof(StageStatusLabel));
        OnPropertyChanged(nameof(MicButtonLabel));
        OnPropertyChanged(nameof(MicStatusLabel));
    }

    private void SyncAudioDetectorConfig()
    {
        _audioEngine?.UpdateConfig(new AudioDetectorConfig
        {
            NoiseGateThresholdDb = NoiseGateThresholdDb,
            PhonemeHoldTimeMs = PhonemeHoldTimeMs,
            SilenceReleaseTimeMs = SilenceReleaseTimeMs,
            HysteresisMargin = HysteresisMargin
        });
    }

    private void RebuildPhonemeItems()
    {
        PhonemeItems.Clear();
        if (_audioEngine is null)
        {
            PopulateDefaultPhonemeItems();
            return;
        }

        foreach (var phoneme in _audioEngine.VoiceProfile.Phonemes)
        {
            PhonemeItems.Add(new PhonemeCalibrationItemViewModel(
                Loc,
                phoneme.PhonemeId,
                phoneme.PhonemeName,
                phoneme.IsSilence,
                phoneme.IsCalibrated));
        }
    }

    private void PopulateDefaultPhonemeItems()
    {
        var fallback = VoiceProfile.CreateDefault();
        foreach (var phoneme in fallback.Phonemes)
        {
            PhonemeItems.Add(new PhonemeCalibrationItemViewModel(
                Loc,
                phoneme.PhonemeId,
                phoneme.PhonemeName,
                phoneme.IsSilence,
                phoneme.IsCalibrated));
        }
    }

    private void OnPhonemeDetected(object? sender, PhonemeDetectionResult result)
    {
        _uiDispatcher(() =>
        {
            if (_disposed)
                return;

            CurrentVolumeDb = result.VolumeDb;
            CurrentVolumePercent = result.VolumeNormalized * 100.0;
            IsAboveNoiseGate = result.IsAboveNoiseGate;
            ActivePreviewPhoneme = result.DetectedPhonemeName;

            foreach (var score in result.Scores)
            {
                var item = PhonemeItems.FirstOrDefault(p =>
                    string.Equals(p.PhonemeId, score.PhonemeId, StringComparison.OrdinalIgnoreCase));
                if (item is not null)
                {
                    item.SimilarityPercent = score.Similarity * 100.0;
                }
            }
        });
    }

    private void PersistCurrentSettings()
    {
        if (_isInitializing)
            return;

        _settingsService.Update(s =>
        {
            s.Theme = SelectedTheme;
            s.Language = SelectedLanguage;
            s.AudioDeviceId = SelectedMicrophone?.Id;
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
        OnPropertyChanged(nameof(MicButtonLabel));
        OnPropertyChanged(nameof(MicStatusLabel));
        foreach (var item in PhonemeItems)
        {
            item.RefreshLabels();
        }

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

    partial void OnNoiseGateThresholdDbChanged(double value)
    {
        SyncAudioDetectorConfig();
        PersistCurrentSettings();
    }

    partial void OnPhonemeHoldTimeMsChanged(int value)
    {
        SyncAudioDetectorConfig();
        PersistCurrentSettings();
    }

    partial void OnSilenceReleaseTimeMsChanged(int value)
    {
        SyncAudioDetectorConfig();
        PersistCurrentSettings();
    }

    partial void OnHysteresisMarginChanged(double value)
    {
        SyncAudioDetectorConfig();
        PersistCurrentSettings();
    }

    partial void OnSelectedMicrophoneChanged(AudioInputDevice? value)
    {
        if (_isInitializing)
            return;

        PersistCurrentSettings();
        if (IsMicRunning && _audioEngine is not null && value is not null)
        {
            _audioEngine.Start(value.Id);
        }
    }

    partial void OnIsStageOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(StageButtonLabel));
        OnPropertyChanged(nameof(StageStatusLabel));
    }

    partial void OnIsMicRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(MicButtonLabel));
        OnPropertyChanged(nameof(MicStatusLabel));
    }

    partial void OnActivePreviewPhonemeChanged(string value)
    {
        OnPropertyChanged(nameof(MouthWidth));
        OnPropertyChanged(nameof(MouthHeight));
    }

    [RelayCommand]
    private void RefreshMicrophones(string? preferredDeviceId = null)
    {
        if (_audioEngine is null)
            return;

        var devices = _audioEngine.GetInputDevices();
        var targetId = preferredDeviceId ?? SelectedMicrophone?.Id ?? _settingsService.Current.AudioDeviceId;

        _isInitializing = true;
        try
        {
            AvailableMicrophones.Clear();
            foreach (var device in devices)
            {
                AvailableMicrophones.Add(device);
            }

            SelectedMicrophone = AvailableMicrophones.FirstOrDefault(d =>
                                     !string.IsNullOrWhiteSpace(targetId) &&
                                     string.Equals(d.Id, targetId, StringComparison.OrdinalIgnoreCase))
                                 ?? AvailableMicrophones.FirstOrDefault(d => d.IsDefault)
                                 ?? AvailableMicrophones.FirstOrDefault();
        }
        finally
        {
            _isInitializing = false;
        }
    }

    [RelayCommand]
    private void ToggleMicrophone()
    {
        if (_audioEngine is null)
            return;

        if (IsMicRunning)
        {
            _audioEngine.Stop();
            IsMicRunning = false;
            CurrentVolumeDb = -90.0;
            CurrentVolumePercent = 0.0;
            IsAboveNoiseGate = false;
        }
        else
        {
            _audioEngine.Start(SelectedMicrophone?.Id);
            IsMicRunning = _audioEngine.IsRunning;
        }
    }

    [RelayCommand]
    private async Task CalibratePhonemeAsync(string phonemeId)
    {
        if (_audioEngine is null || string.IsNullOrWhiteSpace(phonemeId))
            return;

        var item = PhonemeItems.FirstOrDefault(p =>
            string.Equals(p.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (item is null || item.IsSilence)
            return;

        if (!IsMicRunning)
        {
            _audioEngine.Start(SelectedMicrophone?.Id);
            IsMicRunning = _audioEngine.IsRunning;
        }

        item.IsCalibrating = true;
        _audioEngine.BeginCalibration(phonemeId);

        await Task.Delay(_calibrationDurationMs);

        bool succeeded = _audioEngine.CompleteCalibration();
        item.IsCalibrating = false;

        if (succeeded)
        {
            item.IsCalibrated = true;
            _voiceProfileService?.Save(_audioEngine.VoiceProfile);
            StatusMessage = Loc["Audio.CalibrationSuccess"];
        }
        else
        {
            StatusMessage = Loc["Audio.CalibrationNoAudio"];
        }
    }

    [RelayCommand]
    private void AddPhoneme()
    {
        if (_audioEngine is null || string.IsNullOrWhiteSpace(NewPhonemeName))
            return;

        var trimmed = NewPhonemeName.Trim();
        var id = trimmed.ToLowerInvariant().Replace(" ", "_");
        if (_audioEngine.VoiceProfile.Phonemes.Any(p =>
                string.Equals(p.PhonemeId, id, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.PhonemeName, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            NewPhonemeName = string.Empty;
            return;
        }

        var sample = new PhonemeSample
        {
            PhonemeId = id,
            PhonemeName = trimmed,
            IsSilence = false
        };

        _audioEngine.VoiceProfile.Phonemes.Add(sample);
        PhonemeItems.Add(new PhonemeCalibrationItemViewModel(Loc, sample.PhonemeId, sample.PhonemeName, false, false));
        _voiceProfileService?.Save(_audioEngine.VoiceProfile);
        NewPhonemeName = string.Empty;
        StatusMessage = Loc["Settings.SavedToast"];
    }

    [RelayCommand]
    private void RemovePhoneme(string phonemeId)
    {
        if (_audioEngine is null || string.IsNullOrWhiteSpace(phonemeId))
            return;

        var sample = _audioEngine.VoiceProfile.Phonemes.FirstOrDefault(p =>
            string.Equals(p.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (sample is null || sample.IsSilence)
            return;

        _audioEngine.VoiceProfile.Phonemes.Remove(sample);
        var item = PhonemeItems.FirstOrDefault(p =>
            string.Equals(p.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (item is not null)
        {
            PhonemeItems.Remove(item);
        }

        _voiceProfileService?.Save(_audioEngine.VoiceProfile);
        StatusMessage = Loc["Settings.SavedToast"];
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

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Loc.LanguageChanged -= OnLanguageChanged;
        if (_audioEngine is not null)
        {
            _audioEngine.PhonemeDetected -= OnPhonemeDetected;
            _audioEngine.Dispose();
        }
    }
}
