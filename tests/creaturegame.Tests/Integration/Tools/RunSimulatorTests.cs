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

    [Fact]
    public async Task SameSeeds_ReproduceTheLegOneReport()
    {
        var player = await RunPlayer.CreateAsync();
        var options = new SimulationOptions(LevelRules.LegOne);

        string first = await LegOneReport.BuildAsync(player, options, [2, 4], 3, firstSeed: 1);
        string second = await LegOneReport.BuildAsync(player, options, [2, 4], 3, firstSeed: 1);

        Assert.Equal(first, second);
    }

    // pokered data/wild/maps, Red and Blue combined; the forest's trainers are data/trainers/parties.asm.
    [Theory]
    [InlineData(0, "PIDGEY 2-5, RATTATA 2-4", "")]
    [InlineData(1, "PIDGEY 2-5, RATTATA 2-4", "")]
    [InlineData(2, "NIDORAN-F 2-4, NIDORAN-M 2-4, RATTATA 2-4, SPEAROW 3-5", "")]
    [InlineData(3, "NIDORAN-F 2-4, NIDORAN-M 2-4, RATTATA 2-4, SPEAROW 3-5", "")]
    [InlineData(4, "CATERPIE 3-5, PIDGEY 3-5, RATTATA 2-5, WEEDLE 3-5", "")]
    [InlineData(5, "CATERPIE 3-5, PIDGEY 3-5, RATTATA 2-5, WEEDLE 3-5", "")]
    [InlineData(
        6,
        "CATERPIE 3-5, KAKUNA 4-6, METAPOD 4-6, PIKACHU 3-5, WEEDLE 3-5",
        "CATERPIE 6-6, KAKUNA 7-7, WEEDLE 6-9"
    )]
    [InlineData(
        7,
        "CATERPIE 3-5, KAKUNA 4-6, METAPOD 4-6, PIKACHU 3-5, WEEDLE 3-5",
        "CATERPIE 6-6, KAKUNA 7-7, WEEDLE 6-9"
    )]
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
        Assert.Equal(trainers, place.Odds.Elite > 0 ? Met(EncounterTier.Elite) : "");

        string Met(EncounterTier tier) =>
            string.Join(
                ", ",
                Enumerable
                    .Range(0, 3000)
                    .Select(_ => course.Meet(place, bossLevel: 7, tier))
                    .GroupBy(c => c.Name)
                    .OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => $"{g.Key} {g.Min(c => c.Level)}-{g.Max(c => c.Level)}")
            );
    }

    [Fact]
    public void OnlySpotsWithTrainers_LayOutElites()
    {
        var rng = new SeededRandomSource(1);
        foreach (var spot in LegOne.Spots)
        {
            var stops = Enumerable.Range(0, 200).SelectMany(_ => LegOne.Plan(spot, 5, rng));

            Assert.Equal(spot.Trainers.Count > 0, stops.Contains(RunNodeKind.EliteBattle));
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
