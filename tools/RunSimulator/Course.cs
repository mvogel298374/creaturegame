using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Web.Battle;

namespace RunSimulator;

internal sealed record CourseSetup(
    EncounterFactory Encounters,
    FoeBuilder Foes,
    RunSetup Run,
    Party Party,
    SimulatedPlayer Player,
    IRandomSource Rng,
    SimulationOptions Options
);

/// <summary>Which places a run visits and what it meets there.</summary>
internal abstract class Course(CourseSetup setup)
{
    protected CourseSetup Setup { get; } = setup;

    public List<Arrival> Arrivals { get; } = [];
    public int LegsBeaten { get; protected set; }
    public abstract bool AtGym { get; }
    public abstract string Where { get; }

    /// <summary>Moves on to the next place and lays out its stops.</summary>
    public abstract IReadOnlyList<RunNodeKind> Enter(int stops, IRandomSource rng);

    public abstract Task<Creature> MeetAsync(
        Creature lead,
        int depth,
        BiomeDefinition? biome,
        EncounterTier tier
    );

    public virtual RunDirectorOptions Adjust(RunDirectorOptions options) => options;

    protected void RecordArrival() =>
        Arrivals.Add(
            new(
                Setup.Party.Members.Max(m => m.Level),
                Setup.Party.Members.Average(m => m.Level),
                Setup.Party.Count
            )
        );
}

internal sealed class CourseFinishedException : Exception;

internal sealed class RoadCourse(CourseSetup setup) : Course(setup)
{
    private readonly bool _road = setup.Options.Rules == LevelRules.Road;
    private readonly int _places = setup.Options.PlacesPerLeg;
    private int _visit = -1;
    private EncounterTier _tier;

    private int VisitsPerLeg => _places + (_road ? 1 : 0);
    private int Leg => _visit / VisitsPerLeg;
    private int Place => _visit % VisitsPerLeg;

    public override bool AtGym => _road && Place == _places;

    public override string Where =>
        AtGym ? $"leg {Leg + 1} {Road.Legs[Leg].Leader.Name}"
        : _tier == EncounterTier.Boss ? $"leg {Leg + 1} place boss"
        : _tier == EncounterTier.Elite ? $"leg {Leg + 1} elite"
        : $"leg {Leg + 1} wild";

    public override IReadOnlyList<RunNodeKind> Enter(int stops, IRandomSource rng)
    {
        _visit++;
        bool newLeg = _visit > 0 && Place == 0;
        if (AtGym || (!_road && newLeg))
            RecordArrival();
        if (newLeg)
            LegsBeaten++;
        if (LegsBeaten == Road.Legs.Count)
            throw new CourseFinishedException();
        return AtGym ? [RunNodeKind.BossBattle] : RunDirector.DefaultNodePlan(stops, rng);
    }

    public override async Task<Creature> MeetAsync(
        Creature lead,
        int depth,
        BiomeDefinition? biome,
        EncounterTier tier
    )
    {
        _tier = tier;
        if (AtGym)
            return Setup.Foes.Leader(Road.Legs[Leg].Leader, Setup.Run, Setup.Rng);
        var archetype = EnemyArchetypes.For(tier, Setup.Rng);
        if (_road)
            archetype = new RoadArchetype(Leg, Place, _places, tier, archetype);
        return await Setup.Encounters.CreateEnemyAsync(
            lead,
            Setup.Run.AllMoves,
            Gen1Profile.Instance,
            Setup.Rng,
            biome,
            depth,
            archetype
        );
    }
}
