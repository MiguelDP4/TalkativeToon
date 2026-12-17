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
    public string Id { get; set; } = "default";
    public string Name { get; set; } = "Default Voice Profile";
    public int SampleRate { get; set; } = 16000;
    public int MfccCount { get; set; } = 13;
    public List<PhonemeSample> Phonemes { get; set; } = new();

    public static VoiceProfile CreateDefault(string? name = null) => new()
    {
        Id = "default",
        Name = string.IsNullOrWhiteSpace(name) ? "Default Voice" : name,
        SampleRate = 16000,
        MfccCount = 13,
        Phonemes = new List<PhonemeSample>
        {
            new() { PhonemeId = "closed", PhonemeName = "Cerrada", IsSilence = true },
            new() { PhonemeId = "a", PhonemeName = "A" },
            new() { PhonemeId = "e", PhonemeName = "E" },
            new() { PhonemeId = "i", PhonemeName = "I" },
            new() { PhonemeId = "o", PhonemeName = "O" },
            new() { PhonemeId = "u", PhonemeName = "U" },
            new() { PhonemeId = "sf", PhonemeName = "S/F" }
        }
    };

    public PhonemeSample GetSilencePhoneme() =>
        Phonemes.FirstOrDefault(p => p.IsSilence)
        ?? new PhonemeSample { PhonemeId = "closed", PhonemeName = "Cerrada", IsSilence = true };
}
