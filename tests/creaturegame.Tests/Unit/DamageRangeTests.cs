using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

/// <summary>The Dev Mode damage-range estimate (docs/TODO.md — Dev Mode damage ranges): it must bracket every
/// real roll of the live formula, since it is the same formula with the variance pinned to its bounds.</summary>
public class DamageRangeTests
{
    private static readonly Gen1TypeChart Chart = new();

    private static (Creature attacker, Creature defender) Pair()
    {
        var a = TestCreatures.Make(
            "A",
            level: 50,
            attack: 120,
            special: 90,
            type1: DamageType.Fire
        );
        var d = TestCreatures.Make("D", level: 50, defense: 80, special: 70, hp: 150);
        return (a, d);
    }

    private static Attack Tackle(int power = 60) =>
        new()
        {
            Name = "Tackle",
            BaseDamage = power,
            AttackType = AttackType.Physical,
            DamageType = DamageType.Normal,
        };

    [Fact]
    public void TheDevModeRangeReadsTheSameRollBounds()
    {
        var attacker = TestCreatures.Make("A", 50, DamageType.Fire, attack: 120);
        var defender = TestCreatures.Make(
            "D",
            50,
            DamageType.Grass,
            DamageType.Poison,
            defense: 98
        );

        var range = DamageCalculator.EstimateRange(
            attacker,
            defender,
            new Attack
            {
                Name = "Hit",
                BaseDamage = 95,
                AttackType = AttackType.Physical,
                DamageType = DamageType.Fire,
            },
            Chart,
            Gen1BattleRules.Instance,
            BattleSide.Player
        );

        Assert.Equal(new DamageRange(134, 158), range);
    }

    [Fact]
    public void StandardRange_BracketsEveryRealNonCritRoll_AndBothBoundsAreReachable()
    {
        var (a, d) = Pair();
        var move = Tackle();
        var range = DamageCalculator
            .EstimateRange(a, d, move, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        var seen = new HashSet<int>();
        for (int seed = 0; seed < 4000; seed++)
        {
            var rules = new Gen1BattleRules(new SeededRandomSource(seed));
            int dmg = DamageCalculator.CalculateDamage(
                a,
                d,
                move,
                Chart,
                rules,
                BattleSide.Player,
                out bool crit
            );
            if (crit)
                continue; // the range is non-crit by design
            Assert.InRange(dmg, range.Min, range.Max);
            seen.Add(dmg);
        }

        Assert.Contains(range.Min, seen);
        Assert.Contains(range.Max, seen);
        Assert.True(range.Min < range.Max);
    }

    private static (Creature attacker, Creature defender) OneDamagePair() =>
        (
            TestCreatures.Make("A", level: 1, attack: 1),
            TestCreatures.Make("D", type1: DamageType.Rock, hp: 500, defense: 999)
        );

    [Fact]
    public void OneDamageHit_UnderGen1_IsAnExactRange()
    {
        var (a, d) = OneDamagePair();
        var range = DamageCalculator
            .EstimateRange(a, d, Tackle(40), Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        Assert.Equal(1, range.Min);
        Assert.Equal(1, range.Max);
    }

    [Fact]
    public void StabAndTypeEffectiveness_ShiftTheRange()
    {
        var (a, d) = Pair();
        var plain = DamageCalculator
            .EstimateRange(a, d, Tackle(), Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;
        var fire = Tackle();
        fire.DamageType = DamageType.Fire; // STAB (attacker is Fire)

        var stab = DamageCalculator
            .EstimateRange(a, d, fire, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        Assert.True(stab.Min > plain.Min && stab.Max > plain.Max);
    }

    [Fact]
    public void LiveStatStagesAndBurn_AreReflected()
    {
        var (a, d) = Pair();
        var move = Tackle();
        var baseline = DamageCalculator
            .EstimateRange(a, d, move, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        a.Battle.Stages.Raise(StageStat.Attack, 2);
        var boosted = DamageCalculator
            .EstimateRange(a, d, move, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;
        a.Battle.Stages.Raise(StageStat.Attack, -2);
        a.Battle.Status = StatusCondition.Burn;
        var burned = DamageCalculator
            .EstimateRange(a, d, move, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        Assert.True(boosted.Max > baseline.Max);
        Assert.True(burned.Max < baseline.Max);
    }

    [Fact]
    public void Reflect_LowersAPhysicalRange_ButNotASpecialOne()
    {
        var (a, d) = Pair();
        var physical = Tackle();
        var special = Tackle();
        special.AttackType = AttackType.Special;
        var physBefore = DamageCalculator
            .EstimateRange(a, d, physical, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;
        var specBefore = DamageCalculator
            .EstimateRange(a, d, special, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        d.Battle.HasReflect = true;

        Assert.True(
            DamageCalculator
                .EstimateRange(a, d, physical, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
                .Value.Max < physBefore.Max
        );
        Assert.Equal(
            specBefore,
            DamageCalculator
                .EstimateRange(a, d, special, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
                .Value
        );
    }

    [Fact]
    public void SpecialDamageCategories_ReportExactOrSeamDerivedAmounts()
    {
        var (a, d) = Pair();
        var rules = Gen1BattleRules.Instance;
        Attack Make(DamageCategory c, int? fixedDmg = null) =>
            new()
            {
                Name = c.ToString(),
                DamageCategory = c,
                FixedDamageValue = fixedDmg,
            };

        Assert.Equal(
            new DamageRange(40, 40),
            DamageCalculator.EstimateRange(
                a,
                d,
                Make(DamageCategory.Fixed, 40),
                Chart,
                rules,
                BattleSide.Player
            )
        );
        Assert.Equal(
            new DamageRange(50, 50),
            DamageCalculator.EstimateRange(
                a,
                d,
                Make(DamageCategory.LevelBased),
                Chart,
                rules,
                BattleSide.Player
            )
        );
        Assert.Equal(
            new DamageRange(150, 150),
            DamageCalculator.EstimateRange(
                a,
                d,
                Make(DamageCategory.OHKO),
                Chart,
                rules,
                BattleSide.Player
            )
        );
        Assert.Equal(
            new DamageRange(75, 75),
            DamageCalculator.EstimateRange(
                a,
                d,
                Make(DamageCategory.SuperFang),
                Chart,
                rules,
                BattleSide.Player
            )
        );
        Assert.Equal(
            new DamageRange(1, 74),
            DamageCalculator.EstimateRange(
                a,
                d,
                Make(DamageCategory.Psywave),
                Chart,
                rules,
                BattleSide.Player
            )
        ); // pokered [1, ⌊1.5×50⌋)
        Assert.Equal(
            new DamageRange(0, 74),
            DamageCalculator.EstimateRange(
                a,
                d,
                Make(DamageCategory.Psywave),
                Chart,
                rules,
                BattleSide.Opponent
            )
        ); // the foe's loop doesn't reject 0
    }

    [Theory]
    [InlineData(DamageCategory.OHKO, DamageType.Normal, 0, 0)]
    [InlineData(DamageCategory.LevelBased, DamageType.Fighting, 50, 0)]
    public void DirectDamageIntoAnImmuneType_FollowsTheImmunityRule(
        DamageCategory category,
        DamageType moveType,
        int gen1,
        int alt
    )
    {
        var a = TestCreatures.Make("A", level: 50);
        var ghost = TestCreatures.Make("Ghost", type1: DamageType.Ghost, hp: 150);
        var move = new Attack
        {
            Name = "Direct",
            BaseDamage = 0,
            DamageCategory = category,
            DamageType = moveType,
        };

        DamageRange? Range(IBattleRules rules) =>
            DamageCalculator.EstimateRange(a, ghost, move, Chart, rules, BattleSide.Player);

        Assert.Equal(DamageRange.Exact(gen1), Range(Gen1BattleRules.Instance));
        Assert.Equal(DamageRange.Exact(alt), Range(TestAltProfile.Instance.BattleRules));
    }

    [Fact]
    public void StatusMoves_HaveNoRange()
    {
        var (a, d) = Pair();
        var growl = new Attack { Name = "Growl", BaseDamage = 0 };

        Assert.Null(
            DamageCalculator.EstimateRange(
                a,
                d,
                growl,
                Chart,
                Gen1BattleRules.Instance,
                BattleSide.Player
            )
        );
    }

    [Fact]
    public void SelfDestruct_UsesTheRulesDefenseDivisor_SoItOutdamagesTheSamePowerStandardMove()
    {
        var (a, d) = Pair();
        var boom = Tackle(130);
        boom.DamageCategory = DamageCategory.SelfDestruct;
        var plain = Tackle(130);

        var boomRange = DamageCalculator
            .EstimateRange(a, d, boom, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;
        var plainRange = DamageCalculator
            .EstimateRange(a, d, plain, Chart, Gen1BattleRules.Instance, BattleSide.Player)!
            .Value;

        Assert.True(boomRange.Max > plainRange.Max);
    }

    [Fact]
    public void RangeBoundsComeFromTheRulesSeam_NotAHardcodedGen1Constant()
    {
        var (a, d) = Pair();
        // A pinned-variance ruleset (variance 1.0 .. 1.0) must collapse the range to a single value.
        var range = DamageCalculator
            .EstimateRange(
                a,
                d,
                Tackle(),
                Chart,
                NoVarianceNoCritHitRules.Instance,
                BattleSide.Player
            )!
            .Value;

        Assert.Equal(range.Min, range.Max);
    }
}
