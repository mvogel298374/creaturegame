using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;

namespace RunSimulator;

/// <summary>Plays the game's own story legs, at a set length if one is given.</summary>
internal sealed class StoryCourse(CourseSetup setup, IReadOnlyList<StoryRoute> routes)
    : Course(setup)
{
    private BiomeDefinition? _stop;
    private EncounterTier _tier;

    private StoryRoute Route => routes[LegsBeaten];

    public static IReadOnlyList<StoryRoute> Roll(SimulationOptions options, IRandomSource rng)
    {
        var profile = Gen1Profile.Instance;
        var story = profile.Story;
        if (options.PlacesPerLeg is { } places)
            story = new([.. story.Legs.Select(l => l with { Lengths = [new(places, 1)] })]);
        return StoryRoute.RollAll(story, profile.Region, rng);
    }

    public override bool AtGym => _stop is not null && Route.IsGym(_stop);

    public override string Where =>
        AtGym ? Route.Leg.Gym.Leader.Name
        : _tier == EncounterTier.Boss ? $"{_stop?.Name} boss"
        : _tier == EncounterTier.Elite ? $"{_stop?.Name} elite"
        : $"{_stop?.Name} wild";

    public override IReadOnlyList<RunNodeKind> Enter(int stops, IRandomSource rng) =>
        RunDirector.DefaultNodePlan(stops, rng);

    public override Task<Creature> MeetAsync(
        Creature lead,
        int depth,
        BiomeDefinition? biome,
        EncounterTier tier
    )
    {
        (_stop, _tier) = (biome, tier);
        while (!Route.Includes(biome!))
            LegsBeaten++;
        if (AtGym)
            RecordArrival();
        return Setup.Encounters.CreateStoryFoeAsync(
            Route,
            biome!,
            tier,
            Setup.Run.AllMoves,
            Gen1Profile.Instance,
            Setup.Rng
        );
    }
}
