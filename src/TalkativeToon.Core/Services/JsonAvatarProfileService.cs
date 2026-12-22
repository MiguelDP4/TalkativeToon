using System.Text.Json;
using System.Text.Json.Serialization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public sealed class JsonAvatarProfileService : IAvatarProfileService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public string AvatarsDirectory { get; }

    public JsonAvatarProfileService(string? customDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(customDirectory))
        {
            AvatarsDirectory = customDirectory;
        }
        else
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData))
            {
                appData = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            AvatarsDirectory = Path.Combine(appData, "TalkativeToon", "avatars");
        }
    }

    public string GetProfileFilePath(string avatarId)
    {
        var safeId = string.IsNullOrWhiteSpace(avatarId) ? "default" : avatarId.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            safeId = safeId.Replace(invalid, '_');
        }

        return Path.Combine(AvatarsDirectory, $"{safeId}.avatar.json");
    }

    public AvatarProfile LoadOrCreateDefault(string? profilePath = null)
    {
        var path = string.IsNullOrWhiteSpace(profilePath)
            ? GetProfileFilePath("default")
            : profilePath;

        if (!File.Exists(path))
        {
            var created = AvatarProfile.CreateDefault();
            Save(created, path);
            return created;
        }

        try
        {
            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<AvatarProfile>(json, SerializerOptions);
            if (loaded is not null && loaded.Poses.Count > 0)
            {
                return AvatarProfileMigrator.MigrateToCurrent(loaded);
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Fall through to safe default avatar
        }

        var fallback = AvatarProfile.CreateDefault();
        Save(fallback, path);
        return fallback;
    }

    public void Save(AvatarProfile profile, string? customPath = null)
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
