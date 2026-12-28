using creaturegame.Combat;
using creaturegame.Creatures;

namespace creaturegame.Generations;

/// <summary>The trainer a run's creatures belong to: Gen 1's OT and ID No. Run state, gone when the run ends.</summary>
public sealed record RunTrainer(string Name, int Id)
{
    // Keeps the trainer's rolls apart from the run's own stream, which starts from the bare seed.
    private const int SeedSalt = 0x5EED;

    /// <summary>A blank <paramref name="playerName"/> keeps the generation's default.</summary>
    public static RunTrainer For(GenerationProfile profile, int runSeed, string? playerName = null)
    {
        var naming = profile.PlayerNaming;
        return new RunTrainer(
            NicknameRules.Normalize(playerName, naming.DefaultName, naming.MaxLength),
            profile.RollTrainerId(new SeededRandomSource(runSeed ^ SeedSalt))
        );
    }
}

/// <summary>A generation's default player name, and the length a longer one is cut to.</summary>
public sealed record PlayerNaming(string DefaultName, int MaxLength);
