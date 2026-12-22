using System.Text.RegularExpressions;

namespace TalkativeToon.Core.Models;

public sealed partial class AppSettings
{
    public AppThemePreference Theme { get; set; } = AppThemePreference.Dark;
    public LanguagePreference Language { get; set; } = LanguagePreference.Auto;

    public string? AudioDeviceId { get; set; }
    public double NoiseGateThresholdDb { get; set; } = -45.0;
    public int PhonemeHoldTimeMs { get; set; } = 55;
    public int SilenceReleaseTimeMs { get; set; } = 80;
    public double HysteresisMargin { get; set; } = 0.08;

    public string? LastAvatarPath { get; set; }
    public string? LastVoiceProfilePath { get; set; }

    public StageBackgroundMode StageBackgroundMode { get; set; } = StageBackgroundMode.ChromaGreen;
    public string StageCustomBackgroundHex { get; set; } = "#00FF00";
    public bool StageAlwaysOnTop { get; set; }
    public bool StageBorderless { get; set; }
    public bool StageFlipHorizontal { get; set; }
    public double StageAvatarScale { get; set; } = 1.0;
    public double StageAvatarOffsetX { get; set; }
    public double StageAvatarOffsetY { get; set; }

    public double MainWindowWidth { get; set; } = 1080;
    public double MainWindowHeight { get; set; } = 720;
    public double StageWindowWidth { get; set; } = 640;
    public double StageWindowHeight { get; set; } = 640;

    public List<string> NodeColorPalette { get; set; } = CreateDefaultNodeColorPalette();

    public static List<string> CreateDefaultNodeColorPalette() => new()
    {
        "#1C7293", // Kroma Cerulean
        "#10B981", // Emerald
        "#F59E0B", // Gold
        "#F97316", // Orange
        "#EF4444", // Coral Red
        "#A855F7", // Purple
        "#EC4899", // Pink
        "#94A3B8"  // Slate
    };

    public void Normalize()
    {
        if (!Enum.IsDefined(Theme))
            Theme = AppThemePreference.Dark;

        if (!Enum.IsDefined(Language))
            Language = LanguagePreference.Auto;

        if (!Enum.IsDefined(StageBackgroundMode))
            StageBackgroundMode = StageBackgroundMode.ChromaGreen;

        NoiseGateThresholdDb = Math.Clamp(NoiseGateThresholdDb, -90.0, 0.0);
        PhonemeHoldTimeMs = Math.Clamp(PhonemeHoldTimeMs, 10, 500);
        SilenceReleaseTimeMs = Math.Clamp(SilenceReleaseTimeMs, 10, 1000);
        HysteresisMargin = Math.Clamp(HysteresisMargin, 0.0, 0.5);

        MainWindowWidth = Math.Clamp(MainWindowWidth, 720, 3840);
        MainWindowHeight = Math.Clamp(MainWindowHeight, 520, 2160);
        StageWindowWidth = Math.Clamp(StageWindowWidth, 240, 3840);
        StageWindowHeight = Math.Clamp(StageWindowHeight, 240, 2160);
        StageAvatarScale = Math.Clamp(StageAvatarScale, 0.01, 20.0);
        StageAvatarOffsetX = Math.Clamp(StageAvatarOffsetX, -5000.0, 5000.0);
        StageAvatarOffsetY = Math.Clamp(StageAvatarOffsetY, -5000.0, 5000.0);

        if (string.IsNullOrWhiteSpace(StageCustomBackgroundHex) || !HexColorRegex().IsMatch(StageCustomBackgroundHex))
        {
            StageCustomBackgroundHex = "#00FF00";
        }
        else
        {
            StageCustomBackgroundHex = StageCustomBackgroundHex.Trim().ToUpperInvariant();
        }

        if (NodeColorPalette is null || NodeColorPalette.Count == 0)
        {
            NodeColorPalette = CreateDefaultNodeColorPalette();
        }
        else
        {
            NodeColorPalette = NodeColorPalette
                .Where(c => !string.IsNullOrWhiteSpace(c) && HexColorRegex().IsMatch(c.Trim()))
                .Select(c => c.Trim().ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (NodeColorPalette.Count == 0)
                NodeColorPalette = CreateDefaultNodeColorPalette();
        }
    }

    public static bool IsValidHexColor(string? hex) =>
        !string.IsNullOrWhiteSpace(hex) && HexColorRegex().IsMatch(hex.Trim());

    public AppSettings Clone() => new()
    {
        Theme = Theme,
        Language = Language,
        AudioDeviceId = AudioDeviceId,
        NoiseGateThresholdDb = NoiseGateThresholdDb,
        PhonemeHoldTimeMs = PhonemeHoldTimeMs,
        SilenceReleaseTimeMs = SilenceReleaseTimeMs,
        HysteresisMargin = HysteresisMargin,
        LastAvatarPath = LastAvatarPath,
        LastVoiceProfilePath = LastVoiceProfilePath,
        StageBackgroundMode = StageBackgroundMode,
        StageCustomBackgroundHex = StageCustomBackgroundHex,
        StageAlwaysOnTop = StageAlwaysOnTop,
        StageBorderless = StageBorderless,
        StageFlipHorizontal = StageFlipHorizontal,
        StageAvatarScale = StageAvatarScale,
        StageAvatarOffsetX = StageAvatarOffsetX,
        StageAvatarOffsetY = StageAvatarOffsetY,
        MainWindowWidth = MainWindowWidth,
        MainWindowHeight = MainWindowHeight,
        StageWindowWidth = StageWindowWidth,
        StageWindowHeight = StageWindowHeight,
        NodeColorPalette = new List<string>(NodeColorPalette)
    };

    [GeneratedRegex("^#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$")]
    private static partial Regex HexColorRegex();
}
