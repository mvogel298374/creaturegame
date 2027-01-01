using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Rage (Gen 1): a 20-power Normal attack that, once used, <b>locks the user in</b> (it must keep
/// using Rage every turn) and raises the user's <b>Attack by one stage each time it is hit</b> by a
/// damaging move. The first test drives the on-hit raise through the real <c>AttackAction</c> damage
/// path; the second drives a <b>full <see cref="Battle"/></b> to prove the lock-in (input is consulted
/// once) and that the Attack climbs as the foe lands hits.
/// </summary>
[Collection(MovesCollection.Name)]
public class RageContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task RagingCreatureGainsAnAttackStageWhenHit()
    {
        // The raging creature is the one being hit: a foe's ordinary attack lands on it and its
        // Attack rises by one stage (Gen 1 RageAttackStagesPerHit = 1).
        var rager = TestCreatures.Make("Rager", hp: 500);
        rager.Battle.IsRaging = true;

        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("Foe"))
            .Defender(rager)
            .Use(Move("pound"));

        Assert.True(result.Has<DamageDealt>(), "the foe's attack lands");
        Assert.Equal(1, rager.Battle.Stages.Attack);

        var change = result.First<StatStageChanged>();
        Assert.NotNull(change);
        Assert.Equal("Rager", change!.CreatureName); // the rager that was hit, not the attacker
        Assert.Equal("Attack", change.Stat);
        Assert.Equal(1, change.Delta);
    }

    [Fact]
    public async Task RageDoesNotRaiseAttackWhenTheAttackerMisses()
    {
        var rager = TestCreatures.Make("Rager", hp: 500);
        rager.Battle.IsRaging = true;

        var result = await new MoveScenario()
            .Rules(NeverHitRules.Instance)
            .Attacker(TestCreatures.Make("Foe"))
            .Defender(rager)
            .Use(Move("pound"));

        Assert.True(result.Has<MoveMissed>());
        Assert.Equal(0, rager.Battle.Stages.Attack); // no hit ⇒ no Rage build-up
    }

    [Fact]
    public async Task RageLocksTheUserInAndClimbsAttackAcrossAFullBattle()
    {
        // Player leads with Rage and outspeeds the enemy. Once used, the player is locked into Rage:
        // Battle force-selects it from RageMove every later turn, so player input is consulted exactly
        // once (on the first turn). The enemy's repeated hits drive the player's Attack up, ramping
        // Rage's damage until the enemy faints.
        var player = new Creature("Player") { Level = 50, Type1 = DamageType.Normal };
        player.CalculateStats();
        player.Attributes.HP = 2000; // tanky enough to survive the whole ramp
        player.Attributes.MaxHP = 2000;
        player.Attributes.Attack = 60; // low, so 20-power Rage needs several (ramping) turns
        player.Attributes.Speed = 200; // outspeed the enemy every turn
        player.AddAttack(Move("rage"));

        var enemy = new Creature("Enemy") { Level = 50, Type1 = DamageType.Normal };
        enemy.CalculateStats();
        enemy.Attributes.HP = 150;
        enemy.Attributes.MaxHP = 150;
        enemy.Attributes.Defense = 50; // bulky enough to survive several ramping Rage hits
        enemy.Attributes.Attack = 30; // chips the player without felling it
        enemy.Attributes.Speed = 1;
        enemy.AddAttack(Move("pound"));

        var emitter = new RecordingEmitter();
        var input = new CountingInput(0);
        // Deterministic damage (always hit, no crit, no variance) so the turn count — and therefore
        // the number of hits the enemy lands before fainting — is stable across runs.
        var battle = new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            input,
            AutoSelectInput.Instance,
            new BattleOptions
            {
                Rules = NoVarianceNoCritHitRules.Instance,
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        );
        await battle.StartFightAsync();

        Assert.False(enemy.IsAlive()); // Rage ramped up and won
        Assert.True(player.Battle.IsRaging); // still locked in at battle's end
        Assert.Equal(1, input.CallCount); // asked only on the first turn — lock-in drives the rest

        // The quirk, not just the outcome: Attack rises exactly once per hit *received*, not once per
        // turn. The enemy doesn't hit on the turn it faints (player outspeeds), so the felling turn
        // contributes neither a hit nor a raise — the two counts stay equal. A bug that raised Attack
        // on the rager's own turn (regardless of being hit) would make raises exceed hits.
        int playerHits = emitter.Of<DamageDealt>().Count(d => d.TargetName == "Player");
        int attackRaises = emitter
            .Of<StatStageChanged>()
            .Count(s => s.CreatureName == "Player" && s.Stat == "Attack");
        Assert.True(playerHits >= 2, "the enemy landed multiple hits before fainting");
        Assert.Equal(playerHits, attackRaises);
    }

    [Theory]
    [InlineData(null, 6)]
    [InlineData(3, 3)]
    public async Task RageAtTheStageLimitBuildsSilently(int? limit, int rises)
    {
        // pokered core.asm:4929-4930 returns before any text once Attack is +6.
        var log = await RageAgainstPound(playerAttack: 30, new RageLimitRules(limit));

        Assert.True(HitsOnPlayer(log) >= 7, "the foe lands more hits than the six stages");
        Assert.Equal(rises, AttackRises(log));
        Assert.Empty(log.Of<ButNothingHappened>());
    }

    private sealed class RageLimitRules(int? limit) : NoVarianceNoCritHitRules
    {
        public override int MaxStatStage => limit ?? base.MaxStatStage;
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    public async Task RageOnAnAttackAlreadyAt999SaysNothingHappenedUnlessTheSeamSaysNot(
        bool? failsAtClamp
    )
    {
        // 500 rises to 750, then to 1000 capped at 999; every hit after that fails the 999 check.
        var log = await RageAgainstPound(playerAttack: 500, new RageClampRules(failsAtClamp));

        int hits = HitsOnPlayer(log);
        Assert.True(hits >= 7, "enough hits after the cap that a leaked stage would reach +6");
        int expectedRises = failsAtClamp ?? true ? 2 : Math.Min(hits, 6);
        Assert.Equal(expectedRises, AttackRises(log));
        Assert.Equal(failsAtClamp ?? true ? hits - 2 : 0, log.Of<ButNothingHappened>().Count());
    }

    // The faster player Rages from the first turn; the bulky foe's weak Pound drives the build.
    private async Task<RecordingEmitter> RageAgainstPound(int playerAttack, IBattleRules rules)
    {
        var player = TestCreatures.Make("Player", hp: 2000, attack: playerAttack, speed: 200);
        player.AddAttack(Move("rage"));
        var enemy = TestCreatures.Make("Enemy", hp: 1200, attack: 30, speed: 1);
        enemy.AddAttack(Move("pound"));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("rage"),
            new ScriptedInput("pound"),
            rules
        );
    }

    [Fact]
    public async Task Gen1EachBuildBelowPlusSixPrintsTheRageLineBeforeTheRise()
    {
        // 100 Attack reaches +6 at 400, below the 999 cap, so the hits after +6 build nothing.
        var log = await RageAgainstPound(playerAttack: 100, new RageLineRules(alt: false));

        Assert.True(HitsOnPlayer(log) >= 7, "at least one hit lands at +6");
        Assert.Equal(6, AttackRises(log));
        Assert.Equal(6, log.Of<RageBuilding>().Count(r => r.CreatureName == "Player"));
        var events = log.Events.ToList();
        Assert.All(
            events.Select((e, i) => (e, i)).Where(x => IsPlayerAttackRise(x.e)),
            x => Assert.IsType<RageBuilding>(events[x.i - 1])
        );
    }

    [Fact]
    public async Task Gen1ABuildThatFailsAtTheStatCapStillPrintsTheRageLine()
    {
        var log = await RageAgainstPound(playerAttack: 500, new RageLineRules(alt: false));

        Assert.Equal(HitsOnPlayer(log), log.Of<RageBuilding>().Count());
        Assert.Equal(HitsOnPlayer(log) - 2, log.Of<ButNothingHappened>().Count());
        var events = log.Events.ToList();
        Assert.All(
            events.Select((e, i) => (e, i)).Where(x => x.e is ButNothingHappened),
            x => Assert.IsType<RageBuilding>(events[x.i - 1])
        );
    }

    [Fact]
    public async Task TheRulesCanSilenceTheRageLine()
    {
        var log = await RageAgainstPound(playerAttack: 100, new RageLineRules(alt: true));

        Assert.Equal(6, AttackRises(log));
        Assert.Empty(log.Of<RageBuilding>());
    }

    private static bool IsPlayerAttackRise(BattleEvent e) =>
        e is StatStageChanged { CreatureName: "Player", Stat: "Attack", Delta: > 0 };

    private sealed class RageLineRules(bool alt) : NoVarianceNoCritHitRules
    {
        public override RageBuildLine RageBuildLine => alt ? Alt.RageBuildLine : base.RageBuildLine;
    }

    private static int HitsOnPlayer(RecordingEmitter log) =>
        log.Of<DamageDealt>().Count(d => d.TargetName == "Player");

    private static int AttackRises(RecordingEmitter log) =>
        log.Of<StatStageChanged>()
            .Count(s => s.CreatureName == "Player" && s.Stat == "Attack" && s.Delta > 0);

    private sealed class RageClampRules(bool? failsAtClamp) : NoVarianceNoCritHitRules
    {
        public override bool StatChangeFailsAtTheStatClamp =>
            failsAtClamp ?? base.StatChangeFailsAtTheStatClamp;
    }

    // --- When the lock starts: after the damage, so a miss, an immunity or a Substitute break never locks ---

    private sealed record RageBattle(RecordingEmitter Events, Creature Player)
    {
        public IReadOnlyList<string> PlayerMoves =>
            Events
                .Of<MoveUsed>()
                .Where(m => m.AttackerName == "Player")
                .Select(m => m.MoveName)
                .ToList();
    }

    private async Task<RageBattle> OpenWithRage(
        IBattleRules rules,
        DamageType enemyType = DamageType.Normal,
        bool enemyRaisesSubstitute = false,
        int playerAttack = 100,
        string secondMove = "ember"
    )
    {
        var player = TestCreatures.Make(
            "Player",
            hp: 2000,
            attack: playerAttack,
            special: 200,
            speed: enemyRaisesSubstitute ? 1 : 200
        );
        player.AddAttack(Move("rage"));
        player.AddAttack(Move("ember"));

        var enemy = TestCreatures.Make(
            "Enemy",
            type1: enemyType,
            special: 20,
            speed: enemyRaisesSubstitute ? 200 : 1
        );
        enemy.AddAttack(Move("swift"));
        enemy.AddAttack(Move("substitute"));

        var emitter = new RecordingEmitter();
        await new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            new ScriptedInput("rage", secondMove),
            enemyRaisesSubstitute
                ? new ScriptedInput("substitute", "swift")
                : new ScriptedInput("swift"),
            new BattleOptions
            {
                Rules = rules,
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        ).StartFightAsync();
        return new RageBattle(emitter, player);
    }

    // Scripts every accuracy roll in order (Swift never rolls).
    private sealed class HitScriptRules(params bool[] hits) : DelegatingBattleRules
    {
        private int _roll;

        public Func<RageTrigger, Attack, bool>? Rage { get; init; }

        public override bool RageBuildsOn(RageTrigger trigger, Attack move) =>
            Rage?.Invoke(trigger, move) ?? base.RageBuildsOn(trigger, move);

        public override int GetHitThreshold(int acc, int accStage, int evaStage)
        {
            bool hit = _roll >= hits.Length || hits[_roll];
            _roll++;
            return hit ? 256 : 0;
        }

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollDamageVariance() => DamageVarianceDivisor;

        public override (int Min, int Max) DamageVarianceRange =>
            (DamageVarianceDivisor, DamageVarianceDivisor);
    }

    [Fact]
    public async Task ARageThatMissesLeavesTheUserFreeToPickItsNextMove()
    {
        var battle = await OpenWithRage(new HitScriptRules(false));

        Assert.Contains(battle.Events.Of<MoveMissed>(), m => m.AttackerName == "Player");
        Assert.Equal(["rage", "ember"], battle.PlayerMoves.Take(2));
        Assert.False(battle.Player.Battle.IsRaging);
    }

    [Fact]
    public async Task ARageIntoAGhostTypeHasNoEffectAndDoesNotLockTheUserIn()
    {
        var battle = await OpenWithRage(NoVarianceNoCritHitRules.Instance, DamageType.Ghost);

        Assert.Contains(battle.Events.Of<MoveHadNoEffect>(), e => e.MoveName == "rage");
        Assert.Equal(["rage", "ember"], battle.PlayerMoves.Take(2));
        Assert.False(battle.Player.Battle.IsRaging);
    }

    [Fact]
    public async Task ARageThatBreaksASubstituteDoesNotLockTheUserIn()
    {
        var battle = await OpenWithRage(
            NoVarianceNoCritHitRules.Instance,
            enemyRaisesSubstitute: true,
            playerAttack: 1000
        );

        Assert.Single(battle.Events.Of<SubstituteBroke>());
        Assert.Equal(["rage", "ember"], battle.PlayerMoves.Take(2));
        Assert.False(battle.Player.Battle.IsRaging);
    }

    [Fact]
    public async Task ARageThatHitsASubstituteThatHoldsLocksTheUserIn()
    {
        var battle = await OpenWithRage(
            NoVarianceNoCritHitRules.Instance,
            enemyRaisesSubstitute: true
        );

        Assert.NotEmpty(battle.Events.Of<SubstituteAbsorbedHit>());
        Assert.All(battle.PlayerMoves, m => Assert.Equal("rage", m));
        Assert.True(battle.Player.Battle.IsRaging);
    }

    [Fact]
    public async Task ARageCopiedByMirrorMoveThatMissesLeavesTheUserFree()
    {
        var player = TestCreatures.Make("Player", hp: 2000, special: 200, speed: 1);
        player.AddAttack(Move("mirror-move"));
        player.AddAttack(Move("ember"));
        var enemy = TestCreatures.Make("Enemy", special: 20, speed: 200);
        enemy.AddAttack(Move("rage"));

        var emitter = new RecordingEmitter();
        await new Battle(
            player,
            enemy,
            Gen1TypeChart.Instance,
            new ScriptedInput("mirror-move", "ember"),
            new ScriptedInput("rage"),
            new BattleOptions
            {
                Rules = new HitScriptRules(true, false),
                Emitter = emitter,
                Rng = new SeededRandomSource(1),
            }
        ).StartFightAsync();

        Assert.Contains(emitter.Of<MoveMissed>(), m => m.AttackerName == "Player");
        Assert.Contains(
            emitter.Of<MoveUsed>(),
            m => m.AttackerName == "Player" && m.MoveName == "ember"
        );
        Assert.False(player.Battle.IsRaging);
    }

    [Fact]
    public async Task ARageThatConnectsLocksTheUserInAndALaterMissKeepsTheLock()
    {
        var battle = await OpenWithRage(new HitScriptRules(true, false));

        Assert.Contains(battle.Events.Of<MoveMissed>(), m => m.AttackerName == "Player");
        Assert.True(battle.PlayerMoves.Count >= 3, "the lock outlasts the missed turn");
        Assert.All(battle.PlayerMoves, m => Assert.Equal("rage", m));
        Assert.True(battle.Player.Battle.IsRaging);
    }

    // pokered DecrementPP returns while USING_RAGE is set (decrement_pp.asm:11-12).
    [Fact]
    public async Task Gen1RagesLockedTurnsSpendNoPp()
    {
        var battle = await OpenWithRage(NoVarianceNoCritHitRules.Instance);

        var rage = battle.Player.MoveSet[0];
        Assert.True(battle.PlayerMoves.Count >= 3, "Rage ran several locked turns");
        Assert.Equal(rage.Base.PowerPointsMax - 1, rage.PowerPointsCurrent);
    }

    [Fact]
    public async Task UnderAWhileChosenLockEachRageTurnSpendsPp()
    {
        var battle = await OpenWithRage(new RageLockRules(), secondMove: "rage");

        var rage = battle.Player.MoveSet[0];
        Assert.True(battle.PlayerMoves.Count >= 3, "Rage was chosen several times");
        Assert.All(battle.PlayerMoves, m => Assert.Equal("rage", m));
        Assert.Equal(rage.Base.PowerPointsMax - battle.PlayerMoves.Count, rage.PowerPointsCurrent);
    }

    [Fact]
    public async Task UnderAWhileChosenLockChoosingAnotherMoveEndsRage()
    {
        var battle = await OpenWithRage(new RageLockRules());

        Assert.Equal(["rage", "ember"], battle.PlayerMoves.Take(2));
        Assert.False(battle.Player.Battle.IsRaging);
        Assert.True(HitsOnPlayer(battle.Events) >= 2, "the foe struck after Ember was chosen");
        Assert.Equal(1, AttackRises(battle.Events));
    }

    // The faster player strikes after the foe's choice but before its Ember, so a Rage still up would build.
    [Fact]
    public async Task UnderAWhileChosenLockAFoesRageEndsAsItChoosesAnotherMove()
    {
        var player = TestCreatures.Make("Player", hp: 500, speed: 200);
        player.AddAttack(Move("swift"));
        var enemy = TestCreatures.Make("Enemy", hp: 2000, speed: 1);
        enemy.AddAttack(Move("rage"));
        enemy.AddAttack(Move("ember"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("swift"),
            new ScriptedInput("rage", "ember"),
            new RageLockRules()
        );

        Assert.Equal(
            ["rage", "ember"],
            log.Of<MoveUsed>().Where(m => m.AttackerName == "Enemy").Select(m => m.MoveName).Take(2)
        );
        Assert.DoesNotContain(
            log.Of<StatStageChanged>(),
            s => s.CreatureName == "Enemy" && s.Stat == "Attack"
        );
    }

    [Fact]
    public async Task UnderAWhileChosenLockUsingAnItemEndsRage()
    {
        var player = TestCreatures.Make("Player", hp: 2000, special: 200, speed: 200);
        player.AddAttack(Move("rage"));
        player.AddAttack(Move("ember"));
        var enemy = TestCreatures.Make("Enemy", special: 20, speed: 1);
        enemy.AddAttack(Move("swift"));
        var potion = new Item
        {
            Id = 17,
            Name = "potion",
            Category = ItemCategory.Healing,
            HealAmount = 20,
        };
        var bag = new Bag();
        bag.Add(potion.Id);

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("rage", "ember").UsesItemOnTurn(2, potion),
            new ScriptedInput("swift"),
            new RageLockRules(),
            playerBag: bag
        );

        Assert.Single(log.Of<ItemUsed>());
        Assert.True(HitsOnPlayer(log) >= 2, "the foe struck on the item turn");
        Assert.Equal(1, AttackRises(log));
    }

    private sealed class RageLockRules : NoVarianceNoCritHitRules
    {
        public override RageLock RageLock => Alt.RageLock;

        public override bool SkipsBattleMenu(Creature creature) => Alt.SkipsBattleMenu(creature);
    }

    [Fact]
    public async Task TheRulesCanStartRageBeforeTheHitTest()
    {
        var rules = TestAltProfile.Instance.BuildBattleRules(new SeededRandomSource(0));

        var result = await new MoveScenario()
            .Rules(rules)
            .Attacker(TestCreatures.Make("A"))
            .Defender(TestCreatures.Make("Ghost", type1: DamageType.Ghost))
            .Use(Move("rage"));

        Assert.True(result.Has<MoveHadNoEffect>());
        Assert.True(result.Attacker.Battle.IsRaging);
    }

    // --- What builds Rage: every strike that passes the hit test (pokered core.asm:3236-3243) ---

    private static readonly IBattleRules Alt = TestAltProfile.Instance.BuildBattleRules(
        new SeededRandomSource(0)
    );

    // The faster player rages from its Rage turn on; the foe runs its script, then Splash, until Rage fells it.
    private async Task<RecordingEmitter> RagingPlayerFaces(
        IBattleRules rules,
        string[] foeMoves,
        string[]? playerMoves = null,
        DamageType playerType = DamageType.Normal
    )
    {
        var player = TestCreatures.Make("Player", type1: playerType, hp: 2000, speed: 200);
        foreach (var m in (playerMoves ?? ["rage"]).Distinct())
            player.AddAttack(Move(m));
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 1);
        foreach (var m in foeMoves.Append("splash").Distinct())
            enemy.AddAttack(Move(m));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput(playerMoves ?? ["rage"]),
            new ScriptedInput([.. foeMoves, "splash"]),
            rules
        );
    }

    [Theory]
    [InlineData("double-kick", 2)]
    [InlineData("seismic-toss", 1)]
    [InlineData("counter", 1)]
    public async Task EveryStrikeThatLandsBuildsRage(string foeMove, int rises)
    {
        var log = await RagingPlayerFaces(new ScriptableRules().Deterministic(), [foeMove]);

        Assert.Equal(rises, AttackRises(log));
    }

    [Theory]
    [InlineData("double-kick", RageTrigger.LaterStrike, 1)]
    [InlineData("seismic-toss", RageTrigger.Strike, 0)]
    [InlineData("counter", RageTrigger.Strike, 0)]
    public async Task TheRulesDecideWhichStrikesBuildRage(
        string foeMove,
        RageTrigger withheld,
        int rises
    )
    {
        var rules = new ScriptableRules().Deterministic().WithholdsRage(withheld);

        var log = await RagingPlayerFaces(rules, [foeMove]);

        Assert.Equal(rises, AttackRises(log));
    }

    // The player's Substitute goes up first; its Rage then draws the foe's Pound into the decoy.
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task AStrikeASubstituteSoaksStillBuildsRageUnlessTheRulesSayNot(
        bool soakedBuilds,
        int rises
    )
    {
        var rules = new ScriptableRules().Deterministic();
        if (!soakedBuilds)
            rules.WithholdsRage(RageTrigger.SoakedStrike);

        var log = await RagingPlayerFaces(
            rules,
            ["splash", "pound"],
            playerMoves: ["substitute", "rage"]
        );

        Assert.Single(log.Of<SubstituteAbsorbedHit>(), h => h.CreatureName == "Player");
        Assert.Equal(rises, AttackRises(log));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EveryBindingStrikeIntoASubstituteBuildsRageUnlessTheRulesSayNot(
        bool soakedBuilds
    )
    {
        var rules = new ScriptableRules().Deterministic().BindingTurns(3);
        if (!soakedBuilds)
            rules.WithholdsRage(RageTrigger.SoakedStrike);

        var log = await RagingPlayerFaces(
            rules,
            ["splash", "wrap"],
            playerMoves: ["substitute", "rage"]
        );

        int soaked = log.Of<SubstituteAbsorbedHit>().Count(h => h.CreatureName == "Player");
        Assert.Equal(3, soaked);
        Assert.Equal(soakedBuilds ? soaked : 0, AttackRises(log));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task BidesReleaseBuildsRageUnlessTheRulesSayNot(bool strikeBuilds, int rises)
    {
        var rules = new ScriptableRules().Deterministic().BideTurns(3);
        if (!strikeBuilds)
            rules.WithholdsRage(RageTrigger.Strike);

        var log = await RagingPlayerFaces(rules, ["bide"]);

        Assert.NotEmpty(log.Of<BideUnleashed>());
        Assert.Equal(rises, AttackRises(log));
    }

    // pokered core.asm:3222-3225: a missed Explosion still reaches HandleBuildingRage.
    [Fact]
    public async Task AMissedExplosionBuildsRage()
    {
        var log = await RagingPlayerFaces(new HitScriptRules(true, false), ["explosion"]);

        Assert.Contains(log.Of<MoveMissed>(), m => m.AttackerName == "Enemy");
        Assert.Equal(1, AttackRises(log));
    }

    // A Ghost's immunity is a miss in pokered, so it builds too; the alt profile's builds only on a hit.
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public async Task AnExplosionAGhostIsImmuneToBuildsRageUnlessTheRulesSayNot(bool alt, int rises)
    {
        var rules = new ScriptableRules().Deterministic();
        if (alt)
            rules.RageBuilds(Alt.RageBuildsOn);

        var log = await RagingPlayerFaces(rules, ["explosion"], playerType: DamageType.Ghost);

        Assert.Contains(log.Of<MoveHadNoEffect>(), e => e.MoveName == "explosion");
        Assert.Equal(rises, AttackRises(log));
    }

    // Disable has 0 power yet reaches HandleBuildingRage before DisableEffect's own hit test.
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public async Task AMissedDisableBuildsRageUnlessTheRulesSayNot(bool alt, int rises)
    {
        var rules = new HitScriptRules(true, false) { Rage = alt ? Alt.RageBuildsOn : null };

        var log = await RagingPlayerFaces(rules, ["disable"]);

        Assert.Contains(
            log.Of<MoveUsed>(),
            m => m.AttackerName == "Enemy" && m.MoveName == "disable"
        );
        Assert.NotEmpty(log.Of<MoveFailed>());
        Assert.Equal(rises, AttackRises(log));
    }

    // The build precedes DisableEffect's own checks: a second Disable finds Rage still disabled and fails.
    [Theory]
    [InlineData(1, false, 1)]
    [InlineData(2, false, 2)]
    [InlineData(1, true, 0)]
    public async Task ADisableThatLandsOrFailsItsOwnCheckBuildsRage(
        int disables,
        bool alt,
        int rises
    )
    {
        var rules = new ScriptableRules().Deterministic().DisableTurns(3);
        if (alt)
            rules.RageBuilds(Alt.RageBuildsOn);

        var log = await RagingPlayerFaces(rules, [.. Enumerable.Repeat("disable", disables)]);

        Assert.Single(log.Of<MoveDisabled>(), d => d.TargetName == "Player");
        Assert.Equal(disables - 1, log.Of<MoveFailed>().Count());
        Assert.Equal(rises, AttackRises(log));
    }

    [Fact]
    public async Task AStatusMoveThatLandsBuildsNoRage()
    {
        var rules = new ScriptableRules().Deterministic().StatDownHandicap(fails: false);

        var log = await RagingPlayerFaces(rules, ["growl"]);

        Assert.Contains(log.Of<StatStageChanged>(), s => s.CreatureName == "Player" && s.Delta < 0);
        Assert.Equal(0, AttackRises(log));
    }

    // pokered runs DrainHPEffect among the always-happen effects, before HandleBuildingRage.
    [Fact]
    public async Task AbsorbHealsBeforeTheRageBuilds()
    {
        var log = await RagingPlayerFaces(new ScriptableRules().Deterministic(), ["absorb"]);

        var events = log.Events.ToList();
        int heal = events.FindIndex(e => e is DrainHealed { SourceName: "Enemy" });
        int rise = events.FindIndex(e =>
            e is StatStageChanged { CreatureName: "Player", Stat: "Attack" }
        );
        Assert.True(heal >= 0 && rise >= 0, "Absorb healed and the Rage built");
        Assert.True(heal < rise, "the heal line precedes the Rage rise");
    }

    // --- The flinch reset: pokered core.asm:293-300 keeps both flinches while the player rages or recharges ---

    private static bool Flinched(RecordingEmitter log, string name) =>
        log.Of<FlinchBlocked>().Any(f => f.CreatureName == name);

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task ARagingPlayerFlinchedByASlowerFoeLosesItsNextTurn(bool alt, bool flinched)
    {
        var rules = new ScriptableRules().Deterministic().ForceSecondary();
        if (alt)
            rules.FlinchesSurvive(Alt.FlinchesSurviveTurnEnd);

        var log = await RagingPlayerFaces(rules, ["bite"]);

        Assert.Equal(flinched, Flinched(log, "Player"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task ARagingFoeFlinchedByASlowerPlayerKeepsItsTurnUnlessTheRulesSayNot(
        bool allSurvive,
        bool flinched
    )
    {
        var rules = new ScriptableRules().Deterministic().ForceSecondary();
        if (allSurvive)
            rules.FlinchesSurvive(_ => true);
        var player = TestCreatures.Make("Player", hp: 2000, speed: 1);
        player.AddAttack(Move("bite"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, speed: 200);
        enemy.AddAttack(Move("rage"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("bite"),
            new ScriptedInput("rage"),
            rules
        );

        Assert.Equal(flinched, Flinched(log, "Enemy"));
    }

    // Gen 1 can't reach this half (a flinch clears the recharge), so the swap keeps the recharge.
    [Fact]
    public async Task AFlinchOnAPlayerOwingARechargeOutlastsTheTurn()
    {
        var rules = new ScriptableRules().Deterministic().ForceSecondary().FlinchKeepsRecharge();
        var player = TestCreatures.Make("Player", hp: 2000, speed: 200);
        player.AddAttack(Move("hyper-beam"));
        var enemy = TestCreatures.Make("Enemy", hp: 300, defense: 400, speed: 1);
        enemy.AddAttack(Move("bite"));
        enemy.AddAttack(Move("splash"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("hyper-beam"),
            new ScriptedInput("bite", "splash"),
            rules
        );

        Assert.True(Flinched(log, "Player"));
    }

    /// <summary>Records how many times the engine asked for a move; always picks one fixed index.</summary>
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
