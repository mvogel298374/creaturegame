using System.Globalization;
using System.Text;
using creaturegame.Generations;

namespace RunSimulator;

/// <summary>Plays the batch in parallel and prints it; the same options and seeds give the same text.</summary>
internal static class Report
{
    public static readonly IReadOnlyDictionary<int, string> StarterNames = new Dictionary<
        int,
        string
    >
    {
        [1] = "Bulbasaur",
        [4] = "Charmander",
        [7] = "Squirtle",
    };

    public static async Task<string> BuildAsync(
        RunPlayer player,
        SimulationOptions options,
        int runs,
        int firstSeed
    )
    {
        var text = new StringBuilder();
        text.AppendLine(
            Text(
                $"## {options.Rules} rules: {Places(options)} per leg, {options.StopsPerPlace} stops per place, XP x{options.XpFactor:0.##}, {runs} runs per starter"
            )
        );
        foreach (int starter in Gen1Profile.Instance.Starters.SpeciesIds)
        {
            var results = await PlayAllAsync(player, starter, options, runs, firstSeed);
            Append(text, StarterNames.GetValueOrDefault(starter, $"#{starter}"), results, options);
        }
        return text.ToString();
    }

    public static async Task<RunResult[]> PlayAllAsync(
        RunPlayer player,
        int starter,
        SimulationOptions options,
        int runs,
        int firstSeed
    )
    {
        var results = new RunResult[runs];
        await Parallel.ForAsync(
            0,
            runs,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 4),
            },
            async (i, _) => results[i] = await player.PlayAsync(starter, firstSeed + i, options)
        );
        return results;
    }

    private static void Append(
        StringBuilder text,
        string starter,
        RunResult[] results,
        SimulationOptions options
    )
    {
        bool gyms = options.Rules != LevelRules.Today;
        IReadOnlyList<(string Name, int Level)> leaders =
            options.Rules == LevelRules.Legs
                ?
                [
                    .. Gen1Profile.Instance.Story.Legs.Select(l =>
                        (l.Gym.Leader.Name, l.Gym.Leader.Level)
                    ),
                ]
                : [.. Road.Legs.Select(l => (l.Leader.Name, l.Leader.Level))];
        text.AppendLine().AppendLine($"### {starter}");
        text.AppendLine(
            gyms
                ? "| Leg | Leader's level | Reach the gym | Beat it, of those | Best level (10th-90th) | Party level | Party size |"
                : "| Leg | Leader's level | Finish the leg | | Best level (10th-90th) | Party level | Party size |"
        );
        text.AppendLine("|:--|--:|--:|--:|:--|--:|--:|");
        for (int leg = 0; leg < leaders.Count; leg++)
        {
            var arrived = results.Where(r => r.Arrivals.Count > leg).ToList();
            var arrivals = arrived.Select(r => r.Arrivals[leg]).ToList();
            var leader = leaders[leg];
            if (arrivals.Count == 0)
            {
                text.AppendLine($"| {leg + 1} {leader.Name} | {leader.Level} | 0% | | | | |");
                continue;
            }
            var levels = arrivals.Select(a => a.LeadLevel).Order().ToList();
            string beaten = gyms
                ? Share(arrived.Count(r => r.LegsBeaten > leg), arrived.Count)
                : "";
            text.AppendLine(
                Text(
                    $"| {leg + 1} {leader.Name} | {leader.Level} | {Share(arrivals.Count, results.Length)} | {beaten} | {levels.Average():0} ({At(levels, 0.1)}-{At(levels, 0.9)}) | {arrivals.Average(a => a.PartyLevel):0} | {arrivals.Average(a => a.PartySize):0.0} |"
                )
            );
        }

        var finished = results.Where(r => r.End == RunEnd.Finished).ToList();
        var stops = results.Select(r => r.Stops).Order().ToList();
        text.AppendLine();
        text.AppendLine(
            Text(
                $"Finished: {Share(finished.Count, results.Length)}. Stops played: median {At(stops, 0.5)}, longest {stops[^1]}. Stuck battles: {results.Count(r => r.End == RunEnd.Stuck)}."
            )
        );
        var ends = results
            .Where(r => r.End == RunEnd.Lost)
            .GroupBy(r => r.EndedAt)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => $"{g.Key} {Share(g.Count(), results.Length)}");
        text.AppendLine($"Lost to: {string.Join(", ", ends)}.");
        for (int leg = 0; leg < leaders.Count; leg++)
        {
            int fights = results.Count(r => r.Arrivals.Count > leg);
            foreach (
                var item in results
                    .SelectMany(r => r.LeaderItemsUsed)
                    .Where(u => u.Leader == leaders[leg].Name)
                    .GroupBy(u => u.Item)
                    .OrderBy(g => g.Key, StringComparer.Ordinal)
            )
                text.AppendLine(
                    $"{leaders[leg].Name} used {item.Key} in {Share(item.Count(), fights)} of the fights."
                );
        }
        foreach (var r in results.Where(r => r.End == RunEnd.Stuck))
            text.AppendLine($"Stuck at {r.EndedAt}");
    }

    private static string Places(SimulationOptions options) =>
        options.PlacesPerLeg is { } set ? $"{set} places"
        : options.Rules == LevelRules.Legs ? "2, 3 or 4 places"
        : $"{SimulationOptions.DefaultPlacesPerLeg} places";

    public static int At(List<int> sorted, double fraction) =>
        sorted[(int)Math.Round((sorted.Count - 1) * fraction)];

    public static string Share(int part, int whole) =>
        whole == 0 ? "" : Text($"{100.0 * part / whole:0}%");

    public static string Text(FormattableString value) =>
        value.ToString(CultureInfo.InvariantCulture);
}
