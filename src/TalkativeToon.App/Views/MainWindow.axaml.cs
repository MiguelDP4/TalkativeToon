using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using TalkativeToon.App.ViewModels;

namespace TalkativeToon.App.Views;

public sealed partial class MainWindow : Window
{
    private readonly DispatcherTimer _animationTimer;
    private readonly Stopwatch _animationClock = Stopwatch.StartNew();

    private MainWindowViewModel? _viewModel;
    private StageWindow? _stageWindow;
    private bool _isDraggingMouth;
    private bool _isDraggingEditor;
    private Point _lastDragPoint;
    private Point _lastEditorDragPoint;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closing += OnMainWindowClosing;

        _animationTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _animationTimer.Tick += OnAnimationTick;
        _animationTimer.Start();
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        double elapsedMs = _animationClock.Elapsed.TotalMilliseconds;
        _animationClock.Restart();
        _viewModel?.AdvanceBodyAnimation(elapsedMs);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.StageVisibilityRequested -= OnStageVisibilityRequested;
        }

        _viewModel = DataContext as MainWindowViewModel;
        if (_viewModel is not null)
        {
            _viewModel.StageVisibilityRequested += OnStageVisibilityRequested;
        }
    }

    private void OnStageVisibilityRequested(object? sender, bool shouldShow)
    {
        if (shouldShow)
        {
            if (_stageWindow is null)
            {
                _stageWindow = new StageWindow { DataContext = _viewModel };
                _stageWindow.Closed += (_, _) => _stageWindow = null;
                _stageWindow.Show();
            }
            else
            {
                _stageWindow.Activate();
            }
        }
        else if (_stageWindow is not null)
        {
            _stageWindow.Close();
            _stageWindow = null;
        }
    }

    private void OnMouthPreviewPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isDraggingMouth = true;
            _lastDragPoint = e.GetPosition(this);
        }
    }

    private void OnMouthPreviewPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDraggingMouth || _viewModel is null)
            return;

        var current = e.GetPosition(this);
        double dx = current.X - _lastDragPoint.X;
        double dy = current.Y - _lastDragPoint.Y;
        _lastDragPoint = current;

        if (_viewModel.StageFlipHorizontal)
            dx = -dx;

        _viewModel.NudgeMouthPosition(dx, dy);
    }

    private void OnMouthPreviewPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDraggingMouth = false;
    }

    private void OnEditorPreviewPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isDraggingEditor = true;
            _lastEditorDragPoint = e.GetPosition(this);
        }
    }

    private void OnEditorPreviewPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDraggingEditor || _viewModel is null)
            return;

        var current = e.GetPosition(this);
        double dx = current.X - _lastEditorDragPoint.X;
        double dy = current.Y - _lastEditorDragPoint.Y;
        _lastEditorDragPoint = current;

        _viewModel.NudgeSelectedEditorTarget(dx, dy);
    }

    private void OnEditorPreviewPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDraggingEditor = false;
    }

    private void OnEditorPreviewPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_viewModel is null)
            return;

        double step = e.Delta.Y > 0 ? 0.08 : -0.08;
        _viewModel.ScaleSelectedEditorTarget(step);
        e.Handled = true;
    }

    [ExcludeFromCodeCoverage]
    private async void OnLoadBodyFileClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _viewModel.Loc["Poses.LoadBodyFileBtn"],
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Body Media (PNG, WebP, APNG, GIF)")
                {
                    Patterns = new[] { "*.png", "*.webp", "*.apng", "*.gif" }
                }
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AssignBodyFiles(new[] { path });
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnLoadPngSequenceClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _viewModel.Loc["Poses.LoadPngSeqBtn"],
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("PNG Sequence")
                {
                    Patterns = new[] { "*.png" }
                }
            }
        });

        var paths = files
            .Select(f => f.TryGetLocalPath())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Cast<string>()
            .ToList();

        if (paths.Count > 0)
        {
            _viewModel.AssignBodyFiles(paths);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnAssignBaseMouthClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null || sender is not Control { Tag: string phonemeId }) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Poses.SetBaseBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AssignBaseMouthFile(phonemeId, path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnAssignPoseMouthOverrideClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null || sender is not Control { Tag: string phonemeId }) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Poses.SetOverrideBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AssignPoseMouthOverrideFile(phonemeId, path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnLoadVideoFileClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _viewModel.Loc["Poses.LoadVideoBtn"],
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Video Loops (WebM, MP4)")
                {
                    Patterns = new[] { "*.webm", "*.mp4" }
                }
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AssignBodyFiles(new[] { path });
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnAddRootNodeClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Nodes.AddNodeBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AddImageNodeFile(path, attachAsChildOfSelected: false);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnAddChildNodeClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Nodes.AddChildBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AddImageNodeFile(path, attachAsChildOfSelected: true);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnChangeNodeImageClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Nodes.ChangeImageBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.ChangeSelectedNodeImageFile(path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnAddDanglingAccessoryClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Dangling.AddBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AddDanglingAccessoryFile(path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnLoadBlinkImageClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var path = await PickSingleMouthImageAsync(_viewModel.Loc["Poses.LoadBlinkImgBtn"]);
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.AssignBlinkEyesClosedFile(path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnExportAvatarClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = _viewModel.Loc["Poses.ExportAvatarBtn"],
            DefaultExtension = "ttoon",
            SuggestedFileName = "avatar.ttoon",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("TalkativeToon Avatar Package (.ttoon, .zip)")
                {
                    Patterns = new[] { "*.ttoon", "*.zip" }
                }
            }
        });

        var path = file?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.ExportAvatarPackage(path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async void OnImportAvatarClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _viewModel.Loc["Poses.ImportAvatarBtn"],
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("TalkativeToon Avatar Package (.ttoon, .zip)")
                {
                    Patterns = new[] { "*.ttoon", "*.zip" }
                }
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            _viewModel.ImportAvatarPackage(path);
        }
    }

    [ExcludeFromCodeCoverage]
    private async Task<string?> PickSingleMouthImageAsync(string title)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Mouth Sprite (PNG, WebP)")
                {
                    Patterns = new[] { "*.png", "*.webp" }
                }
            }
        });

        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    private void OnMainWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        _animationTimer.Stop();
        _animationTimer.Tick -= OnAnimationTick;
        _viewModel?.SaveWindowDimensions(Width, Height);
        _stageWindow?.Close();
        _viewModel?.Dispose();
    }
}
