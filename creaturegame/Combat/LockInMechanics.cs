using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>
/// Everything a lock-in mechanic needs to run one turn of its move, without reaching into
/// <see cref="AttackAction"/>'s internals. The mechanic mutates <see cref="Source"/>'s lock-in state,
/// emits its own events, and (for Bide) returns the damage for the action to deal.
/// </summary>
public sealed class LockInContext
{
    public required Creature Source { get; init; }
    public required Creature Target { get; init; }
    public required PokemonAttack Move { get; init; }
    public required string MoveName { get; init; }
    public required IBattleRules Rules { get; init; }
    public IBattleEventEmitter? Emitter { get; init; }

    /// <summary>True when this turn continues an already-started lock: "carry it on", not "begin the lock".</summary>
    public required bool IsContinuation { get; init; }

    /// <summary>The slot that paid this move's PP: the calling Metronome or Mirror Move slot, else <see cref="Move"/>.</summary>
    public required PokemonAttack PpSlot { get; init; }

    /// <summary>Whether the user spends PP at all: the player always, the opponent per <see cref="IBattleRules.OpponentPaysPp"/>.</summary>
    public required bool PaysPp { get; init; }

    public LastDamage LastDamage { get; init; } = new();

    public MoveRecord OwnMoves { get; init; } = new();

    /// <summary>Set before <see cref="ILockInMechanic.OnTurnEnd"/> when the move did not connect.</summary>
    public bool Missed { get; set; }
}

/// <summary>Whether the turn keeps running the normal attack pipeline after a lock-in hook.</summary>
public enum LockInFlow
{
    /// <summary>Keep going — announce the move / run the normal attack.</summary>
    Proceed,

    /// <summary>The mechanic finished the turn here (a charge, any Bide turn, a binding replay).</summary>
    Halt,

    /// <summary>Keep going without "MoveUsed" and without recording the last move.</summary>
    ProceedUnannounced,

    /// <summary>Keep going with "MoveUsed" but without recording the last move.</summary>
    ProceedUnrecorded,
}

/// <summary>A lock-in hook's decision; with Halt, the damage Bide unleashes or a binding continuation replays.</summary>
public readonly record struct LockInResult(LockInFlow Flow, int Damage = 0, bool ReplaysHit = false)
{
    public static readonly LockInResult Proceed = new(LockInFlow.Proceed);
    public static readonly LockInResult Halt = new(LockInFlow.Halt);
    public static readonly LockInResult ProceedUnannounced = new(LockInFlow.ProceedUnannounced);
    public static readonly LockInResult ProceedUnrecorded = new(LockInFlow.ProceedUnrecorded);

    public static LockInResult Unleash(int damage) => new(LockInFlow.Halt, damage);

    public static LockInResult Replay(int damage) => new(LockInFlow.Halt, damage, ReplaysHit: true);
}

/// <summary>
/// A move that, once started, auto-repeats (Battle force-selects it). The four Gen 1 lock-ins (two-turn, rampage, rage, bide) differ sharply turn-to-turn — one
/// charges then strikes, one stores then unleashes, two strike every turn — so each owns its own
/// charge/store/attack/end behaviour through these hooks rather than being branched inline in
/// <see cref="AttackAction"/>.
/// </summary>
public interface ILockInMechanic
{
    /// <summary>The move effect this mechanic drives.</summary>
    MoveEffect Effect { get; }

    /// <summary>
    /// The move to force this turn while <paramref name="c"/> is locked into this mechanic, or null
    /// when it isn't. Battle uses this to bypass <see cref="IBattleInput"/> for a locked combatant.
    /// </summary>
    PokemonAttack? ForcedMove(Creature c, IBattleRules rules);

    /// <summary>Whether the creature is mid-lock (a continuation turn). Defaults to "has a forced move."</summary>
    bool IsLockedIn(Creature c, IBattleRules rules) => ForcedMove(c, rules) != null;

    /// <summary>Runs before "MoveUsed" and decides whether the turn ends here, is announced, or goes on unannounced.</summary>
    LockInResult OnCommit(LockInContext ctx) => LockInResult.Proceed;

    /// <summary>Runs after any announcement: Proceed runs the normal attack, Halt ends the turn with the mechanic's own damage, if any.</summary>
    LockInResult OnRelease(LockInContext ctx) => LockInResult.Proceed;

    /// <summary>After the move connects and its post-damage effects run, unless a Substitute break cancels them.</summary>
    void OnConnect(LockInContext ctx) { }

    /// <summary>After the attack resolves (hit OR miss): finalize the lock — rampage self-confuse.</summary>
    void OnTurnEnd(LockInContext ctx) { }
}

/// <summary>Two-turn moves (Fly, Dig, Sky Attack…): charge turn winds up, release turn strikes.</summary>
public sealed class TwoTurnMechanic : ILockInMechanic
{
    public MoveEffect Effect => MoveEffect.TwoTurn;

    public PokemonAttack? ForcedMove(Creature c, IBattleRules rules) =>
        c.Battle.IsTwoTurnCharging ? c.Battle.ChargingMove : null;

    public LockInResult OnCommit(LockInContext ctx)
    {
        if (!ctx.IsContinuation)
        {
            if (ctx.Rules.SkipsChargeTurn(ctx.Move.Base))
                return LockInResult.Proceed;
            // Charge turn: wind up and defer the strike to next turn.
            ctx.Source.Battle.IsTwoTurnCharging = true;
            ctx.Source.Battle.ChargingMove = ctx.Move;
            if (ctx.PaysPp && ctx.Rules.TwoTurnMovePaysPpOn == TwoTurnTurn.ReleaseTurn)
            {
                ctx.PpSlot.PowerPointsCurrent++;
                ctx.Source.Battle.ChargePpSlot = ctx.PpSlot;
            }
            if (ctx.Rules.TwoTurnMoveRecordedOn == TwoTurnTurn.ChargeTurn)
                ctx.Source.Battle.LastMoveUsed = ctx.Move.Base;
            var away = ctx.Rules.ChargeGrantsSemiInvulnerability(ctx.Move.Base);
            if (away != SemiInvulnerability.None)
                ctx.Source.Battle.SemiInvulnerability = away;
            ctx.Emitter?.Emit(new ChargingUp(ctx.Source.Name, ctx.Source.Id, ctx.MoveName, away));
            return LockInResult.Halt;
        }

        // Release turn: clear the charge, pay any PP the charge deferred, and let the attack run.
        ctx.Source.Battle.IsTwoTurnCharging = false;
        ctx.Source.Battle.ChargingMove = null;
        ctx.Source.Battle.SemiInvulnerability = SemiInvulnerability.None;
        if (ctx.Source.Battle.ChargePpSlot is { } paying)
            paying.PowerPointsCurrent--;
        ctx.Source.Battle.ChargePpSlot = null;
        return ctx.Rules.TwoTurnMoveRecordedOn == TwoTurnTurn.ChargeTurn
            ? LockInResult.ProceedUnrecorded
            : LockInResult.Proceed;
    }
}

/// <summary>Rampage (Thrash, Petal Dance): strikes every turn, then self-confuses when the lock ends.</summary>
public sealed class RampageMechanic : ILockInMechanic
{
    public MoveEffect Effect => MoveEffect.Rampage;

    public PokemonAttack? ForcedMove(Creature c, IBattleRules rules) =>
        c.Battle.RampageTurnsRemaining > 0 ? c.Battle.RampageMove : null;

    public LockInResult OnCommit(LockInContext ctx)
    {
        if (
            !ctx.IsContinuation
            || ctx.Rules.RampageRepeatAnnouncement != RampageRepeatAnnouncement.ThrashingAbout
        )
            return LockInResult.Proceed;
        ctx.Emitter?.Emit(new RampageContinues(ctx.Source.Name, ctx.Source.Id, ctx.MoveName));
        return LockInResult.ProceedUnannounced;
    }

    public LockInResult OnRelease(LockInContext ctx)
    {
        if (!ctx.IsContinuation)
        {
            ctx.Source.Battle.RampageTurnsRemaining = ctx.Rules.RollRampageTurns();
            ctx.Source.Battle.RampageMove = ctx.Move;
        }
        ctx.Source.Battle.RampageTurnsRemaining--;
        return LockInResult.Proceed;
    }

    public void OnTurnEnd(LockInContext ctx)
    {
        if (ctx.Missed && ctx.Rules.RampageMissedTurn == RampageMissedTurn.EndsRampage)
            ctx.Source.Battle.RampageTurnsRemaining = 0;
        if (ctx.Source.Battle.RampageTurnsRemaining > 0)
            return;
        ctx.Source.Battle.RampageMove = null;
        if (
            !ctx.Source.IsAlive()
            || (!ctx.Rules.RampageEndOverwritesConfusion && ctx.Source.Battle.ConfusedTurns > 0)
        )
            return;
        ctx.Source.Battle.ConfusedTurns = ctx.Rules.RollConfusionTurns();
        if (ctx.Rules.RampageEndAnnouncesConfusion)
            ctx.Emitter?.Emit(new ConfusionStarted(ctx.Source.Name, ctx.Source.Id));
    }
}

/// <summary>Rage: once started, the user is held per <see cref="IBattleRules.RageLock"/> (the on-hit Attack raise lives in the damage path).</summary>
public sealed class RageMechanic : ILockInMechanic
{
    public MoveEffect Effect => MoveEffect.Rage;

    public PokemonAttack? ForcedMove(Creature c, IBattleRules rules) =>
        rules.RageLock == RageLock.UntilUserLeaves && c.Battle.IsRaging ? c.Battle.RageMove : null;

    public LockInResult OnRelease(LockInContext ctx)
    {
        if (ctx.Rules.RageStartsBeforeHitTest)
            Start(ctx);
        return LockInResult.Proceed;
    }

    public void OnConnect(LockInContext ctx)
    {
        if (!ctx.Rules.RageStartsBeforeHitTest)
            Start(ctx);
    }

    private static void Start(LockInContext ctx)
    {
        if (ctx.IsContinuation)
            return;
        ctx.Source.Battle.IsRaging = true;
        ctx.Source.Battle.RageMove = ctx.Move;
    }
}

/// <summary>Bide: stores the damage taken, then unleashes it doubled; GENERATION_SEAMS.md §2 (Bide's turns).</summary>
public sealed class BideMechanic : ILockInMechanic
{
    public MoveEffect Effect => MoveEffect.Bide;

    public PokemonAttack? ForcedMove(Creature c, IBattleRules rules) =>
        c.Battle.BideTurnsRemaining > 0 ? c.Battle.BideMove : null;

    public LockInResult OnCommit(LockInContext ctx)
    {
        if (!ctx.IsContinuation)
            return LockInResult.Proceed;

        if (ctx.Rules.BideAccumulation == BideAccumulation.LastDamageOnOwnTurn)
            ctx.Source.Battle.BideDamageAccumulated += ctx.LastDamage.Value;
        ctx.Source.Battle.BideTurnsRemaining--;
        bool storing = ctx.Source.Battle.BideTurnsRemaining > 0;
        Announce(ctx, storing ? BideTurn.Store : BideTurn.Release);
        return storing ? LockInResult.Halt : LockInResult.ProceedUnannounced;
    }

    public LockInResult OnRelease(LockInContext ctx)
    {
        if (!ctx.IsContinuation)
        {
            ctx.Source.Battle.BideTurnsRemaining = ctx.Rules.RollBideTurns() - 1;
            ctx.Source.Battle.BideDamageAccumulated = 0;
            ctx.Source.Battle.BideMove = ctx.Move;
            ctx.LastDamage.Value = 0;
            return LockInResult.Halt;
        }

        ctx.OwnMoves.BideReleased = true;
        int unleashed = ctx.Source.Battle.BideDamageAccumulated * ctx.Rules.BideDamageMultiplier;
        ctx.Source.Battle.BideMove = null;
        bool emptyFails =
            unleashed == 0
            && ctx.Rules.BideReleaseChecks.HasFlag(BideReleaseChecks.NothingStoredFails);
        if (!emptyFails && ctx.Target.IsAlive())
            return LockInResult.Unleash(unleashed);

        ctx.Emitter?.Emit(MoveFailureEvents.Miss(ctx.Rules, ctx.Source, ctx.MoveName));
        return LockInResult.Halt;
    }

    private static void Announce(LockInContext ctx, BideTurn turn)
    {
        switch (ctx.Rules.BideAnnouncement(turn))
        {
            case BideLine.StoringEnergy:
                ctx.Emitter?.Emit(new BideStoring(ctx.Source.Name, ctx.Source.Id));
                break;
            case BideLine.UnleashedEnergy:
                ctx.Emitter?.Emit(new BideUnleashed(ctx.Source.Name, ctx.Source.Id));
                break;
        }
    }
}

/// <summary>Binding (Wrap, Bind, Clamp, Fire Spin): held per <see cref="IBattleRules.BindingLocksUser"/> while the victim's trap counter runs.</summary>
public sealed class BindingMechanic : ILockInMechanic
{
    public MoveEffect Effect => MoveEffect.Binding;

    public PokemonAttack? ForcedMove(Creature c, IBattleRules rules) =>
        rules.BindingLocksUser
        && c.Battle.BindingTarget is { } victim
        && victim.IsAlive()
        && victim.Battle.BindingTurnsRemaining > 0
            ? c.Battle.BindingMove
            : null;

    public LockInResult OnCommit(LockInContext ctx)
    {
        if (!Replays(ctx))
            return LockInResult.Proceed;
        ctx.Emitter?.Emit(new BindingContinues(ctx.Source.Name, ctx.Source.Id, ctx.MoveName));
        return LockInResult.ProceedUnannounced;
    }

    public LockInResult OnRelease(LockInContext ctx) =>
        Replays(ctx) ? LockInResult.Replay(ctx.Source.Battle.BindingDamage) : LockInResult.Proceed;

    private static bool Replays(LockInContext ctx) =>
        ctx.IsContinuation && ctx.Rules.BindingContinuationReplaysDamage;
}

/// <summary>The registry of lock-in mechanics, keyed by the move effect that drives each.</summary>
public static class LockInMechanics
{
    /// <summary>All mechanics, in the order Battle checks them for a forced move.</summary>
    public static readonly IReadOnlyList<ILockInMechanic> All = new ILockInMechanic[]
    {
        new TwoTurnMechanic(),
        new RampageMechanic(),
        new BideMechanic(),
        new RageMechanic(),
        new BindingMechanic(),
    };

    // Effect → mechanic, derived from All so each mechanic's own Effect is the single source of truth:
    // a mechanic added to All is routable here without touching a second, hand-synced map.
    private static readonly IReadOnlyDictionary<MoveEffect, ILockInMechanic> ByEffect =
        All.ToDictionary(m => m.Effect);

    /// <summary>The mechanic that drives <paramref name="effect"/>, or null if it isn't a lock-in move.</summary>
    public static ILockInMechanic? For(MoveEffect effect) =>
        ByEffect.TryGetValue(effect, out var mechanic) ? mechanic : null;
}
