using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;

namespace creaturegame.Tests.Unit;

/// <summary>Who waits at a stop. The expected names are what the client's own picking gave before it moved here.</summary>
public class TrainerPickerTests
{
    private static readonly TrainerRoster Gen1 = Gen1Trainers.Roster;

    private static readonly IReadOnlyList<RunNodeKind> Plan =
    [
        RunNodeKind.WildBattle,
        RunNodeKind.EliteBattle,
        RunNodeKind.Shop,
        RunNodeKind.EliteBattle,
        RunNodeKind.BossBattle,
    ];

    private static BiomeDefinition Place(string id, DamageType type) =>
        new(id, id, Region.Kanto, [type], []);

    [Theory]
    [InlineData(DamageType.Normal, "lass", "youngster", "Rhea", "lass")]
    [InlineData(DamageType.Fire, "super-nerd", "burglar", "Pyra", "cooltrainer-f")]
    [InlineData(DamageType.Water, "jr-trainer-f", "fisherman", "Finn", "swimmer")]
    [InlineData(DamageType.Electric, "rocker", "cooltrainer-f", "Sparx", "rocker")]
    [InlineData(DamageType.Grass, "cooltrainer-m", "beauty", "Bramble", "cooltrainer-m")]
    [InlineData(DamageType.Ice, "cooltrainer-f", "cooltrainer-f", "Frost", "cooltrainer-m")]
    [InlineData(DamageType.Fighting, "cooltrainer-f", "cue-ball", "Brawn", "cue-ball")]
    [InlineData(DamageType.Poison, "beauty", "tamer", "Nox", "juggler")]
    [InlineData(DamageType.Ground, "cooltrainer-f", "tamer", "Terra", "cooltrainer-f")]
    [InlineData(DamageType.Flying, "jr-trainer-f", "jr-trainer-f", "Wren", "jr-trainer-f")]
    [InlineData(DamageType.Psychic, "channeler", "channeler", "Solace", "psychic")]
    [InlineData(DamageType.Bug, "bug-catcher", "bug-catcher", "Weevil", "bug-catcher")]
    [InlineData(DamageType.Rock, "hiker", "cooltrainer-f", "Boulder", "hiker")]
    [InlineData(DamageType.Ghost, "gentleman", "gentleman", "Shade", "gentleman")]
    [InlineData(DamageType.Dragon, "tamer", "cooltrainer-f", "Vesper", "cooltrainer-f")]
    [InlineData(DamageType.Steel, "cooltrainer-m", "gambler", "Quill", "cooltrainer-m")]
    public void APlace_HasTheTrainersItAlwaysHad(
        DamageType type,
        string secondStop,
        string fourthStop,
        string bossName,
        string bossClass
    )
    {
        var place = Place($"place-{type.ToString().ToLowerInvariant()}", type);

        Assert.Equal(secondStop, TrainerPicker.Elite(Gen1, place, Plan, stop: 2).Id);
        Assert.Equal(fourthStop, TrainerPicker.Elite(Gen1, place, Plan, stop: 4).Id);
        var boss = TrainerPicker.Boss(Gen1, place, Plan, course: null);
        Assert.Equal((bossName, bossClass, false), (boss.Name, boss.Class.Id, boss.IsLeader));
    }

    private static RunCourse Leg(int row)
    {
        List<BiomeDefinition> stops =
        [
            .. "abcdefgh".Select(c => Place(c.ToString(), DamageType.Normal)),
            Place("gym", DamageType.Rock),
        ];
        var cells = stops
            .Select((s, i) => (s.Id, Cell: new GridPoint(s.Id == "gym" ? 9 : i, row)))
            .ToDictionary(s => s.Id, s => s.Cell);
        var layout = new IslandLayout(10, 3, cells, [], UsedFallback: false);
        return new RunCourse("Leg", stops, [stops[0]], stops[^1], "Brock", "badge", layout);
    }

    [Theory]
    [InlineData(0, "Cole Barrett Perrin Dax Rhea Tamsin Marsh Quill Brock")]
    [InlineData(1, "Rhea Tamsin Cole Barrett Dax Perrin Marsh Quill Brock")]
    [InlineData(2, "Dax Perrin Rhea Cole Tamsin Barrett Marsh Quill Brock")]
    public void ALeg_KeepsItsNames_WithNoneTwice(int row, string names)
    {
        var leg = Leg(row);

        var bosses = leg.Stops.Select(s => TrainerPicker.Boss(Gen1, s, Plan, leg)).ToList();

        Assert.Equal(names, string.Join(" ", bosses.Select(b => b.Name)));
        Assert.Equal(
            ["gym"],
            leg.Stops.Zip(bosses).Where(p => p.Second.IsLeader).Select(p => p.First.Id)
        );
        Assert.Equal(Gen1.Leader, bosses[^1].Class);
    }

    [Fact]
    public void EveryTypeOfTheGame_HasItsOwnTrainers_AndEveryBossAClassOfThatType()
    {
        foreach (var type in Gen1Profile.Instance.TypeRoster)
            Assert.NotSame(Gen1.Others, Gen1.For(type));
        foreach (var pool in Gen1.ByType.Values.Append(Gen1.Others))
            Assert.All(pool.Bosses, b => Assert.Contains(b.Class, pool.Classes));
    }
}
