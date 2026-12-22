using TalkativeToon.Core.Models;

namespace TalkativeToon.Platform.Hotkeys;

/// <summary>
/// Manages Toggle and Hold pose-switching semantics on top of any IGlobalHotkeyService.
/// </summary>
public sealed class HotkeyPoseCoordinator : IDisposable
{
    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly Func<string> _getActivePoseId;
    private readonly Action<string> _activatePose;

    private string? _holdReturnPoseId;
    private string? _activeHoldPoseId;
    private bool _disposed;

    public HotkeyPoseCoordinator(
        IGlobalHotkeyService hotkeyService,
        Func<string> getActivePoseId,
        Action<string> activatePose)
    {
        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _getActivePoseId = getActivePoseId ?? throw new ArgumentNullException(nameof(getActivePoseId));
        _activatePose = activatePose ?? throw new ArgumentNullException(nameof(activatePose));

        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        _hotkeyService.HotkeyReleased += OnHotkeyReleased;
    }

    public void SyncPoses(IEnumerable<PoseDefinition> poses)
    {
        ArgumentNullException.ThrowIfNull(poses);

        _hotkeyService.UnregisterAll();
        _holdReturnPoseId = null;
        _activeHoldPoseId = null;

        foreach (var pose in poses)
        {
            if (!string.IsNullOrWhiteSpace(pose.HotkeyGesture))
            {
                _hotkeyService.RegisterPoseHotkey(pose.Id, pose.HotkeyGesture, pose.HotkeyMode);
            }
        }
    }

    private void OnHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        if (e.Mode == HotkeyTriggerMode.Toggle)
        {
            _holdReturnPoseId = null;
            _activeHoldPoseId = null;
            _activatePose(e.PoseId);
            return;
        }

        // Hold mode: remember current pose before temporarily switching
        if (_activeHoldPoseId is null)
        {
            _holdReturnPoseId = _getActivePoseId();
        }

        _activeHoldPoseId = e.PoseId;
        _activatePose(e.PoseId);
    }

    private void OnHotkeyReleased(object? sender, HotkeyEventArgs e)
    {
        if (e.Mode != HotkeyTriggerMode.Hold)
            return;

        if (string.Equals(_activeHoldPoseId, e.PoseId, StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(_holdReturnPoseId))
        {
            var returnPose = _holdReturnPoseId;
            _holdReturnPoseId = null;
            _activeHoldPoseId = null;
            _activatePose(returnPose);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
        _hotkeyService.HotkeyReleased -= OnHotkeyReleased;
        _hotkeyService.Dispose();
    }
}
