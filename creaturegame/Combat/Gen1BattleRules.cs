using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

public sealed class Gen1BattleRules : IBattleRules
{
    /// <summary>Default singleton — uses the shared global RNG.</summary>
    public static readonly Gen1BattleRules Instance = new();

    private readonly IRandomSource _rng;

    /// <param name="rng">RNG source for the random rolls (sleep/binding turns, damage
    /// variance). Defaults to the shared global source; pass a <see cref="SeededRandomSource"/>
    /// for reproducible battles.</param>
    public Gen1BattleRules(IRandomSource? rng = null) => _rng = rng ?? SystemRandomSource.Instance;

    // Gen 1: only Fire-type moves that can inflict burn thaw a frozen target.
    // Fire Spin cannot burn, so it does not thaw — even though it is Fire-type.
    public bool CanThawFrozenTarget(Attack move) =>
        move.DamageType == DamageType.Fire && move.StatusEffect == StatusCondition.Burn;

    // pokered core.asm:3238-3242 skips the side effects on a fainted target; effects.asm:312 CheckDefrost.
    public FireThawTiming FireThawTiming => FireThawTiming.AfterDamageOnSurvivor;

    // pokered effects.asm:202-204 jumps to CheckDefrost, which returns without the status roll.
    public bool ThawEndsTheHitsSideEffect => true;

    // pokered effects.asm:89-92, :202-204.
    public bool StatusedTargetBlocksNewStatus => true;

    // Gen 1 freeze is permanent until hit by the right move; no random per-turn thaw.
    public int FreezeRandomThawPercent => 0;

    // pokered core.asm RandomizeDamage: a roll of 217-255, then ÷ 255.
    private const int VarianceMinRoll = 217;
    private const int VarianceMaxRoll = 255;

    public int RollDamageVariance() => _rng.Next(VarianceMinRoll, VarianceMaxRoll + 1);

    public (int Min, int Max) DamageVarianceRange => (VarianceMinRoll, VarianceMaxRoll);

    public int DamageVarianceDivisor => 255;

    // Gen 1 sleep lasts 1–7 turns.
    public int RollSleepTurns() => _rng.Next(1, 8);

    // Gen 1 confusion lasts 1–4 turns. The counter is one higher (2–5) because
    // StatusResolver decrements it before checking for clear (see RollConfusionTurns doc).
    public int RollConfusionTurns() => _rng.Next(2, 6);

    public RedundantConfuseAnnouncement RedundantConfusionAnnouncement =>
        RedundantConfuseAnnouncement.FailedGeneric;

    // pokered core.asm:3412-3419: at 0 only ConfusedNoMoreText prints.
    public bool ConfusionEndTurnPrintsConfusedLine => false;

    // pokered core.asm:3412-3417 goes on to the later checks.
    public bool ConfusionEndingTurnActs => true;

    // pokered effects.asm:1139-1141 checks CONFUSED first.
    public bool RunningConfusionRerolls => false;

    public StatCapAnnouncement StatStageCapAnnouncement => StatCapAnnouncement.NothingHappened;

    // Gen 1: a confused creature hits itself 50% of the time.
    public int ConfusionSelfHitPercent => 50;

    // pokered core.asm HandleSelfConfusionDamage: power 40, no RandomizeDamage, the foe's Reflect bit.
    public int ConfusionSelfHitPower => 40;

    public bool ConfusionSelfHitRollsVariance => false;

    public bool ConfusionSelfHitUsesFoeReflect => true;

    // pokered core.asm:4299-4465 CalculateDamage; a crit doubles the level (:4135-4138), not the damage.
    public int BaseDamage(int level, int power, int attack, int defense, bool isCrit)
    {
        int critLevel = isCrit ? level * 2 : level;
        int damage = (2 * critLevel / 5 + 2) * power * attack / Math.Max(1, defense) / 50;
        return Math.Min(damage, MaxNeutralDamage - MinNeutralDamage) + MinNeutralDamage;
    }

    // pokered constants/battle_constants.asm.
    private const int MaxNeutralDamage = 999;
    private const int MinNeutralDamage = 2;

    // pokered core.asm:5101-5185 AdjustDamageForMoveType: every step rounds down.
    public int TypedDamage(int damage, bool sameType, double firstMatchup, double secondMatchup)
    {
        if (sameType)
            damage += damage / 2;
        damage = (int)(damage * firstMatchup);
        return (int)(damage * secondMatchup);
    }

    // Gen 1 stores one effect chance per move, so every secondary effect kind reads the same column.
    public int GetSecondaryEffectChance(Attack move, SecondaryEffectKind effect) =>
        move.EffectChance ?? 100;

    // Gen 1: a 1–100 roll lands the secondary effect when it's <= the percent chance (chance 0
    // never procs, 100 always does). A simplification of Gen 1's true n/256 internal scale.
    public bool SecondaryHits(int chancePercent, IRandomSource rng) =>
        rng.Next(1, 101) <= chancePercent;

    // Gen 1 multi-hit distribution: 2 and 3 hits at 3/8 each, 4 and 5 hits at 1/8 each.
    public int RollMultiHitCount() =>
        _rng.Next(8) switch
        {
            0 or 1 or 2 => 2,
            3 or 4 or 5 => 3,
            6 => 4,
            _ => 5,
        };

    // Gen 1: Pay Day yields money equal to twice the user's level.
    public int PayDayCoinMultiplier => 2;

    // wBattleResult must be 0: pokered end_of_battle.asm, core.asm:817, :1031, :2293.
    public int CoinsPickedUp(ScatteredCoins coins, BattleEnding ending, bool ownMemberFainted) =>
        ending == BattleEnding.Won || (ending == BattleEnding.Fled && !ownMemberFainted)
            ? coins.ByPlayer + coins.ByFoe
            : 0;

    // Gen 1 Struggle recoil: half the damage dealt to the target.
    public int CalculateStruggleRecoil(Creature source, int damageDealt) =>
        Math.Max(1, damageDealt / 2);

    // pokered data/moves/moves.asm:178: Struggle is a Normal move like any other.
    public StruggleTyping StruggleTyping => StruggleTyping.NormalMove;

    // pokered core.asm:2715-2756 AnyMoveToSelect: PP left, the disabled slot's PP ignored.
    public bool MoveSelectable(PokemonAttack move, Creature user) =>
        move.PowerPointsCurrent > 0 && move != user.Battle.DisabledMove;

    public NoMovesLeftLine NoMovesLeftLine => NoMovesLeftLine.HasNoMovesLeft;

    // pokered effects.asm:1283-1285 SplashEffect prints NoEffectText.
    public SplashLine SplashLine => SplashLine.NoEffect;

    // pokered core.asm:550-571 HandlePoisonBurnLeechSeed_DecreaseOwnHP serves all three.
    public int BurnDamage(int maxHp) => Math.Max(1, maxHp / 16);

    public int PoisonDamage(int maxHp) => Math.Max(1, maxHp / 16);

    public int LeechSeedDrain(int maxHp) => Math.Max(1, maxHp / 16);

    // pokered core.asm:616-666: "bc isn't updated if HP subtracted was capped to prevent overkill".
    public int LeechSeedHeal(int drain, int hpLost) => drain;

    // pokered core.asm:6283-6364 QuarterSpeedDueToParalysis and HalveAttackDueToBurn.
    public int StatusPenaltyDivisor(StageStat stat, StatusCondition status) =>
        (stat, status) switch
        {
            (StageStat.Speed, StatusCondition.Paralysis) => 4,
            (StageStat.Attack, StatusCondition.Burn) => 2,
            _ => 1,
        };

    // pokered core.asm:561-591: the 1/16 is floored to at least 1, then multiplied by the counter.
    public int BadPoisonDamage(int maxHp, int toxicCounter) =>
        Math.Max(1, maxHp / 16) * toxicCounter;

    // core.asm:546-591: every tick of a badly poisoned creature, Leech Seed's included, advances the counter.
    public bool LeechSeedDrainUsesToxicCounter => true;

    // core.asm:546-591 reads only the BADLY_POISONED bit, not which status ticks.
    public bool BadPoisonScalesBurnAndPoison => true;

    // pokered move_effects/heal.asm:29-37 writes only the status byte.
    public bool RestKeepsBadPoison => true;

    // pokered item_effects.asm:904-905 clears the bit; the Full Restore heal path (:1153-1176) doesn't.
    public bool StatusCureItemClearsBadPoison(bool alsoHealedHp) => !alsoHealedHp;

    // Gen 1: binding uses the multi-hit 2–5 odds (pokered effects.asm TrappingEffect).
    public int RollBindingTurns() =>
        _rng.Next(8) switch
        {
            0 or 1 or 2 => 2,
            3 or 4 or 5 => 3,
            6 => 4,
            _ => 5,
        };

    // pokered core.asm .MultiturnMoveCheck jumps past damage calculation and MoveHitTest.
    public bool BindingContinuationReplaysDamage => true;

    // pokered core.asm: only MoveHitTest's .moveMissed clears USING_TRAPPING_MOVE.
    public bool BindingLockSurvivesTypeMiss => true;

    // pokered core.asm:3554-3566 .MultiturnMoveCheck repeats the move while USING_TRAPPING_MOVE is set.
    public bool BindingLocksUser => true;

    // Gen 1: a missed Jump Kick / Hi Jump Kick deals a flat 1 HP of crash damage to the user.
    public int CalculateCrashDamage(Creature user) => 1;

    // Gen 1: recoil moves deal 1/4 of the damage dealt back to the user (minimum 1).
    public int CalculateRecoilDamage(int damageDealt) => Math.Max(1, damageDealt / 4);

    // Gen 1: Thrash / Petal Dance attack for 3 or 4 turns (pokered's counter of 2-3 follows the first).
    public int RollRampageTurns() => _rng.Next(3, 5);

    // .ThrashingAboutCheck prints ThrashingAboutText and jumps past DisplayUsedMoveText (core.asm:3531-3552).
    public RampageRepeatAnnouncement RampageRepeatAnnouncement =>
        RampageRepeatAnnouncement.ThrashingAbout;

    // The lock's end sets CONFUSED with no text and always writes a fresh 2–5 counter (core.asm:3545-3550).
    public bool RampageEndAnnouncesConfusion => false;

    public bool RampageEndOverwritesConfusion => true;

    // pokered .ThrashingAboutCheck counts the turn down before MoveHitTest (core.asm:3531-3552).
    public RampageMissedTurn RampageMissedTurn => RampageMissedTurn.Counts;

    // Gen 1: Disable locks a move out for 1–8 turns (pokered DisableEffect: `and $7` / `inc a`).
    public int RollDisableTurns() => _rng.Next(8) + 1;

    // pokered effects.asm:1304-1343 rolls slots until one holds a move with PP.
    public DisableTarget DisableTarget => DisableTarget.RandomMoveWithPp;

    // pokered move_effects/conversion.asm copies wEnemyMonType1 and Type2.
    public ConversionSource ConversionSource => ConversionSource.TargetsTypes;

    // pokered data/text/text_3.asm:264-266 _ConvertedTypeText.
    public ConversionLine ConversionLine => ConversionLine.ConvertedToTargetsType;

    // pokered move_effects/transform.asm:57-132: species, types, moves, DVs, stats and stat mods.
    public TransformCopiedTraits TransformCopies => TransformCopiedTraits.All;

    // pokered move_effects/transform.asm:105-117 gives every copied move 5 PP.
    public int TransformedMovePp(Attack move) => 5;

    public bool TransformFailsOnTransformedTarget => false;

    // pokered move_effects/transform.asm never touches wPlayerDisabledMove.
    public bool TransformClearsUsersDisable => false;

    // ── Move-specific damage quirks ──────────────────────────────────────────────

    // Gen 1: an OHKO fails when the target's in-battle Speed beats the user's (a Speed check, not level).
    public bool OneHitKoSucceeds(Creature user, Creature target) =>
        StatusResolver.EffectiveSpeed(user, this) >= StatusResolver.EffectiveSpeed(target, this);

    // pokered core.asm PrintMoveFailureText: wCriticalHitOrOHKO $ff prints _UnaffectedText.
    public MoveFailureAnnouncement OneHitKoFailureAnnouncement =>
        MoveFailureAnnouncement.Unaffected;

    // pokered core.asm:4566-4582 HandleCounterMove.
    public bool CounterQualifies(Attack? foeSelected, Attack? foeLoaded, bool foeReleasedBide) =>
        foeSelected?.Effect != MoveEffect.Counter
        && foeLoaded is not null
        && (foeReleasedBide || HasGen1Power(foeLoaded)) // .UnleashEnergy sets power 1 (:3508)
        && foeLoaded.DamageType is DamageType.Normal or DamageType.Fighting;

    // core.asm:4594-4604: doubled in place, capped at $FFFF.
    public int CounterDamage(int lastDamage) => Math.Min(lastDamage * 2, 0xFFFF);

    // pokered power > 0 on our imported shapes (GENERATION_SEAMS.md §2, Counter).
    private static bool HasGen1Power(Attack move) =>
        move.BaseDamage > 0
        || move.DamageCategory != DamageCategory.Standard
        || move.Effect == MoveEffect.Counter;

    // Gen 1: Self-Destruct / Explosion halve the target's Defense before the damage calculation.
    public int SelfDestructDefenseDivisor => 2;

    // pokered core.asm:3222-3237: ExplodeEffect runs after a miss too.
    public bool SelfDestructFaintsUser(bool landed) => true;

    // pokered core.asm:5240-5246 MoveHitTest .dreamEaterCheck.
    public bool DreamEaterAffects(Creature target) => target.Battle.Status == StatusCondition.Sleep;

    // Gen 1: Rage raises the user's Attack by one stage each time it is hit while raging.
    public int RageAttackStagesPerHit => 1;

    // pokered effects.asm RageEffect runs from the post-damage dispatch, which a miss skips.
    public bool RageStartsBeforeHitTest => false;

    // pokered core.asm:3568-3579 .RageCheck forces Rage while USING_RAGE is set.
    public RageLock RageLock => RageLock.UntilUserLeaves;

    // pokered core.asm:3236-3243, soaked strikes and a missed Explosion (:3222-3225) included; GEN_DIFFERENCES.md → Rage.
    public bool RageBuildsOn(RageTrigger trigger, Attack move) =>
        trigger != RageTrigger.ZeroPowerMove || move.Effect == MoveEffect.Disable;

    // pokered core.asm:4941-4943, BuildingRageText before the rise.
    public RageBuildLine RageBuildLine => RageBuildLine.Building;

    // pokered core.asm:293-300 skips both resets while the player rages or owes a recharge.
    public bool FlinchesSurviveTurnEnd(Creature player) =>
        player.Battle.IsRaging || player.Battle.IsRecharging;

    // Gen 1: Recover / Soft-Boiled restore half of max HP.
    public double RecoverHealFraction => 0.5;

    // pokered heal.asm HealEffect_'s two-byte compare, bug included: GENERATION_SEAMS.md §2.
    public bool HealFails(int currentHp, int maxHp)
    {
        int borrow = (currentHp >> 8) < (maxHp >> 8) ? 1 : 0;
        return (((currentHp & 0xFF) - (maxHp & 0xFF) - borrow) & 0xFF) == 0;
    }

    public MoveFailureAnnouncement HealFailureAnnouncement => MoveFailureAnnouncement.Failed;

    public MoveFailureAnnouncement AlreadyActiveFailureAnnouncement =>
        MoveFailureAnnouncement.Failed;

    // pokered move_effects/haze.asm:33-59, CureVolatileStatuses.
    public HazeClears HazeClearedStates => HazeClears.All;

    // pokered move_effects/haze.asm:15-31.
    public HazeStatusCure HazeTargetStatusCure => HazeStatusCure.CureAndForfeitSleepOrFreezeTurn;

    // pokered data/text/text_3.asm:269-272.
    public HazeLine HazeLine => HazeLine.StatusChangesEliminated;

    // Gen 1: Reflect / Light Screen double the relevant defensive stat (crits ignore it).
    public int ScreenDefenseMultiplier => 2;

    // pokered core.asm:4040-4083: a type below SPECIAL checks Reflect, the rest Light Screen.
    public ScreenKind? ScreenFor(AttackType category) =>
        category switch
        {
            AttackType.Physical => ScreenKind.Reflect,
            AttackType.Special => ScreenKind.LightScreen,
            _ => null,
        };

    // pokered keeps each as a bit on the user, cleared by the switch-in's reset.
    public GuardDuration GuardDuration(GuardEffect effect) => Combat.GuardDuration.UntilUserLeaves;

    // pokered BideEffect sets 2-3 (effects.asm:764-789); .BideCheck first counts it on the next turn.
    public int RollBideTurns() => _rng.Next(3, 5);

    // pokered .BideCheck prints nothing until .UnleashEnergy (core.asm:3481-3507).
    public BideLine BideAnnouncement(BideTurn turn) =>
        turn == BideTurn.Release ? BideLine.UnleashedEnergy : BideLine.Silent;

    public int BideDamageMultiplier => 2;

    // pokered core.asm:3482-3500: .BideCheck adds wDamage on the Bide user's own turn.
    public BideAccumulation BideAccumulation => BideAccumulation.LastDamageOnOwnTurn;

    // pokered .UnleashEnergy skips the damage calc and MoveHitTest, missing only on 0 stored (core.asm:3503-3529).
    public BideReleaseChecks BideReleaseChecks => BideReleaseChecks.NothingStoredFails;

    // pokered core.asm:5328-5332: MoveHitTest's .moveMissed clears wDamage, for status effects that call it too.
    public bool MissZeroesLastDamage => true;

    // pokered core.asm:4703-4712: an overkill rewrites wDamage to the HP the target had.
    public bool DrainAndRecoilUseHpLost => true;

    // pokered move_effects/drain_hp.asm:1-13.
    public int DrainHeal(Attack move, int damage) => Math.Max(1, damage * move.DrainPercent / 100);

    // pokered drain_hp.asm:2-12: DrainHPEffect_ halves wDamage in place.
    public bool DrainHealIsLastDamage => true;

    // pokered data/battle/residual_effects_1.asm, and Counter (HandleCounterMove returns first, core.asm:3141).
    public bool SkipsDamageCalculation(Attack move) =>
        move.Effect == MoveEffect.Counter
        || move.BaseDamage == 0
            && move.DamageCategory == DamageCategory.Standard
            && (
                move.Effect
                    is MoveEffect.Conversion
                        or MoveEffect.Haze
                        or MoveEffect.ForceFlee
                        or MoveEffect.Teleport
                        or MoveEffect.Mist
                        or MoveEffect.FocusEnergy
                        or MoveEffect.Confuse
                        or MoveEffect.Heal
                        or MoveEffect.Rest
                        or MoveEffect.Transform
                        or MoveEffect.LightScreen
                        or MoveEffect.Reflect
                        or MoveEffect.Substitute
                        or MoveEffect.Mimic
                        or MoveEffect.LeechSeed
                        or MoveEffect.Splash
                || move.StatusEffect
                    is StatusCondition.Poison
                        or StatusCondition.BadPoison
                        or StatusCondition.Paralysis
            );

    public int RollPsywaveDamage(Creature source, BattleSide side, IRandomSource rng)
    {
        var (min, max) = PsywaveDamageRange(source, side);
        return rng.Next(min, max + 1);
    }

    // pokered core.asm: only the player's Psywave loop rejects a 0 roll.
    public (int Min, int Max) PsywaveDamageRange(Creature source, BattleSide side)
    {
        int min = side == BattleSide.Opponent ? 0 : 1;
        return (min, Math.Max(min, source.Level * 3 / 2 - 1));
    }

    // pokered effects.asm StatModifierDownEffect: enemy turn, non-link (we have no link battles).
    public bool StatDownHandicapApplies(BattleSide side, Attack move, bool isSecondary) =>
        side == BattleSide.Opponent;

    private const int StatDownHandicapFailBelow = 64;

    public bool RollStatDownHandicapFails() => _rng.Next(256) < StatDownHandicapFailBelow;

    // Gen 1: Rest forces the user asleep for exactly 2 turns (then it wakes and acts).
    public int RestSleepTurns => 2;

    // pokered move_effects/heal.asm:20-48: Rest heals to max and overwrites any status.
    public double RestHealFraction => 1.0;

    public bool RestReplacesStatus => true;

    public RestLine RestLine => RestLine.StartedSleeping;

    // pokered effects.asm:1211-1261: the player's Mimic opens a menu, the enemy's rolls a filled slot.
    public MimicPick MimicPickFor(BattleSide side) =>
        side == BattleSide.Player ? MimicPick.UserChooses : MimicPick.RandomSlot;

    // effects.asm:1224-1234 retries only an empty slot, so any move is copyable, Mimic included.
    public bool MimicCanCopy(Attack move) => true;

    // pokered effects.asm:1262-1267 writes only the move id, into the slot that ran the move.
    public int? MimicCopyPp => null;

    public bool MimicFailsOnKnownMove => false;

    public MimicSlot MimicWritesInto => MimicSlot.CallingSlot;

    // pokered core.asm:5013-5035 MetronomePickMove rerolls only Metronome and Struggle.
    public bool MetronomeCanCall(Attack move) =>
        move.Effect != MoveEffect.Metronome && move.Name != "struggle";

    // pokered core.asm:4981-4984 MirrorMoveCopyMove fails only on MIRROR_MOVE, so Struggle is copyable.
    public bool MirrorMoveCanCopy(Attack lastMove) => lastMove.Effect != MoveEffect.MirrorMove;

    // ── Type-based immunities ────────────────────────────────────────────────────

    // pokered effects.asm:194-212 FreezeBurnParalyzeEffect; PoisonEffect :94-98.
    public bool CanReceiveStatus(Creature target, StatusCondition status, DamageType moveType) =>
        status switch
        {
            StatusCondition.Poison or StatusCondition.BadPoison => !HasType(
                target,
                DamageType.Poison
            ),
            StatusCondition.Freeze or StatusCondition.Burn or StatusCondition.Paralysis => !HasType(
                target,
                moveType
            ),
            _ => true,
        };

    // Thunder Wave is the only Gen 1 status move that consults the type chart.
    public bool PureStatusMoveChecksTypeImmunity(Attack move) =>
        move.StatusEffect == StatusCondition.Paralysis && move.DamageType == DamageType.Electric;

    // Gen 1: Grass-types are immune to Leech Seed.
    public bool CanBeLeechSeeded(Creature target) => !HasType(target, DamageType.Grass);

    // pokered leech_seed.asm:2-32: every cause jumps to .moveMissed and EvadedAttackText.
    public MoveFailureAnnouncement LeechSeedFailureAnnouncement(LeechSeedFailure failure) =>
        MoveFailureAnnouncement.Evaded;

    // Gen 1: Roar/Whirlwind only end a wild battle; against a non-escapable foe they fail.
    public bool ForceFleeFailsVsTrainer => true;

    // pokered effects.asm SwitchAndTeleportEffect .notWildBattle1 prints _IsUnaffectedText.
    public MoveFailureAnnouncement ForceFleeTrainerFailureAnnouncement =>
        MoveFailureAnnouncement.Unaffected;

    // pokered effects.asm SwitchAndTeleportEffect: rand[0, user + target] >= target / 4 unless user >= target.
    public bool ForceFleeSucceeds(int userLevel, int targetLevel, IRandomSource rng) =>
        userLevel >= targetLevel || rng.Next(userLevel + targetLevel + 1) >= targetLevel / 4;

    // The failed roll jumps to PrintDidntAffectText.
    public MoveFailureAnnouncement ForceFleeWildFailureAnnouncement =>
        MoveFailureAnnouncement.DidntAffect;

    // pokered effects.asm SwitchAndTeleportEffect: Teleport jumps to PrintButItFailedText_ on every failure.
    public MoveFailureAnnouncement TeleportFailureAnnouncement => MoveFailureAnnouncement.Failed;

    // MainInBattleLoop returns as soon as wEscapedFromBattle is set.
    public bool FleeEndsTurnImmediately => true;

    // pokered item_effects.asm:113, ThrowBallAtTrainerMon.
    public ItemUseFailure? BallRefusalVsTrainer => ItemUseFailure.BlockedByTrainer;

    // Sleep/Poison/Paralyze effects jump to PrintDidntAffectText on an existing status or a Poison type.
    public MoveFailureAnnouncement StatusMoveNoOpAnnouncement =>
        MoveFailureAnnouncement.DidntAffect;

    // A 0-power move skips the main MoveHitTest; its effect's own miss also prints PrintDidntAffectText.
    public MoveFailureAnnouncement StatusMoveMissAnnouncement =>
        MoveFailureAnnouncement.DidntAffect;

    // Gen 1: a mid-turn faint ends the turn for both sides (Smogon RBY Mechanics Guide).
    public bool FaintEndsTurnImmediately => true;

    // pokered MainInBattleLoop, core.asm:413-468.
    public bool ResidualFollowsOwnAction => true;

    // pokered core.asm:370-412; a switch or item turn leaves its side's last selection standing.
    public bool PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng)
    {
        bool playerWinsTie = rng.Next(2) == 0;
        int playerPriority = player.SelectedPriority ?? 0;
        int foePriority = foe.SelectedPriority ?? 0;
        if (playerPriority != foePriority)
            return playerPriority > foePriority;
        return player.Speed == foe.Speed ? playerWinsTie : player.Speed > foe.Speed;
    }

    // pokered HandlePlayerMonFainted, core.asm:969-992: ChooseNextMon, then MainInBattleLoop.
    public ReplacementEntry ReplacementEntry => ReplacementEntry.AfterTurn;

    // pokered RemoveFaintedPlayerMon, core.asm:1022-1024.
    public bool FaintClearsStatus => true;

    // HandlePoisonBurnLeechSeed tests the faint only at its end (core.asm:525-527).
    public bool ResidualChecksFaintOnlyAtEnd => true;

    // Gen 1: Toxic reverts to regular Poison out of battle (the escalating counter is volatile); every
    // other major status carries unchanged.
    public StatusCondition CarryStatusOutOfBattle(StatusCondition status) =>
        status == StatusCondition.BadPoison ? StatusCondition.Poison : status;

    private static bool HasType(Creature c, DamageType type) => c.Type1 == type || c.Type2 == type;

    // ── Stat stages ────────────────────────────────────────────────────────────

    // pokered constants/battle_constants.asm MAX_STAT_LEVEL 13, with 7 as stage 0.
    public int MaxStatStage => 6;

    // pokered core.asm:6376-6452 CalculateModifiedStat reads StatModifierRatios.
    public (int Numerator, int Denominator) StatStageRatio(int stage) =>
        StatModifierRatios[Math.Clamp(stage, -6, 6) + 6];

    // pokered constants/battle_constants.asm MAX_STAT_VALUE.
    public int MaxStatValue => 999;

    // pokered CalculateModifiedStat, HalveAttackDueToBurn and QuarterSpeedDueToParalysis each raise 0 to 1.
    public int MinStatValue => 1;

    // pokered keeps a stage per stat in wPlayerMonStatMods; accuracy and evasion scale the hit chance instead.
    public int? UnstagedStat(Creature creature, StageStat stat) =>
        stat switch
        {
            StageStat.Attack => creature.Attributes.Attack,
            StageStat.Defense => creature.Attributes.Defense,
            StageStat.Special => creature.Attributes.Special,
            StageStat.Speed => creature.Attributes.Speed,
            _ => null,
        };

    // pokered core.asm:4107-4130 .scaleStats: one ÷4 pass, then only the Defense's low byte is read.
    public (int Attack, int Defense) ScaleDamageStats(int attack, int defense) =>
        attack < 256 && defense < 256
            ? (attack, defense)
            : (Math.Max(1, attack / 4), defense / 4 % 256);

    // pokered effects.asm StatModifierUpEffect .checkIf999 and StatModifierDownEffect CantLowerAnymore.
    public bool StatChangeFailsAtTheStatClamp => true;

    // pokered effects.asm StatModifierUpEffect .recalculateStat and StatModifierDownEffect: one stat, no penalties.
    public bool StatChangeRebuildsOnlyTheChangedStat => true;

    // pokered effects.asm:502-506 and :694-698 run on the actor's turn, so they hit the actor's foe.
    public bool StatChangeReappliesFoePenalties => true;

    // pokered move_effects/haze.asm copies the unmodified stats.
    public bool HazeReappliesPenalties => false;

    // pokered move_effects/heal.asm writes only the status byte.
    public bool RestRecomputesStats => false;

    // pokered item_effects.asm:888-912 copies the party stats; the Full Restore heal path (:1160-1176) doesn't.
    public StatusCureStoredStats StatusCureItemStoredStats(bool alsoHealedHp) =>
        alsoHealedHp ? StatusCureStoredStats.Keep : StatusCureStoredStats.Unstaged;

    // pokered trainer_ai.asm AICureStatus clears the status and the Toxic bit only.
    public StatusCureStoredStats TrainerCureStoredStats => StatusCureStoredStats.Keep;

    public bool TrainerCureAllItemCuresConfusion => false;

    // pokered move_effects/transform.asm:95-99 copies wBattleMonStats.
    public bool TransformCopiesStoredStats => true;

    // pokered data/battle/stat_modifiers.asm StatModifierRatios, stages -6 to +6.
    private static readonly (int Numerator, int Denominator)[] StatModifierRatios =
    [
        (25, 100),
        (28, 100),
        (33, 100),
        (40, 100),
        (50, 100),
        (66, 100),
        (1, 1),
        (15, 10),
        (2, 1),
        (25, 10),
        (3, 1),
        (35, 10),
        (4, 1),
    ];

    // pokered core.asm CalcHitChance; GENERATION_SEAMS.md → Hit chance.
    public int GetHitThreshold(int accuracyPercent, int attackerAccStage, int defenderEvaStage)
    {
        int threshold = accuracyPercent * 255 / 100;
        threshold = ApplyStageRatio(threshold, attackerAccStage);
        threshold = ApplyStageRatio(threshold, -defenderEvaStage);
        return Math.Min(threshold, 255);
    }

    private int ApplyStageRatio(int value, int stage)
    {
        var (numerator, denominator) = StatStageRatio(stage);
        return Math.Max(1, value * numerator / denominator);
    }

    // Gen 1: roll 0-255; roll >= threshold → miss. Roll 255 always misses for 100%-acc moves.
    public int AccuracyRollBound => 256;

    public bool XAccuracyBypassesAccuracyCheck => true;

    public bool RepeatFlagItemRefused => false;

    public bool CappedXItemRefused => false;

    public bool BoosterItemAnnouncesEffect => false;

    // pokered item_effects.asm:914-961 reads the faint; ItemUsePPRestore (:1954-2128) never does.
    public ItemTarget ItemTargetFor(ItemCategory category) =>
        category switch
        {
            ItemCategory.BattleStatBoost => ItemTarget.ActiveCreature,
            ItemCategory.Revive => ItemTarget.FaintedMember,
            ItemCategory.PpRestore => ItemTarget.AnyMember,
            ItemCategory.Ball => ItemTarget.Foe,
            _ => ItemTarget.LivingMember,
        };

    // pokered item_effects.asm:1186-1188, :2120-2128.
    public bool NoEffectMedicineRefused => true;

    // pokered item_effects.asm ItemUsePPRestore .afterRestoringPP copies all four party PP to wBattleMonPP.
    public bool PpItemOverwritesCopiedPp => true;

    // pokered item_effects.asm:868-891: Toxic sits on the poison bit, so an Antidote clears it.
    public bool CureItemClears(Item item, StatusCondition status) =>
        status != StatusCondition.None
        && (
            item.CuresAllStatus
            || item.CuredStatus == status
            || (item.CuredStatus == StatusCondition.Poison && status == StatusCondition.BadPoison)
        );

    public bool CureAllItemCuresConfusion => false;

    // pokered item_effects.asm:1129-1141.
    public int ReviveHp(int maxHp, int percent) => maxHp * percent / 100;

    public HitRollOrder HitRollOrder => HitRollOrder.CritAndDamageThenAccuracy;

    public bool MultiHitRepeatsFirstStrike => true;

    // pokered core.asm:3238-3242, :5638-5642 return on a faint, before the hit count prints.
    public MultiHitFaint MultiHitFaint => MultiHitFaint.StopsWithoutLine;

    // pokered data/text/text_2.asm _MultiHitText and _HitXTimesText.
    public MultiHitLine MultiHitLineFor(BattleSide side) =>
        side == BattleSide.Player ? MultiHitLine.HitTheEnemy : MultiHitLine.Hit;

    // pokered core.asm:3134-3150: SetDamageEffects and HandleCounterMove jump past AdjustDamageForMoveType.
    public bool DamagingMoveChecksTypeImmunity(Attack move) =>
        move.Effect != MoveEffect.Counter
        && move.DamageCategory
            is not (
                DamageCategory.Fixed
                or DamageCategory.LevelBased
                or DamageCategory.SuperFang
                or DamageCategory.Psywave
            );

    public bool DamageRollSkippedBelowTwo => true;

    // pokered core.asm AdjustDamageForMoveType sets wMoveMissed when the multiplier leaves 0.
    public bool TypeReducedZeroDamageMisses => true;

    public bool StatusMoveImmunityBeforeAccuracy => true;

    public bool CrashOnTypeImmunity => true;

    public bool SelfInflictedDamageStrikesFoeSubstitute => true;

    // pokered core.asm:4703-4708 cuts the $FFFF to the HP the target had.
    public int OneHitKoDamage(Creature target) => target.Attributes.HP;

    // pokered core.asm:4624-4641 .superFangEffect.
    public int SuperFangDamage(Creature target) => Math.Max(1, target.Attributes.HP / 2);

    // pokered core.asm:4642-4650 .specialDamage.
    public int LevelBasedDamage(Creature user) => user.Level;

    // pokered move_effects/one_hit_ko.asm sets wDamage to $FFFF.
    public int OhkoDamageToSubstitute => 65535;

    // pokered core.asm AttackSubstitute prints the took-damage line before it strikes.
    public SubstituteBreakAnnouncement SubstituteBreakAnnouncement =>
        SubstituteBreakAnnouncement.TookDamageThenBroke;

    public SubstituteSetupAnnouncement SubstituteSetupAnnouncement =>
        SubstituteSetupAnnouncement.ItCreated;

    public SubstituteFailureAnnouncement SubstituteFailureAnnouncement =>
        SubstituteFailureAnnouncement.NamedReason;

    // pokered core.asm:3227-3229: the lines follow ApplyAttackToEnemyPokemon, Substitute or not.
    public bool SoakedHitPrintsCritAndEffectiveness => true;

    public bool EffectivenessLineRepeatsOnEveryStrike => true;

    public bool PrimaryEffectChecksPrecedeHitTest => true;

    // pokered: only PoisonEffect checks the target's type; ParalyzeEffect_ has no same-type check.
    public bool PureStatusMoveCanAffect(Creature target, StatusCondition status) =>
        status is not (StatusCondition.Poison or StatusCondition.BadPoison)
        || !HasType(target, DamageType.Poison);

    // pokered SleepEffect and ParalyzeEffect_ never call CheckTargetSubstitute.
    public bool SubstituteStopsPureStatusMove(Attack move) =>
        move.StatusEffect is not (StatusCondition.Sleep or StatusCondition.Paralysis);

    // pokered effects.asm:87, :197, :556, :973 call CheckTargetSubstitute; ConfusionSideEffect never does.
    public bool SubstituteStopsSecondary(SecondaryEffectKind kind) =>
        kind != SecondaryEffectKind.Confuse;

    // pokered move_effects/substitute.asm:19-31.
    public int SubstituteCost(int maxHp) => maxHp / 4;

    // pokered move_effects/substitute.asm:32-39 fails only on a borrow.
    public bool SubstituteFailsAtExactCost => false;

    // pokered core.asm:4869-4877 breaks only on a borrow.
    public bool DecoySurvivesAtZero => true;

    // pokered core.asm MoveHitTest: the Mist check covers only the primary stat-down effects.
    public bool MistStopsStatDrop(bool isSecondary) => !isSecondary;

    public MistBlockAnnouncement MistBlockAnnouncement => MistBlockAnnouncement.Failed;

    public bool SubstituteStopsThaw => true;

    // pokered core.asm AttackSubstitute .nullifyEffect zeroes the effect byte the post-damage dispatch reads.
    public bool SubstituteBreakCancels(MoveEffect effect, DamageCategory category) =>
        effect
            is MoveEffect.Recharge
                or MoveEffect.Recoil
                or MoveEffect.PayDay
                or MoveEffect.MultiHit
                or MoveEffect.Rage
                or MoveEffect.Confuse
        || category is DamageCategory.Drain or DamageCategory.SelfDestruct;

    public MoveFailureAnnouncement PrimaryEffectFailureAnnouncement =>
        MoveFailureAnnouncement.Failed;

    // pokered effects.asm:1274, Mimic's PrintButItFailedText_; Transform and Conversion never fail in Gen 1.
    public MoveFailureAnnouncement CopyingMoveFailureAnnouncement => MoveFailureAnnouncement.Failed;

    // pokered core.asm CheckPlayerStatusConditions, top to bottom.
    public IReadOnlyList<PreMoveCheck> PreMoveCheckOrder { get; } =
    [
        PreMoveCheck.Sleep,
        PreMoveCheck.Freeze,
        PreMoveCheck.HeldByTrap,
        PreMoveCheck.Flinch,
        PreMoveCheck.Recharge,
        PreMoveCheck.DisableCountdown,
        PreMoveCheck.Confusion,
        PreMoveCheck.UsingDisabledMove,
        PreMoveCheck.Paralysis,
    ];

    public bool PreMoveCheckCancelsLockIn(PreMoveCheck check) =>
        check is PreMoveCheck.Paralysis or PreMoveCheck.Confusion;

    public bool DisabledMoveBlockEndsCharge => true;

    // pokered core.asm:3437-3446 compares wPlayerDisabledMoveNumber with wPlayerSelectedMove.
    public bool DisabledMoveCheckMatchesMoveId => true;

    // pokered core.asm:3098-3122: the charge turn leaves before DecrementPP.
    public TwoTurnTurn TwoTurnMovePaysPpOn => TwoTurnTurn.ReleaseTurn;

    // pokered engine/battle/decrement_pp.asm: DecrementPP is called only from PlayerCanExecuteMove (core.asm:3119).
    public bool OpponentPaysPp => false;

    // pokered core.asm:3101-3116: the charge turn skips DisplayUsedMoveText, the release prints it.
    public TwoTurnTurn TwoTurnMoveRecordedOn => TwoTurnTurn.ReleaseTurn;

    // pokered core.asm:3096-3116: every two-turn move charges first; nothing skips it.
    public bool SkipsChargeTurn(Attack move) => false;

    // pokered effects.asm ChargeEffect: Fly by its effect, Dig by its move number.
    public SemiInvulnerability ChargeGrantsSemiInvulnerability(Attack move) =>
        move.Name switch
        {
            "fly" => SemiInvulnerability.Flying,
            "dig" => SemiInvulnerability.Underground,
            _ => SemiInvulnerability.None,
        };

    // Only a move that runs MoveHitTest misses; Conversion tests the bit, Mimic: GEN_DIFFERENCES.md → Bide.
    public SemiInvulnerableHit HitOnSemiInvulnerable(Attack move, SemiInvulnerability state) =>
        move.Effect is MoveEffect.Mimic or MoveEffect.Conversion ? SemiInvulnerableHit.Fails
        : !move.NeverMisses && RunsHitTest(move) ? SemiInvulnerableHit.Misses
        : SemiInvulnerableHit.Lands;

    // A 0-power move reaches MoveHitTest only through its own effect: GENERATION_SEAMS.md §2 (Hit test).
    public bool RunsHitTest(Attack move) =>
        move.BaseDamage > 0
        || move.DamageCategory != DamageCategory.Standard
        || move.StatusEffect != StatusCondition.None
        || move.StatEffect is { Target: StageTarget.Foe, Delta: < 0 }
        || move.Effect
            is MoveEffect.Confuse
                or MoveEffect.LeechSeed
                or MoveEffect.Disable
                or MoveEffect.Counter
                or MoveEffect.Mimic;

    // core.asm:3432 clears INVULNERABLE on a self-hit; :3463 and :3650 leave it (the glitch).
    public bool LostTurnEndsSemiInvulnerability(PreMoveCheck check) =>
        check == PreMoveCheck.Confusion;

    public bool InflictionClearsRecharge(RechargeClearingInfliction infliction) => true;

    public bool SleepMoveIgnoresChecksOnRechargingTarget => true;

    public bool SleepOrFreezeTurnForgetsLastMove => true;

    // pokered core.asm:3346-3353: WokeUpText, then ExecutePlayerMoveDone.
    public bool WakingCostsTheTurn => true;

    // pokered SendOutMon core.asm:1741 and EnemySendOutFirstMon :1303 zero both w*UsedMove bytes.
    public bool SendOutClearsBothLastMoves => true;

    // pokered core.asm:310-312 (player menu) and SelectEnemyMove :2938-2947; the lock-ins re-pick the same move.
    public bool SkipsMoveSelection(Creature creature) =>
        creature.Battle.IsRecharging
        || creature.Battle.Status is StatusCondition.Sleep or StatusCondition.Freeze;

    // pokered: cp 25 percent, where percent is * $ff / 100.
    public bool RollsFullParalysis(IRandomSource rng) => rng.Next(256) < 63;

    public bool ReplacementEndsTrap => true;

    // pokered: the party menu's switch path has no trap check (core.asm:2396-2437).
    public bool TrapBlocksSwitch => false;

    // pokered core.asm:316-322: a Pokémon held by the foe's trap gets CANNOT_MOVE, not MoveSelectionMenu.
    public bool TrapSkipsMoveMenu => true;

    // pokered: a switch or item runs inside the menu, before SelectEnemyMove (core.asm:305, :338-339).
    public MenuActionTiming MenuActionTiming => MenuActionTiming.BeforeFoeChoice;

    // pokered: a failed UseItem jumps back to BagWasSelected (core.asm UseBagItem).
    public bool FailedItemUseSpendsTurn => false;

    // pokered core.asm calls TrainerAI right before ExecuteEnemyMove, which an item skips.
    public TrainerItemTiming TrainerItemTiming => TrainerItemTiming.InOwnSlot;

    // pokered core.asm:2261-2268: UseBagItem decrements the binder's trap before SelectEnemyMove reads it.
    public TrapCountdown TrapCountdown => TrapCountdown.BindersTurn;

    // pokered core.asm:293-304: Rage, recharge, Thrash and a charge skip DisplayBattleMenu; Bide and a trap don't.
    public bool SkipsBattleMenu(Creature creature) =>
        creature.Battle.IsRecharging
        || creature.Battle.IsRaging
        || creature.Battle.RampageTurnsRemaining > 0
        || creature.Battle.IsTwoTurnCharging;

    public HitLineWording HitLineWording => HitLineWording.Short;

    // pokered data/text/text_2.asm _AttackMissedText.
    public MissLine MissLine => MissLine.AttackMissed;

    // pokered effects.asm TrappingEffect prints nothing.
    public TrapStartLine TrapStartLine => TrapStartLine.Silent;

    // pokered core.asm MirrorMoveCopyMove, _MirrorMoveFailedText.
    public MoveFailureAnnouncement MirrorMoveFailureAnnouncement =>
        MoveFailureAnnouncement.MirrorMoveFailed;

    // pokered core.asm AttackSubstitute: the byte wraps; damage above 255 breaks without writing it.
    public SubstituteStrike StrikeSubstituteByte(int remnant, int damage)
    {
        if (damage > 255)
            return new SubstituteStrike(remnant, Broke: true);
        int left = remnant - damage;
        return new SubstituteStrike(left & 0xFF, Broke: left < 0);
    }

    // ── Stat selection ─────────────────────────────────────────────────────────

    // pokered core.asm:4061-4214: the player's party stats; the enemy's from GetEnemyMonStat (:4258-4297).
    public int CritStat(Creature creature, StageStat stat, BattleSide side) =>
        side == BattleSide.Player
            ? creature.Battle.OriginalIdentity?.Of(stat) ?? Unstaged(creature, stat)
        : creature.Battle.TransformedFrom is { } copied
            ? creature.StatCalculator.CalculateOtherStat(
                copied.Base(stat),
                copied.Dv(stat),
                statExp: 0,
                creature.Level
            )
        : Unstaged(creature, stat);

    private int Unstaged(Creature creature, StageStat stat) =>
        UnstagedStat(creature, stat)
        ?? throw new ArgumentOutOfRangeException(nameof(stat), stat, null);

    // pokered wram.asm: one Special mod per side (wPlayerMonSpecialMod / wEnemyMonSpecialMod).
    public StageStat OffensiveStage(AttackType moveType) =>
        moveType == AttackType.Physical ? StageStat.Attack : StageStat.Special;

    public StageStat DefensiveStage(AttackType moveType) =>
        moveType == AttackType.Physical ? StageStat.Defense : StageStat.Special;

    // ── Critical hits ──────────────────────────────────────────────────────────

    // pokered CriticalHitTest, in its order: GEN_DIFFERENCES.md → Stats.
    public double GetCritChance(Creature attacker, Attack move)
    {
        int halved = attacker.BaseSpeed / 2;
        // Gen 1 bug: Focus Energy shifts right where it should shift left.
        int focused = attacker.Battle.HasFocusEnergy ? halved / 2 : halved * 2;
        int numerator = move.IsHighCrit ? Math.Min(focused * 4, 255) : focused / 2;
        return numerator / 256.0;
    }

    // Gen 1: crits use raw computed stats, bypassing stages and the Burn Attack penalty.
    public bool CritIgnoresStatStages => true;

    // pokered engine/battle/experience.asm: GEN_DIFFERENCES.md → Experience.
    public ExperienceRules Experience { get; } =
        new(LevelDivisor: 7, Split: ExperienceSplit.Yields, Boosts: [ExperienceBoost.Trainer]);

    // pokered LearnMoveFromLevelUp, evos_moves.asm:341-349.
    public bool SkippedLevelsTeachMoves => false;
}
