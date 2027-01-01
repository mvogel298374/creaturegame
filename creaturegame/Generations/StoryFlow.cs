using creaturegame.Attacks;
using creaturegame.Combat;

namespace creaturegame.Generations;

/// <summary>A generation's path through its story, leg by leg (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
public sealed record StoryFlow(IReadOnlyList<StoryLeg> Legs);

/// <summary>Several places, then a gym. <see cref="Middle"/> spots fill the steps between the two ends.</summary>
public sealed record StoryLeg(
    string LandName,
    IReadOnlyList<StoryPlace> Opening,
    IReadOnlyList<StoryPlace> Middle,
    IReadOnlyList<StoryPlace> Closing,
    IReadOnlyList<LegLength> Lengths,
    int FirstBossLevel,
    int LastBossLevel,
    StoryGym Gym
)
{
    public IEnumerable<StoryPlace> Places => [.. Opening, .. Middle, .. Closing];
}

/// <summary>How many places a leg may have, and how often relative to the other lengths.</summary>
public sealed record LegLength(int Places, int Weight);

/// <summary>A named spot with its own Pokémon; the types are only shown.</summary>
public sealed record StoryPlace(
    string Id,
    string Name,
    IReadOnlyList<DamageType> Types,
    IReadOnlyList<WildSlot> Wild,
    IReadOnlyList<int> Bosses
);

/// <summary>One entry of a place's wild list.</summary>
public sealed record WildSlot(int SpeciesId, int Level, int Weight);

public sealed record StoryGym(
    string Id,
    string Name,
    IReadOnlyList<DamageType> Types,
    string BadgeId,
    StoryLeader Leader
);

/// <summary>A Leader's Pokémon, its signature move, the TM they give and the items they use, first choice first (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
public sealed record StoryLeader(
    string Name,
    int SpeciesId,
    int Level,
    int SignatureMoveId,
    int SignatureSlot,
    int MachineMoveId,
    TrainerDvs Dvs,
    IReadOnlyList<TrainerItem> Items
);

public sealed record TrainerDvs(int Hp, int Attack, int Defense, int Speed, int Special);
