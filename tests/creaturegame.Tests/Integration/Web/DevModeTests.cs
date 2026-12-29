using System.Security.Claims;
using System.Text.Json;
using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;
using creaturegame.Web.Controllers;
using creaturegame.Web.Hubs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace creaturegame.Tests.Integration.Web;

/// <summary>Dev Mode's server-side gate (docs/TODO.md — Dev Mode): the flag's resolution rule and the status
/// endpoint the client toggle keys off.</summary>
public class DevModeTests
{
    [Theory]
    [InlineData(null, true, true)] // no config: follows the environment — Development is on
    [InlineData(null, false, false)] // ...Production is off
    [InlineData(true, false, true)] // explicit config wins over the environment, either direction
    [InlineData(false, true, false)]
    public void ResolveFollowsConfigThenEnvironment(
        bool? configured,
        bool isDevelopment,
        bool expected
    ) => Assert.Equal(expected, DevModeOptions.Resolve(configured, isDevelopment).Enabled);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StatusEndpointReportsTheServerFlag(bool enabled)
    {
        var controller = new DevController(new DevModeOptions(enabled), NewManager(out _));

        var ok = Assert.IsType<OkObjectResult>(controller.GetStatus());

        Assert.Equal(enabled, ok.Value!.GetType().GetProperty("enabled")!.GetValue(ok.Value));
    }

    private static GameSessionManager NewManager(out ManualResetEventSlim gate)
    {
        gate = new ManualResetEventSlim(initialState: false);
        return new GameSessionManager(
            new RecordingHubContext(),
            BlockedEncounterFactory.Create(gate)
        );
    }

    private static string StartActiveGame(GameSessionManager manager)
    {
        string gameId = manager.RegisterSession(
            TestCreatures.Make("STARTMON"),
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
        Assert.True(manager.AttachConnection(gameId, "conn-1"));
        return gameId;
    }

    [Theory]
    [InlineData(true, true, true)] // asked + Dev Mode on → forced
    [InlineData(true, false, false)] // asked, Dev Mode off → ignored: the client can ask, never grant
    [InlineData(false, true, false)] // not asked → never forced, even under Dev Mode
    public void ForceDraftIsHonouredOnlyWhenAskedAndDevModeIsOn(
        bool asked,
        bool devModeOn,
        bool expectedForced
    )
    {
        var gate = new ManualResetEventSlim(initialState: false);
        var manager = new GameSessionManager(
            new RecordingHubContext(),
            BlockedEncounterFactory.Create(gate),
            new DevModeOptions(devModeOn)
        );

        string gameId = manager.RegisterSession(
            TestCreatures.Make("STARTMON"),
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
            TestOverview.Context,
            forceDraft: asked
        );

        Assert.Equal(expectedForced, manager.IsDraftForced(gameId));
    }

    [Theory]
    [InlineData(true, true, 1)]
    [InlineData(true, false, 0)] // the client can ask, never grant
    [InlineData(false, true, 0)]
    [InlineData(true, null, 0)]
    public void AStartingMasterBallIsGrantedOnlyWhenAskedAndDevModeIsOn(
        bool asked,
        bool? devMode,
        int expected
    )
    {
        var gate = new ManualResetEventSlim(initialState: false);
        var manager = new GameSessionManager(
            new RecordingHubContext(),
            BlockedEncounterFactory.Create(gate),
            devMode is { } on ? new DevModeOptions(on) : null
        );
        var bag = new Bag();

        manager.RegisterSession(
            TestCreatures.Make("STARTMON"),
            [],
            bag,
            new Wallet(),
            [
                new Item
                {
                    Id = 1,
                    Category = ItemCategory.Ball,
                    CatchesAlways = true,
                },
            ],
            new SeededRandomSource(1),
            [],
            Difficulty.Normal,
            Generation.One,
            GameMode.Sandbox,
            new Dictionary<int, IReadOnlyList<int>>(),
            [],
            TestOverview.Context,
            startWithMasterBall: asked
        );

        Assert.Equal(expected, bag.Count(1));
    }

    [Fact]
    public void ForceDraftIsIgnoredWhenTheManagerHasNoDevModeOptionsAtAll()
    {
        // The production composition root always supplies them, but a manager built without (tests, tools) must
        // fail closed rather than treat "no options" as "allowed".
        var gate = new ManualResetEventSlim(initialState: false);
        var manager = new GameSessionManager(
            new RecordingHubContext(),
            BlockedEncounterFactory.Create(gate)
        );

        string gameId = manager.RegisterSession(
            TestCreatures.Make("STARTMON"),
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
            TestOverview.Context,
            forceDraft: true
        );

        Assert.False(manager.IsDraftForced(gameId));
    }

    [Fact]
    public void EnemyEndpointIs404WhenDevModeIsOff_EvenForARealEnemy()
    {
        var manager = NewManager(out var gate);
        try
        {
            string gameId = StartActiveGame(manager);
            manager.RecordEnemy(gameId, TestCreatures.Make("FOE", hp: 77));
            var controller = new DevController(new DevModeOptions(false), manager);

            Assert.IsType<NotFoundResult>(controller.GetEnemy(gameId));
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void EnemyEndpointReturnsTheFoesSheetWhenOn_And404sWithoutAnEnemyOrGame()
    {
        var manager = NewManager(out var gate);
        try
        {
            string gameId = StartActiveGame(manager);
            var controller = new DevController(new DevModeOptions(true), manager);

            Assert.IsType<NotFoundObjectResult>(controller.GetEnemy(gameId)); // no encounter yet
            Assert.IsType<NotFoundObjectResult>(controller.GetEnemy("nope"));

            manager.RecordEnemy(gameId, TestCreatures.Make("FOE", hp: 77));
            var dto = Assert.IsType<PlayerOverviewDto>(
                Assert.IsType<OkObjectResult>(controller.GetEnemy(gameId)).Value
            );
            Assert.Equal("FOE", dto.Name);
            Assert.Null(dto.Trainer);
            Assert.Equal(77, dto.MaxHp);
            Assert.Empty(dto.Stages!);
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void EnemyEndpointListsOnlyTheFoesNonZeroStages()
    {
        var manager = NewManager(out var gate);
        try
        {
            string gameId = StartActiveGame(manager);
            var foe = TestCreatures.Make("FOE");
            foe.Battle.Stages.RaiseDefense(-2);
            foe.Battle.Stages.RaiseAccuracy(-1);
            foe.Battle.Stages.RaiseSpeed(3);
            manager.RecordEnemy(gameId, foe);
            var controller = new DevController(new DevModeOptions(true), manager);

            var dto = Assert.IsType<PlayerOverviewDto>(
                Assert.IsType<OkObjectResult>(controller.GetEnemy(gameId)).Value
            );

            Assert.Equal(
                [
                    new StageRow("Defense", -2),
                    new StageRow("Speed", 3),
                    new StageRow("Accuracy", -1),
                ],
                dto.Stages
            );
        }
        finally
        {
            gate.Set();
        }
    }

    // ── The E2E blip (docs/RECONNECT_RESILIENCE.md R1d-f) ──────────────────────────────────────────────────

    private sealed class RecordingLifetime : IHttpRequestLifetimeFeature
    {
        public bool Aborted { get; private set; }
        public CancellationToken RequestAborted { get; set; }

        public void Abort() => Aborted = true;
    }

    // A hub caller over a real HttpContext whose transport abort is recorded; a hub-level Abort() is recorded apart.
    private sealed class BlipContext : HubCallerContext
    {
        public RecordingLifetime Transport { get; } = new();
        public bool HubAborted { get; private set; }
        public override string ConnectionId => "conn-1";
        public override string? UserIdentifier => null;
        public override ClaimsPrincipal? User => null;
        public override IDictionary<object, object?> Items { get; } =
            new Dictionary<object, object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;

        public BlipContext()
        {
            var http = new DefaultHttpContext();
            http.Features.Set<IHttpRequestLifetimeFeature>(Transport);
            Features.Set<IHttpContextFeature>(new HttpContextFeature { HttpContext = http });
        }

        public override void Abort() => HubAborted = true;
    }

    private sealed class HttpContextFeature : IHttpContextFeature
    {
        public HttpContext? HttpContext { get; set; }
    }

    [Fact]
    public async Task DropConnectionCutsTheTransportOnlyUnderDevMode_NeverTheReconnectForbiddingHubAbort()
    {
        var off = new BlipContext();
        var offHub = new BattleHub(NewManager(out var offGate), new DevModeOptions(false))
        {
            Context = off,
        };
        var on = new BlipContext();
        var onHub = new BattleHub(NewManager(out var onGate), new DevModeOptions(true))
        {
            Context = on,
        };
        try
        {
            await Assert.ThrowsAsync<HubException>(offHub.DropConnection);
            Assert.False(off.Transport.Aborted);

            await onHub.DropConnection();
            Assert.True(on.Transport.Aborted);
            Assert.False(on.HubAborted);
        }
        finally
        {
            offGate.Set();
            onGate.Set();
        }
    }

    // ── Damage ranges (docs/TODO.md — Dev Mode damage ranges) ──────────────────────────────────────────────

    private static Attack Strike() =>
        new()
        {
            Name = "Strike",
            BaseDamage = 60,
            Accuracy = 100,
            AttackType = AttackType.Physical,
            DamageType = DamageType.Normal,
        };

    private sealed class SeededHitNoCritRules(IRandomSource rng) : DelegatingBattleRules(rng)
    {
        public override int GetHitThreshold(int acc, int accStage, int evaStage) => 256;

        public override double GetCritChance(Creature a, Attack m) => 0.0;
    }

    [Fact]
    public async Task DamageDealtCarriesARangeThatBracketsTheActualHit()
    {
        var attacker = TestCreatures.Make("A", attack: 120);
        var defender = TestCreatures.Make("D", defense: 80, hp: 5000);
        var emitter = new RecordingEmitter();
        var rng = new SeededRandomSource(1);

        await new AttackAction(
            attacker,
            defender,
            new PokemonAttack(Strike()),
            new Gen1TypeChart(),
            new SeededHitNoCritRules(rng),
            emitter,
            rng: rng
        ).ExecuteAsync();

        var hit = Assert.Single(emitter.Of<DamageDealt>());
        Assert.NotNull(hit.MinDamage);
        Assert.NotNull(hit.MaxDamage);
        Assert.True(
            hit.MinDamage < hit.MaxDamage,
            "real variance must give a non-degenerate range"
        );
        Assert.InRange(hit.Damage, hit.MinDamage!.Value, hit.MaxDamage!.Value);
    }

    private static JsonElement DamageDealtPayload(RecordingHubContext hub)
    {
        var (_, payload) = Assert.Single(hub.EventsFor("conn-1"), e => e.Type == "DamageDealt");
        return JsonDocument.Parse(JsonSerializer.Serialize(payload)).RootElement;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheEmitterWithholdsTheRangeUnlessDevModeIsOn(bool devOn)
    {
        var hub = new RecordingHubContext();
        var emitter = new SignalRBattleEventEmitter(hub, () => "conn-1", includeDamageRange: devOn);

        emitter.Emit(new DamageDealt("D", 1, 30, 1.0, 70, 100, false, 25, 35));

        var payload = DamageDealtPayload(hub);
        Assert.Equal(30, payload.GetProperty("Damage").GetInt32());
        Assert.Equal(
            devOn ? 25 : (int?)null,
            payload.GetProperty("MinDamage").ValueKind == JsonValueKind.Null
                ? null
                : payload.GetProperty("MinDamage").GetInt32()
        );
        Assert.Equal(devOn, payload.GetProperty("MaxDamage").ValueKind != JsonValueKind.Null);
    }

    [Fact]
    public void DamageRangesEndpointIs404WhenOff_AndParallelsTheMovesetWhenOn()
    {
        var manager = NewManager(out var gate);
        try
        {
            var starter = TestCreatures.Make("STARTMON", attack: 100);
            var strike = Strike();
            strike.Id = 1;
            starter.AddAttack(strike);
            starter.AddAttack(
                new Attack
                {
                    Id = 2,
                    Name = "Growl",
                    BaseDamage = 0,
                }
            );
            string gameId = manager.RegisterSession(
                starter,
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
            Assert.True(manager.AttachConnection(gameId, "conn-1"));
            manager.RecordEnemy(gameId, TestCreatures.Make("FOE", hp: 200));

            Assert.IsType<NotFoundResult>(
                new DevController(new DevModeOptions(false), manager).GetDamageRanges(
                    gameId,
                    null,
                    null
                )
            );

            var on = new DevController(new DevModeOptions(true), manager);
            var ok = Assert.IsType<OkObjectResult>(on.GetDamageRanges(gameId, "player", null));
            var ranges = JsonDocument
                .Parse(JsonSerializer.Serialize(ok.Value))
                .RootElement.GetProperty("ranges");
            Assert.Equal(2, ranges.GetArrayLength());
            Assert.True(
                ranges[0].GetProperty("min").GetInt32() <= ranges[0].GetProperty("max").GetInt32()
            );
            Assert.Equal(JsonValueKind.Null, ranges[1].ValueKind); // Growl: no damage to show

            Assert.IsType<NotFoundObjectResult>(on.GetDamageRanges("nope", "player", null));
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void DamageRangesForASlot_FollowItsSheetsMovesWhileItIsTransformed()
    {
        var manager = NewManager(out var gate);
        try
        {
            string gameId = StartActiveGame(manager);
            var own = new Attack
            {
                Id = 1,
                Name = "Transform",
                BaseDamage = 0,
            };
            var copied = new Attack
            {
                Id = 2,
                Name = "Tackle",
                BaseDamage = 35,
            };
            var lead = manager.GetPlayerCreature(gameId)!;
            lead.SetMoveSet([new PokemonAttack(own), new PokemonAttack(own)]);
            lead.SnapshotIdentityForMutation();
            lead.SetMoveSet([new PokemonAttack(copied)]);
            manager.RecordEnemy(gameId, TestCreatures.Make("FOE"));

            var sheet = manager.GetDamageRanges(gameId, enemySide: false, slot: 0)!;
            var fightMenu = manager.GetDamageRanges(gameId, enemySide: false, slot: null)!;

            Assert.Equal([null, null], sheet);
            Assert.NotNull(Assert.Single(fightMenu));
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void DamageRangesForASlot_SkipAMimicSlotButKeepTheOtherMoves()
    {
        var manager = NewManager(out var gate);
        try
        {
            string gameId = StartActiveGame(manager);
            var mimic = new Attack
            {
                Id = 1,
                Name = "Mimic",
                BaseDamage = 0,
            };
            var tackle = new Attack
            {
                Id = 2,
                Name = "Tackle",
                BaseDamage = 35,
            };
            var copied = new Attack
            {
                Id = 3,
                Name = "Slam",
                BaseDamage = 80,
            };
            var lead = manager.GetPlayerCreature(gameId)!;
            lead.SetMoveSet([new PokemonAttack(mimic), new PokemonAttack(tackle)]);
            lead.RecordMimicSwap(lead.MoveSet[0], keepsOwnPp: false);
            lead.MoveSet[0].Base = copied;
            manager.RecordEnemy(gameId, TestCreatures.Make("FOE"));

            var sheet = manager.GetDamageRanges(gameId, enemySide: false, slot: 0)!;
            var fightMenu = manager.GetDamageRanges(gameId, enemySide: false, slot: null)!;

            Assert.Null(sheet[0]);
            Assert.NotNull(sheet[1]);
            Assert.Equal(fightMenu[1], sheet[1]);
            Assert.NotNull(fightMenu[0]);
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void EnemyEndpointShowsATransformedFoeAsItFights()
    {
        var manager = NewManager(out var gate);
        try
        {
            string gameId = StartActiveGame(manager);
            var foe = TestCreatures.Make("DITTO", type1: DamageType.Normal);
            foe.SpeciesId = 132;
            foe.SnapshotIdentityForMutation();
            (foe.SpeciesId, foe.Type1) = (134, DamageType.Water);
            manager.RecordEnemy(gameId, foe);

            var dto = Assert.IsType<PlayerOverviewDto>(
                Assert
                    .IsType<OkObjectResult>(
                        new DevController(new DevModeOptions(true), manager).GetEnemy(gameId)
                    )
                    .Value
            );

            Assert.Equal((134, "Water"), (dto.SpeciesId, dto.Type1));
        }
        finally
        {
            gate.Set();
        }
    }

    [Fact]
    public void DamageRangesEndpoint_ShowsOnlyTheFoesPsywaveFromZero()
    {
        var manager = NewManager(out var gate);
        try
        {
            static Attack Psywave() =>
                new()
                {
                    Id = 3,
                    Name = "Psywave",
                    DamageCategory = DamageCategory.Psywave,
                };
            var starter = TestCreatures.Make("STARTMON", level: 50);
            starter.AddAttack(Psywave());
            string gameId = manager.RegisterSession(
                starter,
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
            Assert.True(manager.AttachConnection(gameId, "conn-1"));
            var foe = TestCreatures.Make("FOE", level: 50, hp: 200);
            foe.AddAttack(Psywave());
            manager.RecordEnemy(gameId, foe);

            var on = new DevController(new DevModeOptions(true), manager);
            int Min(string side)
            {
                var ok = Assert.IsType<OkObjectResult>(on.GetDamageRanges(gameId, side, null));
                return JsonDocument
                    .Parse(JsonSerializer.Serialize(ok.Value))
                    .RootElement.GetProperty("ranges")[0]
                    .GetProperty("min")
                    .GetInt32();
            }

            Assert.Equal(1, Min("player"));
            Assert.Equal(0, Min("enemy"));
        }
        finally
        {
            gate.Set();
        }
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void ForceStoneIsHonouredOnlyWhenAskedAndDevModeIsOn(
        bool asked,
        bool devModeOn,
        bool expectedForced
    )
    {
        var manager = new GameSessionManager(
            new RecordingHubContext(),
            BlockedEncounterFactory.Create(new ManualResetEventSlim(initialState: false)),
            new DevModeOptions(devModeOn)
        );

        string gameId = manager.RegisterSession(
            TestCreatures.Make("STARTMON"),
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
            TestOverview.Context,
            forceStone: asked
        );

        Assert.Equal(expectedForced, manager.IsStoneForced(gameId));
    }
}
