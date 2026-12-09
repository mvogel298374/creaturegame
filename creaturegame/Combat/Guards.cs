using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>Raises, carries and counts down Reflect, Light Screen, Mist and Focus Energy. See GENERATION_SEAMS.md §2 (Guards).</summary>
public static class Guards
{
    // Tick order: GENERATION_SEAMS.md §2 (Guards).
    private static readonly GuardEffect[] All =
    [
        GuardEffect.LightScreen,
        GuardEffect.Reflect,
        GuardEffect.Mist,
        GuardEffect.FocusEnergy,
    ];

    public static bool IsUp(BattleState state, GuardEffect effect) =>
        effect switch
        {
            GuardEffect.Reflect => state.HasReflect,
            GuardEffect.LightScreen => state.HasLightScreen,
            GuardEffect.Mist => state.HasMist,
            GuardEffect.FocusEnergy => state.HasFocusEnergy,
            _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, null),
        };

    /// <summary>Puts the guard up and starts its count when the side holds it.</summary>
    public static void Raise(BattleState state, GuardEffect effect, IBattleRules rules)
    {
        Set(state, effect, true);
        if (rules.GuardDuration(effect).Turns is { } turns)
            state.GuardTurnsLeft[effect] = turns;
    }

    /// <summary>Hands the side's guards from the creature leaving to the one coming in.</summary>
    public static void CarryAcrossSwitch(
        BattleState outgoing,
        BattleState incoming,
        IBattleRules rules
    )
    {
        foreach (var effect in All)
        {
            if (!rules.GuardDuration(effect).HeldBySide || !IsUp(outgoing, effect))
                continue;
            Set(incoming, effect, true);
            if (outgoing.GuardTurnsLeft.TryGetValue(effect, out int left))
                incoming.GuardTurnsLeft[effect] = left;
        }
    }

    /// <summary>Counts the side's guards down a turn and drops each one that runs out.</summary>
    public static void TickTurnEnd(
        BattleState state,
        BattleSide side,
        IBattleRules rules,
        IBattleEventEmitter? emitter
    )
    {
        foreach (var effect in All)
        {
            if (!rules.GuardDuration(effect).HeldBySide || !IsUp(state, effect))
                continue;
            if (!state.GuardTurnsLeft.TryGetValue(effect, out int left))
                continue;
            if (--left > 0)
            {
                state.GuardTurnsLeft[effect] = left;
                continue;
            }
            state.GuardTurnsLeft.Remove(effect);
            Set(state, effect, false);
            emitter?.Emit(new GuardFaded(side, effect));
        }
    }

    private static void Set(BattleState state, GuardEffect effect, bool up)
    {
        switch (effect)
        {
            case GuardEffect.Reflect:
                state.HasReflect = up;
                break;
            case GuardEffect.LightScreen:
                state.HasLightScreen = up;
                break;
            case GuardEffect.Mist:
                state.HasMist = up;
                break;
            case GuardEffect.FocusEnergy:
                state.HasFocusEnergy = up;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(effect), effect, null);
        }
    }
}
