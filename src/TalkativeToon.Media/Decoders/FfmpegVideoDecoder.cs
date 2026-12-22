using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Models;

namespace TalkativeToon.Media.Decoders;

/// <summary>
/// Cross-platform lightweight video decoder for .webm (VP8/VP9 with alpha) and .mp4
/// using system FFmpeg/FFprobe. Supports optional software Chroma Key for opaque .mp4 loops.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class FfmpegVideoDecoder
{
    public const int MaxVideoFrames = 360; // Guard RAM usage on very long clips (~15s @ 24fps)

    public bool IsFfmpegAvailable()
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = "-version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            proc?.WaitForExit(2000);
            return proc is { ExitCode: 0 };
        }
        catch
        {
            return false;
        }
    }

    public DecodedMediaClip DecodeVideo(
        string videoPath,
        double targetFps = 24.0,
        bool applyChromaKey = false,
        string chromaKeyHex = "#00FF00")
    {
        if (!File.Exists(videoPath))
            throw new FileNotFoundException("Video file not found.", videoPath);

        if (!IsFfmpegAvailable())
            throw new InvalidOperationException("FFmpeg is required to decode .webm/.mp4 videos. Please install FFmpeg and ensure it is on PATH.");

        var (width, height, fps) = ProbeVideoMetadata(videoPath, targetFps);
        double effectiveFps = Math.Clamp(fps > 0 ? Math.Min(fps, 30.0) : targetFps, 1.0, 30.0);
        int frameDurationMs = (int)Math.Round(1000.0 / effectiveFps);

        // Scale down oversized 4K videos to max 720px height to keep RAM low during streams
        int outHeight = height > 720 ? 720 : height;
        int outWidth = (int)Math.Round((double)width * outHeight / height);
        outWidth = Math.Max(2, outWidth - (outWidth % 2));
        outHeight = Math.Max(2, outHeight - (outHeight % 2));

        var ext = Path.GetExtension(videoPath).ToLowerInvariant();
        string inputCodecHint = ext == ".webm" ? "-c:v libvpx-vp9 " : string.Empty;
        string args = $"{inputCodecHint}-i \"{videoPath}\" -vf \"fps={effectiveFps.ToString(CultureInfo.InvariantCulture)},scale={outWidth}:{outHeight}\" -f rawvideo -pix_fmt bgra -";

        var frames = DecodeRawBgraFrames(args, outWidth, outHeight, frameDurationMs, applyChromaKey, chromaKeyHex);
        if (frames.Count == 0 && !string.IsNullOrEmpty(inputCodecHint))
        {
            // Retry without explicit vp9 hint (for vp8 webm)
            args = $"-i \"{videoPath}\" -vf \"fps={effectiveFps.ToString(CultureInfo.InvariantCulture)},scale={outWidth}:{outHeight}\" -f rawvideo -pix_fmt bgra -";
            frames = DecodeRawBgraFrames(args, outWidth, outHeight, frameDurationMs, applyChromaKey, chromaKeyHex);
        }

        if (frames.Count == 0)
            throw new InvalidDataException($"No frames could be decoded from video: {videoPath}");

        var mediaType = ext == ".webm" ? BodyMediaType.WebmVideo : BodyMediaType.Mp4Video;
        return new DecodedMediaClip(mediaType, frames);
    }

    private static List<DecodedFrame> DecodeRawBgraFrames(
        string args,
        int width,
        int height,
        int frameDurationMs,
        bool applyChromaKey,
        string chromaKeyHex)
    {
        var frames = new List<DecodedFrame>();
        int frameByteSize = width * height * 4;

        using var proc = Process.Start(new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        });

        if (proc is null)
            return frames;

        var stdout = proc.StandardOutput.BaseStream;
        while (frames.Count < MaxVideoFrames)
        {
            var buffer = new byte[frameByteSize];
            int totalRead = 0;
            while (totalRead < frameByteSize)
            {
                int read = stdout.Read(buffer, totalRead, frameByteSize - totalRead);
                if (read == 0)
                    break;
                totalRead += read;
            }

            if (totalRead < frameByteSize)
                break;

            if (applyChromaKey)
            {
                ChromaKeyFilter.Apply(buffer, chromaKeyHex);
            }

            frames.Add(new DecodedFrame(width, height, buffer, frameDurationMs));
        }

        try
        {
            if (!proc.HasExited)
                proc.Kill();
        }
        catch
        {
            // Ignore process exit race
        }

        return frames;
    }

    private static (int Width, int Height, double Fps) ProbeVideoMetadata(string videoPath, double fallbackFps)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "ffprobe",
                Arguments = $"-v error -select_streams v:0 -show_entries stream=width,height,r_frame_rate -of csv=p=0 \"{videoPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (proc is null)
                return (512, 512, fallbackFps);

            string output = proc.StandardOutput.ReadToEnd().Trim();
            proc.WaitForExit(3000);

            var parts = output.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length >= 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h))
            {
                double fps = fallbackFps;
                if (parts.Length >= 3)
                {
                    var rateParts = parts[2].Split('/');
                    if (rateParts.Length == 2 &&
                        double.TryParse(rateParts[0], CultureInfo.InvariantCulture, out double num) &&
                        double.TryParse(rateParts[1], CultureInfo.InvariantCulture, out double den) &&
                        den > 0)
                    {
                        fps = num / den;
                    }
                    else if (double.TryParse(parts[2], CultureInfo.InvariantCulture, out double direct))
                    {
                        fps = direct;
                    }
                }

                return (Math.Max(16, w), Math.Max(16, h), fps);
            }
        }
        catch
        {
            // Fallback dimensions
        }

        return (512, 512, fallbackFps);
    }
}

public sealed class CompositeMediaDecoder : IMediaDecoder
{
    private readonly SkiaMediaDecoder _skiaDecoder = new();
    private readonly FfmpegVideoDecoder _videoDecoder = new();

    public BodyMediaType DetectMediaType(IReadOnlyList<string> sourcePaths) =>
        _skiaDecoder.DetectMediaType(sourcePaths);

    public DecodedMediaClip Decode(IReadOnlyList<string> sourcePaths, double sequenceFps = 24.0) =>
        Decode(sourcePaths, sequenceFps, applyChromaKey: false, chromaKeyHex: "#00FF00");

    public DecodedMediaClip Decode(
        IReadOnlyList<string> sourcePaths,
        double sequenceFps,
        bool applyChromaKey,
        string chromaKeyHex)
    {
        var type = DetectMediaType(sourcePaths);
        if (type is BodyMediaType.WebmVideo or BodyMediaType.Mp4Video)
        {
            return _videoDecoder.DecodeVideo(sourcePaths[0], sequenceFps, applyChromaKey, chromaKeyHex);
        }

        return _skiaDecoder.Decode(sourcePaths, sequenceFps);
    }
}
