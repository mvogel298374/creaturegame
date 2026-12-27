namespace creaturegame.Generations;

/// <summary>The starters a generation's professor offers, in table order, and the level they are given at.</summary>
public sealed record StarterRoster(IReadOnlyList<int> SpeciesIds, int Level);
