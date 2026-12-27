using creaturegame.DB;

namespace creaturegame.Creatures;

/// <summary>Where each of a creature's stats stands among a set of species; docs/GENERATION_SEAMS.md → Stat calculation.</summary>
public sealed record StatRanks(int Hp, int Attack, int Defense, int Special, int Speed)
{
    public const int Median = 50;

    public static StatRanks Of(Creature creature, IReadOnlyList<PokemonSpecies> species)
    {
        var calc = creature.StatCalculator;
        var stats = creature.Attributes;
        int HpOf(PokemonSpecies s) => calc.CalculateHP(s.BaseHP, calc.AverageDv, 0, creature.Level);
        int Other(int baseStat) =>
            calc.CalculateOtherStat(baseStat, calc.AverageDv, 0, creature.Level);

        return new StatRanks(
            Rank(stats.MaxHP, species.Select(HpOf)),
            Rank(stats.Attack, species.Select(s => Other(s.BaseAttack))),
            Rank(stats.Defense, species.Select(s => Other(s.BaseDefense))),
            Rank(stats.Special, species.Select(s => Other(s.BaseSpecial))),
            Rank(stats.Speed, species.Select(s => Other(s.BaseSpeed)))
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
