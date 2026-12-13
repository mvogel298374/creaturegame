using creaturegame.Attacks;

namespace creaturegame.Creatures;

/// <summary>A creature's in-battle stat stages, cleared at the start of each battle and by Haze.</summary>
public class StatStages
{
    public int Attack { get; private set; }
    public int Defense { get; private set; }
    public int Special { get; private set; }
    public int Speed { get; private set; }
    public int Accuracy { get; private set; }
    public int Evasion { get; private set; }

    public void Clear() => Attack = Defense = Special = Speed = Accuracy = Evasion = 0;

    /// <summary>
    /// Returns an independent copy with the same stage values — used by Transform, which copies the
    /// target's current stat stages onto the user (a separate object so later changes don't alias).
    /// </summary>
    public StatStages Copy() =>
        new()
        {
            Attack = Attack,
            Defense = Defense,
            Special = Special,
            Speed = Speed,
            Accuracy = Accuracy,
            Evasion = Evasion,
        };

    /// <summary>Moves one stage by <paramref name="delta"/>, stopping at ±<paramref name="limit"/>, and returns it.</summary>
    public int Raise(StageStat stat, int delta, int limit)
    {
        int stage = Math.Clamp(Of(stat) + delta, -limit, limit);
        switch (stat)
        {
            case StageStat.Attack:
                Attack = stage;
                break;
            case StageStat.Defense:
                Defense = stage;
                break;
            case StageStat.Special:
                Special = stage;
                break;
            case StageStat.Speed:
                Speed = stage;
                break;
            case StageStat.Accuracy:
                Accuracy = stage;
                break;
            case StageStat.Evasion:
                Evasion = stage;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(stat), stat, null);
        }
        return stage;
    }

    /// <summary>Reads the current stage for <paramref name="stat"/> without mutating it.</summary>
    public int Of(StageStat stat) =>
        stat switch
        {
            StageStat.Attack => Attack,
            StageStat.Defense => Defense,
            StageStat.Special => Special,
            StageStat.Speed => Speed,
            StageStat.Accuracy => Accuracy,
            StageStat.Evasion => Evasion,
            _ => 0,
        };
}
