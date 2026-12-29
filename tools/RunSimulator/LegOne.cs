using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;

namespace RunSimulator;

internal sealed record Resident(int SpeciesId, int Level, int Weight);

internal sealed record Spot(
    string Name,
    IReadOnlyList<DamageType> Types,
    IReadOnlyList<Resident> Residents,
    IReadOnlyList<int> Bosses
)
{
    public IEnumerable<int> Everyone => Residents.Select(r => r.SpeciesId).Concat(Bosses);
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

    public static readonly IReadOnlyList<Spot> Opening =
    [
        new("Route 1 - Tall Grass", Route1Types, Route1, [Pidgey, Rattata]),
        new("Route 1 - Ledges", Route1Types, Route1, [Pidgey, Rattata]),
    ];

    public static readonly IReadOnlyList<Spot> Middle =
    [
        new("Route 22 - Behind the Tree", Route22Types, Route22, [NidoranM, NidoranF]),
        new("Route 22 - By the Pond", Route22Types, Route22, [Spearow]),
        new("Route 2 - Brush", Route2Types, Route2, [Weedle, Caterpie]),
        new("Route 2 - City Edge", Route2Types, Route2, [Pidgey]),
    ];

    public static readonly IReadOnlyList<Spot> Closing =
    [
        new("Viridian Forest - Undergrowth", ForestTypes, Forest, [Butterfree, Beedrill]),
        new("Viridian Forest - Deep Woods", ForestTypes, Forest, [Pikachu]),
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

    /// <summary>The places on offer at each step. One middle step offers three of the four spots, two offer two each.</summary>
    public static IReadOnlyList<IReadOnlyList<Spot>> Steps(int places, IRandomSource rng)
    {
        var middle = Middle.ToList();
        for (int i = middle.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (middle[i], middle[j]) = (middle[j], middle[i]);
        }
        return places switch
        {
            2 => [Opening, Closing],
            3 => [Opening, middle[..3], Closing],
            4 => [Opening, middle[..2], middle[2..], Closing],
            _ => throw new ArgumentOutOfRangeException(nameof(places), places, "Leg 1 has 2 to 4."),
        };
    }
}

internal sealed class LegOneCourse(CourseSetup setup) : Course(setup)
{
    private const int MostTrainerLevels = 3;

    private readonly IReadOnlyList<IReadOnlyList<Spot>> _steps = LegOne.Steps(
        setup.Options.PlacesPerLeg,
        setup.Rng
    );
    private int _visited;
    private Spot _spot = LegOne.Opening[0];
    private EncounterTier _tier;

    private bool _gym;

    public override bool AtGym => _gym;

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
        if (_visited == _steps.Count)
        {
            _gym = true;
            RecordArrival();
            return [RunNodeKind.BossBattle];
        }
        _spot = Setup.Player.PickSpot(_steps[_visited++]);
        return RunDirector.DefaultNodePlan(stops, rng);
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
        var met =
            tier == EncounterTier.Boss
                ? new Resident(spot.Bosses[Setup.Rng.Next(spot.Bosses.Count)], bossLevel, 1)
                : LegOne.Pick(spot.Residents, Setup.Rng);
        if (tier == EncounterTier.Elite)
            met = met with { Level = met.Level + Setup.Rng.Next(1, MostTrainerLevels + 1) };
        return Setup.Foes.Foe(met.SpeciesId, met.Level, tier, Setup.Run, Setup.Rng);
    }

    private int BossLevel
    {
        get
        {
            double t = (_visited - 1.0) / (_steps.Count - 1);
            return (int)
                Math.Round(
                    LegOne.FirstBossLevel + (Setup.Options.TopBossLevel - LegOne.FirstBossLevel) * t
                );
        }
    }
}
