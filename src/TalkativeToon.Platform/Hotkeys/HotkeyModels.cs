using TalkativeToon.Core.Models;

namespace TalkativeToon.Platform.Hotkeys;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Control = 1 << 0,
    Alt = 1 << 1,
    Shift = 1 << 2
}

public sealed record ParsedHotkey(
    HotkeyModifiers Modifiers,
    string KeyName,
    int VirtualKeyCode,
    string NormalizedGesture);

public sealed class HotkeyEventArgs : EventArgs
{
    public string PoseId { get; }
    public HotkeyTriggerMode Mode { get; }
    public string Gesture { get; }

    public HotkeyEventArgs(string poseId, HotkeyTriggerMode mode, string gesture)
    {
        PoseId = poseId;
        Mode = mode;
        Gesture = gesture;
    }
}

public interface IGlobalHotkeyService : IDisposable
{
    bool IsSupportedOnCurrentPlatform { get; }
    event EventHandler<HotkeyEventArgs>? HotkeyPressed;
    event EventHandler<HotkeyEventArgs>? HotkeyReleased;

    bool RegisterPoseHotkey(string poseId, string gesture, HotkeyTriggerMode mode);
    void UnregisterAll();
}
