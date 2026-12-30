using creaturegame.DB;
using PokeApiConnector.PokeAPI;

namespace creaturegame.Tests.Unit;

/// <summary>
/// Unit tests for the importer's Gen 1 learnset extraction. Pure mapping over a built
/// DTO fixture — no network, no database.
/// </summary>
public class LearnsetImportTests
{
    // Builds a move entry the way PokeAPI shapes it: a move URL + per-version-group details.
    private static PokeApiMoveEntry MoveEntry(
        int moveId,
        params (int level, string method, string versionGroup)[] details
    ) =>
        new()
        {
            Move = new NamedApiResource
            {
                Name = $"move-{moveId}",
                Url = $"https://pokeapi.co/api/v2/move/{moveId}/",
            },
            VersionGroupDetails = details
                .Select(d => new MoveVersionGroupDetail
                {
                    LevelLearnedAt = d.level,
                    MoveLearnMethod = new NamedApiResource { Name = d.method },
                    VersionGroup = new NamedApiResource { Name = d.versionGroup },
                })
                .ToList(),
        };

    [Fact]
    public void ExtractLearnset_KeepsRedBlueLevelUpAndMachine_ExcludesOtherVersionGroups()
    {
        var pokemon = new PokeApiPokemon
        {
            Id = 1,
            Moves =
            [
                MoveEntry(33, (1, "level-up", "red-blue")), // ✓ Tackle (level-up)
                MoveEntry(22, (13, "level-up", "red-blue")), // ✓ Vine Whip (level-up)
                MoveEntry(75, (0, "machine", "red-blue")), // ✓ TM, now kept as Machine
                MoveEntry(76, (1, "level-up", "yellow")), // ✗ wrong version group
                MoveEntry(14, (20, "level-up", "gold-silver")), // ✗ Gen 2 version group
            ],
        };

        var result = LearnsetMapper.ExtractLearnset(pokemon, 1);

        Assert.Equal(3, result.Count);
        Assert.Contains((33, 1, LearnMethod.LevelUp, 0), result);
        Assert.Contains((22, 13, LearnMethod.LevelUp, 0), result);
        Assert.Contains((75, 0, LearnMethod.Machine, 0), result);
    }

    [Fact]
    public void ExtractLearnset_KeepsEveryLevelOfARepeatedMove()
    {
        var pokemon = new PokeApiPokemon
        {
            Id = 1,
            Moves = [MoveEntry(33, (7, "level-up", "red-blue"), (1, "level-up", "red-blue"))],
        };

        var result = LearnsetMapper.ExtractLearnset(pokemon, 1);

        Assert.Equal([(33, 1, LearnMethod.LevelUp, 0), (33, 7, LearnMethod.LevelUp, 0)], result);
    }

    [Fact]
    public void ExtractLearnset_KeepsTheListOrderOfLevelOneMoves()
    {
        var listedSecond = MoveEntry(33, (1, "level-up", "red-blue"), (7, "level-up", "red-blue"));
        listedSecond.VersionGroupDetails![0].Order = 2;
        var listedFirst = MoveEntry(45, (1, "level-up", "red-blue"));
        listedFirst.VersionGroupDetails![0].Order = 1;

        var result = LearnsetMapper.ExtractLearnset(
            new PokeApiPokemon { Id = 1, Moves = [listedSecond, listedFirst] },
            1
        );

        Assert.Equal(
            [
                (33, 1, LearnMethod.LevelUp, 2),
                (45, 1, LearnMethod.LevelUp, 1),
                (33, 7, LearnMethod.LevelUp, 0),
            ],
            result
        );
    }

    [Fact]
    public void ExtractLearnset_MoveLearnableBothWays_KeptAsLevelUp()
    {
        // A move that is both a level-up move and a TM is already in the level-up pool, so it is emitted once,
        // as LevelUp — never duplicated as a separate Machine row.
        var pokemon = new PokeApiPokemon
        {
            Id = 1,
            Moves = [MoveEntry(34, (20, "level-up", "red-blue"), (0, "machine", "red-blue"))],
        };

        var result = LearnsetMapper.ExtractLearnset(pokemon, 1);

        Assert.Equal((34, 20, LearnMethod.LevelUp, 0), Assert.Single(result));
    }

    [Fact]
    public void ExtractLearnset_SkipsMovesOutsideGen1IdRange()
    {
        var pokemon = new PokeApiPokemon
        {
            Id = 1,
            Moves =
            [
                MoveEntry(33, (1, "level-up", "red-blue")), // ✓ in range
                MoveEntry(200, (1, "level-up", "red-blue")), // ✗ id > 165
                MoveEntry(201, (0, "machine", "red-blue")), // ✗ id > 165 (machine too)
            ],
        };

        var result = LearnsetMapper.ExtractLearnset(pokemon, 1);

        Assert.Equal((33, 1, LearnMethod.LevelUp, 0), Assert.Single(result));
    }

    [Fact]
    public void ExtractLearnset_OrdersLevelUpBeforeMachine_ThenByLevelThenId()
    {
        var pokemon = new PokeApiPokemon
        {
            Id = 1,
            Moves =
            [
                MoveEntry(85, (0, "machine", "red-blue")), // machine — sorts last
                MoveEntry(45, (1, "level-up", "red-blue")),
                MoveEntry(33, (1, "level-up", "red-blue")),
                MoveEntry(22, (13, "level-up", "red-blue")),
            ],
        };

        var result = LearnsetMapper.ExtractLearnset(pokemon, 1);

        Assert.Equal(
            [
                (33, 1, LearnMethod.LevelUp, 0),
                (45, 1, LearnMethod.LevelUp, 0),
                (22, 13, LearnMethod.LevelUp, 0),
                (85, 0, LearnMethod.Machine, 0),
            ],
            result
        );
    }

    [Fact]
    public void ExtractLearnset_HandlesNullMovesArray()
    {
        var result = LearnsetMapper.ExtractLearnset(new PokeApiPokemon { Id = 1, Moves = null }, 1);
        Assert.Empty(result);
    }

    [Fact]
    public void ExtractLearnset_ForAGenerationWithoutAnImportScope_Throws_InsteadOfReadingGen1()
    {
        // A red-blue move must NOT come back as generation 2's learnset — the version group is scope data, not a constant.
        var pokemon = new PokeApiPokemon
        {
            Id = 1,
            Moves = [MoveEntry(22, (7, "level-up", "red-blue"))],
        };

        Assert.Throws<NotSupportedException>(() => LearnsetMapper.ExtractLearnset(pokemon, 2));
    }
}
