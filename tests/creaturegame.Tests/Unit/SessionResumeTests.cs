using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Unit;

/// <summary>
/// The lightweight `gameId`-persistence resume feature (ARCHITECTURE.md §2.7 — Session Resume). Everything
/// durable resume needs on the server side is already shipped (the reconnect grace); two real server-side gaps
/// this feature surfaced are pinned here. First: <see cref="GameSessionManager.AttachConnection"/> used to
/// silently no-op for an unknown/expired <c>gameId</c> — the SignalR connection still succeeded, so a client
/// resuming a dead session hung on "Connecting…" forever with no error. <c>AttachConnection</c> now reports
/// whether it actually attached, and <c>BattleHub</c> rejects the connection when it didn't. Second: a
/// reconnect that follows a full SPA remount (a refresh) restarts the client's React state at `initialState`,
/// with no live event queued to move it out of "Connecting…" — <see cref="SignalRBattleEventEmitter"/> now
/// caches the state-establishing events as they pass through and replays them via
/// <see cref="GameSessionManager.ReEstablishClient"/> on reconnect. The frontend fallback/Continue-button
/// plumbing is Vitest-covered client-side.
/// </summary>
public class SessionResumeTests
{
    private static Creature Player() => new("TESTMON");

    [Fact]
    public void AttachConnection_ReturnsFalse_ForAnUnknownGameId()
    {
        // Never reaches the hub or the DB on this path (both early-returns happen before either is touched),
        // so both dependencies are safe to leave unusable here.
        var manager = new GameSessionManager(hubContext: null!, NoDbEncounterFactory.Create());

        Assert.False(manager.AttachConnection("no-such-game", "conn-1"));
    }

    [Fact]
    public void AttachConnection_ReturnsTrue_OnAGenuineFirstAttach_AndOnTheReconnectThatFollows()
    {
        // A deterministic (gated) factory, not NoDbEncounterFactory: the spawned run task's own fault-and-remove
        // races an assertion that needs the battle to still be in the active set for the reconnect leg below.
        var hub = new RecordingHubContext();
        using var dbGate = new ManualResetEventSlim(initialState: false);
        var manager = new GameSessionManager(hub, BlockedEncounterFactory.Create(dbGate));
        string gameId = manager.RegisterSession(
            Player(),
            [],
            new Bag(),
            new Wallet(),
            [],
            new SeededRandomSource(1),
            [],
            Difficulty.Normal,
            Generation.One,
            GameMode.Sandbox,
            new Dictionary<int, IReadOnlyList<int>>(),
            [],
            TestOverview.Context
        );

        try
        {
            Assert.True(manager.AttachConnection(gameId, "conn-1")); // first attach: claims the pending session
            Assert.True(manager.AttachConnection(gameId, "conn-2")); // reconnect: rebinds the still-active battle
        }
        finally
        {
            dbGate.Set(); // let the parked run task die through its normal failure path
        }
    }

    [Fact]
    public void AttachConnection_ASetupThrow_LeavesNoActiveSessionBehind()
    {
        // A null hub makes the first-attach presentation emit throw mid-setup.
        var manager = new GameSessionManager(hubContext: null!, NoDbEncounterFactory.Create());
        string gameId = manager.RegisterSession(
            Player(),
            [],
            new Bag(),
            new Wallet(),
            [],
            new SeededRandomSource(1),
            [],
            Difficulty.Normal,
            Generation.One,
            GameMode.Sandbox,
            new Dictionary<int, IReadOnlyList<int>>(),
            [],
            TestOverview.Context
        );

        Assert.ThrowsAny<Exception>(() => manager.AttachConnection(gameId, "conn-1"));

        Assert.Null(manager.GetPlayerCreature(gameId));
        Assert.False(manager.AttachConnection(gameId, "conn-2"));
    }

    // ── SignalRBattleEventEmitter.ReplayLastKnownState ────────────────────────────────────────────────────
    //
    // The other half of Session Resume: a reconnect that follows a full SPA remount (a refresh) needs the
    // state-establishing events resent, because the client's React state — and with it the only copy of "what's
    // on screen" — restarted at initialState. Each event otherwise fires exactly once, to whichever connection
    // was current at the time, so without this a reconnecting client would sit on "Connecting…" forever
    // (verified live in-browser during this feature's build). Three lifetimes, covered separately below:
    // map-scoped (RegionMapRevealed), biome-scoped (BiomeEntered / BiomeNodePlanRevealed), and battle-scoped
    // (BattleStarted / TurnStarted).

    private static TurnStarted Turn(int turnNumber) =>
        new(
            turnNumber,
            "Player",
            1,
            80,
            100,
            StatusCondition.None,
            0,
            100,
            "Enemy",
            2,
            40,
            50,
            StatusCondition.None,
            [],
            false
        );

    private static RegionMapRevealed Region() => new(1, 1, [], []);

    private static BiomeEntered Biome(string id) => new(id, id, [DamageType.Normal]);

    private static BiomeNodePlanRevealed NodePlan() => new(["WildBattle"]);

    [Fact]
    public void ReplayLastKnownState_IsANoOp_WhenNothingHasBeenEmittedYet()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");

        emitter.ReplayLastKnownState();

        Assert.Empty(hub.EventsFor("conn-1"));
    }

    [Fact]
    public void ReplayLastKnownState_ResendsEveryCachedEvent_InItsNaturalOrder_ToWhicheverConnectionIsNowCurrent()
    {
        var hub = new RecordingHubContext();
        string current = "conn-1";
        var emitter = new SignalRBattleEventEmitter(hub, () => current);

        emitter.Emit(Region());
        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(NodePlan());
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        current = "conn-2"; // the reconnect: a new connection is now current
        int oldConnectionEventCount = hub.EventsFor("conn-1").Count();

        emitter.ReplayLastKnownState();

        var replayed = hub.EventsFor("conn-2");
        Assert.Equal(
            [
                "RegionMapRevealed",
                "BiomeEntered",
                "BiomeNodePlanRevealed",
                "RunMapSnapshot",
                "BattleStarted",
                "TurnStarted",
            ],
            replayed.Select(e => e.Type)
        );
        // Never re-sent to the old connection — matches how a live event follows a reconnect (ARCHITECTURE.md
        // §2.7), not just the replay. Count-based: each send maps a fresh payload object, so comparing the
        // replayed (type, payload) tuples against conn-1's would never match even if the replay leaked.
        Assert.Equal(oldConnectionEventCount, hub.EventsFor("conn-1").Count());
    }

    [Fact]
    public void ReplayLastKnownState_DoesNotReplayAStaleTurnStarted_FromTheBattleBeforeTheCurrentOne()
    {
        // A new BattleStarted means the new battle hasn't reached its first turn yet — replaying the PREVIOUS
        // battle's TurnStarted alongside it would show the wrong fight's HP/moves.
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");

        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy One", 2, 1, 5));
        emitter.Emit(Turn(1));
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy Two", 3, 2, 6)); // next encounter starts; no TurnStarted yet

        emitter.ReplayLastKnownState();

        var events = hub.EventsFor("conn-1");
        Assert.Equal(3, events.Count(e => e.Type == "BattleStarted")); // the two originals + the replay
        Assert.Equal(1, events.Count(e => e.Type == "TurnStarted")); // only ever the one real TurnStarted
    }

    [Fact]
    public void ReplayLastKnownState_ClearsTheBattlePair_AfterCreatureFled_WhichEndsABattleWithoutBattleEnded()
    {
        // A flee emits CreatureFled and no BattleEnded; a stale cached pair would revive the finished battle on a
        // reconnect, with a move menu nothing server-side is waiting on.
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");

        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        emitter.Emit(new CreatureFled("Player", 1, true, "whirlwind"));
        int before = hub.EventsFor("conn-1").Count();

        emitter.ReplayLastKnownState();

        var replayed = hub.EventsFor("conn-1").Skip(before).Select(e => e.Type);
        Assert.Equal(["BiomeEntered", "RunMapSnapshot"], replayed); // the biome survives; the dead battle does not
    }

    [Fact]
    public void ReplayLastKnownState_ClearsTheBattlePair_ButNotTheMapOrBiome_AfterBattleEnded()
    {
        // No battle is live between encounters; the map and biome still are (ARCHITECTURE.md §2.7).
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");

        emitter.Emit(Region());
        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(NodePlan());
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        emitter.Emit(new BattleEnded("Player", 1));
        int beforeReplay = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        var afterReplay = hub.EventsFor("conn-1");
        Assert.DoesNotContain(
            afterReplay.Skip(beforeReplay),
            e => e.Type is "BattleStarted" or "TurnStarted"
        );
        Assert.Contains(afterReplay.Skip(beforeReplay), e => e.Type == "RegionMapRevealed");
        Assert.Contains(afterReplay.Skip(beforeReplay), e => e.Type == "BiomeEntered");
        Assert.Contains(afterReplay.Skip(beforeReplay), e => e.Type == "BiomeNodePlanRevealed");
    }

    [Fact]
    public void ReplayLastKnownState_DoesNotReplayAStaleNodePlan_FromTheBiomeBeforeTheCurrentOne()
    {
        // A new BiomeEntered means that biome's node plan hasn't rolled yet — replaying the PREVIOUS biome's
        // plan alongside it would draw the wrong biome's encounter-map ladder.
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");

        emitter.Emit(Biome("whispering-woods"));
        emitter.Emit(NodePlan());
        emitter.Emit(Biome("phantom-marsh")); // next biome entered; its plan hasn't rolled yet

        emitter.ReplayLastKnownState();

        var events = hub.EventsFor("conn-1");
        Assert.Equal(3, events.Count(e => e.Type == "BiomeEntered")); // the two originals + the replay
        Assert.Equal(1, events.Count(e => e.Type == "BiomeNodePlanRevealed")); // only ever the one real plan
    }

    [Fact]
    public void ReplayLastKnownState_KeepsTheRegionMap_AcrossBattlesAndBiomes()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");

        emitter.Emit(Region());
        emitter.Emit(Biome("whispering-woods"));
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(new BattleEnded("Player", 1));
        emitter.Emit(Biome("phantom-marsh"));
        int beforeReplay = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Contains(
            hub.EventsFor("conn-1").Skip(beforeReplay),
            e => e.Type == "RegionMapRevealed"
        );
    }

    [Fact]
    public void ReplayLastKnownState_AfterANewMap_LeavesOutTheOldMapsPlaceAndPath()
    {
        var hub = new RecordingHubContext();
        string[] current = ["conn-1"];
        var emitter = new SignalRBattleEventEmitter(hub, () => current[0]);
        emitter.Emit(Region());
        emitter.Emit(Biome("pewter-gym"));
        emitter.Emit(NodePlan());
        emitter.Emit(Region());

        current[0] = "conn-2";
        emitter.ReplayLastKnownState();
        Assert.Equal(["RegionMapRevealed"], hub.EventsFor("conn-2").Select(e => e.Type));

        emitter.Emit(Biome("route-3-grassy-slope"));
        current[0] = "conn-3";
        emitter.ReplayLastKnownState();
        var snapshot = hub.EventsFor("conn-3").Single(e => e.Type == "RunMapSnapshot").Payload;
        Assert.Equal(
            ["route-3-grassy-slope"],
            (IReadOnlyList<string>)snapshot.GetType().GetProperty("RoutePath")!.GetValue(snapshot)!
        );
    }

    // ── The open blocking prompt (RECONNECT_RESILIENCE.md R1d-a) ─────────────────────────────────────────────

    private static RewardChoiceOffered RewardChoice() => new("Battle", []);

    private static RecoveryOffered Recovery() => new("Player", 1, 1, 0);

    [Fact]
    public void ReplayLastKnownState_ResendsTheOpenPrompt_LastAfterTheFieldState()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Region());
        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(NodePlan());
        emitter.Emit(RewardChoice());
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Equal(
            [
                "RegionMapRevealed",
                "BiomeEntered",
                "BiomeNodePlanRevealed",
                "RunMapSnapshot",
                "RewardChoiceOffered",
            ],
            hub.EventsFor("conn-1").Skip(before).Select(e => e.Type)
        );
    }

    [Fact]
    public void ReplayLastKnownState_ResendsAMidTurnMimicPrompt_AfterTheBattleAndTurn()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        emitter.Emit(new MimicChoiceOffered("Player", 1, ["tackle", "growl"]));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Equal(
            ["BattleStarted", "TurnStarted", "MimicChoiceOffered"],
            hub.EventsFor("conn-1").Skip(before).Select(e => e.Type)
        );
    }

    [Fact]
    public void ReplayLastKnownState_DoesNotResendAPrompt_OnceItsAnswerIsConsumed()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Recovery());
        emitter.ClearOpenPrompt();
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Empty(hub.EventsFor("conn-1").Skip(before));
    }

    [Fact]
    public void ReplayLastKnownState_ResendsOnlyTheNewestPrompt()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(RewardChoice());
        emitter.Emit(Recovery());
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Equal(["RecoveryOffered"], hub.EventsFor("conn-1").Skip(before).Select(e => e.Type));
    }

    [Fact]
    public void ReplayLastKnownState_ResendsAnOpenShop_WithTheBalanceAfterItsPurchases()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(new ShopOffered([], 500));
        emitter.Emit(new ShopItemPurchased("Potion", 300, 200));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        var shop = Assert.Single(hub.EventsFor("conn-1").Skip(before));
        Assert.Equal("ShopOffered", shop.Type);
        Assert.Equal(200, shop.Payload.GetType().GetProperty("Balance")!.GetValue(shop.Payload));
    }

    [Fact]
    public void ReplayLastKnownState_ResendsAnOpenPc_WithTheListsAfterItsMoves()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        var stored = new PartyMemberInfo(16, "PIDGEY", 7, 5, 20, 20, StatusCondition.None, false);
        emitter.Emit(new StorageOffered([], [stored], 6, 240));
        emitter.Emit(new StorageChanged(null, null, "PIDGEY", 7, [stored], []));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        var pc = Assert.Single(hub.EventsFor("conn-1").Skip(before));
        Assert.Equal("StorageOffered", pc.Type);
        Assert.Single((IEnumerable<object>)Field(pc.Payload, "Party")!);
        Assert.Empty((IEnumerable<object>)Field(pc.Payload, "Stored")!);
        Assert.Equal(
            (6, 240),
            (Field(pc.Payload, "PartyCapacity"), Field(pc.Payload, "PcCapacity"))
        );
    }

    [Fact]
    public void ReplayLastKnownState_DropsTheOpenPrompt_OnRunEnded()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Recovery());
        emitter.Emit(new RunEnded(3, 12, "Player", 1));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Empty(hub.EventsFor("conn-1").Skip(before));
    }

    // ── The route snapshot and the faint HP rewrite (RECONNECT_RESILIENCE.md R1d-d) ──────────────────────────

    private static object? Field(object payload, string name) =>
        payload.GetType().GetProperty(name)!.GetValue(payload);

    private static object SnapshotAfterReplay(
        RecordingHubContext hub,
        SignalRBattleEventEmitter emitter
    )
    {
        int before = hub.EventsFor("conn-1").Count;
        emitter.ReplayLastKnownState();
        return Assert
            .Single(hub.EventsFor("conn-1").Skip(before), e => e.Type == "RunMapSnapshot")
            .Payload;
    }

    [Fact]
    public void ReplayLastKnownState_SendsTheRouteSnapshot_AfterThePlan_BeforeTheBattle()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Region());
        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(NodePlan());
        emitter.Emit(new RunNodeEntered("BossBattle"));
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        Assert.Equal(
            [
                "RegionMapRevealed",
                "BiomeEntered",
                "BiomeNodePlanRevealed",
                "RunMapSnapshot",
                "BattleStarted",
                "TurnStarted",
            ],
            hub.EventsFor("conn-1").Skip(before).Select(e => e.Type)
        );
    }

    [Fact]
    public void RouteSnapshot_CarriesEveryBiomeEntered_AndTheCurrentBiomesNodeFacts()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Biome("whispering-woods"));
        emitter.Emit(new RunNodeEntered("WildBattle"));
        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(new RunNodeEntered("WildBattle"));
        emitter.Emit(new RunNodeEntered("BossBattle", "hiker"));
        emitter.Emit(Recovery());

        var snapshot = SnapshotAfterReplay(hub, emitter);

        Assert.Equal(
            ["whispering-woods", "phantom-marsh"],
            (IReadOnlyList<string>)Field(snapshot, "RoutePath")!
        );
        Assert.Equal(2, Field(snapshot, "NodesEntered"));
        Assert.Equal(true, Field(snapshot, "RestReached"));
        Assert.Equal("BossBattle", Field(snapshot, "CurrentNodeKind"));
        Assert.Equal("hiker", Field(snapshot, "CurrentTrainerClass"));
    }

    [Fact]
    public void RouteSnapshot_HasReachedThePokeCenter_OnceThePcOpens()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Biome("whispering-woods"));
        emitter.Emit(new RunNodeEntered("BossBattle"));
        emitter.Emit(new StorageOffered([], [], 6, 240));

        Assert.Equal(true, Field(SnapshotAfterReplay(hub, emitter), "RestReached"));
    }

    [Fact]
    public void RouteSnapshot_ResetsTheNodeFacts_OnTheNextBiome()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Biome("whispering-woods"));
        emitter.Emit(new RunNodeEntered("BossBattle", "hiker"));
        emitter.Emit(Recovery());
        emitter.ClearOpenPrompt();
        emitter.Emit(Biome("phantom-marsh"));

        var snapshot = SnapshotAfterReplay(hub, emitter);

        Assert.Equal(0, Field(snapshot, "NodesEntered"));
        Assert.Equal(false, Field(snapshot, "RestReached"));
        Assert.Null(Field(snapshot, "CurrentNodeKind"));
        Assert.Null(Field(snapshot, "CurrentTrainerClass"));
    }

    [Fact]
    public void ReplayLastKnownState_SendsNoRouteSnapshot_BeforeAnyBiome()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));

        emitter.ReplayLastKnownState();

        Assert.DoesNotContain(hub.EventsFor("conn-1"), e => e.Type == "RunMapSnapshot");
    }

    [Fact]
    public void ReplayLastKnownState_ResendsBattleStarted_NamingTheCreatureSwitchedIn()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(new CreatureSwitchedIn("Bench", 7, 9, 30, 80, 90, StatusCondition.None));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        var started = Assert
            .Single(hub.EventsFor("conn-1").Skip(before), e => e.Type == "BattleStarted")
            .Payload;
        Assert.Equal("Bench", Field(started, "PlayerName"));
        Assert.Equal(7, Field(started, "PlayerId"));
        Assert.Equal(9, Field(started, "PlayerSpeciesId"));
        Assert.Equal(2, Field(started, "EnemyId"));
    }

    [Theory]
    [InlineData(1, "PlayerHp", "EnemyHp", 40)]
    [InlineData(2, "EnemyHp", "PlayerHp", 80)]
    public void ReplayLastKnownState_ResendsTheLastTurn_WithAFaintedCreatureAtZeroHp(
        int faintedId,
        string faintedHp,
        string otherHp,
        int otherHpValue
    )
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        emitter.Emit(new CreatureFainted("Fainted", faintedId));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        var turn = Assert
            .Single(hub.EventsFor("conn-1").Skip(before), e => e.Type == "TurnStarted")
            .Payload;
        Assert.Equal(0, Field(turn, faintedHp));
        Assert.Equal(otherHpValue, Field(turn, otherHp));
    }

    [Fact]
    public void ReplayLastKnownState_ResendsEveryBadge_AfterAMapChange_WithoutTheWinItself()
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Region());
        emitter.Emit(new BadgeWon("boulder-badge"));
        emitter.Emit(Region());
        emitter.Emit(new BadgeWon("cascade-badge"));
        int before = hub.EventsFor("conn-1").Count;

        emitter.ReplayLastKnownState();

        var replay = hub.EventsFor("conn-1").Skip(before).ToList();
        Assert.Equal(["RunBadgesSnapshot", "RegionMapRevealed"], replay.Select(e => e.Type));
        Assert.Equal(
            ["boulder-badge", "cascade-badge"],
            (IEnumerable<string>)Field(replay[0].Payload, "Badges")!
        );
    }

    // ── GameSessionManager.ReEstablishClient ──────────────────────────────────────────────────────────────

    [Fact]
    public void ReEstablishClient_EchoesThePresentation_ThenReplaysTheCachedStateInOrder()
    {
        // Pins the reconnect branch's actual two-call sequence (extracted from AttachConnection so it's
        // independently testable — deleting or reordering either call here would stay green under every
        // scenario a normal run-through exercises, since inlined this wiring line has no dedicated coverage).
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1");
        emitter.Emit(Region());
        emitter.Emit(Biome("phantom-marsh"));
        emitter.Emit(NodePlan());
        emitter.Emit(new BattleStarted("Player", 1, 25, "Enemy", 2, 1, 5));
        emitter.Emit(Turn(1));
        int beforeReEstablish = hub.EventsFor("conn-1").Count;

        GameSessionManager.ReEstablishClient(emitter, Gen1Profile.Instance, "ASH");

        var sent = hub.EventsFor("conn-1").Skip(beforeReEstablish).Select(e => e.Type);
        Assert.Equal(
            [
                "RunPresentationRevealed",
                "RegionMapRevealed",
                "BiomeEntered",
                "BiomeNodePlanRevealed",
                "RunMapSnapshot",
                "BattleStarted",
                "TurnStarted",
            ],
            sent
        );
    }

    [Fact]
    public void ReEstablishClient_ToleratesANullEmitter()
    {
        // A pending (not-yet-claimed) session has no emitter yet; guards against a future call site reaching
        // this before AttachConnection's first-attach branch constructs one.
        Assert.Null(
            Record.Exception(() =>
                GameSessionManager.ReEstablishClient(null, Gen1Profile.Instance, "ASH")
            )
        );
    }
}
