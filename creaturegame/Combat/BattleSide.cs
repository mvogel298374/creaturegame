namespace creaturegame.Combat;

/// <summary>Which side of the battle a creature fights for: the player, or the computer-controlled opponent.</summary>
public enum BattleSide
{
    Player,
    Opponent,
}

public static class BattleSideExtensions
{
    public static BattleSide Opposite(this BattleSide side) =>
        side == BattleSide.Player ? BattleSide.Opponent : BattleSide.Player;
}
