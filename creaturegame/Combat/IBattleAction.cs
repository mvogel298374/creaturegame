namespace creaturegame.Combat;

/// <summary>One side's action for a turn; <see cref="Battle"/> decides when it runs. See GENERATION_SEAMS.md §2 (Turn order).</summary>
public interface IBattleAction
{
    Task ExecuteAsync();
}
