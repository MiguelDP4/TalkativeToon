using System.ComponentModel;
using Avalonia.Controls;
using TalkativeToon.App.ViewModels;

namespace TalkativeToon.App.Views;

public sealed partial class StageWindow : Window
{
    private MainWindowViewModel? _viewModel;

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

    private void OnStageClosed(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.IsStageOpen = false;
        }
    }
}
