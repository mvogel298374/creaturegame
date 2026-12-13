namespace creaturegame.Combat;

/// <summary>A turn spent switching the active creature for a benched party member. See GENERATION_SEAMS.md §2 (Menu action timing).</summary>
public sealed class SwitchAction : IBattleAction
{
    private readonly Battle _battle;
    private readonly int _partyIndex;

    public SwitchAction(Battle battle, int partyIndex)
    {
        _battle = battle;
        _partyIndex = partyIndex;
    }

    public Task ExecuteAsync()
    {
        _battle.PerformVoluntarySwitch(_partyIndex);
        return Task.CompletedTask;
    }
}
