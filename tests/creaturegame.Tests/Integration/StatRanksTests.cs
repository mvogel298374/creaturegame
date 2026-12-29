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

    [Fact]
    public void PossibleDvs_AreZeroToFifteenOnceEachInGen1() =>
        Assert.Equal(Enumerable.Range(0, 16), Gen1StatCalculator.Instance.PossibleDvs);

    [Theory]
    [InlineData(5)]
    [InlineData(42)]
    [InlineData(100)]
    public void AmongSpecies_RanksByPlaceNotDistance_SoChanseysHpIsOnlyTheTopPlaceAtAnyLevel(
        int level
    )
    {
        var dex = Dex();
        var chansey = StatRanks.AmongSpecies(
            Untrained(dex.Single(s => s.Name == "chansey"), level),
            dex
        );
        var snorlax = StatRanks.AmongSpecies(
            Untrained(dex.Single(s => s.Name == "snorlax"), level),
            dex
        );

        Assert.Equal(100, chansey.Hp);
        Assert.InRange(chansey.Attack, 0, 2);
        Assert.InRange(snorlax.Hp, 98, 99);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(42)]
    [InlineData(100)]
    public void AmongSpecies_RanksEveryMedianStatExactlyInTheMiddle(int level)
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
            StatRanks.AmongSpecies(Untrained(median, level), dex)
        );
    }

    [Fact]
    public void BothRanks_LeaveTheCreaturesTrainingOut()
    {
        var dex = Dex();
        var c = Untrained(dex.Single(s => s.Name == "venusaur"), 42);
        var (all, own, attack) = (
            StatRanks.AmongSpecies(c, dex),
            StatRanks.WithinSpecies(c),
            c.Attributes.Attack
        );
        (c.ExpHP, c.ExpAttack, c.ExpDefense, c.ExpSpecial, c.ExpSpeed) = (
            65535,
            65535,
            65535,
            65535,
            65535
        );
        c.CalculateStats();

        Assert.True(c.Attributes.Attack > attack);
        Assert.Equal(all, StatRanks.AmongSpecies(c, dex));
        Assert.Equal(own, StatRanks.WithinSpecies(c));
    }

    [Fact]
    public void WithinSpecies_PlacesALowLevelPidgeyByItsDv()
    {
        var c = Untrained(Dex().Single(s => s.Name == "pidgey"), 9);
        c.DvAttack = 0;
        Assert.InRange(StatRanks.WithinSpecies(c).Attack, 0, 49);
        c.DvAttack = 15;
        Assert.InRange(StatRanks.WithinSpecies(c).Attack, 51, 100);
    }

    [Fact]
    public void AStrongSpeciesWithPoorDvs_IsAboveTheMiddleAmongAllAndBelowItWithinItsOwn()
    {
        var dex = Dex();
        var c = Untrained(dex.Single(s => s.Name == "mewtwo"), 50);
        (c.DvHP, c.DvAttack, c.DvDefense, c.DvSpecial, c.DvSpeed) = (0, 0, 0, 0, 0);

        var (all, own) = (StatRanks.AmongSpecies(c, dex), StatRanks.WithinSpecies(c));

        Assert.All(
            new[] { all.Hp, all.Attack, all.Defense, all.Special, all.Speed },
            r => Assert.InRange(r, 51, 100)
        );
        Assert.All(
            new[] { own.Hp, own.Attack, own.Defense, own.Special, own.Speed },
            r => Assert.InRange(r, 0, 49)
        );
    }

    [Fact]
    public void BothRanks_KeepATransformedCreaturesOwnSpeed()
    {
        var dex = Dex();
        var c = Untrained(dex.Single(s => s.Name == "ditto"), 50);
        c.DvSpeed = 15;
        var before = (StatRanks.AmongSpecies(c, dex), StatRanks.WithinSpecies(c));
        c.SnapshotIdentityForMutation();
        c.BaseSpeed = 140;

        Assert.Equal(before, (StatRanks.AmongSpecies(c, dex), StatRanks.WithinSpecies(c)));
    }

    [Fact]
    public void BothRanks_TakeTheirDvsFromTheGenerationsCalculator()
    {
        var ditto = Dex().Single(s => s.Name == "ditto");
        var c = Untrained(ditto, 50);
        c.DvAttack = 15;
        c.StatCalculator = new WideDvCalculator();

        Assert.InRange(StatRanks.WithinSpecies(c).Attack, 0, 49);
        Assert.InRange(StatRanks.AmongSpecies(c, [ditto]).Attack, 0, 49);
    }

    /// <summary>Gen 1's formulas over individual values of 0–31.</summary>
    private sealed class WideDvCalculator : IStatCalculator
    {
        public int CalculateHP(int baseStat, int dv, int statExp, int level) =>
            Gen1StatCalculator.Instance.CalculateHP(baseStat, dv, statExp, level);

        public int CalculateOtherStat(int baseStat, int dv, int statExp, int level) =>
            Gen1StatCalculator.Instance.CalculateOtherStat(baseStat, dv, statExp, level);

        public int AverageDv => 16;

        public IReadOnlyList<int> PossibleDvs { get; } = [.. Enumerable.Range(0, 32)];

        public void RandomiseDvs(Creature creature, DvQuality quality) =>
            throw new NotSupportedException();

        public void AwardStatExp(Creature victor, Creature defeated, int yieldDivisor) =>
            throw new NotSupportedException();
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
