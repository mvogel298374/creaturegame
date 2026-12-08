using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>Turns a <see cref="MoveFailureAnnouncement"/> from the rules seam into the event it prints.</summary>
public static class MoveFailureEvents
{
    public static BattleEvent For(
        IBattleRules rules,
        MoveFailureAnnouncement announcement,
        Creature source,
        Creature target,
        string moveName,
        UnaffectedCause cause
    ) =>
        announcement switch
        {
            MoveFailureAnnouncement.Missed => Miss(rules, source, moveName),
            MoveFailureAnnouncement.DoesntAffect => new MoveHadNoEffect(
                target.Name,
                target.Id,
                moveName
            ),
            MoveFailureAnnouncement.Unaffected => new MoveUnaffected(
                target.Name,
                target.Id,
                moveName,
                cause
            ),
            MoveFailureAnnouncement.DidntAffect => new MoveDidntAffect(
                target.Name,
                target.Id,
                moveName
            ),
            MoveFailureAnnouncement.Failed => new MoveFailed(),
            MoveFailureAnnouncement.Evaded => new MoveEvaded(target.Name, target.Id),
            MoveFailureAnnouncement.MirrorMoveFailed => new MirrorMoveFailed(
                source.Name,
                source.Id
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(announcement), announcement, null),
        };

    /// <summary>The miss line, worded by <see cref="IBattleRules.MissLine"/>.</summary>
    public static MoveMissed Miss(IBattleRules rules, Creature source, string moveName) =>
        new(source.Name, source.Id, moveName, rules.MissLine);

    /// <summary>Emits a status move's failure line from inside its effect.</summary>
    internal static void Emit(
        MoveEffectContext ctx,
        MoveFailureAnnouncement announcement,
        Creature target
    ) =>
        ctx.Emitter?.Emit(
            For(
                ctx.Rules,
                announcement,
                ctx.Source,
                target,
                ctx.Attack.Name ?? "",
                UnaffectedCause.StatusMove
            )
        );

    /// <summary>The failure of a self-targeting move whose effect is already up.</summary>
    internal static void EmitAlreadyActive(MoveEffectContext ctx) =>
        Emit(ctx, ctx.Rules.AlreadyActiveFailureAnnouncement, ctx.Source);
}
