using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>Bide stores, then unleashes double; what it stores is <see cref="IBattleRules.BideAccumulation"/> (GENERATION_SEAMS.md §2).</summary>
[Collection(MovesCollection.Name)]
public class BideContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task BideStoresWithoutAttackingOnTheFirstTurn()
    {
        var result = await new MoveScenario()
            .Defender(TestCreatures.Make("D", hp: 500))
            .Use(Move("bide"));

        Assert.Equal("bide", result.First<MoveUsed>()?.MoveName);
        Assert.False(result.Has<BideStoring>());
        Assert.False(result.Has<DamageDealt>(), "Bide deals no damage while storing");
        Assert.InRange(result.Attacker.Battle.BideTurnsRemaining, 2, 3); // 3-4, less this turn
    }

    // pokered: the first turn sets the counter to 2-3 and the second is the first to count it down.
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 4)]
    public async Task TheRealRollReleasesOnTheThirdOrFourthTurn(bool highRoll, int releaseTurn)
    {
        IRandomSource roll = highRoll ? new HighestRollSource() : new LowestRollSource();

        var (log, unleashed) = await BideAgainstAsync(
            Foe("tackle"),
            new ScriptableRules(roll).Deterministic(),
            ["tackle"]
        );

        int turn = log
            .Events.TakeWhile(e => e is not DamageDealt { TargetName: "Enemy" })
            .Count(e => e is TurnStarted);
        Assert.Equal(releaseTurn, turn);
        Assert.Equal(2 * HitsOn(log, "Player").Sum(), unleashed);
    }

    private static List<string> BideLines(RecordingEmitter log) =>
        log
            .Events.Where(e =>
                e
                    is MoveUsed { AttackerName: "Player" }
                        or BideStoring
                        or BideUnleashed
                        or MoveMissed { AttackerName: "Player" }
            )
            .Select(e => e.GetType().Name)
            .ToList();

    [Fact]
    public async Task Gen1PrintsUsedThenNothingThenUnleashed()
    {
        var (log, _) = await BideAgainstAsync(Foe("tackle"), new FixedBideRules(4), ["tackle"]);

        Assert.Equal([nameof(MoveUsed), nameof(BideUnleashed)], BideLines(log));
    }

    [Fact]
    public async Task TheSeamPicksTheStoreAndReleaseLines()
    {
        var (log, _) = await BideAgainstAsync(Foe("tackle"), new AltBideLineRules(), ["tackle"]);

        Assert.Equal([nameof(MoveUsed), nameof(BideStoring), nameof(BideStoring)], BideLines(log));
    }

    [Fact]
    public async Task AReleaseWithNothingStoredPrintsUnleashedThenMisses()
    {
        var (log, _) = await BideAgainstAsync(
            Foe("splash"),
            new FixedBideRules(3),
            ["splash"],
            ["bide", "bide", "bide", "strength"]
        );

        Assert.Equal(
            [nameof(MoveUsed), nameof(BideUnleashed), nameof(MoveMissed), nameof(MoveUsed)],
            BideLines(log)
        );
        Assert.Equal(MissLine.AttackMissed, log.Of<MoveMissed>().Single().Line);
    }

    [Fact]
    public async Task UnderTheRulesAnEmptyReleaseDoesNotFail()
    {
        var (log, _) = await BideAgainstAsync(
            Foe("splash"),
            new FixedBideRules(3, releaseChecks: Alt.BideReleaseChecks),
            ["splash"],
            ["bide", "bide", "bide", "strength"]
        );

        Assert.Equal([nameof(MoveUsed), nameof(BideUnleashed), nameof(MoveUsed)], BideLines(log));
    }

    // pokered .UnleashEnergy jumps past the damage calc and MoveHitTest (core.asm:3524-3528).
    [Fact]
    public async Task Gen1TheReleaseIgnoresTypesAndHitsAGhost()
    {
        var foe = Foe("tackle");
        foe.Type1 = DamageType.Ghost;

        var (log, unleashed) = await BideAgainstAsync(foe, new FixedBideRules(), ["tackle"]);

        Assert.Empty(log.Of<MoveHadNoEffect>());
        Assert.Equal(2 * HitsOn(log, "Player").Sum(), unleashed);
        Assert.False(foe.IsAlive());
    }

    [Fact]
    public async Task Gen1TheReleaseSkipsTheHitTest()
    {
        var (log, unleashed) = await BideAgainstAsync(
            Foe("tackle"),
            new FixedBideRules(missAccuracy: 100),
            ["tackle"]
        );

        Assert.DoesNotContain(log.Of<MoveMissed>(), m => m.AttackerName == "Player");
        Assert.True(unleashed > 0);
    }

    [Fact]
    public async Task UnderTheRulesTheReleaseMeetsATypeImmunity()
    {
        var foe = Foe("tackle");
        foe.Type1 = DamageType.Ghost;

        var (log, _) = await BideAgainstAsync(
            foe,
            new FixedBideRules(releaseChecks: Alt.BideReleaseChecks),
            ["tackle"],
            ["bide", "bide", "ember"]
        );

        Assert.Contains(log.Of<MoveHadNoEffect>(), e => e.MoveName == "bide");
        Assert.Single(HitsOn(log, "Enemy"));
    }

    [Fact]
    public async Task UnderTheRulesTheReleaseRunsTheHitTest()
    {
        var (log, _) = await BideAgainstAsync(
            Foe("tackle"),
            new FixedBideRules(missAccuracy: 100, releaseChecks: Alt.BideReleaseChecks),
            ["tackle"],
            ["bide", "bide", "tackle"]
        );

        Assert.Equal(
            [nameof(MoveUsed), nameof(BideUnleashed), nameof(MoveMissed), nameof(MoveUsed)],
            BideLines(log)
        );
        Assert.Single(HitsOn(log, "Enemy"));
    }

    // The slower foe's turn-2 Counter would answer its own turn-1 Tackle if the failed release left that damage.
    [Theory]
    [InlineData(DamageType.Normal, true)]
    [InlineData(DamageType.Ghost, false)]
    public async Task UnderTheRulesAReleaseThatFailsLeavesCounterNothingToAnswer(
        DamageType foeType,
        bool releaseMisses
    )
    {
        var foe = Foe("tackle", "counter");
        foe.Type1 = foeType;

        var (log, _) = await BideAgainstAsync(
            foe,
            new FailedReleaseRules(releaseMisses),
            ["tackle", "counter"],
            ["bide", "bide", "ember"]
        );

        Assert.Equal(releaseMisses ? 0 : 1, log.Of<MoveHadNoEffect>().Count());
        Assert.Equal(releaseMisses ? 1 : 0, log.Of<MoveMissed>().Count(m => m.MoveName == "bide"));
        Assert.Contains(log.Of<MoveUsed>(), m => m.MoveName == "counter");
        Assert.Single(HitsOn(log, "Player"));
    }

    // Only the first 100%-accurate roll, the release's, can miss; Tackle is below 100 and Counter rolls after it.
    private sealed class FailedReleaseRules(bool releaseMisses) : NoVarianceNoCritHitRules
    {
        private bool _released;

        public override BideReleaseChecks BideReleaseChecks => Alt.BideReleaseChecks;

        public override int RollBideTurns() => 2;

        public override int GetHitThreshold(int acc, int accStage, int evaStage)
        {
            if (!releaseMisses || _released || acc != 100)
                return 256;
            _released = true;
            return 0;
        }
    }

    private static readonly IBattleRules Alt = TestAltProfile.Instance.BuildBattleRules(
        new SeededRandomSource(0)
    );

    [Fact]
    public async Task BideUnleashesDoubleTheDamageAbsorbed()
    {
        // 2-turn Bide: store turn 1 (absorbing the enemy's hit), unleash turn 2. The player outspeeds,
        // so on the release turn it unleashes before the enemy acts — felling the 1-HP enemy. The
        // released damage must equal 2× the total the player absorbed while storing.
        var player = new Creature("Player") { Level = 50, Type1 = DamageType.Normal };
        player.CalculateStats();
        player.Attributes.HP = player.Attributes.MaxHP = 2000;
        player.Attributes.Speed = 200;
        player.AddAttack(Move("bide"));

        var enemy = new Creature("Enemy") { Level = 50, Type1 = DamageType.Normal };
        enemy.CalculateStats();
        enemy.Attributes.HP = enemy.Attributes.MaxHP = 1; // any non-zero unleash fells it
        enemy.Attributes.Attack = 60;
        enemy.Attributes.Speed = 1;
        enemy.AddAttack(Move("tackle"));

        var emitter = new RecordingEmitter();
        var input = new CountingInput(0);
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            input,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = new FixedBideRules(),
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        Assert.Single(emitter.Of<BideUnleashed>());
        Assert.Equal(2, input.CallCount); // asked every turn — the menu shows under Bide; FIGHT continues it
        Assert.False(enemy.IsAlive());

        int absorbed = emitter
            .Of<DamageDealt>()
            .Where(d => d.TargetName == "Player")
            .Sum(d => d.Damage);
        var unleashed = emitter.Of<DamageDealt>().First(d => d.TargetName == "Enemy");
        Assert.True(absorbed > 0, "the player absorbed a hit while storing");
        Assert.Equal(absorbed * 2, unleashed.Damage);
    }

    [Fact]
    public async Task BideAbsorbsNonStandardDamageToo()
    {
        // Bide stores damage from any category, not just normal attacks. The enemy uses Sonic Boom
        // (fixed 20) while the player stores; the release must be exactly 2 × 20 = 40.
        var player = new Creature("Player") { Level = 50, Type1 = DamageType.Normal };
        player.CalculateStats();
        player.Attributes.HP = player.Attributes.MaxHP = 2000;
        player.Attributes.Speed = 200;
        player.AddAttack(Move("bide"));

        var enemy = new Creature("Enemy") { Level = 50, Type1 = DamageType.Normal };
        enemy.CalculateStats();
        enemy.Attributes.HP = enemy.Attributes.MaxHP = 1;
        enemy.Attributes.Speed = 1;
        enemy.AddAttack(Move("sonic-boom")); // fixed 20 damage (DamageCategory.Fixed)

        var emitter = new RecordingEmitter();
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            new CountingInput(0),
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = new FixedBideRules(),
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        var unleashed = emitter.Of<DamageDealt>().First(d => d.TargetName == "Enemy");
        Assert.Equal(40, unleashed.Damage); // 2 × the fixed 20 absorbed while storing
    }

    [Fact]
    public async Task AFoeMoveThatSkipsTheDamageCalc_CountsThePreviousHitAgain()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "splash"),
            new FixedBideRules(3),
            ["tackle", "splash"]
        );

        Assert.Equal(4 * HitsOn(emitter, "Player").Single(), unleashed);
    }

    [Fact]
    public async Task AFoeThatCantMove_CountsThePreviousHitAgain()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("hyper-beam"),
            new FixedBideRules(3),
            ["hyper-beam"]
        );

        Assert.Contains(emitter.Events, e => e is Recharging { CreatureName: "Enemy" });
        Assert.Equal(4 * HitsOn(emitter, "Player").Single(), unleashed);
    }

    [Fact]
    public async Task AMultiHitMove_CountsOneHitPerTurn()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("double-kick"),
            new FixedBideRules(3),
            ["double-kick"]
        );

        var hits = HitsOn(emitter, "Player");
        Assert.Equal(4, hits.Count);
        Assert.Equal(4 * hits[0], unleashed);
    }

    [Fact]
    public async Task AHitOnTheBideUsersSubstitute_IsStored()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle"),
            new FixedBideRules(3),
            ["tackle"],
            ["substitute", "bide"]
        );

        var struck = emitter.Of<SubstituteAbsorbedHit>().ToList();
        int hit = struck[0].SubstituteHpAfter - struck[1].SubstituteHpAfter;
        Assert.Empty(HitsOn(emitter, "Player"));
        Assert.Equal(4 * hit, unleashed);
    }

    [Fact]
    public async Task AFoesConfusionSelfHit_IsStored()
    {
        var enemy = Foe("tackle");
        var rules = new FixedBideRules(3, selfHitPercent: 100, confusionTurns: 5);

        var (emitter, unleashed) = await BideAgainstAsync(
            enemy,
            rules,
            ["tackle"],
            ["confuse-ray", "bide"],
            player =>
                enemy.Attributes.HP = enemy.Attributes.MaxHP =
                    4 * DamageCalculator.CalculateConfusionDamage(enemy, player, rules)
        );

        Assert.Equal(4 * emitter.Of<ConfusionDamage>().First().Damage, unleashed);
    }

    [Fact]
    public async Task AFoeMoveThatZeroesTheLastDamage_StoresNothingThatTurn()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "growl"),
            new FixedBideRules(3),
            ["tackle", "growl"]
        );

        Assert.Equal(2 * HitsOn(emitter, "Player").Single(), unleashed);
    }

    [Fact]
    public async Task AFoesMissedStatusMove_StoresNothingThatTurn()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "poison-powder"),
            new FixedBideRules(3, missAccuracy: Move("poison-powder").Accuracy),
            ["tackle", "poison-powder"]
        );

        Assert.DoesNotContain(emitter.Events, e => e is StatusApplied { TargetName: "Player" });
        Assert.Equal(2 * HitsOn(emitter, "Player")[0], unleashed);
    }

    [Fact]
    public async Task AFoesLandedStatusMove_CountsThePreviousHitAgain()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "poison-powder"),
            new FixedBideRules(3),
            ["tackle", "poison-powder"]
        );

        Assert.Contains(emitter.Events, e => e is StatusApplied { TargetName: "Player" });
        Assert.Equal(4 * HitsOn(emitter, "Player")[0], unleashed);
    }

    [Fact]
    public async Task AFoesStatDropBlockedByMist_StoresNothingThatTurn()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "growl"),
            new FixedBideRules(3),
            ["tackle", "tackle", "growl"],
            ["mist", "bide"]
        );

        Assert.Contains(emitter.Events, e => e is MoveFailed);
        Assert.Equal(2 * HitsOn(emitter, "Player")[0], unleashed);
    }

    [Fact]
    public async Task UnderRulesWhereAMissLeavesTheLastDamage_AFoesMissedStatusMoveCountsThePreviousHitAgain()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "poison-powder"),
            new FixedBideRules(3, missAccuracy: Move("poison-powder").Accuracy, missZeroes: false),
            ["tackle", "poison-powder"]
        );

        Assert.DoesNotContain(emitter.Events, e => e is StatusApplied { TargetName: "Player" });
        Assert.Equal(4 * HitsOn(emitter, "Player")[0], unleashed);
    }

    [Fact]
    public async Task AFoesSelfTargetingMoveNeverRollsAccuracy_SoItCountsThePreviousHitAgain()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "focus-energy"),
            new FixedBideRules(3, missAccuracy: Move("focus-energy").Accuracy),
            ["tackle", "focus-energy"],
            ["bide", "bide", "bide", "swift"]
        );

        Assert.Contains(emitter.Events, e => e is FocusEnergyApplied { CreatureName: "Enemy" });
        Assert.Equal(4 * HitsOn(emitter, "Player")[0], unleashed);
    }

    [Fact]
    public async Task AFoesFailedCounter_CountsThePreviousHitAgain()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "counter"),
            new FixedBideRules(3),
            ["tackle", "counter"]
        );

        Assert.Equal(4 * HitsOn(emitter, "Player").Single(), unleashed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task AFoesDrainMove_StoresOnlyTheHealUnlessTheSeamSaysNot(bool? healIsLastDamage)
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("absorb"),
            new FixedBideRules(3, healIsLastDamage: healIsLastDamage),
            ["absorb"]
        );

        int hit = HitsOn(emitter, "Player")[0];
        Assert.True(hit >= 2, "half the hit differs from the hit");
        Assert.Equal(4 * (healIsLastDamage ?? true ? Math.Max(1, hit / 2) : hit), unleashed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task ASelfHitThatFaintsTheUser_StoresOnlyTheHpItHadUnlessTheSeamSaysNot(
        bool? capsOverkill
    )
    {
        // Turn 1 confuses the lead, turn 2 the foe starts Bide and the lead's self-hit fells it, turn 3 Bide releases.
        var lead = TestCreatures.Make("Lead", hp: 3, speed: 1);
        lead.AddAttack(Move("splash"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, speed: 1);
        bench.AddAttack(Move("strength"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 200);
        enemy.AddAttack(Move("confuse-ray"));
        enemy.AddAttack(Move("bide"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("splash", "splash", "strength"),
            new ScriptedInput("confuse-ray", "bide"),
            new SecondSelfHitRules(capsOverkill),
            playerParty: party
        );

        int selfHit = log.Of<ConfusionDamage>().Single().Damage;
        Assert.True(selfHit > 3, "the self-hit overkills");
        Assert.Equal(2 * (capsOverkill ?? true ? 3 : selfHit), HitsOn(log, "Bench").Single());
    }

    [Fact]
    public async Task AFoesCrash_IsStored()
    {
        var enemy = Foe("jump-kick");
        enemy.Attributes.HP = enemy.Attributes.MaxHP = 3;

        var (emitter, unleashed) = await BideAgainstAsync(
            enemy,
            new FixedBideRules(3),
            ["jump-kick"],
            setUp: player => player.Type1 = DamageType.Ghost
        );

        Assert.Equal(4 * emitter.Of<CrashDamage>().First().Damage, unleashed);
    }

    [Fact]
    public async Task AFoesMetronomeCalledHit_IsStored()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("metronome"),
            new FixedBideRules(3),
            ["metronome"],
            movePool: [Move("tackle")]
        );

        Assert.Equal(4 * HitsOn(emitter, "Player")[0], unleashed);
    }

    [Theory]
    [InlineData("conversion", true)]
    [InlineData("haze", true)]
    [InlineData("whirlwind", true)]
    [InlineData("roar", true)]
    [InlineData("teleport", true)]
    [InlineData("mist", true)]
    [InlineData("focus-energy", true)]
    [InlineData("confuse-ray", true)]
    [InlineData("supersonic", true)]
    [InlineData("recover", true)]
    [InlineData("soft-boiled", true)]
    [InlineData("rest", true)]
    [InlineData("transform", true)]
    [InlineData("light-screen", true)]
    [InlineData("reflect", true)]
    [InlineData("toxic", true)]
    [InlineData("poison-powder", true)]
    [InlineData("poison-gas", true)]
    [InlineData("thunder-wave", true)]
    [InlineData("stun-spore", true)]
    [InlineData("glare", true)]
    [InlineData("substitute", true)]
    [InlineData("mimic", true)]
    [InlineData("leech-seed", true)]
    [InlineData("splash", true)]
    [InlineData("counter", true)]
    [InlineData("sleep-powder", false)]
    [InlineData("growl", false)]
    [InlineData("swords-dance", false)]
    [InlineData("disable", false)]
    [InlineData("metronome", false)]
    [InlineData("bide", false)]
    [InlineData("tackle", false)]
    [InlineData("seismic-toss", false)]
    [InlineData("poison-sting", false)]
    [InlineData("body-slam", false)]
    public void Gen1SkipsTheDamageCalcForResidualEffects1AndCounter(string move, bool skips) =>
        Assert.Equal(skips, Gen1BattleRules.Instance.SkipsDamageCalculation(Move(move)));

    [Fact]
    public async Task UnderRulesThatStoreEachHit_AFoeMoveThatSkipsTheDamageCalcAddsNothing()
    {
        var (emitter, unleashed) = await BideAgainstAsync(
            Foe("tackle", "splash"),
            new FixedBideRules(3, accumulation: BideAccumulation.EachHitTaken),
            ["tackle", "splash"]
        );

        Assert.Equal(2 * HitsOn(emitter, "Player").Single(), unleashed);
    }

    // Mirror Move copies the foe's own Bide, which rolls 2 turns and so misses on turn 2 with nothing stored.
    [Theory]
    [InlineData("metronome", "tackle", new[] { 4 })]
    [InlineData("mirror-move", "bide", new[] { 2, 4 })]
    public async Task ACalledBideRunsItsFullLengthAndReleases(
        string caller,
        string foeFirstMove,
        int[] bideRolls
    )
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 1);
        player.AddAttack(Move(caller));
        var enemy = TestCreatures.Make("Enemy", hp: 1, speed: 200);
        foreach (var move in new[] { "bide", "tackle" })
            enemy.AddAttack(Move(move));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput(caller),
            new ScriptedInput(foeFirstMove, "tackle"),
            new ScriptedBideRollRules(bideRolls),
            movePool: [Move("bide")]
        );

        Assert.Equal(
            [caller, "bide"],
            log.Of<MoveUsed>().Where(m => m.AttackerName == "Player").Select(m => m.MoveName)
        );
        Assert.Equal(4, TurnOfRelease(log));
        int stored = log
            .Events.SkipWhile(e => e is not MoveUsed { AttackerName: "Player", MoveName: "bide" })
            .OfType<DamageDealt>()
            .Where(d => d.TargetName == "Player")
            .Sum(d => d.Damage);
        Assert.True(stored > 0);
        Assert.Equal(2 * stored, HitsOn(log, "Enemy").Single());
        Assert.Equal(Move(caller).PowerPointsMax - 1, player.MoveSet.Single().PowerPointsCurrent);
    }

    // Turn 1's Sleep Powder costs turns 2 and 3; turn 4 stores turn 3's hit and turn 5 turn 4's.
    [Fact]
    public async Task SleepPausesBideAndItResumesOnWaking()
    {
        var (log, unleashed) = await BideAgainstAsync(
            Foe("sleep-powder", "tackle"),
            new ScriptableRules().Deterministic().BideTurns(3).SleepTurns(2),
            ["sleep-powder", "tackle"]
        );

        Assert.Equal(5, TurnOfRelease(log));
        Assert.Single(log.Of<MoveUsed>(), m => m.AttackerName == "Player");
        var hits = HitsOn(log, "Player");
        Assert.Equal(3, hits.Count);
        Assert.Equal(2 * (hits[1] + hits[2]), unleashed);
    }

    private static int TurnOfRelease(RecordingEmitter log) =>
        log
            .Events.TakeWhile(e => e is not BideUnleashed { CreatureName: "Player" })
            .Count(e => e is TurnStarted);

    // A faster player plays playerMoves (Bide last) at a foe playing foeMoves; returns the unleash.
    private async Task<(RecordingEmitter Emitter, int Unleashed)> BideAgainstAsync(
        Creature enemy,
        IBattleRules rules,
        string[] foeMoves,
        string[]? playerMoves = null,
        Action<Creature>? setUp = null,
        IReadOnlyList<Attack>? movePool = null
    )
    {
        playerMoves ??= ["bide"];
        var player = new Creature("Player") { Level = 50, Type1 = DamageType.Normal };
        player.CalculateStats();
        player.Attributes.HP = player.Attributes.MaxHP = 2000;
        player.Attributes.Defense = 50; // a 0 DV leaves 5, and three hits then break the Substitute
        player.Attributes.Speed = 200;
        foreach (var move in playerMoves.Distinct())
            player.AddAttack(Move(move));
        setUp?.Invoke(player);

        var emitter = new RecordingEmitter();
        await new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            new ScriptedInput(playerMoves),
            new ScriptedInput(foeMoves),
            new BattleOptions
            {
                Rules = rules,
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
                MovePool = movePool,
            }
        ).StartFightAsync();

        return (emitter, emitter.Of<DamageDealt>().First(d => d.TargetName == "Enemy").Damage);
    }

    private Creature Foe(params string[] moves)
    {
        var enemy = new Creature("Enemy") { Level = 50, Type1 = DamageType.Normal };
        enemy.CalculateStats();
        enemy.Attributes.HP = enemy.Attributes.MaxHP = 1;
        enemy.Attributes.Attack = 60;
        enemy.Attributes.Speed = 1;
        foreach (var move in moves)
            enemy.AddAttack(Move(move));
        return enemy;
    }

    private static List<int> HitsOn(RecordingEmitter emitter, string target) =>
        emitter.Of<DamageDealt>().Where(d => d.TargetName == target).Select(d => d.Damage).ToList();

    /// <summary>Always-hit (except moves of <c>missAccuracy</c>), no-crit, no-variance, and a fixed Bide length.</summary>
    private sealed class FixedBideRules(
        int bideTurns = 2,
        int? selfHitPercent = null,
        BideAccumulation? accumulation = null,
        int? confusionTurns = null,
        int? missAccuracy = null,
        bool? missZeroes = null,
        bool? healIsLastDamage = null,
        BideReleaseChecks? releaseChecks = null
    ) : DelegatingBattleRules
    {
        public override BideReleaseChecks BideReleaseChecks =>
            releaseChecks ?? base.BideReleaseChecks;

        public override bool MissZeroesLastDamage => missZeroes ?? base.MissZeroesLastDamage;

        public override bool DrainHealIsLastDamage =>
            healIsLastDamage ?? base.DrainHealIsLastDamage;

        public override int RollBideTurns() => bideTurns;

        public override int RollConfusionTurns() => confusionTurns ?? base.RollConfusionTurns();

        public override int ConfusionSelfHitPercent =>
            selfHitPercent ?? base.ConfusionSelfHitPercent;

        public override BideAccumulation BideAccumulation => accumulation ?? base.BideAccumulation;

        public override int GetHitThreshold(int acc, int accStage, int evaStage) =>
            acc == missAccuracy ? 0 : 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollDamageVariance() => DamageVarianceDivisor;
    }

    private sealed class ScriptedBideRollRules(params int[] rolls) : NoVarianceNoCritHitRules
    {
        private int _next;

        public override int RollBideTurns() => rolls[_next++];
    }

    private sealed class AltBideLineRules : NoVarianceNoCritHitRules
    {
        public override int RollBideTurns() => 4;

        public override BideLine BideAnnouncement(BideTurn turn) =>
            TestAltProfile
                .Instance.BuildBattleRules(new SeededRandomSource(0))
                .BideAnnouncement(turn);
    }

    /// <summary>Always-hit, no-crit, no-variance; a 2-turn Bide, and only the second confusion check self-hits.</summary>
    private sealed class SecondSelfHitRules(bool? capsOverkill) : DelegatingBattleRules
    {
        private int _confusionChecks;

        public override bool DrainAndRecoilUseHpLost =>
            capsOverkill ?? base.DrainAndRecoilUseHpLost;

        public override int ConfusionSelfHitPercent => ++_confusionChecks == 2 ? 100 : 0;

        public override int RollConfusionTurns() => 5;

        public override int RollBideTurns() => 2;

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollDamageVariance() => DamageVarianceDivisor;
    }

    private sealed class CountingInput(int index) : IBattleInput
    {
        public int CallCount { get; private set; }

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context)
        {
            CallCount++;
            return Task.FromResult(context.Attacker.MoveSet[index]);
        }
    }
}
