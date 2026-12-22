using System.ComponentModel;
using System.Globalization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Localization;

public sealed class LocalizationService : ILocalizationService
{
    public LanguagePreference Preference { get; private set; } = LanguagePreference.Auto;
    public string EffectiveLanguageCode { get; private set; } = TranslationCatalog.EnglishCode;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    public LocalizationService(LanguagePreference initialPreference = LanguagePreference.Auto, CultureInfo? systemCulture = null)
    {
        ApplyPreference(initialPreference, systemCulture);
    }

    public string this[string key] => GetString(key);

    public string GetString(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var active = TranslationCatalog.GetDictionary(EffectiveLanguageCode);
        if (active.TryGetValue(key, out var value))
            return value;

        var fallback = TranslationCatalog.GetDictionary(TranslationCatalog.EnglishCode);
        return fallback.TryGetValue(key, out var fallbackValue) ? fallbackValue : key;
    }

    public void ApplyPreference(LanguagePreference preference, CultureInfo? systemCulture = null)
    {
        var resolved = ResolveEffectiveLanguage(preference, systemCulture);
        var changed = Preference != preference || !string.Equals(EffectiveLanguageCode, resolved, StringComparison.OrdinalIgnoreCase);

        Preference = preference;
        EffectiveLanguageCode = resolved;

        if (changed)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Preference)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EffectiveLanguageCode)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public static string ResolveEffectiveLanguage(LanguagePreference preference, CultureInfo? systemCulture = null) =>
        preference switch
        {
            LanguagePreference.Spanish => TranslationCatalog.SpanishCode,
            LanguagePreference.English => TranslationCatalog.EnglishCode,
            _ => string.Equals(
                (systemCulture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName,
                TranslationCatalog.SpanishCode,
                StringComparison.OrdinalIgnoreCase)
                ? TranslationCatalog.SpanishCode
                : TranslationCatalog.EnglishCode
        };
}
