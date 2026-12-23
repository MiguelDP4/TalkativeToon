namespace TalkativeToon.Core.Models;

/// <summary>
/// Generic hierarchical scene-graph node attached to the character body or to another AvatarNode.
/// Supports Groups, Static stickers/badges, Solid Pendulums, Cloth Verlet chains, articulated Chains,
/// and Floating props with full parent->child transform and visibility inheritance.
/// </summary>
public sealed class AvatarNode
{
    public const string DefaultColorHex = "#1C7293";
    public const string DefaultBaseBodyId = "base_body";
    public const string DefaultMouthId = "mouth";
    public const string DefaultMouthColorHex = "#10B981";

    public static AvatarNode CreateBaseBody(string name = "Cuerpo Base") => new()
    {
        Id = DefaultBaseBodyId,
        ParentNodeId = null,
        Name = name,
        NodeType = AvatarNodeType.BaseBody,
        IsVisible = true,
        ColorHex = DefaultColorHex,
        ZIndex = 0,
        AnchorX = 0,
        AnchorY = 0,
        Scale = 1.0,
        RotationDegrees = 0,
        PivotX = 0.5,
        PivotY = 0.5
    };

    public static AvatarNode CreateMouth(string? parentNodeId = null, string name = "Boca (Fonemas)", string? id = null) => new()
    {
        Id = string.IsNullOrWhiteSpace(id) ? DefaultMouthId : id,
        ParentNodeId = parentNodeId,
        Name = name,
        NodeType = AvatarNodeType.Mouth,
        IsVisible = true,
        ColorHex = DefaultMouthColorHex,
        ZIndex = 10,
        AnchorX = 0,
        AnchorY = 48,
        Scale = 1.0,
        RotationDegrees = 0,
        PivotX = 0.5,
        PivotY = 0.5
    };

    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string? ParentNodeId { get; set; }
    public string Name { get; set; } = "Node";
    public AvatarNodeType NodeType { get; set; } = AvatarNodeType.Static;
    public string ImagePath { get; set; } = string.Empty;

    public bool IsVisible { get; set; } = true;
    public string ColorHex { get; set; } = DefaultColorHex;
    public int ZIndex { get; set; } = 5; // Body = 0, Mouth = 10

    // Local transform relative to parent (Body root or parent node)
    public double AnchorX { get; set; }
    public double AnchorY { get; set; }
    public double Scale { get; set; } = 1.0;
    public double RotationDegrees { get; set; }

    /// <summary>
    /// Normalized pivot point (0.0 to 1.0) around which the node rotates, swings, and scales.
    /// Default (0.5, 0.0) = top-center for hanging accessories; (0.5, 0.5) = center for BaseBody/Mouth.
    /// </summary>
    public double PivotX { get; set; } = 0.5;
    public double PivotY { get; set; } = 0.0;

    // Empty = visible in all poses; non-empty = visible only when active pose is in this list
    public List<string> VisiblePoseIds { get; set; } = new();

    // Physics parameters (used by SolidPendulum, Cloth, and Floating)
    public double Gravity { get; set; } = 980.0;
    public double Stiffness { get; set; } = 22.0;
    public double Damping { get; set; } = 0.92;
    public double BreezeStrength { get; set; } = 0.25;
    public double SpeechReaction { get; set; } = 0.6;
    public double ParentInertia { get; set; } = 0.8;
    public double MaxSwingDegrees { get; set; } = 45.0;
    public int SegmentCount { get; set; } = 6;
    public double FloatAmplitude { get; set; } = 8.0;
    public double FloatSpeed { get; set; } = 2.0;

    /// <summary>
    /// Per-node phoneme-to-sprite map for Mouth nodes (enables multiple independent mouths!).
    /// </summary>
    public Dictionary<string, string> MouthPaths { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsVisibleInPose(string? poseId)
    {
        if (VisiblePoseIds.Count == 0 || string.IsNullOrWhiteSpace(poseId))
            return true;

        return VisiblePoseIds.Any(id => string.Equals(id, poseId, StringComparison.OrdinalIgnoreCase));
    }

    public void ApplyPreset(NodePreset preset)
    {
        switch (preset)
        {
            case NodePreset.StaticBadge:
                NodeType = AvatarNodeType.Static;
                ZIndex = 5;
                Gravity = 980.0;
                Stiffness = 22.0;
                Damping = 0.92;
                BreezeStrength = 0.0;
                break;

            case NodePreset.EarringJewelry:
                NodeType = AvatarNodeType.SolidPendulum;
                ZIndex = 5;
                Gravity = 1150.0;
                Stiffness = 28.0;
                Damping = 0.93;
                BreezeStrength = 0.15;
                SegmentCount = 3;
                break;

            case NodePreset.LongHair:
                NodeType = AvatarNodeType.Cloth;
                ZIndex = -10;
                Gravity = 920.0;
                Stiffness = 18.0;
                Damping = 0.91;
                BreezeStrength = 0.35;
                SegmentCount = 6;
                break;

            case NodePreset.ClothScarf:
                NodeType = AvatarNodeType.Cloth;
                ZIndex = 5;
                Gravity = 780.0;
                Stiffness = 14.0;
                Damping = 0.88;
                BreezeStrength = 0.45;
                SegmentCount = 7;
                break;

            case NodePreset.FloatingProp:
                NodeType = AvatarNodeType.Floating;
                ZIndex = 15;
                FloatAmplitude = 10.0;
                FloatSpeed = 2.2;
                BreezeStrength = 0.1;
                break;
        }
    }

    public AvatarNode Clone() => new()
    {
        Id = Id,
        ParentNodeId = ParentNodeId,
        Name = Name,
        NodeType = NodeType,
        ImagePath = ImagePath,
        IsVisible = IsVisible,
        ColorHex = ColorHex,
        ZIndex = ZIndex,
        AnchorX = AnchorX,
        AnchorY = AnchorY,
        Scale = Scale,
        RotationDegrees = RotationDegrees,
        PivotX = PivotX,
        PivotY = PivotY,
        VisiblePoseIds = new List<string>(VisiblePoseIds),
        Gravity = Gravity,
        Stiffness = Stiffness,
        Damping = Damping,
        BreezeStrength = BreezeStrength,
        SpeechReaction = SpeechReaction,
        ParentInertia = ParentInertia,
        MaxSwingDegrees = MaxSwingDegrees,
        SegmentCount = SegmentCount,
        FloatAmplitude = FloatAmplitude,
        FloatSpeed = FloatSpeed,
        MouthPaths = new Dictionary<string, string>(MouthPaths, StringComparer.OrdinalIgnoreCase)
    };

    public static AvatarNode FromLegacyDangling(DanglingAccessory legacy)
    {
        ArgumentNullException.ThrowIfNull(legacy);
        return new AvatarNode
        {
            Id = string.IsNullOrWhiteSpace(legacy.Id) ? Guid.NewGuid().ToString("N")[..8] : legacy.Id,
            ParentNodeId = null,
            Name = legacy.Name,
            NodeType = legacy.PhysicsMode == DanglingPhysicsMode.Cloth
                ? AvatarNodeType.Cloth
                : AvatarNodeType.SolidPendulum,
            ImagePath = legacy.ImagePath,
            IsVisible = legacy.Enabled,
            ColorHex = DefaultColorHex,
            ZIndex = legacy.LayerOrder == DanglingLayerOrder.BehindBody ? -10 : 5,
            AnchorX = legacy.AnchorX,
            AnchorY = legacy.AnchorY,
            Scale = legacy.Scale,
            Gravity = legacy.Gravity,
            Stiffness = legacy.Stiffness,
            Damping = legacy.Damping,
            BreezeStrength = legacy.BreezeStrength,
            SegmentCount = legacy.SegmentCount
        };
    }
}
