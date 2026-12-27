using creaturegame.Combat;

namespace creaturegame.Generations;

/// <summary>The trainer a run's creatures belong to: Gen 1's OT and ID No. Run state, gone when the run ends.</summary>
public sealed record RunTrainer(string Name, int Id)
{
    // Keeps the trainer's rolls apart from the run's own stream, which starts from the bare seed.
    private const int SeedSalt = 0x5EED;

    public static RunTrainer For(GenerationProfile profile, int runSeed) =>
        profile.BuildTrainer(new SeededRandomSource(runSeed ^ SeedSalt));
}
