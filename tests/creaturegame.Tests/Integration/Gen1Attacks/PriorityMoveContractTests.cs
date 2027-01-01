using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Priority moves act before lower-priority ones regardless of Speed. Quick Attack has Gen 1
/// priority +1, so a <i>slower</i> Quick Attack user still strikes before a faster foe's
/// normal-priority move. The control test confirms the harness genuinely observes turn order:
/// with a normal-priority move the slower creature moves second. Both run a full <see cref="Battle"/>
/// and read the order moves were announced in.
/// </summary>
[Collection(MovesCollection.Name)]
public class PriorityMoveContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    private readonly MovesFixture _moves = moves;

    // pokered core.asm:371-391: Quick Attack first, Counter last, everything else by speed.
    [Fact]
    public void OnlyQuickAttackAndCounterHaveAPriority()
    {
        var withPriority = _moves
            .All.Where(m => m.Priority != 0)
            .OrderBy(m => m.Name)
            .Select(m => (m.Name, m.Priority));

        Assert.Equal([("counter", -5), ("quick-attack", 1)], withPriority);
    }

    [Theory]
    [InlineData("roar")]
    [InlineData("whirlwind")]
    [InlineData("teleport")]
    public async Task RoarWhirlwindAndTeleportGoByTheUsersOwnSpeed(string moveName)
    {
        Assert.Equal(
            "Player",
            await FirstMoverWhenPlayerUses(moveName, playerSpeed: 250, enemySpeed: 1)
        );
        Assert.Equal(
            "Enemy",
            await FirstMoverWhenPlayerUses(moveName, playerSpeed: 1, enemySpeed: 250)
        );
    }

    // pokered core.asm:375 and :386: both sides using the same exception go to the speed compare.
    [Theory]
    [InlineData("quick-attack")]
    [InlineData("counter")]
    public async Task BothSidesUsingTheSameExceptionFallBackToSpeed(string moveName)
    {
        Assert.Equal(
            "Player",
            await FirstMoverWhenPlayerUses(moveName, playerSpeed: 250, enemySpeed: 1, moveName)
        );
        Assert.Equal(
            "Enemy",
            await FirstMoverWhenPlayerUses(moveName, playerSpeed: 1, enemySpeed: 250, moveName)
        );
    }

    [Fact]
    public async Task CounterMovesAfterASlowerFoesNormalMove()
    {
        Assert.Equal(
            "Enemy",
            await FirstMoverWhenPlayerUses("counter", playerSpeed: 250, enemySpeed: 1)
        );
    }

    [Theory]
    [InlineData("quick-attack", 250, 1, "Enemy")]
    [InlineData("counter", 1, 250, "Player")]
    public async Task TheFoesOwnExceptionOverridesSpeedToo(
        string enemyMove,
        int playerSpeed,
        int enemySpeed,
        string firstMover
    )
    {
        Assert.Equal(
            firstMover,
            await FirstMoverWhenPlayerUses("pound", playerSpeed, enemySpeed, enemyMove)
        );
    }

    // A seeded battle must not depend on whether the order needed the coin (GENERATION_SEAMS.md §2, Turn order).
    [Theory]
    [InlineData("pound", 250, 1)]
    [InlineData("quick-attack", 100, 100)]
    [InlineData("pound", 100, 100)]
    public async Task TheTieRollIsDrawnOnceEveryTurn(
        string playerMove,
        int playerSpeed,
        int enemySpeed
    )
    {
        var rng = new RecordingRandomSource(new SeededRandomSource(1));
        var events = await RunBattleAsync(playerMove, playerSpeed, enemySpeed, rng: rng);

        Assert.Equal(events.Of<TurnStarted>().Count(), rng.Draws.Count(d => d == "Next(2)"));
    }

    // pokered core.asm:392-412: equal Speeds go to a coin flip.
    [Theory]
    [InlineData(true, "Player")]
    [InlineData(false, "Enemy")]
    public async Task EqualSpeedsGoToTheTieRoll(bool lowRoll, string firstMover)
    {
        IRandomSource rng = lowRoll ? new LowestRollSource() : new HighestRollSource();
        var events = await RunBattleAsync("pound", playerSpeed: 100, enemySpeed: 100, rng: rng);

        Assert.Equal(firstMover, events.Of<MoveUsed>().First().AttackerName);
    }

    [Fact]
    public async Task ASlowerBideUserStartsOnlyAfterTheFasterFoeMoves()
    {
        var events = (
            await RunBattleAsync("bide", playerSpeed: 1, enemySpeed: 250)
        ).Events.ToList();

        int foeMoves = events.FindIndex(e => e is MoveUsed { AttackerName: "Enemy" });
        int bideStarts = events.FindIndex(e => e is MoveUsed { AttackerName: "Player" });

        Assert.InRange(foeMoves, 0, bideStarts - 1);
    }

    [Fact]
    public async Task QuickAttackMovesBeforeAFasterFoesNormalMove()
    {
        // Player is far slower but uses Quick Attack (+1 priority); the faster enemy uses a
        // normal-priority move. The player must still be announced first.
        var firstMover = await FirstMoverWhenPlayerUses("quick-attack");
        Assert.Equal("Player", firstMover);
    }

    [Fact]
    public async Task WithoutPriorityTheFasterFoeMovesFirst()
    {
        // Control: same speed disadvantage, but a normal-priority move (Pound). Now Speed decides and
        // the faster enemy is announced first — proving the test above isn't trivially always-player.
        var firstMover = await FirstMoverWhenPlayerUses("pound");
        Assert.Equal("Enemy", firstMover);
    }

    /// <summary>Who was announced (<see cref="MoveUsed"/>) first; the player is far slower by default.</summary>
    private async Task<string> FirstMoverWhenPlayerUses(
        string playerMove,
        int playerSpeed = 1,
        int enemySpeed = 250,
        string enemyMove = "pound"
    )
    {
        var emitter = await RunBattleAsync(playerMove, playerSpeed, enemySpeed, enemyMove);
        return emitter.Of<MoveUsed>().First().AttackerName;
    }

    /// <summary>One full battle; HP is padded so neither faints on turn 1.</summary>
    private async Task<RecordingEmitter> RunBattleAsync(
        string playerMove,
        int playerSpeed,
        int enemySpeed,
        string enemyMove = "pound",
        IRandomSource? rng = null
    )
    {
        var player = new Creature("Player") { Level = 50, Type1 = DamageType.Normal };
        player.CalculateStats();
        player.Attributes.HP = player.Attributes.MaxHP = 999;
        player.Attributes.Attack = 40;
        player.Attributes.Speed = playerSpeed;
        player.AddAttack(Move(playerMove));

        var enemy = new Creature("Enemy") { Level = 50, Type1 = DamageType.Normal };
        enemy.CalculateStats();
        enemy.Attributes.HP = enemy.Attributes.MaxHP = 999;
        enemy.Attributes.Attack = 40;
        enemy.Attributes.Speed = enemySpeed;
        enemy.AddAttack(Move(enemyMove));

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
                Rng = rng ?? new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();
        return emitter;
    }
}
