using System.Globalization;
using FluentAssertions;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Tests.Unit;

public sealed class LocalizationServiceTests
{
    [Theory]
    [InlineData("es-GT", "es")]
    [InlineData("es-ES", "es")]
    [InlineData("es-MX", "es")]
    [InlineData("en-US", "en")]
    [InlineData("fr-FR", "en")]
    [InlineData("ja-JP", "en")]
    public void ResolveEffectiveLanguage_Auto_ShouldDetectSpanishOrFallbackToEnglish(string cultureName, string expectedCode)
    {
        var culture = new CultureInfo(cultureName);
        LocalizationService.ResolveEffectiveLanguage(LanguagePreference.Auto, culture)
            .Should().Be(expectedCode);
    }

    [Fact]
    public void ApplyPreference_ShouldOverrideSystemCultureAndNotifyListeners()
    {
        var service = new LocalizationService(LanguagePreference.Auto, new CultureInfo("en-US"));
        service.EffectiveLanguageCode.Should().Be("en");
        service["Nav.Settings"].Should().Be("Settings");

        var languageChangedCount = 0;
        var notifiedProps = new List<string?>();
        service.LanguageChanged += (_, _) => languageChangedCount++;
        service.PropertyChanged += (_, e) => notifiedProps.Add(e.PropertyName);

        service.ApplyPreference(LanguagePreference.Spanish);

        service.Preference.Should().Be(LanguagePreference.Spanish);
        service.EffectiveLanguageCode.Should().Be("es");
        service["Nav.Settings"].Should().Be("Configuración");
        languageChangedCount.Should().Be(1);
        notifiedProps.Should().Contain("Item[]");
    }

    [Fact]
    public void GetString_ShouldHandleMissingAndEmptyKeysSafely()
    {
        var service = new LocalizationService(LanguagePreference.Spanish);

        service.GetString("").Should().BeEmpty();
        service.GetString("   ").Should().BeEmpty();
        service.GetString("NonExistent.Key").Should().Be("NonExistent.Key");
    }

    [Fact]
    public void TranslationCatalog_SpanishAndEnglish_ShouldHaveExactKeyParity()
    {
        var esKeys = TranslationCatalog.GetDictionary(TranslationCatalog.SpanishCode).Keys;
        var enKeys = TranslationCatalog.GetDictionary(TranslationCatalog.EnglishCode).Keys;

        esKeys.Should().BeEquivalentTo(enKeys);
        TranslationCatalog.GetAllKeys().Should().BeEquivalentTo(enKeys);
    }
}
