using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>The run's PC: newcomers sent there from a full party, and the moves at a Poké Center.</summary>
public class RunDirectorStorageTests
{
    private static readonly Item MasterBall = new()
    {
        Id = 1,
        Name = "master-ball",
        Category = ItemCategory.Ball,
        CatchesAlways = true,
    };

    private static Creature Member(string name)
    {
        var member = Fighter(name, hp: 300, attack: 999, speed: 100, defense: 50);
        // Random otherwise, and a level-up reads them.
        (member.DvHP, member.DvAttack, member.DvDefense) = (8, 8, 8);
        (member.DvSpecial, member.DvSpeed) = (8, 8);
        return member;
    }

    private static Party PartyOf(int count)
    {
        var party = new Party(Member("M0"));
        for (int i = 1; i < count; i++)
            party.Add(Member($"M{i}"));
        return party;
    }

    // Biomes of one wild fight and one boss; the foe after `wins` wins is unbeatable.
    private static (RunDirector Runner, RecordingEmitter Events) Build(
        Party party,
        ScriptedInput input,
        int wins = 2,
        string? channel = null,
        int pcCapacity = 240,
        Func<Creature>? newcomer = null
    )
    {
        var solo = new BiomeDefinition("solo", "Solo", Region.Kanto, [DamageType.Normal], []);
        var events = new RecordingEmitter();
        var bag = new Bag();
        if (channel == "MasterBall")
            bag.Add(MasterBall.Id);
        int built = 0,
            offers = 0;
        Task<Creature?> Offer(string source) =>
            Task.FromResult(
                channel == source && offers++ == 0 ? (newcomer ?? (() => Hurt("Newbie")))() : null
            );
        var runner = new RunDirector(
            party.Lead,
            (_, _, _, _) =>
            {
                var foe =
                    built++ < wins
                        ? Fighter("Push", hp: 1, attack: 1, speed: 1, level: 5)
                        : Fighter("Bruiser", hp: 9999, attack: 999, speed: 999);
                foe.SpeciesBaseExperience = 200;
                return Task.FromResult(foe);
            },
            Gen1TypeChart.Instance,
            input,
            AutoSelectInput.Instance,
            movePool: [],
            new RunDirectorOptions
            {
                Emitter = events,
                Rules = new ScriptableRules().Deterministic(),
                Rng = new SeededRandomSource(0),
                PlayableBiomes = [solo],
                NodePlanFactory = (_, _) => [RunNodeKind.WildBattle, RunNodeKind.BossBattle],
                Party = party,
                Pc = new PcRules(pcCapacity, TakingOutRecalculatesStats: false),
                PlayerBag = bag,
                RunRules = new RunRules { BenchXpShare = 1 },
                DraftSupplier = (_, _) => Offer("ThemedDraft"),
                BossCatchSupplier = (_, _) => Offer("BossCatch"),
                CaughtFoeSupplier = (_, _) => Offer("MasterBall"),
            }
        );
        return (runner, events);
    }

    private static Creature Hurt(string name)
    {
        var creature = Member(name);
        creature.Attributes.HP = 1;
        creature.CarriedStatus = new CarriedStatus(StatusCondition.Poison, 0);
        creature.MoveSet[0].PowerPointsCurrent = 0;
        return creature;
    }

    private static void StoreIn(RunDirector runner, Creature creature)
    {
        runner.State.Ids.Assign(creature);
        Assert.True(runner.State.Storage.Store(creature));
    }

    [Theory]
    [InlineData("ThemedDraft")]
    [InlineData("BossCatch")]
    [InlineData("MasterBall")]
    public async Task AFullParty_CanSendTheNewcomerToThePc_NicknamedAndAsItIs(string channel)
    {
        var party = PartyOf(Party.MaxSize);
        var before = party.Members;
        var input = new ScriptedInput("tackle").SendsAcquisitionToPc("Sparky");
        if (channel == "MasterBall")
            input.UsesItemNext(MasterBall);
        var (runner, events) = Build(party, input, channel: channel);

        await runner.RunAsync();

        var offer = Assert.Single(events.Of<AcquisitionOffered>());
        Assert.Equal((channel, true, false), (offer.Source, offer.PartyFull, offer.PcFull));
        var stored = Assert.Single(runner.State.Storage.Stored);
        Assert.Equal(
            new SentToPc("Sparky", stored.Id, stored.SpeciesId),
            Assert.Single(events.Of<SentToPc>())
        );
        Assert.Equal((1, 0), (stored.Attributes.HP, stored.MoveSet[0].PowerPointsCurrent));
        Assert.NotNull(stored.CarriedStatus);
        Assert.Equal(before, party.Members);
        Assert.Empty(events.Of<CreatureAcquired>());
    }

    [Theory]
    [InlineData(6, 0)] // a full PC
    [InlineData(2, 240)] // room in the party
    public async Task SendingToThePc_IsADecline_WhenThePcIsFullOrThePartyIsNot(
        int members,
        int capacity
    )
    {
        var party = PartyOf(members);
        var (runner, events) = Build(
            party,
            new ScriptedInput("tackle").SendsAcquisitionToPc(),
            channel: "BossCatch",
            pcCapacity: capacity
        );

        await runner.RunAsync();

        Assert.Equal(capacity == 0, Assert.Single(events.Of<AcquisitionOffered>()).PcFull);
        Assert.Single(events.Of<AcquisitionDeclined>());
        Assert.Empty(runner.State.Storage.Stored);
        Assert.Equal(members, party.Count);
    }

    [Fact]
    public async Task AStoredPokemon_ComesBackAsItWas_WithNoExp_AndTheCenterHealsIt()
    {
        var newbie = Hurt("Newbie");
        var party = PartyOf(Party.MaxSize);
        int expWhenOffered = newbie.Experience;
        // Two PC visits: the first leaves it stored through another biome, the second swaps it in.
        var input = new ScriptedInput("tackle")
            .SendsAcquisitionToPc("Sparky")
            .UsesPc(
                _ => CloseStorage.Instance,
                c => new SwapCreatures(c.Party.Members[3].Id, c.Storage.Stored[0].Id)
            );
        var (runner, events) = Build(
            party,
            input,
            wins: 4,
            channel: "BossCatch",
            newcomer: () => newbie
        );

        await runner.RunAsync();

        Assert.Same(newbie, party.Members[3]);
        Assert.Equal(
            ("Sparky", 50, expWhenOffered),
            (newbie.Name, newbie.Level, newbie.Experience)
        );
        Assert.Equal("tackle", Assert.Single(newbie.MoveSet).Base.Name);
        Assert.Equal("M3", Assert.Single(runner.State.Storage.Stored).Name);
        Assert.True(party.Members[1].Experience > expWhenOffered); // the bench earns, the PC doesn't
        var moved = Assert.Single(events.Of<StorageChanged>());
        Assert.Equal(("M3", "Sparky"), (moved.StoredName, moved.TakenOutName));
        Assert.Equal(1, moved.Party[3].Hp);
        var healed = events.Events.SkipWhile(x => x != moved).OfType<PartyUpdated>().ElementAt(1);
        Assert.Equal(300, healed.Members[3].Hp);
    }

    [Fact]
    public async Task ThePc_OpensBeforeTheHealAndTheLeadChoice_OnlyWhenSomeoneIsStored()
    {
        var input = new ScriptedInput("tackle").UsesPc(
            _ => CloseStorage.Instance,
            c => new TakeOutCreature(c.Storage.Stored[0].Id)
        );
        var (runner, events) = Build(PartyOf(2), input, wins: 6);
        StoreIn(runner, Member("Stored"));

        await runner.RunAsync();

        var stops = events
            .Events.Where(e => e is PlayerRecovered or StorageOffered or LeadChoiceOffered)
            .Select(e => e.GetType());
        Assert.Equal(
            [
                typeof(StorageOffered),
                typeof(PlayerRecovered),
                typeof(LeadChoiceOffered),
                typeof(StorageOffered),
                typeof(PlayerRecovered),
                typeof(LeadChoiceOffered),
                typeof(PlayerRecovered), // the third stop: the PC is empty again
                typeof(LeadChoiceOffered),
            ],
            stops
        );
    }

    [Fact]
    public async Task ALonePokemon_ThatTakesASecondOneOut_GetsALeadChoice()
    {
        var input = new ScriptedInput("tackle")
            .UsesPc(c => new TakeOutCreature(c.Storage.Stored[0].Id))
            .PicksLead(1);
        var (runner, events) = Build(PartyOf(1), input);
        StoreIn(runner, Member("Stored"));

        await runner.RunAsync();

        Assert.Equal(2, Assert.Single(events.Of<LeadChoiceOffered>()).Party.Count);
        Assert.Equal("Stored", events.Of<LeadChanged>().First().Name);
    }

    [Fact]
    public async Task APartyThatStoresAllButOne_GetsNoLeadChoice()
    {
        var input = new ScriptedInput("tackle").UsesPc(c => new StoreCreature(
            c.Party.Members[1].Id
        ));
        var (runner, events) = Build(PartyOf(2), input);
        StoreIn(runner, Member("Stored"));

        await runner.RunAsync();

        Assert.Empty(events.Of<LeadChoiceOffered>());
        Assert.Equal(1, runner.State.Party.Count);
    }

    [Fact]
    public async Task ARunThatNeverUsesThePc_PlaysTheSameAsOneWithoutIt()
    {
        async Task<List<BattleEvent>> Play(int capacity)
        {
            var (runner, events) = Build(
                PartyOf(Party.MaxSize),
                new ScriptedInput("tackle"),
                wins: 6,
                channel: "BossCatch",
                pcCapacity: capacity
            );
            await runner.RunAsync();
            return [.. events.Events];
        }

        var with = await Play(240);
        var without = await Play(0);

        Assert.Equal(without.Select(e => e.GetType()), with.Select(e => e.GetType()));
        Assert.Equal(without.OfType<DamageDealt>(), with.OfType<DamageDealt>());
        Assert.Empty(with.OfType<StorageOffered>());
    }

    [Fact]
    public void ANewRun_StartsWithAnEmptyPc() =>
        Assert.True(Build(PartyOf(1), new ScriptedInput()).Runner.State.Storage.IsEmpty);

    // ── The moves themselves ────────────────────────────────────────────────────────────────────────

    private static async Task<(RunState State, RecordingEmitter Events)> VisitPc(
        Party party,
        Creature[] stored,
        int capacity,
        params Func<StorageContext, StorageAction>[] moves
    ) => await VisitPc(party, stored, capacity, recalculates: false, moves);

    private static async Task<(RunState State, RecordingEmitter Events)> VisitPc(
        Party party,
        Creature[] stored,
        int capacity,
        bool recalculates,
        params Func<StorageContext, StorageAction>[] moves
    )
    {
        var state = new RunState(party, new PcRules(capacity, recalculates));
        foreach (var creature in stored)
            state.Storage.Store(state.Ids.Assign(creature));
        var events = new RecordingEmitter();
        await new StorageRunEvent().RunAsync(
            new RunContext(state, events, new ScriptedInput().UsesPc(moves), null)
        );
        return (state, events);
    }

    [Theory]
    [InlineData(0, "M1")] // the lead leaves: the first standing member leads
    [InlineData(1, "M0")]
    [InlineData(2, "M0")]
    public async Task StoringAMember_KeepsTheRightLead(int slot, string expectedLead)
    {
        var (state, events) = await VisitPc(
            PartyOf(3),
            [Member("Stored")],
            240,
            c => new StoreCreature(c.Party.Members[slot].Id)
        );

        Assert.Equal(expectedLead, state.Party.Lead.Name);
        Assert.Equal(
            expectedLead,
            events.Of<PartyUpdated>().Single().Members.Single(m => m.IsLead).Name
        );
        Assert.Equal(slot == 0 ? 1 : 0, events.Of<LeadChanged>().Count());
        Assert.Equal(["Stored", $"M{slot}"], state.Storage.Stored.Select(c => c.Name));
    }

    [Fact]
    public async Task StoringAMemberBelowTheLeadsSlot_KeepsTheLead()
    {
        var party = PartyOf(3);
        party.SetLead(2);

        var (state, events) = await VisitPc(
            party,
            [Member("Stored")],
            240,
            c => new StoreCreature(c.Party.Members[0].Id)
        );

        Assert.Equal(("M2", 1), (state.Party.Lead.Name, state.Party.LeadIndex));
        Assert.Empty(events.Of<LeadChanged>());
    }

    [Fact]
    public async Task TheLastStandingMember_CannotBeStored_ButCanBeSwapped()
    {
        var party = PartyOf(2);
        party.Members[1].Attributes.HP = 0;

        var (state, events) = await VisitPc(
            party,
            [Member("Stored")],
            240,
            c => new StoreCreature(c.Party.Lead.Id),
            c => new SwapCreatures(c.Party.Lead.Id, c.Storage.Stored[0].Id)
        );

        Assert.Single(events.Of<StorageChanged>()); // the store changed nothing
        Assert.Equal(["Stored", "M1"], state.Party.Members.Select(m => m.Name));
        Assert.Equal("Stored", state.Party.Lead.Name);
    }

    [Fact]
    public async Task TheLastStandingMember_CannotBeSwappedForAFaintedOne()
    {
        var fainted = Member("Fainted");
        fainted.Attributes.HP = 0;

        var (state, events) = await VisitPc(
            PartyOf(1),
            [fainted],
            240,
            c => new SwapCreatures(c.Party.Lead.Id, c.Storage.Stored[0].Id)
        );

        Assert.Empty(events.Of<StorageChanged>());
        Assert.Equal("M0", state.Party.Lead.Name);
        Assert.Same(fainted, Assert.Single(state.Storage.Stored));
    }

    [Theory]
    [InlineData(true, false, 20)]
    [InlineData(true, true, 20)]
    [InlineData(true, false, 0)] // a fainted one isn't revived
    [InlineData(false, false, 20)]
    public async Task TakingAPokemonOut_RecalculatesItsStats_IfTheGenerationDoes(
        bool recalculates,
        bool bySwap,
        int hp
    )
    {
        var trained = new Creature("Trained") { Level = 50 };
        trained.InitializeFromSpecies(
            new PokemonSpecies
            {
                BaseHP = 100,
                BaseAttack = 100,
                BaseDefense = 100,
                BaseSpecial = 100,
                BaseSpeed = 100,
            }
        );
        var fresh = (trained.Attributes.MaxHP, trained.Attributes.Attack);
        (trained.ExpHP, trained.ExpAttack) = (65535, 65535);
        trained.Attributes.HP = hp;

        await VisitPc(
            PartyOf(2),
            [trained],
            240,
            recalculates,
            c =>
                bySwap
                    ? new SwapCreatures(c.Party.Members[1].Id, c.Storage.Stored[0].Id)
                    : new TakeOutCreature(c.Storage.Stored[0].Id)
        );

        Assert.Equal(recalculates, trained.Attributes.MaxHP > fresh.MaxHP);
        Assert.Equal(recalculates, trained.Attributes.Attack > fresh.Attack);
        Assert.Equal(hp, trained.Attributes.HP);
    }

    [Fact]
    public async Task SwappingTheLeadOut_MakesTheFirstStandingMemberLead()
    {
        var party = PartyOf(3);
        party.SetLead(2);

        var (state, _) = await VisitPc(
            party,
            [Member("Stored")],
            240,
            c => new SwapCreatures(c.Party.Lead.Id, c.Storage.Stored[0].Id)
        );

        Assert.Equal(["M0", "M1", "Stored"], state.Party.Members.Select(m => m.Name));
        Assert.Equal("M0", state.Party.Lead.Name);
    }

    [Fact]
    public async Task AFullPc_RefusesAStore_ButStillSwaps()
    {
        var (state, events) = await VisitPc(
            PartyOf(2),
            [Member("Stored")],
            capacity: 1,
            c => new StoreCreature(c.Party.Members[1].Id),
            c => new SwapCreatures(c.Party.Members[1].Id, c.Storage.Stored[0].Id)
        );

        Assert.Single(events.Of<StorageChanged>());
        Assert.Equal("M1", Assert.Single(state.Storage.Stored).Name);
        Assert.Equal(["M0", "Stored"], state.Party.Members.Select(m => m.Name));
    }

    [Fact]
    public async Task AStaleOrInvalidRequest_ChangesNothing()
    {
        var party = PartyOf(Party.MaxSize);
        var before = party.Members;

        var (state, events) = await VisitPc(
            party,
            [Member("Stored")],
            240,
            _ => new StoreCreature(999),
            c => new StoreCreature(c.Storage.Stored[0].Id),
            c => new TakeOutCreature(c.Storage.Stored[0].Id), // the party is full
            c => new SwapCreatures(c.Party.Lead.Id, 999),
            c => new SwapCreatures(999, c.Storage.Stored[0].Id)
        );

        Assert.Equal(before, party.Members);
        Assert.Equal("Stored", Assert.Single(state.Storage.Stored).Name);
        Assert.IsType<StorageOffered>(Assert.Single(events.Events));
    }
}
