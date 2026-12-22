using CommunityToolkit.Mvvm.ComponentModel;
using TalkativeToon.Core.Localization;

namespace TalkativeToon.App.ViewModels;

public sealed partial class PoseItemViewModel : ObservableObject
{
    public string PoseId { get; }

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string _mediaSummary;

    [ObservableProperty]
    private bool _isActive;

    public PoseItemViewModel(string poseId, string name, string mediaSummary, bool isActive)
    {
        PoseId = poseId;
        _name = name;
        _mediaSummary = mediaSummary;
        _isActive = isActive;
    }
}

public sealed partial class MouthSlotViewModel : ObservableObject
{
    private readonly ILocalizationService _loc;

    public string PhonemeId { get; }
    public string PhonemeName { get; }

    [ObservableProperty]
    private string? _basePath;

    [ObservableProperty]
    private string? _overridePath;

    public bool HasOverride => !string.IsNullOrWhiteSpace(OverridePath);
    public bool HasBase => !string.IsNullOrWhiteSpace(BasePath);

    public string SourceBadge =>
        HasOverride
            ? _loc["Poses.SourceOverride"]
            : HasBase
                ? _loc["Poses.SourceBase"]
                : _loc["Poses.SourceVector"];

    public string FileNameSummary
    {
        get
        {
            var effective = HasOverride ? OverridePath : BasePath;
            return string.IsNullOrWhiteSpace(effective) ? "—" : Path.GetFileName(effective);
        }
    }

    public MouthSlotViewModel(
        ILocalizationService loc,
        string phonemeId,
        string phonemeName,
        string? basePath,
        string? overridePath)
    {
        _loc = loc;
        PhonemeId = phonemeId;
        PhonemeName = phonemeName;
        _basePath = basePath;
        _overridePath = overridePath;
    }

    public void RefreshLabels()
    {
        OnPropertyChanged(nameof(SourceBadge));
        OnPropertyChanged(nameof(FileNameSummary));
    }

    partial void OnBasePathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasBase));
        RefreshLabels();
    }

    partial void OnOverridePathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasOverride));
        RefreshLabels();
    }
}
