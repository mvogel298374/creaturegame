using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>A run on its <see cref="RunCourse"/>s: each from its first step to its gym, over after the last.</summary>
public class RunDirectorCourseTests
{
    private const string Pewter = "pewter-gym";
    private const string Cerulean = "cerulean-gym";

    private sealed record Played(
        IReadOnlyList<StoryRoute> Routes,
        RecordingEmitter Events,
        Party Party,
        List<(string Place, EncounterTier Tier)> Met,
        List<string> Rewarded,
        List<string> OfferedToJoin,
        List<string> DraftedAt,
        List<string> GymsPaid,
        List<int> BallCatchUp,
        List<string> ItemsAskedAt
    )
    {
        public IReadOnlyList<string> BadgesHeld { get; init; } = [];
    }

    private static async Task<Played> PlayAsync(
        int seed,
        string? losesAt = null,
        string? tradesAt = null,
        string? paysDayAt = null,
        Func<RewardChoice>? gymReward = null,
        ScriptedInput? input = null,
        int bench = 0,
        int pcCapacity = 0,
        TrainerItemStock? gymItems = null
    )
    {
        var profile = Gen1Profile.Instance;
        var rng = new SeededRandomSource(seed);
        var routes = StoryRoute.RollAll(profile.Story, profile.Region, rng);
        var party = new Party(Fighter("Player", hp: 500, attack: 999, speed: 100, level: 50));
        for (int i = 0; i < bench; i++)
            party.Add(Fighter($"Bench{i}", hp: 50, attack: 5, speed: 5, level: 50));
        var played = new Played(routes, new RecordingEmitter(), party, [], [], [], [], [], [], []);
        string place = "";
        var director = new RunDirector(
            party.Lead,
            (_, _, biome, tier) =>
            {
                place = biome!.Id;
                played.Met.Add((place, tier));
                if (place == tradesAt)
                {
                    var selfDestruct = SelfDestruct();
                    selfDestruct.Name = "tackle";
                    party.Lead.MoveSet.Clear();
                    party.Lead.AddAttack(selfDestruct);
                }
                if (place == paysDayAt)
                    party.Lead.MoveSet[0].Base.Effect = MoveEffect.PayDay;
                var foe =
                    place == losesAt
                        ? Fighter("Leader", hp: 999, attack: 999, speed: 999, level: 50)
                        : Fighter("Push", hp: 1, attack: 5, speed: 1, level: 5);
                if (gymItems is not null && place is (Pewter or Cerulean))
                {
                    foe = Fighter("Push", hp: 100, attack: 5, speed: 999, level: 5);
                    foe.Attributes.HP = 40;
                }
                foe.SpeciesBaseExperience = 50;
                return Task.FromResult(foe);
            },
            Gen1TypeChart.Instance,
            input ?? new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            movePool: [],
            new RunDirectorOptions
            {
                Emitter = played.Events,
                Rules = new ScriptableRules().Deterministic(),
                Rng = rng,
                Party = party,
                Pc = new PcRules(pcCapacity, TakingOutRecalculatesStats: false),
                Courses = [.. routes.Select(r => r.Course)],
                Wallet = new Wallet(),
                Trainers = profile.Trainers,
                MoneyToGold = money => money,
                RewardSupplier = (ctx, _) =>
                {
                    played.Rewarded.Add(place);
                    played.BallCatchUp.Add(ctx.BossesWithoutJoinOffer);
                    return RewardChoice.None;
                },
                GymRewardSupplier = (ctx, _) =>
                {
                    played.GymsPaid.Add(ctx.Gym.Id);
                    return Task.FromResult(gymReward?.Invoke() ?? RewardChoice.None);
                },
                GymItemSupplier = gym =>
                {
                    played.ItemsAskedAt.Add(gym.Id);
                    return gymItems;
                },
                BossCatchSupplier = (_, _) =>
                {
                    played.OfferedToJoin.Add(place);
                    return Task.FromResult<Creature?>(null);
                },
                DraftSupplier = (_, _) =>
                {
                    played.DraftedAt.Add(place);
                    return Task.FromResult<Creature?>(null);
                },
            }
        );
        await director.RunAsync();
        return played with { BadgesHeld = director.State.Badges };
    }

    [Fact]
    public async Task OnlyTheGyms_LetTheirTrainerUseItems()
    {
        var played = await PlayAsync(seed: 1);

        Assert.Contains(played.Met, m => m.Tier == EncounterTier.Boss && m.Place != Pewter);
        Assert.Equal([Pewter, Cerulean], played.ItemsAskedAt);
    }

    [Fact]
    public async Task TheItemsOfAGymsTrainer_AreUsedInEveryGymFight()
    {
        var potion = new Item
        {
            Id = 17,
            Name = "potion",
            Category = ItemCategory.Healing,
            HealAmount = 20,
        };
        var stock = new TrainerItemStock(
            "Leader",
            [(new TrainerItem(17, 1, new TrainerItemTrigger.HpBelow(1)), potion)]
        );

        var played = await PlayAsync(seed: 1, gymItems: stock);

        Assert.Equal(
            [("potion", "Leader"), ("potion", "Leader")],
            played.Events.Of<ItemUsed>().Select(u => (u.ItemName, u.TrainerName!))
        );
    }

    private static Creature Onix() => Fighter("Onix", hp: 40, attack: 40, speed: 40, level: 14);

    [Fact]
    public async Task ARun_OffersEveryStepOfEveryCourseInOrder_AndEndsWithTheLastGym()
    {
        foreach (int seed in Enumerable.Range(1, 20))
        {
            var run = await PlayAsync(seed);

            IEnumerable<IEnumerable<string>> steps = run.Routes.SelectMany(r =>
                r.Steps.Select(s => s.Select(p => p.Id).Order())
                    .Append(new[] { r.Leg.Gym.Id }.Order())
            );
            Assert.Equal(
                steps,
                run.Events.Of<BiomeChoiceOffered>().Select(o => o.Options.Select(b => b.Id).Order())
            );
            Assert.Equal(
                [(Pewter, EncounterTier.Boss), (Cerulean, EncounterTier.Boss)],
                run.Met.Where(m => m.Place is Pewter or Cerulean)
            );
            Assert.Equal(Cerulean, run.Met[^1].Place);
            Assert.Equal(["BossBattle"], run.Events.Of<BiomeNodePlanRevealed>().Last().NodeKinds);
            Assert.Equal("Misty", Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
            Assert.IsType<RunEnded>(run.Events.Events[^1]);
        }
    }

    [Fact]
    public async Task AGym_PaysOnlyItsOwnReward_AndTheLastOnePaysNothing()
    {
        var run = await PlayAsync(1);

        Assert.Equal([Pewter], run.GymsPaid);
        Assert.Equal(run.Routes.Sum(r => r.Steps.Count), run.OfferedToJoin.Count);
        Assert.NotEmpty(run.Rewarded);
        Assert.NotEmpty(run.DraftedAt);
        Assert.All(
            [run.Rewarded, run.OfferedToJoin, run.DraftedAt],
            places => Assert.Empty(places.Intersect([Pewter, Cerulean]))
        );
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Cerulean)]
    public async Task TheLastGym_LeadsToAPokeCenter_ThenEndsTheRunAsAWin(string? tradesAt)
    {
        var run = await PlayAsync(1, tradesAt: tradesAt, bench: 1);

        var after = run
            .Events.Events.SkipWhile(e => e is not BiomeEntered { BiomeId: Cerulean })
            .Where(e => e is RecoveryOffered or LeadChoiceOffered or RegionMapRevealed or RunEnded)
            .ToList();
        Assert.Equal([typeof(RecoveryOffered), typeof(RunEnded)], after.Select(e => e.GetType()));
        Assert.Equal("Misty", ((RunEnded)after[1]).BeatenBoss);
        Assert.Equal(tradesAt is null ? 0 : 1, run.Events.Of<LeadChanged>().Count());
    }

    [Theory]
    [InlineData(Pewter)]
    [InlineData(Cerulean)]
    public async Task LosingToALeader_EndsTheRunWithoutAWin(string gym)
    {
        var run = await PlayAsync(1, losesAt: gym);

        Assert.Equal(gym, run.Met[^1].Place);
        Assert.Null(Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(Pewter, 1)]
    [InlineData(Cerulean, 1)]
    public async Task EachGymWon_GivesItsBadge_TheLastOneAndAKnockoutTradeIncluded(
        string? tradesAt,
        int bench
    )
    {
        var run = await PlayAsync(1, tradesAt: tradesAt, bench: bench);

        Assert.Equal(
            ["boulder-badge", "cascade-badge"],
            run.Events.Of<BadgeWon>().Select(b => b.BadgeId)
        );
        Assert.Equal(["boulder-badge", "cascade-badge"], run.BadgesHeld);
    }

    [Fact]
    public async Task TheLeadersPrize_ThenTheBadge_ThenTheGymsReward()
    {
        var run = await PlayAsync(1, gymReward: () => new RewardChoice([new GoldRewardOption(10)]));

        Assert.Equal(
            [
                typeof(PrizeMoneyWon),
                typeof(BadgeWon),
                typeof(RewardChoiceOffered),
                typeof(PrizeMoneyWon),
                typeof(BadgeWon),
            ],
            AtTheGyms(run)
                .Where(e => e is PrizeMoneyWon or BadgeWon or RewardChoiceOffered)
                .Select(e => e.GetType())
        );
    }

    private static IEnumerable<BattleEvent> AtTheGyms(Played run)
    {
        bool atGym = false;
        foreach (var e in run.Events.Events)
        {
            if (e is BiomeEntered entered)
                atGym = entered.BiomeId is Pewter or Cerulean;
            if (atGym)
                yield return e;
        }
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(Cerulean, 1)]
    public async Task EveryLeader_PaysAndIsNamed_AKnockoutTradeIncluded(string? tradesAt, int bench)
    {
        var run = await PlayAsync(1, tradesAt: tradesAt, bench: bench);

        int prize = 99 * 5;
        Assert.Equal([prize, prize], AtTheGyms(run).OfType<PrizeMoneyWon>().Select(p => p.Amount));
        Assert.Equal(
            [new RouteBoss("Brock", "leader", true), new RouteBoss("Misty", "leader", true)],
            AtTheGyms(run).OfType<BiomeNodePlanRevealed>().Select(p => p.Boss!)
        );
    }

    [Fact]
    public async Task PayDaysCoins_ComeBetweenThePrizeAndTheBadge()
    {
        var run = await PlayAsync(1, paysDayAt: Pewter);

        Assert.Equal(
            [typeof(PrizeMoneyWon), typeof(CoinsPickedUp), typeof(BadgeWon)],
            AtTheGyms(run)
                .Where(e => e is PrizeMoneyWon or CoinsPickedUp or BadgeWon)
                .Take(3)
                .Select(e => e.GetType())
        );
    }

    [Fact]
    public async Task AKnockoutTrade_PaysBeforeTheNextLeadIsChosen()
    {
        var run = await PlayAsync(1, tradesAt: Pewter, bench: 1);

        Assert.Equal(
            [typeof(PrizeMoneyWon), typeof(SwitchInOffered), typeof(BadgeWon)],
            AtTheGyms(run)
                .Where(e => e is PrizeMoneyWon or SwitchInOffered or BadgeWon)
                .Take(3)
                .Select(e => e.GetType())
        );
    }

    [Theory]
    [InlineData(Pewter, null, 0)]
    [InlineData(null, Pewter, 0)]
    [InlineData(Cerulean, null, 1)]
    [InlineData(null, Cerulean, 1)]
    public async Task ALostGym_GivesNoBadgeAndNoPrize_EvenWhenTheLeaderFallsToo(
        string? losesAt,
        string? tradesAt,
        int badges
    )
    {
        var run = await PlayAsync(1, losesAt: losesAt, tradesAt: tradesAt);

        Assert.Equal(badges, run.Events.Of<BadgeWon>().Count());
        Assert.Equal(badges, AtTheGyms(run).OfType<PrizeMoneyWon>().Count());
        Assert.Null(Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
    }

    [Fact]
    public async Task EachCourse_RevealsItsOwnMap_AfterTheGymsPokeCenter()
    {
        var run = await PlayAsync(1);

        var maps = run.Events.Of<RegionMapRevealed>().ToList();
        Assert.Equal(
            ["Pallet Town to Pewter City", "Pewter City to Cerulean City"],
            maps.Select(m => m.LandName)
        );
        foreach (var (map, route) in maps.Zip(run.Routes))
        {
            var leader = Assert.Single(map.Biomes, b => b.LeaderName is not null);
            Assert.Equal(
                (route.Leg.Gym.Id, route.Leg.Gym.Leader.Name),
                (leader.Id, leader.LeaderName)
            );
            Assert.Equal(route.Stops.Select(s => s.Id), map.Biomes.Select(b => b.Id));
            Assert.Equal(route.Course.Layout.Routes, map.Routes);
        }
        var after = run.Events.Events.SkipWhile(e => e is not BiomeEntered { BiomeId: Pewter });
        Assert.Equal(
            [typeof(RecoveryOffered), typeof(RegionMapRevealed), typeof(BiomeChoiceOffered)],
            after
                .Where(e => e is RecoveryOffered or RegionMapRevealed or BiomeChoiceOffered)
                .Take(3)
                .Select(e => e.GetType())
        );
    }

    [Fact]
    public async Task TheNextMap_ComesAfterTheLeadChoice()
    {
        var run = await PlayAsync(1, bench: 1);

        var after = run
            .Events.Events.SkipWhile(e => e is not BiomeEntered { BiomeId: Pewter })
            .Where(e => e is LeadChoiceOffered or RegionMapRevealed)
            .ToList();
        Assert.IsType<LeadChoiceOffered>(after[0]);
        Assert.IsType<RegionMapRevealed>(after[1]);
    }

    [Fact]
    public async Task PickingTheLeadersPokemon_AddsItToTheParty_WithItsOwnId()
    {
        var onix = Onix();
        var run = await PlayAsync(
            1,
            gymReward: () => new RewardChoice([new CreatureRewardOption(onix)]),
            input: new ScriptedInput("tackle").AcceptsAcquisition("Rocky")
        );

        Assert.Same(onix, run.Party.Members[1]);
        Assert.Equal(("Rocky", 14), (onix.Name, onix.Level));
        Assert.NotEqual(run.Party.Lead.Id, onix.Id);
        Assert.NotEqual(0, onix.Id);
        Assert.Equal("GymReward", Assert.Single(run.Events.Of<AcquisitionOffered>()).Source);
        Assert.Empty(run.Events.Of<RewardGranted>());
    }

    [Fact]
    public async Task PickingTheLeadersPokemon_AndDecliningIt_ForfeitsTheReward_AndTheRunGoesOn()
    {
        var run = await PlayAsync(
            1,
            gymReward: () =>
                new RewardChoice([new CreatureRewardOption(Onix()), new GoldRewardOption(10)])
        );

        Assert.Single(run.Events.Of<AcquisitionOffered>());
        Assert.Equal(1, run.Party.Count);
        Assert.Empty(run.Events.Of<RewardGranted>());
        Assert.Equal(2, run.Events.Of<RegionMapRevealed>().Count());
    }

    [Fact]
    public async Task AMutualKnockoutAtAGym_WithAMemberStanding_PaysItsReward_AndTheRunGoesOn()
    {
        var run = await PlayAsync(1, tradesAt: Pewter, bench: 1);

        Assert.Equal("Bench0", Assert.Single(run.Events.Of<LeadChanged>()).Name);
        Assert.Equal([Pewter], run.GymsPaid);
        Assert.Equal("Misty", Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
    }

    [Fact]
    public async Task PickingTheLeadersPokemon_WithAFullParty_ReleasesTheChosenMember()
    {
        var onix = Onix();
        var run = await PlayAsync(
            1,
            gymReward: () => new RewardChoice([new CreatureRewardOption(onix)]),
            input: new ScriptedInput("tackle").AcceptsAcquisitionReplacing(2),
            bench: Party.MaxSize - 1
        );

        Assert.Equal(Party.MaxSize, run.Party.Count);
        Assert.Same(onix, run.Party.Members[2]);
        Assert.Equal("Bench1", Assert.Single(run.Events.Of<CreatureAcquired>()).ReplacedName);
    }

    [Fact]
    public async Task ALeadersPokemon_SentToThePc_OpensItBeforeTheNextMap_AndNotAfterTheLastGym()
    {
        var run = await PlayAsync(
            1,
            gymReward: () => new RewardChoice([new CreatureRewardOption(Onix())]),
            input: new ScriptedInput("tackle").SendsAcquisitionToPc("Rocky"),
            bench: Party.MaxSize - 1,
            pcCapacity: 240
        );

        Assert.Equal("Rocky", Assert.Single(run.Events.Of<SentToPc>()).Name);
        var stops = run
            .Events.Events.SkipWhile(e => e is not SentToPc)
            .Where(e =>
                e is RecoveryOffered or StorageOffered or LeadChoiceOffered or RegionMapRevealed
            )
            .Select(e => e.GetType())
            .ToList();
        Assert.Equal(
            [
                typeof(StorageOffered),
                typeof(RecoveryOffered),
                typeof(LeadChoiceOffered),
                typeof(RegionMapRevealed),
            ],
            stops.Take(4)
        );
        Assert.NotNull(Assert.Single(run.Events.Of<RunEnded>()).BeatenBoss);
        Assert.Equal(typeof(RecoveryOffered), stops[^1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheMasterBallsCatchUp_ResetsAtAGym_OnlyWhenThePokemonIsOnOffer(bool offered)
    {
        var run = await PlayAsync(
            1,
            gymReward: () =>
                new RewardChoice([
                    offered ? new CreatureRewardOption(Onix()) : new GoldRewardOption(10),
                ])
        );

        int firstOfLegTwo = run.Rewarded.FindIndex(p => p.StartsWith("route-3"));
        Assert.Equal(offered ? 0 : run.Routes[0].Steps.Count + 1, run.BallCatchUp[firstOfLegTwo]);
    }
}
