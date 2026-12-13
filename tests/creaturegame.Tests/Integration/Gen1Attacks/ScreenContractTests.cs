using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Reflect and Light Screen halve incoming damage of the matching kind by doubling the holder's
/// defensive stat (Gen 1, factor on <see cref="IBattleRules.ScreenDefenseMultiplier"/>): Reflect vs
/// physical, Light Screen vs special — and the wrong screen does nothing. Crits ignore screens.
/// </summary>
[Collection(MovesCollection.Name)]
public class ScreenContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    private async Task<int> DamageTaken(string move, Action<Creature> setup, IBattleRules rules)
    {
        var defender = TestCreatures.Make("D", hp: 9999, defense: 100, special: 100);
        setup(defender);
        var result = await new MoveScenario()
            .Rules(rules)
            .Attacker(TestCreatures.Make("A", attack: 150, special: 150))
            .Defender(defender)
            .Use(Move(move));
        return result.TotalDamage;
    }

    [Fact]
    public async Task ReflectReducesPhysicalDamageButLightScreenDoesNot()
    {
        int normal = await DamageTaken("tackle", _ => { }, NoVarianceNoCritHitRules.Instance);
        int reflected = await DamageTaken(
            "tackle",
            d => d.Battle.HasReflect = true,
            NoVarianceNoCritHitRules.Instance
        );
        int lightScreen = await DamageTaken(
            "tackle",
            d => d.Battle.HasLightScreen = true,
            NoVarianceNoCritHitRules.Instance
        );

        Assert.True(reflected < normal, "Reflect reduces physical damage");
        Assert.Equal(normal, lightScreen); // Light Screen is the wrong screen for a physical hit
    }

    [Fact]
    public async Task LightScreenReducesSpecialDamageButReflectDoesNot()
    {
        int normal = await DamageTaken("water-gun", _ => { }, NoVarianceNoCritHitRules.Instance);
        int lightScreen = await DamageTaken(
            "water-gun",
            d => d.Battle.HasLightScreen = true,
            NoVarianceNoCritHitRules.Instance
        );
        int reflected = await DamageTaken(
            "water-gun",
            d => d.Battle.HasReflect = true,
            NoVarianceNoCritHitRules.Instance
        );

        Assert.True(lightScreen < normal, "Light Screen reduces special damage");
        Assert.Equal(normal, reflected); // Reflect is the wrong screen for a special hit
    }

    [Fact]
    public async Task CritsIgnoreReflect()
    {
        // On a crit the screen is bypassed (Gen 1), so damage matches the unscreened crit.
        int critNoScreen = await DamageTaken("tackle", _ => { }, AlwaysCritRules.Instance);
        int critReflect = await DamageTaken(
            "tackle",
            d => d.Battle.HasReflect = true,
            AlwaysCritRules.Instance
        );

        Assert.Equal(critNoScreen, critReflect);
    }

    [Theory]
    [InlineData(true, 13)]
    [InlineData(false, 3)]
    public async Task AReflectUserWithDefense579TakesTheWrappedHit(bool wraps, int expected)
    {
        // 579 doubles to 1158 and ÷4 gives 289; Gen 1 keeps the low byte, 33, so Tackle deals 13 (4 unscreened).
        var player = TestCreatures.Make(
            "Player",
            type1: DamageType.Water,
            hp: 9999,
            attack: 999,
            defense: 579,
            speed: 200
        );
        player.AddAttack(Move("reflect"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", type1: DamageType.Water, hp: 300, speed: 1);
        enemy.AddAttack(Move("tackle"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("reflect", "strength"),
            new ScriptedInput("tackle"),
            wraps ? NoVarianceNoCritHitRules.Instance : RepeatedScalingRules.Instance
        );

        Assert.Equal(expected, log.Of<DamageDealt>().First(d => d.TargetName == "Player").Damage);
    }

    private sealed class RepeatedScalingRules : NoVarianceNoCritHitRules
    {
        public static new readonly RepeatedScalingRules Instance = new();

        public override (int Attack, int Defense) ScaleDamageStats(int attack, int defense) =>
            TestAltProfile.ScaleUntilBothFit(attack, defense);
    }

    [Fact]
    public async Task ReflectIsAnnouncedAndSetsTheFlag()
    {
        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("A"))
            .Use(Move("reflect"));

        Assert.True(result.Attacker.Battle.HasReflect);
        Assert.False(result.Has<DamageDealt>(), "Reflect is a status move — no damage");
        Assert.Contains(result.Events, e => e is ScreenApplied s && s.ScreenName == "Reflect");
    }

    [Fact]
    public async Task LightScreenIsAnnouncedAndSetsTheFlag()
    {
        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("A"))
            .Use(Move("light-screen"));

        Assert.True(result.Attacker.Battle.HasLightScreen);
        Assert.Contains(result.Events, e => e is ScreenApplied s && s.ScreenName == "Light Screen");
    }

    // ── Which screen guards which category, and how long a screen lasts (GENERATION_SEAMS.md §2, Guards) ──

    private static readonly IBattleRules Alt = TestAltProfile.Instance.BattleRules;

    [Fact]
    public async Task AnAltProfileReflectGuardsSpecialMoves()
    {
        var rules = new ScriptableRules().Deterministic().ScreensGuard(Alt.ScreenFor);

        int special = await DamageTaken("water-gun", _ => { }, rules);
        int reflectedSpecial = await DamageTaken(
            "water-gun",
            d => d.Battle.HasReflect = true,
            rules
        );
        int physical = await DamageTaken("tackle", _ => { }, rules);
        int reflectedPhysical = await DamageTaken("tackle", d => d.Battle.HasReflect = true, rules);

        Assert.True(reflectedSpecial < special, "the alt Reflect guards a special hit");
        Assert.Equal(physical, reflectedPhysical);
    }

    private static int DamageOn(RecordingEmitter log, int turn, string target) =>
        log.InTurn(turn).OfType<DamageDealt>().Single(d => d.TargetName == target).Damage;

    // Turn 1 the lead raises Reflect and takes a Tackle; turn 2 it switches out and the bench takes one.
    private async Task<(int Lead, int Bench)> TacklesAroundASwitch(ScriptableRules rules)
    {
        var lead = TestCreatures.Make("Lead", hp: 9999, defense: 100, speed: 200);
        lead.AddAttack(Move("reflect"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, defense: 100, speed: 200);
        bench.AddAttack(Move("strength"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 60, attack: 100, speed: 1);
        enemy.AddAttack(Move("tackle"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("reflect", "strength").TurnPlan(null, 1),
            new ScriptedInput("tackle"),
            rules.Deterministic(),
            playerParty: party
        );

        return (DamageOn(log, 1, "Lead"), DamageOn(log, 2, "Bench"));
    }

    [Fact]
    public async Task ReflectEndsWhenTheUserSwitchesOut()
    {
        var (lead, bench) = await TacklesAroundASwitch(new ScriptableRules());

        Assert.True(bench > lead, "the bench takes an unscreened Tackle");
    }

    [Fact]
    public async Task AnAltProfileScreenStaysWithTheSideAcrossASwitch()
    {
        var (lead, bench) = await TacklesAroundASwitch(
            new ScriptableRules().GuardsLast(Alt.GuardDuration)
        );

        Assert.Equal(lead, bench);
    }

    // The player raises Reflect on turn 1 and splashes for five turns; the foe Tackles every turn.
    private async Task<RecordingEmitter> TacklesUnderReflect(ScriptableRules rules)
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, defense: 100, speed: 200);
        player.AddAttack(Move("reflect"));
        player.AddAttack(Move("splash"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 60, attack: 100, speed: 1);
        enemy.AddAttack(Move("tackle"));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput(
                "reflect",
                "splash",
                "splash",
                "splash",
                "splash",
                "splash",
                "strength"
            ),
            new ScriptedInput("tackle"),
            rules.Deterministic()
        );
    }

    [Fact]
    public async Task ReflectNeverFadesWhileTheUserStays()
    {
        var log = await TacklesUnderReflect(new ScriptableRules());

        Assert.Empty(log.Of<GuardFaded>());
        Assert.Equal(DamageOn(log, 1, "Player"), DamageOn(log, 6, "Player"));
    }

    [Fact]
    public async Task AnAltProfileScreenFadesAfterItsTurns()
    {
        var log = await TacklesUnderReflect(new ScriptableRules().GuardsLast(Alt.GuardDuration));

        Assert.Equal(
            5,
            log.TurnOf(e =>
                e is GuardFaded { Side: BattleSide.Player, Effect: GuardEffect.Reflect }
            )
        );
        Assert.Equal(DamageOn(log, 1, "Player"), DamageOn(log, 5, "Player"));
        Assert.True(DamageOn(log, 6, "Player") > DamageOn(log, 5, "Player"));
    }

    [Theory]
    [InlineData(ReplacementEntry.AfterTurn, 6)]
    [InlineData(ReplacementEntry.BeforeTurnEnd, 5)]
    public async Task AnAltProfileScreenCountsTheFaintTurnOnlyIfTheReplacementIsAlreadyIn(
        ReplacementEntry entry,
        int fadesOnTurn
    )
    {
        var lead = TestCreatures.Make("Lead", hp: 9999, attack: 5, speed: 200);
        lead.AddAttack(Move("reflect"));
        lead.AddAttack(Move("splash"));
        lead.AddAttack(Move("explosion"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, speed: 200);
        bench.AddAttack(Move("splash"));
        bench.AddAttack(Move("strength"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 200, speed: 1);
        enemy.AddAttack(Move("tackle"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput(
                "reflect",
                "splash",
                "splash",
                "splash",
                "explosion",
                "splash",
                "strength"
            ),
            new ScriptedInput("tackle"),
            new ScriptableRules()
                .Deterministic()
                .GuardsLast(Alt.GuardDuration)
                .ReplacementEnters(entry),
            playerParty: party
        );

        Assert.Contains(log.InTurn(5), e => e is CreatureFainted { Name: "Lead" });
        Assert.Equal(fadesOnTurn, log.TurnOf(e => e is GuardFaded { Effect: GuardEffect.Reflect }));
    }

    [Fact]
    public async Task AnAltProfileFadesLightScreenBeforeReflectAndThePlayerSideFirst()
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 200);
        player.AddAttack(Move("reflect"));
        player.AddAttack(Move("light-screen"));
        player.AddAttack(Move("splash"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Move("reflect"));
        enemy.AddAttack(Move("light-screen"));
        enemy.AddAttack(Move("splash"));

        var log = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("reflect", "light-screen", "splash", "splash", "splash", "strength"),
            new ScriptedInput("reflect", "light-screen", "splash"),
            new ScriptableRules()
                .Deterministic()
                .GuardsLast(e => GuardDuration.TurnsOnSide(e == GuardEffect.Reflect ? 5 : 4))
        );

        Assert.Equal(
            [
                (BattleSide.Player, GuardEffect.LightScreen),
                (BattleSide.Player, GuardEffect.Reflect),
                (BattleSide.Opponent, GuardEffect.LightScreen),
                (BattleSide.Opponent, GuardEffect.Reflect),
            ],
            log.InTurn(5).OfType<GuardFaded>().Select(g => (g.Side, g.Effect))
        );
    }
}
