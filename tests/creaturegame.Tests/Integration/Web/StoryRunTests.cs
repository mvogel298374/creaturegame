using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Web.Battle;
using creaturegame.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration.Web;

/// <summary>Story and Sandbox runs as the web layer starts them, on the live databases.</summary>
public class StoryRunTests
{
    private static readonly GenerationProfile Gen1 = Gen1Profile.Instance;

    private static EncounterFactory Factory() =>
        new(
            new LiveContexts<PokemonDbContext>(() => new()),
            new LiveContexts<MovesDbContext>(() => new()),
            new LiveContexts<ItemsDbContext>(() => new())
        );

    private static async Task<(PendingSession Session, EncounterFactory Factory)> StartAsync(
        string mode,
        int seed = 1
    )
    {
        var factory = Factory();
        var manager = new GameSessionManager(hubContext: null!, factory);
        var result = await new GameController(manager, factory).Start(
            new StartGameRequest(4, Level: 5, Seed: seed, Mode: mode)
        );
        var body = Assert.IsType<OkObjectResult>(result).Value!;
        var gameId = (string)body.GetType().GetProperty("gameId")!.GetValue(body)!;
        return (manager.PendingSessionFor(gameId)!, factory);
    }

    private static RunDirectorOptions OptionsFor(
        PendingSession session,
        EncounterFactory factory
    ) =>
        GameSessionManager.BuildRunOptions(
            session,
            Gen1,
            factory,
            new Party(session.Player),
            emitter: null
        );

    private static Task<Creature> Meet(
        PendingSession session,
        EncounterFactory factory,
        BiomeDefinition stop,
        EncounterTier tier
    ) =>
        GameSessionManager.MeetFoeAsync(
            session,
            Gen1,
            factory,
            session.Player,
            depth: 0,
            stop,
            tier
        );

    [Fact]
    public async Task AStoryRun_FollowsLegOne()
    {
        var (session, factory) = await StartAsync("Story");
        var options = OptionsFor(session, factory);

        Assert.Same(session.Route!.Course, options.Course);
        Assert.Equal(session.Route.Stops, options.PlayableBiomes);
        Assert.Equal("Pewter Gym", options.Course!.Final.Name);
    }

    [Fact]
    public async Task ASandboxRun_HasNoRoute_AndKeepsItsOwnMapAndFoes()
    {
        var (session, factory) = await StartAsync("Sandbox");
        var options = OptionsFor(session, factory);

        Assert.Null(session.Route);
        Assert.Null(options.Course);
        Assert.Same(session.PlayableBiomes, options.PlayableBiomes);
        Assert.Equal(EncounterFactory.RunBiomeMapSize, options.PlayableBiomes!.Count);
        Assert.All(options.PlayableBiomes, b => Assert.Contains(b, Gen1.BiomeRoster));

        var biome = session.PlayableBiomes[0];
        foreach (var tier in Enum.GetValues<EncounterTier>())
        {
            var (a, b) = (new SeededRandomSource(9), new SeededRandomSource(9));
            var met = await Meet(session with { Rng = a }, factory, biome, tier);
            var direct = await factory.CreateEnemyAsync(
                session.Player,
                session.AllMoves,
                Gen1,
                b,
                biome,
                depth: 0,
                EnemyArchetypes.For(tier, b)
            );
            Assert.Equal((direct.SpeciesId, direct.Level), (met.SpeciesId, met.Level));
            Assert.Equal(b.Next(1_000_000), a.Next(1_000_000));
        }
    }

    // pokered BrockData and LoneMoves; trainer DVs $98 $88.
    [Fact]
    public async Task Brock_SendsOutHisOnix_WithBideAndTrainerDvs()
    {
        var (session, factory) = await StartAsync("Story");

        var onix = await Meet(session, factory, session.Route!.Course.Final, EncounterTier.Boss);

        Assert.Equal(("ONIX", 14), (onix.Name, onix.Level));
        Assert.Equal(["tackle", "screech", "bide"], onix.MoveSet.Select(m => m.Base.Name));
        Assert.Equal(
            (8, 9, 8, 8, 8),
            (onix.DvHP, onix.DvAttack, onix.DvDefense, onix.DvSpeed, onix.DvSpecial)
        );
        Assert.Equal(onix.Attributes.MaxHP, onix.Attributes.HP);
    }

    [Fact]
    public async Task TheForest_YieldsCocoonsBelowTheLevelTheyEvolveAt()
    {
        var (session, factory) = await StartAsync("Story");
        var forest = session.Route!.Stops.First(s => s.Name.StartsWith("Viridian Forest"));

        var met = new List<Creature>();
        for (int i = 0; i < 60; i++)
            met.Add(await Meet(session, factory, forest, EncounterTier.Normal));

        Assert.Contains(met, c => c.Name == "KAKUNA" && c.Level < 7);
        Assert.Contains(met, c => c.Name == "METAPOD" && c.Level < 7);
        Assert.All(
            met.Where(c => c.Name is "KAKUNA" or "METAPOD"),
            c => Assert.Equal(["harden"], c.MoveSet.Select(m => m.Base.Name))
        );
    }

    private sealed class LiveContexts<T>(Func<T> create) : IDbContextFactory<T>
        where T : DbContext
    {
        public T CreateDbContext() => create();
    }
}
