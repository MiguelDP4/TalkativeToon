using Avalonia;
using Avalonia.Controls;

namespace TalkativeToon.App.Controls;

/// <summary>
/// Vector mouth illustration supporting the 9 classic animation visemes:
/// BMP (closed), AE, CDGKNSTXYZ, R, TH, O, QW, L, FV.
/// </summary>
public sealed partial class DefaultMouthView : UserControl
{
    public static readonly StyledProperty<string> PhonemeProperty =
        AvaloniaProperty.Register<DefaultMouthView, string>(nameof(Phoneme), defaultValue: "BMP");

    public string Phoneme
    {
        get => GetValue(PhonemeProperty);
        set => SetValue(PhonemeProperty, value);
    }

    public DefaultMouthView()
    {
        InitializeComponent();
        UpdateVisibleMouth(Phoneme);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PhonemeProperty)
        {
            UpdateVisibleMouth(change.GetNewValue<string>());
        }
    }

    public static string NormalizeVisemeKey(string? phoneme)
    {
        if (string.IsNullOrWhiteSpace(phoneme))
            return "BMP";

        var upper = phoneme.Trim().ToUpperInvariant().Replace(" ", "").Replace("/", "");
        return upper switch
        {
            "BMP" or "CERRADA" or "M" or "B" or "P" => "BMP",
            "AE" or "A" or "E" => "AE",
            "CDGKNSTXYZ" or "I" or "S" or "C" or "D" or "G" or "K" or "N" or "T" or "X" or "Y" or "Z" => "CDGKNSTXYZ",
            "R" => "R",
            "TH" => "TH",
            "O" => "O",
            "QW" or "U" or "Q" or "W" => "QW",
            "L" => "L",
            "FV" or "SF" or "F" or "V" => "FV",
            _ => "AE"
        };
    }

    private void UpdateVisibleMouth(string? phoneme)
    {
        var key = NormalizeVisemeKey(phoneme);

        MouthBmp.IsVisible = key == "BMP";
        MouthAe.IsVisible = key == "AE";
        MouthCdgknstxyz.IsVisible = key == "CDGKNSTXYZ";
        MouthR.IsVisible = key == "R";
        MouthTh.IsVisible = key == "TH";
        MouthO.IsVisible = key == "O";
        MouthQw.IsVisible = key == "QW";
        MouthL.IsVisible = key == "L";
        MouthFv.IsVisible = key == "FV";
    }
}
