using FluentAssertions;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.Audio.Capture;
using TalkativeToon.Audio.Models;
using TalkativeToon.Audio.Pipeline;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;

namespace TalkativeToon.Tests.Integration;

public sealed class AudioPipelineIntegrationTests : IDisposable
{
    private sealed class FakeAudioCaptureService : IAudioCaptureService
    {
        public int SampleRate => 16000;
        public bool IsCapturing { get; private set; }
        public string? ActiveDeviceId { get; private set; }
        public event EventHandler<float[]>? AudioSamplesReceived;

        private readonly List<AudioInputDevice> _devices = new()
        {
            new AudioInputDevice("mic-default", "Studio USB Mic", true),
            new AudioInputDevice("mic-headset", "Headset Mic", false)
        };

        public IReadOnlyList<AudioInputDevice> GetInputDevices() => _devices;

        public void Start(string? deviceId = null)
        {
            ActiveDeviceId = deviceId ?? _devices[0].Id;
            IsCapturing = true;
        }

        public void Stop() => IsCapturing = false;

        public void PushSamples(float[] samples) => AudioSamplesReceived?.Invoke(this, samples);

        public void Dispose() => Stop();
    }

    private readonly string _tempDir;

    public AudioPipelineIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonAudio_" + Guid.NewGuid().ToString("N"));
    }

    private static float[] GenerateSignal(double f1, double f2, int totalSamples, float amp = 0.6f)
    {
        var buf = new float[totalSamples];
        for (int i = 0; i < totalSamples; i++)
        {
            double t = i / 16000.0;
            buf[i] = (float)(amp * (0.6 * Math.Sin(2 * Math.PI * f1 * t) + 0.4 * Math.Sin(2 * Math.PI * f2 * t)));
        }

        return buf;
    }

    [Fact]
    public async Task EndToEnd_CalibratePersistAndDetectPhonemes_ThroughMainWindowViewModel()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var profilesDir = Path.Combine(_tempDir, "voice-profiles");

        var settingsService = new JsonSettingsService(settingsPath);
        var voiceProfileService = new JsonVoiceProfileService(profilesDir);
        var capture = new FakeAudioCaptureService();
        using var engine = new PhonemeAudioEngine(capture);
        var loc = new LocalizationService(LanguagePreference.Spanish);
        var theme = new ThemeService(_ => { });

        using var vm = new MainWindowViewModel(
            settingsService,
            loc,
            theme,
            engine,
            voiceProfileService,
            uiDispatcher: action => action(),
            calibrationDurationMs: 40);

        // 1. Devices discovered & microphone toggled
        vm.AvailableMicrophones.Should().HaveCount(2);
        vm.SelectedMicrophone!.Id.Should().Be("mic-default");

        vm.ToggleMicrophoneCommand.Execute(null);
        vm.IsMicRunning.Should().BeTrue();
        vm.MicStatusLabel.Should().Be(loc["Audio.MicRunning"]);

        // Switch microphone while running
        vm.SelectedMicrophone = vm.AvailableMicrophones[1];
        capture.ActiveDeviceId.Should().Be("mic-headset");

        // 2. Add & remove custom phoneme
        vm.NewPhonemeName = "SH";
        vm.AddPhonemeCommand.Execute(null);
        vm.PhonemeItems.Should().Contain(p => p.PhonemeName == "SH");
        vm.RemovePhonemeCommand.Execute("sh");
        vm.PhonemeItems.Should().NotContain(p => p.PhonemeId == "sh");

        // 3. Calibrate "AE" while streaming synthetic AE tone
        var calTaskA = vm.CalibratePhonemeCommand.ExecuteAsync("ae");
        await Task.Delay(10);
        capture.PushSamples(GenerateSignal(730, 1180, 2048));
        await calTaskA;

        vm.PhonemeItems.First(p => p.PhonemeId == "ae").IsCalibrated.Should().BeTrue();

        // 4. Calibrate "FV" while streaming synthetic high-freq tone
        var calTaskFv = vm.CalibratePhonemeCommand.ExecuteAsync("fv");
        await Task.Delay(10);
        capture.PushSamples(GenerateSignal(4600, 6100, 2048));
        await calTaskFv;

        vm.PhonemeItems.First(p => p.PhonemeId == "fv").IsCalibrated.Should().BeTrue();

        // 5. Verify VoiceProfile persisted to disk and reloads with centroids
        var reloadedProfile = new JsonVoiceProfileService(profilesDir).LoadOrCreateDefault();
        reloadedProfile.Phonemes.Should().HaveCount(9);
        reloadedProfile.Phonemes.First(p => p.PhonemeId == "ae").IsCalibrated.Should().BeTrue();
        reloadedProfile.Phonemes.First(p => p.PhonemeId == "fv").IsCalibrated.Should().BeTrue();

        // 6. Live detection updates ViewModel & Stage mouth viseme
        capture.PushSamples(GenerateSignal(730, 1180, 2048));
        vm.IsAboveNoiseGate.Should().BeTrue();
        vm.CurrentVolumePercent.Should().BeGreaterThan(20.0);
        vm.ActivePreviewPhoneme.Should().Be("AE");

        // Stream silence long enough to exceed SilenceReleaseTimeMs (80ms -> ~1600 samples)
        capture.PushSamples(new float[4096]);
        vm.IsAboveNoiseGate.Should().BeFalse();
        vm.ActivePreviewPhoneme.Should().Be("BMP");

        // 7. Stop microphone
        vm.ToggleMicrophoneCommand.Execute(null);
        vm.IsMicRunning.Should().BeFalse();
        vm.CurrentVolumeDb.Should().Be(-90.0);
    }

    [Fact]
    public void VoiceProfileService_WhenFileIsCorrupted_ShouldRecoverDefaultProfile()
    {
        var profilesDir = Path.Combine(_tempDir, "corrupt-profiles");
        var service = new JsonVoiceProfileService(profilesDir);
        var path = service.GetProfileFilePath("default");

        Directory.CreateDirectory(profilesDir);
        File.WriteAllText(path, "{ broken json");

        var recovered = service.LoadOrCreateDefault(path);
        recovered.Phonemes.Should().NotBeEmpty();
        recovered.GetSilencePhoneme().IsSilence.Should().BeTrue();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
