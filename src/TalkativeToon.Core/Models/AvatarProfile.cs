namespace TalkativeToon.Core.Models;

public sealed class PhonemeDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsSilence { get; set; }
}

public sealed class MouthTransform
{
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    public double ScaleX { get; set; } = 1.0;
    public double ScaleY { get; set; } = 1.0;
    public double RotationDegrees { get; set; }
}

public sealed class PoseDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public BodyMediaType BodyMediaType { get; set; } = BodyMediaType.StaticPng;
    public List<string> BodySourcePaths { get; set; } = new();
    public double Fps { get; set; } = 24.0;
    public MouthTransform MouthTransform { get; set; } = new();
    public Dictionary<string, string> MouthOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool BounceEnabled { get; set; }
    public double BounceIntensity { get; set; } = 1.0;
    public bool BlinkEnabled { get; set; }
    public string? BlinkEyesClosedPath { get; set; }
    public string? HotkeyGesture { get; set; }
    public HotkeyTriggerMode HotkeyMode { get; set; } = HotkeyTriggerMode.Toggle;
    public bool VideoChromaKeyEnabled { get; set; }
    public string VideoChromaKeyHex { get; set; } = "#00FF00";
}

public sealed class AvatarProfile
{
    public int SchemaVersion { get; set; } = 1;
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Default Avatar";
    public string? DefaultPoseId { get; set; }
    public List<PhonemeDefinition> Phonemes { get; set; } = new();
    public Dictionary<string, string> DefaultMouthPaths { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<PoseDefinition> Poses { get; set; } = new();
    public List<DanglingAccessory> DanglingAccessories { get; set; } = new();
    public List<AvatarNode> Nodes { get; set; } = new();

    public static AvatarProfile CreateDefault() => new()
    {
        SchemaVersion = Services.AvatarProfileMigrator.CurrentSchemaVersion,
        Id = "default",
        Name = "Default Avatar",
        DefaultPoseId = "normal",
        Phonemes = new List<PhonemeDefinition>
        {
            new() { Id = "bmp", Name = "BMP", IsSilence = true },
            new() { Id = "ae", Name = "AE" },
            new() { Id = "cdgknstxyz", Name = "CDGKNSTXYZ" },
            new() { Id = "r", Name = "R" },
            new() { Id = "th", Name = "TH" },
            new() { Id = "o", Name = "O" },
            new() { Id = "qw", Name = "QW" },
            new() { Id = "l", Name = "L" },
            new() { Id = "fv", Name = "FV" }
        },
        Poses = new List<PoseDefinition>
        {
            new()
            {
                Id = "normal",
                Name = "Normal",
                BodyMediaType = BodyMediaType.StaticPng,
                Fps = 24.0,
                MouthTransform = new MouthTransform { OffsetX = 0, OffsetY = 52, ScaleX = 1.0, ScaleY = 1.0, RotationDegrees = 0 }
            }
        }
    };

    /// <summary>
    /// Resolves the mouth sprite path for a given pose and phoneme,
    /// falling back from pose-specific override to the avatar's default mouth set.
    /// </summary>
    public string? ResolveMouthPath(string poseId, string phonemeId)
    {
        if (string.IsNullOrWhiteSpace(phonemeId))
            return null;

        var pose = Poses.FirstOrDefault(p => string.Equals(p.Id, poseId, StringComparison.OrdinalIgnoreCase));
        if (pose is not null &&
            pose.MouthOverrides.TryGetValue(phonemeId, out var overridePath) &&
            !string.IsNullOrWhiteSpace(overridePath))
        {
            return overridePath;
        }

        if (DefaultMouthPaths.TryGetValue(phonemeId, out var defaultPath) &&
            !string.IsNullOrWhiteSpace(defaultPath))
        {
            return defaultPath;
        }

        return null;
    }
}
