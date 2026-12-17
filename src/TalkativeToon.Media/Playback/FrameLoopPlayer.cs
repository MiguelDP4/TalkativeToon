using TalkativeToon.Media.Models;

namespace TalkativeToon.Media.Playback;

/// <summary>
/// Deterministic frame loop player for animated body poses.
/// Advances independently of the mouth layer and loops seamlessly back to frame 0.
/// </summary>
public sealed class FrameLoopPlayer
{
    private DecodedMediaClip? _clip;
    private int _currentFrameIndex;
    private double _accumulatedMs;

    public bool HasClip => _clip is not null;
    public bool IsAnimated => _clip is { IsAnimated: true };
    public int CurrentFrameIndex => _currentFrameIndex;
    public DecodedFrame? CurrentFrame => _clip is not null ? _clip.Frames[_currentFrameIndex] : null;
    public DecodedMediaClip? CurrentClip => _clip;

    public void LoadClip(DecodedMediaClip? clip)
    {
        _clip = clip;
        _currentFrameIndex = 0;
        _accumulatedMs = 0.0;
    }

    public void Reset()
    {
        _currentFrameIndex = 0;
        _accumulatedMs = 0.0;
    }

    /// <summary>
    /// Advances playback by deltaMs. Returns true if the active frame index changed.
    /// </summary>
    public bool Advance(double deltaMs)
    {
        if (_clip is null || !_clip.IsAnimated || deltaMs <= 0.0)
            return false;

        int previousIndex = _currentFrameIndex;
        _accumulatedMs += deltaMs;

        // Prevent runaway loops if the app was suspended
        if (_clip.TotalDurationMs > 0 && _accumulatedMs >= _clip.TotalDurationMs * 4.0)
        {
            _accumulatedMs %= _clip.TotalDurationMs;
        }

        while (_accumulatedMs >= _clip.Frames[_currentFrameIndex].DurationMs)
        {
            _accumulatedMs -= _clip.Frames[_currentFrameIndex].DurationMs;
            _currentFrameIndex = (_currentFrameIndex + 1) % _clip.Frames.Count;
        }

        return _currentFrameIndex != previousIndex;
    }
}
