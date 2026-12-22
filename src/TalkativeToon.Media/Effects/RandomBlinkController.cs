namespace TalkativeToon.Media.Effects;

/// <summary>
/// Generates natural randomized eye-blink intervals for static poses.
/// Deterministic when seeded with a custom Random for unit testing.
/// </summary>
public sealed class RandomBlinkController
{
    private readonly Random _random;
    private readonly double _minIntervalMs;
    private readonly double _maxIntervalMs;
    private readonly double _blinkDurationMs;

    private double _timerMs;
    private double _nextTargetMs;

    public bool IsBlinking { get; private set; }

    public RandomBlinkController(
        double minIntervalMs = 2400.0,
        double maxIntervalMs = 5600.0,
        double blinkDurationMs = 130.0,
        Random? random = null)
    {
        _minIntervalMs = Math.Max(300.0, minIntervalMs);
        _maxIntervalMs = Math.Max(_minIntervalMs + 100.0, maxIntervalMs);
        _blinkDurationMs = Math.Clamp(blinkDurationMs, 40.0, 500.0);
        _random = random ?? Random.Shared;
        Reset();
    }

    public void Reset()
    {
        IsBlinking = false;
        _timerMs = 0.0;
        _nextTargetMs = NextInterval();
    }

    public bool Update(double deltaMs, bool enabled)
    {
        if (!enabled)
        {
            if (IsBlinking)
            {
                Reset();
                return true;
            }

            return false;
        }

        if (deltaMs <= 0.0)
            return false;

        bool previous = IsBlinking;
        _timerMs += deltaMs;

        if (!IsBlinking && _timerMs >= _nextTargetMs)
        {
            IsBlinking = true;
            _timerMs = 0.0;
        }
        else if (IsBlinking && _timerMs >= _blinkDurationMs)
        {
            IsBlinking = false;
            _timerMs = 0.0;
            _nextTargetMs = NextInterval();
        }

        return IsBlinking != previous;
    }

    private double NextInterval() =>
        _minIntervalMs + _random.NextDouble() * (_maxIntervalMs - _minIntervalMs);
}
