using TalkativeToon.Core.Models;

namespace TalkativeToon.Media.Models;

public sealed class DecodedFrame
{
    public int Width { get; }
    public int Height { get; }
    public byte[] PixelsBgra8888 { get; }
    public int DurationMs { get; }

    public DecodedFrame(int width, int height, byte[] pixelsBgra8888, int durationMs)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        ArgumentNullException.ThrowIfNull(pixelsBgra8888);

        Width = width;
        Height = height;
        PixelsBgra8888 = pixelsBgra8888;
        DurationMs = Math.Max(10, durationMs);
    }
}

public sealed class DecodedMediaClip
{
    public BodyMediaType MediaType { get; }
    public IReadOnlyList<DecodedFrame> Frames { get; }
    public int Width => Frames.Count > 0 ? Frames[0].Width : 0;
    public int Height => Frames.Count > 0 ? Frames[0].Height : 0;
    public bool IsAnimated => Frames.Count > 1;
    public int TotalDurationMs { get; }

    public DecodedMediaClip(BodyMediaType mediaType, IReadOnlyList<DecodedFrame> frames)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (frames.Count == 0)
            throw new ArgumentException("A media clip must contain at least one frame.", nameof(frames));

        MediaType = mediaType;
        Frames = frames;
        TotalDurationMs = frames.Sum(f => f.DurationMs);
    }
}
