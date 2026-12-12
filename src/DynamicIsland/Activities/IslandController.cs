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

    // Actividades que el usuario pasó de la burbuja a la píldora: una fija, y otra solo mientras la mira.
    private IIslandActivity? _pinned;
    private IIslandActivity? _peeked;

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
        activity.Reclaimed += (_, _) => OnReclaimed(activity);

        if (activity.IsActive)
            OnActivityChanged(activity);
    }

    /// <summary>Trae la burbuja a la píldora hasta que se llame a EndPeek.</summary>
    public void Peek()
    {
        if (Secondary is not null)
            Peek(Secondary);
    }

    /// <summary>Trae una actividad a la píldora, aunque ni siquiera estuviera en la burbuja.</summary>
    public void Peek(IIslandActivity activity)
    {
        _peeked = activity;
        Update();
    }

    public void EndPeek()
    {
        if (_peeked is null)
            return;

        _peeked = null;
        Update();
    }

    /// <summary>Intercambia la burbuja y la píldora, y las deja así.</summary>
    public void Swap()
    {
        if (Secondary is null)
            return;

        _peeked = null;
        _pinned = Secondary;
        Update();
    }

    /// <summary>Deja fijo el intercambio hecho por Peek.</summary>
    public void PinPeeked()
    {
        if (_peeked is null)
            return;

        _pinned = _peeked;
        _peeked = null;
        Update();
    }

    private void OnReclaimed(IIslandActivity activity)
    {
        if (_pinned is null || _pinned == activity)
            return;

        _pinned = null;
        Update();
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
            .ToArray();

        if (persistent.Any(activity => !activity.IsBackground))
            persistent = persistent.Where(activity => !activity.IsBackground).ToArray();

        // Si ya le toca la píldora por prioridad, no hace falta recordarla.
        if (_pinned is { IsActive: false } || _pinned == persistent.FirstOrDefault())
            _pinned = null;

        if (_peeked is { IsActive: false })
            _peeked = null;

        // Lo que ocupa la isla entero, como el lanzador, no se puede desplazar.
        if (persistent is [{ IsAlwaysExpanded: false }, _, ..])
        {
            if (_peeked is not null)
                persistent = [_peeked, .. persistent.Where(activity => activity != _peeked)];
            else if (persistent[1] == _pinned)
                (persistent[0], persistent[1]) = (persistent[1], persistent[0]);
        }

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
