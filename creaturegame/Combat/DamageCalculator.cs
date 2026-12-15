using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>An inclusive low–high damage range (equal bounds = an exact amount).</summary>
public readonly record struct DamageRange(int Min, int Max)
{
    public static DamageRange Exact(int amount) => new(amount, amount);
}

public static class DamageCalculator
{
    /// <summary>The factor the defender's screen puts on its stat; the live attack and Dev Mode's estimate both read it.</summary>
    public static int ScreenMultiplier(Creature defender, Attack move, IBattleRules rules) =>
        ScreenFactor(defender, move.AttackType, rules);

    private static int ScreenFactor(Creature? holder, AttackType category, IBattleRules rules)
    {
        bool screened = rules.ScreenFor(category) switch
        {
            ScreenKind.Reflect => holder?.Battle.HasReflect == true,
            ScreenKind.LightScreen => holder?.Battle.HasLightScreen == true,
            _ => false,
        };
        return screened ? rules.ScreenDefenseMultiplier : 1;
    }

    /// <summary>Dev Mode's non-crit low–high for a move, or null; GENERATION_SEAMS.md → Damage formula.</summary>
    public static DamageRange? EstimateRange(
        Creature attacker,
        Creature defender,
        Attack move,
        ITypeChart typeChart,
        IBattleRules rules,
        BattleSide side
    )
    {
        if (
            move.DamageCategory != DamageCategory.Standard
            && ImmunityBlocks(move, defender, typeChart, rules)
        )
            return DamageRange.Exact(0);

        switch (move.DamageCategory)
        {
            case DamageCategory.Fixed:
                return DamageRange.Exact(move.FixedDamageValue ?? 1);
            case DamageCategory.LevelBased:
                return DamageRange.Exact(rules.LevelBasedDamage(attacker));
            case DamageCategory.OHKO:
                return DamageRange.Exact(rules.OneHitKoDamage(defender));
            case DamageCategory.SuperFang:
                return DamageRange.Exact(rules.SuperFangDamage(defender));
            case DamageCategory.Psywave:
            {
                var (min, max) = rules.PsywaveDamageRange(attacker, side);
                return new DamageRange(min, max);
            }
            case DamageCategory.Standard:
            case DamageCategory.Drain:
            case DamageCategory.SelfDestruct:
            {
                if (move.BaseDamage <= 0)
                    return null;
                int divisor =
                    move.DamageCategory == DamageCategory.SelfDestruct
                        ? rules.SelfDestructDefenseDivisor
                        : 1;
                int screen = ScreenMultiplier(defender, move, rules);
                int unvaried = ComputeDamage(
                    attacker,
                    defender,
                    move,
                    typeChart,
                    rules,
                    critBy: null,
                    divisor,
                    screen
                );
                var (lo, hi) = rules.DamageVarianceRange;
                return new DamageRange(
                    ApplyDamageRoll(unvaried, lo, rules),
                    ApplyDamageRoll(unvaried, hi, rules)
                );
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// Calculates damage, rolls for a critical hit, and sets <paramref name="isCrit"/>.
    /// Stat stages and generation-specific rules are delegated to <paramref name="rules"/>.
    /// </summary>
    public static int CalculateDamage(
        Creature attacker,
        Creature defender,
        Attack move,
        ITypeChart typeChart,
        IBattleRules rules,
        BattleSide attackerSide,
        out bool isCrit,
        IRandomSource? rng = null,
        int defenseDivisor = 1,
        int screenDefenseMultiplier = 1
    )
    {
        if (move.BaseDamage == 0)
        {
            isCrit = false;
            return 0;
        }

        isCrit =
            (rng ?? SystemRandomSource.Instance).NextDouble() < rules.GetCritChance(attacker, move);

        int unvaried = ComputeDamage(
            attacker,
            defender,
            move,
            typeChart,
            rules,
            isCrit ? attackerSide : null,
            defenseDivisor,
            screenDefenseMultiplier
        );
        return RollDamage(unvaried, rules);
    }

    private static int RollDamage(int unvaried, IBattleRules rules) =>
        SkipsDamageRoll(unvaried, rules)
            ? unvaried
            : ApplyDamageRoll(unvaried, rules.RollDamageVariance(), rules);

    private static int ApplyDamageRoll(int unvaried, int roll, IBattleRules rules) =>
        SkipsDamageRoll(unvaried, rules) ? unvaried : unvaried * roll / rules.DamageVarianceDivisor;

    private static bool SkipsDamageRoll(int unvaried, IBattleRules rules) =>
        rules.DamageRollSkippedBelowTwo && unvaried < 2;

    /// <summary>The AI's no-crit, no-roll, unscreened estimate; GENERATION_SEAMS.md → Damage formula.</summary>
    public static int EstimateDamage(
        Creature attacker,
        Creature defender,
        Attack move,
        ITypeChart typeChart,
        IBattleRules? rules = null
    ) =>
        move.BaseDamage == 0
            ? 0
            : ComputeDamage(
                attacker,
                defender,
                move,
                typeChart,
                rules ?? Gen1BattleRules.Instance,
                critBy: null,
                defenseDivisor: 1,
                screenDefenseMultiplier: 1
            );

    /// <summary>The damage before the roll, in integer steps; GENERATION_SEAMS.md → Damage formula.</summary>
    private static int ComputeDamage(
        Creature attacker,
        Creature defender,
        Attack move,
        ITypeChart typeChart,
        IBattleRules rules,
        BattleSide? critBy,
        int defenseDivisor,
        int screenDefenseMultiplier
    )
    {
        int damage = ComputeBaseDamage(
            attacker,
            defender,
            move.AttackType,
            move.BaseDamage,
            rules,
            critBy,
            defenseDivisor,
            screenDefenseMultiplier
        );

        if (!TakesTypes(attacker, move, rules))
            return damage;
        return rules.TypedDamage(
            damage,
            attacker.Type1 == move.DamageType || attacker.Type2 == move.DamageType,
            Matchup(defender.Type1),
            Matchup(defender.Type2)
        );

        double Matchup(DamageType? type) =>
            type is { } t ? typeChart.GetMultiplier(move.DamageType, t) : 1.0;
    }

    /// <summary>Whether <paramref name="move"/> meets STAB and the type chart: every move but a typeless Struggle.</summary>
    internal static bool TakesTypes(Creature attacker, Attack move, IBattleRules rules) =>
        !ReferenceEquals(move, attacker.Struggle)
        || rules.StruggleTyping == StruggleTyping.NormalMove;

    private static int ComputeBaseDamage(
        Creature attacker,
        Creature defender,
        AttackType attackType,
        int power,
        IBattleRules rules,
        BattleSide? critBy,
        int defenseDivisor,
        int screenDefenseMultiplier
    )
    {
        bool isCrit = critBy is not null;
        int attackStat;
        int defenseStat;
        if (critBy is { } side && rules.CritIgnoresStatStages)
        {
            attackStat = rules.CritStat(attacker, rules.OffensiveStage(attackType), side);
            defenseStat = rules.CritStat(
                defender,
                rules.DefensiveStage(attackType),
                side.Opposite()
            );
        }
        else
        {
            attackStat = StoredStats.Of(attacker, rules.OffensiveStage(attackType), rules);
            // A crit ignores the screen like the stored stats.
            defenseStat =
                StoredStats.Of(defender, rules.DefensiveStage(attackType), rules)
                * screenDefenseMultiplier;
        }

        (attackStat, defenseStat) = rules.ScaleDamageStats(attackStat, defenseStat);
        return rules.BaseDamage(
            attacker.Level,
            power,
            attackStat,
            defenseStat / defenseDivisor,
            isCrit
        );
    }

    /// <summary>
    /// Convenience overload for callers that don't need the crit-out — the damage-only tests
    /// (STAB/stage/burn/stat-selection asserts that don't pin crit). Defaults <c>rules</c> to the
    /// Gen 1 singleton and discards the crit result; production code uses the crit-out overload above.
    /// </summary>
    public static int CalculateDamage(
        Creature attacker,
        Creature defender,
        Attack move,
        ITypeChart typeChart,
        IBattleRules? rules = null
    ) =>
        CalculateDamage(
            attacker,
            defender,
            move,
            typeChart,
            rules ?? Gen1BattleRules.Instance,
            BattleSide.Player,
            out _
        );

    /// <summary>The confusion self-hit; GENERATION_SEAMS.md §2 (Confusion self-hit).</summary>
    public static int CalculateConfusionDamage(
        Creature user,
        Creature? foe,
        IBattleRules? rules = null
    )
    {
        var r = rules ?? Gen1BattleRules.Instance;
        var screenHolder = r.ConfusionSelfHitUsesFoeReflect ? foe : user;
        int screen = ScreenFactor(screenHolder, AttackType.Physical, r);
        int damage = ComputeBaseDamage(
            user,
            user,
            AttackType.Physical,
            r.ConfusionSelfHitPower,
            r,
            critBy: null,
            defenseDivisor: 1,
            screenDefenseMultiplier: screen
        );
        return r.ConfusionSelfHitRollsVariance ? RollDamage(damage, r) : damage;
    }

    /// <summary>Whether the target's type stops this damaging move under the rules.</summary>
    public static bool ImmunityBlocks(
        Attack move,
        Creature defender,
        ITypeChart typeChart,
        IBattleRules rules
    ) =>
        rules.DamagingMoveChecksTypeImmunity(move)
        && GetTypeEffectiveness(move.DamageType, defender.Type1, defender.Type2, typeChart) <= 0;

    public static double GetTypeEffectiveness(
        DamageType moveType,
        DamageType? targetType1,
        DamageType? targetType2,
        ITypeChart typeChart
    )
    {
        double multiplier = 1.0;
        if (targetType1.HasValue)
            multiplier *= typeChart.GetMultiplier(moveType, targetType1.Value);
        if (targetType2.HasValue)
            multiplier *= typeChart.GetMultiplier(moveType, targetType2.Value);
        return multiplier;
    }
}
