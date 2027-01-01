using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Rest (Gen 1): the user fully restores HP, cures any major status, then forces itself asleep for a
/// fixed number of turns (<see cref="IBattleRules.RestSleepTurns"/>, distinct from the random sleep a
/// status move inflicts). It fails if the user is already at full HP. The forced sleep is consumed by
/// the normal turn-loop sleep handling, so the last test drives a full <see cref="Battle"/> to prove
/// the Rest user actually skips turns rather than just carrying a counter.
/// </summary>
[Collection(MovesCollection.Name)]
public class RestContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task HealsToFullAndFallsAsleepForTheFixedDuration()
    {
        var user = TestCreatures.Make("A", hp: 200);
        user.Attributes.ReceiveDamage(150); // down to 50/200

        var result = await new MoveScenario().Attacker(user).Use(Move("rest"));

        Assert.False(result.Has<DamageDealt>(), "Rest is a status move — no damage");
        Assert.Equal(user.Attributes.MaxHP, user.Attributes.HP); // fully healed
        Assert.Equal(StatusCondition.Sleep, result.Attacker.Battle.Status);
        // The sleep is self-inflicted — Rest must NOT put the foe to sleep (TryApplyStatus runs first).
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.Equal(Gen1BattleRules.Instance.RestSleepTurns, result.Attacker.Battle.SleepTurns);

        var healed = result.First<Healed>();
        Assert.NotNull(healed);
        Assert.Equal(150, healed!.HealAmount); // the *actual* amount restored, not MaxHP
        Assert.True(result.Has<Rested>());
    }

    // GENERATION_SEAMS.md §2, Heal failure.
    [Theory]
    [InlineData(600, 600)]
    [InlineData(600, 345)]
    [InlineData(600, 89)]
    [InlineData(300, 45)]
    public async Task FailsAtFullHpAndAtTheLowByteBugGaps(int maxHp, int hp)
    {
        var user = TestCreatures.Make("A", hp: maxHp);
        user.Attributes.HP = hp;

        var result = await new MoveScenario().Attacker(user).Use(Move("rest"));

        Assert.True(result.Has<MoveFailed>());
        Assert.False(result.Has<MoveMissed>());
        Assert.False(result.Has<Healed>());
        Assert.Equal(StatusCondition.None, result.Attacker.Battle.Status);
        Assert.Equal(hp, user.Attributes.HP);
        Assert.Equal(result.Move.Base.PowerPointsMax - 1, result.Move.PowerPointsCurrent);
    }

    [Theory]
    [InlineData(600, 346)]
    [InlineData(511, 256)]
    public async Task RestsOutsideTheBugGaps(int maxHp, int hp)
    {
        var user = TestCreatures.Make("A", hp: maxHp);
        user.Attributes.HP = hp;

        var result = await new MoveScenario().Attacker(user).Use(Move("rest"));

        Assert.False(result.Has<MoveFailed>());
        Assert.Equal(maxHp, user.Attributes.HP);
        Assert.Equal(StatusCondition.Sleep, result.Attacker.Battle.Status);
    }

    // pokered move_effects/heal.asm:20-48: Rest heals to max and its sleep overwrites any status.
    [Theory]
    [InlineData(StatusCondition.None)]
    [InlineData(StatusCondition.Poison)]
    [InlineData(StatusCondition.BadPoison)]
    [InlineData(StatusCondition.Burn)]
    [InlineData(StatusCondition.Paralysis)]
    public async Task RestHealsFullyAndReplacesAnyStatus(StatusCondition status)
    {
        var user = TestCreatures.Make("A", hp: 200);
        user.Attributes.ReceiveDamage(150);
        user.Battle.Status = status;

        var result = await new MoveScenario().Attacker(user).Use(Move("rest"));

        Assert.Equal(StatusCondition.Sleep, result.Attacker.Battle.Status);
        Assert.Equal(200, user.Attributes.HP);
        Assert.Equal(status != StatusCondition.None, result.First<Rested>()!.CuredStatus);
    }

    // The alt profile heals half (RestHealFraction) and fails a statused user (RestReplacesStatus).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnAltProfileRestHealsHalfAndFailsOnAStatusedUser(bool statused)
    {
        var user = TestCreatures.Make("A", hp: 200);
        user.Attributes.ReceiveDamage(150);
        if (statused)
            user.Battle.Status = StatusCondition.Poison;

        var result = await new MoveScenario()
            .Rules(TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0)))
            .Attacker(user)
            .Use(Move("rest"));

        Assert.Equal(statused ? 50 : 150, user.Attributes.HP);
        Assert.Equal(
            statused ? StatusCondition.Poison : StatusCondition.Sleep,
            result.Attacker.Battle.Status
        );
        Assert.Equal(!statused, result.Has<Rested>());
    }

    // pokered prints the sleep line, then fills the HP bar and prints "regained health!" (heal.asm:36-98).
    [Theory]
    [InlineData(false, false, RestLine.StartedSleeping)]
    [InlineData(false, true, RestLine.StartedSleeping)]
    [InlineData(true, false, RestLine.WentToSleep)]
    public async Task RestPrintsItsLineBeforeTheHeal(bool alt, bool statused, RestLine line)
    {
        var user = TestCreatures.Make("A", hp: 200);
        user.Attributes.ReceiveDamage(150);
        if (statused)
            user.Battle.Status = StatusCondition.Burn;
        var scenario = new MoveScenario().Attacker(user);
        if (alt)
            scenario = scenario.Rules(
                TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0))
            );

        var result = await scenario.Use(Move("rest"));

        var rested = result.First<Rested>()!;
        Assert.Equal((line, statused), (rested.Line, rested.CuredStatus));
        var events = result.Events.ToList();
        Assert.True(events.IndexOf(rested) < events.FindIndex(e => e is Healed));
        Assert.False(result.Has<StatusApplied>());
    }

    // Full-Battle proof that Rest's sleep is actually enforced across the turn loop: a Rest-only user,
    // started below full HP, Rests on turn 1 and is then forced to skip turns (ActionBlocked: Sleep)
    // while the foe keeps hitting. The foe out-damages a single Rest heal over the sleep window, so the
    // battle terminates with the user fainting — guaranteeing the user is asleep (and blocked) for at
    // least the turn after Rest, never getting another action off.
    [Fact]
    public async Task RestUserIsForcedToSkipTurnsWhileAsleep()
    {
        var player = TestCreatures.Make("Player", hp: 120, speed: 200);
        player.Attributes.ReceiveDamage(80); // 40/120 so Rest succeeds on turn 1
        player.AddAttack(Move("rest")); // only move ⇒ AutoSelect always picks Rest

        var enemy = TestCreatures.Make("Enemy", attack: 200, speed: 1);
        enemy.AddAttack(
            new Attack
            {
                Name = "Tackle",
                BaseDamage = 60,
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
                // No-crit (and seeded) for determinism: the enemy's Tackle is Normal from a Normal-type
                // enemy, so a random crit (1.5× STAB × 2× crit ≈ 162) could one-shot the freshly-healed
                // 120-HP player on turn 1 — ending the battle before any forced-sleep turn and dropping the
                // ActionBlocked assertion below. With no crit a single hit (~81) never kills from full, so
                // the player reliably survives turn 1, is sleep-blocked on turn 2, and faints there.
                Rules = NoVarianceNoCritHitRules.Instance,
                Emitter = emitter,
                Rng = new SeededRandomSource(0),
            }
        );
        await battle.StartFightAsync();

        // Rest fired: healed + put itself to sleep.
        Assert.Contains(emitter.Events, e => e is Healed h && h.CreatureName == "Player");
        Assert.Contains(emitter.Events, e => e is Rested r && r.CreatureName == "Player");
        // The forced sleep was consumed in the loop — the player lost a turn to it.
        Assert.Contains(
            emitter.Events,
            e =>
                e is ActionBlocked a
                && a.CreatureName == "Player"
                && a.Reason == StatusCondition.Sleep
        );
        // The player never got a second action off (only ever used Rest, then slept until it fainted).
        Assert.DoesNotContain(
            emitter.Events,
            e => e is MoveUsed m && m.AttackerName == "Player" && m.MoveName != "rest"
        );
        // Rest's sleep is self-inflicted — the enemy must never be put to sleep by it.
        Assert.NotEqual(StatusCondition.Sleep, enemy.Battle.Status);
        Assert.DoesNotContain(
            emitter.Events,
            e =>
                e is StatusApplied s && s.TargetName == "Enemy" && s.Status == StatusCondition.Sleep
        );
        Assert.False(player.IsAlive());
    }
}
