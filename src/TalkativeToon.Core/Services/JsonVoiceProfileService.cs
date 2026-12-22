using System.Text.Json;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public sealed class JsonVoiceProfileService : IVoiceProfileService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string ProfilesDirectory { get; }

    public JsonVoiceProfileService(string? customDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(customDirectory))
        {
            ProfilesDirectory = customDirectory;
        }
        else
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData))
            {
                appData = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            ProfilesDirectory = Path.Combine(appData, "TalkativeToon", "voice-profiles");
        }
    }

    public string GetProfileFilePath(string profileId)
    {
        var safeId = string.IsNullOrWhiteSpace(profileId) ? "default" : profileId.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            safeId = safeId.Replace(invalid, '_');
        }

        return Path.Combine(ProfilesDirectory, $"{safeId}.voice.json");
    }

    public VoiceProfile LoadOrCreateDefault(string? profilePath = null)
    {
        var path = string.IsNullOrWhiteSpace(profilePath)
            ? GetProfileFilePath("default")
            : profilePath;

        if (!File.Exists(path))
        {
            var created = VoiceProfile.CreateDefault();
            Save(created, path);
            return created;
        }

        try
        {
            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<VoiceProfile>(json, SerializerOptions);
            if (loaded is not null && loaded.Phonemes.Count > 0)
            {
                // Auto-upgrade legacy uncalibrated v1 default profile to the 9-viseme default set
                bool isLegacyUncalibrated =
                    loaded.SchemaVersion < VoiceProfile.CurrentSchemaVersion &&
                    string.Equals(loaded.Id, "default", StringComparison.OrdinalIgnoreCase) &&
                    loaded.Phonemes.All(p => p.IsSilence || !p.IsCalibrated);

                if (!isLegacyUncalibrated)
                {
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Fall through to safe default profile
        }

        var fallback = VoiceProfile.CreateDefault();
        Save(fallback, path);
        return fallback;
    }

    public void Save(VoiceProfile profile, string? customPath = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var path = string.IsNullOrWhiteSpace(customPath)
            ? GetProfileFilePath(profile.Id)
            : customPath;

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(profile, SerializerOptions);
        var tempPath = path + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, path, overwrite: true);
    }
}
