using TalkativeToon.Core.Models;

namespace TalkativeToon.Core.Services;

/// <summary>
/// Guarantees forward &amp; backward compatibility for AvatarProfile and .ttoon manifests
/// across schema versions (e.g. migrating v1 DanglingAccessories into v2 hierarchical Nodes).
/// </summary>
public static class AvatarProfileMigrator
{
    public const int CurrentSchemaVersion = 2;

    public static AvatarProfile MigrateToCurrent(AvatarProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        if (profile.SchemaVersion < 2)
        {
            if (profile.Nodes.Count == 0 && profile.DanglingAccessories.Count > 0)
            {
                foreach (var legacy in profile.DanglingAccessories)
                {
                    profile.Nodes.Add(AvatarNode.FromLegacyDangling(legacy));
                }
            }

            profile.SchemaVersion = CurrentSchemaVersion;
        }

        // Ensure every profile has a BaseBody node so the body is a first-class node anywhere in the tree
        var baseBody = profile.Nodes.FirstOrDefault(n => n.NodeType == AvatarNodeType.BaseBody);
        if (baseBody is null)
        {
            baseBody = AvatarNode.CreateBaseBody();
            profile.Nodes.Insert(0, baseBody);
        }

        // Ensure every profile has at least one Mouth node (default child of BaseBody, freely movable anywhere!)
        if (!profile.Nodes.Any(n => n.NodeType == AvatarNodeType.Mouth))
        {
            var defaultPose = profile.Poses.FirstOrDefault(p =>
                                  string.Equals(p.Id, profile.DefaultPoseId, StringComparison.OrdinalIgnoreCase))
                              ?? profile.Poses.FirstOrDefault();

            var mouth = AvatarNode.CreateMouth(parentNodeId: baseBody.Id);
            if (defaultPose is not null)
            {
                mouth.AnchorX = defaultPose.MouthTransform.OffsetX;
                mouth.AnchorY = defaultPose.MouthTransform.OffsetY;
                mouth.Scale = defaultPose.MouthTransform.ScaleX;
                mouth.RotationDegrees = defaultPose.MouthTransform.RotationDegrees;
            }

            foreach (var kv in profile.DefaultMouthPaths)
            {
                mouth.MouthPaths[kv.Key] = kv.Value;
            }

            profile.Nodes.Add(mouth);
        }

        SanitizeHierarchy(profile.Nodes);
        return profile;
    }

    /// <summary>
    /// Ensures no orphan parent references or parent-child cycles exist in the node tree.
    /// </summary>
    public static void SanitizeHierarchy(List<AvatarNode> nodes)
    {
        var byId = new Dictionary<string, AvatarNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node.Id))
                node.Id = Guid.NewGuid().ToString("N")[..8];
            byId[node.Id] = node;
        }

        foreach (var node in nodes)
        {
            if (string.IsNullOrWhiteSpace(node.ParentNodeId))
                continue;

            if (!byId.ContainsKey(node.ParentNodeId) ||
                string.Equals(node.ParentNodeId, node.Id, StringComparison.OrdinalIgnoreCase) ||
                WouldCreateCycle(nodes, node.Id, node.ParentNodeId))
            {
                node.ParentNodeId = null;
            }
        }
    }

    public static bool WouldCreateCycle(IEnumerable<AvatarNode> nodes, string nodeId, string? proposedParentId)
    {
        if (string.IsNullOrWhiteSpace(proposedParentId))
            return false;

        if (string.Equals(nodeId, proposedParentId, StringComparison.OrdinalIgnoreCase))
            return true;

        var map = nodes.ToDictionary(n => n.Id, n => n.ParentNodeId, StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { nodeId };
        var current = proposedParentId;

        while (!string.IsNullOrWhiteSpace(current))
        {
            if (!visited.Add(current))
                return true;

            map.TryGetValue(current, out current);
        }

        return false;
    }
}
