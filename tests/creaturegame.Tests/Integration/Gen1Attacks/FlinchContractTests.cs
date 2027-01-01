using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Flinch moves (Stomp, Rolling Kick, Headbutt, …) set the target's flinch flag on hit, never on a
/// miss. Flinch only matters across the turn loop — a flinched battler that hasn't moved yet loses
/// its turn — so the third test drives a full <see cref="Battle"/> with a faster flincher to prove
/// the flag is actually consumed in real play (set in <c>AttackAction</c>, read in
/// <c>StatusResolver.CanAct</c>), not just stored.
/// </summary>
[Collection(MovesCollection.Name)]
public class FlinchContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Theory]
    [InlineData("stomp")]
    [InlineData("rolling-kick")]
    [InlineData("headbutt")]
    [InlineData("bite")]
    [InlineData("low-kick")]
    [InlineData("bone-club")]
    [InlineData("hyper-fang")] // Gen 1: 10% flinch
    public async Task SetsFlinchFlagOnHit(string moveName)
    {
        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance) // forces the secondary chance to land
            .Defender(TestCreatures.Make("Defender", hp: 500))
            .Use(Move(moveName));

        Assert.True(result.Has<DamageDealt>());
        Assert.True(result.Defender.Battle.IsFlinched);
    }

    [Theory]
    [InlineData("stomp")]
    [InlineData("rolling-kick")]
    [InlineData("headbutt")]
    [InlineData("bite")]
    [InlineData("low-kick")]
    [InlineData("bone-club")]
    [InlineData("hyper-fang")]
    public async Task NoFlinchOnMiss(string moveName)
    {
        var result = await new MoveScenario()
            .Rules(NeverHitRules.Instance)
            .Defender(TestCreatures.Make("Defender", hp: 500))
            .Use(Move(moveName));

        Assert.True(result.Has<MoveMissed>());
        Assert.False(result.Defender.Battle.IsFlinched);
    }

    [Theory]
    [InlineData(200)] // the decoy survives the hit
    [InlineData(1)] // the hit breaks the decoy — Gen 1 still spends the whole move effect on the sub
    public async Task SubstituteShieldsTheTargetFromFlinch(int substituteHp)
    {
        // pokered FlinchSideEffect: CheckTargetSubstitute / ret nz; AttackSubstitute also zeroes the move's effect
        // when the decoy breaks. ForceSecondaryRules makes the 10-30% roll land, so only the shield can stop it.
        var defender = TestCreatures.Make("Defender", hp: 500);
        defender.Battle.SubstituteHp = substituteHp;

        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(defender)
            .Use(Move("stomp"));

        Assert.False(result.Defender.Battle.IsFlinched);
    }

    [Fact]
    public async Task AnAltProfileFlinchLandsThroughASubstitute()
    {
        var defender = TestCreatures.Make("Defender", hp: 500);
        defender.Battle.SubstituteHp = 200;
        bool stops = TestAltProfile.Instance.BattleRules.SubstituteStopsSecondary(
            SecondaryEffectKind.Flinch
        );

        var result = await new MoveScenario()
            .Rules(
                new ScriptableRules()
                    .Deterministic()
                    .ForceSecondary()
                    .SubstituteStopsSecondaryOf(SecondaryEffectKind.Flinch, stops)
            )
            .Defender(defender)
            .Use(Move("stomp"));

        Assert.True(result.Defender.Battle.IsFlinched);
    }

    [Fact]
    public async Task FasterFlincherMakesTargetLoseItsTurn()
    {
        // Player outspeeds and Stomps every turn with flinch forced to land. The enemy is flinched
        // before it can act, so it never gets a move off — assert FlinchBlocked fires and the enemy
        // never emits MoveUsed across the whole battle. The enemy is tanky enough to survive several
        // turns (so it actually reaches its blocked action) but still faints eventually.
        var player = TestCreatures.Make("Player", attack: 80, speed: 200);
        player.AddAttack(Move("stomp"));

        var enemy = TestCreatures.Make("Enemy", hp: 300, defense: 100, speed: 1);
        enemy.AddAttack(
            new Attack
            {
                Name = "Tackle",
                BaseDamage = 40,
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
                Rules = ForceSecondaryRules.Instance,
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        Assert.Contains(emitter.Events, e => e is FlinchBlocked f && f.CreatureName == "Enemy");
        Assert.DoesNotContain(emitter.Events, e => e is MoveUsed m && m.AttackerName == "Enemy");
        Assert.False(enemy.IsAlive());
        Assert.True(player.IsAlive());
    }

    [Fact]
    public async Task SlowerFlincherDoesNotCostTargetItsNextTurn()
    {
        // The enemy outspeeds and acts first, so the player's (slower) Stomp flinches it AFTER its action. The
        // flag must not survive into turn 2 — the enemy should still get a move off every turn.
        var player = TestCreatures.Make("Player", hp: 300, attack: 80, speed: 1);
        player.AddAttack(Move("stomp"));

        var enemy = TestCreatures.Make("Enemy", hp: 300, defense: 100, speed: 200);
        enemy.AddAttack(
            new Attack
            {
                Name = "Tackle",
                BaseDamage = 40,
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
                Rules = ForceSecondaryRules.Instance,
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        Assert.DoesNotContain(emitter.Events, e => e is FlinchBlocked);
        Assert.True(emitter.Events.Count(e => e is MoveUsed m && m.AttackerName == "Enemy") >= 2);
    }
}
