using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TalkativeToon.Core.Models;
using TalkativeToon.Core.Services;
using TalkativeToon.Media.Effects;

namespace TalkativeToon.App.ViewModels;

public enum EditorSelectionKind
{
    Body = 0,
    Mouth = 1,
    Node = 2
}

public enum TreeDropPosition
{
    Above = 0,
    Inside = 1,
    Below = 2
}

public sealed partial class MainWindowViewModel
{
    private readonly NodeTreePhysicsEngine _nodePhysicsEngine = new();
    private readonly HashSet<string> _collapsedNodeIds = new(StringComparer.OrdinalIgnoreCase);
    private bool _isSyncingColorPicker;
    private string? _editingPaletteHex;

    public ObservableCollection<AvatarNodeItemViewModel> AvatarNodes { get; } = new();
    public ObservableCollection<SceneTreeEntryViewModel> SceneTreeEntries { get; } = new();
    public ObservableCollection<AvatarNodeItemViewModel> RenderOrderedNodes { get; } = new();
    public ObservableCollection<PaletteColorItemViewModel> NodeColorPalette { get; } = new();
    public ObservableCollection<ParentNodeOption> AvailableParentOptions { get; } = new();

    [ObservableProperty]
    private bool _isBodyExpanded = true;

    [ObservableProperty]
    private bool _isBodyDropInside;

    public string BodyExpandIcon => IsBodyExpanded ? "▾" : "▸";

    partial void OnIsBodyExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(BodyExpandIcon));
        RebuildSceneTreeEntries();
    }

    [ObservableProperty]
    private EditorSelectionKind _editorSelection = EditorSelectionKind.Body;

    [ObservableProperty]
    private AvatarNodeItemViewModel? _selectedNode;

    [ObservableProperty]
    private ParentNodeOption? _selectedParentOption;

    [ObservableProperty]
    private bool _isColorPickerOpen;

    [ObservableProperty]
    private string _colorPickerHex = "#1C7293";

    [ObservableProperty]
    private int _colorPickerR = 28;

    [ObservableProperty]
    private int _colorPickerG = 114;

    [ObservableProperty]
    private int _colorPickerB = 147;

    [ObservableProperty]
    private double _selectedAnchorWorldX;

    [ObservableProperty]
    private double _selectedAnchorWorldY;

    public bool IsBodySelected => EditorSelection == EditorSelectionKind.Body;
    public bool IsMouthSelected => EditorSelection == EditorSelectionKind.Mouth;
    public bool IsNodeSelected => EditorSelection == EditorSelectionKind.Node && SelectedNode is not null;
    public bool IsBaseBodySelected => IsNodeSelected && SelectedNode is { IsBaseBody: true };
    public bool IsMouthNodeSelected => IsNodeSelected && SelectedNode is { IsMouthNode: true };
    public bool IsBodyInspectorVisible => IsBodySelected || IsBaseBodySelected;
    public bool IsMouthInspectorVisible => IsMouthSelected || IsMouthNodeSelected;
    public bool ShowSelectedAnchorMarker => IsNodeSelected && SelectedNode is { EffectiveVisible: true };
    public bool HasSelectedNode => SelectedNode is not null;
    public bool CanDeleteSelectedPaletteColor => NodeColorPalette.Count > 1;

    public IBrush ColorPickerPreviewBrush => Color.TryParse(ColorPickerHex, out var c)
        ? new SolidColorBrush(c)
        : new SolidColorBrush(Color.FromRgb((byte)ColorPickerR, (byte)ColorPickerG, (byte)ColorPickerB));

    private void LoadNodeColorPalette(IEnumerable<string> paletteColors)
    {
        NodeColorPalette.Clear();
        foreach (var hex in paletteColors)
        {
            if (AppSettings.IsValidHexColor(hex))
                NodeColorPalette.Add(new PaletteColorItemViewModel(hex.Trim().ToUpperInvariant()));
        }

        if (NodeColorPalette.Count == 0)
        {
            foreach (var def in AppSettings.CreateDefaultNodeColorPalette())
                NodeColorPalette.Add(new PaletteColorItemViewModel(def));
        }

        RefreshPaletteSelection();
        OnPropertyChanged(nameof(CanDeleteSelectedPaletteColor));
    }

    private void PersistNodeColorPalette()
    {
        var list = NodeColorPalette.Select(p => p.Hex).ToList();
        _settingsService.Update(s => s.NodeColorPalette = list);
        OnPropertyChanged(nameof(CanDeleteSelectedPaletteColor));
    }

    private void RefreshPaletteSelection()
    {
        var activeHex = SelectedNode?.ColorHex;
        foreach (var item in NodeColorPalette)
        {
            item.IsSelected = !string.IsNullOrWhiteSpace(activeHex) &&
                              string.Equals(item.Hex, activeHex, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void RebuildAvatarNodes()
    {
        var previousSelectedId = SelectedNode?.Id;

        foreach (var existing in AvatarNodes)
        {
            existing.PropertyChanged -= OnAvatarNodeItemPropertyChanged;
            existing.Dispose();
        }

        AvatarNodes.Clear();
        AvatarProfileMigrator.MigrateToCurrent(_avatarProfile);

        // Build depth-first indented tree order (parents always before children)
        var byId = _avatarProfile.Nodes.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);
        var childrenMap = new Dictionary<string, List<AvatarNode>>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<AvatarNode>();

        foreach (var node in _avatarProfile.Nodes)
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

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void AddSubtree(AvatarNode node, int depth)
        {
            if (!visited.Add(node.Id))
                return;

            var vm = new AvatarNodeItemViewModel(node, depth);
            vm.IsExpanded = !_collapsedNodeIds.Contains(node.Id);
            vm.OnlyInActivePose = node.VisiblePoseIds.Count > 0;
            vm.PropertyChanged += OnAvatarNodeItemPropertyChanged;
            AvatarNodes.Add(vm);

            if (childrenMap.TryGetValue(node.Id, out var kids))
            {
                foreach (var kid in kids)
                    AddSubtree(kid, depth + 1);
            }
        }

        foreach (var root in roots)
            AddSubtree(root, 0);

        if (!string.IsNullOrWhiteSpace(previousSelectedId))
        {
            SelectedNode = AvatarNodes.FirstOrDefault(n =>
                string.Equals(n.Id, previousSelectedId, StringComparison.OrdinalIgnoreCase));
        }

        if (EditorSelection == EditorSelectionKind.Node && SelectedNode is null)
        {
            EditorSelection = EditorSelectionKind.Body;
        }

        RefreshNodeSelectionFlags();
        RebuildParentOptions();
        RebuildSceneTreeEntries();
        SyncAllMouthNodeBitmaps(_activePhonemeId, ActivePreviewPhoneme);
        EvaluateAvatarNodes(0, 0, 0);
    }

    private void RebuildSceneTreeEntries()
    {
        SceneTreeEntries.Clear();
        RenderOrderedNodes.Clear();

        var vmById = AvatarNodes.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);
        var childrenMap = new Dictionary<string, List<AvatarNodeItemViewModel>>(StringComparer.OrdinalIgnoreCase);
        var rootNodes = new List<AvatarNodeItemViewModel>();

        foreach (var node in AvatarNodes)
        {
            if (string.IsNullOrWhiteSpace(node.ParentNodeId) || !vmById.ContainsKey(node.ParentNodeId))
            {
                rootNodes.Add(node);
            }
            else
            {
                if (!childrenMap.TryGetValue(node.ParentNodeId, out var list))
                {
                    list = new List<AvatarNodeItemViewModel>();
                    childrenMap[node.ParentNodeId] = list;
                }

                list.Add(node);
            }
        }

        // Render order: ascending ZIndex (back-most drawn first, front-most drawn on top)
        // Tie-breaker: BaseBody first, then regular nodes, then Mouth nodes on top
        foreach (var node in AvatarNodes
                     .OrderBy(n => n.ZIndex)
                     .ThenBy(n => n.IsBaseBody ? 0 : n.IsMouthNode ? 2 : 1))
        {
            RenderOrderedNodes.Add(node);
        }

        if (!IsBodyExpanded)
            return;

        // Pure node tree: EVERY node (BaseBody, Mouth, Groups, Image/Physics nodes) lives here, sorted Z descending
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void AddSubtreeDesc(AvatarNodeItemViewModel node, int depth)
        {
            if (!visited.Add(node.Id))
                return;

            bool hasKids = childrenMap.TryGetValue(node.Id, out var kids) && kids.Count > 0;
            SceneTreeEntries.Add(new SceneTreeEntryViewModel(node, depth, hasKids));
            if (hasKids && node.IsExpanded)
            {
                foreach (var kid in kids!.OrderByDescending(k => k.ZIndex))
                    AddSubtreeDesc(kid, depth + 1);
            }
        }

        foreach (var rn in rootNodes.OrderByDescending(x => x.ZIndex))
        {
            AddSubtreeDesc(rn, 0);
        }
    }

    private void SyncAllMouthNodeBitmaps(string phonemeId, string phonemeName)
    {
        foreach (var node in AvatarNodes)
        {
            if (node.IsMouthNode)
                node.ResolveNodeMouthBitmap(phonemeId, phonemeName, _activePose, _avatarProfile);
        }
    }

    private void RebuildParentOptions()
    {
        AvailableParentOptions.Clear();
        AvailableParentOptions.Add(new ParentNodeOption(null, Loc["Nodes.SceneRootLabel"]));

        if (SelectedNode is null)
        {
            SelectedParentOption = AvailableParentOptions[0];
            return;
        }

        foreach (var candidate in AvatarNodes)
        {
            if (AvatarProfileMigrator.WouldCreateCycle(_avatarProfile.Nodes, SelectedNode.Id, candidate.Id))
                continue;

            var prefix = new string(' ', candidate.Depth * 2);
            AvailableParentOptions.Add(new ParentNodeOption(candidate.Id, $"{prefix}{candidate.TypeIcon} {candidate.Name}"));
        }

        SelectedParentOption = AvailableParentOptions.FirstOrDefault(o =>
            string.Equals(o.NodeId, SelectedNode.ParentNodeId, StringComparison.OrdinalIgnoreCase))
            ?? AvailableParentOptions[0];
    }

    private void RefreshNodeSelectionFlags()
    {
        foreach (var node in AvatarNodes)
        {
            node.IsSelected = EditorSelection == EditorSelectionKind.Node &&
                              SelectedNode is not null &&
                              string.Equals(node.Id, SelectedNode.Id, StringComparison.OrdinalIgnoreCase);
        }

        OnPropertyChanged(nameof(IsBodySelected));
        OnPropertyChanged(nameof(IsMouthSelected));
        OnPropertyChanged(nameof(IsNodeSelected));
        OnPropertyChanged(nameof(IsBaseBodySelected));
        OnPropertyChanged(nameof(IsMouthNodeSelected));
        OnPropertyChanged(nameof(IsBodyInspectorVisible));
        OnPropertyChanged(nameof(IsMouthInspectorVisible));
        OnPropertyChanged(nameof(HasSelectedNode));
        OnPropertyChanged(nameof(ShowSelectedAnchorMarker));
        RefreshPaletteSelection();
    }

    private void EvaluateAvatarNodes(double deltaMs, double accelX, double accelY)
    {
        if (AvatarNodes.Count == 0)
            return;

        var states = _nodePhysicsEngine.Step(_avatarProfile.Nodes, _activePose?.Id, deltaMs, accelX, accelY);
        foreach (var nodeVm in AvatarNodes)
        {
            if (states.TryGetValue(nodeVm.Id, out var state))
            {
                nodeVm.ApplyWorldState(state);
            }
        }

        if (SelectedNode is not null && states.TryGetValue(SelectedNode.Id, out var selState))
        {
            // Every node uses a true 0x0 pivot Canvas, so (WorldX, WorldY) is ALWAYS the exact visual anchor point.
            SelectedAnchorWorldX = selState.WorldX;
            SelectedAnchorWorldY = selState.WorldY;
        }

        OnPropertyChanged(nameof(ShowSelectedAnchorMarker));
    }

    private void OnAvatarNodeItemPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not AvatarNodeItemViewModel nodeVm)
            return;

        if (e.PropertyName is nameof(AvatarNodeItemViewModel.EffectiveVisible)
            or nameof(AvatarNodeItemViewModel.WorldX)
            or nameof(AvatarNodeItemViewModel.WorldY)
            or nameof(AvatarNodeItemViewModel.WorldScale)
            or nameof(AvatarNodeItemViewModel.WorldRotationDegrees)
            or nameof(AvatarNodeItemViewModel.LivePhysicsAngleDegrees)
            or nameof(AvatarNodeItemViewModel.LivePhysicsAngleText)
            or nameof(AvatarNodeItemViewModel.ClothBitmap)
            or nameof(AvatarNodeItemViewModel.ClothCanvasLeft)
            or nameof(AvatarNodeItemViewModel.ClothCanvasTop)
            or nameof(AvatarNodeItemViewModel.ImageCanvasLeft)
            or nameof(AvatarNodeItemViewModel.ImageCanvasTop)
            or nameof(AvatarNodeItemViewModel.BaseBodyCanvasLeft)
            or nameof(AvatarNodeItemViewModel.BaseBodyCanvasTop)
            or nameof(AvatarNodeItemViewModel.MouthCanvasLeft)
            or nameof(AvatarNodeItemViewModel.MouthCanvasTop)
            or nameof(AvatarNodeItemViewModel.PivotX)
            or nameof(AvatarNodeItemViewModel.PivotY)
            or nameof(AvatarNodeItemViewModel.Bitmap)
            or nameof(AvatarNodeItemViewModel.CurrentMouthBitmap)
            or nameof(AvatarNodeItemViewModel.HasCustomNodeMouth)
            or nameof(AvatarNodeItemViewModel.ActiveMouthPhoneme)
            or nameof(AvatarNodeItemViewModel.RenderBehindBody)
            or nameof(AvatarNodeItemViewModel.RenderFrontOfBody)
            or nameof(AvatarNodeItemViewModel.RenderBelowMouth)
            or nameof(AvatarNodeItemViewModel.RenderAboveMouth)
            or nameof(AvatarNodeItemViewModel.RenderInCanvas)
            or nameof(AvatarNodeItemViewModel.EyeLabel)
            or nameof(AvatarNodeItemViewModel.RowOpacity)
            or nameof(AvatarNodeItemViewModel.ColorTagBrush)
            or nameof(AvatarNodeItemViewModel.TypeIcon)
            or nameof(AvatarNodeItemViewModel.TreeIndent)
            or nameof(AvatarNodeItemViewModel.NodeTypeIndex)
            or nameof(AvatarNodeItemViewModel.IsGroup)
            or nameof(AvatarNodeItemViewModel.IsBaseBody)
            or nameof(AvatarNodeItemViewModel.IsMouthNode)
            or nameof(AvatarNodeItemViewModel.IsImageNode)
            or nameof(AvatarNodeItemViewModel.IsClothMode)
            or nameof(AvatarNodeItemViewModel.IsNonClothImage)
            or nameof(AvatarNodeItemViewModel.IsPhysicsNode)
            or nameof(AvatarNodeItemViewModel.IsFloatingNode)
            or nameof(AvatarNodeItemViewModel.DisplayWidth)
            or nameof(AvatarNodeItemViewModel.DisplayHeight)
            or nameof(AvatarNodeItemViewModel.ImageFileSummary)
            or nameof(AvatarNodeItemViewModel.IsSelected)
            or nameof(AvatarNodeItemViewModel.IsExpanded))
        {
            return;
        }

        if (e.PropertyName == nameof(AvatarNodeItemViewModel.OnlyInActivePose))
        {
            nodeVm.Model.VisiblePoseIds.Clear();
            if (nodeVm.OnlyInActivePose && _activePose is not null)
            {
                nodeVm.Model.VisiblePoseIds.Add(_activePose.Id);
            }
        }
        else if (e.PropertyName == nameof(AvatarNodeItemViewModel.SegmentCount))
        {
            _nodePhysicsEngine.ResetNodeSolver(nodeVm.Id, 120.0, nodeVm.SegmentCount);
        }
        if (e.PropertyName is nameof(AvatarNodeItemViewModel.ZIndex) or nameof(AvatarNodeItemViewModel.NodeType))
        {
            RebuildSceneTreeEntries();
            OnPropertyChanged(nameof(IsBaseBodySelected));
            OnPropertyChanged(nameof(IsMouthNodeSelected));
            OnPropertyChanged(nameof(IsBodyInspectorVisible));
            OnPropertyChanged(nameof(IsMouthInspectorVisible));
            if (nodeVm.IsMouthNode)
            {
                SyncAllMouthNodeBitmaps(_activePhonemeId, ActivePreviewPhoneme);
                RebuildMouthSlots();
            }
        }

        EvaluateAvatarNodes(0, 0, 0);
        string? coalesceKey = e.PropertyName is nameof(AvatarNodeItemViewModel.AnchorX)
            or nameof(AvatarNodeItemViewModel.AnchorY)
            or nameof(AvatarNodeItemViewModel.Scale)
            or nameof(AvatarNodeItemViewModel.RotationDegrees)
            or nameof(AvatarNodeItemViewModel.PivotXPercent)
            or nameof(AvatarNodeItemViewModel.PivotYPercent)
            or nameof(AvatarNodeItemViewModel.Gravity)
            or nameof(AvatarNodeItemViewModel.Stiffness)
            or nameof(AvatarNodeItemViewModel.Damping)
            or nameof(AvatarNodeItemViewModel.BreezeStrength)
            or nameof(AvatarNodeItemViewModel.SpeechReaction)
            or nameof(AvatarNodeItemViewModel.ParentInertia)
            or nameof(AvatarNodeItemViewModel.MaxSwingDegrees)
            or nameof(AvatarNodeItemViewModel.FloatAmplitude)
            or nameof(AvatarNodeItemViewModel.FloatSpeed)
            ? $"node:{nodeVm.Id}:{e.PropertyName}"
            : null;
        SaveAvatarProfile(coalesceKey);
    }

    partial void OnEditorSelectionChanged(EditorSelectionKind value) => RefreshNodeSelectionFlags();

    partial void OnSelectedNodeChanged(AvatarNodeItemViewModel? value)
    {
        if (value is not null)
        {
            EditorSelection = EditorSelectionKind.Node;
        }

        RefreshNodeSelectionFlags();
        RebuildParentOptions();
        RebuildMouthSlots();
        EvaluateAvatarNodes(0, 0, 0);
    }

    partial void OnSelectedParentOptionChanged(ParentNodeOption? value)
    {
        if (SelectedNode is null || value is null)
            return;

        if (string.Equals(SelectedNode.Model.ParentNodeId, value.NodeId, StringComparison.OrdinalIgnoreCase))
            return;

        SetSelectedNodeParent(value.NodeId);
    }

    private void ConvertTransformForNewParent(AvatarNode node, string? newParentId)
    {
        if (string.Equals(node.ParentNodeId, newParentId, StringComparison.OrdinalIgnoreCase))
            return;

        // Evaluate current world transforms before changing parent
        var states = _nodePhysicsEngine.Step(_avatarProfile.Nodes, _activePose?.Id, 0, 0, 0);
        if (!states.TryGetValue(node.Id, out var oldWorld))
            return;

        double parentX = 0.0;
        double parentY = 0.0;
        double parentScale = 1.0;
        double parentRot = 0.0;

        if (!string.IsNullOrWhiteSpace(newParentId) && states.TryGetValue(newParentId, out var parentWorld))
        {
            parentX = parentWorld.WorldX;
            parentY = parentWorld.WorldY;
            parentScale = Math.Max(0.05, parentWorld.WorldScale);
            parentRot = parentWorld.WorldRotationDegrees;
        }

        double dx = oldWorld.WorldX - parentX;
        double dy = oldWorld.WorldY - parentY;
        double rad = -parentRot * (Math.PI / 180.0);
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        double invScale = 1.0 / parentScale;

        node.AnchorX = Math.Clamp(Math.Round((dx * cos - dy * sin) * invScale, 1), -5000, 5000);
        node.AnchorY = Math.Clamp(Math.Round((dx * sin + dy * cos) * invScale, 1), -5000, 5000);
        node.Scale = Math.Clamp(Math.Round(oldWorld.WorldScale * invScale, 2), 0.01, 20.0);
        node.RotationDegrees = Math.Clamp(Math.Round(oldWorld.WorldRotationDegrees - parentRot, 1), -360, 360);
    }

    public bool SetSelectedNodeParent(string? newParentId)
    {
        if (SelectedNode is null)
            return false;

        if (AvatarProfileMigrator.WouldCreateCycle(_avatarProfile.Nodes, SelectedNode.Id, newParentId))
            return false;

        ConvertTransformForNewParent(SelectedNode.Model, newParentId);
        SelectedNode.Model.ParentNodeId = newParentId;
        SaveAvatarProfile();
        RebuildAvatarNodes();
        return true;
    }

    [RelayCommand]
    private void SelectBodyInspector()
    {
        SelectedNode = null;
        EditorSelection = EditorSelectionKind.Body;
    }

    [RelayCommand]
    private void SelectMouthInspector()
    {
        SelectedNode = null;
        EditorSelection = EditorSelectionKind.Mouth;
    }

    [RelayCommand]
    private void ToggleBodyExpanded()
    {
        IsBodyExpanded = !IsBodyExpanded;
    }

    [RelayCommand]
    private void ToggleNodeExpanded(string nodeId)
    {
        var found = AvatarNodes.FirstOrDefault(n => string.Equals(n.Id, nodeId, StringComparison.OrdinalIgnoreCase));
        if (found is null)
            return;

        found.IsExpanded = !found.IsExpanded;
        if (found.IsExpanded)
            _collapsedNodeIds.Remove(found.Id);
        else
            _collapsedNodeIds.Add(found.Id);

        RebuildSceneTreeEntries();
    }

    public void ClearAllTreeDropIndicators()
    {
        IsBodyDropInside = false;
        foreach (var entry in SceneTreeEntries)
            entry.ClearDropIndicators();
    }

    /// <summary>
    /// Reorders a dragged node relative to a target tree entry (Body, Mouth, or another AvatarNode),
    /// automatically updating its ParentNodeId and recalculating its ZIndex to match the new position.
    /// </summary>
    public bool ReorderNodeRelativeTo(string draggedNodeId, string targetNodeId, TreeDropPosition position)
    {
        ClearAllTreeDropIndicators();

        if (string.IsNullOrWhiteSpace(draggedNodeId) || string.IsNullOrWhiteSpace(targetNodeId))
            return false;

        if (string.Equals(draggedNodeId, targetNodeId, StringComparison.OrdinalIgnoreCase))
            return false;

        var dragged = _avatarProfile.Nodes.FirstOrDefault(n =>
            string.Equals(n.Id, draggedNodeId, StringComparison.OrdinalIgnoreCase));
        if (dragged is null)
            return false;

        // Dropping onto Scene Root ("__body__" / "__root__"): attach as direct child of Scene Root (preserving visual world position/scale)
        if (string.Equals(targetNodeId, "__body__", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(targetNodeId, "__root__", StringComparison.OrdinalIgnoreCase))
        {
            ConvertTransformForNewParent(dragged, null);
            dragged.ParentNodeId = null;
            IsBodyExpanded = true;
            SaveAvatarProfile();
            RebuildAvatarNodes();
            SelectNode(dragged.Id);
            return true;
        }

        // Map legacy "__mouth__" alias to the first Mouth node in the tree
        if (string.Equals(targetNodeId, "__mouth__", StringComparison.OrdinalIgnoreCase))
        {
            var firstMouth = _avatarProfile.Nodes.FirstOrDefault(n => n.NodeType == AvatarNodeType.Mouth);
            if (firstMouth is null)
                return false;
            targetNodeId = firstMouth.Id;
        }

        var targetNode = _avatarProfile.Nodes.FirstOrDefault(n =>
            string.Equals(n.Id, targetNodeId, StringComparison.OrdinalIgnoreCase));
        if (targetNode is null)
            return false;

        // Dropping INSIDE a target node makes dragged a child of targetNode (keeping exact visual world transform!)
        if (position == TreeDropPosition.Inside)
        {
            if (AvatarProfileMigrator.WouldCreateCycle(_avatarProfile.Nodes, dragged.Id, targetNode.Id))
                return false;

            ConvertTransformForNewParent(dragged, targetNode.Id);
            dragged.ParentNodeId = targetNode.Id;
            _collapsedNodeIds.Remove(targetNode.Id);

            var existingChildren = _avatarProfile.Nodes
                .Where(n => !string.Equals(n.Id, dragged.Id, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(n.ParentNodeId, targetNode.Id, StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Preserve dragged node's ZIndex if it is already in front of target; otherwise place it in front of target
            if (dragged.ZIndex <= targetNode.ZIndex)
            {
                int minFrontZ = existingChildren.Count > 0
                    ? Math.Max(targetNode.ZIndex + 5, existingChildren.Max(c => c.ZIndex) + 5)
                    : targetNode.ZIndex + 5;
                dragged.ZIndex = Math.Clamp(minFrontZ, -100, 100);
            }

            SaveAvatarProfile();
            RebuildAvatarNodes();
            SelectNode(dragged.Id);
            return true;
        }

        // Dropping ABOVE or BELOW target: place dragged among target's siblings and auto-update ZIndex
        string? newParentId = targetNode.ParentNodeId;
        if (!string.IsNullOrWhiteSpace(newParentId) &&
            AvatarProfileMigrator.WouldCreateCycle(_avatarProfile.Nodes, dragged.Id, newParentId))
        {
            return false;
        }

        ConvertTransformForNewParent(dragged, newParentId);
        dragged.ParentNodeId = newParentId;
        if (!string.IsNullOrWhiteSpace(newParentId))
            _collapsedNodeIds.Remove(newParentId);
        else
            IsBodyExpanded = true;

        var siblings = new List<AvatarNode>();
        foreach (var n in _avatarProfile.Nodes)
        {
            if (string.Equals(n.Id, dragged.Id, StringComparison.OrdinalIgnoreCase))
                continue;

            bool sameParent = string.IsNullOrWhiteSpace(newParentId)
                ? string.IsNullOrWhiteSpace(n.ParentNodeId)
                : string.Equals(n.ParentNodeId, newParentId, StringComparison.OrdinalIgnoreCase);

            if (sameParent)
                siblings.Add(n);
        }

        var ordered = siblings.OrderByDescending(x => x.ZIndex).ToList();
        int targetIdx = ordered.FindIndex(x => string.Equals(x.Id, targetNode.Id, StringComparison.OrdinalIgnoreCase));
        if (targetIdx < 0)
            return false;

        int insertIdx = position == TreeDropPosition.Above ? targetIdx : targetIdx + 1;
        ordered.Insert(insertIdx, dragged);

        int? upperZ = insertIdx > 0 ? ordered[insertIdx - 1].ZIndex : null;
        int? lowerZ = insertIdx < ordered.Count - 1 ? ordered[insertIdx + 1].ZIndex : null;

        if (upperZ.HasValue && lowerZ.HasValue)
        {
            if (upperZ.Value - lowerZ.Value >= 2)
            {
                dragged.ZIndex = Math.Clamp((upperZ.Value + lowerZ.Value) / 2, -100, 100);
            }
            else
            {
                int startZ = ordered.Max(x => x.ZIndex);
                for (int i = 0; i < ordered.Count; i++)
                    ordered[i].ZIndex = Math.Clamp(startZ - i * 5, -100, 100);
            }
        }
        else if (upperZ.HasValue)
        {
            dragged.ZIndex = Math.Clamp(upperZ.Value - 5, -100, 100);
        }
        else if (lowerZ.HasValue)
        {
            dragged.ZIndex = Math.Clamp(lowerZ.Value + 5, -100, 100);
        }

        SaveAvatarProfile();
        RebuildAvatarNodes();
        SelectNode(dragged.Id);
        return true;
    }

    [RelayCommand]
    private void AddMouthNode()
    {
        var parentId = EditorSelection == EditorSelectionKind.Node ? SelectedNode?.Id : null;
        int count = _avatarProfile.Nodes.Count(n => n.NodeType == AvatarNodeType.Mouth) + 1;
        var mouth = AvatarNode.CreateMouth(
            parentNodeId: parentId,
            name: count == 1 ? Loc["Nodes.MouthNodeLabel"] : $"{Loc["Nodes.MouthNodeLabel"]} {count}",
            id: $"mouth_{Guid.NewGuid().ToString("N")[..6]}");

        _avatarProfile.Nodes.Add(mouth);
        SaveAvatarProfile();
        RebuildAvatarNodes();
        SelectNode(mouth.Id);
        SyncAllMouthNodeBitmaps(_activePhonemeId, ActivePreviewPhoneme);
        StatusMessage = Loc["Nodes.MouthAddedToast"];
    }

    [RelayCommand]
    private void SelectSceneTreeEntry(string nodeId)
    {
        if (string.Equals(nodeId, "__mouth__", StringComparison.OrdinalIgnoreCase))
        {
            SelectMouthInspector();
            return;
        }

        SelectNode(nodeId);
    }

    [RelayCommand]
    private void SelectNode(string nodeId)
    {
        var found = AvatarNodes.FirstOrDefault(n => string.Equals(n.Id, nodeId, StringComparison.OrdinalIgnoreCase));
        if (found is not null)
        {
            SelectedNode = found;
            EditorSelection = EditorSelectionKind.Node;
        }
    }

    [RelayCommand]
    private void ToggleNodeVisibility(string nodeId)
    {
        var found = AvatarNodes.FirstOrDefault(n => string.Equals(n.Id, nodeId, StringComparison.OrdinalIgnoreCase));
        if (found is not null)
        {
            found.IsVisible = !found.IsVisible;
        }
    }

    [RelayCommand]
    private void AddGroupNode()
    {
        var parentId = EditorSelection == EditorSelectionKind.Node ? SelectedNode?.Id : null;
        var color = NodeColorPalette.FirstOrDefault()?.Hex ?? AvatarNode.DefaultColorHex;
        var group = new AvatarNode
        {
            ParentNodeId = parentId,
            Name = $"Grupo {_avatarProfile.Nodes.Count(n => n.NodeType == AvatarNodeType.Group) + 1}",
            NodeType = AvatarNodeType.Group,
            ColorHex = color,
            ZIndex = 5
        };

        _avatarProfile.Nodes.Add(group);
        SaveAvatarProfile();
        RebuildAvatarNodes();
        SelectNode(group.Id);
        StatusMessage = Loc["Nodes.GroupAddedToast"];
    }

    public bool AddImageNodeFile(string filePath, bool attachAsChildOfSelected = false)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        string? parentId = attachAsChildOfSelected && SelectedNode is not null ? SelectedNode.Id : null;
        string color = SelectedNode?.ColorHex ?? NodeColorPalette.FirstOrDefault()?.Hex ?? AvatarNode.DefaultColorHex;

        var node = new AvatarNode
        {
            ParentNodeId = null,
            Name = Path.GetFileNameWithoutExtension(filePath),
            ImagePath = filePath,
            ColorHex = color,
            AnchorX = parentId is not null && SelectedNode is not null ? SelectedNode.WorldX : 0.0,
            AnchorY = parentId is not null && SelectedNode is not null ? SelectedNode.WorldY + 40.0 : -40.0
        };
        node.ApplyPreset(NodePreset.EarringJewelry);

        _avatarProfile.Nodes.Add(node);
        if (!string.IsNullOrWhiteSpace(parentId))
        {
            ConvertTransformForNewParent(node, parentId);
            node.ParentNodeId = parentId;
        }

        SaveAvatarProfile();
        RebuildAvatarNodes();
        SelectNode(node.Id);
        StatusMessage = Loc["Nodes.NodeAddedToast"];
        return true;
    }

    public bool ChangeSelectedNodeImageFile(string filePath)
    {
        if (SelectedNode is null || string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return false;

        SelectedNode.LoadImage(filePath);
        if (SelectedNode.IsGroup)
            SelectedNode.NodeType = AvatarNodeType.Static;

        SaveAvatarProfile();
        EvaluateAvatarNodes(0, 0, 0);
        return true;
    }

    [RelayCommand]
    private void DeleteSelectedNode()
    {
        if (SelectedNode is null)
            return;

        // Collect selected node and all its descendants
        var toRemove = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { SelectedNode.Id };
        bool added;
        do
        {
            added = false;
            foreach (var n in _avatarProfile.Nodes)
            {
                if (!string.IsNullOrWhiteSpace(n.ParentNodeId) && toRemove.Contains(n.ParentNodeId) && toRemove.Add(n.Id))
                {
                    added = true;
                }
            }
        } while (added);

        _avatarProfile.Nodes.RemoveAll(n => toRemove.Contains(n.Id));
        SelectedNode = null;
        EditorSelection = EditorSelectionKind.Body;
        SaveAvatarProfile();
        RebuildAvatarNodes();
    }

    [RelayCommand]
    private void ApplyNodePreset(string presetName)
    {
        if (SelectedNode is null || !Enum.TryParse<NodePreset>(presetName, ignoreCase: true, out var preset))
            return;

        SelectedNode.ApplyPreset(preset);
        _nodePhysicsEngine.ResetNodeSolver(SelectedNode.Id, 120.0, Math.Clamp(SelectedNode.SegmentCount, 3, 12));
        _nodePhysicsEngine.ApplyGlobalImpulse(new[] { SelectedNode.Model }, 180.0, -50.0);
        SaveAvatarProfile();
        EvaluateAvatarNodes(16, 0, 0);
    }

    [RelayCommand]
    private void SetNodeQuickZIndex(string zIndexText)
    {
        if (SelectedNode is null || !int.TryParse(zIndexText, out int z))
            return;

        SelectedNode.ZIndex = z;
    }

    [RelayCommand]
    private void SetNodeQuickPivot(string preset)
    {
        if (SelectedNode is null)
            return;

        switch (preset?.Trim().ToLowerInvariant())
        {
            case "top":
                SelectedNode.PivotXPercent = 50.0;
                SelectedNode.PivotYPercent = 0.0;
                break;
            case "center":
                SelectedNode.PivotXPercent = 50.0;
                SelectedNode.PivotYPercent = 50.0;
                break;
            case "bottom":
                SelectedNode.PivotXPercent = 50.0;
                SelectedNode.PivotYPercent = 100.0;
                break;
        }
    }

    [RelayCommand]
    private void TestShakeNodes()
    {
        _nodePhysicsEngine.ApplyGlobalImpulse(_avatarProfile.Nodes, 260.0, -80.0);
        EvaluateAvatarNodes(16, 120, -40);
    }

    // Interactive Editor Preview manipulation (Drag to move, Wheel to scale selected target!)
    public void NudgeSelectedEditorTarget(double deltaX, double deltaY)
    {
        if (StageFlipHorizontal)
            deltaX = -deltaX;

        switch (EditorSelection)
        {
            case EditorSelectionKind.Mouth:
                NudgeMouthPosition(deltaX, deltaY);
                break;

            case EditorSelectionKind.Node when SelectedNode is not null:
                double invScale = 1.0 / Math.Max(0.05, StageAvatarScale);
                double localDx = deltaX * invScale;
                double localDy = deltaY * invScale;
                if (!string.IsNullOrWhiteSpace(SelectedNode.ParentNodeId))
                {
                    var parent = AvatarNodes.FirstOrDefault(n =>
                        string.Equals(n.Id, SelectedNode.ParentNodeId, StringComparison.OrdinalIgnoreCase));
                    if (parent is not null)
                    {
                        double pInvScale = 1.0 / Math.Max(0.05, parent.WorldScale);
                        double pRad = -parent.WorldRotationDegrees * (Math.PI / 180.0);
                        double cos = Math.Cos(pRad);
                        double sin = Math.Sin(pRad);
                        double rx = (localDx * cos - localDy * sin) * pInvScale;
                        double ry = (localDx * sin + localDy * cos) * pInvScale;
                        localDx = rx;
                        localDy = ry;
                    }
                }

                SelectedNode.AnchorX = Math.Clamp(Math.Round(SelectedNode.AnchorX + localDx, 1), -5000, 5000);
                SelectedNode.AnchorY = Math.Clamp(Math.Round(SelectedNode.AnchorY + localDy, 1), -5000, 5000);
                break;

            default:
                NudgeStageAvatarPosition(StageFlipHorizontal ? -deltaX : deltaX, deltaY);
                break;
        }
    }

    public void ScaleSelectedEditorTarget(double delta)
    {
        switch (EditorSelection)
        {
            case EditorSelectionKind.Mouth:
                MouthScaleX = Math.Clamp(Math.Round(MouthScaleX + delta, 2), 0.01, 20.0);
                MouthScaleY = Math.Clamp(Math.Round(MouthScaleY + delta, 2), 0.01, 20.0);
                break;

            case EditorSelectionKind.Node when SelectedNode is not null:
                SelectedNode.Scale = Math.Clamp(Math.Round(SelectedNode.Scale + delta, 2), 0.01, 20.0);
                break;

            default:
                AdjustStageAvatarScale(delta);
                break;
        }
    }

    // Customizable Node Color Palette + HEX Color Picker
    [RelayCommand]
    private void AssignNodeColor(string hex)
    {
        if (SelectedNode is null || !AppSettings.IsValidHexColor(hex))
            return;

        SelectedNode.ColorHex = hex.Trim().ToUpperInvariant();
        RefreshPaletteSelection();
    }

    [RelayCommand]
    private void OpenAddColorPicker()
    {
        _editingPaletteHex = null;
        SetColorPickerFromHex(SelectedNode?.ColorHex ?? "#1C7293");
        IsColorPickerOpen = true;
    }

    [RelayCommand]
    private void OpenEditColorPicker(string hex)
    {
        if (!AppSettings.IsValidHexColor(hex))
            return;

        _editingPaletteHex = hex.Trim().ToUpperInvariant();
        SetColorPickerFromHex(_editingPaletteHex);
        IsColorPickerOpen = true;
    }

    [RelayCommand]
    private void SaveColorPicker()
    {
        if (!AppSettings.IsValidHexColor(ColorPickerHex))
        {
            StatusMessage = Loc["Nodes.ColorInvalidHex"];
            return;
        }

        var normalized = ColorPickerHex.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(_editingPaletteHex))
        {
            var existing = NodeColorPalette.FirstOrDefault(p =>
                string.Equals(p.Hex, _editingPaletteHex, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                existing.Hex = normalized;
            }
        }
        else if (!NodeColorPalette.Any(p => string.Equals(p.Hex, normalized, StringComparison.OrdinalIgnoreCase)))
        {
            NodeColorPalette.Add(new PaletteColorItemViewModel(normalized));
        }

        if (SelectedNode is not null)
        {
            SelectedNode.ColorHex = normalized;
        }

        PersistNodeColorPalette();
        RefreshPaletteSelection();
        IsColorPickerOpen = false;
        _editingPaletteHex = null;
    }

    [RelayCommand]
    private void CancelColorPicker()
    {
        IsColorPickerOpen = false;
        _editingPaletteHex = null;
    }

    [RelayCommand]
    private void DeletePaletteColor(string hex)
    {
        if (NodeColorPalette.Count <= 1)
            return;

        var item = NodeColorPalette.FirstOrDefault(p => string.Equals(p.Hex, hex, StringComparison.OrdinalIgnoreCase));
        if (item is not null)
        {
            NodeColorPalette.Remove(item);
            PersistNodeColorPalette();
            RefreshPaletteSelection();
        }
    }

    private void SetColorPickerFromHex(string hex)
    {
        _isSyncingColorPicker = true;
        try
        {
            ColorPickerHex = hex.Trim().ToUpperInvariant();
            if (Color.TryParse(ColorPickerHex, out var c))
            {
                ColorPickerR = c.R;
                ColorPickerG = c.G;
                ColorPickerB = c.B;
            }
        }
        finally
        {
            _isSyncingColorPicker = false;
        }

        OnPropertyChanged(nameof(ColorPickerPreviewBrush));
    }

    partial void OnColorPickerRChanged(int value) => SyncColorPickerHexFromRgb();
    partial void OnColorPickerGChanged(int value) => SyncColorPickerHexFromRgb();
    partial void OnColorPickerBChanged(int value) => SyncColorPickerHexFromRgb();

    partial void OnColorPickerHexChanged(string value)
    {
        OnPropertyChanged(nameof(ColorPickerPreviewBrush));
        if (_isSyncingColorPicker || !AppSettings.IsValidHexColor(value))
            return;

        _isSyncingColorPicker = true;
        try
        {
            if (Color.TryParse(value.Trim(), out var c))
            {
                ColorPickerR = c.R;
                ColorPickerG = c.G;
                ColorPickerB = c.B;
            }
        }
        finally
        {
            _isSyncingColorPicker = false;
        }
    }

    private void SyncColorPickerHexFromRgb()
    {
        if (_isSyncingColorPicker)
            return;

        _isSyncingColorPicker = true;
        try
        {
            byte r = (byte)Math.Clamp(ColorPickerR, 0, 255);
            byte g = (byte)Math.Clamp(ColorPickerG, 0, 255);
            byte b = (byte)Math.Clamp(ColorPickerB, 0, 255);
            ColorPickerHex = $"#{r:X2}{g:X2}{b:X2}";
        }
        finally
        {
            _isSyncingColorPicker = false;
        }

        OnPropertyChanged(nameof(ColorPickerPreviewBrush));
    }

    private void DisposeAvatarNodes()
    {
        foreach (var node in AvatarNodes)
        {
            node.PropertyChanged -= OnAvatarNodeItemPropertyChanged;
            node.Dispose();
        }

        AvatarNodes.Clear();
        _nodePhysicsEngine.Clear();
    }
}
