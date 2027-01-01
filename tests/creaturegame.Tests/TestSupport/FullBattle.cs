using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Tests.TestSupport;

/// <summary>Runs one full scripted <see cref="Battle"/> to its end and returns every event it emitted.</summary>
public static class FullBattle
{
    public static async Task<RecordingEmitter> Fight(
        Creature player,
        Creature enemy,
        IBattleInput playerInput,
        IBattleInput enemyInput,
        IBattleRules? rules = null,
        IRandomSource? rng = null,
        IReadOnlyList<Attack>? movePool = null,
        Party? playerParty = null,
        Bag? playerBag = null,
        CarriedStatus? playerEntryStatus = null,
        Action<BattleEvent>? onEvent = null,
        TrainerItemStock? foeItems = null
    )
    {
        var emitter = new RecordingEmitter(onEvent);
        await new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            playerInput,
            enemyInput,
            new BattleOptions
            {
                Rules = rules ?? new ScriptableRules().Deterministic(),
                MovePool = movePool,
                Emitter = emitter,
                Rng = rng ?? new SeededRandomSource(1),
                PlayerEntryStatus = playerEntryStatus,
                PlayerBag = playerBag,
                PlayerParty = playerParty,
                FoeItems = foeItems,
            }
        ).StartFightAsync();
        return emitter;
    }
}
