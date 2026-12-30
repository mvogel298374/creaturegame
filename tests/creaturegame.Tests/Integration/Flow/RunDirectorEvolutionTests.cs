using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Tests.TestSupport;
using static creaturegame.Tests.TestSupport.TestFighters;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>
/// The evolution wiring in <see cref="RunDirector"/>: after a win that <b>levels the player up</b> (Gen 1
/// attempts evolution on level-up), the injected resolver is consulted; the player is then offered the
/// evolution and can allow or cancel it. The resolver is stubbed here (the IEvolutionRules decision + DB
/// resolution are tested separately) so this pins the orchestration — the level-up gate, the offer→decision
/// flow, the apply/learn on allow, and the no-op on cancel.
/// </summary>
public class RunDirectorEvolutionTests
{
    // Charmander(4) → Charmeleon(5); a learnset move at level 6 (the level the player reaches below), so the
    // post-evolution learn step auto-learns it into a free slot.
    private static (PokemonSpecies Form, EvolutionOutcome Outcome) Charmeleon()
    {
        var form = new PokemonSpecies
        {
            Id = 5,
            Name = "charmeleon",
            BaseHP = 58,
            BaseAttack = 64,
            BaseDefense = 58,
            BaseSpecial = 80,
            BaseSpeed = 80,
            Type1 = DamageType.Fire,
            GrowthRate = GrowthRate.MediumSlow,
            BaseExperience = 142,
        };
        var evoMove = new Attack("flamethrower", "") { Id = 53, BaseDamage = 95 };
        return (
            form,
            new EvolutionOutcome(
                form,
                [new LearnsetMove(6, evoMove)],
                CanBeCancelled: true,
                RevivesFainted: true
            )
        );
    }

    // A win that levels a level-5 MediumFast player to exactly level 6: floor(199 * 5 / 7) = 142 XP, and
    // exp(5)=125, exp(6)=216, exp(7)=343 → 267 lands on 6. Then a bruiser ends the run (one evolution check).
    private static Func<
        Creature,
        int,
        BiomeDefinition?,
        EncounterTier,
        Task<Creature>
    > WinThenLose()
    {
        int built = 0;
        return (_, _, _, _) =>
        {
            built++;
            var enemy =
                built == 1
                    ? Fighter("Pushover", hp: 1, attack: 1, speed: 1, level: 5)
                    : Fighter("Bruiser", hp: 999, attack: 999, speed: 999, level: 50);
            enemy.SpeciesBaseExperience = built == 1 ? 199 : 50;
            return Task.FromResult(enemy);
        };
    }

    private static RunDirector BuildRunner(
        Creature player,
        IBattleInput playerInput,
        RecordingEmitter recorder,
        Func<Creature, EvolutionContext, Task<EvolutionOutcome?>> checkEvolution,
        RunRules? runRules = null,
        bool generationTeachesSkipped = false
    ) =>
        new(
            player,
            WinThenLose(),
            Gen1TypeChart.Instance,
            playerInput,
            new ScriptedInput("tackle"),
            movePool: Array.Empty<Attack>(),
            new RunDirectorOptions
            {
                Emitter = recorder,
                Rules = new ScriptableRules()
                    .Deterministic()
                    .SkippedLevelsTeach(generationTeachesSkipped),
                Rng = new SeededRandomSource(0),
                CheckEvolution = checkEvolution,
                RunRules = runRules,
            }
        );

    [Fact]
    public async Task Runner_OnLevelUp_OffersAndAppliesEvolution_WhenAllowed()
    {
        var player = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 5);
        player.SpeciesId = 4;
        var (_, outcome) = Charmeleon();

        int checks = 0;
        var recorder = new RecordingEmitter();
        // Default ScriptedInput allows the evolution (ConfirmEvolutionAsync default = true).
        var runner = BuildRunner(
            player,
            new ScriptedInput("tackle"),
            recorder,
            (_, _) => Task.FromResult(checks++ == 0 ? outcome : null)
        );

        await runner.RunAsync();

        // Offered, then evolved — both carry the from/to identity for the modal + morph.
        var offered = Assert.Single(recorder.Of<EvolutionOffered>());
        Assert.Equal(
            (4, 5, "CHARMANDER", "CHARMELEON"),
            (offered.FromSpeciesId, offered.ToSpeciesId, offered.FromName, offered.ToName)
        );
        var evolved = Assert.Single(recorder.Of<CreatureEvolved>());
        Assert.Equal(5, evolved.ToSpeciesId);

        // The player was mutated into the new form and the evolved learnset was seated.
        Assert.Equal(5, player.SpeciesId);
        Assert.Equal("CHARMELEON", player.Name);
        Assert.Equal(58, player.BaseHP);

        // The evolved form's level-6 move was learned, after the evolution event.
        var learned = Assert.Single(recorder.Of<MoveLearned>());
        Assert.Equal("flamethrower", learned.MoveName);
        Assert.Contains(player.MoveSet, m => m.Base.Id == 53);
        Assert.Empty(recorder.Of<EvolutionCancelled>());

        var events = recorder.Events.ToList();
        Assert.True(events.IndexOf(offered) < events.IndexOf(evolved));
        Assert.True(events.IndexOf(evolved) < events.IndexOf(learned));
    }

    // 142 XP on top of exp(5) lands on level 6, x 8 on level 10; four full slots turn every offer into a prompt.
    [Theory]
    [InlineData(6, false, false, new[] { "both-6" }, new[] { "both-6" })]
    [InlineData(6, true, false, new[] { "both-6" }, new string[0])]
    [InlineData(10, false, false, new[] { "old-10", "both-10" }, new[] { "new-10", "both-10" })]
    [InlineData(
        10,
        false,
        true,
        new[] { "both-6", "old-7", "shared", "old-10", "both-10" },
        new[] { "new-10", "both-10" }
    )]
    [InlineData(
        10,
        true,
        false,
        new[] { "both-6", "old-7", "shared", "old-10", "both-10" },
        new[] { "new-8", "new-10" }
    )]
    public async Task Runner_AWinThatEvolves_OffersTheOldFormsMovesThenTheNewForms(
        int levelReached,
        bool runTeachesSkipped,
        bool generationTeachesSkipped,
        string[] fromOldForm,
        string[] fromNewForm
    )
    {
        static LearnsetMove At(int level, int id, string name) =>
            new(level, new Attack(name, "") { Id = id });
        var player = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 5);
        player.SpeciesId = 4;
        for (int id = 901; id <= 903; id++)
            player.AddAttack(new Attack($"filler-{id}", "") { Id = id });
        player.Learnset =
        [
            At(5, 911, "old-5"),
            At(6, 915, "both-6"),
            At(7, 912, "old-7"),
            At(8, 913, "shared"),
            At(10, 914, "old-10"),
            At(10, 916, "both-10"),
        ];
        var outcome = Charmeleon().Outcome with
        {
            NewLearnset =
            [
                At(5, 921, "new-5"),
                At(6, 915, "both-6"),
                At(8, 922, "new-8"),
                At(9, 913, "shared"),
                At(10, 923, "new-10"),
                At(10, 916, "both-10"),
                At(11, 924, "new-11"),
            ],
        };
        double xpMultiplier = levelReached == 10 ? 8.0 : 1.0;
        var recorder = new RecordingEmitter();
        var runner = BuildRunner(
            player,
            new ScriptedInput("tackle"),
            recorder,
            (member, _) => Task.FromResult(member.SpeciesId == 4 ? outcome : null),
            new RunRules
            {
                XpMultiplierEarly = xpMultiplier,
                XpMultiplierLate = xpMultiplier,
                SkippedLevelsTeachMoves = runTeachesSkipped,
            },
            generationTeachesSkipped
        );

        await runner.RunAsync();

        Assert.Equal(levelReached, player.Level);
        var events = recorder.Events.ToList();
        int evolvedAt = events.FindIndex(e => e is CreatureEvolved);
        static IEnumerable<string> Offers(IEnumerable<BattleEvent> slice) =>
            slice.OfType<MoveReplacementRequired>().Select(e => e.NewMoveName);
        Assert.Equal(fromOldForm, Offers(events.Take(evolvedAt)));
        Assert.Equal(fromNewForm, Offers(events.Skip(evolvedAt)));
    }

    // docs/TODO.md — Creature Naming: a nicknamed creature keeps its nickname through evolution (Creature.EvolveTo),
    // so CreatureEvolved.ToName ("Sprout") and .ToSpeciesName ("CHARMELEON") must diverge — the announcement needs
    // the species name, not the nickname repeated back. Found by `pr-review`, 2026-09-14.
    [Fact]
    public async Task Runner_OnEvolution_CarriesTheSpeciesNameSeparately_WhenThePlayerIsNicknamed()
    {
        var player = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 5);
        player.SpeciesId = 4;
        player.Name = "Sprout"; // diverges from SpeciesName ("CHARMANDER") — a player nickname
        var (_, outcome) = Charmeleon();

        int checks = 0;
        var recorder = new RecordingEmitter();
        var runner = BuildRunner(
            player,
            new ScriptedInput("tackle"),
            recorder,
            (_, _) => Task.FromResult(checks++ == 0 ? outcome : null)
        );

        await runner.RunAsync();

        var evolved = Assert.Single(recorder.Of<CreatureEvolved>());
        Assert.Equal("Sprout", evolved.ToName); // the nickname is kept
        Assert.Equal("CHARMELEON", evolved.ToSpeciesName); // what it evolved into

        // The creature itself keeps the nickname; only its species identity advanced.
        Assert.Equal("Sprout", player.Name);
        Assert.Equal("CHARMELEON", player.SpeciesName);
    }

    // The party strip is fed ONLY by PartyUpdated snapshots, while the nameplate/HUD retarget on CreatureEvolved
    // directly — so an evolution must push a fresh snapshot or the roster row keeps the old name next to a
    // correct nameplate. The win's own level-up snapshot doesn't cover it: that one is emitted inside Battle,
    // BEFORE the evolution runs, so it still carries "CHARMANDER". Hence the assertion is on the LAST snapshot
    // and on its ordering after the morph, not merely on one existing.
    [Fact]
    public async Task Runner_OnFieldEvolution_PushesAPartySnapshotCarryingTheNewName()
    {
        var player = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 5);
        player.SpeciesId = 4;
        var (_, outcome) = Charmeleon();

        int checks = 0;
        var recorder = new RecordingEmitter();
        var runner = BuildRunner(
            player,
            new ScriptedInput("tackle"),
            recorder,
            (_, _) => Task.FromResult(checks++ == 0 ? outcome : null)
        );

        await runner.RunAsync();

        var evolved = Assert.Single(recorder.Of<CreatureEvolved>());

        var snapshots = recorder.Of<PartyUpdated>().ToList();
        Assert.NotEmpty(snapshots);
        var row = Assert.Single(snapshots[^1].Members);
        Assert.Equal("CHARMELEON", row.Name);
        Assert.Equal(5, row.SpeciesId);

        var events = recorder.Events.ToList();
        Assert.True(
            events.IndexOf(evolved) < events.LastIndexOf(snapshots[^1]),
            "the roster repaint must follow the morph, or it carries the pre-evolution name"
        );
    }

    [Fact]
    public async Task Runner_OnLevelUp_Cancelled_LeavesCreatureUnchanged()
    {
        var player = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 5);
        player.SpeciesId = 4;
        var (_, outcome) = Charmeleon();

        var recorder = new RecordingEmitter();
        // This input declines the evolution (Gen 1 B-cancel). It re-offers at the next level-up (not tested
        // here — the run ends after this battle); the point is the creature is untouched on cancel.
        var runner = BuildRunner(
            player,
            new CancelEvolutionInput("tackle"),
            recorder,
            (_, _) => Task.FromResult<EvolutionOutcome?>(outcome)
        );

        await runner.RunAsync();

        Assert.Single(recorder.Of<EvolutionOffered>());
        Assert.Single(recorder.Of<EvolutionCancelled>());
        Assert.Empty(recorder.Of<CreatureEvolved>());

        // A B-cancel is NOT an evolution, so it must not push the roster repaint a real morph does — the specific
        // quirk the `anyEvolved` gate exists to get right, and the one the positive test above cannot catch (it
        // would stay green if the gate were widened to "an evolution was offered"). Scoped to events at or after
        // the cancel: the win's own level-up already emitted a snapshot from Battle earlier in the run, so a bare
        // Empty assertion would fail for a reason unrelated to evolution.
        var events = recorder.Events.ToList();
        Assert.DoesNotContain(
            events.Skip(events.IndexOf(recorder.Of<EvolutionCancelled>().Single())),
            e => e is PartyUpdated
        );

        // Untouched: still Charmander, no evolution move learned.
        Assert.Equal(4, player.SpeciesId);
        Assert.Equal("CHARMANDER", player.Name);
        Assert.DoesNotContain(player.MoveSet, m => m.Base.Id == 53);
    }

    [Fact]
    public async Task Runner_AStoneAndALevelUpInOneWin_EvolveTheirOwnMembers_StoneFirst()
    {
        var lead = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 5);
        lead.SpeciesId = 4;
        var bench = Fighter("VULPIX", hp: 50, attack: 10, speed: 10, level: 5);
        bench.SpeciesId = 37;
        var party = new Party(lead);
        party.Add(bench);
        var (_, levelOutcome) = Charmeleon();
        var ninetales = new PokemonSpecies
        {
            Id = 38,
            Name = "ninetales",
            BaseHP = 73,
            Type1 = DamageType.Fire,
        };

        var recorder = new RecordingEmitter();
        var runner = new RunDirector(
            lead,
            WinThenLose(),
            Gen1TypeChart.Instance,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            movePool: [],
            new RunDirectorOptions
            {
                Emitter = recorder,
                Rules = new ScriptableRules().Deterministic(),
                Rng = new SeededRandomSource(0),
                Party = party,
                RewardSupplier = (_, _) =>
                    new RewardChoice([new StoneRewardOption(82, "fire-stone", [false, true])]),
                CheckEvolution = (member, trigger) =>
                    Task.FromResult(
                        (member.SpeciesId, trigger) switch
                        {
                            (4, EvolutionContext.LeveledTo) => levelOutcome,
                            (37, EvolutionContext.StoneUsed { StoneItemId: 82 }) =>
                                new EvolutionOutcome(ninetales, [], false, true),
                            _ => null,
                        }
                    ),
            }
        );

        await runner.RunAsync();

        Assert.Equal((5, 38), (lead.SpeciesId, bench.SpeciesId));
        Assert.Equal([bench.Id, lead.Id], recorder.Of<CreatureEvolved>().Select(e => e.CreatureId));
        Assert.Equal(lead.Id, Assert.Single(recorder.Of<EvolutionOffered>()).CreatureId);
        Assert.Equal(
            ["CHARMELEON", "NINETALES"],
            recorder.Of<PartyUpdated>().Last().Members.Select(m => m.Name)
        );
    }

    [Fact]
    public async Task Runner_NoLevelUp_DoesNotOfferEvolution()
    {
        // A level-50 player winning a tiny-XP pushover gains no level → the evolution check never runs, even
        // though the resolver would return an outcome.
        var player = Fighter("CHARMANDER", hp: 200, attack: 999, speed: 100, level: 50);
        player.SpeciesId = 4;
        var (_, outcome) = Charmeleon();

        int calls = 0;
        var recorder = new RecordingEmitter();
        var runner = BuildRunner(
            player,
            new ScriptedInput("tackle"),
            recorder,
            (_, _) =>
            {
                calls++;
                return Task.FromResult<EvolutionOutcome?>(outcome);
            }
        );

        await runner.RunAsync();

        Assert.Equal(0, calls); // resolver never consulted without a level-up
        Assert.Empty(recorder.Of<EvolutionOffered>());
        Assert.Empty(recorder.Of<CreatureEvolved>());
    }

    [Fact]
    public async Task Runner_NullResolver_BehavesAsPlainChain_NoEvolution()
    {
        var player = Fighter("PLAYER", hp: 200, attack: 999, speed: 100, level: 5);

        var recorder = new RecordingEmitter();
        var runner = new RunDirector(
            player,
            WinThenLose(),
            Gen1TypeChart.Instance,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            movePool: Array.Empty<Attack>(),
            new RunDirectorOptions
            {
                Emitter = recorder,
                Rules = new ScriptableRules().Deterministic(),
                Rng = new SeededRandomSource(0),
            }
        );

        await runner.RunAsync();

        Assert.Empty(recorder.Of<EvolutionOffered>());
        Assert.Empty(recorder.Of<CreatureEvolved>());
        Assert.Single(recorder.Of<RunEnded>());
    }

    // A player input that plays a scripted move but declines any evolution offer.
    private sealed class CancelEvolutionInput(string move) : IBattleInput
    {
        private readonly ScriptedInput _inner = new(move);

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context) =>
            _inner.ChooseMoveAsync(context);

        public Task<bool> ConfirmEvolutionAsync(EvolutionPromptContext context) =>
            Task.FromResult(false);
    }
}
