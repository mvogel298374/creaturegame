using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>The kind of secondary effect a move can roll for; see <see cref="IBattleRules.GetSecondaryEffectChance"/>.</summary>
public enum SecondaryEffectKind
{
    Status,
    Flinch,
    Confuse,
    StatStage,
}

/// <summary>How a dedicated confusion move announces an already-confused target. See GENERATION_SEAMS.md §2.</summary>
public enum RedundantConfuseAnnouncement
{
    /// <summary>The generic "But it failed!" (pokered <c>ConditionalPrintButItFailed</c>). Gen 1.</summary>
    FailedGeneric,

    /// <summary>A message naming the redundancy ("… is already confused!").</summary>
    AlreadyConfused,
}

/// <summary>When the player's switch or item runs; either way before the foe's move. See GENERATION_SEAMS.md §2 (Menu action timing).</summary>
public enum MenuActionTiming
{
    /// <summary>Inside the battle menu, so the foe chooses against its result. Gen 1.</summary>
    BeforeFoeChoice,

    /// <summary>After the foe has chosen.</summary>
    AfterFoeChoice,
}

/// <summary>When the replacement for a fainted creature takes the field; it never acts that turn. See GENERATION_SEAMS.md §2 (Replacement).</summary>
public enum ReplacementEntry
{
    /// <summary>Once the turn is over, so nothing of it reaches the replacement. Gen 1.</summary>
    AfterTurn,

    /// <summary>At the faint, so the turn-end effects run on the replacement.</summary>
    BeforeTurnEnd,
}

/// <summary>When a trainer decides on and uses an item, in place of their move. See GENERATION_SEAMS.md §2 (Trainer items).</summary>
public enum TrainerItemTiming
{
    /// <summary>As their slot comes up, whatever holds their Pokémon. Gen 1.</summary>
    InOwnSlot,

    /// <summary>Before either side moves, and never while their Pokémon is locked into a move.</summary>
    BeforeAnyMove,
}

/// <summary>When a binding move's trap counts down. See GENERATION_SEAMS.md §2 (Trap countdown).</summary>
public enum TrapCountdown
{
    /// <summary>On the binder's turn, so an item turn counts it before the foe chooses. Gen 1.</summary>
    BindersTurn,

    /// <summary>Once between turns, whatever the binder did.</summary>
    BetweenTurns,
}

/// <summary>Whom an item may be used on. See GENERATION_SEAMS.md §2 (Item targets).</summary>
public enum ItemTarget
{
    /// <summary>The creature in battle, with no party pick.</summary>
    ActiveCreature,

    LivingMember,

    FaintedMember,

    AnyMember,

    /// <summary>The opposing creature, with no party pick.</summary>
    Foe,
}

/// <summary>What one side brings to the turn order: its Speed, the priority of its selected move (null when it has none), and whether a switch or item spent its turn.</summary>
public readonly record struct TurnSlot(int Speed, int? SelectedPriority, bool SpentInMenu);

/// <summary>How a primary stat move announces a stat already at the stage limit. See GENERATION_SEAMS.md §2.</summary>
public enum StatCapAnnouncement
{
    /// <summary>The generic "Nothing happened!" (pokered <c>PrintNothingHappenedText</c>). Gen 1.</summary>
    NothingHappened,
}

/// <summary>What a status-cure item does to the stored stats. See GENERATION_SEAMS.md §2 (Stored stats).</summary>
public enum StatusCureStoredStats
{
    /// <summary>Left as they are, penalty included.</summary>
    Keep,

    /// <summary>Overwritten by the unmodified stats, dropping the penalty and every stage's effect. Gen 1.</summary>
    Unstaged,

    /// <summary>Recomputed from the stages, with no penalty.</summary>
    Recompute,
}

/// <summary>One turn of a two-turn move: when it pays PP, when it is recorded. See GENERATION_SEAMS.md §2 (Two-turn PP, Mirror Move).</summary>
public enum TwoTurnTurn
{
    /// <summary>The charge turn.</summary>
    ChargeTurn,

    /// <summary>The release turn.</summary>
    ReleaseTurn,
}

/// <summary>Which of the target's moves Disable locks (<see cref="IBattleRules.DisableTarget"/>). See GENERATION_SEAMS.md §2 (Disable).</summary>
public enum DisableTarget
{
    /// <summary>A random move with PP left. Gen 1.</summary>
    RandomMoveWithPp,

    /// <summary>The move the target last used; it fails on none, Struggle or a slot at 0 PP.</summary>
    LastMoveUsed,
}

/// <summary>Where Conversion takes the user's new type (<see cref="IBattleRules.ConversionSource"/>). See GENERATION_SEAMS.md §2 (Conversion).</summary>
public enum ConversionSource
{
    /// <summary>Both of the target's types. Gen 1.</summary>
    TargetsTypes,

    /// <summary>A random type of the user's own moves that it doesn't have, as its only type.</summary>
    OwnMoveType,
}

/// <summary>The line Conversion prints (<see cref="ConvertedType"/>). See GENERATION_SEAMS.md §2 (Conversion).</summary>
public enum ConversionLine
{
    /// <summary>"Converted type to &lt;TARGET&gt;'s!". Gen 1.</summary>
    ConvertedToTargetsType,

    /// <summary>"&lt;USER&gt; transformed into the &lt;TYPE&gt;-type!".</summary>
    TransformedIntoType,
}

/// <summary>What Transform copies from its target. See GENERATION_SEAMS.md §2 (Transform).</summary>
[Flags]
public enum TransformCopiedTraits
{
    None = 0,
    Species = 1 << 0,
    Types = 1 << 1,
    Stats = 1 << 2,
    Stages = 1 << 3,
    Moves = 1 << 4,
    All = Species | Types | Stats | Stages | Moves,
}

/// <summary>Which of the user's slots Mimic writes its copy into (<see cref="IBattleRules.MimicWritesInto"/>). See GENERATION_SEAMS.md §2 (Mimic).</summary>
public enum MimicSlot
{
    /// <summary>The slot that ran this move, a Metronome or Mirror Move slot for a called Mimic. Gen 1.</summary>
    CallingSlot,

    /// <summary>The user's own Mimic slot; it fails when the user has none.</summary>
    OwnMimicSlot,
}

/// <summary>Which line a move that fails on a precondition prints. See GENERATION_SEAMS.md §2.</summary>
public enum MoveFailureAnnouncement
{
    /// <summary>The miss line (<see cref="MoveMissed"/>), worded by <see cref="IBattleRules.MissLine"/>.</summary>
    Missed,

    /// <summary><see cref="MoveHadNoEffect"/>; its lines are in GENERATION_SEAMS.md §2 (Failure announcements).</summary>
    DoesntAffect,

    /// <summary>"&lt;TARGET&gt; is unaffected!" (<see cref="MoveUnaffected"/>).</summary>
    Unaffected,

    /// <summary>"It didn't affect &lt;TARGET&gt;!" (<see cref="MoveDidntAffect"/>).</summary>
    DidntAffect,

    /// <summary>"But it failed!" (<see cref="MoveFailed"/>).</summary>
    Failed,

    /// <summary>"&lt;TARGET&gt; evaded attack!" (<see cref="MoveEvaded"/>).</summary>
    Evaded,

    /// <summary>"The MIRROR MOVE failed!" (<see cref="MirrorMoveFailed"/>).</summary>
    MirrorMoveFailed,
}

/// <summary>The wording of the miss line (<see cref="MoveMissed"/>). See GENERATION_SEAMS.md §2.</summary>
public enum MissLine
{
    /// <summary>"&lt;USER&gt;'s attack missed!". Gen 1.</summary>
    AttackMissed,

    /// <summary>"&lt;USER&gt;'s &lt;MOVE&gt; missed!".</summary>
    MoveNamed,
}

/// <summary>The line a trap prints when it starts (<see cref="BindingStarted"/>). See GENERATION_SEAMS.md §2.</summary>
public enum TrapStartLine
{
    /// <summary>No line. Gen 1.</summary>
    Silent,

    /// <summary>"&lt;TARGET&gt; was squeezed by &lt;MOVE&gt;!".</summary>
    Squeezed,
}

/// <summary>The line before a Rage build's Attack rise (<see cref="RageBuilding"/>). See GENERATION_SEAMS.md §2.</summary>
public enum RageBuildLine
{
    /// <summary>No line.</summary>
    Silent,

    /// <summary>"&lt;USER&gt;'s RAGE is building!". Gen 1.</summary>
    Building,
}

/// <summary>The states Haze clears on both sides. See GENERATION_SEAMS.md §2 (Haze).</summary>
[Flags]
public enum HazeClears
{
    None = 0,
    StatStages = 1 << 0,
    Confusion = 1 << 1,
    Disable = 1 << 2,
    XAccuracy = 1 << 3,
    Mist = 1 << 4,
    FocusEnergy = 1 << 5,
    LeechSeed = 1 << 6,
    Reflect = 1 << 7,
    LightScreen = 1 << 8,
    ToxicEscalation = 1 << 9,
    All =
        StatStages
        | Confusion
        | Disable
        | XAccuracy
        | Mist
        | FocusEnergy
        | LeechSeed
        | Reflect
        | LightScreen
        | ToxicEscalation,
}

/// <summary>What Haze does to its target's major status. See GENERATION_SEAMS.md §2 (Haze).</summary>
public enum HazeStatusCure
{
    None,
    Cure,

    /// <summary>Cures it, and a cured sleeper or frozen target loses this turn's move. Gen 1.</summary>
    CureAndForfeitSleepOrFreezeTurn,
}

/// <summary>When a thawing Fire hit thaws its frozen target. See GENERATION_SEAMS.md §2 (Freeze).</summary>
public enum FireThawTiming
{
    /// <summary>After the damage, and only if the target survives. Gen 1.</summary>
    AfterDamageOnSurvivor,
    BeforeDamage,
}

/// <summary>The line Haze prints (<see cref="HazeClearedStages"/>). See GENERATION_SEAMS.md §2 (Haze).</summary>
public enum HazeLine
{
    /// <summary>"All STATUS changes are eliminated!". Gen 1.</summary>
    StatusChangesEliminated,

    /// <summary>"All stat changes were eliminated!".</summary>
    StatChangesEliminated,
}

/// <summary>How Struggle meets STAB and the type chart. See GENERATION_SEAMS.md §2 (Struggle).</summary>
public enum StruggleTyping
{
    /// <summary>A plain Normal move: STAB, the type chart and a Ghost's immunity. Gen 1.</summary>
    NormalMove,

    /// <summary>No STAB and a neutral matchup, so it hits every type.</summary>
    Typeless,
}

/// <summary>The line a FIGHT with no selectable move prints (<see cref="NoMovesLeft"/>).</summary>
public enum NoMovesLeftLine
{
    /// <summary>"&lt;MON&gt; has no moves left!". Gen 1.</summary>
    HasNoMovesLeft,
}

/// <summary>The line Splash prints (<see cref="SplashResolved"/>). See GENERATION_SEAMS.md §2 (Splash).</summary>
public enum SplashLine
{
    /// <summary>"No effect!". Gen 1.</summary>
    NoEffect,

    /// <summary>"But nothing happened.".</summary>
    ButNothingHappened,
}

/// <summary>The line Rest prints for a user with no status (<see cref="Rested"/>). See GENERATION_SEAMS.md §2 (Rest).</summary>
public enum RestLine
{
    /// <summary>"&lt;USER&gt; started sleeping!". Gen 1.</summary>
    StartedSleeping,

    /// <summary>"&lt;USER&gt; went to sleep!".</summary>
    WentToSleep,
}

/// <summary>Why a Leech Seed failed to plant; each cause picks its own line. See GENERATION_SEAMS.md §2.</summary>
public enum LeechSeedFailure
{
    Missed,
    GrassTarget,
    AlreadySeeded,
}

/// <summary>How a rampage move (Thrash, Petal Dance) announces a locked repeat turn. See GENERATION_SEAMS.md §2.</summary>
public enum RampageRepeatAnnouncement
{
    /// <summary>"&lt;USER&gt; used &lt;MOVE&gt;!" (<see cref="MoveUsed"/>), as on the first turn.</summary>
    UsedMove,

    /// <summary>"&lt;USER&gt; is thrashing about!" (<see cref="RampageContinues"/>) instead of the "used" line. Gen 1.</summary>
    ThrashingAbout,
}

/// <summary>The lines a hit that breaks a Substitute prints. See GENERATION_SEAMS.md §2.</summary>
public enum SubstituteBreakAnnouncement
{
    /// <summary><see cref="SubstituteAbsorbedHit"/>, then "&lt;TARGET&gt;'s SUBSTITUTE broke!" (<see cref="SubstituteBroke"/>). Gen 1.</summary>
    TookDamageThenBroke,

    /// <summary><see cref="SubstituteAbsorbedHit"/>, then "&lt;TARGET&gt;'s SUBSTITUTE faded!" (<see cref="SubstituteFaded"/>).</summary>
    TookDamageThenFaded,
}

/// <summary>The line a successful Substitute prints. See GENERATION_SEAMS.md §2.</summary>
public enum SubstituteSetupAnnouncement
{
    /// <summary>"It created a SUBSTITUTE!" (<see cref="SubstituteCreated"/>). Gen 1.</summary>
    ItCreated,

    /// <summary>"&lt;USER&gt; made a SUBSTITUTE!" (<see cref="SubstituteMade"/>).</summary>
    UserMade,
}

/// <summary>The line a Substitute that can't be raised prints. See GENERATION_SEAMS.md §2.</summary>
public enum SubstituteFailureAnnouncement
{
    /// <summary>"&lt;USER&gt; has a SUBSTITUTE!" or "Too weak to make a SUBSTITUTE!". Gen 1.</summary>
    NamedReason,

    /// <summary>"But it failed!" (<see cref="MoveFailed"/>).</summary>
    Failed,
}

/// <summary>One step of the routine a creature runs before it moves. See GENERATION_SEAMS.md §2.</summary>
public enum PreMoveCheck
{
    Sleep,
    Freeze,
    HeldByTrap,
    Flinch,
    Recharge,
    DisableCountdown,
    Confusion,
    UsingDisabledMove,
    Paralysis,
}

/// <summary>What can clear a pending recharge when it lands. See GENERATION_SEAMS.md §2.</summary>
public enum RechargeClearingInfliction
{
    Sleep,
    Freeze,
    Flinch,
    Trap,
}

/// <summary>What can build a raging target's Rage. See GENERATION_SEAMS.md §2 (Rage).</summary>
public enum RageTrigger
{
    Strike,
    LaterStrike,
    SoakedStrike,
    MissedSelfDestruct,
    ZeroPowerMove,
}

/// <summary>A lasting guard a move or item raises on its user. See GENERATION_SEAMS.md §2 (Guards).</summary>
public enum GuardEffect
{
    Reflect,
    LightScreen,
    Mist,
    FocusEnergy,
}

/// <summary>How long a guard lasts: until its user leaves (null), or a count of turns held by the side. See GENERATION_SEAMS.md §2 (Guards).</summary>
public readonly record struct GuardDuration(int? Turns)
{
    /// <summary>Until the user switches out or the battle ends. Gen 1.</summary>
    public static GuardDuration UntilUserLeaves => new(null);

    public static GuardDuration TurnsOnSide(int turns) => new(turns);

    public bool HeldBySide => Turns is not null;
}

/// <summary>The screen that guards a damage category. See GENERATION_SEAMS.md §2 (Guards).</summary>
public enum ScreenKind
{
    Reflect,
    LightScreen,
}

/// <summary>The line printed when Mist stops a stat drop. See GENERATION_SEAMS.md §2.</summary>
public enum MistBlockAnnouncement
{
    /// <summary>"But it failed!" (<see cref="MoveFailed"/>). Gen 1.</summary>
    Failed,

    /// <summary>"&lt;TARGET&gt; is protected by the mist!" (<see cref="StatDropBlocked"/>).</summary>
    ProtectedByMist,
}

/// <summary>What a multi-hit move does when a strike faints the target. See GENERATION_SEAMS.md §2 (Multi-hit).</summary>
public enum MultiHitFaint
{
    /// <summary>The move ends there and prints no hit count. Gen 1.</summary>
    StopsWithoutLine,

    /// <summary>The move ends there and prints how many strikes landed.</summary>
    StopsWithLine,
}

/// <summary>The line a multi-hit move ends on (<see cref="MultiHitCompleted"/>). See GENERATION_SEAMS.md §2 (Multi-hit).</summary>
public enum MultiHitLine
{
    /// <summary>"Hit the enemy N times!". Gen 1, the player's moves.</summary>
    HitTheEnemy,

    /// <summary>"Hit N times!". Gen 1, the foe's moves.</summary>
    Hit,
}

/// <summary>The wording of the crit, one-hit KO and effectiveness lines. See GENERATION_SEAMS.md §2.</summary>
public enum HitLineWording
{
    /// <summary>"Critical hit!", "One-hit KO!", "It's super effective!", "It's not very effective...". Gen 1.</summary>
    Short,

    /// <summary>"A critical hit!", "It's a one-hit KO!", "It's super-effective!", "It's not very effective…".</summary>
    Long,
}

/// <summary>Where a move's crit and damage rolls fall relative to its accuracy roll. See GENERATION_SEAMS.md §2.</summary>
public enum HitRollOrder
{
    /// <summary>Crit and damage first, then accuracy; a 0× matchup outranks a miss. Gen 1.</summary>
    CritAndDamageThenAccuracy,

    /// <summary>Accuracy first; a miss ends the move before any crit or damage roll.</summary>
    AccuracyThenCritAndDamage,
}

/// <summary>What a move does to a Fly or Dig user that is out of reach. See GENERATION_SEAMS.md §2.</summary>
public enum SemiInvulnerableHit
{
    /// <summary>The move carries on as against any target.</summary>
    Lands,

    /// <summary>The move misses with no accuracy roll and prints its usual miss line.</summary>
    Misses,

    /// <summary>"But it failed!" (<see cref="MoveFailed"/>).</summary>
    Fails,
}

/// <summary>How long Rage holds its user (<see cref="IBattleRules.RageLock"/>). See GENERATION_SEAMS.md §2 (Rage).</summary>
public enum RageLock
{
    /// <summary>Rage is forced every turn until the user leaves. Gen 1.</summary>
    UntilUserLeaves,

    /// <summary>Nothing is forced; choosing any action but Rage ends it.</summary>
    WhileChosen,
}

/// <summary>What a rampage turn that misses does to the lock (<see cref="IBattleRules.RampageMissedTurn"/>).</summary>
public enum RampageMissedTurn
{
    /// <summary>The missed turn counts toward the lock like any other. Gen 1.</summary>
    Counts,

    /// <summary>The miss ends the rampage, with its usual end-of-lock confusion.</summary>
    EndsRampage,
}

/// <summary>The checks Bide's release meets (<see cref="IBattleRules.BideReleaseChecks"/>). See GENERATION_SEAMS.md §2.</summary>
[Flags]
public enum BideReleaseChecks
{
    None = 0,
    NothingStoredFails = 1 << 0,
    TypeImmunity = 1 << 1,
    HitTest = 1 << 2,
}

/// <summary>A Bide turn after the first, for <see cref="IBattleRules.BideAnnouncement"/>.</summary>
public enum BideTurn
{
    Store,
    Release,
}

/// <summary>Which line a Bide turn after the first prints. See GENERATION_SEAMS.md §2.</summary>
public enum BideLine
{
    /// <summary>No line.</summary>
    Silent,

    /// <summary>"&lt;USER&gt; is storing energy!" (<see cref="BideStoring"/>).</summary>
    StoringEnergy,

    /// <summary>"&lt;USER&gt; unleashed energy!" (<see cref="BideUnleashed"/>).</summary>
    UnleashedEnergy,
}

/// <summary>How a Bide user stores damage (<see cref="IBattleRules.BideAccumulation"/>).</summary>
public enum BideAccumulation
{
    LastDamageOnOwnTurn,
    EachHitTaken,
}

/// <summary>How a side's Mimic picks the move it copies (<see cref="IBattleRules.MimicPickFor"/>).</summary>
public enum MimicPick
{
    /// <summary>The side's input picks one of the target's moves.</summary>
    UserChooses,

    /// <summary>A random filled slot of the target's moves.</summary>
    RandomSlot,

    /// <summary>The move the target last used; it fails on none or Struggle.</summary>
    TargetsLastMove,
}

public interface IBattleRules
{
    /// <summary>Whether the given move thaws a frozen target when it hits.</summary>
    bool CanThawFrozenTarget(Attack move);

    /// <summary>When a thawing Fire hit thaws its frozen target. See GENERATION_SEAMS.md §2 (Freeze).</summary>
    FireThawTiming FireThawTiming { get; }

    /// <summary>Whether a thaw takes the place of the hit's status side effect. See GENERATION_SEAMS.md §2 (Freeze).</summary>
    bool ThawEndsTheHitsSideEffect { get; }

    /// <summary>Whether a target that already has a major status refuses a new one. See GENERATION_SEAMS.md §2 (One major status).</summary>
    bool StatusedTargetBlocksNewStatus { get; }

    /// <summary>Per-turn chance (0–100) for a frozen Pokémon to thaw on its own at the start of its turn.</summary>
    int FreezeRandomThawPercent { get; }

    /// <summary>The damage before STAB, types and the roll, from the scaled stats. See GENERATION_SEAMS.md §2 (Damage formula).</summary>
    int BaseDamage(int level, int power, int attack, int defense, bool isCrit);

    /// <summary>The base damage after STAB and each defender type's multiplier (1 for none). See GENERATION_SEAMS.md §2 (Damage formula).</summary>
    int TypedDamage(int damage, bool sameType, double firstMatchup, double secondMatchup);

    /// <summary>Percent chance (0–100) that a confused creature hits itself instead of acting.</summary>
    int ConfusionSelfHitPercent { get; }

    /// <summary>The power of a confusion self-hit, a typeless physical hit. See GENERATION_SEAMS.md §2.</summary>
    int ConfusionSelfHitPower { get; }

    /// <summary>Whether a confusion self-hit rolls damage variance. See GENERATION_SEAMS.md §2.</summary>
    bool ConfusionSelfHitRollsVariance { get; }

    /// <summary>Whether the foe's Reflect, not the user's, doubles a confusion self-hit's Defense. See GENERATION_SEAMS.md §2.</summary>
    bool ConfusionSelfHitUsesFoeReflect { get; }

    /// <summary>How many times a multi-hit move strikes when it connects; drawn once per use.</summary>
    int RollMultiHitCount();

    /// <summary>What a multi-hit move does when a strike faints the target. See GENERATION_SEAMS.md §2 (Multi-hit).</summary>
    MultiHitFaint MultiHitFaint { get; }

    /// <summary>The line a multi-hit move by <paramref name="side"/> ends on. See GENERATION_SEAMS.md §2 (Multi-hit).</summary>
    MultiHitLine MultiHitLineFor(BattleSide side);

    /// <summary>Pay Day's money per user level, picked up after the battle.</summary>
    int PayDayCoinMultiplier { get; }

    /// <summary>How much of Pay Day's money the player picks up after the battle. See GENERATION_SEAMS.md §2 (Pay Day).</summary>
    int CoinsPickedUp(ScatteredCoins coins, BattleEnding ending, bool ownMemberFainted);

    /// <summary>The percent chance (0–100) a move's secondary effect applies on hit. See GENERATION_SEAMS.md §5.0.</summary>
    int GetSecondaryEffectChance(Attack move, SecondaryEffectKind effect);

    /// <summary>Whether a secondary effect with <paramref name="chancePercent"/> procs, drawn from the caller's <paramref name="rng"/>.</summary>
    bool SecondaryHits(int chancePercent, IRandomSource rng);

    /// <summary>The random damage roll for one hit; the damage becomes damage × roll ÷ <see cref="DamageVarianceDivisor"/>.</summary>
    int RollDamageVariance();

    /// <summary>The inclusive bounds <see cref="RollDamageVariance"/> draws between, shared with the Dev Mode range.</summary>
    (int Min, int Max) DamageVarianceRange { get; }

    /// <summary>The divisor of the damage roll; a roll equal to it leaves the damage unchanged.</summary>
    int DamageVarianceDivisor { get; }

    /// <summary>The number of turns the target sleeps, drawn each time Sleep is applied.</summary>
    int RollSleepTurns();

    /// <summary>
    /// Returns the confusion counter set when a creature becomes confused. Note this is the raw
    /// counter, one higher than the number of self-hit turns because <see cref="StatusResolver"/>
    /// decrements before its cleared-check. Gen 1: 2–5 (≈1–4 turns of confusion).
    /// </summary>
    int RollConfusionTurns();

    /// <summary>
    /// How a dedicated confusion move announces hitting an already-confused target — see
    /// <see cref="RedundantConfuseAnnouncement"/>. Gen 1: <see cref="RedundantConfuseAnnouncement.FailedGeneric"/>
    /// ("But it failed!"). The counter is never re-rolled regardless (gen-agnostic); this only picks the message.
    /// </summary>
    RedundantConfuseAnnouncement RedundantConfusionAnnouncement { get; }

    /// <summary>Whether the turn confusion ends still prints "is confused!" first. See GENERATION_SEAMS.md §2.</summary>
    bool ConfusionEndTurnPrintsConfusedLine { get; }

    /// <summary>Whether the turn confusion ends on still acts. See GENERATION_SEAMS.md §2.</summary>
    bool ConfusionEndingTurnActs { get; }

    /// <summary>Whether a new confusion re-rolls a running one's count. See GENERATION_SEAMS.md §2.</summary>
    bool RunningConfusionRerolls { get; }

    /// <summary>How a primary stat move announces a stat already at <see cref="MaxStatStage"/>.</summary>
    StatCapAnnouncement StatStageCapAnnouncement { get; }

    /// <summary>The recoil damage dealt to a Struggle user.</summary>
    int CalculateStruggleRecoil(Creature source, int damageDealt);

    /// <summary>Whether Struggle takes STAB and the type chart. See GENERATION_SEAMS.md §2 (Struggle).</summary>
    StruggleTyping StruggleTyping { get; }

    /// <summary>Whether <paramref name="user"/> may choose <paramref name="move"/> this turn; with none, FIGHT Struggles.</summary>
    bool MoveSelectable(PokemonAttack move, Creature user);

    /// <summary>The line a FIGHT with no selectable move prints before Struggle. See GENERATION_SEAMS.md §2 (Struggle).</summary>
    NoMovesLeftLine NoMovesLeftLine { get; }

    /// <summary>The line Splash prints. See GENERATION_SEAMS.md §2 (Splash).</summary>
    SplashLine SplashLine { get; }

    /// <summary>The damage of a burn tick.</summary>
    int BurnDamage(int maxHp);

    /// <summary>The damage of a regular poison tick.</summary>
    int PoisonDamage(int maxHp);

    /// <summary>The Leech Seed drain on a creature of <paramref name="maxHp"/>; its own rule, not Poison's.</summary>
    int LeechSeedDrain(int maxHp);

    /// <summary>The HP a Leech Seed drain offers the seeder, when it took <paramref name="hpLost"/>. See GENERATION_SEAMS.md §2 (Leech Seed drain).</summary>
    int LeechSeedHeal(int drain, int hpLost);

    /// <summary>The divisor a status applies to a stored stat; 1 when it leaves that stat alone. See GENERATION_SEAMS.md §2 (Stored stats).</summary>
    int StatusPenaltyDivisor(StageStat stat, StatusCondition status);

    /// <summary>The damage of a Bad Poison (Toxic) tick at <paramref name="toxicCounter"/>, which starts at 1. See GENERATION_SEAMS.md §2 (Residual).</summary>
    int BadPoisonDamage(int maxHp, int toxicCounter);

    /// <summary>Whether the Leech Seed drain on a badly poisoned creature is a Toxic tick, reading and advancing its counter. See GENERATION_SEAMS.md §2 (Residual).</summary>
    bool LeechSeedDrainUsesToxicCounter { get; }

    /// <summary>Whether a burn or regular poison tick is a Toxic tick while a Toxic that outlived its status runs. See GENERATION_SEAMS.md §2 (Toxic after a cure).</summary>
    bool BadPoisonScalesBurnAndPoison { get; }

    /// <summary>Whether Rest replaces only the status, leaving a running Toxic escalating. See GENERATION_SEAMS.md §2 (Toxic after a cure).</summary>
    bool RestKeepsBadPoison { get; }

    /// <summary>Whether a status-cure item also ends a running Toxic; <paramref name="alsoHealedHp"/> for a Full Restore below full HP.</summary>
    bool StatusCureItemClearsBadPoison(bool alsoHealedHp);

    // ── Stat stages ────────────────────────────────────────────────────────────

    /// <summary>How far a stat stage goes either way from 0.</summary>
    int MaxStatStage { get; }

    /// <summary>The ratio a stat is multiplied by at a stage. See GENERATION_SEAMS.md §2 (Staged stats).</summary>
    (int Numerator, int Denominator) StatStageRatio(int stage);

    /// <summary>The cap on a staged stat.</summary>
    int MaxStatValue { get; }

    /// <summary>The floor of a staged or penalised stat.</summary>
    int MinStatValue { get; }

    /// <summary>The unmodified stat a stage scales, or null for a stage that scales none (accuracy, evasion).</summary>
    int? UnstagedStat(Creature creature, StageStat stat);

    /// <summary>Both damage stats scaled down to fit the formula, the screen already in. See GENERATION_SEAMS.md §2 (Staged stats).</summary>
    (int Attack, int Defense) ScaleDamageStats(int attack, int defense);

    /// <summary>Whether a stat-change move fails on a staged stat already at <see cref="MaxStatValue"/> (up) or 1 (down).</summary>
    bool StatChangeFailsAtTheStatClamp { get; }

    /// <summary>Whether a stat change rebuilds only the changed stat, without its penalty, rather than recomputing all of them. See GENERATION_SEAMS.md §2 (Stored stats).</summary>
    bool StatChangeRebuildsOnlyTheChangedStat { get; }

    /// <summary>Whether a stat change re-applies the burn and paralysis penalties of the acting creature's foe.</summary>
    bool StatChangeReappliesFoePenalties { get; }

    /// <summary>Whether Haze recomputes the stored stats with the penalties, rather than restoring the unmodified ones.</summary>
    bool HazeReappliesPenalties { get; }

    /// <summary>Whether Rest recomputes the stored stats after curing the status, rather than leaving them.</summary>
    bool RestRecomputesStats { get; }

    /// <summary>What a status-cure item does to the stored stats; <paramref name="alsoHealedHp"/> for a Full Restore below full HP.</summary>
    StatusCureStoredStats StatusCureItemStoredStats(bool alsoHealedHp);

    /// <summary>What a trainer's status-cure item does to the stored stats. See GENERATION_SEAMS.md §2 (Trainer items).</summary>
    StatusCureStoredStats TrainerCureStoredStats { get; }

    /// <summary>Whether a trainer's cure-all item also cures confusion. See GENERATION_SEAMS.md §2 (Trainer items).</summary>
    bool TrainerCureAllItemCuresConfusion { get; }

    /// <summary>Whether Transform copies the target's stored stats, rather than recomputing the user's from the copy.</summary>
    bool TransformCopiesStoredStats { get; }

    /// <summary>The hit threshold for a move's accuracy % and the stages; a roll at or above it misses.</summary>
    int GetHitThreshold(int accuracyPercent, int attackerAccStage, int defenderEvaStage);

    /// <summary>Exclusive upper bound for the accuracy roll (Gen 1: 256, so a roll of 255 always misses).</summary>
    int AccuracyRollBound { get; }

    /// <summary>Whether X Accuracy skips the accuracy roll instead of raising a stage. See GENERATION_SEAMS.md §2.</summary>
    bool XAccuracyBypassesAccuracyCheck { get; }

    /// <summary>Whether a repeat Dire Hit / Guard Spec / flag-style X Accuracy is refused instead of spent. See GENERATION_SEAMS.md §2.</summary>
    bool RepeatFlagItemRefused { get; }

    /// <summary>Whether an X-item is refused instead of spent when its stat is already at <see cref="MaxStatStage"/>. See GENERATION_SEAMS.md §2.</summary>
    bool CappedXItemRefused { get; }

    /// <summary>Whether Dire Hit / Guard Spec narrate their effect beyond the "used &lt;ITEM&gt;!" line. See GENERATION_SEAMS.md §2.</summary>
    bool BoosterItemAnnouncesEffect { get; }

    /// <summary>Whom an item of <paramref name="category"/> may be used on. See GENERATION_SEAMS.md §2 (Item targets).</summary>
    ItemTarget ItemTargetFor(ItemCategory category);

    /// <summary>Whether a healing, cure or PP item that would do nothing is refused instead of spent.</summary>
    bool NoEffectMedicineRefused { get; }

    /// <summary>Whether a PP item's refill overwrites the PP of copied moves. See GENERATION_SEAMS.md §2 (PP items on copied moves).</summary>
    bool PpItemOverwritesCopiedPp { get; }

    /// <summary>Whether <paramref name="item"/> clears <paramref name="status"/>; false for None.</summary>
    bool CureItemClears(Item item, StatusCondition status);

    /// <summary>Whether an item that cures every status also cures the active creature's confusion.</summary>
    bool CureAllItemCuresConfusion { get; }

    /// <summary>The HP a revived creature comes back with.</summary>
    int ReviveHp(int maxHp, int percent);

    /// <summary>The order a move draws its crit, damage and accuracy rolls. See GENERATION_SEAMS.md §2.</summary>
    HitRollOrder HitRollOrder { get; }

    /// <summary>Whether every strike of a multi-hit move repeats the first strike's crit and damage. See GENERATION_SEAMS.md §2.</summary>
    bool MultiHitRepeatsFirstStrike { get; }

    /// <summary>Whether a 0× type matchup stops this damaging move. See GENERATION_SEAMS.md §2 (Damage vs immunity).</summary>
    bool DamagingMoveChecksTypeImmunity(Attack move);

    /// <summary>Whether damage below 2 skips the damage roll (no draw). See GENERATION_SEAMS.md §2.</summary>
    bool DamageRollSkippedBelowTwo { get; }

    /// <summary>Whether a hit the type multiplier rounds to 0 damage counts as a miss. See GENERATION_SEAMS.md §2.</summary>
    bool TypeReducedZeroDamageMisses { get; }

    /// <summary>Whether a non-damaging move's type immunity ends it before the accuracy roll. See GENERATION_SEAMS.md §2.</summary>
    bool StatusMoveImmunityBeforeAccuracy { get; }

    /// <summary>Whether Jump Kick / Hi Jump Kick crash on a 0× target as well as on a miss. See GENERATION_SEAMS.md §2.</summary>
    bool CrashOnTypeImmunity { get; }

    /// <summary>Whether a self-hit or crash by a Substitute holder lands on the foe's Substitute. See GENERATION_SEAMS.md §2.</summary>
    bool SelfInflictedDamageStrikesFoeSubstitute { get; }

    /// <summary>The damage a one-hit KO deals a target with no Substitute. See GENERATION_SEAMS.md §2 (Direct damage).</summary>
    int OneHitKoDamage(Creature target);

    /// <summary>The damage Super Fang deals. See GENERATION_SEAMS.md §2 (Direct damage).</summary>
    int SuperFangDamage(Creature target);

    /// <summary>The damage Seismic Toss and Night Shade deal. See GENERATION_SEAMS.md §2 (Direct damage).</summary>
    int LevelBasedDamage(Creature user);

    /// <summary>The damage an OHKO deals a standing Substitute. See GENERATION_SEAMS.md §2.</summary>
    int OhkoDamageToSubstitute { get; }

    /// <summary>The lines a hit that breaks a Substitute prints. See GENERATION_SEAMS.md §2.</summary>
    SubstituteBreakAnnouncement SubstituteBreakAnnouncement { get; }

    /// <summary>The line a successful Substitute prints. See GENERATION_SEAMS.md §2.</summary>
    SubstituteSetupAnnouncement SubstituteSetupAnnouncement { get; }

    /// <summary>The line a Substitute that can't be raised prints. See GENERATION_SEAMS.md §2.</summary>
    SubstituteFailureAnnouncement SubstituteFailureAnnouncement { get; }

    /// <summary>Whether a hit soaked by a Substitute still prints its crit, one-hit KO and effectiveness lines. See GENERATION_SEAMS.md §2.</summary>
    bool SoakedHitPrintsCritAndEffectiveness { get; }

    /// <summary>Whether a multi-hit move prints its effectiveness line on every strike or only the first. See GENERATION_SEAMS.md §2.</summary>
    bool EffectivenessLineRepeatsOnEveryStrike { get; }

    /// <summary>Whether a damageless move's Substitute, status and Mist checks run before its accuracy roll. See GENERATION_SEAMS.md §2.</summary>
    bool PrimaryEffectChecksPrecedeHitTest { get; }

    /// <summary>Whether a pure status move can affect this target, by type. See GENERATION_SEAMS.md §2.</summary>
    bool PureStatusMoveCanAffect(Creature target, StatusCondition status);

    /// <summary>Whether a Substitute stops this pure status move. See GENERATION_SEAMS.md §2.</summary>
    bool SubstituteStopsPureStatusMove(Attack move);

    /// <summary>Whether a Substitute up when a damaging move connects stops this kind of secondary effect. See GENERATION_SEAMS.md §2.</summary>
    bool SubstituteStopsSecondary(SecondaryEffectKind kind);

    /// <summary>The HP a Substitute costs its user. See GENERATION_SEAMS.md §2 (Substitute).</summary>
    int SubstituteCost(int maxHp);

    /// <summary>Whether a user with exactly the cost left fails to raise a Substitute. See GENERATION_SEAMS.md §2 (Substitute).</summary>
    bool SubstituteFailsAtExactCost { get; }

    /// <summary>Whether a decoy struck down to exactly 0 HP still stands. See GENERATION_SEAMS.md §2 (Substitute).</summary>
    bool DecoySurvivesAtZero { get; }

    /// <summary>Whether Mist stops a primary or secondary stat drop. See GENERATION_SEAMS.md §2.</summary>
    bool MistStopsStatDrop(bool isSecondary);

    /// <summary>The line printed when Mist stops a stat drop. See GENERATION_SEAMS.md §2.</summary>
    MistBlockAnnouncement MistBlockAnnouncement { get; }

    /// <summary>Whether a Substitute stops a hit from thawing the frozen target behind it. See GENERATION_SEAMS.md §2.</summary>
    bool SubstituteStopsThaw { get; }

    /// <summary>Whether a hit that breaks a Substitute cancels this post-damage effect of the attacker's move. See GENERATION_SEAMS.md §2.</summary>
    bool SubstituteBreakCancels(MoveEffect effect, DamageCategory category);

    /// <summary>The line a Substitute-stopped or missed stat-down or confusion move, a failed Disable or a missed Mimic prints. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement PrimaryEffectFailureAnnouncement { get; }

    /// <summary>The line a Mimic, Transform or Conversion that fails in its effect prints. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement CopyingMoveFailureAnnouncement { get; }

    /// <summary>The checks a creature runs before it moves, in order. See GENERATION_SEAMS.md §2.</summary>
    IReadOnlyList<PreMoveCheck> PreMoveCheckOrder { get; }

    /// <summary>Whether losing the turn to this check ends the user's Bide, rampage, charge and trap. See GENERATION_SEAMS.md §2.</summary>
    bool PreMoveCheckCancelsLockIn(PreMoveCheck check);

    /// <summary>Whether being stopped from using a disabled move ends the user's charge. See GENERATION_SEAMS.md §2.</summary>
    bool DisabledMoveBlockEndsCharge { get; }

    /// <summary>Whether "is disabled!" stops a move by its number, from any slot, rather than only the locked slot. See GENERATION_SEAMS.md §2.</summary>
    bool DisabledMoveCheckMatchesMoveId { get; }

    /// <summary>Where this charge move's charge turn puts the user out of reach (Gen 1: Fly and Dig). See GENERATION_SEAMS.md §2.</summary>
    SemiInvulnerability ChargeGrantsSemiInvulnerability(Attack move);

    /// <summary>Whether this two-turn move skips its charge and strikes on the first turn. See GENERATION_SEAMS.md §2.</summary>
    bool SkipsChargeTurn(Attack move);

    /// <summary>Which turn of a two-turn move pays its PP, from the calling slot for a called move. See GENERATION_SEAMS.md §2 (Two-turn PP).</summary>
    TwoTurnTurn TwoTurnMovePaysPpOn { get; }

    /// <summary>Whether the opponent's moves spend PP; the player's always do. See GENERATION_SEAMS.md §2 (Who pays PP).</summary>
    bool OpponentPaysPp { get; }

    /// <summary>Which turn of a two-turn move records it as the user's last move. See GENERATION_SEAMS.md §2 (Mirror Move).</summary>
    TwoTurnTurn TwoTurnMoveRecordedOn { get; }

    /// <summary>What this move does to a target out of reach. See GENERATION_SEAMS.md §2.</summary>
    SemiInvulnerableHit HitOnSemiInvulnerable(Attack move, SemiInvulnerability state);

    /// <summary>Whether <paramref name="move"/> runs the hit test; one that doesn't never rolls accuracy. See GENERATION_SEAMS.md §2.</summary>
    bool RunsHitTest(Attack move);

    /// <summary>Whether losing the turn to this check brings the user back within reach. See GENERATION_SEAMS.md §2.</summary>
    bool LostTurnEndsSemiInvulnerability(PreMoveCheck check);

    /// <summary>Whether this infliction clears the target's pending recharge. See GENERATION_SEAMS.md §2.</summary>
    bool InflictionClearsRecharge(RechargeClearingInfliction infliction);

    /// <summary>Whether a sleep move on a recharging target skips its checks and always lands. See GENERATION_SEAMS.md §2.</summary>
    bool SleepMoveIgnoresChecksOnRechargingTarget { get; }

    /// <summary>Whether a sleep or frozen turn erases the move Mirror Move would copy. See GENERATION_SEAMS.md §2.</summary>
    bool SleepOrFreezeTurnForgetsLastMove { get; }

    /// <summary>Whether a sleeper's waking turn is lost. See GENERATION_SEAMS.md §2 (Pre-move checks).</summary>
    bool WakingCostsTheTurn { get; }

    /// <summary>Whether a send-out erases both sides' last move, not only the incoming creature's. See GENERATION_SEAMS.md §2 (Mirror Move).</summary>
    bool SendOutClearsBothLastMoves { get; }

    /// <summary>Whether <paramref name="creature"/> selects no move this turn, leaving its selected and loaded move as they were. See GENERATION_SEAMS.md §2 (Counter).</summary>
    bool SkipsMoveSelection(Creature creature);

    /// <summary>Rolls whether a paralyzed creature loses this turn. See GENERATION_SEAMS.md §2.</summary>
    bool RollsFullParalysis(IRandomSource rng);

    /// <summary>Whether a send-out ends a trap on either side, the binder's or the victim's. See GENERATION_SEAMS.md §2.</summary>
    bool ReplacementEndsTrap { get; }

    /// <summary>Whether a creature held by a binding move may not switch out. See GENERATION_SEAMS.md §2.</summary>
    bool TrapBlocksSwitch { get; }

    /// <summary>Whether a creature held by a binding move selects no move, on either side. See GENERATION_SEAMS.md §2 (Struggle).</summary>
    bool TrapSkipsMoveMenu { get; }

    /// <summary>When the player's switch or item runs. See GENERATION_SEAMS.md §2 (Menu action timing).</summary>
    MenuActionTiming MenuActionTiming { get; }

    /// <summary>Whether an item that can't be used still costs the turn; false re-prompts the player. See GENERATION_SEAMS.md §2.</summary>
    bool FailedItemUseSpendsTurn { get; }

    /// <summary>When a trainer uses an item. See GENERATION_SEAMS.md §2 (Trainer items).</summary>
    TrainerItemTiming TrainerItemTiming { get; }

    /// <summary>When a binding move's trap counts down. See GENERATION_SEAMS.md §2 (Trap countdown).</summary>
    TrapCountdown TrapCountdown { get; }

    /// <summary>Whether <paramref name="creature"/>'s state skips the battle menu this turn; otherwise a lock-in only skips the move list. See GENERATION_SEAMS.md §2.</summary>
    bool SkipsBattleMenu(Creature creature);

    /// <summary>The wording of the crit, one-hit KO and effectiveness lines. See GENERATION_SEAMS.md §2.</summary>
    HitLineWording HitLineWording { get; }

    /// <summary>The wording of every miss line. See GENERATION_SEAMS.md §2.</summary>
    MissLine MissLine { get; }

    /// <summary>The line a trap prints when it starts. See GENERATION_SEAMS.md §2.</summary>
    TrapStartLine TrapStartLine { get; }

    /// <summary>The line a Mirror Move with nothing to copy prints. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement MirrorMoveFailureAnnouncement { get; }

    /// <summary>The byte a strike leaves and whether it broke. See GENERATION_SEAMS.md §2.</summary>
    SubstituteStrike StrikeSubstituteByte(int remnant, int damage);

    /// <summary>
    /// Returns the number of turns a binding move traps the target.
    /// Gen 1: 2–5 at 3/8, 3/8, 1/8, 1/8 (GEN_DIFFERENCES.md).
    /// </summary>
    int RollBindingTurns();

    /// <summary>Whether a binding move's later turns skip the hit test and replay the first strike's damage. See GENERATION_SEAMS.md §2.</summary>
    bool BindingContinuationReplaysDamage { get; }

    /// <summary>Whether a binding move missed by its type matchup still locks both sides in once its accuracy roll passes. See GENERATION_SEAMS.md §2.</summary>
    bool BindingLockSurvivesTypeMiss { get; }

    /// <summary>Whether a binding move forces its user to repeat it while the target is trapped. See GENERATION_SEAMS.md §2.</summary>
    bool BindingLocksUser { get; }

    /// <summary>The crash damage a jump-kick user takes when the move misses.</summary>
    int CalculateCrashDamage(Creature user);

    /// <summary>The recoil a recoil move (Take Down, Double-Edge, Submission) deals back, given the damage it dealt.</summary>
    int CalculateRecoilDamage(int damageDealt);

    /// <summary>How many turns a rampage move (Thrash, Petal Dance) locks the user in before it confuses itself.</summary>
    int RollRampageTurns();

    /// <summary>How a rampage move announces each turn after the first. See GENERATION_SEAMS.md §2.</summary>
    RampageRepeatAnnouncement RampageRepeatAnnouncement { get; }

    /// <summary>Whether the confusion a rampage's end inflicts prints "became confused!". See GENERATION_SEAMS.md §2.</summary>
    bool RampageEndAnnouncesConfusion { get; }

    /// <summary>Whether a rampage's end rolls a fresh confusion counter over a running one. See GENERATION_SEAMS.md §2.</summary>
    bool RampageEndOverwritesConfusion { get; }

    /// <summary>What a rampage turn that misses does to the lock. See GENERATION_SEAMS.md §2.</summary>
    RampageMissedTurn RampageMissedTurn { get; }

    /// <summary>How many turns Disable locks one of the target's moves out of selection.</summary>
    int RollDisableTurns();

    /// <summary>Which of the target's moves Disable locks. See GENERATION_SEAMS.md §2 (Disable).</summary>
    DisableTarget DisableTarget { get; }

    /// <summary>Where Conversion takes the user's new type. See GENERATION_SEAMS.md §2 (Conversion).</summary>
    ConversionSource ConversionSource { get; }

    /// <summary>The line Conversion prints. See GENERATION_SEAMS.md §2 (Conversion).</summary>
    ConversionLine ConversionLine { get; }

    /// <summary>What Transform copies from its target. See GENERATION_SEAMS.md §2 (Transform).</summary>
    TransformCopiedTraits TransformCopies { get; }

    /// <summary>The PP each move Transform copies starts with. See GENERATION_SEAMS.md §2 (Transform).</summary>
    int TransformedMovePp(Attack move);

    /// <summary>Whether Transform fails on a target that has transformed. See GENERATION_SEAMS.md §2 (Transform).</summary>
    bool TransformFailsOnTransformedTarget { get; }

    /// <summary>Whether Transform lifts the user's own Disable. See GENERATION_SEAMS.md §2 (Transform).</summary>
    bool TransformClearsUsersDisable { get; }

    // ── Move-specific damage quirks ──────────────────────────────────────────────

    /// <summary>Whether a one-hit KO move succeeds against <paramref name="target"/>, apart from the accuracy roll.</summary>
    bool OneHitKoSucceeds(Creature user, Creature target);

    /// <summary>The line a one-hit KO move prints when <see cref="OneHitKoSucceeds"/> is false. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement OneHitKoFailureAnnouncement { get; }

    /// <summary>Whether Counter can strike back, given the foe's last selected and last loaded move and whether that loaded move is a released Bide. See GENERATION_SEAMS.md §2 (Counter).</summary>
    bool CounterQualifies(Attack? foeSelected, Attack? foeLoaded, bool foeReleasedBide);

    /// <summary>The damage Counter deals from the shared last damage. See GENERATION_SEAMS.md §2 (Counter).</summary>
    int CounterDamage(int lastDamage);

    /// <summary>Divisor applied to the target's defensive stat for Self-Destruct / Explosion damage.</summary>
    int SelfDestructDefenseDivisor { get; }

    /// <summary>Whether Self-Destruct / Explosion faints its user; <paramref name="landed"/> is false on a miss or an immune target.</summary>
    bool SelfDestructFaintsUser(bool landed);

    /// <summary>Whether Dream Eater works on <paramref name="target"/>; it misses otherwise.</summary>
    bool DreamEaterAffects(Creature target);

    /// <summary>Attack stages a raging user gains each time a damaging move hits it.</summary>
    int RageAttackStagesPerHit { get; }

    /// <summary>Whether Rage locks its user in before the hit test, so a miss still locks. See GENERATION_SEAMS.md §2.</summary>
    bool RageStartsBeforeHitTest { get; }

    /// <summary>How long Rage holds its user. See GENERATION_SEAMS.md §2 (Rage).</summary>
    RageLock RageLock { get; }

    /// <summary>Whether <paramref name="move"/> builds a raging target's Rage on <paramref name="trigger"/>. See GENERATION_SEAMS.md §2 (Rage).</summary>
    bool RageBuildsOn(RageTrigger trigger, Attack move);

    /// <summary>The line before a Rage build's Attack rise. See GENERATION_SEAMS.md §2 (Rage).</summary>
    RageBuildLine RageBuildLine { get; }

    /// <summary>Whether both sides' flinches outlast the turn, judged on the player's creature. See GENERATION_SEAMS.md §2 (Rage).</summary>
    bool FlinchesSurviveTurnEnd(Creature player);

    /// <summary>Fraction of max HP a Recover-family move (Recover, Soft-Boiled) restores. See GENERATION_SEAMS.md §2.</summary>
    double RecoverHealFraction { get; }

    /// <summary>Whether Recover, Soft-Boiled or Rest fails on the user's HP. See GENERATION_SEAMS.md §2.</summary>
    bool HealFails(int currentHp, int maxHp);

    /// <summary>The line a failed Recover, Soft-Boiled or Rest prints. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement HealFailureAnnouncement { get; }

    /// <summary>The line Reflect, Light Screen, Mist or Focus Energy prints when its effect is already up. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement AlreadyActiveFailureAnnouncement { get; }

    /// <summary>The states Haze clears on both sides. See GENERATION_SEAMS.md §2 (Haze).</summary>
    HazeClears HazeClearedStates { get; }

    /// <summary>What Haze does to its target's major status. See GENERATION_SEAMS.md §2 (Haze).</summary>
    HazeStatusCure HazeTargetStatusCure { get; }

    /// <summary>The line Haze prints. See GENERATION_SEAMS.md §2 (Haze).</summary>
    HazeLine HazeLine { get; }

    /// <summary>Factor on the defender's stat while the matching screen is up; crits ignore it (in the calculator).</summary>
    int ScreenDefenseMultiplier { get; }

    /// <summary>The screen that guards this damage category, or null. See GENERATION_SEAMS.md §2 (Guards).</summary>
    ScreenKind? ScreenFor(AttackType category);

    /// <summary>How long this guard lasts. See GENERATION_SEAMS.md §2 (Guards).</summary>
    GuardDuration GuardDuration(GuardEffect effect);

    /// <summary>Total turns a Bide lasts, its first turn and its release included.</summary>
    int RollBideTurns();

    /// <summary>The line a Bide turn after the first prints. See GENERATION_SEAMS.md §2.</summary>
    BideLine BideAnnouncement(BideTurn turn);

    /// <summary>Multiplier on the total damage a Bide user absorbed when it unleashes.</summary>
    int BideDamageMultiplier { get; }

    /// <summary>What a Bide user stores: the last damage on each of its own turns, or every hit it takes. See GENERATION_SEAMS.md §2.</summary>
    BideAccumulation BideAccumulation { get; }

    /// <summary>The checks Bide's release meets before it deals its damage. See GENERATION_SEAMS.md §2.</summary>
    BideReleaseChecks BideReleaseChecks { get; }

    /// <summary>Whether <paramref name="move"/> skips the damage calculation, leaving <see cref="LastDamage"/> as it was. See GENERATION_SEAMS.md §2.</summary>
    bool SkipsDamageCalculation(Attack move);

    /// <summary>Whether a move that misses its hit test sets <see cref="LastDamage"/> to 0. See GENERATION_SEAMS.md §2.</summary>
    bool MissZeroesLastDamage { get; }

    /// <summary>Whether an overkill records only the HP the target had, as the damage drain, recoil and <see cref="LastDamage"/> read. See GENERATION_SEAMS.md §2.</summary>
    bool DrainAndRecoilUseHpLost { get; }

    /// <summary>The HP a drain move restores for the damage it recorded.</summary>
    int DrainHeal(Attack move, int damage);

    /// <summary>Whether a drain move leaves its heal as <see cref="LastDamage"/>. See GENERATION_SEAMS.md §2.</summary>
    bool DrainHealIsLastDamage { get; }

    /// <summary>The variable damage Psywave deals on hit (it ignores stats, type, STAB and crits), within
    /// <see cref="PsywaveDamageRange"/>. See GENERATION_SEAMS.md §2.</summary>
    int RollPsywaveDamage(Creature source, BattleSide side, IRandomSource rng);

    /// <summary>The inclusive bounds <see cref="RollPsywaveDamage"/> draws within, by the attacker's side (Gen 1: player
    /// [1, ⌊1.5L⌋−1], opponent [0, ⌊1.5L⌋−1]); the single source for the roll and the Dev Mode range.</summary>
    (int Min, int Max) PsywaveDamageRange(Creature source, BattleSide side);

    /// <summary>Whether a foe-targeting stat-down move (or a secondary drop) takes the AI handicap roll. See GENERATION_SEAMS.md §2.</summary>
    bool StatDownHandicapApplies(BattleSide side, Attack move, bool isSecondary);

    /// <summary>The AI handicap roll: true when the stat-down move fails (Gen 1: 64/256).</summary>
    bool RollStatDownHandicapFails();

    /// <summary>The fixed number of turns a Rest user sleeps, unlike the random <see cref="RollSleepTurns"/>.</summary>
    int RestSleepTurns { get; }

    /// <summary>Fraction of max HP Rest restores. See GENERATION_SEAMS.md §2 (Rest).</summary>
    double RestHealFraction { get; }

    /// <summary>Whether Rest replaces a status the user already has; false fails it with <see cref="HealFailureAnnouncement"/>.</summary>
    bool RestReplacesStatus { get; }

    /// <summary>The line Rest prints for a user with no status. See GENERATION_SEAMS.md §2 (Rest).</summary>
    RestLine RestLine { get; }

    /// <summary>How this side's Mimic picks the move it copies. See GENERATION_SEAMS.md §2.</summary>
    MimicPick MimicPickFor(BattleSide side);

    /// <summary>Whether Mimic can copy this move from the target. See GENERATION_SEAMS.md §2.</summary>
    bool MimicCanCopy(Attack move);

    /// <summary>The PP a Mimic copy starts with; null keeps the slot's PP. See GENERATION_SEAMS.md §2 (Mimic).</summary>
    int? MimicCopyPp { get; }

    /// <summary>Whether Mimic fails on a move the user already knows. See GENERATION_SEAMS.md §2 (Mimic).</summary>
    bool MimicFailsOnKnownMove { get; }

    /// <summary>Which of the user's slots Mimic writes its copy into. See GENERATION_SEAMS.md §2 (Mimic).</summary>
    MimicSlot MimicWritesInto { get; }

    /// <summary>Whether Metronome may call this move. See GENERATION_SEAMS.md §2.</summary>
    bool MetronomeCanCall(Attack move);

    /// <summary>Whether Mirror Move can copy the foe's last move. See GENERATION_SEAMS.md §2 (Mirror Move).</summary>
    bool MirrorMoveCanCopy(Attack lastMove);

    // ── Type-based immunities ────────────────────────────────────────────────────

    /// <summary>Whether the target's types let it receive the status from a move of this type. See GENERATION_SEAMS.md §2.</summary>
    bool CanReceiveStatus(Creature target, StatusCondition status, DamageType moveType);

    /// <summary>Whether a non-damaging, foe-directed move consults type immunity. See GENERATION_SEAMS.md §2.</summary>
    bool PureStatusMoveChecksTypeImmunity(Attack move);

    /// <summary>Whether <paramref name="target"/> can be afflicted by Leech Seed.</summary>
    bool CanBeLeechSeeded(Creature target);

    /// <summary>The line a Leech Seed that didn't plant prints, by cause. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement LeechSeedFailureAnnouncement(LeechSeedFailure failure);

    /// <summary>Whether Roar / Whirlwind fail against a non-escapable foe. See GENERATION_SEAMS.md §2.</summary>
    bool ForceFleeFailsVsTrainer { get; }

    /// <summary>The line Roar / Whirlwind print when they fail against a non-escapable foe. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement ForceFleeTrainerFailureAnnouncement { get; }

    /// <summary>Whether Roar / Whirlwind succeed in a wild battle, given both levels. See GENERATION_SEAMS.md §2.</summary>
    bool ForceFleeSucceeds(int userLevel, int targetLevel, IRandomSource rng);

    /// <summary>The line Roar / Whirlwind print when the wild success roll fails. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement ForceFleeWildFailureAnnouncement { get; }

    /// <summary>The line Teleport prints when it fails, in a wild or a trainer battle. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement TeleportFailureAnnouncement { get; }

    /// <summary>Whether a flee ends the turn at once: no further action, counter tick or residual. See GENERATION_SEAMS.md §2.</summary>
    bool FleeEndsTurnImmediately { get; }

    /// <summary>Why a ball thrown at a trainer's creature is refused, or null when the generation allows it. See GENERATION_SEAMS.md §2.</summary>
    ItemUseFailure? BallRefusalVsTrainer { get; }

    /// <summary>The line a pure status move prints on an already-statused or status-immune foe. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement StatusMoveNoOpAnnouncement { get; }

    /// <summary>The line a pure status move that inflicts a major status prints when it misses. See GENERATION_SEAMS.md §2.</summary>
    MoveFailureAnnouncement StatusMoveMissAnnouncement { get; }

    /// <summary>The major status a creature keeps when it leaves a battle; volatile conditions are dropped elsewhere.</summary>
    StatusCondition CarryStatusOutOfBattle(StatusCondition status);

    // ── Stat selection ─────────────────────────────────────────────────────────

    /// <summary>The unmodified <paramref name="stat"/> a crit reads for a creature on <paramref name="side"/>. See GENERATION_SEAMS.md §2 (Crit stats).</summary>
    int CritStat(Creature creature, StageStat stat, BattleSide side);

    /// <summary>The attacker's stat a non-crit hit reads, stored (<see cref="StoredStats"/>), and its stage.</summary>
    StageStat OffensiveStage(AttackType moveType);

    /// <summary>The defender's stat a non-crit hit reads, stored (<see cref="StoredStats"/>), and its stage.</summary>
    StageStat DefensiveStage(AttackType moveType);

    // ── Critical hits ──────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the critical-hit probability (0.0–1.0) for one attack.
    /// Gen 1 normal:   floor(attacker.BaseSpeed / 2) / 256.
    /// Gen 1 high-crit: min(floor(attacker.BaseSpeed / 2) * 8, 255) / 256.
    /// Gen 1 uses BaseSpeed (unmodified by stages or status).
    /// </summary>
    double GetCritChance(Creature attacker, Attack move);

    /// <summary>Whether a crit bypasses all stat stages and the Burn Attack penalty.</summary>
    bool CritIgnoresStatStages { get; }

    // ── Experience ─────────────────────────────────────────────────────────────

    /// <summary>The XP and Stat Exp terms <see cref="ExperienceFormula"/> reads. See GENERATION_SEAMS.md → XP on faint.</summary>
    ExperienceRules Experience { get; }

    /// <summary>Whether a jump of several levels also offers the moves of the levels it passed. See GENERATION_SEAMS.md §2 (Moves of skipped levels).</summary>
    bool SkippedLevelsTeachMoves { get; }

    /// <summary>Whether a mid-turn faint skips an end-of-turn residual phase and Hyper Beam's recharge. See GEN_DIFFERENCES.md.</summary>
    bool FaintEndsTurnImmediately { get; }

    /// <summary>Whether each side takes its poison, burn and Leech Seed right after its own action, not at turn end. See GENERATION_SEAMS.md §2 (Residual).</summary>
    bool ResidualFollowsOwnAction { get; }

    /// <summary>Whether the player's side takes its turn before the foe's. See GENERATION_SEAMS.md §2 (Turn order).</summary>
    bool PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng);

    /// <summary>When the replacement for a fainted creature takes the field. See GENERATION_SEAMS.md §2 (Replacement).</summary>
    ReplacementEntry ReplacementEntry { get; }

    /// <summary>Whether the player's creature loses its major status as it faints. See GENERATION_SEAMS.md §2 (Faint and status).</summary>
    bool FaintClearsStatus { get; }

    /// <summary>Whether a creature's residual ticks run even when it has fainted, the faint read only after all of them. See GENERATION_SEAMS.md §2 (Residual).</summary>
    bool ResidualChecksFaintOnlyAtEnd { get; }
}
