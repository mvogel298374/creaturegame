using creaturegame.Creatures;
using creaturegame.Generations;

namespace creaturegame.Combat;

public sealed record BossTrainer(string Name, TrainerClass Class, bool IsLeader);

/// <summary>Who waits at a stop: a hash of the place and its plan, never a random draw (<c>ENCOUNTER_DESIGN.md</c> §5.2).</summary>
internal static class TrainerPicker
{
    public static TrainerClass Elite(
        TrainerRoster roster,
        BiomeDefinition place,
        IReadOnlyList<RunNodeKind> plan,
        int stop
    )
    {
        var classes = roster.For(MainType(place)).Classes;
        return classes[IndexOf($"{place.Id}|{string.Join(",", plan)}|{stop}", classes.Count)];
    }

    public static BossTrainer Boss(
        TrainerRoster roster,
        BiomeDefinition place,
        IReadOnlyList<RunNodeKind> plan,
        RunCourse? course
    )
    {
        if (course is not null && place.Id == course.Final.Id)
            return new BossTrainer(course.FinalBossName, roster.Leader, IsLeader: true);
        var bosses = roster.For(MainType(place)).Bosses;
        var (name, trainer) = course is not null
            ? OnCourse(roster, place, course)
            : bosses[IndexOf($"{place.Id}|{string.Join(",", plan)}", bosses.Count)];
        return new BossTrainer(name, trainer, IsLeader: false);
    }

    // No two places of a course share a name (ENCOUNTER_DESIGN.md §10).
    private static (string Name, TrainerClass Class) OnCourse(
        TrainerRoster roster,
        BiomeDefinition place,
        RunCourse course
    )
    {
        string map = string.Join(
            "|",
            course.Stops.Select(s =>
            {
                var cell = course.Layout.Positions[s.Id];
                return $"{s.Id}{cell.X},{cell.Y}";
            })
        );
        var taken = new HashSet<string>();
        foreach (var stop in course.Stops)
        {
            var pool = roster.For(MainType(stop)).Bosses;
            int start = IndexOf($"{stop.Id}|{map}", pool.Count);
            var pick = pool.Skip(start)
                .Concat(pool.Take(start))
                .Concat(roster.Others.Bosses)
                .First(b => !taken.Contains(b.Name));
            if (stop.Id == place.Id)
                return pick;
            taken.Add(pick.Name);
        }
        throw new InvalidOperationException($"{place.Id} is not on {course.LandName}.");
    }

    private static Attacks.DamageType? MainType(BiomeDefinition place) =>
        place.Types.Count > 0 ? place.Types[0] : null;

    // djb2
    private static int IndexOf(string seed, int count)
    {
        uint hash = 5381;
        foreach (char c in seed)
            hash = unchecked(hash * 33 + c);
        return (int)(hash % (uint)count);
    }
}
