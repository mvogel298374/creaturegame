using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;

namespace RunSimulator;

/// <summary>Plays the game's own leg 1, at a set length and top boss level.</summary>
internal sealed class LegOneCourse(CourseSetup setup, StoryRoute route) : Course(setup)
{
    private BiomeDefinition? _stop;
    private EncounterTier _tier;

    public static StoryRoute Roll(SimulationOptions options, IRandomSource rng)
    {
        var profile = Gen1Profile.Instance;
        var leg = profile.Story.Legs[0] with
        {
            Lengths = [new LegLength(options.PlacesPerLeg, 1)],
            LastBossLevel = options.TopBossLevel,
        };
        return StoryRoute.Roll(leg, profile.Region, rng);
    }

    public override bool AtGym => _stop is not null && route.IsGym(_stop);

    public override string Where =>
        AtGym ? route.Leg.Gym.Leader.Name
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
        if (AtGym)
            RecordArrival();
        return Setup.Encounters.CreateStoryFoeAsync(
            route,
            biome!,
            tier,
            Setup.Run.AllMoves,
            Gen1Profile.Instance,
            Setup.Rng
        );
    }
}
