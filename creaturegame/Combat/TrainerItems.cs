using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>What makes a trainer reach for an item. See GENERATION_SEAMS.md §2 (Trainer items).</summary>
public abstract record TrainerItemTrigger
{
    public abstract bool IsMet(Creature own);

    /// <summary>The Pokémon has a major status condition.</summary>
    public sealed record Statused : TrainerItemTrigger
    {
        public override bool IsMet(Creature own) => own.Battle.Status != StatusCondition.None;
    }

    /// <summary>HP is below max HP over <paramref name="Divisor"/>, rounded down.</summary>
    public sealed record HpBelow(int Divisor) : TrainerItemTrigger
    {
        public override bool IsMet(Creature own) =>
            own.Attributes.HP < own.Attributes.MaxHP / Divisor;
    }
}

/// <summary>An item a trainer carries into a fight, and when they use it.</summary>
public sealed record TrainerItem(
    int ItemId,
    int Count,
    TrainerItemTrigger Trigger,
    int ChancePercent = 100
);

/// <summary>A trainer's items for one fight, the first usable one going first.</summary>
public sealed record TrainerItemStock(
    string TrainerName,
    IReadOnlyList<(TrainerItem Rule, Item Item)> Items
)
{
    public Bag NewBag() => new(Items.Select(i => KeyValuePair.Create(i.Item.Id, i.Rule.Count)));
}
