using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;

namespace creaturegame.Tests.Unit;

/// <summary>
/// Unit tests for <see cref="LearnsetMoveSelector"/> — the gen-agnostic initial-moveset
/// picker. WeightedSmart is driven by a <see cref="SeededRandomSource"/> so its randomness
/// is reproducible.
/// </summary>
public class LearnsetMoveSelectorTests
{
    // --- Fixture helpers -----------------------------------------------------

    private static Attack Move(
        int id,
        string name,
        int power,
        DamageType type,
        DamageCategory cat = DamageCategory.Standard
    ) =>
        new(name, name)
        {
            Id = id,
            BaseDamage = power,
            DamageType = type,
            DamageCategory = cat,
        };

    private static PokemonLearnset Entry(int moveId, int level, int order = 0) =>
        new()
        {
            MoveId = moveId,
            LearnLevel = level,
            LearnOrder = order,
            Generation = 1,
        };

    private static PokemonLearnset MachineEntry(int moveId) =>
        new()
        {
            MoveId = moveId,
            LearnLevel = 0,
            Method = LearnMethod.Machine,
            Generation = 1,
        };

    private static IReadOnlyDictionary<int, Attack> Dict(params Attack[] moves) =>
        moves.ToDictionary(m => m.Id);

    // --- A move listed at several levels --------------------------------------

    [Theory]
    [InlineData(MoveSelectionStrategy.WeightedSmart)]
    [InlineData(MoveSelectionStrategy.TmEnhanced)]
    [InlineData(MoveSelectionStrategy.Optimal)]
    public void Learnset_AMoveListedTwice_CountsOnceFromItsLowestLevel(
        MoveSelectionStrategy strategy
    )
    {
        var moves = Dict(
            Move(1, "Bite", 60, DamageType.Normal),
            Move(2, "Leer", 0, DamageType.Normal),
            Move(3, "Dragon Rage", 40, DamageType.Dragon),
            Move(4, "Hydro Pump", 120, DamageType.Water),
            Move(5, "Hyper Beam", 150, DamageType.Normal)
        );
        PokemonLearnset[] once = [Entry(1, 1), Entry(2, 1), Entry(3, 1), Entry(4, 1), Entry(5, 52)];
        PokemonLearnset[] repeated = [Entry(1, 20), Entry(4, 41), .. once, Entry(3, 25)];

        IEnumerable<int> Pick(PokemonLearnset[] learnset) =>
            LearnsetMoveSelector
                .Select(
                    strategy,
                    learnset,
                    moves,
                    level: 60,
                    DamageType.Water,
                    DamageType.Flying,
                    new SeededRandomSource(7)
                )
                .Select(m => m.Id);

        Assert.Equal(Pick(once), Pick(repeated));
        Assert.Equal(4, Pick(repeated).Distinct().Count());
    }

    // --- GenerationDefault -----------------------------------------------------

    [Fact]
    public void Learnset_GenerationDefault_GivesMostRecentFourMovesAtLevel()
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Growl", 0, DamageType.Normal),
            Move(3, "Vine Whip", 45, DamageType.Grass),
            Move(4, "Poisonpowder", 0, DamageType.Poison),
            Move(5, "Razor Leaf", 55, DamageType.Grass),
            Move(6, "Growth", 0, DamageType.Normal)
        );
        var learnset = new[]
        {
            Entry(1, 1),
            Entry(2, 1),
            Entry(3, 13),
            Entry(4, 20),
            Entry(5, 27),
            Entry(6, 34),
        };

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.GenerationDefault,
            learnset,
            moves,
            level: 50,
            DamageType.Grass,
            DamageType.Poison,
            startingMoves: Gen1StartingMoveRules.Instance
        );

        // The 4 highest learn levels: 34, 27, 20, 13 — returned in ascending level order.
        Assert.Equal(new[] { 3, 4, 5, 6 }, result.Select(m => m.Id).ToArray());
    }

    [Fact]
    public void Learnset_GenerationDefault_ExcludesMovesAboveLevel()
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Vine Whip", 45, DamageType.Grass),
            Move(3, "Solar Beam", 120, DamageType.Grass)
        );
        var learnset = new[] { Entry(1, 1), Entry(2, 13), Entry(3, 48) };

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.GenerationDefault,
            learnset,
            moves,
            level: 20,
            DamageType.Grass,
            null,
            startingMoves: Gen1StartingMoveRules.Instance
        );

        Assert.DoesNotContain(result, m => m.Id == 3); // Solar Beam not yet learnable
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Learnset_GenerationDefault_WithoutARule_Throws_InsteadOfUsingGen1s() =>
        Assert.Throws<ArgumentNullException>(() =>
            LearnsetMoveSelector.Select(
                MoveSelectionStrategy.GenerationDefault,
                [Entry(1, 1)],
                Dict(Move(1, "Tackle", 40, DamageType.Normal)),
                level: 5,
                DamageType.Normal,
                null
            )
        );

    [Fact]
    public void Gen1Fill_FillsLevelOneMovesInListOrder_ThenPushesOutTheOldest()
    {
        PokemonLearnset[] learnset =
        [
            Entry(10, 1, order: 3),
            Entry(20, 1, order: 1),
            Entry(30, 1, order: 2),
            Entry(5, 9),
            Entry(6, 12),
            Entry(20, 15),
        ];

        IReadOnlyList<int> At(int level) =>
            Gen1StartingMoveRules.Instance.Fill(learnset, level, LearnsetMoveSelector.MaxMoves);

        Assert.Equal([20, 30, 10], At(1));
        Assert.Equal([20, 30, 10, 5], At(9));
        Assert.Equal([30, 10, 5, 6], At(12));
        Assert.Equal([10, 5, 6, 20], At(15)); // a pushed-out move comes back at its later level
    }

    [Fact]
    public void Gen1Fill_SkipsAMoveItAlreadyHolds()
    {
        PokemonLearnset[] learnset = [Entry(1, 1, order: 1), Entry(2, 1, order: 2), Entry(1, 7)];

        Assert.Equal(
            [1, 2],
            Gen1StartingMoveRules.Instance.Fill(learnset, 7, LearnsetMoveSelector.MaxMoves)
        );
    }

    // --- Fewer than four candidates -----------------------------------------

    [Fact]
    public void Learnset_FewerThanFourCandidates_ReturnsAll()
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Growl", 0, DamageType.Normal),
            Move(3, "Vine Whip", 45, DamageType.Grass)
        );
        var learnset = new[] { Entry(1, 1), Entry(2, 1), Entry(3, 13) };

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.WeightedSmart,
            learnset,
            moves,
            level: 50,
            DamageType.Grass,
            null,
            new SeededRandomSource(1)
        );

        Assert.Equal(3, result.Count);
        Assert.Equal(new[] { 1, 2, 3 }, result.Select(m => m.Id).ToArray());
    }

    [Fact]
    public void Learnset_IgnoresLearnsetMovesMissingFromMoveTable()
    {
        var moves = Dict(Move(1, "Tackle", 40, DamageType.Normal));
        var learnset = new[] { Entry(1, 1), Entry(999, 5) }; // 999 not in the move table

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.GenerationDefault,
            learnset,
            moves,
            level: 50,
            DamageType.Normal,
            null,
            startingMoves: Gen1StartingMoveRules.Instance
        );

        Assert.Equal(new[] { 1 }, result.Select(m => m.Id).ToArray());
    }

    // --- WeightedSmart -------------------------------------------------------

    [Fact]
    public void Learnset_WeightedSmart_AlwaysIncludesADamagingMove()
    {
        // One attack among many status moves; the result must never be all-status.
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Growl", 0, DamageType.Normal),
            Move(3, "Tail Whip", 0, DamageType.Normal),
            Move(4, "Leer", 0, DamageType.Normal),
            Move(5, "Poisonpowder", 0, DamageType.Poison),
            Move(6, "String Shot", 0, DamageType.Bug)
        );
        var learnset = new[]
        {
            Entry(1, 5),
            Entry(2, 1),
            Entry(3, 1),
            Entry(4, 9),
            Entry(5, 13),
            Entry(6, 17),
        };

        for (int seed = 0; seed < 50; seed++)
        {
            var result = LearnsetMoveSelector.Select(
                MoveSelectionStrategy.WeightedSmart,
                learnset,
                moves,
                level: 50,
                DamageType.Normal,
                null,
                new SeededRandomSource(seed)
            );

            Assert.Equal(4, result.Count);
            Assert.Contains(result, m => m.BaseDamage > 0);
        }
    }

    [Fact]
    public void Learnset_WeightedSmart_SameSeed_PicksSameMoveset()
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Ember", 40, DamageType.Fire),
            Move(3, "Scratch", 40, DamageType.Normal),
            Move(4, "Growl", 0, DamageType.Normal),
            Move(5, "Leer", 0, DamageType.Normal),
            Move(6, "Flamethrower", 95, DamageType.Fire)
        );
        var learnset = new[]
        {
            Entry(1, 1),
            Entry(2, 9),
            Entry(3, 1),
            Entry(4, 5),
            Entry(5, 13),
            Entry(6, 38),
        };

        var a = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.WeightedSmart,
            learnset,
            moves,
            50,
            DamageType.Fire,
            null,
            new SeededRandomSource(42)
        );
        var b = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.WeightedSmart,
            learnset,
            moves,
            50,
            DamageType.Fire,
            null,
            new SeededRandomSource(42)
        );

        Assert.Equal(a.Select(m => m.Id), b.Select(m => m.Id));
    }

    [Fact]
    public void Learnset_WeightedSmart_FavorsStabAndPower_OverManyTrials()
    {
        // A: the guaranteed strong STAB attack (always force-picked, excluded from the contest).
        // B: a decent STAB attack; C: a weak off-type attack. B should be chosen far more
        // often than C across the random fill slots.
        var moves = Dict(
            Move(1, "Fire Blast", 120, DamageType.Fire), // A — guaranteed
            Move(2, "Ember", 40, DamageType.Fire), // B — decent STAB
            Move(3, "Gust", 10, DamageType.Flying), // C — weak off-type
            Move(4, "Growl", 0, DamageType.Normal),
            Move(5, "Leer", 0, DamageType.Normal),
            Move(6, "Tail Whip", 0, DamageType.Normal)
        );
        var learnset = new[]
        {
            Entry(1, 38),
            Entry(2, 9),
            Entry(3, 5),
            Entry(4, 1),
            Entry(5, 13),
            Entry(6, 17),
        };

        int countB = 0,
            countC = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            var result = LearnsetMoveSelector.Select(
                MoveSelectionStrategy.WeightedSmart,
                learnset,
                moves,
                level: 50,
                DamageType.Fire,
                null,
                new SeededRandomSource(seed)
            );
            if (result.Any(m => m.Id == 2))
                countB++;
            if (result.Any(m => m.Id == 3))
                countC++;
        }

        Assert.True(
            countB > countC,
            $"Expected the decent STAB move (B={countB}) to be picked more often than the weak off-type move (C={countC})."
        );
    }

    // --- SelectWithFallback --------------------------------------------------

    [Fact]
    public void Learnset_SelectWithFallback_NoLearnset_ReturnsFourRandomFromPool()
    {
        var pool = new[]
        {
            Move(1, "A", 40, DamageType.Normal),
            Move(2, "B", 40, DamageType.Fire),
            Move(3, "C", 0, DamageType.Normal),
            Move(4, "D", 40, DamageType.Water),
            Move(5, "E", 40, DamageType.Grass),
        };

        var result = LearnsetMoveSelector.SelectWithFallback(
            MoveSelectionStrategy.GenerationDefault,
            Array.Empty<PokemonLearnset>(),
            pool,
            level: 50,
            DamageType.Normal,
            null,
            machineFloor: null,
            Gen1StartingMoveRules.Instance,
            rng: new SeededRandomSource(1)
        );

        Assert.Equal(4, result.Count);
        Assert.All(result, m => Assert.Contains(m, pool));
    }

    // --- Optimal / TmEnhanced (strong tiers) --------------------------------

    [Fact]
    public void Learnset_Optimal_PicksBestLegalMoves_ExcludingNotYetLearnedAndUnlearnable()
    {
        // Optimal ranks the species- and level-legal pool: a level-up row only counts once the creature has
        // reached its learn level, and a move the species can't learn never appears (a Scyther can never roll
        // Hydro Pump; an L5 Bulbasaur can't yet have a move it learns at 48).
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Vine Whip", 45, DamageType.Grass), // learned at 48, above the creature's level
            Move(3, "Razor Leaf", 55, DamageType.Grass), // a TM/HM (machine) move
            Move(9, "Hydro Pump", 110, DamageType.Water) // in the pool but NOT in the learnset → illegal
        );
        var learnset = new[] { Entry(1, 1), Entry(2, 48), MachineEntry(3) };

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.Optimal,
            learnset,
            moves,
            level: 5,
            DamageType.Grass,
            null
        );

        // Razor Leaf (machine, no floor wired) 82.5 and Tackle 40; Vine Whip is gated by level, Hydro Pump unlearnable.
        Assert.Equal(new[] { 3, 1 }, result.Select(m => m.Id).ToArray());
    }

    [Fact]
    public void Learnset_TmEnhanced_PicksBestLegalMoves_ExcludingNotYetLearnedAndUnlearnable()
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Solar Beam", 120, DamageType.Grass), // learned at 48, above the creature's level
            Move(3, "Razor Leaf", 55, DamageType.Grass), // a TM/HM (machine) move
            Move(9, "Hydro Pump", 110, DamageType.Water) // in the pool but NOT in the learnset → illegal
        );
        var learnset = new[] { Entry(1, 1), Entry(2, 48), MachineEntry(3) };

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.TmEnhanced,
            learnset,
            moves,
            level: 10,
            DamageType.Grass,
            null
        );

        Assert.Equal(new[] { 3, 1 }, result.Select(m => m.Id).ToArray());
    }

    [Theory]
    [InlineData(MoveSelectionStrategy.TmEnhanced)]
    [InlineData(MoveSelectionStrategy.Optimal)]
    public void Learnset_StrongTiers_LevelUpMove_BecomesLegalAtItsLearnLevel(
        MoveSelectionStrategy strategy
    )
    {
        // The Psyduck regression: Hydro Pump is a level-up row at 52, so an L10 Psyduck must not roll it but an
        // L52 one may.
        var moves = Dict(
            Move(1, "Scratch", 40, DamageType.Normal),
            Move(56, "Hydro Pump", 120, DamageType.Water)
        );
        var learnset = new[] { Entry(1, 1), Entry(56, 52) };

        var atTen = LearnsetMoveSelector.Select(
            strategy,
            learnset,
            moves,
            10,
            DamageType.Water,
            null
        );
        var atFiftyTwo = LearnsetMoveSelector.Select(
            strategy,
            learnset,
            moves,
            52,
            DamageType.Water,
            null
        );

        Assert.DoesNotContain(atTen, m => m.Id == 56);
        Assert.Contains(atFiftyTwo, m => m.Id == 56);
    }

    [Theory]
    [InlineData(MoveSelectionStrategy.TmEnhanced)]
    [InlineData(MoveSelectionStrategy.Optimal)]
    public void Learnset_StrongTiers_MachineMove_RespectsItsFloor(MoveSelectionStrategy strategy)
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(3, "Earthquake", 100, DamageType.Ground)
        );
        var learnset = new[] { Entry(1, 1), MachineEntry(3) };
        int Floor(Attack m) => m.Id == 3 ? 40 : 0;

        var below = LearnsetMoveSelector.Select(
            strategy,
            learnset,
            moves,
            39,
            DamageType.Normal,
            null,
            machineFloor: Floor
        );
        var atFloor = LearnsetMoveSelector.Select(
            strategy,
            learnset,
            moves,
            40,
            DamageType.Normal,
            null,
            machineFloor: Floor
        );

        Assert.DoesNotContain(below, m => m.Id == 3);
        Assert.Contains(atFloor, m => m.Id == 3);
    }

    [Fact]
    public void Learnset_Optimal_AndTmEnhanced_AgreeOnTheSameSpecies()
    {
        // Boss (Optimal) and Strong (TmEnhanced) share one legal pool — there is only one legitimate "best
        // legal kit" for a species, so the two tiers must compute the identical moveset from it. Boss's edge
        // over Strong lives in the other EnemyTierSpec levers (DVs/level/BST), never a wider move pool.
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Solar Beam", 120, DamageType.Grass),
            Move(3, "Razor Leaf", 55, DamageType.Grass),
            Move(9, "Hydro Pump", 110, DamageType.Water) // illegal for this species
        );
        var learnset = new[] { Entry(1, 1), Entry(2, 48), Entry(3, 0) };

        var optimal = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.Optimal,
            learnset,
            moves,
            level: 10,
            DamageType.Grass,
            null
        );
        var tmEnhanced = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.TmEnhanced,
            learnset,
            moves,
            level: 10,
            DamageType.Grass,
            null
        );

        Assert.Equal(tmEnhanced.Select(m => m.Id), optimal.Select(m => m.Id));
    }

    [Fact]
    public void Learnset_MaxMoves_CapsTheMovesetSize()
    {
        var moves = Dict(
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(3, "Hydro Pump", 110, DamageType.Water),
            Move(4, "Surf", 95, DamageType.Water),
            Move(5, "Growl", 0, DamageType.Normal)
        );
        var learnset = new[] { Entry(1, 0), Entry(3, 0), Entry(4, 0), Entry(5, 0) };

        var result = LearnsetMoveSelector.Select(
            MoveSelectionStrategy.Optimal,
            learnset,
            moves,
            level: 50,
            DamageType.Water,
            null,
            maxMoves: 2
        );

        Assert.Equal(new[] { 3, 4 }, result.Select(m => m.Id).ToArray()); // the two strongest only
    }

    [Fact]
    public void Learnset_SelectWithFallback_WithLearnset_UsesLearnsetNotFallback()
    {
        var pool = new[]
        {
            Move(1, "Tackle", 40, DamageType.Normal),
            Move(2, "Vine Whip", 45, DamageType.Grass),
            Move(9, "Hydro Pump", 110, DamageType.Water), // in the pool but NOT learnable
        };
        var learnset = new[] { Entry(1, 1), Entry(2, 13) };

        var result = LearnsetMoveSelector.SelectWithFallback(
            MoveSelectionStrategy.GenerationDefault,
            learnset,
            pool,
            level: 50,
            DamageType.Grass,
            null,
            machineFloor: null,
            Gen1StartingMoveRules.Instance,
            rng: new SeededRandomSource(1)
        );

        Assert.Equal(new[] { 1, 2 }, result.Select(m => m.Id).OrderBy(x => x).ToArray());
        Assert.DoesNotContain(result, m => m.Id == 9); // fallback (which could include it) was not used
    }
}
