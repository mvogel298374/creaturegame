using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration;

/// <summary>
/// Verifies status condition application end-to-end: DB → AttackService → Creature → AttackAction.
/// Seeds a temp moves.db with a paralysis move, loads it via AttackService, arms a Creature,
/// then runs combat actions until the status lands — confirming the full pipeline works.
/// </summary>
public class StatusConditionIntegrationTests : IDisposable
{
    private readonly string _movesDb = Path.ChangeExtension(Path.GetTempFileName(), ".db");

    private MovesDbContext BuildMovesContext()
    {
        var options = new DbContextOptionsBuilder<MovesDbContext>()
            .UseSqlite($"Data Source={_movesDb};Pooling=False")
            .Options;
        return new MovesDbContext(options);
    }

    [Theory]
    [InlineData(StatusCondition.Burn, false, 10)]
    [InlineData(StatusCondition.Burn, true, 20)]
    [InlineData(StatusCondition.Poison, false, 10)]
    [InlineData(StatusCondition.Poison, true, 16)]
    public async Task InABattle_ABurnOrPoisonTickDealsWhatTheRulesSay(
        StatusCondition status,
        bool alt,
        int expected
    )
    {
        var tackle = new Attack
        {
            Name = "tackle",
            BaseDamage = 40,
            PowerPointsMax = 35,
            DamageType = DamageType.Normal,
            AttackType = AttackType.Physical,
        };
        var player = TestCreatures.Make("Player", hp: 160, speed: 200);
        player.AddAttack(tackle);
        var enemy = TestCreatures.Make("Enemy", hp: 60, attack: 1, speed: 1);
        enemy.AddAttack(tackle);

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            alt ? new AltTickRules() : new ScriptableRules().Deterministic(),
            playerEntryStatus: new CarriedStatus(status, 0)
        );

        var ticks = log.Of<StatusDamage>().ToList();
        Assert.NotEmpty(ticks);
        Assert.All(ticks, t => Assert.Equal((status, expected), (t.Source, t.Damage)));
    }

    private sealed class AltTickRules : DelegatingBattleRules
    {
        public override int BurnDamage(int maxHp) =>
            TestAltProfile.Instance.BattleRules.BurnDamage(maxHp);

        public override int PoisonDamage(int maxHp) =>
            TestAltProfile.Instance.BattleRules.PoisonDamage(maxHp);

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;
    }

    [Fact]
    public async Task StatusMove_LoadedFromDb_AppliesStatusInCombat()
    {
        // --- Seed DB ---
        using (var ctx = BuildMovesContext())
        {
            ctx.EnsureDatabaseCreated();
            ctx.Moves.Add(
                new Attack
                {
                    Id = 1,
                    Name = "Thunder Wave",
                    BaseDamage = 0,
                    Accuracy = 100,
                    PowerPointsMax = 20,
                    AttackType = AttackType.Undefined,
                    DamageType = DamageType.Electric,
                    StatusEffect = StatusCondition.Paralysis,
                    EffectChance = 100,
                }
            );
            await ctx.SaveChangesAsync();
        }

        // --- Load via AttackService ---
        using var context = BuildMovesContext();
        var service = new AttackService(context);
        var thunderWave = await service.GetAttackByNameAsync("thunder wave");
        Assert.NotNull(thunderWave);
        Assert.Equal(StatusCondition.Paralysis, thunderWave.StatusEffect);
        Assert.Equal(100, thunderWave.EffectChance);

        // --- Build creatures ---
        var attacker = new Creature("Raichu") { Level = 50 };
        attacker.CalculateStats();
        attacker.AddAttack(thunderWave);

        var defender = new Creature("Snorlax") { Level = 50 };
        defender.CalculateStats();

        // --- Run combat actions until status applied (max 20 turns as safety net) ---
        var chart = new Gen1TypeChart();
        int turns = 0;
        while (defender.Battle.Status == StatusCondition.None && turns < 20)
        {
            var action = new AttackAction(attacker, defender, attacker.MoveSet[0], chart);
            await action.ExecuteAsync();
            turns++;
        }

        Assert.Equal(StatusCondition.Paralysis, defender.Battle.Status);
    }

    [Fact]
    public async Task StatusMove_WithLowEffectChance_NeverAppliesAtZeroPercent()
    {
        // --- Seed DB ---
        using (var ctx = BuildMovesContext())
        {
            ctx.EnsureDatabaseCreated();
            ctx.Moves.Add(
                new Attack
                {
                    Id = 1,
                    Name = "Tackle",
                    BaseDamage = 40,
                    Accuracy = 100,
                    PowerPointsMax = 35,
                    AttackType = AttackType.Physical,
                    DamageType = DamageType.Normal,
                    StatusEffect = StatusCondition.Burn,
                    EffectChance = 0,
                }
            );
            await ctx.SaveChangesAsync();
        }

        using var context = BuildMovesContext();
        var service = new AttackService(context);
        var tackle = await service.GetAttackByNameAsync("tackle");
        Assert.NotNull(tackle);

        var attacker = new Creature("Attacker") { Level = 50 };
        attacker.CalculateStats();
        attacker.AddAttack(tackle);

        var defender = new Creature("Defender") { Level = 50 };
        defender.CalculateStats();
        defender.Attributes.HP = 9999;
        defender.Attributes.MaxHP = 9999;

        var chart = new Gen1TypeChart();
        for (int i = 0; i < 30; i++)
        {
            var action = new AttackAction(attacker, defender, attacker.MoveSet[0], chart);
            await action.ExecuteAsync();
        }

        Assert.Equal(StatusCondition.None, defender.Battle.Status);
    }

    public void Dispose()
    {
        if (File.Exists(_movesDb))
            File.Delete(_movesDb);
    }
}
