namespace creaturegame.Combat;

/// <summary>The money Pay Day has scattered in one battle, by who used it.</summary>
public sealed class ScatteredCoins
{
    public int ByPlayer { get; private set; }
    public int ByFoe { get; private set; }

    public void Add(BattleSide side, int amount)
    {
        if (side == BattleSide.Player)
            ByPlayer += amount;
        else
            ByFoe += amount;
    }
}

public enum BattleEnding
{
    Lost,
    Won,
    Fled,
    Caught,
}
