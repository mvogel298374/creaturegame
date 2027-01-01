using creaturegame.Combat;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Disable locks one of the target's moves out of selection for several turns. The move-level
/// contract proves it picks a real foe move, deals no damage, and won't stack onto an already-
/// disabled target; the full-<see cref="Battle"/> test proves the lock is actually <i>enforced</i>
/// at move-selection time (the user can't pick it and Struggles when it's their only move) and that
/// the move is re-enabled when the counter runs out.
/// </summary>
[Collection(MovesCollection.Name)]
public class DisableContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task DisableLocksAFoeMoveWithoutDealingDamage()
    {
        var defender = TestCreatures.Make("D", hp: 500);
        defender.AddAttack(Move("pound"));
        defender.AddAttack(Move("scratch"));

        var result = await new MoveScenario().Defender(defender).Use(Move("disable"));

        Assert.False(result.Has<DamageDealt>(), "Disable deals no damage");
        var disabled = result.First<MoveDisabled>();
        Assert.NotNull(disabled);
        Assert.Equal("D", disabled!.TargetName);
        Assert.True(result.Defender.Battle.DisableTurnsRemaining > 0);
        Assert.NotNull(result.Defender.Battle.DisabledMove);
        Assert.Contains(result.Defender.MoveSet, m => m == result.Defender.Battle.DisabledMove);
    }

    [Fact]
    public async Task AMissedDisablePrintsButItFailed()
    {
        var defender = TestCreatures.Make("D", hp: 500);
        defender.AddAttack(Move("pound"));

        var result = await new MoveScenario()
            .Rules(NeverHitRules.Instance)
            .Defender(defender)
            .Use(Move("disable"));

        Assert.True(result.Has<MoveFailed>());
        Assert.False(result.Has<MoveMissed>());
        Assert.Null(result.Defender.Battle.DisabledMove);
    }

    [Fact]
    public async Task TheSeamPicksAMissedDisablesLine()
    {
        var defender = TestCreatures.Make("D", hp: 500);
        defender.AddAttack(Move("pound"));

        var result = await new MoveScenario()
            .Rules(new MissedLineNeverHitRules())
            .Defender(defender)
            .Use(Move("disable"));

        Assert.True(result.Has<MoveMissed>());
        Assert.False(result.Has<MoveFailed>());
    }

    private sealed class MissedLineNeverHitRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 0;

        public override MoveFailureAnnouncement PrimaryEffectFailureAnnouncement =>
            MoveFailureAnnouncement.Missed;
    }

    [Fact]
    public async Task DisableDoesNotStackWhenAMoveIsAlreadyDisabled()
    {
        var defender = TestCreatures.Make("D", hp: 500);
        defender.AddAttack(Move("pound"));
        defender.AddAttack(Move("scratch"));
        defender.Battle.DisabledMove = defender.MoveSet[0];
        defender.Battle.DisableTurnsRemaining = 3;

        var result = await new MoveScenario().Defender(defender).Use(Move("disable"));

        Assert.DoesNotContain(result.Events, e => e is MoveDisabled);
        Assert.Equal(3, result.Defender.Battle.DisableTurnsRemaining); // unchanged
        Assert.Same(defender.MoveSet[0], result.Defender.Battle.DisabledMove); // same locked move
    }

    [Fact]
    public async Task DisabledMoveCannotBeSelectedAndIsReEnabledWhenTheLockExpires()
    {
        // Player knows only Pound, so once Disable locks it the player has no other move and must
        // Struggle until it re-enables. The enemy is faster and Disables; its later Disables fail
        // (the move's already locked). A fixed 2-turn lock + always-hit makes the timeline exact:
        //   turn 1 — enemy Disables Pound; the player's chosen Pound stops at "is disabled!" (2 → 1).
        //   turn 2 — Pound is locked → player Struggles; its attempt ends the lock (re-enabled).
        // The enemy never attacks, so the player (huge HP) outlasts the enemy, which dies to the
        // accumulating Pound/Struggle damage — the loop is guaranteed to terminate.
        var player = TestCreatures.Make("Player", hp: 99999, attack: 150, speed: 1);
        player.AddAttack(Move("pound"));

        var enemy = TestCreatures.Make("Enemy", hp: 1500, defense: 60, speed: 200);
        enemy.AddAttack(Move("disable"));

        var emitter = new RecordingEmitter();
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            AutoSelectInput.Instance,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = new FixedDisableRules(2),
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        Assert.Contains(
            emitter.Events,
            e => e is MoveDisabled d && d.TargetName == "Player" && d.MoveName == "pound"
        );
        Assert.Contains(
            emitter.Events,
            e => e is MoveReEnabled r && r.CreatureName == "Player" && r.MoveName == "pound"
        );
        // Enforcement: while Pound was locked the player had no other move, so it Struggled.
        Assert.Contains(
            emitter.Events,
            e => e is MoveUsed m && m.AttackerName == "Player" && m.MoveName == "Struggle"
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheSeamDecidesWhetherAMimicCopyOfTheDisabledMoveIsDisabledToo(
        bool matchesMoveId
    )
    {
        var player = TestCreatures.Make("Player", hp: 2000, attack: 200, speed: 200);
        player.AddAttack(Move("tackle"));
        player.AddAttack(Move("mimic"));
        var enemy = TestCreatures.Make("Enemy", hp: 200, defense: 20, speed: 1);
        enemy.AddAttack(Move("tackle"));
        enemy.AddAttack(Move("disable"));
        enemy.AddAttack(Move("growl"));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("mimic", "tackle").PicksMimic(0),
            new ScriptedInput("disable", "growl"),
            new FixedDisableRules(3, matchesMoveId),
            new HighestRollSource()
        );

        var locked = Assert.Single(emitter.Of<MoveDisabled>());
        Assert.Equal(("Player", "tackle"), (locked.TargetName, locked.MoveName));
        var blocked = emitter.Of<MoveIsDisabled>().ToList();
        if (matchesMoveId)
            Assert.Equal(["tackle", "tackle"], blocked.Select(b => b.MoveName));
        else
            Assert.Empty(blocked);
        Assert.False(enemy.IsAlive());
    }

    [Fact]
    public async Task AMirrorMovedFlyIntoADisabledFlySlotIsDisabledOnItsReleaseAndStaysOutOfReach()
    {
        var player = TestCreatures.Make("Player", hp: 99999, attack: 150, speed: 1);
        player.AddAttack(Move("fly"));
        player.AddAttack(Move("mirror-move"));
        player.AddAttack(Move("growl"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, defense: 20, speed: 200);
        enemy.AddAttack(Move("disable"));
        enemy.AddAttack(Move("fly"));
        enemy.AddAttack(Move("tackle"));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("growl", "growl", "mirror-move", "tackle"),
            new ScriptedInput("disable", "fly", "tackle"),
            new FixedDisableRules(8),
            new LowestRollSource()
        );

        var events = emitter.Events.ToList();
        Assert.Equal("fly", Assert.Single(emitter.Of<MoveDisabled>()).MoveName);
        int blockedAt = events.FindIndex(e =>
            e is MoveIsDisabled { CreatureName: "Player", MoveName: "fly" }
        );
        Assert.True(blockedAt >= 0, "the called Fly's release turn stops at \"is disabled!\"");
        Assert.Contains(
            events.Skip(blockedAt + 1),
            e => e is MoveMissed { AttackerName: "Enemy", MoveName: "tackle" }
        );
        Assert.False(enemy.IsAlive());
    }

    [Fact]
    public async Task MetronomeCallingTheDisabledMoveStillRunsOnTheCallingTurn()
    {
        var player = TestCreatures.Make("Player", hp: 2000, attack: 200, speed: 1);
        player.AddAttack(Move("tackle"));
        player.AddAttack(Move("metronome"));
        var enemy = TestCreatures.Make("Enemy", hp: 60, defense: 20, speed: 200);
        enemy.AddAttack(Move("disable"));
        enemy.AddAttack(Move("growl"));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("metronome"),
            new ScriptedInput("disable", "growl"),
            new FixedDisableRules(8),
            new LowestRollSource(),
            movePool: [Move("tackle")]
        );

        Assert.Equal("tackle", Assert.Single(emitter.Of<MoveDisabled>()).MoveName);
        Assert.Empty(emitter.Of<MoveIsDisabled>());
        Assert.Contains(
            emitter.Of<MoveUsed>(),
            m => m is { AttackerName: "Player", MoveName: "tackle" }
        );
        Assert.False(enemy.IsAlive());
    }

    [Fact]
    public async Task AFoesMimicCopyOfItsDisabledMoveIsDisabledToo()
    {
        var player = TestCreatures.Make("Player", hp: 2000, attack: 60, speed: 1);
        player.AddAttack(Move("disable"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 400, defense: 20, speed: 200);
        enemy.AddAttack(Move("tackle"));
        enemy.AddAttack(Move("mimic"));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("disable", "tackle"),
            new ScriptedInput("mimic", "tackle"),
            new ScriptableRules().AlwaysHit().DisableTurns(3),
            new HighestRollSource()
        );

        Assert.Equal("tackle", Assert.Single(emitter.Of<MimicLearned>()).MoveName);
        var locked = Assert.Single(emitter.Of<MoveDisabled>());
        Assert.Equal(("Enemy", "tackle"), (locked.TargetName, locked.MoveName));
        Assert.Equal(
            ["tackle", "tackle"],
            emitter
                .Of<MoveIsDisabled>()
                .Where(b => b.CreatureName == "Enemy")
                .Select(b => b.MoveName)
        );
        Assert.False(enemy.IsAlive());
    }

    [Fact]
    public async Task AMirrorMovedThrashIntoADisabledThrashSlotStaysLockedAndLosesEachTurnUntilReEnabled()
    {
        var player = TestCreatures.Make("Player", hp: 99999, attack: 30, speed: 1);
        player.AddAttack(Move("thrash"));
        player.AddAttack(Move("mirror-move"));
        player.AddAttack(Move("growl"));
        var enemy = TestCreatures.Make("Enemy", hp: 2000, defense: 20, speed: 200);
        enemy.AddAttack(Move("disable"));
        enemy.AddAttack(Move("thrash"));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("growl", "mirror-move", "growl"),
            new ScriptedInput("disable", "thrash"),
            new ScriptableRules().AlwaysHit().DisableTurns(5).RampageTurns(3),
            new LowestRollSource()
        );

        var events = emitter.Events.ToList();
        Assert.Equal("thrash", Assert.Single(emitter.Of<MoveDisabled>()).MoveName);
        int firstBlock = events.FindIndex(e => e is MoveIsDisabled { CreatureName: "Player" });
        int reEnabled = events.FindIndex(e => e is MoveReEnabled { CreatureName: "Player" });
        Assert.True(firstBlock >= 0 && reEnabled > firstBlock);
        var whileLocked = events.Skip(firstBlock).Take(reEnabled - firstBlock).ToList();
        Assert.Equal(
            2,
            whileLocked.Count(e =>
                e is MoveIsDisabled { CreatureName: "Player", MoveName: "thrash" }
            )
        );
        Assert.DoesNotContain(whileLocked, e => e is MoveUsed { AttackerName: "Player" });
        Assert.False(enemy.IsAlive());
    }

    [Fact]
    public async Task ATransformerKeepsTheDisabledMoveNumberSoTheCopiedMoveIsDisabled()
    {
        var player = TestCreatures.Make("Player", hp: 2000, speed: 1);
        player.AddAttack(Move("transform"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 60, attack: 200, defense: 20, speed: 200);
        enemy.AddAttack(Move("tackle"));
        enemy.AddAttack(Move("disable"));

        var emitter = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("transform", "tackle"),
            new ScriptedInput("disable", "tackle"),
            new ScriptableRules().AlwaysHit().DisableTurns(3),
            new HighestRollSource()
        );

        var events = emitter.Events.ToList();
        Assert.Equal("tackle", Assert.Single(emitter.Of<MoveDisabled>()).MoveName);
        int transformed = events.FindIndex(e => e is TransformedInto { CreatureName: "Player" });
        int blocked = events.FindIndex(e =>
            e is MoveIsDisabled { CreatureName: "Player", MoveName: "tackle" }
        );
        Assert.True(transformed >= 0 && blocked > transformed);
        Assert.False(enemy.IsAlive());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task DisableNeverPicksAMoveWithoutPp(int seed)
    {
        // The enemy Disables the player, the direction pokered checks PP in (effects.asm:1319-1343).
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 1);
        foreach (var name in new[] { "pound", "scratch", "tackle", "growl" })
            player.AddAttack(Move(name));
        foreach (var slot in player.MoveSet.Where(m => m.Base.Name != "scratch"))
            slot.PowerPointsCurrent = 0;
        var enemy = TestCreatures.Make("Enemy", hp: 150, defense: 20, speed: 200);
        enemy.AddAttack(Move("disable"));
        enemy.AddAttack(Move("splash"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("scratch"),
            new ScriptedInput("disable", "splash"),
            new CopyingMoveRules { DisableTurns = 3 },
            new SeededRandomSource(seed)
        );

        var disabled = Assert.Single(log.Of<MoveDisabled>());
        Assert.Equal(("Player", "scratch"), (disabled.TargetName, disabled.MoveName));
    }

    [Theory]
    [InlineData("pound", "scratch")]
    [InlineData("scratch", "pound")]
    public async Task AnAltProfileDisableTakesTheFoesLastMove(string first, string then)
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 1);
        player.AddAttack(Move("disable"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, defense: 20, speed: 200);
        enemy.AddAttack(Move("pound"));
        enemy.AddAttack(Move("scratch"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("disable", "strength"),
            new ScriptedInput(first, then),
            new CopyingMoveRules
            {
                DisableTurns = 3,
                DisablePick = CopyingMoveRules.Alt.DisableTarget,
            }
        );

        Assert.Equal(first, Assert.Single(log.Of<MoveDisabled>()).MoveName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnAltProfileDisableFailsWhenTheFoeHasNotMovedOrStruggled(bool struggled)
    {
        var player = TestCreatures.Make(
            "Player",
            hp: 9999,
            attack: 999,
            speed: struggled ? 1 : 200
        );
        player.AddAttack(Move("disable"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, defense: 20, speed: struggled ? 200 : 1);
        enemy.AddAttack(Move("pound"));
        if (struggled)
            enemy.MoveSet[0].PowerPointsCurrent = 0;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("disable", "strength"),
            new ScriptedInput("pound"),
            new CopyingMoveRules { DisablePick = CopyingMoveRules.Alt.DisableTarget }
        );

        Assert.Empty(log.Of<MoveDisabled>());
        Assert.Single(log.Of<MoveFailed>());
        Assert.Equal(
            struggled,
            log.Of<MoveUsed>().Any(m => m.AttackerName == "Enemy" && m.MoveName == "Struggle")
        );
    }

    [Theory]
    [InlineData(false, "scratch")]
    [InlineData(true, null)]
    public async Task AnAltProfileDisableFailsWhenTheLastMovesSlotHasNoPp(
        bool alt,
        string? disabled
    )
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 1);
        player.AddAttack(Move("disable"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, defense: 20, speed: 200);
        enemy.AddAttack(Move("pound"));
        enemy.AddAttack(Move("scratch"));
        enemy.MoveSet[0].PowerPointsCurrent = 1;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("disable", "strength"),
            new ScriptedInput("pound", "scratch"),
            new CopyingMoveRules
            {
                DisableTurns = 3,
                DisablePick = alt ? CopyingMoveRules.Alt.DisableTarget : null,
                OpponentPays = true,
            }
        );

        Assert.Equal(disabled, log.Of<MoveDisabled>().SingleOrDefault()?.MoveName);
        Assert.Equal(alt, log.Of<MoveFailed>().Any());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnAltProfileTransformClearsTheUsersDisable(bool alt)
    {
        var player = TestCreatures.Make("Player", hp: 2000, speed: 1);
        player.AddAttack(Move("transform"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 60, attack: 200, defense: 20, speed: 200);
        enemy.AddAttack(Move("tackle"));
        enemy.AddAttack(Move("disable"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("transform", "tackle"),
            new ScriptedInput("disable", "tackle"),
            new CopyingMoveRules
            {
                DisableTurns = 3,
                TransformLiftsDisable = alt
                    ? CopyingMoveRules.Alt.TransformClearsUsersDisable
                    : null,
            },
            new HighestRollSource()
        );

        Assert.Equal("tackle", Assert.Single(log.Of<MoveDisabled>()).MoveName);
        Assert.Equal(
            !alt,
            log.Of<MoveIsDisabled>().Any(e => e is { CreatureName: "Player", MoveName: "tackle" })
        );
        Assert.False(enemy.IsAlive());
    }

    /// <summary>Always hits and locks Disable for a fixed number of turns — deterministic timeline.</summary>
    private sealed class FixedDisableRules(int turns, bool? matchesMoveId = null)
        : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256; // always hit

        public override int RollDisableTurns() => turns;

        public override bool DisabledMoveCheckMatchesMoveId =>
            matchesMoveId ?? base.DisabledMoveCheckMatchesMoveId;
    }
}
