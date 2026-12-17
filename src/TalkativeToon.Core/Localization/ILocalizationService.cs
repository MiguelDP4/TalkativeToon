using System.ComponentModel;
using System.Globalization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Localization;

public interface ILocalizationService : INotifyPropertyChanged
{
    LanguagePreference Preference { get; }
    string EffectiveLanguageCode { get; }
    event EventHandler? LanguageChanged;

    string this[string key] { get; }
    string GetString(string key);
    void ApplyPreference(LanguagePreference preference, CultureInfo? systemCulture = null);
}
