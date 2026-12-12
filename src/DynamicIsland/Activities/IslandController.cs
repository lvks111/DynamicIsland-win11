namespace DynamicIsland.Activities;

/// <summary>Runs an action after a delay. Returns another action that cancels it.</summary>
public delegate Action Scheduler(TimeSpan delay, Action action);

/// <summary>Decides which activity goes in the pill and which one in the secondary bubble.</summary>
public sealed class IslandController
{
    private readonly Scheduler _schedule;
    private readonly List<IIslandActivity> _activities = [];

    // Transient ones on screen, with the action that cancels their countdown.
    private readonly Dictionary<IIslandActivity, Action> _showingTransients = [];

    // Activities the user moved from the bubble to the pill: one pinned, and another only while looking at it.
    private IIslandActivity? _pinned;
    private IIslandActivity? _peeked;

    public IslandController(Scheduler schedule)
    {
        _schedule = schedule;
    }

    /// <summary>The activity in the pill; null if it is empty.</summary>
    public IIslandActivity? Main { get; private set; }

    /// <summary>The one that takes the pill, transient ones aside; null if there is none.</summary>
    public IIslandActivity? Underlying { get; private set; }

    /// <summary>The activity in the bubble; null if there is none.</summary>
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

    /// <summary>Brings the bubble to the pill until EndPeek is called.</summary>
    public void Peek()
    {
        if (Secondary is not null)
            Peek(Secondary);
    }

    /// <summary>Brings an activity to the pill, even if it wasn't in the bubble.</summary>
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

    /// <summary>Swaps the bubble and the pill, and leaves them that way.</summary>
    public void Swap()
    {
        if (Secondary is null)
            return;

        _peeked = null;
        _pinned = Secondary;
        Update();
    }

    /// <summary>Makes the swap done by Peek permanent.</summary>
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
        // The order is stable: with equal priority, the one added first wins.
        IIslandActivity[] persistent = _activities
            .Where(activity => !activity.IsTransient && activity.IsActive)
            .OrderByDescending(activity => activity.Priority)
            .ToArray();

        if (persistent.Any(activity => !activity.IsBackground))
            persistent = persistent.Where(activity => !activity.IsBackground).ToArray();

        // If it already gets the pill by priority, there is no need to remember it.
        if (_pinned is { IsActive: false } || _pinned == persistent.FirstOrDefault())
            _pinned = null;

        if (_peeked is { IsActive: false })
            _peeked = null;

        // What takes up the whole island, like the launcher, can't be displaced.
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

        // A transient one doesn't move the pill to the bubble: it only covers it for a moment.
        Secondary = persistent.ElementAtOrDefault(1);

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
