using FluentAssertions;
using SkiaSharp;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Media.Decoders;
using TalkativeToon.Platform.Hotkeys;

namespace TalkativeToon.Tests.Integration;

public sealed class HotkeysAndPackageIntegrationTests : IDisposable
{
    private sealed class FakeHotkeyService : IGlobalHotkeyService
    {
        public bool IsSupportedOnCurrentPlatform => true;
        public event EventHandler<HotkeyEventArgs>? HotkeyPressed;
        public event EventHandler<HotkeyEventArgs>? HotkeyReleased;
        public Dictionary<string, (string Gesture, HotkeyTriggerMode Mode)> Registered { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool RegisterPoseHotkey(string poseId, string gesture, HotkeyTriggerMode mode)
        {
            Registered[poseId] = (gesture, mode);
            return true;
        }

        public void UnregisterAll() => Registered.Clear();
        public void SimulatePress(string poseId) =>
            HotkeyPressed?.Invoke(this, new HotkeyEventArgs(poseId, Registered[poseId].Mode, Registered[poseId].Gesture));
        public void SimulateRelease(string poseId) =>
            HotkeyReleased?.Invoke(this, new HotkeyEventArgs(poseId, Registered[poseId].Mode, Registered[poseId].Gesture));
        public void Dispose() => UnregisterAll();
    }

    private readonly string _tempDir;

    public HotkeysAndPackageIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonPkgInt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    private string SavePng(string name, SKColor color)
    {
        var path = Path.Combine(_tempDir, name);
        using var bmp = new SKBitmap(32, 32, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bmp))
            canvas.Clear(color);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.OpenWrite(path);
        data.SaveTo(fs);
        return path;
    }

    [Fact]
    public void ExportAndImportTtoonPackage_AndGlobalHotkeys_ShouldWorkEndToEnd()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var avatarsDir = Path.Combine(_tempDir, "avatars");
        var ttoonPath = Path.Combine(_tempDir, "lesly_avatar.ttoon");

        var bodyPng = SavePng("body.png", SKColors.Navy);
        var blinkPng = SavePng("body_blink.png", SKColors.DarkSlateBlue);
        var baseMouthPng = SavePng("mouth_ae.png", SKColors.Crimson);
        var overrideMouthPng = SavePng("mouth_angry_ae.png", SKColors.DarkRed);

        var hotkeys = new FakeHotkeyService();
        using var vm = new MainWindowViewModel(
            new JsonSettingsService(settingsPath),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(_ => { }),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(avatarsDir),
            mediaDecoder: new CompositeMediaDecoder(),
            globalHotkeyService: hotkeys,
            avatarPackageService: new ZipAvatarPackageService());

        // Configure Pose 1 with custom body, blink, bounce, and base mouth
        vm.AssignBodyFiles(new[] { bodyPng }).Should().BeTrue();
        vm.AssignBaseMouthFile("ae", baseMouthPng);
        vm.ActivePoseBounceEnabled = true;
        vm.ActivePoseBounceIntensity = 1.4;
        vm.ActivePoseBlinkEnabled = true;
        vm.AssignBlinkEyesClosedFile(blinkPng);

        // Create Pose 2 with Hold hotkey and mouth override
        vm.NewPoseName = "Sorprendida";
        vm.AddPoseCommand.Execute(null);
        var shockPoseId = vm.ActivePoseId;
        vm.AssignPoseMouthOverrideFile("ae", overrideMouthPng);
        vm.ActivePoseHotkeyGesture = "invalid+key+here";
        vm.ApplyPoseHotkeyCommand.Execute(null); // invalid rejected gracefully
        vm.ActivePoseHotkeyGesture = "ctrl+alt+2";
        vm.ActivePoseHotkeyModeIndex = (int)HotkeyTriggerMode.Hold;
        vm.ApplyPoseHotkeyCommand.Execute(null);
        vm.ActivePoseHotkeyGesture.Should().Be("Ctrl+Alt+2");

        // Switch back to normal pose and test global Hold hotkey!
        vm.SelectPoseCommand.Execute("normal");
        vm.ActivePoseId.Should().Be("normal");

        hotkeys.SimulatePress(shockPoseId);
        vm.ActivePoseId.Should().Be(shockPoseId);

        hotkeys.SimulateRelease(shockPoseId);
        vm.ActivePoseId.Should().Be("normal");

        // Exercise Bounce & Blink animation tick
        vm.IsAboveNoiseGate = true;
        vm.AdvanceBodyAnimation(40);
        vm.BounceOffsetY.Should().BeLessThan(0.0);

        // Export portable .ttoon package
        vm.ExportAvatarPackage(ttoonPath).Should().BeTrue();
        File.Exists(ttoonPath).Should().BeTrue();

        // Import into a brand-new ViewModel in a separate directory
        var importAvatarsDir = Path.Combine(_tempDir, "imported_avatars");
        using var vm2 = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "settings2.json")),
            new LocalizationService(LanguagePreference.English),
            new ThemeService(_ => { }),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(importAvatarsDir),
            mediaDecoder: new CompositeMediaDecoder(),
            globalHotkeyService: new FakeHotkeyService(),
            avatarPackageService: new ZipAvatarPackageService());

        vm2.ImportAvatarPackage(ttoonPath).Should().BeTrue();
        vm2.Poses.Should().HaveCount(2);
        vm2.AvatarProfile.DefaultMouthPaths["ae"].Should().NotBeNullOrWhiteSpace();
        File.Exists(vm2.AvatarProfile.DefaultMouthPaths["ae"]).Should().BeTrue();

        var importedShock = vm2.AvatarProfile.Poses.First(p => p.Name == "Sorprendida");
        importedShock.HotkeyGesture.Should().Be("Ctrl+Alt+2");
        importedShock.HotkeyMode.Should().Be(HotkeyTriggerMode.Hold);
        File.Exists(importedShock.MouthOverrides["ae"]).Should().BeTrue();

        // Missing package fails safely
        vm2.ImportAvatarPackage(Path.Combine(_tempDir, "nonexistent.ttoon")).Should().BeFalse();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
