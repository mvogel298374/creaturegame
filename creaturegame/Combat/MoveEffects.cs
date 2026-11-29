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

    /// <summary>
    /// True while a foe-directed secondary should be blocked because the Target was hiding behind a
    /// Substitute when the move connected (Gen 1: the decoy shields the user from confusion here).
    /// </summary>
    public required bool TargetShieldedBySubstitute { get; init; }

    /// <summary>Whether a flee move can end this battle (false for Elite/Boss); see GENERATION_SEAMS.md §2.</summary>
    public bool BattleEscapable { get; init; } = true;

    /// <summary>The index into <see cref="MimicEffect.Copyable"/> the user picked; null means a random slot.</summary>
    public int? MimicChoice { get; init; }

    /// <summary>
    /// Applies damage to the Target through <see cref="AttackAction"/>'s shared helper (Substitute soak +
    /// Bide accumulation + the shared last damage). Signature mirrors <c>DealDamageToTarget</c>:
    /// (damage, effectiveness, isCrit) → true when the real creature took the hit.
    /// </summary>
    public required Func<int, double, bool, bool> DealDamage { get; init; }

    /// <summary>The last damage either side's move produced (pokered's <c>wDamage</c>).</summary>
    public required LastDamage LastDamage { get; init; }

    /// <summary>The foe's last selected and loaded move, for Counter.</summary>
    public required MoveRecord FoeMoves { get; init; }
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

/// <summary>
/// Haze: wipe both combatants' stat stages and volatile state (confusion, Disable, Mist, Focus Energy,
/// Leech Seed, Reflect/Light Screen), but cure the major status only on the <em>target</em> — the user's
/// own status (and an active Transform/Mimic on either side) is left alone. See
/// <see cref="Creature.ResetForHaze"/> for the pokered citation.
/// </summary>
public sealed class HazeEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Haze;

    public void Apply(MoveEffectContext ctx)
    {
        ctx.Source.ResetForHaze(preserveMajorStatus: true);
        ctx.Target.ResetForHaze(preserveMajorStatus: false);
        StoredStats.AfterHaze(ctx.Source, ctx.Rules);
        StoredStats.AfterHaze(ctx.Target, ctx.Rules);
        ctx.Emitter?.Emit(new HazeClearedStages());
    }
}

/// <summary>Flinch: a chance (on a damaging move) to make the target lose its turn this round.</summary>
public sealed class FlinchEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Flinch;

    public void Apply(MoveEffectContext ctx)
    {
        // A Substitute shields the target from flinch — pokered's FlinchSideEffect opens with CheckTargetSubstitute
        // and returns if one is up. The hit that BREAKS the decoy shields too: the snapshot is taken at impact,
        // matching AttackSubstitute zeroing the attacker's move effect on a break.
        if (ctx.Target.IsAlive() && !ctx.TargetShieldedBySubstitute)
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
        ctx.Emitter?.Emit(
            MoveFailureEvents.For(
                ctx.Rules.LeechSeedFailureAnnouncement(failure),
                ctx.Source,
                ctx.Target,
                ctx.Attack.Name ?? "",
                UnaffectedCause.StatusMove
            )
        );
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
        emitter?.Emit(new BindingStarted(victim.Name, victim.Id, move.Base.Name ?? ""));
    }
}

/// <summary>Pay Day: scatter coins on a hit (collected after the battle).</summary>
public sealed class PayDayEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.PayDay;

    public void Apply(MoveEffectContext ctx)
    {
        // Coins are collected after the battle — no economy yet, so the event is the whole mechanic.
        ctx.Emitter?.Emit(
            new CoinsScattered(
                ctx.Source.Name,
                ctx.Source.Id,
                ctx.Rules.PayDayCoinMultiplier * ctx.Source.Level
            )
        );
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
        // Gen 1: a random PP-bearing move; fails if one is already disabled or none qualifies.
        if (ctx.Target.IsAlive() && ctx.Target.Battle.DisableTurnsRemaining == 0)
        {
            var disableable = ctx.Target.MoveSet.Where(m => m.PowerPointsCurrent > 0).ToList();
            if (disableable.Count > 0)
            {
                var locked = disableable[ctx.Rng.Next(disableable.Count)];
                ctx.Target.Battle.DisabledMove = locked;
                ctx.Target.Battle.DisableTurnsRemaining = ctx.Rules.RollDisableTurns();
                ctx.Emitter?.Emit(
                    new MoveDisabled(ctx.Target.Name, ctx.Target.Id, locked.Base.Name ?? "")
                );
            }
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
            ctx.Emitter?.Emit(
                new MoveMissed(ctx.Source.Name, ctx.Source.Id, ctx.Attack.Name ?? "")
            );
    }

    internal static bool Qualifies(
        Creature target,
        IBattleRules rules,
        MoveRecord foeMoves,
        LastDamage lastDamage
    ) =>
        target.IsAlive()
        && lastDamage.Value > 0
        && rules.CounterQualifies(foeMoves.Selected, foeMoves.Loaded);
}

/// <summary>Mist: the opponent can't lower the user's stats until the battle ends.</summary>
public sealed class MistEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Mist;

    public void Apply(MoveEffectContext ctx)
    {
        // Self-targeting; the opponent's stat-drops are then blocked in TryApplyStatEffect.
        if (!ctx.Source.Battle.HasMist)
        {
            ctx.Source.Battle.HasMist = true;
            ctx.Emitter?.Emit(new MistApplied(ctx.Source.Name, ctx.Source.Id));
        }
    }
}

/// <summary>Reflect: doubles the user's Defense vs physical damage until the battle ends.</summary>
public sealed class ReflectEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Reflect;

    public void Apply(MoveEffectContext ctx)
    {
        if (!ctx.Source.Battle.HasReflect)
        {
            ctx.Source.Battle.HasReflect = true;
            ctx.Emitter?.Emit(new ScreenApplied(ctx.Source.Name, ctx.Source.Id, "Reflect"));
        }
    }
}

/// <summary>Light Screen: doubles the user's Special vs special damage until the battle ends.</summary>
public sealed class LightScreenEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.LightScreen;

    public void Apply(MoveEffectContext ctx)
    {
        if (!ctx.Source.Battle.HasLightScreen)
        {
            ctx.Source.Battle.HasLightScreen = true;
            ctx.Emitter?.Emit(new ScreenApplied(ctx.Source.Name, ctx.Source.Id, "Light Screen"));
        }
    }
}

/// <summary>Focus Energy: self-targeting crit modifier (Gen 1's bugged ÷4).</summary>
public sealed class FocusEnergyEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.FocusEnergy;

    public void Apply(MoveEffectContext ctx)
    {
        // The bug itself lives in Gen1BattleRules.GetCritChance.
        if (!ctx.Source.Battle.HasFocusEnergy)
        {
            ctx.Source.Battle.HasFocusEnergy = true;
            ctx.Emitter?.Emit(new FocusEnergyApplied(ctx.Source.Name, ctx.Source.Id));
        }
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
        ctx.Emitter?.Emit(
            MoveFailureEvents.For(
                ctx.Rules.HealFailureAnnouncement,
                ctx.Source,
                ctx.Source,
                ctx.Attack.Name ?? "",
                UnaffectedCause.StatusMove
            )
        );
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
        var copyable = Copyable(ctx.Target, ctx.Rules);
        if (ctx.MoveSlot is not { } slot || copyable.Count == 0)
        {
            ctx.Emitter?.Emit(new MoveFailed());
            return;
        }

        var chosen = copyable[ctx.MimicChoice ?? ctx.Rng.Next(copyable.Count)];
        ctx.Source.RecordMimicSwap(slot);
        slot.Base = chosen;
        ctx.Emitter?.Emit(new MimicLearned(ctx.Source.Name, ctx.Source.Id, chosen.Name ?? ""));
    }
}

/// <summary>Transform (Ditto/Mew): the user becomes a copy of the target.</summary>
public sealed class TransformEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Transform;

    public void Apply(MoveEffectContext ctx)
    {
        // Copied and kept fields: STATE_MODEL.md §2 (Transform).
        if (ctx.Target.IsAlive())
        {
            ctx.Source.SnapshotIdentityForMutation();
            ctx.Source.Battle.TransformedFrom = TransformSource.Of(ctx.Target);
            ctx.Source.Type1 = ctx.Target.Type1;
            ctx.Source.Type2 = ctx.Target.Type2;
            ctx.Source.SpeciesId = ctx.Target.SpeciesId;
            ctx.Source.BaseSpeed = ctx.Target.BaseSpeed;
            ctx.Source.Attributes.Attack = ctx.Target.Attributes.Attack;
            ctx.Source.Attributes.Defense = ctx.Target.Attributes.Defense;
            ctx.Source.Attributes.Special = ctx.Target.Attributes.Special;
            ctx.Source.Attributes.Speed = ctx.Target.Attributes.Speed;
            ctx.Source.Battle.Stages = ctx.Target.Battle.Stages.Copy();
            StoredStats.AfterTransform(ctx.Source, ctx.Target, ctx.Rules);
            // Copy-on-write: build the copied moveset, then swap it onto Source via the engine entry
            // point so a concurrent CHECK POKEMON read never enumerates a half-built list (see the
            // MoveSet field comment on Creature).
            ctx.Source.SetMoveSet(
                ctx.Target.MoveSet.Select(copied => new PokemonAttack(copied.Base)
                {
                    PowerPointsCurrent = Math.Min(5, copied.Base.PowerPointsMax),
                })
            );
            ctx.Emitter?.Emit(
                new TransformedInto(
                    ctx.Source.Name,
                    ctx.Source.Id,
                    ctx.Target.Name,
                    ctx.Target.Id,
                    ctx.Target.SpeciesId
                )
            );
        }
    }
}

/// <summary>Conversion: the user copies the target's types onto itself (Gen 1 behavior).</summary>
public sealed class ConversionEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Conversion;

    public void Apply(MoveEffectContext ctx)
    {
        // Snapshot first so Transform-then-Conversion still restores the true original at battle end.
        if (ctx.Target.IsAlive())
        {
            ctx.Source.SnapshotIdentityForMutation();
            ctx.Source.Type1 = ctx.Target.Type1;
            ctx.Source.Type2 = ctx.Target.Type2;
            ctx.Emitter?.Emit(
                new ConvertedType(
                    ctx.Source.Name,
                    ctx.Source.Id,
                    ctx.Source.Type1 ?? DamageType.Normal
                )
            );
        }
    }
}

/// <summary>Rest: fully restore HP, cure status, then force sleep for a fixed number of turns.</summary>
public sealed class RestEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Rest;

    public void Apply(MoveEffectContext ctx)
    {
        if (HealEffect.FailsAndAnnounces(ctx))
            return;
        int restored = ctx.Source.Attributes.MaxHP - ctx.Source.Attributes.HP;
        ctx.Source.Attributes.ReceiveHealing(restored); // heals exactly to full
        StoredStats.BeforeStatusCure(
            ctx.Source,
            ctx.Rules.RestRecomputesStats
                ? StatusCureStoredStats.Recompute
                : StatusCureStoredStats.Keep,
            ctx.Rules
        );
        // Sleep overwrites any prior major status (Gen 1 allows only one) — Rest's documented cure.
        ctx.Source.Battle.Status = StatusCondition.Sleep;
        ctx.Source.Battle.SleepTurns = ctx.Rules.RestSleepTurns;
        ctx.Emitter?.Emit(
            new Healed(ctx.Source.Name, ctx.Source.Id, restored, ctx.Source.Attributes.HP)
        );
        ctx.Emitter?.Emit(new StatusApplied(ctx.Source.Name, ctx.Source.Id, StatusCondition.Sleep));
    }
}

/// <summary>Substitute: spend ¼ max HP to raise a decoy that soaks the foe's hits.</summary>
public sealed class SubstituteEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Substitute;

    public void Apply(MoveEffectContext ctx)
    {
        // Cost, decoy HP and the exact-cost KO: GEN_DIFFERENCES.md → Gen 1 Status Quirks (Substitute).
        var failure = ctx.Rules.SubstituteFailureAnnouncement;
        if (ctx.Source.Battle.SubstituteHp > 0)
        {
            ctx.Emitter?.Emit(SubstituteStrikes.FailureLine(failure, ctx.Source, alreadyUp: true));
            return;
        }
        int cost = ctx.Source.Attributes.MaxHP / 4;
        ctx.Source.Battle.SubstituteRemnant = cost;
        if (ctx.Source.Attributes.HP < cost)
        {
            ctx.Emitter?.Emit(SubstituteStrikes.FailureLine(failure, ctx.Source, alreadyUp: false));
            return;
        }
        ctx.Source.Attributes.ReceiveDamage(cost);
        ctx.Source.Battle.SubstituteHp = cost + 1;
        ctx.Emitter?.Emit(
            SubstituteStrikes.SetupLine(
                ctx.Rules.SubstituteSetupAnnouncement,
                ctx.Source,
                ctx.Source.Battle.SubstituteHp
            )
        );
    }
}

/// <summary>Splash: does nothing by design — Gen 1's "But nothing happened!".</summary>
public sealed class SplashEffect : IMoveEffect
{
    public MoveEffect Effect => MoveEffect.Splash;

    public void Apply(MoveEffectContext ctx)
    {
        // No-op by design; invariant across generations, so it stays inline rather than on the seam.
        ctx.Emitter?.Emit(new ButNothingHappened(ctx.Source.Name, ctx.Source.Id));
    }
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
        // Confusion is independent of major status (both can apply) and doesn't stack (Gen 1: only if not
        // already confused). EffectChance gates secondary confusion on damaging moves (Psybeam 10%); pure
        // confusion moves (Supersonic, Confuse Ray) have no chance ⇒ always land. A Substitute shields the
        // foe's confusion while it stands (Gen 1).
        if (!ctx.Target.IsAlive() || ctx.TargetShieldedBySubstitute)
            return;

        // Already confused: never re-rolled (pokered checks CONFUSED first); only a dedicated move announces it.
        if (ctx.Target.Battle.ConfusedTurns > 0)
        {
            bool isDedicatedConfusionMove = ctx.Attack.BaseDamage == 0;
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
