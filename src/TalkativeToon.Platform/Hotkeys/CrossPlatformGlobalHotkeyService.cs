using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Platform.Hotkeys;

/// <summary>
/// Cross-platform global hotkey service using official OS APIs:
/// - Windows: official Win32 RegisterHotKey / UnregisterHotKey on a dedicated message thread
///   (zero keylogger-style GetAsyncKeyState polling, avoiding Defender heuristics).
/// - Linux X11 / XWayland: XQueryKeymap via libX11.so.6 when DISPLAY is present.
/// - Linux pure Wayland without X11: degrades safely without crashing.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class CrossPlatformGlobalHotkeyService : IGlobalHotkeyService
{
    private const uint WmHotkey = 0x0312;
    private const uint WmAppSync = 0x8001;
    private const uint WmQuit = 0x0012;

    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;

    private sealed class RegisteredBinding
    {
        public required int RegistrationId { get; init; }
        public required string PoseId { get; init; }
        public required HotkeyTriggerMode Mode { get; init; }
        public required ParsedHotkey Hotkey { get; init; }
        public bool IsDown { get; set; }
        public DateTime LastRepeatUtc { get; set; }
    }

    private readonly object _sync = new();
    private readonly List<RegisteredBinding> _bindings = new();
    private readonly Timer? _watchdogOrX11Timer;
    private readonly Thread? _winMessageThread;
    private readonly ManualResetEventSlim? _winThreadReady;

    private uint _winThreadId;
    private int _nextRegistrationId = 1;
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
            _winThreadReady = new ManualResetEventSlim(false);
            _winMessageThread = new Thread(RunWindowsMessageLoop)
            {
                IsBackground = true,
                Name = "TalkativeToon.Win32Hotkeys"
            };
            _winMessageThread.Start();
            _winThreadReady.Wait(1000);

            // Watchdog for releasing Hold-mode hotkeys once WM_HOTKEY repeats stop
            _watchdogOrX11Timer = new Timer(CheckWindowsHoldReleases, null, 80, 80);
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

            if (IsSupportedOnCurrentPlatform)
            {
                _watchdogOrX11Timer = new Timer(PollX11Keys, null, 30, 30);
            }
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
                RegistrationId = _nextRegistrationId++,
                PoseId = poseId,
                Mode = mode,
                Hotkey = parsed
            });
        }

        SignalWindowsResync();
        return true;
    }

    public void UnregisterAll()
    {
        lock (_sync)
        {
            _bindings.Clear();
        }

        SignalWindowsResync();
    }

    private void SignalWindowsResync()
    {
        if (OperatingSystem.IsWindows() && _winThreadId != 0 && !_disposed)
        {
            PostThreadMessageW(_winThreadId, WmAppSync, IntPtr.Zero, IntPtr.Zero);
        }
    }

    private void RunWindowsMessageLoop()
    {
        _winThreadId = GetCurrentThreadId();
        var activeWinIds = new List<int>();

        // Force creation of the thread message queue before signaling ready
        PeekMessageW(out _, IntPtr.Zero, 0, 0, 0);
        _winThreadReady?.Set();

        while (GetMessageW(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            if (msg.Message == WmAppSync)
            {
                foreach (var id in activeWinIds)
                    UnregisterHotKey(IntPtr.Zero, id);
                activeWinIds.Clear();

                List<RegisteredBinding> snapshot;
                lock (_sync)
                {
                    snapshot = _bindings.ToList();
                }

                foreach (var binding in snapshot)
                {
                    uint mods = 0;
                    if (binding.Hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt)) mods |= ModAlt;
                    if (binding.Hotkey.Modifiers.HasFlag(HotkeyModifiers.Control)) mods |= ModControl;
                    if (binding.Hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift)) mods |= ModShift;
                    if (binding.Mode == HotkeyTriggerMode.Toggle) mods |= ModNoRepeat;

                    if (RegisterHotKey(IntPtr.Zero, binding.RegistrationId, mods, (uint)binding.Hotkey.VirtualKeyCode))
                    {
                        activeWinIds.Add(binding.RegistrationId);
                    }
                }
            }
            else if (msg.Message == WmHotkey)
            {
                int id = msg.WParam.ToInt32();
                RegisteredBinding? matched;
                bool shouldFirePressed = false;

                lock (_sync)
                {
                    matched = _bindings.FirstOrDefault(b => b.RegistrationId == id);
                    if (matched is not null)
                    {
                        if (matched.Mode == HotkeyTriggerMode.Toggle)
                        {
                            shouldFirePressed = true;
                        }
                        else
                        {
                            matched.LastRepeatUtc = DateTime.UtcNow;
                            if (!matched.IsDown)
                            {
                                matched.IsDown = true;
                                shouldFirePressed = true;
                            }
                        }
                    }
                }

                if (matched is not null && shouldFirePressed)
                {
                    HotkeyPressed?.Invoke(this, new HotkeyEventArgs(matched.PoseId, matched.Mode, matched.Hotkey.NormalizedGesture));
                }
            }
        }

        foreach (var id in activeWinIds)
            UnregisterHotKey(IntPtr.Zero, id);
    }

    private void CheckWindowsHoldReleases(object? state)
    {
        if (_disposed)
            return;

        List<RegisteredBinding>? released = null;
        var now = DateTime.UtcNow;

        lock (_sync)
        {
            foreach (var binding in _bindings)
            {
                if (binding.Mode == HotkeyTriggerMode.Hold &&
                    binding.IsDown &&
                    (now - binding.LastRepeatUtc).TotalMilliseconds >= 560)
                {
                    binding.IsDown = false;
                    released ??= new List<RegisteredBinding>();
                    released.Add(binding);
                }
            }
        }

        if (released is not null)
        {
            foreach (var binding in released)
            {
                HotkeyReleased?.Invoke(this, new HotkeyEventArgs(binding.PoseId, binding.Mode, binding.Hotkey.NormalizedGesture));
            }
        }
    }

    private void PollX11Keys(object? state)
    {
        if (_disposed || _x11Display == IntPtr.Zero)
            return;

        List<(RegisteredBinding Binding, bool Pressed)>? events = null;

        lock (_sync)
        {
            if (_bindings.Count == 0)
                return;

            foreach (var binding in _bindings)
            {
                bool nowDown = IsX11HotkeyDown(binding.Hotkey);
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

    [StructLayout(LayoutKind.Sequential)]
    private struct WinMsg
    {
        public IntPtr Hwnd;
        public uint Message;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public int PtX;
        public int PtY;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern int GetMessageW(out WinMsg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool PeekMessageW(out WinMsg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessageW(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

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
        _watchdogOrX11Timer?.Dispose();

        lock (_sync)
        {
            _bindings.Clear();
        }

        if (OperatingSystem.IsWindows() && _winThreadId != 0)
        {
            PostThreadMessageW(_winThreadId, WmQuit, IntPtr.Zero, IntPtr.Zero);
            _winMessageThread?.Join(500);
        }

        _winThreadReady?.Dispose();

        if (_x11Display != IntPtr.Zero)
        {
            try { XCloseDisplay(_x11Display); } catch { }
            _x11Display = IntPtr.Zero;
        }
    }
}
