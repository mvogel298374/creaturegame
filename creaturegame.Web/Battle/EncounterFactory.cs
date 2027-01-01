using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Items;
using Microsoft.EntityFrameworkCore;
using static creaturegame.Creatures.EncounterSelector;

namespace creaturegame.Web.Battle;

/// <summary>
/// Builds creatures from the databases for a run: the player once at the start, and a fresh wild enemy
/// scaled to the player before each encounter. Centralises the species/learnset/move queries and the
/// move-selection strategy so both the initial setup (<see cref="GameController"/>) and the chain loop
/// (<see cref="RunDirector"/> via <see cref="GameSessionManager"/>) build creatures the same way.
/// </summary>
public sealed class EncounterFactory(
    IDbContextFactory<PokemonDbContext> pokemonFactory,
    IDbContextFactory<MovesDbContext> movesFactory,
    IDbContextFactory<ItemsDbContext> itemsFactory
)
{
    // Biome-map draw size (tuning lever) — see ENCOUNTER_DESIGN.md §2.1.
    public const int RunBiomeMapSize = 10;

    /// <summary>
    /// Loads the move pool and builds the player creature with its canonical moveset. Returns null if the
    /// species id is unknown or the move database is empty.
    /// </summary>
    /// <param name="profile">The run's generation profile. <b>Required, deliberately un-defaulted</b> — see the
    /// note on <see cref="BuildCreature"/>.</param>
    public async Task<RunSetup?> CreatePlayerSetupAsync(
        int speciesId,
        int level,
        GenerationProfile profile,
        IRandomSource? rng = null
    )
    {
        var source = rng ?? SystemRandomSource.Instance;
        await using var pokemonCtx = await pokemonFactory.CreateDbContextAsync();
        // Scoped via profile.ContentScope — every catalog read in this class goes through it, see
        // GENERATION_PROFILE.md §5(b). An out-of-scope starter is rejected like a nonexistent id.
        var species = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .FirstOrDefaultAsync(s => s.Id == speciesId);
        if (species == null)
            return null;

        await using var movesCtx = await movesFactory.CreateDbContextAsync();
        // Loaded once and threaded everywhere, so scoping it here scopes every moveset the run ever builds.
        var allMoves = await profile
            .ContentScope.Moves(movesCtx.Moves.AsNoTracking())
            .ToListAsync();
        if (allMoves.Count == 0)
            return null;

        var learnsets = await LoadLearnsetsAsync(
            pokemonCtx,
            profile,
            species.Id,
            LearnMethod.LevelUp
        );

        var player = BuildCreature(
            species,
            learnsets,
            allMoves,
            level,
            MoveSelectionStrategy.GenerationDefault,
            source,
            profile
        );
        // Only the player levels up, so only the player carries a learnset (its moves resolved up-front and
        // consulted on a level-up). Persists with the creature across the chain.
        player.Learnset = BuildLearnset(learnsets, allMoves);

        // Seed the run's starting bag; the run economy (battle drops, Treasure/Mystery) grows it from here —
        // consumed items stay gone across the chain (the Poké Center refills HP/PP/status, not the bag).
        await using var itemsCtx = await itemsFactory.CreateDbContextAsync();
        var allItems = await profile
            .ContentScope.Items(itemsCtx.Items.AsNoTracking())
            .ToListAsync();
        var bag = BuildStartingBag(allItems);

        // The run's biome map: a seeded connected subset of the region's playable biomes — ENCOUNTER_DESIGN.md
        // §2.1/§2.2. Same seed ⇒ same map.
        var allSpecies = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .ToListAsync();
        var playable = await ComputePlayableBiomesAsync(pokemonCtx, profile, allSpecies);
        var runMap = Biomes.RandomConnectedMap(playable, RunBiomeMapSize, source);

        // Whole-dex Machine legality for the move-teach reward roll (TM/HM — Move-Teach Rewards) — loaded once
        // here, off the same open pokemonCtx, rather than per-reward-roll: a draft/boss-catch pick later in the
        // run can bring in any content-scoped species, so the reward policy needs every species' legality up
        // front, not just the starter's.
        var machineMovesBySpecies = await LoadMachineLearnsetsAsync(pokemonCtx, profile);

        var evolutions = await LoadEvolutionsAsync(pokemonCtx, profile);

        return new RunSetup(
            player,
            allMoves,
            bag,
            new Wallet(),
            allItems,
            runMap,
            machineMovesBySpecies,
            evolutions,
            allSpecies
        );
    }

    /// <summary>Starting loadout → <c>ENCOUNTER_DESIGN.md §5.1</c>.</summary>
    internal static Bag BuildStartingBag(IReadOnlyList<Item> allItems)
    {
        var bag = new Bag();
        AddCheapest(bag, allItems, ItemCategory.Healing, count: 1, quantity: 4);
        AddCheapest(bag, allItems, ItemCategory.StatusCure, count: 2, quantity: 1);
        AddCheapest(bag, allItems, ItemCategory.PpRestore, count: 1, quantity: 1);
        return bag;
    }

    private static void AddCheapest(
        Bag bag,
        IReadOnlyList<Item> allItems,
        ItemCategory category,
        int count,
        int quantity
    )
    {
        foreach (
            var item in allItems
                .Where(i => i.Category == category)
                .OrderBy(i => i.Cost)
                .ThenBy(i => i.Id)
                .Take(count)
        )
            bag.Add(item.Id, quantity);
    }

    /// <summary>The run's reward supplier for <see cref="RunDirector"/> (battle win / Treasure / Mystery). Reward
    /// roll mechanics (drop rates, rarity, gold, category bias) → <c>ENCOUNTER_DESIGN.md §5.1</c>.
    /// <paramref name="allMoves"/>/<paramref name="machineMovesBySpecies"/> feed the move-teach roll (TM/HM —
    /// Move-Teach Rewards, <c>docs/TODO_ARCHIVE.md</c>).</summary>
    internal static Func<RewardContext, IRandomSource, RewardChoice> BuildRewardSupplier(
        IReadOnlyList<Item> allItems,
        IReadOnlyList<Attack> allMoves,
        IReadOnlyDictionary<int, IReadOnlyList<int>> machineMovesBySpecies,
        StoneStock stones
    )
    {
        var usable = RewardCalculator.UsableItems(allItems);
        var masterBall = RewardCalculator.MasterBall(allItems);
        return (ctx, rng) =>
            RewardCalculator.RollRewardChoice(
                ctx,
                usable,
                rng,
                allMoves,
                machineMovesBySpecies,
                masterBall,
                stones
            );
    }

    /// <summary>The run's gym reward supplier for <see cref="RunDirector"/> (<c>ENCOUNTER_DESIGN.md</c> §5.1).</summary>
    internal Func<GymRewardContext, IRandomSource, Task<RewardChoice>> BuildGymRewardSupplier(
        IReadOnlyList<StoryRoute> routes,
        IReadOnlyList<Item> allItems,
        IReadOnlyList<Attack> allMoves,
        IReadOnlyDictionary<int, IReadOnlyList<int>> machineMovesBySpecies,
        GenerationProfile profile
    )
    {
        var usable = RewardCalculator.UsableItems(allItems);
        var masterBall = RewardCalculator.MasterBall(allItems);
        return async (ctx, rng) =>
        {
            var gym = routes.First(r => r.Includes(ctx.Gym)).Leg.Gym;
            var joining = RewardCalculator.LeaderOffersToJoin(rng)
                ? await BuildJoiningCopyAsync(ctx.Leader, allMoves, rng, profile)
                : null;
            return RewardCalculator.RollGymChoice(
                ctx.Win,
                gym,
                joining,
                usable,
                allMoves,
                machineMovesBySpecies,
                masterBall,
                rng
            );
        };
    }

    /// <summary>The items each gym's Leader carries (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
    internal static Func<BiomeDefinition, TrainerItemStock?> BuildGymItemSupplier(
        IReadOnlyList<StoryRoute> routes,
        IReadOnlyList<Item> allItems
    ) =>
        place =>
            routes.FirstOrDefault(r => r.IsGym(place)) is { Leg.Gym.Leader: var leader }
            && leader.Items.Count > 0
                ? new TrainerItemStock(
                    leader.Name,
                    [.. leader.Items.Select(i => (i, allItems.First(item => item.Id == i.ItemId)))]
                )
                : null;

    /// <summary>The run's shop supplier for <see cref="RunDirector"/> (Shop node stock/prices) — mirrors
    /// <see cref="BuildRewardSupplier"/>. See <c>GAME_LOOP.md §5</c> Shop row.</summary>
    internal static Func<ShopStockContext, IRandomSource, ShopOffer> BuildShopSupplier(
        IReadOnlyList<Item> allItems
    )
    {
        var usable = RewardCalculator.UsableItems(allItems);
        return (ctx, rng) => ShopCalculator.BuildStock(ctx.Depth, usable, rng);
    }

    /// <summary>The run's themed-draft supplier for <see cref="RunDirector"/> — the acquisition-side mirror of
    /// <see cref="BuildRewardSupplier"/>. Gate + fought-only guardrail → <c>ENCOUNTER_DESIGN.md §4</c>.
    /// <paramref name="forceOffer"/> is the Dev-Mode-only E2E override (<c>ARCHITECTURE.md §2.7</c>): it skips the
    /// cadence + n% gate so a test reaches a party of two without a seed walk; the fought-only pool guardrail
    /// below still applies.</summary>
    public Func<DraftContext, IRandomSource, Task<Creature?>> BuildDraftSupplier(
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile,
        bool forceOffer = false
    ) => (ctx, rng) => TryBuildDraftAsync(ctx, allMoves, rng, profile, forceOffer);

    private async Task<Creature?> TryBuildDraftAsync(
        DraftContext ctx,
        IReadOnlyList<Attack> allMoves,
        IRandomSource rng,
        GenerationProfile profile,
        bool forceOffer
    )
    {
        // Gate first — no RNG unless it fires, so a non-offer win leaves the seeded run stream untouched.
        if (!forceOffer && !DraftCalculator.ShouldOffer(ctx.BattlesWon, ctx.FoughtSpecies, rng))
            return null;

        await using var pokemonCtx = await pokemonFactory.CreateDbContextAsync();

        // The fought-only pool (ENCOUNTER_DESIGN.md §4).
        var foughtIds = ctx.FoughtSpecies.ToHashSet();
        var pool = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .Where(s => foughtIds.Contains(s.Id))
            .ToListAsync();
        if (pool.Count == 0)
            return null;

        int leadBst =
            ctx.Lead.BaseHP
            + ctx.Lead.BaseAttack
            + ctx.Lead.BaseDefense
            + ctx.Lead.BaseSpecial
            + ctx.Lead.BaseSpeed;

        // Level is resolved before the species pick (unlike a plain wild encounter's incidental ordering)
        // so it can gate the pool below — a drafted creature must be as reachable-at-this-level as a wild one.
        // fallback: false — a draft pick becomes a permanent party member, so if the fought-only pool (already
        // narrow by design) has nothing reachable at this level, the offer is declined rather than handing back
        // an under-leveled evolved species (ENCOUNTER_DESIGN.md §3.8).
        int level = ScaleWildLevel(ctx.Lead.Level, ctx.Depth, rng);
        pool = await FilterByMinLevelAsync(pokemonCtx, pool, level, profile, fallback: false);
        if (pool.Count == 0)
            return null;

        // Biased to the lead's depth-scaled BST band, like a wild encounter; the pool is already biome-themed
        // so no further biome filter.
        var species = PickByBst(pool, ScaleTargetBst(leadBst, ctx.Depth), rng, biome: null);
        if (species is null)
            return null;

        var learnsets = await LoadLearnsetsAsync(
            pokemonCtx,
            profile,
            species.Id,
            LearnMethod.LevelUp
        );

        var creature = BuildCreature(
            species,
            learnsets,
            allMoves,
            level,
            MoveSelectionStrategy.GenerationDefault,
            rng,
            profile
        );
        // May later become the lead (Stage 1d) and level up, so give it a learnset like the starter.
        creature.Learnset = BuildLearnset(learnsets, allMoves);
        return creature;
    }

    /// <summary>The run's boss-catch supplier for <see cref="RunDirector"/> — the boss channel's mirror of
    /// <see cref="BuildDraftSupplier"/>. Gate + caught-boss strength → <c>ENCOUNTER_DESIGN.md §4</c>.</summary>
    public Func<BossCatchContext, IRandomSource, Task<Creature?>> BuildBossCatchSupplier(
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile
    ) => (ctx, rng) => TryBuildBossCatchAsync(ctx, allMoves, rng, profile);

    private async Task<Creature?> TryBuildBossCatchAsync(
        BossCatchContext ctx,
        IReadOnlyList<Attack> allMoves,
        IRandomSource rng,
        GenerationProfile profile
    )
    {
        // Gate first — a non-catch never touches the DB.
        if (!BossCatchCalculator.ShouldOffer(rng))
            return null;
        return await BuildJoiningCopyAsync(ctx.Boss, allMoves, rng, profile);
    }

    /// <summary>Copies a foe caught with a Master Ball (<c>ENCOUNTER_DESIGN.md §4</c>).</summary>
    public Func<Creature, IRandomSource, Task<Creature?>> BuildCaughtFoeSupplier(
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile
    ) => (foe, rng) => BuildJoiningCopyAsync(foe, allMoves, rng, profile);

    private async Task<Creature?> BuildJoiningCopyAsync(
        Creature foe,
        IReadOnlyList<Attack> allMoves,
        IRandomSource rng,
        GenerationProfile profile
    )
    {
        await using var pokemonCtx = await pokemonFactory.CreateDbContextAsync();
        // A fresh full-HP copy of the species, not the battle instance.
        var species = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .FirstOrDefaultAsync(s => s.Id == foe.SpeciesId);
        if (species is null)
            return null;

        var learnsets = await LoadLearnsetsAsync(
            pokemonCtx,
            profile,
            species.Id,
            LearnMethod.LevelUp
        );

        // Superb DVs, not the foe's own build (ENCOUNTER_DESIGN.md §4).
        var creature = BuildCreature(
            species,
            learnsets,
            allMoves,
            foe.Level,
            MoveSelectionStrategy.GenerationDefault,
            rng,
            profile,
            DvQuality.Superb
        );
        // May later become the lead (Stage 1d) and level up, so give it a learnset like the starter.
        creature.Learnset = BuildLearnset(learnsets, allMoves);
        return creature;
    }

    /// <summary>
    /// The profile's biomes that can actually generate against the wild-available, generation-scoped species
    /// pool (same filter as <see cref="CreateEnemyAsync"/>); empty biomes never appear. Falls back to the full
    /// dex when no availability data exists, so the map never starves. Region/generation-scoping history →
    /// <c>GENERATION_PROFILE.md</c> §5(b)/§6.
    /// </summary>
    private static async Task<IReadOnlyList<BiomeDefinition>> ComputePlayableBiomesAsync(
        PokemonDbContext pokemonCtx,
        GenerationProfile profile,
        List<PokemonSpecies> allSpecies
    )
    {
        var wildSet = (
            await pokemonCtx
                .GameAvailability.AsNoTracking()
                .Where(a => a.AvailabilityType == "Wild")
                .Select(a => a.SpeciesId)
                .Distinct()
                .ToListAsync()
        ).ToHashSet();

        var wildPool =
            wildSet.Count > 0 ? allSpecies.Where(s => wildSet.Contains(s.Id)).ToList() : allSpecies;
        return Biomes.Playable(profile.BiomeRoster, wildPool);
    }

    /// <summary>
    /// The pure core of the min-level filter — no DB, so the two fallback behaviors are unit-testable without
    /// one. The species from <paramref name="pool"/> whose evolution-chain floor (<see cref="EvolutionMinLevel"/>)
    /// is at or below <paramref name="level"/> — no wild/draft encounter may hand out a post-evolution species
    /// below the level it takes to reach that form (ENCOUNTER_DESIGN.md §3.8).
    /// <para>
    /// When <paramref name="fallback"/> is true and nothing survives, returns the species of <paramref
    /// name="pool"/> with the <em>lowest</em> floor (every tie) — the least premature form, not the whole pool —
    /// used only by the wild/Elite/Boss path, whose caller has already narrowed <paramref name="pool"/> to the
    /// current biome's theme, so the fallback can never cross back into an off-theme species (mirrors <see
    /// cref="EncounterSelector.PickByBst"/>'s own theme-preserving fallback). Why not the whole pool →
    /// <c>ENCOUNTER_DESIGN.md</c> §3.8.
    /// The draft path passes <c>fallback: false</c>: a drafted creature becomes a permanent party member, so
    /// an empty result there must decline the offer, never silently hand back an under-leveled species.
    /// </para>
    /// </summary>
    internal static List<PokemonSpecies> FilterByMinLevel(
        List<PokemonSpecies> pool,
        int level,
        IReadOnlyList<PokemonEvolution> edges,
        IEvolutionRules rules,
        bool fallback
    )
    {
        var floors = pool.Select(s =>
                (Species: s, Floor: EvolutionMinLevel.Compute(s.Id, edges, rules))
            )
            .ToList();
        var eligible = floors.Where(f => f.Floor <= level).Select(f => f.Species).ToList();
        if (eligible.Count > 0 || !fallback || floors.Count == 0)
            return eligible;

        int lowest = floors.Min(f => f.Floor);
        return floors.Where(f => f.Floor == lowest).Select(f => f.Species).ToList();
    }

    private static async Task<List<PokemonSpecies>> FilterByMinLevelAsync(
        PokemonDbContext pokemonCtx,
        List<PokemonSpecies> pool,
        int level,
        GenerationProfile profile,
        bool fallback = true
    )
    {
        int gen = (int)profile.Generation;
        var edges = await pokemonCtx
            .Evolutions.AsNoTracking()
            .Where(e => e.Generation == gen)
            .ToListAsync();
        return FilterByMinLevel(pool, level, edges, profile.EvolutionRules, fallback);
    }

    /// <summary>
    /// The one home for the generation-filtered learnset read: the rows for <paramref name="speciesId"/> learned
    /// by any of <paramref name="methods"/> in the profile's generation. Every learnset query in this class goes
    /// through here — it was previously copy-pasted at five sites (each re-deriving the generation locally),
    /// which is the same duplication hazard the profile work keeps deleting, one query at a time.
    /// </summary>
    private static Task<List<PokemonLearnset>> LoadLearnsetsAsync(
        PokemonDbContext pokemonCtx,
        GenerationProfile profile,
        int speciesId,
        params LearnMethod[] methods
    )
    {
        int gen = (int)profile.Generation;
        return pokemonCtx
            .Learnsets.AsNoTracking()
            .Where(l =>
                l.Generation == gen && l.SpeciesId == speciesId && methods.Contains(l.Method)
            )
            .ToListAsync();
    }

    /// <summary>Content-scoped species id → its TM-legal Machine moves, minus <see cref="GenerationProfile.HmMoveIds"/>.</summary>
    private static async Task<
        IReadOnlyDictionary<int, IReadOnlyList<int>>
    > LoadMachineLearnsetsAsync(PokemonDbContext pokemonCtx, GenerationProfile profile)
    {
        int gen = (int)profile.Generation;
        var speciesIds = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .Select(s => s.Id)
            .ToListAsync();
        var rows = await pokemonCtx
            .Learnsets.AsNoTracking()
            .Where(l =>
                l.Generation == gen
                && l.Method == LearnMethod.Machine
                && speciesIds.Contains(l.SpeciesId)
            )
            .ToListAsync();

        return rows.GroupBy(l => l.SpeciesId)
            .ToDictionary(
                g => g.Key,
                g =>
                    (IReadOnlyList<int>)
                        g.Select(l => l.MoveId)
                            .Distinct()
                            .Where(id => !profile.HmMoveIds.Contains(id))
                            .ToList()
            );
    }

    /// <summary>The generation's evolution edges whose evolved form is in its content.</summary>
    private static async Task<IReadOnlyList<PokemonEvolution>> LoadEvolutionsAsync(
        PokemonDbContext pokemonCtx,
        GenerationProfile profile
    )
    {
        int gen = (int)profile.Generation;
        var speciesIds = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .Select(s => s.Id)
            .ToListAsync();
        return await pokemonCtx
            .Evolutions.AsNoTracking()
            .Where(e => e.Generation == gen && speciesIds.Contains(e.ToSpeciesId))
            .OrderBy(e => e.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Builds a fresh wild enemy scaled to the player and the run's <paramref name="depth"/> (nodes traversed —
    /// <c>RunState.RunDepth</c>, threaded by <see cref="creaturegame.Combat.RunDirector"/>), excluding the
    /// player's own species. Filtered to wild-available species, further to <paramref name="biome"/>'s type
    /// theme when supplied. Depth/tier bands and levers → <c>ENCOUNTER_DESIGN.md §3</c>.
    /// </summary>
    /// <param name="profile">The run's generation profile. <b>Required, deliberately un-defaulted</b> — see the
    /// note on <see cref="BuildCreature"/>.</param>
    public async Task<Creature> CreateEnemyAsync(
        Creature player,
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile,
        IRandomSource? rng = null,
        BiomeDefinition? biome = null,
        int depth = 0,
        IEnemyArchetype? archetype = null
    )
    {
        var source = rng ?? SystemRandomSource.Instance;
        await using var pokemonCtx = await pokemonFactory.CreateDbContextAsync();
        int playerBst =
            player.BaseHP
            + player.BaseAttack
            + player.BaseDefense
            + player.BaseSpecial
            + player.BaseSpeed;

        // The strength tier resolves the levers (BST target, level, DV quality, moveset) from the run context;
        // Medium ≈ the pre-tier behaviour. Tier selection per encounter is Phase 3 (defaults to Medium here).
        var spec = (archetype ?? EnemyArchetypes.Default).Build(
            new EnemyContext(player.Level, playerBst, depth, source)
        );

        // Encounters draw only from wild-available species (excludes legendaries/statics/gifts/fossils — the
        // canonical lucky-spike hazard). Fall back to the full dex if availability data is absent (a
        // minimally-seeded DB), so the selector never starves.
        var wildIds = await pokemonCtx
            .GameAvailability.AsNoTracking()
            .Where(a => a.AvailabilityType == "Wild")
            .Select(a => a.SpeciesId)
            .Distinct()
            .ToListAsync();
        var wildSet = wildIds.ToHashSet();

        var pool = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .Where(s => s.Id != player.SpeciesId)
            .ToListAsync();
        if (wildSet.Count > 0)
            pool = pool.Where(s => wildSet.Contains(s.Id)).ToList();

        // Theme first, then the level floor: PickByBst's own "never break theme" fallback only ever sees a
        // themed pool, so the level filter's fallback (FilterByMinLevelAsync, fallback: true) must stay inside
        // that same theme too, rather than reverting to the whole (potentially off-theme) dex if the themed +
        // eligible slice comes up empty (ENCOUNTER_DESIGN.md §3.8).
        if (biome is not null)
            pool = pool.Where(biome.Contains).ToList();
        pool = await FilterByMinLevelAsync(pokemonCtx, pool, spec.Level, profile);

        var enemySpecies =
            PickByBst(pool, spec.TargetBst, source, biome)
            ?? throw new InvalidOperationException("No species available to build an encounter.");

        var learnsets = await LoadLearnsetsAsync(
            pokemonCtx,
            profile,
            enemySpecies.Id,
            LearnMethodsFor(spec.Moves)
        );

        return BuildCreature(
            enemySpecies,
            learnsets,
            allMoves,
            spec.Level,
            spec.Moves,
            source,
            profile,
            spec.Dvs,
            spec.MoveCount
        );
    }

    // ENCOUNTER_DESIGN.md §3.5.
    private static LearnMethod[] LearnMethodsFor(MoveSelectionStrategy moves) =>
        moves is MoveSelectionStrategy.TmEnhanced or MoveSelectionStrategy.Optimal
            ? [LearnMethod.LevelUp, LearnMethod.Machine]
            : [LearnMethod.LevelUp];

    /// <summary>Builds the foe of a Story stop: the gym's Leader, or one from the place's own list.</summary>
    internal async Task<Creature> CreateStoryFoeAsync(
        StoryRoute route,
        BiomeDefinition stop,
        EncounterTier tier,
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile,
        IRandomSource rng
    )
    {
        if (route.IsGym(stop))
            return await CreateLeaderAsync(route.Leg.Gym.Leader, allMoves, profile, rng);

        var foe = StoryFoe.Pick(route, stop, tier, rng);
        return await BuildNamedAsync(
            foe.SpeciesId,
            foe.Level,
            foe.Moves,
            allMoves,
            profile,
            rng,
            foe.Dvs
        );
    }

    private async Task<Creature> CreateLeaderAsync(
        StoryLeader leader,
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile,
        IRandomSource rng
    )
    {
        var creature = await BuildNamedAsync(
            leader.SpeciesId,
            leader.Level,
            MoveSelectionStrategy.GenerationDefault,
            allMoves,
            profile,
            rng,
            fixedDvs: leader.Dvs
        );
        var signature = allMoves.First(m => m.Id == leader.SignatureMoveId);
        if (leader.SignatureSlot < creature.MoveSet.Count)
            creature.ReplaceMove(leader.SignatureSlot, signature);
        else
            creature.AddAttack(signature);
        return creature;
    }

    private async Task<Creature> BuildNamedAsync(
        int speciesId,
        int level,
        MoveSelectionStrategy moves,
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile,
        IRandomSource rng,
        DvQuality dvs = DvQuality.Average,
        TrainerDvs? fixedDvs = null
    )
    {
        await using var pokemonCtx = await pokemonFactory.CreateDbContextAsync();
        var species =
            await profile
                .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
                .FirstOrDefaultAsync(s => s.Id == speciesId)
            ?? throw new InvalidOperationException(
                $"The story names species {speciesId}, not in pokemon.db."
            );
        var learnsets = await LoadLearnsetsAsync(
            pokemonCtx,
            profile,
            speciesId,
            LearnMethodsFor(moves)
        );
        return BuildCreature(
            species,
            learnsets,
            allMoves,
            level,
            moves,
            rng,
            profile,
            dvs,
            fixedDvs: fixedDvs
        );
    }

    /// <summary>
    /// The evolution data/DB seam for the run loop (<see cref="RunDirector"/>): loads the player species'
    /// evolution edges, runs <see cref="IEvolutionRules"/> against the trigger, and resolves a
    /// fired evolution's species + learnset into an <see cref="EvolutionOutcome"/> (null if nothing evolves).
    /// </summary>
    /// <param name="trigger">The level-up or used stone to check.</param>
    /// <param name="profile">Supplies both halves of the question — the rules seam and the generation whose
    /// edges are read — so they can never disagree. <b>Required, deliberately un-defaulted</b>, same reason as
    /// <see cref="BuildCreature"/>'s note (<c>docs/GENERATION_PROFILE.md</c> §4.2).</param>
    public async Task<EvolutionOutcome?> ResolvePlayerEvolutionAsync(
        Creature player,
        EvolutionContext trigger,
        IReadOnlyList<Attack> allMoves,
        GenerationProfile profile
    )
    {
        int gen = (int)profile.Generation;
        await using var pokemonCtx = await pokemonFactory.CreateDbContextAsync();
        var edges = await pokemonCtx
            .Evolutions.AsNoTracking()
            .Where(e => e.Generation == gen && e.FromSpeciesId == player.SpeciesId)
            .ToListAsync();
        if (edges.Count == 0)
            return null;

        var result = profile.EvolutionRules.CheckEvolution(player, trigger, edges);
        if (result is null)
            return null;

        // Scoped like every other species read here (GENERATION_PROFILE.md §5(b)) though redundant — the edges
        // above are already generation-filtered; uniformity costs nothing and beats a per-site judgement call.
        var newForm = await profile
            .ContentScope.Species(pokemonCtx.Species.AsNoTracking())
            .FirstOrDefaultAsync(s => s.Id == result.ToSpeciesId);
        if (newForm is null)
            return null;

        var learnsets = await LoadLearnsetsAsync(
            pokemonCtx,
            profile,
            newForm.Id,
            LearnMethod.LevelUp
        );

        return new EvolutionOutcome(
            newForm,
            BuildLearnset(learnsets, allMoves),
            profile.EvolutionRules.CanBeCancelled(trigger),
            profile.EvolutionRules.EvolvingRevivesFainted
        );
    }

    // Depth-scaling tuning (run-layer roguelite knobs, not Gen 1 mechanics — formula + worked example →
    // ENCOUNTER_DESIGN.md §3.2/§3.3).
    private const int BstGainPerDepth = 10;
    private const double LevelLiftPerDepth = 0.02;
    private const double MaxLevelLift = 0.40;

    /// <summary>The depth-scaled BST target for <see cref="PickByBst"/>. <c>internal</c> for tests.</summary>
    internal static int ScaleTargetBst(int playerBst, int depth) =>
        playerBst + Math.Max(0, depth) * BstGainPerDepth;

    /// <summary>The depth-scaled wild-encounter level band. <c>internal</c> for direct unit testing.</summary>
    internal static int ScaleWildLevel(int playerLevel, int depth, IRandomSource rng)
    {
        double lift = Math.Min(Math.Max(0, depth) * LevelLiftPerDepth, MaxLevelLift);
        int min = Math.Max(2, (int)(playerLevel * (0.5 + lift)));
        int max = Math.Max(min, (int)(playerLevel * (0.8 + lift)));
        return rng.Next(min, max + 1); // Next's upper bound is exclusive → +1 makes max inclusive
    }

    // The profile never falls back to Gen 1: GENERATION_PROFILE.md §4.2.
    private static Creature BuildCreature(
        PokemonSpecies species,
        IReadOnlyList<PokemonLearnset> learnsets,
        IReadOnlyList<Attack> allMoves,
        int level,
        MoveSelectionStrategy strategy,
        IRandomSource rng,
        GenerationProfile profile,
        DvQuality dvQuality = DvQuality.Average,
        int maxMoves = LearnsetMoveSelector.MaxMoves,
        TrainerDvs? fixedDvs = null
    )
    {
        level = Math.Min(level, Creature.MaxLevel); // ENCOUNTER_DESIGN.md §3.3

        // Re-seat the stat calculator on the run's seeded source and re-roll DVs at the requested quality, so a
        // fixed seed reproduces them (GENERATION_PROFILE.md — the profile exposes a factory, not a singleton,
        // precisely so it can be seeded per run).
        var creature = new Creature(species.Name.ToUpper()) { Level = level };
        creature.StatCalculator = profile.BuildStatCalculator(rng);
        if (fixedDvs is null)
            creature.StatCalculator.RandomiseDvs(creature, dvQuality);
        else
            (
                creature.DvHP,
                creature.DvAttack,
                creature.DvDefense,
                creature.DvSpeed,
                creature.DvSpecial
            ) = (fixedDvs.Hp, fixedDvs.Attack, fixedDvs.Defense, fixedDvs.Speed, fixedDvs.Special);
        creature.InitializeFromSpecies(species);
        creature.Experience = creature.CalculateExperienceForLevel(level);

        var speciesLearnset = learnsets.Where(l => l.SpeciesId == species.Id).ToList();
        var moves = LearnsetMoveSelector.SelectWithFallback(
            strategy,
            speciesLearnset,
            allMoves,
            level,
            species.Type1,
            species.Type2,
            MachineFloorOrThrow,
            profile.StartingMoves,
            rng,
            maxMoves
        );

        foreach (var move in moves)
            creature.AddAttack(move);
        return creature;
    }

    /// <summary>
    /// The Strong/Boss tiers' TM/HM level floor (<see cref="Attack.MinLevel"/>). The selector calls it only for
    /// TM/HM-learned moves, and such a move with no floor means a stale <c>moves.db</c> — so it fails loudly rather
    /// than silently leaving the move ungated (<c>ENCOUNTER_DESIGN.md</c> §3.5). A named method so the tests that
    /// recompute a strong tier's expected moveset use exactly the factory's policy.
    /// </summary>
    internal static int MachineFloorOrThrow(Attack move) =>
        move.MinLevel
        ?? throw new InvalidOperationException(
            $"TM/HM move '{move.Name}' has no MinLevel — run: dotnet run --project PokeApiConnector -- move-levels"
        );

    /// <summary>
    /// Resolves a species' learnset rows (already filtered to the species + active generation) into the
    /// engine's <see cref="LearnsetMove"/> list, ordered by learn level. Rows whose move id isn't in the pool
    /// are skipped, mirroring <see cref="LearnsetMoveSelector"/>.
    /// </summary>
    private static IReadOnlyList<LearnsetMove> BuildLearnset(
        IReadOnlyList<PokemonLearnset> learnsets,
        IReadOnlyList<Attack> allMoves
    )
    {
        var movesById = allMoves.ToDictionary(m => m.Id);
        return learnsets
            .Where(l => movesById.ContainsKey(l.MoveId))
            .OrderBy(l => l.LearnLevel)
            .ThenBy(l => l.MoveId)
            .Select(l => new LearnsetMove(l.LearnLevel, movesById[l.MoveId]))
            .ToList();
    }
}

/// <summary>The starting state of a run: the built player, the shared move pool the chain reuses, the run's
/// starting <see cref="Bag"/> and <see cref="Wallet"/> (both transient — lost on death, no save layer yet),
/// the item catalog (id → <see cref="Item"/>) used to resolve item uses and render the bag, the run's
/// <see cref="PlayableBiomes"/> map (the region's non-empty biomes the RunDirector charts a route through), and
/// <see cref="MachineMovesBySpecies"/> — every content-scoped species' Gen 1 TM/HM-legal move ids (TM/HM —
/// Move-Teach Rewards, <c>docs/TODO_ARCHIVE.md</c>), loaded once for the whole dex up front since a later draft/boss-
/// catch acquisition can bring in any species, not just the starter.</summary>
public sealed record RunSetup(
    Creature Player,
    IReadOnlyList<Attack> AllMoves,
    Bag Bag,
    Wallet Wallet,
    IReadOnlyList<Item> AllItems,
    IReadOnlyList<BiomeDefinition> PlayableBiomes,
    IReadOnlyDictionary<int, IReadOnlyList<int>> MachineMovesBySpecies,
    IReadOnlyList<PokemonEvolution> Evolutions,
    IReadOnlyList<PokemonSpecies> AllSpecies
);
