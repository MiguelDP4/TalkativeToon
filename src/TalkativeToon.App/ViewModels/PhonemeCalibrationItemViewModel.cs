using CommunityToolkit.Mvvm.ComponentModel;
using TalkativeToon.Core.Localization;

namespace TalkativeToon.App.ViewModels;

public sealed partial class PhonemeCalibrationItemViewModel : ObservableObject
{
    private readonly ILocalizationService _loc;

    public string PhonemeId { get; }
    public string PhonemeName { get; }
    public bool IsSilence { get; }
    public bool CanCalibrate => !IsSilence;
    public bool CanRemove => !IsSilence;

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
                : _loc["Audio.UncalibratedTag"];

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

    partial void OnIsCalibratedChanged(bool value) => OnPropertyChanged(nameof(StatusBadge));
    partial void OnIsCalibratingChanged(bool value) => OnPropertyChanged(nameof(CalibrateButtonLabel));
}
