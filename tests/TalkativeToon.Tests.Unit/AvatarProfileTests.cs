using FluentAssertions;
using TalkativeToon.Core.Models;

namespace TalkativeToon.Tests.Unit;

public sealed class AvatarProfileTests
{
    [Fact]
    public void ResolveMouthPath_ShouldUsePoseOverrideWhenPresent_AndFallbackToDefaultOtherwise()
    {
        var avatar = new AvatarProfile
        {
            Name = "Lesly",
            DefaultPoseId = "idle",
            Phonemes =
            {
                new PhonemeDefinition { Id = "closed", Name = "Cerrada", IsSilence = true },
                new PhonemeDefinition { Id = "a", Name = "A", IsSilence = false }
            },
            DefaultMouthPaths =
            {
                ["closed"] = "mouths/base_closed.png",
                ["a"] = "mouths/base_a.png"
            },
            Poses =
            {
                new PoseDefinition
                {
                    Id = "idle",
                    Name = "Normal",
                    BodyMediaType = BodyMediaType.AnimatedWebP,
                    BodySourcePaths = { "bodies/idle.webp" },
                    Fps = 24,
                    BounceEnabled = true,
                    BlinkEnabled = false,
                    HotkeyGesture = "Ctrl+Alt+1",
                    HotkeyMode = HotkeyTriggerMode.Toggle
                },
                new PoseDefinition
                {
                    Id = "angry",
                    Name = "Enojada",
                    BodyMediaType = BodyMediaType.StaticPng,
                    BodySourcePaths = { "bodies/angry.png" },
                    BlinkEnabled = true,
                    BlinkEyesClosedPath = "bodies/angry_blink.png",
                    MouthTransform = new MouthTransform { OffsetX = 12, OffsetY = -4, ScaleX = 1.1, ScaleY = 1.1, RotationDegrees = 5 },
                    MouthOverrides = { ["a"] = "mouths/angry_a.png" },
                    HotkeyGesture = "Ctrl+Alt+2",
                    HotkeyMode = HotkeyTriggerMode.Hold
                }
            }
        };

        avatar.ResolveMouthPath("angry", "a").Should().Be("mouths/angry_a.png");
        avatar.ResolveMouthPath("angry", "closed").Should().Be("mouths/base_closed.png");
        avatar.ResolveMouthPath("idle", "a").Should().Be("mouths/base_a.png");
        avatar.ResolveMouthPath("unknown-pose", "closed").Should().Be("mouths/base_closed.png");
        avatar.ResolveMouthPath("idle", "missing").Should().BeNull();
        avatar.ResolveMouthPath("idle", " ").Should().BeNull();
    }
}
