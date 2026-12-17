namespace TalkativeToon.Core.Models;

public sealed class PhonemeSample
{
    public string PhonemeId { get; set; } = string.Empty;
    public string PhonemeName { get; set; } = string.Empty;
    public bool IsSilence { get; set; }
    public double[] MfccCentroid { get; set; } = Array.Empty<double>();
    public double AverageZcr { get; set; }
    public int FrameCount { get; set; }

    public bool IsCalibrated => IsSilence || (MfccCentroid.Length > 0 && FrameCount > 0);
}

public sealed class VoiceProfile
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public string Id { get; set; } = "default";
    public string Name { get; set; } = "Default Voice Profile";
    public int SampleRate { get; set; } = 16000;
    public int MfccCount { get; set; } = 13;
    public List<PhonemeSample> Phonemes { get; set; } = new();

    public static VoiceProfile CreateDefault(string? name = null) => new()
    {
        SchemaVersion = CurrentSchemaVersion,
        Id = "default",
        Name = string.IsNullOrWhiteSpace(name) ? "Default Voice" : name,
        SampleRate = 16000,
        MfccCount = 13,
        Phonemes = new List<PhonemeSample>
        {
            new() { PhonemeId = "bmp", PhonemeName = "BMP", IsSilence = true },
            new() { PhonemeId = "ae", PhonemeName = "AE" },
            new() { PhonemeId = "cdgknstxyz", PhonemeName = "CDGKNSTXYZ" },
            new() { PhonemeId = "r", PhonemeName = "R" },
            new() { PhonemeId = "th", PhonemeName = "TH" },
            new() { PhonemeId = "o", PhonemeName = "O" },
            new() { PhonemeId = "qw", PhonemeName = "QW" },
            new() { PhonemeId = "l", PhonemeName = "L" },
            new() { PhonemeId = "fv", PhonemeName = "FV" }
        }
    };

    public PhonemeSample GetSilencePhoneme() =>
        Phonemes.FirstOrDefault(p => p.IsSilence)
        ?? new PhonemeSample { PhonemeId = "bmp", PhonemeName = "BMP", IsSilence = true };
}
