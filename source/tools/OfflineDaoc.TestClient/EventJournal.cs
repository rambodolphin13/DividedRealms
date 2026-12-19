namespace OfflineDaoc.TestClient;

// Sequence assignment, retention and snapshots share one lock. A reader must never see a cursor for a
// packet which hasn't been inserted yet. Retain the current action through all of its interactive pages.
// DR-719: 5,000 events was less than one Master Level group trial (about 6,000), so the final
// "was the trial won" read over the whole run came back truncated and every such scenario ended BLOCKED.
// A run now keeps 100,000 events (a few tens of MB at most) before the oldest are dropped.
public sealed class EventJournal(int capacity = 100_000, int actionLimit = 250_000)
{
    readonly LinkedList<GameEvent> _events = new();
    long _seq, _actionStart = long.MaxValue;

    public long LastSeq { get { lock (_events) return _seq; } }

    public void BeginAction()
    {
        lock (_events)
        {
            _actionStart = _seq;
            Trim();
        }
    }

    public void Record(long elapsed, string kind, object data)
    {
        lock (_events)
        {
            _events.AddLast(new GameEvent(++_seq, elapsed, kind, data));
            Trim();
        }
    }

    void Trim()
    {
        while (_events.Count > capacity && (_events.First.Value.Seq <= _actionStart || _events.Count > actionLimit))
            _events.RemoveFirst();
    }

    public EventBatch Read(long since, ISet<string> kinds = null, long? until = null, int limit = 200, object result = null)
    {
        lock (_events)
        {
            long end = Math.Min(_seq, until ?? _seq);
            if (since < 0 || end < since || limit < 1)
                throw new ArgumentException("Use 0 <= since <= until <= latest cursor and a positive limit.");
            long availableAfter = _events.First?.Value.Seq - 1 ?? _seq;
            long dropped = Math.Max(0, Math.Min(end, availableAfter) - since);
            var events = _events.Where(e => e.Seq > since && e.Seq <= end && (kinds == null || kinds.Contains(e.Kind))).ToList();
            return new EventBatch(since, end, events, dropped, Math.Min(limit, 5000), result);
        }
    }
}

public sealed record EventBatch(long Since, long Until, List<GameEvent> Events, long Dropped, int Limit, object Result)
{
    // Scenario assertions inspect the complete window. Interactive pages return a continuation cursor.
    public object Render(bool complete)
    {
        bool more = !complete && Events.Count > Limit;
        return new
        {
            result = Result, since = Since, cursor = more ? Events[Limit - 1].Seq : Until, until = Until,
            more, truncated = Dropped > 0, dropped = Dropped, events = more ? Events.Take(Limit) : Events
        };
    }

    // NPCs normally send a final combat packet at zero health. Players also send an explicit death packet.
    public (bool Dead, bool ByPlayer, long? Sequence) DeathOf(int oid, int player)
    {
        foreach (var e in Events)
        {
            if (e.Data is not IDictionary<string, object> data)
                continue;
            bool Is(string key, int value) => data.TryGetValue(key, out object v) && v is int n && n == value;
            if (e.Kind == "death" && Is("oid", oid))
                return (true, Is("killer", player), e.Seq);
            if (e.Kind == "combat" && Is("defender", oid) && Is("health", 0))
                return (true, Is("attacker", player), e.Seq);
        }
        return (false, false, null);
    }
}
