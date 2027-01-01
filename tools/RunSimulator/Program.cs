using System.Globalization;
using RunSimulator;

const string usage =
    "Usage: RunSimulator [--rules road|today|legs|both] [--runs 200] [--seed 1] [--places 3] [--stops 5] [--xp 1.0] [--leader-items all|potion|none]";

string rules = "both";
int runs = 200;
int seed = 1;
var options = new SimulationOptions(LevelRules.Road);
try
{
    for (int i = 0; i < args.Length; i += 2)
    {
        string value = args[i + 1];
        switch (args[i])
        {
            case "--rules" when value is "road" or "today" or "legs" or "both":
                rules = value;
                break;
            case "--runs":
                runs = Positive(value);
                break;
            case "--seed":
                seed = int.Parse(value, CultureInfo.InvariantCulture);
                break;
            case "--places":
                options = options with { PlacesPerLeg = Positive(value) };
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
            case "--leader-items" when value is "all" or "potion" or "none":
                options = options with
                {
                    LeaderItems = Enum.Parse<LeaderItems>(value, ignoreCase: true),
                };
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
if (rules == "legs")
{
    options = options with { Rules = LevelRules.Legs };
    Console.WriteLine(await Report.BuildAsync(player, options, runs, seed));
    return 0;
}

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
