using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>A stretch of a run with a start and an end, on a map drawn in advance (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
public sealed record RunCourse(
    string LandName,
    IReadOnlyList<BiomeDefinition> Stops,
    IReadOnlyList<BiomeDefinition> Opening,
    BiomeDefinition Final,
    string FinalBossName,
    string BadgeId,
    IslandLayout Layout
);
