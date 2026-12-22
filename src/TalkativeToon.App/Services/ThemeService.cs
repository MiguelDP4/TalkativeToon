using Avalonia;
using Avalonia.Styling;
using TalkativeToon.Core.Models;

namespace TalkativeToon.App.Services;

public interface IThemeService
{
    AppThemePreference CurrentPreference { get; }
    ThemeVariant ResolveVariant(AppThemePreference preference);
    void ApplyTheme(AppThemePreference preference);
}

public sealed class ThemeService : IThemeService
{
    private readonly Action<ThemeVariant>? _applyVariantAction;

    public AppThemePreference CurrentPreference { get; private set; } = AppThemePreference.Dark;

    public ThemeService(Action<ThemeVariant>? applyVariantAction = null)
    {
        _applyVariantAction = applyVariantAction;
    }

    public ThemeVariant ResolveVariant(AppThemePreference preference) => preference switch
    {
        AppThemePreference.Light => ThemeVariant.Light,
        AppThemePreference.System => ThemeVariant.Default,
        _ => ThemeVariant.Dark
    };

    public void ApplyTheme(AppThemePreference preference)
    {
        CurrentPreference = preference;
        var variant = ResolveVariant(preference);

        if (_applyVariantAction is not null)
        {
            _applyVariantAction(variant);
            return;
        }

        if (Application.Current is not null)
        {
            Application.Current.RequestedThemeVariant = variant;
        }
    }
}
