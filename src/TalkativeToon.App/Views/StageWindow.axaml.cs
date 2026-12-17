using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using TalkativeToon.App.ViewModels;

namespace TalkativeToon.App.Views;

public sealed partial class StageWindow : Window
{
    private MainWindowViewModel? _viewModel;
    private bool _isDraggingAvatar;
    private Point _lastDragPoint;

    public StageWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closed += OnStageClosed;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as MainWindowViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            ApplyWindowChrome(_viewModel.StageBorderless);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_viewModel is not null && e.PropertyName == nameof(MainWindowViewModel.StageBorderless))
        {
            ApplyWindowChrome(_viewModel.StageBorderless);
        }
    }

    private void ApplyWindowChrome(bool borderless)
    {
        SystemDecorations = borderless ? SystemDecorations.None : SystemDecorations.Full;
    }

    private void OnStagePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isDraggingAvatar = true;
            _lastDragPoint = e.GetPosition(this);
        }
    }

    private void OnStagePointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDraggingAvatar || _viewModel is null)
            return;

        var current = e.GetPosition(this);
        double dx = current.X - _lastDragPoint.X;
        double dy = current.Y - _lastDragPoint.Y;
        _lastDragPoint = current;

        _viewModel.NudgeStageAvatarPosition(dx, dy);
    }

    private void OnStagePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDraggingAvatar = false;
    }

    private void OnStagePointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_viewModel is null)
            return;

        double step = e.Delta.Y > 0 ? 0.1 : -0.1;
        _viewModel.AdjustStageAvatarScale(step);
    }

    private void OnStageClosed(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.IsStageOpen = false;
        }
    }
}
