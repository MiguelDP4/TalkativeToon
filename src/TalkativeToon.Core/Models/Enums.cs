namespace TalkativeToon.Core.Models;

public enum AppThemePreference
{
    Dark = 0,
    Light = 1,
    System = 2
}

public enum LanguagePreference
{
    Auto = 0,
    Spanish = 1,
    English = 2
}

public enum StageBackgroundMode
{
    Transparent = 0,
    ChromaGreen = 1,
    ChromaMagenta = 2,
    ChromaBlue = 3,
    Custom = 4
}

public enum BodyMediaType
{
    StaticPng = 0,
    AnimatedWebP = 1,
    Apng = 2,
    PngSequence = 3,
    Gif = 4,
    WebmVideo = 5,
    Mp4Video = 6
}

public enum HotkeyTriggerMode
{
    Toggle = 0,
    Hold = 1
}
