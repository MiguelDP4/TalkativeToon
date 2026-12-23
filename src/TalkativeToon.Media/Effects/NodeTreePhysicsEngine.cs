using TalkativeToon.Core.Models;

namespace TalkativeToon.Media.Effects;

public sealed class NodeWorldState
{
    public string NodeId { get; init; } = string.Empty;
    public bool EffectiveVisible { get; set; } = true;
    public double WorldX { get; set; }
    public double WorldY { get; set; }
    public double WorldScale { get; set; } = 1.0;
    public double WorldRotationDegrees { get; set; }
    public double LocalPhysicsAngleDegrees { get; set; }
    public DanglingPhysicsSolver? Solver { get; set; }
}

/// <summary>
/// Hierarchical 2D scene-graph transform &amp; physics evaluator.
/// Computes parent -> child inherited position, scale, rotation, visibility,
/// articulated pendulum chains, Verlet cloth, and sinusoidal floating motion.
/// </summary>
public sealed class NodeTreePhysicsEngine
{
    private sealed class NodeRuntime
    {
        public DanglingPhysicsSolver Solver { get; } = new(120.0, 6);
        public double PrevWorldX { get; set; }
        public double PrevWorldY { get; set; }
        public double SmoothedCoupledAccelX { get; set; }
        public double SmoothedCoupledAccelY { get; set; }
        public bool HasPrevious { get; set; }
        public double FloatPhaseSeconds { get; set; }
    }

    private readonly Dictionary<string, NodeRuntime> _runtimes = new(StringComparer.OrdinalIgnoreCase);

    public void Clear() => _runtimes.Clear();

    public void ApplyGlobalImpulse(IEnumerable<AvatarNode> nodes, double impulseX, double impulseY)
    {
        foreach (var node in nodes)
        {
            if (!_runtimes.TryGetValue(node.Id, out var rt))
                continue;

            if (node.NodeType == AvatarNodeType.SolidPendulum)
                rt.Solver.ApplyImpulse(impulseX, impulseY, DanglingPhysicsMode.Solid);
            else if (node.NodeType == AvatarNodeType.Cloth)
                rt.Solver.ApplyImpulse(impulseX, impulseY, DanglingPhysicsMode.Cloth);
        }
    }

    public void ResetNodeSolver(string nodeId, double chainLength, int segmentCount)
    {
        if (!_runtimes.TryGetValue(nodeId, out var rt))
        {
            rt = new NodeRuntime();
            _runtimes[nodeId] = rt;
        }

        rt.Solver.InitializeChain(chainLength, segmentCount);
    }

    public Dictionary<string, NodeWorldState> Step(
        IReadOnlyList<AvatarNode> nodes,
        string? activePoseId,
        double deltaMs,
        double bodyAccelX,
        double bodyAccelY)
    {
        var results = new Dictionary<string, NodeWorldState>(StringComparer.OrdinalIgnoreCase);
        if (nodes.Count == 0)
            return results;

        // Build parent -> children lookup and walk top-down
        var byId = nodes.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);
        var childrenMap = new Dictionary<string, List<AvatarNode>>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<AvatarNode>();

        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node.ParentNodeId) || !byId.ContainsKey(node.ParentNodeId))
            {
                roots.Add(node);
            }
            else
            {
                if (!childrenMap.TryGetValue(node.ParentNodeId, out var list))
                {
                    list = new List<AvatarNode>();
                    childrenMap[node.ParentNodeId] = list;
                }

                list.Add(node);
            }
        }

        // Prune removed runtimes
        var stale = _runtimes.Keys.Where(k => !byId.ContainsKey(k)).ToList();
        foreach (var k in stale)
            _runtimes.Remove(k);

        var rootParent = new NodeWorldState
        {
            EffectiveVisible = true,
            WorldX = 0,
            WorldY = 0,
            WorldScale = 1.0,
            WorldRotationDegrees = 0
        };

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
        {
            EvaluateSubtree(root, rootParent, childrenMap, results, visited, activePoseId, deltaMs, bodyAccelX, bodyAccelY);
        }

        return results;
    }

    private void EvaluateSubtree(
        AvatarNode node,
        NodeWorldState parent,
        Dictionary<string, List<AvatarNode>> childrenMap,
        Dictionary<string, NodeWorldState> results,
        HashSet<string> visited,
        string? activePoseId,
        double deltaMs,
        double bodyAccelX,
        double bodyAccelY)
    {
        if (!visited.Add(node.Id))
            return;

        if (!_runtimes.TryGetValue(node.Id, out var rt))
        {
            rt = new NodeRuntime();
            rt.Solver.InitializeChain(120.0, Math.Clamp(node.SegmentCount, 3, 12));
            _runtimes[node.Id] = rt;
        }

        bool effectiveVisible = parent.EffectiveVisible && node.IsVisible && node.IsVisibleInPose(activePoseId);
        double worldScale = Math.Clamp(parent.WorldScale * Math.Clamp(node.Scale, 0.01, 20.0), 0.005, 50.0);

        // Rotate local anchor offset by parent's world rotation
        double parentRad = parent.WorldRotationDegrees * (Math.PI / 180.0);
        double cos = Math.Cos(parentRad);
        double sin = Math.Sin(parentRad);
        double scaledX = node.AnchorX * parent.WorldScale;
        double scaledY = node.AnchorY * parent.WorldScale;

        double worldX = parent.WorldX + (scaledX * cos - scaledY * sin);
        double worldY = parent.WorldY + (scaledX * sin + scaledY * cos);

        // Compute low-pass smoothed anchor inertia from parent motion (scaled by node.ParentInertia)
        double speechScale = Math.Clamp(node.SpeechReaction, 0.0, 3.0);
        double inertiaScale = Math.Clamp(node.ParentInertia, 0.0, 3.0);
        double coupledAccelX = bodyAccelX * speechScale;
        double coupledAccelY = bodyAccelY * speechScale;
        if (rt.HasPrevious && deltaMs > 0.0 && inertiaScale > 0.001)
        {
            double dtSec = Math.Max(deltaMs / 1000.0, 0.008);
            double velX = (worldX - rt.PrevWorldX) / dtSec;
            double velY = (worldY - rt.PrevWorldY) / dtSec;
            double rawCoupledX = Math.Clamp(-velX * 0.85 * inertiaScale, -280.0, 280.0);
            double rawCoupledY = Math.Clamp(-velY * 0.60 * inertiaScale, -220.0, 220.0);
            double alpha = 1.0 - Math.Exp(-dtSec / 0.06);
            rt.SmoothedCoupledAccelX += (rawCoupledX - rt.SmoothedCoupledAccelX) * alpha;
            rt.SmoothedCoupledAccelY += (rawCoupledY - rt.SmoothedCoupledAccelY) * alpha;
            coupledAccelX += rt.SmoothedCoupledAccelX;
            coupledAccelY += rt.SmoothedCoupledAccelY;
        }

        rt.PrevWorldX = worldX;
        rt.PrevWorldY = worldY;
        rt.HasPrevious = true;

        double localPhysicsAngle = 0.0;
        double dt = Math.Min(Math.Max(deltaMs, 0.0) / 1000.0, 0.033);

        if (effectiveVisible)
        {
            switch (node.NodeType)
            {
                case AvatarNodeType.Floating:
                    if (deltaMs > 0.0)
                        rt.FloatPhaseSeconds += dt * Math.Clamp(node.FloatSpeed, 0.1, 15.0);
                    worldY += Math.Sin(rt.FloatPhaseSeconds) * Math.Clamp(node.FloatAmplitude, 0.0, 120.0) * worldScale;
                    break;

                case AvatarNodeType.SolidPendulum:
                    if (deltaMs > 0.0)
                        rt.Solver.Step(deltaMs, coupledAccelX, coupledAccelY, ToTempConfig(node, DanglingPhysicsMode.Solid));
                    localPhysicsAngle = -rt.Solver.CurrentAngleDegrees;
                    break;

                case AvatarNodeType.Cloth:
                    if (deltaMs > 0.0)
                        rt.Solver.Step(deltaMs, coupledAccelX, coupledAccelY, ToTempConfig(node, DanglingPhysicsMode.Cloth));
                    // Cloth mesh already bends the pixels via Verlet; do NOT double-rotate the whole bitmap!
                    localPhysicsAngle = 0.0;
                    break;
            }
        }

        var state = new NodeWorldState
        {
            NodeId = node.Id,
            EffectiveVisible = effectiveVisible,
            WorldX = worldX,
            WorldY = worldY,
            WorldScale = worldScale,
            WorldRotationDegrees = parent.WorldRotationDegrees + node.RotationDegrees + localPhysicsAngle,
            LocalPhysicsAngleDegrees = localPhysicsAngle,
            Solver = node.NodeType is AvatarNodeType.SolidPendulum or AvatarNodeType.Cloth ? rt.Solver : null
        };

        results[node.Id] = state;

        if (childrenMap.TryGetValue(node.Id, out var children))
        {
            foreach (var child in children)
            {
                EvaluateSubtree(child, state, childrenMap, results, visited, activePoseId, deltaMs, bodyAccelX, bodyAccelY);
            }
        }
    }

    private static DanglingAccessory ToTempConfig(AvatarNode node, DanglingPhysicsMode mode) => new()
    {
        PhysicsMode = mode,
        Gravity = node.Gravity,
        Stiffness = node.Stiffness,
        Damping = node.Damping,
        BreezeStrength = node.BreezeStrength,
        MaxSwingDegrees = node.MaxSwingDegrees,
        SegmentCount = node.SegmentCount
    };
}
