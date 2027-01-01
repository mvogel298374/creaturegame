using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// The roguelite wild-encounter difficulty band: <see cref="EncounterFactory.ScaleWildLevel"/> picks a wild
/// foe's level within a window of the player's current level that <b>climbs with run depth</b> — [50%, 80%] at
/// depth 0 (foes a step under the player), lifting toward and past parity as the run goes deeper.
/// <see cref="EncounterFactory.ScaleTargetBst"/> raises the target BST by a flat amount per depth. Both are
/// run-layer tuning, not Gen 1 mechanics.
/// </summary>
public class EncounterLevelBandTests
{
    [Theory]
    [InlineData(5, 2, 4)] // floor(2.5)=2 (clamped to 2 anyway), floor(4.0)=4
    [InlineData(10, 5, 8)]
    [InlineData(20, 10, 16)]
    [InlineData(50, 25, 40)]
    [InlineData(100, 50, 80)]
    public void ScaleWildLevel_AtDepthZero_StaysWithinFiftyToEightyPercentBand(
        int playerLevel,
        int expectedMin,
        int expectedMax
    )
    {
        var rng = new SeededRandomSource(12345);
        for (int i = 0; i < 500; i++)
        {
            int level = EncounterFactory.ScaleWildLevel(playerLevel, depth: 0, rng);
            Assert.InRange(level, expectedMin, expectedMax);
        }
    }

    [Fact]
    public void ScaleWildLevel_AtDepthZero_ReachesBothEndsOfTheBand_OverManyRolls()
    {
        var rng = new SeededRandomSource(99);
        var seen = new HashSet<int>();
        for (int i = 0; i < 1000; i++)
            seen.Add(EncounterFactory.ScaleWildLevel(50, depth: 0, rng));

        Assert.Contains(25, seen); // 50% of 50
        Assert.Contains(40, seen); // 80% of 50
    }

    [Fact]
    public void ScaleWildLevel_NeverDropsBelowTwo_AtVeryLowPlayerLevels()
    {
        var rng = new SeededRandomSource(7);
        for (int level = 1; level <= 3; level++)
        for (int i = 0; i < 50; i++)
            Assert.True(EncounterFactory.ScaleWildLevel(level, depth: 0, rng) >= 2);
    }

    [Fact]
    public void ScaleWildLevel_DepthLiftsTheBand_AboveTheDepthZeroCeiling()
    {
        // At a deep run the lift caps at +0.40, so the band for L50 is [90%, 120%] = [45, 60] — entirely above
        // the depth-0 ceiling of 40. Proves depth genuinely raises enemy levels past the early-game band.
        var rng = new SeededRandomSource(2024);
        for (int i = 0; i < 500; i++)
        {
            int level = EncounterFactory.ScaleWildLevel(50, depth: 100, rng);
            Assert.InRange(level, 45, 60);
        }
    }

    [Fact]
    public void ScaleTargetBst_AddsAFlatAmountPerDepth()
    {
        Assert.Equal(300, EncounterFactory.ScaleTargetBst(300, depth: 0)); // depth 0 = the player's BST
        Assert.Equal(350, EncounterFactory.ScaleTargetBst(300, depth: 5)); // +10 per depth
        Assert.Equal(400, EncounterFactory.ScaleTargetBst(300, depth: 10));
    }

    private const int DeepRun = 20; // the lift is at its +0.40 maximum

    // Rolls the top of every level band, and 0 on a percentage roll so an offer always fires.
    private sealed class TopOfTheBand : IRandomSource
    {
        public int Next(int maxExclusive) => 0;

        public int Next(int minInclusive, int maxExclusive) => maxExclusive - 1;

        public double NextDouble() => 0.0;
    }

    private static EncounterFactory LiveFactory() =>
        new(
            new LiveDbContextFactory<PokemonDbContext>(() => new PokemonDbContext()),
            new LiveDbContextFactory<MovesDbContext>(() => new MovesDbContext()),
            new LiveDbContextFactory<ItemsDbContext>(() => new ItemsDbContext())
        );

    private static async Task<RunSetup> LeadAtAsync(EncounterFactory factory, int level) =>
        (
            await factory.CreatePlayerSetupAsync(
                1,
                level,
                Gen1Profile.Instance,
                new SeededRandomSource(1)
            )
        )!;

    private static void AssertAtTheLevelCap(Creature creature)
    {
        Assert.Equal(Creature.MaxLevel, creature.Level);
        Assert.Equal(creature.CalculateExperienceForLevel(Creature.MaxLevel), creature.Experience);
    }

    [Theory]
    [InlineData(EncounterTier.Normal, 120)]
    [InlineData(EncounterTier.Elite, 123)]
    [InlineData(EncounterTier.Boss, 126)]
    public async Task ADeepFoe_IsBuiltAtLevel100_WhenItsTierRollsHigher(
        EncounterTier tier,
        int rolled
    )
    {
        var archetype = EnemyArchetypes.For(tier);
        var rng = new TopOfTheBand();
        Assert.Equal(rolled, archetype.Build(new EnemyContext(100, 300, DeepRun, rng)).Level);

        var factory = LiveFactory();
        var lead = await LeadAtAsync(factory, 100);
        var foe = await factory.CreateEnemyAsync(
            lead.Player,
            lead.AllMoves,
            Gen1Profile.Instance,
            rng,
            depth: DeepRun,
            archetype: archetype
        );

        AssertAtTheLevelCap(foe);
    }

    [Fact]
    public async Task ADeepDraft_IsOfferedAtLevel100_WhenItsBandRollsHigher()
    {
        var factory = LiveFactory();
        var lead = await LeadAtAsync(factory, 100);
        var offered = await factory.BuildDraftSupplier(lead.AllMoves, Gen1Profile.Instance)(
            new DraftContext(
                lead.Player,
                Depth: DeepRun,
                Biome: null,
                FoughtSpecies: [16],
                BattlesWon: DraftCalculator.CadenceEveryNWins
            ),
            new TopOfTheBand()
        );

        AssertAtTheLevelCap(offered!);
    }

    [Fact]
    public async Task ACaughtCopy_IsNeverAboveLevel100()
    {
        var factory = LiveFactory();
        var lead = await LeadAtAsync(factory, 100);
        var foe = new Creature("PIDGEY") { SpeciesId = 16, Level = 126 };
        var caught = await factory.BuildCaughtFoeSupplier(lead.AllMoves, Gen1Profile.Instance)(
            foe,
            new SeededRandomSource(1)
        );

        AssertAtTheLevelCap(caught!);
    }
}
