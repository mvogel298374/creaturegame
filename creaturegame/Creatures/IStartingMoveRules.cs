using creaturegame.DB;

namespace creaturegame.Creatures;

/// <summary>How a generation fills a new creature's move slots from its level-up learnset (<c>GENERATION_PROFILE.md</c> §2.1).</summary>
public interface IStartingMoveRules
{
    /// <summary>The move ids in slot order, at most <paramref name="maxMoves"/>.</summary>
    IReadOnlyList<int> Fill(IEnumerable<PokemonLearnset> levelUpRows, int level, int maxMoves);
}
