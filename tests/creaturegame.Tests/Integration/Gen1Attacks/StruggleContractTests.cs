using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>Struggle through the seam. GENERATION_SEAMS.md §2 (Struggle).</summary>
[Collection(MovesCollection.Name)]
public class StruggleContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    private Creature OutOfPpPlayer(DamageType type = DamageType.Normal)
    {
        var player = TestCreatures.Make("Player", type1: type, hp: 1000, speed: 200);
        player.AddAttack(Move("splash"));
        player.MoveSet[0].PowerPointsCurrent = 0;
        return player;
    }

    private Creature SplashingEnemy(DamageType type = DamageType.Normal, int hp = 300)
    {
        var enemy = TestCreatures.Make("Enemy", type1: type, hp: hp, speed: 1);
        enemy.AddAttack(Move("splash"));
        return enemy;
    }

    private static Task<RecordingEmitter> Fight(
        Creature player,
        Creature enemy,
        IBattleRules rules,
        IRandomSource? rng = null,
        Action<BattleEvent>? onEvent = null
    ) =>
        FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("splash"),
            new ScriptedInput("splash"),
            rules,
            rng,
            onEvent: onEvent
        );

    private static DamageDealt FirstStruggleHit(RecordingEmitter log) =>
        log.Of<DamageDealt>().First(d => d.TargetName == "Enemy");

    private static IBattleRules AltRules() =>
        TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0));

    // Each battle draws the same rolls, so only the typing separates the three hits.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StruggleTakesStabAndTheTypeChartOnlyAsANormalMove(bool alt)
    {
        async Task<DamageDealt> Hit(DamageType user, DamageType foe) =>
            FirstStruggleHit(
                await Fight(
                    OutOfPpPlayer(user),
                    SplashingEnemy(foe),
                    alt ? AltRules() : new ScriptableRules().Deterministic()
                )
            );

        var plain = await Hit(DamageType.Fire, DamageType.Normal);
        var stab = await Hit(DamageType.Normal, DamageType.Normal);
        var stabAndChart = await Hit(DamageType.Normal, DamageType.Rock);

        int expectedStab = alt ? plain.Damage : (int)(plain.Damage * 1.5);
        Assert.Equal(expectedStab, stab.Damage);
        Assert.Equal(alt ? plain.Damage : (int)(expectedStab * 0.5), stabAndChart.Damage);
        Assert.Equal(alt ? 1.0 : 0.5, stabAndChart.TypeEffectiveness);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StruggleRollsAccuracyLikeAnyMove(bool struggleSkipsHitTest)
    {
        var enemy = SplashingEnemy(hp: 60);
        IBattleRules rules = struggleSkipsHitTest
            ? new StruggleSkipsHitTestRules()
            : new ScriptableRules().NoCrit().NoVariance();

        var log = await Fight(
            OutOfPpPlayer(),
            enemy,
            rules,
            new CappedRoll(200),
            e =>
            {
                if (e is TurnStarted { TurnNumber: 1 })
                    enemy.Battle.Stages.RaiseEvasion(6);
                if (e is MoveMissed)
                    enemy.Battle.Stages.RaiseEvasion(-6);
            }
        );

        // +6 evasion leaves Gen 1 a threshold of 85, so a roll of 200 misses.
        Assert.Equal(
            !struggleSkipsHitTest,
            log.InTurn(1).Any(e => e is MoveMissed { MoveName: "Struggle" })
        );
        Assert.Equal(
            struggleSkipsHitTest,
            log.InTurn(1).Any(e => e is DamageDealt { TargetName: "Enemy" })
        );
    }

    [Fact]
    public async Task AnOutOfPpPlayerPrintsNoMovesLeftThenStruggles()
    {
        var enemy = SplashingEnemy(hp: 100);
        enemy.MoveSet[0].PowerPointsCurrent = 0;

        var log = await Fight(OutOfPpPlayer(), enemy, new ScriptableRules().Deterministic());

        var turn = log.InTurn(1);
        var line = Assert.Single(turn.OfType<NoMovesLeft>());
        Assert.Equal(("Player", NoMovesLeftLine.HasNoMovesLeft), (line.CreatureName, line.Line));
        int printed = turn.ToList().IndexOf(line);
        int struggled = turn.ToList()
            .FindIndex(e => e is MoveUsed { AttackerName: "Player", MoveName: "Struggle" });
        Assert.True(printed < struggled, "the line comes before the Struggle");
        Assert.Contains(turn, e => e is MoveUsed { AttackerName: "Enemy", MoveName: "Struggle" });
    }

    // The faster player Struggles on turn 1 and the foe's Wrap catches it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APlayerHeldByTheFoesTrapReachesNoMenuToSayItHasNoMovesLeft(bool alt)
    {
        var player = OutOfPpPlayer();
        var enemy = TestCreatures.Make("Enemy", hp: 150, speed: 1);
        enemy.AddAttack(Move("wrap"));
        var heldTurns = new HashSet<int>();

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("splash"),
            new ScriptedInput("wrap"),
            alt ? AltRules() : new HeldThreeTurnsRules(),
            onEvent: e =>
            {
                if (e is TurnStarted t && player.Battle.BindingTurnsRemaining > 0)
                    heldTurns.Add(t.TurnNumber);
            }
        );

        Assert.Contains(log.InTurn(1), e => e is NoMovesLeft);
        Assert.NotEmpty(heldTurns);
        Assert.All(
            heldTurns,
            turn => Assert.Equal(alt, log.InTurn(turn).Any(e => e is NoMovesLeft))
        );
    }

    [Fact]
    public async Task ASleepingPlayerReachesNoMenuToSayItHasNoMovesLeft()
    {
        var player = OutOfPpPlayer();
        var sleepingTurns = new HashSet<int>();

        var log = await Fight(
            player,
            SplashingEnemy(hp: 100),
            new ScriptableRules().Deterministic(),
            onEvent: e =>
            {
                if (e is TurnStarted { TurnNumber: 1 })
                {
                    player.Battle.Status = StatusCondition.Sleep;
                    player.Battle.SleepTurns = 2;
                }
                if (e is TurnStarted t && player.Battle.Status == StatusCondition.Sleep)
                    sleepingTurns.Add(t.TurnNumber);
            }
        );

        Assert.NotEmpty(sleepingTurns);
        Assert.All(
            sleepingTurns,
            turn => Assert.DoesNotContain(log.InTurn(turn), e => e is NoMovesLeft)
        );
        Assert.Contains(log.Events, e => e is NoMovesLeft);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheSeamDecidesWhichMovesAreSelectable(bool tackleUnselectable)
    {
        var player = TestCreatures.Make("Player", hp: 1000, speed: 200);
        player.AddAttack(Move("tackle"));
        IBattleRules rules = tackleUnselectable
            ? new TackleUnselectableRules()
            : new ScriptableRules().Deterministic();

        var log = await FullBattle.Fight(
            player,
            SplashingEnemy(hp: 60),
            new ScriptedInput("tackle"),
            new ScriptedInput("splash"),
            rules
        );

        var turn = log.InTurn(1);
        Assert.Equal(tackleUnselectable, turn.Any(e => e is NoMovesLeft));
        Assert.Equal(
            tackleUnselectable ? "Struggle" : "tackle",
            turn.OfType<MoveUsed>().First(m => m.AttackerName == "Player").MoveName
        );
    }

    // The faster foe has 1 PP left in its only move; the player's Tackle fells it over several turns.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AGen1OpponentNeverStrugglesFromPp(bool alt)
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 1);
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, speed: 200);
        enemy.AddAttack(Move("tackle"));
        enemy.MoveSet[0].PowerPointsCurrent = 1;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            alt ? AltRules() : new ScriptableRules().Deterministic()
        );

        var foeMoves = log.Of<MoveUsed>().Where(m => m.AttackerName == "Enemy").ToList();
        Assert.True(foeMoves.Count > 1, "the foe acts more than once");
        Assert.Equal("tackle", foeMoves[0].MoveName);
        Assert.All(foeMoves.Skip(1), m => Assert.Equal(alt ? "Struggle" : "tackle", m.MoveName));
        Assert.Equal(alt ? 0 : 1, enemy.MoveSet[0].PowerPointsCurrent);
    }

    // The faster player Disables the foe's only move on turn 1; the foe Struggles while it holds.
    [Fact]
    public async Task AnOpponentWhoseOnlyMoveIsDisabledStruggles()
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 200);
        player.AddAttack(Move("disable"));
        player.AddAttack(Move("tackle"));
        var enemy = TestCreatures.Make("Enemy", hp: 150, speed: 1);
        enemy.AddAttack(Move("tackle"));
        int? ppAtStruggle = null;

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("disable", "tackle"),
            new ScriptedInput("tackle"),
            new ScriptableRules().Deterministic().DisableTurns(5),
            onEvent: e =>
            {
                if (e is MoveUsed { AttackerName: "Enemy", MoveName: "Struggle" })
                    ppAtStruggle ??= enemy.MoveSet[0].PowerPointsCurrent;
            }
        );

        Assert.Single(log.Of<MoveDisabled>());
        Assert.Equal(enemy.MoveSet[0].Base.PowerPointsMax, ppAtStruggle);
    }

    private sealed class HeldThreeTurnsRules : DelegatingBattleRules
    {
        public override int RollBindingTurns() => 3;

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollDamageVariance() => DamageVarianceDivisor;
    }

    private sealed class StruggleSkipsHitTestRules : DelegatingBattleRules
    {
        public override bool RunsHitTest(Attack move) =>
            move.Name != "Struggle" && base.RunsHitTest(move);

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollDamageVariance() => DamageVarianceDivisor;
    }

    private sealed class TackleUnselectableRules : DelegatingBattleRules
    {
        public override bool MoveSelectable(PokemonAttack move, Creature user) =>
            move.Base.Name != "tackle" && base.MoveSelectable(move, user);

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollDamageVariance() => DamageVarianceDivisor;
    }

    // Every integer draw returns the value, capped below its bound; NextDouble returns 0.5.
    private sealed class CappedRoll(int value) : IRandomSource
    {
        public int Next(int maxExclusive) => Math.Min(value, maxExclusive - 1);

        public int Next(int minInclusive, int maxExclusive) =>
            Math.Clamp(value, minInclusive, maxExclusive - 1);

        public double NextDouble() => 0.5;
    }
}
