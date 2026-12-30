namespace creaturegame.Creatures;

/// <summary>How a generation's PC works.</summary>
public sealed record PcRules(int Capacity, bool TakingOutRecalculatesStats)
{
    public static readonly PcRules None = new(Capacity: 0, TakingOutRecalculatesStats: false);
}

/// <summary>The run's PC: owned creatures outside the <see cref="Party"/> (<c>ENCOUNTER_DESIGN.md</c> §4).</summary>
public sealed class PokemonStorage(PcRules rules)
{
    private readonly List<Creature> _stored = [];

    public int Capacity => rules.Capacity;

    /// <summary>In the order they were stored.</summary>
    public IReadOnlyList<Creature> Stored => _stored;

    public bool IsEmpty => _stored.Count == 0;

    public bool IsFull => _stored.Count >= Capacity;

    /// <summary>Stores the creature as it is; false, with no change, when full.</summary>
    public bool Store(Creature creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        if (IsFull)
            return false;
        _stored.Add(creature);
        return true;
    }

    /// <summary>Removes and returns the creature with this <see cref="Creature.Id"/>, or null.</summary>
    public Creature? TakeOut(int id)
    {
        int index = _stored.FindIndex(c => c.Id == id);
        if (index < 0)
            return null;
        var creature = _stored[index];
        _stored.RemoveAt(index);
        if (rules.TakingOutRecalculatesStats)
        {
            int hp = creature.Attributes.HP;
            creature.CalculateStats();
            creature.Attributes.HP = hp;
        }
        return creature;
    }
}
