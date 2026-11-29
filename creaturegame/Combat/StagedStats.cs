using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>A stat at its stage, as pokered's CalculateModifiedStat. See GENERATION_SEAMS.md §2 (Staged stats).</summary>
public static class StagedStats
{
    public static int Apply(int stat, int stage, IBattleRules rules)
    {
        var (numerator, denominator) = rules.StatStageRatio(stage);
        return Math.Clamp(stat * numerator / denominator, rules.MinStatValue, rules.MaxStatValue);
    }

    /// <summary>Whether a stat change fails because the stored stat already sits at the clamp it moves toward.</summary>
    public static bool ChangeFailsAtTheClamp(
        Creature creature,
        StageStat stat,
        int delta,
        IBattleRules rules
    )
    {
        if (!rules.StatChangeFailsAtTheStatClamp || rules.UnstagedStat(creature, stat) is null)
            return false;
        int stored = StoredStats.Of(creature, stat, rules);
        return delta > 0 ? stored == rules.MaxStatValue : stored == rules.MinStatValue;
    }
}
