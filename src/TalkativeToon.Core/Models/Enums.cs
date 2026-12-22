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

public enum DanglingPhysicsMode
{
    Solid = 0,
    Cloth = 1
}

public enum DanglingLayerOrder
{
    BehindBody = 0,
    InFrontOfBody = 1
}

public enum DanglingPreset
{
    EarringJewelry = 0,
    LongHair = 1,
    ClothScarf = 2,
    RigidAccessory = 3
}

public enum AvatarNodeType
{
    Group = 0,
    Static = 1,
    SolidPendulum = 2,
    Cloth = 3,
    Floating = 4,
    BaseBody = 5,
    Mouth = 6
}

public enum NodePreset
{
    StaticBadge = 0,
    EarringJewelry = 1,
    LongHair = 2,
    ClothScarf = 3,
    FloatingProp = 4
}
