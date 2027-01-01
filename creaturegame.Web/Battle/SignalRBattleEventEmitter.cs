using creaturegame.Combat;
using creaturegame.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace creaturegame.Web.Battle;

public sealed class SignalRBattleEventEmitter(
    IHubContext<BattleHub, IBattleClient> hubContext,
    Func<string?> currentConnectionId,
    bool includeDamageRange = false,
    Action<string, Exception>? onSendFailed = null
) : IBattleEventEmitter
{
    private readonly Action<string, Exception> _onSendFailed = onSendFailed ?? LogSendFailure;

    // The "state-establishing" events, cached as they pass through — everything a client that lost all
    // in-memory state (a full SPA remount, not just a transport drop) needs to know what's on screen right now.
    // Each otherwise fires exactly once, to whichever connection was current at the time, so a reconnecting
    // client would otherwise be stuck with no way to reach its current phase — see ReplayLastKnownState /
    // GameSessionManager.ReEstablishClient / ARCHITECTURE.md §2.7. Cached HERE rather than reconstructed by the
    // session layer because this is the one place each is already fully assembled (e.g. TurnStarted's live
    // STAB/effectiveness/CanSwitch) — reconstructing an equivalent elsewhere would risk drifting from the
    // engine's real logic. `volatile`: Emit runs on the run's background task thread while ReplayLastKnownState
    // runs on the SignalR hub thread (a reconnect can land concurrently with a live Emit).
    //
    // The lifetimes:
    //  - Map-scoped (RegionMapRevealed): replaced by the next course's map, which also clears the biome and route.
    //  - Biome-scoped (BiomeEntered, BiomeNodePlanRevealed): replaced by the next biome's; NOT cleared by
    //    BattleEnded/RunEnded — the current biome persists across and after the battles fought in it.
    //  - Battle-scoped (BattleStarted, TurnStarted): cleared on BattleEnded/RunEnded — or CreatureFled, which ends a
    //    fled battle WITHOUT a BattleEnded — see that case below.
    //  - Prompt-scoped (_openPrompt): the one open prompt, until its answer is consumed (RECONNECT_RESILIENCE R1d-a).
    //  - Run-scoped (_badges): every badge won, replayed as RunBadgesSnapshot; a new map keeps them.
    //  - Route (_route): the travelled biomes + current-biome node facts, replayed as RunMapSnapshot (R1d-d).
    private volatile RegionMapRevealed? _lastRegionMap;
    private volatile BiomeEntered? _lastBiomeEntered;
    private volatile BiomeNodePlanRevealed? _lastBiomeNodePlan;
    private volatile BattleStarted? _lastBattleStarted;
    private volatile TurnStarted? _lastTurnStarted;
    private volatile PromptEvent? _openPrompt;
    private volatile RouteFacts? _route;
    private volatile IReadOnlyList<string> _badges = [];

    private sealed record RouteFacts(
        IReadOnlyList<string> RoutePath,
        int NodesEntered,
        bool RestReached,
        string? CurrentNodeKind,
        string? CurrentTrainerClass
    );

    public void Emit(BattleEvent evt)
    {
        switch (evt)
        {
            case RegionMapRevealed map:
                _lastBiomeEntered = null;
                _lastBiomeNodePlan = null;
                _route = null;
                _lastRegionMap = map; // last, so a replay in between never pairs it with the old place
                break;
            case BiomeEntered entered:
                _lastBiomeEntered = entered;
                _lastBiomeNodePlan = null; // the new biome's node plan hasn't rolled yet
                _route = new RouteFacts(
                    RoutePath: [.. _route?.RoutePath ?? [], entered.BiomeId],
                    NodesEntered: 0,
                    RestReached: false,
                    CurrentNodeKind: null,
                    CurrentTrainerClass: null
                );
                break;
            case RunNodeEntered node:
                if (_route is { } entering)
                    _route = entering with
                    {
                        NodesEntered = entering.NodesEntered + 1,
                        CurrentNodeKind = node.Kind,
                        CurrentTrainerClass = node.TrainerClass,
                    };
                break;
            case RecoveryOffered or StorageOffered:
                _openPrompt = (PromptEvent)evt;
                if (_route is { } resting)
                    _route = resting with { RestReached = true };
                break;
            case CreatureSwitchedIn sent when _lastBattleStarted is { } battle:
                // A replayed BattleStarted must name the creature now on the field (R1d-d).
                _lastBattleStarted = battle with
                {
                    PlayerName = sent.Name,
                    PlayerId = sent.Id,
                    PlayerSpeciesId = sent.SpeciesId,
                };
                break;
            case CreatureFainted fainted:
                if (_lastTurnStarted is { } t && t.PlayerId == fainted.Id)
                    _lastTurnStarted = t with { PlayerHp = 0 };
                else if (_lastTurnStarted is { } u && u.EnemyId == fainted.Id)
                    _lastTurnStarted = u with { EnemyHp = 0 };
                break;
            case BadgeWon won:
                _badges = [.. _badges, won.BadgeId];
                break;
            case BiomeNodePlanRevealed plan:
                _lastBiomeNodePlan = plan;
                break;
            case BattleStarted started:
                _lastBattleStarted = started;
                _lastTurnStarted = null; // the new battle hasn't reached its first turn yet
                break;
            case TurnStarted turn:
                _lastTurnStarted = turn;
                break;
            case PromptEvent prompt:
                _openPrompt = prompt;
                break;
            case ShopItemPurchased bought:
                if (_openPrompt is ShopOffered shop)
                    _openPrompt = shop with { Balance = bought.Balance };
                break;
            case StorageChanged moved:
                if (_openPrompt is StorageOffered pc)
                    _openPrompt = pc with { Party = moved.Party, Stored = moved.Stored };
                break;
            case BattleEnded or RunEnded or CreatureFled:
                // Only the battle-scoped half clears; the map and biome stay current (ARCHITECTURE.md §2.7).
                _lastBattleStarted = null;
                _lastTurnStarted = null;
                if (evt is RunEnded)
                    _openPrompt = null;
                break;
        }

        Send(evt);
    }

    // The actual per-connection dispatch — resolved per-call so events follow a reconnect. Dropping while
    // disconnected is safe by design, not a bug — see ARCHITECTURE.md §2.7. Split out from Emit so
    // ReplayLastKnownState can dispatch a cached event directly without re-entering Emit's cache-update switch
    // above — which would otherwise, e.g., see the replayed BattleStarted and wipe the very TurnStarted the
    // same replay is about to send next.
    private void Send(BattleEvent evt)
    {
        var connectionId = currentConnectionId();
        if (string.IsNullOrEmpty(connectionId))
            return;

        // Dev Mode's damage range is withheld here — the one choke point every outgoing event (live or replayed)
        // passes — unless the server flag is on, so a production client never receives it.
        if (!includeDamageRange && evt is DamageDealt { MinDamage: not null } dealt)
            evt = dealt with { MinDamage = null, MaxDamage = null };

        var (type, payload) = MapEvent(evt);
        Dispatch(connectionId, type, payload);
    }

    private void Dispatch(string connectionId, string type, object payload) =>
        _ = hubContext
            .Clients.Client(connectionId)
            .OnBattleEvent(type, payload)
            .ContinueWith(
                t => _onSendFailed(type, t.Exception!.GetBaseException()),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default
            );

    private static void LogSendFailure(string type, Exception ex) =>
        Console.WriteLine($"[SignalRBattleEventEmitter] Send of {type} failed: {ex}");

    /// <summary>Tells the current connection its run task crashed, so the client can leave instead of sitting on
    /// its last screen. A transport-level notice, not a <see cref="BattleEvent"/> — it never enters the replay
    /// cache and has no event-model counterpart.</summary>
    public void SendRunFaulted()
    {
        var connectionId = currentConnectionId();
        if (string.IsNullOrEmpty(connectionId))
            return;
        Dispatch(connectionId, "RunFaulted", new { });
    }

    // Sent to the displaced connection, not the current one (RECONNECT_RESILIENCE.md R1d-c).
    public void SendSessionTakenOver(string connectionId) =>
        Dispatch(connectionId, "SessionTakenOver", new { });

    // A transport notice like RunFaulted: absolute, so applying it twice changes nothing (R1d-d).
    private void SendRunMapSnapshot(RouteFacts route)
    {
        var connectionId = currentConnectionId();
        if (string.IsNullOrEmpty(connectionId))
            return;
        Dispatch(
            connectionId,
            "RunMapSnapshot",
            new
            {
                route.RoutePath,
                route.NodesEntered,
                route.RestReached,
                route.CurrentNodeKind,
                route.CurrentTrainerClass,
            }
        );
    }

    private void SendRunBadgesSnapshot(IReadOnlyList<string> badges)
    {
        var connectionId = currentConnectionId();
        if (string.IsNullOrEmpty(connectionId))
            return;
        Dispatch(connectionId, "RunBadgesSnapshot", new { Badges = badges });
    }

    /// <summary>The run has consumed the open prompt's answer. Called on the run thread, so it always lands before
    /// the run emits its next prompt (RECONNECT_RESILIENCE.md R1d-a).</summary>
    public void ClearOpenPrompt() => _openPrompt = null;

    /// <summary>Re-sends every cached state-establishing event, in the order it would naturally occur, to
    /// whatever connection is current right now — each a no-op while its slice of the cache is empty (e.g. the
    /// battle-scoped pair between encounters, or the whole cache in the legacy endless chain, which never emits
    /// the biome/map events at all). The route snapshot follows the plan and precedes the battle; the open prompt
    /// goes last (RECONNECT_RESILIENCE.md R1d-d). See the cache fields' own doc for the lifetimes.</summary>
    public void ReplayLastKnownState()
    {
        if (_badges is { Count: > 0 } badges)
            SendRunBadgesSnapshot(badges);
        if (_lastRegionMap is { } map)
            Send(map);
        if (_lastBiomeEntered is { } entered)
            Send(entered);
        if (_lastBiomeNodePlan is { } plan)
            Send(plan);
        if (_route is { } route)
            SendRunMapSnapshot(route);
        if (_lastBattleStarted is { } started)
            Send(started);
        if (_lastTurnStarted is { } turn)
            Send(turn);
        if (_openPrompt is { } prompt)
            Send(prompt);
    }

    // internal for the web event-contract test (reflection-checks every BattleEvent maps to a
    // non-"Unknown" type); not part of the public API.
    internal static (string type, object payload) MapEvent(BattleEvent evt) =>
        evt switch
        {
            BattleStarted e => (
                "BattleStarted",
                new
                {
                    e.PlayerName,
                    e.PlayerId,
                    e.PlayerSpeciesId,
                    e.EnemyName,
                    e.EnemyId,
                    e.EnemySpeciesId,
                    e.EnemyLevel,
                }
            ),
            TurnStarted e => (
                "TurnStarted",
                new
                {
                    e.TurnNumber,
                    e.PlayerName,
                    e.PlayerId,
                    e.PlayerHp,
                    e.PlayerMaxHp,
                    PlayerStatus = e.PlayerStatus.ToString(),
                    e.PlayerXpThisLevel,
                    e.PlayerXpToNextLevel,
                    e.EnemyName,
                    e.EnemyId,
                    e.EnemyHp,
                    e.EnemyMaxHp,
                    EnemyStatus = e.EnemyStatus.ToString(),
                    Moves = e.PlayerMoves.Select(m => new
                    {
                        m.Name,
                        Type = m.Type.ToString(),
                        m.PpCurrent,
                        m.PpMax,
                        m.Stab,
                        m.Effectiveness,
                        m.Power,
                        m.Selectable,
                    }),
                    e.CanSwitch,
                    e.FightContinuesLock,
                }
            ),
            TurnEnded => ("TurnEnded", new { }),
            BattleEnded e => ("BattleEnded", new { e.WinnerName, e.WinnerId }),
            RunEnded e => (
                "RunEnded",
                new
                {
                    e.BattlesWon,
                    e.FinalLevel,
                    e.FinalCreatureName,
                    e.FinalCreatureId,
                    e.BeatenBoss,
                }
            ),
            RecoveryOffered e => (
                "RecoveryOffered",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.SpeciesId,
                    e.BattlesWon,
                }
            ),
            PlayerRecovered e => (
                "PlayerRecovered",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.HpAfter,
                }
            ),
            RecoveryDeclined e => ("RecoveryDeclined", new { e.CreatureName, e.CreatureId }),
            BiomeChoiceOffered e => (
                "BiomeChoiceOffered",
                new
                {
                    Options = e.Options.Select(o => new
                    {
                        o.Id,
                        o.Name,
                        Types = o.Types.Select(t => t.ToString()),
                    }),
                }
            ),
            BiomeEntered e => (
                "BiomeEntered",
                new
                {
                    e.BiomeId,
                    e.BiomeName,
                    Types = e.Types.Select(t => t.ToString()),
                }
            ),
            RunNodeEntered e => ("RunNodeEntered", new { e.Kind, e.TrainerClass }),
            BiomeNodePlanRevealed e => ("BiomeNodePlanRevealed", new { e.NodeKinds, e.Boss }),
            RegionMapRevealed e => (
                "RegionMapRevealed",
                new
                {
                    e.Width,
                    e.Height,
                    Biomes = e.Biomes.Select(b => new
                    {
                        b.Id,
                        b.Name,
                        Types = b.Types.Select(t => t.ToString()),
                        b.Neighbours,
                        b.X,
                        b.Y,
                        b.LeaderName,
                    }),
                    Routes = e.Routes.Select(r => new
                    {
                        r.FromBiomeId,
                        r.ToBiomeId,
                        Cells = r.Cells.Select(c => new { c.X, c.Y }),
                    }),
                    e.LandName,
                }
            ),
            RunPresentationRevealed e => (
                "RunPresentationRevealed",
                new
                {
                    e.Generation,
                    e.TypeRoster,
                    e.TrainerName,
                }
            ),
            BadgeWon e => ("BadgeWon", new { e.BadgeId }),
            PrizeMoneyWon e => ("PrizeMoneyWon", new { e.Amount, e.GoldTotal }),
            CoinsPickedUp e => ("CoinsPickedUp", new { e.Amount, e.GoldTotal }),
            RewardGranted e => (
                "RewardGranted",
                new
                {
                    e.Source,
                    e.Gold,
                    e.GoldTotal,
                    e.ItemNames,
                }
            ),
            RewardChoiceOffered e => (
                "RewardChoiceOffered",
                new { e.Source, Options = e.Options.Select(ProjectRewardOption) }
            ),
            ShopOffered e => (
                "ShopOffered",
                new { Items = e.Items.Select(ProjectShopItem), e.Balance }
            ),
            ShopItemPurchased e => (
                "ShopItemPurchased",
                new
                {
                    e.ItemName,
                    e.Price,
                    e.Balance,
                }
            ),
            AcquisitionOffered e => (
                "AcquisitionOffered",
                new
                {
                    e.Source,
                    e.SpeciesId,
                    e.Name,
                    e.Id,
                    e.Level,
                    Types = e.Types.Select(t => t.ToString()),
                    e.MaxHp,
                    e.PartyFull,
                    e.PcFull,
                    Party = e.Party.Select(ProjectPartyMember),
                }
            ),
            CreatureAcquired e => (
                "CreatureAcquired",
                new
                {
                    e.Name,
                    e.Id,
                    e.SpeciesId,
                    e.Replaced,
                    e.ReplacedName,
                    e.ReplacedId,
                }
            ),
            SentToPc e => (
                "SentToPc",
                new
                {
                    e.Name,
                    e.Id,
                    e.SpeciesId,
                }
            ),
            StorageOffered e => (
                "StorageOffered",
                new
                {
                    Party = e.Party.Select(ProjectPartyMember),
                    Stored = e.Stored.Select(ProjectPartyMember),
                    e.PartyCapacity,
                    e.PcCapacity,
                }
            ),
            StorageChanged e => (
                "StorageChanged",
                new
                {
                    e.StoredName,
                    e.StoredId,
                    e.TakenOutName,
                    e.TakenOutId,
                    Party = e.Party.Select(ProjectPartyMember),
                    Stored = e.Stored.Select(ProjectPartyMember),
                }
            ),
            AcquisitionDeclined e => ("AcquisitionDeclined", new { e.Name, e.Id }),
            PartyUpdated e => (
                "PartyUpdated",
                new { Members = e.Members.Select(ProjectPartyMember) }
            ),
            LeadChoiceOffered e => (
                "LeadChoiceOffered",
                new { Party = e.Party.Select(ProjectPartyMember) }
            ),
            LeadChanged e => (
                "LeadChanged",
                new
                {
                    e.Name,
                    e.Id,
                    e.SpeciesId,
                }
            ),
            ItemUsed e => (
                "ItemUsed",
                new
                {
                    e.ItemName,
                    e.TargetName,
                    e.TargetId,
                    e.TrainerName,
                }
            ),
            PpRestored e => (
                "PpRestored",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                    e.PpAfter,
                }
            ),
            ItemUseFailed e => ("ItemUseFailed", new { e.ItemName, Cause = e.Cause.ToString() }),
            Revived e => (
                "Revived",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.HpRestored,
                    e.HpAfter,
                }
            ),
            MoveUsed e => (
                "MoveUsed",
                new
                {
                    e.AttackerName,
                    e.AttackerId,
                    e.MoveName,
                }
            ),
            MoveMissed e => (
                "MoveMissed",
                new
                {
                    e.AttackerName,
                    e.AttackerId,
                    e.MoveName,
                    Line = e.Line.ToString(),
                }
            ),
            MoveHadNoEffect e => (
                "MoveHadNoEffect",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.MoveName,
                }
            ),
            MoveUnaffected e => (
                "MoveUnaffected",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.MoveName,
                    Cause = e.Cause.ToString(),
                }
            ),
            MoveDidntAffect e => (
                "MoveDidntAffect",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.MoveName,
                }
            ),
            MoveEvaded e => ("MoveEvaded", new { e.TargetName, e.TargetId }),
            AlreadyAsleep e => ("AlreadyAsleep", new { e.TargetName, e.TargetId }),
            ButNothingHappened e => ("ButNothingHappened", new { e.CreatureName, e.CreatureId }),
            SplashResolved e => (
                "SplashResolved",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    Line = e.Line.ToString(),
                }
            ),
            NoMovesLeft e => (
                "NoMovesLeft",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    Line = e.Line.ToString(),
                }
            ),
            Rested e => (
                "Rested",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    Line = e.Line.ToString(),
                    e.CuredStatus,
                }
            ),
            SubstituteCreated e => (
                "SubstituteCreated",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.SubstituteHp,
                }
            ),
            SubstituteMade e => (
                "SubstituteMade",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.SubstituteHp,
                }
            ),
            SubstituteAlreadyUp e => ("SubstituteAlreadyUp", new { e.CreatureName, e.CreatureId }),
            SubstituteTooWeak => ("SubstituteTooWeak", new { }),
            SubstituteAbsorbedHit e => (
                "SubstituteAbsorbedHit",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.SubstituteHpAfter,
                }
            ),
            SubstituteBroke e => ("SubstituteBroke", new { e.CreatureName, e.CreatureId }),
            SubstituteFaded e => ("SubstituteFaded", new { e.CreatureName, e.CreatureId }),
            DamageDealt e => (
                "DamageDealt",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.Damage,
                    e.TypeEffectiveness,
                    e.HpAfter,
                    e.HpMax,
                    e.IsCrit,
                    e.MinDamage,
                    e.MaxDamage,
                    e.PrintsCritLine,
                    e.PrintsOneHitKoLine,
                    e.PrintsEffectivenessLine,
                    Wording = e.Wording.ToString(),
                }
            ),
            SoakedHitReport e => (
                "SoakedHitReport",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.PrintsCritLine,
                    e.PrintsOneHitKoLine,
                    e.TypeEffectiveness,
                    e.PrintsEffectivenessLine,
                    Wording = e.Wording.ToString(),
                }
            ),
            RecoilDamage e => (
                "RecoilDamage",
                new
                {
                    e.SourceName,
                    e.SourceId,
                    e.Damage,
                    e.HpAfter,
                }
            ),
            CrashDamage e => (
                "CrashDamage",
                new
                {
                    e.SourceName,
                    e.SourceId,
                    e.Damage,
                    e.HpAfter,
                }
            ),
            MoveDisabled e => (
                "MoveDisabled",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.MoveName,
                }
            ),
            MoveIsDisabled e => (
                "MoveIsDisabled",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            MoveReEnabled e => (
                "MoveReEnabled",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            MistApplied e => ("MistApplied", new { e.CreatureName, e.CreatureId }),
            StatDropBlocked e => ("StatDropBlocked", new { e.CreatureName, e.CreatureId }),
            MultiHitCompleted e => ("MultiHitCompleted", new { e.Hits, Line = e.Line.ToString() }),
            CoinsScattered e => (
                "CoinsScattered",
                new
                {
                    e.SourceName,
                    e.SourceId,
                    e.Amount,
                }
            ),
            StatusApplied e => (
                "StatusApplied",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    Status = e.Status.ToString(),
                }
            ),
            StatusDamage e => (
                "StatusDamage",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.Damage,
                    Source = e.Source.ToString(),
                    e.HpAfter,
                }
            ),
            StatusCleared e => (
                "StatusCleared",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    WasStatus = e.WasStatus.ToString(),
                }
            ),
            ActionBlocked e => (
                "ActionBlocked",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    Reason = e.Reason.ToString(),
                }
            ),
            ConfusionStarted e => ("ConfusionStarted", new { e.TargetName, e.TargetId }),
            ConfusionAlready e => ("ConfusionAlready", new { e.TargetName, e.TargetId }),
            MoveFailed => ("MoveFailed", new { }),
            MirrorMoveFailed e => ("MirrorMoveFailed", new { e.AttackerName, e.AttackerId }),
            ConfusionMessage e => ("ConfusionMessage", new { e.CreatureName, e.CreatureId }),
            ConfusionDamage e => (
                "ConfusionDamage",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.Damage,
                    e.HpAfter,
                }
            ),
            ConfusionCleared e => ("ConfusionCleared", new { e.CreatureName, e.CreatureId }),
            StatStageChanged e => (
                "StatStageChanged",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.Stat,
                    e.Delta,
                    e.NewStage,
                }
            ),
            HazeClearedStages e => ("HazeClearedStages", new { Line = e.Line.ToString() }),
            DrainHealed e => (
                "DrainHealed",
                new
                {
                    e.SourceName,
                    e.SourceId,
                    e.HealAmount,
                    e.HpAfter,
                }
            ),
            Healed e => (
                "Healed",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.HealAmount,
                    e.HpAfter,
                }
            ),
            MimicLearned e => (
                "MimicLearned",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            MimicChoiceOffered e => (
                "MimicChoiceOffered",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.Moves,
                }
            ),
            TransformedInto e => (
                "TransformedInto",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.TargetName,
                    e.TargetId,
                    e.IntoSpeciesId,
                }
            ),
            ConvertedType e => (
                "ConvertedType",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.TargetName,
                    e.TargetId,
                    NewType = e.NewType.ToString(),
                    Line = e.Line.ToString(),
                }
            ),
            ScreenApplied e => (
                "ScreenApplied",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.ScreenName,
                }
            ),
            GuardFaded e => (
                "GuardFaded",
                new { Side = e.Side.ToString(), Effect = e.Effect.ToString() }
            ),
            FocusEnergyApplied e => ("FocusEnergyApplied", new { e.CreatureName, e.CreatureId }),
            BideStoring e => ("BideStoring", new { e.CreatureName, e.CreatureId }),
            BideUnleashed e => ("BideUnleashed", new { e.CreatureName, e.CreatureId }),
            RageBuilding e => ("RageBuilding", new { e.CreatureName, e.CreatureId }),
            LeechSeedApplied e => ("LeechSeedApplied", new { e.TargetName, e.TargetId }),
            LeechSeedDamage e => (
                "LeechSeedDamage",
                new
                {
                    e.DrainedName,
                    e.DrainedId,
                    e.Damage,
                    e.HpAfter,
                }
            ),
            LeechSeedHealed e => (
                "LeechSeedHealed",
                new
                {
                    e.HealedName,
                    e.HealedId,
                    e.Amount,
                    e.HpAfter,
                }
            ),
            Recharging e => ("Recharging", new { e.CreatureName, e.CreatureId }),
            BindingStarted e => (
                "BindingStarted",
                new
                {
                    e.TargetName,
                    e.TargetId,
                    e.MoveName,
                    Line = e.Line.ToString(),
                }
            ),
            BindingBlocked e => ("BindingBlocked", new { e.CreatureName, e.CreatureId }),
            BindingContinues e => (
                "BindingContinues",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            FlinchBlocked e => ("FlinchBlocked", new { e.CreatureName, e.CreatureId }),
            ChargingUp e => (
                "ChargingUp",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                    OutOfReach = e.OutOfReach.ToString(),
                }
            ),
            RampageContinues e => (
                "RampageContinues",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            CreatureFainted e => ("CreatureFainted", new { e.Name, e.Id }),
            CreatureCaught e => ("CreatureCaught", new { e.Name, e.Id }),
            CreatureFled e => (
                "CreatureFled",
                new
                {
                    e.Name,
                    e.Id,
                    e.IsPlayer,
                    e.MoveName,
                }
            ),
            SwitchInOffered e => (
                "SwitchInOffered",
                new
                {
                    Party = e.Party.Select(ProjectPartyMember),
                    e.FaintedName,
                    e.FaintedId,
                }
            ),
            CreatureSwitchedIn e => (
                "CreatureSwitchedIn",
                new
                {
                    e.Name,
                    e.Id,
                    e.SpeciesId,
                    e.Level,
                    e.Hp,
                    e.MaxHp,
                    Status = e.Status.ToString(),
                }
            ),
            ExperienceGained e => (
                "ExperienceGained",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.Amount,
                    e.OnBench,
                }
            ),
            LeveledUp e => (
                "LeveledUp",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.NewLevel,
                    e.XpThisLevel,
                    e.XpToNextLevel,
                    e.Stats,
                    e.StatGains,
                    e.OnBench,
                }
            ),
            EvolutionOffered e => (
                "EvolutionOffered",
                new
                {
                    e.FromName,
                    e.CreatureId,
                    e.ToName,
                    e.FromSpeciesId,
                    e.ToSpeciesId,
                }
            ),
            EvolutionStarted e => ("EvolutionStarted", new { e.CreatureName, e.CreatureId }),
            EvolutionCancelled e => ("EvolutionCancelled", new { e.CreatureName, e.CreatureId }),
            CreatureEvolved e => (
                "CreatureEvolved",
                new
                {
                    e.FromName,
                    e.CreatureId,
                    e.ToName,
                    e.FromSpeciesId,
                    e.ToSpeciesId,
                    e.ToSpeciesName,
                }
            ),
            MoveLearned e => (
                "MoveLearned",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            MoveReplacementRequired e => (
                "MoveReplacementRequired",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.NewMoveName,
                    e.CurrentMoves,
                }
            ),
            MoveForgotten e => (
                "MoveForgotten",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            MoveLearnDeclined e => (
                "MoveLearnDeclined",
                new
                {
                    e.CreatureName,
                    e.CreatureId,
                    e.MoveName,
                }
            ),
            MoveTeachTargetRequired e => (
                "MoveTeachTargetRequired",
                new
                {
                    e.MoveName,
                    e.Power,
                    e.Accuracy,
                    DamageType = e.DamageType.ToString(),
                    AttackType = e.AttackType.ToString(),
                    e.Pp,
                    Candidates = e.Candidates.Select(ProjectMoveTeachCandidate),
                }
            ),
            StoneTargetRequired e => (
                "StoneTargetRequired",
                new { e.StoneName, Candidates = e.Candidates.Select(ProjectMoveTeachCandidate) }
            ),
            _ => ("Unknown", new { }),
        };

    // Projects one reward-choice option to the wire: a discriminated "kind" plus every arm's fields flattened
    // into the *same* shape (one anonymous type), so the TypeScript client reads one shape and branches on Kind.
    private static object ProjectRewardOption(RewardOption option) =>
        option switch
        {
            ItemRewardOption i => new
            {
                Kind = "item",
                i.ItemId,
                ItemName = (string?)i.ItemName,
                Rarity = (string?)i.Rarity.ToString(),
                Gold = 0,
                HpRestore = 0,
                CureStatus = false,
                RestoreLowPp = false,
                Label = (string?)null,
            },
            GoldRewardOption g => new
            {
                Kind = "gold",
                ItemId = 0,
                ItemName = (string?)null,
                Rarity = (string?)null,
                g.Gold,
                HpRestore = 0,
                CureStatus = false,
                RestoreLowPp = false,
                Label = (string?)null,
            },
            HealRewardOption h => new
            {
                Kind = "heal",
                ItemId = 0,
                ItemName = (string?)null,
                Rarity = (string?)null,
                Gold = 0,
                h.HpRestore,
                h.CureStatus,
                h.RestoreLowPp,
                Label = (string?)h.Label,
            },
            MoveTeachRewardOption t => new
            {
                Kind = "moveTeach",
                ItemId = 0,
                ItemName = (string?)null,
                Rarity = (string?)null,
                Gold = 0,
                HpRestore = 0,
                CureStatus = false,
                RestoreLowPp = false,
                Label = (string?)null,
                MoveName = (string?)t.Move.Name,
                Power = t.Move.BaseDamage,
                Accuracy = t.Move.Accuracy,
                DamageType = (string?)t.Move.DamageType.ToString(),
                AttackType = (string?)t.Move.AttackType.ToString(),
                Pp = t.Move.PowerPointsMax,
            },
            StoneRewardOption s => new
            {
                Kind = "stone",
                s.ItemId,
                ItemName = (string?)s.ItemName,
                Rarity = (string?)null,
                Gold = 0,
                HpRestore = 0,
                CureStatus = false,
                RestoreLowPp = false,
                Label = (string?)null,
            },
            CreatureRewardOption c => new
            {
                Kind = "creature",
                ItemId = 0,
                ItemName = (string?)null,
                Rarity = (string?)null,
                Gold = 0,
                HpRestore = 0,
                CureStatus = false,
                RestoreLowPp = false,
                Label = (string?)c.Creature.Name,
                c.Creature.SpeciesId,
                c.Creature.Level,
            },
            _ => new
            {
                Kind = "unknown",
                ItemId = 0,
                ItemName = (string?)null,
                Rarity = (string?)null,
                Gold = 0,
                HpRestore = 0,
                CureStatus = false,
                RestoreLowPp = false,
                Label = (string?)null,
            },
        };

    // Field-level projection gap: a new MoveTeachCandidateInfo field is invisible on the wire until it's added
    // here (TODO.md — the recurring web-event field-projection gap).
    private static object ProjectMoveTeachCandidate(MoveTeachCandidateInfo c) =>
        new
        {
            c.SpeciesId,
            c.Name,
            c.Id,
            c.Level,
            c.Hp,
            c.MaxHp,
            Status = c.Status.ToString(),
            c.Able,
        };

    // Field-level projection gap: a new ShopOfferItem field is invisible on the wire until it's added here
    // (TODO.md — the recurring web-event field-projection gap).
    private static object ProjectShopItem(ShopOfferItem item) =>
        new
        {
            item.ItemId,
            ItemName = (string?)item.ItemName,
            item.Price,
            Rarity = item.Rarity.ToString(),
        };

    // Shared by AcquisitionOffered/PartyUpdated (same field-projection-gap concern as ProjectShopItem).
    // internal (not private) so GameSessionManager.GetParty's pulled snapshot matches the pushed events exactly.
    internal static object ProjectPartyMember(PartyMemberInfo m) =>
        new
        {
            m.SpeciesId,
            m.Name,
            m.Id,
            m.Level,
            m.Hp,
            m.MaxHp,
            Status = m.Status.ToString(),
            m.IsLead,
        };
}
