using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

/// <summary>
/// The four AI scoring building blocks (<see cref="IMoveEvaluator"/>s). Each measures one battle dimension;
/// these pin the sign and rough magnitude of each so a brain composed from them behaves predictably.
/// </summary>
public class MoveEvaluatorTests
{
    private static TurnContext Context(
        Creature attacker,
        Creature defender,
        IBattleRules? rules = null
    ) =>
        new()
        {
            Attacker = attacker,
            Defender = defender,
            TypeChart = Gen1TypeChart.Instance,
            Rules = rules ?? Gen1BattleRules.Instance,
            TurnNumber = 1,
        };

    private static PokemonAttack Move(
        string name,
        int baseDamage = 0,
        DamageType type = DamageType.Normal,
        int accuracy = 100
    ) =>
        new(
            new Attack(name, name)
            {
                BaseDamage = baseDamage,
                DamageType = type,
                Accuracy = accuracy,
            }
        );

    // ── DamageEvaluator ──────────────────────────────────────────────────────

    [Fact]
    public void Damage_StrongerMoveScoresHigherThanWeaker()
    {
        var attacker = TestCreatures.Make("A");
        var defender = TestCreatures.Make("D", hp: 300);
        var eval = new DamageEvaluator();

        double strong = eval.Score(Move("Strong", baseDamage: 120), Context(attacker, defender));
        double weak = eval.Score(Move("Weak", baseDamage: 30), Context(attacker, defender));

        Assert.True(strong > weak);
        Assert.True(weak > 0);
    }

    // Level 50 into 200 HP; a knockout scores 1.5.
    [Theory]
    [InlineData(DamageCategory.LevelBased, 0.25, 0.5)]
    [InlineData(DamageCategory.SuperFang, 0.5, 0.25)]
    [InlineData(DamageCategory.OHKO, 1.5, 0.5)]
    public void Damage_DirectDamageFollowsTheRules(DamageCategory category, double gen1, double alt)
    {
        var attacker = TestCreatures.Make("A", level: 50);
        var defender = TestCreatures.Make("D", hp: 200);
        var move = new PokemonAttack(
            new Attack("Direct", "Direct") { DamageCategory = category, Accuracy = 100 }
        );
        var eval = new DamageEvaluator();

        Assert.Equal(gen1, eval.Score(move, Context(attacker, defender)));
        Assert.Equal(
            alt,
            eval.Score(move, Context(attacker, defender, TestAltProfile.Instance.BattleRules))
        );
    }

    [Fact]
    public void Damage_NonDamagingMoveScoresZero()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        Assert.Equal(0, new DamageEvaluator().Score(Move("Growl"), ctx));
    }

    [Fact]
    public void Damage_PotentialKnockOutScoresAboveOne()
    {
        var attacker = TestCreatures.Make("A");
        var defender = TestCreatures.Make("D", hp: 8); // frail enough that a strong hit is lethal
        double score = new DamageEvaluator().Score(
            Move("Finisher", baseDamage: 150),
            Context(attacker, defender)
        );
        Assert.True(score > 1.0);
    }

    [Fact]
    public void Damage_AccuracyDiscountsTheScoreProportionally()
    {
        var attacker = TestCreatures.Make("A");
        var defender = TestCreatures.Make("D", hp: 300);
        var eval = new DamageEvaluator();

        double sure = eval.Score(
            Move("Sure", baseDamage: 60, accuracy: 100),
            Context(attacker, defender)
        );
        double shaky = eval.Score(
            Move("Shaky", baseDamage: 60, accuracy: 50),
            Context(attacker, defender)
        );

        Assert.Equal(sure * 0.5, shaky, precision: 6);
    }

    // ── TypeEffectivenessEvaluator ───────────────────────────────────────────

    [Fact]
    public void Type_SuperEffectiveIsEncouraged_NotVeryEffectiveDiscouraged()
    {
        var attacker = TestCreatures.Make("A");
        var fireFoe = TestCreatures.Make("Fire", type1: DamageType.Fire);
        var waterFoe = TestCreatures.Make("Water", type1: DamageType.Water);
        var eval = new TypeEffectivenessEvaluator();

        // Water → Fire = 2× (super effective); Fire → Water = 0.5× (resisted).
        double superEff = eval.Score(
            Move("Surf", baseDamage: 90, type: DamageType.Water),
            Context(attacker, fireFoe)
        );
        double resisted = eval.Score(
            Move("Ember", baseDamage: 40, type: DamageType.Fire),
            Context(attacker, waterFoe)
        );

        Assert.True(superEff > 0);
        Assert.True(resisted < 0);
    }

    [Fact]
    public void Type_NoEffectIsStronglyPenalised()
    {
        var attacker = TestCreatures.Make("A");
        var ghost = TestCreatures.Make("Ghost", type1: DamageType.Ghost);
        // Gen 1: Normal → Ghost = 0× (immune).
        double score = new TypeEffectivenessEvaluator().Score(
            Move("Tackle", baseDamage: 35, type: DamageType.Normal),
            Context(attacker, ghost)
        );
        Assert.True(score <= -2.0);
    }

    [Fact]
    public void Type_NonDamagingMoveScoresZero()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        Assert.Equal(0, new TypeEffectivenessEvaluator().Score(Move("Growl"), ctx));
    }

    private static PokemonAttack DirectMove(
        string name,
        DamageCategory category,
        DamageType type,
        int accuracy
    ) =>
        new(
            new Attack(name, name)
            {
                BaseDamage = 0,
                DamageCategory = category,
                DamageType = type,
                Accuracy = accuracy,
            }
        );

    [Theory]
    [InlineData(DamageType.Fire, 0.4)]
    [InlineData(DamageType.Grass, -0.4)]
    [InlineData(DamageType.Normal, 0.0)]
    public void Type_AOneHitKoTakesTheMatchupNudge(DamageType foeType, double expected)
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D", type1: foeType));
        var fissure = DirectMove("Fissure", DamageCategory.OHKO, DamageType.Ground, accuracy: 30);

        Assert.Equal(expected, new TypeEffectivenessEvaluator().Score(fissure, ctx), precision: 6);
    }

    [Fact]
    public void DamageAndType_SeismicTossIntoAGhostFollowTheImmunityRule()
    {
        var attacker = TestCreatures.Make("A", level: 50);
        var ghost = TestCreatures.Make("Ghost", type1: DamageType.Ghost, hp: 200);
        var toss = DirectMove(
            "SeismicToss",
            DamageCategory.LevelBased,
            DamageType.Fighting,
            accuracy: 100
        );
        var gen1 = Context(attacker, ghost);
        var alt = Context(attacker, ghost, TestAltProfile.Instance.BattleRules);

        Assert.Equal(0.25, new DamageEvaluator().Score(toss, gen1));
        Assert.Equal(0, new TypeEffectivenessEvaluator().Score(toss, gen1));
        Assert.Equal(0, new DamageEvaluator().Score(toss, alt));
        Assert.Equal(-2.0, new TypeEffectivenessEvaluator().Score(toss, alt));
    }

    // ── StatStageMoveEvaluator ───────────────────────────────────────────────

    private static PokemonAttack StatMove(StageStat stat, int delta, StageTarget target) =>
        new(
            new Attack("StatMove", "StatMove")
            {
                StatEffectStat = stat,
                StatEffectDelta = delta,
                StatEffectTarget = target,
            }
        );

    [Fact]
    public void StatStage_SelfBuffWithHeadroomIsPositive()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        double score = new StatStageMoveEvaluator().Score(
            StatMove(StageStat.Attack, +1, StageTarget.Self),
            ctx
        );
        Assert.True(score > 0);
    }

    [Fact]
    public void StatStage_RaisingAMaxedStatIsPenalised()
    {
        var attacker = TestCreatures.Make("A");
        attacker.Battle.Stages.RaiseAttack(6); // already at +6
        double score = new StatStageMoveEvaluator().Score(
            StatMove(StageStat.Attack, +1, StageTarget.Self),
            Context(attacker, TestCreatures.Make("D"))
        );
        Assert.True(score < 0);
    }

    [Fact]
    public void StatStage_LoweringAnUntouchedFoeStatIsPositive()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        double score = new StatStageMoveEvaluator().Score(
            StatMove(StageStat.Defense, -1, StageTarget.Foe),
            ctx
        );
        Assert.True(score > 0);
    }

    [Fact]
    public void StatStage_LoweringAFlooredFoeStatIsPenalised()
    {
        var defender = TestCreatures.Make("D");
        defender.Battle.Stages.RaiseDefense(-6); // already at -6
        double score = new StatStageMoveEvaluator().Score(
            StatMove(StageStat.Defense, -1, StageTarget.Foe),
            Context(TestCreatures.Make("A"), defender)
        );
        Assert.True(score < 0);
    }

    [Theory]
    [InlineData(StageTarget.Self, 1)]
    [InlineData(StageTarget.Foe, -1)]
    public void StatStage_ReadsTheStageLimitFromTheRules(StageTarget target, int delta)
    {
        var attacker = TestCreatures.Make("A");
        attacker.Battle.Stages.RaiseAttack(3);
        var defender = TestCreatures.Make("D");
        defender.Battle.Stages.RaiseAttack(-3);
        var move = StatMove(StageStat.Attack, delta, target);
        var eval = new StatStageMoveEvaluator();

        Assert.True(eval.Score(move, Context(attacker, defender)) > 0);
        Assert.True(
            eval.Score(move, Context(attacker, defender, TestAltProfile.Instance.BattleRules)) < 0
        );
    }

    // ── StatusMoveEvaluator ──────────────────────────────────────────────────

    private static PokemonAttack StatusMove(StatusCondition status) =>
        new(new Attack("StatusMove", "StatusMove") { StatusEffect = status });

    [Fact]
    public void Status_FreshStatusOnHealthyFoeIsValued()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        double score = new StatusMoveEvaluator().Score(StatusMove(StatusCondition.Sleep), ctx);
        Assert.True(score > 0);
    }

    [Fact]
    public void Status_RedundantWhenFoeAlreadyStatused()
    {
        var foe = TestCreatures.Make("D");
        foe.Battle.Status = StatusCondition.Poison;
        double score = new StatusMoveEvaluator().Score(
            StatusMove(StatusCondition.Sleep),
            Context(TestCreatures.Make("A"), foe)
        );
        Assert.True(score < 0);
    }

    [Fact]
    public void Status_ValuedAgainstAStatusedFoeWhenTheRulesLetANewStatusLand()
    {
        var foe = TestCreatures.Make("D");
        foe.Battle.Status = StatusCondition.Poison;
        double score = new StatusMoveEvaluator().Score(
            StatusMove(StatusCondition.Sleep),
            Context(
                TestCreatures.Make("A"),
                foe,
                TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0))
            )
        );
        Assert.True(score > 0);
    }

    [Fact]
    public void Status_WastedAgainstATypeImmuneFoe()
    {
        var fireFoe = TestCreatures.Make("Fire", type1: DamageType.Fire);
        double score = new StatusMoveEvaluator().Score(
            Ember(10),
            Context(TestCreatures.Make("A"), fireFoe)
        );
        Assert.True(score < 0);
    }

    [Fact]
    public void Status_ValuesGlareOnANormalTypeBecauseThePureMoveLands()
    {
        var glare = new PokemonAttack(
            new Attack("Glare", "Glare")
            {
                BaseDamage = 0,
                StatusEffect = StatusCondition.Paralysis,
                DamageType = DamageType.Normal,
            }
        );
        double score = new StatusMoveEvaluator().Score(
            glare,
            Context(TestCreatures.Make("A"), TestCreatures.Make("Normal", type1: DamageType.Normal))
        );
        Assert.True(score > 0);
    }

    [Fact]
    public void Status_WastedWhenAPureMoveCannotAffectThePoisonTypeFoe()
    {
        double score = new StatusMoveEvaluator().Score(
            new PokemonAttack(
                new Attack("Toxic", "Toxic")
                {
                    BaseDamage = 0,
                    StatusEffect = StatusCondition.BadPoison,
                }
            ),
            Context(TestCreatures.Make("A"), TestCreatures.Make("P", type1: DamageType.Poison))
        );
        Assert.True(score < 0);
    }

    [Fact]
    public void Status_PureFreezeMoveIsValuedAgainstAnIceFoe()
    {
        // Immunity comes from the seam, not an inline type guess (GENERATION_SEAMS.md §5.0.1).
        var iceFoe = TestCreatures.Make("Ice", type1: DamageType.Ice);
        double score = new StatusMoveEvaluator().Score(
            StatusMove(StatusCondition.Freeze),
            Context(TestCreatures.Make("A"), iceFoe)
        );
        Assert.True(score > 0);
    }

    [Fact]
    public void Status_IceMovesFreezeIsNotValuedAgainstAnIceFoe()
    {
        var iceBeam = new PokemonAttack(
            new Attack("IceBeam", "IceBeam")
            {
                BaseDamage = 95,
                DamageType = DamageType.Ice,
                StatusEffect = StatusCondition.Freeze,
            }
        );
        double score = new StatusMoveEvaluator().Score(
            iceBeam,
            Context(TestCreatures.Make("A"), TestCreatures.Make("Ice", type1: DamageType.Ice))
        );
        Assert.True(score < 0);
    }

    private static PokemonAttack ThunderWave() =>
        new(
            new Attack("ThunderWave", "ThunderWave")
            {
                BaseDamage = 0,
                DamageType = DamageType.Electric,
                StatusEffect = StatusCondition.Paralysis,
            }
        );

    [Fact]
    public void Status_ThunderWaveIsWastedAgainstAGroundFoe()
    {
        var a = TestCreatures.Make("A");
        var eval = new StatusMoveEvaluator();

        double vsGround = eval.Score(
            ThunderWave(),
            Context(a, TestCreatures.Make("G", type1: DamageType.Ground))
        );
        double vsNormal = eval.Score(ThunderWave(), Context(a, TestCreatures.Make("N")));

        Assert.True(vsGround < 0);
        Assert.True(vsNormal > 0);
    }

    private static PokemonAttack Ember(int? burnChance, int power = 40) =>
        new(
            new Attack($"Fire{power}", $"Fire{power}")
            {
                BaseDamage = power,
                DamageType = DamageType.Fire,
                Accuracy = 100,
                StatusEffect = burnChance is null ? StatusCondition.None : StatusCondition.Burn,
                EffectChance = burnChance,
            }
        );

    [Fact]
    public void Status_SecondaryValueScalesWithItsChance()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        var eval = new StatusMoveEvaluator();

        Assert.Equal(0.04, eval.Score(Ember(10), ctx), precision: 6);
        Assert.Equal(0.40, eval.Score(Ember(100), ctx), precision: 6);

        var bodySlam = new PokemonAttack(
            new Attack("BodySlam", "BodySlam")
            {
                BaseDamage = 85,
                StatusEffect = StatusCondition.Paralysis,
                EffectChance = 30,
            }
        );
        var waterFoe = Context(
            TestCreatures.Make("A"),
            TestCreatures.Make("W", type1: DamageType.Water)
        );
        Assert.Equal(0.15, eval.Score(bodySlam, waterFoe), precision: 6); // linear for every status, not only burn
    }

    private sealed class NoTypeImmunityRules : DelegatingBattleRules
    {
        public override bool PureStatusMoveChecksTypeImmunity(Attack move) => false;
    }

    [Fact]
    public void Status_ReadsTheChanceAndTheImmunityRuleThroughTheRulesSeam()
    {
        var a = TestCreatures.Make("A");
        var eval = new StatusMoveEvaluator();

        var forced = Context(a, TestCreatures.Make("D"), ForceSecondaryRules.Instance);
        Assert.Equal(0.40, eval.Score(Ember(10), forced), precision: 6);

        var ground = TestCreatures.Make("G", type1: DamageType.Ground);
        var noImmunity = Context(a, ground, new NoTypeImmunityRules());
        Assert.True(eval.Score(ThunderWave(), noImmunity) > 0);
    }

    [Fact]
    public void Composite_StrongerPlainMoveOutranksAWeakerMoveWithATenPercentBurn()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D", hp: 300));
        var brain = CompositeEvaluator.CreateDefault();

        Assert.True(brain.Score(Ember(null, power: 70), ctx) > brain.Score(Ember(10), ctx));
    }

    [Fact]
    public void Status_NonStatusMoveScoresZero()
    {
        var ctx = Context(TestCreatures.Make("A"), TestCreatures.Make("D"));
        Assert.Equal(0, new StatusMoveEvaluator().Score(Move("Tackle", baseDamage: 35), ctx));
    }
}
