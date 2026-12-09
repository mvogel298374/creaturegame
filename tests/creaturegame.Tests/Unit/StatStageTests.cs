using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

public class StatStageTests
{
    // pokered CalculateModifiedStat, hand-run: the stat, then its value at stages -6..+6.
    public static TheoryData<int, int[]> StagedStatTable =>
        new()
        {
            { 1, [1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 3, 3, 4] },
            { 3, [1, 1, 1, 1, 1, 1, 3, 4, 6, 7, 9, 10, 12] },
            { 7, [1, 1, 2, 2, 3, 4, 7, 10, 14, 17, 21, 24, 28] },
            { 50, [12, 14, 16, 20, 25, 33, 50, 75, 100, 125, 150, 175, 200] },
            { 100, [25, 28, 33, 40, 50, 66, 100, 150, 200, 250, 300, 350, 400] },
            { 255, [63, 71, 84, 102, 127, 168, 255, 382, 510, 637, 765, 892, 999] },
            { 333, [83, 93, 109, 133, 166, 219, 333, 499, 666, 832, 999, 999, 999] },
            { 500, [125, 140, 165, 200, 250, 330, 500, 750, 999, 999, 999, 999, 999] },
            { 999, [249, 279, 329, 399, 499, 659, 999, 999, 999, 999, 999, 999, 999] },
        };

    [Theory]
    [MemberData(nameof(StagedStatTable))]
    public void AStagedStatFollowsPokeredsRatiosAndTheClamp(int stat, int[] expected)
    {
        for (int stage = -6; stage <= 6; stage++)
            Assert.True(
                expected[stage + 6] == StagedStats.Apply(stat, stage, Gen1BattleRules.Instance),
                $"{stat} at stage {stage}"
            );
    }

    [Theory]
    [MemberData(nameof(StagedStatTable))]
    public void TurnOrderSpeedReadsTheSameStagedValues(int stat, int[] expected)
    {
        for (int stage = -6; stage <= 6; stage++)
        {
            var creature = TestCreatures.Make(speed: stat);
            creature.Battle.Stages.RaiseSpeed(stage);
            Assert.True(
                expected[stage + 6] == StatusResolver.EffectiveSpeed(creature),
                $"{stat} at stage {stage}"
            );
        }
    }

    [Fact]
    public void AParalysedSpeedKeepsAMinimumOfOne()
    {
        // pokered QuarterSpeedDueToParalysis: 3 / 4 floors to 0, raised to 1.
        var creature = TestCreatures.Make(speed: 3);
        creature.Battle.Status = StatusCondition.Paralysis;
        Assert.Equal(1, StatusResolver.EffectiveSpeed(creature));
    }

    [Fact]
    public void StatStage_Plus6_AttackDamageHigherThanBase()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        attacker.Attributes.Attack = 100;

        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();
        defender.Attributes.Defense = 100;

        var move = new Attack
        {
            Name = "Tackle",
            BaseDamage = 40,
            AttackType = AttackType.Physical,
        };

        // Stage 0: baseline range; Stage +6: attack multiplied 4×.
        // +6 minimum (4 × 217/255 ≈ 3.4×) is always above stage-0 maximum (1×),
        // so the assertion holds for all random rolls.
        int stage0 = DamageCalculator.CalculateDamage(
            attacker,
            defender,
            move,
            new Gen1TypeChart()
        );

        var stages = attacker.Battle.Stages;
        stages.RaiseAttack(6);
        attacker.Battle.Stages = stages;
        int stage6 = DamageCalculator.CalculateDamage(
            attacker,
            defender,
            move,
            new Gen1TypeChart()
        );

        Assert.True(
            stage6 > stage0 * 2,
            $"Stage +6 ({stage6}) should be substantially higher than stage 0 ({stage0})"
        );
    }

    [Fact]
    public void StatStage_Minus6_AttackDamageLowerThanBase()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        attacker.Attributes.Attack = 100;

        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();
        defender.Attributes.Defense = 50;

        var move = new Attack
        {
            Name = "Tackle",
            BaseDamage = 80,
            AttackType = AttackType.Physical,
        };

        int stage0 = DamageCalculator.CalculateDamage(
            attacker,
            defender,
            move,
            new Gen1TypeChart()
        );

        var stages = attacker.Battle.Stages;
        stages.RaiseAttack(-6);
        attacker.Battle.Stages = stages;
        int stageM6 = DamageCalculator.CalculateDamage(
            attacker,
            defender,
            move,
            new Gen1TypeChart()
        );

        // Stage-0 minimum (217/255 ≈ 0.85×) is always above stage-(-6) maximum (0.25×).
        Assert.True(
            stageM6 < stage0,
            $"Stage -6 ({stageM6}) should be lower than stage 0 ({stage0})"
        );
    }

    private static readonly Attack SpecialHit = new()
    {
        Name = "SpecialHit",
        BaseDamage = 80,
        AttackType = AttackType.Special,
        DamageType = DamageType.Water,
    };

    private static int Estimate(Creature a, Creature d, IBattleRules? rules = null) =>
        DamageCalculator.EstimateDamage(a, d, SpecialHit, Gen1TypeChart.Instance, rules);

    [Fact]
    public void SpecialStages_ScaleASpecialMoveOnBothSides_AndPhysicalStagesDoNot()
    {
        int baseline = Estimate(TestCreatures.Make("A"), TestCreatures.Make("D"));

        var boosted = TestCreatures.Make("A");
        boosted.Battle.Stages.RaiseSpecial(2);
        var softened = TestCreatures.Make("D");
        softened.Battle.Stages.RaiseSpecial(-2);
        var attackOnly = TestCreatures.Make("A");
        attackOnly.Battle.Stages.RaiseAttack(2);
        var defenseOnly = TestCreatures.Make("D");
        defenseOnly.Battle.Stages.RaiseDefense(-2);

        Assert.True(Estimate(boosted, TestCreatures.Make("D")) > baseline);
        Assert.True(Estimate(TestCreatures.Make("A"), softened) > baseline);
        Assert.Equal(baseline, Estimate(attackOnly, TestCreatures.Make("D")));
        Assert.Equal(baseline, Estimate(TestCreatures.Make("A"), defenseOnly));
    }

    private sealed class SpecialUsesAttackStageRules : DelegatingBattleRules
    {
        public override StageStat OffensiveStage(AttackType t) => StageStat.Attack;
    }

    [Fact]
    public void TheDamageStageIsTheOneTheRulesSeamNames()
    {
        var attacker = TestCreatures.Make("A");
        attacker.Battle.Stages.RaiseAttack(2);
        var defender = TestCreatures.Make("D");

        int gen1 = Estimate(attacker, defender);
        int remapped = Estimate(attacker, defender, new SpecialUsesAttackStageRules());

        Assert.Equal(Estimate(TestCreatures.Make("A"), defender), gen1);
        Assert.True(remapped > gen1);
    }

    private sealed class SpecialUsesDefenseStageRules : DelegatingBattleRules
    {
        public override StageStat DefensiveStage(AttackType t) => StageStat.Defense;
    }

    [Fact]
    public void TheDefendersDamageStageIsTheOneTheRulesSeamNames()
    {
        var attacker = TestCreatures.Make("A");
        var defender = TestCreatures.Make("D");
        defender.Battle.Stages.RaiseDefense(-2);

        int gen1 = Estimate(attacker, defender);
        int remapped = Estimate(attacker, defender, new SpecialUsesDefenseStageRules());

        Assert.Equal(Estimate(attacker, TestCreatures.Make("D")), gen1);
        Assert.True(remapped > gen1);
    }

    [Fact]
    public void ACritIgnoresSpecialStagesOnBothSides()
    {
        var rules = new ScriptableRules().AlwaysHit().AlwaysCrit().NoVariance();
        int Crit(Creature a, Creature d) =>
            DamageCalculator.CalculateDamage(
                a,
                d,
                SpecialHit,
                Gen1TypeChart.Instance,
                rules,
                BattleSide.Player,
                out _
            );

        int unstaged = Crit(TestCreatures.Make("A"), TestCreatures.Make("D"));
        var attacker = TestCreatures.Make("A");
        attacker.Battle.Stages.RaiseSpecial(-2);
        var defender = TestCreatures.Make("D");
        defender.Battle.Stages.RaiseSpecial(2);

        Assert.Equal(unstaged, Crit(attacker, defender));
    }

    [Fact]
    public async Task SwordsDance_RaisesAttackStageByTwo()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();

        var move = new Attack
        {
            Id = 1,
            Name = "Swords Dance",
            BaseDamage = 0,
            Accuracy = 100,
            StatEffectStat = StageStat.Attack,
            StatEffectDelta = 2,
            StatEffectTarget = StageTarget.Self,
            StatEffectChance = 100,
        };
        attacker.AddAttack(move);

        var action = new AttackAction(
            attacker,
            defender,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            ConsoleBattleEventEmitter.Instance
        );
        await action.ExecuteAsync();

        Assert.Equal(2, attacker.Battle.Stages.Attack);
        Assert.Equal(0, defender.Battle.Stages.Attack);
    }

    [Fact]
    public async Task Growl_LowersEnemyAttackStage()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();

        var move = new Attack
        {
            Id = 1,
            Name = "Growl",
            BaseDamage = 0,
            Accuracy = 100,
            StatEffectStat = StageStat.Attack,
            StatEffectDelta = -1,
            StatEffectTarget = StageTarget.Foe,
            StatEffectChance = 100,
        };
        attacker.AddAttack(move);

        var action = new AttackAction(
            attacker,
            defender,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            ConsoleBattleEventEmitter.Instance
        );
        await action.ExecuteAsync();

        Assert.Equal(-1, defender.Battle.Stages.Attack);
        Assert.Equal(0, attacker.Battle.Stages.Attack);
    }

    [Fact]
    public void StatStage_ClampedAtPlusSix()
    {
        var stages = new StatStages();
        stages.RaiseAttack(6);
        stages.RaiseAttack(2); // would be +8 without clamp
        Assert.Equal(6, stages.Attack);
    }

    [Fact]
    public void StatStage_ClampedAtMinusSix()
    {
        var stages = new StatStages();
        stages.RaiseDefense(-6);
        stages.RaiseDefense(-2); // would be -8 without clamp
        Assert.Equal(-6, stages.Defense);
    }

    [Fact]
    public async Task Haze_ClearsAllStagesOnBothCreatures()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        attacker.Battle.Stages.RaiseAttack(3);

        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();
        defender.Battle.Stages.RaiseSpeed(-2);
        defender.Battle.Status = StatusCondition.Burn;

        var move = new Attack
        {
            Id = 1,
            Name = "Haze",
            BaseDamage = 0,
            Accuracy = 100,
            Effect = MoveEffect.Haze,
        };
        attacker.AddAttack(move);

        var action = new AttackAction(
            attacker,
            defender,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            ConsoleBattleEventEmitter.Instance
        );
        await action.ExecuteAsync();

        Assert.Equal(0, attacker.Battle.Stages.Attack);
        Assert.Equal(0, defender.Battle.Stages.Speed);
    }

    [Fact]
    public async Task Haze_CuresTheTargetsMajorStatusButNotTheUsersOwn()
    {
        // Gen 1's HazeEffect_ only clears wEnemyMonStatus (the target's status byte) — the user's own
        // status is never touched (pokered engine/battle/move_effects/haze.asm).
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        attacker.Battle.Status = StatusCondition.Paralysis;

        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();
        defender.Battle.Status = StatusCondition.Burn;

        var move = new Attack
        {
            Id = 1,
            Name = "Haze",
            BaseDamage = 0,
            Accuracy = 100,
            Effect = MoveEffect.Haze,
        };
        attacker.AddAttack(move);

        var action = new AttackAction(
            attacker,
            defender,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            ConsoleBattleEventEmitter.Instance
        );
        await action.ExecuteAsync();

        Assert.Equal(StatusCondition.Paralysis, attacker.Battle.Status); // the user's own status survives
        Assert.Equal(StatusCondition.None, defender.Battle.Status); // the target's is cured
    }

    [Fact]
    public async Task Haze_DowngradesTheUsersOwnBadPoisonToRegularPoison()
    {
        // Gen 1's HazeEffect_ clears the "bad poison" bit for BOTH sides via CureVolatileStatuses, so a
        // badly-poisoned user keeps Poison but loses the escalating Toxic counter — distinct from curing
        // the status outright.
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        attacker.Battle.Status = StatusCondition.BadPoison;
        attacker.Battle.ToxicCounter = 5;

        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();

        var move = new Attack
        {
            Id = 1,
            Name = "Haze",
            BaseDamage = 0,
            Accuracy = 100,
            Effect = MoveEffect.Haze,
        };
        attacker.AddAttack(move);

        var action = new AttackAction(
            attacker,
            defender,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            ConsoleBattleEventEmitter.Instance
        );
        await action.ExecuteAsync();

        Assert.Equal(StatusCondition.Poison, attacker.Battle.Status);
        Assert.Equal(1, attacker.Battle.ToxicCounter);
    }

    [Fact]
    public void ResetForHaze_LeavesEverythingOutsideItsVerifiedClearListAlone()
    {
        // Gen 1's HazeEffect_ (pokered engine/battle/move_effects/haze.asm) touches only stat mods,
        // Confused, Disable, Mist, Focus Energy, Leech Seed, Reflect/Light Screen, and the badly-poisoned
        // bit. It never touches Substitute, Bide, Rampage, Rage, Binding/trap state, Recharge, two-turn
        // charging, Flinch, Mirror Move's last-used memory, or Counter's damage memory — a wholesale
        // `Battle = new BattleState()` would silently wipe all of these, which is the bug this pins.
        var creature = new Creature("A") { Level = 50 };
        creature.CalculateStats();
        var rampageMove = new PokemonAttack(new Attack { Id = 99, Name = "Thrash" });

        creature.Battle.SubstituteHp = 42;
        creature.Battle.BideTurnsRemaining = 2;
        creature.Battle.BideDamageAccumulated = 30;
        creature.Battle.BideMove = rampageMove;
        creature.Battle.RampageTurnsRemaining = 2;
        creature.Battle.RampageMove = rampageMove;
        creature.Battle.IsRaging = true;
        creature.Battle.RageMove = rampageMove;
        creature.Battle.BindingTurnsRemaining = 3;
        creature.Battle.IsRecharging = true;
        creature.Battle.IsTwoTurnCharging = true;
        creature.Battle.ChargingMove = rampageMove;
        creature.Battle.IsFlinched = true;
        creature.Battle.LastMoveUsed = rampageMove.Base;

        creature.ResetForHaze(Gen1BattleRules.Instance.HazeClearedStates, HazeStatusCure.None);

        Assert.Equal(42, creature.Battle.SubstituteHp);
        Assert.Equal(2, creature.Battle.BideTurnsRemaining);
        Assert.Equal(30, creature.Battle.BideDamageAccumulated);
        Assert.Same(rampageMove, creature.Battle.BideMove);
        Assert.Equal(2, creature.Battle.RampageTurnsRemaining);
        Assert.Same(rampageMove, creature.Battle.RampageMove);
        Assert.True(creature.Battle.IsRaging);
        Assert.Same(rampageMove, creature.Battle.RageMove);
        Assert.Equal(3, creature.Battle.BindingTurnsRemaining);
        Assert.True(creature.Battle.IsRecharging);
        Assert.True(creature.Battle.IsTwoTurnCharging);
        Assert.Same(rampageMove, creature.Battle.ChargingMove);
        Assert.True(creature.Battle.IsFlinched);
        Assert.Same(rampageMove.Base, creature.Battle.LastMoveUsed);
    }

    [Fact]
    public async Task StatEffect_ZeroChance_NeverApplies()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();

        var move = new Attack
        {
            Id = 1,
            Name = "NeverLower",
            BaseDamage = 40,
            Accuracy = 100,
            StatEffectStat = StageStat.Defense,
            StatEffectDelta = -1,
            StatEffectTarget = StageTarget.Foe,
            // Gen 1 stores one secondary chance per move; the engine reads it via
            // IBattleRules.GetSecondaryEffectChance (← EffectChance), so a 0% secondary lives here.
            EffectChance = 0,
            StatEffectChance = 0,
        };
        attacker.AddAttack(move);

        for (int i = 0; i < 20; i++)
        {
            var action = new AttackAction(
                attacker,
                defender,
                attacker.MoveSet[0],
                new Gen1TypeChart(),
                AlwaysHitRules.Instance,
                ConsoleBattleEventEmitter.Instance
            );
            await action.ExecuteAsync();
        }

        Assert.Equal(0, defender.Battle.Stages.Defense);
    }

    [Fact]
    public async Task StatEffect_HundredChance_AlwaysApplies()
    {
        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();

        var move = new Attack
        {
            Id = 1,
            Name = "AlwaysLower",
            BaseDamage = 0,
            Accuracy = 100,
            StatEffectStat = StageStat.Speed,
            StatEffectDelta = -1,
            StatEffectTarget = StageTarget.Foe,
            StatEffectChance = 100,
        };
        attacker.AddAttack(move);

        var action = new AttackAction(
            attacker,
            defender,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            ConsoleBattleEventEmitter.Instance
        );
        await action.ExecuteAsync();

        Assert.Equal(-1, defender.Battle.Stages.Speed);
    }
}
