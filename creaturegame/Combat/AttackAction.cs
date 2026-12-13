using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

public class AttackAction : IBattleAction
{
    public Creature Source { get; }

    // Reassignable by Battle's post-switch retarget (see Retarget below); never mid-execution otherwise.
    public Creature Target { get; private set; }
    public int Priority { get; }
    private readonly ITypeChart _typeChart;
    private readonly IBattleRules _rules;
    private readonly IBattleEventEmitter? _emitter;
    private readonly IReadOnlyList<Attack> _movePool;
    private readonly IRandomSource _rng;

    // Whether a flee move can end this battle; see GENERATION_SEAMS.md §2.
    private readonly bool _battleEscapable;

    private readonly BattleSide _side;

    private readonly LastDamage _lastDamage;

    // Each side's last selected and loaded move (GENERATION_SEAMS.md §2, Counter).
    private readonly MoveRecord _ownMoves;
    private readonly MoveRecord _foeMoves;

    // This side's input, asked only for a Mimic pick; null takes the first move.
    private readonly IBattleInput? _input;

    // Whether the Target had a Substitute up when this move connected — snapshotted pre-damage so a
    // secondary is still shielded on the very hit that breaks the decoy (Gen 1: that hit struck the sub).
    private bool _targetShieldedAtImpact;

    private bool _brokeSubstitute;

    // Null means Struggle — Battle passes null when the source has no selectable move
    // (out of PP, or its only move is Disabled), bypassing IBattleInput.
    private readonly PokemonAttack? _selectedMove;

    // The outermost Metronome / Mirror Move slot that called this move, for Mimic (GEN_DIFFERENCES.md, Mimic).
    private PokemonAttack? CallingSlot { get; init; }

    internal PokemonAttack? SelectedMove => _selectedMove;

    public AttackAction(
        Creature source,
        Creature target,
        PokemonAttack? selectedMove,
        ITypeChart typeChart,
        IBattleRules? rules = null,
        IBattleEventEmitter? emitter = null,
        IReadOnlyList<Attack>? movePool = null,
        IRandomSource? rng = null,
        bool battleEscapable = true,
        BattleSide side = BattleSide.Player,
        LastDamage? lastDamage = null,
        IBattleInput? input = null,
        MoveRecord? ownMoves = null,
        MoveRecord? foeMoves = null
    )
    {
        _lastDamage = lastDamage ?? new LastDamage();
        _ownMoves = ownMoves ?? new MoveRecord();
        _foeMoves = foeMoves ?? new MoveRecord();
        _input = input;
        Source = source;
        _side = side;
        Target = target;
        _typeChart = typeChart;
        _rules = rules ?? Gen1BattleRules.Instance;
        _emitter = emitter;
        _selectedMove = selectedMove;
        _movePool = movePool ?? Array.Empty<Attack>();
        _rng = rng ?? SystemRandomSource.Instance;
        _battleEscapable = battleEscapable;
        Priority = selectedMove?.Base.Priority ?? 0;
    }

    /// <summary>Repoints this action at the switch-in when a switch is queued with the foe's move (<see cref="IBattleRules.MenuActionResolvesBeforeFoeChoice"/> false).</summary>
    internal void Retarget(Creature target) => Target = target;

    public async Task ExecuteAsync()
    {
        if (!Source.IsAlive())
            return;

        bool usingStruggle = _selectedMove == null;
        Attack attackToUse = usingStruggle ? Source.Struggle : _selectedMove!.Base;

        // Past the status checks, as pokered's GetCurrentMove; a called move also becomes the selection.
        _ownMoves.Loaded = attackToUse;
        if (CallingSlot is not null)
            _ownMoves.Selected = attackToUse;

        // Lock-in mechanics (two-turn, rampage, rage, bide) own their per-turn flow — charge/store/
        // unleash/self-confuse — behind ILockInMechanic. A non-lock-in move (or Struggle) leaves lockIn null.
        ILockInMechanic? lockIn = usingStruggle ? null : LockInMechanics.For(attackToUse.Effect);
        bool isLockedInContinuation = lockIn?.IsLockedIn(Source, _rules) ?? false;
        bool paysPp = _side == BattleSide.Player || _rules.OpponentPaysPp;
        LockInContext? lockCtx = lockIn is null
            ? null
            : new LockInContext
            {
                Source = Source,
                Target = Target,
                Move = _selectedMove!,
                MoveName = attackToUse.Name ?? "",
                Rules = _rules,
                Emitter = _emitter,
                IsContinuation = isLockedInContinuation,
                PpSlot = CallingSlot ?? _selectedMove!,
                PaysPp = paysPp,
                LastDamage = _lastDamage,
                OwnMoves = _ownMoves,
            };

        // A continuation never pays here; a two-turn release pays in TwoTurnMechanic (GENERATION_SEAMS.md §2, Two-turn PP).
        if (paysPp && !usingStruggle && !isLockedInContinuation)
            _selectedMove!.PowerPointsCurrent--;

        // Commit phase: a charge (two-turn) or store (bide) turn ends here, before the move is announced.
        var commit = lockIn?.OnCommit(lockCtx!).Flow ?? LockInFlow.Proceed;
        if (commit == LockInFlow.Halt)
            return;

        // pokered UsedMoveText: only an announcement records, and a called move overwrites its caller.
        if (commit != LockInFlow.ProceedUnannounced)
        {
            _emitter?.Emit(new MoveUsed(Source.Name, Source.Id, attackToUse.Name ?? ""));
            if (commit != LockInFlow.ProceedUnrecorded)
                Source.Battle.LastMoveUsed = attackToUse;
        }

        // Release phase: the mechanic may end the turn here, with or without its own damage.
        if (lockIn is not null)
        {
            var release = lockIn.OnRelease(lockCtx!);
            if (release.Flow == LockInFlow.Halt)
            {
                // Both route through DealDamageToTarget, so a Substitute soaks them.
                if (release.ReplaysHit)
                    ReplayHit(release.Damage);
                else if (release.Damage > 0 && UnleashLands(attackToUse))
                    DealDamageToTarget(release.Damage, 1.0, false);
                BuildRageAfterStrike(attackToUse);
                return;
            }
        }

        if (usingStruggle || !_rules.SkipsDamageCalculation(attackToUse))
            _lastDamage.Value = 0;

        // Metronome: run a random move in full; only Metronome's own slot pays PP.
        if (!usingStruggle && attackToUse.Effect == MoveEffect.Metronome && _movePool.Count > 0)
        {
            var eligible = _movePool.Where(_rules.MetronomeCanCall).ToList();

            if (eligible.Count > 0)
                await ExecuteInner(eligible[_rng.Next(eligible.Count)]);
            return;
        }

        // A copied Struggle runs as this user's own Struggle (GENERATION_SEAMS.md §2, Mirror Move).
        if (!usingStruggle && attackToUse.Effect == MoveEffect.MirrorMove)
        {
            var last = Target.Battle.LastMoveUsed;
            if (last != null && _rules.MirrorMoveCanCopy(last))
            {
                await ExecuteInner(ReferenceEquals(last, Target.Struggle) ? null : last);
                return;
            }
            _emitter?.Emit(
                MoveFailureEvents.For(
                    _rules,
                    _rules.MirrorMoveFailureAnnouncement,
                    Source,
                    Target,
                    attackToUse.Name ?? "",
                    UnaffectedCause.StatusMove
                )
            );
            return;
        }

        var category = usingStruggle ? DamageCategory.Standard : attackToUse.DamageCategory;
        int screenMult = DamageCalculator.ScreenMultiplier(Target, attackToUse, _rules);
        double effectiveness = Effectiveness(attackToUse);
        bool immune =
            effectiveness == 0 && ChecksTypeImmunity(attackToUse, category, usingStruggle);

        if (IsStatusMove(attackToUse, category, usingStruggle))
            BuildRage(RageTrigger.ZeroPowerMove, attackToUse);

        if (SleepsRechargingTarget(attackToUse, category, usingStruggle))
            return;

        bool checksBeforeHitTest =
            _rules.PrimaryEffectChecksPrecedeHitTest
            && IsStatusMove(attackToUse, category, usingStruggle);
        if (checksBeforeHitTest && StatusMoveStopsBeforeHitTest(attackToUse))
            return;

        if (
            immune
            && IsStatusMove(attackToUse, category, usingStruggle)
            && _rules.StatusMoveImmunityBeforeAccuracy
        )
        {
            _emitter?.Emit(new MoveHadNoEffect(Target.Name, Target.Id, attackToUse.Name ?? ""));
            return;
        }

        if (
            IsFoeStatDown(attackToUse)
            && attackToUse.BaseDamage == 0
            && HandicapFails(attackToUse, isSecondary: false)
        )
        {
            _emitter?.Emit(new MoveFailed());
            return;
        }

        if (
            checksBeforeHitTest
            && IsFoeStatDown(attackToUse)
            && StatDownStopsBeforeHitTest(attackToUse)
        )
            return;

        // Before the hit test, so a trap move that misses still clears the recharge.
        if (attackToUse.Effect == MoveEffect.Binding && !isLockedInContinuation)
            StatusResolver.ClearRechargeOn(Target, RechargeClearingInfliction.Trap, _rules);

        // Roll order per IBattleRules.HitRollOrder — see GENERATION_SEAMS.md §2.
        Strike? strike;
        if (_rules.HitRollOrder == HitRollOrder.CritAndDamageThenAccuracy)
        {
            if (
                !TryRollBeforeHitTest(
                    attackToUse,
                    category,
                    usingStruggle,
                    immune,
                    screenMult,
                    out strike
                )
            )
                return;
            bool typeZeroed = TypeZeroes(strike, effectiveness);
            if (
                !Connects(attackToUse, category, usingStruggle, immune, typeZeroed, lockIn, lockCtx)
            )
                return;
        }
        else
        {
            if (category == DamageCategory.OHKO && OhkoFails(attackToUse))
                return;
            if (
                !Connects(
                    attackToUse,
                    category,
                    usingStruggle,
                    immune,
                    typeZeroed: false,
                    lockIn,
                    lockCtx
                )
            )
                return;
            strike = RollsCritAndDamage(attackToUse, category, usingStruggle)
                ? RollStrike(attackToUse, category, usingStruggle, screenMult)
                : null;
            if (TypeZeroes(strike, effectiveness))
            {
                EndTypeZeroedHit(attackToUse, category, lockIn, lockCtx);
                return;
            }
        }

        // Snapshot the shield state before any damage lands (see the _targetShieldedAtImpact field).
        _targetShieldedAtImpact = Target.Battle.SubstituteHp > 0;
        _brokeSubstitute = false;

        bool thawed = ThawsAt(FireThawTiming.BeforeDamage) && TryThawTarget(attackToUse);

        int damage = ResolveDamage(
            attackToUse,
            category,
            usingStruggle,
            effectiveness,
            strike,
            screenMult
        );

        // Struggle recoil
        if (usingStruggle && !BreakCancels(MoveEffect.Recoil, category))
        {
            int recoil = _rules.CalculateStruggleRecoil(Source, damage);
            Source.Attributes.ReceiveDamage(recoil);
            _emitter?.Emit(new RecoilDamage(Source.Name, Source.Id, recoil, Source.Attributes.HP));
        }

        BuildRageAfterStrike(attackToUse);

        // Recharge (Hyper Beam) only when damage landed AND not a KO — IBattleRules.FaintEndsTurnImmediately;
        // TODO_ARCHIVE.md → "End-of-turn residual … fired even after a same-turn faint" for why the KO check
        // matters (a forced switch-in reuses the same EnemyCreature instance, never reset mid-battle).
        if (
            !usingStruggle
            && attackToUse.Effect == MoveEffect.Recharge
            && damage > 0
            && (!_rules.FaintEndsTurnImmediately || Target.IsAlive())
            && !BreakCancels(attackToUse.Effect, category)
        )
            Source.Battle.IsRecharging = true;

        if (ThawsAt(FireThawTiming.AfterDamageOnSurvivor))
            thawed = TryThawTarget(attackToUse);
        if (!thawed || !_rules.ThawEndsTheHitsSideEffect)
            TryApplyStatus(attackToUse);

        TryApplyStatEffect(attackToUse);
        if (!BreakCancels(attackToUse.Effect, category))
        {
            int? mimicChoice = await ChooseMimicMoveAsync(attackToUse);
            TryApplyMoveEffect(attackToUse, damage, mimicChoice);
            lockIn?.OnConnect(lockCtx!);
        }
        BuildRageAfterStrike(attackToUse); // Counter strikes from its post-damage effect

        lockIn?.OnTurnEnd(lockCtx!); // confuse the user if this was the rampage's last turn
    }

    private readonly record struct Strike(int Hits, int Damage, bool IsCrit);

    private static bool RollsCritAndDamage(
        Attack move,
        DamageCategory category,
        bool usingStruggle
    ) =>
        category is DamageCategory.Standard or DamageCategory.Drain or DamageCategory.SelfDestruct
        && (usingStruggle || move.BaseDamage > 0);

    private static bool IsStatusMove(Attack move, DamageCategory category, bool usingStruggle) =>
        category == DamageCategory.Standard
        && !usingStruggle
        && move.BaseDamage == 0
        && move.Effect != MoveEffect.Counter;

    // Whether a 0× matchup stops this move. Counter's rule is on the seam even though it is a 0-power move.
    private bool ChecksTypeImmunity(Attack move, DamageCategory category, bool usingStruggle)
    {
        if (move.Effect == MoveEffect.Counter)
            return _rules.FixedDamageChecksTypeImmunity;
        return category switch
        {
            DamageCategory.Standard or DamageCategory.Drain => usingStruggle
                || move.BaseDamage > 0
                || _rules.PureStatusMoveChecksTypeImmunity(move),
            DamageCategory.SelfDestruct or DamageCategory.OHKO => true,
            DamageCategory.Fixed
            or DamageCategory.LevelBased
            or DamageCategory.SuperFang
            or DamageCategory.Psywave => _rules.FixedDamageChecksTypeImmunity,
            _ => false,
        };
    }

    // The rolls that precede the hit test under CritAndDamageThenAccuracy. False ends the turn.
    private bool TryRollBeforeHitTest(
        Attack move,
        DamageCategory category,
        bool usingStruggle,
        bool immune,
        int screenMult,
        out Strike? strike
    )
    {
        strike = null;
        if (RollsCritAndDamage(move, category, usingStruggle))
        {
            strike = RollStrike(move, category, usingStruggle, screenMult);
            return true;
        }

        if (category == DamageCategory.OHKO)
        {
            _rng.NextDouble(); // the crit test runs, but its result is discarded
            if (OhkoFails(move))
                return false;
            if (!immune || !_rules.DamageRollSkippedBelowTwo)
                _rules.RollDamageVariance(); // drawn on the OHKO damage, which it cannot change
            return true;
        }

        if (move.Effect == MoveEffect.Counter)
        {
            _rng.NextDouble(); // see GEN_DIFFERENCES.md → Roll Order (Counter)
            if (!CounterEffect.Qualifies(Target, _rules, _foeMoves, _lastDamage))
            {
                _emitter?.Emit(MoveFailureEvents.Miss(_rules, Source, move.Name ?? ""));
                return false;
            }
            return true;
        }
        return true;
    }

    private bool OhkoFails(Attack move)
    {
        if (_rules.OneHitKoSucceeds(Source, Target))
            return false;
        _emitter?.Emit(
            MoveFailureEvents.For(
                _rules,
                _rules.OneHitKoFailureAnnouncement,
                Source,
                Target,
                move.Name ?? "",
                UnaffectedCause.OneHitKo
            )
        );
        return true;
    }

    private Strike RollStrike(
        Attack move,
        DamageCategory category,
        bool usingStruggle,
        int screenMult
    )
    {
        int hits =
            !usingStruggle && move.Effect == MoveEffect.MultiHit
                ? move.MultiHitCount ?? _rules.RollMultiHitCount()
                : 1;
        int damage = RollCritAndDamage(move, category, screenMult, out bool isCrit);
        return new Strike(hits, damage, isCrit);
    }

    private int RollCritAndDamage(
        Attack move,
        DamageCategory category,
        int screenMult,
        out bool isCrit
    ) =>
        DamageCalculator.CalculateDamage(
            Source,
            Target,
            move,
            _typeChart,
            _rules,
            _side,
            out isCrit,
            _rng,
            defenseDivisor: category == DamageCategory.SelfDestruct
                ? _rules.SelfDestructDefenseDivisor
                : 1,
            screenDefenseMultiplier: screenMult
        );

    // A non-immune hit the type multiplier rounded to 0; GEN_DIFFERENCES.md → Type-reduced zero damage.
    private bool TypeZeroes(Strike? strike, double effectiveness) =>
        _rules.TypeReducedZeroDamageMisses
        && strike is { Damage: 0 }
        && effectiveness is > 0 and < 1.0;

    // The type-zeroed miss once the accuracy roll has passed: the miss line, and a binding move still locks.
    private void EndTypeZeroedHit(
        Attack move,
        DamageCategory category,
        ILockInMechanic? lockIn,
        LockInContext? lockCtx
    )
    {
        _emitter?.Emit(MoveFailureEvents.Miss(_rules, Source, move.Name ?? ""));
        LockDespiteTypeMiss(move, lockCtx);
        ApplyFailedHitSideEffects(move, category, crashes: true);
        EndMissedLockIn(lockIn, lockCtx);
    }

    private static void EndMissedLockIn(ILockInMechanic? lockIn, LockInContext? lockCtx)
    {
        if (lockIn is null)
            return;
        lockCtx!.Missed = true;
        lockIn.OnTurnEnd(lockCtx);
    }

    private double Effectiveness(Attack move) =>
        DamageCalculator.TakesTypes(Source, move, _rules)
            ? DamageCalculator.GetTypeEffectiveness(
                move.DamageType,
                Target.Type1,
                Target.Type2,
                _typeChart
            )
            : 1.0;

    private bool RollsAMiss(Attack move) =>
        !move.NeverMisses
        && !(_rules.XAccuracyBypassesAccuracyCheck && Source.Battle.UsingXAccuracy)
        && _rng.Next(_rules.AccuracyRollBound)
            >= _rules.GetHitThreshold(
                move.Accuracy,
                Source.Battle.Stages.Accuracy,
                Target.Battle.Stages.Evasion
            );

    // Bide's release meets the checks IBattleRules.BideReleaseChecks names; GENERATION_SEAMS.md §2 (Bide).
    private bool UnleashLands(Attack move)
    {
        var checks = _rules.BideReleaseChecks;
        if (checks.HasFlag(BideReleaseChecks.TypeImmunity) && Effectiveness(move) == 0)
        {
            _lastDamage.Value = 0;
            _emitter?.Emit(new MoveHadNoEffect(Target.Name, Target.Id, move.Name ?? ""));
            return false;
        }
        if (!checks.HasFlag(BideReleaseChecks.HitTest))
            return true;
        var outOfReach = Target.Battle.SemiInvulnerability;
        bool missed =
            (
                outOfReach != SemiInvulnerability.None
                && _rules.HitOnSemiInvulnerable(move, outOfReach) != SemiInvulnerableHit.Lands
            ) || RollsAMiss(move);
        if (!missed)
            return true;
        if (_rules.MissZeroesLastDamage)
            _lastDamage.Value = 0;
        _emitter?.Emit(MoveFailureEvents.Miss(_rules, Source, move.Name ?? ""));
        return false;
    }

    private void LockDespiteTypeMiss(Attack move, LockInContext? lockCtx)
    {
        if (
            move.Effect != MoveEffect.Binding
            || !_rules.BindingLockSurvivesTypeMiss
            || lockCtx is not { IsContinuation: false }
            || Target.Battle.BindingTurnsRemaining > 0
            || !Target.IsAlive()
        )
            return;
        BindingEffect.Start(Source, Target, lockCtx.Move, 0, _rules, _emitter);
    }

    // The hit test; false ends the turn after emitting the miss / no-effect outcome.
    private bool Connects(
        Attack move,
        DamageCategory category,
        bool usingStruggle,
        bool immune,
        bool typeZeroed,
        ILockInMechanic? lockIn,
        LockInContext? lockCtx
    )
    {
        if (move.Effect == MoveEffect.DreamEater && Target.Battle.Status != StatusCondition.Sleep)
        {
            _emitter?.Emit(MoveFailureEvents.Miss(_rules, Source, move.Name ?? ""));
            return false;
        }

        var outOfReach = Target.Battle.SemiInvulnerability;
        var reach =
            outOfReach == SemiInvulnerability.None
                ? SemiInvulnerableHit.Lands
                : _rules.HitOnSemiInvulnerable(move, outOfReach);
        if (reach == SemiInvulnerableHit.Fails)
        {
            _emitter?.Emit(new MoveFailed());
            EndMissedLockIn(lockIn, lockCtx);
            return false;
        }

        bool missed =
            reach == SemiInvulnerableHit.Misses || (_rules.RunsHitTest(move) && RollsAMiss(move));
        bool immunityOutranksMiss =
            _rules.HitRollOrder == HitRollOrder.CritAndDamageThenAccuracy
            && !IsStatusMove(move, category, usingStruggle);

        if (immune && (!missed || immunityOutranksMiss))
        {
            _emitter?.Emit(new MoveHadNoEffect(Target.Name, Target.Id, move.Name ?? ""));
            if (!missed)
                LockDespiteTypeMiss(move, lockCtx);
            ApplyFailedHitSideEffects(move, category, crashes: _rules.CrashOnTypeImmunity);
            EndMissedLockIn(lockIn, lockCtx);
            return false;
        }

        if (typeZeroed && !missed)
        {
            EndTypeZeroedHit(move, category, lockIn, lockCtx);
            return false;
        }

        if (missed)
        {
            if (_rules.MissZeroesLastDamage)
                _lastDamage.Value = 0;
            _emitter?.Emit(MissEvent(move, IsStatusMove(move, category, usingStruggle)));
            ApplyFailedHitSideEffects(move, category, crashes: true);
            EndMissedLockIn(lockIn, lockCtx);
            return false;
        }

        return true;
    }

    // Skips every check and lands even over a status. See GENERATION_SEAMS.md §2 (Pre-move checks).
    private bool SleepsRechargingTarget(Attack move, DamageCategory category, bool usingStruggle)
    {
        if (
            !_rules.SleepMoveIgnoresChecksOnRechargingTarget
            || !Target.Battle.IsRecharging
            || move.StatusEffect != StatusCondition.Sleep
            || !IsStatusMove(move, category, usingStruggle)
        )
            return false;
        InflictStatus(move);
        return true;
    }

    // True when the move ended here. See GENERATION_SEAMS.md §2 (Pre-hit checks).
    private bool StatusMoveStopsBeforeHitTest(Attack move)
    {
        if (move.Effect == MoveEffect.Confuse)
        {
            if (Target.Battle.SubstituteHp == 0 || !_rules.SubstituteStopsPureStatusMove(move))
                return false;
            _emitter?.Emit(StatusMoveFailure(_rules.PrimaryEffectFailureAnnouncement, move));
            return true;
        }
        if (move.StatusEffect == StatusCondition.None)
            return false;

        if (Target.Battle.SubstituteHp > 0 && _rules.SubstituteStopsPureStatusMove(move))
        {
            _emitter?.Emit(StatusMoveFailure(_rules.StatusMoveNoOpAnnouncement, move));
            return true;
        }
        if (Target.Battle.Status != StatusCondition.None && _rules.StatusedTargetBlocksNewStatus)
        {
            AnnounceAlreadyStatused(move);
            return true;
        }
        if (_rules.PureStatusMoveCanAffect(Target, move.StatusEffect))
            return false;
        _emitter?.Emit(StatusMoveFailure(_rules.StatusMoveNoOpAnnouncement, move));
        return true;
    }

    private bool StatDownStopsBeforeHitTest(Attack move)
    {
        if (Target.Battle.SubstituteHp > 0 && _rules.SubstituteStopsPureStatusMove(move))
        {
            _emitter?.Emit(StatusMoveFailure(_rules.PrimaryEffectFailureAnnouncement, move));
            return true;
        }
        if (!Target.Battle.HasMist || !_rules.MistStopsStatDrop(isSecondary: false))
            return false;
        _emitter?.Emit(MistBlockLine(Target));
        return true;
    }

    private BattleEvent MistBlockLine(Creature holder) =>
        _rules.MistBlockAnnouncement switch
        {
            MistBlockAnnouncement.Failed => new MoveFailed(),
            MistBlockAnnouncement.ProtectedByMist => new StatDropBlocked(holder.Name, holder.Id),
            _ => throw new ArgumentOutOfRangeException(
                nameof(_rules.MistBlockAnnouncement),
                _rules.MistBlockAnnouncement,
                null
            ),
        };

    private void AnnounceAlreadyStatused(Attack move)
    {
        if (
            move.StatusEffect == StatusCondition.Sleep
            && Target.Battle.Status == StatusCondition.Sleep
        )
            _emitter?.Emit(new AlreadyAsleep(Target.Name, Target.Id));
        else
            _emitter?.Emit(StatusMoveFailure(_rules.StatusMoveNoOpAnnouncement, move));
    }

    private BattleEvent MissEvent(Attack move, bool isStatusMove)
    {
        if (move.Effect == MoveEffect.LeechSeed)
            return StatusMoveFailure(
                _rules.LeechSeedFailureAnnouncement(LeechSeedFailure.Missed),
                move
            );
        if (isStatusMove && move.StatusEffect != StatusCondition.None)
            return StatusMoveFailure(_rules.StatusMoveMissAnnouncement, move);
        if (
            isStatusMove
            && (
                IsFoeStatDown(move)
                || move.Effect is MoveEffect.Confuse or MoveEffect.Disable or MoveEffect.Mimic
            )
        )
            return StatusMoveFailure(_rules.PrimaryEffectFailureAnnouncement, move);
        return MoveFailureEvents.Miss(_rules, Source, move.Name ?? "");
    }

    private BattleEvent StatusMoveFailure(MoveFailureAnnouncement announcement, Attack move) =>
        MoveFailureEvents.For(
            _rules,
            announcement,
            Source,
            Target,
            move.Name ?? "",
            UnaffectedCause.StatusMove
        );

    private void ApplyFailedHitSideEffects(Attack move, DamageCategory category, bool crashes)
    {
        if (category == DamageCategory.SelfDestruct)
        {
            Source.Attributes.ReceiveDamage(Source.Attributes.HP);
            BuildRage(RageTrigger.MissedSelfDestruct, move);
        }

        if (crashes && move.Effect == MoveEffect.Crash)
        {
            int crash = _rules.CalculateCrashDamage(Source);
            _lastDamage.Value = SelfInflictedDamage.Apply(
                Source,
                Target,
                crash,
                _rules,
                _emitter,
                hp => new CrashDamage(Source.Name, Source.Id, crash, hp)
            );
        }
    }

    private bool ThawsAt(FireThawTiming moment) =>
        _rules.FireThawTiming switch
        {
            FireThawTiming.AfterDamageOnSurvivor or FireThawTiming.BeforeDamage =>
                _rules.FireThawTiming == moment,
            _ => throw new ArgumentOutOfRangeException(nameof(moment), _rules.FireThawTiming, null),
        };

    // The rules time it against the damage (GENERATION_SEAMS.md §2, Freeze).
    private bool TryThawTarget(Attack move)
    {
        if (
            !Target.IsAlive()
            || Target.Battle.Status != StatusCondition.Freeze
            || !_rules.CanThawFrozenTarget(move)
            || (TargetShieldedBySubstitute && _rules.SubstituteStopsThaw)
        )
            return false;

        Target.Battle.Status = StatusCondition.None;
        _emitter?.Emit(new StatusCleared(Target.Name, Target.Id, StatusCondition.Freeze));
        return true;
    }

    // Every category deals through DealDamageToTarget; returns what drain, recoil, binding and recharge read.
    private int ResolveDamage(
        Attack move,
        DamageCategory category,
        bool usingStruggle,
        double effectiveness,
        Strike? strike,
        int screenMult
    )
    {
        int damage = 0;

        // Snapshot before any damage lands (OHKO / Super Fang read the target's current HP) — rides on this
        // attack's DamageDealt events as the Dev Mode range (see _hitRange).
        _hitRange = DamageCalculator.EstimateRange(Source, Target, move, _typeChart, _rules, _side);

        switch (category)
        {
            case DamageCategory.Standard:
            case DamageCategory.Drain:
            {
                if (strike is { } first)
                {
                    bool isMultiHit = !usingStruggle && move.Effect == MoveEffect.MultiHit;
                    int recorded = 0;
                    int landed = 0;
                    bool cutShort = false;
                    for (int i = 0; i < first.Hits && Target.IsAlive() && !cutShort; i++)
                    {
                        int hitDamage = first.Damage;
                        bool isCrit = first.IsCrit;
                        if (i > 0 && !_rules.MultiHitRepeatsFirstStrike)
                            hitDamage = RollCritAndDamage(move, category, screenMult, out isCrit);
                        _laterStrike = i > 0;
                        DealDamageToTarget(hitDamage, effectiveness, isCrit);
                        recorded += _lastDamage.Value;
                        landed++;
                        if (isMultiHit)
                            BuildRageAfterStrike(move);
                        cutShort = i == 0 && isMultiHit && BreakCancels(move.Effect, category);
                    }
                    _laterStrike = false;

                    if (isMultiHit && !cutShort)
                        _emitter?.Emit(new MultiHitCompleted(landed));

                    if (
                        category == DamageCategory.Drain
                        && recorded > 0
                        && !BreakCancels(move.Effect, category)
                    )
                    {
                        int heal = Math.Max(1, recorded * move.DrainPercent / 100);
                        Source.Attributes.ReceiveHealing(heal);
                        if (_rules.DrainHealIsLastDamage)
                            _lastDamage.Value = heal;
                        _emitter?.Emit(
                            new DrainHealed(Source.Name, Source.Id, heal, Source.Attributes.HP)
                        );
                    }
                    damage = recorded;
                }
                break;
            }

            case DamageCategory.Fixed:
                damage = move.FixedDamageValue ?? 1;
                DealDamageToTarget(damage, 1.0, false);
                break;

            case DamageCategory.LevelBased:
                damage = DamageCalculator.CalculateLevelBasedDamage(Source);
                DealDamageToTarget(damage, 1.0, false);
                break;

            case DamageCategory.OHKO:
                damage =
                    Target.Battle.SubstituteHp > 0
                        ? _rules.OhkoDamageToSubstitute
                        : Target.Attributes.HP;
                _ohkoStrike = true;
                DealDamageToTarget(damage, effectiveness, false);
                break;

            case DamageCategory.SelfDestruct:
                if (strike is { } blast)
                {
                    damage = blast.Damage;
                    DealDamageToTarget(damage, effectiveness, blast.IsCrit);
                }
                if (!BreakCancels(move.Effect, category))
                    Source.Attributes.ReceiveDamage(Source.Attributes.HP);
                break;

            case DamageCategory.SuperFang:
                damage = DamageCalculator.CalculateSuperFangDamage(Target);
                DealDamageToTarget(damage, 1.0, false);
                break;

            case DamageCategory.Psywave:
                damage = _rules.RollPsywaveDamage(Source, _side, _rng);
                DealDamageToTarget(damage, 1.0, false);
                break;
        }

        return damage;
    }

    // GENERATION_SEAMS.md §2 (Rage): ends every strike.
    private void BuildRageAfterStrike(Attack move)
    {
        if (!_strikePending)
            return;
        _strikePending = false;
        if (_laterStrike && !_rules.RageBuildsOn(RageTrigger.LaterStrike, move))
            return;
        BuildRage(_strikeSoaked ? RageTrigger.SoakedStrike : RageTrigger.Strike, move);
    }

    // GENERATION_SEAMS.md §2 (Rage; Staged stats).
    private void BuildRage(RageTrigger trigger, Attack move)
    {
        if (!Target.Battle.IsRaging || !Target.IsAlive() || !_rules.RageBuildsOn(trigger, move))
            return;
        int delta = _rules.RageAttackStagesPerHit;
        bool failsAtClamp = StagedStats.ChangeFailsAtTheClamp(
            Target,
            StageStat.Attack,
            delta,
            _rules
        );
        int before = Target.Battle.Stages.Attack;
        int newStage = ApplyStageChange(Target, StageStat.Attack, delta);
        if (newStage == before)
            return;
        if (_rules.RageBuildLine == RageBuildLine.Building)
            _emitter?.Emit(new RageBuilding(Target.Name, Target.Id));
        if (failsAtClamp)
        {
            ApplyStageChange(Target, StageStat.Attack, before - newStage);
            EmitStatCapAnnouncement(Target);
            return;
        }
        // pokered flips the turn for Rage's rise, so the hitter is the actor's foe (core.asm:4935-4937).
        StoredStats.AfterStageChange(Target, StageStat.Attack, Source, _rules);
        _emitter?.Emit(
            new StatStageChanged(
                Target.Name,
                Target.Id,
                StageStat.Attack.ToString(),
                delta,
                newStage
            )
        );
    }

    // A binding continuation: no rolls, no crit or effectiveness line; GEN_DIFFERENCES.md → Binding.
    private void ReplayHit(int damage)
    {
        _hitRange = DamageRange.Exact(damage);
        DealDamageToTarget(damage, 1.0, false);
    }

    // Runs a called move on a temporary wrapper, so it costs no PP of its own; null runs Struggle.
    private Task ExecuteInner(Attack? move) =>
        new AttackAction(
            Source,
            Target,
            move is null ? null : new PokemonAttack(move),
            _typeChart,
            _rules,
            _emitter,
            _movePool,
            _rng,
            _battleEscapable,
            _side,
            _lastDamage,
            _input,
            _ownMoves,
            _foeMoves
        )
        {
            CallingSlot = CallingSlot ?? _selectedMove,
        }.ExecuteAsync();

    private void AccumulateBideDamage(int dmg)
    {
        if (
            Target.Battle.BideTurnsRemaining > 0
            && _rules.BideAccumulation == BideAccumulation.EachHitTaken
        )
            Target.Battle.BideDamageAccumulated += dmg;
    }

    // The current attack's non-crit damage range, stamped onto its DamageDealt events (Dev Mode combat log).
    // Set once at the top of ResolveDamage; a field rather than a parameter so every DealDamageToTarget call
    // site (one per damage category) carries it without a signature change.
    private DamageRange? _hitRange;

    // Any multi-hit strike after the first; a field for the same reason as _hitRange.
    private bool _laterStrike;

    private bool _ohkoStrike;

    // Set by every DealDamageToTarget, consumed by BuildRageAfterStrike.
    private bool _strikePending;
    private bool _strikeSoaked;

    // Every damage category lands here, so the Substitute soak is never missed (GEN_DIFFERENCES.md, Substitute).
    private void DealDamageToTarget(int dmg, double effectiveness, bool isCrit)
    {
        _strikePending = true;
        _strikeSoaked = Target.Battle.SubstituteHp > 0;
        _lastDamage.Value = dmg;
        bool printsCritLine = isCrit && !(_laterStrike && _rules.MultiHitRepeatsFirstStrike);
        bool printsEffectivenessLine =
            !_laterStrike || _rules.EffectivenessLineRepeatsOnEveryStrike;
        if (Target.Battle.SubstituteHp > 0)
        {
            bool broke = SubstituteStrikes.StrikeDecoy(Target.Battle, dmg, _rules);
            _brokeSubstitute |= broke;
            SubstituteStrikes.AnnounceStrike(
                Target,
                Target.Battle.SubstituteHp,
                broke,
                _rules,
                _emitter
            );
            if (
                _rules.SoakedHitPrintsCritAndEffectiveness
                && (
                    printsCritLine
                    || _ohkoStrike
                    || (printsEffectivenessLine && effectiveness != 1.0)
                )
            )
                _emitter?.Emit(
                    new SoakedHitReport(
                        Target.Name,
                        Target.Id,
                        printsCritLine,
                        _ohkoStrike,
                        effectiveness,
                        printsEffectivenessLine,
                        _rules.HitLineWording
                    )
                );
            return;
        }

        int hpBefore = Target.Attributes.HP;
        Target.Attributes.ReceiveDamage(dmg);
        if (_rules.DrainAndRecoilUseHpLost)
            _lastDamage.Value = Math.Min(dmg, hpBefore);
        AccumulateBideDamage(_lastDamage.Value);

        _emitter?.Emit(
            new DamageDealt(
                Target.Name,
                Target.Id,
                dmg,
                effectiveness,
                Target.Attributes.HP,
                Target.Attributes.MaxHP,
                isCrit,
                _hitRange?.Min,
                _hitRange?.Max,
                printsCritLine,
                _ohkoStrike,
                printsEffectivenessLine,
                _rules.HitLineWording
            )
        );
    }

    private bool TargetShieldedBySubstitute => _targetShieldedAtImpact;

    private bool SubstituteStops(Attack attack, SecondaryEffectKind kind) =>
        attack.BaseDamage > 0
            ? _rules.SubstituteStopsSecondary(kind)
            : _rules.SubstituteStopsPureStatusMove(attack);

    private bool BreakCancels(MoveEffect effect, DamageCategory category) =>
        _brokeSubstitute && _rules.SubstituteBreakCancels(effect, category);

    private void TryApplyStatus(Attack attack)
    {
        if (attack.StatusEffect == StatusCondition.None)
            return;
        if (Target.Battle.Status != StatusCondition.None && _rules.StatusedTargetBlocksNewStatus)
        {
            // Only a pure status move announces a refused status (GENERATION_SEAMS.md §2).
            if (attack.BaseDamage == 0)
                AnnounceAlreadyStatused(attack);
            return;
        }
        if (!Target.IsAlive())
            return;
        if (TargetShieldedBySubstitute && SubstituteStops(attack, SecondaryEffectKind.Status))
            return;

        // Only a pure status move announces this; a damaging move's hit already landed.
        bool canAffect =
            attack.BaseDamage == 0
                ? _rules.PureStatusMoveCanAffect(Target, attack.StatusEffect)
                : _rules.CanReceiveStatus(Target, attack.StatusEffect, attack.DamageType);
        if (!canAffect)
        {
            if (attack.BaseDamage == 0)
                _emitter?.Emit(StatusMoveFailure(_rules.StatusMoveNoOpAnnouncement, attack));
            return;
        }

        int chance = _rules.GetSecondaryEffectChance(attack, SecondaryEffectKind.Status);
        if (!_rules.SecondaryHits(chance, _rng))
            return;

        InflictStatus(attack);
    }

    private void InflictStatus(Attack attack)
    {
        Target.Battle.Status = attack.StatusEffect;
        StoredStats.AfterStatusInflicted(Target, _rules);

        if (attack.StatusEffect == StatusCondition.Sleep)
        {
            Target.Battle.SleepTurns = _rules.RollSleepTurns();
            StatusResolver.ClearRechargeOn(Target, RechargeClearingInfliction.Sleep, _rules);
        }
        else if (attack.StatusEffect == StatusCondition.Freeze)
        {
            StatusResolver.ClearRechargeOn(Target, RechargeClearingInfliction.Freeze, _rules);
        }
        else if (attack.StatusEffect == StatusCondition.BadPoison)
        {
            Target.Battle.ToxicCounter = 1;
        }

        _emitter?.Emit(new StatusApplied(Target.Name, Target.Id, attack.StatusEffect));
    }

    private void TryApplyStatEffect(Attack attack)
    {
        var se = attack.StatEffect;
        if (se == null)
            return;
        if (!Target.IsAlive() && se.Target == StageTarget.Foe)
            return;

        Creature affected = se.Target == StageTarget.Self ? Source : Target;

        if (
            IsFoeStatDown(attack)
            && attack.BaseDamage > 0
            && HandicapFails(attack, isSecondary: true)
        )
            return;

        if (
            se.Target == StageTarget.Foe
            && TargetShieldedBySubstitute
            && SubstituteStops(attack, SecondaryEffectKind.StatStage)
        )
            return;

        // Self-inflicted drops and any raise are unaffected by Mist.
        if (
            se.Target == StageTarget.Foe
            && se.Delta < 0
            && affected.Battle.HasMist
            && _rules.MistStopsStatDrop(isSecondary: attack.BaseDamage > 0)
        )
        {
            _emitter?.Emit(MistBlockLine(affected));
            return;
        }

        // IBattleRules.GetSecondaryEffectChance, not the StatEffectChance column directly (GENERATION_SEAMS.md).
        int chance = _rules.GetSecondaryEffectChance(attack, SecondaryEffectKind.StatStage);
        if (!_rules.SecondaryHits(chance, _rng))
            return;

        int before = affected.Battle.Stages.Of(se.Stat);
        int newStage = StagedStats.ChangeFailsAtTheClamp(affected, se.Stat, se.Delta, _rules)
            ? before
            : ApplyStageChange(affected, se.Stat, se.Delta);

        if (newStage != before)
        {
            StoredStats.AfterStageChange(affected, se.Stat, Target, _rules);
            _emitter?.Emit(
                new StatStageChanged(
                    affected.Name,
                    affected.Id,
                    se.Stat.ToString(),
                    se.Delta,
                    newStage
                )
            );
            return;
        }

        // Only a primary stat move announces a stat that didn't move (StatStageCapAnnouncement).
        if (attack.BaseDamage == 0)
            EmitStatCapAnnouncement(affected);
    }

    private void EmitStatCapAnnouncement(Creature affected)
    {
        BattleEvent? announcement = _rules.StatStageCapAnnouncement switch
        {
            StatCapAnnouncement.NothingHappened => new ButNothingHappened(
                affected.Name,
                affected.Id
            ),
            _ => null,
        };
        if (announcement is not null)
            _emitter?.Emit(announcement);
    }

    private static bool IsFoeStatDown(Attack attack) =>
        attack.StatEffect is { Target: StageTarget.Foe, Delta: < 0 };

    // The AI handicap; a primary move's fail precedes accuracy, a secondary's precedes the Substitute check.
    private bool HandicapFails(Attack attack, bool isSecondary) =>
        _rules.StatDownHandicapApplies(_side, attack, isSecondary)
        && _rules.RollStatDownHandicapFails();

    // Asks this side's input which target move Mimic copies; GENERATION_SEAMS.md §2.
    private async Task<int?> ChooseMimicMoveAsync(Attack attack)
    {
        if (
            attack.Effect != MoveEffect.Mimic
            || _rules.MimicPickFor(_side) != MimicPick.UserChooses
            || _selectedMove is null
        )
            return null;
        var moves = MimicEffect.Copyable(Target, _rules);
        if (moves.Count == 0)
            return null;
        _emitter?.Emit(
            new MimicChoiceOffered(Source.Name, Source.Id, moves.Select(m => m.Name ?? "").ToList())
        );
        int index = _input is null
            ? 0
            : await _input.ChooseMimicMoveAsync(new MimicChoiceContext(Source, moves));
        return index >= 0 && index < moves.Count ? index : 0;
    }

    // Post-damage move effects (Haze, Counter, Reflect, Transform, Rest, Substitute …) live behind
    // IMoveEffect in the MoveEffects registry, keyed by MoveEffect (mirroring LockInMechanics.For). One
    // runs per move; the context's DealDamage delegate keeps the soak / Bide / shared last damage centralized.
    private void TryApplyMoveEffect(Attack attack, int damage, int? mimicChoice = null)
    {
        var effect = MoveEffects.For(attack.Effect);
        if (effect is null)
            return;

        effect.Apply(
            new MoveEffectContext
            {
                Source = Source,
                Target = Target,
                Attack = attack,
                SelectedMove = _selectedMove,
                MoveSlot = CallingSlot ?? _selectedMove,
                Damage = damage,
                Rules = _rules,
                Rng = _rng,
                Emitter = _emitter,
                TargetShieldedBySubstitute = TargetShieldedBySubstitute,
                BattleEscapable = _battleEscapable,
                MimicChoice = mimicChoice,
                Side = _side,
                DealDamage = DealDamageToTarget,
                LastDamage = _lastDamage,
                FoeMoves = _foeMoves,
            }
        );
    }

    private static int ApplyStageChange(Creature creature, StageStat stat, int delta) =>
        stat switch
        {
            StageStat.Attack => After(
                () => creature.Battle.Stages.RaiseAttack(delta),
                () => creature.Battle.Stages.Attack
            ),
            StageStat.Defense => After(
                () => creature.Battle.Stages.RaiseDefense(delta),
                () => creature.Battle.Stages.Defense
            ),
            StageStat.Special => After(
                () => creature.Battle.Stages.RaiseSpecial(delta),
                () => creature.Battle.Stages.Special
            ),
            StageStat.Speed => After(
                () => creature.Battle.Stages.RaiseSpeed(delta),
                () => creature.Battle.Stages.Speed
            ),
            StageStat.Accuracy => After(
                () => creature.Battle.Stages.RaiseAccuracy(delta),
                () => creature.Battle.Stages.Accuracy
            ),
            StageStat.Evasion => After(
                () => creature.Battle.Stages.RaiseEvasion(delta),
                () => creature.Battle.Stages.Evasion
            ),
            _ => 0,
        };

    private static int After(Action mutate, Func<int> read)
    {
        mutate();
        return read();
    }
}
