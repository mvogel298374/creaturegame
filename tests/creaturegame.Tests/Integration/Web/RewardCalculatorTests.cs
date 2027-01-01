using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Items;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// The run economy's reward policy (<see cref="RewardCalculator"/>) — the drop rates / rarity curve / gold
/// curve / item eligibility behind <see cref="RunDirector"/>'s injected reward supplier. Run-layer roguelite
/// tuning, unit-tested like <see cref="EncounterFactory.ScaleWildLevel"/>: pins the <em>shape</em> (rarity
/// climbs with tier and depth, every option comes from the usable pool, a Boss always rewards and skews toward
/// replenishment, the gold bag is always offered) without over-fitting the provisional weights, plus seeded
/// reproducibility.
/// </summary>
public class RewardCalculatorTests
{
    private static Item MakeItem(int id, ItemCategory category, int cost, string? name = null) =>
        new()
        {
            Id = id,
            Name = name ?? $"item{id}",
            Category = category,
            Cost = cost,
        };

    // A catalog spanning every category, including Ball/Other (still dead loot — no in-battle effect) and Revive
    // (eligible now, but a Boss-reward-only drop — the reward roll further restricts it), across all four bands.
    private static IReadOnlyList<Item> FullCatalog() =>
        [
            MakeItem(1, ItemCategory.Healing, 200), // Common
            MakeItem(2, ItemCategory.Healing, 1500), // Rare
            MakeItem(3, ItemCategory.Healing, 3000), // Epic
            MakeItem(4, ItemCategory.StatusCure, 200), // Common
            MakeItem(5, ItemCategory.PpRestore, 1200), // Uncommon
            MakeItem(6, ItemCategory.BattleStatBoost, 1000), // Uncommon
            MakeItem(7, ItemCategory.Ball, 200),
            MakeItem(8, ItemCategory.Revive, 1500), // Rare band — Boss reward + shop only
            MakeItem(9, ItemCategory.Other, 50),
            MakeItem(10, ItemCategory.Revive, 4000), // Max Revive: Epic band, same channels as Revive
        ];

    [Fact]
    public void UsableItems_KeepsEffectCategoriesInclRevive_ExcludesBallAndOther()
    {
        // Revive is pool-eligible (it feeds the shop, and Boss rewards); only Ball (catch) and Other stay out.
        var usable = RewardCalculator.UsableItems(FullCatalog());

        Assert.Equal(
            new[] { 1, 2, 3, 4, 5, 6, 8, 10 },
            usable.Select(i => i.Id).OrderBy(x => x).ToArray()
        );
        Assert.DoesNotContain(usable, i => i.Category is ItemCategory.Ball or ItemCategory.Other);
    }

    [Fact]
    public void UsableItems_FiltersByCategoryAlone_NotByItemName()
    {
        // Which items belong to the generation is IContentScope's question, never a name match here.
        IReadOnlyList<Item> catalog =
        [
            MakeItem(1, ItemCategory.Healing, 200),
            MakeItem(62, ItemCategory.Revive, 2000, name: "revive"),
            MakeItem(63, ItemCategory.Revive, 4000, name: "max-revive"),
        ];

        var usable = RewardCalculator.UsableItems(catalog);

        Assert.Equal(new[] { 1, 62, 63 }, usable.Select(i => i.Id).OrderBy(x => x).ToArray());
    }

    [Theory]
    [InlineData(8)] // Revive
    [InlineData(10)] // Max Revive
    public void RollRewardChoice_OffersRevive_OnBossNodes(int reviveId)
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var rng = new SeededRandomSource(31);
        bool sawRevive = false;
        for (int i = 0; i < 500 && !sawRevive; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.BossBattle, EnemyLevel: 40, Depth: 4),
                usable,
                rng
            );
            sawRevive = choice.Options.OfType<ItemRewardOption>().Any(o => o.ItemId == reviveId);
        }
        Assert.True(sawRevive, "a Boss reward should surface a Revive within many rolls");
    }

    [Theory]
    [InlineData(RunNodeKind.WildBattle)]
    [InlineData(RunNodeKind.EliteBattle)]
    [InlineData(RunNodeKind.Treasure)]
    [InlineData(RunNodeKind.Mystery)]
    public void RollRewardChoice_NeverOffersRevive_OnNonBossNodes(RunNodeKind tier)
    {
        // No non-Boss reward node ever hands out a Revive (id 8) or a Max Revive (id 10).
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var rng = new SeededRandomSource(52);
        for (int i = 0; i < 3000; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(tier, EnemyLevel: 40, Depth: 8),
                usable,
                rng
            );
            Assert.DoesNotContain(
                choice.Options.OfType<ItemRewardOption>(),
                o => o.ItemId is 8 or 10
            );
        }
    }

    // --- Rarity classification & roll ------------------------------------------------------------------------

    [Theory]
    [InlineData(200, RewardRarity.Common)]
    [InlineData(400, RewardRarity.Common)]
    [InlineData(700, RewardRarity.Uncommon)]
    [InlineData(1200, RewardRarity.Uncommon)]
    [InlineData(1500, RewardRarity.Rare)]
    [InlineData(2500, RewardRarity.Rare)]
    [InlineData(3000, RewardRarity.Epic)]
    [InlineData(4500, RewardRarity.Epic)]
    public void RarityOf_ClassifiesByCostBand(int cost, RewardRarity expected)
    {
        Assert.Equal(expected, RewardCalculator.RarityOf(MakeItem(1, ItemCategory.Healing, cost)));
    }

    [Theory]
    [InlineData(350, RewardRarity.Uncommon)] // X Speed / X Special — Common by price, floored
    [InlineData(950, RewardRarity.Uncommon)] // X Accuracy
    [InlineData(1500, RewardRarity.Rare)] // the floor never lowers a band
    public void RarityOf_BattleStatBoosts_AreAtLeastUncommon(int cost, RewardRarity expected)
    {
        Assert.Equal(
            expected,
            RewardCalculator.RarityOf(MakeItem(1, ItemCategory.BattleStatBoost, cost))
        );
    }

    [Theory]
    [InlineData(false, false, RewardRarity.Rare)] // Ether: one move, 10 PP
    [InlineData(true, false, RewardRarity.Epic)] // Max Ether
    [InlineData(false, true, RewardRarity.Epic)] // Elixir
    [InlineData(true, true, RewardRarity.Epic)] // Max Elixir
    public void RarityOf_UnsoldPpItems_TakeTheirFixedRarity(
        bool restoresAllPp,
        bool allMoves,
        RewardRarity expected
    )
    {
        var item = MakeItem(1, ItemCategory.PpRestore, 0);
        item.RestoresAllPp = restoresAllPp;
        item.RestoresPpAllMoves = allMoves;

        Assert.Equal(expected, RewardCalculator.RarityOf(item));
        Assert.True(RewardCalculator.IsLootOnly(item));
    }

    [Fact]
    public void RollRarity_SkewsHigherForBetterTiers_AtTheSameDepth()
    {
        // Rarer = more likely on a better node. Over a fixed seeded stream, the share of rolls landing Rare-or-
        // better climbs Wild → Elite → Boss. Pins the ordering, not the exact rates.
        double wild = HighRarityRate(RunNodeKind.WildBattle, depth: 0);
        double elite = HighRarityRate(RunNodeKind.EliteBattle, depth: 0);
        double boss = HighRarityRate(RunNodeKind.BossBattle, depth: 0);

        Assert.True(elite > wild, $"Elite {elite:P0} should out-rank Wild {wild:P0}");
        Assert.True(boss > elite, $"Boss {boss:P0} should out-rank Elite {elite:P0}");
    }

    [Fact]
    public void RollRarity_SkewsHigherWithDepth_AtTheSameTier()
    {
        double shallow = HighRarityRate(RunNodeKind.WildBattle, depth: 0);
        double deep = HighRarityRate(RunNodeKind.WildBattle, depth: 25);

        Assert.True(deep > shallow, $"deep {deep:P0} should out-rank shallow {shallow:P0}");
    }

    // Share of rarity rolls landing Rare or Epic over a fixed seeded stream.
    private static double HighRarityRate(RunNodeKind tier, int depth)
    {
        var rng = new SeededRandomSource(1234);
        int high = 0;
        const int n = 20000;
        for (int i = 0; i < n; i++)
            if (RewardCalculator.RollRarity(tier, depth, rng) >= RewardRarity.Rare)
                high++;
        return (double)high / n;
    }

    // --- The pick-one-of-N choice ---------------------------------------------------------------------------

    [Fact]
    public void RollRewardChoice_AlwaysOffersAGoldBag_AndOnlyUsableItems()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var usableIds = usable.Select(i => i.Id).ToHashSet();
        var rng = new SeededRandomSource(7);

        for (int i = 0; i < 3000; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.BossBattle, EnemyLevel: 40, Depth: 3),
                usable,
                rng
            );
            Assert.NotEmpty(choice.Options);
            // Exactly one gold bag, always present (the escape hatch).
            Assert.Single(choice.Options.OfType<GoldRewardOption>());
            Assert.All(choice.Options.OfType<GoldRewardOption>(), g => Assert.True(g.Gold > 0));
            // Every item option is a real usable item, and the two items are distinct.
            var items = choice.Options.OfType<ItemRewardOption>().ToList();
            Assert.All(items, it => Assert.Contains(it.ItemId, usableIds));
            Assert.Equal(items.Count, items.Select(it => it.ItemId).Distinct().Count());
        }
    }

    [Fact]
    public void RollRewardChoice_Boss_AlwaysRewards_WildSometimesWhiffs()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var rng = new SeededRandomSource(99);

        int bossEmpty = 0,
            wildEmpty = 0;
        for (int i = 0; i < 5000; i++)
        {
            if (
                RewardCalculator
                    .RollRewardChoice(new RewardContext(RunNodeKind.BossBattle, 40, 2), usable, rng)
                    .IsEmpty
            )
                bossEmpty++;
            if (
                RewardCalculator
                    .RollRewardChoice(new RewardContext(RunNodeKind.WildBattle, 40, 2), usable, rng)
                    .IsEmpty
            )
                wildEmpty++;
        }

        Assert.Equal(0, bossEmpty); // a Boss always rewards — no drop-chance gate
        Assert.True(wildEmpty > 0, "a wild win should sometimes whiff (the drop-chance gate)");
    }

    [Fact]
    public void RollRewardChoice_Treasure_NeverWhiffs_AndMysterySometimesDoes()
    {
        // The two non-battle interaction nodes have distinct guarantees: a Treasure chest always rewards (never
        // RewardChoice.None), while a Mystery is the wildcard — it whiffs at ~1 − MysteryRewardChance (0.3).
        // Boss/Wild are covered above; these pin the Treasure/Mystery dispatch arms of RollRewardChoice directly
        // (RunDirectorNodeTests only exercises them via a hand-built RewardChoice, never the real policy).
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var rng = new SeededRandomSource(4321);

        int treasureEmpty = 0,
            mysteryEmpty = 0;
        const int n = 5000;
        for (int i = 0; i < n; i++)
        {
            if (
                RewardCalculator
                    .RollRewardChoice(new RewardContext(RunNodeKind.Treasure, 0, 3), usable, rng)
                    .IsEmpty
            )
                treasureEmpty++;
            if (
                RewardCalculator
                    .RollRewardChoice(new RewardContext(RunNodeKind.Mystery, 0, 3), usable, rng)
                    .IsEmpty
            )
                mysteryEmpty++;
        }

        Assert.Equal(0, treasureEmpty); // a chest is never empty-handed
        // Mystery whiff rate lands near 1 − 0.7 = 0.30 (wide band — pins the wildcard downside, not the exact rate).
        double mysteryWhiffRate = (double)mysteryEmpty / n;
        Assert.InRange(mysteryWhiffRate, 0.25, 0.35);
    }

    [Fact]
    public void RollGoldBag_ScalesWithBestOfferedRarity()
    {
        // The headline "pass up a stronger item and the gold bag pays more" behaviour. Same seed for both calls
        // so the low-biased skew draw is identical — isolating the rarity factor — so an Epic-best bag must beat
        // a Common-best one at equal base/level.
        int commonBag = RewardCalculator.RollGoldBag(
            baseAmount: 16,
            level: 40,
            RewardRarity.Common,
            new SeededRandomSource(77)
        );
        int epicBag = RewardCalculator.RollGoldBag(
            baseAmount: 16,
            level: 40,
            RewardRarity.Epic,
            new SeededRandomSource(77)
        );

        Assert.True(
            epicBag > commonBag,
            $"an Epic-best gold bag ({epicBag}) should beat a Common-best one ({commonBag}) at equal base/level/seed"
        );
    }

    [Fact]
    public void RollRewardChoice_Boss_SkewsItemsTowardReplenishment_UnlikeAWildWin()
    {
        // A band of equally-priced Healing vs BattleStatBoost items (so cost/rarity can't differentiate them):
        // a Boss's category bias should surface Healing far more than stat items, while a wild win — uniform
        // within the band — offers them at roughly even rates. Pins the "Boss leans max-heals" addendum.
        IReadOnlyList<Item> pool =
        [
            MakeItem(1, ItemCategory.Healing, 1500),
            MakeItem(2, ItemCategory.Healing, 1500),
            MakeItem(3, ItemCategory.Healing, 1500),
            MakeItem(4, ItemCategory.BattleStatBoost, 1500),
            MakeItem(5, ItemCategory.BattleStatBoost, 1500),
            MakeItem(6, ItemCategory.BattleStatBoost, 1500),
        ];

        var (bossHeal, bossStat) = CountItemCategories(RunNodeKind.BossBattle, pool);
        var (wildHeal, wildStat) = CountItemCategories(RunNodeKind.WildBattle, pool);

        // Boss: replenishment dominates (weight 4.0 Healing vs 0.5 BattleStatBoost).
        Assert.True(
            bossHeal > bossStat * 2,
            $"Boss should skew to Healing: {bossHeal} heal vs {bossStat} stat"
        );
        // Wild: no category bias, so the two are close (Healing not more than ~1.5× the stat items).
        Assert.True(
            wildHeal < wildStat * 2,
            $"Wild should be roughly even: {wildHeal} heal vs {wildStat} stat"
        );
    }

    private static (int heal, int stat) CountItemCategories(
        RunNodeKind tier,
        IReadOnlyList<Item> pool
    )
    {
        var byId = pool.ToDictionary(i => i.Id);
        var rng = new SeededRandomSource(2024);
        int heal = 0,
            stat = 0;
        for (int i = 0; i < 4000; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(tier, EnemyLevel: 40, Depth: 0),
                pool,
                rng
            );
            foreach (var item in choice.Options.OfType<ItemRewardOption>())
            {
                var cat = byId[item.ItemId].Category;
                if (cat == ItemCategory.Healing)
                    heal++;
                else if (cat == ItemCategory.BattleStatBoost)
                    stat++;
            }
        }
        return (heal, stat);
    }

    [Fact]
    public void RollRewardChoice_WithSingleItemPool_StillOffersItemPlusGold()
    {
        // Only one usable item → the choice can't offer two distinct items; it narrows to that item + the gold
        // bag (never an empty or duplicate choice).
        IReadOnlyList<Item> pool = [MakeItem(1, ItemCategory.Healing, 200)];
        var rng = new SeededRandomSource(5);

        var choice = RewardCalculator.RollRewardChoice(
            new RewardContext(RunNodeKind.BossBattle, 40, 1),
            pool,
            rng
        );

        Assert.Equal(2, choice.Options.Count);
        Assert.Single(choice.Options.OfType<ItemRewardOption>());
        Assert.Single(choice.Options.OfType<GoldRewardOption>());
    }

    [Fact]
    public void RollRewardChoice_IsReproducibleFromSeed()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var ctx = new RewardContext(RunNodeKind.BossBattle, EnemyLevel: 40, Depth: 4);

        var a = RewardCalculator.RollRewardChoice(ctx, usable, new SeededRandomSource(123));
        var b = RewardCalculator.RollRewardChoice(ctx, usable, new SeededRandomSource(123));

        Assert.Equal(Describe(a), Describe(b));
    }

    // A stable string signature of a choice's options, for seeded-reproducibility comparison.
    private static string Describe(RewardChoice choice) =>
        string.Join(
            "|",
            choice.Options.Select(o =>
                o switch
                {
                    ItemRewardOption i => $"item:{i.ItemId}:{i.Rarity}",
                    GoldRewardOption g => $"gold:{g.Gold}",
                    _ => "?",
                }
            )
        );

    // --- Quick Heal (smart-random) -------------------------------------------------------------------------

    private static PlayerCondition Cond(
        int cur,
        int max,
        bool status = false,
        double lowPp = 1.0
    ) => new(cur, max, status, lowPp);

    [Fact]
    public void TryRollHeal_ReturnsNull_WithoutCondition()
    {
        // Condition-less callers (the legacy chain, existing tests) never see a heal option.
        Assert.Null(RewardCalculator.TryRollHeal(null, new SeededRandomSource(1)));
    }

    [Fact]
    public void TryRollHeal_ReturnsNull_WhenFullyHealthy()
    {
        // Full HP, no status, full PP → nothing to restore → never a dead option, whatever the roll.
        var healthy = Cond(50, 50);
        for (int seed = 0; seed < 50; seed++)
            Assert.Null(RewardCalculator.TryRollHeal(healthy, new SeededRandomSource(seed)));
    }

    [Fact]
    public void TryRollHeal_FiresForAStrongMajority_WhenBadlyHurt()
    {
        // Smart: a badly-hurt creature is offered the heal far more often than a healthy one (which is never).
        var hurt = Cond(3, 50);
        var rng = new SeededRandomSource(99);
        int fired = 0;
        for (int i = 0; i < 400; i++)
            if (RewardCalculator.TryRollHeal(hurt, rng) is not null)
                fired++;
        Assert.True(fired > 250, $"expected a strong majority when badly hurt, got {fired}/400");
    }

    [Fact]
    public void TryRollHeal_HpRestoreNeverExceedsMissing()
    {
        var hurt = Cond(40, 50); // 10 missing
        var rng = new SeededRandomSource(7);
        for (int i = 0; i < 400; i++)
        {
            var heal = RewardCalculator.TryRollHeal(hurt, rng);
            if (heal is not null)
                Assert.InRange(heal.HpRestore, 1, 10);
        }
    }

    [Fact]
    public void TryRollHeal_SetsOnlyTheApplicableComponents()
    {
        // Statused + low PP but full HP → HP component off, status + PP on (adaptive, not a blanket heal).
        var rng = new SeededRandomSource(3);
        HealRewardOption? heal = null;
        for (int i = 0; i < 100 && heal is null; i++)
            heal = RewardCalculator.TryRollHeal(Cond(50, 50, status: true, lowPp: 0.1), rng);

        Assert.NotNull(heal);
        Assert.Equal(0, heal!.HpRestore); // full HP → no HP restore
        Assert.True(heal.CureStatus);
        Assert.True(heal.RestoreLowPp);
    }

    [Fact]
    public void RollRewardChoice_CanOfferQuickHeal_WhenConditionShowsNeed()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var needy = Cond(2, 50, status: true, lowPp: 0.1);
        var rng = new SeededRandomSource(11);
        bool sawHeal = false;
        for (int i = 0; i < 200 && !sawHeal; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.Treasure, 0, 2, needy),
                usable,
                rng
            );
            sawHeal = choice.Options.OfType<HealRewardOption>().Any();
        }
        Assert.True(
            sawHeal,
            "a needy player should be offered a Quick Heal within many reward rolls"
        );
    }

    [Fact]
    public void RollRewardChoice_NeverOffersQuickHeal_OnBossNodes_EvenWhenNeedy()
    {
        // Boss rewards stay elevated (all items/gold) and a full-heal Poké Center follows the Boss anyway, so a
        // Boss node never rolls Quick Heal — even for a badly-hurt creature that would trigger it elsewhere.
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var needy = Cond(1, 50, status: true, lowPp: 0.05);
        var rng = new SeededRandomSource(77);
        for (int i = 0; i < 300; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.BossBattle, 40, 3, needy),
                usable,
                rng
            );
            Assert.Empty(choice.Options.OfType<HealRewardOption>());
        }
    }

    [Fact]
    public void RollRewardChoice_NeverOffersQuickHeal_WithoutCondition()
    {
        // Existing condition-less behaviour is preserved: no heal option ever leaks into those choices.
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var rng = new SeededRandomSource(4);
        for (int i = 0; i < 200; i++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.Treasure, 0, 2),
                usable,
                rng
            );
            Assert.Empty(choice.Options.OfType<HealRewardOption>());
        }
    }

    // --- Move-teach (TM/HM — Move-Teach Rewards) -------------------------------------------------------------

    private static Attack MakeMove(int id, string name, DamageType type, int power = 40) =>
        new()
        {
            Id = id,
            Name = name,
            DamageType = type,
            BaseDamage = power,
            Accuracy = 100,
            PowerPointsMax = 15,
        };

    private static Creature MakeMember(string name, int speciesId, DamageType type1) =>
        new(name)
        {
            SpeciesId = speciesId,
            Type1 = type1,
            Level = 20,
        };

    [Fact]
    public void RollMoveTeachOption_ReturnsNull_WhenTheDictionaryIsEmpty()
    {
        var party = new Party(MakeMember("CHARMANDER", 4, DamageType.Fire));
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };

        var option = RewardCalculator.RollMoveTeachOption(
            party,
            moves,
            new Dictionary<int, IReadOnlyList<int>>(),
            new SeededRandomSource(1)
        );

        Assert.Null(option);
    }

    [Fact]
    public void RollMoveTeachOption_NeverOffersAMove_WithNoMachineRowForTheSpecies()
    {
        // The legality dictionary carries a real move for a DIFFERENT species (id 5) than the one in the party
        // (id 4) — the quirk this pins: a species' own Gen 1 Machine learnset is the only door in, so no
        // candidate is ever built from another species' legality leaking across.
        var party = new Party(MakeMember("CHARMANDER", 4, DamageType.Fire));
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [5] = [7] };

        var option = RewardCalculator.RollMoveTeachOption(
            party,
            moves,
            machineMoves,
            new SeededRandomSource(1)
        );

        Assert.Null(option);
    }

    [Fact]
    public void RollMoveTeachOption_ExcludesAMemberThatAlreadyKnowsTheMove()
    {
        var member = MakeMember("CHARMANDER", 4, DamageType.Fire);
        var move = MakeMove(7, "Flamethrower", DamageType.Fire, 95);
        member.AddAttack(move); // already knows it — legal, but not a fresh teach
        var party = new Party(member);
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [4] = [7] };

        var option = RewardCalculator.RollMoveTeachOption(
            party,
            [move],
            machineMoves,
            new SeededRandomSource(1)
        );

        Assert.Null(option); // the only member in range is already-knows, so no candidate at all
    }

    [Fact]
    public void RollMoveTeachOption_TrustsWhateverLegalityDictionaryItsGiven_HmExclusionIsUpstream()
    {
        // The HM exclusion moved to EncounterFactory.LoadMachineLearnsetsAsync (off GenerationProfile.HmMoveIds
        // — see EncounterFactoryGenerationProfileTests for that falsification leg), so RollMoveTeachOption no
        // longer filters by move id itself — it trusts the dictionary it's handed. This documents that contract
        // rather than re-testing an exclusion that no longer lives here: a dictionary entry (even Surf, a real
        // Gen 1 HM) is offered exactly as given.
        var squirtle = MakeMember("SQUIRTLE", 7, DamageType.Water);
        var party = new Party(squirtle);
        var surf = MakeMove(57, "Surf", DamageType.Water, 90);
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [7] = [57] };

        var option = RewardCalculator.RollMoveTeachOption(
            party,
            [surf],
            machineMoves,
            new SeededRandomSource(1)
        );

        Assert.NotNull(option);
        Assert.Equal(surf.Id, option!.Move.Id);
    }

    [Fact]
    public void RollMoveTeachOption_MarksOnlyTheEligibleMembersSlotAble()
    {
        // Slot 0 (Charmander) can legally learn Flamethrower and doesn't know it yet — ABLE. Slot 1 (Bulbasaur)
        // has no Machine row for it at all — NOT ABLE, a different reason than "already knows it" but the same
        // false verdict.
        var charmander = MakeMember("CHARMANDER", 4, DamageType.Fire);
        var bulbasaur = MakeMember("BULBASAUR", 1, DamageType.Grass);
        var party = new Party(charmander);
        party.Add(bulbasaur);
        var move = MakeMove(7, "Flamethrower", DamageType.Fire, 95);
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [4] = [7] };

        var option = RewardCalculator.RollMoveTeachOption(
            party,
            [move],
            machineMoves,
            new SeededRandomSource(1)
        );

        Assert.NotNull(option);
        Assert.Equal(move.Id, option!.Move.Id);
        Assert.True(option.AbleBySlot[0]);
        Assert.False(option.AbleBySlot[1]);
    }

    // --- Gold-rarity scaling for a move-teach pick (requirements-review, 2026-09-28) ------------------------

    [Fact]
    public void ResolveBestRarity_TreatsMoveTeachAsRare_WhenNoItemSurvives()
    {
        var move = MakeMove(7, "Flamethrower", DamageType.Fire, 95);
        var options = new List<RewardOption> { new MoveTeachRewardOption(move, [true]) };

        Assert.Equal(RewardRarity.Rare, RewardCalculator.ResolveBestRarity(options));
    }

    [Fact]
    public void ResolveBestRarity_AnEpicItemStillBeatsAMoveTeachsRareFloor()
    {
        var move = MakeMove(7, "Flamethrower", DamageType.Fire, 95);
        var options = new List<RewardOption>
        {
            new MoveTeachRewardOption(move, [true]),
            new ItemRewardOption(1, "Full Restore", RewardRarity.Epic),
        };

        Assert.Equal(RewardRarity.Epic, RewardCalculator.ResolveBestRarity(options));
    }

    [Fact]
    public void ResolveBestRarity_FallsBackToCommon_WhenNothingRolled()
    {
        Assert.Equal(RewardRarity.Common, RewardCalculator.ResolveBestRarity([]));
        Assert.Equal(
            RewardRarity.Common,
            RewardCalculator.ResolveBestRarity([new GoldRewardOption(10)])
        );
    }

    // --- Master Ball -----------------------------------------------------------------------------------------

    private static Item MasterBall() =>
        new()
        {
            Id = 11,
            Name = "master-ball",
            Category = ItemCategory.Ball,
            CatchesAlways = true,
        };

    [Fact]
    public void MasterBall_IsTheBallThatAlwaysCatches_AndNeverInTheOrdinaryPool()
    {
        var catalog = FullCatalog().Append(MasterBall()).ToList();

        Assert.Equal(11, RewardCalculator.MasterBall(catalog)?.Id);
        Assert.Null(RewardCalculator.MasterBall(FullCatalog()));
        Assert.DoesNotContain(RewardCalculator.UsableItems(catalog), i => i.Id == 11);
        Assert.Equal(RewardRarity.Epic, RewardCalculator.RarityOf(MasterBall()));
        Assert.True(RewardCalculator.IsLootOnly(MasterBall()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public void MasterBallChance_DoublesPerBossThatDidNotOfferToJoin_UpToCertainty(int depth)
    {
        double chance = RewardCalculator.MasterBallChance(depth, 0);

        Assert.InRange(chance, 0.01, 0.2);
        Assert.Equal(chance * 2, RewardCalculator.MasterBallChance(depth, 1), 10);
        Assert.Equal(chance * 4, RewardCalculator.MasterBallChance(depth, 2), 10);
        Assert.Equal(1.0, RewardCalculator.MasterBallChance(depth, 50));
        Assert.True(RewardCalculator.MasterBallChance(depth + 5, 0) > chance);
    }

    [Fact]
    public void BuildRewardSupplier_FindsTheCatalogsMasterBall_AndOffersItOnABoss()
    {
        var supplier = EncounterFactory.BuildRewardSupplier(
            [.. FullCatalog(), MasterBall()],
            [],
            new Dictionary<int, IReadOnlyList<int>>(),
            new StoneStock([], [], Gen1EvolutionRules.Instance)
        );

        var choice = supplier(
            new RewardContext(
                RunNodeKind.BossBattle,
                EnemyLevel: 40,
                Depth: 2,
                BossesWithoutJoinOffer: 50
            ),
            new SeededRandomSource(1)
        );

        Assert.True(choice.OffersMasterBall);
        Assert.Contains(choice.Options.OfType<ItemRewardOption>(), o => o.ItemId == 11);
    }

    [Theory]
    [InlineData(RunNodeKind.WildBattle)]
    [InlineData(RunNodeKind.EliteBattle)]
    [InlineData(RunNodeKind.Treasure)]
    [InlineData(RunNodeKind.Mystery)]
    public void RollRewardChoice_OffBoss_NeverOffersTheMasterBall(RunNodeKind tier)
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        for (int seed = 0; seed < 200; seed++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(tier, EnemyLevel: 40, Depth: 8, BossesWithoutJoinOffer: 50),
                usable,
                new SeededRandomSource(seed),
                masterBall: MasterBall()
            );
            Assert.False(choice.OffersMasterBall);
            Assert.DoesNotContain(choice.Options.OfType<ItemRewardOption>(), o => o.ItemId == 11);
        }
    }

    [Fact]
    public void RollRewardChoice_OnBoss_TheMasterBallTakesTheSecondSlot_AheadOfMoveTeach()
    {
        var party = new Party(MakeMember("CHARMANDER", 4, DamageType.Fire));
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [4] = [7] };
        var usable = RewardCalculator.UsableItems(FullCatalog());

        for (int seed = 0; seed < 200; seed++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(
                    RunNodeKind.BossBattle,
                    EnemyLevel: 40,
                    Depth: 2,
                    Party: party,
                    BossesWithoutJoinOffer: 50
                ),
                usable,
                new SeededRandomSource(seed),
                moves,
                machineMoves,
                MasterBall()
            );

            Assert.True(choice.OffersMasterBall);
            Assert.Equal(3, choice.Options.Count);
            Assert.NotEqual(11, Assert.IsType<ItemRewardOption>(choice.Options[0]).ItemId);
            var ball = Assert.IsType<ItemRewardOption>(choice.Options[1]);
            Assert.Equal((11, RewardRarity.Epic), (ball.ItemId, ball.Rarity));
            Assert.IsType<GoldRewardOption>(choice.Options[2]);
        }
    }

    [Fact]
    public void RollRewardChoice_OnBoss_FlagsTheMasterBallExactlyWhenItIsOffered()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        int offered = 0;
        for (int seed = 0; seed < 1000; seed++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.BossBattle, EnemyLevel: 40, Depth: 4),
                usable,
                new SeededRandomSource(seed),
                masterBall: MasterBall()
            );
            bool present = choice.Options.OfType<ItemRewardOption>().Any(o => o.ItemId == 11);
            Assert.Equal(present, choice.OffersMasterBall);
            if (present)
                offered++;
        }
        Assert.InRange(offered, 1, 500);
    }

    // --- Boss Revive-slot protection (requirements-review, 2026-09-28) ---------------------------------------

    [Fact]
    public void RollRewardChoice_OnBoss_MoveTeachNeverDisplacesTheFirstItemSlot()
    {
        // The first Boss item slot is the one Revive can occupy; move-teach must always land in the second slot
        // instead, so a Boss roll's Revive odds are the same whether or not move-teach fires this time.
        var party = new Party(MakeMember("CHARMANDER", 4, DamageType.Fire));
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [4] = [7] };
        var usable = RewardCalculator.UsableItems(FullCatalog());
        bool sawMoveTeach = false;

        for (int seed = 0; seed < 200; seed++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.BossBattle, EnemyLevel: 40, Depth: 2, Party: party),
                usable,
                new SeededRandomSource(seed),
                moves,
                machineMoves
            );
            int moveTeachIndex = choice.Options.ToList().FindIndex(o => o is MoveTeachRewardOption);
            if (moveTeachIndex < 0)
                continue; // didn't fire this seed

            sawMoveTeach = true;
            Assert.NotEqual(0, moveTeachIndex); // never the first (Revive-eligible) slot
        }

        // At least one of 200 Boss seeds must have hit the 35% move-teach chance with this always-eligible
        // party, or the test would be vacuously true.
        Assert.True(sawMoveTeach);
    }

    [Fact]
    public void RollRewardChoice_OffBoss_MoveTeachAlwaysSitsAtIndexZeroWhenItFires()
    {
        // The Boss slot rule above is Boss-only — every other tier is Revive-ineligible regardless
        // (RollItemOption's own Boss-only gate), so move-teach keeps substituting the first slot there.
        var party = new Party(MakeMember("CHARMANDER", 4, DamageType.Fire));
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [4] = [7] };
        var usable = RewardCalculator.UsableItems(FullCatalog());
        bool sawMoveTeach = false;

        for (int seed = 0; seed < 200; seed++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.Treasure, EnemyLevel: 0, Depth: 2, Party: party),
                usable,
                new SeededRandomSource(seed),
                moves,
                machineMoves
            );
            int moveTeachIndex = choice.Options.ToList().FindIndex(o => o is MoveTeachRewardOption);
            if (moveTeachIndex < 0)
                continue;

            sawMoveTeach = true;
            Assert.Equal(0, moveTeachIndex);
        }

        Assert.True(sawMoveTeach);
    }

    [Fact]
    public void RollRewardChoice_WithNoEligibleMoveTeachCandidate_AlwaysFallsBackToAnOrdinaryItemRoll()
    {
        // An empty party/legality pairing must never roll a move-teach — it should behave exactly as if the
        // party parameter had been omitted entirely (the existing null-Party tests above).
        var party = new Party(MakeMember("CATERPIE", 10, DamageType.Bug)); // no Machine learnset at all
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };
        var machineMoves = new Dictionary<int, IReadOnlyList<int>>(); // nothing legal for anyone
        var usable = RewardCalculator.UsableItems(FullCatalog());

        for (int seed = 0; seed < 50; seed++)
        {
            var choice = RewardCalculator.RollRewardChoice(
                new RewardContext(RunNodeKind.BossBattle, EnemyLevel: 40, Depth: 2, Party: party),
                usable,
                new SeededRandomSource(seed),
                moves,
                machineMoves
            );
            Assert.Empty(choice.Options.OfType<MoveTeachRewardOption>());
            Assert.Contains(choice.Options, o => o is ItemRewardOption); // the first slot still rolled an item
        }
    }

    // --- Evolution stones ------------------------------------------------------------------------------------

    private static readonly RunNodeKind[] RewardTiers =
    [
        RunNodeKind.WildBattle,
        RunNodeKind.EliteBattle,
        RunNodeKind.BossBattle,
        RunNodeKind.Treasure,
        RunNodeKind.Mystery,
    ];

    private static StoneStock Stock(bool force = false) =>
        new(
            [
                MakeItem(82, ItemCategory.EvolutionStone, 2100, "fire-stone"),
                MakeItem(83, ItemCategory.EvolutionStone, 2100, "thunder-stone"),
            ],
            [StoneEdge(37, 38, 82), StoneEdge(133, 136, 82), StoneEdge(133, 135, 83)],
            Gen1EvolutionRules.Instance,
            force
        );

    private static PokemonEvolution StoneEdge(int from, int to, int stone) =>
        new()
        {
            FromSpeciesId = from,
            ToSpeciesId = to,
            Trigger = EvolutionTrigger.Stone,
            StoneItemId = stone,
        };

    [Fact]
    public void Stones_StayOutOfTheOrdinaryPool_WhichFeedsRewardsAndTheShop() =>
        Assert.Empty(RewardCalculator.UsableItems(Stock().Stones));

    [Fact]
    public void OfferableStones_FlagsExactlyTheMembersEachStoneEvolves_FaintedIncluded()
    {
        var party = new Party(MakeMember("BULBASAUR", 1, DamageType.Grass));
        party.Add(MakeMember("VULPIX", 37, DamageType.Fire));
        party.Add(MakeMember("EEVEE", 133, DamageType.Normal));
        party.Members[1].Attributes.HP = 0;
        Assert.False(party.Members[1].IsAlive());

        var offers = RewardCalculator.OfferableStones(party, Stock());

        Assert.Equal([82, 83], offers.Select(o => o.ItemId));
        Assert.Equal([false, true, true], offers[0].AbleBySlot);
        Assert.Equal([false, false, true], offers[1].AbleBySlot);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // the Dev Mode flag can't force one either
    public void RollRewardChoice_WithNoAbleMember_NeverOffersAStone_AndRollsTheSameReward(
        bool force
    )
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var party = new Party(MakeMember("BULBASAUR", 1, DamageType.Grass));
        foreach (var tier in RewardTiers)
            for (int seed = 0; seed < 300; seed++)
            {
                var ctx = new RewardContext(tier, EnemyLevel: 40, Depth: 3, Party: party);
                var with = RewardCalculator.RollRewardChoice(
                    ctx,
                    usable,
                    new SeededRandomSource(seed),
                    stones: Stock(force)
                );
                var without = RewardCalculator.RollRewardChoice(
                    ctx,
                    usable,
                    new SeededRandomSource(seed)
                );
                Assert.Empty(with.Options.OfType<StoneRewardOption>());
                Assert.Equal(without.Options, with.Options);
            }
    }

    [Theory]
    [InlineData(RunNodeKind.WildBattle)]
    [InlineData(RunNodeKind.EliteBattle)]
    [InlineData(RunNodeKind.Treasure)]
    [InlineData(RunNodeKind.Mystery)]
    [InlineData(RunNodeKind.BossBattle)]
    public void RollRewardChoice_OffersOnlyAnAbleStone_InTheMoveTeachSlot(RunNodeKind tier)
    {
        double chance = RewardCalculator.StoneChanceFor(tier);
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var party = new Party(MakeMember("VULPIX", 37, DamageType.Fire));
        int offered = 0;
        for (int seed = 0; seed < 2000; seed++)
        {
            var options = RewardCalculator
                .RollRewardChoice(
                    new RewardContext(tier, EnemyLevel: 40, Depth: 3, Party: party),
                    usable,
                    new SeededRandomSource(seed),
                    stones: Stock()
                )
                .Options.ToList();
            if (options.OfType<StoneRewardOption>().SingleOrDefault() is not { } stone)
                continue;
            offered++;
            Assert.Equal(82, stone.ItemId);
            Assert.Equal(tier == RunNodeKind.BossBattle ? 1 : 0, options.IndexOf(stone));
        }
        Assert.InRange(offered, 1, (int)(2000 * chance * 1.5));
    }

    [Fact]
    public void RollRewardChoice_ForcedStone_AppearsOnEveryRewardWhileAMemberIsAble()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var party = new Party(MakeMember("VULPIX", 37, DamageType.Fire));
        foreach (var tier in RewardTiers)
            for (int seed = 0; seed < 50; seed++)
            {
                var choice = RewardCalculator.RollRewardChoice(
                    new RewardContext(tier, EnemyLevel: 40, Depth: 3, Party: party),
                    usable,
                    new SeededRandomSource(seed),
                    stones: Stock(force: true)
                );
                Assert.Single(choice.Options.OfType<StoneRewardOption>());
            }
    }

    [Fact]
    public void RollRewardChoice_TheMoveTeachAndTheMasterBallBothOutrankAStone()
    {
        var usable = RewardCalculator.UsableItems(FullCatalog());
        var party = new Party(MakeMember("VULPIX", 37, DamageType.Fire));
        var moves = new[] { MakeMove(7, "Flamethrower", DamageType.Fire, 95) };
        var machineMoves = new Dictionary<int, IReadOnlyList<int>> { [37] = [7] };
        int stones = 0;
        int teaches = 0;
        for (int seed = 0; seed < 500; seed++)
        {
            RewardChoice Roll(StoneStock? stock) =>
                RewardCalculator.RollRewardChoice(
                    new RewardContext(
                        RunNodeKind.BossBattle,
                        EnemyLevel: 40,
                        Depth: 3,
                        Party: party
                    ),
                    usable,
                    new SeededRandomSource(seed),
                    moves,
                    machineMoves,
                    stones: stock
                );

            // The move-teach rolls before the stone, so without stones the same seed shows whether it hit.
            int teach = Roll(null).Options.OfType<MoveTeachRewardOption>().Count();
            var both = Roll(Stock()).Options;
            Assert.Equal(teach, both.OfType<MoveTeachRewardOption>().Count());
            int stone = both.OfType<StoneRewardOption>().Count();
            Assert.True(teach + stone <= 1);
            teaches += teach;
            stones += stone;

            var withBall = RewardCalculator.RollRewardChoice(
                new RewardContext(
                    RunNodeKind.BossBattle,
                    EnemyLevel: 40,
                    Depth: 3,
                    Party: party,
                    BossesWithoutJoinOffer: 50
                ),
                usable,
                new SeededRandomSource(seed),
                masterBall: MasterBall(),
                stones: Stock(force: true)
            );
            Assert.True(withBall.OffersMasterBall);
            Assert.Empty(withBall.Options.OfType<StoneRewardOption>());
        }
        Assert.True(stones > 0 && teaches > 0);
    }

    private static readonly StoryGym RockGym = new(
        "gym",
        "Gym",
        [DamageType.Rock],
        "badge",
        new StoryLeader(
            "Leader",
            95,
            14,
            1,
            0,
            MachineMoveId: 117,
            new TrainerDvs(8, 9, 8, 8, 8),
            Items: []
        )
    );

    private static RewardChoice GymChoice(
        int seed,
        IReadOnlyList<int> machines,
        Creature? joining = null,
        int bossesWithoutJoinOffer = 0,
        IReadOnlyList<Item>? usable = null
    ) =>
        RewardCalculator.RollGymChoice(
            new RewardContext(
                RunNodeKind.BossBattle,
                EnemyLevel: 14,
                Depth: 15,
                Party: new Party(MakeMember("BULBASAUR", 1, DamageType.Grass)),
                BossesWithoutJoinOffer: bossesWithoutJoinOffer
            ),
            RockGym,
            joining,
            usable ?? RewardCalculator.UsableItems(FullCatalog()),
            [
                MakeMove(117, "bide", DamageType.Normal, 0),
                MakeMove(157, "rock-slide", DamageType.Rock, 75),
                MakeMove(76, "solar-beam", DamageType.Grass, 120),
            ],
            new Dictionary<int, IReadOnlyList<int>> { [1] = machines },
            MasterBall(),
            new SeededRandomSource(seed)
        );

    [Theory]
    [InlineData(new[] { 117, 157, 76 }, "bide")]
    [InlineData(new[] { 157, 76 }, "rock-slide")]
    [InlineData(new[] { 76 }, "solar-beam")]
    public void RollGymChoice_OffersTheLeadersTm_ElseTheGymsType_ElseAnyUsable(
        int[] machines,
        string expected
    )
    {
        foreach (int seed in Enumerable.Range(0, 100))
            Assert.Equal(
                expected,
                Assert.IsType<MoveTeachRewardOption>(GymChoice(seed, machines).Options[0]).Move.Name
            );
    }

    [Fact]
    public void RollGymChoice_WithoutAnyUsableTm_OffersTwoDifferentItems()
    {
        foreach (int seed in Enumerable.Range(0, 200))
        {
            var options = GymChoice(seed, []).Options;

            Assert.Equal(3, options.Count);
            var items = options.OfType<ItemRewardOption>().Select(i => i.ItemId).ToList();
            Assert.Equal(2, items.Distinct().Count());
        }
    }

    [Fact]
    public void RollGymChoice_WithoutAnyItem_StillOffersGold()
    {
        foreach (int seed in Enumerable.Range(0, 50))
        {
            var options = GymChoice(seed, [], usable: []).Options;

            Assert.IsType<GoldRewardOption>(options[^1]);
            Assert.All(
                options.SkipLast(1),
                o => Assert.Equal(MasterBall().Id, Assert.IsType<ItemRewardOption>(o).ItemId)
            );
        }
    }

    [Fact]
    public void RollGymChoice_TheMasterBallDropsLikeAtABoss_ButNeverBesideThePokemon()
    {
        var onix = MakeMember("ONIX", 95, DamageType.Rock);
        foreach (int seed in Enumerable.Range(0, 50))
        {
            Assert.True(GymChoice(seed, [117], bossesWithoutJoinOffer: 50).OffersMasterBall);
            var withOnix = GymChoice(seed, [117], onix, bossesWithoutJoinOffer: 50);
            Assert.False(withOnix.OffersMasterBall);
            Assert.Same(onix, Assert.IsType<CreatureRewardOption>(withOnix.Options[1]).Creature);
        }
    }

    [Fact]
    public void RollGymChoice_PaysTwiceABossesGoldBag()
    {
        var onix = MakeMember("ONIX", 95, DamageType.Rock);
        foreach (int seed in Enumerable.Range(0, 50))
        {
            var rng = new SeededRandomSource(seed);
            rng.NextDouble(); // the TM pick
            int bossBag = RewardCalculator.RollGoldBag(16, 14, RewardRarity.Rare, rng);

            var gold = GymChoice(seed, [117], onix).Options.OfType<GoldRewardOption>().Single();

            Assert.Equal(2 * bossBag, gold.Gold);
        }
    }

    [Fact]
    public void ResolveBestRarity_CountsAPokemonAsRare() =>
        Assert.Equal(
            RewardRarity.Rare,
            RewardCalculator.ResolveBestRarity([new CreatureRewardOption(new Creature("ONIX"))])
        );

    [Fact]
    public void ResolveBestRarity_CountsAStoneAsRare() =>
        Assert.Equal(
            RewardRarity.Rare,
            RewardCalculator.ResolveBestRarity([new StoneRewardOption(82, "fire-stone", [true])])
        );
}
