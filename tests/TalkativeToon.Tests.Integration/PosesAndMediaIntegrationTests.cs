using Avalonia.Headless.XUnit;
using FluentAssertions;
using SkiaSharp;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.App.Views;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Media.Decoders;

namespace TalkativeToon.Tests.Integration;

public sealed class PosesAndMediaIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public PosesAndMediaIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonPosesInt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    private string SaveTestPng(string name, SKColor color)
    {
        var path = Path.Combine(_tempDir, name);
        using var bmp = new SKBitmap(48, 48, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(color);
        }

        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.OpenWrite(path);
        data.SaveTo(fs);
        return path;
    }

    [AvaloniaFact]
    public void Poses_IndependentBodyLoop_MouthInheritance_AndTransformPersistence_ShouldWorkEndToEnd()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var avatarsDir = Path.Combine(_tempDir, "avatars");

        var bodyF1 = SaveTestPng("body_01.png", SKColors.DarkBlue);
        var bodyF2 = SaveTestPng("body_02.png", SKColors.Teal);
        var bodyF3 = SaveTestPng("body_03.png", SKColors.Indigo);
        var baseMouthAe = SaveTestPng("mouth_base_ae.png", SKColors.Crimson);
        var poseMouthAe = SaveTestPng("mouth_angry_ae.png", SKColors.OrangeRed);

        var settingsService = new JsonSettingsService(settingsPath);
        var avatarService = new JsonAvatarProfileService(avatarsDir);
        var loc = new LocalizationService(LanguagePreference.Spanish);
        var theme = new ThemeService();

        using var vm = new MainWindowViewModel(
            settingsService,
            loc,
            theme,
            avatarProfileService: avatarService,
            mediaDecoder: new SkiaMediaDecoder());

        var window = new MainWindow { DataContext = vm };
        window.Show();

        // 1. Assign PNG Sequence body to default pose
        vm.AssignBodyFiles(new[] { bodyF1, bodyF2, bodyF3 }).Should().BeTrue();
        vm.HasCustomBody.Should().BeTrue();
        vm.IsBodyAnimated.Should().BeTrue();
        vm.IsPngSequencePose.Should().BeTrue();
        vm.ActivePoseFps = 20.0; // 50ms per frame

        var frame0 = vm.CurrentBodyBitmap;
        vm.AdvanceBodyAnimation(55);
        var frame1 = vm.CurrentBodyBitmap;
        frame1.Should().NotBeSameAs(frame0);

        // 2. Assign Base mouth for "ae" and verify changing phoneme DOES NOT reset body loop!
        vm.AssignBaseMouthFile("ae", baseMouthAe);
        vm.SelectPreviewPhonemeCommand.Execute("AE");
        vm.HasCustomMouth.Should().BeTrue();
        vm.CurrentBodyBitmap.Should().BeSameAs(frame1); // Body loop stayed untouched on frame 1!

        // 3. Create new Pose "Enojada", verify it inherits Base mouth "ae"
        vm.NewPoseName = "Enojada";
        vm.AddPoseCommand.Execute(null);
        vm.Poses.Should().HaveCount(2);
        vm.ActivePoseName.Should().Be("Enojada");
        vm.HasCustomBody.Should().BeFalse(); // Falls back to built-in avatar
        vm.HasCustomMouth.Should().BeTrue(); // Inherited Base AE mouth!

        var aeSlot = vm.MouthSlots.First(s => s.PhonemeId == "ae");
        aeSlot.HasBase.Should().BeTrue();
        aeSlot.HasOverride.Should().BeFalse();
        aeSlot.SourceBadge.Should().Be(loc["Poses.SourceBase"]);

        // 4. Override AE mouth specifically for "Enojada", then clear override to inherit again
        vm.AssignPoseMouthOverrideFile("ae", poseMouthAe);
        aeSlot.HasOverride.Should().BeTrue();
        aeSlot.SourceBadge.Should().Be(loc["Poses.SourceOverride"]);

        vm.ClearPoseMouthOverrideCommand.Execute("ae");
        aeSlot.HasOverride.Should().BeFalse();
        aeSlot.SourceBadge.Should().Be(loc["Poses.SourceBase"]);

        // 5. Transform mouth visually via Nudge & sliders, then verify persistence across reload
        vm.NudgeMouthPosition(15, -10);
        vm.MouthScaleX = 1.25;
        vm.MouthScaleY = 1.15;
        vm.MouthRotationDegrees = 8;

        // Duplicate & delete pose
        vm.DuplicateSelectedPoseCommand.Execute(null);
        vm.Poses.Should().HaveCount(3);
        vm.DeleteSelectedPoseCommand.Execute(null);
        vm.Poses.Should().HaveCount(2);

        // Reset transform & clear body on first pose
        vm.SelectPoseCommand.Execute("normal");
        vm.ResetMouthTransformCommand.Execute(null);
        vm.MouthOffsetX.Should().Be(0);
        vm.MouthOffsetY.Should().Be(52);
        vm.ClearBodyMediaCommand.Execute(null);
        vm.HasCustomBody.Should().BeFalse();

        window.Close();

        // Reload persisted AvatarProfile from disk
        var reloaded = new JsonAvatarProfileService(avatarsDir).LoadOrCreateDefault();
        reloaded.Poses.Should().HaveCount(2);
        reloaded.DefaultMouthPaths["ae"].Should().Be(baseMouthAe);
        var enojada = reloaded.Poses.First(p => p.Name == "Enojada");
        enojada.MouthTransform.OffsetX.Should().Be(15);
        enojada.MouthTransform.OffsetY.Should().Be(42);
        enojada.MouthTransform.ScaleX.Should().Be(1.25);
        enojada.MouthTransform.RotationDegrees.Should().Be(8);
    }

    [Fact]
    public void AvatarProfileService_WhenFileIsCorrupted_ShouldRecoverDefaultProfile()
    {
        var dir = Path.Combine(_tempDir, "corrupt-avatars");
        var service = new JsonAvatarProfileService(dir);
        var path = service.GetProfileFilePath("default");

        Directory.CreateDirectory(dir);
        File.WriteAllText(path, "{ broken json");

        var recovered = service.LoadOrCreateDefault(path);
        recovered.Poses.Should().HaveCount(1);
        recovered.Poses[0].Name.Should().Be("Normal");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
