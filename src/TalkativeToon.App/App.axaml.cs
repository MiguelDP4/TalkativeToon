using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.App.Views;
using TalkativeToon.Audio.Capture;
using TalkativeToon.Audio.Pipeline;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Services;
using TalkativeToon.Media.Decoders;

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
            var voiceProfileService = new JsonVoiceProfileService();
            var avatarProfileService = new JsonAvatarProfileService();
            var mediaDecoder = new SkiaMediaDecoder();
            var captureService = new MiniAudioCaptureService(sampleRate: 16000);
            var audioEngine = new PhonemeAudioEngine(captureService);

            var viewModel = new MainWindowViewModel(
                settingsService,
                localizationService,
                themeService,
                audioEngine,
                voiceProfileService,
                avatarProfileService: avatarProfileService,
                mediaDecoder: mediaDecoder);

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
