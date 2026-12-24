using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace PokeApiConnector.PokeAPI;

/// <summary>Turns a PokeAPI <c>/item</c> detail into our <see cref="Item"/>, and owns the Gen 1 item
/// roster (DATA_IMPORT.md §4.5).</summary>
public static class ItemMapper
{
    /// <summary>The Gen 1 battle-usable items and evolution stones, as PokeAPI item slugs (DATA_IMPORT.md §4.5).</summary>
    public static readonly IReadOnlySet<string> Gen1ItemNames = new HashSet<string>
    {
        // Poké Balls
        "poke-ball",
        "great-ball",
        "ultra-ball",
        "master-ball",
        "safari-ball",
        // Healing
        "potion",
        "super-potion",
        "hyper-potion",
        "max-potion",
        "full-restore",
        // Status cures
        "antidote",
        "burn-heal",
        "ice-heal",
        "awakening",
        "paralyze-heal",
        "full-heal",
        // Revival
        "revive",
        "max-revive",
        // PP restore
        "ether",
        "max-ether",
        "elixir",
        "max-elixir",
        // X-items
        "x-attack",
        "x-defense",
        "x-speed",
        "x-sp-atk",
        "x-accuracy",
        "dire-hit",
        "guard-spec",
        // Evolution stones
        "fire-stone",
        "water-stone",
        "thunder-stone",
        "leaf-stone",
        "moon-stone",
    };

    /// <summary>Gen 1 prices by slug (DATA_IMPORT.md §4.5).</summary>
    public static readonly IReadOnlyDictionary<string, int> Gen1Prices = new Dictionary<string, int>
    {
        ["poke-ball"] = 200,
        ["great-ball"] = 600,
        ["ultra-ball"] = 1200,
        ["master-ball"] = 0,
        ["safari-ball"] = 1000,
        ["potion"] = 300,
        ["super-potion"] = 700,
        ["hyper-potion"] = 1500,
        ["max-potion"] = 2500,
        ["full-restore"] = 3000,
        ["antidote"] = 100,
        ["burn-heal"] = 250,
        ["ice-heal"] = 250,
        ["awakening"] = 200,
        ["paralyze-heal"] = 200,
        ["full-heal"] = 600,
        ["revive"] = 1500,
        ["max-revive"] = 4000,
        ["ether"] = 0,
        ["max-ether"] = 0,
        ["elixir"] = 0,
        ["max-elixir"] = 0,
        ["x-attack"] = 500,
        ["x-defense"] = 550,
        ["x-speed"] = 350,
        ["x-sp-atk"] = 350,
        ["x-accuracy"] = 950,
        ["dire-hit"] = 650,
        ["guard-spec"] = 700,
        ["fire-stone"] = 2100,
        ["water-stone"] = 2100,
        ["thunder-stone"] = 2100,
        ["leaf-stone"] = 2100,
        ["moon-stone"] = 0,
    };

    /// <summary>Each item's Gen 1 effect, from pokered (DATA_IMPORT.md §4.5).</summary>
    public static readonly IReadOnlyDictionary<string, string> Gen1Descriptions = new Dictionary<
        string,
        string
    >
    {
        ["poke-ball"] = "Tries to catch a wild Pokémon.",
        ["great-ball"] = "Tries to catch a wild Pokémon, with better odds than a Poké Ball.",
        ["ultra-ball"] = "Tries to catch a wild Pokémon, with better odds than a Poké Ball.",
        ["master-ball"] = "Catches a wild Pokémon every time.",
        ["safari-ball"] = "Tries to catch a wild Pokémon, with the same odds as an Ultra Ball.",
        ["potion"] = "Restores 20 HP.",
        ["super-potion"] = "Restores 50 HP.",
        ["hyper-potion"] = "Restores 200 HP.",
        ["max-potion"] = "Restores HP to full.",
        ["full-restore"] = "Restores HP to full and cures any status ailment, but not confusion.",
        ["antidote"] = "Cures poison.",
        ["burn-heal"] = "Cures a burn.",
        ["ice-heal"] = "Cures freezing.",
        ["awakening"] = "Cures sleep.",
        ["paralyze-heal"] = "Cures paralysis.",
        ["full-heal"] = "Cures any status ailment, but not confusion.",
        ["revive"] = "Revives with half HP.",
        ["max-revive"] = "Revives with full HP.",
        ["ether"] = "Restores 10 PP for one move.",
        ["max-ether"] = "Restores PP to full for one move.",
        ["elixir"] = "Restores 10 PP for each move.",
        ["max-elixir"] = "Restores PP to full for each move.",
        ["x-attack"] = "Raises Attack by one stage in battle.",
        ["x-defense"] = "Raises Defense by one stage in battle.",
        ["x-speed"] = "Raises Speed by one stage in battle.",
        ["x-sp-atk"] = "Raises Special by one stage in battle.",
        ["x-accuracy"] = "The user's moves skip the accuracy check until it switches out.",
        ["dire-hit"] =
            "Pumps up the user, but a bug usually makes its critical hits a quarter as likely until it switches out.",
        ["guard-spec"] = "Stops status moves that lower the user's stats until it switches out.",
        ["fire-stone"] = "Evolves Vulpix, Growlithe and Eevee.",
        ["water-stone"] = "Evolves Poliwhirl, Shellder, Staryu and Eevee.",
        ["thunder-stone"] = "Evolves Pikachu and Eevee.",
        ["leaf-stone"] = "Evolves Gloom, Weepinbell and Exeggcute.",
        ["moon-stone"] = "Evolves Nidorina, Nidorino, Clefairy and Jigglypuff.",
    };

    public static Item MapToItem(PokeApiItem pokeItem)
    {
        Item item = new Item
        {
            Id = pokeItem.Id,
            Name = pokeItem.Name,
            Category = MapCategory(pokeItem.Category?.Name),
            Cost =
                pokeItem.Name is { } slug && Gen1Prices.TryGetValue(slug, out int price)
                    ? price
                    : throw new InvalidOperationException(
                        $"Item '{pokeItem.Name}' has no Gen 1 price in ItemMapper.Gen1Prices."
                    ),
            FlingPower = pokeItem.FlingPower,
            Description = Gen1Descriptions[pokeItem.Name!],
            SpriteUrl = pokeItem.Sprites?.Default,
        };

        ApplyGen1Gameplay(item);
        return item;
    }

    // Our coarse grouping from PokeAPI's finer item-category names.
    private static ItemCategory MapCategory(string? pokeApiCategory) =>
        pokeApiCategory switch
        {
            "standard-balls" or "special-balls" => ItemCategory.Ball,
            "healing" => ItemCategory.Healing,
            "status-cures" => ItemCategory.StatusCure,
            "revival" => ItemCategory.Revive,
            "pp-recovery" => ItemCategory.PpRestore,
            "stat-boosts" => ItemCategory.BattleStatBoost,
            "evolution" => ItemCategory.EvolutionStone,
            _ => ItemCategory.Other,
        };

    /// <summary>Gen 1 gameplay numbers PokeAPI can't express, by item name (DATA_IMPORT.md §4.5).</summary>
    private static void ApplyGen1Gameplay(Item item)
    {
        switch (item.Name)
        {
            case "master-ball":
                item.CatchesAlways = true;
                break;

            // Healing — fixed HP
            case "potion":
                item.HealAmount = 20;
                break;
            case "super-potion":
                item.HealAmount = 50;
                break;
            case "hyper-potion":
                item.HealAmount = 200;
                break;
            case "max-potion":
                item.HealsAllHp = true;
                break;
            case "full-restore":
                item.HealsAllHp = true;
                item.CuresAllStatus = true;
                break;

            // Status cures — single status
            case "antidote":
                item.CuredStatus = StatusCondition.Poison;
                break;
            case "burn-heal":
                item.CuredStatus = StatusCondition.Burn;
                break;
            case "ice-heal":
                item.CuredStatus = StatusCondition.Freeze;
                break;
            case "awakening":
                item.CuredStatus = StatusCondition.Sleep;
                break;
            case "paralyze-heal":
                item.CuredStatus = StatusCondition.Paralysis;
                break;
            case "full-heal":
                item.CuresAllStatus = true;
                break;

            case "revive":
                item.RevivePercent = 50;
                break;
            case "max-revive":
                item.RevivePercent = 100;
                break;

            // PP restore — Ether/Max Ether target one move; Elixir/Max Elixir restore every move.
            case "ether":
                item.PpRestoreAmount = 10;
                break;
            case "max-ether":
                item.RestoresAllPp = true;
                break;
            case "elixir":
                item.PpRestoreAmount = 10;
                item.RestoresPpAllMoves = true;
                break;
            case "max-elixir":
                item.RestoresAllPp = true;
                item.RestoresPpAllMoves = true;
                break;

            // X-items — raise one stat by one stage in battle (Gen 1's X Special is the slug "x-sp-atk").
            case "x-attack":
                item.StatBoostStat = StageStat.Attack;
                item.StatBoostStages = 1;
                break;
            case "x-defense":
                item.StatBoostStat = StageStat.Defense;
                item.StatBoostStages = 1;
                break;
            case "x-speed":
                item.StatBoostStat = StageStat.Speed;
                item.StatBoostStages = 1;
                break;
            case "x-sp-atk":
                item.StatBoostStat = StageStat.Special;
                item.StatBoostStages = 1;
                break;
            case "x-accuracy":
                item.StatBoostStat = StageStat.Accuracy;
                item.StatBoostStages = 1;
                break;
            case "dire-hit":
                item.BoostsCrit = true;
                break;
            case "guard-spec":
                item.SetsMist = true;
                break;
        }
    }
}
