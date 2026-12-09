using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>
/// Mist shrouds the user so the opponent can't lower its stats (Gen 1: until the user leaves — the
/// flag lives on <c>BattleState</c> and clears on a switch-in's reset). It deals no damage, blocks
/// foe-induced stat drops on the holder, and leaves the holder's own stat changes (and any raises)
/// untouched. The flag is read during stat application, so move-level coverage exercises the real path.
/// </summary>
[Collection(MovesCollection.Name)]
public class MistContractTests(MovesFixture moves) : Gen1MoveContract(moves)
{
    [Fact]
    public async Task MistShroudsTheUserWithoutDealingDamage()
    {
        var result = await new MoveScenario()
            .Attacker(TestCreatures.Make("A"))
            .Defender(TestCreatures.Make("D", hp: 500))
            .Use(Move("mist"));

        Assert.False(result.Has<DamageDealt>(), "Mist is a status move — no damage");
        Assert.True(result.Attacker.Battle.HasMist);
        var applied = result.First<MistApplied>();
        Assert.NotNull(applied);
        Assert.Equal(result.Attacker.Name, applied!.CreatureName);
    }

    [Fact]
    public async Task MistBlocksAFoeInducedStatDrop()
    {
        // The defender is already shrouded in Mist; the attacker's Growl (−1 foe Attack) is blocked.
        var defender = TestCreatures.Make("Defender", hp: 500);
        defender.Battle.HasMist = true;

        var result = await new MoveScenario().Defender(defender).Use(Move("growl"));

        Assert.Equal(0, result.Defender.Battle.Stages.Attack); // not lowered
        Assert.False(result.Has<StatStageChanged>());
        Assert.True(result.Has<MoveFailed>());
        Assert.False(result.Has<StatDropBlocked>());
    }

    [Fact]
    public async Task MistDoesNotStopASecondaryStatDrop()
    {
        var defender = TestCreatures.Make("Defender", hp: 500);
        defender.Battle.HasMist = true;

        var result = await new MoveScenario()
            .Rules(ForceSecondaryRules.Instance)
            .Defender(defender)
            .Use(Move("aurora-beam"));

        Assert.Equal(-1, result.Defender.Battle.Stages.Attack);
        Assert.False(result.Has<MoveFailed>());
    }

    private sealed class MistStopsEverythingRules : DelegatingBattleRules
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;

        public override int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) => 100;

        public override bool MistStopsStatDrop(bool isSecondary) => true;

        public override MistBlockAnnouncement MistBlockAnnouncement =>
            MistBlockAnnouncement.ProtectedByMist;
    }

    [Fact]
    public async Task TheRulesCanMakeMistStopSecondaryDropsWithItsOwnLine()
    {
        var defender = TestCreatures.Make("Defender", hp: 500);
        defender.Battle.HasMist = true;

        var result = await new MoveScenario()
            .Rules(new MistStopsEverythingRules())
            .Defender(defender)
            .Use(Move("aurora-beam"));

        Assert.Equal(0, result.Defender.Battle.Stages.Attack);
        Assert.Contains(result.Events, e => e is StatDropBlocked s && s.CreatureName == "Defender");
    }

    [Fact]
    public async Task MistDoesNotBlockTheHoldersOwnStatBuff()
    {
        // Mist only blocks the opponent's reductions — a self-targeting raise still applies.
        var attacker = TestCreatures.Make("A");
        attacker.Battle.HasMist = true;

        var result = await new MoveScenario().Attacker(attacker).Use(Move("swords-dance"));

        Assert.Equal(2, result.Attacker.Battle.Stages.Attack);
        Assert.False(result.Has<StatDropBlocked>());
    }

    // ── How long Mist lasts (GENERATION_SEAMS.md §2, Guards) ──

    private static readonly IBattleRules Alt = TestAltProfile.Instance.BattleRules;

    private static ScriptableRules GrowlLands(ScriptableRules rules) =>
        rules.Deterministic().StatDownHandicap(false);

    [Fact]
    public async Task MistEndsWhenTheUserSwitchesOut()
    {
        var lead = TestCreatures.Make("Lead", hp: 9999, speed: 200);
        lead.AddAttack(Move("mist"));
        var bench = TestCreatures.Make("Bench", hp: 9999, attack: 999, speed: 200);
        bench.AddAttack(Move("strength"));
        var party = new Party(lead);
        party.Add(bench);
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Move("growl"));

        var log = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("mist", "strength").TurnPlan(null, 1),
            new ScriptedInput("growl"),
            GrowlLands(new ScriptableRules()),
            playerParty: party
        );

        Assert.Contains(log.InTurn(1), e => e is MoveFailed);
        Assert.Contains(log.InTurn(2), e => e is StatStageChanged { CreatureName: "Bench" });
    }

    // The player raises Mist on turn 1 and splashes for five turns; the foe Growls every turn.
    private async Task<RecordingEmitter> GrowlsUnderMist(ScriptableRules rules)
    {
        var player = TestCreatures.Make("Player", hp: 9999, attack: 999, speed: 200);
        player.AddAttack(Move("mist"));
        player.AddAttack(Move("splash"));
        player.AddAttack(Move("strength"));
        var enemy = TestCreatures.Make("Enemy", hp: 60, speed: 1);
        enemy.AddAttack(Move("growl"));

        return await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("mist", "splash", "splash", "splash", "splash", "splash", "strength"),
            new ScriptedInput("growl"),
            GrowlLands(rules)
        );
    }

    [Fact]
    public async Task MistNeverFadesWhileTheUserStays()
    {
        var log = await GrowlsUnderMist(new ScriptableRules());

        Assert.Empty(log.Of<GuardFaded>());
        Assert.Empty(log.Of<StatStageChanged>());
    }

    [Fact]
    public async Task AnAltProfileMistFadesAfterItsTurns()
    {
        var log = await GrowlsUnderMist(new ScriptableRules().GuardsLast(Alt.GuardDuration));

        Assert.Equal(
            5,
            log.TurnOf(e => e is GuardFaded { Side: BattleSide.Player, Effect: GuardEffect.Mist })
        );
        Assert.Equal(6, log.TurnOf(e => e is StatStageChanged { CreatureName: "Player" }));
    }
}
