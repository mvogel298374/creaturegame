using creaturegame.Combat;

namespace creaturegame.Tests.TestSupport;

/// <summary>
/// Captures every emitted <see cref="BattleEvent"/> in order for assertion. Shared across the
/// test suites (replaces the per-file copies). Pair with <c>ConsoleBattleEventEmitter</c> when
/// you also want visible output.
/// </summary>
public sealed class RecordingEmitter(Action<BattleEvent>? onEmit = null) : IBattleEventEmitter
{
    private readonly List<BattleEvent> _events = [];

    public IReadOnlyList<BattleEvent> Events => _events;

    public void Emit(BattleEvent evt)
    {
        _events.Add(evt);
        onEmit?.Invoke(evt);
    }

    public IEnumerable<T> Of<T>()
        where T : BattleEvent => _events.OfType<T>();

    /// <summary>The damage of <paramref name="attacker"/>'s first hit with <paramref name="move"/>.</summary>
    public int FirstDamage(string attacker, string move)
    {
        bool used = false;
        foreach (var e in _events)
        {
            if (e is MoveUsed m)
                used = m.AttackerName == attacker && m.MoveName == move;
            else if (used && e is DamageDealt d)
                return d.Damage;
        }
        throw new InvalidOperationException($"{attacker} never hit with {move}.");
    }

    /// <summary>The events from turn <paramref name="turn"/>'s <see cref="TurnStarted"/> up to the next one.</summary>
    public IReadOnlyList<BattleEvent> InTurn(int turn) =>
        _events
            .SkipWhile(e => e is not TurnStarted t || t.TurnNumber != turn)
            .Skip(1)
            .TakeWhile(e => e is not TurnStarted)
            .ToList();

    /// <summary>The turn of the first event matching <paramref name="match"/>, or -1.</summary>
    public int TurnOf(Func<BattleEvent, bool> match)
    {
        int turn = 0;
        foreach (var e in _events)
        {
            if (e is TurnStarted t)
                turn = t.TurnNumber;
            else if (match(e))
                return turn;
        }
        return -1;
    }
}
