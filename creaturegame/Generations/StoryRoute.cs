using creaturegame.Combat;
using creaturegame.Creatures;

namespace creaturegame.Generations;

/// <summary>One run's roll of a leg: the places on offer at each step, then the gym.</summary>
public sealed class StoryRoute
{
    private const int MostOptions = 3;

    private readonly Dictionary<string, (StoryPlace Place, int Step)> _places;

    private StoryRoute(
        StoryLeg leg,
        Region region,
        IReadOnlyList<IReadOnlyList<StoryPlace>> steps,
        IRandomSource rng
    )
    {
        Leg = leg;
        Steps = steps;
        _places = steps
            .SelectMany((step, i) => step.Select(place => (Place: place, Step: i)))
            .ToDictionary(p => p.Place.Id);

        IReadOnlyList<IReadOnlyList<string>> ids =
        [
            .. steps.Select(step => step.Select(p => p.Id).ToList()),
            [leg.Gym.Id],
        ];
        var places = steps
            .Select(
                (step, i) =>
                    step.Select(p => new BiomeDefinition(p.Id, p.Name, region, p.Types, ids[i + 1]))
                        .ToList()
            )
            .ToList();
        var gym = new BiomeDefinition(leg.Gym.Id, leg.Gym.Name, region, leg.Gym.Types, []);
        Stops = [.. places.SelectMany(step => step), gym];
        Course = new RunCourse(
            leg.LandName,
            Stops,
            places[0],
            gym,
            leg.Gym.Leader.Name,
            leg.Gym.BadgeId,
            CourseLayoutGenerator.Generate(ids, rng)
        );
    }

    public StoryLeg Leg { get; }
    public IReadOnlyList<IReadOnlyList<StoryPlace>> Steps { get; }

    /// <summary>Every place on this run's map, the gym last.</summary>
    public IReadOnlyList<BiomeDefinition> Stops { get; }

    public RunCourse Course { get; }

    /// <summary>Every leg of the story, rolled in order.</summary>
    public static IReadOnlyList<StoryRoute> RollAll(
        StoryFlow story,
        Region region,
        IRandomSource rng
    ) => [.. story.Legs.Select(leg => Roll(leg, region, rng))];

    public static StoryRoute Roll(StoryLeg leg, Region region, IRandomSource rng)
    {
        int places = WeightedPick.From(leg.Lengths, l => l.Weight, rng).Places;
        return new StoryRoute(leg, region, RollSteps(leg, places, rng), rng);
    }

    public bool Includes(BiomeDefinition stop) => IsGym(stop) || _places.ContainsKey(stop.Id);

    public StoryPlace PlaceFor(BiomeDefinition stop) => _places[stop.Id].Place;

    public bool IsGym(BiomeDefinition stop) => stop.Id == Leg.Gym.Id;

    /// <summary>Climbs evenly from the leg's first boss level to its last.</summary>
    public int BossLevelAt(BiomeDefinition stop)
    {
        double progress = Steps.Count == 1 ? 1 : (double)_places[stop.Id].Step / (Steps.Count - 1);
        int climb = Leg.LastBossLevel - Leg.FirstBossLevel;
        return (int)Math.Round(Leg.FirstBossLevel + climb * progress);
    }

    private static IReadOnlyList<IReadOnlyList<StoryPlace>> RollSteps(
        StoryLeg leg,
        int places,
        IRandomSource rng
    )
    {
        int middleSteps = places - 2;
        if (middleSteps <= 0)
            return [leg.Opening, leg.Closing];

        var middle = leg.Middle.ToList();
        for (int i = middle.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (middle[i], middle[j]) = (middle[j], middle[i]);
        }
        int each = Math.Min(MostOptions, middle.Count / middleSteps);
        return
        [
            leg.Opening,
            .. Enumerable.Range(0, middleSteps).Select(s => middle.GetRange(s * each, each)),
            leg.Closing,
        ];
    }
}
