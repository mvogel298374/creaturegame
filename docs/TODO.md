# Battle Sim – TODO

> **Active work only.** Finished work lives in [`TODO_ARCHIVE.md`](TODO_ARCHIVE.md); design lives in the design
> docs (`ARCHITECTURE.md` §5 indexes them). **See also:** `CLAUDE.md` (doc layers, docs tree, commands) · `AI_CONTEXT.md`
> (profiles) · `DESIGN_GUIDES.md` (mechanics) · `DEV_STANDARDS.md` (conventions).
>
> Rebuilt 2026-10-03: the finished Generation Profile stages, the closed tech-debt/Known-Gap records and the old
> tier narrative moved verbatim into the archive (→ *TODO.md rehaul*). Nothing here is approved work until the
> user greenlights it, one item at a time.

## How to read this file

- **Ordering** (user ruling, 2026-10-03): by **cost-to-benefit and by what an item unblocks** — cheap things and
  things that open up other items first, fewest blockers first. §1 is that ranking, tiered by the step that stands
  between an item and a greenlight, and lists **every** open entry; §2–§8 are the same items grouped by area, with
  the detail.
- **Cost:** **S** ≈ one file / a few hours · **M** ≈ a day, a few files · **L** ≈ multi-day or needs a `/plan`.
- **Status tags:** **verified** (confirmed in code or against a primary source) · **unverified** (a reviewer's
  reading of the code, not yet reproduced — check before acting) · **designed** (a design doc exists) ·
  **needs-decision** / **needs-plan**.
- **Evidence tags** (used in the entries): **reproduced** (shown by running something) · **source-confirmed** (matched
  against a cited pokered file:line plus ours) · **read-confirmed** (code traced, nothing run; the weakest) ·
  **needs-runtime** (needs a browser, E2E or Fly run, so it is handed to the user).
- **Gen 1 facts** are checked against the primary source (pret/pokered for Gen 1, pret/pokecrystal for Gen 2), not
  against the repo's own docs or comments — both have been wrong (see §9).
- **Comment budget:** new code carries no comments beyond one short line; logic documentation goes in markdown
  (`DEV_STANDARDS.md` → *Design Rationale Placement*).
- **Gate 1 — nothing is implemented until its entry is Ready** (`directives/Guardrails/GUARDRAILS.md` → G1,
  `DEFINITION_OF_READY.md`). The **Ready?** column in §1 is the standing audit: ✅ every DoR item is answered; ⚠️
  designed but provisional or awaiting your decision; ✗ missing items (named). Each open entry also carries an inline
  **DoR (V16)** marker (audited 2026-10-17) naming its gaps with drafted text; keep it current as the entry changes.
  **A greenlight is only valid on ✅.**
  If you say "go" on a ⚠️ or ✗ row, the assistant will answer with the gap list instead of code, and ask you to
  decide or confirm the drafted text.
- **An entry must answer** (one line each for an S-size item): *intent + acceptance condition · design status ·
  gen-variable surface · Gen 1 source of truth · data vs runtime · the quirk the tests assert, with an "E2E:" line
  (specs or "none") · dependencies*.
- **Gate 2 — nothing is done until `docs-cleanup` has run last.** A finished item is removed from this file (its
  record moves to the archive) by that agent, not by hand; the pre-commit hook blocks a commit without its stamp.

---

## 1. Now / next — ranked by cost-to-benefit and unblocking value

Ranked within each tier; the tiers run from the shortest path to a greenlight to the longest. ✅ Ready · ⚠️ every
gap has drafted text, awaiting your confirmation · ✗ gaps remain.

**Code groups** (user ruling 2026-11-15): items that touch the same code are tackled together, so one pokered read or
design pass serves the group. Groups 2 (end-of-turn residual phase), 3 (hit test and accuracy), 4 (damage formula) and 7 (battle text and seams, the inline-rules work) and 9 (acquisition and items) are finished and archived.

| # | Group | Code | Items |
|:-:|:--|:--|:--|
| 8 | Battle presentation | `BattleScene`, the event wire | Stat-change arrows · Level-up and move-learned jingle · Move animations · Sprite FX · Text feel |
| 10 | Run loop and progression | `RunDirector`, `EncounterFactory` | Story's road to eight badges (legs 3 to 8, steps 3 to 6) · Progressive difficulty · Gym Leaders use items · EXP cap at level 100 |
| 11 | Client UX | modals, Title, the level-up panel | `RunFaulted` handler test · 4d+ surface catalog |
| 12 | E2E and CI | `e2e/`, workflows, scripts | `voluntary-switch` slow · evolution nameplate · Tighten two specs · E2E helper dedup · Play helper hang (four wait only on one E2E session) |
| 13 | Importer and data model | `PokeApiConnector`, schema | §4.4 multi-generation data model |
| 14 | Tooling and docs | `.claude/`, README, hooks | Agent profiles → skills · User docs · Pre-commit hook gaps · Dev Mode next features · Abuse protection |

**A. Confirm the drafted lines, then Ready**

| Item | Size | Ready? | Notes |
|:--|:--|:--|:--|
| **EXP cap at level 100** (§3.1) | S | ✅ | EXP POINTS keeps climbing at level 100. |
| **Stat-change arrows** (§4.5) | S | ✅ | An up or down arrow over the Pokémon, with a sound, when a stat rises or falls. |
| **Level-up and move-learned jingle** (§4.5) | S | ✅ | Gen 1's level-up jingle on a level gained and on a move learned. |
| **Gym Leaders use items** (§4.8) | M | ✅ | One potion and one Full Heal per Leader from Misty on, by Gen 1's trainer-item rules. |

**B. A design pass first** (central engine code: both gates; each pass is shown to you)

Nothing open.

The inline-rules groups (B through H) are all archived.

**C. Needs a `/plan` or a verify slice**

| Item | Cost | Ready? | Next step / what it unblocks |
|:-----|:----:|:-------|:-----------------------------|
| **Story road 2c: legs 3 to 8** (§4.8) | L | ✗ 1, 2, 4, 6 | One leg at a time, planned with you. |
| **Story road 3: trainer teams** (§4.8) | L | ✗ 1, 2, 3, 4, 6 | The largest engine change. |
| **Story road 4: badges and map** (§4.8) | M | ✗ 1, 2, 6 | |
| **Story road 5: badge effects** (§4.8) | S–M | ✗ 1, 2, 3, 6 | |
| **Story road 6: story scenes and the rival** (§4.8) | M | ✗ 1, 2, 6 | |
| **Progressive difficulty** (§4.2) | L | ✗ 1, 2, 4, 6, 7 | |
| **Dev Mode — next features** (§4.6) | M | ✗ 1–7 | "Force the first enemy" would speed the two slowest specs. |
| **Agent profiles → project skills** (§4.6) | M | ✗ 2 | |
| **Generation Profile 4d+ surface catalog** (§4.3) | L | ✗ 1, 2 per surface | Each surface its own mini-plan with you. |
| **Move-specific attack animations** (§4.5) | M | ✗ 1, 2, 6, 7 | Folds in Sprite FX §3.4. |
| **Text feel — typewriter + menu blips** (§4.5) | M | ✗ 1, 2, 4, 6, 7 | |
| **Sprite presentation FX** (§4.5) | S–M | ✗ 1, 2, 6 | A joint sketch session; the §3.1 `pixelArt` check could go first as its own S item. |
| **Pre-commit hook: staged snapshot** (§7.1) | M | ✗ 1, 2, 6 | |
| **User documentation** — `/help`, README, Gen 1 explainer (§4.7) | M | ✗ 1, 2 | |
| **Multi-generation data model** (§4.4) | L | ✗ 1, 2, 6, 7 each | Waits on a Gen 2 sprint `/plan`. |

**D. Investigate or verify first**

| Item | Cost | Ready? | Next step |
|:-----|:----:|:-------|:----------|
| **The client `RunFaulted` handler is unpinned** (§6) | S | ✗ 1, 2, 7 | Choose: extract the handler logic, or test it in place. |
| **E2E play helper hangs on an open move grid** (§6) | S | ✗ 2 | Confirm the trigger from the trace. |
| **`voluntary-switch.spec.ts` is still slow** (§6) | S | ✗ 1, 7 | Investigate; likely waits on Dev Mode "force the first enemy". |

**E. Waiting on you, parked or blocked**

| Item | Cost | Ready? | What it waits on |
|:-----|:----:|:-------|:-----------------|
| **`evolution.spec.ts` nameplate assertion** (§6) | S | ✗ 1 drafted | Your E2E go-ahead. |
| **Tighten `encounter-map` and `cadence` specs** (§6) | S | ✗ | Your E2E go-ahead; a cadence seed. |
| **E2E half of "Deduplicate the test helpers"** (§6) | M | ✗ | Your E2E go-ahead. |
| **Abuse protection** (§7.1) | M | ✗ shelved | Your numbers and the idle-notice UX call. |

---

## 2. Reliability — reconnect (designed in [`RECONNECT_RESILIENCE.md`](RECONNECT_RESILIENCE.md))

Every reconnect item is fixed and archived (`TODO_ARCHIVE.md` → the *§2 R1d-* records). Replaying on every reconnect
is an accepted design (§9).

- **Open verification gap:** the 60 s grace rests on SignalR's documented 0/2/10/30 s schedule, not a measured run;
  measuring it needs the reconnects blocked for ≈42 s, a separate spec, not filed. The design is in
  [`RECONNECT_RESILIENCE.md`](RECONNECT_RESILIENCE.md); the server-side harness is `GameSessionLifecycleTests`
  (`FakeTimeProvider`, `ActiveBattleFor`, `ActiveBattle.RunTask`).

---

## 3. Correctness and Gen 1 fidelity

All items below are **unverified** (a reviewer's reading) unless marked; the Gen 1 value in each must be checked
against pret/pokered before the engine or data changes (`GEN_DIFFERENCES.md` is a secondary source). Fixing a
data/engine item usually also means updating the test that pins the wrong value.

### 3.1 Engine

- **Damage core: verify slice done 2026-11-27, source-confirmed.** All five claims filed 2026-10-14 hold against
  pret/pokered, and one more was found; rulings 2026-11-27: split into entries A–E (B, D, C in that order after A),
  model the screen wrap glitch inside C, and file E as an entry. The binding-duration draw order stays closed as
  invisible in play (`GEN_DIFFERENCES.md`, binding moves). Each entry shifts seeded damage or hit rolls, so seeded
  tests move; after each, recommend `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence` and `-Spec encounter-map`.
  A (the integer damage pipeline and level-doubling crit), B (accuracy and evasion ratios), C (staged stats) and D (drain, recoil and Struggle on HP lost) shipped 2026-11-27, and E (stored in-battle stats) and the Transformed crit stats shipped 2026-11-29; all are archived.
- **Five Gen 1 bugs from the inline-rules audit (2026-12-03).** The audit slice compared our engine with pokered and
  found seven gaps, filed as five entries (ruling 2026-12-03: ahead of the seam work); the Bide, Substitute-confusion,
  silent-failure, Rage, two-turn PP and binding and miss lines entries all shipped (2026-12-04 to 2026-12-08) and are
  archived.

- [ ] **EXP cap at level 100** (S, ✅ Ready, approved by Mo 2026-12-27). Found by `requirements-review` on
  CHECK POKEMON, the first screen that prints the total: a level 100 creature's EXP POINTS keeps climbing.
  - **Intent + acceptance:** a creature's experience never passes its growth curve's level 100 total, so EXP POINTS stops there.
  - **Design:** `Creature.AddExperience` caps the sum at `CalculateExperienceForLevel(MaxLevel)`. The "gained EXP" line still
    prints the full award, as in Gen 1. The cap is stored, not only displayed.
  - **Gen-variable surface:** none new; the growth curves and the level cap of 100 are already waived inline (§9, 2026-12-03).
  - **Gen 1 source:** pokered `engine/battle/experience.asm`, the compare with `CalcExperience` at `MAX_LEVEL` before
    `GainedText`. pokecrystal `engine/battle/core.asm` does the same with `CalcExpAtLevel`.
  - **Data vs runtime:** runtime only, engine.
  - **Quirk to test:** an award that overshoots lands exactly on the level 100 total, for each growth rate; a level 99 creature
    still reaches 100; a level 100 creature's total stays put. **E2E:** none.
  - **Dependencies:** none.

### 3.2 Data and importer

Nothing open.

---

## 4. Features and roadmap

Everything kept; nothing waived.

### 4.1 Item acquisition · bag persistence · catch

Item acquisition itself is done (the Run Economy). **Bag scope is decided: per-run** (`ARCHITECTURE.md` §2.12) — the
bag, wallet and party reset when a run ends; a roguelite meta-unlock layer is the eventual direction but unplanned.
Nothing open. Stone evolutions shipped 2026-12-24 (`TODO_ARCHIVE.md` → *§4.1 Stone evolutions*).

### 4.2 Run loop and progression

- [ ] **Progressive difficulty** beyond `targetBst = lead BST + depth × 10`; trainer encounters at milestones.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 4, 6, 7**; needs a `/plan`. *Drafted:*
  - **Seam:** gen-invariant `RunRules` tuning; trainer rosters per region would be profile content.
  - **Data vs runtime:** runtime.
  - **Overlap:** Story's road (§4.8) covers fixed levels and trainers for Story, so this entry is now about Sandbox.
  - **Dependencies:** none (the per-area floor was settled 2026-10-17, §9).

### 4.3 Generation Profile — presentation catalog (Stage 4d+) and the falsification rule

Design: [`GENERATION_PROFILE.md`](GENERATION_PROFILE.md). Stages 1–3 and 4a/4b/4c (generation channel, the Kanto
Sage skin, the grid Town Map) are done and archived. The standing 2026-08-04 commitment keeps this ahead of Tiers
2–3 in the user's own ordering; cost-to-benefit places the cheap items above it in §1.

- [ ] **4d+ — the surface catalog, jointly iterated** (each surface its own greenlit mini-plan): Title/StarterSelection (including the generation
  picker; if a game-version picker is ever added, the wild pool filters by `PokemonGameAvailability`). The battle command
  menu is settled (2×2 grid, verbs fixed). Already skinned: move select, the battle HUD, the encounter overlay, every
  run-prompt modal, the SWITCH menu cards, CHECK POKEMON (the status screen and its party picker), the level-up panel,
  the party strip, and the
  loot-drop popup. The BAG keeps its layout (Mo, 2026-12-27: it looks fine) and has only the tidy look's finish (step 2, 2026-12-27).
  Title, starter select and Settings also have that finish (step 4, 2026-12-27), as do the map and encounter path
  (step 5, 2026-12-27).
  **DoR (V16), 4d+ catalog:** ✗ not Ready by design — gaps **1, 2** per surface. Each surface gets its own
  mini-plan with you.

### 4.4 Multi-Generation data model and schema (deferred to a Gen 2 sprint)

The stat-selection abstraction is done. Open:

**DoR (V16), whole subsection:** ✗ not Ready. Each entry below waits on a Gen 2 sprint `/plan` (gaps **1, 2, 6, 7**
each). Their seam and data-vs-runtime lines are already written in the text.

- [ ] **`Attributes` Special split:** `Special` → `SpAtk` + `SpDef` (keep `Special` as a Gen 1 computed alias;
  the four stored stats, `InBattleStats` and `StoredStats`, split with it);
  `Creature.BaseSpecial`/`DvSpecial`/`ExpSpecial` split in parallel, and `StatStages`/`StageStat` gain SpAtk/SpDef
  stages (`IBattleRules.OffensiveStage`/`DefensiveStage` already route the damage stage, so a Gen 2 rules set
  returns them with no `DamageCalculator` change).
- [ ] **`PokemonSpecies` per-generation schema:** separate timeless identity (`Id`, `Name`, `PokedexEntry`,
  `GrowthRate`) from a new `PokemonSpeciesGenData` table (`SpeciesId`, `Generation`, types, base stats, base
  experience, catch rate; Gen 3+ adds abilities). The importer stores one row per species per generation; the engine
  queries by active generation. Base stats resolve from PokeAPI's `past_stats`; base experience and catch rate have
  no history and come from curated per-generation tables (`DATA_IMPORT.md` §4.2).
- [ ] **Move per-generation data:** resolve a field for generation *G* as the earliest `past_values` entry whose
  version-group generation is **> G**, else the current value ("earliest = Gen 1" is the G=1 case). One `Attack` row
  per `(moveId, generation)` or resolve on demand; the layer-2 override table per-generation too. Mechanic
  differences stay on the seams, never in per-gen move data.
- [ ] **Generation filtering:** `Attack.GenerationIntroduced` + `PokemonSpecies.GenerationIntroduced` columns (set on
  import), then replace `Gen1ContentScope`'s identity pass-through with
  `all.Where(x => x.GenerationIntroduced <= (int)profile.Generation)` (`<=`, not `==`). The runtime socket
  (`GenerationProfile.ContentScope`) already routes every catalog read; no new call sites.
- [ ] **Per-generation ITEM data** — the third catalog, with no schema at all. PokeAPI gives no generation signal for
  items (`DATA_IMPORT.md` §4.5), so a second generation needs an `Item.GenerationIntroduced` column, a
  per-generation allowlist, and the `Gen1ContentScope.Items` identity replaced by the same `<=` filter. Gameplay
  numbers follow the moves' layer-2 pattern; an item re-added without its `ApplyGen1Gameplay`-equivalent override
  imports with zero amounts (silently broken).
- [ ] **Importer Gen-1-isms to generation-scope** (inventory from a grep of `PokeApiConnector`, 2026-10-03; fine while
  Gen 1 is the only generation; scope each via `GenerationImportScope` when a second one is planned):
  - *Species:* `PokemonImport.Gen1TypeSlots` + its `PreGen6`/`GenOrder` tables (types = earliest pre-Gen-6
    `past_types` entry); `SingleSpecialAsOf`'s `generation == 1` branch is intentional (the Special split is a model
    change); the generation-list DTO is named `Gen1Response` though both fetchers use it for any generation.
  - *Moves:* `MoveImport` — `BuildGen1Attack`, `ApplyGen1Corrections`, the `Gen1MoveEffects` map, and
    **`Gen1PhysicalTypes`/`Gen1DamageCategory` (the Gen 1 type-based physical/special split — a rule living in the
    importer, which Gen 2+ changes per move)**; `MoveMinLevels`.
  - *Evolutions:* `EvolutionImport` (`Gen1`, `MaxGen1SpeciesId`) and `EvolutionMapper` (`MaxGen1SpeciesId`,
    `Gen1Stones`, `ExtractGen1Edges`).
  - *Items:* `ItemImport.ImportGen1ItemsAsync`, `ItemMapper.Gen1ItemNames`, `ItemMapper.Gen1Prices`, `ItemMapper.Gen1Descriptions`,
    `ApplyGen1Gameplay`.
  - *Availability and assets:* `GameAvailabilitySeeder` (`SeedGen1Async`, the 1–151 loop, the Red/Blue/Yellow tables);
    `SpriteDownloader`/`CryDownloader` (`LastId = 151`).
  - *Entry point:* `Program.cs` passes `1` to both fetchers and calls the `Gen1`-named stages directly.

### 4.5 Presentation polish

- [ ] **Stat-change arrows (S, user 2026-12-31).** When a Pokémon's stat rises or falls in battle, an arrow shows on its
  sprite as it happens, with a sound: up for a rise, down for a fall. Today only the log line says so.
  **DoR:** ✅ Ready (look, inline waiver and E2E line confirmed by the user 2026-12-31; sound added the same day).
  - **Acceptance:** each `StatStageChanged` plays its arrow on the affected side, just before its log line, whatever
    caused it (stat move, side effect, X item, Rage). A change of two or more stages shows two arrows. Several changes
    in a row play one after the other. A change that fails (stat at its limit, Mist) shows none, and neither does Haze,
    which resets stages without a per-stat event. Under reduced motion the arrow appears and goes without moving.
    Each change also plays one short sound, rising for a rise and falling for a fall. It starts with the arrow, once the
    move's own animation has finished; a change without an arrow is silent.
  - **Design:** `timeline.ts` emits a new `playStatArrow` bridge command (side, direction, count) before the
    line; `BattleScene` draws the arrow over the sprite, slides it up or down and fades it, about 400 ms. The timeline
    waits that long, so arrows never overlap. Rises are red and falls blue. The stat is named by the log line only. The
    sound is a new `AudioEngine` synth function like `playStatusApplied`, so it follows the volume setting; the scene
    plays it on the same command, once per change, also when two arrows show.
  - **Gen-variable surface:** none in the engine. The arrow and its sound are presentation, the same for every
    generation, so they stay inline in the client (waived by the user 2026-12-31).
  - **Gen 1 source:** Gen 1 has no such arrow: pokered `engine/battle/effects.asm` (`StatModifierUpEffect`,
    `StatModifierDownEffect`) plays the move's own animation, then the text. It has no common stat-change sound either:
    each move has its own (`data/moves/sfx.asm`, `MoveSoundTable`), and X items play the shared `XSTATITEM_ANIM`. Arrow
    and sound are deliberate additions that keep the animation-then-text order.
  - **Data vs runtime:** client only. The event already carries the creature's id and the signed `Delta`.
  - **Quirk to test:** Vitest pins the side, direction and count, the arrow coming before the line, no arrow for Haze or
    a failed change, and one sound per change in the matching direction. "E2E:" `stat-stage.spec.ts`, extended to assert
    the arrow command.
  - **Dependencies:** none. Move-specific animations (below) can come later without changing it.
- [ ] **Level-up and move-learned jingle (S, user 2026-12-31).** A short jingle plays when a Pokémon gains a level and
  when it learns a move. Today a level-up plays our own four-note arpeggio (`playLevelUp`), and a learned move is
  silent.
  **DoR:** ✅ Ready (confirmed by the user 2026-12-31, who ruled that the game waits for each jingle).
  - **Acceptance:** the jingle plays with each "grew to level" line, on the field and benched, and with each
    "learned" line from a level-up, an evolution or a TM/HM. A declined move, a forgotten move and Mimic are silent.
    The game waits for each jingle to end before the next line, prompt or jingle, so two never overlap.
  - **Design:** Gen 1's level-up jingle replaces the arpeggio, rebuilt from its notes in `AudioEngine`, so it
    follows the volume setting. `MoveLearned` in `timeline.ts` emits a new bridge command for it. After each
    jingle the timeline waits its fixed length (about 2.2 s), not a sound-ended signal, so muted or blocked audio can't
    stall the battle. The level-up panel still opens as the jingle starts.
  - **Gen-variable surface:** none in the engine. The jingle is a field of the client's generation presentation
    (`presentation.ts`), so a later generation brings its own.
  - **Gen 1 source:** pokered `engine/battle/experience.asm` (`GrewLevelText`, `sound_level_up`) and
    `engine/pokemon/learn_move.asm` (`LearnedMove1Text`, `sound_get_item_1`). Both are the same text command, and in
    battle both play `SFX_LEVEL_UP` (`audio/sfx/level_up.asm`). In the party menu (Rare Candy) it plays the shorter
    `SFX_GET_ITEM_1` instead, only because another sound bank is loaded; we use the level-up jingle everywhere. Gen 1
    waits for the jingle to end (`home/text.asm`, `TextCommand_SOUND`), and so do we.
  - **Data vs runtime:** client only. Both events already reach the client.
  - **Quirk to test:** Vitest pins that a level-up (active and benched) and a learned move each play the jingle and then
    wait at least its length, and that a declined move, a forgotten move and Mimic don't play it. "E2E:"
    `level-up.spec.ts`.
  - **Dependencies:** none.
- [ ] **Move-specific attack animations (grouped, not per-move).** Today every move plays one generic lunge + a
  type-neutral white tint + `playDamageShake`. Map each move to one of ≈5–7 families keyed off data we already
  have (`DamageType`, `AttackType`) plus a few special cases: physical contact (the current lunge), projectile/ranged
  special, status/self-buff, two-turn/charge, multi-hit/flurry; plus tinting the flash by the move's type colour.
  **Plumbing:** `MoveUsed` carries only `(AttackerName, AttackerId, MoveName)`, so project `DamageType` + `AttackType`
  onto it and its `SignalRBattleEventEmitter` mapping (the recurring web-event field-projection gap — add the field
  guard), then a pure `moveAnimationFamily(type, category, slug)` map, per-family `BridgeCommand`s and `BattleScene`
  handlers each still emitting `animationComplete`. Worth doing in the same pass: read the hit-flash tint and the log's
  "super effective" emphasis from **one** shared type-colour source (`TypeBadge`'s palette). Design notes:
  `SPRITE_PRESENTATION.md` §3.3–3.5. **Gen 1 quirk to carry (ruled 2026-11-07):** a Petal Dance repeat turn plays
  Thrash's animation, since pokered sets `wPlayerMoveNum = THRASH` (`core.asm:3534`) and the hit animation reads it
  (`:3174-3175`); `RampageContinues` (and its `MoveName`) will need the animation move projected.
  **Dig's rise to carry (ruled 2026-12-16):** when Dig hits, Gen 1 slides the user back up after the strike (`DigAnim`,
  pokered `data/moves/animations.asm`, `SE_SLIDE_MON_UP`); ours reappears at once (`returnToField`). A miss, full
  paralysis and a confusion self-hit reappear at once in Gen 1 too, so only the hit needs the slide.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6, 7**; a volatile frontend design, so it needs a `/plan`. *Drafted:*
  - **Seam:** the family keys off per-generation move data (`DamageType`/`AttackType`), and the colours are theme.
  - **Data vs runtime:** wire (C# and TS) plus client.
  - **Acceptance:** each family plays its own animation and still emits `animationComplete`; a Vitest test pins the
    `moveAnimationFamily` map.
- [ ] **Text feel — typewriter log scroll + menu blips.** The battle log renders ~15–20 ms/char; a cursor-move blip
  and a confirm blip on menu navigation. Pure client polish, no wire change; pairs well with the "Kanto Sage"
  pass as one "this is Gen 1 now" moment.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 4, 6, 7**. *Drafted:*
  - **Acceptance:** log lines type out at the set rate and a key press completes the line; menu moves and confirms
    blip.
  - **Gen 1 source:** the games' text speed setting and sound IDs (pokered `audio/`) for fidelity.
  - **Data vs runtime:** client only, plus blip assets.
  - **Dependencies:** none, though skipping the typewriter must not stall the timeline.
- [ ] **Sprite presentation FX — joint mini-plan not yet scheduled.** `SPRITE_PRESENTATION.md` §3 sketches seven
  unratified ideas. Recommendation: §3.1 (confirm `pixelArt: true`) is a one-line check, do it standalone; §3.4
  (type-coloured particles) folds into the animations item above (same wire dependency); §3.2 (a grounding shadow)
  is the strongest candidate for a joint sketch → ratify session.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6**; needs the joint sketch session, then a DoR per ratified idea. §3.1's
  one-line check could go first as its own S item.

### 4.6 Dev and test tooling features

- [ ] **Dev Mode — next features (shell, not ready: needs a `/plan` and a full DoR entry).** More dev actions behind
  the same `DevController` gate (404 when the flag is off; `forceDraft` is the existing test-support precedent).
  Candidates, unranked: force the first enemy's species/encounter (removes the seed walks behind the slow
  `voluntary-switch`/`poke-center` specs); set level or force an evolution; force a battle-win drop; grant gold/items;
  skip to node. **Acceptance / design / gen surface / Gen 1 source / data-vs-runtime / quirk / dependencies:** to be
  filled in. Current behaviour → `PRODUCT_SPEC.md` → *Dev Mode*.
  **DoR (V16):** ✗ not Ready — gaps **1–7** (a shell). Pick one candidate first. Forcing the first enemy's species
  would speed up the two slowest specs.
- [ ] **Agent profiles → project skills (M, ✗ not Ready — user 2026-10-13; needs a full `/plan`, user
  2026-10-17).** *Intent:* turn `/plan`, `/dev`,
  `/sync` and `/test` from prose in `.claude/AI_CONTEXT.md` into Claude Code skills under `.claude/skills/<name>/`,
  invocable by name and loading their knowledge base (DoR, design guides, dev standards, the seam checklist) on
  use. *Acceptance:* each profile is a skill that loads when invoked; `AI_CONTEXT.md` keeps only the tooling
  reference; the `CLAUDE.md` *Profiles* section points at the skills. *Design:* ✗ open: one skill per profile or
  merged; whether `/test` overlaps the G3 test step; whether `/sync` survives. *Gen surface:* none. *Gen 1 source:*
  n/a (tooling). *Data vs runtime:* neither. *Quirk to assert:* invoking a skill loads its knowledge base, checked
  by invoking each once. *Dependencies:* none.
  **DoR:** ✗ not Ready — gap **2**: a full `/plan` answers the three design questions. Starting recommendation:
  one skill each for `/plan` and `/dev`; fold `/test` into the test step's description; retire `/sync` unless a schema pass
  is planned.

### 4.7 User documentation

- [ ] `/help` route or modal — starter selection, battle controls, status icons, level picker.
- [ ] Expand `README.md` — architecture decisions (three-database model, `IBattleRules` pattern, how to add a move effect or a
  generation).
- [ ] Adapt `GEN_DIFFERENCES.md` into a player-facing "what makes Gen 1 different" explainer.

**DoR (V16), all three:** ✗ not Ready — gaps **1, 2** (scope and acceptance; `/help` is a frontend design). Gen
surface: `/help` and the explainer describe the active generation, so they are profile content. 4–7 are n/a or none.

### 4.8 Game modes: Story (new default) and Sandbox

Requested by Mo 2026-12-27; plan approved the same day. NEW GAME offers STORY first and SANDBOX second. Story opens with
Prof. Oak and three Poké Balls, and the player starts with the one they pick at level 5. Sandbox is the game as it was before
this work. Steps 1 (the server's mode and starter seam) and 2 (mode choice
and Oak's lab) are done (`TODO_ARCHIVE.md` → *§4.8 Game modes, step 1: mode and starter seam* and *step 2: mode choice and
Oak's lab*; current design: `ARCHITECTURE.md` §2.14). Step 3 (Story's early game) became the road to eight badges, below.

**Design shared by all game-mode work:**
- *Mode is its own axis*, beside generation and difficulty: the mode owns the rules of a run, the generation owns the content.
- `GameModeDefinition` (web layer, one registry entry per mode) holds what a mode decides. A later Story feature adds a part to
  it. Code reads the part and never branches on the mode. `RunDirector` and the battle engine never learn the mode.
- This is the new item that the 2026-07-31 ruling asked for if curated starters were ever wanted (`GENERATION_PROFILE.md` §6).
- *Rulings, 2026-12-27:* Story stays on Normal difficulty until the road below is tuned; Oak asks for the player's name (done:
  `TODO_ARCHIVE.md` → *§4.3 Player name*); Oak had no portrait at first (replaced by Story visuals, done 2026-12-28: `TODO_ARCHIVE.md`).
- *Rulings, 2026-12-27 (step 1 review):* an unrecognised difficulty simply counts as Normal, in Story too (a number that
  matches no difficulty is refused; confirmed by Mo 2026-12-28). The existing E2E
  specs are Sandbox specs and enter through Sandbox; Story has its own specs. Story assumes
  roughly the leveling of a base Pokémon game, if somewhat faster (input for the road below).

#### The road to eight badges

Requested and approved by Mo 2026-12-29. A Story run follows Gen 1's path: places, eight gyms and a light frame of story, about a
tenth of the games' story beats. Stops, rewards, drafts and shops stay as they are, and Sandbox doesn't change apart from its invented boss names (step 2b). Six steps, each its
own greenlight and commit; token costs are rough guesses. Replaces "Story's early game", whose problem moves into step 2,
since split into 2a, 2b and 2c. Done: step 1, the simulation of the road (`TODO_ARCHIVE.md` → *§4.8 Road to eight badges, step 1:
simulate the road*), step 2a, the simulation of leg 1 (*step 2a: simulate leg 1*), step 2b, leg 1 in the game (*step 2b: build leg 1*), and leg 2 of step 2c,
with the gym reward (*step 2c: leg 2, Pewter City to Cerulean City*).
Simulation assumptions and results: `ENCOUNTER_DESIGN.md` §9; the legs as built: §10.

**Rulings (Mo, 2026-12-29):**
- *Gym order* is always Gen 1's.
- *The game flow belongs to the generation:* legs, places, Leaders and scenes are one part of the generation's profile. A later
  generation brings its own flow, written fresh or derived from an earlier one.
- *Leader teams* are the original Pokémon, levels and moves for now. Levels and moves can be overridden for our own difficulty
  without touching the original data; that tuning comes later.
- *The rival* is an ordinary trainer with a team, with no system of his own.
- *Badge effects* are included, and the player can discover what each badge does from a description.
- *Wild Pokémon* come from the place's own Gen 1 list. This replaces the first idea, following the type theme, which fits badly (the numbers: `TODO_ARCHIVE.md` → *step 2b: build leg 1*).
- *A leg is several places,* 2 to 4 before each gym. Build it like that first, and let the simulation show whether it works.
- *The boss at the end of an ordinary place* is a strong Pokémon from that place's short boss list, and may offer to join. This replaces
  the first ruling, any strong Pokémon at random, which could bring in one that doesn't belong on the route.
- *A Leader's Pokémon can join* through the gym reward below. This replaces the first ruling, that it never joins. A trainer's Pokémon still can't
  be caught with a ball.
- *A gym pays its own reward: pick one of three.* The Leader's Gen 1 TM; the Leader's Pokémon half the time, otherwise a rare item; a big gold bag.
- *Every Leader is followed by a Poké Center,* the run's last one too, and only then does the run end (Mo, 2026-12-29).
- *After the eighth badge* the run ends as a win, with a short screen of the badges and the team, until the League exists.

**Design shared by the steps:**
- *Leg:* 2 to 4 places, rolled from the run's seed, then the gym. Each leg has a pool of about 6 to 8 places, real routes split into named spots. The player picks
  one of 2 or 3, clears it, heals, and picks again until the gym opens. Example, leg 1: Route 1, Route 22, Route 2 and Viridian
  Forest, then Brock.
- *Place:* a named spot of a real route, with its own Gen 1 Pokémon list, types for show, 4 to 6 stops and a boss. Only the gym has a Leader.
- *Levels follow the path,* not the lead's level, and climb through a leg towards its Leader. Sandbox keeps scaling to the lead.
- *Length:* about 120 stops (8 legs, 3 places, 5 stops), from 64 to 192 at the extremes. Too long means fewer stops per place first.
- *Seam:* the flow is generation content on `GenerationProfile`; `GameModeDefinition` decides whether a run follows it. The engine and
  `RunDirector` never branch on the mode or the generation.
- *Checked against pokered before it goes in:* places, teams, levels, moves and badge effects.
- *Not planned:* HMs, key items, backtracking, walking around towns, side quests. *Later, once the gyms work:* the League, the
  Champion, the Hall of Fame.

**From legs 1 and 2, for the other legs** (the plans and their rulings: `TODO_ARCHIVE.md` → *step 2b: build leg 1* and *step 2c: leg 2*; as built:
`ENCOUNTER_DESIGN.md` §10):
- A place has its own Pokémon list, entered by hand from pokered `data/wild/maps/`; a route splits into named spots that share it.
- Stops are Sandbox's (Mo, 2026-12-29): no special odds, items or trainers per place. An Elite is one Pokémon from the place's list, 1 to 3
  levels higher.
- Length odds and boss levels are set per leg; leg 1's are 2, 3 or 4 places at 20 / 60 / 20% and bosses from 7 to 12.
- The rival, who waits on Route 22 in Gen 1, comes with step 6.
- Beating the last built leg's Leader ends the run as a win in development, after the Poké Center, and none of this is deployed until more legs exist (Mo, 2026-12-29).

- [ ] **Step 2c, legs 3 to 8** (L, *provisional-pending-`/plan`*). **DoR:** ✗ gaps **1, 2, 4, 6**.
  - **Intent:** the same pattern for the other six legs, planned with Mo one leg at a time. Each Leader uses only their strongest Pokémon until step 3.
  - *To settle:* the target levels and stops; the XP pace in Story (the lead outgrows the later gyms, `ENCOUNTER_DESIGN.md` §9); each
    leg's places; whether Story offers Easy, Normal and Hard.
  - **Dependencies:** step 2c, leg 2 (done).
- [ ] **Step 3: trainer teams** (L, *provisional-pending-`/plan`*, ~300k tokens). **DoR:** ✗ gaps **1, 2, 3, 4, 6**.
  - **Intent:** a fight against a trainer with more than one Pokémon, then the full Leader teams. The largest engine change: a battle has
    one foe today (`Battle`, `BattleRunEvent`).
  - *Leader data (Mo deferred it here from step 2b, 2026-12-29):* `StoryLeader` holds one signature move and Gen 1's five DVs. Later generations
    give Leaders full move lists and six values, so its shape and `EncounterFactory.CreateLeaderAsync` are reworked with the teams.
  - *To settle:* when the next Pokémon comes in and what the player may do then, trainer names and messages, XP per Pokémon, prize
    money, how the screen shows the foe's remaining team, whether a Leader's items (*Gym Leaders use items*, below)
    stay one of each per fight or become a count per Pokémon as in Gen 1.
  - **Gen 1 source:** pokered `engine/battle/core.asm`, `data/trainers/`. **Data vs runtime:** engine, wire and client.
  - **Dependencies:** step 2b (done). The next Pokémon's "… sent out X!" line reuses the trainer intro's (`trainers.sentOut`).
- [ ] **Step 4: badges and map** (M, *provisional-pending-`/plan`*, ~120k tokens). **DoR:** ✗ gaps **1, 2, 6**.
  - **Intent:** a badge case, gym markers on the map, and Leader portraits. All eight are already downloaded and listed
    by the generation (`gen1Trainers.ts`; `TODO_ARCHIVE.md` → *§4.5 Trainer intro before a fight*).
  - **Data vs runtime:** run state, wire, client and the importer's asset download. **Dependencies:** step 2b (done).
- [ ] **Step 5: badge effects** (S–M, *provisional-pending-`/plan`*, ~80k tokens). **DoR:** ✗ gaps **1, 2, 3, 6**.
  - **Intent:** Gen 1's badge stat boosts for the player's Pokémon, each described on its badge in the case.
  - *To settle:* which of Gen 1's boost quirks to copy (`GEN_DIFFERENCES.md`, "Badge boosts"), and the seam member.
  - **Gen 1 source:** pokered `ApplyBadgeStatBoosts` (`engine/battle/core.asm`). **Data vs runtime:** engine and client.
  - **Dependencies:** step 4.
- [ ] **Step 6: story scenes and the rival** (M, *provisional-pending-`/plan`*, ~120k tokens). **DoR:** ✗ gaps **1, 2, 6**.
  - **Intent:** short scenes of 2 to 4 lines on Oak's stage, always skippable, at a fixed point in their leg whichever places were
    picked: Mt. Moon (Team Rocket after fossils), S.S. Anne (the rival's fight), Celadon (the Rocket hideout), Pokémon Tower (Marowak's
    ghost), Silph Co. (Rocket takes over), Viridian Gym (Giovanni is Rocket's boss).
  - *From leg 2:* a road with 2 places skips Mt. Moon, so the scene there needs a fallback.
  - **Gen-variable surface:** the script and pictures are the generation's. **Data vs runtime:** wire and client, plus the rival's team.
  - **Dependencies:** step 3 for the rival's fight; the scenes need only step 2b (done).

#### Gym Leaders use items

- [ ] **Gym Leaders use items (M, user 2026-12-31; about 220k tokens).** From Misty on, each gym Leader can use one potion and
  one Full Heal in the fight, by the rules Gen 1's trainers follow. Today no foe uses items.
  **DoR:** ✅ Ready (plan approved by the user 2026-12-31).
  - **Acceptance:** in a Story gym from the second on, an item replaces the Leader's move for that turn. The log reads "MISTY
    used POTION on STARMIE!" or "MISTY used FULL HEAL on STARMIE!". Brock, wild Pokémon, Elites, place bosses and Sandbox use
    none.
    - *Potion:* below 1/4 of max HP, with a 50% chance each turn until it is used. It is the best one Gen 1's shops sell at
      that point (pokered `data/items/marts.asm`): Misty a Potion (20 HP; her Starmie has 59), Lt. Surge, Erika and Koga a
      Super Potion, Sabrina, Blaine and Giovanni a Hyper Potion. Each later Leader's is added with their leg.
    - *Full Heal:* on the Leader's first turn to act with a status condition, always. It cures status only.
    - Only one item per turn; when both are possible, the Full Heal goes first.
  - **Design:** `StoryLeader` gets a list of items, each with its count, trigger (status or HP limit) and chance; Brock's stays
    empty. `RunDirector` gives only the gym fights an item supplier, through `BattleRunEvent` to `Battle`, so the simulator
    takes the same path. `Battle` checks for an item when the foe's slot comes up; a use takes the whole slot, and
    end-of-turn damage still follows. The move picked first still decides who goes first. Both items reuse `ItemEffects`;
    `ItemUsed` gains the Leader's name for the log line. The roll is drawn only when a potion could be used.
  - **Gen-variable surface:** the items and odds are data on the generation's story flow. Two `IBattleRules` members: the
    timing, because Gen 2 decides and uses the item before the player's move, and never while the foe is locked into a move
    (pokecrystal `engine/battle/core.asm`, `Battle_PlayerFirst`; `engine/battle/ai/items.asm`, `AI_SwitchOrTryItem`); and
    whether a trainer's cure gives back the stats lost to the status. The log line is the presentation's.
  - **Gen 1 source:** pokered `engine/battle/trainer_ai.asm` and `data/trainers/ai_pointers.asm`; the speedrun wiki's trainer AI
    table agrees on all eight Leaders.
    - *When:* `TrainerAI` runs as the foe's slot comes up, so after a faster player's move. Nothing checks sleep, paralysis, a
      trap or a locked-in move, so none of them stops an item.
    - *How often:* each class has a count that refills with every Pokémon sent out, and its own chance and HP limit
      (`AICheckIfHPBelowFraction`, strictly below).
    - *Gen 1's own items:* Brock 5 Full Heals (whenever statused), Misty X Defend, Lt. Surge X Speed, Erika Super Potion (50%,
      below 1/10), Koga 2 X Attacks, Sabrina Hyper Potion (25%, below 1/10), Blaine 2 Super Potions (25%, at any HP),
      Giovanni Guard Spec.
    - *Full Heal:* `AICureStatus` clears the status and the Toxic bit only, so the Speed or Attack lost to paralysis or burn
      stays lost. The player's Full Heal gives it back.
    - *Our deviation:* these two items replace the Leaders' own. The potion's odds are Agatha's (50%, below 1/4), because at
      1/10 Starmie would have to survive on 4 HP or less. The Full Heal follows Brock's rule, once instead of five times. No
      Gen 1 Leader has both, so their order is ours.
  - **Data vs runtime:** engine, wire and client. No import: the items are already in `items.db`.
  - **Quirk to test:** full-battle tests with forced rolls pin: an item replaces the move and comes after a faster player's
    move; exactly 1/4 HP doesn't trigger the potion; both work while asleep, and neither is used twice; the Full Heal goes
    before the potion and leaves paralysis's Speed cut in place; a locked-in move doesn't advance on that turn; Brock, a wild
    foe and a Sandbox boss use none. Vitest pins the log line. "E2E:" none.
  - **Simulation, after the build and before the commit:** `RunSimulator --rules legs`, 600 runs per starter, seeds 2001 to
    2600, three times: no items, potion only, both. Report Misty's win rate and how often each item is used; the results go
    into `ENCOUNTER_DESIGN.md` §9. Before the change she is beaten in 37% (Charmander), 98% (Squirtle) and 100% (Bulbasaur)
    of the runs that reach her. If any starter drops by more than 5 points, stop and bring Mo the numbers with a weaker
    setting (a 25% potion chance, or no Full Heal).
  - **Docs to fix with it:** `GEN_DIFFERENCES.md`, Toxic after a cure, says "our foes use no items".
  - **Dependencies:** none. Step 3 (trainer teams) builds on it.

---

## 5. UX, accessibility and robustness (all unverified unless noted)

Nothing open.

---

## 6. Test and CI infrastructure

**Standing guidance** (not tasks):
- *A seed is not determinism.* A seed fixes the server's RNG stream, but the client's move sequence draws from it, so
  a spec that races (polling, `waitFor` timeouts, a swallowed click) plays out a different run under load. A seeded
  spec is deterministic only if its driving loop is **paced** — settle each turn before the next input — or it is
  written not to care, or it bypasses a gated offer under Dev Mode (`forceDraft`). See `e2e/README.md`.
- *Vitest owns pure decision logic; Playwright owns anything needing the full stack or the DOM.* Do not add a second
  DOM harness (`jsdom`/RTL) to re-assert what E2E already renders.
- *E2E is user-only for the agent, except an item's finish step* (2026-07-26; amended 2026-12-17): the suite is ~4
  min for 38 tests and the only one with real flakes, so the G3 test step runs `.\test.ps1 -Dotnet -Web`. An item whose
  entry names specs on an "E2E:" line then runs those specs (G6); any other E2E run is the user's, and the agent may
  only *recommend* the narrowest `.\e2e.ps1 -Spec <file>`.

**Open:**
- [ ] *(small)* **The client `RunFaulted` handler is unpinned.** The server half is covered (`GameSessionLifecycleTests`);
  nothing tests the client side (`clearActiveGame()` and the bounce to Title with the notice). Stands on its own;
  The R1d-c takeover panel did not close it.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 7**. *Drafted:* acceptance, a Vitest test pins that `RunFaulted` clears the
  saved game and returns to Title with a notice; the design (extract the handler logic or test it in place) is open.
  Gen surface none; runtime client.
- [ ] *(small)* **`voluntary-switch.spec.ts` is still slow (~3 min standalone).** Its seed walk forces a themed draft
  via `forceDraft` yet still burns several seeds before reaching a switchable turn; investigate why seeds 1–3 fail
  even with the draft forced (e.g. battle-one losses) or give the walk a faster-fail path.
  **DoR (V16):** ✗ not Ready — gaps **1, 7** (investigate first). *Drafted:* acceptance, the spec passes standalone
  in under 60 s on your run. A likely dependency is §4.6 Dev Mode "force the first enemy". Gen surface none; test
  only.
- [ ] *(low)* **`evolution.spec.ts` doesn't pin the nameplate-follows-evolution fix** — its ALLOW case reads the
  nameplate only after the *next* `BattleStarted`, so it would pass without the fix. Add an assertion right after the
  evolution is confirmed. Not verified by a Playwright run (E2E is user-only).
  **DoR (V16):** ✗ not Ready — gap **1** (drafted below), plus your go-ahead on `.\e2e.ps1 -Spec evolution`.
  Acceptance (drafted):
  the ALLOW case asserts the evolved name in the nameplate before the next `BattleStarted`. Gen surface none; test
  only; no dependencies.
- [ ] **E2E play helper hangs when the move grid is left open** (S, found 2026-10-28 during R1d-f; filed by user
  ruling). If `chooseBestMove` / `chooseMove` leaves `.move-grid` open without picking a move (seen with BULBASAUR
  deep in a run, likely around SOLAR BEAM's charge turn; unconfirmed from the trace), `playCurrentRunUntil`'s next
  pass clicks the hidden FIGHT button and waits out the whole test timeout instead of failing.
  **DoR:** ✗ not Ready — gap **2**: the design waits on confirming the trigger.
  - **Acceptance:** a left-open grid is closed (BACK) or its move picked on the next pass; a spec never waits on a
    hidden FIGHT button; a BULBASAUR run plays through a charge turn.
  - **Design (pending):** first confirm the trigger from the trace (`test-results/reconnect-…-chromium/trace.zip`
    of the 2026-10-28 BULBASAUR run, if still on disk); then the helper checks for an open grid before clicking FIGHT.
  - **Gen surface:** none. **Gen 1 source:** n/a (the client's handling of a two-turn move, not the mechanic).
    **Data vs runtime:** E2E helpers only. **Quirk:** "a charge turn never strands the play loop".
    **Dependencies:** none.
- **Flake watch:** `endless-chain.spec.ts` *"a run ends when the player faints"* failed once in a full 2026-07-26 run
  (no `Run over` line after 1m10s) but passes in 7.3 s alone — consistent with the documented "a long run
  accumulates abandoned server-side runs" degradation, not a code defect.
- [ ] *(small)* **Tighten `encounter-map.spec.ts` and `cadence.spec.ts`** (S, from §7.6 V14, ✗ not Ready).
  `encounter-map.spec.ts:94` ignores `playToNextEncounter`'s returned log, so a loss surfaces later as a confusing
  ladder failure (read-confirmed). `cadence.spec.ts`'s `usedWhileFull` accepts any "used X!" line while the enemy
  is at full HP — the enemy acting first, a status move or a miss pass it, and the run is unseeded (read-confirmed).
  *Drafted mini-DoR:* acceptance — encounter-map asserts the returned log shows a win before the ladder step;
  cadence seeds its run and requires the player's own damaging move followed by an enemy HP drop. Gen-variable
  surface: none. Test: the user runs `.\e2e.ps1 -Spec encounter-map` and `.\e2e.ps1 -Spec cadence` (E2E is
  user-only). **Gap:** the user's go-ahead on the E2E runs; cadence needs a seed that reaches a hit on turn one.
  **DoR (V16):** ✗ not Ready — confirmed as above (your E2E go-ahead and the cadence seed).
- [ ] *(small)* **Deduplicate the test helpers — E2E half** (M, from §7.6 V14, ✗ not Ready). The seeded-start
  preamble in three E2E files (`helpers.startBattle`, `encounter-map.spec.ts` `gotoOpeningRouteChoice`,
  `reward-drop.spec.ts` `startSeededRun`) (read-confirmed). The C# `Fighter` half shipped (see the archive).
  *Drafted mini-DoR:* acceptance — one seeded-start helper in `e2e/helpers.ts`; no behaviour change. Gen-variable
  surface: none. Test: the user's run of the three affected specs. **Gap:** the user's go-ahead on the E2E runs.
  **DoR (V16):** ✗ not Ready — confirmed as above.

---

## 7. Infrastructure, tech debt and hygiene

### 7.1 Infra, CI/deploy and scripts (unverified)

- **Pre-commit hook gaps (split out of the dev-script item, user ruling 2026-10-10; Parts B and C, the `-StartStack` leak and the dotnet path gap are closed or archived; each needs its own entry before work). Tooling only, verified by manual reproduction (no Pester/shell harness, user ruling 2026-10-10):**
  the hook checks the working tree, not the staged snapshot (fix needs `git stash --keep-index` or a temp
  worktree, **M**, riskier; until then `directives/ClaudeDirectives/environment.md` rule 4 keeps the tree clean by
  hand).
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6**.
  - **Staged-snapshot (drafted):** acceptance, a commit whose staged file differs from the working copy is checked
    on the staged content.
  - Tooling only, verified by manual reproduction.
- **Abuse protection for the public endpoints (M, low priority — user ruling 2026-10-11; shelved, user
  2026-10-17: not needed now, the numbers below stay as the starting point when reopened).** *Verified (§7.6 V3,
  `TODO_ARCHIVE.md`):* no rate limit on `POST /api/game/start`, no cap on concurrent runs or connections, no Fly
  concurrency block, and a run in an open idle tab never ends (unclaimed runs are evicted after 2 min, disconnected
  ones after the 60 s grace). **Not Ready — needs your numbers and one UX call.** Suggested starting
  points, to confirm or change: about **10 starts per minute per visitor** (needs `UseForwardedHeaders` reading
  Fly's client IP, since the limit is per visitor); **200 live runs** in total (pending + active), with `/start`
  answering 503 above it; a Fly `[http_service.concurrency]` block at **soft 200 / hard 250** connections; and
  ending a connected run after **30 minutes with no input**, which needs the player-facing notice designed
  (§2's `RunFaulted`-style transport notice is the likely shape). Acceptance and tests to be written once the
  numbers are set.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6** wait on your numbers and the idle-notice UX call. Gen surface none;
  runtime/web plus `fly.toml`; depends on `UseForwardedHeaders` (§9).

### 7.2 Dependencies

Nothing open. The shipped and the dev-only advisories were both cleared 2026-12-23 (archived).

### 7.3 Watch items — do not refactor speculatively

*DoR (V16): watch items are triggers, not greenlightable items, so they are not audited. The exception is the dead
code line, marked below.*

- [ ] `AttackAction` still has large methods after the roll-order rewrite (`ExecuteAsync` ~190 lines, `ResolveDamage`
  ~115, `TryApplyStatEffect` ~65; the old `ResolvePreDamageGates` is gone, split into `TryRollBeforeHitTest`,
  `RollStrike`, `Connects` and friends); central and well-tested — revisit only if a change makes it hurt.
- [ ] `Console.WriteLine` is the web layer's whole logging strategy (no `ILogger<T>`); do it as a mechanical pass the
  first time a real Fly.io debugging need bites.
- [ ] `Battle`'s constructor is at 15 parameters (recounted 2026-10-17); apply the `RunDirectorOptions` precedent (a `BattleOptions` record
  for the optional tail) the next time a feature has to touch the signature anyway.
- [ ] `EncounterFactory`'s profile threading is growing the same way (`BuildCreature` is at 8 parameters;
  `profile` + `allMoves` + `rng` travel together). The next time a feature widens these signatures, consider a small
  run-scoped parameter object that keeps the threading explicit and required.
- [ ] `BiomeDefinition.MapX`/`MapY` are now vestigial (the procedural layout replaced them); removing them means
  updating `BiomeTests.cs`'s pinning test. Low priority.
- [ ] `IslandLayoutGenerator` is fuzz-validated for 2–12 biomes (matched to `RunBiomeMapSize` = 10); it needs
  hardening first if a future roster grows past ~12 or `RunBiomeMapSize` is raised.

### 7.4 Stale comments and docs (unverified; code comments should shrink toward the comment budget as touched)

The stale comments the sweep listed were fixed 2026-10-03 (`bag.ts`, `timeline.ts`, `Wallet.cs`, `AttackService.cs`,
`Gen1TypeChart.cs`, `BattleIntegrationTests.cs`, `battle-ui-cues.spec.ts`, and the three `TODO.md` pointers in
`EvolutionImport.cs`, `MoveImport.cs`, `PartyExpShareTests.cs`).

Nothing open. The INFO tab's later-generation rows were deleted 2026-10-31 (`TODO_ARCHIVE.md` → "§7.4 The INFO tab's
later-generation rows").

### 7.5 Speculative, unverified — check before filing as real

Nothing open. The list was verified and its findings fixed or filed in §7.6 V15 (`TODO_ARCHIVE.md` → "§7.6 V15 —
speculative list (§7.5)").

### 7.6 Verification pass over the unverified findings — complete

Done 2026-10-17 (V1–V16, nothing open). The per-slice records, the process, the verdict-tag legend and the slice index
are in `TODO_ARCHIVE.md` → "§7.6 V16 — full Gate 1 audit" (the pass as a whole) and "§7.6 V1" … "§7.6 V15". The
V16 audit's summary table is archived there too; the standing audit is the inline **DoR (V16)** marker on each open
entry above, kept current as entries change.

---

## 8. Open decisions (each needs the user; recommendation first)

None open. The 2026-10-17 rulings are recorded in each entry. New decisions go here as a row: the decision, the
recommendation, and what it unblocks.

---

## 9. Settled — do not re-raise

- **No `save.db` (`PlayerSave`/`SavedCreature`) in the development phase** — declined (user ruling 2026-10-03,
  moved here 2026-11-15); reopen only by your ruling. The parked design is in `TODO_ARCHIVE.md`; the Fly
  single-machine constraint it would lift stands (`ARCHITECTURE.md` §2.7).
- **Evolution stones** (rulings by Mo, 2026-12-24): a stone is offered only when a party member can use that exact stone;
  two Rider warnings in `EvolutionResolution.cs` (namespace
  vs folder, culture-sensitive `ToUpper`) are waived. Record: `TODO_ARCHIVE.md` → *§4.1 Stone evolutions*.
- **Evolution screen** (ruling by Mo, 2026-12-30, replacing 2026-12-25): every evolution, on the field or benched, plays on the
  full screen, a React overlay; there is no in-place animation. Record: `TODO_ARCHIVE.md` → *§4.5 One evolution animation for every
  Pokémon* (before it: *§4.5 Evolution screen for benched members*).
- **The PC** (rulings by Mo, 2026-12-30): from a join offer only the newcomer can go there; the PC heals nothing and a
  Poké Center's heal comes after it; taking a Pokémon out recalculates its stats with Stat Exp (Gen 1's "box trick").
  Waived: a Leader's Pokémon uses the catch line ("was transferred to BILL's PC!"), and the `StorageRunEvent.cs` namespace
  vs folder warning. Waived 2026-12-31: a refresh in the instant the lead leaves can show no lead until the next party
  update; and, until Gen 2 is built, that taking out leaves HP and status alone stays inline (revisit with Gen 2, which
  restores both, `GEN_DIFFERENCES.md`: it then needs a `PcRules` value that the swap check in the engine and `pcMove.ts`
  read too). Record: `TODO_ARCHIVE.md` → *§4.2 A PC for a full party*.
- **Stone encounter floors** (rulings by Mo, 2026-12-25): Nidoking and Nidoqueen floor at 23, and Clefable may hold
  Metronome at 12. Reasons: `ENCOUNTER_DESIGN.md` §3.8. Record: `TODO_ARCHIVE.md` → *§4.2 Moon Stone encounter floor*.
- **CHECK POKEMON status screen** (rulings by Mo, 2026-12-27): the field labels (EXP POINTS, OT/ and the like) stay inline
  as UI text, only the page and stat-row labels are in the registry; DV, EV, base stat total and the move details stay as
  small print, though Gen 1 shows none of them there. Record: `TODO_ARCHIVE.md` → *§4.3 4d+ · CHECK POKEMON: Gen 1 status
  screen*.
- **CHECK POKEMON stat bars** (rulings by Mo, 2026-12-29): the bars never count EVs, in VS ALL or VS SAME SPECIES, because it
  makes them confusing; no automated test that the choice holds across party members. On Dev Mode's foe sheet a
  transformed foe's bars describe its original Pokémon beside the target's printed values. Record: `TODO_ARCHIVE.md` →
  *§4.5 CHECK POKEMON stat bar switch*.
- **CHECK POKEMON during Transform, Conversion or Mimic** (rulings by Mo): the party sheet is display only, so choosing the
  party values stays inline with no generation seam (2026-12-27); Dev Mode's ranges on that sheet use current stats and types
  and cover only moves usable now (2026-12-29). Just after a page refresh, that sheet can briefly show the copied move's
  range in Dev Mode; it corrects itself and is left as is (2026-12-29). Record: `TODO_ARCHIVE.md` → *§4.3 CHECK POKEMON
  during Transform, Conversion or Mimic*.
- **Ether and Elixir during Transform or Mimic** (rulings by Mo, 2026-12-29): Gen 1's PP wipe is kept, so a transformed
  Pokémon's copied moves can drop to 0 PP after a PP item; that a PP item refills the Pokémon's own moves stays inline with no
  seam, since Gen 1 and Gen 2 agree (waived). Record: `TODO_ARCHIVE.md` → *§3.1 Ether and Elixir during Transform or Mimic*.
- **Tidy look** (rulings by Mo, 2026-12-27): no dot texture except on the map's terrain; the corner notches stay, the
  prompts and the battle log keep the heavy double frame and their size, and the BAG keeps its layout. Record:
  `TODO_ARCHIVE.md` → *§4.3 Tidy look, step 1: shared panel style*, *step 2: battle screen*, *step 3: prompts*, *step 4: title,
  starter select, Settings* and *step 5: map and encounter path*.
- **Status badge words** (rulings by Mo, 2026-12-27): bad poison reads PSN everywhere, though the label then no longer
  tells it from poison; the words stay inline as UI text on the nameplates, the party strip and CHECK POKEMON. Record:
  `TODO_ARCHIVE.md` → *§4.3 4d+ · Status badge words*.
- **Loot-drop popup** (rulings by Mo, 2026-12-27): a small nameplate-style box, not a double-line message box; it stays
  put and only fades; its wording stays inline as UI text. Record: `TODO_ARCHIVE.md` → *§4.3 4d+ · Loot popup: Kanto
  Sage skin*.
- **Battle HUD and move menu** (rulings by Mo, 2026-12-27): the FIGHT menu stays a tidied 2×2 grid, not a framed list or
  Gen 1's list with a side box; the status takes the level's slot; the power pill's colours are gone, which replaces the
  2026-08-04 ruling that kept them. Record: `TODO_ARCHIVE.md` → *§4.3 4d+ · Battle HUD and move select*.
- **Story's ball pick** (rulings by Mo, 2026-12-28): the balls are our own red drawing, not the BAG's orange sprite; the picked
  Pokémon appears among the three balls, never as a separate picture; a small card stands in for Gen 1's Pokédex page; and
  another ball can be picked during the question without a NO. Record: `TODO_ARCHIVE.md` → *§4.8 Story visuals, step 2: the
  ball pick*.
- **Story's text appears a line at a time** (ruling by Mo, 2026-12-28): Oak's lines don't type out letter by letter as in Gen 1;
  the difference is accepted. This was Story visuals step 3. The battle log's Text feel (§4.5) is a separate item.
- **Story's gym** (rulings by Mo, 2026-12-29): a double knockout against the Leader still asks who leads next, because the run will
  go on past the gym later; a trainer's Pokémon can never be caught with a ball and a Leader is a trainer like any other, so the gym
  needs no rule of its own. Record: `TODO_ARCHIVE.md` → *§4.8 Road to eight badges, step 2b: build leg 1*.
- **Trainer intro** (rulings by Mo, 2026-12-29): the trainer slides in from the right, though Gen 1's come from the left;
  the titles read "Leader Brock" and "Trainer Quill"; the Elite and boss banners and the VS line stay beside the new lines.
  Waived: a page refresh between two fights skips the next trainer's intro (the VS line still names them), and a missing
  picture keeps the intro's wait (2.5 s since the follow-up). Waived until a second generation is added: `missingTypeAssets` not covering trainer classes,
  and no test tying the picture names to the importer's list. `BattleScene.test.ts` alone may stand in for Phaser, an
  exception to `MoDirectives/testing.md` rule 5. The follow-up, approved with a mock-up: the trainer is about half the field tall,
  its lines also show in a box beside it (Gen 1 uses its normal text box), and it stays 2.5 s. The box and its text were later made about
  20% smaller, with a 22em width limit (2026-12-30). Record: `TODO_ARCHIVE.md` →
  *§4.5 Trainer intro before a fight*, *§4.5 Bigger trainer intro with its own text box* and *§4.5 Smaller trainer text box*.
- **Player name** (rulings by Mo, 2026-12-28): names and nicknames keep their typed case; the Gen 1 character set and a
  pasted name losing letters to leading spaces are waived; after SKIP the answer goes to the balls with no reply from Oak;
  Escape does nothing at the name question; no preset names. Record: `TODO_ARCHIVE.md` → *§4.3 Player name*.
- **Turn divider in the battle log** (rulings by Mo, 2026-12-30): a very unobtrusive look; every turn gets one, turn 1 included; the word
  "Turn" stays inline as UI text (waiver of `generation-seams.md` rule 4). Record: `TODO_ARCHIVE.md` → *§4.5 Turn divider in
  the battle log* and *§4.5 Turn divider on turn 1*.
- **No `data-testid` attributes** — deferred: specs lean on stable semantic classes; add one only where a class proves
  brittle.
- **No visual-regression canvas snapshots** — skipped for maintenance cost.
- **RC tags may point at any commit** — accepted policy (user ruling 2026-10-11, §7.6 V2): the deploy trigger
  matches the tag name only; no on-`master` check (`MoDirectives/authority.md` rule 3).
  Since 2026-12-18 the deploy's `check` job also needs a green E2E smoke run on the tagged commit
  (`TODO_ARCHIVE.md` §7.1).
- **The production container runs as root** — accepted (user ruling 2026-10-11, §7.6 V2): the runtime stage keeps
  the `aspnet` image's default user; don't re-file `USER $APP_UID`.
- **The Docker build re-downloads sprites on any source change, and base images are tag-pinned** — accepted (user
  ruling 2026-10-11, §7.6 V4): the `assets` stage's `COPY . .` and the tag pins stay; don't re-file layer-cache
  tuning or digest pinning.
- **No `UseForwardedHeaders`; server exhaustion unmeasured** — accepted for now (user ruling 2026-10-11, §7.6 V3):
  nothing reads the client IP or scheme today. Revisit together with the abuse-protection entry in §7.1, whose
  per-visitor rate limit would need it.
- **Replay on every reconnect** is the accepted design (the server can't tell a blip from a refresh); the client
  tolerates it (`replayDedupe`).
- **`pr-review` and `requirements-review` run when G3 applies** (user rulings 2026-12-23): on logic-heavy code;
  don't re-widen `pr-review` to every product-code diff, or narrow `requirements-review` to battle/stat/move work.
- **RNG seam closed:** don't re-file the `AlwaysHit`/`AlwaysCrit` shim idea, the unseeded web composition root, or
  "Roll\* ignores the battle seed" (production per-run web seed also closed 2026-06-17).
- **Event wire contract** is guarded field-by-field automatically (`EveryBattleEventProjectsAllOfItsFields`); don't
  re-file "add a guard per event" — a one-off test is only for values/semantics.
- **TypeScript is typechecked** (`tsc --noEmit` in the pre-commit hook and `test.ps1`); `tsconfig` covers `e2e/` as
  well as `src/` — keep it that way.
- **The frontend stays deliberately un-linted and un-formatted** (user ruling 2026-07-17); `tsc` is the only frontend
  gate. Don't re-file it.
- **DB services skip try/catch** — decided, not a gap: they are thin EF pass-throughs, and every real caller wraps the
  operation at its boundary (`DEV_STANDARDS.md` → Error Handling).
- **Every run prompt is `'blocking'` by construction** — each parks a server-side await, so dismissing one would
  strand the run; don't re-file "the modals should close on Escape". Escape is an answer, not a dismissal: on the
  evolution, shop, acquisition, nickname, move-replacement, move-teach and Poké Center prompts the `{ onBKey }` variant sends Gen 1's B once per
  press, and a backdrop click never answers a prompt (shipped 2026-11-21; `TODO_ARCHIVE.md` → "§4.5 Escape = B").
- **BST tier bands stay as they are** (user ruling 2026-10-06): the tier multipliers and `K` were tuned on modern
  base stats and are not retuned after the real-Gen-1 import — no measured problem. Reopen only on a playtest report.
- **The other Yellow availability corrections and an evolve-only rule** — not pursued (user ruling 2026-10-17):
  the type is never shown and only gates the wild pool, so Eevee `GameCorner` → `Gift`, Wigglytuff → `GameCorner`
  and a rule for evolve-only forms change nothing in play. Only Lickitung was worth fixing (shipped 2026-10-18; `TODO_ARCHIVE.md` → "§3.2 Lickitung wild in Yellow").
- **The map peek may cover the player nameplate at small sizes** — accepted (user ruling 2026-10-17): at 800×600
  the 2.6 s auto-peek covers `.player-corner`; the risk is accepted at that resolution (reproduced in §7.6 V15).
- **No per-area encounter floor** — accepted for now (user ruling 2026-10-17): `PickByBst`/`ScaleWildLevel` select
  by BST band only, and the evolution floor (`EvolutionMinLevel.Compute`, `ENCOUNTER_DESIGN.md` §3.8) already
  keeps evolved forms out of low levels. Reopen on a playtest report.
- **The client chooses the run `Seed`** — kept (user ruling 2026-10-17): `?seed=N` drives the E2E and Puppeteer
  reproductions; don't re-file "the server should assign it" (surfaced by §7.6 V4).
- **`RunLoop.cs`'s ~28 types are fine** — a cohesive vocabulary file; don't split it on a type-count metric.
- **`RunLoop`, `RewardRunEvent`, `AcquisitionResolution`, `CompositeEvaluator` and `MoveEvaluators` are tested** —
  refuted 2026-10-17 (§7.6 V15): named tests reach each; don't re-file them as "untested types".
- **WAIVED (user):** the `SignalRInput` cancel/prompt race (abandoned-run task leak) — until a save/persistence
  layer exists; no pinning test for `items.db`'s contents (production ships the committed clean db);
  `StarterSelection` seeding from `DEFAULT_GENERATION` (the 4d+ generation picker replaces the line), and since
  2026-12-28 `StoryIntro` too (its starters, level and lines are the generation's, behind the seam); the Settings
  difficulty dial's self-referential-scaling limitation; the encounter map's dead-end-fallback orphan-waypoint edge
  (unreachable in a connected run map).
- **WAIVED (user 2026-12-03): these may stay inline** under `generation-seams.md` rule 4, as out-of-battle or ancillary:
  the four move slots, the XP growth curves and the level cap of 100, the HP gained on a level-up, the Poké Center heal,
  evolution and move learning (except the moves of skipped levels, behind `SkippedLevelsTeachMoves` since 2026-12-15),
  a level-up's single message and box (display only, waived 2026-12-15), the layout of several level-up boxes (display
  only, waived 2026-12-16), when a Fly or Dig user's sprite returns (display only, waived 2026-12-16), Dev Mode's
  damage range, the AI weights (behind `IBattleAi`), and a mutual KO counting as a win (a run rule). Also waived,
  2026-12-02: a new Toxic restarting its counter.
- **Moves of skipped levels (user 2026-12-30):** a run offers every level gained, replacing the 2026-12-15 ruling for
  runs. After an evolution in the same win the new form skips every move the old form offered, the final level's
  included, also after a single level; this replaces the same day's earlier acceptance of a repeat at the final level. A
  stone from the same win's reward can still repeat one, and stones stay as they are (`TODO_ARCHIVE.md` → *§4.2 Moves of
  skipped levels* and *§4.2 Evolved forms' repeated moves*).
- **WAIVED (user 2026-12-28), Story page:** no retry button when the starters fail to load (BACK then STORY, or a reload,
  loads them again); a double click on YES skips the energetic line.
- **WAIVED (user 2026-10-18): no test for a generation response with no list at all** (e.g. `{}`; the `?.moves` /
  `?.pokemon_species` null path in the importer). The empty-list and no-usable-URL shapes are pinned; this third one
  is a tiny risk and the test was declined as not worth the cost. Don't re-file it.
- **No other generation's rows in the catalogs "as scaffolding":** a future generation needs the schema, not a stray row
  (§4.4; `DATA_IMPORT.md` §4.5).
- **Repo docs and comments can be wrong about Gen 1/Gen 2:** `GEN_DIFFERENCES.md` and three code comments misstated the
  Gen 2 type-chart changes (corrected 2026-10-03 against pret/pokecrystal). Verify against the primary source.
- **The 2026-07-19 repo-wide PR-audit is fully closed** — don't re-file "Repo-wide PR-audit findings" as an open
  section.
- **Struggle's power, accuracy and type stay as move data in `Creature.cs`; no line on an invalid non-FIGHT input choice** — waived (user rulings 2026-12-10, Inline rules F-b): `moves.db` has a `struggle` row the game doesn't read (`GENERATION_SEAMS.md` notes it); don't re-file either.
