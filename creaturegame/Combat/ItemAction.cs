using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>
/// A turn spent using a bag item on a member of the user's own party — the active creature by default, or
/// another party member via <c>targetPartySlot</c> — or, for a ball, on the foe. The item analogue of
/// <see cref="AttackAction"/>: it resolves the effect via <see cref="ItemEffects"/>, and on a successful
/// use announces it (<see cref="ItemUsed"/>), runs the effect, and consumes one from the <see cref="Bag"/>.
/// <para>Using an item takes the whole turn; status does not gate it, so <see cref="Battle"/> skips <c>CanAct</c>.</para>
/// </summary>
public sealed class ItemAction : IBattleAction
{
    private readonly Creature _source;
    private readonly Item _item;
    private readonly int? _targetMoveSlot;
    private readonly int? _targetPartySlot;
    private readonly Creature _foe;
    private readonly Party? _party;
    private readonly Bag _bag;
    private readonly IBattleEventEmitter? _emitter;
    private readonly IBattleRules _rules;
    private readonly bool _trainerBattle;
    private readonly string? _trainerName;

    public ItemAction(
        Creature source,
        Item item,
        int? targetMoveSlot,
        Bag bag,
        IBattleRules rules,
        Creature foe,
        IBattleEventEmitter? emitter = null,
        Party? party = null,
        int? targetPartySlot = null,
        bool trainerBattle = false,
        // The trainer using it on their own Pokémon; null = the player.
        string? trainerName = null
    )
    {
        _source = source;
        _rules = rules;
        _item = item;
        _targetMoveSlot = targetMoveSlot;
        _targetPartySlot = targetPartySlot;
        _foe = foe;
        _party = party;
        _bag = bag;
        _emitter = emitter;
        _trainerBattle = trainerBattle;
        _trainerName = trainerName;
    }

    public string ItemName => _item.Name ?? "";

    /// <summary>False for a use that wouldn't do anything (no effect for the category, the precondition isn't met)
    /// or an item not in the bag.</summary>
    public bool CanUse()
    {
        var effect = ItemEffects.For(_item.Category);
        return effect is not null && _bag.Has(_item.Id) && effect.CanApply(NewContext());
    }

    /// <summary>The refusal to announce when <see cref="CanUse"/> is false.</summary>
    public ItemUseFailed Refusal() =>
        new(
            ItemName,
            ItemEffects.For(_item.Category)?.FailureCause(NewContext()) ?? ItemUseFailure.NoEffect
        );

    private ItemEffectContext NewContext() =>
        new()
        {
            User = _source,
            Item = _item,
            TargetMoveSlot = _targetMoveSlot,
            Party = _party,
            TargetPartySlot = _targetPartySlot,
            Emitter = _emitter,
            Rules = _rules,
            Foe = _foe,
            TrainerBattle = _trainerBattle,
            UsedByTrainer = _trainerName is not null,
        };

    public Task ExecuteAsync()
    {
        // A refused use announces nothing and consumes nothing.
        if (!CanUse())
        {
            _emitter?.Emit(Refusal());
            return Task.CompletedTask;
        }

        var effect = ItemEffects.For(_item.Category)!;
        var ctx = NewContext();
        _emitter?.Emit(
            new ItemUsed(ItemName, ctx.ResolvedTarget.Name, ctx.ResolvedTarget.Id, _trainerName)
        );
        effect.Apply(ctx);
        _bag.Consume(_item.Id);

        // A benched member has no nameplate, so only a party snapshot updates its row.
        if (
            _party is { } party
            && !ReferenceEquals(ctx.ResolvedTarget, _source)
            && !ReferenceEquals(ctx.ResolvedTarget, _foe)
        )
            _emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(party)));

        return Task.CompletedTask;
    }
}
