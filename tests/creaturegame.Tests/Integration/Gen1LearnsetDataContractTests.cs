using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration;

/// <summary>Pins the level-up learnsets in the live <c>pokemon.db</c> against pokered (<c>DATA_IMPORT.md</c> §4.6).</summary>
public class Gen1LearnsetDataContractTests
{
    private static ILookup<int, PokemonLearnset> LoadRows()
    {
        using var ctx = new PokemonDbContext();
        return ctx
            .Learnsets.AsNoTracking()
            .Where(l => l.Generation == 1)
            .ToLookup(l => l.SpeciesId);
    }

    private static Dictionary<int, Attack> LoadMoves()
    {
        using var ctx = new MovesDbContext();
        return ctx.Moves.AsNoTracking().ToDictionary(m => m.Id);
    }

    [Fact]
    public void EveryLevelUpMoveMatchesPokered()
    {
        var rows = LoadRows();
        var moves = LoadMoves();
        var mismatches = new List<string>();

        foreach (var (id, name, expected) in PokeredGen1Learnsets.All)
        {
            var want = expected.Split(", ", StringSplitOptions.RemoveEmptyEntries).Order();
            var got = rows[id]
                .Where(l => l.Method == LearnMethod.LevelUp)
                .Select(l => $"{l.LearnLevel} {moves[l.MoveId].Name}")
                .Order()
                .ToList();
            if (!want.SequenceEqual(got))
                mismatches.Add($"#{id} {name}: expected {expected}, got {string.Join(", ", got)}");
        }

        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        Assert.Equal(151, PokeredGen1Learnsets.All.Count);
    }

    [Fact]
    public void EveryStartingMovesetMatchesPokeredsWriteMonMoves()
    {
        var rows = LoadRows();
        var moves = LoadMoves();
        var mismatches = new List<string>();

        foreach (var (id, name, listed) in PokeredGen1Learnsets.All)
            for (int level = 1; level <= 100; level++)
            {
                var want = WriteMonMoves(listed, level);
                var got = StartingMoves(rows[id], moves, level);
                if (!want.SequenceEqual(got))
                    mismatches.Add(
                        $"#{id} {name} at {level}: expected {string.Join(", ", want)}, got {string.Join(", ", got)}"
                    );
            }

        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    [Theory]
    [InlineData(45, 17, "acid, petal-dance, poison-powder, stun-spore")] // Vileplume
    [InlineData(45, 19, "petal-dance, poison-powder, stun-spore, sleep-powder")]
    [InlineData(20, 34, "tail-whip, quick-attack, hyper-fang, focus-energy")] // Raticate
    public void AStartingMovesetFollowsTheListOrder(int speciesId, int level, string expected) =>
        Assert.Equal(
            expected.Split(", "),
            StartingMoves(LoadRows()[speciesId], LoadMoves(), level)
        );

    private static List<string?> StartingMoves(
        IEnumerable<PokemonLearnset> rows,
        Dictionary<int, Attack> moves,
        int level
    ) =>
        [
            .. LearnsetMoveSelector
                .Select(
                    MoveSelectionStrategy.GenerationDefault,
                    [.. rows],
                    moves,
                    level,
                    DamageType.Normal,
                    null,
                    startingMoves: Gen1StartingMoveRules.Instance
                )
                .Select(m => m.Name),
        ];

    // The reference: pokered's routine over pokered's own list.
    private static string[] WriteMonMoves(string listed, int level)
    {
        var slots = new string?[4];
        foreach (var entry in listed.Split(", ").Select(e => e.Split(' ')))
        {
            if (int.Parse(entry[0]) > level)
                break;
            if (slots.Contains(entry[1]))
                continue;
            int free = Array.IndexOf(slots, null);
            if (free < 0)
            {
                Array.Copy(slots, 1, slots, 0, 3);
                free = 3;
            }
            slots[free] = entry[1];
        }
        return [.. slots.OfType<string>()];
    }

    [Theory]
    [InlineData(12, 93, 12)] // Butterfree: Confusion
    [InlineData(130, 44, 20)] // Gyarados: Bite
    public void ARepeatedMoveKeepsBothLevels(int speciesId, int moveId, int laterLevel) =>
        Assert.Equal(
            [1, laterLevel],
            LoadRows()[speciesId].Where(l => l.MoveId == moveId).Select(l => l.LearnLevel).Order()
        );

    [Theory]
    [InlineData(MoveSelectionStrategy.WeightedSmart)]
    [InlineData(MoveSelectionStrategy.TmEnhanced)]
    [InlineData(MoveSelectionStrategy.Optimal)]
    public void RepeatedMovesChangeNoEnemyStrategysPick(MoveSelectionStrategy strategy)
    {
        var moves = LoadMoves();
        using var ctx = new PokemonDbContext();
        var species = ctx.Species.AsNoTracking().ToDictionary(s => s.Id);
        bool withMachines =
            strategy is MoveSelectionStrategy.TmEnhanced or MoveSelectionStrategy.Optimal;

        foreach (var group in LoadRows())
        {
            var all = group.Where(l => withMachines || l.Method == LearnMethod.LevelUp).ToList();
            var lowestOnly = all.Where(l =>
                    all.All(o => o.MoveId != l.MoveId || o.LearnLevel >= l.LearnLevel)
                )
                .ToList();

            for (int level = 5; level <= 100; level += 5)
            {
                List<int> Pick(List<PokemonLearnset> rows) =>
                    LearnsetMoveSelector
                        .Select(
                            strategy,
                            rows,
                            moves,
                            level,
                            species[group.Key].Type1,
                            species[group.Key].Type2,
                            new SeededRandomSource(level)
                        )
                        .Select(m => m.Id)
                        .ToList();

                var picked = Pick(all);
                Assert.Equal(Pick(lowestOnly), picked);
                Assert.Equal(picked.Distinct(), picked);
            }
        }
    }
}
