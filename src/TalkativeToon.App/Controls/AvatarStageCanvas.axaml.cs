using Avalonia;
using Avalonia.Controls;

namespace TalkativeToon.App.Controls;

public sealed partial class AvatarStageCanvas : UserControl
{
    public static readonly StyledProperty<bool> ShowAnchorMarkerProperty =
        AvaloniaProperty.Register<AvatarStageCanvas, bool>(nameof(ShowAnchorMarker), defaultValue: false);

    public bool ShowAnchorMarker
    {
        get => GetValue(ShowAnchorMarkerProperty);
        set => SetValue(ShowAnchorMarkerProperty, value);
    }

    public AvatarStageCanvas()
    {
        InitializeComponent();
        AnchorMarkerRoot.IsVisible = ShowAnchorMarker;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ShowAnchorMarkerProperty)
        {
            AnchorMarkerRoot.IsVisible = ShowAnchorMarker;
        }
    }
}
