using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Items;

namespace creaturegame.Web.Battle;

public sealed class SignalRInput : IBattleInput
{
    // One pending turn choice — the player picks either a move (FIGHT) or a bag item (ITEM); both
    // complete this same TCS, so the battle loop blocks on a single handshake per turn.
    private volatile TaskCompletionSource<TurnRequest>? _turnTcs;
    private volatile TaskCompletionSource<int?>? _forgetTcs;
    private volatile TaskCompletionSource<bool>? _recoveryTcs;
    private volatile TaskCompletionSource<bool>? _evolutionTcs;
    private volatile TaskCompletionSource<string>? _biomeTcs;
    private volatile TaskCompletionSource<int>? _rewardChoiceTcs;
    private volatile TaskCompletionSource<int?>? _moveTeachTargetTcs;
    private volatile TaskCompletionSource<int?>? _stoneTargetTcs;

    // The shop is the one iterative prompt (buy, buy, …, leave), so unlike the one-shot handshakes its answers
    // can arrive in the gap between one ChooseShopActionAsync completing and the next starting. Those park in a
    // backlog instead of being dropped — see SetShopAction. All three fields share _shopLock.
    private readonly object _shopLock = new();
    private readonly Queue<ShopAction> _shopBacklog = new();
    private volatile TaskCompletionSource<ShopAction>? _shopTcs;
    private bool _shopOpen;
    private volatile TaskCompletionSource<AcquisitionDecision>? _acquisitionTcs;
    private volatile TaskCompletionSource<int>? _leadTcs;
    private volatile TaskCompletionSource<int>? _switchInTcs;
    private volatile TaskCompletionSource<int>? _mimicTcs;
    private volatile bool _cancelled;

    /// <summary>Raised on the run thread once the run has consumed a prompt's answer, never from the hub's
    /// <c>Set*</c> (RECONNECT_RESILIENCE.md R1d-a).</summary>
    public Action? PromptAnswered { get; set; }

    // The raw request the hub completes the turn handshake with, mapped to a TurnChoice below.
    private abstract record TurnRequest;

    private sealed record MoveRequest(int Index) : TurnRequest;

    private sealed record ItemRequest(Item Item, int? TargetMoveSlot, int? TargetPartySlot)
        : TurnRequest;

    private sealed record SwitchRequest(int Index) : TurnRequest;

    /// <summary>
    /// The player's whole-turn choice: FIGHT (a move) or ITEM (a bag item). Overrides the default
    /// (move-only) so the interactive player can use the bag; the hub completes the handshake via
    /// <see cref="SetChoice"/> or <see cref="SetItemChoice"/>.
    /// </summary>
    public async Task<TurnChoice> ChooseTurnActionAsync(TurnContext context)
    {
        // Disconnect may land while it's the enemy's turn (no pending TCS); the flag makes the *next*
        // player turn throw immediately instead of hanging.
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<TurnRequest>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _turnTcs = tcs;
        var request = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _turnTcs = null;

        // Gen 1 keeps the whole menu open out of PP: BAG and SWITCH are honoured even when no move is selectable
        // (out of PP the client's FIGHT button sends a MoveRequest without opening the move list). Struggle is
        // therefore a consequence of *choosing FIGHT* with nothing usable — never auto-resolved before the
        // player chooses. The out-of-PP guard is scoped to MoveRequest for exactly that reason: a catch-all
        // `_ when !CanSelectAnyMove` above these arms would swallow every future request type into Struggle.
        return request switch
        {
            ItemRequest item => new ItemTurnChoice(
                item.Item,
                item.TargetMoveSlot,
                item.TargetPartySlot
            ),
            SwitchRequest sw => new SwitchTurnChoice(sw.Index),
            // FIGHT with no selectable move → Struggle; otherwise the chosen move.
            MoveRequest when !context.Attacker.CanSelectAnyMove(context.Rules) =>
                StruggleTurnChoice.Instance,
            MoveRequest move => new MoveTurnChoice(ResolveMove(context, move.Index)),
            // Unknown request type. The out-of-PP net stays LAST so it can never shadow a real arm: ResolveMove
            // throws when nothing is selectable, so this is what keeps an unrecognised request from blowing up
            // the turn at 0 PP.
            _ when !context.Attacker.CanSelectAnyMove(context.Rules) => StruggleTurnChoice.Instance,
            _ => new MoveTurnChoice(ResolveMove(context, -1)),
        };
    }

    // FIGHT only — kept so the interface contract holds; never returns an item to a move-only caller.
    public async Task<PokemonAttack> ChooseMoveAsync(TurnContext context)
    {
        var choice = await ChooseTurnActionAsync(context);
        return choice is MoveTurnChoice m ? m.Move : ResolveMove(context, -1);
    }

    private static PokemonAttack ResolveMove(TurnContext context, int index)
    {
        var moves = context.Attacker.MoveSet;
        if (
            index >= 0
            && index < moves.Count
            && context.Attacker.CanSelect(moves[index], context.Rules)
        )
            return moves[index];

        return moves.FirstOrDefault(m => context.Attacker.CanSelect(m, context.Rules))
            ?? throw new InvalidOperationException($"{context.Attacker.Name}: no moves available");
    }

    public void SetChoice(int index)
    {
        var tcs = _turnTcs;
        tcs?.TrySetResult(new MoveRequest(index));
    }

    /// <summary>Completes the turn handshake with a bag-item choice; routed from <c>BattleHub.UseItem</c>.</summary>
    public void SetItemChoice(Item item, int? targetMoveSlot, int? targetPartySlot = null)
    {
        var tcs = _turnTcs;
        tcs?.TrySetResult(new ItemRequest(item, targetMoveSlot, targetPartySlot));
    }

    /// <summary>Completes the turn handshake with a voluntary SWITCH to the party member at <paramref name="index"/>
    /// (the in-battle switch — In-Combat Switching). Routed from <c>BattleHub.ChooseSwitch</c>. The engine's
    /// <c>Battle.CanSwitchTo</c> validates the pick (in range / alive / not the active member / not trapped) and
    /// falls back to FIGHT on an illegal one, so a stale request never strands the turn.</summary>
    public void SetSwitchChoice(int index)
    {
        var tcs = _turnTcs;
        tcs?.TrySetResult(new SwitchRequest(index));
    }

    /// <summary>
    /// Awaits the player's level-up replace-move decision: the slot index (0–3) to forget, or <c>null</c> to
    /// decline. Mirrors <see cref="ChooseMoveAsync"/>'s TCS handshake (the hub's <c>ForgetMove</c> completes it
    /// via <see cref="SetForgetChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather
    /// than hang the loop on the prompt.
    /// </summary>
    public async Task<int?> ChooseMoveToForgetAsync(MoveReplacementContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int?>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _forgetTcs = tcs;
        var slot = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _forgetTcs = null;
        PromptAnswered?.Invoke();
        return slot;
    }

    public void SetForgetChoice(int? slot)
    {
        var tcs = _forgetTcs;
        tcs?.TrySetResult(slot);
    }

    /// <summary>
    /// Awaits the player's between-encounter Poké Center decision: <c>true</c> to heal, <c>false</c> to skip.
    /// Same TCS handshake as the other prompts (the hub's <c>RespondRecovery</c> completes it via
    /// <see cref="SetRecoveryChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather
    /// than hang the run on the prompt.
    /// </summary>
    public async Task<bool> ConfirmRecoveryAsync(RecoveryContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _recoveryTcs = tcs;
        var accept = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _recoveryTcs = null;
        PromptAnswered?.Invoke();
        return accept;
    }

    public void SetRecoveryChoice(bool accept)
    {
        var tcs = _recoveryTcs;
        tcs?.TrySetResult(accept);
    }

    /// <summary>
    /// Awaits the player's evolution allow/cancel decision: <c>true</c> to evolve, <c>false</c> to cancel.
    /// Same TCS handshake as the other prompts (the hub's <c>RespondEvolution</c> completes it via
    /// <see cref="SetEvolutionChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather
    /// than hang the run on the prompt.
    /// </summary>
    public async Task<bool> ConfirmEvolutionAsync(EvolutionPromptContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _evolutionTcs = tcs;
        var allow = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _evolutionTcs = null;
        PromptAnswered?.Invoke();
        return allow;
    }

    public void SetEvolutionChoice(bool allow)
    {
        var tcs = _evolutionTcs;
        tcs?.TrySetResult(allow);
    }

    /// <summary>
    /// Awaits the player's route choice on the map screen: the <see cref="BiomeDefinition.Id"/> of the biome to
    /// enter next. Same TCS handshake as the other prompts (the hub's <c>ChooseBiome</c> completes it via
    /// <see cref="SetBiomeChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather than
    /// hang the run on the map. An unknown / stale id is tolerated downstream — the run loop's
    /// <c>BiomeChoiceEvent</c> falls back to the first offered biome.
    /// </summary>
    public async Task<string> ChooseBiomeAsync(BiomeChoiceContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _biomeTcs = tcs;
        var biomeId = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _biomeTcs = null;
        PromptAnswered?.Invoke();
        return biomeId;
    }

    public void SetBiomeChoice(string biomeId)
    {
        var tcs = _biomeTcs;
        tcs?.TrySetResult(biomeId);
    }

    /// <summary>
    /// Awaits the player's reward-choice pick: the index of the chosen option (an item or the gold bag). Same
    /// TCS handshake as the other prompts (the hub's <c>ChooseReward</c> completes it via
    /// <see cref="SetRewardChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather than
    /// hang the run on the modal. An out-of-range index is tolerated downstream — the run loop's
    /// <c>RewardResolution</c> falls back to the first option.
    /// </summary>
    public async Task<int> ChooseRewardAsync(RewardChoiceContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _rewardChoiceTcs = tcs;
        var index = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _rewardChoiceTcs = null;
        PromptAnswered?.Invoke();
        return index;
    }

    public void SetRewardChoice(int index)
    {
        var tcs = _rewardChoiceTcs;
        tcs?.TrySetResult(index);
    }

    /// <summary>
    /// Awaits the player's move-teach target pick: the party-member slot (an index into
    /// <see cref="MoveTeachTargetContext.Party"/>) to learn the move, or <c>null</c> to decline. Same TCS
    /// handshake as the other prompts (the hub's <c>RespondMoveTeachTarget</c> completes it via
    /// <see cref="SetMoveTeachTargetChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw
    /// rather than hang the run on the picker. An ineligible / out-of-range slot is tolerated downstream — the
    /// run loop's <c>RewardResolution</c> treats it as a no-op decline.
    /// </summary>
    public async Task<int?> ChooseMoveTeachTargetAsync(MoveTeachTargetContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int?>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _moveTeachTargetTcs = tcs;
        var slot = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _moveTeachTargetTcs = null;
        PromptAnswered?.Invoke();
        return slot;
    }

    public void SetMoveTeachTargetChoice(int? slot)
    {
        var tcs = _moveTeachTargetTcs;
        tcs?.TrySetResult(slot);
    }

    /// <summary>Awaits the party slot a stone evolves, or null to decline; same handshake as the other prompts.</summary>
    public async Task<int?> ChooseStoneTargetAsync(StoneTargetContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int?>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _stoneTargetTcs = tcs;
        var slot = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _stoneTargetTcs = null;
        PromptAnswered?.Invoke();
        return slot;
    }

    public void SetStoneTargetChoice(int? slot)
    {
        var tcs = _stoneTargetTcs;
        tcs?.TrySetResult(slot);
    }

    /// <summary>
    /// Awaits the player's next shop choice: buy a stock item or leave. Same TCS handshake as the other prompts
    /// (the hub's <c>BuyShopItem</c>/<c>LeaveShop</c> complete it via <see cref="SetShopAction"/>); the shop node
    /// loops on this, so it is awaited once per buy/leave. The <see cref="_cancelled"/> guard makes a disconnect
    /// throw rather than hang the run in the shop. An out-of-range / unaffordable buy is tolerated downstream —
    /// the run loop's <c>ShopRunEvent</c> treats it as a no-op and re-prompts.
    /// </summary>
    public async Task<ShopAction> ChooseShopActionAsync(ShopContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        TaskCompletionSource<ShopAction> tcs;
        lock (_shopLock)
        {
            _shopOpen = true;
            // An answer that landed between prompts (BUY then LEAVE reaching the server back to back) is served
            // first, in arrival order.
            if (_shopBacklog.TryDequeue(out var queued))
            {
                CloseShopIfLeaving(queued);
                return queued;
            }
            tcs = new TaskCompletionSource<ShopAction>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _shopTcs = tcs;
        }

        var action = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        lock (_shopLock)
        {
            _shopTcs = null;
            CloseShopIfLeaving(action);
        }
        return action;
    }

    // Leaving ends the shop: later answers (a stray click on the closing modal) are dropped, not carried into
    // the NEXT shop's first prompt. Caller holds _shopLock and is on the run thread.
    private void CloseShopIfLeaving(ShopAction action)
    {
        if (action is BuyShopItem)
            return;
        _shopOpen = false;
        _shopBacklog.Clear();
        PromptAnswered?.Invoke();
    }

    /// <summary>Completes the pending shop prompt, or — when the previous answer has already completed it and the
    /// shop loop hasn't re-prompted yet — parks the answer so the loop consumes it next. Dropped only when no
    /// shop is open at all (it ended, or hasn't started).</summary>
    public void SetShopAction(ShopAction action)
    {
        lock (_shopLock)
        {
            // TrySetResult fails when the pending TCS was already completed by the previous answer but its
            // continuation hasn't cleared _shopTcs yet — exactly the gap a back-to-back BUY/LEAVE lands in.
            if (_shopTcs is { } tcs && tcs.TrySetResult(action))
                return;
            if (_shopOpen)
                _shopBacklog.Enqueue(action);
        }
    }

    /// <summary>
    /// Awaits the player's acquisition answer: decline, add, or (full party) add-by-replacing a slot. Same TCS
    /// handshake as the other prompts (the hub's <c>RespondAcquisition</c> completes it via
    /// <see cref="SetAcquisitionDecision"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather
    /// than hang the run on the offer. A decline / unhonourable accept is a no-op downstream — the run loop's
    /// <c>AcquisitionResolution</c> leaves the roster unchanged.
    /// </summary>
    public async Task<AcquisitionDecision> ChooseAcquisitionAsync(AcquisitionContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<AcquisitionDecision>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _acquisitionTcs = tcs;
        var decision = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _acquisitionTcs = null;
        PromptAnswered?.Invoke();
        return decision;
    }

    public void SetAcquisitionDecision(AcquisitionDecision decision)
    {
        var tcs = _acquisitionTcs;
        tcs?.TrySetResult(decision);
    }

    /// <summary>
    /// Awaits the player's between-biome lead pick: the party-member index to lead into the next biome. Same TCS
    /// handshake as the other prompts (the hub's <c>ChooseLead</c> completes it via <see cref="SetLeadChoice"/>);
    /// the <see cref="_cancelled"/> guard makes a disconnect throw rather than hang the run on the prompt. An
    /// out-of-range / unchanged index is tolerated downstream — the run loop's <c>LeadChoiceEvent</c> treats it
    /// as keeping the current lead (a no-op).
    /// </summary>
    public async Task<int> ChooseLeadAsync(LeadChoiceContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _leadTcs = tcs;
        var index = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _leadTcs = null;
        PromptAnswered?.Invoke();
        return index;
    }

    public void SetLeadChoice(int index)
    {
        var tcs = _leadTcs;
        tcs?.TrySetResult(index);
    }

    /// <summary>
    /// Awaits the player's forced faint-switch pick: the party-member index to send in against the same enemy
    /// (Phase 4 Stage 3). Same TCS handshake as the other prompts (the hub's <c>RespondSwitchIn</c> completes it
    /// via <see cref="SetSwitchInChoice"/>); the <see cref="_cancelled"/> guard makes a disconnect throw rather
    /// than hang the battle on the prompt. A stale / out-of-range / fainted index is corrected to the first live
    /// member downstream (<c>Battle</c>), so a malformed pick never sends in a downed creature.
    /// </summary>
    public async Task<int> ChooseSwitchInAsync(SwitchInContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _switchInTcs = tcs;
        var index = await tcs.Task; // throws OperationCanceledException if Cancel() ran
        _switchInTcs = null;
        PromptAnswered?.Invoke();
        return index;
    }

    public void SetSwitchInChoice(int index)
    {
        var tcs = _switchInTcs;
        tcs?.TrySetResult(index);
    }

    /// <summary>Awaits the player's Mimic pick; the hub's <c>RespondMimicChoice</c> completes it.</summary>
    public async Task<int> ChooseMimicMoveAsync(MimicChoiceContext context)
    {
        if (_cancelled)
            throw new OperationCanceledException("Battle input cancelled (client disconnected).");

        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _mimicTcs = tcs;
        var index = await tcs.Task;
        _mimicTcs = null;
        PromptAnswered?.Invoke();
        return index;
    }

    public void SetMimicChoice(int index)
    {
        var tcs = _mimicTcs;
        tcs?.TrySetResult(index);
    }

    /// <summary>
    /// Unblocks a battle loop waiting on player input when the client disconnects,
    /// so the fire-and-forget battle task can complete and be collected.
    /// </summary>
    public void Cancel()
    {
        _cancelled = true;
        _turnTcs?.TrySetCanceled();
        _forgetTcs?.TrySetCanceled();
        _recoveryTcs?.TrySetCanceled();
        _evolutionTcs?.TrySetCanceled();
        _biomeTcs?.TrySetCanceled();
        _rewardChoiceTcs?.TrySetCanceled();
        _moveTeachTargetTcs?.TrySetCanceled();
        _stoneTargetTcs?.TrySetCanceled();
        lock (_shopLock)
        {
            _shopTcs?.TrySetCanceled();
            // Housekeeping: _cancelled already makes every later prompt throw before it reaches the backlog.
            _shopOpen = false;
            _shopBacklog.Clear();
        }
        _acquisitionTcs?.TrySetCanceled();
        _leadTcs?.TrySetCanceled();
        _switchInTcs?.TrySetCanceled();
        _mimicTcs?.TrySetCanceled();
    }
}
