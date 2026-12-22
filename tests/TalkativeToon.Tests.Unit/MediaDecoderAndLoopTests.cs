using FluentAssertions;
using SkiaSharp;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Decoders;
using TalkativeToon.Media.Models;
using TalkativeToon.Media.Playback;

namespace TalkativeToon.Tests.Unit;

public sealed class MediaDecoderAndLoopTests : IDisposable
{
    private readonly string _tempDir;

    public MediaDecoderAndLoopTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TalkativeToonMediaUnit_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    private string CreateTestImage(string fileName, SKColor color, SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        var path = Path.Combine(_tempDir, fileName);
        using var bmp = new SKBitmap(32, 32, SKColorType.Bgra8888, SKAlphaType.Premul);
        using (var canvas = new SKCanvas(bmp))
        {
            canvas.Clear(color);
        }

        using var image = SKImage.FromBitmap(bmp);
        using var encoded = image.Encode(format, 95);
        using var fs = File.OpenWrite(path);
        encoded.SaveTo(fs);
        return path;
    }

    [Theory]
    [InlineData("body.png", BodyMediaType.StaticPng)]
    [InlineData("body.webp", BodyMediaType.AnimatedWebP)]
    [InlineData("body.apng", BodyMediaType.Apng)]
    [InlineData("body.gif", BodyMediaType.Gif)]
    [InlineData("body.webm", BodyMediaType.WebmVideo)]
    [InlineData("body.mp4", BodyMediaType.Mp4Video)]
    public void DetectMediaType_SingleFile_ShouldIdentifyFormat(string fileName, BodyMediaType expected)
    {
        var decoder = new SkiaMediaDecoder();
        decoder.DetectMediaType(new[] { fileName }).Should().Be(expected);
    }

    [Fact]
    public void DetectMediaType_MultipleFiles_ShouldReturnPngSequence()
    {
        var decoder = new SkiaMediaDecoder();
        decoder.DetectMediaType(Array.Empty<string>()).Should().Be(BodyMediaType.StaticPng);
        decoder.DetectMediaType(new[] { "f1.png", "f2.png" }).Should().Be(BodyMediaType.PngSequence);
    }

    [Fact]
    public void Decode_StaticPng_WebP_AndPngSequence_ShouldProduceValidFrames()
    {
        var decoder = new SkiaMediaDecoder();

        var png1 = CreateTestImage("frame_01.png", new SKColor(28, 114, 147, 255));
        var png2 = CreateTestImage("frame_02.png", new SKColor(16, 185, 129, 255));
        var png3 = CreateTestImage("frame_03.png", new SKColor(245, 158, 11, 255));
        var webp = CreateTestImage("loop.webp", new SKColor(33, 41, 92, 200), SKEncodedImageFormat.Webp);

        var staticClip = decoder.Decode(new[] { png1 });
        staticClip.MediaType.Should().Be(BodyMediaType.StaticPng);
        staticClip.IsAnimated.Should().BeFalse();
        staticClip.Width.Should().Be(32);
        staticClip.Height.Should().Be(32);
        staticClip.Frames.Should().HaveCount(1);

        var webpClip = decoder.Decode(new[] { webp });
        webpClip.MediaType.Should().Be(BodyMediaType.AnimatedWebP);
        webpClip.Frames.Should().HaveCount(1);

        var seqClip = decoder.Decode(new[] { png3, png1, png2 }, sequenceFps: 20.0);
        seqClip.MediaType.Should().Be(BodyMediaType.PngSequence);
        seqClip.IsAnimated.Should().BeTrue();
        seqClip.Frames.Should().HaveCount(3);
        seqClip.Frames[0].DurationMs.Should().Be(50);
        seqClip.TotalDurationMs.Should().Be(150);
    }

    [Fact]
    public void Decode_InvalidInputs_ShouldThrowExpectedExceptions()
    {
        var decoder = new SkiaMediaDecoder();
        var corruptPath = Path.Combine(_tempDir, "corrupt.png");
        File.WriteAllText(corruptPath, "not an image");

        Action empty = () => decoder.Decode(Array.Empty<string>());
        Action missing = () => decoder.Decode(new[] { Path.Combine(_tempDir, "missing.png") });
        Action missingSeq = () => decoder.Decode(new[] { "nope1.png", "nope2.png" });
        Action corrupt = () => decoder.Decode(new[] { corruptPath });

        empty.Should().Throw<ArgumentException>();
        missing.Should().Throw<FileNotFoundException>();
        missingSeq.Should().Throw<FileNotFoundException>();
        corrupt.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void FrameLoopPlayer_ShouldLoopSeamlesslyAndSupportReset()
    {
        var pixels = new byte[4 * 4 * 4];
        var clip = new DecodedMediaClip(
            BodyMediaType.PngSequence,
            new[]
            {
                new DecodedFrame(4, 4, pixels, 50),
                new DecodedFrame(4, 4, pixels, 50),
                new DecodedFrame(4, 4, pixels, 50)
            });

        var player = new FrameLoopPlayer();
        player.HasClip.Should().BeFalse();
        player.Advance(20).Should().BeFalse();

        player.LoadClip(clip);
        player.HasClip.Should().BeTrue();
        player.IsAnimated.Should().BeTrue();
        player.CurrentFrameIndex.Should().Be(0);
        player.CurrentClip.Should().BeSameAs(clip);
        player.CurrentFrame.Should().BeSameAs(clip.Frames[0]);

        // Below 50ms -> still frame 0
        player.Advance(30).Should().BeFalse();
        player.CurrentFrameIndex.Should().Be(0);

        // +25ms = 55ms -> advances to frame 1
        player.Advance(25).Should().BeTrue();
        player.CurrentFrameIndex.Should().Be(1);

        // +50ms -> advances to frame 2
        player.Advance(50).Should().BeTrue();
        player.CurrentFrameIndex.Should().Be(2);

        // +50ms -> wraps seamlessly back to frame 0
        player.Advance(50).Should().BeTrue();
        player.CurrentFrameIndex.Should().Be(0);

        // Large delta wrap-around protection
        player.Advance(1000).Should().BeTrue();
        player.Reset();
        player.CurrentFrameIndex.Should().Be(0);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
