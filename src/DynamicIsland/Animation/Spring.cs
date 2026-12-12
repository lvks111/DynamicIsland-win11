namespace DynamicIsland.Animation;

/// <summary>Damped physical spring, with the same parameters as SwiftUI.</summary>
public sealed class Spring
{
    /// <summary>Approximate duration of the movement, in seconds. Lower = faster.</summary>
    public const double DefaultResponse = 0.38;

    /// <summary>Damping. 1 = no bounce; closer to 0 = more bounce.</summary>
    public const double DefaultDampingRatio = 0.78;

    private const double MaxStep = 0.004;
    private const double PositionThreshold = 0.05;
    private const double VelocityThreshold = 0.5;

    private double _stiffness;
    private double _damping;
    private double _velocity;

    public Spring(double value, double response = DefaultResponse, double dampingRatio = DefaultDampingRatio)
    {
        Value = value;
        Target = value;
        Configure(response, dampingRatio);
    }

    /// <summary>It can also be changed mid-movement.</summary>
    public void Configure(double response, double dampingRatio)
    {
        double frequency = 2 * Math.PI / response;
        _stiffness = frequency * frequency;
        _damping = 2 * dampingRatio * frequency;
    }

    public double Value { get; private set; }

    /// <summary>It can be changed mid-movement: the spring keeps its velocity.</summary>
    public double Target { get; set; }

    public bool IsSettled =>
        Math.Abs(Target - Value) < PositionThreshold && Math.Abs(_velocity) < VelocityThreshold;

    /// <summary>Advances the given time, split into equal sub-steps of at most 4 ms.</summary>
    public void Advance(double seconds)
    {
        int steps = (int)Math.Ceiling(seconds / MaxStep);
        double dt = seconds / steps;

        // Semi-implicit Euler: first the velocity and then the position.
        for (int i = 0; i < steps; i++)
        {
            double acceleration = _stiffness * (Target - Value) - _damping * _velocity;
            _velocity += acceleration * dt;
            Value += _velocity * dt;
        }
    }

    /// <summary>Removes the imperceptible remainder left when settling.</summary>
    public void SnapToTarget()
    {
        Value = Target;
        _velocity = 0;
    }
}
