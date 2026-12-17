using System.Runtime.InteropServices;
using SkiaSharp;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Models;

namespace TalkativeToon.Media.Decoders;

/// <summary>
/// Cross-platform SkiaSharp media decoder supporting:
/// Static PNG, Animated WebP, APNG, GIF, and multi-file PNG sequences with configurable FPS.
/// Preserves full 32-bit RGBA alpha transparency.
/// </summary>
public sealed class SkiaMediaDecoder : IMediaDecoder
{
    public BodyMediaType DetectMediaType(IReadOnlyList<string> sourcePaths)
    {
        if (sourcePaths is null || sourcePaths.Count == 0)
            return BodyMediaType.StaticPng;

        if (sourcePaths.Count > 1)
            return BodyMediaType.PngSequence;

        var ext = Path.GetExtension(sourcePaths[0]).ToLowerInvariant();
        return ext switch
        {
            ".webp" => BodyMediaType.AnimatedWebP,
            ".apng" => BodyMediaType.Apng,
            ".gif" => BodyMediaType.Gif,
            ".webm" => BodyMediaType.WebmVideo,
            ".mp4" => BodyMediaType.Mp4Video,
            _ => BodyMediaType.StaticPng
        };
    }

    public DecodedMediaClip Decode(IReadOnlyList<string> sourcePaths, double sequenceFps = 24.0)
    {
        if (sourcePaths is null || sourcePaths.Count == 0)
            throw new ArgumentException("At least one source file path is required.", nameof(sourcePaths));

        if (sourcePaths.Count > 1)
        {
            return DecodePngSequence(sourcePaths, sequenceFps);
        }

        return DecodeSingleFile(sourcePaths[0], sequenceFps);
    }

    private static DecodedMediaClip DecodePngSequence(IReadOnlyList<string> paths, double fps)
    {
        var clampedFps = Math.Clamp(fps, 1.0, 120.0);
        int frameDurationMs = (int)Math.Round(1000.0 / clampedFps);

        var sortedPaths = paths
            .Where(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (sortedPaths.Count == 0)
            throw new FileNotFoundException("No valid files found in PNG sequence.");

        var frames = new List<DecodedFrame>(sortedPaths.Count);
        foreach (var path in sortedPaths)
        {
            using var bitmap = SKBitmap.Decode(path)
                ?? throw new InvalidDataException($"Unable to decode image file: {path}");

            frames.Add(ToDecodedFrame(bitmap, frameDurationMs));
        }

        return new DecodedMediaClip(BodyMediaType.PngSequence, frames);
    }

    private static DecodedMediaClip DecodeSingleFile(string path, double fallbackFps)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("Media file not found.", path);

        using var stream = File.OpenRead(path);
        using var data = SKData.Create(stream);
        using var codec = SKCodec.Create(data)
            ?? throw new InvalidDataException($"Unsupported or corrupted media file: {path}");

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        int frameCount = Math.Max(1, codec.FrameCount);
        int defaultDurationMs = (int)Math.Round(1000.0 / Math.Clamp(fallbackFps, 1.0, 120.0));

        var ext = Path.GetExtension(path).ToLowerInvariant();
        BodyMediaType mediaType = ext switch
        {
            ".webp" => BodyMediaType.AnimatedWebP,
            ".apng" => BodyMediaType.Apng,
            ".gif" => BodyMediaType.Gif,
            ".png" when frameCount > 1 => BodyMediaType.Apng,
            _ => BodyMediaType.StaticPng
        };

        var frames = new List<DecodedFrame>(frameCount);
        var frameInfos = codec.FrameInfo;

        using var canvasBitmap = new SKBitmap(info);
        for (int i = 0; i < frameCount; i++)
        {
            var options = new SKCodecOptions(i);
            var result = codec.GetPixels(info, canvasBitmap.GetPixels(), options);
            if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            {
                throw new InvalidDataException($"Failed to decode frame {i} from {path}: {result}");
            }

            int durationMs = (frameInfos is not null && i < frameInfos.Length && frameInfos[i].Duration > 0)
                ? frameInfos[i].Duration
                : defaultDurationMs;

            frames.Add(ToDecodedFrame(canvasBitmap, durationMs));
        }

        return new DecodedMediaClip(mediaType, frames);
    }

    private static DecodedFrame ToDecodedFrame(SKBitmap source, int durationMs)
    {
        SKBitmap working = source;
        bool shouldDisposeWorking = false;

        if (source.ColorType != SKColorType.Bgra8888 || source.AlphaType != SKAlphaType.Premul)
        {
            var targetInfo = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
            working = new SKBitmap(targetInfo);
            using var canvas = new SKCanvas(working);
            canvas.Clear(SKColors.Transparent);
            canvas.DrawBitmap(source, 0, 0);
            shouldDisposeWorking = true;
        }

        try
        {
            int byteCount = working.ByteCount;
            var pixels = new byte[byteCount];
            Marshal.Copy(working.GetPixels(), pixels, 0, byteCount);
            return new DecodedFrame(working.Width, working.Height, pixels, durationMs);
        }
        finally
        {
            if (shouldDisposeWorking)
            {
                working.Dispose();
            }
        }
    }
}
