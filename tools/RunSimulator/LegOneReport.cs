using System.Text;
using creaturegame.Generations;

namespace RunSimulator;

internal static class LegOneReport
{
    public static async Task<string> BuildAsync(
        RunPlayer player,
        SimulationOptions options,
        IReadOnlyList<int> lengths,
        int runs,
        int firstSeed
    )
    {
        var text = new StringBuilder();
        text.AppendLine(
            Report.Text(
                $"## Leg 1: {options.StopsPerPlace} stops per place, XP x{options.XpFactor:0.##}, bosses up to level {options.TopBossLevel}, {runs} runs per starter and length"
            )
        );
        foreach (int starter in Gen1Profile.Instance.Starters.SpeciesIds)
        {
            var losses = new Dictionary<string, int>();
            text.AppendLine()
                .AppendLine($"### {Report.StarterNames.GetValueOrDefault(starter, $"#{starter}")}");
            text.AppendLine(
                "| Places | Reach Brock | Beat him, of those | Best level (10th-90th) | Party level | Party size | Stops |"
            );
            text.AppendLine("|--:|--:|--:|:--|--:|--:|--:|");
            foreach (int places in lengths)
            {
                var results = await Report.PlayAllAsync(
                    player,
                    starter,
                    options with
                    {
                        Rules = LevelRules.LegOne,
                        PlacesPerLeg = places,
                    },
                    runs,
                    firstSeed
                );
                text.AppendLine(Row(places, results));
                foreach (var lost in results.Where(r => r.End != RunEnd.Finished))
                    losses[lost.EndedAt] = losses.GetValueOrDefault(lost.EndedAt) + 1;
            }
            text.AppendLine().AppendLine("Lost to:");
            foreach (
                var (where, count) in losses
                    .OrderByDescending(l => l.Value)
                    .ThenBy(l => l.Key, StringComparer.Ordinal)
            )
                text.AppendLine($"- {where}: {count}");
        }
        return text.ToString();
    }

    private static string Row(int places, RunResult[] results)
    {
        var arrivals = results.SelectMany(r => r.Arrivals).ToList();
        if (arrivals.Count == 0)
            return $"| {places} | 0% | | | | | |";
        var levels = arrivals.Select(a => a.LeadLevel).Order().ToList();
        return Report.Text(
            $"| {places} | {Report.Share(arrivals.Count, results.Length)} | {Report.Share(results.Count(r => r.End == RunEnd.Finished), arrivals.Count)} | {levels.Average():0} ({Report.At(levels, 0.1)}-{Report.At(levels, 0.9)}) | {arrivals.Average(a => a.PartyLevel):0} | {arrivals.Average(a => a.PartySize):0.0} | {results.Max(r => r.Stops)} |"
        );
    }
}
