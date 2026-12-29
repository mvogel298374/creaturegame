using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Web.Battle;

namespace RunSimulator;

internal sealed record Resident(int SpeciesId, int Level, int Weight);

/// <summary>Percent chances of a place's middle stops; the rest are wild battles.</summary>
internal sealed record EventOdds(int Elite, int Treasure, int Shop, int Mystery);

internal sealed record Spot(
    string Name,
    IReadOnlyList<DamageType> Types,
    IReadOnlyList<Resident> Residents,
    EventOdds Odds,
    IReadOnlyList<int> Bosses,
    IReadOnlyList<Resident> Trainers
)
{
    public IEnumerable<int> Everyone =>
        Residents.Concat(Trainers).Select(r => r.SpeciesId).Concat(Bosses);
}

/// <summary>Leg 1's places (docs/ENCOUNTER_DESIGN.md §9; plan in docs/TODO.md §4.8).</summary>
internal static class LegOne
{
    private const int Caterpie = 10;
    private const int Metapod = 11;
    private const int Butterfree = 12;
    private const int Weedle = 13;
    private const int Kakuna = 14;
    private const int Beedrill = 15;
    private const int Pidgey = 16;
    private const int Rattata = 19;
    private const int Spearow = 21;
    private const int Pikachu = 25;
    private const int NidoranF = 29;
    private const int NidoranM = 32;

    public const int FirstBossLevel = 7;

    // pokered data/wild/probabilities.asm, out of 256.
    private static readonly int[] SlotWeights = [51, 51, 39, 25, 25, 25, 13, 13, 11, 3];

    // pokered data/wild/maps: Route1, Route22, Route2 and ViridianForest, Red then Blue.
    private static readonly IReadOnlyList<Resident> Route1 = Slots([
        (Pidgey, 3),
        (Rattata, 3),
        (Rattata, 3),
        (Rattata, 2),
        (Pidgey, 2),
        (Pidgey, 3),
        (Pidgey, 3),
        (Rattata, 4),
        (Pidgey, 4),
        (Pidgey, 5),
    ]);

    private static readonly IReadOnlyList<Resident> Route22 =
    [
        .. Slots(Route22For(NidoranM, NidoranF)),
        .. Slots(Route22For(NidoranF, NidoranM)),
    ];

    private static readonly IReadOnlyList<Resident> Route2 =
    [
        .. Slots(Route2For(Weedle)),
        .. Slots(Route2For(Caterpie)),
    ];

    private static readonly IReadOnlyList<Resident> Forest =
    [
        .. Slots(ForestFor(Weedle, Kakuna, Caterpie, Metapod)),
        .. Slots(ForestFor(Caterpie, Metapod, Weedle, Kakuna)),
    ];

    // pokered data/trainers/parties.asm, BugCatcherData: Viridian Forest.
    private static readonly IReadOnlyList<Resident> BugCatchers =
    [
        new(Weedle, 6, 1),
        new(Caterpie, 6, 1),
        new(Weedle, 7, 2),
        new(Kakuna, 7, 1),
        new(Weedle, 9, 1),
    ];

    private static readonly DamageType[] Route1Types = [DamageType.Normal, DamageType.Flying];
    private static readonly DamageType[] Route22Types =
    [
        DamageType.Normal,
        DamageType.Poison,
        DamageType.Flying,
    ];
    private static readonly DamageType[] Route2Types =
    [
        DamageType.Normal,
        DamageType.Flying,
        DamageType.Bug,
    ];
    private static readonly DamageType[] ForestTypes =
    [
        DamageType.Bug,
        DamageType.Poison,
        DamageType.Electric,
    ];

    private static readonly EventOdds MostlyWild = new(0, 5, 3, 2);

    public static readonly IReadOnlyList<Spot> Opening =
    [
        new("Route 1 - Tall Grass", Route1Types, Route1, MostlyWild, [Pidgey, Rattata], []),
        new("Route 1 - Ledges", Route1Types, Route1, new(0, 5, 3, 25), [Pidgey, Rattata], []),
    ];

    public static readonly IReadOnlyList<Spot> Middle =
    [
        new(
            "Route 22 - Behind the Tree",
            Route22Types,
            Route22,
            new(0, 25, 3, 2),
            [NidoranM, NidoranF],
            []
        ),
        new("Route 22 - By the Pond", Route22Types, Route22, MostlyWild, [Spearow], []),
        new("Route 2 - Brush", Route2Types, Route2, MostlyWild, [Weedle, Caterpie], []),
        new("Route 2 - City Edge", Route2Types, Route2, new(0, 5, 25, 2), [Pidgey], []),
    ];

    public static readonly IReadOnlyList<Spot> Closing =
    [
        new(
            "Viridian Forest - Undergrowth",
            ForestTypes,
            Forest,
            new(35, 5, 3, 2),
            [Butterfree, Beedrill],
            BugCatchers
        ),
        new(
            "Viridian Forest - Deep Woods",
            ForestTypes,
            Forest,
            new(20, 25, 3, 2),
            [Pikachu],
            BugCatchers
        ),
    ];

    public static IReadOnlyList<Spot> Spots { get; } = [.. Opening, .. Middle, .. Closing];

    private static (int, int)[] Route22For(int common, int rare) =>
        [
            (Rattata, 3),
            (common, 3),
            (Rattata, 4),
            (common, 4),
            (Rattata, 2),
            (common, 2),
            (Spearow, 3),
            (Spearow, 5),
            (rare, 3),
            (rare, 4),
        ];

    private static (int, int)[] Route2For(int bug) =>
        [
            (Rattata, 3),
            (Pidgey, 3),
            (Pidgey, 4),
            (Rattata, 4),
            (Pidgey, 5),
            (bug, 3),
            (Rattata, 2),
            (Rattata, 5),
            (bug, 4),
            (bug, 5),
        ];

    private static (int, int)[] ForestFor(int bug, int cocoon, int rareBug, int rareCocoon) =>
        [
            (bug, 4),
            (cocoon, 5),
            (bug, 3),
            (bug, 5),
            (cocoon, 4),
            (cocoon, 6),
            (rareCocoon, 4),
            (rareBug, 3),
            (Pikachu, 3),
            (Pikachu, 5),
        ];

    private static IReadOnlyList<Resident> Slots((int Species, int Level)[] slots) =>
        [.. slots.Select((s, i) => new Resident(s.Species, s.Level, SlotWeights[i]))];

    public static Resident Pick(IReadOnlyList<Resident> list, IRandomSource rng)
    {
        int roll = rng.Next(list.Sum(r => r.Weight));
        foreach (var resident in list)
            if ((roll -= resident.Weight) < 0)
                return resident;
        return list[^1];
    }

    public static IReadOnlyList<RunNodeKind> Plan(Spot spot, int stops, IRandomSource rng) =>
        [
            RunNodeKind.WildBattle,
            .. Enumerable.Range(0, Math.Max(0, stops - 2)).Select(_ => Stop(spot.Odds, rng)),
            RunNodeKind.BossBattle,
        ];

    private static RunNodeKind Stop(EventOdds odds, IRandomSource rng)
    {
        int roll = rng.Next(100);
        if ((roll -= odds.Elite) < 0)
            return RunNodeKind.EliteBattle;
        if ((roll -= odds.Treasure) < 0)
            return RunNodeKind.Treasure;
        if ((roll -= odds.Shop) < 0)
            return RunNodeKind.Shop;
        return roll < odds.Mystery ? RunNodeKind.Mystery : RunNodeKind.WildBattle;
    }
}

internal sealed class LegOneCourse(CourseSetup setup) : Course(setup)
{
    private const int MiddleOffer = 3;
    private static readonly string[] ForestItems = ["potion", "antidote"];
    private static readonly string[] ViridianStock = ["antidote", "paralyze-heal", "burn-heal"];

    private readonly HashSet<Spot> _visited = [];
    private Spot _spot = LegOne.Opening[0];
    private EncounterTier _tier;

    public override bool AtGym => _visited.Count == Setup.Options.PlacesPerLeg && _gym;
    private bool _gym;

    public override string Where =>
        AtGym ? "Brock"
        : _tier == EncounterTier.Boss ? $"{_spot.Name} boss"
        : _tier == EncounterTier.Elite ? $"{_spot.Name} elite"
        : $"{_spot.Name} wild";

    public override IReadOnlyList<RunNodeKind> Enter(int stops, IRandomSource rng)
    {
        if (_gym)
        {
            LegsBeaten++;
            throw new CourseFinishedException();
        }
        if (_visited.Count == Setup.Options.PlacesPerLeg)
        {
            _gym = true;
            RecordArrival();
            return [RunNodeKind.BossBattle];
        }
        _spot = Setup.Player.PickSpot(Offer(rng));
        _visited.Add(_spot);
        return LegOne.Plan(_spot, stops, rng);
    }

    private IReadOnlyList<Spot> Offer(IRandomSource rng)
    {
        if (_visited.Count == 0)
            return LegOne.Opening;
        if (_visited.Count == Setup.Options.PlacesPerLeg - 1)
            return LegOne.Closing;
        var left = LegOne.Opening.Concat(LegOne.Middle).Where(s => !_visited.Contains(s)).ToList();
        while (left.Count > MiddleOffer)
            left.RemoveAt(rng.Next(left.Count));
        return left;
    }

    public override Task<Creature> MeetAsync(
        Creature lead,
        int depth,
        BiomeDefinition? biome,
        EncounterTier tier
    )
    {
        _tier = tier;
        if (AtGym)
            return Task.FromResult(Setup.Foes.Leader(Road.Legs[0].Leader, Setup.Run, Setup.Rng));
        return Task.FromResult(Meet(_spot, BossLevel, tier));
    }

    internal Creature Meet(Spot spot, int bossLevel, EncounterTier tier)
    {
        var met = tier switch
        {
            EncounterTier.Boss => new Resident(
                spot.Bosses[Setup.Rng.Next(spot.Bosses.Count)],
                bossLevel,
                1
            ),
            EncounterTier.Elite => LegOne.Pick(spot.Trainers, Setup.Rng),
            _ => LegOne.Pick(spot.Residents, Setup.Rng),
        };
        return Setup.Foes.Foe(met.SpeciesId, met.Level, tier, Setup.Run, Setup.Rng);
    }

    private int BossLevel
    {
        get
        {
            int last = Setup.Options.PlacesPerLeg - 1;
            double t = last == 0 ? 1 : (_visited.Count - 1.0) / last;
            return (int)
                Math.Round(
                    LegOne.FirstBossLevel + (Setup.Options.TopBossLevel - LegOne.FirstBossLevel) * t
                );
        }
    }

    public override RunDirectorOptions Adjust(RunDirectorOptions options)
    {
        var reward = options.RewardSupplier!;
        var shop = options.ShopSupplier!;
        var stock = Named(ViridianStock);
        return options with
        {
            RewardSupplier = (ctx, rng) =>
                ctx.Source == RunNodeKind.Treasure && LegOne.Closing.Contains(_spot)
                    ? Items(ForestItems)
                : ctx.Source == RunNodeKind.Mystery && _spot == LegOne.Opening[1] ? Items("potion")
                : reward(ctx, rng),
            ShopSupplier = (ctx, rng) =>
                _spot == LegOne.Middle[3]
                    ? ShopCalculator.BuildStock(ctx.Depth, stock, rng)
                    : shop(ctx, rng),
        };
    }

    private List<Item> Named(IEnumerable<string> names) =>
        [.. names.Select(n => Setup.Run.AllItems.First(i => i.Name == n))];

    private RewardChoice Items(params string[] names) =>
        new([
            .. Named(names)
                .Select(i => new ItemRewardOption(i.Id, i.Name!, RewardCalculator.RarityOf(i))),
        ]);
}
