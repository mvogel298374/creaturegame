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
  gen-variable surface · Gen 1 source of truth · data vs runtime · the quirk the tests assert · dependencies*.
- **Gate 2 — nothing is done until `docs-cleanup` has run last.** A finished item is removed from this file (its
  record moves to the archive) by that agent, not by hand; the pre-commit hook blocks a commit without its stamp.

---

## 1. Now / next — ranked by cost-to-benefit and unblocking value

Ranked within each tier; the tiers run from the shortest path to a greenlight to the longest. ✅ Ready · ⚠️ every
gap has drafted text, awaiting your confirmation · ✗ gaps remain.

**Code groups** (user ruling 2026-11-15): items that touch the same code are tackled together, so one pokered read or
design pass serves the group. Groups 2 (end-of-turn residual phase), 3 (hit test and accuracy) and 4 (damage formula) are finished and archived.

| # | Group | Code | Items |
|:-:|:--|:--|:--|
| 7 | Battle text and seams | `timeline.ts`, the console emitter, `GENERATION_SEAMS.md` | Inline rules, groups A–H · Binding and miss lines |
| 8 | Battle presentation | `BattleScene`, the event wire | Move animations · Sprite FX · Fly/Dig sprite stays on screen · Text feel |
| 9 | Acquisition and items | `ItemEffects`, `RewardCalculator`, evolution | Catch · Unsold-item rule · Stone evolutions |
| 10 | Run loop and progression | `RunDirector`, `EncounterFactory` | Progressive difficulty |
| 11 | Client UX | modals, Title, the level-up panel | Continue card species · `RunFaulted` handler test · Level-up panel · 4d+ surface catalog |
| 12 | E2E and CI | `e2e/`, workflows, scripts | CI E2E + fast suites before deploying · `voluntary-switch` slow · evolution nameplate · Tighten two specs · E2E helper dedup · Play helper hang (four wait only on one E2E session) |
| 13 | Importer and data model | `PokeApiConnector`, schema | §4.4 multi-generation data model |
| 14 | Tooling and docs | `.claude/`, README, hooks | Agent profiles → skills · User docs · Pre-commit hook gaps · `npm audit` · Dev Mode next features · Abuse protection |
| 15 | Gen 1 move bugs from the inline-rules audit | `LockInMechanics`, `AttackAction`, `MoveEffects` | Bide · Rage · Two-turn PP · Psybeam and Confusion · Silent failures |

**A. Confirm the drafted lines, then Ready**

| Item | Cost | Ready? | Next step / what it unblocks |
|:-----|:----:|:-------|:-----------------------------|
| **Psybeam and Confusion confuse through a Substitute** (§3.1) | S | ⚠️ all drafted | Your confirmation. Settles rule D8. |
| **Five moves fail without a line** (§3.1) | S | ⚠️ all drafted | Your confirmation. |

**B. A design pass first** (central engine code: both gates; each pass is shown to you)

Ruling 2026-12-03: the bugs go ahead of the seam work, and the rule groups follow in the order below.

| Item | Cost | Ready? | Next step / what it unblocks |
|:-----|:----:|:-------|:-----------------------------|
| **Bide releases a turn early and starts without its line** (§3.1) | S–M | ✗ 2, rest drafted | Design pass. |
| **Rage builds on too few hits, and a raging player drops a flinch** (§3.1) | S–M | ✗ 2, rest drafted | Design pass. Settles rules A6 and E12. |
| **Two-turn moves pay PP on the charge turn** (§3.1) | S | ✗ 2, rest drafted | Design pass. Settles rule C4. |
| **Binding and miss lines follow pokered's text** (§3.1) | S | ✗ 2, rest drafted | Your text ruling of 2026-12-03 unblocked it; the design names the members. |
| **Inline rules B: Haze** (§3.1) | S–M | ✗ 2, 3, 6 | Design pass; also rewords the docs that allow inline rules. |
| **Inline rules A: status and pre-move checks** (§3.1) | M | ✗ 2, 3, 6 | Design pass. |
| **Inline rules D: screens, Mist, Focus Energy, Substitute** (§3.1) | M–L | ✗ 2, 3, 4, 6 | Design pass. |
| **Inline rules F: copying moves, Struggle, single moves** (§3.1) | M–L | ✗ 2, 3, 4, 6 | Design pass. |
| **Inline rules C: lock-in moves** (§3.1) | M | ✗ 2, 3, 6 | Design pass; after the Bide, Rage and two-turn PP fixes. |
| **Inline rules E: damage** (§3.1) | M–L | ✗ 2, 3, 4, 6 | Design pass; one member per whole calculation. |
| **Inline rules G: turn order** (§3.1) | S–M | ✗ 2, 3, 4, 6 | Design pass. |
| **Inline rules H: residual damage and battle items** (§3.1) | M | ✗ 2, 3, 4, 6 | Design pass. |

**C. Needs a `/plan` or a verify slice**

| Item | Cost | Ready? | Next step / what it unblocks |
|:-----|:----:|:-------|:-----------------------------|
| **CI E2E step** (§6) + **Run the fast suites before deploying** (§7.1) | M + M | ✗ 1, 2, 6, 7 | Design together; the only automatic E2E coverage. |
| **Catch / Poké Ball effect** (§4.1) | L | ✗ 1, 2, 3, 4, 6 | Pair with the unsold-item rule (§3.2), which the first 0-priced Ball triggers. |
| **Stone evolutions** (§4.1) | M | ✗ 1, 2, 4, 5, 6, 7 | Waits on the acquisition design (how stones enter a run). |
| **Progressive difficulty** (§4.2) | L | ✗ 1, 2, 4, 6, 7 | |
| **The unsold-item rule keys on price, not category** (§3.2) | S | ✗ 1, 2 | A design pass picks the rule; pair with Catch, which first puts a 0-priced Ball in the pool. |
| **Dev Mode — next features** (§4.6) | M | ✗ 1–7 | "Force the first enemy" would speed the two slowest specs. |
| **Agent profiles → project skills** (§4.6) | M | ✗ 2 | |
| **Generation Profile 4d+ surface catalog** (§4.3) | L | ✗ 1, 2 per surface | Each surface its own mini-plan with you. |
| **Move-specific attack animations** (§4.5) | M | ✗ 1, 2, 6, 7 | Folds in Sprite FX §3.4. |
| **Text feel — typewriter + menu blips** (§4.5) | M | ✗ 1, 2, 4, 6, 7 | |
| **A Fly or Dig user's sprite stays on screen** (§4.5) | S–M | ✗ 1, 2, 4, 6 | Filed 2026-11-09. Needs a wire signal and a `BattleScene` handler. |
| **Sprite presentation FX** (§4.5) | S–M | ✗ 1, 2, 6 | A joint sketch session; the §3.1 `pixelArt` check could go first as its own S item. |
| **Pre-commit hook: staged snapshot; dotnet path** (§7.1) | M + S | ✗ 1, 2, 6 each | |
| **User documentation** — `/help`, README, Gen 1 explainer (§4.7) | M | ✗ 1, 2 | |
| **Multi-generation data model** (§4.4) | L | ✗ 1, 2, 6, 7 each | Waits on a Gen 2 sprint `/plan`. |

**D. Investigate or verify first**

| Item | Cost | Ready? | Next step |
|:-----|:----:|:-------|:----------|
| **Dependencies — `npm audit`** (§7.2) | S | ✗ 1, 7 | Re-run `npm audit`; the bumps need your E2E run. |
| **The client `RunFaulted` handler is unpinned** (§6) | S | ✗ 1, 2, 7 | Choose: extract the handler logic, or test it in place. |
| **E2E play helper hangs on an open move grid** (§6) | S | ✗ 2 | Confirm the trigger from the trace. |
| **Level-up panel follow-ups** (§4.3) | S | ✗ 4 | Verify pokered's level-up stats box. |
| **`voluntary-switch.spec.ts` is still slow** (§6) | S | ✗ 1, 7 | Investigate; likely waits on Dev Mode "force the first enemy". |
| **The Continue card shows the starter's species** (§5) | S–M | ✗ 1, 2, 6 | Needs a persisted-shape change. |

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
  found seven gaps, filed as the five entries below (ruling 2026-12-03: ahead of the seam work). All are
  source-confirmed and were not run; each fix starts with a failing test.
- **Bide releases a turn early and starts without its line — S–M, ✗ not Ready.** pokered sets Bide's counter to 2–3 on the
  first turn and first counts it down on the second, so the release comes on the 3rd or 4th turn (`effects.asm:764-789`,
  `core.asm:3498-3500`). Ours rolls 2–3 (`Gen1BattleRules.cs:210`) and counts down on the first turn too
  (`LockInMechanics.cs:211-226`), so it releases on the 2nd or 3rd: the Thrash bug fixed 2026-11-03. The first turn also
  prints only "is storing energy!" and is not recorded as the last move (`AttackAction.cs:121-129`), so Mirror Move
  can't copy Bide until the release.
  **DoR:** ✗ gap **2** (design pass: the line seam and the order in `OnCommit`). *Drafted:*
  - 1: Bide releases on its 3rd or 4th turn. Turn 1 prints "used BIDE!" and records the move; store turns print nothing;
    the release prints "unleashed energy!" and no "used" line. A foe's Mirror Move copies Bide from turn 1 on.
  - 3: the length stays on `RollBideTurns`. Which line a store turn prints is a new member: Gen 2 prints "storing
    energy!" (pokecrystal `move_effects/bide.asm:65-67`).
  - 4: the cites above, and `used_move_text.asm:9-19` for the record.
  - 5: runtime and client text; `DATA_IMPORT.md:187` says "2–3 turns" and is corrected.
  - 6: full battles for the forced low and high rolls, the three lines, and Mirror Move against a storing foe, with a
    `TestAltProfile` row for the store line.
  - 7: none.
- **Rage builds on too few hits, and a raging player drops a flinch — S–M, ✗ not Ready.** pokered runs
  `HandleBuildingRage` after every strike of every landed attack while the target has HP, with no Substitute check, and
  after a missed Explosion (`core.asm:3222-3251`, `:4913-4953`). Ours builds once per attack, only from a Standard or Drain
  hit or a binding replay, and never through a Substitute (`AttackAction.cs:747-749`, `:848-854`). So Seismic Toss, Sonic
  Boom, Super Fang, Psywave, Counter, Explosion and Bide's release build nothing, and Double Kick builds once, not
  twice. Separately, pokered skips the flinch reset while the **player** is raging (`core.asm:293-300`), so a flinch
  from a slower foe costs the player's next turn; ours clears both sides' flinch at turn end (`Battle.cs:237-240`).
  **DoR:** ✗ gap **2** (design pass: one build call after each strike; the player-only flinch). *Drafted:*
  - 1: each landed strike builds Rage once while the target has HP, a soaked strike and a missed Explosion included; a
    raging player flinched by a slower foe loses its next turn, a raging foe doesn't.
  - 3: which hits build Rage, and whether a raging side keeps its flinch, are members. Gen 2 also builds on every
    strike and has no Substitute check, but builds a counter, not Attack (pokecrystal `effect_commands.asm:2422-2449`);
    it skips the flinch reset only for a recharge (`core.asm:581-589`).
  - 4: the cites above.
  - 5: runtime only.
  - 6: full battles for Double Kick, Seismic Toss, Counter, a soaked hit, a missed Explosion and the player's and the
    foe's flinch, each with a `TestAltProfile` row.
  - 7: none. It settles rules A6 and E12 below. "Rage is building!" stays with the binding and miss lines entry.
- **Two-turn moves pay PP on the charge turn — S, ✗ not Ready.** pokered's charge turn leaves before `DecrementPP`, and the
  release pays (`core.asm:3102-3122`), so a charge lost to full paralysis or a confusion self-hit costs nothing
  (`:3459-3464`). Ours pays on the charge turn (`AttackAction.cs:116-118`).
  **DoR:** ✗ gap **2** (design pass: where the release pays, for a called move too). *Drafted:*
  - 1: Fly, Dig, Solar Beam, Razor Wind, Skull Bash and Sky Attack pay 1 PP on the release and none if the charge is lost.
    A Fly called by Metronome or Mirror Move pays from the calling slot on the release (`ReloadMoveData` gives the
    caller's PP back, `:4995-5010`, `:5043-5072`).
  - 3: one member for the paying turn; Gen 2 pays on the charge turn (pokecrystal `data/moves/effects.asm:1193-1197`).
  - 4: the cites above.
  - 5: runtime only.
  - 6: PP after the charge, after the release and after a paralysed release, and the Metronome case, with a
    `TestAltProfile` row. `TwoTurnMoveContractTests.ChargesFirstTurnThenStrikes` keeps its total; its comment changes.
  - 7: none. It settles rule C4 below.
- **Psybeam and Confusion confuse through a Substitute — S, ⚠️ awaiting your confirmation.** pokered's
  `ConfusionSideEffect` has no Substitute check (`effects.asm:1115-1119`), so the side effect lands while the decoy
  holds; a hit that breaks it cancels the effect (`core.asm:4895-4901`). Ours stops at any Substitute
  (`MoveEffects.cs:629`), and `GEN_DIFFERENCES.md:553` says the same.
  **DoR** *(drafted)*:
  - 1: a Psybeam or Confusion whose 10% roll lands confuses a target whose Substitute survives the hit, and not one whose
    Substitute it breaks.
  - 2: no design pass; one member read in `ConfuseEffect`, beside the break check the other effects use.
  - 3: whether a Substitute stops secondary confusion: Gen 1 no, Gen 2 yes (pokecrystal `effect_commands.asm:5742-5743`).
  - 4: the cites above.
  - 5: runtime only; `GEN_DIFFERENCES.md:553` is corrected.
  - 6: a holding and a breaking decoy for both moves, with a `TestAltProfile` row.
  - 7: none. It settles rule D8 below.
- **Five moves fail without a line — S, ⚠️ awaiting your confirmation.** Reflect, Light Screen, Mist and Focus Energy used
  again while already up, and a Disable on a target that already has a disabled move or has no PP left, print nothing
  here (`MoveEffects.cs:234-246`, `:285`, `:300`, `:315`, `:331`). pokered prints "But it failed!" for all five
  (`move_effects/reflect_light_screen.asm:29-33`, `mist.asm:14-15`, `focus_energy.asm:14-17`, `effects.asm:1299-1303`,
  `:1338`, `:1365-1368`).
  **DoR** *(drafted)*:
  - 1: each of the five prints "But it failed!" and changes nothing. Focus Energy after a Dire Hit fails too, since both set
    one flag.
  - 2: no design pass; one member naming the line, through `MoveFailureEvents.For`.
  - 3: the line. Gen 2 prints "But it failed!" too (pokecrystal `move_effects/mist.asm:11-13`, `focus_energy.asm:11-13`,
    `disable.asm:69-70`, `effect_commands.asm:6186-6188`); it goes on the seam under `generation-seams.md` rule 4.
  - 4: the cites above.
  - 5: runtime only; the event and its text exist.
  - 6: each of the six failures prints the line and leaves the state alone, with a `TestAltProfile` row.
  - 7: none.
- **Binding and miss lines follow pokered's text (found 2026-11-13, binding continuation item; read-confirmed, not
  run) — S, ✗ not Ready.** Starting a trap prints "<foe> was squeezed by WRAP!" (`timeline.ts` and
  `ConsoleBattleEventEmitter.cs`, `BindingStarted`); pokered's `TrappingEffect` prints nothing (`effects.asm:1081-1104`),
  and since that item the line also shows on the Ghost lock's first turn. Every miss prints "<user>'s <MOVE> missed!"
  (`timeline.ts`, `MoveMissed`); pokered prints "<user>'s attack missed!" (`data/text/text_2.asm:1122-1125`).
  **Merged in (ruling 2026-11-21): Mirror Move's failure line** (found by `requirements-review`, Metronome item). A
  Mirror Move with nothing to copy emits `MoveMissed` ("<user>'s Mirror Move missed!", `AttackAction.cs:165`,
  `timeline.ts:842-845`); pokered's `MirrorMoveCopyMove` prints "The MIRROR MOVE failed!" (`_MirrorMoveFailedText`).
  Metronome can now call Mirror Move, so this shows there too.
  **Merged in (ruling 2026-11-27): Rage's build line** (found by `requirements-review`, staged-stats item C). Below
  +6, each Rage build prints "Rage is building!" before the rise (`BuildingRageText`, `core.asm:4941-4943`); ours
  prints only the Attack rise.
  **Merged in (ruling 2026-12-03): Counter's and Dream Eater's failure lines.** Both emit `MoveMissed`; pokered prints
  "<user>'s attack missed!" for both (`PrintMoveFailureText`, `core.asm:3718-3736`), so the miss line covers them.
  **Text ruling 2026-12-03:** the seam picks which line prints, and the client and the console emitter hold the words,
  as `HitLineWording` and `MoveFailureAnnouncement` already do.
  **DoR:** ✗ gap **2** (the design names the members). *Drafted:* 1: a trap starts with no line, a miss reads "<user>'s
  attack missed!", a failed Mirror Move reads "The MIRROR MOVE failed!" and a Rage build prints "Rage is building!"; the
  `BindingStarted` event stays, since state and tests use it. 3: which line prints in each of the four cases; Gen 2's
  trap does print a start line (pokecrystal `effect_commands.asm:5645-5664`). 4: the cites above. 5: runtime only (rules,
  client and console text). 6: timeline tests pin each line, and a `TestAltProfile` row flips each member. 7: none; the
  text ruling is made.

#### Inline battle rules behind seams (user rulings 2026-10-31 and 2026-12-03)

Battle logic gets full generation separation: a rule goes on a seam even when the generations checked agree. The audit
slice (done 2026-12-03, read-only, nothing run) found **56 rules still written inline**; at least 15 differ in Gen 2.
Rulings 2026-12-03: one entry per group, worked in the order B, A, D, F, C, E, G, H after the five bug entries above; each
gets its own design pass and greenlight.

**DoR shared by every group.** *Confirmed by the rulings:* 1: each rule in the table is reached through a seam member, Gen 1
behaviour is unchanged (the existing suites stay green), a test shows a `TestAltProfile` override changing each outcome, and
no doc row for the group says "inline". 5: runtime only. 7: none beyond the order. *From each design pass:* 2 and 3 (the
members), 4 where a Gen 1 cell says "(unchecked)", and 6 (the tests by name). A pass also fills the group's unchecked
Gen 2 cells.

**Cites.** Gen 1 is pret/pokered, Gen 2 pret/pokecrystal. `effects` = `engine/battle/effects.asm`, `core` =
`engine/battle/core.asm`, `ec` = pokecrystal `engine/battle/effect_commands.asm`, `me/` = `engine/battle/move_effects/`.
"(unchecked)" means not read yet. Our line numbers are as of `cc71b41`.

**Inline rules B: Haze — S–M, ✗ not Ready** (gaps **2, 3, 6**).
This group goes first, so it also rewords the docs that still allow inline battle rules in general:
`GENERATION_SEAMS.md:341` and `:345` (§5.0), `DEFINITION_OF_DONE.md:27-28`, `.claude/agents/pr-review.md:61` and
`ARCHITECTURE.md:110`. The waivers (§9) stay as the only exceptions.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| B1 Which volatile states Haze clears | Creature.cs:329-358 | me/haze.asm:33-59 | **Differs**: stat stages only (ec:6002-6031) |
| B2 Haze cures the target's major status | Creature.cs:329-358 | me/haze.asm:15-26 | **Differs**: cures none (ec:6002-6031) |
| B3 A cured sleeper or frozen target loses its turn | Creature.cs:329-358, HazeSuppressedStatus | me/haze.asm:27-31 | **Differs**: no such rule (ec:6002-6031) |

**Inline rules A: status and pre-move checks — M, ✗ not Ready** (gaps **2, 3, 6**).
A6 is settled by the Rage entry. Doc rows: `GENERATION_SEAMS.md:104` (thaw) and `:113` (confusion).

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| A1 Waking up costs the turn | StatusResolver.cs:81-103 | core:3333-3353 | **Differs**: acts on waking (ec:153-175) |
| A2 A thaw follows the damage and needs a surviving target | AttackAction.cs:687-700 | effects:202-204, core:3238-3242 | (unchecked) |
| A3 One major status at a time | AttackAction.cs:974-980 | effects:202-204, :89-92 | (unchecked) |
| A4 A running confusion is never re-rolled | MoveEffects.cs:633-649 | effects:1139-1141 | Same (ec:5744-5747, :5763-5769) |
| A5 Confusion counts down before its check, and the ending turn acts | StatusResolver.cs:177-188 | core:3408-3419 | (unchecked) |
| A6 Flinch is dropped at turn end | Battle.cs:237-240 | core:293-300 (Rage entry) | Skipped only while recharging (core:581-588) |

**Inline rules D: screens, Mist, Focus Energy, Substitute — M–L, ✗ not Ready** (gaps **2, 3, 4** (D9) and **6**).
D8 is settled by the Psybeam entry. Doc rows: `GEN_DIFFERENCES.md:493` (flinch) and `:519` (the cost).

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| D1 Screens last until the user leaves | MoveEffects.cs:294-321 | me/reflect_light_screen.asm | **Differs**: 5 turns, held by the side (ec:6147-6180, core:1620-1683) |
| D2 Mist and Focus Energy last until the user leaves | MoveEffects.cs:278-336 | me/mist.asm, focus_energy.asm | Same shape (me/mist.asm, focus_energy.asm) |
| D3 Substitute costs 1/4 max HP | MoveEffects.cs:519-527 | me/substitute.asm:20-34 | Same (me/substitute.asm:17-27) |
| D4 Substitute fails only below its cost | MoveEffects.cs:519-527 | me/substitute.asm:39-40 | **Differs**: at exactly the cost too (me/substitute.asm:33-36) |
| D5 The decoy falls only when damage exceeds its HP | MoveEffects.cs:519-527 | core:4873-4877 | (unchecked) |
| D6 A Substitute stops a flinch | MoveEffects.cs:106 | effects:972-974 | Same (ec:5357-5359) |
| D7 A Substitute stops a secondary status or stat drop | AttackAction.cs:983-988, :1050 | effects:87-88, :197-198, :556-557 | (unchecked) |
| D8 A Substitute stops secondary confusion | MoveEffects.cs:629 | It doesn't (Psybeam entry) | **Differs**: it does (ec:5742-5743) |
| D9 Which screen guards which category | DamageCalculator.cs:17-21 | (unchecked) | (unchecked) |

**Inline rules F: copying moves, Struggle and single moves — M–L, ✗ not Ready** (gaps **2, 3, 4** (F4, F7) and **6**).
Doc rows: `GENERATION_SEAMS.md:120` (Disable; it also wrongly dates the last-used-move rule to Gen 3, and Gen 2 has
it) and `:121` (Conversion).

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| F1 Disable takes a random move with PP | MoveEffects.cs:236-239 | effects:1304-1343 | **Differs**: the last-used move (me/disable.asm:19-44) |
| F2 Conversion copies the target's types | MoveEffects.cs:459-475 | me/conversion.asm:16-21 | **Differs**: a type of the user's own moves (me/conversion.asm) |
| F3 What Transform copies, 5 PP a move | MoveEffects.cs:415-450 | me/transform.asm:57-132 | **Differs**: also fails on a transformed target (me/transform.asm:3-6) |
| F4 A Mimic copy keeps the slot's PP | MoveEffects.cs:394-407 | Not re-read for this slice | **Differs**: 5 PP, and it copies the last-used move (me/mimic.asm:15-41) |
| F5 Struggle is a Normal move with STAB and the type chart | Creature.cs:36-44 | data/moves/moves.asm:178, core:5101-5185 | **Differs**: neither (ec:1214-1219) |
| F6 Struggle never rolls accuracy (known gap) | AttackAction.cs:511 | Rolls like any move (GEN_DIFFERENCES.md:123-126) | (unchecked) |
| F7 When Struggle is forced | Creature.cs:243-249, AiBattleInput | (unchecked) | (unchecked) |
| F8 Splash's line | MoveEffects.cs:543-547 | effects:1283-1285 | (unchecked) |
| F9 Rest heals fully and replaces any status | MoveEffects.cs:483-502 | me/heal.asm:24-49 | (unchecked) |

**Inline rules C: lock-in moves — M, ✗ not Ready** (gaps **2, 3, 6**).
After the Bide, Rage and two-turn PP entries. C4 is settled by the two-turn PP entry.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| C1 Rage locks its user in until it leaves | LockInMechanics.cs:177 | core:3568-3579 | **Differs**: no lock (core:581-604) |
| C2 A trap locks the binder in and repeats the hit | LockInMechanics.cs:249-260 | core:3554-3566 | **Differs**: the victim loses 1/16 a turn instead (ec:5612-5637, core:1209-1264) |
| C3 A two-turn move charges exactly one turn | LockInMechanics.cs:104-123 | core:3096-3116 | Same (ec:5464-5489) |
| C4 When a two-turn move pays PP | AttackAction.cs:116-118 | On release (two-turn PP entry) | **Differs**: on the charge turn (data/moves/effects.asm:1193-1197) |
| C5 Bide's release is typeless and fails on nothing stored | LockInMechanics.cs:229-241 | core:3503-3529 | Same failure (me/bide.asm:45-50) |
| C6 A missed rampage turn still counts | LockInMechanics.cs:152 | core:3531-3552 | Same (ec:4888-4902) |

**Inline rules E: damage — M–L, ✗ not Ready** (gaps **2, 3, 4** (E2, E7, E14) and **6**).
Ruling 2026-12-03: a calculation that never varies in parts gets one member, so the whole base formula is one member,
not one each for the `/50` and the `+2`. E12 is settled by the Rage entry. Doc rows: `GENERATION_SEAMS.md:104`
(Explosion) and `:116` (the stage clamp).

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| E1 The base formula: 2L/5+2, /50, +2, minimum stats of 1 | DamageCalculator.cs:216-222 | core:4343-4459 | Same, plus an item boost (ec:2948-3101) |
| E2 The /4 in the stat scaling | DamageCalculator.cs:227-243 | Read in the staged stats item | (unchecked) |
| E3 STAB first, then the types | DamageCalculator.cs:176-181 | core:5101-5185 | (unchecked past the STAB check) |
| E4 Which damage kinds a type immunity stops | AttackAction.cs:336-352 | core:3136-3147 | (unchecked) |
| E5 Super Fang halves HP, minimum 1 | DamageCalculator.cs:292, Ai/MoveEvaluators.cs:47-48 | core:4624-4641 | Same (ec:3180-3201) |
| E6 Seismic Toss and Night Shade deal the user's level | DamageCalculator.cs:296, Ai/MoveEvaluators.cs:47-48 | core:4642-4650 | Same (ec:3141-3146) |
| E7 A one-hit KO deals the target's HP | AttackAction.cs:780-787 | (unchecked) | (unchecked) |
| E8 Explosion faints its user, on a miss too | AttackAction.cs:669-670, :795-796 | core:3222-3237 | Same (data/moves/effects.asm:139-151) |
| E9 A multi-hit move stops when the target faints | AttackAction.cs:730 | core:3238-3242 | (unchecked) |
| E10 A drain heals at least 1 | AttackAction.cs:757 | me/drain_hp.asm:9-13 | Same (ec:3847-3850) |
| E11 Dream Eater needs a sleeping target | AttackAction.cs:490-494 | core:5240-5246 | Same (ec:1625-1636) |
| E12 Which hits build Rage | AttackAction.cs:747-749, :853 | Every landed strike (Rage entry) | Same hits, but a counter, not Attack (ec:2422-2449) |
| E13 Stat stages stop at 6 either way | StatStages.cs:38, ItemEffects.cs:234 | effects:590-592, core:4928-4930 | (unchecked) |
| E14 A confusion self-hit deals at least 1 | DamageCalculator.cs:288 | (unchecked) | (unchecked) |

**Inline rules G: turn order — S–M, ✗ not Ready** (gaps **2, 3, 4** (G2, G3) and **6**).
Doc row: `GENERATION_SEAMS.md:379` (`ItemPriority`).

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| G1 Priority, then Speed, then 50/50 | Battle.cs:204-221 | core:370-412 | Same without held items (core:477-557) |
| G2 Items act at priority 6, switches at 7 | ItemAction.cs:28, SwitchAction.cs:19 | (unchecked) | The player's menu action goes first (core:477-480) |
| G3 A replacement doesn't act that turn | Battle.cs:733-763 | (unchecked) | (unchecked) |
| G4 The trap counts down at turn end | Battle.cs:244-248 | core:467 | Between turns (core:262) |

**Inline rules H: residual damage and battle items — M, ✗ not Ready** (gaps **2, 3, 4** (H3, H4, H5) and **6**).
Doc row: `GENERATION_SEAMS.md:396` (item target scope).

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| H1 Burn, poison and Leech Seed deal at least 1 | StatusResolver.cs:346-347, :373 | core:567-571 | (unchecked) |
| H2 Leech Seed heals the full tick on an overkill | StatusResolver.cs:377-383 | core:616-617 | (unchecked) |
| H3 Which statuses each cure item clears | ItemEffects.cs:148-157 | (unchecked) | (unchecked) |
| H4 Revive rounds down, minimum 1 | ItemEffects.cs:308-311 | (unchecked) | (unchecked) |
| H5 Who an item may target | ItemEffects.cs, GENERATION_SEAMS.md:396 | (unchecked) | (unchecked) |

### 3.2 Data and importer

- **The unsold-item rule keys on price, not category (S; from `requirements-review` 2026-10-25, finding 2).**
  `RarityOf`/`IsLootOnly` treat any `Cost == 0` item as loot only with a PP-shaped fixed rarity. Today only the
  four PP items reach it. A future 0-priced item in another category (Master Ball, once Catch adds Balls to the
  pool) would silently become loot only. **User ruling 2026-10-25:** accepted as shipped; revisit in a design pass.
  **DoR:** ✗ not Ready — gaps **1, 2** (the design pass decides between "unsold ⇒ loot only, rarity by category"
  and keying the rule on `PpRestore`). Gen surface none (run tuning); runtime only; best paired with the Catch
  `/plan` (§4.1), which first puts a 0-priced Ball in the pool.

---

## 4. Features and roadmap

Everything kept; nothing waived.

### 4.1 Item acquisition · bag persistence · catch

Item acquisition itself is done (the Run Economy). **Bag scope is decided: per-run** (`ARCHITECTURE.md` §2.12) — the
bag, wallet and party reset when a run ends; a roguelite meta-unlock layer is the eventual direction but unplanned.
Open: the two pieces below.
Poké Balls are imported data only (`ItemEffects.For(Ball)` returns null ⇒ `ItemUseFailed`; the frontend hides them
via `bag.ts`), and `CatchRate` is imported and now Gen 1-correct. "Catch" is likely a misnomer: treat it as one
channel of a broader acquisition layer.

- [ ] **Catch / Poké Ball effect** *(needs-plan; not gated on persistence — a caught creature joins the in-memory
  `Party` and is lost with the run).* `BallItemEffect : IItemEffect` for `ItemCategory.Ball`, registered in
  `ItemEffects.All`, with a "catching" state/outcome in `Battle`. Gen 1 formula:
  `floor((MaxHP × 3 − HP × 2) × CatchRate / (MaxHP × 3))` vs. a 0–255 roll (per-ball modifier lives in the formula,
  not the `Item` row). Event `CaptureAttempted(string TargetName, int TargetId, bool Caught)` (carries the creature
  id — `WebEventContractTests` requires it); a `BattleEnded` variant `reason: "Caught"`. A caught creature goes into
  the existing `Party`. Phaser throw/shake/catch animation.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 3, 4, 6**.
  - **4:** the one-line formula above looks like a simplification. pokered's `ItemUseBall`
    (`engine/items/item_effects.asm`) rolls against the ball's range, subtracts a status bonus, compares the catch
    rate, then the HP factor. Verify and cite it before the `/plan`.
  - **3:** the capture formula is gen-variable (Gen 2 changed it), so it needs a seam, a rules member or an
    `ICatchRules`.
  - **2:** `ItemAction.CanUse()` treats an item with no registered effect as a failed use, which costs no turn
    under Gen 1 rules. The design must split "not usable here" (`ItemUseNotTime`, no turn) from a thrown ball
    (turn spent, ball consumed) (`requirements-review` 2026-11-15, failed-item-use item).
  - **Answered:** 5 (both: imported `CatchRate` plus runtime) and 7 (bag scope decided).
  - **Drafted acceptance:** in a seeded wild battle a ball at 1 HP with the matching roll catches, the creature
    joins `Party`, and the battle ends `"Caught"`; trainer-tier foes refuse the ball.
- [ ] **Stone evolutions** — the `Stone` trigger and `IEvolutionRules.StoneUsed` are built and dormant, waiting only
  on stones becoming obtainable as items (per-run bag; no persistence needed). (A flat `StoneEvolutionLevel` of 30 floors stone-evolved species in wild/draft selection.)
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 4, 5, 6, 7**. 3 is answered: `EvolutionContext.StoneUsed` and
  `Gen1EvolutionRules` already exist (`Gen1EvolutionRules.cs:71`, tested). *Drafted:*
  - **Acceptance:** using a Fire Stone from the bag on Vulpix evolves it, and a mismatched stone does nothing.
  - **Design and dependency:** a design call on how stones enter the run (shop, drop or reward), which the
    acquisition layer owns.
  - **Data vs runtime:** whether stones are in `items.db` (importer allowlist) plus runtime.
  - **Gen 1 source:** pokered's stone item effect (`item_effects.asm`).
  - **Quirk:** a stone works outside a level threshold, and its evolution can't be cancelled: `ItemUseEvoStone` sets
    `wForceEvolution` (`item_effects.asm:778`), so the evolution prompt's CANCEL and Escape must not apply to it.

### 4.2 Run loop and progression

- [ ] **Progressive difficulty** beyond `targetBst = lead BST + depth × 10`; trainer encounters at milestones.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 4, 6, 7**; needs a `/plan`. *Drafted:*
  - **Seam:** gen-invariant `RunRules` tuning; trainer rosters per region would be profile content.
  - **Data vs runtime:** runtime.
  - **Dependencies:** none (the per-area floor was settled 2026-10-17, §9).

### 4.3 Generation Profile — presentation catalog (Stage 4d+) and the falsification rule

Design: [`GENERATION_PROFILE.md`](GENERATION_PROFILE.md). Stages 1–3 and 4a/4b/4c (generation channel, the Kanto
Sage skin, the grid Town Map) are done and archived. The standing 2026-08-04 commitment keeps this ahead of Tiers
2–3 in the user's own ordering; cost-to-benefit places the cheap items above it in §1.

- [ ] **4d+ — the surface catalog, jointly iterated** (each surface its own greenlit mini-plan): move select, battle
  HUD, CHECK POKEMON (the main overview), BAG (a full skin beyond the 2026-08-23 legibility fix), the `PartyStrip`
  chips (`.party-chip*`), Title/StarterSelection (including the generation picker; if a game-version picker is ever
  added, the wild pool filters by `PokemonGameAvailability`). The battle command menu is
  settled (2×2 grid, verbs fixed). Already skinned: the encounter overlay, every run-prompt modal, the SWITCH menu
  cards, CHECK POKEMON's party picker, and the level-up panel.
  - **Level-up panel follow-ups.** *Flagged, not decided — a domain claim for `requirements-review`:* whether Gen 1's
    real level-up box lists HP at all (recollection: four rows, ATTACK/DEFENSE/SPEED/SPECIAL) and whether it shows
    gains first, then totals on a keypress; today's panel shows five rows with gain + total together. Also:
    `.battle-screen` and `.battle-log` still carry their own copies of the double-frame recipe that
    `components/modals/ModalFrame.css` now shares. `level-up.spec.ts` is opt-in — recommend `.\e2e.ps1 -Spec level-up`.
    **DoR (V16):** ✗ not Ready — gap **4** first: verify pokered's level-up stats box (rows, gains vs totals) before
    any change. Then 1 and 6 follow from it. Client-only; gen surface is the profile's theme.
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
  imports with zero amounts (silently broken). Max Revive returns here as data; pinned meanwhile by
  `ItemImportTests.Gen1BattleItemNames_ExcludesMaxRevive_TheItemsCatalogIsOneGenerationsContent`.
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
  - *Items:* `ItemImport.ImportGen1BattleItemsAsync`, `ItemMapper.Gen1BattleItemNames`, `ItemMapper.Gen1Prices`, `ItemMapper.Gen1Descriptions`,
    `ApplyGen1Gameplay`.
  - *Availability and assets:* `GameAvailabilitySeeder` (`SeedGen1Async`, the 1–151 loop, the Red/Blue/Yellow tables);
    `SpriteDownloader`/`CryDownloader` (`LastId = 151`).
  - *Entry point:* `Program.cs` passes `1` to both fetchers and calls the `Gen1`-named stages directly.

### 4.5 Presentation polish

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
- [ ] **A Fly or Dig user's sprite stays on screen (found 2026-11-09 by `pr-review`, Fly and Dig item) — S–M, ✗ not
  Ready.** The engine puts a Fly or Dig user out of reach on its charge turn, but the client keeps drawing it. In
  Gen 1 the sprite leaves the screen (Fly plays Teleport's animation, Dig a slide down; pokered `effects.asm`
  `ChargeEffect`, `:1014-1022`) and returns on the release turn. `ChargingUp` carries no out-of-reach field, and the
  glitch (a stranded user) has no event at all.
  **DoR:** ✗ gaps **1, 2, 4, 6**. *Drafted:* acceptance, the sprite hides when its owner goes out of reach and shows
  again when it comes back, including after a reconnect replay. Design open: which event carries the state (a field
  on `ChargingUp` plus a cleared signal, wired by hand per `ClaudeDirectives/engine.md` rule 8) and whether a stranded
  user stays hidden as in Gen 1. 3: the animation is theme. 5: wire (C# and TS) plus client. 7: none.
- [ ] **Sprite presentation FX — joint mini-plan not yet scheduled.** `SPRITE_PRESENTATION.md` §3 sketches eight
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
- [ ] Expand `README.md` — architecture decisions (two-DB model, `IBattleRules` pattern, how to add a move effect or a
  generation).
- [ ] Adapt `GEN_DIFFERENCES.md` into a player-facing "what makes Gen 1 different" explainer.

**DoR (V16), all three:** ✗ not Ready — gaps **1, 2** (scope and acceptance; `/help` is a frontend design). Gen
surface: `/help` and the explainer describe the active generation, so they are profile content. 4–7 are n/a or none.

---

## 5. UX, accessibility and robustness (all unverified unless noted)

- **Player species is taken from the starter** (`BattleScreen.tsx:77,237,400`, `activeGame.ts`) — game-over shows the
  starter's sprite with the final creature's name after an evolution or lead change; Continue also shows the
  starter's name/level. The on-field sprite and the game-over card were fixed by R1d-d (`TODO_ARCHIVE.md` → *§2 R1d-d*, 2026-10-27);
  **the Continue card stays open here**: it reads a saved `Species` object from `localStorage` (`activeGame.ts`), so
  it needs a persisted-shape change. *DoR: ✗ not Ready — gaps 1, 2, 6 (acceptance, the saved shape, the quirk);
  its R1d-d dependency is met.*

---

## 6. Test and CI infrastructure

**Standing guidance** (not tasks):
- *A seed is not determinism.* A seed fixes the server's RNG stream, but the client's move sequence draws from it, so
  a spec that races (polling, `waitFor` timeouts, a swallowed click) plays out a different run under load. A seeded
  spec is deterministic only if its driving loop is **paced** — settle each turn before the next input — or it is
  written not to care, or it bypasses a gated offer under Dev Mode (`forceDraft`). See `e2e/README.md`.
- *Vitest owns pure decision logic; Playwright owns anything needing the full stack or the DOM.* Do not add a second
  DOM harness (`jsdom`/RTL) to re-assert what E2E already renders.
- *E2E is user-only for the agent* (2026-07-26): the suite is ~4 min for 38 tests and the only one with real flakes,
  so the G3 test step runs `.\test.ps1 -Dotnet -Web`, reports that E2E did not run, and may only *recommend*
  the narrowest `.\e2e.ps1 -Spec <file>`.

**Open:**
- [ ] *(small)* **The client `RunFaulted` handler is unpinned.** The server half is covered (`GameSessionLifecycleTests`);
  nothing tests the client side (`clearActiveGame()` and the bounce to Title with the notice). Stands on its own;
  The R1d-c takeover panel did not close it.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 7**. *Drafted:* acceptance, a Vitest test pins that `RunFaulted` clears the
  saved game and returns to Title with a notice; the design (extract the handler logic or test it in place) is open.
  Gen surface none; runtime client.
- [ ] **CI E2E step** (M) that boots backend + frontend, runs headless, tears down. Now the only automatic E2E
  coverage there is, and so more load-bearing than when it was written: the local gate never runs E2E and
  `test.ps1` skips it when the stack is down, so nothing catches a red suite until someone asks for a run.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6, 7**. *Drafted:*
  - **Acceptance:** a workflow on a non-deploying trigger boots the stack, runs `.\e2e.ps1` headless, uploads the
    report, and tears down; one green run is recorded.
  - **Design:** runner OS, how the stack boots (`dev.ps1` or published binaries), Playwright browser caching, and
    whether it blocks the deploy.
  - **Dependencies:** share setup with §7.1 "Run the fast suites before deploying"; design both together.
  - **Gen surface:** none.
  - **Data vs runtime:** CI only.
- [ ] *(small)* **`voluntary-switch.spec.ts` is still slow (~3 min standalone).** Its seed walk forces a themed draft
  via `forceDraft` yet still burns several seeds before reaching a switchable turn; investigate why seeds 1–3 fail
  even with the draft forced (e.g. battle-one losses) or give the walk a faster-fail path.
  **DoR (V16):** ✗ not Ready — gaps **1, 7** (investigate first). *Drafted:* acceptance, the spec passes standalone
  in under 60 s on your run. A likely dependency is §4.6 Dev Mode "force the first enemy". Gen surface none; test
  only.
- [ ] *(low)* **`evolution.spec.ts` doesn't pin the nameplate-follows-evolution fix** — its ALLOW case reads the
  nameplate only after the *next* `BattleStarted`, so it would pass without the fix. Add an assertion right after the
  morph. Not verified by a Playwright run (E2E is user-only).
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

- **Run the fast suites before deploying (M, low priority — user ruling 2026-10-11).** *Verified (§7.6 V2):*
  `fly-deploy.yml` goes checkout → setup-flyctl → `flyctl deploy`, and it is the repo's only workflow, so no suite
  ever runs on GitHub; an RC tag on a red commit deploys anyway, and the local pre-commit hook is the only net.
  **Not Ready:** needs a design pass for which suites (the G3 test step's set: .NET + `tsc` + Vitest), the CI
  .NET (SDK 9.0.200 pin) and Node setup, `needs:` ordering ahead of the deploy job, and how it shares setup with
  §6 "CI E2E step". Acceptance and test approach to be written then; the result is only observable on an RC
  deploy or a non-deploying trigger added for the purpose.
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6, 7**, as the entry says. *Drafted:* acceptance, a red commit's RC tag
  fails before `flyctl deploy` runs (proven on a throwaway tag or a `workflow_dispatch` dry run). Design this
  together with §6 "CI E2E step". Gen surface none; CI only.
- **Pre-commit hook gaps (split out of the dev-script item, user ruling 2026-10-10; Parts B and C and the `-StartStack` leak are closed or archived; each needs its own entry before work). Tooling only, verified by manual reproduction (no Pester/shell harness, user ruling 2026-10-10):**
  the hook checks the working tree, not the staged snapshot (`:14,22`; fix needs `git stash --keep-index` or a temp
  worktree, **M**, riskier; until then `directives/ClaudeDirectives/environment.md` rule 4 keeps the tree clean by
  hand); hardcoded dotnet path (`:11`; portability only).
  **DoR (V16):** ✗ not Ready — gaps **1, 2, 6** for each.
  - **Staged-snapshot (drafted):** acceptance, a commit whose staged file differs from the working copy is checked
    on the staged content.
  - **Dotnet path (drafted):** acceptance, the hook finds the SDK from `global.json` / `PATH` and falls back to the
    user folder.
  - **Both:** tooling only, verified by manual reproduction.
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

`npm audit` 15 (1 critical `vitest` 2.1.0 — dev-only, not exposed by `vitest run`; 6 high incl. `vite`/`esbuild`/
`@playwright/test`; the only one shipped to players is `react-router-dom` 6.30.3, moderate) — `npm audit fix` clears
most. `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 High (GHSA-2m69-gcr7-jv3q) via EF Core Sqlite 9.0.6: low practical risk,
invisible in builds.

**DoR (V16):** ✗ not Ready — gaps **1, 7** (6 is n/a: no quirk); the counts above date from the original sweep, so re-run `npm audit`
first. *Drafted:*
- **Acceptance:** `npm audit` shows no critical or high advisory in a shipped dependency, the fast suites are green,
  and you run E2E (the `vite`/`@playwright/test` bumps can break it).
- **Gen surface:** none.
- **Data vs runtime:** dependencies only.
- **Dependencies:** your E2E go-ahead.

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
- **No `data-testid` attributes** — deferred: specs lean on stable semantic classes; add one only where a class proves
  brittle.
- **No visual-regression canvas snapshots** — skipped for maintenance cost.
- **RC tags may point at any commit** — accepted policy (user ruling 2026-10-11, §7.6 V2): the deploy trigger
  matches the tag name only; no on-`master` check (`MoDirectives/authority.md` rule 3).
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
  `StarterSelection` seeding from `DEFAULT_GENERATION` (the 4d+ generation picker replaces the line); the Settings
  difficulty dial's self-referential-scaling limitation; the encounter map's dead-end-fallback orphan-waypoint edge
  (unreachable in a connected run map).
- **WAIVED (user 2026-12-03): these may stay inline** under `generation-seams.md` rule 4, as out-of-battle or ancillary:
  the four move slots, the XP growth curves and the level cap of 100, the HP gained on a level-up, the Poké Center heal,
  evolution and move learning, Dev Mode's damage range, the AI weights (behind `IBattleAi`), and a mutual KO counting as a
  win (a run rule). Also waived, 2026-12-02: a new Toxic restarting its counter.
- **WAIVED (user 2026-10-18): no test for a generation response with no list at all** (e.g. `{}`; the `?.moves` /
  `?.pokemon_species` null path in the importer). The empty-list and no-usable-URL shapes are pinned; this third one
  is a tiny risk and the test was declined as not worth the cost. Don't re-file it.
- **Max Revive** is out of `items.db` and the roster; the scaffolding a future generation needs is the schema, not a
  stray row (§4.4).
- **Repo docs and comments can be wrong about Gen 1/Gen 2:** `GEN_DIFFERENCES.md` and three code comments misstated the
  Gen 2 type-chart changes (corrected 2026-10-03 against pret/pokecrystal). Verify against the primary source.
- **The 2026-07-19 repo-wide PR-audit is fully closed** — don't re-file "Repo-wide PR-audit findings" as an open
  section.
