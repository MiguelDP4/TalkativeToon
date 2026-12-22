using FluentAssertions;
using SkiaSharp;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Effects;

namespace TalkativeToon.Tests.Unit;

public sealed class DanglingPhysicsTests
{
    [Theory]
    [InlineData(DanglingPreset.EarringJewelry, DanglingPhysicsMode.Solid, DanglingLayerOrder.InFrontOfBody)]
    [InlineData(DanglingPreset.LongHair, DanglingPhysicsMode.Cloth, DanglingLayerOrder.BehindBody)]
    [InlineData(DanglingPreset.ClothScarf, DanglingPhysicsMode.Cloth, DanglingLayerOrder.InFrontOfBody)]
    [InlineData(DanglingPreset.RigidAccessory, DanglingPhysicsMode.Solid, DanglingLayerOrder.InFrontOfBody)]
    public void DanglingAccessory_ApplyPreset_ShouldConfigureModeAndLayer(
        DanglingPreset preset, DanglingPhysicsMode expectedMode, DanglingLayerOrder expectedLayer)
    {
        var acc = new DanglingAccessory { Name = "Test" };
        acc.ApplyPreset(preset);

        acc.PhysicsMode.Should().Be(expectedMode);
        acc.LayerOrder.Should().Be(expectedLayer);
        acc.Clone().Name.Should().Be("Test");
    }

    [Fact]
    public void Solver_SolidMode_ShouldSwingOnImpulseAndDampBackToCenter()
    {
        var acc = new DanglingAccessory();
        acc.ApplyPreset(DanglingPreset.EarringJewelry);
        acc.BreezeStrength = 0.0;

        var solver = new DanglingPhysicsSolver(chainLength: 100, segmentCount: 4);
        solver.ApplyImpulse(250.0, 0.0, DanglingPhysicsMode.Solid);
        solver.Step(32.0, 0.0, 0.0, acc);

        Math.Abs(solver.CurrentAngleDegrees).Should().BeGreaterThan(2.0);
        double peakAngle = Math.Abs(solver.CurrentAngleDegrees);

        // Step forward for ~4 seconds -> damping settles angle back near 0
        for (int i = 0; i < 240; i++)
            solver.Step(16.0, 0.0, 0.0, acc);

        Math.Abs(solver.CurrentAngleDegrees).Should().BeLessThan(peakAngle * 0.5);
    }

    [Fact]
    public void Solver_ClothMode_ShouldPinAnchorMaintainSegmentLengthAndBend()
    {
        var acc = new DanglingAccessory();
        acc.ApplyPreset(DanglingPreset.LongHair);
        acc.BreezeStrength = 0.0;

        var solver = new DanglingPhysicsSolver(chainLength: 120, segmentCount: 6);
        solver.ApplyImpulse(300.0, -50.0, DanglingPhysicsMode.Cloth);
        solver.Step(20.0, 200.0, 0.0, acc);

        // Node 0 must stay pinned at (0, 0)
        solver.Nodes[0].X.Should().Be(0.0);
        solver.Nodes[0].Y.Should().Be(0.0);

        // Tip must have moved laterally
        Math.Abs(solver.Nodes[^1].X).Should().BeGreaterThan(0.5);

        // Verify segment distance constraints hold tightly
        double expectedSegLen = 120.0 / 6.0;
        for (int i = 0; i < solver.SegmentCount; i++)
        {
            double dx = solver.Nodes[i + 1].X - solver.Nodes[i].X;
            double dy = solver.Nodes[i + 1].Y - solver.Nodes[i].Y;
            Math.Sqrt(dx * dx + dy * dy).Should().BeApproximately(expectedSegLen, 1.5);
        }

        solver.Reset();
        solver.Nodes[^1].X.Should().Be(0.0);
    }

    [Fact]
    public void MeshRenderer_ShouldRenderBothSolidAndClothModesWithVisiblePixels()
    {
        using var bmp = new SKBitmap(40, 100, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bmp))
            canvas.Clear(new SKColor(28, 114, 147, 255));

        var renderer = new DanglingMeshRenderer();
        var solver = new DanglingPhysicsSolver(100, 6);
        var clothAcc = new DanglingAccessory();
        clothAcc.ApplyPreset(DanglingPreset.LongHair);
        solver.ApplyImpulse(220, 0, DanglingPhysicsMode.Cloth);
        solver.Step(20, 100, 0, clothAcc);

        var clothFrame = renderer.Render(bmp, solver, DanglingPhysicsMode.Cloth);
        clothFrame.Width.Should().BeGreaterThan(40);
        clothFrame.Height.Should().BeGreaterThan(100);
        clothFrame.PixelsBgra8888.Any(b => b > 0).Should().BeTrue();

        var solidFrame = renderer.Render(bmp, solver, DanglingPhysicsMode.Solid);
        solidFrame.PixelsBgra8888.Any(b => b > 0).Should().BeTrue();
    }
}
