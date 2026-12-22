using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using TalkativeToon.Core.Localization;

namespace TalkativeToon.App.ViewModels;

public sealed partial class PhonemeCalibrationItemViewModel : ObservableObject
{
    private static readonly IBrush WarningAmberBrush = new SolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush WarningTintBrush = new SolidColorBrush(Color.Parse("#26F59E0B"));
    private static readonly IBrush SuccessGreenBrush = new SolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush SilenceMutedBrush = new SolidColorBrush(Color.Parse("#9EB3C2"));
    private static readonly IBrush NormalBorderBrush = new SolidColorBrush(Color.Parse("#2E4A7A"));
    private static readonly IBrush TransparentBrush = Brushes.Transparent;

    private readonly ILocalizationService _loc;

    public string PhonemeId { get; }
    public string PhonemeName { get; }
    public bool IsSilence { get; }
    public bool CanCalibrate => !IsSilence;
    public bool CanRemove => !IsSilence;
    public bool NeedsCalibration => !IsSilence && !IsCalibrated;

    [ObservableProperty]
    private bool _isCalibrated;

    [ObservableProperty]
    private bool _isCalibrating;

    [ObservableProperty]
    private double _similarityPercent;

    public string StatusBadge =>
        IsSilence
            ? _loc["Audio.SilenceTag"]
            : IsCalibrated
                ? _loc["Audio.CalibratedTag"]
                : $"⚠ {_loc["Audio.UncalibratedTag"]}";

    public IBrush StatusBadgeBrush =>
        IsSilence
            ? SilenceMutedBrush
            : IsCalibrated
                ? SuccessGreenBrush
                : WarningAmberBrush;

    public IBrush CardBorderBrush => NeedsCalibration ? WarningAmberBrush : NormalBorderBrush;
    public IBrush CardBackgroundBrush => NeedsCalibration ? WarningTintBrush : TransparentBrush;

    public string CalibrateButtonLabel =>
        IsCalibrating ? _loc["Audio.CalibratingBtn"] : _loc["Audio.CalibrateBtn"];

    public PhonemeCalibrationItemViewModel(
        ILocalizationService localizationService,
        string phonemeId,
        string phonemeName,
        bool isSilence,
        bool isCalibrated)
    {
        _loc = localizationService;
        PhonemeId = phonemeId;
        PhonemeName = phonemeName;
        IsSilence = isSilence;
        _isCalibrated = isCalibrated;
    }

    public void RefreshLabels()
    {
        OnPropertyChanged(nameof(StatusBadge));
        OnPropertyChanged(nameof(CalibrateButtonLabel));
    }

    partial void OnIsCalibratedChanged(bool value)
    {
        OnPropertyChanged(nameof(NeedsCalibration));
        OnPropertyChanged(nameof(StatusBadge));
        OnPropertyChanged(nameof(StatusBadgeBrush));
        OnPropertyChanged(nameof(CardBorderBrush));
        OnPropertyChanged(nameof(CardBackgroundBrush));
    }

    partial void OnIsCalibratingChanged(bool value) => OnPropertyChanged(nameof(CalibrateButtonLabel));
}
