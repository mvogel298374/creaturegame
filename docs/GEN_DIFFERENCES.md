# Pokémon Generational Differences

A reference doc covering every major system across all main-series generations — what was added, changed, overhauled, or removed. Intended to eventually feed into player-facing documentation for the battle sim.

---

## Contents

1. [Type Chart History](#type-chart-history)
2. [Battle Gimmick Timeline](#battle-gimmick-timeline)
3. [Stat System Evolution](#stat-system-evolution)
4. [Generation I — Red / Blue / Yellow (1996)](#generation-i--red--blue--yellow-1996)
5. [Generation II — Gold / Silver / Crystal (1999)](#generation-ii--gold--silver--crystal-1999)
6. [Generation III — Ruby / Sapphire / Emerald (2002)](#generation-iii--ruby--sapphire--emerald-2002)
7. [Generation IV — Diamond / Pearl / Platinum (2006)](#generation-iv--diamond--pearl--platinum-2006)
8. [Generation V — Black / White (2010)](#generation-v--black--white-2010)
9. [Generation VI — X / Y (2013)](#generation-vi--x--y-2013)
10. [Generation VII — Sun / Moon (2016)](#generation-vii--sun--moon-2016)
11. [Generation VIII — Sword / Shield (2019)](#generation-viii--sword--shield-2019)
12. [Legends: Arceus (2022) — Spin-off / Gen 8 era](#legends-arceus-2022--spin-off--gen-8-era)
13. [Generation IX — Scarlet / Violet (2022)](#generation-ix--scarlet--violet-2022)
14. [Cross-Generation System Timelines](#cross-generation-system-timelines)

---

## Type Chart History

| Generation | Types | Changes |
|:-----------|:-----:|:--------|
| I | **15** | No Steel, Dark, or Fairy |
| II | **17** | **+ Steel** (immune to Poison; resists 11 types), **+ Dark** (immune to Psychic; resists Ghost/Dark) |
| II | 17 | Ghost → Psychic fixed from 0× to **2×**; Poison→Bug dropped from 2× to **1×**; Bug→Poison dropped from 2× to **½×**; Ice→Fire rose from 1× to **½×** |
| VI | **18** | **+ Fairy** (immune to Dragon; resists Fighting/Bug/Dark; weak to Steel/Poison). Steel loses Ghost and Dark resistances (both become 1×) |
| IX | 18 | No new types. Hail weather condition renamed/reworked into **Snow** |

---

## Battle Gimmick Timeline

| Generation | Gimmick | One Per Battle? | Notes |
|:-----------|:--------|:---------------:|:------|
| I–V | None | — | No per-battle power gimmick |
| VI | **Mega Evolution** | ✓ (per trainer) | Requires Mega Stone + Key Stone; boosts stats, sometimes changes type/ability |
| VII | **Z-Moves** | ✓ (per trainer) | Type crystal held by Pokémon; converts move into massive Z-Move; coexists with Mega |
| VIII | **Dynamax / Gigantamax** | ✓ (3 turns) | Replaces Mega and Z-Moves in SwSh; Max Moves have secondary weather/terrain effects |
| IX | **Terastallization** | ✓ (recharge at Pokémon Center) | Changes Pokémon's type to its Tera Type; STAB rules reworked around it |

---

## Stat System Evolution

| Feature | Gen I–II | Gen III+ |
|:--------|:---------|:---------|
| Individual Values | DVs: **0–15** per stat | IVs: **0–31** per stat |
| Base stat bonus | **Stat EXP**: uncapped, gained from every KO, complex square-root formula | **EVs**: 252 per stat cap, 510 total cap, 4 EVs = 1 stat point |
| Gender tied to IVs? | Yes (Attack DV determined gender in Gen 1–2) | No (Gen 3+: gender separate from IVs) |
| Natures | None | 25 natures; +10% to one stat, −10% to another (5 neutral) |
| Abilities | None | One ability per Pokémon; species has up to 2 normal options (Gen 3); Hidden Ability added (Gen 5) |
| Special stat | Single **Special** stat | Split into **Sp. Atk** and **Sp. Def** (Gen 2) |

---

## Generation I — Red / Blue / Yellow (1996)

**Pokémon:** 151 (IDs 1–151) | **Moves:** 165 | **Types:** 15

### Battle Mechanics

#### Stats
- Special Attack and Special Defense are a single combined **Special** stat
- The Gen 1 base Special is its own value, **not** the modern Sp. Atk (Gyarados Special 100 vs modern Sp. Atk 60 /
  Sp. Def 100; Chansey 105 vs Sp. Atk 35); many Gen 1 base stats, all base-experience yields and one catch rate (Raticate 90) also differ
  from today's (later-generation buffs, e.g. Pikachu Def 30, Beedrill Atk 80). The importer resolves stats from
  `past_stats` and base experience / catch rate from pokered-sourced tables — `DATA_IMPORT.md` §4.2
- Critical hit chance based on base Speed: `floor(BaseSpeed / 2) / 256`
- High-crit moves: `min(floor(BaseSpeed / 2) × 8, 255) / 256`. Only Karate Chop, Razor Leaf, Crabhammer and Slash are
  high-crit; Razor Wind and Sky Attack crit at the normal rate (pokered `HighCriticalMoves`)
- Under Focus Energy or Dire Hit, the extra halving comes before the move's multiplier (pokered `CriticalHitTest`): a
  normal move is `floor(BaseSpeed / 8) / 256`, a high-crit move `floor(BaseSpeed / 4) × 4 / 256`, which never reaches the
  255 cap. From base speed 64 up the unfocused high-crit chance is already capped, so the bug costs less than three
  quarters: base speed 100 goes from 255/256 to 100/256. Below 64 it costs about three quarters: base speed 30 goes from
  120/256 to 28/256
- Critical hits ignore all stat stages (both attacker's and defender's)
- Critical hits ignore Burn's Attack penalty
- **Staged stats use pokered's ratio pairs and clamp to 1–999** (`CalculateModifiedStat`, `core.asm:6376-6452`): −1 is
  66/100, −4 33/100, −5 28/100 (not 2/3, 1/3, 2/7), so a 255 stat at −1 is 168. A stat-up move on a stat already at
  999 and a stat-down move on a stat at 1 fail with "Nothing happened!" and leave the stage (`effects.asm`
  `StatModifierUpEffect` `.checkIf999`, `StatModifierDownEffect` `CantLowerAnymore`); an X item and a Rage build too,
  and Rage builds silently at +6 (`core.asm:4928-4944`). Gen 2 keeps the table and both failures. The check reads the
  stored stat, which carries the burn or paralysis penalty, so a paralysed creature at a staged 999 Speed (stored 249)
  can still raise it there
- **The in-battle stats are stored, and the burn and paralysis penalties stack** (`GENERATION_SEAMS.md` → Stored
  stats). A stat change rebuilds the changed stat without its own penalty, then re-applies the actor's foe's
  penalties (`effects.asm:351-506`, `:539-698`): each Swords Dance against a burned foe halves its Attack again
  (100 → 50 → 25 → 12), a burned user's Swords Dance reaches 200 at +2, and a Growl on a paralysed foe quarters its
  Speed again (25 → 6). A paralysed Haze user moves at full Speed (`move_effects/haze.asm`); a creature that Rests off
  paralysis keeps its quartered Speed (`move_effects/heal.asm`); a Paralyze Heal or Full Heal on the active creature
  leaves its stats unstaged while the stages stay, and a Full Restore below full HP keeps the penalty
  (`item_effects.asm:888-912`, `:1160-1176`); transforming into a burned foe copies its halved Attack
  (`move_effects/transform.asm:95-140`). Gen 2 recomputes cleanly at each
- **Damage stats of 256 or more are divided by 4**, both of them, and an Attack of 0 becomes 1 (`.scaleStats`,
  `core.asm:4107-4131`). Reflect and Light Screen double the Defense with no cap, and only the low byte survives the
  ÷4, so a doubled stat of 1024 or more wraps: Defense 579 under Reflect reads as 33, and a Tackle deals more than
  without the screen. Explosion halves the Defense after the scaling. **Not modelled:** a scaled Defense of 0 freezes
  pokered (`:4118`); ours reads it as 1. Gen 2 repeats the ÷4 until both fit outside link battles, so it never wraps
- **Stat Exp bonus rounds the root up:** `min(255, ceil(sqrt(StatExp))) / 4`, integer division, so StatExp 9999 counts
  as √ = 100 (pokered `home/move_mon.asm` `CalcStat`, `:73-92`, `:163-164`)
- **Transform changes the crit rate:** crits read the *current species'* base Speed (`core.asm:4483-4491`), and
  Transform copies the species (`move_effects/transform.asm:57-60`), so a transformed Ditto crits at the target's
  rate. The defeated foe's Stat Exp yield still comes from its own base stats (`wEnemyMonBaseStats`, untouched by
  Transform — `experience.asm:28`)
- **A Transformed creature's crit reads different stats per side:** the player's come from its party data
  (`core.asm:4067`, `:4099`, `:4173`, `:4205`), which Transform never touches, so a Transformed player creature crits,
  and is crit, with its own original Attack, Defense and Special; the enemy's from `GetEnemyMonStat` (`:4258-4297`),
  which outside link battles recomputes from the current species' base stats, the enemy's level and its DVs with no
  Stat Exp, and Transform copies the species and the DVs (`move_effects/transform.asm:60-98`), so a Transformed enemy
  crits with the target's base stats and DVs at its own level. Gen 2 reads the copied stats on both sides (pokecrystal
  `effect_commands.asm:2560`, `:2804`)

#### Accuracy
- Internal scale: **0–255** (not 0–100)
- **1/256 miss bug**: any move — including 100% accuracy — misses if the RNG rolls 255, because the check is `roll < threshold` and 255 can never be less than 255
  - Struggle too: pokered runs it through `MoveHitTest` like any move (`core.asm:5228`), so it misses on a 255 and
    meets the accuracy and evasion stages; at +6 evasion it hits about a third of the time. Modelled since 2026-12-10
    (Mo overturned the 2026-11-15 known-gap ruling, which had missed the stages).
- **Only a move that runs the hit test rolls accuracy.** `ResidualEffects1` jumps straight to its effect
  (`core.asm:3124-3128`) and every other 0-power move skips `MoveHitTest` after `CalculateDamage` (`:3144-3146`); such a
  move rolls only if its effect calls `MoveHitTest` itself (Sleep `effects.asm:53`, Poison `:108`, a stat-down `:571`,
  Confusion `:1124`, Mimic `:1207`, Disable `:1288`, Paralyze `move_effects/paralyze.asm:29`, Leech Seed
  `move_effects/leech_seed.asm:2`). So Recover, Rest, Haze, Mist, Focus Energy, the screens, Substitute, Conversion,
  Transform, Splash, Roar/Whirlwind/Teleport and every self stat-up never miss, whatever the foe's evasion or the
  user's accuracy, and never hit the 1/256 miss. A move that skips the roll also leaves the shared last damage alone,
  so it can't empty a Bide. Gen 2 keeps the shape: self-targeting effect scripts carry no `checkhit`
  (pokecrystal `data/moves/effects.asm`). Seam: `IBattleRules.RunsHitTest`.
- **Accuracy and evasion stages use the stat-stage ratios** (pokered `CalcHitChance`, `core.asm:5348-5418`): the
  accuracy ratio, then the ratio at the mirrored evasion (`14 − evasion mod`), each floored with a minimum of 1, then
  capped at 255. +1 evasion is ×0.66, so a 100% move hits 168/256 (65.6%); at +6, 63/256 (24.6%). Gen 2 runs the same
  steps on its own accuracy table, where +1 evasion is ×0.75 (pokecrystal `data/battle/accuracy_multipliers.asm`)
- **X Accuracy** sets a flag (pokered `USING_X_ACCURACY`) that makes `MoveHitTest` return before the roll: the user's moves ignore accuracy and evasion and dodge the 1/256 miss. It is checked *after* Dream Eater, Swift, Dig/Fly and Mist, and the OHKO speed check is separate, so a faster X Accuracy user's OHKO always lands. Haze clears it on both sides, and so does switching out (it is a volatile bit). Using it a second time is consumed, not refused; Gen 2 adds the "won't have any effect" refusal. Gen 2 keeps the flag (`SUBSTATUS_X_ACCURACY`); Gen 3+ makes it a +1 accuracy stage

#### Move Category (Physical vs Special)
- Determined by **type**, not by individual move:
  - **Physical types:** Normal, Fighting, Flying, Ground, Rock, Bug, Ghost, Poison
  - **Special types:** Fire, Water, Grass, Electric, Psychic, Ice, Dragon
- Both attacking and defending use the same Special stat (no Sp. Atk vs Sp. Def distinction)
- There is also **one Special stat stage** per side (pokered `af51989` `ram/wram.asm:550` `wPlayerMonSpecialMod`,
  `:572` `wEnemyMonSpecialMod`). Growth or Amnesia raise it, and it scales both the user's Special offence and its
  Special defence. Gen 2 splits it into Sp. Atk / Sp. Def stages (engine: `IBattleRules.OffensiveStage` /
  `DefensiveStage`)

#### Damage Formula
```
base   = min(floor(floor((floor(2×L/5) + 2) × Power × A / D) / 50), 997) + 2
damage = base → + floor(base/2) on STAB → floor(× m) per matching type pair → floor(× r / 255), r 217–255
```
Where A = Attack (or Special), D = Defense (or Special), with no Sp. Atk/Sp. Def split; every step rounds down
(pokered `engine/battle/core.asm:4299-4460`, `:5075-5180`, `:5420-5450`). **A crit doubles L inside the formula, not
the damage** (`:4135-4138`): ×1.5 on the level term at L5, ≈×1.9 at L50, and on the unmodified stats. Damage below 2
skips the roll.
- *Not modelled* (invisible): pokered applies a dual type's pairs in `TypeEffects` table order; ours applies Type1
  then Type2. With a 2× and a ½× pair on one defender, the two orders can differ by 1.

**Confusion self-hit**: the same formula at power 40 with the user's own in-battle Attack and Defense (stages and
Burn apply), and nothing after the base: no STAB, type, crit or damage variance (pokered `engine/battle/core.asm:3672-3714`).
**The foe's Reflect doubles the Defense, the user's own Reflect doesn't**, because the self-hit borrows the attack
routine that checks the other side's screen (`:4044-4055`, enemy `:5771-5815`, `:4161`). Seam: `IBattleRules`
`ConfusionSelfHitPower` / `ConfusionSelfHitRollsVariance` / `ConfusionSelfHitUsesFoeReflect`.

#### Roll Order
- A damaging move rolls **crit → damage → accuracy** (pokered `engine/battle/core.asm:3140-3150`), so a miss has
  already drawn its crit and damage rolls. Damage of 1 or less is not randomized and draws no roll (`RandomizeDamage`).
- Type immunity is applied inside the damage calc, before the accuracy roll: a 0× target shows **"doesn't
  affect"** even when the roll would have missed.
- A slower OHKO user draws only the crit roll; a faster one draws crit, damage roll and accuracy.
- **Counter and the OHKO moves draw a crit roll** although the result is unused: both have power 1 in pokered
  (`data/moves/moves.asm:81` Counter, `:103` Fissure), so `CriticalHitTest` (which skips only power 0) runs.
- Dream Eater on an awake target fails after the crit and damage rolls, without an accuracy roll.
- **Thunder Wave on a Ground-type does not roll accuracy**: `ParalyzeEffect` checks the immunity before
  `MoveHitTest` (`engine/battle/move_effects/paralyze.asm:13-29`).
- **Multi-hit moves roll crit, damage and accuracy once; every strike repeats the first strike's damage**
  (`core.asm:3227`).
- **A multi-hit KO prints no hit count**: the move returns as soon as a strike faints the target, the last strike
  included (`core.asm:3238-3242`, `:5638-5642`). Otherwise the player's move ends on "Hit the enemy N times!" and the
  foe's on "Hit N times!" (`data/text/text_2.asm:978-983`, `:1202-1206`). Seam: `MultiHitFaint`, `MultiHitLineFor`.
- **Seismic Toss, Night Shade, Sonic Boom, Dragon Rage, Psywave, Super Fang and Counter ignore type
  immunity**: they skip `AdjustDamageForMoveType` (`core.asm:3136-3142`). So Seismic Toss, Sonic Boom, Super Fang
  and Counter hit Ghost-types, and Night Shade hits Normal-types. (Psywave and Dragon Rage have no Gen 1 immune
  type.)
- **A secondary freeze, burn or paralysis never lands on a target that shares the move's type**, and no roll is
  drawn: `FreezeBurnParalyzeEffect` returns when the move's type equals either target type (`effects.asm:194-212`,
  `:256-267`). So Ice Beam can't freeze Lapras, Thunderbolt can't paralyze Pikachu, Lick can't paralyze Gengar and
  Body Slam can't paralyze a Normal-type. A secondary poison keys on the target alone (`PoisonEffect`, `:94-98`), and
  pure status moves skip the rule (`paralyze.asm` checks only Electric vs Ground), so Thunder Wave paralyzes
  Electric-types and Glare paralyzes Normal-types. Modelled through `IBattleRules.CanReceiveStatus` (secondaries)
  and `PureStatusMoveCanAffect` (pure status moves).
- **Psywave rolls below 1.5 × level, and the sides differ:** the player rolls `[1, b)`, the foe `[0, b)` with
  b = L + ⌊L/2⌋, so the foe can deal 0 (`core.asm:4657-4670`, `:4776-4789`). Modelled through
  `IBattleRules.PsywaveDamageRange(source, side)`.
- **The AI's stat-down moves fail 25% of the time** (64/256, non-link battles): the roll precedes the Substitute
  check and, for a primary move, accuracy ("But it failed!"); a failed secondary drop is silent (`effects.asm:539-557`,
  `:712-716`). The player never takes it. Modelled through `IBattleRules.StatDownHandicapApplies`.
- **Explosion / Self-Destruct against an immune target** shows "doesn't affect", and the user still faints. On a
  miss the user faints too — the same in Gen 2–3 (pokecrystal `Selfdestruct`: `selfdestruct` after `checkhit`;
  pokeemerald `BattleScript_EffectExplosion`: `setatkhptozero` first).
- **Jump Kick / Hi Jump Kick crash on a 0× target** as well as on a miss (`PrintMoveFailureText`).
- A Fire move thaws a frozen target as a side effect **after** its damage, and **not when the hit faints it**
  (`engine/battle/effects.asm` `CheckDefrost`). Gen 2–3 the same (pokecrystal `effect_commands.asm:3938`;
  pokeemerald `MOVEEND_DEFROST`, `src/battle_script_commands.c:4257-4263`, `hp != 0`). The thawing hit never also
  burns: the target still held its freeze when the side effect checked (`effects.asm:202-204`).
- Seam: `IBattleRules.FireThawTiming` / `ThawEndsTheHitsSideEffect` / `StatusedTargetBlocksNewStatus` / `HitRollOrder` / `MultiHitRepeatsFirstStrike` / `DamagingMoveChecksTypeImmunity` /
  `DamageRollSkippedBelowTwo` / `StatusMoveImmunityBeforeAccuracy` / `CrashOnTypeImmunity` (`GENERATION_SEAMS.md` §2).

#### Type Chart Quirks (Gen 1 only)
- **Ghost → Psychic = 0×** (programming bug; intended 2×)
- **Poison → Bug = 2×** (Gen 2+: 1×)
- **Bug → Poison = 2×** (Gen 2+: ½×)
- **Ice → Fire = 1×** (Gen 2+: ½×)
- Verified 2026-10-03 against pret/pokered and pret/pokecrystal `data/types/type_matchups.asm`. Bug → Psychic is 2× in
  both generations, so it is not a quirk.
- No Steel, Dark, or Fairy types

#### Binding / Trapping Moves
Wrap, Bind, Fire Spin, Clamp behave very differently in Gen 1:
- **Fully immobilise the target** — target cannot attack at all while trapped ("<foe> can't move!")
- **A held Pokémon reaches no move menu.** The player's FIGHT gives it `CANNOT_MOVE` (`core.asm:316-322`), so an
  out-of-PP player held by Wrap never sees "has no moves left!" (seam: `TrapSkipsMoveMenu`). The held foe gets the
  same (`SelectEnemyMove` `:2951-2955`), so a held side has no selected move and its slot goes by Speed, whatever it
  picked (Turn Order below). The pick loads nothing either, so a Counter right after the trap reads the move loaded
  before it. Not modelled, with no visible effect: pokered tests the held creature's own Rage, charge, Thrash, Bide and
  trap first (`:293-304`, `:313-315`, `:2938-2950`) and leaves its selection standing; ours clears it. None of those
  moves has a priority, and Counter reads both alike.
- User is **locked into the move** for 2–5 turns (2 and 3 at 3/8 each, 4 and 5 at 1/8 each — pokered
  `engine/battle/effects.asm` `TrappingEffect`)
- **No residual chip.** The only damage is the binder's own move each turn (the 1/16 chip is Gen 2's).
- **No start line.** `TrappingEffect` prints nothing, so a trap starts silently; Gen 2 prints a line per move
  ("used BIND on", "was WRAPPED by", pokecrystal `data/text/battle.asm`). Seam: `TrapStartLine`.
- **The duration is drawn before the hit test.** `TrappingEffect` draws the 2–5 turns before `MoveHitTest`
  (`effects.asm:1095-1103`), so a missed or immune Wrap still consumes those draws; ours draws `RollBindingTurns` only
  when the lock starts (`BindingEffect.Start`). Not modelled: it changes only the RNG stream, never a visible outcome
  (user ruling 2026-11-15).
- **The lock is set before the hit test, and a miss clears it.** `TrappingEffect` runs from `SpecialEffectsCont`
  ahead of `MoveHitTest` (`core.asm:3130-3133`, `effects.asm:1090-1094`); every miss route in `MoveHitTest` ends at
  `.moveMissed`, which clears `USING_TRAPPING_MOVE` (`core.asm:5328-5345`). A missed Wrap locks no one in; only the
  cleared recharge survives (`effects.asm:1092-1093`).
- **A type miss keeps the lock.** A 0× matchup (Wrap or Bind on a Ghost) or damage the type multiplier rounds to 0
  marks the move missed inside `AdjustDamageForMoveType` (`core.asm:5171-5176`), not through `.moveMissed`. When the
  accuracy roll then passes, both sides are locked in and every later turn deals 0. A failed roll is a plain miss.
- **Later turns cannot miss and repeat the first strike's damage.** `.MultiturnMoveCheck` prints "<user>'s attack
  continues!" and jumps past damage calculation, PP and `MoveHitTest` (`core.asm:3554-3566`, enemy `:5929-5938`),
  so the turn deals `wDamage` again: the first strike's amount, a crit's included, with no crit or effectiveness
  line (`:3084-3085` resets the effectiveness flags; the first strike's `PrintCriticalOHKOText` cleared the crit flag,
  `:3796-3811`). A Substitute soaks the replay, and a break leaves `wDamage` whole
  (`:4879-4880`), so the next turn hits the Pokémon for the same amount. Rage still builds (`:3243`) and Counter can
  answer it. Seams: `GENERATION_SEAMS.md` §2 (`BindingContinuationReplaysDamage`, `BindingLockSurvivesTypeMiss`).
- **Ours shows a 0-damage continuation as a hit** ("<foe> took 0 damage!", with the hit sound and shake), where
  pokered plays only the move animation. It follows our "took N damage" line, which every hit prints and Gen 1 does
  not (user ruling 2026-11-13: accepted). As in pokered, a 0-damage continuation still builds a raging foe's Rage
  (`HandleBuildingRage` runs on that path, `core.asm:3243`), and Counter answers it with a miss, since the last
  damage is 0 (`HandleCounterMove`).
- **The binder keeps the battle menu too.** A binder or a Bide user sees the full menu and only its move list is
  skipped (`core.asm:313-316`): FIGHT continues the lock, an item turn counts the trap down inside the bag menu, before
  the foe chooses (`UseBagItem`, `:2261-2268`), so the foe is held unless that was the trap's last turn, and a switch-out zeroes the side's battle status (`SendOutMon`, `:1744-1749`), ending the lock and freeing the foe.
  Bide doesn't count down on an item turn (`ExecutePlayerMove` exits first, `:3085-3087`). Seams: `SkipsBattleMenu`, `TrapCountdown`.
- **Bide releases on its 3rd or 4th turn.** `BideEffect` sets a counter of 2 or 3 on the first turn
  (`engine/battle/effects.asm:764-789`) and the next turn is the first to count it down (`core.asm:3481-3503`). The first
  turn prints "used BIDE!", store turns print nothing, and the release prints "unleashed energy!" with no "used" line.
  Gen 2 has the same length and release line but prints "storing energy!" on a store turn (pokecrystal
  `engine/battle/move_effects/bide.asm:65-68`). Seams: `RollBideTurns`, `BideAnnouncement`.
- **Bide's release ignores types and cannot miss.** `.UnleashEnergy` jumps past the damage calc and `MoveHitTest`
  (`core.asm:3503-3529`), so it hits a Ghost-type; only an empty store misses. Seam: `BideReleaseChecks`.
- **Bide stores the last damage on its own turn, not each hit.** `.BideCheck` adds `wDamage`, shared by both sides,
  on each of the Bide user's turns (`core.asm:3482-3500`). A foe's landed Thunder Wave, Splash or other
  `ResidualEffects1` move, a failed Counter, or a turn it can't move, leaves the value alone, so the previous hit
  counts again; any move that misses its hit test zeroes it (`MoveHitTest`, `core.asm:5328-5332`), so a missed
  Poison Powder or Thunder Wave stores 0, and so does a Counter that passes its checks and then misses; a multi-hit
  move counts one hit; a hit on the Bide user's Substitute, the foe's confusion self-hit and a Jump Kick crash (1)
  count; an item turn under Bide loses the hit before it. Seams: `BideAccumulation`, `SkipsDamageCalculation`,
  `MissZeroesLastDamage`. **Not modelled:** a Mimic at a Fly or Dig target misses inside `MoveHitTest`
  (`effects.asm:1207`, `core.asm:5259-5261`) and so zeroes `wDamage`; ours ends it on the `HitOnSemiInvulnerable`
  `Fails` path and leaves the value. No reader can see it: a Bide user can't be out of reach, and a Counter answering
  Mimic fails on its 0 power. Conversion tests the bit itself and leaves the value in both.
- **Drain, recoil and Struggle read the HP actually lost.** On an overkill pokered rewrites `wDamage` to the HP the
  target had (`ApplyDamageToEnemyPokemon`, `core.asm:4703-4712`), so an overkilling Double-Edge recoils a quarter of
  it, Mega Drain heals half of it and a finishing Struggle recoils half of it (minimum 1 each), and the shared last
  damage after a KO is the capped amount, a confusion self-hit that faints the user included
  (`HandleSelfConfusionDamage` ends in `ApplyDamageToPlayerPokemon`). Our "took N damage" line still shows the computed
  damage (pokered prints no number). A hit that breaks a Substitute leaves `wDamage` whole (`:4873-4875`), but the
  break cancels drain and recoil (below), so only Counter and Bide see the full value. Drain then halves `wDamage` in
  place (`move_effects/drain_hp.asm:2-12`), so a Bide user hit by a faster Absorb, Mega Drain or Leech Life stores
  half the hit; Gen 2 caps on an overkill too, but its `SapHealth` leaves the damage whole. Seams:
  `DrainAndRecoilUseHpLost`, `DrainHealIsLastDamage`.
- **The trapped Pokémon can still switch out, and that frees it.** The battle menu shows to a trapped Pokémon and only
  move selection is skipped (`core.asm:305-322`); the party menu's switch path has no trap check (`:2396-2437`).
  `SendOutMon` clears the enemy's `USING_TRAPPING_MOVE` (`:1755-1756`), and since the switch happens inside the menu,
  before `SelectEnemyMove` (`:338-339`), the binder then chooses its move freely: a Wrap into the switch-in is a fresh use
  that spends PP and rolls a new trap. Ours runs the switch before the enemy picks, too. Seams: `TrapBlocksSwitch`
  (false), `ReplacementEndsTrap`, `MenuActionTiming` (`BeforeFoeChoice`). Gen 2
  forbids the switch (pokecrystal `TryPlayerSwitch`, `engine/battle/core.asm:5166-5176`).
- Considered overpowered; used competitively to completely shut down opponents

#### Type-reduced zero damage
- **A hit the type multiplier rounds to 0 is a miss.** After STAB, each matching type pair scales the damage with
  integer division; a 0 result sets `wMoveMissed` (`core.asm:5171-5176`). Only a 2–3 damage hit into a double resist
  can reach it. The accuracy roll is still drawn (`:3149-3150`), the line is the ordinary miss, not "doesn't affect"
  (`PrintMoveFailureText` picks that only for a 0× matchup), and the miss side effects apply (crash damage,
  Explosion's faint). Fixed-damage categories skip the type step (`SetDamageEffects`). Ours tests the rolled damage:
  a value of 1 or more is never randomized to 0, because damage below 2 skips the roll. Seam: `GENERATION_SEAMS.md`
  §2 (`TypeReducedZeroDamageMisses`).

#### Turn Order
- **Speed decides, with two exceptions:** Quick Attack goes first and Counter goes last; both sides using the same one
  falls back to speed (pokered `engine/battle/core.asm:371-391`). Gen 1 has no priority field; PokeAPI's current values
  (Bide +1; Roar, Whirlwind and Teleport -6) are not Gen 1's. Equal Speeds go to a coin flip (`:392-412`).
- **The order reads the selected move, not the one that runs.** A side that is asleep, frozen or recharging selects
  nothing and keeps its last selection (`:293-312`, `:2938-2947`), so a creature put to sleep after a Quick Attack still
  takes its slot first; a side held by a trap has no selection, so Speed decides (`:316-322`, `:2951-2955`).
  Sleep and freeze are tested before the trap, so a creature asleep in a trap keeps its last selection. It shows in the
  order of messages and of poison, burn and Leech Seed ticks; a side felled by its own tick ends the turn before the foe
  acts. Seam: `PlayerActsFirst`.
- **A replacement enters after the turn** (`:969-992`): it neither acts nor takes a tick. In Gen 2 it enters at the faint and
  the between-turn effects (screens, weather) still reach it, but not poison, burn or Leech Seed (pokecrystal
  `core.asm:211-223`, `:885-891`). Seam: `ReplacementEntry`.
- **A faint clears the player's Pokémon's major status** (`:1022-1024`), so a revived one comes back healthy. Every party
  and status screen prints "FNT" at 0 HP instead of a status (`PrintStatusCondition`, `home/pokemon.asm:311-325`).
  Gen 2 does both (pokecrystal `core.asm:2669-2670`, `engine/pokemon/mon_stats.asm:366-387`). Seam: `FaintClearsStatus`.
  **Not modelled** (ruling 2026-12-15): the clear writes register `a`, which is `$80`, not 0, while the low-health alarm
  is on (`:1011-1024`, `home/delay.asm:15-18`). The HUD redraw switches the alarm off at 0 HP (`:1855-1868`), so only a
  double knockout in a trainer battle, by the player's own recoil or Explosion at red HP, gets there. A Revive doesn't
  write the status, so the creature then reads "OK" but still counts as statused: Poison Powder fails on it
  (`engine/battle/effects.asm:89-92`).

#### Thrash / Petal Dance
- **Attack for 3 or 4 turns, at 1/2 each.** `ThrashPetalDanceEffect` sets a counter of 2 or 3 on the first turn
  (pokered `engine/battle/effects.asm:800-805`); each later turn decrements it and still attacks, including the
  turn it reaches zero (`core.asm:3538-3541`, enemy `:5913-5916`). The counter is not the attack count.
- **A miss still locks.** The effect runs before the hit test (`core.asm:3130-3133`, hit test `:3150`), so a
  first-turn miss or immunity starts the lock, and a missed later turn still counts toward it. Seam:
  `RampageMissedTurn`.
- **The lock's end confuses the user silently** with a fresh 2–5 counter (`core.asm:3542-3552`): no "became
  confused!" line, and the counter is rewritten even when the user is already confused.
- **A repeat turn says "is thrashing about!", not "used".** `.ThrashingAboutCheck` prints `ThrashingAboutText` and
  jumps past `DisplayUsedMoveText` (`core.asm:3118`, `:3536-3541`); the attack still animates. Gen 2 prints "used"
  every turn (pokecrystal `data/moves/effects.asm:811-816`) and, like Gen 1, confuses silently with a fresh counter
  (`engine/battle/effect_commands.asm:4888-4920`).

#### Fly / Dig
- **The charge turn is out of reach, but only for Fly and Dig.** `ChargeEffect` sets `INVULNERABLE` for Fly (by its
  effect) and Dig (by its move number); Solar Beam, Razor Wind, Skull Bash and Sky Attack charge in plain sight
  (pokered `engine/battle/effects.asm:1010-1020`).
- **A hit misses with no accuracy roll.** `MoveHitTest` checks the bit before the roll and before X Accuracy, so X
  Accuracy doesn't get through, and a damaging move has already drawn its crit and damage (`core.asm:5259-5261`).
  Swift returns before the check and hits (`:5247-5250`); Bide's release skips the hit test and hits (`:3528`).
- **Moves that never run the hit test still land:** Roar and Whirlwind (`ResidualEffects1`, `:3124-3127`),
  Transform, Haze, and every self-targeting move. Transform's own check is bugged
  (`engine/battle/move_effects/transform.asm:5-20`): it never fires against the target, and fires only for a
  player-side user that is itself stranded by the glitch below, which then fails. We don't replicate that one-sided
  case (waived 2026-11-09); Transform always lands. A status move misses with its usual line ("didn't affect", or
  "But it failed!" for a stat-down, confusion or Disable move, `effects.asm:1366-1367`), and Leech Seed "<TARGET> evaded
  attack!" (`leech_seed.asm:2-32`, `data/text/text_3.asm:254-257`). Mimic and Conversion check the bit themselves: "But it failed!" (`effects.asm:1221`,
  `:1245`, `:1272`; `move_effects/conversion.asm:14`).
- **Cleared on any charge move's release** (`core.asm:3116`, enemy `:5500`) and by a confusion self-hit (`:3432`).
  Haze doesn't touch it.
- **The glitch:** full paralysis and "is disabled!" clear the charge but not the bit (`:3463`, `:3650-3660`). The
  Pokémon stays out of reach on every later turn until it next completes a charge move or leaves the field. Disable
  misses a Pokémon that is out of reach, so the "is disabled!" route needs the Disable to land first: a Fly or Dig
  slot is disabled, then Metronome or Mirror Move calls that move, and its release turn stops at "is disabled!"
  (the check matches move numbers, `core.asm:3437-3446`; `DisableContractTests`).
- **The sprite leaves and returns, not always with the bit.** The charge turn plays Teleport's squash for Fly and a slide
  down for Dig, then the line (`effects.asm:1010-1031`). The release brings the sprite back, after the strike on a hit
  (`FlyAnim`, `DigAnim`, `data/moves/animations.asm`) and before the miss line on a miss (`core.asm:3184-3197`). Full
  paralysis and a confusion self-hit bring it back too (`:3459-3476`), so a paralysed flyer is in view but still can't
  be hit. "is disabled!" plays nothing (`:3437-3446`), so that user stays hidden until a later animation redraws it.
  Ours returns the sprite just before the strike, because our lunge needs a visible attacker, and Dig's user reappears
  without sliding up (waived 2026-12-16; planned with the move animations, `TODO.md` §4.5). Gen 2 also brings the
  sprite back on "is disabled!" (pokecrystal `effect_commands.asm:313-314`, `CantMove` `:333-357`).
- **Gen 2** splits the bit into flying and underground: Gust, Whirlwind, Thunder and Twister hit a flying Pokémon, and
  Earthquake, Fissure and Magnitude one underground (pokecrystal `engine/battle/effect_commands.asm` `.FlyDigMoves`).
  Seam: `GENERATION_SEAMS.md` §2, Fly and Dig out of reach.
- **Every charge move pays its PP on the release.** The charge turn jumps to the move effect before
  `DisplayUsedMoveText` and `DecrementPP` (`core.asm:3098-3110`), and the release pays (`:3112-3122`), so a charge lost
  to full paralysis, a confusion self-hit or "is disabled!" costs no PP. A charge move called by Metronome or Mirror
  Move nets 0 on its charge turn, since `ReloadMoveData` refunds the caller (`:4997-5007`, `:5043-5072`), and pays from
  the calling slot on the release. Gen 2 pays on the charge turn: `doturn` runs before `charge` (pokecrystal
  `data/moves/effects.asm:1193-1197`). Seam: `GENERATION_SEAMS.md` §2, Two-turn PP.

#### "Doesn't affect" vs "didn't affect"
- **Two lines, one word apart.** "It doesn't affect <TARGET>!" is type immunity only (`_DoesntAffectMonText`, pokered
  `engine/battle/core.asm:3718-3733`; Thunder Wave on a Ground-type, `paralyze.asm` `.doesntAffect`). "It didn't
  affect <TARGET>!" (`_DidntAffectText`, `effects.asm:1416-1423`) is a status move that lands on nothing: a foe that
  already has a major status, Poison Powder / Toxic on a Poison-type, or a miss.
- **A missed status move says "didn't affect", not "missed".** A 0-power move skips the main hit test
  (`core.asm:3145`); Sleep, Poison and Paralyze moves roll accuracy inside their effect and print `_DidntAffectText`
  when it fails (`effects.asm:53-57`, `:108-113`).
- **The status check comes first.** Those effects test "already statused" (and Poison-type) before the hit test and
  before Thunder Wave's Ground check, so Thunder Wave on a paralyzed Ground-type says "didn't affect" and a statused
  target draws no accuracy roll.
- **Sleep and paralysis moves land through a Substitute (Gen 1).** Poison moves print "didn't affect" on one; confusion
  and stat-down moves print "But it failed!", also on a miss. Gen 2's Substitute stops them all, and its accuracy check
  comes first. Gen 1's Mist stops only a primary stat-down move, before the accuracy roll and past X Accuracy, printing
  "But it failed!"; Gen 2's also stops secondary drops, with its own line. Seam: `GENERATION_SEAMS.md` §2, Pre-hit checks.

#### Roar / Whirlwind / Teleport
- **One routine, branched by move.** `SwitchAndTeleportEffect` (`engine/battle/effects.asm:810-911`) runs all three.
  Teleport makes the *user* flee; Roar and Whirlwind the target. The success line names the move: "<USER> ran from
  battle!", "<TARGET> ran away scared!", "<TARGET> was blown away!" (`:903-909`, `data/text/text_3.asm`). Every
  Teleport failure, a failed roll or a trainer battle, prints "But, it failed!" (`:836-838`, `:852-854`; the enemy's
  `ConditionalPrintButItFailed` at `:896` always prints, as `wMoveDidntMiss` is 0 for a residual effect,
  `core.asm:5477`). Gen 3+ Teleport always escapes a wild battle.
- **A flee ends the battle on the spot.** `MainInBattleLoop` returns as soon as `wEscapedFromBattle` is set, after
  either side's move and before that side's poison/burn/Leech Seed tick (pokered `engine/battle/core.asm:419-421`,
  `:430-432`, `:443-445`, `:457-459`). When the slower side flees, the faster side's own tick has already run.
- **Wild level roll, for either side's user.** Succeeds outright when the user's level is at least the target's,
  otherwise when `rand[0, user + target] >= target / 4`; a failure prints "It didn't affect <TARGET>!"
  (`engine/battle/effects.asm:810-888`). In a trainer battle the move fails: "<TARGET> is unaffected!".
- **No accuracy roll.** The effect is in `ResidualEffects1`, which skips the hit test (`core.asm:3124-3127`), so
  Whirlwind's 85 accuracy is never used, and type immunity doesn't apply (Roar works on a Ghost-type).
- **Gen 2** keeps the roll and the immediate end, but rolls accuracy, prints "But it failed!", and in a trainer battle
  drags out a random party member instead (pokecrystal `engine/battle/effect_commands.asm` `BattleCommand_ForceSwitch`).

#### Counter and Mirror Move
- **Counter keys on the foe's move, not on the damage the user took.** It misses when the foe selected Counter, or
  the foe's loaded move has 0 power or isn't Normal or Fighting, or the shared `wDamage` is 0, and otherwise deals
  2× `wDamage` (`HandleCounterMove`, `core.asm:4547-4610`). So Counter misses after the foe's Normal move misses
  (Mega Kick) or after a Growl or Splash, answers a hit its own Substitute soaked, doubles the user's own earlier
  Counter again when the foe is fully paralysed (the foe's loaded move is still its last executed one,
  `GetCurrentMove` runs after the status checks, `:3091-3095`), and both Counters miss when both sides use it. An
  enemy's Counter on the player's item or switch turn reads the player's previous selection and can hit the
  incoming Pokémon. Bide's release counts as a Normal move with power (`:3508-3509`), so Counter answers it, but not
  Bide's earlier turns. Seam: `GENERATION_SEAMS.md` §2, Counter.
- **An asleep, frozen or recharging Pokémon selects nothing.** The player's move menu and `SelectEnemyMove` both
  skip it (`core.asm:310-312`, `:2938-2947`), so a pick made that turn leaves Counter's record as it was; a Struggle
  pick likewise loads nothing until Struggle runs. Seam: `SkipsMoveSelection`.
- **Not modelled (invisible): a failed Mirror Move's selection.** `MirrorMoveCopyMove` writes the foe's used move (0
  or MIRROR_MOVE) into the user's own `w*SelectedMove` before failing (`:4977-4980`); ours keeps Mirror Move there. No
  reader tells them apart: neither is Counter, and the loaded Mirror Move has 0 power.
- **Not modelled: the move menu's cursor rewrites the selection.** pokered updates `wPlayerSelectedMove` whenever
  the cursor rests on a move (`core.asm:2869`), so backing out of FIGHT and switching changes what an enemy Counter
  reads. Our menu has no hover state, so the record keeps the last move actually picked.
- **Not modelled (ruled by Mo 2026-12-10): the move menu's refusal lines.** pokered lets the player pick a 0-PP or
  disabled move, prints "No PP left for this move!" or "The move is disabled!" and reopens the menu (`core.asm:2643-2679`,
  `data/text/text_2.asm:962-970`). Our menu greys every move the server marks unselectable (`MoveInfo.Selectable`) and
  prints nothing; showing the lines would need the server to send why a move is refused.
- **Mirror Move copies the last announced move.** A turn with no "used" line records nothing, so after a switch Mirror
  Move fails against a foe still thrashing. A failed Mirror Move stays the user's last move, so the foe's Mirror
  Move fails against it; Struggle is recorded and copyable; any send-out erases both sides' last move
  (`MirrorMoveCopyMove`, `:4961-4989`; `UsedMoveText`, `engine/battle/used_move_text.asm:9-18`; `SendOutMon`
  `:1741`). A two-turn move is recorded on its release, the turn that prints "used" (`core.asm:3101-3116`). Seam:
  `GENERATION_SEAMS.md` §2, Mirror Move (`TwoTurnMoveRecordedOn`).

#### Mimic

- The player chooses which of the foe's moves Mimic copies, from a menu of the foe's moves with no cancel; the
  enemy's Mimic copies a random filled slot (pokered `engine/battle/effects.asm:1211-1261`, `core.asm:2508-2556`).
  It copies a move the user already knows too: there is no such check (`:1205-1267`). Seams: `MimicPickFor`,
  `MimicCopyPp`, `MimicFailsOnKnownMove`, `MimicWritesInto` (`GENERATION_SEAMS.md` §2, Who picks what Mimic copies).
- Any move can be copied, Mimic included, and a copied Mimic copies again. The copy keeps Mimic's PP: only the
  move id is written into the slot (`effects.asm:1262-1267`).
- A missed accuracy roll prints "But it failed!", not "missed" (`:1207-1210`, `:1273-1274`).
- A target in the air (Fly) or underground (Dig) makes Mimic fail with "But it failed!" (`:1222`, `:1246`, `:1274`).
  That miss also zeroes the last damage in pokered, which ours doesn't model (see Bide).
- Not modelled: pokered's enemy rolls `BattleRandom & 3` and retries on an empty slot; ours draws once over the filled
  slots. The odds are the same; only the number of RNG draws differs.
- A Mimic called by Metronome or Mirror Move writes its copy into the calling slot, the one at `wPlayerMoveListIndex` /
  `wEnemyMoveListIndex` (`effects.asm:1262-1267`), which keeps that slot's PP. `AttackAction.ExecuteInner` passes the
  outermost calling slot down, and every slot holding a copy reverts on a switch and at battle end. Each slot Mimic
  writes keeps its copy: a later Mimic never restores an earlier slot (`effects.asm:1262-1267` writes only the one slot).
- Metronome can call Mirror Move (`core.asm:5013-5035` rejects only Metronome and Struggle), so Metronome → Mirror Move
  → Mimic writes the copy into the Metronome slot. Seam: `GENERATION_SEAMS.md` §2, What Metronome can call.
- Not modelled: a transformed user gains party PP on each Metronome or Mirror Move call. pokered's `IncrementMovePP`
  always raises the party slot's PP (`core.asm:5043-5066`), while `DecrementPP` returns early for a transformed user
  before touching it (`engine/battle/decrement_pp.asm:21-22`, party PP at `:32`). Our Transform keeps its own moveset,
  so neither runs.
- Gen 2 reportedly copies the target's last-used move instead (unverified against pokecrystal).

#### Status Quirks
- **Gen 1 has NO end-of-turn residual phase — each creature takes its own Burn/Poison/Bad Poison/Leech Seed
  tick immediately after its own action** (verified 2026-09-20 against pret/pokered `engine/battle/core.asm`,
  `MainInBattleLoop` lines 413-468; `HandlePoisonBurnLeechSeed` keys off `hWhoseTurn`). The real order is:
  **A acts → A's own residual → if A fainted, jump to A's faint handler (B never acts) → else B acts → B's own
  residual → if B fainted, B's faint handler.** Consequences: (1) the faster creature's tick lands *before* the
  slower one acts; (2) if the faster creature dies to its own tick, the slower one never acts that turn;
  (3) a residual-caused double-faint is impossible (the first faint jumps to the handler); (4) a faint from a
  direct hit ends the turn because the not-yet-run ticks never happen — the Smogon RBY Mechanics Guide's "if a
  Pokémon faints, the turn ends there and then; end-of-turn effects are skipped" is the same behavior described
  as if it were a phase. Gen 2 keeps the per-side tick: pokecrystal's `Battle_PlayerFirst`/`Battle_EnemyFirst`
  call `ResidualDamage` after each side's move (`engine/battle/core.asm:891-954`); only Leftovers, weather and
  Future Sight wait for `HandleBetweenTurnEffects` (`:223`). A residual phase after both actions is a later
  generation's shape (corrected 2026-11-29; an earlier note gave it to Gen 2).
  **Modelled (2026-11-30)**, behind `ResidualFollowsOwnAction` (`GENERATION_SEAMS.md` §2, Residual). `Battle`
  gives each side a slot: its action (run, or lost to a status check), then its own residual unless its
  foe fainted or a flee ended the battle; any faint stops the queue. Four more Gen 1 details ride with it:
  - **The faint is tested only after every tick** (`HandlePoisonBurnLeechSeed`, `:470-532`, test at `:525-527`). A
    seeded creature that faints to poison is still drained and its seeder heals; a creature felled by its own move
    while the foe stands (recoil, a missed Explosion, a confusion self-hit) still takes its tick, since pokered's KO
    exit reads only the foe's HP (`:3238-3242`). Gen 2 tests first and between ticks (`ResidualDamage`, `:1010`,
    `:1061`).
  - **Leech Seed on a badly poisoned creature is a Toxic tick** (`_DecreaseOwnHP`, `:546-591`): it reads and advances
    the counter, so the counter rises twice a turn and the drain outgrows the poison. Gen 2 drains a flat 1/8.
  - **A Leech Seed overkill heals the full tick** (`:616-666`): the seeder gains more HP than the victim had. Gen 2
    heals only the HP lost (pokecrystal `SubtractHP`, `core.asm:1800-1829`).
  - **Toxic floors the 1/16 first** (`:561-591`): `max(1, MaxHP/16) × counter`, so 40 max HP at counter 3 deals 6.
  - **A switch or item turn keeps a player slot** for the residual, ordered by the stale `wPlayerSelectedMove` (no
    switch resets it) and then the on-field creature's Speed (`:370-412`): a poisoned switch-in after a Quick Attack
    turn ticks before the foe acts. Each battle starts it at 0 (`InitBattleVariables` zeroes `wMiscBattleData`,
    `ram/wram.asm:437-522`), so a first-turn switch goes by Speed; a replacement or a turn that selects nothing
    (sleep, recharge) keeps it. Gen 2 puts the player's slot first (`DetermineMoveOrder`, `:477-480`).
  The binding-trap countdown sits outside this: the engine ticks it at turn end regardless of a faint
  (`StatusResolver.TickTurnCounters`). Disable counts down in the disabled mon's own pre-move check instead
  (`GENERATION_SEAMS.md` §2, Pre-move checks). History of the direct-hit fix (reported log, 2026-09-13):
  `docs/TODO_ARCHIVE.md` → "End-of-turn residual fired even after a same-turn faint".
- **Hyper Beam**: does NOT require a recharge turn if it KOs the target — the sibling half of the same faint
  rule above, and read off the same `FaintEndsTurnImmediately` member. **The recharge turn has no battle menu**:
  `NEEDS_TO_RECHARGE` jumps past `DisplayBattleMenu` (pokered `engine/battle/core.asm:293-296`), so the player can't
  switch or use an item during it (corrected 2026-11-15; an earlier note said a switch was legal). Seam:
  `SkipsBattleMenu`
- **Focus Energy / Dire Hit**: bug causes it to **quarter** the crit rate instead of quadrupling it; a high-crit move
  from base speed 64 up loses less (formula under Stats)
- **Sleep**: Pokémon wakes up before acting — but **cannot act** on the turn it wakes (pokered
  `engine/battle/core.asm:3346-3353`). Seam: `WakingCostsTheTurn`
- **Burn**: halves the Attack stat; has no effect on Special (no Sp. Atk yet)
- **Poison**: causes damage outside battle; Pokémon **can faint** from overworld Poison in Gen 1
- **Toxic / Bad Poison**: escalating damage in-battle, but **switching out resets the ramp and reverts it to
  regular Poison** — the toxic escalation is a battle-only volatile in Gen 1, so leaving the field (a mid-battle
  voluntary switch-out *or* the cross-encounter carry) downgrades it: `IBattleRules.CarryStatusOutOfBattle`
  turns `BadPoison → Poison` and `ResetBattleState` clears the counter (`ToxicCounter` back to 1) on the way
  back in. (Corrected 2026-07-24: the earlier "switching does not reset the counter" line was wrong for Gen 1
  and already contradicted the Haze entry below.)
- **Toxic outlives Rest and a Full Restore used below full HP** (verified 2026-12-02): both overwrite the status byte
  and leave the `BADLY_POISONED` bit and its counter (`move_effects/heal.asm:29-37`, `item_effects.asm:1153-1176`).
  The creature looks cured, but a Leech Seed drain, and any later burn or regular poison, ticks at `max(1, MaxHP/16) ×
  counter` from where Toxic stopped. Every other status cure, a Full Restore at full HP, Haze and a switch-out clear
  the bit; a new Toxic restarts the counter. Gen 2's Rest and items clear it. Seam: `GENERATION_SEAMS.md` §2, Toxic
  after a cure. A trainer's Full Heal clears the bit too (`AICureStatus`, `trainer_ai.asm:619-636`).
  **Not modelled** (no foe carries one): a trainer's Full Restore clears it below full HP as well (`:463-464`).
- **Badge boosts**: your own Gym Badges passively boost corresponding stats in battle. **Not modelled** (badges are won but have no effect yet):
  pokered re-applies them to every stat on each player stat-up and each foe stat-down, so they stack
  (`effects.asm:497-499`, `:687-689`)
- PP is **not enforced for AI trainers** — opponents can use moves infinitely: pokered calls `DecrementPP` only on the
  player's side (`core.asm:3119`), so a foe Struggles only when its one move is disabled (`SelectEnemyMove`,
  `:2960-2966`). Gen 2's foes pay PP and skip a move at 0. Seam: `GENERATION_SEAMS.md` §2, Who pays PP.
- **Haze** (`GENERATION_SEAMS.md` §2, Haze): resets both battlers' stat stages, Confusion, Disable, X Accuracy, Mist,
  Focus Energy, Leech Seed, Reflect, and Light Screen — but cures the non-volatile status (Sleep/Freeze/Burn/Paralysis/Poison)
  only on the **target**, never the user's own; a self-inflicted Toxic still downgrades to a regular
  Poison either way. An active Transform (or a Mimic'd move) is **not** reverted by Haze — only a
  battle-boundary reset undoes those. If Haze cures a target's Sleep/Freeze, that target still
  **forfeits its already-chosen action for that same turn** rather than getting to act immediately —
  it's simply free again from the next turn on. It prints "All STATUS changes are eliminated!"
  (`data/text/text_3.asm:269-272`). Gen 2's Haze resets only the stat stages and prints "All stat changes were
  eliminated!" (pokecrystal `effect_commands.asm:6002-6031`, `data/text/battle.asm:861-864`).
- **Substitute shields its holder from flinch** — including on the hit that *breaks* the decoy (verified
  2026-10-03 against pret/pokered master). `engine/battle/effects.asm` `FlinchSideEffect:` opens with
  `call CheckTargetSubstitute` / `ret nz` (tests `HAS_SUBSTITUTE_UP` on the target's `wBattleStatus2`), so a
  hit on a creature behind a decoy never flinches it. On the breaking hit, `engine/battle/core.asm`
  `AttackSubstitute` clears `HAS_SUBSTITUTE_UP` and then `.nullifyEffect` zeroes the attacker's
  `wPlayerMoveEffect`/`wEnemyMoveEffect`, so no secondary effect (flinch included) runs on that hit either.
  Gen 2 blocks it too (pokecrystal `engine/battle/effect_commands.asm:5357-5359`). Seam:
  `SubstituteStopsSecondary(Flinch)` (`GENERATION_SEAMS.md` §2, Substitute and secondaries). `FlinchEffect` reads the
  `AttackAction` impact-time snapshot (`_targetShieldedAtImpact`) that already covers the breaking hit. Pinned by
  `FlinchContractTests.SubstituteShieldsTheTargetFromFlinch` (decoy survives / decoy breaks). History:
  `docs/TODO_ARCHIVE.md` → "Repo-sweep R1/R2/R3 — five small fixes", item 2.
- **Breaking a Substitute cancels the attacker's post-damage effects (Gen 1).** The zeroed effect byte (above) also
  stops what pokered runs after the damage: Hyper Beam doesn't recharge, Explosion and Self-Destruct don't faint the
  user, recoil and the drain heal don't apply, and Pay Day scatters nothing. Struggle's recoil is cancelled too: pokered's
  Struggle carries `RECOIL_EFFECT` (`data/moves/moves.asm:178`). A multi-hit move (Fury Attack, Double Kick, Twineedle)
  whose first strike breaks the decoy stops after that strike with no "Hit N times" line; a break on a later strike
  changes nothing. A hit the decoy survives keeps all of these, and Wrap still traps. Gen 2 keeps the recharge and the
  Explosion faint, exempts multi-hit moves, and reduces recoil and drain to 1 HP after any Substitute hit. Seam:
  `GENERATION_SEAMS.md` §2 (`SubstituteBreakCancels`).
  - **Secondary effects on the breaking hit.** pokered skips them because the byte is zeroed; ours skips the foe-targeted
    ones through the impact-time shield snapshot instead (the flinch entry above), and confusion through
    `SubstituteBreakCancels`, since a surviving decoy doesn't stop it. The break does not gate a
    self-targeted secondary; no Gen 1 move has one.
- **Rage locks its user in only once it connects (Gen 1).** `RageEffect` (`engine/battle/effects.asm`), the only
  setter of `USING_RAGE`, runs from the `AlwaysHappenSideEffects` dispatch after the damage. A miss jumps from
  `PrintMoveFailureText` to `ExecutePlayerMoveDone` and skips that dispatch, and a type immunity ("doesn't affect")
  takes the same miss path, so neither starts the lock; a Substitute break zeroes the effect byte the dispatch reads.
  Once raging, `.RageCheck` zeroes the effect each turn and the bit stays set, so a later miss keeps the lock. The
  locked turns spend no PP (`decrement_pp.asm:11-12`), so Rage costs 1 PP however long it runs. Seam:
  `GENERATION_SEAMS.md` §2 (`RageLock`, `RageStartsBeforeHitTest`, `SubstituteBreakCancels`).
- **Rage builds after every strike that passes the hit test (Gen 1).** `HandleBuildingRage` ends each strike while the
  target has HP (`core.asm:3236-3243`), so Double Kick builds twice, fixed-damage moves, Super Fang, Psywave, Counter and
  Bide's release build, and so does a strike a Substitute soaks. A missed or type-immune Explosion still reaches it
  (`:3222-3225`), and Disable reaches it before its own hit test, so a Disable that misses still builds. A raging
  **player** keeps a flinch from a slower foe into the next turn, because the turn-start reset is skipped for both sides
  while the player rages or owes a recharge (`core.asm:293-300`); a raging foe's flinch is cleared. Gen 2 builds on
  the same strikes but not on a missed Explosion or Disable, and skips the reset only for a recharge. Seam:
  `GENERATION_SEAMS.md` §2 (`RageBuildsOn`, `FlinchesSurviveTurnEnd`).
  - *Not modelled:* the line order of recoil moves and Pay Day against a raging target. pokered applies recoil and Pay
    Day among the always-happen effects, before the build; ours applies them in the post-damage effects, after the
    secondary effects, so "hit with recoil" and "Coins scattered everywhere!" print after the Attack rise instead of
    before (ruling 2026-12-08: noted, not fixed with the Rage item).
  - Disable builds before any of `DisableEffect`'s checks, so one that hits, misses or finds a move already disabled
    builds alike. Ours clears flinches at the end of the turn, pokered at the start of the next (`core.asm:289-300`);
    nothing runs between them that changes the outcome, since a replacement's battle state starts clear and Rage can't
    flinch.
- **Substitute (Gen 1):** costs ⌊MaxHP/4⌋ and fails only when HP is *below* the cost, so a user with exactly the
  cost raises the decoy and is left at 0 HP, fainting itself (pokered `move_effects/substitute.asm:32-43`, a
  documented bug). The decoy holds ⌊MaxHP/4⌋ and breaks only on an underflow (`core.asm:4873-4877`): damage equal to
  its HP leaves it standing at 0. Ours models that as `cost + 1` HP breaking at 0, which is the same breakpoint.
  Seam: `SubstituteCost`, `SubstituteFailsAtExactCost`, `DecoySurvivesAtZero` (`GENERATION_SEAMS.md` §2). The self-KO applies to both
  sides, so the foe AI can faint itself too, as on the cartridge. A zero cost (MaxHP < 4) is unreachable: Gen 1
  HP adds Level + 10, so MaxHP is at least 11.
- **A self-hit or crash behind a Substitute strikes the foe's (Gen 1):** the user takes nothing. Each side has one
  Substitute HP byte (`ram/wram.asm:448-449`), zeroed only at battle start, so it survives switches. With no foe
  Substitute the leftover byte (`BattleState.SubstituteRemnant`, carried by `Battle.BringInMember`) is struck instead:
  a byte at or above the damage only drops and prints "took damage"; below it, the byte wraps and the break line
  prints too, with nothing else changing. A setup that is too weak still writes the byte, before its HP check
  (`move_effects/substitute.asm`). Seam: `GENERATION_SEAMS.md` §2. Not replicated, waived 2026-11-08 as unobservable:
  a break also zeroes the attacker's move-effect byte (`.nullifyEffect`), but a self-hit or crash has already ended
  the move.
- **Substitute's lines differ by generation.** Both print "The SUBSTITUTE took damage for <TARGET>!" on every hit,
  including the breaking one. Gen 1 then prints "<TARGET>'s SUBSTITUTE broke!" and Gen 2 "… faded!". Gen 1's setup
  line is "It created a SUBSTITUTE!" and Gen 2's "<USER> made a SUBSTITUTE!". Both print "<USER> has a SUBSTITUTE!"
  with one already up and "Too weak to make a SUBSTITUTE!" without the HP. Seam: `GENERATION_SEAMS.md` §2.
- **A soaked hit still prints its crit and effectiveness lines,** after the Substitute lines, in Gen 1 and Gen 2. A
  self-hit or crash prints neither. Gen 1 says "Critical hit!", "One-hit KO!" and "It's super effective!"; Gen 2 "A
  critical hit!", "It's a one-hit KO!" and "It's super-effective!". On a Gen 1 multi-hit move the crit line prints only
  for the first strike, though every strike deals crit damage; its effectiveness line repeats on every strike. A
  one-hit KO never prints "Critical hit!" (the two share one slot), prints "One-hit KO!" only when the Speed check
  passes, and then prints its effectiveness. Seam: `GENERATION_SEAMS.md` §2.
- **Disable** picks a random move with PP left (`DisableTarget`, `GENERATION_SEAMS.md` §2), and the lock is enforced at move selection by slot (`Battle` and
  `IBattleInput` skip `DisabledMove`) and again by the pre-move "is disabled!" check by move number: a move disabled
  after it was chosen, a Mimic copy of the disabled move in another slot, or a called move's continuation with that
  number (`core.asm:3437-3446`). Its countdown is in `GENERATION_SEAMS.md` §2, Pre-move checks.
  - After Transform the disabled move number is kept, so "is disabled!" still stops that move if the copied moveset has
    it, as in pokered (`DisableContractTests`). Not modelled: pokered's menu also keeps the old slot index blocked,
    whatever move it now holds (the slot is in the high nibble of `wPlayerDisabledMove`, `core.asm:2845-2852`); here
    the menu block falls away with the old moveset. It needs a Mew disabled before it transforms.
  - Against a foe, pokered's Disable ignores PP (`effects.asm:1324-1344`, non-link enemies skip the PP check); here it
    picks only a move with PP left, which is the same pick, since a Gen 1 foe never spends PP (Who pays PP). Against a
    foe that pays PP and has none left, it prints "But it failed!".
- **Conversion** copies both of the target's types and prints "Converted type to <TARGET>'s!" (pokered
  `engine/battle/move_effects/conversion.asm`, `data/text/text_3.asm:264-266`); ours printed "<USER> changed its type to
  <TYPE>!" until 2026-12-09. Seams: `ConversionSource`, `ConversionLine` (`GENERATION_SEAMS.md` §2, Conversion).
- **Leech Seed lands through a Substitute** in the English RBY this engine targets (reported blocked only in the
  Japanese games and Pokémon Stadium, which is unverified). pokered `engine/battle/move_effects/leech_seed.asm` has no
  Substitute check (verified by `requirements-review` 2026-10-29). `LeechSeedEffect` is therefore not
  gated on `TargetShieldedBySubstitute`, unlike the foe's status and stat secondaries; don't
  "consistency-fix" it. Later generations block it (unverified).
- **Psybeam and Confusion confuse through a Substitute (Gen 1).** `ConfusionSideEffect` goes from its 10% roll straight
  to the infliction, with no `CheckTargetSubstitute` (pokered `engine/battle/effects.asm:1115-1119`), so the confusion
  lands while the decoy holds. A hit that breaks the decoy zeroes the effect byte first and confuses nobody
  (`core.asm:4895-4901`). Supersonic and Confuse Ray do check, and fail. Gen 2's Substitute stops the secondary too
  (pokecrystal `engine/battle/effect_commands.asm:5742-5743`), on the breaking hit as well: `effectchance` tests it before
  the damage (`:1851-1874`). Seam: `GENERATION_SEAMS.md` §2 (`SubstituteStopsSecondary(Confuse)`,
  `SubstituteBreakCancels`).

#### Battle Items
- A booster with nothing to do is **used up anyway**: a second Dire Hit, Guard Spec or X Accuracy only re-sets its
  flag, and an X-item is removed *before* the raise, so at +6 it is spent and "Nothing happened!" follows (pokered
  `engine/items/item_effects.asm:1544-1663`). Dire Hit and Guard Spec print only "<PLAYER> used <ITEM>!"
  (`PrintItemUseTextAndRemoveItem`). Seam: `IBattleRules.RepeatFlagItemRefused` / `CappedXItemRefused`.
- An item that **can't be used costs no turn**: "It won't have any effect." prints and the bag menu reopens
  (`ItemUseNoEffect` → `ItemUseFailed` zeroes `wActionResultOrTookBattleTurn`; `UseBagItem` then takes
  `jp z, BagWasSelected`, `engine/battle/core.asm`). This applies to a Potion at full HP, a cure with no matching
  status, a Revive on a live Pokémon, and an Ether or Elixir with nothing to restore. The foe neither picks nor
  moves, and a binder's trap counts down only after a success. Seam: `IBattleRules.FailedItemUseSpendsTurn` (false).
  Ours reopens the bag list as Gen 1 does (the client's `reopenBag` flag, set by the `ItemUseFailed` step), except
  after a refresh or reconnect, which shows the action menu.
- **PP items work on a fainted Pokémon**: `ItemUsePPRestore` never reads the HP (pokered
  `engine/items/item_effects.asm:1954-2128`; Gen 2 the same, pokecrystal `:2287-2470`), so a member can be refilled and
  then revived. Every other medicine but a Revive needs a living one. Seam: `IBattleRules.ItemTargetFor`.
- **A PP item refills the Pokémon's own moves, then overwrites its battle PP**: `ItemUsePPRestore` lists and refills the
  party moves, then copies all four party PP over `wBattleMonPP` (pokered `engine/items/item_effects.asm`,
  `.afterRestoringPP`). A transformed Ditto's TRANSFORM is refilled, its first copied move takes TRANSFORM's PP and the
  others drop to 0. The copied PP ignores the copied move's maximum, so a copied Hyper Beam can read 10/5 until the battle
  ends. A Mimic copy stops at MIMIC's 10 PP. Gen 2 leaves a transformed Pokémon's battle PP alone and updates
  only slots whose move still matches (pokecrystal `BattleRestorePP`). Seam: `IBattleRules.PpItemOverwritesCopiedPp`.
- **No item cures confusion**; Gen 2's Full Heal and Full Restore do, on the active creature (pokecrystal
  `engine/items/item_effects.asm:1395-1467`). Seam: `IBattleRules.CureAllItemCuresConfusion`.
- **A Master Ball always catches, and no ball works on a trainer's Pokémon**: `ItemUseBall` skips the catch roll for it
  (pokered `engine/items/item_effects.asm:194-195`) and a trainer battle blocks every ball (`:113`). Seam:
  `IBattleRules.BallRefusalVsTrainer`. Ours departs from Gen 1 in four ways, by design (`ENCOUNTER_DESIGN.md` §4): a
  blocked ball is kept (`ThrowBallAtTrainerMon` spends it, `:2303`), a catch pays XP (Gen 1 pays none), the
  creature joins as a fresh full-HP copy instead of with its current HP and status, and a full party chooses between
  releasing a member, the PC and declining (Gen 1 always sends the catch to the PC box, and refuses the throw when the box
  is full too).
- **The PC holds 12 boxes of 20** (pokered `constants/pokemon_data_constants.asm`; Gen 2 has 14 of 20, pokecrystal the same
  file), and never takes the last party member (`engine/pokemon/bills_pc.asm`). Storing keeps HP, status and PP. Taking out
  recalculates the stats, Stat Exp included, and leaves the current HP (the "box trick", `_MoveMon` in
  `engine/pokemon/add_mon.asm`). Gen 2 recalculates too, and also restores HP and status but not PP (pokecrystal
  `engine/pokemon/move_mon.asm`); that is not modelled, and needs a `PcRules` value when Gen 2 is built. Seam:
  `GenerationProfile.Pc`. Ours departs by design (`ENCOUNTER_DESIGN.md` §4): one list instead of boxes, one member that can
  still fight has to stay, a full party can swap one for one, and nothing is released there.
- **An evolution stone can't be cancelled and needs no level**: `ItemUseEvoStone` sets `wForceEvolution`, and
  `Evolution_CheckForCancel` then ignores B (pokered `engine/items/item_effects.asm`, `engine/movie/evolution.asm:155-160`).
  Nothing checks for 0 HP, so a fainted Pokémon evolves too, and the max-HP gain added to its current HP brings it
  back alive (`engine/pokemon/evos_moves.asm:183-204`; Gen 2 the same, pokecrystal `engine/pokemon/evolve.asm`). Stones
  are refused in battle. Seams: `IEvolutionRules.CanBeCancelled`, `EvolvingRevivesFainted`.
  - Not modelled: in Red/Blue a level-up can trigger a stone evolution by mistake, because the evolution check reads the
    last wild species as the stone's item id. Yellow fixes it.
- **Max Ether and Max Elixir ignore PP Ups when checking for "nothing to restore"**: `.fullyRestorePP` compares the
  PP byte without masking the PP Up bits (pokered `engine/items/item_effects.asm`), so on a full-PP move that has had
  PP Ups the item is used up and takes the turn. Not modelled: the game has no PP Up yet, so `PpRestoreItemEffect`
  refuses a full move. Model it with PP Up.

#### Experience
- **Trainer XP floors the half separately:** x = ⌊base × L / 7⌋, then a trainer battle adds ⌊x/2⌋ (pokered
  `engine/battle/experience.asm:57-88`, `BoostExp :328-340`). Base 64, L5: 45 wild, 67 trainer (not ⌊1.5 × 320 / 7⌋
  = 68). Seam: `IBattleRules.Experience`, evaluated by `ExperienceFormula`. The roguelite XP multiplier
  (`RunRules`) is applied on top of this as a separate system (`GENERATION_SEAMS.md` → XP on faint).
- **Gen 1 splits the yields, not the award:** `DivideExpDataByNumMonsGainingExp` (`:294-326`, called at `:5`)
  divides the base-exp yield and the five base stats by the live participant count before × L / 7, each floored
  on its own, so the remainder is lost. Wild L10 Pidgey (55), two participants: 38 XP and Stat Exp 20/22/20/17/28
  each; trainer-owned, 38 + 19 = 57.
- **A revived participant earns its share again:** a faint clears the member's `wPartyGainExpFlags` bit (pokered
  `engine/battle/core.asm:1003-1008`), and a Revive in battle sets it back if the member fought the current foe
  (`wPartyFoughtCurrentEnemyFlags`, `engine/items/item_effects.asm:931-950`). Ours keeps every participant and counts
  the living ones when the foe faints (`Battle.LiveParticipants`), with the same result.
- **The total stops at level 100:** after adding the award, Gen 1 caps the stored total at the growth curve's level 100
  value (pokered `engine/battle/experience.asm`, `CalcExperience` at `MAX_LEVEL`), then prints the full award. Ours does
  the same in `Creature.AddExperience`. Gen 2 caps it too.

#### Gaining several levels at once
- **One jump, one message, one box, the final level's moves only:** the creature is set straight to the level its XP
  reaches (pokered `engine/battle/experience.asm:158-171`), "grew to level N!" and the box show once (`:242-257`), and
  `LearnMoveFromLevelUp` matches only that level (`engine/pokemon/evos_moves.asm:341-349`), so a move of a skipped level
  is missed. Gen 2 offers every crossed level's moves (pokecrystal `engine/battle/core.asm:7326-7335`) and prints a
  message per level for the creature on the field, one for a benched one, with one box (`:7287-7314`, `:7516-7545`).
  Seam: `IBattleRules.SkippedLevelsTeachMoves`. Our XP multiplier and bench bonus (`RunRules`) make such jumps more
  common at low levels than the plain Gen 1 award does, so a run offers every crossed level's moves
  (`RunRules.SkippedLevelsTeachMoves`).
- **A move both forms list at the level reached is offered twice:** the old form offers it at the level-up, then the
  evolution calls `LearnMoveFromLevelUp` again for the new form at the same level (pokered
  `engine/pokemon/evos_moves.asm:212`). A run deliberately asks once, after a single level too (same `RunRules` switch).

#### Level-up box
- **Four rows, totals only:** the box lists ATTACK, DEFENSE, SPEED, SPECIAL with the new totals and waits for a button
  (pokered `engine/pokemon/status_screen.asm:250-287`, `engine/battle/experience.asm:248-251`). HP is not in it. Gen 2
  lists five: ATTACK, DEFENSE, SPCL.ATK, SPCL.DEF, SPEED (pokecrystal `mon_stats.asm:116-122`). Ours shows the Gen 1 rows
  from the client's `levelUpRows`; the gain beside each total is a deliberate addition, not Gen 1 behaviour.
- **One box at a time:** pokered shows a box per creature and waits for a button after each, then removes it before that
  creature learns a move (`experience.asm:242-256`). Ours shows every creature's stats together and keeps them up behind
  the "forget a move?" prompt, a deliberate difference.

#### Naming screen
- A player name holds 7 letters and a nickname 10 (pokered `PLAYER_NAME_LENGTH` 8, `NAME_LENGTH` 11, each with the
  terminator). The screen has an upper and a lower case alphabet (`data/text/alphabets.asm`).
- Not modelled: the character set. Gen 1 offers letters, space and a few symbols, no digits; we take any character.
- Not modelled: the player's preset names (NEW NAME, RED, ASH, JACK in Red). Gen 1 refuses a blank typed name; ours is RED.

#### No Systems (not yet introduced)
- No held items
- No abilities
- No natures
- No breeding or eggs
- No gender
- No shinies
- No weather conditions
- No day/night cycle
- No Double Battles

---

## Generation II — Gold / Silver / Crystal (1999)

**New Pokémon:** 100 (152–251) | **New Types:** Steel, Dark | **New Moves:** 86

### Battle System Changes

#### Stat Overhaul
- **Special stat split** into Special Attack and Special Defense — now 6 stats
- DVs remain 0–15 but are now per-stat (Attack/Defense/Speed/Sp. Def each 0–15; HP derived; Sp. Atk tied to Special DV)
- Shinies in Gen 2 are determined by specific DV combinations (Attack DV = 2/3/6/7/10/11/14/15 + others); approx. 1/8192 chance

#### Type Chart Fixes
- Ghost → Psychic corrected to **2×** (fixing the Gen 1 bug)
- Poison → Bug: 2× → **1×** (the interaction is removed)
- Bug → Poison: 2× → **½×**
- Ice → Fire: 1× → **½×**
- Steel and Dark types added with full interaction tables

#### Move and Mechanic Fixes
- **Hyper Beam**: now requires recharge even after KOing a target
- **Binding moves** (Wrap, etc.): target can now **choose and use moves** while trapped (no longer fully immobilised); still cannot switch out.
  The binder is free too: the victim loses 1/16 of its max HP between turns instead of a repeated hit, none behind its
  Substitute (pokecrystal `engine/battle/core.asm:1209-1270`). Seam: `BindingLocksUser`; the residual is built with Gen 2
- **Rage locks no one in**: any other move, an item or a switch ends it as it is chosen (pokecrystal
  `engine/battle/core.asm:581-605`, `:658-664`, `:680-698`). Seam: `RageLock`
- **Bide's release misses a type-immune target and runs the hit test** (pokecrystal `data/moves/effects.asm:795-809`,
  `engine/battle/effect_commands.asm:1473-1490`). Seam: `BideReleaseChecks`
- **Solar Beam skips its charge in sun** (pokecrystal `engine/battle/effect_commands.asm:6535-6541`). Seam:
  `SkipsChargeTurn`; the weather joins it with Gen 2
- **Poison outside battle**: now stops at 1 HP instead of causing faints
- **Sleep**: Pokémon can now act on the turn it wakes up: after "woke up!" `CheckTurn` runs `CantMove` and goes on
  (pokecrystal `engine/battle/effect_commands.asm:164-175`). `CantMove` also ends Rollout, Bide, a rampage, a charge
  and Fly or Dig (`:333-355`). Seam: `WakingCostsTheTurn` false
- **1/256 miss bug**: fixed
- **Jump Kick / Hi Jump Kick no longer crash on a 0× target**, only on a miss (pokecrystal
  `engine/battle/effect_commands.asm:2225-2227`)
- **Static-damage moves respect type immunity**: `StaticDamage` → `resettypematchup`, "If there is immunity in play,
  the move automatically misses" (pokecrystal `engine/battle/effect_commands.asm:1473`). Super Fang and Psywave share
  the script (`data/moves/effects.asm:1237-1252`), and Counter makes the same check
  (`engine/battle/move_effects/counter.asm:15-18`). Seam: `DamagingMoveChecksTypeImmunity`
- **A resisted hit deals at least 1**: the type step raises a 0 to 1 unless the target is immune (pokecrystal
  `engine/battle/effect_commands.asm:1350-1373`), where Gen 1 misses. Seam: `TypedDamage`
- **Both sides' multi-hit moves print "Hit N times!"** (`data/text/battle.asm:763-773`). Seam: `MultiHitLineFor`
- **Thunder Wave rolls accuracy before its Ground check**, so a miss on a Ground-type shows "missed" (pokecrystal
  `DoParalyze`, `data/moves/effects.asm:1050`); damage of 1 or less still draws no roll
  (`effect_commands.asm:1496-1508`)
- **Multi-hit strikes roll their own crit and damage** (pokecrystal `data/moves/effects.asm` `MultiHit`); roll order
  is per move script — most hits still roll crit and damage before `checkhit` (`NormalHit`), `MultiHit` checks first
- Focus Energy crit bug: fixed
- **A confusion self-hit checks the user's own Reflect**, not the foe's, and still rolls no variance (pokecrystal
  `engine/battle/effect_commands.asm:602-611`, `:2864-2898`). Stages and Burn still apply: `CalcPlayerStats` bakes
  them into `wBattleMonAttack`/`wBattleMonDefense` (`:4778-4797`). Bug: the self-hit is boosted by a type-boosting
  held item and halves Defense when the user selected Self-Destruct or Explosion (`:2902`); not seamed until a Gen 2
  sprint
- **Reflect and Light Screen last 5 turns and belong to the side**: the count is set when the move lands, survives a
  switch, and runs down at the end of each turn with "Your/Enemy #MON's LIGHT SCREEN fell!" or "…REFLECT faded!",
  but not on a turn that ends in a faint (pokecrystal `engine/battle/effect_commands.asm:6147-6180`,
  `engine/battle/core.asm:250-283`, `:1620-1683`,
  `data/text/battle.asm:121-130`). Mist and Focus Energy still last until the user leaves. Seam: `GuardDuration`
- **Substitute fails at exactly its cost**, and **a hit that empties the decoy breaks it** (pokecrystal
  `engine/battle/move_effects/substitute.asm:33-36`, `engine/battle/effect_commands.asm:3514-3517`). Seam:
  `SubstituteFailsAtExactCost`, `DecoySurvivesAtZero`
- **Disable and Mimic key on the target's last-used move.** Disable fails on none, Struggle or a slot at 0 PP; Mimic
  fails on none, Struggle or a move the user knows, writes into its own Mimic slot and gives the copy 5 PP (pokecrystal
  `engine/battle/move_effects/disable.asm:19-44`, `mimic.asm:15-41`). Disable lasts 2–8 turns (`disable.asm:45-50`).
  Seams: `DisableTarget`, `MimicPickFor`, `MimicFailsOnKnownMove`, `MimicWritesInto`, `MimicCopyPp`
- **Conversion takes a type of the user's own moves** that it doesn't already have, and prints "<USER> transformed into
  the <TYPE>-type!" (pokecrystal `engine/battle/move_effects/conversion.asm`, `data/text/battle.asm:853-857`). Seams:
  `ConversionSource`, `ConversionLine`
- **Transform fails on a transformed target, lifts the user's Disable, and gives Sketch 1 PP** (pokecrystal
  `engine/battle/move_effects/transform.asm:3-6`, `:27`, `:88-97`). Seams: `TransformFailsOnTransformedTarget`,
  `TransformClearsUsersDisable`, `TransformedMovePp`
- **A two-turn move is recorded on its charge turn**, not its release (pokecrystal
  `engine/battle/effect_commands.asm:5530-5537`, `engine/battle/used_move_text.asm:29-38`). Seam: `TwoTurnMoveRecordedOn`.
  Not modelled: Gen 2 keeps two last-move records (`LAST_MOVE` for Mirror Move, `LAST_COUNTER_MOVE` for Counter,
  Disable and Mimic), written together and parted only by clears, and Mimic and Transform clear the user's own
  (`ClearLastMove`, `effect_commands.asm:6118-6130`); ours has one record, kept for a Gen 2 sprint
- A repeat Dire Hit, Guard Spec or X Accuracy is **refused** ("won't have any effect") and kept; an X-item at +6 is
  still used up (pokecrystal `engine/items/item_effects.asm:2089-2129`)
- **Struggle is typeless**: `BattleCommand_Stab` returns for it (`effect_commands.asm:1214-1219`), so it takes no STAB
  and no matchup and hits a Ghost-type. Seam: `StruggleTyping`.
- **Splash prints "But nothing happened."** (`data/text/battle.asm:884-887`), where Gen 1 prints "No effect!". Seam:
  `SplashLine`.
- **Rest prints "<USER> went to sleep!"** when it cures nothing, and "fell asleep and became healthy!" otherwise
  (`effect_commands.asm:6033-6100`, `data/text/battle.asm:567-576`); Gen 1's first line is "started sleeping!". Seam:
  `RestLine`.

#### New Battle Systems
- **Held Items** in battle (Leftovers, berries, type-boosters, etc.)
- **Weather moves**: Rain Dance, Sunny Day, Sandstorm introduced; last 5 turns each
  - Sunny Day: boosts Fire moves ×1.5, weakens Water ×0.5
  - Rain Dance: boosts Water ×1.5, weakens Fire ×0.5
  - Sandstorm: end-of-turn damage to non-Rock/Ground/Steel
  - Steel types immune to Sandstorm chip damage

### New Game Systems
- **Gender** — Pokémon now have male/female (or genderless); affects some evolutions and breeding
- **Breeding** — Day Care; two compatible Pokémon of opposite gender produce an Egg
- **Shinies** — rare alternate-coloration Pokémon (~1/8192 base rate)
- **Friendship / Happiness** — unlocks evolutions (Espeon, Umbreon, Togetic, etc.)
- **Day/Night cycle** — real-time clock; affects encounters, evolution, and events
- **Pokérus** — rare buff that doubles EV gain; spreads to party Pokémon
- **Berries** — first appearance as static overworld items (not the Gen 3 growing system)
- **New evolution methods**: happiness-based, time-of-day-based, held-item-trading

---

## Generation III — Ruby / Sapphire / Emerald (2002)

**New Pokémon:** 135 (252–386) | **New Weather:** Hail

### Battle System Overhaul

#### Abilities (New System)
- Every Pokémon now has an **Ability** — a passive trait affecting battle (and sometimes overworld)
- Most species have two ability options (randomly assigned on encounter)
- Examples: Intimidate (lowers foe's Attack on entry), Static (30% paralysis on contact), Levitate (immune to Ground), Wonder Guard (only super-effective moves land)
- Completely new strategic layer; persists to all future generations

#### Natures (New System)
- 25 natures; each modifies one stat by +10% and another by −10%
- 5 neutral natures (no effect)
- Visible on Pokémon summary screen; permanent once set at capture/birth

#### EV / IV System Overhaul
- **IVs** expanded to **0–31** (from 0–15 DVs)
- **EVs** completely reworked: each defeated Pokémon yields 1–3 EVs in specific stats; 252 cap per stat; 510 total cap; every 4 EVs = 1 stat point at level 100
- Gender no longer derived from Attack IV — females can now have max Attack IVs

#### Double Battles (New Format)
- First appearance in the main series
- Both trainers send out 2 Pokémon simultaneously
- Moves can target specific slots or spread to both targets

#### Weather: Hail Added
- **Hail**: end-of-turn Ice-chip damage to all non-Ice-types (introduced for the first time)
- Weather from ability is now **permanent** until overwritten (Drizzle, Drought, Sand Stream, Snow Warning)
- Weather moves from Gen 2 (Rain Dance, Sunny Day, Sandstorm) still last 5 turns; ability-induced weather lasts indefinitely

#### Contests (New Non-Battle System)
- Pokémon have 5 contest stats: Cool, Beauty, Cute, Smart, Tough
- Raised by feeding Pokéblocks (made from berries)
- Contests have Appeal and Jam rounds judged on contest stats and move selection

### Removed / Changed
- **No day/night in Ruby/Sapphire** (time-based mechanics absent; restored in Emerald partially)
- **Save incompatibility**: Gen 3 is completely incompatible with Gen 1–2 (new data format)
- Physical/Special split still **type-based** (not per-move yet)
- **Accuracy is rolled first** (pokeemerald `data/battle_scripts_1.s` `BattleScript_EffectHit`)
- Jump Kick / Hi Jump Kick do not crash on a 0× target (pokeemerald `data/battle_scripts_1.s:859`)
- The damage roll is **always drawn**, even at 1 damage (`ApplyRandomDmgMultiplier`,
  `src/battle_script_commands.c:1639-1641`)
- A status move's type immunity is checked before accuracy again (`BattleScript_EffectParalyze`,
  `data/battle_scripts_1.s:1007`: `typecalc` before `accuracycheck`)
- Dream Eater checks sleep before everything and fails via `BattleScript_DreamEaterNoEffect`
  (`data/battle_scripts_1.s:425`); the failure message is not modelled
- **X Accuracy** becomes a +1 accuracy stage (pokeemerald `ItemUseInBattle_StatIncrease`); Gen 1–2 skipped the accuracy check instead
- An X-item at +6 is **refused** and kept (pokeemerald `src/pokemon.c:4761`, `:4854-4860`)
- Dire Hit narrates its effect in one line, "used <ITEM> to get pumped!" (pokeemerald `src/battle_message.c:253`);
  Gen 1–2 print only "used <ITEM>!"

---

## Generation IV — Diamond / Pearl / Platinum (2006)

**New Pokémon:** 107 (387–493) | **New Entry Hazard:** Stealth Rock

### Physical/Special Split Per Move (Major Overhaul)

Before Gen 4, whether a move was Physical or Special depended on its type. Gen 4 gave **every move its own category**:

| Category | Description |
|:---------|:------------|
| **Physical** | Uses Attack vs Defense |
| **Special** | Uses Sp. Atk vs Sp. Def |
| **Status** | No direct damage |

- Fire Punch → Physical; Flamethrower → Special (both Fire, now separated)
- New moves added to give types both options (Zen Headbutt, Psycho Cut for Physical Psychic; Focus Blast for Special Fighting)
- Previously lopsided types (Ice, Electric, Grass) gained a full toolkit overnight
- Widely considered the most impactful single mechanical change in the series

### Other Battle Changes
- **Turn structure fix**: when a Pokémon faints mid-turn, the trainer is now prompted to send in a replacement **after the turn ends**, not immediately — prevents sending in a Pokémon to absorb a second attack on the same turn
- **Stealth Rock**: first entry hazard; deals Rock-type damage on switch-in proportional to Rock weakness
- **Power Items**: new held items that add +4 EVs to a specific stat per KO (speed up EV training)
- **New held items**: Choice Scarf (1.5× Speed, locked to one move), Choice Specs (1.5× Sp. Atk), Life Orb (1.3× damage, 10% recoil)

### New Game Systems
- **Global Trade Station (GTS)**: first online trading via Wi-Fi
- **Underground**: 2-player cooperative digging minigame for spheres and fossils
- **Super Contests**: enhanced contest format
- **Pokétch**: wrist device with utility apps
- **Amity Square**: walk with select Pokémon
- **Pal Park**: import Pokémon from Gen 3
- **Day/Night cycle fully restored** with proper time events

---

## Generation V — Black / White (2010)

**New Pokémon:** 156 (494–649) | **Platform:** Nintendo DS

### Battle System Changes

#### New Battle Formats
- **Triple Battles**: both sides send 3 Pokémon in a row; positional mechanics apply
  - Moves can only target adjacent positions; leftmost can't hit rightmost directly
  - Wide-range moves hit all adjacent Pokémon on both sides
- **Rotation Battles**: both sides send 3 Pokémon arranged in a ring
  - Only the front Pokémon attacks; trainer can rotate for free each turn
  - Strategy involves predicting opponent rotations

#### Hidden Abilities (New System)
- Every species gets a third ability option: the **Hidden Ability** (also called Dream World ability)
- Not normally obtainable through wild encounters; originally through the online Dream World service
- Opens entirely new ability-based strategies per species (e.g., Drizzle on Politoed, Drought on Ninetales — later restricted competitively)

#### Quality-of-Life Improvements
- **TMs now have infinite uses** (previously single-use in all prior generations)
- Poison damage **outside battle removed** — no more overworld HP drain
- EXP displayed per Pokémon after battle, even for switchers
- Battle animations: cleaner, faster

#### Seasons System
- 4 seasons cycle **monthly** in real time: Spring → Summer → Autumn → Winter
- Each season changes encounter rates, overworld appearance, and some area accessibility
- Exclusive to Gen 5 — never repeated

### Removed / Changed
- **Triple/Rotation Battles** introduced here but removed in Gen 7 Sun/Moon (partially restored in some titles)
- **Game Corner removed** (regulatory changes in Europe; never brought back)
- **Pokémon no longer follow the player** (was a feature in HG/SS; gone until later games)
- Permanent weather abilities (Drizzle, Drought, etc.) still grant indefinite weather — competitive scene bans them; formally changed in Gen 6

---

## Generation VI — X / Y (2013)

**New Pokémon:** 72 (650–721) | **New Type:** Fairy | **Platform:** Nintendo 3DS (first 3D main series)

### Battle System Changes

#### Fairy Type Added
- 18th and (as of Gen 9) final type
- **Immune** to Dragon
- **Resists** Fighting, Bug, Dark
- **Weak to** Steel, Poison
- **Super effective** against Dragon, Dark, Fighting
- Designed primarily to counter Dragon (which had very few weaknesses since Gen 1)

#### Steel Type Nerfed
- Loses resistances to **Ghost** and **Dark** (both now deal 1× to Steel)
- Steel goes from ~11 resistances/immunities to ~9

#### Mega Evolution (New Battle Gimmick)
- Once per battle, a Pokémon holding its species-specific **Mega Stone** can Mega Evolve when the trainer uses the **Key Stone**
- Increases base stats (total stat increase varies)
- Often changes **Ability** and sometimes changes **typing**
- Only one Mega Evolution per trainer per battle
- Available in X/Y, ORAS, and as a feature in Gen 7 (USUM)

#### EXP Share Reworked
- Changed from a held item (single Pokémon gets bonus EXP) to a **Key Item** toggled on/off
- When on: non-participants receive 50% of full EXP; participant still gets 100%
- Effectively doubles party EXP gain; controversial for making the game very easy

#### Pokémon-Amie (New System)
- Touch-screen minigame for petting, feeding, and playing with Pokémon
- Raises **Affection** stat (separate from Friendship)
- High affection grants in-battle bonuses: survive a KO hit at 1 HP (rare), avoid status, crit more, shake off paralysis early, etc.

#### Super Training (EV Training)
- Touch-screen minigame for directly raising EVs via stat bag items and bag training
- First time EVs are explicitly visible and directly manipulable by the player

#### Weather Abilities Nerfed
- **Drizzle, Drought, Sand Stream, Snow Warning**: in Gen 3–5 these caused permanent weather; in Gen 6 they now trigger **5-turn weather** (same duration as Rain Dance/Sunny Day)

#### Other Battle Changes
- **Sky Battles**: only Flying-type or Levitate Pokémon can participate; terrain-exclusive encounters
- **Inverse Battles**: type effectiveness completely inverted (super effective ↔ not very effective; immunities become super effective)
- **Horde Encounters**: 5 wild Pokémon simultaneously; useful for EV training

### Removed / Changed
- Double Battles, Triple Battles still available; Triple Battles de-emphasised

---

## Generation VII — Sun / Moon (2016)

**New Pokémon:** 88 (722–809) | **Platform:** Nintendo 3DS

### Battle System Changes

#### Z-Moves (New Battle Gimmick)
- Once per battle, a Pokémon holding a **Z-Crystal** (type-specific or species-specific) can convert a compatible move into a **Z-Move**
- **Offensive Z-Moves**: base power of 100–200+; bypass some immunities
- **Status Z-Moves**: unique secondary effects (heal HP, boost stats sharply, etc.)
- Species-specific Z-Moves exist for select Pokémon (Pikachu, Snorlax, etc.)
- Can be used alongside Mega Evolution in the same battle (one each)

#### Alolan Forms (New System)
- Existing Kanto Pokémon get **regional variant forms** with different types, stats, abilities, and appearances
- Examples: Alolan Ninetales (Ice/Fairy), Alolan Marowak (Fire/Ghost), Alolan Raichu (Electric/Psychic)
- Establish the template for all future regional forms

#### SOS Battles (New Wild Battle Type)
- Wild Pokémon can **call for help** mid-battle, adding an ally to the fight
- Allies can be species not normally encountered in the area
- Allies sometimes carry their **Hidden Ability**
- Chaining SOS calls was the primary method for finding rare Pokémon and IVs

#### Hyper Training (New System)
- Use **Bottle Caps** at a specific NPC to max out a Pokémon's **Battle Stats** at level 100
- Does not change underlying IV values — affects calculations only; Pokémon-HOME and breeding still see original IVs
- Allows non-perfect-IV Pokémon to reach competitive viability without breeding

#### Totem Pokémon (Boss Encounters)
- End-of-trial encounters with **buffed wild Pokémon** carrying a stat-boosting aura
- Can call in specific ally Pokémon each turn
- Replaces Gym Leader battles as the Island Trial format

#### Battle Royal (New Format)
- 4-player free-for-all; each trainer uses 1 Pokémon
- Game ends when any trainer's party is fully KO'd; winner is determined by points (KOs)

### Removed / Changed
- **HMs completely removed** — replaced by **Poké Ride** (call rideable Pokémon for field traversal: Tauros, Mudsdale, Lapras, Charizard, etc.)
- **Triple Battles and Rotation Battles removed** in Sun/Moon (were in Gen 5)
- **No traditional Gym Badges** — replaced by Island Trials and Grand Trial Kahuna battles
- **Festival Plaza** replaces PSS (Player Search System) for online features
- **Pokémon Refresh** replaces Pokémon-Amie (same Affection mechanics, new interface)

---

## Generation VIII — Sword / Shield (2019)

**New Pokémon:** 96 (810–905 base) | **Platform:** Nintendo Switch

### Battle System Changes

#### Dynamax / Gigantamax (New Battle Gimmick)
- Once per battle, a Pokémon in a **Power Spot** (any stadium or Wild Area raid den) can **Dynamax** for 3 turns
- Dynamaxed Pokémon grow to massive size; all moves convert to **Max Moves**
- **Max Moves** deal boosted damage and have secondary effects (Max Flare → sets Harsh Sunlight, Max Lightning → sets Electric Terrain, etc.)
- **Gigantamax**: special Dynamax for specific species/forms; changes appearance and grants a species-unique **G-Max Move** with a special effect
- Replaces Mega Evolution and Z-Moves entirely in the base SwSh games

#### Max Raid Battles (New Co-op Format)
- Up to 4 players cooperate to battle a single **Dynamax wild Pokémon**
- Wild Pokémon can act multiple times per round at higher difficulty tiers
- Only one player can Dynamax; wild Pokémon remains Dynamaxed the entire battle
- First console-era co-op battle format; precursor to Gen 9's Tera Raids

#### Galarian Forms
- Regional variants following Alolan Forms template (new types, stats, abilities)
- Examples: Galarian Ponyta (Psychic), Galarian Darumaka (Ice), Galarian Zigzagoon (Dark/Normal)

### New Game Systems
- **Wild Area**: large open-zone area with visible overworld Pokémon spawns influenced by weather
- **Camping**: set up camp; cook curry; raises friendship
- **Curry Cooking**: 150+ curry recipes; affect friendship and in-battle bonuses during camp
- **EXP Candy**: direct EXP items dropped from Max Raids; replaces grinding
- **Ranked Battles**: official online competitive ladder with seasonal rankings
- **Pokémon HOME**: cross-generation cloud storage (replaces Bank); routes Pokémon between games
- **Surprise Trade**: mass Wonder Trade equivalent

### Removed / Changed
- **Mega Evolution**: not available in SwSh or BDSP (available in Legends: Arceus via Mega Bracelet, sort of, and brought back in Gen 9 DLC)
- **Z-Moves**: not available in SwSh
- **Random grass encounters**: mostly replaced by visible overworld Pokémon (Wild Area) or ambush encounters
- **National Dex controversy**: SwSh do not include all 890 Pokémon; only those in the Galar Dex are available

---

## Legends: Arceus (2022) — Spin-off / Gen 8 era

**New Pokémon:** 17 new + many Hisuian forms | **Setting:** Ancient Hisui (historical Sinnoh)

This title departs from the traditional structure significantly enough to warrant its own section.

### Action-RPG Catching
- Throw Poké Balls **directly at wild Pokémon** in the overworld — no mandatory battle required
- Pokémon can be caught by sneaking up on them; battle is optional for tougher Pokémon
- Pokémon can attack the player character in the overworld

### Battle System Overhaul: Agile and Strong Styles

Every mastered move can be used in one of two styles:

| Style | Power | Speed (next action) |
|:------|:-----:|:-------------------:|
| **Agile Style** | Lower | Acts sooner |
| **Strong Style** | Higher | Acts later |

- Turn order is determined by an **Action Point system** — multiple actions can happen before one side acts
- Strategic depth: using Agile Style might let your Pokémon act twice before the opponent
- Moves must be used repeatedly to **master** them; mastered moves unlock both styles

### Hisuian Forms
- New regional variants unique to the ancient Hisui region
- Examples: Hisuian Zorua/Zoroark (Normal/Ghost), Hisuian Decidueye (Grass/Fighting), Hisuian Typhlosion (Fire/Ghost)

### New Evolution Methods
- Task-based evolutions tied to in-game challenges
  - Use a specific move in Strong Style a set number of times
  - Accumulate a certain amount of recoil damage
  - Level up during a full moon
  - Use new items (Black Augurite, Peat Block)

### Removed / Changed (relative to main series)
- No traditional trainer-vs-trainer battle format for most of the game
- No held items equipped during battle (Poké Balls used from bag)
- No Dynamax, Z-Moves, or Mega Evolution

---

## Generation IX — Scarlet / Violet (2022)

**New Pokémon:** 120 (906–1025) | **Platform:** Nintendo Switch | **First true open world**

### Battle System Changes

#### Terastallization (New Battle Gimmick)
- Once per battle (recharged at any Pokémon Center or Tera Orb spot), a Pokémon can **Terastallize**
- Pokémon takes on a crystalline appearance and its **type changes to its Tera Type**
- STAB rules:
  - If Tera Type matches one of the Pokémon's base types → STAB still applies to both; Tera Type gets 2× instead of 1.5×
  - If Tera Type is different from base types → only Tera Type attacks get STAB; base-type moves lose STAB
- Every Pokémon has a fixed Tera Type (often matches a base type); can be changed by clearing Tera Raids

#### Hail → Snow (Weather Change)
- **Hail** is replaced by **Snow** (same visual but different mechanics)
  - Hail: dealt 1/16 chip damage to non-Ice-types per turn
  - Snow: **no chip damage**; instead raises **Ice-type Defense by 50%** (and Sp. Def via Aurora Veil compatibility)

#### Tera Raid Battles
- 4-player co-op vs. a Terastallized wild Pokémon with a **countdown timer**
- At 6-star difficulty, the wild Pokémon can act **multiple times per player turn**
- Evolutionary chain of Max Raids (Gen 8) — mechanically similar but with Terastallization

#### Auto Battle (Let's Go! Mode)
- Send your lead Pokémon out to **automatically fight weak wild Pokémon** while walking
- Gains EXP and items; skips battle UI entirely for grinding
- Inspired by Let's Go Pikachu/Eevee (2018 spin-off)

### New Game Systems
- **Fully open world**: no routes, no loading zones between areas; three independent story paths
- **Picnics**: replace Camping; sandwich-making grants temporary buffs (encounter rate boosts, egg probability, etc.)
- **Paldean Forms**: regional variants for Paldea
- **Paradox Pokémon**: ancient (Scarlet) or futuristic (Violet) counterparts to existing species; no evolutions, just alternate forms tied to the lore
- **Union Circle**: 4-player co-op open-world exploration in the same game session

### Removed / Changed
- **Random encounters completely removed** — all wild Pokémon visible in the overworld
- **Mega Evolution**: not in base game (available in Indigo Disk DLC via exception cases)
- **Z-Moves**: not available
- **Dynamax / Gigantamax**: not available

---

## Cross-Generation System Timelines

### Weather Conditions

| Condition | Introduced | Notes |
|:----------|:----------:|:------|
| Rain | Gen 2 | Boosts Water ×1.5; weakens Fire ×0.5 |
| Sun | Gen 2 | Boosts Fire ×1.5; weakens Water ×0.5; enables Solar Beam 1-turn |
| Sandstorm | Gen 2 | End-of-turn damage to non-Rock/Ground/Steel; boosts Rock Sp. Def ×1.5 (Gen 4+) |
| Hail | Gen 3 | End-of-turn damage to non-Ice-types |
| Snow | Gen 9 | **Replaces Hail**; no chip damage; boosts Ice Defense ×1.5 |
| Permanent weather | Gen 3 | Via ability (Drizzle/Drought/Sand Stream/Snow Warning); made 5-turn in Gen 6 |
| Primordial weather | Gen 6 (ORAS) | Kyogre/Groudon abilities override all weather; cannot be overridden |

### HMs and Field Moves

| Generation | System |
|:-----------|:-------|
| I–IV | HMs (Surf, Fly, Cut, etc.): permanent moves, cannot be deleted without HM Deleter NPC |
| V–VI | HMs still exist; some flexibility; fewer mandatory HMs |
| VII | **HMs removed**; replaced by Poké Ride (call wild Pokémon for field traversal) |
| VIII (SwSh) | No HMs; Rotom Bike, map-based fast travel |
| VIII (LA) | No HMs; rideable alpha Pokémon in Hisui |
| IX | No HMs; Koraidon/Miraidon (Legendary mount) handles all traversal |

### Breeding

| Generation | System |
|:-----------|:-------|
| I | No breeding |
| II+ | Day Care + compatible Pokémon produce Eggs |
| III | EV/IV system makes breeding competitively critical |
| VI | Destiny Knot: passes 5 of 6 IVs from parents; Everstone: 100% nature pass |
| VIII+ | Ability Patch introduced (can change Hidden Ability); no new breeding mechanics |

### Shinies

| Generation | Rate | Notes |
|:-----------|:----:|:------|
| I | None | No shiny Pokémon |
| II | 1/8192 | Determined by specific DV combination |
| III+ | 1/8192 | Fully random; decoupled from IVs |
| VI+ | 1/4096 | Halved base rate; Shiny Charm item for further reduction; Masuda Method (1/683 approx with Charm) |

### Battle Formats

| Format | Introduced | Status |
|:-------|:----------:|:------:|
| Single | Gen I | All generations |
| Double | Gen III | All generations |
| Multi | Gen III | Sporadic |
| Triple | Gen V | Removed in Gen VII |
| Rotation | Gen V | Removed in Gen VII |
| Battle Royal | Gen VII | Gen VII only (main series) |
| Max Raid | Gen VIII | Gen VIII (SwSh) |
| Tera Raid | Gen IX | Gen IX |

### Random Encounters

| Generation | Method |
|:-----------|:-------|
| I–VII | Random encounters in tall grass, caves, and water |
| VIII (SwSh) | Mostly overworld encounters in Wild Area; some random in routes |
| VIII (BDSP) | Both random (grass) and overworld |
| IX | **Random encounters fully removed**; all wild Pokémon visible in overworld |

### Regional Forms

| Name | Generation | Source Region | Note |
|:-----|:----------:|:-------------:|:-----|
| Alolan Forms | Gen VII | Alola | Kanto Pokémon only |
| Galarian Forms | Gen VIII | Galar | Mix of older Pokémon |
| Hisuian Forms | Gen VIII (LA) | Ancient Hisui | Some new evolutions exclusive to LA |
| Paldean Forms | Gen IX | Paldea | Limited set |
