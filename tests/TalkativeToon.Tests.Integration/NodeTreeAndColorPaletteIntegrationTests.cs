using System.IO.Compression;
using System.Text.Json;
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

public sealed class NodeTreeAndColorPaletteIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public NodeTreeAndColorPaletteIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonNodeTreeInt_" + Guid.NewGuid().ToString("N"));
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

    [AvaloniaFact]
    public void HierarchicalNodes_GroupScaleEyeToggleChainsDragWheelAndColorPalette_ShouldPersistAndRoundtrip()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var avatarsDir = Path.Combine(_tempDir, "avatars");
        var v2PackagePath = Path.Combine(_tempDir, "avatar_v2.ttoon");

        var charm1Png = SavePng("charm1.png", 40, 80, SKColors.DeepSkyBlue);
        var charm2Png = SavePng("charm2.png", 36, 60, SKColors.Gold);
        var badgePng = SavePng("badge.png", 48, 48, SKColors.Coral);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(settingsPath),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(_ => { }),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(avatarsDir),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        // 1. Starts with built-in BaseBody + Mouth nodes -> Add Group -> Add Child Node -> Add Grandchild Chain Node
        vm.AvatarNodes.Should().ContainSingle(n => n.IsBaseBody);
        vm.AvatarNodes.Should().ContainSingle(n => n.IsMouthNode);
        vm.AddGroupNodeCommand.Execute(null);
        vm.AvatarNodes.Should().HaveCount(3);
        var groupId = vm.SelectedNode!.Id;
        vm.SelectedNode.IsGroup.Should().BeTrue();
        vm.SelectedNode.Depth.Should().Be(0);

        vm.AddImageNodeFile(charm1Png, attachAsChildOfSelected: true).Should().BeTrue();
        var childId = vm.SelectedNode!.Id;
        vm.SelectedNode.ParentNodeId.Should().Be(groupId);
        vm.SelectedNode.Depth.Should().Be(1);

        vm.AddImageNodeFile(charm2Png, attachAsChildOfSelected: true).Should().BeTrue();
        var grandChildId = vm.SelectedNode!.Id;
        vm.SelectedNode.ParentNodeId.Should().Be(childId);
        vm.SelectedNode.Depth.Should().Be(2);

        // 2. Scaling parent Group scales child & grandchild proportionally!
        vm.SelectNodeCommand.Execute(groupId);
        vm.SelectedNode!.Scale = 2.0;
        var childVm = vm.AvatarNodes.First(n => n.Id == childId);
        var grandChildVm = vm.AvatarNodes.First(n => n.Id == grandChildId);
        childVm.WorldScale.Should().BeApproximately(2.0, 0.02);
        grandChildVm.WorldScale.Should().BeApproximately(2.0, 0.02);

        // Verify visual anchor marker sits at exact (WorldX, WorldY) — zero hidden DisplayHeight/2 offset!
        vm.SelectNodeCommand.Execute(childId);
        vm.SelectedAnchorWorldX.Should().BeApproximately(childVm.WorldX, 0.01);
        vm.SelectedAnchorWorldY.Should().BeApproximately(childVm.WorldY, 0.01);
        vm.SelectNodeCommand.Execute(groupId);

        // 3. Eye visibility toggle on Group hides Group AND all descendants!
        vm.ToggleNodeVisibilityCommand.Execute(groupId);
        vm.SelectedNode.IsVisible.Should().BeFalse();
        vm.SelectedNode.EffectiveVisible.Should().BeFalse();
        childVm.EffectiveVisible.Should().BeFalse();
        grandChildVm.EffectiveVisible.Should().BeFalse();

        // Restore visibility
        vm.ToggleNodeVisibilityCommand.Execute(groupId);
        childVm.EffectiveVisible.Should().BeTrue();
        grandChildVm.EffectiveVisible.Should().BeTrue();

        // 4. Interactive Preview Drag & Mouse Wheel Scale for Node, Mouth, and Body
        double beforeX = vm.SelectedNode.AnchorX;
        double beforeScale = vm.SelectedNode.Scale;
        vm.NudgeSelectedEditorTarget(20, -10);
        vm.SelectedNode.AnchorX.Should().BeGreaterThan(beforeX);
        vm.ScaleSelectedEditorTarget(0.25);
        vm.SelectedNode.Scale.Should().BeApproximately(beforeScale + 0.25, 0.01);

        vm.SelectMouthInspectorCommand.Execute(null);
        vm.IsMouthSelected.Should().BeTrue();
        double mouthXBefore = vm.MouthOffsetX;
        double mouthScaleBefore = vm.MouthScaleX;
        vm.NudgeSelectedEditorTarget(15, 5);
        vm.ScaleSelectedEditorTarget(0.1);
        vm.MouthOffsetX.Should().NotBe(mouthXBefore);
        vm.MouthScaleX.Should().BeApproximately(mouthScaleBefore + 0.1, 0.01);

        vm.SelectBodyInspectorCommand.Execute(null);
        vm.IsBodySelected.Should().BeTrue();
        double stageScaleBefore = vm.StageAvatarScale;
        vm.ScaleSelectedEditorTarget(0.2);
        vm.StageAvatarScale.Should().BeApproximately(stageScaleBefore + 0.2, 0.01);

        // 5. Cycle prevention on re-parenting
        vm.SelectNodeCommand.Execute(groupId);
        vm.SetSelectedNodeParent(grandChildId).Should().BeFalse();

        // 6. Presets, Quick Z-Index, Change Image, OnlyInActivePose, TestShake
        vm.SelectNodeCommand.Execute(childId);
        vm.ApplyNodePresetCommand.Execute("LongHair");
        vm.SelectedNode!.IsClothMode.Should().BeTrue();
        vm.SelectedNode.RenderBehindBody.Should().BeTrue();

        vm.SetNodeQuickZIndexCommand.Execute("20");
        vm.SelectedNode.RenderAboveMouth.Should().BeTrue();

        vm.ChangeSelectedNodeImageFile(badgePng).Should().BeTrue();
        vm.SelectedNode.OnlyInActivePose = true;

        vm.NewPoseName = "Feliz";
        vm.AddPoseCommand.Execute(null);
        var childAfterPoseSwitch = vm.AvatarNodes.First(n => n.Id == childId);
        childAfterPoseSwitch.EffectiveVisible.Should().BeFalse();

        vm.TestShakeNodesCommand.Execute(null);
        vm.AdvanceBodyAnimation(24);

        // 7. Customizable Color Palette + HEX Color Picker CRUD + Persistence
        int initialPaletteCount = vm.NodeColorPalette.Count;
        vm.SelectNodeCommand.Execute(groupId);

        vm.OpenAddColorPickerCommand.Execute(null);
        vm.IsColorPickerOpen.Should().BeTrue();
        vm.ColorPickerHex = "#INVALID";
        vm.SaveColorPickerCommand.Execute(null);
        vm.IsColorPickerOpen.Should().BeTrue(); // Stays open on invalid HEX

        vm.ColorPickerR = 255;
        vm.ColorPickerG = 85;
        vm.ColorPickerB = 170;
        vm.ColorPickerHex.Should().Be("#FF55AA");
        vm.SaveColorPickerCommand.Execute(null);

        vm.IsColorPickerOpen.Should().BeFalse();
        vm.NodeColorPalette.Should().HaveCount(initialPaletteCount + 1);
        vm.SelectedNode!.ColorHex.Should().Be("#FF55AA");

        // Edit the newly added color
        vm.OpenEditColorPickerCommand.Execute("#FF55AA");
        vm.ColorPickerHex = "#AA55FF";
        vm.SaveColorPickerCommand.Execute(null);
        vm.NodeColorPalette.Any(c => c.Hex == "#AA55FF").Should().BeTrue();
        vm.NodeColorPalette.Any(c => c.Hex == "#FF55AA").Should().BeFalse();

        // Delete a palette color
        vm.DeletePaletteColorCommand.Execute("#AA55FF");
        vm.NodeColorPalette.Should().HaveCount(initialPaletteCount);

        // Add one custom color and verify persistence in next session
        vm.OpenAddColorPickerCommand.Execute(null);
        vm.ColorPickerHex = "#123456";
        vm.SaveColorPickerCommand.Execute(null);

        // 8. Export & Import v2 .ttoon package preserves full node hierarchy & colors
        vm.ExportAvatarPackage(v2PackagePath).Should().BeTrue();

        using var vm2 = new MainWindowViewModel(
            new JsonSettingsService(settingsPath),
            new LocalizationService(LanguagePreference.English),
            new ThemeService(_ => { }),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "avatars2")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        // Custom color persisted in settings.json!
        vm2.NodeColorPalette.Any(c => c.Hex == "#123456").Should().BeTrue();

        vm2.ImportAvatarPackage(v2PackagePath).Should().BeTrue();
        vm2.AvatarNodes.Should().HaveCount(5); // BaseBody + Mouth + Group + Child + Grandchild
        var importedGroup = vm2.AvatarNodes.First(n => n.IsGroup);
        importedGroup.ColorHex.Should().Be("#123456");
        vm2.AvatarNodes.First(n => n.Id == childId).Depth.Should().Be(1);
        vm2.AvatarNodes.First(n => n.Id == grandChildId).Depth.Should().Be(2);

        // Deleting parent Group deletes entire subtree cleanly (leaving BaseBody + Mouth)
        vm2.SelectNodeCommand.Execute(importedGroup.Id);
        vm2.DeleteSelectedNodeCommand.Execute(null);
        vm2.AvatarNodes.Should().HaveCount(2);
        vm2.AvatarNodes.Should().ContainSingle(n => n.IsBaseBody);
        vm2.AvatarNodes.Should().ContainSingle(n => n.IsMouthNode);
    }

    [Fact]
    public void LegacyV1TtoonPackage_ShouldImportAndAutoMigrateToV2Nodes()
    {
        var v1ZipPath = Path.Combine(_tempDir, "legacy_v1.ttoon");
        var legacyPng = SavePng("legacy_earring.png", 32, 64, SKColors.HotPink);

        // Craft a genuine v1 .ttoon package (SchemaVersion = 1, DanglingAccessories populated, Nodes empty)
        var v1Profile = AvatarProfile.CreateDefault();
        v1Profile.SchemaVersion = 1;
        v1Profile.Nodes.Clear();
        v1Profile.DanglingAccessories.Add(new DanglingAccessory
        {
            Id = "v1-ear",
            Name = "Legacy Earring",
            ImagePath = "assets/legacy_earring.png",
            PhysicsMode = DanglingPhysicsMode.Solid,
            LayerOrder = DanglingLayerOrder.InFrontOfBody,
            AnchorX = 55,
            AnchorY = -20
        });

        using (var zip = ZipFile.Open(v1ZipPath, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(legacyPng, "assets/legacy_earring.png");
            var manifest = zip.CreateEntry("avatar.json");
            using var writer = new StreamWriter(manifest.Open());
            var jsonOpts = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };
            writer.Write(JsonSerializer.Serialize(v1Profile, jsonOpts));
        }

        var packageService = new ZipAvatarPackageService();
        var imported = packageService.ImportAvatar(v1ZipPath, Path.Combine(_tempDir, "imported_v1"));

        imported.SchemaVersion.Should().Be(AvatarProfileMigrator.CurrentSchemaVersion);
        imported.Nodes.Should().HaveCount(3); // Auto-inserted BaseBody + Mouth + migrated Legacy Earring
        var migratedEarring = imported.Nodes.First(n => n.Name == "Legacy Earring");
        migratedEarring.NodeType.Should().Be(AvatarNodeType.SolidPendulum);
        migratedEarring.AnchorX.Should().Be(55);
        File.Exists(migratedEarring.ImagePath).Should().BeTrue();
    }

    [AvaloniaFact]
    public void MainWindowAndStageWindow_WithUnifiedAvatarStudioAndNodeTree_ShouldRenderCleanly()
    {
        var settingsPath = Path.Combine(_tempDir, "ui_settings.json");
        var avatarsDir = Path.Combine(_tempDir, "ui_avatars");
        var charmPng = SavePng("ui_charm.png", 40, 80, SKColors.Cyan);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(settingsPath),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            avatarProfileService: new JsonAvatarProfileService(avatarsDir),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        var mainWindow = new MainWindow { DataContext = vm };
        mainWindow.Show();

        vm.AddGroupNodeCommand.Execute(null);
        vm.AddImageNodeFile(charmPng, attachAsChildOfSelected: true).Should().BeTrue();
        vm.ToggleStageWindowCommand.Execute(null);
        vm.IsStageOpen.Should().BeTrue();

        vm.OpenAddColorPickerCommand.Execute(null);
        vm.ColorPickerHex = "#00CC99";
        vm.SaveColorPickerCommand.Execute(null);

        vm.ToggleStageWindowCommand.Execute(null);
        mainWindow.Close();
    }

    [AvaloniaFact]
    public void ImportingTtoonZipWithUnknownPhonemes_ShouldAutoCreatePhonemesRaiseAlertAndHighlightUncalibrated()
    {
        var zipPath = Path.Combine(_tempDir, "lesly_avatar.ttoon.zip");
        var mouthPng = SavePng("ch_sh.png", 40, 30, SKColors.OrangeRed);
        var overridePng = SavePng("zz.png", 40, 30, SKColors.MediumSlateBlue);

        var customProfile = AvatarProfile.CreateDefault();
        customProfile.DefaultMouthPaths["ch_sh"] = "assets/ch_sh.png";
        customProfile.Poses[0].MouthOverrides["zz_custom"] = "assets/zz.png";

        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(mouthPng, "assets/ch_sh.png");
            zip.CreateEntryFromFile(overridePng, "assets/zz.png");
            var manifest = zip.CreateEntry("avatar.json");
            using var writer = new StreamWriter(manifest.Open());
            var jsonOpts = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };
            writer.Write(JsonSerializer.Serialize(customProfile, jsonOpts));
        }

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "zip_settings.json")),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "zip_avatars")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        vm.HasUncalibratedImportAlert.Should().BeFalse();
        vm.ImportAvatarPackage(zipPath).Should().BeTrue();

        // Missing phonemes auto-created & highlighted as uncalibrated
        var chShItem = vm.PhonemeItems.FirstOrDefault(p => p.PhonemeId == "ch_sh");
        var zzItem = vm.PhonemeItems.FirstOrDefault(p => p.PhonemeId == "zz_custom");
        chShItem.Should().NotBeNull();
        zzItem.Should().NotBeNull();
        chShItem!.NeedsCalibration.Should().BeTrue();
        chShItem.StatusBadge.Should().Contain("⚠");
        chShItem.CardBorderBrush.Should().NotBeNull();
        chShItem.CardBackgroundBrush.Should().NotBeNull();
        chShItem.StatusBadgeBrush.Should().NotBeNull();

        var chShSlot = vm.MouthSlots.FirstOrDefault(s => s.PhonemeId == "ch_sh");
        chShSlot.Should().NotBeNull();
        chShSlot!.HasBase.Should().BeTrue();
        chShSlot.NeedsCalibration.Should().BeTrue();
        chShSlot.SlotBorderBrush.Should().NotBeNull();

        // Alert raised with newly created phoneme names, navigable to Audio tab & dismissible
        vm.HasUncalibratedImportAlert.Should().BeTrue();
        vm.UncalibratedImportAlertMessage.Should().Contain("CH SH");
        vm.UncalibratedImportAlertMessage.Should().Contain("ZZ CUSTOM");

        vm.GoToAudioTabCommand.Execute(null);
        vm.SelectedTabIndex.Should().Be(1);

        vm.DismissUncalibratedImportAlertCommand.Execute(null);
        vm.HasUncalibratedImportAlert.Should().BeFalse();
    }

    [AvaloniaFact]
    public void SceneTreeEntries_ShouldIndentAllChildrenUnderBodyDisplayZIndexAndSortFrontMostFirst()
    {
        var backPng = SavePng("back_hair.png", 40, 80, SKColors.Indigo);
        var frontPng = SavePng("earring.png", 32, 32, SKColors.Gold);
        var overMouthPng = SavePng("glasses.png", 60, 24, SKColors.Cyan);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "z_settings.json")),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "z_avatars")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        vm.AddImageNodeFile(backPng).Should().BeTrue();
        var backId = vm.SelectedNode!.Id;
        vm.SetNodeQuickZIndexCommand.Execute("-10");

        vm.AddImageNodeFile(frontPng).Should().BeTrue();
        var frontId = vm.SelectedNode!.Id;
        vm.SetNodeQuickZIndexCommand.Execute("5");

        vm.AddImageNodeFile(overMouthPng).Should().BeTrue();
        var overMouthId = vm.SelectedNode!.Id;
        vm.SetNodeQuickZIndexCommand.Execute("20");

        // All entries sorted Z descending: 20 -> 5 -> BaseBody(0) [child: Mouth(10)] -> -10
        vm.SceneTreeEntries.Should().HaveCount(5);
        vm.SceneTreeEntries[0].NodeId.Should().Be(overMouthId);
        vm.SceneTreeEntries[0].ZIndexLabel.Should().Be("Z: 20");
        vm.SceneTreeEntries[1].NodeId.Should().Be(frontId);
        vm.SceneTreeEntries[1].ZIndexLabel.Should().Be("Z: 5");
        vm.SceneTreeEntries[2].Node.IsBaseBody.Should().BeTrue();
        vm.SceneTreeEntries[2].ZIndexLabel.Should().Be("Z: 0");
        vm.SceneTreeEntries[3].IsMouth.Should().BeTrue();
        vm.SceneTreeEntries[3].Depth.Should().Be(1); // Default Mouth is child of BaseBody!
        vm.SceneTreeEntries[3].ZIndexLabel.Should().Be("Z: 10");
        vm.SceneTreeEntries[4].NodeId.Should().Be(backId);
        vm.SceneTreeEntries[4].ZIndexLabel.Should().Be("Z: -10");

        // RenderOrderedNodes is ascending Z: -10 -> BaseBody(0) -> 5 -> Mouth(10) -> 20
        var baseBodyId = vm.AvatarNodes.First(n => n.IsBaseBody).Id;
        var mouthId = vm.AvatarNodes.First(n => n.IsMouthNode).Id;
        vm.RenderOrderedNodes.Select(n => n.Id).Should().Equal(backId, baseBodyId, frontId, mouthId, overMouthId);

        // Changing back node ZIndex to 30 immediately moves it to top of SceneTreeEntries and end of RenderOrderedNodes
        vm.SelectSceneTreeEntryCommand.Execute(backId);
        vm.SelectedNode!.ZIndex = 30;
        vm.SceneTreeEntries[0].NodeId.Should().Be(backId);
        vm.SceneTreeEntries[0].ZIndexLabel.Should().Be("Z: 30");
        vm.RenderOrderedNodes[^1].Id.Should().Be(backId);

        // Clicking Mouth entry selects Mouth inspector
        vm.SelectSceneTreeEntryCommand.Execute("__mouth__");
        vm.IsMouthSelected.Should().BeTrue();
    }

    [AvaloniaFact]
    public void TreeDragDrop_ShouldAutoUpdateZIndexSupportAnyNodeAsBranchAndExpandCollapse()
    {
        var aPng = SavePng("node_a.png", 40, 40, SKColors.CornflowerBlue);
        var bPng = SavePng("node_b.png", 40, 40, SKColors.Gold);
        var cPng = SavePng("node_c.png", 40, 40, SKColors.MediumSeaGreen);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "dnd_settings.json")),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "dnd_avatars")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        vm.AddImageNodeFile(aPng).Should().BeTrue();
        var aId = vm.SelectedNode!.Id;
        vm.SetNodeQuickZIndexCommand.Execute("-10");

        vm.AddImageNodeFile(bPng).Should().BeTrue();
        var bId = vm.SelectedNode!.Id;
        vm.SetNodeQuickZIndexCommand.Execute("5");

        vm.AddImageNodeFile(cPng).Should().BeTrue();
        var cId = vm.SelectedNode!.Id;
        vm.SetNodeQuickZIndexCommand.Execute("6");

        // 1. Drag A (Z=-10) ABOVE Mouth (Z=10) -> Z automatically becomes > 10 and A is at top of RenderOrderedNodes!
        vm.ReorderNodeRelativeTo(aId, "__mouth__", TreeDropPosition.Above).Should().BeTrue();
        var aAfterAboveMouth = vm.AvatarNodes.First(n => n.Id == aId);
        aAfterAboveMouth.ZIndex.Should().BeGreaterThan(10);
        vm.RenderOrderedNodes[^1].Id.Should().Be(aId);

        // 2. Drag A between C (6) and B (5) (adjacent Zs -> triggers clean respace!)
        vm.ReorderNodeRelativeTo(aId, cId, TreeDropPosition.Below).Should().BeTrue();
        var cZ = vm.AvatarNodes.First(n => n.Id == cId).ZIndex;
        var aZ = vm.AvatarNodes.First(n => n.Id == aId).ZIndex;
        var bZ = vm.AvatarNodes.First(n => n.Id == bId).ZIndex;
        cZ.Should().BeGreaterThan(aZ);
        aZ.Should().BeGreaterThan(bZ);

        // 3. Any image node can be a branch! Drag B INSIDE C -> B becomes child of C
        vm.ReorderNodeRelativeTo(bId, cId, TreeDropPosition.Inside).Should().BeTrue();
        vm.AvatarNodes.First(n => n.Id == bId).ParentNodeId.Should().Be(cId);
        var cEntry = vm.SceneTreeEntries.First(e => e.NodeId == cId);
        cEntry.HasChildren.Should().BeTrue();
        cEntry.IsExpanded.Should().BeTrue();

        // Cycle attempt (drag C inside its own child B) is rejected
        vm.ReorderNodeRelativeTo(cId, bId, TreeDropPosition.Inside).Should().BeFalse();

        // 4. Collapse branch C -> B hidden in tree UI, still rendered on Stage!
        vm.ToggleNodeExpandedCommand.Execute(cId);
        vm.SceneTreeEntries.Any(e => e.NodeId == bId).Should().BeFalse();
        vm.RenderOrderedNodes.Any(n => n.Id == bId).Should().BeTrue();

        // Expand branch C again
        vm.ToggleNodeExpandedCommand.Execute(cId);
        vm.SceneTreeEntries.Any(e => e.NodeId == bId).Should().BeTrue();

        // 5. Drag B onto Body ("__body__") -> promoted back to direct child of Body
        vm.ReorderNodeRelativeTo(bId, "__body__", TreeDropPosition.Inside).Should().BeTrue();
        vm.AvatarNodes.First(n => n.Id == bId).ParentNodeId.Should().BeNull();

        // 6. Collapse Scene root -> tree UI collapses, Stage still renders all nodes (BaseBody + Mouth + 3)!
        vm.ToggleBodyExpandedCommand.Execute(null);
        vm.IsBodyExpanded.Should().BeFalse();
        vm.BodyExpandIcon.Should().Be("▸");
        vm.SceneTreeEntries.Should().BeEmpty();
        vm.RenderOrderedNodes.Should().HaveCount(5);

        vm.ToggleBodyExpandedCommand.Execute(null);
        vm.IsBodyExpanded.Should().BeTrue();
        vm.SceneTreeEntries.Should().HaveCount(5);

        // 7. BaseBody & Mouth are both first-class draggable nodes!
        var baseBodyId = vm.AvatarNodes.First(n => n.IsBaseBody).Id;
        var mouthId = vm.AvatarNodes.First(n => n.IsMouthNode).Id;
        vm.SelectNodeCommand.Execute(baseBodyId);
        vm.IsBaseBodySelected.Should().BeTrue();
        vm.IsBodyInspectorVisible.Should().BeTrue();

        // Create Group at Scene Root, then drag BaseBody inside that Group (preserving visual world transform!)
        vm.SelectBodyInspectorCommand.Execute(null);
        vm.AddGroupNodeCommand.Execute(null);
        var groupId = vm.SelectedNode!.Id;
        vm.SelectedNode.Scale = 1.5;

        double bodyWorldScaleBefore = vm.AvatarNodes.First(n => n.Id == baseBodyId).WorldScale;
        vm.ReorderNodeRelativeTo(baseBodyId, groupId, TreeDropPosition.Inside).Should().BeTrue();
        var bodyVm = vm.AvatarNodes.First(n => n.Id == baseBodyId);
        bodyVm.ParentNodeId.Should().Be(groupId);
        // Preserves visual world scale on reparent, and scaling Group afterwards scales BaseBody proportionally!
        bodyVm.WorldScale.Should().BeApproximately(bodyWorldScaleBefore, 0.02);
        vm.SelectNodeCommand.Execute(groupId);
        vm.SelectedNode!.Scale = 3.0;
        vm.AvatarNodes.First(n => n.Id == baseBodyId).WorldScale.Should().BeApproximately(bodyWorldScaleBefore * 2.0, 0.05);

        // Drag Mouth freely out to Scene Root, position it, then drag inside scaled/offset BaseBody -> keeps exact visual world coords!
        vm.ReorderNodeRelativeTo(mouthId, "__body__", TreeDropPosition.Inside).Should().BeTrue();
        var mouthRoot = vm.AvatarNodes.First(n => n.Id == mouthId);
        mouthRoot.ParentNodeId.Should().BeNull();
        mouthRoot.AnchorX = 5;
        mouthRoot.AnchorY = -60;
        mouthRoot.Scale = 0.25;
        double mouthWorldXBefore = mouthRoot.WorldX;
        double mouthWorldYBefore = mouthRoot.WorldY;
        double mouthWorldScaleBefore = mouthRoot.WorldScale;

        vm.ReorderNodeRelativeTo(mouthId, baseBodyId, TreeDropPosition.Inside).Should().BeTrue();
        var mouthUnderBody = vm.AvatarNodes.First(n => n.Id == mouthId);
        var bodyFinal = vm.AvatarNodes.First(n => n.Id == baseBodyId);
        mouthUnderBody.ParentNodeId.Should().Be(baseBodyId);
        mouthUnderBody.ZIndex.Should().BeGreaterThan(bodyFinal.ZIndex);
        mouthUnderBody.WorldX.Should().BeApproximately(mouthWorldXBefore, 1.0);
        mouthUnderBody.WorldY.Should().BeApproximately(mouthWorldYBefore, 1.0);
        mouthUnderBody.WorldScale.Should().BeApproximately(mouthWorldScaleBefore, 0.02);
        vm.RenderOrderedNodes.IndexOf(mouthUnderBody).Should().BeGreaterThan(vm.RenderOrderedNodes.IndexOf(bodyFinal));
    }

    [AvaloniaFact]
    public void MultipleMouthNodes_ShouldSupportIndependentPhonemeSpritesAndTtoonRoundtrip()
    {
        var mouth1AePng = SavePng("mouth1_ae.png", 48, 32, SKColors.Crimson);
        var mouth2AePng = SavePng("mouth2_ae.png", 48, 32, SKColors.LimeGreen);
        var pkgPath = Path.Combine(_tempDir, "multi_mouth.ttoon");

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "mm_settings.json")),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "mm_avatars")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        var mouth1Id = vm.AvatarNodes.First(n => n.IsMouthNode).Id;
        vm.SelectNodeCommand.Execute(mouth1Id);
        vm.IsMouthNodeSelected.Should().BeTrue();
        vm.IsMouthInspectorVisible.Should().BeTrue();
        vm.AssignBaseMouthFile("ae", mouth1AePng);

        // Add a 2nd independent Mouth node and assign a DIFFERENT sprite for phoneme "ae"
        vm.SelectBodyInspectorCommand.Execute(null);
        vm.AddMouthNodeCommand.Execute(null);
        var mouth2Id = vm.SelectedNode!.Id;
        mouth2Id.Should().NotBe(mouth1Id);
        vm.SelectedNode.IsMouthNode.Should().BeTrue();
        vm.AssignBaseMouthFile("ae", mouth2AePng);

        // Trigger phoneme AE -> BOTH mouths resolve their own distinct sprites!
        vm.SelectPreviewPhonemeCommand.Execute("AE");
        var m1 = vm.AvatarNodes.First(n => n.Id == mouth1Id);
        var m2 = vm.AvatarNodes.First(n => n.Id == mouth2Id);
        m1.HasCustomNodeMouth.Should().BeTrue();
        m2.HasCustomNodeMouth.Should().BeTrue();
        m1.Model.MouthPaths["ae"].Should().Be(mouth1AePng);
        m2.Model.MouthPaths["ae"].Should().Be(mouth2AePng);

        // Export & re-import .ttoon -> both mouths & their independent phoneme sprites survive!
        vm.ExportAvatarPackage(pkgPath).Should().BeTrue();

        using var vm2 = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "mm_settings2.json")),
            new LocalizationService(LanguagePreference.English),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "mm_avatars2")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        vm2.ImportAvatarPackage(pkgPath).Should().BeTrue();
        var importedMouths = vm2.AvatarNodes.Where(n => n.IsMouthNode).ToList();
        importedMouths.Should().HaveCount(2);
        File.Exists(importedMouths[0].Model.MouthPaths["ae"]).Should().BeTrue();
        File.Exists(importedMouths[1].Model.MouthPaths["ae"]).Should().BeTrue();
        importedMouths[0].Model.MouthPaths["ae"].Should().NotBe(importedMouths[1].Model.MouthPaths["ae"]);
    }

    [AvaloniaFact]
    public void UndoAndRedoCommands_ShouldRestoreNodeCreationZIndexDragDropAndDeletion()
    {
        var png = SavePng("undo_item.png", 40, 40, SKColors.MediumPurple);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "undo_settings.json")),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "undo_avatars")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        vm.CanUndo.Should().BeFalse();
        vm.CanRedo.Should().BeFalse();

        // Step 1: Add node (in addition to BaseBody + Mouth)
        vm.AddImageNodeFile(png).Should().BeTrue();
        var nodeId = vm.SelectedNode!.Id;
        vm.AvatarNodes.Should().HaveCount(3);
        vm.CanUndo.Should().BeTrue();

        // Step 2: Reorder node above Mouth (changes ZIndex > 10)
        vm.ReorderNodeRelativeTo(nodeId, "__mouth__", TreeDropPosition.Above).Should().BeTrue();
        int elevatedZ = vm.AvatarNodes.First(n => n.Id == nodeId).ZIndex;
        elevatedZ.Should().BeGreaterThan(10);

        // Step 3: Delete node
        vm.SelectNodeCommand.Execute(nodeId);
        vm.DeleteSelectedNodeCommand.Execute(null);
        vm.AvatarNodes.Should().HaveCount(2);

        // Undo #1 -> restores deleted node with elevated ZIndex
        vm.UndoCommand.Execute(null);
        vm.AvatarNodes.Should().HaveCount(3);
        vm.AvatarNodes.First(n => n.Id == nodeId).ZIndex.Should().Be(elevatedZ);
        vm.CanRedo.Should().BeTrue();

        // Undo #2 -> reverts ZIndex back to default (5)
        vm.UndoCommand.Execute(null);
        vm.AvatarNodes.Should().HaveCount(3);
        vm.AvatarNodes.First(n => n.Id == nodeId).ZIndex.Should().Be(5);

        // Undo #3 -> removes added node (leaving BaseBody + Mouth)
        vm.UndoCommand.Execute(null);
        vm.AvatarNodes.Should().HaveCount(2);

        // Redo #1 -> brings node back
        vm.RedoCommand.Execute(null);
        vm.AvatarNodes.Should().HaveCount(3);

        // Redo #2 -> brings elevated ZIndex back
        vm.RedoCommand.Execute(null);
        vm.AvatarNodes.First(n => n.Id == nodeId).ZIndex.Should().Be(elevatedZ);
    }

    [AvaloniaFact]
    public void ZoomAndReparenting_ShouldPreserveAbsolutePositionAndScaleChildAnchorsProportionally()
    {
        var earPng = SavePng("ear_zoom.png", 40, 120, SKColors.DeepPink);

        using var vm = new MainWindowViewModel(
            new JsonSettingsService(Path.Combine(_tempDir, "zoom_settings.json")),
            new LocalizationService(LanguagePreference.Spanish),
            new ThemeService(),
            uiDispatcher: action => action(),
            avatarProfileService: new JsonAvatarProfileService(Path.Combine(_tempDir, "zoom_avatars")),
            mediaDecoder: new CompositeMediaDecoder(),
            avatarPackageService: new ZipAvatarPackageService());

        var bodyId = vm.AvatarNodes.First(n => n.IsBaseBody).Id;
        var body = vm.AvatarNodes.First(n => n.Id == bodyId);
        body.AnchorX = 50;
        body.AnchorY = -30;
        body.Scale = 1.0;
        body.RotationDegrees = 0;

        // Add earring at root at absolute (100, -130) -> delta from body is (+50, -100)
        vm.AddImageNodeFile(earPng).Should().BeTrue();
        var earId = vm.SelectedNode!.Id;
        vm.SelectedNode.AnchorX = 100;
        vm.SelectedNode.AnchorY = -130;
        vm.SelectedNode.Scale = 0.5;

        // Reparent earring inside BaseBody -> MUST preserve exact absolute (100, -130) & scale 0.5!
        vm.ReorderNodeRelativeTo(earId, bodyId, TreeDropPosition.Inside).Should().BeTrue();
        var ear = vm.AvatarNodes.First(n => n.Id == earId);
        ear.WorldX.Should().BeApproximately(100.0, 0.5);
        ear.WorldY.Should().BeApproximately(-130.0, 0.5);
        ear.WorldScale.Should().BeApproximately(0.5, 0.02);
        ear.AnchorX.Should().BeApproximately(50.0, 0.5);
        ear.AnchorY.Should().BeApproximately(-100.0, 0.5);

        // Zoom BaseBody to 2.5x -> earring's absolute anchor MUST scale proportionally around body:
        // WorldX = 50 + 50 * 2.5 = 175, WorldY = -30 + (-100) * 2.5 = -280, WorldScale = 0.5 * 2.5 = 1.25!
        vm.SelectNodeCommand.Execute(bodyId);
        vm.SelectedNode!.Scale = 2.5;
        ear = vm.AvatarNodes.First(n => n.Id == earId);
        ear.WorldX.Should().BeApproximately(175.0, 0.5);
        ear.WorldY.Should().BeApproximately(-280.0, 0.5);
        ear.WorldScale.Should().BeApproximately(1.25, 0.02);
        ear.ImageCanvasLeft.Should().BeApproximately(-ear.DisplayWidth / 2.0, 0.01);
        ear.ImageCanvasTop.Should().BeApproximately(0.0, 0.01);

        // Custom pivot presets: center (50%, 50%), bottom (50%, 100%), top (50%, 0%), and custom (25%, 75%)
        vm.SelectNodeCommand.Execute(earId);
        vm.SetNodeQuickPivotCommand.Execute("center");
        ear.PivotXPercent.Should().Be(50.0);
        ear.PivotYPercent.Should().Be(50.0);
        ear.ImageCanvasTop.Should().BeApproximately(-ear.DisplayHeight * 0.5, 0.01);

        vm.SetNodeQuickPivotCommand.Execute("bottom");
        ear.PivotYPercent.Should().Be(100.0);
        ear.ImageCanvasTop.Should().BeApproximately(-ear.DisplayHeight, 0.01);

        vm.SetNodeQuickPivotCommand.Execute("top");
        ear.PivotYPercent.Should().Be(0.0);
        ear.ImageCanvasTop.Should().BeApproximately(0.0, 0.01);

        ear.PivotXPercent = 25.0;
        ear.PivotYPercent = 75.0;
        ear.Model.PivotX.Should().BeApproximately(0.25, 0.001);
        ear.Model.PivotY.Should().BeApproximately(0.75, 0.001);
        ear.ImageCanvasLeft.Should().BeApproximately(-ear.DisplayWidth * 0.25, 0.01);
        ear.ImageCanvasTop.Should().BeApproximately(-ear.DisplayHeight * 0.75, 0.01);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }
}
