using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Moves whose effect is singular — it doesn't (yet) form a family with other moves. Each gets its
/// own focused contract here until a second move of the same kind justifies promoting it to its own
/// capability class.
/// <list type="bullet">
/// <item><b>Pay Day</b> — deals normal damage and scatters coins = multiplier × user level.</item>
/// <item><b>Roar / Whirlwind</b> — end a wild battle in Gen 1: the target is scared off and flees
/// (<c>MoveEffect.ForceFlee</c>); <b>Teleport</b> makes its user flee (<c>MoveEffect.Teleport</c>).</item>
/// <item><b>Haze / Metronome / Self-Destruct</b> — engine mechanics unit-tested in CoreMechanicsTests;
/// here the <i>real imported rows</i> are driven through <c>AttackAction</c> to prove the mapping works.</item>
/// </list>
/// </summary>
[Collection(MovesCollection.Name)]
public class UniqueMoveEffectContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task PayDayScattersCoinsEqualToMultiplierTimesLevel()
    {
        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("A", level: 50))
            .Defender(TestCreatures.Make("D", hp: 500))
            .Use(Move("pay-day"));

        var coins = result.First<CoinsScattered>();
        Assert.NotNull(coins);
        Assert.Equal(Gen1BattleRules.Instance.PayDayCoinMultiplier * 50, coins!.Amount);
        Assert.True(result.Has<DamageDealt>(), "Pay Day also deals damage");
    }

    [Fact]
    public async Task TeleportMakesTheUserFlee()
    {
        var move = Move("teleport");
        Assert.Equal(MoveEffect.Teleport, move.Effect);
        var result = await new MoveScenario().Defender(TestCreatures.Make("D", hp: 500)).Use(move);

        Assert.True(result.Has<MoveUsed>());
        Assert.False(result.Has<DamageDealt>());
        Assert.Equal(result.Defender.Attributes.MaxHP, result.Defender.Attributes.HP);
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.Equal("teleport", result.Attacker.Battle.FledFromMove);
        Assert.False(result.Defender.Battle.HasFled);
        Assert.Equal(move.PowerPointsMax - 1, result.Move.PowerPointsCurrent);
    }

    // Roar / Whirlwind (real imported rows): in a wild battle the target is scared off — it's flagged to flee
    // (the Battle loop ends the encounter on it; see ForceFleeTests). No damage, PP spent. Pins the DB row →
    // MoveEffect.ForceFlee mapping + the effect, driven through the real AttackAction.
    [Theory]
    [InlineData("roar")]
    [InlineData("whirlwind")]
    public async Task RoarAndWhirlwindScareTheTargetIntoFleeing(string moveName)
    {
        var move = Move(moveName);
        var result = await new MoveScenario().Defender(TestCreatures.Make("D", hp: 500)).Use(move);

        Assert.True(result.Has<MoveUsed>());
        Assert.False(result.Has<DamageDealt>());
        Assert.True(result.Defender.Battle.HasFled); // scared off — the wild battle will end on this
        // Roar/Whirlwind only scare the foe off — they inflict NO status (TryApplyStatus runs before the
        // effect, so a DB row that resolved a non-None StatusEffect would leak a status onto the fleeing foe).
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.Equal(move.PowerPointsMax - 1, result.Move.PowerPointsCurrent);
    }

    // --- Haze through the seam (GENERATION_SEAMS.md §2, Haze): the faster player uses Haze on turn 1 ---

    private static readonly IBattleRules AltRules = TestAltProfile.Instance.BuildBattleRules(
        new SeededRandomSource(0)
    );

    // The state is put in place as Haze is announced, so turn-start resets can't touch it.
    private async Task<RecordingEmitter> HazeBattle(
        IBattleRules rules,
        Action<Creature, Creature> asHazeIsUsed,
        Action<Creature, Creature>? asHazeResolves = null,
        string enemyMove = "splash",
        int enemyHp = 60
    )
    {
        var player = TestCreatures.Make("Player", hp: 500, speed: 200);
        player.AddAttack(Move("haze"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: enemyHp, speed: 1);
        enemy.AddAttack(Move(enemyMove));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("haze", "tackle"),
            new ScriptedInput(enemyMove),
            rules,
            onEvent: e =>
            {
                if (e is MoveUsed { MoveName: "haze" })
                    asHazeIsUsed(player, enemy);
                if (e is HazeClearedStages)
                    asHazeResolves?.Invoke(player, enemy);
            }
        );
    }

    private static void PutUp(HazeClears state, Creature c)
    {
        var b = c.Battle;
        switch (state)
        {
            case HazeClears.StatStages:
                b.Stages.RaiseAttack(2);
                break;
            case HazeClears.Confusion:
                b.ConfusedTurns = 3;
                break;
            case HazeClears.Disable:
                b.DisabledMove = c.MoveSet[0];
                b.DisableTurnsRemaining = 3;
                break;
            case HazeClears.XAccuracy:
                b.UsingXAccuracy = true;
                break;
            case HazeClears.Mist:
                b.HasMist = true;
                break;
            case HazeClears.FocusEnergy:
                b.HasFocusEnergy = true;
                break;
            case HazeClears.LeechSeed:
                b.HasLeechSeed = true;
                break;
            case HazeClears.Reflect:
                b.HasReflect = true;
                break;
            case HazeClears.LightScreen:
                b.HasLightScreen = true;
                break;
            case HazeClears.ToxicEscalation:
                b.Status = StatusCondition.BadPoison;
                b.ToxicOutlivedStatus = true;
                b.ToxicCounter = 4;
                break;
        }
    }

    private static bool[] Parts(HazeClears state, BattleState b) =>
        state switch
        {
            HazeClears.StatStages => [b.Stages.Attack != 0],
            HazeClears.Confusion => [b.ConfusedTurns > 0],
            HazeClears.Disable => [b.DisabledMove is not null],
            HazeClears.XAccuracy => [b.UsingXAccuracy],
            HazeClears.Mist => [b.HasMist],
            HazeClears.FocusEnergy => [b.HasFocusEnergy],
            HazeClears.LeechSeed => [b.HasLeechSeed],
            HazeClears.Reflect => [b.HasReflect],
            HazeClears.LightScreen => [b.HasLightScreen],
            HazeClears.ToxicEscalation =>
            [
                b.ToxicOutlivedStatus,
                b.ToxicCounter != 1,
                b.Status == StatusCondition.BadPoison,
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(state)),
        };

    // True when every part is up, false when every part is cleared, null when mixed.
    private static bool? IsUp(HazeClears state, BattleState b)
    {
        var parts = Parts(state, b);
        return parts.All(x => x) ? true
            : parts.Any(x => x) ? null
            : false;
    }

    private async Task<(bool? User, bool? Target)> StateAfterHaze(
        IBattleRules rules,
        HazeClears state
    )
    {
        (bool?, bool?) after = default;
        await HazeBattle(
            rules,
            (p, e) =>
            {
                PutUp(state, p);
                PutUp(state, e);
            },
            (p, e) => after = (IsUp(state, p.Battle), IsUp(state, e.Battle))
        );
        return after;
    }

    [Theory]
    [InlineData(HazeClears.StatStages)]
    [InlineData(HazeClears.Confusion)]
    [InlineData(HazeClears.Disable)]
    [InlineData(HazeClears.XAccuracy)]
    [InlineData(HazeClears.Mist)]
    [InlineData(HazeClears.FocusEnergy)]
    [InlineData(HazeClears.LeechSeed)]
    [InlineData(HazeClears.Reflect)]
    [InlineData(HazeClears.LightScreen)]
    [InlineData(HazeClears.ToxicEscalation)]
    public async Task HazeClearsEachVolatileStateOnBothBattlers(HazeClears state)
    {
        var after = await StateAfterHaze(new ScriptableRules().Deterministic(), state);

        Assert.Equal(((bool?)false, (bool?)false), after);
    }

    [Theory]
    [InlineData(HazeClears.StatStages)]
    [InlineData(HazeClears.Confusion)]
    [InlineData(HazeClears.Disable)]
    [InlineData(HazeClears.XAccuracy)]
    [InlineData(HazeClears.Mist)]
    [InlineData(HazeClears.FocusEnergy)]
    [InlineData(HazeClears.LeechSeed)]
    [InlineData(HazeClears.Reflect)]
    [InlineData(HazeClears.LightScreen)]
    [InlineData(HazeClears.ToxicEscalation)]
    public async Task AnAltProfileHazeLeavesEachVolatileStateInPlace(HazeClears state)
    {
        bool kept = state != HazeClears.StatStages;

        var after = await StateAfterHaze(AltRules, state);

        Assert.Equal(((bool?)kept, (bool?)kept), after);
    }

    // ToxicEscalation turns the user's Toxic into a regular poison (pokered haze.asm:57).
    [Theory]
    [InlineData(StatusCondition.Paralysis, StatusCondition.Paralysis)]
    [InlineData(StatusCondition.BadPoison, StatusCondition.Poison)]
    public async Task HazeCuresTheTargetsStatusButNotTheUsers(
        StatusCondition userStatus,
        StatusCondition userAfter
    )
    {
        (StatusCondition, StatusCondition) after = default;

        await HazeBattle(
            new ScriptableRules().Deterministic(),
            (p, e) =>
            {
                p.Battle.Status = userStatus;
                e.Battle.Status = StatusCondition.Burn;
            },
            (p, e) => after = (p.Battle.Status, e.Battle.Status)
        );

        Assert.Equal((userAfter, StatusCondition.None), after);
    }

    [Fact]
    public async Task AnAltProfileHazeLeavesTheTargetsStatus()
    {
        StatusCondition targetAfter = default;

        await HazeBattle(
            AltRules,
            (_, e) => e.Battle.Status = StatusCondition.Burn,
            (_, e) => targetAfter = e.Battle.Status
        );

        Assert.Equal(StatusCondition.Burn, targetAfter);
    }

    private Task<RecordingEmitter> HazeOnASlowerSleeperOrFrozenFoe(
        IBattleRules rules,
        StatusCondition status
    ) =>
        HazeBattle(
            rules,
            (_, e) =>
            {
                e.Battle.Status = status;
                e.Battle.SleepTurns = status == StatusCondition.Sleep ? 3 : 0;
            },
            enemyMove: "tackle",
            enemyHp: 300
        );

    private static int FirstEnemyMoveTurn(RecordingEmitter log) =>
        1
        + log.Events.TakeWhile(e => e is not MoveUsed { AttackerName: "Enemy" })
            .Count(e => e is TurnEnded);

    [Theory]
    [InlineData(StatusCondition.Sleep)]
    [InlineData(StatusCondition.Freeze)]
    public async Task HazeCuringSleepOrFreezeCostsTheTargetItsTurn(StatusCondition status)
    {
        var log = await HazeOnASlowerSleeperOrFrozenFoe(
            new ScriptableRules().Deterministic(),
            status
        );

        var turnOne = log.Events.TakeWhile(e => e is not TurnEnded).ToList();
        Assert.Contains(
            turnOne,
            e => e is ActionBlocked { CreatureName: "Enemy" } b && b.Reason == status
        );
        Assert.Equal(2, FirstEnemyMoveTurn(log));
    }

    [Fact]
    public async Task AHazeCureWithoutTheForfeitLetsTheWokenTargetAct()
    {
        var log = await HazeOnASlowerSleeperOrFrozenFoe(
            new ScriptableRules().Deterministic().HazeCure(HazeStatusCure.Cure),
            StatusCondition.Sleep
        );

        Assert.Equal(1, FirstEnemyMoveTurn(log));
    }

    [Theory]
    [InlineData(false, HazeLine.StatusChangesEliminated)]
    [InlineData(true, HazeLine.StatChangesEliminated)]
    public async Task HazePrintsTheProfilesLine(bool alt, HazeLine expected)
    {
        var log = await HazeBattle(
            alt ? AltRules : new ScriptableRules().Deterministic(),
            (_, _) => { }
        );

        Assert.Equal(expected, log.Of<HazeClearedStages>().Single().Line);
    }

    [Fact]
    public async Task HazeSuppressionDoesNotLeakIntoTheNextTurnWhenTheTargetIsFaster()
    {
        // Regression: when the TARGET is faster than the Haze user, the target already resolves its
        // own legitimate blocked Sleep turn (CanAct's ordinary Sleep branch) before Haze fires later
        // that same turn — so HazeSuppressedStatus gets set too late for this turn's own CanAct call
        // to consume it. Gen 1's move-invalidation write is turn-scoped (the next turn's fresh move
        // selection overwrites it, unread), so the target must be free to act NEXT turn, not forfeit a
        // second turn it never should. Drives a full Battle turn loop, not just AttackAction/CanAct in
        // isolation, since the bug is specifically about state surviving a turn boundary.
        //
        // StartFightAsync() calls ResetBattleState() on both creatures before turn 1, which would wipe
        // a Sleep status set directly on either Creature beforehand — so the sleepy, faster creature is
        // seeded via the `player` role's playerEntryStatus (the one path Battle applies AFTER its own
        // reset), and the Haze user is the (slower) `enemy` role.
        var sleepyAndFaster = TestCreatures.Make("Player", speed: 200);
        sleepyAndFaster.AddAttack(Move("tackle"));

        var hazeUser = TestCreatures.Make("Enemy", hp: 500, speed: 100);
        hazeUser.AddAttack(Move("haze"));

        var emitter = new RecordingEmitter();
        var battle = new Battle(
            sleepyAndFaster,
            hazeUser,
            Gen1TypeChart.Instance,
            AutoSelectInput.Instance,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = AlwaysHitRules.Instance,
                Emitter = emitter,
                PlayerEntryStatus = new CarriedStatus(StatusCondition.Sleep, 3),
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        // Exactly one legitimate block (Player's own natural Sleep turn, turn 1) — never a second,
        // bogus one from a HazeSuppressedStatus that leaked past the turn boundary.
        int playerSleepBlocks = emitter
            .Events.OfType<ActionBlocked>()
            .Count(b => b.CreatureName == "Player" && b.Reason == StatusCondition.Sleep);
        Assert.Equal(1, playerSleepBlocks);
        Assert.Contains(emitter.Events, e => e is MoveUsed m && m.AttackerName == "Player");
    }

    // Metronome (real imported row) calls a move from the pool; a single-move pool makes it deterministic.
    [Fact]
    public async Task MetronomeCallsAMoveFromThePool()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", hp: 500))
            .MovePool(Move("tackle"))
            .Use(Move("metronome"));

        Assert.Contains(result.Events, e => e is MoveUsed m && m.MoveName == "tackle");
        Assert.True(result.Has<DamageDealt>(), "the called move deals damage");
    }

    [Theory]
    [InlineData("metronome", false)]
    [InlineData("struggle", false)]
    [InlineData("mirror-move", true)]
    [InlineData("tackle", true)]
    public void MetronomeCanCallEveryImportedMoveButMetronomeAndStruggle(
        string moveName,
        bool callable
    ) => Assert.Equal(callable, Gen1BattleRules.Instance.MetronomeCanCall(Move(moveName)));

    // Self-Destruct and Explosion (real imported rows, DamageCategory.SelfDestruct) damage the foe and
    // faint the user — Explosion is the higher-power sibling sharing the same category.
    [Theory]
    [InlineData("self-destruct")]
    [InlineData("explosion")]
    public async Task SelfDestructMoveDamagesTheFoeAndFaintsTheUser(string moveName)
    {
        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("A"))
            .Defender(TestCreatures.Make("D", hp: 500))
            .Use(Move(moveName));

        Assert.True(result.Has<DamageDealt>());
        Assert.True(result.Defender.Attributes.HP < 500);
        Assert.False(
            result.Attacker.IsAlive(),
            "the user faints from a Self-Destruct-category move"
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExplosionFaintsItsUserEvenOnAMiss(bool lands)
    {
        var player = TestCreatures.Make("Player", speed: 200);
        player.AddAttack(Move("explosion"));
        var enemy = TestCreatures.Make("Enemy", hp: 9999, speed: 1);
        enemy.AddAttack(Move("swift"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("explosion"),
            new ScriptedInput("swift"),
            new ExplosionRules(lands)
        );

        Assert.Equal(lands, log.Of<DamageDealt>().Any(d => d.TargetName == "Enemy"));
        Assert.DoesNotContain(log.Of<DamageDealt>(), d => d.TargetName == "Player");
        Assert.False(player.IsAlive());
        Assert.True(enemy.IsAlive());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheRulesDecideWhetherAMissedExplosionFaintsItsUser(bool lands)
    {
        var result = await ExplodeWith(new FaintsOnlyWhenLandedRules(lands));

        Assert.Equal(lands, result.Has<DamageDealt>());
        Assert.Equal(!lands, result.Attacker.IsAlive());
    }

    [Fact]
    public async Task AnAltProfilesExplosionLeavesItsUserStanding()
    {
        var result = await ExplodeWith(
            TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0))
        );

        Assert.True(result.Has<DamageDealt>());
        Assert.True(result.Attacker.IsAlive());
    }

    private Task<MoveResult> ExplodeWith(IBattleRules rules) =>
        new MoveScenario()
            .Rules(rules)
            .Defender(TestCreatures.Make("D", hp: 9999))
            .Use(Move("explosion"));

    private class ExplosionRules(bool lands) : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => lands ? 256 : 0;
    }

    private sealed class FaintsOnlyWhenLandedRules(bool lands) : ExplosionRules(lands)
    {
        public override bool SelfDestructFaintsUser(bool landed) => landed;
    }

    // Splash prints its line and leaves both battlers exactly as they were.
    [Fact]
    public async Task SplashDoesNothingButAnnouncesIt()
    {
        var attacker = TestCreatures.Make("A");
        attacker.Battle.Stages.RaiseAttack(2);
        var defender = TestCreatures.Make("D", hp: 500);
        defender.Battle.Stages.RaiseDefense(2);

        var result = await new MoveScenario()
            .Attacker(attacker)
            .Defender(defender)
            .Use(Move("splash"));

        Assert.True(result.Has<SplashResolved>());
        Assert.False(result.Has<DamageDealt>(), "Splash deals no damage");
        // Nothing about either battler changed.
        Assert.Equal(result.Attacker.Attributes.MaxHP, result.Attacker.Attributes.HP);
        Assert.Equal(result.Defender.Attributes.MaxHP, result.Defender.Attributes.HP);
        Assert.Equal(StatusCondition.None, result.Defender.Battle.Status);
        Assert.Equal(2, result.Attacker.Battle.Stages.Attack);
        Assert.Equal(2, result.Defender.Battle.Stages.Defense);
    }

    [Theory]
    [InlineData(false, SplashLine.NoEffect)]
    [InlineData(true, SplashLine.ButNothingHappened)]
    public async Task SplashPrintsItsGenerationsLine(bool alt, SplashLine expected)
    {
        var scenario = new MoveScenario();
        if (alt)
            scenario = scenario.Rules(AltRules);

        var result = await scenario.Use(Move("splash"));

        Assert.Equal(expected, Assert.Single(result.Emitter.Of<SplashResolved>()).Line);
    }
}
