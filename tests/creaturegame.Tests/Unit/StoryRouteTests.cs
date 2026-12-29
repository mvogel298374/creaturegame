using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Unit;

public class StoryRouteTests
{
    private static readonly StoryLeg LegOne = Gen1Profile.Instance.Story.Legs[0];

    private static StoryRoute Roll(int seed, int? places = null) =>
        StoryRoute.Roll(
            places is { } only ? LegOne with { Lengths = [new(only, 1)] } : LegOne,
            Region.Kanto,
            new SeededRandomSource(seed)
        );

    [Theory]
    [InlineData(2, new[] { 2, 2 })]
    [InlineData(3, new[] { 2, 3, 2 })]
    [InlineData(4, new[] { 2, 2, 2, 2 })]
    public void LegOne_StartsOnRouteOneAndEndsInTheForest_WithoutRepeatingASpot(
        int places,
        int[] offered
    )
    {
        foreach (int seed in Enumerable.Range(1, 50))
        {
            var steps = Roll(seed, places).Steps;

            Assert.Equal(offered, steps.Select(s => s.Count));
            Assert.All(steps[0], s => Assert.StartsWith("Route 1 ", s.Name));
            Assert.All(steps[^1], s => Assert.StartsWith("Viridian Forest", s.Name));
            Assert.Equal(offered.Sum(), steps.SelectMany(s => s).Distinct().Count());
        }
    }

    [Fact]
    public void LegOne_HasTwoThreeOrFourPlaces_InTheRuledShares()
    {
        const int runs = 4000;
        var shares = Enumerable
            .Range(0, runs)
            .GroupBy(seed => Roll(seed).Steps.Count)
            .ToDictionary(g => g.Key, g => (double)g.Count() / runs);

        Assert.Equal([2, 3, 4], shares.Keys.Order());
        Assert.InRange(shares[2], 0.17, 0.23);
        Assert.InRange(shares[3], 0.56, 0.64);
        Assert.InRange(shares[4], 0.17, 0.23);
    }

    [Theory]
    [InlineData(2, new[] { 7, 12 })]
    [InlineData(3, new[] { 7, 10, 12 })]
    [InlineData(4, new[] { 7, 9, 10, 12 })]
    public void PlaceBosses_ClimbFromSevenToTwelve(int places, int[] levels)
    {
        var route = Roll(1, places);

        Assert.Equal(
            levels,
            route.Steps.Select(step =>
                route.BossLevelAt(route.Stops.First(s => s.Id == step[0].Id))
            )
        );
    }

    [Fact]
    public void EveryPlace_LeadsOnlyToTheNextStep_AndTheGymLeadsNowhere()
    {
        foreach (int seed in Enumerable.Range(1, 50))
        {
            var route = Roll(seed);
            for (int i = 0; i < route.Steps.Count; i++)
            {
                IEnumerable<string> next =
                    i + 1 < route.Steps.Count
                        ? route.Steps[i + 1].Select(p => p.Id)
                        : ["pewter-gym"];
                Assert.All(
                    route.Steps[i],
                    p => Assert.Equal(next, route.Stops.First(s => s.Id == p.Id).Neighbours)
                );
            }
            Assert.Empty(route.Course.Final.Neighbours);
            Assert.True(route.IsGym(route.Stops[^1]));
        }
    }

    [Fact]
    public void TheMap_RunsFromLeftToRight_WithAnUnbrokenPathForEveryStepOnward()
    {
        foreach (int seed in Enumerable.Range(1, 200))
        {
            var route = Roll(seed);
            var layout = route.Course.Layout;
            var at = layout.Positions;

            Assert.Equal(route.Stops.Count, at.Values.Distinct().Count());
            foreach (var stop in route.Stops)
            foreach (string next in stop.Neighbours)
            {
                Assert.True(at[stop.Id].X < at[next].X);
                var path = Assert
                    .Single(layout.Routes, r => r.FromBiomeId == stop.Id && r.ToBiomeId == next)
                    .Cells;
                Assert.Equal(at[stop.Id], path[0]);
                Assert.Equal(at[next], path[^1]);
                Assert.All(
                    path.Zip(path.Skip(1)),
                    p =>
                        Assert.Equal(
                            1,
                            Math.Abs(p.First.X - p.Second.X) + Math.Abs(p.First.Y - p.Second.Y)
                        )
                );
                Assert.All(
                    path,
                    c =>
                    {
                        Assert.InRange(c.X, 0, layout.Width - 1);
                        Assert.InRange(c.Y, 0, layout.Height - 1);
                    }
                );
                Assert.Empty(path.Skip(1).SkipLast(1).Intersect(at.Values));
            }
        }
    }

    [Fact]
    public void TheMap_RepeatsUnderTheSeed_AndDiffersBetweenRuns()
    {
        static string Draw(int seed) =>
            string.Join(
                "|",
                Roll(seed, places: 3)
                    .Course.Layout.Positions.OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => $"{p.Key}{p.Value}")
            );

        Assert.Equal(Draw(5), Draw(5));
        Assert.True(Enumerable.Range(1, 30).Select(Draw).Distinct().Count() > 20);
    }

    private const string Route1 = "PIDGEY 2-5, RATTATA 2-4";
    private const string Route1Elite = "PIDGEY 3-8, RATTATA 3-7";
    private const string Route22 = "NIDORAN-F 2-4, NIDORAN-M 2-4, RATTATA 2-4, SPEAROW 3-5";
    private const string Route22Elite = "NIDORAN-F 3-7, NIDORAN-M 3-7, RATTATA 3-7, SPEAROW 4-8";
    private const string Route2 = "CATERPIE 3-5, PIDGEY 3-5, RATTATA 2-5, WEEDLE 3-5";
    private const string Route2Elite = "CATERPIE 4-8, PIDGEY 4-8, RATTATA 3-8, WEEDLE 4-8";
    private const string Forest = "CATERPIE 3-5, KAKUNA 4-6, METAPOD 4-6, PIKACHU 3-5, WEEDLE 3-5";
    private const string ForestElite =
        "CATERPIE 4-8, KAKUNA 5-9, METAPOD 5-9, PIKACHU 4-8, WEEDLE 4-8";

    private static readonly Dictionary<int, string> Names = new()
    {
        [10] = "CATERPIE",
        [11] = "METAPOD",
        [12] = "BUTTERFREE",
        [13] = "WEEDLE",
        [14] = "KAKUNA",
        [15] = "BEEDRILL",
        [16] = "PIDGEY",
        [19] = "RATTATA",
        [21] = "SPEAROW",
        [25] = "PIKACHU",
        [29] = "NIDORAN-F",
        [32] = "NIDORAN-M",
    };

    // pokered data/wild/maps, Red and Blue combined.
    [Theory]
    [InlineData("route-1-tall-grass", Route1, Route1Elite, "PIDGEY, RATTATA")]
    [InlineData("route-1-ledges", Route1, Route1Elite, "PIDGEY, RATTATA")]
    [InlineData("route-22-behind-the-tree", Route22, Route22Elite, "NIDORAN-F, NIDORAN-M")]
    [InlineData("route-22-by-the-pond", Route22, Route22Elite, "SPEAROW")]
    [InlineData("route-2-brush", Route2, Route2Elite, "CATERPIE, WEEDLE")]
    [InlineData("route-2-city-edge", Route2, Route2Elite, "PIDGEY")]
    [InlineData("viridian-forest-undergrowth", Forest, ForestElite, "BEEDRILL, BUTTERFREE")]
    [InlineData("viridian-forest-deep-woods", Forest, ForestElite, "PIKACHU")]
    public void APlace_OnlyYieldsItsOwnPokemonAtTheirOwnLevels(
        string place,
        string wild,
        string elites,
        string bosses
    )
    {
        var route = Enumerable
            .Range(1, 100)
            .Select(seed => Roll(seed, places: 4))
            .First(r => r.Stops.Any(s => s.Id == place));
        var stop = route.Stops.First(s => s.Id == place);
        var rng = new SeededRandomSource(1);

        List<StoryFoe> Met(EncounterTier tier) =>
            [.. Enumerable.Range(0, 6000).Select(_ => StoryFoe.Pick(route, stop, tier, rng))];
        static string Levels(IEnumerable<StoryFoe> met) =>
            string.Join(
                ", ",
                met.GroupBy(f => Names[f.SpeciesId])
                    .OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => $"{g.Key} {g.Min(f => f.Level)}-{g.Max(f => f.Level)}")
            );

        Assert.Equal(wild, Levels(Met(EncounterTier.Normal)));
        Assert.Equal(elites, Levels(Met(EncounterTier.Elite)));
        var boss = Met(EncounterTier.Boss);
        Assert.Equal(
            bosses,
            string.Join(
                ", ",
                boss.Select(f => Names[f.SpeciesId]).Distinct().Order(StringComparer.Ordinal)
            )
        );
        Assert.All(boss, f => Assert.Equal(route.BossLevelAt(stop), f.Level));
    }

    [Theory]
    [InlineData(nameof(EncounterTier.Normal))]
    [InlineData(nameof(EncounterTier.Elite))]
    [InlineData(nameof(EncounterTier.Boss))]
    public void AFoe_IsBuiltAsWellAsSandboxsFoeOfTheSameTier(string tierName)
    {
        var tier = Enum.Parse<EncounterTier>(tierName);
        var rng = new SeededRandomSource(1);
        var route = Roll(1);

        var story = StoryFoe.Pick(route, route.Stops[0], tier, rng);
        var sandbox = EnemyArchetypes
            .For(tier)
            .Build(new EnemyContext(PlayerLevel: 10, PlayerBst: 300, Depth: 0, Rng: rng));

        Assert.Equal((sandbox.Dvs, sandbox.Moves), (story.Dvs, story.Moves));
        Assert.Equal(LearnsetMoveSelector.MaxMoves, sandbox.MoveCount);
    }

    // pokered data/wild/probabilities.asm over the ViridianForest slots, Red and Blue together out of 512.
    [Fact]
    public void TheForest_MeetsEachPokemonAtItsGenOneOdds()
    {
        var odds = new Dictionary<string, int>
        {
            ["CATERPIE"] = 128,
            ["WEEDLE"] = 128,
            ["METAPOD"] = 114,
            ["KAKUNA"] = 114,
            ["PIKACHU"] = 28,
        };
        var route = Roll(1);
        var stop = route.Stops.First(s => s.Name.StartsWith("Viridian Forest"));
        var rng = new SeededRandomSource(1);
        const int meetings = 20000;

        var met = Enumerable
            .Range(0, meetings)
            .GroupBy(_ => Names[StoryFoe.Pick(route, stop, EncounterTier.Normal, rng).SpeciesId])
            .ToDictionary(g => g.Key, g => (double)g.Count() / meetings);

        Assert.Equal(
            odds,
            route
                .PlaceFor(stop)
                .Wild.GroupBy(w => Names[w.SpeciesId])
                .ToDictionary(g => g.Key, g => g.Sum(w => w.Weight))
        );
        Assert.All(
            odds,
            o => Assert.InRange(met[o.Key], o.Value / 512.0 - 0.015, o.Value / 512.0 + 0.015)
        );
    }

    [Fact]
    public void AStoryRoute_ComesOffTheProfile_AndSandboxHasNone()
    {
        var alt = TestAltProfile.Instance;

        var story = GameModes.For(GameMode.Story).Route.RouteFor(alt, new SeededRandomSource(1));
        var untouched = new SeededRandomSource(1);
        var sandbox = GameModes.For(GameMode.Sandbox).Route.RouteFor(alt, untouched);

        Assert.Equal(["alt-start", "alt-end", "alt-gym"], story!.Stops.Select(s => s.Id));
        Assert.Equal("Alta", story.Course.FinalBossName);
        Assert.Null(sandbox);
        Assert.Equal(new SeededRandomSource(1).Next(1_000_000), untouched.Next(1_000_000));
    }
}
