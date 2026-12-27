using creaturegame.Creatures;
using creaturegame.DB;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration;

public class StatRanksTests
{
    private static List<PokemonSpecies> Dex()
    {
        using var ctx = new PokemonDbContext();
        return ctx.Species.AsNoTracking().ToList();
    }

    private static Creature Untrained(PokemonSpecies s, int level)
    {
        int dv = Gen1StatCalculator.Instance.AverageDv;
        var c = new Creature(s.Name)
        {
            BaseHP = s.BaseHP,
            BaseAttack = s.BaseAttack,
            BaseDefense = s.BaseDefense,
            BaseSpecial = s.BaseSpecial,
            BaseSpeed = s.BaseSpeed,
            Level = level,
        };
        (c.DvHP, c.DvAttack, c.DvDefense, c.DvSpecial, c.DvSpeed) = (dv, dv, dv, dv, dv);
        c.CalculateStats();
        return c;
    }

    [Fact]
    public void AverageDv_IsEightInGen1() => Assert.Equal(8, Gen1StatCalculator.Instance.AverageDv);

    [Theory]
    [InlineData(5)]
    [InlineData(42)]
    [InlineData(100)]
    public void Of_RanksByPlaceNotDistance_SoChanseysHpIsOnlyTheTopPlaceAtAnyLevel(int level)
    {
        var dex = Dex();
        var chansey = StatRanks.Of(Untrained(dex.Single(s => s.Name == "chansey"), level), dex);
        var snorlax = StatRanks.Of(Untrained(dex.Single(s => s.Name == "snorlax"), level), dex);

        Assert.Equal(100, chansey.Hp);
        Assert.InRange(chansey.Attack, 0, 2);
        Assert.InRange(snorlax.Hp, 98, 99);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(42)]
    [InlineData(100)]
    public void Of_RanksEveryMedianStatExactlyInTheMiddle(int level)
    {
        var dex = Dex();
        int MedianOf(Func<PokemonSpecies, int> stat) =>
            dex.Select(stat).Order().ElementAt(dex.Count / 2);
        var median = new PokemonSpecies
        {
            Name = "median",
            BaseHP = MedianOf(s => s.BaseHP),
            BaseAttack = MedianOf(s => s.BaseAttack),
            BaseDefense = MedianOf(s => s.BaseDefense),
            BaseSpecial = MedianOf(s => s.BaseSpecial),
            BaseSpeed = MedianOf(s => s.BaseSpeed),
        };

        Assert.Equal(
            new StatRanks(50, 50, 50, 50, 50),
            StatRanks.Of(Untrained(median, level), dex)
        );
    }

    [Fact]
    public void Of_CountsTheCreaturesOwnTraining_WhichTheComparisonLeavesOut()
    {
        var dex = Dex();
        var c = Untrained(dex.Single(s => s.Name == "venusaur"), 42);
        int untrained = StatRanks.Of(c, dex).Attack;
        c.ExpAttack = 65535;
        c.CalculateStats();

        Assert.True(StatRanks.Of(c, dex).Attack > untrained);
    }

    [Theory]
    [InlineData(10, 50)]
    [InlineData(5, 25)] // tied with the only one below the median
    [InlineData(1, 0)]
    [InlineData(20, 75)]
    [InlineData(30, 100)]
    public void Rank_PlacesEachSideOfTheMedianOnItsOwnHalf(int value, int expected) =>
        Assert.Equal(expected, StatRanks.Rank(value, [5, 10, 20]));

    [Fact]
    public void Rank_KeepsTiesWithTheMedianOutOfBothHalves() =>
        Assert.Equal(50, StatRanks.Rank(10, [5, 10, 10, 10, 10, 20, 30]));

    [Fact]
    public void Rank_NeverDrawsAStatJustAboveTheMedianAsTheMedian() =>
        Assert.Equal(51, StatRanks.Rank(11, [5, 10, 20]));

    [Fact]
    public void Rank_NeverDrawsAStatJustBelowTheMedianAsTheMedian() =>
        Assert.Equal(49, StatRanks.Rank(9, [5, 10, 20]));

    [Fact]
    public void Rank_IsTheMiddleWithNothingToCompareAgainst() =>
        Assert.Equal(StatRanks.Median, StatRanks.Rank(10, []));
}
