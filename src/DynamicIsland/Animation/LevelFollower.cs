namespace DynamicIsland.Animation;

/// <summary>Sigue un nivel de audio: sube rápido y baja lento, como un vúmetro.</summary>
public sealed class LevelFollower
{
    private const double AttackSeconds = 0.04;
    private const double ReleaseSeconds = 0.18;

    public double Value { get; private set; }

    public void Advance(double target, double seconds)
    {
        double time = target > Value ? AttackSeconds : ReleaseSeconds;

        // Exponencial: el resultado no depende de los FPS.
        Value += (target - Value) * (1 - Math.Exp(-seconds / time));
    }

    public void Reset(double value) => Value = value;
}
