using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Theme;

/// <summary>
/// Official Kroma Lab (kromalab.gt) design system color tokens.
/// </summary>
public static class KromaPalette
{
    // Primary Brand Palette
    public const string SpaceIndigo = "#21295C";
    public const string RegalNavy = "#1B3B6F";
    public const string BalticBlue = "#065A82";
    public const string Cerulean = "#1C7293";
    public const string PowderBlue = "#9EB3C2";

    // Semantic Status Colors
    public const string Success = "#10B981";
    public const string Warning = "#F59E0B";
    public const string Danger = "#EF4444";

    // Dark Theme (Default - Cyber-Industrial)
    public const string DarkBgPage = "#0D1224";
    public const string DarkBgSurface = "#161F3D";
    public const string DarkBgSurfaceElevated = "#1B294E";
    public const string DarkCanvasBg = "#090E1C";
    public const string DarkTextPrimary = "#FFFFFF";
    public const string DarkTextSecondary = "#9EB3C2";
    public const string DarkTextMuted = "#6B7C96";

    // Light Theme (Clean Corporate)
    public const string LightBgPage = "#F4F7FB";
    public const string LightBgSurface = "#FFFFFF";
    public const string LightBgSurfaceElevated = "#EEF3F8";
    public const string LightCanvasBg = "#E2E8F0";
    public const string LightTextPrimary = "#21295C";
    public const string LightTextSecondary = "#1B3B6F";
    public const string LightTextMuted = "#64748B";

    // OBS Stage Chroma Presets
    public const string ChromaGreen = "#00FF00";
    public const string ChromaMagenta = "#FF00FF";
    public const string ChromaBlue = "#0000FF";

    public static string? ResolveStageBackgroundHex(StageBackgroundMode mode, string? customHex) => mode switch
    {
        StageBackgroundMode.Transparent => null,
        StageBackgroundMode.ChromaGreen => ChromaGreen,
        StageBackgroundMode.ChromaMagenta => ChromaMagenta,
        StageBackgroundMode.ChromaBlue => ChromaBlue,
        StageBackgroundMode.Custom => string.IsNullOrWhiteSpace(customHex) ? ChromaGreen : customHex.Trim().ToUpperInvariant(),
        _ => ChromaGreen
    };
}
