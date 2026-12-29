using creaturegame.DB;

namespace creaturegame.Creatures;

/// <summary>Where each of a creature's stats stands in a comparison, training left out; docs/GENERATION_SEAMS.md → Stat ranks.</summary>
public sealed record StatRanks(int Hp, int Attack, int Defense, int Special, int Speed)
{
    public const int Median = 50;

    /// <summary>Against every one of <paramref name="species"/> at the creature's level, with average individual values.</summary>
    public static StatRanks AmongSpecies(Creature creature, IReadOnlyList<PokemonSpecies> species)
    {
        int dv = creature.StatCalculator.AverageDv;
        return Against(creature, (_, baseOf) => species.Select(s => (baseOf(s), dv)));
    }

    /// <summary>Against the creature's own species at its level, once for each possible individual value.</summary>
    public static StatRanks WithinSpecies(Creature creature) =>
        Against(
            creature,
            (ownBase, _) => creature.StatCalculator.PossibleDvs.Select(dv => (ownBase, dv))
        );

    private static StatRanks Against(
        Creature c,
        Func<int, Func<PokemonSpecies, int>, IEnumerable<(int Base, int Dv)>> othersFor
    )
    {
        var calc = c.StatCalculator;
        int Hp(int baseStat, int dv) => calc.CalculateHP(baseStat, dv, 0, c.Level);
        int Other(int baseStat, int dv) => calc.CalculateOtherStat(baseStat, dv, 0, c.Level);
        int RankOf(
            Func<int, int, int> stat,
            int ownBase,
            int ownDv,
            Func<PokemonSpecies, int> baseOf
        ) => Rank(stat(ownBase, ownDv), othersFor(ownBase, baseOf).Select(o => stat(o.Base, o.Dv)));

        // Transform overwrites the live base Speed.
        int ownBaseSpeed = c.Battle.OriginalIdentity?.BaseSpeed ?? c.BaseSpeed;
        return new StatRanks(
            RankOf(Hp, c.BaseHP, c.DvHP, s => s.BaseHP),
            RankOf(Other, c.BaseAttack, c.DvAttack, s => s.BaseAttack),
            RankOf(Other, c.BaseDefense, c.DvDefense, s => s.BaseDefense),
            RankOf(Other, c.BaseSpecial, c.DvSpecial, s => s.BaseSpecial),
            RankOf(Other, ownBaseSpeed, c.DvSpeed, s => s.BaseSpeed)
        );
    }

    /// <summary>0–100 with the median of <paramref name="others"/> pinned at 50; GENERATION_SEAMS.md → Stat ranks.</summary>
    internal static int Rank(int value, IEnumerable<int> others)
    {
        var sorted = others.Order().ToList();
        if (sorted.Count == 0)
            return Median;
        int twiceMedian = sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2];
        if (2 * value == twiceMedian)
            return Median;
        return 2 * value > twiceMedian
            ? Math.Max(
                Median + 1,
                Median + PlaceIn(value, sorted.Where(o => 2 * o > twiceMedian), Median)
            )
            : Math.Min(Median - 1, PlaceIn(value, sorted.Where(o => 2 * o < twiceMedian), 0));
    }

    private static int PlaceIn(int value, IEnumerable<int> others, int whenEmpty)
    {
        var side = others.ToList();
        if (side.Count == 0)
            return whenEmpty;
        double beaten = side.Count(o => o < value) + side.Count(o => o == value) / 2.0;
        return (int)Math.Round(Median * beaten / side.Count, MidpointRounding.AwayFromZero);
    }
}
