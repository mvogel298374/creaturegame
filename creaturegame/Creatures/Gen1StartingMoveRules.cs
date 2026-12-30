using creaturegame.DB;

namespace creaturegame.Creatures;

/// <summary>pokered <c>WriteMonMoves</c> (<c>engine/pokemon/evos_moves.asm:383-472</c>).</summary>
public sealed class Gen1StartingMoveRules : IStartingMoveRules
{
    public static readonly Gen1StartingMoveRules Instance = new();

    public IReadOnlyList<int> Fill(
        IEnumerable<PokemonLearnset> levelUpRows,
        int level,
        int maxMoves
    )
    {
        var slots = new List<int>(maxMoves);
        var learned = levelUpRows
            .Where(l => l.LearnLevel <= level)
            .OrderBy(l => l.LearnLevel)
            .ThenBy(l => l.LearnOrder)
            .ThenBy(l => l.MoveId);
        foreach (var row in learned)
        {
            if (slots.Contains(row.MoveId))
                continue;
            if (slots.Count == maxMoves)
                slots.RemoveAt(0);
            slots.Add(row.MoveId);
        }
        return slots;
    }
}
