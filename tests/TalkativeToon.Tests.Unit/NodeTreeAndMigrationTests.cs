using FluentAssertions;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Media.Effects;

namespace TalkativeToon.Tests.Unit;

public sealed class NodeTreeAndMigrationTests
{
    [Theory]
    [InlineData(NodePreset.StaticBadge, AvatarNodeType.Static, 5)]
    [InlineData(NodePreset.EarringJewelry, AvatarNodeType.SolidPendulum, 5)]
    [InlineData(NodePreset.LongHair, AvatarNodeType.Cloth, -10)]
    [InlineData(NodePreset.ClothScarf, AvatarNodeType.Cloth, 5)]
    [InlineData(NodePreset.FloatingProp, AvatarNodeType.Floating, 15)]
    public void AvatarNode_ApplyPreset_ShouldConfigureTypeAndZIndex(
        NodePreset preset, AvatarNodeType expectedType, int expectedZ)
    {
        var node = new AvatarNode { Name = "Accessory" };
        node.ApplyPreset(preset);

        node.NodeType.Should().Be(expectedType);
        node.ZIndex.Should().Be(expectedZ);

        var clone = node.Clone();
        clone.Id.Should().Be(node.Id);
        clone.Name.Should().Be("Accessory");
        clone.NodeType.Should().Be(expectedType);
        clone.ZIndex.Should().Be(expectedZ);
    }

    [Fact]
    public void AvatarNode_IsVisibleInPose_ShouldRespectGlobalAndPoseScopedVisibility()
    {
        var node = new AvatarNode { IsVisible = true };
        node.IsVisibleInPose("pose-a").Should().BeTrue();
        node.IsVisibleInPose(null).Should().BeTrue();

        node.VisiblePoseIds.Add("pose-a");
        node.IsVisibleInPose("pose-a").Should().BeTrue();
        node.IsVisibleInPose("pose-b").Should().BeFalse();
        node.IsVisibleInPose("POSE-A").Should().BeTrue();
    }

    [Fact]
    public void Migrator_ShouldMigrateLegacyV1DanglingAccessoriesToV2Nodes()
    {
        var profile = new AvatarProfile
        {
            SchemaVersion = 1,
            DanglingAccessories = new List<DanglingAccessory>
            {
                new()
                {
                    Id = "ear-1",
                    Name = "Arete",
                    ImagePath = "ear.png",
                    PhysicsMode = DanglingPhysicsMode.Solid,
                    LayerOrder = DanglingLayerOrder.InFrontOfBody,
                    AnchorX = 42,
                    AnchorY = -15,
                    Scale = 1.25
                },
                new()
                {
                    Id = "hair-1",
                    Name = "Cabello",
                    ImagePath = "hair.png",
                    PhysicsMode = DanglingPhysicsMode.Cloth,
                    LayerOrder = DanglingLayerOrder.BehindBody,
                    AnchorX = -30,
                    AnchorY = -80,
                    SegmentCount = 8
                }
            }
        };

        var migrated = AvatarProfileMigrator.MigrateToCurrent(profile);

        migrated.Should().BeSameAs(profile);
        profile.SchemaVersion.Should().Be(AvatarProfileMigrator.CurrentSchemaVersion);
        profile.Nodes.Should().HaveCount(4); // Auto-inserted BaseBody + 2 migrated legacy accessories + auto-inserted Mouth

        profile.Nodes.Should().Contain(n => n.NodeType == AvatarNodeType.BaseBody && n.ZIndex == 0);
        profile.Nodes.Should().Contain(n => n.NodeType == AvatarNodeType.Mouth && n.ZIndex == 10);

        var ear = profile.Nodes.First(n => n.Id == "ear-1");
        ear.NodeType.Should().Be(AvatarNodeType.SolidPendulum);
        ear.ZIndex.Should().BeGreaterThanOrEqualTo(0);
        ear.AnchorX.Should().Be(42);
        ear.Scale.Should().Be(1.25);

        var hair = profile.Nodes.First(n => n.Id == "hair-1");
        hair.NodeType.Should().Be(AvatarNodeType.Cloth);
        hair.ZIndex.Should().BeLessThan(0);
        hair.SegmentCount.Should().Be(8);

        // Running migration again is idempotent (keeps the exact 4 nodes without duplicating)
        AvatarProfileMigrator.MigrateToCurrent(profile);
        profile.Nodes.Should().HaveCount(4);
    }

    [Fact]
    public void Migrator_ShouldDetectCyclesAndSanitizeOrphanParents()
    {
        var a = new AvatarNode { Id = "a", Name = "A" };
        var b = new AvatarNode { Id = "b", Name = "B", ParentNodeId = "a" };
        var c = new AvatarNode { Id = "c", Name = "C", ParentNodeId = "b" };
        var orphan = new AvatarNode { Id = "d", Name = "D", ParentNodeId = "missing-id" };
        var list = new List<AvatarNode> { a, b, c, orphan };

        AvatarProfileMigrator.WouldCreateCycle(list, "a", "a").Should().BeTrue();
        AvatarProfileMigrator.WouldCreateCycle(list, "a", "b").Should().BeTrue();
        AvatarProfileMigrator.WouldCreateCycle(list, "a", "c").Should().BeTrue();
        AvatarProfileMigrator.WouldCreateCycle(list, "c", "a").Should().BeFalse();
        AvatarProfileMigrator.WouldCreateCycle(list, "c", null).Should().BeFalse();

        // Introduce an explicit cycle + orphan and verify SanitizeHierarchy cleans both
        a.ParentNodeId = "c";
        AvatarProfileMigrator.SanitizeHierarchy(list);

        orphan.ParentNodeId.Should().BeNull();
        AvatarProfileMigrator.WouldCreateCycle(list, "a", a.ParentNodeId).Should().BeFalse();
    }

    [Fact]
    public void NodeTreePhysicsEngine_ShouldPropagateParentGroupScalePositionRotationAndVisibility()
    {
        var engine = new NodeTreePhysicsEngine();
        var group = new AvatarNode
        {
            Id = "grp",
            Name = "Cabeza",
            NodeType = AvatarNodeType.Group,
            AnchorX = 100,
            AnchorY = -50,
            Scale = 2.0,
            RotationDegrees = 90.0,
            IsVisible = true
        };

        var child = new AvatarNode
        {
            Id = "badge",
            ParentNodeId = "grp",
            Name = "Gafete",
            NodeType = AvatarNodeType.Static,
            AnchorX = 20,
            AnchorY = 0,
            Scale = 0.5,
            RotationDegrees = 15.0,
            IsVisible = true
        };

        var grandchild = new AvatarNode
        {
            Id = "sub",
            ParentNodeId = "badge",
            Name = "Sub",
            NodeType = AvatarNodeType.Static,
            AnchorX = 0,
            AnchorY = 10,
            Scale = 1.5,
            IsVisible = true
        };

        var nodes = new[] { group, child, grandchild };
        var states = engine.Step(nodes, "pose-1", 16, 0, 0);

        states["grp"].EffectiveVisible.Should().BeTrue();
        states["grp"].WorldScale.Should().BeApproximately(2.0, 0.001);

        // Child local (20, 0) scaled by 2.0 = (40, 0), rotated 90 deg -> (0, 40), plus group (100, -50) = (100, -10)
        states["badge"].WorldX.Should().BeApproximately(100.0, 0.01);
        states["badge"].WorldY.Should().BeApproximately(-10.0, 0.01);
        states["badge"].WorldScale.Should().BeApproximately(1.0, 0.001);
        states["badge"].WorldRotationDegrees.Should().BeApproximately(105.0, 0.01);
        states["badge"].EffectiveVisible.Should().BeTrue();

        // Grandchild inherits cumulative scale: 2.0 * 0.5 * 1.5 = 1.5
        states["sub"].WorldScale.Should().BeApproximately(1.5, 0.001);
        states["sub"].EffectiveVisible.Should().BeTrue();

        // Hiding parent Group hides all descendants!
        group.IsVisible = false;
        var hiddenStates = engine.Step(nodes, "pose-1", 16, 0, 0);
        hiddenStates["grp"].EffectiveVisible.Should().BeFalse();
        hiddenStates["badge"].EffectiveVisible.Should().BeFalse();
        hiddenStates["sub"].EffectiveVisible.Should().BeFalse();
    }

    [Fact]
    public void NodeTreePhysicsEngine_ShouldSimulateArticulatedChainsClothAndFloating()
    {
        var engine = new NodeTreePhysicsEngine();
        var chainTop = new AvatarNode { Id = "c1", Name = "Chain1", AnchorX = 0, AnchorY = 0 };
        chainTop.ApplyPreset(NodePreset.EarringJewelry);
        chainTop.BreezeStrength = 0;

        var chainBottom = new AvatarNode { Id = "c2", ParentNodeId = "c1", Name = "Chain2", AnchorX = 0, AnchorY = 60 };
        chainBottom.ApplyPreset(NodePreset.EarringJewelry);
        chainBottom.BreezeStrength = 0;

        var clothNode = new AvatarNode { Id = "cloth", Name = "Hair" };
        clothNode.ApplyPreset(NodePreset.LongHair);

        var floatNode = new AvatarNode { Id = "flt", Name = "Star", AnchorX = 50, AnchorY = -100 };
        floatNode.ApplyPreset(NodePreset.FloatingProp);

        var nodes = new[] { chainTop, chainBottom, clothNode, floatNode };

        engine.Step(nodes, "pose-1", 16, 0, 0);
        engine.ApplyGlobalImpulse(nodes, 300.0, -50.0);
        var s1 = engine.Step(nodes, "pose-1", 24, 100, 0);
        var s2 = engine.Step(nodes, "pose-1", 24, 0, 0);

        Math.Abs(s2["c1"].WorldRotationDegrees).Should().BeGreaterThan(0.5);
        Math.Abs(s2["c2"].WorldRotationDegrees).Should().BeGreaterThan(0.5);
        s2["cloth"].Solver.Should().NotBeNull();
        s2["flt"].WorldY.Should().NotBe(floatNode.AnchorY);

        engine.ResetNodeSolver("cloth", 120, 6);
        engine.Clear();
    }

    [Fact]
    public void AppSettings_NodeColorPalette_ShouldValidateNormalizeAndDeduplicateHexColors()
    {
        AppSettings.IsValidHexColor("#1C7293").Should().BeTrue();
        AppSettings.IsValidHexColor("#ff00aa").Should().BeTrue();
        AppSettings.IsValidHexColor("1C7293").Should().BeFalse();
        AppSettings.IsValidHexColor("#12345").Should().BeFalse();
        AppSettings.IsValidHexColor("#GGGGGG").Should().BeFalse();
        AppSettings.IsValidHexColor(null).Should().BeFalse();

        var settings = new AppSettings
        {
            NodeColorPalette = new List<string> { " #ff00aa ", "#FF00AA", "invalid", "#00ff00" }
        };
        settings.Normalize();

        settings.NodeColorPalette.Should().Equal("#FF00AA", "#00FF00");
        settings.Clone().NodeColorPalette.Should().Equal("#FF00AA", "#00FF00");

        // Empty list restores default palette
        settings.NodeColorPalette.Clear();
        settings.Normalize();
        settings.NodeColorPalette.Should().HaveCount(8);
    }

    [Fact]
    public void AvatarHistoryStack_ShouldUndoRedoCoalesceAndEnforceMaxCapacity()
    {
        var stack = new AvatarHistoryStack(maxCapacity: 4);
        var profile = AvatarProfile.CreateDefault();
        stack.Initialize(profile);

        stack.CanUndo.Should().BeFalse();
        stack.CanRedo.Should().BeFalse();

        // Identical state is ignored
        stack.RecordState(profile).Should().BeFalse();

        var t0 = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
        profile.Nodes.Add(new AvatarNode { Id = "n1", Name = "Node 1", ZIndex = 5 });
        stack.RecordState(profile, nowUtc: t0).Should().BeTrue();
        stack.CanUndo.Should().BeTrue();
        stack.UndoCount.Should().Be(1);

        // Coalesced rapid slider/drag updates within 450ms collapse into a single undo step
        profile.Nodes[0].AnchorX = 10;
        stack.RecordState(profile, coalesceKey: "drag-n1", nowUtc: t0.AddMilliseconds(50)).Should().BeTrue();
        profile.Nodes[0].AnchorX = 25;
        stack.RecordState(profile, coalesceKey: "drag-n1", nowUtc: t0.AddMilliseconds(150)).Should().BeTrue();
        profile.Nodes[0].AnchorX = 40;
        stack.RecordState(profile, coalesceKey: "drag-n1", nowUtc: t0.AddMilliseconds(250)).Should().BeTrue();

        // Only 2 undo steps total (Add Node + Coalesced Drag to 40)
        stack.UndoCount.Should().Be(2);

        // Undo drag -> AnchorX reverts to 0
        stack.TryUndo(out var afterUndoDrag).Should().BeTrue();
        afterUndoDrag!.Nodes.First(n => n.Id == "n1").AnchorX.Should().Be(0);
        stack.CanRedo.Should().BeTrue();
        stack.RedoCount.Should().Be(1);

        // Redo drag -> AnchorX returns to 40
        stack.TryRedo(out var afterRedoDrag).Should().BeTrue();
        afterRedoDrag!.Nodes.First(n => n.Id == "n1").AnchorX.Should().Be(40);
        stack.CanRedo.Should().BeFalse();

        // Undo twice -> back to initial BaseBody + Mouth nodes
        stack.TryUndo(out _).Should().BeTrue();
        stack.TryUndo(out var backToInitial).Should().BeTrue();
        backToInitial!.Nodes.Should().Contain(n => n.NodeType == AvatarNodeType.BaseBody);
        backToInitial.Nodes.Should().Contain(n => n.NodeType == AvatarNodeType.Mouth);
        backToInitial.Nodes.Should().NotContain(n => n.Id == "n1");
        stack.CanUndo.Should().BeFalse();
        stack.TryUndo(out _).Should().BeFalse();

        // Recording a new edit after Undo clears the Redo branch and enforces maxCapacity (4)
        for (int i = 1; i <= 6; i++)
        {
            profile.Name = $"V{i}";
            stack.RecordState(profile, nowUtc: t0.AddSeconds(i));
        }

        stack.CanRedo.Should().BeFalse();
        stack.UndoCount.Should().Be(3); // capacity 4 => max 3 undo steps
    }

    [Fact]
    public void NodeTreePhysicsEngine_ZeroDeltaStep_ShouldPreservePendulumAngleAndFloatingOffset()
    {
        var engine = new NodeTreePhysicsEngine();
        var pendulum = new AvatarNode
        {
            Id = "earring",
            Name = "Earring",
            NodeType = AvatarNodeType.SolidPendulum,
            BreezeStrength = 1.0,
            SpeechReaction = 0.0,
            ParentInertia = 0.0,
            Gravity = 980.0,
            Stiffness = 22.0,
            Damping = 0.92,
            MaxSwingDegrees = 60.0
        };
        var floater = new AvatarNode
        {
            Id = "halo",
            Name = "Halo",
            NodeType = AvatarNodeType.Floating,
            AnchorY = -100.0,
            FloatAmplitude = 12.0,
            FloatSpeed = 3.0
        };
        var nodes = new List<AvatarNode> { pendulum, floater };

        Dictionary<string, NodeWorldState> activeStates = new();
        for (int i = 0; i < 30; i++)
        {
            activeStates = engine.Step(nodes, "normal", 16.0, 0.0, 0.0);
        }

        double angleBeforeZeroStep = activeStates["earring"].WorldRotationDegrees;
        double floatYBeforeZeroStep = activeStates["halo"].WorldY;
        Math.Abs(angleBeforeZeroStep).Should().BeGreaterThan(0.1);
        Math.Abs(floatYBeforeZeroStep - (-100.0)).Should().BeGreaterThan(0.1);

        // Zero-delta re-evaluation (e.g. UI selection or property refresh) MUST NOT snap pendulum to 0° or floater to rest Y
        var zeroStates = engine.Step(nodes, "normal", 0.0, 0.0, 0.0);
        zeroStates["earring"].WorldRotationDegrees.Should().BeApproximately(angleBeforeZeroStep, 1e-6);
        zeroStates["earring"].LocalPhysicsAngleDegrees.Should().BeApproximately(activeStates["earring"].LocalPhysicsAngleDegrees, 1e-6);
        zeroStates["halo"].WorldY.Should().BeApproximately(floatYBeforeZeroStep, 1e-6);
    }
}
