using creaturegame.Combat;
using creaturegame.Web.Battle;
using RunSimulator;

namespace creaturegame.Tests.Integration.Tools;

public class RunSimulatorTests
{
    [Theory]
    [InlineData(nameof(LevelRules.Road))]
    [InlineData(nameof(LevelRules.Today))]
    [InlineData(nameof(LevelRules.Legs))]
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

    [Theory]
    [InlineData(nameof(LeaderItems.All), true, true)]
    [InlineData(nameof(LeaderItems.Potion), true, false)]
    [InlineData(nameof(LeaderItems.None), false, false)]
    public async Task LeaderItems_DecidesWhichItemsTheReportCounts(
        string items,
        bool potion,
        bool fullHeal
    )
    {
        var player = await RunPlayer.CreateAsync();
        var options = new SimulationOptions(
            LevelRules.Legs,
            LeaderItems: Enum.Parse<LeaderItems>(items)
        );

        string report = await Report.BuildAsync(player, options, runs: 10, firstSeed: 2001);

        Assert.Equal(potion, report.Contains("Misty used potion in"));
        Assert.Equal(fullHeal, report.Contains("Misty used full-heal in"));
        Assert.Equal(potion || fullHeal, report.Contains("of the fights."));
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
