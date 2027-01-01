using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Tests.TestSupport;

/// <summary>
/// Deterministic <see cref="IBattleInput"/> driven by a script of move <i>names</i>. One entry is
/// consumed per <see cref="ChooseMoveAsync"/> call (Battle only consults the input on a free-choice
/// turn — lock-in continuations bypass it), so the script lists only the turns the side actually
/// chooses. When the script runs out it repeats the last entry (so "spam move X" is a single entry).
/// Throws if a scripted move isn't in the creature's moveset — a loud failure beats silently picking
/// something else and masking a bug.
/// </summary>
public sealed class ScriptedInput(params string[] moveNames) : IBattleInput
{
    private readonly Queue<string> _script = new(moveNames);
    private string? _last;
    private int? _forgetSlot;
    private bool _acceptRecovery = true;
    private int _rewardPick;
    private bool _teachTargetScripted;
    private int? _teachTargetSlot;

    /// <summary>
    /// The fixed answer to a level-up replace-move prompt: a slot index (0–3) to forget, or <c>null</c> to
    /// decline (the default — same as the interface default, so an un-configured input never learns on a
    /// full moveset). Returned by <see cref="ChooseMoveToForgetAsync"/>.
    /// </summary>
    public ScriptedInput ForgetsSlot(int? slot)
    {
        _forgetSlot = slot;
        return this;
    }

    // Per free-choice turn: a party index to SWITCH to, or null to FIGHT (draw that turn's move from the move
    // script). When this plan is exhausted every turn is FIGHT, so a bare ScriptedInput never switches.
    private readonly Queue<int?> _turnPlan = new();

    /// <summary>Scripts the whole-turn choice for the coming free-choice turns: an index to voluntarily SWITCH to,
    /// or <c>null</c> to FIGHT (drawing that turn's move from the move script). A SWITCH turn does not consume a
    /// move-script entry. Used to drive the voluntary in-battle switch through <see cref="ChooseTurnActionAsync"/>.</summary>
    public ScriptedInput TurnPlan(params int?[] plan)
    {
        foreach (var p in plan)
            _turnPlan.Enqueue(p);
        return this;
    }

    private readonly Dictionary<int, Item> _itemTurns = [];

    /// <summary>Uses <paramref name="item"/> on that turn instead of a move; the turn consumes no script entry.</summary>
    public ScriptedInput UsesItemOnTurn(int turn, Item item)
    {
        _itemTurns[turn] = item;
        return this;
    }

    private readonly Queue<Item> _itemsNext = new();

    /// <summary>Uses <paramref name="item"/> at the next turn choice, once; safe across a run's battles.</summary>
    public ScriptedInput UsesItemNext(Item item)
    {
        _itemsNext.Enqueue(item);
        return this;
    }

    /// <summary>A <see cref="UsesItemNext"/> or <see cref="UsesItemOnTurn"/> item first, then the <see cref="TurnPlan"/>, else FIGHT (Struggle when out of PP).</summary>
    public async Task<TurnChoice> ChooseTurnActionAsync(TurnContext context)
    {
        if (_itemsNext.TryDequeue(out var next))
            return new ItemTurnChoice(next);
        if (_itemTurns.TryGetValue(context.TurnNumber, out var item))
            return new ItemTurnChoice(item);
        if (_turnPlan.Count > 0 && _turnPlan.Dequeue() is int switchIndex)
            return new SwitchTurnChoice(switchIndex);
        if (!context.Attacker.CanSelectAnyMove(context.Rules))
            return StruggleTurnChoice.Instance;
        return new MoveTurnChoice(await ChooseMoveAsync(context));
    }

    public Task<PokemonAttack> ChooseMoveAsync(TurnContext context)
    {
        string name = _script.Count > 0 ? _script.Dequeue() : _last ?? "";
        _last = name;

        var move =
            context.Attacker.MoveSet.FirstOrDefault(m => m.Base.Name == name)
            ?? throw new InvalidOperationException(
                $"ScriptedInput: '{context.Attacker.Name}' has no move named '{name}' "
                    + $"(moveset: {string.Join(", ", context.Attacker.MoveSet.Select(m => m.Base.Name))})."
            );
        return Task.FromResult(move);
    }

    public Task<int?> ChooseMoveToForgetAsync(MoveReplacementContext context) =>
        Task.FromResult(_forgetSlot);

    /// <summary>
    /// The fixed answer to a move-teach target picker: a party slot index (any value, including a NOT-ABLE or
    /// out-of-range one — <c>RewardResolution</c> must tolerate a bad pick), or <c>null</c> to decline. Unset by
    /// default, in which case <see cref="ChooseMoveTeachTargetAsync"/> falls back to the interface default
    /// (auto-pick the first able slot) so an un-configured input never blocks. Returned by
    /// <see cref="ChooseMoveTeachTargetAsync"/>.
    /// </summary>
    public ScriptedInput TeachesSlot(int? slot)
    {
        _teachTargetScripted = true;
        _teachTargetSlot = slot;
        return this;
    }

    private bool _stoneTargetScripted;
    private int? _stoneTargetSlot;

    /// <summary>Which slot a picked stone evolves (null = decline); unscripted, the first able slot.</summary>
    public ScriptedInput UsesStoneOnSlot(int? slot)
    {
        _stoneTargetScripted = true;
        _stoneTargetSlot = slot;
        return this;
    }

    public Task<int?> ChooseStoneTargetAsync(StoneTargetContext context)
    {
        if (_stoneTargetScripted)
            return Task.FromResult(_stoneTargetSlot);
        int able = context.AbleBySlot.ToList().IndexOf(true);
        return Task.FromResult<int?>(able < 0 ? null : able);
    }

    public Task<int?> ChooseMoveTeachTargetAsync(MoveTeachTargetContext context)
    {
        if (_teachTargetScripted)
            return Task.FromResult(_teachTargetSlot);

        for (int i = 0; i < context.AbleBySlot.Count; i++)
            if (context.AbleBySlot[i])
                return Task.FromResult<int?>(i);
        return Task.FromResult<int?>(null);
    }

    /// <summary>Makes this input skip the between-encounter Poké Center recovery (default is to accept, same as
    /// the interface default). Returned by <see cref="ConfirmRecoveryAsync"/>.</summary>
    public ScriptedInput DeclinesRecovery()
    {
        _acceptRecovery = false;
        return this;
    }

    public Task<bool> ConfirmRecoveryAsync(RecoveryContext context) =>
        Task.FromResult(_acceptRecovery);

    /// <summary>Sets which reward-choice option this input picks (the index returned by
    /// <see cref="ChooseRewardAsync"/>); default 0 (the first option). An out-of-range pick is clamped to the
    /// first option by the run loop, so a test can safely over-shoot.</summary>
    public ScriptedInput PicksReward(int index)
    {
        _rewardPick = index;
        return this;
    }

    /// <summary>Reward-choice offers this input has received, in order — lets a test prove a reward-earning node
    /// actually offered a pick-one-of-N (and inspect the options presented).</summary>
    public List<RewardChoiceContext> RewardChoicesOffered { get; } = [];

    public Task<int> ChooseRewardAsync(RewardChoiceContext context)
    {
        RewardChoicesOffered.Add(context);
        return Task.FromResult(_rewardPick);
    }

    private readonly Queue<ShopAction> _shopScript = new();

    /// <summary>Scripts a shop visit: buy each of these stock indices in order, then leave. When the script is
    /// exhausted the input leaves (so a visit always terminates — a bare unscripted shop just leaves at once,
    /// same as the interface default). Returned by <see cref="ChooseShopActionAsync"/>.</summary>
    public ScriptedInput BuysThenLeaves(params int[] indices)
    {
        foreach (var i in indices)
            _shopScript.Enqueue(new BuyShopItem(i));
        return this;
    }

    /// <summary>Shop stock offers this input has been asked to act on, in order — lets a test inspect the stock
    /// and the live balance presented at each buy/leave step (one entry per prompt, so a two-buy visit records
    /// three: after entry, after buy 1, after buy 2).</summary>
    public List<ShopContext> ShopContextsSeen { get; } = [];

    public Task<ShopAction> ChooseShopActionAsync(ShopContext context)
    {
        ShopContextsSeen.Add(context);
        return Task.FromResult(
            _shopScript.Count > 0 ? _shopScript.Dequeue() : (ShopAction)LeaveShop.Instance
        );
    }

    private AcquisitionDecision _acquisitionDecision = AcquisitionDecision.Decline;

    /// <summary>Makes this input accept an acquisition offer into an open party slot (default is to decline, same
    /// as the interface default), optionally naming the creature (Creature Naming Stage B). Returned by
    /// <see cref="ChooseAcquisitionAsync"/>.</summary>
    public ScriptedInput AcceptsAcquisition(string? nickname = null)
    {
        _acquisitionDecision = AcquisitionDecision.Add(nickname);
        return this;
    }

    /// <summary>Makes this input accept an acquisition by swapping out the member at <paramref name="slot"/> (the
    /// full-party path), optionally naming the creature (Creature Naming Stage B). Returned by
    /// <see cref="ChooseAcquisitionAsync"/>.</summary>
    public ScriptedInput AcceptsAcquisitionReplacing(int slot, string? nickname = null)
    {
        _acquisitionDecision = AcquisitionDecision.Replace(slot, nickname);
        return this;
    }

    /// <summary>Makes this input send an offered creature to the PC.</summary>
    public ScriptedInput SendsAcquisitionToPc(string? nickname = null)
    {
        _acquisitionDecision = AcquisitionDecision.ToPc(nickname);
        return this;
    }

    private readonly Queue<Func<StorageContext, StorageAction>> _pcScript = new();

    /// <summary>Scripts the PC, one entry per prompt; it closes when the script runs out.</summary>
    public ScriptedInput UsesPc(params Func<StorageContext, StorageAction>[] moves)
    {
        foreach (var move in moves)
            _pcScript.Enqueue(move);
        return this;
    }

    public Task<StorageAction> ChooseStorageActionAsync(StorageContext context) =>
        Task.FromResult(_pcScript.TryDequeue(out var move) ? move(context) : CloseStorage.Instance);

    /// <summary>Acquisition offers this input has received, in order — lets a test prove a themed draft actually
    /// fired (and inspect the offered creature + the party snapshot presented).</summary>
    public List<AcquisitionContext> AcquisitionsOffered { get; } = [];

    public Task<AcquisitionDecision> ChooseAcquisitionAsync(AcquisitionContext context)
    {
        AcquisitionsOffered.Add(context);
        return Task.FromResult(_acquisitionDecision);
    }

    private int? _leadPick;

    /// <summary>Makes this input pick the party member at <paramref name="index"/> as the next biome's lead (the
    /// default keeps the current lead, same as the interface default). Returned by <see cref="ChooseLeadAsync"/>.</summary>
    public ScriptedInput PicksLead(int index)
    {
        _leadPick = index;
        return this;
    }

    /// <summary>Lead-choice offers this input has received, in order — lets a test prove the between-biome lead
    /// choice fired (and inspect the roster presented).</summary>
    public List<LeadChoiceContext> LeadChoicesOffered { get; } = [];

    public Task<int> ChooseLeadAsync(LeadChoiceContext context)
    {
        LeadChoicesOffered.Add(context);
        return Task.FromResult(_leadPick ?? context.Party.LeadIndex);
    }

    private int? _switchInPick;

    /// <summary>Makes this input send in the party member at <paramref name="index"/> on a forced faint-switch
    /// (the default falls back to the interface default — the first live member). An out-of-range / fainted pick
    /// is corrected to the first live member by <see cref="Battle"/>, so a test can safely over-shoot.</summary>
    public ScriptedInput PicksSwitchIn(int index)
    {
        _switchInPick = index;
        return this;
    }

    /// <summary>Forced faint-switch prompts this input has received, in order — lets a test prove the switch was
    /// offered (and inspect the roster + the fainted member presented).</summary>
    public List<SwitchInContext> SwitchInsOffered { get; } = [];

    public Task<int> ChooseSwitchInAsync(SwitchInContext context)
    {
        SwitchInsOffered.Add(context);
        // Fall back to the interface default (first live member) when the test didn't pin a pick.
        if (_switchInPick is int pick)
            return Task.FromResult(pick);
        for (int i = 0; i < context.Party.Count; i++)
            if (context.Party.Members[i].IsAlive())
                return Task.FromResult(i);
        return Task.FromResult(context.Party.LeadIndex);
    }

    private readonly Queue<int> _mimicPicks = new();

    /// <summary>The answers to this side's Mimic prompts, in order; exhausted, it takes the interface default (0).</summary>
    public ScriptedInput PicksMimic(params int[] indices)
    {
        foreach (var i in indices)
            _mimicPicks.Enqueue(i);
        return this;
    }

    /// <summary>Mimic prompts this input has received, in order.</summary>
    public List<MimicChoiceContext> MimicChoicesOffered { get; } = [];

    public Task<int> ChooseMimicMoveAsync(MimicChoiceContext context)
    {
        MimicChoicesOffered.Add(context);
        return Task.FromResult(_mimicPicks.Count > 0 ? _mimicPicks.Dequeue() : 0);
    }
}

/// <summary>
/// A fully configurable <see cref="IBattleRules"/> double for interaction tests: every roll defaults
/// to real Gen 1 behaviour, and a fluent setter pins just the ones a test needs to control. Combine
/// with a seeded RNG on the <see cref="BattleScenario"/> for full determinism. The common baseline —
/// always hit, no crit, no damage variance — is one call (<see cref="Deterministic"/>).
/// </summary>
public sealed class ScriptableRules : DelegatingBattleRules
{
    /// <summary>Forwards an optional seeded RNG to the base, so this double's unpinned rolls (anything not
    /// overridden below) draw reproducibly from that seed instead of the global RNG.</summary>
    public ScriptableRules(IRandomSource? rng = null)
        : base(rng) { }

    private bool _alwaysHit;
    private bool _noCrit;
    private bool _alwaysCrit;
    private bool _noVariance;
    private bool _forceSecondary;
    private int? _sleepTurns;
    private int? _confusionTurns;
    private int? _rampageTurns;
    private int? _bideTurns;
    private int? _bindingTurns;
    private int? _disableTurns;
    private int? _multiHitCount;
    private bool? _statDownHandicapFails;
    private bool? _fleeEndsTurn;

    /// <summary>Always hit, never crit, no damage variance — the usual deterministic-damage baseline.</summary>
    public ScriptableRules Deterministic()
    {
        _alwaysHit = true;
        _noCrit = true;
        _noVariance = true;
        return this;
    }

    public ScriptableRules AlwaysHit()
    {
        _alwaysHit = true;
        return this;
    }

    public ScriptableRules NoCrit()
    {
        _noCrit = true;
        return this;
    }

    public ScriptableRules AlwaysCrit()
    {
        _alwaysCrit = true;
        return this;
    }

    public ScriptableRules NoVariance()
    {
        _noVariance = true;
        return this;
    }

    /// <summary>Force every secondary effect (status/stat-drop/flinch chance) to land.</summary>
    public ScriptableRules ForceSecondary()
    {
        _forceSecondary = true;
        return this;
    }

    public ScriptableRules SleepTurns(int n)
    {
        _sleepTurns = n;
        return this;
    }

    public ScriptableRules ConfusionTurns(int n)
    {
        _confusionTurns = n;
        return this;
    }

    public ScriptableRules RampageTurns(int n)
    {
        _rampageTurns = n;
        return this;
    }

    public ScriptableRules BideTurns(int n)
    {
        _bideTurns = n;
        return this;
    }

    public ScriptableRules BindingTurns(int n)
    {
        _bindingTurns = n;
        return this;
    }

    public ScriptableRules DisableTurns(int n)
    {
        _disableTurns = n;
        return this;
    }

    public ScriptableRules MultiHits(int n)
    {
        _multiHitCount = n;
        return this;
    }

    /// <summary>Forces the AI stat-down handicap roll; who takes the roll stays the rules' own call.</summary>
    public ScriptableRules StatDownHandicap(bool fails)
    {
        _statDownHandicapFails = fails;
        return this;
    }

    /// <summary>Overrides whether a flee ends the turn at once, for paths another generation can reach.</summary>
    public ScriptableRules FleeEndsTurn(bool ends)
    {
        _fleeEndsTurn = ends;
        return this;
    }

    public override bool FleeEndsTurnImmediately => _fleeEndsTurn ?? base.FleeEndsTurnImmediately;

    private bool? _trapBlocksSwitch;

    /// <summary>Holds a trapped creature in place, as a generation that forbids the switch would.</summary>
    public ScriptableRules BlocksTrappedSwitch()
    {
        _trapBlocksSwitch = true;
        return this;
    }

    public override bool TrapBlocksSwitch => _trapBlocksSwitch ?? base.TrapBlocksSwitch;

    private bool _trapCountsBetweenTurns;

    /// <summary>Counts a binder's trap down only at turn end, even on an item turn.</summary>
    public ScriptableRules TrapCountsDownAtTurnEndOnly()
    {
        _trapCountsBetweenTurns = true;
        return this;
    }

    public override TrapCountdown TrapCountdown =>
        _trapCountsBetweenTurns ? TrapCountdown.BetweenTurns : base.TrapCountdown;

    private bool _foeChoosesFirst;

    /// <summary>Runs the player's switch or item after the foe has chosen its move.</summary>
    public ScriptableRules FoeChoosesBeforeTheMenuAction()
    {
        _foeChoosesFirst = true;
        return this;
    }

    public override MenuActionTiming MenuActionTiming =>
        _foeChoosesFirst ? MenuActionTiming.AfterFoeChoice : base.MenuActionTiming;

    private bool _residualAtTurnEnd;

    /// <summary>Runs both sides' residuals after both actions, as a generation with an end-of-turn phase would.</summary>
    public ScriptableRules ResidualAtTurnEnd()
    {
        _residualAtTurnEnd = true;
        return this;
    }

    public override bool ResidualFollowsOwnAction =>
        !_residualAtTurnEnd && base.ResidualFollowsOwnAction;

    private ReplacementEntry? _replacementEntry;

    public ScriptableRules ReplacementEnters(ReplacementEntry entry)
    {
        _replacementEntry = entry;
        return this;
    }

    public override ReplacementEntry ReplacementEntry => _replacementEntry ?? base.ReplacementEntry;

    private bool _faintKeepsStatus;

    public ScriptableRules FaintKeepsStatus(bool keeps = true)
    {
        _faintKeepsStatus = keeps;
        return this;
    }

    public override bool FaintClearsStatus => !_faintKeepsStatus && base.FaintClearsStatus;

    private bool _skippedLevelsTeach;

    public ScriptableRules SkippedLevelsTeach(bool teach = true)
    {
        _skippedLevelsTeach = teach;
        return this;
    }

    public override bool SkippedLevelsTeachMoves =>
        _skippedLevelsTeach || base.SkippedLevelsTeachMoves;

    private bool _selectsWhileIdle;

    /// <summary>A creature that is asleep, recharging or held by a trap still selects the move it picks.</summary>
    public ScriptableRules SelectsWhileUnableToAct()
    {
        _selectsWhileIdle = true;
        return this;
    }

    public override bool SkipsMoveSelection(Creature creature) =>
        !_selectsWhileIdle && base.SkipsMoveSelection(creature);

    public override bool TrapSkipsMoveMenu => !_selectsWhileIdle && base.TrapSkipsMoveMenu;

    private bool _menuSlotFirst;

    /// <summary>Puts the player's switch or item slot first, ignoring its last selected move and Speed.</summary>
    public ScriptableRules MenuSlotGoesFirst()
    {
        _menuSlotFirst = true;
        return this;
    }

    public override bool PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng) =>
        base.PlayerActsFirst(player, foe, rng) || (_menuSlotFirst && player.SpentInMenu);

    private bool _faintStopsResidual;

    /// <summary>Stops a creature's residual ticks once it has fainted, checked before and between them.</summary>
    public ScriptableRules FaintStopsResidual()
    {
        _faintStopsResidual = true;
        return this;
    }

    public override bool ResidualChecksFaintOnlyAtEnd =>
        !_faintStopsResidual && base.ResidualChecksFaintOnlyAtEnd;

    private bool _flatLeechSeed;

    /// <summary>Drains a flat Leech Seed amount even from a badly poisoned creature.</summary>
    public ScriptableRules FlatLeechSeed()
    {
        _flatLeechSeed = true;
        return this;
    }

    public override bool LeechSeedDrainUsesToxicCounter =>
        !_flatLeechSeed && base.LeechSeedDrainUsesToxicCounter;

    private readonly Dictionary<SecondaryEffectKind, bool> _substituteStopsSecondary = new();

    /// <summary>Overrides whether a Substitute up when a damaging move connects stops this kind of secondary.</summary>
    public ScriptableRules SubstituteStopsSecondaryOf(SecondaryEffectKind kind, bool stops)
    {
        _substituteStopsSecondary[kind] = stops;
        return this;
    }

    public override bool SubstituteStopsSecondary(SecondaryEffectKind kind) =>
        _substituteStopsSecondary.TryGetValue(kind, out bool stops)
            ? stops
            : base.SubstituteStopsSecondary(kind);

    private Func<int, int>? _substituteCost;

    /// <summary>Overrides the HP a Substitute costs.</summary>
    public ScriptableRules SubstituteCosts(Func<int, int> cost)
    {
        _substituteCost = cost;
        return this;
    }

    public override int SubstituteCost(int maxHp) =>
        _substituteCost?.Invoke(maxHp) ?? base.SubstituteCost(maxHp);

    private bool? _substituteFailsAtExactCost;

    /// <summary>Overrides whether exactly the cost left fails a Substitute.</summary>
    public ScriptableRules ExactCostFailsSubstitute(bool fails)
    {
        _substituteFailsAtExactCost = fails;
        return this;
    }

    public override bool SubstituteFailsAtExactCost =>
        _substituteFailsAtExactCost ?? base.SubstituteFailsAtExactCost;

    private bool? _decoySurvivesAtZero;

    /// <summary>Overrides whether a decoy struck down to exactly 0 HP still stands.</summary>
    public ScriptableRules DecoySurvivesZero(bool survives)
    {
        _decoySurvivesAtZero = survives;
        return this;
    }

    public override bool DecoySurvivesAtZero => _decoySurvivesAtZero ?? base.DecoySurvivesAtZero;

    private Func<Attack, bool>? _substituteStopsPureMove;

    /// <summary>Overrides whether a Substitute stops a pure status move.</summary>
    public ScriptableRules SubstituteStopsPureMove(Func<Attack, bool> stops)
    {
        _substituteStopsPureMove = stops;
        return this;
    }

    public override bool SubstituteStopsPureStatusMove(Attack move) =>
        _substituteStopsPureMove?.Invoke(move) ?? base.SubstituteStopsPureStatusMove(move);

    private Func<AttackType, ScreenKind?>? _screenFor;

    /// <summary>Overrides which screen guards each damage category.</summary>
    public ScriptableRules ScreensGuard(Func<AttackType, ScreenKind?> screenFor)
    {
        _screenFor = screenFor;
        return this;
    }

    public override ScreenKind? ScreenFor(AttackType category) =>
        _screenFor is null ? base.ScreenFor(category) : _screenFor(category);

    private Func<GuardEffect, GuardDuration>? _guardDuration;

    /// <summary>Overrides how long each guard lasts.</summary>
    public ScriptableRules GuardsLast(Func<GuardEffect, GuardDuration> duration)
    {
        _guardDuration = duration;
        return this;
    }

    public override GuardDuration GuardDuration(GuardEffect effect) =>
        _guardDuration?.Invoke(effect) ?? base.GuardDuration(effect);

    private Func<RageTrigger, Attack, bool>? _rageBuildsOn;

    /// <summary>Overrides which triggers build a raging target's Rage.</summary>
    public ScriptableRules RageBuilds(Func<RageTrigger, Attack, bool> rule)
    {
        _rageBuildsOn = rule;
        return this;
    }

    /// <summary>Stops <paramref name="trigger"/> from building Rage; every other trigger keeps its rule.</summary>
    public ScriptableRules WithholdsRage(RageTrigger trigger)
    {
        _rageBuildsOn = (t, m) => t != trigger && base.RageBuildsOn(t, m);
        return this;
    }

    public override bool RageBuildsOn(RageTrigger trigger, Attack move) =>
        _rageBuildsOn?.Invoke(trigger, move) ?? base.RageBuildsOn(trigger, move);

    private Func<Creature, bool>? _flinchesSurviveTurnEnd;

    /// <summary>Overrides whether both sides' flinches outlast the turn, judged on the player's creature.</summary>
    public ScriptableRules FlinchesSurvive(Func<Creature, bool> rule)
    {
        _flinchesSurviveTurnEnd = rule;
        return this;
    }

    public override bool FlinchesSurviveTurnEnd(Creature player) =>
        _flinchesSurviveTurnEnd?.Invoke(player) ?? base.FlinchesSurviveTurnEnd(player);

    private bool _flinchKeepsRecharge;

    /// <summary>Leaves a pending recharge in place when a flinch lands.</summary>
    public ScriptableRules FlinchKeepsRecharge()
    {
        _flinchKeepsRecharge = true;
        return this;
    }

    public override bool InflictionClearsRecharge(RechargeClearingInfliction infliction) =>
        !(_flinchKeepsRecharge && infliction == RechargeClearingInfliction.Flinch)
        && base.InflictionClearsRecharge(infliction);

    private TwoTurnTurn? _twoTurnPpTurn;

    /// <summary>Overrides which turn of a two-turn move pays its PP.</summary>
    public ScriptableRules TwoTurnPpPaidOn(TwoTurnTurn turn)
    {
        _twoTurnPpTurn = turn;
        return this;
    }

    public override TwoTurnTurn TwoTurnMovePaysPpOn => _twoTurnPpTurn ?? base.TwoTurnMovePaysPpOn;

    private bool? _opponentPaysPp;

    /// <summary>Overrides whether the opponent's moves spend PP.</summary>
    public ScriptableRules OpponentPays(bool pays)
    {
        _opponentPaysPp = pays;
        return this;
    }

    public override bool OpponentPaysPp => _opponentPaysPp ?? base.OpponentPaysPp;

    private HazeStatusCure? _hazeCure;

    /// <summary>Overrides what Haze does to its target's major status.</summary>
    public ScriptableRules HazeCure(HazeStatusCure cure)
    {
        _hazeCure = cure;
        return this;
    }

    public override HazeStatusCure HazeTargetStatusCure => _hazeCure ?? base.HazeTargetStatusCure;

    private bool? _wakingCostsTheTurn;

    /// <summary>Overrides whether a sleeper's waking turn is lost.</summary>
    public ScriptableRules WakingCosts(bool costs)
    {
        _wakingCostsTheTurn = costs;
        return this;
    }

    public override bool WakingCostsTheTurn => _wakingCostsTheTurn ?? base.WakingCostsTheTurn;

    private FireThawTiming? _fireThawTiming;

    /// <summary>Overrides when a thawing Fire hit thaws its target.</summary>
    public ScriptableRules ThawsAt(FireThawTiming timing)
    {
        _fireThawTiming = timing;
        return this;
    }

    public override FireThawTiming FireThawTiming => _fireThawTiming ?? base.FireThawTiming;

    private bool? _thawEndsSideEffect;

    /// <summary>Overrides whether a thaw takes the place of the hit's status side effect.</summary>
    public ScriptableRules ThawEndsSideEffect(bool ends)
    {
        _thawEndsSideEffect = ends;
        return this;
    }

    public override bool ThawEndsTheHitsSideEffect =>
        _thawEndsSideEffect ?? base.ThawEndsTheHitsSideEffect;

    private bool? _statusBlocks;

    /// <summary>Overrides whether a held major status refuses a new one.</summary>
    public ScriptableRules StatusBlocksNewStatus(bool blocks)
    {
        _statusBlocks = blocks;
        return this;
    }

    public override bool StatusedTargetBlocksNewStatus =>
        _statusBlocks ?? base.StatusedTargetBlocksNewStatus;

    private bool? _confusionRerolls;

    /// <summary>Overrides whether a new confusion re-rolls a running one.</summary>
    public ScriptableRules ConfusionRerolls(bool rerolls)
    {
        _confusionRerolls = rerolls;
        return this;
    }

    public override bool RunningConfusionRerolls =>
        _confusionRerolls ?? base.RunningConfusionRerolls;

    private bool? _confusionEndingActs;

    /// <summary>Overrides whether the turn confusion ends on still acts.</summary>
    public ScriptableRules ConfusionEndingActs(bool acts)
    {
        _confusionEndingActs = acts;
        return this;
    }

    public override bool ConfusionEndingTurnActs =>
        _confusionEndingActs ?? base.ConfusionEndingTurnActs;

    private bool _selfHitsWhenConfused;

    /// <summary>Makes every confusion check a self-hit.</summary>
    public ScriptableRules SelfHitsWhenConfused()
    {
        _selfHitsWhenConfused = true;
        return this;
    }

    public override int ConfusionSelfHitPercent =>
        _selfHitsWhenConfused ? 100 : base.ConfusionSelfHitPercent;

    public override int GetHitThreshold(int acc, int accStage, int evaStage) =>
        _alwaysHit ? 256 : base.GetHitThreshold(acc, accStage, evaStage);

    public override double GetCritChance(Creature a, Attack m) =>
        _alwaysCrit ? 1.0
        : _noCrit ? 0.0
        : base.GetCritChance(a, m);

    public override int RollDamageVariance() =>
        _noVariance ? DamageVarianceDivisor : base.RollDamageVariance();

    public override int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) =>
        _forceSecondary ? 100 : base.GetSecondaryEffectChance(m, e);

    public override int RollSleepTurns() => _sleepTurns ?? base.RollSleepTurns();

    public override int RollConfusionTurns() => _confusionTurns ?? base.RollConfusionTurns();

    public override int RollRampageTurns() => _rampageTurns ?? base.RollRampageTurns();

    public override int RollBideTurns() => _bideTurns ?? base.RollBideTurns();

    public override int RollBindingTurns() => _bindingTurns ?? base.RollBindingTurns();

    public override int RollDisableTurns() => _disableTurns ?? base.RollDisableTurns();

    public override int RollMultiHitCount() => _multiHitCount ?? base.RollMultiHitCount();

    /// <summary>How many times the AI stat-down handicap was rolled.</summary>
    public int StatDownHandicapRolls { get; private set; }

    public override bool RollStatDownHandicapFails()
    {
        StatDownHandicapRolls++;
        return _statDownHandicapFails ?? base.RollStatDownHandicapFails();
    }
}

/// <summary>
/// "Run a whole battle with scripted moves and inspect everything that happened." The full-
/// <see cref="Battle"/> analog of <see cref="MoveScenario"/>: set up both creatures, script each
/// side's move sequence by name, pin the rules and RNG seed, then <see cref="RunAsync"/> and assert
/// over the recorded event stream and the final creature state. Built for hunting bugs in mechanic
/// interactions across turns.
/// </summary>
public sealed class BattleScenario
{
    private Creature _player = TestCreatures.Make("Player");
    private Creature _enemy = TestCreatures.Make("Enemy");
    private string[] _playerScript = [];
    private string[] _enemyScript = [];
    private IBattleRules? _rules; // null → default rules sharing the run's seed (built in RunAsync)
    private int _seed;
    private int? _playerForgetSlot;
    private int?[] _playerTurnPlan = []; // per free-choice turn: an index to SWITCH to, or null to FIGHT
    private bool _escapable = true; // wild battle by default; false = the Elite/Boss trainer analog
    private bool _trainerBattle; // the foe is trainer-owned (the XP trainer boost)
    private Party? _playerParty; // party-aware battle (forced switch-in + innate Exp-Share) when set
    private RunRules? _runRules; // roguelite run-tuning (XP curve, bench Exp-Share) when set
    private IRandomSource? _battleRng; // null → SeededRandomSource(_seed)

    public BattleScenario Player(Creature c)
    {
        _player = c;
        return this;
    }

    /// <summary>Runs the battle party-aware: enables forced switch-on-faint and the innate party Exp-Share. Sets
    /// the active player to the party's lead (the constructor requires <c>player</c> to be that lead).</summary>
    public BattleScenario Party(Party party)
    {
        _playerParty = party;
        _player = party.Lead;
        return this;
    }

    /// <summary>Roguelite run-tuning applied on top of the Gen-1 seam (XP curve + <c>BenchXpShare</c>). Null (the
    /// default) leaves pure Gen-1 pacing and no Exp-Share.</summary>
    public BattleScenario RunRules(RunRules runRules)
    {
        _runRules = runRules;
        return this;
    }

    /// <summary>The player's answer to a level-up replace-move prompt: slot 0–3 to forget, or null to decline
    /// (the default). Lets a flow test drive the full-moveset learn path deterministically.</summary>
    public BattleScenario PlayerForgetsSlot(int? slot)
    {
        _playerForgetSlot = slot;
        return this;
    }

    /// <summary>The player's whole-turn plan for the coming free-choice turns: a party index to voluntarily
    /// SWITCH to, or null to FIGHT (drawing that turn's move from <see cref="PlayerUses"/>). Exhausted plan ⇒
    /// every remaining turn is FIGHT, so an unset plan never switches. Requires a <see cref="Party"/>.</summary>
    public BattleScenario PlayerTurnPlan(params int?[] plan)
    {
        _playerTurnPlan = plan;
        return this;
    }

    public BattleScenario Enemy(Creature c)
    {
        _enemy = c;
        return this;
    }

    /// <summary>The move names the player chooses, one per free-choice turn (last repeats).</summary>
    public BattleScenario PlayerUses(params string[] moveNames)
    {
        _playerScript = moveNames;
        return this;
    }

    /// <summary>The move names the enemy chooses, one per free-choice turn (last repeats).</summary>
    public BattleScenario EnemyUses(params string[] moveNames)
    {
        _enemyScript = moveNames;
        return this;
    }

    public BattleScenario Rules(IBattleRules rules)
    {
        _rules = rules;
        return this;
    }

    public BattleScenario Seed(int seed)
    {
        _seed = seed;
        return this;
    }

    /// <summary>The battle's own draws (turn order, accuracy, Psywave) from a fixed source instead of the seed.</summary>
    public BattleScenario BattleRng(IRandomSource rng)
    {
        _battleRng = rng;
        return this;
    }

    /// <summary>Whether the battle can be fled — Roar/Whirlwind (ForceFlee) end an escapable wild battle but
    /// fail in a non-escapable one (the Elite/Boss trainer analog). Defaults to true (a plain wild battle).</summary>
    public BattleScenario Escapable(bool escapable)
    {
        _escapable = escapable;
        return this;
    }

    public BattleScenario TrainerBattle(bool trainerBattle)
    {
        _trainerBattle = trainerBattle;
        return this;
    }

    public async Task<BattleScenarioResult> RunAsync()
    {
        var emitter = new RecordingEmitter();
        // Both the battle and (unless a test overrides them) its rules draw from a seeded source, so EVERY
        // roll — including the rules' unpinned Roll* draws — is reproducible from the seed, not only the ones a
        // test explicitly pins. The default rules get their own SeededRandomSource(_seed) rather than sharing
        // the battle's instance, so the battle's own seeded draw order (tie-break, accuracy, crit) is identical
        // to before this wiring and existing seeded scenarios don't shift.
        var rules = _rules ?? new ScriptableRules(new SeededRandomSource(_seed)).Deterministic();
        var battle = new Battle(
            _player,
            _enemy,
            Gen1TypeChart.Instance,
            new ScriptedInput(_playerScript)
                .ForgetsSlot(_playerForgetSlot)
                .TurnPlan(_playerTurnPlan),
            new ScriptedInput(_enemyScript),
            new BattleOptions
            {
                Rules = rules,
                Emitter = emitter,
                Rng = _battleRng ?? new SeededRandomSource(_seed),
                Escapable = _escapable,
                TrainerBattle = _trainerBattle,
                RunRules = _runRules,
                PlayerParty = _playerParty,
            }
        );
        await battle.StartFightAsync();
        return new BattleScenarioResult(emitter, _player, _enemy);
    }
}

/// <summary>Outcome of a <see cref="BattleScenario"/>: the recorded events plus both creatures.</summary>
public sealed record BattleScenarioResult(RecordingEmitter Emitter, Creature Player, Creature Enemy)
{
    public IReadOnlyList<BattleEvent> Events => Emitter.Events;

    public bool Has<T>()
        where T : BattleEvent => Emitter.Of<T>().Any();

    public IReadOnlyList<T> All<T>()
        where T : BattleEvent => Emitter.Of<T>().ToList();

    public T? First<T>()
        where T : BattleEvent => Emitter.Of<T>().FirstOrDefault();

    public int Count<T>()
        where T : BattleEvent => Emitter.Of<T>().Count();

    /// <summary>Every damage dealt to the named creature, in order.</summary>
    public IReadOnlyList<DamageDealt> DamageTo(string creatureName) =>
        Emitter.Of<DamageDealt>().Where(d => d.TargetName == creatureName).ToList();

    public string Winner => Emitter.Of<BattleEnded>().LastOrDefault()?.WinnerName ?? "";
}
