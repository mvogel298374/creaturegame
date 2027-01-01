using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>What beating a trainer pays (<c>ENCOUNTER_DESIGN.md</c> §5.2); the gyms are in <see cref="RunDirectorCourseTests"/>.</summary>
public class PrizeMoneyTests
{
    private const int FoeLevel = 30;
    private static readonly TrainerRoster Gen1 = Gen1Trainers.Roster;

    private sealed record Played(RecordingEmitter Events, Wallet Wallet);

    /// <summary>One place, won up to <paramref name="losesAt"/>; the second place's first foe always wins.</summary>
    private static async Task<Played> PlayAsync(
        IReadOnlyList<RunNodeKind> plan,
        EncounterTier? losesAt = null,
        TrainerRoster? trainers = null
    )
    {
        var events = new RecordingEmitter();
        var wallet = new Wallet();
        int met = 0;
        var place = new BiomeDefinition("solo", "Solo", Region.Kanto, [DamageType.Fire], []);
        var director = new RunDirector(
            Fighter("Player", hp: 500, attack: 999, speed: 100),
            (_, _, _, tier) =>
                Task.FromResult(
                    ++met > plan.Count || tier == losesAt
                        ? Fighter("Winner", hp: 999, attack: 999, speed: 999, level: FoeLevel)
                        : Fighter("Push", hp: 1, attack: 5, speed: 1, level: FoeLevel)
                ),
            Gen1TypeChart.Instance,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            movePool: [],
            new RunDirectorOptions
            {
                Emitter = events,
                Rules = new ScriptableRules().Deterministic(),
                Rng = new SeededRandomSource(1),
                PlayableBiomes = [place],
                NodePlanFactory = (_, _) => plan,
                Wallet = wallet,
                Trainers = trainers,
                MoneyToGold = money => RunMoney.ToGold(money),
            }
        );
        await director.RunAsync();
        return new Played(events, wallet);
    }

    private static readonly IReadOnlyList<RunNodeKind> FullPlan =
    [
        RunNodeKind.WildBattle,
        RunNodeKind.EliteBattle,
        RunNodeKind.BossBattle,
    ];

    [Fact]
    public async Task ATrainer_PaysByTheClassShown_AndAWildFightPaysNothing()
    {
        var run = await PlayAsync(FullPlan, trainers: Gen1);

        var classes = Gen1.For(DamageType.Fire).Classes;
        var nodes = run.Events.Of<RunNodeEntered>().Take(3).ToList();
        string bossShown = run.Events.Of<BiomeNodePlanRevealed>().First().Boss!.TrainerClass;
        Assert.Null(nodes[0].TrainerClass);
        Assert.Equal(bossShown, nodes[2].TrainerClass);
        var expected = nodes
            .Skip(1)
            .Select(n => classes.Single(c => c.Id == n.TrainerClass))
            .Select(c => RunMoney.ToGold(c.BaseMoney * FoeLevel))
            .ToList();
        var prizes = run.Events.Of<PrizeMoneyWon>().ToList();
        Assert.Equal(expected, prizes.Select(p => p.Amount));
        Assert.Equal([expected[0], expected.Sum()], prizes.Select(p => p.GoldTotal));
        Assert.Equal(expected.Sum(), run.Wallet.Balance);
    }

    [Fact]
    public async Task ThePrizeSum_IsTheGenerationsOwn()
    {
        var run = await PlayAsync(FullPlan, trainers: TestAltProfile.Instance.Trainers);

        Assert.Equal([20, 20], run.Events.Of<PrizeMoneyWon>().Select(p => p.Amount));
    }

    [Theory]
    [InlineData(EncounterTier.Elite, 0)]
    [InlineData(EncounterTier.Boss, 1)]
    public async Task LosingToATrainer_PaysNothing(EncounterTier losesAt, int prizes)
    {
        var run = await PlayAsync(FullPlan, losesAt, Gen1);

        Assert.Equal(prizes, run.Events.Of<PrizeMoneyWon>().Count());
    }

    [Fact]
    public async Task ARunWithoutTrainers_PaysNothing()
    {
        var run = await PlayAsync(FullPlan);

        Assert.Empty(run.Events.Of<PrizeMoneyWon>());
        Assert.Null(run.Events.Of<BiomeNodePlanRevealed>().First().Boss);
    }

    [Theory]
    [InlineData("youngster", 11, 5)]
    [InlineData("burglar", 11, 28)]
    [InlineData("burglar", 30, 77)]
    [InlineData("swimmer", 3, 1)]
    [InlineData("leader", 14, 40)]
    [InlineData("leader", 21, 59)]
    public void ThePrize_IsTheClassMoneyTimesTheLastLevel_OnTheShopsScale(
        string trainerClass,
        int level,
        int gold
    )
    {
        var trainer = Gen1
            .ByType.Values.SelectMany(t => t.Classes)
            .Append(Gen1.Leader)
            .First(c => c.Id == trainerClass);

        Assert.Equal(gold, RunMoney.ToGold(Gen1.PrizeMoney(trainer, level)));
    }
}
