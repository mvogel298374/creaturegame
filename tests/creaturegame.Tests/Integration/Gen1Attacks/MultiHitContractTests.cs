using creaturegame.Combat;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Multi-hit moves (Double Slap, Comet Punch, …) strike 2–5 times, report the count, and stop on
/// faint. Also pins the Gen 1 distribution itself (2–3 hits dominate 4–5).
/// </summary>
[Collection(MovesCollection.Name)]
public class MultiHitContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Theory]
    [InlineData("double-slap")]
    [InlineData("comet-punch")]
    [InlineData("fury-attack")]
    [InlineData("pin-missile")]
    [InlineData("spike-cannon")]
    [InlineData("barrage")]
    [InlineData("fury-swipes")]
    public async Task MultiHitStrikesTwoToFiveTimes(string moveName)
    {
        for (int seed = 0; seed < 25; seed++)
        {
            var result = await new MoveScenario()
                .Defender(TestCreatures.Make("D", hp: 9999, defense: 250))
                .Rng(new SeededRandomSource(seed))
                .Use(Move(moveName));

            int hits = result.Hits.Count;
            Assert.InRange(hits, 2, 5);
            var summary = result.First<MultiHitCompleted>();
            Assert.NotNull(summary);
            Assert.Equal(hits, summary!.Hits);
        }
    }

    [Theory]
    [InlineData("double-slap")]
    [InlineData("comet-punch")]
    [InlineData("fury-attack")]
    [InlineData("pin-missile")]
    [InlineData("spike-cannon")]
    [InlineData("barrage")]
    public async Task MultiHitWithFixedCountStrikesExactlyThatMany(string moveName)
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", hp: 9999, defense: 250))
            .Rules(new FixedMultiHitRules(3))
            .Use(Move(moveName));

        Assert.Equal(3, result.Hits.Count);
        Assert.Equal(3, result.First<MultiHitCompleted>()!.Hits);
        Assert.Equal(
            result.TotalDamage,
            result.Defender.Attributes.MaxHP - result.Defender.Attributes.HP
        );
    }

    // Fixed-count movers (Double Kick) always strike exactly their move-data count — no RNG, no
    // rules double needed. This proves the MultiHitCount column drives the loop independently of
    // the variable 2–5 distribution.
    [Theory]
    [InlineData("double-kick", 2)]
    [InlineData("twineedle", 2)] // strikes twice; also carries a 20% poison secondary (see SecondaryStatusContractTests)
    [InlineData("bonemerang", 2)] // strikes twice (closes the standing fixed-2 multi-hit deferral)
    public async Task FixedCountMoveStrikesExactlyItsMoveDataCount(
        string moveName,
        int expectedHits
    )
    {
        var move = Move(moveName);
        Assert.Equal(expectedHits, move.MultiHitCount); // the count is move data, not a roll

        for (int seed = 0; seed < 10; seed++)
        {
            var result = await new MoveScenario()
                .Defender(TestCreatures.Make("D", hp: 9999, defense: 250))
                .Rng(new SeededRandomSource(seed))
                .Use(move);

            Assert.Equal(expectedHits, result.Hits.Count);
            Assert.Equal(expectedHits, result.First<MultiHitCompleted>()!.Hits);
        }
    }

    // pokered core.asm:3238-3242, :5638-5642 return on a faint, before the hit count prints.
    [Theory]
    [InlineData(BattleSide.Player, 1, 1)]
    [InlineData(BattleSide.Opponent, 1, 1)]
    [InlineData(BattleSide.Player, 2, 2)]
    public async Task AGen1MultiHitKoPrintsNoHitCount(BattleSide side, int strikesToFaint, int hits)
    {
        int strike = (await DoubleKick(side, hp: 9999, NoVarianceNoCritHitRules.Instance))
            .Hits[0]
            .Damage;

        var result = await DoubleKick(
            side,
            hp: strike * strikesToFaint,
            NoVarianceNoCritHitRules.Instance
        );

        Assert.False(result.Defender.IsAlive());
        Assert.Equal(hits, result.Hits.Count);
        Assert.False(result.Has<MultiHitCompleted>());
    }

    [Fact]
    public async Task AnAltProfilesMultiHitKoPrintsTheHitCount()
    {
        var result = await DoubleKick(
            BattleSide.Player,
            hp: 1,
            TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0))
        );

        Assert.False(result.Defender.IsAlive());
        Assert.Equal(1, result.First<MultiHitCompleted>()!.Hits);
    }

    [Theory]
    [InlineData(BattleSide.Player, false, MultiHitLine.HitTheEnemy)]
    [InlineData(BattleSide.Opponent, false, MultiHitLine.Hit)]
    [InlineData(BattleSide.Player, true, MultiHitLine.Hit)]
    [InlineData(BattleSide.Opponent, true, MultiHitLine.HitTheEnemy)]
    public async Task EachSidesHitCountHasItsOwnLine(BattleSide side, bool alt, MultiHitLine line)
    {
        var result = await DoubleKick(
            side,
            hp: 9999,
            alt
                ? TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0))
                : NoVarianceNoCritHitRules.Instance
        );

        Assert.Equal(new MultiHitCompleted(2, line), result.First<MultiHitCompleted>());
    }

    private Task<MoveResult> DoubleKick(BattleSide side, int hp, IBattleRules rules) =>
        new MoveScenario()
            .Side(side)
            .Rules(rules)
            .Defender(TestCreatures.Make("D", hp: hp))
            .Use(Move("double-kick"));

    [Fact]
    public void RollMultiHitCountStaysInTwoToFiveAndFavoursLowCounts()
    {
        var counts = new Dictionary<int, int>
        {
            [2] = 0,
            [3] = 0,
            [4] = 0,
            [5] = 0,
        };
        for (int seed = 0; seed < 2000; seed++)
        {
            int n = new Gen1BattleRules(new SeededRandomSource(seed)).RollMultiHitCount();
            Assert.InRange(n, 2, 5);
            counts[n]++;
        }
        Assert.True(counts[2] + counts[3] > counts[4] + counts[5], "2–3 hits should dominate 4–5");
    }
}
