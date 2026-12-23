using TalkativeToon.Core.Models;

namespace TalkativeToon.Media.Effects;

public struct VerletNode
{
    public double X;
    public double Y;
    public double PrevX;
    public double PrevY;
}

/// <summary>
/// Lightweight 2D physics solver for hanging/dangling avatar accessories:
/// - Solid mode: damped spring pendulum rotating rigidly around the top anchor.
/// - Cloth mode: multi-node Verlet rope/cloth chain with distance constraints and gentle breeze.
/// </summary>
public sealed class DanglingPhysicsSolver
{
    private const int ConstraintIterations = 8;
    private const double FixedDt = 1.0 / 60.0;

    private VerletNode[] _nodes = Array.Empty<VerletNode>();
    private double _angleRad;
    private double _angularVelocity;
    private double _timeSeconds;
    private double _accumulatorSec;
    private double _chainLength;
    private int _segmentCount;

    public double CurrentAngleDegrees => _angleRad * (180.0 / Math.PI);
    public ReadOnlySpan<VerletNode> Nodes => _nodes;
    public int SegmentCount => _segmentCount;
    public double ChainLength => _chainLength;

    public DanglingPhysicsSolver(double chainLength = 120.0, int segmentCount = 6)
    {
        InitializeChain(chainLength, segmentCount);
    }

    public void InitializeChain(double chainLength, int segmentCount)
    {
        _chainLength = Math.Max(20.0, chainLength);
        _segmentCount = Math.Clamp(segmentCount, 2, 12);
        _nodes = new VerletNode[_segmentCount + 1];

        double segLen = _chainLength / _segmentCount;
        for (int i = 0; i <= _segmentCount; i++)
        {
            double y = i * segLen;
            _nodes[i] = new VerletNode { X = 0.0, Y = y, PrevX = 0.0, PrevY = y };
        }

        _angleRad = 0.0;
        _angularVelocity = 0.0;
        _accumulatorSec = 0.0;
    }

    public void Reset()
    {
        InitializeChain(_chainLength, _segmentCount);
    }

    public void ApplyImpulse(double impulseX, double impulseY, DanglingPhysicsMode mode)
    {
        if (mode == DanglingPhysicsMode.Solid)
        {
            _angularVelocity += (impulseX * 0.035) + (impulseY * 0.012);
            _angularVelocity = Math.Clamp(_angularVelocity, -14.0, 14.0);
            return;
        }

        for (int i = 1; i < _nodes.Length; i++)
        {
            double weight = (double)i / _segmentCount;
            _nodes[i].PrevX -= impulseX * 0.14 * weight;
            _nodes[i].PrevY -= impulseY * 0.08 * weight;
        }
    }

    public void Step(double deltaMs, double bodyAccelX, double bodyAccelY, DanglingAccessory config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (deltaMs <= 0.0)
            return;

        // Fixed-timestep sub-stepping eliminates Verlet/pendulum jitter caused by variable UI timer intervals
        double frameDt = Math.Min(deltaMs / 1000.0, 0.05);
        _accumulatorSec += frameDt;

        int maxSubSteps = 4;
        int stepsRun = 0;
        while (_accumulatorSec >= FixedDt * 0.5 && stepsRun < maxSubSteps)
        {
            double stepDt = Math.Min(_accumulatorSec, FixedDt);
            _accumulatorSec = Math.Max(0.0, _accumulatorSec - FixedDt);
            StepFixed(stepDt, bodyAccelX, bodyAccelY, config);
            stepsRun++;
        }

        if (stepsRun == 0)
        {
            StepFixed(frameDt, bodyAccelX, bodyAccelY, config);
            _accumulatorSec = 0.0;
        }
    }

    private void StepFixed(double dt, double bodyAccelX, double bodyAccelY, DanglingAccessory config)
    {
        _timeSeconds += dt;

        // Slow, organic ambient breeze (no high-frequency flutter)
        double breeze = config.BreezeStrength * 55.0 * Math.Sin(_timeSeconds * 1.4);

        if (config.PhysicsMode == DanglingPhysicsMode.Solid)
        {
            StepSolidPendulum(dt, bodyAccelX + breeze, bodyAccelY, config);
            return;
        }

        int desiredSegments = Math.Clamp(config.SegmentCount, 3, 10);
        if (_segmentCount != desiredSegments || _nodes.Length != desiredSegments + 1)
        {
            InitializeChain(_chainLength, desiredSegments);
        }

        StepClothChain(dt, bodyAccelX + breeze, bodyAccelY, config);
    }

    private void StepSolidPendulum(double dt, double lateralForce, double verticalForce, DanglingAccessory config)
    {
        double stiffness = Math.Clamp(config.Stiffness, 4.0, 80.0);
        double damping = Math.Clamp(config.Damping, 0.70, 0.99);
        double gravityTerm = Math.Clamp(config.Gravity, 200.0, 2500.0) / 100.0;

        // Scaled restoring torque gives a natural, weighty pendulum swing instead of a high-frequency spring vibration
        double restoringRate = (stiffness + gravityTerm) * 0.42;
        double angularAccel = -restoringRate * Math.Sin(_angleRad)
                              + (lateralForce * 0.018)
                              + (verticalForce * 0.005 * Math.Sin(_angleRad + 0.15));

        _angularVelocity += angularAccel * dt;
        double effectiveDamping = Math.Clamp(damping - 0.03, 0.65, 0.97);
        _angularVelocity *= Math.Pow(effectiveDamping, dt * 60.0);
        _angleRad += _angularVelocity * dt;

        // Prevent microscopic sub-pixel shimmer when effectively at rest
        if (Math.Abs(_angleRad) < 0.0008 && Math.Abs(_angularVelocity) < 0.003 && Math.Abs(lateralForce) < 1.0)
        {
            _angleRad = 0.0;
            _angularVelocity = 0.0;
        }

        double maxAngle = Math.Clamp(config.MaxSwingDegrees, 0.0, 90.0) * (Math.PI / 180.0);
        if (_angleRad > maxAngle)
        {
            _angleRad = maxAngle;
            _angularVelocity *= -0.25;
        }
        else if (_angleRad < -maxAngle)
        {
            _angleRad = -maxAngle;
            _angularVelocity *= -0.25;
        }

        // Sync spine nodes for unified inspection
        double segLen = _chainLength / _segmentCount;
        double sin = Math.Sin(_angleRad);
        double cos = Math.Cos(_angleRad);
        for (int i = 0; i <= _segmentCount; i++)
        {
            double d = i * segLen;
            _nodes[i].X = sin * d;
            _nodes[i].Y = cos * d;
        }
    }

    private void StepClothChain(double dt, double lateralForce, double verticalForce, DanglingAccessory config)
    {
        double damping = Math.Clamp(config.Damping, 0.70, 0.99);
        double gravity = Math.Clamp(config.Gravity, 200.0, 2500.0);
        double stiffnessPull = Math.Clamp(config.Stiffness, 4.0, 60.0) * 0.65;
        double dtSq = dt * dt;

        // Node 0 is pinned to the anchor (0, 0)
        _nodes[0].X = 0;
        _nodes[0].Y = 0;
        _nodes[0].PrevX = 0;
        _nodes[0].PrevY = 0;

        for (int i = 1; i < _nodes.Length; i++)
        {
            double vx = (_nodes[i].X - _nodes[i].PrevX) * damping;
            double vy = (_nodes[i].Y - _nodes[i].PrevY) * damping;

            _nodes[i].PrevX = _nodes[i].X;
            _nodes[i].PrevY = _nodes[i].Y;

            // Gentle restoring pull toward vertical hang proportional to stiffness
            double restoreX = -_nodes[i].X * stiffnessPull;
            double waveScale = 0.4 + 0.6 * ((double)i / _segmentCount);

            _nodes[i].X += vx + (lateralForce * waveScale + restoreX) * dtSq;
            _nodes[i].Y += vy + (gravity + verticalForce) * dtSq;
        }

        double segLen = _chainLength / _segmentCount;
        for (int iter = 0; iter < ConstraintIterations; iter++)
        {
            _nodes[0].X = 0;
            _nodes[0].Y = 0;

            for (int i = 0; i < _segmentCount; i++)
            {
                double dx = _nodes[i + 1].X - _nodes[i].X;
                double dy = _nodes[i + 1].Y - _nodes[i].Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < 1e-6)
                {
                    dx = 0;
                    dy = segLen;
                    dist = segLen;
                }

                double diff = (dist - segLen) / dist;
                if (i == 0)
                {
                    _nodes[i + 1].X -= dx * diff;
                    _nodes[i + 1].Y -= dy * diff;
                }
                else
                {
                    _nodes[i].X += dx * diff * 0.5;
                    _nodes[i].Y += dy * diff * 0.5;
                    _nodes[i + 1].X -= dx * diff * 0.5;
                    _nodes[i + 1].Y -= dy * diff * 0.5;
                }
            }
        }

        // Approximate overall angle from anchor to tip
        var tip = _nodes[^1];
        _angleRad = Math.Atan2(tip.X, Math.Max(1.0, tip.Y));
    }
}
