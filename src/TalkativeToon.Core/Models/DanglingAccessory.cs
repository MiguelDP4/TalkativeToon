namespace TalkativeToon.Core.Models;

/// <summary>
/// Represents a hanging/dangling accessory (hair strand, earring, scarf, ribbon, etc.)
/// anchored to the character body with either Solid (rigid pendulum) or Cloth (Verlet chain) 2D physics.
/// </summary>
public sealed class DanglingAccessory
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Accessory";
    public string ImagePath { get; set; } = string.Empty;
    public DanglingPhysicsMode PhysicsMode { get; set; } = DanglingPhysicsMode.Solid;
    public DanglingLayerOrder LayerOrder { get; set; } = DanglingLayerOrder.InFrontOfBody;

    public double AnchorX { get; set; }
    public double AnchorY { get; set; } = -40.0;
    public double Scale { get; set; } = 1.0;

    // Physics tuning (defaults tuned for lively, natural motion)
    public double Gravity { get; set; } = 980.0;
    public double Stiffness { get; set; } = 22.0;
    public double Damping { get; set; } = 0.92;
    public double BreezeStrength { get; set; } = 0.25;
    public double MaxSwingDegrees { get; set; } = 66.0;
    public int SegmentCount { get; set; } = 6;
    public bool Enabled { get; set; } = true;

    public void ApplyPreset(DanglingPreset preset)
    {
        switch (preset)
        {
            case DanglingPreset.EarringJewelry:
                PhysicsMode = DanglingPhysicsMode.Solid;
                LayerOrder = DanglingLayerOrder.InFrontOfBody;
                Gravity = 1150.0;
                Stiffness = 28.0;
                Damping = 0.93;
                BreezeStrength = 0.15;
                SegmentCount = 1;
                break;

            case DanglingPreset.LongHair:
                PhysicsMode = DanglingPhysicsMode.Cloth;
                LayerOrder = DanglingLayerOrder.BehindBody;
                Gravity = 920.0;
                Stiffness = 18.0;
                Damping = 0.91;
                BreezeStrength = 0.35;
                SegmentCount = 6;
                break;

            case DanglingPreset.ClothScarf:
                PhysicsMode = DanglingPhysicsMode.Cloth;
                LayerOrder = DanglingLayerOrder.InFrontOfBody;
                Gravity = 780.0;
                Stiffness = 14.0;
                Damping = 0.88;
                BreezeStrength = 0.45;
                SegmentCount = 7;
                break;

            case DanglingPreset.RigidAccessory:
                PhysicsMode = DanglingPhysicsMode.Solid;
                LayerOrder = DanglingLayerOrder.InFrontOfBody;
                Gravity = 1300.0;
                Stiffness = 42.0;
                Damping = 0.86;
                BreezeStrength = 0.08;
                SegmentCount = 1;
                break;
        }
    }

    public DanglingAccessory Clone() => new()
    {
        Id = Id,
        Name = Name,
        ImagePath = ImagePath,
        PhysicsMode = PhysicsMode,
        LayerOrder = LayerOrder,
        AnchorX = AnchorX,
        AnchorY = AnchorY,
        Scale = Scale,
        Gravity = Gravity,
        Stiffness = Stiffness,
        Damping = Damping,
        BreezeStrength = BreezeStrength,
        SegmentCount = SegmentCount,
        Enabled = Enabled
    };
}
