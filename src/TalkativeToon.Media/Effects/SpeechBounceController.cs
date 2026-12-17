namespace TalkativeToon.Media.Effects;

/// <summary>
/// Produces a subtle veadotube-style spring hop + squash/stretch when speech starts,
/// returning smoothly to rest (OffsetY = 0, ScaleX = 1, ScaleY = 1) when silent or disabled.
/// </summary>
public sealed class SpeechBounceController
{
    private bool _wasSpeaking;
    private double _phase; // 0..1 active hop impulse
    private double _sustainedLift;

    public double OffsetY { get; private set; }
    public double ScaleX { get; private set; } = 1.0;
    public double ScaleY { get; private set; } = 1.0;

    public void Reset()
    {
        _wasSpeaking = false;
        _phase = 0.0;
        _sustainedLift = 0.0;
        OffsetY = 0.0;
        ScaleX = 1.0;
        ScaleY = 1.0;
    }

    public void Update(double deltaMs, bool isSpeaking, bool enabled, double intensity = 1.0)
    {
        if (!enabled || deltaMs <= 0.0)
        {
            Reset();
            return;
        }

        double clampedIntensity = Math.Clamp(intensity, 0.2, 2.5);

        // Trigger a fresh hop impulse when speech transitions from silent -> speaking
        if (isSpeaking && !_wasSpeaking)
        {
            _phase = 1.0;
        }

        _wasSpeaking = isSpeaking;

        double dtSec = Math.Min(deltaMs / 1000.0, 0.1);
        _phase = Math.Max(0.0, _phase - dtSec * 4.5);

        double targetLift = isSpeaking ? 1.0 : 0.0;
        _sustainedLift += (targetLift - _sustainedLift) * Math.Min(1.0, dtSec * 12.0);

        double hopCurve = Math.Sin(_phase * Math.PI); // smooth arch 0 -> 1 -> 0
        OffsetY = -((hopCurve * 14.0) + (_sustainedLift * 4.0)) * clampedIntensity;

        double stretch = hopCurve * 0.06 * clampedIntensity;
        ScaleY = 1.0 + stretch;
        ScaleX = 1.0 - (stretch * 0.65);
    }
}
