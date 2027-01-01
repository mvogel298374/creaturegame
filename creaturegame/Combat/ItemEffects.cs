using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>
/// Everything an item effect needs to act on the creature the item is used on, without reaching into
/// <see cref="ItemAction"/>. Effects read the item's (Gen-1) data, mutate the target's battle/permanent
/// state, and emit their own events. Only a ball acts on the foe; for every other item it is read only.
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

    /// <summary>The <see cref="Party"/> member index the player picked, or null for <see cref="User"/>.</summary>
    public int? TargetPartySlot { get; init; }

    public IBattleEventEmitter? Emitter { get; init; }

    /// <summary>The user's foe, whose penalties an X item re-applies (GENERATION_SEAMS.md §2, Stored stats).</summary>
    public Creature? Foe { get; init; }

    /// <summary>Whether a trainer owns <see cref="Foe"/>.</summary>
    public bool TrainerBattle { get; init; }

    /// <summary>Whether a trainer, not the player, uses the item.</summary>
    public bool UsedByTrainer { get; init; }

    public required IBattleRules Rules { get; init; }

    private ItemTarget Target => Rules.ItemTargetFor(Item.Category);

    /// <summary>The creature the item acts on: the foe, the picked member, or <see cref="User"/>.</summary>
    public Creature ResolvedTarget =>
        Target == ItemTarget.Foe && Foe is { } foe ? foe
        : Target != ItemTarget.ActiveCreature
        && Party is { } party
        && TargetPartySlot is { } slot
        && slot >= 0
        && slot < party.Count
            ? party.Members[slot]
        : User;

    /// <summary>Whether the rules let this item be used on <see cref="ResolvedTarget"/>.</summary>
    public bool TargetAllowed =>
        Target switch
        {
            ItemTarget.AnyMember => true,
            ItemTarget.FaintedMember => !ResolvedTarget.IsAlive(),
            _ => ResolvedTarget.IsAlive(),
        };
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

    /// <summary>Why <see cref="CanApply"/> said no.</summary>
    ItemUseFailure FailureCause(ItemEffectContext ctx) => ItemUseFailure.NoEffect;
}

/// <summary>Potion line / Max Potion / Full Restore — restore HP (Full Restore also cures status).</summary>
public sealed class HealingItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.Healing;

    public bool CanApply(ItemEffectContext ctx)
    {
        if (!ctx.TargetAllowed)
            return false;
        var target = ctx.ResolvedTarget;
        bool healsHp =
            (ctx.Item.HealsAllHp || ctx.Item.HealAmount is > 0)
            && target.Attributes.HP < target.Attributes.MaxHP;
        return healsHp || StatusCures.Any(ctx) || !ctx.Rules.NoEffectMedicineRefused;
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

        StatusCures.Apply(ctx, alsoHealedHp: healed > 0);
    }
}

/// <summary>The cure half of a status-cure item or a Full Restore.</summary>
internal static class StatusCures
{
    public static bool Any(ItemEffectContext ctx) => ClearsStatus(ctx) || CuresConfusion(ctx);

    // pokered item_effects.asm:897-905 touches the stored stats and the Toxic bit only for the creature in battle.
    public static void Apply(ItemEffectContext ctx, bool alsoHealedHp)
    {
        var target = ctx.ResolvedTarget;
        if (ClearsStatus(ctx))
        {
            bool active = IsActive(ctx);
            if (active)
                StoredStats.BeforeStatusCure(
                    target,
                    ctx.UsedByTrainer
                        ? ctx.Rules.TrainerCureStoredStats
                        : ctx.Rules.StatusCureItemStoredStats(alsoHealedHp),
                    ctx.Rules
                );
            Clear(
                target,
                ctx.Emitter,
                keepsToxic: active && !ctx.Rules.StatusCureItemClearsBadPoison(alsoHealedHp)
            );
        }

        if (CuresConfusion(ctx))
        {
            target.Battle.ConfusedTurns = 0;
            ctx.Emitter?.Emit(new ConfusionCleared(target.Name, target.Id));
        }
    }

    public static void Clear(Creature target, IBattleEventEmitter? emitter, bool keepsToxic = false)
    {
        var was = target.Battle.Status;
        target.ClearMajorStatus(keepsToxic);
        emitter?.Emit(new StatusCleared(target.Name, target.Id, was));
    }

    private static bool ClearsStatus(ItemEffectContext ctx) =>
        ctx.Rules.CureItemClears(ctx.Item, ctx.ResolvedTarget.Battle.Status);

    private static bool CuresConfusion(ItemEffectContext ctx) =>
        ctx.Item.CuresAllStatus
        && (
            ctx.UsedByTrainer
                ? ctx.Rules.TrainerCureAllItemCuresConfusion
                : ctx.Rules.CureAllItemCuresConfusion
        )
        && IsActive(ctx)
        && ctx.ResolvedTarget.Battle.ConfusedTurns > 0;

    private static bool IsActive(ItemEffectContext ctx) =>
        ReferenceEquals(ctx.ResolvedTarget, ctx.User);
}

/// <summary>Antidote / Burn Heal / Ice Heal / Awakening / Paralyze Heal / Full Heal — cure major status.</summary>
public sealed class StatusCureItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.StatusCure;

    public bool CanApply(ItemEffectContext ctx) =>
        ctx.TargetAllowed && (StatusCures.Any(ctx) || !ctx.Rules.NoEffectMedicineRefused);

    public void Apply(ItemEffectContext ctx) => StatusCures.Apply(ctx, alsoHealedHp: false);
}

/// <summary>Ether / Max Ether (one move) and Elixir / Max Elixir (all moves) — restore the target's own moves' PP.</summary>
public sealed class PpRestoreItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.PpRestore;

    public bool CanApply(ItemEffectContext ctx)
    {
        var own = CreatureSheet.Party(ctx.ResolvedTarget).Moves;
        if (!ctx.TargetAllowed || own.Count == 0)
            return false;
        if (ctx.Item.RestoresPpAllMoves)
            return own.Any(HasRoom) || !ctx.Rules.NoEffectMedicineRefused;

        return ctx.TargetMoveSlot is { } slot
            && slot >= 0
            && slot < own.Count
            && (HasRoom(own[slot]) || !ctx.Rules.NoEffectMedicineRefused);
    }

    private static bool HasRoom(SheetMove own) => own.Pp < own.Move.PowerPointsMax;

    public void Apply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        var own = CreatureSheet.Party(target).Moves;
        var restored = false;
        for (var i = 0; i < own.Count; i++)
            if (ctx.Item.RestoresPpAllMoves || i == ctx.TargetMoveSlot)
                restored |= RestoreMove(ctx, target, own[i], i);

        if (restored && ctx.Rules.PpItemOverwritesCopiedPp)
            target.OverwriteCopiedPp();
    }

    private static bool RestoreMove(
        ItemEffectContext ctx,
        Creature target,
        SheetMove own,
        int index
    )
    {
        if (!HasRoom(own))
            return false;
        var max = own.Move.PowerPointsMax;
        var pp = ctx.Item.RestoresAllPp
            ? max
            : Math.Min(max, own.Pp + (ctx.Item.PpRestoreAmount ?? 0));
        target.SetOwnPp(index, pp);
        ctx.Emitter?.Emit(new PpRestored(target.Name, target.Id, own.Move.Name ?? "", pp));
        return true;
    }
}

/// <summary>X-items, X Accuracy, Dire Hit and Guard Spec — see GENERATION_SEAMS.md §2 and §5.0.2.</summary>
public sealed class BattleBoostItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.BattleStatBoost;

    public bool CanApply(ItemEffectContext ctx)
    {
        if (!ctx.TargetAllowed)
            return false;

        if (ctx.Item.BoostsCrit || ctx.Item.SetsMist || SetsXAccuracyFlag(ctx))
            return !(ctx.Rules.RepeatFlagItemRefused && FlagAlreadySet(ctx));

        return ctx.Item.StatBoostStat is { } stat
            && (ctx.Item.StatBoostStages ?? 0) != 0
            && !(
                ctx.Rules.CappedXItemRefused
                && ctx.ResolvedTarget.Battle.Stages.Of(stat) >= ctx.Rules.MaxStatStage
            );
    }

    public void Apply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        if (ctx.Item.BoostsCrit)
        {
            if (ctx.Rules.BoosterItemAnnouncesEffect && !target.Battle.HasFocusEnergy)
                ctx.Emitter?.Emit(new FocusEnergyApplied(target.Name, target.Id));
            Guards.Raise(target.Battle, GuardEffect.FocusEnergy, ctx.Rules);
            return;
        }

        if (ctx.Item.SetsMist)
        {
            if (ctx.Rules.BoosterItemAnnouncesEffect && !target.Battle.HasMist)
                ctx.Emitter?.Emit(new MistApplied(target.Name, target.Id));
            Guards.Raise(target.Battle, GuardEffect.Mist, ctx.Rules);
            return;
        }

        if (SetsXAccuracyFlag(ctx))
        {
            target.Battle.UsingXAccuracy = true;
            return;
        }

        var stat = ctx.Item.StatBoostStat!.Value;
        int delta = ctx.Item.StatBoostStages ?? 0;
        int before = target.Battle.Stages.Of(stat);
        int newStage = StagedStats.ChangeFailsAtTheClamp(target, stat, delta, ctx.Rules)
            ? before
            : target.Battle.Stages.Raise(stat, delta, ctx.Rules.MaxStatStage);
        if (newStage != before)
        {
            StoredStats.AfterStageChange(target, stat, ctx.Foe, ctx.Rules);
            ctx.Emitter?.Emit(
                new StatStageChanged(target.Name, target.Id, stat.ToString(), delta, newStage)
            );
            return;
        }

        if (ctx.Rules.StatStageCapAnnouncement == StatCapAnnouncement.NothingHappened)
            ctx.Emitter?.Emit(new ButNothingHappened(target.Name, target.Id));
    }

    private static bool FlagAlreadySet(ItemEffectContext ctx)
    {
        var state = ctx.ResolvedTarget.Battle;
        return ctx.Item.BoostsCrit ? state.HasFocusEnergy
            : ctx.Item.SetsMist ? state.HasMist
            : state.UsingXAccuracy;
    }

    private static bool SetsXAccuracyFlag(ItemEffectContext ctx) =>
        ctx.Item.StatBoostStat == StageStat.Accuracy && ctx.Rules.XAccuracyBypassesAccuracyCheck;
}

/// <summary>Revive / Max Revive — bring a member back with part of its max HP; it stays benched.</summary>
public sealed class ReviveItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.Revive;

    public bool CanApply(ItemEffectContext ctx) =>
        ctx.TargetAllowed && (ctx.Item.RevivePercent ?? 0) > 0;

    public void Apply(ItemEffectContext ctx)
    {
        var target = ctx.ResolvedTarget;
        int restored = ctx.Rules.ReviveHp(target.Attributes.MaxHP, ctx.Item.RevivePercent ?? 0);
        target.Attributes.HP = restored;

        target.ClearMajorStatus();

        ctx.Emitter?.Emit(new Revived(target.Name, target.Id, restored, target.Attributes.HP));
    }
}

/// <summary>Master Ball — catches the foe outright; <see cref="Battle"/> ends the fight on the mark.</summary>
public sealed class BallItemEffect : IItemEffect
{
    public ItemCategory Category => ItemCategory.Ball;

    public bool CanApply(ItemEffectContext ctx) =>
        ctx.Item.CatchesAlways
        && ctx.Foe is not null
        && ReferenceEquals(ctx.ResolvedTarget, ctx.Foe)
        && ctx.TargetAllowed
        && TrainerRefusal(ctx) is null;

    public void Apply(ItemEffectContext ctx) => ctx.ResolvedTarget.Battle.IsCaught = true;

    public ItemUseFailure FailureCause(ItemEffectContext ctx) =>
        TrainerRefusal(ctx) ?? ItemUseFailure.NoEffect;

    private static ItemUseFailure? TrainerRefusal(ItemEffectContext ctx) =>
        ctx.TrainerBattle ? ctx.Rules.BallRefusalVsTrainer : null;
}

/// <summary>Registry of in-battle item effects, keyed by the item category that drives each.</summary>
public static class ItemEffects
{
    /// <summary>Every in-battle item effect.</summary>
    public static readonly IReadOnlyList<IItemEffect> All = new IItemEffect[]
    {
        new HealingItemEffect(),
        new StatusCureItemEffect(),
        new PpRestoreItemEffect(),
        new BattleBoostItemEffect(),
        new ReviveItemEffect(),
        new BallItemEffect(),
    };

    private static readonly IReadOnlyDictionary<ItemCategory, IItemEffect> ByCategory =
        All.ToDictionary(e => e.Category);

    /// <summary>The effect for <paramref name="category"/>, or null if items of that category have no
    /// in-battle effect (Other).</summary>
    public static IItemEffect? For(ItemCategory category) =>
        ByCategory.TryGetValue(category, out var effect) ? effect : null;
}
