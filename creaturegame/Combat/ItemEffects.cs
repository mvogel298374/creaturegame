using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>
/// Everything an item effect needs to act on the creature the item is used on, without reaching into
/// <see cref="ItemAction"/>. Effects read the item's (Gen-1) data, mutate the target's battle/permanent
/// state, and emit their own events. In-battle items only ever act on the user's own party; the foe is read only.
/// </summary>
public sealed class ItemEffectContext
{
    public required Creature User { get; init; }
    public required Item Item { get; init; }

    /// <summary>The move slot (0–3) a single-move PP restore targets (Ether). Null for whole-moveset/non-PP items.</summary>
    public int? TargetMoveSlot { get; init; }

    /// <summary>The run party — needed to resolve <see cref="TargetPartySlot"/> into a party member. Null for
    /// legacy single-creature battles (no party wired), in which case every use falls back to <see cref="User"/>
    /// via <see cref="ResolvedTarget"/>.</summary>
    public Party? Party { get; init; }

    /// <summary>The <see cref="Party"/> member index this use targets — any living member for Healing /
    /// StatusCure / PpRestore, or a fainted member for Revive. Null to act on <see cref="User"/> (the default:
    /// no party wired, or the player didn't need to pick). Never set for BattleStatBoost — see
    /// <see cref="BattleBoostItemEffect"/>, which always reads <see cref="User"/> directly instead of
    /// <see cref="ResolvedTarget"/>: Gen 1 has no party-member slot for a stat stage, so that category has no
    /// party-target scope to resolve.</summary>
    public int? TargetPartySlot { get; init; }

    public IBattleEventEmitter? Emitter { get; init; }

    /// <summary>The user's foe, whose penalties an X item re-applies (GENERATION_SEAMS.md §2, Stored stats).</summary>
    public Creature? Foe { get; init; }

    public required IBattleRules Rules { get; init; }

    /// <summary>The creature this use actually acts on: the <see cref="Party"/> member at
    /// <see cref="TargetPartySlot"/> when one is given and in range, else <see cref="User"/>. Read by every
    /// category except <see cref="BattleBoostItemEffect"/> (see <see cref="TargetPartySlot"/>) — including
    /// Revive, whose <see cref="ReviveItemEffect.CanApply"/> requires the resolved creature to be fainted
    /// (never true for the <see cref="User"/> fallback, since a creature mid-turn is always alive).</summary>
    public Creature ResolvedTarget =>
        Party is { } party && TargetPartySlot is { } slot && slot >= 0 && slot < party.Count
            ? party.Members[slot]
            : User;
}

/// <summary>
/// An item's in-battle effect — the item analogue of <see cref="IMoveEffect"/>, keyed by
/// <see cref="ItemCategory"/> and resolved through <see cref="ItemEffects.For"/>. <see cref="CanApply"/>
/// decides whether the item would do anything (so <see cref="ItemAction"/> can refuse a no-effect use
/// without announcing or consuming it — the Gen 1 "won't have any effect" rule); <see cref="Apply"/>
/// performs it and emits the result events. Adding an item effect is a new class in
/// <see cref="ItemEffects.All"/>, not a switch arm.
/// </summary>
public interface IItemEffect
{
    ItemCategory Category { get; }

    /// <summary>True when using the item here would have an effect (gates the announce + consume).</summary>
    bool CanApply(ItemEffectContext ctx);

    /// <summary>Perform the effect. Only called when <see cref="CanApply"/> is true.</summary>
    void Apply(ItemEffectContext ctx);
}

/// <summary>Potion line / Max Potion / Full Restore — restore HP (Full Restore also cures status).</summary>
public sealed class HealingItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.Healing;

    public bool CanApply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        if (!target.IsAlive())
            return false;
        bool healsHp =
            (ctx.Item.HealsAllHp || ctx.Item.HealAmount is > 0)
            && target.Attributes.HP < target.Attributes.MaxHP;
        return healsHp || CuresStatus(ctx.Item, target);
    }

    public void Apply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        int before = target.Attributes.HP;
        int amount = ctx.Item.HealsAllHp
            ? target.Attributes.MaxHP - before
            : ctx.Item.HealAmount ?? 0;
        target.Attributes.ReceiveHealing(amount); // caps at MaxHP
        int healed = target.Attributes.HP - before;
        if (healed > 0)
            ctx.Emitter?.Emit(new Healed(target.Name, target.Id, healed, target.Attributes.HP));

        if (CuresStatus(ctx.Item, target))
        {
            BeforeActiveCure(ctx, target, alsoHealedHp: healed > 0);
            ClearStatus(target, ctx.Emitter);
        }
    }

    // pokered item_effects.asm:897-899 touches the stored stats only for the creature in battle.
    internal static void BeforeActiveCure(ItemEffectContext ctx, Creature target, bool alsoHealedHp)
    {
        if (ReferenceEquals(target, ctx.User))
            StoredStats.BeforeStatusCure(
                target,
                ctx.Rules.StatusCureItemStoredStats(alsoHealedHp),
                ctx.Rules
            );
    }

    private static bool CuresStatus(Item item, Creature target) =>
        item.CuresAllStatus && target.Battle.Status != StatusCondition.None;

    internal static void ClearStatus(Creature target, IBattleEventEmitter? emitter)
    {
        var was = target.Battle.Status;
        target.Battle.Status = StatusCondition.None;
        target.Battle.SleepTurns = 0;
        target.Battle.ToxicCounter = 1; // reset Gen 1 Toxic escalation baseline
        // The persisted half too (STATE_MODEL.md §2, as Creature.FullHeal / Revive do): a benched member's switch-in
        // and the next battle's opening lead both re-apply CarriedStatus, so leaving it set resurrects the ailment.
        target.CarriedStatus = null;
        emitter?.Emit(new StatusCleared(target.Name, target.Id, was));
    }
}

/// <summary>Antidote / Burn Heal / Ice Heal / Awakening / Paralyze Heal / Full Heal — cure major status.</summary>
public sealed class StatusCureItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.StatusCure;

    public bool CanApply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        if (!target.IsAlive() || target.Battle.Status == StatusCondition.None)
            return false;
        if (ctx.Item.CuresAllStatus)
            return true;
        // A single-status cure works on the matching condition. Gen 1 Toxic shows as BadPoison; an
        // Antidote (cures Poison) also clears BadPoison.
        return ctx.Item.CuredStatus is { } cure
            && (
                target.Battle.Status == cure
                || (
                    cure == StatusCondition.Poison
                    && target.Battle.Status == StatusCondition.BadPoison
                )
            );
    }

    public void Apply(ItemEffectContext ctx)
    {
        HealingItemEffect.BeforeActiveCure(ctx, ctx.ResolvedTarget, alsoHealedHp: false);
        HealingItemEffect.ClearStatus(ctx.ResolvedTarget, ctx.Emitter);
    }
}

/// <summary>Ether / Max Ether (one move) and Elixir / Max Elixir (all moves) — restore PP.</summary>
public sealed class PpRestoreItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.PpRestore;

    public bool CanApply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        if (!target.IsAlive() || target.MoveSet.Count == 0)
            return false;
        if (ctx.Item.RestoresPpAllMoves)
            return target.MoveSet.Any(m => m.PowerPointsCurrent < m.Base.PowerPointsMax);

        // Single-move: a valid target slot that isn't already full.
        return ctx.TargetMoveSlot is { } slot
            && slot >= 0
            && slot < target.MoveSet.Count
            && target.MoveSet[slot].PowerPointsCurrent < target.MoveSet[slot].Base.PowerPointsMax;
    }

    public void Apply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        if (ctx.Item.RestoresPpAllMoves)
        {
            foreach (var move in target.MoveSet)
                RestoreMove(ctx, target, move);
        }
        else if (ctx.TargetMoveSlot is { } slot)
        {
            RestoreMove(ctx, target, target.MoveSet[slot]);
        }
    }

    private static void RestoreMove(ItemEffectContext ctx, Creature target, PokemonAttack move)
    {
        if (move.PowerPointsCurrent >= move.Base.PowerPointsMax)
            return;
        move.PowerPointsCurrent = ctx.Item.RestoresAllPp
            ? move.Base.PowerPointsMax
            : Math.Min(
                move.Base.PowerPointsMax,
                move.PowerPointsCurrent + (ctx.Item.PpRestoreAmount ?? 0)
            );
        ctx.Emitter?.Emit(
            new PpRestored(target.Name, target.Id, move.Base.Name ?? "", move.PowerPointsCurrent)
        );
    }
}

/// <summary>X-items, X Accuracy, Dire Hit and Guard Spec — see GENERATION_SEAMS.md §2 and §5.0.2.</summary>
public sealed class BattleBoostItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.BattleStatBoost;

    // Always acts on ctx.User, never ctx.ResolvedTarget: unlike the other four categories, this one has no
    // real party-target scope to close. Gen 1 stores stat stages (and the Focus Energy / Mist volatiles) only
    // for the currently active battler — there is no slot for a benched Pokémon's stage — so the real games
    // never show the "use it on which POKÉMON?" screen for X-items/Guard Spec/Dire Hit at all; they apply
    // straight to the active creature. See GENERATION_SEAMS.md §5.0.2.
    public bool CanApply(ItemEffectContext ctx)
    {
        if (!ctx.User.IsAlive())
            return false;

        if (ctx.Item.BoostsCrit || ctx.Item.SetsMist || SetsXAccuracyFlag(ctx))
            return !(ctx.Rules.RepeatFlagItemRefused && FlagAlreadySet(ctx));

        return ctx.Item.StatBoostStat is { } stat
            && (ctx.Item.StatBoostStages ?? 0) != 0
            && !(ctx.Rules.CappedXItemRefused && ctx.User.Battle.Stages.Of(stat) >= 6);
    }

    public void Apply(ItemEffectContext ctx)
    {
        if (ctx.Item.BoostsCrit)
        {
            if (ctx.Rules.BoosterItemAnnouncesEffect && !ctx.User.Battle.HasFocusEnergy)
                ctx.Emitter?.Emit(new FocusEnergyApplied(ctx.User.Name, ctx.User.Id));
            ctx.User.Battle.HasFocusEnergy = true;
            return;
        }

        if (ctx.Item.SetsMist)
        {
            if (ctx.Rules.BoosterItemAnnouncesEffect && !ctx.User.Battle.HasMist)
                ctx.Emitter?.Emit(new MistApplied(ctx.User.Name, ctx.User.Id));
            ctx.User.Battle.HasMist = true;
            return;
        }

        if (SetsXAccuracyFlag(ctx))
        {
            ctx.User.Battle.UsingXAccuracy = true;
            return;
        }

        var stat = ctx.Item.StatBoostStat!.Value;
        int delta = ctx.Item.StatBoostStages ?? 0;
        int before = ctx.User.Battle.Stages.Of(stat);
        int newStage = StagedStats.ChangeFailsAtTheClamp(ctx.User, stat, delta, ctx.Rules)
            ? before
            : ctx.User.Battle.Stages.Raise(stat, delta);
        if (newStage != before)
        {
            StoredStats.AfterStageChange(ctx.User, stat, ctx.Foe, ctx.Rules);
            ctx.Emitter?.Emit(
                new StatStageChanged(ctx.User.Name, ctx.User.Id, stat.ToString(), delta, newStage)
            );
            return;
        }

        if (ctx.Rules.StatStageCapAnnouncement == StatCapAnnouncement.NothingHappened)
            ctx.Emitter?.Emit(new ButNothingHappened(ctx.User.Name, ctx.User.Id));
    }

    private static bool FlagAlreadySet(ItemEffectContext ctx) =>
        ctx.Item.BoostsCrit ? ctx.User.Battle.HasFocusEnergy
        : ctx.Item.SetsMist ? ctx.User.Battle.HasMist
        : ctx.User.Battle.UsingXAccuracy;

    private static bool SetsXAccuracyFlag(ItemEffectContext ctx) =>
        ctx.Item.StatBoostStat == StageStat.Accuracy && ctx.Rules.XAccuracyBypassesAccuracyCheck;
}

/// <summary>
/// Revive / Max Revive — restore a <b>fainted party member</b> to a fraction of its max HP (Gen 1: Revive
/// ½, Max Revive full, off <see cref="Item.RevivePercent"/>). Every category resolves its target via
/// <see cref="ItemEffectContext.ResolvedTarget"/>; Revive is the one category that requires that target to be
/// <em>fainted</em> rather than alive, so it refuses — no announce, no consume (the Gen 1 "won't have any
/// effect" rule) — unless the picked party member is down. The member stays benched; reviving does not switch
/// it in (a mid-battle send-in is the separate forced-switch path).
/// </summary>
public sealed class ReviveItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.Revive;

    public bool CanApply(ItemEffectContext ctx) =>
        !ctx.ResolvedTarget.IsAlive() && (ctx.Item.RevivePercent ?? 0) > 0;

    public void Apply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        int pct = ctx.Item.RevivePercent ?? 0;
        // Gen 1 fraction-HP math truncates (floor), like Recover/Soft-Boiled (HealEffect) — a Revive on 41 max
        // HP gives 20, not 21. Math.Max(1, …) keeps a revived member ≥ 1 HP on a tiny pool (floor(1·½) = 0 → 1).
        int restored = Math.Max(1, target.Attributes.MaxHP * pct / 100);
        target.Attributes.HP = restored;

        // A revived creature comes back statusless (Gen 1) — clear both the transient battle status and any
        // persisted CarriedStatus (mirrors Creature.FullHeal, minus PP: Revive restores HP only). Without this
        // the roster snapshot below repaints the just-revived member still afflicted, and a carried status would
        // re-apply on its next send-in. A fainted member has no volatile per-battle state to wipe.
        target.Battle.Status = StatusCondition.None;
        target.Battle.SleepTurns = 0;
        target.Battle.ToxicCounter = 1;
        target.CarriedStatus = null;

        ctx.Emitter?.Emit(new Revived(target.Name, target.Id, restored, target.Attributes.HP));

        // The roster-panel repaint (PartyUpdated) is emitted centrally by ItemAction for any use that
        // touched a non-active member — see its ExecuteAsync — so every category gets it uniformly, not
        // just Revive.
    }
}

/// <summary>Registry of in-battle item effects, keyed by the item category that drives each.</summary>
public static class ItemEffects
{
    /// <summary>
    /// Every in-battle item effect. Ball is intentionally absent: it needs the catch mechanic (deferred, gated
    /// on Encounter Logic) — <see cref="For"/> returns null for it, so <see cref="ItemAction"/> reports no
    /// effect. Revive now targets a fainted party member (the roster exists), so it is registered here; note its
    /// usability still depends on run state (a fainted member must exist), which its <see cref="IItemEffect.CanApply"/>
    /// checks per use rather than the static category presence this registry exposes.
    /// </summary>
    public static readonly IReadOnlyList<IItemEffect> All = new IItemEffect[]
    {
        new HealingItemEffect(),
        new StatusCureItemEffect(),
        new PpRestoreItemEffect(),
        new BattleBoostItemEffect(),
        new ReviveItemEffect(),
    };

    private static readonly IReadOnlyDictionary<ItemCategory, IItemEffect> ByCategory =
        All.ToDictionary(e => e.Category);

    /// <summary>The effect for <paramref name="category"/>, or null if items of that category have no
    /// in-battle effect yet (Ball, Other).</summary>
    public static IItemEffect? For(ItemCategory category) =>
        ByCategory.TryGetValue(category, out var effect) ? effect : null;
}
