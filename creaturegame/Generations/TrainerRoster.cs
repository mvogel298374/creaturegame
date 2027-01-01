using creaturegame.Attacks;

namespace creaturegame.Generations;

/// <summary>A generation's trainers and what beating them pays (<c>ENCOUNTER_DESIGN.md</c> §5.2).</summary>
public sealed record TrainerRoster(
    IReadOnlyDictionary<DamageType, TypeTrainers> ByType,
    TypeTrainers Others,
    TrainerClass Leader,
    Func<TrainerClass, int, int> PrizeMoney
)
{
    public TypeTrainers For(DamageType? type) =>
        type is { } t && ByType.TryGetValue(t, out var own) ? own : Others;
}

/// <summary>Who waits in a place of one type.</summary>
public sealed record TypeTrainers(
    IReadOnlyList<TrainerClass> Classes,
    IReadOnlyList<(string Name, TrainerClass Class)> Bosses
);

public sealed record TrainerClass(string Id, int BaseMoney);
