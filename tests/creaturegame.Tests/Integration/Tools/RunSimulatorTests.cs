using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Web.Battle;
using RunSimulator;

namespace creaturegame.Tests.Integration.Tools;

public class RunSimulatorTests
{
    [Theory]
    [InlineData(nameof(LevelRules.Road))]
    [InlineData(nameof(LevelRules.Today))]
    public async Task SameSeeds_ReproduceTheReport(string rules)
    {
        var player = await RunPlayer.CreateAsync();
        var options = new SimulationOptions(
            Enum.Parse<LevelRules>(rules),
            PlacesPerLeg: 2,
            StopsPerPlace: 4
        );

        string first = await Report.BuildAsync(player, options, runs: 3, firstSeed: 1);
        string second = await Report.BuildAsync(player, options, runs: 3, firstSeed: 1);

        Assert.Equal(first, second);
        Assert.NotEqual(first, await Report.BuildAsync(player, options, runs: 3, firstSeed: 100));
    }

    private const string Route22Wild = "NIDORAN-F 2-4, NIDORAN-M 2-4, RATTATA 2-4, SPEAROW 3-5";
    private const string Route22Trainers = "NIDORAN-F 3-7, NIDORAN-M 3-7, RATTATA 3-7, SPEAROW 4-8";
    private const string Route2Wild = "CATERPIE 3-5, PIDGEY 3-5, RATTATA 2-5, WEEDLE 3-5";
    private const string Route2Trainers = "CATERPIE 4-8, PIDGEY 4-8, RATTATA 3-8, WEEDLE 4-8";
    private const string ForestWild =
        "CATERPIE 3-5, KAKUNA 4-6, METAPOD 4-6, PIKACHU 3-5, WEEDLE 3-5";
    private const string ForestTrainers =
        "CATERPIE 4-8, KAKUNA 5-9, METAPOD 5-9, PIKACHU 4-8, WEEDLE 4-8";

    [Fact]
    public async Task SameSeeds_ReproduceTheLegOneReport()
    {
        var player = await RunPlayer.CreateAsync();
        var options = new SimulationOptions(LevelRules.LegOne);

        string first = await LegOneReport.BuildAsync(player, options, [2, 4], 3, firstSeed: 1);
        string second = await LegOneReport.BuildAsync(player, options, [2, 4], 3, firstSeed: 1);

        Assert.Equal(first, second);
    }

    // pokered data/wild/maps, Red and Blue combined; trainers are 1 to 3 levels higher.
    [Theory]
    [InlineData(0, "PIDGEY 2-5, RATTATA 2-4", "PIDGEY 3-8, RATTATA 3-7")]
    [InlineData(1, "PIDGEY 2-5, RATTATA 2-4", "PIDGEY 3-8, RATTATA 3-7")]
    [InlineData(2, Route22Wild, Route22Trainers)]
    [InlineData(3, Route22Wild, Route22Trainers)]
    [InlineData(4, Route2Wild, Route2Trainers)]
    [InlineData(5, Route2Wild, Route2Trainers)]
    [InlineData(6, ForestWild, ForestTrainers)]
    [InlineData(7, ForestWild, ForestTrainers)]
    public async Task ASpot_OnlyYieldsItsOwnPokemonAtTheirOwnLevels(
        int spot,
        string wild,
        string trainers
    )
    {
        var (player, setup) = await SetupAsync();
        var rng = new SeededRandomSource(1);
        var course = new LegOneCourse(
            new CourseSetup(
                player.Encounters,
                player.Foes,
                setup,
                new Party(setup.Player),
                Player: null!,
                rng,
                new SimulationOptions(LevelRules.LegOne)
            )
        );
        var place = LegOne.Spots[spot];

        Assert.Equal(wild, Met(EncounterTier.Normal));
        Assert.Equal(trainers, Met(EncounterTier.Elite));

        string Met(EncounterTier tier) =>
            string.Join(
                ", ",
                Enumerable
                    .Range(0, 6000)
                    .Select(_ => course.Meet(place, bossLevel: 7, tier))
                    .GroupBy(c => c.Name)
                    .OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => $"{g.Key} {g.Min(c => c.Level)}-{g.Max(c => c.Level)}")
            );
    }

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
            var steps = LegOne.Steps(places, new SeededRandomSource(seed));

            Assert.Equal(offered, steps.Select(s => s.Count));
            Assert.All(steps[0], s => Assert.StartsWith("Route 1 ", s.Name));
            Assert.All(steps[^1], s => Assert.StartsWith("Viridian Forest", s.Name));
            Assert.Equal(offered.Sum(), steps.SelectMany(s => s).Distinct().Count());
        }
    }

    // pokered data/trainers/parties.asm and special_moves.asm (LoneMoves).
    [Theory]
    [InlineData(0, "ONIX", 14, "bide")]
    [InlineData(1, "STARMIE", 21, "bubble")]
    [InlineData(2, "RAICHU", 24, "thunderbolt")]
    [InlineData(3, "VILEPLUME", 29, "mega")]
    [InlineData(4, "WEEZING", 43, "toxic")]
    [InlineData(5, "ALAKAZAM", 43, "psywave")]
    [InlineData(6, "ARCANINE", 47, "fire")]
    [InlineData(7, "RHYDON", 50, "fissure")]
    public async Task EachLeader_FightsWithTheirStrongestPokemonAndItsSignatureMove(
        int leg,
        string species,
        int level,
        string signature
    )
    {
        var (player, setup) = await SetupAsync();

        var foe = player.Foes.Leader(Road.Legs[leg].Leader, setup, new SeededRandomSource(1));

        Assert.Equal(species, foe.Name);
        Assert.Equal(level, foe.Level);
        Assert.Contains(
            foe.MoveSet,
            m => m.Base.Name!.StartsWith(signature, StringComparison.OrdinalIgnoreCase)
        );
    }

    private static async Task<(RunPlayer, RunSetup)> SetupAsync()
    {
        var player = await RunPlayer.CreateAsync();
        var setup = await player.SetupAsync(4, new SeededRandomSource(1));
        return (player, setup);
    }
}
