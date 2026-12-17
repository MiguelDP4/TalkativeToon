using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

public interface ISettingsService
{
    string SettingsFilePath { get; }
    AppSettings Current { get; }
    event EventHandler<AppSettings>? SettingsChanged;

    AppSettings Load();
    void Save(AppSettings settings);
    void Update(Action<AppSettings> mutator);
    void ResetToDefaults();
}
