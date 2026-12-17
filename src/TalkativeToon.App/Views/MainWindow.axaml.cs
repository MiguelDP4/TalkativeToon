using Avalonia.Controls;
using TalkativeToon.App.ViewModels;

namespace TalkativeToon.App.Views;

public sealed partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;
    private StageWindow? _stageWindow;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Closing += OnMainWindowClosing;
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

    private void OnMainWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        _viewModel?.SaveWindowDimensions(Width, Height);
        _stageWindow?.Close();
        _viewModel?.Dispose();
    }
}
