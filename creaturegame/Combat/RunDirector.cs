using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>Drives a run as a logic-sequenced chain of events — the target abstraction in
/// <c>GAME_LOOP.md §3/§4</c>: <see cref="ChooseNextEvent"/> picks the next <see cref="IRunEvent"/> purely
/// from <see cref="RunState"/>, the event resolves to an <see cref="Outcome"/>, and the outcome feeds back
/// into run state. Core stays generation/data-agnostic via injected seams (<paramref name="enemySupplier"/>,
/// <see cref="RunDirectorOptions"/>); omitting options entirely runs the legacy endless chain.</summary>
public sealed class RunDirector
{
    private readonly RunState _state;
    private readonly IBattleEventEmitter? _emitter;
    private readonly IBattleInput _playerInput;
    private readonly IRandomSource? _rng;
    private readonly Func<Creature, EvolutionContext, Task<EvolutionOutcome?>>? _checkEvolution;
    private readonly int _healEveryNBattles;
    private readonly int _minEventsPerBiome;
    private readonly int _maxEventsPerBiome;
    private readonly bool _biomeModeActive;
    private readonly IReadOnlyList<BiomeDefinition> _playableBiomes;
    private readonly IReadOnlyList<RunCourse> _courses;
    private readonly Wallet? _wallet;
    private readonly TrainerRoster? _trainers;
    private readonly int _minShopBudget;
    private readonly Func<int, IRandomSource, IReadOnlyList<RunNodeKind>> _nodePlanFactory;
    private readonly IRunEvent _battleEvent;
    private readonly IRunEvent _eliteEvent;
    private readonly IRunEvent _bossEvent;
    private readonly IRunEvent _gymEvent;
    private readonly IRunEvent _finalBossEvent;
    private readonly IRunEvent _recoveryEvent;
    private readonly IReadOnlyList<IRunEvent> _biomeChoiceEvents;
    private readonly IRunEvent _storageEvent;
    private readonly IRunEvent _leadChoiceEvent;
    private readonly IRunEvent _shopEvent;
    private readonly IRunEvent _treasureEvent;
    private readonly IRunEvent _mysteryEvent;

    public RunDirector(
        Creature player,
        Func<Creature, int, BiomeDefinition?, EncounterTier, Task<Creature>> enemySupplier,
        ITypeChart typeChart,
        IBattleInput playerInput,
        IBattleInput enemyInput,
        IReadOnlyList<Attack> movePool,
        RunDirectorOptions? options = null
    )
    {
        // Every knob and injected policy supplier lives on the options record; omitting it is the legacy endless
        // chain. See RunDirectorOptions for what each one means and what its absence implies.
        var o = options ?? new RunDirectorOptions();

        _state = new RunState(o.Party ?? new Party(player), o.Pc);
        _emitter = o.Emitter;
        _playerInput = playerInput;
        _rng = o.Rng;
        _checkEvolution = o.CheckEvolution;
        _healEveryNBattles = o.HealEveryNBattles;
        // Each biome's route is a randomised length in [min, max] nodes, rolled per biome when the biome is
        // entered (see Apply) — so biomes vary in size and a longer one has more room for impactful nodes
        // (ENCOUNTER_DESIGN.md §7). Clamped so the range is always valid (≥1 node, max ≥ min) however configured.
        _minEventsPerBiome = Math.Max(1, o.MinEventsPerBiome);
        _maxEventsPerBiome = Math.Max(_minEventsPerBiome, o.MaxEventsPerBiome);
        _nodePlanFactory = o.NodePlanFactory ?? DefaultNodePlan;
        // Biome mode kicks in only when the composition layer supplies a non-empty playable set; otherwise the
        // director runs the legacy endless chain (no route choices), so tests/uses without biomes are unchanged.
        _courses = o.Courses;
        _biomeModeActive = _courses.Count > 0 || o.PlayableBiomes is { Count: > 0 };
        _playableBiomes = o.PlayableBiomes ?? [];
        _wallet = o.Wallet;
        _trainers = o.Trainers;
        _minShopBudget = Math.Max(0, o.MinShopBudget);

        var rewardSupplier = o.RewardSupplier ?? ((_, _) => RewardChoice.None);
        var shopSupplier = o.ShopSupplier ?? ((_, _) => ShopOffer.None);

        // The three battle nodes differ only by the EncounterTier they hand the supplier (which the web layer
        // maps to an IEnemyArchetype): WildBattle ≈ today's Medium, Elite/Boss climb. Same collaborators
        // otherwise. Elite/Boss also emit a node banner before the fight.
        // Every creature that enters the run — foe, drafted, boss-caught — is identified here, at the one point
        // all the suppliers pass through, so the DB-backed factory stays run-agnostic (Creature Identity,
        // ARCHITECTURE.md §2.2). The starter/party were identified when RunState was built above.
        var ids = _state.Ids;
        Func<
            Creature,
            int,
            BiomeDefinition?,
            EncounterTier,
            Task<Creature>
        > identifiedEnemySupplier = async (p, depth, biome, tier) =>
            ids.Assign(await enemySupplier(p, depth, biome, tier));
        var draftSupplier = o.DraftSupplier is { } draft
            ? async (DraftContext ctx, IRandomSource rng) => Identified(ids, await draft(ctx, rng))
            : (Func<DraftContext, IRandomSource, Task<Creature?>>?)null;
        var bossCatchSupplier = o.BossCatchSupplier is { } bossCatch
            ? async (BossCatchContext ctx, IRandomSource rng) =>
                Identified(ids, await bossCatch(ctx, rng))
            : (Func<BossCatchContext, IRandomSource, Task<Creature?>>?)null;
        var caughtFoeSupplier = o.CaughtFoeSupplier is { } caughtFoe
            ? async (Creature foe, IRandomSource rng) => Identified(ids, await caughtFoe(foe, rng))
            : (Func<Creature, IRandomSource, Task<Creature?>>?)null;

        Task<RewardChoice> OrdinaryReward(Creature foe, RewardContext ctx, IRandomSource rng) =>
            Task.FromResult(rewardSupplier(ctx, rng));

        async Task<RewardChoice> GymReward(Creature leader, RewardContext ctx, IRandomSource rng)
        {
            if (o.GymRewardSupplier is not { } gymReward || _state.CurrentBiome is not { } gym)
                return RewardChoice.None;
            var choice = await gymReward(new GymRewardContext(gym, leader, ctx), rng);
            foreach (var joining in choice.Options.OfType<CreatureRewardOption>())
                ids.Assign(joining.Creature);
            return choice;
        }

        TrainerClass? TrainerHere(EncounterTier tier) =>
            tier == EncounterTier.Boss ? _state.Boss?.Class
            : _trainers is { } roster && _state.CurrentBiome is { } place
                ? TrainerPicker.Elite(
                    roster,
                    place,
                    _state.BiomeNodePlan,
                    stop: _state.EventsInCurrentBiome + 1
                )
            : null;

        Func<TrainerClass, int, int>? prize =
            o.Trainers is { } cast && o.MoneyToGold is { } toGold
                ? (trainer, lastLevel) => toGold(cast.PrizeMoney(trainer, lastLevel))
                : null;

        BattleRunEvent Battle(
            EncounterTier tier,
            Func<Creature, RewardContext, IRandomSource, Task<RewardChoice>> reward,
            bool bossMayJoin = true,
            Func<BiomeDefinition, TrainerItemStock?>? foeItems = null,
            Func<string?>? badge = null
        ) =>
            new(
                identifiedEnemySupplier,
                tier,
                typeChart,
                enemyInput,
                movePool,
                o.Rules,
                o.PlayerBag,
                o.Wallet,
                reward,
                o.RunRules,
                draftSupplier,
                bossMayJoin ? bossCatchSupplier : null,
                caughtFoeSupplier,
                foeItems,
                badge,
                () => TrainerHere(tier),
                prize,
                o.MoneyToGold
            );
        _battleEvent = Battle(EncounterTier.Normal, OrdinaryReward);
        _eliteEvent = Battle(EncounterTier.Elite, OrdinaryReward);
        _bossEvent = Battle(EncounterTier.Boss, OrdinaryReward);
        _gymEvent = Battle(
            EncounterTier.Boss,
            GymReward,
            bossMayJoin: false,
            foeItems: o.GymItemSupplier,
            badge: () => Course?.BadgeId
        );
        _finalBossEvent = Battle(
            EncounterTier.Boss,
            (_, _, _) => Task.FromResult(RewardChoice.None),
            bossMayJoin: false,
            foeItems: o.GymItemSupplier,
            badge: () => Course?.BadgeId
        );

        _recoveryEvent = new RecoveryRunEvent();
        BiomeChoiceEvent RouteChoice(
            IReadOnlyList<BiomeDefinition> places,
            IReadOnlyList<BiomeDefinition>? opening
        ) => new(places, o.BiomeOptionCount, typeChart, opening);
        _biomeChoiceEvents =
            _courses.Count == 0
                ? [RouteChoice(_playableBiomes, opening: null)]
                : [.. _courses.Select(c => RouteChoice(c.Stops, c.Opening))];
        _storageEvent = new StorageRunEvent();
        _leadChoiceEvent = new LeadChoiceEvent();

        // Interaction nodes (ENCOUNTER_DESIGN.md §5): Shop rolls run-scaled stock and runs a spend-gold buy
        // loop against the wallet/bag; Treasure/Mystery roll and apply a reward. All three block on the player's
        // choices (buy/leave, reward pick) so the client raises a modal.
        _shopEvent = new ShopRunEvent(o.Wallet, o.PlayerBag, shopSupplier);
        _treasureEvent = new RewardRunEvent(
            RunNodeKind.Treasure,
            o.Wallet,
            o.PlayerBag,
            rewardSupplier
        );
        _mysteryEvent = new RewardRunEvent(
            RunNodeKind.Mystery,
            o.Wallet,
            o.PlayerBag,
            rewardSupplier
        );
    }

    // A supplier may decline (null) — pass that through untouched.
    private static Creature? Identified(CreatureIdSource ids, Creature? creature) =>
        creature is null ? null : ids.Assign(creature);

    /// <summary>The live run state — exposed <c>internal</c> as a test seam so a test can assert run-state
    /// invariants (e.g. the fought-only pool accumulating per biome and resetting on a biome change) after a
    /// controlled run. Not part of the public surface; production code never reads it from outside.</summary>
    internal RunState State => _state;

    /// <summary>Convenience forwarding to <see cref="RunState.IslandLayout"/> (the actual owner — see its own
    /// doc for why it lives there and not here) — exposed <c>internal</c> as a test seam, like <see cref="State"/>.
    /// </summary>
    internal IslandLayout? IslandLayout => _state.IslandLayout;

    public async Task RunAsync()
    {
        var ctx = new RunContext(_state, _emitter, _playerInput, _rng, _checkEvolution);

        if (_biomeModeActive)
            RevealMap();

        while (_state.Player.IsAlive() && !_state.LastCourseBeaten)
        {
            var next = ChooseNextEvent(_state);
            var outcome = await next.RunAsync(ctx);
            Apply(_state, outcome);
        }

        _emitter?.Emit(
            new RunEnded(
                _state.BattlesWon,
                _state.Player.Level,
                _state.Player.Name,
                _state.Player.Id,
                _state.LastCourseBeaten ? Course?.FinalBossName : null
            )
        );
    }

    private RunCourse? Course => _courses.ElementAtOrDefault(_state.CourseIndex);

    private bool OnLastCourse => _state.CourseIndex == _courses.Count - 1;

    // One layout per map: rolling a second would shift every later draw.
    private void RevealMap()
    {
        _state.IslandLayout =
            Course?.Layout
            ?? IslandLayoutGenerator.Generate(_playableBiomes, _rng ?? SystemRandomSource.Instance);
        _emitter?.Emit(BuildRegionMap());
    }

    private void StartNextCourse()
    {
        _state.CourseIndex++;
        _state.CurrentBiome = null;
        RevealMap();
    }

    /// <summary>
    /// The single decider of sequence — pure over run state (<c>GAME_LOOP.md §3/§4</c>). In biome mode: chart a
    /// route at the start of each biome, run that biome's encounters, then a Poké Center caps it before the next
    /// choice. Legacy (no biomes): a Poké Center after every Nth win, otherwise the next encounter. Future node
    /// kinds branch here; the loop body never reads run structure.
    /// </summary>
    private IRunEvent ChooseNextEvent(RunState s)
    {
        if (_biomeModeActive)
        {
            if (s.NeedsBiomeChoice)
            {
                // Between-biome lead choice (Stage 1d): a one-shot prompt owed at this boundary, ahead of the
                // route choice, when the party has more than one creature. Gated so it fires exactly once (the
                // event clears LeadChoicePending via its outcome). A lone-starter party never sees it.
                if (s.LeadChoicePending && s.Party.Count > 1)
                    return _leadChoiceEvent;
                return _biomeChoiceEvents[s.CourseIndex]; // run start / post-Center: pick the next biome
            }
            if (s.EventsInCurrentBiome >= s.BiomeNodePlan.Count)
                return OwesPcVisit(s) ? _storageEvent : _recoveryEvent; // nodes cleared → the Poké Center cap
            return EventForNode(s.BiomeNodePlan[s.EventsInCurrentBiome]); // the planned node
        }

        return _healEveryNBattles > 0 && s.BattlesWon / _healEveryNBattles > s.RecoveriesDone
            ? _recoveryEvent
            : _battleEvent;
    }

    // The event that runs one planned node kind. The three battle tiers and three interaction bones drop in
    // here; the loop body never branches on node kind (GAME_LOOP.md §3).
    private IRunEvent EventForNode(RunNodeKind kind) =>
        kind switch
        {
            RunNodeKind.WildBattle => _battleEvent,
            RunNodeKind.EliteBattle => _eliteEvent,
            RunNodeKind.BossBattle => !AtCourseEnd(_state) ? _bossEvent
            : OnLastCourse ? _finalBossEvent
            : _gymEvent,
            RunNodeKind.Shop => _shopEvent,
            RunNodeKind.Treasure => _treasureEvent,
            RunNodeKind.Mystery => _mysteryEvent,
            // Every kind has an explicit arm; throw rather than silently route a future unmapped kind to a
            // wild battle (which would mask the missing arm). Caught at the first test run.
            _ => throw new InvalidOperationException($"No run event mapped for RunNodeKind {kind}"),
        };

    private bool OwesPcVisit(RunState s) =>
        !s.StorageVisited && !s.Storage.IsEmpty && !(AtCourseEnd(s) && OnLastCourse);

    private bool AtCourseEnd(RunState s) =>
        Course is { } course && s.CurrentBiome?.Id == course.Final.Id;

    private IReadOnlyList<RunNodeKind> RollNodePlan()
    {
        var planRng = _rng ?? SystemRandomSource.Instance;
        int length = planRng.Next(_minEventsPerBiome, _maxEventsPerBiome + 1); // +1 → max inclusive
        return GateShopsByBudget(_nodePlanFactory(length, planRng));
    }

    // Folds an outcome back into run state, the only channel from a (player-influenced) outcome to future
    // sequencing. A battle event already advanced BattlesWon / CarriedStatus itself, and a loss is read by the
    // while-loop's IsAlive() guard — so this records the route choice, the per-biome progress, and the recovery
    // milestone / biome boundary.
    private void Apply(RunState s, Outcome outcome)
    {
        switch (outcome)
        {
            case BiomeChoiceOutcome biome:
                s.CurrentBiome = biome.Chosen;
                s.EventsInCurrentBiome = 0;
                // A fresh biome starts with an empty fought-only pool — the themed draft only ever offers
                // species faced in the biome you're currently in (ENCOUNTER_DESIGN.md §4).
                s.FoughtSpeciesInBiome.Clear();
                s.BiomeNodePlan = AtCourseEnd(s) ? [RunNodeKind.BossBattle] : RollNodePlan();
                s.NeedsBiomeChoice = false;
                s.Boss = _trainers is { } roster
                    ? TrainerPicker.Boss(roster, biome.Chosen, s.BiomeNodePlan, Course)
                    : null;
                // Reveal the rolled ladder so the encounter map can draw this biome's nodes ahead of time. Pure
                // presentation — the plan is already fixed for the biome, so emitting it changes no sequencing.
                _emitter?.Emit(
                    new BiomeNodePlanRevealed(
                        s.BiomeNodePlan.Select(k => k.ToString()).ToList(),
                        s.Boss is { } boss
                            ? new RouteBoss(boss.Name, boss.Class.Id, boss.IsLeader)
                            : null
                    )
                );
                break;
            case BattleOutcome { Won: true }:
                s.RunDepth++; // progression depth (= BattlesWon in legacy; biome mode adds interaction nodes too)
                if (_biomeModeActive)
                    s.EventsInCurrentBiome++; // node resolved → advance the biome (Poké Center caps the plan)
                break;
            case NodeVisitedOutcome:
                if (_biomeModeActive)
                {
                    s.RunDepth++; // an interaction node consumes a biome slot AND advances the depth axis
                    s.EventsInCurrentBiome++;
                }
                break;
            case FledOutcome or CaughtOutcome:
                // The node is consumed but it is not a win (GAME_LOOP.md §2, Outcome).
                s.RunDepth++;
                if (_biomeModeActive)
                    s.EventsInCurrentBiome++;
                break;
            case RecoveryOutcome:
                s.RecoveriesDone++; // legacy milestone bookkeeping
                s.LastCourseBeaten = AtCourseEnd(s) && OnLastCourse;
                if (_biomeModeActive)
                {
                    // Biome done; keep CurrentBiome so its neighbours are the next options, then re-choose.
                    s.NeedsBiomeChoice = true;
                    s.StorageVisited = false;
                    // Owe a between-biome lead choice before that route choice iff the party has grown past the
                    // lone starter (Stage 1d). The PC came before the heal, so this is the boundary's final roster.
                    s.LeadChoicePending = s.Party.Count > 1;
                }
                break;
            case StorageClosedOutcome:
                s.StorageVisited = true;
                break;
            case LeadChoiceOutcome:
                // The lead reassignment (if any) was applied inside the event; just clear the gate so the next
                // event is the route choice.
                s.LeadChoicePending = false;
                break;
        }

        if (AtCourseEnd(s) && s.NeedsBiomeChoice && !s.LeadChoicePending && !s.LastCourseBeaten)
            StartNextCourse();
    }

    // Projects the playable biome subset onto the Town Map grid the client draws: each biome with its type theme,
    // the ids of its neighbours that are *also* in the playable subset (the graph edges), and its cell from the
    // procedurally-generated RunState.IslandLayout (Stage 4c step 2) — never the old authored
    // BiomeDefinition.MapX/MapY. Filtering neighbours to the subset means the client never gets an edge to a
    // biome it wasn't sent. Only called from RevealMap, immediately after _state.IslandLayout is
    // computed, so it is always set (never recomputed here — that would draw a second, different layout from the
    // same rng).
    private RegionMapRevealed BuildRegionMap()
    {
        var layout = _state.IslandLayout!;
        var places = Course?.Stops ?? _playableBiomes;
        var playableIds = places.Select(b => b.Id).ToHashSet();
        return new RegionMapRevealed(
            layout.Width,
            layout.Height,
            places
                .Select(b =>
                {
                    var pos = layout.Positions[b.Id];
                    return new RegionMapBiome(
                        b.Id,
                        b.Name,
                        b.Types,
                        b.Neighbours.Where(playableIds.Contains).ToList(),
                        pos.X,
                        pos.Y,
                        b.Id == Course?.Final.Id ? Course.FinalBossName : null
                    );
                })
                .ToList(),
            layout.Routes,
            Course?.LandName
        );
    }

    // A Shop is a dead node when the player can't afford anything, so a biome only keeps its Shop slots if the
    // wallet clears the minimum stock price at biome entry (the moment the route is fixed — the player's
    // "encounters possible" are decided then). Below budget, swap this biome's Shop slots for wild battles. The
    // node-plan roll's RNG draw already happened, so only the node *kind* changes — the run's seeded stream (and
    // the rest of the plan) is untouched. A no-op when unconfigured (_minShopBudget 0) or the wallet clears it.
    private IReadOnlyList<RunNodeKind> GateShopsByBudget(IReadOnlyList<RunNodeKind> plan)
    {
        if (_minShopBudget <= 0 || (_wallet?.Balance ?? 0) >= _minShopBudget)
            return plan;
        if (!plan.Contains(RunNodeKind.Shop))
            return plan;
        return plan.Select(k => k == RunNodeKind.Shop ? RunNodeKind.WildBattle : k).ToList();
    }

    /// <summary>
    /// The default biome route layout: <paramref name="length"/> nodes, the first always a plain wild battle
    /// (a soft opening — never an Elite or an interaction node) and the last always the Boss (the themed apex —
    /// <c>ENCOUNTER_DESIGN.md §4</c>), each remaining interior slot rolled independently from the weighted table
    /// in <see cref="PickInteriorNode"/> (battle-heavy, with elites the step-up and the no-op feature bones rare).
    /// Seeded on <paramref name="rng"/> → reproducible. Public + injectable via the director's
    /// <c>nodePlanFactory</c> so a run can supply a different layout without touching the director.
    /// </summary>
    public static IReadOnlyList<RunNodeKind> DefaultNodePlan(int length, IRandomSource rng)
    {
        if (length <= 1)
            return [RunNodeKind.BossBattle];

        var plan = new RunNodeKind[length];
        plan[0] = RunNodeKind.WildBattle; // opening node is always a soft wild battle (ENCOUNTER_DESIGN.md §7)
        for (int i = 1; i < length - 1; i++)
            plan[i] = PickInteriorNode(rng);
        plan[length - 1] = RunNodeKind.BossBattle;
        return plan;
    }

    // Interior-node weights (sum 100), independent roll per slot — battle-heavy tuning, ENCOUNTER_DESIGN.md §7.
    private static RunNodeKind PickInteriorNode(IRandomSource rng) =>
        rng.Next(100) switch
        {
            < 70 => RunNodeKind.WildBattle, // 70
            < 88 => RunNodeKind.EliteBattle, // 18
            < 94 => RunNodeKind.Treasure, // 6
            < 98 => RunNodeKind.Shop, // 4
            _ => RunNodeKind.Mystery, // 2
        };
}
