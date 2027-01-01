using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>
/// Everything a post-damage move effect needs to run, without reaching into <see cref="AttackAction"/>'s
/// internals. The effect reads the resolved move, the damage the attack just dealt, and the shared seams
/// (rules/rng/emitter), mutates battle state, and emits its own events. Damage-dealing effects (Counter,
/// Bide's unleash routes elsewhere) call <see cref="DealDamage"/> so the Substitute soak, Bide
/// accumulation and the shared last damage stay centralized in one place.
/// </summary>
public sealed class MoveEffectContext
{
    public required Creature Source { get; init; }
    public required Creature Target { get; init; }

    /// <summary>The resolved move (its base data — name, type, …).</summary>
    public required Attack Attack { get; init; }

    /// <summary>The executing move's wrapper (temporary for a called move), or null for Struggle; Binding locks the user into it.</summary>
    public PokemonAttack? SelectedMove { get; init; }

    /// <summary>The user's own slot this turn: the selected move, or the Metronome / Mirror Move slot that called it.</summary>
    public PokemonAttack? MoveSlot { get; init; }

    /// <summary>Total damage the attack dealt this turn — gates recoil and the binding trap.</summary>
    public required int Damage { get; init; }

    public required IBattleRules Rules { get; init; }
    public required IRandomSource Rng { get; init; }
    public IBattleEventEmitter? Emitter { get; init; }

    /// <summary>Whether the Target had a Substitute up when the move connected, the breaking hit included.</summary>
    public required bool TargetShieldedBySubstitute { get; init; }

    /// <summary>Whether a flee move can end this battle (false for Elite/Boss); see GENERATION_SEAMS.md §2.</summary>
    public bool BattleEscapable { get; init; } = true;

    /// <summary>The index into <see cref="MimicEffect.Copyable"/> the user picked; null means a random slot.</summary>
    public int? MimicChoice { get; init; }

    /// <summary>The side the <see cref="Source"/> fights on.</summary>
    public required BattleSide Side { get; init; }

    /// <summary>AttackAction's DealDamageToTarget: Substitute soak, Bide, last damage and the pending Rage strike; GENERATION_SEAMS.md §2 (Rage).</summary>
    public required Action<int, double, bool> DealDamage { get; init; }

    /// <summary>The last damage either side's move produced (pokered's <c>wDamage</c>).</summary>
    public required LastDamage LastDamage { get; init; }

    /// <summary>The foe's last selected and loaded move, for Counter.</summary>
    public required MoveRecord FoeMoves { get; init; }

    /// <summary>The battle's running Pay Day total.</summary>
    public required ScatteredCoins Coins { get; init; }
}

/// <summary>
/// A post-damage move effect — the "secondary" half of an attack that fires after the damage step:
/// Haze, Counter, Reflect, Transform, Rest, Substitute, … Each effect owns its own behaviour behind this
/// hook (mirroring <see cref="ILockInMechanic"/>) rather than being branched inline in a single giant
/// switch in <see cref="AttackAction"/>. Exactly one effect runs per move (keyed by <see cref="MoveEffect"/>),
/// so adding one is a new class in <see cref="MoveEffects.All"/>, not another switch arm.
/// </summary>
public interface IMoveEffect
{
    /// <summary>The move effect this implementation drives.</summary>
    MoveEffect Effect { get; }

    /// <summary>Run the effect after the move's damage step has resolved.</summary>
    void Apply(MoveEffectContext ctx);
}

/// <summary>Haze: the rules pick what it clears and cures (GENERATION_SEAMS.md §2, Haze).</summary>
public sealed class HazeEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Haze;

    public void Apply(MoveEffectContext ctx)
    {
        ctx.Source.ResetForHaze(ctx.Rules.HazeClearedStates, HazeStatusCure.None);
        ctx.Target.ResetForHaze(ctx.Rules.HazeClearedStates, ctx.Rules.HazeTargetStatusCure);
        StoredStats.AfterHaze(ctx.Source, ctx.Rules);
        StoredStats.AfterHaze(ctx.Target, ctx.Rules);
        ctx.Emitter?.Emit(new HazeClearedStages(ctx.Rules.HazeLine));
    }
}

/// <summary>Flinch: a chance (on a damaging move) to make the target lose its turn this round.</summary>
public sealed class FlinchEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Flinch;

    public void Apply(MoveEffectContext ctx)
    {
        // The snapshot is taken at impact, so the hit that breaks the decoy shields too (GEN_DIFFERENCES.md).
        bool shielded =
            ctx.TargetShieldedBySubstitute
            && ctx.Rules.SubstituteStopsSecondary(SecondaryEffectKind.Flinch);
        if (ctx.Target.IsAlive() && !shielded)
        {
            int chance = ctx.Rules.GetSecondaryEffectChance(ctx.Attack, SecondaryEffectKind.Flinch);
            if (ctx.Rules.SecondaryHits(chance, ctx.Rng))
            {
                ctx.Target.Battle.IsFlinched = true;
                StatusResolver.ClearRechargeOn(
                    ctx.Target,
                    RechargeClearingInfliction.Flinch,
                    ctx.Rules
                );
            }
        }
    }
}

/// <summary>Leech Seed: plant a seed that drains the target each turn.</summary>
public sealed class LeechSeedEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.LeechSeed;

    public void Apply(MoveEffectContext ctx)
    {
        // Not gated on TargetShieldedBySubstitute: English RBY's Leech Seed lands through a Substitute.
        if (!ctx.Target.IsAlive())
            return;
        if (!ctx.Rules.CanBeLeechSeeded(ctx.Target))
            Fail(ctx, LeechSeedFailure.GrassTarget);
        else if (ctx.Target.Battle.HasLeechSeed)
            Fail(ctx, LeechSeedFailure.AlreadySeeded);
        else
        {
            ctx.Target.Battle.HasLeechSeed = true;
            ctx.Emitter?.Emit(new LeechSeedApplied(ctx.Target.Name, ctx.Target.Id));
        }
    }

    private static void Fail(MoveEffectContext ctx, LeechSeedFailure failure) =>
        MoveFailureEvents.Emit(ctx, ctx.Rules.LeechSeedFailureAnnouncement(failure), ctx.Target);
}

/// <summary>Binding (Wrap, Bind, Clamp, Fire Spin): start the Gen 1 partial trap on a hit.</summary>
public sealed class BindingEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Binding;

    public void Apply(MoveEffectContext ctx)
    {
        // Guarded so a re-run continuation (BindingContinuationReplaysDamage false) doesn't re-roll the duration.
        if (
            ctx.SelectedMove is { } move
            && ctx.Target.Battle.BindingTurnsRemaining == 0
            && ctx.Damage > 0
            && ctx.Target.IsAlive()
        )
            Start(ctx.Source, ctx.Target, move, ctx.Damage, ctx.Rules, ctx.Emitter);
    }

    /// <summary>Traps <paramref name="victim"/> and locks <paramref name="binder"/> in, storing the damage its later turns replay.</summary>
    internal static void Start(
        Creature binder,
        Creature victim,
        PokemonAttack move,
        int damage,
        IBattleRules rules,
        IBattleEventEmitter? emitter
    )
    {
        victim.Battle.BindingTurnsRemaining = rules.RollBindingTurns();
        binder.Battle.BindingMove = move;
        binder.Battle.BindingTarget = victim;
        binder.Battle.BindingDamage = damage;
        emitter?.Emit(
            new BindingStarted(victim.Name, victim.Id, move.Base.Name ?? "", rules.TrapStartLine)
        );
    }
}

/// <summary>Pay Day: scatter coins on a hit (collected after the battle).</summary>
public sealed class PayDayEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.PayDay;

    public void Apply(MoveEffectContext ctx)
    {
        int amount = ctx.Rules.PayDayCoinMultiplier * ctx.Source.Level;
        ctx.Coins.Add(ctx.Side, amount);
        ctx.Emitter?.Emit(new CoinsScattered(ctx.Source.Name, ctx.Source.Id, amount));
    }
}

/// <summary>Recoil (Take Down, Double-Edge): the user takes back a fraction of the damage it dealt.</summary>
public sealed class RecoilEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Recoil;

    public void Apply(MoveEffectContext ctx)
    {
        if (ctx.Damage > 0 && ctx.Source.IsAlive())
        {
            int recoil = ctx.Rules.CalculateRecoilDamage(ctx.Damage);
            ctx.Source.Attributes.ReceiveDamage(recoil);
            ctx.Emitter?.Emit(
                new RecoilDamage(ctx.Source.Name, ctx.Source.Id, recoil, ctx.Source.Attributes.HP)
            );
        }
    }
}

/// <summary>Disable: lock one of the target's moves out of selection for several turns.</summary>
public sealed class DisableEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Disable;

    public void Apply(MoveEffectContext ctx)
    {
        if (!ctx.Target.IsAlive())
            return;

        var locked = ctx.Target.Battle.DisableTurnsRemaining > 0 ? null : PickMove(ctx);
        if (locked is null)
        {
            MoveFailureEvents.Emit(ctx, ctx.Rules.PrimaryEffectFailureAnnouncement, ctx.Target);
            return;
        }

        ctx.Target.Battle.DisabledMove = locked;
        ctx.Target.Battle.DisableTurnsRemaining = ctx.Rules.RollDisableTurns();
        ctx.Emitter?.Emit(new MoveDisabled(ctx.Target.Name, ctx.Target.Id, locked.Base.Name ?? ""));
    }

    private static PokemonAttack? PickMove(MoveEffectContext ctx)
    {
        var target = ctx.Target;
        switch (ctx.Rules.DisableTarget)
        {
            case DisableTarget.RandomMoveWithPp:
                var withPp = target.MoveSet.Where(m => m.PowerPointsCurrent > 0).ToList();
                return withPp.Count == 0 ? null : withPp[ctx.Rng.Next(withPp.Count)];
            case DisableTarget.LastMoveUsed:
                var last = target.LastMoveBesidesStruggle;
                return
                    target.MoveSet.FirstOrDefault(m => m.Base.Id == last?.Id)
                        is { PowerPointsCurrent: > 0 } slot
                    ? slot
                    : null;
            default:
                throw new ArgumentOutOfRangeException(nameof(ctx), ctx.Rules.DisableTarget, null);
        }
    }
}

/// <summary>Counter: strike back with double the shared last damage, keyed on the foe's last move.</summary>
public sealed class CounterEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Counter;

    public void Apply(MoveEffectContext ctx)
    {
        // Qualification, the shared last damage and immunity: GENERATION_SEAMS.md §2 (Counter).
        if (Qualifies(ctx.Target, ctx.Rules, ctx.FoeMoves, ctx.LastDamage))
            ctx.DealDamage(ctx.Rules.CounterDamage(ctx.LastDamage.Value), 1.0, false);
        else
            ctx.Emitter?.Emit(MoveFailureEvents.Miss(ctx.Rules, ctx.Source, ctx.Attack.Name ?? ""));
    }

    internal static bool Qualifies(
        Creature target,
        IBattleRules rules,
        MoveRecord foeMoves,
        LastDamage lastDamage
    ) =>
        target.IsAlive()
        && lastDamage.Value > 0
        && rules.CounterQualifies(foeMoves.Selected, foeMoves.Loaded, foeMoves.BideReleased);
}

/// <summary>Mist: the opponent can't lower the user's stats while it lasts.</summary>
public sealed class MistEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Mist;

    public void Apply(MoveEffectContext ctx)
    {
        // Self-targeting; the opponent's stat-drops are then blocked in TryApplyStatEffect.
        if (ctx.Source.Battle.HasMist)
        {
            MoveFailureEvents.EmitAlreadyActive(ctx);
            return;
        }

        Guards.Raise(ctx.Source.Battle, GuardEffect.Mist, ctx.Rules);
        ctx.Emitter?.Emit(new MistApplied(ctx.Source.Name, ctx.Source.Id));
    }
}

/// <summary>Reflect: doubles the user's guarded stat while it lasts.</summary>
public sealed class ReflectEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Reflect;

    public void Apply(MoveEffectContext ctx)
    {
        if (ctx.Source.Battle.HasReflect)
        {
            MoveFailureEvents.EmitAlreadyActive(ctx);
            return;
        }

        Guards.Raise(ctx.Source.Battle, GuardEffect.Reflect, ctx.Rules);
        ctx.Emitter?.Emit(new ScreenApplied(ctx.Source.Name, ctx.Source.Id, "Reflect"));
    }
}

/// <summary>Light Screen: doubles the user's guarded stat while it lasts.</summary>
public sealed class LightScreenEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.LightScreen;

    public void Apply(MoveEffectContext ctx)
    {
        if (ctx.Source.Battle.HasLightScreen)
        {
            MoveFailureEvents.EmitAlreadyActive(ctx);
            return;
        }

        Guards.Raise(ctx.Source.Battle, GuardEffect.LightScreen, ctx.Rules);
        ctx.Emitter?.Emit(new ScreenApplied(ctx.Source.Name, ctx.Source.Id, "Light Screen"));
    }
}

/// <summary>Focus Energy: self-targeting crit modifier (Gen 1's bugged ÷4).</summary>
public sealed class FocusEnergyEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.FocusEnergy;

    public void Apply(MoveEffectContext ctx)
    {
        // The bug itself lives in Gen1BattleRules.GetCritChance.
        if (ctx.Source.Battle.HasFocusEnergy)
        {
            MoveFailureEvents.EmitAlreadyActive(ctx);
            return;
        }

        Guards.Raise(ctx.Source.Battle, GuardEffect.FocusEnergy, ctx.Rules);
        ctx.Emitter?.Emit(new FocusEnergyApplied(ctx.Source.Name, ctx.Source.Id));
    }
}

/// <summary>Heal (Recover, Soft-Boiled): restore a fraction of max HP to the user.</summary>
public sealed class HealEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Heal;

    public void Apply(MoveEffectContext ctx)
    {
        // The heal fraction is gen-variable, so it comes from the rules seam (ReceiveHealing caps at max).
        if (ctx.Source.IsAlive() && !FailsAndAnnounces(ctx))
        {
            int hpBefore = ctx.Source.Attributes.HP;
            int heal = Math.Max(
                1,
                (int)(ctx.Source.Attributes.MaxHP * ctx.Rules.RecoverHealFraction)
            );
            ctx.Source.Attributes.ReceiveHealing(heal);
            // Report the amount actually restored (ReceiveHealing caps at max), not the request.
            ctx.Emitter?.Emit(
                new Healed(
                    ctx.Source.Name,
                    ctx.Source.Id,
                    ctx.Source.Attributes.HP - hpBefore,
                    ctx.Source.Attributes.HP
                )
            );
        }
    }

    /// <summary>The HP check Recover, Soft-Boiled and Rest share; emits the failure line when it fails.</summary>
    internal static bool FailsAndAnnounces(MoveEffectContext ctx)
    {
        if (!ctx.Rules.HealFails(ctx.Source.Attributes.HP, ctx.Source.Attributes.MaxHP))
            return false;
        MoveFailureEvents.Emit(ctx, ctx.Rules.HealFailureAnnouncement, ctx.Source);
        return true;
    }
}

/// <summary>Mimic: the slot becomes a picked or random move of the target's for the rest of the battle.</summary>
public sealed class MimicEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Mimic;

    /// <summary>The target's moves Mimic may copy, in slot order (<see cref="IBattleRules.MimicCanCopy"/>).</summary>
    public static IReadOnlyList<Attack> Copyable(Creature target, IBattleRules rules) =>
        target.MoveSet.Select(m => m.Base).Where(rules.MimicCanCopy).ToList();

    public void Apply(MoveEffectContext ctx)
    {
        var slot = WriteSlot(ctx);
        var chosen = slot is null ? null : Pick(ctx);
        if (
            slot is null
            || chosen is null
            || ctx.Rules.MimicFailsOnKnownMove
                && ctx.Source.MoveSet.Any(m => m.Base.Id == chosen.Id)
        )
        {
            MoveFailureEvents.Emit(ctx, ctx.Rules.CopyingMoveFailureAnnouncement, ctx.Target);
            return;
        }

        ctx.Source.RecordMimicSwap(slot, ctx.Rules.MimicCopyPp is not null);
        slot.Base = chosen;
        if (ctx.Rules.MimicCopyPp is { } pp)
            slot.PowerPointsCurrent = pp;
        ctx.Emitter?.Emit(new MimicLearned(ctx.Source.Name, ctx.Source.Id, chosen.Name ?? ""));
    }

    private static PokemonAttack? WriteSlot(MoveEffectContext ctx) =>
        ctx.Rules.MimicWritesInto switch
        {
            MimicSlot.CallingSlot => ctx.MoveSlot,
            MimicSlot.OwnMimicSlot => ctx.Source.MoveSet.LastOrDefault(m =>
                m.Base.Effect == MoveEffect.Mimic
            ),
            _ => throw new ArgumentOutOfRangeException(
                nameof(ctx),
                ctx.Rules.MimicWritesInto,
                null
            ),
        };

    private static Attack? Pick(MoveEffectContext ctx)
    {
        if (ctx.Rules.MimicPickFor(ctx.Side) == MimicPick.TargetsLastMove)
            return ctx.Target.LastMoveBesidesStruggle is { } last && ctx.Rules.MimicCanCopy(last)
                ? last
                : null;
        var copyable = Copyable(ctx.Target, ctx.Rules);
        return copyable.Count == 0
            ? null
            : copyable[ctx.MimicChoice ?? ctx.Rng.Next(copyable.Count)];
    }
}

/// <summary>Transform (Ditto/Mew): the user becomes a copy of the target.</summary>
public sealed class TransformEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Transform;

    public void Apply(MoveEffectContext ctx)
    {
        // Copied and kept fields: STATE_MODEL.md §2 (Transform).
        if (!ctx.Target.IsAlive())
            return;
        if (
            ctx.Rules.TransformFailsOnTransformedTarget
            && ctx.Target.Battle.TransformedFrom is not null
        )
        {
            MoveFailureEvents.Emit(ctx, ctx.Rules.CopyingMoveFailureAnnouncement, ctx.Target);
            return;
        }

        var user = ctx.Source;
        var target = ctx.Target;
        var copies = ctx.Rules.TransformCopies;
        user.SnapshotIdentityForMutation();
        user.Battle.TransformedFrom = TransformSource.Of(target);
        if (copies.HasFlag(TransformCopiedTraits.Types))
        {
            user.Type1 = target.Type1;
            user.Type2 = target.Type2;
        }
        if (copies.HasFlag(TransformCopiedTraits.Species))
        {
            user.SpeciesId = target.SpeciesId;
            user.BaseSpeed = target.BaseSpeed;
        }
        if (copies.HasFlag(TransformCopiedTraits.Stats))
        {
            user.Attributes.Attack = target.Attributes.Attack;
            user.Attributes.Defense = target.Attributes.Defense;
            user.Attributes.Special = target.Attributes.Special;
            user.Attributes.Speed = target.Attributes.Speed;
        }
        if (copies.HasFlag(TransformCopiedTraits.Stages))
            user.Battle.Stages = target.Battle.Stages.Copy();
        if (copies.HasFlag(TransformCopiedTraits.Stats))
            StoredStats.AfterTransform(user, target, ctx.Rules);
        // Copy-on-write swap: see the MoveSet field comment on Creature.
        if (copies.HasFlag(TransformCopiedTraits.Moves))
            user.SetMoveSet(
                target.MoveSet.Select(copied => new PokemonAttack(copied.Base)
                {
                    PowerPointsCurrent = ctx.Rules.TransformedMovePp(copied.Base),
                })
            );
        if (ctx.Rules.TransformClearsUsersDisable)
        {
            user.Battle.DisabledMove = null;
            user.Battle.DisableTurnsRemaining = 0;
        }
        ctx.Emitter?.Emit(
            new TransformedInto(user.Name, user.Id, target.Name, target.Id, target.SpeciesId)
        );
    }
}

/// <summary>Conversion: the user takes new types (<see cref="IBattleRules.ConversionSource"/>).</summary>
public sealed class ConversionEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Conversion;

    public void Apply(MoveEffectContext ctx)
    {
        if (ctx.Rules.ConversionSource == ConversionSource.TargetsTypes && !ctx.Target.IsAlive())
            return;
        if (NewTypes(ctx) is not { } types)
        {
            MoveFailureEvents.Emit(ctx, ctx.Rules.CopyingMoveFailureAnnouncement, ctx.Target);
            return;
        }

        // Snapshot first so Transform-then-Conversion still restores the true original at battle end.
        ctx.Source.SnapshotIdentityForMutation();
        ctx.Source.Type1 = types.Type1;
        ctx.Source.Type2 = types.Type2;
        ctx.Emitter?.Emit(
            new ConvertedType(
                ctx.Source.Name,
                ctx.Source.Id,
                ctx.Target.Name,
                ctx.Target.Id,
                types.Type1 ?? DamageType.Normal,
                ctx.Rules.ConversionLine
            )
        );
    }

    private static (DamageType? Type1, DamageType? Type2)? NewTypes(MoveEffectContext ctx)
    {
        var user = ctx.Source;
        switch (ctx.Rules.ConversionSource)
        {
            case ConversionSource.TargetsTypes:
                return (ctx.Target.Type1, ctx.Target.Type2);
            case ConversionSource.OwnMoveType:
                var fresh = user
                    .MoveSet.Select(m => m.Base.DamageType)
                    .Where(t => t != user.Type1 && t != user.Type2)
                    .ToList();
                return fresh.Count == 0 ? null : (fresh[ctx.Rng.Next(fresh.Count)], null);
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(ctx),
                    ctx.Rules.ConversionSource,
                    null
                );
        }
    }
}

/// <summary>Rest: sleep for a fixed number of turns over any status, then heal. See GENERATION_SEAMS.md §2 (Rest).</summary>
public sealed class RestEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Rest;

    public void Apply(MoveEffectContext ctx)
    {
        var user = ctx.Source;
        bool hadStatus = user.Battle.Status != StatusCondition.None;
        if (HealEffect.FailsAndAnnounces(ctx))
            return;
        if (hadStatus && !ctx.Rules.RestReplacesStatus)
        {
            MoveFailureEvents.Emit(ctx, ctx.Rules.HealFailureAnnouncement, user);
            return;
        }
        StoredStats.BeforeStatusCure(
            user,
            ctx.Rules.RestRecomputesStats
                ? StatusCureStoredStats.Recompute
                : StatusCureStoredStats.Keep,
            ctx.Rules
        );
        user.Battle.ReplaceStatus(StatusCondition.Sleep, ctx.Rules.RestKeepsBadPoison);
        user.Battle.SleepTurns = ctx.Rules.RestSleepTurns;
        ctx.Emitter?.Emit(new Rested(user.Name, user.Id, ctx.Rules.RestLine, hadStatus));

        int hpBefore = user.Attributes.HP;
        user.Attributes.ReceiveHealing((int)(user.Attributes.MaxHP * ctx.Rules.RestHealFraction));
        ctx.Emitter?.Emit(
            new Healed(user.Name, user.Id, user.Attributes.HP - hpBefore, user.Attributes.HP)
        );
    }
}

/// <summary>Substitute: spend HP to raise a decoy that soaks the foe's hits.</summary>
public sealed class SubstituteEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Substitute;

    public void Apply(MoveEffectContext ctx)
    {
        // Cost, decoy HP and the exact-cost KO: GENERATION_SEAMS.md §2 (Substitute).
        var failure = ctx.Rules.SubstituteFailureAnnouncement;
        if (ctx.Source.Battle.SubstituteHp > 0)
        {
            ctx.Emitter?.Emit(SubstituteStrikes.FailureLine(failure, ctx.Source, alreadyUp: true));
            return;
        }
        int cost = ctx.Rules.SubstituteCost(ctx.Source.Attributes.MaxHP);
        ctx.Source.Battle.SubstituteRemnant = cost;
        int hp = ctx.Source.Attributes.HP;
        if (hp < cost || (hp == cost && ctx.Rules.SubstituteFailsAtExactCost))
        {
            ctx.Emitter?.Emit(SubstituteStrikes.FailureLine(failure, ctx.Source, alreadyUp: false));
            return;
        }
        ctx.Source.Attributes.ReceiveDamage(cost);
        // A decoy that survives at 0 is stored one higher, so SubstituteHp 0 still means none.
        ctx.Source.Battle.SubstituteHp = ctx.Rules.DecoySurvivesAtZero ? cost + 1 : cost;
        ctx.Emitter?.Emit(
            SubstituteStrikes.SetupLine(
                ctx.Rules.SubstituteSetupAnnouncement,
                ctx.Source,
                ctx.Source.Battle.SubstituteHp
            )
        );
    }
}

/// <summary>Splash: does nothing but print its line.</summary>
public sealed class SplashEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Splash;

    public void Apply(MoveEffectContext ctx) =>
        ctx.Emitter?.Emit(new SplashResolved(ctx.Source.Name, ctx.Source.Id, ctx.Rules.SplashLine));
}

/// <summary>Roar / Whirlwind: end a wild battle — the target is scared off and flees.</summary>
public sealed class ForceFleeEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.ForceFlee;

    public void Apply(MoveEffectContext ctx)
    {
        // Elite/Boss encounters are non-escapable (the trainer analog); see GENERATION_SEAMS.md §2.
        if (!ctx.BattleEscapable && ctx.Rules.ForceFleeFailsVsTrainer)
        {
            ctx.Emitter?.Emit(
                MoveFailureEvents.For(
                    ctx.Rules,
                    ctx.Rules.ForceFleeTrainerFailureAnnouncement,
                    ctx.Source,
                    ctx.Target,
                    ctx.Attack.Name ?? "",
                    UnaffectedCause.ForceFlee
                )
            );
            return;
        }

        if (!ctx.Rules.ForceFleeSucceeds(ctx.Source.Level, ctx.Target.Level, ctx.Rng))
        {
            ctx.Emitter?.Emit(
                MoveFailureEvents.For(
                    ctx.Rules,
                    ctx.Rules.ForceFleeWildFailureAnnouncement,
                    ctx.Source,
                    ctx.Target,
                    ctx.Attack.Name ?? "",
                    UnaffectedCause.ForceFlee
                )
            );
            return;
        }

        // Wild battle (escapable): the targeted creature is scared off — the Battle loop sees HasFled and ends.
        if (ctx.Target.IsAlive())
            ctx.Target.Battle.FledFromMove = ctx.Attack.Name ?? "";
    }
}

/// <summary>Teleport: the user flees a wild battle, under Roar's level check. See GENERATION_SEAMS.md §2.</summary>
public sealed class TeleportEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Teleport;

    public void Apply(MoveEffectContext ctx)
    {
        bool blocked = !ctx.BattleEscapable && ctx.Rules.ForceFleeFailsVsTrainer;
        if (blocked || !ctx.Rules.ForceFleeSucceeds(ctx.Source.Level, ctx.Target.Level, ctx.Rng))
        {
            ctx.Emitter?.Emit(
                MoveFailureEvents.For(
                    ctx.Rules,
                    ctx.Rules.TeleportFailureAnnouncement,
                    ctx.Source,
                    ctx.Target,
                    ctx.Attack.Name ?? "",
                    UnaffectedCause.ForceFlee
                )
            );
            return;
        }

        ctx.Source.Battle.FledFromMove = ctx.Attack.Name ?? "";
    }
}

/// <summary>Confuse: confuse the target (pure or as a secondary on a damaging move).</summary>
public sealed class ConfuseEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Confuse;

    public void Apply(MoveEffectContext ctx)
    {
        if (!ctx.Target.IsAlive())
            return;

        bool isDedicatedConfusionMove = ctx.Attack.BaseDamage == 0;
        bool substituteStops = isDedicatedConfusionMove
            ? ctx.Rules.SubstituteStopsPureStatusMove(ctx.Attack)
            : ctx.Rules.SubstituteStopsSecondary(SecondaryEffectKind.Confuse);
        if (ctx.TargetShieldedBySubstitute && substituteStops)
            return;

        // Only a dedicated move announces a kept confusion.
        if (ctx.Target.Battle.ConfusedTurns > 0 && !ctx.Rules.RunningConfusionRerolls)
        {
            if (isDedicatedConfusionMove)
            {
                BattleEvent announcement = ctx.Rules.RedundantConfusionAnnouncement switch
                {
                    RedundantConfuseAnnouncement.AlreadyConfused => new ConfusionAlready(
                        ctx.Target.Name,
                        ctx.Target.Id
                    ),
                    _ => new MoveFailed(), // FailedGeneric (Gen 1): "But it failed!"
                };
                ctx.Emitter?.Emit(announcement);
            }
            return;
        }

        int chance = ctx.Rules.GetSecondaryEffectChance(ctx.Attack, SecondaryEffectKind.Confuse);
        if (ctx.Rules.SecondaryHits(chance, ctx.Rng))
        {
            ctx.Target.Battle.ConfusedTurns = ctx.Rules.RollConfusionTurns();
            ctx.Emitter?.Emit(new ConfusionStarted(ctx.Target.Name, ctx.Target.Id));
        }
    }
}

/// <summary>The registry of post-damage move effects, keyed by the move effect that drives each.</summary>
public static class MoveEffects
{
    /// <summary>Every post-damage effect. Adding an effect here makes it routable — no second map to sync.</summary>
    public static readonly IReadOnlyList<IMoveEffect> All = new IMoveEffect[]
    {
        new HazeEffect(),
        new FlinchEffect(),
        new LeechSeedEffect(),
        new BindingEffect(),
        new PayDayEffect(),
        new RecoilEffect(),
        new DisableEffect(),
        new CounterEffect(),
        new MistEffect(),
        new ReflectEffect(),
        new LightScreenEffect(),
        new FocusEnergyEffect(),
        new HealEffect(),
        new MimicEffect(),
        new TransformEffect(),
        new ConversionEffect(),
        new RestEffect(),
        new SubstituteEffect(),
        new SplashEffect(),
        new ConfuseEffect(),
        new ForceFleeEffect(),
        new TeleportEffect(),
    };

    // Effect → effect, derived from All so each effect's own Effect is the single source of truth:
    // an effect added to All is routable here without touching a second, hand-synced map.
    private static readonly IReadOnlyDictionary<MoveEffect, IMoveEffect> ByEffect =
        All.ToDictionary(e => e.Effect);

    /// <summary>The effect that drives <paramref name="effect"/>, or null if it has no post-damage effect.</summary>
    public static IMoveEffect? For(MoveEffect effect) =>
        ByEffect.TryGetValue(effect, out var moveEffect) ? moveEffect : null;
}
