namespace DynamicIsland.Animation;

/// <summary>Follows an audio level: it rises fast and falls slowly, like a VU meter.</summary>
public sealed class LevelFollower
{
    private const double AttackSeconds = 0.04;
    private const double ReleaseSeconds = 0.18;

    public double Value { get; private set; }

    public void Advance(double target, double seconds)
    {
        double time = target > Value ? AttackSeconds : ReleaseSeconds;

        // Exponential: the result doesn't depend on the frame rate.
        Value += (target - Value) * (1 - Math.Exp(-seconds / time));
    }

    public void Reset(double value) => Value = value;
}
