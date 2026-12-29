using creaturegame.Attacks;
using creaturegame.Combat;

namespace creaturegame.Tests.TestSupport;

/// <summary>NoVarianceNoCritHitRules with a settable override per copying-move member; GENERATION_SEAMS.md §2.</summary>
public sealed class CopyingMoveRules : NoVarianceNoCritHitRules
{
    /// <summary>The alt profile's rules, the source of each flipped value.</summary>
    public static readonly IBattleRules Alt = TestAltProfile.Instance.BuildBattleRules(
        new SeededRandomSource(0)
    );

    public int? DisableTurns { get; init; }
    public DisableTarget? DisablePick { get; init; }
    public ConversionSource? ConversionFrom { get; init; }
    public ConversionLine? ConversionSays { get; init; }
    public TransformCopiedTraits? TransformTraits { get; init; }
    public int? TransformPp { get; init; }
    public bool? TransformFailsOnTransformed { get; init; }
    public bool? TransformLiftsDisable { get; init; }
    public MimicPick? MimicPicks { get; init; }
    public int? MimicPp { get; init; }
    public bool? PpItemOverwrites { get; init; }
    public bool? MimicFailsOnKnown { get; init; }
    public MimicSlot? MimicWrites { get; init; }
    public TwoTurnTurn? TwoTurnRecordedOn { get; init; }
    public MoveFailureAnnouncement? FailureLine { get; init; }
    public bool? OpponentPays { get; init; }

    public override bool OpponentPaysPp => OpponentPays ?? base.OpponentPaysPp;

    public override int RollDisableTurns() => DisableTurns ?? base.RollDisableTurns();

    public override DisableTarget DisableTarget => DisablePick ?? base.DisableTarget;

    public override ConversionSource ConversionSource => ConversionFrom ?? base.ConversionSource;

    public override ConversionLine ConversionLine => ConversionSays ?? base.ConversionLine;

    public override TransformCopiedTraits TransformCopies =>
        TransformTraits ?? base.TransformCopies;

    public override int TransformedMovePp(Attack move) =>
        TransformPp ?? base.TransformedMovePp(move);

    public override bool TransformFailsOnTransformedTarget =>
        TransformFailsOnTransformed ?? base.TransformFailsOnTransformedTarget;

    public override bool TransformClearsUsersDisable =>
        TransformLiftsDisable ?? base.TransformClearsUsersDisable;

    public override MimicPick MimicPickFor(BattleSide side) =>
        MimicPicks ?? base.MimicPickFor(side);

    public override int? MimicCopyPp => MimicPp ?? base.MimicCopyPp;

    public override bool PpItemOverwritesCopiedPp =>
        PpItemOverwrites ?? base.PpItemOverwritesCopiedPp;

    public override bool MimicFailsOnKnownMove => MimicFailsOnKnown ?? base.MimicFailsOnKnownMove;

    public override MimicSlot MimicWritesInto => MimicWrites ?? base.MimicWritesInto;

    public override TwoTurnTurn TwoTurnMoveRecordedOn =>
        TwoTurnRecordedOn ?? base.TwoTurnMoveRecordedOn;

    public override MoveFailureAnnouncement CopyingMoveFailureAnnouncement =>
        FailureLine ?? base.CopyingMoveFailureAnnouncement;
}
