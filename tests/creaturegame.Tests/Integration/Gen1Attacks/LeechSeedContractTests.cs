using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>Leech Seed's planting and its drain after each of the seeded creature's turns; Grass immunity is in <see cref="ImmunityContractTests"/>.</summary>
[Collection(MovesCollection.Name)]
public class LeechSeedContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task SeedsTheTargetOnHitWithoutDamage()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", type1: DamageType.Water, hp: 500))
            .Use(Move("leech-seed"));

        Assert.True(result.Defender.Battle.HasLeechSeed);
        Assert.Contains(result.Events, e => e is LeechSeedApplied);
        Assert.False(result.Has<DamageDealt>(), "Leech Seed is a status move — no direct damage");
    }

    [Fact]
    public async Task DoesNotSeedOnMiss()
    {
        var result = await new MoveScenario()
            .Rules(NeverHitRules.Instance)
            .Defender(TestCreatures.Make("D", type1: DamageType.Water, hp: 500))
            .Use(Move("leech-seed"));

        Assert.Equal("D", Assert.Single(result.Emitter.Of<MoveEvaded>()).TargetName);
        Assert.False(result.Has<MoveMissed>());
        Assert.False(result.Defender.Battle.HasLeechSeed);
    }

    // A faster player plays playerMoves at a foe that only Splashes, then KOs it with Tackle.
    private Task<BattleScenarioResult> SeedTheFoe(
        IBattleRules rules,
        DamageType foeType,
        params string[] playerMoves
    )
    {
        var player = TestCreatures.Make("Player", type1: DamageType.Water, attack: 999, speed: 200);
        player.AddAttack(Move("leech-seed"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", type1: foeType, hp: 64, speed: 1);
        enemy.AddAttack(Move("splash"));
        return new BattleScenario()
            .Player(player)
            .Enemy(enemy)
            .PlayerUses(playerMoves)
            .EnemyUses("splash")
            .Rules(rules)
            .RunAsync();
    }

    [Fact]
    public async Task InABattle_AMissedLeechSeedIsEvaded()
    {
        var result = await SeedTheFoe(
            new MissesAccuracyRules(Move("leech-seed").Accuracy),
            DamageType.Water,
            "leech-seed",
            "tackle"
        );

        Assert.Equal("Enemy", Assert.Single(result.All<MoveEvaded>()).TargetName);
        Assert.DoesNotContain(result.All<MoveMissed>(), e => e.MoveName == "leech-seed");
        Assert.False(result.Has<LeechSeedApplied>());
    }

    [Fact]
    public async Task InABattle_ALeechSeedOnAnAlreadySeededFoeIsEvaded()
    {
        var result = await SeedTheFoe(
            AlwaysHitRules.Instance,
            DamageType.Water,
            "leech-seed",
            "leech-seed",
            "tackle"
        );

        Assert.Single(result.All<LeechSeedApplied>());
        Assert.Equal("Enemy", Assert.Single(result.All<MoveEvaded>()).TargetName);
    }

    [Fact]
    public async Task InABattle_ALeechSeedOnAGrassFoeIsEvaded()
    {
        var result = await SeedTheFoe(
            AlwaysHitRules.Instance,
            DamageType.Grass,
            "leech-seed",
            "tackle"
        );

        Assert.Equal("Enemy", Assert.Single(result.All<MoveEvaded>()).TargetName);
        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.False(result.Has<LeechSeedApplied>());
    }

    [Fact]
    public async Task TheSeamPicksEachLeechSeedFailuresLine()
    {
        var rules = new GrassDoesntAffectRules();

        var grass = await SeedTheFoe(rules, DamageType.Grass, "leech-seed", "tackle");
        var reseeded = await SeedTheFoe(
            rules,
            DamageType.Water,
            "leech-seed",
            "leech-seed",
            "tackle"
        );

        Assert.Equal("Enemy", Assert.Single(grass.All<MoveHadNoEffect>()).TargetName);
        Assert.False(grass.Has<MoveEvaded>());
        Assert.Single(reseeded.All<MoveEvaded>());
    }

    private sealed class MissesAccuracyRules(int missAccuracy) : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) =>
            acc == missAccuracy ? 0 : 256;
    }

    private sealed class GrassDoesntAffectRules : DelegatingBattleRules
    {
        public override MoveFailureAnnouncement LeechSeedFailureAnnouncement(LeechSeedFailure f) =>
            f == LeechSeedFailure.GrassTarget
                ? MoveFailureAnnouncement.DoesntAffect
                : base.LeechSeedFailureAnnouncement(f);

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;
    }

    [Fact]
    public async Task DrainsTheTargetAndHealsTheSeederEachTurn()
    {
        // The Splashing foe loses 1/16 after each of its turns; the 1-HP seeder heals that much.
        var player = TestCreatures.Make("Player", type1: DamageType.Grass, hp: 400, speed: 200);
        player.Attributes.HP = 1;
        player.AddAttack(Move("leech-seed"));

        var enemy = TestCreatures.Make(
            "Enemy",
            type1: DamageType.Water,
            hp: 80,
            defense: 200,
            speed: 1
        );
        enemy.AddAttack(
            new Attack
            {
                Name = "Splash",
                BaseDamage = 0,
                Accuracy = 100,
                AttackType = AttackType.Physical,
            }
        );

        var emitter = new RecordingEmitter();
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            AutoSelectInput.Instance,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = AlwaysHitRules.Instance,
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        var drain = emitter
            .Events.OfType<LeechSeedDamage>()
            .FirstOrDefault(d => d.DrainedName == "Enemy");
        var heal = emitter
            .Events.OfType<LeechSeedHealed>()
            .FirstOrDefault(h => h.HealedName == "Player");
        Assert.NotNull(drain);
        Assert.NotNull(heal);
        Assert.Equal(80 / 16, drain!.Damage); // 1/16 of the seeded creature's max HP
        Assert.Equal(drain.Damage, heal!.Amount);
    }

    [Fact]
    public async Task DrainReadsItsOwnSeamMemberNotThePoisonTick()
    {
        var player = TestCreatures.Make("Player", type1: DamageType.Grass, hp: 400, speed: 200);
        player.AddAttack(Move("leech-seed"));

        var enemy = TestCreatures.Make(
            "Enemy",
            type1: DamageType.Water,
            hp: 80,
            defense: 200,
            speed: 1
        );
        enemy.AddAttack(
            new Attack
            {
                Name = "Splash",
                BaseDamage = 0,
                Accuracy = 100,
                AttackType = AttackType.Physical,
            }
        );

        var emitter = new RecordingEmitter();
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            AutoSelectInput.Instance,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = new LeechEightPoisonSixteenRules(),
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        var drain = emitter
            .Events.OfType<LeechSeedDamage>()
            .FirstOrDefault(d => d.DrainedName == "Enemy");
        Assert.NotNull(drain);
        Assert.Equal(80 / 8, drain!.Damage); // follows the overridden leech member (1/8), not poison (1/16)
    }

    // core.asm:546-591: on a badly poisoned creature the drain is a Toxic tick too, so the counter rises twice a turn.
    [Theory]
    [InlineData(false, new[] { 10, 20, 40 }, new[] { 10, 30 })]
    [InlineData(true, new[] { 10, 10, 10 }, new[] { 10, 20 })]
    public async Task OnABadlyPoisonedFoe_TheDrainReadsAndAdvancesTheToxicCounter(
        bool flat,
        int[] drains,
        int[] toxicTicks
    )
    {
        var player = TestCreatures.Make("Player", type1: DamageType.Grass, hp: 400, speed: 200);
        player.AddAttack(Move("leech-seed"));
        player.AddAttack(Move("toxic"));
        player.AddAttack(Move("splash"));
        var enemy = TestCreatures.Make("Enemy", type1: DamageType.Water, hp: 160, speed: 1);
        enemy.AddAttack(Move("splash"));
        var rules = new ScriptableRules().Deterministic();

        var result = await new BattleScenario()
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("leech-seed", "toxic", "splash")
            .EnemyUses("splash")
            .Rules(flat ? rules.FlatLeechSeed() : rules)
            .RunAsync();

        Assert.Equal(drains, result.All<LeechSeedDamage>().Take(3).Select(d => d.Damage));
        Assert.Equal(toxicTicks, result.All<StatusDamage>().Take(2).Select(d => d.Damage));
    }

    /// <summary>Always-hit rules with the leech drain at 1/8 while poison stays 1/16.</summary>
    private sealed class LeechEightPoisonSixteenRules : DelegatingBattleRules
    {
        public override int LeechSeedDrain(int maxHp) => maxHp / 8;

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;
    }

    [Fact]
    public async Task ADrainOnAFoeWithUnderSixteenMaxHp_TakesOne()
    {
        var player = TestCreatures.Make("Player", type1: DamageType.Grass, hp: 400, speed: 200);
        player.AddAttack(Move("leech-seed"));
        player.AddAttack(Move("splash"));
        var enemy = TestCreatures.Make("Enemy", type1: DamageType.Water, hp: 3, speed: 1);
        enemy.AddAttack(Move("splash"));

        var result = await new BattleScenario()
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("leech-seed", "splash")
            .EnemyUses("splash")
            .Rules(new ScriptableRules().Deterministic())
            .RunAsync();

        Assert.Equal([1, 1, 1], result.All<LeechSeedDamage>().Select(d => d.Damage));
    }

    // pokered core.asm:616-666 heals the whole tick even when the victim had less HP.
    [Theory]
    [InlineData(false, 10)]
    [InlineData(true, 4)]
    public async Task ADrainThatOverkills_HealsTheWholeTickUnlessTheRulesCapIt(
        bool alt,
        int expectedHeal
    )
    {
        var player = TestCreatures.Make("Player", type1: DamageType.Grass, hp: 400, speed: 200);
        player.Attributes.HP = 100;
        player.AddAttack(Move("leech-seed"));
        var enemy = TestCreatures.Make("Enemy", type1: DamageType.Water, hp: 160, speed: 1);
        enemy.Attributes.HP = 4;
        enemy.AddAttack(Move("splash"));

        var result = await new BattleScenario()
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("leech-seed")
            .EnemyUses("splash")
            .Rules(alt ? new AltLeechSeedHealRules() : new ScriptableRules().Deterministic())
            .RunAsync();

        Assert.Equal(10, Assert.Single(result.All<LeechSeedDamage>()).Damage);
        Assert.Equal(expectedHeal, Assert.Single(result.All<LeechSeedHealed>()).Amount);
        Assert.Equal(100 + expectedHeal, player.Attributes.HP);
    }

    private sealed class AltLeechSeedHealRules : DelegatingBattleRules
    {
        public override int LeechSeedHeal(int drain, int hpLost) =>
            TestAltProfile.Instance.BattleRules.LeechSeedHeal(drain, hpLost);

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;
    }
}
