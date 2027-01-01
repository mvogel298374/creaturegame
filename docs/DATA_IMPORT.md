# The PokeAPI Data Import — Developer Guide

> **Audience:** new team members / junior engineers who need to (re)populate the game's
> data or extend what we import.
> **Scope:** what `PokeApiConnector` does, the import-vs-runtime boundary it enforces,
> how each entity is mapped from PokeAPI's JSON into our schema, and the Gen 1 domain
> decisions baked into that mapping.
>
> **See also:** `DESIGN_GUIDES.md` (the move-mapping table + import-vs-runtime rule),
> `GENERATION_SEAMS.md` (how the engine consumes this data), `DEV_STANDARDS.md`.

---

## 1. TL;DR

`PokeApiConnector` is a **one-shot command-line importer**. It fetches Gen 1 data from
[pokeapi.co](https://pokeapi.co), writes it into our two SQLite databases, and downloads
sprite/cry assets into the web app's `wwwroot`. Run it once on a fresh checkout; after
that the game never touches PokeAPI again.

```powershell
dotnet run --project PokeApiConnector
```

| It populates | With |
|:-------------|:-----|
| `moves.db` (`MovesDbContext`) | Gen 1 moves → `Attack` rows |
| `pokemon.db` (`PokemonDbContext`) | Gen 1 species → `PokemonSpecies` rows + `PokemonGameAvailability` + `PokemonLearnset` + `PokemonEvolution` rows |
| `items.db` (`ItemsDbContext`) | Gen 1 battle-usable items and evolution stones → `Item` rows |
| `creaturegame.Web/wwwroot/sprites/{front,back}/{id}.png` | Battle sprites |
| `creaturegame.Web/wwwroot/sprites/items/{id}.png` | Item sprites |
| `creaturegame.Web/wwwroot/sprites/story/{oak,red}.png` | The Story intro's people |
| `creaturegame.Web/wwwroot/sprites/story/badges.png` | Leader faces and badges |
| `creaturegame.Web/wwwroot/sprites/story/trainers/*.png` | Trainer classes and Leaders for the trainer intro |
| `creaturegame.Web/wwwroot/audio/cries/{id}.ogg` | Legacy 8-bit cries |

**Re-running is safe** — every step is idempotent (DB upserts by ID; asset downloads
skip files that already exist).

---

## 2. The cardinal rule: import-time vs. runtime

This is the single most important thing to understand, and it's an architectural
decision, not an implementation detail:

> **At runtime the game reads *only* our own SQLite DBs and static files. PokeAPI is
> never called by the game server or the frontend.**

`PokeApiConnector` is the *only* code allowed to talk to PokeAPI, and it runs offline,
ahead of time. Why this matters:

- **Offline & deterministic:** the game works with no internet and isn't at the mercy of
  PokeAPI uptime, rate limits, or schema changes.
- **Stability:** PokeAPI returns *current* data; mechanics drift across generations. We
  freeze a curated Gen 1 snapshot at import time so gameplay never silently changes
  under us.
- **Performance:** local SQLite reads vs. hundreds of HTTP round-trips per session.

**Consequence for you:** to change or extend game data, edit the importer / the DB /
the model (with a migration) and re-run — **never add a runtime PokeAPI call.** See
`DESIGN_GUIDES.md` → "Data Architecture: Import vs. Runtime".

---

## 3. The pipeline (`Program.cs`)

Ten sequential steps:

1. **Ensure databases** — `EnsureDatabaseCreated()` on all contexts runs EF migrations
   (`Database.Migrate()`), creating/updating `moves.db`, `pokemon.db` and `items.db`.
2. **Import moves** — `MoveImport.FetchMovesByGeneration(1)`.
3. **Import species** — `PokemonImport.FetchPokemonByGeneration(1)` (learnsets ride along per species — §4.6).
4. **Import evolutions** — `EvolutionImport.ImportAllAsync()` (§4.7).
5. **Import items** — `ItemImport.ImportGen1ItemsAsync()` (see §4.5).
6. **Seed game availability** — `GameAvailabilitySeeder.SeedGen1Async()`.
7. **Download sprites** — `SpriteDownloader.DownloadAllAsync()`.
8. **Download item sprites** — `ItemSpriteDownloader.DownloadAllAsync()` (§4.4).
9. **Download Story pictures** — `StorySpriteDownloader.DownloadAllAsync()`: Oak, Red and the trainers from pret/pokered, pinned to one commit.
10. **Download cries** — `CryDownloader.DownloadAllAsync()`.

Steps 2 and 3 follow the same **index-then-detail** shape: hit the *generation* endpoint
(`/generation/1/`) to get the list of move/species URLs, then fetch each entity's detail
endpoint and map it. A list with no usable URL (empty, or only null entries) reports the generation URL as the
stage's failure (§5.6). Items can't use that shape — there is no `/generation/{n}` item list — so
step 5 fetches a hand-curated roster by slug instead (§4.5).

**Five stages can be re-run standalone**, each idempotent, without the full network-heavy import:
`-- species` (species only — §4.2), `-- evolutions`, `-- items` (also re-downloads item sprites), `-- move-levels` (re-applies the curated TM/HM
`Attack.MinLevel` floors to the existing `moves.db`, offline — §4.1.1), and `-- assets` (sprites + item sprites +
Story pictures + cries only — no DB import). `-- assets` exists specifically for the Docker image build: sprite/cry
files are gitignored runtime assets, never checked in, so a clean container checkout has none — and
unlike the full interactive import (a human watching the console), a build step must **fail loudly**
on a partial fetch rather than silently ship an image with missing art, so `-- assets` exits nonzero
if any asset failed to download.

---

## 4. The domain: what we extract and the Gen 1 decisions in the mapping

### 4.1 Moves (`MoveImport` → `Attack`)
For each move, `GET /move/{id}` → `PokeApiMove` DTO → `MapToAttack`. Core stat fields
(`BaseDamage`/power, `Accuracy`, `PowerPointsMax`/pp, `EffectChance`, and `DamageType`) are
**resolved to their Gen 1 values** (see immediately below), *not* copied from PokeAPI's current
data; `Priority` is taken as-is except that `ApplyGen1Corrections` zeroes Bide, Roar, Whirlwind and Teleport, leaving only Quick
Attack (+1) and Counter (-5), and `Description` is PokeAPI's English short effect unless `Gen1Descriptions` overrides it.

#### Gen 1 value resolution (`past_values`) — the default fidelity mechanism
PokeAPI returns each move's **current** (latest-generation) stats, and many Gen 1 moves differ:
special moves were stronger (Flamethrower/Ice Beam/Surf 95→90, Hydro Pump/Blizzard 120→110),
Blizzard was 90% accurate (→70%), and several moves were a different **type** (Bite/Gust/Karate
Chop/Sand Attack were Normal). PokeAPI records this in each move's **`past_values`** array: every
entry holds the value a field had *before* it changed, tagged with the `version_group` where the
change took effect — so the recorded value applied in all *earlier* generations, Gen 1 included.

`MapToAttack` resolves the Gen 1 value of `power`, `accuracy`, `pp`, `effect_chance`, and `type`
by taking the **earliest** `past_values` entry that specifies each field (PokeAPI lists them
oldest-first); a field with no entry kept its current value in Gen 1 too. This is the **single,
data-driven source** of Gen 1 move fidelity — there are deliberately **no per-move hardcoded
stat/type corrections**. It is the move-side analogue of `past_types` for species typing (§4.2),
and it *superseded* an earlier hardcoded type-correction switch.

`past_values` can lag a change: Rest and Soft-Boiled were stored at the modern 5 PP until PokeAPI added their older 10
(fixed 2026-12-14). `MovePpDataContractTests` pins every move's stored PP to pokered, Struggle's unread row aside.

**The one documented exception.** `past_values` only covers `power/accuracy/pp/effect_chance/
type`. Where a Gen 1 fact falls outside those — a secondary's *target stat*, an ailment, priority,
or a whole-effect rewrite — add a **small, explicitly-commented override** after the mapping,
sourced from an authority (Bulbapedia / a Gen 1 disassembly), never from PokeAPI's current data.
`MoveImport.ApplyGen1Corrections` is that list — each `case` is one verified Gen-1-vs-modern fact,
commented inline with both values (Acid's Defense-not-Sp.-Def fix, at 33% vs. today's 10%, was the
first). The switch itself is the record; don't duplicate its entries here — see the layered
strategy and its limits in §5.5.

The remaining Gen 1 logic lives in the categorisation:

- **`AttackType`** — for damaging moves, **derived from the move's (Gen-1-resolved) type** (Gen 1 rule),
  *not* PokeAPI's `damage_class`. Gen 1 physical types are Normal/Fighting/Flying/Poison/
  Ground/Rock/Bug/Ghost; everything else is Special. Status moves → `Undefined`. *(PokeAPI's
  `damage_class` is the Gen 4+ per-move split — it would wrongly make Fire Punch physical
  and Hyper Beam special; see the resolved note in §6.)*
- **Status ailment** → `StatusEffect` (paralysis/sleep/burn/poison/freeze/bad-poison),
  keeping the Gen-1-resolved `EffectChance`; `meta.ailment_chance` fills it only when PokeAPI gives no
  `effect_chance` at all.
- **`IsHighCrit`** ← `MoveImport.Gen1HighCritMoves`, pokered's `HighCriticalMoves` (`data/battle/critical_hit_moves.asm`):
  Karate Chop, Razor Leaf, Crabhammer and Slash. PokeAPI's `meta.crit_rate` is not used, because it also marks Razor Wind
  and Sky Attack, which crit at the normal rate in Gen 1.
- **`Description`** ← PokeAPI's English `short_effect`, unless `MoveImport.Gen1Descriptions` names the move. PokeAPI's text
  describes modern effects, so an audit of all 165 against pokered (`data/moves/moves.asm` and the effect handlers) gave
  that table its 56 overrides: moves whose text is false in Gen 1, or true but missing what a player needs (Fly and Dig's
  gaps, the one-hit KO speed check, Quick Attack's priority). The other moves keep PokeAPI's text, so a PokeAPI wording
  change reaches them on the next import. The text states Gen 1 even where a tracked engine bug still differs
  (`TODO.md` §3.1).
  `MoveDescriptionDataContractTests` pins the stored text and bans the modern phrases across every move.
- **`DamageCategory`** — mostly from `meta.category` (`damage-heal` → Drain, `ohko` →
  OHKO), but PokeAPI doesn't model several Gen 1 mechanics, so those are **special-cased
  by move ID**:
  - 120/153 Self-Destruct/Explosion → `SelfDestruct`
  - 69/101 Seismic Toss/Night Shade → `LevelBased`
  - 162 Super Fang → `SuperFang`
  - 149 Psywave → `Psywave` (variable: random `1..floor(1.5×level) − 1`, pokered `core.asm:4657-4670`)
  - 49 Sonic Boom → `Fixed` (20), 82 Dragon Rage → `Fixed` (40)
- **`DrainPercent`** ← `meta.drain` for drain moves (default 50%; Mega Drain/Absorb/Leech Life).
- **`NeverMisses`** — Swift (ID 129) bypasses the accuracy roll.
- **Stat-stage effects** ← first `stat_changes` entry → `StatEffectStat/Delta/Target/
  Chance` (Swords Dance, Growl, …). Pure status moves always land (chance 100); secondary
  effects on damaging moves use the **Gen-1-resolved** `EffectChance`. (At runtime the engine
  reads that chance through `IBattleRules.GetSecondaryEffectChance`, not the column directly —
  see `GENERATION_SEAMS.md`.)
- **Special `MoveEffect`** by name (full catalog just below), plus the two meta-based fallbacks
  that only apply when no name matched: confusion (from `meta.ailment.name`) and flinch (from
  `meta.flinch_chance`).

#### Special move effects — the full catalog (`Gen1MoveEffects` in `MoveImport.cs`)

| Effect | Moves | Mechanic |
|:--|:--|:--|
| `Haze` | Haze | Resets every stat stage on the field |
| `LeechSeed` | Leech Seed | Drains HP to the user each turn |
| `Recharge` | Hyper Beam | Must recharge (skip a turn) after landing — never after a KO hit |
| `Binding` | Wrap, Bind, Clamp, Fire Spin | Damages + traps the target 2–5 turns |
| `TwoTurn` | Fly, Dig, Solar Beam, Razor Wind, Sky Attack, Skull Bash | Two-turn charge; Gen 1 Skull Bash does **not** raise Defense on the charge turn (that's a Gen 2 addition) — a plain charge like the rest |
| `Metronome` | Metronome | Calls a random move |
| `MultiHit` (variable) | Double Slap, Comet Punch, Fury Attack, Pin Missile, Barrage, Fury Swipes, Spike Cannon | 2–5 strikes, count rolled at runtime by the gen rules |
| `MultiHit` (fixed ×2) | Double Kick, Twineedle, Bonemerang | Always exactly 2 strikes — `MultiHitCount = 2` is set in `MapToAttack`, not the dictionary |
| `Crash` | Jump Kick, Hi Jump Kick | A miss deals crash damage to the user |
| `Recoil` | Take Down, Double-Edge, Submission | User takes back a fraction of the damage dealt |
| `Counter` | Counter | Returns 2× the Normal/Fighting physical damage last taken (priority −5) |
| `Rage` | Rage | Locks the user in, raises Attack each time it's hit |
| `Heal` | Recover, Soft-Boiled | Restore half the user's max HP |
| `Mimic` | Mimic | Copies a random move from the target for the rest of the battle |
| `Reflect`/`LightScreen` | Reflect, Light Screen | Double the user's Defense/Special vs. the matching damage type |
| `FocusEnergy` | Focus Energy | Gen 1's bugged crit modifier (`Gen1BattleRules.GetCritChance`) |
| `Bide` | Bide | Stores damage for 2–3 turns, then unleashes 2× |
| `MirrorMove` | Mirror Move | Re-executes the opponent's last move |
| `Rampage` | Thrash, Petal Dance | Attacks for 3–4 turns, then self-confuses |
| `PayDay` | Pay Day | Scatters money on hit |
| `Mist` | Mist | Shields the user's stats from being lowered |
| `Disable` | Disable | Locks one of the target's moves (enforced at move-selection time) |
| `DreamEater` | Dream Eater | Drains HP, but only works on a sleeping target — the drain heal itself rides on `DamageCategory.Drain` (set from `meta`); this flag adds the sleep gate |
| `Splash` | Splash | Does nothing but print its line (`SplashLine`: "No effect!" in Gen 1) |
| `Rest` | Rest | Fully heals + cures status, then forces a fixed-length sleep |
| `Substitute` | Substitute | Spends HP to raise a decoy that soaks hits |
| `Transform`/`Conversion` | Transform, Conversion | Transform copies the target's species/types/stats/stages/moveset (reverted at battle end); Conversion copies just the target's types onto the user |
| `ForceFlee` | Roar, Whirlwind | Ends a WILD battle (target flees); fails in Elite/Boss — non-escapable, the Gen 1 trainer-battle rule |
| `Teleport` | Teleport | Ends a WILD battle (the user flees), under Roar's level roll; fails in Elite/Boss |

**Ordering matters in the mapping.** The name→effect lookup above runs *before* the two meta-based
fallbacks, so a rampage move maps to `Rampage` rather than falling into the `Confuse` fallback its
`ailment` metadata would otherwise trigger. Confusion itself isn't a `StatusCondition` — it's a
separate per-battle counter — so it's modelled as a `MoveEffect` instead, gated by `EffectChance`
(secondary confusion on a damaging move, e.g. Psybeam 10%) or always-on when null (a pure confusion
move like Supersonic).

#### 4.1.1 TM/HM level floors (`MoveMinLevels` → `Attack.MinLevel`)

`Attack.MinLevel` (nullable, `moves.db`; migration `AddMoveMinLevel`) is the earliest level an enemy may hold a
move **learned by TM/HM** — the Strong/Boss tiers' Machine-row gate (design + why it's a curated table rather than
derived from learnsets → `ENCOUNTER_DESIGN.md` §3.5). It is **hand-curated**, like `GameAvailabilitySeeder`:
PokeAPI doesn't say where a TM is obtainable. `MoveMinLevels.Floors` maps all 55 Gen 1 TM/HM moves (TM01–50,
HM01–05) by PokeAPI move name to the typical party level at the TM's earliest Red/Blue source (a TM with several
sources, e.g. Mt. Moon / Celadon Department Store, takes the earliest). Locations are from pokemondb.net's Red/Blue
TM and HM tables. Every non-machine move is null.

- **Set in the mapper.** `MoveImport.MapToAttack` assigns `MinLevel = MoveMinLevels.For(name)`, so a full import
  can't wipe it (`Moves.Update` replaces the whole row) and it is unit-testable without a database.
- **Offline re-apply:** `dotnet run --project PokeApiConnector -- move-levels` clears every `MinLevel` then applies
  the table to the existing `moves.db` — no network. Use it after editing the table, or to backfill a `moves.db`
  imported before the column existed.
- **Pins:** `MoveMappingTests` (mapper) and `StrongTierMoveLevelGateTests` (live DB: every move any species learns
  by TM/HM has a floor, no other move does).
- **Shared anchors:** `Gen1EvolutionRules` holds its own copy of the Mt. Moon (12) and Celadon (30) levels for the
  stone encounter floors; change both together (`ENCOUNTER_DESIGN.md` §3.8).
- **Adding a generation's TMs** means a new table keyed the same way; the column rides the per-`(moveId,
  generation)` `Attack` split planned in `TODO.md` §4.4.

### 4.2 Species (`PokemonImport` → `PokemonSpecies`)
Each species needs **two** PokeAPI endpoints, because the data is split:

- `GET /pokemon/{id}` → stats, types (base experience is NOT taken from here — curated, below).
- `GET /pokemon-species/{id}` → growth rate, Pokédex flavor text (capture rate is NOT taken from here — curated).

`MapToSpecies` (public, unit-tested in `SpeciesMappingTests`) combines them. Gen 1 specifics:

- **Per-generation scope.** `GenerationImportScope.For(generation)` (a record; throws `NotSupportedException` for
  anything but 1) holds `LearnsetVersionGroup` ("red-blue"), `MaxMoveId` (165) and `MaxSpeciesId` (151).
  `FetchPokemonByGeneration` resolves it **first**, before any I/O.
- **Hard cap at the scope's `MaxSpeciesId` (151)** — the generation endpoint can include relations, so we skip
  `Id > MaxSpeciesId`.
- **Fails loudly, not silently.** An unsupported generation throws before any request. There is no blanket catch
  around the generation fetch: `FetchPokemonDataByUrl` returns bool and catches everything except
  `NotSupportedException`, and `FetchPokemonByGeneration` returns the list of failed species urls.
  The run's exit contract (§5.6) lists them and exits non-zero, so a transient HTTP error never leaves a stale
  row unnoticed.
  A missing hp/attack/defense/speed stat is a failure too: `Require(...)` throws `InvalidOperationException`
  (same rule as Special) rather than defaulting to 0. So are a `past_stats` entry whose generation name the
  resolver cannot place (it throws instead of dropping the entry and importing the wrong stats) and a null
  PokeAPI response for a species (counted as failed, not as imported).
- **Stats resolve *as of a generation* via `past_stats`.** PokeAPI returns *current* base stats; `past_stats`
  records the older values. `SpeciesStatResolver.BaseStatsAsOf(pokeData, generation)` layers every entry tagged
  `>= generation` from newest to oldest so the closest wins (an entry tagged generation X lists the stats that
  applied up to and including X). This undoes the Gen 6/7 stat buffs (Pikachu Def, Beedrill Atk, …).
  `generation` is a parameter threaded from `FetchPokemonByGeneration` into `MapToSpecies`; nothing is hard-coded
  to Gen 1.
- **`BaseSpecial` is the Gen 1 `special` stat, NOT Sp. Atk.** Gen 1 had a *single* Special stat, and it is **not**
  the modern Sp. Atk (Gyarados Special 100 vs modern Sp. Atk 60 / Sp. Def 100; Chansey 105 vs Sp. Atk 35). PokeAPI
  carries it as `special` in the generation-i `past_stats` entry (present for all 151); `SingleSpecialAsOf` reads
  it and throws `NotSupportedException` for any generation != 1, because Gen 2's Special split needs two columns
  (a model change, not an import tweak). The engine's `OffensiveStage`/`DefensiveStage` both pick the one
  Special stat (see `GENERATION_SEAMS.md`). *(An earlier version of this section called a Sp. Atk import deliberate and
  correct — it was wrong, and imported 57 species with the wrong stats.)*
- **`BaseExperience` is a curated table, not an import.** PokeAPI has no history for it (it only serves modern
  values). Gen 1 values live in `PokeApiConnector/Generation_1/Gen1BaseExperience.cs`, sourced from the
  `db N ; base exp` line of every pret/pokered `data/pokemon/base_stats/*.asm` (fetched 2026-10-03), and reached
  through `SpeciesBaseExperience.For(generation, speciesId)`. **A generation with no table throws
  `NotSupportedException`** rather than silently importing the modern value — add the table first.
- **Verified against primary source:** resolving Gen 1 `past_stats` reproduces pokered's hp/atk/def/spd/spc for
  all 151, and the curated base-exp matches pokered for all 151. Pinned by `Gen1SpeciesDataContractTests`
  (live `pokemon.db` vs an independent snapshot, `TestSupport/PokeredGen1Species.cs`).
- **`CatchRate` is a curated table too.** `PokeApiConnector/Generation_1/Gen1CatchRate.cs`, same provenance as
  `Gen1BaseExperience` (pokered `db N ; catch rate`, fetched 2026-10-03), reached through
  `SpeciesCatchRate.For(generation, speciesId)`, which throws `NotSupportedException` for an uncurated generation.
  PokeAPI's `capture_rate` is no longer read (only Raticate differed: 127 vs 90).
- **Species-only re-import:** `dotnet run --project PokeApiConnector -- species` imports species only and leaves
  moves, items and evolutions alone. The committed `pokemon.db` equals what this command produces.
- **Types via `past_types`** — PokeAPI returns *current* types; `past_types` records what
  changed and when. `Gen1TypeSlots` picks the earliest pre-Gen-6 historical entry if one
  exists, otherwise the current types. This is how a Pokémon whose typing changed in a
  later generation is imported with its **Gen 1 typing**, not today's. (Not yet parameterised by generation —
  see `TODO.md` §4.4.)
- **Growth rate / Pokédex entry** mapped from the species endpoint (flavor
  text has its form-feed/newline control chars stripped).

### 4.3 Game availability (`GameAvailabilitySeeder`)
This is **hand-curated domain knowledge**, not an API import, because PokeAPI doesn't
cleanly express Gen 1 per-version obtainability. It encodes:

- **Version exclusivity** — which species are *absent* from Red / Blue / Yellow (and thus
  trade-only), as hand-maintained sets with comments (e.g. Sandshrew is Blue-only).
- **Availability type** per `(species, version)` — `Wild` by default, overridden to
  `Static` (legendaries/Snorlax), `Event` (Mew), `Gift` (fossils, Hitmons, Lapras),
  `GameCorner` (Porygon, Yellow's Scyther/Pinsir/Eevee/Vulpix), or `Trade` (NPC in-game trades).
- **Yellow** is checked against `pret/pokeyellow`'s `data/wild/maps` and `data/events` (prizes, trades).

Each run syncs the table to all 151 × 3 versions minus exclusions by (species, version) (§5.3), so an unchanged run
writes nothing.

### 4.4 Sprites & cries (`SpriteDownloader`, `CryDownloader`, `ItemSpriteDownloader`, `StorySpriteDownloader`)
Pull PNGs (front/back) and OGG cries for IDs 1–151 into `wwwroot`, located by walking up
to the solution root. Both are **idempotent**: a file that already exists is skipped, so
re-runs only fetch what's missing. The frontend's Phaser canvas serves these as static
files (front for the enemy, back for the player); cries fall back to a Web Audio synth if
an OGG is missing. `ItemSpriteDownloader` follows the same idempotent pattern for item art, but
reads its source URL from each `Item.SpriteUrl` already stored by the item import (§4.5) rather
than a fixed ID template — no extra fetch needed.

`StorySpriteDownloader` fetches the Story intro's two people, 25 trainer classes and the 8 Leaders from pret/pokered at a pinned commit, not from PokeAPI, and
skips a file that is already there (`SPRITE_PRESENTATION.md` §1.1).

---

### 4.5 Items (`ItemImport` / `ItemMapper` → `Item`)
The **Gen 1 battle-usable** items — Poké Balls, healing, status cures, revives, PP restore, and the X-items
(X Attack/Defense/Speed/Special/Accuracy, Dire Hit, Guard Spec) — and the five **evolution stones**. Deliberately
**excluded**: vitamins, Rare Candy, key items, TMs, and berries. Written to `items.db` (`ItemsDbContext`); read at
runtime via `ItemService`. The stones are category `EvolutionStone`, which only the stone reward reads
(`ENCOUNTER_DESIGN.md` §5.1), so no bag, shop or ordinary item roll can hold one. Their ids are the ones
`PokemonEvolution.StoneItemId` names.

**The Gen 1 filter is hand-curated, because PokeAPI has no Gen 1 item signal.** Moves and species are
listed by `/generation/1/`, and their Gen 1 *values* come from `past_values` / `past_types` (§4.1/§4.2).
**Items have neither.** There is no `/generation/{n}` item index, and an item's `game_indices` and
`flavor_text_entries` both only reach back to **Gen 3** — e.g. Poké Ball, a Gen 1 staple, has no Gen 1
entry in either. So there is no data-driven way to ask "did this item exist in Gen 1." Following the same
practice as `GameAvailabilitySeeder` (§4.3/§5.4), the Gen 1 roster is encoded as **hand-verified domain
knowledge**: `ItemMapper.Gen1ItemNames` is the curated allowlist of PokeAPI item slugs, and it
**drives the fetch** — `ItemImport` requests exactly those `/item/{slug}` details, maps, and upserts.
("x-sp-atk" is the modern slug for Gen 1's single X Special; X Sp. Def didn't exist in Gen 1.)

**No exceptions: every slug here is a genuine Gen 1 item, checked against pokered's `constants/item_constants.asm`.**
Max Revive shows why the check must be the primary source. It was removed on 2026-07-30 because our own docs called it
a Gen 2 item, and came back on 2026-12-14: pokered has it as item `$36`, priced 4000 (`data/items/prices.asm:56`) and
reviving to full HP (`engine/items/item_effects.asm:1126-1127`). `ItemImportTests.Gen1Roster_IncludesBattleItemsAndEvolutionStones`
and `Gen1Roster_ExcludesOutOfScopeItems` pin the roster's edges.

> **The rule: never add another generation's row to a catalog "as scaffolding."** `IContentScope`'s Gen 1
> implementation is an **identity function**, which is only honest if the catalogs hold one generation's content. The
> scaffolding a future generation needs is the **per-generation schema** (`TODO.md` §4.4), where a row can say which
> generation it belongs to. Until that exists, a stray row is indistinguishable from Gen 1 content to every consumer.

**Gen 1 gameplay numbers are a layer-2 override**, exactly like the moves importer. PokeAPI gives no
machine-readable "this heals 20 HP" / "this cures poison," so `ItemMapper.ApplyGen1Gameplay` sets the
well-defined Gen 1 facts by item name from an authority: `HealAmount`/`HealsAllHp`,
`CuredStatus`/`CuresAllStatus`, `RevivePercent`, `PpRestoreAmount`/`RestoresAllPp`, the X-item
`StatBoostStat`/`Stages`, and `CatchesAlways` (Master Ball only, pinned by `ItemBallDataContractTests`). Dire Hit (crit) and Guard Spec (Mist) are battle-usable but aren't stat-stage
changes, so they're imported as data-only rows; their effect is deferred to the use-in-battle layer.

**Deliberately NOT modelled here:** Poké Ball catch-rate multipliers — Gen 1 capture is a battle
*formula*, which would belong on the seam side, not in the item data row. The game doesn't build it: the Master Ball is
its only obtainable ball (`ENCOUNTER_DESIGN.md` §4).
**`Description` is the item's Gen 1 effect, a layer-2 table.** The Gen 1 games show no item descriptions and PokeAPI's
text describes modern effects (happiness, five-turn Guard Spec, a +1 accuracy X Accuracy, ball multipliers), so
`ItemMapper.Gen1Descriptions` states what pokered does and PokeAPI's `effect_entries` is not read for items. The
sources are `engine/items/item_effects.asm` and `engine/battle/core.asm`. Dire Hit sets the Focus Energy bit
(`ItemUseDireHit`), whose `CriticalHitTest` bug quarters a normal move's crit chance (a high-crit move can lose less,
hence "usually"), so its text must not promise a raise. Guard Spec's text names status moves because pokered's Mist
check sits in `MoveHitTest` and only covers primary stat-down moves. Dire Hit, Guard Spec and X Accuracy last until a
switch-out, because `SendOutMon` clears `wPlayerBattleStatus1`–`3`; Haze also clears them (`CureVolatileStatuses`),
which the text leaves out by the user's waiver of 2026-11-02. Full Heal and Full Restore never touch `CONFUSED`, and
their text says so. Gen 1 has no ball multiplier: `ItemUseBall` varies the random ceiling and the ball factor, and a
Great Ball can beat an Ultra Ball, so the text only ranks each against the Poké Ball. The ball text describes pokered's
effect even for the four balls the game never hands out; the bag hides those.
`ItemImportTests.Gen1Descriptions_CoverExactlyTheRoster` keeps the table and the roster in step, and
`ItemDescriptionDataContractTests` pins the stored text.
**`Cost` is the Gen 1 shop price, a layer-2 table.** PokeAPI stopped serving item prices in 2026 (`"prices": []`,
no `cost`), and its old prices were modern anyway (Antidote ¥200, not Gen 1's ¥100). So `ItemMapper.Gen1Prices`
holds pokered's `data/items/prices.asm` price for every roster slug, and PokeAPI's price field is not read at
all. A roster item with no entry fails that item and so the items stage (exit 1);
`ItemImportTests.Gen1Prices_CoverExactlyTheRoster` keeps the table and the roster in step, and
`ItemPriceDataContractTests` pins the stored prices (`ItemReviveDataContractTests` the stored revive percentages). A 0
means Gen 1 never sold the item: Master Ball and the four PP items (`prices.asm` lines 3 and 82–85). `Cost` drives the run's rarity bands, shop prices and starting bag
(`ENCOUNTER_DESIGN.md` §5.1).

The split mirrors `EvolutionImport`/`EvolutionMapper`: `ItemImport` does network + DB; `ItemMapper`
holds the pure, unit-tested mapping and the Gen 1 roster.

### 4.6 Learnsets (`LearnsetMapper` → `PokemonImport.ImportLearnset`)
Each species' `/pokemon/{id}` response already lists every move it can learn, across every game and method — no extra
API call needed. `LearnsetMapper.ExtractLearnset(pokemon, generation)` filters that down to the generation's
`GenerationImportScope` version group (`red-blue` for Gen 1; moves capped at `MaxMoveId`, 165) and two methods:
`level-up` (tagged `LearnMethod.LevelUp`, one row per level the move is listed at) and `machine` (TM/HM, tagged
`LearnMethod.Machine`, `LearnLevel = 0`). A move learnable both ways is kept as level-up only — it's already in that
pool, so the machine tag would add nothing. Gen 1 lists many moves of evolved forms twice, at level 1 (what a wild one
starts with) and again later (what a raised one learns, such as Gyarados' Bite at 20). Level-up learning reads every
row; the enemy strategies of `LearnsetMoveSelector` count each move once, from its lowest level. PokeAPI's `order`
gives a level 1 move's place in the species' list and is stored as `LearnOrder` (0 for every other row): Gen 1's
starting moves depend on it (`GENERATION_PROFILE.md` §2.1). `Gen1LearnsetDataContractTests` pins the rows, and the
starting moves they give at every level, against pokered. `PokemonImport.ImportLearnset(…, generation)` persists the
result idempotently: it syncs this species' rows for that generation by (move, level, method) (§5.3).
`FetchPokemonDataByUrl` runs the species-row save and the learnset sync in **one transaction**, so a failed write rolls
both back: the species keeps both its previous row and its previous learnset, instead of new stats beside an old
learnset or no learnset at all. The species is still reported as failed (§5.6). (`EvolutionImport` below is stricter
again: it replaces nothing unless every fetch succeeded, §4.7.)

### 4.7 Evolutions (`EvolutionMapper` → `EvolutionImport`)
Each Gen 1 species' family shares one `/evolution-chain` resource; `EvolutionImport` collects every
species' chain URL, fetches each *unique* chain once, and hands it to `EvolutionMapper` to flatten
into faithful Gen 1 edges — idempotent (replaces this generation's rows as a set; see *All-or-nothing* below).

**All-or-nothing.** Every species and chain is fetched **before** the table is touched. If any fetch failed,
the existing edges are left exactly as they were and the failures are reported (exit 1, §5.6). A species
that answers with a null body or no `evolution_chain.url` counts as a failed fetch (every Gen 1 species has a
chain). Only a fully clean fetch replaces the rows (a sync by (from, to), §5.3), and its deletes and inserts run in
**one transaction**, so a failed insert rolls the deletes back too. Evolutions are replaced as a set rather than per record,
which is why they get this rule and per-record "fail a record, not the run" (§5.6) doesn't apply.

**The Gen 1 filter.** A chain can span every generation the games have added since, so an edge
survives only when both species are in the Gen 1 dex (1–151) **and** its trigger is something Gen 1
actually had, with no later-generation condition riding along:
- `level-up` with a `min_level` and **no** `min_happiness` / `time_of_day` / `held_item` — those three
  mean the edge reuses the level-up trigger for a Gen 2+ evolution (Eevee → Espeon is `level-up`
  gated by happiness, not a Gen 1 evolution).
- `use-item` with one of the five Gen 1 stones (Fire/Water/Thunder/Leaf/Moon).
- `trade` with **no** held item (a held-item trade, e.g. Onix → Steelix, is a Gen 2 addition). The
  trigger is stored faithfully as `Trade` — converting it to the roguelite's "trade → level 37" is the
  runtime seam's job, not the importer's.

---

## 5. Patterns & practices — and *why*

### 5.1 Import/runtime separation (the headline pattern)
Already covered in §2, but as a *pattern*: this is a **batch ETL boundary**. The importer
is the Extract+Transform+Load stage; the game is a pure consumer of the loaded store.
Keeping them in separate projects (`PokeApiConnector` vs. `creaturegame`/`.Web`) makes the
boundary physical — the engine can't accidentally depend on a live API.

### 5.2 DTOs + mapping = an anti-corruption layer
The `PokeApi*` classes mirror PokeAPI's JSON shape exactly; `MapToAttack` / `MapToSpecies`
translate that external shape into *our* domain model (`Attack`, `PokemonSpecies`). All
of PokeAPI's quirks, naming, and nullability are absorbed in this one layer — the battle
engine never sees a PokeAPI type. When the external schema changes, only the importer
changes. *When integrating any third-party data source, put a mapping layer between it and
your domain model.*

### 5.3 Idempotent upsert
Each entity is upserted by primary key, so re-running the importer is safe and converges to the same state.
**An unchanged re-run writes nothing (2026-11-21)**, so the committed `.db` files stay byte-identical and `git status`
clean. Species rows are loaded tracked and `RowSync.CopyValues` copies the new values on, so EF writes only changed
columns (a detached `Update` marked every column). Learnsets, evolutions and game availability, which have
auto-increment ids, go through `RowSync.Apply`: it matches the existing rows to the new set by natural key, deletes
the missing, inserts the new and copies values onto the rest, so matched rows keep their ids. Before this, a
delete-and-reinsert gave them new `AUTOINCREMENT` ids every run. `EnsureDatabaseCreated()` also calls `Migrate()`
only when a migration is pending: EF Core 9 takes its migration lock by writing a `__EFMigrationsLock` row on every
call, and that alone changed the file. Tests: the `…WritesNothing` cases in the importer safety tests, the seeder
tests and `MigrationTests` watch `PRAGMA data_version` (`TempImportDatabases.WatchPokemon`). Trade-off we accepted:
it `SaveChangesAsync()` **per record** (hundreds of small writes). That's slow, but for a
one-shot tool run occasionally it's not worth batching — simplicity and obvious progress
logging win.

### 5.4 Encode what the API can't express — explicitly and with comments
Several places do this, among them: move categorisation special-cased by **ID** (§4.1), the high-crit move list
curated from pokered (§4.1), game availability curated by **hand** (§4.3), the item roster curated by **hand** (§4.5) —
PokeAPI gives no Gen 1 signal for items at all — and species base experience and catch rate, both curated from
pokered (§4.2) because PokeAPI keeps no history for either. The practice: when the source data lacks
the structure you need, encode the domain knowledge directly, **comment every magic
value** with what it represents (`// 120/153 Self-Destruct/Explosion`), and keep it all in
the importer so the runtime model stays clean. The comments are the spec.

### 5.5 Historical correctness at import time (`past_types` / `past_values`)
Importing *Gen 1* values rather than today's is a deliberate correctness step: the importer's
job is "produce an accurate Gen 1 snapshot," not "copy the API." Two parallel mechanisms do this
from PokeAPI's own historical fields — **`past_types`** for species typing (§4.2) and
**`past_values`** for move power/accuracy/pp/effect_chance/type (§4.1) — and both follow the same
rule: *take the earliest historical entry; fall back to current only when no history is recorded.*
Strict-clone fidelity is decided here, once, rather than patched in the engine.

**Reach for the fidelity layers in this order — it's the intended strategy, not a suggestion:**

1. **The historical-field resolver** (`past_values` / `past_types`) — automatic, covers the
   systematic numeric/type drift, needs no per-move code. This is the default and should handle
   the overwhelming majority of moves.
2. **A targeted, commented override in the importer** — *only* for a Gen 1 fact the historical
   fields **can't express** (a secondary's target stat, an ailment, priority, a mechanic). Verify
   it against an authority (Bulbapedia / the pret/pokered disassembly) and keep each entry commented
   with both the Gen 1 and modern value — see `MoveImport.ApplyGen1Corrections` and `MoveImport.Gen1HighCritMoves`
   for the current list.
3. **The runtime seams** (`IBattleRules` / `ITypeChart` / `IStatCalculator`) — for anything that
   is a *formula or mechanic* difference rather than stored move/species **data**. Mechanic
   differences never belong in the importer; data differences never belong in the engine.

**Limits to respect (be honest — these *will* bite if ignored):**

- `past_values` covers only `power/accuracy/pp/effect_chance/type`. **Stat-target changes** (Acid),
  ailment/secondary-chance changes PokeAPI didn't record, priority, target, crit rate, and
  **whole-effect rewrites** are invisible to it — and PokeAPI's *structured* data can lag its own
  flavor text. When a move's Gen 1 secondary looks off, cross-check Bulbapedia; do not assume the
  resolver caught it. (Sludge is one: Gen 1 40% poison, `past_values` empty, so layer 2 sets it.)
- "Earliest entry = Gen 1" relies on PokeAPI listing `past_values` **oldest-first**. For a field
  that changed more than once this ordering is load-bearing; if it is ever violated, sort entries
  by their `version_group`'s generation instead of trusting array order.
- Contract tests assert what we *coded*, so they won't flag a wrong-but-consistent data value.
  The real safety net is the **per-move review each coverage batch** — decode the row and
  sanity-check power/accuracy/secondary against Gen 1 before trusting it.

### 5.6 Resilience: fail a record, not the run
Every fetch is wrapped in try/catch with `EnsureSuccessStatusCode`, and a failure on one
move/species logs and continues. A flaky network drops a few rows you can recover on the
next run, rather than aborting the whole import.

Because each stage reuses one `DbContext` for every record, a record that fails is also dropped from the change
tracker (`ChangeTracker.Clear()` in its catch); otherwise the failed entity stays tracked and every later
`SaveChangesAsync` retries it and fails, turning one bad record into a failed stage.

**Retries.** Every request goes through `PokeApiHttp.Client`, whose `RetryHandler` retries a transient failure
before the record is counted as failed: HTTP 429, any 5xx, a network error (`HttpRequestException`) or a
timeout. It makes up to **3 retries** (4 attempts in all), waiting what a `Retry-After` header asks for, else
1 s, 2 s, then 4 s. Anything else (a 404, a bad body) fails at once, since retrying cannot fix it. After the
last attempt the final response or exception passes through unchanged, so the record fails and is reported as
before. Note that `HttpClient`'s 100 s timeout spans the whole call including retries and waits: a server slow
enough to use it up ends the call there rather than retrying further. Tests inject the wait, so they never
sleep.

**…but never a quiet run (2026-10-11).** Continuing is not the same as succeeding. Every stage — moves,
species, evolutions, items, and the three downloaders — returns what failed (urls, or a count), and every
entry point hands those to `ImportOutcome.Report` (`StageResult` per stage). It lists each stage's failures
and returns exit code **0 only when every stage was clean**; otherwise it prints `Import FAILED` and the
process exits 1. "Import Complete!" / "Done." is printed only on a clean run. This is what lets a script or
a Docker build trust the exit code. (Before, only species failures reached it.) A moves or species generation
list that parses but holds no usable URL counts as a failure too (the generation url is reported), never as a
clean empty import. A failure that *throws* instead of being returned — an unsupported generation, or an
unreachable species generation list (§4.2) — aborts the run: `Main`'s catch-all logs it, the later stages don't
run, and the exit code is 1.

**WAL checkpoint on exit (2026-10-18).** The databases run in SQLite's WAL mode, and `Microsoft.Data.Sqlite`
pools connections that are never closed cleanly at process exit, so the importer's last writes can sit in a
`*.db-wal` side file. The build copies only the `.db` files (`creaturegame.Web.csproj`), so the dev server would
read a stale copy, and `git status` would show no change. `Main` therefore runs `SqliteCheckpoint.FlushAll`
after every entry point, aborted runs included: `PRAGMA wal_checkpoint(TRUNCATE)` on each existing database
folds the `-wal` into the `.db` and empties it. A checkpoint that fails or is blocked by another connection is
reported and makes the exit code 1, even though the import's rows were written: until the flush succeeds, the
build copies stale data. Only an *open transaction* on another connection blocks it, and the checkpoint then
fails at once (SQLite reports it as a busy row, not an error, so nothing waits or retries); a running dev stack's
idle pooled connections hold none, so it rarely happens. On a blocked run, stop whatever holds the database and
re-run the importer. The flush opens each file read-write without create, so it never makes an empty database.
The importer is the only supported writer (`MoDirectives/data.md` rule 1), so nothing else needs flushing.
Rejected: also copying `*.db-wal` into `bin` (a stale bin `-wal` can outlive a fresh `.db`) and switching to
`journal_mode=DELETE`.

**Test seam.** Each import takes an optional `HttpClient` and context factory (`Func<…DbContext>`),
defaulting to `PokeApiHttp.Client` and `new …DbContext()`. Tests pass a canned-response handler
(`FakePokeApiHandler`) and migrated temp-file SQLite databases (`TempImportDatabases`), so the real import
code runs with no network and without touching the committed `.db` files.

---

## 6. Known limitations / gotchas (be honest about these)

- **Physical/Special split fidelity — RESOLVED.** Originally `AttackType` was copied from
  PokeAPI's per-move `damage_class`, which miscategorised **18 of 110** Gen 1 damaging
  moves (e.g. Hyper Beam, the elemental punches, Gust) and so computed their damage off the
  wrong stat. Now derived from the move's type (§4.1); the existing `moves.db` rows were
  corrected in place by the same deterministic rule.
- **Gen 1 move-data fidelity is resolver-based, with blind spots.** `past_values` (§4.1) auto-
  corrects power/accuracy/pp/effect_chance/type, but it does **not** see stat-target changes,
  ailment/secondary-chance changes PokeAPI omitted, priority, or whole-effect rewrites — those need
  a verified override (layer 2) and won't be caught by tests. See §5.5 for the strategy + limits.
- **Shared `HttpClient`.** All requests go through one process-wide `PokeApiHttp.Client` (static, never
  disposed, carries the raw.githubusercontent User-Agent). This replaced the old per-request
  `new HttpClient()` pattern, whose disposed sockets risked ephemeral-port exhaustion under the ~165× fetch
  loops. It wraps a `RetryHandler` (§5.6 "Retries"), so the sprite and cry downloads retry too. A long-running
  host would instead use `IHttpClientFactory`.
- **Per-record `SaveChanges`.** Many round-trips; fine for a one-shot tool, not a pattern
  to copy into the web host.
- **Hardcoded Gen 1.** Move/species ranges and mappings assume Gen 1; generalising to
  other generations is future work (see `TODO.md` §4.4).
- **A `.db` write can sit in the WAL.** The importer flushes it on exit (§5.6 → WAL checkpoint on exit). The
  remaining case is a flush blocked by another connection's open transaction: the run reports it and exits 1, and
  the checked-in `.db` stays byte-identical. Stop whatever holds the database and re-run the importer.
- **Direct `new MovesDbContext()` / `new PokemonDbContext()`.** Acceptable for a CLI tool
  (parameterless ctor + hardcoded path in `OnConfiguring`); it is the default of each import's optional
  context factory, which tests override (§5.6). The *web host* deliberately
  does **not** do this — it uses `IDbContextFactory` DI (see `Program.cs` of
  `creaturegame.Web`). Don't copy the CLI pattern into the server.

---

## 7. When to run it

- **Fresh checkout / new machine:** required — the `.db` files and assets aren't checked
  in; the importer creates and fills them.
- **After a schema migration** that adds a column the importer populates: re-run so
  existing rows get the new data (upsert updates them in place).
- **Extending the dataset** (a new move field, learnsets, more generations): edit the
  importer + model + add a migration, then re-run. Never reach for a runtime API call.
