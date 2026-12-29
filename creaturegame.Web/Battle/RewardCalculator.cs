using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Items;

namespace creaturegame.Web.Battle;

/// <summary>
/// The reward policy behind the run's injected reward supplier (<see cref="EncounterFactory.BuildRewardSupplier"/>)
/// — drop rates, rarity, gold, item eligibility. Run-layer roguelite tuning, not a battle seam; pure and
/// <c>internal static</c> like <see cref="EncounterFactory.ScaleWildLevel"/>, tested only on shape, never exact
/// numbers. Full mechanics (pick-one-of-N shape, rarity bands, gold formula, Boss category bias, Quick Heal) →
/// <c>ENCOUNTER_DESIGN.md §5.1</c>.
/// </summary>
internal static class RewardCalculator
{
    // Gold bases per tier — Gen 1 trainer prize money is roughly base × level (ENCOUNTER_DESIGN.md §5.1).
    private const int WildGoldBase = 4;
    private const int EliteGoldBase = 8;
    private const int BossGoldBase = 16;
    private const int TreasureGoldBase = 30;
    private const int MysteryGoldBase = 15;

    private const double BattleDropChance = 0.85;
    private const double MysteryRewardChance = 0.7;

    // Quick Heal tuning (§5.1) — provisional balance knobs, tests assert shape only.
    private const double HealBaseChance = 0.10;
    private const double HealHpNeedWeight = 0.7;
    private const double HealStatusNeedBonus = 0.35;
    private const double HealLowPpNeedBonus = 0.15;
    private const double HealMaxChance = 0.9;
    private const double LowPpThreshold = 0.5;
    private const string QuickHealLabel = "Quick Heal";

    // Master Ball tuning (§5.1) — provisional balance knob.
    private const double MasterBallBaseChance = 0.07;

    // Gym reward tuning (§5.1) — provisional balance knobs.
    private const double LeaderJoinChance = 0.5;
    private const int GymGoldFactor = 2;

    // The ordinary loot pool; Revive's Boss-only limit and the Master Ball's own roll are in §5.1.
    private static readonly ItemCategory[] EligibleCategories =
    [
        ItemCategory.Healing,
        ItemCategory.StatusCure,
        ItemCategory.PpRestore,
        ItemCategory.BattleStatBoost,
        ItemCategory.Revive,
    ];

    /// <summary>The obtainable subset of the run's item catalog: eligible categories, nothing else. No
    /// generation hold-out on top — the catalog is already the run generation's content (<c>DATA_IMPORT.md</c>
    /// §4.5).</summary>
    public static IReadOnlyList<Item> UsableItems(IReadOnlyList<Item> allItems) =>
        allItems.Where(i => EligibleCategories.Contains(i.Category)).ToList();

    /// <summary>The ball a Boss can drop, or null when the catalog has none.</summary>
    public static Item? MasterBall(IReadOnlyList<Item> allItems) =>
        allItems.FirstOrDefault(i => i.CatchesAlways);

    /// <summary>The catalog's evolution stones.</summary>
    public static IReadOnlyList<Item> Stones(IReadOnlyList<Item> allItems) =>
        allItems.Where(i => i.Category == ItemCategory.EvolutionStone).ToList();

    /// <summary>The chance a Boss offers the Master Ball (<c>ENCOUNTER_DESIGN.md §5.1</c>).</summary>
    internal static double MasterBallChance(int depth, int bossesWithoutJoinOffer) =>
        Math.Min(
            1.0,
            MasterBallBaseChance * (1 + DepthLift(depth)) * Math.Pow(2, bossesWithoutJoinOffer)
        );

    /// <summary>
    /// The single entry point for the run's reward supplier: rolls the reward for the earning node and returns
    /// the pick-one-of-N <see cref="RewardChoice"/> (or <see cref="RewardChoice.None"/> when nothing rolled).
    /// Dispatches by <see cref="RewardContext.Source"/> — a wild/elite win is gated by the drop chance, a Boss is
    /// guaranteed, a Treasure is a guaranteed chest, a Mystery is the wildcard.
    /// <paramref name="allMoves"/>/<paramref name="machineMovesBySpecies"/> feed the move-teach roll (TM/HM —
    /// Move-Teach Rewards, <c>docs/TODO_ARCHIVE.md</c>); both default to empty so an existing caller that doesn't pass
    /// them (tests, mainly) simply never rolls one — <see cref="RewardContext.Party"/> being null does the same.
    /// </summary>
    public static RewardChoice RollRewardChoice(
        RewardContext ctx,
        IReadOnlyList<Item> usableItems,
        IRandomSource rng,
        IReadOnlyList<Attack>? allMoves = null,
        IReadOnlyDictionary<int, IReadOnlyList<int>>? machineMovesBySpecies = null,
        Item? masterBall = null,
        StoneStock? stones = null
    )
    {
        var moves = allMoves ?? [];
        var machineMoves = machineMovesBySpecies ?? new Dictionary<int, IReadOnlyList<int>>();

        bool forceStone =
            stones is { Force: true }
            && ctx.Party is { } members
            && OfferableStones(members, stones).Count > 0;

        switch (ctx.Source)
        {
            case RunNodeKind.BossBattle:
                // A Boss always rewards, and richly — no drop-chance gate.
                return BuildChoice(
                    ctx.Source,
                    ctx.EnemyLevel,
                    ctx.Depth,
                    usableItems,
                    ctx.Condition,
                    ctx.Party,
                    moves,
                    machineMoves,
                    stones,
                    rng,
                    masterBall is not null
                    && rng.NextDouble() < MasterBallChance(ctx.Depth, ctx.BossesWithoutJoinOffer)
                        ? masterBall
                        : null
                );

            case RunNodeKind.Treasure:
                // A chest is never empty-handed — guaranteed, scaled by run depth (no foe level to scale off).
                return BuildChoice(
                    ctx.Source,
                    DepthLevelProxy(ctx.Depth),
                    ctx.Depth,
                    usableItems,
                    ctx.Condition,
                    ctx.Party,
                    moves,
                    machineMoves,
                    stones,
                    rng
                );

            case RunNodeKind.Mystery:
                if (rng.NextDouble() >= MysteryRewardChance && !forceStone)
                    return RewardChoice.None; // the wildcard downside — sometimes nothing
                return BuildChoice(
                    ctx.Source,
                    DepthLevelProxy(ctx.Depth),
                    ctx.Depth,
                    usableItems,
                    ctx.Condition,
                    ctx.Party,
                    moves,
                    machineMoves,
                    stones,
                    rng
                );

            default: // WildBattle / EliteBattle — a chance at a drop, not a guarantee
                if (rng.NextDouble() >= BattleDropChance && !forceStone)
                    return RewardChoice.None;
                return BuildChoice(
                    ctx.Source,
                    ctx.EnemyLevel,
                    ctx.Depth,
                    usableItems,
                    ctx.Condition,
                    ctx.Party,
                    moves,
                    machineMoves,
                    stones,
                    rng
                );
        }
    }

    internal static bool LeaderOffersToJoin(IRandomSource rng) =>
        rng.NextDouble() < LeaderJoinChance;

    /// <summary>The pick-one-of-three for beating a gym (<c>ENCOUNTER_DESIGN.md</c> §5.1).</summary>
    internal static RewardChoice RollGymChoice(
        RewardContext win,
        StoryGym gym,
        Creature? joining,
        IReadOnlyList<Item> usable,
        IReadOnlyList<Attack> allMoves,
        IReadOnlyDictionary<int, IReadOnlyList<int>> machineMovesBySpecies,
        Item? masterBall,
        IRandomSource rng
    )
    {
        var options = new List<RewardOption>();
        void AddRareItem()
        {
            var taken = options.OfType<ItemRewardOption>().Select(o => o.ItemId).ToList();
            var left = usable.Where(i => !taken.Contains(i.Id)).ToList();
            var rare = left.Where(i => RarityOf(i) >= RewardRarity.Rare).ToList();
            var pool = rare.Count > 0 ? rare : left;
            if (pool.Count == 0)
                return;
            var item = WeightedPickByCategory(pool, RunNodeKind.BossBattle, rng);
            options.Add(new ItemRewardOption(item.Id, item.Name ?? "", RarityOf(item)));
        }

        if (RollGymMachine(win.Party, gym, allMoves, machineMovesBySpecies, rng) is { } machine)
            options.Add(machine);
        else
            AddRareItem();

        bool ballDrops =
            joining is null
            && masterBall is not null
            && rng.NextDouble() < MasterBallChance(win.Depth, win.BossesWithoutJoinOffer);
        if (joining is not null)
            options.Add(new CreatureRewardOption(joining));
        else if (ballDrops)
            options.Add(
                new ItemRewardOption(masterBall!.Id, masterBall.Name ?? "", RarityOf(masterBall))
            );
        else
            AddRareItem();

        int bag = RollGoldBag(BossGoldBase, win.EnemyLevel, ResolveBestRarity(options), rng);
        options.Add(new GoldRewardOption(GymGoldFactor * bag));
        return new RewardChoice(options) { OffersMasterBall = ballDrops };
    }

    // The Leader's own TM, else one of the gym's types, else any the party can use.
    private static MoveTeachRewardOption? RollGymMachine(
        Party? party,
        StoryGym gym,
        IReadOnlyList<Attack> allMoves,
        IReadOnlyDictionary<int, IReadOnlyList<int>> machineMovesBySpecies,
        IRandomSource rng
    )
    {
        if (party is null)
            return null;
        MoveTeachRewardOption? Roll(Func<Attack, bool> wanted) =>
            RollMoveTeachOption(party, [.. allMoves.Where(wanted)], machineMovesBySpecies, rng);
        return Roll(m => m.Id == gym.Leader.MachineMoveId)
            ?? Roll(m => gym.Types.Contains(m.DamageType))
            ?? Roll(_ => true);
    }

    // Assembles the pick-one-of-N (§5.1); narrows gracefully (one item + gold, or gold-only) if the pool can't
    // yield two distinct items — never an empty choice, since the node already decided to reward.
    private static RewardChoice BuildChoice(
        RunNodeKind tier,
        int level,
        int depth,
        IReadOnlyList<Item> usable,
        PlayerCondition? condition,
        Party? party,
        IReadOnlyList<Attack> allMoves,
        IReadOnlyDictionary<int, IReadOnlyList<int>> machineMovesBySpecies,
        StoneStock? stones,
        IRandomSource rng,
        Item? masterBall = null
    )
    {
        var options = new List<RewardOption>();

        // A move-teach can substitute an item slot (§5.1's sibling rule to Quick Heal below) — rare on a battle
        // win, more common in a reward node, most common on Boss. Gated on the party actually holding an
        // eligible candidate, so an empty pool (no party, or nothing left to teach) always falls back to the
        // ordinary item roll.
        var moveTeach =
            masterBall is null && party is not null && rng.NextDouble() < MoveTeachChanceFor(tier)
                ? RollMoveTeachOption(party, allMoves, machineMovesBySpecies, rng)
                : null;

        // A stone fills the same slot, and yields it to a move-teach (§5.1).
        var stone =
            masterBall is null
            && (moveTeach is null || stones is { Force: true })
            && party is not null
            && stones is not null
                ? RollStoneOption(party, stones, StoneChanceFor(tier), rng)
                : null;
        RewardOption? substitute = stone is not null ? stone : moveTeach;

        // On a Boss the substitute takes the second slot: the first can carry the Boss-only Revive (§5.1).
        bool substituteTakesFirstSlot = substitute is not null && tier != RunNodeKind.BossBattle;

        ItemRewardOption? firstItem = null;
        if (substituteTakesFirstSlot)
        {
            options.Add(substitute!);
        }
        else
        {
            firstItem = RollItemOption(usable, tier, depth, rng, excludeId: null);
            if (firstItem is not null)
                options.Add(firstItem);
        }

        // Quick Heal can take the second item slot instead (§5.1); exempt on Boss (redundant next to the
        // post-Boss Poké Center) — which is also exactly where a Boss-rolled move-teach lands instead, below.
        var heal = tier == RunNodeKind.BossBattle ? null : TryRollHeal(condition, rng);
        if (masterBall is not null)
        {
            options.Add(
                new ItemRewardOption(masterBall.Id, masterBall.Name ?? "", RarityOf(masterBall))
            );
        }
        else if (heal is not null)
        {
            options.Add(heal);
        }
        else if (substitute is not null && !substituteTakesFirstSlot)
        {
            options.Add(substitute); // Boss: the substitute's own slot (heal is always null on Boss, so this is safe)
        }
        else
        {
            var second = RollItemOption(usable, tier, depth, rng, excludeId: firstItem?.ItemId);
            if (second is not null)
                options.Add(second);
        }

        var bestRarity = ResolveBestRarity(options);
        options.Add(new GoldRewardOption(RollGoldBag(GoldBaseFor(tier), level, bestRarity, rng)));

        return new RewardChoice(options) { OffersMasterBall = masterBall is not null };
    }

    /// <summary>The rarity that scales the gold bag; a move-teach, a stone or a Pokémon counts as Rare (<c>ENCOUNTER_DESIGN.md</c> §5.1).</summary>
    internal static RewardRarity ResolveBestRarity(IReadOnlyList<RewardOption> options)
    {
        var itemRarities = options.OfType<ItemRewardOption>().Select(o => o.Rarity);
        var moveTeachRarities = options
            .OfType<MoveTeachRewardOption>()
            .Select(_ => RewardRarity.Rare);
        var stoneRarities = options.OfType<StoneRewardOption>().Select(_ => RewardRarity.Rare);
        var creatureRarities = options
            .OfType<CreatureRewardOption>()
            .Select(_ => RewardRarity.Rare);
        return itemRarities
            .Concat(moveTeachRarities)
            .Concat(stoneRarities)
            .Concat(creatureRarities)
            .DefaultIfEmpty(RewardRarity.Common)
            .Max();
    }

    // --- Move-teach (TM/HM — Move-Teach Rewards) -------------------------------------------------------------

    // Substitution chance per node — starting values (docs/TODO_ARCHIVE.md "TM/HM — Move-Teach Rewards"),
    // provisional/tunable like every other constant in this file. Wild/Elite stays a rare bonus on an already
    // drop-gated win; Treasure/Mystery is the "reward node" case; Boss (guaranteed reward already) goes highest.
    private static double MoveTeachChanceFor(RunNodeKind tier) =>
        tier switch
        {
            RunNodeKind.BossBattle => 0.35,
            RunNodeKind.Treasure or RunNodeKind.Mystery => 0.20,
            _ => 0.05, // WildBattle / EliteBattle
        };

    /// <summary>Rolls a move-teach candidate: a move at least one party member (fainted or not — Gen 1 allows
    /// teaching a TM to a fainted Pokémon) could legally learn (a real, TM-only Machine row for its species —
    /// <paramref name="machineMovesBySpecies"/> already excludes HMs, per its own generation's roster, at the
    /// <c>EncounterFactory.LoadMachineLearnsetsAsync</c> load site) and doesn't already know, weighted by
    /// <see cref="LearnsetMoveSelector.MoveScore"/> (the best-fit member's score, so a move that's a great pick
    /// for <em>someone</em> in the party competes fairly against one that's mediocre for everyone). Null when
    /// nothing in the party has an eligible candidate. <c>internal</c> for direct unit testing.</summary>
    internal static MoveTeachRewardOption? RollMoveTeachOption(
        Party party,
        IReadOnlyList<Attack> allMoves,
        IReadOnlyDictionary<int, IReadOnlyList<int>> machineMovesBySpecies,
        IRandomSource rng
    )
    {
        if (allMoves.Count == 0 || machineMovesBySpecies.Count == 0)
            return null;

        var movesById = allMoves.ToDictionary(m => m.Id);
        // A SortedSet, not a HashSet: keeps the weighted-pick order (below) independent of hash iteration order,
        // so a seeded roll is reproducible by move id rather than by incidental bucket layout.
        var candidateMoveIds = new SortedSet<int>();
        foreach (var member in party.Members)
            if (machineMovesBySpecies.TryGetValue(member.SpeciesId, out var legal))
                foreach (var moveId in legal)
                    candidateMoveIds.Add(moveId);

        var weighted = new List<(Attack Move, bool[] AbleBySlot, double Weight)>();
        foreach (var moveId in candidateMoveIds)
        {
            if (!movesById.TryGetValue(moveId, out var move))
                continue;

            var ableBySlot = new bool[party.Count];
            double bestScore = 0;
            for (int i = 0; i < party.Count; i++)
            {
                var member = party.Members[i];
                bool legal =
                    machineMovesBySpecies.TryGetValue(member.SpeciesId, out var legalIds)
                    && legalIds.Contains(moveId);
                bool alreadyKnown = member.MoveSet.Any(m => m.Base.Id == moveId);
                ableBySlot[i] = legal && !alreadyKnown;
                if (!ableBySlot[i])
                    continue;

                double score = LearnsetMoveSelector.MoveScore(
                    move,
                    member.Type1 ?? DamageType.Normal,
                    member.Type2
                );
                if (score > bestScore)
                    bestScore = score;
            }

            if (bestScore > 0)
                weighted.Add((move, ableBySlot, bestScore));
        }

        if (weighted.Count == 0)
            return null;

        double total = weighted.Sum(w => w.Weight);
        double roll = rng.NextDouble() * total;
        double acc = 0;
        foreach (var w in weighted)
        {
            acc += w.Weight;
            if (roll < acc)
                return new MoveTeachRewardOption(w.Move, w.AbleBySlot);
        }
        var last = weighted[^1]; // floating-point guard — roll == total
        return new MoveTeachRewardOption(last.Move, last.AbleBySlot);
    }

    // --- Evolution stones (§5.1) ----------------------------------------------------------------------------

    // Provisional balance knobs.
    internal static double StoneChanceFor(RunNodeKind tier) =>
        tier switch
        {
            RunNodeKind.BossBattle => 0.15,
            RunNodeKind.Treasure or RunNodeKind.Mystery => 0.12,
            _ => 0.03, // WildBattle / EliteBattle
        };

    /// <summary>One option per stone that can evolve at least one member, fainted members included.</summary>
    internal static IReadOnlyList<StoneRewardOption> OfferableStones(
        Party party,
        StoneStock stock
    ) =>
        stock
            .Stones.Select(stone => new StoneRewardOption(
                stone.Id,
                stone.Name ?? "",
                party
                    .Members.Select(m =>
                        stock.Rules.CheckEvolution(
                            m,
                            new EvolutionContext.StoneUsed(stone.Id),
                            stock.Edges
                        )
                            is not null
                    )
                    .ToList()
            ))
            .Where(o => o.AbleBySlot.Contains(true))
            .ToList();

    /// <summary>Rolls a stone the party can use; draws nothing when no member can use one.</summary>
    internal static StoneRewardOption? RollStoneOption(
        Party party,
        StoneStock stock,
        double chance,
        IRandomSource rng
    )
    {
        var offers = OfferableStones(party, stock);
        if (offers.Count == 0)
            return null;
        if (rng.NextDouble() >= chance && !stock.Force)
            return null;
        return offers[rng.Next(offers.Count)];
    }

    // Rolls one item option (§5.1); falls back to the whole usable pool if the rolled rarity band is empty, so
    // an option is always found when items exist. Null only for an empty pool.
    private static ItemRewardOption? RollItemOption(
        IReadOnlyList<Item> usable,
        RunNodeKind tier,
        int depth,
        IRandomSource rng,
        int? excludeId
    )
    {
        var pool = usable
            .Where(i => i.Id != excludeId)
            // Revive is a Boss-reward-only drop (the shop draws from the pool directly, not through here).
            .Where(i => tier == RunNodeKind.BossBattle || i.Category != ItemCategory.Revive)
            .ToList();
        if (pool.Count == 0)
            return null;

        var rarity = RollRarity(tier, depth, rng);
        var band = pool.Where(i => RarityOf(i) == rarity).ToList();
        if (band.Count == 0)
            band = pool; // rolled rarity has nothing available → widen to the whole (excluded) pool

        var chosen = WeightedPickByCategory(band, tier, rng);
        return new ItemRewardOption(chosen.Id, chosen.Name ?? "", RarityOf(chosen));
    }

    // --- Quick Heal ------------------------------------------------------------------------------------------

    /// <summary>Rolls the smart-random <see cref="HealRewardOption"/>, or null when one shouldn't be offered
    /// (no condition snapshot, or nothing to heal). Mechanics → <c>ENCOUNTER_DESIGN.md §5.1</c>. <c>internal</c>
    /// for direct unit testing.</summary>
    internal static HealRewardOption? TryRollHeal(PlayerCondition? condition, IRandomSource rng)
    {
        if (condition is not { } c)
            return null;

        int missingHp = Math.Max(0, c.MaxHp - c.CurrentHp);
        bool lowPp = c.LowestPpFraction < LowPpThreshold;
        bool anyNeed = missingHp > 0 || c.HasStatus || lowPp;
        if (!anyNeed)
            return null; // nothing to restore → never offer a useless heal

        double missingHpFrac = c.MaxHp > 0 ? (double)missingHp / c.MaxHp : 0;
        double chance = HealBaseChance + missingHpFrac * HealHpNeedWeight;
        if (c.HasStatus)
            chance += HealStatusNeedBonus;
        if (lowPp)
            chance += HealLowPpNeedBonus;
        if (rng.NextDouble() >= Math.Min(HealMaxChance, chance))
            return null;

        // Restore a random slice of the missing HP — [50%, 100%], so it's always a meaningful heal but varies.
        int hpRestore = 0;
        if (missingHp > 0)
            hpRestore = Math.Max(1, (int)Math.Ceiling(missingHp * (0.5 + 0.5 * rng.NextDouble())));

        return new HealRewardOption(hpRestore, c.HasStatus, lowPp, QuickHealLabel);
    }

    // --- Rarity ---------------------------------------------------------------------------------------------

    /// <summary>Rarity by shop cost, bands and floors → <c>ENCOUNTER_DESIGN.md §5.1</c>.</summary>
    internal static RewardRarity RarityOf(Item item)
    {
        var rarity = item.Cost switch
        {
            0 => item.Category == ItemCategory.PpRestore
            && !item.RestoresAllPp
            && !item.RestoresPpAllMoves
                ? RewardRarity.Rare
                : RewardRarity.Epic,
            <= 400 => RewardRarity.Common,
            <= 1200 => RewardRarity.Uncommon,
            <= 2500 => RewardRarity.Rare,
            _ => RewardRarity.Epic,
        };
        return item.Category == ItemCategory.BattleStatBoost && rarity < RewardRarity.Uncommon
            ? RewardRarity.Uncommon
            : rarity;
    }

    /// <summary>Never sold (price 0), so loot only — <c>ENCOUNTER_DESIGN.md §5.1</c>.</summary>
    internal static bool IsLootOnly(Item item) => item.Cost == 0;

    /// <summary>Rolls a rarity on a per-tier weight table lifted by run depth — <c>ENCOUNTER_DESIGN.md §5.1</c>.
    /// <c>internal</c> for direct unit testing.</summary>
    internal static RewardRarity RollRarity(RunNodeKind tier, int depth, IRandomSource rng)
    {
        double[] w = RarityWeights(tier, depth); // [Common, Uncommon, Rare, Epic]
        double total = w[0] + w[1] + w[2] + w[3];
        double roll = rng.NextDouble() * total;
        double cumulative = 0;
        for (int i = 0; i < 4; i++)
        {
            cumulative += w[i];
            if (roll < cumulative)
                return (RewardRarity)i;
        }
        return RewardRarity.Epic;
    }

    private static double DepthLift(int depth) => Math.Min(Math.Max(0, depth) * 0.03, 0.6);

    private static double[] RarityWeights(RunNodeKind tier, int depth)
    {
        // Base [Common, Uncommon, Rare, Epic] per tier. Boss is the premium node — Rare/Epic dominant.
        double[] w = tier switch
        {
            RunNodeKind.BossBattle => [20, 30, 35, 15],
            RunNodeKind.Treasure => [40, 35, 20, 5],
            RunNodeKind.EliteBattle => [45, 35, 17, 3],
            RunNodeKind.Mystery => [55, 30, 13, 2],
            _ => [60, 30, 9, 1], // WildBattle
        };

        // Depth lift, capped — monotone, so P(Rare or Epic) never decreases with depth (§5.1).
        double lift = DepthLift(depth);
        w[3] *= 1 + lift * 3.0; // Epic
        w[2] *= 1 + lift * 2.0; // Rare
        w[0] *= 1 - lift * 0.7; // Common
        return w;
    }

    // --- Category bias (Boss favours replenishment — §5.1) --------------------------------------------------

    private static Item WeightedPickByCategory(
        IReadOnlyList<Item> band,
        RunNodeKind tier,
        IRandomSource rng
    )
    {
        double[] weights = band.Select(i => CategoryWeight(i.Category, tier)).ToArray();
        double total = weights.Sum();
        double roll = rng.NextDouble() * total;
        double cumulative = 0;
        for (int i = 0; i < band.Count; i++)
        {
            cumulative += weights[i];
            if (roll < cumulative)
                return band[i];
        }
        return band[^1];
    }

    private static double CategoryWeight(ItemCategory category, RunNodeKind tier)
    {
        if (tier != RunNodeKind.BossBattle)
            return 1.0;

        return category switch
        {
            ItemCategory.Healing => 4.0,
            ItemCategory.Revive => 1.0, // Boss-only already = rare; not up-weighted (§5.1)
            ItemCategory.PpRestore => 2.0,
            ItemCategory.BattleStatBoost => 0.5,
            _ => 1.0,
        };
    }

    // --- Gold ----------------------------------------------------------------------------------------------

    private static int GoldBaseFor(RunNodeKind tier) =>
        tier switch
        {
            RunNodeKind.EliteBattle => EliteGoldBase,
            RunNodeKind.BossBattle => BossGoldBase,
            RunNodeKind.Treasure => TreasureGoldBase,
            RunNodeKind.Mystery => MysteryGoldBase,
            _ => WildGoldBase,
        };

    // Treasure/Mystery have no foe to scale off; run depth stands in for "level" instead.
    private static int DepthLevelProxy(int depth) => 5 + Math.Max(0, depth) * 2;

    /// <summary>The gold-bag option: <c>base × level × skew × rarityFactor</c> — formula → <c>ENCOUNTER_DESIGN.md
    /// §5.1</c>. <c>internal</c> so the rarity-scaling behaviour is directly unit-testable with a fixed seed.
    /// </summary>
    internal static int RollGoldBag(
        int baseAmount,
        int level,
        RewardRarity bestRarity,
        IRandomSource rng
    )
    {
        double u = Math.Min(rng.NextDouble(), rng.NextDouble());
        double skew = 0.5 + u * 2.5; // [0.5, 3.0), weighted toward the low end
        double passiveDrop = baseAmount * level * skew / 10.0;
        double rarityFactor = 1.0 + 0.25 * (int)bestRarity; // Common 1.0 … Epic 1.75
        return Math.Max(1, (int)Math.Round(passiveDrop * 2.0 * rarityFactor));
    }
}

/// <summary>What the stone roll needs; <paramref name="Force"/> is the Dev Mode override.</summary>
internal sealed record StoneStock(
    IReadOnlyList<Item> Stones,
    IReadOnlyList<PokemonEvolution> Edges,
    IEvolutionRules Rules,
    bool Force = false
);
