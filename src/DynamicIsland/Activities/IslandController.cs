namespace DynamicIsland.Activities;

/// <summary>Ejecuta una acción después de una espera. Devuelve otra acción que la cancela.</summary>
public delegate Action Scheduler(TimeSpan delay, Action action);

/// <summary>Decide qué actividad va en la píldora y cuál en la burbuja secundaria.</summary>
public sealed class IslandController
{
    private readonly Scheduler _schedule;
    private readonly List<IIslandActivity> _activities = [];

    // Temporales en pantalla, con la acción que cancela su cuenta regresiva.
    private readonly Dictionary<IIslandActivity, Action> _showingTransients = [];

    public IslandController(Scheduler schedule)
    {
        _schedule = schedule;
    }

    /// <summary>Actividad de la píldora; null si está vacía.</summary>
    public IIslandActivity? Main { get; private set; }

    /// <summary>La que ocupa la píldora sin contar las temporales; null si no hay.</summary>
    public IIslandActivity? Underlying { get; private set; }

    /// <summary>Actividad de la burbuja; null si no hay.</summary>
    public IIslandActivity? Secondary { get; private set; }

    public event EventHandler? Changed;

    public void Add(IIslandActivity activity)
    {
        _activities.Add(activity);
        activity.Changed += (_, _) => OnActivityChanged(activity);

        if (activity.IsActive)
            OnActivityChanged(activity);
    }

    private void OnActivityChanged(IIslandActivity activity)
    {
        if (activity.IsTransient)
            RestartTransient(activity);

        Update();
    }

    private void RestartTransient(IIslandActivity activity)
    {
        if (_showingTransients.Remove(activity, out Action? cancel))
            cancel();

        if (!activity.IsActive)
            return;

        _showingTransients[activity] = _schedule(activity.Duration, () =>
        {
            _showingTransients.Remove(activity);
            Update();
        });
    }

    private void Update()
    {
        // El orden es estable: a igual prioridad, gana la que se agregó primero.
        IIslandActivity[] persistent = _activities
            .Where(activity => !activity.IsTransient && activity.IsActive)
            .OrderByDescending(activity => activity.Priority)
            .Take(2)
            .ToArray();

        IIslandActivity? transient = _activities
            .Where(_showingTransients.ContainsKey)
            .MaxBy(activity => activity.Priority);

        Underlying = persistent.ElementAtOrDefault(0);
        Main = transient ?? Underlying;

        // Una temporal no desplaza la píldora a la burbuja: solo la cubre por un momento.
        Secondary = persistent.ElementAtOrDefault(1);

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
