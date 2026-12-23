using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using SkiaSharp;
using TalkativeToon.App.Services;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Effects;

namespace TalkativeToon.App.ViewModels;

public sealed partial class PaletteColorItemViewModel : ObservableObject
{
    [ObservableProperty]
    private string _hex;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isExpanded = true;

    public IBrush ColorBrush => Color.TryParse(Hex, out var c)
        ? new SolidColorBrush(c)
        : new SolidColorBrush(Color.Parse(AvatarNode.DefaultColorHex));

    public PaletteColorItemViewModel(string hex, bool isSelected = false)
    {
        _hex = hex;
        _isSelected = isSelected;
    }

    partial void OnHexChanged(string value) => OnPropertyChanged(nameof(ColorBrush));
}

public sealed record ParentNodeOption(string? NodeId, string DisplayName);

/// <summary>
/// Unified row item rendered inside the Scene Tree under Scene Root.
/// Every item wraps a real AvatarNode (BaseBody, Mouth, Group, Static, SolidPendulum, Cloth, Floating),
/// sorted by Z-Index descending (front-most at top, back-most at bottom).
/// </summary>
public sealed partial class SceneTreeEntryViewModel : ObservableObject
{
    public AvatarNodeItemViewModel Node { get; }
    public bool IsMouth => Node.IsMouthNode;
    public string NodeId => Node.Id;
    public int Depth { get; }
    public bool HasChildren { get; }
    public bool IsExpanded => Node.IsExpanded;
    public string ExpandToggleIcon => IsExpanded ? "▾" : "▸";
    public Thickness TreeIndent => new(Depth * 14, 0, 0, 0);
    public bool ShowConnector => Depth > 0;
    public string TypeIcon => Node.TypeIcon;
    public IBrush ColorTagBrush => Node.ColorTagBrush;
    public int ZIndex => Node.ZIndex;
    public string ZIndexLabel => $"Z: {ZIndex}";
    public string Name => Node.Name;
    public bool ShowEyeButton => true;
    public bool CanDrag => true;
    public string EyeLabel => Node.EyeLabel;
    public double RowOpacity => Node.RowOpacity;

    [ObservableProperty]
    private bool _isDropAbove;

    [ObservableProperty]
    private bool _isDropInside;

    [ObservableProperty]
    private bool _isDropBelow;

    public SceneTreeEntryViewModel(AvatarNodeItemViewModel node, int depth, bool hasChildren)
    {
        Node = node;
        Depth = depth;
        HasChildren = hasChildren;
        node.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AvatarNodeItemViewModel.Name))
                OnPropertyChanged(nameof(Name));
            else if (e.PropertyName is nameof(AvatarNodeItemViewModel.ZIndex))
            {
                OnPropertyChanged(nameof(ZIndex));
                OnPropertyChanged(nameof(ZIndexLabel));
            }
            else if (e.PropertyName is nameof(AvatarNodeItemViewModel.ColorHex) or nameof(AvatarNodeItemViewModel.ColorTagBrush))
                OnPropertyChanged(nameof(ColorTagBrush));
            else if (e.PropertyName is nameof(AvatarNodeItemViewModel.TypeIcon) or nameof(AvatarNodeItemViewModel.NodeType))
                OnPropertyChanged(nameof(TypeIcon));
            else if (e.PropertyName is nameof(AvatarNodeItemViewModel.IsExpanded))
            {
                OnPropertyChanged(nameof(IsExpanded));
                OnPropertyChanged(nameof(ExpandToggleIcon));
            }
            else if (e.PropertyName is nameof(AvatarNodeItemViewModel.IsVisible) or nameof(AvatarNodeItemViewModel.EyeLabel) or nameof(AvatarNodeItemViewModel.RowOpacity))
            {
                OnPropertyChanged(nameof(EyeLabel));
                OnPropertyChanged(nameof(RowOpacity));
            }
        };
    }

    public void ClearDropIndicators()
    {
        IsDropAbove = false;
        IsDropInside = false;
        IsDropBelow = false;
    }
}

/// <summary>
/// Runtime view model for an AvatarNode in the hierarchical Scene Tree.
/// Supports Groups, Static badges, Solid Pendulums, Cloth Verlet, articulated Chains, and Floating props.
/// </summary>
public sealed partial class AvatarNodeItemViewModel : ObservableObject, IDisposable
{
    private readonly DanglingMeshRenderer _meshRenderer = new();
    private readonly Dictionary<string, Bitmap> _mouthBitmapCache = new(StringComparer.OrdinalIgnoreCase);
    private SKBitmap? _sourceSkBitmap;
    private bool _disposed;

    public AvatarNode Model { get; }
    public string Id => Model.Id;
    public string? ParentNodeId => Model.ParentNodeId;

    [ObservableProperty]
    private int _depth;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isExpanded = true;

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private AvatarNodeType _nodeType;

    [ObservableProperty]
    private bool _isVisible;

    [ObservableProperty]
    private string _colorHex;

    [ObservableProperty]
    private int _zIndex;

    [ObservableProperty]
    private double _anchorX;

    [ObservableProperty]
    private double _anchorY;

    [ObservableProperty]
    private double _scale;

    [ObservableProperty]
    private double _rotationDegrees;

    [ObservableProperty]
    private double _pivotXPercent = 50.0;

    [ObservableProperty]
    private double _pivotYPercent = 0.0;

    [ObservableProperty]
    private double _gravity;

    [ObservableProperty]
    private double _stiffness;

    [ObservableProperty]
    private double _damping;

    [ObservableProperty]
    private double _breezeStrength;

    [ObservableProperty]
    private double _speechReaction = 0.6;

    [ObservableProperty]
    private double _parentInertia = 0.8;

    [ObservableProperty]
    private double _maxSwingDegrees = 45.0;

    [ObservableProperty]
    private double _livePhysicsAngleDegrees;

    public string LivePhysicsAngleText => $"{LivePhysicsAngleDegrees:+0.0;-0.0;0.0}°";

    [ObservableProperty]
    private int _segmentCount;

    [ObservableProperty]
    private double _floatAmplitude;

    [ObservableProperty]
    private double _floatSpeed;

    [ObservableProperty]
    private bool _onlyInActivePose;

    // Evaluated world transform & visibility (inherited from parent chain)
    [ObservableProperty]
    private bool _effectiveVisible = true;

    [ObservableProperty]
    private double _worldX;

    [ObservableProperty]
    private double _worldY;

    [ObservableProperty]
    private double _worldScale = 1.0;

    [ObservableProperty]
    private double _worldRotationDegrees;

    [ObservableProperty]
    private Bitmap? _bitmap;

    [ObservableProperty]
    private WriteableBitmap? _clothBitmap;

    [ObservableProperty]
    private Bitmap? _currentMouthBitmap;

    [ObservableProperty]
    private string _activeMouthPhoneme = "BMP";

    public bool HasCustomNodeMouth => CurrentMouthBitmap is not null;

    public Thickness TreeIndent => new(Depth * 16, 0, 0, 0);
    public bool IsGroup => NodeType == AvatarNodeType.Group;
    public bool IsBaseBody => NodeType == AvatarNodeType.BaseBody;
    public bool IsMouthNode => NodeType == AvatarNodeType.Mouth;
    public bool IsImageNode => NodeType is not AvatarNodeType.Group and not AvatarNodeType.BaseBody and not AvatarNodeType.Mouth;
    public bool IsClothMode => NodeType == AvatarNodeType.Cloth;
    public bool IsNonClothImage => IsImageNode && !IsClothMode;
    public bool IsPhysicsNode => NodeType is AvatarNodeType.SolidPendulum or AvatarNodeType.Cloth;
    public bool IsFloatingNode => NodeType == AvatarNodeType.Floating;

    public bool RenderBehindBody => IsImageNode && EffectiveVisible && ZIndex < 0;
    public bool RenderFrontOfBody => IsImageNode && EffectiveVisible && ZIndex >= 0 && ZIndex < 10;
    public bool RenderBelowMouth => (IsImageNode || IsBaseBody) && EffectiveVisible && ZIndex < 10;
    public bool RenderAboveMouth => (IsImageNode || IsBaseBody) && EffectiveVisible && ZIndex >= 10;
    public bool RenderInCanvas => EffectiveVisible && (IsImageNode || IsBaseBody || IsMouthNode);

    public string EyeLabel => IsVisible ? "👁" : "⊘";
    public double RowOpacity => IsVisible ? 1.0 : 0.45;

    public string TypeIcon => NodeType switch
    {
        AvatarNodeType.Group => "📁",
        AvatarNodeType.Static => "🏷",
        AvatarNodeType.SolidPendulum => "💎",
        AvatarNodeType.Cloth => "〰",
        AvatarNodeType.Floating => "✦",
        AvatarNodeType.BaseBody => "🧍",
        AvatarNodeType.Mouth => "👄",
        _ => "•"
    };

    public IBrush ColorTagBrush => Color.TryParse(ColorHex, out var c)
        ? new SolidColorBrush(c)
        : new SolidColorBrush(Color.Parse(AvatarNode.DefaultColorHex));

    public int NodeTypeIndex
    {
        get => (int)NodeType;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(AvatarNodeType), value))
                NodeType = (AvatarNodeType)value;
        }
    }

    public double DisplayWidth => _sourceSkBitmap is not null ? Math.Min(180, _sourceSkBitmap.Width) : 80;
    public double DisplayHeight => _sourceSkBitmap is not null ? Math.Min(220, _sourceSkBitmap.Height) : 120;
    public double PivotX => Math.Clamp(PivotXPercent / 100.0, 0.0, 1.0);
    public double PivotY => Math.Clamp(PivotYPercent / 100.0, 0.0, 1.0);
    public double ImageCanvasLeft => -DisplayWidth * PivotX;
    public double ImageCanvasTop => -DisplayHeight * PivotY;
    public double BaseBodyCanvasLeft => -360.0 * PivotX;
    public double BaseBodyCanvasTop => -380.0 * PivotY;
    public double MouthCanvasLeft => -120.0 * PivotX;
    public double MouthCanvasTop => -78.0 * PivotY;
    public double ClothCanvasLeft => ClothBitmap is not null ? -ClothBitmap.Size.Width * PivotX : 0.0;
    public double ClothCanvasTop => ClothBitmap is not null ? -ClothBitmap.Size.Height * PivotY : 0.0;
    public string ImageFileSummary => string.IsNullOrWhiteSpace(Model.ImagePath) ? "—" : Path.GetFileName(Model.ImagePath);

    public AvatarNodeItemViewModel(AvatarNode model, int depth = 0)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        _depth = depth;
        _name = model.Name;
        _nodeType = model.NodeType;
        _isVisible = model.IsVisible;
        _colorHex = string.IsNullOrWhiteSpace(model.ColorHex) ? AvatarNode.DefaultColorHex : model.ColorHex;
        _zIndex = model.ZIndex;
        _anchorX = model.AnchorX;
        _anchorY = model.AnchorY;
        _scale = model.Scale;
        _rotationDegrees = model.RotationDegrees;
        _pivotXPercent = Math.Round(Math.Clamp(model.PivotX, 0.0, 1.0) * 100.0, 1);
        _pivotYPercent = Math.Round(Math.Clamp(model.PivotY, 0.0, 1.0) * 100.0, 1);
        _gravity = model.Gravity;
        _stiffness = model.Stiffness;
        _damping = model.Damping;
        _breezeStrength = model.BreezeStrength;
        _speechReaction = model.SpeechReaction;
        _parentInertia = model.ParentInertia;
        _maxSwingDegrees = model.MaxSwingDegrees;
        _segmentCount = model.SegmentCount;
        _floatAmplitude = model.FloatAmplitude;
        _floatSpeed = model.FloatSpeed;
        _onlyInActivePose = model.VisiblePoseIds.Count > 0;

        LoadImage(model.ImagePath);
    }

    public void LoadImage(string? path)
    {
        Model.ImagePath = path ?? string.Empty;
        _sourceSkBitmap?.Dispose();
        _sourceSkBitmap = null;
        Bitmap?.Dispose();
        Bitmap = null;

        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try
            {
                var decoded = SKBitmap.Decode(path);
                if (decoded is not null)
                {
                    if (decoded.Width > 256 || decoded.Height > 256)
                    {
                        double ratio = Math.Min(256.0 / decoded.Width, 256.0 / decoded.Height);
                        int w = Math.Max(8, (int)Math.Round(decoded.Width * ratio));
                        int h = Math.Max(8, (int)Math.Round(decoded.Height * ratio));
                        var resized = decoded.Resize(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul), SKFilterQuality.Medium);
                        decoded.Dispose();
                        _sourceSkBitmap = resized;
                    }
                    else
                    {
                        _sourceSkBitmap = decoded;
                    }
                }

                Bitmap = AvaloniaBitmapConverter.TryLoadBitmap(path);
            }
            catch
            {
                _sourceSkBitmap = null;
                Bitmap = null;
            }
        }

        OnPropertyChanged(nameof(DisplayWidth));
        OnPropertyChanged(nameof(DisplayHeight));
        OnPropertyChanged(nameof(ImageCanvasLeft));
        OnPropertyChanged(nameof(ImageCanvasTop));
        OnPropertyChanged(nameof(ImageFileSummary));
    }

    public void ApplyWorldState(NodeWorldState state)
    {
        if (_disposed) return;

        EffectiveVisible = state.EffectiveVisible;
        WorldX = state.WorldX;
        WorldY = state.WorldY;
        WorldScale = state.WorldScale;
        WorldRotationDegrees = state.WorldRotationDegrees;
        LivePhysicsAngleDegrees = state.Solver is not null ? state.Solver.CurrentAngleDegrees : state.LocalPhysicsAngleDegrees;

        if (IsClothMode && EffectiveVisible && _sourceSkBitmap is not null && state.Solver is not null)
        {
            var frame = _meshRenderer.Render(_sourceSkBitmap, state.Solver, DanglingPhysicsMode.Cloth);
            var next = AvaloniaBitmapConverter.ToWriteableBitmap(frame);
            var old = ClothBitmap;
            ClothBitmap = next;
            old?.Dispose();
        }
    }

    public void ApplyPreset(NodePreset preset)
    {
        Model.ApplyPreset(preset);
        NodeType = Model.NodeType;
        ZIndex = Model.ZIndex;
        Gravity = Model.Gravity;
        Stiffness = Model.Stiffness;
        Damping = Model.Damping;
        BreezeStrength = Model.BreezeStrength;
        SegmentCount = Model.SegmentCount;
        FloatAmplitude = Model.FloatAmplitude;
        FloatSpeed = Model.FloatSpeed;
    }

    partial void OnDepthChanged(int value) => OnPropertyChanged(nameof(TreeIndent));
    partial void OnNameChanged(string value) => Model.Name = value;
    partial void OnAnchorXChanged(double value) => Model.AnchorX = Math.Clamp(value, -5000, 5000);
    partial void OnAnchorYChanged(double value) => Model.AnchorY = Math.Clamp(value, -5000, 5000);
    partial void OnScaleChanged(double value) => Model.Scale = Math.Clamp(value, 0.01, 20.0);
    partial void OnRotationDegreesChanged(double value) => Model.RotationDegrees = Math.Clamp(value, -360, 360);

    partial void OnPivotXPercentChanged(double value)
    {
        Model.PivotX = Math.Clamp(value / 100.0, 0.0, 1.0);
        RaisePivotOffsets();
    }

    partial void OnPivotYPercentChanged(double value)
    {
        Model.PivotY = Math.Clamp(value / 100.0, 0.0, 1.0);
        RaisePivotOffsets();
    }

    private void RaisePivotOffsets()
    {
        OnPropertyChanged(nameof(PivotX));
        OnPropertyChanged(nameof(PivotY));
        OnPropertyChanged(nameof(ImageCanvasLeft));
        OnPropertyChanged(nameof(ImageCanvasTop));
        OnPropertyChanged(nameof(BaseBodyCanvasLeft));
        OnPropertyChanged(nameof(BaseBodyCanvasTop));
        OnPropertyChanged(nameof(MouthCanvasLeft));
        OnPropertyChanged(nameof(MouthCanvasTop));
        OnPropertyChanged(nameof(ClothCanvasLeft));
        OnPropertyChanged(nameof(ClothCanvasTop));
    }
    partial void OnGravityChanged(double value) => Model.Gravity = Math.Clamp(value, 50, 5000);
    partial void OnStiffnessChanged(double value) => Model.Stiffness = Math.Clamp(value, 1, 200);
    partial void OnDampingChanged(double value) => Model.Damping = Math.Clamp(value, 0.5, 0.99);
    partial void OnBreezeStrengthChanged(double value) => Model.BreezeStrength = Math.Clamp(value, 0, 5);
    partial void OnSpeechReactionChanged(double value) => Model.SpeechReaction = Math.Clamp(value, 0, 3);
    partial void OnParentInertiaChanged(double value) => Model.ParentInertia = Math.Clamp(value, 0, 3);
    partial void OnMaxSwingDegreesChanged(double value) => Model.MaxSwingDegrees = Math.Clamp(value, 0, 90);
    partial void OnLivePhysicsAngleDegreesChanged(double value) => OnPropertyChanged(nameof(LivePhysicsAngleText));
    partial void OnSegmentCountChanged(int value) => Model.SegmentCount = Math.Clamp(value, 3, 12);
    partial void OnFloatAmplitudeChanged(double value) => Model.FloatAmplitude = Math.Clamp(value, 0, 120);
    partial void OnFloatSpeedChanged(double value) => Model.FloatSpeed = Math.Clamp(value, 0.1, 15);

    partial void OnIsVisibleChanged(bool value)
    {
        Model.IsVisible = value;
        OnPropertyChanged(nameof(EyeLabel));
        OnPropertyChanged(nameof(RowOpacity));
    }

    partial void OnColorHexChanged(string value)
    {
        Model.ColorHex = value;
        OnPropertyChanged(nameof(ColorTagBrush));
    }

    partial void OnZIndexChanged(int value)
    {
        Model.ZIndex = value;
        RaiseLayerFlags();
    }

    partial void OnEffectiveVisibleChanged(bool value) => RaiseLayerFlags();

    public void ResolveNodeMouthBitmap(string phonemeId, string phonemeName, PoseDefinition? activePose, AvatarProfile? profile)
    {
        if (_disposed || !IsMouthNode)
            return;

        ActiveMouthPhoneme = string.IsNullOrWhiteSpace(phonemeName) ? "BMP" : phonemeName;
        string? resolvedPath = null;

        bool isPrimaryMouth = string.Equals(Id, AvatarNode.DefaultMouthId, StringComparison.OrdinalIgnoreCase);
        if (isPrimaryMouth && activePose is not null &&
            activePose.MouthOverrides.TryGetValue(phonemeId, out var poseOverride) &&
            !string.IsNullOrWhiteSpace(poseOverride))
        {
            resolvedPath = poseOverride;
        }
        else if (Model.MouthPaths.TryGetValue(phonemeId, out var nodeMouth) && !string.IsNullOrWhiteSpace(nodeMouth))
        {
            resolvedPath = nodeMouth;
        }
        else if (isPrimaryMouth && profile is not null &&
                 profile.DefaultMouthPaths.TryGetValue(phonemeId, out var profileDefault) &&
                 !string.IsNullOrWhiteSpace(profileDefault))
        {
            resolvedPath = profileDefault;
        }

        if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
        {
            CurrentMouthBitmap = null;
            OnPropertyChanged(nameof(HasCustomNodeMouth));
            return;
        }

        if (!_mouthBitmapCache.TryGetValue(resolvedPath, out var bmp))
        {
            var loaded = AvaloniaBitmapConverter.TryLoadBitmap(resolvedPath);
            if (loaded is not null)
            {
                _mouthBitmapCache[resolvedPath] = loaded;
                bmp = loaded;
            }
        }

        CurrentMouthBitmap = bmp;
        OnPropertyChanged(nameof(HasCustomNodeMouth));
    }

    partial void OnClothBitmapChanged(WriteableBitmap? value)
    {
        OnPropertyChanged(nameof(ClothCanvasLeft));
        OnPropertyChanged(nameof(ClothCanvasTop));
    }
    partial void OnCurrentMouthBitmapChanged(Bitmap? value) => OnPropertyChanged(nameof(HasCustomNodeMouth));

    partial void OnNodeTypeChanged(AvatarNodeType value)
    {
        Model.NodeType = value;
        OnPropertyChanged(nameof(NodeTypeIndex));
        OnPropertyChanged(nameof(IsGroup));
        OnPropertyChanged(nameof(IsBaseBody));
        OnPropertyChanged(nameof(IsMouthNode));
        OnPropertyChanged(nameof(IsImageNode));
        OnPropertyChanged(nameof(IsClothMode));
        OnPropertyChanged(nameof(IsNonClothImage));
        OnPropertyChanged(nameof(IsPhysicsNode));
        OnPropertyChanged(nameof(IsFloatingNode));
        OnPropertyChanged(nameof(TypeIcon));
        RaiseLayerFlags();
    }

    private void RaiseLayerFlags()
    {
        OnPropertyChanged(nameof(RenderBehindBody));
        OnPropertyChanged(nameof(RenderFrontOfBody));
        OnPropertyChanged(nameof(RenderBelowMouth));
        OnPropertyChanged(nameof(RenderAboveMouth));
        OnPropertyChanged(nameof(RenderInCanvas));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _sourceSkBitmap?.Dispose();
        _sourceSkBitmap = null;
        Bitmap?.Dispose();
        Bitmap = null;
        ClothBitmap?.Dispose();
        ClothBitmap = null;
        CurrentMouthBitmap = null;
        foreach (var cached in _mouthBitmapCache.Values)
            cached.Dispose();
        _mouthBitmapCache.Clear();
    }
}
