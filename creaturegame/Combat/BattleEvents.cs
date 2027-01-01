using creaturegame.Attacks;
using creaturegame.Creatures;

namespace creaturegame.Combat;

public abstract record BattleEvent;

// A blocking prompt: the run loop parks on IBattleInput until the player answers (RECONNECT_RESILIENCE.md R1d-a).
public abstract record PromptEvent : BattleEvent;

// --- Battle lifecycle ---
public record BattleStarted(
    string PlayerName,
    int PlayerId,
    int PlayerSpeciesId,
    string EnemyName,
    int EnemyId,
    int EnemySpeciesId,
    int EnemyLevel
) : BattleEvent;

public record TurnStarted(
    int TurnNumber,
    string PlayerName,
    int PlayerId,
    int PlayerHp,
    int PlayerMaxHp,
    StatusCondition PlayerStatus,
    int PlayerXpThisLevel,
    int PlayerXpToNextLevel,
    string EnemyName,
    int EnemyId,
    int EnemyHp,
    int EnemyMaxHp,
    StatusCondition EnemyStatus,
    IReadOnlyList<MoveInfo> PlayerMoves,
    // Whether SWITCH is offered: the menu shows (IBattleRules.SkipsBattleMenu), a party is wired and a bench member lives.
    bool CanSwitch = false,
    // A Bide or binding lock keeps the menu but not the move list: FIGHT sends at once and continues the lock.
    bool FightContinuesLock = false
) : BattleEvent;

public record MoveInfo(
    string Name,
    DamageType Type,
    int PpCurrent,
    int PpMax,
    // True when this move gets the Same-Type Attack Bonus for its user: a damaging move whose type matches
    // one of the user's current types. Computed against the creature's live type (so it stays correct after
    // Conversion/Transform), letting the UI flag STAB moves in the menu without re-deriving the rule client-side.
    bool Stab = false,
    // The move's type-effectiveness multiplier vs the *current* opponent (product over the opponent's types):
    // one of 0, ¼, ½, 1, 2, 4 in Gen 1. Computed for damaging moves only via the active ITypeChart (so it
    // reflects the live matchup incl. enemy Conversion/Transform and chart quirks); non-damaging/fixed-damage
    // moves report 1.0 (neutral = "no cue"). Lets the menu show a ×N effectiveness pill without the UI knowing
    // the type chart.
    double Effectiveness = 1.0,
    // The move's raw base power (the move's own data, Gen-1-pinned via the importer) — lets the menu show a
    // strength cue so a neutral Tackle (35) and a neutral Hyper Beam (150) don't read alike. It is plain move
    // data, so no gen-variable rule crosses to the client (the STAB ×1.5 and the type chart stay engine-side).
    // Fixed-damage / status moves have no base power and report 0 (the UI's "no cue", mirroring STAB/Eff).
    int Power = 0,
    // Whether FIGHT may pick this move, per IBattleRules.MoveSelectable.
    bool Selectable = true
);

public record TurnEnded : BattleEvent;

public record BattleEnded(string WinnerName, int WinnerId) : BattleEvent;

/// <summary>A gym Leader was beaten; the client names the badge.</summary>
public record BadgeWon(string BadgeId) : BattleEvent;

/// <summary>Beating a trainer paid <paramref name="Amount"/>; <paramref name="GoldTotal"/> is the wallet after it.</summary>
public record PrizeMoneyWon(int Amount, int GoldTotal) : BattleEvent;

/// <summary>Pay Day's coins, picked up after the battle: <paramref name="Amount"/> in gold, <paramref name="GoldTotal"/> the wallet after it.</summary>
public record CoinsPickedUp(int Amount, int GoldTotal) : BattleEvent;

/// <summary>The run is over, with its summary; <see cref="BeatenBoss"/> names the final boss of a won run.</summary>
public record RunEnded(
    int BattlesWon,
    int FinalLevel,
    string FinalCreatureName,
    int FinalCreatureId,
    string? BeatenBoss = null
) : BattleEvent;

/// <summary>A roguelite "Poké Center" recovery is offered between encounters (after a set number of wins).
/// A blocking event: the run loop awaits the player's accept/skip decision via
/// <see cref="IBattleInput.ConfirmRecoveryAsync"/> before continuing, so the client raises the heal modal here.
/// Carries the species id so the modal can show the creature's sprite.</summary>
public record RecoveryOffered(string CreatureName, int CreatureId, int SpeciesId, int BattlesWon)
    : PromptEvent;

/// <summary>The player accepted a Poké Center recovery and the creature was fully restored (HP, PP, and
/// status). Carries the post-heal HP so the client can fill the bar. Emitted between encounters, never inside
/// a battle.</summary>
public record PlayerRecovered(string CreatureName, int CreatureId, int HpAfter) : BattleEvent;

/// <summary>The player declined the offered Poké Center recovery (kept current HP/PP/status). Drives the
/// "decided to keep going" line.</summary>
public record RecoveryDeclined(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>A between-biome route choice is offered: the candidate biomes (the current biome's playable
/// neighbours, or the run's opening set) the player picks the next leg from. A blocking event — the run loop
/// awaits the player's pick via <see cref="IBattleInput.ChooseBiomeAsync"/> before continuing, so the client
/// raises the map screen here. Each option carries id + display name + type theme for the biome card.</summary>
public record BiomeChoiceOffered(IReadOnlyList<BiomeOption> Options) : PromptEvent;

/// <summary>One biome on offer in a <see cref="BiomeChoiceOffered"/>: stable id, display name, and the type
/// theme (1–3 types) for the card's badges.</summary>
public record BiomeOption(string Id, string Name, IReadOnlyList<DamageType> Types);

/// <summary>The player entered a biome (after choosing it / at run start). Carries the biome's id, name and
/// type theme so the client can title and theme the next leg of the run. Followed by that biome's encounters.</summary>
public record BiomeEntered(string BiomeId, string BiomeName, IReadOnlyList<DamageType> Types)
    : BattleEvent;

/// <summary>The run reached a route node. <see cref="Kind"/> is the <c>RunNodeKind</c> name. In biome mode this
/// fires once per node <em>in plan order</em> — including <c>WildBattle</c> — so the encounter-map overlay can
/// advance its position pin uniformly; the client titles a text banner only for the standout kinds
/// (Elite/Boss/Shop/Treasure/Mystery) and filters <c>WildBattle</c> out of the log (a plain wild encounter has
/// no banner, as before). The legacy endless chain (no biome map) never emits it for a wild node.
/// <see cref="TrainerClass"/> is the id of the trainer fought there, null for none.</summary>
public record RunNodeEntered(string Kind, string? TrainerClass = null) : BattleEvent;

/// <summary>Emitted once when a biome is entered and its seeded node route is rolled — the ordered
/// <c>RunNodeKind</c> names the encounter-map overlay draws as the biome's ladder ahead of time (wild / elite /
/// shop / treasure / mystery … capped by the <c>BossBattle</c> apex). Revealing the plan is a pure presentation
/// signal: it does <em>not</em> change sequencing (the plan is already deterministic once the biome is entered —
/// <c>GAME_LOOP.md §4</c>). Follows the <see cref="BiomeEntered"/> for that biome.</summary>
public record BiomeNodePlanRevealed(IReadOnlyList<string> NodeKinds, RouteBoss? Boss = null)
    : BattleEvent;

/// <summary>Who waits at a route's last stop.</summary>
public record RouteBoss(string Name, string TrainerClass, bool IsLeader);

/// <summary>Emitted at the start of a biome-mode run and of each later course: the whole playable biome subset (the seeded 10-of-18)
/// laid out on the Town Map's rigid grid (<c>docs/TODO.md</c> Stage 4c) so the client can draw it. Each
/// <see cref="RegionMapBiome"/> carries its id, name, type theme, the ids of its playable neighbours (the graph
/// edges), and its grid cell — the client wires the overworld map and traces the route through it as
/// <see cref="BiomeEntered"/> events arrive. <see cref="Routes"/> is the collision-free, cell-by-cell orthogonal
/// path per edge (<see cref="IslandLayoutGenerator"/>'s output), so the client draws the actual corridor between
/// two biomes' cells rather than a straight line; <see cref="Width"/>/<see cref="Height"/> size the grid canvas.
/// Static until the next map (same seed ⇒ same map, same layout); the legacy endless chain never emits it.</summary>
public record RegionMapRevealed(
    int Width,
    int Height,
    IReadOnlyList<RegionMapBiome> Biomes,
    IReadOnlyList<IslandRoute> Routes,
    // A course's stretch of land; null = an island.
    string? LandName = null
) : BattleEvent;

/// <summary>One biome node on the region map: stable id, display name, type theme (for the waypoint colour), the
/// ids of its neighbours <em>within the playable subset</em> (edges to draw), and its procedurally laid-out grid
/// cell (<see cref="X"/> / <see cref="Y"/> — supersedes the old authored 0–100 <c>MapX</c>/<c>MapY</c>, which the
/// per-run <see cref="IslandLayoutGenerator"/> layout replaced). Neighbours outside the subset are filtered out
/// server-side so the client never references a biome it wasn't sent.</summary>
public record RegionMapBiome(
    string Id,
    string Name,
    IReadOnlyList<DamageType> Types,
    IReadOnlyList<string> Neighbours,
    int X,
    int Y,
    // The Leader waiting there, which marks a gym.
    string? LeaderName = null
);

/// <summary>The run's presentation identity: the generation it is played under (the profile id, e.g.
/// <c>"One"</c>) and that generation's type roster (the <c>DamageType</c> names that exist in it). Emitted by the
/// <em>session layer</em> on every hub attach — first connect and reconnect alike — not by the run loop: a
/// reconnect re-mounts the client with no route state, so without this echo the theme would silently revert to
/// the default (<c>docs/GENERATION_PROFILE.md</c> §7.2). The roster rides along so the client's per-type asset
/// tables (map glyphs) are measured against the run's actual roster instead of each encoding
/// their own copy of "the 15" (the Stage 2a handoff).</summary>
public record RunPresentationRevealed(
    string Generation,
    IReadOnlyList<string> TypeRoster,
    string TrainerName
) : BattleEvent;

/// <summary>A reward roll paid out gold and/or items — a battle win (inline, <paramref name="Source"/> =
/// <c>"Battle"</c>) or a Treasure/Mystery node (<paramref name="Source"/> = the <c>RunNodeKind</c> name, which
/// blocks on an ack so the client can raise a modal instead of an inline log line). <paramref name="GoldTotal"/>
/// is the wallet balance after crediting, so the HUD can set rather than accumulate.</summary>
public record RewardGranted(string Source, int Gold, int GoldTotal, IReadOnlyList<string> ItemNames)
    : BattleEvent;

/// <summary>A rolled reward is offered to the player as a pick-one-of-N choice (two rarity-rolled items or a
/// larger gold bag). A blocking event — the run loop awaits the player's pick via
/// <see cref="IBattleInput.ChooseRewardAsync"/> before applying the chosen option, so the client raises the
/// reward-choice modal here. <paramref name="Source"/> is the earning node (<c>"Battle"</c> / the
/// <c>RunNodeKind</c> name). The chosen option is then applied and announced by a following
/// <see cref="RewardGranted"/>. Each <see cref="RewardOption"/> is an item (id + name + rarity) or a gold bag.</summary>
public record RewardChoiceOffered(string Source, IReadOnlyList<RewardOption> Options) : PromptEvent;

/// <summary>A Shop node opened with this stock (<paramref name="Items"/>) and the player's current
/// <paramref name="Balance"/> in ₽. A blocking event — the run loop awaits the player's buy/leave choices via
/// <see cref="IBattleInput.ChooseShopActionAsync"/>, so the client raises the shop modal here. Each purchase is
/// announced by a following <see cref="ShopItemPurchased"/>; the visit ends when the player leaves.</summary>
public record ShopOffered(IReadOnlyList<ShopOfferItem> Items, int Balance) : PromptEvent;

/// <summary>The player bought <paramref name="ItemName"/> for <paramref name="Price"/>₽; <paramref name="Balance"/>
/// is the wallet balance after the spend (so the HUD/modal can set rather than subtract). The item was added to
/// the bag.</summary>
public record ShopItemPurchased(string ItemName, int Price, int Balance) : BattleEvent;

// --- Acquisition (party roster, ENCOUNTER_DESIGN.md §4) ---
/// <summary>A creature is offered to add to the party — the reusable offer every acquisition channel raises.
/// A blocking event: the run loop awaits the player's
/// accept/decline (and, when the party is full, which member to swap out) via
/// <see cref="IBattleInput.ChooseAcquisitionAsync"/> before continuing, so the client raises the offer modal here.
/// The offered creature's display fields ride flat (<paramref name="SpeciesId"/> for the sprite,
/// <paramref name="Name"/>/<paramref name="Level"/>/<paramref name="Types"/>/<paramref name="MaxHp"/> for the
/// card); <paramref name="PartyFull"/> + the current <paramref name="Party"/> snapshot let the modal show the
/// swap-out choice when the roster is at its cap, and
/// <paramref name="PcFull"/> rules out the PC. <paramref name="Source"/> is the channel
/// (<c>"ThemedDraft"</c> / <c>"BossCatch"</c> / <c>"MasterBall"</c> / <c>"GymReward"</c>).</summary>
public record AcquisitionOffered(
    string Source,
    int SpeciesId,
    string Name,
    int Id,
    int Level,
    IReadOnlyList<DamageType> Types,
    int MaxHp,
    bool PartyFull,
    bool PcFull,
    IReadOnlyList<PartyMemberInfo> Party
) : PromptEvent;

/// <summary>A snapshot of one party member for the client's roster panel + acquisition swap picker: species id
/// (sprite), name, level, current/max HP, major status, and whether it is the active <see cref="IsLead"/>. The
/// lead is excluded as a swap target client-side (a mid-biome lead change is Stage 1d, not this offer).</summary>
public record PartyMemberInfo(
    int SpeciesId,
    string Name,
    int Id,
    int Level,
    int Hp,
    int MaxHp,
    StatusCondition Status,
    bool IsLead
);

/// <summary>Projects a <see cref="Party"/> into the <see cref="PartyMemberInfo"/> snapshot the client's roster
/// panel + acquisition swap picker read. The single source of truth for that shape — used by the run loop when
/// it emits <see cref="PartyUpdated"/> / <see cref="AcquisitionOffered"/> and by the web layer's on-demand party
/// hydrate endpoint, so the pushed event and the pulled snapshot can never drift apart. The member at the party's
/// lead index is flagged <see cref="PartyMemberInfo.IsLead"/> (the client excludes it as a swap target).</summary>
public static class PartyProjection
{
    public static IReadOnlyList<PartyMemberInfo> Snapshot(Party party)
    {
        var lead = party.Lead;
        return [.. party.Members.Select(c => Info(c, isLead: c == lead))];
    }

    public static IReadOnlyList<PartyMemberInfo> Snapshot(PokemonStorage storage) =>
        [.. storage.Stored.Select(c => Info(c, isLead: false))];

    private static PartyMemberInfo Info(Creature c, bool isLead) =>
        new(
            c.Battle.OriginalIdentity?.SpeciesId ?? c.SpeciesId,
            c.Name,
            c.Id,
            c.Level,
            c.Attributes.HP,
            c.Attributes.MaxHP,
            c.Battle.Status,
            isLead
        );
}

/// <summary>The offered creature was added to the party (accepted). <paramref name="Replaced"/> is true when it
/// took a full party's slot (<paramref name="ReplacedName"/> = the released member); false when it filled an
/// empty slot. Followed by a <see cref="PartyUpdated"/> snapshot.</summary>
public record CreatureAcquired(
    string Name,
    int Id,
    int SpeciesId,
    bool Replaced,
    string? ReplacedName,
    int? ReplacedId
) : BattleEvent;

/// <summary>The offered creature went to the PC, as the party was full.</summary>
public record SentToPc(string Name, int Id, int SpeciesId) : BattleEvent;

/// <summary>The PC is open at a Poké Center; blocks until <see cref="CloseStorage"/>.</summary>
public record StorageOffered(
    IReadOnlyList<PartyMemberInfo> Party,
    IReadOnlyList<PartyMemberInfo> Stored,
    int PartyCapacity,
    int PcCapacity
) : PromptEvent;

/// <summary>A move in the open PC: who was stored, who was taken out (both on a swap), and both lists after it.</summary>
public record StorageChanged(
    string? StoredName,
    int? StoredId,
    string? TakenOutName,
    int? TakenOutId,
    IReadOnlyList<PartyMemberInfo> Party,
    IReadOnlyList<PartyMemberInfo> Stored
) : BattleEvent;

/// <summary>The player declined an acquisition offer — the roster is unchanged and the run advances (a decline
/// is a pure sequencing no-op). Drives the "left it in the wild" line.</summary>
public record AcquisitionDeclined(string Name, int Id) : BattleEvent;

/// <summary>The party roster changed — the full member snapshot the client's party panel re-renders from.
/// Emitted after an acquisition deposit; also the vehicle for surfacing a whole-party Poké Center heal (benched
/// members' restored HP) that the lead-only <see cref="PlayerRecovered"/> doesn't carry.</summary>
public record PartyUpdated(IReadOnlyList<PartyMemberInfo> Members) : BattleEvent;

/// <summary>A between-biome lead choice is offered (Phase 4 Stage 1d): pick which party member leads into the
/// next biome. Fires at the biome boundary — after the Poké Center, before the route choice — only when the
/// party holds more than one creature. A blocking event: the run loop awaits the player's pick via
/// <see cref="IBattleInput.ChooseLeadAsync"/> before continuing, so the client raises the lead-select modal here.
/// Carries the current roster snapshot (the picked-from members, the active one flagged
/// <see cref="PartyMemberInfo.IsLead"/>). Purely a between-biome choice — this is <em>not</em> in-battle
/// switching (that stays a separate, later feature; the battle engine is untouched).</summary>
public record LeadChoiceOffered(IReadOnlyList<PartyMemberInfo> Party) : PromptEvent;

/// <summary>The party's lead was reassigned (the between-biome lead choice picked a different member). The named
/// creature is now the active <c>RunState.Player</c> for the next biome. Followed by a <see cref="PartyUpdated"/>
/// snapshot (with the new lead flagged). Not emitted when the player keeps the current lead (a no-op).</summary>
public record LeadChanged(string Name, int Id, int SpeciesId) : BattleEvent;

// --- Move actions ---
public record MoveUsed(string AttackerName, int AttackerId, string MoveName) : BattleEvent;

public record MoveMissed(string AttackerName, int AttackerId, string MoveName, MissLine Line)
    : BattleEvent;

/// <summary>The move hit but the target is immune (type-based) so nothing happened — "It doesn't affect …".</summary>
public record MoveHadNoEffect(string TargetName, int TargetId, string MoveName) : BattleEvent;

/// <summary>Which failure a <see cref="MoveUnaffected"/> reports; the client picks its line from it.</summary>
public enum UnaffectedCause
{
    OneHitKo,
    ForceFlee,
    StatusMove,
}

/// <summary>A move failed on a precondition and the generation says "… unaffected!". See GENERATION_SEAMS.md §2.</summary>
public record MoveUnaffected(
    string TargetName,
    int TargetId,
    string MoveName,
    UnaffectedCause Cause
) : BattleEvent;

/// <summary>A move failed and the generation says "It didn't affect …". See GENERATION_SEAMS.md §2.</summary>
public record MoveDidntAffect(string TargetName, int TargetId, string MoveName) : BattleEvent;

/// <summary>A move failed and the generation says "&lt;TARGET&gt; evaded attack!". See GENERATION_SEAMS.md §2.</summary>
public record MoveEvaded(string TargetName, int TargetId) : BattleEvent;

/// <summary>A sleep move on an already-asleep target: "… is already asleep!" (AlreadyAsleepText).</summary>
public record AlreadyAsleep(string TargetName, int TargetId) : BattleEvent;

/// <summary>A stat already at its cap — pokered's "Nothing happened!" (<see cref="StatCapAnnouncement.NothingHappened"/>).</summary>
public record ButNothingHappened(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>Splash resolved; <see cref="IBattleRules.SplashLine"/> picks its line.</summary>
public record SplashResolved(string CreatureName, int CreatureId, SplashLine Line) : BattleEvent;

/// <summary>FIGHT found no selectable move, so the player Struggles; <see cref="IBattleRules.NoMovesLeftLine"/> picks its line.</summary>
public record NoMovesLeft(string CreatureName, int CreatureId, NoMovesLeftLine Line) : BattleEvent;

/// <summary>Rest put its user to sleep; <paramref name="CuredStatus"/> picks "became healthy" over <see cref="IBattleRules.RestLine"/>.</summary>
public record Rested(string CreatureName, int CreatureId, RestLine Line, bool CuredStatus)
    : BattleEvent;

/// <summary>The user spent HP on a Substitute with <paramref name="SubstituteHp"/> HP: "It created a SUBSTITUTE!".</summary>
public record SubstituteCreated(string CreatureName, int CreatureId, int SubstituteHp)
    : BattleEvent;

/// <summary>The user spent HP on a Substitute with <paramref name="SubstituteHp"/> HP: "&lt;USER&gt; made a SUBSTITUTE!".</summary>
public record SubstituteMade(string CreatureName, int CreatureId, int SubstituteHp) : BattleEvent;

/// <summary>A Substitute was already up: "&lt;USER&gt; has a SUBSTITUTE!".</summary>
public record SubstituteAlreadyUp(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>The user couldn't pay the HP cost: "Too weak to make a SUBSTITUTE!".</summary>
public record SubstituteTooWeak : BattleEvent;

/// <summary>An incoming hit was soaked by the creature's Substitute (the user took no damage).</summary>
public record SubstituteAbsorbedHit(string CreatureName, int CreatureId, int SubstituteHpAfter)
    : BattleEvent;

/// <summary>A Substitute broke: "&lt;TARGET&gt;'s SUBSTITUTE broke!".</summary>
public record SubstituteBroke(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>A Substitute broke: "&lt;TARGET&gt;'s SUBSTITUTE faded!".</summary>
public record SubstituteFaded(string CreatureName, int CreatureId) : BattleEvent;

public record DamageDealt(
    string TargetName,
    int TargetId,
    int Damage,
    double TypeEffectiveness,
    int HpAfter,
    int HpMax,
    bool IsCrit = false,
    // Dev Mode: the move's non-crit low–high for this hit (DamageCalculator.EstimateRange). Always filled by the
    // engine; the web emitter drops it unless the server's Dev Mode flag is on, so prod clients never see it.
    int? MinDamage = null,
    int? MaxDamage = null,
    bool PrintsCritLine = false,
    bool PrintsOneHitKoLine = false,
    bool PrintsEffectivenessLine = true,
    HitLineWording Wording = HitLineWording.Short
) : BattleEvent;

/// <summary>The crit, one-hit KO and effectiveness lines of a hit a Substitute soaked. See GENERATION_SEAMS.md §2.</summary>
public record SoakedHitReport(
    string TargetName,
    int TargetId,
    bool PrintsCritLine,
    bool PrintsOneHitKoLine,
    double TypeEffectiveness,
    bool PrintsEffectivenessLine,
    HitLineWording Wording
) : BattleEvent;

public record RecoilDamage(string SourceName, int SourceId, int Damage, int HpAfter) : BattleEvent;

public record MultiHitCompleted(int Hits, MultiHitLine Line) : BattleEvent;

public record CoinsScattered(string SourceName, int SourceId, int Amount) : BattleEvent;

// --- Items (using a bag item in battle) ---
/// <summary>A bag item was used on a creature this turn (e.g. "Used POTION on PIKACHU"). Emitted before
/// the item's effect events (Healed / StatusCleared / StatStageChanged / PpRestored).</summary>
public record ItemUsed(string ItemName, string TargetName, int TargetId, string? TrainerName = null)
    : BattleEvent;

/// <summary>A PP-restore item refilled a move's PP. One per move restored (Elixir restores all four).</summary>
public record PpRestored(string CreatureName, int CreatureId, string MoveName, int PpAfter)
    : BattleEvent;

/// <summary>Why an item use was refused; picks the line the client prints.</summary>
public enum ItemUseFailure
{
    /// <summary>"It won't have any effect!"</summary>
    NoEffect,

    /// <summary>"The trainer blocked the BALL!"</summary>
    BlockedByTrainer,
}

/// <summary>An item selection was refused; nothing is consumed.</summary>
public record ItemUseFailed(string ItemName, ItemUseFailure Cause = ItemUseFailure.NoEffect)
    : BattleEvent;

/// <summary>A ball caught the foe; the fight ends without it acting. See GAME_LOOP.md §2 (Outcome).</summary>
public record CreatureCaught(string Name, int Id) : BattleEvent;

/// <summary>A Revive / Max Revive restored a fainted party member from 0 to <paramref name="HpAfter"/> HP
/// (<paramref name="HpRestored"/> gained). The member stays benched, so its bar isn't a nameplate — a
/// <see cref="PartyUpdated"/> snapshot follows to repaint the roster panel.</summary>
public record Revived(string CreatureName, int CreatureId, int HpRestored, int HpAfter)
    : BattleEvent;

// --- Status conditions ---
public record StatusApplied(string TargetName, int TargetId, StatusCondition Status) : BattleEvent;

public record StatusDamage(
    string TargetName,
    int TargetId,
    int Damage,
    StatusCondition Source,
    int HpAfter
) : BattleEvent;

public record StatusCleared(string CreatureName, int CreatureId, StatusCondition WasStatus)
    : BattleEvent;

public record ActionBlocked(string CreatureName, int CreatureId, StatusCondition Reason)
    : BattleEvent;

// --- Confusion (pseudo-status — separate from StatusCondition enum) ---
public record ConfusionStarted(string TargetName, int TargetId) : BattleEvent;

// RedundantConfuseAnnouncement.AlreadyConfused: "… is already confused!".
public record ConfusionAlready(string TargetName, int TargetId) : BattleEvent;

// The generic "But it failed!" line (pokered ConditionalPrintButItFailed) — Gen 1's message for a dedicated
// confusion move (Confuse Ray / Supersonic) that fails on an already-confused target.
public record MoveFailed : BattleEvent;

public record MirrorMoveFailed(string AttackerName, int AttackerId) : BattleEvent;

public record ConfusionMessage(string CreatureName, int CreatureId) : BattleEvent;

public record ConfusionDamage(string CreatureName, int CreatureId, int Damage, int HpAfter)
    : BattleEvent;

public record ConfusionCleared(string CreatureName, int CreatureId) : BattleEvent;

// --- Stat stages ---
public record StatStageChanged(
    string CreatureName,
    int CreatureId,
    string Stat,
    int Delta,
    int NewStage
) : BattleEvent;

public record HazeClearedStages(HazeLine Line) : BattleEvent;

// --- Drain / healing ---
public record DrainHealed(string SourceName, int SourceId, int HealAmount, int HpAfter)
    : BattleEvent;

/// <summary>A self-heal move (Recover, Soft-Boiled) restored HP to the user.</summary>
public record Healed(string CreatureName, int CreatureId, int HealAmount, int HpAfter)
    : BattleEvent;

// --- Mimic (the move) ---
public record MimicLearned(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

/// <summary>The user's Mimic asks which target move to copy; <paramref name="Moves"/> are in slot order.</summary>
public record MimicChoiceOffered(string CreatureName, int CreatureId, IReadOnlyList<string> Moves)
    : PromptEvent;

// --- Transform / Conversion (identity & type mutation) ---
/// <summary>The user copied the target's species, types, stats and moveset (Transform). <paramref name="IntoSpeciesId"/>
/// is the species the user became — the client morphs the transforming side's sprite to it.</summary>
public record TransformedInto(
    string CreatureName,
    int CreatureId,
    string TargetName,
    int TargetId,
    int IntoSpeciesId
) : BattleEvent;

/// <summary>Conversion changed the user's type; <see cref="Line"/> picks the wording.</summary>
public record ConvertedType(
    string CreatureName,
    int CreatureId,
    string TargetName,
    int TargetId,
    DamageType NewType,
    ConversionLine Line
) : BattleEvent;

// --- Reflect / Light Screen ---
public record ScreenApplied(string CreatureName, int CreatureId, string ScreenName) : BattleEvent;

/// <summary>A guard the side held ran out of turns. See GENERATION_SEAMS.md §2 (Guards).</summary>
public record GuardFaded(BattleSide Side, GuardEffect Effect) : BattleEvent;

// --- Focus Energy ---
public record FocusEnergyApplied(string CreatureName, int CreatureId) : BattleEvent;

// --- Bide ---
public record BideStoring(string CreatureName, int CreatureId) : BattleEvent;

public record BideUnleashed(string CreatureName, int CreatureId) : BattleEvent;

// --- Rage ---
public record RageBuilding(string CreatureName, int CreatureId) : BattleEvent;

// --- Leech Seed ---
public record LeechSeedApplied(string TargetName, int TargetId) : BattleEvent;

public record LeechSeedDamage(string DrainedName, int DrainedId, int Damage, int HpAfter)
    : BattleEvent;

public record LeechSeedHealed(string HealedName, int HealedId, int Amount, int HpAfter)
    : BattleEvent;

// --- Recharge (Hyper Beam) ---
public record Recharging(string CreatureName, int CreatureId) : BattleEvent;

// --- Binding (Wrap, Bind, Clamp, Fire Spin) ---
public record BindingStarted(string TargetName, int TargetId, string MoveName, TrapStartLine Line)
    : BattleEvent;

public record BindingBlocked(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>A binder's later turn, announced as "attack continues!" in place of <see cref="MoveUsed"/>; the move still animates.</summary>
public record BindingContinues(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

// --- Flinch ---
public record FlinchBlocked(string CreatureName, int CreatureId) : BattleEvent;

// --- Two-turn moves (Fly, Dig, SolarBeam…) ---
/// <summary>A charge turn's line; <paramref name="OutOfReach"/> is where this charge puts the user. See SPRITE_PRESENTATION.md §1.3.</summary>
public record ChargingUp(
    string CreatureName,
    int CreatureId,
    string MoveName,
    SemiInvulnerability OutOfReach
) : BattleEvent;

// --- Rampage (Thrash, Petal Dance) ---
/// <summary>A locked rampage turn announced as "is thrashing about!" in place of <see cref="MoveUsed"/>; the move still animates.</summary>
public record RampageContinues(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

// --- Crash damage (Jump Kick / Hi Jump Kick miss) ---
public record CrashDamage(string SourceName, int SourceId, int Damage, int HpAfter) : BattleEvent;

// --- Disable (the move) ---
public record MoveDisabled(string TargetName, int TargetId, string MoveName) : BattleEvent;

public record MoveReEnabled(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

public record MoveIsDisabled(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

// --- Mist (the move) ---
public record MistApplied(string CreatureName, int CreatureId) : BattleEvent;

public record StatDropBlocked(string CreatureName, int CreatureId) : BattleEvent;

// --- Creature ---
public record CreatureFainted(string Name, int Id) : BattleEvent;

/// <summary>A creature fled a wild battle, ending it instead of <see cref="BattleEnded"/>; see GAME_LOOP.md §2 (Outcome).</summary>
public record CreatureFled(string Name, int Id, bool IsPlayer, string MoveName) : BattleEvent;

// --- Forced switch on faint (Encounter Logic Phase 4 Stage 3) ---
/// <summary>The player's active creature fainted <em>but the party still has a live bench member</em>, so the run
/// does not end — the player must send in a replacement. A blocking event: <see cref="Battle"/> awaits the pick via
/// <see cref="IBattleInput.ChooseSwitchInAsync"/> before continuing (against the same enemy), so the client raises
/// the forced (non-dismissable) switch-in modal here. Carries the current roster snapshot (the members to pick
/// from — the fainted one reads HP 0 and is not a valid target) and the <paramref name="FaintedName"/> that just
/// dropped. This is a <em>forced</em> faint-switch; voluntary in-battle switching is a separate, later feature.</summary>
public record SwitchInOffered(
    IReadOnlyList<PartyMemberInfo> Party,
    string FaintedName,
    int FaintedId
) : PromptEvent;

/// <summary>A replacement creature was sent in after the active one fainted (the forced faint-switch). It battles
/// the same enemy from the next turn. Carries the incoming creature's <paramref name="SpeciesId"/> (the client
/// swaps the player sprite), <paramref name="Name"/> (the nameplate + the player/enemy side split for later
/// events), its <paramref name="Level"/> (the nameplate level — <see cref="TurnStarted"/> carries no level), and
/// its current HP / status (the nameplate bars). Followed by a <see cref="PartyUpdated"/> snapshot (with the new
/// active creature flagged and the fainted member at HP 0).</summary>
public record CreatureSwitchedIn(
    string Name,
    int Id,
    int SpeciesId,
    int Level,
    int Hp,
    int MaxHp,
    StatusCondition Status
) : BattleEvent;

/// <summary>The amount of XP a creature earned from a win — emitted once per earning creature, before that
/// creature's <see cref="LeveledUp"/> event, so the client can show the gain and begin filling the XP bar.
/// <para><paramref name="OnBench"/> marks an award earned by a creature that is not the one on the field — either
/// a participant that fought and was switched back out (earning the same share as the finisher), or a
/// never-deployed member paid the innate party Exp-Share (<see cref="RunRules.BenchXpShare"/>). Both are
/// announced this way so the text log names every party member that gained XP, not just the one on the field.
/// The client must log the gain but must NOT move the active creature's XP bar for it; only the on-field
/// creature drives that bar.</para></summary>
public record ExperienceGained(
    string CreatureName,
    int CreatureId,
    int Amount,
    bool OnBench = false
) : BattleEvent;

/// <summary>A creature grew, by one level or several. Carries the new level's bar parameters (<paramref name="XpThisLevel"/> /
/// <paramref name="XpToNextLevel"/>), the resulting stat totals (<paramref name="Stats"/>) and the per-stat
/// gains since the old level (<paramref name="StatGains"/>) so the client can refill the bar and show the Gen 1
/// level-up stat panel. A multi-level award emits one, for the final level.
/// <para><paramref name="OnBench"/> marks a level-up earned by a party member that is <em>not</em> the creature
/// on the field — either a participant that fought and was switched back out (levelling off its equal share of
/// the participation split) or a never-deployed member levelled by the innate Exp-Share. The client shows the
/// same attributed stat panel + fanfare for it, but must NOT move the active creature's nameplate level / XP
/// bar — only the on-field creature drives those.</para></summary>
public record LeveledUp(
    string CreatureName,
    int CreatureId,
    int NewLevel,
    int XpThisLevel,
    int XpToNextLevel,
    StatBlock Stats,
    StatBlock StatGains,
    bool OnBench = false
) : BattleEvent;

/// <summary>An evolution is offered between encounters (after a level-up crosses the threshold). A blocking
/// event: the run loop awaits the player's allow/cancel decision via
/// <see cref="IBattleInput.ConfirmEvolutionAsync"/> before continuing, so the client raises the evolution
/// modal here. Carries both names + the from/to species ids so the modal can show the creature and what it
/// would become. On allow, <see cref="CreatureEvolved"/> follows; on cancel, <see cref="EvolutionCancelled"/>.</summary>
public record EvolutionOffered(
    string FromName,
    string ToName,
    int CreatureId,
    int FromSpeciesId,
    int ToSpeciesId
) : PromptEvent;

/// <summary>An evolution that can't be cancelled is starting; <see cref="CreatureEvolved"/> follows at once.</summary>
public record EvolutionStarted(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>The player declined an offered evolution (Gen 1 B-cancel). The creature keeps its current form;
/// it will be offered again at the next level-up while still eligible. Drives the "stopped evolving" line.</summary>
public record EvolutionCancelled(string CreatureName, int CreatureId) : BattleEvent;

/// <summary>The player's creature evolved between encounters. Carries both the old and new names plus the
/// <paramref name="FromSpeciesId"/>/<paramref name="ToSpeciesId"/> so the client can morph the sprite
/// (old → silhouette → new) — the same id-driven approach as <see cref="TransformedInto"/>. Emitted in the
/// run loop after a win's level-ups resolve, before any evolution move-learning. Followed by the evolved
/// form's <see cref="MoveLearned"/> events, if any.
/// <para><paramref name="ToName"/> is the creature's live display name <b>after</b> <c>EvolveTo</c> — a
/// nickname survives evolution (docs/TODO.md — Creature Naming), so it is <b>not</b> necessarily the evolved
/// species' own name, and other client state (identity retargeting) keys off it deliberately.
/// <paramref name="ToSpeciesName"/> is the evolved species' own name regardless of nickname — the one-time
/// "X evolved into Y!" announcement uses it, so a nicknamed creature still names the species it became instead
/// of repeating its own nickname (found by `pr-review`, 2026-09-14).</para></summary>
public record CreatureEvolved(
    string FromName,
    string ToName,
    int CreatureId,
    int FromSpeciesId,
    int ToSpeciesId,
    string ToSpeciesName
) : BattleEvent;

// --- Learnset (level-up move learning) ---
/// <summary>The creature learned a new move — either into a free slot, or after a replacement. Drives the
/// canonical "{NAME} learned {MOVE}!" line.</summary>
public record MoveLearned(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

/// <summary>The creature levelled into a move but its four slots are full, so the player must choose a move to
/// forget (or decline). A blocking event: the battle loop awaits the player's decision via
/// <see cref="IBattleInput.ChooseMoveToForgetAsync"/> before continuing. Carries the current move names so the
/// UI can present the choice.</summary>
public record MoveReplacementRequired(
    string CreatureName,
    int CreatureId,
    string NewMoveName,
    IReadOnlyList<string> CurrentMoves
) : PromptEvent;

/// <summary>A move was forgotten to make room for a new one — emitted just before the paired
/// <see cref="MoveLearned"/>. Drives the "{NAME} forgot {MOVE}!" line.</summary>
public record MoveForgotten(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

/// <summary>The player declined to learn the offered move (kept the current four). Drives the
/// "{NAME} did not learn {MOVE}." line.</summary>
public record MoveLearnDeclined(string CreatureName, int CreatureId, string MoveName) : BattleEvent;

// --- TM/HM (move-teach rewards) ---
/// <summary>A picked <see cref="MoveTeachRewardOption"/> is ready to be assigned: the move's display stats (so
/// the client can show them alongside the picker, not just on the reward card that preceded this) and a "teach
/// to a Pokémon?" screen — every current party member, each flagged <see cref="MoveTeachCandidateInfo.Able"/>
/// up front (a roguelite QoL improvement over real Gen 1, which only tells you afterward — see
/// `ENCOUNTER_DESIGN.md` §5.1). A blocking event: the run awaits the player's pick via
/// <see cref="IBattleInput.ChooseMoveTeachTargetAsync"/>
/// before continuing. Followed by the same <see cref="MoveLearned"/> / <see cref="MoveReplacementRequired"/> /
/// <see cref="MoveForgotten"/> / <see cref="MoveLearnDeclined"/> events a level-up learn already emits — the
/// forget-a-move flow is shared, not duplicated.</summary>
public record MoveTeachTargetRequired(
    string MoveName,
    int Power,
    int Accuracy,
    DamageType DamageType,
    AttackType AttackType,
    int Pp,
    IReadOnlyList<MoveTeachCandidateInfo> Candidates
) : PromptEvent;

/// <summary>A picked <see cref="StoneRewardOption"/> needs its target; every member is flagged able or not.</summary>
public record StoneTargetRequired(
    string StoneName,
    IReadOnlyList<MoveTeachCandidateInfo> Candidates
) : PromptEvent;

/// <summary>One party member's legality for a move-teach or stone offer — the client's ABLE/NOT ABLE row. Mirrors
/// <see cref="PartyMemberInfo"/> (species/name/level/HP/status for the card) plus <see cref="Able"/>, which
/// <see cref="MoveTeachRewardOption.AbleBySlot"/> already decided at roll time (species' real Machine learnset
/// + not already known) — this event just carries that verdict alongside the live roster snapshot so the
/// picker never has to ask twice.</summary>
public record MoveTeachCandidateInfo(
    int SpeciesId,
    string Name,
    int Id,
    int Level,
    int Hp,
    int MaxHp,
    StatusCondition Status,
    bool Able
);
