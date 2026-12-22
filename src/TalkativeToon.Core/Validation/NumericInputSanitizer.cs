using System.Globalization;
using System.Text;

namespace TalkativeToon.Core.Validation;

/// <summary>
/// Strictly filters and parses numeric user input (blocking letters and invalid symbols),
/// supporting optional negative signs, optional decimal points (normalizing ',' to '.'),
/// and safe bounds clamping against NaN / Infinity / empty strings.
/// </summary>
public static class NumericInputSanitizer
{
    public static string SanitizeText(string? raw, bool allowNegative, bool allowDecimal)
    {
        if (string.IsNullOrEmpty(raw))
            return string.Empty;

        var sb = new StringBuilder(raw.Length);
        bool hasDecimal = false;
        bool hasSign = false;

        foreach (char ch in raw)
        {
            if (ch is >= '0' and <= '9')
            {
                sb.Append(ch);
            }
            else if (ch == '-' && allowNegative && !hasSign && sb.Length == 0)
            {
                sb.Append('-');
                hasSign = true;
            }
            else if ((ch == '.' || ch == ',') && allowDecimal && !hasDecimal)
            {
                sb.Append('.');
                hasDecimal = true;
            }
        }

        return sb.ToString();
    }

    public static bool TryParseClamped(
        string? raw,
        double minValue,
        double maxValue,
        bool allowDecimal,
        out double value)
    {
        value = 0.0;
        bool allowNegative = minValue < 0.0;
        var sanitized = SanitizeText(raw, allowNegative, allowDecimal);

        if (string.IsNullOrEmpty(sanitized) || sanitized is "-" or "." or "-.")
            return false;

        if (!double.TryParse(sanitized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double parsed))
            return false;

        if (double.IsNaN(parsed) || double.IsInfinity(parsed))
            return false;

        if (!allowDecimal)
            parsed = Math.Round(parsed);

        value = Math.Clamp(parsed, minValue, maxValue);
        return true;
    }

    public static string FormatValue(double value, int decimalPlaces)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            value = 0.0;

        int places = Math.Clamp(decimalPlaces, 0, 4);
        return value.ToString($"F{places}", CultureInfo.InvariantCulture);
    }
}
