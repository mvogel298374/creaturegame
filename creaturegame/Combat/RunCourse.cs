using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>A route with a start and an end, on a map drawn in advance (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
public sealed record RunCourse(
    string LandName,
    IReadOnlyList<BiomeDefinition> Opening,
    BiomeDefinition Final,
    string FinalBossName,
    IslandLayout Layout
);
