using creaturegame.Attacks;

namespace creaturegame.Creatures;

/// <summary>
/// Transient per-battle state for a <see cref="Creature"/> — everything that must be
/// cleared between fights. Held as <see cref="Creature.Battle"/> and reset by assigning
/// a fresh instance, so a newly added field can never be missed by a manual reset (the
/// shape of a real past bug). The permanent half of a Creature — identity, level, base
/// stats, DVs, Stat Exp, XP — lives on Creature itself and is what a save system persists;
/// this object is the half that is thrown away.
/// </summary>
public sealed class BattleState
{
    public StatusCondition Status { get; set; } = StatusCondition.None;
    public int SleepTurns { get; set; }
    public int ConfusedTurns { get; set; }

    // Gen 1 Toxic counter starts at 1 and escalates each turn; 1 is the reset baseline.
    public int ToxicCounter { get; set; } = 1;

    // Set when a cure replaced BadPoison but left its escalation running (STATE_MODEL.md §2).
    public bool ToxicOutlivedStatus { get; set; }

    public bool IsBadlyPoisoned => Status == StatusCondition.BadPoison || ToxicOutlivedStatus;

    /// <summary>Overwrites the major status; <paramref name="keepsToxic"/> leaves a running Toxic escalating.</summary>
    internal void ReplaceStatus(StatusCondition status, bool keepsToxic)
    {
        ToxicOutlivedStatus = keepsToxic && IsBadlyPoisoned;
        if (!ToxicOutlivedStatus)
            ToxicCounter = 1;
        Status = status;
        SleepTurns = 0;
    }

    // Stat stages, [-6, +6] per stat.
    public StatStages Stages { get; set; } = new StatStages();

    // Null until an event writes it; StoredStats derives it meanwhile (STATE_MODEL.md §2, Stored stats).
    public InBattleStats? Stats { get; set; }

    public bool IsRecharging { get; set; }
    public bool IsFlinched { get; set; }
    public bool HasLeechSeed { get; set; }

    // Haze: set when this creature was cured of Sleep or Freeze by a Haze user earlier THIS turn.
    // Gen 1's HazeEffect_ marks the woken creature's already-chosen move invalid rather than letting
    // it act immediately just because the status cleared mid-turn — so the forfeit still applies even
    // though StatusResolver.CanAct's own Sleep/Freeze branch no longer has a status to check.
    // Self-clearing like IsFlinched when a same-turn CanAct call actually consumes it (the Haze user
    // was faster) — see Creature.ResetForHaze and StatusResolver.CanAct. NOT always same-turn, though:
    // if the target was faster and had already resolved its own blocked Sleep/Freeze turn before Haze
    // fires, this flag would otherwise sit unconsumed and wrongly block the target's NEXT turn too —
    // Battle's turn loop defensively nulls it for both creatures at end-of-turn so a flag that outlives
    // the turn it was set on can never leak forward (Gen 1's own invalidation write only ever matters
    // for the turn it's issued on; the next turn's fresh move selection overwrites it unread).
    public StatusCondition? HazeSuppressedStatus { get; set; }

    // The move that made this creature flee; the Battle loop ends a wild battle on it.
    public string? FledFromMove { get; set; }

    public bool HasFled => FledFromMove is not null;

    // Binding (Wrap/Bind/Clamp/Fire Spin) — Gen 1 partial trap, two halves of one effect:
    //  • On the VICTIM: BindingTurnsRemaining > 0 means trapped — it loses its turn (StatusResolver.CanAct)
    //    until the counter ticks to 0 end-of-turn. Gen 1 deals NO residual chip; the damage is the binder's
    //    move re-hitting each turn, not an end-of-turn tick.
    //  • On the BINDER: BindingMove is the move it is locked into and BindingTarget is the trapped creature.
    //    BindingMechanic.ForcedMove re-forces the move while the victim's counter is alive, so the binder
    //    can't act freely (Gen 1: "neither the user nor the target can select moves" during a bind).
    public int BindingTurnsRemaining { get; set; }
    public PokemonAttack? BindingMove { get; set; }
    public Creature? BindingTarget { get; set; }
    public int BindingDamage { get; set; }

    public bool IsTwoTurnCharging { get; set; }
    public PokemonAttack? ChargingMove { get; set; }

    // The slot the release pays from; GENERATION_SEAMS.md §2 (Two-turn PP).
    public PokemonAttack? ChargePpSlot { get; set; }

    public SemiInvulnerability SemiInvulnerability { get; set; }

    // Rampage (Thrash/Petal Dance): turns left locked into the move; the move auto-repeats while
    // > 0 and the user confuses itself when it reaches 0.
    public int RampageTurnsRemaining { get; set; }
    public PokemonAttack? RampageMove { get; set; }

    // Disable: the locked slot and the move number it held when locked (STATE_MODEL.md §2, Disable).
    public PokemonAttack? DisabledMove
    {
        get => _disabledMove;
        set
        {
            _disabledMove = value;
            DisabledMoveId = value?.Base.Id ?? 0;
        }
    }
    private PokemonAttack? _disabledMove;
    public int DisabledMoveId { get; private set; }
    public int DisableTurnsRemaining { get; set; }

    // Mist (the move): while set, the opponent cannot lower this creature's stat stages.
    // Gen 1 lasts until the battle ends, so it lives here and clears on the per-battle reset.
    public bool HasMist { get; set; }

    // Rage (the move): once it connects, the user is locked into Rage (auto-repeats every turn, like a
    // rampage with no turn limit) and gains an Attack stage each time it is hit. RageMove is the
    // exact PokemonAttack instance to keep selecting. Both clear on the per-battle reset.
    public bool IsRaging { get; set; }
    public PokemonAttack? RageMove { get; set; }

    // Reflect / Light Screen: while up, the holder's Defense / Special is doubled when taking
    // physical / special damage (crits ignore it). Gen 1 lasts until the battle ends.
    public bool HasReflect { get; set; }
    public bool HasLightScreen { get; set; }

    // Focus Energy: set while the user is "focused" (Gen 1 quarters its crit rate — the famous bug).
    public bool HasFocusEnergy { get; set; }

    // X Accuracy under IBattleRules.XAccuracyBypassesAccuracyCheck: this creature's moves skip the accuracy roll.
    public bool UsingXAccuracy { get; set; }

    // Bide: turns left committed (storing then releasing); the damage absorbed while committed; and
    // the move to auto-repeat while locked in (mirrors the rampage lock pattern).
    public int BideTurnsRemaining { get; set; }
    public int BideDamageAccumulated { get; set; }
    public PokemonAttack? BideMove { get; set; }

    // The last move this creature announced, as pokered's w*UsedMove — Mirror Move copies the opponent's.
    public Attack? LastMoveUsed { get; set; }

    // Mimic: each slot whose Base holds a copy, with the move to put back (STATE_MODEL.md §2, Mimic).
    public List<MimicSwap> MimicSwaps { get; } = [];

    // Substitute (the move): while > 0, this creature has a decoy that soaks incoming damage from the
    // foe (Gen 1: the user takes nothing until the substitute breaks; overflow damage is lost). Created
    // for floor(maxHP/4)+1 HP at a cost of floor(maxHP/4) of the user's own HP. Clears on battle reset.
    public int SubstituteHp { get; set; }

    // The side's Substitute byte, left over once no decoy stands (GEN_DIFFERENCES.md, Substitute).
    public int SubstituteRemnant { get; set; }

    // Transform / Conversion: both mutate the creature's *permanent* identity (types, the four non-HP
    // battle stats, SpeciesId, and — for Transform — the whole moveset). This snapshot of the original
    // identity is taken the FIRST time either move mutates it, so a later mutation can't overwrite the
    // true original; Creature.RestoreOriginalIdentity puts everything back on the per-battle reset (the
    // same pattern as the Mimic move-swap revert). Null = identity untouched this battle.
    public IdentitySnapshot? OriginalIdentity { get; set; }

    // Null unless Transformed; STATE_MODEL.md §2 (Transform).
    public TransformSource? TransformedFrom { get; set; }
}

/// <summary>The target's base stats and DVs a Transform copied, which a Gen 1 enemy's crit recomputes from.</summary>
public sealed record TransformSource(
    int BaseAttack,
    int BaseDefense,
    int BaseSpecial,
    int DvAttack,
    int DvDefense,
    int DvSpecial
)
{
    public static TransformSource Of(Creature creature) =>
        creature.Battle.TransformedFrom
        ?? new(
            creature.BaseAttack,
            creature.BaseDefense,
            creature.BaseSpecial,
            creature.DvAttack,
            creature.DvDefense,
            creature.DvSpecial
        );

    public int Base(StageStat stat) =>
        stat switch
        {
            StageStat.Attack => BaseAttack,
            StageStat.Defense => BaseDefense,
            StageStat.Special => BaseSpecial,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
        };

    public int Dv(StageStat stat) =>
        stat switch
        {
            StageStat.Attack => DvAttack,
            StageStat.Defense => DvDefense,
            StageStat.Special => DvSpecial,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
        };
}

/// <summary>
/// The pre-mutation identity of a <see cref="Creature"/>, captured so Transform / Conversion can be
/// undone at battle end (or the start of the creature's next battle — see
/// <see cref="Creature.ResetBattleState"/>). A mid-battle Haze does NOT undo it: Gen 1's Haze explicitly
/// keeps an active Transform's TRANSFORMED bit set (see <see cref="Creature.ResetForHaze"/>). Field list:
/// STATE_MODEL.md §2.
/// </summary>
public sealed class IdentitySnapshot
{
    public DamageType? Type1 { get; init; }
    public DamageType? Type2 { get; init; }
    public int SpeciesId { get; init; }
    public int BaseSpeed { get; init; }
    public int Attack { get; init; }
    public int Defense { get; init; }
    public int Special { get; init; }
    public int Speed { get; init; }
    public required List<PokemonAttack> MoveSet { get; init; }

    public int Of(StageStat stat) =>
        stat switch
        {
            StageStat.Attack => Attack,
            StageStat.Defense => Defense,
            StageStat.Special => Special,
            StageStat.Speed => Speed,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
        };
}

/// <summary>A slot Mimic wrote a copy into, and the move it held before.</summary>
public sealed record MimicSwap(PokemonAttack Slot, Attack Original);
