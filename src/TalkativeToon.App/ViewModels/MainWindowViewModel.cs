using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Media.Imaging;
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
using TalkativeToon.Media.Decoders;
using TalkativeToon.Media.Effects;
using TalkativeToon.Media.Playback;
using TalkativeToon.Platform.Hotkeys;

namespace TalkativeToon.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly IVoiceProfileService? _voiceProfileService;
    private readonly IAvatarProfileService? _avatarProfileService;
    private readonly IAvatarPackageService _avatarPackageService;
    private readonly AvatarHistoryStack _historyStack = new(maxCapacity: 50);
    private bool _isApplyingHistory;
    private readonly IMediaDecoder _mediaDecoder;
    private readonly PhonemeAudioEngine? _audioEngine;
    private readonly HotkeyPoseCoordinator? _hotkeyCoordinator;
    private readonly Action<Action> _uiDispatcher;
    private readonly int _calibrationDurationMs;

    private readonly FrameLoopPlayer _bodyLoopPlayer = new();
    private readonly SpeechBounceController _bounceController = new();
    private readonly RandomBlinkController _blinkController = new();
    private readonly List<WriteableBitmap> _bodyFrameBitmaps = new();
    private readonly Dictionary<string, Bitmap> _mouthBitmapCache = new(StringComparer.OrdinalIgnoreCase);
    private Bitmap? _blinkEyesClosedBitmap;

    private AvatarProfile _avatarProfile = AvatarProfile.CreateDefault();
    private PoseDefinition _activePose;
    private string _activePhonemeId = "bmp";
    private bool _isInitializing;
    private bool _isUpdatingPoseFields;
    private bool _disposed;

    public ILocalizationService Loc { get; }

    public event EventHandler<bool>? StageVisibilityRequested;

    public string SettingsFilePath => _settingsService.SettingsFilePath;
    public AvatarProfile AvatarProfile => _avatarProfile;

    public ObservableCollection<AudioInputDevice> AvailableMicrophones { get; } = new();
    public ObservableCollection<PhonemeCalibrationItemViewModel> PhonemeItems { get; } = new();
    public ObservableCollection<PoseItemViewModel> Poses { get; } = new();
    public ObservableCollection<MouthSlotViewModel> MouthSlots { get; } = new();
    public ObservableCollection<DanglingAccessoryItemViewModel> DanglingAccessories { get; } = new();

    private double _previousBounceOffsetY;
    private bool _previousSpeakingForDangling;
    private double _smoothedSpeechLevel;
    private double _speechImpulseCooldownMs;
    private double _speechSwayPhase;
    private double _smoothedAccelY;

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
    private double _stageAvatarScale = 1.0;

    [ObservableProperty]
    private double _stageAvatarOffsetX;

    [ObservableProperty]
    private double _stageAvatarOffsetY;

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
    private double _holdLockPercent;

    [ObservableProperty]
    private double _silenceReleasePercent;

    [ObservableProperty]
    private double _hysteresisLeadPercent;

    [ObservableProperty]
    private string _newPhonemeName = string.Empty;

    [ObservableProperty]
    private string _newPoseName = string.Empty;

    [ObservableProperty]
    private string _activePoseId = "normal";

    [ObservableProperty]
    private string _activePoseName = "Normal";

    [ObservableProperty]
    private double _activePoseFps = 24.0;

    [ObservableProperty]
    private string _activeBodySummary = string.Empty;

    [ObservableProperty]
    private bool _isPngSequencePose;

    [ObservableProperty]
    private Bitmap? _currentBodyBitmap;

    [ObservableProperty]
    private Bitmap? _currentMouthBitmap;

    [ObservableProperty]
    private double _mouthOffsetX;

    [ObservableProperty]
    private double _mouthOffsetY = 52.0;

    [ObservableProperty]
    private double _mouthScaleX = 1.0;

    [ObservableProperty]
    private double _mouthScaleY = 1.0;

    [ObservableProperty]
    private double _mouthRotationDegrees;

    [ObservableProperty]
    private string _activePoseHotkeyGesture = string.Empty;

    [ObservableProperty]
    private HotkeyTriggerMode _activePoseHotkeyMode = HotkeyTriggerMode.Toggle;

    [ObservableProperty]
    private bool _activePoseBounceEnabled;

    [ObservableProperty]
    private double _activePoseBounceIntensity = 1.0;

    [ObservableProperty]
    private bool _activePoseBlinkEnabled;

    [ObservableProperty]
    private string _activePoseBlinkFileSummary = "—";

    [ObservableProperty]
    private bool _activePoseVideoChromaKeyEnabled;

    [ObservableProperty]
    private bool _isVideoPose;

    [ObservableProperty]
    private bool _isBlinking;

    [ObservableProperty]
    private double _bounceOffsetY;

    [ObservableProperty]
    private double _bounceScaleX = 1.0;

    [ObservableProperty]
    private double _bounceScaleY = 1.0;

    [ObservableProperty]
    private DanglingAccessoryItemViewModel? _selectedDanglingAccessory;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public bool HasSelectedDanglingAccessory => SelectedDanglingAccessory is not null;
    public bool HasNoDanglingAccessories => DanglingAccessories.Count == 0;

    public bool HasCustomBody => CurrentBodyBitmap is not null;
    public bool HasCustomMouth => CurrentMouthBitmap is not null;
    public bool CanDeleteActivePose => _avatarProfile.Poses.Count > 1;
    public bool IsBodyAnimated => _bodyLoopPlayer.IsAnimated;

    public bool IsCustomStageColor => SelectedStageBackgroundMode == StageBackgroundMode.Custom;
    public bool IsStageTransparent => SelectedStageBackgroundMode == StageBackgroundMode.Transparent;
    public double StageCharacterScaleX => StageFlipHorizontal ? -1.0 : 1.0;
    public double StageAvatarScaleX => StageAvatarScale * StageCharacterScaleX;
    public double EffectiveStageScaleX => StageAvatarScaleX * BounceScaleX;
    public double EffectiveStageScaleY => StageAvatarScale * BounceScaleY;
    public double EffectiveStageOffsetY => StageAvatarOffsetY + BounceOffsetY;

    public int ActivePoseHotkeyModeIndex
    {
        get => (int)ActivePoseHotkeyMode;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(HotkeyTriggerMode), value))
                ActivePoseHotkeyMode = (HotkeyTriggerMode)value;
        }
    }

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
        "AE" or "A" => 54,
        "E" => 66,
        "I" => 58,
        "O" => 40,
        "QW" or "U" => 28,
        "FV" or "S/F" => 56,
        "BMP" or "CERRADA" => 46,
        _ => 50
    };

    public double MouthHeight => ActivePreviewPhoneme.ToUpperInvariant() switch
    {
        "AE" or "A" => 42,
        "E" => 22,
        "I" => 14,
        "O" => 40,
        "QW" or "U" => 26,
        "FV" or "S/F" => 12,
        "BMP" or "CERRADA" => 6,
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
    public string NoiseGateStatusLabel => IsAboveNoiseGate ? Loc["Audio.GateOpenBadge"] : Loc["Audio.GateClosedBadge"];
    public IBrush VolumeBarBrush => IsAboveNoiseGate
        ? new SolidColorBrush(Color.Parse(KromaPalette.Success))
        : new SolidColorBrush(Color.Parse(KromaPalette.PowderBlue));

    public MainWindowViewModel(
        ISettingsService settingsService,
        ILocalizationService localizationService,
        IThemeService themeService,
        PhonemeAudioEngine? audioEngine = null,
        IVoiceProfileService? voiceProfileService = null,
        Action<Action>? uiDispatcher = null,
        int calibrationDurationMs = 1200,
        IAvatarProfileService? avatarProfileService = null,
        IMediaDecoder? mediaDecoder = null,
        IGlobalHotkeyService? globalHotkeyService = null,
        IAvatarPackageService? avatarPackageService = null)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        Loc = localizationService ?? throw new ArgumentNullException(nameof(localizationService));
        _themeService = themeService ?? throw new ArgumentNullException(nameof(themeService));
        _audioEngine = audioEngine;
        _voiceProfileService = voiceProfileService;
        _avatarProfileService = avatarProfileService;
        _avatarPackageService = avatarPackageService ?? new ZipAvatarPackageService();
        _mediaDecoder = mediaDecoder ?? new CompositeMediaDecoder();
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

        _avatarProfile = _avatarProfileService is not null
            ? _avatarProfileService.LoadOrCreateDefault(loaded.LastAvatarPath)
            : AvatarProfile.CreateDefault();

        _activePose = _avatarProfile.Poses.FirstOrDefault(p =>
                          string.Equals(p.Id, _avatarProfile.DefaultPoseId, StringComparison.OrdinalIgnoreCase))
                      ?? _avatarProfile.Poses[0];

        if (globalHotkeyService is not null)
        {
            _hotkeyCoordinator = new HotkeyPoseCoordinator(
                globalHotkeyService,
                () => ActivePoseId,
                poseId => _uiDispatcher(() =>
                {
                    if (!_disposed)
                        SelectPose(poseId);
                }));
        }

        RebuildPoseItems();
        RebuildDanglingAccessories();
        RebuildAvatarNodes();
        ActivatePose(_activePose, persistSelection: false);
        SyncPoseHotkeys();
        _historyStack.Initialize(_avatarProfile);
        RefreshHistoryFlags();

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
            StageAvatarScale = settings.StageAvatarScale;
            StageAvatarOffsetX = settings.StageAvatarOffsetX;
            StageAvatarOffsetY = settings.StageAvatarOffsetY;
            NoiseGateThresholdDb = settings.NoiseGateThresholdDb;
            PhonemeHoldTimeMs = settings.PhonemeHoldTimeMs;
            SilenceReleaseTimeMs = settings.SilenceReleaseTimeMs;
            HysteresisMargin = settings.HysteresisMargin;
            LoadNodeColorPalette(settings.NodeColorPalette);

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
        OnPropertyChanged(nameof(NoiseGateStatusLabel));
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

    private void RebuildPoseItems()
    {
        Poses.Clear();
        foreach (var pose in _avatarProfile.Poses)
        {
            bool isActive = string.Equals(pose.Id, _activePose.Id, StringComparison.OrdinalIgnoreCase);
            Poses.Add(new PoseItemViewModel(pose.Id, pose.Name, FormatPoseMediaSummary(pose), isActive));
        }

        OnPropertyChanged(nameof(CanDeleteActivePose));
    }

    private string FormatPoseMediaSummary(PoseDefinition pose)
    {
        if (pose.BodySourcePaths.Count == 0)
            return Loc["Poses.DefaultBodyBadge"];

        if (pose.BodyMediaType == BodyMediaType.PngSequence)
            return $"PNG Seq ({pose.BodySourcePaths.Count}f @ {pose.Fps:F0} FPS)";

        return $"{pose.BodyMediaType}: {Path.GetFileName(pose.BodySourcePaths[0])}";
    }

    private void RebuildMouthSlots()
    {
        MouthSlots.Clear();
        var phonemes = PhonemeItems.Count > 0
            ? PhonemeItems.Select(p => (p.PhonemeId, p.PhonemeName, NeedsCal: p.NeedsCalibration)).ToList()
            : _avatarProfile.Phonemes.Select(p => (p.Id, p.Name, NeedsCal: !p.IsSilence)).ToList();

        var selectedMouth = SelectedNode is { IsMouthNode: true } m ? m : null;
        bool isPrimaryOrDefault = selectedMouth is null ||
                                  string.Equals(selectedMouth.Id, AvatarNode.DefaultMouthId, StringComparison.OrdinalIgnoreCase);

        foreach (var (id, name, needsCal) in phonemes)
        {
            string? basePath = null;
            if (selectedMouth is not null && selectedMouth.Model.MouthPaths.TryGetValue(id, out var nodePath))
                basePath = nodePath;
            else if (isPrimaryOrDefault)
                _avatarProfile.DefaultMouthPaths.TryGetValue(id, out basePath);

            string? overridePath = null;
            if (isPrimaryOrDefault)
                _activePose.MouthOverrides.TryGetValue(id, out overridePath);

            MouthSlots.Add(new MouthSlotViewModel(Loc, id, name, basePath, overridePath, needsCal));
        }
    }

    private void ActivatePose(PoseDefinition pose, bool persistSelection)
    {
        _activePose = pose;
        _isUpdatingPoseFields = true;
        try
        {
            ActivePoseId = pose.Id;
            ActivePoseName = pose.Name;
            ActivePoseFps = pose.Fps;
            IsPngSequencePose = pose.BodyMediaType == BodyMediaType.PngSequence;
            IsVideoPose = pose.BodyMediaType is BodyMediaType.WebmVideo or BodyMediaType.Mp4Video;
            ActiveBodySummary = FormatPoseMediaSummary(pose);

            MouthOffsetX = pose.MouthTransform.OffsetX;
            MouthOffsetY = pose.MouthTransform.OffsetY;
            MouthScaleX = pose.MouthTransform.ScaleX;
            MouthScaleY = pose.MouthTransform.ScaleY;
            MouthRotationDegrees = pose.MouthTransform.RotationDegrees;

            ActivePoseHotkeyGesture = pose.HotkeyGesture ?? string.Empty;
            ActivePoseHotkeyMode = pose.HotkeyMode;
            ActivePoseBounceEnabled = pose.BounceEnabled;
            ActivePoseBounceIntensity = pose.BounceIntensity;
            ActivePoseBlinkEnabled = pose.BlinkEnabled;
            ActivePoseBlinkFileSummary = string.IsNullOrWhiteSpace(pose.BlinkEyesClosedPath)
                ? "—"
                : Path.GetFileName(pose.BlinkEyesClosedPath);
            ActivePoseVideoChromaKeyEnabled = pose.VideoChromaKeyEnabled;
        }
        finally
        {
            _isUpdatingPoseFields = false;
        }

        OnPropertyChanged(nameof(ActivePoseHotkeyModeIndex));
        _bounceController.Reset();
        _blinkController.Reset();
        IsBlinking = false;
        BounceOffsetY = 0.0;
        BounceScaleX = 1.0;
        BounceScaleY = 1.0;
        ReloadBlinkBitmap();

        foreach (var item in Poses)
        {
            item.IsActive = string.Equals(item.PoseId, pose.Id, StringComparison.OrdinalIgnoreCase);
            if (item.IsActive)
            {
                item.Name = pose.Name;
                item.MediaSummary = ActiveBodySummary;
            }
        }

        LoadActivePoseBodyMedia();
        RebuildMouthSlots();
        ResolveActiveMouthBitmap();

        // Subtle inertia impulse on dangling accessories & physics nodes when switching poses
        if (persistSelection)
        {
            foreach (var item in DanglingAccessories)
                item.ApplyImpulse(140.0, -40.0);

            _nodePhysicsEngine.ApplyGlobalImpulse(_avatarProfile.Nodes, 140.0, -40.0);
            _avatarProfile.DefaultPoseId = pose.Id;
            SaveAvatarProfile();
        }

        EvaluateAvatarNodes(0, 0, 0);
    }

    private void LoadActivePoseBodyMedia()
    {
        ClearBodyBitmaps();

        if (_activePose.BodySourcePaths.Count == 0)
        {
            _bodyLoopPlayer.LoadClip(null);
            CurrentBodyBitmap = null;
            OnPropertyChanged(nameof(HasCustomBody));
            OnPropertyChanged(nameof(IsBodyAnimated));
            return;
        }

        try
        {
            var clip = _mediaDecoder is CompositeMediaDecoder composite
                ? composite.Decode(
                    _activePose.BodySourcePaths,
                    _activePose.Fps,
                    _activePose.VideoChromaKeyEnabled,
                    _activePose.VideoChromaKeyHex)
                : _mediaDecoder.Decode(_activePose.BodySourcePaths, _activePose.Fps);

            foreach (var frame in clip.Frames)
            {
                _bodyFrameBitmaps.Add(AvaloniaBitmapConverter.ToWriteableBitmap(frame));
            }

            _bodyLoopPlayer.LoadClip(clip);
            CurrentBodyBitmap = _bodyFrameBitmaps.Count > 0 ? _bodyFrameBitmaps[0] : null;
        }
        catch
        {
            _bodyLoopPlayer.LoadClip(null);
            CurrentBodyBitmap = null;
            StatusMessage = Loc["Poses.MediaErrorToast"];
        }

        OnPropertyChanged(nameof(HasCustomBody));
        OnPropertyChanged(nameof(IsBodyAnimated));
    }

    private void ClearBodyBitmaps()
    {
        CurrentBodyBitmap = null;
        foreach (var bmp in _bodyFrameBitmaps)
        {
            bmp.Dispose();
        }

        _bodyFrameBitmaps.Clear();
    }

    private void ReloadBlinkBitmap()
    {
        _blinkEyesClosedBitmap?.Dispose();
        _blinkEyesClosedBitmap = AvaloniaBitmapConverter.TryLoadBitmap(_activePose.BlinkEyesClosedPath);
    }

    private void SyncPoseHotkeys()
    {
        _hotkeyCoordinator?.SyncPoses(_avatarProfile.Poses);
    }

    public void AdvanceBodyAnimation(double deltaMs)
    {
        // 1. Advance animated body loop independently of mouth
        if (_bodyLoopPlayer.IsAnimated && _bodyFrameBitmaps.Count > 0)
        {
            if (_bodyLoopPlayer.Advance(deltaMs))
            {
                int idx = _bodyLoopPlayer.CurrentFrameIndex;
                if (idx >= 0 && idx < _bodyFrameBitmaps.Count)
                {
                    CurrentBodyBitmap = _bodyFrameBitmaps[idx];
                }
            }
        }

        // 2. Speech Bounce / Squash (use release-smoothed speech state so syllable gaps never cause chatter/vibration)
        bool isSpeakingSteady = IsAboveNoiseGate ||
                                (!string.Equals(_activePhonemeId, "bmp", StringComparison.OrdinalIgnoreCase) &&
                                 !string.Equals(_activePhonemeId, "closed", StringComparison.OrdinalIgnoreCase));

        _bounceController.Update(deltaMs, isSpeakingSteady, ActivePoseBounceEnabled, ActivePoseBounceIntensity);
        if (Math.Abs(BounceOffsetY - _bounceController.OffsetY) > 0.05 ||
            Math.Abs(BounceScaleX - _bounceController.ScaleX) > 0.001 ||
            Math.Abs(BounceScaleY - _bounceController.ScaleY) > 0.001)
        {
            BounceOffsetY = _bounceController.OffsetY;
            BounceScaleX = _bounceController.ScaleX;
            BounceScaleY = _bounceController.ScaleY;
        }

        // 3. Random Blinking (for static poses or default avatar)
        bool canBlink = ActivePoseBlinkEnabled && !_bodyLoopPlayer.IsAnimated;
        if (_blinkController.Update(deltaMs, canBlink))
        {
            IsBlinking = _blinkController.IsBlinking;
            if (_bodyFrameBitmaps.Count > 0 && _blinkEyesClosedBitmap is not null)
            {
                CurrentBodyBitmap = IsBlinking ? _blinkEyesClosedBitmap : _bodyFrameBitmaps[0];
            }
        }

        // 4. Dangling Accessories & Hierarchical Avatar Nodes 2D Physics (expressive, smooth sway — zero jitter)
        if (DanglingAccessories.Count > 0 || AvatarNodes.Count > 0)
        {
            double dtSec = Math.Clamp(deltaMs / 1000.0, 0.0, 0.05);
            double bounceDelta = BounceOffsetY - _previousBounceOffsetY;
            _previousBounceOffsetY = BounceOffsetY;

            if (_speechImpulseCooldownMs > 0.0)
                _speechImpulseCooldownMs = Math.Max(0.0, _speechImpulseCooldownMs - deltaMs);

            // Low-pass filter voice energy so rapid syllable/consonant spikes never cause high-frequency vibration
            double targetSpeechLevel = isSpeakingSteady
                ? Math.Clamp((CurrentVolumePercent - 8.0) / 70.0, 0.35, 1.0)
                : 0.0;
            double levelAlpha = 1.0 - Math.Exp(-dtSec / 0.16);
            _smoothedSpeechLevel += (targetSpeechLevel - _smoothedSpeechLevel) * levelAlpha;

            double speechImpulseX = 0.0;
            if (isSpeakingSteady && !_previousSpeakingForDangling && _speechImpulseCooldownMs <= 0.0)
            {
                speechImpulseX = 220.0;
                _speechImpulseCooldownMs = 450.0;
            }

            _previousSpeakingForDangling = isSpeakingSteady;

            // Smooth, visible sinusoidal sway proportional to smoothed speech envelope (zero frame-to-frame volume jitter)
            _speechSwayPhase += dtSec * 2.1;
            double smoothSpeechSwayX = Math.Sin(_speechSwayPhase) * _smoothedSpeechLevel * 150.0;

            double rawAccelY = Math.Clamp(bounceDelta * 12.0, -100.0, 100.0);
            double accelYAlpha = 1.0 - Math.Exp(-dtSec / 0.08);
            _smoothedAccelY += (rawAccelY - _smoothedAccelY) * accelYAlpha;

            double accelX = speechImpulseX + smoothSpeechSwayX;
            double accelY = _smoothedAccelY;

            foreach (var item in DanglingAccessories)
            {
                item.StepPhysics(deltaMs, accelX, accelY);
            }

            EvaluateAvatarNodes(deltaMs, accelX, accelY);
        }
    }

    private void ResolveActiveMouthBitmap()
    {
        SyncAllMouthNodeBitmaps(_activePhonemeId, ActivePreviewPhoneme);

        var path = _avatarProfile.ResolveMouthPath(_activePose.Id, _activePhonemeId);
        if (string.IsNullOrWhiteSpace(path))
        {
            CurrentMouthBitmap = null;
            OnPropertyChanged(nameof(HasCustomMouth));
            return;
        }

        if (!_mouthBitmapCache.TryGetValue(path, out var cached))
        {
            var loaded = AvaloniaBitmapConverter.TryLoadBitmap(path);
            if (loaded is not null)
            {
                _mouthBitmapCache[path] = loaded;
                cached = loaded;
            }
        }

        CurrentMouthBitmap = cached;
        OnPropertyChanged(nameof(HasCustomMouth));
    }

    public bool CanUndo => _historyStack.CanUndo;
    public bool CanRedo => _historyStack.CanRedo;

    private void RefreshHistoryFlags()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    private void SaveAvatarProfile(string? coalesceKey = null)
    {
        _avatarProfileService?.Save(_avatarProfile);
        if (!_isApplyingHistory)
        {
            _historyStack.RecordState(_avatarProfile, coalesceKey);
            RefreshHistoryFlags();
        }
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        if (_historyStack.TryUndo(out var restored) && restored is not null)
        {
            ApplyHistorySnapshot(restored);
            StatusMessage = Loc["History.UndoToast"];
        }
    }

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo()
    {
        if (_historyStack.TryRedo(out var restored) && restored is not null)
        {
            ApplyHistorySnapshot(restored);
            StatusMessage = Loc["History.RedoToast"];
        }
    }

    private void ApplyHistorySnapshot(AvatarProfile restored)
    {
        _isApplyingHistory = true;
        try
        {
            var previousPoseId = _activePose?.Id;
            _avatarProfile = restored;
            var targetPose = _avatarProfile.Poses.FirstOrDefault(p =>
                                 string.Equals(p.Id, previousPoseId, StringComparison.OrdinalIgnoreCase))
                             ?? _avatarProfile.Poses.FirstOrDefault(p =>
                                 string.Equals(p.Id, _avatarProfile.DefaultPoseId, StringComparison.OrdinalIgnoreCase))
                             ?? _avatarProfile.Poses[0];

            RebuildPoseItems();
            RebuildDanglingAccessories();
            RebuildAvatarNodes();
            ActivatePose(targetPose, persistSelection: false);
            SyncPoseHotkeys();
            _avatarProfileService?.Save(_avatarProfile);
        }
        finally
        {
            _isApplyingHistory = false;
            RefreshHistoryFlags();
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
            HoldLockPercent = result.HoldRemainingRatio * 100.0;
            SilenceReleasePercent = result.SilenceReleaseProgress * 100.0;
            HysteresisLeadPercent = Math.Min(100.0, result.HysteresisLead * 200.0);
            bool phonemeChanged = !string.Equals(_activePhonemeId, result.DetectedPhonemeId, StringComparison.OrdinalIgnoreCase) ||
                                  !string.Equals(ActivePreviewPhoneme, result.DetectedPhonemeName, StringComparison.Ordinal);
            _activePhonemeId = result.DetectedPhonemeId;
            ActivePreviewPhoneme = result.DetectedPhonemeName;
            if (phonemeChanged)
            {
                ResolveActiveMouthBitmap();
            }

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
            s.StageAvatarScale = StageAvatarScale;
            s.StageAvatarOffsetX = StageAvatarOffsetX;
            s.StageAvatarOffsetY = StageAvatarOffsetY;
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
        OnPropertyChanged(nameof(NoiseGateStatusLabel));
        if (_activePose is not null)
        {
            ActiveBodySummary = FormatPoseMediaSummary(_activePose);
            RebuildSceneTreeEntries();
        }

        foreach (var item in PhonemeItems)
            item.RefreshLabels();

        foreach (var slot in MouthSlots)
            slot.RefreshLabels();

        foreach (var poseItem in Poses)
        {
            var pose = _avatarProfile.Poses.FirstOrDefault(p => p.Id == poseItem.PoseId);
            if (pose is not null)
                poseItem.MediaSummary = FormatPoseMediaSummary(pose);
        }

        StatusMessage = Loc["Status.Ready"];
    }

    private void RaiseDerivedStageProperties()
    {
        OnPropertyChanged(nameof(IsCustomStageColor));
        OnPropertyChanged(nameof(IsStageTransparent));
        OnPropertyChanged(nameof(StageBackgroundBrush));
        OnPropertyChanged(nameof(StageCharacterScaleX));
        OnPropertyChanged(nameof(StageAvatarScaleX));
        OnPropertyChanged(nameof(EffectiveStageScaleX));
        OnPropertyChanged(nameof(EffectiveStageScaleY));
        OnPropertyChanged(nameof(EffectiveStageOffsetY));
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
        OnPropertyChanged(nameof(StageAvatarScaleX));
        OnPropertyChanged(nameof(EffectiveStageScaleX));
        PersistCurrentSettings();
    }

    partial void OnStageAvatarScaleChanged(double value)
    {
        OnPropertyChanged(nameof(StageAvatarScaleX));
        OnPropertyChanged(nameof(EffectiveStageScaleX));
        OnPropertyChanged(nameof(EffectiveStageScaleY));
        PersistCurrentSettings();
    }

    partial void OnStageAvatarOffsetXChanged(double value) => PersistCurrentSettings();

    partial void OnStageAvatarOffsetYChanged(double value)
    {
        OnPropertyChanged(nameof(EffectiveStageOffsetY));
        PersistCurrentSettings();
    }

    partial void OnBounceOffsetYChanged(double value) => OnPropertyChanged(nameof(EffectiveStageOffsetY));
    partial void OnBounceScaleXChanged(double value) => OnPropertyChanged(nameof(EffectiveStageScaleX));
    partial void OnBounceScaleYChanged(double value) => OnPropertyChanged(nameof(EffectiveStageScaleY));

    partial void OnActivePoseHotkeyModeChanged(HotkeyTriggerMode value)
    {
        OnPropertyChanged(nameof(ActivePoseHotkeyModeIndex));
        if (_isUpdatingPoseFields) return;
        _activePose.HotkeyMode = value;
        SyncPoseHotkeys();
        SaveAvatarProfile();
    }

    partial void OnActivePoseBounceEnabledChanged(bool value)
    {
        if (_isUpdatingPoseFields) return;
        _activePose.BounceEnabled = value;
        SaveAvatarProfile();
    }

    partial void OnActivePoseBounceIntensityChanged(double value)
    {
        if (_isUpdatingPoseFields) return;
        _activePose.BounceIntensity = Math.Clamp(value, 0.2, 2.5);
        SaveAvatarProfile();
    }

    partial void OnActivePoseBlinkEnabledChanged(bool value)
    {
        if (_isUpdatingPoseFields) return;
        _activePose.BlinkEnabled = value;
        if (!value)
        {
            IsBlinking = false;
            if (_bodyFrameBitmaps.Count > 0)
                CurrentBodyBitmap = _bodyFrameBitmaps[0];
        }

        SaveAvatarProfile();
    }

    partial void OnActivePoseVideoChromaKeyEnabledChanged(bool value)
    {
        if (_isUpdatingPoseFields) return;
        _activePose.VideoChromaKeyEnabled = value;
        if (IsVideoPose)
            LoadActivePoseBodyMedia();
        SaveAvatarProfile();
    }

    public void AdjustStageAvatarScale(double delta)
    {
        StageAvatarScale = Math.Clamp(Math.Round(StageAvatarScale + delta, 2), 0.01, 20.0);
    }

    public void NudgeStageAvatarPosition(double deltaX, double deltaY)
    {
        StageAvatarOffsetX = Math.Clamp(Math.Round(StageAvatarOffsetX + deltaX, 1), -5000, 5000);
        StageAvatarOffsetY = Math.Clamp(Math.Round(StageAvatarOffsetY + deltaY, 1), -5000, 5000);
    }

    [RelayCommand]
    private void ResetStageAvatarTransform()
    {
        StageAvatarScale = 1.0;
        StageAvatarOffsetX = 0.0;
        StageAvatarOffsetY = 0.0;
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
        OnPropertyChanged(nameof(NoiseGateStatusLabel));
    }

    partial void OnIsAboveNoiseGateChanged(bool value)
    {
        OnPropertyChanged(nameof(NoiseGateStatusLabel));
        OnPropertyChanged(nameof(VolumeBarBrush));
    }

    partial void OnActivePreviewPhonemeChanged(string value)
    {
        OnPropertyChanged(nameof(MouthWidth));
        OnPropertyChanged(nameof(MouthHeight));
    }

    partial void OnActivePoseNameChanged(string value)
    {
        if (_isUpdatingPoseFields || string.IsNullOrWhiteSpace(value))
            return;

        _activePose.Name = value.Trim();
        var item = Poses.FirstOrDefault(p => p.PoseId == _activePose.Id);
        if (item is not null)
            item.Name = _activePose.Name;

        SaveAvatarProfile();
    }

    partial void OnActivePoseFpsChanged(double value)
    {
        if (_isUpdatingPoseFields)
            return;

        _activePose.Fps = Math.Clamp(value, 1.0, 60.0);
        ActiveBodySummary = FormatPoseMediaSummary(_activePose);
        var item = Poses.FirstOrDefault(p => p.PoseId == _activePose.Id);
        if (item is not null)
            item.MediaSummary = ActiveBodySummary;

        if (_activePose.BodyMediaType == BodyMediaType.PngSequence)
        {
            LoadActivePoseBodyMedia();
        }

        SaveAvatarProfile();
    }

    partial void OnMouthOffsetXChanged(double value) => UpdateActiveMouthTransform();
    partial void OnMouthOffsetYChanged(double value) => UpdateActiveMouthTransform();
    partial void OnMouthScaleXChanged(double value) => UpdateActiveMouthTransform();
    partial void OnMouthScaleYChanged(double value) => UpdateActiveMouthTransform();
    partial void OnMouthRotationDegreesChanged(double value) => UpdateActiveMouthTransform();

    private void UpdateActiveMouthTransform()
    {
        if (_isUpdatingPoseFields)
            return;

        _activePose.MouthTransform.OffsetX = MouthOffsetX;
        _activePose.MouthTransform.OffsetY = MouthOffsetY;
        _activePose.MouthTransform.ScaleX = MouthScaleX;
        _activePose.MouthTransform.ScaleY = MouthScaleY;
        _activePose.MouthTransform.RotationDegrees = MouthRotationDegrees;
        SaveAvatarProfile();
    }

    public void NudgeMouthPosition(double deltaX, double deltaY)
    {
        MouthOffsetX = Math.Clamp(Math.Round(MouthOffsetX + deltaX, 1), -5000, 5000);
        MouthOffsetY = Math.Clamp(Math.Round(MouthOffsetY + deltaY, 1), -5000, 5000);
    }

    [RelayCommand]
    private void ResetMouthTransform()
    {
        MouthOffsetX = 0;
        MouthOffsetY = 52;
        MouthScaleX = 1.0;
        MouthScaleY = 1.0;
        MouthRotationDegrees = 0;
    }

    [RelayCommand]
    private void SelectPose(string poseId)
    {
        var found = _avatarProfile.Poses.FirstOrDefault(p =>
            string.Equals(p.Id, poseId, StringComparison.OrdinalIgnoreCase));
        if (found is not null)
        {
            ActivatePose(found, persistSelection: true);
        }
    }

    [RelayCommand]
    private void AddPose()
    {
        var name = string.IsNullOrWhiteSpace(NewPoseName)
            ? $"Pose {_avatarProfile.Poses.Count + 1}"
            : NewPoseName.Trim();

        var pose = new PoseDefinition
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = name,
            BodyMediaType = BodyMediaType.StaticPng,
            Fps = 24.0,
            MouthTransform = new MouthTransform { OffsetX = 0, OffsetY = 52, ScaleX = 1.0, ScaleY = 1.0, RotationDegrees = 0 }
        };

        _avatarProfile.Poses.Add(pose);
        NewPoseName = string.Empty;
        RebuildPoseItems();
        ActivatePose(pose, persistSelection: true);
    }

    [RelayCommand]
    private void DuplicateSelectedPose()
    {
        var copy = new PoseDefinition
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = $"{_activePose.Name} (Copy)",
            BodyMediaType = _activePose.BodyMediaType,
            BodySourcePaths = new List<string>(_activePose.BodySourcePaths),
            Fps = _activePose.Fps,
            MouthTransform = new MouthTransform
            {
                OffsetX = _activePose.MouthTransform.OffsetX,
                OffsetY = _activePose.MouthTransform.OffsetY,
                ScaleX = _activePose.MouthTransform.ScaleX,
                ScaleY = _activePose.MouthTransform.ScaleY,
                RotationDegrees = _activePose.MouthTransform.RotationDegrees
            },
            MouthOverrides = new Dictionary<string, string>(_activePose.MouthOverrides, StringComparer.OrdinalIgnoreCase)
        };

        _avatarProfile.Poses.Add(copy);
        RebuildPoseItems();
        ActivatePose(copy, persistSelection: true);
    }

    [RelayCommand]
    private void DeleteSelectedPose()
    {
        if (_avatarProfile.Poses.Count <= 1)
            return;

        _avatarProfile.Poses.Remove(_activePose);
        var next = _avatarProfile.Poses[0];
        RebuildPoseItems();
        ActivatePose(next, persistSelection: true);
    }

    [RelayCommand]
    private void ApplyPoseHotkey()
    {
        if (string.IsNullOrWhiteSpace(ActivePoseHotkeyGesture))
        {
            ClearPoseHotkey();
            return;
        }

        if (!HotkeyGestureParser.TryParse(ActivePoseHotkeyGesture, out var parsed) || parsed is null)
        {
            StatusMessage = Loc["Poses.HotkeyInvalidToast"];
            return;
        }

        ActivePoseHotkeyGesture = parsed.NormalizedGesture;
        _activePose.HotkeyGesture = parsed.NormalizedGesture;
        _activePose.HotkeyMode = ActivePoseHotkeyMode;
        SyncPoseHotkeys();
        SaveAvatarProfile();
        StatusMessage = Loc["Poses.HotkeySavedToast"];
    }

    [RelayCommand]
    private void ClearPoseHotkey()
    {
        ActivePoseHotkeyGesture = string.Empty;
        _activePose.HotkeyGesture = null;
        SyncPoseHotkeys();
        SaveAvatarProfile();
        StatusMessage = Loc["Settings.SavedToast"];
    }

    public void AssignBlinkEyesClosedFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return;

        _activePose.BlinkEyesClosedPath = filePath;
        ActivePoseBlinkFileSummary = Path.GetFileName(filePath);
        ReloadBlinkBitmap();
        SaveAvatarProfile();
    }

    [RelayCommand]
    private void ClearBlinkEyesClosed()
    {
        _activePose.BlinkEyesClosedPath = null;
        ActivePoseBlinkFileSummary = "—";
        ReloadBlinkBitmap();
        SaveAvatarProfile();
    }

    public bool ExportAvatarPackage(string outputTtoonPath)
    {
        try
        {
            _avatarPackageService.ExportAvatar(_avatarProfile, outputTtoonPath);
            StatusMessage = Loc["Poses.ExportSuccessToast"];
            return true;
        }
        catch
        {
            StatusMessage = Loc["Poses.PackageErrorToast"];
            return false;
        }
    }

    [ObservableProperty]
    private bool _hasUncalibratedImportAlert;

    [ObservableProperty]
    private string _uncalibratedImportAlertMessage = string.Empty;

    [RelayCommand]
    private void DismissUncalibratedImportAlert() => HasUncalibratedImportAlert = false;

    [RelayCommand]
    private void GoToAudioTab()
    {
        SelectedTabIndex = 1;
    }

    private List<string> EnsureImportedPhonemesExist(AvatarProfile imported)
    {
        var desired = new Dictionary<string, (string Name, bool IsSilence)>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in imported.Phonemes)
        {
            if (!string.IsNullOrWhiteSpace(p.Id))
                desired[p.Id.Trim()] = (string.IsNullOrWhiteSpace(p.Name) ? p.Id.Trim().ToUpperInvariant() : p.Name.Trim(), p.IsSilence);
        }

        foreach (var key in imported.DefaultMouthPaths.Keys)
        {
            if (!string.IsNullOrWhiteSpace(key) && !desired.ContainsKey(key.Trim()))
                desired[key.Trim()] = (key.Trim().Replace('_', ' ').ToUpperInvariant(), false);
        }

        foreach (var pose in imported.Poses)
        {
            foreach (var key in pose.MouthOverrides.Keys)
            {
                if (!string.IsNullOrWhiteSpace(key) && !desired.ContainsKey(key.Trim()))
                    desired[key.Trim()] = (key.Trim().Replace('_', ' ').ToUpperInvariant(), false);
            }
        }

        foreach (var node in imported.Nodes)
        {
            foreach (var key in node.MouthPaths.Keys)
            {
                if (!string.IsNullOrWhiteSpace(key) && !desired.ContainsKey(key.Trim()))
                    desired[key.Trim()] = (key.Trim().Replace('_', ' ').ToUpperInvariant(), false);
            }
        }

        var newlyCreated = new List<string>();
        foreach (var (rawId, info) in desired)
        {
            var id = rawId.ToLowerInvariant();
            if (_audioEngine is not null)
            {
                bool exists = _audioEngine.VoiceProfile.Phonemes.Any(p =>
                    string.Equals(p.PhonemeId, id, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    _audioEngine.VoiceProfile.Phonemes.Add(new PhonemeSample
                    {
                        PhonemeId = id,
                        PhonemeName = info.Name,
                        IsSilence = info.IsSilence
                    });
                    if (!info.IsSilence)
                        newlyCreated.Add(info.Name);
                }
            }
            else
            {
                bool exists = PhonemeItems.Any(p =>
                    string.Equals(p.PhonemeId, id, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    PhonemeItems.Add(new PhonemeCalibrationItemViewModel(Loc, id, info.Name, info.IsSilence, false));
                    if (!info.IsSilence)
                        newlyCreated.Add(info.Name);
                }
            }

            if (!imported.Phonemes.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)))
            {
                imported.Phonemes.Add(new PhonemeDefinition
                {
                    Id = id,
                    Name = info.Name,
                    IsSilence = info.IsSilence
                });
            }
        }

        if (newlyCreated.Count > 0 && _audioEngine is not null)
        {
            _voiceProfileService?.Save(_audioEngine.VoiceProfile);
            RebuildPhonemeItems();
        }

        return newlyCreated;
    }

    public bool ImportAvatarPackage(string ttoonPath)
    {
        try
        {
            var extractRoot = _avatarProfileService?.AvatarsDirectory
                              ?? Path.Combine(Path.GetTempPath(), "TalkativeToon", "avatars");
            var imported = _avatarPackageService.ImportAvatar(ttoonPath, extractRoot);
            if (imported.Poses.Count == 0)
                return false;

            var createdPhonemes = EnsureImportedPhonemesExist(imported);

            _avatarProfile = imported;
            var targetPose = _avatarProfile.Poses.FirstOrDefault(p =>
                                 string.Equals(p.Id, _avatarProfile.DefaultPoseId, StringComparison.OrdinalIgnoreCase))
                             ?? _avatarProfile.Poses[0];

            RebuildPoseItems();
            RebuildDanglingAccessories();
            RebuildAvatarNodes();
            ActivatePose(targetPose, persistSelection: true);
            SyncPoseHotkeys();

            if (createdPhonemes.Count > 0)
            {
                UncalibratedImportAlertMessage = string.Format(
                    Loc["Audio.UncalibratedAlertBody"],
                    string.Join(", ", createdPhonemes));
                HasUncalibratedImportAlert = true;
                StatusMessage = UncalibratedImportAlertMessage;
            }
            else
            {
                StatusMessage = Loc["Poses.ImportSuccessToast"];
            }

            return true;
        }
        catch
        {
            StatusMessage = Loc["Poses.PackageErrorToast"];
            return false;
        }
    }

    public bool AssignBodyFiles(IReadOnlyList<string> filePaths)
    {
        if (filePaths is null || filePaths.Count == 0)
            return false;

        var valid = filePaths.Where(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p)).ToList();
        if (valid.Count == 0)
            return false;

        _activePose.BodySourcePaths = valid;
        _activePose.BodyMediaType = _mediaDecoder.DetectMediaType(valid);
        IsPngSequencePose = _activePose.BodyMediaType == BodyMediaType.PngSequence;
        IsVideoPose = _activePose.BodyMediaType is BodyMediaType.WebmVideo or BodyMediaType.Mp4Video;
        ActiveBodySummary = FormatPoseMediaSummary(_activePose);

        var poseItem = Poses.FirstOrDefault(p => p.PoseId == _activePose.Id);
        if (poseItem is not null)
            poseItem.MediaSummary = ActiveBodySummary;

        LoadActivePoseBodyMedia();
        SaveAvatarProfile();
        StatusMessage = HasCustomBody ? Loc["Poses.MediaLoadedToast"] : Loc["Poses.MediaErrorToast"];
        return HasCustomBody;
    }

    [RelayCommand]
    private void ClearBodyMedia()
    {
        _activePose.BodySourcePaths.Clear();
        _activePose.BodyMediaType = BodyMediaType.StaticPng;
        IsPngSequencePose = false;
        ActiveBodySummary = FormatPoseMediaSummary(_activePose);

        var poseItem = Poses.FirstOrDefault(p => p.PoseId == _activePose.Id);
        if (poseItem is not null)
            poseItem.MediaSummary = ActiveBodySummary;

        LoadActivePoseBodyMedia();
        SaveAvatarProfile();
    }

    public void AssignBaseMouthFile(string phonemeId, string filePath)
    {
        if (string.IsNullOrWhiteSpace(phonemeId) || string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return;

        if (SelectedNode is { IsMouthNode: true } selectedMouth)
        {
            selectedMouth.Model.MouthPaths[phonemeId] = filePath;
            if (string.Equals(selectedMouth.Id, AvatarNode.DefaultMouthId, StringComparison.OrdinalIgnoreCase))
                _avatarProfile.DefaultMouthPaths[phonemeId] = filePath;
        }
        else
        {
            _avatarProfile.DefaultMouthPaths[phonemeId] = filePath;
            var primaryMouth = _avatarProfile.Nodes.FirstOrDefault(n =>
                string.Equals(n.Id, AvatarNode.DefaultMouthId, StringComparison.OrdinalIgnoreCase));
            if (primaryMouth is not null)
                primaryMouth.MouthPaths[phonemeId] = filePath;
        }

        _mouthBitmapCache.Remove(filePath);

        var slot = MouthSlots.FirstOrDefault(s => string.Equals(s.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (slot is not null)
            slot.BasePath = filePath;

        ResolveActiveMouthBitmap();
        SaveAvatarProfile();
    }

    public void AssignPoseMouthOverrideFile(string phonemeId, string filePath)
    {
        if (string.IsNullOrWhiteSpace(phonemeId) || string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return;

        _activePose.MouthOverrides[phonemeId] = filePath;
        _mouthBitmapCache.Remove(filePath);

        var slot = MouthSlots.FirstOrDefault(s => string.Equals(s.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (slot is not null)
            slot.OverridePath = filePath;

        ResolveActiveMouthBitmap();
        SaveAvatarProfile();
    }

    partial void OnSelectedDanglingAccessoryChanged(DanglingAccessoryItemViewModel? value)
    {
        OnPropertyChanged(nameof(HasSelectedDanglingAccessory));
    }

    private void RebuildDanglingAccessories()
    {
        foreach (var existing in DanglingAccessories)
        {
            existing.PropertyChanged -= OnDanglingItemPropertyChanged;
            existing.Dispose();
        }

        DanglingAccessories.Clear();
        foreach (var acc in _avatarProfile.DanglingAccessories)
        {
            var vm = new DanglingAccessoryItemViewModel(acc);
            vm.PropertyChanged += OnDanglingItemPropertyChanged;
            DanglingAccessories.Add(vm);
        }

        SelectedDanglingAccessory = DanglingAccessories.FirstOrDefault();
        OnPropertyChanged(nameof(HasNoDanglingAccessories));
    }

    private void OnDanglingItemPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DanglingAccessoryItemViewModel.CurrentAngleDegrees)
            or nameof(DanglingAccessoryItemViewModel.ClothBitmap)
            or nameof(DanglingAccessoryItemViewModel.SolidBitmap))
        {
            return;
        }

        SaveAvatarProfile();
    }

    public bool AddDanglingAccessoryFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        var model = new DanglingAccessory
        {
            Name = Path.GetFileNameWithoutExtension(filePath),
            ImagePath = filePath
        };
        model.ApplyPreset(DanglingPreset.EarringJewelry);

        _avatarProfile.DanglingAccessories.Add(model);
        var vm = new DanglingAccessoryItemViewModel(model);
        vm.PropertyChanged += OnDanglingItemPropertyChanged;
        DanglingAccessories.Add(vm);
        SelectedDanglingAccessory = vm;
        OnPropertyChanged(nameof(HasNoDanglingAccessories));
        SaveAvatarProfile();
        StatusMessage = Loc["Dangling.AddedToast"];
        return true;
    }

    [RelayCommand]
    private void SelectDanglingAccessory(string id)
    {
        var found = DanglingAccessories.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (found is not null)
            SelectedDanglingAccessory = found;
    }

    [RelayCommand]
    private void DeleteSelectedDanglingAccessory()
    {
        if (SelectedDanglingAccessory is null)
            return;

        var target = SelectedDanglingAccessory;
        target.PropertyChanged -= OnDanglingItemPropertyChanged;
        _avatarProfile.DanglingAccessories.Remove(target.Model);
        DanglingAccessories.Remove(target);
        target.Dispose();

        SelectedDanglingAccessory = DanglingAccessories.FirstOrDefault();
        OnPropertyChanged(nameof(HasNoDanglingAccessories));
        SaveAvatarProfile();
    }

    [RelayCommand]
    private void ApplyDanglingPreset(string presetName)
    {
        if (SelectedDanglingAccessory is null || !Enum.TryParse<DanglingPreset>(presetName, ignoreCase: true, out var preset))
            return;

        SelectedDanglingAccessory.ApplyPreset(preset);
        SelectedDanglingAccessory.ApplyImpulse(180.0, -50.0);
        SaveAvatarProfile();
    }

    [RelayCommand]
    private void TestShakeDangling()
    {
        foreach (var item in DanglingAccessories)
        {
            item.ApplyImpulse(260.0, -80.0);
        }
    }

    [RelayCommand]
    private void ClearBaseMouth(string phonemeId)
    {
        if (string.IsNullOrWhiteSpace(phonemeId))
            return;

        if (SelectedNode is { IsMouthNode: true } selectedMouth)
        {
            selectedMouth.Model.MouthPaths.Remove(phonemeId);
            if (string.Equals(selectedMouth.Id, AvatarNode.DefaultMouthId, StringComparison.OrdinalIgnoreCase))
                _avatarProfile.DefaultMouthPaths.Remove(phonemeId);
        }
        else
        {
            _avatarProfile.DefaultMouthPaths.Remove(phonemeId);
            var primaryMouth = _avatarProfile.Nodes.FirstOrDefault(n =>
                string.Equals(n.Id, AvatarNode.DefaultMouthId, StringComparison.OrdinalIgnoreCase));
            primaryMouth?.MouthPaths.Remove(phonemeId);
        }

        var slot = MouthSlots.FirstOrDefault(s => string.Equals(s.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (slot is not null)
            slot.BasePath = null;

        ResolveActiveMouthBitmap();
        SaveAvatarProfile();
    }

    [RelayCommand]
    private void ClearPoseMouthOverride(string phonemeId)
    {
        if (string.IsNullOrWhiteSpace(phonemeId))
            return;

        _activePose.MouthOverrides.Remove(phonemeId);
        var slot = MouthSlots.FirstOrDefault(s => string.Equals(s.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
        if (slot is not null)
            slot.OverridePath = null;

        ResolveActiveMouthBitmap();
        SaveAvatarProfile();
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
            HoldLockPercent = 0.0;
            SilenceReleasePercent = 0.0;
            HysteresisLeadPercent = 0.0;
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
            var slot = MouthSlots.FirstOrDefault(s =>
                string.Equals(s.PhonemeId, phonemeId, StringComparison.OrdinalIgnoreCase));
            if (slot is not null)
                slot.NeedsCalibration = false;

            if (!PhonemeItems.Any(p => p.NeedsCalibration))
                HasUncalibratedImportAlert = false;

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
        RebuildMouthSlots();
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
        RebuildMouthSlots();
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
        if (string.IsNullOrWhiteSpace(phoneme))
            return;

        var match = PhonemeItems.FirstOrDefault(p =>
            string.Equals(p.PhonemeName, phoneme, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(p.PhonemeId, phoneme, StringComparison.OrdinalIgnoreCase));

        _activePhonemeId = match?.PhonemeId ?? phoneme.Trim().ToLowerInvariant();
        ActivePreviewPhoneme = match?.PhonemeName ?? phoneme;
        ResolveActiveMouthBitmap();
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

        ClearBodyBitmaps();
        _blinkEyesClosedBitmap?.Dispose();
        _blinkEyesClosedBitmap = null;
        _hotkeyCoordinator?.Dispose();
        foreach (var item in DanglingAccessories)
        {
            item.PropertyChanged -= OnDanglingItemPropertyChanged;
            item.Dispose();
        }

        DanglingAccessories.Clear();
        DisposeAvatarNodes();
        foreach (var bmp in _mouthBitmapCache.Values)
        {
            bmp.Dispose();
        }

        _mouthBitmapCache.Clear();
    }
}
