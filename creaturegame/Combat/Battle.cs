using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Items;

namespace creaturegame.Combat;

public class Battle
{
    // Reassignable — a forced or voluntary switch brings in a bench member mid-battle (STATE_MODEL.md §2).
    private Creature PlayerCreature { get; set; }
    private Creature EnemyCreature { get; }
    private readonly ITypeChart _typeChart;
    private readonly IBattleRules _rules;
    private readonly IBattleInput _playerInput;
    private readonly IBattleInput _enemyInput;
    private readonly IBattleEventEmitter? _emitter;
    private readonly IReadOnlyList<Attack> _movePool;
    private readonly IRandomSource _rng;
    private readonly CarriedStatus? _playerEntryStatus;
    private readonly Bag? _playerBag;
    private readonly bool _escapable;
    private readonly LastDamage _lastDamage = new();
    private readonly ScatteredCoins _coins = new();
    private readonly MoveRecord _playerMoves = new();
    private readonly MoveRecord _enemyMoves = new();
    private readonly bool _trainerBattle;
    private readonly RunRules _runRules;
    private readonly TrainerItemStock? _foeItems;
    private readonly Bag? _foeBag;

    // Null keeps the legacy single-creature behaviour (a faint ends the battle) for every direct Battle caller.
    private readonly Party? _playerParty;

    // The Gen 1 participant set a win's XP is divided among (STATE_MODEL.md §2). Reference identity is safe:
    // Creature overrides neither Equals nor GetHashCode.
    private readonly HashSet<Creature> _participants = new();

    private int _turnNumber;
    private bool _ownMemberFainted;

    /// <summary>True on a Roar/Whirlwind flee (wild only) rather than a faint — the run loop advances the
    /// encounter without a win/loss or XP.</summary>
    public bool EndedInFlee { get; private set; }

    /// <summary>True when a ball caught the foe: neither a win nor a loss. See GAME_LOOP.md §2 (Outcome).</summary>
    public bool EndedInCatch { get; private set; }

    /// <summary>True on the player's win, independent of whether the finisher itself survived it (a mutual
    /// KO) — the enemy-faint check runs first. STATE_MODEL.md §2 / TODO_ARCHIVE.md → "Mutual KO ends the run
    /// even with a live bench".</summary>
    public bool PlayerWon { get; private set; }

    private BattleEnding Ending =>
        EndedInFlee ? BattleEnding.Fled
        : EndedInCatch ? BattleEnding.Caught
        : PlayerWon ? BattleEnding.Won
        : BattleEnding.Lost;

    /// <summary>The Pay Day money the player takes home, once the battle is over.</summary>
    public int CoinsPickedUp => _rules.CoinsPickedUp(_coins, Ending, _ownMemberFainted);

    public Battle(
        Creature player,
        Creature enemy,
        ITypeChart typeChart,
        IBattleInput playerInput,
        IBattleInput enemyInput,
        BattleOptions? options = null
    )
    {
        options ??= new BattleOptions();
        PlayerCreature = player;
        EnemyCreature = enemy;
        _typeChart = typeChart;
        _rules = options.Rules ?? Gen1BattleRules.Instance;
        _playerInput = playerInput;
        _enemyInput = enemyInput;
        _movePool = options.MovePool ?? Array.Empty<Attack>();
        _emitter = options.Emitter;
        _rng = options.Rng ?? SystemRandomSource.Instance;
        _playerEntryStatus = options.PlayerEntryStatus;
        _playerBag = options.PlayerBag;
        _escapable = options.Escapable;
        _trainerBattle = options.TrainerBattle;
        _runRules = options.RunRules ?? RunRules.Default;
        _playerParty = options.PlayerParty;
        _foeItems = options.FoeItems;
        _foeBag = options.FoeItems?.NewBag();
    }

    public async Task StartFightAsync()
    {
        PlayerCreature.ResetBattleState();
        EnemyCreature.ResetBattleState();

        _participants.Add(PlayerCreature);
        ApplyEntryStatus(_playerEntryStatus);

        _emitter?.Emit(
            new BattleStarted(
                PlayerCreature.Name,
                PlayerCreature.Id,
                PlayerCreature.SpeciesId,
                EnemyCreature.Name,
                EnemyCreature.Id,
                EnemyCreature.SpeciesId,
                EnemyCreature.Level
            )
        );

        while (PlayerCreature.IsAlive() && EnemyCreature.IsAlive())
        {
            _turnNumber++;

            // A failed item use that spends no turn re-prompts the same turn (GENERATION_SEAMS.md §2).
            IBattleAction playerAction;
            while (true)
            {
                _emitter?.Emit(
                    new TurnStarted(
                        _turnNumber,
                        PlayerCreature.Name,
                        PlayerCreature.Id,
                        PlayerCreature.Attributes.HP,
                        PlayerCreature.Attributes.MaxHP,
                        PlayerCreature.Battle.Status,
                        PlayerCreature.XpThisLevel,
                        PlayerCreature.XpToNextLevel,
                        EnemyCreature.Name,
                        EnemyCreature.Id,
                        EnemyCreature.Attributes.HP,
                        EnemyCreature.Attributes.MaxHP,
                        EnemyCreature.Battle.Status,
                        PlayerCreature
                            .MoveSet.Select(m => new MoveInfo(
                                m.Base.Name ?? "",
                                m.Base.DamageType,
                                m.PowerPointsCurrent,
                                m.Base.PowerPointsMax,
                                // STAB: a damaging move whose type matches the user's current type (mirrors the
                                // DamageCalculator condition). Fixed-damage moves (BaseDamage 0) get no STAB.
                                m.Base.BaseDamage > 0
                                    && (
                                        PlayerCreature.Type1 == m.Base.DamageType
                                        || PlayerCreature.Type2 == m.Base.DamageType
                                    ),
                                // Type effectiveness vs the live enemy, via the active type chart — damaging moves
                                // only (fixed-damage/status moves ignore the chart, so they report neutral 1.0).
                                m.Base.BaseDamage > 0
                                    ? DamageCalculator.GetTypeEffectiveness(
                                        m.Base.DamageType,
                                        EnemyCreature.Type1,
                                        EnemyCreature.Type2,
                                        _typeChart
                                    )
                                    : 1.0,
                                // Raw base power for the menu's strength cue — plain move data (fixed-damage/status
                                // moves have BaseDamage 0, so they carry no power and the UI shows no pill).
                                m.Base.BaseDamage,
                                _rules.MoveSelectable(m, PlayerCreature)
                            ))
                            .ToList(),
                        CanSwitchThisTurn(),
                        FightContinuesLock()
                    )
                );

                playerAction = await BuildPlayerActionAsync();
                if (
                    playerAction is ItemAction item
                    && !_rules.FailedItemUseSpendsTurn
                    && !item.CanUse()
                )
                {
                    _emitter?.Emit(item.Refusal());
                    continue;
                }
                break;
            }
            EndRageUnlessChosen(PlayerCreature, playerAction);
            var trapCountedDown = CountDownTrapOnItemTurn(playerAction);
            bool spentInMenu = playerAction is SwitchAction or ItemAction;
            if (spentInMenu && _rules.MenuActionTiming == MenuActionTiming.BeforeFoeChoice)
                await playerAction.ExecuteAsync();
            if (EnemyCreature.Battle.IsCaught)
                break;
            PokemonAttack? enemyMove = await SelectMoveAsync(
                EnemyCreature,
                PlayerCreature,
                _enemyInput
            );
            if (SelectsMove(EnemyCreature))
                _enemyMoves.Selected = HeldWithoutMenu(EnemyCreature)
                    ? null
                    : enemyMove?.Base ?? EnemyCreature.Struggle;
            if (spentInMenu && _rules.MenuActionTiming == MenuActionTiming.AfterFoeChoice)
                await playerAction.ExecuteAsync();
            if (EnemyCreature.Battle.IsCaught)
                break;
            // Read after the menu action, as in pokered (core.asm:305-322).
            if (SelectsMove(PlayerCreature) && HeldWithoutMenu(PlayerCreature))
                _playerMoves.Selected = null;
            var enemyAction = new AttackAction(
                EnemyCreature,
                PlayerCreature,
                enemyMove,
                _typeChart,
                _rules,
                _emitter,
                _movePool,
                _rng,
                _escapable,
                BattleSide.Opponent,
                _lastDamage,
                _enemyInput,
                _enemyMoves,
                _playerMoves,
                _coins
            );
            var foeItem =
                _rules.TrainerItemTiming == TrainerItemTiming.BeforeAnyMove && !FoeLockedIn()
                    ? await UseFoeItemAsync()
                    : null;
            EndRageUnlessChosen(EnemyCreature, (IBattleAction?)foeItem ?? enemyAction);

            // A turn spent in the menu keeps its slot for the residual alone.
            var playerTurn = (IsPlayer: true, Action: playerAction as AttackAction);
            var enemyTurn = (IsPlayer: false, Action: (AttackAction?)enemyAction);
            bool playerFirst = _rules.PlayerActsFirst(
                SlotOf(PlayerCreature, _playerMoves, spentInMenu),
                SlotOf(EnemyCreature, _enemyMoves, spentInMenu: false),
                _rng
            );
            bool residualPerSlot = _rules.ResidualFollowsOwnAction;

            foreach (
                var (isPlayer, action) in playerFirst
                    ? new[] { playerTurn, enemyTurn }
                    : new[] { enemyTurn, playerTurn }
            )
            {
                if (!isPlayer && _rules.TrainerItemTiming == TrainerItemTiming.InOwnSlot)
                    foeItem = await UseFoeItemAsync();
                if (action is not null && (isPlayer || foeItem is null))
                    await RunSlotAsync(action);
                if (FleeEndsTurn())
                    break;
                if (residualPerSlot && !ResidualAfterSlot(isPlayer))
                    break;
            }

            // A suppression set but never consumed this turn is stale, not a pending block (next turn's move
            // selection overwrites it before it's read again) — must not leak into next turn's CanAct.
            PlayerCreature.Battle.HazeSuppressedStatus = null;
            EnemyCreature.Battle.HazeSuppressedStatus = null;

            // A flinch from the slower attacker was never consumed; GENERATION_SEAMS.md §2 (Rage).
            if (!_rules.FlinchesSurviveTurnEnd(PlayerCreature))
            {
                PlayerCreature.Battle.IsFlinched = false;
                EnemyCreature.Battle.IsFlinched = false;
            }

            if (
                _rules.ReplacementEntry == ReplacementEntry.BeforeTurnEnd
                && !PlayerCreature.IsAlive()
                && EnemyCreature.IsAlive()
                && !EitherFled()
            )
            {
                FaintPlayerCreature();
                if (!await TrySwitchInAsync())
                    break;
            }

            if (!FleeEndsTurn())
            {
                // Runs even on a faint: GEN_DIFFERENCES.md, Status Quirks.
                bool binderActed =
                    foeItem is null || _rules.TrapCountdown != TrapCountdown.BindersTurn;
                if (trapCountedDown != PlayerCreature && binderActed)
                    StatusResolver.TickTurnCounters(PlayerCreature);
                if (trapCountedDown != EnemyCreature)
                    StatusResolver.TickTurnCounters(EnemyCreature);

                // IBattleRules.FaintEndsTurnImmediately — TODO_ARCHIVE.md → "End-of-turn residual … fired even
                // after a same-turn faint" for the incident this guards against.
                if (!residualPerSlot && TurnEndPhaseRuns())
                {
                    StatusResolver.ApplyEndOfTurnDamage(PlayerCreature, _rules, _emitter);
                    StatusResolver.ApplyEndOfTurnDamage(EnemyCreature, _rules, _emitter);
                    StatusResolver.ApplyLeechSeedDrain(
                        PlayerCreature,
                        EnemyCreature,
                        _rules,
                        _emitter
                    );
                    StatusResolver.ApplyLeechSeedDrain(
                        EnemyCreature,
                        PlayerCreature,
                        _rules,
                        _emitter
                    );
                }

                if (TurnEndPhaseRuns())
                {
                    Guards.TickTurnEnd(PlayerCreature.Battle, BattleSide.Player, _rules, _emitter);
                    Guards.TickTurnEnd(EnemyCreature.Battle, BattleSide.Opponent, _rules, _emitter);
                }
            }

            // Snapshot the flee BEFORE the faint branches: a forced switch-in `continue`s past the flee gate
            // below, so without this a foe already scared off (Roar/Whirlwind) would get a free turn against the
            // incoming creature before the gate is finally read. Read here, while it still describes this turn.
            bool fledThisTurn = EitherFled();

            if (!EnemyCreature.IsAlive())
            {
                PlayerWon = true;
                _emitter?.Emit(new CreatureFainted(EnemyCreature.Name, EnemyCreature.Id));
                // A mutual KO: the break below skips the player's own faint branch.
                if (!PlayerCreature.IsAlive())
                    FaintPlayerCreature();
                await AwardExperienceAsync();
                break;
            }
            if (!PlayerCreature.IsAlive())
            {
                FaintPlayerCreature();
                // Not when a side fled this turn — no foe left to send anyone in against, so the flee gate
                // below owns the ending instead.
                if (!fledThisTurn && await TrySwitchInAsync())
                    continue;
                break;
            }

            // A side fled: ends a wild battle; a faint above takes precedence. See GAME_LOOP.md §2 (Outcome).
            if (EitherFled())
            {
                var fled = PlayerCreature.Battle.HasFled ? PlayerCreature : EnemyCreature;
                _emitter?.Emit(
                    new CreatureFled(
                        fled.Name,
                        fled.Id,
                        fled == PlayerCreature,
                        fled.Battle.FledFromMove!
                    )
                );
                EndedInFlee = true;
                break;
            }

            _emitter?.Emit(new TurnEnded());
        }

        if (EnemyCreature.Battle.IsCaught)
        {
            EndedInCatch = true;
            _emitter?.Emit(new CreatureCaught(EnemyCreature.Name, EnemyCreature.Id));
            if (_runRules.CatchPaysXp)
                await AwardExperienceAsync();
        }

        // Mimic and Transform/Conversion all revert when the battle ends (Gen 1 also reverts on
        // switch-out) — undo the transient move-swap and any copied identity so neither leaks into the
        // permanent half (MoveSet, types, stats) of a reused Creature.
        PlayerCreature.RestoreMimickedMoves();
        EnemyCreature.RestoreMimickedMoves();
        PlayerCreature.RestoreOriginalIdentity();
        EnemyCreature.RestoreOriginalIdentity();

        // A flee already announced the end via CreatureFled; the normal win/loss BattleEnded (which the client
        // turns into a "challenger approaches" intermission / game-over) would mis-signal it, so skip it.
        if (!EndedInFlee)
        {
            // Keyed on PlayerWon, NOT on who is still standing: a mutual KO leaves the finisher fainted but is
            // still the player's win, and naming the (also fainted) enemy would tell the client it lost — which
            // is how it decides between the intermission beat and waiting for a game-over.
            var winner = PlayerWon || EndedInCatch ? PlayerCreature : EnemyCreature;
            _emitter?.Emit(new BattleEnded(winner.Name, winner.Id));
        }
    }

    /// <summary>The Gen 1 participant set a win's XP is divided among (STATE_MODEL.md §2), in roster order for
    /// deterministic award events. Can legitimately be empty (a single-creature mutual KO).</summary>
    private List<Creature> LiveParticipants()
    {
        var live = new List<Creature>();
        if (_playerParty is not null)
        {
            foreach (var member in _playerParty.Members)
            {
                if (_participants.Contains(member) && member.IsAlive())
                    live.Add(member);
            }
        }

        // Covers the party-less battle; IsAlive() keeps a mutual KO's fainted finisher excluded.
        if (PlayerCreature.IsAlive() && !live.Contains(PlayerCreature))
            live.Insert(0, PlayerCreature);

        return live;
    }

    /// <summary>Pays the XP for beating or catching the foe, with its level-ups.</summary>
    private async Task AwardExperienceAsync()
    {
        // Gen-exact award per participant, then the roguelite XP curve (GENERATION_SEAMS.md → XP on faint).
        var participants = LiveParticipants();
        double xpMult = _runRules.XpMultiplierForLevel(PlayerCreature.Level);
        int participantShare = ScaleXp(GenAward(participants.Count), xpMult);
        int fullAward = ScaleXp(GenAward(1), xpMult);
        int statExpDivisor = ExperienceFormula.YieldDivisor(_rules.Experience, participants.Count);
        // The bench bonus reaches every living member, fighters on top of their split (STATE_MODEL.md §2).
        bool benchBonusOn = _playerParty is not null && _runRules.BenchXpShare > 0;
        int benchBonus = benchBonusOn ? (int)Math.Floor(fullAward * _runRules.BenchXpShare) : 0;
        int fighterPay = participantShare + benchBonus;

        bool anyLevelled = false; // gates the one PartyUpdated snapshot below

        if (PlayerCreature.IsAlive())
        {
            PlayerCreature.AddExperience(fighterPay);
            _emitter?.Emit(
                new ExperienceGained(PlayerCreature.Name, PlayerCreature.Id, fighterPay)
            );
            // Award Stat-Exp before the level-up so a level gained this battle already reflects it.
            GainFighterStatExp(PlayerCreature, statExpDivisor, benchBonusOn);
            // Revert a Transform/Mimic copy before learning mutates the PERMANENT MoveSet.
            PlayerCreature.RestoreMimickedMoves();
            PlayerCreature.RestoreOriginalIdentity();
            anyLevelled = await RunLevelUpAsync(PlayerCreature, onBench: false);
        }

        anyLevelled |= await PayOtherParticipantsAsync(
            participants,
            fighterPay,
            statExpDivisor,
            benchBonusOn
        );
        if (benchBonusOn)
            anyLevelled |= await ShareExperienceWithBenchAsync(benchBonus);

        // LeveledUp repaints only the nameplate, so any level-up also needs a party snapshot.
        if (anyLevelled && _playerParty is not null)
            _emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(_playerParty)));
    }

    /// <summary>Pays each live participant but the active creature (paid at the award site); STATE_MODEL.md §2.</summary>
    private async Task<bool> PayOtherParticipantsAsync(
        IReadOnlyList<Creature> participants,
        int share,
        int statExpDivisor,
        bool benchBonusOn
    )
    {
        bool anyLevelled = false;
        foreach (var member in participants)
        {
            if (ReferenceEquals(member, PlayerCreature))
                continue;

            if (share > 0)
                member.AddExperience(share);
            _emitter?.Emit(new ExperienceGained(member.Name, member.Id, share, OnBench: true));
            GainFighterStatExp(member, statExpDivisor, benchBonusOn);

            // Its Mimic/Transform identity was already restored by RestoreOutgoing() as it left the field.
            anyLevelled |= await RunLevelUpAsync(member, onBench: true);
        }

        return anyLevelled;
    }

    /// <summary>Pays the bench bonus to each living non-participant; STATE_MODEL.md §2.</summary>
    private async Task<bool> ShareExperienceWithBenchAsync(int share)
    {
        if (_playerParty is null)
            return false;

        bool anyLevelled = false;
        foreach (var member in _playerParty.Members)
        {
            if (_participants.Contains(member) || !member.IsAlive())
                continue;

            // Skipped when share floors to 0 so Stat-Exp-only training stays silent (no "gained 0 EXP" line).
            if (share > 0)
            {
                member.AddExperience(share);
                _emitter?.Emit(new ExperienceGained(member.Name, member.Id, share, OnBench: true));
            }
            member.GainStatExp(EnemyCreature, yieldDivisor: 1);
            anyLevelled |= await RunLevelUpAsync(member, onBench: true);
        }

        return anyLevelled;
    }

    private void GainFighterStatExp(Creature fighter, int statExpDivisor, bool benchBonusOn)
    {
        fighter.GainStatExp(EnemyCreature, statExpDivisor);
        if (benchBonusOn)
            fighter.GainStatExp(EnemyCreature, yieldDivisor: 1);
    }

    private int GenAward(int liveParticipants) =>
        ExperienceFormula.Award(
            _rules.Experience,
            EnemyCreature.SpeciesBaseExperience,
            EnemyCreature.Level,
            _trainerBattle,
            liveParticipants
        );

    private static int ScaleXp(int xp, double multiplier) =>
        multiplier == 1.0
            ? xp
            : Math.Max(0, (int)Math.Round(xp * multiplier, MidpointRounding.AwayFromZero));

    /// <summary>Raises a creature to the level its XP reaches; returns whether it grew. GENERATION_SEAMS.md §2.</summary>
    private async Task<bool> RunLevelUpAsync(Creature creature, bool onBench)
    {
        int oldLevel = creature.Level;
        var before = creature.StatSnapshot();
        while (creature.TryLevelUp()) { }
        if (creature.Level == oldLevel)
            return false;

        var after = creature.StatSnapshot();
        _emitter?.Emit(
            new LeveledUp(
                creature.Name,
                creature.Id,
                creature.Level,
                creature.XpThisLevel,
                creature.XpToNextLevel,
                after,
                after.Minus(before),
                OnBench: onBench
            )
        );

        bool teachSkipped = _runRules.SkippedLevelsTeachMoves || _rules.SkippedLevelsTeachMoves;
        int firstTaught = teachSkipped ? oldLevel + 1 : creature.Level;
        for (int level = firstTaught; level <= creature.Level; level++)
            await MoveLearning.LearnMovesForLevelAsync(creature, level, _emitter, _playerInput);
        return true;
    }

    /// <summary>Resolves which move a combatant uses. Lock-in mechanics (two-turn release, rampage, Bide,
    /// Rage) bypass <see cref="IBattleInput"/> and auto-repeat, checked before
    /// <see cref="Creature.CanSelectAnyMove"/>, so a disabled lock-in move is forced here and stopped by the pre-move
    /// "is disabled!" check. Otherwise the input chooses, checked by
    /// <see cref="Creature.CanSelect"/> (<c>ARCHITECTURE.md</c> §2.4), or <c>null</c> for Struggle.</summary>
    private async Task<PokemonAttack?> SelectMoveAsync(
        Creature attacker,
        Creature defender,
        IBattleInput input
    )
    {
        foreach (var mechanic in LockInMechanics.All)
        {
            if (mechanic.ForcedMove(attacker, _rules) is { } forced)
                return forced;
        }
        if (!attacker.CanSelectAnyMove(_rules))
            return null;

        var chosen = await input.ChooseMoveAsync(
            new TurnContext
            {
                Attacker = attacker,
                Defender = defender,
                TypeChart = _typeChart,
                Rules = _rules,
                TurnNumber = _turnNumber,
            }
        );
        return attacker.CanSelect(chosen, _rules)
            ? chosen
            : attacker.MoveSet.FirstOrDefault(m => attacker.CanSelect(m, _rules));
    }

    /// <summary>Builds the player's action: ITEM/SWITCH/FIGHT, or the forced move when <see cref="IBattleRules.SkipsBattleMenu"/> skips the menu. See GENERATION_SEAMS.md §2.</summary>
    private async Task<IBattleAction> BuildPlayerActionAsync()
    {
        var attacker = PlayerCreature;

        // Struggle is not a lock-in: out of PP the menu still shows (only a FIGHT with nothing selectable Struggles).
        var forced = ForcedPlayerMove();
        if (_rules.SkipsBattleMenu(attacker))
            return NewPlayerAttack(forced ?? RechargePlaceholderMove(attacker));

        var context = new TurnContext
        {
            Attacker = attacker,
            Defender = EnemyCreature,
            TypeChart = _typeChart,
            Rules = _rules,
            TurnNumber = _turnNumber,
        };

        var choice = await _playerInput.ChooseTurnActionAsync(context);
        switch (choice)
        {
            case ItemTurnChoice item when _playerBag is not null:
                return new ItemAction(
                    attacker,
                    item.Item,
                    item.TargetMoveSlot,
                    _playerBag,
                    _rules,
                    EnemyCreature,
                    _emitter,
                    _playerParty,
                    item.TargetPartySlot,
                    _trainerBattle
                );

            case SwitchTurnChoice sw when CanSwitchTo(sw.PartyIndex):
                return new SwitchAction(this, sw.PartyIndex);

            case MoveTurnChoice when forced is not null:
                return NewPlayerAttack(forced);

            case MoveTurnChoice mv when attacker.CanSelect(mv.Move, _rules):
                return PlayerPicksFromMenu(mv.Move);

            default:
                return forced is not null
                    ? NewPlayerAttack(forced)
                    : PlayerPicksFromMenu(
                        attacker.MoveSet.FirstOrDefault(m => attacker.CanSelect(m, _rules))
                    );
        }
    }

    // pokered's move menu writes the selection and loads its data (core.asm:2869, :2901); a lock-in skips it.
    private AttackAction PlayerPicksFromMenu(PokemonAttack? move)
    {
        if (SelectsMove(PlayerCreature) && !HeldWithoutMenu(PlayerCreature))
        {
            _playerMoves.Selected = move?.Base ?? PlayerCreature.Struggle;
            if (move is not null) // Struggle bypasses the menu, so it loads only when it runs
                _playerMoves.Loaded = move.Base;
            else
                _emitter?.Emit(
                    new NoMovesLeft(PlayerCreature.Name, PlayerCreature.Id, _rules.NoMovesLeftLine)
                );
        }
        return NewPlayerAttack(move);
    }

    private bool SelectsMove(Creature creature) => !_rules.SkipsMoveSelection(creature);

    // pokered writes CANNOT_MOVE as the selection: core.asm:316-322, SelectEnemyMove :2951-2955.
    private bool HeldWithoutMenu(Creature creature) =>
        _rules.TrapSkipsMoveMenu && creature.Battle.BindingTurnsRemaining > 0;

    private TurnSlot SlotOf(Creature creature, MoveRecord moves, bool spentInMenu) =>
        new(StatusResolver.EffectiveSpeed(creature, _rules), moves.Selected?.Priority, spentInMenu);

    private PokemonAttack? ForcedPlayerMove() =>
        LockInMechanics
            .All.Select(m => m.ForcedMove(PlayerCreature, _rules))
            .FirstOrDefault(m => m is not null);

    // The recharge check stops the turn before this move is used; it only stands in for the last move used.
    private PokemonAttack? RechargePlaceholderMove(Creature attacker) =>
        attacker.MoveSet.FirstOrDefault(m => m.Base == attacker.Battle.LastMoveUsed)
        ?? attacker.MoveSet.FirstOrDefault(m => attacker.CanSelect(m, _rules));

    // The victim whose trap this turn's tick already counted down, or null.
    private Creature? CountDownTrapOnItemTurn(IBattleAction playerAction)
    {
        if (_rules.TrapCountdown != TrapCountdown.BindersTurn)
            return null;
        if (playerAction is not ItemAction item || !item.CanUse())
            return null;
        if (PlayerCreature.Battle.BindingTarget is not { Battle.BindingTurnsRemaining: > 0 } victim)
            return null;
        StatusResolver.TickTurnCounters(victim);
        return victim;
    }

    private bool FoeLockedIn() =>
        EnemyCreature.Battle.IsRecharging
        || LockInMechanics.All.Any(m => m.IsLockedIn(EnemyCreature, _rules));

    /// <summary>Uses the foe's first item that is due and works, or returns null. A chance is rolled only for such an item.</summary>
    private async Task<ItemAction?> UseFoeItemAsync()
    {
        if (_foeItems is null || !EnemyCreature.IsAlive() || !PlayerCreature.IsAlive())
            return null;
        foreach (var (rule, item) in _foeItems.Items)
        {
            var use = new ItemAction(
                EnemyCreature,
                item,
                targetMoveSlot: null,
                _foeBag!,
                _rules,
                PlayerCreature,
                _emitter,
                trainerName: _foeItems.TrainerName
            );
            if (!rule.Trigger.IsMet(EnemyCreature) || !use.CanUse())
                continue;
            if (rule.ChancePercent < 100 && _rng.Next(100) >= rule.ChancePercent)
                continue;
            await use.ExecuteAsync();
            return use;
        }
        return null;
    }

    // Under RageLock.WhileChosen any action but Rage ends Rage as it is chosen; GENERATION_SEAMS.md §2 (Rage).
    private void EndRageUnlessChosen(Creature creature, IBattleAction action)
    {
        if (_rules.RageLock != RageLock.WhileChosen || !creature.Battle.IsRaging)
            return;
        if (action is AttackAction { SelectedMove.Base.Effect: MoveEffect.Rage })
            return;
        creature.Battle.IsRaging = false;
        creature.Battle.RageMove = null;
    }

    private bool FightContinuesLock() =>
        !_rules.SkipsBattleMenu(PlayerCreature) && ForcedPlayerMove() is not null;

    /// <summary>Legal to switch to <paramref name="index"/> this turn: a party is wired, the rules don't hold a
    /// trapped creature in place, and the target is in range, alive, and not already active.</summary>
    private bool CanSwitchTo(int index) =>
        _playerParty is not null
        && (!_rules.TrapBlocksSwitch || PlayerCreature.Battle.BindingTurnsRemaining == 0)
        && index >= 0
        && index < _playerParty.Count
        && index != _playerParty.LeadIndex
        && _playerParty.Members[index].IsAlive();

    /// <summary>Projected onto <see cref="TurnStarted"/> so the client can grey the SWITCH button proactively —
    /// independent of PP (Gen 1 allows switching with no usable move).</summary>
    private bool CanSwitchThisTurn()
    {
        if (_playerParty is null)
            return false;
        // Same predicate the menu bypass uses, so the two can't drift apart and advertise a switch the server
        // then refuses.
        if (_rules.SkipsBattleMenu(PlayerCreature))
            return false;
        for (int i = 0; i < _playerParty.Count; i++)
            if (CanSwitchTo(i))
                return true;
        return false;
    }

    private AttackAction NewPlayerAttack(PokemonAttack? move) =>
        new(
            PlayerCreature,
            EnemyCreature,
            move,
            _typeChart,
            _rules,
            _emitter,
            _movePool,
            _rng,
            _escapable,
            BattleSide.Player,
            _lastDamage,
            _playerInput,
            _playerMoves,
            _enemyMoves,
            _coins
        );

    /// <summary>The forced faint-switch: asks the player which live bench member to send in; false (the battle is lost) when there's none.</summary>
    private async Task<bool> TrySwitchInAsync()
    {
        if (_playerParty is null || FirstLiveMemberIndex() < 0)
            return false;

        // No capture here: FaintPlayerCreature has already applied FaintClearsStatus.
        RestoreOutgoing();

        _emitter?.Emit(
            new SwitchInOffered(
                PartyProjection.Snapshot(_playerParty),
                PlayerCreature.Name,
                PlayerCreature.Id
            )
        );
        int index = await _playerInput.ChooseSwitchInAsync(new SwitchInContext(_playerParty));
        // Never send in a fainted/out-of-range creature — the rule lives on Party so this and the run loop's
        // post-mutual-KO promotion can't drift apart.
        BringInMember(_playerParty.CorrectSwitchInPick(index));
        return true;
    }

    /// <summary>The voluntary in-battle switch. Unlike the forced path the outgoing creature is still alive, so
    /// its major status is captured onto its own <see cref="Creature.CarriedStatus"/> first (Gen 1 keeps status
    /// through a switch-out). Called from <see cref="SwitchAction"/> once validated by <see cref="CanSwitchTo"/>.
    /// </summary>
    internal void PerformVoluntarySwitch(int index)
    {
        PlayerCreature.CarriedStatus = CarriedStatus.Capture(_rules, PlayerCreature);
        RestoreOutgoing();
        BringInMember(index);
    }

    /// <summary>The outgoing creature leaves the field: undo any Mimic/Transform it copied this battle so a
    /// transformed creature can't leak its copied moveset/stats onto the bench (the end-of-battle restore only
    /// reaches whichever creature is active then). Shared by the forced and voluntary switch-out paths.</summary>
    private void RestoreOutgoing()
    {
        PlayerCreature.RestoreMimickedMoves();
        PlayerCreature.RestoreOriginalIdentity();
    }

    /// <summary>Brings the party member at <paramref name="index"/> onto the field — the shared tail of both
    /// switch paths. Resets volatiles, re-applies its OWN carried status (no status leaks from the creature that
    /// left), keeps the side's Substitute byte and side-held guards (STATE_MODEL.md), and records participation.</summary>
    private void BringInMember(int index)
    {
        var outgoing = PlayerCreature.Battle;
        int substituteRemnant = outgoing.SubstituteRemnant;
        if (_rules.ReplacementEndsTrap)
        {
            StatusResolver.ReleaseTrap(PlayerCreature);
            if (EnemyCreature.Battle.BindingTarget == PlayerCreature)
                StatusResolver.ReleaseTrap(EnemyCreature);
        }
        _playerParty!.SetLead(index);
        PlayerCreature = _playerParty.Lead;
        PlayerCreature.ResetBattleState();
        if (_rules.SendOutClearsBothLastMoves)
            EnemyCreature.Battle.LastMoveUsed = null;
        PlayerCreature.Battle.SubstituteRemnant = substituteRemnant;
        Guards.CarryAcrossSwitch(outgoing, PlayerCreature.Battle, _rules);
        ApplyEntryStatus(PlayerCreature.CarriedStatus);
        _participants.Add(PlayerCreature);

        _emitter?.Emit(
            new CreatureSwitchedIn(
                PlayerCreature.Name,
                PlayerCreature.Id,
                PlayerCreature.SpeciesId,
                PlayerCreature.Level,
                PlayerCreature.Attributes.HP,
                PlayerCreature.Attributes.MaxHP,
                PlayerCreature.Battle.Status
            )
        );
        _emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(_playerParty)));
    }

    /// <summary>
    /// Applies a creature's carried out-of-battle major status as it takes the field, on top of the freshly
    /// reset <see cref="BattleState"/>. The single rule for both entry points — the battle's opening lead
    /// (from the ctor's carried status) and a forced faint-switch send-in (from the incoming member's own
    /// <see cref="Creature.CarriedStatus"/>) — so the two can never drift apart. Only the major status and its
    /// sleep counter cross; volatiles are deliberately left cleared (Gen 1).
    /// </summary>
    private void ApplyEntryStatus(CarriedStatus? carried)
    {
        if (carried is { Status: not StatusCondition.None } entry)
        {
            PlayerCreature.Battle.Status = entry.Status;
            PlayerCreature.Battle.SleepTurns = entry.SleepTurns;
        }
    }

    private void FaintPlayerCreature()
    {
        _ownMemberFainted = true;
        if (_rules.FaintClearsStatus)
            PlayerCreature.ClearMajorStatus();
        _emitter?.Emit(new CreatureFainted(PlayerCreature.Name, PlayerCreature.Id));
    }

    private int FirstLiveMemberIndex() => _playerParty?.FirstLiveIndex() ?? -1;

    // Read after each step, so a residual faint stops the later steps too.
    private bool TurnEndPhaseRuns() =>
        !_rules.FaintEndsTurnImmediately || (PlayerCreature.IsAlive() && EnemyCreature.IsAlive());

    private bool EitherFled() => PlayerCreature.Battle.HasFled || EnemyCreature.Battle.HasFled;

    private bool FleeEndsTurn() => _rules.FleeEndsTurnImmediately && EitherFled();

    private async Task RunSlotAsync(AttackAction attack)
    {
        if (!attack.Source.IsAlive() || !attack.Target.IsAlive())
            return;
        if (
            StatusResolver.CanAct(
                attack.Source,
                _rules,
                _emitter,
                _rng,
                attack.Target,
                attack.SelectedMove,
                _lastDamage
            )
        )
            await attack.ExecuteAsync();
    }

    // False ends the turn: a faint jumps straight to the faint handling (GEN_DIFFERENCES.md, Status Quirks).
    private bool ResidualAfterSlot(bool playerSide)
    {
        var (creature, foe) = playerSide
            ? (PlayerCreature, EnemyCreature)
            : (EnemyCreature, PlayerCreature);
        if (!foe.IsAlive())
            return false;
        StatusResolver.ApplyResidual(creature, foe, _rules, _emitter);
        return creature.IsAlive();
    }
}
