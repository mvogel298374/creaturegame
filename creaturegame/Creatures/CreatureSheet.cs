using creaturegame.Attacks;

namespace creaturegame.Creatures;

/// <summary>What a status sheet reads that Transform, Conversion or Mimic can change; docs/STATE_MODEL.md §2 (Status sheets).</summary>
public sealed record CreatureSheet(
    DamageType? Type1,
    DamageType? Type2,
    int SpeciesId,
    int BaseSpeed,
    int Attack,
    int Defense,
    int Special,
    int Speed,
    IReadOnlyList<SheetMove> Moves
)
{
    /// <summary>The creature as it is fighting, copies included.</summary>
    public static CreatureSheet Live(Creature c) =>
        new(
            c.Type1,
            c.Type2,
            c.SpeciesId,
            c.BaseSpeed,
            c.Attributes.Attack,
            c.Attributes.Defense,
            c.Attributes.Special,
            c.Attributes.Speed,
            [.. c.MoveSet.Select(m => new SheetMove(m.Base, m.PowerPointsCurrent))]
        );

    /// <summary>The creature's own identity and moves, as they return when the battle ends.</summary>
    public static CreatureSheet Party(Creature c)
    {
        var swaps = c.Battle.MimicSwaps;
        SheetMove Own(PokemonAttack slot) =>
            swaps.FirstOrDefault(s => s.Slot == slot) is { } swap
                ? new(swap.Original, swap.OriginalPp ?? slot.PowerPointsCurrent)
                : new(slot.Base, slot.PowerPointsCurrent);

        return c.Battle.OriginalIdentity is { } own
            ? new(
                own.Type1,
                own.Type2,
                own.SpeciesId,
                own.BaseSpeed,
                own.Attack,
                own.Defense,
                own.Special,
                own.Speed,
                [.. own.MoveSet.Select(Own)]
            )
            : Live(c) with
            {
                Moves = [.. c.MoveSet.Select(Own)],
            };
    }
}

/// <summary>One move on a sheet with its current PP.</summary>
public sealed record SheetMove(Attack Move, int Pp);
