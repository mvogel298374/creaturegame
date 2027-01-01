# PRODUCT_SPEC.md — what the game does today

> **Status: skeleton, growing incrementally from 2026-09-13.** This doc does not yet cover the whole feature
> set — it grows one entry per finished feature from here forward (see **How this doc grows**, below), not
> from a one-time backfill. Until a domain below has its own entries, treat `TODO_ARCHIVE.md` + the code as
> the record for it, same as before this doc existed.

## What this is, and what it isn't

This is the **current-state spec** — a requirement list of what the game does *right now*, as of the latest
commit. Not a changelog, not a design rationale doc. Three docs answer three different questions; keep them
that way:

| Question | Doc |
|:--|:--|
| **What does the game do today?** | **This file.** Present tense. No history, no "why," no "used to be." |
| **Why is it built this way?** | `ARCHITECTURE.md` (system-wide decisions) + the per-domain design docs (`ENCOUNTER_DESIGN.md`, `GAME_LOOP.md`, `GENERATION_SEAMS.md`, `GENERATION_PROFILE.md`, `STATE_MODEL.md`, `DESIGN_GUIDES.md`). Rationale, trade-offs, traps, the seam a mechanic lives behind. |
| **How did we get here?** | `TODO_ARCHIVE.md`. Chronological. Phases, stages, dates, what a feature looked like before it shipped, dead ends. |

A reader who wants to know *"can the player currently do X"* should never have to read a code comment or
reconstruct it from `TODO_ARCHIVE.md`'s history to find out — that's this file's whole job. A reader who then
wants to know *why* follows this file's pointer into the design doc that owns it.

**Audience:** a fresh Claude session scoping a task, the user reviewing current scope at a glance, and
(eventually, once it's complete enough) the seed for real player-facing documentation. Written so any of those
three readers can trust it without cross-checking the code.

## How this doc grows

This is **not** a manual chore layered on top of `docs/TODO.md`'s discipline — it rides the same rail. The
`docs-cleanup` gate (the mandatory, always-last step of the pre-finish sequence, `.claude/agents/docs-cleanup.md`) adds or
updates this file's entry for the finished feature in the **same pass** it archives the `TODO.md` write-up, and
that edit is staged into the same finishing commit. Nobody schedules a separate "update PRODUCT_SPEC.md" task.

**Entry format** — keep every entry to this shape, no more (§1's first entry, below, is a worked example):
```
### <Feature name>
- <One-line current behavior, as a checkable fact.>
- <Another, if the feature has more than one player-visible rule.>
- Design detail / rationale → `SOME_DOC.md` §n.  History → `TODO_ARCHIVE.md` → *Feature name*.
```
No prose paragraphs, no "we decided," no dates unless the fact itself is dated (e.g. a numeric balance value
that's explicitly provisional). If you find yourself explaining *why* a rule exists, that sentence belongs in
the linked design doc instead — pull it there and leave only the pointer here.

---

## 1. Run structure & game loop

### Game modes
- NEW GAME offers STORY first, then SANDBOX. BACK on either mode's page returns to this choice.
- **Story:** Prof. Oak gives his Gen 1 welcome, asks the player's name, then offers three Poké Balls holding Charmander,
  Squirtle and Bulbasaur. A click, Enter, Space or Escape moves his text on. SKIP goes to the balls, stopping at the name
  question if it hasn't been answered.
- **Picking a ball:** three red Poké Balls stand on a table. No ball is preselected; hover, Tab or the left and right arrows mark
  one with ▼. A picked ball opens in place with a sound: its Pokémon rises out and cries, with its number, name and type on a
  small card, and Oak asks YES or NO. All three balls stay, and picking another switches the choice. NO or Escape closes the
  ball. After YES and two more lines comes the nickname step, and the run starts with that Pokémon at level 5 on Normal.
- Oak's talk has pictures on a stage above the text: Oak fades in, a Nidorino slides in and cries, the player's character slides in for the
  name question, and Oak returns behind the table for the lab lines. With reduced motion they, and the Pokémon from the ball, simply appear. A missing picture holds nothing up.
- **Story's road** has two legs, each a stretch of land with its own map, 2 to 4 named places and a gym. The player picks among 2 or 3 places at each
  step. Each place has its Gen 1 Pokémon at their Gen 1 levels. Stops, rewards, shops and Poké Centers are Sandbox's.
  - *Pallet Town to Pewter City:* a Route 1 spot, spots of Route 22 or Route 2, then a Viridian Forest spot. Place bosses climb from level 7 to 12.
  - *Pewter City to Cerulean City:* a Route 3 spot, spots of Mt. Moon, then Route 4, 24 or 25. Place bosses climb from level 14 to 18. A road with only 2
    places skips Mt. Moon.
- **A gym** is one stop: Brock's level 14 Onix with Bide, then Misty's level 21 Starmie with BubbleBeam.
  - *Misty uses items:* one Potion, with a 50% chance each turn while Starmie is below a quarter of its HP, and one Full Heal as soon as it has a
    status condition. Each replaces her move that turn ("MISTY used POTION on STARMIE!"),
    and neither is stopped by sleep, freeze or paralysis. Her Full Heal doesn't give back the Speed or Attack lost to paralysis or burn. Brock and all other foes use none.
  - *Beating Brock* pays one of three cards: his TM, Bide (or another TM if nobody can learn it); his Onix half the time, otherwise a Rare or Epic
    item or, at a boss's usual odds, a Master Ball; or a big gold bag. A Poké Center follows, then the map of the next leg.
  - *Beating Misty* pays nothing; a Poké Center follows, then the run ends as a win ("YOU BEAT MISTY!").
- **Sandbox:** any species at level 5 to 100, on any difficulty, on an island of biomes without an end.
- Boss trainers have invented names in both modes; only a gym shows its real Leader.
- **Trainer intro:** before an Elite, a boss or a Leader, in both modes, a big Gen 1 picture of the trainer slides in beside a box
  saying "… wants to fight!" and leaves after 2.5 seconds, or at a key press or click. Then the box says "… sent out ONIX!" as the
  Pokémon comes in. An Elite goes by a trainer class that fits the place's type (BUG CATCHER).
- **Prize money:** beating any of them pays gold by their class and level (§5, *Prize money from trainers*).
- PLAY AGAIN after a run, lost or won, returns to the mode choice. There is no rival.
- Known limit: Story ends after the second gym.
- Design detail → `ARCHITECTURE.md` §2.14, `ENCOUNTER_DESIGN.md` §10.  History → `TODO_ARCHIVE.md` → *§4.8 Story visuals, step 1: stage and portraits* and
  *step 2: the ball pick*, *§4.8 Road to eight badges, step 2b: build leg 1* and *step 2c: leg 2, Pewter City to Cerulean City*, *§4.8 Gym Leaders use items*, *§4.5 Trainer intro before a fight*,
  *§4.5 Bigger trainer intro with its own text box*, *§4.5 Smaller trainer text box* and *§5 PLAY AGAIN goes to the mode choice*
  (design: `SPRITE_PRESENTATION.md` → *The trainer intro*).
  Open work → `TODO.md` §4.8.

### Gym badges
- Story only; Sandbox has no badges. Beating a gym Leader gives their badge: Brock the BOULDERBADGE, Misty the CASCADEBADGE.
- A win logs "RED received the BOULDERBADGE!" with the player's name and plays the level-up jingle, before the gym reward.
- A loss gives none. A double knockout gives the badge only when a party member still stands.
- A BADGES button beside MAP opens the badge case: eight numbered slots in gym order, two rows of four. A won slot shows the badge and its
  name, the others the Leader's faded face and name, Giovanni in the eighth. CLOSE or Escape closes it.
- The map marks a gym with its Leader's face, or the badge once won, and names it like "Pewter Gym, Leader Brock".
- The end screen shows a row of the badges won, and no row when there are none.
- Badges last for the run and survive a refresh or a dropped connection, without repeating the line or the jingle.
- Without the badge picture the case and the end screen show names, and the map shows the normal town marker.
- Badges have no effect in battle.
- Design detail → `SPRITE_PRESENTATION.md` §1.9, `ENCOUNTER_DESIGN.md` §10.  History → `TODO_ARCHIVE.md` → *§4.8 Road to eight badges,
  step 4: badges and map* and *§4.5 Fade the Leaders in the badge case*.

### Player name
- The player can name themselves before a run: Oak asks in Story, and Sandbox has a YOUR NAME field on the starter select.
- The name keeps its typed case and is cut to 7 letters, as in Gen 1; left blank it is RED. Oak uses it, and it is the OT on CHECK POKEMON.
- It lasts for that run only: the browser doesn't remember it.
- Design detail → `ARCHITECTURE.md` §2.14.  History → `TODO_ARCHIVE.md` → *§4.3 Player name*.

### Run difficulty
- In Sandbox the player picks Easy / Normal / Hard at run start (`StarterSelection`); Story is always Normal. It
  sets the run's XP-curve pace and innate bench Exp-Share, nothing else — combat challenge is unaffected.
- Normal reproduces the numbers every run used before the difficulty selector existed.
- Design detail → `GENERATION_SEAMS.md` (`RunRules` / XP curve). History → `TODO_ARCHIVE.md` → *Difficulty →
  XP bonus*.

### Nicknaming on acquisition
- Every acquisition path — the starter pick in either mode, themed draft, boss catch, gym reward, and Master Ball — prompts the player to enter a
  nickname (max 10 characters, silently truncated if longer) for the incoming creature; leaving it blank or
  cancelling declines and keeps the species name, matching Gen 1's Y/N nickname prompt. The typed case is kept.
- CHECK POKEMON shows both the nickname and the species name; the battle nameplate,
  party strip, and log show the nickname only — except the one-time evolution announcement, which always names
  the newly-evolved species (e.g. "SPROUT evolved into IVYSAUR!"), never a repeated nickname.
- A nickname survives evolution; a creature still on its species-default name adopts the new species name on
  evolving as before.
- A nickname set on one creature has no effect on any other acquisition's default — every newly offered
  creature defaults to its own species name.
- Design detail / plan → `docs/TODO_ARCHIVE.md` → *Creature Naming — nickname on acquisition (session-scoped)*.
  History → same section.

### Master Ball
- A Boss win can offer a Master Ball as an Epic reward card. The chance starts at about 8%, rises with run depth, and
  doubles for each beaten boss that didn't offer to join; it resets once a boss offers to join, or a Master Ball or a
  Leader's Pokémon is offered. Shops never sell it, and no other ball can be obtained.
- Used from the bag's BALLS group in a plain wild fight it always works: the foe leaves the field without acting, the
  log says "<foe> was caught!", and the join offer (see *Party and the PC*) opens for a fresh full-HP copy at the foe's
  level. Declining doesn't bring the fight or the ball back.
- A catch pays the XP a defeat would, with level-ups and evolutions, but no gold, reward card or themed draft, and it
  doesn't count as a battle won.
- Against an Elite or Boss the log says "The trainer blocked the BALL!", then "Don't be a thief!", and the bag reopens;
  the ball and the turn are kept.
- There is no throw animation.
- Design detail → `ENCOUNTER_DESIGN.md` §4 and §5.1. History → `TODO_ARCHIVE.md` → *Catch / Poké Ball effect: the
  Master Ball*.

### Party and the PC
- A party holds up to six. With room, a join offer (themed draft, boss catch, Master Ball, gym reward) has ADD and DECLINE.
- With six, it has RELEASE A MEMBER, SEND TO PC and DECLINE. RELEASE A MEMBER releases a benched member for good, after a
  confirm. SEND TO PC asks for a nickname, stores the newcomer and logs "X was transferred to BILL's PC!"; it is greyed
  out when the PC is full. Only the newcomer can go to the PC from an offer.
- While anyone is stored, each Poké Center opens BILL's PC before the heal question, in Story and Sandbox, except after
  Story's last gym. The lead choice follows the heal.
- The PC shows the party beside the stored Pokémon, with STORE, TAKE OUT or SWAP (one for one) for the picked cards, as
  often as wanted, until DONE. It logs "X was stored." and "X is taken out. Got X.".
- The PC holds 240 in one list, and nothing can be released there. At least one Pokémon able to fight stays in the party:
  the last one can't be stored, or swapped for a fainted one. Storing the lead makes the first member able to fight the lead.
- Stored Pokémon earn no EXP and keep their HP, status and PP. Taking one out recalculates its stats with its Stat Exp;
  its current HP doesn't change.
- The PC empties when the run ends.
- Design detail → `ENCOUNTER_DESIGN.md` §4.  History → `TODO_ARCHIVE.md` → *§4.2 A PC for a full party*.

*(rest of this domain not yet populated)*

## 2. Battle system

### CHECK POKEMON status screen
- CHECK POKEMON opens a full-window screen over the battle with two pages, STATS and MOVES. BACK and Escape close it and
  no turn is spent. The creature's cry plays when a sheet opens.
- STATS shows the sprite facing right, dex number, nickname, level, species name, HP bar and numbers, EXP bar, total EXP
  POINTS, LEVEL UP (EXP left and the next level; "0 to" the current level at 100), STATUS, then HP, ATTACK, DEFENSE, SPEED
  and SPECIAL, TYPE1 / TYPE2, ID No. and OT.
- Each stat has a bar growing from the middle: solid to the right is better than the median of the chosen comparison, hollow
  to the left is worse. No percentage is printed. DV, EV and base stat total show as small print.
- A switch above the bars picks the comparison: VS ALL (the default) against every species, or VS SAME SPECIES against its own
  species at that level, which shows how good its DVs are. EVs never move a bar. The choice holds across pages and party
  members until the screen closes.
- While your Pokémon is transformed, converted or using a Mimic copy, its sheet still shows the Pokémon itself: its own sprite,
  types, stats and moves with their own PP. HP and STATUS stay live.
- MOVES shows a slim header (sprite, nickname, level, HP) over four move rows: name, PP, type, category, power, accuracy
  and description. An empty slot reads "-" and "PP --".
- OT is the player's name, and every party member shares the run's five-digit ID No., which a repeated run seed reproduces.
- With more than one member, a row of small sprites picks whose sheet shows, including a fainted (greyed) or benched one.
- The Status field reads FNT for a creature at 0 HP, whatever it suffered from before, else SLP, PSN, BRN, FRZ or PAR
  (bad poison reads PSN), or OK without a status.
- Under the Gen 1 profile the screen is ink on paper; with no profile applied it keeps the app's dark colours.
- Design detail → `GENERATION_PROFILE.md` §7.5, `GENERATION_SEAMS.md` (*Stat ranks*).  History → `TODO_ARCHIVE.md` →
  *§4.3 4d+ · CHECK POKEMON: Gen 1 status screen*, *CHECK POKEMON party-member picker*, *§4.3 4d+ · Status badge words*,
  *§4.5 CHECK POKEMON stat bar switch*, *§4.3 CHECK POKEMON during Transform, Conversion or Mimic*.

### Same-named creatures stay distinct in battle
- When two creatures share a display name (a wild creature vs. the player's same-species creature, a drafted
  twin on the bench, two nicknamed alike), every hit, HP change, status, faint, heal and evolution lands on the
  correct sprite and party row — a wild creature never takes the player's sprite's damage or HP, and healing or
  evolving a benched twin never moves the lead's HP bar or renames the on-field creature.
- Both sides can carry the same name; a name is display text only and is never what decides which creature something
  applies to.
- Battle log lines about the foe on the field, as user or target, read "Enemy PIDGEY used BIDE!", in wild and trainer
  fights. The player's own Pokémon never get the prefix, benched ones included.
- The "VS" line, a trainer's "sent out" line, a catch ("PIDGEY was caught!") and the species in "transformed into" keep
  the bare name, as do nameplates, modals and CHECK POKEMON.
- After a page refresh mid-battle (including after a switch-in), the next turn prompt re-establishes which
  creature is on the field, so its attacks, HP and status keep landing on the correct side.
- Design detail → `ARCHITECTURE.md` §2.2 ("Creatures are identified by id").  History → `TODO_ARCHIVE.md` →
  *Creature Identity — id-keyed events* and
  *§4.5 "Enemy" before the foe's name in the log*.

### First-battle send-out
- The first turn's menu of a run unlocks only once both creatures are on the field, as in Gen 1 (no input during the
  send-out); a lost signal falls back after 6 s.
- Resizing the window at any moment, mid-attack included, leaves both sprites at the new resting spot.
- Design detail → `SPRITE_PRESENTATION.md` §1.3.  History → `TODO_ARCHIVE.md` → *§7.6 V13 — Phaser resize/entry
  pacing and frontend nits*.

### Gen 1 species base stats and base experience
- Every species' base HP/Attack/Defense/Speed and its single Special match the original Gen 1 games (Red/Blue
  `base_stats`), not the modern values: e.g. Chansey Special 105, Gyarados Special 100, Pikachu Defense 30.
- Special is one stat, used for both attacking and defending; it is not the modern Sp. Atk.
- The XP a defeated species yields uses its Gen 1 base experience (e.g. Venusaur 208, Chansey 255, Magikarp 20).
- Base-stat totals shown for species (e.g. the starter picker) and used to place enemies in encounter strength
  bands are the Gen 1 totals (Venusaur 425).
- Species catch rate is the Gen 1 value (e.g. Raticate 90).
- Design detail → `DATA_IMPORT.md` §4.2, `ARCHITECTURE.md` §2.6.  History → `TODO_ARCHIVE.md` → *Repo-sweep R1 —
  species base stats and BaseExperience were modern, not Gen 1*.

### Gen 1 damage formula
- Damage is computed in whole-number steps, each rounded down: `2×level÷5 + 2`, times power and Attack, ÷ Defense, ÷ 50, capped at 997, then + 2.
- STAB adds half the damage; each of the defender's types then scales it in turn, rounding down at each step; the random factor is 217–255 out of 255,
  skipped when the damage is below 2.
- A critical hit doubles the attacker's level inside the formula, not the final damage: about ×1.5 at level 5 and ×1.9 at level 50.
- A critical hit reads the unmodified stats: a Transformed player creature crits, and is crit, with its own original stats; a Transformed
  foe with stats recomputed from the copied species and DVs at its own level, without Stat Exp.
- A confusion self-hit, Dev Mode's damage range and the foe AI's estimate use the same steps.
- Design detail → `GENERATION_SEAMS.md` (Damage formula row), `GEN_DIFFERENCES.md` → Damage Formula.  History → `TODO_ARCHIVE.md` → *§3.1 The damage
  formula floors each step, and a crit doubles the level, as in Gen 1*.

### Gen 1 accuracy and evasion stages
- A move's accuracy is scaled by the user's accuracy stage, then by the foe's evasion stage mirrored, using the same ratios as the other stat stages; each
  step rounds down (never below 1) and the result caps at 255.
- One level of evasion (Double Team) leaves a 100% move hitting 168 times in 256 (65.6%); at +6 evasion, 63 in 256 (24.6%).
- Design detail → `GENERATION_SEAMS.md` (Hit chance row), `GEN_DIFFERENCES.md` → accuracy and evasion stages.  History → `TODO_ARCHIVE.md` → *§3.1 Accuracy
  and evasion use the stat-stage ratios, as in Gen 1*.

### Gen 1 staged stats
- A stage multiplies the stat by the Gen 1 ratio pair (+1 is 3/2, -1 is 66/100, +6 is 4, -6 is 25/100), rounded down, and the result stays within 1 to 999.
  Damage and turn order read the stored in-battle stat: burn halves Attack and paralysis quarters Speed when inflicted, at least 1.
- A stat change rebuilds the changed stat without its own penalty, then applies the foe's burn and paralysis penalties again,
  so they stack: each Swords Dance against a burned foe halves its Attack again, and a Growl on a paralysed foe quarters its Speed again.
- Haze leaves a paralysed or burned user at its full stats; Rest keeps the penalty after curing the status; your status-cure item on the
  active creature drops the penalty and the stages' effect (the stages still show); a Full Restore below full HP keeps the penalty;
  Transform copies the target's stored stats, penalties included.
- Haze clears the stat stages and nine volatile states (confusion, Disable, X Accuracy, Mist, Focus Energy, Leech Seed, Reflect,
  Light Screen, Toxic's escalation) on both sides, cures the target's status (a cured sleeper or frozen target loses its turn,
  the user's own status stays) and prints "All STATUS changes are eliminated!". The rules sit behind `HazeClearedStates`,
  `HazeTargetStatusCure` and `HazeLine`; history in `TODO_ARCHIVE.md` → *Inline rules B: Haze*.
- When either stat in a damage calculation is 256 or more, both are divided by 4 first.
- Reflect and Light Screen double the defensive stat with no cap, and only the low byte survives the division by 4: a doubled stat of 1024 or more wraps
  (Defense 579 under Reflect reads as 33, so a Tackle deals 13, not 4).
- Explosion and Self-Destruct halve Defense after that scaling.
- A stat-up move or X item on a stat at 999, and a stat-down move on a stat at 1, fails with "Nothing happened!" and leaves the stage. Rage's build does the
  same at 999 and is silent at +6.
- Design detail → `GENERATION_SEAMS.md` (Staged stats row), `GEN_DIFFERENCES.md` → Stats.  History → `TODO_ARCHIVE.md` → *§3.1 Staged stats use pokered's
  ratios, clamp to 1–999, scale ÷4 past 255, and screens wrap, as in Gen 1*.

### Gen 1 drain, recoil and Struggle on a KO
- A hit that overkills counts only the HP the target had left: recoil (a quarter of it, half for Struggle) and a drain heal (half of it) are taken from that
  amount, each at least 1. A confusion self-hit or a crash is capped the same way.
- A hit on a Substitute counts its full damage in the shared last damage; a hit that breaks it still cancels recoil and the drain heal.
- After a drain move, the shared last damage is the heal (half the damage), so a Bide user hit by one stores half.
- The "took N damage" number is the computed damage, not the HP lost.
- Design detail → `GENERATION_SEAMS.md` §2 (the drain and recoil rows), `GEN_DIFFERENCES.md` → Drain, recoil and Struggle.  History → `TODO_ARCHIVE.md` →
  *§3.1 Drain, recoil and Struggle use the HP actually lost, as in Gen 1*.

### Gen 1 status ticks and turn order
- There is no end-of-turn phase: each side's poison, burn and Leech Seed tick lands right after its own action, so
  the faster side ticks before the slower side acts.
- A creature that faints, to a hit or to its own tick, ends the turn at once; the other side doesn't act, so a tick
  can't cause a double faint. A creature that faints to its own move (recoil, a missed Explosion, a confusion
  self-hit) while the foe stands still takes its tick.
- On a turn the player switches or uses an item, a poisoned, burned or seeded player creature still ticks in its
  turn slot: before the foe acts after a Quick Attack turn, after it following a Counter turn, otherwise by Speed.
  In a battle's first turn the order is by Speed.
- A sleeping, frozen or recharging creature keeps the turn slot of its last selected move, and one held by a trap
  goes by Speed, whatever move was picked that turn. This orders its message and its tick.
- Toxic deals max(1, max HP / 16) × the counter: 40 max HP at counter 3 takes 6. The counter starts at 1 and rises
  by 1 at each tick.
- Leech Seed on a badly poisoned creature drains like Toxic: the drain is multiplied by the counter, and the
  counter rises on the drain too, so twice a turn. The seeder heals the full drain, up to its max HP.
- A seeded creature that faints to poison is still drained, and its seeder heals.
- A party member loses its burn, poison or other major status as it faints, so a Revive brings it back healthy.
- A nameplate's status badge reads SLP, PSN, BRN, FRZ or PAR; bad poison reads PSN, in the same purple as poison.
- Under the Gen 1 profile the status badge takes the level's place on either nameplate until the status is cured, and the
  box keeps its height.
- When either side's creature faints, its nameplate drops the status badge as "X fainted!" prints.
- Rest, and a Full Restore used below full HP, cure Toxic's status but not its escalation: a later Leech Seed drain,
  burn or poison continues from the same counter (160 max HP, ticks of 10 and 20, Rest, then Poison Powder: 30). Any
  other status cure, a Full Restore at full HP, Haze or a switch-out ends it, and a new Toxic starts again at 1.
- Design detail → `GENERATION_SEAMS.md` §2 (Residual timing, Burn/Poison damage, Toxic after a cure, Leech Seed drain and Faint and status rows),
  `GEN_DIFFERENCES.md` → Status Quirks.  History → `TODO_ARCHIVE.md` → *§4.2 Gen 1 has no end-of-turn residual
  phase: each side's poison, burn and Leech Seed tick after its own action* and *§3.1 Rest and a Full Restore below full
  HP keep Toxic's escalation, as in Gen 1*. Badge words → *§4.3 4d+ · Status badge words*.

### Gen 1 battle roll order and immunity
- An attacking move rolls crit, then damage, then accuracy, so a miss has already used its crit and damage rolls; a
  slower one-hit-KO user stops after the crit roll.
- A move against a target that is immune by type shows "It doesn't affect <target>!", never "<user>'s attack missed!",
  whatever the accuracy roll.
- A one-hit-KO move from a slower user fails with "<target>'s unaffected!", not "<user>'s attack missed!"; a real
  accuracy miss still says that. Roar or Whirlwind against an Elite or Boss foe fails with "<target> is unaffected!".
- In a wild battle a Roar or Whirlwind that lands ends the battle at once: the other side doesn't act and the user's
  own poison, burn or Leech Seed doesn't tick that turn (a faster foe's tick has already run). A user of lower level than its target succeeds only on a level-based roll and
  otherwise fails with "It didn't affect <target>!". Neither move rolls accuracy, so Whirlwind never misses.
- Teleport makes its user leave a wild battle, under the same level roll and with no accuracy roll, so a wild Abra
  usually escapes. A failed roll, or any Elite or Boss battle, prints "But it failed!" and the battle goes on.
- The flee line names the move, as in Gen 1: "<user> ran from battle!" (Teleport), "<target> ran away scared!"
  (Roar), "<target> was blown away!" (Whirlwind).
- Seismic Toss, Night Shade, Sonic Boom, Super Fang and Counter ignore type immunity: Seismic Toss hits Ghost-types,
  Night Shade hits Normal-types.
- Thunder Wave against a Ground-type fails as "doesn't affect" without an accuracy roll.
- A damaging move never freezes, burns or paralyzes a target that shares its type: Ice Beam can't freeze an Ice-type,
  Thunderbolt can't paralyze an Electric-type, Lick can't paralyze a Ghost-type, Body Slam can't paralyze a
  Normal-type. The hit still lands, with no extra line. Thunder Wave still paralyzes an Electric-type.
- A status move (Thunder Wave, Sleep Powder, Toxic and the like) against a foe that already has a status, Poison
  Powder or Toxic against a Poison-type, and a status move that misses all show "It didn't affect <target>!".
- A move that works on its user or the field never rolls accuracy, so it never misses, however evasive the foe or
  inaccurate the user: Recover, Soft-Boiled, Rest, Swords Dance and every other self stat-up, Haze, Mist, Focus
  Energy, Reflect, Light Screen, Substitute, Conversion, Transform and Splash. Status moves aimed at the foe
  (confusion, poison, paralysis, sleep, stat-downs, Leech Seed, Mimic, Disable) still roll.
- Leech Seed that misses, or targets a Grass-type or an already-seeded foe, shows "<target> evaded attack!".
- Recover, Soft-Boiled and Rest fail with "But it failed!" at full HP, and also when the user is exactly 255 or 511 HP
  below max across a high-byte boundary (Gen 1's low-byte compare bug); a failed heal still spends PP.
- Rest puts its user to sleep for 2 turns over any status, Toxic included, and heals it fully: "<user> started
  sleeping!", or "<user> fell asleep and became healthy!" when it cured a status, then "regained health!".
- Splash prints "No effect!".
- When FIGHT finds no move with PP left that isn't disabled, the player sees "<mon> has no moves left!" and the Pokémon
  uses Struggle; a Pokémon held by the foe's Wrap reaches no move menu and gets no line. Struggle is a Normal move: it
  takes STAB, meets the type chart (a Ghost-type is immune and no recoil follows), and rolls accuracy like any move, so
  it can miss on the 1-in-256 roll and against raised evasion.
- The foe spends no PP, so it never runs out and Struggles only when its one move is disabled.
- A multi-hit move rolls crit, damage and accuracy once; every strike deals the first strike's damage. It ends on "Hit
  the enemy N times!" for the player and "Hit N times!" for the foe, and prints neither when a strike faints the target.
- A Fire move thaws a frozen target after its damage, and not when the hit faints the target.
- Jump Kick / Hi Jump Kick crash on a miss and against an immune target.
- A confusion self-hit rolls no damage variance, uses the user's own stored Attack and Defense (a burn already halved the
  Attack), and is weakened by the foe's Reflect, not the user's own.
- A confusion self-hit or a Jump Kick / Hi Jump Kick crash by a Substitute holder leaves the user unharmed and its
  Substitute intact; the damage strikes the foe's Substitute instead. With no foe Substitute it strikes Gen 1's leftover
  Substitute byte: at or above the damage it prints only "The SUBSTITUTE took damage"; below it the break line prints
  too. The byte survives switches and resets each battle. Ordinary recoil still hits the user.
- An OHKO move always breaks a standing Substitute, whatever the target's HP.
- Substitute prints "It created a SUBSTITUTE!" on setup. Every hit on one prints "The SUBSTITUTE took damage for
  <target>!", and a breaking hit then prints "<target>'s SUBSTITUTE broke!". With one already up it prints "<user> has
  a SUBSTITUTE!", and without the HP to pay for it "Too weak to make a SUBSTITUTE!".
- A hit that breaks a Substitute cancels the attacker's post-damage effects: Hyper Beam doesn't recharge, an Explosion
  or Self-Destruct user doesn't faint, and recoil (Struggle's too), the drain heal and Pay Day don't happen. A multi-hit
  move whose first strike breaks it stops there with no "Hit N times" line; a later break changes nothing. A hit the
  Substitute survives keeps every effect, and Wrap still traps.
- Rage locks its user in only when it connects. A Rage that misses, hits a type-immune foe or breaks a Substitute does
  not; one a Substitute survives does, and a Rage copied by Mirror Move follows the same rule. A later miss keeps the
  lock.
- A raging Pokémon's Attack rises once for every strike that lands on it, a strike its Substitute takes included: twice
  for Double Kick, once for Seismic Toss, Counter or Bide's release. A missed Explosion and a Disable, hit or miss, raise
  it too. A raging player flinched by a slower foe loses its next turn.
- Sleep and paralysis moves land through a Substitute. A poison move on one prints "It didn't affect", and a confusion or
  stat-down move prints "But it failed!", as it does on a miss. Psybeam's and Confusion's chance to confuse works through
  a Substitute that survives the hit, but not on the hit that breaks it. A statused target, or a poison, confusion or stat-down
  move stopped by a Substitute, draws no accuracy roll. A Fire hit doesn't thaw a frozen target behind a Substitute.
- Mist stops only a stat-down move, printing "But it failed!"; a damaging move's secondary drop still lands.
- A hit on a Substitute still prints "Critical hit!" and its effectiveness line after the Substitute lines. A multi-hit
  move prints "Critical hit!" once, on its first strike, and its effectiveness on every strike. A landed one-hit KO
  move prints "One-hit KO!" and then its effectiveness.
- Thrash and Petal Dance print "<user> is thrashing about!" on each repeat turn instead of "used <move>!". The lock's
  end confuses the user without a "became confused" line, and always rolls a fresh 2-5 turn counter, even when the user
  was already confused.
- Before a move the checks run in this order: sleep, freeze, held by the foe's trap, flinch, recharge, the Disable
  countdown, confusion, "<user>'s <move> is disabled!", paralysis. A recharge costs one lost turn, not two.
- The turn confusion ends prints only "<name>'s confused no more!" (no "is confused!", no self-hit roll), and the
  Pokémon then acts.
- A roll of N keeps a move disabled for N of the creature's own move attempts; sleep, flinch, recharge, switch and item
  turns don't count down.
- The menu blocks only the disabled slot, but "is disabled!" stops any move with the disabled move's number: a Mimic
  copy of it in another slot, or the next turn of a Fly, Dig, Thrash or other locked move that Metronome or Mirror Move
  called. The turn Metronome or Mirror Move is used isn't checked.
- Full paralysis is a roll below 63 of 256. Full paralysis or a confusion self-hit ends Bide, a rampage, a charge and
  any trap the user holds, with no Thrash confusion, and frees a bound foe. Being stopped by "is disabled!" ends a
  charge but not a rampage.
- Sleep, freeze, flinch and a trap clear a pending recharge; a trap does so even when its move misses. A sleep move on
  a recharging foe skips its status and accuracy checks and always lands.
- A sleep or frozen turn erases the move Mirror Move would copy, and so does any switch-in, on both sides. Replacing a
  binder frees the foe it held.
- Mirror Move fails when the foe hasn't moved or last used Mirror Move, including one that failed; it copies a foe's
  Struggle, recoil included. It copies Bide from Bide's first turn on. A turn that prints no "used" line doesn't count as
  a move to copy, so after a switch it fails against a foe still locked into Thrash or Bide.
- Metronome can call any move but Metronome and Struggle, Mirror Move included; a called Mirror Move copies the foe's
  last move, or fails as Mirror Move does.
- Counter strikes back for twice the battle's last damage when the foe's move this turn was a Normal or Fighting move
  that dealt damage. It misses after the foe's move missed, after a Growl or Splash, against another Counter, and when
  nothing was dealt. It answers a hit its user's Substitute soaked; against a fully paralysed foe it doubles its own
  last Counter again, and against a foe hurting itself in confusion it doubles that self-hit; an enemy's Counter on the
  player's item or switch turn reads the player's previous move and can hit the incoming Pokémon. A move picked while
  asleep or frozen doesn't count as the foe's move for Counter. Counter answers Bide's release, not its earlier turns.
- A Pokémon on its Fly or Dig charge turn is out of reach. A move that runs the hit test misses it with no accuracy roll
  and prints its usual miss line, and X Accuracy and Struggle miss too. Swift, Bide's release, Roar, Whirlwind,
  Transform, Haze and self-targeting moves land; Mimic and Conversion print "But it failed!". Solar Beam's charge turn
  stays hittable.
- Any charge move's release and a confusion self-hit end the out-of-reach state; Haze does not. Full paralysis on the
  Fly or Dig release turn does not: the Pokémon stays out of reach until it next completes a charge move or leaves the
  field.
- On that charge turn the user's sprite leaves the screen before the line: Fly squashes away, Dig sinks into the ground.
  It returns just before its next strike, or when full paralysis or a confusion self-hit costs it the turn. After full
  paralysis it is in view but still out of reach. After "is disabled!" it stays hidden until its next "used" line.
- A charge move pays its PP on the release turn, so a charge lost to full paralysis, a confusion self-hit or "is
  disabled!" costs nothing. A charge move called by Metronome or Mirror Move pays from that slot, on the release.
- A missed Disable or Mimic prints "But it failed!", and so does a Disable on a target that already has a disabled move
  or has no PP left.
- Conversion prints "Converted type to <TARGET>'s!" and gives its user the target's types.
- Reflect, Light Screen, Mist or Focus Energy used while its effect is already up prints "But it failed!". A Guard Spec.
  counts as Mist and a Dire Hit as Focus Energy.
- Every turn of a Wrap, Bind, Clamp or Fire Spin after the first prints "<user>'s attack continues!" instead of "used
  <move>". It always lands: no accuracy, crit or damage roll and no PP. It repeats the first strike's damage (a crit's
  included) through the normal damage path, so a Substitute soaks it and, once broken, the next turn hits the foe for the
  same amount; Rage builds and Counter can answer it.
- Every miss reads "<user>'s attack missed!" without the move's name: a plain miss, a failed Counter or Dream Eater, an
  empty Bide release and a type-zeroed hit. A Wrap, Bind, Clamp or Fire Spin starts with no line (the Ghost lock's first
  turn too). A Mirror Move with nothing to copy, a called one included, reads "The MIRROR MOVE failed!". Each Rage build
  below +6 prints "<user>'s RAGE is building!" before the Attack rise, also before "Nothing happened!" at a staged 999;
  none at +6.
- Wrap or Bind on a Ghost whose accuracy roll passes prints "It doesn't affect <foe>!" and still locks both sides in
  for the rolled turns, each continuation dealing 0. A failed roll locks no one.
- A non-immune hit whose damage the type multiplier rounds to 0 is a miss: the accuracy roll is still drawn, the ordinary
  miss line prints, and the miss side effects apply. A binding move in that case still locks for 0 (Fire Spin into
  Rock or Water).
- A trapped Pokémon can still switch out: the SWITCH button stays enabled while a Wrap, Bind, Clamp or Fire Spin holds
  it. Committing the switch frees it, so the foe picks its move freely that turn and a Wrap into the switch-in is a
  fresh use. The binder's own switch ends its lock.
- A Bide user or a binder (Wrap, Bind, Clamp, Fire Spin) gets the full battle menu; FIGHT continues the lock at once
  with no move list, and BAG and SWITCH are offered. Rage, Thrash/Petal Dance, a two-turn charge and a Hyper Beam
  recharge turn get no menu: no switch or item on those turns.
- Bide releases on its 3rd or 4th turn. The first turn prints "<user> used BIDE!", the storing turns print nothing, and the
  release prints "<user> unleashed energy!", then "<user>'s attack missed!" if nothing was stored.
- Bide adds the battle's last computed damage on each of its own turns, store and release alike, not each hit as it
  lands. A foe's move that skips the damage calculation (Splash, Thunder Wave, Toxic, Leech Seed, Recover, Reflect...),
  a failed Counter or a turn the foe can't move counts the previous hit again; a Growl or sleep move stores 0, and
  so does any move that misses its accuracy roll (a missed Poison Powder or Thunder Wave, a Counter that misses); a
  multi-hit move counts one hit; a hit on the Bide user's Substitute, the foe's confusion self-hit, a Jump Kick crash
  and a Metronome-called hit are stored. An item turn under Bide loses the hit before it.
- An item turn under Bide delays the release by a turn. A binder's successful item turn counts the trap down before the
  foe chooses, so the foe is held unless that was the trap's last turn, when it moves that turn.
- The foe chooses its move knowing which Pokémon you switched in: a trainer's pick follows the switch-in's typing
  (it won't throw a Normal move at a Ghost switch-in), and a slower foe's move lands on the switch-in.
- An item you use takes effect before the foe chooses its move: the foe's pick sees your state after it (an Antidote's
  cure is visible to the foe's choice).
- Design detail → `GENERATION_SEAMS.md` §2 (*Roll order*, *Pre-move checks*, *Fly and Dig out of reach*), `GEN_DIFFERENCES.md` → *Roll Order*, *Fly / Dig*, *Binding*, *Type-reduced zero damage*, *Bide*, *Rage*.  History →
  `TODO_ARCHIVE.md` → *Gen 1 roll order in `AttackAction`, behind a seam* and *Failure announcements: a failed OHKO and
  a trainer-battle Roar/Whirlwind say "unaffected"* and *Roar/Whirlwind: the scared-off side still acts* and *Recover and Soft-Boiled fail cases* and *Gen 1 confusion self-hit damage* and *Rampage edge gaps* and *Self-hit and crash damage strike the foe's Substitute* and *Substitute prints Gen 1's lines* and *Pre-move checks follow Gen 1* and *Snapping out of confusion prints only "confused no more!"* and *Fly and Dig put the user out of reach* and *Breaking a Substitute cancels the attacker's post-damage effects* and *A Rage that misses or breaks a Substitute no longer starts raging* and *Binding continuation turns follow Gen 1* and *A trapped Pokémon can switch out in Gen 1* and *A binder or a Bide user still gets the battle menu* and *Bide stores on its own turn, not on each hit* and *Bide releases on its 3rd or 4th turn and starts with its line, as in Gen 1* and *Rage builds after every strike that passes the hit test, and a raging player keeps a flinch, as in Gen 1* and *Binding and miss lines follow pokered's text*.

### The player chooses what Mimic copies
- The player's Mimic opens a "Which technique?" picker listing the foe's move names in slot order, with no cancel
  (Escape does nothing); the foe's Mimic copies a random filled slot without asking.
- Any move can be copied, Mimic included, and a copied Mimic copies again. The copy keeps Mimic's PP and reverts at
  battle end.
- A target in the air (Fly) or underground (Dig), a failed hit test or nothing to copy prints "But it failed!" and opens
  no picker.
- A refresh while the picker is open re-opens it.
- A Mimic called by Metronome or Mirror Move copies into the Metronome or Mirror Move slot, which keeps its PP and the
  copy until the user switches out or the battle ends; an earlier real Mimic copy stays as it is.
- Design detail → `GENERATION_SEAMS.md` §2 (*Who picks what Mimic copies*), `GEN_DIFFERENCES.md` → *Mimic*, `RECONNECT_RESILIENCE.md` R1d-a.  History → `TODO_ARCHIVE.md` → *The player chooses what Mimic copies*.

### Foe move scoring and chosen-move validation
- The foe scores a status move by its status chance: a 10% burn side effect is worth a tenth of a pure burn move.
- The foe never favours a pure status move the engine would fail by type (Thunder Wave against a Ground-type).
- The foe avoids a one-hit KO move against a type it can't affect (Horn Drill against a Ghost) as it avoids any other
  blocked move; it can still pick one now and then, since its choice is random and weighted by score.
- A chosen move that is out of PP, Disabled or not in the moveset is replaced by the first selectable move, for the
  player and the foe alike; PP never goes negative.
- Design detail → `ARCHITECTURE.md` §2.4, §2.13.  History → `TODO_ARCHIVE.md` → *§7.6 V11 — seam leak, AI weights, move
  validation, map connectivity*.

### Foe-only Gen 1 rules
- The foe's Psywave can deal 0 damage; the player's always deals at least 1. Dev Mode shows the foe's range from 0.
- The foe's stat-down moves fail 25% of the time: a primary one (Growl) prints "But it failed!" before its accuracy
  roll, and a secondary drop (Aurora Beam) silently doesn't happen. The player's never fail this way.
- Design detail → `GENERATION_SEAMS.md` §2 (*Psywave range*, *AI stat-down handicap*).  History → `TODO_ARCHIVE.md` →
  *Foe-only Gen 1 rules*.

### Move descriptions
- The creature overview shows each move's description, and it states the Gen 1 effect, not PokeAPI's modern text
  (Sky Attack has no flinch, Focus Energy lowers the crit chance, Quick Attack names its priority).
- 56 of the 165 moves carry a pokered-sourced override; the other 109 keep PokeAPI's text.
- Design detail → `DATA_IMPORT.md` (*Description*), `GENERATION_SEAMS.md` (*move description table*).  History →
  `TODO_ARCHIVE.md` → *§3.2 Move descriptions state the Gen 1 effect*.

## 3. Encounters, biomes & acquisition

### Run map connectivity
- A run's biome map is always one connected graph: when the playable roster is disconnected, the map is the seed
  biome's connected component, and the run starts instead of failing.
- Design detail → `ENCOUNTER_DESIGN.md` §2.1.  History → `TODO_ARCHIVE.md` → *§7.6 V11 — seam leak, AI weights, move
  validation, map connectivity*.

### Evolution-chain level floor on species selection
- A wild, Elite, Boss, or themed-draft encounter never offers an already-evolved species below the level it
  takes to reach that form — e.g. a Charizard cannot appear below level 36 (the level Charmeleon evolves at).
- Story's places are the exception: their wild, Elite and boss Pokémon follow the place's Gen 1 list, so Kakuna and Metapod can appear
  below level 7.
- A trade-evolved species (no in-run trading exists) uses this roguelite's trade-evolution stand-in level as
  its floor instead.
- A stone-evolved species' floor follows when its stone is first obtainable in Red/Blue: level 12 for the Moon Stone
  (Clefable, Wigglytuff), level 30 for the other four (e.g. Exeggutor). Nidoking and Nidoqueen wait until 23, the level
  they learn Thrash and Body Slam in Red/Blue. A pre-evolution's floor wins if higher. Real Gen 1 puts no level on a stone.
- If a biome's themed pool has no species at or below the rolled level, the encounter uses the themed species
  with the lowest floor, never an arbitrary evolved form from the pool.
- Design detail → `ENCOUNTER_DESIGN.md` §3.8. History → `TODO_ARCHIVE.md` → *Species selection respects each
  species' evolution-chain floor* and *§4.2 Moon Stone encounter floor*.

### Level limit
- No Pokémon is built above level 100, whether a foe, a Boss, a drafted or a caught one. On a very deep run, foes stop
  at 100 even when the lead's level would scale them higher.
- Design detail → `ENCOUNTER_DESIGN.md` §3.3. History → `TODO_ARCHIVE.md` → *§3.1 EXP cap at level 100*.

### Boss/Strong-tier enemy movesets are species-legal
- A Boss- or Strong-tier enemy's moveset is always drawn from moves that species could legally know (its
  level-up learnset plus any TM/HM it can legally learn) — it can never carry a move outside that pool.
- Boss and Strong compute the identical moveset for a given species; Boss's edge over Strong comes entirely
  from its higher DVs, level, and BST, not from a wider move pool.
- A Boss- or Strong-tier enemy never holds a move above its level: a level-up move is allowed only at or above the
  level that species learns it (an L10 Psyduck cannot roll Hydro Pump, learned at 52).
- A move the species learns only by TM/HM is allowed only at or above that move's fixed per-move level floor (the
  earliest level the TM is obtainable in Red/Blue); all 55 TM/HM moves carry a floor.
- Design detail → `ENCOUNTER_DESIGN.md` §3.5, `DATA_IMPORT.md` §4.1.1. History → `TODO_ARCHIVE.md` → *Boss/Strong
  "Optimal" moveset could hand a species moves it could never legally learn* and *Level-Gated Strong/Boss Movesets —
  implementation*.

## 4. Progression (XP, leveling, evolution)

### Experience and Stat Exp awards
- On a win, the foe's base-exp yield and its five Stat Exp yields are each divided by the number of live participants
  (floored), then the XP is multiplied by the foe's level and divided by 7 (floored); a trainer-owned foe adds half
  again. A fainted participant earns nothing and is not counted.
- A level-10 wild Pidgey (base exp 55) pays 78 XP to a solo winner and 38 to each of two participants; a trainer-owned
  one pays 57 to each of two. Each of its Stat Exp yields is split the same way (two participants: +20/22/20/17/28).
- The run's difficulty XP multiplier applies to the finished split award, keyed on the finisher's level; Stat Exp gets
  no run multiplier.
- When the run has a bench share above 0, every living party member also earns a bench bonus: the run-scaled full
  (unsplit) award times the share, floored, plus the full Stat Exp yield. Participants receive it on top of their
  split, in one combined XP gain, so a creature that fought always out-earns one that sat out.
- Stat Exp is capped at 65535 per stat.
- A creature's total EXP stops at its growth rate's level 100 total. The "gained EXP" line still shows the full award.
- A win worth several levels takes the creature straight to the final level: one "grew to level N!" line and one stat
  panel with the total gains. The moves of every level gained are then offered in level order (Gen 1 offers only the
  final level's); with four moves known, each asks which to forget. If it evolves in that win, the new form then offers
  its own moves for the same levels, without repeating one the old form just offered. The same holds for a benched
  creature.
- A level-up evolution never repeats a move the old form just offered, even after a single level. Gen 1 asks twice. An
  evolution stone from the same win's reward card can still repeat one.
- Design detail → `GENERATION_SEAMS.md` (`ExperienceRules`, `AwardStatExp`), `STATE_MODEL.md` §2. History →
  `TODO_ARCHIVE.md` → *XP formula: generic integer pipeline*, *§4.2 Moves of skipped levels*, *§4.2 Evolved forms'
  repeated moves*, *§3.1 EXP cap at level 100*.

### Starting moves
- A starter, a drafted, caught or boss-caught Pokémon and a Leader's Pokémon start with exactly the moves Gen 1 gives
  them at their level, in Gen 1's slot order; a Leader's signature move then takes its slot.
- Other foes use our own choice: wild ones a random mix that favours strong moves, Elite and Boss ones the strongest
  legal moves (`ENCOUNTER_DESIGN.md` §3.5).
- Design detail → `GENERATION_PROFILE.md` §2.1. History → `TODO_ARCHIVE.md` → *§4.2 Starting moves as Gen 1 fills
  them*.

### Moves a raised Pokémon learns later
- A move Gen 1 lists both at level 1 and at a later level is offered at the later level to a Pokémon that does not know
  it: a Butterfree raised from Metapod can learn Confusion at 12, a Gyarados raised from Magikarp Bite at 20.
- Design detail → `DATA_IMPORT.md` §4.6. History → `TODO_ARCHIVE.md` → *§4.2 Evolved forms' repeated moves*.

## 5. Economy (bag, wallet, shop, rewards)

### Prize money from trainers
- Beating an Elite, a boss or a Leader pays gold, in both modes: "RED defeated Leader Brock!", then "RED got 40₽ for winning!". It comes before the
  badge and the reward choice, which stays as it is.
- The amount is Gen 1's, the trainer class's money × their Pokémon's level, divided by 35 like shop prices, at least 1 ₽. A level 10 BUG CATCHER pays
  3 ₽, a level 10 HIKER 10 ₽, Brock 40 ₽, Misty 59 ₽.
- A wild win, a loss, a catch or a fight that ends by fleeing pays nothing.
- Design detail → `ENCOUNTER_DESIGN.md` §5.2.  History → `TODO_ARCHIVE.md` → *§4.2 Prize money from trainers* and
  *§4.2 The "RED defeated …!" line*.

### Pay Day's coins
- Each Pay Day hit, the foe's included, scatters coins. After the fight they go into the wallet: "RED picked up 3₽!", after a trainer's prize
  and before the badge.
- The amount is Gen 1's, 2 × the user's level per hit, added up over the fight and divided by 35, at least 1 ₽. Three hits at level 20 pay 3 ₽.
- A win always pays. A fight ended by Roar, Whirlwind or Teleport also pays, unless one of your Pokémon fainted in it. A loss or a catch pays
  nothing.
- Design detail → `ENCOUNTER_DESIGN.md` §5.2.  History → `TODO_ARCHIVE.md` → *§4.2 Pay Day pays its coins*.

### In-battle item party-targeting
- Using a Potion/Full Restore-class healing item, a status cure, an Ether/Elixir-class PP restore, or a
  Revive/Max Revive shows a party-selection screen before the item is applied, matching Gen 1's "Use item on
  which POKÉMON?" prompt — not just the creature currently on the field.
- Revive/Max Revive only offer **fainted** party members as valid targets, healing items and status cures only
  **living** ones, and Ether/Elixir any member: a fainted one can be refilled and then revived, as in Gen 1. Picking
  an ineligible member (e.g. a full-HP Potion, a status cure with nothing to cure) refuses with "It won't have any effect!" — no item consumed, no announce.
- A refused item use costs no turn: the line shows, the bag list reopens on the same turn (backing out shows the action menu), and
  the foe neither chooses nor moves. A refresh or reconnect at that moment shows the action menu. Design →
  `GENERATION_SEAMS.md` (`FailedItemUseSpendsTurn`); history → `TODO_ARCHIVE.md` → *A failed item use spends no turn*
  and *Reopen the bag after a failed item use*.
- Ether/Elixir lists and refills the picked member's *own* moves, up to their own maximum, even while it is transformed or
  using a Mimic copy. As in Gen 1, the refill also sets the PP in battle: a transformed Pokémon's copied moves take its own
  moves' PP, and those it has no move for drop to 0.
- Full Restore on a full-HP creature with a major status (burn, freeze, paralysis, poison, sleep) cures the status
  and is consumed, with no HP-gain line; with no status it is refused and not consumed. A Potion at full HP is
  refused even when the target has a status. Confusion alone does not count as a status to cure.
- A cured status stays cured: a creature healed of its status (status-cure item, Full Restore, or the
  Treasure/Mystery quick-heal) does not re-enter afflicted on its next switch-in or the next battle's opening.
- **X-item stat boosts (X Attack etc., Guard Spec., Dire Hit) do NOT show this screen** and always apply to
  the creature currently on the field — Gen 1 has no per-party-member storage for a stat stage, so there is
  no benched target to pick.
- **Bag text states each item's Gen 1 effect:** nothing about happiness or ball multipliers, and Full Heal and Full
  Restore say they don't cure confusion. Dire Hit's text warns of Gen 1's bug, which usually makes critical hits a
  quarter as likely.
- **X Accuracy** makes the user's moves skip the accuracy check until it switches out (they always hit, with no
  1/256 miss) — it is not a +1 accuracy stage, and the bag text says so. It does not rescue a failed one-hit-KO speed
  check, and Mist still stops stat-down moves. Haze, and switching the user out, clear it. A second use is still
  consumed. Using it shows only the normal "used" line; no indicator stays on screen.
- **Dire Hit and Guard Spec. show only the "used" line (Gen 1)** — no "getting pumped" / Mist line, though the effect
  applies (the moves Focus Energy and Mist still show theirs).
- **A booster with nothing to do is still used up (Gen 1):** a second Dire Hit or Guard Spec. is spent silently, and
  an X-item whose stat is already at +6 shows the "used" line then "Nothing happened!".
- Design detail → `GENERATION_SEAMS.md` §2 (Item targets) and §5.0.2 (why X-items are the exception), `ARCHITECTURE.md` §2.11, `STATE_MODEL.md` §2 (status cure clears both halves). History →
  `TODO_ARCHIVE.md` → *In-Battle Item Party-Targeting — items other than Revive can target any living party
  member*; *Repo-sweep R1 — curing a status didn't clear `CarriedStatus`*; *Psychic's Special-drop chance + Full Restore on a
  statused full-HP creature*; *X Accuracy — Gen 1 "skip the accuracy check" flag*; *§3.1 Ether and Elixir during
  Transform or Mimic*.

### TM/HM — Move-Teach Rewards
- A reward-choice card can offer a **move a party member could legally learn** (a real Gen 1 TM-learnable move
  for that species — fainted members are eligible too, matching Gen 1's own TM-use rule) instead of an item —
  shown with its type, power, accuracy and PP. No physical TM item exists; there is nothing to hold in the bag.
- The substitution chance depends on the reward's source: 5% on a Wild/Elite battle win, 20% on a Treasure/
  Mystery node, 35% on a Boss win — always falling back to a normal item reward when no party member has an
  eligible, not-already-known move. On a Boss win the move-teach card always occupies the *second* item slot
  (never the first, which is the one that can carry the Boss-only Revive) and counts as Rare for the gold bag's
  rarity scaling.
- Picking the card opens a "Teach {move} to a Pokémon?" screen listing every current party member, each marked
  ABLE or NOT ABLE up front. **This is a roguelite QoL improvement, not a literal Gen 1 reproduction** — the real
  games let you pick any party member and only tell you *afterward* if it can't learn the move; showing legality
  before selection is a deliberate deviation, not a fidelity claim. Only an ABLE member is selectable. Choosing
  one runs the same forget-a-move flow a level-up learn uses on a full moveset; declining the screen still keeps
  the reward pick itself, just skips the teach.
- Gen 1's 5 HMs are not offered — only TM-learnable moves.
- Design detail → `ENCOUNTER_DESIGN.md` §5.1. History → `TODO_ARCHIVE.md` → *TM/HM — Move-Teach Rewards*.

### Evolution stones
- A reward card can offer a Fire, Water, Thunder, Leaf or Moon Stone, but only a stone that can evolve someone in the
  party right now. When a reward drops and no TM or Master Ball takes the slot, the roll is 3% on a Wild/Elite win, 12% on
  a Treasure/Mystery node and 15% on a Boss win.
- Picking the card opens a "Use the {stone}?" screen with every party member; only those it can evolve are selectable.
  The chosen one evolves at once, at any level, with no Allow/Cancel prompt, and can learn a move the new form learns at
  its level. Eevee's form depends on the stone.
- A fainted member can be picked. It comes back alive with the max HP it gained.
- Declining the screen loses the stone. Stones never enter the bag, and no shop sells them.
- A refresh with the screen open brings it back.
- Every Pokémon that evolves, on the field or benched, by stone or by level-up, gets an evolution screen over the battle: old
  form, white flicker, new form with its cry. Several play one after the other. When it closes, a Pokémon on the field already
  stands there in its new form.
- The evolution screen closes by itself. With reduced motion on, it skips the flicker.
- Design detail → `ENCOUNTER_DESIGN.md` §5.1, `SPRITE_PRESENTATION.md` → *The evolution screen*. History →
  `TODO_ARCHIVE.md` → *Stone evolutions*, *Evolution screen for benched members*,
  *§4.5 One evolution animation for every Pokémon*.

### Shop prices and item rarity
- Shop prices follow Gen 1's item price order: a pricier Gen 1 item never sells cheaper at the same depth. The price is
  the Gen 1 price ÷ 35, rising with run depth (+4% per depth, capped at +80%), with ±10% jitter, at least 1 ₽
  (Potion ≈ 9 ₽, Super Potion 20 ₽, Hyper Potion/Revive ≈ 43 ₽, Full Restore ≈ 86 ₽, Max Revive ≈ 114 ₽ at depth 0).
- Revive brings a fainted member back with half its max HP, Max Revive with all of it. Both can turn up in a shop; as a
  reward they appear only after a Boss.
- PP items (Ether, Max Ether, Elixir, Max Elixir) and the Master Ball are never sold in shops; they drop as loot only
  (Ether as Rare, the others as Epic).
- Item reward rarity follows the Gen 1 price: Common up to 400, Uncommon up to 1200, Rare up to 2500, Epic above.
  Every X item, Dire Hit and Guard Spec. is at least Uncommon.
- A biome keeps a Shop node only when the wallet covers the cheapest sellable healing item (Potion ≈ 9 ₽).
- The starting bag holds the cheapest item per category, ties broken by item id: four Potions, an Antidote and an
  Awakening, and an Ether.
- Design detail → `ENCOUNTER_DESIGN.md` §5.1, `DATA_IMPORT.md` §4.5.  History → `TODO_ARCHIVE.md` → *Item `Cost`
  becomes the Gen 1 price*.

## 6. Generation & presentation

### Buttons and page background (Gen 1 "Kanto Sage" skin)
- Under the Gen 1 profile the menu, move, prompt and Settings buttons, the BAG rows, the party cards and the reward
  cards are flat ink-on-fill with a thin ink border and square corners, and turn solid ink on hover or focus. A disabled
  action button is greyed out, under any skin. The page and the battle menu area are plain, with no dot texture.
- Prompt titles, names and buttons are bold without wide letter spacing, and sub-lines are smaller dim print. Type badges in
  prompts are square.
- The title screen, mode choice, Story intro, starter select and Settings share that look on a plain page, without grid lines. CONTINUE and NEW GAME
  look the same and are the same size, CONTINUE first. The chosen starter card has an inner ink ring; a load error is
  dark red.
- The Settings page has BACK at the top left, the title centred, and its rows in one box: label left, control right.
- Battle text is bold. At 720px wide and below the command menu is more compact, so all four commands and QUIT stay in view.
- Design detail → `GENERATION_PROFILE.md` §7.3.  History → `TODO_ARCHIVE.md` → *§4.3 Tidy look, step 1: shared panel
  style*, *§4.3 Tidy look, step 2: battle screen*, *§4.3 Tidy look, step 3: prompts*, *§4.3 Tidy look, step 4: title,
  starter select, Settings*, *§4.3 Tidy look, step 5: map and encounter path*.

### Level-up and move-learned jingle
- Gen 1's level-up jingle (about 2.2 seconds) plays with each "grew to level" line, on the field and benched, and with
  each "learned" line from a level-up, an evolution or a TM/HM. It follows the volume setting.
- A declined move, a forgotten move and Mimic are silent.
- The game waits for the jingle to end before the next line, prompt or jingle, also when muted. The level-up stat panel
  opens as the jingle starts.
- Design detail → `SPRITE_PRESENTATION.md` §1.7.  History → `TODO_ARCHIVE.md` → *§4.5 Level-up and move-learned jingle*.

### Stat-change arrows
- When a stat rises or falls in battle, an arrow slides over that Pokémon just before the log line: red and up for a
  rise, blue and down for a fall, two arrows for a change of two or more stages.
- One short sound plays with it, rising or falling. It follows the volume setting.
- Several changes play one after the other. A change that fails (a stat at its limit, Mist) and Haze show and sound
  nothing.
- With reduced motion the arrow fades where it appears.
- Design detail → `SPRITE_PRESENTATION.md` §1.8.  History → `TODO_ARCHIVE.md` → *§4.5 Stat-change arrows*.

### Level-up stat panel (Gen 1 "Kanto Sage" skin)
- Under the Gen 1 profile, the level-up stat panel (shown on a level-up, bottom-right, stacked above the party
  strip and player nameplate without covering them, until the player's next click) renders as an ink-on-fill box with the same double-line frame as the battle
  log: square corners, no drop shadow, `--ks-*` palette colours only.
- The title reads `LEVEL UP!` on its own line, with the creature's `NAME · Lv N` in a dim sub-line beneath it.
- The panel lists four rows, ATTACK, DEFENSE, SPEED, SPECIAL, in that order, with no HP row; the rows come from the
  generation's presentation (`levelUpRows`). Each row shows the gain in bold ink (`+N`) and the new total in the dim
  tone (Gen 1's own box shows totals only; the gain is ours). The panel's content, position and dismissal are the same
  as with no generation skin.
- When several creatures level from one win, none replaces another: up to three get a panel each, side by side, and four or
  more share one panel with a line per creature (name, level, then gain and total per stat). They stay up behind a
  prompt, and the player's next click anywhere on the battle screen closes them all, a greyed-out button
  and a prompt's answer included (while a prompt is open, Enter and Escape count too). Until then they can cover part of the next foe.
- With no generation profile applied, the panel keeps its original dark look.
- The NICKNAME modal (starter pick and acquisition) wears the same double-line frame under the Gen 1 profile:
  ink title, dim sub-line, text input on the fog tone with an ink border and a thickened focus ring; OK / CANCEL
  use the skinned action buttons. With no profile applied it keeps its original dark card.
- The EVOLUTION prompt and the POKÉ CENTER (recovery) modal wear the same double-line frame under the Gen 1
  profile, with ink title, sub-line and sprite glow; their buttons use the skinned action buttons. With no
  profile applied they keep their original dark card.
- The MOVE-REPLACEMENT prompt (learning a move with a full moveset) and the GAME OVER card wear the same
  double-line frame under the Gen 1 profile, with ink title, dim sub-line and ink text. GAME OVER is ink-only
  (no red accent; the greyed faint sprite carries the beat). With no profile applied they keep their original
  dark cards, including the red game-over styling.
- The forget-a-move box (its list and YES/NO confirm) and Mimic's "Which technique?" box sit in the middle of the battle
  screen, on the same backdrop as the other prompts. History → `TODO_ARCHIVE.md` → *§4.5 Centre the forget-a-move box*.
- The ACQUISITION offer (themed draft / boss catch / gym reward / Master Ball), including its "release which member" picker and
  release confirmation, wears the same double-line frame under the Gen 1 profile: ink title, dim sub-line, ink
  question, no violet accent. The swap buttons are ink-bordered and invert on hover/focus; the lead (who can't be
  released) is dimmed. Type badges keep their own colours. With no profile applied it keeps its original violet
  card.
- The REWARD pick (pick-1-of-3 after a win / Treasure / Mystery) and the SHOP wear the same double-line frame
  under the Gen 1 profile: ink title and sub-line, plain ink-on-fill cards/rows, and ink-bordered
  buttons that invert on hover/focus. The price of an item the player can't afford is dim but readable. Rarity shows
  as a coloured tag chip carrying the rarity word (Common grey, Uncommon green, Rare blue, Epic purple) — the one
  colour exception; every other accent (gold bag, Quick Heal, move-teach, card/row borders) is ink. With no profile
  applied they keep their original dark gold-accented cards with rarity-coloured borders.
- The roster pickers — the LEAD choice, the forced SWITCH-IN, the TM-teach target modal and the PC, plus the in-battle
  SWITCH menu — render party members as cards. Under the Gen 1 profile the modals
  wear the same double-line frame; the cards are plain and ink-bordered, and invert on hover/focus. The
  current lead carries an inner ink ring (with its "current"/"OUT" word), fainted members are greyed and can't be picked as lead or sent in, and a member
  who can't be chosen (e.g. TM "NOT ABLE") is dimmed and does not invert. The HP bar keeps its green/yellow/red
  thresholds. With no profile applied they keep their original dark sky-accented cards.
- In the SWITCH menu the cards scroll when they don't all fit and BACK stays in view; at 720px wide and below they
  stand two to a row.
- History → `TODO_ARCHIVE.md` → *§5 No fainted lead between places*.
- The ENCOUNTER overlay — the compact corner peek, the pinned full-screen Run Map (RUN MAP title, island/biome
  names, close ×, Town Map, "Encounter Path" ladder, legend) and the node ladder — wears the Gen 1 profile as a
  framed full-screen window (double-line frame, plain ground; the peek is a plain boxed card). Only the map's terrain
  has the dot texture. Ladder tiles are plain ink-bordered squares with bold labels; completed nodes are in dim print
  that stays readable; the current node is an inverted block
  with the ◄ marker. Node kinds are told apart by glyph and label only — no red
  Boss or pink Poké Center accent. The type pills in the Town Map caption are light with an ink border; their
  icon frames keep the type colour. MAP and × turn solid ink on hover or focus. On a short window the peek's rows are
  more compact, so the whole path shows. The route prompt has the same square frame, title and dim sub-line as the other
  prompts. With no profile applied the overlay keeps its original dark deep-night map
  with gold, red and pink accents.
- Design detail → `GENERATION_PROFILE.md` §7.3.  History → `TODO_ARCHIVE.md` → *Generation Profile 4d+ ·
  Level-up stat panel — Kanto Sage skin*, *The level-up box lists Gen 1's four stats*, *Level-up boxes replace each other*,
  *§4.3 Tidy look, step 5: map and encounter path* (the encounter overlay and route
  prompt).

### Battle nameplates, log and move menu
- Either side's HP bar is full and without numbers until the real HP is known; a refresh between fights brings back your Pokémon's real HP.
- HP and XP changes slide. At a level-up the XP bar fills to the end, jumps to empty, then fills to the leftover XP.
- When another Pokémon takes the field, its bars jump to its own values: HP at once, your XP bar when the next turn starts.
- Under the Gen 1 profile the nameplates are ink-bordered boxes on the fill tone; a status badge replaces the level
  (see the status badge bullets in §2).
- Under the Gen 1 profile the battle log colours its lines: super effective green, not very effective dimmed, no effect
  red, loot dark gold, events blue.
- A faint line with a tiny "Turn 3" at its right end marks where each turn of a battle starts in the log. Screen readers
  skip it. Gen 1 has no such marker.
- Each move in the FIGHT menu shows its name, type, PP (red when low) and, where they apply, power, a STAB tag and a ×N
  effectiveness pill against the current foe, in a 2×2 grid. Under the Gen 1 profile power reads as plain ink (`POW 85`),
  STAB is an outlined tag and the tags are square; at 520px wide and below the moves stack in one column.
- Design detail → `GENERATION_PROFILE.md` §7.5; the turn divider → `FRONTEND_PLAN.md` → *The turn divider*.  History →
  `TODO_ARCHIVE.md` → *§4.3 4d+ · Battle HUD and move select: Kanto Sage pass*, *§5 No made-up HP at the start of a run*,
  *§4.5 Turn divider in the battle log*, *§4.5 Turn divider on turn 1* and *§4.5 A full bar empties at once*.

### Party strip
- Once the party has more than one member, a row above the player's nameplate shows each one's sprite, level and HP bar
  (green, yellow or red by HP left). It is read-only, and six members fit on one row. A transformed member keeps its own
  sprite here and in CHECK POKEMON's picker.
- The lead is marked LEAD. A benched member with a status shows PSN, BRN, PAR, SLP or FRZ (bad poison reads PSN); at
  0 HP it shows FNT and its sprite is greyed out.
- Under the Gen 1 profile each member is an ink-bordered box on the fill tone, with no grain; the lead has an inner ink
  ring, and the HP bar is outlined. With no profile applied the chips keep their original dark look.
- Design detail → `GENERATION_PROFILE.md` §7.5.  History → `TODO_ARCHIVE.md` → *§4.3 4d+ · Party strip: Kanto Sage skin*,
  *§4.3 CHECK POKEMON during Transform, Conversion or Mimic*.

### Loot popup and reward line
- When a reward is granted (a battle win, or a Treasure or Mystery node), a FOUND popup over the field shows its items
  and gold for 2.8 seconds. It never blocks input. An empty reward raises no popup.
- The battle log prints the same reward in the loot colour (dark gold under the Gen 1 profile, yellow without a skin): "Found X!" after a battle, "The treasure held X!" or "The mystery
  held X!" at a node. Item names read as on the other screens (HYPER POTION) and gold reads `120₽`.
- Under the Gen 1 profile the popup is one ink-bordered box on the fill tone, all ink, and only fades in and out. With
  no profile applied it keeps gold and green chips that drift upward (with reduced motion on, it only fades).
- Design detail → `GENERATION_PROFILE.md` §7.5.  History → `TODO_ARCHIVE.md` → *§4.3 4d+ · Loot popup: Kanto Sage skin*.

## 7. Web / session layer

### Dev Mode (dev-only — off in production)
- The server flag `DevMode:Enabled` (env `DevMode__Enabled`) gates all dev features; it defaults on in the
  Development environment and off in Production. Every dev endpoint returns 404 when it is off.
- `GET /api/dev/status` reports `{ enabled }`; the Settings panel shows a "Dev mode" toggle only when the server
  reports enabled. The choice persists per browser (default off), and a "DEV" badge shows in the HUD while on.
- With dev mode on, the enemy nameplate shows the foe's HP as numbers (`83/120`) beside the bar, from each foe's first turn on.
- With dev mode on, clicking/tapping the enemy nameplate in battle opens a read-only CHECK POKEMON sheet for the
  foe (species, level, HP, stats, DVs, Stat-Exp, status, moves + PP, and a STAGES line on the STATS page listing each non-zero stat stage; no party
  picker, EXP, ID No. or OT) via `GET /api/dev/{gameId}/enemy` (404 if no enemy is active yet). Unlike your own sheet, it shows
  the foe as it is fighting, copies included; a transformed foe's stat bars still describe its original Pokémon.
- With dev mode on, damage ranges are shown: the combat log prints `took 37 damage (32–38)!` (an exact amount
  prints one number), each fight-menu move button has a DMG line, and every CHECK POKEMON move row (player and
  dev enemy sheets) has a DMG entry. Ranges are non-crit (a crit's actual damage can exceed the printed range)
  and measured against the current foe; fixed/level-based moves show one number, OHKO = foe's HP, Super Fang =
  half the foe's HP; a move the foe's type stops shows 0 (Horn Drill into a Ghost); status moves show none.
  While your Pokémon is transformed, converted or using a Mimic copy, its sheet gives a range only for a move it can use
  right now, worked out with its current stats and types.
  Menu ranges come from `GET /api/dev/{gameId}/damage-ranges`; with dev off the server never sends them.
- Test support: with dev mode enabled server-side, a seeded start with `?forceDraft=1` makes every win offer a
  themed draft (cadence and roll skipped; the fought-pool limit still applies), one with `?masterBall=1` starts with
  a Master Ball in the bag, and one with `?forceStone=1` puts a stone card on every reward while the party can use one.
  All are ignored when dev mode is off.
- Test support: with dev mode enabled server-side, the hub method `DropConnection` cuts the caller's transport so
  the client reconnects as after a network blip; with dev mode off it throws a `HubException`. The browser offers it
  only to the E2E suite (`window.__cgHub`).
- Design detail / rationale → `TODO_ARCHIVE.md` → *Dev Mode* (no separate design doc); `DropConnection` →
  `RECONNECT_RESILIENCE.md` R1d-f and `TODO_ARCHIVE.md` → *§2 R1d-f*; foe HP numbers → `TODO_ARCHIVE.md` →
  *§4.6 Dev Mode shows the foe's HP numbers*.  History → same entries.

### Session resume (refresh/reopen survival)
- Refreshing, closing/reopening the tab, or reloading a bookmarked `/battle` URL during a run does not lose it:
  the client persists the active run's `gameId`/species/level/generation/mode to `localStorage` on run start, and
  the page reattaches to the same server-side run on reload.
- The Title Screen shows a `▶ CONTINUE STORY — {name} (Lv {level})` button (or `CONTINUE SANDBOX`, by the run's mode)
  whenever a persisted run exists, alongside NEW GAME. It names the run's current lead (its nickname if it has one) as of
  the last party update the client played; a run saved without one shows its starter's species and level.
- A reconnect during an active run restores full interactivity within the server's 60-second reconnect grace
  window — battle state (enemy/player sprite, HP, move list) when mid-fight, plus the Town Map overlay and the
  current biome's encounter ladder, each re-sent from whatever the server still has live.
- The server re-sends its live state on every (re)connect, including a brief network blip with the page intact; the
  client ignores the repeat, so a blip shows no second "A new challenger approaches!" line, no enemy re-slide, and
  no duplicated route path or moved map pin.
- A battle the player fled is not revived by a later reconnect (no stale move menu).
- If the run can no longer be resumed (grace window expired, or the server no longer knows the `gameId`), the
  player is bounced to the Title Screen with a "Couldn't connect to the run — it may have expired." notice,
  instead of hanging on "Connecting…".
- Opening `/battle` with no persisted run (a cold visit, a cleared run) bounces to the Title Screen with a "No run
  in progress." notice, instead of hanging on "Connecting…".
- A Title Screen notice shows once; reloading the Title Screen does not bring it back.
- Double-clicking the starter nickname OK, or pressing Enter on it as well, starts one run, not two.
- If the server-side run crashes mid-run, the client is told: it clears the persisted run and bounces to the Title
  Screen with a "The run hit an unexpected server error and ended." notice, instead of sitting on its last screen.
- Blocking prompts (reward, shop, acquisition, PC, etc.) render above the pinned Run Map, so the map never hides one.
- A run's persisted entry is cleared when the run ends normally or the player quits — neither offers a stale
  Continue afterward.
- A modal answer sent during a reconnect window is not lost: if the client's connection rejects the send, the
  modal re-opens; two quick answers in the shop or the PC (BUY then LEAVE, STORE then DONE)
  are both honoured, in order.
- A refresh or network blip while a blocking prompt is open (route choice, shop, reward, recovery, acquisition,
  PC, lead choice, switch-in, move replacement, and the rest) brings the same modal back, and answering it continues
  the run. A prompt already answered does not come back; a reopened shop shows the current gold, and a
  reopened PC the current party and stored Pokémon. After a blip the
  recovery, move-replacement and evolution prompts do not write their intro lines to the log a second time.
- A refresh keeps the whole route trail and the ladder pin on the node in progress (the Rest cap while a Poké Center
  prompt or its PC is open), the boss's "VS Trainer …" framing in a boss fight, and the current lead's sprite on the field and
  on the game-over card (also after an in-battle switch, evolution or lead change). A blip changes none of these.
- Opening the same run in a second window moves it there: the first window stops its connection and shows only a
  blocking "This run is now open in another window" panel, with no actions, and can't be played. The second window
  plays on, and the saved run is untouched by the first window. A plain refresh or blip of a single window never shows the panel.
- **Not covered:** an old window that is mid-blip at the moment of a takeover misses the panel, and its automatic
  reconnect takes the run back. A prompt raised mid-battle (move replacement after a level-up, switch-in after a faint) shows the
  battle's last known HP behind it after a refresh, until it is answered; the fainted creature's HP is right (0), but
  other HP changes of that last turn show their pre-turn values. The Continue card's lead is as of the last party
  update the client played, so a tab closed mid-animation can show the lead of the update before.
- Design detail → `ARCHITECTURE.md` §2.7 (Web session lifecycle). History → `TODO_ARCHIVE.md` → *Session Resume
  — refresh/reopen-safe `gameId` persistence*, *§2 R1d-a — an open blocking prompt is replayed on reconnect* and
  *§2 R1d-d — a refresh keeps the route trail…*, *§2 R1d-e — a blip no longer re-logs a prompt's intro* and
  *§2 R1d-c — a second window takes the run over* and *§5 The Continue card shows the starter's species*. Design → `RECONNECT_RESILIENCE.md`.

### Client navigation and input
- Space as well as Enter selects a starter card.
- BACK on Settings returns to the previous in-app page; opened cold (a direct visit or reload), it goes to the
  Title Screen.
- Design detail → none.  History → `TODO_ARCHIVE.md` → *§7.6 V13 — Phaser resize/entry pacing and frontend nits*.

### Modal keyboard focus
- With a prompt or panel open, Tab and Shift+Tab cycle only inside it and wrap from the last control to the first; the rest of
  the screen is inert.
- A prompt takes focus on its first control when it opens, unless it already placed focus itself (nickname, route choice).
- When a prompt closes, focus goes to the next open prompt if there is one, otherwise back to the control that had it.
- With two prompts open, the one rendered last is active; Settings always renders last, so it stays on top of a run prompt or
  the game-over overlay and the prompt takes focus when Settings closes.
- The battle log is a polite live region (`role="log"`, `aria-live="polite"`).
- The pinned Run Map is a modal too: Tab and Shift+Tab cycle inside it, its close button takes focus on open, the rest of the
  screen is inert, and Escape closes it and returns focus to the MAP toggle. A prompt arriving over it takes focus and hands it
  back when it closes. The corner peek is not a modal.
- Escape acts only on the topmost overlay: with a prompt over the pinned map it leaves the map open, and with Settings over a
  dismissable prompt it closes only Settings.
- Escape acts as B, once per press (a held key's auto-repeat is ignored), on the step showing: evolution → cancel; shop → leave; PC → done;
  acquisition offer → decline, swap picker → back, release confirm → no; nickname → no nickname; move replacement → the forget list
  opens "Stop learning X?" and either confirm → no; move-teach picker → opens "Don't teach X?" and its confirm → no; stone picker → opens "Don't use the X?" and its confirm → no; Poké Center → skip.
- Escape does nothing on the route, reward, lead, switch-in and Mimic prompts. A backdrop click never answers a prompt.
- Design detail → `FRONTEND_PLAN.md` → Modal focus.  History → `TODO_ARCHIVE.md` → *§5 Modal accessibility*, *§5 The
  pinned Run Map has no focus trap* and *§5 The pinned map's Escape fires under a prompt*, *§4.5 Escape = B*.
