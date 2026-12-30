using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;
using Microsoft.EntityFrameworkCore;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// End-to-end of the evolution data path the run loop uses: <see cref="EncounterFactory.ResolvePlayerEvolutionAsync"/>
/// over the live <c>pokemon.db</c> — DB edges → the Gen 1 <c>IEvolutionRules</c> decision → resolved evolved
/// species. Proves the three trigger interpretations against real data: level evolutions fire at their
/// threshold, the trade lines fire at the converted level 37, and stone lines fire on their stone only.
/// <para>Requires the databases populated — run <c>PokeApiConnector</c> on a fresh checkout.</para>
/// </summary>
public class EncounterEvolutionTests
{
    private static EncounterFactory BuildFactory() =>
        new(
            new LiveEvoDbContextFactory<PokemonDbContext>(() => new PokemonDbContext()),
            new LiveEvoDbContextFactory<MovesDbContext>(() => new MovesDbContext()),
            new LiveEvoDbContextFactory<ItemsDbContext>(() => new ItemsDbContext())
        );

    private const int Bulbasaur = 1;
    private const int Pikachu = 25;
    private const int Machoke = 67;

    private static async Task<EvolutionOutcomeView> ResolveAsync(int speciesId, int level)
    {
        var factory = BuildFactory();
        var setup = await factory.CreatePlayerSetupAsync(
            speciesId,
            level,
            Gen1Profile.Instance,
            new SeededRandomSource(1)
        );
        Assert.NotNull(setup);
        // The rules now come from the run's generation profile rather than a hardcoded singleton, so the test
        // states which generation it is asserting instead of inheriting it silently.
        var outcome = await factory.ResolvePlayerEvolutionAsync(
            setup!.Player,
            new EvolutionContext.LeveledTo(setup.Player.Level),
            setup.AllMoves,
            Gen1Profile.Instance
        );
        return new EvolutionOutcomeView(
            outcome?.NewForm.Id,
            outcome?.NewForm.Name,
            outcome?.NewLearnset.Count
        );
    }

    [Fact]
    public async Task LevelEvolution_FiresAtThreshold()
    {
        var atThreshold = await ResolveAsync(Bulbasaur, 16); // Bulbasaur → Ivysaur @16
        Assert.Equal(2, atThreshold.ToSpeciesId);
        Assert.Equal("ivysaur", atThreshold.ToName);
        Assert.True(atThreshold.LearnsetCount > 0); // evolved form's learnset is seated
    }

    [Fact]
    public async Task LevelEvolution_DoesNotFireBelowThreshold()
    {
        var below = await ResolveAsync(Bulbasaur, 15);
        Assert.Null(below.ToSpeciesId);
    }

    [Fact]
    public async Task TradeEvolution_FiresAtConvertedLevel37()
    {
        var at37 = await ResolveAsync(Machoke, 37); // Machoke → Machamp, trade → level 37
        Assert.Equal(68, at37.ToSpeciesId);
        Assert.Equal("machamp", at37.ToName);

        var at36 = await ResolveAsync(Machoke, 36);
        Assert.Null(at36.ToSpeciesId);
    }

    [Fact]
    public async Task StoneEvolution_NeverFiresOnLevelUp()
    {
        // Pikachu → Raichu is a Thunder Stone evolution; a level-up never triggers it.
        var high = await ResolveAsync(Pikachu, 100);
        Assert.Null(high.ToSpeciesId);
    }

    [Theory]
    [InlineData(11, 11, "BUTTERFREE", "confusion")] // Metapod
    [InlineData(129, 19, "GYARADOS", "bite")] // Magikarp
    public async Task ARaisedCreature_LearnsAMoveItsNewFormAlsoListsAtLevelOne(
        int speciesId,
        int level,
        string newForm,
        string move
    )
    {
        var factory = BuildFactory();
        var setup = await factory.CreatePlayerSetupAsync(
            speciesId,
            level,
            Gen1Profile.Instance,
            new SeededRandomSource(1)
        );
        var player = setup!.Player;
        player.AddAttack(setup.AllMoves.Single(m => m.Name == "tackle"));
        player.Attributes.Attack = player.Attributes.Speed = 999;
        player.Experience = player.CalculateExperienceForLevel(level + 1) - 1;
        int built = 0;
        var recorder = new RecordingEmitter();
        var runner = new RunDirector(
            player,
            (_, _, _, _) =>
            {
                var foe =
                    built++ == 0
                        ? Fighter("Pushover", hp: 1, attack: 1, speed: 1, level: 5)
                        : Fighter("Bruiser", hp: 9999, attack: 999, speed: 9999, level: 100);
                foe.SpeciesBaseExperience = 100;
                return Task.FromResult(foe);
            },
            Gen1TypeChart.Instance,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            movePool: setup.AllMoves,
            new RunDirectorOptions
            {
                Emitter = recorder,
                Rules = new ScriptableRules().Deterministic(),
                Rng = new SeededRandomSource(0),
                CheckEvolution = (member, trigger) =>
                    factory.ResolvePlayerEvolutionAsync(
                        member,
                        trigger,
                        setup.AllMoves,
                        Gen1Profile.Instance
                    ),
            }
        );

        await runner.RunAsync();

        Assert.Equal((level + 1, newForm), (player.Level, player.Name));
        Assert.Equal(move, Assert.Single(recorder.Of<MoveLearned>()).MoveName);
    }

    private readonly record struct EvolutionOutcomeView(
        int? ToSpeciesId,
        string? ToName,
        int? LearnsetCount
    );

    [Theory]
    [InlineData(133, 82, 136)] // Eevee: Fire → Flareon
    [InlineData(133, 83, 135)] // Thunder → Jolteon
    [InlineData(133, 84, 134)] // Water → Vaporeon
    [InlineData(44, 85, 45)] // Gloom: Leaf → Vileplume
    [InlineData(35, 81, 36)] // Clefairy: Moon → Clefable
    [InlineData(Pikachu, 82, null)] // the wrong stone
    public async Task StoneEvolution_FollowsTheUsedStone_AtLevelFive_AndCannotBeCancelled(
        int speciesId,
        int stoneId,
        int? expected
    )
    {
        var factory = BuildFactory();
        var setup = await factory.CreatePlayerSetupAsync(
            speciesId,
            5,
            Gen1Profile.Instance,
            new SeededRandomSource(1)
        );

        var outcome = await factory.ResolvePlayerEvolutionAsync(
            setup!.Player,
            new EvolutionContext.StoneUsed(stoneId),
            setup.AllMoves,
            Gen1Profile.Instance
        );

        Assert.Equal(expected, outcome?.NewForm.Id);
        Assert.NotEqual(true, outcome?.CanBeCancelled);
        Assert.NotEqual(false, outcome?.RevivesFainted);
    }

    [Fact]
    public async Task RunSetup_CarriesEveryStoneEdge_AndTheCatalogCarriesItsStone()
    {
        var setup = await BuildFactory()
            .CreatePlayerSetupAsync(1, 5, Gen1Profile.Instance, new SeededRandomSource(1));

        var stoneEdges = setup!.Evolutions.Where(e => e.Trigger == EvolutionTrigger.Stone).ToList();
        var stones = RewardCalculator.Stones(setup.AllItems);
        Assert.Equal(16, stoneEdges.Count);
        Assert.Equal(
            stoneEdges.Select(e => e.StoneItemId!.Value).Distinct().Order(),
            stones.Select(s => s.Id).Order()
        );
    }
}

/// <summary>Minimal <see cref="IDbContextFactory{TContext}"/> over a context ctor, for building an
/// <see cref="EncounterFactory"/> against the live databases (mirrors the helper in the seed-repro tests).</summary>
file sealed class LiveEvoDbContextFactory<TContext>(Func<TContext> create)
    : IDbContextFactory<TContext>
    where TContext : DbContext
{
    public TContext CreateDbContext() => create();
}
