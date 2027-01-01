using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;
using creaturegame.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static creaturegame.Tests.TestSupport.TestFighters;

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
    public async Task AStoryRun_FollowsEveryBuiltLegInOrder()
    {
        var (session, factory) = await StartAsync("Story");
        var options = OptionsFor(session, factory);

        Assert.Equal(session.Routes.Select(r => r.Course), options.Courses);
        Assert.Equal(["Pewter Gym", "Cerulean Gym"], options.Courses.Select(c => c.Final.Name));
    }

    [Fact]
    public async Task ASandboxRun_HasNoRoute_AndKeepsItsOwnMapAndFoes()
    {
        var (session, factory) = await StartAsync("Sandbox");
        var options = OptionsFor(session, factory);

        Assert.Empty(session.Routes);
        Assert.Empty(options.Courses);
        Assert.All(session.PlayableBiomes, b => Assert.Null(options.GymItemSupplier!(b)));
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

        var onix = await Meet(session, factory, session.Routes[0].Course.Final, EncounterTier.Boss);

        Assert.Equal(("ONIX", 14), (onix.Name, onix.Level));
        Assert.Equal(["tackle", "screech", "bide"], onix.MoveSet.Select(m => m.Base.Name));
        Assert.Equal(
            (8, 9, 8, 8, 8),
            (onix.DvHP, onix.DvAttack, onix.DvDefense, onix.DvSpeed, onix.DvSpecial)
        );
        Assert.Equal(onix.Attributes.MaxHP, onix.Attributes.HP);
    }

    // pokered MistyData and LoneMoves; the same trainer DVs.
    [Fact]
    public async Task Misty_SendsOutHerStarmie_WithBubbleBeamAndTrainerDvs()
    {
        var (session, factory) = await StartAsync("Story");

        var starmie = await Meet(
            session,
            factory,
            session.Routes[1].Course.Final,
            EncounterTier.Boss
        );

        Assert.Equal(("STARMIE", 21), (starmie.Name, starmie.Level));
        Assert.Equal(
            ["tackle", "water-gun", "bubble-beam"],
            starmie.MoveSet.Select(m => m.Base.Name)
        );
        Assert.Equal(
            (8, 9, 8, 8, 8),
            (starmie.DvHP, starmie.DvAttack, starmie.DvDefense, starmie.DvSpeed, starmie.DvSpecial)
        );
    }

    [Fact]
    public async Task Misty_CarriesOneFullHealAndOnePotion_AndNobodyElseCarriesAny()
    {
        var (session, factory) = await StartAsync("Story");
        var itemsAt = OptionsFor(session, factory).GymItemSupplier!;
        var gym = session.Routes[1].Course.Final;

        var stock = itemsAt(gym)!;

        Assert.Equal("Misty", stock.TrainerName);
        Assert.Equal(
            [
                ("full-heal", 1, new TrainerItemTrigger.Statused(), 100),
                ("potion", 1, (TrainerItemTrigger)new TrainerItemTrigger.HpBelow(4), 50),
            ],
            stock.Items.Select(i =>
                (i.Item.Name!, i.Rule.Count, i.Rule.Trigger, i.Rule.ChancePercent)
            )
        );
        Assert.All(
            session.Routes.SelectMany(r => r.Course.Stops).Where(s => s.Id != gym.Id),
            s => Assert.Null(itemsAt(s))
        );
    }

    [Fact]
    public async Task ARun_GoesFromBrockThroughLegTwo_ToAWinOverMisty()
    {
        var (session, factory) = await StartAsync("Story");
        var events = new RecordingEmitter();
        var champion = Fighter("Champion", hp: 9999, attack: 999, speed: 999, level: 100);
        var director = new RunDirector(
            champion,
            (lead, depth, biome, tier) =>
                GameSessionManager.MeetFoeAsync(session, Gen1, factory, lead, depth, biome, tier),
            Gen1.TypeChart,
            new ScriptedInput("tackle"),
            new AiBattleInput(Gen1.BuildAi(session.Rng)),
            session.AllMoves,
            GameSessionManager.BuildRunOptions(session, Gen1, factory, new Party(champion), events)
        );

        await director.RunAsync();

        Assert.Equal(
            ["Pallet Town to Pewter City", "Pewter City to Cerulean City"],
            events.Of<RegionMapRevealed>().Select(m => m.LandName)
        );
        var entered = events.Of<BiomeEntered>().Select(b => b.BiomeId).ToList();
        Assert.Contains("pewter-gym", entered);
        Assert.Equal("cerulean-gym", entered[^1]);
        Assert.Equal("Misty", Assert.Single(events.Of<RunEnded>()).BeatenBoss);
    }

    [Fact]
    public async Task BeatingBrock_OffersHisTmAGoldBag_AndHisOnixHalfTheTime()
    {
        var (session, factory) = await StartAsync("Story");
        var options = OptionsFor(session, factory);
        var gym = session.Routes[0].Course.Final;
        var onix = await Meet(session, factory, gym, EncounterTier.Boss);
        var win = new RewardContext(
            RunNodeKind.BossBattle,
            onix.Level,
            Depth: 15,
            Party: options.Party
        );
        const int offers = 400;
        int joins = 0;

        for (int i = 0; i < offers; i++)
        {
            var cards = (
                await options.GymRewardSupplier!(new(gym, onix, win), session.Rng)
            ).Options;

            Assert.Equal(3, cards.Count);
            Assert.Equal("bide", Assert.IsType<MoveTeachRewardOption>(cards[0]).Move.Name);
            Assert.IsType<GoldRewardOption>(cards[2]);
            if (cards[1] is CreatureRewardOption { Creature: var joining })
            {
                joins++;
                Assert.Equal(("ONIX", 14), (joining.Name, joining.Level));
                Assert.NotSame(onix, joining);
                Assert.Equal(joining.Attributes.MaxHP, joining.Attributes.HP);
            }
            else
                Assert.True(Assert.IsType<ItemRewardOption>(cards[1]).Rarity >= RewardRarity.Rare);
        }
        Assert.InRange(joins, offers * 0.4, offers * 0.6);
    }

    [Fact]
    public async Task TheForest_YieldsCocoonsBelowTheLevelTheyEvolveAt()
    {
        var (session, factory) = await StartAsync("Story");
        var forest = session.Routes[0].Stops.First(s => s.Name.StartsWith("Viridian Forest"));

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
