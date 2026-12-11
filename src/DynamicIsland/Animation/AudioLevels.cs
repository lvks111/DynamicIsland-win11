namespace DynamicIsland.Animation;

/// <summary>Convierte el nivel de audio de una app en la altura de varias barras, de 0 a 1.</summary>
public sealed class AudioLevels
{
    // Referencia del volumen máximo reciente: así una app a bajo volumen mueve las barras igual que una fuerte.
    private const double MinReference = 0.02;
    private const double ReferenceFallSeconds = 6;

    /// <summary>
    /// Delay: muestras de atraso. Contrast: cuánto exagera los golpes (mayor = reacciona solo a los más fuertes).
    /// Gain: altura máxima.
    /// </summary>
    private static readonly (int Delay, double Contrast, double Gain)[] Bars =
    [
        (1, 1.8, 0.80),
        (0, 2.4, 1.00),
        (2, 3.2, 0.90),
    ];

    private readonly double[] _history = new double[3];
    private readonly LevelFollower[] _followers = Bars.Select(_ => new LevelFollower()).ToArray();
    private double _reference = MinReference;

    public int Count => Bars.Length;

    public double this[int bar] => _followers[bar].Value;

    /// <param name="peak">Nivel instantáneo, de 0 a 1.</param>
    /// <param name="seconds">Tiempo desde la muestra anterior.</param>
    public void Advance(double peak, double seconds)
    {
        _reference = Math.Max(MinReference, Math.Max(peak, _reference * Math.Exp(-seconds / ReferenceFallSeconds)));

        for (int i = _history.Length - 1; i > 0; i--)
            _history[i] = _history[i - 1];

        _history[0] = Math.Min(peak / _reference, 1);

        for (int i = 0; i < Bars.Length; i++)
        {
            var (delay, contrast, gain) = Bars[i];
            _followers[i].Advance(Math.Pow(_history[delay], contrast) * gain, seconds);
        }
    }

    public void Reset()
    {
        Array.Clear(_history);

        foreach (LevelFollower follower in _followers)
            follower.Reset(0);
    }
}
