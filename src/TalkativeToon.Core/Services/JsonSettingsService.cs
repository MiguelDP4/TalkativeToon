using System.Text.Json;
using System.Text.Json.Serialization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public sealed class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _sync = new();

    public string SettingsFilePath { get; }
    public AppSettings Current { get; private set; }
    public event EventHandler<AppSettings>? SettingsChanged;

    public JsonSettingsService(string? customSettingsFilePath = null)
    {
        SettingsFilePath = string.IsNullOrWhiteSpace(customSettingsFilePath)
            ? GetDefaultSettingsPath()
            : customSettingsFilePath;

        Current = new AppSettings();
    }

    public static string GetDefaultSettingsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            appData = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        return Path.Combine(appData, "TalkativeToon", "settings.json");
    }

    public AppSettings Load()
    {
        lock (_sync)
        {
            if (!File.Exists(SettingsFilePath))
            {
                Current = new AppSettings();
                Current.Normalize();
                return Current.Clone();
            }

            try
            {
                var json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
                Current = loaded ?? new AppSettings();
                Current.Normalize();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Current = new AppSettings();
                Current.Normalize();
            }

            return Current.Clone();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        AppSettings snapshot;
        lock (_sync)
        {
            snapshot = settings.Clone();
            snapshot.Normalize();

            var directory = Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(snapshot, SerializerOptions);
            var tempPath = SettingsFilePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, SettingsFilePath, overwrite: true);

            Current = snapshot;
        }

        SettingsChanged?.Invoke(this, snapshot.Clone());
    }

    public void Update(Action<AppSettings> mutator)
    {
        ArgumentNullException.ThrowIfNull(mutator);

        AppSettings updated;
        lock (_sync)
        {
            updated = Current.Clone();
            mutator(updated);
        }

        Save(updated);
    }

    public void ResetToDefaults()
    {
        Save(new AppSettings());
    }
}
