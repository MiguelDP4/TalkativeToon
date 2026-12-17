using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.App.Views;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Services;

namespace TalkativeToon.App;

public sealed class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsService = new JsonSettingsService();
            var localizationService = new LocalizationService();
            var themeService = new ThemeService();

            var viewModel = new MainWindowViewModel(settingsService, localizationService, themeService);
            var settings = settingsService.Current;

            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel,
                Width = settings.MainWindowWidth,
                Height = settings.MainWindowHeight
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
