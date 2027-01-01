using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration;

/// <summary>
/// Drives <see cref="ItemAction"/> through a real <see cref="Battle"/>: the player uses a bag item on a
/// turn, the engine applies the effect, consumes from the bag, and the enemy still attacks. No mocks.
/// </summary>
public class ItemActionBattleTests
{
    // An input that plays a scripted sequence of turn choices (item or move), then defaults to attacking
    // with the first usable move. Enemy side uses ChooseMoveAsync (the default turn action wraps it).
    private sealed class TurnChoiceInput(params TurnChoice[] choices) : IBattleInput
    {
        private readonly Queue<TurnChoice> _choices = new(choices);

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context) =>
            Task.FromResult(context.Attacker.MoveSet.First(m => m.PowerPointsCurrent > 0));

        public Task<TurnChoice> ChooseTurnActionAsync(TurnContext context) =>
            Task.FromResult(
                _choices.Count > 0
                    ? _choices.Dequeue()
                    : (TurnChoice)
                        new MoveTurnChoice(
                            context.Attacker.MoveSet.First(m => m.PowerPointsCurrent > 0)
                        )
            );
    }

    private static Attack Tackle() =>
        new()
        {
            Name = "tackle",
            BaseDamage = 40,
            PowerPointsMax = 35,
            DamageType = DamageType.Normal,
            AttackType = AttackType.Physical,
        };

    private static Item Potion() =>
        new()
        {
            Id = 17,
            Name = "potion",
            Category = ItemCategory.Healing,
            HealAmount = 20,
        };

    private static async Task<RecordingEmitter> RunAsync(
        IBattleInput playerInput,
        Bag bag,
        Creature player,
        Creature enemy,
        CarriedStatus? entryStatus = null,
        Party? party = null,
        IBattleRules? rules = null,
        IBattleInput? enemyInput = null,
        bool trainerBattle = false,
        RunRules? runRules = null
    )
    {
        var emitter = new RecordingEmitter();
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            playerInput,
            enemyInput ?? new ScriptedInput("tackle"),
            new BattleOptions
            {
                Rules = rules ?? new ScriptableRules(new SeededRandomSource(1)).Deterministic(),
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
                PlayerEntryStatus = entryStatus,
                PlayerBag = bag,
                TrainerBattle = trainerBattle,
                RunRules = runRules,
                PlayerParty = party,
            }
        );
        await battle.StartFightAsync();
        return emitter;
    }

    private static Item Revive() =>
        new()
        {
            Id = 62,
            Name = "revive",
            Category = ItemCategory.Revive,
            RevivePercent = 50,
        };

    private static Item MaxRevive() =>
        new()
        {
            Id = 63,
            Name = "max-revive",
            Category = ItemCategory.Revive,
            RevivePercent = 100,
        };

    [Fact]
    public async Task UsingPotion_HealsConsumesAndAnnounces()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 1); // slow
        player.AddAttack(Tackle());
        player.Attributes.ReceiveDamage(80); // HP 120
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 200); // fast
        enemy.AddAttack(Tackle());

        var bag = new Bag();
        bag.Add(17, 2);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion())),
            bag,
            player,
            enemy
        );

        var used = em.Of<ItemUsed>().Single();
        Assert.Equal("potion", used.ItemName);
        Assert.Equal("Player", used.TargetName);
        Assert.Equal(20, em.Of<Healed>().First().HealAmount);
        Assert.Equal(1, bag.Count(17)); // one consumed
    }

    [Fact]
    public async Task ItemResolvesBeforeTheEnemyAttacks()
    {
        // The player is slower, and the heal must still land before the enemy's first hit.
        var player = TestCreatures.Make("Player", hp: 200, speed: 1);
        player.AddAttack(Tackle());
        player.Attributes.ReceiveDamage(80);
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 200);
        enemy.AddAttack(Tackle());

        var bag = new Bag();
        bag.Add(17, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion())),
            bag,
            player,
            enemy
        );

        int healIdx = em.Events.ToList().FindIndex(e => e is Healed);
        int firstHitOnPlayer = em
            .Events.ToList()
            .FindIndex(e => e is DamageDealt d && d.TargetName == "Player");
        Assert.True(healIdx >= 0 && firstHitOnPlayer >= 0);
        Assert.True(healIdx < firstHitOnPlayer, "item heal should resolve before the enemy's hit");
    }

    [Fact]
    public async Task TheFoeChoosesItsMoveAfterTheItemLands()
    {
        var enemyInput = new DefenderStatusRecordingInput(new ScriptedInput("tackle"));

        await RunAntidoteTurnAsync(new ScriptableRules().Deterministic(), enemyInput);

        Assert.Equal(StatusCondition.None, enemyInput.Statuses[0]);
    }

    [Fact]
    public async Task UnderRulesWhereTheFoeChoosesFirst_TheItemStillLandsBeforeItsMove()
    {
        var enemyInput = new DefenderStatusRecordingInput(new ScriptedInput("tackle"));

        var em = await RunAntidoteTurnAsync(
            new ScriptableRules().Deterministic().FoeChoosesBeforeTheMenuAction(),
            enemyInput
        );

        Assert.Equal(StatusCondition.Poison, enemyInput.Statuses[0]);
        var events = em.Events.ToList();
        int enemyMove = events.FindIndex(e => e is MoveUsed { AttackerName: "Enemy" });
        Assert.InRange(events.FindIndex(e => e is ItemUsed), 0, enemyMove - 1);
    }

    [Fact]
    public async Task TheTrainerAiCanPoisonAPlayerAnAntidoteJustCured()
    {
        var enemyInput = new AiBattleInput(
            new Gen1TrainerAi(rng: new SeededRandomSource(1), intelligence: 1.0)
        );

        var em = await RunAntidoteTurnAsync(new ScriptableRules().Deterministic(), enemyInput);

        Assert.Equal(
            "poisonpowder",
            em.Of<MoveUsed>().First(m => m.AttackerName == "Enemy").MoveName
        );
    }

    // The 1-power Tackle keeps the AI's damage score near 0, so the Poison Powder score decides its pick.
    private static Task<RecordingEmitter> RunAntidoteTurnAsync(
        IBattleRules rules,
        IBattleInput enemyInput
    )
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 1);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 200);
        var weakTackle = Tackle();
        weakTackle.BaseDamage = 1;
        enemy.AddAttack(weakTackle);
        enemy.AddAttack(
            new Attack
            {
                Id = 77,
                Name = "poisonpowder",
                BaseDamage = 0,
                Accuracy = 100,
                AttackType = AttackType.Physical,
                PowerPointsMax = 35,
                StatusEffect = StatusCondition.Poison,
                EffectChance = 100,
            }
        );
        var bag = new Bag();
        bag.Add(18, 1);
        return RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Antidote())),
            bag,
            player,
            enemy,
            entryStatus: new CarriedStatus(StatusCondition.Poison, 0),
            rules: rules,
            enemyInput: enemyInput
        );
    }

    private static Item Antidote() =>
        new()
        {
            Id = 18,
            Name = "antidote",
            Category = ItemCategory.StatusCure,
            CuredStatus = StatusCondition.Poison,
        };

    private sealed class DefenderStatusRecordingInput(IBattleInput inner) : IBattleInput
    {
        public List<StatusCondition> Statuses { get; } = [];

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context)
        {
            Statuses.Add(context.Defender.Battle.Status);
            return inner.ChooseMoveAsync(context);
        }
    }

    [Fact]
    public async Task ItemCanBeUsedWhileAsleep()
    {
        // Sleep gates moving, not item use — the engine runs ItemAction without the CanAct check.
        var player = TestCreatures.Make("Player", hp: 200, speed: 100);
        player.AddAttack(Tackle());
        player.Attributes.ReceiveDamage(80);
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 50);
        enemy.AddAttack(Tackle());

        var bag = new Bag();
        bag.Add(17, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion())),
            bag,
            player,
            enemy,
            entryStatus: new CarriedStatus(StatusCondition.Sleep, 5)
        );

        Assert.True(em.Of<ItemUsed>().Any());
        Assert.Equal(20, em.Of<Healed>().First().HealAmount);
    }

    [Fact]
    public async Task UsingDireHit_SetsFocusEnergySilentlyAndConsumes()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());

        var direHit = new Item
        {
            Id = 56,
            Name = "dire-hit",
            Category = ItemCategory.BattleStatBoost,
            BoostsCrit = true,
        };
        var bag = new Bag();
        bag.Add(56, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(direHit)),
            bag,
            player,
            enemy
        );

        Assert.True(player.Battle.HasFocusEnergy);
        Assert.Single(em.Of<ItemUsed>());
        Assert.Empty(em.Of<FocusEnergyApplied>());
        Assert.Equal(0, bag.Count(56)); // consumed
    }

    private static Item DireHit() =>
        new()
        {
            Id = 56,
            Name = "dire-hit",
            Category = ItemCategory.BattleStatBoost,
            BoostsCrit = true,
        };

    private static Item GuardSpec() =>
        new()
        {
            Id = 55,
            Name = "guard-spec",
            Category = ItemCategory.BattleStatBoost,
            SetsMist = true,
        };

    private static Item XAttack() =>
        new()
        {
            Id = 57,
            Name = "x-attack",
            Category = ItemCategory.BattleStatBoost,
            StatBoostStat = StageStat.Attack,
            StatBoostStages = 1,
        };

    private sealed class RulesRefusingNoEffectBoosters()
        : DelegatingBattleRules(new SeededRandomSource(1))
    {
        public override bool RepeatFlagItemRefused => true;

        public override bool CappedXItemRefused => true;
    }

    private static (Creature Player, Creature Enemy) Duelists()
    {
        var player = TestCreatures.Make("Player", hp: 999, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        return (player, enemy);
    }

    [Fact]
    public async Task ASecondDireHit_IsSpentWithNoEffect()
    {
        var (player, enemy) = Duelists();
        var bag = new Bag();
        bag.Add(56, 2);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(DireHit()), new ItemTurnChoice(DireHit())),
            bag,
            player,
            enemy
        );

        Assert.Equal(2, em.Of<ItemUsed>().Count());
        Assert.Empty(em.Of<FocusEnergyApplied>());
        Assert.Empty(em.Of<ItemUseFailed>());
        Assert.Empty(em.Of<ButNothingHappened>());
        Assert.Equal(0, bag.Count(56));
    }

    [Fact]
    public async Task ASecondGuardSpec_IsSpentWithNoEffect()
    {
        var (player, enemy) = Duelists();
        var bag = new Bag();
        bag.Add(55, 2);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(GuardSpec()), new ItemTurnChoice(GuardSpec())),
            bag,
            player,
            enemy
        );

        Assert.Equal(2, em.Of<ItemUsed>().Count());
        Assert.Empty(em.Of<MistApplied>());
        Assert.Empty(em.Of<ItemUseFailed>());
        Assert.Equal(0, bag.Count(55));
    }

    [Fact]
    public async Task AnAltProfileGuardSpecMistFadesAfterItsTurns()
    {
        var player = TestCreatures.Make("Player", hp: 999, attack: 999, speed: 200);
        player.AddAttack(
            new Attack
            {
                Id = 150,
                Name = "splash",
                BaseDamage = 0,
                PowerPointsMax = 4,
                Effect = MoveEffect.Splash,
            }
        );
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(55);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(GuardSpec())),
            bag,
            player,
            enemy,
            rules: new ScriptableRules(new SeededRandomSource(1))
                .Deterministic()
                .GuardsLast(TestAltProfile.Instance.BattleRules.GuardDuration)
        );

        Assert.Equal(
            5,
            em.TurnOf(e => e is GuardFaded { Side: BattleSide.Player, Effect: GuardEffect.Mist })
        );
    }

    [Fact]
    public async Task AnXItemAtPlusSix_IsSpent_ThenNothingHappens()
    {
        var (player, enemy) = Duelists();
        var bag = new Bag();
        bag.Add(57, 7);
        var choices = Enumerable.Range(0, 7).Select(_ => (TurnChoice)new ItemTurnChoice(XAttack()));

        var em = await RunAsync(new TurnChoiceInput([.. choices]), bag, player, enemy);

        Assert.Equal(0, bag.Count(57));
        Assert.Equal(7, em.Of<ItemUsed>().Count());
        Assert.Equal(6, em.Of<StatStageChanged>().Count(e => e.CreatureName == "Player"));
        var events = em.Events.ToList();
        int lastUse = events.FindLastIndex(e => e is ItemUsed);
        Assert.IsType<ButNothingHappened>(events[lastUse + 1]);
    }

    [Fact]
    public async Task UnderRulesThatRefuseNoEffectBoosters_TheRepeatIsRefusedAndKept()
    {
        var (player, enemy) = Duelists();
        var bag = new Bag();
        bag.Add(56, 2);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(DireHit()), new ItemTurnChoice(DireHit())),
            bag,
            player,
            enemy,
            rules: new RulesRefusingNoEffectBoosters()
        );

        Assert.Single(em.Of<ItemUsed>());
        Assert.Single(em.Of<ItemUseFailed>());
        Assert.Equal(1, bag.Count(56));
    }

    private static Item XAccuracy() =>
        new()
        {
            Id = 61,
            Name = "x-accuracy",
            Category = ItemCategory.BattleStatBoost,
            StatBoostStat = StageStat.Accuracy,
            StatBoostStages = 1,
        };

    [Fact]
    public async Task UsingXAccuracy_SetsTheBypassFlag_AndASecondUseIsConsumedToo()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(61, 2);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(XAccuracy()), new ItemTurnChoice(XAccuracy())),
            bag,
            player,
            enemy
        );

        Assert.True(player.Battle.UsingXAccuracy);
        Assert.Equal(0, player.Battle.Stages.Accuracy);
        Assert.Equal(2, em.Of<ItemUsed>().Count());
        Assert.Empty(em.Of<ItemUseFailed>());
        Assert.Equal(0, bag.Count(61));
    }

    [Fact]
    public async Task UsingXAccuracy_UnderRulesWithoutTheBypass_RaisesAccuracyThroughTheBattlesRules()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(61, 1);

        await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(XAccuracy())),
            bag,
            player,
            enemy,
            rules: TestAltProfile.Instance.BattleRules
        );

        Assert.False(player.Battle.UsingXAccuracy);
        Assert.Equal(1, player.Battle.Stages.Accuracy);
        Assert.Equal(0, bag.Count(61));
    }

    [Fact]
    public async Task XAccuracyIsLostWhenTheUserSwitchesOutAndBackIn()
    {
        var lead = TestCreatures.Make("Lead", hp: 200, speed: 200);
        lead.AddAttack(Tackle());
        var bench = TestCreatures.Make("Bench", hp: 200, speed: 100);
        bench.AddAttack(Tackle());
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(61, 1);

        var em = await RunAsync(
            new TurnChoiceInput(
                new ItemTurnChoice(XAccuracy()),
                new SwitchTurnChoice(1),
                new SwitchTurnChoice(0)
            ),
            bag,
            lead,
            enemy,
            party: party
        );

        Assert.Single(em.Of<ItemUsed>());
        Assert.Equal(2, em.Of<CreatureSwitchedIn>().Count());
        Assert.False(lead.Battle.UsingXAccuracy);
    }

    private static Item FullRestore() =>
        new()
        {
            Id = 23,
            Name = "full-restore",
            Category = ItemCategory.Healing,
            HealsAllHp = true,
            CuresAllStatus = true,
        };

    [Fact]
    public async Task UsingFullRestore_AtFullHpWithAStatus_CuresAndConsumes()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(23, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(FullRestore())),
            bag,
            player,
            enemy,
            entryStatus: new CarriedStatus(StatusCondition.Paralysis, 0)
        );

        Assert.Equal("full-restore", em.Of<ItemUsed>().First().ItemName);
        Assert.Equal(StatusCondition.Paralysis, em.Of<StatusCleared>().First().WasStatus);
        Assert.False(em.Of<Healed>().Any());
        Assert.Equal(0, bag.Count(23));
    }

    [Fact]
    public async Task UsingFullRestore_AtFullHpWithNoStatus_FailsWithoutConsuming()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(23, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(FullRestore())),
            bag,
            player,
            enemy
        );

        Assert.True(em.Of<ItemUseFailed>().Any());
        Assert.False(em.Of<ItemUsed>().Any());
        Assert.Equal(1, bag.Count(23));
    }

    [Fact]
    public async Task UnusableItem_FailsWithoutConsuming()
    {
        // A Ball has no in-battle effect in this scope — it reports failure and isn't consumed.
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());

        var ball = new Item
        {
            Id = 4,
            Name = "poke-ball",
            Category = ItemCategory.Ball,
        };
        var bag = new Bag();
        bag.Add(4, 1);

        var em = await RunAsync(new TurnChoiceInput(new ItemTurnChoice(ball)), bag, player, enemy);

        Assert.True(em.Of<ItemUseFailed>().Any());
        Assert.False(em.Of<ItemUsed>().Any());
        Assert.Equal(1, bag.Count(4)); // not consumed
    }

    [Fact]
    public async Task UsingPotion_OnTheActiveCreature_EmitsNoPartySnapshot()
    {
        // The active creature's own nameplate already reflects its state without a snapshot — a party IS
        // wired here (unlike UsingPotion_HealsConsumesAndAnnounces), so this specifically pins that the
        // ItemAction.ExecuteAsync guard skips the emit for a same-creature use, not just a party-less one.
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        player.Attributes.ReceiveDamage(80); // HP 120
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());

        var party = new Party(player);
        party.Add(TestCreatures.Make("Bench", hp: 200));

        var bag = new Bag();
        bag.Add(17, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion())),
            bag,
            player,
            enemy,
            party: party
        );

        Assert.True(em.Of<Healed>().Any());
        Assert.False(em.Of<PartyUpdated>().Any());
    }

    [Fact]
    public async Task UsingPotion_OnABenchMember_HealsThatMemberNotTheActiveOne()
    {
        // A non-Revive category (Potion) targeting a party member other than the active creature — the
        // fidelity fix's whole point, driven through a real Battle end to end. (The pure-effect equivalent,
        // ItemEffectTests.Potion_OnBenchMember_HealsThatMemberNotTheActiveOne, confirms the active creature's
        // own HP is untouched without the confound of the enemy's own same-turn attack landing on it here.)
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());

        var party = new Party(player);
        var bench = TestCreatures.Make("Bench", hp: 200);
        bench.Attributes.ReceiveDamage(80); // Bench HP 120
        party.Add(bench);

        var bag = new Bag();
        bag.Add(17, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion(), TargetPartySlot: 1)),
            bag,
            player,
            enemy,
            party: party
        );

        Assert.Equal(140, bench.Attributes.HP); // bench member healed (+20)
        Assert.Equal(0, bag.Count(17));

        var used = em.Of<ItemUsed>().Single();
        Assert.Equal("Bench", used.TargetName); // named the treated member, not the active creature

        // A benched member isn't a nameplate, so its HP bar only ever updates off a party snapshot — without
        // this, the roster panel would keep showing the bench member's pre-heal HP indefinitely.
        Assert.Equal(140, em.Of<PartyUpdated>().Single().Members[1].Hp);
    }

    [Fact]
    public async Task UsingPotion_OnABenchMember_SnapshotsATransformedLeadAsItsOwnSpecies()
    {
        var ditto = TestCreatures.Make("Ditto", hp: 9999, speed: 200);
        ditto.SpeciesId = 132;
        ditto.AddAttack(
            new Attack
            {
                Name = "transform",
                Effect = MoveEffect.Transform,
                BaseDamage = 0,
                PowerPointsMax = 10,
            }
        );
        var transform = ditto.MoveSet[0];
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, attack: 999, defense: 1);
        enemy.SpeciesId = 134;
        enemy.AddAttack(Tackle());

        var bench = TestCreatures.Make("Bench", hp: 200);
        bench.SpeciesId = 25;
        bench.Attributes.ReceiveDamage(80);
        var party = new Party(ditto);
        party.Add(bench);
        var bag = new Bag();
        bag.Add(17);

        var em = await RunAsync(
            new TurnChoiceInput(
                new MoveTurnChoice(transform),
                new ItemTurnChoice(Potion(), TargetPartySlot: 1)
            ),
            bag,
            ditto,
            enemy,
            party: party
        );

        Assert.Equal(134, em.Of<TransformedInto>().Single().IntoSpeciesId);
        Assert.Equal([132, 25], em.Of<PartyUpdated>().Single().Members.Select(m => m.SpeciesId));
    }

    [Fact]
    public async Task UsingPotion_OnABenchTwin_EmitsHealedAndItemUsedCarryingTheTwinsIdNotTheLeads()
    {
        // Creature Identity (ARCHITECTURE.md §2.2). Stage 0 pinned the ambiguity: the engine heals the right member (by
        // reference) but the events named it by display name only, so for a same-named benched twin they were
        // indistinguishable from events about the lead and the client moved the LEAD's HP bar. Stage 2 adds the
        // creature id to the events; the names are still identical, the ids are what tell them apart.
        var ids = new CreatureIdSource();
        var player = ids.Assign(TestCreatures.Make("Twin", hp: 200, speed: 200, attack: 999));
        player.AddAttack(Tackle());
        var enemy = ids.Assign(TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1));
        enemy.AddAttack(Tackle());

        var party = new Party(player);
        var bench = ids.Assign(TestCreatures.Make("Twin", hp: 200));
        bench.Attributes.ReceiveDamage(80);
        party.Add(bench);

        var bag = new Bag();
        bag.Add(17, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion(), TargetPartySlot: 1)),
            bag,
            player,
            enemy,
            party: party
        );

        Assert.Equal(140, bench.Attributes.HP); // the engine healed the twin, not the lead
        var healed = em.Of<Healed>().Single();
        Assert.Equal(player.Name, healed.CreatureName); // the display names still collide...
        Assert.Equal(bench.Id, healed.CreatureId); // ...but the id names the twin that was actually healed
        Assert.NotEqual(player.Id, healed.CreatureId);
        Assert.Equal(bench.Id, em.Of<ItemUsed>().Single().TargetId);
    }

    [Theory]
    [InlineData(false, 100)]
    [InlineData(true, 200)]
    public async Task UsingRevive_RestoresAFaintedBenchMemberAndConsumes(bool max, int expectedHp)
    {
        // The player (lead) uses the item on turn 1 targeting a fainted bench member, then wins the fight.
        var item = max ? MaxRevive() : Revive();
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());

        var party = new Party(player);
        var bench = TestCreatures.Make("Bench", hp: 200);
        bench.Battle.Status = StatusCondition.BadPoison; // fainted while afflicted — Revive should clean it
        bench.Attributes.ReceiveDamage(200); // faint the bench member
        party.Add(bench);

        var bag = new Bag();
        bag.Add(item.Id);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(item, TargetPartySlot: 1)),
            bag,
            player,
            enemy,
            party: party
        );

        // The bench member is back, the active creature/lead is untouched, one item consumed.
        Assert.True(bench.IsAlive());
        Assert.Equal(expectedHp, bench.Attributes.HP);
        Assert.Equal(0, party.LeadIndex);
        Assert.Same(player, party.Lead);
        Assert.Equal(0, bag.Count(item.Id));

        var used = em.Of<ItemUsed>().Single();
        Assert.Equal(item.Name, used.ItemName);
        Assert.Equal("Bench", used.TargetName); // named the revived member, not the active creature
        Assert.Equal("Bench", em.Of<Revived>().Single().CreatureName);

        // The roster snapshot (emitted by ItemAction, not the effect itself, so every party-targeting
        // category gets it uniformly) repaints the bench bar with the restored HP and cleared status.
        var snapshot = em.Of<PartyUpdated>().Single();
        Assert.Equal(expectedHp, snapshot.Members[1].Hp);
        Assert.Equal(StatusCondition.None, snapshot.Members[1].Status);
    }

    [Fact]
    public async Task AParticipantThatFaintedAndWasRevived_EarnsItsShareOfTheXp()
    {
        var fallen = TestCreatures.Make("Fallen", hp: 200, speed: 200, attack: 1);
        fallen.AddAttack(Tackle());
        fallen.Attributes.ReceiveDamage(199);
        var finisher = TestCreatures.Make("Finisher", hp: 200, speed: 200, attack: 999);
        finisher.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1, defense: 10);
        enemy.SpeciesBaseExperience = 200;
        enemy.AddAttack(Tackle());
        var party = new Party(fallen);
        party.Add(finisher);
        var bag = new Bag();
        bag.Add(62);

        var em = await RunAsync(
            new TurnChoiceInput(
                new MoveTurnChoice(fallen.MoveSet[0]),
                new ItemTurnChoice(Revive(), TargetPartySlot: 0)
            ),
            bag,
            fallen,
            enemy,
            party: party
        );

        Assert.Contains(em.Of<CreatureFainted>(), f => f.Name == "Fallen");
        Assert.Equal("Fallen", em.Of<Revived>().Single().CreatureName);
        int share = 200 / 2 * enemy.Level / 7;
        Assert.Equal(
            [("Fallen", share), ("Finisher", share)],
            em.Of<ExperienceGained>().Select(x => (x.CreatureName, x.Amount)).Order()
        );
    }

    [Fact]
    public async Task UsingRevive_OnANonFaintedMember_FailsWithoutConsuming()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());

        var party = new Party(player);
        party.Add(TestCreatures.Make("Bench", hp: 200)); // healthy — no valid revive target

        var bag = new Bag();
        bag.Add(62, 1);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Revive(), TargetPartySlot: 1)),
            bag,
            player,
            enemy,
            party: party
        );

        Assert.True(em.Of<ItemUseFailed>().Any());
        Assert.False(em.Of<Revived>().Any());
        Assert.Equal(1, bag.Count(62)); // not consumed
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APpItemOnAFaintedMember_TakesTheTurn_AndTheMemberIsRevivedWithThePp(
        bool allMoves
    )
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, attack: 1, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());
        var bench = TestCreatures.Make("Bench", hp: 200);
        bench.AddAttack(Tackle());
        bench.MoveSet[0].PowerPointsCurrent = 0;
        bench.Attributes.ReceiveDamage(200);
        var party = new Party(player);
        party.Add(bench);
        var ppItem = new Item
        {
            Id = 38,
            Name = "ether",
            Category = ItemCategory.PpRestore,
            PpRestoreAmount = 10,
            RestoresPpAllMoves = allMoves,
        };
        var bag = new Bag();
        bag.Add(38);
        bag.Add(62);

        var em = await RunAsync(
            new TurnChoiceInput(
                new ItemTurnChoice(ppItem, allMoves ? null : 0, TargetPartySlot: 1),
                new ItemTurnChoice(Revive(), TargetPartySlot: 1)
            ),
            bag,
            player,
            enemy,
            party: party
        );

        Assert.Empty(em.Of<ItemUseFailed>());
        Assert.Equal(["Bench", "Bench"], em.Of<ItemUsed>().Select(u => u.TargetName));
        Assert.Equal((0, 0), (bag.Count(38), bag.Count(62)));
        Assert.Equal(0, em.Of<PartyUpdated>().First().Members[1].Hp);
        Assert.Equal((100, 10), (bench.Attributes.HP, bench.MoveSet[0].PowerPointsCurrent));
        Assert.Single(em.Of<TurnStarted>(), t => t.TurnNumber == 1);
    }

    private sealed class RulesCuringConfusion() : DelegatingBattleRules(new SeededRandomSource(1))
    {
        public override bool CureAllItemCuresConfusion => true;
    }

    [Fact]
    public async Task WhereTheRulesCureConfusion_AFullHealClearsItWithTheStatus()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 150, speed: 1);
        enemy.AddAttack(
            new Attack
            {
                Id = 2,
                Name = "confuse",
                Effect = MoveEffect.Confuse,
                PowerPointsMax = 10,
            }
        );
        enemy.AddAttack(Tackle());
        var fullHeal = new Item
        {
            Id = 27,
            Name = "full-heal",
            Category = ItemCategory.StatusCure,
            CuresAllStatus = true,
        };
        var bag = new Bag();
        bag.Add(27);

        var em = await RunAsync(
            new TurnChoiceInput(
                new MoveTurnChoice(player.MoveSet[0]),
                new ItemTurnChoice(fullHeal)
            ),
            bag,
            player,
            enemy,
            entryStatus: new CarriedStatus(StatusCondition.Poison, 0),
            rules: new RulesCuringConfusion(),
            enemyInput: new ScriptedInput("confuse", "tackle")
        );

        Assert.Equal("Player", em.Of<ConfusionStarted>().Single().TargetName);
        Assert.Equal(StatusCondition.Poison, em.Of<StatusCleared>().Single().WasStatus);
        Assert.Equal("Player", em.Of<ConfusionCleared>().Single().CreatureName);
        Assert.Contains(em.Of<TurnStarted>(), t => t.TurnNumber == 3);
        Assert.Empty(em.Of<ConfusionMessage>());
    }

    private sealed class RulesSpendingNoEffectMedicine()
        : DelegatingBattleRules(new SeededRandomSource(1))
    {
        public override bool NoEffectMedicineRefused => false;
    }

    public static TheoryData<string> MedicineThatWouldDoNothing =>
        ["potion", "antidote", "ether", "elixir"];

    [Theory]
    [MemberData(nameof(MedicineThatWouldDoNothing))]
    public async Task UnderRulesThatSpendIt_MedicineThatDoesNothingTakesTheTurn(string name)
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, attack: 1, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());
        var item = name switch
        {
            "potion" => Potion(),
            "antidote" => Antidote(),
            _ => new Item
            {
                Id = 38,
                Name = name,
                Category = ItemCategory.PpRestore,
                PpRestoreAmount = 10,
                RestoresPpAllMoves = name == "elixir",
            },
        };
        var bag = new Bag();
        bag.Add(item.Id);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(item, TargetMoveSlot: 0)),
            bag,
            player,
            enemy,
            rules: new RulesSpendingNoEffectMedicine()
        );

        Assert.Empty(em.Of<ItemUseFailed>());
        Assert.Single(em.Of<ItemUsed>());
        Assert.Equal(0, bag.Count(item.Id));
        Assert.Single(em.Of<TurnStarted>(), t => t.TurnNumber == 1);
        Assert.Empty(em.Of<Healed>());
        Assert.Empty(em.Of<StatusCleared>());
        Assert.Empty(em.Of<PpRestored>());
    }

    private static Item PpItem(bool allMoves = false) =>
        new()
        {
            Id = 38,
            Name = allMoves ? "elixir" : "ether",
            Category = ItemCategory.PpRestore,
            PpRestoreAmount = 10,
            RestoresPpAllMoves = allMoves,
        };

    // Copies on turn 1, uses the PP item for the given number of turns, then attacks; records battle PP after each item.
    private sealed class CopyThenItemInput(Item item, int uses, int moveSlot) : IBattleInput
    {
        private int _turn;

        public List<int[]> PpAfterItem { get; } = [];

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context) =>
            Task.FromResult(context.Attacker.MoveSet.First(m => m.PowerPointsCurrent > 0));

        public Task<TurnChoice> ChooseTurnActionAsync(TurnContext context)
        {
            var turn = _turn++;
            if (turn > 1 && turn <= uses + 1)
                PpAfterItem.Add([.. context.Attacker.MoveSet.Select(m => m.PowerPointsCurrent)]);
            return Task.FromResult<TurnChoice>(
                turn > 0 && turn <= uses
                    ? new ItemTurnChoice(item, TargetMoveSlot: moveSlot)
                    : new MoveTurnChoice(
                        context.Attacker.MoveSet.First(m => m.PowerPointsCurrent > 0)
                    )
            );
        }
    }

    private static async Task<(
        Creature User,
        RecordingEmitter Events,
        List<int[]> PpAfterItem,
        Bag Bag
    )> UsePpItemOnACopierAsync(
        MoveEffect copies,
        Item item,
        int uses,
        IBattleRules? rules = null,
        bool refillsASecondOwnMove = false
    )
    {
        var user = TestCreatures.Make("Copier", hp: 9999, speed: 200, attack: 999);
        user.AddAttack(
            new Attack
            {
                Id = 1,
                Name = "copy",
                BaseDamage = 0,
                Effect = copies,
                PowerPointsMax = 10,
            }
        );
        if (refillsASecondOwnMove)
        {
            var second = Tackle();
            second.Id = 9;
            second.Name = "second";
            user.AddAttack(second);
            user.MoveSet[1].PowerPointsCurrent = 3;
        }
        var foe = TestCreatures.Make("Foe", hp: 30, speed: 1, attack: 1, defense: 1);
        foreach (var id in new[] { 2, 3 })
        {
            var tackle = Tackle();
            tackle.Id = id;
            foe.AddAttack(tackle);
        }
        var bag = new Bag();
        bag.Add(item.Id, 3);
        var input = new CopyThenItemInput(item, uses, refillsASecondOwnMove ? 1 : 0);

        var em = await RunAsync(input, bag, user, foe, rules: rules);
        return (user, em, input.PpAfterItem, bag);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APpItemWhileTransformed_RefillsTheOwnMoveAndOverwritesTheCopiedPp(
        bool allMoves
    )
    {
        var (ditto, em, after, _) = await UsePpItemOnACopierAsync(
            MoveEffect.Transform,
            PpItem(allMoves),
            uses: 1
        );

        Assert.Equal("copy", em.Of<PpRestored>().Single().MoveName);
        Assert.Equal([10, 0], after.Single());
        var own = Assert.Single(ditto.MoveSet);
        Assert.Equal(("copy", 10), (own.Base.Name, own.PowerPointsCurrent));
    }

    [Fact]
    public async Task AnEtherOnTheSecondOwnMoveWhileTransformed_GivesEachCopiedSlotItsOwnSlotsPp()
    {
        var (user, em, after, _) = await UsePpItemOnACopierAsync(
            MoveEffect.Transform,
            PpItem(),
            uses: 1,
            refillsASecondOwnMove: true
        );

        Assert.Equal("second", em.Of<PpRestored>().Single().MoveName);
        Assert.Equal([9, 13], after.Single());
        Assert.Equal([9, 13], user.MoveSet.Select(m => m.PowerPointsCurrent));
    }

    [Fact]
    public async Task APpItemWhileTransformed_IsRefusedWhenTheOwnMovesAreFull()
    {
        var (_, em, after, bag) = await UsePpItemOnACopierAsync(
            MoveEffect.Transform,
            PpItem(),
            uses: 2
        );

        Assert.Single(em.Of<ItemUsed>());
        Assert.Single(em.Of<ItemUseFailed>());
        Assert.Equal(2, bag.Count(38));
        Assert.Equal([10, 0], after[^1]);
    }

    [Fact]
    public async Task UnderRulesKeepingCopiedPp_APpItemWhileTransformedRefillsOnlyTheOwnMove()
    {
        var (ditto, _, after, _) = await UsePpItemOnACopierAsync(
            MoveEffect.Transform,
            PpItem(),
            uses: 1,
            rules: new CopyingMoveRules { PpItemOverwrites = false }
        );

        Assert.Equal([5, 5], after.Single());
        Assert.Equal(10, Assert.Single(ditto.MoveSet).PowerPointsCurrent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APpItemOnAMimicCopy_StopsAtMimicsOwnMaximumDuringAndAfterTheBattle(
        bool allMoves
    )
    {
        var (user, em, after, _) = await UsePpItemOnACopierAsync(
            MoveEffect.Mimic,
            PpItem(allMoves),
            uses: 1
        );

        Assert.Equal("copy", em.Of<PpRestored>().Single().MoveName);
        Assert.Equal([10], after.Single());
        var own = Assert.Single(user.MoveSet);
        Assert.Equal(("copy", 9), (own.Base.Name, own.PowerPointsCurrent));
    }

    [Theory]
    [InlineData(true, 10)]
    [InlineData(false, 5)]
    public async Task UnderRulesGivingAMimicCopyItsOwnPp_APpItemRefillsMimic(
        bool overwrites,
        int copyPp
    )
    {
        var (user, _, after, _) = await UsePpItemOnACopierAsync(
            MoveEffect.Mimic,
            PpItem(),
            uses: 1,
            rules: new CopyingMoveRules { MimicPp = 5, PpItemOverwrites = overwrites }
        );

        Assert.Equal([copyPp], after.Single());
        Assert.Equal(10, Assert.Single(user.MoveSet).PowerPointsCurrent);
    }

    private sealed class RulesWhereAFailedItemSpendsTheTurn()
        : DelegatingBattleRules(new SeededRandomSource(1))
    {
        public override bool FailedItemUseSpendsTurn => true;
    }

    private static void AssertFailedUseRepromptedTurnOne(RecordingEmitter em)
    {
        var events = em.Events.ToList();
        Assert.Single(em.Of<ItemUseFailed>());
        Assert.Equal(2, em.Of<TurnStarted>().Count(t => t.TurnNumber == 1));
        int failed = events.FindIndex(e => e is ItemUseFailed);
        int reprompt = events.FindIndex(failed, e => e is TurnStarted);
        Assert.Equal(failed + 1, reprompt);
        Assert.DoesNotContain(events.Take(reprompt), e => e is MoveUsed);
        Assert.Equal("Player", events.Skip(reprompt).OfType<MoveUsed>().First().AttackerName);
    }

    [Fact]
    public async Task APotionAtFullHp_SpendsNoTurn_AndThePlayerChoosesAgain()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(17);
        var enemyInput = new DefenderStatusRecordingInput(new ScriptedInput("tackle"));

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion())),
            bag,
            player,
            enemy,
            enemyInput: enemyInput
        );

        AssertFailedUseRepromptedTurnOne(em);
        Assert.Single(enemyInput.Statuses);
        Assert.Equal(1, bag.Count(17));
    }

    [Fact]
    public async Task AReviveOnALiveMember_SpendsNoTurn_AndThePlayerChoosesAgain()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());
        var party = new Party(player);
        party.Add(TestCreatures.Make("Bench", hp: 200));
        var bag = new Bag();
        bag.Add(62);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Revive(), TargetPartySlot: 1)),
            bag,
            player,
            enemy,
            party: party
        );

        AssertFailedUseRepromptedTurnOne(em);
        Assert.Equal(1, bag.Count(62));
    }

    [Fact]
    public async Task AnAntidoteWithNoMatchingStatus_SpendsNoTurn_AndThePlayerChoosesAgain()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(18);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Antidote())),
            bag,
            player,
            enemy
        );

        AssertFailedUseRepromptedTurnOne(em);
        Assert.Equal(1, bag.Count(18));
    }

    [Fact]
    public async Task AnEtherOnAFullPpMove_SpendsNoTurn_AndThePlayerChoosesAgain()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200, attack: 999);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        enemy.AddAttack(Tackle());
        var ether = new Item
        {
            Id = 51,
            Name = "ether",
            Category = ItemCategory.PpRestore,
            PpRestoreAmount = 10,
        };
        var bag = new Bag();
        bag.Add(51);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(ether, TargetMoveSlot: 0)),
            bag,
            player,
            enemy
        );

        AssertFailedUseRepromptedTurnOne(em);
        Assert.Equal(1, bag.Count(51));
    }

    [Fact]
    public async Task UnderRulesWhereAFailedItemSpendsTheTurn_TheFoeAttacksOnTheFailedTurn()
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: 200);
        player.AddAttack(Tackle());
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(17);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(Potion())),
            bag,
            player,
            enemy,
            rules: new RulesWhereAFailedItemSpendsTheTurn()
        );

        var events = em.Events.ToList();
        Assert.Single(em.Of<TurnStarted>(), t => t.TurnNumber == 1);
        int failed = events.FindIndex(e => e is ItemUseFailed);
        int turnTwo = events.FindIndex(e => e is TurnStarted { TurnNumber: 2 });
        var turnOneMoves = events.Skip(failed).Take(turnTwo - failed).OfType<MoveUsed>().ToList();
        Assert.Equal("Enemy", Assert.Single(turnOneMoves).AttackerName);
        Assert.Equal(1, bag.Count(17));
    }

    private static Item MasterBall() =>
        new()
        {
            Id = 1,
            Name = "master-ball",
            Category = ItemCategory.Ball,
            CatchesAlways = true,
        };

    private static Creature ToughFoe()
    {
        var foe = TestCreatures.Make("Enemy", hp: 500, speed: 200, attack: 200);
        foe.AddAttack(Tackle());
        foe.Level = 40;
        foe.SpeciesBaseExperience = 100;
        return foe;
    }

    private static (Creature Player, Bag Bag) BallThrower(int speed = 1)
    {
        var player = TestCreatures.Make("Player", hp: 200, speed: speed, attack: 999);
        player.AddAttack(Tackle());
        var bag = new Bag();
        bag.Add(1);
        return (player, bag);
    }

    private static Creature WeakFoe()
    {
        var foe = TestCreatures.Make("Enemy", hp: 30, speed: 1, defense: 1);
        foe.AddAttack(Tackle());
        return foe;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AMasterBall_EndsTheFightBeforeTheFoeActs_WheneverTheFoeChooses(
        bool foeChoosesFirst
    )
    {
        var (player, bag) = BallThrower();
        var rules = new ScriptableRules(new SeededRandomSource(1)).Deterministic();

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(MasterBall())),
            bag,
            player,
            ToughFoe(),
            rules: foeChoosesFirst ? rules.FoeChoosesBeforeTheMenuAction() : rules
        );

        Assert.Equal("Enemy", Assert.Single(em.Of<ItemUsed>()).TargetName);
        Assert.Equal("Enemy", Assert.Single(em.Of<CreatureCaught>()).Name);
        Assert.Empty(em.Of<MoveUsed>());
        Assert.Empty(em.Of<CreatureFainted>());
        Assert.Equal(200, player.Attributes.HP);
        Assert.Equal("Player", Assert.Single(em.Of<BattleEnded>()).WinnerName);
        Assert.Equal(0, bag.Count(1));
    }

    [Fact]
    public async Task AMasterBall_ThrownWithAParty_EmitsNoPartySnapshot()
    {
        var (player, bag) = BallThrower();

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(MasterBall())),
            bag,
            player,
            ToughFoe(),
            party: new Party(player)
        );

        Assert.Single(em.Of<CreatureCaught>());
        Assert.Empty(em.Of<PartyUpdated>());
    }

    [Fact]
    public async Task ACatch_PaysTheXpADefeatWould_ToFighterAndBench()
    {
        async Task<(List<(string Name, int Amount, bool OnBench)> Paid, int, int)> PaidBy(
            params TurnChoice[] choices
        )
        {
            var (player, bag) = BallThrower();
            var bench = TestCreatures.Make("Bench", hp: 100);
            bench.AddAttack(Tackle());
            var party = new Party(player);
            party.Add(bench);
            var foe = ToughFoe();
            foe.Attributes.Attack = 1;
            foe.Attributes.HP = 1;

            var em = await RunAsync(
                new TurnChoiceInput(choices),
                bag,
                player,
                foe,
                party: party,
                runRules: new RunRules { CatchPaysXp = true, BenchXpShare = 0.5 }
            );
            return (
                em.Of<ExperienceGained>()
                    .Select(e => (e.CreatureName, e.Amount, e.OnBench))
                    .ToList(),
                player.Experience,
                bench.Experience
            );
        }

        var caught = await PaidBy(new ItemTurnChoice(MasterBall()));
        var defeated = await PaidBy();

        Assert.Equal(2, caught.Paid.Count);
        Assert.All(caught.Paid, p => Assert.True(p.Amount > 0));
        Assert.Equal(defeated.Paid, caught.Paid);
        Assert.Equal((defeated.Item2, defeated.Item3), (caught.Item2, caught.Item3));
    }

    [Fact]
    public async Task ACatch_PaysNoXp_UnderTheDefaultRunRules()
    {
        var (player, bag) = BallThrower();

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(MasterBall())),
            bag,
            player,
            ToughFoe()
        );

        Assert.Single(em.Of<CreatureCaught>());
        Assert.Empty(em.Of<ExperienceGained>());
    }

    [Fact]
    public async Task AMasterBall_AtATrainersCreature_IsRefused_AndCostsNeitherBallNorTurn()
    {
        var (player, bag) = BallThrower(speed: 200);

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(MasterBall())),
            bag,
            player,
            WeakFoe(),
            trainerBattle: true
        );

        AssertFailedUseRepromptedTurnOne(em);
        Assert.Equal(ItemUseFailure.BlockedByTrainer, em.Of<ItemUseFailed>().Single().Cause);
        Assert.Empty(em.Of<CreatureCaught>());
        Assert.Equal(1, bag.Count(1));
    }

    private sealed class RulesLettingBallsCatchTrainersCreatures()
        : DelegatingBattleRules(new SeededRandomSource(1))
    {
        public override ItemUseFailure? BallRefusalVsTrainer => null;
    }

    [Fact]
    public async Task UnderRulesThatAllowIt_AMasterBallCatchesATrainersCreature()
    {
        var (player, bag) = BallThrower();

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(MasterBall())),
            bag,
            player,
            ToughFoe(),
            rules: new RulesLettingBallsCatchTrainersCreatures(),
            trainerBattle: true
        );

        Assert.Single(em.Of<CreatureCaught>());
    }

    [Fact]
    public async Task ABallThatDoesNotAlwaysCatch_HasNoEffect_AndIsKept()
    {
        var (player, bag) = BallThrower(speed: 200);
        var pokeBall = MasterBall();
        pokeBall.CatchesAlways = false;

        var em = await RunAsync(
            new TurnChoiceInput(new ItemTurnChoice(pokeBall)),
            bag,
            player,
            WeakFoe()
        );

        AssertFailedUseRepromptedTurnOne(em);
        Assert.Equal(ItemUseFailure.NoEffect, em.Of<ItemUseFailed>().Single().Cause);
        Assert.Equal(1, bag.Count(1));
    }
}
