using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Platform.Hotkeys;

/// <summary>
/// Cross-platform global hotkey watcher supporting both KeyDown and KeyUp (for Toggle &amp; Hold modes):
/// - Windows: Win32 GetAsyncKeyState polling (non-intrusive; never steals keys from games or OBS).
/// - Linux X11 / XWayland: XQueryKeymap via libX11.so.6 when DISPLAY is present.
/// - Linux pure Wayland without X11: degrades safely without crashing.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class CrossPlatformGlobalHotkeyService : IGlobalHotkeyService
{
    private sealed class RegisteredBinding
    {
        public required string PoseId { get; init; }
        public required HotkeyTriggerMode Mode { get; init; }
        public required ParsedHotkey Hotkey { get; init; }
        public bool IsDown { get; set; }
    }

    private readonly object _sync = new();
    private readonly List<RegisteredBinding> _bindings = new();
    private readonly Timer _pollTimer;
    private IntPtr _x11Display;
    private bool _disposed;

    public bool IsSupportedOnCurrentPlatform { get; }
    public event EventHandler<HotkeyEventArgs>? HotkeyPressed;
    public event EventHandler<HotkeyEventArgs>? HotkeyReleased;

    public CrossPlatformGlobalHotkeyService()
    {
        if (OperatingSystem.IsWindows())
        {
            IsSupportedOnCurrentPlatform = true;
        }
        else if (OperatingSystem.IsLinux())
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY")))
                {
                    _x11Display = XOpenDisplay(IntPtr.Zero);
                    IsSupportedOnCurrentPlatform = _x11Display != IntPtr.Zero;
                }
            }
            catch
            {
                IsSupportedOnCurrentPlatform = false;
            }
        }

        _pollTimer = new Timer(PollKeys, null, Timeout.Infinite, Timeout.Infinite);
        if (IsSupportedOnCurrentPlatform)
        {
            _pollTimer.Change(30, 30);
        }
    }

    public bool RegisterPoseHotkey(string poseId, string gesture, HotkeyTriggerMode mode)
    {
        if (string.IsNullOrWhiteSpace(poseId) || !HotkeyGestureParser.TryParse(gesture, out var parsed) || parsed is null)
            return false;

        lock (_sync)
        {
            _bindings.RemoveAll(b => string.Equals(b.PoseId, poseId, StringComparison.OrdinalIgnoreCase));
            _bindings.Add(new RegisteredBinding
            {
                PoseId = poseId,
                Mode = mode,
                Hotkey = parsed
            });
        }

        return true;
    }

    public void UnregisterAll()
    {
        lock (_sync)
        {
            _bindings.Clear();
        }
    }

    private void PollKeys(object? state)
    {
        if (_disposed || !IsSupportedOnCurrentPlatform)
            return;

        List<(RegisteredBinding Binding, bool Pressed)>? events = null;

        lock (_sync)
        {
            if (_bindings.Count == 0)
                return;

            foreach (var binding in _bindings)
            {
                bool nowDown = IsHotkeyDown(binding.Hotkey);
                if (nowDown && !binding.IsDown)
                {
                    binding.IsDown = true;
                    events ??= new List<(RegisteredBinding, bool)>();
                    events.Add((binding, true));
                }
                else if (!nowDown && binding.IsDown)
                {
                    binding.IsDown = false;
                    events ??= new List<(RegisteredBinding, bool)>();
                    events.Add((binding, false));
                }
            }
        }

        if (events is not null)
        {
            foreach (var (binding, pressed) in events)
            {
                var args = new HotkeyEventArgs(binding.PoseId, binding.Mode, binding.Hotkey.NormalizedGesture);
                if (pressed)
                    HotkeyPressed?.Invoke(this, args);
                else
                    HotkeyReleased?.Invoke(this, args);
            }
        }
    }

    private bool IsHotkeyDown(ParsedHotkey hotkey)
    {
        if (OperatingSystem.IsWindows())
            return IsWindowsHotkeyDown(hotkey);

        if (OperatingSystem.IsLinux() && _x11Display != IntPtr.Zero)
            return IsX11HotkeyDown(hotkey);

        return false;
    }

    private static bool IsWindowsHotkeyDown(ParsedHotkey hotkey)
    {
        bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
        bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
        bool shift = (GetAsyncKeyState(0x10) & 0x8000) != 0;

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Control) != ctrl) return false;
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt) != alt) return false;
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift) != shift) return false;

        return (GetAsyncKeyState(hotkey.VirtualKeyCode) & 0x8000) != 0;
    }

    private bool IsX11HotkeyDown(ParsedHotkey hotkey)
    {
        var keys = new byte[32];
        XQueryKeymap(_x11Display, keys);

        bool ctrl = IsX11KeySymDown(keys, 0xFFE3) || IsX11KeySymDown(keys, 0xFFE4);
        bool alt = IsX11KeySymDown(keys, 0xFFE9) || IsX11KeySymDown(keys, 0xFFEA);
        bool shift = IsX11KeySymDown(keys, 0xFFE1) || IsX11KeySymDown(keys, 0xFFE2);

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Control) != ctrl) return false;
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt) != alt) return false;
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift) != shift) return false;

        uint keySym = MapToX11KeySym(hotkey.KeyName);
        return keySym != 0 && IsX11KeySymDown(keys, keySym);
    }

    private bool IsX11KeySymDown(byte[] keymap, uint keySym)
    {
        byte keyCode = XKeysymToKeycode(_x11Display, keySym);
        if (keyCode == 0) return false;
        return (keymap[keyCode / 8] & (1 << (keyCode % 8))) != 0;
    }

    private static uint MapToX11KeySym(string keyName)
    {
        if (keyName.Length == 1 && keyName[0] is >= '0' and <= '9')
            return keyName[0];
        if (keyName.Length == 1 && keyName[0] is >= 'A' and <= 'Z')
            return (uint)char.ToLowerInvariant(keyName[0]);
        if (keyName.StartsWith('F') && int.TryParse(keyName[1..], out int f) && f is >= 1 and <= 24)
            return (uint)(0xFFBE + (f - 1));
        if (keyName.StartsWith("Num", StringComparison.Ordinal) && int.TryParse(keyName[3..], out int n) && n is >= 0 and <= 9)
            return (uint)(0xFFB0 + n);
        return 0;
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("libX11.so.6")]
    private static extern IntPtr XOpenDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(IntPtr display);

    [DllImport("libX11.so.6")]
    private static extern int XQueryKeymap(IntPtr display, [Out] byte[] keysReturn);

    [DllImport("libX11.so.6")]
    private static extern byte XKeysymToKeycode(IntPtr display, uint keysym);

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _pollTimer.Dispose();
        UnregisterAll();

        if (_x11Display != IntPtr.Zero)
        {
            try { XCloseDisplay(_x11Display); } catch { }
            _x11Display = IntPtr.Zero;
        }
    }
}
