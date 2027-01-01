# GENERATION_PROFILE.md — the generation as a product-wide axis (design v1, 2026-07-29)

> **Audience:** whoever implements the generation switch.
> **Scope:** turning "generation" from a *battle-math* axis into a **product-wide** one — content, region,
> menus and look — while keeping the engine generation-blind.
>
> **See also:** `GENERATION_SEAMS.md` (the four battle seams + the §5.0 gen-agnostic checklist — read it first;
> this doc extends its model outward), `ENCOUNTER_DESIGN.md` (the biome/region layer this plugs into),
> `DEFINITION_OF_READY.md` (the DoR this design closes), `docs/TODO.md` §4.3 (the open work; the finished stages are in the archive).

---

## 0. Why this design exists (the gate)

`GENERATION_SEAMS.md §7` already names the missing piece:

> *"Generation selection: today everything defaults to the Gen 1 singletons. When more than one generation
> exists, a single composition point (where `Battle` and `Creature` are built) will choose the implementation
> set — still no branching inside the engine."*

That composition point does not exist yet, and — more importantly — **the four seams only cover battle math.**
Everything else in the product is Gen 1 *by assumption*: the species/move/item content is Gen 1 only because the
databases hold nothing else; the region is Kanto because `Biomes.Kanto` is the only roster; the UI has no
generation concept at all.

This design makes the generation a **first-class, player-selected run parameter** that selects one coherent
**profile**, and makes every implicit "it's Gen 1 because nothing else exists" assumption explicit.

**It does not build a second generation.** Gen 1 is the only real profile. *Upward compatibility* is the
deliverable.

---

## 1. Decisions locked with the user (2026-07-29)

1. **Design against Gen 1 alone.** No Gen 2 content. The Gen-2 *content/schema* work stays in `TODO.md` §4.4.
2. **Presentation is per-gen in both senses** — visual reskin **and** menu structure.
3. **The roguelite layer is FLAVOUR-ONLY.** Same node kinds, same run flow, same possibilities. Only *content*
   and *look* are generation-specific. This is what keeps **`RunRules` gen-neutral**, as
   `GENERATION_SEAMS.md` designed it.
4. **One generation per run, chosen at run start**, threaded exactly like `Difficulty`.
5. **Skin fidelity: Gen 1's layout *grammar*, not its palette.** Hard borders, square corners, blocky menus, the
   classic HUD arrangement — with a palette that stays readable. The authentic 4-colour DMG green was
   **rejected**: it would discard the per-type badge colours (`TypeBadge.css`) and the deliberate contrast tuning
   already in `index.css`.
6. **Menu structure: Gen 1's 2×2 command grid with today's four verbs** (`FIGHT`/`SWITCH`/`BAG`/`CHECK`). The
   literal `FIGHT`/`PKMN`/`ITEM`/`RUN` was **rejected**: `RUN` is not a turn action in this engine
   (`TurnChoice` is Move/Item/Switch/Struggle — `escapable` governs *move*-driven flee only), so it would mean
   adding a player flee feature end-to-end, which contradicts decision 3.

**Added 2026-07-31 (Stage 4 design v2 — see §7):**

7. **Per-gen presentation = adaptation, not restructure.** Every UI surface keeps its *bones* — the same
   general usability and idea — but each generation adapts each surface to its own idiom, and a generation
   *may* adjust surface-level functionality where its idiom calls for it. That is a **new, explicitly ratified
   decision per surface per generation**, not a standing licence: §2.3 still governs the run layer (which
   choices/nodes/verbs exist may not vary).
8. **Surface-by-surface joint iteration.** "Going over every detail in a short explainer will not be precise
   enough" (user) — Stage 4 is a framework plus an ordered surface catalog (§7.5); each surface's per-gen
   design is settled in a **joint mini-plan** when its turn comes. No surface is designed by fiat in this doc.
   The battle command menu is already settled: decision 6's 2×2 grid stands.
9. **The region map becomes a rigid tile grid** — authored grid geometry (server data), rendered as a classic
   Gen 1 Town Map (squares on a grid, orthogonal routes). **The grid renderer is a shared toolkit for all
   generations**, but the map-presentation seam is built so each generation can have a different map — using
   all, some, or none of the shared tools; how far a given generation loosens the grid rules is decided within
   *that* generation's map design. Gen 1 uses the strict grid.

**Added 2026-08-03 (Stage 4b's ratified token recipe — see §7.3):**

10. **"Kanto Sage," a strict colour-budget palette.** Ink-on-neutral (`#15130F` on white boxes over a `#C9D0C5`
    "Fog" field) everywhere, with colour spent on exactly four things: the HP bar (red `#D6362B`), the XP bar
    (blue `#2F63AF`), type badges (unchanged), and sprite art. Double-line window chrome (the RBY dialogue-box
    idiom) and an invert-block selection cursor, chosen over a single hairline frame and a blinking ▶ arrow.
    Settled interactively (a live mockup, not a prose description) per decision 8's own reasoning.

**Added 2026-08-05 (caught mid-sketch on Stage 4c's Town Map — see §7.4):**

11. **No smooth/organic/modern curves — but a curve used as a fixed, recognizable symbol is fine.** Gen 1's
    visual language is strictly rectilinear and grid-aligned for anything *shaped by hand* — hard corners,
    straight edges, blocky forms built from a tile grid. This governs every surface, including ones whose
    *subject* is naturally organic — a coastline, a body of water, foliage: a first Town Map sketch drew the
    coastline as a smoothed bezier blob and water as a continuous curved wave-line texture, and both were
    **wrong per this grammar**, rebuilt as a rectilinear (stepped, grid-aligned) coastline and a flat water
    tone (user's call, 2026-08-05: *"no smooth organic shapes! ... all graphical things for gen1 are purely
    made through simple graphics, including water"*).
    >
    > **Refined the next day (2026-08-06) — the rule targets organic/modern smoothness, not curvature
    > itself:** *"we aren't against ALL curves, just nothing modern, organic or non symbolic."* A curve is
    > fine when it **is** the symbol — a small, fixed, iconographic mark instantly read as one thing, the
    > same way Gen 1 itself draws a Poké Ball as a circle or a status icon as a simple glyph. What stays
    > forbidden is a curve doing *shape* work: a smoothed silhouette (an organic coastline), a soft modern
    > chrome corner, a gradient or flowing texture standing in for a material. Applied to the Town Map: the
    > water went from a continuous wave-*texture* (forbidden — a curve shaping a surface) to a uniform flat
    > tone sparsely broken up by small `~`-style wave *glyphs* (fine — each one a discrete, repeated,
    > instantly-legible symbol, exactly like `mapGlyphs.tsx`'s existing type icons).
    >
    Treat this as a standing constraint on every future surface in the §7.5 catalog, not a one-off fix to the
    map: if a design reaches for a curve, ask whether it is *one small fixed symbol* (allowed) or a
    *silhouette/texture/chrome* being smoothed (not allowed) — that distinction, not "curve vs. no curve," is
    the actual rule.

---

## 2. What a `GenerationProfile` is

### 2.1 The bundle

| Slice | Today | Under the profile |
|:--|:--|:--|
| Battle math | 4 seams, `Gen1*.Instance` defaults ✅ | selected by the profile; the seams themselves are unchanged. The seeded ones are **factories** on the run's RNG: `BuildStatCalculator`, `BuildAi`, and `BuildBattleRules` (2026-10-11, §4.1) |
| **Type roster** — which types *exist* | ❌ none. `DamageType` holds all 18 (incl. Steel/Dark/Fairy); nothing states Gen 1 has **15** | on the profile |
| **Content scope** — species/moves/items | ❌ none. Gen 1 only because the DBs hold only Gen 1 | ✅ `IContentScope` on the profile (Stage 2b) — a filter seam, documented no-op for Gen 1 |
| **Region + biome roster** | ⚠️ partial — `Biomes.For(Region)` exists; `Region` is an enum; `Biomes.Kanto` is the only roster | ✅ `Region` + `BiomeRoster` on the profile (Stage 3) — the run setup reads the roster, `Biomes.For` stays the one door |
| **Starter roster** | ❌ ~~hardcoded client-side~~ *(stale premise — see §6: the picker fetched the whole dex from the unscoped `/api/species`)* | ✅ the profile's species scope, served server-authoritatively by `SpeciesController.GetAll(?generation=)` (Stage 3) |
| **Presentation theme** | ⚠️ `:root` design tokens exist in `index.css`, but no switch, and the palette is modern dark-blue/red | on the profile |
| **Menu structure** | ❌ no abstraction | on the profile |
| **HM move ids** — which Machine-learnset moves are HMs (TM/HM — Move-Teach Rewards, `TODO_ARCHIVE.md`) | ❌ none until `requirements-review` caught it hardcoded as a `RewardCalculator` constant | ✅ `GenerationProfile.HmMoveIds` — `EncounterFactory.LoadMachineLearnsetsAsync` filters the whole-dex Machine learnset through it before the move-teach reward roll ever sees it |
| **PC** — capacity, and whether taking out recalculates stats | ❌ none: there was no PC | ✅ `GenerationProfile.Pc`, a `PcRules` (2026-12-30; Gen 1: 12 × 20, and it does). The PC's name and log lines are the client's `GenerationPresentation.pc` |
| **Trainer** — the default player name, its maximum length and the ID No. roll | ❌ none | ✅ `GenerationProfile.PlayerNaming` (2026-12-28; Gen 1: RED and 7, pokered `PLAYER_NAME_LENGTH` being 8 with the terminator) and `RollTrainerId`, rolled once per run by `RunTrainer.For` on its own random source (§7.5, item 4) |
| **Professor's starters** — the trio and its level | ❌ none: the starter roster was the whole dex | ✅ `GenerationProfile.Starters` (2026-12-27): Gen 1 is Charmander, Squirtle, Bulbasaur at level 5 (pokered `scripts/OaksLab.asm`, `data/maps/objects/OaksLab.asm`). Read by the Story mode; Sandbox still offers the species scope (`ARCHITECTURE.md` §2.14) |
| **Starting moves** — how a new creature's move slots are filled | ❌ none: the four highest-level moves, ties by move id | ✅ `GenerationProfile.StartingMoves`, an `IStartingMoveRules` (2026-12-30; on the profile, not `IBattleRules`, as moves are chosen before any battle). Gen 1 is pokered `WriteMonMoves` (`engine/pokemon/evos_moves.asm:383-472`): the level 1 moves in list order, then each learnset move up to the level, skipping one already held and pushing out the oldest when four are held. A pushed-out move listed again later comes back. Asked by `GenerationDefault` only; the enemy strategies are our own design |
| **Trainers** — classes and their money, who waits in a place of each type, the prize sum | ❌ none: the client held the classes and boss names | ✅ `GenerationProfile.Trainers`, a `TrainerRoster` (2027-01-01; Gen 1: `Gen1Trainers`, `ENCOUNTER_DESIGN.md` §5.2). Names, pictures and wording stay in the client's `GenerationPresentation.trainers` |
| **Story's path** — legs, places, wild and boss lists, Leaders and their TMs | ❌ none | ✅ `GenerationProfile.Story` (2026-12-29): Gen 1 has legs 1 and 2, Pallet Town to Misty (`ENCOUNTER_DESIGN.md` §10) |

### 2.2 What the profile is **not** — the gen-invariant list

Named explicitly so it is not eroded by accident:

- **`RunRules`** — the roguelite dial bag (`XpMultiplierEarly/Late`, `BenchXpShare`, `CatchPaysXp`,
  `SkippedLevelsTeachMoves`). Deliberately *not* a generation seam; it is keyed to **`Difficulty`**, an orthogonal axis.
- **The game mode** (Story or Sandbox): its own axis, like `Difficulty` (`ARCHITECTURE.md` §2.14).
- **Node kinds** — Wild/Elite/Boss, Rest, Shop, Mystery, Treasure.
- **The biome-graph model** and the route-choice verb; boss-caps-a-biome; the opening-node rule.
- **The two acquisition channels** (themed draft, boss catch) and their cadence.
- **The event/wire model** and the `IRunEvent`/`Outcome` abstraction.
- **Party size 6.**
- **The 10-character nickname cap** (`NicknameRules.MaxLength`) — presentation, not battle math, so a plain
  constant like party size; the §7.5 surface catalog is its home if a generation's own limit is ever modelled.
  The player name's cap is on the profile instead, beside that generation's default name.

> A future generation adds **content and chrome, not loop mechanics.** If a later generation ever tempts us to
> change the loop, that is a **new decision**, not an extension of this one.

### 2.3 The boundary rule (the line decision 3 draws)

When something looks like it might be per-gen, apply this:

> **The *presentation* of a choice may vary by generation. *Which choices exist* may not.**

So: the battle command menu may be a 2×2 grid in one generation and a list in another (presentation). It may not
gain a `RUN` verb in one and lack it in another (that is a possibility, not a presentation). Likewise a shop may
*look* like a Poké Mart counter, but the Shop node exists in every generation.

This is the direct analogue of `GENERATION_SEAMS.md §4.2`'s "never branch on the generation" — same instinct,
applied one layer out.

---

## 3. The unfalsifiability problem — and `TestAltProfile`

> ⚠️ **This is the single biggest risk in the whole feature, and it is not optional to address.**

**You cannot prove a seam is generation-agnostic when only one implementation exists.** That is precisely the
trap `GENERATION_SEAMS.md §5.0.1` documents: two real leaks (the OHKO success condition, the Self-Destruct
Defense halving) that **passed review and passed tests**, sat in the codebase, and surfaced only in a later
audit. Both hid inside moves that exist in *every* generation — which is exactly why nobody looked.

A single-profile "generation system" is that failure mode at architecture scale: every seam looks fine, every
test is green, and the first real second generation discovers the whole thing leaks.

**The mitigation: a deliberately fake second profile, in the test project only.**

`TestAltProfile` flips values purely so every seam has **two** implementations. This table is a selection, not the full
list; the rules themselves are in `GENERATION_SEAMS.md` §2:

| Slice | Gen 1 | `TestAltProfile` | What it proves |
|:--|:--|:--|:--|
| Accuracy scale | 0–255, 1/256 miss bug | 0–100, no bug | the scale is read, not assumed |
| Professor's starters | Charmander, Squirtle, Bulbasaur at 5 | three other species at 9 | the Story starter rule and `/api/species/starters` read the profile (`GameModeTests`, `SpeciesControllerTests`) |
| X Accuracy | skips the accuracy roll | +1 accuracy stage | the item and the hit test ask `XAccuracyBypassesAccuracyCheck`, not the item id |
| Failure announcements | a failed OHKO and a trainer-battle Roar print "… unaffected!" | "missed" and "doesn't affect" | `AttackAction` and `ForceFleeEffect` ask the seam for the line (`FailureAnnouncementTests`) |
| Status-move failure lines | a status move on a statused or Poison-type foe, or one that misses, prints "It didn't affect" | "doesn't affect" and "missed" | `AttackAction` asks `StatusMoveNoOpAnnouncement` and `StatusMoveMissAnnouncement` (`FailureAnnouncementTests`) |
| Roar / Whirlwind | a flee ends the turn at once; a lower-level user rolls to succeed and "didn't affect" on a fail | the turn plays out; a lower-level user always fails, "missed" | `Battle` and `ForceFleeEffect` ask `FleeEndsTurnImmediately`, `ForceFleeSucceeds` and the wild failure line (`ForceFleeTests`) |
| Rampage turns | a repeat turn prints "is thrashing about!" instead of "used"; the lock's end confuses silently with a fresh counter | "used" every turn; "became confused!" at the end; a running confusion counter is kept | `RampageMechanic` and `AttackAction` ask `RampageRepeatAnnouncement`, `RampageEndAnnouncesConfusion` and `RampageEndOverwritesConfusion` (`RampageContractTests`) |
| Bide's turns | store turns print nothing; the release prints "unleashed energy!"; Counter answers the release | "storing energy!" on a store turn; a silent release; Counter misses it | `BideMechanic` asks `BideAnnouncement` and Counter asks `CounterQualifies` (`BideContractTests`, `CounterContractTests`) |
| Confusion's ending turn | prints only "confused no more!" | prints "is confused!" first | `StatusResolver.ConfusionStops` asks `ConfusionEndTurnPrintsConfusedLine` (`PreMoveCheckContractTests`) |
| Substitute lines | "It created a SUBSTITUTE!"; a break prints "took damage", then "broke!"; a failure names its reason | "<user> made a SUBSTITUTE!"; "took damage", then "faded!"; "But it failed!" | `SubstituteEffect` and `SubstituteStrikes` ask `SubstituteSetupAnnouncement`, `SubstituteBreakAnnouncement` and `SubstituteFailureAnnouncement` (`SubstituteContractTests`) |
| Pre-move checks | sleep, freeze, held, flinch, recharge, Disable countdown, confusion, "is disabled!", paralysis; paralysis and a confusion self-hit end lock-ins; sleep, freeze, flinch and trap clear a recharge | recharge first, then sleep, freeze, flinch, Disable countdown, confusion, "is disabled!", paralysis, with no held check; every lost turn ends lock-ins; sleep doesn't clear a recharge; a 1-in-2 full paralysis; a sleep turn keeps the last move | `StatusResolver.CanAct` walks `PreMoveCheckOrder`; `AttackAction` and `Battle.BringInMember` ask the other members (`PreMoveCheckContractTests`) |
| Fly and Dig out of reach | only Fly and Dig's charge turn; a move that runs the hit test misses, Mimic and Conversion fail; of the lost turns only a confusion self-hit ends it | every charge turn goes underground; every move lands anyway; every lost turn ends it | `TwoTurnMechanic`, `AttackAction.Connects` and `StatusResolver.CanAct` ask `ChargeGrantsSemiInvulnerability`, `HitOnSemiInvulnerable` and `LostTurnEndsSemiInvulnerability` (`TwoTurnMoveContractTests`) |
| Pre-hit checks | a damageless move checks Substitute, status and Mist before accuracy; sleep and paralysis pass a Substitute; Mist stops only a primary drop, "But it failed!" | accuracy first; a Substitute stops all status moves but not a thaw; Mist stops secondary drops too, with its own line | `AttackAction` asks the seven Pre-hit members (`SubstituteContractTests`, `MistContractTests`, `RollOrderContractTests`) |
| Miss, trap-start, Mirror Move and Rage lines | "<user>'s attack missed!"; no line when a trap starts; "The MIRROR MOVE failed!"; "<user>'s RAGE is building!" before each rise below +6 | "<user>'s <MOVE> missed!"; "was squeezed by"; "But it failed!"; no Rage line | `MoveFailureEvents` and `BindingEffect` carry `MissLine` and `TrapStartLine`, `AttackAction` asks `MirrorMoveFailureAnnouncement` and `RageBuildLine` (`FailureAnnouncementTests`, `BindingContractTests`, `RageContractTests`, `timeline.test.ts`) |
| Hit lines | "Critical hit!", "One-hit KO!", "It's super effective!"; a soaked hit still prints them; effectiveness on every strike | "A critical hit!", "It's a one-hit KO!", "It's super-effective!"; a soaked hit prints nothing extra; effectiveness on the first strike | `AttackAction` asks `HitLineWording`, `SoakedHitPrintsCritAndEffectiveness` and `EffectivenessLineRepeatsOnEveryStrike` (`SubstituteContractTests`, `RollOrderContractTests`, `timeline.test.ts`) |
| Heal failure | Recover / Rest fail at full HP and on pokered's low-byte bug (255 or 511 below max across a high-byte boundary), "But it failed!" | full HP only, "missed" | `HealEffect` and `RestEffect` ask `HealFails` and `HealFailureAnnouncement` (`FailureAnnouncementTests`) |
| Already-active failure | Reflect, Light Screen, Mist or Focus Energy used while up prints "But it failed!" | "doesn't affect", unlike a failed Disable's "missed" | the four effects ask `AlreadyActiveFailureAnnouncement` and `DisableEffect` asks `PrimaryEffectFailureAnnouncement` (`FailureAnnouncementTests`) |
| Haze | clears the stat stages and nine volatile states on both sides, cures the target's status (a cured sleeper or frozen target loses its turn) and prints "All STATUS changes are eliminated!" | clears the stat stages only, cures nothing, "All stat changes were eliminated!" | `HazeEffect` asks `HazeClearedStates`, `HazeTargetStatusCure` and `HazeLine` (`UniqueMoveEffectContractTests`, `timeline.test.ts`) |
| Status and pre-move rules | waking costs the turn; a Fire thaw follows the damage and needs a surviving target; a statused target refuses a new status; a thawing hit doesn't burn; a second confusion keeps the running count; the turn confusion ends acts | the waking turn acts; the thaw comes before the damage, so a knockout still thaws; a new status replaces the held one; a thawing hit rolls its burn; a second confusion re-rolls the count; the ending turn is lost | `StatusResolver` asks `WakingCostsTheTurn` and `ConfusionEndingTurnActs`, `AttackAction` asks `FireThawTiming`, `ThawEndsTheHitsSideEffect` and `StatusedTargetBlocksNewStatus` (so does `StatusMoveEvaluator`), `ConfuseEffect` asks `RunningConfusionRerolls` (`PreMoveCheckContractTests`, `RollOrderContractTests`, `SecondaryStatusContractTests`, `ConfusionAndInputTests`, `MoveEvaluatorTests`) |
| Guards and Substitute | Reflect, Light Screen, Mist and Focus Energy last until the user leaves; Reflect guards physical moves; Substitute costs ¼, succeeds at exactly the cost, and its decoy stands at 0; a Substitute stops a hit's status, flinch and stat drop | each guard lasts 5 turns on the side, crosses a switch and fades with its line; Reflect guards special moves; Substitute costs ½, fails at exactly the cost, and its decoy breaks at 0; a hit's status, flinch and stat drop land through a Substitute | `Guards`, `Battle.BringInMember`, `DamageCalculator.ScreenMultiplier`, `SubstituteEffect`, `FlinchEffect` and `AttackAction` ask `GuardDuration`, `ScreenFor`, `SubstituteCost`, `SubstituteFailsAtExactCost`, `DecoySurvivesAtZero` and `SubstituteStopsSecondary` (`ScreenContractTests`, `MistContractTests`, `FocusEnergyContractTests`, `SubstituteContractTests`, `FlinchContractTests`) |
| Copying moves | Disable takes a random move with PP; Conversion copies the target's types and prints "Converted type to <TARGET>'s!"; Transform copies everything, gives 5 PP a move, works on a transformed target and keeps the user's Disable; Mimic copies a picked or random move into the calling slot at that slot's PP, even one the user knows; a two-turn move is recorded on its release | Disable takes the target's last move; Conversion takes a type of the user's own moves and prints "transformed into the <TYPE>-type!"; Transform leaves the stages, gives 7 PP, fails on a transformed target and lifts the user's Disable; Mimic copies the target's last move into its own slot at 5 PP and fails on a known move; the charge turn records | `DisableEffect`, `ConversionEffect`, `TransformEffect`, `MimicEffect` and `AttackAction` ask `DisableTarget`, `ConversionSource`, `ConversionLine`, `TransformCopies`, `TransformedMovePp`, `TransformFailsOnTransformedTarget`, `TransformClearsUsersDisable`, `MimicPickFor`, `MimicCopyPp`, `MimicFailsOnKnownMove`, `MimicWritesInto` and `TwoTurnMoveRecordedOn` (`DisableContractTests`, `ConversionContractTests`, `TransformContractTests`, `MimicContractTests`, `MirrorMoveContractTests`, `timeline.test.ts`) |
| Struggle, Splash and Rest | Struggle takes STAB and the type chart; a player held by a trap gets no "has no moves left!"; Splash prints "No effect!"; Rest heals fully over any status and prints "started sleeping!" | a typeless Struggle that hits a Ghost; a held player still gets the line; "But nothing happened."; Rest heals half, fails on a statused user and prints "went to sleep!" | `DamageCalculator`, `AttackAction`, `Battle`, `SplashEffect` and `RestEffect` ask `StruggleTyping`, `TrapSkipsMoveMenu`, `SplashLine`, `RestHealFraction`, `RestReplacesStatus` and `RestLine` (`StruggleContractTests`, `TypeImmunityContractTests`, `UniqueMoveEffectContractTests`, `RestContractTests`, `timeline.test.ts`); `MoveSelectable` is swapped test-locally (`StruggleContractTests`), since alt battles use Splash as filler |
| Lock-in moves | Rage is forced until its user leaves; a binder repeats its move; every two-turn move charges first; Bide's release skips types and the hit test and fails on nothing stored; a missed rampage turn counts | Rage ends as another action is chosen; a binder chooses its next move; Skull Bash strikes at once; Bide's release meets type immunity and the hit test and an empty one prints no miss (neither real generation: Gen 2 fails it too); a miss ends the rampage into confusion | `LockInMechanics`, `Battle.EndRageUnlessChosen` and `AttackAction` ask `RageLock`, `BindingLocksUser`, `SkipsChargeTurn`, `BideReleaseChecks` and `RampageMissedTurn` (`RageContractTests`, `BindingContractTests`, `TwoTurnMoveContractTests`, `BideContractTests`, `RampageContractTests`) |
| Turn order and turn structure | priority, Speed, coin flip on the selected moves; a switch or item runs before the foe chooses and keeps the slot's order; a replacement enters after the turn; a faint clears the status; a trap counts on the binder's turn; a trainer uses an item in the foe's own slot | a menu turn's slot goes first; the foe chooses first; a replacement enters before the turn-end effects; a faint keeps the status; a trap counts between turns; a trainer uses an item before any move, unless locked in | `Battle` asks `PlayerActsFirst`, `MenuActionTiming`, `ReplacementEntry`, `FaintClearsStatus`, `TrapCountdown` and `TrainerItemTiming` (`PriorityMoveContractTests`, `ResidualOrderTests`, `BattleVoluntarySwitchTests`, `ItemActionBattleTests`, `BattleForcedSwitchTests`, `BattleMenuUnderLockInTests`, `TrainerItemTests`) |
| Level-up moves | a jump of several levels offers only the final level's moves | every crossed level's moves | `Battle` asks `SkippedLevelsTeachMoves`; a run's own `RunRules` switch overrides it to every crossed level's (`LearnsetLevelUpTests`) |
| Residual damage | burn, poison and Leech Seed take 1/16, at least 1; a Leech Seed overkill heals the full tick | burn 1/8, poison 1/10, Leech Seed 1/4, no minimum; an overkill heals only the HP lost | `StatusResolver` asks `BurnDamage`, `PoisonDamage`, `LeechSeedDrain` and `LeechSeedHeal` (`StatusConditionTests`, `StatusConditionIntegrationTests`, `LeechSeedContractTests`) |
| Battle items | HP items and cures take a living member, Revive a fainted one, PP items anyone, boosters the active creature; an Antidote clears Toxic; no item cures confusion; medicine with nothing to do is refused; a PP item overwrites the PP of copied moves; Revive rounds down; a trainer blocks a ball; a trainer's cure keeps the status's stat cut and leaves confusion | PP items and boosters take a living member, the rest anyone; nothing clears Toxic; the cure-all items cure confusion; useless medicine is spent; a PP item leaves copied moves' PP alone; Revive rounds up; a trainer's creature can be caught; a trainer's cure restores the stats and cures confusion | The item effects and the bag view ask `ItemTargetFor`, `CureItemClears`, `CureAllItemCuresConfusion`, `NoEffectMedicineRefused`, `PpItemOverwritesCopiedPp`, `ReviveHp`, `BallRefusalVsTrainer`, `TrainerCureStoredStats` and `TrainerCureAllItemCuresConfusion` (`ItemEffectTests`, `ItemActionBattleTests`, `TrainerItemTests`, `BagViewProjectionTests`, `bag.test.ts`) |
| Who pays PP | the opponent never spends PP, so it Struggles only on a lone disabled move | the opponent pays PP and Struggles once it runs out | `AttackAction` and `TwoTurnMechanic` ask `OpponentPaysPp` (`DamageContractTests`, `StruggleContractTests`, `TwoTurnMoveContractTests`) |
| Damage | the base formula, one ÷4 stat scaling that wraps, resisted hits that round to 0, direct damage that skips immunity, Super Fang at half, level damage, a full one-hit KO, Explosion's faint, a 1 HP drain minimum, Dream Eater on sleepers only, ±6 stages, no hit count on a multi-hit KO | doubled power; repeated ÷4; at least 1 unless immune; every move meets immunity; Super Fang a quarter, double the level, half the HP; the user survives; a quarter drained with no minimum; Dream Eater hits anyone; ±3; the count prints and the sides' lines swap | `DamageCalculator`, `AttackAction`, `BattleBoostItemEffect` and the AI's evaluators ask the members (`DamageCalculationTests`, `MultiHitContractTests`, `MoveEvaluatorTests`, `StatStageMoveContractTests` and the moves' own contract classes) |
| Special stat | combined | split (Sp.Atk/Sp.Def) | `OffensiveStage`/`DefensiveStage` and `CritStat` are actually routed through |
| Type roster | 15 | 17 (adds Dark, Steel) | nothing hardcodes "15 types" |
| Content scope | everything (identity) | only catalog ids ≤ 20 | every catalog read *asks* the scope — invisible under Gen 1's identity |
| Region roster | Kanto | a 2-biome fake region | `Biomes.For` is the only door |
| Theme + menu layout | Gen 1 grammar, 2×2 grid | a distinct token set + list layout *(client-side — the Vitest alt presentation, §7.2)* | the theme is data, not CSS defaults |
| Map | strict grid Town Map over Kanto's authored geometry | a 2-biome fake region with grid coords + one route; an alt map skin (client-side) | geometry rides the profile's roster; the renderer is selected by the registry, not assumed |

**Rules for it, so it can never be mistaken for real work:**
- It lives in `tests/`, never in shippable code, and is **never registered** in the runtime profile registry.
- It is **not Gen 2** and must not be named, documented, or discussed as if it were. It is a probe, not a plan.
- It carries no fidelity claim whatsoever — its values are chosen to be *different*, not to be *correct*.

**Each stage below lands with its leg of this profile.** A stage without one has demonstrated nothing.

---

## 4. Stage 1 — Generation as a run parameter

**Goal:** the profile exists, is chosen at run start, and Gen 1 reproduces today byte-for-byte.

**This is plumbing, not invention** — `Difficulty` (shipped 2026-07-22) already proved this exact rail
end-to-end:

```
StartGameRequest.Generation
  → GameController  (case-insensitive parse, falls back to Gen 1)
  → RegisterSession
  → PendingSession  (record already carries Difficulty; add Generation beside it)
  → AttachConnection
  → GenerationProfile lookup  (mirrors GameSessionManager.RunRulesFor / RunTuningByDifficulty)
  → threaded into EncounterFactory + Battle/Creature construction
```

**Shape:**
- `GenerationProfile` — a record bundling the four seams + the content/region/theme slices added in Stages 2–4.
  Start with just the seams; each later stage adds a property.
- A registry (`ProfileFor(Generation)`), the direct analogue of `RunTuningByDifficulty`.
- **Both the parse and the lookup `internal`**, so tests exercise the real code path rather than a duplicate —
  the gap `requirements-review` caught on `Difficulty` and the reason `ParseDifficulty`/`RunRulesFor` are
  `internal` today.

### 4.1 Where the seams enter (surveyed 2026-07-29 · **all four threaded as of Stage 1b**)

The survey below is kept as the historical record of *what was wrong*, because the pre-Stage-1 column is the
evidence for why the feature was needed — every one of these was Gen 1 by construction, and none of them would
have failed a test. All four are now read from the run's profile.

| Seam | Where it entered **before** Stage 1 | Now |
|:--|:--|:--|
| `ITypeChart` | `GameSessionManager.cs` — `Gen1TypeChart.Instance` passed positionally into the `RunDirector` | ✅ read from the profile (Stage 1a) |
| `IEvolutionRules` | `EncounterFactory` — `Gen1EvolutionRules.Instance` hardcoded in `ResolvePlayerEvolutionAsync` | ✅ read from the profile (Stage 1a); Stage 1b then widened that method to take the **whole profile**, so the generation used to query edges can't disagree with the rules used to judge them |
| `IStatCalculator` | `EncounterFactory.BuildCreature` — `new Gen1StatCalculator(rng)`, **seeded per creature** so a fixed seed reproduces DVs. (`Creature.StatCalculator`'s property default is only the unseeded fallback.) | ✅ `profile.BuildStatCalculator(rng)` (Stage 1b) — the profile exposes a **factory**, not a singleton, precisely so it can be seeded per run |
| `IBattleRules` | **nowhere in the web layer** — never passed at all; `Battle` fell back to `Gen1BattleRules.Instance` internally. The sharpest case: dropping the thread again would leave the whole suite green | ✅ `BuildRunOptions` sets `Rules = profile.BuildBattleRules(session.Rng)` — a **factory**, like `BuildStatCalculator`, so the rules' own rolls (damage variance, multi-hit count, sleep/confusion/binding/rampage/Disable/Bide turns) draw from the run seed and share one stream with the action's draws (2026-10-11; it was `profile.BattleRules`, the `Random.Shared`-backed singleton, from Stage 1a). `profile.BattleRules` remains for draw-free reads (`EstimateRange`) |

**A fifth site, found during Stage 1a:** `EncounterFactory.ActiveGeneration = 1` — a hardcoded `private const int`
driving **six** learnset/evolution DB queries, plus a duplicate `PlayerOverviewDto.ActiveGeneration = 1`. Not a
seam, but a **second source of truth for the generation**, and the most concrete "Gen 1 by assumption" in the
repo. Folded into Stage 1b (see §4.5) — both consts are **deleted** as of Stage 1b (2026-07-29); the queries now
filter on `(int)profile.Generation` and `PlayerOverviewDto.From` stamped the run's real generation (the field was
removed 2026-10-31: it had no client reader).

**A sixth site, closed by Stage 2b (2026-07-30):** the species / `PokemonGameAvailability` pool behind the
wild-encounter selector and the biome map was *not* generation-filtered — `ComputePlayableBiomesAsync` and
`CreateEnemyAsync` drew from the whole dex. That was never an oversight of Stage 1b (which scoped only the
learnset/evolution reads) nor of Stage 2a (the type roster); it was Stage 2b's content-scope work, and every
catalog read on the run path now goes through `profile.ContentScope` (§5(b)). The one species read still
unscoped at the time was `SpeciesController.GetAll`, the pre-run starter picker — handed to Stage 3, which is
where a generation first exists to ask. **✅ Closed by Stage 3 (2026-07-31)** — see §6.

### 4.5 Stage 1 is split — 1a (shipped) and 1b

**1a** did the axis and the `GameSessionManager` composition point: the profile type, registry, run-parameter
threading, and explicit reads of `TypeChart` / `BattleRules` / `EvolutionRules` / the AI.

**1b** ✅ **DONE (2026-07-29)** — `EncounterFactory`'s `IStatCalculator` thread *and* the `ActiveGeneration`
constant. Kept together because they were one coherent chunk in one file (every `BuildCreature` caller sat
directly beside an `ActiveGeneration` query), and split from 1a because it was ~39 call sites across 5 test
files, which would have buried 1a's architecture in mechanical churn. `ResolvePlayerEvolutionAsync` was widened
to take the whole `GenerationProfile` rather than a bare `IEvolutionRules` in the same pass, so the generation
used to query evolution edges and the rules used to judge them can never disagree. Falsification leg:
`TestAltProfile.BuildStatCalculator` now returns an `AltStatCalculator` stamping a sentinel DV of 99 on every
stat (previously it returned a plain `Gen1StatCalculator`, which made it useless as a probe). Full write-up →
`TODO_ARCHIVE.md` → *TODO.md rehaul* (the Generation Profile block), Stage 1b.

> **The parameters 1b adds must be `required`, never defaulted.** A `GenerationProfile? profile = null` with a
> `?? Gen1Profile.Instance` fallback would reintroduce §4.2's hazard at the very layer the feature is trying to
> close it — and would do so while looking like the existing house style.

### 4.2 ⚠️ The central hazard: the null-coalescing default hides a missed thread

`GENERATION_SEAMS.md §4.3` celebrates `rules ?? Gen1BattleRules.Instance` as "zero ceremony for the common
path" — and it is, **while Gen 1 is the only generation**. The moment a second profile exists, that same default
becomes the feature's sharpest failure mode:

> **A path that forgets to thread the profile does not crash, and does not fail a test. It silently runs Gen 1.**

There are **nine** such `?? Gen1*.Instance` fallbacks across `AttackAction`, `Battle`, `DamageCalculator`,
`StatusResolver` and `BattleRunEvent`, plus the `Creature.StatCalculator` property default. Each is an
independent opportunity for a future generation to be quietly half-applied — and every existing test stays green,
because Gen 1 *is* the expected value today.

**This is §5.0.1's lesson at architecture scale**, and it is the concrete reason `TestAltProfile` (§3) is
ship-blocking rather than nice-to-have: an alternate profile is the *only* thing that can observe a silent
fallback, because it is the only context where "we got Gen 1" is a wrong answer.

**Do not "fix" this by deleting the defaults.** They carry the library's test ergonomics and every direct `Battle`
caller. The fix is that the **web composition root passes all four explicitly**, and the harness proves it did.

### 4.3 A fifth candidate to decide on — the AI

`GameSessionManager.cs:168` builds `new AiBattleInput(new Gen1TrainerAi(rng: session.Rng))`. It is
**generation-named but is not one of the four seams**. Stage 1 should make an explicit call: either put the AI on
the profile too, or record that AI behaviour is deliberately gen-invariant in this roguelite. Left undecided it
becomes exactly the kind of implicit Gen 1 assumption this whole feature exists to remove.

### 4.4 Acceptance and tests

**Acceptance:** a Gen 1 run is **byte-for-byte identical** to today — verified the way `DifficultyTests` verified
the Normal preset was a true no-op (that test compared the preset's values field-by-field against the old
hardcoded ones; do the same for the profile).

**Falsification leg:** a test asserting `TestAltProfile` produces different battle math through the *same*
`RunDirector`/`Battle` construction path, with no engine change — which is simultaneously the regression test for
§4.2's silent-fallback hazard.

---

## 5. Stage 2 — content scope

**Goal:** establish *where* content filtering is asked for, so a later generation has a socket. Mostly stubs.

**Two halves, deliberately split:**

**(a) The type roster — real work, do it now.** ✅ **DONE (2026-07-30, Stage 2a).** `DamageType` holds all 18
types and stays gen-blind (correct — the enum is a vocabulary, not a claim). What was missing is a statement of
**which types exist in this generation**. Gen 1 = the 15. This matters concretely: `ENCOUNTER_DESIGN.md §2.3`'s
Kanto roster is sized so that **all 15 Gen 1 types are homed**, an invariant a 17-type generation would
re-derive.

**As built:** `GenerationProfile.TypeRoster` (`required IReadOnlySet<DamageType>`, a set because it answers a
membership question); `Gen1Profile` supplies the 15 in `DamageType` declaration order, so a reader diffing it
against the enum sees exactly three members missing. `Gen1Profile.Gen1Types` is an **expression-bodied property,
not a `static readonly` field**: static field initializers run in textual order, so a roster field declared below
`Instance` would be null when `Instance`'s initializer reads it. The build would catch that (CS8601 under
`TreatWarningsAsErrors`), but the property removes the trap for an author copying the file as a template;
`{ get; } = …` would not, since an auto-property initializer compiles to the same order-dependent field.
The consumer is the region-content invariant, now production code: **`Biomes.UnhomedTypes(region, roster)`**
(plus `Biomes.HomedTypes(region)`), which takes the roster as an **argument** rather than assuming 15 — that
parameter *is* the upward compatibility, since a later generation must re-derive the check, not inherit Gen 1's
answer. *(As-built note: Stage 3 (2026-07-31) re-signatured both from `Region` to a biome-roster parameter —
`UnhomedTypes(biomes, roster)` / `HomedTypes(biomes)` — so the check runs against the profile's `BiomeRoster`;
see §6.)* `BiomeTests`' own hardcoded 15-type array is **deleted**; it now reads `Gen1Profile.Instance.TypeRoster`.
That array was a second source of truth for the roster, the same species of hazard Stage 1b removed when it
deleted `EncounterFactory.ActiveGeneration`.

> **What deliberately did NOT change: the client's three per-type tables — and only one of them is a vocabulary.**
> An earlier draft of this note claimed they all "keep every type"; `requirements-review` found that false, and it
> is corrected here rather than quietly deleted, because the wrong version is the interesting part.
>
> | Table | Keys | What it actually is |
> |:--|:--|:--|
> | `components/TypeBadge.tsx` — `TYPE_COLORS` | **18** + grey fallback | a genuine vocabulary, gen-blind like `DamageType` |
> | `battle/bossTrainer.ts` — `NAMES_BY_TYPE` (on the server since 2027-01-01, `Gen1Trainers`) | **15** + `GENERIC` fallback | a second copy of "Gen 1's roster" |
> | `pages/mapGlyphs.tsx` — `TYPE_ICON` | **15** + `t-Normal` fallback | a third copy, and it says so: *"all 15 Gen 1 types"* |
>
> So two of the three are exactly the second-source-of-truth hazard Stage 2a deleted from `BiomeTests` — still
> standing, on the client. (The repo already half-knew: `bossTrainer.test.ts` carries a `// no Gen-1 Steel pool`
> comment.) They are **not** harmless-by-nature; they are harmless-for-now because each falls back gracefully, so
> an unknown type degrades to a generic name / the Normal glyph rather than breaking.
>
> **Handed to Stage 4, deliberately, not waived (user's call, 2026-07-30).** Wiring them to the roster requires
> the client to *have* the roster, and the mechanism for that — the client learning the run's generation over
> route state **plus** a server echo — is precisely what §7.2 (sub-stage 4a) builds. Doing it here would
> duplicate that channel before it exists. **§7.2 names both tables as 4a's wiring work**, so this is a tracked
> handoff, not an archaeology dig.
>
> **✅ Closed by Stage 4a (2026-07-31)** — both tables are now measured against the profile's roster over the
> server echo; see §7.2.

**Honest scope note:** nothing in the *runtime* decides anything from the roster yet — the wild-encounter pool
and the biome map are gated on content, which is (b) and Stage 3. Stage 2a makes the roster a stated fact with a
checked invariant and a substitutable value; it does not claim more.

**(b) Species / move / item filtering — documented no-op stubs.** ✅ **DONE (2026-07-30, Stage 2b).** Per
`GENERATION_SEAMS.md §5.0`:

> *"If 'yes' but you're not building Gen 2 yet: still add the seam member, implement the Gen 1 value, and — when
> the data layout is what differs — make the Gen 1 implementation a documented stub that shows the generic
> shape."*

**As built:** `IContentScope` — three accessors (`Species`, `Moves`, `Items`), each `IQueryable<T> → IQueryable<T>`
— on the profile as `GenerationProfile.ContentScope`. `Gen1ContentScope` is the documented stub: every accessor
returns its query untouched, which is correct only because the three catalogs hold Gen 1 rows alone. It becomes
**wrong** the day a second generation's rows are imported, and this class is the one place the fix goes, since
every consumer asks the scope rather than the table. **The fix:** a `GenerationIntroduced` column on
`PokemonSpecies`, `Attack` and `Item`, and each accessor becomes `all.Where(x => x.GenerationIntroduced <= 1)`
(`<=`, not `==`: a generation inherits everything before it), translated to SQL because the seam passes the query
along. **The premise is enforced, not assumed:** `ItemImportTests.Gen1Roster_ExcludesOutOfScopeItems` pins later
generations' items out of the roster; adding another generation's row "as scaffolding" is what breaks the stub
(`DATA_IMPORT.md` §4.5). The identity is still load-bearing: it makes every call
site *ask*, and §3's second scope proves each site reaches it. The actual
`GenerationIntroduced` columns and filtered queries are **importer/schema work** and stay in `TODO.md`
§4.4, explicitly sequenced after this.

**`IQueryable`, not a predicate — the choice that makes the stub more than a gesture.** A
`Func<PokemonSpecies, bool>` would materialise the whole table before filtering and would have to be re-plumbed
when the real filter lands. Composing onto the query means the eventual `Where` is translated to SQL by EF and
the out-of-scope rows are never read. So the seam is already the right *shape*; only the implementation is
outstanding.

**All eight catalog reads in `EncounterFactory` go through it** — the starter lookup, the run's move pool, the
run's item catalog, the biome map's species pool, the wild-encounter pool, the draft's fought pool, the
boss-catch lookup and the evolved-form lookup. The rule enforced is *"no unscoped catalog read in this file"*,
including the one read (the evolved form) where the scope is arguably redundant because the evolution edges are
already generation-filtered: a rule a reviewer can check at a glance beats a judgement call that must be re-made
per site, and the redundancy costs nothing.

**The stub's premise is that the catalogs hold one generation's content**, with no second filter elsewhere. On
2026-07-30 a name-matched hold-out for Max Revive in `RewardCalculator.UsableItems` was deleted for that reason, so
reward eligibility is categorical (user ruling). Max Revive was dropped from the roster with it, on our docs' wrong claim
that it is a Gen 2 item, and came back on 2026-12-14 (`DATA_IMPORT.md` §4.5). The rule still holds: **the scaffolding a
future generation needs is the schema (`TODO.md` §4.4), not a stray row**, because a row that cannot say which generation
it belongs to is indistinguishable from Gen 1 content to every consumer.

**What the scope deliberately does not cover, and why that is not an omission:** learnsets and evolution edges
carry an explicit `Generation` column and Stage 1b already filters their six queries on it — they solved the
problem this seam is a placeholder for. `PokemonGameAvailability` is keyed by species id and only ever
intersected with the already-scoped species pool.

**One consequence worth naming:** `ComputePlayableBiomesAsync` was explicitly *not* generation-scoped before
(its own doc comment said so), and now is — so a generation gets **the biomes its own content can fill**, since
a biome with no on-theme species in scope is not playable. That connects Stage 2a's roster invariant to a real
runtime decision for the first time.

> **Why stubs rather than nothing:** the alternative is that a future gen has to find every unfiltered
> `ToListAsync()` by archaeology. `GENERATION_SEAMS.md` calls this "cheap now and removes a future archaeology
> dig" — that judgement is already repo policy, not a new claim.

> **Handed to Stage 3, not waived: `SpeciesController.GetAll`.** The starter picker serves the whole dex,
> unscoped, and is the one species read on no run path at all — it answers *before* a run exists, so there is no
> profile to ask. Scoping it needs the generation to be known at pick time, which is exactly what Stage 3's
> server-authoritative starter roster establishes. Tracked in §6 rather than left for archaeology.
> **✅ Closed by Stage 3 (2026-07-31)** — the request names the generation; see §6.

**Falsification leg:** ✅ shipped with 2a. `TestAltProfile.TypeRoster` is Gen 1's 15 **plus Dark and Steel** —
built by adding to Gen 1's set rather than re-listing 17 by hand, so the two rosters can't drift into an
accidental difference unrelated to the probe. Kanto homes neither extra, so
`BiomeTests.UnhomedTypes_IsMeasuredAgainstTheProfilesRoster_NotAFixedGen1List` asserts exactly `[Steel, Dark]`
comes back. **Verified by sabotage:** re-hardcoding Gen 1's roster inside `UnhomedTypes` fails that one test
while all 25 other biome tests — `Kanto_HomesEveryGen1Type` included — stay green, which is the concrete
demonstration that the Gen 1 case alone could never have caught it.

**Falsification leg (b):** `TestAltProfile.ContentScope` admits only catalog ids ≤ 20 — species, moves and items
alike. An id ceiling is nothing like a real generation's rule, which is the point: it cannot be mistaken for the
`GenerationIntroduced` filter, while sharing its shape (a `Where` composed onto the query). **One probe per
catalog read, not per method**, because Gen 1's scope is an *identity function* — a site that skipped it
entirely behaves identically to one that uses it, so only a site-by-site probe can tell them apart. Each probe
carries its own Gen 1 control, so none can pass by the read being broken for everyone.

**Verified by sabotage, twice.** Reverting all eight sites to unscoped queries fails **exactly** the eight new
probes while all eight Stage 1b probes stay green. Then reverting *only* `ComputePlayableBiomesAsync` fails
**exactly one** test — proving the biome probe pins its own read rather than riding on the starter-species probe
that shares its entry point.

Two call sites needed a sharper instrument than the ceiling, and the reason is recorded because it is easy to
re-derive wrongly: **the biome map** (ids 1–20 still cover enough Kanto themes to leave more than
`RunBiomeMapSize` biomes playable, so the map comes back capped either way — measured, not assumed; narrowing to
the first five species leaves seven) and **the evolved form** (every Gen 1 evolution line starting under id 20
also ends under it). Both use a small predicate scope defined in the test file. A third interaction is worth
knowing about for the next stage: adding the scope to `TestAltProfile` **broke a Stage 1b probe**, which caught
a boss species (Gyarados, 130) that the new scope filters out — the probe was fixed to use an in-scope species,
since the stat seam is what it tests. Expect each future slice to have this effect on the existing probes.

---

## 6. Stage 3 — region, biomes, starters ✅ DONE (2026-07-31)

**Goal:** the region and starter set come from the profile.

**Smaller than it looks** — the socket already existed. `creaturegame/Creatures/Biome.cs` has a `Region` enum, a
`BiomeDefinition` record, and **`Biomes.For(Region)`**. `ENCOUNTER_DESIGN.md §1` anticipated exactly this:

> *"a new region is largely a new biome set, not new loop code."*

**As built — the region half.** Two slices, not one: `GenerationProfile.Region` (**identity/presentation only,
never branched on** — the `Generation` sibling, kept for logging and §7.2's client echo) and
`GenerationProfile.BiomeRoster` (the consumed content — `Gen1Profile` reads it through `Biomes.For(Region.Kanto)`,
which **stays the only door** to the authored registry). The plan's literal text named only `Region`; the second
slice was escalated by `requirements-review` and **ratified by the user (2026-07-31) as the pattern for future
region-bearing slices: one identity enum + one falsifiable content list.** **The roster is the falsifiable slice, and that is why it
exists:** the `Region` enum has a single member, so a profile carrying only the enum could never be told apart
from a hardcoded Kanto — only a substituted biome *list* can observe the thread. The pair can't drift: a
`GenerationProfileTests` coherence pin asserts every rostered biome carries the profile's region.
`Biomes.HomedTypes`/`UnhomedTypes`/`Playable` were re-signatured from `Region` to a biome-roster parameter — a
low-blast-radius change, though not uniformly so: `HomedTypes`/`UnhomedTypes`' callers were one-day-old test code
(Stage 2a), while `Playable`'s sole caller is the month-old production `ComputePlayableBiomesAsync`, updated in
the same diff — so the §5(a) coverage invariant and the playability filter run against
whatever roster a profile supplies; `EncounterFactory.ComputePlayableBiomesAsync` now reads `profile.BiomeRoster`,
deleting the repo's **last hardcoded `Region.Kanto` outside the authored registry** — the biome-layer sibling of
Stage 1b's `ActiveGeneration` deletion.

**As built — the starter half, and a premise correction.** This section previously claimed the starter roster was
*"hardcoded client-side in `StarterSelection.tsx`"* — **that was stale**: the picker has always fetched the full
dex from `/api/species` (the Stage 2b handoff below) and any species is pickable, which is the roguelite's
deliberate design and is unchanged. What "server-authoritative starter roster" concretely meant, therefore, was
scoping that endpoint: `SpeciesController.GetAll` now takes `?generation=`, parses it with **the same boundary
contract as game start** (`GameController.ParseGeneration` — missing/unrecognised ⇒ Gen 1, so a stale client
keeps seeing today's dex), resolves the profile, and serves its `ContentScope`-scoped dex through a named
`SpeciesSummaryDto` (wire-verified live: byte-identical camelCase JSON, 151 rows, `?generation=one` parses).
**There is no curated per-gen starter subset** — the starter roster *is* the generation's species scope; a
curated trio would be a new design decision, not part of this stage. The wrong premise is kept visible here
(same policy as §5(a)'s corrected claim) rather than silently rewritten. **Ratified by the user (2026-07-31,
via `requirements-review` escalation):** "starter roster" means the whole dex scoped per generation — the
roguelite's any-species-pickable design stands, and no curated-starters feature is planned; if one is ever
wanted it is a new TODO item, not a reopening of this stage.
That item came on 2026-12-27: the Story mode offers a trio, and the any-species pick stays as Sandbox (`TODO.md` §4.8).

> **The Stage 2b handoff is closed.** `SpeciesController.GetAll` was the one species read on no run path — it
> answers *before* a run exists, so there was no profile to ask. The request naming the generation is what
> resolves that structural gap, and the run-start starter lookup (already scoped since 2b) stays the enforcing
> validator of the eventual pick.

**Backend-only, as designed.** Zero importer/DB change; the client is untouched — it sends no `generation` yet
because no picker UI exists until Stage 4 (§7.2–7.3), and the fallback contract makes that a Gen 1 no-op.

**Falsification legs (verified by sabotage, twice):** `TestAltProfile.BiomeRoster` is a connected two-biome fake
region, its themes chosen from the probe's own constraints (fillable by wild-available species with ids ≤ 20, so
the alt content scope can't starve the map for an unrelated reason) — and deliberately **thinner than
`RunBiomeMapSize`**, so the run-map probe simultaneously pins the watch note below. Re-hardcoding Kanto inside
`ComputePlayableBiomesAsync` fails exactly the new run-map probe while the 43 other biome/profile tests stay
green; unscoping the dex read fails exactly the `DexFor` probe. Rider cleanups shipped alongside (the learnset
query dedup, the `Registered` allocation) are archived in `TODO_ARCHIVE.md` → *Tech-Debt cleanups*.

**Watch (now pinned, not aspirational):** `Biomes.Playable` / `RandomConnectedMap` keep working off whatever
roster the profile supplies — a connected roster below the map cap yields itself as the whole run map
(`RandomConnectedMap` returns everything when the count exceeds the pool), asserted by the two-biome probe. A
disconnected roster below the cap yields the seed biome's component instead, so the layout never receives an island
pair (§7.6 V11 F1, `BiomeTests`).

---

## 7. Stage 4 — presentation: per-generation UI + the Town Map (design v2, 2026-07-31)

> `/plan` v2 — decisions 5–9 above. **Supersedes the v1 sketch (2026-07-29)**, which scoped this as a one-shot
> "Gen 1 grammar" restyle plus a whole-menu-surface redesign executed in a single pass. What v2 changes: the
> per-surface designs are **not** settled here — they are settled jointly, one surface at a time (decision 8) —
> and the region map redesign (the grid Town Map, decision 9) joins the stage. What v2 keeps: the theme-token
> mechanism, the generation channel, the 2×2 battle command grid (decision 6), and the boundary rule.

This is the largest new surface and the only stage with no existing precedent in the repo. It is built as
**three infrastructure sub-stages (4a–4c) plus an open-ended, jointly-iterated surface catalog (4d+)** — each
sub-stage independently shippable and separately greenlit.

### 7.1 The shape — bones invariant, per-gen adaptation, jointly iterated

Decision 7 refines §2.3 rather than replacing it. Three tiers:

| Tier | Rule | Example |
|:--|:--|:--|
| **Run layer** (choices, nodes, verbs, prompts) | invariant across generations — §2.3 unchanged | no gen gains a `RUN` verb or loses the Shop node |
| **Surface bones** (what a screen is for, its general usability) | invariant — every gen has a battle menu, a bag view, a party view, a map | the bag lists items and uses one; that never varies |
| **Surface idiom** (layout, chrome, and *surface-level functionality*) | **per-gen**, one ratified decision per surface per generation | Gen 1's battle menu is a 2×2 grid; a later gen's may differ |

"Surface-level functionality may vary" (decision 7) is deliberately narrow: it admits things like a
generation's overview screen exposing an extra per-gen stat panel — it does **not** admit new run
possibilities. When a surface iteration proposes a functionality difference, that proposal is escalated in the
joint mini-plan, never assumed. Every modal stays `'blocking'` by construction (each parks a server-side
await — see `TODO.md` §9, and the `<Modal>` refactor in `TODO_ARCHIVE.md`); a redesign may restyle and re-lay-out them but
must not make one dismissable. Escape on the seven prompts that have a negative answer is an answer (Gen 1's B, sent
once), not a dismissal, and a redesign keeps it that way.

### 7.2 Sub-stage 4a — the generation channel + the client presentation registry ✅ DONE (2026-07-31)

> **As built:** the echo carrier is a new session-layer event, **`RunPresentationRevealed(Generation,
> TypeRoster, TrainerName)`** (the name since 2027-01-01) — emitted on *every* hub attach (first connect, ahead of the run task's events, and the
> reconnect rebind branch), built by the pure `GameSessionManager.BuildPresentationEvent`. The client
> half is `src/generations/presentation.ts` (registry + `applyGenerationTheme` + the roster-coverage check);
> the two 15-type tables are re-framed as asset inventories measured against the delivered roster
> (`hasTypeIcon`; the boss names' `hasBossNamePool` went with their move to `GenerationProfile.Trainers`, 2027-01-01). Falsification legs shipped server-side (TestAltProfile's 17-type roster
> through `BuildPresentationEvent`) and client-side (alt-registry + alt-roster Vitest probes). Verified live
> over the hub on both attach paths. Full record → `TODO_ARCHIVE.md` → *TODO.md rehaul* (the Generation Profile block), Stage 4a.

The infrastructure everything else stands on. **Where the client learns the generation — two paths, and it
needs both:**
- **Immediate:** the client picked it, so it rides the route state —
  `utils/startRun.ts` returns `{ species, gameId, level, generation, mode }` for `nav('/battle', …)`.
- **Authoritative:** the server must also echo it, or a **reconnect** re-mounts `BattleScreen` with no route
  state and the theme silently reverts. This repo has been bitten by exactly this class of bug before — see the
  Settings-modal trap in `TODO.md` (a page nav tore down the live SignalR connection). Treat the server echo as
  required, not optional. *(Concrete carrier is a 4a implementation decision: candidates are a field on an
  existing at-attach event or a small run-presentation event emitted on attach/re-attach, with the REST
  fallback: `PlayerOverviewDto` stamped the run's generation from Stage 1b until the field was removed 2026-10-31
  as unread, so a REST carrier would need a new field or endpoint. Whichever
  carrier, it takes the standard emitter projection + field-guard treatment.)*

**The echo's payload is the generation id plus the profile's type roster.** The roster half closes the Stage 2a
handoff: `battle/bossTrainer.ts`'s `NAMES_BY_TYPE` and `pages/mapGlyphs.tsx`'s `TYPE_ICON` each independently
encode "the 15" (see §5(a)'s survey), the same second-source-of-truth hazard Stage 2a removed from `BiomeTests`.
**4a wires both to the delivered roster.** *(The boss names left the client on 2027-01-01 for `GenerationProfile.Trainers`; only `TYPE_ICON` is still
checked there.)* Both currently degrade gracefully (a generic name / the `t-Normal`
glyph), so this is a consistency fix, not a bug fix. `TypeBadge.tsx` (18 colours) is a real vocabulary and
stays gen-blind.

**The client presentation registry** — the client-side analogue of `GenerationProfiles`: a `src/generations/`
module mapping generation id → a `GenerationPresentation` (theme selector, the level-up box's stat rows
(`levelUpRows`), CHECK POKEMON's pages and stat rows (`statusScreen`), the professor's Story lines and their pictures (`professor`, with one offer line per starter), the trainers' names, pictures and lines (`trainers`), the battle log's wording for the foe's name (`foeName`), menu-layout descriptors as the surface catalog grows, map presentation per §7.4). The document root carries `data-generation`; CSS override
blocks key off it. Components read the registry, never a hardcoded default.

**Falsification leg (client-side):** `TestAltProfile` is C#-side and cannot probe the client, so 4a lands its
analogue in Vitest — a test-only alt `GenerationPresentation` proving the theme attribute, the roster-driven
tables, and (later) the menu descriptors are read from the registry, not baked in. Same rules as §3: never
shipped, never named as a real generation.

### 7.3 Sub-stage 4b — the Gen 1 skin: grammar, not palette

The hook already exists: `src/index.css` declares a full design-token block under `:root` (`--clr-*`, `--font`,
`--fs-*`, `--sp-*`, `--border-w`, `--radius`). Every screen reads them. Note `--radius: 0px` is already
commented *"square = classic pixel-game feel"* — the intent is there; the palette is not.

**Approach:** keep `:root` as the shared *structural* token set; add a per-generation override block selected by
4a's `data-generation` attribute. Gen 1 supplies: hard 2px borders, square corners, blocky menu boxes, the
classic HUD arrangement, and a palette that evokes RBY without collapsing to four greens.

**Explicitly preserved** (this is why decision 5 rejected authentic DMG):
- **Per-type badge colours** (`TypeBadge.css`) — they carry real information.
- **The contrast tuning** in `index.css` — the comments record deliberate legibility work
  (*"brightened for small-stat legibility"*, *"nudged up from #555 for contrast"*). Do not regress it.

**Theming the picker itself:** the generation is chosen *on* `StarterSelection`, so that screen cannot already
be themed by the choice. Boot in the default profile's theme and let the picker **live-preview** on change —
near-free with CSS custom properties, and it makes the choice legible before committing.

> ⚠️ **This is a visible change to the game people already play**, not a no-op behind a flag. The current look is
> modern dark-blue/red; after this it reads as Gen 1. That is the intent, but it should surprise nobody.

**Ratified with the user (2026-08-03) — the token recipe, "Kanto Sage."** Sketched and iterated as an interactive
mockup (three palettes × two frame styles × two cursor styles × four outer-tone variants, reskinning five real
HUD chunks live — nameplates/HP/XP bars, the dialogue box, the 2×2 command grid, move-select) rather than
described in prose, per decision 8's "not precise enough in a short explainer" call. This closed the *ratify*
step of decision 8's sketch → ratify → build → gates sequence.

**Built (2026-08-04).** The `[data-generation="gen1"]` token override block ships in two parts, both verified
live end-to-end (Puppeteer through Title → StarterSelection → route choice → battle → CHECK POKEMON →
Settings, resting *and* invert-block hover/focus states):
- The five HUD chunks the mockup itself covered — nameplates, HP/XP bars, the battle log (double-line
  dialogue-box chrome), the 2×2 command grid, and move-select.
- Extended the same day, per the user's direction to apply the scheme to every "basic view/frame" rather than
  just the battle HUD: Title Screen, StarterSelection, Settings (screen + in-battle modal + panel), CHECK
  POKEMON, and the route-choice modal's outer frame (background/border/chrome — "biome select").

Both parts use explicit per-selector overrides, not a blanket redefinition of the shared `--clr-*` tokens —
those tokens are also read by the surfaces still deliberately dark (below), and a global flip either leaks
into those or collides two now-identical tokens into invisible hover text (caught and fixed twice: `.btn`/
`.btn-new-game`'s hover state, and two inherited-near-white-text bugs in CHECK POKEMON). The fix pattern used
throughout: give each new root surface its own `color: ink`, so anything not individually patched still
inherits correctly instead of silently keeping the old default.

**Deliberately still dark** — each its own future catalog turn (§7.5), not a gap in this pass: BAG's item
list, the run map's own node/territory/edge content and the full-screen pinned map, reward/shop/acquire/
recovery/battle-end modals' literal thematic accent colours (tuned against the old dark background — a
partial flip to a light box would have broken their contrast), the party strip, drop-toasts, the node ladder.
(BAG's item list was skinned 2026-08-23, the node ladder 2026-10-01, the party strip 2026-12-26 and the loot popup
2026-12-27; §7.5 has the current surface list.)

**Follow-up same day: the battlefield backdrop.** `.battle-field`'s deep-navy/forest-green gradient (the
Phaser canvas's backdrop, behind the creature sprites) was tuned against the old dark HUD and, once the
surrounding chrome went ink-on-fog, read as the one leftover saturated surface fighting the sprites for
attention instead of the sprites being the picture's colour. Muted to pale sky/ground tones from the same
Fog family — sprite art (already one of the four budgeted colours) is now the thing that visibly pops.

The picker-live-preview line below is moot until a second generation is registered — there's nothing to
preview *between* yet.

*What carries over unchanged* (confirmed already true of today's tokens, not a new decision): `--font` is already
monospace (`'JetBrains Mono', 'Courier New', Courier, monospace`), `--radius` is already `0px`, `--border-w` is
already `2px`. The gap was never "not blocky enough" — it was palette, border *boldness*, window chrome, and the
selection convention.

**A strict colour budget, not a repaint.** Every frame, label, and button surface is ink-on-neutral; colour is
spent on exactly four things and nothing else:
- **HP bar — red** `#D6362B`.
- **XP bar — blue** `#2F63AF`.
- **Type badges** — unchanged (`TypeBadge.tsx`'s existing 18-colour map; decision 5's preservation rule, confirmed
  still correct). **Darkened for contrast (2026-10-18):** 13 badges had white labels under WCAG AA's 4.5:1 (Ice
  1.85). Each was darkened in OKLCH (same hue, lower lightness, chroma trimmed to stay in sRGB) to about 4.6:1;
  Electric keeps its dark `#333` label instead, since yellow dark enough for white text turns olive. Ground and
  Psychic go further (about 6.2:1) because at equal lightness Ground matched Fire and Psychic crowded Fighting.
  `TypeBadge.test.ts` holds every pair at ≥ 4.5:1. `typeColor()` consumers (map glyphs, chips) darken with them.
- **Sprite art** — the Phaser canvas creature itself; out of `index.css`'s scope but named here as one of the
  budget's four sources, not an oversight. Story's three Poké Balls count here: our own red pixel drawing (Mo, 2026-12-28).
- *(Battle-log emphasis — e.g. "It's super effective!" — already has its own treatment in the running app; out of
  scope for this token set, not a gap.)* Since 2026-12-27 the Gen 1 skin sets its own log colours (§7.5, item 3).

**The neutrals:**
| Token | Value | Role |
|:--|:--|:--|
| Ink | `#15130F` | borders, text — near-black, warm-tinted, not pure `#000` |
| Box fill | `#E8E4D6` | interior of every boxed surface (nameplate, dialogue, menu button, move row) — darkened from pure `#FFFFFF` (2026-08-22, user's call: the stark white nameplate box clashed against the saturated HP-bar colours sitting right next to it in battle) |
| Outer field | `#C9D0C5` ("Fog") | the field behind the boxes — a muted sage-grey, picked over three alternatives (Stone `#D2CEC3`, Slate `#C7CBD2`, Ash `#B6B9BD`) specifically to keep the "Kanto Sage" identity without reading as tan/khaki (the first pass's `#DED8BC` — user's call, 2026-08-03: *"not a big fan of the tan"*) |
| Dim text | `#57503F` | secondary labels — bar numbers, PP counts |

**Window chrome — double-line frame.** The RBY dialogue-box idiom: an outer `2px solid` ink border, a `3px`
inset ring of the fill colour, then a further `5px` inset ink ring — reads as a proper double frame rather than
a single hairline. Applies to the outer screen shell and the dialogue/log box; command-grid buttons and move
rows stay a plain single border, matching the real RBY split between the main window/textbox frame
and simpler menu-cell borders.

**Shared panel style (2026-12-27, Mo).** CHECK POKEMON's look is the reference for every screen. `src/components/ui.css` holds it:
`.ui-panel` (bold text, dim small print), `.ui-title`, `.ui-field` (label left, value right), `.ui-lined`, `.ui-boxed` and
`.ui-btn`. Its `--ui-*` colours come from the active theme, so another generation only sets those four.
- Buttons are flat paper with a 2px ink border, bold text without wide letter spacing, square corners, and turn solid ink on
  hover or focus. The older button classes take the look in the same file and keep their sizes.
- BAG rows, party cards, reward cards, the release picker and the shop's buttons (`.bag-item`, `.lead-card`, `.reward-card`,
  `.acquire-swap-btn`, `.shop-*-btn`) take the same look. Nameplates, party chips, the loot popup and the
  BAG's money box have the same 2px border. The current lead's inner ring stays, because a solid fill means hover.
- The title, starter-select and Settings buttons and the starter cards (`.btn-new-game`, `.btn-continue`, `.species-card`,
  `.difficulty-btn`, `.settings-modal-close-btn`) take it too. CONTINUE lost its solid fill, because fill means hover or
  selected. The chosen starter keeps an inner ring; the chosen difficulty is solid ink, like CHECK POKEMON's page tabs.
- The title and Settings pages have no grid lines. The Settings popup keeps its thin border.
- The command menu and the SWITCH cards take width from the log on phones, as FIGHT does, so nothing is cut at 390px.
- The map's MAP and × buttons (`.map-toggle-btn`, `.encounter-map-close`) take it too, and the peek, path tiles and pinned
  map's inner lines are 2px. The path's node kinds are ink only (2026-10-01): glyph and label already carry the kind, so
  Boss red and Poké Center pink are dropped. The current node is an invert block with the ◄ marker. Completed nodes use
  the dim ink instead of opacity, which had put their text under 4.5:1.
- The peek is capped to the battlefield's height, and at 760px high and below its rows are compact: the start of the path is
  the bottom row, which the battle panel used to hide at 900x600.
- The route prompt keeps its own size and scrolling in `BattleScreen.css` and copies `ModalFrame.css`'s frame and text.
- The dot texture (`--ks-grain`, 2026-08-05) stays on the map's terrain only; `ui.test.ts` pins it.
- The heavy double frame and the corner notches stay on the prompts and the battle log, and prompts keep their size:
  the nickname, game-over, shop, move-replacement and level-up cards have a set minimum width, because narrower buttons and
  text would have shrunk them. `ModalFrame.css` holds the frame, title and sub-line for all of them.

**Selection convention — invert block.** The selected command / move row swaps fill↔ink (solid ink background,
fill-colour text) rather than a blinking ▶ arrow. Chosen over the arrow in the same sitting.

**Not yet decided:** exact values for Cartridge Grey / Poké Center Red under this same colour-budget discipline
(they still carry their earlier, more colourful draft values) — moot unless a later surface wants an alternate
palette option; Kanto Sage is the one ratified for shipping. The mockup itself (an interactive HTML page, not
committed to the repo) is not the source of truth going forward — this table is.

**Clarified during the build (2026-08-04): the four-colour budget governs chrome, not gameplay signal.**
Two cases came up that the ratified list didn't spell out:
- **HP bar green/yellow/mid/high thresholds** — confirmed with the user to keep the existing green→yellow→red
  shift as remaining HP drops; only the *low* endpoint is pinned to the recipe's `#D6362B`. Reading "HP bar —
  red" as "the bar is flatly red" would have deleted a real gameplay cue, not just simplified decoration.
- **Move-select's STAB corner tag, ×N effectiveness pill, power-tier pill, low-PP red** — left exactly as they
  were; same reasoning as the HP thresholds, extended without a separate round-trip. The one visible casualty:
  the STAB button's translucent gold left-border/background wash (tuned for the old dark panel) doesn't survive
  on white — the button structure falls back to a slightly thicker ink edge, and the gold *corner tag* (unaffected)
  still carries the actual signal. **Replaced 2026-12-27 for the STAB tag and power pill** (§7.5, item 2): STAB is an
  outlined tag and power is plain ink; the ×N pill and low-PP red stay coloured.
- **Item rarity (ratified 2026-10-01, user's call, from a three-way mockup — ink ladder / rarity-as-signal /
  hybrid): rarity is gameplay signal, so it is exempt.** It tells the player what a pick is worth at the moment of
  choosing, same family as the effectiveness pill. The exemption is deliberately *narrow*: only the
  rarity **tag chip** on the reward cards and shop rows carries colour (`--ks-rarity-common/uncommon/rare/epic`,
  `index.css` — the four old dark-skin hues retuned to hold white text on the light ground); the cards and rows
  themselves stay ink-on-fill (the grain went 2026-12-27), reward cards invert on hover, and every other per-kind
  accent (gold bag, Quick Heal, move-teach, the card/row borders) drops to ink. The rarity *word* stays on every chip,
  so nothing is colour-only. The rejected alternative — an ink-only "ladder" where rarity is how much chrome a card
  has (inner ring, corner notches, inverted tag) — would have needed no exception; it was passed over because shape
  reads slower than hue at a pick-one-of-N moment. Reuses the same palette for both modals so they can't drift.
  The loot-drop popup is a separate surface and is not covered; its Gen 1 skin (§7.5, item 10) is all ink.
The general rule going forward: the budget applies to **decorative chrome** (frames, fills, button states); a
colour that exists to tell the player something *in the moment* (health remaining, type matchup, low resources)
is gameplay signal and sits outside it, the same as accessibility-motivated colour would.

### 7.4 Sub-stage 4c — the Town Map: a rigid grid region map ✅ DONE (2026-08-18)

Decision 9. The current region map (`RegionMap` in `BattleScreen.tsx`) is painterly: free-floating waypoints at
authored percent coords (`BiomeDefinition.MapX/MapY`, 0–100), screen-blended type-colour territories, curved
gradient edges. It becomes a **classic Gen 1 Town Map**: biome squares on a rigid tile grid, straight
orthogonal routes, a bouncing you-are-here cursor (ratified below, superseding the earlier "blinking"
placeholder language).

**Revised 2026-08-18 (user's call) — geometry is procedurally generated per run, not authored.** The
paragraph below and the original server bullets superseded it: every run gets a freshly-generated Kanto-*styled*
island (grid aesthetic, orthogonal routes, the locked tile art), not a subset of one fixed, hand-placed
18-biome Kanto layout. **What this does *not* change:** which 18 biomes exist, their types/theming, and the
existing per-run *subgraph selection* (`EncounterFactory`'s random 5–10 biome pick + its adjacency edges) —
that graph-selection logic is untouched. What's new is a purely geometric layer on top of it: taking that
already-chosen graph (nodes + edges) and laying it out on a grid with collision-free orthogonal routes. The
original rejection of derived routing (below, kept for the record) was scoped to laying out the full,
dense 18-node registry at once; generating a fresh *sparse* 5–10 node island per run is a different, smaller
problem, which is why it's back on the table.

~~**Geometry is server data, authored per region; skin is client presentation, per generation.** That split is
what makes "grid for all, loosenable per gen" coherent: every region authors grid geometry; each generation's
map presentation decides how faithfully to render it.~~ *(superseded above — geometry is generated, not
authored; the per-generation skin split still holds.)*

**Server — procedural generation (`IslandLayoutGenerator`, zero importer/DB change):**
- A new pure, deterministic component consumes the run's already-selected biome subgraph (biome ids + adjacency
  edges — `EncounterFactory`'s existing selection, untouched) plus the run's seed, and produces grid
  coordinates for each biome and an orthogonal cell-path for each edge. `BiomeDefinition.MapX/MapY` (free
  0–100 percent) are retired; nothing about biome *identity* moves into this component — it's purely geometric.
- **Two-phase algorithm:** (1) *placement* — walk the graph from its start node, placing each biome near its
  already-placed neighbour(s) via constrained random placement (seeded), rejecting any cell that collides or
  leaves no room for a route; (2) *routing* — for each graph edge, carve an orthogonal Manhattan path between
  the two biome cells via grid pathfinding, treating every other occupied cell (other biomes, other routes) as
  an obstacle. Straight segments only, never a curve (decision 11 still governs the *rendering* rule; this
  algorithm enforces it structurally rather than by hand-authoring).
- **Bounded retry + a guaranteed-safe fallback:** if placement or routing fails within a retry budget, back off
  to a deterministic "spine" layout (one biome per depth-row, straight connectors) so no seed can ever produce
  a broken or unrenderable map.
- **Determinism:** seeded from the run's own seed, same convention as every other per-run RNG draw — same
  seed ⇒ same island, every time. Computed once at map-selection time and cached on `RunState` for the run's
  lifetime (not recomputed per view), so the layout never jitters mid-run.
- **Validity is code-checked, not eyeballed** (`IslandLayoutGeneratorTests`, fuzzed across hundreds of
  seeds/graph shapes, the property-testing analogue of what `BiomeTests` did for authored data): no two biomes
  share a cell; no route overlaps another route or a foreign biome cell; every route touches only its own two
  endpoints; every route segment is axis-aligned; the canvas bounds are respected; every input edge gets a
  path (nothing silently dropped); the fallback path is itself exercised and valid.
- **Wire:** `RegionMapRevealed`'s per-biome view carries the generated grid coords in place of `MapX/MapY`,
  plus the generated route paths. Canvas dimensions ride the same event. Standard treatment: emitter
  projection + the generic field guard + a value-level `WebEventContractTests` pin.
- **`TestAltProfile` leg:** its two-biome fake region exercises the generator on the minimal case too, so the
  Stage 3 run-map probe keeps proving the geometry rides the profile's roster — generated, not hand-placed,
  for *any* region, not Kanto by name.

<details><summary>Original rejection of derived routing (2026-07-31, kept for the record — see the revision
note above for why it no longer applies at this scope)</summary>

Considered and rejected at the time: deriving L-shaped connectors client-side (no authoring cost, but
overlaps/crossings are unavoidable in a dense 18-node graph rendered per-run as an arbitrary 10-biome subset,
and the result reads as a diagram, not a map). Authored paths make the map an authored artifact exactly like
the biome roster itself. — Superseded 2026-08-18: a fresh, sparse per-run island is a smaller problem than
laying out the full dense registry, so full procedural generation (with fuzz-tested validity + a guaranteed
fallback) is back in scope.

</details>

**Client (the shared grid toolkit + the per-gen seam):**
- A grid renderer replaces the painterly `RegionMap`: biome = square tile (ink-outline, colour spent only on
  the tile's type glyph(s) — see the sketch-iteration note below), routes = drawn cell paths, current biome =
  a bouncing-chevron cursor (the RBY town-map idiom), travelled routes highlighted
  (`regionMap.ts`'s `travelledEdgeKeys` logic survives unchanged — edges are still biome-id pairs), offered
  biomes flash as the selectable route picks.
- **Interaction contracts are untouched:** `RouteChoiceMap` stays a blocking modal with the same focus
  management and aria semantics; `RunMapPanel`'s pinned/peek behaviour, the Escape rule, and the node ladder
  all stay. This is a presentation swap under stable bones (§7.1).
- **The per-gen seam:** the registry's (§7.2) map-presentation slot selects renderer + skin. Gen 1 = the
  strict grid. The painterly renderer is retired, not kept as a live alternative — but the toolkit (grid
  geometry types, travelled-route logic, subset filtering) is shaped as importable pieces so a future
  generation's map can use all, some, or none of it (decision 9). How far that generation loosens the grid is
  decided in *its* map design, not pre-engineered here.
- The in-biome **node ladder** (the Slay-the-Spire encounter path) is deliberately *not* part of 4c — it is a
  separate surface in the catalog (§7.5), so its look is settled in its own joint iteration (done 2026-10-01).

**Sketch → ratify record (2026-08-05), decision 8's process applied to 4c.** The colour-budget question raised
alongside 4b — "biome = square tile, full type-colour fill" predates decision 10's colour budget (§7.3 /
§1 decision 10 — colour reserved for HP/XP bars, type badges, and sprite art, everything else ink-on-neutral)
— is now resolved, along with several more choices, via an interactive HTML sketch (same "live mockup, not
prose" approach as 4b's Kanto Sage ratification) drawn over the real `Biome.cs` registry:

- **Tile colour: ink-outline, not a full-tile wash.** Settles that question in favour of the budget-
  preserving option — the tile is a plain ink-bordered white square; colour is spent only on the type
  glyph(s) inside it, matching decision 10's discipline instead of introducing a second, looser rule.
- **Tile glyph = the biome's full type list, not just its primary type.** Each of a biome's types gets its
  own small icon in its own colour, laid out in a row inside the tile. Two biomes that merely share a
  primary type (e.g. Granite Cliffs' Rock/Flying/Fighting vs. Crystal Cavern's Rock/Ground) no longer read
  identically. Still drawn from the same 15-icon `mapGlyphs` vocabulary — not bespoke art per biome name.
- **Route line: dotted for untravelled, a thick solid ink line for travelled.** No longer an open style
  question — both states are one rule, not a per-generation toggle.
- **Cursor: a bouncing chevron**, not a blinking ring — supersedes the "blinking cursor" placeholder
  language used when 4c was first scoped (now corrected above).
- **Hover reveals name + type(s) via a status caption**, not a floating per-tile label — a caption band
  below the map updates to whatever biome is hovered/focused, reverting to the current biome on
  mouseleave/blur. Floating labels were rejected because RBY-density tile spacing makes them collide.
- **Per-run map is a small "island" (5–10 biomes), not the whole registry at once.** The run already caps
  its playable subgraph today (`EncounterFactory.RunBiomeMapSize`, currently a flat `10`); this narrows that
  to a random 5–10 and reframes it as a self-contained island the player sails away from, rather than one
  sprawling continent view of all 18 biomes. Small, well-scoped follow-up to the existing constant + subgraph
  picker, not a new subsystem.
- **Islands are connected by a Boss-gated, non-forced transition — a run-flow rule, not a style question.**
  Beating an island's Boss unlocks sailing to the next island, but doesn't eject the player — the rest of
  the current island stays explorable afterward at their own pace, so today's "revisit the same subgraph
  forever on a dead end" fallback (§ the `BiomeChoiceEvent` doc comment) gets a real endpoint instead of
  looping in place. **Open implementation detail, not blocking the presentation work above:** whether "the
  island's Boss" is the existing per-biome `BossBattle` ladder node (already the toughest node, already used
  for the post-win catch chance) elevated to also gate the island, or a distinguished single capstone
  encounter — a `RunDirector`/`EncounterFactory` question for whoever picks up that slice of the build.
- **The island is drawn as an actual landmass, water, and small terrain features, per decision 11.** A first
  pass drew the coastline as a smoothed bezier blob and water as a continuous curved wave-line texture; both
  were wrong per decision 11 (added by this same iteration). The **coastline** is a stepped, grid-aligned
  orthogonal polygon (corner and mid-edge notches for character, every segment horizontal or vertical, never
  a curve) — that half of the rule is a flat "no curves" ban, no exception. The **water** went through two
  passes: first a straight-edged pixel-checker dither (technically rectilinear, but read as a busy modern
  texture, not a Gen 1 material), then — after decision 11's same-day refinement (curves are fine *as a fixed
  symbol*, not as shape/texture) — a **uniform flat tone broken up by a handful of small `~`-style wave
  glyphs**, sparse and scattered like the land features rather than tiled edge-to-edge, each one a discrete
  repeated symbol exactly like a `mapGlyphs.tsx` type icon. Plus a handful of small tree/rock motifs (plain
  triangles and straight-edged polygons) scattered in the gaps between nodes. Still flat ink-on-neutral —
  shape and a few small symbols do the "water vs. land" distinction, not a new colour.

**Sketch revised again (2026-08-06) — the type glyph is dropped, and the grid structure is now locked.**
Two more rounds on the same interactive sketch, past the record above:
- **The per-biome type glyph is gone.** On reflection it wasn't earning its complexity — the hover caption
  already carries a town's name and type(s), so the map surface itself no longer needs to encode type at
  all. A town is now a plain pixel house: hollow (outline only) if unvisited, solid ink if visited or
  current — a legibility mark, not decoration.
- **Land and water became real *tiled textures* instead of a flat tone.** Land got a sparse dot grain (the
  same technique as the shipped Kanto Sage paper-grain); water got a denser pixel-checker dither — distinct
  materials at a glance, still built from flat ink-on-neutral shapes (rectangles), no new colour.
- **The grid structure itself is now locked down (user's call, 2026-08-06): one biome per grid cell,
  authored orthogonal routes, identity-on-hover.** Future passes on this sub-stage don't revisit that
  structure — only its surface treatment.

**Real-graphics pass started (2026-08-17 → 2026-08-18) — art source picked, recolour pipeline settled, two
rounds of correction.** Replacing the sketch's procedural SVG/CSS textures with real graphic assets, per the
2026-08-06 flag above:
- **Art source: [Kenney's "Monochrome RPG"](https://kenney.nl/assets/monochrome-rpg)** (also mirrored on
  OpenGameArt), CC0, 16×16 raster tiles, one coherent set by one artist — no attribution required. Pipeline:
  vendored as a static asset checked into the repo, not fetched at import time (fixed hand-picked vocabulary
  tied to authored region geometry, not the species roster `PokeApiConnector` already handles).
- **Recolour recipe: a straight 4-colour palette swap onto this project's existing tokens** — the pack's
  source ramp (white / light-grey `#B0B0B0` / black / mid-grey `#545454`) maps 1:1 onto
  `--ks-fill`/`--ks-fog`/`--ks-ink`/`--ks-dim`. Fill stays fully opaque on every discrete object (they only
  ever sit on the white land base — see the "punched hole" trap below).
- **Take 4 (2026-08-17) shipped two picks that were never actually checked against the real sheet** — both
  caught and fixed same-session, in take 5 (2026-08-18):
  - The **flower** scatter accent (tile #27) turned out to be a lone fragment, not a complete icon — it
    doesn't even pair cleanly with its neighbouring tile in the sheet. **Discarded, not replaced** (the pack
    does contain a genuine two-tile flower, #28 stacked on #46, but that's a 16×32 prop — a different
    footprint from a single scatter tile — so it's left out rather than folded in unannounced).
  - The **town marker** was a fabricated composite — roof tile #50 hand-stitched onto wall tile #110 — that,
    once actually rendered, doesn't read as a building at all (the "wall" tile is an unrelated interior
    window fragment). Fixed by using **#109 and #110 directly: two complete, standalone alternate finishes
    of one building-front icon** (shuttered window vs. open doorway) already in the pack — no compositing,
    just picking one index or the other. Mapped onto the existing visited/unvisited semantics: open door =
    visited, shuttered = unvisited/offered.
  - Both mistakes had the same root cause: picking a tile by remembered/assumed index instead of opening the
    actual sheet. See decision 12 below — this is now a standing rule, not a one-off fix.
  - Two more scatter props added while fixing this — a boulder (#105) and a signpost (#67), both verified
    standalone — for variety in the cells the flower used to occupy.
  - A separate, unrelated slip in the same take-5 rebuild: hand-retyping the file corrupted one character in
    the (unchanged) coastline edge-trim tile's base64, silently breaking the top shoreline segment. Caught by
    the user visually (**"the top line of the upper edge of the island has been lost"**) and confirmed by a
    byte-level diff against the last known-good artifact. Lesson folded into decision 12: after any hand-edit
    of an artifact that carries embedded binary (base64) data, diff the payloads against the previous version
    before calling it done — don't rely on eyeballing the rendered page alone.

**Decision 12 (2026-08-18): visually verify every tile/sprite pick against the real source before use.**
Standing rule for this sub-stage and every future asset-selection pass (mockup or shipped build alike) — not
specific to the Kenney pack:
- Before using a specific index/coordinate from an asset sheet, **download the actual source and render the
  specific tile(s) in question** — don't select from memory, from an assumed grid layout, or from a prior
  session's recollection of what an index contains.
- If an asset is meant to be a **composite of multiple tiles** (stacked, tiled, or otherwise combined),
  **render the actual composite** before adopting it — a plausible-sounding pairing (e.g. "a roof tile
  plus a wall tile below it") can fail to compose into anything coherent, and the only way to know is to look.
- When hand-editing a file that embeds binary data (base64 images), **diff the encoded payloads against the
  previous good version** before republishing — a single mistyped character corrupts silently (the image
  just fails to decode/render) with no error at edit time.
- Applies to every future Stage 4c/4d+ sketch pass, and to any other surface that pulls tile/sprite art from
  an external pack.

**This tile pick set is locked (user's call, 2026-08-18)** — same treatment as the grid structure lock on
2026-08-06: future passes on this sub-stage don't revisit these specific choices, only extend them.
- **Art source:** Kenney "Monochrome RPG" (CC0), vendored as a static asset — not the creature-sprite import
  path.
- **Recolour recipe:** the 4-colour palette swap onto `--ks-fill`/`--ks-fog`/`--ks-ink`/`--ks-dim`, verified
  byte-exact against the shipped tree sprite.
- **Scatter set:** three tree species (#14/#15/#16), a rock cluster (#30), a boulder (#105), a signpost
  (#67) — no flower; #27 is discarded, not replaced.
- **Town marker:** tiles #109 (shuttered — unvisited/offered) and #110 (open door — visited/current), used
  as complete standalone icons, no compositing.
- Adding *further* scatter/prop variety later is fine (decision 12 still governs how any new pick gets
  verified) — swapping out any of the picks above, or reviving the roof+wall composite idea, is not.

**Build staged backend-first (agreed 2026-08-18), all four steps shipped the same day** — full record in
`docs/TODO.md`'s "4c — the Town Map" entry: (1) `IslandLayoutGenerator` + its fuzz-test suite, fully isolated
from wire/DB/client; (2) wired into `RunDirector`/`RunState` (computed once at map-selection time, cached on
`RunState.IslandLayout` — moved there from an initial `RunDirector` field after a `requirements-review`
finding, for forward-compatibility with a future save layer and multiple-islands-per-run); (3)
`RegionMapRevealed` wire update + field guards + the `TestAltProfile` leg; (4) the client grid renderer, wired
to the locked tile art — including a real algorithm gap found and closed along the way (the sparse
server-generated graph needed a client-side landmass synthesis pass — `townMapLayout.ts`'s dilation — to read
as an island rather than a bare path over water; see the TODO entry for the full account).

**Left open, not blocking anything shipped:** the exact canvas-padding formula (how generously
`IslandLayoutGenerator`'s primary placement spaces biomes out, vs. the client's own dilation radius) and the
retry-budget/fallback-trigger tuning are both still just-reasonable defaults, not playtested/tuned values —
revisit if a real run's map reads too cramped or too sparse. `IslandLayoutGenerator`'s known scale cliff past
~12 biomes (found during step 2, logged in `docs/TODO.md`) is also still open, unreached by any real caller.

**Manual bugfixing pass (2026-08-19), same day the client renderer shipped.** Playing the actual built feature
surfaced real gaps a code review alone wouldn't have — full record in `docs/TODO.md`'s 4c entry:
- **The stage's sizing/centring was genuinely broken**, not a Firefox quirk as first suspected — an
  `aspect-ratio` box with both dimensions `auto`, sized as a flex item, doesn't resolve reliably in any engine;
  one real seed collapsed to an ~8px box. Fixed by always giving the browser a definite width instead
  (`min(100%, 62vh × ratio)`, computed via CSS custom properties the component sets inline).
- **Exterior water margin** — `TOWN_MAP_RENDER_PADDING` (1 cell), a client-only render pad independent of
  `IslandLayoutGenerator.Margin`, which dilation was fully consuming (the server's margin is measured against
  the sparse core, but the client's own dilation already grows that core outward before rendering).
- **A jagged coastline** — `JAGGED_EDGE_SKIP_ODDS` in `townMapLayout.ts`, deterministic 1-in-6 thinning applied
  only to the dilation *ring*, never the sparse core itself, so texture can never open an interior hole.
- **Interior water pockets — a real bug, not requested but found while fixing the above two.** The sparse
  graph can leave a gap wider than the dilation radius between two nearby-but-unconnected path segments (the
  server's own node spacing is wider than one dilation step), which then reads as a small lake in the middle
  of the island once fully surrounded. Closed with `fillInteriorPockets` — a border-seeded flood fill that
  converts any water cell unreachable from the canvas edge into land.
- **A random Japanese-sounding island name** (`islandName` in `townMapLayout.ts`) — two-part compounds built
  from real short Japanese words common in actual place-name compounds (Fuji+yama, Yoko+hama, Kuro+kawa, …),
  romanized, with "Island" appended (e.g. "Asagawa Island"). Deterministic from the run's sorted biome-id set
  (no server seed threaded to the client, same reasoning as `scatterFor`), so the name is stable for the whole
  run. Shown in `RouteChoiceMap`'s intro line and `RunMapPanel`'s pinned topbar.

### 7.5 Sub-stage 4d+ — the surface catalog (joint iteration)

Decision 8's process: each surface below gets a **short joint mini-plan** (sketch → ratify with the user →
build → gates), one at a time, each separately greenlit. The catalog is ordered as a default; re-order freely
at greenlight time.

1. **Battle command menu** — *settled by decision 6*: Gen 1 = the 2×2 grid, today's four verbs, all existing
   gating (`canAct`, `canSwitch`, the always-available read-only `CHECK`). The layout is presentation data
   (registry descriptor, e.g. `grid2x2 | list`); the verb set is fixed by the engine — §2.3 in code: a later
   generation may re-arrange the menu, never re-populate it.
2. **Move select** (the FIGHT submenu) — ✅ 2026-12-27: the 2×2 grid stays, tidied. Power is plain ink ("POW 85") and STAB an
   outlined tag, so colour only means type or matchup; tags are square and there is no grain behind the text. At
   phone width the moves stack in one column and the open menu takes width from the log, so no name is cut. This
   replaces §7.3's 2026-08-04 call to keep the STAB and power colours. Rejected: one framed list with columns, and Gen 1's
   list with a side box for the highlighted move.
3. **Battle HUD** (nameplates, HP bars, status badges, the log) — ✅ 2026-12-27: the status takes the level's slot until cured,
   as in Gen 1 (pokered `engine/battle/core.asm`, both HUDs), behind the registry's `statusReplacesLevel`. Badges use the
   type palette's pairs, and the log's matchup, loot and event colours are back in shades for paper, all ≥ 4.5:1
   (`battleColors.test.ts`).
4. **CHECK POKEMON** (`src/pages/CreatureOverview.tsx`) — ✅ 2026-12-27: a full-window, two-page status screen with everything
   Gen 1's shows (pokered `engine/pokemon/status_screen.asm`).
   - **Generation seam.** The registry's `statusScreen` lists the pages, the blocks in each page's top and main part, and the
     stat rows with their labels. `components/StatusBlocks.tsx` holds the blocks; the screen draws the list and knows no
     generation. A later generation supplies its own list, plus any new block (gender, held item).
   - **Trainer.** OT and ID No. come from the profile's `PlayerNaming` and `RollTrainerId`, rolled from the run seed on a separate random source
     (`RunTrainer`), so adding it moved none of a seeded run's other rolls. A typed name replaces the default and leaves the
     ID No. alone. They are run state.
   - **Stat bars** grow from the middle: solid right is above the median, hollow left is below, among all species or within its
     own (the VS ALL / VS SAME SPECIES switch, kept while the screen is open). Their length is the
     stat's rank (`GENERATION_SEAMS.md` → Stat calculation). Rejected: a bar against the best possible stat, where Chansey's
     250 HP squashes every other bar; a rank bar with a tick; a range line with the middle half boxed; a line per species;
     and a printed percentage.
   - **Kept as small print**, though Gen 1 shows none of it here: DV, EV, base stat total, and each move's type, category,
     power, accuracy and description.
   - **Sizing.** Everything is in `em` off one font size that follows the window, so a page fills it without scrolling; below
     620px it is a fixed size in one column.
   - **Transform, Conversion, Mimic.** A party member's sheet shows the Pokémon itself; the Dev Mode foe sheet shows the battle
     copy (`STATE_MODEL.md` §2, Status sheets).
   - The Dev Mode foe sheet is the same screen with its stat stages and without EXP, ID No. or OT.
5. **BAG** (the in-battle item menu) — ✅ skinned 2026-08-23; the layout stays (Mo, 2026-12-27) and the rows take the
   shared panel style (§7.3).
6. **Party surfaces** — ✅ all skinned: `SwitchInModal` / `LeadChoiceModal` / the SWITCH menu cards 2026-10-01,
   `PartyStrip` 2026-12-26. The strip's chips are plain fill (grain hurts text this small), and the lead takes the SWITCH
   cards' inner ink ring plus the word LEAD. A benched member shows PSN, BRN, PAR, SLP or FRZ in that slot, or FNT with a
   greyed sprite at 0 HP: the words of Gen 1's party menu (pokered `home/pokemon.asm`,
   `engine/pokemon/status_ailments.asm`), kept inline as UI text by Mo's waiver. The status words are one list
   (`statusTag`), shared with the nameplate badges and CHECK POKEMON's Status field under the same waiver.
7. **Run prompts** (the remaining `components/modals/` — Acquisition, RewardChoice, Shop, MoveReplacement,
   Evolution, …).
8. **Title + StarterSelection** — including the **generation picker** itself (the run-start control that
   drives everything above; live-preview per §7.3).
9. **Node ladder / encounter path** (the in-biome view the Town Map hands off to) — ✅ skinned 2026-10-01, with
   the peek and the pinned Run Map (node-kind colours ink-only); it took the tidy look 2026-12-27.
10. **Loot-drop popup** (`DropHover` in `src/pages/BattleScreen.tsx`): the transient FOUND popup over the field.
    ✅ skinned 2026-12-27: one nameplate-style box, a small FOUND label over the item name or gold, all ink. It sits at
    24% of the field to clear the party strip on a short window, and only fades. Rejected: a double-line message box.

Each iteration inherits the standing rules: bones invariant, blocking modals stay blocking, functionality
deltas are escalated (§7.1), and anything touching the wire takes the field-guard treatment.

### 7.6 Deferred / open

- **Phaser scene theming** (`BattleCanvas`, `BattleScene`) — the canvas is themed independently of the CSS
  tokens. Sprite *sets* (Gen 1 RBY sprites vs modern artwork) are a per-gen **asset** question with an import
  cost; flagged, not scoped here.
- **Cry audio** already routes through `Audio.getMasterVolume()` in `BattleScene.ts`; whether cries are per-gen
  assets is the same deferred asset question.
- **The Kanto grid authoring draft** (canvas size, the 18 placements, the route paths) — produced and reviewed
  as part of 4c, not pre-authored here.
- ~~**The echo carrier** (which event/field the server echo rides)~~ — decided in 4a: the dedicated
  session-layer `RunPresentationRevealed` event (see §7.2's as-built note).

---

## 8. Stage 5 — the falsification harness

Not a final stage so much as a **standing requirement**: each stage above lands with its leg of `TestAltProfile`
(§3). Ship-blocking for the feature as a whole, because it is the only thing that turns "upward compatible" from
an aspiration into a tested claim.

---

## 9. DoR coverage

| # | Item | Status |
|:--|:--|:--|
| 1 | **Captured + acceptance condition** | `TODO.md` §4.3. **Acceptance:** a Gen 1 run is byte-for-byte identical to today; `TestAltProfile` demonstrably changes rules, content roster, region and chrome through the *same* code paths; **zero** `if (generation == …)` in the engine. |
| 2 | **Design pass for anything significant** | ✅ Stage 4 `/plan` v2 complete (decisions 5–9, 2026-07-31): the framework (4a–4c) is Ready; the per-surface designs (4d+) are **deliberately provisional-pending-their-joint-mini-plan** — DoR #2's provisional mechanism, by design (decision 8), not an unchecked item. Stages 1–3, 5 are plumbing/backend. |
| 3 | **Gen-variable surface named** | ✅ §2.1 (variable) and §2.2 (invariant), incl. the three surfaces with **no seam today**: type roster, content scope, starters. `RunRules` and node kinds confirmed **not** gen-variable. |
| 4 | **Gen 1 source of truth** | `GENERATION_SEAMS.md` (seam catalogue + §2 domain table); `ENCOUNTER_DESIGN.md §2.3` (Kanto roster + the all-15-types invariant); `DESIGN_GUIDES.md` (Generation Architecture Principle). |
| 5 | **Data vs runtime boundary** | Stages 1, 3, 4 = runtime/composition only, **zero importer or DB change**. Stage 2 = runtime *sockets* only; the schema work (`GenerationIntroduced`, per-gen rows) is **importer** work, deferred to *Multi-Generation*. |
| 6 | **The quirk to test** | Not a single mechanic — **two profiles through one code path** (§3). Each stage's leg of `TestAltProfile` is the assertion. |
| 7 | **Dependencies** | None blocking. Independent of `save.db`, Catch, the Item cluster. **Precedes** *Multi-Generation*, which gains a socket from this work. |

---

## 10. Open / deferred

- **Sequencing against the backlog is undecided** — not yet slotted against *Item Acquisition · Bag Persistence ·
  Catch* or *Game Loop & Progression*.
- **Per-gen sprite/cry asset sets** — flagged in §7.6, not scoped.
- **The `Multi-Generation` schema work** stays deferred; this design gives it a socket, not an implementation.
- **A second real generation** is explicitly *not* in scope. When one is built, the first thing it should do is
  delete `TestAltProfile`'s reason for existing — replace the probe with a real profile.
