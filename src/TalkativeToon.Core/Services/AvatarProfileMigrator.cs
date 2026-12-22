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
        if (!profile.Nodes.Any(n => n.NodeType == AvatarNodeType.BaseBody))
        {
            profile.Nodes.Insert(0, AvatarNode.CreateBaseBody());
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
