using creaturegame.Attacks;

namespace creaturegame.Creatures;

/// <summary>The stored in-battle Attack, Defense, Special and Speed. See STATE_MODEL.md §2 (Stored stats).</summary>
public sealed class InBattleStats
{
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Special { get; set; }
    public int Speed { get; set; }

    public int Of(StageStat stat) =>
        stat switch
        {
            StageStat.Attack => Attack,
            StageStat.Defense => Defense,
            StageStat.Special => Special,
            StageStat.Speed => Speed,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, null),
        };

    public void Set(StageStat stat, int value)
    {
        switch (stat)
        {
            case StageStat.Attack:
                Attack = value;
                break;
            case StageStat.Defense:
                Defense = value;
                break;
            case StageStat.Special:
                Special = value;
                break;
            case StageStat.Speed:
                Speed = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
        }
    }

    public InBattleStats Copy() => (InBattleStats)MemberwiseClone();
}
