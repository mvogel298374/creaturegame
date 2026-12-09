using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

/// <summary>
/// Regression tests for two battle bugs:
///  1. Confusion-inflicting moves (Supersonic, Confuse Ray, Psybeam…) did nothing because no
///     move effect ever set <c>ConfusedTurns</c> — confusion is a per-battle counter, not a
///     <see cref="StatusCondition"/>, and the importer dropped the "confusion" ailment.
///  2. The enemy used <see cref="AutoSelectInput"/>, which always returns move slot 0, so it
///     spammed whatever low-level move sat there (often a status move like Leer).
/// </summary>
public class ConfusionAndInputTests
{
    private static Creature MakeCreature(string name)
    {
        var c = new Creature(name)
        {
            Level = 50,
            BaseHP = 60,
            BaseAttack = 60,
            BaseDefense = 60,
            BaseSpecial = 60,
            BaseSpeed = 60,
        };
        c.CalculateStats();
        return c;
    }

    // --- Confusion application ----------------------------------------------

    private static Attack ConfuseMove(int chance = 100, int power = 0) =>
        new("supersonic", "")
        {
            Id = 48,
            BaseDamage = power,
            Accuracy = 100,
            AttackType = AttackType.Undefined,
            DamageType = DamageType.Normal,
            Effect = MoveEffect.Confuse,
            EffectChance = chance == 100 ? (int?)null : chance, // pure confusion moves carry no chance
        };

    [Fact]
    public async Task ConfuseMove_AppliesConfusedTurns_AndEmitsConfusionStarted()
    {
        var attacker = MakeCreature("Attacker");
        var target = MakeCreature("Target");
        attacker.MoveSet.Clear();
        attacker.AddAttack(ConfuseMove());

        var emitter = new RecordingEmitter();
        var action = new AttackAction(
            attacker,
            target,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            emitter,
            rng: new SeededRandomSource(1)
        );
        await action.ExecuteAsync();

        Assert.True(target.Battle.ConfusedTurns > 0, "Supersonic should have confused the target");
        Assert.Contains(emitter.Events, e => e is ConfusionStarted cs && cs.TargetName == "Target");
    }

    [Fact]
    public async Task ConfuseMove_DoesNotStack_WhenTargetAlreadyConfused()
    {
        var attacker = MakeCreature("Attacker");
        var target = MakeCreature("Target");
        target.Battle.ConfusedTurns = 3;
        attacker.MoveSet.Clear();
        attacker.AddAttack(ConfuseMove());

        var emitter = new RecordingEmitter();
        var action = new AttackAction(
            attacker,
            target,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            emitter,
            rng: new SeededRandomSource(1)
        );
        await action.ExecuteAsync();

        Assert.Equal(3, target.Battle.ConfusedTurns); // unchanged — no re-roll of the counter
        Assert.DoesNotContain(emitter.Events, e => e is ConfusionStarted);
        // Gen 1: a dedicated confusion move (Confuse Ray / Supersonic) on an already-confused target prints the
        // generic "But it failed!" (MoveFailed) — there is no "already confused!" line until Gen 3.
        Assert.Contains(emitter.Events, e => e is MoveFailed);
        Assert.DoesNotContain(emitter.Events, e => e is ConfusionAlready);
    }

    [Fact]
    public async Task SecondaryConfusion_OnAlreadyConfusedTarget_IsSilent()
    {
        // A partial-chance secondary on a damaging move (Psybeam etc.) that hits an already-confused target
        // fails silently in every generation — no MoveFailed line, unlike a dedicated confusion move.
        var attacker = MakeCreature("Attacker");
        var target = MakeCreature("Target");
        target.Battle.ConfusedTurns = 3;
        attacker.MoveSet.Clear();
        attacker.AddAttack(ConfuseMove(chance: 50, power: 65)); // damaging move, partial-chance secondary

        var emitter = new RecordingEmitter();
        var action = new AttackAction(
            attacker,
            target,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            emitter,
            rng: new SeededRandomSource(1)
        );
        await action.ExecuteAsync();

        Assert.Equal(3, target.Battle.ConfusedTurns); // unchanged
        Assert.DoesNotContain(emitter.Events, e => e is MoveFailed);
        Assert.DoesNotContain(emitter.Events, e => e is ConfusionAlready);
    }

    [Fact]
    public async Task ConfuseMove_WithZeroChance_NeverConfuses()
    {
        var attacker = MakeCreature("Attacker");
        var target = MakeCreature("Target");
        attacker.MoveSet.Clear();
        attacker.AddAttack(ConfuseMove(chance: 0, power: 65)); // damaging move, 0% secondary

        var emitter = new RecordingEmitter();
        var action = new AttackAction(
            attacker,
            target,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            AlwaysHitRules.Instance,
            emitter,
            rng: new SeededRandomSource(1)
        );
        await action.ExecuteAsync();

        Assert.Equal(0, target.Battle.ConfusedTurns);
    }

    // Gen-3-style always-hit ruleset: the seam names the redundancy instead of the generic failure.
    private sealed class NamedRedundantConfusionRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256; // never miss

        public override RedundantConfuseAnnouncement RedundantConfusionAnnouncement =>
            RedundantConfuseAnnouncement.AlreadyConfused;
    }

    [Fact]
    public async Task DedicatedConfuseMove_AlreadyConfused_UsesSeamMessage_WhenRulesetNamesIt()
    {
        // The failure message rides IBattleRules: a ruleset returning AlreadyConfused (Gen 3+) emits the named
        // "already confused!" line instead of Gen 1's generic MoveFailed. Counter still never re-rolls.
        var attacker = MakeCreature("Attacker");
        var target = MakeCreature("Target");
        target.Battle.ConfusedTurns = 3;
        attacker.MoveSet.Clear();
        attacker.AddAttack(ConfuseMove()); // dedicated (BaseDamage 0)

        var emitter = new RecordingEmitter();
        var action = new AttackAction(
            attacker,
            target,
            attacker.MoveSet[0],
            new Gen1TypeChart(),
            new NamedRedundantConfusionRules(),
            emitter,
            rng: new SeededRandomSource(1)
        );
        await action.ExecuteAsync();

        Assert.Equal(3, target.Battle.ConfusedTurns); // still no re-roll
        Assert.Contains(emitter.Events, e => e is ConfusionAlready ca && ca.TargetName == "Target");
        Assert.DoesNotContain(emitter.Events, e => e is MoveFailed);
    }

    // --- A second confusion on a running one ---------------------------------

    private static readonly IBattleRules Alt = TestAltProfile.Instance.BuildBattleRules(
        new SeededRandomSource(0)
    );

    private static Attack Hit(string name, int id, int power) =>
        new(name, "")
        {
            Id = id,
            BaseDamage = power,
            Accuracy = 100,
            AttackType = AttackType.Physical,
            DamageType = DamageType.Normal,
        };

    private static Attack Psybeam() =>
        new("psybeam", "")
        {
            Id = 60,
            BaseDamage = 65,
            Accuracy = 100,
            AttackType = AttackType.Special,
            DamageType = DamageType.Psychic,
            Effect = MoveEffect.Confuse,
            EffectChance = 10,
        };

    // The player confuses the foe on turn 1 and again on turn 2; every roll is four turns.
    private static async Task<RecordingEmitter> ConfusedTwice(bool dedicated, ScriptableRules rules)
    {
        var confuser = dedicated ? ConfuseMove() : Psybeam();
        var player = TestCreatures.Make("Player", hp: 2000, speed: 200);
        player.AddAttack(confuser);
        player.AddAttack(Hit("jab", 901, 10));
        var enemy = TestCreatures.Make("Enemy", hp: 9999, attack: 300, speed: 1);
        enemy.AddAttack(Hit("slam", 902, 100));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput(confuser.Name!, confuser.Name!, "jab"),
            new ScriptedInput("slam"),
            rules.Deterministic().ForceSecondary().ConfusionTurns(4)
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ASecondConfusionKeepsTheRunningCount(bool dedicated)
    {
        var log = await ConfusedTwice(dedicated, new ScriptableRules());

        Assert.Single(log.Of<ConfusionStarted>());
        Assert.Equal(dedicated, log.InTurn(2).Any(e => e is MoveFailed));
        Assert.Equal(4, log.TurnOf(e => e is ConfusionCleared { CreatureName: "Enemy" }));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnAltProfileSecondConfusionRerollsTheCount(bool dedicated)
    {
        var log = await ConfusedTwice(
            dedicated,
            new ScriptableRules().ConfusionRerolls(Alt.RunningConfusionRerolls)
        );

        Assert.Equal(2, log.Of<ConfusionStarted>().Count());
        Assert.DoesNotContain(log.InTurn(2), e => e is MoveFailed);
        Assert.Equal(5, log.TurnOf(e => e is ConfusionCleared { CreatureName: "Enemy" }));
    }

    // --- Confusion self-hit damage -------------------------------------------

    private class SelfHitRules : DelegatingBattleRules
    {
        public override int ConfusionSelfHitPercent => 100;

        public override int RollDamageVariance() => 217;

        public override (int Min, int Max) DamageVarianceRange => (217, 217);

        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int RollConfusionTurns() => 2;
    }

    private sealed class VarianceSelfHitRules : SelfHitRules
    {
        public override bool ConfusionSelfHitRollsVariance => true;
    }

    private sealed class OwnReflectSelfHitRules : SelfHitRules
    {
        public override bool ConfusionSelfHitUsesFoeReflect => false;
    }

    // pokered's integer formula for a level-50 user: power 40, no variance.
    private static int Gen1SelfHit(int attack, int defense) =>
        (2 * 50 / 5 + 2) * attack * 40 / defense / 50 + 2;

    private static int SelfHit(Creature user, Creature? foe, SelfHitRules? rules = null)
    {
        user.Battle.ConfusedTurns = 3;
        int hpBefore = user.Attributes.HP;
        var emitter = new RecordingEmitter();

        bool acted = StatusResolver.CanAct(
            user,
            rules ?? new SelfHitRules(),
            emitter,
            new SeededRandomSource(1),
            foe
        );

        Assert.False(acted);
        int damage = Assert.Single(emitter.Of<ConfusionDamage>()).Damage;
        Assert.Equal(hpBefore - damage, user.Attributes.HP);
        return damage;
    }

    private static Creature SelfHitUser() =>
        TestCreatures.Make("User", hp: 500, attack: 100, defense: 100);

    [Fact]
    public void SelfHit_RollsNoDamageVariance()
    {
        int damage = SelfHit(SelfHitUser(), TestCreatures.Make("Foe"));

        // SelfHitRules rolls 217, which would have made it 16.
        Assert.Equal(Gen1SelfHit(100, 100), damage);
        Assert.Equal(19, damage);
    }

    [Fact]
    public void SelfHit_DropsTheFractionOfTwoLOverFive()
    {
        var user = TestCreatures.Make("User", level: 12, hp: 500, attack: 100, defense: 100);

        int damage = SelfHit(user, TestCreatures.Make("Foe"));

        // floor(24/5) + 2 = 6, and 6 × 40 ÷ 50 = 4, + 2; unfloored it would be 7.
        Assert.Equal(6, damage);
    }

    [Fact]
    public void SelfHit_UsesTheUsersStagedAttackAndDefense()
    {
        var user = SelfHitUser();
        user.Battle.Stages.Raise(StageStat.Attack, 2);
        user.Battle.Stages.Raise(StageStat.Defense, -1);

        int damage = SelfHit(user, TestCreatures.Make("Foe"));

        Assert.Equal(Gen1SelfHit(200, 66), damage);
        Assert.Equal(55, damage);
    }

    [Fact]
    public void SelfHit_BurnHalvesTheUsersAttack()
    {
        var user = SelfHitUser();
        user.Battle.Status = StatusCondition.Burn;

        int damage = SelfHit(user, TestCreatures.Make("Foe"));

        Assert.Equal(Gen1SelfHit(50, 100), damage);
        Assert.Equal(10, damage);
    }

    [Fact]
    public void SelfHit_TheFoesReflectDoublesDefense_TheUsersOwnReflectDoesNothing()
    {
        var foeWithReflect = TestCreatures.Make("Foe");
        foeWithReflect.Battle.HasReflect = true;
        int underFoeReflect = SelfHit(SelfHitUser(), foeWithReflect);

        var userWithReflect = SelfHitUser();
        userWithReflect.Battle.HasReflect = true;
        int underOwnReflect = SelfHit(userWithReflect, TestCreatures.Make("Foe"));

        Assert.Equal(Gen1SelfHit(100, 200), underFoeReflect);
        Assert.Equal(Gen1SelfHit(100, 100), underOwnReflect);
        Assert.True(underFoeReflect < underOwnReflect);
    }

    private sealed class AltScreenSelfHitRules : SelfHitRules
    {
        public override ScreenKind? ScreenFor(AttackType category) =>
            TestAltProfile.Instance.BattleRules.ScreenFor(category);
    }

    [Fact]
    public void SelfHit_AnAltProfileScreenMappingGuardsWithTheFoesLightScreen()
    {
        var foeWithLightScreen = TestCreatures.Make("Foe");
        foeWithLightScreen.Battle.HasLightScreen = true;
        var foeWithReflect = TestCreatures.Make("Foe");
        foeWithReflect.Battle.HasReflect = true;

        int underLightScreen = SelfHit(
            SelfHitUser(),
            foeWithLightScreen,
            new AltScreenSelfHitRules()
        );
        int underReflect = SelfHit(SelfHitUser(), foeWithReflect, new AltScreenSelfHitRules());

        Assert.Equal(Gen1SelfHit(100, 200), underLightScreen);
        Assert.Equal(Gen1SelfHit(100, 100), underReflect);
    }

    [Fact]
    public void SelfHit_RollsVariance_WhenTheRulesSaySo()
    {
        int damage = SelfHit(SelfHitUser(), TestCreatures.Make("Foe"), new VarianceSelfHitRules());

        Assert.Equal(Gen1SelfHit(100, 100) * 217 / 255, damage);
        Assert.Equal(16, damage);
    }

    [Fact]
    public void SelfHit_UsesTheUsersOwnReflect_WhenTheRulesSaySo()
    {
        var userWithReflect = SelfHitUser();
        userWithReflect.Battle.HasReflect = true;
        int underOwnReflect = SelfHit(
            userWithReflect,
            TestCreatures.Make("Foe"),
            new OwnReflectSelfHitRules()
        );

        var foeWithReflect = TestCreatures.Make("Foe");
        foeWithReflect.Battle.HasReflect = true;
        int underFoeReflect = SelfHit(SelfHitUser(), foeWithReflect, new OwnReflectSelfHitRules());

        Assert.Equal(Gen1SelfHit(100, 200), underOwnReflect);
        Assert.Equal(Gen1SelfHit(100, 100), underFoeReflect);
    }

    [Fact]
    public void SelfHit_WithNoFoe_AppliesNoReflect()
    {
        int damage = SelfHit(SelfHitUser(), foe: null);

        Assert.Equal(Gen1SelfHit(100, 100), damage);
    }

    [Fact]
    public async Task SelfHit_InBattle_IsWeakenedByTheFoesReflectRaisedOnAnEarlierTurn()
    {
        var player = TestCreatures.Make("Player", hp: 60, attack: 100, defense: 100, speed: 50);
        player.MoveSet.Clear();
        player.AddAttack(Tackle());

        var enemy = TestCreatures.Make("Enemy", hp: 500, attack: 100, defense: 100, speed: 150);
        enemy.MoveSet.Clear();
        enemy.AddAttack(
            new Attack("reflect", "")
            {
                Id = 115,
                BaseDamage = 0,
                Accuracy = 100,
                AttackType = AttackType.Undefined,
                DamageType = DamageType.Psychic,
                Effect = MoveEffect.Reflect,
            }
        );
        enemy.AddAttack(ConfuseMove());
        enemy.AddAttack(Tackle());

        var result = await new BattleScenario()
            .Player(player)
            .Enemy(enemy)
            .PlayerUses("tackle")
            .EnemyUses("reflect", "supersonic", "tackle")
            .Rules(new SelfHitRules())
            .Seed(1)
            .RunAsync();

        int reflectAt = result.Events.ToList().FindIndex(e => e is ScreenApplied);
        int selfHitAt = result.Events.ToList().FindIndex(e => e is ConfusionDamage);
        Assert.InRange(reflectAt, 0, selfHitAt - 1);
        var selfHit = Assert.Single(result.All<ConfusionDamage>());
        Assert.Equal("Player", selfHit.CreatureName);
        Assert.Equal(Gen1SelfHit(100, 200), selfHit.Damage);
        Assert.Equal(10, selfHit.Damage);
    }

    private static Attack Tackle() =>
        new("tackle", "")
        {
            Id = 33,
            BaseDamage = 40,
            Accuracy = 100,
            AttackType = AttackType.Physical,
            DamageType = DamageType.Normal,
            PowerPointsMax = 99,
        };

    // --- RandomMoveInput (Bug 1) --------------------------------------------

    [Fact]
    public async Task RandomMoveInput_OnlyPicksMovesWithRemainingPP()
    {
        var c = MakeCreature("Mon");
        c.MoveSet.Clear();
        c.AddAttack(
            new Attack
            {
                Id = 1,
                Name = "Leer",
                BaseDamage = 0,
                Accuracy = 100,
                PowerPointsMax = 5,
            }
        );
        c.AddAttack(
            new Attack
            {
                Id = 2,
                Name = "Tackle",
                BaseDamage = 40,
                Accuracy = 100,
                PowerPointsMax = 5,
            }
        );
        c.MoveSet[1].PowerPointsCurrent = 0; // Tackle exhausted → only Leer is selectable

        var input = new RandomMoveInput(new SeededRandomSource(7));
        for (int i = 0; i < 20; i++)
        {
            var chosen = await input.ChooseMoveAsync(Ctx(c));
            Assert.Equal("Leer", chosen.Base.Name);
        }
    }

    [Fact]
    public async Task RandomMoveInput_OverManyTurns_UsesMoreThanJustSlotZero()
    {
        // The bug: AutoSelectInput always returns slot 0. RandomMoveInput must spread its
        // choices across the available moves, so an enemy with Leer in slot 0 still attacks.
        var c = MakeCreature("Mon");
        c.MoveSet.Clear();
        c.AddAttack(
            new Attack
            {
                Id = 1,
                Name = "Leer",
                BaseDamage = 0,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );
        c.AddAttack(
            new Attack
            {
                Id = 2,
                Name = "Ember",
                BaseDamage = 40,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );
        c.AddAttack(
            new Attack
            {
                Id = 3,
                Name = "Slash",
                BaseDamage = 70,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );
        c.AddAttack(
            new Attack
            {
                Id = 4,
                Name = "Fire Spin",
                BaseDamage = 15,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );

        var input = new RandomMoveInput(new SeededRandomSource(3));
        var seen = new HashSet<string>();
        for (int i = 0; i < 50; i++)
            seen.Add((await input.ChooseMoveAsync(Ctx(c))).Base.Name!);

        Assert.True(
            seen.Count >= 3,
            $"Expected variety across moves, saw only: {string.Join(", ", seen)}"
        );
        Assert.Contains("Slash", seen); // a damaging move is actually used
    }

    [Fact]
    public async Task RandomMoveInput_SameSeed_IsDeterministic()
    {
        var c = MakeCreature("Mon");
        c.MoveSet.Clear();
        c.AddAttack(
            new Attack
            {
                Id = 1,
                Name = "A",
                BaseDamage = 10,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );
        c.AddAttack(
            new Attack
            {
                Id = 2,
                Name = "B",
                BaseDamage = 10,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );
        c.AddAttack(
            new Attack
            {
                Id = 3,
                Name = "C",
                BaseDamage = 10,
                Accuracy = 100,
                PowerPointsMax = 99,
            }
        );

        var a = new RandomMoveInput(new SeededRandomSource(99));
        var b = new RandomMoveInput(new SeededRandomSource(99));
        for (int i = 0; i < 30; i++)
            Assert.Equal(
                (await a.ChooseMoveAsync(Ctx(c))).Base.Name,
                (await b.ChooseMoveAsync(Ctx(c))).Base.Name
            );
    }

    // --- Helpers -------------------------------------------------------------

    private static TurnContext Ctx(Creature attacker) =>
        new()
        {
            Attacker = attacker,
            Defender = attacker,
            TypeChart = new Gen1TypeChart(),
            Rules = Gen1BattleRules.Instance,
            TurnNumber = 1,
        };
}
