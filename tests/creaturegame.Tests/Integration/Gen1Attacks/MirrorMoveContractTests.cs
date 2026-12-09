using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>Mirror Move copying the foe's last announced move; GENERATION_SEAMS.md §2 (Mirror Move).</summary>
[Collection(MovesCollection.Name)]
public class MirrorMoveContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task MirrorMoveReExecutesTheFoesLastMove()
    {
        var defender = TestCreatures.Make("D", hp: 500);
        defender.Battle.LastMoveUsed = Move("tackle"); // the foe's last move

        var result = await new MoveScenario().Defender(defender).Use(Move("mirror-move"));

        Assert.True(result.Has<DamageDealt>(), "the copied Tackle deals damage to the foe");
        Assert.Contains(result.Events, e => e is MoveUsed m && m.MoveName == "tackle");
    }

    [Fact]
    public async Task MirrorMoveFailsWhenTheFoeHasNotMovedYet()
    {
        var defender = TestCreatures.Make("D", hp: 500); // no LastMoveUsed

        var result = await new MoveScenario().Defender(defender).Use(Move("mirror-move"));

        Assert.True(result.Has<MirrorMoveFailed>());
        Assert.False(result.Has<MoveMissed>());
        Assert.False(result.Has<DamageDealt>());
    }

    [Fact]
    public async Task AFailedMirrorMoveStaysTheUsersLastMoveSoTheFoesMirrorMoveFails()
    {
        // The enemy's turn-2 Mirror Move fails on the fresh switch-in; the send-out erase is off to isolate that.
        var lead = TestCreatures.Make("Lead", hp: 9999, speed: 1);
        lead.AddAttack(Move("tackle"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, speed: 300);
        bench.AddAttack(Move("mirror-move"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 200);
        enemy.AddAttack(Move("tackle"));
        enemy.AddAttack(Move("mirror-move"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("tackle", "mirror-move").TurnPlan(null, 1),
            new ScriptedInput("tackle", "mirror-move", "tackle"),
            new SendOutRules(clearsBoth: false),
            playerParty: party
        );

        Assert.Single(log.Of<MirrorMoveFailed>(), m => m.AttackerName == "Enemy");
        Assert.Single(log.Of<MirrorMoveFailed>(), m => m.AttackerName == "Bench");
        Assert.False(enemy.IsAlive());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MirrorMoveCopiesTheFoesStruggleUnlessTheSeamSaysNo(bool gen1)
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 1);
        player.AddAttack(Move("mirror-move"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, speed: 200);
        enemy.AddAttack(Move("tackle"));
        enemy.MoveSet[0].PowerPointsCurrent = 0;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("mirror-move"),
            new ScriptedInput("tackle"),
            gen1 ? null : new StruggleNotCopyableRules()
        );

        Assert.Equal(
            gen1,
            log.Of<MoveUsed>().Any(m => m.AttackerName == "Player" && m.MoveName == "Struggle")
        );
        Assert.Equal(gen1, log.Of<RecoilDamage>().Any(r => r.SourceName == "Player"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheSeamDecidesWhetherASendOutErasesTheFoesLastMove(bool clearsBoth)
    {
        // The enemy is fully paralysed from its second attempt, so it never moves after the switch.
        var lead = TestCreatures.Make("Lead", hp: 9999, speed: 300);
        lead.AddAttack(Move("thunder-wave"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, speed: 300);
        bench.AddAttack(Move("mirror-move"));
        bench.AddAttack(Move("strength"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 500, speed: 200);
        enemy.AddAttack(Move("tackle"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("thunder-wave", "mirror-move", "strength").TurnPlan(null, 1),
            new ScriptedInput("tackle"),
            new SendOutRules(clearsBoth),
            playerParty: party
        );

        bool benchCopiedTackle = log.Of<MoveUsed>()
            .Any(m => m.AttackerName == "Bench" && m.MoveName == "tackle");
        Assert.Equal(!clearsBoth, benchCopiedTackle);
        Assert.Equal(clearsBoth, log.Of<MirrorMoveFailed>().Any(m => m.AttackerName == "Bench"));
    }

    [Fact]
    public async Task MirrorMoveCopiesBideFromItsFirstTurn()
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 1);
        player.AddAttack(Move("mirror-move"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 200);
        enemy.AddAttack(Move("bide"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("mirror-move", "mirror-move", "mirror-move", "strength"),
            new ScriptedInput("bide"),
            new ScriptableRules().Deterministic().BideTurns(3)
        );

        var firstTurn = log.Events.TakeWhile(e => e is not TurnEnded).OfType<MoveUsed>();
        Assert.Equal(
            [("Enemy", "bide"), ("Player", "mirror-move"), ("Player", "bide")],
            firstTurn.Select(m => (m.AttackerName, m.MoveName))
        );
    }

    // Turn 2's send-out erases the record; Thrash's repeats and Bide's turn-3 release print no "used" to restore it.
    [Theory]
    [InlineData("thrash")]
    [InlineData("bide")]
    public async Task AfterASwitch_MirrorMoveFailsOnALockInThatPrintsNoUsedLine(string lockIn)
    {
        var lead = TestCreatures.Make("Lead", hp: 9999, speed: 1);
        lead.AddAttack(Move("splash"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, speed: 300);
        foreach (var move in new[] { "splash", "mirror-move", "strength" })
            bench.AddAttack(Move(move));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 200);
        enemy.AddAttack(Move(lockIn));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("splash", "splash", "mirror-move", "strength").TurnPlan(null, 1),
            new ScriptedInput(lockIn),
            new ScriptableRules().Deterministic().RampageTurns(6).BideTurns(3),
            playerParty: party
        );

        Assert.Single(log.Of<MirrorMoveFailed>(), m => m.AttackerName == "Bench");
        Assert.DoesNotContain(
            log.Of<MoveUsed>(),
            m => m.AttackerName == "Bench" && m.MoveName == lockIn
        );
    }

    [Fact]
    public async Task ABindingRepeatLeavesTheLastMoveRecordAlone()
    {
        var binder = TestCreatures.Make("Binder");
        var victim = TestCreatures.Make("Victim", hp: 500);
        binder.Battle.BindingTarget = victim;
        binder.Battle.BindingMove = new PokemonAttack(Move("wrap"));
        binder.Battle.LastMoveUsed = Move("tackle");
        victim.Battle.BindingTurnsRemaining = 2;

        var result = await new MoveScenario().Attacker(binder).Defender(victim).Use(Move("wrap"));

        Assert.True(result.Has<BindingContinues>());
        Assert.Equal("tackle", binder.Battle.LastMoveUsed?.Name);
    }

    private sealed class StruggleNotCopyableRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override bool MirrorMoveCanCopy(Attack lastMove) =>
            lastMove.Name != "Struggle" && base.MirrorMoveCanCopy(lastMove);
    }

    private sealed class SendOutRules(bool clearsBoth) : DelegatingBattleRules
    {
        private int _paralysisChecks;

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0;

        public override bool RollsFullParalysis(IRandomSource rng) => ++_paralysisChecks >= 2;

        public override bool SendOutClearsBothLastMoves => clearsBoth;
    }

    // Turn 2: the player charges Razor Wind, then the enemy's Mirror Move copies the player's last move.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheSeamDecidesWhetherATwoTurnMoveIsRecordedOnItsChargeTurn(bool alt)
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 200);
        player.AddAttack(Move("tackle"));
        player.AddAttack(Move("razor-wind"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 1);
        enemy.AddAttack(Move("splash"));
        enemy.AddAttack(Move("mirror-move"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("tackle", "razor-wind", "razor-wind", "tackle"),
            new ScriptedInput("splash", "mirror-move", "splash"),
            new CopyingMoveRules
            {
                TwoTurnRecordedOn = alt ? CopyingMoveRules.Alt.TwoTurnMoveRecordedOn : null,
            }
        );

        var enemyTurn2 = log.InTurn(2).OfType<MoveUsed>().Where(m => m.AttackerName == "Enemy");
        Assert.Equal(
            alt ? ["mirror-move"] : ["mirror-move", "tackle"],
            enemyTurn2.Select(m => m.MoveName)
        );
        Assert.Equal(alt, log.InTurn(2).OfType<ChargingUp>().Any(c => c.CreatureName == "Enemy"));
    }
}
