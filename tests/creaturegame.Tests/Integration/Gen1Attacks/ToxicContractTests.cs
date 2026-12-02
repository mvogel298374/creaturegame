using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>What keeps Toxic escalating and what stops it; GENERATION_SEAMS.md §2 (Toxic after a cure).</summary>
[Collection(MovesCollection.Name)]
public class ToxicContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    // The victim has 160 max HP, so a plain tick is 10. It Rests on turn 3 and can be statused again from turn 6.
    private static readonly string[] RestsOnTurnThree = ["splash", "splash", "rest", "splash"];

    [Theory]
    [InlineData("poison-powder", null, null, new[] { 10, 20, 30, 40 })]
    [InlineData("poison-powder", false, null, new[] { 10, 20, 10, 10 })]
    [InlineData("poison-powder", null, false, new[] { 10, 20, 10, 10 })]
    [InlineData("ember", null, null, new[] { 10, 20, 30, 40 })]
    [InlineData("ember", false, null, new[] { 10, 20, 10, 10 })]
    [InlineData("ember", null, false, new[] { 10, 20, 10, 10 })]
    public async Task AStatusAfterRestTicksFromTheKeptCounter(
        string laterMove,
        bool? restKeeps,
        bool? scales,
        int[] expected
    )
    {
        var log = await Fight(
            Victim(speed: 1),
            new ScriptedInput(RestsOnTurnThree),
            ["toxic", "splash", "splash", "splash", "splash", laterMove, "splash"],
            new ToxicRules { RestKeeps = restKeeps, Scales = scales }
        );

        Assert.Equal(expected, StatusTicks(log).Take(4));
    }

    [Theory]
    [InlineData(null, new[] { 30, 40 })]
    [InlineData(false, new[] { 10, 10 })]
    public async Task TheLeechSeedDrainOfARestingCreatureContinuesTheEscalation(
        bool? restKeeps,
        int[] expected
    )
    {
        var log = await Fight(
            Victim(speed: 1),
            new ScriptedInput(RestsOnTurnThree),
            ["toxic", "splash", "leech-seed", "splash"],
            new ToxicRules { RestKeeps = restKeeps }
        );

        Assert.Equal([10, 20], StatusTicks(log));
        Assert.Equal(expected, log.Of<LeechSeedDamage>().Take(2).Select(d => d.Damage));
    }

    [Fact]
    public async Task ASecondRestKeepsTheEscalationToo()
    {
        var log = await Fight(
            Victim(speed: 1),
            new ScriptedInput("splash", "splash", "rest", "splash", "splash", "rest", "splash"),
            [
                "toxic",
                "splash",
                "splash",
                "splash",
                "splash",
                "pound",
                "splash",
                "splash",
                "poison-powder",
                "splash",
            ],
            new ToxicRules()
        );

        Assert.Equal(2, log.Of<MoveUsed>().Count(m => m.MoveName == "rest"));
        Assert.Equal([10, 20, 30, 40], StatusTicks(log).Take(4));
    }

    // The foe has 400 max HP, so its own ticks climb by 25.
    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task OneSidesRestLeavesTheOtherSidesEscalationAlone(bool? restKeeps)
    {
        var victim = TestCreatures.Make("Victim", hp: 160, attack: 1, speed: 1);
        foreach (var move in new[] { "toxic", "splash", "rest" })
            victim.AddAttack(Move(move));

        var log = await Fight(
            victim,
            new ScriptedInput("toxic", "splash", "rest", "splash"),
            ["toxic", "splash"],
            new ToxicRules { RestKeeps = restKeeps }
        );

        Assert.Equal([10, 20], StatusTicks(log));
        Assert.Equal([25, 50, 75, 100], StatusTicks(log, "Foe").Take(4));
    }

    [Fact]
    public async Task ANewToxicAfterRestRestartsTheCounter()
    {
        var log = await Fight(
            Victim(speed: 1),
            new ScriptedInput(RestsOnTurnThree),
            ["toxic", "splash", "splash", "splash", "splash", "toxic", "splash"],
            new ToxicRules()
        );

        Assert.Equal([10, 20, 10, 20], StatusTicks(log).Take(4));
    }

    [Theory]
    [InlineData("full-restore", null, new[] { 10, 20, 30, 40 })]
    [InlineData("full-restore", true, new[] { 10, 20, 10, 10 })]
    [InlineData("antidote", null, new[] { 10, 20, 10, 10 })]
    [InlineData("antidote", false, new[] { 10, 20, 30, 40 })]
    public async Task OnlyAFullRestoreBelowFullHpKeepsTheEscalation(
        string itemName,
        bool? cureClears,
        int[] expected
    )
    {
        var item = itemName == "antidote" ? Antidote : FullRestore;

        var log = await Fight(
            Victim(speed: 1),
            new ScriptedInput("splash").UsesItemOnTurn(3, item),
            ["toxic", "splash", "poison-powder", "splash"],
            new ToxicRules { CureClears = cureClears },
            item
        );

        Assert.Equal(expected, StatusTicks(log).Take(4));
        Assert.Equal(StatusCondition.Poison, log.Of<StatusDamage>().ElementAt(2).Source);
    }

    // The faster victim acts before Toxic lands, so it is still at full HP when it uses the item.
    [Theory]
    [InlineData(null, new[] { 10, 10 })]
    [InlineData(false, new[] { 10, 20 })]
    public async Task AFullRestoreAtFullHpEndsTheEscalation(bool? cureClears, int[] expected)
    {
        var log = await Fight(
            Victim(speed: 300),
            new ScriptedInput("splash").UsesItemOnTurn(2, FullRestore),
            ["toxic", "poison-powder", "splash"],
            new ToxicRules { CureClears = cureClears },
            FullRestore
        );

        Assert.Empty(log.Of<Healed>());
        Assert.Equal(expected, StatusTicks(log).Take(2));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HazeFromEitherSideEndsAnEscalationThatOutlivedRest(bool foeUsesHaze)
    {
        string[] victimScript = foeUsesHaze
            ? RestsOnTurnThree
            : ["splash", "splash", "rest", "splash", "splash", "haze", "splash"];
        string[] foeScript =
        [
            "toxic",
            "splash",
            "splash",
            "splash",
            "splash",
            foeUsesHaze ? "haze" : "splash",
            "poison-powder",
            "splash",
        ];

        var log = await Fight(
            Victim(speed: 1),
            new ScriptedInput(victimScript),
            foeScript,
            new ToxicRules()
        );

        Assert.Contains(log.Of<MoveUsed>(), m => m.MoveName == "haze");
        Assert.Equal([10, 20, 10, 10], StatusTicks(log).Take(4));
    }

    [Fact]
    public async Task ASwitchOutEndsAnEscalationThatOutlivedRest()
    {
        var victim = Victim(speed: 1);
        var bench = TestCreatures.Make("Bench", hp: 300, attack: 999, speed: 300);
        bench.AddAttack(Move("pound"));
        var party = new Party(victim);
        party.Add(bench);

        var log = await Fight(
            victim,
            new ScriptedInput("splash", "splash", "rest", "splash", "splash", "pound").TurnPlan(
                null,
                null,
                null,
                null,
                null,
                1,
                0
            ),
            [
                "toxic",
                "splash",
                "splash",
                "splash",
                "splash",
                "splash",
                "splash",
                "poison-powder",
                "splash",
            ],
            new ToxicRules(),
            party: party
        );

        Assert.Equal([10, 20, 10, 10], StatusTicks(log).Take(4));
    }

    private static readonly Item FullRestore = new()
    {
        Id = 16,
        Name = "full-restore",
        Category = ItemCategory.Healing,
        HealsAllHp = true,
        CuresAllStatus = true,
    };

    private static readonly Item Antidote = new()
    {
        Id = 11,
        Name = "antidote",
        Category = ItemCategory.StatusCure,
        CuredStatus = StatusCondition.Poison,
    };

    private Creature Victim(int speed)
    {
        var victim = TestCreatures.Make("Victim", hp: 160, attack: 1, speed: speed);
        foreach (var move in new[] { "splash", "rest", "haze", "pound" })
            victim.AddAttack(Move(move));
        return victim;
    }

    private async Task<RecordingEmitter> Fight(
        Creature victim,
        IBattleInput victimInput,
        string[] foeScript,
        IBattleRules rules,
        Item? carried = null,
        Party? party = null
    )
    {
        var foe = TestCreatures.Make("Foe", hp: 400, attack: 1, speed: 200);
        foreach (var move in foeScript.Distinct())
            foe.AddAttack(Move(move));
        var bag = new Bag();
        if (carried is not null)
            bag.Add(carried.Id);

        return await FullBattle.Fight(
            victim,
            foe,
            victimInput,
            new ScriptedInput(foeScript),
            rules,
            playerParty: party,
            playerBag: bag
        );
    }

    private static IEnumerable<int> StatusTicks(RecordingEmitter log, string name = "Victim") =>
        log.Of<StatusDamage>().Where(d => d.TargetName == name).Select(d => d.Damage);

    private sealed class ToxicRules : NoVarianceNoCritHitRules
    {
        public bool? RestKeeps { get; init; }
        public bool? Scales { get; init; }
        public bool? CureClears { get; init; }

        public override int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) => 100;

        public override bool RestKeepsBadPoison => RestKeeps ?? base.RestKeepsBadPoison;

        public override bool BadPoisonScalesBurnAndPoison =>
            Scales ?? base.BadPoisonScalesBurnAndPoison;

        public override bool StatusCureItemClearsBadPoison(bool alsoHealedHp) =>
            CureClears ?? base.StatusCureItemClearsBadPoison(alsoHealedHp);
    }
}
