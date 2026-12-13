using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.Integration.Interactions;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Integration.Flow;

/// <summary>When each side's poison, burn and Leech Seed tick lands. See GEN_DIFFERENCES.md → Status Quirks.</summary>
[Collection(MovesCollection.Name)]
public class ResidualOrderTests(MovesFixture moves) : InteractionTest(moves)
{
    private static readonly CarriedStatus Poisoned = new(StatusCondition.Poison, 0);

    private static ScriptableRules Rules(bool atTurnEnd) =>
        atTurnEnd
            ? new ScriptableRules().Deterministic().ResidualAtTurnEnd()
            : new ScriptableRules().Deterministic();

    private static int IndexOf<T>(RecordingEmitter events, Func<T, bool> match) =>
        events.Events.ToList().FindIndex(e => e is T t && match(t));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheFasterCreaturesOwnTick_LandsBeforeTheSlowerActs(bool atTurnEnd)
    {
        var player = Mon(
            "Player",
            hp: 160,
            attack: 999,
            speed: 200,
            moveNames: ["splash", "tackle"]
        );
        var enemy = Mon("Enemy", hp: 50, attack: 1, speed: 1, moveNames: "splash");

        var events = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("splash", "tackle"),
            new ScriptedInput("splash"),
            Rules(atTurnEnd),
            playerEntryStatus: Poisoned
        );

        int tick = IndexOf<StatusDamage>(events, d => d.TargetName == "Player");
        int foeMove = IndexOf<MoveUsed>(events, m => m.AttackerName == "Enemy");
        Assert.Equal(!atTurnEnd, tick < foeMove);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AFasterCreatureFelledByItsOwnTick_LeavesTheSlowerUnacted(bool atTurnEnd)
    {
        var player = Mon("Player", hp: 160, attack: 1, speed: 200, moveNames: "splash");
        player.Attributes.HP = 5;
        var enemy = Mon("Enemy", hp: 300, attack: 1, speed: 1, moveNames: "splash");

        var events = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("splash"),
            new ScriptedInput("splash"),
            Rules(atTurnEnd),
            playerEntryStatus: Poisoned
        );

        Assert.False(player.IsAlive());
        Assert.Equal(atTurnEnd, events.Of<MoveUsed>().Any(m => m.AttackerName == "Enemy"));
    }

    // A switch turn's slot keeps the stale selection's priority and the switch-in's Speed (core.asm:370-412).
    [Theory]
    [InlineData("quick-attack", 1, false, true)]
    [InlineData("tackle", 1, false, false)]
    [InlineData("tackle", 300, false, true)]
    [InlineData("counter", 300, false, false)]
    [InlineData("tackle", 1, true, true)]
    [InlineData("counter", 300, true, true)]
    public async Task ASwitchInsTick_FollowsTheStaleSelectionThenSpeed(
        string staleMove,
        int switchInSpeed,
        bool slotFirst,
        bool ticksBeforeTheFoeActs
    )
    {
        var lead = Mon("Lead", hp: 300, attack: 1, speed: 100, moveNames: [staleMove]);
        var bench = Mon("Bench", hp: 160, attack: 999, speed: switchInSpeed, moveNames: "tackle");
        bench.CarriedStatus = Poisoned;
        var party = new Party(lead);
        party.Add(bench);
        var enemy = Mon("Enemy", hp: 120, attack: 1, speed: 100, moveNames: "splash");
        var rules = new ScriptableRules().Deterministic();

        var events = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput(staleMove, "tackle").TurnPlan(null, 1),
            new ScriptedInput("splash"),
            slotFirst ? rules.MenuSlotGoesFirst() : rules,
            playerParty: party
        );

        int switchedIn = IndexOf<CreatureSwitchedIn>(events, _ => true);
        int tick = IndexOf<StatusDamage>(events, d => d.TargetName == "Bench");
        int foeMove = events
            .Events.Select((e, i) => (e, i))
            .First(x => x.i > switchedIn && x.e is MoveUsed { AttackerName: "Enemy" })
            .i;
        Assert.Equal(ticksBeforeTheFoeActs, tick < foeMove);
    }

    // Battle start zeroes the pick (wram.asm:437-522), so a first-turn switch goes by the switch-in's Speed.
    [Theory]
    [InlineData(1, false)]
    [InlineData(300, true)]
    public async Task AFirstTurnSwitchInsTick_GoesBySpeed(
        int switchInSpeed,
        bool ticksBeforeTheFoeActs
    )
    {
        var lead = Mon("Lead", hp: 300, attack: 1, speed: 100, moveNames: "tackle");
        var bench = Mon("Bench", hp: 160, attack: 999, speed: switchInSpeed, moveNames: "tackle");
        bench.CarriedStatus = Poisoned;
        var party = new Party(lead);
        party.Add(bench);
        var enemy = Mon("Enemy", hp: 120, attack: 1, speed: 100, moveNames: "splash");

        var events = await FullBattle.Fight(
            lead,
            enemy,
            new ScriptedInput("tackle").TurnPlan(1),
            new ScriptedInput("splash"),
            new ScriptableRules().Deterministic(),
            playerParty: party
        );

        Assert.Equal(
            ticksBeforeTheFoeActs,
            TicksBeforeTheFoeActs(events, "Bench", After<CreatureSwitchedIn>)
        );
    }

    [Theory]
    [InlineData("quick-attack", "splash", true)]
    [InlineData("tackle", "splash", false)]
    [InlineData("quick-attack", "wrap", false)] // held: the selection is gone, so Speed decides
    public async Task AnItemUsersTick_FollowsTheStaleSelection(
        string staleMove,
        string foeMove,
        bool ticksBeforeTheFoeActs
    )
    {
        var player = Mon(
            "Player",
            hp: 160,
            attack: 999,
            speed: 1,
            moveNames: [staleMove, "tackle"]
        );
        var enemy = Mon("Enemy", hp: 900, attack: 1, speed: 100, moveNames: foeMove);
        var bag = new Bag();
        bag.Add(Potion.Id);

        var events = await FullBattle.Fight(
            player,
            enemy,
            new MoveThenItemInput(staleMove, Potion, "tackle"),
            new ScriptedInput(foeMove),
            new ScriptableRules().Deterministic().BindingTurns(4),
            playerBag: bag,
            playerEntryStatus: Poisoned
        );

        Assert.Equal(
            ticksBeforeTheFoeActs,
            TicksBeforeTheFoeActs(events, "Player", After<ItemUsed>)
        );
    }

    // The slot goes by the selected move: kept while asleep or recharging, none while held (core.asm:293-322, :2938-2955).
    [Theory]
    [InlineData("spore", "splash", "quick-attack", false, false)]
    [InlineData("spore", "quick-attack", "splash", false, true)]
    [InlineData("spore", "splash", "quick-attack", true, true)]
    [InlineData("wrap", "splash", "quick-attack", false, false)]
    [InlineData("wrap", "quick-attack", "splash", false, false)]
    [InlineData("wrap", "splash", "quick-attack", true, true)]
    [InlineData("splash", "hyper-beam", "quick-attack", false, false)]
    public async Task ACreatureThatCantSelect_IsOrderedByItsLastSelectionNotItsPick(
        string foeMove,
        string lastSelection,
        string pick,
        bool picksCount,
        bool ticksBeforeTheFoeActs
    )
    {
        foreach (bool subjectIsPlayer in new[] { true, false })
        {
            var subject = Mon(
                "Subject",
                hp: 9999,
                attack: 1,
                speed: 1,
                moveNames: new[] { "quick-attack", "splash", lastSelection }.Distinct().ToArray()
            );
            var other = Mon(
                "Other",
                hp: 999,
                attack: 999,
                speed: 100,
                moveNames: new[] { "leech-seed", "splash", foeMove, "strength" }
                    .Distinct()
                    .ToArray()
            );
            var subjectInput = new ScriptedInput("splash", lastSelection, pick);
            var otherInput = new ScriptedInput("leech-seed", foeMove, "splash", "strength");
            var rules = new ScriptableRules().Deterministic().SleepTurns(5).BindingTurns(4);
            if (picksCount)
                rules.SelectsWhileUnableToAct();

            var log = subjectIsPlayer
                ? await FullBattle.Fight(subject, other, subjectInput, otherInput, rules)
                : await FullBattle.Fight(other, subject, otherInput, subjectInput, rules);

            var turn = log.InTurn(3).ToList();
            int tick = turn.FindIndex(e => e is LeechSeedDamage);
            int act = turn.FindIndex(e =>
                e is MoveUsed { AttackerName: "Other" } or BindingContinues
            );
            Assert.True(tick >= 0 && act >= 0);
            Assert.DoesNotContain(turn, e => e is MoveUsed { AttackerName: "Subject" });
            Assert.Equal(ticksBeforeTheFoeActs, tick < act);
        }
    }

    // pokered reads sleep before the trap (core.asm:310-322, :2945-2955).
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ACreatureAsleepInATrap_KeepsItsLastSelection(bool subjectIsPlayer)
    {
        var subject = Mon(
            "Subject",
            hp: 9999,
            attack: 1,
            speed: 1,
            moveNames: ["splash", "quick-attack"]
        );
        var other = Mon(
            "Other",
            hp: 999,
            attack: 999,
            speed: 100,
            moveNames: ["leech-seed", "spore", "wrap", "strength"]
        );
        var subjectInput = new ScriptedInput("splash", "quick-attack", "splash");
        var otherInput = new ScriptedInput("leech-seed", "spore", "wrap", "strength");
        var rules = new ScriptableRules().Deterministic().SleepTurns(7).BindingTurns(3);

        var log = subjectIsPlayer
            ? await FullBattle.Fight(subject, other, subjectInput, otherInput, rules)
            : await FullBattle.Fight(other, subject, otherInput, subjectInput, rules);

        var turn = log.InTurn(4).ToList();
        int tick = turn.FindIndex(e => e is LeechSeedDamage);
        int act = turn.FindIndex(e => e is BindingContinues);
        Assert.True(tick >= 0 && act >= 0);
        Assert.True(tick < act);
    }

    private static readonly Item Potion = new()
    {
        Id = 17,
        Name = "potion",
        Category = ItemCategory.Healing,
        HealAmount = 20,
    };

    private static int After<T>(RecordingEmitter events) => IndexOf<T>(events, _ => true);

    private static bool TicksBeforeTheFoeActs(
        RecordingEmitter events,
        string ticked,
        Func<RecordingEmitter, int> menuAction
    )
    {
        int from = menuAction(events);
        var later = events.Events.Select((e, i) => (e, i)).Where(x => x.i > from).ToList();
        int tick = later.First(x => x.e is StatusDamage d && d.TargetName == ticked).i;
        int foeMove = later
            .First(x => x.e is MoveUsed { AttackerName: "Enemy" } or BindingContinues)
            .i;
        return tick < foeMove;
    }

    private sealed class MoveThenItemInput(string first, Item item, string then) : IBattleInput
    {
        private int _turn;

        private static PokemonAttack Named(TurnContext c, string name) =>
            c.Attacker.MoveSet.First(m => m.Base.Name == name);

        public Task<PokemonAttack> ChooseMoveAsync(TurnContext context) =>
            Task.FromResult(Named(context, then));

        public Task<TurnChoice> ChooseTurnActionAsync(TurnContext context) =>
            Task.FromResult<TurnChoice>(
                ++_turn switch
                {
                    1 => new MoveTurnChoice(Named(context, first)),
                    2 => new ItemTurnChoice(item),
                    _ => new MoveTurnChoice(Named(context, then)),
                }
            );
    }

    // The faint is read only after every tick (core.asm:525-527).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ACreatureFaintedByPoison_IsStillDrainedByLeechSeed(bool faintStopsResidual)
    {
        var player = Mon(
            "Player",
            hp: 400,
            attack: 1,
            speed: 200,
            DamageType.Grass,
            "poison-powder",
            "leech-seed"
        );
        player.Attributes.HP = 100;
        var enemy = Mon("Enemy", hp: 160, attack: 1, speed: 1, DamageType.Water, "splash");
        enemy.Attributes.HP = 20;
        var rules = new ScriptableRules().Deterministic();

        var events = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("poison-powder", "leech-seed"),
            new ScriptedInput("splash"),
            faintStopsResidual ? rules.FaintStopsResidual() : rules
        );

        Assert.False(enemy.IsAlive());
        var drain = events.Of<LeechSeedDamage>().SingleOrDefault();
        Assert.Equal(
            !faintStopsResidual,
            drain is { DrainedName: "Enemy", Damage: 10, HpAfter: 0 }
        );
        Assert.Equal(faintStopsResidual ? 100 : 110, player.Attributes.HP);
    }

    // pokered's KO exit reads only the foe's HP (core.asm:3238-3242).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AUserFelledByItsOwnRecoil_StillTakesItsPoisonTick(bool faintStopsResidual)
    {
        var player = Mon("Player", hp: 160, attack: 100, speed: 200, moveNames: "take-down");
        player.Attributes.HP = 1;
        var enemy = Mon("Enemy", hp: 900, attack: 1, speed: 1, moveNames: "splash");
        var rules = new ScriptableRules().Deterministic();

        var events = await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("take-down"),
            new ScriptedInput("splash"),
            faintStopsResidual ? rules.FaintStopsResidual() : rules,
            playerEntryStatus: Poisoned
        );

        Assert.False(player.IsAlive());
        Assert.True(enemy.IsAlive());
        var tick = events.Of<StatusDamage>().SingleOrDefault();
        Assert.Equal(!faintStopsResidual, tick is { TargetName: "Player", HpAfter: 0 });
        Assert.DoesNotContain(events.Of<MoveUsed>(), m => m.AttackerName == "Enemy");
    }
}
