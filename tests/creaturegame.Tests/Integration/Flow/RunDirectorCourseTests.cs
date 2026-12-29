using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>A run on a <see cref="RunCourse"/>: forward from its first step to the final battle, then over.</summary>
public class RunDirectorCourseTests
{
    private sealed record Played(
        StoryRoute Route,
        RecordingEmitter Events,
        List<(string Place, EncounterTier Tier)> Met,
        List<string> Rewarded,
        List<string> OfferedToJoin
    );

    private static async Task<Played> PlayAsync(int seed, bool leaderWins = false)
    {
        var profile = Gen1Profile.Instance;
        var rng = new SeededRandomSource(seed);
        var route = StoryRoute.Roll(profile.Story.Legs[0], profile.Region, rng);
        var played = new Played(route, new RecordingEmitter(), [], [], []);
        string place = "";
        var director = new RunDirector(
            Fighter("Player", hp: 500, attack: 999, speed: 100, level: 50),
            (_, _, biome, tier) =>
            {
                place = biome!.Id;
                played.Met.Add((place, tier));
                var foe =
                    leaderWins && route.IsGym(biome)
                        ? Fighter("Leader", hp: 999, attack: 999, speed: 999, level: 50)
                        : Fighter("Push", hp: 1, attack: 5, speed: 1, level: 5);
                foe.SpeciesBaseExperience = 50;
                return Task.FromResult(foe);
            },
            Gen1TypeChart.Instance,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            movePool: [],
            new RunDirectorOptions
            {
                Emitter = played.Events,
                Rules = new ScriptableRules().Deterministic(),
                Rng = rng,
                PlayableBiomes = route.Stops,
                Course = route.Course,
                RewardSupplier = (_, _) =>
                {
                    played.Rewarded.Add(place);
                    return RewardChoice.None;
                },
                BossCatchSupplier = (_, _) =>
                {
                    played.OfferedToJoin.Add(place);
                    return Task.FromResult<Creature?>(null);
                },
            }
        );
        await director.RunAsync();
        return played;
    }

    [Fact]
    public async Task ACourse_OffersEachStepInOrder_AndEndsWithTheFinalBoss()
    {
        foreach (int seed in Enumerable.Range(1, 20))
        {
            var run = await PlayAsync(seed);

            IEnumerable<IEnumerable<string>> steps =
            [
                .. run.Route.Steps.Select(s => s.Select(p => p.Id).Order()),
                ["pewter-gym"],
            ];
            Assert.Equal(
                steps,
                run.Events.Of<BiomeChoiceOffered>().Select(o => o.Options.Select(b => b.Id).Order())
            );
            Assert.Equal(("pewter-gym", EncounterTier.Boss), run.Met[^1]);
            Assert.Single(run.Met, m => m.Place == "pewter-gym");
            Assert.Equal(["BossBattle"], run.Events.Of<BiomeNodePlanRevealed>().Last().NodeKinds);
            Assert.Equal("Brock", Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
            Assert.IsType<RunEnded>(run.Events.Events[^1]);
        }
    }

    [Fact]
    public async Task TheFinalBoss_NeverJoinsAndPaysNoReward_ButPlaceBossesDo()
    {
        var run = await PlayAsync(1);

        Assert.Equal(run.Route.Steps.Count, run.OfferedToJoin.Count);
        Assert.DoesNotContain("pewter-gym", run.OfferedToJoin);
        Assert.NotEmpty(run.Rewarded);
        Assert.DoesNotContain("pewter-gym", run.Rewarded);
    }

    [Fact]
    public async Task LosingToTheFinalBoss_IsNoWin()
    {
        var run = await PlayAsync(1, leaderWins: true);

        Assert.Equal("pewter-gym", run.Met[^1].Place);
        Assert.Null(Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
    }

    [Fact]
    public async Task TheRevealedMap_NamesTheLandAndTheLeaderOnly()
    {
        var run = await PlayAsync(1);

        var map = Assert.Single(run.Events.Of<RegionMapRevealed>());
        Assert.Equal("Pallet Town to Pewter City", map.LandName);
        var leader = Assert.Single(map.Biomes, b => b.LeaderName is not null);
        Assert.Equal(("pewter-gym", "Brock"), (leader.Id, leader.LeaderName));
        Assert.Equal(run.Route.Course.Layout.Routes, map.Routes);
    }
}
