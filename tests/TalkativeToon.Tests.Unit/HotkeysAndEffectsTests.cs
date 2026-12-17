using FluentAssertions;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Decoders;
using TalkativeToon.Media.Effects;
using TalkativeToon.Platform.Hotkeys;

namespace TalkativeToon.Tests.Unit;

public sealed class HotkeysAndEffectsTests
{
    private sealed class FakeHotkeyService : IGlobalHotkeyService
    {
        public bool IsSupportedOnCurrentPlatform => true;
        public event EventHandler<HotkeyEventArgs>? HotkeyPressed;
        public event EventHandler<HotkeyEventArgs>? HotkeyReleased;
        public List<(string PoseId, string Gesture, HotkeyTriggerMode Mode)> Registered { get; } = new();

        public bool RegisterPoseHotkey(string poseId, string gesture, HotkeyTriggerMode mode)
        {
            Registered.Add((poseId, gesture, mode));
            return true;
        }

        public void UnregisterAll() => Registered.Clear();
        public void Press(string poseId, HotkeyTriggerMode mode, string gesture) =>
            HotkeyPressed?.Invoke(this, new HotkeyEventArgs(poseId, mode, gesture));
        public void Release(string poseId, HotkeyTriggerMode mode, string gesture) =>
            HotkeyReleased?.Invoke(this, new HotkeyEventArgs(poseId, mode, gesture));
        public void Dispose() => UnregisterAll();
    }

    [Theory]
    [InlineData("ctrl+alt+1", HotkeyModifiers.Control | HotkeyModifiers.Alt, "1", 0x31, "Ctrl+Alt+1")]
    [InlineData("Shift+F2", HotkeyModifiers.Shift, "F2", 0x71, "Shift+F2")]
    [InlineData("f13", HotkeyModifiers.None, "F13", 0x7C, "F13")]
    [InlineData("control+h", HotkeyModifiers.Control, "H", 0x48, "Ctrl+H")]
    [InlineData("Alt+Num5", HotkeyModifiers.Alt, "Num5", 0x65, "Alt+Num5")]
    public void HotkeyGestureParser_ValidGestures_ShouldParseAndNormalize(
        string input, HotkeyModifiers expectedMods, string expectedKey, int expectedVk, string expectedNormalized)
    {
        HotkeyGestureParser.TryParse(input, out var parsed).Should().BeTrue();
        parsed.Should().NotBeNull();
        parsed!.Modifiers.Should().Be(expectedMods);
        parsed.KeyName.Should().Be(expectedKey);
        parsed.VirtualKeyCode.Should().Be(expectedVk);
        parsed.NormalizedGesture.Should().Be(expectedNormalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+A+B")]
    [InlineData("Ctrl+UnknownKey")]
    [InlineData("F25")]
    public void HotkeyGestureParser_InvalidGestures_ShouldReturnFalse(string? input)
    {
        HotkeyGestureParser.TryParse(input, out var parsed).Should().BeFalse();
        parsed.Should().BeNull();
    }

    [Fact]
    public void HotkeyPoseCoordinator_ShouldSupportToggleAndHoldModes()
    {
        var fake = new FakeHotkeyService();
        string activePose = "normal";

        using var coordinator = new HotkeyPoseCoordinator(fake, () => activePose, id => activePose = id);
        coordinator.SyncPoses(new[]
        {
            new PoseDefinition { Id = "normal", Name = "Normal" },
            new PoseDefinition { Id = "happy", Name = "Happy", HotkeyGesture = "Ctrl+Alt+1", HotkeyMode = HotkeyTriggerMode.Toggle },
            new PoseDefinition { Id = "shock", Name = "Shock", HotkeyGesture = "F8", HotkeyMode = HotkeyTriggerMode.Hold }
        });

        fake.Registered.Should().HaveCount(2);

        // Toggle switches and stays
        fake.Press("happy", HotkeyTriggerMode.Toggle, "Ctrl+Alt+1");
        fake.Release("happy", HotkeyTriggerMode.Toggle, "Ctrl+Alt+1");
        activePose.Should().Be("happy");

        // Hold switches while pressed, then returns to "happy" on release
        fake.Press("shock", HotkeyTriggerMode.Hold, "F8");
        activePose.Should().Be("shock");

        fake.Release("shock", HotkeyTriggerMode.Hold, "F8");
        activePose.Should().Be("happy");
    }

    [Fact]
    public void SpeechBounceController_ShouldHopWhenSpeakingAndResetWhenDisabled()
    {
        var bounce = new SpeechBounceController();
        bounce.Update(16, isSpeaking: true, enabled: false);
        bounce.OffsetY.Should().Be(0.0);
        bounce.ScaleX.Should().Be(1.0);
        bounce.ScaleY.Should().Be(1.0);

        // Speech starts -> hops upward (negative Y) with slight vertical stretch
        bounce.Update(40, isSpeaking: true, enabled: true, intensity: 1.2);
        bounce.OffsetY.Should().BeLessThan(0.0);
        bounce.ScaleY.Should().BeGreaterThan(1.0);
        bounce.ScaleX.Should().BeLessThan(1.0);

        // Silent decay returns toward 0
        for (int i = 0; i < 40; i++)
            bounce.Update(50, isSpeaking: false, enabled: true, intensity: 1.2);

        Math.Abs(bounce.OffsetY).Should().BeLessThan(0.2);
        bounce.ScaleY.Should().BeApproximately(1.0, 0.01);
    }

    [Fact]
    public void RandomBlinkController_ShouldBlinkAndRecoverDeterministically()
    {
        var blink = new RandomBlinkController(minIntervalMs: 500, maxIntervalMs: 600, blinkDurationMs: 100, random: new Random(42));
        blink.IsBlinking.Should().BeFalse();

        // Disabled never blinks
        blink.Update(1000, enabled: false).Should().BeFalse();
        blink.IsBlinking.Should().BeFalse();

        // Advance past max interval -> enters blink
        blink.Update(650, enabled: true).Should().BeTrue();
        blink.IsBlinking.Should().BeTrue();

        // Advance past blink duration -> exits blink
        blink.Update(120, enabled: true).Should().BeTrue();
        blink.IsBlinking.Should().BeFalse();

        // Disabling mid-blink resets immediately
        blink.Update(650, enabled: true);
        blink.IsBlinking.Should().BeTrue();
        blink.Update(16, enabled: false).Should().BeTrue();
        blink.IsBlinking.Should().BeFalse();
    }

    [Fact]
    public void ChromaKeyFilter_ShouldRemoveGreenPixelsAndPreserveSubjectPixels()
    {
        // Pixel 0: pure green (B=0, G=255, R=0, A=255)
        // Pixel 1: Kroma Indigo (B=92, G=41, R=33, A=255)
        byte[] pixels = { 0, 255, 0, 255, 92, 41, 33, 255 };

        ChromaKeyFilter.Apply(pixels, "#00FF00");

        pixels[3].Should().Be(0);   // Green removed (alpha = 0)
        pixels[7].Should().Be(255); // Indigo preserved

        ChromaKeyFilter.TryParseHexRgb("#FF1C7293", out byte r, out byte g, out byte b).Should().BeTrue();
        r.Should().Be(0x1C);
        g.Should().Be(0x72);
        b.Should().Be(0x93);
        ChromaKeyFilter.TryParseHexRgb("bad", out _, out _, out _).Should().BeFalse();
    }
}
