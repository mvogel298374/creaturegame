using creaturegame.Attacks;

namespace creaturegame.Combat;

/// <summary>
/// Default move selector — picks the first available move with remaining PP.
/// Replicates the original hardcoded behaviour until real input sources are
/// implemented (ConsoleInput at Priority 6, AI variants at Priority 9).
///
/// Use AutoSelectInput.Instance for both sides when constructing Battle in tests/debug.
/// </summary>
public sealed class AutoSelectInput : IBattleInput
{
    public static readonly AutoSelectInput Instance = new();

    private AutoSelectInput() { }

    public Task<PokemonAttack> ChooseMoveAsync(TurnContext context)
    {
        // Battle calls this only when CanSelectAnyMove is true.
        var move =
            context.Attacker.MoveSet.FirstOrDefault(m =>
                context.Attacker.CanSelect(m, context.Rules)
            )
            ?? throw new InvalidOperationException(
                $"{context.Attacker.Name}: ChooseMoveAsync called with no selectable move. "
                    + "Battle should have bypassed IBattleInput and passed null (Struggle) directly."
            );

        return Task.FromResult(move);
    }
}
