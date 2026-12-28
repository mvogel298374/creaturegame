using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Web.Battle;
using Microsoft.EntityFrameworkCore;

namespace RunSimulator;

internal enum LevelRules
{
    Road,
    Today,
}

internal sealed record SimulationOptions(
    LevelRules Rules,
    int PlacesPerLeg = 3,
    int StopsPerPlace = 5,
    double XpFactor = 1.0
);

internal enum RunEnd
{
    Finished,
    Lost,
    Stuck,
}

/// <summary>The party as it stood when a leg's places were done, before its gym.</summary>
internal sealed record LegArrival(int LeadLevel, double PartyLevel, int PartySize);

internal sealed record RunResult(
    IReadOnlyList<LegArrival> Arrivals,
    int LegsBeaten,
    RunEnd End,
    string EndedAt,
    int Stops
);

/// <summary>Plays one seeded run on the real director, factory and engine.</summary>
internal sealed class RunPlayer(
    EncounterFactory encounters,
    IReadOnlyList<PokemonLearnset> learnsets
)
{
    private const int TrainerAttackDv = 9;
    private const int TrainerOtherDv = 8;

    public static async Task<RunPlayer> CreateAsync()
    {
        await using var ctx = new PokemonDbContext();
        var leaderIds = Road.Legs.Select(l => l.Leader.SpeciesId).ToList();
        int generation = (int)Gen1Profile.Instance.Generation;
        var rows = await ctx
            .Learnsets.AsNoTracking()
            .Where(l =>
                leaderIds.Contains(l.SpeciesId)
                && l.Generation == generation
                && l.Method == LearnMethod.LevelUp
            )
            .ToListAsync();
        return new RunPlayer(
            new EncounterFactory(
                new Contexts<PokemonDbContext>(() => new()),
                new Contexts<MovesDbContext>(() => new()),
                new Contexts<ItemsDbContext>(() => new())
            ),
            rows
        );
    }

    internal async Task<RunSetup> SetupAsync(int starterId, IRandomSource rng) =>
        await encounters.CreatePlayerSetupAsync(
            starterId,
            Gen1Profile.Instance.Starters.Level,
            Gen1Profile.Instance,
            rng
        ) ?? throw new InvalidOperationException($"No species {starterId}.");

    public async Task<RunResult> PlayAsync(int starterId, int seed, SimulationOptions options)
    {
        var profile = Gen1Profile.Instance;
        var rng = new SeededRandomSource(seed);
        var setup = await SetupAsync(starterId, rng);
        var session = new PendingSession(
            setup.Player,
            setup.AllMoves,
            setup.Bag,
            setup.Wallet,
            setup.AllItems,
            rng,
            setup.PlayableBiomes,
            Difficulty.Normal,
            profile.Generation,
            GameMode.Story,
            default,
            setup.MachineMovesBySpecies,
            setup.Evolutions,
            new OverviewContext(RunTrainer.For(profile, seed), setup.AllSpecies)
        );

        var party = new Party(setup.Player);
        var stops = new StopCounter();
        var walk = new Walk(party, options);
        var baseOptions = GameSessionManager.BuildRunOptions(
            session,
            profile,
            encounters,
            party,
            stops
        );
        var normal = GameSessionManager.RunRulesFor(Difficulty.Normal);
        var bossCatch = baseOptions.BossCatchSupplier!;
        var director = new RunDirector(
            setup.Player,
            async (lead, depth, biome, tier) =>
            {
                walk.Tier = tier;
                if (walk.AtGym)
                    return BuildLeader(Road.Legs[walk.Leg].Leader, setup, rng);
                var archetype = EnemyArchetypes.For(tier, rng);
                if (options.Rules == LevelRules.Road)
                    archetype = new RoadArchetype(
                        walk.Leg,
                        walk.Place,
                        options.PlacesPerLeg,
                        tier,
                        archetype
                    );
                return await encounters.CreateEnemyAsync(
                    lead,
                    setup.AllMoves,
                    profile,
                    rng,
                    biome,
                    depth,
                    archetype
                );
            },
            profile.TypeChart,
            new SimulatedPlayer(
                setup.AllItems,
                setup.Bag,
                party,
                new SeededRandomSource(unchecked(seed * 31 + 7)),
                profile.TypeChart
            ),
            new AiBattleInput(profile.BuildAi(rng)),
            setup.AllMoves,
            baseOptions with
            {
                MinEventsPerBiome = options.StopsPerPlace,
                MaxEventsPerBiome = options.StopsPerPlace,
                NodePlanFactory = (length, planRng) =>
                    walk.Enter()
                        ? [RunNodeKind.BossBattle]
                        : RunDirector.DefaultNodePlan(length, planRng),
                BossCatchSupplier = (ctx, r) =>
                    walk.AtGym ? Task.FromResult<Creature?>(null) : bossCatch(ctx, r),
                RunRules = new RunRules
                {
                    XpMultiplierEarly = normal.XpMultiplierEarly * options.XpFactor,
                    XpMultiplierLate = normal.XpMultiplierLate * options.XpFactor,
                    BenchXpShare = normal.BenchXpShare,
                    CatchPaysXp = normal.CatchPaysXp,
                },
            }
        );

        var end = RunEnd.Lost;
        string stuck = "";
        try
        {
            await director.RunAsync();
        }
        catch (RoadFinishedException)
        {
            end = RunEnd.Finished;
        }
        catch (StuckBattleException e)
        {
            end = RunEnd.Stuck;
            stuck = $"seed {seed}, {walk.Where}: {e.Message}";
        }
        return new RunResult(
            walk.Arrivals,
            walk.LegsBeaten,
            end,
            end switch
            {
                RunEnd.Finished => "",
                RunEnd.Stuck => stuck,
                _ => walk.Where,
            },
            stops.Stops
        );
    }

    /// <summary>The Leader's strongest Pokémon: last four level-up moves, the signature move in slot three.</summary>
    internal Creature BuildLeader(Leader leader, RunSetup setup, IRandomSource rng)
    {
        var species = setup.AllSpecies.First(s => s.Id == leader.SpeciesId);
        var creature = new Creature(species.Name.ToUpperInvariant())
        {
            Level = leader.Level,
            DvHP = TrainerOtherDv,
            DvAttack = TrainerAttackDv,
            DvDefense = TrainerOtherDv,
            DvSpecial = TrainerOtherDv,
            DvSpeed = TrainerOtherDv,
            StatCalculator = Gen1Profile.Instance.BuildStatCalculator(rng),
        };
        creature.InitializeFromSpecies(species);
        creature.Experience = creature.CalculateExperienceForLevel(leader.Level);

        var moves = LearnsetMoveSelector
            .SelectWithFallback(
                MoveSelectionStrategy.CanonicalLatest,
                learnsets.Where(l => l.SpeciesId == species.Id).ToList(),
                setup.AllMoves,
                leader.Level,
                species.Type1,
                species.Type2,
                machineFloor: null,
                rng
            )
            .ToList();
        var signature = setup.AllMoves.First(m => m.Id == leader.SignatureMoveId);
        if (moves.Count > 2)
            moves[2] = signature;
        else
            moves.Add(signature);
        foreach (var move in moves)
            creature.AddAttack(move);
        return creature;
    }

    private sealed class Walk(Party party, SimulationOptions options)
    {
        private readonly int _visitsPerLeg =
            options.PlacesPerLeg + (options.Rules == LevelRules.Road ? 1 : 0);
        private int _visit = -1;

        public List<LegArrival> Arrivals { get; } = [];
        public EncounterTier Tier { get; set; }
        public int LegsBeaten { get; private set; }
        public int Leg => _visit / _visitsPerLeg;
        public int Place => _visit % _visitsPerLeg;
        public bool AtGym => options.Rules == LevelRules.Road && Place == options.PlacesPerLeg;

        public string Where =>
            AtGym ? $"leg {Leg + 1} {Road.Legs[Leg].Leader.Name}"
            : Tier == EncounterTier.Boss ? $"leg {Leg + 1} place boss"
            : Tier == EncounterTier.Elite ? $"leg {Leg + 1} elite"
            : $"leg {Leg + 1} wild";

        public bool Enter()
        {
            _visit++;
            bool newLeg = _visit > 0 && Place == 0;
            if (AtGym || (options.Rules == LevelRules.Today && newLeg))
                Arrivals.Add(
                    new(
                        party.Members.Max(m => m.Level),
                        party.Members.Average(m => m.Level),
                        party.Count
                    )
                );
            if (newLeg)
                LegsBeaten++;
            if (LegsBeaten == Road.Legs.Count)
                throw new RoadFinishedException();
            return AtGym;
        }
    }

    private sealed class StopCounter : IBattleEventEmitter
    {
        public int Stops { get; private set; }

        public void Emit(BattleEvent evt)
        {
            if (evt is RunNodeEntered)
                Stops++;
        }
    }

    private sealed class RoadFinishedException : Exception;

    private sealed class Contexts<T>(Func<T> create) : IDbContextFactory<T>
        where T : DbContext
    {
        public T CreateDbContext() => create();
    }
}
