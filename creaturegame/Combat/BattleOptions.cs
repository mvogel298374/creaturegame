using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>The optional inputs of a <see cref="Battle"/>; the defaults are a wild battle under Gen 1 rules.</summary>
public sealed record BattleOptions
{
    /// <summary>The moves Metronome can call. Null = none.</summary>
    public IReadOnlyList<Attack>? MovePool { get; init; }

    /// <summary>Null = <see cref="Gen1BattleRules"/>.</summary>
    public IBattleRules? Rules { get; init; }

    public IBattleEventEmitter? Emitter { get; init; }

    /// <summary>Null = unseeded.</summary>
    public IRandomSource? Rng { get; init; }

    public CarriedStatus? PlayerEntryStatus { get; init; }

    public Bag? PlayerBag { get; init; }

    public bool Escapable { get; init; } = true;

    /// <summary>A trainer owns the foe.</summary>
    public bool TrainerBattle { get; init; }

    /// <summary>Roguelite tuning, not a generation seam (GENERATION_SEAMS.md). Null = no change.</summary>
    public RunRules? RunRules { get; init; }

    /// <summary>The battle's player must be its current Lead. Null = a faint ends the battle.</summary>
    public Party? PlayerParty { get; init; }

    /// <summary>The items the foe's trainer can use. Null = none.</summary>
    public TrainerItemStock? FoeItems { get; init; }
}
