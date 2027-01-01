using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Items;

namespace creaturegame.Tests.TestSupport;

/// <summary>
/// A deliberately fake second <see cref="GenerationProfile"/> — the falsification harness from
/// <c>docs/GENERATION_PROFILE.md</c> §3 (the unfalsifiability problem it exists to solve, and a table of selected
/// legs and what each proves, are documented there — not repeated here).
/// </summary>
/// <remarks>
/// <b>⚠️ THIS IS NOT GEN 2, AND IT MAKES NO FIDELITY CLAIM.</b> Its values are chosen to be <i>different
/// from Gen 1</i>, not to be correct for any real generation. Do not cite it as a reference for anything, do not
/// grow it into a real profile, and never register it in <see cref="GenerationProfiles"/>. When a real second
/// generation is built, the correct move is to <b>delete this file</b>, not to promote it.
/// </remarks>
internal static class TestAltProfile
{
    /// <summary>The alt menu rule: a recharge or any lock-in skips the battle menu.</summary>
    public static bool EveryLockInSkipsTheMenu(Creature creature, IBattleRules rules) =>
        creature.Battle.IsRecharging || LockInMechanics.All.Any(m => m.IsLockedIn(creature, rules));

    /// <summary>The alt stat scaling: ÷4 repeats until both stats fit.</summary>
    public static (int Attack, int Defense) ScaleUntilBothFit(int attack, int defense)
    {
        while (attack > 255 || defense > 255)
            (attack, defense) = (Math.Max(1, attack / 4), Math.Max(1, defense / 4));
        return (attack, defense);
    }

    /// <summary>The DV this profile's stat calculator stamps on every stat — the marker a test reads to prove a
    /// creature was built with <b>this</b> profile's stat seam and not a leaked Gen 1 one. Deliberately outside
    /// Gen 1's 0–15 DV range so the assertion cannot pass by coincidence. See <see cref="AltStatCalculator"/>.</summary>
    public const int SentinelDv = 99;

    public static readonly RunTrainer AltTrainer = new("ALT", 70_000);

    /// <summary>
    /// A 17-type roster: Gen 1's 15 plus Dark and Steel. Stage 2a's falsification leg.
    /// </summary>
    /// <remarks>
    /// <para><b>The two extras are what make it a probe.</b> No biome in the authored Kanto roster lists Dark or
    /// Steel, so <see cref="Biomes.UnhomedTypes"/> must report exactly those two under this profile and nothing
    /// under Gen 1. A check that re-hardcoded "the 15" instead of reading the roster would return empty in both
    /// cases and fail here — which is the only way to observe that the roster is genuinely consulted.</para>
    /// <para>Deliberately built <i>by adding to</i> Gen 1's set rather than re-listing 17 types by hand: the
    /// probe is "this generation has types Gen 1 lacks", and spelling the whole list out again would let the two
    /// rosters drift into an accidental difference that has nothing to do with what is being tested.</para>
    /// <para>As everywhere in this file, the values make no fidelity claim — Gen 2 added Dark and Steel, but this
    /// is not Gen 2 and nothing else here resembles it.</para>
    /// <para>An expression-bodied property rather than a <c>static readonly</c> field for the same reason
    /// <c>Gen1Profile.Gen1Types</c> is one: a field would be order-dependent against the <see cref="Instance"/>
    /// that reads it. This file mirrors that file's shape on purpose.</para>
    /// </remarks>
    private static IReadOnlySet<DamageType> AltTypes =>
        Gen1Profile.Instance.TypeRoster.Concat([DamageType.Dark, DamageType.Steel]).ToHashSet();

    /// <summary>
    /// A two-biome fake region: a connected pair, themed so the alt content scope (ids ≤
    /// <see cref="MaxContentId"/>) can fill both. Stage 3's falsification leg.
    /// </summary>
    /// <remarks>
    /// <para><b>Why two biomes, specifically.</b> Deliberately smaller than
    /// <c>EncounterFactory.RunBiomeMapSize</c>, so the probe simultaneously pins §6's watch note: a roster
    /// thinner than the map cap must yield itself as the whole run map
    /// (<see cref="Biomes.RandomConnectedMap"/> returns a connected pool whole when the count exceeds it), never break
    /// map generation. And a fake roster at all — rather than a second <see cref="Region"/> — because the enum
    /// has one member, so only a substituted biome <i>list</i> can show whether the run setup reads the
    /// profile or the Kanto registry.</para>
    /// <para><b>Themes chosen from the probe's own constraints, not authored taste:</b> both must be fillable
    /// by wild-available species with ids ≤ 20 (Normal/Flying: the Pidgey line and the rats; Grass/Poison: the
    /// Bulbasaur and Weedle lines), or the biome would be dropped as unplayable and the probe would starve for
    /// a reason unrelated to what it tests. The biomes carry <see cref="Region.Kanto"/> as a label for the same
    /// reason <see cref="Instance"/> reuses <see cref="Generation.One"/> — the enum has no second member, and
    /// nothing branches on it.</para>
    /// </remarks>
    private static IReadOnlyList<BiomeDefinition> AltBiomes =>
        [
            new(
                "alt-meadow",
                "Alt Meadow",
                Region.Kanto,
                [DamageType.Normal, DamageType.Flying],
                ["alt-thicket"]
            ),
            new(
                "alt-thicket",
                "Alt Thicket",
                Region.Kanto,
                [DamageType.Grass, DamageType.Poison],
                ["alt-meadow"]
            ),
        ];

    private static StoryFlow AltStory =>
        new([
            new StoryLeg(
                "Alt Coast",
                Opening: [AltPlace("alt-start", 16)],
                Middle: [],
                Closing: [AltPlace("alt-end", 19)],
                Lengths: [new(2, 1)],
                FirstBossLevel: 20,
                LastBossLevel: 30,
                new StoryGym(
                    "alt-gym",
                    "Alt Gym",
                    [DamageType.Normal],
                    "alt-badge",
                    new StoryLeader(
                        "Alta",
                        1,
                        40,
                        1,
                        0,
                        MachineMoveId: 5,
                        new TrainerDvs(1, 2, 3, 4, 5),
                        Items: []
                    )
                )
            ),
        ]);

    private static StoryPlace AltPlace(string id, int speciesId) =>
        new(id, id, [DamageType.Normal], [new WildSlot(speciesId, 11, 1)], [speciesId]);

    private static readonly TrainerClass AltClass = new("alt", 700);

    private static readonly TrainerRoster AltTrainers = new(
        new Dictionary<DamageType, TypeTrainers>(),
        new TypeTrainers([AltClass], [("Alt", AltClass)]),
        Leader: AltClass,
        PrizeMoney: (trainer, _) => trainer.BaseMoney
    );

    public static readonly GenerationProfile Instance = new()
    {
        // Reuses Generation.One as a label because the enum has no second member yet, and adding a fake one to
        // the production enum to serve a test would be worse. Nothing reads this field to make a decision.
        Generation = Generation.One,
        TypeChart = new AltTypeChart(),
        TypeRoster = AltTypes,
        ContentScope = new AltContentScope(),
        // Kanto as a label only, like Generation above — the fake region is the ROSTER; see AltBiomes.
        Region = Region.Kanto,
        BiomeRoster = AltBiomes,
        BattleRules = new AltBattleRules(),
        BuildBattleRules = rng => new AltBattleRules(rng),
        BuildStatCalculator = rng => new AltStatCalculator(),
        StartingMoves = new AltStartingMoveRules(),
        EvolutionRules = new AltEvolutionRules(),
        BuildAi = rng => new Gen1TrainerAi(rng: rng),
        // Empty, deliberately unlike Gen 1's five — the falsification leg for
        // GenerationProfile.HmMoveIds/EncounterFactory.LoadMachineLearnsetsAsync: a move Gen 1 excludes as an HM
        // (e.g. Cut, id 15) must be admitted under this profile if the exclusion genuinely reads the profile
        // rather than a re-hardcoded Gen 1 list.
        HmMoveIds = new HashSet<int>(),
        Pc = new PcRules(Capacity: 3, TakingOutRecalculatesStats: false),
        PlayerNaming = new PlayerNaming(AltTrainer.Name, MaxLength: 4),
        RollTrainerId = _ => AltTrainer.Id,
        Starters = new StarterRoster([16, 10, 13], Level: 9),
        Story = AltStory,
        Trainers = AltTrainers,
    };

    /// <summary>The highest catalog id <see cref="AltContentScope"/> admits. Arbitrary and meaningless — see that
    /// class. Small enough that the restriction is observable everywhere content is drawn: species 1–20 leave most
    /// of Kanto's type themes with nothing to fill them, so even the biome map changes shape.</summary>
    public const int MaxContentId = 20;

    /// <summary>
    /// A content scope that admits only rows with <c>Id &lt;= <see cref="MaxContentId"/></c> — species, moves and
    /// items alike. Stage 2b's falsification leg.
    /// </summary>
    /// <remarks>
    /// <para><b>An id ceiling is not how any real generation scopes its content</b>, and that is deliberate: this
    /// probe must be impossible to mistake for the <c>GenerationIntroduced</c> filter
    /// <see cref="Gen1ContentScope"/> documents. What it shares with the real thing is only the shape — a
    /// <c>Where</c> composed onto the query, translated to SQL, never materialising the excluded rows.</para>
    /// <para><b>Why it has to bite at every catalog, not one.</b> Gen 1's scope is an identity function, so a
    /// call site that skipped the scope entirely would be indistinguishable from one that used it — the exact
    /// silent-fallback shape of <c>GENERATION_PROFILE.md</c> §4.2, one layer out. A scope that visibly removes
    /// rows makes each site's omission observable, which is why the probes assert per call site rather than
    /// once.</para>
    /// <para>One rule for all three catalogs so the probes read the same way everywhere; the three accessors are
    /// otherwise independent, and a test that only exercised species would leave the other two unpinned.</para>
    /// </remarks>
    private sealed class AltContentScope : IContentScope
    {
        public IQueryable<PokemonSpecies> Species(IQueryable<PokemonSpecies> all) =>
            all.Where(s => s.Id <= MaxContentId);

        public IQueryable<Attack> Moves(IQueryable<Attack> all) =>
            all.Where(m => m.Id <= MaxContentId);

        public IQueryable<Item> Items(IQueryable<Item> all) => all.Where(i => i.Id <= MaxContentId);
    }

    /// <summary>Fills one slot, with the lowest-level move.</summary>
    internal sealed class AltStartingMoveRules : IStartingMoveRules
    {
        public IReadOnlyList<int> Fill(
            IEnumerable<PokemonLearnset> levelUpRows,
            int level,
            int maxMoves
        ) => [.. levelUpRows.OrderBy(l => l.LearnLevel).Select(l => l.MoveId).Take(1)];
    }

    /// <summary>Flat 1.0 for everything — deliberately unlike Gen 1, whose chart is full of quirks. The
    /// Ghost→Psychic immunity becoming neutral is the specific difference the tests observe.</summary>
    private sealed class AltTypeChart : ITypeChart
    {
        public double GetMultiplier(DamageType attackType, DamageType defenderType) => 1.0;
    }

    /// <summary>Delegates every rule to Gen 1 except the members overridden below — see
    /// <c>GENERATION_PROFILE.md</c> §3 for what each varied member proves.</summary>
    private sealed class AltBattleRules(IRandomSource? rng = null) : DelegatingBattleRules(rng)
    {
        public override int AccuracyRollBound => 100;

        public override bool XAccuracyBypassesAccuracyCheck => false;

        public override MoveFailureAnnouncement OneHitKoFailureAnnouncement =>
            MoveFailureAnnouncement.Missed;

        public override MoveFailureAnnouncement ForceFleeTrainerFailureAnnouncement =>
            MoveFailureAnnouncement.DoesntAffect;

        public override bool ForceFleeSucceeds(int userLevel, int targetLevel, IRandomSource rng) =>
            userLevel >= targetLevel;

        public override MoveFailureAnnouncement ForceFleeWildFailureAnnouncement =>
            MoveFailureAnnouncement.Missed;

        public override bool RunsHitTest(Attack move) =>
            move.Effect is MoveEffect.ForceFlee or MoveEffect.Teleport || base.RunsHitTest(move);

        public override bool FleeEndsTurnImmediately => false;

        public override MoveFailureAnnouncement StatusMoveNoOpAnnouncement =>
            MoveFailureAnnouncement.DoesntAffect;

        public override MoveFailureAnnouncement StatusMoveMissAnnouncement =>
            MoveFailureAnnouncement.Missed;

        public override RampageRepeatAnnouncement RampageRepeatAnnouncement =>
            RampageRepeatAnnouncement.UsedMove;

        public override bool RampageEndAnnouncesConfusion => true;

        public override bool RampageEndOverwritesConfusion => false;

        public override RampageMissedTurn RampageMissedTurn => RampageMissedTurn.EndsRampage;

        public override bool ConfusionEndTurnPrintsConfusedLine => true;

        public override SubstituteBreakAnnouncement SubstituteBreakAnnouncement =>
            SubstituteBreakAnnouncement.TookDamageThenFaded;

        public override SubstituteSetupAnnouncement SubstituteSetupAnnouncement =>
            SubstituteSetupAnnouncement.UserMade;

        public override SubstituteFailureAnnouncement SubstituteFailureAnnouncement =>
            SubstituteFailureAnnouncement.Failed;

        public override bool SoakedHitPrintsCritAndEffectiveness => false;

        public override bool EffectivenessLineRepeatsOnEveryStrike => false;

        public override HitLineWording HitLineWording => HitLineWording.Long;

        public override MissLine MissLine => MissLine.MoveNamed;

        public override TrapStartLine TrapStartLine => TrapStartLine.Squeezed;

        public override MoveFailureAnnouncement MirrorMoveFailureAnnouncement =>
            MoveFailureAnnouncement.Failed;

        public override bool PrimaryEffectChecksPrecedeHitTest => false;

        public override bool PureStatusMoveCanAffect(Creature target, StatusCondition status) =>
            false;

        public override bool SubstituteStopsPureStatusMove(Attack move) => true;

        public override bool SubstituteStopsSecondary(SecondaryEffectKind kind) =>
            kind == SecondaryEffectKind.Confuse;

        public override int SubstituteCost(int maxHp) => maxHp / 2;

        public override bool SubstituteFailsAtExactCost => true;

        public override bool DecoySurvivesAtZero => false;

        public override ScreenKind? ScreenFor(AttackType category) =>
            category switch
            {
                AttackType.Physical => ScreenKind.LightScreen,
                AttackType.Special => ScreenKind.Reflect,
                _ => null,
            };

        public override GuardDuration GuardDuration(GuardEffect effect) =>
            Combat.GuardDuration.TurnsOnSide(5);

        public override bool MistStopsStatDrop(bool isSecondary) => true;

        public override MistBlockAnnouncement MistBlockAnnouncement =>
            MistBlockAnnouncement.ProtectedByMist;

        public override bool SubstituteStopsThaw => false;

        public override bool RageStartsBeforeHitTest => true;

        public override RageLock RageLock => RageLock.WhileChosen;

        public override bool RageBuildsOn(RageTrigger trigger, Attack move) =>
            trigger is not (RageTrigger.MissedSelfDestruct or RageTrigger.ZeroPowerMove);

        public override bool FlinchesSurviveTurnEnd(Creature player) => player.Battle.IsRecharging;

        public override RageBuildLine RageBuildLine => RageBuildLine.Silent;

        public override bool BindingContinuationReplaysDamage => false;

        public override bool BindingLockSurvivesTypeMiss => false;

        public override bool BindingLocksUser => false;

        public override MoveFailureAnnouncement PrimaryEffectFailureAnnouncement =>
            MoveFailureAnnouncement.Missed;

        public override MoveFailureAnnouncement CopyingMoveFailureAnnouncement =>
            MoveFailureAnnouncement.DidntAffect;

        public override IReadOnlyList<PreMoveCheck> PreMoveCheckOrder { get; } =
        [
            PreMoveCheck.Recharge,
            PreMoveCheck.Sleep,
            PreMoveCheck.Freeze,
            PreMoveCheck.Flinch,
            PreMoveCheck.DisableCountdown,
            PreMoveCheck.Confusion,
            PreMoveCheck.UsingDisabledMove,
            PreMoveCheck.Paralysis,
        ];

        public override bool PreMoveCheckCancelsLockIn(PreMoveCheck check) => true;

        public override bool DisabledMoveBlockEndsCharge => false;

        public override bool DisabledMoveCheckMatchesMoveId => false;

        public override SemiInvulnerability ChargeGrantsSemiInvulnerability(Attack move) =>
            SemiInvulnerability.Underground;

        public override TwoTurnTurn TwoTurnMovePaysPpOn => TwoTurnTurn.ChargeTurn;

        public override bool OpponentPaysPp => true;

        public override TwoTurnTurn TwoTurnMoveRecordedOn => TwoTurnTurn.ChargeTurn;

        public override bool SkipsChargeTurn(Attack move) => move.Name == "skull-bash";

        public override SemiInvulnerableHit HitOnSemiInvulnerable(
            Attack move,
            SemiInvulnerability state
        ) => SemiInvulnerableHit.Lands;

        public override bool LostTurnEndsSemiInvulnerability(PreMoveCheck check) => true;

        public override bool InflictionClearsRecharge(RechargeClearingInfliction infliction) =>
            infliction != RechargeClearingInfliction.Sleep;

        public override bool SleepMoveIgnoresChecksOnRechargingTarget => false;

        public override bool SleepOrFreezeTurnForgetsLastMove => false;

        public override bool RollsFullParalysis(IRandomSource rng) => rng.Next(2) == 0;

        public override bool ReplacementEndsTrap => false;

        public override bool TrapBlocksSwitch => true;

        public override bool TrapSkipsMoveMenu => false;

        public override MenuActionTiming MenuActionTiming => MenuActionTiming.AfterFoeChoice;

        public override bool FailedItemUseSpendsTurn => true;

        public override TrainerItemTiming TrainerItemTiming => TrainerItemTiming.BeforeAnyMove;

        public override TrapCountdown TrapCountdown => TrapCountdown.BetweenTurns;

        public override BideAccumulation BideAccumulation => BideAccumulation.EachHitTaken;

        public override BideReleaseChecks BideReleaseChecks =>
            BideReleaseChecks.TypeImmunity | BideReleaseChecks.HitTest;

        public override BideLine BideAnnouncement(BideTurn turn) =>
            turn == BideTurn.Store ? BideLine.StoringEnergy : BideLine.Silent;

        public override bool CounterQualifies(
            Attack? foeSelected,
            Attack? foeLoaded,
            bool foeReleasedBide
        ) => !foeReleasedBide && base.CounterQualifies(foeSelected, foeLoaded, foeReleasedBide);

        public override bool SkipsDamageCalculation(Attack move) => false;

        public override bool MissZeroesLastDamage => false;

        public override bool DrainAndRecoilUseHpLost => false;

        public override bool DrainHealIsLastDamage => false;

        public override (int Attack, int Defense) ScaleDamageStats(int attack, int defense) =>
            ScaleUntilBothFit(attack, defense);

        public override int BaseDamage(
            int level,
            int power,
            int attack,
            int defense,
            bool isCrit
        ) => base.BaseDamage(level, power * 2, attack, defense, isCrit);

        public override int TypedDamage(
            int damage,
            bool sameType,
            double firstMatchup,
            double secondMatchup
        ) =>
            firstMatchup * secondMatchup == 0
                ? 0
                : Math.Max(1, base.TypedDamage(damage, sameType, firstMatchup, secondMatchup));

        public override bool DamagingMoveChecksTypeImmunity(Attack move) => true;

        public override int OneHitKoDamage(Creature target) => target.Attributes.HP / 2;

        public override int SuperFangDamage(Creature target) => target.Attributes.HP / 4;

        public override int LevelBasedDamage(Creature user) => user.Level * 2;

        public override bool SelfDestructFaintsUser(bool landed) => false;

        public override MultiHitFaint MultiHitFaint => MultiHitFaint.StopsWithLine;

        public override MultiHitLine MultiHitLineFor(BattleSide side) =>
            side == BattleSide.Player ? MultiHitLine.Hit : MultiHitLine.HitTheEnemy;

        public override int DrainHeal(Attack move, int damage) => damage / 4;

        public override bool DreamEaterAffects(Creature target) => true;

        public override int MaxStatStage => 3;

        public override bool StatChangeFailsAtTheStatClamp => false;

        public override bool StatChangeRebuildsOnlyTheChangedStat => false;

        public override bool StatChangeReappliesFoePenalties => false;

        public override bool HazeReappliesPenalties => true;

        public override bool RestRecomputesStats => true;

        public override StatusCureStoredStats StatusCureItemStoredStats(bool alsoHealedHp) =>
            StatusCureStoredStats.Recompute;

        public override StatusCureStoredStats TrainerCureStoredStats =>
            StatusCureStoredStats.Recompute;

        public override bool TrainerCureAllItemCuresConfusion => true;

        public override bool TransformCopiesStoredStats => false;

        public override TransformCopiedTraits TransformCopies =>
            TransformCopiedTraits.All & ~TransformCopiedTraits.Stages;

        public override int TransformedMovePp(Attack move) => 7;

        public override bool TransformFailsOnTransformedTarget => true;

        public override bool TransformClearsUsersDisable => true;

        public override DisableTarget DisableTarget => DisableTarget.LastMoveUsed;

        public override ConversionSource ConversionSource => ConversionSource.OwnMoveType;

        public override ConversionLine ConversionLine => ConversionLine.TransformedIntoType;

        public override MimicPick MimicPickFor(BattleSide side) => MimicPick.TargetsLastMove;

        public override int? MimicCopyPp => 5;

        public override bool MimicFailsOnKnownMove => true;

        public override MimicSlot MimicWritesInto => MimicSlot.OwnMimicSlot;

        public override int CritStat(Creature creature, StageStat stat, BattleSide side) =>
            UnstagedStat(creature, stat) ?? throw new ArgumentOutOfRangeException(nameof(stat));

        public override bool SkipsBattleMenu(Creature creature) =>
            EveryLockInSkipsTheMenu(creature, this);

        public override bool ResidualFollowsOwnAction => false;

        public override bool PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng) =>
            base.PlayerActsFirst(player, foe, rng) || player.SpentInMenu;

        public override ReplacementEntry ReplacementEntry => ReplacementEntry.BeforeTurnEnd;

        public override bool FaintClearsStatus => false;

        public override bool SkippedLevelsTeachMoves => true;

        public override bool ResidualChecksFaintOnlyAtEnd => false;

        public override bool LeechSeedDrainUsesToxicCounter => false;

        public override bool BadPoisonScalesBurnAndPoison => false;

        public override bool RestKeepsBadPoison => false;

        public override bool StatusCureItemClearsBadPoison(bool alsoHealedHp) => true;

        public override int BadPoisonDamage(int maxHp, int toxicCounter) =>
            (maxHp * toxicCounter + 15) / 16;

        public override int BurnDamage(int maxHp) => maxHp / 8;

        public override int PoisonDamage(int maxHp) => maxHp / 10;

        public override int LeechSeedDrain(int maxHp) => maxHp / 4;

        public override int LeechSeedHeal(int drain, int hpLost) => hpLost;

        public override ItemTarget ItemTargetFor(ItemCategory category) =>
            category switch
            {
                ItemCategory.PpRestore or ItemCategory.BattleStatBoost => ItemTarget.LivingMember,
                ItemCategory.Ball => ItemTarget.Foe,
                _ => ItemTarget.AnyMember,
            };

        public override ItemUseFailure? BallRefusalVsTrainer => null;

        public override bool NoEffectMedicineRefused => false;

        public override bool PpItemOverwritesCopiedPp => false;

        public override bool CureItemClears(Item item, StatusCondition status) =>
            status != StatusCondition.BadPoison && base.CureItemClears(item, status);

        public override bool CureAllItemCuresConfusion => true;

        public override int ReviveHp(int maxHp, int percent) => (maxHp * percent + 99) / 100;

        public override bool HealFails(int currentHp, int maxHp) => currentHp >= maxHp;

        public override MoveFailureAnnouncement HealFailureAnnouncement =>
            MoveFailureAnnouncement.Missed;

        public override MoveFailureAnnouncement AlreadyActiveFailureAnnouncement =>
            MoveFailureAnnouncement.DoesntAffect;

        public override HazeClears HazeClearedStates => HazeClears.StatStages;

        public override HazeStatusCure HazeTargetStatusCure => HazeStatusCure.None;

        public override HazeLine HazeLine => HazeLine.StatChangesEliminated;

        public override StruggleTyping StruggleTyping => StruggleTyping.Typeless;

        public override SplashLine SplashLine => SplashLine.ButNothingHappened;

        public override double RestHealFraction => 0.5;

        public override bool RestReplacesStatus => false;

        public override RestLine RestLine => RestLine.WentToSleep;

        public override bool WakingCostsTheTurn => false;

        public override FireThawTiming FireThawTiming => FireThawTiming.BeforeDamage;

        public override bool StatusedTargetBlocksNewStatus => false;

        public override bool ThawEndsTheHitsSideEffect => false;

        public override bool RunningConfusionRerolls => true;

        public override bool ConfusionEndingTurnActs => false;

        // No participant split: proves the seam, not Battle, decides the division.
        public override ExperienceRules Experience { get; } =
            new(LevelDivisor: 7, Split: ExperienceSplit.None, Boosts: []);
    }

    /// <summary>
    /// Stat math that is <b>observably not Gen 1</b>: <see cref="RandomiseDvs"/> ignores its quality band and
    /// stamps a fixed sentinel DV on every stat, and the two stat formulas return a constant.
    /// </summary>
    /// <remarks>
    /// Stage 1b's falsification leg. Until that stage, this slot held <c>new Gen1StatCalculator(rng)</c> — which
    /// made it useless as a probe: <c>EncounterFactory.BuildCreature</c> hardcoded its own
    /// <c>new Gen1StatCalculator(rng)</c>, so threading the profile and forgetting to thread it produced
    /// identical creatures. Sentinel DVs are what make the difference visible: Gen 1's Average band draws each of
    /// the four independent DVs from 0–15 and derives HP from their low bits, so it cannot land on
    /// <see cref="SentinelDv"/> across the board by chance in a seeded test. Deliberately <b>ignores the rng</b>
    /// — determinism is the point, and it also proves the factory's argument isn't what makes it work.
    /// </remarks>
    private sealed class AltStatCalculator : IStatCalculator
    {
        public int CalculateHP(int baseStat, int dv, int statExp, int level) => 111;

        public int CalculateOtherStat(int baseStat, int dv, int statExp, int level) => 22;

        public int AverageDv => SentinelDv;

        public IReadOnlyList<int> PossibleDvs => [SentinelDv];

        public void RandomiseDvs(Creature creature, DvQuality quality)
        {
            creature.DvHP = SentinelDv;
            creature.DvAttack = SentinelDv;
            creature.DvDefense = SentinelDv;
            creature.DvSpecial = SentinelDv;
            creature.DvSpeed = SentinelDv;
        }

        public void AwardStatExp(Creature victor, Creature defeated, int yieldDivisor) { }
    }

    /// <summary>Never evolves anything — the simplest possible difference from Gen 1's real edge logic.</summary>
    private sealed class AltEvolutionRules : IEvolutionRules
    {
        public EvolutionResult? CheckEvolution(
            Creature creature,
            EvolutionContext context,
            IReadOnlyList<PokemonEvolution> edges
        ) => null;

        public bool EvolvingRevivesFainted => false;

        public bool CanBeCancelled(EvolutionContext context) =>
            context is EvolutionContext.StoneUsed;

        // Deliberately different from Gen 1 (which floors a Trade edge at 37) — a distinct value here is
        // itself a falsification leg: any caller still reaching into Gen1EvolutionRules directly would show
        // up as a test failure rather than silently matching by coincidence.
        public int MinLevelFor(PokemonEvolution edge) =>
            edge.Trigger switch
            {
                EvolutionTrigger.Level => edge.LevelThreshold ?? 0,
                EvolutionTrigger.Trade => 99,
                _ => 0,
            };
    }
}
