namespace TalkativeToon.Media.Decoders;

/// <summary>
/// Pure C# software Chroma Key filter (BGRA8888 premultiplied) for removing
/// solid green/magenta/custom backgrounds from .mp4 video frames.
/// </summary>
public static class ChromaKeyFilter
{
    public static void Apply(byte[] pixelsBgra, string hexColor, double tolerance = 0.34, double softness = 0.12)
    {
        ArgumentNullException.ThrowIfNull(pixelsBgra);
        if (!TryParseHexRgb(hexColor, out byte keyR, out byte keyG, out byte keyB))
        {
            keyR = 0;
            keyG = 255;
            keyB = 0;
        }

        Apply(pixelsBgra, keyR, keyG, keyB, tolerance, softness);
    }

    public static void Apply(byte[] pixelsBgra, byte keyR, byte keyG, byte keyB, double tolerance = 0.34, double softness = 0.12)
    {
        ArgumentNullException.ThrowIfNull(pixelsBgra);

        double maxDist = 441.67295593; // sqrt(255^2 * 3)
        double inner = Math.Clamp(tolerance, 0.05, 0.9) * maxDist;
        double outer = inner + Math.Clamp(softness, 0.01, 0.5) * maxDist;

        for (int i = 0; i + 3 < pixelsBgra.Length; i += 4)
        {
            byte b = pixelsBgra[i];
            byte g = pixelsBgra[i + 1];
            byte r = pixelsBgra[i + 2];
            byte a = pixelsBgra[i + 3];

            double dr = r - keyR;
            double dg = g - keyG;
            double db = b - keyB;
            double dist = Math.Sqrt(dr * dr + dg * dg + db * db);

            if (dist <= inner)
            {
                pixelsBgra[i] = 0;
                pixelsBgra[i + 1] = 0;
                pixelsBgra[i + 2] = 0;
                pixelsBgra[i + 3] = 0;
            }
            else if (dist < outer)
            {
                double factor = (dist - inner) / (outer - inner);
                pixelsBgra[i] = (byte)(b * factor);
                pixelsBgra[i + 1] = (byte)(g * factor);
                pixelsBgra[i + 2] = (byte)(r * factor);
                pixelsBgra[i + 3] = (byte)(a * factor);
            }
        }
    }

    public static bool TryParseHexRgb(string? hex, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(hex))
            return false;

        var clean = hex.Trim().TrimStart('#');
        if (clean.Length == 8)
            clean = clean[2..]; // strip alpha

        if (clean.Length != 6)
            return false;

        return byte.TryParse(clean[0..2], System.Globalization.NumberStyles.HexNumber, null, out r) &&
               byte.TryParse(clean[2..4], System.Globalization.NumberStyles.HexNumber, null, out g) &&
               byte.TryParse(clean[4..6], System.Globalization.NumberStyles.HexNumber, null, out b);
    }
}
