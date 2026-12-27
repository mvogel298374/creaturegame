using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Web.Battle;
using creaturegame.Web.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// Proves the web composition root's per-run seed actually makes a run reproducible: the same seed, threaded
/// through <see cref="EncounterFactory"/> the way <c>GameController</c>/<c>GameSessionManager</c> do, must
/// reproduce identical creature *construction* — DVs (<see cref="IStatCalculator"/>), the picked species and
/// level, and the selected moveset. This is the wiring guard for Architecture Review #3: the seams were
/// already seedable; the leak was the run layer defaulting them to the global RNG.
/// <para>Runs against the live databases (the real production path), so it requires them populated — run
/// <c>PokeApiConnector</c> on a fresh checkout.</para>
/// </summary>
public class RunSeedReproducibilityTests
{
    private static EncounterFactory BuildFactory() =>
        new(
            new LiveDbContextFactory<PokemonDbContext>(() => new PokemonDbContext()),
            new LiveDbContextFactory<MovesDbContext>(() => new MovesDbContext()),
            new LiveDbContextFactory<ItemsDbContext>(() => new ItemsDbContext())
        );

    private const int Bulbasaur = 1;

    [Fact]
    public async Task SameSeed_BuildsIdenticalPlayer()
    {
        var factory = BuildFactory();

        var a = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            new SeededRandomSource(42)
        );
        var b = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            new SeededRandomSource(42)
        );

        Assert.NotNull(a);
        Assert.NotNull(b);
        AssertSameCreature(a!.Player, b!.Player);
    }

    [Fact]
    public async Task Start_RollsTheTrainerFromTheSeed_WithoutMovingTheRunsOtherRolls()
    {
        const int seed = 42;
        var factory = BuildFactory();
        var manager = new GameSessionManager(hubContext: null!, factory);
        var result = await new GameController(manager, factory).Start(
            new StartGameRequest(Bulbasaur, Level: 50, Seed: seed, Mode: "Sandbox")
        );
        var body = Assert.IsType<OkObjectResult>(result).Value!;
        var gameId = (string)body.GetType().GetProperty("gameId")!.GetValue(body)!;
        var session = manager.PendingSessionFor(gameId)!;

        var untouched = new SeededRandomSource(seed);
        var setup = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            untouched
        );

        Assert.Equal(RunTrainer.For(Gen1Profile.Instance, seed), session.Overview.Trainer);
        Assert.Equal(151, session.Overview.Species.Select(s => s.Id).Distinct().Count());
        AssertSameCreature(setup!.Player, session.Player);
        Assert.Equal(
            setup.PlayableBiomes.Select(b => b.Id),
            session.PlayableBiomes.Select(b => b.Id)
        );
        Assert.Equal(
            Enumerable.Range(0, 10).Select(_ => untouched.Next(1_000_000)).ToList(),
            Enumerable.Range(0, 10).Select(_ => session.Rng.Next(1_000_000)).ToList()
        );
    }

    [Fact]
    public async Task CreatePlayerSetup_SeedsTheRunBagFromACuratedStartingLoadout()
    {
        var setup = await BuildFactory()
            .CreatePlayerSetupAsync(Bulbasaur, 50, Gen1Profile.Instance, new SeededRandomSource(1));

        Assert.NotNull(setup);
        Assert.NotEmpty(setup!.AllItems);
        // The Run Economy starting bag is a curated modest loadout (EncounterFactory.BuildStartingBag), not
        // the whole catalog — the run's reward drops/Treasure/Mystery grow it from here.
        var expected = EncounterFactory.BuildStartingBag(setup.AllItems);
        Assert.All(setup.AllItems, i => Assert.Equal(expected.Count(i.Id), setup.Bag.Count(i.Id)));
        Assert.True(setup.Bag.Entries.Values.Sum() > 0); // the bag isn't empty
    }

    [Fact]
    public async Task CreatePlayerSetup_SeedsAnEmptyWallet()
    {
        var setup = await BuildFactory()
            .CreatePlayerSetupAsync(Bulbasaur, 50, Gen1Profile.Instance, new SeededRandomSource(1));

        Assert.NotNull(setup);
        Assert.Equal(0, setup!.Wallet.Balance);
    }

    [Fact]
    public async Task SameSeed_BuildsIdenticalEnemy()
    {
        var factory = BuildFactory();
        // A fixed player drives the enemy's BST/level scaling; build it once and reuse for both encounters.
        var setup = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            new SeededRandomSource(7)
        );
        Assert.NotNull(setup);

        var e1 = await factory.CreateEnemyAsync(
            setup!.Player,
            setup.AllMoves,
            Gen1Profile.Instance,
            new SeededRandomSource(1234)
        );
        var e2 = await factory.CreateEnemyAsync(
            setup.Player,
            setup.AllMoves,
            Gen1Profile.Instance,
            new SeededRandomSource(1234)
        );

        Assert.Equal(e1.SpeciesId, e2.SpeciesId); // same species pick (PickByBst)
        Assert.Equal(e1.Level, e2.Level); // same level (ScaleWildLevel)
        AssertSameCreature(e1, e2);

        // Depth > 0 takes a distinct RNG-draw path: ScaleTargetBst shifts targetBst, changing the candidate
        // set PickByBst indexes into, and ScaleWildLevel lifts the band. It must still be seed-reproducible.
        var d1 = await factory.CreateEnemyAsync(
            setup.Player,
            setup.AllMoves,
            Gen1Profile.Instance,
            new SeededRandomSource(1234),
            depth: 5
        );
        var d2 = await factory.CreateEnemyAsync(
            setup.Player,
            setup.AllMoves,
            Gen1Profile.Instance,
            new SeededRandomSource(1234),
            depth: 5
        );
        Assert.Equal(d1.SpeciesId, d2.SpeciesId);
        Assert.Equal(d1.Level, d2.Level);
        AssertSameCreature(d1, d2);
    }

    [Fact]
    public async Task CreateEnemy_DrawsOnlyFromWildAvailableSpecies()
    {
        // Pins the Phase 1 Wild filter: enemies never come from non-wild species (legendaries/statics/gifts/
        // fossils). Without the filter, in-band non-wild species (fossils, Eeveelutions, Hitmons, …) would
        // surface — this would catch a regression that the determinism test alone (full-dex fallback stays
        // deterministic too) would not.
        var factory = BuildFactory();
        var setup = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            new SeededRandomSource(3)
        );
        Assert.NotNull(setup);

        await using var ctx = new PokemonDbContext();
        var wild = ctx
            .GameAvailability.AsNoTracking()
            .Where(a => a.AvailabilityType == "Wild")
            .Select(a => a.SpeciesId)
            .Distinct()
            .ToHashSet();
        Assert.NotEmpty(wild); // guard: the live DB carries availability data, so the filter is exercised

        for (int i = 0; i < 100; i++)
        {
            var enemy = await factory.CreateEnemyAsync(
                setup!.Player,
                setup.AllMoves,
                Gen1Profile.Instance,
                new SeededRandomSource(i)
            );
            Assert.Contains(enemy.SpeciesId, wild);
        }
    }

    [Fact]
    public async Task SameSeed_BuildsIdenticalEnemy_AcrossStrengthTiers()
    {
        // The non-default tiers take distinct RNG-draw paths — e.g. Boss rolls no DVs (Perfect) and picks an
        // Optimal moveset deterministically, so it consumes a different stream than Medium. Each must still be
        // fully reproducible from a seed (the 2b stream-shift pin).
        var factory = BuildFactory();
        var setup = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            new SeededRandomSource(7)
        );
        Assert.NotNull(setup);

        foreach (
            var tier in new[] { EnemyArchetypes.Weak, EnemyArchetypes.Strong, EnemyArchetypes.Boss }
        )
        {
            var a = await factory.CreateEnemyAsync(
                setup!.Player,
                setup.AllMoves,
                Gen1Profile.Instance,
                new SeededRandomSource(55),
                depth: 3,
                archetype: tier
            );
            var b = await factory.CreateEnemyAsync(
                setup.Player,
                setup.AllMoves,
                Gen1Profile.Instance,
                new SeededRandomSource(55),
                depth: 3,
                archetype: tier
            );
            Assert.Equal(a.SpeciesId, b.SpeciesId);
            Assert.Equal(a.Level, b.Level);
            AssertSameCreature(a, b);

            // End-to-end MoveCount wiring (spec.MoveCount → BuildCreature → SelectWithFallback maxMoves):
            // Weak caps at 3, the others at 4. Catches a regression where the cap is dropped on the way through.
            int cap = tier == EnemyArchetypes.Weak ? 3 : 4;
            Assert.InRange(a.MoveSet.Count, 1, cap);
        }
    }

    [Fact]
    public async Task Boss_MovesetMatchesTmEnhancedOnTheSameLegalPool()
    {
        // The regression this guards: MoveSelectionStrategy.Optimal used to rank the *entire* move pool with
        // no legality filter (e.g. a Boss Scyther could roll Hydro Pump). Fixed 2026-09-27 — Optimal now shares
        // TmEnhanced's species-legal pool (ENCOUNTER_DESIGN.md §3.5), so the two must compute the identical
        // moveset for a species. Recompute TmEnhanced's expected set independently against the live DB's real
        // learnset rows and assert an *exact* match — not just "every move happens to be legal" — so a
        // regression in which learn methods CreateEnemyAsync loads for Optimal (EncounterFactory.cs's
        // allowedMethods, ENCOUNTER_DESIGN.md §3.6's "two places change together" hazard) is actually caught,
        // not silently tolerated by a weaker "is it legal" check.
        var factory = BuildFactory();
        var setup = await factory.CreatePlayerSetupAsync(
            Bulbasaur,
            50,
            Gen1Profile.Instance,
            new SeededRandomSource(11)
        );
        Assert.NotNull(setup);

        await using var ctx = new PokemonDbContext();
        var movesById = setup!.AllMoves.ToDictionary(m => m.Id);

        for (int i = 0; i < 30; i++)
        {
            var boss = await factory.CreateEnemyAsync(
                setup.Player,
                setup.AllMoves,
                Gen1Profile.Instance,
                new SeededRandomSource(i),
                depth: i % 6,
                archetype: EnemyArchetypes.Boss
            );

            var learnset = ctx
                .Learnsets.AsNoTracking()
                .Where(l =>
                    l.SpeciesId == boss.SpeciesId
                    && l.Generation == 1
                    && (l.Method == LearnMethod.LevelUp || l.Method == LearnMethod.Machine)
                )
                .ToList();

            var expected = LearnsetMoveSelector.Select(
                MoveSelectionStrategy.TmEnhanced,
                learnset,
                movesById,
                boss.Level,
                boss.Type1 ?? DamageType.Normal,
                boss.Type2,
                machineFloor: EncounterFactory.MachineFloorOrThrow
            );

            Assert.Equal(expected.Select(m => m.Id), boss.MoveSet.Select(m => m.Base.Id));
        }
    }

    private static void AssertSameCreature(Creature x, Creature y)
    {
        Assert.Equal(x.SpeciesId, y.SpeciesId);
        Assert.Equal(x.Level, y.Level);
        // DVs come from the seeded IStatCalculator — the part that was previously unseeded at the run layer.
        Assert.Equal(
            (x.DvHP, x.DvAttack, x.DvDefense, x.DvSpecial, x.DvSpeed),
            (y.DvHP, y.DvAttack, y.DvDefense, y.DvSpecial, y.DvSpeed)
        );
        // Moveset (ids, in order) — the seeded WeightedSmart / fallback selection.
        Assert.Equal(
            x.MoveSet.Select(m => m.Base.Id).ToArray(),
            y.MoveSet.Select(m => m.Base.Id).ToArray()
        );
    }
}

/// <summary>
/// Minimal <see cref="IDbContextFactory{TContext}"/> over a context constructor, so an
/// <see cref="EncounterFactory"/> can be built in tests against the live databases (the parameterless
/// context ctors resolve them). <c>CreateDbContextAsync</c> uses the interface's default implementation.
/// </summary>
file sealed class LiveDbContextFactory<TContext>(Func<TContext> create)
    : IDbContextFactory<TContext>
    where TContext : DbContext
{
    public TContext CreateDbContext() => create();
}
