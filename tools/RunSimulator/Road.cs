using creaturegame.Combat;
using creaturegame.Web.Battle;

namespace RunSimulator;

internal sealed record Band(int Min, int Max);

internal sealed record Leader(string Name, int SpeciesId, int Level, int SignatureMoveId);

internal sealed record Leg(Band FirstPlace, Band LastPlace, Leader Leader);

/// <summary>The rough eight legs (docs/ENCOUNTER_DESIGN.md §9).</summary>
internal static class Road
{
    public static readonly IReadOnlyList<Leg> Legs =
    [
        new(new(2, 5), new(3, 6), new("Brock", 95, 14, 117)),
        new(new(3, 8), new(7, 14), new("Misty", 121, 21, 61)),
        new(new(10, 16), new(10, 16), new("Lt. Surge", 26, 24, 85)),
        new(new(11, 17), new(17, 22), new("Erika", 45, 29, 72)),
        new(new(18, 25), new(22, 31), new("Koga", 110, 43, 92)),
        new(new(22, 30), new(20, 35), new("Sabrina", 65, 43, 149)),
        new(new(21, 30), new(31, 42), new("Blaine", 59, 47, 126)),
        new(new(26, 38), new(22, 43), new("Giovanni", 112, 50, 90)),
    ];

    private const int FirstLegBst = 240;
    private const int LastLegBst = 400;

    public static Band WildLevels(int leg, int place, int placesPerLeg)
    {
        double t = Progress(place, placesPerLeg);
        var (first, last) = (Legs[leg].FirstPlace, Legs[leg].LastPlace);
        return new(Between(first.Min, last.Min, t), Between(first.Max, last.Max, t));
    }

    /// <summary>A place's boss closes part of the gap to the Leader; an Elite closes half as much.</summary>
    public static int TrainerLevel(int leg, int place, int placesPerLeg, EncounterTier tier)
    {
        int top = WildLevels(leg, place, placesPerLeg).Max;
        double share = (place + 1.0) / (placesPerLeg + 1);
        if (tier == EncounterTier.Elite)
            share /= 2;
        return Between(top, Legs[leg].Leader.Level, share);
    }

    public static int TargetBst(int leg) =>
        Between(FirstLegBst, LastLegBst, Progress(leg, Legs.Count));

    private static double Progress(int index, int count) =>
        count <= 1 ? 0 : (double)index / (count - 1);

    private static int Between(int from, int to, double t) =>
        (int)Math.Round(from + (to - from) * t);
}

/// <summary>The tier's own DVs and moves, with level and base stats taken from the path instead of the lead.</summary>
internal sealed class RoadArchetype(
    int leg,
    int place,
    int placesPerLeg,
    EncounterTier tier,
    IEnemyArchetype tierRules
) : IEnemyArchetype
{
    public EnemyTierSpec Build(EnemyContext ctx)
    {
        var wild = Road.WildLevels(leg, place, placesPerLeg);
        double bstFactor = tier switch
        {
            EncounterTier.Boss => 1.20,
            EncounterTier.Elite => 1.10,
            _ => 1.0,
        };
        return tierRules.Build(ctx) with
        {
            TargetBst = (int)(Road.TargetBst(leg) * bstFactor),
            Level =
                tier == EncounterTier.Normal
                    ? ctx.Rng.Next(wild.Min, wild.Max + 1)
                    : Road.TrainerLevel(leg, place, placesPerLeg, tier),
        };
    }
}
