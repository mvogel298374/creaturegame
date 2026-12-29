using System.Globalization;
using RunSimulator;

const string usage =
    "Usage: RunSimulator [--rules road|today|leg1|both] [--runs 200] [--seed 1] [--places 3] [--stops 5] [--xp 1.0] [--boss 12]";

string rules = "both";
int runs = 200;
int seed = 1;
int? places = null;
var options = new SimulationOptions(LevelRules.Road);
try
{
    for (int i = 0; i < args.Length; i += 2)
    {
        string value = args[i + 1];
        switch (args[i])
        {
            case "--rules" when value is "road" or "today" or "leg1" or "both":
                rules = value;
                break;
            case "--runs":
                runs = Positive(value);
                break;
            case "--seed":
                seed = int.Parse(value, CultureInfo.InvariantCulture);
                break;
            case "--places":
                places = Positive(value);
                break;
            case "--stops":
                options = options with { StopsPerPlace = Positive(value) };
                break;
            case "--xp":
                options = options with
                {
                    XpFactor = double.Parse(value, CultureInfo.InvariantCulture),
                };
                break;
            case "--boss":
                options = options with { TopBossLevel = Positive(value) };
                break;
            default:
                throw new FormatException();
        }
    }
}
catch (Exception e) when (e is FormatException or OverflowException or IndexOutOfRangeException)
{
    Console.Error.WriteLine(usage);
    return 1;
}

var player = await RunPlayer.CreateAsync();
if (rules == "leg1")
{
    int[] lengths = places is { } only ? [only] : [2, 3, 4];
    Console.WriteLine(await LegOneReport.BuildAsync(player, options, lengths, runs, seed));
    return 0;
}

options = options with { PlacesPerLeg = places ?? options.PlacesPerLeg };
if (rules != "today")
    Console.WriteLine(await Report.BuildAsync(player, options, runs, seed));
if (rules != "road")
    Console.WriteLine(
        await Report.BuildAsync(player, options with { Rules = LevelRules.Today }, runs, seed)
    );
return 0;

static int Positive(string value) =>
    int.Parse(value, CultureInfo.InvariantCulture) is > 0 and var n
        ? n
        : throw new FormatException();
