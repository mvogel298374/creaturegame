using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;

namespace creaturegame.Web.Battle;

/// <summary>Which rules a run is played under. Identity only: read <see cref="GameModeDefinition"/>, never branch on it.</summary>
public enum GameMode
{
    Story,
    Sandbox,
}

/// <summary>What a game mode decides about a run (<c>ARCHITECTURE.md</c> §2.14).</summary>
public sealed record GameModeDefinition
{
    public required IStarterRule Starter { get; init; }

    public required IReadOnlySet<Difficulty> Difficulties { get; init; }

    public required IRouteRule Route { get; init; }
}

/// <summary>Whether a mode's runs follow the generation's story.</summary>
public interface IRouteRule
{
    /// <summary>This run's legs in order; none when the run wanders its own map without an end.</summary>
    IReadOnlyList<StoryRoute> RoutesFor(GenerationProfile profile, IRandomSource rng);
}

internal sealed class OpenRouteRule : IRouteRule
{
    public IReadOnlyList<StoryRoute> RoutesFor(GenerationProfile profile, IRandomSource rng) => [];
}

internal sealed class StoryRouteRule : IRouteRule
{
    public IReadOnlyList<StoryRoute> RoutesFor(GenerationProfile profile, IRandomSource rng) =>
        StoryRoute.RollAll(profile.Story, profile.Region, rng);
}

/// <summary>Which starters a mode accepts, and at what level.</summary>
public interface IStarterRule
{
    /// <summary>The level the starter is given at, or null when the mode refuses the request.</summary>
    int? LevelFor(int speciesId, int? requestedLevel, GenerationProfile profile);
}

/// <summary>Any species; the level is clamped into range.</summary>
internal sealed class OpenStarterRule : IStarterRule
{
    internal const int DefaultLevel = 50;
    internal const int MinLevel = 5;

    public int? LevelFor(int speciesId, int? requestedLevel, GenerationProfile profile) =>
        Math.Clamp(requestedLevel ?? DefaultLevel, MinLevel, Creature.MaxLevel);
}

/// <summary>Only the generation's own starters, at their own level.</summary>
internal sealed class ProfessorStarterRule : IStarterRule
{
    public int? LevelFor(int speciesId, int? requestedLevel, GenerationProfile profile)
    {
        var starters = profile.Starters;
        bool accepted =
            starters.SpeciesIds.Contains(speciesId)
            && (requestedLevel is null || requestedLevel == starters.Level);
        return accepted ? starters.Level : null;
    }
}

/// <summary>The mode registry.</summary>
public static class GameModes
{
    private static readonly IReadOnlyDictionary<GameMode, GameModeDefinition> Definitions =
        new Dictionary<GameMode, GameModeDefinition>
        {
            [GameMode.Story] = new()
            {
                Starter = new ProfessorStarterRule(),
                Difficulties = new HashSet<Difficulty> { Difficulty.Normal },
                Route = new StoryRouteRule(),
            },
            [GameMode.Sandbox] = new()
            {
                Starter = new OpenStarterRule(),
                Difficulties = Enum.GetValues<Difficulty>().ToHashSet(),
                Route = new OpenRouteRule(),
            },
        };

    public static GameModeDefinition For(GameMode mode) => Definitions[mode];

    /// <summary>Null for a missing or unknown mode: unlike the generation and difficulty, there is no fallback.</summary>
    public static GameMode? Parse(string? value) =>
        Definitions
            .Keys.Where(mode =>
                string.Equals(mode.ToString(), value, StringComparison.OrdinalIgnoreCase)
            )
            .Select(mode => (GameMode?)mode)
            .FirstOrDefault();
}
