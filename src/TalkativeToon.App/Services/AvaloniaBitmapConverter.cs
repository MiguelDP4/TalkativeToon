using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using TalkativeToon.Media.Models;

namespace TalkativeToon.App.Services;

public static class AvaloniaBitmapConverter
{
    public static WriteableBitmap ToWriteableBitmap(DecodedFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        var bitmap = new WriteableBitmap(
            new PixelSize(frame.Width, frame.Height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using var locked = bitmap.Lock();
        int rowBytes = frame.Width * 4;
        if (locked.RowBytes == rowBytes)
        {
            Marshal.Copy(frame.PixelsBgra8888, 0, locked.Address, frame.PixelsBgra8888.Length);
        }
        else
        {
            for (int y = 0; y < frame.Height; y++)
            {
                Marshal.Copy(
                    frame.PixelsBgra8888,
                    y * rowBytes,
                    locked.Address + y * locked.RowBytes,
                    rowBytes);
            }
        }

        return bitmap;
    }

    public static Bitmap? TryLoadBitmap(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return null;

        try
        {
            using var stream = File.OpenRead(filePath);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }
}
