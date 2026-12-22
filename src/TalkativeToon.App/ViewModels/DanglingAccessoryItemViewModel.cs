using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using SkiaSharp;
using TalkativeToon.App.Services;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Effects;

namespace TalkativeToon.App.ViewModels;

/// <summary>
/// Runtime view model for a single dangling accessory (Solid pendulum or Cloth Verlet chain).
/// </summary>
public sealed partial class DanglingAccessoryItemViewModel : ObservableObject, IDisposable
{
    private readonly DanglingMeshRenderer _meshRenderer = new();
    private SKBitmap? _sourceSkBitmap;
    private bool _disposed;

    public DanglingAccessory Model { get; }
    public DanglingPhysicsSolver Solver { get; }
    public string Id => Model.Id;

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private DanglingPhysicsMode _physicsMode;

    [ObservableProperty]
    private DanglingLayerOrder _layerOrder;

    [ObservableProperty]
    private double _anchorX;

    [ObservableProperty]
    private double _anchorY;

    [ObservableProperty]
    private double _scale;

    [ObservableProperty]
    private double _gravity;

    [ObservableProperty]
    private double _stiffness;

    [ObservableProperty]
    private double _damping;

    [ObservableProperty]
    private double _breezeStrength;

    [ObservableProperty]
    private int _segmentCount;

    [ObservableProperty]
    private Bitmap? _solidBitmap;

    [ObservableProperty]
    private WriteableBitmap? _clothBitmap;

    [ObservableProperty]
    private double _currentAngleDegrees;

    public bool IsSolidMode => PhysicsMode == DanglingPhysicsMode.Solid;
    public bool IsClothMode => PhysicsMode == DanglingPhysicsMode.Cloth;
    public bool IsBehindBody => LayerOrder == DanglingLayerOrder.BehindBody;
    public bool IsInFrontOfBody => LayerOrder == DanglingLayerOrder.InFrontOfBody;

    public int PhysicsModeIndex
    {
        get => (int)PhysicsMode;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(DanglingPhysicsMode), value))
                PhysicsMode = (DanglingPhysicsMode)value;
        }
    }

    public int LayerOrderIndex
    {
        get => (int)LayerOrder;
        set
        {
            if (value >= 0 && Enum.IsDefined(typeof(DanglingLayerOrder), value))
                LayerOrder = (DanglingLayerOrder)value;
        }
    }

    public double SolidDisplayWidth => _sourceSkBitmap is not null ? Math.Min(180, _sourceSkBitmap.Width) : 80;
    public double SolidDisplayHeight => _sourceSkBitmap is not null ? Math.Min(220, _sourceSkBitmap.Height) : 120;

    public DanglingAccessoryItemViewModel(DanglingAccessory model)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        _name = model.Name;
        _enabled = model.Enabled;
        _physicsMode = model.PhysicsMode;
        _layerOrder = model.LayerOrder;
        _anchorX = model.AnchorX;
        _anchorY = model.AnchorY;
        _scale = model.Scale;
        _gravity = model.Gravity;
        _stiffness = model.Stiffness;
        _damping = model.Damping;
        _breezeStrength = model.BreezeStrength;
        _segmentCount = model.SegmentCount;

        LoadSourceImage(model.ImagePath);
        double chainLen = _sourceSkBitmap is not null ? Math.Clamp(_sourceSkBitmap.Height, 40, 260) : 120.0;
        Solver = new DanglingPhysicsSolver(chainLen, Math.Clamp(model.SegmentCount, 3, 10));

        if (IsClothMode)
        {
            RenderClothFrame();
        }
    }

    private void LoadSourceImage(string? path)
    {
        _sourceSkBitmap?.Dispose();
        _sourceSkBitmap = null;
        SolidBitmap?.Dispose();
        SolidBitmap = null;

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return;

        try
        {
            var decoded = SKBitmap.Decode(path);
            if (decoded is not null)
            {
                // Cap oversized accessory textures at 256px max dimension for fast 60fps cloth rendering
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

            SolidBitmap = AvaloniaBitmapConverter.TryLoadBitmap(path);
        }
        catch
        {
            _sourceSkBitmap = null;
            SolidBitmap = null;
        }
    }

    public void ApplyPreset(DanglingPreset preset)
    {
        Model.ApplyPreset(preset);
        PhysicsMode = Model.PhysicsMode;
        LayerOrder = Model.LayerOrder;
        Gravity = Model.Gravity;
        Stiffness = Model.Stiffness;
        Damping = Model.Damping;
        BreezeStrength = Model.BreezeStrength;
        SegmentCount = Model.SegmentCount;
        Solver.InitializeChain(Solver.ChainLength, Math.Clamp(Model.SegmentCount, 3, 10));
        if (IsClothMode)
            RenderClothFrame();
    }

    public void ApplyImpulse(double impulseX, double impulseY)
    {
        if (!Enabled) return;
        Solver.ApplyImpulse(impulseX, impulseY, PhysicsMode);
    }

    public void StepPhysics(double deltaMs, double bodyAccelX, double bodyAccelY)
    {
        if (!Enabled || _disposed)
            return;

        Solver.Step(deltaMs, bodyAccelX, bodyAccelY, Model);
        CurrentAngleDegrees = -Solver.CurrentAngleDegrees;

        if (IsClothMode && _sourceSkBitmap is not null)
        {
            RenderClothFrame();
        }
    }

    private void RenderClothFrame()
    {
        if (_sourceSkBitmap is null)
            return;

        var frame = _meshRenderer.Render(_sourceSkBitmap, Solver, DanglingPhysicsMode.Cloth);
        var next = AvaloniaBitmapConverter.ToWriteableBitmap(frame);
        var old = ClothBitmap;
        ClothBitmap = next;
        old?.Dispose();
    }

    partial void OnNameChanged(string value) => Model.Name = value;
    partial void OnEnabledChanged(bool value) => Model.Enabled = value;
    partial void OnAnchorXChanged(double value) => Model.AnchorX = value;
    partial void OnAnchorYChanged(double value) => Model.AnchorY = value;
    partial void OnScaleChanged(double value) => Model.Scale = Math.Clamp(value, 0.01, 20.0);
    partial void OnGravityChanged(double value) => Model.Gravity = Math.Clamp(value, 50.0, 5000.0);
    partial void OnStiffnessChanged(double value) => Model.Stiffness = Math.Clamp(value, 1.0, 200.0);
    partial void OnDampingChanged(double value) => Model.Damping = Math.Clamp(value, 0.50, 0.99);
    partial void OnBreezeStrengthChanged(double value) => Model.BreezeStrength = Math.Clamp(value, 0.0, 5.0);
    partial void OnSegmentCountChanged(int value)
    {
        Model.SegmentCount = Math.Clamp(value, 3, 12);
        Solver.InitializeChain(Solver.ChainLength, Model.SegmentCount);
    }

    partial void OnPhysicsModeChanged(DanglingPhysicsMode value)
    {
        Model.PhysicsMode = value;
        OnPropertyChanged(nameof(PhysicsModeIndex));
        OnPropertyChanged(nameof(IsSolidMode));
        OnPropertyChanged(nameof(IsClothMode));
        if (IsClothMode)
            RenderClothFrame();
    }

    partial void OnLayerOrderChanged(DanglingLayerOrder value)
    {
        Model.LayerOrder = value;
        OnPropertyChanged(nameof(LayerOrderIndex));
        OnPropertyChanged(nameof(IsBehindBody));
        OnPropertyChanged(nameof(IsInFrontOfBody));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _sourceSkBitmap?.Dispose();
        _sourceSkBitmap = null;
        SolidBitmap?.Dispose();
        SolidBitmap = null;
        ClothBitmap?.Dispose();
        ClothBitmap = null;
    }
}
