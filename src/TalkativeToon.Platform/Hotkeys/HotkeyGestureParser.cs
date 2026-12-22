namespace TalkativeToon.Platform.Hotkeys;

/// <summary>
/// Parses human-readable hotkey strings (e.g. "Ctrl+Alt+1", "Shift+F2", "F8")
/// into cross-platform modifier flags and virtual key codes.
/// </summary>
public static class HotkeyGestureParser
{
    public static bool TryParse(string? gesture, out ParsedHotkey? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(gesture))
            return false;

        var parts = gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            return false;

        var modifiers = HotkeyModifiers.None;
        string? mainKey = null;

        foreach (var rawPart in parts)
        {
            var token = rawPart.ToUpperInvariant();
            switch (token)
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= HotkeyModifiers.Control;
                    break;
                case "ALT":
                    modifiers |= HotkeyModifiers.Alt;
                    break;
                case "SHIFT":
                    modifiers |= HotkeyModifiers.Shift;
                    break;
                default:
                    if (mainKey is not null)
                        return false; // Only one main key allowed
                    mainKey = token;
                    break;
            }
        }

        if (mainKey is null || !TryResolveVirtualKey(mainKey, out int vk, out string canonicalKey))
            return false;

        var normalized = FormatNormalized(modifiers, canonicalKey);
        result = new ParsedHotkey(modifiers, canonicalKey, vk, normalized);
        return true;
    }

    public static string FormatNormalized(HotkeyModifiers modifiers, string canonicalKey)
    {
        var tokens = new List<string>(4);
        if (modifiers.HasFlag(HotkeyModifiers.Control)) tokens.Add("Ctrl");
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) tokens.Add("Alt");
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) tokens.Add("Shift");
        tokens.Add(canonicalKey);
        return string.Join('+', tokens);
    }

    private static bool TryResolveVirtualKey(string token, out int vk, out string canonical)
    {
        vk = 0;
        canonical = string.Empty;

        // Single digit 0-9 -> VK 0x30..0x39
        if (token.Length == 1 && token[0] is >= '0' and <= '9')
        {
            vk = token[0];
            canonical = token;
            return true;
        }

        // Single letter A-Z -> VK 0x41..0x5A
        if (token.Length == 1 && token[0] is >= 'A' and <= 'Z')
        {
            vk = token[0];
            canonical = token;
            return true;
        }

        // Function keys F1-F24 -> VK 0x70..0x87
        if (token.StartsWith('F') && int.TryParse(token[1..], out int fNum) && fNum is >= 1 and <= 24)
        {
            vk = 0x70 + (fNum - 1);
            canonical = $"F{fNum}";
            return true;
        }

        // Numpad 0-9 -> VK 0x60..0x69
        if (token.StartsWith("NUM", StringComparison.Ordinal) &&
            int.TryParse(token[3..], out int numPad) &&
            numPad is >= 0 and <= 9)
        {
            vk = 0x60 + numPad;
            canonical = $"Num{numPad}";
            return true;
        }

        return false;
    }
}
