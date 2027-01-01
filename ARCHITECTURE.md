# ARCHITECTURE.md

> **Status: DRAFT (2026-06-12).** Section 1 + the §2 decision entries are first-pass — we're filling /
> double-checking each together. The `Why` lines still being confirmed are marked `<!-- confirm -->`.

This is the **decision log** for the battle engine: the *why* behind the structure, and the index that
routes to the specialized reference docs for the *what*. It deliberately does **not** restate them — when a
section bottoms out in mechanics, state, import mapping, or the seam contract, it links out (see §4).

---

## 1. System map

```
  IMPORT (one-shot)
  -----------------
    pokeapi.co --> PokeApiConnector --> moves.db / pokemon.db / items.db
                   (Gen-1 corrections applied here)

  RUNTIME
  -------
    moves.db  --(EF Core)--+
    pokemon.db --(EF Core)-+--> EncounterFactory --> builds Creatures
    items.db  --(EF Core)--+    (items.db: ItemService → the player's Bag)

    +------------------- creaturegame . core engine -------------------+
    |  BattleRunner --> Battle --> AttackAction                        |
    |       |                                                          |
    |       +-- delegates gen-variable rules --> Seams:                |
    |       |        IBattleRules . ITypeChart . IStatCalculator       |
    |       v                                                          |
    |  emits BattleEvent   (engine never does IO)                      |
    +--------------------------------+---------------------------------+
                                     | IBattleEventEmitter
                                     v
                        SignalRBattleEventEmitter   (event -> JSON)
                                     |
                                     v   SignalR  /hubs/battle
    +--------------- creaturegame.Web . React frontend ----------------+
    |  useBattleHub --> expandEvent   (pure: event -> actions + steps) |
    |                        |                                         |
    |            +-----------+-----------+                             |
    |            v                       v                             |
    |   reducer -> React DOM     timeline driver -> Phaser canvas      |
    +-----------------------------------------------------------------+
```

*(Input seams — `SignalRInput` for the player, `RandomMoveInput` for the enemy — and the test-only
`ConsoleBattleEventEmitter` are omitted from the map for readability; see §2.4 and §2.2.)*

**Four projects:** `creaturegame` (core engine, no entry
point), `creaturegame.Web` (ASP.NET host + React/Phaser frontend), `PokeApiConnector` (one-shot importer),
`tests/creaturegame.Tests` (xUnit). One developer tool, `tools/RunSimulator`, plays automatic runs on the real engine
and is not shipped (`docs/ENCOUNTER_DESIGN.md` §9).

### 1.1 Engine at a glance

**Data flow.** PokeApiConnector fetches Gen 1 Pokémon, moves (IDs 1–165), and the battle-usable items and evolution stones from
`pokeapi.co`, persisting them to `pokemon.db`, `moves.db`, and `items.db` (SQLite). The main app loads from those
databases via **Entity Framework Core** (`PokemonDbContext` / `MovesDbContext` / `ItemsDbContext`) using
`PokemonService` / `AttackService` / `ItemService`, constructs `Creature` instances with Gen 1 stat formulas, then
runs them through `Battle`. (Items have no `/generation` list endpoint, so their Gen 1 set is a hand-curated
roster — see `DATA_IMPORT.md` §4.5.)

**Battle system.** `Battle` drives a turn loop: each side submits an `IBattleAction` (`AttackAction`, or
`ItemAction` or `SwitchAction` when the player uses a bag item or switches). The player's item or switch runs before any move;
a trainer's item is an `ItemAction` too and takes the foe's move slot, when `IBattleRules.TrainerItemTiming` says
(`GENERATION_SEAMS.md` §2, Trainer items). The two sides' turns are then ordered by `IBattleRules.PlayerActsFirst`: the selected move's priority → stored Speed
(`STATE_MODEL.md` §2, Stored stats) → a coin flip. The `CanAct`/dead-target guards apply only to
`AttackAction`. `DamageCalculator` computes Gen 1 damage in integer steps, each rounded down: the level term ×
power × stored Attack ÷ Defense ÷ 50, capped at 997, + 2; then STAB, each defender type, and the roll r ÷ 255 (a crit
doubles the level; `GENERATION_SEAMS.md` → Damage formula). All generation-specific
rules — stat stage tables, crit formula, accuracy scale, freeze thaw, status damage rates — are delegated to
`IBattleRules`; `Gen1BattleRules` is the only implementation. Type effectiveness comes from `ITypeChart`;
`Gen1TypeChart` preserves Gen 1 quirks (Ghost → Psychic = 0×, Poison → Bug = 2×, no Steel/Dark/Fairy types, Ice →
Fire = 1×). Accuracy uses the Gen 1 0–255 internal scale; a roll of 255 always misses (1/256 bug).

**Key patterns.**
- **`ITypeChart`** — strategy interface; swap implementations to change the type effectiveness matrix.
- **`IBattleRules`** — strategy interface for all generation-variable mechanics: stat stage multipliers,
  accuracy/evasion scale, crit formula, freeze thaw, sleep duration, status damage rates.
  `Gen1BattleRules.Instance` is the singleton default everywhere.
- **`IBattleAction`** — encapsulates a single turn action, run by `ExecuteAsync()`. `AttackAction` (a
  move/Struggle), `ItemAction` (use a bag item) and `SwitchAction` are the implementations.
- **`IBattleInput`** — abstracts the side's turn choice (console, AI, UI). `ChooseMoveAsync` picks a move; the
  additive `ChooseTurnActionAsync` returns a `TurnChoice` (FIGHT `MoveTurnChoice` / ITEM `ItemTurnChoice`) and
  defaults to delegating to `ChooseMoveAsync`, so only the interactive player input offers the bag.
  `AutoSelectInput` is the current default.
- **`IItemEffect` / `ItemEffects`** — the item-effect registry, keyed by `ItemCategory` (the item-side analogue of
  `IMoveEffect` / `MoveEffects`): Heal, StatusCure, PpRestore, X-item, Revive, Ball. Item *amounts* are data (read off the
  `Item` row), and `IBattleRules.ItemTargetFor` says whom each category may target (§2.11). A ball acts on the foe, and only one with `Item.CatchesAlways` works (`ENCOUNTER_DESIGN.md` §4). A transient **`Bag`**
  (item-id → qty, not yet persisted) gates and is consumed by `ItemAction`.
- **`StatStages`** — class on `Creature`; holds per-battle Attack/Defense/Special/Speed/Accuracy/Evasion stages
  up to `IBattleRules.MaxStatStage` either way; cleared between battles. `Raise(stat, delta, limit)` / `Of(stat)` are the accessors.
- All DB reads use `AsNoTracking()` before upserts. All DB operations are async.
- Schema uses EF Core migrations (in `creaturegame/DB/Migrations/`). `EnsureDatabaseCreated()` calls
  `Database.Migrate()` — run `PokeApiConnector` on a fresh setup to create and populate the databases.

---

## 2. Decision log

Each entry: **Decision · Why · Where it lives.**

### 2.1 The three seams + "never branch on generation"
- **Decision:** every generation-variable rule is delegated to a strategy interface —
  `IBattleRules` (stat-stage tables, crit/accuracy formulas, status rates, durations…),
  `ITypeChart` (effectiveness matrix), `IStatCalculator` (stat formulas). Engine code **never** contains a
  `if (generation == 1)` branch; it asks the seam.
- **Why:** Gen 2+ becomes a new implementation, not a rewrite. A battle rule, number, formula or message goes behind a seam even when every generation checked so far agrees (`generation-seams.md` rule 4). Only out-of-battle or ancillary code may stay inline, with Mo's waiver (`TODO.md` §9).
- **Where:** `Combat/IBattleRules.cs` (+ `Gen1BattleRules`), `Combat/ITypeChart.cs` (+ `Gen1TypeChart`),
  `Creatures/IStatCalculator.cs` (+ `Gen1StatCalculator`). **Full contract + §5.0 checklist → `GENERATION_SEAMS.md`.**
- **Which set is selected:** `Generations/GenerationProfile.cs` + the `GenerationProfiles` registry — the
  composition point, chosen once per run and threaded from the web boundary like `Difficulty`. Extends the
  generation beyond battle math to content, region and presentation → `GENERATION_PROFILE.md`.

### 2.2 Event-sourced engine + emitter pattern
- **Decision:** the engine computes outcomes and **emits `BattleEvent` records**; it never writes to a
  console, socket, or UI. Output is the job of an `IBattleEventEmitter` implementation.
- **Why:** keeps the engine pure and testable (assert on the event stream, no IO), and lets the same battle
  drive multiple sinks — a SignalR payload for the web, text for a console, animation steps for the frontend.
- **The 3-way fan-out:** every event is hand-mapped in `SignalRBattleEventEmitter.MapEvent` (→ payload),
  `ConsoleBattleEventEmitter` (→ text, a `CG_BATTLE_LOG`-gated debug narrator), and frontend
  `timeline.ts expandEvent` (→ text + steps). All three legs are now guarded by `WebEventContractTests`: the
  SignalR leg by `EveryBattleEventMapsToItsOwnNamedClientEvent` (nothing maps to `"Unknown"`), and the TS leg
  by `EveryBattleEventHasATimelineArm` (every event has a `case` in `expandEvent`, so none falls through
  `default: {}`).
- **Creatures are identified by id, never by display name.** Two creatures can share a name (a wild PIDGEY
  against your PIDGEY; a drafted twin on the bench; two nicknamed alike), so a name can't say *which* creature an
  event is about — and the client used to route sprite FX / HP / status by comparing names, landing the enemy's
  hits on the player's sprite. Every `Creature` now carries an `Id`, minted per run by `RunState.Ids`
  (`CreatureIdSource`: a counter, not a Guid — the run promises same-seed → same event sequence) at the one place
  every run creature passes through (`RunDirector`: the starting party + the enemy / draft / boss-catch suppliers).
  It is stable across evolution, Transform and nicknaming. Every creature-referencing event carries an `…Id`
  beside its name (name = display text only), and the client (`timeline.ts` `side()`, `battleReducer.ts`,
  `playerIdentity.ts`) routes on the id. **Guards:** `WebEventContractTests` fails the build if any
  creature-naming property lacks an id sibling (`EveryCreatureNameOnTheWireHasAnIdSibling`) or projects one under
  the wrong name/value; a Vitest source guard fails if routing ever compares against a display name again.
  Inbound calls stay slot-keyed (already unambiguous). Full design + history → `docs/TODO_ARCHIVE.md` →
  *Creature Identity*. An unassigned id is `0`: only `RunDirector`-built runs assign ids, so a bare `Battle` in a
  test has `0/0` combatants — fine for engine assertions, but not something the client could route.
- **Where:** `Combat/BattleEvents.cs`, `Combat/IBattleEventEmitter.cs`, `creaturegame.Web/Battle/SignalRBattleEventEmitter.cs`,
  `ClientApp/src/battle/timeline.ts`.

### 2.3 Run layer vs battle layer (`BattleRunner` orchestration)
- **Decision:** a single `Battle` is one fight; the roguelite **run** is orchestrated above it by
  `BattleRunner` — the endless chain (persistent player, a fresh enemy built per encounter via an injected
  supplier), the Poké Center recovery node, cross-encounter status carry-over, and the single `RunEnded`
  summary. `Battle` itself knows nothing of "runs."
- **Why:** run-layer choices — full heal, wild level band — are generation-invariant, so they live here and
  are **not** behind an `IBattleRules` seam; the enemy supplier is a delegate so the DB/encounter-building
  concern stays in the web layer and core stays data-agnostic. <!-- confirm -->
- **Where:** `Combat/BattleRunner.cs`; enemies supplied by `creaturegame.Web/Battle/EncounterFactory.cs`.
  **Run loop / event model → `GAME_LOOP.md`.**

### 2.4 Turn-action & input seams (`IBattleAction` + `IBattleInput`)
- **Decision:** a turn is an `IBattleAction` (`ExecuteAsync`) — `AttackAction` (a move/Struggle),
  `ItemAction` (use a bag item), and `SwitchAction` (voluntary in-battle switch). The player's item or switch runs before any
  move; `IBattleRules.PlayerActsFirst` orders the two sides' slots. A trainer's item replaces the foe's move, when
  `TrainerItemTiming` says (`GENERATION_SEAMS.md` §2, Trainer items). A ball is an `ItemAction` that marks the foe caught (`BattleState.IsCaught`), and `Battle` ends the fight on the mark. *What a combatant
  decides* is an `IBattleInput`: `ChooseMoveAsync` picks a move, and the additive `ChooseTurnActionAsync`
  returns a `TurnChoice` (FIGHT `MoveTurnChoice` / ITEM `ItemTurnChoice` / SWITCH `SwitchTurnChoice`). Its
  default just delegates to `ChooseMoveAsync`, so `AutoSelectInput` / `RandomMoveInput` / the AI never need to
  know about items or switching — only the web's `SignalRInput` offers the bag/switch menu.
- **`Battle` validates every choice itself** (§7.6 V11; fix greenlit 2026-10-13, fallback over throwing 2026-10-14): a chosen move outside the moveset,
  out of PP or Disabled (`Creature.CanSelect`), like an illegal SWITCH or ITEM, falls back to the first selectable
  move, on both sides. The inputs validate too, so only a misbehaving input reaches it. Gen 1 re-prompts instead
  ("No PP left!"); that's a menu behaviour the client already enforces, so the engine fallback is a safety net,
  not the player-facing rule. Rejected: throwing (would end a live run over an input bug). True lock-ins
  (Rage, Thrash, charge turns) still bypass the check, as in Gen 1.
- **Why:** decouples "what the combatant decides" from "how the turn executes," so new action types and new
  deciders drop in without touching `Battle`'s turn loop. The additive default-interface-method keeps every
  non-interactive input untouched when a player-only choice (item, recovery, evolution) is added.
- **Item turn specifics (Gen 1):** the player's item **resolves before any move** — `Battle` runs it ahead of the two
  sides' turns (`IBattleRules.MenuActionTiming`). Lock-in/Struggle take precedence over
  the bag (a locked-in creature can't open the menu), and the per-action `CanAct`/dead-target guards apply
  only to `AttackAction`, so an item can be used while asleep/paralyzed (using it *is* the turn). The bag
  itself is a **transient `Bag`** (item-id → qty) — not persisted (per-run, §2.12).
- **Where:** `Combat/IBattleAction.cs` + `Combat/AttackAction.cs` + `Combat/ItemAction.cs`,
  `Combat/IBattleInput.cs` (the `TurnChoice` seam, + `AutoSelectInput` / `RandomMoveInput`), `Items/Bag.cs`,
  `creaturegame.Web/Battle/SignalRInput.cs`. **Item effects → §2.11.**

### 2.5 Database-per-domain split (`pokemon.db` + `moves.db` + `items.db`)
- **Decision:** data is partitioned by **overarching domain object** — Pokémon-world data in `pokemon.db`,
  move-world data in `moves.db`, item-world data in `items.db` — each with its own `DbContext`
  (`PokemonDbContext` / `MovesDbContext` / `ItemsDbContext`), service (`PokemonService` / `AttackService` /
  `ItemService`), and migration folder.
- **Why:** the split follows the natural object boundaries of the domain and is **extensible** — items proved
  the pattern: a new unique object domain gets its own database + context rather than being bolted onto an
  existing one, so each domain versions and imports independently. (Player save state will likewise be its own
  `save.db` / `PlayerDbContext` if and when it lands — currently deferred, §2.12.)
- **Where:** `DB/MovesDbContext.cs`, `DB/PokemonDbContext.cs`, `DB/ItemsDbContext.cs` (one file per context),
  `DB/Migrations/{Moves,Pokemon,Items}`.

### 2.6 Import-vs-runtime boundary (Gen-1 corrections happen at import)
- **Decision:** PokeAPI returns *modern* move data; all Gen-1 corrections (power/accuracy/type from
  `past_values`, the type-derived physical/special split, the hand-curated layer-2 secondary-effect fixes) are
  applied **once, at import**, in `MapToAttack`. The runtime engine trusts the DB.
- **Why:** the data layer answers "what are this move's Gen-1 numbers"; the seam answers "how does the engine
  apply them." Keeping corrections out of the engine preserves the gen-agnostic rule (2.1).
- **Where:** `PokeApiConnector/PokeAPI/MoveImport.cs`. **Full mapping → `DATA_IMPORT.md` §4.1/§5.5.**
- **Same rule for species data:** base stats are resolved *as of a generation* from PokeAPI's `past_stats`
  (`SpeciesStatResolver`) and base experience comes from a curated per-generation table
  (`SpeciesBaseExperience`, pokered-sourced; throws for a generation with no table); catch rate likewise
  (`SpeciesCatchRate`). The importer's generation-dependent limits live in `GenerationImportScope`, and a failed
  species or unsupported generation fails the run (non-zero exit). All are keyed by a generation
  **parameter**; the engine reads the single `BaseSpecial` column through the unchanged `IBattleRules`
  offensive/defensive-stat seam. **Full mapping → `DATA_IMPORT.md` §4.2.**

### 2.7 Web session lifecycle (SignalR + reconnect grace + blocking input)
- **Decision:** a run is a server-side `BattleRunner` task per `gameId`, owned by `GameSessionManager`. Player
  choices arrive as SignalR invocations that unblock a `SignalRInput` (TCS-based); the emitter resolves the
  *current* connection per-event so output follows a reconnect; a dropped connection starts a grace timer
  before the run is abandoned.
- **Why:** turn-based play is naturally "engine blocks awaiting input"; a per-event connection lookup +
  reconnect grace survives a transient network drop without losing the run.
- **Where:** `creaturegame.Web/Battle/GameSessionManager.cs`, `SignalRInput.cs`, `Hubs/BattleHub.cs`.
  **Run loop / event model → `GAME_LOOP.md`.**
- **Clock (2026-10-26):** the pending-session TTL and the reconnect grace read an injected `TimeProvider`
  (`TimeProvider.System` unless a test passes one), so `GameSessionLifecycleTests` drive both with
  `FakeTimeProvider` and no real waits. The grace timer is a `TimeProvider.CreateTimer`, not `Task.Delay` +
  `ContinueWith`: a fake clock fires a timer callback synchronously inside `Advance`, whereas `Task.Delay`'s
  continuation would run later on the pool and race the assertion. Reconnect cancels the token, which disposes the
  timer. The battle holds the armed timer in a field, because a system timer nothing references can be collected
  before it fires (the fake-clock tests cannot catch that); a natural fire disposes the timer and its token. An
  unclaimed session is evicted once it is *older than* `PendingSessionTtl` (2 min; strict, so one aged exactly 2 min
  is kept), checked on each new registration.
- **Unknown item id (ruled 2026-10-26):** a `UseItem` naming an item not in the run's catalog is answered as FIGHT
  with the first usable move, the same fallback as an out-of-range move slot. It is intended: only a malformed or
  stale client sends it, and it never strands the turn handshake.
- **Hosting corollary (live bug, fixed 2026-07-23):** because session state is a `ConcurrentDictionary` in one
  process — not a shared/external store — the Fly deployment must stay **single-machine**. `flyctl deploy`
  defaults to `--ha=true`, which maintains 2 machines per process group for redundancy; with 2 machines, Fly's
  proxy can route a plain REST call (e.g. `GET /api/game/{id}/player`, CHECK POKEMON) to the machine that never
  saw that run's `/start` call, 404ing it — the live SignalR connection stays fine because it's pinned to one
  machine for its whole lifetime, so only stateless follow-up requests were affected. Fixed by pinning
  `--ha=false` in `.github/workflows/fly-deploy.yml`. This constraint stands until session state is
  externalized into `save.db` (deferred by decision — §2.12; `docs/TODO.md` §9, parked design in `docs/TODO_ARCHIVE.md`).
- **Health-check switch (2026-10-11):** `/healthz` always exists, but the Fly `[[http_service.checks]]` block lives in
  `fly.healthcheck.toml`, not `fly.toml`, because Fly bills by usage. It is **off by default**; set the GitHub repo
  variable `FLY_HEALTH_CHECK` = `on` (Settings → Variables) and the next RC deploy appends it to `fly.toml`. No commit.
- **Live-state reads corollary (2026-10-10):** REST endpoints (`/player`, `/bag`, `/party`) read run state on a
  request thread, without a lock, while the run loop writes it. Each collection they enumerate is therefore
  safe against a concurrent write: `Bag` is a `ConcurrentDictionary`, and `Creature.MoveSet` and `Party.Members`
  are copy-on-write (a mutation builds a new list and swings the reference, so a reader keeps the snapshot it
  took; the party swaps its members and lead index as one, because the PC can shrink it). A read may be one tick stale, but never throws "Collection was modified". A new run-state collection
  that an endpoint reads must follow the same rule.
- **Session resume corollary (2026-09-14):** the mechanism above only survives a *transient network drop while
  the SPA stays mounted* — the reconnecting client's React state was never lost, so a re-resolved connection is
  all it needs. A **full SPA remount** (a hard refresh, a closed/reopened tab, a bookmarked `/battle` URL) is a
  different case: the client has no `gameId` to reattach with unless it persisted one, and even once reattached
  its view state restarts at `initialState` with no live battle events queued to move it forward. Three additions
  close that gap, all client-scoped (no `save.db`, no server persistence beyond the existing in-memory run):
  - **Client-side `gameId` persistence.** `ClientApp/src/utils/activeGame.ts` persists `{gameId, species, level,
    generation, mode}` to `localStorage` on run start. `BattleScreen` falls back to it when react-router nav state is
    empty (the remount case: every in-app navigation to `/battle` carries state), reading it once per nav state so a
    later navigation can't pull the saved run in mid-battle. `TitleScreen` offers a **Continue** button from it and reads
    it on every mount, since a run can start or end between visits. The entry has the same shape as the nav state, so a
    load needs no special case. An optional `lead: {name, level}` follows the run's current lead:
    `BattleScreen` writes it from each party snapshot, only into an entry for the same `gameId` and only when it
    changed, and never after another window took the run over. The button shows it, or the starter when it is missing
    (2026-12-15). Asking the server from the Title screen was rejected: a request, a late-changing label and a failure
    case. Browser-local only, like `utils/settings.ts` — bounded by however long the server keeps the run alive
    (below), not a durability guarantee.
  - **Reject, don't silently attach, an unknown/expired `gameId`.** `GameSessionManager.AttachConnection` now
    returns whether it actually attached to something; `BattleHub.OnConnectedAsync` throws `HubException` on
    `false` instead of leaving the connection bound to nothing. Because that exception fires *after* the
    transport handshake completes, the client's `conn.start()` promise **resolves**, not rejects — so the
    client (`useBattleHub.ts`) also registers `conn.onclose(...)`, the actual signal for this case (and for
    automatic-reconnect finally giving up on a connection that *had* been live). Both funnel through one
    guarded bounce (clear the persisted entry, route to Title with a notice) — guarded by a per-effect
    `torndown` flag so an intentional teardown (QUIT, run end, unmount, React StrictMode's dev-only
    double-invoke of this same effect) never fires it.
  - **Replay the state-establishing events a full remount lost.** `SignalRBattleEventEmitter` caches the most
    recent event in each of three lifetimes as they pass through — map-scoped (`RegionMapRevealed`, replaced
    by the next Story leg's map, which also drops the biome and route below it), biome-scoped (`BiomeEntered`/`BiomeNodePlanRevealed`, replaced each new biome), and
    battle-scoped (`BattleStarted`/`TurnStarted`, cleared on `BattleEnded`/`RunEnded` so a between-encounter
    reconnect doesn't replay a just-finished fight) — each of which otherwise fires exactly once, to whichever
    connection was current at the time. `GameSessionManager.ReEstablishClient` (the reconnect branch's two-call
    sequence, pulled out so it's independently testable) re-echoes the presentation event then calls
    `ReplayLastKnownState()`, re-sending whatever's cached to the connection that's now current.
  - **The one open blocking prompt is cached too, and replayed last.** The blocking prompts share a
    `PromptEvent` base record; the emitter keeps a single slot for the open one (a run has at most one) and
    `ReplayLastKnownState()` re-sends it after the other cached events, so a refresh or blip mid-prompt brings the
    modal back and the parked run can be answered. A shop's cached `ShopOffered` is rewritten on each
    `ShopItemPurchased`, so a replay shows the current balance, and an open PC's `StorageOffered` on each
    `StorageChanged`. The slot is cleared on the **run thread**, by
    `SignalRInput.PromptAnswered` once the run consumes the answer (after each await, and in `RepeatingPrompt.CloseIfDone`),
    never from the hub's `Set*`: the TCSs run continuations asynchronously, so a hub-thread clear could land after
    the run emitted the *next* prompt (reward pick → `MoveTeachTargetRequired`) and wipe it. `RunEnded` clears it
    as a backstop. **Accepted:** a replay in the instant between the handshake completing and the run clearing
    shows a modal for an answered prompt (its answer is dropped); and a prompt raised mid-battle replays behind
    the battle's last `TurnStarted`, whose fainted creature the emitter has set to 0 HP (R1d-d) while other HP
    changes of that last turn stay pre-turn. Design → `docs/RECONNECT_RESILIENCE.md` R1d-a, R1d-d.
  - **Replay order and the route snapshot (R1d-d).** `ReplayLastKnownState()` sends: `RunBadgesSnapshot` (only once a badge is won), region map, biome, node plan,
    `RunMapSnapshot`, `BattleStarted`, `TurnStarted`, open prompt. `RunMapSnapshot { routePath, nodesEntered,
    restReached, currentNodeKind, currentTrainerClass }` is a transport notice outside the event model (like `RunFaulted`), absolute
    raw facts the emitter collects from `BiomeEntered` / `RunNodeEntered` / `RecoveryOffered` / `StorageOffered`; it is sent only once a
    biome has been entered, and it sits before `BattleStarted` so the client knows the current stop before the replayed
    battle expands. The client applies it as an ordered timeline step (idempotent, so refresh and blip alike); the pin
    is derived client-side. `BattleStarted.PlayerSpeciesId` (required) feeds the reducer's `playerSpeciesId`; on
    `CreatureSwitchedIn` the emitter rewrites the cached `BattleStarted`'s player name, id and species, and on
    `CreatureFainted` it zeroes that creature's HP in the cached `TurnStarted`.
  - **A modal answer must not be lost in transit, and the shop's and the PC's answers can overlap.**
    Every blocking prompt parks the run on a `SignalRInput` handshake that the hub's answer completes, and an
    answer arriving with no handshake pending is dropped (right for a stray double-click on a one-shot prompt).
    Two real holes, both fixed with the smallest mechanism rather than a prompt-id protocol (every prompt
    event, hub method and client callback would change, and it still wouldn't re-open prompts after a refresh):
    (1) **Client:** the answer used to hide the modal and *then* call `invoke`, which SignalR rejects while the
    connection is reconnecting — the answer was lost, the modal was gone, and the server stayed parked on a
    prompt the player could no longer see. `hooks/answerPrompt.ts` (`submitPromptAnswer`) still hides at once
    but dispatches `RESTORE_PROMPT` if the send rejects, so the player can answer again; the reducer restores
    only into an *empty* slot, so a newer prompt of the same kind that arrived meanwhile is never overwritten.
    Turn answers (move/switch/item) need no restore — the reconnect replay re-sends the cached `TurnStarted`.
    (2) **Server:** the shop loop awaits once per buy/leave, so a BUY and a LEAVE reaching the server back to
    back could land in the gap between one handshake completing and the next starting; LEAVE was dropped and
    the loop waited forever on a modal the client had already closed. `RepeatingPrompt`, which the shop and the PC
    share, therefore parks such an answer in a small lock-guarded backlog that the next ask serves in
    arrival order. The backlog accepts answers only while a shop is open (from its first prompt until a LEAVE
    is consumed, or `Cancel`) and is cleared on LEAVE, so a stray click on the closing modal can never leak into
    the *next* shop's first prompt. The one-shot handshakes keep drop-when-nothing-pending: queueing there
    would let a stale answer be consumed by an unrelated later prompt of the same type.
    **Accepted trade-off:** the restore assumes a rejected `invoke` means the server never got the answer, but
    SignalR also rejects a call that was already sent when the connection closes before the reply. Then the
    server consumed the answer and the client re-opens a modal that is no longer live. This is mostly harmless
    (a one-shot answer to it is dropped; a shop BUY is dropped because the shop is closed), but it is exactly
    the case a prompt-id protocol would have covered — it was accepted for the same cost reason as above.
  - **A crashed run is reported by a transport-level `RunFaulted`, not a `BattleEvent`.** `GameSessionManager`'s
    run-task catch-all removes the session, so `SignalRBattleEventEmitter.SendRunFaulted()` tells the current
    connection first; `useBattleHub` clears the active game and bounces to Title with a notice (same exit as a
    failed resume). It deliberately bypasses the event model: never cached, so never replayed, and the server does
    not close the socket.
  - **A second window on the same run displaces the first with a transport-level `SessionTakenOver`.** When
    `AttachConnection` repoints a session to a new connection id, `SendSessionTakenOver(previous)` goes to the
    *displaced* connection. It is the only notice not addressed to the current one. The old window stops its
    connection and shows a blocking panel, and it keeps the shared saved game. After a refresh or a blip the notice
    reaches a dead connection and does nothing (`RECONNECT_RESILIENCE.md` R1d-c).
  - **The reconnect replay is idempotent on the client, and its server cache clears on a flee.** The server
    replays on *every* (re)connect because it cannot tell a refresh (fresh client state — needs the replay) from a
    transport blip (state intact — the replay is harmful: a second `BattleStarted` bumps the encounter index, a
    second `BiomeEntered`/`BiomeNodePlanRevealed` duplicates the route path and resets the pin). So the *client*
    decides: `battle/replayDedupe.ts` skips a `BattleStarted` whose `enemyId` is already on screen (creature ids are
    unique per instance) and a `BiomeEntered`/plan for a biome it already accepted. The biome/plan check reads
    *arrival-order* refs, not reducer state, because state lags arrival behind the animation queue (§2.8) and a
    genuine plan can land while the previous biome's is still in state. A replayed `RecoveryOffered` /
    `MoveReplacementRequired` / `EvolutionOffered` is skipped while that prompt is still open, so its intro is not
    logged twice (`RECONNECT_RESILIENCE.md` R1d-e). `TurnStarted` is never skipped — re-applying
    it is the designed self-correction. Server side, `CreatureFled` clears the battle-scoped cache like
    `BattleEnded` (a flee emits no `BattleEnded`, so the finished battle used to be revived with a dead move
    menu). `ReconnectGrace` is 60 s, sized to outlast the client's `withAutomaticReconnect()` default schedule
    (0/2/10/30 s → last attempt ≈42 s after the drop), which the old 40 s did not.
  - **E2E blips the connection through a Dev-Mode hub method.** `BattleHub.DropConnection` cuts the transport
    (`HttpContext.Abort()`; a hub-level `Context.Abort()` closes with reconnecting forbidden, so the client would
    give up instead); with Dev Mode off it throws a `HubException` worded like a missing method, so production
    never offers it. The client reaches it only under `?e2e=1` (`window.__cgHub`, `useBattleHub`), which also
    counts finished reconnects and records received event types so a spec can wait for the replay to land. A
    server-side abort, not `context.setOffline`, which would wait out SignalR's 30 s client timeout
    (`RECONNECT_RESILIENCE.md` R1d-f).
  - **E2E reaches a party of two by a Dev-Mode `forceDraft`, not by a seed walk.** A themed draft is the only way
    the party grows past one, and it is gated on every 3rd win × a 55% roll (`DraftCalculator`). A spec that needs
    a switchable turn (`voluntary-switch.spec.ts`) therefore walked seeds hoping one survived to win 3 and rolled
    the offer — and, since a seed fixes only the server's RNG stream while the client's click timing draws from
    it, a run that wiped after two wins (a Lv30 lead against a boss's critical hit) never saw a draft at all; the
    walk exhausted 8, then 16, seeds standalone. `StartGameRequest.ForceDraft` (client: `?forceDraft=1` on the
    seeded `/select` URL) makes `EncounterFactory.BuildDraftSupplier(forceOffer: true)` skip the cadence + roll,
    so the offer fires on the first win and the only variance left is whether the lead wins battle one. It is a
    *request, not a grant*: `GameSessionManager.RegisterSession` stores `forceDraft && devMode.Enabled`, so
    against a production backend (Dev Mode off — the Dockerfile's `Production`, no `DevMode__Enabled`) the flag is
    inert, the same server-side gate every other dev endpoint uses; `e2e.ps1`/`test.ps1 -StartStack` set
    `DevMode__Enabled` explicitly and the spec asserts `/api/dev/status` first so a non-dev backend fails with a
    clear message instead of an unexplained seed-walk exhaustion. The fought-species pool guardrail still applies
    (an empty pool never yields a dead offer). Rejected alternative: a dev endpoint that adds a party member to a
    live run — the run loop mints creature ids (`CreatureIdSource`), so an out-of-band add would bypass id minting.
    `StartGameRequest.MasterBall` (`?masterBall=1`) follows the same gate and puts a Master Ball in the starting bag,
    so the acquisition spec can throw one on turn 1 instead of walking to a rare Boss drop. `StartGameRequest.ForceStone`
    (`?forceStone=1`) follows it too and puts a stone card on every reward while the party can use one.
  - **Where:** `ClientApp/src/utils/activeGame.ts`, `utils/startRun.ts` (saves the run), `pages/BattleScreen.tsx`,
    `pages/TitleScreen.tsx`, `hooks/useBattleHub.ts`; `creaturegame.Web/Battle/GameSessionManager.cs`
    (`AttachConnection`, `ReEstablishClient`), `SignalRBattleEventEmitter.cs`, `Hubs/BattleHub.cs`. Full
    feature history (including two real bugs found live during manual verification — the remount deadlock this
    replay closes, and the `onclose` gap above) → `docs/TODO_ARCHIVE.md` → "Session Resume".

### 2.8 Frontend animation timeline (pure expand + driver, Phaser/React isolation)
- **Decision:** backend events become UI in two stages — a **pure** `expandEvent` maps each event to immediate
  `now` actions + an ordered list of `steps`, and a small queue-draining driver (`useBattleTimeline`) plays the
  steps, owning *all* timers and the Phaser bridge. View state is a `useReducer`; canvas rendering is isolated
  behind a `mitt` event bridge (tests assert the bridge *fired*, never pixels).
- **Why:** keeping sequencing / timing / text in a pure function makes the battle-log cadence unit-testable
  with no browser or wall clock, and confining timers + bridge to the driver removes the async-closure tangle.
  Events that would race the animation (`TurnStarted`, a chained `BattleStarted`) are *queued*, not applied at
  once, so the HP bars drain in step with the animation. <!-- confirm -->
- **Lifetime (2026-10-17, §7.6 V15):** the driver is a `createTimelineRunner` made per `BattleScreen` mount and
  stopped on unmount: `stop()` drops the queue and ends the drain after the in-flight step. The bridge is a
  module singleton, so without it a QUIT mid-turn left the old drain playing its remaining steps into the next
  run's scene (its sounds, shakes and a faint on an untouched foe), and the new scene's `animationComplete`
  resolved the old drain's waits. A stopped runner also skips its closing `ANIMATING_DONE`, so StrictMode's dev
  remount can't clear a live runner's animating flag.
- **Where:** `ClientApp/src/battle/timeline.ts` (expandEvent + driver), `battle/PhaserBridge.ts` (mitt),
  `hooks/useBattleHub.ts` (reducer). **Frontend intent → `FRONTEND_PLAN.md`.**

### 2.9 `BattleState` with no facade (forgotten-reset made impossible)
- **Decision:** all transient per-battle state lives on `Creature.Battle` (`BattleState`), reset by assigning
  a fresh instance. There is **deliberately no delegating property** on `Creature` for these fields.
- **Why:** a new per-battle field *must* be added to `BattleState`, so it is automatically covered by the
  wholesale reset — a forgotten reset becomes structurally impossible, not just discipline.
- **Where:** `Creatures/BattleState.cs`, `Creature.ResetBattleState()`. **Full split → `STATE_MODEL.md`.**

### 2.10 Determinism / the RNG seam
- **Decision:** all randomness goes through `IRandomSource`; the engine and battle setup are seedable, and
  `BattleScenario.Seed(...)` makes every roll deterministic in tests.
- **Web run seed (done 2026-06-17):** the composition root now seeds each run end-to-end. `GameController.Start`
  picks one seed per run (client may supply `StartGameRequest.Seed`; else a random int, logged + returned as
  `{ gameId, seed }`) and threads a single `SeededRandomSource` through the whole run — player + every enemy's
  construction (`EncounterFactory` seeds `Gen1StatCalculator` for DVs and passes the source to move selection /
  `PickByBst` / `ScaleWildLevel`), the battle (`BattleRunner`), the battle rules (`profile.BuildBattleRules(rng)`,
  2026-10-11 — before that the run used the unseeded `Gen1BattleRules.Instance`, so damage variance and the
  turn-count rolls ignored the seed), and the AI (`Gen1TrainerAi`). One shared stream is safe because a run is
  single-threaded. This unblocks the deferred recovery/replace-move E2E specs (pass a
  fixed `seed`). Guarded by `RunSeedReproducibilityTests` (creature construction) and
  `GenerationProfileTests.BuildRunOptions_UnderGen1_TheRulesAndTheRunShareOneStream` (the rules' rolls share the
  run's stream); no test yet replays a whole seeded battle twice. Moving the rules onto the run stream shifted every
  later draw, so a seed pinned before 2026-10-11 picks different encounters/outcomes than it did.
- **Where:** `Combat/IRandomSource.cs`, `Web/Controllers/GameController.cs`, `Web/Battle/EncounterFactory.cs`,
  `tests/.../TestSupport/BattleScenario.cs`.

### 2.11 Effect strategies (lock-ins + post-damage move effects + item effects)
- **Decision:** three parallel registries follow the same shape — each resolved by a `For(key)` lookup, none
  branched inline. Multi-turn "lock-in" moves (two-turn, rampage, rage, bide, binding) are each an
  `ILockInMechanic` via `LockInMechanics.For(effect)`. The ~20 post-damage move effects (Haze, Counter,
  Reflect, Transform, Rest, Substitute…) are each an `IMoveEffect` via `MoveEffects.For(effect)`. The in-battle
  **item effects** (Heal, StatusCure, PpRestore, X-item, Revive) are each an `IItemEffect` via
  `ItemEffects.For(category)`, keyed by `ItemCategory`.
- **Why:** lock-ins differ sharply turn-to-turn (charge / store / strike); post-damage effects were a
  ~320-line switch that concentrated change-risk. Owning their own hooks keeps the main pipeline linear and
  each effect independently testable. Damage-dealing move effects (Counter) reach `AttackAction`'s centralized
  `DealDamageToTarget` through a context delegate, so the Substitute-soak / Bide / shared last damage stays in
  one place. **Item effects** mirror the same shape: `CanApply` gates the announce + bag-consume (the Gen 1
  "won't have any effect" rule), `Apply` mutates state and emits events; their *amounts* are **data** read off
  the `Item` row (never inlined). Every category resolves its target via
  `ItemEffectContext.ResolvedTarget` (the context's `Party`/`TargetPartySlot`, falling back to the active
  creature), and `IBattleRules.ItemTargetFor` says whom a category may target: in Gen 1 a living member, a fainted
  one for Revive, any member for PP items, and only the active creature for X-items, Guard Spec and Dire Hit, and the foe for a ball. See
  `GENERATION_SEAMS.md` §2 (Item targets).
- **Where:** `Combat/LockInMechanics.cs`, `Combat/MoveEffects.cs`, `Combat/ItemEffects.cs`.

### 2.12 Run-state scope (per-run now, a meta layer later) and no server-restart saves
- **Decision (user, 2026-10-03):** everything a run accumulates — the `Bag`, the `Wallet`, the party (including any
  creature caught mid-run) — is **per-run**: built fresh by `EncounterFactory` at run start and gone when the run
  ends. Nothing carries into the next run. **Eventually** the game gets a roguelite *meta layer* on top — unlocks
  that outlive a single run — as a separate profile tier beside the run state (not a change to it). That layer is
  a stated direction only: it is **not planned or designed**, and needs its own `/plan` when it is picked up.
- **No server-restart persistence during development (user, 2026-10-03):** a run does not survive a server restart
  or redeploy, and building `save.db` / `PlayerDbContext` to make it do so is declined for the current phase. The
  only resilience is the existing client-side session resume (a refresh while the server process lives).
- **Why:** per-run keeps the roguelite loop honest — each run starts from the deliberately light starting bag the
  economy is tuned against, with no snowballing from hoarded items. It is also the cheapest path: no persistence
  layer is needed.
- **Consequences:** Catch and stone evolutions work without a persistence layer; a caught creature joins the
  in-memory `Party` and is lost with the run; the single-machine Fly constraint (2.7) stands. When `save.db` is
  eventually built it will be two tiers — a mid-run snapshot and a cross-run profile — and the profile tier is
  where the meta unlocks would live.
- **Where:** `EncounterFactory.BuildStartingBag` / `RunSetup`; `STATE_MODEL.md` (the `Bag`/`Creature` persistence
  boundary).

### 2.13 AI move scoring (our own evaluator stack, not pokered's trainer AI)
- **Decision:** the foe scores each legal move as a weighted sum of `IMoveEvaluator`s
  (`CompositeEvaluator.CreateDefault`: damage 1.0, type effectiveness 0.6, stat stage 0.5, status 0.6). This is
  our design. pokered's trainer AI only nudges moves by fixed layers and never computes an expected value, so
  only the "don't re-status a statused foe" penalty and the super-effective bias echo Gen 1.
- **Status value (§7.6 V11, user rulings 2026-10-13):** Sleep/Freeze 0.60, Paralysis 0.50, Burn 0.40, Poison
  0.35, multiplied **linearly** by the move's status chance from `IBattleRules.GetSecondaryEffectChance` (a pure
  status move counts as 100%, so a 10% burn is worth 0.04). A small penalty (−0.30) applies when the foe already has a
  major status and `StatusedTargetBlocksNewStatus` refuses a second, when `PureStatusMoveCanAffect` (a pure move) or `CanReceiveStatus` (a secondary) refuses it, or when the engine would block a pure status move by type
  (`PureStatusMoveChecksTypeImmunity` plus a 0× chart result, e.g. Thunder Wave vs Ground). That last case is
  our extension and goes beyond the Gen 1 AI.
- **Immunity (rulings 2026-12-15):** a damaging move the target's type stops scores no damage and the no-effect
  penalty (−2.0), one-hit KO moves included. Both evaluators and Dev Mode's range decide it through
  `DamagingMoveChecksTypeImmunity` and the type chart; `DamageCalculator.ImmunityBlocks` is the shared check for the
  damage score and the range. In Gen 1 the fixed-damage, level-damage, Super Fang and Psywave moves skip the type
  chart, so they get no type bonus or penalty. pokered's AI does type-score those moves, so it slightly discourages a
  Seismic Toss that would hit a Ghost; ours deliberately doesn't, because the move works (ruling 2026-12-15).
  The penalty applies whatever else the foe knows; pokered's AI discourages a blocked or resisted move only when it
  finds a better one (`AIMoveChoiceModification3`, `engine/battle/trainer_ai.asm:191-254`).
- **Left as pokered's AI has it:** no sleep check for Dream Eater, and no Speed check for a one-hit KO.
- **Why:** beyond those two, the AI must never value what the engine won't do. Every rule it consults comes through
  the same seams the engine rolls through, so a new generation's rules flow into the AI unchanged. Linear scaling
  was chosen over a minimum value so a low-chance secondary can't outrank a stronger plain hit.
- **Where:** `Combat/Ai/MoveEvaluators.cs`, `Combat/Ai/CompositeEvaluator.cs`; pinned by `MoveEvaluatorTests` and
  `OneHitKoContractTests`.

### 2.14 Game modes (what a run's rules are, beside generation and difficulty)
- **Decision:** a run has a `GameMode`, Story or Sandbox. `GameModes.For(mode)` gives its `GameModeDefinition`: today the
  starter rule, the allowed difficulties and the route rule. The mode owns the *rules of a run*; the generation owns the *content*. So Story's
  starter rule reads the trio and level off `GenerationProfile.Starters`, and Sandbox takes any species at level 5 to 100.
- **The route rule** rolls every leg of a Story run off `GenerationProfile.Story`, on the run's own random source, and returns an empty list for
  Sandbox without drawing a number. The session keeps the routes; the run loop gets their `RunCourse`s in order, and foes come from their places (`ENCOUNTER_DESIGN.md` §10).
- **How it grows:** a feature that differs by mode adds a part to `GameModeDefinition` when something reads it. Code reads the
  part and never branches on the mode. The registry is in the web layer: `RunDirector` and the battle engine receive the
  resulting policies and never learn the mode.
- **Refuse, don't fall back:** `GameController.Start` answers 400 to a missing or unknown mode and to a request the mode doesn't
  allow. A missing or misspelled generation or difficulty still falls back to Gen 1 and Normal; a number that is no
  difficulty is refused. A wrong mode would silently start a different kind of run, so it has no safe default.
- **The client's half:** `utils/gameMode.ts` lists the modes with their start pages, `/story` and `/select`. The route state
  and the saved run carry the mode, which the Continue button names. PLAY AGAIN returns to the mode choice. A run saved without a
  mode is Sandbox.
- **Story's intro:** `pages/storySteps.ts` holds the order as pure functions (talk, player name, balls, question, received, nickname) and
  `StoryIntro.tsx` draws it. The words, and the picture and cry for each line, are the generation's (`presentation.ts`, `professor`);
  `StoryPortrait.tsx` shows the picture, `StoryTable.tsx` the table with the balls and the opened one. The ball is our own drawing
  (`PokeBall.tsx`), because the BAG's sprite is orange. The stage is React and CSS, so the page doesn't load Phaser. No start request goes out before
  the nickname step, so NO, BACK and SKIP cost nothing.
- **The player's name** rides the start request in both modes. `RunTrainer.For` puts it over the profile's default, so the
  server's cut is the one that counts; `utils/playerName.ts` only previews it in Oak's lines.
  The default and the maximum length come from `GET /api/game/player-naming`, so the client holds no copy. It isn't in the saved run.
- **Where:** `Web/Battle/GameMode.cs`, `Web/Controllers/GameController.cs`, `GET /api/species/starters`, the client files
  above and `utils/startRun.ts` (the start request both modes share). Guarded by `GameModeTests`, `StoryRunTests`, `StoryRouteTests`, `storySteps.test.ts`,
  `gameMode.test.ts`, `startRun.test.ts` and the `story-start` spec. **Open work → `TODO.md` §4.8.**

---

## 3. How to extend

One-liners for orientation — the full procedure for each lives in the linked doc.

- **Add a damaging/secondary move:** usually pure data — confirm `MapToAttack` resolves its Gen-1 values (add
  a layer-2 correction only if PokeAPI can't express it). → `DATA_IMPORT.md`.
- **Add a move with new behavior:** add a `MoveEffect`, implement it as an `IMoveEffect` (a class in
  `MoveEffects.All`), emit a `BattleEvent`, map it in all three emitter legs, add a contract test.
- **Add an item effect:** implement an `IItemEffect` (a class in `ItemEffects.All`) keyed by `ItemCategory`;
  read amounts off the `Item` row (never inline); gate use with `CanApply`; emit a `BattleEvent` and map it in
  all three emitter legs (the `WebEventContractTests` guard enforces this even before the bag UI exists).
- **Add a generation:** implement new `IBattleRules` / `ITypeChart` / `IStatCalculator`; never branch on
  generation in engine code; run the §5.0 gen-agnostic checklist. → `GENERATION_SEAMS.md`.
- **Add an AI / alternative input:** implement `IBattleInput` (score moves via `IMoveEvaluator`) and wire it
  as the enemy or player input — no engine change. → TODO "AI Move Selection".

---

## 4. Testing architecture

How the suites are shaped (the *why* behind the test layout, not a how-to-run — that's `CLAUDE.md`).

- **Contract tests, one file per capability.** `Integration/Gen1Attacks/*` (`DamageContractTests`,
  `CounterContractTests`, `SubstituteContractTests`…) and `Integration/Interactions/*` assert Gen-1 behavior
  through the **real** engine. Tests are grouped by *capability*, not by the batch that introduced them.
- **Tests drive real engine code; never mock the unit under test.** `BattleScenario` / `MoveScenario` build
  real `Creature`s + moves and run a real `Battle`; assertions read the emitted event stream
  (`RecordingEmitter`), not internals.
- **Deterministic rules.** `DelegatingBattleRules` / `ScriptableRules` wrap a *seedable* `Gen1BattleRules` so
  a test can force a crit / hit / specific roll, and `BattleScenario.Seed(...)` makes a whole battle
  reproducible (see §2.10).
- **Frontend.** Vitest unit-tests the pure timeline (`timeline.test.ts`); Playwright `e2e/*` drives the React
  DOM and asserts Phaser via the bridge (never pixels, never wall-clock durations).
- **Unit suite** is capability-grouped under `Unit/` (`StatCalculationTests`, `DamageCalculationTests`,
  `StatusConditionTests`, `MoveExecutionTests`, `EffectRegistryTests`, …) — matching the Integration layout
  (the old ~3100-line `CoreMechanicsTests` monolith was split per Architecture Review #7).

---

## 5. Documentation index

Every doc in the repo and what it answers, in a line. This file (`ARCHITECTURE.md`) is the entry point for
*why the system is shaped this way*; the rest go deeper on a single concern.

| Doc | What it is |
|:----|:-----------|
| `README.md` | Project overview / getting started (repo root). |
| `CLAUDE.md` | The base layer, always loaded: the four doc layers, the docs tree with read-on-demand triggers, commands, model spread (repo root). |
| `directives/` | Layers 2–3: `MoDirectives/` (Mo's rules, immutable), `ClaudeDirectives/` (Claude's practice, debatable), `Guardrails/GUARDRAILS.md` (how the rules are enforced). |
| `ARCHITECTURE.md` | **This file** — the decision log (the *why*) + system map (repo root). |
| `docs/GENERATION_SEAMS.md` | The seam contract + the §5.0 gen-agnostic definition-of-done checklist (the real gate). |
| `docs/RECONNECT_RESILIENCE.md` | The remaining reconnect work, designed (provisional): replaying an open blocking prompt, the second-tab policy, and the refresh-state snapshot — plus the shared test plan. |
| `docs/GENERATION_PROFILE.md` | The generation as a *product-wide* axis (content, region, menus, look) — the composition point `GENERATION_SEAMS.md §7` anticipated, and why a fake second profile is ship-blocking. |
| `docs/STATE_MODEL.md` | The `Creature` permanent/transient split (`BattleState`). |
| `docs/GAME_LOOP.md` | The run/roguelite loop ↔ event model (battle & heal as events). |
| `docs/ENCOUNTER_DESIGN.md` | The biome-graph run model, enemy strength tiers, themed pool, gated acquisition channels, the run simulator. |
| `docs/DATA_IMPORT.md` | The PokeAPI import pipeline + the import-vs-runtime boundary and field mapping. |
| `docs/SPRITE_PRESENTATION.md` | The creature sprite/cry asset pipeline (source, wire boundary, current Phaser tween/tint FX), the level-up jingle (§1.7), the stat-change arrow (§1.8), the badge case and its picture (§1.9) + unratified presentation ideas on top of the existing sprites (later-generation art, not Gen 1's). |
| `docs/DESIGN_GUIDES.md` | Design reference: Gen-1 mechanics, type-balancing, move-import mapping. |
| `docs/DEFINITION_OF_READY.md` | DoR — the exit criteria for a `/plan` pass (a plan isn't done until every item is covered). |
| `docs/DEFINITION_OF_DONE.md` | DoD (technical) — the rubric the `pr-review` subagent checks at feature-finish. |
| `docs/DEV_STANDARDS.md` | .NET / EF coding conventions and architecture rules. |
| `docs/GEN_DIFFERENCES.md` | Gen-1 mechanic requirements — lookup reference, consulted loosely (the seam check gates). |
| `docs/GAME_AVAILABILITY.md` | Game-version availability requirements — lookup reference, consulted loosely. |
| `docs/FRONTEND_PLAN.md` | Frontend plan: React + SignalR + Phaser structure and intent. |
| `docs/TODO.md` | The authoritative active task list (finished work → `docs/TODO_ARCHIVE.md`). |
| `docs/TODO_ARCHIVE.md` | History of completed tasks, batches, and resolved tech debt. |
| `docs/PRODUCT_SPEC.md` | Current-state feature spec — what the game does *today* (present tense, no rationale, no history); grows one entry per finished player-visible feature. |
| `.claude/AI_CONTEXT.md` | Agent profiles (`/plan` `/dev` …) + the tooling/automation reference. |
| `.claude/agents/*.md` | The gate and helper subagents (`requirements-review`, `pr-review`, `docs-cleanup`, `opus-engineer`); models in the `CLAUDE.md` table. |
| `.claude/skills/*/SKILL.md` | Project skills: `lint-diff` (the G3 lint step) and `trace-turn` (pause one test in Rider's debugger). |
| `creaturegame.Web/ClientApp/e2e/README.md` | The Playwright suite: layout, running it, writing specs. |
