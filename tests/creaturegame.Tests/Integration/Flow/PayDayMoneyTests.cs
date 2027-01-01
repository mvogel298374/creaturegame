using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>Who takes Pay Day's coins home (<c>ENCOUNTER_DESIGN.md</c> §5.2); the gym order is in <see cref="RunDirectorCourseTests"/>.</summary>
public class PayDayMoneyTests
{
    private static readonly Item MasterBall = new()
    {
        Id = 1,
        Name = "master-ball",
        Category = ItemCategory.Ball,
        CatchesAlways = true,
    };

    private static Attack Move(string name, MoveEffect effect) =>
        new()
        {
            Id = name.Length,
            Name = name,
            BaseDamage = effect == MoveEffect.PayDay ? 40 : 0,
            Accuracy = 100,
            AttackType = effect == MoveEffect.PayDay ? AttackType.Physical : AttackType.Undefined,
            Effect = effect,
            PowerPointsMax = 99,
        };

    private static readonly Attack PayDay = Move("pay-day", MoveEffect.PayDay);

    private static Creature Knowing(Creature creature, params Attack[] moves)
    {
        foreach (var move in moves)
            creature.AddAttack(move);
        return creature;
    }

    private sealed record Played(IReadOnlyList<BattleEvent> FirstFight, Wallet Wallet)
    {
        public int Scattered => FirstFight.OfType<CoinsScattered>().Sum(c => c.Amount);
        public IEnumerable<CoinsPickedUp> PickedUp => FirstFight.OfType<CoinsPickedUp>();
    }

    /// <summary>The first wild fight is the one under test; the second foe ends the run.</summary>
    private static async Task<Played> PlayAsync(
        Party party,
        Creature foe,
        ScriptedInput input,
        string foeMove = "pay-day",
        IBattleRules? rules = null,
        IReadOnlyList<Attack>? movePool = null
    )
    {
        var events = new RecordingEmitter();
        var wallet = new Wallet();
        var bag = new Bag();
        bag.Add(MasterBall.Id);
        int met = 0;
        var director = new RunDirector(
            party.Lead,
            (_, _, _, _) =>
                Task.FromResult(
                    ++met == 1
                        ? foe
                        : Knowing(Fighter("Winner", hp: 9999, attack: 9999, speed: 999), PayDay)
                ),
            Gen1TypeChart.Instance,
            input,
            new ScriptedInput(foeMove),
            movePool: movePool ?? [],
            new RunDirectorOptions
            {
                Emitter = events,
                Rules = rules ?? new ScriptableRules().Deterministic(),
                Rng = new SeededRandomSource(1),
                Party = party,
                PlayerBag = bag,
                Wallet = wallet,
                MoneyToGold = money => RunMoney.ToGold(money),
            }
        );
        await director.RunAsync();
        int second = events.Events.ToList().FindLastIndex(e => e is BattleStarted);
        return new Played([.. events.Events.Take(second)], wallet);
    }

    private static Party Solo(params Attack[] moves) =>
        new(Knowing(Fighter("Player", hp: 500, attack: 60, speed: 100, level: 25), moves));

    private static Creature Foe(int hp = 60) =>
        Knowing(Fighter("Foe", hp, attack: 5, speed: 1, level: 30), PayDay);

    [Fact]
    public async Task AWonFight_PaysEveryHitOfBothSides_AddedUpBeforeScaling()
    {
        var run = await PlayAsync(Solo(PayDay), Foe(hp: 200), new ScriptedInput("pay-day"));

        int byPlayer = run.FirstFight.OfType<CoinsScattered>().Count(c => c.SourceName == "Player");
        int byFoe = run.FirstFight.OfType<CoinsScattered>().Count(c => c.SourceName == "Foe");
        Assert.True(byPlayer > 1 && byFoe > 0, $"{byPlayer} and {byFoe} hits");
        Assert.Equal((byPlayer * 50) + (byFoe * 60), run.Scattered);
        int gold = RunMoney.ToGold(run.Scattered);
        Assert.NotEqual(
            run.FirstFight.OfType<CoinsScattered>().Sum(c => RunMoney.ToGold(c.Amount)),
            gold
        );
        Assert.Equal(new CoinsPickedUp(gold, gold), Assert.Single(run.PickedUp));
        Assert.Equal(gold, run.Wallet.Balance);
    }

    [Fact]
    public async Task TheCoinsOfAFaintedMember_StayInTheTotal()
    {
        var party = new Party(Knowing(Fighter("Lead", hp: 1, attack: 5, speed: 100), PayDay));
        party.Add(Knowing(Fighter("Bench", hp: 500, attack: 999, speed: 100), PayDay));

        var run = await PlayAsync(party, Foe(hp: 300), new ScriptedInput("pay-day"));

        Assert.Contains(run.FirstFight.OfType<CoinsScattered>(), c => c.SourceName == "Lead");
        Assert.Contains(run.FirstFight, e => e is CreatureFainted { Name: "Lead" });
        Assert.Equal(RunMoney.ToGold(run.Scattered), Assert.Single(run.PickedUp).Amount);
    }

    [Fact]
    public async Task AKnockoutTrade_WithALiveBench_Pays()
    {
        var selfDestruct = SelfDestruct();
        var party = new Party(
            Knowing(
                Fighter("Lead", hp: 500, attack: 60, speed: 100, level: 25),
                PayDay,
                selfDestruct
            )
        );
        party.Add(Knowing(Fighter("Bench", hp: 50, attack: 5, speed: 5), PayDay));

        var run = await PlayAsync(
            party,
            Foe(hp: 200),
            new ScriptedInput("pay-day", "selfdestruct", "pay-day")
        );

        Assert.Equal(
            ["Foe", "Lead"],
            run.FirstFight.OfType<CreatureFainted>().Select(f => f.Name).Order()
        );
        Assert.Equal(RunMoney.ToGold(run.Scattered), Assert.Single(run.PickedUp).Amount);
    }

    [Fact]
    public async Task APayDayCalledByMetronome_Counts()
    {
        var metronome = Move("metronome", MoveEffect.Metronome);

        var run = await PlayAsync(
            Solo(metronome),
            Foe(),
            new ScriptedInput("metronome"),
            foeMove: "tackle",
            movePool: [metronome, PayDay]
        );

        Assert.True(run.Scattered > 0);
        Assert.Equal(RunMoney.ToGold(run.Scattered), Assert.Single(run.PickedUp).Amount);
    }

    [Theory]
    [InlineData(BattleEnding.Caught)]
    [InlineData(BattleEnding.Lost)]
    public async Task ACatchOrALoss_PaysNothing(BattleEnding ending)
    {
        var run = await EndAsync(ending, new ScriptableRules().Deterministic());

        Assert.True(run.Scattered > 0);
        Assert.Empty(run.PickedUp);
        Assert.Equal(0, run.Wallet.Balance);
    }

    [Fact]
    public async Task AFightEndedByRoar_Pays()
    {
        var run = await EndAsync(BattleEnding.Fled, new ScriptableRules().Deterministic());

        Assert.Contains(run.FirstFight, e => e is CreatureFled);
        Assert.Equal(RunMoney.ToGold(run.Scattered), Assert.Single(run.PickedUp).Amount);
    }

    [Fact]
    public async Task AFightEndedByRoar_AfterAnOwnMemberFainted_PaysNothing()
    {
        var roar = Move("roar", MoveEffect.ForceFlee);
        var party = new Party(Knowing(Fighter("Lead", hp: 1, attack: 5, speed: 100), PayDay));
        party.Add(Knowing(Fighter("Bench", hp: 500, attack: 5, speed: 100), PayDay, roar));

        var run = await PlayAsync(
            party,
            Foe(hp: 999),
            new ScriptedInput("pay-day", "roar", "pay-day")
        );

        Assert.Contains(run.FirstFight, e => e is CreatureFainted { Name: "Lead" });
        Assert.Contains(run.FirstFight, e => e is CreatureFled);
        Assert.True(run.Scattered > 0);
        Assert.Empty(run.PickedUp);
    }

    [Theory]
    [InlineData(BattleEnding.Fled, 0)]
    [InlineData(BattleEnding.Caught, 50)]
    public async Task WhatIsPickedUp_IsTheGenerationsChoice(BattleEnding ending, int money)
    {
        var run = await EndAsync(ending, new OwnCoinsOnACatch());

        Assert.True(run.Scattered > money);
        Assert.Equal(
            money == 0 ? [] : [RunMoney.ToGold(money)],
            run.PickedUp.Select(p => p.Amount)
        );
    }

    private static Task<Played> EndAsync(BattleEnding ending, IBattleRules rules)
    {
        var roar = Move("roar", MoveEffect.ForceFlee);
        return ending switch
        {
            BattleEnding.Fled => PlayAsync(
                Solo(PayDay, roar),
                Foe(hp: 999),
                new ScriptedInput("pay-day", "roar", "pay-day"),
                rules: rules
            ),
            BattleEnding.Caught => PlayAsync(
                Solo(PayDay),
                Foe(hp: 999),
                new ScriptedInput("pay-day").UsesItemOnTurn(2, MasterBall),
                rules: rules
            ),
            _ => LoseAsync(rules),
        };
    }

    private static async Task<Played> LoseAsync(IBattleRules rules)
    {
        var strong = Knowing(Fighter("Strong", hp: 999, attack: 9999, speed: 1), PayDay);
        var wallet = new Wallet();
        var events = new RecordingEmitter();
        var party = Solo(PayDay);
        await new RunDirector(
            party.Lead,
            (_, _, _, _) => Task.FromResult(strong),
            Gen1TypeChart.Instance,
            new ScriptedInput("pay-day"),
            new ScriptedInput("pay-day"),
            movePool: [],
            new RunDirectorOptions
            {
                Emitter = events,
                Rules = rules,
                Rng = new SeededRandomSource(1),
                Party = party,
                Wallet = wallet,
                MoneyToGold = money => RunMoney.ToGold(money),
            }
        ).RunAsync();
        return new Played(events.Events.ToList(), wallet);
    }

    private sealed class OwnCoinsOnACatch : DelegatingBattleRules
    {
        public override int GetHitThreshold(int accuracy, int accuracyStage, int evasionStage) =>
            256;

        public override int CoinsPickedUp(
            ScatteredCoins coins,
            BattleEnding ending,
            bool ownMemberFainted
        ) => ending == BattleEnding.Caught ? coins.ByPlayer : 0;
    }
}
