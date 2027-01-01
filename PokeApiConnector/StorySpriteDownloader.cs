namespace PokeApiConnector;

/// <summary>Downloads the Story intro's people, the trainers and the badges into <c>wwwroot/sprites/story</c> (DATA_IMPORT.md §3).</summary>
public static class StorySpriteDownloader
{
    private const string PokeredCommit = "fb444ff0ae97dd6f020243b053e8ac42eb5878a5";

    private static readonly string[] Trainers =
    [
        "beauty",
        "birdkeeper",
        "blackbelt",
        "blaine",
        "brock",
        "bugcatcher",
        "burglar",
        "channeler",
        "cooltrainerf",
        "cooltrainerm",
        "cueball",
        "engineer",
        "erika",
        "fisher",
        "gambler",
        "gentleman",
        "giovanni",
        "hiker",
        "jr.trainerf",
        "juggler",
        "koga",
        "lass",
        "lt.surge",
        "misty",
        "pokemaniac",
        "psychic",
        "rocker",
        "sabrina",
        "sailor",
        "supernerd",
        "swimmer",
        "tamer",
        "youngster",
    ];

    private static readonly (string Source, string FileName)[] Pictures =
    [
        ("gfx/trainers/prof.oak.png", "oak.png"),
        ("gfx/player/red.png", "red.png"),
        ("gfx/trainer_card/badges.png", "badges.png"),
        .. Trainers.Select(name => ($"gfx/trainers/{name}.png", $"trainers/{name}.png")),
    ];

    // Returns the number of pictures that failed to download.
    public static async Task<int> DownloadAllAsync()
    {
        string dir = Path.Combine(
            SpriteDownloader.FindSolutionRoot(),
            "creaturegame.Web",
            "wwwroot",
            "sprites",
            "story"
        );
        Directory.CreateDirectory(Path.Combine(dir, "trainers"));

        int failed = 0;
        foreach (var (source, fileName) in Pictures)
        {
            string path = Path.Combine(dir, fileName);
            if (File.Exists(path))
                continue;
            try
            {
                string url =
                    $"https://raw.githubusercontent.com/pret/pokered/{PokeredCommit}/{source}";
                await SpriteDownloader.DownloadFile(PokeApiHttp.Client, url, path);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"  [{fileName}] FAILED: {ex.Message}");
            }
        }

        Console.WriteLine(
            $"  Story pictures — {Pictures.Length - failed} present, {failed} failed."
        );
        return failed;
    }
}
