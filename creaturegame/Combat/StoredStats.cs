using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>The stored in-battle stats, as pokered's wBattleMonStats. See STATE_MODEL.md §2 (Stored stats).</summary>
public static class StoredStats
{
    private static readonly StageStat[] Stored =
    [
        StageStat.Attack,
        StageStat.Defense,
        StageStat.Special,
        StageStat.Speed,
    ];

    public static int Of(Creature creature, StageStat stat, IBattleRules rules) =>
        creature.Battle.Stats?.Of(stat) ?? Derived(creature, stat, rules);

    public static void AfterStageChange(
        Creature changed,
        StageStat stat,
        Creature? actorsFoe,
        IBattleRules rules
    )
    {
        if (!rules.StatChangeRebuildsOnlyTheChangedStat)
            changed.Battle.Stats = null;
        else if (rules.UnstagedStat(changed, stat) is { } unmodified)
            Materialized(changed, rules)
                .Set(stat, StagedStats.Apply(unmodified, changed.Battle.Stages.Of(stat), rules));

        if (rules.StatChangeReappliesFoePenalties && actorsFoe is not null)
            ApplyPenalties(actorsFoe, rules);
    }

    public static void AfterStatusInflicted(Creature creature, IBattleRules rules)
    {
        if (creature.Battle.Stats is not null)
            ApplyPenalties(creature, rules);
    }

    public static void AfterHaze(Creature creature, IBattleRules rules) =>
        creature.Battle.Stats = rules.HazeReappliesPenalties ? null : Unstaged(creature, rules);

    // Called before the status is cleared, so Keep holds the penalty.
    public static void BeforeStatusCure(
        Creature creature,
        StatusCureStoredStats mode,
        IBattleRules rules
    ) =>
        creature.Battle.Stats = mode switch
        {
            StatusCureStoredStats.Keep => Materialized(creature, rules),
            StatusCureStoredStats.Unstaged => Unstaged(creature, rules),
            StatusCureStoredStats.Recompute => null,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
        };

    public static void AfterTransform(Creature user, Creature target, IBattleRules rules) =>
        user.Battle.Stats = rules.TransformCopiesStoredStats
            ? (target.Battle.Stats ?? Build(stat => Derived(target, stat, rules))).Copy()
            : null;

    private static InBattleStats Materialized(Creature creature, IBattleRules rules) =>
        creature.Battle.Stats ??= Build(stat => Derived(creature, stat, rules));

    private static InBattleStats Unstaged(Creature creature, IBattleRules rules) =>
        Build(stat => Unmodified(creature, stat, rules));

    private static InBattleStats Build(Func<StageStat, int> value)
    {
        var stats = new InBattleStats();
        foreach (var stat in Stored)
            stats.Set(stat, value(stat));
        return stats;
    }

    private static int Derived(Creature creature, StageStat stat, IBattleRules rules)
    {
        int staged = StagedStats.Apply(
            Unmodified(creature, stat, rules),
            creature.Battle.Stages.Of(stat),
            rules
        );
        return Penalised(creature, stat, staged, rules);
    }

    private static void ApplyPenalties(Creature creature, IBattleRules rules)
    {
        foreach (var stat in Stored)
        {
            int current = Of(creature, stat, rules);
            int penalised = Penalised(creature, stat, current, rules);
            if (penalised != current)
                Materialized(creature, rules).Set(stat, penalised);
        }
    }

    private static int Penalised(
        Creature creature,
        StageStat stat,
        int value,
        IBattleRules rules
    ) =>
        rules.StatusPenaltyDivisor(stat, creature.Battle.Status) is var divisor and > 1
            ? Math.Max(rules.MinStatValue, value / divisor)
            : value;

    private static int Unmodified(Creature creature, StageStat stat, IBattleRules rules) =>
        rules.UnstagedStat(creature, stat)
        ?? throw new InvalidOperationException($"{stat} has no unmodified stat to store.");
}
