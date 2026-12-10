using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.Integration.Interactions;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>The rules seam picks a precondition failure's line. See GENERATION_PROFILE.md §3.</summary>
[Collection(MovesCollection.Name)]
public class FailureAnnouncementTests(MovesFixture moves) : InteractionTest(moves)
{
    private static IBattleRules AltRules() =>
        TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0));

    private Task<BattleScenarioResult> SlowerOhkoBattle(IBattleRules? rules)
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 50,
            DamageType.Normal,
            "fissure",
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 1, attack: 1, speed: 200, DamageType.Normal, "splash");
        var scenario = new BattleScenario()
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("fissure", "tackle")
            .EnemyUses("splash");
        return (rules is null ? scenario : scenario.Rules(rules)).RunAsync();
    }

    private Task<BattleScenarioResult> TrainerRoarBattle(IBattleRules? rules)
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 200,
            DamageType.Normal,
            "roar",
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 1, attack: 1, speed: 1, DamageType.Normal, "splash");
        var scenario = new BattleScenario()
            .Escapable(false)
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("roar", "tackle")
            .EnemyUses("splash");
        return (rules is null ? scenario : scenario.Rules(rules)).RunAsync();
    }

    [Fact]
    public async Task Gen1SlowerOhkoUserIsAnnouncedAsUnaffectedNotMissed()
    {
        var result = await SlowerOhkoBattle(rules: null);

        var unaffected = Assert.Single(result.All<MoveUnaffected>());
        Assert.Equal(UnaffectedCause.OneHitKo, unaffected.Cause);
        Assert.Equal("Enemy", unaffected.TargetName);
        Assert.False(result.Has<MoveMissed>());
        Assert.Equal("Player", result.Winner);
    }

    [Fact]
    public async Task Gen1TrainerBattleRoarIsAnnouncedAsUnaffected()
    {
        var result = await TrainerRoarBattle(rules: null);

        var unaffected = Assert.Single(result.All<MoveUnaffected>());
        Assert.Equal(UnaffectedCause.ForceFlee, unaffected.Cause);
        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.Equal("Player", result.Winner);
    }

    [Fact]
    public async Task TheSeamPicksTheOhkoFailureLine()
    {
        var result = await SlowerOhkoBattle(AltRules());

        Assert.False(result.Has<MoveUnaffected>());
        Assert.Contains(result.All<MoveMissed>(), e => e.MoveName == "fissure");
    }

    [Fact]
    public async Task TheSeamPicksTheTrainerRoarFailureLine()
    {
        var result = await TrainerRoarBattle(AltRules());

        Assert.False(result.Has<MoveUnaffected>());
        Assert.Contains(result.All<MoveHadNoEffect>(), e => e.MoveName == "roar");
    }

    private Task<BattleScenarioResult> ThunderWaveBattle(DamageType foeType, IBattleRules rules)
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 200,
            DamageType.Normal,
            "thunder-wave",
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 100, attack: 1, speed: 1, foeType, "splash");
        return new BattleScenario()
            .Rules(rules)
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("thunder-wave", "thunder-wave", "tackle")
            .EnemyUses("splash")
            .RunAsync();
    }

    private Task<BattleScenarioResult> MissedSleepPowderBattle(IBattleRules rules)
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 200,
            DamageType.Normal,
            "sleep-powder",
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 100, attack: 1, speed: 1, DamageType.Water, "rock-throw");
        return new BattleScenario()
            .Rules(rules)
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("sleep-powder", "tackle")
            .EnemyUses("rock-throw")
            .RunAsync();
    }

    [Fact]
    public async Task Gen1StatusMoveOnAStatusedFoeSaysDidntAffect()
    {
        var result = await ThunderWaveBattle(DamageType.Water, AlwaysHitRules.Instance);

        Assert.Single(result.All<StatusApplied>(), s => s.Status == StatusCondition.Paralysis);
        Assert.Single(result.All<MoveDidntAffect>(), e => e.MoveName == "thunder-wave");
        Assert.False(result.Has<MoveHadNoEffect>());
        Assert.Equal("Player", result.Winner);
    }

    [Fact]
    public async Task Gen1TypeImmunityStillSaysDoesntAffect()
    {
        var result = await ThunderWaveBattle(DamageType.Ground, AlwaysHitRules.Instance);

        Assert.Equal(2, result.All<MoveHadNoEffect>().Count(e => e.MoveName == "thunder-wave"));
        Assert.False(result.Has<MoveDidntAffect>());
        Assert.False(result.Has<StatusApplied>());
    }

    [Fact]
    public async Task TheSeamPicksTheStatusNoOpLine()
    {
        var result = await ThunderWaveBattle(DamageType.Water, new AltStatusLinesRules());

        Assert.Single(result.All<MoveHadNoEffect>(), e => e.MoveName == "thunder-wave");
        Assert.False(result.Has<MoveDidntAffect>());
    }

    [Fact]
    public async Task Gen1MissedSleepPowderSaysDidntAffect_AMissedRockThrowStillMisses()
    {
        var result = await MissedSleepPowderBattle(new MissesBelowEightyRules());

        Assert.Single(result.All<MoveDidntAffect>(), e => e.MoveName == "sleep-powder");
        Assert.DoesNotContain(result.All<MoveMissed>(), e => e.MoveName == "sleep-powder");
        Assert.Contains(result.All<MoveMissed>(), e => e.MoveName == "rock-throw");
        Assert.False(result.Has<StatusApplied>());
        Assert.Equal("Player", result.Winner);
    }

    [Fact]
    public async Task TheSeamPicksTheStatusMissLine()
    {
        var result = await MissedSleepPowderBattle(new AltStatusLinesRules());

        Assert.Contains(result.All<MoveMissed>(), e => e.MoveName == "sleep-powder");
        Assert.False(result.Has<MoveDidntAffect>());
    }

    [Theory]
    [InlineData("recover")]
    [InlineData("rest")]
    public async Task TheSeamPicksTheHealFailureCheckAndLine(string moveName)
    {
        var bugGap = TestCreatures.Make("Healer", hp: 600);
        bugGap.Attributes.HP = 600 - 255;
        var full = TestCreatures.Make("Healer", hp: 600);

        var healed = await new MoveScenario()
            .Rules(new AltHealRules())
            .Attacker(bugGap)
            .Use(Move(moveName));
        var failed = await new MoveScenario()
            .Rules(new AltHealRules())
            .Attacker(full)
            .Use(Move(moveName));

        Assert.True(healed.Has<Healed>());
        Assert.Equal(moveName, failed.First<MoveMissed>()?.MoveName);
        Assert.False(failed.Has<MoveFailed>());
    }

    private static readonly Item DireHit = new()
    {
        Id = 56,
        Name = "dire-hit",
        Category = ItemCategory.BattleStatBoost,
        BoostsCrit = true,
    };

    private static readonly Item GuardSpec = new()
    {
        Id = 55,
        Name = "guard-spec",
        Category = ItemCategory.BattleStatBoost,
        SetsMist = true,
    };

    private static bool IsUp(string moveName, Creature user) =>
        moveName switch
        {
            "reflect" => user.Battle.HasReflect,
            "light-screen" => user.Battle.HasLightScreen,
            "mist" => user.Battle.HasMist,
            "focus-energy" => user.Battle.HasFocusEnergy,
            _ => throw new ArgumentOutOfRangeException(nameof(moveName), moveName, null),
        };

    // Turn 1 raises the effect, by the move or the item; the move on turn 2 finds it up.
    private async Task<(RecordingEmitter Log, bool UpAfterwards)> UseWhileAlreadyUp(
        string moveName,
        IBattleRules rules,
        Item? raisedBy = null
    )
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 200,
            DamageType.Normal,
            moveName,
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 1, attack: 1, speed: 1, DamageType.Normal, "splash");
        var bag = new Bag();
        var input = new ScriptedInput(moveName, moveName, "tackle");
        if (raisedBy is not null)
        {
            bag.Add(raisedBy.Id);
            input = new ScriptedInput(moveName, "tackle").UsesItemOnTurn(1, raisedBy);
        }

        bool upAfterwards = false;
        var log = await FullBattle.Fight(
            player,
            enemy,
            input,
            new ScriptedInput("splash"),
            rules,
            playerBag: bag,
            onEvent: e =>
            {
                if (e is TurnEnded)
                    upAfterwards = IsUp(moveName, player);
            }
        );
        return (log, upAfterwards);
    }

    private static int EffectsAnnounced(RecordingEmitter log) =>
        log.Events.Count(e => e is ScreenApplied or MistApplied or FocusEnergyApplied);

    private static BattleEvent LineAfterLastUse(RecordingEmitter log, string moveName) =>
        log.Events.Reverse().TakeWhile(e => e is not MoveUsed u || u.MoveName != moveName).Last();

    [Theory]
    [InlineData("reflect")]
    [InlineData("light-screen")]
    [InlineData("mist")]
    [InlineData("focus-energy")]
    public async Task Gen1ASecondUseWhileTheEffectIsUpSaysButItFailed(string moveName)
    {
        var (log, upAfterwards) = await UseWhileAlreadyUp(
            moveName,
            new ScriptableRules().Deterministic()
        );

        Assert.IsType<MoveFailed>(LineAfterLastUse(log, moveName));
        Assert.Single(log.Of<MoveFailed>());
        Assert.Equal(1, EffectsAnnounced(log));
        Assert.True(upAfterwards);
    }

    [Theory]
    [InlineData("focus-energy")]
    [InlineData("mist")]
    public async Task Gen1TheMoveFailsWhenItsItemAlreadySetTheEffect(string moveName)
    {
        var (log, upAfterwards) = await UseWhileAlreadyUp(
            moveName,
            new ScriptableRules().Deterministic(),
            raisedBy: moveName == "mist" ? GuardSpec : DireHit
        );

        Assert.Single(log.Of<ItemUsed>());
        Assert.IsType<MoveFailed>(LineAfterLastUse(log, moveName));
        Assert.Equal(0, EffectsAnnounced(log));
        Assert.True(upAfterwards);
    }

    [Theory]
    [InlineData("reflect")]
    [InlineData("light-screen")]
    [InlineData("mist")]
    [InlineData("focus-energy")]
    public async Task TheSeamPicksTheAlreadyActiveLine(string moveName)
    {
        var (log, _) = await UseWhileAlreadyUp(moveName, new AltEffectFailureRules());

        var line = Assert.IsType<MoveHadNoEffect>(LineAfterLastUse(log, moveName));
        Assert.Equal("Player", line.TargetName);
        Assert.Empty(log.Of<MoveFailed>());
    }

    // The foe's only move is Splash: locked by the first Disable, or out of PP from the start.
    private async Task<(RecordingEmitter Log, PokemonAttack? Locked, int Turns)> FailingDisable(
        bool foeOutOfPp,
        IBattleRules rules
    )
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 200,
            DamageType.Normal,
            "disable",
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 100, attack: 1, speed: 1, DamageType.Normal, "splash");
        if (foeOutOfPp)
            enemy.MoveSet[0].PowerPointsCurrent = 0;

        PokemonAttack? locked = null;
        int turns = 0;
        var log = await FullBattle.Fight(
            player,
            enemy,
            foeOutOfPp
                ? new ScriptedInput("disable", "tackle")
                : new ScriptedInput("disable", "disable", "tackle"),
            new ScriptedInput("splash"),
            rules,
            onEvent: e =>
            {
                if (e is MoveFailed)
                    (locked, turns) = (
                        enemy.Battle.DisabledMove,
                        enemy.Battle.DisableTurnsRemaining
                    );
            }
        );
        return (log, locked, turns);
    }

    [Fact]
    public async Task Gen1DisableOnAFoeWithADisabledMoveSaysButItFailed()
    {
        var (log, locked, turns) = await FailingDisable(
            foeOutOfPp: false,
            new ScriptableRules().Deterministic().DisableTurns(5)
        );

        Assert.IsType<MoveFailed>(LineAfterLastUse(log, "disable"));
        Assert.Single(log.Of<MoveDisabled>());
        Assert.Equal("splash", locked?.Base.Name);
        Assert.Equal(4, turns); // 5, less the foe's own turn-1 countdown
    }

    [Fact]
    public async Task DisableOnAPayingFoeWithNoPpLeftSaysButItFailed()
    {
        var (log, locked, turns) = await FailingDisable(
            foeOutOfPp: true,
            new ScriptableRules().Deterministic().DisableTurns(5).OpponentPays(true)
        );

        Assert.IsType<MoveFailed>(LineAfterLastUse(log, "disable"));
        Assert.Empty(log.Of<MoveDisabled>());
        Assert.Null(locked);
        Assert.Equal(0, turns);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheSeamPicksAFailedDisablesLine(bool foeOutOfPp)
    {
        var (log, _, _) = await FailingDisable(foeOutOfPp, new AltEffectFailureRules());

        Assert.IsType<MoveMissed>(LineAfterLastUse(log, "disable"));
        Assert.Empty(log.Of<MoveFailed>());
    }

    // The faster player opens with the move under test, then Tackle fells the foe.
    private Task<BattleScenarioResult> OpeningMoveBattle(string moveName, IBattleRules rules)
    {
        var player = Mon(
            "Player",
            hp: 300,
            attack: 999,
            speed: 200,
            DamageType.Normal,
            moveName,
            "tackle"
        );
        var enemy = Mon("Enemy", hp: 100, attack: 1, speed: 1, DamageType.Normal, "splash");
        return new BattleScenario()
            .Rules(rules)
            .Player(player)
            .Enemy(enemy)
            .PlayerUses(moveName, "tackle")
            .EnemyUses("splash")
            .RunAsync();
    }

    // Rock Throw misses the forced roll, Counter faces a foe that hasn't moved, Dream Eater an awake foe.
    [Theory]
    [InlineData("rock-throw", false)]
    [InlineData("counter", false)]
    [InlineData("dream-eater", false)]
    [InlineData("rock-throw", true)]
    [InlineData("counter", true)]
    [InlineData("dream-eater", true)]
    public async Task EveryMissPrintsTheSeamsMissLine(string moveName, bool alt)
    {
        var result = await OpeningMoveBattle(moveName, new SeamLineRules(alt));

        var miss = Assert.Single(result.All<MoveMissed>());
        Assert.Equal(moveName, miss.MoveName);
        Assert.Equal(alt ? MissLine.MoveNamed : MissLine.AttackMissed, miss.Line);
        Assert.Equal("Player", result.Winner);
    }

    [Fact]
    public async Task Gen1MirrorMoveWithNothingToCopySaysTheMirrorMoveFailed()
    {
        var result = await OpeningMoveBattle("mirror-move", new SeamLineRules(alt: false));

        Assert.Single(result.All<MirrorMoveFailed>(), e => e.AttackerName == "Player");
        Assert.False(result.Has<MoveMissed>());
        Assert.False(result.Has<MoveFailed>());
    }

    [Fact]
    public async Task TheSeamPicksMirrorMovesFailureLine()
    {
        var result = await OpeningMoveBattle("mirror-move", new SeamLineRules(alt: true));

        Assert.Single(result.All<MoveFailed>());
        Assert.False(result.Has<MirrorMoveFailed>());
    }

    private sealed class SeamLineRules(bool alt) : MissesBelowEightyRules
    {
        public override MissLine MissLine => alt ? AltRules().MissLine : base.MissLine;

        public override MoveFailureAnnouncement MirrorMoveFailureAnnouncement =>
            alt ? AltRules().MirrorMoveFailureAnnouncement : base.MirrorMoveFailureAnnouncement;
    }

    private sealed class AltEffectFailureRules : NoVarianceNoCritHitRules
    {
        public override int RollDisableTurns() => 5;

        public override MoveFailureAnnouncement AlreadyActiveFailureAnnouncement =>
            AltRules().AlreadyActiveFailureAnnouncement;

        public override MoveFailureAnnouncement PrimaryEffectFailureAnnouncement =>
            AltRules().PrimaryEffectFailureAnnouncement;
    }

    private sealed class AltHealRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override bool HealFails(int currentHp, int maxHp) =>
            AltRules().HealFails(currentHp, maxHp);

        public override MoveFailureAnnouncement HealFailureAnnouncement =>
            AltRules().HealFailureAnnouncement;
    }

    // Forced roll: moves under 80% accuracy (Sleep Powder 75, Rock Throw 65) miss; Tackle and Thunder Wave hit.
    private class MissesBelowEightyRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) =>
            acc < 80 ? 0 : 256;
    }

    private sealed class AltStatusLinesRules : MissesBelowEightyRules
    {
        public override MoveFailureAnnouncement StatusMoveNoOpAnnouncement =>
            AltRules().StatusMoveNoOpAnnouncement;

        public override MoveFailureAnnouncement StatusMoveMissAnnouncement =>
            AltRules().StatusMoveMissAnnouncement;
    }
}
