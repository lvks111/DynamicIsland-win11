namespace DynamicIsland.Animation;

/// <summary>Resorte físico amortiguado, con los mismos parámetros que SwiftUI.</summary>
public sealed class Spring
{
    /// <summary>Duración aproximada del movimiento, en segundos. Menor = más rápido.</summary>
    public const double DefaultResponse = 0.38;

    /// <summary>Amortiguación. 1 = sin rebote; más cerca de 0 = más rebote.</summary>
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

    /// <summary>También se puede cambiar en pleno movimiento.</summary>
    public void Configure(double response, double dampingRatio)
    {
        double frequency = 2 * Math.PI / response;
        _stiffness = frequency * frequency;
        _damping = 2 * dampingRatio * frequency;
    }

    public double Value { get; private set; }

    /// <summary>Se puede cambiar en pleno movimiento: el resorte conserva su velocidad.</summary>
    public double Target { get; set; }

    public bool IsSettled =>
        Math.Abs(Target - Value) < PositionThreshold && Math.Abs(_velocity) < VelocityThreshold;

    /// <summary>Avanza el tiempo indicado, dividido en sub-pasos iguales de 4 ms como máximo.</summary>
    public void Advance(double seconds)
    {
        int steps = (int)Math.Ceiling(seconds / MaxStep);
        double dt = seconds / steps;

        // Euler semi-implícito: primero la velocidad y luego la posición.
        for (int i = 0; i < steps; i++)
        {
            double acceleration = _stiffness * (Target - Value) - _damping * _velocity;
            _velocity += acceleration * dt;
            Value += _velocity * dt;
        }
    }

    /// <summary>Elimina el resto imperceptible que queda al asentarse.</summary>
    public void SnapToTarget()
    {
        Value = Target;
        _velocity = 0;
    }
}
