using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Tests.TestSupport;

/// <summary>
/// Base test double for <see cref="IBattleRules"/>: every member delegates to
/// <see cref="Gen1BattleRules.Instance"/> and is <c>virtual</c>, so a test that needs to
/// force one behaviour (always-hit, always-crit, a fixed stat) overrides just that member.
/// <para>
/// This exists so that adding a new <see cref="IBattleRules"/> member is a <b>one-line</b>
/// change here, instead of editing every hand-written shim. (Before this base there were
/// five near-identical ~20-line copies; adding <c>RollConfusionTurns</c> touched four of them.)
/// </para>
/// </summary>
public abstract class DelegatingBattleRules : IBattleRules
{
    // Every member delegates to this inner Gen 1 ruleset. By default it is the shared global singleton, but a
    // subclass may pass a seeded IRandomSource so the inner ruleset's *unpinned* random rolls (RollSleepTurns,
    // RollMultiHitCount, RollDamageVariance, …) draw from that seed instead of Random.Shared. Without this hook
    // a seeded BattleScenario could never make those rolls reproducible — they would always hit the global RNG,
    // which is exactly the test-order flakiness this seam closes.
    private readonly IBattleRules _inner;

    protected DelegatingBattleRules()
        : this(null) { }

    protected DelegatingBattleRules(IRandomSource? rng) =>
        _inner = rng is null ? Gen1BattleRules.Instance : new Gen1BattleRules(rng);

    public virtual bool CanThawFrozenTarget(Attack move) => _inner.CanThawFrozenTarget(move);

    public virtual FireThawTiming FireThawTiming => _inner.FireThawTiming;

    public virtual bool ThawEndsTheHitsSideEffect => _inner.ThawEndsTheHitsSideEffect;

    public virtual bool StatusedTargetBlocksNewStatus => _inner.StatusedTargetBlocksNewStatus;

    public virtual bool ConfusionEndingTurnActs => _inner.ConfusionEndingTurnActs;

    public virtual bool RunningConfusionRerolls => _inner.RunningConfusionRerolls;

    public virtual bool WakingCostsTheTurn => _inner.WakingCostsTheTurn;

    public virtual int FreezeRandomThawPercent => _inner.FreezeRandomThawPercent;

    public virtual int BaseDamage(int level, int power, int attack, int defense, bool isCrit) =>
        _inner.BaseDamage(level, power, attack, defense, isCrit);

    public virtual int TypedDamage(
        int damage,
        bool sameType,
        double firstMatchup,
        double secondMatchup
    ) => _inner.TypedDamage(damage, sameType, firstMatchup, secondMatchup);

    public virtual MultiHitFaint MultiHitFaint => _inner.MultiHitFaint;

    public virtual MultiHitLine MultiHitLineFor(BattleSide side) => _inner.MultiHitLineFor(side);

    public virtual int ConfusionSelfHitPercent => _inner.ConfusionSelfHitPercent;
    public virtual int ConfusionSelfHitPower => _inner.ConfusionSelfHitPower;
    public virtual bool ConfusionSelfHitRollsVariance => _inner.ConfusionSelfHitRollsVariance;
    public virtual bool ConfusionSelfHitUsesFoeReflect => _inner.ConfusionSelfHitUsesFoeReflect;
    public virtual bool ConfusionEndTurnPrintsConfusedLine =>
        _inner.ConfusionEndTurnPrintsConfusedLine;

    public virtual int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) =>
        _inner.GetSecondaryEffectChance(m, e);

    public virtual bool SecondaryHits(int chancePercent, IRandomSource rng) =>
        _inner.SecondaryHits(chancePercent, rng);

    public virtual int RollMultiHitCount() => _inner.RollMultiHitCount();

    public virtual int PayDayCoinMultiplier => _inner.PayDayCoinMultiplier;

    public virtual int CoinsPickedUp(
        ScatteredCoins coins,
        BattleEnding ending,
        bool ownMemberFainted
    ) => _inner.CoinsPickedUp(coins, ending, ownMemberFainted);

    public virtual int RollDamageVariance() => _inner.RollDamageVariance();

    public virtual (int Min, int Max) DamageVarianceRange => _inner.DamageVarianceRange;

    public virtual int DamageVarianceDivisor => _inner.DamageVarianceDivisor;

    public virtual int RollSleepTurns() => _inner.RollSleepTurns();

    public virtual int RollConfusionTurns() => _inner.RollConfusionTurns();

    public virtual RedundantConfuseAnnouncement RedundantConfusionAnnouncement =>
        _inner.RedundantConfusionAnnouncement;

    public virtual StatCapAnnouncement StatStageCapAnnouncement => _inner.StatStageCapAnnouncement;

    public virtual int CalculateStruggleRecoil(Creature s, int d) =>
        _inner.CalculateStruggleRecoil(s, d);

    public virtual StruggleTyping StruggleTyping => _inner.StruggleTyping;

    public virtual bool MoveSelectable(PokemonAttack move, Creature user) =>
        _inner.MoveSelectable(move, user);

    public virtual NoMovesLeftLine NoMovesLeftLine => _inner.NoMovesLeftLine;

    public virtual SplashLine SplashLine => _inner.SplashLine;

    public virtual int BurnDamage(int maxHp) => _inner.BurnDamage(maxHp);

    public virtual int PoisonDamage(int maxHp) => _inner.PoisonDamage(maxHp);

    public virtual int LeechSeedDrain(int maxHp) => _inner.LeechSeedDrain(maxHp);

    public virtual int LeechSeedHeal(int drain, int hpLost) => _inner.LeechSeedHeal(drain, hpLost);

    public virtual int StatusPenaltyDivisor(StageStat stat, StatusCondition status) =>
        _inner.StatusPenaltyDivisor(stat, status);

    public virtual int BadPoisonDamage(int maxHp, int toxicCounter) =>
        _inner.BadPoisonDamage(maxHp, toxicCounter);

    public virtual bool LeechSeedDrainUsesToxicCounter => _inner.LeechSeedDrainUsesToxicCounter;

    public virtual bool BadPoisonScalesBurnAndPoison => _inner.BadPoisonScalesBurnAndPoison;

    public virtual bool RestKeepsBadPoison => _inner.RestKeepsBadPoison;

    public virtual bool StatusCureItemClearsBadPoison(bool alsoHealedHp) =>
        _inner.StatusCureItemClearsBadPoison(alsoHealedHp);

    public virtual (int Numerator, int Denominator) StatStageRatio(int stage) =>
        _inner.StatStageRatio(stage);

    public virtual int MaxStatValue => _inner.MaxStatValue;

    public virtual int MinStatValue => _inner.MinStatValue;

    public virtual int? UnstagedStat(Creature creature, StageStat stat) =>
        _inner.UnstagedStat(creature, stat);

    public virtual int MaxStatStage => _inner.MaxStatStage;

    public virtual (int Attack, int Defense) ScaleDamageStats(int attack, int defense) =>
        _inner.ScaleDamageStats(attack, defense);

    public virtual bool StatChangeFailsAtTheStatClamp => _inner.StatChangeFailsAtTheStatClamp;

    public virtual bool StatChangeRebuildsOnlyTheChangedStat =>
        _inner.StatChangeRebuildsOnlyTheChangedStat;

    public virtual bool StatChangeReappliesFoePenalties => _inner.StatChangeReappliesFoePenalties;

    public virtual bool HazeReappliesPenalties => _inner.HazeReappliesPenalties;

    public virtual bool RestRecomputesStats => _inner.RestRecomputesStats;

    public virtual StatusCureStoredStats StatusCureItemStoredStats(bool alsoHealedHp) =>
        _inner.StatusCureItemStoredStats(alsoHealedHp);

    public virtual StatusCureStoredStats TrainerCureStoredStats => _inner.TrainerCureStoredStats;

    public virtual bool TrainerCureAllItemCuresConfusion => _inner.TrainerCureAllItemCuresConfusion;

    public virtual bool TransformCopiesStoredStats => _inner.TransformCopiesStoredStats;

    public virtual int GetHitThreshold(int acc, int accStage, int evaStage) =>
        _inner.GetHitThreshold(acc, accStage, evaStage);

    public virtual int AccuracyRollBound => _inner.AccuracyRollBound;

    public virtual bool XAccuracyBypassesAccuracyCheck => _inner.XAccuracyBypassesAccuracyCheck;

    public virtual bool RepeatFlagItemRefused => _inner.RepeatFlagItemRefused;

    public virtual bool CappedXItemRefused => _inner.CappedXItemRefused;

    public virtual bool BoosterItemAnnouncesEffect => _inner.BoosterItemAnnouncesEffect;

    public virtual ItemTarget ItemTargetFor(ItemCategory category) =>
        _inner.ItemTargetFor(category);

    public virtual ItemUseFailure? BallRefusalVsTrainer => _inner.BallRefusalVsTrainer;

    public virtual bool NoEffectMedicineRefused => _inner.NoEffectMedicineRefused;

    public virtual bool PpItemOverwritesCopiedPp => _inner.PpItemOverwritesCopiedPp;

    public virtual bool CureItemClears(Item item, StatusCondition status) =>
        _inner.CureItemClears(item, status);

    public virtual bool CureAllItemCuresConfusion => _inner.CureAllItemCuresConfusion;

    public virtual int ReviveHp(int maxHp, int percent) => _inner.ReviveHp(maxHp, percent);

    public virtual HitRollOrder HitRollOrder => _inner.HitRollOrder;

    public virtual bool MultiHitRepeatsFirstStrike => _inner.MultiHitRepeatsFirstStrike;

    public virtual bool DamagingMoveChecksTypeImmunity(Attack move) =>
        _inner.DamagingMoveChecksTypeImmunity(move);

    public virtual int OneHitKoDamage(Creature target) => _inner.OneHitKoDamage(target);

    public virtual int SuperFangDamage(Creature target) => _inner.SuperFangDamage(target);

    public virtual int LevelBasedDamage(Creature user) => _inner.LevelBasedDamage(user);

    public virtual int DrainHeal(Attack move, int damage) => _inner.DrainHeal(move, damage);

    public virtual bool DreamEaterAffects(Creature target) => _inner.DreamEaterAffects(target);

    public virtual bool SelfDestructFaintsUser(bool landed) =>
        _inner.SelfDestructFaintsUser(landed);

    public virtual bool DamageRollSkippedBelowTwo => _inner.DamageRollSkippedBelowTwo;

    public virtual bool StatusMoveImmunityBeforeAccuracy => _inner.StatusMoveImmunityBeforeAccuracy;

    public virtual bool CrashOnTypeImmunity => _inner.CrashOnTypeImmunity;

    public virtual double GetCritChance(Creature a, Attack m) => _inner.GetCritChance(a, m);

    public virtual bool CritIgnoresStatStages => _inner.CritIgnoresStatStages;

    public virtual int RollBindingTurns() => _inner.RollBindingTurns();

    public virtual bool BindingContinuationReplaysDamage => _inner.BindingContinuationReplaysDamage;

    public virtual bool BindingLockSurvivesTypeMiss => _inner.BindingLockSurvivesTypeMiss;

    public virtual bool BindingLocksUser => _inner.BindingLocksUser;

    public virtual bool TypeReducedZeroDamageMisses => _inner.TypeReducedZeroDamageMisses;

    public virtual int CalculateCrashDamage(Creature user) => _inner.CalculateCrashDamage(user);

    public virtual bool SelfInflictedDamageStrikesFoeSubstitute =>
        _inner.SelfInflictedDamageStrikesFoeSubstitute;

    public virtual int OhkoDamageToSubstitute => _inner.OhkoDamageToSubstitute;

    public virtual SubstituteBreakAnnouncement SubstituteBreakAnnouncement =>
        _inner.SubstituteBreakAnnouncement;

    public virtual SubstituteSetupAnnouncement SubstituteSetupAnnouncement =>
        _inner.SubstituteSetupAnnouncement;

    public virtual SubstituteFailureAnnouncement SubstituteFailureAnnouncement =>
        _inner.SubstituteFailureAnnouncement;

    public virtual bool SoakedHitPrintsCritAndEffectiveness =>
        _inner.SoakedHitPrintsCritAndEffectiveness;

    public virtual bool EffectivenessLineRepeatsOnEveryStrike =>
        _inner.EffectivenessLineRepeatsOnEveryStrike;

    public virtual HitLineWording HitLineWording => _inner.HitLineWording;

    public virtual MissLine MissLine => _inner.MissLine;

    public virtual TrapStartLine TrapStartLine => _inner.TrapStartLine;

    public virtual MoveFailureAnnouncement MirrorMoveFailureAnnouncement =>
        _inner.MirrorMoveFailureAnnouncement;

    public virtual bool PrimaryEffectChecksPrecedeHitTest =>
        _inner.PrimaryEffectChecksPrecedeHitTest;

    public virtual bool PureStatusMoveCanAffect(Creature target, StatusCondition status) =>
        _inner.PureStatusMoveCanAffect(target, status);

    public virtual bool SubstituteStopsPureStatusMove(Attack move) =>
        _inner.SubstituteStopsPureStatusMove(move);

    public virtual bool SubstituteStopsSecondary(SecondaryEffectKind kind) =>
        _inner.SubstituteStopsSecondary(kind);

    public virtual int SubstituteCost(int maxHp) => _inner.SubstituteCost(maxHp);

    public virtual bool SubstituteFailsAtExactCost => _inner.SubstituteFailsAtExactCost;

    public virtual bool DecoySurvivesAtZero => _inner.DecoySurvivesAtZero;

    public virtual ScreenKind? ScreenFor(AttackType category) => _inner.ScreenFor(category);

    public virtual GuardDuration GuardDuration(GuardEffect effect) => _inner.GuardDuration(effect);

    public virtual bool MistStopsStatDrop(bool isSecondary) =>
        _inner.MistStopsStatDrop(isSecondary);

    public virtual MistBlockAnnouncement MistBlockAnnouncement => _inner.MistBlockAnnouncement;

    public virtual bool SubstituteStopsThaw => _inner.SubstituteStopsThaw;

    public virtual bool SubstituteBreakCancels(MoveEffect effect, DamageCategory category) =>
        _inner.SubstituteBreakCancels(effect, category);

    public virtual MoveFailureAnnouncement PrimaryEffectFailureAnnouncement =>
        _inner.PrimaryEffectFailureAnnouncement;

    public virtual MoveFailureAnnouncement CopyingMoveFailureAnnouncement =>
        _inner.CopyingMoveFailureAnnouncement;

    public virtual IReadOnlyList<PreMoveCheck> PreMoveCheckOrder => _inner.PreMoveCheckOrder;

    public virtual bool PreMoveCheckCancelsLockIn(PreMoveCheck check) =>
        _inner.PreMoveCheckCancelsLockIn(check);

    public virtual bool DisabledMoveBlockEndsCharge => _inner.DisabledMoveBlockEndsCharge;

    public virtual bool DisabledMoveCheckMatchesMoveId => _inner.DisabledMoveCheckMatchesMoveId;

    public virtual SemiInvulnerability ChargeGrantsSemiInvulnerability(Attack move) =>
        _inner.ChargeGrantsSemiInvulnerability(move);

    public virtual TwoTurnTurn TwoTurnMovePaysPpOn => _inner.TwoTurnMovePaysPpOn;

    public virtual bool OpponentPaysPp => _inner.OpponentPaysPp;

    public virtual TwoTurnTurn TwoTurnMoveRecordedOn => _inner.TwoTurnMoveRecordedOn;

    public virtual bool SkipsChargeTurn(Attack move) => _inner.SkipsChargeTurn(move);

    public virtual SemiInvulnerableHit HitOnSemiInvulnerable(
        Attack move,
        SemiInvulnerability state
    ) => _inner.HitOnSemiInvulnerable(move, state);

    public virtual bool RunsHitTest(Attack move) => _inner.RunsHitTest(move);

    public virtual bool LostTurnEndsSemiInvulnerability(PreMoveCheck check) =>
        _inner.LostTurnEndsSemiInvulnerability(check);

    public virtual bool InflictionClearsRecharge(RechargeClearingInfliction infliction) =>
        _inner.InflictionClearsRecharge(infliction);

    public virtual bool SleepMoveIgnoresChecksOnRechargingTarget =>
        _inner.SleepMoveIgnoresChecksOnRechargingTarget;

    public virtual bool SleepOrFreezeTurnForgetsLastMove => _inner.SleepOrFreezeTurnForgetsLastMove;

    public virtual bool SendOutClearsBothLastMoves => _inner.SendOutClearsBothLastMoves;

    public virtual bool SkipsMoveSelection(Creature creature) =>
        _inner.SkipsMoveSelection(creature);

    public virtual bool RollsFullParalysis(IRandomSource rng) => _inner.RollsFullParalysis(rng);

    public virtual bool ReplacementEndsTrap => _inner.ReplacementEndsTrap;

    public virtual bool TrapBlocksSwitch => _inner.TrapBlocksSwitch;

    public virtual bool TrapSkipsMoveMenu => _inner.TrapSkipsMoveMenu;

    public virtual MenuActionTiming MenuActionTiming => _inner.MenuActionTiming;

    public virtual bool FailedItemUseSpendsTurn => _inner.FailedItemUseSpendsTurn;

    public virtual TrainerItemTiming TrainerItemTiming => _inner.TrainerItemTiming;

    public virtual TrapCountdown TrapCountdown => _inner.TrapCountdown;

    public virtual bool SkipsBattleMenu(Creature creature) => _inner.SkipsBattleMenu(creature);

    public virtual SubstituteStrike StrikeSubstituteByte(int remnant, int damage) =>
        _inner.StrikeSubstituteByte(remnant, damage);

    public virtual int CalculateRecoilDamage(int damageDealt) =>
        _inner.CalculateRecoilDamage(damageDealt);

    public virtual int RollRampageTurns() => _inner.RollRampageTurns();

    public virtual RampageRepeatAnnouncement RampageRepeatAnnouncement =>
        _inner.RampageRepeatAnnouncement;

    public virtual bool RampageEndAnnouncesConfusion => _inner.RampageEndAnnouncesConfusion;

    public virtual bool RampageEndOverwritesConfusion => _inner.RampageEndOverwritesConfusion;

    public virtual RampageMissedTurn RampageMissedTurn => _inner.RampageMissedTurn;

    public virtual int RollDisableTurns() => _inner.RollDisableTurns();

    public virtual DisableTarget DisableTarget => _inner.DisableTarget;

    public virtual ConversionSource ConversionSource => _inner.ConversionSource;

    public virtual ConversionLine ConversionLine => _inner.ConversionLine;

    public virtual TransformCopiedTraits TransformCopies => _inner.TransformCopies;

    public virtual int TransformedMovePp(Attack move) => _inner.TransformedMovePp(move);

    public virtual bool TransformFailsOnTransformedTarget =>
        _inner.TransformFailsOnTransformedTarget;

    public virtual bool TransformClearsUsersDisable => _inner.TransformClearsUsersDisable;

    public virtual bool OneHitKoSucceeds(Creature u, Creature t) => _inner.OneHitKoSucceeds(u, t);

    public virtual MoveFailureAnnouncement OneHitKoFailureAnnouncement =>
        _inner.OneHitKoFailureAnnouncement;

    public virtual bool CounterQualifies(
        Attack? foeSelected,
        Attack? foeLoaded,
        bool foeReleasedBide
    ) => _inner.CounterQualifies(foeSelected, foeLoaded, foeReleasedBide);

    public virtual int CounterDamage(int lastDamage) => _inner.CounterDamage(lastDamage);

    public virtual int SelfDestructDefenseDivisor => _inner.SelfDestructDefenseDivisor;
    public virtual int RageAttackStagesPerHit => _inner.RageAttackStagesPerHit;
    public virtual bool RageStartsBeforeHitTest => _inner.RageStartsBeforeHitTest;

    public virtual RageLock RageLock => _inner.RageLock;

    public virtual bool RageBuildsOn(RageTrigger trigger, Attack move) =>
        _inner.RageBuildsOn(trigger, move);

    public virtual RageBuildLine RageBuildLine => _inner.RageBuildLine;

    public virtual bool FlinchesSurviveTurnEnd(Creature player) =>
        _inner.FlinchesSurviveTurnEnd(player);

    public virtual double RecoverHealFraction => _inner.RecoverHealFraction;

    public virtual bool HealFails(int currentHp, int maxHp) => _inner.HealFails(currentHp, maxHp);

    public virtual MoveFailureAnnouncement HealFailureAnnouncement =>
        _inner.HealFailureAnnouncement;

    public virtual MoveFailureAnnouncement AlreadyActiveFailureAnnouncement =>
        _inner.AlreadyActiveFailureAnnouncement;

    public virtual HazeClears HazeClearedStates => _inner.HazeClearedStates;

    public virtual HazeStatusCure HazeTargetStatusCure => _inner.HazeTargetStatusCure;

    public virtual HazeLine HazeLine => _inner.HazeLine;

    public virtual int ScreenDefenseMultiplier => _inner.ScreenDefenseMultiplier;

    public virtual int RollBideTurns() => _inner.RollBideTurns();

    public virtual BideLine BideAnnouncement(BideTurn turn) => _inner.BideAnnouncement(turn);

    public virtual int BideDamageMultiplier => _inner.BideDamageMultiplier;

    public virtual BideAccumulation BideAccumulation => _inner.BideAccumulation;

    public virtual BideReleaseChecks BideReleaseChecks => _inner.BideReleaseChecks;

    public virtual bool MissZeroesLastDamage => _inner.MissZeroesLastDamage;

    public virtual bool DrainAndRecoilUseHpLost => _inner.DrainAndRecoilUseHpLost;

    public virtual bool DrainHealIsLastDamage => _inner.DrainHealIsLastDamage;

    public virtual bool SkipsDamageCalculation(Attack move) => _inner.SkipsDamageCalculation(move);

    public virtual int RollPsywaveDamage(Creature s, BattleSide side, IRandomSource rng) =>
        _inner.RollPsywaveDamage(s, side, rng);

    public virtual (int Min, int Max) PsywaveDamageRange(Creature s, BattleSide side) =>
        _inner.PsywaveDamageRange(s, side);

    public virtual bool StatDownHandicapApplies(BattleSide side, Attack m, bool isSecondary) =>
        _inner.StatDownHandicapApplies(side, m, isSecondary);

    public virtual bool RollStatDownHandicapFails() => _inner.RollStatDownHandicapFails();

    public virtual int RestSleepTurns => _inner.RestSleepTurns;

    public virtual double RestHealFraction => _inner.RestHealFraction;

    public virtual bool RestReplacesStatus => _inner.RestReplacesStatus;

    public virtual RestLine RestLine => _inner.RestLine;

    public virtual MimicPick MimicPickFor(BattleSide side) => _inner.MimicPickFor(side);

    public virtual bool MimicCanCopy(Attack move) => _inner.MimicCanCopy(move);

    public virtual int? MimicCopyPp => _inner.MimicCopyPp;

    public virtual bool MimicFailsOnKnownMove => _inner.MimicFailsOnKnownMove;

    public virtual MimicSlot MimicWritesInto => _inner.MimicWritesInto;

    public virtual bool MetronomeCanCall(Attack move) => _inner.MetronomeCanCall(move);

    public virtual bool MirrorMoveCanCopy(Attack lastMove) => _inner.MirrorMoveCanCopy(lastMove);

    public virtual bool CanReceiveStatus(Creature t, StatusCondition s, DamageType mt) =>
        _inner.CanReceiveStatus(t, s, mt);

    public virtual bool PureStatusMoveChecksTypeImmunity(Attack move) =>
        _inner.PureStatusMoveChecksTypeImmunity(move);

    public virtual bool CanBeLeechSeeded(Creature t) => _inner.CanBeLeechSeeded(t);

    public virtual MoveFailureAnnouncement LeechSeedFailureAnnouncement(LeechSeedFailure f) =>
        _inner.LeechSeedFailureAnnouncement(f);

    public virtual bool ForceFleeFailsVsTrainer => _inner.ForceFleeFailsVsTrainer;

    public virtual MoveFailureAnnouncement ForceFleeTrainerFailureAnnouncement =>
        _inner.ForceFleeTrainerFailureAnnouncement;

    public virtual bool ForceFleeSucceeds(int userLevel, int targetLevel, IRandomSource rng) =>
        _inner.ForceFleeSucceeds(userLevel, targetLevel, rng);

    public virtual MoveFailureAnnouncement ForceFleeWildFailureAnnouncement =>
        _inner.ForceFleeWildFailureAnnouncement;

    public virtual MoveFailureAnnouncement TeleportFailureAnnouncement =>
        _inner.TeleportFailureAnnouncement;

    public virtual bool FleeEndsTurnImmediately => _inner.FleeEndsTurnImmediately;

    public virtual MoveFailureAnnouncement StatusMoveNoOpAnnouncement =>
        _inner.StatusMoveNoOpAnnouncement;

    public virtual MoveFailureAnnouncement StatusMoveMissAnnouncement =>
        _inner.StatusMoveMissAnnouncement;

    public virtual StatusCondition CarryStatusOutOfBattle(StatusCondition status) =>
        _inner.CarryStatusOutOfBattle(status);

    public virtual ExperienceRules Experience => _inner.Experience;

    public virtual bool SkippedLevelsTeachMoves => _inner.SkippedLevelsTeachMoves;

    public virtual bool FaintEndsTurnImmediately => _inner.FaintEndsTurnImmediately;

    public virtual bool ResidualFollowsOwnAction => _inner.ResidualFollowsOwnAction;

    public virtual bool PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng) =>
        _inner.PlayerActsFirst(player, foe, rng);

    public virtual ReplacementEntry ReplacementEntry => _inner.ReplacementEntry;

    public virtual bool FaintClearsStatus => _inner.FaintClearsStatus;

    public virtual bool ResidualChecksFaintOnlyAtEnd => _inner.ResidualChecksFaintOnlyAtEnd;

    public virtual int CritStat(Creature c, StageStat s, BattleSide side) =>
        _inner.CritStat(c, s, side);

    public virtual StageStat OffensiveStage(AttackType t) => _inner.OffensiveStage(t);

    public virtual StageStat DefensiveStage(AttackType t) => _inner.DefensiveStage(t);
}

/// <summary>Always-hits double — overrides only the accuracy threshold. Shared by tests
/// that need to remove the Gen 1 1/256-miss flakiness without caring about other mechanics.</summary>
public sealed class AlwaysHitRules : DelegatingBattleRules
{
    public static readonly AlwaysHitRules Instance = new();

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256; // ≥ AccuracyRollBound → never misses
}

/// <summary>Always-crits, no damage variance — for deterministic crit tests.</summary>
public sealed class AlwaysCritRules : DelegatingBattleRules
{
    public static readonly AlwaysCritRules Instance = new();

    public override int RollDamageVariance() => DamageVarianceDivisor;

    public override (int Min, int Max) DamageVarianceRange =>
        (DamageVarianceDivisor, DamageVarianceDivisor);

    public override double GetCritChance(Creature a, Attack m) => 1.0;
}

/// <summary>Never hits — the accuracy roll always fails (threshold 0 ⇒ roll ≥ 0 is always true).</summary>
public sealed class NeverHitRules : DelegatingBattleRules
{
    public static readonly NeverHitRules Instance = new();

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 0;
}

/// <summary>Always hits, no crit, no damage variance — deterministic damage for exact-math asserts.</summary>
public class NoVarianceNoCritHitRules : DelegatingBattleRules
{
    public static readonly NoVarianceNoCritHitRules Instance = new();

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256; // always hit

    public override double GetCritChance(Creature a, Attack m) => 0.0;

    public override int RollDamageVariance() => DamageVarianceDivisor;

    public override (int Min, int Max) DamageVarianceRange =>
        (DamageVarianceDivisor, DamageVarianceDivisor);
}

/// <summary><see cref="NoVarianceNoCritHitRules"/>, but an overkill records the full damage (the <see cref="IBattleRules.DrainAndRecoilUseHpLost"/> swap).</summary>
public sealed class FullOverkillDamageRules : NoVarianceNoCritHitRules
{
    public static new readonly FullOverkillDamageRules Instance = new();

    public override bool DrainAndRecoilUseHpLost => false;
}

/// <summary>Always hits, no crit, and forces any secondary effect to land (chance 100).
/// Lets a status/effect test assert the effect without fighting the random roll.</summary>
public sealed class ForceSecondaryRules : DelegatingBattleRules
{
    public static readonly ForceSecondaryRules Instance = new();

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

    public override double GetCritChance(Creature a, Attack m) => 0.0;

    public override int GetSecondaryEffectChance(Attack m, SecondaryEffectKind e) => 100;
}

/// <summary>Always hits, and fixed damage / Super Fang / Psywave / Counter respect type immunity (not Gen 1).</summary>
public sealed class FixedDamageImmunityRules : DelegatingBattleRules
{
    public static readonly FixedDamageImmunityRules Instance = new();

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

    public override bool DamagingMoveChecksTypeImmunity(Attack move) => true;
}

/// <summary>Gen 1 except for the roll-order members, which take Gen 3-style accuracy-first values.</summary>
public sealed class AccuracyFirstRules(IRandomSource rng) : DelegatingBattleRules(rng)
{
    public override HitRollOrder HitRollOrder => HitRollOrder.AccuracyThenCritAndDamage;

    public override bool MultiHitRepeatsFirstStrike => false;

    public override bool DamagingMoveChecksTypeImmunity(Attack move) => true;

    public override bool DamageRollSkippedBelowTwo => false;

    public override bool StatusMoveImmunityBeforeAccuracy => false;

    public override bool CrashOnTypeImmunity => false;
}

/// <summary>Always hits with a fixed multi-hit count — pins the number of strikes deterministically.</summary>
public sealed class FixedMultiHitRules(int hits) : DelegatingBattleRules
{
    public override int RollMultiHitCount() => hits;

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256; // always hit

    public override double GetCritChance(Creature a, Attack m) => 0.0;
}

/// <summary>Tackle is never selectable; always hits, no crit, no variance.</summary>
public sealed class TackleUnselectableRules : DelegatingBattleRules
{
    public override bool MoveSelectable(PokemonAttack move, Creature user) =>
        move.Base.Name != "tackle" && base.MoveSelectable(move, user);

    public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

    public override double GetCritChance(Creature a, Attack m) => 0.0;

    public override int RollDamageVariance() => DamageVarianceDivisor;
}
