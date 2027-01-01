# ENCOUNTER_DESIGN.md — the roguelite encounter layer (design v0, 2026-06-27)

> **Status: design, not yet code.** This is the `/plan` output for the **Encounter Logic** gate in `TODO.md`
> — the deliberate, balance-aware design that must exist *before* any acquisition/catch mechanic is built. It
> defines *what the player faces*, *how the run is shaped around it*, and *how/whether a creature can be
> acquired*. §1–5 are the target model; §6 maps it onto the code that exists today; §7 is the phased build.
>
> **Companions:** `GAME_LOOP.md` (the run/event model this plugs into — a node is an *event*), `DESIGN_GUIDES.md`
> (Gen 1 mechanics, the roguelite/autobattler/fusion influences), `GENERATION_SEAMS.md` (the seams every
> generation-variable rule rides), `STATE_MODEL.md` (permanent vs transient creature state across a run),
> `TODO.md` (the gate + the deferred acquisition cluster this unblocks).

---

## 0. Why this design exists (the gate)

This is a **roguelite**, not a normal Pokémon game. If the player can acquire *truly random* creatures against
an *undefined* encounter distribution, the power curve balloons and one lucky pickup breaks a run. So three
things must be designed **together**, before any catch code:

1. **Run shape** — how encounters are sequenced and chosen.
2. **What you face** — the encounter pool per place and per depth.
3. **How/whether you can take it** — the acquisition channels and their guardrail.

The seam already exists (`EncounterSelector.PickByBst`, `EncounterFactory.CreateEnemyAsync`,
`EncounterFactory.ScaleWildLevel`, `BattleRunner.RunAsync`). This document turns that mechanism into a design.

---

## 1. Run model — a graph of themed biomes under a regional origin

A run is **not** the current flat endless chain. It plays out across a **graph of biomes**:

- **Biome** — a cluster of branching nodes sharing one **type theme** (e.g. *Bug Forest* → Bug/Grass/Poison).
- **Graph, not a line** — biomes connect by **sensible geographic adjacency** (Forest → Cave → Mountain) and
  may **intersect**: an intersection point lets a path cross from one biome's cluster into an adjacent biome's.
  The player **charts a route** through this graph — route choice is the core roguelite verb.
- **Fair opening** — the **first** route choice guarantees at least one offered biome is a *favourable*
  matchup for the chosen starter (its type hits that biome's theme super-effectively, read off the active
  `ITypeChart`), so a run never opens with only bad lanes. First choice only; later choices are the plain
  neighbour sample (a starter with no super-effective coverage, e.g. pure Normal, falls back to the sample).
- **Regional origin** — every biome belongs to an overarching region: **Kanto** first (matches the Gen 1
  focus), Johto/etc. later. A run is seeded within a region. This "origin" axis lines up with the
  **multi-generation roadmap** (`TODO.md` §4.4): a new region is largely a new biome set, not
  new loop code.

The biome theme is the **cascade root** that ties the whole layer together:

```
biome type theme  ──▶  type-filtered encounter pool  ──▶  fought-only acquisition pool
   (authored)            (PickByBst within theme)            (offer only what you fought here)
```

This single cascade gives theming, balance guardrail, and acquisition source from one authored fact.

---

## 2. Biomes — curated, region-grouped, seeded per run  *(Phase 1 spec)*

### 2.1 Data model  *(✅ implemented — `creaturegame/Creatures/Biome.cs`)*

A biome is **authored design content** (not imported — there is no per-area location table in `pokemon.db`;
`PokemonGameAvailability` carries only `GameVersion` + `AvailabilityType`). It lives in a **static C# registry**
— no migration, unit-testable, and biomes change with design, not with a PokeAPI re-import. (Can graduate to a
JSON static file later if designers need to edit without a rebuild.)

```
enum Region              { Kanto, … }                                   // a content-grouping axis (= the multi-gen axis)
record BiomeDefinition   ( Id, Name, Region, Types[1..3], Neighbours[], MapX, MapY ) // Neighbours TRAVERSED in Phase 3; MapX/MapY are now vestigial — the Town Map (GENERATION_PROFILE.md §7.4, shipped 2026-08-18) replaced them with a per-run PROCEDURALLY GENERATED grid layout (IslandLayoutGenerator), not authored route cell-paths as originally planned; RegionMapRevealed no longer reads MapX/MapY at all
   .Contains(species)    => Type1 ∈ Types || Type2 ∈ Types              // either-type match
   .HasAnyIn(pool)       => any on-theme species in pool
static Biomes            // the registry — region ⇒ biome list
   .For(region)          -> BiomeDefinition[]                           // "Kanto OWNS these 18"
   .Playable(biomes,pool)-> BiomeDefinition[]                           // the given roster minus empty biomes
```

*(`Playable` originally took a `Region` and resolved the roster itself; Generation Profile Stage 3 (2026-07-31)
re-signatured it — and `HomedTypes`/`UnhomedTypes` — to take the biome roster directly, so playability is judged
over whatever roster the run's profile supplies. `Biomes.For` remains the one door to the authored registry; the
run path reads `profile.BiomeRoster`, which Gen 1 populates through it. See `GENERATION_PROFILE.md` §6.)*

`Region` is an **enum** (not a record with an embedded list); the "a region owns its biome list" ownership is
expressed by the `Biomes.For(region)` lookup. Biome *archetypes* (forest, cave, shore) recur across regions, but
every instance is **region- and generation-scoped** — Johto later declares its own biome list over the Gen 2
dex, reusing the archetype, not the loop code. This is the same axis as the multi-generation roadmap, so it is
free forward-compat. **Region naming is flavour only** — a biome need not map to a real in-game place. The
`Neighbours` graph is authored now and guarded for symmetry + full connectivity by `BiomeTests`, but only
*traversed* in Phase 3.

**Seeded per run.** *Which* biomes appear and *how the graph wires up* is randomised per run, riding the per-run
seed that is already done end-to-end (`GameController.Start` → `SeededRandomSource`, `GAME_LOOP.md §6.4`) — same
seed ⇒ same map. **Status ✅ (2026-06-28):** each run draws a seeded **connected subset** of the playable set
(`Biomes.RandomConnectedMap`, `RunBiomeMapSize` = 10 of 18) at setup, threaded into the `RunDirector` as today's
`playableBiomes` — so *which* biomes appear varies per run (same seed ⇒ same map) and the route through it is
seeded too (`BiomeChoiceEvent` option sampling). **A disconnected playable set** (possible only for a future
profile's roster; Kanto's 18 are fully connected) yields the connected component of the seeded start biome, so the
map can be smaller than the roster and which component appears depends on the seed. Chosen over "largest
component" (more code for a case no shipped profile hits) and "error at run setup" (user ruling 2026-10-13, §7.6
V11 F1). Per-run graph **re-wiring** + §8 intersection mechanics remain
deferred (only if the subset draw alone doesn't give enough variety).

### 2.2 Pool membership rules (settled — ✅ implemented)

1. **Either-type match.** A species is in a biome's pool if **`Type1` OR `Type2`** is in the biome's theme
   (`BiomeDefinition.Contains`). Inclusive — dual-types aren't orphaned and naturally appear in several biomes
   (a Bug/Flying belongs in a forest *and* on a windy route).
2. **Wild-available only.** The pool is restricted to species with `AvailabilityType == "Wild"` in
   `PokemonGameAvailability` (`EncounterFactory.CreateEnemyAsync`) — excludes legendaries, statics, gifts, and
   fossils (19 of 151 in Gen 1), the canonical lucky-spike hazard. *Resilience:* if no availability rows exist
   (a minimally-seeded DB) the filter falls back to the full dex so the selector never starves. (Version-specific
   Red/Blue/Yellow filtering stays deferred; no version selector is planned, and the 4d+ Title/StarterSelection surface in `TODO.md` §4.3 carries the idea.)
3. **Empty biomes never generate.** A biome whose Wild pool is empty for the active generation is **excluded at
   map-generation time** (`Biomes.Playable` returns only non-empty biomes) — it simply isn't placed. Within a
   *valid* biome, if the target-BST band finds no candidate, the band **widens in-theme** to the nearest-BST
   themed species (`PickByBst`'s `MinBy` fallback when a `biome` is passed). **The theme is never broken** — you
   never face an off-theme creature inside a biome.

These rules live on `EncounterSelector.PickByBst` (optional `biome` filter) + `Biomes.Playable`, applied by
`EncounterFactory.CreateEnemyAsync` — see §6.

### 2.3 Kanto roster (18 biomes, all 15 Gen 1 types homed)

> **This invariant is code-checked, not just eyeballed from the table below** — `Biomes.HomedTypes(biomes)` /
> `Biomes.UnhomedTypes(biomes, roster)` (`creaturegame/Creatures/Biome.cs`) take the generation's type roster as
> a **parameter**, not a hardcoded 15, so a later generation's region must re-derive "every type is homed" rather
> than inherit Gen 1's answer. The roster itself lives on `GenerationProfile.TypeRoster`
> (see `GENERATION_PROFILE.md` §5(a), shipped as Stage 2a). **Since Stage 3** (`GENERATION_PROFILE.md` §6), both
> methods take the profile's `BiomeRoster` (a biome list) rather than a `Region` — the signature shown here is the
> as-built one, not the Stage-2a-era `(Region, roster)` shape.
>
> **Open question, deliberately not settled (raised by `requirements-review` 2026-07-30):** full type coverage is
> Kanto's *stated design intent*, and under today's acquisition channels an unhomed type would be unreachable
> entirely — but **"every generation's region must home every type" has not been ruled** as a permanent
> cross-generation commitment. It isn't self-evident either: this very section's pool is wild-availability-gated,
> which already withholds 19 Gen 1 species, so a future generation making a whole type gift/static/boss-exclusive
> is not obviously forbidden. Decide it when a second region is actually authored; until then the check applies to
> regions that intend full coverage, which is every region that exists.

Wild-pool sizes verified against `pokemon.db` (distinct Wild species per either-match theme):

| # | Biome | Types | Pool | # | Biome | Types | Pool |
|--:|:--|:--|--:|--:|:--|:--|--:|
| 1 | Meadow Trail | Normal, Flying | 27 | 10 | Magma Ridge | Fire, Rock | 17 |
| 2 | Whispering Woods | Bug, Grass | 24 | 11 | Cinder Hollow | Fire, Ghost | 14 |
| 3 | Bramble Thicket | Grass, Poison | 38 | 12 | Haunted Spire | Ghost, Psychic | 13 |
| 4 | Mire Swamp | Poison, Ground | 45 | 13 | Phantom Marsh | Ghost, Poison | 33 |
| 5 | Crystal Cavern | Rock, Ground | 14 | 14 | Tranquil Lake | Water, Psychic | 34 |
| 6 | Sunbaked Canyon | Ground, Fighting | 20 | 15 | Frostbound Shore | Water, Ice | 27 |
| 7 | Granite Cliffs | Rock, Flying, Fighting | 27 | 16 | Glacier Hollow | Ice, Dragon | 5 |
| 8 | Storm Plateau | Electric, Flying | 23 | 17 | Abyssal Reef | Water, Dragon | 30 |
| 9 | Sparkwire Ruins | Electric, Psychic | 18 | 18 | Verdant Glade | Grass, Normal, Bug | 44 |

Every biome is non-empty; the thinnest (Glacier Hollow, 5) is a deliberate rare biome.

### 2.4 Spread — handling flooding *and* thinning

Wild-species counts per type (either-match): Poison 33, Water 27, Normal 20, Flying 15, Grass 14, Ground 14,
Bug 12, Fire 11, Psychic 10, Electric 8, Rock 6, Fighting 6, Dragon 3, Ghost 3, **Ice 2**. With flat
either-match, the only lever is *how many biomes each type appears in*. Every type lands in **2–3 biomes** —
none stuck in one, none in more than three:

| Type | Biomes | Type | Biomes | Type | Biomes |
|:--|--:|:--|--:|:--|--:|
| Poison | 3 | Ground | 3 | Fighting | 2 |
| Water | 3 | Rock | 3 | Fire | 2 |
| Flying | 3 | Psychic | 3 | Electric | 2 |
| Grass | 3 | Ghost | 3 | Ice | 2 |
| Normal | 2 | Bug | 2 | Dragon | 2 |

- **Flooding** — broad types (Poison 33, Water 27) sit in only 3 of 18 biomes, each paired with a narrower
  partner that gives the biome its character. A run threading ~5–6 biomes meets at most a couple of
  poison/water-heavy pools, not a soup throughout.
- **Thinning** — Electric now lives in **two** biomes (not one electric-only pool); Ice (2), Dragon (3), and
  Ghost (3) each get two homes, always paired with a carrier (Water/Psychic/Fire) so the biome is never
  razor-thin and never trips the "don't generate empty biomes" rule.
- **Known limit (not a Phase 1 blocker).** Pool *sizes* still vary (Mire Swamp 45 vs. Glacier Hollow 5) —
  inherent to flat either-match. The depth-scaled BST band + enemy tier (§3) narrow what actually spawns;
  per-type *weighting* (a mon whose primary type is on-theme spawns likelier than an incidental secondary match)
  is a deferred tuning lever if biomes still feel uneven.

---

## 3. Enemy generation — a strength-tier interface  *(Phase 2 spec)*

Enemy strength is a **strategy seam** — `IEnemyArchetype` — with implementations **Weak / Medium / Strong /
Boss**. Each tier is its own class that decides *which levers it pulls*; it does not hardcode a stat block.

### 3.1 Shape — archetype returns a spec, the factory builds  *(✅ implemented — `EnemyArchetype.cs`)*

The archetype is a **pure function** of the run context, returning a lever spec the factory consumes — so the
tiers are DB-free and unit-testable ("Boss at depth 5 → these levers", no database).

> **Difficulty easing (2026-07-12).** A plain `Normal` wild encounter no longer always maps to **Medium**: the
> web-layer `EnemyArchetypes.For(tier, rng)` rolls **Weak vs Medium ~50/50** on the run RNG, so wild fights vary
> in strength while presenting **identically** to the player (same `RunNodeKind.WildBattle` / `EncounterTier.Normal`
> / node banner / encounter-map reveal — only the built enemy's levers differ). Elite→Strong, Boss→Boss are
> unchanged. Run-layer tuning only.

```
record EnemyContext   ( int PlayerLevel, int PlayerBst, int Depth, IRandomSource Rng )
record EnemyTierSpec  ( int TargetBst, int Level, DvQuality Dvs, MoveSelectionStrategy Moves, int MoveCount )
interface IEnemyArchetype { EnemyTierSpec Build(EnemyContext ctx); }   // Weak/Medium/Strong/Boss
// EnemyArchetypes.{Weak,Medium,Strong,Boss} singletons; Default = Medium.
```

The archetype rolls the final `Level` (the depth-scaled band ± its tier offset) and computes the final
`TargetBst` (the depth baseline × its tier multiplier); the BST band *width* stays fixed inside `PickByBst`.
`EncounterFactory` turns the spec into a `Creature` (DB + construction stay in the factory). This composition
layer is **web/run-layer** — tier banding is roguelite tuning, not a Gen 1 mechanic, so it stays out of the
battle seams (as `ScaleWildLevel`'s own doc comment already argues); only the *DV* lever crosses into a seam
(§3.3), because DV ranges are gen-specific.

### 3.2 Depth × tier (orthogonal)

`depth` is threaded `RunDirector → enemySupplier → CreateEnemyAsync`. Biome **depth** sets the *baseline band* —
`targetBst = playerBst + depth × K` and a depth-lifted level band (this **restores the depth curve** `TODO.md`
described as `lead BST + depth × 10`). The **tier** then shifts that baseline up/down. So "Medium @ depth 5" is
genuinely tougher than "Medium @ depth 1." **Phase 3c-2 ✅** replaced the original `battlesWon` proxy with
**biome-position depth** (`RunState.RunDepth` = *nodes traversed* — battle wins + interaction visits), so a foe
scales by how deep into the run/biome it sits; the Boss apex (last node) scales hardest. In the legacy chain
(battles only) `RunDepth == battlesWon`, so that path is unchanged.

### 3.3 The level-band formula (exact) — and why it reads the *live* level, not the run's starting level

*(Added 2026-09-13, from a joint investigation of a live report — see `TODO_ARCHIVE.md` → *Wild encounter level
far below the player's* for the raw incident and the questions that prompted this writeup.)*

`EncounterFactory.ScaleWildLevel(playerLevel, depth, rng)` is the whole formula; each tier (§3.4) just shifts
its output by a flat offset afterward. Read literally:

```
lift = min(depth × 0.02, 0.40)                       // depth-lift, caps at +40 pts after 20 nodes
min  = floor(playerLevel × (0.5 + lift))             // floor of the roll window
max  = floor(playerLevel × (0.8 + lift))             // ceiling of the roll window (inclusive)
level = uniform_int(min, max)                        // the run's seeded RNG, reproducible per seed
level = max(2, level + tierOffset)                   // tier offset: Weak −3, Medium +0, Strong +3, Boss +6
level = min(100, level)                              // applied once, in BuildCreature
```

**The level 100 limit (Mo, 2027-01-01).** A deep run rolls past 100 once the lead is about level 80: at a level 100 lead
the top of the band is 120, and 126 for a Boss. Gen 1 has no such level, and a drafted or caught Pokémon keeps its level
when it joins. `EncounterFactory.BuildCreature` builds every foe, draft and joining copy, so the limit sits there. Very
deep runs get easier for such a lead, since foes stop at 100.

At `depth = 0` (the start of a biome, or the legacy endless chain's first fight) `lift = 0`, so the **raw band
before any tier offset is [50%, 80%] of the player's level** — foes a full step under the player is the
*designed* depth-0 baseline, not a bug (`ScaleWildLevel`'s own doc comment: "at depth 0 … the original
behaviour — foes a step under the player"). The **Weak** tier then subtracts 3 more.

**Worked example — the reported case.** A level-23 lead, shallow depth (`lift ≈ 0`):

| Step | Value |
|:--|:--|
| Raw band (before tier offset) | `[floor(23×0.5), floor(23×0.8)]` = **[11, 18]** |
| Weak tier (`-3`, floored at 2) | roll 14 → **11**; roll 18 → **15**; i.e. Weak's *effective* band is **[8, 15]** |
| Medium tier (`+0`) | **[11, 18]** unchanged |

A level-11 Weak-tier wild Fearow at a level-23 lead is exactly this formula landing at its own floor (roll = 14
of the raw [11,18] band, then −3). **Nothing here is a bug or a stale/mismatched depth read** — it is the
formula executing exactly as written, at the low end of a deliberately wide low-depth band.

**The important, previously-unverified fact: `playerLevel` is the lead's *live, current* level at the moment of
each new encounter — never a value frozen at run start.** `BattleRunEvent.RunAsync` reads `s.Player` (the
current lead, `RunState.Player`) fresh at the top of *every* battle node and passes its `.Level` straight into
the enemy supplier → `CreateEnemyAsync` → `ScaleWildLevel`. `Creature.Level` is a plain mutable property that
`LevelUp()` increments **on the same instance** the run has carried since it was created (or since the last
lead swap) — the lead object is never replaced or re-fetched from a snapshot. So as the lead gains levels from
battle XP, the *absolute* width of the depth-0 band grows with it: a level-10 lead's Weak floor is 5×0.5-3⇒2,
but a level-23 lead's Weak floor is 11. **This directly falsifies any earlier "wild level can't fall far below
the player's" call** — it can, and by design, the gap widens as the lead grows within a biome faster than
`depth`'s lift (+2%/node, capping at +40 pts) can close it. Whether a band this wide is the *desired* tuning —
as opposed to too aggressive now that leads reach level 23 well within a single biome — is a design-tuning
question, separate from this section's job of documenting the mechanism as it actually runs. **Accepted as-is by
the user (2026-09-20):** the `[50%, 80%]`-of-live-level band stays as tuned.

### 3.4 The four levers

| Lever | Lands on | Weak → Boss |
|:--|:--|:--|
| **BST** | `PickByBst`'s explicit `targetBst` | tier multiplies the depth-scaled target (band width fixed in `PickByBst`) |
| **Level** | `ScaleWildLevel(depth)` — formula in §3.3 | tier applies a flat level offset to the rolled band value |
| **DVs** | **`DvQuality{Poor,Average,High,Perfect}` on `IStatCalculator.RandomiseDvs`** | Poor 0–7 → Average 0–15 → High 8–15 → Perfect 15 |
| **Moveset** | `MoveSelectionStrategy` (see §3.5) + move count | Base → TmEnhanced → Optimal |

**DV lever — seam-clean.** `DvQuality` is *intent*; the Gen 1 mapping (Poor 0–7, Average 0–15, High 8–15,
Perfect 15, HP DV still derived from the four stat DVs' low bits) lives inside `Gen1StatCalculator`. Gen 3 (IVs 0–31) maps the
same intents differently. **Quality is always explicit** — the no-arg `RandomiseDvs()` is dropped; the player's
construction passes `Average` (still randomized within range, so same-tier creatures aren't clones; only Perfect
is deterministic).

### 3.5 Moveset levels (3-tier quality axis)  *(✅ implemented — `LearnsetMoveSelector`)*

Two new `MoveSelectionStrategy` values (`TmEnhanced`, `Optimal`) — deterministic top-N by a shared `MoveScore`
(power × STAB), drawn from the **species-legal *and level-legal*** pool (rule below). A boss-grade enemy still
punches above its level through stats and DVs, but never through a move it couldn't plausibly own yet.

| Level | Pool | Notes |
|:--|:--|:--|
| **Base** | species **level-up** learnset, `LearnLevel <= level` | `GenerationDefault` (player, joining Pokémon, Leaders: the generation's own fill, `GENERATION_PROFILE.md` §2.1) / `WeightedSmart` (enemy) |
| **TmEnhanced** | level-up **+ TM/HM-legal** same-type strong moves, level-gated | needs real TM/HM data (§3.6) |
| **Optimal** | the **same species- and level-legal pool as TmEnhanced** (level-up + TM/HM), scored the same way | the boss-grade tier — computes an identical moveset to TmEnhanced for a given species; Boss stays stronger via the DV/level/BST levers, not the moveset (fixed 2026-09-27, `TODO_ARCHIVE.md` → *Boss/Strong "Optimal" moveset could hand a species moves it could never legally learn*) |

**Level legality (2026-10-02).** These tiers used to ignore learn level entirely ("level only drives stats"), so
an L10 Elite Psyduck could open with Hydro Pump — a level-up row at 52 that the strong pool never checked. A move
is now legal for a creature at level L when:

1. the species learns it by **level-up** → `LearnLevel <= L` (the species' own row wins; no extra data), or
2. the species learns it **only by TM/HM** → `L >= Attack.MinLevel`, the move's curated floor.

Implemented in `LearnsetMoveSelector.IsLevelLegal`; the floor is passed in as `machineFloor` — a **required**
parameter on `SelectWithFallback` (pass `null` explicitly for "no floor", which leaves Machine rows ungated), so a
Strong/Boss caller can't forget it and silently lose the gate. `EncounterFactory.BuildCreature` supplies
`EncounterFactory.MachineFloorOrThrow`, which throws on a TM/HM move with no `MinLevel` (below).

- **Why `MinLevel` is a curated table, not "the lowest level the move appears at in a wild Pokémon".** That was
  the first idea and the data refutes it: Gyarados has Hydro Pump as a *level-1* row, so a global minimum is 1 and
  gates nothing; ~half the TM moves have no level-up row on any species; and where one exists it is a poor proxy
  for a TM (Body Slam → 25, Mega Punch → 20). A TM is a *progression* item, so its floor is when a player can first
  own it: the typical party level at its earliest Red/Blue source (Mt. Moon 12 … Viridian Gym 47). One table over
  all 55 TM/HM moves (`PokeApiConnector/PokeAPI/MoveMinLevels.cs`, data → `DATA_IMPORT.md` §4.1.1); null for every
  non-machine move, which `MinLevel` is never read for.
- **No "gate came up empty" fallback.** An empty gated pool would fall through to `SelectWithFallback`'s random
  moves, bypassing the gate — but it can't happen for a real species: every species has a level-1 level-up row,
  legal at any level (pinned by `StrongTierMoveLevelGateTests.EverySpecies_HasALevelOneLevelUpMove_…`). A level-up
  fallback would be dead code, since any level-up row legal at L already passes the gate.
- **A missing floor fails loudly.** `EncounterFactory.MachineFloorOrThrow` is `m.MinLevel ?? throw`, evaluated only
  for TM/HM-learned moves, so a stale `moves.db` (never run through `-- move-levels`) throws instead of silently
  leaving the move ungated. Covered by `EncounterFactoryMachineFloorTests`, including through the real selector.
- **Level-1 power moves are not a data bug.** A few species carry high-power level-1 level-up rows — Gyarados'
  Hydro Pump is genuine Gen 1 (Bite/Dragon Rage/Hydro Pump/Leer at level 1), as are the legendary and evolved-form
  starting kits (Nidoking Thrash, Arcanine Take Down, Dugtrio Earthquake…). They are legal at any level *for that
  species*, which is why the evolution floor (§3.8) and the keeping of legendaries out of the wild pool matter:
  they are what keep those species from appearing at level 5.
- **Floors are verified, with one reviewer concern rejected.** Body Slam (S.S. Anne) and Dream Eater (Viridian
  City, after Giovanni) were checked against several sources; Psychic/Mimic stay at 40 — Mr. Psychic's and
  Copycat's houses in Saffron don't require clearing Silph Co. The values are pinned by
  `MoveMappingTests.CuratedFloors_PinKnownRedBlueSources`.
- ⚠️ **Two places change together:** a test that independently recomputes a strong tier's expected moveset
  (`Boss_MovesetMatchesTmEnhanced…`) must pass the same `machineFloor` as the factory, or its oracle drifts — which
  is why the policy is a named method (`EncounterFactory.MachineFloorOrThrow`) that both use, not a lambda each.
  End-to-end pin: `StrongTierMoveLevelGateTests` (no Strong/Boss enemy holds a move before its legality level).
- **Fidelity caveat.** The floors approximate party level at each TM's earliest source, not a Gen 1 rule — a
  tuning table, to be adjusted by play, not a canon claim.

### 3.6 Sub-task: import real TM/HM learnability *(gates TmEnhanced)*  *(✅ done — incl. re-import)*

`LearnsetMapper` originally kept **only** `move_learn_method == "level-up"`. Now it also keeps **machine**
(TM/HM) rows, tagged by a new `LearnMethod` field on `PokemonLearnset` (EF migration `AddLearnsetMethod`,
existing rows default `LevelUp`). A full `PokeApiConnector` re-import has been run — `pokemon.db` carries
**2,860 Machine rows across 145 species** (the 6 no-TM-learners like Caterpie/Magikarp have none) alongside the
1,090 level-up rows. Pinned by `LearnsetImportTests` (mapper) + `MigrationTests` (column + round-trip).
- ⚠️ **Integration hazard (two places change together):** every *level-up* path — base moveset selection,
  player setup, evolution, and `MoveLearning` on level-up — filters `LearnMethod == LevelUp` so TM rows can't
  leak into level-up learning. `CreateEnemyAsync` includes Machine rows for both the `TmEnhanced` **and**
  `Optimal` tiers (not `Base`) — see §3.5's table note on why `Optimal` also needs them now.

### 3.7 Deferred (flagged)

- **Stat-Exp lever** — enemies use natural-gain-only for now; pre-seeding trained Stat-Exp is a later tuning lever.
- **Boss ceiling** — Boss's distinctive design (out-classing the player: can exceed player level, perfect DVs,
  BST above band) is **revisited in a later phase**; Phase 2 ships Boss as a modest bump over Strong. **Not
  included:** a distinctive *moveset* edge — §3.5's legality fix (2026-09-27) settled that `Optimal` and
  `TmEnhanced` share one legal pool and must compute the identical moveset for a species, so Boss's ceiling
  lives entirely in the other three levers. A coverage-aware `Optimal` algorithm was considered and declined
  as part of that fix (`TODO_ARCHIVE.md`); reopening it would be a new design call, not a continuation of this
  deferred item.
- **Tier *selection*** — which tier per encounter is **Phase 3** (node types pick it). `CreateEnemyAsync` gains
  an optional `IEnemyArchetype` (default Medium ≈ today at depth 0), the same seam pattern as the biome param.

### 3.8 Species selection respects each species' evolution-chain floor  *(✅ implemented, 2026-09-18)*

*(Raised by a live question: "should evolved Pokémon only ever be encountered at the level they could
actually reach that form?" — §3.4's BST lever and §3.3's level formula are resolved from completely
independent inputs (BST band vs. player level/depth), so nothing previously stopped them from disagreeing —
e.g. a depth-scaled BST target landing on Charizard while the level formula, off the *player's* level, hands
back something below 36 (the level Charmeleon actually becomes Charizard).*

**Fix: filter the species pool by a per-species minimum level before `PickByBst` runs**, rather than bumping
a picked species' level up afterward — that would let one unlucky species pick spike an encounter's level
well past the depth curve. `EvolutionMinLevel.Compute(speciesId, edges, rules)` walks `PokemonEvolution` back
to each species' root, taking the highest floor any edge along the chain imposes (each edge's floor already
implies its predecessor's, so it's a max, never a sum) — iteratively, with a visited-set guard so a self-edge
or cycle in imported data ends the walk instead of overflowing the stack. A species with no incoming edge (a
base form) floors at `0`.

**The per-trigger interpretation is a seam, not a hardcoded rule.** `EvolutionMinLevel` only walks whatever
edges it's given and asks the injected `IEvolutionRules.MinLevelFor(edge)` what floor *that one edge* imposes
— it never references `Gen1EvolutionRules` directly, matching the discipline `IEvolutionRules.CheckEvolution`
already documents ("the *interpretation* … lives here"). `Gen1EvolutionRules.MinLevelFor` returns: a **`Level`**
edge's own `LevelThreshold`; a **`Trade`** edge's floor at `TradeEvolutionLevel` (37) — this roguelite's
no-trading stand-in already treats trade evolutions as a level-37 floor, so encounters honor the same rule; a
**`Stone`** edge's floor at the level its stone is first obtainable in Red/Blue: **Moon Stone 12**
(`MoonStoneEncounterLevel`; found in Mt. Moon, sold nowhere), **Fire/Water/Thunder/Leaf Stone 30**
(`CeladonStoneEncounterLevel`; sold only in the Celadon Dept. Store). A stone can be used at any level in real Gen 1,
but this roguelite's rule is that **a player never fights an evolved form before it could plausibly exist**. The two
levels are the TM table's own anchors for those places (`DATA_IMPORT.md` §4.1.1): **change them together**, because the
importer's table and `Gen1EvolutionRules` hold separate copies. They are tuning, not canonical values, and shape
encounters only, never when an evolution fires: a stone reward (§5.1) evolves a member at any level. *(History: `0`
until 2026-10-02, which let a level-5 foe hold a level-1 power move such as Thrash; then a flat 30 until 2026-12-25.)*
Two rulings by Mo (2026-12-25) on the level-1 moves of the Moon Stone forms:
- **Nidoking and Nidoqueen floor at 23** (`NidoEncounterLevel`), the level they learn Thrash and Body Slam in Red/Blue
  (pokered `evos_moves.asm`). Both moves are also in their level-1 sets, so a lower floor would give a foe the move
  before that level. Our import keeps only the level-1 row (`DATA_IMPORT.md` §4.6). *Rejected:* 16, their
  pre-evolution's level.
- **Clefable keeps 12 and may hold Metronome there**, although a player's Clefairy learns it at 31: its only level-up
  moves are its four level-1 moves, and Metronome's result is random.

A future generation with different trigger semantics
(or new triggers — happiness, time-of-day, held-item) supplies its own `IEvolutionRules` implementation; this
walk needs no edit (originally shipped hardcoding `Gen1EvolutionRules.TradeEvolutionLevel` directly, caught and
fixed the same day by `pr-review` — the exact leak shape `TestAltProfile` exists to catch).

Applied in `EncounterFactory.FilterByMinLevelAsync`, called from both `CreateEnemyAsync` (wild/Elite/Boss)
and `TryBuildDraftAsync` (the draft reorders to resolve `level` before the species pick, so it can gate the
pool), both passing `profile.EvolutionRules`. Boss-catch needs no change — it copies the defeated boss's own
species *and* level, so a mismatch is structurally impossible.

**Two fallback nuances, added after a `requirements-review` pass (2026-09-18) found the naive fallback could
quietly reintroduce the bug it fixes:**

- **Wild/Elite/Boss (`fallback: true`, the default): filter by biome *before* the level floor, not after.**
  `PickByBst`'s own "never break theme" fallback (§2.2 rule 3) only ever sees an already-themed pool, so if
  the level filter's own emptiness check ran over the *whole* dex (pre-biome), a themed-and-eligible slice
  could be empty — collapsing to *zero* candidates — while the filter itself still thought it had plenty of
  (off-theme) fallback material, and `PickByBst` would return `null` and `CreateEnemyAsync` would throw. Every
  Kanto biome today happens to keep a floor-0 species in its themed pool, so this couldn't yet fire in
  practice, but it wasn't guaranteed by anything — a future biome/roster edit could crash a live encounter.
  Fixed by filtering `pool` to the biome's theme first, so the level filter's fallback (reverting to the
  unfiltered pool when nothing survives) can only ever fall back *within* that theme, matching `PickByBst`'s
  own invariant instead of racing past it.
  **Doubly-degenerate case: theme still wins over the floor, but only by the minimum.** If a biome's themed
  pool has *zero* species clearing the level floor, `FilterByMinLevel`'s `fallback: true` path returns the themed
  species with the **lowest** floor (every tie) — the least premature form — rather than the whole themed pool.
  *(Changed 2026-10-02: it used to return the whole themed pool, so one under-leveled evolved form could be
  picked at random from it, against the "never fight an evolved form before it can evolve" rule.)* The floor can
  still lose to theme continuity in that one case, and it cannot currently fire (verified against all 18 Kanto
  biomes' rosters at today's level curve), so widening the search off-theme remains declined; if a future
  biome/roster change makes it reachable, revisit the precedence call then.
- **Legendaries/statics are not in scope here, deliberately:** `Static`/`Gift`/`Trade`/`Event`/`GameCorner`
  species are excluded from the wild pool (§2), so no encounter can currently produce one. If a legendary
  encounter is ever added it needs its own floor — the evolution-chain floor above gives a base-form legendary 0.
- **Draft (`fallback: false`): decline the offer instead of falling back.** The draft's fought-only pool
  (§4) resets near-empty at every biome entry, and an Elite-tier catch early in a fresh biome is ordinary — so
  it's a routine occurrence, not a rare edge case, for the next draft roll's level to land below every fought
  species' floor. Unlike a one-off wild battle, a drafted pick becomes a **permanent party member**, so
  reverting to the unfiltered pool there would silently hand back the exact under-leveled evolved species this
  feature exists to prevent. `TryBuildDraftAsync` passes `fallback: false` and returns `null` (no offer this
  round) when nothing survives, the same shape as every other gate miss in this section.

---

## 4. Acquisition — four gated channels, fought-only

Acquisition is **not** a free in-battle catch. Four channels, each gated on a condition, all bounded by the
**offer-from-fought-only** guardrail (you can only acquire from species you actually faced in the current
biome — already on-theme, and impossible to roll something far outside the band you fought):

| Channel | Gate | What it offers |
|:--|:--|:--|
| **Boss catch** | after a biome **boss** battle (post-win) | *n%* chance to add **that boss** to the party — a post-win pick-one offer (the boss you just beat), **not** an in-battle ball throw |
| **Themed draft** | every **3rd** encounter | *n%* chance to pick a creature themed to the current biome, bounded by its fought pool |
| **Master Ball** | throwing one, a rare Boss drop (§5.1), in a plain wild fight | **that foe**, always: the fight ends at once |
| **Gym reward** | beating a Story gym that isn't the run's last | *n%* chance that one of the three reward cards (§5.1) is **the Leader's Pokémon** |

- ***n%* values are tunable placeholders.** Concrete rates are an implementation/tuning concern, not this
  design pass — they get set against the real curve. (Shipped values: boss catch 20%, themed draft cadence-3 × 55%, gym reward 50%.)
  A Dev-Mode-only `forceDraft` start flag skips the draft's cadence + roll for E2E (fought-pool guardrail kept) —
  see `ARCHITECTURE.md` §2.7.
- **Boss catch and themed draft are post-battle offers**, not in-battle catches — they reuse the reward-modal wire end-to-end
  (the `AcquisitionOffered` event with `source` `"BossCatch"` / `"ThemedDraft"`, resolved by
  `AcquisitionResolution`). Boss catch is the biome-apex pickup; the themed draft is the recurring biome-themed
  pick. **At most one acquisition offer per win, routed by tier** — a Boss win boss-catches, every other win
  themed-drafts (never both); a gym does neither, as its reward card stands in. The win's XP/reward is already applied first, so the catch is pure upside.
- **Caught-boss strength** — a caught boss is a fresh party-ready copy of that species at the boss's own level,
  built at **`DvQuality.Superb`** (each DV a 50% chance at the 80–100% band, else an ordinary roll) with a legal
  canonical moveset. It's a strong, earned pickup — notably above an ordinary catch — but deliberately **not** the
  boss's own `Perfect`-DV / `Optimal`-moveset build, so the player doesn't get a min-maxed clone of the
  encounter they beat.
- **The Master Ball is the only ball in the game** (user rulings 2026-12-20). It trades the fight's loot for the foe:
  - The ball is spent, the foe doesn't act, and the add / replace / decline offer opens (`source` `"MasterBall"`).
    Declining keeps the fight ended and the ball spent.
  - The catch pays XP exactly as a defeat does (`RunRules.CatchPaysXp`, on in all three difficulty presets, off in the
    Gen 1 default), evolutions included. It pays no gold, item reward or themed draft and doesn't count as a win; the
    run advances one node, as after a flee.
  - The offered creature is built like the caught boss above: a fresh full-HP copy at the foe's level.
  - Against an Elite or Boss the throw is refused and costs neither the ball nor the turn
    (`IBattleRules.BallRefusalVsTrainer`, `GENERATION_SEAMS.md` §2).
- **The PC** (rulings 2026-12-30). With a party of six, every channel's offer has three answers: release a benched member,
  send the newcomer to the PC (`AcquisitionDecision.SendToPc`, nickname step included), or decline. As in Gen 1, only the
  newcomer can go there from an offer, never a member in its place.
  - `RunState.Storage` (`PokemonStorage`) holds the stored Pokémon in one list without boxes, up to
    `PcRules.Capacity`. It belongs to the run. A stored Pokémon keeps its HP, status and PP, as in Gen 1, and earns no EXP.
    A full PC takes no newcomer but still swaps.
  - *When it opens:* `StorageRunEvent` runs at a Poké Center before the heal question, only when someone is stored, and
    never after the run's last gym. The heal comes last (Mo, 2026-12-30), so it covers whoever was just taken out and the PC
    itself needs no healing rule. It asks again after each store, take-out or swap until DONE, like the shop.
  - *The lead choice follows the heal,* so it reads the party the PC left: a lone Pokémon that takes a second one out gets a
    lead choice, and a party that stores all but one gets none.
  - *Taking out recalculates the stats* (`PcRules.TakingOutRecalculatesStats`), Gen 1's "box trick": Stat Exp counts at once
    instead of at the next level-up. Current HP stays, so a fainted Pokémon isn't revived.
  - *One Pokémon that can fight always stays* (`Party.Remove`), since a run with no living lead is over and the heal can be
    skipped. For the same reason the last one standing swaps only for one that stands. If the lead goes in, the first standing member leads.
  - *Commands name Pokémon by id, not slot:* each move shifts the slots, so a quick second click on a slot could move the
    wrong one. A stale or invalid id changes nothing.
  - *Rejected:* releasing from the PC, and opening it anywhere but a Poké Center.
- **Rejected: the Gen 1 catch formula** (catch rate against HP and status) and the four balls that use it. They stay
  imported and unobtainable. Authentic Gen 1 forbids catching a **Trainer's** Pokémon at all, and Boss/Elite are
  modelled as trainer-analog tiers (they carry the trainer XP bonus) — so the post-win boss-catch offer is an
  **intentional roguelite liberty**, not the Gen 1 catch rule.

> **Status:** all four channels are **shipped** — themed draft (Phase 4 Stage 1c), boss catch (Phase 4 Stage 2),
> the Master Ball (2026-12-20) and the gym reward (2026-12-29). Full per-stage record in `TODO_ARCHIVE.md` → *Encounter Logic — Phase 4 — Acquisition &
> the Roster*.

---

## 5. Node types — bones for every kind, now

Scaffold every node kind up front (data + event stub), flesh out behaviour later. **All scaffolded ✅ (Phase 3c);
the interaction kinds are reachable bones awaiting behaviour:**

| Node | Kind (`GAME_LOOP.md` taxonomy) | State |
|:--|:--|:--|
| Wild battle | loop-event | ✅ `BattleRunEvent` (Normal tier); **always the biome's opening node** (`plan[0]` is fixed — never an Elite/interaction on entry) |
| Elite / Boss | loop-event | ✅ `BattleRunEvent` on `EncounterTier` Elite/Boss (3c-1); **Boss caps each biome**; Elite never opens a biome |
| Rest / Poké Center | interaction-event | ✅ `RecoveryRunEvent` |
| Shop | interaction-event | ✅ **Run Economy → Shop** — `ShopRunEvent`: rolls run-scaled stock (`ShopCalculator`), then a spend-gold buy loop (`ShopOffered` → `ChooseShopActionAsync`, buy/leave) against the `Wallet`/`Bag`. **Affordability-gated:** a biome only keeps a Shop node if the wallet clears the cheapest heal a visit could charge (`ShopCalculator.AffordabilityFloor`: the cheapest sellable Healing item at depth 0 and the lowest jitter, else the cheapest sellable item; Potion ≈ 9 ₽ on Gen 1 prices) when the route is fixed at biome entry — so a broke player can always afford the cheapest heal a shop could stock (a rolled shelf may still carry none) (the opening 0₽ node is never a shop). Purchases respect the Gen 1 **99-per-slot** bag ceiling (`Bag.MaxPerSlot`) — a buy that would overfill is refused before charging |
| Mystery / Event | interaction-event | ✅ **Run Economy → Reward Choice** — `RewardRunEvent`: rolls a wildcard reward (sometimes nothing), else offers a **pick-one-of-N** (`RewardChoiceOffered` → `ChooseRewardAsync`) — one item or the gold bag |
| Treasure / Reward | interaction-event | ✅ **Run Economy → Reward Choice** — `RewardRunEvent`: always rewards; offers a **pick-one-of-N** (two rarity-rolled items or a larger gold bag) — the player takes one, never both |

Each node is an **`IRunEvent` returning a typed `Outcome`** (the target abstraction in `GAME_LOOP.md §3`). The
**biome's seeded node plan is walked by `chooseNextEvent` / `EventForNode`** — the *single* owner of sequence —
so nodes drop in without the loop body changing. `BattleRunner` has graduated into the **`RunDirector`** that
`GAME_LOOP.md §6 Q1` anticipated.

> **Making the plan visible (Encounter Map, 2026-07-10).** This seeded node plan is now *revealed* to the client
> so it can draw the biome as a Slay-the-Spire-style ladder — `BiomeNodePlanRevealed` carries the ordered
> `RunNodeKind`s on biome entry, `RegionMapRevealed` carries the whole playable biome graph (at run start and for each later Story leg), and
> `RunNodeEntered` fires per node (incl. `WildBattle`) as the position pin. Presentation only — no change to the
> plan or its sequencing. Note the **Poké Center cap** after the Boss is a director branch, *not* a `RunNodeKind`
> in the plan, so it isn't in `BiomeNodePlanRevealed` (the ladder synthesizes it client-side). Design +
> phasing: `docs/TODO_ARCHIVE.md` → *Encounter Map* (feature complete, all 4 phases shipped); event/loop detail:
> `GAME_LOOP.md §5`.

### 5.1 Reward roll mechanics — rarity, gold, category bias, Quick Heal  *(web-layer, `RewardCalculator.cs`)*

The reward policy behind every roll above (win drop, Boss, Treasure, Mystery) is one class, run-layer tuning
like `ScaleWildLevel` — pure and unit-tested on **shape**, never exact numbers (every constant here is a
provisional playtest knob):

- **Gate per source.** Wild/Elite win: 85% chance of anything (`BattleDropChance`), else nothing. Boss: always
  rewards, no gate. Treasure: always rewards (no foe to scale off — run depth stands in for level,
  `5 + depth × 2`). Mystery: 70% chance of anything (`MysteryRewardChance`), else nothing — the wildcard's
  built-in downside.
- **Item value is a two-step roll.** First a `RewardRarity` (Common/Uncommon/Rare/Epic) off a per-tier weight
  table lifted by run depth (Epic grows fastest, capped so a late Wild node still isn't all-Epic — `P(Rare or
  Epic)` never decreases with depth); Boss's table skews hardest toward Rare/Epic. Then an item is drawn from
  that rarity's **cost band**, falling back to the whole usable pool if the rolled band is empty. `RarityOf`
  bands the Gen 1 shop price (`Item.Cost`, `DATA_IMPORT.md` §4.5): ≤400 Common, ≤1200 Uncommon, ≤2500 Rare,
  else Epic. That puts cheap sustain like Potion at Common, Hyper Potion and Revive at Rare, and Full Restore and
  Max Revive at Epic. Two floors sit on top (user ruling 2026-10-25):
  - **Unsold items** (Gen 1 price 0) are **loot only**, never shop stock, and take a fixed rarity: Rare for a
    partial one-move PP restore (Ether), Epic otherwise (Max Ether, Elixir, Max Elixir, Master Ball). Price decides
    whether an item is sold, item type its rarity (user ruling 2026-12-20).
  - **Every `BattleStatBoost` is at least Uncommon**, which lifts X Speed and X Special (¥350) off Common.

  Two consequences, both playtest knobs:
  - **PP comes only from loot.** No shop sells a PP item, so a run's PP sustain rests on reward rolls and Quick
    Heal.
  - **Revive and Max Revive are buyable but Boss-only as loot.** A shop can stock them at ≈ 43 ₽ (Rare) and
    ≈ 114 ₽ (Epic), while reward rolls offer them only on Boss nodes. No Gen 1 mart sells Max Revive
    (pokered `data/items/marts.asm`; it is only found), but it has a price, and the shop stocks by price.
- **Shop prices derive from the Gen 1 price** (`ShopCalculator.PriceFor`): `Cost ÷ 35` (`RunMoney`, shared with prize
  money, §5.2), lifted by depth (+4% per depth, capped at +80%) and ±10% jitter, at least 1 ₽. The divisor maps Gen 1's
  100s–1000s onto the run's tens-of-₽ wallet: Antidote ≈ 3, Potion ≈ 9, Super Potion 20, Hyper Potion/Revive ≈ 43, Full Restore ≈ 86,
  Max Revive ≈ 114 at depth 0. Price follows the Gen 1 order, not the rarity; the offer still carries the rarity for the
  client's colour. Stock draws the rarity first and the item second, like a reward, but from sellable items only.
- **The starting bag** is the cheapest item per category (`EncounterFactory.BuildStartingBag`; Healing ×4, two
  StatusCures ×1, one PpRestore ×1), ties broken by id. On Gen 1 prices that is Potion, Antidote + Awakening,
  and Ether.
- **Category bias (Boss only).** Within the drawn band, a Boss up-weights replenishment — Healing ×4, PpRestore
  ×2, BattleStatBoost ×0.5, Revive ×1 (deliberately *not* up-weighted: Revive is pool-eligible only on Boss
  nodes at all, so being Boss-only already makes it rare without a second multiplier) — so a Boss reward leans
  max-heals/strong potions. Every other tier picks uniformly within the band.
- **The gold bag** scales with the *better* of the two offered item rarities (passing up a strong item pays
  more): `base(tier) × level × skew / 10 × 2 × rarityFactor` — i.e. `base × level × skew × 0.2 × rarityFactor`
  — where `skew = 0.5 + min(u₁,u₂) × 2.5` (two uniforms, low-biased — "a low amount almost always, a high
  amount rare") and `rarityFactor` runs 1.0 (Common) → 1.75 (Epic). Tier bases: Wild 4, Elite 8, Boss 16,
  Treasure 30, Mystery 15. The shape borrows from Gen 1's
  prize money, `base × level`; the prize itself is paid separately (§5.2).
- **The Master Ball has a roll of its own, on a Boss only** (`MasterBallChance`). A weight inside the Epic band couldn't
  double, because the band caps it. Base 7%, × (1 + the depth lift of the rarity table), × 2 for each beaten boss that
  didn't offer to join, with no cap below 100%. With no boss joining and five nodes a biome that is about 8, 18, 40,
  88, then 100%.
  - **The catch-up counts from the next boss**, because the reward rolls before the join offer. It resets when a boss
    offers to join, or a Master Ball or a gym's Pokémon card is offered, whether or not it is taken (`RunState.BossesWithoutJoinOffer`).
  - **A hit takes the second item slot**, ahead of move-teach, so the first slot, the one that can carry Revive, keeps
    its odds. It counts as Epic for the gold bag.
  - It never enters the ordinary loot pool, and its price of 0 keeps it out of shops.
  - The roll is drawn first on every Boss reward, so a seed from before the ball plays out differently from its first
    Boss reward on.
- **Quick Heal** can replace the second item slot: gated on the creature having *some* need (missing HP,
  status, or a move under 50% PP — never offered as a dead option), its chance is a base 10% floor lifted by up
  to 70% as HP approaches empty, +35% if statused, +15% if any move is low on PP (capped at 90% — never a
  certainty). When it fires it restores a random 50–100% slice of the missing HP plus every applicable
  component, so the amount varies but always helps. **Never offered on Boss nodes** — their item reward is
  already elevated, and the biome's free full-heal Poké Center caps it right after, so a heal there is
  redundant.
- **Move-teach can substitute an item slot** — the sibling substitution to Quick Heal above, added by
  **TM/HM — Move-Teach Rewards** (`TODO_ARCHIVE.md`): gated first on the party (fainted members included — Gen 1
  allows teaching a TM to a fainted Pokémon) holding at least one legal (real, TM-only Machine-learnset — HMs are
  excluded per `GenerationProfile.HmMoveIds`), not-already-known move, then a per-tier chance (Wild/Elite 5%,
  Treasure/Mystery 20%, Boss 35%) rolls whether it replaces an item roll this time; no eligible candidate
  anywhere in the party always falls back to the ordinary item roll. **Which slot it takes depends on the tier:**
  off-Boss it substitutes the *first* item slot, same as before; **on Boss it substitutes the *second* slot
  instead**, so the first slot's own item roll — the one that can carry the Boss-only Revive — is never at risk
  regardless of whether move-teach fires. A move-teach pick also counts as `RewardRarity.Rare` for the
  accompanying gold bag's rarity scaling (`RewardCalculator.ResolveBestRarity`) — it has no `Item`/`Cost` to
  classify by the normal rarity bands, and flooring it to Common would silently tax the gold bag purely as an
  accounting side effect of which reward kind won the roll. The offered move is picked across the whole party
  (not per-member), weighted by `LearnsetMoveSelector.MoveScore`'s best-fit learner, then resolved to *who*
  actually learns it via a separate ABLE/NOT-ABLE party-target picker once the card is chosen — no bag, no
  `Item` row, unlike every other reward kind on this list. **Roll-time, not pick-time:** the ABLE/NOT-ABLE
  verdict per party member is decided when the card is rolled (`MoveTeachRewardOption.AbleBySlot`), not when the
  player picks it — safe only because nothing else can change the party between a reward being offered and
  chosen (the run is blocked on the pick either way, and the reward roll always precedes any evolution/draft
  offer within the same win — see `BattleRunEvent.GrantBattleRewardAsync`). A future reorder of that sequence
  would need to re-examine this assumption.
- **An evolution stone substitutes the same slot as a move-teach** (first off-Boss, second on Boss), and yields to it
  when both roll; a Master Ball beats both. It counts as `RewardRarity.Rare` for the gold bag.
  - **Only a stone the party can use is offered** (ruling by Mo 2026-12-24). `RewardCalculator.OfferableStones` asks
    `IEvolutionRules.CheckEvolution` for every member and every stone, fainted members included, and the roll picks from
    the stones with an able member. With none, no stone is rolled and no random number is drawn.
  - **Chance** (provisional): Wild/Elite 3%, Treasure/Mystery 12%, Boss 15%.
  - **Use is immediate:** pick the card, pick an ABLE member, and it evolves on the spot. Declining forfeits the stone.
    *Rejected:* a stone in the bag, because Gen 1 refuses stones in battle and the bag only opens there; stones in shops,
    because a shop would sell one nobody can use.
  - **One evolve step** (`EvolutionResolution`) serves level-ups and stones. `IEvolutionRules.CanBeCancelled` decides
    between the Allow/Cancel offer (`EvolutionOffered`) and going straight ahead (`EvolutionStarted`).
  - The able flags are fixed at roll time, on the same assumption as move-teach above. A stone therefore evolves its
    member before the win's level-up evolutions run; in Gen 1 those come first, because a stone is used from the bag.
  - Dev Mode's `forceStone` start flag puts a stone card on every reward while a member is able, except behind a Master
    Ball.
- **The obtainable item subset** is simply the run's item catalog filtered to five eligible categories
  (Healing, StatusCure, PpRestore, BattleStatBoost, Revive), plus the Master Ball and the stones through their own rolls above.
  No generation hold-out on top of that filter: which content belongs to the generation is `IContentScope`'s
  question, answered at the catalog and not re-filtered here (`DATA_IMPORT.md` §4.5).
- **A gym pays its own pick-one-of-three** (Mo, 2026-12-29; `RewardCalculator.RollGymChoice`), at every gym but the last of the run, which pays nothing:
  1. *The Leader's TM,* from the generation's data (`StoryLeader.MachineMoveId`; Gen 1: pokered `scripts/*Gym.asm`). If no member can learn it, a TM of
     the gym's types that one can, else any TM that one can, else a Rare or Epic item. It is taught at once, like any move-teach.
  2. *The Leader's Pokémon,* half the time: a joining copy like a boss catch (§4), at the Leader's level and without the Leader's signature move
     (Brock's Onix joins without Bide, which is the TM card). The card opens the usual join offer, so a full party releases a member or uses the PC, and declining
     forfeits the whole reward, as with a stone. Otherwise a Rare or Epic item, or the Master Ball on its usual boss roll.
  3. *Gold,* twice a boss's bag; a Pokémon or a TM counts as Rare for it.
  - The 20% boss offer and the themed draft don't run at a gym, since the second card stands in for them. A Pokémon card resets the Master Ball's
    catch-up, taken or not, as does a Master Ball card; a gym with neither counts as a boss without an offer.
  - The Rare or Epic item is drawn from both bands together, without a boss's rarity roll, so it is Epic about half the time against a boss's 35%.
    Mo kept it: a gym may be generous.
  - The 50% and the factor of two are provisional. *Rejected:* a flat TM-or-Pokémon coin, which leaves nothing to choose, and the 20% join chance on top,
    which could offer the same Pokémon twice.

### 5.2 Prize money — a trainer pays by class and level

Beating an Elite, a boss or a Leader pays gold on top of the reward choice, in both modes (rulings by Mo, 2027-01-01).

- **Gen 1's rule:** the class's base money × the level of the trainer's last Pokémon (pokered `data/trainers/pic_pointers_money.asm`,
  `engine/battle/read_trainer_party.asm` `.LastLoop`). Classes, bases and the sum are `GenerationProfile.Trainers` (Gen 1: `Gen1Trainers`).
- **Our scale:** ÷ 35, rounded, at least 1 ₽ (`RunMoney.ToGold`, web layer). It is the shop's divisor, so a prize buys about what it did in Gen 1:
  a level 10 HIKER pays 10 ₽, Brock 40 ₽, a level 50 BURGLAR 129 ₽. It doesn't rise with depth, though prices do.
- **Order:** the wallet is paid once a party member is known to stand, then comes the badge, then the reward choice (`BattleRunEvent`).
  A win by mutual KO with a live bench pays, before the next lead is chosen, as in Gen 1 (pokered `engine/battle/core.asm`, `HandlePlayerMonFainted`). A wild win, a loss, a catch or a fled fight pays nothing.
- **The log** says "RED defeated HIKER!" right before the money, as Gen 1 does (pokered `TrainerBattleVictory`). The client adds it to `PrizeMoneyWon`. The
  trainer's own parting words and their picture coming back are left out.
- **Who the trainer is** (`TrainerPicker`): a hash of the place, its node plan and the number of the stop, never a random draw, so a seed
  keeps its trainers and no other roll moves. A boss on a Story leg hashes the leg's whole map instead, so no two places of a leg share a name.
  The server picks and the client only looks up the name, picture and wording by class id, so the class shown is the class paid.
- *Rejected:* a flat base per tier, because Gen 1 pays by class.

**Pay Day's coins** are paid by the same scale, in both modes, wild fights included (rulings by Mo, 2027-01-01).

- The fight's hits are added up first, either side's, then divided by 35 once, at least 1 ₽: three hits at level 20 are ¥120, so 3 ₽.
- Which endings pay is a battle rule (`IBattleRules.CoinsPickedUp`, `GENERATION_SEAMS.md` §2, Pay Day). Gen 1 pays after a win and after
  Roar, Whirlwind or Teleport, but not when they follow the faint of an own Pokémon. A catch or a loss pays nothing.
- **Order:** prize, coins, badge, reward choice, evolutions. Prize, then coins, then evolutions is Gen 1's (pokered
  `engine/battle/end_of_battle.asm`); where the badge and the reward choice sit is ours. The event is `CoinsPickedUp(Amount, GoldTotal)`.
- *Rejected:* dividing each hit on its own, because every hit would then pay at least 1 ₽.

---

## 6. Mapping onto today's code

| This design | Lands on / replaces | Note |
|:--|:--|:--|
| Type-filtered biome pool + Wild filter | `Biome.cs` (new), `EncounterSelector.PickByBst` (biome param), `EncounterFactory.CreateEnemyAsync` | ✅ **done (Phase 1)** — biome param null until Phase 3 supplies one |
| Depth-scaled BST + level band | `ScaleTargetBst`/`ScaleWildLevel`, `CreateEnemyAsync` (`depth`), `BattleRunner` supplier | ✅ **done (Phase 2c)** — depth = `battlesWon` |
| `IEnemyArchetype` tiers + `TmEnhanced`/`Optimal` movesets | `EnemyArchetype.cs` (new), `LearnsetMoveSelector`, `EncounterFactory` | ✅ **done (Phase 2d)** — tier *selection* per encounter is Phase 3 |
| Event model + `chooseNextEvent` | `BattleRunner.RunAsync` (hardcoded `while`) → `RunDirector` + `RunLoop.cs` | ✅ **done (Phase 3a)** — `IRunEvent`/`Outcome`/`RunContext`, single sequencer; battle + recovery first-class |
| Biome graph map traversal | `RunDirector` walks a seeded route (`BiomeChoiceEvent` + `ChooseBiomeAsync` seam); threads the biome into `CreateEnemyAsync` | ✅ **done (Phase 3b)** — 3b-1 backend + 3b-2 map screen; biome mode live (`RunSetup.PlayableBiomes` → session → director). The route pick is now the **Encounter Map** overlay — `RouteChoiceMap` on the region graph (replaced the earlier `BiomeChoiceModal` cards) |
| Node bones | new `IRunEvent` stubs (shop/treasure/mystery/elite/boss) + node-derived tier *selection* | ✅ **done (Phase 3c)** — 3c-1 seeded `BiomeNodePlan` dispatched by `EventForNode`, `EncounterTier` intent (core) → `EnemyArchetypes.For` (web), Boss apex per biome; 3c-2 tuned the interior distribution + biome-position depth (`RunState.RunDepth`) |
| Acquisition channels | `BattleRunEvent` (`OfferDraftAsync` / `OfferBossCatchAsync` / `OfferCaughtFoeAsync`) + web `DraftCalculator` / `BossCatchCalculator` policies + `EncounterFactory` suppliers, reusing `AcquisitionResolution` + the `AcquisitionOffered` wire into `Party` | ✅ **done (Phase 4 Stage 1c themed draft / Stage 2 boss catch)** — post-win pick-one offers; the Master Ball (§4) is the third |

Every touch reuses an existing seam or adds one in the established style; the core engine stays
generation-agnostic and data-agnostic.

---

## 7. Phased build (buildable order, not boil-the-ocean)

1. **Biome model + region grouping** (authored definitions) and the **type-filtered pool** in
   `EncounterSelector` / `EncounterFactory`. ✅ **DONE (2026-06-27)** — `Biome.cs` registry, the three
   membership rules, the verified 18-biome Kanto roster, and the live Wild filter; biome selection is the
   `CreateEnemyAsync` seam Phase 3 fills. (Specced in §2.)
2. **`IEnemyArchetype` tiers** (Weak/Medium/Strong/Boss) + **depth-scaled bands** — replaces flat `playerBst`.
   ✅ **DONE (2026-06-28).** All sub-steps shipped: (2a) real TM/HM learnability + re-import (§3.5) → (2b)
   `DvQuality` seam (4 bands) → (2c) `PickByBst` `targetBst` + `ScaleWildLevel` depth band + `battlesWon`
   threading → (2d) `IEnemyArchetype`/`EnemyTierSpec` + the `TmEnhanced`/`Optimal` moveset strategies.
   (Specced in §3.)
3. **Biome graph + `chooseNextEvent` / `RunDirector`** — map traversal; node kinds land as event stubs (bones).
   **3a ✅ DONE (2026-06-28):** the event model — `RunLoop.cs` (`RunState`/`RunContext`/`Outcome`/`IRunEvent`)
   + `RunDirector` (renamed from `BattleRunner`) holding the single `chooseNextEvent` sequencer, with battle
   and Poké Center recovery as first-class `IRunEvent`s. Behaviour-preserving (endless chain unchanged).
   **3b-1 ✅ DONE (2026-06-28):** the biome-traversal backend — `BiomeChoiceEvent` + `ChooseBiomeAsync` seam,
   the run charts a route through the biome graph (run model: region → choose biome → a per-biome **randomised
   4–6 themed events** capped by a Poké Center → choose the next biome's neighbours → repeat), the current biome
   threads into `CreateEnemyAsync`.
   Gated on a supplied playable set (legacy chain otherwise). **3b-2 ✅ DONE (2026-06-28):** biome mode is live in
   the app — `EncounterFactory.CreatePlayerSetupAsync` computes `Biomes.Playable(Kanto, wildPool)` (same Wild
   filter as encounter generation) into `RunSetup.PlayableBiomes`, threaded session → `RunDirector`; the
   `SignalRInput.ChooseBiomeAsync` override + `BattleHub.ChooseBiome` + the React `BiomeChoiceModal` (biome cards
   with type badges) make the route a real on-screen choice; `BiomeEntered` titles each leg. **3c-1 ✅ DONE
   (2026-06-28):** node-kind bones — a biome's route is a seeded `RunState.BiomeNodePlan` (`RunNodeKind`: wild /
   elite / boss battles + shop / treasure / mystery interaction bones) the director dispatches via
   `EventForNode`, each biome capped by a **Boss** apex (§4). Tier selection respects layering: the core passes a
   generation-agnostic `EncounterTier {Normal,Elite,Boss}` through the enemy supplier and the web maps it to an
   archetype (`EnemyArchetypes.For`), the same intent/mapping split as `DvQuality`. Interaction nodes each have
   their own `IRunEvent` (Treasure/Mystery → `RewardRunEvent`, Shop → `ShopRunEvent`, Rest → `RecoveryRunEvent`).
   **3c-2 ✅
   DONE (2026-06-28):** the interior distribution is now a battle-heavy tuned table (Wild 70 / Elite 18 /
   Treasure 6 / Shop 4 / Mystery 2, independent per slot) and the foe-scaling axis is **biome-position depth**
   (`RunState.RunDepth` = nodes traversed) instead of the `battlesWon` proxy (§3.2). **Phase 3 is complete** —
   the next phase is acquisition (§4 / item 4 below).
   **Opening-node rule (2026-07-18):** a biome's **first** node is always a plain **Wild** battle — the rolled
   distribution above applies only to the *middle* interior slots. So every biome opens with a soft wild fight
   (never an Elite spike or a non-combat interaction on entry) and closes on the Boss apex; only the slots
   between them are rolled (`RunDirector.DefaultNodePlan` fixes `plan[0]`).
4. **Acquisition channels** (boss catch + themed draft, fought-only) — gated on (1)–(3) and the deferred Catch
   cluster.

Each phase is shippable on its own and tightens the existing endless chain toward the designed run.

---

## 8. Open / deferred

- **`n%` acquisition rates** — tuning, set during phase 4 against the real curve.
- **Multi-region** (Johto+) — biome sets per region; rides the multi-generation sprint.
- **Intersection mechanics** — exact rule for how two biomes' clusters join (shared node vs. cross-edge) is a
  phase-3 detail.
- **Currency** — ✅ done (**Run Economy → Reward Choice**): a transient per-run `Wallet`, earned from battle-win
  drops and Treasure/Mystery nodes via a **pick-one-of-N** offer (gold bag **or** one item, never both; web-layer
  `RewardCalculator` policy). **Shop economy** — ✅ done: the `ShopRunEvent` spends the wallet on a per-visit,
  run-scaled stock (`ShopCalculator` — prices scaled down from the Gen 1 `Item.Cost`, §5.1).

---

## 9. Simulating Story's road  *(✅ tool, 2026-12-29 — `tools/RunSimulator`)*

> The tables below predate prize money and Pay Day's coins (§5.2, 2027-01-01). Simulated runs now earn both, so a new run can buy more in shops.

`dotnet run --project tools/RunSimulator -c Release` plays seeded runs per starter on the real `RunDirector`, `EncounterFactory` and
battle engine, and prints how far they get. The same options and seeds print the same report. It measures the plan in `TODO.md` §4.8;
nothing in the game reads it.

**`--rules road`, the rough eight legs:**
- Each leg is `--places` places of `--stops` stops, then a gym with one Pokémon: the Leader's strongest, at its Gen 1
  level, with the moves Gen 1 gives it there, the Leader's signature move in the third slot and Gen 1's trainer DVs (9
  Attack, 8 the rest). Teams, levels and signature moves: pokered `data/trainers/parties.asm` and `special_moves.asm`.
- Wild levels are the ranges of the leg's first and last places in pokered `data/wild/maps/`, blended in between.
- *Our own guesses:* a place's boss closes part of the gap from the top wild level to the Leader's, more with each place, and an Elite
  half as much; the base stat target climbs from 240 in leg 1 to 400 in leg 8, times 1.1 for an Elite and 1.2 for a boss.
- Today's 18 themed biomes stand in for the real places, so leg 1 can hold a Gastly or a Cubone, which Gen 1 never has that early.

**`--rules today`** plays Sandbox's rules, which Story used until leg 1 was built (§10), over the same number of places, without gyms.
"Today" in the results below means those rules.

**The simulated player** uses the foe AI's move choice at full intelligence, heals below 35% HP, cures status, takes every Pokémon until the
party is full, learns a move when it is stronger, leads with its highest level, picks the place its lead hits hardest, and switches only
when its lead can't hurt the foe. A person plays better, so the results are a lower bound.

**Results, 200 runs per starter, seeds 1 to 200** (a share can be off by about 7 points; ranges are across the three starters):

| Setup | Reach Brock | Beat all eight | Best level at Brock / Misty / Koga / Giovanni | Stops in a full run |
|:--|:--|:--|:--|--:|
| Leader's level | | | 14 / 21 / 43 / 50 | |
| 3 places | 50-77% | 45-59% | 17 / 25 / 46 / 66 | 128 |
| 2 places | 43-73% | 19-26% | 15 / 22 / 40 / 57 | 88 |
| 4 places | 54-78% | 54-75% | 18 / 27 / 51 / 74 | 168 |
| 3 places, 60% of the XP | 28-56% | 6-10% | 14 / 21 / 38 / 55 | 128 |
| Today's rules | none: no gyms | 0% | about 2% finish even three places | |

- **Leg 1 decides the run.** With 3 places most losses happen before Brock, while the player has one Pokémon. After Misty few runs end.
- **Today's Story rules are far too hard at level 5:** half to three quarters of the runs lose to a place's boss in
  leg 1, and half of all runs are over by stop 5.
- **Gyms with one Pokémon are no test:** with 3 places, at least 92% of the runs that reach a Leader win.
- **The lead outgrows the road:** about 16 levels above Giovanni's best with 3 places.
- **Levels jump in Gen 1's own data:** the Leader's level goes from 29 (Erika) to 43 (Koga), and leg 5's bosses show it.
- A Pokémon out of PP can't hurt a Ghost, since Struggle is a Normal move in Gen 1. A lone starter has no way around that.

### 9.1 Leg 1 on its own lists  *(2026-12-29)*

The numbers below come from the copy the tool held before the leg was built. The game's own leg, on the same seeds but with its dice in
another order, lands within 6 points of them.
- Wild foes come from the ten slots of pokered `data/wild/maps/`, weighted by `data/wild/probabilities.asm`, Red and Blue half each.
- Stops, odds, rewards and shops are Sandbox's. An Elite is one Pokémon from the place's list, 1 to 3 levels higher.
- The first step offers the two Route 1 spots and the last the two Viridian Forest spots. Between them, three places means one step with
  three of the four Route 22 and Route 2 spots, and four places means two steps with two each. Bosses climb evenly from 7 to 12.

Runs that reach Brock with the last boss at 12, 200 per starter and length, seeds 1 to 200. The last column weights the three lengths by
the ruled 20 / 60 / 20% chance:

| Starter | 2 places | 3 places | 4 places | Weighted |
|:--|--:|--:|--:|--:|
| Charmander | 73% | 94% | 95% | 90% |
| Squirtle | 40% | 82% | 95% | 76% |
| Bulbasaur | 68% | 83% | 90% | 81% |

- **The real lists fix the opening:** wild battles, the main killer with the stand-in biomes, now end under 1% of the runs.
- **Bosses decide the leg.** Pikachu stops Squirtle, and Butterfree or Beedrill stops Bulbasaur.
- **Two places give too little time to grow,** so they are the rarer length. The party at Brock averages 3.0, 3.7 and 4.5 Pokémon with 2, 3
  and 4 places, the starter included, counting only the runs that got there.
- The best level at Brock is about 14, 15 and 16 to 17; his Onix is 14. At least 94% of the runs that reach him win.
- **Rulings (Mo, 2026-12-29):** the last boss stays at 12, the lengths are 20 / 60 / 20%, and the stops are Sandbox's. An earlier run with
  special odds per place, and with lower last bosses, is in `TODO_ARCHIVE.md` → *§4.8 Road to eight badges, step 2a: simulate leg 1*.

### 9.2 Every built leg in one run  *(2026-12-29 — `--rules legs`)*

`--rules legs` plays the game's own legs (§10) one after the other, at their own odds for the lengths unless `--places` sets one. The simulated player takes
a Leader's Pokémon while the party has room. 600 runs per starter, seeds 2001 to 2600, 5 stops per place:

| Starter | Reach Brock | Beat him, of those | Reach Misty | Beat her, of those | Best level at Misty (10th-90th) | Finish both legs |
|:--|--:|--:|--:|--:|:--|--:|
| Charmander | 88% | 98% | 82% | 37% | 22 (20-24) | 30% |
| Squirtle | 77% | 99% | 76% | 98% | 22 (20-24) | 75% |
| Bulbasaur | 74% | 100% | 72% | 100% | 22 (20-24) | 72% |

- **Leg 2 is safe up to Misty:** at least 93% of the runs that beat Brock reach her, with 5.6 Pokémon on average.
- **Misty is the wall for a Charmander player** (Mo: as in Gen 1; bring another answer). The simulated player leads with its highest level whatever the
  matchup, so a person does better.
- *The three points below were measured before the build,* on a scratch copy of the simulator, so their figures differ a little from the table's.
- **The Leader's Pokémon doesn't make the road easier.** On offer never, half the time or always, 89 to 99% of the runs that beat Brock reach Misty, and on
  the rough eight legs the share that beats all eight moves by at most 6 points. Leading with Onix costs a Charmander run (47, 40 and 32% beat Misty).
- **Elites one to three levels above the wild list, or close to the boss, end the same share of runs,** so leg 2 keeps leg 1's rule.
- Place bosses at 14 to 18 rather than 15 to 20: at 20, 78% instead of 89% of the Charmander runs that beat Brock reach Misty.

**Misty's items** (§10, Leader items; 2026-12-31). The same runs and seeds with `--leader-items none`, `potion` and `all`, the default. The
road has changed a little since the table above, so `none` is the baseline:

| Starter | Beat Misty: no items | Potion only | Both | Potion used, potion only | Potion used, with both | Full Heal used |
|:--|--:|--:|--:|--:|--:|--:|
| Charmander | 36% | 33% | 33% | 28% | 28% | 27% |
| Squirtle | 99% | 99% | 99% | 47% | 46% | 7% |
| Bulbasaur | 100% | 100% | 100% | 32% | 32% | 2% |

The last three columns are shares of the fights with her. No starter loses more than 5 points, the limit Mo set, so both items stay as designed.

---

## 10. Story's legs  *(✅ legs 1 and 2, 2026-12-29)*

A Story run follows the generation's path instead of wandering an island. The path is data on the profile (`GenerationProfile.Story`), so
another generation brings its own. Sandbox has no path and runs exactly as before.

**The data.** `StoryFlow` holds legs. A `StoryLeg` has opening, middle and closing places, the odds of each length, the first and last boss
level and a `StoryGym`. A `StoryPlace` has its shown types, its wild slots (species, level, weight) and a short boss list. Gen 1's legs are in
`Gen1StoryFlow`: wild slots from pokered `data/wild/maps/`, weights from `data/wild/probabilities.asm`, Red and Blue half each.

| Leg | First step | Middle | Last step | Place bosses | Gym |
|:--|:--|:--|:--|:--|:--|
| 1 Pallet Town to Pewter City | Route 1 | Route 22, Route 2 | Viridian Forest | 7 to 12 | Brock, Onix 14 |
| 2 Pewter City to Cerulean City | Route 3 | Mt. Moon | Route 4, Route 24, Route 25 | 14 to 18 | Misty, Starmie 21 |

Leg 2's place bosses match the top levels of Gen 1's own trainers there: 14 on Route 3, 16 in Mt. Moon, 18 on Routes 24 and 25. No two stops of
the whole story share an id, since a foe is looked up by its place alone. A place's first type picks its Elites' trainer class.

**One run's roll.** `StoryRoute.RollAll` rolls every leg at the start of the run, so nothing about the road changes later. Each roll picks 2, 3 or 4 places at 20 / 60 / 20%, shuffles the middle places and deals them into steps, never
repeating one: three on offer when there is one middle step, two each when there are two. The ends offer all their places. Each place leads only to the next step, and the
last step leads to the gym, so the normal route choice moves the run forward and can't turn back.

**The map** (`CourseLayoutGenerator`) has one column per step, left to right, places at least two rows apart, on random rows. All paths
between two columns share one upright road at a random spot, so they may overlap. The island generator isn't used because it places biomes
freely and joins neighbours both ways. The client draws land out to the edge, with no coast (`mainlandCells`), and titles the map with the
leg's name.

**The run loop** gets a list of `RunCourse`s (land name, stops, opening, final place, final boss, layout) in its options. An empty list is Sandbox: no
other code runs and no extra number is drawn, so its seeds keep their runs. A course's first choice offers only the opening, and its final place is a
single boss stop.
- *A gym that isn't the last* pays the gym reward (§5.1) and leads to the Poké Center, its PC (§4) and the lead choice. Then `RunState.CourseIndex` moves on, the
  next map is revealed and its opening is offered.
- *The last gym* pays nothing, but every Leader is followed by a Poké Center (Mo, 2026-12-29). After it the run ends (`RunState.LastCourseBeaten`), and
  `RunEnded.BeatenBoss` names the Leader.
- *Every gym gives its badge* (`StoryGym.BadgeId`, `BadgeWon`), the last one too, once the player is known to go on and before any reward. A loss gives
  none. `RunState.Badges` keeps them for the run; the screens are in `SPRITE_PRESENTATION.md` §1.9.
- *A new map starts clean:* the server's replay cache and the client both drop the old place, ladder and walked path. The client skips a replayed map
  it already shows, because applying it again would wipe them.

**Who waits where** (`StoryFoe.Pick`, `EncounterFactory.CreateStoryFoeAsync`):

| Stop | Pokémon | Level | Build |
|:--|:--|:--|:--|
| Wild | a wild slot by weight | the slot's | as Sandbox's standard wild foe |
| Elite | a wild slot by weight | the slot's, plus 1 to 3 | as Sandbox's Elite |
| Place boss | one of the place's boss list | evenly from the leg's first boss level to its last | as Sandbox's boss |
| Gym | the Leader's strongest | the Leader's | the moves Gen 1 gives at that level with the signature move in its slot, trainer DVs (Attack 9, the rest 8) |

- The list is the whole rule: no evolution floor (§3.8), so Kakuna and Metapod appear below level 7 as in Gen 1, and the player's own species
  can appear. Drafts are Sandbox's: they keep the floor and scale to the lead, not to the place.
- A double knockout against the Leader is a win when a party member still stands, and the player picks the next lead as usual, since a
  Poké Center follows (Mo, 2026-12-29). With nobody left it is a loss.
- A trainer's Pokémon can never be caught with a ball, and a Leader is a trainer like any other, so the gym needs no rule of its own (Mo, 2026-12-29).
  It can join through the gym reward (§5.1).
- **Leader items** (Mo, 2026-12-31): from Misty on, each Leader carries one Full Heal and one potion (`StoryLeader.Items`). An item takes the place of
  that turn's move, one per turn, the Full Heal first. Nobody else uses items: not Brock, an Elite, a place boss or any Sandbox foe.
  - *Full Heal:* whenever their Pokémon has a status condition, always. This is Brock's Gen 1 rule, once instead of five times.
  - *Potion:* below 1/4 of max HP, with a 50% chance each turn, which is Agatha's rule. Erika's and Sabrina's 1/10 would leave Starmie to survive on 4 HP.
  - *Its size* is the best Gen 1's shops sell at that point (pokered `data/items/marts.asm`): Misty a Potion, Lt. Surge, Erika and Koga a Super
    Potion, Sabrina, Blaine and Giovanni a Hyper Potion. Each later Leader's comes with their leg.
  - *Our deviation:* in Gen 1 each Leader has items of their own (pokered `data/trainers/ai_pointers.asm`), such as Misty's X Defend, and none has both of these.
  - When an item is used and what a cure restores are the generation's: `GENERATION_SEAMS.md` §2, Trainer items. Effect on the road: §9.2.
- Trainer DVs: pokered `engine/battle/core.asm`. Team and signature move: `data/trainers/parties.asm` and `special_moves.asm`.
- A place's boss trainer has an invented name, picked from the map alone, so no two places of a leg share it (`TrainerPicker`, §5.2). The gym shows its real Leader. No real Leader, Elite Four member or champion is in the name lists.
