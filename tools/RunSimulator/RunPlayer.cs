using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Items;
using creaturegame.Web.Battle;
using Microsoft.EntityFrameworkCore;

namespace RunSimulator;

internal enum LevelRules
{
    Road,
    Today,
    Legs,
}

internal sealed record SimulationOptions(
    LevelRules Rules,
    int? PlacesPerLeg = null,
    int StopsPerPlace = 5,
    double XpFactor = 1.0,
    LeaderItems LeaderItems = LeaderItems.All
)
{
    public const int DefaultPlacesPerLeg = 3;
}

/// <summary>Which of their items the Leaders keep.</summary>
internal enum LeaderItems
{
    All,
    Potion,
    None,
}

internal enum RunEnd
{
    Finished,
    Lost,
    Stuck,
}

/// <summary>The party as it stood when a leg's places were done, before its gym.</summary>
internal sealed record Arrival(int LeadLevel, double PartyLevel, int PartySize);

internal sealed record RunResult(
    IReadOnlyList<Arrival> Arrivals,
    int LegsBeaten,
    RunEnd End,
    string EndedAt,
    int Stops,
    IReadOnlyList<(string Leader, string Item)> LeaderItemsUsed
);

/// <summary>Plays one seeded run on the real director, factory and engine.</summary>
internal sealed class RunPlayer(EncounterFactory encounters, FoeBuilder foes)
{
    public static async Task<RunPlayer> CreateAsync() =>
        new(
            new EncounterFactory(
                new Contexts<PokemonDbContext>(() => new()),
                new Contexts<MovesDbContext>(() => new()),
                new Contexts<ItemsDbContext>(() => new())
            ),
            await FoeBuilder.CreateAsync()
        );

    internal FoeBuilder Foes => foes;

    internal EncounterFactory Encounters => encounters;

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
        var routes = options.Rules == LevelRules.Legs ? StoryCourse.Roll(options, rng) : [];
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
            new OverviewContext(RunTrainer.For(profile, seed), setup.AllSpecies),
            routes
        );

        var party = new Party(setup.Player);
        var stops = new StopCounter();
        var player = new SimulatedPlayer(
            setup.AllItems,
            setup.Bag,
            party,
            new SeededRandomSource(unchecked(seed * 31 + 7)),
            profile.TypeChart
        );
        var courseSetup = new CourseSetup(encounters, foes, setup, party, player, rng, options);
        Course course =
            routes.Count == 0 ? new RoadCourse(courseSetup) : new StoryCourse(courseSetup, routes);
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
            course.MeetAsync,
            profile.TypeChart,
            player,
            new AiBattleInput(profile.BuildAi(rng)),
            setup.AllMoves,
            baseOptions with
            {
                MinEventsPerBiome = options.StopsPerPlace,
                MaxEventsPerBiome = options.StopsPerPlace,
                NodePlanFactory = course.Enter,
                BossCatchSupplier = (ctx, r) =>
                    course.AtGym ? Task.FromResult<Creature?>(null) : bossCatch(ctx, r),
                GymItemSupplier = gym => Keep(baseOptions.GymItemSupplier!(gym), options),
                RunRules = new RunRules
                {
                    XpMultiplierEarly = normal.XpMultiplierEarly * options.XpFactor,
                    XpMultiplierLate = normal.XpMultiplierLate * options.XpFactor,
                    BenchXpShare = normal.BenchXpShare,
                    CatchPaysXp = normal.CatchPaysXp,
                    SkippedLevelsTeachMoves = normal.SkippedLevelsTeachMoves,
                },
            }
        );

        var end = RunEnd.Lost;
        string stuck = "";
        try
        {
            await director.RunAsync();
            if (director.State.LastCourseBeaten)
            {
                course.LegsBeaten = routes.Count;
                end = RunEnd.Finished;
            }
        }
        catch (CourseFinishedException)
        {
            end = RunEnd.Finished;
        }
        catch (StuckBattleException e)
        {
            end = RunEnd.Stuck;
            stuck = $"seed {seed}, {course.Where}: {e.Message}";
        }
        return new RunResult(
            course.Arrivals,
            course.LegsBeaten,
            end,
            end switch
            {
                RunEnd.Finished => "",
                RunEnd.Stuck => stuck,
                _ => course.Where,
            },
            stops.Stops,
            stops.LeaderItemsUsed
        );
    }

    private static TrainerItemStock? Keep(TrainerItemStock? stock, SimulationOptions options) =>
        options.LeaderItems switch
        {
            LeaderItems.None => null,
            LeaderItems.Potion when stock is not null => stock with
            {
                Items = [.. stock.Items.Where(i => i.Item.Category == ItemCategory.Healing)],
            },
            _ => stock,
        };

    private sealed class StopCounter : IBattleEventEmitter
    {
        public int Stops { get; private set; }
        public List<(string Leader, string Item)> LeaderItemsUsed { get; } = [];

        public void Emit(BattleEvent evt)
        {
            if (evt is RunNodeEntered)
                Stops++;
            if (evt is ItemUsed { TrainerName: { } leader } used)
                LeaderItemsUsed.Add((leader, used.ItemName));
        }
    }

    private sealed class Contexts<T>(Func<T> create) : IDbContextFactory<T>
        where T : DbContext
    {
        public T CreateDbContext() => create();
    }
}
