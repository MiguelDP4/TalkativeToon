using FluentAssertions;
using SkiaSharp;
using TalkativeToon.App.Services;
using TalkativeToon.App.ViewModels;
using TalkativeToon.Core.Localization;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Media.Decoders;

namespace TalkativeToon.Tests.Integration;

public sealed class DanglingAndClearMouthIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public DanglingAndClearMouthIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonDanglingInt_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    private string SavePng(string name, int width, int height, SKColor color)
    {
        var path = Path.Combine(_tempDir, name);
        using var bmp = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bmp))
            canvas.Clear(color);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.OpenWrite(path);
        data.SaveTo(fs);
        return path;
    }

    [Fact]
    public void ClearBaseMouth_AndDanglingAccessories_ShouldSimulatePersistAndRoundtripInTtoon()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var avatarsDir = Path.Combine(_tempDir, "avatars");
        var ttoonPath = Path.Combine(_tempDir, "avatar_with_dangling.ttoon");

        var mouthAePng = SavePng("mouth_ae.png", 64, 48, SKColors.Crimson);
        var hairPng = SavePng("hair_strand.png", 40, 120, SKColors.MediumPurple);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(settingsPath),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(_ => { }),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(avatarsDir),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        // 1. Assign Base mouth then clear it with 1 click
        vm.AssignBaseMouthFile("ae", mouthAePng);
        vm.SelectPreviewPhonemeCommand.Execute("AE");
        var aeSlot = vm.MouthSlots.First(s => s.PhonemeId == "ae");
        aeSlot.HasBase.Should().BeTrue();
        vm.HasCustomMouth.Should().BeTrue();

        vm.ClearBaseMouthCommand.Execute("ae");
        aeSlot.HasBase.Should().BeFalse();
        vm.HasCustomMouth.Should().BeFalse();
        vm.AvatarProfile.DefaultMouthPaths.Should().NotContainKey("ae");

        // 2. Add dangling accessory, switch presets (Solid & Cloth), test shake & step physics
        vm.HasNoDanglingAccessories.Should().BeTrue();
        vm.AddDanglingAccessoryFile(hairPng).Should().BeTrue();
        vm.HasNoDanglingAccessories.Should().BeFalse();
        vm.HasSelectedDanglingAccessory.Should().BeTrue();

        var item = vm.SelectedDanglingAccessory!;
        item.IsSolidMode.Should().BeTrue();

        vm.ApplyDanglingPresetCommand.Execute("LongHair");
        item.IsClothMode.Should().BeTrue();
        item.IsBehindBody.Should().BeTrue();
        item.ClothBitmap.Should().NotBeNull();

        item.AnchorX = -45;
        item.AnchorY = -60;
        item.LayerOrderIndex = (int)DanglingLayerOrder.InFrontOfBody;
        item.IsInFrontOfBody.Should().BeTrue();

        vm.TestShakeDanglingCommand.Execute(null);
        vm.IsAboveNoiseGate = true;
        vm.AdvanceBodyAnimation(24);
        vm.AdvanceBodyAnimation(24);
        Math.Abs(item.CurrentAngleDegrees).Should().BeGreaterThan(0.1);

        // 3. Export & Import .ttoon package -> dangling accessory preserved!
        vm.ExportAvatarPackage(ttoonPath).Should().BeTrue();

        using var vm2 = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "settings2.json")),
            new LocalizationService(LanguagePreference.English),
            new ThemeService(_ => { }),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "avatars2")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        vm2.ImportAvatarPackage(ttoonPath).Should().BeTrue();
        vm2.DanglingAccessories.Should().HaveCount(1);
        vm2.DanglingAccessories[0].IsClothMode.Should().BeTrue();
        vm2.DanglingAccessories[0].AnchorX.Should().Be(-45);
        File.Exists(vm2.DanglingAccessories[0].Model.ImagePath).Should().BeTrue();

        // 4. Delete accessory
        vm2.DeleteSelectedDanglingAccessoryCommand.Execute(null);
        vm2.DanglingAccessories.Should().BeEmpty();
        vm2.HasNoDanglingAccessories.Should().BeTrue();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
