using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Gen 1 type-based immunities — a move can hit yet do nothing because the target's type is immune
/// to the effect. These are gen-variable rules on the <see cref="IBattleRules"/> seam
/// (status/Leech-Seed immunity, direct damage) and the <see cref="ITypeChart"/>. Which failure line each
/// case prints is in GENERATION_SEAMS.md §2 (Failure announcements).
/// </summary>
[Collection(MovesCollection.Name)]
public class ImmunityContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task PoisonTypesAreImmuneToPoisonPowder()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Poison, hp: 500))
            .Use(Move("poison-powder"));

        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.True(result.Has<MoveDidntAffect>());
        Assert.False(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task PoisonTypesAreImmuneToPoisonGas()
    {
        // Poison Gas inflicts Poison; a Poison-type can't be poisoned (PureStatusMoveCanAffect).
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Poison, hp: 500))
            .Use(Move("poison-gas"));

        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.True(result.Has<MoveDidntAffect>());
        Assert.False(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task PoisonTypesAreImmuneToToxic()
    {
        var result = await new MoveScenario()
            .Rules(AlwaysHitRules.Instance)
            .Defender(TestCreatures.Make("D", type1: DamageType.Poison, hp: 500))
            .Use(Move("toxic"));

        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.True(result.Has<MoveDidntAffect>());
        Assert.False(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task GlareParalyzesGhostTypesInGen1()
    {
        // Glare is a Normal-type pure-status move (Normal is 0× vs Ghost), but Gen 1 only immunity-checks
        // Thunder Wave among status moves — so Glare paralyses a Ghost-type. (The Ghost immunity to Glare
        // wasn't introduced until Gen 2.)
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("glare"));

        Assert.Equal(StatusCondition.Paralysis, result.Defender.Battle.Status);
        Assert.False(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task GrassTypesAreImmuneToLeechSeed_AndTheSeedIsEvaded()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Grass, hp: 500))
            .Use(Move("leech-seed"));

        Assert.False(result.Defender.Battle.HasLeechSeed);
        Assert.Equal("D", Assert.Single(result.Emitter.Of<MoveEvaded>()).TargetName);
        Assert.False(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task BodySlamCannotParalyzeNormalTypesButStillDamages()
    {
        // Gen 1 quirk: Body Slam (a Normal move) can't paralyze a Normal-type — but the hit lands.
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(TestCreatures.Make("D", type1: DamageType.Normal, hp: 500))
            .Use(Move("body-slam"));

        Assert.True(result.Has<DamageDealt>());
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.False(
            result.Has<MoveHadNoEffect>(),
            "the move connected; only the secondary status was blocked"
        );
        Assert.False(result.Has<MoveDidntAffect>());
    }

    [Theory]
    [InlineData("ice-beam", DamageType.Ice, null)]
    [InlineData("ice-beam", DamageType.Water, DamageType.Ice)]
    [InlineData("thunderbolt", DamageType.Electric, null)]
    [InlineData("lick", DamageType.Ghost, DamageType.Poison)]
    [InlineData("ember", DamageType.Fire, null)]
    public async Task SecondaryStatusNeverLandsOnATargetSharingTheMovesType(
        string move,
        DamageType type1,
        DamageType? type2
    )
    {
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(TestCreatures.Make("D", type1: type1, type2: type2, hp: 500))
            .Use(Move(move));

        Assert.True(result.Has<DamageDealt>());
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.False(result.Has<MoveDidntAffect>());
    }

    [Theory]
    [InlineData("conversion", 0)]
    [InlineData("growl", 1)]
    public async Task TheSameTypeRuleReadsTheTypesConversionCopied(string enemyMove, int freezes)
    {
        var player = TestCreatures.Make("Player", type1: DamageType.Ice, hp: 2000, speed: 1);
        player.AddAttack(Move("ice-beam"));
        var enemy = TestCreatures.Make("Enemy", type1: DamageType.Normal, hp: 200, speed: 200);
        enemy.AddAttack(Move(enemyMove));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("ice-beam"),
            new ScriptedInput(enemyMove),
            new ScriptableRules().Deterministic().ForceSecondary()
        );

        Assert.Equal(freezes, emitter.Of<StatusApplied>().Count(s => s.TargetName == "Enemy"));
        Assert.Equal(enemyMove == "conversion", emitter.Of<ConvertedType>().Any());
        Assert.False(enemy.IsAlive());
    }

    [Fact]
    public async Task IceBeamFreezesATargetOfAnotherType()
    {
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(TestCreatures.Make("D", type1: DamageType.Normal, hp: 500))
            .Use(Move("ice-beam"));

        Assert.Equal(StatusCondition.Freeze, result.Defender.Battle.Status);
    }

    [Fact]
    public async Task ThunderWaveParalyzesElectricTypesInGen1()
    {
        // pokered move_effects/paralyze.asm:13-26.
        var result = await new MoveScenario()
            .Rules(AlwaysHitRules.Instance)
            .Defender(TestCreatures.Make("D", type1: DamageType.Electric, hp: 500))
            .Use(Move("thunder-wave"));

        Assert.Equal(StatusCondition.Paralysis, result.Defender.Battle.Status);
    }

    [Fact]
    public async Task SeismicTossHitsGhostTypesInGen1()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("seismic-toss"));

        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.Equal(result.Attacker.Level, result.TotalDamage);
        Assert.Equal(500 - result.Attacker.Level, result.Defender.Attributes.HP);
    }

    [Theory]
    [InlineData("seismic-toss", DamageType.Ghost)]
    [InlineData("night-shade", DamageType.Normal)]
    [InlineData("sonic-boom", DamageType.Ghost)]
    [InlineData("super-fang", DamageType.Ghost)]
    [InlineData("psywave", DamageType.Ghost)]
    public async Task DirectDamageRespectsImmunityUnderRulesThatCheckIt(
        string move,
        DamageType immuneType
    )
    {
        var result = await new MoveScenario()
            .Rules(FixedDamageImmunityRules.Instance)
            .TypeChart(new ImmuneChart(DamageType.Psychic, immuneType))
            .Defender(TestCreatures.Make("D", type1: immuneType, hp: 500))
            .Use(Move(move));

        Assert.False(result.Has<DamageDealt>());
        Assert.Equal(500, result.Defender.Attributes.HP);
        Assert.True(result.Has<MoveHadNoEffect>());
    }

    // Nothing is immune to Psychic in Gen 1, so Psywave's immune case needs a chart that makes one.
    private sealed class ImmuneChart(DamageType moveType, DamageType immuneType) : ITypeChart
    {
        public double GetMultiplier(DamageType attackType, DamageType defenderType) =>
            attackType == moveType && defenderType == immuneType
                ? 0
                : Gen1TypeChart.Instance.GetMultiplier(attackType, defenderType);
    }

    [Fact]
    public async Task GroundTypesAreImmuneToThunderWave()
    {
        // Thunder Wave is Electric; Ground is immune (0×), so even this pure-status move does nothing.
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Ground, hp: 500))
            .Use(Move("thunder-wave"));

        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.True(result.Has<MoveHadNoEffect>());
        Assert.False(result.Has<MoveDidntAffect>());
    }

    [Fact]
    public async Task FlyingTypesAreImmuneToFissure()
    {
        // Fissure is Ground (an OHKO move); Flying is immune (0×).
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Flying, hp: 500))
            .Use(Move("fissure"));

        Assert.False(result.Has<DamageDealt>());
        Assert.Equal(500, result.Defender.Attributes.HP);
        Assert.True(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task SuperFangHitsGhostTypesInGen1()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("super-fang"));

        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.Equal(250, result.TotalDamage);
    }

    [Fact]
    public async Task NightShadeHitsNormalTypesInGen1()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Normal, hp: 500))
            .Use(Move("night-shade"));

        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.Equal(result.Attacker.Level, result.TotalDamage);
    }

    [Fact]
    public async Task ConfuseRayConfusesNormalTypesInGen1()
    {
        // Confuse Ray is Ghost-type (Ghost is 0× vs Normal), but confusion moves aren't immunity-checked
        // in Gen 1 — a non-damaging move only consults the type chart for Thunder Wave. So Confuse Ray
        // confuses a Normal-type. (Same family as Supersonic confusing a Ghost.)
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Normal, hp: 500))
            .Use(Move("confuse-ray"));

        Assert.True(result.Defender.Battle.ConfusedTurns > 0);
        Assert.False(result.Has<MoveHadNoEffect>());
    }

    [Fact]
    public async Task SelfTargetingMovesIgnoreTheTargetsTypeImmunity()
    {
        // A self-buff never consults the foe's type, so a Normal-type move (Swords Dance) still works
        // against a Ghost — even though Normal is 0× vs Ghost. Guards the immunity fix that scopes the
        // pure-status type-immunity check to foe-directed moves only.
        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("A"))
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("swords-dance"));

        Assert.Equal(2, result.Attacker.Battle.Stages.Attack);
        Assert.False(
            result.Has<MoveHadNoEffect>(),
            "a self-targeting move isn't blocked by the foe's type"
        );
    }

    [Fact]
    public async Task CounterHitsGhostTypesInGen1()
    {
        var result = await new MoveScenario()
            .FoeLastMove(Move("karate-chop"), 50)
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("counter"));

        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.Equal(100, result.TotalDamage);
    }

    [Fact]
    public async Task CounterRespectsGhostImmunityUnderRulesThatCheckIt()
    {
        var result = await new MoveScenario()
            .Rules(FixedDamageImmunityRules.Instance)
            .FoeLastMove(Move("karate-chop"), 50)
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("counter"));

        Assert.False(result.Has<DamageDealt>());
        Assert.True(result.Has<MoveHadNoEffect>());
    }

    [Theory]
    [InlineData("tackle", DamageType.Ghost)]
    [InlineData("explosion", DamageType.Ghost)]
    [InlineData("fissure", DamageType.Flying)]
    [InlineData("mega-drain", DamageType.Psychic)]
    public async Task TheRulesDecideWhetherAnOrdinaryHitMeetsAnImmunity(
        string move,
        DamageType immuneType
    )
    {
        Assert.True((await UseOnImmune(AlwaysHitRules.Instance)).Has<MoveHadNoEffect>());
        Assert.False((await UseOnImmune(new NoImmunityCheckRules())).Has<MoveHadNoEffect>());

        Task<MoveResult> UseOnImmune(IBattleRules rules) =>
            new MoveScenario()
                .Rules(rules)
                .TypeChart(new ImmuneChart(Move(move).DamageType, immuneType))
                .Defender(TestCreatures.Make("D", type1: immuneType, hp: 500))
                .Use(Move(move));
    }

    [Fact]
    public async Task AnAltProfileStopsDirectDamageOnAnImmuneTarget()
    {
        var result = await new MoveScenario()
            .Rules(TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0)))
            .Defender(TestCreatures.Make("D", type1: DamageType.Ghost, hp: 500))
            .Use(Move("seismic-toss"));

        Assert.False(result.Has<DamageDealt>());
        Assert.True(result.Has<MoveHadNoEffect>());
    }

    private sealed class NoImmunityCheckRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override bool DamagingMoveChecksTypeImmunity(Attack move) => false;
    }
}
