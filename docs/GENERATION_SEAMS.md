# The Generation Seams — Developer Guide

> **Audience:** new team members / junior engineers working on battle mechanics.
> **Scope:** the interfaces that isolate *generation-specific* rules from the engine —
> what each governs, the Gen 1 domain logic behind them, the patterns that make them
> work, and how you add a new rule or a whole new generation.
>
> **See also:** `STATE_MODEL.md` (the `BattleState` companion to this doc),
> `DESIGN_GUIDES.md` (Gen 1 mechanics + the high-level "Generation Architecture
> Principle"), `DEV_STANDARDS.md` (coding conventions).

---

## 1. TL;DR

Pokémon mechanics change between generations — the type chart, the crit formula, how
long sleep lasts, whether crits ignore stat boosts, the XP formula, and so on. We never
want `if (generation == 1)` scattered through the engine. Instead, **every
generation-variable rule lives behind an interface, and a generation is just a set of
implementations you swap in.**

| Seam | Governs | Gen 1 impl | Default singleton |
|:-----|:--------|:-----------|:------------------|
| `ITypeChart` | The type-effectiveness matrix (Fire beats Grass, etc.) | `Gen1TypeChart` | `Gen1TypeChart.Instance` |
| `IBattleRules` | All other battle math that varies by gen: crit formula & multiplier, damage variance, stat-stage tables, accuracy scale, freeze/thaw, sleep & binding durations, status-damage denominators, stat selection, XP formula | `Gen1BattleRules` | `Gen1BattleRules.Instance` |
| `IStatCalculator` | Stat formulas: HP & other stats, DV/IV randomisation, Stat-Exp/EV scaling **and award** | `Gen1StatCalculator` | `Gen1StatCalculator.Instance` |
| `IEvolutionRules` | Evolution triggers: which condition (level / stone / trade) fires, and how a generation/game-mode interprets it (Gen 1 here = level fires at threshold, trade→level 37 for this roguelite, stone on item-use) | `Gen1EvolutionRules` | `Gen1EvolutionRules.Instance` |

These are the **battle-and-progression** seams. `IEvolutionRules` is a progression seam (consulted between
battles by `BattleRunner`, not in the damage path), but it follows the identical pattern — interface +
`Gen1*.Instance` default, faithful data on `PokemonEvolution`, the gen/mode rule on the seam. A new generation
implements all four; the engine and loop never change.

> **Not a generation seam, but related:** `IRandomSource` (see `STATE_MODEL.md`) controls *randomness*, not generation. It's orthogonal —
> `Gen1BattleRules` takes an `IRandomSource` so its rolls can be seeded, but the *rules*
> and the *RNG* are independent concerns behind independent seams.

**The one rule to remember:** *never query a generation enum or a `"gen1"` string inside
battle logic.* If something differs between generations, it belongs on one of these
interfaces.

---

## 2. The domain: *why* generations differ

To understand these seams you need to know what actually changed across the games. Here
are the differences the interfaces are built to absorb (Gen 1 → later) — this is the
business logic the abstraction exists for:

### Type chart (`ITypeChart`)
Gen 1 (RBY) had only **15 types** — Dark, Steel, and Fairy didn't exist yet — and several
matchups that were later changed or were outright bugs. `Gen1TypeChart` preserves them
faithfully:

- **Ghost → Psychic = 0× (immune).** A famous *bug*: it was meant to be super-effective,
  but in RBY Psychic is immune to Ghost. We keep the bug because the goal is an accurate
  Gen 1 clone.
- **Poison → Bug = 2×** and **Bug → Poison = 2×** (both became 1× / 0.5× later).
- **Bug → Psychic = 2×** (nerfed to 1× in Gen 2+) — this is *why* Gen 1 Psychic types are
  so dominant: almost nothing hits them hard.
- **Ice → Fire = 1×** (became 0.5× in Gen 2+).

These aren't "balance choices" we made — they're historical facts of the 1996 game, and
the seam is what lets a future `Gen2TypeChart` fix them without touching damage code.

### Battle rules (`IBattleRules`) — the big one
Things that genuinely differ generation to generation, each a member on the interface. A *Later gens* cell without
a pokecrystal or pokeemerald cite is **unverified** (§4.5):

| Concept | Gen 1 | Later gens |
|:--------|:------|:-----------|
| **Crit chance** | `floor(BaseSpeed/2)/256`; high-crit moves ×8. Uses *base* Speed, ignoring stat stages — fast Pokémon crit constantly. Focus Energy / Dire Hit change the order of the halving and the multiplier (`GEN_DIFFERENCES.md` → Stats). | Stage-based (a fixed ladder), unrelated to Speed. |
| **Crit ignores stat stages** | **Yes** — a Gen 1 crit recomputes from raw stats, *discarding* your Swords Dance boosts *and* the Burn penalty (sometimes a crit hits *weaker*!). | No. |
| **Crit stats** (`CritStat`; `BattleState.TransformedFrom`) | A crit reads each side's unmodified stat from a different place (pokered `core.asm:4061-4214`): the player side's party stats, which Transform never touches, so a Transformed player creature crits, and is crit, with its own original stats (`IdentitySnapshot`); the enemy side's from `GetEnemyMonStat` (`:4258-4297`), which outside link battles recomputes from the current species' base stats, the enemy's level and its DVs with no Stat Exp (`CalcStat` with `b = 0`, `home/move_mon.asm:50-58`). Transform copies the species and the DVs (`move_effects/transform.asm:60-98`), recorded in `TransformedFrom`, so a Transformed enemy crits with the target's base stats and DVs at its own level. An untransformed enemy reads its `Attributes`, the same value, because enemies never gain Stat Exp (`STATE_MODEL.md` §2). `DamageCalculator` passes the attacker's side, and the defender is on the other. `TransformSource` is Gen 1's shape and splits with the §4.4 Special split (`docs/TODO.md`) | Gen 2 reads the battle-mon struct on both sides, which Transform overwrites: the copied stats (pokecrystal `effect_commands.asm:2560`, `:2804`; `transform.asm:64-74`) |
| **Damage formula** (`CritLevelMultiplier`, `CritDamageMultiplier`, `MaxBaseDamage`, `DamageVarianceDivisor`, `StabMultiplier`) | Integer steps, each rounded down, in pokered's order (`DamageCalculator.ComputeDamage`): `floor(2L/5) + 2`, × power × Attack, ÷ Defense, ÷ 50, capped at `MaxBaseDamage` 997, + 2 (`engine/battle/core.asm:4299-4460` `CalculateDamage`); STAB `d + floor(d/2)`, then each defender type `floor(d × m)`, one type at a time (`AdjustDamageForMoveType`, `:5075-5180`); then the roll `floor(d × r / 255)` (`RandomizeDamage`, `:5420-5450`). **A crit doubles the level, not the damage** (`CritLevelMultiplier` 2, `CritDamageMultiplier` 1; `GetDamageVarsForPlayerAttack` `sla e`, `:4135-4138`): ×1.5 on the level term at L5, ≈×1.9 at L50. The confusion self-hit runs the same base steps. Dev Mode's range (`EstimateRange`) is the non-crit damage at the roll's two bounds; the AI's `EstimateDamage` skips the crit, the roll (one factor shared by every move, so it cancels when ranking) and the foe's screens | Gen 2 keeps the level and **doubles the base damage** after ÷ 50, before the cap (`CritLevelMultiplier` 1, `CritDamageMultiplier` 2; pokecrystal `engine/battle/effect_commands.asm` `BattleCommand_DamageCalc` `.CriticalMultiplier`); a type-boosting item applies just before it; same cap and + 2. Gen 3–5 (×2) and Gen 6+ (×1.5) unverified; ×1.5 needs a non-integer member, shaped when that generation is planned |
| **Staged stats** (`StatStageRatio`, `MaxStatValue`, `MinStatValue`, `UnstagedStat`, `DamageStatScaleThreshold`, `ScreenedStatWrapsAfterScaling`, `StatChangeFailsAtTheStatClamp`; `StagedStats`) | A stat at its stage is the unmodified stat (`UnstagedStat`: Attack, Defense, Special or Speed; none for accuracy and evasion) × the stage's ratio pair from `StatModifierRatios` (25/100 … 66/100, 1, 15/10 … 4/1), floored, capped at `MaxStatValue` 999 and raised to at least `MinStatValue` 1 (pokered `engine/battle/core.asm:6376-6452` `CalculateModifiedStat`). `StagedStats.Apply` is the rebuild step of the stored stats (next row), which the damage calc and turn-order Speed read; the hit chance reads the same ratios. In the damage calc Reflect or Light Screen doubles the stored Defense with no cap (`GetDamageVarsForPlayerAttack`, `:4030-4136`); then, if either stat is 256 or more, both are divided by 4 and an Attack of 0 becomes 1 (`.scaleStats`, `:4107-4127`), and only the low byte is read (`:4129-4130`), so a screened stat of 1024 or more wraps: Defense 579 under Reflect is read as 33. Explosion and Self-Destruct then halve that byte, minimum 1 (`CalculateDamage`, `:4314-4318`). A stat-change move fails with the ±6 cap's "Nothing happened!" when the stored stat is already 999 (up) or 1 (down) (`effects.asm` `StatModifierUpEffect` `.checkIf999`, `StatModifierDownEffect` `CantLowerAnymore`), an X item included (`ItemUseXStat` runs `StatModifierUpEffect`), and so is Rage's build, which is silent at +6 (`:4928-4944`; `AttackAction.BuildRage`); accuracy and evasion skip the check. The check reads the stored stat, penalty included, so a paralysed creature at a staged 999 Speed (stored 249) can still raise it. *Not modelled:* a scaled Defense of 0 freezes pokered (`:4118`), ours reads it as 1 | Gen 2: the same ratio table (pokecrystal `data/battle/stat_multipliers.asm`) and both stat-change failures (`BattleCommand_StatUp` `.stats_already_max`; `BattleCommand_StatDown` → `TryLowerStat` "The lowest possible stat is 1"); `TruncateHL_BC` raises both 0s to 1 and, outside link battles, repeats the ÷4 until both fit, so `ScreenedStatWrapsAfterScaling` is `false` |
| **Stored stats** (`StatChangeRebuildsOnlyTheChangedStat`, `StatChangeReappliesFoePenalties`, `HazeReappliesPenalties`, `RestRecomputesStats`, `StatusCureItemStoredStats`, `TransformCopiesStoredStats`, `StatusPenaltyDivisor`; `StoredStats`, `BattleState.Stats`) | pokered keeps one stored value per stat (`wBattleMonStats`) and edits it at set moments; the non-crit damage stats (`OffensiveStage`/`DefensiveStage`), turn order, the OHKO Speed check and the 999/1 stat-change check read it, and a crit reads the unmodified stat (`CritStat`, row Crit stats). Send-in: the unmodified stats, then the creature's own penalties (`core.asm:1658`, `:1702`). A status infliction applies its penalty once, through `StatusPenaltyDivisor(stat, status)`: burn halves Attack (2), paralysis quarters Speed (4), each minimum 1, and every other pair is 1 (`:6283-6364`). A stat change, by a move, an X item or Rage's build, rebuilds only the changed stat from the unmodified stat at its new stage, dropping its own penalty, then re-applies the burn and paralysis penalties of the **actor's foe**, so they stack: each Swords Dance against a burned foe halves its Attack again, and a Growl on a paralysed foe quarters its Speed again (`effects.asm:351-506`, `:539-698`); an accuracy or evasion change re-applies them too; Rage flips the turn, so the hitter is penalised (`core.asm:4935-4937`). Haze restores the unmodified stats for both sides with no penalties (`move_effects/haze.asm`); Rest leaves the stored stats as they are (`move_effects/heal.asm`); a status-cure item on the creature in battle (a benched target is untouched, `item_effects.asm:897-899`) copies the unmodified stats, dropping the penalty and every stage's effect while the stage counters stay, and a Full Restore below full HP leaves them (`item_effects.asm:888-912`, `:1160-1176`); Transform copies the target's stored stats (`move_effects/transform.asm:95-140`). `BattleState.Stats` stays null until an event writes it, and reads derive it meanwhile (`STATE_MODEL.md` §2, Stored stats). The four stored stats are Gen 1's shape and split with the §4.4 Special split (`docs/TODO.md`). *Not modelled:* badge boosts (`GEN_DIFFERENCES.md`) | Gen 2 checked in pokecrystal: the same send-in, infliction and Transform; a stat change, Haze, Rest and a status-cure item recompute all the creature's stats with its own penalties (`CalcPlayerStats`/`CalcEnemyStats`, `effect_commands.asm:4778-4815`; `BattleCommand_ResetStats` `:6002-6016`; `BattleCommand_Heal` `:6033-6083`; `HealStatus`, `item_effects.asm:1448-1465`) |
| **Damage variance** (`RollDamageVariance`, `DamageVarianceRange`) | an integer roll `217–255`, ÷ `DamageVarianceDivisor` 255; damage below 2 skips it (`DamageRollSkippedBelowTwo`) | Gen 2 the same (pokecrystal `BattleCommand_DamageVariation`: `85 percent + 1` … `100 percent`); Gen 3+ unverified |
| **Sleep duration** | 1–7 turns | 2–5 turns |
| **Binding (Wrap etc.)** | 2–5 turns, locks the victim out | reworked later |
| **Binding continuation** (`BindingContinuationReplaysDamage`) | `true`: every turn after the first prints "attack continues!", skips the hit test, the crit and damage rolls and PP, and replays the first strike's damage through the normal damage path (pokered `core.asm:3554-3566`); `GEN_DIFFERENCES.md` → Binding | Gen 2 makes binding a residual 1/16 chip and frees the user (unverified) |
| **Binding through a type miss** (`BindingLockSurvivesTypeMiss`) | `true`: a binding move missed by a 0× matchup or a type-zeroed hit still locks both sides in, for 0 damage a turn, once its accuracy roll passes (`core.asm:5171-5176`; only `.moveMissed` clears the lock) | unverified |
| **Type-reduced zero damage** (`TypeReducedZeroDamageMisses`) | `true`: a non-immune hit the type multiplier rounds to 0 misses, with the ordinary miss line, after the accuracy roll (`core.asm:5171-5176`); `GEN_DIFFERENCES.md` → Type-reduced zero damage | unverified. The `false` branch lands the hit for 0 damage, which models no generation: it is a "no rule" stub for the falsification profile. Gen 2+ reportedly floors damage at 1 (unverified); that floor is added, with a citation, by the first generation that needs it |
| **Accuracy scale** | internal `0–255`; a roll of 255 always misses — the **1/256 miss bug** (even 100%-accurate moves whiff ~0.4% of the time) | `0–100`, no bug |
| **Hit chance** (`GetHitThreshold`) | The move's accuracy as `n × 255 / 100` (pokered's `percent` macro), × the user's accuracy ratio, then × the ratio at **the foe's evasion mirrored** (`14 − evasion mod`), each from `StatModifierRatios` (`data/battle/stat_modifiers.asm`: 25/100 … 66/100, 1, 15/10 … 4/1), floored with a minimum of 1 per step, the steps chained, capped at 255 (`engine/battle/core.asm:5348-5418` `CalcHitChance`; the chain is the `hQuotient`/`hMultiplicand` overlap, `ram/hram.asm`). So +1 evasion is ×0.66 and a 100% move hits 168/256; `MoveHitTest` misses on a roll at or above it | Gen 2 the same mirrored, chained, minimum-1, capped steps on its own `AccuracyLevelMultipliers` (33/100 … 75/100, 1, 133/100 … 3/1; pokecrystal `data/battle/accuracy_multipliers.asm`, `BattleCommand_CheckHit` `.StatModifiers`), plus Foresight skipping evasion and Bright Powder after, so a Gen 2 profile needs those inputs on the seam, not only a table swap. Gen 3+ unverified |
| **X Accuracy** (`XAccuracyBypassesAccuracyCheck`) | sets `BattleState.UsingXAccuracy`: the user's moves skip the accuracy roll (no RNG draw), but not the OHKO speed check or Mist; Haze and a switch-out clear it; a second use is consumed | Gen 2 same bypass (a substatus flag) — the bool covers only the bypass; Gen 2's refusal of a second use is `RepeatFlagItemRefused`; Gen 3+ a +1 accuracy stage — the imported item row's data |
| **Repeat Dire Hit / Guard Spec / X Accuracy** (`RepeatFlagItemRefused`) | `false`: the item is spent and nothing happens (pokered `engine/items/item_effects.asm:1544-1550`, `:1614-1636` set the bit unchecked) | Gen 2 `true`: refused, "won't have any effect", not spent (pokecrystal `engine/items/item_effects.asm:2089-2125`; no Gen 2 profile exercises it yet) |
| **Dire Hit / Guard Spec narration** (`BoosterItemAnnouncesEffect`) | `false`: only "<PLAYER> used <ITEM>!" (pokered `PrintItemUseTextAndRemoveItem`); the Focus Energy / Mist event is not emitted for the item | Gen 2 `false` (pokecrystal `item_effects.asm:2113-2125`, `UseItemText`); Gen 3+ `true` for Dire Hit — one combined "used <ITEM> to get pumped!" line (pokeemerald `src/battle_message.c:253`, `:1013`); Gen 3 Guard Spec text unverified |
| **X-item at +6** (`CappedXItemRefused`) | `false`: spent before the raise (pokered `:1656` → `:1663`); the cap announcement follows `StatStageCapAnnouncement` | Gen 2 `false` too (pokecrystal `XItemEffect` uses the item first, `:2127-2129`); Gen 3+ `true`: the item effect fails, and is not spent, unless the stage is below max (pokeemerald `src/pokemon.c:4761`, `:4854-4860`) |
| **Roll order** (`HitRollOrder`) | `CritAndDamageThenAccuracy` (pokered `engine/battle/core.asm:3140-3150`): [multi-hit count] → crit → damage roll (skipped when the damage is ≤ 1 — `DamageRollSkippedBelowTwo`) → hit test (Dream Eater's sleep check, then the accuracy roll; Swift / X Accuracy skip only the roll). Type immunity is decided inside the damage calc, so a 0× target shows "doesn't affect" whatever the roll. OHKO: crit, then the speed check (a slower user stops, no further draws), then damage roll and accuracy. Counter: crit, its qualification check (a failure stops before accuracy), accuracy. Fixed damage / Super Fang / Psywave: accuracy only (Psywave's damage after). Thunder Wave on an immune target stops before the accuracy roll (`StatusMoveImmunityBeforeAccuracy`); other status moves: the Pre-hit checks, then accuracy, then the effect's own draws | Gen 2 orders rolls per move script (pokecrystal `data/moves/effects.asm` `NormalHit`: `critical … damagevariation, checkhit`; `MultiHit` puts `checkhit` first), so no single value describes all of Gen 2. Gen 3+ rolls accuracy first (pokeemerald `data/battle_scripts_1.s` `BattleScript_EffectHit`). Under `AccuracyThenCritAndDamage` Dream Eater's sleep check precedes every draw, as Gen 3 does (`battle_scripts_1.s:425`); Gen 3's failure message (`BattleScript_DreamEaterNoEffect`) is not modelled |
| **Multi-hit strikes** (`MultiHitRepeatsFirstStrike`) | `true`: crit, damage and accuracy are rolled once and every strike deals the first strike's damage and crit (pokered `core.asm:3227` loop) | Gen 2 `false`: each strike rolls its own crit and damage (pokecrystal `MultiHit` loops `critical … damagevariation`) |
| **Direct damage vs immunity** (`FixedDamageChecksTypeImmunity`) | `false`: Seismic Toss / Night Shade / Sonic Boom / Dragon Rage / Psywave / Super Fang and Counter skip `AdjustDamageForMoveType` (pokered `core.asm:3136-3142`), so Seismic Toss hits a Ghost and Night Shade a Normal-type | Gen 2 `true` for the static-damage moves: `StaticDamage` → `resettypematchup`, "If there is immunity in play, the move automatically misses" (pokecrystal `engine/battle/effect_commands.asm:1473`); Super Fang, Psywave and Counter in Gen 2 are unverified |
| **Damage roll at 1 damage** (`DamageRollSkippedBelowTwo`) | `true`: damage ≤ 1 is not randomized and draws nothing (pokered `RandomizeDamage`) | Gen 2 `true` (pokecrystal `BattleCommand_DamageVariation`, `engine/battle/effect_commands.asm:1496-1508`, "No point in reducing 1 or 0 damage"); Gen 3 `false`: always draws (pokeemerald `ApplyRandomDmgMultiplier`, `src/battle_script_commands.c:1639-1641`) |
| **Status-move immunity vs accuracy** (`StatusMoveImmunityBeforeAccuracy`) | `true`: a non-damaging move's 0× matchup ends it before the accuracy roll — Thunder Wave on a Ground-type draws nothing (pokered `engine/battle/move_effects/paralyze.asm:13-29`) | Gen 2 `false`: accuracy first, so a miss shows "missed" (pokecrystal `DoParalyze`, `data/moves/effects.asm:1050`: `checkhit` before `paralyze`); Gen 3 `true` (pokeemerald `BattleScript_EffectParalyze`, `data/battle_scripts_1.s:1007`: `typecalc` before `accuracycheck`) |
| **Self-inflicted damage behind a Substitute** (`SelfInflictedDamageStrikesFoeSubstitute`, `StrikeSubstituteByte`) | `true`: a confusion self-hit or a crash by a Substitute holder leaves the user unharmed and strikes the **foe's** Substitute byte (pokered `engine/battle/core.asm:4849-4902` `AttackSubstitute` picks the byte by `hWhoseTurn`; routed there at `:4686-4687` / `:4805-4806`). The byte wraps at 8 bits, breaks only on an underflow, and damage above 255 breaks without writing it. `SelfInflictedDamage.Apply` is the shared path; ordinary recoil never reaches it | Gen 2 `false`: `c = TRUE` skips every Substitute and takes the user's HP (pokecrystal `engine/battle/effect_commands.asm:520-521`, `:627-628`, `:2249-2253`, `:3448`) |
| **A Substitute break cancels post-damage effects** (`SubstituteBreakCancels`) | `true` for Recharge, Recoil (Struggle included), PayDay, MultiHit, Rage, Confuse and the Drain and SelfDestruct categories: `AttackSubstitute` zeroes the attacker's move effect at `.nullifyEffect` (pokered `engine/battle/core.asm:4899`), and the post-damage dispatch reads that byte (`:3232-3237`, `.executeOtherEffects` at `:3258`). Hyper Beam doesn't recharge, Explosion's user doesn't faint, and recoil, the drain heal and Pay Day don't happen. A multi-hit move whose first strike breaks the decoy stops there with no "Hit N times" line, because `TwoToFiveAttacksEffect` sets the repeat bit after that strike (`engine/battle/effects.asm:936-938`); a later break changes nothing. Effects pokered runs before the damage (Wrap's trap, Thrash) are not listed, because our `BindingEffect` runs after the damage. `AttackAction.BreakCancels` gates each site | Gen 2 differs, and the member's shape is unproven for it: `DoSubstituteDamage` also clears the effect variable but exempts the multi-hit effects (pokecrystal `engine/battle/effect_commands.asm:3540-3556`). `rechargenextturn` never reads that variable, and `selfdestruct` runs before `applydamage` (`data/moves/effects.asm`), so recharge and the Explosion faint stay. Every Substitute hit, broken or not, ends in `ResetDamage` (`home/battle.asm:82-86`), which zeroes `wCurDamage`, so `recoil` and `draintarget` fall to their 1 HP minimum |
| **OHKO against a Substitute** (`OhkoDamageToSubstitute`) | 65535: an OHKO always breaks a standing Substitute, whatever the target's HP, and leaves its byte unwritten (pokered `engine/battle/move_effects/one_hit_ko.asm` sets `wDamage` to `$FFFF`) | Gen 2 65535 (pokecrystal `BattleCommand_OHKO`, `engine/battle/effect_commands.asm:5449-5452`) |
| **Substitute lines** (`SubstituteBreakAnnouncement`, `SubstituteSetupAnnouncement`, `SubstituteFailureAnnouncement`) | `TookDamageThenBroke`: every hit prints "The SUBSTITUTE took damage for <TARGET>!" first, and a break adds "<TARGET>'s SUBSTITUTE broke!" (pokered `engine/battle/core.asm:4857`, `:4884`). `ItCreated`: setup prints "It created a SUBSTITUTE!" (`_SubstituteText`). `NamedReason`: "<USER> has a SUBSTITUTE!" or "Too weak to make a SUBSTITUTE!" (`engine/battle/move_effects/substitute.asm` `.alreadyHasSubstitute`, `.notEnoughHP`). `SubstituteStrikes` maps all three to their events, and ordinary and self-inflicted hits share it | Gen 2 `TookDamageThenFaded`, "<TARGET>'s SUBSTITUTE faded!" (pokecrystal `engine/battle/effect_commands.asm:3498-3525`, `SubFadedText`); `UserMade`, "<USER> made a SUBSTITUTE!" (`MadeSubstituteText`); `NamedReason`, the same two failure lines (`HasSubstituteText`, `TooWeakSubText`), though Gen 2 is also too weak at exactly the cost, where Gen 1 succeeds and leaves 0 HP (pokecrystal `engine/battle/move_effects/substitute.asm` `.too_weak_to_sub`); that condition is still inline in `SubstituteEffect` (`TODO.md` audit entry) |
| **Pre-hit checks** (`PrimaryEffectChecksPrecedeHitTest`, `PureStatusMoveCanAffect`, `SubstituteStopsPureStatusMove`, `SubstituteStopsSecondaryConfusion`, `MistStopsStatDrop`, `MistBlockAnnouncement`, `SubstituteStopsThaw`, `PrimaryEffectFailureAnnouncement`) | `true`: a move that deals no damage runs these before its accuracy roll, so a stopped move draws no roll (`AttackAction.StatusMoveStopsBeforeHitTest`, `StatDownStopsBeforeHitTest`). Sleep and paralysis ignore a Substitute (pokered `SleepEffect`, `ParalyzeEffect_` never call `CheckTargetSubstitute`, `engine/battle/effects.asm:1436`). Poison: Substitute, then status, then Poison-type, each "didn't affect" (`PoisonEffect`). Paralysis: status, then Thunder Wave's Ground check (`paralyze.asm`), with no same-type check, so Glare lands on a Normal-type (`PureStatusMoveCanAffect`; the same-type rule in `CanReceiveStatus` is for secondaries only). Confusion and stat-down moves: a Substitute or a miss prints "But it failed!" (`ConfusionEffect`, `ConfusionEffectFailed`, `StatModifierDownEffect`, `MoveMissed`). Psybeam's and Confusion's secondary ignores a Substitute that survives the hit (`SubstituteStopsSecondaryConfusion` `false`: `ConfusionSideEffect`, `effects.asm:1115-1119`, has no `CheckTargetSubstitute`); a breaking hit cancels it through `SubstituteBreakCancels`. Mist stops only a primary stat-down, after the Substitute check and past X Accuracy, printing "But it failed!", and never a secondary (`engine/battle/core.asm:5266-5307`). A Substitute stops a Fire hit from thawing (`FreezeBurnParalyzeEffect`) | Gen 2 `false`: `checkhit` runs before the status, Substitute and Mist checks (pokecrystal `data/moves/effects.asm` `DoSleep`, `DoPoison`, `DoParalyze`, `DoConfuse`, `AttackDown`). A Substitute stops every status move (`BattleCommand_SleepTarget`, `BattleCommand_Paralyze`, `engine/battle/effect_commands.asm`) and secondary confusion (`BattleCommand_ConfuseTarget`, `:5742-5743`), on the breaking hit too, because `effectchance` tests the Substitute before `applydamage` (`:1851-1874`; `data/moves/effects.asm:976-995` `ConfuseHit`). Mist also stops secondary drops, with "protected by the mist" (`CheckMist`, `ProtectedByMistText`). A Substitute stops a thaw too (`BattleCommand_BurnTarget`) |
| **Pre-move checks** (`PreMoveCheckOrder`, `PreMoveCheckCancelsLockIn`, `DisabledMoveBlockEndsCharge`, `DisabledMoveCheckMatchesMoveId`, `InflictionClearsRecharge`, `SleepMoveIgnoresChecksOnRechargingTarget`, `ReplacementEndsTrap`, `TrapBlocksSwitch`, `SleepOrFreezeTurnForgetsLastMove`, `RollsFullParalysis`) | Order: sleep (ticks, and always costs the turn), freeze, held by the foe's trap, flinch, recharge, the Disable countdown, confusion, using a move disabled this turn ("is disabled!", `MoveIsDisabled`), paralysis (pokered `engine/battle/core.asm:3328-3479` `CheckPlayerStatusConditions`). `StatusResolver.CanAct` walks the list; `HazeSuppressedStatus` runs ahead of it. Snapping out of confusion carries on to the later checks. The Disable countdown runs only on the creature's own attempts past recharge, so a roll of N lasts N attempts and sleep, flinch, recharge, switch and item turns don't count; the attempt that reaches 0 lets the move through. The binding-trap countdown stays at end of turn (`TickTurnCounters`): pokered counts the binder's attempts, but a held foe cannot stop the binder by any means except the cancel below, so the two agree in every reachable case. A full paralysis or a confusion self-hit ends Bide, rampage, charging and any trap the user holds, with no rampage-end confusion, and a trap's victim is free at once (`.MonHurtItselfOrFullyParalysed`, `:3459-3464`); `CancelLockIn`. Being stopped by "is disabled!" ends only a charge (`PrintMoveIsDisabledText`, `:3650`). `DisabledMoveCheckMatchesMoveId` is true: selection skips the locked slot (`core.asm:2845-2852`, enemy `:2989-2996`), but "is disabled!" compares move numbers (`wPlayerDisabledMoveNumber` vs `wPlayerSelectedMove`, `:3437-3446`), so it also stops a Mimic copy of the disabled move in another slot and a called move's continuation with that number; Metronome and Mirror Move jump past the checks on the calling turn (`:3198-3211`). Sleep, freeze, flinch and a trap clear a pending recharge (`ClearHyperBeam`, `engine/battle/effects.asm:1181-1191`): flinch and freeze only if they land, a new trap before its hit test, so even on a miss (`TrappingEffect`, `:1091`), and not on a continuing trap. A sleep move on a recharging target skips its status and accuracy checks and lands even over a status or through a Substitute (`SleepEffect`, `:36-41`; `AttackAction.SleepsRechargingTarget`). `Battle.BringInMember` frees the foe when a binder is replaced (`SendOutMon` zeroes the side's battle status: `core.asm:1744-1749` writes five zero bytes from `wPlayerStatsToDouble` through `wPlayerBattleStatus3`, `wram.asm:1278-1284`), and a player send-out also frees the player from the foe's trap (`SendOutMon` clears the enemy's trap flag, `:1755-1756`); both releases run there, and the player's switch runs before the enemy picks its move (*Menu action before the foe's choice*). `TrapBlocksSwitch` is false: a trapped Pokémon may switch (no trap check on the switch path, `:2396-2437`). A sleep or frozen turn, the wake turn included, erases the creature's last move, so Mirror Move fails against it (`core.asm:3351`, `:3361`, comment `:4962`). Full paralysis is a roll below 63 of 256 (`cp 25 percent`, `:3454`; `percent` is `* $ff / 100`, `macros/data.asm:3`). Waived 2026-11-08, revisit when enemy parties or Gen 2 arrive: the binding countdown stays outside this seam, and `ReplacementEndsTrap` is read only on the player's send-out because enemies have no replacement path | Gen 2: `CheckTurn` writes no last-move erase and uses the same 63/256 (`effect_commands.asm:325`); recharge first and no held check (pokecrystal `engine/battle/effect_commands.asm` `CheckTurn`); every lost turn, "is disabled!" included, cancels through `CantMove`; only freeze and flinch clear a recharge (`EndRechargeOpp`, called at `effect_commands.asm:4035`, `:5379`, `:5414`); `ReplacementEndsTrap` true (`engine/battle/core.asm` `NewEnemyMonStatus`); `TrapBlocksSwitch` true (`TryPlayerSwitch` refuses while `wPlayerWrapCount` is set, "can't be recalled", `engine/battle/core.asm:5166-5176`); `DisabledMoveCheckMatchesMoveId` unverified |
| **Fly and Dig out of reach** (`ChargeGrantsSemiInvulnerability`, `HitOnSemiInvulnerable`, `LostTurnEndsSemiInvulnerability`; `BattleState.SemiInvulnerability`) | Fly's and Dig's charge turn sets `INVULNERABLE`, Fly by its effect and Dig by its move number, so Solar Beam, Razor Wind, Skull Bash and Sky Attack stay hittable (pokered `engine/battle/effects.asm:1010-1020`). `Gen1BattleRules` keys on the move name; there is no importer flag. `MoveHitTest` misses against it after Dream Eater's sleep check and Swift's return and before Mist and X Accuracy, with no accuracy roll (`engine/battle/core.asm:5247-5261`): X Accuracy and Struggle miss, and a damaging move has already drawn its crit and damage. A move that never runs the hit test lands: every 0-power move except the Sleep, Poison, Paralyze, confusion, stat-down, Leech Seed and Disable moves, so self-targeting moves (Swords Dance, Recover, Reflect, Substitute), Haze, Roar, Whirlwind and Teleport (`ResidualEffects1`, `core.asm:3124-3127`) and Transform land. Transform's own check is bugged (`move_effects/transform.asm:5-20`): it never fires against the target and fires only for a player-side user that is itself stranded by the glitch; that one-sided case is not replicated (waived 2026-11-09). Bide's release skips the test (`:3528`) and bypasses `AttackAction.Connects`. Mimic and Conversion test the bit themselves and print "But it failed!" (`effects.asm:1221`, `:1245`, `:1272`; `move_effects/conversion.asm:14`), `SemiInvulnerableHit.Fails`. A miss prints the move's usual miss line and keeps its crash, Self-Destruct and lock-in side effects. The engine runs a primary stat-down's Mist check before this one, where pokered runs it after; both print "But it failed!" and draw nothing (waived 2026-11-09, revisit when a generation with a different Mist line is built). Any charge move's release clears the state (`core.asm:3116`, `:5500`), as does a confusion self-hit, which clears every battle-status bit but `CONFUSED` (`:3432`). **The glitch:** full paralysis and "is disabled!" clear only `CHARGING_UP` (`:3463`, `:3650-3660`), so the user stays out of reach until it next completes a charge move or leaves the field; a Solar Beam charge in between keeps it. Disable misses a target that is out of reach, so the "is disabled!" route needs the Disable to land first: a Fly or Dig slot is disabled, then Metronome or Mirror Move calls that move, and its release turn stops at "is disabled!" (the check matches move numbers; `DisableContractTests`). Haze leaves it (`engine/battle/move_effects/haze.asm` never touches the bit) | Gen 2 splits the bit into flying and underground, which is why the state has three values: Gust, Whirlwind, Thunder and Twister hit a flying target and Earthquake, Fissure and Magnitude one underground (pokecrystal `engine/battle/effect_commands.asm` `.FlyDigMoves`, `:1707`+). The rest of Gen 2's rule is unverified |
| **Two-turn PP** (`TwoTurnMovePaysPpOn`; `BattleState.ChargePpSlot`) | `ReleaseTurn`: the charge turn leaves before `DecrementPP` and the release pays (pokered `engine/battle/core.asm:3098-3122`), so a charge lost to full paralysis, a confusion self-hit or "is disabled!" costs nothing. `AttackAction` still pays on every first turn; `TwoTurnMechanic` refunds that payment on the charge to `LockInContext.PpSlot`, the calling Metronome or Mirror Move slot or else the move's own (as `ReloadMoveData`'s `IncrementMovePP` refunds a caller, `:4997-5007`, `:5043-5072`), keeps it in `ChargePpSlot`, and pays 1 from it on the release. Whatever ends the charge clears the slot: `StatusResolver.CancelLockIn`, the "is disabled!" stop and a send-in's fresh `BattleState`. Both sides pay; pokered's foe never pays (`GEN_DIFFERENCES.md`, Status Quirks, not modelled) | `ChargeTurn`: `doturn` runs before `charge`, and `checkcharge` skips it on the release (pokecrystal `data/moves/effects.asm:1193-1197`, `engine/battle/effect_commands.asm:5464-5473`). A called charge move pays once, from the caller: Metronome and Mirror Move pay in their own `doturn` (`data/moves/effects.asm:1141-1145`, `:180-184`), then `ResetTurn` sets `wPlayerCharging` (`effect_commands.asm:6269-6279`), so the called move's `doturn` returns at once (`:954-956`) |
| **Crit, one-hit KO and effectiveness lines** (`SoakedHitPrintsCritAndEffectiveness`, `EffectivenessLineRepeatsOnEveryStrike`, `HitLineWording`) | `true`: a hit a Substitute soaks still prints its crit line and then its effectiveness line, after the Substitute lines (`SoakedHitReport`; pokered `engine/battle/core.asm:3227-3229`, `:5627-5629`); a self-hit or crash prints neither (`:3690`). `Short`: "Critical hit!", "One-hit KO!" (`PrintsOneHitKoLine`), "It's super effective!", "It's not very effective..." (`data/text/text_2.asm`). The crit and OHKO lines share one slot (`wCriticalHitOrOHKO`): an OHKO never prints "Critical hit!", its line needs the Speed check to pass (`engine/battle/move_effects/one_hit_ko.asm`), and it prints before its real effectiveness because the OHKO routine returns into the normal damage path (`:4467-4471`, `:3144-3147`). A fixed-damage move prints no effectiveness: it skips that step and the byte resets each move (`:3085`, `:5480`). The crit line prints only for a multi-hit's first strike, because `PrintCriticalOHKOText` clears its flag (`:3796-3811`) and later strikes don't re-roll: `DamageDealt.PrintsCritLine` is false on a repeated strike under `MultiHitRepeatsFirstStrike`, while `IsCrit` stays true because the strike deals crit damage. `EffectivenessLineRepeatsOnEveryStrike` `true`: effectiveness repeats on every strike (`PrintsEffectivenessLine`) | Gen 2 `true` (pokecrystal `data/moves/effects.asm` `NormalHit`: `applydamage`, `criticaltext`, `supereffectivetext`; `applydamage` tail-jumps to `DoSubstituteDamage`, `engine/battle/effect_commands.asm:3374`, `:3451`, so the script continues); `Long`: "A critical hit!", "It's a one-hit KO!", "It's super-effective!", "It's not very effective…" (`data/text/battle.asm`). Gen 2 `EffectivenessLineRepeatsOnEveryStrike` false: effectiveness only on a multi-hit's first strike (`supereffectivelooptext`) |
| **Jump Kick crash on immunity** (`CrashOnTypeImmunity`) | `true`: Jump Kick / Hi Jump Kick crash on a 0× target as on a miss (pokered `PrintMoveFailureText` crashes on any failure) | Gen 2 `false` (pokecrystal `engine/battle/effect_commands.asm:2225-2227`, `ret z` when the type modifier is 0); Gen 3 `false` (pokeemerald `data/battle_scripts_1.s:859`, no crash on `MOVE_RESULT_DOESNT_AFFECT_FOE`). A miss crashes in every generation |
| **Freeze** | permanent until hit by a damaging Fire move that can burn; the thaw is a side effect after the damage, skipped when the hit faints the target (Gen 1–3, cited: pokered `effects.asm` `CheckDefrost`, pokecrystal `effect_commands.asm:3938`, pokeemerald `MOVEEND_DEFROST` `src/battle_script_commands.c:4257-4263` (`hp != 0`); inline in `AttackAction`). Explosion / Self-Destruct faint the user on a miss in Gen 1–3 (pokecrystal `Selfdestruct`: `selfdestruct` after `checkhit`; pokeemerald `BattleScript_EffectExplosion`: `setatkhptozero` first), so that is inline too | 20%/turn random thaw; any Fire move thaws |
| **Psywave range** (`PsywaveDamageRange(source, side)`, `RollPsywaveDamage`) | `[1, b)` for the player, `[0, b)` for the opponent, b = L + ⌊L/2⌋: only the player's loop rejects 0 (pokered `core.asm` `ApplyAttackToEnemyPokemon` vs `ApplyAttackToPlayerPokemon`), so only the foe can deal 0 | Gen 2 `[1, b)` for both sides (pokecrystal `engine/battle/effect_commands.asm` `BattleCommand_ConstantDamage` `.psywave_loop`); Gen 3+ 50–150% of level (unverified) |
| **AI stat-down handicap** (`StatDownHandicapApplies`, `RollStatDownHandicapFails`) | the opponent's foe-targeting stat-down moves, primary and secondary, fail on a roll < 64/256 in a non-link battle (we have none) (pokered `engine/battle/effects.asm:539-557` `StatModifierDownEffect`). The roll comes first: before the Substitute check, and before accuracy for a primary move, which then prints "But it failed!" (`MoveFailed`); a failed secondary drop is silent (`:712-716`). `AttackAction` passes the attacker's `BattleSide`. `StatDownHandicapApplies` takes the move and `isSecondary` though Gen 1 ignores them, so Gen 2's per-effect exemptions fit without a signature change | Gen 2 keeps it (pokecrystal `effect_commands.asm` `BattleCommand_StatDown` `.ComputerMiss`) but exempts `EFFECT_ACCURACY_DOWN_HIT` and Lock-On, and extends the same roll to the Paralyze/Poison/Sleep moves — a sibling member when Gen 2 is built |
| **Burn/Poison damage** (`BurnDamageDenominator`, `PoisonDamageDenominator`, `BadPoisonDamage`) | 1/16 max HP per turn. Toxic is `max(1, MaxHP/16) × counter`, the 1/16 floored before the multiply (pokered `core.asm:561-591`), with the counter starting at 1 | Gen 2 1/8 for burn and poison, Toxic the same 1/16 × counter (pokecrystal `ResidualDamage`, `core.asm:1033`, `:1045-1055`) |
| **Toxic after a cure** (`RestKeepsBadPoison`, `StatusCureItemClearsBadPoison(alsoHealedHp)`, `BadPoisonScalesBurnAndPoison`) | `true`, `!alsoHealedHp`, `true`: pokered's `BADLY_POISONED` bit sits beside the status byte. Rest (`move_effects/heal.asm:29-37`) and a Full Restore below full HP (`item_effects.asm:1153-1176`) overwrite only the byte, so the bit and the counter survive and a later burn or regular poison is a Toxic tick (`core.asm:546-591`), as is the Leech Seed drain (its own row). The other status cures, and a Full Restore at full HP, clear the bit (`item_effects.asm:888-912`). Ours: `BattleState.ToxicOutlivedStatus` (`STATE_MODEL.md` §2). A new Toxic restarts the counter (`effects.asm:135-139`), inline by Mo's waiver (2026-12-02): it only sets the starting value, and Gen 2 agrees | Gen 2 `false`, `true`, `true`: Rest clears `SUBSTATUS_TOXIC` (pokecrystal `effect_commands.asm:6062-6064`) and so does every status item (`HealStatus`, `item_effects.asm:1448-1454`, `:1600`); a burn or poison still scales while the bit is set (`core.asm:1033-1055`), which Heal Bell can leave behind (`move_effects/heal_bell.asm`). `TestAltProfile` flips the scaling so the seam is falsifiable |
| **Residual (status tick) timing** (`ResidualFollowsOwnAction`, `MenuTurnKeepsMoveOrder`, `ResidualChecksFaintOnlyAtEnd`) | `true`, `true`, `true`: no end-of-turn phase. `Battle`'s queue gives each side a slot, its action and then its own tick (`StatusResolver.ApplyResidual`), unless its foe fainted; any faint stops the queue, so the other side doesn't act and a residual double faint can't happen (`MainInBattleLoop`, `core.asm:413-468`). On a switch or item turn the player's slot is a no-op `ResidualOnlySlot` at the stale selected move's priority and the on-field creature's Speed (`:370-412`). The faint is read only after every tick (`HandlePoisonBurnLeechSeed`, `:525-527`), so a fainted creature still ticks and drains. `TickTurnCounters` stays at turn end. Rationale → `GEN_DIFFERENCES.md` → Status Quirks | Gen 2 `true`, `false`, `false`: the same per-side tick (pokecrystal `ResidualDamage`, `core.asm:891-954`), the player's menu slot first (`DetermineMoveOrder`, `:477-480`), a faint read before and between ticks (`:1010`, `:1061`); only Leftovers, weather and Future Sight wait for the turn end. `TestAltProfile` runs the end-of-turn branch |
| **Special stat** | one combined **Special** stat for both offense and defense | split into Sp. Atk / Sp. Def (Gen 2) |
| **XP on faint** (`Experience` → `ExperienceFormula`) | one gen-blind integer pipeline, every step floored: `y = Split(baseExp, s)` → `x = ⌊y × L_foe / LevelDivisor⌋` → each listed boost in order, `x + ⌊x/2⌋`. The terms are the `ExperienceRules` record: Gen 1 is `LevelDivisor` 7, `Split = Yields`, `Boosts = [Trainer]` (pokered `engine/battle/experience.asm` `:65-68`, `BoostExp :328`; the traded boost `:82` never applies, as there is no OT). Gen 2 has the same order and adds Lucky Egg after Trainer (pokecrystal `engine/battle/core.asm` `GiveExperiencePoints`) | each generation sets its own terms; a term no built generation uses is added with that generation |
| **XP participant divisor** (`ExperienceRules.Split`, `ExperienceFormula.YieldDivisor`) | `Yields`: the foe's base-exp yield **and its five base stats** are each divided by `s`, the Pokémon sent out that have **not** fainted, **before** the formula, so a remainder is lost (pokered `DivideExpDataByNumMonsGainingExp :294-326`; skipped when `s ≤ 1`). Wild L10 Pidgey (55) with two participants: 38 each, not ⌊78 / 2⌋ = 39. The same divisor reaches `IStatCalculator.AwardStatExp`. The caller excludes fainted participants first; a mutual KO can leave a count of 0, and then nobody is paid | `None` pays every participant the whole award and yield (`TestAltProfile` uses it as the seam's probe) |
| **Already-confused announcement** (`RedundantConfusionAnnouncement`) | `FailedGeneric`: a dedicated confusion move (Confuse Ray, Supersonic) on a confused target prints "But it failed!" (pokered `ConditionalPrintButItFailed`). The counter is never re-rolled (pokered checks the CONFUSED bit first), which is gen-agnostic and inline in `ConfuseEffect`; a secondary confusion on a damaging move fails silently and never consults this | `AlreadyConfused`, "… is already confused!" (Gen 3+, unverified); the engine arm and `ConfusionAlready` event exist and are pinned by a test |
| **Confusion's ending turn** (`ConfusionEndTurnPrintsConfusedLine`) | `false`: the pre-move check decrements the counter first; at 0 it clears `CONFUSED` and prints only `ConfusedNoMoreText`, with no "is confused!", no animation and no self-hit roll, and the creature goes on to the later checks (pokered `engine/battle/core.asm:3412-3419`, enemy side `:5752-5759`). `StatusResolver.ConfusionStops` emits `ConfusionMessage` on a non-ending turn only | Gen 2 the same (pokecrystal `engine/battle/effect_commands.asm:242-252`). No generation checked prints both lines; the member exists because battle logic always sits on a seam, and `TestAltProfile` sets it `true` |
| **Confusion self-hit** (`ConfusionSelfHitPercent`, `ConfusionSelfHitPower`, `ConfusionSelfHitRollsVariance`, `ConfusionSelfHitUsesFoeReflect`) | 50%; a power-40 typeless physical hit with the user as both attacker and defender: its staged Attack (Burn halves it) against its staged Defense, no crit, no STAB, no type chart, and **no damage variance**. **The foe's Reflect doubles the Defense; the user's own does nothing** (pokered `engine/battle/core.asm:3672-3714` `HandleSelfConfusionDamage` puts the user's Defense in the foe's slot, then `GetDamageVarsForPlayerAttack` checks the foe's Reflect bit, `:4044-4055`; enemy side `:5771-5815`, `:4161`). `DamageCalculator.CalculateConfusionDamage(user, foe, rules)` runs the shared stat-and-base step of the damage formula (`ComputeBaseDamage`); `StatusResolver.CanAct` gets the foe from `Battle` (`attack.Target`), and with no foe no screen applies. | Gen 2: the user's **own** Reflect and no variance; stages and Burn still apply (pokecrystal `engine/battle/effect_commands.asm:602-611`, `:2864-2898`, `:4778-4797`). A Gen 2 bug lets a type-boosting item and a selected Self-Destruct/Explosion affect the self-hit (`:2902`); not seamed until a Gen 2 sprint |
| **Stat-cap announcement** (`StatStageCapAnnouncement`) | `NothingHappened`: a primary stat move on a stat at ±6, or on a staged stat at its clamp (`StatChangeFailsAtTheStatClamp`, Staged stats), prints "Nothing happened!" (pokered `PrintNothingHappenedText`); a secondary drop stays silent. The ±6 clamp itself is gen-agnostic | a named "won't rise/drop anymore!" line (Gen 3+, unverified). No enum member exists for it: one is added with its engine arm when a generation needs it |
| **Failure announcements** (`OneHitKoFailureAnnouncement`, `ForceFleeTrainerFailureAnnouncement` → `MoveFailureAnnouncement`, mapped to an event by `MoveFailureEvents.For`) | both `Unaffected` (`MoveUnaffected`, with a `Cause`). A failed OHKO prints `_UnaffectedText` "<TARGET>'s unaffected!" (pokered `core.asm:3718-3734` `PrintMoveFailureText`, `wCriticalHitOrOHKO` = `$ff`); it is not a miss and draws no accuracy roll. Roar/Whirlwind in a trainer battle prints `_IsUnaffectedText` "<TARGET> is unaffected!" (`effects.asm:847-854`). The other members: `Missed` (`MoveMissed`), `DoesntAffect` (`MoveHadNoEffect`, "It doesn't affect <TARGET>!", `_DoesntAffectMonText`, type immunity only) and `DidntAffect` (`MoveDidntAffect`, "It didn't affect <TARGET>!", `_DidntAffectText`, `effects.asm:1416-1423`: the failed wild Roar and the two status-move rows below) and `Failed` (`MoveFailed`, "But it failed!": row "Heal failure") and `Evaded` (`MoveEvaded`, "<TARGET> evaded attack!", `_EvadedAttackText`, `data/text/text_3.asm:254-257`: row "Leech Seed failure") | Gen 2 OHKO the same (pokecrystal `GetFailureResultText :2211-2214`); Gen 2 Roar force-switches instead (`BattleCommand_ForceSwitch`), so its member changes with that mechanic |
| **Leech Seed drain** (`LeechSeedDrainDenominator`, `LeechSeedDrainUsesToxicCounter`) | 1/16 max HP, the same number as Poison but its own member. On a badly poisoned creature the drain is a Toxic tick: it reads and advances the counter, which so rises twice a turn (`_DecreaseOwnHP`, `core.asm:546-591`). The seeder heals the full computed drain, capped at its max HP (`:618-666`) | Gen 2 a flat 1/8, no counter (pokecrystal `ResidualDamage`, `core.asm:1079`) |
| **Counter** (`CounterQualifies`, `CounterDamage`, `SkipsMoveSelection`) | pokered `HandleCounterMove` (`core.asm:4547-4610`): Counter misses if the foe's **selected** move is Counter, or the foe's **loaded** move has 0 power or isn't Normal or Fighting, or the shared last damage (`wDamage`, our `LastDamage`) is 0; otherwise it deals 2× that value, capped at 65535 (`:4594-4604`). The two halves of the foe's record are refreshed apart, in `Battle`'s per-side `MoveRecord`, which a switch keeps: the selection when the foe picks (the player's move menu, `:2869`; the enemy's choice each turn; a Metronome or Mirror Move call overwrites it, `:4980`), the loaded move once the move passes the status checks (`GetCurrentMove`, `:3091-3095`, `:5488`; the player's menu also loads it, `:2901`, except for Struggle, which bypasses the menu). An asleep, frozen or recharging creature skips selection on both sides (`:310-312`, `SelectEnemyMove` `:2938-2947`; pokered's other early returns, Rage, a charge, Thrash, a trap and Bide, re-pick the same move in ours), so its pick that turn writes nothing (`SkipsMoveSelection`). So a fully paralysed foe keeps its previous move's power and type, a miss (the value zeroed, `:5330`) or a 0-power move leaves nothing to answer, a hit on the user's Substitute is answered, and a foe's Counter makes both miss. Fixed-damage moves and Counter have power 1 in pokered, so they count as powered (`Gen1BattleRules.HasGen1Power`); it differs from pokered's data only on Night Shade (power 0), which Counter rejects by type anyway, and a real-data test pins it for every Normal and Fighting move. Bide has power 0 until its release, which sets it to 1 (`:3508-3509`, the enemy's `:5883-5884`), so Counter answers the release and misses on the earlier turns: `BideMechanic` sets `MoveRecord.BideReleased`, the next loaded move clears it, and `CounterQualifies` receives it. Its −5 priority is move data; immunity is `FixedDamageChecksTypeImmunity` | keyed on the move's physical category (Gen 2+, unverified); that needs the engine to record the last hit's `AttackType` |
| **Disable's target move** (inline in `DisableEffect`, **not yet a seam**) | a random move with PP left; the duration is the seam's `RollDisableTurns` | Gen 3+ disables the target's last-used move (unverified); a seam member is added when a generation needs it |
| **Conversion** (inline in `ConversionEffect`, **not yet a seam**) | the user copies the target's types | Gen 2+ changes the user's type to one of its own moves' types (unverified) — a different mechanic, so a seam is designed with that generation |
| **Rage** (`RageAttackStagesPerHit`, `RageStartsBeforeHitTest`, `RageBuildsOn`, `FlinchesSurviveTurnEnd`) | +1 Attack stage per build; at +6 the build is silent, and at a staged Attack of 999 it says "Nothing happened!" (Staged stats). pokered's `HandleBuildingRage` is the last step of every strike that passed the hit test while the target has HP (`core.asm:3236-3243`, enemy `:5643`, `:4913-4953`): after the always-happen effects (drain, recoil, the Explosion faint, Pay Day; `data/battle/always_happen_effects.asm`), before the secondary effects, and again for each strike of a multi-hit move. `RageBuildsOn(trigger, move)` is true in Gen 1 for `Strike`, `LaterStrike` (a multi-hit strike after the first, asked besides the strike's own trigger), `SoakedStrike` (no Substitute check), `MissedSelfDestruct` (a missed or type-immune Explosion still reaches it, `:3222-3225`) and `ZeroPowerMove` when the move is Disable, the one 0-power move outside `ResidualEffects1/2`, which reaches the build before `DisableEffect`'s own hit test. Bide's release builds when it deals damage (`BideEffect` zeroes the move effect, `effects.asm:780-781`; `core.asm:3508-3528`) and a landed Counter builds (`:3141-3142`). In `AttackAction`, `DealDamageToTarget` marks a pending strike and `BuildRageAfterStrike` consumes it: per strike in the multi-hit loop, after a single strike's damage and Struggle's recoil, after the post-damage effects (Counter), after Bide's release and a binding replay; `ApplyFailedHitSideEffects` builds for the missed Explosion and the status-move path for `ZeroPowerMove`. Counter is the only post-damage effect that deals damage (`CounterEffect`); a new one would build after the secondary effects, not at its strike, so it needs its own call. Recoil moves and Pay Day apply after the secondary effects in ours, so their line follows the build (`GEN_DIFFERENCES.md` → Rage). `FlinchesSurviveTurnEnd(player)`: pokered skips both sides' flinch reset while the **player** rages or owes a recharge (`core.asm:293-300`), so `Battle` clears both flinches at turn end only when it is false; the recharge half is unreachable in Gen 1, since a flinch clears the recharge (`effects.asm:992-993`). `RageStartsBeforeHitTest` `false`: the lock starts only after the damage (pokered `RageEffect` in the `AlwaysHappenSideEffects` dispatch, which a miss or type immunity skips), through `ILockInMechanic.OnConnect`; a Substitute break cancels it too (`SubstituteBreakCancels`) | Gen 2 checked in pokecrystal: `BattleCommand_BuildOpponentRage` runs after each strike with no Substitute check but returns on a miss, so a missed Explosion builds nothing (`effect_commands.asm:2422-2449`), and Disable's script has no build (`data/moves/effects.asm:1163-1169`); it raises a rage counter, not Attack. The flinch reset is skipped only for a player recharge (`engine/battle/core.asm:581-583`). The lock's start is unverified |
| **Recover / Soft-Boiled** (`RecoverHealFraction`) | 1/2 max HP | — |
| **Heal failure** (`HealFails`, `HealFailureAnnouncement`) | Recover, Soft-Boiled and Rest fail when pokered's two-byte compare reads zero (`engine/battle/move_effects/heal.asm` `HealEffect_`): `cp [hl]` on the high bytes only sets the carry (borrow = HP's high byte below max's), then `sbc [hl]` subtracts the low bytes with it and `jp z` fails. So the move fails at full HP and, when the high bytes differ, whenever HP's low byte is max's low byte + 1 (mod 256): 255 or 511 below max (max 300 at HP 45 fails). With equal high bytes only full HP fails, so max 511 at HP 256 (255 below) still heals. Modelled exactly in `Gen1BattleRules.HealFails`. A failure prints "But it failed!" (`.failed` → `PrintButItFailedText_`): `Failed` → `MoveFailed`. `HealEffect.FailsAndAnnounces` is the one check both effects use | full HP only, both bytes compared (pokecrystal `effect_commands.asm` `BattleCommand_Heal`, `CompareBytes`, `c = 2`); prints "HP is full!" (`HPIsFullText`), a member added with Gen 2 |
| **Already-active failure** (`AlreadyActiveFailureAnnouncement`) | `Failed`: Reflect, Light Screen, Mist or Focus Energy used while its flag is set prints "But it failed!" and changes nothing (pokered `engine/battle/move_effects/reflect_light_screen.asm:29-33`, `mist.asm:14-15`, `focus_energy.asm:14-17`). Guard Spec. and Dire Hit set the same flags (`engine/items/item_effects.asm:1614-1636`), so the move fails after its item too. `MoveFailureEvents.EmitAlreadyActive` emits it | the same line (pokecrystal `engine/battle/move_effects/mist.asm:11-13`, `focus_energy.asm:11-13`, `effect_commands.asm:6186-6188`) |
| **Status by type** (`CanReceiveStatus`) | A damaging move's secondary freeze, burn or paralysis is skipped whenever the move's type matches either target type, before the chance roll (pokered `FreezeBurnParalyzeEffect`, `effects.asm:194-212`, enemy side `:256-267`): Ice moves can't freeze Ice-types, Fire moves can't burn Fire-types, Electric, Normal and Ghost moves can't paralyze Electric-, Normal- and Ghost-types (Thunderbolt, Body Slam, Lick). A secondary poison skips a Poison-type whatever the move's type (`PoisonEffect`, `:94-98`). Pure status moves don't read this member (`PureStatusMoveCanAffect`) | more immunities (unverified) |
| **Status-move type check** (`PureStatusMoveChecksTypeImmunity`) | only Thunder Wave (a Ground-type is immune); Confuse Ray, Glare, Growl, sleep moves and Disable ignore type. The implementation keys on the move, not a target direction, so **any move returning true must be foe-directed** (the result is applied against the target's type) | status moves respect immunity generally from Gen 2 (unverified) |
| **Roar / Whirlwind vs a non-escapable foe** (`ForceFleeFailsVsTrainer`) | `true`: in a trainer battle the move fails, "… is unaffected!" (pokered `IsUnaffectedText`). Non-escapable is a run-layer fact (`MoveEffectContext.BattleEscapable`: Elite and Boss encounters, the trainer analog). The trainer-battle line is the seam's `ForceFleeTrainerFailureAnnouncement` (row "Failure announcements") | forces a switch instead (Gen 2+, unverified); no force-switch path exists, and one is built with that generation |
| **Roar / Whirlwind in a wild battle** (`ForceFleeSucceeds`, `ForceFleeWildFailureAnnouncement`) | succeeds outright when the user's level is at least the target's; otherwise only when `rand[0, user + target] >= target / 4` (integer quarter). The same roll for either side's user (pokered `effects.asm:810-888` `SwitchAndTeleportEffect`). Lv10 against Lv50: a roll of 12 or more out of 0–60 succeeds. A failure prints `_DidntAffectText` "It didn't affect <TARGET>!" (`PrintDidntAffectText`, `:837`): `DidntAffect` → `MoveDidntAffect` | the same roll (pokecrystal `effect_commands.asm:4976-4991`); a failure prints "But it failed!", a member added with Gen 2 |
| **Status-move no-op line** (`StatusMoveNoOpAnnouncement`) | `DidntAffect`: a pure status move on a foe that already has a major status (other than a sleep move on a sleeping foe, which prints "already asleep!"), or any pure status move `PureStatusMoveCanAffect` rejects (Poison Powder / Poison Gas / Toxic on a Poison-type), prints `_DidntAffectText` (`SleepEffect` `effects.asm:42-51`, `PoisonEffect` `:87-98` → `:155-162`, `paralyze.asm` `ParalyzeEffect_` `.didntAffect`). Thunder Wave on an unstatused Ground-type is type immunity instead (`.doesntAffect`), printed by the type-immunity path. The status check comes before the Ground check and the hit test (see Pre-hit checks). A damaging move's secondary status stays silent | unverified |
| **Status-move miss line** (`StatusMoveMissAnnouncement`) | `DidntAffect`: a 0-power move skips the main `MoveHitTest` (`core.asm:3145`); the Sleep, Poison and Paralyze effects roll it themselves and print `_DidntAffectText` on a miss (`effects.asm:53-57`, `:108-113`, `paralyze.asm` `.hitTest`). `AttackAction.Connects` uses it for a missed `BaseDamage == 0` move with a `StatusEffect`; a missed confusion, stat-down, Disable or Mimic move uses `PrimaryEffectFailureAnnouncement` (see Pre-hit checks; Disable's `.moveMissed` and Mimic's `.mimicMissed` are `PrintButItFailedText_`, `effects.asm:1365-1368`, `:1273-1274`). `DisableEffect` uses it too when the target already has a disabled move or has no PP left, which jump to the same label (`:1299-1303`, `:1338`; in pokecrystal all of Disable's failures share `.failed`, `move_effects/disable.asm:69-70`) | unverified |
| **Rampage turns** (`RampageRepeatAnnouncement`, `RampageEndAnnouncesConfusion`, `RampageEndOverwritesConfusion`) | `ThrashingAbout`, `false`, `true`. A repeat turn of Thrash or Petal Dance prints `ThrashingAboutText` "<USER> is thrashing about!" and jumps to `PlayerCalcMoveDamage` (`core.asm:3134`), past `DisplayUsedMoveText` (`:3118`), so there is no "used" line; the hit still animates (pokered `.ThrashingAboutCheck`, `core.asm:3531-3552`). `RampageMechanic.OnCommit` emits `RampageContinues` and returns `LockInFlow.ProceedUnannounced`, and `AttackAction` skips `MoveUsed` and the last-move record (*Mirror Move*). When the counter reaches 0 the lock ends, `CONFUSED` is set with no text, and a fresh 2–5 counter is written even over a running one (`:3545-3550`). `OnTurnEnd` sets it after the final attack, not before it as in pokered: nothing reads it in between | Gen 2 `UsedMove`, `false`, `true`: `checkrampage` comes before `usedmovetext`, so "used" prints every turn (pokecrystal `data/moves/effects.asm:811-816`); the end confuses silently with a fresh counter (`engine/battle/effect_commands.asm:4888-4920`) |
| **Teleport** (`TeleportFailureAnnouncement`; reuses `ForceFleeFailsVsTrainer`, `ForceFleeSucceeds`, `RunsHitTest`) | `Failed`: the same routine as Roar (`SwitchAndTeleportEffect`, `effects.asm:810-911`) with the user fleeing; every failure, a failed level roll or a trainer battle, jumps to `PrintButItFailedText_` (`:836-838`, `:852-854`), the enemy's through `ConditionalPrintButItFailed` (`:896`), which prints because `wMoveDidntMiss` is 0 for a residual effect (`core.asm:5477`). `TeleportEffect` sets the user's `FledFromMove`. The flee line is worded by `CreatureFled.MoveName` in the client, as pokered branches on the move number (`:903-909`) | Gen 2 Teleport escapes a wild battle under its own rule (unverified); a member is added with that generation |
| **Hit test** (`RunsHitTest(Attack)`) | Whether the move reaches `MoveHitTest`; `AttackAction.Connects` rolls accuracy only when it does, and `HitOnSemiInvulnerable` reads the same member for the out-of-reach miss. `ResidualEffects1` jumps straight to its effect (`core.asm:3124-3128`) and any other 0-power move skips the test after `CalculateDamage` (`:3144-3146`). `true` for a damaging or set-damage move, a pure status move, a foe stat-down, Confusion, Leech Seed, Disable, Counter and Mimic (each calls `MoveHitTest`: `effects.asm` :53, :108, :571, :1124, :1207, :1288; `core.asm:4608`; `paralyze.asm:29`; `leech_seed.asm:2`); `false` for Roar/Whirlwind/Teleport, Recover, Rest, Haze, Mist, Focus Energy, the screens, Substitute, Conversion, Transform, Splash and every self stat-up, so Whirlwind's 85 accuracy is never rolled and an evasive foe can't make Recover miss. A skipped roll can't zero `LastDamage` either. `Gen1BattleRules.HitOnSemiInvulnerable` reads its own `RunsHitTest`, so a profile that overrides `RunsHitTest` must also answer `HitOnSemiInvulnerable` (deferred by Mo 2026-11-26 until a real second profile) | Self-targeting effect scripts carry no `checkhit` (pokecrystal `data/moves/effects.asm`), but Roar/Whirlwind do (`ForceSwitch :834-840`) and Teleport doesn't (`:2034-2039`) |
| **Leech Seed failure** (`LeechSeedFailureAnnouncement(LeechSeedFailure)`) | `Evaded` for every cause: a miss, a Grass target and an already-seeded target all jump to `.moveMissed` and `EvadedAttackText` (`leech_seed.asm:2-32`); the hit test runs before the Grass check, so a Grass target still draws the roll | `Evaded` for a miss, a Substitute or an already-seeded target; `DoesntAffect` for a Grass target (pokecrystal `engine/battle/move_effects/leech_seed.asm`, `.grass` → `PrintDoesntAffect`); Gen 1's seed passes a Substitute, so the Substitute cause is a new `LeechSeedFailure` member when a Gen 2 profile lands |
| **A flee ends the turn** (`FleeEndsTurnImmediately`) | `true`: `MainInBattleLoop` returns as soon as `wEscapedFromBattle` is set, after either side's action (`core.asm:419-421`, `:430-432`, `:443-445`, `:457-459`). `Battle` breaks out of the action loop and skips the turn counters and residuals, so the other side never acts and the Roar user's own poison never ticks. When the slower side flees, the faster side's own tick has already run in its slot (row "Residual (status tick) timing") | `true`: `Battle_PlayerFirst`/`Battle_EnemyFirst` `ret nz` on `wForcedSwitch` (pokecrystal `core.asm`) |
| **Menu action before the foe's choice** (`MenuActionResolvesBeforeFoeChoice`) | `true`: the player's switch or item runs inside the battle menu, before the enemy picks its move (pokered `engine/battle/core.asm:305`; the bag's `UseBagItem` calls `UseItem` at `:2240`, `:2248`; the turn-taken check at `:323-325`; `:338-339` `SelectEnemyMove`), so the foe's input and the trainer AI see the switch-in, or the cured, healed or boosted creature; `Battle` executes the `SwitchAction` or `ItemAction` before `SelectMoveAsync` and queues only the enemy's attack. `false` queues the menu action with the foe's move, and a switch repoints that move onto the switch-in (`AttackAction.Retarget`) | Gen 2 likely `false` for a switch: Pursuit hits the Pokémon being switched out, so the foe commits first (unverified against pokecrystal); the item case is unverified. If pokecrystal splits the two, the member splits into a switch and an item member (user ruling 2026-11-15) |
| **A failed item use spends the turn** (`FailedItemUseSpendsTurn`) | `false`: `ItemUseNoEffect` → `ItemUseFailed` zeroes `wActionResultOrTookBattleTurn` and `UseBagItem` returns to the bag (`jp z, BagWasSelected`, pokered `engine/battle/core.asm`, `engine/items/item_effects.asm`). `Battle` checks `ItemAction.CanUse()` straight after `BuildPlayerActionAsync`; a refused use emits `ItemUseFailed` and re-emits `TurnStarted` for the same turn, so nothing (trap countdown, trainer AI, the foe's choice) sees the attempt. `true` keeps the use as the turn: `ItemAction.ExecuteAsync` refuses it and the foe acts | Unverified against pokecrystal |
| **Which states skip the battle menu** (`SkipsBattleMenu`) | Rage, a Hyper Beam recharge, Thrash/Petal Dance and a charging move skip `DisplayBattleMenu` (pokered `engine/battle/core.asm:293-304`); a Bide user and a binder see the menu and only move selection is skipped (`:313-316`), so FIGHT continues the locked move (`TurnStarted.FightContinuesLock`; the client sends FIGHT at once). `Battle.BuildPlayerActionAsync` and `CanSwitchThisTurn` read the member, so SWITCH is offered exactly when the menu shows. On a skipped recharge turn the action carries the last-used move and the recharge check stops it. An item turn under Bide never runs `OnCommit`, so Bide doesn't count down (`ExecutePlayerMove` exits on the turn-used flag, `:3085-3087`); a binder's item turn is the next row; a switch-out zeroes the side's battle status (`SendOutMon`, `:1744-1749`; `ram/wram.asm:1279-1285`), ending the lock (`ReplacementEndsTrap`, `ResetBattleState`) | Unverified against pokecrystal |
| **A binder's item turn counts the trap down** (`ItemTurnCountsDownTrap`) | `true`: `UseBagItem` decrements `wPlayerNumAttacksLeft` after a successful use and clears `USING_TRAPPING_MOVE` at 0 (pokered `engine/battle/core.asm:2261-2268`), before `SelectEnemyMove` reads the bit (`:2949-2955`); so an item on the last trap turn frees the foe that turn. `Battle.CountDownTrapOnItemTurn` runs the victim's `TickTurnCounters` before the foe's choice and skips it at turn end. `false` counts down only at turn end, holding the foe that turn | Unverified against pokecrystal |
| **Bide's turns** (`RollBideTurns`, `BideAnnouncement`) | 3–4 turns, the first and the release included: `BideEffect` sets a counter of 2–3 on the first turn (pokered `engine/battle/effects.asm:764-789`) and `.BideCheck` first decrements it on the next one, releasing at 0 (`core.asm:3481-3503`, the enemy's `:5856-5880`). The first turn prints "used BIDE!" through the normal path and records the move; a store turn is `Silent`; the release is `UnleashedEnergy`, "<USER> unleashed energy!" in place of "used" (`:3506-3507`), then the miss line if nothing was stored. `BideMechanic.OnRelease` sets the lock up after the "used" line; `OnCommit` counts the later turns, emits the seam's line and returns `Halt` on a store turn or `ProceedUnannounced` on the release | Gen 2: the same 3–4 turns and release line, `StoringEnergy` on a store turn (pokecrystal `engine/battle/move_effects/bide.asm:13-21`, `:65-68`, `:88-92`) |
| **What Bide stores** (`BideAccumulation`; `LastDamage`) | `LastDamageOnOwnTurn`: `.BideCheck` adds `wDamage`, the last damage either side's move produced, on each of the Bide user's own turns, store and release (pokered `engine/battle/core.asm:3482-3500`, the enemy's `:5856-5880`). `Battle` owns one `LastDamage` for both sides; `AttackAction` zeroes it as a move starts (unless `SkipsDamageCalculation`) and `DealDamageToTarget` writes each hit (the HP lost on an overkill, `DrainAndRecoilUseHpLost`), a hit on a Substitute included; the confusion self-hit and a Jump Kick crash (1, `:3745-3772`) write it (`HandleSelfConfusionDamage`, `:3672-3700`); Bide's first turn zeroes it and `BideMechanic.OnCommit` adds it on each later turn. So a foe's turn that writes nothing counts the previous hit again, a multi-hit move counts one hit (damage is computed once, `:3252`), and an item turn loses a hit. `EachHitTaken` stores each hit as it lands (`AttackAction.AccumulateBideDamage`) | Unverified against pokecrystal |
| **Which moves skip the damage calculation** (`SkipsDamageCalculation`) | pokered's `ResidualEffects1` (`data/battle/residual_effects_1.asm`, checked at `core.asm:3124`): Conversion, Haze, Roar/Whirlwind/Teleport, Mist, Focus Energy, Confuse Ray/Supersonic, Recover/Softboiled/Rest, Transform, Light Screen, Reflect, the status-only poison and paralysis moves, Substitute, Mimic, Leech Seed, Splash; and Counter, whose `HandleCounterMove` returns before the damage calc (`:3141`), so a failed Counter leaves the value and a hit writes double. They leave `LastDamage` as it was; any other move zeroes it as it starts (`GetDamageVarsFor*Attack`, `:4031`, `:4144`), so a sleep or stat-down move counts 0. A fixed-damage move skips that zero in pokered (`SetDamageEffects`) but sets the value on a hit and a miss zeroes it, the same net result | Unverified against pokecrystal |
| **A miss zeroes the last damage** (`MissZeroesLastDamage`; `LastDamage`) | `true`: `MoveHitTest`'s `.moveMissed` clears `wDamage` (pokered `engine/battle/core.asm:5328-5332`), and the status effects that skip the damage calc call it themselves (`PoisonEffect` `effects.asm:106-113`, `ParalyzeEffect_` `move_effects/paralyze.asm:27-33`, `SleepEffect` `effects.asm:52-57`), as does a Counter that passed `HandleCounterMove`. `AttackAction.Connects` zeroes `LastDamage` in its `missed` branch, which a move reaches only after its pre-hit checks (already statused, type immunity, Substitute), so those failures and a Counter that fails its checks leave the value, as in pokered. A Mist block zeroes it in pokered (the check sits inside `MoveHitTest`, `core.asm:5266-5286`); ours zeroes it because a stat-down move is not in `SkipsDamageCalculation` and so zeroes the value as it starts, as do the damaging moves' miss paths outside its `missed` branch (Dream Eater on an awake target, OHKO failure, the type-zeroed miss). So a Bide user stores 0 for a foe's missed Poison Powder or Thunder Wave. `false` leaves the value on a miss | Unverified against pokecrystal |
| **An overkill records the HP lost** (`DrainAndRecoilUseHpLost`; `LastDamage`) | `true`: a hit larger than the target's HP rewrites `wDamage` to the HP it had (pokered `engine/battle/core.asm:4703-4712` `ApplyDamageToEnemyPokemon`, the player's side alike), and drain (`move_effects/drain_hp.asm`), recoil and Struggle (`move_effects/recoil.asm:10-25`) read `wDamage`. `DealDamageToTarget` records `min(damage, HP)` in `LastDamage`, and `ResolveDamage` sums the recorded value for drain, `RecoilEffect` and Struggle recoil; the confusion self-hit and a crash cap the same way (`HandleSelfConfusionDamage` ends in `jp ApplyDamageToPlayerPokemon`; `SelfInflictedDamage.Apply` returns the recorded value), unless they land on the foe's Substitute. `EachHitTaken` Bide adds the recorded value too. The `DamageDealt` amount stays the computed damage. A hit on a Substitute records the full damage, broken or not (`AttackSubstitute`, `:4873-4875`), but a break cancels drain and recoil (`SubstituteBreakCancels`), so the full value reaches only Counter and Bide. `false` records the full damage | Gen 2 `true`: pokecrystal `DoEnemyDamage` / `DoPlayerDamage` cap `wCurDamage` the same way (`engine/battle/effect_commands.asm`), and `BattleCommand_Recoil` reads it |
| **A drain leaves its heal as the last damage** (`DrainHealIsLastDamage`; `LastDamage`) | `true`: `DrainHPEffect_` halves `wDamage` in place for the heal, minimum 1 (pokered `engine/battle/move_effects/drain_hp.asm:2-12`), so a Bide user hit by a faster Absorb, Mega Drain or Leech Life stores half the hit (`.BideCheck`, `core.asm:3485-3496`). `ResolveDamage` sets `LastDamage` to the heal. Counter can't answer a drain move (none is Normal or Fighting), so Bide is the only reader. `false` leaves the hit | Gen 2 `false`: pokecrystal `SapHealth` halves into `hDividend` and leaves `wCurDamage` |
| **Who picks what Mimic copies** (`MimicPickFor`, `MimicCanCopy`; `MimicPick`) | `UserChooses` for the player, `RandomSlot` for the opponent: the player's Mimic opens a menu of the foe's moves with no cancel (pokered `engine/battle/effects.asm:1244-1261`; `core.asm:2508-2519` `.mimicmenu`, Up/Down/A only at `:2553-2556`), the enemy's retries `BattleRandom & 3` until it lands on a filled slot (`effects.asm:1224-1234`). `MimicCanCopy` is `true` for every move, Mimic included. `AttackAction.ChooseMimicMoveAsync` asks after the hit test and the `INVULNERABLE` check (`:1207`, `:1222`, `:1246`), emitting `MimicChoiceOffered` and awaiting `IBattleInput.ChooseMimicMoveAsync`; `MimicEffect` writes the move into the slot and keeps Mimic's PP (only the move id is written, `:1262-1267`). A copy that finds nothing to copy prints "But it failed!" (`:1274`) | Gen 2 reportedly copies the target's last-used move (unverified against pokecrystal); not modelled |
| **What Metronome can call** (`MetronomeCanCall`) | Any move but Metronome and Struggle, Mirror Move included: `MetronomePickMove` rerolls 0, Metronome and anything from Struggle up (pokered `engine/battle/core.asm:5013-5035`). `AttackAction` filters its move pool through it and draws once over what passes. A called Mirror Move copies the foe's last move or fails as Mirror Move does, and a Mimic it calls writes into the Metronome slot, the outermost calling slot | Gen 2 rejects a longer list (unverified against pokecrystal) |
| **Mirror Move** (`MirrorMoveCanCopy`, `SendOutClearsBothLastMoves`) | Mirror Move copies the foe's `LastMoveUsed`, pokered's `w*UsedMove`, which `UsedMoveText` writes on every announcement (`engine/battle/used_move_text.asm:9-18`). A turn that prints no "used" line (a Thrash or binding repeat, Bide's store turns and release) writes nothing, so a record erased mid-lock stays empty. Metronome, Mirror Move and Struggle record themselves, and a called move overwrites its caller. `MirrorMoveCopyMove` fails only on none or Mirror Move (`core.asm:4981-4984`), so a failed Mirror Move stays recorded and a foe's Mirror Move then fails, and a copied Struggle runs as the user's own Struggle. A copied lock-in move runs in full on the copier: Bide starts a fresh commitment, and Fly or Dig charges, then releases through the normal lock-in path. Any send-out zeroes both sides' record (`SendOutMon` `:1741`, `EnemySendOutFirstMon` `:1303`; `Battle.BringInMember`). A sleep or frozen turn's erase is under Pre-move checks | Unverified against pokecrystal |

> **Roguelite XP tuning (not a seam change).** `RunRules` is a separate game-balance-dials bag, not part of
> `IBattleRules`. Two dials sit on it: a level-aware **XP multiplier** and a **bench XP share** paid to living
> members who never took the field. Both are no-ops by default (`RunRules.Default`) and only active on the web
> run. The **participant split** is a term of the seam (`ExperienceRules.Split`) — `Battle` only decides *who*
> participated, which is gen-invariant, and passes the count in. The bench share is not a Gen-1 mechanic at all
> (no cartridge pays a creature that wasn't sent out). **Composition in `Battle`** (user ruling 2026-10-31: the
> XP is the gen-exact base × the game's value): each participant's award is `ExperienceFormula.Award(…, s)` × the
> `RunRules` multiplier; the bench bonus, `⌊ExperienceFormula.Award(…, 1) × multiplier × BenchXpShare⌋` XP with the
> full Stat Exp yield, goes to every living member, participants on top of their split (user ruling 2026-10-31).
> Stat Exp has no game multiplier. Neither system reads the other, so a generation swap and a
> balance retune stay independent.
> Full tuning values and rationale → `STATE_MODEL.md`;
> `docs/TODO_ARCHIVE.md` → *Reward Visibility & XP Pacing* (the multiplier anchors and pacing target) and →
> *Participation XP* (the participant-split decision).

The Special-stat split is a good illustration of the seam doing its job. Rather than the
damage formula knowing about generations, `IBattleRules` picks the stat with **`OffensiveStage`**
and **`DefensiveStage`** (a `StageStat`):

```csharp
// Gen1BattleRules: Physical → Attack/Defense; Special → the single combined Special stat.
public StageStat OffensiveStage(AttackType moveType) =>
    moveType == AttackType.Physical ? StageStat.Attack : StageStat.Special;
```

A `Gen2BattleRules` would return `SpAtk` / `SpDef` here, and `DamageCalculator` — which reads that stat stored
(`StoredStats.Of`), or `rules.CritStat(...)` on a crit — wouldn't change at all. The same selector picks the **stat
stage**, read with `StatStages.Of`: Gen 1 returns Attack/Defense for Physical and the single Special stage for both sides on
Special (pokered `af51989` `ram/wram.asm:550`/`:572`, one Special mod per side); Gen 2 would return
SpAtk/SpDef once `StatStages` grows those stages (the state split: `TODO.md` §4.4).

### Stat calculation (`IStatCalculator`)
The formulas that turn base stats + per-individual values into a creature's actual stats:

- **Gen 1** uses **DVs** (Determinant Values, 0–15, four of them; the HP DV is *derived*
  from the low bits of the other four) and **Stat Exp** (0–65535, scaled by
  `min(255, ceil(sqrt(StatExp))) / 4`, integer division — pokered `home/move_mon.asm` `CalcStat`). Formula,
  integer arithmetic throughout:
  `((Base + DV)×2 + min(255, ceil(sqrt(StatExp)))/4) × Level / 100 + Level + 10` for HP,
  `+ 5` for other stats.
- **Gen 3+** replaces these with **IVs** (0–31, six independent) and **EVs** (capped at
  252 per stat, ÷4). A `Gen3StatCalculator` swaps the formula and the `RandomiseDvs`
  logic; nothing that *calls* the calculator changes. (Unverified: Gen 2 splits the Special *stat* but keeps
  one shared Special DV, which becomes two IVs only in Gen 3. The Special split also touches `Attributes` and
  `OffensiveStage` / `DefensiveStage` / `CritStat`.)

The *awarding* of training is on the seam too — `AwardStatExp(victor, defeated, yieldDivisor)` owns the
gen-variable **gain rule and cap**: Gen 1 adds the defeated species' **base stats**, each floored by the
participant divisor that `ExperienceFormula.YieldDivisor` derives from `IBattleRules.Experience` (1 for the
bench share), capped 65535 per stat, and the gain is realized into actual stats only on the next stat recompute (a
level-up — never mid-level); a `Gen3StatCalculator` would instead add the defeated species'
**EV yield** under the 252/stat & 510-total caps. The call site (`Battle`'s win branch) just
calls `AwardStatExp` and stays generation-blind.

---

## 3. The code shape

### Strategy interfaces + a default singleton
Each seam is a small interface with a Gen 1 implementation exposed as a static
`Instance` singleton, used as the default everywhere:

```csharp
public interface ITypeChart
{
    double GetMultiplier(DamageType attackType, DamageType defenderType);
}

public sealed class Gen1TypeChart : ITypeChart
{
    public static readonly Gen1TypeChart Instance = new();
    // sparse dictionary of non-1.0 matchups; missing entry ⇒ 1.0
}
```

`IBattleRules` is broader (≈20 members) but the same idea; `Gen1BattleRules.Instance` is
the default, and it takes an optional `IRandomSource` so its random rolls are seedable:

```csharp
public Gen1BattleRules(IRandomSource? rng = null) => _rng = rng ?? SystemRandomSource.Instance;
public int RollDamageVariance() => _rng.Next(VarianceMinRoll, VarianceMaxRoll + 1);   // 217–255
public (int Min, int Max) DamageVarianceRange => (VarianceMinRoll, VarianceMaxRoll);
```

The roll and its range read the same constants, so the dev damage-range display
(`DamageCalculator.EstimateRange`) can never disagree with the real roll. `Psywave` follows
the same pattern: `RollPsywaveDamage` and `PsywaveDamageRange(source, side)` share one helper.

### How the engine consumes them
The seams are passed *in*, never reached for globally. `Battle` receives an
`IBattleRules` (defaulting to the Gen 1 singleton) and threads it — plus the
`ITypeChart` — into `AttackAction` and `DamageCalculator`:

```csharp
public Battle(Creature player, Creature enemy, ITypeChart typeChart,
              IBattleInput playerInput, IBattleInput enemyInput,
              IReadOnlyList<Attack>? movePool = null,
              IBattleRules? rules = null, /* … */)
{
    _typeChart = typeChart;
    _rules     = rules ?? Gen1BattleRules.Instance;
}
```

`DamageCalculator` shows all three concerns composing without a single generation check:

```csharp
isCrit          = rng.NextDouble() < rules.GetCritChance(attacker, move);   // IBattleRules + IRandomSource
var atkStat     = rules.OffensiveStage(move.AttackType);                    // IBattleRules
int attackStat  = rules.CritStat(attacker, atkStat, side);                  // IBattleRules, on a crit
double typeMult = typeChart.GetMultiplier(move.DamageType, defender.Type1); // ITypeChart
int roll        = rules.RollDamageVariance();                               // IBattleRules
```

`Creature` holds its `IStatCalculator` (default `Gen1StatCalculator.Instance`) and calls
it from `CalculateStats()` / `RandomiseDvs`.

---

## 4. Patterns & practices — and *why*

### 4.1 Strategy pattern, one per axis of variation
Each interface is a **Strategy**: a family of interchangeable algorithms behind one
contract. We split them by *axis of change* — type relationships (`ITypeChart`), battle
math (`IBattleRules`), stat formulas (`IStatCalculator`) — because those axes move
independently across generations. A new gen mixes and matches (it might reuse a stat
formula but change the type chart).

### 4.2 "Never branch on the generation" — the invariant
The whole value of the seams evaporates the moment someone writes
`if (gen == Gen.One)` inside `DamageCalculator`. That scatters generation knowledge into
code that should be generation-agnostic, and the next gen becomes a hunt for every such
branch. **The rule, enforced by code review: a generation difference is expressed by
*which implementation is injected*, never by an inspection inside the logic.** If you
find yourself wanting a gen check, that's the signal to add a member to a seam instead.

### 4.3 Singleton default + constructor injection
Each Gen 1 impl is stateless (or effectively so) and exposed as `.Instance`. Callers take
the interface as an optional constructor/parameter defaulting to that singleton:
`rules ?? Gen1BattleRules.Instance`. This gives us the best of both — **zero ceremony for
the common path** (everything is Gen 1 today, so you write nothing) and **full
substitutability** for tests and future gens. `IBattleRules` is the exception on the web run path: its rolls
need the run seed, so a run builds its own instance through `GenerationProfile.BuildBattleRules(session.Rng)`
(like `BuildStatCalculator`); the unseeded `Gen1BattleRules.Instance` is only the fallback for direct callers,
tests and draw-free reads.

> ⚠️ **The flip side, once a second generation exists.** That same default means a composition path which
> *forgets* to thread a seam does not crash and does not fail a test — **it silently runs Gen 1**. The defaults
> are still right for the library and its tests, but the **web composition root must pass every seam
> explicitly**, and only a second profile can prove it did. See `GENERATION_PROFILE.md` §4.2 and its
> `TestAltProfile` harness. It mirrors how `IRandomSource` and
`BattleState` are wired; consistency across the codebase is deliberate.

### 4.4 Sparse data, explicit quirks
`Gen1TypeChart` stores only non-`1.0` matchups and returns `1.0` for anything missing —
compact, and the table reads as "the interesting cases." Every historical quirk/bug is
**commented as such** (e.g. `// Gen 1 bug: Ghost is immune to Psychic`). When you port a
chart, that comment is the spec: it tells the next person the value is intentional, not a
typo.

### 4.5 Code comments state Gen 1 only
A seam member's doc comment is one line saying what the member returns, plus at most the Gen 1 value. **No code
comment states what a later generation does** (user ruling 2026-10-29): those claims went unchecked and drifted —
the Gen 2+ type-chart claims were wrong. Later-generation facts live in markdown, in §2's *Later gens* column and
`GEN_DIFFERENCES.md`, marked *unverified* until they are checked against that generation's disassembly (pokecrystal
for Gen 2) in its own sprint. In code, a later generation exists only as a seam implementation or an enum member
with a live engine path — never as a placeholder comment or an unhandled member.

### 4.6 Testing against the seams
Because rules are injected, tests substitute their own implementations to remove
randomness or force outcomes — e.g. `AlwaysHitRules` / `AlwaysCritRules` delegate to
`Gen1BattleRules` for everything except the one behaviour under test. (With
`IRandomSource` now available, seeded sources can replace some of these shims — see
`TODO.md`.) The lesson: **a good seam is also a test seam.**

---

## 5. Rules for contributors

### 5.0 The generation-agnostic checklist (run before every feature lands)

Most seam violations are not "I wrote `if (gen == 1)`" — they're **subtler leaks** that pass
tests and only surface as rework when Gen 2 starts. Every feature that touches battle math,
stats, or move data must clear this checklist. The three leaks below are the ones that have
actually bitten us; treat each pattern on the left as a **review blocker**.

| 🚩 Red flag in a diff | Why it's a leak | ✅ The fix |
|:----------------------|:----------------|:----------|
| A **magic number** that is a game rule (`* 1.5`, `< 50`, `/ 16`, `217`, `40`) inline in engine code | The value changes between generations; hardcoding it scatters Gen 1 knowledge into generation-blind code | Add a named member to `IBattleRules` (e.g. `StabMultiplier`, `ConfusionSelfHitPercent`) with a one-line Gen 1 XML doc; read it at the call site |
| Reading **`creature.Attributes.Attack` / `.Special` / `.Defense` directly** for damage/effect math | The Special split (Gen 2) means "the offensive stat" is generation-dependent | Pick the stat with `OffensiveStage(...)` / `DefensiveStage(...)` and read it through `StoredStats.Of`, or `rules.CritStat(...)` on a crit, never a Physical-vs-Special branch on `Stages` |
| Reading a **move/species DB column directly** (`attack.EffectChance`, a stat column) where the *layout* could differ by gen | Later gens may store the same concept in a different shape (e.g. per-effect chances) | Ask the rules for the value (`rules.GetSecondaryEffectChance(move, kind)`); the Gen 1 impl can be a thin pass-through that documents the generic shape |
| A **move-specific success condition or damage modifier** written inline in an `AttackAction` damage-category branch (`if (Source.Level < Target.Level)`, `Defense / 2`, a flinch/halve/double) | The *condition itself* is almost always gen-variable even when the move exists in every gen — the OHKO success rule, the Self-Destruct halving, crash damage, etc. all changed between gens. Inline, it's invisible Gen 1 knowledge and frequently just **wrong** (copied from a modern wiki) | Put the rule on `IBattleRules` (`OneHitKoSucceeds`, `SelfDestructDefenseDivisor`, …) and **never mutate `creature.Attributes` to fake a modifier** — pass it into `DamageCalculator` (e.g. `defenseDivisor`) instead |
| A **constant that is genuinely the same in every generation** (4 move slots, the damage-formula `+2`) | — | Leave it inline; **don't** over-abstract. A seam member you'll never vary is noise. |

**The litmus question for every constant and every field read you add:**
> *"When we build Gen 2, will this value or this data layout change?"*
> **Yes →** behind a seam. **No →** inline is correct.

If "yes" but you're not building Gen 2 yet: still add the seam member, implement the Gen 1
value, and — when the *data* layout is what differs — make the Gen 1 implementation a
**documented stub** that shows the generic shape (see `GetSecondaryEffectChance`: Gen 1 reads
one column for every effect kind; the `kind` parameter exists purely so a later gen can branch).
This is cheap now and removes a future archaeology dig. What the later generation does goes in §2, not in a code
comment (§4.5).

**Definition of done (gen-agnostic):**
- [ ] No new game-rule magic numbers in `DamageCalculator` / `AttackAction` / `StatusResolver` / `Battle` — they're on a seam.
- [ ] No new direct `Attributes.Attack/Special/Defense` reads in damage/effect math — routed through `OffensiveStage`/`DefensiveStage` (`StoredStats.Of`) or `CritStat`.
- [ ] No new direct gen-shaped DB-column reads at a battle call site — routed through a rules accessor.
- [ ] No `if (generation == …)` / `"gen1"` checks anywhere in the engine.
- [ ] Every new `IBattleRules`/`ITypeChart`/`IStatCalculator` member has a one-line XML doc (Gen 1 only, §4.5).

> Doing this pass **as part of the feature** (not as a later cleanup) is the whole point — the
> debt compounds invisibly until a generation switch forces it all at once.

### 5.0.1 Leaks we've actually shipped (so you recognise the shape)

A damage-category branch on a move that exists in every generation is the highest-risk spot — the
gen-variable rule inside it slips past because the move itself looks gen-invariant. Two shipped
examples: **OHKO success** was inline as `Source.Level < Target.Level` (the Gen 2+ rule, wrongly
labeled "Gen 1" — real Gen 1 fails on a **Speed** comparison), and **Self-Destruct's Defense-halving**
mutated `Target.Attributes.Defense` in place instead of passing a `defenseDivisor` into
`DamageCalculator`. Both are now `IBattleRules` members (`OneHitKoSucceeds`,
`SelfDestructDefenseDivisor`). The shared lesson: **test the quirk, not just the outcome** — a test
that only asserts "the target faints" will keep a leak green forever.

### 5.0.2 Item effects — data vs seam
In-battle item effects (`IItemEffect` / `ItemEffects`, see `ARCHITECTURE.md` §2.11) keep their **numbers
in data, not on a seam**: a Potion's 20 HP, an X-item's +1 stage, Ether's +10 PP all live on the `Item`
row, read generically by the effect. Seam judgments on record:
- **`ItemAction.ItemPriority`** (a queued item resolves before moves) is an inline constant — gen-invariant across
  mainline games, so not a rules member unless a future gen changes item turn-order. It is read only when
  `MenuActionResolvesBeforeFoeChoice` is false: in Gen 1 the item runs before the foe's choice and is never queued.
- **Confusion cure is gen-variable, not yet modeled.** Gen 1 items never cure confusion (only switching
  does); Gen 2+ Full Heal/Full Restore do. Currently a documented Gen-1-correct absence; becomes an
  `IBattleRules` decision when Gen 2 lands.
- **Full Restore at full HP.** Gen 1 `ItemUseMedicine` turns FULL_RESTORE into FULL_HEAL when the target is at
  full HP and has a major status — the status is cured and the item consumed, with no HP-gain event; with no status
  it is refused. Confusion (volatile) alone never counts. The rule is item-data-driven in
  `HealingItemEffect.CanApply` and is not expected to vary by generation; only the confusion cure does (decision
  above).
- **X Accuracy is the one item whose *kind* of effect is gen-variable.** The row keeps the Gen 3+ shape (+1
  accuracy stage); `BattleBoostItemEffect` asks `IBattleRules.XAccuracyBypassesAccuracyCheck` (reached via
  `ItemEffectContext.Rules`) and, when true, sets the bypass flag instead, with no event of its own (Gen 1 prints
  only the "used" line, which `ItemUsed` already narrates). Gen 1 consumes a second use while the flag is set; the
  Gen 2 "won't have any effect" refusal is a gen-variable absence, not yet modeled. `TestAltProfile` returns
  false, so the stage path stays covered.
- **Item target scope is gen-invariant, NOT a seam — but it splits by category, not uniformly.** Healing,
  StatusCure, PpRestore, and Revive act on *persistent* per-Pokémon data (current HP, status, PP, or a
  faint) that exists for every party member regardless of who's active, so the real games show a full
  party-selection screen for these — any *living* member, except Revive/Max Revive which need a *fainted*
  one — unchanged since Gen 1. **BattleStatBoost is the exception, not a fifth member of that group:** Gen 1
  stores stat stages (and the Focus Energy / Mist volatiles) only for the currently active battler, so
  X-items/Guard Spec/Dire Hit never show a party screen at all — they apply immediately to whoever's on the
  field. (A first pass at this fidelity fix wrongly generalized X-items into the party-target group too;
  `requirements-review` caught it before it shipped — see `docs/TODO_ARCHIVE.md` → *In-Battle Item
  Party-Targeting*.) `HealingItemEffect`/`StatusCureItemEffect`/`PpRestoreItemEffect`/`ReviveItemEffect` all
  resolve their target via `ItemEffectContext.ResolvedTarget`; `BattleBoostItemEffect` deliberately reads
  `ctx.User` directly instead.

### Adding a new *rule* that varies by generation
1. Ask the decision question: **"Is this the same in every generation?"** If yes, it's
   ordinary engine logic — don't put it on a seam. If no, continue.
2. Add a member to **`IBattleRules`** (or `ITypeChart` if it's purely a type
   relationship, or `IStatCalculator` if it's a stat formula). Give it an XML comment
   stating the value per generation.
3. Implement it in `Gen1BattleRules` with the Gen 1 value.
4. Make the caller consume it through the interface — keep the call site
   generation-agnostic. Never add a gen check at the call site.
5. If the new member needs randomness, take the existing `IRandomSource` rather than
   touching `Random.Shared`.

### Adding a whole new generation (e.g. Gen 2)
Implement all four interfaces — `Gen2TypeChart`, `Gen2BattleRules`, `Gen2StatCalculator`,
`Gen2EvolutionRules` — and select them where battles/creatures are constructed. The engine itself does not
change. Expect the bulk of Gen 2 to be: the Special stat split (touches
`IStatCalculator`, `Attributes`, `StatStages`, `CritStat` and
`OffensiveStage`/`DefensiveStage`), the
stage-based crit formula, the corrected type chart, and the `0–100` accuracy scale. See
the multi-generation roadmap in `TODO.md` §4.4.

**What a new generation must also supply on the *data* side** (import-time, not a seam — the engine reads the
result from the DB; rationale → `ARCHITECTURE.md` §2.6, mapping → `DATA_IMPORT.md` §4.2):
- a **`past_stats` resolution target** — `SpeciesStatResolver.BaseStatsAsOf(pokeData, generation)` already takes
  the generation as a parameter; the new generation just passes its number;
- a **`GenerationImportScope` entry** — `GenerationImportScope.For(generation)` throws `NotSupportedException`
  for anything but Gen 1; it holds the learnset version group, max move id and max species id the importer reads;
- a **base-experience table and a catch-rate table** — `SpeciesBaseExperience.For(generation, speciesId)` and
  `SpeciesCatchRate.For(generation, speciesId)` throw `NotSupportedException` for a generation with no table, so a
  missing table fails the import loudly instead of importing modern values (PokeAPI has no history for either);
- an **item price table** — `ItemMapper.Gen1Prices` is not keyed by generation, so a second generation's import
  would give every shared item its Gen 1 price (only an item missing from the table fails). `Item.Cost` drives the
  run's rarity, shop prices and starting bag (`ENCOUNTER_DESIGN.md` §5.1); key the table by generation with the
  per-generation item data (`TODO.md` §4.4);
- an **item description table** — `ItemMapper.Gen1Descriptions` has the same weakness: a second generation's import
  would give every shared item its Gen 1 text, including Dire Hit's bug warning and "but not confusion" (only an item
  missing from the table fails). Key it by generation alongside the prices;
- a **high-crit move list** — `MoveImport.Gen1HighCritMoves` is Gen 1's list, and `IsHighCrit` holds one generation's
  answer per move. Verify each generation's list at its own disassembly rather than PokeAPI's modern `crit_rate`;
- a **move description table** — `MoveImport.Gen1Descriptions` overrides PokeAPI's text for the moves Gen 1 gets different,
  and `Description` holds one generation's text per move. A second generation's import would give shared moves Gen 1's
  text. Key it by generation and audit each generation's moves at its own disassembly;
- for **Gen 2**, the Special split needs **two stat columns** (a model change; `SingleSpecialAsOf` throws for
  generation != 1 until then) — the `OffensiveStage`/`DefensiveStage` seam is where the engine picks between
  them (the Special-model decision is part of adding the generation);
- the remaining importer Gen-1-isms (types, moves, evolutions, game availability, `Program.cs`) are still to be
  generation-scoped — `TODO.md` §4.4.

The species base-stat / base-experience fix (2026-10-03) touched none of the four seams and passes the §5.0
checklist: no new engine constants, no direct stat reads, no generation checks in the engine.

### Where generation logic must **not** go
Not in `DamageCalculator`, `AttackAction`, `StatusResolver`, or `Battle` as a conditional.
Not as a `Generation` enum check anywhere in the engine. Those files read the *current*
rules through the interfaces and stay blind to which generation supplied them.

---

## 6. Worked example: how a single attack pulls from all three seams

A level-50 creature uses a Special move into a Psychic-type target:

1. **`IStatCalculator`** already produced the combatants' stats at creation
   (`CalculateStats` → Gen 1 formula with DVs + Stat Exp).
2. **`IBattleRules.GetCritChance`** rolls the crit using *base* Speed (Gen 1 rule), via
   `IRandomSource` so it's reproducible under a seed.
3. **`IBattleRules.OffensiveStage`/`DefensiveStage`** pick the combined **Special** stat and its single stage for
   both sides (Gen 1), and **`CritStat`** reads the unmodified one on a crit — a
   `Gen2BattleRules` would return Sp. Atk / Sp. Def here.
4. **`ITypeChart.GetMultiplier`** supplies the type multiplier, preserving Gen 1 quirks
   (so e.g. a Bug move into Psychic returns the Gen 1 `2.0×`).
5. **`IBattleRules.RollDamageVariance`** draws the Gen 1 roll of `217–255`, applied as `× r ÷ DamageVarianceDivisor` (its bounds are exposed as `DamageVarianceRange`).

Five generation-variable decisions, zero generation checks — each resolved by the
injected implementation. That's the seams working.

---

## 7. Future direction

- **Gen 2 sprint:** the first real exercise of these seams. The Special split and the DB
  schema work are scoped in `TODO.md` §4.4.
- **Generation selection — ✅ this composition point now exists (2026-07-29).** It is
  `creaturegame/Generations/`: a `GenerationProfile` bundling the seams, a `GenerationProfiles`
  registry, and the generation threaded as a per-run parameter into `GameSessionManager`.
  The engine still never branches. Design + staging → `GENERATION_PROFILE.md`. **Note the
  seams are only half of it** — that doc extends the model to content, region and
  presentation, which the four interfaces here do not cover.
- **Keep the seams honest:** if a future mechanic tempts you toward a generation check,
  that temptation is the design telling you to add an interface member instead.
