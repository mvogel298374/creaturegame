# Battle Sim – Done / Archive

Historical record of completed work, split out of `TODO.md` to keep the live task list (and the
per-session read) small. Nothing here is pending. The per-batch logs are kept verbatim because they
double as a fidelity record and the `seam-reviewer` references these patterns.

> **Live tasks:** `TODO.md` · **See also:** `CLAUDE.md`, `AI_CONTEXT.md`, `DESIGN_GUIDES.md`, `DEV_STANDARDS.md`

---

## Closed, not pursued (user ruling 2026-11-15)

Eight entries closed by the user's ruling of 2026-11-15 in a TODO audit. Each record is the entry as it stood in `TODO.md`, with the reason.

### §3.1 Enemy AI ignores a foe that is out of reach — closed: faithful, no change; reopen only on a playtest report

*(found 2026-11-09, Fly and Dig item) — S–M.* `Ai/MoveEvaluators.cs:26` scores hit chance from `NeverMisses` and `Accuracy` and doesn't ask
`HitOnSemiInvulnerable`, so the enemy attacks a flying or underground Pokémon as if it could hit. pokered's AI
doesn't consider `INVULNERABLE` either, so today's behaviour is faithful; a guard would be a roguelite extension.

**DoR as left:** ✗ gaps 1 (the product decision: stay faithful or add a guard), 2, 6. *Drafted if a guard is wanted:* acceptance, the enemy picks a move
that lands (or its best move when none does) against a foe out of reach; the evaluator asks the rules member instead of re-deriving it
(`ClaudeDirectives/engine.md` rule 2). 3: the existing member. 4: pokered's AI has no such check. 5: runtime only. 7: none.

**Reason.** Ours matches pokered, so there is no fidelity defect; a guard would be an extension nobody asked for. Reopen only on a playtest report.

### §4.6 `ConsoleInput : IBattleInput` — closed: not pursued, no host can run it

A numbered move menu for terminal play (low priority). **DoR as left:** ✗ gaps 1, 2, 7. Which host runs it? The engine is a class library with no entry
point. Gen surface none.

**Reason.** No host exists to run it.

### §5 Transform's scale pulse may revert a resize — closed: not pursued, speculative, never reproduced, cosmetic

*(found 2026-10-17 during V13; unverified, S).* `transformSprite`'s yoyo tween returns to the scale captured at its start (`BattleScene.ts` `morph`), so a
resize mid-pulse would restore the old scale. Read only; needed its own mini-DoR and a reproduction.

**DoR as left:** ✗ gaps 1, 3, 5, 6, 7; reproduce first. *Drafted:*
- **Acceptance:** a resize during the Transform pulse leaves the sprite at the new layout's scale (Puppeteer: trigger Transform, resize mid-tween, measure).
- **Gen surface:** none. **Data vs runtime:** client. **Dependencies:** none.

**Reason.** Speculative, never reproduced, cosmetic.

### §7.1 Dev-script gaps, Part A: `-StartStack` backend leak — closed: not pursued, the claim was disproved and the item parked since 2026-10-10

(`test.ps1:139,166-169`, `e2e.ps1:183,358-360`). *Not reproduced (2026-10-10), parked, not Ready.* The reviewer's reading was that `Start-Process dotnet run`
returns the wrapper and the `finally` kills only that PID. Starting the backend exactly as the scripts do and killing it with `Stop-Process` on the
returned PID released `:5100` and left no `creaturegame.Web` process. Only the start/kill mechanism was tested; no `-StartStack` E2E run (user-only).
**To un-park:** the user runs `.\e2e.ps1 -Spec <small> -StartStack` (also on a failing run and on Ctrl-C) and `Get-NetTCPConnection -LocalPort 5100` still
shows a listener afterward. Then re-draft the acceptance condition against that observed case.

**DoR as left:** ✗ parked, gap 1 until the user's reproduction; 2–7 answered. The wider item (dev-script and pre-commit-hook gaps) had tooling only, no
gen-variable surface, no `*.db` change, manual-reproduction verification and no Pester/shell harness (user ruling 2026-10-10); Parts B and C were done
earlier (see the §7.1 records below).

**Reason.** The claim was disproved and the item had been parked since 2026-10-10.

### §3.2 Struggle skips the accuracy roll — closed: not modelled, recorded in `GEN_DIFFERENCES.md`; the pinning test stays

*(found 2026-10-11 during V7 / the item seam; found during "Gen 1 roll order", archived; unverified beyond the citation).* `AttackAction.Connects`
treats Struggle as never-miss; in pokered it goes through `MoveHitTest` like any move (so the 1/256 miss applies). Fixing it would flip
`RollOrderContractTests.StruggleRollsCritAndDamageWithNoAccuracyDrawMirroringTheKnownGap`.

**DoR as left (V16):** ✗ not Ready, gaps 1, 2, 3, 4, 5, 7, left as filed per the user ruling of 2026-10-11. *Drafted if reopened:*
- **Acceptance:** Struggle rolls accuracy, so a forced 255 roll misses.
- **Design:** central `AttackAction`, so both gates.
- **Seam:** `IBattleRules` (Gen 2's Struggle is unchecked).
- **Gen 1 source:** cite `MoveHitTest` (`core.asm:5228`).
- **Data vs runtime:** runtime only. **Dependencies:** none.

**Reason.** The user ruled it not modelled; a note under the 1/256 miss bullet in `GEN_DIFFERENCES.md` records the gap, and the pinning test stays.

### §4.2 Enemy encounter pool ignores game version — closed: no version selector is planned

Filter by `PokemonGameAvailability` once a version selector exists. **DoR as left (V16):** ✗ not Ready, gaps 1, 2, 3, 5, 6, 7; gap 7 blocked the rest
(no version selector exists). *Drafted for when it does:*
- **Acceptance:** with Blue selected, no Red-exclusive species appears.
- **Data vs runtime:** runtime over existing availability data. **Seam:** versions are profile content.

**Reason.** No version selector is planned. The one live idea (if a game-version picker is ever added, the wild pool filters by `PokemonGameAvailability`)
rides on the 4d+ catalog's Title/StarterSelection surface text in `TODO.md` §4.3.

### §4.2 Enemy Pokémon do not evolve — closed: not needed by the current loop; reopen if persistent rivals are designed

Wire into level-up when the loop wants it. **DoR as left (V16):** ✗ not Ready, gaps 1, 2, 4, 6, 7. A product call with no acceptance; 3 was answered
(`IEvolutionRules` is the seam). *Drafted:* acceptance, an enemy that levels past its evolution level between encounters appears evolved; runtime only.

**Reason.** Each encounter builds a fresh enemy, and the evolution floor picks evolved species at higher levels. Reopen if persistent rivals are designed.

### §4.2 `PlayerSave`/`SavedCreature` in `save.db` — declined, moved to §9 Settled

**DECLINED for the development phase (user, 2026-10-03): no server-restart-surviving saves** (`ARCHITECTURE.md` §2.12); kept as the parked design.
Auto-save after each battle, party-management UI; the heavier persistence beyond the lightweight Session Resume (survives a server restart/redeploy,
not just a client refresh). When revisited it is two tiers: a mid-run snapshot and a cross-run profile for the roguelite meta unlocks (unplanned).
**Fly deploys must stay single-machine until session state is externalised here:** `GameSessionManager` is in-process, so a second machine 404s any
REST call routed to the machine that never saw `/start`; the workflow pins `flyctl deploy --ha=false`. Don't remove it or raise
`min_machines_running` (`ARCHITECTURE.md` §2.7).

*DoR (V16): declined by user ruling, so it was not auditable.*

**Reason.** Declined by the user for the development phase; the ruling now lives in `TODO.md` §9 Settled, which points here for the parked design.

---

## §4.3 Level-up boxes replace each other ✅ DONE (2026-12-16)

*(S–M; read-confirmed 2026-12-15, designed and ruled by Mo 2026-12-16. Filed from *The level-up box lists Gen 1's four stats*.)*

**Was.** The client held one box (`battleReducer.ts`, `SHOW_LEVEL_UP`), so when several creatures levelled in one win the
next box replaced the last after about a second and the player could miss one.

**Shipped (client only, no wire or C# change).**
- *State:* `levelUp` became the list `levelUps`; `SHOW_LEVEL_UP` appends, `HIDE_LEVEL_UP` empties it, and
  `SHOW_MOVE_REPLACEMENT` no longer clears it, so the boxes stay up behind the "forget a move?" prompt.
- *Layout:* new `components/LevelUpPanels.tsx`. One to three creatures get a box each, side by side; four or more share one
  table with a line per creature (name, level, then gain and total per stat). The count alone picks the layout. Columns and
  rows come from the generation's `levelUpRows`; the layout rule stays inline, waived by Mo as display only.
- *Slimmer box:* about 190 px instead of up to 275 (single level-up too); the shared box is about 430 px. Measured on the live
  screen with 10-letter names and 3-digit totals: three boxes span about 575 px and clear the foe's nameplate at 800×600,
  four cover it, six are cut off at 1024 wide; the shared box fits at every size tried. They may cover part of the next foe
  until the first click (accepted).
- *Closing:* handlers on the `.battle-screen` root (pointer down, click, and Enter/Escape through `isAnswerPress` in
  `hooks/useEscapeKey.ts`) close all the boxes. Any click on the battle screen counts, a pop-up's answer and a greyed-out
  button included (a disabled button sends no click, hence the pointer-down listener); Enter and Escape count while a
  pop-up is open. The per-button `onAnyInput` calls are gone.

**DoR: Ready.**
- 1 Acceptance: after a win that levels several creatures, every creature's name, level, gains and totals are on screen
  together until the player's next click; nothing cut off at 800×600 or larger (with five or six creatures the MAP button
  may cover part of the box at 800×600).
- 2 Design: as Shipped. 3 Gen surface: `levelUpRows`; the layout rule inline, waived 2026-12-16.
- 4 Gen 1 source: pokered `experience.asm:242-251` shows one box per creature and waits for a button after each;
  pokecrystal `core.asm` also waits per creature. Showing them together is our deliberate difference
  (`GEN_DIFFERENCES.md` → *Level-up box*).
- 5 Data vs runtime: runtime, client only. 7 Dependencies: none.
- 6 Quirk: a second level-up adds a box and keeps the first; the move prompt keeps the boxes; one `HIDE_LEVEL_UP` clears
  them all; three creatures render three boxes and four render the shared box.

**Rulings (Mo, 2026-12-16).** 1-3 separate, 4+ shared, seam waived as display only; the slimmer box for a single level-up
too; the boxes stay up when the move prompt opens; they may cover part of the next foe until the first click; the four
Gen 1 rows stay, no HP row; any click on the battle screen closes them, a pop-up's answer included. After
`requirements-review`: the close rule was settled by that last ruling; the Gen 1 move-prompt difference and the three-box
measurement went into the docs. After `pr-review`: Mo approved fixing all three findings (greyed-out buttons, an E2E race,
the key handling with a test); neither review was rerun.

**Tests.** `LevelUpPanels.test.ts`, reducer cases, `useEscapeKey.test.ts`; six deliberate breaks of the reducer and the
component each failed a test. `e2e/level-up.spec.ts` updated and passed. Checked by hand in the running app with up to six
boxes at 800×600 and 1280×720, including a real click on a greyed-out SWITCH.

**Also closed here.** The §5 *Phaser boot banner* note was deleted from `TODO.md` on purpose, with Mo's approval; don't
re-file it. Its likely cause is the Puppeteer tool: after a script fails, its console wrapper can call itself and flood the
log. A clean load showed one canvas and no errors.

---

## §4.2 Jumping several levels at once ✅ DONE (2026-12-16)

*(M; source-confirmed 2026-12-15; ruled and greenlit 2026-12-15: Gen 1's behaviour.)*

**Was.** pokered sets the creature straight to the level its XP reaches, prints one message and one box, and offers only
the moves of that final level; moves of the levels it skipped are missed. Ours went level by level
(`Battle.RunLevelUpLoopAsync`), with a message, a box and the moves of each; its doc comment called that "canonical Gen 1
order", which was wrong. The stats and HP at the end were the same. This supersedes the 2026-06-09 scope "honest
multi-level animation".

**Shipped.** `Battle.RunLevelUpAsync` replaces `RunLevelUpLoopAsync`: it applies every level the XP reaches, emits one
`LeveledUp` with the total gains, then offers the final level's moves only. New `IBattleRules.SkippedLevelsTeachMoves`
(Gen 1 `false`; Gen 2 `true`, pokecrystal `core.asm:7326-7335`). The creature on the field, a switched-out one and a bench
creature share the path. Client: `timeline.ts`'s `XP_SET` cap removed, since only the middle levels of a jump ever
overfilled the bar. The single message and box stay inline, waived as display only (recorded in `TODO.md` §9): Gen 2 also
shows one box, but prints a message per level for the creature on the field (`.LoopLevels`, `:7516-7545`), left for the
Gen 2 work.

**DoR: Ready.**
- 1 Acceptance: a win worth several levels gives one `LeveledUp` (one message, one box, the total gains) and offers only the
  final level's moves, for the creature on the field and on the bench.
- 2 Design: as Shipped.
- 3 Seam: `SkippedLevelsTeachMoves`; message and box inline (waived).
- 4 Gen 1 source: pokered `experience.asm:158-171` (the level jump), `:242-257` (one message, one box),
  `evos_moves.asm:341-349` (`LearnMoveFromLevelUp` matches the final level only).
- 5 Data vs runtime: runtime only. 7 Dependencies: none.
- 6 Quirk: a jump over a move's level never offers it, landing on its level does; with the rule flipped, every level's moves
  are offered, in level order.

**Rulings (Mo).** Gen 1's behaviour over ours. A skipped move is gone for good; only a move-teach reward can bring one back,
if it is also a TM (`move-replacement.spec.ts` stays as it is). After `pr-review`: add the order assertion (the level is
announced before its moves) and remove the XP-bar cap; no second review.

**Tests.** `LearnsetLevelUpTests` (a jump on the field and from the bench, both rule values; the level is announced before
its moves); `FullBattleFlowTests` (one event for the final level, thresholds, gains summed over a jump). Six deliberate
breaks each failed a test.

**Frequency (estimate, Normal, run start to 10 encounters deep, lead only).** 42–62% of wins jump 2+ levels at level 5,
18–36% at 10, 1–5% at 20, about 0% from 30; at most 0.5% of wins miss a move.

---

## §6 E2E play helper runs past its target ✅ DONE (2026-12-16)

*(S; found and greenlit 2026-12-15.)*

**Was.** `playCurrentRunUntil` (`e2e/helpers.ts`) checked `reached`, spent about 150 ms probing for prompts, then attacked if
FIGHT had become clickable, without checking again. A target that needs a clickable FIGHT could be missed every turn: the
trace of `reconnect.spec.ts` "a blip mid-battle re-announces nothing, keeps the pin, and the move menu stays live" (:124)
showed seven misses in a row until the run was lost (Mo's full E2E run: 49 of 50 passed, "the run never reached a second
battle"). Not caused by *Jumping several levels at once*.

**Shipped.** The helper checks `reached` again once FIGHT is clickable, before attacking. Mo re-ran E2E after the fix and
reported it fine.

**DoR: Ready.** Acceptance: the helper never attacks while `reached` holds. Gen surface: none. Gen 1 source: n/a. Data vs
runtime: E2E helper only. Quirk: FIGHT turning clickable between the two checks. Dependencies: none.

---

## §4.3 The level-up box lists Gen 1's four stats ✅ DONE (2026-12-15)

*(S; source-confirmed, design drafted 2026-12-15; Mo confirmed the lines and greenlit it 2026-12-15: keep the gains column,
leave the frame copies as they are, file the two related problems as their own entries, run the level-up E2E spec once.)*

**Was.** The level-up panel showed five rows (HP, ATTACK, DEFENSE, SPECIAL, SPEED), each with the gain and the new total.
pokered's box has four rows, ATTACK, DEFENSE, SPEED, SPECIAL, with totals only, and stays until a button press. The gains
column is ours, from the 2026-06-09 scope "stat-growth surfacing".

**Shipped.** `GenerationPresentation` (`generations/presentation.ts`) gains `levelUpRows`, an ordered list of stat key and
label; Gen 1 = ATTACK, DEFENSE, SPEED, SPECIAL. `LevelUpStatPanel` moved out of `pages/BattleScreen.tsx` into
`components/LevelUpStatPanel.tsx` and renders the rows it is given; `BattleScreen` passes
`presentationFor(state.generation || routeGeneration).levelUpRows`. The event still carries HP; the panel no longer shows
it, and SPEED now comes before SPECIAL. Title, frame, position and dismissal are unchanged.
*Rejected:* totals only, as in pokered: it drops the gains Mo scoped. The `.battle-screen` / `.battle-log` copies of the
frame styling stay: neither matches the shared modal frame exactly (no border and a fog ground; an open right edge), so each
would still need its own overrides.

**DoR: Ready.**
- 1 Acceptance: the box lists ATTACK, DEFENSE, SPEED, SPECIAL in that order, no HP row, each with its gain and new total.
- 2 Design: as Shipped.
- 3 Gen-variable surface: the row list, in the client's generation registry. Gen 2 shows ATTACK, DEFENSE, SPCL.ATK,
  SPCL.DEF, SPEED (pokecrystal `mon_stats.asm:116-122`), so a later generation is a registry entry.
- 4 Gen 1 source: pokered `status_screen.asm:250-287` (`.LevelUpStatsBox`, `.StatsText`), `experience.asm:248-251` (the box,
  then the button wait).
- 5 Data vs runtime: runtime only, client only.
- 6 Quirk to test: a Vitest case renders the panel for Gen 1 and pins the four labels in order, no HP, each with its own
  gain and total.
- 7 Dependencies: none.

**Tests.** New `components/LevelUpStatPanel.test.ts` (two cases); `presentation.test.ts` fixtures gained the field. Four
deliberate breaks (row order, an HP row, gains and totals swapped each way) each failed a test.
`.\e2e.ps1 -Spec level-up -StartStack`: 2 passed.

**Gate record.** `.\test.ps1 -Web` green (tsc, Vitest); no .NET file changed, so the .NET suite and Rider lint did not run.
`requirements-review` and `pr-review` not required (display wiring, not logic-heavy, G3). **Filed from it:** *Jumping several levels at once* (§4.2,
archived above, done 2026-12-16) and *Level-up boxes replace each other* (§4.3, archived above, done 2026-12-16).

---

## §5 The Continue card shows the starter's species ✅ DONE (2026-12-15)

*(S; read-confirmed, design drafted 2026-12-15; Mo confirmed the lines and greenlit it 2026-12-15: save the lead in the
browser rather than ask the server, show nicknames, run the reconnect E2E spec once.)*

**Was.** The Title screen's `▶ CONTINUE` button printed the species and level saved at run start (`StarterSelection.tsx`,
`activeGame.ts`) and nothing updated them, so after a level-up, an evolution or a lead change it named the wrong creature
or level; a nicknamed starter showed its species name from the first turn. The on-field sprite and the game-over card were
fixed earlier by R1d-d (*§2 R1d-d*, 2026-10-27).

**Shipped.** The saved game gains an optional `lead: { name, level }`. `updateSavedLead(gameId, party)` in `activeGame.ts`
writes the party's `isLead` row, only into an entry with the same `gameId` and only when it changed. A `BattleScreen`
effect calls it whenever `state.party` changes, and not once another window has taken the run over (found while
implementing: queued animations in the old window could save an outdated lead). `continueLabel(game)` builds the button
text and falls back to the starter when `lead` is missing or malformed; `TitleScreen` uses it. `species` and `level` stay as
`BattleScreen`'s fallback. A run saved before the change still shows its starter and still resumes. The multi-line header
comment in `activeGame.ts` became a one-line pointer to `ARCHITECTURE.md` §2.7.
*Rejected:* the Title screen asking the server (`GET /party`): exact even if the tab closed mid-animation, but it adds a
request, a label that changes after it appears, and a failure case.

**DoR: Ready.**
- 1 Acceptance: the button reads `▶ CONTINUE — {name} (Lv {level})` for the run's current lead, with its nickname if it has
  one, as of the last party update the client played. A run saved before this change still shows its starter and resumes.
- 2 Design: as Shipped.
- 3 Gen-variable surface: none; a menu label outside battle.
- 4 Gen 1 source: n/a; browser resume is ours.
- 5 Data vs runtime: runtime only, client only; the saved entry gains one optional field.
- 6 Quirk to test: in `activeGame.test.ts`: the lead is saved, not party slot 1; a nickname shows; another run's or a
  cleared entry is untouched; an unchanged lead writes nothing; an old or malformed entry falls back to the starter. The
  `BattleScreen` effect has no fast test; `reconnect.spec.ts` compares the saved entry across two windows.
- 7 Dependencies: none.

**Tests.** A "the Continue label" group in `activeGame.test.ts`; seven deliberate breaks in `activeGame.ts` each failed a
test. The two-window case in `e2e/reconnect.spec.ts` waits for the saved lead before comparing, which covers the
`BattleScreen` effect; `.\e2e.ps1 -Spec reconnect.spec.ts -StartStack`: 5 passed.

**Gate record.** `.\test.ps1 -Web` green (tsc, Vitest); no .NET file changed, so the .NET suite and Rider lint did not
run. `requirements-review` and `pr-review` not required (display wiring, not logic-heavy, G3). Not verified: the button was
not watched after an evolution or lead change in a running game; those cases are unit-tested only.

---

## §5 The battle nameplate keeps its status badge after a faint ✅ DONE (2026-12-15)

*(S; from `pr-review` 2026-12-15, entry approved by Mo; read-confirmed; lines 1, 2, 3 and 6 confirmed and greenlit 2026-12-15.)*

**Was.** The `CreatureFainted` step (`timeline.ts`) played the animation and logged the line but never cleared the side's
status, so "POI" stayed on the nameplate behind the switch-in prompt until the replacement entered; the foe's side went
through the same step. It predated `FaintClearsStatus`.

**Shipped.** The `CreatureFainted` step dispatches the existing `CLEAR_STATUS` for the fainted creature's id, after the
faint animation and before the "X fainted!" line, for either side. Name, level and the empty HP bar stay.

**DoR: Ready.**
- 1 Acceptance: by the time "X fainted!" prints, that side's nameplate shows no status badge. The name, level and empty HP
  bar stay (ruling: badge only, though pokered clears the whole nameplate).
- 2 Design: the `CreatureFainted` step also dispatches the existing `CLEAR_STATUS`, after the faint animation and before the line.
- 3 Gen-variable surface: none; Mo waived the seam for this display-only clear, as for the "FNT" label.
- 4 Gen 1 source: pokered clears the nameplate's screen area on a faint, before the text (`engine/battle/core.asm:1024-1026`
  for the player, `:773-775` for the foe).
- 5 Data vs runtime: runtime only, client only.
- 6 Quirk to test: a `timeline.test.ts` case per side: the faint dispatches `CLEAR_STATUS` for its own id, before the line.
- 7 Dependencies: none.

**Tests.** One `timeline.test.ts` case per side; both failed with the dispatch removed.

**Gate record.** `.\test.ps1 -Web` green on the final code (tsc, Vitest); no .NET file changed, so the .NET suite and Rider
lint did not run; E2E did not run. `requirements-review` and `pr-review` not required (display wiring, not logic-heavy, G3).

---

## §3.1 A fainted creature keeps its major status ✅ DONE (2026-12-15)

*(S; from `requirements-review` 2026-12-14, entry approved by Mo; read-confirmed; lines 1, 2, 3 and 6 redrafted, confirmed and greenlit 2026-12-15.)*

**Was.** pokered zeroes the player's status on a faint (`engine/battle/core.asm:1022-1024`); ours kept it until a Revive
cleared it, so a fainted member's overview page still showed "Poison". Cures are refused on a fainted member, so only the
display differed.

**Shipped.** New `IBattleRules.FaintClearsStatus` (true in Gen 1, false in `TestAltProfile`). `Battle.FaintPlayerCreature`
clears the battle and carried status, then emits `CreatureFainted`, at all three player-side faints, double knockouts
included. `ReviveItemEffect` keeps its own clear. The overview's Status line goes through `formatStatus`
(`ClientApp/src/utils/format.ts`) and reads "FNT" at 0 HP, as the switch and TM screens do. Seam row: `GENERATION_SEAMS.md`
(Faint and status); also `GENERATION_PROFILE.md`, `STATE_MODEL.md`, `GEN_DIFFERENCES.md`.

**DoR: Ready.**
- 1 Acceptance: once a party member faints, its stored status is none, and its overview page shows "FNT".
- 2 Design: one helper in `Battle` clears the status and emits the player's `CreatureFainted`, at all three player-side
  emits. `ReviveItemEffect` keeps its own clear, which the flipped rule still needs.
- 3 Gen-variable surface: a bool on `IBattleRules`, true in Gen 1 and in Gen 2 (pokecrystal `engine/battle/core.asm:2669-2670`),
  false in the alternate test rules. The "FNT" label stays inline: display only, the same in both generations (seam waived
  by Mo 2026-12-15).
- 4 Gen 1 source: the cite above; "FNT" is `PrintStatusCondition` (pokered `home/pokemon.asm:311-325`).
- 5 Data vs runtime: runtime only.
- 6 Quirk to test: a full battle in which a poisoned creature faints and a replacement enters; the snapshot shows the fainted
  member with no status, and with the poison under the flipped rule. A double knockout. A Vitest case for "FNT".
- 7 Dependencies: none.

**Tests.** A full-battle theory and the double-faint status rows in `BattleForcedSwitchTests`; Vitest cases for
`formatStatus`. `RunDirectorTests`, `RunDirectorLeadChoiceTests` and `BattleVoluntarySwitchTests` now check the status at
the moment they describe; the double-faint test proves the poisoning by the `StatusApplied` event.

**Rulings.**
- After `requirements-review` (2026-12-15): the `$80` status left by a double knockout under the low-health alarm is noted
  in `GEN_DIFFERENCES.md`, not modelled; waived: a double-knockout row for `BeforeTurnEnd` with the status kept, and a
  component test that the overview page calls `formatStatus`.
- After `pr-review` (2026-12-15): the battle nameplate's leftover badge filed as its own entry (shipped 2026-12-15, see *§5 The battle nameplate keeps its status badge after a faint* above);
  no second review after the comment and wording fixes.

**Gate record.** Format, Rider lint and `.\test.ps1 -Dotnet -Web` green on the final code (E2E not run);
`requirements-review` and `pr-review` ran and Mo ruled on every finding (above).

---

## §3.1 The foe's AI ignores immunity for one-hit KO moves ✅ DONE (2026-12-15)

*(S; from `pr-review` 2026-12-13 on inline rules E, entry approved by Mo; Ready and greenlit 2026-12-15.)*

**Was.** A foe's Horn Drill into a Ghost-type scored as a possible knockout, though it can't work.
`TypeEffectivenessEvaluator` skipped every move with 0 power, and `moves.db` gives Guillotine, Horn Drill and Fissure 0,
while `DamageEvaluator` still scored the knockout. It predated the damage seam work (inline rules E).

**Shipped.** A damaging move the target's type stops scores no damage and takes the no-effect penalty (-2.0), one-hit KO
moves included. New `DamageCalculator.ImmunityBlocks(move, defender, typeChart, rules)` asks the existing
`IBattleRules.DamagingMoveChecksTypeImmunity` plus a 0x chart result; `DamageEvaluator`, `TypeEffectivenessEvaluator`
(which now treats a non-Standard damage category as damaging) and `DamageCalculator.EstimateRange` share it. A one-hit KO
also gets the usual type bonus or penalty, as in pokered. In Gen 1 Seismic Toss and the other direct-damage moves that skip
the type chart score as before. Dev Mode's range shows 0 for a blocked one-hit KO. No new seam member. Design:
`ARCHITECTURE.md` §2.13; seam row: `GENERATION_SEAMS.md` (Damage vs immunity).

**DoR (V16): Ready.** Rulings 2026-12-15: the four redrafted lines confirmed, Dev Mode's range included, the AI's Speed
check left out.
- 1 Acceptance: a damaging move the engine would stop by immunity scores no damage and takes the no-effect penalty, so
  Horn Drill scores the same as Tackle against a Ghost. Dev Mode shows 0 damage for it.
- 2 Design: the three call sites ask the existing immunity rule; direct-damage moves that skip the type chart score as
  before.
- 3 Gen-variable surface: the existing `IBattleRules.DamagingMoveChecksTypeImmunity`; the matchup comes from `ITypeChart`,
  the weights are AI heuristics behind `IBattleAi`.
- 4 Gen 1 source: `AIMoveChoiceModification3` (pokered `engine/battle/trainer_ai.asm:191`) checks every move's type through
  `AIGetTypeEffectiveness` (`core.asm:5192-5223`); these moves have power 1 (`data/moves/moves.asm:25`, `:45`, `:103`).
- 5 Data vs runtime: runtime only.
- 6 Quirk to test: Guillotine and Horn Drill into a Ghost and Fissure into a Flying-type score as blocked; Seismic Toss
  into a Ghost is still valued in Gen 1 and penalised under the alternate rules; the AI at top intelligence picks its other
  damaging move; Dev Mode's range is 0 for a blocked one-hit KO.
- 7 Dependencies: none.

**Tests.** `MoveEvaluatorTests`, `BattleAiTests`, `DamageRangeTests` and `OneHitKoContractTests` (the one-hit KO scoring
test loads the real `moves.db` rows).

**Rulings.**
- After `requirements-review` (2026-12-15): the direct-damage moves stay unscored by type, though pokered's AI scores them;
  the one-hit KO scoring test loads the real `moves.db` rows; the 0-power lesson joins `ClaudeDirectives/testing.md`
  (rule 10).
- After `pr-review` (2026-12-15): the Seismic Toss test renamed; `DamageEvaluator` checks immunity after the estimate; the
  type nudge for direct damage under Gen 2 rules left for the Gen 2 work; no second review.
- Not in this entry: the AI's use of Dream Eater on an awake target, or of a one-hit KO from a slower user; pokered's AI
  checks neither.

**Gate record.** Format, Rider lint and `.\test.ps1 -Dotnet -Web` green on the final code (E2E not run);
`requirements-review` and `pr-review` ran and Mo ruled on every finding (above).

---

## §5 The bag's party picker can show no members: a failed hydrate retries ✅ DONE (2026-12-09)

**Was** `TODO.md` §5 and the §1 tier B row. Reported by Mo 2026-12-08 with a screenshot: in a run with only the starter,
using a Max Potion in battle opened "Use on which party member?" with an empty list and only BACK, so the item could not
be used. Seen in Dev Mode, in an Elite trainer battle.

**Cause (reproduced 2026-12-09).** The picker draws `state.party` (`BattleScreen.tsx`), which stays empty until a
`PartyUpdated` event or the `/party` hydrate after `conn.start()` fills it. `conn.start()` resolves after the handshake,
before `OnConnectedAsync` ends, and on the first connection `GameSessionManager.AttachConnection` takes the session out
of `_pending` before it enters `_active`. A `/party` fetch in that window gets a 404, and the client ignored a non-OK
answer and never fetched again. A lone starter gets no `PartyUpdated` until a level-up, a recovery or a switch, so the
empty list lasted. `/gold` (`GetWallet`, `_active` only) shares the window. Not reproduced on 2026-12-08 (headless
Puppeteer, Dev Mode: `/party` answered 200 about 10 ms after the hub connected). Reproduced on 2026-12-09 with a
throwaway Node probe (scratchpad, not committed) that started runs against the dev backend, connected the hub with
`@microsoft/signalr` and polled `/party`: on a cold backend every probe saw a 404 just after `start()` resolved (direct:
404s from 46 to 69 ms, `start()` resolving at 44 ms); a warm backend showed one 404 in 2 of 10 runs; through the Vite
proxy, as the browser goes, a fetch fired the moment `start()` resolved got a 404 on the cold run (1 of 10).

**Fix (Mo's pick, greenlit 2026-12-09).** The client retries; the server-side alternative (keep the session readable
until it is in `_active`) was not taken. New `ClientApp/src/hooks/hydrate.ts`: `fetchJsonWithRetry` retries a non-OK
answer or a network error after 100, 250, 500, 1000 and 2000 ms (six attempts) and stops on teardown; `hydrateParty` and
`hydrateGold` dispatch `PARTY_SET` and `SET_GOLD`. `useBattleHub.ts` calls them on `start()` and on every reconnect
through one `rehydrate` closure. Design note: `RECONNECT_RESILIENCE.md` → *Hydrate retry*.

**Tests.** `hooks/hydrate.test.ts` (Vitest): a 404 then a 200 fills the party and the gold; a network error is retried;
it gives up after the last attempt, waiting each delay once; it stops when cancelled; the first OK body returns without
waiting. The three retry tests failed with the delays emptied (sabotage). `.\test.ps1 -Web` PASS. E2E not run: the race
needs a cold server to show end to end.

**Gate record.** Client-only wiring, so the G3 review agents did not apply; format and lint N/A (no C#).

*DoR (V16): ✅ Ready, greenlit by Mo 2026-12-09. 1: the picker lists every party member whenever the bag opens, a lone
starter included. 2: cause confirmed, client fix picked. 6: Vitest on the extracted helper. 3-5 N/A (client only, no
generation surface); 7 none.*

---

## §3.2 Max Revive is a Gen 1 item and was missing ✅ DONE (2026-12-14)

*(found 2026-12-14 by the inline rules H design pass; S, Ready, approved by Mo 2026-12-14; shipped in one commit with the Rest and Soft-Boiled PP fix below.)*
It was removed on 2026-07-30 because our docs called it a Gen 2 item. pokered has it: item `$36`
(`constants/item_constants.asm:66`), priced 4000 (`data/items/prices.asm:56`), lying in Silph Co. 4F, Victory Road 3F, the Safari Zone
and Cerulean Cave (`data/maps/objects/`), and reviving to full HP (`engine/items/item_effects.asm:1126-1127`). The work reverses the 2026-07-30 removal.

**DoR as shipped:** ✅ Ready.
- **1 Acceptance (met):** Max Revive is imported at 4000 and revives a fainted member to full HP; it can turn up wherever Revive can; no doc, comment or test calls it a Gen 2 item.
- **2 Design:** `ItemMapper` gets the slug, price, text and `RevivePercent` 100, then a full import re-run. No engine change.
- **3 Gen-variable surface:** none new; the roster is per-generation import data (§4.4).
- **4 Gen 1 source:** the cites above.
- **5 Data vs runtime:** importer and `items.db`.
- **6 Quirk to test:** the mapper row (100%, 4000), the roster guard flipped to contain it, and the live Revive test at 100%.
- **7 Dependencies:** none.

**Rulings by Mo, 2026-12-14:** the shop may stock it although no Gen 1 mart sells it (`data/items/marts.asm`); `pr-review` waived for this commit (five added importer lines).

**Result.** The full import re-run added exactly one `items.db` row (id 29); `pokemon.db` is unchanged. Rarity Epic (4000), shop price about 114 at depth 0,
loot only after a Boss, the same as Revive.

**Tests.** The roster guard is flipped (`Gen1BattleItemNames_ExcludesMaxRevive...` deleted); mapper rows; a full battle at 50% and 100%; Boss and non-Boss loot and shop stock for
both revives; the new `ItemReviveDataContractTests` pins the stored percentages. Each of the four mapper values was broken once and failed a test.

**Docs.** `DATA_IMPORT.md` §4.5, `GENERATION_PROFILE.md`, `GENERATION_SEAMS.md`, `ENCOUNTER_DESIGN.md` and `PRODUCT_SPEC.md` updated; the §4.4 item line and the §9 Max Revive line reworded.

---

## §3.2 Rest and Soft-Boiled have 5 PP, not Gen 1's 10 ✅ DONE (2026-12-14)

*(found 2026-12-14 by the Max Revive import; S; DoR lines 1 and 6 confirmed by Mo 2026-12-14, ruled into the same commit as Max Revive.)*
pokered gives both moves 10 PP (`data/moves/moves.asm:148, 169`). Our stored 5 was the modern value: PokeAPI had no older one when we last imported and has since
added it to `past_values`. The full re-import changed exactly those two `moves.db` rows. Every other move's PP already matched pokered (Struggle's unread row aside, TODO §9).

**DoR as shipped:** ✅ Ready.
- **1 Acceptance (met):** `moves.db` holds 10 PP for both, and every move's PP matches pokered.
- **2 Design:** none; the full import re-run, `moves.db` committed.
- **3 Gen-variable surface:** none new; PP is per-generation import data (§4.4).
- **4 Gen 1 source:** pokered `data/moves/moves.asm`.
- **5 Data vs runtime:** `moves.db` only; no importer or engine change.
- **6 Quirk to test:** a data pin in which each move's stored PP equals pokered's.
- **7 Dependencies:** none.

**Tests.** The new `MovePpDataContractTests` pins 164 moves' stored PP to pokered, Struggle's unread row left out (waived earlier). Run against the old `moves.db` it failed
for exactly `soft-boiled` and `rest`.

**Docs.** `DATA_IMPORT.md` notes that `past_values` can lag a change.

---

## §3.1 Inline rules H: residual damage and battle items sit behind seam members ✅ DONE (2026-12-14)

*(group H of the inline-rules work, last in the order B, A, D, F, C, E, G, H; M, Ready, design pass and rulings 2026-12-14; 1, 5, 7 as in the shared DoR below. pret read at pokered `1982c0c`, pokecrystal `96e5274`; our lines as of `1556385`. `items` = `engine/items/item_effects.asm` in each. Doc rows: Burn/Poison damage, Leech Seed drain and §5.0.2 (item effects) in `GENERATION_SEAMS.md`. Cites: `core` = pokered `engine/battle/core.asm`.)*

*Shared DoR of the whole inline-rules work (user rulings 2026-10-31 and 2026-12-03; the audit slice, read-only, found 56 rules written inline, at least 15 differing in Gen 2; one entry per group).* Confirmed by the rulings: 1: each rule in the table is reached through a seam member, Gen 1 behaviour is unchanged (the existing suites stay green), a test shows a `TestAltProfile` override changing each outcome, and no doc row for the group says "inline". 5: runtime only. 7: none beyond the order. From each design pass: 2 and 3 (the members), 4 where a Gen 1 cell says "(unchecked)", and 6 (the tests by name). Gen 1 is pret/pokered, Gen 2 pret/pokecrystal.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| H1 Burn, poison and Leech Seed deal at least 1 | StatusResolver.cs:346-347, :373 | 1/16, at least 1 (core:550-571) | 1/8, at least 1 (core:1033, :1079, :1844-1856) |
| H2 Leech Seed heals the full tick on an overkill | StatusResolver.cs:378-384 | The full tick (core:616-666) | **Differs**: only the HP the victim had (core:1079-1083, :1800-1829) |
| H3 Which statuses each cure item clears | ItemEffects.cs:119-120, :141-157 | One status each, Antidote covers Toxic, Full Heal all; never confusion (items:868-891) | **Differs**: the same, but Full Heal and Full Restore also cure the active creature's confusion (items:1395-1467, data/items/heal_status.asm) |
| H4 Revive rounds down, minimum 1 | ItemEffects.cs:311-313 | Half, rounded down, no minimum (items:1129-1141) | Same (items:1801-1815) |
| H5 Who an item may target | ItemEffects.cs:78, :144, :172, :226, :305; GameSessionManager.cs `UsableInBattle`; bag.ts:36-44 | HP items a living member, Revive a fainted one, boosters the active creature (items:914-961, :1544-1669); **PP items any member, fainted too** (items:1954-2128) | Same (items:1395-1398, :1528-1531, :1660-1662, :2287-2470) |
| H6 A medicine that would do nothing is refused (found by the pass) | ItemEffects.cs:75-86, :141-157, :169-182 | Refused, kept, no turn (items:1186-1188, :2120-2128) | Same (items:1773-1775, :2462-2469) |

**Gen 1 gap found by the pass** (source-confirmed, not reproduced in a run): pokered's `ItemUsePPRestore` never checks for a
faint, so an Ether or Elixir works on a fainted member. Ours refused it and the client greyed the member out; the test
`Ether_OnFaintedBenchMember_HasNoEffect` pinned the wrong rule and was flipped. A status cure on a fainted member stays
refused: pokered has no check there either, but its faint zeroes the status (core:1022-1023), so it finds none. Ours
keeps the status through a faint and refuses the cure on the faint itself (filed as its own entry, "A fainted creature keeps its major status").

**Rulings 2026-12-14** (all four recommendations accepted; R4 waives the caps):
- **R1** The members below as drafted. H4's minimum of 1 is deleted, not seamed: it needs a max HP of 1, which no creature
  has (precedent: group E, R5).
- **R2** Build the confusion cure now, off in Gen 1, instead of leaving it as a "not modelled" note in §5.0.2. Its line
  reuses `ConfusionCleared`; Gen 2's own wording ("came to its senses") is chosen with Gen 2.
- **R3** Fix the PP-item gap inside this item, server and client.
- **R4** H6 goes on the seam. The caps at max HP and max PP stay inline, as limits of the creature rather than item rules.

**Seam members** (`IBattleRules`; Gen 1 value first):
- H1 `int BurnDamage(int maxHp)`, `int PoisonDamage(int maxHp)`, `int LeechSeedDrain(int maxHp)`, replacing the three
  `*Denominator` members; the same shape as `BadPoisonDamage`.
- H2 `int LeechSeedHeal(int drain, int hpLost)`: the drain | the HP lost.
- H3 `bool CureItemClears(Item item, StatusCondition status)`, read by the cure items and Full Restore;
  `bool CureAllItemCuresConfusion`: false | true, for the active creature only.
- H4 `int ReviveHp(int maxHp, int percent)`.
- H5 `ItemTarget ItemTargetFor(ItemCategory category)`: `ActiveCreature`, `LivingMember`, `FaintedMember` or `AnyMember`. The
  effects and `UsableInBattle` read it, and `BagItemView` carries it, so the client stops keeping its own copy of the rule
  (`needsPartyTarget` and `canTarget` read the field).
- H6 `bool NoEffectMedicineRefused`: true for both.

**Tests as drafted** (each with a `TestAltProfile` row or a test-local rule; each Gen 1 row must fail against its flipped
value): burn, poison and the drain on a max HP under 16, and one full battle each under an alt amount
(`ResidualOrderTests`, `LeechSeedContractTests`, `AttributesAndRulesTests`); a Leech Seed overkill healing the full tick, and
only the HP lost under the alt rule (a full battle, `LeechSeedContractTests`); every cure item against every status, and Full
Heal and Full Restore on a confused creature, active and benched (`ItemEffectTests`); Revive on an odd max HP and under an
alt amount (`ItemEffectTests`); an Ether and an Elixir on a fainted member restoring PP, the member then revived with it (a
full battle, `ItemActionBattleTests`), plus a target flip per category (`ItemEffectTests`); the bag view carrying the target
from the rules (`BagViewProjectionTests`) and the picker reading it (Vitest, `bag.test.ts`); a Potion at full HP spent under
the alt rule (`ItemActionBattleTests`).

**Rulings 2026-12-14 after `requirements-review`** (all four recommendations accepted):
- The bag view's choice of rules gets a test: an unregistered generation makes `GetBagContents` throw
  (`GameSessionLifecycleTests`).
- The drain's check that the seeder is alive stays inline, waived: both games end the turn on the seeder's faint before
  the victim's tick (pokered `core.asm:419-424`, pokecrystal `core.asm:925-931`), so it can't be seen.
- A revived participant earning XP again is pinned by a full battle (`ItemActionBattleTests`) and noted in
  `GEN_DIFFERENCES.md`; the engine already did it.
- A fainted creature keeping its status is filed as its own entry.

**Rulings 2026-12-14 after `pr-review`** (all five recommendations accepted, no second review):
- A test ties the engine's `ItemTarget` names to the client's union (`WebEventContractTests`).
- A full battle cures a status and confusion with one Full Heal where the rules allow it (`ItemActionBattleTests`).
- `BattleBoostItemEffect` resolves its target once; behaviour unchanged.
- The burn and poison theory is renamed (now `StatusConditionTests.ABurnOrPoisonTick_TakesASixteenthAndAtLeastOneUnlessTheRulesSayNot`), and two tests the new theories cover are deleted (`FullRestore_AtFullHpWithOnlyConfusion_HasNoEffect`,
  `XAttack_IgnoresAnyPartyTargetSlot_AlwaysBoostsTheActiveCreature`).
- Waived: an automated test of the party picker's one line of wiring. The client has no component-test setup, and
  `canTarget` is tested on its own.

**What shipped (2026-12-14):**
- `IBattleRules` members: `BurnDamage`, `PoisonDamage`, `LeechSeedDrain`, `LeechSeedHeal`, `ItemTargetFor`, `CureItemClears`, `CureAllItemCuresConfusion`, `NoEffectMedicineRefused`, `ReviveHp`. Removed: the three `*Denominator` members, the client's `partyTargetMode`, `HealingItemEffect.ClearStatus`.
- The one Gen 1 play change: Ether and Elixir work on a fainted party member, server and client. `BagItemView` carries `Target` and the client's picker reads it.
- The tests listed above shipped, with the named changes: `Ether_OnFaintedBenchMember_HasNoEffect` was flipped, and the burn and poison theory was renamed.
- Docs updated: GENERATION_SEAMS, GENERATION_PROFILE, GEN_DIFFERENCES, PRODUCT_SPEC, STATE_MODEL, ARCHITECTURE.

**Gate record.** Format, lint, test step (.NET, tsc, Vitest; E2E not run), `requirements-review` and `pr-review` ran and every finding was decided as ruled (above); no second `pr-review`. With H, every inline-rules group is archived.

---

## §3.1 Inline rules G: turn order sits behind seam members ✅ DONE (2026-12-13)

*(group G of the inline-rules work, eighth in the order B, A, D, F, C, E, G, H; M, Ready, design pass and rulings 2026-12-13; 1, 5, 7 as in the shared DoR. Our lines as of `a20d4e4`; pret read at pokered `1982c0c`, pokecrystal `96e5274`. Doc rows: Residual timing, Menu action before the foe's choice, A binder's item turn, Guards, and the `ItemPriority` note in §5.0.2 of `GENERATION_SEAMS.md`. Cites: `core` = pokered `engine/battle/core.asm`, `ec` = pokecrystal `engine/battle/effect_commands.asm`.)*

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| G1 Priority, then Speed, then 50/50 | Battle.cs:206-224 | Quick Attack first, Counter last, then Speed, then 50/50 (core:370-412), read from each side's **selected** move | **Differs**: priority 0-3 by effect (core:815-849, data/moves/effects_priorities.asm), then Quick Claw, then Speed, then 50/50 (core:442-563) |
| G2 Items act at priority 6, switches at 7 | ItemAction.cs:28, SwitchAction.cs:19 | No such numbers: both run inside the battle menu (core:305, :2248) | The same, inside the menu (core:190, :4977, :5156-5214), but a trainer's foe has already chosen (core:177). Only Pursuit cuts in (:4157) |
| G3 A replacement doesn't act that turn | Battle.cs:349, :707, `RunSlotAsync` | It enters after the turn; the next turn starts at once (core:969-992) | **Differs**: it enters at the faint and doesn't act, but the between-turn effects still run on it (core:885, :211-223) |
| G4 The trap counts down at turn end | Battle.cs:249-252, `CountDownTrapOnItemTurn` | On the binder's own turn, its item turn included; the trap is released at turn end (core:3554-3566, :2261-2268, :683-697) | **Differs**: once between turns, after both sides acted (`HandleWrap`, core:1209-1264) |

**Gen 1 gap found by the pass** (by reading both sources, not reproduced in a run): pokered orders a turn by the selected
move, ours by the move on the action. They part when a side selects nothing: asleep or frozen it keeps its last selection
(core:310-312, :2938-2947), and held by a trap it has none (`CANNOT_MOVE`, :316-322, :2951-2955), so Speed decides. In ours
a sleeping or held creature whose menu pick is Quick Attack or Counter moves its slot. Only the order of messages and poison,
burn or Leech Seed ticks changes. The noted recharge case in `GEN_DIFFERENCES.md` (a called Hyper Beam) has the same cause.

**Rulings 2026-12-13** (all five recommendations accepted):
- **R1** One member, `PlayerActsFirst`, holds the whole order and absorbs `MenuTurnKeepsMoveOrder`. The priority numbers stay
  move data, mapped per generation by the importer. The tie roll is still drawn every turn, so seeded battles don't shift.
- **R2** `MenuActionResolvesBeforeFoeChoice` becomes `MenuActionTiming`: `BeforeFoeChoice` | `AfterFoeChoice`. The action always
  runs before the turn queue, so `ItemPriority`, `SwitchPriority`, `IBattleAction.Priority` and `AttackAction.Retarget` are
  deleted. pokecrystal treats items and switches alike, so the split foreseen in the 2026-11-15 ruling isn't needed.
- **R3** A new `ReplacementEntry`: `AfterTurn` | `BeforeTurnEnd`, both built.
- **R4** `TrapCountdown`: `BindersTurn` | `BetweenTurns`, absorbing `ItemTurnCountsDownTrap`.
- **R5** Fix the Gen 1 gap inside this item, by ordering on the selected move.

**Seam members** (`IBattleRules`; Gen 1 value first):
- `bool PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng)`, with `TurnSlot(int Speed, int? SelectedPriority,
  bool SpentInMenu)` (changed while building from `Creature Creature`, so the rule can't compute Speed under another rule set than
  the battle's; confirmed by Mo 2026-12-13). Gen 1 ignores `SpentInMenu`; Gen 2 puts such a player first.
- `MenuActionTiming MenuActionTiming`; `ReplacementEntry ReplacementEntry`; `TrapCountdown TrapCountdown`.

**Tests** (each with a `TestAltProfile` row or a test-local rule; each Gen 1 row must fail against its flipped value):
full battles for Quick Attack, Counter, Speed and a forced tie each way (`PriorityMoveContractTests`); the `TurnOrderTests` case
that sorts its own list is replaced, since it never runs the engine's order; a switch and an item seen or not seen by the foe's
choice (`BattleVoluntarySwitchTests`, `ItemActionBattleTests`); a replacement that doesn't act, and one whose side's counted
screen ticks on entry (`BattleForcedSwitchTests`); the binder's last-turn item (`BattleMenuUnderLockInTests`); for R5 a sleeping,
a held and a recharging creature whose pick is Quick Attack, on each side (`ResidualOrderTests`).

**Rulings after `requirements-review`, 2026-12-13:** `TurnSlot` keeps Speed; a replacement test row for the real Gen 2
combination (no poison tick on entry); a held player's pick loads nothing, pinned by a Counter test; a held creature's own
lock-in losing its selection is recorded as not modelled; tests for the foe's own Quick Attack and Counter and for the tie roll
drawn every turn.

**Rulings after `pr-review`, 2026-12-13:** all four code findings fixed: `IBattleAction.Source` removed; `TurnSlot` carries a null
priority for "no selection", read as 0 by Gen 1; a held foe's selection is decided where it is stored; `TurnOrderTests` renamed
`EffectiveSpeedTests`. No second `pr-review`.

**Doc corrections that come with it:** the Guards row says Gen 2 screens never tick on a turn that ends in a faint, which fails
when a replacement enters (core:211-223); the Menu-action and binder's-item rows are marked unverified for Gen 2, now answered.

**What shipped (2026-12-13):**
- `IBattleRules` members: `PlayerActsFirst(TurnSlot player, TurnSlot foe, IRandomSource rng)` with `TurnSlot(int Speed, int? SelectedPriority, bool SpentInMenu)` (a null priority means no selection, read as 0 by Gen 1), `MenuActionTiming`, `ReplacementEntry`, `TrapCountdown`. Removed: `MenuTurnKeepsMoveOrder`, `MenuActionResolvesBeforeFoeChoice`, `ItemTurnCountsDownTrap`, `IBattleAction.Priority` and `.Source`, `ItemPriority`, `SwitchPriority`, `AttackAction.Retarget`.
- Gen 1 fixes a player sees: the turn order reads each side's selected move (asleep, frozen or recharging keeps the last one; held by a trap has none, on an item turn too), and a held player's pick no longer loads a move, so a later Counter reads the one loaded before the trap.
- `TurnOrderTests` renamed `EffectiveSpeedTests`; its fake-queue case deleted.
- Docs updated: GENERATION_SEAMS, GENERATION_PROFILE, GEN_DIFFERENCES, PRODUCT_SPEC, STATE_MODEL, GAME_LOOP, ARCHITECTURE.

**Gate record.** `requirements-review` and `pr-review` ran and every finding was fixed as ruled (above); no second `pr-review`.

---

## §3.1 Inline rules E: the damage rules sit behind seam members ✅ DONE (2026-12-13)

*(group E of the inline-rules work, seventh in the order B, A, D, F, C, E, G, H; M–L, Ready, design pass and rulings 2026-12-13; 1, 5, 7 as in the shared DoR. Ruling 2026-12-03: a calculation that never varies in parts gets one member, so the whole base formula is one member, not one each for the `/50` and the `+2`. E12 (which hits build Rage) shipped 2026-12-08 and is archived. Our lines as of `acee285`; pret read at pokered `1982c0c`, pokecrystal `96e5274`. Doc rows: Damage formula, Staged stats, Direct damage vs immunity and Confusion self-hit in `GENERATION_SEAMS.md` §2. Cites: `core` = pokered `engine/battle/core.asm`, `effects` = `engine/battle/effects.asm`, `ec` = pokecrystal `engine/battle/effect_commands.asm`, `me/` = `engine/battle/move_effects/`.)*

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| E1 The base formula: 2L/5+2, /50, cap, +2, Defense at least 1 | DamageCalculator.cs:229-236 | core:4299-4465 | **Differs**: an item boost and the crit's ×2 sit between the /50 and the cap (ec:2900-3129) |
| E2 The /4 in the stat scaling | DamageCalculator.cs:240-256 | core:4107-4130 | **Differs**: repeats until both fit, and a 0 Defense becomes 1 too (ec:2614-2658) |
| E3 STAB first, then the types | DamageCalculator.cs:180-187 | core:5101-5185 | **Differs**: same order, but a non-immune hit never drops below 1 (ec:1262-1381) |
| E4 Which damage kinds a type immunity stops | AttackAction.cs:355-373 | core:3134-3150: all but the `SetDamageEffects` moves and Counter | **Differs**: all of them, Super Fang, Psywave and Counter included (data/moves/effects.asm:1237-1252, me/counter.asm:15-18) |
| E5 Super Fang halves HP, minimum 1 | DamageCalculator.cs:305, Ai/MoveEvaluators.cs:48 | core:4624-4641 | Same (ec:3180-3201) |
| E6 Seismic Toss and Night Shade deal the user's level | DamageCalculator.cs:309, Ai/MoveEvaluators.cs:47 | core:4642-4650 | Same (ec:3141-3146) |
| E7 A one-hit KO deals the target's HP | AttackAction.cs:847-855, DamageCalculator.cs:46, Ai/MoveEvaluators.cs:49 | me/one_hit_ko.asm:20-34: 65535, cut to the HP left (core:4703-4708) | Same (ec:5448-5455) |
| E8 Explosion faints its user, on a miss too | AttackAction.cs:730, :862 | core:3222-3237, effects:175-192 | Same (data/moves/effects.asm:139-151) |
| E9 A multi-hit move stops when the target faints | AttackAction.cs:799-816 | core:3238-3242, :5638-5642: stops, **and prints no "Hit N times" line** | Same (`checkfaint` ends the move before `endloop`, ec:2335-2420) |
| E10 A drain heals at least 1 | AttackAction.cs:824 | me/drain_hp.asm:9-13 | Same (ec:3847-3850) |
| E11 Dream Eater needs a sleeping target | AttackAction.cs:564 | core:5240-5246 | Same (ec:1625-1636) |
| E13 Stat stages stop at 6 either way | StatStages.cs:38, ItemEffects.cs:234, Ai/MoveEvaluators.cs:118-126 | effects:370-381, :590-600, core:4928-4930 | Same (ec:4163-4174, :4339-4349) |
| E14 A confusion self-hit deals at least 1 | DamageCalculator.cs:301 | No such rule: the formula's + 2 already gives at least 2 (core:3691-3697) | Same (ec:602-610) |
| E15 The multi-hit line's words (found by the design pass) | timeline.ts:988, ConsoleBattleEventEmitter.cs:221 | The player's says "Hit the enemy N times!", the foe's "Hit N times!" (data/text/text_2.asm:978-983, :1202-1206) | Both "Hit N times!" (data/text/battle.asm:763-773) |

Two Gen 1 gaps found by the pass (source-confirmed): E9, ours printed "Hit N times!" after a multi-hit KO; E15, ours
used the foe's wording for the player too.

**Rulings 2026-12-13 (design; all five recommendations accepted):**
- **R1** E1–E3 fold the members that are parts of the same calculation. `BaseDamage` absorbs `CritLevelMultiplier`,
  `CritDamageMultiplier` and `MaxBaseDamage`; `ScaleDamageStats` absorbs `DamageStatScaleThreshold` and
  `ScreenedStatWrapsAfterScaling`; `TypedDamage` absorbs `StabMultiplier`. `SelfDestructDefenseDivisor` stays.
- **R2** E4 replaces `FixedDamageChecksTypeImmunity` with one member that answers for every damaging move.
- **R3** E9's KO line is fixed inside this item.
- **R4** E15's wording is fixed inside this item.
- **R5** E14's unreachable minimum is deleted, not seamed.

**Seam members as designed** (`IBattleRules`; Gen 1 value first):
- E1 `int BaseDamage(int level, int power, int attack, int defense, bool isCrit)`. Gen 2's item boost joins it with Gen 2.
- E2 `(int Attack, int Defense) ScaleDamageStats(int attack, int defense)`.
- E3 `int TypedDamage(int damage, bool sameType, double firstMatchup, double secondMatchup)`.
- E4 `bool DamagingMoveChecksTypeImmunity(Attack move)`: false for the fixed, level, Super Fang and Psywave categories and Counter.
- E5 `int SuperFangDamage(Creature target)`; E6 `int LevelBasedDamage(Creature user)`; E7 `int OneHitKoDamage(Creature target)`,
  beside `OhkoDamageToSubstitute`. The live attack, Dev Mode's range and the AI all read them.
- E8 `bool SelfDestructFaintsUser(bool landed)`: true for both.
- E9 `MultiHitFaint MultiHitFaint`: `StopsWithoutLine` | `StopsWithLine`.
- E10 `int DrainHeal(Attack move, int damage)`; E11 `bool DreamEaterAffects(Creature target)`.
- E13 `int MaxStatStage`: 6. The six `StatStages.Raise*` helpers give way to `Raise(stat, delta, limit)`.
- E15 `MultiHitLine MultiHitLineFor(BattleSide side)`: `HitTheEnemy` for the player, `Hit` for the foe; `MultiHitCompleted` carries it.

**Tests as drafted** (each with a `TestAltProfile` row; each Gen 1 row must fail against its flipped value; existing Gen 1
pins reused): the base formula, stat scaling and STAB-and-type steps at pinned amounts, with the confusion self-hit
following the base formula (`DamageCalculationTests`, `ScreenContractTests`, `StabAndTypeEffectivenessContractTests`); a
normal hit, a one-hit KO and Seismic Toss into an immune type (`ImmunityContractTests`); Super Fang, level and one-hit KO
damage, each asserting the hit, Dev Mode's range and the AI's score (their own contract classes, `MoveEvaluatorTests`);
Explosion's user after a hit and a miss (a full battle); a multi-hit KO on an early strike and on the last one printing no
line, and the line's words per side (`MultiHitContractTests`, the projection pin, Vitest); a 1-damage drain
(`DrainContractTests`); Dream Eater on an awake foe (`DreamEaterContractTests`); the stage cap for a move, an X item, Rage
and the AI (`StatStageMoveContractTests`, `ItemEffectTests`, `RageContractTests`, `MoveEvaluatorTests`).

**Not in this item:** the AI's Psywave estimate (the user's level) is a ranking heuristic, not a game rule.

**What shipped (2026-12-13):**
- `IBattleRules` members: `BaseDamage`, `TypedDamage`, `ScaleDamageStats`, `DamagingMoveChecksTypeImmunity`,
  `SuperFangDamage`, `LevelBasedDamage`, `OneHitKoDamage`, `SelfDestructFaintsUser`, `DrainHeal`, `DreamEaterAffects`,
  `MaxStatStage`, `MultiHitFaint`, `MultiHitLineFor`. Removed: `StabMultiplier`, `DamageStatScaleThreshold`,
  `ScreenedStatWrapsAfterScaling`, `FixedDamageChecksTypeImmunity`, `CritLevelMultiplier`, `CritDamageMultiplier`,
  `MaxBaseDamage`.
- Two Gen 1 fixes a player sees: a multi-hit KO prints no hit count; the player's line is "Hit the enemy N times!", the
  foe's "Hit N times!". `MultiHitCompleted` carries `Line` to the client. Other Gen 1 play is unchanged.
- `StatStages.Raise(stat, delta, limit)` replaced the six `RaiseX` helpers; the tests keep them as extension methods
  (`TestSupport/StatStagesExtensions.cs`).
- Break-checks: 40 rule values and call sites were broken one at a time before the review rulings and each failed at
  least one test; the full-battle Explosion test was break-checked separately afterwards.
- Rulings by Mo after requirements-review: the multi-hit line always says "times!", also for a count of 1;
  `StatStageRatio` keeps its fixed table centre of 6. The dual-type multiplier order was closed on the existing "not
  modelled" note in `GEN_DIFFERENCES.md`.
- Rulings by Mo after pr-review: the alt profile's `TypeReducedZeroDamageMisses` override deleted (it could no longer do
  anything); the unreachable Attack minimum in `BaseDamage` deleted; the new entry "The foe's AI ignores immunity for one-hit
  KO moves" filed (shipped 2026-12-15, archived above). No second pr-review ran after the rulings.
- Fixed without a ruling: stale ±6 "gen-agnostic" wording in `IBattleRules` and `GENERATION_SEAMS.md`, a stale AI
  evaluator comment, the Dream Eater test summary, stale references to `FixedDamageChecksTypeImmunity`.

**Gate record.** Format clean, Rider lint PASS, `.\test.ps1 -Dotnet -Web` green on the final code (E2E not run);
`requirements-review` and `pr-review` ran and Mo ruled on every finding (above).

---

## §3.1 Inline rules C: lock-in moves sit behind seam members ✅ DONE (2026-12-13)

*(group C of the inline-rules work, sixth in the order B, A, D, F, C, E, G, H; M, Ready, design pass 2026-12-11, rulings 2026-12-11: all five recommendations. C4 (when a two-turn move pays PP) shipped 2026-12-08 and is archived separately. Our lines as of `ce46825`; pret read at pokered `1982c0c`, pokecrystal `96e5274`. Cites: `core` = pokered `engine/battle/core.asm`, `effects` = `engine/battle/effects.asm`, `ec` = pokecrystal `engine/battle/effect_commands.asm`, `me/` = `engine/battle/move_effects/`.)*

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| C1 Rage locks its user in until it leaves | LockInMechanics.cs:189 | core:3568-3579 | **Differs**: no lock (`CheckPlayerLockedIn` core:581-605); any other move, item or switch ends Rage at selection (core:658-664, :680-698, enemy :5915-5920) |
| C2 A trap locks the binder in and repeats the hit | LockInMechanics.cs:274-279 | core:3554-3566 | **Differs**: no lock; the victim loses 1/16 a turn instead (ec:5612-5637, core:1209-1264) |
| C3 A two-turn move charges exactly one turn | LockInMechanics.cs:104-135 | core:3096-3116 | **Differs**: Solar Beam skips the charge in sun (`BattleCommand_SkipSunCharge` ec:6535-6541); else the same (ec:5464-5489) |
| C5 Bide's release is typeless, skips the hit test and fails on nothing stored | LockInMechanics.cs:234-253, AttackAction.cs:140-150 | core:3503-3529 (skips damage calc and `MoveHitTest`, :3524-3528) | **Differs**: same failure (me/bide.asm:45-50), but the release runs `resettypematchup` (a type immunity misses) and `checkhit` (data/moves/effects.asm:795-809, ec:1473-1490) |
| C6 A missed rampage turn still counts | LockInMechanics.cs:164 | core:3531-3552 | Same: `checkrampage` counts down before `checkhit` (ec:4887-4921, data/moves/effects.asm:811-817) |

- **2 Design pass:** done 2026-12-11. Rulings: C2 seams the lock only, and Gen 2's 1/16 trap residual (its own
  residual step, lines and Substitute check) is recorded in `GENERATION_SEAMS.md` as "built with Gen 2", so with
  `BindingLocksUser` false a trapped victim takes no tick (reachable only on a test profile); C1 builds `WhileChosen`
  in full, the selection-time end included; C5 builds the `TypeImmunity` and `HitTest` paths now; C3's member takes
  the move only, weather joins it with Gen 2; C6's alternative is `EndsRampage`, after which the usual rampage-end
  confusion rules apply.
- **3 Seam members** (`IBattleRules`; Gen 1 value first):
  - C1 `RageLock RageLock` — `UntilUserLeaves` | `WhileChosen`. `RageMechanic.ForcedMove` forces Rage only under
    `UntilUserLeaves`; under `WhileChosen`, `Battle` ends a creature's Rage (`IsRaging`, `RageMove`) when it builds an
    action for it that is not Rage (another move, an item, a switch), before either side moves.
  - C2 `bool BindingLocksUser` — `true`. `BindingMechanic.ForcedMove` returns null when false.
  - C3 `bool SkipsChargeTurn(Attack move)` — `false`. `TwoTurnMechanic.OnCommit` on a non-continuation returns
    `Proceed` when true: no charge state, no `ChargingUp`, no semi-invulnerability, the up-front PP stands.
  - C5 `BideReleaseChecks BideReleaseChecks` — flags `NothingStoredFails`, `TypeImmunity`, `HitTest`; Gen 1
    `NothingStoredFails`, Gen 2 all three. `BideMechanic.OnRelease` fails on 0 stored only under `NothingStoredFails`;
    the release in `AttackAction` meets a type immunity ("no effect") under `TypeImmunity` and rolls the hit test under
    `HitTest` before dealing the damage.
  - C6 `RampageMissedTurn RampageMissedTurn` — `Counts` | `EndsRampage`. The miss paths tell the lock-in context the
    turn missed; `RampageMechanic.OnTurnEnd` ends the rampage on a miss under `EndsRampage`.
- **6 Tests as drafted** (full battles, each alt row a `TestAltProfile` override; each Gen 1 row must fail against its
  flipped value; an existing Gen 1 pin is reused rather than duplicated):
  - `RageContractTests`: `Rage_WhileChosenLock_AnotherMoveEndsRage` (turn 2 Tackle is chosen, nothing forced, the
    foe's hit raises no Attack).
  - `BindingContractTests`: `Binding_UnlockedBinder_ChoosesItsNextMove`.
  - `TwoTurnMoveContractTests`: `TwoTurn_SkippedCharge_StrikesOnTheFirstTurn` (no charging line, damage on turn 1,
    never semi-invulnerable, PP paid once).
  - `BideContractTests`: Gen 1 `Bide_Release_HitsAGhost`, `Bide_Release_SkipsTheHitTest`; alt
    `Bide_ReleaseWithTypeImmunity_GhostIsUnaffected`, `Bide_ReleaseWithHitTest_CanMiss`,
    `Bide_ReleaseWithoutEmptyCheck_PrintsNoFailure`.
  - `RampageContractTests`: Gen 1 `Rampage_MissedTurn_StillCounts`; alt `Rampage_MissEndsRampage`.
- **1, 4, 5, 7:** as in the shared inline-rules DoR; every Gen 1 cell is cited.

**What shipped (2026-12-13):**
- `IBattleRules` members, Gen 1 value first: `RageLock` (`UntilUserLeaves` | `WhileChosen`), `BindingLocksUser` (true),
  `SkipsChargeTurn(move)` (false), `BideReleaseChecks` flags (`NothingStoredFails` only), `RampageMissedTurn`
  (`Counts` | `EndsRampage`). Gen 1 play is unchanged.
- `ILockInMechanic.ForcedMove` and `IsLockedIn` take the rules. `Battle.EndRageUnlessChosen` ends Rage on each side as
  another action is chosen under `WhileChosen`. `AttackAction.UnleashLands` runs Bide's type-immunity check and hit
  test; `EndMissedLockIn` sets `LockInContext.Missed` on the failed-hit paths; the accuracy roll moved into
  `RollsAMiss` and the matchup into `Effectiveness`, with the same draw order.
- Tests (full battles, named in each file's sentence style, not the entry's drafted names): `RageContractTests`,
  `BindingContractTests`, `TwoTurnMoveContractTests`, `BideContractTests`, `RampageContractTests`, each with a
  `TestAltProfile` row. Each new test failed when its value or code was broken. Beyond the entry's list:
  `Gen1RagesLockedTurnsSpendNoPp`, `UnderAWhileChosenLockEachRageTurnSpendsPp`,
  `UnderAWhileChosenLockAFoesRageEndsAsItChoosesAnotherMove`, `UnderAWhileChosenLockUsingAnItemEndsRage`,
  `UnderTheRulesATypeImmuneTurnEndsTheRampageIntoConfusion`,
  `UnderTheRulesAReleaseThatFailsLeavesCounterNothingToAnswer`,
  `UnderAHitTestedReleaseBideMissesAFoeThatHasFlownUp`. The existing `AFoesSelfTargetingMoveNeverRollsAccuracy` test got
  a Swift finisher: with Bide always missing it looped forever and filled memory.
- Rulings by Mo after requirements-review (2026-12-13): a type immunity counts as a miss for `RampageMissedTurn`; the
  `WhileChosen` PP test added. Fixed without asking: the Gen 2 Bide failure line in the docs.
- Rulings by Mo after pr-review (2026-12-13): a failed Bide release zeroes the last damage, so Counter has nothing to
  answer; the out-of-reach release test added; no second pr-review run. Fixed without asking: stale and banned
  comments, doc notes on `SkipsBattleMenu` under `WhileChosen`, on the trap surviving a lost turn in Gen 2 and on which
  states skip the Gen 2 menu, the `STATE_MODEL` Rage row, the test helper renamed `OpenWithRage`.
- Left for Gen 2, recorded in `GENERATION_SEAMS.md` §2: the trap's 1/16 residual and its lines, the trap surviving a
  lost turn, Solar Beam's weather check, Bide's "But it failed!" line.

**Gate record.** Format, lint and `.\test.ps1 -Dotnet` green on the final code (E2E not run); `requirements-review` and `pr-review` ran and Mo ruled on every finding (above).

---

## §3.1 The client's move menu asks the server which moves are selectable ✅ DONE (2026-12-10)

*(S, Ready and greenlit; split from F-b by Mo 2026-12-10, after requirements-review; entry confirmed by Mo the same day, with the overridden-rule test added. `pk` = pokered.)*
- **1 Intent + acceptance:** FIGHT opens the move list or spends the turn as Struggle on the server's answer, so a
  generation whose selectability differs reaches the client with no client change. Gen 1 play is unchanged.
- **2 Design status:** designed. `MoveInfo` (`BattleEvents.cs`, built in `Battle` for `TurnStarted`) gains
  `bool Selectable` = `_rules.MoveSelectable(move, player)`; `SignalRBattleEventEmitter` projects it;
  `moveMenu.ts hasUsableMove` reads `m.selectable`, and a move button is clickable only when it is selectable. The PP
  and Disable display stay as they are.
- **3 Gen-variable surface:** none new; it carries F-b's `MoveSelectable` to the client.
- **4 Gen 1 source of truth:** F-b's (`AnyMoveToSelect`, pk core:2715-2756).
- **5 Data vs runtime:** runtime only.
- **6 Tests:** `WebEventContractTests` pins `Selectable` on the `TurnStarted` projection, true and false (a 0-PP and a
  disabled move), and a case whose test-local rules make a move with PP unselectable projects `Selectable: false`
  (the acceptance's "no client change"); the tripwire `ClientHasUsableMove_MirrorsCanSelectAnyMove` is removed; Vitest
  for `hasUsableMove` on the flag and for an unselectable button.
- **7 Dependencies:** F-b, shipped 2026-12-10 and archived: met.

**What shipped.**
- Server: `MoveInfo.Selectable` (= `IBattleRules.MoveSelectable(move, player)`, set in `Battle` for `TurnStarted`),
  projected by `SignalRBattleEventEmitter`. The unread `MoveInfo.Disabled` is removed from the record, `Battle`, the
  projection and the client type.
- Client: `moveMenu.ts hasUsableMove` reads `selectable` (an empty list stays usable); new `moveButtonClickable` and
  exported `EMPTY_MOVE_NAME`, used by `BattleScreen.tsx MoveMenu` and the Ether picker's padding. `PpTargetPicker` takes
  `PpSlotMove` (a Pick of `MoveInfo`) because it is fed both TurnStarted moves and PlayerOverview `MoveRows`. Long
  comments in `moveMenu.ts` and `handleFight` cut to one-line pointers; the reasoning is in `FRONTEND_PLAN.md`.
- Tests: `WebEventContractTests.TurnStarted_MoveProjection_CarriesSelectableFromTheRules` (full battle through
  `MapEvent`; Gen 1 rows 0-PP false, disabled false, plain true; an overridden row through the now-shared
  `TackleUnselectableRules` in `TestSupport/DelegatingBattleRules.cs`, also used by `StruggleContractTests`); the
  tripwire `ClientHasUsableMove_MirrorsCanSelectAnyMove` and its unused source-reading helpers removed; Vitest
  `moveMenu.test.ts` for the flag and `moveButtonClickable` (including an empty slot marked selectable).
  Sabotage-verified on both sides.
- Docs: `FRONTEND_PLAN.md` (Out-of-PP FIGHT -> Struggle), `GENERATION_SEAMS.md` Struggle row, `GEN_DIFFERENCES.md` (new
  "Not modelled: the move menu's refusal lines").

**Rulings by Mo.** After requirements-review: the greyed button kept over pokered's "No PP left for this move!" /
"The move is disabled!" re-prompt, recorded in `GEN_DIFFERENCES.md` (verified in pk core.asm:2643-2679,
data/text/text_2.asm:962-970); the screen-wiring test waived (no component-test tooling) with an empty-slot Vitest case
added; the dead `Disabled` field removed. After pr-review: the two-line test summary and `handleFight`'s stale comment
cut to one line (fixed in-session); the empty-slot constant shared and `TackleUnselectableRules` moved to TestSupport;
two advisories left (`Selectable` defaulting to true; the test setting Disable state directly).

---

## §3.1 Inline rules F-c: the opponent never spends PP ✅ DONE (2026-12-10)

*(group F-c of the inline-rules work, S–M, Ready and greenlit; split from F-b by Mo 2026-12-10, entry confirmed the same day; designed in F-b's pass. Closes the "not modelled" note in `GEN_DIFFERENCES.md`. Rulings by Mo: entry item 6, `FailureAnnouncementTests.Gen1DisableOnAFoeWithNoPpLeftSaysButItFailed` renamed `DisableOnAPayingFoeWithNoPpLeftSaysButItFailed` and run with a paying foe; after the test step, three existing tests adjusted: the Wrap switch-in test runs with a paying foe, the alt Disable no-PP test sets a paying foe on both rows, the foe's Mirror-Moved Mimic test asserts full PP; after requirements-review, the Gen 2 pokecrystal cite finding closed, verified against pokecrystal master; after pr-review, the `PaysPp(BattleSide)` seam-shape advisory waived, the approved `bool OpponentPaysPp` kept, and the `:5841` cite corrected to `:5842` in `GENERATION_SEAMS.md`.)* `pk` = pokered, `pc` = pokecrystal.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| F11 Who pays PP | `AttackAction` (`_selectedMove!.PowerPointsCurrent--`), `TwoTurnMechanic` (the charge refund and the release payment, `LockInMechanics.cs`) | The player only: `DecrementPP` writes `wBattleMonPP` and the party's PP, called only from `PlayerCanExecuteMove` (pk engine/battle/decrement_pp.asm; core:3119). `SelectEnemyMove` never reads PP and Struggles only when the enemy's only move is disabled (core:2960-2966). **Ours was: the foe pays PP and Struggles when it runs out** | **Differs**: both sides pay (`BattleCommand_DoTurn` `.consume_pp`, pc effect_commands.asm:979-990, :1021-1035), and the enemy skips 0-PP and disabled moves (`ParseEnemyAction`, core:5842-5862) |

- **1 Intent + acceptance:** under Gen 1 the opponent's PP never drops, so it never Struggles from running out; with
  F-b's `MoveSelectable` that leaves pokered's enemy rule (only a lone disabled move Struggles). The player is
  unchanged. A `TestAltProfile` row shows a paying opponent running out and Struggling.
- **2 Design status:** designed.
- **3 Gen-variable surface:** `bool OpponentPaysPp`: Gen 1 `false`. `AttackAction` computes `paysPp = side is Player ||
  OpponentPaysPp`, gates the PP decrement and passes `LockInContext.PaysPp`; `TwoTurnMechanic` gates the charge refund
  (and so the release payment). The Disable note "against a non-link enemy pokered skips the PP check"
  (`GENERATION_SEAMS.md` Disable row, `GEN_DIFFERENCES.md`) became unreachable and was reworded; the Two-turn PP row's
  "pokered's foe never pays (not modelled)" closed.
- **4 Gen 1 source of truth:** pokered as cited; Gen 2 from pokecrystal as cited.
- **5 Data vs runtime:** runtime only.
- **6 Tests** (each Gen 1 row seen failing against its flipped value): `DamageContractTests.AGen1OpponentSpendsNoPp`
  (Gen 1 and alt rows), `StruggleContractTests.AGen1OpponentNeverStrugglesFromPp` (a one-move foe past its PP keeps
  using it; the alt row Struggles) and `AnOpponentWhoseOnlyMoveIsDisabledStruggles`,
  `TwoTurnMoveContractTests.AGen1OpponentsTwoTurnMoveSpendsNoPp` (ends mid-charge so an ungated refund shows). Test
  support: `ScriptableRules.OpponentPays`, `CopyingMoveRules.OpponentPays`, `TestAltProfile` → `true`.
- **7 Dependencies:** F-b, shipped 2026-12-10 and archived: met.

**Gate record.** Format, lint and `.\test.ps1 -Dotnet -Web` green on the final code; `requirements-review` and `pr-review` ran and Mo ruled on every finding (in the header above).

---

## §3.1 Inline rules F-b: Struggle and single moves sit behind seam members ✅ DONE (2026-12-10)

*(group F-b of the inline-rules work, fifth in the order B, A, D, F, C, E, G, H; M, Ready and greenlit 2026-12-10.)* (design pass 2026-12-10; rulings by Mo 2026-12-10:
Struggle rolls accuracy, the opponent's PP split into F-c, Struggle's move data waived; after requirements-review: a
player held by the foe's trap prints no line (`TrapSkipsMoveMenu`), the STAB test runs the real alt profile, the
test-local `MoveSelectable` swap and the separate Rest alt theory accepted, the Rampage assertion narrowed to the enemy,
the client's selectable flag split into its own entry; after pr-review: the name and id projection pins and a
sleep-turn test added, Rest's status sound restored, the unread `TurnContext.DisabledMove` removed, `HazeAlt` renamed
`AltRules`, the line on an invalid non-FIGHT input choice waived). Split from F on 2026-12-09
(F-a, copying moves, shipped and is archived). `pk` = pokered, `pc` = pokecrystal.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| F5 Struggle is a Normal move with STAB and the type chart | `DamageCalculator` STAB and matchup step, `AttackAction.ChecksTypeImmunity` | A plain Normal move (pk data/moves/moves.asm:178): STAB, the chart, a Ghost is immune | **Differs**: `BattleCommand_Stab` returns for Struggle (ec:1214-1219): no STAB, no matchup, hits a Ghost |
| F6 Struggle never rolls accuracy | `AttackAction.Connects` (`usingStruggle` in `skipsAccuracyRoll`) | Rolls through `MoveHitTest` like any move (core:5228), so the 1/256 miss **and the accuracy and evasion stages** apply | Same: `BattleCommand_CheckHit` has no Struggle case (pc effect_commands.asm, Struggle only at :979, :1218) |
| F7 When Struggle is forced, and its line | `Creature.CanSelect`/`CanSelectAnyMove` (14 call sites); no line today | Player: every move at 0 PP or disabled, the disabled slot's PP ignored; prints "<MON> has no moves left!" (`AnyMoveToSelect`, pk core:2715-2756; data/text/text_2.asm:972-975). Enemy: see F-c | Same rule and line for the player (`CheckPlayerHasUsableMoves`, pc core:5740-5785; data/text/battle.asm:332-335); the enemy skips 0-PP and disabled moves (`ParseEnemyAction`, :5841-5862) |
| F8 Splash's line | `SplashEffect`; `timeline.ts`, the console emitter | "No effect!" (`SplashEffect` → `PrintNoEffectText`, effects:1283-1285, :1396-1402; data/text/text_3.asm:200-202). **Ours prints "But nothing happened!"** | **Differs**: "But nothing happened." (pc move_effects/splash.asm, data/text/battle.asm:884-887) |
| F9 Rest heals fully, replaces any status, and its lines | `RestEffect` | Heals to max HP, overwrites any status with 2 turns of sleep (me/heal.asm:20-48), prints "<USER> started sleeping!" or, with a status, "<USER> fell asleep and became healthy!" (data/text/text_3.asm:274-283), **then** the HP fill and "regained health!" (heal.asm:86-98). **Ours prints "regained health!" then "fell asleep!"** | Same heal and replacement (ec:6033-6083); "<USER> went to sleep!" with no status, the same "became healthy" line otherwise (data/text/battle.asm:567-576), then the heal |

- **1 Intent + acceptance:** the shared DoR above. Gen 1 changes in four player-visible places, each a fidelity fix
  found by the pass: Struggle can miss, the player's FIGHT with nothing selectable prints "has no moves left!", Splash
  prints "No effect!", and Rest prints pokered's line before the heal.
- **2 Design status:** designed (this entry).
- **3 Gen-variable surface:** `IBattleRules` members, each with a `TestAltProfile` value.
  - F5: `StruggleTyping StruggleTyping`: `NormalMove` (Gen 1) or `Typeless` (no STAB, a neutral matchup, no type
    immunity). The STAB-and-matchup step and `ChecksTypeImmunity` ask it for Struggle.
  - F6: no member. The `usingStruggle` exception leaves `skipsAccuracyRoll`, so Struggle goes through `RunsHitTest`,
    `GetHitThreshold` and `HitRollOrder` like any powered move. Overturns the 2026-11-15 known-gap ruling, whose
    premise (a 1/256 roll only) missed the stages (Mo, 2026-12-10).
  - F7: `bool MoveSelectable(PokemonAttack move, Creature user)`: Gen 1 PP above 0 and not the disabled slot; alt adds a
    rule the tests can see (e.g. a named move is never selectable). `Creature.CanSelect`/`CanSelectAnyMove` take the
    rules; the client mirror `moveMenu.ts hasUsableMove` stays a mirror. `NoMovesLeftLine NoMovesLeftLine`: one value,
    `HasNoMovesLeft`. New event `NoMovesLeft(CreatureName, CreatureId, Line)`, emitted for the player only, when FIGHT
    resolves to Struggle, before the move; projected and worded in the client and the console. `bool
    TrapSkipsMoveMenu` (Gen 1 `true`, pk core:316-322; alt `false`): a player held by the foe's trap reaches no move
    menu, so it gets no line.
  - F8: `SplashLine SplashLine`: `NoEffect` (Gen 1, "No effect!") or `ButNothingHappened` ("But nothing happened.").
    New event `SplashResolved(CreatureName, CreatureId, Line)` replaces Splash's use of `ButNothingHappened`. That event
    stays for the stat-cap line (`StatCapAnnouncement.NothingHappened`), whose client and console wording is corrected
    from "But nothing happened!" to pokered's "Nothing happened!" (data/text/text_3.asm:196-198), a wording-only fix.
  - F9: `double RestHealFraction` (1.0, beside `RecoverHealFraction`); `bool RestReplacesStatus` (Gen 1 `true`; alt
    `false` fails a statused user with `HealFailureAnnouncement`); `RestLine RestLine`: `StartedSleeping` (Gen 1) or
    `WentToSleep`. New event `Rested(CreatureName, CreatureId, Line, CuredStatus)` replaces Rest's `StatusApplied`
    and comes before `Healed`; the client sets the sleep badge from it.
  - Waived by Mo 2026-12-10: Struggle's power, accuracy and type stay as move data in `Creature.cs` (`moves.db` has a
    `struggle` row the game doesn't read); `GENERATION_SEAMS.md` notes it.
- **4 Gen 1 source of truth:** pokered and pokecrystal as cited, all read in this pass. Nothing unchecked.
- **5 Data vs runtime:** runtime only.
- **6 Tests** (full battles; each Gen 1 row seen failing against a flipped value):
  - New `StruggleContractTests`: `StruggleTakesStabAndTheTypeChartOnlyAsANormalMove` (Gen 1 and real alt-profile rows),
    `APlayerHeldByTheFoesTrapReachesNoMenuToSayItHasNoMovesLeft` (Gen 1 and alt rows),
    `ASleepingPlayerReachesNoMenuToSayItHasNoMovesLeft`,
    `StruggleRollsAccuracyLikeAnyMove` (misses a +6-evasion foe on a forced roll; an alt `RunsHitTest` row hits),
    `AnOutOfPpPlayerPrintsNoMovesLeftThenStruggles` (an enemy Struggle prints nothing),
    `TheSeamDecidesWhichMovesAreSelectable` (a test-local swap: alt battles use Splash as filler).
  - `TypeImmunityContractTests.StruggleAgainstGhostHasNoEffectAndNoRecoil` gains a `Typeless` row that hits and
    recoils; `RollOrderContractTests.StruggleRollsCritAndDamageWithNoAccuracyDrawMirroringTheKnownGap` flips and is
    renamed `StruggleRollsCritAndDamageThenAccuracyLikeAnyMove`.
  - `UniqueMoveEffectContractTests.SplashPrintsItsGenerationsLine` (Gen 1 and alt rows).
  - `RestContractTests.RestHealsFullyAndReplacesAnyStatus` (each status), `AnAltProfileRestHealsHalfAndFailsOnAStatusedUser`
    and `RestPrintsItsLineBeforeTheHeal` (no status, a cured status, the alt line).
  - Struggle now misses an always-miss battle, so three tests that ended only through it were given an ending:
    `RampageContractTests.MissedTurnsStillCountTowardTheLock` and `ForceFleeTests.TheSeamDecidesWhetherWhirlwindRollsAccuracy`
    (the foe uses Swift), and `BattleAiTests.Input_ExcludesOutOfPpAndDisabledMoves` sets the creature's Disable.
  - `WebEventContractTests` pins `NoMovesLeft`, `SplashResolved` and `Rested`; Vitest per line, the stat-cap rewording
    included.
- **7 Dependencies:** none.

**Gate record.** Format, lint and `.\test.ps1 -Dotnet -Web` green on the final code; `requirements-review` and `pr-review` ran and Mo ruled on every finding (in the header above). The two follow-ups it split off, F-c (the opponent never spends PP) and the client's selectable-move menu, shipped 2026-12-10 and are archived above.

---

## §3.1 Inline rules F-a: copying moves and the last-move record sit behind seam members ✅ DONE (2026-12-09)

*(group F-a of the inline-rules work, fourth in the order B, A, D, F, C, E, G, H; M–L, Ready and greenlit; F-b, Struggle and single moves, is archived above.)* *(design pass 2026-12-09, rulings by Mo
2026-12-09: all five recommendations; F was split into F-a and F-b for the pass).* Doc rows: `GENERATION_SEAMS.md:125`
(Disable; it wrongly dates the last-used-move rule to Gen 3, and Gen 2 has it) and `:126` (Conversion; its Gen 2 cell is
now confirmed). Code is named by method, since the audit's line numbers have shifted.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| F1 Disable takes a random move with PP | `DisableEffect.Apply` | effects:1287-1367 | **Differs**: the target's last-used move; fails on none, Struggle or a slot at 0 PP (me/disable.asm:19-44); 2–8 turns, already `RollDisableTurns` |
| F2 Conversion copies the target's types, and its line | `ConversionEffect.Apply`; `timeline.ts` and the console emitter | me/conversion.asm; "Converted type to <TARGET>'s!" (data/text/text_3.asm:264-266). Ours prints "… changed its type to …!" | **Differs**: a random type of the user's own moves that it doesn't have, set as both types; "But it failed!" when none (me/conversion.asm); "<USER> transformed into the <TYPE>-type!" (data/text/battle.asm:853-857) |
| F3 What Transform copies, 5 PP a move | `TransformEffect.Apply` | me/transform.asm:57-132, 5 PP at :105-117 | **Differs**: fails on a transformed target (me/transform.asm:3-6), clears the user's Disable (`ResetActorDisable`), Sketch gets 1 PP; the copied set is the same |
| F4 A Mimic copy keeps the slot's PP and writes the calling slot | `MimicEffect.Apply`, `AttackAction` (the calling slot) | effects:1262-1267 writes only the move id, into the slot at `wPlayerMoveListIndex`; no known-move check (:1205-1267). Re-read this pass | **Differs**: the target's last-used move; fails on none, Struggle or a move the user knows; writes its own Mimic slot at 5 PP (me/mimic.asm); Metronome can't call it (data/moves/metronome_exception_moves.asm) |
| F10 Only a turn that prints "used" records the last move | `AttackAction.ExecuteAsync`, `TwoTurnMechanic.OnCommit` | The charge turn skips `DisplayUsedMoveText` (core:3101-3116); used_move_text.asm:9-19 | **Differs** for a two-turn move: recorded on the charge turn (ec:5530-5537), not on release (used_move_text.asm:29-38). The rest is the same: Bide's release skips the line (me/bide.asm), a rampage continuation prints it (data/moves/effects.asm:811-816) |

- **2 Design status:** designed (this entry). Gen 1 behaviour is unchanged except F2's line, which becomes pokered's (a
  fidelity fix found by the pass). Three Gen 2 arms are new mechanics, built in full: Disable and Mimic keyed on the last
  move share `Creature.LastMoveBesidesStruggle` (Disable then takes the slot holding that move by number); Conversion
  draws from the user's own move types.
- **3 Gen-variable surface:** `IBattleRules` members, each with a `TestAltProfile` value.
  - F1: `DisableTarget DisableTarget`: `RandomMoveWithPp` (Gen 1) or `LastMoveUsed`, the target's slot holding its last
    move, failing with `PrimaryEffectFailureAnnouncement` on none, on Struggle or on a slot at 0 PP.
  - F2: `ConversionSource ConversionSource`: `TargetsTypes` (Gen 1) or `OwnMoveType`, a random type among the user's
    moves' types that is neither of its types, set as both; "But it failed!" when none. `ConversionLine ConversionLine`:
    `ConvertedToTargetsType` (Gen 1, "Converted type to <TARGET>'s!") or `TransformedIntoType` ("<USER> transformed into
    the <TYPE>-type!"). `ConvertedType` gains the target's name and `Line`, wired in all four places.
  - F3: `TransformCopiedTraits TransformCopies`, flags Species, Types, Stats, Stages, Moves; Gen 1 all, alt drops Stages.
    Species carries base Speed; `TransformCopiesStoredStats` stays as it is. `int TransformedMovePp(Attack move)`: Gen 1
    5, replacing `Math.Min(5, PowerPointsMax)` (no Gen 1 move a moveset holds has under 5 max PP; `moves.db` checked,
    only Struggle has 1). `bool TransformFailsOnTransformedTarget`: Gen 1 `false`; alt `true` prints "But it failed!".
    `bool TransformClearsUsersDisable`: Gen 1 `false`.
  - F4: `int? MimicCopyPp`: Gen 1 `null`, the slot keeps its PP; alt 5. New `MimicPick.TargetsLastMove`: the target's
    last move, failing on none or Struggle. `bool MimicFailsOnKnownMove`: Gen 1 `false`. `MimicSlot MimicWritesInto`:
    `CallingSlot` (Gen 1) or `OwnMimicSlot`, the user's own Mimic slot, failing when it has none (pokecrystal's walk
    past the move list is not modelled).
  - F10: `TwoTurnTurn TwoTurnMoveRecordedOn`: Gen 1 `ReleaseTurn`; alt `ChargeTurn`, where the charge turn records and
    the release doesn't. `TwoTurnPpTurn` is renamed `TwoTurnTurn` and shared with `TwoTurnMovePaysPpOn`.
  - Not members, noted in `GEN_DIFFERENCES.md` for a Gen 2 sprint: Gen 2 keeps two last-move records that part only on
    clears; its Mimic and Transform clear the user's own record (`ClearLastMove`).
- **4 Gen 1 source of truth:** pokered as cited, F4 re-read in this pass; Gen 2 from pokecrystal as cited. Nothing
  unchecked.
- **6 Tests** (full battles; each Gen 1 row seen failing against a flipped value). Gen 1 quirks asserted: Disable never
  picks a move at 0 PP; Transform gives 5 PP whatever the max; a transformer keeps its Disable; a Mimic copy spends
  Mimic's PP; a two-turn move's charge turn leaves the last move as it was.
  `DisableContractTests`: `DisableNeverPicksAMoveWithoutPp`, `AnAltProfileDisableTakesTheFoesLastMove`,
  `AnAltProfileDisableFailsWhenTheFoeHasNotMovedOrStruggled`, `AnAltProfileDisableFailsWhenTheLastMovesSlotHasNoPp`,
  `AnAltProfileTransformClearsTheUsersDisable`. `ConversionContractTests`: `AnAltProfileConversionTakesATypeFromItsOwnMoves`,
  `AnAltProfileConversionFailsWhenItAlreadyHasEveryMoveType`, `ConversionPrintsTheSeamsLine`. `TransformContractTests`:
  `TheSeamSetsEachCopiedMovesPp`, `AnAltProfileTransformFailsOnATransformedTarget`, `TheSeamDecidesWhatTransformCopies`.
  `MimicContractTests`: `AnAltProfileMimicCopyHasFivePp`, `AnAltProfileMimicCopiesTheFoesLastMove`,
  `AnAltProfileMimicFailsWhenTheFoeHasNotMovedOrStruggled`, `AnAltProfileMimicFailsOnAMoveTheUserKnows`,
  `AnAltProfileMirrorMovedMimicWritesIntoTheUsersOwnMimicSlot`. `MirrorMoveContractTests`:
  `TheSeamDecidesWhetherATwoTurnMoveIsRecordedOnItsChargeTurn`. `WebEventContractTests`: the `ConvertedType` projection.
  Vitest: one case per Conversion line, the existing `ConvertedType` case moved to pokered's line.
- **1, 5, 7:** the shared DoR above; runtime only; no dependencies.

- **Shipped:** Disable's target, Conversion's source and line, Transform's copied traits, PP, transformed-target failure and Disable clear, Mimic's pick, PP, known-move failure and write slot, and the turn a two-turn move is recorded on all go through `IBattleRules`: `DisableTarget`, `ConversionSource`, `ConversionLine`, `TransformCopies` (flags `TransformCopiedTraits`), `TransformedMovePp`, `TransformFailsOnTransformedTarget`, `TransformClearsUsersDisable`, `MimicCopyPp`, `MimicFailsOnKnownMove`, `MimicWritesInto` (`MimicSlot`), `MimicPick.TargetsLastMove`, `TwoTurnMoveRecordedOn`, `CopyingMoveFailureAnnouncement`. `TwoTurnPpTurn` was renamed `TwoTurnTurn`. `TwoTurnMechanic` records on the charge and returns the new `LockInFlow.ProceedUnrecorded`. `MimicSwap` keeps the slot's own PP when `MimicCopyPp` replaced it. Test support: `CopyingMoveRules`.
- **Player-visible change:** Conversion prints pokered's "Converted type to <TARGET>'s!". `ConvertedType` gained `TargetName`, `TargetId` and `Line`; the console, the SignalR projection and the client timeline word it. Everything else in Gen 1 is unchanged.
- **Rulings by Mo, 2026-12-09:** the five design recommendations. After requirements-review: the Disable PP test turned around to the enemy-Disables-player direction; Conversion's alive check applied only under `TargetsTypes`; the untested Stages-without-Stats Transform branch dropped (the Curse `???` doc wording and a misplaced test comment were fixed without asking). After pr-review: all five fixes accepted: the `CopyingMoveFailureAnnouncement` seam, the Mimic PP restore, the record rule moved into `TwoTurnMechanic`, per-flag Transform rows, and an `OwnMimicSlot` no-slot test (wording fixes made without asking). Advisories left: older direct `MoveFailed` emits in `AttackAction` (pre-existing debt), profile mixes no generation uses, `LastOrDefault` vs a forward search, and Gen 2 Conversion's hit test (a Gen 2 sprint question).
- **Docs in the item:** `GENERATION_SEAMS.md` §2 (Disable, Conversion, Transform, Mimic, Mirror Move and Failure announcements rows), `GENERATION_PROFILE.md` (Copying moves), `GEN_DIFFERENCES.md`, `STATE_MODEL.md` (`MimicSwaps`, Transform), `PRODUCT_SPEC.md` (Conversion line).

**Gate record.** Format, lint, test, `requirements-review` and `pr-review` ran, with Mo's rulings above; each Gen 1 test row was seen failing against its flipped value. E2E did not run.

---

## §3.1 Inline rules D: screens, Mist, Focus Energy and Substitute sit behind seam members ✅ DONE (2026-12-09)

*(group D of the inline-rules work, third in the order B, A, D, F, C, E, G, H; M–L, Ready and greenlit.)* *(design pass 2026-12-09, rulings by Mo
2026-12-09: all five recommendations).* D8 (secondary confusion) shipped 2026-12-04 and is archived. Doc rows:
`GEN_DIFFERENCES.md` "Substitute (Gen 1)" (it still says the ¼ cost is inline) and "Substitute shields its holder from
flinch". Code is named by method, since the audit's line numbers have shifted.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| D1 Screens last until the user leaves | `ReflectEffect`, `LightScreenEffect`; the switch-in's fresh `BattleState` (`Creature.ResetBattleState`) | me/reflect_light_screen.asm:10-22 | **Differs**: 5 turns, held by the side, counted down at turn end with "Your/Enemy #MON's REFLECT faded!" and "…LIGHT SCREEN fell!" (ec:6147-6180, core:1620-1683, `data/text/battle.asm:121-130`) |
| D2 Mist and Focus Energy last until the user leaves | `MistEffect`, `FocusEnergyEffect`; the same reset | me/mist.asm, focus_energy.asm | Same (me/mist.asm, focus_energy.asm) |
| D3 Substitute costs 1/4 max HP | `SubstituteEffect.Apply` | me/substitute.asm:19-31 | Same (me/substitute.asm:17-26) |
| D4 Substitute fails only below its cost | `SubstituteEffect.Apply` | me/substitute.asm:32-39: only a borrow fails, so exactly the cost leaves 0 HP | **Differs**: exactly the cost fails too (me/substitute.asm:33-36) |
| D5 The decoy falls only when damage exceeds its HP | `SubstituteEffect.Apply` (`cost + 1`), `SubstituteStrikes.StrikeDecoy` | core:4869-4877: a decoy at 0 still stands | **Differs**: it breaks at exactly 0 (ec:3514-3517) |
| D6 A Substitute stops a flinch | `FlinchEffect.Apply` | effects:972-974 | Same (ec:5357-5359) |
| D7 A Substitute stops a secondary status or stat drop | `AttackAction.TryApplyStatus`, `TryApplyStatEffect` | effects:87-88, :197-198, :556-557 | Same: `EffectChance` fails every secondary (ec:1854-1855), `StatDown` checks too (ec:4381-4382) |
| D9 Which screen guards which category | `DamageCalculator.ScreenMultiplier`, `CalculateConfusionDamage` | Reflect for a type below `SPECIAL`, Light Screen otherwise (core:4040-4083, :4153-4196) | Same (ec:2543-2581) |

- **2 Design status:** designed (this entry). Gen 1 behaviour is unchanged. D1 and D2 have no code of their own: a
  switch-in replaces the whole `BattleState`, so the seam adds a lifetime rather than moving code behind a member.
  **Seam gap found and fixed in this item:** `TryApplyStatEffect` stops every foe-targeted stat change behind a
  Substitute, pure moves included, which `SubstituteStopsPureStatusMove` already decides before the hit test; an alt
  profile letting Growl through a Substitute would still be stopped there. That check now asks the pure-move member for a
  pure move and D7's member for a damaging one (`AttackAction.SubstituteStops`), as `TryApplyStatus` does.
- **3 Gen-variable surface:** five `IBattleRules` members, one folded in, each with a `TestAltProfile` value.
  - D1, D2: `GuardDuration GuardDuration(GuardEffect effect)`; `GuardEffect` is Reflect, LightScreen, Mist, FocusEnergy;
    `GuardDuration` is `UntilUserLeaves` or `TurnsOnSide(n)`. Gen 1 `UntilUserLeaves` for all four (Focus Energy
    included by ruling, though no generation varies it). `TurnsOnSide` is built in full: the flag belongs to the side
    and survives a switch, carried by `Battle.BringInMember` as the Substitute byte is (only the player's side ever
    switches); the count is set when the move lands and ticks in the end-of-turn phase, player side first, Light
    Screen before Reflect, and not on a turn that ends in a faint under `FaintEndsTurnImmediately` (pokecrystal
    `HandleBetweenTurnEffects`, core.asm:250-283; requirements-review findings 2 and 3, Mo 2026-12-09); at 0 the flag
    clears and a new
    event `GuardFaded(side, effect)` prints Gen 2's line, "Your #MON's REFLECT faded!" / "Enemy #MON's LIGHT SCREEN
    fell!", and for Mist and Focus Energy the same shape, "…MIST faded!" / "…FOCUS ENERGY faded!" (no generation
    prints those; they exist for the alt rows). Haze still clears the flags through `HazeClearedStates`.
  - D3: `int SubstituteCost(int maxHp)`. Gen 1 `maxHp / 4`. Alt: another fraction.
  - D4: `bool SubstituteFailsAtExactCost`. Gen 1 `false`. Alt `true`: a user with exactly the cost gets "too weak".
  - D5: `bool DecoySurvivesAtZero`. Gen 1 `true`. The engine keeps "`SubstituteHp > 0` means a decoy is up" and stores
    `cost + 1` only when this is true, `cost` otherwise. Alt `false`: a hit equal to the decoy's HP breaks it.
  - D6, D7: `bool SubstituteStopsSecondary(SecondaryEffectKind kind)`, absorbing `SubstituteStopsSecondaryConfusion`
    (the `Confuse` case; its override and test rows renamed). Gen 1 `true` for Status, Flinch and StatStage, `false`
    for Confuse. Read by `FlinchEffect`, `TryApplyStatus` (damaging moves), `TryApplyStatEffect` (damaging moves) and
    the secondary-confusion gate in `ConfuseEffect`.
  - D9: `ScreenKind? ScreenFor(AttackType category)`. Gen 1 Physical → Reflect, Special → Light Screen. Read by
    `DamageCalculator.ScreenMultiplier` and the confusion self-hit (`ScreenFactor`; requirements-review finding 1, Mo
    2026-12-09). Alt: the mapping swapped.
- **4 Gen 1 source of truth:** pokered `engine/battle/core.asm`, `effects.asm` and `move_effects/` as cited; Gen 2 from
  pokecrystal `engine/battle/core.asm`, `effect_commands.asm`, `move_effects/substitute.asm` and `data/text/battle.asm`.
  Nothing unchecked.
- **6 Tests** (full battles; each Gen 1 row seen failing against a flipped value):
  `ScreenContractTests`: `ReflectEndsWhenTheUserSwitchesOut`, `ReflectNeverFadesWhileTheUserStays`,
  `AnAltProfileScreenFadesAfterItsTurns`, `AnAltProfileScreenStaysWithTheSideAcrossASwitch`,
  `AnAltProfileReflectGuardsSpecialMoves`, `AnAltProfileScreenSkipsItsCountOnATurnThatEndsInAFaint`,
  `AnAltProfileFadesLightScreenBeforeReflectAndThePlayerSideFirst`. `ConfusionAndInputTests`:
  `SelfHit_AnAltProfileScreenMappingGuardsWithTheFoesLightScreen`. `MistContractTests`: `MistEndsWhenTheUserSwitchesOut`,
  `MistNeverFadesWhileTheUserStays`, `AnAltProfileMistFadesAfterItsTurns`. `FocusEnergyContractTests`:
  `FocusEnergyEndsWhenTheUserSwitchesOut`, `FocusEnergyNeverFadesWhileTheUserStays`,
  `AnAltProfileFocusEnergyFadesAfterItsTurns`. `SubstituteContractTests`: `AnAltProfileSubstituteCostsItsOverride`,
  `AnAltProfileSubstituteFailsAtExactlyTheCost`, `AHitEqualToTheDecoysHpLeavesItStanding`,
  `AnAltProfileDecoyBreaksAtZero`, `TheRulesCanLetGrowlThroughASubstitute` (pins the seam gap; the alt profile's
  Substitute stops every pure move, so a `ScriptableRules` swap), `AnAltProfileSecondaryStatusLandsThroughASubstitute`,
  `ShieldsTheUserFromASecondaryStatDrop`, `AnAltProfileSecondaryStatDropLandsThroughASubstitute` (beside the Gen 1
  Substitute-shield rows, not in `SecondaryStatusContractTests`). `FlinchContractTests`:
  `AnAltProfileFlinchLandsThroughASubstitute`. `ItemActionBattleTests`: `AnAltProfileGuardSpecMistFadesAfterItsTurns`
  (pr-review). The `GuardFaded` projection pinned (`WebEventContractTests`); Vitest per line, and an unknown guard
  prints nothing.
- **Rulings after pr-review (Mo 2026-12-09):** the later-generation comment in `Guards.cs` and a narrating comment in
  `AttackAction.cs` fixed; the turn-end faint check shared as `Battle.TurnEndPhaseRuns`; the Guard Spec test added; an
  unknown guard throws in the console and prints nothing in the client. Waived: renaming the `GuardDuration` member, the
  stale `GuardTurnsLeft` count after Haze, a repeat item restarting a counted guard, and the decoy HP the Substitute
  events carry (one high when the decoy survives at 0; the client never reads it).
- **Docs in the item:** `GENERATION_SEAMS.md` §2 (the members), `GEN_DIFFERENCES.md` (the stale "inline" sentence; D5's
  Gen 2 break at 0), `STATE_MODEL.md` (side-held guard flags), `GENERATION_PROFILE.md`.
- **Cost:** M–L, about 250–350k tokens with the review gates (`pr-review` ~80–100k of it).

**Gate record.** Format, lint, `.\test.ps1 -Dotnet -Web` (3429 passed, E2E not run), `requirements-review` and `pr-review` ran,
with Mo's rulings above. Gen 1 play is unchanged: guards still last until the user leaves, and `GuardFaded` fires only under
a turn-counted profile. New `Guards.cs` holds the raise, carry and tick of the four guards.

---

## §3.1 Inline rules A: six status and pre-move rules sit behind seam members ✅ DONE (2026-12-09)

*(design pass 2026-12-09, rulings by Mo 2026-12-09; M, Ready and greenlit; group A of the inline-rules work, second in the order B, A, D, F, C, E, G, H.)*
A6 (the flinch reset) shipped 2026-12-08 and is archived. Doc rows: `GENERATION_SEAMS.md` §2 Freeze (thaw) and Confusion's
ending turn. Code is named by method, since the audit's line numbers have shifted.

| Rule | Code | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| A1 Waking up costs the turn | `StatusResolver.SleepStops` | core:3333-3353 | **Differs**: "woke up!", `CantMove`, then acts (ec:164-175) |
| A2 A thaw follows the damage and needs a surviving target | `AttackAction.TryThawTarget` and its call after the damage | effects:194-204, :312-337, core:3238-3242 | Same: `checkfaint` ends the move before `burntarget`, which defrosts (`data/moves/effects.asm:76-95`, ec:3930-3938, :3969) |
| A3 One major status at a time | `AttackAction.StatusMoveStopsBeforeHitTest` (the status-move gate), `TryApplyStatus`, the `justThawed` skip | effects:89-92, :202-204 | Same: `SleepTarget`, `Poison`, `Paralyze` and `ParalyzeTarget` check the target's status first (ec:3571+, :3701+, :5831+, :4045+) |
| A4 A running confusion is never re-rolled | `ConfuseEffect.Apply` | effects:1139-1141 | Same (ec:5744-5747, :5763-5769) |
| A5 Confusion counts down before its check, and the ending turn acts | `StatusResolver.ConfusionStops` | core:3408-3419 | Same: decrement first, "confused no more", then on (ec:242-253) |

- **2 Design status:** designed (this entry). Gen 1 behaviour is unchanged. Gen 2's wake also runs `CantMove` (it ends
  Rollout, Bide, a rampage, a charge, Fly and Dig); that is noted in `GENERATION_SEAMS.md` and built with Gen 2, not here.
- **3 Gen-variable surface:** six `IBattleRules` members, each with a `TestAltProfile` value.
  - A1: `bool WakingCostsTheTurn`. Gen 1 `true`. Alt `false`: the "woke up!" turn goes on to the later checks and the move.
  - A2: `FireThawTiming FireThawTiming` (`AfterDamageOnSurvivor`, `BeforeDamage`). Gen 1 `AfterDamageOnSurvivor`. Alt
    `BeforeDamage`: the thaw lands before the damage, so a knocked-out target still prints the thaw line.
  - A3: `bool StatusedTargetBlocksNewStatus`. Gen 1 `true`. Alt `false`: a new major status replaces the current one,
    through both the status-move gate and `TryApplyStatus`; `StatusMoveEvaluator` (the AI) asks it too.
  - A2b (after requirements-review, Mo 2026-12-09): `bool ThawEndsTheHitsSideEffect`. Gen 1 `true`: the thaw takes the
    place of the hit's burn roll (pokered `jp nz, CheckDefrost`; pokecrystal `jp nz, Defrost` before the chance check).
    Alt `false`: the thawing hit rolls its burn.
  - A4: `bool RunningConfusionRerolls`. Gen 1 `false`. Alt `true`: a new confusion rolls a fresh count, and a
    dedicated confusion move on a confused target succeeds.
  - A5: `bool ConfusionEndingTurnActs`. Gen 1 `true`. Alt `false`: the "confused no more" turn is lost. No member
    for the count-before-check order: a count after the check is indistinguishable in play from a duration one
    longer, which `RollConfusionTurns` already owns.
- **4 Gen 1 source of truth:** pokered `engine/battle/core.asm` and `engine/battle/effects.asm` as cited; Gen 2 from
  pokecrystal `engine/battle/effect_commands.asm` and `data/moves/effects.asm`. Nothing unchecked.
- **6 Tests** (full battles; each Gen 1 row seen failing against a flipped value):
  `PreMoveCheckContractTests`: `WakingUpCostsTheTurn`, `AnAltProfileSleeperActsOnTheTurnItWakes`, `TheTurnConfusionEndsActs`,
  `AnAltProfileLosesTheTurnConfusionEnds`. `RollOrderContractTests`: the Gen 1 thaw cases stay
  (`AFireMoveThawsTheTargetAfterItsDamage`, `AFireMoveThatFaintsAFrozenTargetDoesNotThawIt`); new
  `AnAltProfileThawPrecedesTheDamage`, `AnAltProfileKnockoutStillThawsTheTarget`. `SecondaryStatusContractTests`:
  `AStatusedTargetTakesNoSecondStatus` (a status move and a side effect), `AnAltProfileNewStatusReplacesTheCurrentOne`,
  `AThawingHitDoesNotAlsoBurn`, `AnAltProfileThawingHitAlsoRollsItsBurn`. `ConfusionAndInputTests`, beside the
  existing stacking tests: `ASecondConfusionKeepsTheRunningCount`, `AnAltProfileSecondConfusionRerollsTheCount`, each
  for a dedicated move and a secondary (Psybeam). `MoveEvaluatorTests`:
  `Status_ValuedAgainstAStatusedFoeWhenTheRulesLetANewStatusLand`.
- **Rulings after requirements-review (Mo 2026-12-09):** the thaw-burn split into its own member; the AI's statused-foe
  penalty asks the seam; the secondary-confusion rows added; the Gen 2 thaw-chance finding refuted
  (`BattleCommand_BurnTarget` defrosts before reading `wEffectFailed`).
- **Rulings after pr-review (Mo 2026-12-09):** wording fixes applied without asking (the `ConfuseEffect` comment, three
  `GENERATION_SEAMS` sentences, the `StatusedTargetBlocksNewStatus` doc pointer); `FireThawTiming` dispatched through a
  throwing switch (`AttackAction.ThawsAt`); the test helper renamed `FirstTurnOfAOneTurnStatus`; the Gen 1 rows of
  `AStatusedTargetTakesNoSecondStatus` kept; waived: under the alt flag `InflictStatus` overwrites a status without
  clearing its sleep or Toxic counters, invisible today, revisit if a modelled generation ever replaces a status. No
  re-review.
- **1, 5, 7:** as in the shared DoR above.

**Shipped.** Gen 1 behaviour unchanged. Doc rows: `GENERATION_SEAMS.md` §2 (Freeze thaw, Confusion ending turn, status stacking), `GENERATION_PROFILE.md` §3, `GEN_DIFFERENCES.md`, `ARCHITECTURE.md` §2.13.

---


## §3.1 Inline rules B: Haze sits behind three seam members, and prints pokered's line ✅ DONE (2026-12-09)

*(design pass 2026-12-09, rulings by Mo 2026-12-09; S–M, Ready and greenlit; group B of the inline-rules work, first in the order B, A, D, F, C, E, G, H.)*
This group went first, so it also reworded the docs that allowed inline battle rules in general: `GENERATION_SEAMS.md` §5.0
(the "genuinely the same in every generation" row and the litmus question), `DEFINITION_OF_DONE.md`, `DEFINITION_OF_READY.md`
item 3, `.claude/agents/pr-review.md`, `.claude/agents/opus-engineer.md` and `ARCHITECTURE.md` §2.1. The text: *"A battle
rule, number, formula or message goes behind a seam even when every generation checked so far agrees (`generation-seams.md`
rule 4). Only out-of-battle or ancillary code may stay inline, with Mo's waiver (`TODO.md` §9)."* The waivers stay as the only
exceptions.

| Rule | Code (before) | Gen 1 | Gen 2 |
|:--|:--|:--|:--|
| B1 Which volatile states Haze clears | Creature.cs:329-358 | me/haze.asm:33-59 | **Differs**: stat stages only (ec:6002-6031) |
| B2 Haze cures the target's major status | Creature.cs:329-358 | me/haze.asm:15-26 | **Differs**: cures none (ec:6002-6031) |
| B3 A cured sleeper or frozen target loses its turn | Creature.cs:329-358, HazeSuppressedStatus | me/haze.asm:27-31 | **Differs**: no such rule (ec:6002-6031) |
| B4 Haze's line | timeline.ts:1228, ConsoleBattleEventEmitter.cs:284-288 | "All STATUS changes are eliminated!" (`data/text/text_3.asm:269-272`) | **Differs**: "All stat changes were eliminated!" (`data/text/battle.asm:861-864`) |

B4 was a bug folded in by the design pass: ours printed "All stat changes were erased!", which neither game prints, and the
console added "A black mist swirled around all Pokémon!", which pokered doesn't print.

**Design.** Three `IBattleRules` members, each with a `TestAltProfile` value:
- `HazeClearedStates HazeClears`, a flags enum (`StatStages`, `Confusion`, `Disable`, `XAccuracy`, `Mist`, `FocusEnergy`,
  `LeechSeed`, `Reflect`, `LightScreen`, `ToxicEscalation`), applied the same to both sides. Gen 1: every flag;
  `ToxicEscalation` turns the user's Toxic into a regular poison and clears `ToxicOutlivedStatus` and the counter. Alt: `StatStages`.
- `HazeTargetStatusCure HazeStatusCure` (`None`, `Cure`, `CureAndForfeitSleepOrFreezeTurn`); one enum, since a forfeit without a
  cure cannot occur. Gen 1: `CureAndForfeitSleepOrFreezeTurn`. Alt: `None`.
- `HazeLine HazeLine` (`StatusChangesEliminated`, `StatChangesEliminated`), carried on `HazeClearedStages.Line` as `MissLine` is;
  the client and the console emitter hold the words. Gen 1: `StatusChangesEliminated`. Alt: `StatChangesEliminated`.
- `Creature.ResetForHaze(HazeClears, HazeStatusCure)` takes the two values (Mo's ruling after pr-review, instead of the rules);
  `HazeEffect` passes the user `None`. `HazeSuppressedStatus` is set only under `CureAndForfeitSleepOrFreezeTurn`.
  `StoredStats.AfterHaze` (`HazeReappliesPenalties`) is unchanged.

**DoR as shipped:**
- **1 Acceptance:** every Gen 1 behaviour is unchanged except the B4 line; an alt-profile override changes each outcome.
- **2 Design:** the design above.
- **3 Seam:** the three members.
- **4 Source:** pokered `me/haze.asm` and `data/text/text_3.asm:269-272`; Gen 2 from pokecrystal `effect_commands.asm:6002-6031`
  and `data/text/battle.asm:861-864`. Nothing unchecked.
- **5 Data/runtime:** runtime only.
- **6 Quirk tests** (full battles, in `UniqueMoveEffectContractTests`): a row per flag on both battlers, the alt profile leaving each
  state in place (stat stages still clear), the target's status cured but not the user's, the alt profile leaving it, a cured
  sleeper or frozen target losing its turn, a seam swap to `Cure` letting the woken target act, the profile's line printed; the
  `Line` projection pinned and a Vitest case per wording. The `ResetForHaze` unit tests and the `MimicContractTests` call moved to
  the new signature.
- **7 Dependencies:** none.

**Gate record.** Format PASS, lint PASS, tests PASS (.NET, tsc, Vitest; E2E not run). `requirements-review` MET (0 discrepancies).
`pr-review` CHANGES-REQUESTED; Mo's rulings 2026-12-09: the comment-budget fix on `ResetForHaze` made without asking (comment
only); the old litmus restated in DoR item 3, DoD, `pr-review.md` and `opus-engineer.md`; the ToxicEscalation test row
strengthened (checks status, counter and flag, three-way up/cleared/mixed; sabotage-checked); the event rename waived; the
duplicate tests `HazeClearsStatStagesOnBothBattlers` and `HazeClearsXAccuracyOnBothBattlers` removed; `ResetForHaze` takes the two
values. No re-review. Every Gen 1 test row was seen failing against flipped values. No E2E needed; the client change is a log
line pinned by Vitest.

---

## §3.1 Binding and miss lines follow pokered's text ✅ DONE (2026-12-08)

*(found 2026-11-13, binding continuation item; S, Ready and greenlit 2026-12-08; the last of the five inline-rules-audit bugs.)*
Starting a trap printed "<foe> was squeezed by WRAP!" (`BindingStarted`); pokered's `TrappingEffect` prints nothing
(`effects.asm:1081-1104`), and since the Ghost-lock item the line also showed on the Ghost lock's first turn. Every miss
printed "<user>'s <MOVE> missed!" (`MoveMissed`); pokered prints "<user>'s attack missed!" (`data/text/text_2.asm:1122-1125`).
**Merged in:** Mirror Move's failure line (ruling 2026-11-21, found by `requirements-review` in the Metronome item): a Mirror
Move with nothing to copy emitted `MoveMissed`; pokered's `MirrorMoveCopyMove` prints "The MIRROR MOVE failed!"
(`_MirrorMoveFailedText`), and Metronome can call it too. Rage's build line (ruling 2026-11-27, found by `requirements-review`
in staged-stats item C): below +6 each build prints "<user>'s RAGE is building!" before the rise (`_BuildingRageText`,
`core.asm:4941-4943`). Counter's and Dream Eater's failure lines (ruling 2026-12-03): both emitted `MoveMissed`; pokered prints
"<user>'s attack missed!" for both (`PrintMoveFailureText`, `core.asm:3718-3736`).

**Text ruling 2026-12-03:** the seam picks which line prints; the client and the console emitter hold the words, as
`HitLineWording` and `MoveFailureAnnouncement` already do.

**Design (rulings 2026-12-08).** Four members on `IBattleRules`:
- `TrapStartLine` (`Silent`, `Squeezed`; Gen 1 `Silent`), a `Line` field on `BindingStarted`, which stays since state and tests use it.
- `MissLine` (`AttackMissed`, `MoveNamed`; Gen 1 `AttackMissed`), a `Line` field on `MoveMissed`, one member for every miss site: a
  plain miss, a failed Counter, a failed Dream Eater, an empty Bide release and a type-zeroed hit.
- `MirrorMoveFailureAnnouncement` with a new `MoveFailureAnnouncement.MirrorMoveFailed` and event `MirrorMoveFailed`, through
  `MoveFailureEvents`.
- `RageBuildLine` (`Silent`, `Building`; Gen 1 `Building`) and event `RageBuilding`, before the Attack rise and also before
  "Nothing happened!" at a staged 999; none at +6.

**DoR as shipped:**
- **1 Acceptance:** a trap starts with no line, every miss reads "<user>'s attack missed!", a Mirror Move with nothing to copy
  (a called one too) reads "The MIRROR MOVE failed!", and a Rage build below +6 prints "<user>'s RAGE is building!" before the
  rise (no line and no rise at +6).
- **2 Design:** the design above.
- **3 Seam:** the four members. Gen 2 (pokecrystal `data/text/battle.asm`): the same miss, Mirror Move and Rage text; the trap
  start line is per move ("used BIND on", "was WRAPPED by", "was CLAMPED by", "was trapped!"), added with Gen 2, so this item adds
  only `Silent` and `Squeezed`; Gen 2 prints the Rage line after each counter rise (`BattleCommand_BuildOpponentRage`).
- **4 Source:** the cites above.
- **5 Data/runtime:** runtime only (rules, client and console text).
- **6 Quirk tests:** full battles: a Wrap start carries `Silent`; a miss, a Counter failure and a Dream Eater failure carry
  `AttackMissed`; a first-turn Mirror Move emits `MirrorMoveFailed`; `RageBuilding` precedes the rise and is absent at +6; a
  `TestAltProfile` row flips each member. Vitest pins each line. No E2E spec asserts these lines.
- **7 Dependencies:** none.

**Review history.** `requirements-review` raised four questions: two were refuted from pret/pokered `core.asm` verbatim and two
were doc fixes. `pr-review` was PR-READY; by Mo's ruling a Rage ordering assertion, the private rename `MissLine` to `MissEvent`
in `AttackAction` and a Bide `MissLine` assertion were added, and one doc advisory was fixed; no re-review.

---

## §3.1 Two-turn moves pay PP on the release, not the charge turn, as in Gen 1 ✅ DONE (2026-12-08)

*(filed 2026-12-03 from the inline-rules audit; S, design approved 2026-12-08.)* pokered's charge turn jumps to the move
effect before `DisplayUsedMoveText` and `DecrementPP` (`core.asm:3098-3110`); the release runs `PlayerCanExecuteChargingMove`
into `DecrementPP` (`:3112-3122`), so a charge lost to full paralysis, a confusion self-hit or "is disabled!" costs nothing
(`:3459-3464`). A Fly called by Metronome or Mirror Move nets 0 on the charge, since `ReloadMoveData` refunds the caller
(`IncrementMovePP`, `:4997-5007`, `:5043-5072`), and `DecrementPP` pays from the picked slot index (`decrement_pp.asm`),
still the caller's, on the release. Ours paid on the charge turn (`AttackAction.cs:117-119`, before the fix).

**Design (rulings 2026-12-08).**
- *Seam.* `TwoTurnPpTurn TwoTurnMovePaysPpOn { get; }`, enum `ChargeTurn` / `ReleaseTurn`; Gen 1 `ReleaseTurn`,
  `TestAltProfile` `ChargeTurn`.
- *Mechanism.* `TwoTurnMechanic` owns it, so `AttackAction` gains no two-turn branch. `LockInContext.PpSlot` is the calling
  Metronome or Mirror Move slot, else the move's own slot. Under `ReleaseTurn` the charge turn refunds the 1 PP
  `AttackAction`'s existing payment took from `PpSlot` (pokered's `IncrementMovePP` for a called move; the same net as never
  paying for a direct one) and stores it in a new `BattleState.ChargePpSlot`; the release pays 1 from it. A lost charge never
  releases. `ChargePpSlot` is cleared with the charge: `StatusResolver.CancelLockIn`, the "is disabled!" path and the
  switch-out reset (kept as state hygiene, by ruling after `requirements-review`).
- *Enemy PP.* Both sides keep paying, as before, so the enemy's two-turn moves pay on the release too. pokered never
  decrements the enemy's PP (`DecrementPP` runs only on the player's side, `core.asm:3119`): a "not modelled" note in
  `GEN_DIFFERENCES.md`.

**DoR as shipped:**
- **1 Acceptance:** Fly, Dig, Solar Beam, Razor Wind, Skull Bash and Sky Attack pay 1 PP on the release and none if the charge
  is lost. A Fly called by Metronome or Mirror Move pays 1 from the calling slot on the release and nets 0 on the charge.
- **2 Design:** the design above.
- **3 Seam:** the member above. Gen 2 pays on the charge turn: `doturn` precedes `charge`, and `checkcharge` skips it on the
  release (pokecrystal `data/moves/effects.asm:1193-1197`); a called move pays once, via the caller's `doturn` and
  `ResetTurn`'s `wPlayerCharging` (`effect_commands.asm:6269-6279`, `:954-956`).
- **4 Source:** the cites above.
- **5 Data/runtime:** runtime only.
- **6 Quirk tests:** `TwoTurnMoveContractTests` full battles: the six moves, each unchanged after the charge and one less after
  the release, with a `TestAltProfile` row that pays on the charge; a charge lost to full paralysis, to a confusion self-hit and
  to "is disabled!"; a Metronome-called and a Mirror Move-copied Fly with alt rows. Harness: `ScriptableRules.TwoTurnPpPaidOn`
  and `SelfHitsWhenConfused`. Sabotage-checked. `ChargesFirstTurnThenStrikes` keeps its total.
- **7 Dependencies:** none. It settled rule C4 of the inline-rules audit.

**Review history.** `requirements-review` led to the confusion and "is disabled!" lost-charge tests, the `ChargePpSlot` clears
kept as state hygiene, the class-local `FullyParalyzedOnAttempt` accepted instead of a new `FullyParalyses()` setter (Mo's
ruling), and the Gen 2 called-move cites, added after verification. `pr-review` led to the comment and `GEN_DIFFERENCES.md`
placement fixes and the paralysis test's `ChargingUp` / `ActionBlocked` asserts, all ruled on by Mo.

---

## §3.1 Rage builds after every strike that passes the hit test, and a raging player keeps a flinch, as in Gen 1 ✅ DONE (2026-12-08)

*(filed 2026-12-03 from the inline-rules audit; S–M, design approved 2026-12-08.)* pokered runs `HandleBuildingRage` as the
last step of every strike that passed the hit test, while the target has HP and its Attack is below +6, with no Substitute
check (`core.asm:3236-3243`, `:5643`, `:4913-4953`). It runs after the always-happen effects (drain, recoil, Explosion's
self-faint, Pay Day; `data/battle/always_happen_effects.asm`) and before the secondary effects. A multi-hit move loops back
through it, so each strike builds. A missed Explosion still reaches it (`:3222-3225`), a type-immune one included; Bide's
release builds when it deals damage (`:3508-3528`); a Counter that lands builds (`:3141-3142`). Disable, the only 0-power
move outside `ResidualEffects1/2`, skips the damage step but reaches the build before its own hit test, so it builds hit or
miss. Ours built once per attack, only from a Standard or Drain hit or a binding replay, and never through a Substitute
(`AttackAction.cs:748-750`, `:849-855`). So Seismic Toss, Sonic Boom, Super Fang, Psywave, Counter, Explosion, Bide's release
and Disable built nothing, and Double Kick built once, not twice. Separately, pokered skips the turn's flinch reset for
**both** sides while the **player** is raging or owes a recharge (`core.asm:293-300`), so a flinch from a slower foe costs a
raging player its next turn; ours cleared both sides' flinch at turn end (`Battle.cs:237-240`). The recharge half is
unreachable in Gen 1, since a flinch clears the recharge (`effects.asm:992-993`, ours `MoveEffects.cs:111`). *(Line numbers
in this paragraph are from before the fix.)*

**Design (rulings 2026-12-08).**
- *Seam.* `bool RageBuildsOn(RageTrigger trigger, Attack move)`, triggers `Strike`, `LaterStrike`, `SoakedStrike`,
  `MissedSelfDestruct`, `ZeroPowerMove`; Gen 1 all true (`ZeroPowerMove` only for Disable). The `move` parameter was added by
  Mo's ruling during implementation. `bool FlinchesSurviveTurnEnd(Creature player)`; Gen 1 true while the player is raging or
  recharging, and `Battle.cs` clears both flinches only when it is false. `RageAttackStagesPerHit` is unchanged. The
  recharge half is carried whole although Gen 1 can't reach it.
- *Placement.* One `BuildRage(trigger, move)` in `AttackAction`, called where a strike ends, through a pending-strike
  mechanism instead of a `MoveEffectContext` hook (ruling; documented in `GENERATION_SEAMS.md` §2): `DealDamageToTarget`
  marks the strike and whether a Substitute soaked it, and `BuildRageAfterStrike` consumes it: per strike in the multi-hit loop
  (the once-per-attack call and its `dealtRealDamage` gate went), once after a single strike's damage and Struggle's recoil
  (before recharge, thaw, status and stat effects), after Counter's post-damage effect, after Bide's release and after a
  binding replay; `ApplyFailedHitSideEffects` builds for a missed, immune or type-zeroed Explosion; Disable builds before its
  hit test. `_laterStrike` is reset after the multi-hit loop.
- *Build before the secondary effects; known order gap.* Recoil moves and Pay Day apply in `TryApplyMoveEffect`, after the
  secondary effects, so against a raging target their line prints after the Attack rise; pokered prints it before. Noted, not
  fixed (ruling): a "not modelled" note in `GEN_DIFFERENCES.md` → Rage.
- Disable's build is included (ruling), and it builds whether the Disable hits, misses or finds a move already disabled.

**DoR as shipped:**
- **1 Acceptance:** each strike that passes the hit test builds Rage once while the target has HP, a soaked strike included;
  a missed or immune Explosion, Bide's release with damage, a landed Counter and Disable (hit or miss) build too. A raging
  player flinched by a slower foe loses its next turn; a raging foe's flinch is cleared.
- **2 Design:** the design above.
- **3 Seam:** the two members above. Gen 2 (`TestAltProfile`): each strike builds, through a Substitute too, but a missed
  Explosion doesn't (pokecrystal `effect_commands.asm:2426-2428`) and Disable doesn't (`data/moves/effects.asm:1163-1169`); it
  builds a counter, not Attack (`effect_commands.asm:2422-2449`); it skips the flinch reset only for a player recharge
  (`core.asm:581-583`).
- **4 Source:** the cites above.
- **5 Data/runtime:** runtime only.
- **6 Quirk tests:** `RageContractTests` full battles for Double Kick, Seismic Toss, Counter, a soaked hit, a binding replay
  into a Substitute, Bide's release, a missed Explosion, Absorb (heal line before the Rage rise), and the player's and the
  foe's flinch, each with a `TestAltProfile` or seam-swap row; the flinch member's recharge half by a seam swap only. Landed and
  failed-check Disable rows and a flinch-timing note were added by ruling after `requirements-review`. The existing Rage
  tests keep their assertions.
- **7 Dependencies:** none. It settled rules A6 and E12 of the inline-rules audit; "Rage is building!" stays with the binding
  and miss lines entry.

**Review history.** `requirements-review` led to the landed and failed-check Disable rows and the flinch-timing note
(`GEN_DIFFERENCES.md` → Rage). `pr-review` findings, all ruled on by Mo: the `STATE_MODEL.md` `IsFlinched` row, three test
renames, the `MoveEffects` doc comment and the `AttackAction` helper comment were fixed inline, `_laterStrike` is reset after
the multi-hit loop, and moving the `AttackAction` paragraph out of the `GENERATION_SEAMS.md` Rage row was waived.

---

## §3.1 Bide releases on its 3rd or 4th turn and starts with its line, as in Gen 1 ✅ DONE (2026-12-05)

*(filed 2026-12-03 from the inline-rules audit; S–M, design approved 2026-12-04.)* pokered sets Bide's counter to 2–3 on the
first turn and first counts it down on the second, so the release comes on the 3rd or 4th turn (`effects.asm:764-789`,
`core.asm:3498-3500`). Ours rolled 2–3 (`Gen1BattleRules.cs:213`) and counted down on the first turn too
(`LockInMechanics.cs:209-227`), so it released on the 2nd or 3rd: the Thrash bug fixed 2026-11-03. The first turn also
printed only "is storing energy!" and was not recorded as the last move (`AttackAction.cs:121-129`), so Mirror Move
couldn't copy Bide until the release. *(Line numbers in this paragraph are from before the fix.)*

**Design (rulings 2026-12-04).** The first turn goes through the normal "used" path, which records the move; the counter is
set there and first counted on the next turn. `BideAnnouncement(BideTurn)` picks the store and release lines. Two gaps
found by the pass were folded in: a turn that skips the "used" line records nothing (ours recorded Thrash and Wrap repeat
turns, so a Mirror Move after a switch copied Thrash), and Counter answers Bide's release, which has power 1 in pokered.

**DoR as shipped** *(confirmed 2026-12-04)*:
- **1 Acceptance:** Bide releases on its 3rd or 4th turn. Turn 1 prints "used BIDE!" and records the move; store turns print
  nothing; the release prints "unleashed energy!" and no "used" line. A foe's Mirror Move copies Bide from turn 1 on. An
  unannounced turn (Thrash, Wrap, Bide's release) records nothing. Counter answers the release and still misses on the
  first and store turns.
- **2 Design:** the design above.
- **3 Seam:** `RollBideTurns` (3–4, the release turn included, as `RollRampageTurns`); `IBattleRules.BideAnnouncement(BideTurn)`
  returning a `BideLine`: Gen 1 silent store turns, Gen 2 "storing energy!" (pokecrystal `move_effects/bide.asm:65-67`),
  "unleashed energy!" in both; `CounterQualifies` takes a third argument, whether the foe's loaded move is a released Bide
  (`MoveRecord.BideReleased`, cleared when a move loads). New event `BideUnleashed` (console, SignalR, client `timeline.ts`).
- **4 Source:** `effects.asm:764-789`, `core.asm:3481-3529` (enemy `:5856-5903`), `:3531-3552`, `:4547-4591`,
  `used_move_text.asm:9-19`; pokecrystal `move_effects/bide.asm`, `data/moves/effects.asm:795-809`.
- **5 Data/runtime:** runtime and client text. `DATA_IMPORT.md:187` and Bide's description say it stores for 2–3 turns, which
  this makes true (ruling 2026-12-04: the wording stays).
- **6 Quirk tests:** full battles for both length rolls, all the lines, Mirror Move against a storing foe and after a switch,
  and Counter against the release, with `TestAltProfile` rows. Tests that expected "storing" on turn 1 changed, and
  `RepeatTurnStillRecordsTheMoveForMirrorMove` was reversed. 13 new or changed cases failed against the unchanged engine, the
  guard rows passed before and after, and the Wrap record test failed with the old recording put back. Added by ruling
  2026-12-05 after `requirements-review`: a Bide called by Metronome or Mirror Move, sleep in the middle of Bide, and Counter
  against a fully paralysed foe after the release; each passed first run and was seen failing with the turn count off by one
  (the Counter one also with its flag cleared on read).
- **7 Dependencies:** none.

**Also shipped.** `AttackAction` records `LastMoveUsed` only on a turn that announces "used", so Thrash and binding repeats and
Bide's release record nothing, and Mirror Move after a switch fails against a foe still locked in. The client's four "line,
wait, lunge" cases in `timeline.ts` share one helper, `announceThenLunge`, with no behaviour change.

**Review history.** `requirements-review` found no Gen 1 behaviour errors and four findings: the `RollBideTurns` summary (fixed),
the Wrap test seen failing (done), the three tests above (added), and a `GENERATION_PROFILE.md` "Counter misses it" cell and
the `DATA_IMPORT.md` wording (no change; the cell describes `TestAltProfile`). It ran before those tests were added.
`pr-review` returned PR-READY with five recommendations, all done: the lock-in comments in `LockInMechanics.cs` and
`AttackAction.cs`, the `MoveRecord` line in `STATE_MODEL.md`, F10 (the last-move record rule stays inline for now, filed in
`TODO.md` Inline rules F by ruling 2026-12-05), `BideInteractionTests` forcing 3 turns, and the client helper. Neither review was
re-run after its follow-up changes.

---

## §3.1 Five moves fail without a line: Reflect, Light Screen, Mist, Focus Energy and Disable print "But it failed!" ✅ DONE (2026-12-04)

*(filed 2026-12-03 from the inline-rules audit; S, drafted lines confirmed 2026-12-04.)* Reflect, Light Screen, Mist and Focus
Energy used again while already up, and a Disable on a target that already has a disabled move or has no PP left, printed
nothing (`MoveEffects.cs:231-243`, `:282`, `:297`, `:312`, `:328`, before the fix). pokered prints "But it failed!" for all five
(`move_effects/reflect_light_screen.asm:29-33`, `mist.asm:14-15`, `focus_energy.asm:14-17`, `effects.asm:1299-1303`, `:1338`,
`:1365-1368`).

**DoR as shipped.**
- **1 Acceptance:** each of the six cases prints "But it failed!" and changes nothing. Focus Energy after a Dire Hit and Mist
  after a Guard Spec. fail too, since each item sets its move's flag.
- **2 Design:** no design pass; one new member for the four self-targeting moves. Disable reuses
  `PrimaryEffectFailureAnnouncement`, because its miss and these failures share one exit in both games
  (`effects.asm:1365-1368`, `disable.asm:69-70`). `MoveFailureEvents` gained `Emit` and `EmitAlreadyActive`; Leech Seed and the
  Recover/Soft-Boiled/Rest check use `Emit` too (ruling 2026-12-04), with no behaviour change.
- **3 Seam:** `IBattleRules.AlreadyActiveFailureAnnouncement`: Gen 1 `Failed`, `TestAltProfile` `DoesntAffect`; Gen 2 also prints
  "But it failed!" (pokecrystal `move_effects/mist.asm:11-13`, `focus_energy.asm:11-13`, `effect_commands.asm:6186-6188`).
  `PrimaryEffectFailureAnnouncement` now also covers Disable's two other failures.
- **4 Source:** the cites above, and the items' flags (`item_effects.asm:1614-1636`).
- **5 Data/runtime:** runtime only; `GEN_DIFFERENCES.md`'s note on Disable and a foe's PP gained the line.
- **6 Quirk tests:** 14 full-battle cases in `FailureAnnouncementTests`: each of the four moves used twice, each item followed by
  its move, both Disable failures, and a `TestAltProfile` row per member. All 14 failed before the engine change; no separate
  sabotage run followed it.
- **7 Dependencies:** none.

---

## §3.1 Psybeam and Confusion confuse through a Substitute, as in Gen 1 ✅ DONE (2026-12-04)

*(filed 2026-12-03 from the inline-rules audit; S, drafted lines confirmed.)* pokered's `ConfusionSideEffect` has no Substitute
check (`effects.asm:1115-1119`), so the 10% confusion of Psybeam and Confusion lands while the decoy survives the hit. A hit
that breaks the Substitute zeroes the attacker's effect byte (`core.asm:4895-4901`), so it confuses nobody. Supersonic and
Confuse Ray still fail against a Substitute. Ours stopped at any Substitute (`MoveEffects.cs:629`).

**DoR as shipped.**
- **1 Acceptance:** a Psybeam or Confusion whose 10% roll lands confuses a target whose Substitute survives the hit, and not one
  whose Substitute it breaks.
- **2 Design:** no design pass; one member read in `ConfuseEffect.Apply`; `Gen1BattleRules.SubstituteBreakCancels` gained
  `MoveEffect.Confuse`.
- **3 Seam:** `IBattleRules.SubstituteStopsSecondaryConfusion` (Gen 1 false). Gen 2 true, and on the breaking hit too
  (pokecrystal `effect_commands.asm:1851-1874`, `:5733-5743`; command order `data/moves/effects.asm:976-995`).
- **4 Source:** the cites above.
- **5 Data/runtime:** runtime only; `GEN_DIFFERENCES.md` corrected.
- **6 Quirk tests:** three full-battle theories in `SubstituteContractTests`, each for Psybeam and Confusion: a surviving decoy,
  a seam swap (`TestAltProfile`), a breaking hit. Sabotage-checked: removing `Confuse` from `SubstituteBreakCancels` fails both
  breaking-hit cases; the surviving cases failed before the fix. The seam-swap theory was not separately sabotaged.
- **7 Dependencies:** none. Settled rule D8 of "Inline rules D".

---

## §3.1 Audit of the inline battle rules: the read-only slice ✅ DONE (2026-12-03)

The first slice of "Audit the inline battle rules and put each behind a seam" (user ruling 2026-10-31: battle logic always on
a seam, even where the generations checked agree; only out-of-battle or ancillary behaviour may stay inline). The slice was
read-only and ran nothing. It found **56 inline rules** (at least 15 differ in Gen 2) and **seven Gen 1 bugs**. The work
continues in `TODO.md` §3.1 as eight entries, "Inline rules A–H", plus five bug entries.

**Entry as it stood before the slice.** `GENERATION_SEAMS.md` documented deliberate inline rules: the freeze thaw and
Explosion/Self-Destruct fainting on a miss ("inline in `AttackAction`"), Disable's target move and Conversion ("not yet a
seam"), Confuse's never-re-rolled counter ("gen-agnostic and inline in `ConfuseEffect`"), and `SubstituteEffect`'s can't-pay
check (Gen 1 fails only below the cost, Gen 2 at exactly the cost too). Mirror Move's inline Struggle check had already been
deleted (see "Counter keys on the foe's selected move"). The pass was to reword the carve-outs rule 4 contradicts:
`GENERATION_SEAMS.md` §5.0, `pr-review.md`, `DEFINITION_OF_DONE.md`, `ARCHITECTURE.md`. Battle message wording was ruled
(2026-10-31) to live in the client and the console emitter, keyed on event fields, with the placement question left open.

**Rulings 2026-12-03.** (1) The seven bugs are filed as five entries, ahead of the seam work: Bide; Rage and flinch;
two-turn PP; Psybeam and Confusion through a Substitute; five silent failures. (2) One entry per rule group, in the order B,
A, D, F, C, E, G, H, each with its own design pass and greenlight. (3) A calculation that never varies in parts gets one seam
member. (4) The waiver list goes in §9. (5) Text placement: the seam picks which battle line prints, the client and the
console emitter hold the words; Counter's and Dream Eater's failure lines join "Binding and miss lines".

---

## §3.1 Rest and a Full Restore below full HP keep Toxic's escalation, as in Gen 1 ✅ DONE (2026-12-03)

*(found 2026-11-29 in the residual-phase design pass; designed 2026-12-02 against pokered and pokecrystal; S–M, Ready.)*
pokered keeps Toxic as a `BADLY_POISONED` bit beside the status byte. Rest overwrites only the status byte
(`move_effects/heal.asm:29-37`), and so does a Full Restore used below full HP (`item_effects.asm:1153-1176`), so the
bit and the Toxic counter survive both. While the bit is set every burn, poison and Leech Seed tick is multiplied by the
counter (`core.asm:546-591`). Ours stored Toxic as `StatusCondition.BadPoison`, so any cure ended the escalation.

**DoR as shipped (rulings 2026-12-02: the five design-pass recommendations, Full Restore folded in).**
- **1 Acceptance:** each in a full-battle test, with a seam-swap row for each new member: after Rest the Leech Seed
  drain, a later poison and a later burn continue from the kept counter (160 max HP, Toxic ticks 10 and 20, Rest, wake,
  Poison Powder: the tick is 30, not 10); a Full Restore below full HP keeps the counter and one at full HP clears it; a
  new Toxic restarts the counter; Haze (both sides) and a switch-out clear the flag.
- **2 Design:** `StatusCondition.BadPoison` stays, so the data, the wire and the client don't change. `BattleState`
  gains one flag for a Toxic that outlived its status, set when Rest or a Full Restore replaces `BadPoison` and the seam
  keeps it; an already set flag survives a second Rest. A tick escalates when the status is `BadPoison` or the flag is
  set. Waking and thawing leave the flag alone. Cleared by the status cures (except the kept Full Restore case),
  `ResetForHaze` on both sides, `FullHeal`, Revive and `ResetBattleState`. `CarryStatusOutOfBattle` is unchanged.
  Inflicting `BadPoison` restarts the counter at 1, **inline by Mo's waiver (2026-12-02)**: it only sets the starting
  value, and both games agree.
- **3 Seam (`IBattleRules`):** `RestKeepsBadPoison` (Gen 1 true; Gen 2 false, `effect_commands.asm:6062-6064`);
  `StatusCureItemClearsBadPoison(bool alsoHealedHp)` (Gen 1 `!alsoHealedHp`; Gen 2 true, `HealStatus` on both paths,
  `item_effects.asm:1448-1454`, `:1600`); `BadPoisonScalesBurnAndPoison` (Gen 1 and Gen 2 true, pokecrystal
  `ResidualDamage`, `core.asm:1033-1055`; `TestAltProfile` false). The Leech Seed drain stays on
  `LeechSeedDrainUsesToxicCounter`.
- **4 Gen 1 source:** the cites above; the cures that clear the bit, `item_effects.asm:888-912` (a Full Restore at full
  HP joins them, `:976-990`); Haze, `move_effects/haze.asm:49-59`; a switch-in, `core.asm:1744-1749`; a new Toxic
  zeroing the counter, `effects.asm:135-139`.
- **5 Data vs runtime:** runtime only. **6 Quirks:** the escalation survives Rest, and a Full Restore below full HP; the
  kept counter multiplies a burn or a regular poison, not only Toxic. **7 Dependencies:** the residual phase (§4.2,
  2026-11-30).

**Shipped (2026-12-03).**
- `BattleState.ToxicOutlivedStatus`, `IsBadlyPoisoned` and `ReplaceStatus(status, keepsToxic)`; `Creature.ClearMajorStatus`,
  the shared status reset. Rest, the cure items, Haze, the residual ticks and the Leech Seed drain use them. A new Toxic
  restarts the counter in `AttackAction.InflictStatus`.
- `IBattleRules`: `RestKeepsBadPoison`, `StatusCureItemClearsBadPoison(bool alsoHealedHp)`,
  `BadPoisonScalesBurnAndPoison`.
- Tests: `ToxicContractTests` (new), full battles with a seam-swap row for each new member; `ScriptedInput` gained
  `UsesItemOnTurn`. Sabotage-checked: the counter restart, Haze clearing the flag, a second Rest, a Rest that touches
  both creatures, and a Full Restore that leaves the status on.
- **§7.3 watch item done with it:** "`Creature.FullHeal` and `ReviveItemEffect` duplicate `ClearStatus`'s reset instead
  of routing through it" (moved from §3.2, V16): both now go through `Creature.ClearMajorStatus`.
- Rulings from the reviews: the player-only scope of the Full Restore rule is a "Not modelled" note in
  `GEN_DIFFERENCES.md`; Mo ruled to add the test that one side's Rest leaves the other side's Toxic alone; (2026-12-03,
  `pr-review`) the Full Restore test also asserts the later tick comes from regular Poison, the outdated "Gen 2 copies
  as Gen 1 does" comment in `TestAltProfile` is deleted, and the `pr-review` re-review was skipped. Two comment fixes
  were made without a ruling (a Gen 2 comment this change had added to `TestAltProfile`, and the outdated
  `ChooseTurnActionAsync` summary). E2E did not run.
- Docs updated: `GENERATION_SEAMS.md` §2 (row "Toxic after a cure"), `STATE_MODEL.md` §2, `GEN_DIFFERENCES.md` (Status
  Quirks), `PRODUCT_SPEC.md` ("Gen 1 status ticks and turn order").

---

## §4.2 Gen 1 has no end-of-turn residual phase: each side's poison, burn and Leech Seed tick after its own action ✅ DONE (2026-11-30)

*(designed 2026-11-29, pokered and pokecrystal; M–L, Ready.)* Verified against pret/pokered `engine/battle/core.asm`
(`MainInBattleLoop`, 2026-09-20): each creature ticks its own poison/burn/Leech Seed right after its own action: A acts,
A's residual, if A fainted A's faint handler (B never acts), else B acts, B's residual. `Battle.cs` ran both actions,
then `TickTurnCounters`, then both residuals. Three discrepancies: (a) the slower creature acted even when the faster
would have died to its own tick; (b) the faster creature's tick landed after the slower one's attack, not before; (c) a
residual-caused double faint was possible, which Gen 1 cannot produce. `RunDirectorTests.Runner_DoubleFaintFromEndOfTurnPoison_EndsTheRun_ButStillCountsTheWin`
pinned a path Gen 1 cannot produce (the mutual-KO ruling stands for genuine trades like Explosion). **User ruling
2026-10-17:** its own item, behind a generation seam; "slightly modernized but functionally the same" is acceptable, the
Gen 1 order of effects and its outcomes are the requirement.

**DoR as shipped (rulings 2026-11-29: the widened lines, the design pass, its five members, findings 2 and 3 folded in):**
- **1 Acceptance:** each flips in a full-battle test: (a), (b), (c); the Leech Seed drain growing with the Toxic counter;
  the faster side's tick running before the slower side's Roar ends the battle; a poisoned switch-in or item user that
  moves first ticking before the enemy acts; the Toxic and faint-at-the-end quirks below.
  `RunDirectorTests…DoubleFaintFromEndOfTurnPoison…` and `ForceFleeTests.Gen1SlowerRoarEndsTheTurnAtOnce_TheRoarersPoisonNeverTicks`
  re-pinned to outcomes Gen 1 can produce (the double faint moves to the `TestAltProfile` row).
- **2 Design (pass 2026-11-29, pokered and pokecrystal):** `Battle`'s queue gives each side a slot: its action (run, or
  skipped by `CanAct`), then its own residual unless the foe fainted or a flee ended the turn; any faint stops the queue
  and the existing faint handling runs. `ApplyLeechSeedDrain` moves into `StatusResolver` beside the poison tick, so one
  routine applies the faint check. On a Gen 1 switch or item turn a no-op slot joins the queue at the stale
  `_playerMoves.Selected` priority and the on-field creature's Speed, carrying its residual. The end-of-turn block stays
  as the `false` branch; `TickTurnCounters` and the flinch and Haze-suppression cleanup stay at the turn tail, faint or
  not. No wire or client change: `timeline.ts` handles each residual event by type, so only the order moves.
- **3 Seam (`IBattleRules`):** `ResidualFollowsOwnAction` (Gen 1 and Gen 2 true; `TestAltProfile` false runs the
  end-of-turn path); `MenuTurnKeepsMoveOrder` (Gen 1 true; Gen 2 false, the player's menu slot goes first, pokecrystal
  `DetermineMoveOrder` `:477-480`); `LeechSeedDrainUsesToxicCounter` (Gen 1 true; Gen 2 false, a flat 1/8, `:1079`);
  `ResidualChecksFaintOnlyAtEnd` (Gen 1 true; Gen 2 false, `ResidualDamage` checks first and between ticks, `:1010`,
  `:1061`); `int BadPoisonDamage(maxHp, counter)` replaces `BadPoisonDamageFraction` (Gen 1 and Gen 2
  `max(1, maxHp/16) × counter`; `TestAltProfile` `ceil(maxHp × counter / 16)`).
- **4 Gen 1 source:** `MainInBattleLoop` `core.asm:370-468`; `HandlePoisonBurnLeechSeed` `:470-532` and
  `_DecreaseOwnHP`/`_IncreaseEnemyHP` `:546-666`; the foe-fainted exit `:3238-3242`; `ExecutePlayerMoveDone`
  `:3275-3279`; the Toxic counter zeroed on infliction (`effects.asm:135-139`).
- **5 Data vs runtime:** runtime only.
- **6 Quirks:** the faster creature's own tick lands before the slower acts and can faint it first; on a menu turn the
  first mover comes from the stale selected move, then Speed; the Leech Seed drain is multiplied by the Toxic counter,
  which rises on both ticks; Toxic deals `max(1, MaxHP/16) × counter` (40 max HP at counter 3 → 6, not 7); a seeded
  creature that faints to poison is still drained and its seeder heals; a creature fainted by its own move (a missed
  Explosion, recoil, a confusion self-hit) with the foe standing still takes its residual.
- **7 Dependencies:** none.

**Merged sub-items:**
- **The Leech Seed × Toxic counter** (merged 2026-11-15, from §7.6 V10): the drain is multiplied by the Toxic counter
  (`core.asm:546-591`); `LeechSeedDrainUsesToxicCounter`.
- **The Toxic formula and the faint check at the end** (rulings 2026-11-29, design pass): `core.asm:561-591` computes the
  1/16 floor first, then multiplies, where ours multiplied first; the only faint test in `HandlePoisonBurnLeechSeed` is
  at `:525-527`, where ours skipped a fainted creature's ticks.
- **The Roar faster-side tick** (ruling 2026-11-06): when the slower side's Roar ends a Gen 1 battle, the faster side's
  own residual has already ticked (`core.asm:426`, `:449`); with the flee ending the turn at once, ours never ticked it.
  HP carries between battles. Gen 1 consequences: the faster side's poison can faint it before the slower side ever
  Roars, and Leech Seed heals the slower side first. `ForceFleeTests.Gen1SlowerRoarEndsTheTurnAtOnce_TheRoarersPoisonNeverTicks`
  was re-pinned so the faster side's tick runs.
- **The menu-turn first mover** (rulings 2026-11-14, 2026-11-15): a switch or item turn still has a first mover in Gen 1.
  The player's slot is a no-op (`ExecutePlayerMove` exits on `wActionResultOrTookBattleTurn`, `core.asm:3086`), but the
  order uses the stale `wPlayerSelectedMove` (Quick Attack first, Counter last) and then the player's Speed
  (`:340-441`), so a poisoned, burned or seeded switch-in or item user that goes first ticks before the enemy attacks
  and can faint before it acts (`requirements-review`, switch-before-foe-choice and menu-item items).

**Shipped (2026-11-30).** `IBattleRules` gained the five members above; `StatusResolver.ApplyResidual` carries the tick
and `ApplyLeechSeedDrain` is internal. Implementation rulings:
- The four mutual-KO run-loop tests were rebuilt on a Gen 1 Self-Destruct mutual KO, the one double faint Gen 1 can
  produce; the poison double faint moved to the `TestAltProfile` row.
- The end-of-turn guard's two regression tests got an end-of-turn Theory row (the `ResidualFollowsOwnAction` false
  path), sabotage-checked. First-turn switch and item-turn rows were added to `ResidualOrderTests`.
- `NextToxicTick`'s outer floor was dropped (the 1/16 floor lives in `BadPoisonDamage`); `ApplyLeechSeedDrain` was made
  internal.
- A `requirements-review` claim that `wPlayerSelectedMove` persists across battles was **refuted**: pokered's
  `InitBattleVariables` zeroes `wMiscBattleData` (`ram/wram.asm:437-522`), so a first-turn switch goes by Speed. Recorded
  in `GEN_DIFFERENCES.md` → Status Quirks.
- The `pr-review` re-review was skipped by Mo's ruling. Format, lint and the .NET suite passed; E2E did not run.
- Docs updated: `GEN_DIFFERENCES.md` (Status Quirks), `GENERATION_SEAMS.md` (residual timing, burn/poison damage, Leech
  Seed drain, flee rows), `STATE_MODEL.md` (`ToxicCounter`), `GAME_LOOP.md`, `PRODUCT_SPEC.md`. Filed from this pass: the
  Rest/Toxic item (`TODO.md` §3.1), which depends on `LeechSeedDrainUsesToxicCounter` and `BadPoisonDamage`.

---

## §7.1 `test.ps1 -HangTimeout` ✅ DONE (2026-11-30)

*(found 2026-11-30 during the residual-phase item; approved by Mo with it) — S, tooling.* A test that never ended left
the .NET run waiting with no name to chase.

**DoR as shipped:** 1: `-HangTimeout N` kills a test running past N s and names it, with no memory dump. 2: none needed
(passes `--blame-hang`, `--blame-hang-timeout`, `--blame-hang-dump-type none`). 3: none. 4: n/a (tooling). 5: neither.
6: n/a; verified by the residual item's hang, which it named. 7: none.

**Shipped (2026-11-30).** `test.ps1 -HangTimeout`; the argument array was renamed `$dotnetTestArgs`, and
`-HangTimeout` / `-WaitForDebugger` are guarded so the two do not combine. `CLAUDE.md` → Commands lists it.

---

## §3.1 A Transformed creature's crit reads the original stats (player) and recomputed stats (enemy), as in Gen 1 ✅ DONE (2026-11-29)

*(found 2026-11-29 in entry E's design pass; source-confirmed; design pass and rulings 2026-11-29) — S.* A crit skips the
stored stats for the unmodified ones, and pokered takes them from different places per side: the player's from its party
data, attacking and defending (`wPartyMon1Attack`/`Defense`/`Special`, `core.asm:4067`, `:4099`, `:4173`, `:4205`), which
Transform never touches, so a Transformed player creature crits, and is crit, with its own original stats; the enemy's
from `GetEnemyMonStat` (`core.asm:4258-4297`), which outside link battles recomputes from the current species' base
stats, the enemy's level and `wEnemyMonDVs` with `b = 0`, no Stat Exp (`CalcStat`, `home/move_mon.asm:50-58`). Transform
copies the species and the DVs but not the level (`transform.asm:60-98`), so a Transformed enemy crits with the target's
base stats and DVs at its own level. Ours read the transformed `Attributes` on both sides. Reachable with Ditto. Gen 2
(pokecrystal `effect_commands.asm:2560`, `:2804`; `transform.asm:64-74`) reads the battle-mon struct on both sides, which
Transform overwrites: the copied stats.

**DoR as shipped:**
1. **Acceptance:** a crit by or against a Transformed player creature uses its original Attack, Defense and Special; a
   crit by or against a Transformed enemy uses the stat recomputed from the target's base stats and DVs at the enemy's
   level with no Stat Exp. An untransformed creature's crit is unchanged.
2. **Design (rulings 2026-11-29):** one `IBattleRules.CritStat(creature, stat, side)` replaces `GetOffensiveStat` and
   `GetDefensiveStat`; `ComputeBaseDamage` reads it with `OffensiveStage`/`DefensiveStage`, the defender on the other
   side. `CalculateDamage`'s crit-out overload takes the attacker's side as a required parameter, passed by
   `AttackAction`. Gen 1: the player side reads `OriginalIdentity`'s stats, else `Attributes` (a mid-battle level-up
   restores the identity first, `Battle.cs:334`, so the snapshot never goes stale); the enemy side recomputes through its
   `StatCalculator` with Stat Exp 0 only while Transformed, else reads `Attributes`, which is the same value in play
   because enemies never gain Stat Exp and only `CalculateStats` writes their stats (invariant and revisit condition in
   `STATE_MODEL.md` §2). Transform records the target's base Attack, Defense and Special and its DVs in
   `BattleState.TransformedFrom` (`TransformSource`), cleared by the reset; the creature's own base stats and DVs stay
   put, so the Stat Exp yield keeps reading the originals.
3. **Seam:** `CritStat` on `IBattleRules`; `TestAltProfile` takes the Gen 2 column (the current `Attributes` on both sides).
4. **Source of truth:** the pokered and pokecrystal cites above.
5. **Data vs runtime:** runtime only.
6. **Tests:** full battles with a forced crit and no variance, each with a `TestAltProfile` swap: a Transformed player
   creature crits with its original Attack; a crit against a Transformed player creature reads its original Defense; a
   Transformed enemy crits with the target's base stats and DVs at its own level and no Stat Exp, against a target with
   Stat Exp and a different level; a crit against a Transformed enemy reads its recomputed Defense.
7. **Dependencies:** none; E shipped (`StoredStats`, the crit's unmodified-stat branch in `ComputeBaseDamage`).

**Shipped.** `TransformContractTests`: six Theories with `TestAltProfile` swap rows, sabotage-checked;
`RecordingEmitter.FirstDamage` shared helper. Review rulings 2026-11-29: `requirements-review` added a chained-Transform
test, a re-Transform-after-switch test and Special-move crit rows, and kept the untransformed-enemy `Attributes` read with
a revisit condition in `STATE_MODEL.md`; `pr-review` was PR-READY, with the stale `DamageCalculationTests` comment
deleted, `CritMon` taking an explicit HP, and a §4.4-split note on the Crit stats row of `GENERATION_SEAMS.md`. Closes the
damage-formula group (A–E and this item). After it: recommend `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence` and
`-Spec encounter-map` (seeded damage moves).

---

## §3.1 Stored in-battle stats: a stat change re-applies the burn and paralysis penalties, as in Gen 1 ✅ DONE (2026-11-29)

*(damage-core verify slice 2026-11-27; design pass 2026-11-29, source-confirmed; entry E of the damage-core split) — M–L.*
pokered keeps one stored in-battle value per stat (`wBattleMonAttack` …) and edits it at set moments; ours recomputed
each stat on every read and applied burn in `ComputeBaseDamage` and paralysis in `EffectiveSpeed`, so no penalty ever
stacked, dropped or lingered. Rulings 2026-11-29 (design pass): Haze, Rest, cure items and Transform folded in; the quirk
list confirmed; flag members on `IBattleRules`; the Transform crit filed separately.

**What pokered does** (source-confirmed 2026-11-29; Gen 2 from pokecrystal):

| Event | Gen 1 (pokered) | Gen 2 (pokecrystal) |
|:--|:--|:--|
| Send-in | unmodified stats, then the creature's own penalties (`core.asm:1658`, `:1702`) | same |
| Status inflicted | burn halves stored Attack once, paralysis quarters stored Speed once, min 1 (`effects.asm:236-294`, `move_effects/paralyze.asm`) | same (`effect_commands.asm:3957`, `:4070`) |
| Stat-up (move, X item, Rage build) | rebuilds only the raised stat from unmodified × ratio, clamped 1–999 (the user's own penalty on it drops), then re-applies the penalties of the **actor's foe** (`effects.asm:351-506`); `ItemUseXStat` runs the same routine on the player's turn (`item_effects.asm:1638-1668`); Rage flips the turn first, so the hitter is re-penalised (`core.asm:4928-4944`) | recomputes all the creature's stats, then its own penalties once (`CalcPlayerStats`/`CalcEnemyStats`, `effect_commands.asm:4778-4815`) |
| Stat-down | rebuilds the lowered stat, then re-applies the **target's** penalties (the actor's foe again) (`effects.asm:539-698`) | clean recompute |
| Haze | copies the unmodified stats over both sides' stored stats, no penalties (`move_effects/haze.asm`) | recomputes with penalties (`BattleCommand_ResetStats`, `effect_commands.asm:6002-6016`) |
| Rest | clears the status, stored stats untouched (`move_effects/heal.asm`) | recomputes (`BattleCommand_Heal`, `:6033-6083`) |
| Status-cure item on the active creature (Antidote line, Full Heal, Full Restore at full HP) | copies the party (unmodified) stats over the stored ones: the penalty **and every stage's effect** drop, the stage counters stay (`item_effects.asm:888-912`); Full Restore below full HP clears the status only (`:1160-1176`) | recomputes (`HealStatus` → `CalcPlayerStats`, `item_effects.asm:1448-1465`; Full Restore both paths) |
| Transform | copies the target's stored stats, unmodified stats and stages (`move_effects/transform.asm:95-140`) | same (`move_effects/transform.asm:64-107`) |

Reads of the stored stat: the non-crit damage stats (a crit reads the unmodified stat; `core.asm:4040-4100`), turn order
and the OHKO Speed check, and the 999/1 stat-change failure (`effects.asm:405-411`, `:626-630`). Accuracy and evasion
are not stored. Badge boosts are not modelled (`GEN_DIFFERENCES.md`).

**DoR as shipped:**
1. **Acceptance:** each quirk line of 6 holds in a full battle, and a `TestAltProfile` swap of each new member gives the Gen 2 column's outcome.
2. **Design:** `BattleState.Stats` (`InBattleStats`: Attack, Defense, Special, Speed), null until an event writes it and
   derived meanwhile, which equals pokered's value after a send-in (ruling 2026-11-29: kept lazy over setting it on
   entering the field; invariant in `STATE_MODEL.md` §2), and cleared by the reset. A gen-neutral `StoredStats` helper
   (beside `StagedStats`) is called at each event; `StagedStats.Apply` stays as the rebuild step. `ComputeBaseDamage`
   reads the stored offensive and defensive stat on a non-crit (Reflect/Light Screen still double the read value),
   `StatusResolver.EffectiveSpeed` returns the stored Speed, `ChangeFailsAtTheClamp` checks the stored stat; the AI's
   estimate and Dev Mode's range share the pipeline. Penalties moved from read time to write time through one
   `StatusPenaltyDivisor(stat, status)` member that replaces `BurnAttackDivisor` and `ParalysisSpeedDivisor` (ruling
   2026-11-29). A cure item touches the stored stats only for the creature in battle.
3. **Gen-variable surface:** flag members on `IBattleRules` beside the Staged stats group: whether a stat change rebuilds
   only the changed stat or all of them with the creature's own penalties; whether it re-applies the actor's foe's
   penalties; whether Haze re-applies penalties; whether Rest recomputes; what a status-cure item does to the stored
   stats (Gen 1: unmodified copy, Full Restore below full HP leaves them); and the Transform copy of stored stats (both
   generations agree; on the seam by `generation-seams.md` rule 4). `TestAltProfile` takes the Gen 2 column, except
   `TransformCopiesStoredStats`, flipped so that seam is falsifiable.
4. **Gen 1 source:** the cites above; `ApplyBurnAndParalysisPenalties`, `core.asm:6271-6364`.
5. **Data vs runtime:** runtime only; no wire change (the client shows the unmodified stats, as pokered's status screen does).
6. **Quirks the tests assert:** each Swords Dance against a burned foe takes its Attack 100 → 50 → 25 → 12; a burned
   user's Swords Dance gives 200 at +2, not 100; a Growl on a paralysed foe takes its Speed 25 → 6; a paralysed
   creature at a staged 999 Speed (stored 249) can still raise it; a paralysed Haze user moves at full Speed; a
   creature that Rests off paralysis keeps its quartered Speed; a Paralyze Heal on a +2 Attack creature leaves its
   Attack unstaged with the stage still +2; transforming into a burned foe copies its halved Attack. Added by ruling
   2026-11-29 (from both reviews): Rage, an X Attack and a Double Team each re-penalise the foe; a Full Restore keeps
   the penalty below full HP and unstages the stats at full HP; a status inflicted after the stored stats exist applies
   its penalty; and damage numbers pin the stored read.
7. **Dependencies:** none open (C shipped 2026-11-27).

**Shipped.** New: `Combat/StoredStats.cs`, `Creatures/InBattleStats.cs`, `StoredStatContractTests`. Review rulings
2026-11-29 (`requirements-review` and `pr-review`): lazy stored stats kept; the missing tests and damage assertions
added; `StatusPenaltyDivisor` replaces `BurnAttackDivisor` and `ParalysisSpeedDivisor`; `TestAltProfile` flips
`TransformCopiesStoredStats` with a note; the cure guard is active-only; `ItemAction` requires a foe; `AfterTransform`
copies without writing; an explicit Recompute arm; crit and non-crit stat selection split into branches. After it:
recommend `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence` and `-Spec encounter-map` (seeded speeds and damage
move). The Transformed crit follow-up shipped (the record above).

---

## §3.1 Staged stats use pokered's ratios, clamp to 1–999, scale ÷4 past 255, and screens wrap, as in Gen 1 ✅ DONE (2026-11-27)

*(verify slice 2026-11-27, source-confirmed; entry C of the damage-core split) — S–M.*
pokered `CalculateModifiedStat` (`core.asm:6376-6452`) multiplies the unmodified stat by the
stage's ratio pair, floors, caps at 999 and raises 0 to 1; ours (`GetStatMultiplier`, `ComputeBaseDamage`) used
exact fractions (2/3, 1/3, 2/7 where pokered has 66/100, 33/100, 28/100) and no clamp. When either damage stat is
256 or more, pokered divides both by 4, raising the attacker's 0 to 1 (`:4107-4131`); ours never scaled. Reflect and
Light Screen double the defensive stat without the 999 cap (`:4083-4084`), and only the low byte survives the ÷4, so
a doubled stat of 1024 or more wraps: Defense 579 under Reflect is read as 33 (ruling 2026-11-27: model it).
A stat-change move reads the staged stat too: a stat-up on a stat already at 999 fails (`StatModifierUpEffect`
`.checkIf999` → `RestoreOriginalStatModifier`, `effects.asm`), and a stat-down on a stat at 1 fails
(`StatModifierDownEffect` → `CantLowerAnymore`), each with "Nothing happened!" and the stage left; runs reach level
100 and start low, so both are reachable (folded in by ruling 2026-11-27).
**DoR** (drafted and confirmed 2026-11-27; lines 1, 3 and 6 extended by ruling 2026-11-27):
1. **Acceptance:** a table test of every stage over a set of stats against pokered's ratios and the clamp; the
   staged Speed for turn order uses the same values; damage with a stat over 255 equals the ÷4-scaled formula; a
   full battle where a Reflect user with Defense 512+ takes the wrapped damage; a stat-up move on a stat already at
   999, and a stat-down move on a stat at 1, fail with "Nothing happened!" and leave the stage.
2. **Design:** `GetStatMultiplier(double)` becomes a ratio-pair seam (`StatStageRatio(stage)` → numerator,
   denominator) with `MaxStatValue` (999); the scaling (`DamageStatScaleThreshold`, 256) and the wrap
   (`ScreenedStatWrapsAfterScaling`) are `IBattleRules` members.
3. **Gen-variable surface:** those members and `StatChangeFailsAtTheStatClamp`; the Gen 2 values are checked in
   pokecrystal during the work.
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime.
6. **Quirk the tests assert:** the Reflect wrap; the 999 stat-up failure. *Not modelled:* pokered's freeze when the scaled Defense is 0
   (`:4120-4121`); ours keeps a minimum of 1 — a `GEN_DIFFERENCES.md` note.
7. **Dependencies:** none open (A, which also rewrote `ComputeBaseDamage`, and B shipped 2026-11-27); B left the ratio pairs as the private `Gen1BattleRules.StatModifierRatios`, which C promoted to the `StatStageRatio` seam.
**Rulings 2026-11-27 (requirements-review):** Rage's build checks the clamp too (silent at +6, "Nothing happened!"
at 999, `core.asm:4928-4944`; its "Rage is building!" line joins "Binding and miss lines follow pokered's text");
the 999 and 1 check reads the recomputed staged stat, not pokered's stored one with the burn or paralysis
penalty, shipped as a known gap that E absorbs; Gen 2's stat-down floor is verified (`TryLowerStat`).
`pr-review` rulings: `UnstagedStat`, `BurnAttackDivisor` and `MinStatValue` join the seam; the Rage 999 battle runs
long enough to pin the stage restore; the X-item cap tests assert the item is spent; re-review skipped by Mo.

**What was built (2026-11-27).**
- Seam: `IBattleRules.StatStageRatio`, `MaxStatValue` (999), `MinStatValue` (1), `UnstagedStat`, `BurnAttackDivisor` (2), `DamageStatScaleThreshold` (256),
  `ScreenedStatWrapsAfterScaling` and `StatChangeFailsAtTheStatClamp`; the old double table is gone. `StagedStats.Apply` clamps to 1–999 and serves the damage
  calc and turn-order Speed; paralysis's Speed quarter has a minimum of 1.
- The damage calc divides both stats by 4 when either is 256 or more and Gen 1 keeps the low byte (Defense 579 under Reflect reads 33; a Tackle deals 13, not 4).
  Explosion and Self-Destruct halve Defense after the scaling.
- A stat-up on a staged 999 and a stat-down on a staged 1 fail with "Nothing happened!" for moves, X items and Rage's build; Rage's build is silent at +6
  (it used to emit a phantom rise). Gen 2 checked in pokecrystal.
- Docs: `GENERATION_SEAMS.md` (Staged stats row, the stat-cap and Rage rows), `GEN_DIFFERENCES.md` (Stats), `PRODUCT_SPEC.md`. E's acceptance absorbed the
  stored-stat gap; "Binding and miss lines follow pokered's text" absorbed Rage's "Rage is building!" line.
- Follow-up recommended, not filed: `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence`, `-Spec encounter-map` (seeded damage shifted; closes the damage-core A–D run).

---

## §3.1 Drain, recoil and Struggle use the HP actually lost, as in Gen 1 ✅ DONE (2026-11-27)

*(verify slice 2026-11-27, source-confirmed; entry D of the damage-core split) — S.*
pokered rewrites `wDamage` to the target's remaining HP on an overkill (`ApplyDamageToEnemyPokemon`, `core.asm:4703-4712`), and
drain (`move_effects/drain_hp.asm:1-12`, half, minimum 1) and recoil (`move_effects/recoil.asm:10-25`, a quarter, or
half for Struggle, minimum 1) read `wDamage`. A hit that breaks a Substitute leaves `wDamage` uncapped
(`AttackSubstitute`, `:4873-4875`), though the break also zeroes the move effect (`.nullifyEffect`), so it neither
drains nor recoils (`SubstituteBreakCancels`); the full damage shows only in the shared last damage. Drain halves
`wDamage` in place (`drain_hp.asm:2-12`), and Bide adds `wDamage` on its own turn (`core.asm:3485-3496`), so a Bide
user hit by a faster drain move stores half the damage. Ours summed the full `hitDamage` (`AttackAction.ResolveDamage`)
for drain, `RecoilEffect` and Struggle recoil, and left the full damage after a drain.
**DoR** (drafted and confirmed 2026-11-27; lines 1, 2, 3 and 6 corrected by ruling 2026-11-27):
1. **Acceptance:** in full battles, an overkilling Double-Edge's recoil is a quarter of the target's remaining HP
   (minimum 1), an overkilling Mega Drain heals half of it, a finishing Struggle recoils half of it; the shared last
   damage after an overkill is the capped amount, and after a Substitute break it stays the full damage (a
   Substitute break still cancels drain and recoil); after a foe's drain move, a Bide user stores the heal amount
   (half the damage, minimum 1).
2. **Design:** the shared last damage records the HP removed on an overkill, and `ResolveDamage` sums it for drain,
   recoil and Struggle, behind `IBattleRules.DrainAndRecoilUseHpLost` (Gen 1 and Gen 2 true); a drain then sets the
   shared last damage to its heal, behind `DrainHealIsLastDamage` (Gen 1 true; Gen 2 false, pokecrystal `SapHealth`
   halves into `hDividend`).
3. **Gen-variable surface:** those two members.
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime.
6. **Quirk the tests assert:** a KO counts only the HP that was left; a Substitute break keeps the full damage as
   the shared last damage; Bide stores half a drain's damage.
7. **Dependencies:** none.
**Rulings 2026-11-27 (requirements-review):** the confusion self-hit and a crash also record the HP lost (one full
battle: a Bide stores the fainted self-hitter's HP); the "took N damage" number stays the computed damage, noted in
`GEN_DIFFERENCES.md`; no separate Dream Eater test (waived: the same drain branch); `EachHitTaken` Bide adds the
recorded value; the drain member is named `DrainHealIsLastDamage`. `pr-review` (PR-READY): the `ResolveDamage` sum is
named `recorded`, `FullOverkillDamageRules` derives from `NoVarianceNoCritHitRules`; re-review skipped by Mo.

**What was built (2026-11-27).**
- `IBattleRules.DrainAndRecoilUseHpLost` (Gen 1 and Gen 2 true): an overkill records only the HP the target had in the shared `LastDamage`; drain, recoil
  and Struggle read that. The confusion self-hit and a crash cap the same way through `SelfInflictedDamage.Apply`, which now returns the recorded value.
  A hit on a Substitute keeps the full damage; a Substitute break still cancels drain and recoil.
- `IBattleRules.DrainHealIsLastDamage` (Gen 1 true, Gen 2 false): after a drain the shared last damage is the heal, so Bide stores half.
- The "took N damage" number stays the computed damage.
- Tests: full battles for each case, each with seam swaps, all sabotage-checked.
- Docs: `GENERATION_SEAMS.md` (two §2 rows, the Bide row's note), `GEN_DIFFERENCES.md`, `PRODUCT_SPEC.md`.
- Follow-up recommended, not filed: `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence`, `-Spec encounter-map` (seeded damage and Bide storage shifted).

---

## §3.1 Accuracy and evasion use the stat-stage ratios, as in Gen 1 ✅ DONE (2026-11-27)

*(verify slice 2026-11-27, source-confirmed; entry B of the damage-core split) — S.*
pokered `CalcHitChance` (`core.asm:5348-5418`) multiplies the move's 0–255 accuracy by the user's accuracy ratio, then by the ratio at
`14 − evasion` (the foe's evasion mirrored), from the same `StatModifierRatios` as stats
(`data/battle/stat_modifiers.asm`: 25/100 … 66/100, 1, 15/10 … 4/1); each step floors with a minimum of 1, and the
result caps at 255. Ours (`Gen1BattleRules.GetAccuracyStageMultiplier`, `GetHitThreshold`) used a 3-based table
(3/(3+n), the Gen 2 shape) and no minimum: against +1 evasion a 100% move hit 74.6% instead of 65.6%, at +6
33.2% instead of 24.6%.
**DoR** (drafted and confirmed 2026-11-27):
1. **Acceptance:** `GetHitThreshold` equals pokered for every accuracy × evasion stage pair at 100% and 85%
   accuracy (a table test), including the minimum 1 and the 255 cap. A full battle: after one Double Team a 100%
   move misses on rolls of 168 and above and hits below.
2. **Design:** Gen 1's `GetHitThreshold` reads the stat-stage ratio pairs (shared with C) as integer
   multiply-then-divide steps; `GetAccuracyStageMultiplier` leaves `IBattleRules` if nothing else reads it.
   Rulings 2026-11-27: the old 0%-accuracy battle test becomes a direct `GetHitThreshold(0, 0, 0) == 1` check;
   the AI's `DamageEvaluator` ignoring accuracy and evasion stages stays unfiled; `pr-review`'s two other 0%-accuracy
   tests (miss applies no status, Self-Destruct faints on a miss) now force the miss with `NeverHitRules`, and the
   re-review was skipped.
3. **Gen-variable surface:** `GetHitThreshold`; Gen 2's `AccuracyLevelMultipliers` is checked in pokecrystal
   during the work.
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime.
6. **Quirk the tests assert:** evasion mirrors through the stat table, so +1 evasion is ×0.66, not ×0.75.
7. **Dependencies:** none; the ratio pairs land here first if B goes before C.

**What was built (2026-11-27).**
- `Gen1BattleRules.GetHitThreshold` follows `CalcHitChance`: accuracy as `n × 255 / 100`, then the accuracy-stage ratio, then the ratio at the mirrored
  evasion, each from the private `StatModifierRatios`, each step floored with a minimum of 1, chained, capped at 255. +1 evasion leaves a 100% move at
  168/256 (65.6%, was 74.6%). `IBattleRules.GetAccuracyStageMultiplier` removed.
- Tests: 13×13 stage matrices at 100% and 85%, the quirk and minimum-1 tests, a Double Team full battle (hits at roll 167, misses at 168); three
  0%-accuracy tests reworked (one a direct `GetHitThreshold(0, 0, 0) == 1` check, two forcing the miss with `NeverHitRules`).
- Docs: `GENERATION_SEAMS.md` (Hit chance row), `GEN_DIFFERENCES.md` (accuracy and evasion stages), `PRODUCT_SPEC.md`.
- Not filed by ruling: the AI's `DamageEvaluator` ignores accuracy and evasion stages. Follow-up recommended, not filed: `.\e2e.ps1 -Spec voluntary-switch`,
  `-Spec cadence`, `-Spec encounter-map` (seeded hit rolls shifted).

---

## §3.1 The damage formula floors each step, and a crit doubles the level, as in Gen 1 ✅ DONE (2026-11-27)

*(verify slice 2026-11-27, source-confirmed; entry A of the damage-core split) — M.*
pokered `CalculateDamage` (`core.asm:4299-4460`): `floor(2L/5) + 2`, × power × Attack, floored after ÷ Defense and
again after ÷ 50, capped at 997, then + 2. STAB is `d + floor(d/2)` and each matching type pair
`floor(d × m / 10)` (`AdjustDamageForMoveType`, `:5075-5180`); the random factor is `floor(d × r / 255)`, r 217–255
(`RandomizeDamage`, `:5420-5450`). A crit doubles `L` inside the formula (`:4135-4138`, ≈(2L+5)/(L+5): ×1.5 at
L5, ×1.9 at L50) on the unmodified party stats (`:4056-4071`). Ours (`DamageCalculator.ComputeDamage`,
`ComputeBaseDamage`) works in doubles, truncates once, has no cap and multiplies by a flat
`CritMultiplier => 2.0`, the `+2` included. Measured: normal hits 13–27% high at L5–12 and ~1% at L50; crits
56–74% high at L5, 32–51% at L12, 8–13% at L50.
**DoR** (drafted and confirmed 2026-11-27):
1. **Acceptance:** `ComputeDamage` equals pokered's integer pipeline at the low and high variance rolls for a
   table of cases (L5, L12, L50; neutral, STAB, 2× and ½× dual-type; crit and non-crit), each hand-computed from
   the cites above; a base over 997 caps; the confusion self-hit uses the same floors. A full battle where a seeded
   crit deals the level-doubled amount.
2. **Design:** `ComputeDamage` becomes an integer pipeline in pokered's order. Seam members replace
   `CritMultiplier`: `CritLevelMultiplier` (Gen 1 2) and `CritDamageMultiplier` (Gen 1 1), plus `MaxBaseDamage`
   (997). STAB and type stay `IBattleRules`/`ITypeChart` inputs but apply as floored steps, the defender's types
   one at a time. The variance roll returns the integer r; `DamageVarianceRange` and Dev Mode's `EstimateRange`
   read the same bounds. `AccuracyAndCritTests.CritMultiplier_Gen1_IsTwo` asserts the opposite of pokered and is
   replaced. *Ruling 2026-11-27:* `DamageVarianceDivisor` (255) joins the seam, since the roll is now the integer r;
   pokered's redraw-until-217 draw count is not noted (settled item 2: our draws never mirror pokered's stream).
3. **Gen-variable surface:** the crit members, `MaxBaseDamage`, the step order; the Gen 2 values are checked in
   pokecrystal during the work (`effect_commands.asm` `BattleCommand_DamageCalc`, `BattleCommand_Critical`).
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime.
6. **Quirk the tests assert:** a level-5 crit is ×1.5, not ×2; a level-12 Tackle loses the fractional `2L/5`.
7. **Dependencies:** none. The AI evaluator (`EstimateDamage`) and Dev Mode's range share the path and move with
   it. *Not modelled* (invisible): pokered applies the type pairs in `TypeEffects` table order, which can differ by
   1 from defender-type order on a dual type; note it in `GEN_DIFFERENCES.md`.

**DoR rulings (2026-11-27, after `requirements-review` and `pr-review`).** `DamageVarianceDivisor` (255) joined the seam; a lost Gen 6+ crit
note was restored; no note for pokered's redraw draw count (settled item 2); a ½×-then-2× Grass/Ground row was added, the Dev Mode range test
moved to `DamageRangeTests`, the cases became `TheoryData`; the double `SkipsDamageRoll` nit was waived by Mo.

**What was built (2026-11-27).**
- `DamageCalculator` computes damage in pokered's integer steps, each floored: `floor(2L/5)+2`, × power × Attack ÷ Defense ÷ 50, capped at 997,
  +2; STAB `d + floor(d/2)`; each defender type floored one at a time; the roll `d × r ÷ 255`, r 217–255, skipped below 2
  (`core.asm:4299-4460`, `:5075-5180`, `:5420-5450`). A crit doubles the level, not the damage (`:4135-4138`). The confusion self-hit, Dev Mode's
  range and the AI's estimate share the pipeline. Normal hits drop 13–27% at L5–12; crits up to 74% at L5.
- `IBattleRules`: `CritMultiplier` removed; `CritLevelMultiplier` (2), `CritDamageMultiplier` (1), `MaxBaseDamage` (997) and
  `DamageVarianceDivisor` (255) added; `RollDamageVariance` returns the integer roll; `DamageVarianceRange` is `(int, int)`. Gen 2 values
  checked in pokecrystal (`BattleCommand_DamageCalc` doubles the base before the cap; `DamageVariation` 217–255 ÷ 255).
- Tests: `DamageCalculationTests` (a `TheoryData` table of 22 hand-computed cases and named quirk tests), `DamageRangeTests.TheDevModeRangeReadsTheSameRollBounds`,
  `ConfusionAndInputTests.SelfHit_DropsTheFractionOfTwoLOverFive`, `AccuracyAndCritTests.Gen1CritDoublesTheLevelNotTheDamage` (replaces
  `CritMultiplier_Gen1_IsTwo`), `CriticalHitContractTests.ACritInABattleDoublesTheLevelNotTheDamage`. Sabotage-checked.
- Docs: `GENERATION_SEAMS.md` (Damage formula row, variance row, snippets), `GEN_DIFFERENCES.md` (Damage Formula; the type-pair order note),
  `ARCHITECTURE.md` battle-system summary, `PRODUCT_SPEC.md`.
- Follow-up recommended, not filed: `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence`, `-Spec encounter-map` (seeded damage shifted).

---

## §3.1 Moves that never reach the hit test skip the accuracy roll, as in Gen 1 ✅ DONE (2026-11-26)

*(filed 2026-11-06; verify slice 2026-11-26, source-confirmed) — S–M.* In pokered a 0-power move rolls accuracy only if its effect calls
`MoveHitTest` itself: `ResidualEffects1` jumps straight to the effect (`core.asm:3124-3128`), and every other 0-power move skips the hit test
after `CalculateDamage` (`:3144-3146`), then runs its effect via `ResidualEffects2` (`:3213-3217`; enemy side `:5515`, `:5614`).
`AttackAction.Connects` instead rolled accuracy for every move except Swift, Struggle, Roar/Whirlwind/Teleport and X Accuracy, and the roll read
the foe's evasion even for a self-targeting move: one foe Double Team made our Recover or Swords Dance miss 25% of the time, +6 evasion 67%.
- **Wrongly rolled in ours:** Conversion, Haze, Mist, Focus Energy, Recover, Soft-Boiled, Rest, Transform, Light Screen, Reflect, Substitute,
  Splash (`ResidualEffects1`), and every self stat-up (`ResidualEffects2`; `StatModifierUpEffect`, `effects.asm:351`, calls no hit test). A wrong
  miss also zeroed `LastDamage`, which pokered leaves alone for these moves, so a Bide user could lose its stored damage.
- **Rolled correctly already** (the effect calls `MoveHitTest`): Supersonic/Confuse Ray (`effects.asm:1124`), Poison Powder/Poison Gas/Toxic
  (`:108`), Thunder Wave/Stun Spore/Glare (`move_effects/paralyze.asm:29`), Leech Seed (`leech_seed.asm:2`), Mimic (`effects.asm:1207`), Disable
  (`:1288`), the sleep moves (`:53`), the stat-downs (`:571`). Supersonic's "But it failed!" already shipped
  (`StatusMoveContractTests.DoesNotConfuseOnMiss`), and Transform landing on a Fly/Dig target matches pokered's dead check (`transform.asm:5-20`).
- **Leech Seed's line:** a miss, a Grass target and an already-seeded target all print "<TARGET> evaded attack!" (`leech_seed.asm:2-32`,
  `EvadedAttackText`); ours printed "missed" (`AttackAction.Connects`), "doesn't affect" (`LeechSeedEffect`) and nothing.
- **Mimic's miss line** (folded in by ruling 2026-11-26, from `requirements-review`): a missed Mimic prints "But it failed!"
  (`effects.asm:1207-1210`, `:1273-1274`); ours printed "missed". It joined Disable on `PrimaryEffectFailureAnnouncement`.

**DoR (rulings 2026-11-26: widen to the self stat-ups; one hit-test member; a new evaded event; after `requirements-review`, a real-data check of
every imported move against pokered's skip set, the missing theory cases, and Mimic's miss line).**
1. **Acceptance:** with the accuracy roll forced to fail, and separately against a foe at +6 evasion, each move in the "wrongly rolled" list lands
   and draws no accuracy number; a foe's such move leaves a Bide user's stored damage intact; each move in the "rolled correctly" list still
   misses. In a full battle, a Leech Seed miss, a Grass target and an already-seeded target each print "<TARGET> evaded attack!"
   (`data/text/text_3.asm:254-257`). Every imported move runs the hit test exactly when pokered does (a named skip set); a missed Mimic prints
   "But it failed!".
2. **Design:** `Gen1BattleRules.RunsHitTest` becomes a public `IBattleRules.RunsHitTest(Attack)` member, adding Mimic; `Connects` skips the
   accuracy roll when it is false, and `HitOnSemiInvulnerable` reads the same member, so the two can't drift. `ForceFleeSkipsAccuracy` is
   removed (Roar, Whirlwind and Teleport fall out of the member; the alt profile returns true for them). A new `MoveEvaded(TargetName, TargetId)`
   event, wired by hand in all four places (`ClaudeDirectives/engine.md` rule 8), behind a Leech Seed failure-announcement member; wording stays
   event-keyed in the client and console emitter, so this didn't wait on the battle-text placement decision.
3. **Gen-variable surface:** `IBattleRules.RunsHitTest(Attack)` and `LeechSeedFailureAnnouncement(LeechSeedFailure)`; the Gen 2 values were
   checked in pokecrystal (`effect_commands.asm`, `move_effects/leech_seed.asm`).
4. **Gen 1 source:** the cites above. 5. **Data vs runtime:** runtime, plus one wire event (C# and TS).
6. **Quirk the tests assert:** an evasive foe can't make Recover or Swords Dance miss; Leech Seed on a Grass type "evaded attack".
7. **Dependencies:** none. Risk: removing a draw shifts seeded RNG streams, so seeded tests may move.

**What was built (2026-11-26).**
- `IBattleRules.RunsHitTest(Attack)` replaces `ForceFleeSkipsAccuracy`: `AttackAction.Connects` draws no accuracy roll and can't miss when it is
  false, and `Gen1BattleRules.HitOnSemiInvulnerable` reads its own `RunsHitTest`. A skipped roll no longer zeroes `LastDamage`.
- `MoveEvaded` event ("<TARGET> evaded attack!") for Leech Seed's miss, Grass and already-seeded cases, behind
  `LeechSeedFailureAnnouncement(LeechSeedFailure)`; wired in the C# event, the SignalR emitter, the console emitter and `timeline.ts`. A missed
  Mimic prints "But it failed!" through `PrimaryEffectFailureAnnouncement`.
- Tests: theory cases per move in both lists (forced miss, +6 evasion), a real-data sweep over every imported move against pokered's skip set,
  full-battle Leech Seed cases including a Fly/Dig flyer, Bide intact after a foe's skipped-roll move, a seam swap, and the web event contract
  and `timeline.test.ts` for `MoveEvaded`.
- Review: `requirements-review` findings led to the widening to self stat-ups, the real-data sweep, the missing theory cases and Mimic's miss
  line (rulings above). `pr-review` findings all decided by Mo. Deferred by Mo to a real second profile: a profile that overrides `RunsHitTest`
  must also answer `HitOnSemiInvulnerable` (noted in the `GENERATION_SEAMS.md` "Hit test" row); Leech Seed's Gen 2 Substitute cause is noted in
  the "Leech Seed failure" row.
- Docs: `GENERATION_SEAMS.md` rows "Hit test", "Leech Seed failure", "Failure announcements", "Status-move miss line", "Teleport";
  `GEN_DIFFERENCES.md` (accuracy, Fly/Dig status-move line, Mimic); `PRODUCT_SPEC.md` (self-targeting moves never miss, Leech Seed line, Mimic).
- Follow-up recommended, not filed: `.\e2e.ps1 -Spec voluntary-switch`, `-Spec cadence`, `-Spec encounter-map` (seeded RNG streams shifted).

---

## §3.1 A missed move zeroes the shared last damage ✅ DONE (2026-11-26)

*(found 2026-11-24 during the Counter item; source-confirmed) — S–M.* pokered's `MoveHitTest` zeroes `wDamage` on every miss
(`core.asm:5328-5332`, `.moveMissed`), including a status move that calls it from its effect (`PoisonEffect` `effects.asm:106-113`,
`ParalyzeEffect_` `move_effects/paralyze.asm:27-33`, `SleepEffect` `effects.asm:52-57`). Ours never touched `LastDamage` on a miss of a move
that skips the damage calculation, so a Bide user whose foe missed Poison Powder or Thunder Wave counted the previous hit again where pokered
counts 0.

**DoR (confirmed 2026-11-25).** 1. any move whose hit test misses leaves the shared last damage at 0, so Bide stores 0 for that turn; a Counter
that passes its checks and then misses its accuracy roll zeroes it too (one that fails its checks leaves it). 2. the `missed` branch of
`AttackAction.Connects` sets `LastDamage` to 0 behind `IBattleRules.MissZeroesLastDamage` (Gen 1: true); Counter's own check failure and a
no-effect immunity stay untouched. 3. `IBattleRules` (new member). 4. the cites above. 5. runtime only. 6. full battles. 7. none; a
`ResidualEffects1` move that wrongly rolls accuracy would also zero on a miss, and that error stays the "Other `ResidualEffects1` moves" item's.

**What was built (2026-11-26).**
- `IBattleRules.MissZeroesLastDamage` (Gen 1 true); `AttackAction.Connects` zeroes `LastDamage` at the top of its `missed` branch, before
  `ApplyFailedHitSideEffects`, so a Jump Kick crash still writes its 1. Pre-hit stops (already statused, type immunity, Substitute) and
  Counter's own check failure leave the value. A Mist-blocked stat drop zeroes it through the start-of-move zero (stat-down moves aren't in
  `SkipsDamageCalculation`). `DelegatingBattleRules` delegates; `TestAltProfile` returns false; `MoveScenario` gained a read-only `LastDamage`.
- Tests: `BideContractTests` (missed Poison Powder stores 0, landed Poison Powder counts the previous hit again, Mist-blocked Growl stores 0,
  seam swap: `FixedBideRules` gains `missAccuracy`, read from the imported move, and `missZeroes`); `CounterContractTests` (a Counter that
  passes its checks and misses its roll leaves 0 in Gen 1 and 50 under the seam swap; one that fails its checks leaves 50);
  `CrashDamageContractTests` (a crash after a missed accuracy roll is the last damage: Jump Kick, High Jump Kick). Sabotage-checked: flipping
  Gen 1's value fails the two Gen 1 default tests; moving the zero after the crash write fails the two crash cases.
- Review: `requirements-review` 3 findings: Mist (the start-of-move zero covers it; docs row fixed, test added); Mo waived (2026-11-26) DoR line
  6's "full battles" for the Counter case (move-level test; the zero has no cross-turn reader) and the Thunder Wave control (landed Poison
  Powder instead); Mimic at a Fly or Dig target zeroing in pokered recorded as not modelled in `GEN_DIFFERENCES.md` (Bide, with a pointer in
  Mimic), and the `Gen1BattleRules.cs` comment corrected. `pr-review` PR-READY with 4 recommendations, all done; second pr-review skipped by Mo.
- Docs: `GENERATION_SEAMS.md` §2 row "A miss zeroes the last damage"; `GEN_DIFFERENCES.md` Bide note and Mimic pointer; `PRODUCT_SPEC.md` Bide.

---

## §6 `BideContractTests.AHitOnTheBideUsersSubstitute_IsStored` is flaky ✅ DONE (2026-11-25)

*(found 2026-11-24 during the Counter item; reproduced) — S, test-only.*
The test failed 1 of 8 runs alone on `HEAD` (commit `b43c122`) and about 1 in 5 with the Counter work, so a full
`.\test.ps1 -Dotnet` could go red at random. The entry guessed an unpinned battle roll behind `FixedBideRules`.

**Cause.** Not a battle roll: `Creature.CalculateStats()` rolls DVs from the global RNG (`Gen1StatCalculator` defaults to
`SystemRandomSource`). The test player has no base stats, so a 0 Defense DV (1 in 16) leaves Defense 5; the foe's Tackle
then deals 280, the second hit breaks the 500-HP Substitute and the third hits the player, so the "every hit equal"
assertion fails. A temporary 2000-iteration in-process sweep reproduced it (every mismatch had Defense 5) and showed no
mismatch after the fix; the temporary test was deleted.

**Fix.** `BideContractTests.BideAgainstAsync` pins `player.Attributes.Defense = 50`, beside the pinned HP and Speed.

**Acceptance (DoR confirmed 2026-11-25).** 50 separate `.\test.ps1 -Filter AHitOnTheBideUsersSubstitute_IsStored` runs, 0
failed; `.\test.ps1 -Dotnet` all passing; E2E not run.

---

## §3.1 Counter keys on the foe's selected move, with the Mirror Move last-move cases ✅ DONE (2026-11-24)

*(found 2026-10-29 by `requirements-review`; read-confirmed by the reviewer, source-confirmed by the 2026-11-23 verify slice; greenlit 2026-11-23) — M.*
pokered `HandleCounterMove` (`core.asm:4547-4607`) qualifies on the foe's last *selected* move: it misses when that move is Counter, has 0 power, or
isn't Normal/Fighting type, and doubles the shared `wDamage`. Ours keyed on the type of the last damage the user *took* (`LastDamageType`). Cases that
differed needed tracing (a foe that selected a Normal move but missed; damage from the user's own move in `wDamage`).
**Merged in (ruling 2026-11-15): an enemy Counter or Mirror Move on a switch or item turn** (found 2026-11-15 by `requirements-review`, menu-item item;
unverified). No player move runs on a switch or item turn, so pokered's enemy Counter and Mirror Move read the stale `wPlayerSelectedMove` and `wDamage`
from the previous turn (`MirrorMoveCopyMove` too); whether ours matched was untraced. The same trace covers both.
**Merged in (ruling 2026-11-21): a failed Mirror Move is the user's last move** (found 2026-11-21 by `requirements-review`, Metronome item;
source-confirmed by the reviewer). pokered's `UsedMoveText` writes `wPlayerUsedMove` / `wEnemyUsedMove` on every announcement, so a failed Mirror Move
leaves MIRROR_MOVE there and a foe's Mirror Move then fails (`core.asm:4979-4985`, `.mirrorMoveFailed`). Ours recorded nothing on a failure
(`AttackAction.cs:115-122`), so the foe's Mirror Move copied the user's earlier move. Metronome calling Mirror Move made it easier to reach.

**Verify slice 2026-11-23 (source-confirmed against pret/pokered master).** Counter reads three things refreshed at different times: the foe's selected
move *number* (`wEnemySelectedMove`, written at selection; Metronome and Mirror Move overwrite it with the called move, `core.asm:4980`), the foe's
*loaded* move data (`wEnemyMovePower`/`Type`, written by `GetCurrentMove` only past the status checks, `:3091-3095` / `:5488`, so a fully paralysed foe
keeps its previous move's power and type), and the shared `wDamage` (zeroed by a miss `:5330`, set by a Substitute-soaked hit `:4869-4881` and a
confusion self-hit, doubled in place by Counter, capped at $FFFF `:4594-4604`). Mirror Move copies `w*UsedMove`, which `UsedMoveText` writes on every
announcement (`used_move_text.asm:9-18`), a sleep or freeze turn zeroes, and any send-out zeroes on **both** sides (`SendOutMon` `:1741`,
`EnemySendOutFirstMon` `:1303`); it fails only on 0 or MIRROR_MOVE (`:4981-4984`). Our shared `LastDamage` already behaved as `wDamage`. Diverging cases,
all reachable: **C1** the foe's Normal/Fighting move misses (pokered misses; ours countered an older hit); **C2** the foe uses a 0-power move after an
earlier hit (misses; ours countered the old hit); **C3** the foe's hit is soaked by the user's Substitute (2× the soaked damage; ours ignored it); **C4**
the foe is fully paralysed or hits itself in confusion (2× `wDamage`, i.e. the user's own last hit or the self-hit, keyed on the foe's last *loaded*
move; ours countered an older hit); **C5** both use Counter (both miss; ours both connected); **C6** an enemy Counter on the player's item or switch turn
(the player's previous selection + the last `wDamage`, so the incoming mon can be hit; ours used the enemy's own last-taken record); **M1** a failed
Mirror Move, then the foe's Mirror Move (fails; ours copied an older move); **M2** the foe Struggled (Mirror Move copies Struggle; ours copied the foe's
earlier move); **M3** the player switches and the enemy can't act, then the new mon's Mirror Move (fails; ours copied the pre-switch move). Already
matching: an enemy Mirror Move on a switch turn (fails) or item turn (copies), fixed-damage Normal/Fighting hits being counterable, Bide's unleash.
Not modelled (invisible: our UI has no hover state): the move-menu cursor rewriting `wPlayerSelectedMove` on hover (`:2869`), a `GEN_DIFFERENCES.md`
note in this item's commit.

**Rulings 2026-11-23 (all as recommended):** M2 and M3 join this item (M2 made the inline Struggle check in "Audit the inline battle rules" obsolete);
the design below; Counter reads the *loaded* move's power and type (C4); the test list below. **DoR:** ✅ Ready (confirmed 2026-11-23).
1. Counter misses when the foe's selected move is Counter, or the foe's loaded move has 0 power or isn't Normal or Fighting, or the shared last damage
   is 0; otherwise it deals 2× the shared last damage, capped at 65535. Mirror Move fails when the foe's last move is none or Mirror Move, copies
   Struggle, and a failed Mirror Move stays the user's last move; any send-out clears both sides' last move. C1–C6 and M1–M3 then match pokered.
2. A per-side move record owned by `Battle` (survives a switch, as pokered's does), passed to `AttackAction` like `LastDamage`: the selected move
   (written at selection, overwritten by a Metronome or Mirror Move call) and the loaded move (written once the move passes the status checks; for the
   player also at selection). `CounterEffect` reads the foe's record and the shared `LastDamage`; `BattleState.LastDamageTaken` / `LastDamageType` and
   their write in `DealDamageToTarget` are deleted. Mirror Move records itself at its announcement (the called move overwrites it); Struggle records
   itself; `BringInMember` clears the foe's last move as well as the incoming creature's. The inline Struggle check at `AttackAction.cs:160` goes.
3. `IBattleRules`: `CounterQualifies(selected, loaded)` (signature change, Gen 1 as line 1), the Counter damage cap on the Counter seam, new
   `MirrorMoveCanCopy(lastMove)` (Gen 1: anything but Mirror Move), new `SendOutClearsBothLastMoves` (Gen 1 true).
4. pokered `HandleCounterMove` `core.asm:4547-4610`; `GetCurrentMove` after the status checks `:3091-3095`, `:5488`; `wDamage` zeroed on a miss
   `:5330`, Substitute path `:4869-4881`; `MirrorMoveCopyMove` `:4961-4989`; `UsedMoveText` `engine/battle/used_move_text.asm:9-18`; send-out zeroing
   `:1741`, `:1303`; cursor hover `:2869`.
5. Runtime only.
6. One full-battle test per case C1–C6 and M1–M3, with C1 and C5 from both sides; each new or changed seam member proven by a swapped rule
   (`DelegatingBattleRules`); forced outcomes only through the rules seam.
7. None. It absorbed the Mirror Move Struggle line of "Audit the inline battle rules".

**`requirements-review` rulings 2026-11-24 (all as recommended):** an asleep or frozen pick and a Struggle pick write nothing to the record (new
`SkipsMoveSelection`, both sides tested); a real-data test pins `HasGen1Power` for every Normal/Fighting move (it differs from pokered only on Night
Shade, rejected by type); C4's confusion self-hit and C6's item turn get full-battle tests (`FullBattle.Fight` takes a bag); a failed Mirror Move's
selection write is a not-modelled `GEN_DIFFERENCES` note; the missed-move zeroing and the flaky Bide test are filed as their own entries.
**`pr-review` 2026-11-24: CHANGES-REQUESTED; rulings (all as recommended, re-review skipped):** a test that a called Counter becomes the caller's
selection (a Metronome-called Counter kept across a sleep; a Mirror Move-then-Counter turn can't show it, since Mirror Move and Metronome zero `wDamage`
themselves, `core.asm:3143` before `:3198`); the Bide-unleash case folded into the Counter Theory; `MoveEffectContext.LastDamage` / `FoeMoves` made
`required`; the seam widened to `SkipsMoveSelection(creature)` (asleep, frozen or recharging, `SelectEnemyMove` `:2938-2947`) with freeze and recharge
tests; stale and over-budget comments fixed; a `STATE_MODEL.md` line on the per-side record.

**What was built (2026-11-24).**
- `Battle` keeps a per-side `MoveRecord` (Selected, Loaded) that survives a switch.
- Counter reads the foe's record plus the shared `LastDamage`; `BattleState.LastDamageTaken` / `LastDamageType` are deleted.
- `LastMoveUsed` is recorded on every announcement (Mirror Move, Metronome and Struggle included); a copied Struggle runs as the user's Struggle; a
  send-out clears both sides' last move.
- Seam members: `CounterQualifies(selected, loaded)` (changed), `CounterDamage` (65535 cap), `MirrorMoveCanCopy`, `SendOutClearsBothLastMoves`,
  `SkipsMoveSelection(creature)` (asleep, frozen or recharging).
- Tests: a full battle per case, seam swaps, a real-data test over every imported Normal/Fighting move, and sabotage checks. Two older tests asserted
  the opposite of pokered: the `CounterInteractionTests` Splash test was flipped (C2), and `SubstituteInteractionTests`' Counter-vs-own-Substitute
  test was deleted, replaced by C3. The harness gained `MoveScenario.FoeLastMove`, `Gen1MoveContract.AllMoves`, and a `FullBattle.Fight` that takes an
  `IBattleInput` and a `Bag`.
- Docs: `GENERATION_SEAMS.md` §2 (Counter row, new Mirror Move row), `GEN_DIFFERENCES.md` (Counter and Mirror Move), `PRODUCT_SPEC.md`, `STATE_MODEL.md`,
  `ARCHITECTURE.md` wording.
- **Filed during the item (both since archived, 2026-11-25 and 2026-11-26):** §3.1 "A missed move zeroes the shared last damage"; §6 "`BideContractTests.AHitOnTheBideUsersSubstitute_IsStored`
  is flaky".

---

## §3.1 A secondary freeze, burn or paralysis never lands on a target of the move's type ✅ DONE (2026-11-23)

*(found 2026-10-29 by `requirements-review`; read-confirmed by the reviewer, source-confirmed by the 2026-11-23 verify slice) — S.* pokered
`FreezeBurnParalyzeEffect` (`effects.asm:194-212`, enemy side `:256-267`) skips a secondary freeze, burn or paralysis whenever the move's type
equals either target type. `Gen1BattleRules.CanReceiveStatus` modelled only Poison, burn vs Fire and Normal→Normal paralysis, so Ice Beam could
freeze an Ice-type, Thunderbolt and Thunder could paralyze an Electric-type, and Lick (Ghost) could paralyze the Gastly line. Burn vs Fire already
matched, since every Gen 1 burn secondary is a Fire move. **DoR:** ✅ Ready (2026-11-23, user confirmed the drafts; greenlit the same day).

- **Acceptance:** a damaging move's secondary freeze, burn or paralysis never lands when the move's type matches either target type; the damage
  still lands and no failure line prints.
- **Design:** `Gen1BattleRules.CanReceiveStatus`: Poison/BadPoison → not a Poison-type; Freeze/Burn/Paralysis → neither target type equals the move's
  type; otherwise true. The signature is unchanged. The AI scoring (`MoveEvaluators.cs`) reads the same seam.
- **Gen surface:** `IBattleRules.CanReceiveStatus` (existing seam). **Gen 1 source:** `effects.asm:194-212` / `:256-267`; poison keys on the target's type
  only (`PoisonEffect`, `:94-98`); pure paralysis checks only Electric vs Ground (`move_effects/paralyze.asm:13-26`), so Thunder Wave still paralyses an
  Electric-type; Tri Attack has no Gen 1 secondary (`data/moves/moves.asm:174`). **Data vs runtime:** runtime only. **Dependencies:** none.
- **Quirk the tests assert:** Ice Beam vs Ice, Thunderbolt vs Electric, Lick vs Ghost, Ember vs Fire each deal damage and leave no status; Ice Beam
  freezes a non-Ice target (control); Thunder Wave paralyses an Electric-type (guard).

**As built (2026-11-23).** `Gen1BattleRules.CanReceiveStatus` applies the same-type rule to Freeze/Burn/Paralysis; poison unchanged; pure status moves
still go through `PureStatusMoveCanAffect`. The AI evaluator reads the seam, so it no longer values freezing an Ice foe with an Ice move (the −0.30
penalty is the one in `ARCHITECTURE.md` §2.13). Tests: `ImmunityContractTests` — the `SecondaryStatusNeverLandsOnATargetSharingTheMovesType` Theory,
the full-battle `TheSameTypeRuleReadsTheTypesConversionCopied`, the `IceBeamFreezesATargetOfAnotherType` control and `ThunderWaveParalyzesElectricTypesInGen1`
guard; `SecondaryStatusContractTests` adjusted; `MoveEvaluatorTests` — `Status_PureFreezeMoveIsValuedAgainstAnIceFoe` (renamed) and
`Status_IceMovesFreezeIsNotValuedAgainstAnIceFoe`. Sabotage-verified against the old rule. Docs: `GENERATION_SEAMS.md` §2 "Status by type",
`GEN_DIFFERENCES.md` Roll Order, `PRODUCT_SPEC.md`.

**Reviews and rulings (2026-11-23).** `requirements-review` raised four findings, user ruled: (1) add a Conversion full-battle test (done: the rule reads
the types Conversion copied); (2) a Metronome / Mirror Move called-move test **waived** — `ExecuteInner` runs the called move as its own action, so it
takes the same path; (3) the AI −0.30 penalty is already covered by `ARCHITECTURE.md` §2.13, no change; (4) the TODO entry body described the old state in
present tense, reconciled on archive. `pr-review`: PR-READY; its recommended comment trims applied (two test comments) and its advisory `GEN_DIFFERENCES.md`
wording applied (names both seam members); its advisory about the redundant control test was not acted on, since DoR line 6 asked for it.

---

## §3.2 A re-import marks `pokemon.db` changed with identical data ✅ DONE (2026-11-21)

*(S; found 2026-11-06 in the process pass, read-confirmed.)* `PokemonImport.cs:140`, `EvolutionImport.cs:71` and `GameAvailabilitySeeder.cs:138` deleted
and re-inserted their rows, so every run regenerated auto-increment IDs and the binary differed. It left the working copy dirty after three
sessions (2026-11-02, 11-03, 11-05), and `git restore` then failed while the sqlite MCP server held the file open.
Design pass 2026-11-21: the dirty `pokemon.db` was pure churn (evolution, availability and learnset rows equal `HEAD`'s but for their `AUTOINCREMENT`
IDs); `PokemonImport` also rewrote every species row (`Species.Update` on a detached object marks every column); any write transaction changes the
file, so only skipping writes can work.

- **Acceptance:** two importer runs in a row leave `pokemon.db` byte-identical to the committed file (`git status` clean), with the same row content.
- **Design (approved 2026-11-21):** sync by natural key: a shared importer helper deletes the missing, inserts the new, and copies values onto matched
  rows, for learnsets (species, move, method, level, generation), evolutions (from, to, generation), game availability (species, version) and the
  species row; an unchanged run saves nothing. User ruling 2026-11-21: EF Core 9's `Migrate()` writes its `__EFMigrationsLock` row on every call,
  which alone changes the file, so `EnsureDatabaseCreated()` migrates only when a migration is pending (all three contexts).
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** importer only. **Dependencies:** none; not logic-heavy.
- **Quirk asserted:** a second run on one database keeps the row IDs and saves nothing.

**As built (2026-11-21).** `PokeApiConnector/RowSync.cs`: `Apply` syncs tracked rows to a desired set by natural key (delete missing, insert new, copy
values onto matched rows so EF writes only changed columns); `CopyValues` copies non-key values onto a tracked row. Used for learnsets, evolutions
(within Gen 1), game availability and the species row (tracked + `CopyValues` instead of a detached `Update`). `GameAvailabilitySeeder.SeedGen1Async`
gained an optional context factory (test seam). `EnsureDatabaseCreated()` in the three contexts calls `Migrate()` only when a migration is pending.
Tests: `TempImportDatabases.WatchPokemon()` (a `PRAGMA data_version` write probe); "unchanged re-import keeps the row ids and writes nothing" cases in
`LearnsetImportSafetyTests`, `EvolutionImportSafetyTests` and `GameAvailabilitySeederTests`;
`MigrationTests.EnsureDatabaseCreated_WritesNothingWhenTheSchemaIsCurrent` (sabotage, always Migrate, failed the two tests that call it).
Verified: `git restore pokemon.db`, then two full importer runs left `pokemon.db`, `moves.db` and `items.db` byte-identical. Docs: `DATA_IMPORT.md`
§4.3, §4.6, §4.7, §5.3.

---

## §3.1 Metronome can call Mirror Move, as in Gen 1 ✅ DONE (2026-11-21)

*(found 2026-11-21 by the Disable / Mimic verify slice; source-confirmed) — S.* pokered's `MetronomePickMove` (`core.asm:5013-5035`) rejects only 0,
Metronome and Struggle; `AttackAction` also rejected Mirror Move (`m.Name != "mirror-move"`), inline, pinned by `MetronomeTests.Metronome_NeverCallsMirrorMove`
with no source. Gen 2 rejects a longer list, so the list is generation-variable and belongs on a seam. **DoR:** ✅ Ready (2026-11-21, user confirmed the drafts).

- **Acceptance:** Metronome can call any move but Metronome and Struggle; a called Mirror Move copies the foe's last move, or fails as Mirror Move does.
- **Design:** the inline filter moves to `IBattleRules.MetronomeCanCall(Attack)`.
- **Gen surface:** `MetronomeCanCall` (Gen 1: anything but Metronome and Struggle; Gen 2's list, unverified, differs). **Gen 1 source:** `core.asm:5013-5035`.
  **Data vs runtime:** runtime only. **Dependencies:** none; the called-Mimic slot write shipped the same day.
- **Quirk the tests assert:** a forced roll calls Mirror Move and it copies the foe's last move; Metronome and Struggle stay excluded; Metronome → Mirror
  Move → Mimic writes the copy into the Metronome slot (the outermost calling slot, deferred here from the called-Mimic item, user ruling 2026-11-21).
- **As built (2026-11-21):** `IBattleRules.MetronomeCanCall(Attack)` (Gen 1 `Gen1BattleRules`: anything but Metronome and Struggle); `AttackAction`'s Metronome
  branch filters its pool through it and the inline Mirror Move exclusion is gone; `DelegatingBattleRules` passes it through. Tests: `MetronomeTests` — a full
  battle where a called Mirror Move fails on turn 1 (the foe hasn't moved) then copies the foe's Tackle; `MetronomeNeverCallsStruggle` (a Struggle-only pool,
  so it cannot recurse); `TheSeamDecidesWhatMetronomeCanCall`. `UniqueMoveEffectContractTests` — a real-data Theory pinning `MetronomeCanCall` for
  metronome / struggle (false) and mirror-move / tackle (true). `MimicContractTests` — Metronome → Mirror Move → Mimic writes into the Metronome slot.
  Sabotage runs confirmed each can fail.
- **Reviews and rulings (2026-11-21):** `requirements-review`: two pre-existing Mirror Move findings merged into open entries ("The MIRROR MOVE failed!" line into
  "Binding and miss lines follow pokered's text"; a failed Mirror Move as the user's last move into "Counter keys on the foe's selected move"); a not-modelled
  transformed-PP note added to `GEN_DIFFERENCES.md`. `pr-review`: PR-READY; the real-data Theory and the unused `using` done; the inline Struggle check in
  Mirror Move (`AttackAction.cs:160`) filed under "Audit the inline battle rules".

---

## §3.1 A Mimic called by Metronome or Mirror Move copies into the calling slot ✅ DONE (2026-11-21)

*(found 2026-11-20 by `requirements-review`, Mimic pick item; source-confirmed) — S–M.* `AttackAction.ExecuteInner` ran the called move on a fresh
`PokemonAttack`, so a called Mimic's copy landed on that temporary wrapper and was gone at once (the picker still opened and "learned X" printed).
pokered writes the copied move into the slot at `wPlayerMoveListIndex` / `wEnemyMoveListIndex` (`effects.asm:1236-1267`), the Metronome or Mirror Move
slot, which keeps it for the battle. Since 2026-11-20 `MimicEffect` had left an earlier real Mimic copy alone in this case. Verify slice 2026-11-21:
confirmed against current pokered (`effects.asm:1204-1267`, the write at `.playerTurn` `:1262-1267`); the slot keeps its own PP, and the copy reverts on
switch-out and at battle end, as our reverts do. **DoR:** ✅ Ready (2026-11-21, user approved the design pass and the drafts).

- **Acceptance:** a called Mimic's copy replaces the calling Metronome / Mirror Move slot for the rest of the battle, keeping that slot's PP, and
  reverts with any other Mimic copy on switch-out and at battle end.
- **Design (approved 2026-11-21):** `ExecuteInner` passes the calling slot down, nested calls keeping the outermost (Metronome → Mirror Move → Mimic
  lands in the Metronome slot); `MimicEffect` writes into that slot; `BattleState`'s single `MimicWrapper` / `MimicOriginalBase` pair becomes one
  record per swapped slot, all reverted together.
- **Gen surface:** none (the slot write has one shape; whether Mimic can be called at all is the Metronome call list, "Metronome can call Mirror
  Move"). Gen 2's Mimic is unverified. **Gen 1 source:** the cites above. **Data vs runtime:** runtime only. **Dependencies:** none.
- **Quirk the tests assert:** full battles: Metronome calls Mimic and the Metronome slot then uses the copy; a real Mimic copy and a called one
  coexist; every swapped slot reverts on switch-out and at battle end.
- **As built (2026-11-21):** `AttackAction` has a private init-only `CallingSlot`, set only by `ExecuteInner` (`CallingSlot ?? _selectedMove`, so
  nested calls keep the outermost); the effect context gains `MoveSlot` (`SelectedMove` stays the executing wrapper, which Binding needs).
  `MimicEffect` writes the copy into `MoveSlot` after `Creature.RecordMimicSwap(slot)`, which records each written slot's first original (no MoveSet
  guard, so no copy can escape the revert); the old mid-battle restore of an earlier copy is gone (pokered writes only the one slot).
  `BattleState.MimicWrapper` / `MimicOriginalBase` became `List<MimicSwap> MimicSwaps`; `Creature.RestoreMimickedMove` became `RestoreMimickedMoves`.
  Tests in `MimicContractTests`: Metronome → Mimic into the Metronome slot beside an earlier copy (used, PP −2); Mirror Move → Mimic into its slot
  (used, PP −2); the foe's Mirror Move → Mimic; a slot copied twice reverts to its first move; every copy reverts across a switch and at battle end.
  `FullBattle.Fight` gained `playerParty`. This commit also carries the CRLF → LF normalization of five files (`creaturegame.sln`, `Attack.cs`,
  `Attributes.cs`, `Creature.cs`, `creaturegame.csproj`), merged in by user ruling 2026-11-21 after a separate commit failed in the pre-commit hook
  (the §7.1 "Pre-commit hook: staged snapshot" gap).
- **Rulings (2026-11-21):** the "two real Mimic copies coexist" test is WAIVED (unreachable: `AddAttack` refuses duplicate ids, so two Mimic slots
  cannot exist; the real + called case is tested). The nested Metronome → Mirror Move → Mimic test is DEFERRED to "Metronome can call Mirror Move".

---

## §3.1 The "is disabled!" check matches the move, not the slot ✅ DONE (2026-11-21)

*(S; found 2026-11-09 by `opus-engineer`, Fly and Dig item; source-confirmed by the verify slice 2026-11-21).* pokered blocks Disable two ways: the
move menu and the foe's pick by slot (`core.asm:2845-2852`, enemy `:2989-2996`), and the pre-move check by move number (`wPlayerDisabledMoveNumber` vs
`wPlayerSelectedMove`, `:3437-3446`). Metronome and Mirror Move write the called move's number into `wPlayerSelectedMove` and jump past the status
checks (`:3198-3211`), so the calling turn is never checked. Ours compared the instance in the pre-move check, so two cases diverged: (a) a Mimic copy
that duplicates a known move, the other copy disabled: pokered loses the turn ("Tackle is disabled!"), we used it; (b) a called lock-in move (Fly, Dig,
Thrash, Rage, Bide, the charge moves) whose number is the disabled slot's: pokered blocks its continuation turn, and for Fly or Dig the user stays out
of reach (the glitch in `GEN_DIFFERENCES.md`, now reachable). **DoR:** ✅ Ready (2026-11-21, user confirmed the verify slice's drafts).

- **Acceptance:** the pre-move check blocks any selected move with the disabled move's number, from any slot or a called move's continuation; selection
  stays by slot; the Metronome / Mirror Move calling turn stays unchecked.
- **Design:** Disable records the disabled move's number (`BattleState.DisabledMoveId`) beside the slot when it lands; `DisabledMoveStops` compares the
  selected move's number with it. No central method changes. (Drafted as "records the disabled move (its `Attack`)"; reworded during the build.)
- **Gen surface:** `IBattleRules.DisabledMoveCheckMatchesMoveId` (Gen 1 true; Gen 2 unverified). **Gen 1 source:** the pokered cites above.
- **Data vs runtime:** runtime only. **Dependencies:** none.
- **Quirk the tests assert:** full battles: the Mimic-duplicate pick loses the turn with "is disabled!"; a Mirror Move'd Fly into a disabled Fly slot
  prints "is disabled!" on the release turn and the user stays out of reach; Metronome calling the disabled move's number still runs on the calling turn.
- **As built:** `BattleState.DisabledMove`'s setter also records `DisabledMoveId` (the slot's move number at lock time); `StatusResolver.DisabledMoveStops`
  compares move numbers under the seam; selection (menu, `CanSelect`, AI) stays by slot; `Battle.SelectMoveAsync`'s stale doc comment reworded.
  `DisableContractTests` gained six full battles (Mimic-duplicate Theory over the seam, foe-side Mimic duplicate, Mirror Move'd Fly into a disabled Fly
  slot, Mirror Move'd Thrash stays locked and loses each turn until re-enabled, Transform keeps the number, Metronome's calling turn unchecked);
  `PreMoveCheckContractTests` gained a Theory (either seam value stops the disabled slot and no other move). The full-battle helper moved to
  `TestSupport/FullBattle.cs`, shared with `MimicContractTests`. Rulings 2026-11-21 (`requirements-review`): Transform keeps the number, tested, note
  reworded; Thrash and foe-side tests added. `GEN_DIFFERENCES.md` (Disable bullet, Transform note, Fly glitch), `GENERATION_SEAMS.md` §2, `STATE_MODEL.md`
  §2 and `PRODUCT_SPEC.md` updated.

---

## §4.5 Escape = B on the move-teach picker and the Poké Center ✅ DONE (2026-11-21)

*(small; filed 2026-11-21 from the Escape = B item below).* The two remaining prompts with a negative answer. **DoR:** ✅ Ready (2026-11-21).

- **Acceptance (as built):** Escape answers as B, once, and a backdrop click does nothing. On `MoveTeachTargetModal`, Escape and the "Don't teach X"
  button open a "Don't teach X?" YES/NO; YES skips the teach (`onChoose(null)`), NO or Escape goes back to the picker. On `RecoveryModal`, Escape is
  SKIP (`onRespond(false)`).
- **Design:** `dismiss={{ onBKey }}` on both (`FRONTEND_PLAN.md` → Dismiss); the picker holds a local `confirming` state and a `.lead-confirm` row in
  `RosterPicker.css`.
- **Gen surface:** none; the key map is theme. **Data vs runtime:** client only. **Dependencies:** none.
- **Gen 1 source (pokered):** TM use: B at "Teach X to a POKéMON?" is NO and the item is not used (`engine/items/item_effects.asm:2181-2189`); B in
  the TM party menu cancels the teach (`item_effects.asm:2204-2218`). Poké Center: the nurse's HEAL/CANCEL menu (`home/yes_no.asm:21-27`) takes B as
  the second item (`engine/menus/text_box.asm:310-313, 327-329`), which goes to the declined-healing path (`engine/events/pokecenter.asm:13-16, 41-42`).
- **As built / ruling (user, 2026-11-21, on a `requirements-review` finding):** pokered's B keeps the TM, but ours was spent on the reward pick, so
  declining the teach is permanent and is never one press. The picker's B and its "Don't teach X" button open the confirm (same shape as "Stop learning
  X?"); a confirm's B is NO, back to the picker. The first draft mapped B straight to `onChoose(null)`.
- **Quirk the tests assert:** `bKey.test.ts`: the picker's B opens the confirm and sends nothing; the confirm's B is NO, back; the Poké Center's B is
  SKIP; a backdrop click answers none of them.
- **Spec assertion (user ruling 2026-11-21):** `e2e/modal-accessibility.spec.ts`'s "prompt arriving over the pinned Run Map" case now asserts the
  seed's first prompt is one that ignores Escape (reward pick or route choice, `blockingPrompt`) before pressing Escape. Ran by the user: 7/7 passed;
  tsc + Vitest pass.

---

## §4.5 Escape = B on the prompts that have a negative answer ✅ DONE (2026-11-21)

*(small).* Escape acts as Gen 1's B on the step showing, in the evolution, shop, acquisition, nickname and move-replacement modals. The required
choices stay blocking. **DoR:** ✅ Ready (2026-11-21; user rulings: learn-move follows pokered, an Escape-only dismiss variant, acquisition walks back one step).

- **Acceptance:** Escape answers as B, once, on the visible step: evolution → CANCEL; shop → Leave; acquisition offer → DECLINE, swap picker → BACK,
  release confirm → NO, nickname → no nickname (its backdrop click goes, ruled 2026-11-21); move replacement: the forget list opens "Stop learning X?"
  and sends nothing, and either confirm → NO. A held Escape's auto-repeat is ignored. Escape does nothing on `RouteChoice`, `RewardChoice`,
  `LeadChoice`, `SwitchIn` and `MimicChoice`. A backdrop click never answers a prompt. Waived 2026-11-21: the learn-move fold of "Delete an older
  move?" (`FRONTEND_PLAN.md` → Dismiss), Vitest pinning `RouteChoice` (inline in `BattleScreen`), and `pr-review` for this item.
- **Design:** a new `ModalDismiss` variant `{ onBKey: () => void }` wires Escape through `useEscapeKey` with no backdrop click; `{ onEscape }` stays for
  overlays that only draw client state, since its backdrop click would let a stray click decline an evolution or leave the shop. The `Modal.tsx`
  comment is updated to match.
- **Gen surface:** none; the key map is theme.
- **Gen 1 source (pokered):** evolution B cancels at once (`engine/movie/evolution.asm:54-55, 142-159`; ignored under `wForceEvolution`, which we don't
  model); learn move: B on the forget list or at "Delete an older move?" goes to "Abandon learning X?", where B is NO, so B never abandons on its own
  (`engine/pokemon/learn_move.asm:29, 76-90, 104-110, 146-159, 182-184`); YES/NO menus take B as the second item, NO
  (`engine/menus/text_box.asm:310-313, 327-329`); the mart's B leaves whatever the cursor is on (`engine/events/pokemart.asm:28-30`). Acquisition is
  ours; it follows B = NO, one step back per press.
- **Data vs runtime:** client only. **Dependencies:** none.
- **Quirk the tests assert:** Vitest, one case per prompt step (`bKey.test.ts`): each step's Escape answer; Escape on the learn-move list opens the
  confirm and sends nothing; Escape on a required prompt and a backdrop click send nothing.
- **Shipped:** `Modal.tsx` `ModalDismiss { onBKey }` with the pure `dismissHandlers`; `useEscapeKey` `isEscapePress` ignores auto-repeat;
  `moveReplacementOnB` and `acquisitionOnB`; `NicknameModal` takes `{ onBKey }`. Design detail → `FRONTEND_PLAN.md` → Modal focus → Dismiss.

---

## §3.1 The player chooses what Mimic copies ✅ DONE (2026-11-20)

*(found 2026-11-03, move description audit; design pass 2026-11-20, source-confirmed) — M–L.* Ours always picked at random and
excluded Mimic (`MoveEffects.cs:377-384`), refused a second Mimic once one copied (`:374`), and printed nothing on a failure.

**DoR** (design rulings 2026-11-20, all four recommendations taken):
1. **Acceptance:** the player's Mimic opens a picker of the target's moves and copies the one picked; the opponent's
   copies a random filled slot without asking. Any filled slot is copyable, Mimic included, and a copied Mimic can be
   used again. Every failure (the hit test, a Fly/Dig target, nothing to copy) prints "But it failed!" and opens no
   picker. The copied move keeps Mimic's PP. A refresh while the picker is open re-opens it.
2. **Design:** `AttackAction.ExecuteAsync` becomes truly async; after the hit test, when Mimic will
   succeed and `MimicPickFor` says the user chooses, it emits a new `MimicChoiceOffered` (`PromptEvent`) and awaits a new
   `IBattleInput.ChooseMimicMoveAsync(MimicChoiceContext)` (default: slot 0, so automated inputs never block); the
   index rides on `MoveEffectContext` and `MimicEffect.Apply` stays synchronous (rejected: async `IMoveEffect`, which
   touches every effect). Web: a TCS in `SignalRInput` (plus its `Cancel()` line), a hub `RespondMimicChoice`, an
   out-of-range index corrected downstream, the `_openPrompt` replay and a `replayDedupe` key; the event is wired in
   all four places (`ClaudeDirectives/engine.md` rule 8). Client: a timeline step after the "used MIMIC!" line raises
   the picker, the move grid in a "which technique?" mode listing the foe's move names only, with no cancel (Escape
   does nothing). Central code: both gates.
3. **Gen-variable surface:** `IBattleRules.MimicPickFor(BattleSide)` (Gen 1: player → user chooses, opponent → random
   slot; Gen 2 will add the target's last-used move) and `IBattleRules.MimicCanCopy(Attack)` (Gen 1: any filled slot).
   The "But it failed!" line is the existing failure event, not a new seam.
4. **Gen 1 source:** pokered `effects.asm:1204-1274` (`MimicEffect`: `MoveHitTest` :1207, the `INVULNERABLE` checks
   :1222/:1246, the random retry over filled slots :1224-1234, the player's menu :1244-1261, the slot write of the move
   id only :1262-1267, `PrintButItFailedText_` :1274); `core.asm:2508-2519` (`.mimicmenu` lists `wEnemyMonMoves`) and
   :2553-2556 (Up/Down/A only, no B).
5. **Data vs runtime:** runtime (engine, hub, client); no data change.
6. **Quirk to test:** full battles: a scripted player pick of slot 2 copies exactly the foe's slot-2 move with
   Mimic's PP; the opponent's Mimic never consults its input and copies the forced random slot; Mimic copies Mimic and
   the copy works again; a Mimic into a Fly user prints "But it failed!" with no prompt. Plus the `MimicChoiceOffered`
   wire round-trip, a Vitest case that the picker opens and Escape doesn't close it, and a reconnect replay of the
   open prompt.
7. **Dependencies:** none. Whether Mimic rolls accuracy at all stays with *Other `ResidualEffects1` moves*.

**Shipped (2026-11-20):** as designed. A Mimic called by Metronome or Mirror Move still copies onto a temporary
wrapper (the copy vanishes) but no longer disturbs an earlier real copy; the faithful fix shipped 2026-11-21 (§3.1
*A Mimic called by Metronome or Mirror Move copies into the calling slot*, above). `Other ResidualEffects1 moves` gained a Mimic cite and stays open.

---

## §3.1 Teleport flees a wild battle, and the flee lines follow pokered ✅ DONE (2026-11-17)

S, source-confirmed. Found 2026-11-16 by `requirements-review` (Bide item); source-read 2026-11-16 against pret/pokered `ba9c056`; rulings A and B taken 2026-11-16, B refined mid-build 2026-11-17.

**Finding.** pokered gives Teleport, Roar and Whirlwind one routine, `SwitchAndTeleportEffect` (`effects.asm:810-911`), branching only on the move number. We imported Teleport with no effect, so it did nothing (a wild Abra, which knows only Teleport, never escaped), and `Gen1BattleRules.SkipsDamageCalculation` matched it by its blank shape. The flee lines were also off for all three: `timeline.ts` worded `CreatureFled` by side only ("... fled!" / "... was blown away!"), where pokered words it by move.

**DoR.**
1. **Acceptance:** in a wild battle a Teleport that passes the level check ends the battle with the *user* fled (no XP; the run advances, as after Roar). A failed check, or any trainer battle, prints "But it failed!" and the battle goes on, for either side. Teleport skips the accuracy test. The flee lines read, per pokered: Teleport "<USER> ran from battle!" (`text_3.asm:126`), Roar "<TARGET> ran away scared!", Whirlwind "<TARGET> was blown away!". The blank-shape clause in `SkipsDamageCalculation` goes, since the effect list covers Teleport (the `teleport` mapping-table row stays). `UniqueMoveEffectContractTests.SwitchMoveIsAnnouncedButHasNoCombatEffect` and `MoveDescriptionDataContractTests.Teleport_StatesThatItDoesNothingInOurGame` are rewritten; the "Has no effect." override becomes Teleport's Gen 1 description.
2. **Design (Mo ruling 2026-11-16, A and B; B refined mid-build 2026-11-17):** A: a new `MoveEffect.Teleport` with its own `TeleportEffect`, which sets the user's `BattleState.FledFromMove` and reuses `ForceFleeFailsVsTrainer`, `ForceFleeSucceeds(user, target)` and the accuracy skip (`AttackAction` takes the new effect too); no move branching inside `ForceFleeEffect`. B, refined: a cause enum would have made the engine tell Roar from Whirlwind by name, so instead `CreatureFled` carries `MoveName`, the slug from `FledFromMove` (`HasFled` is now derived from it), projected to the client by hand (`ClaudeDirectives/engine.md` rule 8) and round-tripped in `WebEventContractTests`. The client's `fledMsg` words the line by slug, as `chargingMsg` does, and as pokered branches on the move number; it stays in `timeline.ts` until the battle-text placement decision moves it.
3. **Gen-variable surface:** new `IBattleRules.TeleportFailureAnnouncement` (Gen 1: `Failed`, wild and trainer alike). Reused: `ForceFleeFailsVsTrainer`, `ForceFleeSucceeds`, `ForceFleeSkipsAccuracy`. The flee line per move is presentation text keyed on the move's slug, not a rule.
4. **Gen 1 source:** `effects.asm:817-832` (the level check: success if user >= foe, else rand[0, user + foe] >= foe / 4), `:836-838` and `:852-854` (Teleport -> `PrintButItFailedText_`), `:896` + `core.asm:5477` (enemy side: `ConditionalPrintButItFailed` reads `wMoveDidntMiss`, reset to 0 and never set for a residual effect, so it always prints), `:903-909` (the three success lines), `residual_effects_1.asm` + `core.asm:3127` (no accuracy test).
5. **Data vs runtime:** both. Importer: map `teleport` to `MoveEffect.Teleport` and set its description; re-import `moves.db` in full. Engine: the effect class, the seam member, the event field and its projection. Frontend: the `timeline.ts` wording by slug.
6. **Quirk to test:** Teleport fails on the level roll (Gen 3+ always escapes a wild battle): a lower-level user fails under a forced low roll and succeeds under a high one, through the rules seam. Its failure line is "But it failed!", not Roar's "It didn't affect ...!". Full-battle tests for the player's Teleport (flee, failed roll, trainer battle) and a wild foe's Teleport (it escapes; `CreatureFled` not `IsPlayer`); a Vitest case per flee line.
7. **Dependencies:** none; the `ForceFlee*` seams and the flee end of battle exist.

**Outcome (2026-11-17).** Teleport maps to `MoveEffect.Teleport` (`TeleportEffect`: the user flees under `ForceFleeSucceeds`; `ForceFleeFailsVsTrainer` and `ForceFleeSkipsAccuracy` reused; new `IBattleRules.TeleportFailureAnnouncement`, Gen 1 `Failed`). `BattleState.FledFromMove` replaces the `HasFled` setter; `CreatureFled.MoveName` is projected and the client's `fledMsg` words Teleport/Roar/Whirlwind per pokered (Mo's 2026-11-17 refinement of ruling B). `SkipsDamageCalculation` lost its blank-shape clause. The importer maps teleport and replaces "Has no effect."; `moves.db` re-imported (teleport row only). Format PASS, lint PASS, .NET 2495/2495, tsc and Vitest 391/391, E2E not run; `requirements-review` (3 doc/comment findings) and `pr-review` (3 comment trims, 1 doc word, one optional comment deletion) fixed inline as wording-only under `authority.md` rule 4; the null-name aside was judged no-action. Follow-up: none.

---

## §3.1 Bide stores on its own turn, not on each hit ✅ DONE (2026-11-16)

M, source-confirmed. Found 2026-11-15 in the group 1 design pass; design pass and DoR confirmed 2026-11-16 (rulings: model the shared `wDamage`; Bide only, Counter stays its own entry; S → M); greenlit the same day.

**Finding.** pokered adds `wDamage`, the last damage either side's move produced, on each of the Bide user's own turns (`CheckPlayerStatusConditions` `.BideCheck`, `engine/battle/core.asm:3482-3500`); ours added every hit as it landed (`AttackAction.AccumulateBideDamage`).

**DoR (confirmed 2026-11-16).**
1. **Acceptance:** Bide adds the battle's last computed damage on each of its own turns, store and release alike. A foe's `ResidualEffects1` move (Thunder Wave, Toxic, Leech Seed, Confuse Ray, Recover, Reflect, Light Screen, Substitute, Splash, Haze, Mist, Focus Energy, Conversion, Transform, Mimic, Whirlwind, Teleport) or a turn it can't move (sleep, freeze, full paralysis, flinch, recharge) counts the previous hit again; a multi-hit move counts one hit; a hit on the Bide user's Substitute counts; the foe's confusion self-hit counts; an item turn under Bide loses the hit before it. Plain hits, misses, Growl-type moves, fixed damage and residual damage stay as they are.
2. **Design:** a battle-wide `LastDamage` (pokered's shared `wDamage`, `Combat/LastDamage.cs`), owned by `Battle` and handed to `AttackAction` and the confusion self-hit. A move zeroes it as it starts unless its effect skips the damage calc; the damage calc, fixed damage, the self-hit and a hit on a Substitute (the computed damage, even when the sub breaks) write it; a miss zeroes it. `BideMechanic.OnCommit` adds it on every Bide turn before the count-down; the per-hit `AccumulateBideDamage` stays for the alt rule.
3. **Gen-variable surface:** `IBattleRules.BideAccumulation` (Gen 1: the last damage on its own turn; alt: each hit taken) and `IBattleRules.SkipsDamageCalculation(Attack)` (the `ResidualEffects1` set and Counter, read off the whole move).
4. **Gen 1 source:** pokered `engine/battle/core.asm`: `.BideCheck` `:3482-3500` and the enemy's `:5856-5880`; `GetDamageVarsFor*Attack` zero `wDamage` `:4031`, `:4144`; the `ResidualEffects1` skip `:3124` (`data/battle/residual_effects_1.asm`); a miss zeroes it `:5330`; multi-hit damage is computed once `:3252`; `HandleSelfConfusionDamage` `:3672-3700`; a broken Substitute keeps the computed damage `:4879`; the shared value `:4591`.
5. **Data vs runtime:** runtime only.
6. **Quirks the tests assert (full battles):** a foe's Splash, a recharging foe and a failed Counter count the hit again; a Growl stores 0; Double Kick counts one hit; a Substitute hit, a confusion self-hit and a Jump Kick crash are stored; a Metronome-called hit is stored; an item turn loses a hit; an alt-rule test stores each hit; a table pins the `SkipsDamageCalculation` set. A sleeping-foe test was waived (ruling 2026-11-16): it runs the same `CanAct` path as the recharging foe.
7. **Dependencies:** none.

**Outcome (2026-11-16).** Format PASS, lint PASS, .NET 2487/2487, tsc and Vitest 388/388, E2E not run; `requirements-review` (two passes) and `pr-review` findings decided by Mo and applied. `GENERATION_SEAMS.md` §2 and `GEN_DIFFERENCES.md` carry the rows. Follow-up filed: "Teleport flees a wild battle, as in Gen 1" (`SkipsDamageCalculation` matches Teleport by its blank shape until then).

---

## §3.1 A binder or a Bide user still gets the battle menu ✅ DONE (2026-11-16)

S–M, source-confirmed. Found 2026-11-14 in the trapped-switch design pass; DoR confirmed and greenlit 2026-11-15, corrected the same day (the switch hand-off dropped; Bide's storage model filed separately as "Bide stores on its own turn, not on each hit", since done; `ItemTurnCountsDownTrap` restored after `requirements-review` found the turn-end tick a turn late when the item lands on the last trap turn).

**Finding.** pokered checks `STORING_ENERGY | USING_TRAPPING_MOVE` only after `DisplayBattleMenu` (`core.asm:305-315`), so a binder or a Bide user can switch, use an item or run, and only move selection is skipped. Only Rage, recharge, thrash and charging skip the menu (`core.asm:293-304`). Ours bypassed the menu for every lock-in (`Battle.BuildPlayerActionAsync`) and `CanSwitchThisTurn` reported false for any lock-in. **Joined (ruling 2026-11-15):** ours showed the full menu on a Hyper Beam recharge turn (recharge is not a lock-in; `StatusResolver.RechargeStops`), so the player could switch or use an item during it; Gen 1 skips the menu.

**DoR (confirmed 2026-11-15).**
1. **Acceptance:** a Bide user or binder is offered the full menu, and FIGHT continues the locked move with no move list; Rage, recharge, Thrash/Petal Dance and a charging move skip the menu (recharge newly). A binder's item turn counts the trap down before the foe chooses, so the foe is held unless that was the last trap turn, when it moves at once; a Bide user's item turn doesn't count Bide down. A Bide user or binder that switches out ends its lock and frees the foe, as before. SWITCH is enabled exactly when the menu shows.
2. **Design:** one seam member says which states skip the menu; `BuildPlayerActionAsync` and `CanSwitchThisTurn` read it. FIGHT under Bide or binding returns the forced move (`TurnStarted.FightContinuesLock`). A binder's successful item turn runs the victim's `TickTurnCounters` before the foe's choice and skips it at turn end (`IBattleRules.ItemTurnCountsDownTrap`); the foe's "can't move" comes from `TrapStops`, and Bide counts down only in `OnCommit`, which an item turn never runs. The switch-out release stays in `BringInMember` (`ReplacementEndsTrap`) and `ResetBattleState`.
3. **Gen-variable surface:** `IBattleRules.SkipsBattleMenu`, `IBattleRules.ItemTurnCountsDownTrap`.
4. **Gen 1 source:** pokered `engine/battle/core.asm`: the menu skip `:293-304` and the Bide/trap check after the menu `:313-316`; `UseBagItem` `:2261-2268`; `SelectEnemyMove` `:2949-2955`; `ExecutePlayerMove` exits on the turn-used flag `:3085-3087`, before the Bide check `:3482-3500`; `SendOutMon` zeroes the side's battle status `:1744-1749` (five bytes from `wPlayerStatsToDouble` through `wPlayerBattleStatus3`, `ram/wram.asm:1279-1285`).
5. **Data vs runtime:** runtime only; the client already greys SWITCH from `canSwitch`.
6. **Quirks the tests assert (full battles):** a Bide user takes an item turn and releases one turn later; a binder uses a Potion mid-trap and the foe can't move, or on the last trap turn and the foe moves that turn; a Hyper Beam user gets no menu on its recharge turn and makes no move; FIGHT continues Wrap and Bide; a binder that switches out frees the foe; alt-rule tests flip both members (`BattleMenuUnderLockInTests`).
7. **Dependencies:** none.

**Outcome (2026-11-16).** Format PASS, lint PASS, .NET 2441/2441, tsc and Vitest 388/388, E2E not run; `requirements-review` MET; `pr-review` findings decided by Mo and applied. `GEN_DIFFERENCES.md` carries the Hyper Beam recharge-turn correction, the binder bullet and a not-modelled note on a called Hyper Beam's recharge-turn sort.

---

## §3.1 Reopen the bag after a failed item use ✅ DONE (2026-11-15)

S, client only. Found 2026-11-15 by `requirements-review` in the failed-item-use item; filed on the user's ruling, DoR confirmed and greenlit 2026-11-15.

**Finding.** In pokered a use that can't apply returns to the bag list (`UseBagItem` → `jp z, BagWasSelected`), so the player can pick another item or
back out. Ours re-emitted `TurnStarted` and the client reopened the whole action menu.

**DoR (confirmed 2026-11-15).**
1. **Acceptance:** after "It won't have any effect!" the bag list is open again, and backing out shows the action menu.
2. **Design:** the `ItemUseFailed` timeline step dispatches a new `ITEM_USE_FAILED` reducer action that sets `reopenBag`; `PLAYER_CHOSE` and `TURN_ENDED`
   clear it (under rules where a failed use spends the turn, the turn ends before the next prompt, so the bag does not reopen). While the phase is
   `choosing` and the flag is set, `BattleScreen` shows the bag view. No server or wire change. A refresh or reconnect at that moment shows the action menu
   (the reconnect cache holds only the latest `TurnStarted`); accepted.
3. **Gen-variable surface:** none; presentation, the turn rule is `FailedItemUseSpendsTurn`.
4. **Gen 1 source:** `UseBagItem` → `jp z, BagWasSelected` (`engine/battle/core.asm:2258-2259`).
5. **Data vs runtime:** client only.
6. **Quirk the tests assert (Vitest):** `ITEM_USE_FAILED` then `TURN_STARTED` keeps `reopenBag` set; `PLAYER_CHOSE` clears it; `TURN_ENDED` clears it; the
   `ItemUseFailed` timeline step dispatches the action (three cases in `battleReducer.test.ts`, one in `timeline.test.ts`). The view switch is wiring
   (E2E only).
7. **Dependencies:** the failed-item-use item (below).

**Outcome (2026-11-15).** tsc PASS, Vitest 387/387; not logic-heavy, so no reviews; E2E not run.

---

## §3.1 A failed item use spends no turn ✅ DONE (2026-11-15)

S–M, `Battle` turn flow, `IBattleRules.FailedItemUseSpendsTurn`. Found 2026-11-14 in the menu-item design pass; source-confirmed, design pass 2026-11-15.

**Finding.** In pokered an item that can't be used returns to the bag menu without taking the turn. Ours emitted `ItemUseFailed` from
`ItemAction.ExecuteAsync` and the enemy still attacked.

**DoR (confirmed 2026-11-15).**
1. **Acceptance:** an item whose use can't apply costs no turn: "It won't have any effect!" shows, the action menu reopens on the same turn, the foe
   neither chooses nor moves, nothing is consumed, and the next choice plays the turn normally.
2. **Design:** `ItemAction` exposes its refusal check (`effect is null || !bag.Has || !CanApply`) as `CanUse()`. In `Battle`'s turn loop the
   `TurnStarted` emit and `BuildPlayerActionAsync` sit in an inner loop: an `ItemAction` that can't be used, under rules where a failed use spends no
   turn, emits `ItemUseFailed` and goes round again. `TurnStarted` is re-emitted with the same turn number, so the client's existing `TURN_STARTED`
   reducer reopens the menu and the reconnect cache holds the live prompt; no client change. Nothing runs before the re-prompt, so the trap countdown,
   the trainer AI and the foe's selection never see the failed attempt. Under rules where it spends the turn, the old path is kept (`ExecuteAsync`
   refuses and the foe acts).
3. **Seam:** `IBattleRules.FailedItemUseSpendsTurn` (Gen 1 `false`; `TestAltProfile` true); `ItemUseFailed` reused. Gen 2 cell unverified.
4. **Gen 1 source:** pokered `engine/battle/core.asm` `UseBagItem`: after `UseItem`, a zero `wActionResultOrTookBattleTurn` takes `jp z, BagWasSelected`,
   and the trap countdown only follows a success. `engine/items/item_effects.asm`: `ItemUseNoEffect` → `ItemUseFailed` zeroes the flag: Potion-line at
   full HP, status cure with no matching status, Revive on a live mon, Ether or Elixir with nothing to restore. In-battle X items at +6 and a repeat
   Dire Hit or Guard Spec are consumed and take the turn (our Gen 1 `CanApply` already allows them), so they are unaffected.
5. **Data vs runtime:** runtime only. The failure line's exact pokered wording stays with the battle-text placement decision.
6. **Tests** (`ItemActionBattleTests`, full battles): `APotionAtFullHp_SpendsNoTurn_AndThePlayerChoosesAgain`,
   `AReviveOnALiveMember_SpendsNoTurn_AndThePlayerChoosesAgain`, `AnAntidoteWithNoMatchingStatus_SpendsNoTurn_AndThePlayerChoosesAgain`,
   `AnEtherOnAFullPpMove_SpendsNoTurn_AndThePlayerChoosesAgain`, `UnderRulesWhereAFailedItemSpendsTheTurn_TheFoeAttacksOnTheFailedTurn`.
7. **Dependencies:** none. The binder/Bide menu item, when built, inherits the rule that only a successful use counts down the trap.

**Review outcomes (2026-11-15).** Format PASS, lint PASS, test step green (.NET 2432/2432, tsc, Vitest); E2E not run, the client-flow risk accepted by the
user. `requirements-review`: 6 findings, all ruled by the user: the menu-vs-bag divergence (ours reopens the whole action menu, pokered the bag list) is
recorded in `GEN_DIFFERENCES` and filed as the live item "Reopen the bag after a failed item use"; the Ball and unregistered-effect split is deferred to
the Catch entry (DoR line 2); the Max Ether/Elixir PP-Up quirk is recorded in `GEN_DIFFERENCES` as not modelled (no PP Up in the game yet); the
Ether and Antidote no-turn tests were added. `pr-review`: PR-READY; its one recommended assertion (the enemy chooses once across the failed turn) was
added on the user's say.

---

## §3.1 A menu item takes effect before the enemy picks its move ✅ DONE (2026-11-15)

S, `Battle` turn flow, `IBattleRules.MenuActionResolvesBeforeFoeChoice`. Found 2026-11-14 by `requirements-review` in the switch-before-foe-choice item; source-confirmed.

**Finding.** In pokered the bag opens inside `DisplayBattleMenu` (`core.asm:2001`+) and `UseBagItem` calls `UseItem` there (`:2240`, `:2248`); the
loop then sees the turn taken (`wActionResultOrTookBattleTurn`, `:323-325`) and only then runs `SelectEnemyMove` (`:338-339`). So a Potion, Full Heal or
X-item has landed when the enemy and its AI choose. Ours queued the `ItemAction` and picked the enemy's move first.

**DoR (confirmed 2026-11-14).**
1. **Acceptance:** the enemy's move choice sees the player's state after the item.
2. **Design:** a player `ItemAction` executes before the enemy's `SelectMoveAsync` under the seam, as the switch does; `switchedFirst` became
   `menuActionFirst` over both action types, and the queue then holds only the enemy's attack. No RNG draw moves; a failed use still prints its line before
   the enemy acts. With the member false the item is queued and sorts by `ItemAction.ItemPriority`.
3. **Seam:** `SwitchResolvesBeforeFoeChoice` renamed `MenuActionResolvesBeforeFoeChoice`, covering switches and items (user ruling 2026-11-14, option a:
   one member for every turn-taking menu choice; it splits if pokecrystal differs). `TestAltProfile` stays false; the Gen 2 cell stays unverified.
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime only.
6. **Tests** (`ItemActionBattleTests`): `TheFoeChoosesItsMoveAfterTheItemLands`, `AQueuedItemLetsTheFoeChooseBeforeTheItemLands` (also pins that a queued
   item lands before the enemy's move), `TheTrainerAiCanPoisonAPlayerAnAntidoteJustCured` (seed-dependent; user accepted).
7. **Dependencies:** none.

**Review outcomes (2026-11-15).** Format PASS. Lint step waived by the user for this item (Rider MCP unavailable). Test step green (.NET, tsc, Vitest); E2E
not run. `requirements-review`: 4 discrepancies. The item-turn first-mover residual ordering was added to the residual-phase "Also covers" line (user: defer
there); the section 5.0.2 `ItemPriority` note was updated and the `ItemAction` summary cut to one line (fixed); a seam-split note was added to the
`GENERATION_SEAMS` row (user ruling); the AI test's seed-dependence was accepted (user). It also raised an untraced Counter/Mirror Move question, filed as
the live tier-D entry "An enemy Counter or Mirror Move on a switch or item turn" (user ruling). `pr-review`: PR-READY; a narration comment trimmed and the
`ItemPriority` doc reworded to "a queued item" (fixed); a queued-item ordering assertion added by user ruling, sabotage-verified. Also filed in the DoR pass
and since archived above: "A failed item use spends no turn".

---

## §3.1 The enemy picks its move against the creature the player is switching out ✅ DONE (2026-11-14)

S–M, `Battle` turn flow, `IBattleRules.SwitchResolvesBeforeFoeChoice`. Found 2026-11-14 in the trapped-switch design pass; read-confirmed.

**Finding.** pokered resolves the player's switch inside the menu, before `SelectEnemyMove` (`core.asm:305`, `:338-339`),
so the enemy's choice, and the trainer AI's type and status modifiers, see the switch-in. Ours selected the enemy's move
against the outgoing creature and only retargeted the built action after the `SwitchAction` ran (`AttackAction.Retarget`).

**DoR (confirmed 2026-11-14).**
1. **Acceptance:** the enemy's move choice sees the creature that will be on the field.
2. **Design:** under the seam, a `SwitchAction` from `BuildPlayerActionAsync` executes at once, before the enemy's
   `SelectMoveAsync`; the queue then holds only the enemy's attack, built against the new `PlayerCreature`. The foe's hold
   on the player moved into `Battle.BringInMember` beside the binder release (pokered `SendOutMon` clears both sides' trap
   flags, `wram.asm:1278-1284`), gated by `ReplacementEndsTrap`; `Battle.ReleaseFoesHoldOnPlayer` was deleted. Event and
   RNG order are unchanged.
3. **Seam:** new `IBattleRules.SwitchResolvesBeforeFoeChoice`: Gen 1 true; `TestAltProfile` false, keeping the
   queue-and-`Retarget` path. Gen 2 value left unverified against pokecrystal (user ruling).
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime only.
6. **Tests** (`BattleVoluntarySwitchTests`): `TheFoeChoosesItsMoveAgainstTheSwitchIn`,
   `AQueuedSwitchLetsTheFoeChooseAgainstTheOutgoingCreatureThenRepointsIt` (seam false),
   `TheTrainerAiPicksByTheSwitchInsTyping`; `VoluntarySwitch_RepointsASlowerEnemyMoveOntoTheIncomingCreature` renamed
   `VoluntarySwitch_ASlowerEnemyMoveLandsOnTheIncomingCreature`; the trapped-switch tests still pass.
7. **Dependencies:** none; subsumed the commit-time release of the trapped-switch item.

**Review outcomes (2026-11-14).** Format PASS. Lint step waived by the user for this item (Rider MCP unavailable). Test
step green (.NET, tsc, Vitest); E2E not run. `requirements-review`: 4 discrepancies. The `SelectEnemyMove` cite was
corrected to `core.asm:338-339` and the `SendOutMon` status-zeroing cite made explicit (fixed); the switch-turn
first-mover residual ordering was filed as an "Also covers (ruling 2026-11-14)" line on the end-of-turn residual entry
(user ruling: file, don't fix); items resolving before enemy selection was filed as the live §3.1 entry "A menu item
takes effect before the enemy picks its move" (user ruling); the Gen 2 value stays unverified (user ruling). `pr-review`:
PR-READY; two wording recommendations fixed (the `AttackAction.Retarget` doc cut to one line; the test rename above).

---

## §3.1 A trapped Pokémon can switch out in Gen 1 ✅ DONE (2026-11-14)

S–M, `Battle.CanSwitchTo` / `Battle.ReleaseFoesHoldOnPlayer`. Found 2026-11-13 in the missed-Wrap design pass; design pass 2026-11-14, source-confirmed.

**Finding.** pokered shows the battle menu to a trapped Pokémon and skips only move selection (`core.asm:305-322`); the
switch path has no trap check (`core.asm:2396-2437`). The player's send-out clears the enemy's trap flag (`SendOutMon`,
`core.asm:1755-1756`), and the enemy then picks its move freely, since `SelectEnemyMove` runs after the menu
(`core.asm:337`). Ours forbade the switch (`Battle.CanSwitchTo`), with a comment claiming Gen 1 does too. Our enemy also
picks its move before the switch runs, so a bound enemy would have been forced into its Wrap continuation against the
switch-in; freeing the trap only at send-out would turn that into a fresh Wrap, the pokered *enemy*-switch PP glitch on
the wrong side. Design pass findings: the binder's own send-out ends its lock (`RetreatMon` only prints,
`common_text.asm:167-169`, but `SendOutMon` zeroes `wPlayerStatsToDouble` through `wPlayerBattleStatus3`,
`wram.asm:1279-1285`); running while trapped is allowed (`TryRunningFromBattle`, `core.asm:1496`+) but our player has no
RUN choice; the PP-underflow glitch needs an enemy switch, which can't happen here (covered by the 2026-11-08 waiver,
revisit with enemy parties). Gen 2 blocks the switch (pokecrystal `TryPlayerSwitch`, `core.asm:5166-5176`;
`GEN_DIFFERENCES.md` Binding section).

**DoR (confirmed 2026-11-14).**
1. **Acceptance:** a trapped player can switch; the foe's trap ends, the foe chooses its move freely that turn, and the
   switch-in acts normally next turn.
2. **Design:** `CanSwitchTo` reads a new `IBattleRules.TrapBlocksSwitch` (Gen 1 false, Gen 2 true). When the player
   commits a switch, the foe's hold on the outgoing creature is released before the enemy picks its move
   (`Battle.ReleaseFoesHoldOnPlayer`), gated by the existing `ReplacementEndsTrap`, whose doc widens to "a send-out
   ends a trap on either side".
3. **Seam:** those two members; `TestAltProfile` flips `TrapBlocksSwitch`.
4. **Gen 1 source:** the cites above.
5. **Data vs runtime:** runtime only; the client already greys SWITCH from the server's `canSwitch`, so the SWITCH
   button is now enabled while trapped; only the `timeline.ts` / `BattleScreen.tsx` comments changed.
6. **Tests:** `VoluntarySwitch_WhileTrappedByABind_IsRefused` became "goes through and frees the switcher", with the
   enemy scripted Wrap then Tackle, so turn 2 shows Tackle into Bench and no `BindingContinues`;
   `CanSwitch_IsFalse_WhileTrappedByABind` flipped to true; new: the switch-in is never `BindingBlocked`; new:
   `TheRulesCanBlockATrappedSwitch` under the double keeps the old refusal; a forced-faint-switch test added after
   review.
7. **Dependencies:** none. The "enemy picks its move against the outgoing creature" entry (live) would later subsume
   the commit-time release.

**Review outcomes (2026-11-14).** `requirements-review`: wording fixed; a forced-faint-switch test added; a
Substitute-remnant test and a last-turn test waived by the user. `pr-review`: CHANGES-REQUESTED on comment budget only,
fixed (test comments cut to one line, a class-summary line shortened, a `BattleScreen.tsx` comment rewrapped). Advisory:
no profile pairs `TrapBlocksSwitch` false with `ReplacementEndsTrap` false, so that branch is unexercised; no test
warranted. Test step: 2421 .NET, tsc, 383 Vitest; E2E not run.

---

## §3.1 Binding continuation turns follow Gen 1 ✅ DONE (2026-11-13)

M, central `AttackAction` and `BindingMechanic`. Found 2026-11-13 in the missed-Wrap design pass (source-confirmed).

**Finding.** On every turn after the first, pokered prints "<user>'s attack continues!" and skips damage calculation,
`MoveHitTest` and PP (`core.asm:3554-3566`, enemy `:5929-5938`): the turn always lands and deals the last damage
again. Ours re-ran the whole pipeline: it announced "used Wrap", rolled accuracy (so it could miss) and re-rolled crit
and damage. Separately, a 0x matchup marks the move missed without clearing the lock (`core.asm:5171-5176`), so Wrap
or Bind on a Ghost whose accuracy roll passes still locks both sides in, dealing 0; ours printed "no effect" and
started no trap.

**DoR (as filed, audited 2026-11-13).**
1. **Intent / acceptance:**
   - A continuation turn prints "<user>'s attack continues!" in place of "used <move>", with no accuracy, crit,
     damage or type roll and no PP spent. It deals exactly the first strike's damage (a crit's included) through
     `DealDamageToTarget`, so a Substitute soaks it, and after the decoy breaks the next turn hits the foe for the
     same amount.
   - An immune first strike (Wrap or Bind on a Ghost) prints "It doesn't affect <foe>!". If its accuracy roll
     passed, the lock starts with stored damage 0: the user is locked for the rolled turns, the foe can't move, and
     each continuation deals 0. If the roll failed, it is a plain miss.
   - *(Added 2026-11-13, user ruling: keep the Fire Spin case in scope.)* Any damaging, type-adjusted move (Standard,
     Drain, Self-Destruct) whose damage after the type multiplier is 0 against a non-immune target misses: the
     accuracy roll is still drawn, the ordinary miss line prints (not "It doesn't affect"; the original draft was
     wrong), no damage, no effects, and the miss side effects apply. Fixed-damage categories are unaffected. A binding
     move whose roll passed still locks for 0 damage (Fire Spin into Rock/Water).
2. **Design:** the binder gets a transient `BindingDamage`, cleared in `ResetBattleState` and listed in
   `STATE_MODEL.md`; `BindingEffect` stores the computed damage when the lock starts, not capped by a Substitute's HP.
   `BindingMechanic.OnCommit` on a continuation emits a new `BindingContinues` and returns `ProceedUnannounced`;
   `OnRelease` returns the stored damage through the unleash path Bide uses. `Connects`' immune branch and a new
   type-zeroed flag (checked after the accuracy roll) call one shared lock-start helper for a binding move whose roll
   passed. `BindingContinues` gets the four-place wiring.
3. **Gen-variable surface:** three `IBattleRules` members, all true for Gen 1: `BindingContinuationReplaysDamage`,
   `TypeReducedZeroDamageMisses`, `BindingLockSurvivesTypeMiss`.
4. **Gen 1 source:** `core.asm:3554-3566`, `:5929-5938`, `:5171-5176`, `:5328-5345`, `:4879-4880` (a broken Substitute
   leaves the stored damage whole), `effects.asm:1081-1104`, `PrintMoveFailureText`, `data/text/text_2.asm:1061-1069`.
5. **Data vs runtime:** runtime only.
6. **Quirks asserted (full battle):** continuations land after an always-miss double is installed, each deals the first
   hit's damage (a crit's repeated), `BindingContinues` not `MoveUsed`, PP spent once; Wrap on a Ghost with the roll
   passing locks both sides for 0; with the roll failing, no lock; a Substitute takes the stored damage and the next
   hit after a break lands on the foe for the same amount; a weak Fire move into Rock/Water misses with the miss line;
   Fire Spin there locks with 0-damage continuations; a single resist still lands.
7. **Dependencies:** none. Same commit fixed `GEN_DIFFERENCES.md` (Gen 1 binding has no 1/16 chip), added
   `GENERATION_SEAMS.md` §2 rows, and deleted the stale comments.

**Done.** New `BindingContinues` event (engine, `SignalRBattleEventEmitter`, `ConsoleBattleEventEmitter`, `timeline.ts`).
`BattleState.BindingDamage`. A continuation replays the stored damage through `ReplayHit` and the normal damage path:
a Substitute soaks it, a break leaves the stored amount whole, Rage builds, Counter can answer. A Ghost whose accuracy
roll passes is locked for 0 per turn; a failed roll locks no one. New damage-core rule: a non-immune hit the type
multiplier rounds to 0 is a miss (ordinary miss line, accuracy still rolled, miss side effects apply), while a binding
move still locks for 0. Docs: `GEN_DIFFERENCES.md` (Binding rewritten, the false 1/16 chip line removed, *Type-reduced
zero damage*, the "took 0 damage" display and the Rage/Counter note), `GENERATION_SEAMS.md` §2, `STATE_MODEL.md`.

**User rulings.** Kept the Fire Spin rounds-to-0 case in scope. `requirements-review`: #1 the
`TypeReducedZeroDamageMisses` false branch documented as a "no rule" stub; #2 the 0-damage "took 0 damage!" display
accepted and documented; #3 citation fixed; #4 counts fixed; #5 the trap-duration draw timing filed under *Damage/accuracy
core*; #6 a first-strike Substitute-break test added. `pr-review`: the comment-budget blocker fixed (comment-only), and
all recommended fixes applied (dead writes removed from `ReplayHit`, an accuracy-first type-zero test, uncapped
stored-damage assertions, `BindingEffect.Start`'s `moveName` parameter dropped, `LockInResult.UnleashDamage` renamed
`Damage`, an exact Dev Mode range on a replayed hit); no `pr-review` re-run, by the user's ruling.

---

## §3.1 A missed Wrap leaves its user free ✅ DONE (2026-11-13)

S, test-only. Replaced the disproved 2026-11-09 entry "A missed Wrap doesn't lock the user in"; the 2026-11-13 design
pass found that premise wrong (source-confirmed).

**Finding.** pokered sets `USING_TRAPPING_MOVE` before the hit test (`effects.asm:1090-1094`), but every miss route in
`MoveHitTest` ends at `.moveMissed`, which clears it again (`core.asm:5328-5345`). Only the cleared recharge survives a
miss (`effects.asm:1092-1093`), which the engine already did (`AttackAction.cs` ~209). The engine matched Gen 1; no
test pinned it.

**DoR (as filed).**
- **1. Acceptance:** a binding move that misses (failed accuracy roll, or a foe that is flying or underground) starts
  no lock: the user chooses freely next turn, the foe acts, and the foe's pending recharge is still cleared.
- **2. Design:** none; the engine is correct, this only pins it.
- **3. Seam:** none new.
- **4. Gen 1 source:** the cites above.
- **5. Data vs runtime:** runtime only.
- **6. Quirk asserted:** after a missed Wrap there is no `BindingStarted`, the foe uses a move next turn, the binder's
  next move is its own scripted choice, and a recharging foe's recharge is cleared.
- **7. Dependencies:** none. Test-only, so G3 did not apply.

**Done.** Two full-battle facts in `BindingInteractionTests`: `AWrapThatFailsItsAccuracyRollTrapsNoOneAndLeavesItsUserFree`
(`NeverHitRules`, faster binder, foe uses Swift) and `AWrapThatMissesAnUndergroundFoeTrapsNoOneAndLeavesItsUserFree`
(faster foe uses Dig, the Wrap is dodged with no roll). Both assert no `BindingStarted`, no `BindingBlocked`, the foe
uses its move, and the binder's first two moves are Wrap then its own scripted Tackle. The recharge-clear half was
already pinned by `PreMoveCheckContractTests.ATrapMoveThatMissesStillClearsTheRecharge`. Verified by sabotage
(injecting a trap on a missed binding move failed both new tests), then reverted.

---

## §3.1 A Rage that misses or breaks a Substitute no longer starts raging ✅ DONE (2026-11-11)

S–M; found 2026-11-10 by `requirements-review` (during the Substitute-break item); lines confirmed by the user and
greenlit 2026-11-10.

**Problem.** pokered starts Rage in `RageEffect` after the damage; ours set `IsRaging` in `RageMechanic.OnRelease`,
before the hit test. No earlier ruling covered this: the archive's Rage rulings are "Rage blocks switching" and
"Attack rises once per hit received".

**DoR (as filed).**
- **1. Acceptance:** a Rage that misses, hits a type-immune foe, or breaks a Substitute doesn't lock the user in; one
  that connects does, and a later Rage that misses keeps the lock.
- **2. Design:** the lock moves out of `RageMechanic.OnRelease` into a post-damage lock-in hook that `AttackAction`
  calls at the `BreakCancels`-guarded point after `TryApplyMoveEffect`; a miss or immunity never reaches it and a
  break fails its guard. `RageMove` is still recorded on the first turn only.
- **3. Seam:** a new `IBattleRules` member for whether Rage starts before the hit test or after damage (Gen 1: after
  damage); `MoveEffect.Rage` joins Gen 1's `SubstituteBreakCancels` set, so the break case needs no new member.
- **4. Gen 1 source:** `RageEffect` (`effects.asm`) is the only setter of `USING_RAGE`, run from the
  `AlwaysHappenSideEffects` dispatch after damage. On a miss `ExecutePlayerMove` calls `PrintMoveFailureText` (no Rage
  case; only Jump Kick) then `jp ExecutePlayerMoveDone`, skipping the dispatch; type immunity takes the same miss path
  ("doesn't affect"). A break zeroes the effect byte (`AttackSubstitute .nullifyEffect`). Once raging, `.RageCheck`
  zeroes the effect and the bit stays set, so a later miss changes nothing.
- **5. Data vs runtime:** runtime only.
- **6. Quirks to assert** (full battles, `RageContractTests`): a forced-miss Rage on turn 1 leaves the user free on turn
  2; Rage into a Ghost type prints "doesn't affect" and doesn't lock in; a Rage that breaks a Substitute doesn't lock
  in; a Rage that connects locks in and a later missed Rage keeps the lock; a `TestAltProfile` override of the new
  member restores lock-before-hit.
- **7. Dependencies:** none; reads `AttackAction._brokeSubstitute` (see "Breaking a Substitute cancels the attacker's
  post-damage effects" below).

**Outcome.** `IBattleRules.RageStartsBeforeHitTest` (Gen 1 false), `MoveEffect.Rage` added to Gen 1's
`SubstituteBreakCancels`, new `ILockInMechanic.OnConnect` hook called by `AttackAction` after the post-damage effects.
A Rage copied by Mirror Move follows the same rule. Design docs: `GENERATION_SEAMS.md` §2 (Rage and
SubstituteBreakCancels rows), `GEN_DIFFERENCES.md` (Rage).

**Review history.** `requirements-review` raised five test-coverage items. Fixed by the user: #1 (a Mirror Move-copied
Rage that misses) and #3 (Rage into a Substitute that holds). Waived by the user: #2 (a first Rage hit that KOs:
unchanged behaviour), #4 (Rage into a Fly/Dig target: same early return as a miss) and #5 (the alt profile proves only
the immunity case; its rules can't force a miss). `pr-review`: PR-READY; three wording fixes applied (OnRelease summary,
BattleState IsRaging comment, HitScriptRules comment). Advisory left: the `GENERATION_SEAMS.md` Rage row's Gen 2 column
("reworked in Gen 2 (unverified)") is pre-existing and matters only when Gen 2 Rage is designed. Gates: format PASS,
lint PASS, `.\test.ps1 -Dotnet` 2403/2403 passed, E2E not run.

---

## §3.1 Breaking a Substitute cancels the attacker's post-damage effects ✅ DONE (2026-11-10)

M; found 2026-11-03 (move description audit) as "Hyper Beam recharges after breaking a Substitute"; widened by Mo's
2026-11-10 ruling, scope (a); greenlit 2026-11-10.

**Problem.** pokered's `AttackSubstitute` zeroes the attacker's move effect at `.nullifyEffect`
(`engine/battle/core.asm:4899`), and every effect after the damage dispatches off that byte (`core.asm:3232-3237`,
`.executeOtherEffects` at `:3258`). So a break cancels Hyper Beam's recharge, Explosion's self-faint, recoil, the drain
heal and Pay Day (`ExplodeEffect`, `DrainHPEffect`, `RecoilEffect`, `PayDayEffect` in `engine/battle/effects.asm`;
`data/battle/always_happen_effects.asm`). Effects pokered runs before the damage (Wrap's trap, Thrash) are untouched.
Ours cancelled none: recharge, the Explosion faint, the drain heal, recoil, Pay Day.

**Rulings 2026-11-10.** After `requirements-review`: multi-hit folded in (`TwoToFiveAttacksEffect` sets the repeat bit
after the first strike, `effects.asm:936-938`); the design change below approved; self-targeted secondaries left ungated
and documented. After `pr-review`: the inline first-strike check in the multi-hit loop (`i == 0`) waived as off the
seam, because the seam already decides whether a break cancels the repeat.

**DoR (as filed).**
- **1. Acceptance:** a hit that breaks a Substitute doesn't make Hyper Beam recharge, doesn't faint an Explosion or
  Self-Destruct user, deals no recoil (Struggle's included), heals no drain and scatters no Pay Day coins; a hit the
  decoy survives still does all five. A multi-hit move whose first strike breaks the decoy stops there with no
  "Hit N times" line; a later break changes nothing. Wrap that breaks a Substitute still traps.
- **2. Design (as approved 2026-11-10):** `DealDamageToTarget` records that this attack broke a decoy
  (`_brokeSubstitute`). `AttackAction.BreakCancels(effect, category)` asks the seam at each site: the recharge, the
  self-faint, the drain heal, Struggle's recoil, the multi-hit loop after the first strike, and the call to
  `TryApplyMoveEffect` (which covers `RecoilEffect` and `PayDayEffect`). Per effect, not a blanket gate: Binding is not
  listed, so Wrap still traps although our `BindingEffect` runs after the damage.
- **3. Gen-variable surface:** one `IBattleRules` member, `bool SubstituteBreakCancels(MoveEffect effect,
  DamageCategory category)`. Gen 1 returns true for Recharge, Recoil, PayDay, MultiHit, the Drain category and the
  SelfDestruct category. Gen 2 differs (see `GENERATION_SEAMS.md` §2); documented there and in `GEN_DIFFERENCES.md`.
- **4. Gen 1 source:** the `core.asm` and `effects.asm` cites above. Gen 2 (pokecrystal) cites are in
  `GENERATION_SEAMS.md` §2 (`DoSubstituteDamage`, `engine/battle/effect_commands.asm:3540-3556`).
- **5. Data vs runtime:** runtime only.
- **6. Quirk to test:** `SubstituteContractTests`. For each of the five effects, the decoy breaks (effect cancelled)
  and the decoy survives (effect applies); Explosion breaking a decoy leaves the user at its HP; Struggle both ways;
  a multi-hit first-strike break stops at one strike and a later break keeps striking; Wrap still traps.
- **7. Dependencies:** none.

**Outcome.** `IBattleRules.SubstituteBreakCancels` (Gen 1 in `Gen1BattleRules`), `AttackAction._brokeSubstitute` and
`AttackAction.BreakCancels`. Left open and filed separately: a Rage that misses or breaks a Substitute still starts
raging (done 2026-11-11, see the entry above).

---

## §3.1 Fly and Dig put the user out of reach ✅ DONE (2026-11-09)

M; found 2026-11-03 (move description audit); design pass shown, four rulings and greenlight from Mo 2026-11-09.

**Problem.** pokered sets `INVULNERABLE` on a Fly or Dig charge turn and `MoveHitTest` misses against it
(`core.asm:5259-5261`). Only Swift, which returns first (`:5247-5250`), and Bide's release, which skips the test
(`:3528`), get through. Ours set `IsTwoTurnCharging`, but nothing in the hit check read it, so a Pokémon on a Fly or Dig
charge turn could be hit. An older note (the "stayed in §3.1" line in the roll-order record) named the gap, but no entry
survived.

**Outcome.** `BattleState.SemiInvulnerability` (`None`, `Flying`, `Underground`; new `SemiInvulnerability.cs`).
`TwoTurnMechanic.OnCommit` sets it on a charge turn when `IBattleRules.ChargeGrantsSemiInvulnerability` says so (Fly and
Dig only, keyed on the move, no importer flag) and clears it on any charge move's release. `AttackAction.Connects` asks
`HitOnSemiInvulnerable` (`SemiInvulnerableHit { Lands, Misses, Fails }`) when the target is out of reach, after Swift's
return and before the X Accuracy check. A move that runs the hit test (`Gen1BattleRules.RunsHitTest`) misses with no
accuracy draw and prints its usual miss line; X Accuracy and Struggle miss too. Swift, Bide's release, Roar, Whirlwind,
Transform, Haze and self-targeting moves land (no hit test; `transform.asm:5-20`'s check is bugged); Mimic
(`effects.asm:1221`, `:1245`, `:1272`) and Conversion (`conversion.asm:14`) print "But it failed!". Solar Beam's charge
turn stays hittable. A confusion self-hit clears the state (`core.asm:3432`); Haze does not. Runtime only; no data change.

**Seam.** `IBattleRules.ChargeGrantsSemiInvulnerability`, `HitOnSemiInvulnerable`, `LostTurnEndsSemiInvulnerability`
(`StatusResolver.CanAct`). Three values because Gen 2 lets Gust, Whirlwind and Thunder hit a flying foe and Earthquake,
Fissure and Magnitude one underground (pokecrystal `effect_commands.asm` `.FlyDigMoves`). `TestAltProfile` and
`DelegatingBattleRules` carry the contrast arm.

**Gen 1 source.** Set for Fly (by effect) and Dig (by move number), `effects.asm:1010-1020`; cleared on release
(`core.asm:3116`, `:5500`) and by a confusion self-hit (`:3432`).

**Ruling 1, the glitch is replicated.** Full paralysis (`core.asm:3463`) and "is disabled!" (`:3650-3660`) clear only the
charging bit, so the Pokémon stays out of reach until it next completes a charge move or leaves the field. Only full
paralysis is a real route; the "is disabled!" route exists in rule form only (`LostTurnEndsSemiInvulnerability`), since
it can't occur in a real battle. Also faithful: the player's send-out clears only `USING_TRAPPING_MOVE` on the enemy
(`core.asm:1755-1756`), so an enemy stays out of reach through the player's faint-switch.

**Rulings 2 and 3.** Which state a charge move grants, which moves get through and which lost turns clear the state are
`IBattleRules` members. **Ruling 4.** Roar, Whirlwind, Transform, Mimic and Conversion side cases are in scope.

**`requirements-review` outcomes (Mo, 2026-11-09).**
1. A missed Disable prints "But it failed!" (`effects.asm:1366-1367`) through `PrimaryEffectFailureAnnouncement`: FIXED.
2. A Leech Seed theory row that pinned the wrong line: DROPPED.
3. Transform's one-sided bugged check: replication WAIVED, docs corrected. Revisit when a generation with a different
   Transform check is built.
4. A primary stat-down's Mist check runs before the out-of-reach check (pokered order differs): WAIVED. Revisit when a
   generation with a different Mist line is built.
5. "A missed Wrap doesn't lock the user in": FILED as a new §3.1 entry (`TODO.md`).
6. Docs now say the "is disabled!" route can't occur in a real battle.
7. `PRODUCT_SPEC.md` coverage added.

**`pr-review`.** PR-READY, 0 changes requested. Seven tests added for its recommendations and advisories (type-immune
flyer, OHKO on a digger, Self-Destruct, Jump Kick crash, Thrash miss, a failing rampage's lock end, accuracy-first
order). An advisory became a note on the `TODO.md` entry "Other `ResidualEffects1` moves may roll accuracy": the accuracy
roll should read `RunsHitTest` too.

**Tests.** `TwoTurnMoveContractTests` (the contract), `DisableContractTests` (missed Disable line, two cases).

**Filed as entries (2026-11-10).** The three open points are now in `TODO.md`: §3.1 "Enemy AI ignores a foe that is out
of reach" (Mo's product call), §3.1 "Disable matches move instances, not move ids", §4.5 "A Fly or Dig user's sprite
stays on screen".

---

## §3.1 Snapping out of confusion prints only "confused no more!" ✅ DONE (2026-11-09)

S; found 2026-11-08 in the pre-move checks item; confirmed Ready and greenlit 2026-11-09.

**Problem.** pokered decrements the confusion counter first and prints only `ConfusedNoMoreText` when it reaches 0
(`core.asm:3412-3419` player, `:5752-5759` enemy). `StatusResolver.ConfusionStops` emitted `ConfusionMessage` before the
decrement, so the last turn printed both "is confused!" and the snap-out line.

**Outcome.** `ConfusionStops` decrements first. On the turn the counter reaches 0 it emits only `ConfusionCleared` (no
`ConfusionMessage`, no self-hit roll) and the Pokémon goes on to the later checks and acts. Otherwise `ConfusionMessage`
and the self-hit roll run as before. No new event. Runtime only; no data change.

**Seam.** `IBattleRules.ConfusionEndTurnPrintsConfusedLine`: Gen 1 false; `TestAltProfile` true (pokecrystal
`engine/battle/effect_commands.asm:242-252` matches Gen 1, so the true arm is a test-only contrast).

**Ruling (Mo, 2026-11-09, on a `requirements-review` finding).** The `ConfusionCleared` line reads "<name>'s confused no
more!" (`_ConfusedNoMoreText`, pokered `data/text/text_2.asm:1041-1043`) in the client timeline (`timeline.ts`) and the
console emitter; it used to read "snapped out of confusion!".

**Tests.** New theory `PreMoveCheckContractTests.TheTurnConfusionEndsPrintsIsConfusedOnlyWhenTheSeamSaysSo`: with a
scripted counter of 2, "is confused!" prints once, then "confused no more!" alone on the ending turn; with the member
overridden to true, both lines print. Two `RampageContractTests` "is confused!" line counts re-pinned (2 to 1, 3 to 2);
`timeline.test.ts` wording; `DelegatingBattleRules` delegate.

**Note.** `pr-review` advisory: `TestAltProfile`'s `true` is never exercised through an ending turn; the theory's own
rules class pins that arm.

---

## §3.1 Pre-move checks follow Gen 1 ✅ DONE (2026-11-09)

M+; merged 2026-11-08 from four entries (§7.6 V8 and V15): the `CanAct` status order, a replacement frees the trapped
foe, the Disable countdown, and "Sleep moves always land on a recharging foe". Design ruled 2026-11-08.

**Problem.** Ours ran the pre-move checks in its own order, left recharge in `AttackAction` and ticked the Disable
countdown at the end of every turn, so a recharge cost two turns, the lock ended early, full paralysis and a confusion
self-hit left Bide, Thrash, charging and trapping standing, and a replaced binder kept its victim held.

**Outcome.** `StatusResolver.CanAct` walks `PreMoveCheckOrder`: sleep (ticks, and always costs the turn), freeze, held
by the foe's trap, flinch, recharge, the Disable countdown, confusion, using a move disabled this turn ("X's MOVE is
disabled!", new `MoveIsDisabled` event), paralysis. It took recharge over from `AttackAction` and the Disable countdown
from `TickTurnCounters`. A roll of N keeps a move disabled for N of the creature's own move attempts; sleep, flinch,
recharge, switch and item turns don't count down, and the attempt that reaches 0 lets the move through. Full paralysis
(a roll below 63 of 256) and a confusion self-hit cancel Bide, rampage, charging and any trap the user holds, with no
Thrash confusion, and free a bound foe. Being stopped by "is disabled!" ends a charge but not a rampage. Sleep, freeze,
flinch and a trap clear a pending recharge (flinch and freeze only if they land, a new trap before its hit test so
even on a miss). A sleep move on a recharging foe skips its status and accuracy checks and always lands, even over a
status or through a Substitute. A sleep or frozen turn, the wake turn included, erases the last move, so Mirror Move
fails against it. `Battle.BringInMember` ends a replaced binder's trap. `HazeSuppressedStatus` keeps its place ahead
of the list. The binding-trap countdown stays at end of turn (`TickTurnCounters`): checked against pokered it matches
in every reachable case once the cancel is in. Runtime only; no data change.

**Seam.** Eight `IBattleRules` members: `PreMoveCheckOrder` (Gen 2: recharge first, no held check),
`PreMoveCheckCancelsLockIn(check)` (Gen 1 paralysis and confusion; Gen 2 every lost turn),
`DisabledMoveBlockEndsCharge` (Gen 1 true), `InflictionClearsRecharge(kind)` (Gen 1 sleep, freeze, flinch, trap; Gen 2
freeze and flinch only), `SleepMoveIgnoresChecksOnRechargingTarget` (Gen 1 true), `SleepOrFreezeTurnForgetsLastMove`
(Gen 1 true), `RollsFullParalysis` (63 of 256 in both; replaced the earlier `FullParalysisThreshold`) and
`ReplacementEndsTrap` (both true).

**Rulings (Mo).**
- A sleep or frozen turn erasing the Mirror Move last move: fixed here.
- Full paralysis is 63/256: fixed here.
- The binding countdown staying outside the seam and the player-only `ReplacementEndsTrap` (enemies have no
  replacement path): waived 2026-11-08, "revisit when enemy parties or Gen 2 arrive"; recorded in
  `GENERATION_SEAMS.md` (row *Pre-move checks*).
- `DisabledMoveBlockEndsCharge` kept as a seam member.
- On `pr-review`'s finding the paralysis roll's whole scale (the 256 and the 63) moved behind `RollsFullParalysis`.

**Gen 1 source.** pokered `engine/battle/core.asm` `CheckPlayerStatusConditions` (`:3328`),
`.MonHurtItselfOrFullyParalysed`, `CheckEnemyStatusConditions` (`:5677`), `SendOutMon` (`:1744-1756`),
`CheckNumAttacksLeft` (`:683`); `engine/battle/effects.asm` `SleepEffect`, `.freeze1`, `FlinchSideEffect`,
`TrappingEffect`, `ClearHyperBeam` (`:1181-1191`). pokecrystal `engine/battle/effect_commands.asm` `CheckTurn`,
`CantMove`, `EndRechargeOpp`; `engine/battle/core.asm` `NewEnemyMonStatus`. Full cites in the V8 and V15 records.

**Tests.** `PreMoveCheckContractTests` (new) plus changes to the recharge, Disable and voluntary-switch tests:
Thrash cancelled by full paralysis leaves the user unconfused; a bound creature's sleep still ticks; sleep, flinch,
recharge, switch and item turns don't count Disable down; a missed trap move still clears recharge; the bind ends on
the send-out, not on its counter; a sleep move on a recharging target draws no accuracy roll. The tests that drove
recharge through `AttackAction` directly and those pinning the old Disable tick changed.

**Left open (own entries in `TODO.md`).** "Snapping out of confusion prints 'is confused!' first" (found here);
the note on "Fly and Dig don't dodge anything" (a confusion self-hit clears the invulnerable bit, full paralysis
doesn't).

---

## §3.1 Status and stat-down moves check before the hit test ✅ DONE (2026-11-08)

M; merged 2026-11-08 from four entries: Mist + thaw (§7.6 V10), Substitute stops a primary stat-down before accuracy,
Substitute lets sleep/paralysis through (`requirements-review` 2026-10-28 and 2026-11-06, V15), and status-move checks
ahead of the hit test. Design ruled 2026-11-08.

**Problem.** For a move that deals no damage, Gen 1 runs its blocked and already-statused checks before the accuracy
roll, so a blocked or statused target draws no accuracy roll. Sleep and paralysis moves pass a Substitute; a poison
move on one, a statused target or a Poison-type prints "It didn't affect"; Thunder Wave on a statused Ground-type
prints "didn't affect", and on an unstatused one "doesn't affect". Confusion and stat-down moves blocked by a
Substitute print "But it failed!". Mist stops only a primary stat-down move, after the Substitute check and past X
Accuracy, and leaves a secondary drop alone. A Fire hit doesn't thaw a frozen target behind a Substitute. Ours rolled
accuracy first and applied the Mist, Substitute and same-type checks later or with the wrong scope.

**Rulings (Mo, 2026-11-08).** Merge into one item. A blocked or missed stat-down or confusion move prints "But it
failed!". Sleep on a recharging foe gets its own entry ("Sleep moves always land on a recharging foe", still open).
Glare paralyzes a Normal-type, fixed here (`paralyze.asm` has no same-type check); the secondary same-type rule stays
open as "Same-type secondary status immunity".

**Outcome.** A pre-hit step in `AttackAction` (`StatusMoveStopsBeforeHitTest`, `StatDownStopsBeforeHitTest`), running
after the immunity is computed and before it is announced; the stat-down half follows the AI's 25% roll. The later
checks stay for secondary effects and for rules where the step is off. Seven `IBattleRules` members:
`PrimaryEffectChecksPrecedeHitTest` (Gen 1 true, Gen 2 false: `checkhit` comes first in every script),
`PureStatusMoveCanAffect` (Gen 1 only the poison check; the same-type rule in `CanReceiveStatus` stays for
secondaries), `SubstituteStopsPureStatusMove(move)` (Gen 1 not for sleep or paralysis; Gen 2 all),
`MistStopsStatDrop(isSecondary)` (Gen 1 primary only; Gen 2 both), `MistBlockAnnouncement` (Gen 1 "But it failed!";
Gen 2 `StatDropBlocked`, "protected by the mist"), `SubstituteStopsThaw` (both true) and
`PrimaryEffectFailureAnnouncement` (Gen 1 "But it failed!"). `StatDropBlocked` stays as the alternate Mist line.
`StatusMoveEvaluator` follows the same pure-versus-secondary split as the engine. Runtime only; no data change.

**Gen 1 source.** pokered `engine/battle/effects.asm` `SleepEffect`, `PoisonEffect`, `FreezeBurnParalyzeEffect`,
`StatModifierDownEffect`, `MoveMissed`, `ConfusionEffect`, `ConfusionEffectFailed`, `ConditionalPrintButItFailed`,
`CheckTargetSubstitute`; `engine/battle/move_effects/paralyze.asm`; `engine/battle/core.asm:5266-5307` (Mist inside
`MoveHitTest`, before X Accuracy). pokecrystal `data/moves/effects.asm` `DoSleep`, `DoPoison`, `DoParalyze`,
`DoConfuse`, `AttackDown`; `engine/battle/effect_commands.asm` `BattleCommand_SleepTarget`, `BattleCommand_Poison`,
`BattleCommand_Paralyze`, `BattleCommand_Confuse`, `BattleCommand_StatDown`, `CheckMist`, `BattleCommand_BurnTarget`.

**Tests.** Thunder Wave lands through a Substitute but Toxic doesn't; Thunder Wave on a paralyzed Ground-type says
"didn't affect" with no accuracy roll; Mist doesn't stop Aurora Beam's drop; a statused target draws no accuracy roll.
Eight existing tests changed, each pinning behaviour Mo ruled on (`ShieldsTheUserFromTheFoesStatus`, the Mist test, the
X Accuracy Mist test among them); `TheRoll_PrecedesTheSubstituteCheck` now proves the order by counting draws.

**Reviews.**
- `requirements-review`: confirmed every family against pokered, no code discrepancy; doc findings fixed; added
  roll-count cases for sleep and paralysis on a statused target and Toxic on a Poison-type.
- `pr-review` (CHANGES-REQUESTED, all taken on Mo's ruling): the AI evaluator carried the old type rule; gate-off tests
  added; the two new Substitute checks now ask the seam; removed an unused `immune` parameter.
- `requirements-review` and `pr-review` were not re-run after their fixes, by Mo's process.

**Left as is.** Advisory: with the step off, a Substitute-blocked poison, confusion or stat-down move ends silently (a
Gen 2 sprint decision). E2E did not run.

---

## §3.1 Crit, effectiveness and one-hit KO lines follow Gen 1 ✅ DONE (2026-11-08)

M; found 2026-11-08 (filed as "A hit on a Substitute loses its crit and effectiveness lines", widened by Mo's rulings);
design ruled 2026-11-08.

**Problem.** In Gen 1 a hit soaked by a Substitute still prints "Critical hit!" and the effectiveness line after the
Substitute lines (`core.asm:3227-3229`, `:5627-5629`: `PrintCriticalOHKOText` and `DisplayEffectiveness` run after
`ApplyAttack…Pokemon` returns from `AttackSubstitute`). Ours appended both to the `DamageDealt` line (`timeline.ts`),
and a soaked hit returned from `AttackAction.DealDamageToTarget` before emitting it. Real hits also said Gen 2's
"A critical hit!", and a landed OHKO printed no "One-hit KO!" line.

**Rulings (Mo, 2026-11-08).** Real hits use Gen 1's "Critical hit!" and keep their single combined line. The crit line
prints once on a multi-hit move (the first strike), while effectiveness prints on every strike. "One-hit KO!" joined the
item, on a real hit or a Substitute. After `requirements-review`: an OHKO prints its real effectiveness after
"One-hit KO!". After `pr-review`: the effectiveness repeat went behind a seam instead of waiting for a Gen 2 sprint.

**Outcome.** Three `IBattleRules` members: `SoakedHitPrintsCritAndEffectiveness` (true in Gen 1 and Gen 2),
`EffectivenessLineRepeatsOnEveryStrike` (true in Gen 1, false in Gen 2: `supereffectivelooptext` prints it on a
multi-hit's first strike only) and `HitLineWording` (an enum covering all four lines: Gen 1 "Critical hit!",
"One-hit KO!", "It's super effective!", "It's not very effective..."; Gen 2 "A critical hit!", "It's a one-hit KO!",
"It's super-effective!", "It's not very effective…"), with `DelegatingBattleRules` pass-throughs and `TestAltProfile`
values. A new `SoakedHitReport` event (target, crit flag, effectiveness, wording) is emitted by
`AttackAction.DealDamageToTarget` after `SubstituteStrikes.AnnounceStrike`, only for a crit, an OHKO or a non-neutral
hit; it can't ride on `SubstituteAbsorbedHit` because the break line comes between them. `DamageDealt` and
`SoakedHitReport` both carry `PrintsCritLine`, `PrintsOneHitKoLine`, `PrintsEffectivenessLine` and `Wording`. A repeated
strike under `MultiHitRepeatsFirstStrike` prints no crit line through `PrintsCritLine`; `IsCrit` stays true on it because
the strike still deals crit damage. Self-hit and crash damage add nothing. The new event and fields are projected in the
SignalR emitter, the console emitter and `timeline.ts`. Runtime only; no data change.
Docs: `GENERATION_SEAMS.md`, `GENERATION_PROFILE.md`, `GEN_DIFFERENCES.md`, `PRODUCT_SPEC.md`.

**Gen 1 source.** pokered `engine/battle/core.asm:3227-3229`, `:5627-5629`, `:3690`, `:3796-3811`
`PrintCriticalOHKOText`, `engine/battle/display_effectiveness.asm`, `data/text/text_2.asm` `_CriticalHitText`,
`_OHKOText`, `_SuperEffectiveText`, `_NotVeryEffectiveText`. Gen 2: pokecrystal `data/moves/effects.asm` `NormalHit`,
`MultiHit`, `engine/battle/effect_commands.asm` `BattleCommand_CriticalText`, `BattleCommand_SuperEffectiveLoopText`,
`data/text/battle.asm` `CriticalHitText`, `OneHitKOText`, `SuperEffectiveText`, `NotVeryEffectiveText`.

**Reviews.**
- `requirements-review`: an OHKO must print its real effectiveness after "One-hit KO!" (pokered `core.asm:4467-4471`,
  `:3144-3147`); fixed on Mo's ruling by passing it through a flag on the existing events instead of a planned separate
  event. Rejected after a source check: fixed-damage moves don't read a stale effectiveness byte (it is reset each move,
  `core.asm:3085`, `:5480`); the `GENERATION_PROFILE` "contradiction" was the `TestAltProfile` column.
- `pr-review` (CHANGES-REQUESTED, all taken on Mo's ruling): the effectiveness repeat went behind a seam
  (`EffectivenessLineRepeatsOnEveryStrike`) rather than waiting for a Gen 2 sprint; added wire-field value tests; added
  tests that the wording comes from the seam, for an immune OHKO behind a Substitute, and for a fixed-damage move into a
  resisting type.
- `requirements-review` and `pr-review` were not re-run after their fixes, by Mo's process (no re-review loop without
  his say).

**Left as is.** Strike flags are never cleared (safe because each move gets a new action object). Repeated strikes still
play the crit sound, because the sound follows `IsCrit`. E2E did not run.

---

## §3.1 Substitute prints Gen 1's lines ✅ DONE (2026-11-08)

S; found 2026-11-08 (follow-on to the self-hit entry below); design ruled 2026-11-08.

**Problem.** Ours printed "<name>'s substitute faded!" on a break, "<name> put up a substitute!" on setup and
"<name>'s Substitute missed!" on both failures. Gen 1 prints "The SUBSTITUTE took damage for <TARGET>!" and, on a
breaking hit, "<TARGET>'s SUBSTITUTE broke!" (ordinary and self-inflicted hits alike, including a break on a Substitute
that never stood); setup prints "It created a SUBSTITUTE!"; an existing Substitute prints "<USER> has a SUBSTITUTE!" and
too little HP "Too weak to make a SUBSTITUTE!".

**Rulings (Mo, 2026-11-08).** "SUBSTITUTE" in capitals on every line. The setup line, and then the two failure lines,
joined this item. The crit and effectiveness lines of a soaked hit were filed separately (*A hit on a Substitute loses
its crit and effectiveness lines*, since done: "Crit, effectiveness and one-hit KO lines follow Gen 1" above).

**Outcome.** Three `IBattleRules` members: `SubstituteBreakAnnouncement` (enum `TookDamageThenBroke`, Gen 1, and
`TookDamageThenFaded`; carries line order as well as wording), `SubstituteSetupAnnouncement` (`SubstituteCreated` in
Gen 1, or `SubstituteMade`) and `SubstituteFailureAnnouncement` (`NamedReason`, or `Failed` via `MoveFailed`), with
`DelegatingBattleRules` pass-throughs. Events: `SubstituteCreated` (replaces `SubstitutePutUp`, same fields),
`SubstituteMade`, `SubstituteBroke`, `SubstituteAlreadyUp`, `SubstituteTooWeak`, beside the existing `SubstituteFaded`;
each projected in the SignalR emitter, the console emitter and `timeline.ts`. `SubstituteStrikes.AnnounceStrike` is shared
by `AttackAction` and `SelfInflictedDamage`. Runtime only; no data change. Gen 2 keeps the took-damage line first, breaks
with "<TARGET>'s SUBSTITUTE faded!", sets up with "<USER> made a SUBSTITUTE!" and has the same two failure lines.
Docs: `GENERATION_SEAMS.md` §2, `GENERATION_PROFILE.md`, `GEN_DIFFERENCES.md`.

**Gen 1 source.** pokered `engine/battle/core.asm:4857`, `:4884`, `_SubstituteTookDamageText`, `_SubstituteBrokeText`,
`_SubstituteText`; `engine/battle/move_effects/substitute.asm` `.alreadyHasSubstitute`, `.notEnoughHP`,
`_HasSubstituteText`, `_TooWeakSubstituteText`. Gen 2: pokecrystal `engine/battle/effect_commands.asm:3498-3525`,
`engine/battle/move_effects/substitute.asm` `.already_has_sub`, `.too_weak_to_sub`, `data/text/battle.asm`
`MadeSubstituteText`, `HasSubstituteText`, `TooWeakSubText`, `SubTookDamageText`, `SubFadedText`.

**Reviews.** `requirements-review` ran before the failure lines were folded in and was not re-run, on Mo's approval.
`pr-review` PR-READY; it source-checked the failure lines' text and control flow. Added a test that a standing
Substitute outranks too-weak. Deferred by Mo to the seam-audit entry in `TODO.md` (*Audit the inline battle rules and put each behind a seam*):
the Gen 2 too-weak condition (fails at exactly the cost), inline in `SubstituteEffect`. Waived by Mo: renaming
`SubstituteStrikes` to `SubstituteLines` and evening out its parameters. E2E did not run.

---

## §3.1 Self-hit and crash damage strike the foe's Substitute ✅ DONE (2026-11-08)

S–M; found 2026-11-07; designed 2026-11-08. Implemented in the main session, not delegated to `opus-engineer`.

**Problem.** When the confused user (or a crashing Jump Kick / Hi Jump Kick user) has a Substitute up, Gen 1 applies the
damage to the **foe's** Substitute, not the user. Ours sent both to the user's HP and ignored Substitutes
(`StatusResolver.CanAct`, `AttackAction.ApplyFailedHitSideEffects`).

**Rulings (Mo, 2026-11-08).** (1) With no foe Substitute, replicate pokered, including the stale Substitute byte. (2) The
attacker's move-effect zeroing on a break (`.nullifyEffect`) is waived as unobservable, since a self-hit or crash has
already ended the move (`GEN_DIFFERENCES.md`). (3) `SubstituteRemnant` stays per-creature, carried in
`Battle.BringInMember`; `STATE_MODEL.md` records that the enemy side must carry it when enemy parties land. (4) On the
pr-review finding: an OHKO now always breaks a standing Substitute and leaves its byte unwritten, behind
`IBattleRules.OhkoDamageToSubstitute` (65535); before this, a target with less HP than its decoy kept the decoy. (5) One
shared `SubstituteStrikes.StrikeDecoy` helper for both strike paths; tests pin the byte on a standing decoy and across a
forced faint-switch. (6) No re-run of pr-review.

**Acceptance (met).** With the user behind a Substitute, a forced self-hit or crash leaves the user's HP and own
Substitute untouched, and: (a) a foe Substitute takes the damage, or breaks; (b) with no foe Substitute and a stale byte
below the damage, it prints the took-damage line then the break line, nothing else changes; (c) with a stale byte at or
above the damage, it prints only the took-damage line and the byte drops. With no user Substitute the damage hits the user
as today; ordinary recoil (Double-Edge) still hits the user behind a Substitute.

**Outcome.** New `SelfInflictedDamage.Apply` (called from `CanAct` and `ApplyFailedHitSideEffects`) and
`SubstituteStrikes.StrikeDecoy`. The existing `ConfusionDamage` / `CrashDamage` event fires first with HP unchanged, then
`SubstituteAbsorbedHit` and, on a break, `SubstituteFaded`, both naming the foe (no wire or client change). `BattleState`
gains `SubstituteRemnant`, the side's stale byte: written on Substitute setup (also a too-weak setup, which writes before
its HP check) and on every break, zero from `ResetBattleState` at battle start, carried across `Battle.BringInMember`.
Zero damage does nothing. `IBattleRules` members: `SelfInflictedDamageStrikesFoeSubstitute` (Gen 1 `true`),
`StrikeSubstituteByte(remnant, damage)` returning `SubstituteStrike(Remnant, Broke)`, and `OhkoDamageToSubstitute`
(65535), with `DelegatingBattleRules` pass-throughs. Runtime only; no data change.

**Gen 1 source.** `engine/battle/core.asm`: `AttackSubstitute` `:4849-4902` picks the foe's byte by `hWhoseTurn`; the user's
own flag routes there at `:4686-4687` / `:4805-4806`; player self-hit `:3672-3714`, enemy `:5770-5814`, crash
`:3762-3773`. The byte wraps and any damage above 255 breaks without writing it. Bytes: `ram/wram.asm:448-449`, inside
`wMiscBattleData`, zeroed by `InitBattleVariables` only. `move_effects/substitute.asm` writes the byte before the HP
check. OHKO: `one_hit_ko.asm` sets `wDamage` to `$FFFF`. Gen 2 `false`: `HitConfusion` and the crash pass `c = TRUE`,
which ignores every Substitute (pokecrystal `engine/battle/effect_commands.asm:520-521`, `:627-628`, `:2249-2253`,
`:3448`); OHKO 65535 (`:5449-5452`). Docs: `GENERATION_SEAMS.md` §2, `GEN_DIFFERENCES.md`, `STATE_MODEL.md`.

**Carried to another entry.** *Substitute prints Gen 1's lines* (below, done 2026-11-08): self-inflicted damage emitted both
events in the right order but kept the "faded" wording. `requirements-review` residual: no whole-repo pokered search for
another writer of the Substitute byte.

---

## §3.1 Rampage edge gaps: "is thrashing about!", a silent lock end, a fresh confusion counter ✅ DONE (2026-11-07)

M; found 2026-11-03 in the Thrash fix review (see *Thrash and Petal Dance end a turn early*). Design and DoR lines approved
2026-11-07; `opus-engineer` plus both review gates (central `AttackAction`).

**Problem.** Three differences from pokered, none changing the turn count: the lock's end logged "became confused!", where
pokered is silent (`core.asm:3542-3552`; its only such text is the ordinary effect, `effects.asm:1151`); a repeat turn
announced "used", where pokered prints "is thrashing about!" and skips that line (`core.asm:3536-3541`, jumping past
`DisplayUsedMoveText` at `:3118`); and a user already confused kept its old counter, where pokered always rolls a fresh 2-5
(`core.asm:3545-3550`).

**Acceptance (met).** Full-battle tests in `RampageContractTests`: no "became confused" line at the lock's end; "is
thrashing about!" on each repeat turn with no "used" line, Petal Dance included; a user already confused at the lock's end
gets a new counter; through `TestAltProfile` the other setting of each member behaves the other way. Approved assertion
changes: the rampage tests find the lock's end by the player's first `ConfusionMessage` on the next turn instead of
`ConfusionStarted`, count attacks as `MoveUsed` plus `RampageContinues`, and `TypeImmunityContractTests:104` checks the
user's confusion state instead of `ConfusionStarted`.

**Outcome.** Three `IBattleRules` members (with `DelegatingBattleRules` pass-throughs): `RampageRepeatAnnouncement` (new enum
`{ UsedMove, ThrashingAbout }`, Gen 1 `ThrashingAbout`), `RampageEndAnnouncesConfusion` (false),
`RampageEndOverwritesConfusion` (true). A new `RampageContinues(CreatureName, CreatureId, MoveName)` event wired in
`BattleEvents`, the console emitter, the SignalR projection (+ `WebEventContractTests`) and the client timeline (+ Vitest):
the client logs "X is thrashing about!" then plays the move animation. `RampageMechanic.OnCommit` on a repeat turn under
`ThrashingAbout` emits it and returns the new `LockInFlow.ProceedUnannounced`; `AttackAction` then skips `MoveUsed` but still
records `LastMoveUsed`. `OnTurnEnd` rolls a fresh counter when `RampageEndOverwritesConfusion` and emits `ConfusionStarted`
only when `RampageEndAnnouncesConfusion`. The confusion stays set after the final attack, not before it as in pokered:
nothing reads it in between. Runtime only; no data change. Gen 2 read at pokecrystal: "used" every turn
(`data/moves/effects.asm:811-816`); a silent end with a fresh counter (`engine/battle/effect_commands.asm:4888-4920`).
Docs: `GENERATION_SEAMS.md` §2, `GENERATION_PROFILE.md`, `GEN_DIFFERENCES.md`.

**Carried to another entry.** A Petal Dance repeat turn plays Thrash's animation in Gen 1 (`core.asm:3534`, `:3174-3175`);
noted in the §4.5 *Move-specific attack animations* entry in `TODO.md`, where `RampageContinues.MoveName` will need the
animation move projected.

**Reviews.** Format PASS; `.\test.ps1 -Dotnet -Web` .NET 2183/2183, tsc clean, Vitest 374/374; E2E not run.
`requirements-review`: 4 discrepancies, user rulings 2026-11-07: (1) the `BattleVoluntarySwitchTests:452` assertion change
(count `MoveUsed` plus `RampageContinues`) accepted; (2) the keep-counter alt test converted to a full battle
(`ScriptedConfusionRules` subclass flipping only `RampageEndOverwritesConfusion`; sabotage-verified); (3) the two
end-of-lock alt members tested only in combination in `TestAltProfile`, waived; (4) the Gen 1 Thrash animation on a Petal
Dance repeat turn: no code, noted in the §4.5 entry. The extra `RollConfusionTurns` draw when already confused is faithful
(acknowledged). `pr-review` PR-READY; a test pinning that a repeat turn still records `LastMoveUsed` was recommended and
added as `RepeatTurnStillRecordsTheMoveForMirrorMove` (a single repeat-turn `AttackAction` with `LastMoveUsed` preset to
another move, since a full battle can't catch the regression; sabotage-verified); two comment nits needed no action.

---

## §3.1 Gen 1 confusion self-hit damage ✅ DONE (2026-11-07)

S; split from §7.6 V9 (see its record below); user ruling 2026-10-17: replicate the foe-Reflect quirk behind a seam. Design
and DoR lines approved 2026-11-07; `opus-engineer` plus both review gates (central `DamageCalculator`).

**Problem.** Gen 1 runs the self-hit through the damage formula with no variance roll, using the user's in-battle (staged,
Burn-halved) Attack and Defense, and reads the **foe's** Reflect because it borrows the attack path (`core.asm:3672-3714`
player, `:5771-5815` enemy, `:4044-4055` and `:4161` in `GetDamageVarsFor*Attack`). Ours used an inline power constant and
its own approximation.

**Acceptance (met).** The self-hit rolls no variance, uses the user's staged Attack and Defense with Burn, and the foe's
Reflect doubles the Defense; the user's own Reflect does not. Eight tests in `ConfusionAndInputTests`, the self-hit forced
through `ConfusionSelfHitPercent`: the exact value against a rules double whose variance roll would change it; +2 Attack /
−1 Defense; Burn halves; the foe's Reflect lowers it and the user's own does not; the three non-Gen-1 flag settings; one full
`Battle` test where the foe raises Reflect and the confused player hurts itself on a later turn.

**Outcome.** Three `IBattleRules` members (with `DelegatingBattleRules` pass-throughs): `ConfusionSelfHitPower` (40, replaces
the inline `ConfusionBasePower`), `ConfusionSelfHitRollsVariance` (false), `ConfusionSelfHitUsesFoeReflect` (true). The
stat-and-base step of `DamageCalculator` is a shared `ComputeBaseDamage` helper (stages, screen, Burn, level/power/defense
formula); the live attack adds STAB, type, crit and variance, and `CalculateConfusionDamage(user, foe, rules)` calls it with
attacker = defender = user, physical, no crit. `StatusResolver.CanAct` takes an optional `Creature? foe`; `Battle` passes
`attack.Target`. `ConfusionDamage` is unchanged on the wire. Runtime only; no data change. Gen 2 read at pokecrystal: the
user's **own** Reflect and no variance (`effect_commands.asm:602-611`, `:2864-2898`). Docs: `GENERATION_SEAMS.md` §2,
`GEN_DIFFERENCES.md`; `DEFINITION_OF_DONE.md` and `.claude/agents/pr-review.md` dropped "confusion base power 40" as an
inline-constant example.

**Out of scope, filed separately.** The self-hit striking the foe's Substitute (own `TODO.md` §3.1 entry); the self-hit
clearing Bide/Thrash/charge (the `CanAct` status-order entry).

**Reviews.** Format PASS; `.\test.ps1 -Dotnet` 2174/2174; E2E not run. `requirements-review`: 2 discrepancies, user rulings
2026-11-07: (1) rejected, Gen 2 does apply stages and Burn (pokecrystal `CalcPlayerStats` bakes them into
`wBattleMonAttack`/`Defense`, `effect_commands.asm:4778-4797`); (1b) the Gen 2 type-boost-item / Self-Destruct self-hit bug
recorded as a doc note only, no seam member until a Gen 2 sprint; (2) the `Math.Max(1)` floor waived (unreachable, the
formula is at least 2). `pr-review` PR-READY; non-Gen-1 flag tests recommended and added; DoD / `pr-review.md` example fixed;
advisory on `CanAct`'s optional foe accepted as-is.

---

## §3.1 Recover and Soft-Boiled fail cases ✅ DONE (2026-11-07)

S; found 2026-11-03 (move description audit), seam confirmed and greenlit by Mo 2026-11-07.

**Problem.** pokered fails the heal at full HP, and its comparison skips the high byte, so it also fails when the user is
exactly 255 or 511 HP below max (`HealEffect_`, `heal.asm`; Rest shares this code). Ours always "healed", for 0 at full
HP (`HealEffect`), and Rest checked only full HP and printed "missed" (`MoveMissed`).

**Acceptance (met).** Recover, Soft-Boiled and Rest fail at full HP and on pokered's two-byte compare bug (255 or 511
below max when the high bytes differ), printing "But it failed!" (Rest included); 254 below, and max 511 at HP 256 (same
high byte), still heal. A failed heal still spends PP. `requirements-review` 2026-11-07: model the borrow exactly, not
`% 256 == 255` (fixed).

**Outcome.** Two `IBattleRules` members and one enum value, no new event (`MoveFailed` already existed end to end).
`bool HealFails(int currentHp, int maxHp)`: Gen 1 replicates `HealEffect_`'s high-byte `cp` then low-byte `sbc` with
borrow; Gen 2 compares both bytes (pokecrystal `BattleCommand_Heal`, `CompareBytes`, `c = 2`). `MoveFailureAnnouncement
HealFailureAnnouncement`: Gen 1 a new `Failed` value, emitted as `MoveFailed` through `MoveFailureEvents.For`; Gen 2's
"HP is full!" (`HPIsFullText`) is added with Gen 2. `HealEffect` and `RestEffect` both consult them. Runtime only; no
data change. Gen 1 source: `engine/battle/move_effects/heal.asm` `HealEffect_` (`cp [hl]` / `sbc [hl]`, `.failed` →
`PrintButItFailedText_`). Docs: `GENERATION_SEAMS.md` §2, `GENERATION_PROFILE.md` §3, `PRODUCT_SPEC.md`.

**Tests.** `FailureAnnouncementTests`, `HealContractTests`, `RestContractTests`: each move fails with `MoveFailed` and
spends PP at full HP, 255 and 511 below a 600 max, and max 300 at HP 45; heals at 254 below and at max 511 / HP 256.

**Reviews.** Format PASS; `.\test.ps1 -Dotnet` passed on final code; E2E not run. `requirements-review` findings ruled
by Mo (exact two-byte borrow model: fixed; PP-spent assertion: added; doc wording: fixed); `pr-review` PR-READY.

---

## §3.1 "It didn't affect": Gen 1's fifth failure line ✅ DONE (2026-11-06)

S–M; found 2026-10-31 by `requirements-review` of "Failure announcements", source-confirmed; design pass and DoR ruled by
Mo 2026-11-06.

**Problem.** pokered prints `_DidntAffectText` "It didn't affect <TARGET>!" (`effects.asm:1416-1423`, `text_3.asm`) when a
status move hits an already-statused or status-immune target; only a 0× type multiplier prints `_DoesntAffectMonText`
"It doesn't affect <TARGET>!". We emitted `MoveHadNoEffect` for both. Also, a 0-power move skips the main hit test
(`core.asm:3145`) and the Sleep, Poison and Paralyze effects roll their own, printing "didn't affect" on a miss
(`effects.asm:53-57`, `:108-113`, `paralyze.asm` `.hitTest`); we printed "attack missed!".

**Acceptance (met).** A pure status move on an already-statused foe (`AttackAction.TryApplyStatus`, the not-already-asleep
branch) and Poison Powder / Toxic on a Poison type (the `CanReceiveStatus` branch) print "It didn't affect <target>!"; a
missed pure status move that inflicts a major status prints the same, with no `MoveMissed`. Type immunity still prints
"doesn't affect"; a missed damaging, confusion or stat-down move still prints "missed"; Leech Seed is out of scope.

**Outcome.** Two `IBattleRules` members, `StatusMoveNoOpAnnouncement` (the two `TryApplyStatus` sites) and
`StatusMoveMissAnnouncement` (the miss branch of `Connects`, for `BaseDamage == 0` and `StatusEffect != None`), both emitted
through `MoveFailureEvents.For`. Gen 1 = `DidntAffect` for both; `TestAltProfile` keeps the old lines (`DoesntAffect`,
`Missed`). New `UnaffectedCause.StatusMove`. Runtime plus the wire (`MoveDidntAffect` already existed from Roar); no data
change. Gen 1 source: `effects.asm` `SleepEffect` (:42-68), `PoisonEffect` (:87-113, :155-162), `paralyze.asm`
`ParalyzeEffect_`, `core.asm` `PrintMoveFailureText` (:3718-3733). Docs: `GENERATION_SEAMS.md` §2, `GENERATION_PROFILE.md`,
`GEN_DIFFERENCES.md`, `PRODUCT_SPEC.md`.

**Tests.** `FailureAnnouncementTests` and the contract tests (`ImmunityContractTests`, `RollOrderContractTests`,
`StatusMoveContractTests`, `WebEventContractTests`), full battles with forced rolls: Thunder Wave on a paralyzed foe says
"didn't affect" while on a Ground type it still says "doesn't affect"; Poison Powder on a Poison type; a missed Sleep
Powder with no `MoveMissed` while a missed Tackle still misses; alt-profile seam probes keep the old lines.

**Reviews.** Format PASS; .NET, tsc and Vitest passed on final code; E2E not run. `requirements-review` and `pr-review`
findings ruled by Mo and applied.

**Follow-ups filed (still open in `TODO.md`).** §3.1 "Residual-effect failure lines" (Leech Seed "evaded", confusion-move
miss "But it failed!"); §3.1 "Status-move checks ahead of the hit test" (pre-hit-test cluster: Thunder Wave on a statused
Ground-type, status-before-accuracy RNG draws); the Glare-on-Normal note under "Same-type secondary status immunity".
Not covered: Poison Powder into a Substitute and Sleep Powder missing on a sleeping foe ("already asleep" before the hit test).

---

## §3.1 Roar/Whirlwind: the scared-off side still acts ✅ DONE (2026-11-06)

S–M; source-confirmed 2026-10-17 (V16), design approved and greenlit by Mo 2026-11-06 (five rulings, all as recommended).

**Problem.** Our action loop had no flee check (`Battle.cs:183-209`; the flee gate ran only after both actions and the
residuals), so the scared-off foe still acted, which could end the run via a faint with a healthy bench
(`GAME_LOOP.md:135`). pokered's `MainInBattleLoop` returns the moment `wEscapedFromBattle` is set (`core.asm:419-421`,
`:430-432`, `:443-445`, `:457-459`): no second action, no residual. Second gap: in a wild battle pokered's
`SwitchAndTeleportEffect` (`effects.asm:810-888`) fails the move when the user is lower-level and
`rand[0, userLv + targetLv] < targetLv / 4`; ours always succeeded. Third gap (2026-11-06 design pass): Roar and
Whirlwind are in `ResidualEffects1`, which skips the accuracy test (`core.asm:3124-3127`), so Gen 1's Whirlwind never
misses; ours rolled accuracy (~15% miss). User ruling 2026-10-17: fix, with a proper generation seam. The trainer-battle
"unaffected" wording shipped earlier under "Failure announcements".

**Acceptance.** A faster Roar ends the turn with no foe action and no residual tick; a slower foe's Roar likewise; a
forced roll makes a lower-level Roar fail with "It didn't affect <TARGET>!"; a forced-miss accuracy roll still lets
Whirlwind flee. Under `TestAltProfile` each of the old behaviours returns.

**Outcome.** Four `IBattleRules` members, Gen 1 / Gen 2 (read at pokecrystal) / `TestAltProfile`:
- `FleeEndsTurnImmediately`: true / true (`Battle_PlayerFirst`/`Battle_EnemyFirst`, `ret nz` on `wForcedSwitch`) / false.
  `Battle` breaks out of the action loop on a flee and skips the turn counters and residuals (`FleeEndsTurn()`).
- `ForceFleeSucceeds(userLevel, targetLevel, rng)`: user >= target always succeeds, else `rand[0, user + target] >=
  target / 4` (`effects.asm:810-888`, both sides) / same formula (`effect_commands.asm:4976-4991`) / user >= target
  with no roll, so the alt failure line is observable.
- `ForceFleeWildFailureAnnouncement`: new `MoveFailureAnnouncement.DidntAffect`, "It didn't affect <TARGET>!"
  (`PrintDidntAffectText`, `effects.asm:837`) / "But it failed!" / `Missed`.
- `ForceFleeSkipsAccuracy`: true / false (`wAttackMissed`, `effect_commands.asm:4970-4972`) / false;
  `AttackAction.Connects` honours it.

`ForceFleeEffect` rolls the level check and emits through `MoveFailureEvents`. `DidntAffect` maps to a new
`MoveDidntAffect(TargetName, TargetId, MoveName)` event, wired in `BattleEvents`, `ConsoleBattleEventEmitter`,
`SignalRBattleEventEmitter` (+ `WebEventContractTests`) and `timeline.ts` (+ Vitest). Implemented inline (ruling: no
`opus-engineer`). Runtime plus the wire; no data change. Docs: `GENERATION_SEAMS.md` §2, `GENERATION_PROFILE.md` §3,
`GAME_LOOP.md:135`, `GEN_DIFFERENCES.md`, `PRODUCT_SPEC.md`.

**Tests.** `ForceFleeTests`: the Gen 1 turn end (faster and slower Roar), the level roll (low and high forced roll,
exact cut, no draw at >= level, enemy-user fail), Whirlwind's accuracy skip, Whirlwind vs Ghost, alt-profile seam probes,
and one added assertion on `WildBattle_EnemyForceFlee_ScaresPlayerOff_FlagsIsPlayer`.
`BattleForcedSwitchTests.ActiveFaints_OnTheSameTurnAFoeFled_…` re-pinned under `ScriptableRules.FleeEndsTurn(false)`.
Gen 1 tests sabotage-verified.

**Reviews.** Format PASS; `.\test.ps1 -Dotnet -Web` on final code passed; E2E not run (no browser spec covers Roar).
`requirements-review`: 5 discrepancies, 3 doc-only fixed inline, 2 tests added by Mo's ruling. `pr-review`:
CHANGES-REQUESTED, 2 doc/comment fixes plus a `timeline.ts` comment trim, fixed inline; Mo ruled recommendations 1, 2 and
advisory 4 done, advisory 3 (snapshot `FleeEndsTurn` once) skipped.

**Follow-ups filed.** The residual-order gap a slower Roar leaves is §4.2's ("Also covers", ruling 5); the other
`ResidualEffects1` moves that may roll accuracy are filed in §3.1 ("Other `ResidualEffects1` moves…"); the
`DidntAffect` member and event are reused by §3.1 "It didn't affect".

---

## §5 The pinned Run Map has no focus trap ✅ DONE (2026-11-05)

S; client only; found 2026-11-05 in the Modal accessibility audit and split out by ruling. `RunMapPanel`'s pinned view
(`BattleScreen.tsx`) declared `aria-modal="true"` but doesn't use `Modal`, so `useModalFocus` didn't cover it: Tab could still
leave the map for the controls behind it. Drafted lines confirmed Ready by the user 2026-11-05.

**Acceptance (met).** With the map pinned, Tab and Shift+Tab cycle only inside it, its close button gets focus on open, the rest
of the screen is `inert`, and Escape still closes it. A prompt arriving over the map takes focus, and focus returns to the map
when the prompt closes.

**Outcome.** `useModalFocus` now treats `[data-modal-root]` as a modal alongside `.modal-overlay` (the pinned map can't take
`.modal-overlay`: that class repositions it and puts it above the prompts). A new exported `ModalFocus` component is the hook as
a component; the pinned `RunMapPanel` view carries `data-modal-root` and mounts `<ModalFocus label="Route map" />` only while
pinned (the corner peek doesn't). Design → `FRONTEND_PLAN.md` → Modal focus ("A modal without Modal"). Gen surface: none.

**Folded in (user ruling 2026-11-05).** The spec's play loop clicked the first move (MEWTWO's BARRIER), so "Settings stays on top
of a run prompt" most likely passed on Game Over. The loop is now `playWithOpenUntil(page, open, target)` playing `bestMoveIndex`
(split out of `chooseBestMove`, behaviour unchanged), and both prompt tests target `runPrompt` (excludes Game Over). They start as
CHARIZARD Lv50, seed 1 (`shop.spec.ts`'s fixture): a Lv100 MEWTWO knows only Barrier, Recover, Mist and Amnesia, as in pokered,
so it can't win a battle.

**Tests.** `e2e/modal-accessibility.spec.ts` gained two cases (pinned map traps Tab, Escape returns focus to MAP; a prompt over
the pinned map takes focus and hands it back) plus `runPrompt` and `isInert` helpers. tsc and Vitest passed; the user ran the
spec 2026-11-05: all 7 cases passed. No .NET code changed.

**Reviews.** E2E run by the user; review agents not recorded for this client-only change.

**Split out.** The pinned map's Escape (`useEscapeKey` on `window`) still fires under a prompt; filed in `TODO.md` §5 as "The
pinned map's Escape fires under a prompt". Fixed 2026-11-06 (next section).

---

## §5 The pinned map's Escape fires under a prompt ✅ DONE (2026-11-06)

S; client only; found 2026-11-05 in the Run Map focus trap work. `useEscapeKey` listens on `window`, so with a prompt open over
the pinned Run Map, Escape closed the map behind the prompt. The prompt kept focus and nothing broke, but the key acted on a
panel the player couldn't see. DoR confirmed Ready by the user 2026-11-06 with two additions (Settings over a dismissable
prompt in the acceptance; a Vitest pure-helper test alongside the E2E step); greenlit.

**Acceptance (met).** With a prompt over the pinned map, Escape leaves the map open; with no prompt, Escape still closes it. With
Settings over a dismissable prompt, Escape closes only Settings. Gen surface: none. Gen 1 source: not applicable. Quirk: none.

**Outcome.** New `hooks/modalStack.ts`: `overlayStack()` (the shared `.modal-overlay, [data-modal-root]` selector, now used by
both `useModalFocus` and `useEscapeKey`) and pure `isTopmost(stack, owner)`. `useEscapeKey(onEscape, owner)` fires only when
the owner's root is the topmost overlay, so the rule covers every `Modal`, not only the map. `Modal.tsx` passes a ref to its
`.modal-overlay` div; `RunMapPanel` passes a ref to the pinned `data-modal-root` div. Comments on the hook and the panel cut to
one line. Design → `FRONTEND_PLAN.md` → Modal focus ("Escape").

**Tests.** `hooks/modalStack.test.ts` (Vitest) pins: a lone map is topmost; a map under a prompt isn't; Settings over a
dismissable prompt, only Settings; a null or absent owner is never topmost. The prompt-over-map case in
`e2e/modal-accessibility.spec.ts` (renamed "a prompt arriving over the pinned Run Map takes focus and Escape, then hands both
back to the map") now presses Escape under the prompt, asserts the map and the prompt stay, then after the prompts are answered
Escape closes the map. `.\test.ps1 -Web`: TypeScript pass, Vitest 372/372. E2E: the user ran it after the
commit and reported it passing (2026-11-06). No .NET code changed.

---

## §5 Modal accessibility ✅ DONE (2026-11-05)

S–M; client only. `Modal.tsx` declared `aria-modal` but had no focus trap, initial focus or inert background: Tab still reached
QUIT (abandons the run, no confirmation), and the battle log had no `role="log"`/`aria-live`. Verified in a browser 2026-10-03
(route-choice modal over the pinned map): Tab left the modal after the offered towns, to `<body>`, then the MAP toggle, the
settings gear, then the pinned map behind the modal. Ruled Ready 2026-11-05.

**Acceptance (met).** With a modal open, Tab and Shift+Tab cycle only inside it, the first control gets focus on open, the
background is `inert`, and the battle log has `role="log"` with `aria-live="polite"`. When a modal closes, focus returns to the
control that had it, if that control still exists. With two modals open, only the last in DOM order is active and the other is
`inert`; focus moves to it when the top one closes. Settings always wins: no other modal renders above it, including one that
opens after it, such as a run prompt or the game-over overlay.

**Outcome.** New hook `src/hooks/useModalFocus.ts`, called by `Modal`: a document-level Tab wrap, first-control focus (a modal
that already placed focus inside itself keeps it, as nickname and the route choice do), `inert` on every sibling along the
path to the active overlay, and focus return on close. `Modal`'s card gets `tabIndex={-1}` (with an outline rule in `Modal.css`)
as the focus target when a modal has no controls. `BattleScreen` renders `SettingsModal` last, after `BattleEndedOverlay`, so
DOM order alone puts it on top (user ruling 2026-11-05; most-recently-opened-wins was rejected), and `.battle-log` gained
`role="log"` and `aria-live="polite"`. The first control takes focus even though prompts arrive unprompted, so a stray Enter or
Space can answer one; ruled acceptable 2026-11-05. Design → `FRONTEND_PLAN.md` → Modal focus.

**Tests.** New E2E spec `e2e/modal-accessibility.spec.ts` (listed in `e2e/README.md`); no DOM harness by rule. tsc and Vitest
passed; a Puppeteer pass covered nickname, route choice, Settings, and Settings over a reward prompt. The user ran the E2E spec
2026-11-05: all passed. No .NET code changed.

**Known limit.** No test covers focus moving between the steps of a multi-step prompt (`AcquisitionModal`,
`MoveReplacementModal`), which keep one `Modal` instance across steps; the hook re-runs on a `label` change there.

**Reviews.** E2E run by the user; `format-gate`, `test-runner` and the review agents are not recorded for this client-only change.

**Split out.** The pinned Run Map declares `aria-modal` but doesn't use `Modal`, so this fix doesn't cover it; filed in
`TODO.md` §5 as "The pinned Run Map has no focus trap".

---

## §3.2 Moves store modern priority ✅ DONE (2026-11-03)

S; found 2026-11-03 by `requirements-review`, accepted Ready the same day. pokered has two ordering exceptions, Quick Attack
first and Counter last (`core.asm:371-391`); everything else goes by speed. PokeAPI's `Priority` was stored as-is, so Bide had
+1 and Roar, Whirlwind and Teleport -6, and `Battle.cs:180` sorts on it: a slower Bide user acted before a faster foe, and
Roar and Whirlwind always acted last.

**Outcome.** One case in `MoveImport.ApplyGen1Corrections` sets Priority to 0 for Bide, Roar, Whirlwind and Teleport, leaving
only Quick Attack (+1) and Counter (-5). A slower Bide user no longer acts before a faster foe; Roar, Whirlwind and Teleport
go by the user's own speed. Importer only, with a full re-import; no new seam. `moves.db` changed in those four Priority
values and nothing else.

**Tests.** `PriorityMoveContractTests.OnlyQuickAttackAndCounterHaveAPriority` (whole-table pin, via the new
`MovesFixture.All`), `RoarWhirlwindAndTeleportGoByTheUsersOwnSpeed`, `ASlowerBideUserStoresOnlyAfterTheFasterFoeMoves` and
`BothSidesUsingTheSameExceptionFallBackToSpeed`; `MoveMappingTests.Priority_KeepsOnlyPokeredsOrderingExceptions`.
`SwitchMoveHasGen1NegativePriority` and `QuickAttackHasGen1PositivePriority` were removed, replaced by the pin. The tests
that depend on the new values failed against the old data before the fix.

**Reviews.** `format-gate` REFORMATTED, then passed; `test-runner` PASS; `requirements-review` DISCREPANCIES (2) plus two
questions, all ruled by the user 2026-11-03; `pr-review` waived by the user 2026-11-03 (cost far exceeds the change).
`requirements-review` was not re-run on the small post-ruling edits. E2E not run.

**Rulings.**
1. The stale "-6 priority" clause is removed from the `UniqueMoveEffectContractTests` class doc, and the test renamed.
2. The unverified "later generations" sentence in `GEN_DIFFERENCES.md` "Turn Order" is reworded to what pokered proves.
3. Importer data is the right home for this item; a strict reading of `generation-seams.md` rule 4 for the priority sort
   itself belongs to the pending "audit inline battle rules" item.
4. The mirror-matchup test is added (`BothSidesUsingTheSameExceptionFallBackToSpeed`).

---

## §3.1 Thrash and Petal Dance end a turn early ✅ DONE (2026-11-03)

S; found 2026-11-03 by the move description audit, ruled "fix". pokered attacks for 3-4 turns: `ThrashPetalDanceEffect` sets
the counter to 2-3 (`effects.asm:791-805`), and the turn it reaches zero still attacks, confusing the user
(`core.asm:3531-3552`; enemy branch `:5907-5925`). Ours attacked for 2-3.

**Outcome.** `Gen1BattleRules.RollRampageTurns` rolls 3-4 total attacking turns (`_rng.Next(3, 5)`), matching pokered's counter
of 2-3 after the first turn. `RampageMechanic` unchanged. Runtime only; no new seam (`IBattleRules.RollRampageTurns`).
A missed turn still counts toward the lock, as before.

**Tests.** `RampageContractTests.RealRollAttacksForThreeOrFourTurnsThenConfuses` (both moves, real rule, forced low and high
rolls) and `MissedTurnsStillCountTowardTheLock`; the existing rampage tests in `RampageContractTests` and
`TypeImmunityContractTests` moved to valid lengths. The new tests failed against the old rule (2 and 3 attacks) before the fix.

**Reviews.** `format-gate` REFORMATTED, then passed; `test-runner` PASS; `requirements-review` DISCREPANCIES (4), all ruled by
the user 2026-11-03; `pr-review` waived by the user 2026-11-03 (cost far exceeds the change). E2E not run.

**Rulings on the four discrepancies.**
1. "A first-turn miss shouldn't start the lock": closed, refuted by pokered `core.asm:3130-3133`; the effect runs before the hit test.
2. The lock-end text, the repeat-turn text and the already-confused counter: filed as the open entry "Rampage edge gaps" (TODO.md §3.1).
3. A note added to `GEN_DIFFERENCES.md`, "Thrash / Petal Dance".
4. No enemy-side test and no 50/50 pin, waived: both sides share one code path.

---

## §3.2 Minimize raises evasion by one stage ✅ DONE (2026-11-03)

S; found 2026-11-03 by the move description audit (see *Move descriptions state the Gen 1 effect*), ruled "fix". pokered's
Minimize uses `EVASION_UP1_EFFECT` (`data/moves/moves.asm:120`), one stage, but PokeAPI reports its modern +2, so `moves.db`
stored `StatEffectDelta` 2 and `StatStageMoveContractTests` pinned that.

**Outcome.** One case in `MoveImport.ApplyGen1Corrections` sets Minimize's `StatEffectDelta` to 1, like String Shot's
correction. `moves.db` changed by that one value. All 28 stat-stage moves were compared with pokered; Minimize was the
only wrong one. Importer only, with a full re-import; no new seam.

**Tests.** `MoveMappingTests.Minimize_RaisesEvasionByOneStage_NotPokeApisTwo`; the Minimize row in
`StatStageMoveContractTests` now pins +1.

**Reviews.** `format-gate` PASS, `test-runner` PASS, `requirements-review` MET. `pr-review` waived by the user on
2026-11-03 for this item, Thrash and Petal Dance, and Moves store modern priority: its cost far exceeds these small
changes. E2E not run.

---

## §3.2 Move descriptions state the Gen 1 effect ✅ DONE (2026-11-03)

S–M; found 2026-11-02 while fixing high-crit data (`requirements-review`), greenlit 2026-11-03. `MoveImport.BuildGen1Attack`
stored PokeAPI's modern `short_effect`, and `CreatureOverview.tsx:184` shows it to the player.

**Audit** (all 165 moves against pokered's `data/moves/moves.asm` and effect handlers): 38 false, 14 incomplete, and
Teleport; Quick Attack, Rest and Metronome were added during implementation and review. Result: **56 overrides**, and the
other **109** keep PokeAPI's text.

**Outcome.** `MoveImport.Gen1Descriptions` is a name-keyed override table. `DATA_IMPORT.md` documents `Description`;
`GENERATION_SEAMS.md` lists the table as importer data (one generation's text per move; a second generation keys it by
generation and re-audits). `MoveMappingTests` pin the importer mapping; `MoveDescriptionDataContractTests` pin the stored
text and ban the modern phrases across every move. Importer only, with a full re-import of `moves.db`.

**Rulings 2026-11-03.**
- Name-keyed overrides, not a full table; the 14 incomplete descriptions are in scope.
- Teleport says "Has no effect." because ours is a deliberate no-op, the one exception to "states the Gen 1 effect".
- The text states Gen 1 even where a tracked engine bug still differs.
- Focus Energy's text drops "usually": it warns that the bug lowers the crit chance.
- Dire Hit's text is deliberately unchanged: its "usually a quarter as likely" is accurate (item description, see
  *Item descriptions describe the Gen 1 effect* and *High-crit moves under Focus Energy or Dire Hit*).

**Filed from the audit** (each a live `TODO.md` entry): Minimize raises evasion by two stages (§3.2), Thrash and Petal
Dance end a turn early (§3.1), Moves store modern priority (§3.2), Fly and Dig don't dodge anything, Hyper Beam recharges
after breaking a Substitute, Recover and Soft-Boiled fail cases, the player chooses what Mimic copies (all §3.1).

**Reviews.** `format-gate` PASS, `test-runner` PASS, `requirements-review` findings ruled by the user, `pr-review`
PR-READY with its three recommendations applied. E2E not run.

---

## §3.1 Razor Wind and Sky Attack aren't high-crit in Gen 1 ✅ DONE (2026-11-02)

S; found 2026-11-02 by `requirements-review` (source-confirmed), DoR confirmed and greenlit by the user. `moves.db`
marked six moves high-crit because `MoveImport` took `IsHighCrit` from PokeAPI's modern `meta.crit_rate`; Razor Wind and
Sky Attack therefore got the ×8 chance. pokered's `HighCriticalMoves` (`data/battle/critical_hit_moves.asm`) lists only
Karate Chop, Razor Leaf, Crabhammer and Slash.

**Outcome.** `MoveImport.Gen1HighCritMoves` (private) holds those four and replaces `meta.crit_rate`; `PokeApiMove`'s
`CritRate` is removed. Razor Wind and Sky Attack crit at the normal rate. A full importer re-run changed `moves.db` only
in `IsHighCrit` 1→0 on razor-wind and sky-attack (row comparison, re-confirmed independently by `pr-review`);
`items.db` had identical rows and `pokemon.db` only regenerated surrogate Ids, so both were returned to their committed
bytes. Docs: `DATA_IMPORT.md` §5.4 and §5.5, `GEN_DIFFERENCES.md` names the moves, `GENERATION_SEAMS.md` lists the
high-crit move list as importer data.

**Tests.** `CriticalHitContractTests` lost the two tests pinning the wrong behaviour and gained
`OnlyPokeredsFourMovesAreHighCrit` (data contract, crit-count bound `Assert.InRange(crits, 1, 25)`) and
`TwoTurnMoveCritsAtTheNormalRateOnRelease`; `MoveMappingTests` gained `IsHighCrit_ComesFromPokeredsList`. The data and
two-turn tests failed on the old data before the re-import.

**Reviews.** `requirements-review`: three findings, all recommendations accepted (tighten the crit-count bound; add a
high-crit list bullet to `GENERATION_SEAMS.md`; keep the new move-description entry's wording, filed as `TODO.md` §3.2
"Move descriptions state modern effects"). `pr-review`: PR-READY with two recommended items and three advisories, all
five done (list made private, `DATA_IMPORT.md` §5.4/§5.5, bound tightened, one-line class summary, `GEN_DIFFERENCES.md`
names the moves); not re-run after them. E2E not run.

---

## §3.1 High-crit moves under Focus Energy or Dire Hit ✅ DONE (2026-11-02)

S; found 2026-11-02 by `requirements-review` (source-confirmed), DoR confirmed by the user in-session ("go on", then
"accept all five"). `Gen1BattleRules.GetCritChance` applied the ×8 and its 255 cap first and then quartered the result;
pokered's `CriticalHitTest` (`engine/battle/core.asm:4506-4532`) halves, applies the Focus Energy shift, then the
high-crit multiplier and the cap.

**Outcome.** `GetCritChance` now follows that order. Base speed 100 Slash under Focus Energy is 100/256 (was 63/256);
base speed 30 is 28/256 (was 30/256), so low speeds went down as well as high speeds up. Normal moves and results
without Focus Energy are unchanged. Formula: `GEN_DIFFERENCES.md` → Stats; `GENERATION_SEAMS.md` crit row points there.
Tests: `FocusEnergyContractTests` (the four high-crit Focus Energy rows failed on the unfixed code). Runtime only; no
data change, `moves.db` and `pokemon.db` untouched.

**User rulings on `requirements-review` findings.** Reword the docs and the `MoveEffects.cs` comment (done). Dire Hit
keeps "usually a quarter as likely", no re-import. Razor Wind / Sky Attack filed as a separate item (`TODO.md` §3.1,
Ready). A full 0-255 sweep and a separate Dire Hit crit test waived. `pr-review` waived for this item.

---

## §3.2 Item descriptions describe the Gen 1 effect ✅ DONE (2026-11-02)

S–M; found 2026-10-11 (V7, unverified), confirmed Ready by the user 2026-11-02. PokeAPI's modern text was stored as-is
(only X Accuracy's was overridden), so Dire Hit, Guard Spec and the X-items described modern effects.

**Outcome.** `ItemMapper.Gen1Descriptions`, a layer-2 table covering the full 28-item roster (same shape as
`ItemMapper.Gen1Prices`), replaces PokeAPI's `effect_entries` text for items. Sources (pokered):
`engine/items/item_effects.asm`; `engine/battle/core.asm` `CriticalHitTest` and `SendOutMon`;
`engine/battle/move_effects/haze.asm`. Tests: `ItemImportTests` (table and roster in step, text pins) and the new
`ItemDescriptionDataContractTests` (stored text in `items.db`). A full importer run changed 12 `Description` values in
`items.db`; `moves.db` and `pokemon.db` were returned to their committed bytes because the run only regenerated
surrogate Ids.

**The filed claim was wider than filed.** Beyond Dire Hit, Guard Spec and the X-items: happiness text, Guard Spec's
"five turns", X Special's name, Safari Ball's Great Marsh, the ball multipliers, Full Heal and Full Restore claiming to
cure confusion (pokered never touches `CONFUSED`), and X Accuracy's "rest of the battle" (it lasts until the user
switches out, because `SendOutMon` clears `wPlayerBattleStatus1`-`3`).

**User rulings 2026-11-02.**
- Ball text kept, describing pokered's effect, though Catch isn't built.
- Dire Hit says "usually" (its Focus Energy-bit bug quarters a normal move's crit chance, but a high-crit move can lose
  less; the latter is filed as the §3.1 entry "High-crit moves under Focus Energy or Dire Hit").
- Guard Spec names status moves (pokered's Mist check sits in `MoveHitTest` and covers primary stat-down moves).
- Haze is omitted from "until it switches out" by waiver (it also clears the bits via `CureVolatileStatuses`).
- Full Heal / Full Restore text states that confusion is not cured (stays).

**Follow-ups:** generation keying of the table is noted in `GENERATION_SEAMS.md`; pr-review advisory, the importer
Gen-1-isms list in `TODO.md` §4.4 now names `Gen1Descriptions`.

---

## §3.2 Failure announcements: a failed OHKO and a trainer-battle Roar/Whirlwind say "unaffected"; immunity ends in "!" ✅ DONE (2026-10-31)

S–M; source-confirmed and designed 2026-10-31. Gen 1 has four failure lines and we collapsed them into two. A slower
OHKO user: pokered sets `wCriticalHitOrOHKO` to `$ff` and `PrintMoveFailureText` prints `_UnaffectedText`
"<TARGET>'s unaffected!" (`engine/battle/core.asm:3718-3734`); Gen 2 the same (pokecrystal
`engine/battle/effect_commands.asm` `GetFailureResultText :2211-2214`). We emitted `MoveMissed`. Roar/Whirlwind in a
trainer battle: `SwitchAndTeleportEffect .notWildBattle1` prints `_IsUnaffectedText` "<TARGET> is unaffected!"
(`engine/battle/effects.asm:847-854`); Gen 2 force-switches instead (`BattleCommand_ForceSwitch`). We emitted
`MoveHadNoEffect`. Type immunity is `_DoesntAffectMonText` "It doesn't affect <TARGET>!"; our client printed
"It doesn't affect <TARGET>...". User rulings 2026-10-31: full generation separation for battle logic, seams wherever
needed; narrow Roar scope (the wording only; the action-loop and wild level-roll gaps stay in the Roar entry, §3.1,
which reuses this seam for its "It didn't affect" line); fold in the immunity punctuation.

**Outcome.** New `MoveFailureAnnouncement` enum (`Missed`, `DoesntAffect`, `Unaffected`) on `IBattleRules`; two seam
members, `OneHitKoFailureAnnouncement` and `ForceFleeTrainerFailureAnnouncement`, return it (Gen 1: `Unaffected` for
both; `TestAltProfile`: `Missed` and `DoesntAffect`). `MoveFailureEvents.For` maps the enum to an event, called from
`AttackAction.OhkoFails` and `ForceFleeEffect`. New wire event `MoveUnaffected(TargetName, TargetId, MoveName, Cause)`
with `UnaffectedCause` ∈ {`OneHitKo`, `ForceFlee`}, projected by hand in `SignalRBattleEventEmitter` and printed by
`timeline.ts` and the console emitter. A failed Gen 1 OHKO stops before the accuracy roll (only the crit roll is
drawn). Tests: `FailureAnnouncementTests`, plus updates to `OneHitKoContractTests`, `RollOrderContractTests`,
`ForceFleeTests`, `WebEventContractTests`.

**Review rulings 2026-10-31.**
- **RR1** (`requirements-review`): pokered's fifth line, `_DidntAffectText` "It didn't affect <TARGET>!" for
  already-statused / status-immune no-ops, is not covered; the split is **deferred** to the new §3.1 entry
  "'It didn't affect': Gen 1's fifth failure line".
- **RR2:** docs fixed.
- **RR3:** battle message *wording* living in the client and console emitter rather than on a seam is **waived** into
  the §3.1 inline-rule audit ("Also in scope").
- **PR1** (`pr-review`): a comment trimmed.
- **PR2:** a `Cause` value pin added to `WebEventContractTests`.

**DoR (all seven answered, confirmed 2026-10-31):** acceptance (a slower user's Fissure on a faster foe emits
`MoveUnaffected(Cause: OneHitKo)` and not `MoveMissed`, a real miss still emits `MoveMissed`; Roar in a non-escapable
battle emits `MoveUnaffected(Cause: ForceFlee)`; under `TestAltProfile` the same battles emit `MoveMissed` and
`MoveHadNoEffect`); design (above); gen-variable surface (the announcement each failure makes; the OHKO success rule
was already on the seam as `OneHitKoSucceeds`); Gen 1 source (pokered `core.asm:3718-3734`, `effects.asm:847-854`,
texts in `text_2.asm` / `text_3.asm`; pokecrystal `GetFailureResultText`); runtime plus the wire, no data; quirk (a
failed OHKO is not a miss; the two "unaffected" lines are different texts); no dependencies.

---

## §3.1 XP formula: generic integer pipeline, gen terms on the seam; Gen 1 splits yields first ✅ DONE (2026-10-31)

M; from §7.6 V10, designed and source-confirmed 2026-10-31. Gen 1 divides the base-exp yield **and the five Stat Exp
yields** by the live participant count before the formula; ours divided the finished award and never split Stat Exp
(every participant got the foe's full base stats).

**User rulings 2026-10-31:** one generic formula with the per-gen differences fed in as terms; fold the Stat Exp split
in; the ±1 rounding change is accepted; overall XP keeps its current level as *gen-exact base × the game's `RunRules`
multiplier*; Stat Exp gets no game multiplier (option a).

**Review rulings 2026-10-31 (`requirements-review`, finding 1, user chose option i):** a fighter must earn more than a
creature that sat out, so the bench bonus (`⌊full award × multiplier × BenchXpShare⌋` XP + the full Stat Exp yield)
goes to every living party member, participants included, on top of their split, paid as one combined
`ExperienceGained`. This retires the 2026-07-27 limitation where the bench out-earned a participant. No traded boost
(no OT); the multiplier stays on the finisher's level (the 2026-09-20 limitation stands, reconfirmed). Finding 2
(run-multiplier-on-split test) fixed; finding 3 accepted. `pr-review`: one G5 comment-budget finding, user approved the
fix, applied (comments trimmed to one line, plus the `PayOtherParticipantsAsync` summary). `AwardStatExp` takes the
divisor `ExperienceFormula.YieldDivisor` derives, not `s`, so one term drives both splits.

1. **Intent + acceptance:** one gen-blind `ExperienceFormula` computes each payment as `x = ⌊Split(b, s) × L_foe / D⌋`,
   then each listed boost in order (`x + ⌊x/2⌋`), and splits each Stat Exp yield the same way (`Split(base_i, s)`,
   capped at 65535). The gen terms come from an `ExperienceRules` record (`LevelDivisor`, `ExperienceSplit {None,
   Yields}`, ordered `ExperienceBoost {Trainer}`) on `IBattleRules.Experience`; `Battle` multiplies the result by
   `RunRules.XpMultiplierForLevel`, unchanged. Accepted when, in a full battle against a wild level-10 Pidgey with two
   live participants and no bench share, each gets **38 XP** and Stat Exp **+20/22/20/17/28** (HP/Atk/Def/Spc/Spd);
   trainer-owned gives **57**; a solo win gives **78**. At `BenchXpShare` 0.5 each fighter gets **38 + 39 = 77** XP and
   **60/67/60/52/84**, the bench member **39** and **40/45/40/35/56**. A test pins the split award under a run
   multiplier ≠ 1, for participants and bench.
2. **Design status:** `ExperienceRules` + `ExperienceFormula` replaced `CalculateXpAwarded` +
   `SplitXpAmongParticipants`; `IStatCalculator.AwardStatExp(victor, defeated, yieldDivisor)`. `Battle` still decides
   only who participated; the bench share is the `s = 1` award × run multiplier × `BenchXpShare`.
3. **Gen-variable surface:** split stage (Gen 1–2: the yields before the formula, skipped at `s ≤ 1`), divisor `D` (7),
   ordered boosts (Gen 1: trainer; traded never applies, as there is no OT), Stat Exp split (Gen 1–2: yes). Gen 1 =
   (7, Yields, [Trainer]). Only the terms Gen 1 and `TestAltProfile` use are built; a later generation adds its own.
4. **Gen 1 source of truth:** pokered `engine/battle/experience.asm` `:5` (divide call), `:294-326`
   (`DivideExpDataByNumMonsGainingExp`, base stats through base exp), `:65-68` (× L / 7), `:82`/`:88` (traded, then
   trainer), `:328` (`BoostExp`). Gen 2 has the same order (pokecrystal `engine/battle/core.asm`
   `GiveExperiencePoints`, `.EvenlyDivideExpAmongParticipants`; adds Lucky Egg after trainer), the shape check.
5. **Data vs runtime:** runtime only; the Pidgey yields in `pokemon.db` match pokered (55; 40/45/40/35/56).
6. **Quirk tested:** dividing the yield first loses the remainder dividing the award keeps (38, not 39); Stat Exp is
   divided per stat and floored; a `TestAltProfile` with no split pays the full 78 to each participant.
7. **Dependencies:** none.

Docs updated in the same commit: `GENERATION_SEAMS.md` (XP rows, run-tuning callout, `AwardStatExp` paragraph),
`GEN_DIFFERENCES.md` → Experience, `STATE_MODEL.md` §2, `PRODUCT_SPEC.md` §4. Gates: format-gate, test-runner (.NET,
tsc, Vitest), requirements-review, pr-review, docs-cleanup.

---

## §6 Shared C# `Fighter` test builder ✅ DONE (2026-10-31)

Split out of "Deduplicate the test helpers" on 2026-10-31 (the E2E half stays open in `TODO.md` §6). 10 private
`Fighter(...)` helpers in `tests/creaturegame.Tests/Integration/Flow` built the same creature (Normal, MediumFast,
one Tackle: 40 power, 100 accuracy, physical, 99 PP) in three shapes: `(name, hp, attack, defense, speed)` at level
50 in `BattleForcedSwitchTests` and `BattleVoluntarySwitchTests` (only the Voluntary one set Tackle `Id = 33`);
`(name, hp, attack, speed, level)` in seven `RunDirector*Tests`, Defense left at the calculated value;
`(name, hp, attack, speed)` at level 50 in `RunDirectorForcedSwitchTests`, Defense hard-coded to 100.

- **Done:** one `TestSupport/TestFighters.cs` builder `Fighter(name, hp, attack, speed, level = 50, defense = null,
  tackleId = null)` replaced all 10; call sites use `using static ...TestFighters`. Call sites keep their exact
  values (Voluntary passes `tackleId: 33`, ForcedSwitch passes `defense: 100`).
- **Acceptance met:** private helpers gone; fast suites pass with the same tests passing as before.
- **DoR:** ✅ Ready at start (all seven items answered); test-only, G3 not applicable.

---

## §7.4 The INFO tab's later-generation rows are deleted; the overview's orphaned `generation` goes with them ✅ DONE (2026-10-31)

S; found 2026-10-29 during the §7.4 later-gen comment pass. User rulings 2026-10-31: delete the rows; fold in the orphaned
`generation` field.

- **Problem:** `CreatureOverview.tsx`'s `GEN_FIELDS` table (`minGen` 2, 3, 3, 9 for Held Item, Ability, Nature, Tera Type)
  encoded later-gen facts and gated on the generation number on the client, backed by four always-null `PlayerOverviewDto`
  fields. With the table gone, `PlayerOverviewDto.Generation` had no client reader.
- **Acceptance:** `GEN_FIELDS`, the four fields and `Generation` are gone from the DTO and the TS type; `From` takes no
  generation and the three overview endpoints no longer look it up; the INFO tab looks the same in Gen 1. DoR 2 none, 3 n/a,
  4 n/a, 5 web DTO + client only, 6 the fast suites, 7 none.
- **Done:** deleted `GEN_FIELDS` and its render loop in `InfoTab`; removed `heldItem`, `ability`, `nature`, `teraType`,
  `generation` from `PlayerOverview.ts` and `PlayerOverviewDto.cs`; `From(Creature)` takes no `Generation`;
  `GameController.GetPlayer`/`GetPlayerSlot` and `DevController.GetEnemy` no longer call `GameSessionManager.GetGeneration`
  (404 only on a null creature; `GetGeneration` stays, used elsewhere). `PlayerOverviewDtoTests` dropped the
  generation/ability/nature asserts and `From_StampsTheRunsGeneration_NotAHardcodedGen1`; the `GetGeneration` doc in
  `GenerationProfileTests` no longer mentions the overview. No player-visible change. Not logic-heavy: no G3 chain.

---

## §7.4 Later-generation claims leave the code comments; the dead `StatCapAnnouncement.WontChangeFurther` is dropped ✅ DONE (2026-10-30)

S; two entries merged under one review chain (user rulings 2026-10-29). Replaced the old "audit the Gen 2+ claims against
pokecrystal" item: later generations are expressed by seam classes and enum members, never by comments, so checking comment
text before a Gen 2 sprint was wasted reading.

- **Part 1, scope:** ~40 lines of `IBattleRules.cs` doc comments, plus inline comments in `Gen1BattleRules.cs`,
  `MoveEffects.cs` (Leech Seed, Disable, Counter, Conversion, the empty Roar/Whirlwind force-switch placeholder) and a few
  engine files (`IStatCalculator`, `Gen1StatCalculator`, `Creature`, `EncounterSelector`, `GenerationProfile`, `Gen1Profile`,
  `NicknameRules`, `ITypeChart`, `BattleEvents`, `IBattleAi`) stated unverified Gen 2+/Gen 3+ facts. Out of scope: importer
  comments (they justify a Gen 1 override of PokeAPI's modern data) and test comments describing a later-gen enum arm.
- **Part 1, acceptance:** no comment under `creaturegame/` or `creaturegame.Web/` (C#, TS) states what a later generation
  does; comments state the Gen 1 fact only, or are deleted. A later-gen fact worth keeping lands in `GENERATION_SEAMS.md` §2's
  *Later gens* column or `GEN_DIFFERENCES.md`, marked *unverified — check against pokecrystal in the Gen 2 sprint*.
  `GENERATION_SEAMS.md` §4.5 is rewritten to "Code comments state Gen 1 only" (was "Interface as living documentation"),
  with the §5.0 litmus note, the Stat calculation note, `GENERATION_PROFILE.md` §2.2/§5(a)/§5(b) and `DEFINITION_OF_DONE.md`
  §G amended to match. The empty force-switch placeholder is deleted. Enum members and seam members a later generation needs
  stay. No behaviour change.
- **Part 2:** `StatCapAnnouncement.WontChangeFurther` (the Gen 3+ arm) had no handler: `AttackAction` and `ItemEffects` map
  everything but `NothingHappened` to no message, so a ruleset returning it would silently print nothing. Removed;
  `StatCapAnnouncement` keeps `NothingHappened` as its only member, `IBattleRules.StatStageCapAnnouncement` stays the seam, the
  two call sites stay (the `switch`'s `_ => null` default is still required), and the enum's doc comment states Gen 1 only.
  `HitRollOrder.AccuracyThenCritAndDamage` and `RedundantConfuseAnnouncement.AlreadyConfused` (live, tested engine paths)
  were kept by the same ruling. Gen 1 source unchanged: pokered `PrintNothingHappenedText`, pinned by
  `StatStageMoveContractTests`.
- **Review chain:** format-gate PASS; test-runner PASS (fast suites green after each fix round); requirements-review
  DISCREPANCIES (8), all adjudicated by Mo (doc facts corrected from pokered; engine gaps filed as TODO entries; two acceptance
  deviations accepted via amended DoR text; cleanups applied; no second requirements-review); pr-review CHANGES-REQUESTED
  (2 CR, 2 R, 5 A), all fixed per Mo's ruling, no second pr-review (comment/docs-only fixes), format and fast suites re-run
  green.
- **Filed during the item (still open in `TODO.md`):** §3.1 "Same-type secondary status immunity", §3.1 "Counter keys on the
  foe's selected move", §7.4 "The INFO tab's later-generation rows", and a note on the §3.1 Roar/Whirlwind entry.

---

## §3.1 Foe-only Gen 1 rules: Psywave can deal 0, stat-down moves fail 25% ✅ DONE (2026-10-28)

S–M; merged from V9's Psywave entry and "Smaller Gen 1 gaps III"; `/plan` 2026-10-28. User rulings 2026-10-17: replicate
both behind a seam. User 2026-10-28: one item, implemented in the main session (not `opus-engineer`), both review gates.

- **Intent:** the engine knows which side is attacking, and two Gen 1 rules that apply only to the computer's side use it.
- **Acceptance** (full battles, rolls forced through the rules seam):
  - (a) the foe's Psywave on a forced 0 deals 0 and leaves the player's HP unchanged; the player's minimum stays 1; the
    Dev Mode range shows the foe's Psywave as 0–max;
  - (b) the foe's Growl on a roll under 64/256 prints "But it failed!" (`MoveFailed`) and draws no accuracy roll;
  - (c) the foe's Aurora Beam still damages but its drop silently doesn't happen;
  - (d) the roll precedes the Substitute check (a substituted player's Growl-fail draws the roll, not the block);
  - (e) the player's moves never draw the roll, so the player's RNG stream is unchanged.
- **Design:**
  - `BattleSide { Player, Opponent }`, a new `AttackAction` constructor parameter defaulting to `Player`. `Battle` passes
    `Opponent` for the foe's action and `Player` in `NewPlayerAttack`; `ExecuteInner` (Metronome / Mirror Move) forwards
    it, so a foe's Metronome→Growl rolls too. Rejected: a side flag on `Creature.Battle` (instances are reused across
    switch-ins; one more transient field to reset).
  - Primary stat-down move: the roll sits just before the roll-order block in `ExecuteAsync` (before accuracy, both
    `HitRollOrder` branches); a fail emits the existing `MoveFailed`, so no wire change. Gen 1 stat-down moves skip type
    immunity in `MoveHitTest`, so the position relative to the immunity check doesn't matter (read-confirmed).
  - Secondary drop: the roll sits at the top of `TryApplyStatEffect`, before the Substitute check; a fail is silent.
  - `DamageCalculator.EstimateRange` takes the side; `GameSessionManager.GetDamageRanges` maps `enemySide` to `Opponent`.
  - We have no link battles, so the Gen 1 rule depends on the side alone; no link concept is added.
  - A 0 Psywave still emits `DamageDealt(0)` ("took 0 damage!", hit sound, shake); accepted, no client change
    (re-confirmed at requirements-review 2026-10-28).
- **Review rulings (requirements-review 2026-10-28, all accepted by Mo):** a level-1 foe's Psywave range is `[0, 0]` (the
  max clamps to the min, not to 1); Metronome and Mirror Move forwarding are pinned by tests; a KO skips the secondary
  drop and its roll, which matches pokered (stat-down side effects aren't in `data/battle/always_happen_effects.asm`, so
  `ExecuteEnemyMove` returns at the 0-HP check); the pre-existing Substitute-vs-primary-stat-down order was filed as its
  own `TODO.md` §3.1 entry ("Gen 1 Substitute stops a primary stat-down move before accuracy").
- **Review rulings (pr-review 2026-10-28, all fixed per Mo):** both seam docs state the Gen 1 rule
  (`StatDownHandicapApplies`, and the full Psywave range); tests pin that the player draws no handicap roll
  (`StatDownHandicapRolls`, the draw recorder); the foe's Dev Mode Psywave range (endpoint and `MinDamage`) is tested;
  `isSecondary` is passed from the call site instead of recomputed.
- **Seam (`IBattleRules`):** `PsywaveDamageRange(Creature source, BattleSide side)` and
  `RollPsywaveDamage(Creature source, BattleSide side, IRandomSource rng)`, Gen 1 minimum 0 for `Opponent`; new
  `bool StatDownHandicapApplies(BattleSide side, Attack move, bool isSecondary)` (who takes the roll) and
  `bool RollStatDownHandicapFails()` (the roll, on the rules' own RNG like `RollDisableTurns`, so a test forces only the
  roll while Gen 1's side check stays real). Split from the planned single `OpponentStatDownFails` during
  implementation; the roll is drawn only when the rule applies. Gen 2 (pokecrystal `effect_commands.asm`): Psywave
  rejects 0 for both sides (`BattleCommand_ConstantDamage`); the handicap stays (`BattleCommand_StatDown`
  `.ComputerMiss`) but exempts `EFFECT_ACCURACY_DOWN_HIT` and also applies to Paralyze/Poison/Sleep moves. That status
  extension becomes a sibling member when Gen 2 is built, not now. Rows: `GENERATION_SEAMS.md` §2.
- **Gen 1 source:** pokered `core.asm` `ApplyAttackToEnemyPokemon` (Psywave loop rejects 0) vs `ApplyAttackToPlayerPokemon`
  (doesn't), around `:4657-4670` / `:4776-4789`; `effects.asm:539-557` `StatModifierDownEffect` (enemy and non-link →
  `BattleRandom` < `25 percent + 1` → `MoveMissed`, before `CheckTargetSubstitute`; primary moves then `MoveHitTest`, side
  effects the 33% roll); `:712-716` `MoveMissed` ("But it failed!" for a primary move, silent for a side effect). Checked
  2026-10-28. Earlier source confirmation 2026-10-18 for the handicap: same lines.
- **Data vs runtime:** runtime only (engine, plus the Dev Mode range in the web layer).
- **Quirk asserted:** only the foe can roll a 0 Psywave or take the fail roll, and a failed secondary drop is silent.
- **Tests:** `PsywaveContractTests`, `StatDownHandicapContractTests`, `DamageRangeTests`, `DevModeTests`;
  `DelegatingBattleRules` follows the signature change.

---

## §6 `E2E-wslog` — quiet the expected websocket reset in the dev proxy log ✅ DONE (2026-10-28)

S, test/CI tooling; greenlit by Mo 2026-10-28, built the same day. The blip specs' deliberate socket abort (R1d-f's
`DropConnection`) printed Vite's `ws proxy error ... ECONNRESET` stack trace into the E2E log, burying real errors.

- **Acceptance:** `.\e2e.ps1 -Spec reconnect` prints no `ws proxy error` lines; a different proxy error (backend down,
  `ECONNREFUSED`) still prints. **Not yet verified:** the E2E run is opt-in and had not been run when this was archived.
- **What changed:**
  - `creaturegame.Web/ClientApp/vite.config.ts`: a Vite `customLogger` drops a `ws proxy error` message whose error
    code is `ECONNRESET`; other proxy errors still print. (Vite attaches its own proxy error handler after any
    `configure` hook, so the hook cannot replace it.)
  - `e2e/README.md` -> "How it works": the reasoning and the cost.
  - `test.ps1` help text: "runs all three" -> "runs all four" suites.
- **Cost accepted:** a genuine mid-socket reset is silent in the proxy log too; the backend log keeps the cause.
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** dev tooling only, nothing ships.
- **Tests:** none in the fast suites (logger config, no logic to unit-test); the opt-in E2E run above is the check.

---

## §2 R1d-c — a second window on the same run takes it over; the first is told ✅ DONE (2026-10-28)

S, reliability; was §1 #7 / §2 "R1d-c". The server already made the new window win (`AttachConnection` repoints the run
and drops the old connection from routing, so its inputs are ignored and its disconnect can't start the abandon timer),
but the displaced window still looked playable. Design simplified by the user 2026-10-28 ("such an edge case": the new
window wins, the old window is outdated and cannot be played); it replaces the provisional "return to Title" client
half and the `transportNotices.ts` extraction. User rulings 2026-10-17: last window wins, the displaced one is told,
`SessionTakenOver` is a transport notice outside the event model, like `RunFaulted`. The design record stays in
`RECONNECT_RESILIENCE.md` → R1d-c.

- **Acceptance (met):** opening the run in a second window → the first shows "This run is now open in another window"
  and can't be played; the second plays on; a plain refresh of a single window never shows it; `activeGame` in
  `localStorage` is untouched.
- **What changed:**
  - `AttachConnection`'s reconnect branch sends the previous connection a `SessionTakenOver` transport notice
    (`SignalRBattleEventEmitter.SendSessionTakenOver(connectionId)`, addressed by id; never cached, never replayed)
    before swapping. Not sent when the same connection re-attaches; the replay goes to the new connection.
  - Client: `useBattleHub` stops its connection (marked torn down, no bounce to Title) and dispatches
    `SESSION_TAKEN_OVER`; the reducer flag `sessionTakenOver` makes `BattleScreen` render `SessionTakenOverPanel`
    instead of the battle view (not over it: `Modal` has no focus trap). The panel has no actions, reuses the game-over
    card's classes. QUIT and the `phase === 'ended'` effect, which call `clearActiveGame()`, are gated on the flag so
    the surviving window's saved game is never wiped. `useBattleHub` ignores the notice on an already-torn-down
    connection (StrictMode's double mount can displace the first mount in the same window).
  - Tests: C# in `GameSessionLifecycleTests` (second attach notifies the previous connection only; same-connection
    re-attach does not); Vitest reducer flag in `battleReducer.test.ts`; opt-in `reconnect.spec.ts` scenario (second page
    opens the same run → first shows the panel and no Fight button, second plays on, `activeGame` unchanged), plus
    "no panel" assertions after a refresh and a blip in the existing scenarios.
- **Waived by Mo (2026-10-28):** (1) an old window that is mid-blip at the moment of the takeover misses the notice, and
  its automatic reconnect takes the run back (the newer window then gets the panel); it needs two windows and a blip at
  the same moment, and blocking it would take per-connection server state. (2) The pr-review advisory to make
  `SendSessionTakenOver` internal; it stays public for consistency with `SendRunFaulted`.
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** web + client.
- **Closed:** the last reconnect item; every R1d item is now built. **Still open:** the 60 s grace is unmeasured (rests
  on SignalR's 0/2/10/30 s schedule), a separate spec, not filed.

---

## §2 R1d-f — blip test tooling ✅ DONE (2026-10-28)

S–M, reliability (test tooling); was §1 #7c / §2 "R1d-f". A deterministic blip for the browser suite: a Dev-Mode-gated
`DropConnection` hub method cutting the transport (gated like `forceDraft`: the client asks, only a Dev-Mode server
grants), reached from Playwright through an E2E-only hook, plus blip scenarios in `reconnect.spec.ts`. DoR confirmed by
the user 2026-10-27 with three amendments; the design record stays in `RECONNECT_RESILIENCE.md` → R1d-f.

- **Acceptance (met):** a blip mid-battle → no second "new challenger", the move menu is live, the ladder pin
  unchanged (R1d-d); a blip with the reward choice open → the modal stays and is answerable, no second "new
  challenger". The reward choice is the one prompt a first battle reaches (by seed walk, as the R1d-a spec does);
  R1d-e's "intro logged once" for the recovery / move-replacement / evolution prompts stays pinned in Vitest
  (`reconnectReplay.test.ts`). *Amended 2026-10-27:* no grace timing — the cut transport is answered by SignalR's
  immediate (0 s) retry, so this blip never exercises the 60 s grace.
- **What changed:**
  - `BattleHub.DropConnection` cuts the transport with `Context.GetHttpContext()?.Abort()`; Dev Mode off → a
    `HubException` (the hub's equivalent of `DevController`'s 404), so production never offers it
    (`ARCHITECTURE.md` §2.7). *Amended 2026-10-27 after the first E2E run:* `Context.Abort()` closes with reconnecting
    forbidden (.NET 5+), so the client gave up and bounced to Title; aborting the HTTP context drops the socket like a
    network blip.
  - `useBattleHub` exposes `window.__cgHub` only when `E2E` is true (`testEnv.ts`): `drop()`, `reconnects` (counts
    `onreconnected`), `events` (every received event type); removed on effect cleanup. *Widened from `dropConnection`
    alone, ratified 2026-10-28:* `onreconnected` fires before the replay arrives, so the spec must see the replay land
    without sleeping.
  - Tests: C# `DevModeTests.DropConnectionCutsTheTransportOnlyUnderDevMode_NeverTheReconnectForbiddingHubAbort`; two
    scenarios in `reconnect.spec.ts` (opt-in), both run and passing by the user.
- **User decisions (2026-10-28, requirements-review):** seam widening ratified; the pin read moved after the move
  resolves (a read at replay arrival could precede the snapshot); a client VS-line check and a pin check in the reward
  scenario waived (the VS line is logged only for a replayed `BattleStarted`, which the spec proves was not sent; a
  sound pin read there has no move to sync on); the play-helper hang found along the way filed as a new §6 entry
  ("E2E play helper hangs when the move grid is left open").
- **Closed:** the replay-after-blip browser gap and the hook's receive-side (`OnBattleEvent` → `intakeEvent`) gap.
  **Still open:** the 60 s grace is unmeasured (rests on SignalR's 0/2/10/30 s schedule); measuring it needs the
  reconnects blocked for ≈42 s, a separate spec, not filed.
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** web + client test mode.
- **Moved on:** R1d-c's replay touch-points now have blip tooling to build on.

---

## §2 R1d-e — a blip no longer re-logs a replayed prompt's intro ✅ DONE (2026-10-27)

S, reliability (cosmetic); was §1 #7b / §2 "R1d-e". R1d-a replays the open prompt on every reconnect. After a blip the
client still held the modal, and `RecoveryOffered` / `MoveReplacementRequired` / `EvolutionOffered` expand into log
lines before their idempotent `SHOW_*`, so each blip wrote the intro again. Client only. Design confirmed by the user
2026-10-27; the design record stays in `RECONNECT_RESILIENCE.md` → R1d-e.

- **Acceptance (met):** a blip with one of those prompts open → its intro is logged once and the modal stays open and
  answerable; a refresh still shows the prompt; after an answer, a replay of that prompt (the accepted race) still
  shows it.
- **What changed:**
  - `replayDedupe.ts`: an arrival-order `openPrompt` tracker, set when one of the three events is accepted; a replayed
    event of the same type while it is set is skipped.
  - `answerPrompt.ts` `submitTrackedPromptAnswer` (called by `useBattleHub`) clears it at answer time; when the send is
    rejected and the modal is restored, `onRestore` re-arms it. `eventIntake.ts` carries the tracker.
  - Tests: Vitest in `replayDedupe.test.ts`, `answerPrompt.test.ts` and `reconnectReplay.test.ts` (whole replays
    through intake, reducer and the hook's answer path). The browser blip check is R1d-f's.
- **User decisions (2026-10-27):** the re-arm on a rejected send is ratified; the hook wiring gap was closed by
  extracting `submitTrackedPromptAnswer`; the at-most-one-open-prompt invariant (the skip compares event type, not
  payload) is documented, not keyed on payload.
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** client only.
- **Moved on:** R1d-f's "R1d-e first" dependency (the prompt-log assertion) is met.

---

## §2 R1d-d — a refresh keeps the route trail, node pin, boss framing and the lead's sprite ✅ DONE (2026-10-27)

M, reliability; was §1 #5 / §2 "R1d-d". After a refresh the region map held only the current biome, the ladder pin
was −1 mid-biome, a boss fight lost its trainer framing, and the on-field sprite and game-over card showed the
starter. Also fixed a pin bug R1d-a introduced (`RecoveryOffered`'s relative `+1` moved the pin on every replay of an
open Poké Center prompt) and the stale HP behind a mid-battle prompt. Design ratified by `/plan` 2026-10-26; the design
record stays in `RECONNECT_RESILIENCE.md` → R1d-d.

- **Acceptance (met):** a refresh at any point restores the full trail and pin, keeps boss framing, and shows the
  current lead's sprite; a blip changes none of these; a replayed Poké Center prompt leaves the pin on the Rest cap;
  a refresh behind a mid-battle prompt shows a fainted creature at 0 HP.
- **What changed:**
  - Engine: a required `BattleStarted.PlayerSpeciesId` (event, `MapEvent` projection, TS payload type).
  - `SignalRBattleEventEmitter` keeps the route and per-biome node facts and replays one absolute `RunMapSnapshot
    { routePath, nodesEntered, restReached, currentNodeKind }` transport notice (outside the event model, like
    `RunFaulted`) after the node plan and before `BattleStarted`; none for the legacy chain. On `CreatureFainted` it
    sets that creature's HP to 0 in the cached `TurnStarted`; on `CreatureSwitchedIn` it rewrites the cached
    `BattleStarted`'s player name, id and species (requirements-review finding).
  - Client: `MAP_SNAPSHOT` and `MAP_PIN_TO_REST` are absolute ordered steps (the Rest-cap fix closes the R1d-a
    double-advance); the reducer `playerSpeciesId` (set by `BATTLE_STARTED`, `SWITCHED_IN`, `LEAD_CHANGED`,
    `CREATURE_RENAMED`) feeds the `BattleCanvas` mount and the game-over card; the boss flag and the boss trainer
    name come from arrival-order inputs (`battle/bossTrainer.ts`); the hook's per-event bookkeeping is extracted to
    `battle/eventIntake.ts`.
  - Tests: C# in `SessionResumeTests` and `BattleIntegrationTests`; Vitest in the reducer, timeline, `bossTrainer`
    and the new `reconnectReplay.test.ts` (whole replays through `eventIntake`); E2E: a refresh-mid-biome pin scenario
    in `e2e/reconnect.spec.ts`, run only on request (rewritten after its first version failed: the pinned map overlays
    the controls, so it opens the map only to read the pin and closes it with its own button; unrun since).
- **User decisions (2026-10-27):** the boss framing after a refresh is the VS line only; the cached `TurnStarted`
  after a switch-in is stale only for an instant, accepted; out of scope: the Continue card (keeps its TODO §5 entry)
  and the blip log duplicates (R1d-e).
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** runtime only.
- **Moved on:** R1d-e and R1d-f's "R1d-d first" dependency is met.

---

## §2 R1d-a — an open blocking prompt is replayed on reconnect ✅ DONE (2026-10-26)

M, reliability; was §1 #5 / §2 "R1d-a". Ten prompts park the run on a `SignalRInput` handshake and none was cached, so
after a refresh or a blip the modal never reappeared, the server stayed parked, reconnect cancelled the abandon
timer, and the player could only QUIT. Design ratified by `/plan` 2026-10-26; the design record stays in
`RECONNECT_RESILIENCE.md` → R1d-a.

- **Acceptance (met):** refresh or blip with any of the ten prompts open → the modal reappears, is answerable, and
  the run continues; an answered prompt never reappears; a replayed shop shows the current balance.
- **What changed:**
  - Engine: `PromptEvent` abstract base record for the ten blocking prompts (`creaturegame/Combat/BattleEvents.cs`).
  - `SignalRBattleEventEmitter` caches the one open prompt and replays it last on reconnect. A shop's cached
    `ShopOffered` is rewritten on each `ShopItemPurchased` balance. `RunEnded` clears the slot; `CreatureFled` does
    not (the slot is already empty by then).
  - `SignalRInput.PromptAnswered` fires on the **run thread** once the run consumes an answer (after each await, and
    in `CloseShopIfLeaving` for the shop), never from the hub's `Set*` (that races the run's next emit and could
    wipe a follow-on prompt). `GameSessionManager` wires it to `emitter.ClearOpenPrompt`.
  - Client unchanged (`expandEvent` → `SHOW_*`).
  - Tests: `SessionResumeTests`, `SignalRInputTests`, `GameSessionLifecycleTests` (fake-clock harness), including
    the reflection guard that an 11th prompt cannot be forgotten. New `e2e/reconnect.spec.ts` (one reward-choice
    refresh scenario, run only on request); `attackUntilShowing` moved into `e2e/helpers.ts`.
- **User decisions (2026-10-26):** the shop E2E refresh scenario is **waived** (a shop with gold is a biome deep, so a
  browser walk is long and flaky; the replayed balance is pinned by the emitter test). Accepted: the stale battle HP
  behind a mid-battle prompt (`MoveReplacementRequired`, `SwitchInOffered`) after a refresh, which R1d-d's absolute
  snapshot fixes; and the answered-prompt replay race (a replay between the handshake completing and the run
  clearing the slot shows a modal whose answer is dropped).
- **Gen surface:** none. **Gen 1 source:** n/a (transport). **Data vs runtime:** runtime only.
- **Moved on:** the blip scenario and its `DropConnection` hub method go to R1d-c/d. R1d-d's "sequenced after R1d-a"
  dependency is met.

---

## §6 `GameSessionManager` connection lifecycle + the `RunFaulted` server half ✅ DONE (2026-10-26)

M, web host test coverage; was §1 #3 "Server test gaps". The abandon grace, the pending-session eviction TTL and the
run-loop `Task.Run` were covered by neither suite (wall-clock timers behind `IHubContext` + `Task.Run`). The §2
"`RunFaulted` server-half test gap" (nothing pinned `SendRunFaulted` or the catch-all call) was folded in here (user,
2026-10-26). Design and acceptance confirmed by the user 2026-10-26; no `/plan` (a web-host test seam, not a
generation seam).

- **Acceptance (met):** `tests/creaturegame.Tests/Integration/Web/GameSessionLifecycleTests.cs` (renamed from
  `AbandonTimerTests.cs`, which already covered the R1d-b timer race) drives each with `FakeTimeProvider`
  (`Microsoft.Extensions.TimeProvider.Testing` 9.0.0), no real waits:
  - a pending session evicted at the TTL, plus the strict boundary (aged exactly the TTL is kept);
  - a disconnected run abandoned after the grace;
  - a reconnect inside the grace cancels the abandon (the quirk);
  - a stale connection's detach ignored;
  - an unknown item id advancing the turn (answered as FIGHT with the first usable move);
  - a run whose loop throws reaches the connection as `RunFaulted`, `SendRunFaulted` called once, session dropped.
- **What changed:** `GameSessionManager` takes an optional `TimeProvider` (default `TimeProvider.System`) for the TTL
  and the grace. The grace timer is a `TimeProvider.CreateTimer` held in an `ActiveBattle` field (a natural fire
  disposes the timer and its cts). Test seams `ActiveBattleFor` and `ActiveBattle.RunTask` added.
- **Documented, not changed:** `ARCHITECTURE.md` §2.7 gained "Clock" and "Unknown item id" bullets (the why, the
  strict TTL boundary, the intended unknown-item fallback).
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** runtime/web.
- **Gates:** `format-gate` REFORMATTED then clean; fast suites green; sabotage-verified (three sabotages, each failed
  exactly its test). `requirements-review` raised three discrepancies, all ruled by the user 2026-10-26: keep and
  document the unknown-item fallback; keep and document the strict TTL boundary; the TODO staleness goes to
  `docs-cleanup`. `pr-review` PR-READY twice: the first run's two advisories (hold the root timer in a field; dispose
  timer and cts on a natural fire) were applied at the user's request; the second run's advisory "`CancelAbandon`
  never disposes its cts" (pre-existing, harmless) was **waived** by the user 2026-10-26.
- **Unblocks:** the R1d server tests (TODO §2) can reuse this harness.

---

## §3.2 Item `Cost` becomes the Gen 1 price; the run derives shop prices and rarity from it ✅ DONE (2026-10-25)

M, importer plus run layer; from V6. PokeAPI no longer serves item prices, so a full re-import failed the items stage
(`TODO_ARCHIVE.md` → "§3.2 PokeAPI dropped item prices") and `items.db` could not be regenerated. **User rulings:**
2026-10-17, option (a), Gen 1 prices as per-generation data plus the `ThenBy(Id)` tie-break; 2026-10-25, the design
below. Items are gated by the run's rarity rolls, so the shop price derives from the Gen 1 value but differs from it.

- **Acceptance (met):**
  - `items.db` holds pokered's prices: `ItemPriceDataContractTests` pins them, including the 0-priced PP items.
    `ItemMapper.Gen1Prices` (a layer-2 table by slug, `pokered data/items/prices.asm`) replaces PokeAPI's `cost`; a
    full re-import changed only the Cost column. `PokeApiItem.Cost` and the dead x-special alias were removed.
  - The shop price is `Gen 1 price ÷ 35`, with the existing depth lift and ±10% jitter. A `ShopCalculator` test pins
    the ordering: a pricier Gen 1 item never sells cheaper at the same depth, before jitter.
  - A 0-priced item (Ether, Max Ether, Elixir, Max Elixir) is loot only: never stocked in a shop, with a fixed
    rarity (Ether Rare, the other three Epic).
  - `RarityOf` bands on the Gen 1 price: Common ≤ 400, Uncommon ≤ 1200, Rare ≤ 2500, Epic above. Every
    `BattleStatBoost` item (the X items, Dire Hit, Guard Spec) is at least Uncommon. A `RarityOf` test pins one item
    per band, X Speed's floor and the 0-priced overrides.
  - The shop-affordability floor is `ShopCalculator.AffordabilityFloor`, the lowest price of the cheapest sellable
    Healing item (Potion ≈ 9 ₽), computed from the catalog since the check runs at biome entry, before stock is
    rolled. It replaced the fixed `MinItemPrice = 8` (`requirements-review` finding 1, user ruling 2026-10-25).
  - The starting bag is deterministic (`OrderBy(Cost).ThenBy(Id)`); a test pins it independent of row order.
- **Design:** the rarity weights are unchanged; only the price → band mapping moved. The divisor, bands, floors and
  overrides are run tuning, gen-invariant. Documented in `ENCOUNTER_DESIGN.md` §5.1, `DATA_IMPORT.md` §4.5,
  `GAME_LOOP.md` (Shop row) and `GENERATION_SEAMS.md` (the item-price table in the data-side list).
- **Gen surface:** `Cost` is per-generation data (`items.db` is per-gen content). **Gen 1 source:** `pokered
  data/items/prices.asm`: Potion 300, Antidote 100, Burn/Ice Heal 250, Full Heal 600, Revive 1500, X Accuracy 950,
  Dire Hit 650, Guard Spec 700, the PP items 0. **Data vs runtime:** both. **Quirk pinned:** Gen 1 never sold PP
  items, so they are loot only; Full Heal costs more than a single-status cure.
- **Folded in (user 2026-10-25): the §6 `ClearAllPools` flake** (S, found 2026-10-11). The pre-commit run for
  importer #4a failed twice in web tests (`EncounterFactoryMinLevelTests`, `EncounterFactoryGenerationProfileTests`)
  with `SQLite Error 5: unable to delete/modify user-function due to active statements`, thrown while a pooled
  connection was returned. *Reproduced 2026-10-25:* in the full `.\test.ps1 -Dotnet -Web` run, both pooled-WAL tests in
  `SqliteCheckpointTests` failed (one found no `-wal` file, one checkpoint wasn't blocked); the class passed alone and
  on a rerun. **Cause:** another class's process-wide `ClearAllPools()` (in `ItemsDbServiceTests`,
  `StatusConditionIntegrationTests`, `MigrationTests`, `LearnsetIntegrationTests` `Dispose`) closed the pooled writer
  other tests relied on, while xUnit ran classes in parallel. **Fix:** no test calls `ClearAllPools()`; the four
  temp-database classes open with `Pooling=False` (the `TempImportDatabases` precedent) and `SqliteCheckpointTests`,
  which needs pooling, clears only its own pool (`ClearPool`). 10 consecutive `.\test.ps1 -Dotnet` runs green.
- **Review:** requirements-review findings 1, 3, 4 fixed; finding 2 (the unsold-item rule keys on price, not
  category) accepted and filed as its own open `TODO.md` §3.2 entry. pr-review CHANGES-REQUESTED, all fixed (comment
  budget, the `GENERATION_SEAMS.md` item-price-table bullet, jitter constants, a rename, the `DATA_IMPORT.md` §4.4
  `Gen1Prices` mention).

---

## §3.2 Dev server reads a `-wal`-stale bin copy ✅ DONE (2026-10-19)

S, importer only; from V6. The databases run in WAL mode and the importer's last writes could sit in `*.db-wal` while
the build copies only the `.db` files, so the dev server read a stale copy. **Seen live 2026-10-18:** the Lickitung full
re-import left its writes in `pokemon.db-wal` (`git status` showed no change) until a manual
`PRAGMA wal_checkpoint(TRUNCATE)`; no data differed. User ruling 2026-10-17: every data change is a full importer re-run
(`MoDirectives/data.md` rule 1), so the mechanism is the importer's checkpoint on exit; no other writer is supported.

- **Acceptance (met):** `SqliteCheckpointTests` write through a pooled connection (the row stays in the `-wal`), run the
  flush, and assert the `-wal` is empty and a copy of the `.db` alone has the row. Also pinned: a missing database is
  skipped, an open read transaction makes `FlushAll` return false, a direct `Flush` on a missing path throws without
  creating a file (each sabotage-verified).
- **Design:** `SqliteCheckpoint` runs `PRAGMA wal_checkpoint(TRUNCATE)` on an unpooled `Mode=ReadWrite` connection per
  database; a busy row throws (SQLite reports a blocked checkpoint as a busy row, which `CommandTimeout` does not retry,
  so it fails at once and does not wait). `Program.Main` flushes all three databases after `RunAsync`, so every exit path
  (each subcommand, a failed or aborted run) is flushed; a failed flush makes the exit code 1. Rejected: also copying
  `*.db-wal` (a stale bin `-wal` can outlive a fresh `.db`) and `journal_mode=DELETE`. Documented in `DATA_IMPORT.md`
  §5.6 "WAL checkpoint on exit" (the §6 WAL bullet points to it).
- **Gen surface:** none. **Gen 1 source:** n/a (tooling). **Data vs runtime:** importer only. **Dependencies:** none.
- **Directive change (user-agreed 2026-10-18):** `ClaudeDirectives/data.md` rule 2 (flush SQLite MCP writes) retired, the
  importer being the only supported writer; rules renumbered.
- **Review:** format PASS; test-runner PASS (1906 .NET, tsc, 335 Vitest); requirements-review 4 discrepancies, all fixed
  by user ruling (stale §6 bullet rewritten; failure path tested; a blocked checkpoint stays exit 1 and is documented;
  out-of-repo memory pointers fixed); pr-review CHANGES-REQUESTED (1 blocking, 1 recommended, 2 advisories): C1 (the
  documented 30 s wait never happened) fixed by dropping `timeoutSeconds` and the claim, R1 (stray line break) fixed, A1
  (`Flush` could create an empty db) fixed with `Mode=ReadWrite` + test, A2 (`Main`'s exit-code line untested) accepted
  by the user; no second pr-review run (user ruling).

---

## §3.2 PokeAPI dropped item prices; the importer silently wrote `Cost` 0 ✅ DONE (2026-10-18)

S, importer only; found 2026-10-18. A full re-import (for the Lickitung fix) set all 26 `items.db` costs to 0 and still
reported "Import Complete!": `/item/potion/` now has no `cost` field, only `"prices": []`. `items.db` was restored to its
committed import (user ruling 2026-10-18), so the shipped data is intact.

- **Acceptance (met):** an item whose PokeAPI response has no usable price (missing or negative `cost`) fails the items
  stage (reported url, exit 1) instead of importing; a test serves an item without `cost` and asserts the failure
  (`ImportFailureReportingTests`), and mapper tests keep a real 0 and reject a negative cost.
- **Design:** `PokeApiItem.Cost` became `int?` (a plain `int` reads a missing field as 0); `ItemMapper.MapToItem` throws on
  a null or negative cost, which the items stage's existing catch reports as a failed url. A 0 is not the signal: Gen 1's
  PP items and Master Ball cost 0. Tests: `ImportFailureReportingTests`, `ItemImportTests`,
  `ImportSaveFailureIsolationTests` (fixtures given a cost). `DATA_IMPORT.md` §4.5 states the rule.
- **Gen surface:** none for the check; the prices themselves are per-generation data under the open Item `Cost` entry.
  **Gen 1 source:** pokered `data/items/prices.asm`: `MASTER_BALL` (line 3) and `ETHER`/`MAX_ETHER`/`ELIXER`/`MAX_ELIXER`
  (lines 82-85) are `bcd3 0` (verified 2026-10-18). **Data vs runtime:** importer only.
- **Follow-up shipped 2026-10-25:** "§3.2 Item `Cost` becomes the Gen 1 price" (above) added the pokered price table,
  so a full re-import works; this check is now the table-coverage guard.
- **Review:** format PASS; test-runner PASS (1902 .NET, tsc, 335 Vitest); requirements-review 3 discrepancies, all fixed
  (entry headline/design merged, prices.asm cite added, negative cost also rejected); pr-review PR-READY with 2
  advisories: A1 (`DATA_IMPORT.md` caveat contradicted the new rule) fixed; A2 (an import-level negative-cost case)
  waived by the user 2026-10-18, since the mapper test covers the same throw and catch.

---

## §6 E2E: `attackUntil` stalls on unanswered run prompts ✅ DONE (2026-10-18)

S, test code only; found 2026-10-18. `endless-chain.spec.ts` "a run ends when the player faints" failed with the
acquisition offer standing: the older play loop `attackUntil` (`e2e/helpers.ts`, behind `playToRunEnd` /
`playToNextEncounter` / `attackUntilLog` / `reachLog`) cleared only the Shop and the reward choice, and an unseeded run
gets the offer by chance.

- **Intent and acceptance:** `attackUntil` answers the same between-node prompts as `playCurrentRunUntil` (declines the
  draft, answers the nickname, keeps the lead, heals at the Poké Center, leaves the Shop, takes the reward, picks a
  biome) through one shared prompt helper. Declining keeps a party of one, so the specs' single-creature assumptions hold.
- **Gen surface:** none. **Gen 1 source:** n/a. **Data vs runtime:** test code only. **Quirk:** n/a. **Dependencies:** none.
  **Gates:** test-only, so no review chain.
- **Scope added 2026-10-18 (from the full E2E run; user-confirmed):** `answerRunPromptIfPresent` returns true for every
  prompt it answers, the Shop, reward and biome choices included, so no loop fights in a pass where it cleared one
  (`encounter-map` fought battle 2 in the same pass as battle 1's reward pick). It also answers the forced send-in with
  the first live creature (`switchIn` policy; `forced-switch.spec.ts` passes `leave`), so a seed walk whose lead faints
  moves on instead of hanging (`voluntary-switch` timed out on it). `e2e/README.md` notes the shared helper.
- **Acceptance (extended), met 2026-10-18 (user run):** `.\e2e.ps1 -Spec endless-chain`, `encounter-map`,
  `voluntary-switch` and `forced-switch` all passed.

---

## §5 Battle log capped at 1000 lines ✅ DONE (2026-10-18)

S, client runtime, no gen surface, no Gen 1 source; reproduced 2026-10-17 in §7.6 V12 (`battleReducer.ts` appended and only
`initialState` set `log`, so it never reset, not even per encounter; a scratch Vitest kept 5,000 of 5,000 lines).
**User ruling 2026-10-17:** *N* = 1000. **Acceptance:** a reducer test pins that the log holds at most *N* lines and drops
the oldest first. The companion claim (the whole `BattleScreen` re-renders on every dispatch) was read-confirmed; its cost
in a long run stays needs-runtime (unmeasured).

`battleReducer.ts` exports `LOG_CAP` (1000) and slices the log to the newest 1000. **Scope addition, waived by the user
2026-10-18:** `LogEntry` gains a stable `id` and `BattleScreen.tsx` keys the lines by it, because index keys would shift and
re-render all 1000 lines on every append once the cap is reached. Tests: the LOG reducer test now carries ids, and a new cap
test asserts the oldest line goes first. All 10 E2E specs that read `.battle-log` were read: none waits on a line older
than 1000, so E2E was not run. `.\test.ps1 -Dotnet -Web` tsc PASS, Vitest 335/335.

---

## §3.2 Lickitung wild in Yellow ✅ DONE (2026-10-18)

S, data (seeder plus full re-import); from V6's `requirements-review` 2026-10-11. The availability type is never shown; its
only reader is the wild pool (`EncounterFactory.cs:311`, `:473`, any version's `Wild` row). Lickitung had `Trade` in all
three versions, so it could not appear as a wild enemy. **User ruling 2026-10-17:** fix Lickitung only; the other Yellow
corrections and the evolve-only rule have no in-play effect (settled in `TODO.md` §9). **Acceptance:** Yellow Lickitung
`Trade` → `Wild`, pinned by a seeder test, and a full importer re-run changes only that `pokemon.db` row (diffed vs `HEAD`).
**Gen 1 source:** pokeyellow `data/wild/maps/CeruleanCaveB1F.asm` (LICKITUNG 55/50); `data/events/trades.asm:18`
(`npctrade LICKITUNG, DUGTRIO`) trades it away.

`GameAvailabilitySeeder` drops the Yellow Trade override (Lickitung now follows the Farfetch'd pattern, Yellow → Wild).
`GameAvailabilitySeederTests.YellowHasTheLinesItsWildTablesInclude` gains `InlineData(108)` (failed first, then passed).
Full importer re-run: the `pokemon.db` row diff vs `HEAD`, ignoring the surrogate Id, is exactly (108, yellow) Trade → Wild.
`GAME_AVAILABILITY.md` updated (Yellow special-obtainment row and the non-wild table note).

**Upstream drift from the same re-run (user rulings 2026-10-18):** `items.db` was restored to `HEAD` because PokeAPI dropped
item `cost` (all costs imported as 0); filed as the §3.2 "PokeAPI dropped item prices" entry (since shipped, archived
under that name), and the Item `Cost` entry marked urgent. `moves.db` Struggle `EffectChance` 10 → null accepted (inert: Struggle is built in code at
`Creature.cs:35-43`). The re-run also reproduced the `-wal` staleness bug (writes stayed in `pokemon.db-wal` until a manual
checkpoint); recorded as evidence on the open `TODO.md` §3.2 `-wal` entry. Review: format PASS; .NET 1898/1898, tsc PASS,
Vitest 335/335; requirements-review 2 discrepancies (stale `GAME_AVAILABILITY.md`, fixed; id scope, waived); pr-review
CHANGES-REQUESTED 1 (the same doc fix, done).

---

## §5 Type-badge contrast ✅ DONE (2026-10-18)

S, client styling, no gen surface, no Gen 1 source, no quirk; reproduced 2026-10-17 in §7.6 V13 (computed WCAG: 13 of 18
badges below 4.5:1, 7 at or under 2.5:1: Ice 1.85, Rock 1.99, Fire 2.07, Bug 2.13, Fairy 2.18, Flying 2.38, Grass 2.39).
**User ruling 2026-10-17:** darken the failing backgrounds, keep white text and each type's hue; every `typeColor()`
consumer (map glyphs, chips) darkens with them. **Acceptance:** a Vitest test asserts every `TYPE_COLORS` pair is at
least 4.5:1.

`TypeBadge.tsx`: 13 backgrounds darkened in OKLCH (same hue, lower lightness, chroma trimmed to sRGB) to about 4.6:1
with white text. Ground (`#a14504`) and Psychic (`#b22f3c`) go to about 6.2:1 because at equal lightness Ground matched
Fire and Psychic crowded Fighting (chosen from a rendered swatch comparison). `TYPE_COLORS` is now exported.
`TypeBadge.test.ts` asserts every pair at 4.5:1 or more (sabotage-verified: fails with Fire's old colour).

**Deviation from the entry's acceptance:** the entry said "computes white on every `TYPE_COLORS` entry"; Electric keeps
its existing dark `#333` label (already 8.48:1; yellow dark enough for white text turns olive), so the test checks each
pair's actual text colour. This matches the ruling's intent (the 13 failing white-label badges).

Checked on the dev stack: starter-screen badges and route-map biome chips render clearly. `.\test.ps1 -Web` tsc PASS,
Vitest 334/334. Styling only: no requirements-review / pr-review, no C# so no format-gate. Method and the Ground/Psychic
choice recorded in `GENERATION_PROFILE.md` (Kanto Sage colour budget, "Type badges").

---

## §4.6 Stat stages in the dev enemy overview ✅ DONE (2026-10-18)

S, web DTO plus client, no gen surface (stages are gen-invariant here), no quirk; DoR drafts confirmed by the user
2026-10-18. **Acceptance:** with Dev Mode on, the enemy overview lists each non-zero stage, and with it off the DTO
carries none.

`PlayerOverviewDto` gains an optional `IReadOnlyList<StageRow>? Stages = null` and a `StageRow(string Stat, int Stage)`
record with `NonZeroOf(StatStages)`. `DevController.GetEnemy` (404 when Dev Mode is off) is the only setter
(`From(...) with { Stages = ... }`), so player overviews always carry null. Frontend: `types/PlayerOverview.ts` gains
`StageRow` and `stages: StageRow[] | null`; the `CreatureOverview.tsx` STATS tab renders a "<Stat> stage ±N" row per
non-zero stage using the existing stat-row classes; `utils/format.ts` gains `formatStage`.

Tests: `DevModeTests.EnemyEndpointListsOnlyTheFoesNonZeroStages` (new), the existing enemy-endpoint test asserts an
empty list for an untouched foe, `PlayerOverviewDtoTests.From_LeavesStagesNull_EvenWithStagesInPlay`, Vitest
`formatStage`. Not checked in a browser (a seeded run can't force the foe to use a stat move); the server test covers
the payload and tsc covers the rendering. Wiring only: no requirements-review / pr-review.

---

## §4.4 `StatStageMoveEvaluator.StageOf` → `Stages.Of` ✅ DONE (2026-10-18)

**Was** the "`StageOf` half" of the `Attributes` Special split entry in `TODO.md` §4.4 (the Special split itself stays
open there). S, runtime only, no gen surface, no quirk; DoR drafts confirmed by the user 2026-10-17; origin was a
`pr-review` advisory (2026-10-14).

`StatStageMoveEvaluator.Score` in `creaturegame/Combat/Ai/MoveEvaluators.cs` now reads `subject.Battle.Stages.Of(effect.Stat)`;
the private `StageOf` switch (a line-for-line copy of `StatStages.Of`) is deleted, so the AI can't drift from the engine
when SpAtk/SpDef stages land. New test `MoveEvaluatorTests.StatStage_LoweringAFlooredFoeStatIsPenalised` (foe Defense at
-6, a -1 Defense move scores below 0) closes a pre-existing coverage gap; sabotage-verified (failed with the floor check
at -7).

**Review record.** format-gate PASS; `.\test.ps1 -Dotnet` 1895/1895. requirements-review: acceptance met, one docs
discrepancy (this TODO update). pr-review PR-READY, 0 changes requested; its floored-foe advisory was written at the
user's request.

---

## §3.2 Importer hardening follow-ups — species + learnset as one unit; empty generation list ✅ DONE (2026-10-18)

**Was** the two candidates left open by "§1 #4 Importer hardening — step #4e" (the `TODO.md` §3.2 "Importer hardening
follow-ups" block, now removed). Both S, importer only, no `*.db` change, no gen surface, no central method; DoR drafts
confirmed by the user 2026-10-17.

**Species row and its learnset as one unit (found in #4d review).** `FetchPokemonDataByUrl` in
`PokeApiConnector/PokeAPI/PokemonImport.cs` now runs the species-row save, the learnset delete and the insert in one
transaction; `ImportLearnset` no longer opens its own (SQLite can't nest). A failed learnset therefore leaves the old
species row and the old learnset, and the species is reported failed. Test:
`LearnsetImportSafetyTests.AFailedLearnsetInsert_KeepsTheOldSpeciesRowAndLearnset_ReportsTheSpecies_AndTheNextSpeciesStillImports`
(renamed; now also asserts the old species row survives; failed against the old code). `DATA_IMPORT.md` §4.6 updated.

**Empty-but-parseable generation list (found in #4a review).** User ruling 2026-10-17: an empty list is a failure.
Scope corrected by the user 2026-10-18 from moves/items to moves/species (the item import loops over a fixed roster and
has no generation list). `MoveImport.FetchMovesByGeneration` and `PokemonImport.FetchPokemonByGeneration` collect the
non-null urls and report the generation url as the sole failure when none remain. Tests in
`ImportFailureReportingTests`: `Moves_/Species_AnEmptyGenerationList_IsReported` (failed first, then passed) and
`Moves_/Species_AGenerationListWithNoUsableUrl_IsReported` (added after requirements-review; not run against the
pre-fix code). `DATA_IMPORT.md` index-then-detail paragraph and §5.6 "never a quiet run" updated.

**Review record.** format-gate PASS; `.\test.ps1 -Dotnet` 1894/1894. requirements-review raised 2 discrepancies
(a null-url-only list still reported clean; the empty-list rule was documented only in §5.6); the user ruled fix both,
done. pr-review PR-READY, 0 changes requested, 1 recommendation: test the third documented shape (the generation
response has no list at all, e.g. `{}`, which takes the separate `?.moves` / `?.pokemon_species` null path).
**Waived by the user 2026-10-18** ("the test has already eaten too many resources and it's a tiny risk"); recorded in
`TODO.md` §9.

---

## §7.3 Dead code: `AttackService` unused methods ✅ DONE (2026-10-17)

`AttackService.GetRandomAttackAsync`/`GiveDefaultMoveAsync`/`GiveRandomMoveAsync` had no callers anywhere in the repo
(flagged in Repo-sweep R1 batch 5; `GetRandomAttackAsync` also used `Skip` without `OrderBy`). Deleted the three
methods, their "no callers (dead code)" comment and the now-unused `using creaturegame.Combat;` /
`using creaturegame.Creatures;` in `creaturegame/DB/AttackService.cs`. DoR (S, drafts confirmed 2026-10-17):
acceptance = methods and comment deleted, build and fast suites green; no gen surface; runtime, removal only; no
quirk; no dependencies. Gates: format-gate pass, `.\test.ps1 -Dotnet` green, requirements-review MET, pr-review
PR-READY.

---

## §7.6 V16 — full Gate 1 audit ✅ DONE (2026-10-17)

**Was** `TODO.md` §1 #11 and the §7.6 V16 slice (user 2026-10-11: after V15, audit every open entry in §1–§7 against
the seven `DEFINITION_OF_READY.md` items). Docs only: no code, no data; `docs-cleanup` was its only gate. With V16
done the whole §7.6 verification pass (V1–V16, §1 #2) is complete, so §1 #2 and §1 #11 closed with it.

**What it did.**
- Added an inline **DoR (V16)** marker to every open entry in §1–§7, with drafted text for each gap; non-items are
  marked as such. **The inline markers are the standing audit and stay in `TODO.md`; the table below is the
  2026-10-17 snapshot, and where they differ the marker wins.**
- Result: no entry is ✅ Ready as written; six become Ready once the drafted text is confirmed (marked ★).

**New facts found during the audit.**
- **Roar/Whirlwind open question rewritten as a source-confirmed entry** (`TODO.md` §3.1 "Roar/Whirlwind: the
  scared-off side still acts"). pokered `MainInBattleLoop` returns on `wEscapedFromBattle` (`core.asm:419-421`,
  `:430-432`, `:443-445`, `:457-459`), and `SwitchAndTeleportEffect` (`effects.asm:814-838`) has the wild-battle level
  roll. Ours: no flee check in the action loop (`Battle.cs:183-209`, the gate runs at `:316-319`) and an unconditional
  success (`MoveEffects.cs:520-548`). §8 Roar row updated.
- **Duplicate merged:** the §3.2 "AI stat-down 25% fail" line was the same claim as §3.1 "Smaller Gen 1 gaps III"
  (`effects.asm:549-554`); §3.1 holds the audit.
- Damage-core line cites refreshed; the `Battle` constructor parameter count corrected to 15.
- §8 gained two rows: empty generation list in the importer; client-chosen run `Seed`. §1 got the stale R1d-a "three
  decisions" pointer fixed, and #3 notes the drafted `TimeProvider` design.

**Entries retired at the audit** (finished or decided, so out of the open list):
- *§5 "Level-up panel covering the nameplate"* — fixed; the full record is in the "Repo-sweep R1" batch (R3 item).
- *§3.2 "Balance flag — every species' BST changed (2026-10-03)"* — decided 2026-10-06, ruling in `TODO.md` §9 ("BST
  tier bands stay as they are"). Text as it stood: BST feeds `EncounterSelector.Bst`/`PickByBst`, the strength tiers
  (×0.85/1.10/1.20) and `ScaleTargetBst`, so enemy pool bands shift and the starter picker's BST display changed (e.g.
  Venusaur 425); base experience also dropped sharply for some species (Chansey 395→255, Mew 270→64). The tier
  offsets were tuned against modern numbers. Seeded E2E specs may land on different encounters. Decided 2026-10-06
  (user): keep the current tier bands, no retune — the full E2E run that day was 36/38 with no failure attributable to
  the bands; reopen only if playtests show difficulty spikes or lulls.

### The V16 audit summary (snapshot, 2026-10-17)

**V16 audit summary (2026-10-17).**
- **Key:** columns 1–7 are the DoR items (intent and acceptance · design · gen surface · Gen 1 source · data vs
  runtime · quirk · dependencies). ✅ answered · **d** a gap with drafted text to confirm · ✗ a gap needing a
  decision, design or investigation · – n/a.
- **Result:** no entry is ✅ Ready as written. Six become Ready once you confirm the drafted text (marked ★).
- **Not items (left unaudited, each marked inline):** the §2 test plan, the §3.2 aside (since moved to a §7.3 watch item), the balance flag, `save.db`
  (declined), Stage 5, the Phaser deferral, `data-testid`, visual regression, player species (covered by R1d-d), the
  level-up panel note, the flake watch, and the §7.3 watch items.

| Entry | 1 | 2 | 3 | 4 | 5 | 6 | 7 | Next step |
|:--|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:--|
| §2 R1d-a prompt replay | ✅ | ✗ | ✅ | ✅ | ✅ | ✅ | ✅ | Short server `/plan` |
| §2 R1d-c second tab | ✅ | ✗ | ✅ | ✅ | ✅ | ✅ | ✅ | `/plan` + §8 policy |
| §2 R1d-d refresh snapshot | ✅ | ✗ | ✅ | ✅ | ✅ | ✅ | ✗ | `/plan` + §8; after R1d-a |
| §2 `RunFaulted` server half | d | ✅ | ✅ | ✅ | ✅ | ✅ | d | Fold into §6 GSM lifecycle |
| §3.1 Damage/accuracy core | ✗ | ✗ | ✗ | ✗ | ✅ | ✗ | ✅ | Verify slice, then split |
| §3.1 `CanAct` status order | ✅ | ✗ | ✗ | ✅ | ✅ | ✅ | ✅ | Design pass |
| §3.1 Replacement frees trapped foe | ✅ | ✗ | ✗ | ✅ | ✅ | ✅ | ✅ | Design pass (with `CanAct`) |
| §3.1 Confusion self-hit | d | ✗ | d | ✅ | d | ✅ | ✗ | §8 Reflect decision |
| §3.1 Mist, thaw, Leech Seed | d | ✗ | d | ✅ | d | d | ✗ | Split; Leech Seed after §4.2 |
| §3.1 XP participant split | d | ✗ | d | ✅ | d | d | d | Design (touches `Battle`) |
| §3.1 Foe stat-down 25% fail (merged) | d | ✅ | d | ✅ | d | d | ✗ | §8 decision |
| §3.1 Substitute vs sleep/paralysis | ✅ | ✗ | ✗ | ✅ | d | d | d | Design pass |
| §3.1 Disable countdown | ✅ | ✗ | ✗ | ✅ | d | ✅ | ✗ | Design pass (with `CanAct`) |
| §3.1 Roar/Whirlwind | d | ✗ | ✗ | ✅ | d | d | ✗ | §8 go-ahead, then design |
| §3.2 Item descriptions | d | ✅ | d | d | d | d | d | Confirm drafts |
| §3.2 Failed OHKO message | d | ✗ | d | ✅ | d | d | d | Design (central) |
| §3.2 Struggle accuracy | d | ✗ | d | d | d | ✅ | d | Left as filed (ruling) |
| §3.2 Empty generation list | ✗ | ✗ | d | – | d | ✗ | d | §8 decision |
| §3.2 Species + learnset one unit ★ | ✅ | ✅ | d | d | d | ✅ | d | Confirm drafts |
| §3.2 Yellow labels | ✅ | ✗ | ✅ | ✅ | ✅ | ✅ | ✅ | §8 rule decision |
| §3.2 `-wal` staleness | ✅ | ✗ | ✅ | ✅ | ✅ | ✅ | ✅ | §8 mechanism decision |
| §3.2 Item `Cost` | ✅ | ✗ | ✅ | ✅ | ✅ | ✅ | ✅ | §8 balance decision |
| §4.1 Catch | d | ✗ | ✗ | ✗ | ✅ | ✗ | ✅ | Verify formula, `/plan` |
| §4.1 Stone evolutions | d | ✗ | ✅ | d | d | d | ✗ | Acquisition design |
| §4.2 Progressive difficulty | ✗ | ✗ | ✅ | ✗ | ✅ | ✗ | d | `/plan` |
| §4.2 End-of-turn residual | d | ✗ | ✅ | ✅ | d | d | ✗ | §8 timing, `/plan` |
| §4.2 Per-area encounter floor | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | §8 decision |
| §4.2 Version-aware pool | d | ✗ | d | – | d | ✗ | ✗ | Blocked: no version selector |
| §4.2 Enemies evolve | d | ✗ | ✅ | ✗ | d | ✗ | ✗ | Product call |
| §4.3 4d+ catalog | ✗ | ✗ | ✅ | – | ✅ | – | ✅ | Mini-plan per surface |
| §4.3 `Modal.tsx` CSS wart ★ | d | ✅ | d | – | d | d | d | Confirm drafts |
| §4.3 Level-up panel follow-ups | ✗ | ✅ | ✅ | ✗ | ✅ | ✗ | ✅ | Verify at pokered |
| §4.4 Gen 2 data model (6 entries) | ✗ | ✗ | ✅ | – | ✅ | ✗ | ✗ | Gen 2 sprint `/plan` |
| §4.4 `StageOf` → `Stages.Of` ★ | d | ✅ | d | – | d | d | d | Confirm drafts, own entry |
| §4.5 Move animations | d | ✗ | d | – | d | ✗ | ✗ | `/plan` |
| §4.5 Text feel | d | ✗ | ✅ | d | d | ✗ | d | `/plan` |
| §4.5 Sprite FX | ✗ | ✗ | ✅ | – | ✅ | ✗ | ✅ | Joint sketch session |
| §4.5 Escape = B-cancel | d | ✅ | d | ✗ | d | d | d | Cite pokered, confirm drafts |
| §4.6 `ConsoleInput` | ✗ | ✗ | ✅ | – | ✅ | – | ✗ | Host question; low priority |
| §4.6 Dev stat stages ★ | d | ✅ | d | – | d | d | d | Confirm drafts |
| §4.6 Dev Mode next features | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | Pick one candidate |
| §4.6 Agent profiles → skills | ✅ | ✗ | ✅ | – | ✅ | ✅ | ✅ | Three design questions |
| §4.7 User docs (3 entries) | ✗ | ✗ | d | – | ✅ | – | ✅ | Scope each |
| §5 Modal accessibility | d | ✅ | d | – | d | d | d | Confirm drafts; E2E route needs your run |
| §5 Battle log cap | ✗ | ✅ | ✅ | – | ✅ | ✅ | ✅ | Your *N* |
| §5 Transform scale pulse | ✗ | ✅ | d | – | d | d | d | Reproduce first |
| §5 Type-badge contrast | ✗ | ✅ | ✅ | – | ✅ | ✅ | ✅ | Your palette call |
| §5 Map peek | ✗ | ✅ | ✅ | – | ✅ | ✅ | ✅ | Your layout call |
| §6 CI E2E step | d | ✗ | ✅ | – | ✅ | ✗ | d | Design with §7.1 fast-suite CI |
| §6 GSM lifecycle | d | ✗ | ✅ | – | ✅ | d | ✅ | Clock design (`TimeProvider`) |
| §6 `voluntary-switch` slow | d | ✅ | ✅ | – | ✅ | – | ✗ | Investigate |
| §6 `evolution.spec` nameplate | d | ✅ | ✅ | – | ✅ | – | ✅ | Your E2E go-ahead |
| §6 `ClearAllPools` flake | ✗ | ✅ | ✅ | – | ✅ | – | ✅ | Reproduce |
| §6 Tighten two specs | d | ✅ | ✅ | – | ✅ | – | ✗ | Your E2E go-ahead + cadence seed |
| §6 Dedup test helpers | d | ✅ | ✅ | – | ✅ | – | ✗ | Your E2E go-ahead (C# half could split) |
| §7.1 Fast suites before deploy | d | ✗ | ✅ | – | ✅ | ✗ | ✗ | Design with §6 CI E2E |
| §7.1 `-StartStack` leak (Part A) | ✗ | ✅ | ✅ | – | ✅ | – | ✅ | Parked: your reproduction |
| §7.1 Pre-commit hook (2 entries) | d | ✗ | ✅ | – | ✅ | ✗ | ✅ | Own entries |
| §7.1 Abuse protection | ✗ | ✗ | ✅ | – | ✅ | ✗ | ✅ | Your numbers + UX call |
| §7.1 Client-chosen seed | ✗ | – | – | – | – | – | – | §8 decision |
| §7.2 npm audit | d | ✅ | ✅ | – | ✅ | – | ✗ | Re-run audit; your E2E go-ahead |
| §7.3 Dead `AttackService` code ★ | d | ✅ | d | – | d | d | d | Confirm drafts |
| §7.4 Gen 2+ claims audit ★ | d | ✅ | ✅ | ✅ | ✅ | d | ✅ | Confirm drafts (~60–100k tokens) |

### The §7.6 pass as a whole (moved from `TODO.md` §7.6 on closing)

Heading was "7.6 Verification pass over the unverified findings (§1 #2, Ready ✅ 2026-10-10)".

Done as **tiny slices, verify then fix** (user rulings 2026-10-10): each slice verifies its claims, then fixes the
confirmed ones in the same slice, one greenlight and one commit per slice.

**Two phases per slice:**
1. **Verify** (read-only): every claim gets a verdict tag and evidence (below).
2. **Fix** — only for a confirmed finding that is **S-size and touches no central method** (`AttackAction`,
   `Battle`, `DamageCalculator`) and needs no user decision. Before any code, the slice writes a **mini-DoR per
   fix** (acceptance · quirk the test asserts · gen-variable surface · any slice-specific line) and gets the
   greenlight (Gate 1). Anything larger, central or needing a decision gets its own TODO entry instead and stays
   open.

**Shared DoR (every slice):**
- **Acceptance (verify):** every claim in the slice carries a verdict tag and its evidence, and none is left
  *unverified*. The main session re-checks every **refuted** verdict and at least one **confirmed** verdict.
- **Acceptance (fix):** per the fix's mini-DoR, with a test that fails before and passes after (or a recorded
  manual reproduction where the mini-DoR says so).
- **Design:** no `/plan` needed (a process item).
- **Gen-variable surface:** none for the pass itself. Each engine verdict states whether its eventual fix is
  gen-variable (a seam) or gen-invariant.
- **Gen 1 source:** `pret/pokered`. `GEN_DIFFERENCES.md` and code comments are never accepted as evidence.
- **Data vs runtime:** verify is neither (reproductions run in a throwaway scratch clone, never committed); a fix
  states its own boundary in its mini-DoR.
- **Quirk to guard:** a reading is not a reproduction. **read-confirmed** stays distinct from **reproduced** or
  **source-confirmed** (§1 #1 Part A was marked "verified" by reading and did not reproduce).
- **Dependencies:** none. **Gates:** verify-only slice → `docs-cleanup` only. A slice with fixes → the full
  sequence (`format-gate` → `test-runner` → `requirements-review` for battle/stat/move work → `pr-review` for
  product code → `docs-cleanup`). `pr-review` is recommended per slice by its size; the user decides each time
  (user ruling 2026-10-10).

**Verdict tags:**

| Tag | Meaning |
|:--|:--|
| **reproduced** | Shown by running something (a throwaway test or script in a scratch clone). |
| **source-confirmed** | A Gen 1 claim matched against a cited pokered file:line, plus our code file:line. |
| **read-confirmed** | Code path traced, file:line at a named commit, nothing run. The weakest tag. |
| **refuted** | Wrong, with evidence. Removed from TODO, one line added to §9. |
| **needs-runtime** | Needs a browser, E2E or Fly run. Stays in TODO with the tag, handed to the user. |

**Write-back:** results go inline in the claim's own section, with refreshed line numbers and a cost if it changed.

**Out of scope:** the §3.1 damage/accuracy core (§1 #8), the §7.4 Gen 2+ audit (its own item), and items awaiting
a decision (Roar/Whirlwind, the BST bands).

**Slices** (the extra DoR line, where one applies, is in the last column):

| # | Claims (section) | Evidence route | Slice-specific DoR |
|:-:|:--|:--|:--|
| V1 | Verify ✅ and fix ✅ 2026-10-10 — record in `TODO_ARCHIVE.md` → "§7.6 V1 — backend session edges" | — | — |
| V2 | Verify ✅ and fix ✅ 2026-10-11 — record in `TODO_ARCHIVE.md` → "§7.6 V2 — CI/deploy hardening" (end-to-end proof: `v0.1.9-rc.1` deployed green 2026-10-17 on the pinned action and the read-only token; `v0.1.8-rc.1` failed 2026-10-13 before any Fly release was created, cause not recoverable, likely transient) | — | — |
| V3 | Verify ✅ and fix ✅ 2026-10-11 — record in `TODO_ARCHIVE.md` → "§7.6 V3 — public endpoints"; limits + idle timeout → the low-priority abuse-protection entry in §7.1; forwarded headers + exhaustion → §9 (Fly-side health check is off by default, `FLY_HEALTH_CHECK` repo variable; observable on an RC deploy only once switched on) | — | — |
| V4 | Verify ✅ and fix ✅ 2026-10-11 — record in `TODO_ARCHIVE.md` → "§7.6 V4 — scripts and logging"; Dockerfile items → §9 | — | — |
| V5 | Verify ✅ 2026-10-11 (verdicts in TODO_ARCHIVE.md → "§1 #4 Importer hardening — step #4e": 4 read-confirmed, 1 refuted, 1 partly refuted). No in-slice fixes — all needed a test seam → shipped as §1 #4, archived | — | — |
| V6 | Verify ✅ and fix ✅ 2026-10-11 — record in `TODO_ARCHIVE.md` → "§7.6 V6 — importer/data lows"; `-wal`, item `Cost` and the Yellow-label findings → their own §3.2 entries | — | — |
| V7 | Verify ✅ and fix ✅ 2026-10-11 — record in `TODO_ARCHIVE.md` → "§7.6 V7 — gate order and battle-item reuse"; the roll-order verdict → shipped, `TODO_ARCHIVE.md` → "Gen 1 roll order in `AttackAction`" | — | — |
| V8 | Verify ✅ 2026-10-12 — all four confirmed (1 source-confirmed, 3 reproduced); record in `TODO_ARCHIVE.md` → "§7.6 V8 — turn-order/status edges". No in-slice fixes (central methods + a seam question) → two §3.1 entries, both ✗ not Ready | — | — |
| V9 | Done ✅ 2026-10-12 — all four reproduced; Psywave max, binding odds, Stat Exp fixed; record in `TODO_ARCHIVE.md` → "§7.6 V9 — smaller Gen 1 gaps I"; confusion self-hit → its own §3.1 entry | pokered + code; scratch test | Gen 1 source per claim |
| V10 | Done ✅ 2026-10-12 — all six confirmed; trainer XP, Transform crit Speed, Substitute-at-cost fixed; record in `TODO_ARCHIVE.md` → "§7.6 V10 — smaller Gen 1 gaps II"; Mist/thaw/Leech Seed and the XP split order → their own §3.1 entries | pokered + code; scratch test | Gen 1 source per claim |
| V11 | Done ✅ 2026-10-14 — claim 1 read-confirmed, claims 2–4 reproduced; AI weights (type-immune status, secondary-chance scaling), `MoveTurnChoice` validation and `Biome.cs` map connectivity fixed; record in `TODO_ARCHIVE.md` → "§7.6 V11 — seam leak, AI weights, move validation, map connectivity"; seam leak → its own §3.1 entry | pokered + code; scratch test | Gen 1 source per claim |
| V12 | Done ✅ 2026-10-17 — all three reproduced (two in Puppeteer, one by scratch Vitest), the re-render claim read-confirmed; double-submit and the `/battle` dead end fixed; record in `TODO_ARCHIVE.md` → "§7.6 V12 — frontend double-submit, /battle dead end, battle log"; the log cap → its own §5 entry, ✗ not Ready | Code | Browser-only parts → *needs-runtime* |
| V13 | Done ✅ 2026-10-17 — 7 reproduced, 2 read-confirmed, 1 partly refuted; resize re-seat, first-battle entry wait, Space on cards, cold Settings BACK, one-shot Title notice, the cast and the dead code fixed; verdicts inline in §5; contrast → its own §5 entry, ✗ not Ready | Code | Browser-only parts → *needs-runtime* |
| V14 | Done ✅ 2026-10-17 — 11 claims: 3 reproduced, 7 read-confirmed, 1 mostly refuted; shop vacuous check, dev-range bracket, handshake timeouts, contract-test scope, 33 unseeded `Battle`s, `fakeLocalStorage`, `MovesFixture` doc, `TestAltProfile` location and three no-assertion tests fixed; record in `TODO_ARCHIVE.md` → "§7.6 V14 — test hygiene"; E2E tightening and helper dedup → their own §6 entries, ✗ not Ready | Code; scratch test run | — |
| V15 | Done ✅ 2026-10-17 — 1 reproduced layout claim, 1 reproduced unmount claim, 1 read-confirmed, 1 source-confirmed fix, 1 source-confirmed bug, 1 refuted; evolution wait (6 s), timeline stop on unmount and Disable 1–8 fixed; record in `TODO_ARCHIVE.md` → "§7.6 V15 — speculative list (§7.5)"; Substitute vs sleep/paralysis and Disable countdown timing → their own §3.1 entries, map peek → its own §5 entry, all ✗ not Ready | Code | — |
| V16 | Done ✅ 2026-10-17 — **Full Gate 1 audit, after V15 (user 2026-10-11):** every open entry in §1–§7 checked against the seven `DEFINITION_OF_READY.md` items. **Audited 2026-10-17:** markers inline in each entry, summary below | Docs only: one ✅/✗ row per entry per DoR item | Acceptance: no open entry is left unaudited; each gap gets drafted proposed text, and decisions go to §8. Writes no code and changes no data; only `docs-cleanup` gates it |

---

## §7.6 V15 — speculative list (§7.5) ✅ DONE (2026-10-17)

**Was** `TODO.md` §7.5 "Speculative, unverified" and the §7.6 V15 slice. `format-gate` PASS; `test-runner` PASS on
`.\test.ps1 -Dotnet -Web`; `requirements-review` findings decided by the user and applied (Disable countdown timing
filed as its own entry); `pr-review` CHANGES-REQUESTED, its blocking and recommended findings fixed by user decision
(comment-only edits in `IBattleRules.cs` and `StatusResolver.cs`), its advisory kept.

**Verdicts and fixes.**
- **Evolution step's 3 s wait resolving before a slow sprite load — read-confirmed.** The scene loads the evolved back
  sprite and cry before the 880 ms morph; a timed-out wait logged "evolved into" early and left a stray
  `animationComplete` for the next wait. Fixed: the evolution step waits 6 s (`EVOLUTION_WAIT_MS`, the entry's load
  allowance).
- **Timeline queue not stopped on unmount — reproduced.** After QUIT -> new run, the old turn's sounds, shakes and a
  faint on an untouched foe played in the new run's scene (the bridge is a module singleton). Fixed:
  `createTimelineRunner` (`ClientApp/src/battle/timeline.ts`) is made per `BattleScreen` mount; `stop()` drops the
  queue and ends the drain after the in-flight step, and a stopped runner skips its closing `ANIMATING_DONE`. Tests in
  `timeline.test.ts`. Design note: `ARCHITECTURE.md` §2.8 *Lifetime*.
- **Disable rolled 1-7, not pokered's 1-8 — source-confirmed** (`DisableEffect`: `and $7` / `inc a`). Fixed:
  `Gen1BattleRules.RollDisableTurns` is `_rng.Next(8) + 1`; test
  `AttributesAndRulesTests.Gen1BattleRules_RollDisableTurns_CoversExactly1To8`. `GEN_DIFFERENCES.md` countdown
  paragraph corrected.
- **Corner map preview covering the player corner — reproduced** (800x600, 7-node path: peek spans y 42-398, the
  player corner y 302-374). Not fixed (layout call) -> `TODO.md` §5 "Map peek covers the player nameplate", ✗ not Ready.
- **Substitute vs sleep/paralysis status moves — source-confirmed Gen 1 bug.** `SleepEffect` and `ParalyzeEffect_` never
  call `CheckTargetSubstitute` (`effects.asm:1436`); Poison, Freeze/Burn/Paralyze side effects, stat-down, flinch and
  confusion do. Ours blocks all (`AttackAction.cs:676-678`, pinned by
  `SubstituteContractTests.ShieldsTheUserFromTheFoesStatus`). Central + seam -> `TODO.md` §3.1 "Substitute blocks
  sleep/paralysis status moves", ✗ not Ready.
- **Disable countdown timing (found by requirements-review).** pokered decrements in the disabled mon's own pre-move
  check; ours ticks both counters at end of turn. Central + seam -> `TODO.md` §3.1 "Gen 1 Disable countdown", ✗ not
  Ready.
- **"Untested types" `RunLoop`, `RewardRunEvent`, `AcquisitionResolution`, `CompositeEvaluator`, `MoveEvaluators` —
  refuted.** Each is reached by named tests; no coverage run was made (`test.ps1` has no coverage switch).

**Open follow-ups (live in `TODO.md`, all ✗ not Ready):** §3.1 Substitute vs sleep/paralysis; §3.1 Gen 1 Disable
countdown; §5 map peek over the player nameplate.

---

## §7.6 V14 — test hygiene ✅ DONE (2026-10-17)

**Was** `TODO.md` §6 "Test hygiene (unverified)" and the §7.6 V14 slice. Test-only change. `format-gate` REFORMATTED
(`DevModeTests.cs`); `test-runner` PASS on `.\test.ps1 -Dotnet -Web`; `requirements-review` and `pr-review` N/A
(test-only, not requested). 11 claims: 3 reproduced, 7 read-confirmed, 1 mostly refuted.

**Verdicts and fixes.**
- **`shop.spec.ts:22` zero-count `.shop-modal` assertion can't fail — read-confirmed** (`startBattle` dismisses any shop
  modal first; the log-banner check at `:23` still guards). Line removed.
- **`DevModeTests` never exercises `MinDamage` — mostly refuted:** `DamageRangeTests` and the emitter test cover
  `MinDamage`; only the integration bracket test was degenerate, because no-variance rules made min equal max. It now
  uses a private seeded always-hit/no-crit double with real variance and asserts `MinDamage < MaxDamage`.
- **Older `SignalRInputTests` handshake tests have no timeout — read-confirmed.** `Within` (5 s `WaitAsync`) moved to
  the top of the class; the ~10 older tests await through it.
- **`WebEventContractTests` greps all of `timeline.ts` for `case 'Name'` — reproduced** (no current collision, but
  node-kind labels could fool it). `EveryBattleEventHasATimelineArm` now searches only the body of
  `export function expandEvent(`.
- **33 of 66 `new Battle(...)` calls unseeded — reproduced.** All 33, across 16 test files, now pass
  `rng: new SeededRandomSource(1)`.
- **`fakeLocalStorage` duplicated — read-confirmed.** Shared as `ClientApp/src/utils/fakeLocalStorage.ts`
  (`installFakeLocalStorage`) for `activeGame.test.ts` and `settings.test.ts`.
- **`MovesFixture.Get` "fresh copy" is a shared cached instance — read-confirmed.** Doc comment corrected (shared, never
  mutate).
- **`TestAltProfile` belongs in `TestSupport/` — read-confirmed.** Moved `Unit/` -> `TestSupport/` (namespace
  `creaturegame.Tests.TestSupport`), usings updated.
- **Two no-assertion "must not throw" tests — reproduced as three.** Real assertions added to
  `PartyTests.Members_EnumeratingWhileTheRosterChanges_DoesNotThrow`, `DifficultyTests.EveryDifficultyTier_HasAPreset...`
  and `SessionResumeTests.ReEstablishClient_ToleratesANullEmitter`.

**Open follow-ups (live in `TODO.md` §6, both ✗ not Ready):** tighten `encounter-map.spec.ts` / `cadence.spec.ts`
(`encounter-map.spec.ts:94` ignores `playToNextEncounter`'s log; `cadence.spec.ts` `usedWhileFull` passes on any "used X!"
line and is unseeded); deduplicate the test helpers (10 `Fighter(...)` helpers, three seeded-start E2E preambles).

---

## §7.6 V13 — Phaser resize/entry pacing and frontend nits ✅ DONE (2026-10-17)

**Was** `TODO.md` §5 (Phaser resize and unheard `entryComplete`; frontend nits) and the §7.6 V13 slice. Verified at
`93a4186`. User rulings 2026-10-17: all seven fixes, type-badge contrast as its own entry, `pr-review` once (no second
pass after its fixes). `format-gate` PASS; `test-runner` PASS (.NET 1889/1889, tsc clean, Vitest 328/328);
`requirements-review` N/A; `pr-review` CHANGES-REQUESTED (1 blocker: player entry y not re-read; 2 recommended: enemy
snap before bob restart, lunge restoring `*Rested` only if it started at rest), all three fixed and re-verified.
Advisory: headless Playwright may add up to 1.5 s at run start if `entryComplete` never fires; narrowest check
`.\e2e.ps1 -Spec battle.spec` (user's call).

**Verdicts.**
- **A, resize mid-lunge leaves sprites at the old x — reproduced** (Puppeteer, canvas 1000→600 px: player at 280, not
  168). The lunge's return target and the hit jolt's reset were captured before the resize, and the slide-ins (entry,
  `spawnEnemy`, `swapPlayerCreature`) aimed at a stale rest spot too. Fixed (FA).
- **B, `entryComplete` emitted but unheard, FIGHT early — reproduced** (E2E mode: FIGHT ≈1.1 s before
  `entryComplete`; ≥2.6 s at normal speed): the first `BattleStarted` queued no wait. Fixed (FB).
- **C, `/party` JSON dispatched `as never` — read-confirmed.** Fixed (FC).
- **D, `"unknown"` reward kind renders a blank card — partly refuted:** it renders a clickable, nameless "COMMON"
  item card (server `_` arm in `SignalRBattleEventEmitter.ProjectRewardOption`); reachable only if a new
  `RewardOption` subtype ships without its projection. Verdict only, no fix (user default).
- **E, `SpeciesCard` Enter-only — reproduced.** Fixed (FE).
- **F, `TypeBadge` contrast — reproduced** (computed WCAG: 13 of 18 below 4.5:1, worst Ice 1.85). Not fixed here: needs
  a palette call -> its own `TODO.md` §5 entry, not Ready.
- **G, `SettingsScreen` `nav(-1)` — reproduced** (cold BACK left to `about:blank`). Fixed (FG).
- **H, Title notice reappears on reload — reproduced.** Fixed (FH).
- **I, dead `enterBattle`/`playTick`/`playFaintCry` — read-confirmed.** **J, two `eslint-disable`s — read-confirmed**
  (no ESLint in the repo). Both removed.

**Fixes.**
- **FA.** `BattleScene.relayout()` re-seats only a resting sprite; a sprite in flight is marked `*Stale` and the
  tween's end re-seats it (`snap`, or `reseat` to also restart the bob). The lunge clears `*Rested` for its duration
  and restores it only if the attacker started at rest; the hit jolt ends at the current rest x; slide-ins snap on
  end; the player's entry reads rest x/y when it starts (after the 1.8 s cry pause); `startIdleTweens` stops a
  running bob first and snaps the enemy to rest before restarting its bob. Re-verified by the same Puppeteer runs:
  resize mid-lunge puts the player at the new rest (168; 126 at 450 px), one tween per sprite; resize during the
  cry pause leaves both sprites at the new rest x, y within the 5 px bob band.
- **FB.** `timeline.ts`: the first `BattleStarted` ends with an `awaitEntry` step on `entryComplete` (6 s fallback,
  1.5 s under E2E); `waitForBridge` takes the event name; Vitest-pinned in `timeline.test.ts`. FIGHT enabled 2 ms
  after `entryComplete`.
- **FC.** `useBattleHub.ts`: `as PartyMember[]`.
- **FE.** `StarterSelection.tsx`: Space selects a `SpeciesCard`, with `preventDefault`.
- **FG.** `SettingsScreen.tsx`: BACK goes to `/` when `location.key === 'default'`; in-app BACK still goes back.
- **FH.** `TitleScreen.tsx`: clears the notice from router state with a `replace`; gone after reload.
- Dead code removed from `PhaserBridge.ts`, `AudioEngine.ts`; inert `eslint-disable`s from `BattleCanvas.tsx`,
  `CreatureOverview.tsx`.

**Open follow-ups (live in `TODO.md` §5):** Transform's scale pulse may revert a resize (unverified). Type-badge
contrast was done 2026-10-18 (see "§5 Type-badge contrast").

**Docs updated in-slice:** `SPRITE_PRESENTATION.md` §1.3 (resize rule, first-battle entry wait), `PRODUCT_SPEC.md`.

---

## §7.6 V12 — frontend double-submit, /battle dead end, battle log ✅ DONE (2026-10-17)

**Was** `TODO.md` §5 (double-submit, `/battle` "Connecting…", battle log) and the §7.6 V12 slice. Verified at `5101086`.
User rulings 2026-10-17: manual repro only for the fixes (no E2E case); `pr-review` skipped. `format-gate` PASS;
`test-runner` PASS (.NET 1889/1889, tsc clean, Vitest 327/327).

**Verdicts.**
- **Claim 1, double-submit creates two runs — reproduced** in Puppeteer (two `POST /api/game/start`, two `gameId`s;
  `StarterSelection.tsx`, `NicknameModal.tsx`). Fixed (F1).
- **Claim 2, `/battle` with no saved game shows "Connecting…" forever — reproduced** in Puppeteer (15 s on `/battle`,
  0 hub requests): `useBattleHub.ts:59` returns early on a null `gameId`, `initialState` phase is `'connecting'`
  (`battleReducer.ts:169`), and `App.tsx:12` has no route guard. Fixed (F2).
- **Claim 3a, battle log unbounded — reproduced** by a throwaway scratch-clone Vitest (5,000 of 5,000 lines kept;
  `battleReducer.ts:276` appends, only `initialState` at `:203` sets `log`). Not fixed here: needs the user's cap number
  -> its own `TODO.md` §5 entry, not Ready.
- **Claim 3b, whole-`BattleScreen` re-render on every dispatch — read-confirmed** (reducer lives in its hook, log lines
  not memoized); cost in a long run is *needs-runtime*, unmeasured.

**Fixes.**
- **F1.** New `ClientApp/src/utils/inFlight.ts` (`createInFlightGuard`, pinned by `inFlight.test.ts`);
  `StarterSelection.confirm` runs through it, so two clicks plus Enter send one start. Re-verified by the same
  Puppeteer reproduction (1 start call). The acquisition path's nickname OK is unguarded too, but `answerPrompt` hides
  the modal at once and the server ignores a stale answer; not checked further.
- **F2.** `BattleScreen` sends a null `gameId` to Title via `nav('/', { replace: true, ... })` with "No run in
  progress."; re-verified (cold `/battle` lands on `/` with the notice and 0 hub requests).

**Docs updated in-slice:** `PRODUCT_SPEC.md` (Session resume).

---

## Stat-stage choice behind the seam ✅ DONE (2026-10-14)

**Was** `TODO.md` §1 #4 / §3.1 (from §7.6 V11, claim 1). Ready 2026-10-13 (design approved); greenlit 2026-10-14. `format-gate`
PASS; `test-runner` PASS (2213/2213); `requirements-review` 3 discrepancies, fixed; `pr-review` PR-READY (0 blocking).

**Intent.** `DamageCalculator` picked the stat stage beside the stat inline (Physical -> Attack/Defense, else the single
Special), outside the seam that already picks the stat (`Gen1BattleRules`). A G4 leak to close before any Gen 2 work.

**Acceptance.** The damage path reads the stage named by the seam; no inline Physical/Special stage branch remains in
`DamageCalculator`; Gen 1 damage unchanged.

**Shipped.**
- `IBattleRules.OffensiveStage(AttackType)` / `DefensiveStage(AttackType)` (return `StageStat`, per-generation XML docs).
  `Gen1BattleRules`: Physical -> Attack/Defense, Special -> Special for both sides. `DelegatingBattleRules` forwards.
  `DamageCalculator.ComputeDamage` reads `Stages.Of(rules.OffensiveStage/DefensiveStage(...))`. Only stage *selection*
  moved: the multiplier and `CritIgnoresStatStages` are unchanged. `EstimateDamage` (the AI) inherits the change.
- **Gen 1 source:** one Special stat and one Special stage per side, no Sp. Atk / Sp. Def split (pokered `af51989`
  `ram/wram.asm:550` `wPlayerMonSpecialMod`, `:572` `wEnemyMonSpecialMod`). Gen 2 returns SpAtk/SpDef.
- **Tests (`StatStageTests`):** Special stages scale a Special move on both sides and physical stages don't; offensive and
  defensive seam-remap doubles (both fail against the old `DamageCalculator`, verified in a scratch clone); a crit ignores
  +/-2 Special stages.
- **Docs:** `GENERATION_SEAMS.md` (5 spots), `GEN_DIFFERENCES.md` (single Special stage line).

**Carried forward (still live in `TODO.md`).** §4.4 `Attributes` Special split: `StatStages`/`StageStat` gain SpAtk/SpDef
(Gen 2 state work), plus replacing the `StatStageMoveEvaluator.StageOf` copy of `StatStages.Of` (`pr-review` advisory). §3.1
damage/accuracy core gained the unverified claims that no 1-999 stat clamp and no >255 divide-by-4 is applied (found by
`requirements-review`). The `Gen1BattleRules` one-line source comment was kept (advisory).

---

## Directives pass — four doc layers ✅ DONE (2026-10-13)

**Docs restructure, not game work. Gate 1 waived by Mo (2026-10-13); no TODO entry existed.** `CLAUDE.md` was rewritten as the
base layer: the four doc layers (1 `CLAUDE.md`; 2 `directives/MoDirectives/` + `directives/Guardrails/GUARDRAILS.md`, immutable
to Claude and `@`-imported; 3 `directives/ClaudeDirectives/`, debatable, Mo has the final say; 4 knowledge docs), the docs tree
with read triggers, projects, model table, profiles and commands.

- **Relocated, not lost.** The old CLAUDE.md sections moved: Process gates, TODO State, Permissions, Model Strategy and the
  comment budget to `directives/` and `GUARDRAILS.md` (G1-G6); the engine overview verbatim to `ARCHITECTURE.md` §1.1; the
  amended error-handling wording to `DEV_STANDARDS.md`; the TODO-hygiene rules to the `docs-cleanup` agent.
- **Mo rulings applied.** RC deploy defaults to no and is never prompted (`authority.md` rule 3); Opus is the default model
  (rule 8); `format-gate` and `test-runner` pin Haiku (the other gates stay Sonnet; only Fable is unused); the file-edit permission rule is dropped (harness settings own it); the TEST SUMMARY relay and test-naming rules added.
- **Deleted.** The draft `directives/Base/BASE.md`, superseded by `CLAUDE.md`.
- **Retargeted.** References to the old CLAUDE.md sections in `AI_CONTEXT.md` (Model Strategy now points at the `CLAUDE.md`
  model table), `TODO.md`, `.githooks/*`, `Directory.Build.props`, `SpeciesController.cs`, `DESIGN_GUIDES.md`,
  `DEV_STANDARDS.md`, `FRONTEND_PLAN.md`, `STATE_MODEL.md`, `README.md`; `ARCHITECTURE.md` §5 gained `directives/`,
  `.claude/agents/*.md` and the e2e README.
- **`docs-cleanup` gained step 8 (doc-layer custody):** docs tree, model table, layer placement, moved sections.
- **Follow-up.** `TODO.md` §4.6 "Agent profiles -> project skills" (not Ready, intentionally).
- **Follow-up (2026-10-13, same pass).** `CLAUDE.md` *The four doc layers* gained "New lessons go to layer 3, not memory"
  (Claude proposes `ClaudeDirectives/` additions and writes them once Mo agrees; auto-memory holds only project state and
  reference). `ClaudeDirectives/testing.md` gained rule 8 (check test creatures' types against the move; Normal fixtures are
  Ghost-immune) and rule 9 (don't let the hit end the test early), both from the retired attack-batch playbook memory. Mo
  declined a move/mechanic skill for now; no TODO entry.

---

## §7.6 V11 — seam leak, AI weights, move validation, map connectivity ✅ DONE (2026-10-14)

**Was** `TODO.md` §3.1 "Seam leak / AI / validation" and the §7.6 V11 slice. Verified 2026-10-13 against `pret/pokered`
`af51989`: claim 1 read-confirmed, claims 2-4 reproduced in a throwaway scratch clone (5/5 scratch tests drove the real
code). F1-F4 greenlit 2026-10-13; review rulings 2026-10-13 and 2026-10-14. `format-gate` PASS; `test-runner` PASS
(2209/2209); every F1-F4 test failed against the unfixed code (6/6) and passes now.

**Verdicts.**
- **Claim 1, Special-stage seam leak — read-confirmed.** `DamageCalculator` picks the stat stage beside the stat inline
  (Physical -> Attack/Defense, else the single Special, `DamageCalculator.cs:218-227`), outside the seam that already picks the
  stat (`Gen1BattleRules.cs:259-263`). Not fixed here -> its own `TODO.md` §3.1 entry "Stat-stage choice behind the seam"
  (Ready 2026-10-13; Gen 1 source `ram/wram.asm:550`, `:572`).
- **Claim 2, AI evaluator weights — reproduced.** A 10% secondary status was scored as the full status value; Thunder Wave vs a
  Ground-type was valued although the engine fails it (`AttackAction.cs:278`). Fixed (F2, F3).
- **Claim 3, `Battle` trusts `MoveTurnChoice` — reproduced.** A 0-PP move was used and its PP went negative. Fixed (F4).
- **Claim 4, `Biome.cs:301-302` latent crash — reproduced.** A roster at or under the cap was returned whole even when
  disconnected, so `IslandLayoutGenerator` threw at run start. Fixed (F1).

**Fixes (mini-DoRs; F4 touched a central method, slice rule waived by the user for this fix).**
- **F1 `Biomes.RandomConnectedMap`.** A roster at or under the count is returned whole only if connected (new internal
  `Biomes.IsConnected`, which `IslandLayoutGenerator` now also uses; its private copy was removed); otherwise the frontier
  expansion runs and yields the seed biome's component. Connected rosters draw no extra RNG. Gen-invariant; runtime. Test
  (`BiomeTests`): two unlinked biomes, count 10 -> a connected one-biome map, layout doesn't throw. Docs: `ENCOUNTER_DESIGN.md`
  §2.1, `GENERATION_PROFILE.md` §6 watch note.
- **F2 type-immune pure status moves.** `StatusMoveEvaluator` penalises a pure status move when
  `PureStatusMoveChecksTypeImmunity` holds and the chart gives 0x (the engine's check). Existing seam; AI only. Tests
  (`MoveEvaluatorTests`): Thunder Wave < 0 vs Ground, > 0 vs Normal; a seam-consulted case.
- **F3 secondary-chance scaling.** Status value x `GetSecondaryEffectChance`, linear (AI decision 2a ruled by the user
  2026-10-13, so no §8 row); pure status moves count 100%. Tests: 10% burn scores 0.04, 30% paralysis scales, and a 70-power plain
  move outranks a 40-power 10%-burn one (composite ranking). Reasoning lives in `ARCHITECTURE.md` §2.13 "AI move scoring".
- **F4 `Battle` move validation.** Player and enemy chosen moves are checked through the new `Creature.CanSelect`; a move
  outside the moveset, out of PP or Disabled falls back to the first selectable move (fallback over throwing, 2026-10-14).
  Gen-invariant. Tests: `BattleIntegrationTests` (`CanSelect` fact + 0-PP theory both sides, PP never negative),
  `MimicContractTests` (a copied move is selectable when Mimic isn't slot 0). Docs: `ARCHITECTURE.md` §2.4 bullet.

**Review outcome.** `requirements-review`: 6 discrepancies, user ruled fix all (done). `pr-review`: CHANGES-REQUESTED, 2 blocking +
3 recommended, user ruled "go with recommendations" (done). The `CanSelectAnyMove`/`CanSelect` duplication advisory was
deliberately left: `WebEventContractTests` pins `CanSelectAnyMove`'s source text.

**Docs updated in-slice:** `ARCHITECTURE.md` (§2.4, new §2.13), `ENCOUNTER_DESIGN.md` §2.1, `GENERATION_PROFILE.md` §6,
`PRODUCT_SPEC.md`.

---

## §7.6 V10 — smaller Gen 1 gaps II: verified, trainer XP / Transform crit speed / Substitute-at-cost fixed ✅ DONE (2026-10-12)

**Was** `TODO.md` §3.1 "Smaller Gen 1 gaps II" and the §7.6 V10 slice. Verified at `e0a9647` against `pret/pokered`
`af51989`; throwaway scratch tests (6/6) drove the real code (Leech Seed is source-confirmed only: its drain is private to
`Battle`). All six claims hold. Three were fixed in-slice (F1-F3, greenlit 2026-10-12; `pr-review` skipped by the user;
`format-gate` PASS; `test-runner` PASS after the review fixes). Mist/thaw/Leech Seed, the XP participant split order and the
foe stat-down handicap stay open as their own `TODO.md` entries.

**Verdicts.**
- **Mist — reproduced.** Gen 1 checks Mist only for the *primary* stat-down effects (`$12-$19`, `$3a-$41`), inside
  `MoveHitTest` before the accuracy roll, and a block is a plain miss (`engine/battle/core.asm:5266-5307`). Side-effect drops
  (Aurora Beam etc.) never consult Mist. Ours checks Mist for every foe drop after the accuracy draw, with its own
  `StatDropBlocked` message (`AttackAction.cs:717-723`), so a 10% Aurora Beam drop says "protected by Mist" every hit and never
  lands. New gap: the foe's stat-down moves also fail 25% of the time in a non-link battle (`engine/battle/effects.asm:549-554`).
  Not fixed (touches `AttackAction`/`Battle`) -> open entry.
- **Leech Seed x Toxic — source-confirmed.** Gen 1's drain is floor(MaxHP/16) x the Toxic counter and bumps the counter again,
  the "Leech Seed glitch" (`core.asm:546-591`). Ours drains a flat 1/16 (`Battle.cs:680-698`). Not fixed -> open entry.
- **Fire thaw through a Substitute — reproduced.** `FreezeBurnParalyzeEffect` returns on `CheckTargetSubstitute` before
  `CheckDefrost` (`effects.asm:194-204`). Ours thaws first (`AttackAction.cs:436-448`). Not fixed -> open entry.
- **Trainer XP rounding — reproduced.** Gen 1: floor(base x L / 7), then + floor(x/2) for a trainer (`experience.asm:57-88`,
  `BoostExp :328-340`). Ours: floor(1.5 x base x L / 7) (`Gen1BattleRules.cs:289-290`). Base 64, L5: ours 68, Gen 1 67. Fixed (F1).
  New gap: Gen 1 divides the base exp (and the Stat Exp yields) by the participant count *before* the formula
  (`DivideExpDataByNumMonsGainingExp`, `:294`); ours splits the finished award (`Battle.cs:274-275`) -> open entry.
- **Post-Transform crit — reproduced.** Transform copies the species (`move_effects/transform.asm:57-60`) and `CriticalHitTest`
  reads the current species' base Speed (`core.asm:4483-4491`). Ours copied `SpeciesId` but crit off the user's own `BaseSpeed`
  (`MoveEffects.cs:395`, `Gen1BattleRules.GetCritChance`). Fixed (F2).
- **Substitute at exactly the cost — reproduced.** Gen 1 fails only on an underflow, so HP equal to the cost succeeds and leaves
  the user at 0 HP (`move_effects/substitute.asm:34-43`, a documented bug). Ours refused at `HP <= cost` (`MoveEffects.cs:500`).
  Fixed (F3). The decoy's `cost + 1` HP (`:508`) is **not** a gap: pokered breaks the decoy only on underflow
  (`core.asm:4873-4877`), which our `cost + 1` with a break at 0 reproduces.

**Fixes (mini-DoRs, all S, none central).**
- **F1 Trainer XP rounding.** `Gen1BattleRules.CalculateXpAwarded` = x + floor(x/2) for a trainer, x = floor(base x L / 7); a test
  pins base 64 / L5 -> 67 (wild 45). Quirk asserted: the boost floors the half separately. Gen-variable via `IBattleRules.CalculateXpAwarded`;
  runtime only.
- **F2 Transform copies base Speed for crits.** After Transform the user's `BaseSpeed` is the target's; `IdentitySnapshot` gains
  `BaseSpeed` and restores it at battle end. Test: crit chance follows the target's base Speed and reverts. Quirk asserted: a Ditto
  transformed into Jolteon crits at Jolteon's rate. No new gen-variable surface (`GetCritChance` already reads `BaseSpeed`).
- **F3 Substitute at exactly the cost succeeds.** HP == floor(MaxHP/4) puts up the decoy and leaves the user at 0 HP, which
  faints through `Battle`'s normal path; HP below the cost still fails. Gen 1 behaviour in the effect (no `IBattleRules` flag for one
  comparison; Gen 2 unchecked). Tests pin both. Quirk asserted: the user can KO itself with Substitute.

**requirements-review outcome — 5 items, user ruled "do all five" (2026-10-12).**
1. F2 regression: `Gen1StatCalculator.AwardStatExp` now reads the foe's pre-Transform base Speed (`OriginalIdentity`), with a test.
2. Stale XP code comments cut to pointers; `GEN_DIFFERENCES.md` gained an *Experience* section.
3. Two full-`Battle` Substitute self-KO tests: the player switch-in path, and the enemy self-KO -> `PlayerWon` + XP.
4. `GEN_DIFFERENCES.md` Substitute bullet notes the AI self-KO and the unreachable zero cost.
5. `GEN_DIFFERENCES.md` Stats gained the Transform-crit line.

**User ruling on XP composition.** The Gen 1 XP seam (`IBattleRules.CalculateXpAwarded`) and the roguelite `RunRules` XP multiplier
work in tandem but stay separate systems. Composition order, documented in `GENERATION_SEAMS.md`: seam award -> RunRules multiplier ->
seam participant split -> bench share.

**Docs updated in-slice:** `STATE_MODEL.md` (Transform field list), `GEN_DIFFERENCES.md`, `GENERATION_SEAMS.md`.

**Still open (in `TODO.md`):** "Gen 1 Mist, thaw and Leech Seed fidelity" (§3.1, M, not Ready), "Gen 1 XP participant split order"
(§3.1, S, not Ready), "Smaller Gen 1 gaps III" and its §8 decision (foe stat-down 25% handicap).

---

## §7.6 V9 — smaller Gen 1 gaps I: verified, Psywave / binding odds / Stat Exp fixed ✅ DONE (2026-10-12)

**Was** `TODO.md` §3.1 "Smaller Gen 1 gaps I" and the §7.6 V9 slice. Verified at `fc38632` against `pret/pokered`
`af51989`; throwaway scratch tests outside the repo (8/8) drove the real code. Three of the four claims were fixed in-slice
(greenlit 2026-10-12; `pr-review` skipped by the user; `format-gate` PASS; `test-runner` green after re-deriving two old-value
pins). The fourth (confusion self-hit) stays open as its own `TODO.md` §3.1 entry, and two §8 decisions remain.

**Verdicts.**
- **Confusion self-hit — reproduced, plus one new gap.** Gen 1 runs `CalculateDamage` with no `RandomizeDamage`
  (`engine/battle/core.asm:3695-3696`). It reads the in-battle `wBattleMonAttack` and the confused mon's own
  `wBattleMonDefense`, so stages and Burn count (`:3674-3683`, `:4044-4055`). It also checks the **foe's** Reflect
  (`:4048-4053`), which doubles the self-hit's Defense. Ours applies variance and uses raw stats
  (`DamageCalculator.cs:293-306`). Not fixed (`DamageCalculator` is central) -> open entry.
- **Binding duration — reproduced.** Gen 1 rolls `BattleRandom & 3` twice, giving 2/3/4/5 attacks at 3/8, 3/8, 1/8, 1/8
  (`engine/battle/effects.asm:1094-1102`). Ours was uniform 2-5.
- **Stat Exp bonus — reproduced.** Gen 1 takes ceil(sqrt(StatExp)) capped at 255, then integer `/4`
  (`home/move_mon.asm:73-92`, `:163-164`). Ours took floor(sqrt)/4 as a fraction. L100, base 100, DV 15, StatExp 9999: other
  stat 259, Gen 1 260; HP at StatExp 15: 340, Gen 1 341.
- **Psywave max — reproduced, plus one new gap.** Gen 1 player rolls `[1, b)`, b = L + floor(L/2), so the max is b - 1
  (`core.asm:4657-4670`). The foe rolls `[0, b)` and can deal 0 (`:4776-4789`). Ours was `[1, b]` for both.

**Fixes (mini-DoRs, all S, all on existing seams, none central).**
- **F1 Psywave max.** `IBattleRules.PsywaveDamageRange` returns `(1, max(1, L + L/2 - 1))`; L50 -> 74, never 75.
  `PsywaveContractTests` and `DamageRangeTests` updated. Min stays 1 for both sides; the L1 Gen 1 hang (`[1,1)`) is not
  replicated. Gen 2 value unchecked.
- **F2 Binding odds.** `IBattleRules.RollBindingTurns` has its own 3/8, 3/8, 1/8, 1/8 table, the same odds as
  `RollMultiHitCount` but deliberately not coupled to it (user ruling 2026-10-12, resolving requirements-review finding 5).
  Tests pin each roll->count mapping through a scripted RNG (`AttributesAndRulesTests`, plus the shared-stream twin in
  `GenerationProfileTests`). The counter's meaning is unchanged. Gen 2 value unchecked.
- **F3 Stat Exp bonus.** `Gen1StatCalculator`: bonus = `min(255, ceil(sqrt(StatExp))) / 4` in integers, for HP and the other
  stats. `StatCalculationTests` pin 9999 -> 260, HP 15 -> 341, StatExp 0 -> bonus 0. Quirk asserted: the ceiling. A creature
  with Stat Exp can shift by +/-1 per stat (e.g. StatExp 49: old bonus 1.75, new 1).

**Docs updated in-slice:** `GENERATION_SEAMS.md` stat formula, `DATA_IMPORT.md` Psywave, `GEN_DIFFERENCES.md` (binding odds,
Stat Exp rounding, Psywave range/asymmetry), XML docs on `IStatCalculator` / `IBattleRules`.

**Still open (in `TODO.md`):** "Gen 1 confusion self-hit damage" (§3.1, ✗ not Ready); §8 "Foe Psywave can deal 0" (user
ruling 2026-10-12: keep open) and "Confusion self-hit uses the foe's Reflect".

---

## §7.6 V8 — turn-order/status edges: verified, all four confirmed ✅ VERIFIED (2026-10-12)

**Was** `TODO.md` §3.1 "Turn-order/status edges" and the §7.6 V8 slice (verify-only; no code or data changed). Verified at
`cbc6c15` against `pret/pokered` `af51989`. Throwaway reproductions (a scratch clone outside the repo, never committed)
drove the real `StatusResolver.CanAct` and `AttackAction`, 11/11. No in-slice fixes (they touch central methods `Battle` /
`AttackAction` and raise a seam question), so the fixes are two open `TODO.md` §3.1 entries, both ✗ not Ready: "Gen 1
status-check order in `CanAct`" (M; claims 2–4) and "A replacement frees the trapped foe" (S; claim 1).

**Verdicts.**
- **Trap outlives a fainted trapper — source-confirmed.** Gen 1 holds the victim on the *trapper's*
  `USING_TRAPPING_MOVE` bit (`engine/battle/core.asm:5711-5717`, player side `:3365-3372`). `SendOutMon` zeroes
  the incoming side's whole battle-status block (`:1744-1749`, layout `ram/wram.asm:1279-1285`) and the foe's
  trapping bit (`:1755-1756`), so a replacement frees the victim. Ours holds the victim on its own counter
  (`StatusResolver.cs:45-50`), and `BringInMember` resets only the incoming creature (`Battle.cs:640-645`). A
  player binder that faints to a residual leaves the wild foe losing its turns to the switch-in.
- **Recharge lost twice — reproduced.** Gen 1 checks recharge inside the status checks, before confusion and
  paralysis (`core.asm:3384-3392`). Inflicting sleep (`effects.asm:36-40`), freeze (`:249`), flinch (`:992`) or a
  trap (`:1091`) clears it (`ClearHyperBeam`, `:1181-1191`). Ours clears it only in `AttackAction.cs:69-74`,
  after `Battle.cs:195`'s `CanAct`. So a full-paralysis, confusion self-hit, flinch, sleep or trap turn leaves the
  flag set, and the next turn is lost to recharge as well.
- **`CanAct` order — reproduced.** Gen 1: sleep → freeze → trapped → flinch → recharge → Disable tick → confusion →
  disabled-move → paralysis (`core.asm:3328-3458`). Ours: flinch → Haze → trapped → sleep → freeze → paralysis →
  confusion (`StatusResolver.cs:27-114`). Observable: a flinched or trapped sleeper's counter doesn't tick, and
  a fully paralysed confused creature's confusion counter doesn't tick.
- **Full paralysis and confusion self-hits keep lock-ins — reproduced.** Gen 1 full paralysis clears
  Bide/Thrash/charge/trap (`core.asm:3459-3464`); a confusion self-hit clears every `BattleStatus1` bit except
  `CONFUSED` (`:3430-3433`). Thrash cleared this way does **not** confuse the user. Ours touches no lock-in state
  on either path, so Thrash, Bide, a two-turn charge and a bind all resume next turn.

---

## Gen 1 roll order in `AttackAction`, behind a seam; `acquisition.spec` reaches a draft ✅ DONE (2026-10-12)

**Was** `TODO.md` §3.2 "Gen 1 roll order in `AttackAction`, behind a seam" (L; from §7.6 V7; design pass done and greenlit
2026-10-11) plus the S test-only bullet "`acquisition.spec` can't reach a draft". Player-visible -> `PRODUCT_SPEC.md` §2
*Gen 1 battle roll order and immunity*. Docs: `GENERATION_SEAMS.md` §2 (*Roll order* row), `GEN_DIFFERENCES.md` → *Roll Order*.

**What shipped.** `AttackAction` rewritten to resolve a move in pokered's order, behind six `IBattleRules` members:
`HitRollOrder`, `MultiHitRepeatsFirstStrike`, `FixedDamageChecksTypeImmunity`, `DamageRollSkippedBelowTwo`,
`StatusMoveImmunityBeforeAccuracy`, `CrashOnTypeImmunity` (Gen 1 values in the design pass below). Thaw runs after the
damage. Tests: `RollOrderContractTests` (a `RecordingRandomSource` shared by rules and action pins each row of the
Gen 1 sequence table; a `DelegatingBattleRules` with every member flipped reproduces the old order), `EstimateRange`
exact-range test, and four pinned immunity tests flipped (see rulings).

**User rulings (2026-10-11 / 12).**
- Follow pokered on fixed-damage / Counter immunity: Seismic Toss, Night Shade, Sonic Boom, Counter now hit "immune"
  targets in Gen 1 (Super Fang added). The pinned tests `ImmunityContractTests.GhostTypesAreImmuneToSeismicToss`, its
  Night Shade case, `FixedDamageContractTests.SonicBoomDoesNotAffectGhostTypes` and the Counter case were flipped; they
  had been written in Batch 8 without a pokered citation.
- Every generation difference is noted and behind a seam; but Gen 3 is not modelled beyond switches (members 4-6 cite
  Gen 2 and Gen 3 values for the seam, nothing more).
- Explosion/Self-Destruct against an immune target faints the user, and a KO suppresses the thaw: confirmed.
- Struggle's missing accuracy roll deferred (open in `TODO.md` §3.2; fixing it must flip
  `RollOrderContractTests.StruggleRollsCritAndDamageWithNoAccuracyDrawMirroringTheKnownGap`).
- `acquisition.spec`: Dev-Mode-only accepted.

**Gates.** format clean; test-runner green (2178+); user-run full E2E earlier showed only `acquisition.spec` failing
(fixed, re-run passed). `requirements-review` x2: first 11 findings (fixed or user-ruled as above); second 6 findings
(thaw and Explosion cited gen-invariant Gen 1-3, member 6 added, XML doc trimmed, TODO wording fixed, OHKO "is
unaffected!" message filed separately in `TODO.md` §3.2, E2E confirmed). `pr-review` CHANGES-REQUESTED, 2 blockers + 4
recommended, all fixed: OHKO damage roll gated by `DamageRollSkippedBelowTwo` with a test; Counter's crit-roll reason
cited in `GEN_DIFFERENCES.md`; `EstimateRange` exact-range test; `PureStatusMoveChecksTypeImmunity` doc; dead
`SecondaryChance` constant removed; `OhkoFails` helper; `HitRollOrder` doc "Gen 2: per move script";
`AccuracyFirstRules` summary. Post-gate test fix: `StatusConditionTests.Freeze_ThawsOnFireHitWithBurnEffect` was flaky
(unseeded 60-HP defender sometimes KO'd by Flamethrower, and a KO suppresses the thaw); defender now 999 HP and the
test asserts it survives. One `pr-review` advisory refuted: a resisted OHKO does draw a damage roll in pokered
(`OneHitKOEffect` sets damage 65535 before the type multiplier).

### The entry as filed (moved here from `TODO.md` §3.2 on closing)

- *Scope:* `AttackAction` resolves a move in pokered's order, and the order is an `IBattleRules` member
  `HitRollOrder { CritAndDamageThenAccuracy, AccuracyThenCritAndDamage }`. Gen 1–2 roll crit → damage → accuracy
  (pokered `engine/battle/core.asm:3140-3150`; pokecrystal `data/moves/effects.asm` `NormalHit`:
  `critical … damagevariation, checkhit`); Gen 3+ roll accuracy first (pokeemerald `data/battle_scripts_1.s`
  `BattleScript_EffectHit`: `accuracycheck … critcalc, damagecalc`) — the pre-change order.
- *Gen 1 sequence sourced:* multi-hit count (`SpecialEffectsCont`, `core.asm:3133`) → crit roll (none for a 0-power
  move, `CriticalHitTest` `ret z`; none for `SetDamageEffects` = Super Fang and the fixed-damage moves Seismic
  Toss/Night Shade/Dragon Rage/Sonic Boom/Psywave, `data/battle/set_damage_effects.asm`) → Counter (`:3141`) → damage
  calc, with the OHKO speed check inside (`:4328`; a slower user stops here: no damage or accuracy roll, `:3145`) →
  damage roll (none when damage ≤ 1, `RandomizeDamage`) → `MoveHitTest`: Dream Eater awake check, Swift, the
  Substitute/drain bug, Fly/Dig invulnerability, Mist, X Accuracy, then the accuracy roll (`:5228-5327`). **Multi-hit
  rolls crit, damage and accuracy once; every strike repeats the first strike's damage** (`:3227` loop, "damage
  calculation and accuracy tests only happen for the first hit") — this absorbed the "multi-hit re-rolls
  crit/variance per hit" part of §3.1's damage/accuracy core.
- **Design pass (2026-10-11)**, each open question pinned against the source:
  - *Type immunity:* applied **inside** the damage calc (`AdjustDamageForMoveType`, `core.asm:5075` +97-102: 0× ⇒
    damage 0 and `wMoveMissed`), *before* `MoveHitTest`, which still draws its accuracy roll. The message is "doesn't
    affect" whenever the multiplier is 0, whatever the roll (`PrintMoveFailureText` checks `wDamageMultipliers`
    first). The old code halted on immunity *after* the accuracy roll, so an immune target that also rolled a miss
    showed "missed" — wrong.
  - *Fixed damage and Counter ignore immunity in Gen 1:* `SetDamageEffects` jump straight to `MoveHitTest`
    (`core.asm:3136-3139`), Counter returns into `:3142` — both skip `AdjustDamageForMoveType`, and
    `ApplyAttackToEnemyPokemon`'s Super Fang / special-damage branches have no type check. So Seismic Toss hits a
    Ghost, Night Shade hits a Normal. Gen 2 checks it (pokecrystal `StaticDamage` → `resettypematchup`,
    `engine/battle/effect_commands.asm:1473`: "If there is immunity in play, the move automatically misses").
  - *Freeze-thaw:* after the damage, as a side effect (`effects.asm` `CheckDefrost`, `:312-343`); Gen 2 the same
    (`BurnHit` → `burntarget` after `applydamage`; `effect_commands.asm:3938`). The old code thawed in a pre-damage
    gate. Gen-invariant, so an inline reorder: damage, then thaw.
  - *Psywave:* damage drawn after the hit test (`ApplyAttackToEnemyPokemon` +46-59) — already so.
  - *Self-Destruct/Explosion on a miss:* unchanged — the user still faints (`:3156`).
  - *Status moves:* no crit/damage roll; the effect calls `MoveHitTest` then its own draws — already so.
  - *OHKO:* crit roll (power 1), then the speed check; a slower user stops (no damage or accuracy roll); a faster one
    gets the damage roll (`RandomizeDamage` on 65535) and the accuracy roll.
  - *Streams:* one source since `ae5a7cd` (`BuildBattleRules(session.Rng)`), so the order is one sequence.
  - *Seam shape:* `IBattleRules` members, not an ordered step list — Gen 2 orders its rolls per move script
    (`MultiHit` runs `checkhit` before `critical`, pokecrystal `data/moves/effects.asm:842`), so no single switch
    describes all of Gen 2; the members describe Gen 1 and Gen 3+ exactly and say so.
    1. `HitRollOrder { CritAndDamageThenAccuracy, AccuracyThenCritAndDamage }` — Gen 1 the first; Gen 3+ the second
       (pokeemerald `BattleScript_EffectHit`).
    2. `MultiHitRepeatsFirstStrike` — Gen 1 `true` (`core.asm` multi-hit loop comment); Gen 2 `false` (pokecrystal
       `MultiHit` loops `critical … damagevariation` per strike).
    3. `FixedDamageChecksTypeImmunity` — Gen 1 `false`; Gen 2 `true` (`:1473`). Covers fixed damage, Super Fang,
       Psywave and Counter.
    **Seam-audit extension (user ruling 2026-10-11: every generation difference noted and behind a seam).** Two rules
    the first implementation hard-coded turned out to vary by generation:
    4. `DamageRollSkippedBelowTwo` — Gen 1–2 `true`: no damage roll when damage ≤ 1 (pokered `RandomizeDamage`;
       pokecrystal `BattleCommand_DamageVariation`, `effect_commands.asm:1496-1508`, "No point in reducing 1 or 0
       damage"); Gen 3 `false`: always draws (pokeemerald `ApplyRandomDmgMultiplier`,
       `src/battle_script_commands.c:1639-1641`). Replaced the hard-coded `DamageCalculator.MinVariedDamage`.
    5. `StatusMoveImmunityBeforeAccuracy` — Gen 1 `true` (pokered `move_effects/paralyze.asm:13-29`: Ground check, then
       `MoveHitTest`); Gen 2 `false` (pokecrystal `DoParalyze`, `data/moves/effects.asm:1050`: `checkhit` before
       `paralyze`, so a miss shows "missed"); Gen 3 `true` (pokeemerald `BattleScript_EffectParalyze`,
       `data/battle_scripts_1.s:1007`: `typecalc` before `accuracycheck`). Replaced tying this rule to `HitRollOrder`.
    Acceptance for 4–5: Gen 1 tests unchanged in outcome; a `DelegatingBattleRules` flipping each member shows the
    other behaviour (a draw at damage 1; an accuracy draw, then "missed" or "doesn't affect", for Thunder Wave on
    Ground); `GENERATION_SEAMS.md` §2 rows and `GEN_DIFFERENCES.md` lines with these citations. Dream Eater needs no
    member: Gen 1–2 check sleep inside the hit test after the rolls, Gen 3 before everything
    (`battle_scripts_1.s:425`), which the two `HitRollOrder` values already produce; Gen 3's failure message
    (`BattleScript_DreamEaterNoEffect`) stays an unmodeled, noted difference.
    **Second review (2026-10-11) — resolved by citation, no seam:** the thaw-after-damage-and-only-if-the-target-
    survives rule holds in Gen 3 too (pokeemerald `MOVEEND_DEFROST`, `src/battle_script_commands.c:4257-4263`: after
    the move, `hp != 0`), so it is Gen 1–3; Explosion/Self-Destruct faint the user on a miss in every gen (pokecrystal
    `Selfdestruct` runs `selfdestruct` after `checkhit`; pokeemerald `setatkhptozero` first).
    **Greenlit 2026-10-12:**
    6. `CrashOnTypeImmunity` — Gen 1 `true` (pokered `PrintMoveFailureText`: the Jump Kick crash runs on any failure,
       immunity included); Gen 2 `false` (pokecrystal `effect_commands.asm:2225-2227`: `ret z` when the type modifier
       is 0); Gen 3 `false` (pokeemerald `data/battle_scripts_1.s:859`: no crash on `MOVE_RESULT_DOESNT_AFFECT_FOE`).
       Replaced the inline crash-on-immunity in `ApplyFailedHitSideEffects`. Acceptance: Gen 1 unchanged; with the
       member off, Hi Jump Kick on a Ghost shows "doesn't affect" and no `CrashDamage`; `GENERATION_SEAMS.md` /
       `GEN_DIFFERENCES.md` rows.
- *Gen 1 sequence (the behaviour built), per move kind:*

  | Kind | Draws, in order | Outcome rules |
  |:--|:--|:--|
  | Damaging (Standard/Drain/Self-Destruct, Struggle) | [multi-hit count] → crit → damage roll (if damage ≥ 2) → accuracy | Dream Eater on an awake target fails after the damage roll, with no accuracy draw; Swift / X Accuracy skip only the accuracy draw; 0× ⇒ "doesn't affect" whatever the roll |
  | Multi-hit | count → crit → damage → accuracy, **once** | every strike deals the first strike's damage (and its crit) |
  | OHKO | crit → speed check → [damage → accuracy] | slower user stops after crit |
  | Fixed damage, Super Fang, Psywave | accuracy → [Psywave damage] | no crit/damage roll; ignores immunity |
  | Counter | crit → Counter checks → accuracy | ignores immunity |
  | Status (power 0) | accuracy → the effect's own draws | unchanged |

  Then damage, then thaw, then secondaries (unchanged).
- *Acceptance:* a recording `IRandomSource` (logs each call; crit is `NextDouble`, damage `Next(217,256)`, accuracy
  `Next(256)`), shared by rules and action, pins each row of the table under Gen 1; a `DelegatingBattleRules` with
  every roll-order member flipped (`AccuracyFirstRules`) reproduces the old sequence (falsification); an immune
  target whose roll misses emits `MoveHadNoEffect`; a frozen target hit by Ember shows `DamageDealt` before
  `StatusCleared`; multi-hit strikes are equal; Seismic Toss hits a Ghost under Gen 1 and not under
  `FixedDamageChecksTypeImmunity=true`, with the pinned tests flipped;
  `XAccuracyContractTests.XAccuracyMakesAFasterOhkoUserLandThroughMaxedEvasion` stays green. Draw-order-sensitive
  existing tests (scripted crit/accuracy) were updated, not deleted.
- *Gen-variable surface:* the six roll-order members, with `GENERATION_SEAMS.md` §2 rows and `GEN_DIFFERENCES.md`
  lines. *Gen 1 source:* pokered, as cited. *Data vs runtime:* runtime only. *Quirks the tests assert:* a slower OHKO
  user draws only the crit roll; Dream Eater on an awake target draws crit and damage but not accuracy; a multi-hit
  move's strikes all deal the first strike's damage; an immune target never shows "missed".
- *Out of scope (stayed in §3.1):* Fly/Dig invulnerability, the Substitute/drain bug, Mist-before-roll, the crit
  multiplier and the damage floors.
- *Dependencies:* the seeding fix (shipped). Overlapped §1 #8 — the multi-hit part moved here. Size **L**:
  `opus-engineer` for the code, then `requirements-review` and `pr-review`.

### `acquisition.spec` can't reach a draft (S, test-only; found 2026-10-11 by the user's E2E run on this change)

All three tests walked seeds 1–8 without `forceDraft`, so the offer still needed the every-3rd-win × 55% gate; with the
battle draws moved, every seeded lone Charizard died on battle 3 (failure screenshot: 2 wins, lost the Tranquil Lake
boss). *Acceptance:* `reachDraftOffer` passes `forceDraft: true` with seeds `[1, 2, 3, 4]` (the
`voluntary-switch.spec` precedent, which hit the same wall) plus that spec's Dev-Mode precondition check, and the three
tests pass in a user-run `.\e2e.ps1 -Spec acquisition` (they did, 2026-10-12). The cadence × roll gate stays covered
at the .NET layer. *Gen-variable surface:* none. *Gen 1 source:* n/a. *Data vs runtime:* test only. *Quirk:* none.
*Dependencies:* the roll-order change (it moved the draws). Dev-Mode-only reach accepted by the user.

---

## Battle randomness fully seeded; Dire Hit / Guard Spec narration ✅ DONE (2026-10-11)

**Was** two `TODO.md` §3.2 entries filed from V7 (below it): (D) "Battle randomness is only half-seeded in production"
(S–M) and (C) "Dire Hit / Guard Spec narrate only 'used <ITEM>!' in Gen 1" (S). Both greenlit 2026-10-11 and
committed together. Player-visible (C) -> `PRODUCT_SPEC.md` §5 *In-battle item party-targeting* ("Dire Hit and Guard
Spec. show only the 'used' line"). The "Gen 1 roll order" entry stays open in `TODO.md`; its stream question is
resolved by (D).

**(D) Battle randomness fully seeded (S–M).**
- *Scope + acceptance:* every battle draw in a web run comes from the run's seeded source. Before: `GameSessionManager.
  BuildRunOptions` passed `profile.BattleRules` — the `Gen1BattleRules.Instance` singleton on `Random.Shared` — so its
  nine rolls (damage variance, multi-hit count, sleep/confusion/binding/rampage/Disable/Bide turns) were unseeded,
  while `session.Rng` drove crit, accuracy and secondaries. Fix: `GenerationProfile` gains
  `Func<IRandomSource, IBattleRules> BuildBattleRules` (named like `BuildStatCalculator`/`BuildAi`; Gen 1:
  `rng => new Gen1BattleRules(rng)`), and `BuildRunOptions` uses `profile.BuildBattleRules(session.Rng)`. Rules and
  actions share **one** stream. `profile.BattleRules` stays for draw-free reads (`EstimateRange`). Tests: run options
  built from a seeded session produce rules rolls matching a twin `SeededRandomSource`; `TestAltProfile` has the
  factory; `GenerationProfileTests` pins that the run uses it and that `BattleRules`/`BuildBattleRules` agree on type.
- *Gen-variable surface:* none — wiring; the factory is per profile. *Gen 1 source:* n/a (Gen 1 has one RNG, which
  this matches). *Data vs runtime:* runtime (profile + web wiring). *Quirk:* rules and action draws interleave on one
  stream. *Dependencies:* none; "Gen 1 roll order" depends on it. Docs: `GENERATION_PROFILE.md` §2.1/§4.1,
  `ARCHITECTURE.md` §2.10, `GAME_LOOP.md` §4, `GENERATION_SEAMS.md` §4.3.
- *Consequence:* the rules' rolls now consume the run stream, so every later draw of a fixed seed moves — seed-pinned
  E2E specs may land on different encounters (fast suites can't see this; E2E is user-run). The user's E2E run on this
  change was green (2026-10-11).
- *Review rulings:* keep the `?? Gen1BattleRules.Instance` fallback (the wiring test pins it).

**(C) Dire Hit / Guard Spec narrate only "used <ITEM>!" in Gen 1 (S).**
- *Scope + acceptance:* under Gen 1 a Dire Hit or Guard Spec sets its flag and emits only `ItemUsed` — no
  `FocusEnergyApplied` / `MistApplied` (those stay for the moves). Driven by the new `IBattleRules` member
  `BoosterItemAnnouncesEffect` (Gen 1 `false`), read in `BattleBoostItemEffect.Apply`. Tests
  (`ItemEffectTests.DireHit_SetsFocusEnergy`, `GuardSpec_SetsMist`, `ItemActionBattleTests.UsingDireHit_SetsFocusEnergyAndConsumes`,
  `ASecondDireHit…`, `ASecondGuardSpec…`) assert the flag is set and no effect event is emitted; a
  `DelegatingBattleRules` with the member `true` emits it; no-double-announce tests added in review.
- *Gen-variable surface:* the new member. Gen 1–2 `false`: pokered `PrintItemUseTextAndRemoveItem` prints only
  `ItemUseText00`; pokecrystal `DireHitEffect`/`GuardSpecEffect` end in `UseItemText`
  (`engine/items/item_effects.asm:2113-2125`). Gen 3+ `true` for Dire Hit: one combined line, "used <ITEM> to get
  pumped!" (pokeemerald `src/battle_message.c:253`, `:1013`); Gen 3 Guard Spec text unverified.
- *Gen 1 source:* pokered `engine/items/item_effects.asm:1614-1636` -> `PrintItemUseTextAndRemoveItem`.
- *Data vs runtime:* runtime only; the frontend needs no change (it only logs those events).
- *Quirk the test asserts:* Gen 1 Dire Hit sets Focus Energy silently.
- *Dependencies:* built on "Gen 1 wastes no-effect battle items" (§7.6 V7, same method).
- *Docs:* `GENERATION_SEAMS.md` §2, `PRODUCT_SPEC.md`, `GEN_DIFFERENCES.md`.
- *Review rulings:* keep one `BoosterItemAnnouncesEffect` flag; split only if a Gen 3 profile finds Guard Spec differs.
- *Gates:* `requirements-review` findings 1/2/5 fixed; `pr-review` PR-READY, both recommendations done.

---

## §7.6 V7 — gate order and battle-item reuse: verified; no-effect items wasted in Gen 1 ✅ DONE (2026-10-11)

**Was** `TODO.md` §3.2 "Gen 1 gate-order and Dire Hit/Guard Spec gaps" (verified at `b98660f`, against `pret/pokered`
`master`), the §7.6 V7 slice, and the §3.2 entry "Gen 1 wastes no-effect battle items" (S, greenlit 2026-10-11) that the
second verdict produced. Player-visible -> `PRODUCT_SPEC.md` §5 *In-battle item party-targeting* (the "A booster with
nothing to do is still used up" bullet). The first verdict became the open §3.2 entry "Gen 1 roll order in
`AttackAction`"; the item-description note stays open in `TODO.md`; the narration and seeding follow-ups shipped (see "Battle randomness fully seeded; Dire Hit / Guard Spec narration").

**Verdicts.**
- **Random-draw order — source-confirmed, partly mis-stated, no observable effect.** pokered draws crit
  (`engine/battle/core.asm:3140`) → damage (`:3148`) → `MoveHitTest` (`:3150`). Dream Eater's awake check is the
  first thing in `MoveHitTest` (`:5240-5246`), before its accuracy draw. The OHKO speed check runs inside
  `CalculateDamage` (`:4328` → `move_effects/one_hit_ko.asm`); a slower user skips the damage *and* accuracy draws
  (`:3145`). Ours (`AttackAction.cs`): OHKO check first (`:231`), accuracy draw (`:248`), Dream Eater check
  **after** the accuracy draw (`:342`, so the old "ours do both before the roll" was wrong for Dream Eater), then
  crit/damage in `ResolveDamage`. Every move differs: Gen 1 is crit → damage → accuracy, ours accuracy → crit →
  damage. Odds are identical per roll; only the count/order of draws from a seeded stream differs. **User ruling
  2026-10-11: fix it, behind a generation seam** → `TODO.md` §3.2 "Gen 1 roll order". Regression guard to keep:
  `XAccuracyContractTests.XAccuracyMakesAFasterOhkoUserLandThroughMaxedEvasion` holds only because our OHKO speed
  check runs before the roll.
- **No-effect battle items are refused, Gen 1 wastes them — source-confirmed.** Ours refused and kept the item
  (`ItemEffects.cs:217-228`) for a second Dire Hit, a second Guard Spec, and an X-item at +6. pokered sets the bit
  with no check and removes the item (`engine/items/item_effects.asm:1630-1636` Dire Hit, `:1614-1620` Guard
  Spec); X-items are removed *before* the raise (`:1656` → `:1663`), so at +6 the item is wasted. The refusal was
  nowhere recorded as a deliberate deviation (`PRODUCT_SPEC.md` covered only the party-target items, where
  Gen 1 also refuses). **User ruling 2026-10-11: use the item up, behind a Gen 1 seam** → the fix below.

**Fix — Gen 1 wastes no-effect battle items (S).**
- *Scope + acceptance:* in Gen 1 a second Dire Hit and a second Guard Spec are used up with no state change
  (`ItemUsed` emitted; no `FocusEnergyApplied`/`MistApplied`), and an X-item at +6 is used up, `ItemUsed` then the
  `IBattleRules.StatStageCapAnnouncement` event (Gen 1: the existing `ButNothingHappened`, so no wire/TS change).
  A repeat X Accuracy was already used up (unchanged). Driven by two new `IBattleRules` members, checked in
  `BattleBoostItemEffect.CanApply` (`ItemEffects.cs`) instead of the hard-coded refusals: `RepeatFlagItemRefused`
  (Dire Hit, Guard Spec, X Accuracy) and `CappedXItemRefused`. Tests pin the three Gen 1 waste cases (bag count −1,
  state unchanged, the events above) at both effect and `ItemAction` level, plus accept-side cases; a
  `DelegatingBattleRules` override with both flags true reproduces the old refusal (`ItemUseFailed`, nothing
  consumed), X Accuracy included.
- *Gen-variable surface:* the two members. Gen 1 `false`/`false`; Gen 2 would be `true`/`false` — pokecrystal
  refuses a repeat Dire Hit/Guard Spec/X Accuracy (`engine/items/item_effects.asm:2089-2125`,
  `WontHaveAnyEffect_NotUsedMessage`) but uses an X-item up before the raise (`:2127-2129`). Gen 3 `true`/`true`
  (pokeemerald `src/pokemon.c:4761`, `:4854-4860`). Recorded in `GEN_DIFFERENCES.md` and `GENERATION_SEAMS.md` §2.
- *Gen 1 source:* pokered `engine/items/item_effects.asm:1614-1620` (Guard Spec), `:1630-1636` (Dire Hit),
  `:1544-1550` (X Accuracy), `:1656` → `:1663` (X-item removed before `StatModifierUpEffect`).
- *Data vs runtime:* runtime only (`ItemEffects`, `IBattleRules`, `Gen1BattleRules`); no data.
- *Quirk the test asserts:* an X-item at +6 is still spent, because Gen 1 removes it before the raise.
- *Gate findings:* `requirements-review` 6 findings — #1 refuted by pokered `PrintItemUseTextAndRemoveItem`; #2
  confirmed against pokecrystal; #3 fixed (Gen 3 `true`); #4 fixed with `ItemAction`-level tests; #5 fixed in
  `GEN_DIFFERENCES.md`; #6 user ruled no warning text. `pr-review` PR-READY; both recommendations done (accept-side
  tests, `DireHit()`/`Duelists()` helper cleanup).

---

## §1 #4 Importer hardening — step #4e (retry on rate limits and transient failures) ✅ DONE (2026-10-11)

Step 5 of 5 of `TODO.md` §1 #4 — **the whole item is now complete (#4a–#4e)**. Importer only; gen-invariant; no data
value, engine or web change; not player-visible. Decision 4 (retry policy) taken as recommended.

**Was** (verified at `56e9ab6`, §7.6 V5): one shared `HttpClient` (`PokeApiHttp.cs`) with no handler, retry or
rate-limit logic, so one 429 or 503 failed a record outright. ("No timeout" was refuted: `HttpClient`'s 100 s default
applies.)

**Delivered**
- `PokeApiConnector/RetryHandler.cs`: a `DelegatingHandler` that makes up to 3 retries (4 attempts) on HTTP 429, any
  5xx, `HttpRequestException`, or a timeout (a `TaskCanceledException` the caller did not request), waiting the
  `Retry-After` header (delta or date) when sent, else 1 s / 2 s / 4 s. A 404 or bad body is not retried. After the last
  attempt the final response or exception passes through, so the record is reported failed as before. The wait is an
  injectable `Func<TimeSpan, CancellationToken, Task>`.
- `PokeApiHttp.cs` wraps the shared client in it, so sprite and cry downloads retry too.
- `docs/DATA_IMPORT.md` §5.6 "Retries" and the "Shared HttpClient" bullet.
- Tests: `tests/creaturegame.Tests/Unit/RetryHandlerTests.cs` (6 handler tests: 503 twice then 200 with the 1 s / 2 s
  waits, 429 waiting its `Retry-After`, a network error retried, four failures give up with the last response, four
  network errors give up and throw, 404 not retried) and
  `Integration/Importer/ImportFailureReportingTests.cs` -> `Moves_AMoveStill503AfterEveryRetry_IsReported_AndTheOthersStillImport`
  (a move stays 503 through all retries -> on the failed list after 3 waits; the other move imports).

**Gates:** format PASS; test-runner PASS (1771 .NET + tsc + 324 Vitest; E2E not run); requirements-review n/a (no data
values change); pr-review skipped by user ruling.

### §1 #4 as a whole — verification record and DoR (moved here from `TODO.md` §3.2 on closing)

**Verified 2026-10-11 at `56e9ab6` (§7.6 V5), with outcomes**
- A failed or offline run wiped evolutions and exited 0 — read-confirmed; fixed (exit-0 half by #4a, the wipe by #4b).
- No retry or 429 handling — read-confirmed; fixed by #4e. "No timeout" — refuted.
- "Import Complete!" always printed — partly refuted, then fixed by #4a (every stage's failures reach the exit code; the
  banner prints only on a clean run).
- A failed save poisoned the shared DbContext — read-confirmed (moves `MoveImport.cs:29,82`, items `ItemImport.cs:19,57`,
  species `PokemonImport.cs:32,101` each reused one context; a failed `SaveChangesAsync` left its entity tracked, so
  every later save retried and failed: silent for moves and items, loud for species); fixed by #4c.
- Learnset delete + insert wasn't transactional — read-confirmed; fixed by #4d.
- Not fixed in the V5 slice because none was testable: every import built its own context (`new …DbContext()`) and
  called the static `HttpClient`, so a test needed an injectable context and HTTP handler first; that seam plus the
  retry policy became this item.

**DoR (2026-10-11)** — five steps, one greenlight and one commit each. Shared answers: gen-variable surface none (import
plumbing; `GenerationImportScope` and every mapper unchanged); Gen 1 source n/a; data vs runtime: importer only, the
committed `*.db` files not re-imported or changed; no engine or web change. Tests run the real import methods against
temp-file SQLite (the `MigrationTests` pattern) and a fake `HttpMessageHandler`; a save failure is provoked with a
SQLite `RAISE(ABORT)` trigger. No test touches PokeAPI. Decisions (all taken as recommended, user ruling 2026-10-11):
(1) seam shape — optional parameters with today's defaults; (2) partial evolution fetch — keep the old table and fail;
(3) poisoned context — `ChangeTracker.Clear()` after a failure; (4) retry policy — up to 3 retries on 429, 5xx and
network errors, `Retry-After` else 1 s / 2 s / 4 s. Steps: #4a seam + exit code, #4b evolutions, #4c poisoned context,
#4d learnset transaction, #4e retries (records above).

**Open advisories:** two candidates found in review (empty-but-parseable generation list; species row + learnset as one
unit) were left open and live on in `TODO.md` §3.2 as their own entries.

---

## §1 #4 Importer hardening — step #4d (the learnset swap is one transaction) ✅ DONE (2026-10-11)

Step 4 of 5 of `TODO.md` §1 #4 (#4e shipped after; the item is complete). Importer only; gen-invariant; no data value, engine or web
change; not player-visible.

**Was** (verified at `56e9ab6`, §7.6 V5): `ImportLearnset` committed the learnset delete immediately and saved the insert
afterwards, so a failed insert left the species with no learnset (loud: the species was reported failed).

**Delivered**
- `ImportLearnset` wraps `ExecuteDelete` + `AddRange` + `SaveChanges` + `Commit` in one
  `await using` transaction; a failed insert rolls the delete back and the species is reported failed, keeping its
  previous learnset. The empty-entries early return was removed (same end state).
- `docs/DATA_IMPORT.md` §4.6: the transaction; a failed insert keeps the previous learnset and the species is reported;
  the species row is saved before the learnset transaction, so after such a failure it carries new stats beside the old
  learnset until a re-run.
- Tests (`tests/creaturegame.Tests/Integration/Importer/LearnsetImportSafetyTests.cs`, 2): two species, a trigger
  refuses species 1's learnset insert -> species 1 reported, its old learnset kept, species 2's learnset written; a
  clean import replaces the learnset.
- Sabotage-verified: HEAD (no transaction) -> test 1 fails; `var` instead of `await using` (no rollback) -> test 1
  fails (species 2 also fails); restored -> importer tests 17/17.

**Review:** pr-review PR-READY (0 changes requested; 1 recommendation, the two-species test, applied). Gates: format
PASS; test-runner PASS (E2E not run); requirements-review n/a.

**Open advisories:**
- (a) The species row is saved outside the learnset transaction, so a learnset failure leaves new stats beside the old
  learnset until a re-run. Filed 2026-10-11 as a candidate (S, not yet DoR'd) in `TODO.md` §3.2 -> "Importer
  hardening" (make a species row and its learnset save as one unit).
- (b) The empty-entries path has no test (behaviour unchanged).
- (c) The `PokeApiPokemon` stat-block fixture is duplicated in 3 test files; an optional TestSupport builder
  (pre-existing debt).

---

## §1 #4 Importer hardening — step #4c (one failed save no longer poisons the rest) ✅ DONE (2026-10-11)

Step 3 of 5 of `TODO.md` §1 #4 (#4d, #4e shipped after). Importer only; gen-invariant; no data value, engine or
web change; not player-visible. Decision 3 (`ChangeTracker.Clear()`, not a fresh context per record) taken as
recommended.

**Was** (verified at `56e9ab6`, §7.6 V5): moves, items and species each reuse one `DbContext` for every record; a
failed `SaveChangesAsync` left its entity tracked, so every later save retried it and failed. Silent for moves and
items; loud for species (each landed on the failed list, exit 1).

**Delivered**
- The per-record catch in `MoveImport`, `ItemImport` and `PokemonImport` calls `context.ChangeTracker.Clear()` (one-line
  comment), so only the failed record is lost and later records save.
- `docs/DATA_IMPORT.md` §5.6: paragraph on clearing the change tracker after a failed record.
- Tests (`tests/creaturegame.Tests/Integration/Importer/ImportSaveFailureIsolationTests.cs`, 3): for moves, items and
  species, a `BEFORE INSERT … RAISE(ABORT)` trigger refuses the first record's insert -> that record is reported failed
  and the next one imports.
- Sabotage-verified: with the three `Clear()` calls removed (HEAD versions), all 3 tests fail; restored -> 3/3.

**Review:** pr-review skipped by user ruling (three one-line changes, sabotage-verified). Gates: format PASS;
test-runner PASS (E2E not run); requirements-review n/a.

---

## §1 #4 Importer hardening — step #4b (evolutions never wipe on a bad fetch) ✅ DONE (2026-10-11)

Step 2 of 5 of `TODO.md` §1 #4 (#4c–#4e shipped after). Importer only; gen-invariant; no data value, engine or
web change; not player-visible. Decision 2 (keep the old table and fail) taken as recommended.

**Was** (verified at `56e9ab6`, §7.6 V5; left by #4a): `EvolutionImport` deleted all Gen 1 edges before fetching and
skipped every per-species and per-chain fetch failure, so an offline run committed an empty table and a partial one
silently dropped edges.

**Delivered**
- `EvolutionImport` fetches every species and chain first; if any fetch failed the table is left untouched and the
  failures are reported (exit 1). Otherwise delete + insert run in one transaction (a failed insert rolls the delete back).
- Amendment (pr-review finding, user ruling): a species answering with a `null` body or no `evolution_chain.url` also
  counts as a failed fetch (every Gen 1 species has a chain in PokeAPI); previously it was silently skipped.
- `docs/DATA_IMPORT.md` §4.7 "All-or-nothing" paragraph; §4.6 learnset note points at it.
- Tests (`tests/creaturegame.Tests/Integration/Importer/EvolutionImportSafetyTests.cs`, 5): all-fail keeps rows; one
  species failing keeps rows + exactly that url; a species answering null keeps rows + exactly that url; clean fetch
  replaces rows; insert-rejecting trigger -> "aborted" reported + old rows kept.
- Removed #4a's `Evolutions_AnAbortedImport_IsReported` from `ImportFailureReportingTests` (path unreachable now; the
  trigger test covers "aborted" more strictly).
- Sabotage-verified: against the #4a (delete-first) code the 3 failure-path tests fail; against the old silent-skip
  line the null-species test fails.

**Review:** pr-review CHANGES-REQUESTED (1: null/no-chain species silently skipped -> fixed in-slice by user ruling,
verified by sabotage, not re-reviewed per the no-review-loop rule). Advisories applied: DATA_IMPORT.md §4.7 paragraph
trimmed to current state; learnset-note pointer to the All-or-nothing rule. Gates: format PASS; test-runner PASS
(E2E not run); requirements-review n/a.

---

## §1 #4 Importer hardening — step #4a (the seam and the exit code) ✅ DONE (2026-10-11)

Step 1 of 5 of `TODO.md` §1 #4 (#4b–#4e shipped after). Importer only; gen-invariant; no data value, engine or
web change; not player-visible. Decision 1 (optional parameters with today's defaults) taken as recommended.

**Was** (verified at `56e9ab6`, §7.6 V5): every import built its own `new …DbContext()` and used the static
`PokeApiHttp.Client`, so nothing was testable; only species failures reached the exit code; "Import Complete!"
printed for any move, evolution, item or sprite failure; moves/items treated a null DTO and a failed generation
list as silent skips; a dead `MoveImport.FetchMoveData(int)` existed.

**Delivered**
- Each import (moves, species, evolutions, items) takes an optional `HttpClient` and DbContext factory, defaulting
  to `PokeApiHttp.Client` and `new …DbContext()`; each returns its failures.
- `PokeApiConnector/ImportOutcome.cs`: `Report` / `ExitCode`. `Program.Main` returns the exit code — 0 only when
  every stage (moves, species, evolutions, items, the 3 downloaders) is clean; "Import Complete!"/"Done." prints
  only on a clean run; an exception is caught at `Main`, logged, exit 1, later stages skipped.
- Moves/items: a null DTO and a failed generation list are reported failures. Dead `FetchMoveData(int)` removed.
- Evolution delete-before-fetch deliberately unchanged (that is #4b).
- `docs/DATA_IMPORT.md` §5.6: exit contract, test seam, abort rule.
- Tests (`tests/creaturegame.Tests/Integration/Importer/ImportFailureReportingTests.cs`, 8; helpers
  `TestSupport/FakePokeApiHandler.cs`, `TempImportDatabases.cs`: GUID temp-file SQLite, `Pooling=False`, no
  `ClearAllPools()`): failed move, null body, unreachable generation list, items, evolution failed fetches and
  aborted run, species, pure `ExitCode`.
- Pre-commit finding (2026-10-11): the hook's .NET run intermittently failed two unrelated web tests with
  `SQLite Error 5` during pool return; the helper's process-wide `ClearAllPools()` in parallel `Dispose` was the
  likely cause, so it was dropped for `Pooling=False`. The four older test classes that still call it are tracked
  in `TODO.md` §6.

**Review:** pr-review PR-READY; 3 recommendations applied. Advisories not acted on: an empty-but-parseable
generation list still reports clean; no per-command wiring test for `Program`; `Program.cs` lost its UTF-8 BOM.

---

## §7.6 V6 — importer/data lows: verified and fixed ✅ DONE (2026-10-11)

**Was** `TODO.md` §3.2 "Importer/data lows" (verified at `079da90`, against `pret/pokered` and `pret/pokeyellow`
`master`) and the §7.6 V6 slice with its fix-phase mini-DoRs. Three fixes, all S; importer + two `.db` files;
gen-invariant; not player-visible, so no `PRODUCT_SPEC.md` entry (the one runtime-visible effect is Sludge's in-battle
poison chance, 30% → 40%, a Gen 1 data-fidelity correction).

**Verdicts.**
- **`EffectChance` overwrite — source-confirmed, but inert; the live defect is Sludge.** `MoveImport.cs:189-190`
  replaced the `past_values` chance with `meta.ailment_chance` for every status move. The three moves whose
  `past_values` carry a Gen 1 chance (Fire Blast, Thunder, Poison Sting) are re-patched by the layer-2 block
  (`:307-311`, `:338-339`), so no shipped row was wrong because of the overwrite. **Sludge was wrong:** `moves.db` had
  30; Gen 1 is 40% (`pokered data/moves/moves.asm:137` `POISON_SIDE_EFFECT2` → `engine/battle/effects.asm:103-104`),
  and PokeAPI's `past_values` for Sludge are empty, so only a layer-2 entry can fix it. The other 16 damaging status
  moves match pokered. → F1, F2.
- **Stale dev data via `-wal` — read-confirmed.** The `.db` files are `journal_mode=wal`; the Web csproj
  (`creaturegame.Web.csproj:16-18`) copies only `*.db`, `PreserveNewest`; `DbPathHelper.cs:18` prefers the bin copy. An
  uncheckpointed root `-wal` (MCP writes, or an importer killed before close) never reaches the dev server. No
  staleness today: the root `-wal`s were 0 bytes and sizes/mtimes matched the bin copies. Needs a mechanism choice →
  `TODO.md` §3.2 "Dev server reads a `-wal`-stale bin copy" / §8.
- **Item `Cost` is modern — source-confirmed.** It drives `RewardCalculator.RarityOf` (`RewardCalculator.cs:372`) and
  the starting bag (`EncounterFactory.cs:134`, `OrderBy(Cost)` → five cures tie at 200, so row order picks the pair).
  Gen 1 prices (`pokered data/items/prices.asm`) differ for 16 of the 28 items: Potion 300, Antidote 100, Burn/Ice
  Heal 250, Full Heal 600, Revive 1500, Ultra Ball 1200, Safari Ball 1000, Dire Hit 650, Guard Spec 700, X Attack 500,
  X Defend 550, X Speed/Special 350, X Accuracy 950, the four PP items 0. Switching moves rarity bands (X-items
  Uncommon → Common, Full Heal Common → Uncommon) → a balance decision → `TODO.md` §3.2 "Item `Cost` is modern" / §8.
  `DATA_IMPORT.md:344`'s "Cost isn't battle-relevant and there's no shop" is stale either way (rewrite rides with
  that entry).
- **Yellow exclusion — source-confirmed.** `GameAvailabilitySeeder.cs:50-65` dropped six lines that pokeyellow has:
  Sandshrew (`data/wild/maps/Route4.asm` et al.), Oddish/Bellsprout (`Route12-15`), Mankey (`Route3/4/22`), Growlithe
  (`PokemonMansion1F`), Vulpix (Game Corner prize, `data/events/prizes.asm:8`). The other exclusions have no
  wild/trade/prize entry and stand. **No gameplay effect, read-confirmed:** both readers (`EncounterFactory.cs:310`,
  `:472`) take every `Wild` row regardless of version. → F3.

**F1 — Sludge 40%.** *Acceptance:* `ApplyGen1Corrections` sets Sludge `EffectChance` 40; the `moves.db` row reads 40
(WAL checkpointed, row diffed vs `HEAD`); `DATA_IMPORT.md` notes it. *Quirk:*
`SecondaryChanceDataContractTests.EffectChanceMatchesGen1("sludge", 40)` — failed at 30 before. *Surface:* none
(import-time Gen 1 data, no seam). *Boundary:* data — importer + one `moves.db` row. *Outcome:* a `sludge` case in the
layer-2 block (`MoveImport.cs`), the `InlineData` added, one `moves.db` row; `DATA_IMPORT.md` §5.5 gains "Sludge is one"
in the layer-2 caveat.

**F2 — demote the `ailment_chance` overwrite to a fallback.** *Acceptance:* the assignment becomes
`EffectChance ??= ailment_chance`; a status move keeps its `past_values` chance; `DATA_IMPORT.md` §4.1 stops saying the
chance comes from `meta.ailment_chance`. *Quirk:* `MoveMappingTests.StatusAilment_PastValuesChanceWinsOverModernAilmentChance`
— a burn move with `past_values` chance 30 and `ailment_chance` 10 maps to 30; failed before. *Surface:* none.
*Boundary:* importer only; no db change (a diff over moves 1–165 changes only Poison Sting/Thunder/Fire Blast, each to
the value layer 2 already sets). *Outcome:* as specified.

**F3 — Yellow availability.** *Acceptance:* Sandshrew, Vulpix, Oddish, Mankey, Growlithe, Bellsprout lines get Yellow
rows; Vulpix/Ninetales in Yellow are `GameCorner`; row-building extracted to a pure `BuildGen1Rows()`; `pokemon.db`
re-seeded to match. *Quirk:* unit test on `BuildGen1Rows()` — the lines have Yellow rows, Yellow Vulpix is `GameCorner`;
failed before. *Surface:* none (Gen 1 data). *Boundary:* data — seeder + `PokemonGameAvailability` rows; no runtime
effect (readers ignore version). *Outcome:* `NotInYellow` shrank by the Sandshrew/Vulpix/Oddish/Mankey/Growlithe/
Bellsprout entries; Vulpix (37) and Ninetales (38) added to the Yellow `GameCorner` overrides; `Seed` calls the new
public `BuildGen1Rows()`; `GameAvailabilitySeederTests` (new); `DATA_IMPORT.md` §4.3 records that Yellow is checked
against `pret/pokeyellow` `data/wild/maps` and `data/events`.

**Gates (2026-10-11).** format-gate and test-runner passed. **requirements-review** (6 findings):
- #4 (the other `NotInYellow` entries): the 13 remaining entries were scripted against pokeyellow; all stand.
- #5, #6: refuted.
- #1–#3 (Yellow labels): the F3 test was trimmed to the pokeyellow-backed wild species (the first draft asserted
  lines pokeyellow does not back), and the Raichu comment was corrected (no wild Pikachu in Yellow — not "can't
  evolve Pikachu"). The remaining label errors (Eevee, Lickitung, Wigglytuff, the evolve-only rule) are outside F3's
  scope → `TODO.md` §3.2 "Yellow availability labels".
- **pr-review skipped by user ruling.**

**Spun off, still open (`TODO.md` §3.2 and §8):** "Yellow availability labels"; "Dev server reads a `-wal`-stale bin
copy"; "Item `Cost` is modern".

---

## §7.6 V4 — scripts and logging: verified and fixed ✅ DONE (2026-10-11)

**Was** `TODO.md` §7.1 "Script/Docker polish" (verified at `4be7bbd`) and the §7.6 V4 slice with its fix-phase
mini-DoRs. All four fixes S; dev scripts + web layer; gen-invariant; no data, engine or importer change; not
player-visible (ops/dev only, so no `PRODUCT_SPEC.md` entry).

**Verdicts.**
- **`dev.ps1` breaks on an apostrophe in the repo path** — *reproduced*: `:53-54` single-quote `$dotnet`, `$root` and
  the log paths inside the `-Command` strings; with `O'Brien` in the path the built command gives
  `--project 'C:\Users\O'` and swallows the rest, including the `| Tee-Object` pipe, into one string. → V4-a.
- **`build-release.ps1` leaves the caller's cwd changed** — *reproduced* (a script's `Set-Location` persists in the
  calling session). The line is `:37` (`Set-Location $repoRoot`, never restored), not `:200` as first filed; the
  closing hint's relative path silently relied on it. → V4-b.
- **`Dockerfile` re-downloads every sprite on any source change; base images tag-pinned, not digest-pinned** —
  *read-confirmed* (`COPY . .` at `:27` before the download at `:28`; `node:22-alpine`, `sdk:9.0.200`, `aspnet:9.0`).
  Accepted (user ruling 2026-10-11) → `TODO.md` §9.
- **Start failures log only `ex.Message`** — *read-confirmed*: `GameController.cs:67`, `SpeciesController.cs:37`; the
  run loop already logs the full exception (`GameSessionManager.cs:299`). → V4-c.
- **The emitter discards the send task** — *read-confirmed*: `SignalRBattleEventEmitter.cs:87` and `:98`, so a failed
  send was never observed or logged. Whether un-awaited sends can reorder is *unverified* (not claimed by the
  finding). → V4-d.
- The client-chosen run `Seed` stays a product decision, not a bug (one line left in `TODO.md` §7.1).

**V4-a — `dev.ps1` quotes paths safely.** *Acceptance:* every path interpolated into the two `-Command` strings is
escaped, so a repo path containing `'` yields whole `--project`, `Set-Location` and `-FilePath` arguments; the normal
path still starts the stack. *Fix:* a `Quote` helper using
`[System.Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent` (pr-review recommended it
over `-replace "'", "''"` because PowerShell also treats curly quotes U+2018/2019/201A/201B as string delimiters).
*Verified:* AST parse of the built commands with `O'Brien`, `O’Brien` and `O‘Brien` paths — all arguments whole, no
parse errors; `.\dev.ps1 -NoBrowser` reached ready, exit 0 (stack stopped after).

**V4-b — `build-release.ps1` restores the caller's location.** *Acceptance:* after the script ends (success or thrown
failure) the caller is back where it started; the closing hint prints an absolute path. *Fix:* `Push-Location
$repoRoot` with the body in `try`/`finally { Pop-Location }` (cwd is still needed for `global.json` SDK resolution);
the hint prints an absolute dll path. *Verified:* from `%TEMP%`, cwd restored after a successful `-SkipFrontend`
publish and after a forced failure (`-OutputDir 'bad<>dir'` threw "dotnet publish failed").

**V4-c — the two request boundaries log the full exception.** `GameController.Start` and `SpeciesController.GetAll`
log `{ex}` (type, message, stack); responses unchanged. *Test:* none — a one-token change matching existing code (user
ruling 2026-10-11; `Console` capture is unsafe under xUnit's parallel runs, and a logging seam would outweigh the fix).

**V4-d — failed event sends are logged.** *Acceptance:* when a send's task faults, the emitter logs it once, with the
event type; successful sends are unchanged and `Emit` stays synchronous. *Fix (as built):* optional constructor
parameter `Action<string, Exception>? onSendFailed` (event type + exception; default `Console.WriteLine`) on
`SignalRBattleEventEmitter`; `Send` and `SendRunFaulted` go through `Dispatch`, which attaches a
`ContinueWith(…, OnlyOnFaulted)`. The mini-DoR had specified `Action<Exception>`; the built signature also carries the
event type. *Tests:* `EmitterSendFailureTests` (3) + `RecordingHubContext.FailSendsWith`.

**Gates (2026-10-11).** format-gate PASS; test-runner PASS (.NET, tsc, Vitest green; E2E not run);
requirements-review n/a; pr-review PR-READY (0 changes requested; 1 recommended — curly quotes — applied).
Advisories, no action: (1) in-process SignalR likely drops sends to a gone connection rather than faulting, so V4-d is
defence-in-depth and should not spam on disconnect (unverified belief); (2) an exception thrown by the callback
itself would be unobserved; (3) `build-release`'s closing hint prints paths unquoted, so a path with spaces does not
paste as a command (cosmetic).

---

## §7.6 V3 — public endpoints: verified and fixed ✅ DONE (2026-10-11)

**Was** `TODO.md` §7.1 "Public endpoint exhaustion" (verified at `b1017ba`) and the §7.6 V3 slice with its fix-phase
mini-DoRs. Both fixes S, web host + `fly.toml`; gen-invariant; no data, engine or importer change; not player-visible
(ops only, so no `PRODUCT_SPEC.md` entry).

**Verdicts.**
- **No rate limit on `POST /api/game/start`** — read-confirmed: no `AddRateLimiter`/`UseRateLimiter` in `Program.cs`,
  no attribute on `GameController.Start`, and each call does DB work (`CreatePlayerSetupAsync`).
- **No cap on concurrent runs or connections** — read-confirmed: `RegisterSession` adds to `_pending` unconditionally
  (`GameSessionManager.cs:165`); no SignalR connection limit; no `[http_service.concurrency]` in `fly.toml` (one
  shared-CPU 1 GB VM).
- **No idle timeout** — partly refuted: an unclaimed run is evicted after 2 min (`PendingSessionTtl`, `:23`), though
  only lazily, on the next `RegisterSession`; a disconnected run ends after the 60 s grace. True: a run whose tab
  stays open and idle is never ended.
- **No `fly.toml` health check** — read-confirmed → fixed (V3-a).
- **No security headers** — read-confirmed → fixed (V3-b).
- **No `UseForwardedHeaders`** — read-confirmed but inert (nothing reads the client IP or scheme; Fly terminates TLS
  and `force_https` redirects at the edge) → accepted for now, `TODO.md` §9.
- **Exhaustion itself** — needs-runtime, never measured → accepted for now, `TODO.md` §9.
- Rate limit, caps and idle timeout → the low-priority, not-Ready "Abuse protection for the public endpoints" entry in
  `TODO.md` §7.1 (user ruling 2026-10-11).

**V3-a — health endpoint and Fly health check.** *Acceptance:* `GET /healthz` returns 200 without touching the DB or a
session; a Fly `[[http_service.checks]]` on `/healthz` (30 s interval, 5 s timeout, 10 s grace) exists in
`fly.healthcheck.toml` and is deployed only when switched on (V3-c); `/api/*` 404s and the SPA routes are unchanged.
*Fix:* `AddHealthChecks()` + `MapHealthChecks("/healthz")` in `Program.cs`. *Quirk:* without a check, Fly only knows
the process is up, not that the app answers. *Verified:* manual repro, `/healthz` → 200 `Healthy` (text/plain).
**Pending:** the Fly-side check is observable only after an RC deploy with the switch on (V3-c).

**V3-c — the Fly health check is a switch, off by default (user request 2026-10-11).** *Why:* Fly bills by usage; the
check is wanted only once the game is meant to be "available". *Acceptance:* with the GitHub repository variable
`FLY_HEALTH_CHECK` unset or anything but `on`, the deployed config has **no** `[[http_service.checks]]`; with it `on`,
the deploy job appends `fly.healthcheck.toml` to `fly.toml` before `flyctl deploy`. Switching is a repo-settings
change (Settings → Variables), no commit, effective on the next RC deploy. `/healthz` stays (costs nothing unless
called). *Fix:* the check block moved out of `fly.toml` into `fly.healthcheck.toml`; a `fly-deploy.yml` step runs
`if [ "$FLY_HEALTH_CHECK" = "on" ]; then cat fly.healthcheck.toml >> fly.toml; fi`. *Quirk:* `fly.toml` has no
conditionals, so the switch lives in the deploy job. *Verified:* the step run in Git Bash on scratch copies — unset
and `off` → `fly.toml` byte-identical to the repo's, 0 check blocks; `on` → exactly 1 block appended after `[[vm]]`.
Durable pointer: `ARCHITECTURE.md` §2.7 hosting corollary.

**V3-b — baseline security headers.** *Acceptance:* every response carries `X-Content-Type-Options: nosniff`,
`X-Frame-Options: DENY` and `Referrer-Policy: no-referrer`; no Content-Security-Policy (Phaser and Vite assets make one
a separate, riskier job). *Fix:* a middleware first in the `Program.cs` pipeline. *Quirk:* static files and the SPA
fallback must carry them too. *Verified:* all three present on `/`, a hashed `/assets/*.js`, `/api/Species`,
`/healthz`, `/api/doesNotExist` (404) and `/battle`; Puppeteer A/B (clean localStorage, New Game → Bulbasaur →
Confirm) with and without the change both reach `/battle` with the route-choice modal and a connected SignalR
WebSocket.

**Gates (2026-10-11).** format-gate PASS; test-runner PASS (`.\test.ps1 -Dotnet -Web` green; E2E not run);
requirements-review n/a; pr-review skipped (user ruling "just do the fix").

---

## §7.6 V2 — CI/deploy hardening: verified and fixed ✅ DONE (2026-10-11)

**Was** `TODO.md` §7.1 "CI/deploy hardening" (five claims verified at `4886bb5`, all *read-confirmed*) and the §7.6 V2
slice with its fix-phase mini-DoRs. Both fixes S, `.github/workflows/fly-deploy.yml` only; gen-invariant; no data,
engine or importer change; not player-visible (CI/deploy only, so no `PRODUCT_SPEC.md` entry).

**Verdicts (all read-confirmed).**
- `setup-flyctl@master` is an unpinned moving branch (`fly-deploy.yml:19`) → fixed (V2-a).
- No `permissions:` block anywhere in the file; the job uses no `GITHUB_TOKEN`, so the default grant was unused
  surface → fixed (V2-b).
- No tests run before `flyctl deploy` (checkout → setup-flyctl → deploy; the repo's only workflow) → its own
  low-priority, not-Ready entry in `TODO.md` §7.1 ("Run the fast suites before deploying"; user ruling 2026-10-11).
- RC tags may point at any commit; the container runs as root → accepted policies (user ruling 2026-10-11), recorded
  in `TODO.md` §9 Settled.

**V2-a — pin `setup-flyctl` to an immutable commit.** *Acceptance:* the step reads
`superfly/flyctl-actions/setup-flyctl@ed8efb33836e8b2096c7fd3ba1c8afe303ebbff1 # 1.6`, and that SHA is the repo's `1.6`
tag (checked via the GitHub API 2026-10-11; also what `v1` points to). *Quirk:* `@master` re-resolves on every run, so
an upstream push changes the deploy without a commit here.

**V2-b — least-privilege token.** *Acceptance:* a top-level `permissions: contents: read`, the minimum
`actions/checkout` needs; nothing else changes. *Quirk:* with no block, the job gets the repo's default `GITHUB_TOKEN`
grant even though no step uses it.

**Verification.** No local YAML parser, actionlint, `gh` or Docker; structure checked by reading the file (top-level
keys aligned, 2-space nesting). **Pending, not verified:** end-to-end proof is the next RC deploy (user-triggered) —
the log should show the pinned ref and a successful checkout + deploy.

**Gates (2026-10-11).** format-gate PASS; test-runner PASS (`.\test.ps1 -Dotnet -Web` green; E2E not run);
requirements-review n/a; pr-review skipped (YAML-only; user said continue).

---

## §7.6 V1 — backend session edges: verified and fixed ✅ DONE (2026-10-10)

**Was** `TODO.md` §3.3 (three findings verified at `71d306e`) and the §7.6 V1 slice with its fix-phase mini-DoRs.
All S, web layer + `Party`; gen-invariant; no data or importer change; not player-visible (API/robustness only, so
no `PRODUCT_SPEC.md` entry).

**V1-a — unknown `/api/*` returned `index.html` 200 (*reproduced*).** `MapFallbackToFile("index.html")` had no
`/api` exclusion; `GET /api/doesNotExist` and `GET /api/game/abc/nope` answered `200 text/html` against a local
backend. *Acceptance:* unknown `/api/*` → 404; known `/api` routes unchanged; client routes such as `/battle` still
get `index.html`. *Fix:* `Program.cs` maps `/api/{**rest}` → 404 ahead of the SPA fallback. *Verification (manual,
user ruling: no web-host test harness exists):* `/api/doesNotExist` and `/api/game/abc/nope` 404 (were 200
text/html); `/api/Species` 200 JSON; `/api/game/abc/bag` 404 JSON from the controller; `POST /api/game/start {}` →
400; `/battle` and `/` → 200 text/html. Side effect noted by pr-review: a route-constraint miss or wrong-method
request under `/api` now 404s (was 200 `index.html`; it was never a 405).

**V1-b — `GET /bag` could 500 on a concurrent roster change (*read-confirmed*).** `ProjectBagView` →
`UsableInBattle` enumerated `party.Members.Any(...)` on the request thread while the run loop wrote the same
`List<Creature>` (`Add`, indexer set both bump the list version, so enumeration throws "Collection was modified";
`GetBag` has no catch, so a 500). Reached only with a Revive in the bag and a request overlapping an acquisition or
replacement; `Bag` itself is safe (`ConcurrentDictionary`). *Acceptance:* enumerating `Members` during `Add`/`Replace`
never throws and a held `Members` reference doesn't change under the reader. *Fix:* `Party._members` is
copy-on-write (each mutation swings the reference; the `Creature.MoveSet` precedent); rationale in
`ARCHITECTURE.md` §2.7 ("Live-state reads corollary"); the `GetPlayerCreature` XML doc was cut to a one-line pointer
there. *Tests (red before, green after):* `PartyTests.Members_EnumeratingWhileTheRosterChanges_DoesNotThrow`,
`PartyTests.Members_AHeldReference_IsASnapshotThatRosterChangesDoNotAlter`. *Open advisory (user's call):*
`Party.Members` hands out the underlying `List` as `IReadOnlyList`, so a caller could cast back and mutate; no
caller does.

**V1-c — a half-started run could leave a dead active session (*read-confirmed*, latent, no known trigger).**
`AttachConnection` registered the run in `_active` before building the emitter, presentation event and
`RunDirector`; the cleanup `finally` lived only inside the later `Task.Run`. A setup throw left `_active[gameId]`
with no loop, and a reconnect then took the reconnect branch and attached to nothing. *Acceptance:* a setup throw
leaves no `_active` / `_connToGame` entry and a later `AttachConnection(gameId, …)` returns false. *Fix:*
`GameSessionManager.AttachConnection` registers in `_active` / `_connToGame` only after setup, just before
`Task.Run`. *Test (red before, green after):*
`SessionResumeTests.AttachConnection_ASetupThrow_LeavesNoActiveSessionBehind`.

**Gates (2026-10-10).** format-gate PASS; test-runner PASS (.NET 1745/1745, tsc clean, Vitest 324/324; E2E not run);
requirements-review n/a; pr-review PR-READY (1 recommended cleanup applied, 3 advisories, no action).

---

## Pre-commit hook triggers miss `.csproj`/`.props`/`global.json`/`*.db`, deletes and renames ✅ DONE (2026-10-10)

**Was** `TODO.md` §7.1 "Dev-script and pre-commit-hook gaps", Part C (§1 row 1). Tooling only; not player-visible.
Part A (`-StartStack` leak) stays parked in `TODO.md`.

**Problem.** `.githooks/pre-commit` listed staged files with `--diff-filter=ACM` (dropping deletes and renames) and
matched only `.cs` for the .NET suite and `.ts`/`.tsx` for the typecheck, so a `.csproj`, `Directory.Build.props`,
`global.json` or `*.db` change, a `.cs` delete/rename, or a `.ts` delete, `package.json` or `tsconfig.json` change
committed without the matching gate.

**Acceptance (met).** The .NET suite runs when any staged path, deletes and renames included, matches
`\.(cs|csproj|props|db)$` or `global.json`; the typecheck runs on `\.tsx?$`, `package(-lock)?\.json` or
`tsconfig*.json`; docs-only commits still skip both. Quirk: `--diff-filter=ACM` drops D and R.

**Shipped.** `--diff-filter=ACM` dropped from both checks; patterns defined at the top of the hook:
`DOTNET_TRIGGER='\.(cs|csproj|props|db)$|(^|/)global\.json$'`,
`TS_TRIGGER='\.tsx?$|(^|/)package(-lock)?\.json$|(^|/)tsconfig[^/]*\.json$'`. Echo messages now say
".NET-affecting" / "Frontend-affecting". Docs (`CLAUDE.md`, `AI_CONTEXT.md`, `DEV_STANDARDS.md`) updated to match.

**Verification (manual, 2026-10-10; no harness, user ruling).** In a throwaway clone, old (HEAD) vs new trigger lines
over 12 staged cases: csproj modify, Directory.Build.props, global.json, items.db, `.cs` delete, `.cs` rename: new
dotnet=RUN (old skipped all six); `.ts` delete, package.json, tsconfig.json: new ts=RUN (old skipped all three);
docs-only: both skip; `.cs`/`.ts` modify: unchanged RUN. `sh -n` passes. A full `git commit` through the hook was not
run (it needs a docs-cleanup stamp, which must not be forged); the trigger decision itself was tested.

---

## `test.ps1 -E2E -StartStack` exits 0 when the backend never starts ✅ DONE (2026-10-10)

**Was** `TODO.md` §7.1 "Dev-script and pre-commit-hook gaps", Part B (§1 row 1). Tooling only; not player-visible.
Part A (`-StartStack` leak, parked: not reproduced) and Part C (hook triggers) stay in `TODO.md`.

**Problem.** `test.ps1` (`:141-148`) waited 60 s for the backend after `-StartStack`, then fell through to the SKIPPED
branch, which is not a failure, so a backend that never came up produced exit 0.

**Acceptance (met).** With `-StartStack` and no backend within the timeout, `Playwright E2E` is recorded `FAIL`
("backend failed to start") and the script exits 1; without `-StartStack`, SKIPPED still exits 0. Quirk: SKIPPED is not
failure.

**Shipped.** The E2E branch checks `$startedBackend -and -not (Test-Backend)` first and records FAIL; the old
`-not (Test-Backend)` check is the `elseif` (SKIPPED).

**Verification (manual reproduction, 2026-10-10; no Pester/shell harness, user ruling).** A raw `TcpListener` held
`:5100` so the backend could not bind: `-E2E -StartStack` gave FAIL, exit 1, no leftover `creaturegame.Web`; `-E2E` with
no backend gave SKIPPED, exit 0. No Playwright tests ran.

**`e2e.ps1` does not share the defect.** `e2e.ps1:187` throws "Backend did not come up on :5100 within 90s." with no
catch, so the script exits non-zero (the `finally` cleanup still runs).

---

## `dev.ps1` readiness + logs and `stop-dev.ps1` ownership ✅ DONE (2026-10-06)

**Was** `TODO.md` §7.1 "`dev.ps1` readiness + logs and `stop-dev.ps1` ownership (S–M)", part of §1 row 1. Tooling only;
not player-visible. The other §7.1 bullets (`-StartStack` leak, `test.ps1 -E2E -StartStack` exit 0, pre-commit hook gaps,
CI/deploy, Script/Docker polish) stay open in `TODO.md`.

**Problem.** `dev.ps1` waited only on Vite, so it reported "Ready" and opened the browser while the backend was still
compiling; it exited 0 even on timeout; the servers' output lived only in the `-NoExit` windows; the self-clean ran only
when a port was busy, so empty wrapper windows left by a crashed server piled up; and `stop-dev.ps1` killed *any*
listener on :5100/:5173 (another project's Vite included).

**Scope (as shipped).**
- (a) `dev.ps1` also polls `GET /api/dev/status` (200 in Development), names which side did not respond, exits 0 on
  ready / 1 on timeout; `-TimeoutSeconds` (default 60).
- (b) Both servers tee output to `.dev/backend.log` and `.dev/frontend.log` (git-ignored, truncated each start); the
  paths are printed on timeout.
- (c) `dev.ps1` always runs `stop-dev.ps1` (the port-busy precondition is gone).
- (d) `stop-dev.ps1` kills a port listener, in the first pass and the straggler pass, only if its own or an ancestor's
  command line has a path under the repo root (never the caller's own chain); a foreign holder is left running and named
  as "left alone". The straggler pass refreshes its process snapshot. When clear it says nothing of this repo's is running.
- (e) After the self-clean, `dev.ps1` re-checks both ports and, if a non-repo process still holds one, exits 1 naming
  the port, PID and process (otherwise Vite auto-bumps to :5174 and the readiness wait passes against the foreign server).
- Docs: `CLAUDE.md` `dev.ps1` paragraph (exit code, logs) and `.gitignore` (`.dev/`).

**Tee-Object tradeoff (measured 2026-10-06).** The output and the Ctrl+R / `h + enter` hints survive, but colour is lost
(output is no longer a TTY; accepted). Emoji/box characters garble unless each wrapper first sets
`[Console]::OutputEncoding = [Text.Encoding]::UTF8` (verified to fix both the log and the window). The Ctrl+R keypress
itself was not exercised.

**Acceptance (five scenarios, run by hand by the assistant, all passing 2026-10-06; the scripts have no harness).**
(1) `.\dev.ps1 -NoBrowser` returns only once `/api/dev/status` and :5173 both respond, exits 0, both log files exist with
startup output. (2) `.\dev.ps1 -TimeoutSeconds 1` exits 1, names the side(s) not yet up, prints the log paths. (3) With
both servers killed but their `-NoExit` windows left open, `.\dev.ps1` closes those windows. (4) With a foreign listener
on :5173, `.\stop-dev.ps1` leaves it running and says so, and `.\dev.ps1` exits 1 naming :5173 and the PID without
starting anything. (5) `.\stop-dev.ps1` still stops the whole repo stack (servers + wrappers) and returns `$true`
(`$false` when already clear).

**Gate-1 note.** The entry carried scope, acceptance, design, gen surface (none), Gen 1 source (n/a), data-vs-runtime
(neither), quirk (none; scenarios instead) and dependencies. No breach.

---

## X Accuracy — Gen 1 "skip the accuracy check" flag ✅ DONE (2026-10-04)

**Was** `TODO.md` §1 row 1 / §3.2 "X Accuracy (M)", the third item of "Three data/engine fixes". Design approved by the
user 2026-10-04. Player-visible -> `PRODUCT_SPEC.md` §5 *In-battle item party-targeting*. The unverified side findings
(gate order, Dire Hit/Guard Spec second use, item descriptions) stay open in `TODO.md` §3.2 "Gen 1 gate-order and Dire
Hit/Guard Spec gaps".

**Problem.** X Accuracy was imported as a +1 accuracy stage (the Gen 3+ shape). Gen 1 `MoveHitTest` (pret/pokered
`engine/battle/core.asm`) returns at once when the user has `USING_X_ACCURACY` ("always hit regardless of
accuracy/evasion") — after the Dream Eater, Swift, Dig/Fly and **Mist** checks, and without the random roll (so no 1/256
miss).

**Acceptance (as shipped).** With the Gen 1 rules, using X Accuracy sets a per-battle flag (item consumed, including a
second use). While set, the creature's moves skip the accuracy roll with no RNG draw — a hit on a roll that would miss,
even at +6 foe Evasion — and a failed OHKO speed check is not rescued; Mist still blocks a stat drop; the flag clears on
the per-battle reset (including a switch-out/switch-in) and with Haze on both sides. Under rules that do not bypass (the
alt-profile double) X Accuracy raises accuracy one stage as before.

**Design corrections found at source (the TODO draft was wrong on all three).**
1. *Bypass vs. stage:* Gen 1-2 skip the accuracy check (pokecrystal `BattleCommand_CheckHit`); Gen 3+ is a +1 stage
   (pokeemerald `ItemUseInBattle_StatIncrease`). Hence a rules-seam member, not a data change.
2. *A second use is consumed* in Gen 1 (pokered `ItemUseXAccuracy` has no refusal). The "won't have any effect" refusal is
   Gen 2 — a separate, still-unmodeled seam member.
3. *No narration of its own:* a dedicated `XAccuracyApplied` event was designed, then deliberately removed — `ItemUsed` is
   the whole narration; no active-effect indicator (user decision).

**Shipped.**
- `IBattleRules.XAccuracyBypassesAccuracyCheck` (Gen 1 true; `TestAltProfile` false; `DelegatingBattleRules` passes
  through). `BattleState.UsingXAccuracy`, cleared by the per-battle reset and by Haze on both sides.
- `ItemEffectContext.Rules` and `ItemAction`'s `rules` parameter are now **required** (the silent Gen 1 default was removed
  at `requirements-review`'s request). `BattleBoostItemEffect` sets the flag instead of raising the stage when the rules
  bypass.
- `AttackAction.ResolvePreDamageGates` skips the threshold and RNG draw when the flag is set; the OHKO speed gate runs
  first, so it is not rescued. This engine has no untargetable Dig/Fly turn — a recorded gap (`TODO.md` §3.1).
- Data: the x-accuracy row is otherwise unchanged (+1 accuracy stage) but `ItemMapper.ApplyGen1Gameplay` overrides its
  `Description` to "Your moves skip the accuracy check for the rest of the battle."; `items.db`'s one row updated to match
  (verified row-by-row vs HEAD: 28 rows, one changed, Description only; WAL checkpointed). `DATA_IMPORT.md` records the
  exception. Gen-variable surface: the bypass itself and (unmodeled) the Gen 2 second-use refusal — `GENERATION_SEAMS.md`
  §2 row + §5.0.2, `GENERATION_PROFILE.md` §3, `STATE_MODEL.md`, `GEN_DIFFERENCES.md`.
- **Tests:** `XAccuracyContractTests` (10) incl. `XAccuracyMakesAFasterOhkoUserLandThroughMaxedEvasion`;
  `ItemEffectTests`, `ItemActionBattleTests`, `BattleForcedSwitchTests`, `UniqueMoveEffectContractTests` additions;
  `ItemImportTests` description pin.
- **Sources verified:** pret/pokered `engine/battle/core.asm` `MoveHitTest`, `engine/items/item_effects.asm`
  `ItemUseXAccuracy`, `haze.asm` `HazeEffect_`/`CureVolatileStatuses`; pokecrystal `BattleCommand_CheckHit`; pokeemerald
  `ItemUseInBattle_StatIncrease`.

**Gates.** `format-gate` PASS (311 files); `test-runner` .NET 1742/1742, tsc clean, Vitest 311/311;
`requirements-review` 7 discrepancies, all fixed at user direction; `pr-review` CHANGES-REQUESTED on 3 comment-budget
items, all fixed at user direction (comment-only; no second pass).

---

## Psychic's Special-drop chance + Full Restore on a statused full-HP creature ✅ DONE (2026-10-04)

**Was** `TODO.md` §1 row 1 / §3.2 items (a) and (b) of "Three data/engine fixes". The third item, X Accuracy, shipped
separately (see the X Accuracy section above). Both fixes verified at pret/pokered 2026-10-04. Player-visible (Full Restore) →
`PRODUCT_SPEC.md` §5 *In-battle item party-targeting*.

**(a) Psychic's Special-drop chance (S).** `moves.db` carried 10 in `EffectChance` and `StatEffectChance`; Gen 1 is
33% (`engine/battle/effects.asm` `StatModifierDownEffect`: `cp 33 percent + 1`; `data/moves/moves.asm`
`PSYCHIC_M, SPECIAL_DOWN_SIDE_EFFECT, 90, PSYCHIC_TYPE, 100, 10`, the only move with that effect).
- **Acceptance:** Psychic's imported row carries 33/33 and a re-import cannot restore 10.
- **Shipped:** `"psychic"` joins the 33% group in `MoveImport.ApplyGen1Corrections` (as `acid`); the `moves.db` Psychic
  row `EffectChance`/`StatEffectChance` 10 -> 33 (verified row-by-row vs HEAD: one row changed; the WAL was
  checkpointed into `moves.db` first, since the Web csproj copies `*.db` only).
- **Tests:** `MoveMappingTests.Layer2Correction_Psychic_SpecialDropChanceIs33`; `("psychic", 33)` rows in both
  `SecondaryChanceDataContractTests` theories; the wrong `// 10%` comment in `SecondaryEffectContractTests` removed.
- Gen-variable surface: none (move data, resolved at import — `ARCHITECTURE.md` §2.6). Data vs runtime: importer +
  `moves.db`, no engine change. `DATA_IMPORT.md` deliberately does not list individual corrections (its policy: the
  switch itself is the record).

**(b) Full Restore on a full-HP creature with a status (S).** `HealingItemEffect.CanApply` required HP < max, so it
refused. Gen 1 `ItemUseMedicine` (`engine/items/item_effects.asm`) at full HP turns FULL_RESTORE into FULL_HEAL when a
status is present (cures it, item consumed) and refuses only when there is none.
- **Acceptance:** full HP + status -> status cured, item consumed, no zero-amount `Healed` event; full HP and no
  status -> still refused, not consumed.
- **Shipped:** `ItemEffects.cs` `HealingItemEffect.CanApply`/`Apply` plus private `CuresStatus`: at full HP with a
  major status a `CuresAllStatus` item cures it and is consumed with no `Healed` event. Confusion-only and fainted
  targets stay refused; Potion at full HP with a status stays refused. Gen-variable surface: none identified
  (`GENERATION_SEAMS.md` §5.0.2 note added). Data vs runtime: runtime only (the item row was correct).
- **Tests:** `ItemEffectTests` (cure with no `Healed`; no-status refused; Potion at full HP with status refused;
  confusion-only; fainted with status; Toxic counter reset; Sleep counter cleared); `ItemActionBattleTests`
  `UsingFullRestore_*` (consumed / not consumed); `timeline.test.ts` "narrates a status-only Full Restore".
- **Open aside (not done):** `Creature.FullHeal` and `ReviveItemEffect` duplicate `ClearStatus`'s reset instead of
  routing through it (kept in `TODO.md`).

**Gates.** `format-gate` PASS; `test-runner` .NET + tsc + Vitest green; `requirements-review` 4 discrepancies, all
fixed at user direction (confusion-only test, counter/fainted tests, docs, Healed-omission narration confirmed intended
+ Vitest case); `pr-review` CHANGES-REQUESTED on 5 comment-budget lines, all deleted at user direction (no second
pass).

---

## E2E repairs after the species-data import ✅ COMPLETE (2026-10-06)

**Was** `TODO.md` §1 row 5 / §6 "E2E repairs after the species-data import" (S). Phase 1 implemented 2026-10-04 and
confirmed by the user's 2026-10-06 full-suite run (36/38); phase 2 (the two remaining failures, below) implemented and
confirmed green by the user 2026-10-06 (`.\e2e.ps1 -Spec evolution` and `-Spec reward-drop` pass). Test-only; no
player-visible behavior, so no `PRODUCT_SPEC.md` entry.

**Phase 2 — the two remaining failures (traced from failure screenshots, specs and `helpers.ts`; trace zips not
unpacked).**
- **`evolution.spec.ts` ALLOW — a helper race, not the species data.** The screenshot showed the evolved CHARMELEON
  killed by a Boss PINSIR with `Run over — 3 wins` in the log, which `expectRunFlowsOn` counts as the run continuing.
  But `playCurrentRunUntil` re-read the log mid-iteration (`helpers.ts:393`) and returned `false` on "Run over" without
  re-asking the caller's `reached` predicate, so a run ending between the loop's two checks reported a stall.
  **Fix:** that line returns `reached(page)` instead of `false`; callers whose predicate ignores "Run over" still get
  `false`.
- **`reward-drop.spec.ts` — seed 1 no longer rolled a drop.** The screenshot showed `BATTLES WON 1` and the run dead in
  battle 2 with no reward modal; `BattleDropChance` is 0.85 (`RewardCalculator.cs:24`), so seed 1 landed the 15%.
  **Fix:** the spec walks a short seed list (1-6) until the reward modal appears, as its own comment prescribed — no Dev
  Mode drop-forcing flag (product code for a test-only problem).
- **Acceptance:** `.\e2e.ps1 -Spec evolution` and `-Spec reward-drop` pass when the user runs them — met 2026-10-06.
  Design: test-only. Gen-variable surface: none. Gen 1 source: pokered base stats (the 85% drop rate is run-layer
  tuning, not Gen 1). Data vs runtime: neither (spec/helper code only). Quirk asserted: a run ending ("Run over") after
  an answered evolution offer is the run flowing on, and the evolved form is the active creature. Dependencies: none
  (the BST tier-band decision settled 2026-10-06, `TODO.md` §9).

**Phase 1 record.**

**Context.** A 2026-10-04 full-suite user run went 34/38; the failures follow the species-data import (real Gen 1
base stats and base experience). Causes traced from screenshots, specs and helpers; trace/video not opened.

**What shipped.**
- `e2e/starter-select.spec.ts`: Charizard BST pin 449 -> 425 (real Gen 1: 78+84+78+100+85).
- `e2e/helpers.ts`: new exported `answerPokeCenterIfPresent` (clicks HEAL on
  `.recovery-modal[aria-label="Poké Center recovery"]`); `playCurrentRunUntil` calls it by default, beside
  `leaveShopIfPresent`/`dismissRewardChoiceIfPresent`. New `PlayOpts.pokeCenter?: 'heal' | 'leave'` (default `'heal'`).
- `e2e/poke-center.spec.ts`: passes `pokeCenter: 'leave'` to its `walkSeedsUntil`, because its target is that modal
  (same auto-answer race as `drafts: 'leave'`). A design addition beyond the original TODO text.

**Confirmed (user run, 2026-10-06, 36/38):** `starter-select`, `poke-center` pass. `forced-switch` (originally a
phase-2 suspect, seed-walking to a party of two) also passes with no change. `evolution` failed for a different,
helper-side reason (phase 2, above).

**Gates.** `format-gate` N/A (no `.cs`); `test-runner` `.\test.ps1 -Web` PASS (tsc clean, Vitest 310/310);
`pr-review` skipped (test-only); `requirements-review` N/A.

---

## `test.ps1 -Filter` — one sanctioned path for single-test runs ✅ DONE (2026-10-04)

**Was** `TODO.md` §1 row 2 / §7.1 "`test.ps1 -Filter` (S)". Dev-script change; no player-visible behavior, so no
`PRODUCT_SPEC.md` entry.

**Why.** `test.ps1` could not run a subset of the .NET suite, so `CLAUDE.md` documented a raw `dotnet test --filter`
that bypassed its `TEST SUMMARY`; the rule is that every test run goes through `test.ps1`.

**Acceptance.** `.\test.ps1 -Filter AbandonTimerTests` runs only the matching tests and prints the normal summary
block with the filtered counts; with no `-Filter` the behaviour is unchanged; `CLAUDE.md`'s single-test command
points at it. Gen-variable surface: none. Gen 1 source: N/A (tooling). Data vs runtime: neither. Dependencies: none.

**What shipped** (differs slightly from the drafted entry).
- New `[string]$Filter` parameter on `test.ps1`. A bare word becomes `FullyQualifiedName~<word>`; any value
  containing `=~!|&()` is passed to `dotnet test --filter` as-is.
- `-Filter` with no suite switch implies `-Dotnet` only, so it can never trigger the "run everything incl. E2E"
  default. With only `-Web`/`-E2E` given, it is ignored with a notice.
- A filter that matches nothing reports `FAIL '0/0 - filter matched no tests'` and exits 1 (the draft said a `0/0`
  report; `dotnet test` itself exits 0 on zero matches, which must not read as a pass).
- `CLAUDE.md`'s "run a subset by name" command is now `.\test.ps1 -Filter <ClassOrMethodName>`; the raw
  `dotnet test --filter` mentions in `.claude/AI_CONTEXT.md` and `.claude/agents/test-runner.md` were retargeted.

**Verification.** Run directly: `-Filter AbandonTimerTests` gave PASS 3/3; `-Filter NoSuchTestAnywhere` gave FAIL 0/0,
exit 1.

**Gates.** `format-gate` N/A (no `.cs`); `test-runner` replaced by the direct verification above; `pr-review` and
`requirements-review` N/A (dev script).

**Not covered.** The pre-commit hook's own direct `dotnet test` call remains in the "Pre-commit hook gaps" item.

---

## R1d-b — the abandon-timer race ✅ DONE (2026-10-03)

**Was** `TODO.md` §1 row 2 / §2 "R1d-b", designed in `RECONNECT_RESILIENCE.md` (section removed from that doc once
shipped). Web-layer reliability fix; no player-visible behavior change, so no `PRODUCT_SPEC.md` entry.

**What was wrong.** `ActiveBattle.ScheduleAbandon`'s continuation tested task state (`t.IsCanceled`), not whether
*that* timer was still the current one. If the grace delay completed at the instant a reconnect called
`CancelAbandon()`, the continuation was already scheduled and called `Input.Cancel()` on a live run, killing the
run on a successful reconnect.

**Acceptance.** A timer whose grace elapsed after it was cancelled or replaced never cancels the input.

**What changed.** `creaturegame.Web/Battle/GameSessionManager.cs`: `ScheduleAbandon` returns the armed
`CancellationTokenSource`; its continuation calls `OnGraceElapsed(cts)`, which, under `_lock`, acts only if `cts` is
still the current `_abandonCts` (reference-equal) and not cancelled, then nulls the field and calls `Input.Cancel()`
inside the lock (`Cancel` completes TCSs with `RunContinuationsAsynchronously`, so no re-entrancy). `CancelAbandon`
already nulls the field, which makes the reference check work.

**Tests.** `tests/creaturegame.Tests/Integration/Web/AbandonTimerTests.cs`, deterministic (no sleeps): the current
timer cancels the input; a reconnect-cancelled timer does not; a replaced timer does not.

**Gates.** `format-gate` pass; `test-runner` and `pr-review` skipped by the user (tests run manually);
`requirements-review` not applicable.

---

## Bag scope decision — per-run; meta layer later; no server-restart saves ✅ DECIDED (2026-10-03)

**Was** `TODO.md` §1 #1 / §8 "Bag scope" (*per-run vs. meta-progression*), which gated bag persistence, `save.db`,
Catch and stone evolutions. Decision record (the why, consequences, code pointers) lives in `ARCHITECTURE.md` §2.12.

**Rulings (user)**
- The `Bag`, `Wallet` and party are **per-run**: built fresh at run start, gone when the run ends.
- A roguelite **meta-unlock layer** is the eventual direction; **unplanned** (needs its own `/plan`).
- **No server-restart-surviving saves** (`save.db` / `PlayerSave`) during the development phase — declined and parked
  (design kept in `TODO.md` §4.2); only the client-side session resume exists.

**Effect:** Catch and stone evolutions are no longer gated on persistence. Doc-only; no player-visible change, so no
`PRODUCT_SPEC.md` entry.

---

## Process gates hardening — DoR hard gate + docs-cleanup last + hook stamp ✅ DONE (2026-10-03)

**Why.** A 2026-10-03 audit of `TODO.md` showed the Definition of Ready and `docs-cleanup` had not been upheld:
resolved items were still open, code comments and `GEN_DIFFERENCES.md` stated wrong Gen 2 type-chart facts, and
designs (the R1d reconnect designs) sat inside the TODO. The user directed that both gates become non-negotiable and
mechanically checked. Process tooling only — no player-visible behavior, so no `PRODUCT_SPEC.md` entry.

**What changed**
- `CLAUDE.md` — new top-level **Process gates** section. **Gate 1 — Ready before code:** no implementation starts on
  a `TODO.md` entry that is not DoR-complete; the assistant audits the entry against the DoR in its reply and, if
  gaps exist, refuses and lists them. **Gate 2 — Done means `docs-cleanup` ran, last.**
- **Gate order (fixed):** `format-gate` → `test-runner` → `requirements-review` (battle/stat/move work) →
  `pr-review` (product code or a seam) → **`docs-cleanup` always last**. It was step 1; moved last so it reports
  against the final tree. Any later change (code or docs) re-runs it. Updated in `CLAUDE.md`,
  `.claude/AI_CONTEXT.md` (list reordered and renumbered), `docs/DEFINITION_OF_DONE.md`,
  `.claude/agents/pr-review.md`, `.claude/agents/docs-cleanup.md`, and `docs/PRODUCT_SPEC.md`'s "How this doc grows".
- `docs/DEFINITION_OF_READY.md` — new **Enforcement — no code before Ready** section.
- `docs/TODO.md` — Gate-1/Gate-2 bullets, an entry template, and a **Ready?** (DoR audit) column on the §1 table.
- `.claude/agents/docs-cleanup.md` — gained the **Gate-1 audit** (report a `GATE-1 BREACH` for an item whose entry
  lacked DoR fields or did not exist) and the stamp as its last act.

**Mechanical enforcement.** `.githooks/stamp-docs-cleanup.sh` writes `.git/docs-cleanup.stamp`; it is run as
`docs-cleanup`'s last tool call. `.githooks/pre-commit` blocks a commit if there is no stamp, or if any staged file
is newer than it. `.githooks/post-commit` consumes (deletes) the stamp so every commit needs a fresh one.
`DOCS_CLEANUP_BYPASS` exists but is human-only (the hook warns and passes). Tested with five scenarios: no stamp →
blocked; fresh stamp → passes; staged file touched after the stamp → blocked; bypass → warns and passes;
post-commit removes the stamp. All behaved correctly.

**Honest breaches committed before the rule existed (same session, 2026-10-03)**
- This work itself had no prior `TODO.md` entry — implemented directly on the user's conversational instruction.
- The R1d reconnect designs were written, and the species base-stat / `BaseExperience` fix (`9b4a7e9`) was
  implemented, without DoR-complete entries (the species fix had a TODO bullet but lacked the DoR fields).
- Commits `2aa3f08` and `be2bac7` were made without a `docs-cleanup` run (the user instructed the commit
  explicitly; the batch was itself a docs reorganisation).

---

## TODO.md rehaul — finished records moved out of the live list ✅ DONE (2026-10-03)

Everything below was **copied verbatim** from `TODO.md` when it was rebuilt as an active-work-only file
(the rule: *finished work lives here, not in the TODO*). Nothing was summarised or edited; the blocks keep
their original wording, including section-relative phrases such as "below" and "above". Open items that
sat inside these sections were carried into the new `TODO.md`. Headings inside each block are shown as
they were.

### 1. The old header narrative: "Current state (2026-09-29)", the Tier 1–5 list and the notes under it

````markdown
## Current state (2026-09-29)

The Gen 1 battle engine is **feature-complete** (all 165 moves, XP & level-up, learnsets, AI move selection,
EV / Stat-Exp gain, evolution, in-battle item system incl. **Revive/Max Revive** and full party-targeting for
Healing/StatusCure/PpRestore/Revive), and the roguelite run layer on top is playable end-to-end: the
**Encounter Logic** biome-graph run (biome pick → randomised 4–6 nodes → Poké Center → next biome, per-run
randomised **Town Map**, depth-scaled foes), the full **roster** (party of 6, both post-battle acquisition
channels — themed draft + boss catch, between-biome lead choice, forced faint-switch, and the voluntary
**In-Combat Switching**), the **Run Economy** (gold + rewards + the spend-gold **Shop node**), the **Reward
Choice** modal (now including **TM/HM — Move-Teach Rewards**, a second move-acquisition channel offering a
legal TM move as a reward-card pick — no HMs), the **level-aware XP curve + trainer bonus + Innate Party XP Share**,
**Creature Naming** (a cancelable nickname on every acquisition path), **Creature Identity** (per-run creature
ids; the event wire and client route by id, not display name), **Session Resume** (refresh/reopen-safe
`gameId` persistence), the **CHECK POKEMON party-member picker**, the **Settings Menu** (sound volume + a
three-tier difficulty/XP-pace dial), and **Generation Profile** Stages 1–4c (the generation axis, content
scoping, and the Kanto Sage-skinned Town Map) are all done and archived (→ `TODO_ARCHIVE.md`).

**Next up — tiered, restructured 2026-09-27 after a full pass over every open item in this file** (the
2026-09-12 tiering's Tiers 0/1/3/3b are now fully shipped and archived, and are folded out of the list below —
see `TODO_ARCHIVE.md` for their full records). Tiers are ordering, not strict sequence: Tier 1 is a standing
user-sequenced commitment (2026-08-04) that stays ahead of Tiers 2–3 regardless; the rest is priority, not a
hard dependency chain.

- **Tier 1 — Generation Profile Stage 4d+** (the jointly-iterated surface catalog) — make Gen 1 an explicit,
  swappable profile so a generation switch changes content, menus and look, not just battle math. **`/plan`
  DONE (2026-07-29; Stage 4 re-planned as v2 on 2026-07-31)** — full design in
  [`GENERATION_PROFILE.md`](GENERATION_PROFILE.md). **Stages 1–3 complete; Stage 4: 4a/4b/4c shipped, 4d+
  open** (Stage 5 is the standing falsification rule) — task entry + staging below. **Sequenced ahead of Tiers
  2–3 (2026-08-04, user's call).**
- **Tier 2 — Item Acquisition · Bag Persistence · Catch** — the deferred cluster, unblocked by the acquisition
  channels. Bag-scope decision (per-run vs. meta-progression) first, then `BallItemEffect`/catch
  formula/animation. *(Item acquisition itself is already done via the Run Economy; bag persistence + catch
  remain.)*
- **Tier 3 — Game Loop & Progression** — progressive difficulty (good pairing point for the remaining
  per-area encounter-table question — see *Known Gaps* — now that evolved forms, stone lines included, are
  level-floored via **Species selection respects each species' evolution-chain floor**), the `PlayerSave`/`save.db`
  layer (+ the heavier session-persistence option beyond the lightweight **Session Resume** already shipped),
  Stone evolutions (waits on Catch above). Party + between-biome lead + forced-switch are done.
- **Tier 4 — opportunistic polish + test-infra loose ends:** Web UI Polish (move-specific animations, text
  feel, sprite FX joint sketch, Escape=B-cancel, `ConsoleInput`), and the test-infra items below (CI E2E step, `data-testid`, visual-regression, the
  `evolution.spec.ts` gap, `GameSessionManager` connection-lifecycle coverage).
- **Tier 5 — reference/housekeeping, no urgency:** Multi-Generation Data Model & Schema, User Documentation,
  and the "watch, don't refactor speculatively" Tech Debt items.

**Repo-wide code review sweep (2026-10-02) — findings awaiting adjudication**, tiered **R1–R4** in
*Repo-Wide Code Review Sweep* below (R1 = players get stuck or lose control, R2 = correctness/fidelity/safety,
R3 = robustness/UX/a11y, R4 = hygiene/nits). Separate from Tiers 1–5; the user places each item.

**Open, unplanned, not placed in the tier list above:** Gen 1 has no end-of-turn residual phase — `Battle`'s
turn shape differs from the real games' (see *Known Gaps* below). Needs a `/plan` before it can be tiered.

**E2E flakiness note** (kept for the lesson, not as open work): `status.spec.ts` **fixed 2026-07-15** — root
cause was a spec asserting a transient badge, not an engine bug; see *Browser-Based UI Testing* for the
seed-≠-determinism lesson it taught. Still live: `endless-chain.spec.ts` *"a run ends when the player faints"*
failed once in a full 2026-07-26 suite run — no `Run over` log line after 1m10s — but passes in **7.3 s** run
alone; consistent with the documented "a long run accumulates abandoned server-side runs" degradation, not a
code defect. `voluntary-switch.spec.ts` was failing standalone until 2026-10-02 (draft gate + seed drift after
`0eb0d53`); fixed with a Dev-Mode `forceDraft` — only its ~3 min runtime remains open (*Browser-Based UI Testing*).
(Web UI polish, Multi-Generation groundwork, User Documentation, and test-infra items are Tiers
4–5 above, not repeated here.)

**Settings Menu** — sound volume + difficulty→XP bonus, both shipped and archived (→ `TODO_ARCHIVE.md` →
*Settings Menu — sound volume + difficulty (XP bonus) controls*); the difficulty dial's self-referential-scaling
limitation is a known, user-waived follow-up, not open work.
````

### 2. Item Acquisition · Bag Persistence · Catch — the intro, "built vs. stubbed" and the DONE item-acquisition gate

````markdown
## Item Acquisition · Bag Persistence · Catch  ⟵ item acquisition DONE via Run Economy; bag persistence + catch remain

**One interlocked cluster, deliberately deferred together** — each depended on the previous and on the
Encounter Logic gate, which has since shipped (Encounter Logic Phase 4, archived) and cleared item acquisition
itself (via the Run Economy, below). Bag persistence and catch are what remain open:
- **Acquisition** can't be designed until the encounter / eligibility model exists (drop rates are meaningless
  against an undefined distribution).
- **Bag persistence** is meaningless until acquisition defines *what's* in the bag and *when* it's earned.
- **Catch** is just one acquisition channel, and a random high-BST catch is the canonical balance hazard.

> **"Catch" is likely a misnomer.** The player may receive Pokémon several ways — in-battle capture,
> post-battle rewards, gifts/offers, picking from a curated set. Treat this as a broader **acquisition** layer
> when designed; in-battle "catch" is one channel, not the whole feature.

### Current state — built vs. stubbed (code anchors)
- **Bag is transient** — `Items/Bag.cs` is in-memory `id → qty`, reseeded every run, never saved. Per-run:
  consumed items stay gone; the Poké Center refills HP/PP/status, not the bag.
- **Item acquisition (the item side) is now DONE** — the **Run Economy** replaced the old ×20 test loadout:
  `EncounterFactory.BuildStartingBag` seeds a curated modest start and battle-win + Treasure/Mystery drops grow
  it (web-layer `RewardCalculator` policy). So *item* acquisition is solved; **bag persistence** and **catch**
  (below) are the remaining, still-deferred pieces of this cluster.
- **Poké Balls are imported data only** — mapped to `ItemCategory.Ball`, but `ItemEffects.For(Ball)` returns
  null ⇒ `ItemUseFailed`. The frontend hides Ball via `bag.ts isUsableInBattle` (Revive shipped 2026-07-19 and
  is now conditionally shown — see `TODO_ARCHIVE.md` → Revive Items). `CatchRate` is already imported on
  `PokemonSpecies` ✓.

### 1 — Item acquisition (the design gate) · ✅ DONE via Run Economy
- [x] The item-acquisition model is the **Run Economy** (see archive): battle-win drops + Treasure/Mystery
  rewards, gated by the web-layer `RewardCalculator` (skewed rates so a lucky early haul can't trivialise a run),
  replacing the fixed loadout. The between-encounter **Shop node** (spending gold) also shipped and is archived
  (→ `TODO_ARCHIVE.md` → *Run Economy — gold, item rewards, transient bag & Treasure/Mystery nodes*, "Shop node"
  follow-up). Nothing remains open under this heading.
````

### 3. Game Loop & Progression — the finished bullets and the section preamble

````markdown
## Game Loop & Progression

**Prerequisites:** Catch Mechanic, `PlayerDbContext` / `save.db`. Intentionally deferred until combat fidelity
is fully ironed out (the battle sim is the foundation). The **Endless Battle Chain** (done) is the first minimal
slice; the items below are what it deliberately leaves out.
````

### 4. Game Loop & Progression — voluntary switching (done)

````markdown
- [x] **Voluntary in-battle switching** — a SWITCH turn action to swap the active creature mid-fight. ✅ DONE
  (2026-07-25) as **In-Combat Switching** (all three stages incl. the out-of-PP menu affordance); full record
  archived in `TODO_ARCHIVE.md`.
````

### 5. Game Loop & Progression — refresh/reconnect-safe session handling (done)

````markdown
- [x] **Refresh/reconnect-safe session handling** — the lightweight `gameId`-persistence option. ✅ DONE
  (2026-09-14) as **Session Resume**; full record archived in `TODO_ARCHIVE.md`. The heavier `PlayerSave`/
  `save.db` option (survives a server restart/redeploy, not just a client refresh) stays deferred to Tier 3
  (this section).
````

### 6. Game Loop & Progression — cross-encounter status persistence (done)

````markdown
- [x] **Cross-encounter status persistence** — DONE (2026-06-10); major status carries across chain encounters,
  volatiles reset per battle. See `STATE_MODEL.md §2` and `TODO_ARCHIVE.md`.
````

### 7. Generation Profile — the goal, the locked decisions, and Stages 1a–4c (incl. the Kanto Sage ornament pass and all four Town Map steps)

````markdown
## Generation Profile — make Gen 1 an explicit, swappable profile  ⟵ OPEN, `/plan` DONE (2026-07-29)

> **Full design: [`GENERATION_PROFILE.md`](GENERATION_PROFILE.md).** This entry is the task; that doc is the
> design (staging detail, the boundary rule, the falsification harness, DoR coverage).

**The goal.** A generation switch should change the game *completely* — content, region, menus and look, not just
battle math. Today "generation" is a **battle-math axis only**: four seams injected where `Battle`/`Creature` are
built. Everything else is Gen 1 **by assumption, not by seam**.

**Designed against Gen 1 alone — no Gen 2 content is built here. Upward compatibility is the deliverable.**

**Decisions locked with the user (2026-07-29):** (1) Gen 1 only, upward-compatible; (2) presentation is per-gen in
both senses — reskin **and** menu structure; (3) the roguelite layer is **flavour-only** (same node kinds, same
flow, same possibilities — this is what keeps `RunRules` gen-neutral); (4) one generation per run, chosen at run
start, threaded like `Difficulty`; (5) skin = Gen 1's layout **grammar**, not its palette (authentic 4-colour DMG
green rejected — it would discard the type-badge colours and the contrast tuning in `index.css`); (6) battle menu
= Gen 1's **2×2 grid with today's four verbs** (literal `FIGHT`/`PKMN`/`ITEM`/`RUN` rejected — `RUN` is not a turn
action in this engine, so it would mean adding a flee feature, contradicting decision 3).

> ⚠️ **Ship-blocking risk: upward compatibility is unfalsifiable with one profile.** You cannot prove a seam is
> generation-agnostic when only one implementation exists — exactly the trap `GENERATION_SEAMS.md §5.0.1`
> documents (two leaks that passed review *and* tests). Mitigation: a **test-only `TestAltProfile`** giving every
> seam a second implementation. It is **not Gen 2** and carries no fidelity claim. Each stage lands with its leg
> of it; a stage without one has demonstrated nothing.

- [x] **Stage 1a — the axis + the `GameSessionManager` composition point** ✅ DONE (2026-07-29). New
  `creaturegame/Generations/` namespace: `Generation` enum, `GenerationProfile` record (all-`required`
  properties, so a new slice breaks every profile that omits it — a compile error as the reminder),
  `Gen1Profile`, `GenerationProfiles` registry. Threaded `StartGameRequest.Generation` → `ParseGeneration` →
  `RegisterSession` → `PendingSession` → `AttachConnection` → `ProfileFor`, mirroring `Difficulty`; parse +
  lookup `internal` so tests hit the real path. `TypeChart`, `BattleRules` (previously never passed — `Battle`
  fell back internally), `EvolutionRules` and the AI are now read off the profile **explicitly**. Registry
  **throws** on an unregistered generation rather than serving Gen 1, with the boundary parse guaranteeing it
  never sees untrusted input. Covered by `GenerationProfileTests` (14 cases) + `TestAltProfile`, Stage 1's
  falsification leg.
  - **AI decision (the §4.3 open question): the AI is on the profile.** `Gen1TrainerAi` is generation-*named*
    but documents itself as a "generation-blind selection policy" whose Gen 1 leanings live in its evaluators —
    so the whole construction is exposed as one `BuildAi` factory rather than pretending the policy class is
    per-generation.
- [x] **Stage 1b — `EncounterFactory`'s generation-awareness** ✅ DONE (2026-07-29). `IStatCalculator` threaded:
  `EncounterFactory.BuildCreature` now calls `profile.BuildStatCalculator(rng)` instead of hardcoding
  `new Gen1StatCalculator(rng)`. Profile passed to all 4 `BuildCreature` callers and threaded through the public
  entry points `CreatePlayerSetupAsync`, `CreateEnemyAsync`, `BuildDraftSupplier`, `BuildBossCatchSupplier` — all
  **required, never defaulted** (a `?? Gen1…` default would reintroduce the silent-fallback hazard the feature
  exists to remove).
  `EncounterFactory.ActiveGeneration` (the hardcoded `private const int = 1`) is **deleted**; its 6
  learnset/evolution DB queries now filter on `(int)profile.Generation` — this was the repo's most concrete
  "Gen 1 by assumption" and a second source of truth for the generation. `ResolvePlayerEvolutionAsync` now takes
  the whole `GenerationProfile` instead of a bare `IEvolutionRules`, so the generation used to QUERY edges and
  the rules used to JUDGE them can never disagree.
  The duplicate `PlayerOverviewDto.ActiveGeneration = 1` const is also deleted: `From(Creature, Generation)` now
  stamps the run's real generation, backed by a new `ActiveBattle.Generation` field (carried from the claimed
  `PendingSession`) and `GameSessionManager.GetGeneration(gameId)`, which returns null (→ 404) rather than
  defaulting to Gen 1 for an unknown run.
  **Falsification leg (Stage 5's standing requirement):** `TestAltProfile.BuildStatCalculator` previously returned
  `new Gen1StatCalculator(rng)`, making it useless as a probe — threading the profile and forgetting to thread it
  produced identical creatures. It now returns an `AltStatCalculator` stamping a sentinel DV of 99 (outside Gen 1's
  0–15 range) on every stat, exposed as `TestAltProfile.SentinelDv`.
  Covered by `EncounterFactoryGenerationProfileTests` (8 tests: **all four** `BuildCreature` callers probed —
  player, enemy, themed draft, boss catch — plus 2 data-filter probes over a
  `Gen1Profile.Instance with { Generation = (Generation)2 }` profile the DB has no rows for, and 2 controls
  proving the probes aren't vacuous); verified restoring both hardcodes fails exactly the probes while both
  controls still pass. The two REST-side legs the encounter probes can't reach are pinned separately:
  `PlayerOverviewDtoTests.From_StampsTheRunsGeneration_NotAHardcodedGen1` (the DTO's generation stamp, asserted
  with a non-Gen-1 value so re-hardcoding `1` cannot stay green) and `GenerationProfileTests`'
  `GetGeneration_*` pair (the `RegisterSession` → session → REST read chain, incl. null-not-Gen-1 for an
  unknown run).
  *(This absorbed what Stage 2 scoped as "where content filtering is asked for" — `ActiveGeneration` already
  was that filter, so wiring it here was cheaper than inventing a parallel socket.)*
- [x] **Stage 2a — the type roster** ✅ DONE (2026-07-30). `GenerationProfile.TypeRoster`
  (`required IReadOnlySet<DamageType>`) states **which types exist in this generation**; `Gen1Profile` supplies
  the 15 in `DamageType` declaration order, so diffing it against the enum shows exactly the three later
  arrivals missing. `DamageType` itself keeps all 18 and stays gen-blind — it is a vocabulary, not a claim.
  The consumer is the region-content invariant, promoted to production code: **`Biomes.UnhomedTypes(region,
  roster)`** + `Biomes.HomedTypes(region)` *(as-built note: Stage 3 re-signatured both to take a biome roster —
  `UnhomedTypes(biomes, roster)` / `HomedTypes(biomes)` — see the Stage 3 entry)*. The roster is a **parameter,
  not a constant** — that is the upward
  compatibility, since a 17-type generation must re-derive "every type is homed" rather than inherit Gen 1's
  answer (`ENCOUNTER_DESIGN.md §2.3`). `BiomeTests`' own hardcoded 15-type array is **deleted** in favour of
  `Gen1Profile.Instance.TypeRoster` — it was a second source of truth for the roster, the same hazard Stage 1b
  removed with `EncounterFactory.ActiveGeneration`.
  **Falsification leg:** `TestAltProfile.TypeRoster` = Gen 1's 15 **plus Dark and Steel**, built by adding to
  Gen 1's set so the two can't drift apart for reasons unrelated to the probe. Kanto homes neither, so
  `UnhomedTypes_IsMeasuredAgainstTheProfilesRoster_NotAFixedGen1List` pins that exactly `[Steel, Dark]` comes
  back. **Verified by sabotage:** re-hardcoding Gen 1's roster inside `UnhomedTypes` fails that test alone while
  the other 25 biome tests (incl. `Kanto_HomesEveryGen1Type`) stay green. Also
  `Gen1Profile_RostersThe15Gen1Types_AndNoneOfTheLaterArrivals`, which names the three absences rather than only
  counting to 15 (a count alone would survive swapping Fairy in for Ghost).
  **Deliberately unchanged, and corrected mid-review:** the client has **three** per-type tables, and only
  `TypeBadge.tsx` (18 colours) is a real gen-blind vocabulary. `bossTrainer.ts`'s `NAMES_BY_TYPE` and
  `mapGlyphs.tsx`'s `TYPE_ICON` each hold **15** — a second and third copy of Gen 1's roster, i.e. the very hazard
  this stage deleted from `BiomeTests`, still standing on the client. (`requirements-review` caught this; the
  write-up had claimed all three "keep every type". The wrong claim is kept visible in `GENERATION_PROFILE.md`
  §5(a) rather than deleted.) **Handed to Stage 4, not waived** (user, 2026-07-30): wiring them needs the client
  to *hold* the roster, which needs §7.2's generation channel — Stage 4's own work. Both degrade gracefully today
  (generic name / `t-Normal` glyph), so it is a single-source-of-truth fix, not a bug fix. Tracked in
  `GENERATION_PROFILE.md` §7.2's scope note. **Honest scope:** no *runtime* decision reads the roster yet — the
  encounter pool and biome map are gated on content, which is 2b and Stage 3; the invariant is enforced by a unit
  test, not by anything a content author editing `Biomes.Kanto` would hit (user-accepted 2026-07-30).
- [x] **Stage 2b — species / move / item content filtering** ✅ DONE (2026-07-30). `IContentScope` —
  `Species` / `Moves` / `Items`, each `IQueryable<T> → IQueryable<T>` — is now a profile slice
  (`GenerationProfile.ContentScope`), with `Gen1ContentScope` as the **documented no-op stub** of
  `GENERATION_SEAMS.md §5.0`: every accessor returns its query untouched. Its doc names the exact fix it is a
  placeholder for (`all.Where(x => x.GenerationIntroduced <= 1)` — `<=`, not `==`) and states plainly that the
  stub becomes **wrong** the day a second generation's rows are imported, so the schema work has one place to
  land. Those columns and their import stay in *Multi-Generation* below.
  **`IQueryable`, not a predicate:** a `Func<T,bool>` would materialise the whole table before filtering and
  need re-plumbing later; composing onto the query means the eventual `Where` is translated to SQL by EF. The
  seam is already the right shape — only the implementation is outstanding.
  **All eight catalog reads in `EncounterFactory`** go through it: starter lookup, the run's move pool, the run's
  item catalog, the biome map's species pool, the wild-encounter pool, the draft's fought pool, the boss-catch
  lookup, the evolved-form lookup. The rule is *"no unscoped catalog read in this file"* — kept even for the
  evolved-form read, where the scope is redundant (the edges are already generation-filtered), because a rule a
  reviewer checks at a glance beats a per-site judgement call and the redundancy costs nothing. Learnsets and
  evolution edges need no scope member (they carry a real `Generation` column, filtered since Stage 1b); nor does
  `PokemonGameAvailability` (keyed by species id, only ever intersected with the scoped pool).
  **A consequence, not just a socket:** `ComputePlayableBiomesAsync` was explicitly *not* generation-scoped
  before — its doc comment said so — and now is, so a generation gets **the biomes its own content can fill**.
  That is the first *runtime* decision to read content scope, and it answers Stage 2a's honest-scope caveat that
  nothing yet did.
  **Falsification leg:** `TestAltProfile.ContentScope` admits only ids ≤ 20 across all three catalogs — an id
  ceiling being deliberately unlike any real generation's rule while sharing its shape. **One probe per catalog
  read, not per method**, because Gen 1's scope is an *identity function*: a site that skipped it entirely is
  indistinguishable from one that uses it, from inside Gen 1. Each probe carries its own Gen 1 control.
  **Verified by sabotage twice:** unscoping all eight sites fails exactly the eight new probes while all eight
  Stage 1b probes stay green; unscoping *only* `ComputePlayableBiomesAsync` fails exactly one, proving the biome
  probe pins its own read and not the starter lookup that shares its entry point. Two sites needed a tighter
  purpose-built scope than the ceiling and the reasons are recorded in `GENERATION_PROFILE.md` §5 (the biome map:
  ids 1–20 still fill more than `RunBiomeMapSize` biomes — measured; the evolved form: every Gen 1 line starting
  under id 20 also ends under it). Adding the slice also **broke a Stage 1b probe** whose boss species (Gyarados,
  130) the new scope filters out — fixed to an in-scope species, and worth expecting from each future slice.
  **Handed to Stage 3, not waived:** `SpeciesController.GetAll` still serves the unscoped dex. It is the one
  species read on no run path — it answers *before* a run exists, so there is no profile to ask — and it is
  exactly the starter picker Stage 3 makes server-authoritative. Ratified by the user 2026-07-30, along with the
  decision to keep `ComputePlayableBiomesAsync` scoped (i.e. *"a biome no in-scope species can fill is not
  playable"* is the intended cross-generation invariant, not an over-reach of a stubs-only stage).
  **The stub's premise was false, and was fixed rather than reworded** (`requirements-review` finding, user's call
  2026-07-30): `Gen1ContentScope`'s identity is justified by "the catalogs hold one generation's content", but
  `items.db` held **Max Revive**, a Gen-2 item imported as forward scaffolding and kept from players by a
  name-matched hold-out in `RewardCalculator.UsableItems` — so the seam was resting on a second, unrelated
  mechanism. The item is now **out of the import roster and out of `items.db`**, and the hold-out is **deleted**;
  eligibility there is categorical again, with a test pinning that no name-based filter returns. Max Revive comes
  back through the per-generation item schema — see the new *Per-generation ITEM data* item under
  *Multi-Generation* below, which is the scaffolding the user asked for in its place. Rule established: *the
  scaffolding a future generation needs is the schema, not a stray row.*
  **⚖️ WAIVED (user, 2026-07-30) — no test pins `items.db`'s actual contents.** `pr-review` raised it as a
  blocker: `ItemImport` is upsert-only, so it never deletes a row for a slug dropped from the allowlist, and a
  developer re-importing over a pre-2026-07-30 `items.db` would keep Max Revive in the catalog — where, with the
  `RewardCalculator` hold-out now gone, it would actually drop and stock. The new guard asserts the C# roster,
  not the table, so nothing in the suite would object. **Waived because production cannot ship it:** the
  Dockerfile copies the committed `items.db`, which is clean (28 rows, `revive`/50 only). The proposed fix, if
  this is ever revisited, is a live-db contract test asserting the `Items` name set equals
  `ItemMapper.Gen1BattleItemNames` exactly (both 28), mirroring `PokemonEvolutionDataContractTests` — ~15 lines.
  **Do not re-raise as a new finding.**
- [x] **Stage 3 — region, biomes, starters onto the profile** ✅ DONE (2026-07-31). Two new profile slices:
  `GenerationProfile.Region` (**identity/presentation only, never branched on** — the `Generation` sibling, kept
  for logging and Stage 4's client echo) and `GenerationProfile.BiomeRoster` (the consumed content;
  `Gen1Profile` reads it through **`Biomes.For(Region.Kanto)` — still the one door** to the authored registry).
  **The roster, not the enum, is the falsifiable slice** — `Region` has a single member, so only a substituted
  biome *list* can prove the run setup asks the profile; a coherence test pins the pair can't drift (every
  rostered biome carries the profile's region). `Biomes.HomedTypes`/`UnhomedTypes`/`Playable` now take a biome
  roster instead of a `Region`, so the coverage invariant and playability filter run against whatever roster a
  profile supplies; `EncounterFactory.ComputePlayableBiomesAsync` reads `profile.BiomeRoster` — deleting the
  repo's **last hardcoded `Region.Kanto` outside the authored registry**.
  **Starters: the design doc's premise was stale and is corrected, not implemented as written.** Nothing was
  "hardcoded client-side" — `StarterSelection.tsx` has always fetched the full dex from `/api/species` and any
  species is pickable (deliberate roguelite design, unchanged). What "server-authoritative starter roster"
  actually meant here: `SpeciesController.GetAll` (Stage 2b's handed-off unscoped read — the one species read
  that answers before a run exists) now takes `?generation=`, parses it with **the same boundary contract as
  game start** (`GameController.ParseGeneration` — a stale client that sends nothing still gets the Gen 1 dex),
  and serves the profile's `ContentScope`-scoped dex via a named `SpeciesSummaryDto` (wire-verified live:
  byte-identical camelCase shape, 151 rows, `?generation=one` parses). So which starters are offerable is now
  decided server-side by the profile — there is no curated per-gen starter subset, and introducing one would be
  a *new design decision*, not part of this stage.
  **Falsification legs, verified by sabotage twice:** `TestAltProfile.BiomeRoster` = a connected 2-biome fake
  region (themes pickable from the probe's own constraints — fillable by wild species with ids ≤ 20) —
  deliberately **below `RunBiomeMapSize`**, so the run-map probe simultaneously pins §6's watch note that a
  roster thinner than the map cap yields itself rather than breaking map generation. Re-hardcoding Kanto in
  `ComputePlayableBiomesAsync` fails exactly the new run-map probe (43 others green); unscoping the dex read
  fails exactly the `DexFor` probe (18 others green). Zero importer/DB change; client untouched (Stage 4 sends
  the generation when a picker exists).
  **Riders (both filed 2026-07-31, both scheduled for "when Stage 3 touches the file"):** the 5-site learnset
  query duplication collapsed into `EncounterFactory.LoadLearnsetsAsync` (one home for the generation-filtered
  learnset read), and `GenerationProfiles.Registered` no longer allocates per call (materialised once,
  declared below `ByGeneration` per the static-init order trap `Gen1Profile.Gen1Types` documents).
- [ ] **Stage 4 — presentation: per-generation UI + the Town Map.** `/plan` **v2 done (2026-07-31)** —
  supersedes the 2026-07-29 sketch; full design in `GENERATION_PROFILE.md` §7 (decisions 7–9 in its §1). The
  user's reframing: a **complete per-gen visual overhaul where the bones stay the same** — same usability, same
  idea per surface, but each generation adapts each surface to its own idiom (surface-level functionality may
  vary only as an explicitly ratified per-surface decision; the run layer stays invariant) — settled
  **jointly, one surface at a time**, not in one pass. Plus: the region map becomes a **rigid grid Town Map**
  (RBY-style — biome squares on an authored grid, authored orthogonal route cell-paths, blinking cursor),
  grid-for-all-generations with a per-gen map-presentation seam. Staged build:
  - [x] **4a — generation channel + client presentation registry** ✅ DONE (2026-07-31). The echo carrier
    (§7.6's open decision) is a new **`RunPresentationRevealed(Generation, TypeRoster)`** event emitted by the
    **session layer** on *every* hub attach — first connect (leads the run's events, before the run task
    starts) and the reconnect rebind branch alike — built by the pure
    `GameSessionManager.BuildPresentationEvent(profile)` (internal, like `BuildRunOptions`, so the
    roster-off-the-profile read is pinnable). Client: `src/generations/presentation.ts` — the registry
    (`presentationFor`, boundary-contract fallback to Gen 1 mirroring `ParseGeneration`),
    `applyGenerationTheme` (`data-generation` on the document root; default stamped at boot in `main.tsx`,
    re-stamped by `BattleScreen` from echo-then-route-state), and the roster-coverage check
    (`missingTypeAssets`/`warnOnMissingTypeAssets`). `StarterSelection` sends `generation` in the start body +
    route state (constant `'One'` until the 4d+ picker). The two 15-type tables are re-framed as **asset
    inventories, not roster claims** — `bossTrainer.hasBossNamePool` + `mapGlyphs.hasTypeIcon` feed the
    coverage check, which measures them against the *delivered* roster (the Stage 2a handoff closed: the
    roster is now single-sourced from the profile via the wire; a rostered type without assets degrades
    gracefully and warns). Wire: `RunPresentation` timeline arm (**control-plane `now`**, so theming never
    queues behind a mid-flight animation on reconnect) + `battleReducer` `generation`/`typeRoster` state +
    the auto field guard. Falsification legs: `BuildPresentationEvent_RosterComesOffTheProfile` (TestAltProfile
    → 17 incl. Dark/Steel), and Vitest's alt-registry + alt-roster probes (`presentation.test.ts` — registry
    param proves the flow is data-driven; the 17-type roster surfaces exactly `[Dark, Steel]` as gaps).
    **Verified live** (hub script, both paths): first attach leads with the echo (`One`, the 15), a
    detach/re-attach re-echoes it; `data-generation="gen1"` present in the booted app.
    **`requirements-review` (2026-07-31): 3 findings, adjudicated by the user — 2 fixed, 1 waived.**
    (1) *Fixed:* `GAME_LOOP.md` §5 now documents the new **session-layer event category** this created —
    `RunPresentationRevealed` is emitted per *attach* by `GameSessionManager`, outside the loop's
    same-seed-same-sequence guarantee, with the category's rules (presentation-only + idempotent, else it
    belongs in an `IRunEvent`). (2) *Fixed:* the echo's timing claims are now pinned by
    `AttachConnection_EchoesThePresentation_OnFirstAttach_AndAgainOnReconnect` — a recording `IHubContext`
    + a gate-blocked DB factory park the run task deterministically, asserting echo-leads-the-stream on
    first attach and re-echo-to-the-new-connection (not the old) on reconnect; `AttachConnection`'s first
    automated coverage. (3) **⚖️ WAIVED (user, 2026-07-31):** `StarterSelection` seeds the player's choice
    from `presentation.ts`'s `DEFAULT_GENERATION` (the absent-data fallback constant) — conceptually two
    roles in one constant, accepted as the interim placeholder; the 4d+ generation picker replaces the line
    wholesale. Do not re-raise.
    **`pr-review` (2026-07-31): CHANGES-REQUESTED → all three recommended fixes applied (user's call), now
    PR-ready.** (1) the **registry-drift guard** — `WebEventContractTests.EveryRegisteredGeneration_
    HasAClientPresentationEntry` asserts every `GenerationProfiles.Registered` member has an `id: '<Name>'`
    entry in `presentation.ts` (without it, a future generation's runs would silently theme as Gen 1 with
    every suite green — the generation-leg sibling of the timeline-arm guard); (2) **the theme un-stamps on
    unmount** — `BattleScreen` resets `data-generation` to the default when leaving the run, so `main.tsx`'s
    pre-run-screens-start-default invariant holds on in-SPA navigation, not just cold boot (invisible until
    4b's per-gen CSS, cheap now); (3) **one emitter per run** — `ActiveBattle.Emitter` is set at claim and
    the reconnect re-echo reuses it instead of constructing a second `SignalRBattleEventEmitter` (identical
    today; diverges silently the moment the emitter gains state). Three advisories deferred (unguarded
    test-only registry fallback; `as string` vs `?? []` asymmetry in the timeline arm; dual
    generation encodings — REST numeric vs wire name — to consolidate when 4b/4d touches either).
  - [x] **4b — the Gen 1 skin (2026-08-04).** ✅ The `[data-generation="gen1"]` token override block ("Kanto
    Sage" — `GENERATION_PROFILE.md` §7.3 / §1 decision 10) is built and verified live (Puppeteer, a full run
    through Title → StarterSelection → route choice → battle → CHECK POKEMON → Settings).
    - **The five ratified battle-HUD chunks** (the original mockup's scope): nameplates, HP/XP bars, the
      battle log (dialogue box, double-line chrome), the 2×2 command grid, move-select — plain-bold-border
      resting state and invert-block hover/focus, both confirmed. STAB/type/effectiveness/power-tier pills
      stay their existing functional colours on purpose, same call as the HP high/mid thresholds — none of
      those are decoration, so the four-colour budget doesn't apply to them.
    - **Extended the same day, per the user's direction ("apply to all basic views/frames"):** Title Screen,
      StarterSelection, Settings (screen + in-battle modal + panel), CHECK POKEMON, and the route-choice
      modal's outer frame ("biome select") — reskinned in full, background through generic button chrome.
      Two invisible-text bugs caught and fixed during verification (`.overview-title`, the INFO tab's field
      values inheriting the old near-white default) — the fix pattern used throughout: give each new root
      surface its own `color: ink` so anything not individually patched still inherits correctly, rather than
      chasing every descendant selector by hand.
    - **Deliberately NOT touched** — the "detailed" layer, left for each surface's own future catalog turn
      (§7.5): BAG's item list, the run map's own node/territory/edge content and the full-screen pinned map,
      reward/shop/acquire/recovery/battle-end modals' literal thematic accent colours (their backgrounds
      stayed dark on purpose — those colours were tuned against the old dark background and a partial flip
      would have broken contrast), the party strip, drop-toasts, the node ladder.
    - The "picker live-preview" phrase from the original line is moot today — there's only one registered
      generation, so there's nothing yet to pick between; revisit once a second generation exists.
  - [x] **Kanto Sage — ornamental detail pass** ✅ DONE (2026-08-05, raised 2026-08-04). The shipped skin (4b)
    was deliberately flat and restrained — ink-on-neutral, no texture, no ornament. This added one small layer
    on top, not a repaint: a corner glyph on the double-line window chrome, plus a subtle grain texture on the
    flat fields. Sketched and ratified as a live interactive mockup (decision 8's process, same as 4b's own
    mockup) offering 4 corner-motif candidates (Step Notch / Filled Pip / Cross Tick / Bracket Hook) and 4
    field-texture candidates (Ordered Dither / Diagonal Hatch / Grain / Stipple) side by side against the real
    frame recipe. **Ratified: Step Notch + Grain.**
    - **Corner artifacts** — `.battle-screen`, `.battle-log`, `.route-choice-modal` (§7.3's three double-line-
      frame surfaces) each get a small ink staircase-notch glyph near each corner, via a new `--ks-corners`
      token (four tiny inline-SVG data URIs, one per orientation) in `index.css`. **Built inset 8px from the
      edge, not straddling the border like the mockup** — the frame's own inset box-shadow ring (`inset 0 0 0
      3px fill, inset 0 0 0 8px ink`) paints *on top of* the background, so a motif flush at the corner would
      sit mostly underneath it and barely show; inset 8px clears the ring instead. A DOM-based ornament could
      have straddled the border the way the mockup did, but all three surfaces are `overflow: hidden` or
      `overflow-y: auto`, which would clip anything poking past the edge anyway — background-image was the
      right call independent of the ring issue.
    - **Field texture** — a new `--ks-grain` token (9 low-alpha `radial-gradient` dots, tiled 34px) on `body`
      (the Fog field), `.btn` (shared chrome across Title/StarterSelection/Settings), and the battle HUD's own
      white boxes (`.battle-panel`, `.nameplate`, `.action-btn`, `.move-btn`/`.move-btn--stab`). **Deliberately
      plain `background-image` on both additions, never `::before`/`::after`:** `.battle-log` and
      `.route-choice-modal` are `overflow-y: auto`, and a pseudo-element there would be swept into the box's
      own scrolled content and visibly drift out of view as it scrolls — a box's own background never does,
      regardless of how far its content is scrolled.
    - **Real trap hit and fixed during the sketch, not the build:** the first mockup pass generated the
      dither/grain/stipple textures on a `<canvas>` via JS at load and injected the result as a data-URI
      `background-image`; only the diagonal hatch was plain CSS. The user could see the hatch faintly but none
      of the other three — the canvas-drawing script was silently failing in the hosted artifact context
      before paint. Rewritten as pure static CSS gradients (a checkerboard for dither, layered
      `radial-gradient`s for grain/stipple) with zero JS/canvas dependency, which is also why the *shipped*
      `--ks-grain` token is a plain gradient list rather than a generated asset.
    - **Deliberately out of scope this pass:** StarterSelection's own bespoke white boxes, Settings'
      panels/modal, and CHECK POKEMON — grain landed on the shared `.btn` chrome and the battle HUD only, not
      every individual white-box selector those files declare. Left for whenever those surfaces get their own
      catalog turn (§7.5), same as 4b's own "detailed layer" carve-outs. `.route-choice-modal`'s unconditional
      `border-radius: 12px` (no gen1 override) is a pre-existing Stage 4b gap, not introduced here — the square
      corner motif may touch that curve; not fixed in this pass.
    - Verified live in-browser by the user. Puppeteer was used only during the sketch/ratify mockup phase (and
      to diagnose the canvas-rendering trap above); dropped for the actual app build and the final visual
      check per the user's mid-session call that it was burning too many tokens for this kind of iteration.
  - [x] **4c — the Town Map** ✅ DONE (2026-08-18): `RegionMapRevealed` wire update (+ field guards), client
    grid renderer replacing the painterly `RegionMap` (interaction contracts unchanged; `travelledEdgeKeys`
    survives); `TestAltProfile`'s fake region gets grid geometry.
    **The grid structure itself is locked (2026-08-06)** — one biome per grid cell, orthogonal routes,
    identity-on-hover — from a multi-round sketch → ratify pass; see `GENERATION_PROFILE.md` §7.4's
    sketch-ratify record for the full history (route/cursor style, the Boss-gated island size, decision 11's
    "no organic curves" rule). Tile art is also locked (2026-08-18) — Kenney's "Monochrome RPG" (CC0), vendored
    static asset, 4-colour recolour onto the existing `--ks-*` tokens; see §7.4 decision 12 (visually verify
    every tile pick against the real source before use — the standing rule that pass established) and the
    locked tile-pick list.
    **Layout is procedurally generated per run, not hand-authored (revised 2026-08-18, user's call)** —
    supersedes the original "authored Kanto grid" plan; see §7.4's revision note for the full rationale
    (a fresh sparse per-run island is a smaller problem than laying out the whole dense 18-biome registry, so
    full procedural generation is back in scope where it was rejected before). **Built backend-first, all four
    steps shipped 2026-08-18:**
    1. [x] **`IslandLayoutGenerator`** ✅ DONE (2026-08-18) — pure, deterministic (seeded from the run's own
       `IRandomSource`, no separate seed), takes the run's already-chosen biome subgraph (from the existing
       `Biomes.RandomConnectedMap`, untouched) and produces grid coords + orthogonal collision-free routes.
       Two-phase: a fast primary BFS placement + a real local-backtracking router (undo-and-swap the most
       recently committed edge when one gets stuck, rather than restarting with a different global order);
       a fallback placement (exhaustive ring search, provably can't itself fail to find a free cell) retried
       across a few spacing levels and reshuffled attempts when primary doesn't pan out. Fuzz-tested
       (`IslandLayoutGeneratorTests`) against the real `Biomes.Kanto` registry across sizes 2–12 × 15 seeds
       (pre-commit-hook-fast, ~2s) for the validity invariants (no overlaps, axis-aligned only, every edge
       routed, fallback itself valid, reproducible from seed). **Three real bugs found and fixed during
       build, not just tuning** — kept as design notes in the source since they're the reason the final
       shape looks the way it does: (1) a ring-search that always scanned from the same corner silently
       recreated the exact diagonal-clustering pathology it replaced, on any open BFS-chain placement; (2) a
       routing search margin that was a fixed constant instead of scaling with the placement's own spread,
       so a genuinely sparse/planar graph could still fail to route once nodes were spread out; (3) greedy
       sequential routing with no backtracking is inherently order-dependent — trying several static global
       orderings worked but didn't scale, real local backtracking did. No wire/DB/client touched — pure unit
       tests, no database.
    2. [x] **Wire into `RunDirector`** ✅ DONE (2026-08-18) — computed exactly once per island, at biome-mode run
       start (right where `RunAsync` already emits `BuildRegionMap()`), via
       `IslandLayoutGenerator.Generate(_playableBiomes, _rng ?? SystemRandomSource.Instance)` — the same shared
       `IRandomSource` every other per-run roll draws from, never a fresh one — and cached on
       `RunState.IslandLayout` (a settable property, like `CurrentBiome`; `RunDirector` exposes a forwarding
       `internal IslandLayout?` test seam) for step 3 to read when it builds the wire payload. Covered by
       `RunDirectorIslandLayoutTests` (matches a bare `Generate` call off the same seed; caches the whole
       playable set even when the run only ever visits one biome; stays `null` outside biome mode).
       **`requirements-review` (2026-08-18) caught it living on the wrong object at first** — it originally
       lived on a private `RunDirector` field, but §7.4's ratified plan says "cached on `RunState`," and
       `RunDirector` owns non-serializable collaborators (DB-backed suppliers, the emitter) that make it the
       wrong home regardless of the doc: the **user's framing settled it** — a save/resume layer would snapshot
       `RunState`, not `RunDirector`, and a future **multiple-islands-per-run** feature (confirmed as a
       "definite" future feature) would need to *reassign* the layout at an island boundary exactly the way
       `CurrentBiome` is already reassigned at a biome boundary — both are `RunState`-shaped needs. Moved;
       `RunState`'s class doc gained a note explaining why this presentation-ish field rides along despite
       `chooseNextEvent` never reading it (precedented by `BattlesWon`/`RunDepth`, which already double as
       run-summary data). Zero doc changes needed — `GENERATION_PROFILE.md` §7.4 already said `RunState`; the
       code just didn't match it yet. Full suite re-verified green after the move (1493/1493, unchanged — the
       `RunDirector` forwarding property kept every existing test compiling untouched).
       **Real gap found and fixed, not just wired:** the full test suite turned up 4 failures in
       `RunDirectorBiomeTests` — they hand `RunDirector` the **un-sampled, full 18-biome `Biomes.Kanto`
       registry** as `PlayableBiomes` directly (to test the 3-of-N route-offer sample, nothing to do with the
       grid), which is bigger than `IslandLayoutGenerator`'s fuzz-validated range (sizes 2–12, matched to
       `EncounterFactory.RunBiomeMapSize` = 10, the only real caller's actual ceiling). On the full registry —
       whose several 3-cycles (e.g. meadow-trail↔whispering-woods↔bramble-thicket) add "cross" edges a
       spanning-tree-shaped layout doesn't have to fight — the generator isn't just occasionally unlucky: one
       seed exhausted every fallback level and threw, and even the seeds that *succeeded* took 40–49 seconds
       each. **User's call (2026-08-18):** fix the tests to match how `RunDirector` is actually ever called in
       production — `Biomes.RandomConnectedMap(Biomes.Kanto, EncounterFactory.RunBiomeMapSize, source)` off a
       single shared source (mirroring `EncounterFactory.CreatePlayerSetupAsync`), same as every real caller —
       rather than hardening the generator for a size no real run produces. All 4 tests pass fast (~1s total)
       against the sampled subset; full suite green (1492/1492, 3s). **Follow-up, not blocking:** if a future
       generation's biome roster grows past ~12, or `RunBiomeMapSize` is ever raised, `IslandLayoutGenerator`
       will need hardening for that range first — the scale cliff is real, just currently unreachable from any
       actual caller. Not scheduled; revisit if either precondition changes.
    3. [x] **`RegionMapRevealed` wire update** ✅ DONE (2026-08-18) — `RegionMapRevealed` now carries `Width`/
       `Height` (the grid canvas) and `Routes` (`IslandRoute`, reused as-is from `IslandLayoutGenerator` rather
       than duplicated into a wire-only type); `RegionMapBiome.MapX`/`MapY` (authored 0–100) are replaced by
       `X`/`Y` (the procedurally laid-out grid cell). `RunDirector.BuildRegionMap()` reads `_state.IslandLayout`
       (step 2, guaranteed non-null — it's only ever called immediately after `_state.IslandLayout` is computed)
       instead of the old authored `BiomeDefinition.MapX/MapY`. `SignalRBattleEventEmitter`'s projection updated
       to match. Covered by: the mechanical reflection guard (`EveryBattleEventProjectsAllOfItsFields`, no changes
       needed — it already probes list-typed fields with a real nested instance, so it caught the shape
       automatically); the hand-pinned value-level wire test, renamed and rewritten for the new fields
       (`RegionMapRevealed_Projection_CarriesBiomeSubFieldsGridCoordsAndRoutes` — grid `Width`/`Height`, a
       biome's `X`/`Y`, and a route's cell path survive in order); `RunDirectorNodeTests`' existing emission
       test extended to assert the *real* `BuildRegionMap()` output (in-bounds grid positions, a real route) not
       just the record shape; and the Stage 5 falsification leg
       (`RunDirectorIslandLayoutTests.BiomeMode_RegionMapRevealed_LaysOutRealGridGeometry_ForAnyProfilesBiomeRoster`)
       — runs `TestAltProfile`'s two-biome fake region (deliberately not Kanto-shaped) through the real
       `RunDirector` → `IslandLayoutGenerator` → `BuildRegionMap` → `RegionMapRevealed` pipeline and asserts
       genuine grid geometry, proving the Town Map is generation-agnostic rather than hardcoded to Kanto's
       shape. Full suite green (1493/1493 .NET, `tsc` clean, 199/199 Vitest).
       **The interim client breakage this step deliberately left open was resolved the same day — see step 4.**
    4. [x] **Client grid renderer, wired to the locked tile art** ✅ DONE (2026-08-18) — the real Kenney art,
       recovered byte-verified from the `Town Map — tileset ratification sketch` mockup artifact (decision 12
       re-confirmed against the freshly re-downloaded source sheet, not trusted from memory) rather than
       re-picked from scratch: three tree species (#14/#15/#16), a rock cluster (#30), a boulder (#105), a
       signpost (#67), the town marker (#109 shuttered/unvisited, #110 open-door/visited-or-current), and the
       coastline edge trim (#2, 4 pre-rotated copies) — all vendored as `--ks-tm-*` data-URI custom properties
       in `index.css` (the same inline-asset convention as `--ks-corners`/`--ks-grain`, not separate files),
       plus a new `--ks-grain-water` (the existing grain recipe, tones inverted). Land/water themselves are
       **not** tileset art — they reuse the app's own `--ks-grain` procedural texture (free, already proven).
       `timeline.ts`'s `RegionBiome`/new `RegionRoute`/`RegionRouteCell` types + the `RegionMapRevealed` case
       arm, and `battleReducer.ts`'s state, now carry the grid shape (`regionWidth`/`regionHeight`/
       `regionRoutes` alongside `regionBiomes`) instead of the old percent coords.
       **A real algorithm/design gap found and resolved before the render work, not papered over:**
       `IslandLayoutGenerator` (step 1) only ever produces a *sparse* graph — a cell per biome plus a thin
       one-cell corridor per route, nothing else — but decision 11 calls for an actual landmass with a
       coastline and scattered terrain, not a bare path over open water. Visualized several real generated
       layouts before building anything (`Biomes.RandomConnectedMap` → `IslandLayoutGenerator.Generate` on
       real seeds) and confirmed the gap is real — e.g. a 10-biome island left genuine blank gaps inside its
       own bounding box. **User's call:** synthesize the fuller landmass **client-side at render time** (an
       8-directional dilation of the sparse core by `TOWN_MAP_DILATION` = 1 cell, tunable), not in the backend
       — zero wire/DB change, stays inside step 4's own scope. New pure module `townMapLayout.ts`
       (`coreLandCells`/`dilateLand`/`coastSides`/`scatterFor`, 14 Vitest cases) does the derivation; the
       component only renders.
       **A real bug found via manual verification, not just code review:** offered/choosable towns used the
       HTML `disabled` attribute to block clicking on non-offered ones — but a `disabled` button suppresses
       `mouseenter`/`focus` in every browser, so hovering *any* non-offered town silently did nothing,
       breaking the ratified "hover or focus any tile to see its name" behaviour. Caught live in the running
       dev app (Puppeteer), not by a test. Fixed with `tabIndex={choosable ? 0 : -1}` instead of `disabled`
       (mouse hover always fires; only actionable towns are keyboard-tab-stops; `onClick` was already
       conditionally undefined on a non-offered town, so removing `disabled` doesn't make it clickable).
       **Verified live** (Puppeteer, `.\dev.ps1`, full flow): the grid renders — land/water grain, coastline
       trim on every land/water boundary, scatter props, dotted untravelled / solid travelled routes, the
       shuttered→open-door marker transition on entering a biome, the bouncing chevron over the current
       biome, the hover/focus caption (defaulting to the current biome, updating on hover of *any* town, own
       bug above included) — across the pinned full-screen `RunMapPanel` and the blocking `RouteChoiceMap`
       modal, and at a narrow (480px) viewport with no overflow (the grid's percentage/aspect-ratio-based
       sizing needed no responsive breakpoint, unlike the old fixed-rem waypoint discs it replaced).
       **Left for the eventual `BiomeDefinition.MapX`/`MapY` cleanup, not done here:** removing those now
       fully-vestigial fields and updating `BiomeTests.cs`'s pinning test — a real but small, low-priority
       tidy-up (§7.4 already flagged it in step 3's note); not scheduled.
       **`pr-review` (2026-08-18): CHANGES-REQUESTED → both blockers + all 7 recommended fixes applied
       (user's call), now PR-ready.** Blockers: (1) the E2E suite's DOM contract was renamed out from under
       it — `.region-node`/`.region-node--offered`/`.region-node--current`/`.region-edge` no longer exist;
       fixed across `e2e/helpers.ts` + 3 spec files to the new `.town-map-town`/`.town-map-town--offered`/
       `.town-map-route` classes, plus a new dedicated `town-map-town--current` class (parity with the old
       markup, not just an `aria-current` query) — **not run** (E2E is user-only per policy; recommend
       `.\e2e.ps1 -Spec encounter-map` to confirm). (2) the hover/focus caption was near-unreadable in the
       pinned full-screen Run Map — its `--ks-dim`/`--ks-ink` tokens are parchment-surface colours, but that
       panel's own ground was still the old dark "deep-night" theme (then deliberately unskinned; skinned
       2026-10-01); confirmed empirically (`getComputedStyle` + a fresh screenshot showed genuine dark-on-dark, not
       a false positive) and fixed with a `.map-overworld`-scoped light-on-dark override. Recommended fixes:
       a real logic bug where `biomeCaptionStatus` mislabelled an already-visited-but-still-offered biome as
       "offered, unvisited" on nearly every route choice after the first (every neighbour stays offered with
       no visited filter — `BiomeChoiceEvent.PickOptions`) — fixed the priority order and moved the helper
       into `townMapLayout.ts` with 5 new pinned cases; the read-only `RunMapPanel` made every town
       `tabIndex={-1}` so a keyboard user couldn't reach any biome name — fixed to `tabIndex={onChoose ?
       (choosable ? 0 : -1) : 0}`; non-offered towns in the choice modal had no `aria-disabled`; the map
       legend still showed gold swatches for the new black-ink map; the route-choice modal's height-capped
       stage sizing had the *same* "100%/100% background-size stretches non-square cells" defect class the
       grain-tile fix was written to avoid, just reached via `width:100%` + independent `max-height` fighting
       each other — fixed to bound both dimensions via `max-width`/`max-height` with neither force-set; a
       missing `prefers-reduced-motion` guard on the marker hover-scale transition; and an unmemoized
       land/dilation recompute on every hover (`useMemo`, kept above the early-return per rules of hooks).
       Full suite re-verified green after all fixes (1493/1493 .NET, `tsc` clean, 218/218 Vitest — the prior
       213 + 5 new `biomeCaptionStatus` cases); the caption/legend fix re-verified live via Puppeteer
       (`getComputedStyle` before/after + screenshots).
       **Manual bugfixing pass (2026-08-19), same day, playing the actual shipped feature.** Five more real
       findings, each verified live via Puppeteer against the exact seed that exposed it (not just reasoned
       about statically) — full design rationale for each in `GENERATION_PROFILE.md` §7.4's own record of this
       pass; summary here:
       1. **Stage sizing/centring was genuinely broken, not a Firefox-only quirk** — an `aspect-ratio` box with
          both dimensions `auto`, sized as a flex item, doesn't reliably resolve in any engine (one real seed
          collapsed the stage to ~8px). Fixed with a definite computed width (`min(100%, 62vh × ratio)` via new
          `--tm-w`/`--tm-h` CSS custom properties `TownMapGrid` sets inline) instead of leaving both dimensions
          to the browser's own aspect-ratio auto-sizing.
       2. **Exterior water margin** — the server's own canvas margin (`IslandLayoutGenerator.Margin`, 1 cell) is
          measured against the sparse core, but the client's own dilation (step 4's original build) already
          grows that core outward first, so the rendered land could reach the canvas edge with no visible
          margin left at all. New `TOWN_MAP_RENDER_PADDING` (1 cell) adds render-only breathing room,
          independent of that interaction — wire `Width`/`Height`/positions never change.
       3. **A jagged coastline** — new `JAGGED_EDGE_SKIP_ODDS` (deterministic 1-in-6 thinning), applied only to
          cells `dilateLand` is *adding* (the dilation ring), never to a core cell already present — the
          uniform-fixed-radius dilation read as one smooth rounded-rectangle outline; a user ask, not a defect.
       4. **Interior water pockets — a real bug, found while fixing #2/#3, not requested.** The sparse graph can
          leave a gap wider than the dilation radius between two nearby-but-unconnected path segments (the
          server's own node spacing is wider than one dilation step), fully surrounded by land once dilation
          finishes — a small lake in the middle of the island. New `fillInteriorPockets` (a border-seeded
          4-directional flood fill; whatever water it never reaches gets converted to land) closes it.
       5. **A random Japanese-sounding island name** — new `islandName`, two-part compounds from real short
          Japanese words common in actual place-name compounds (Fuji+yama, Yoko+hama, Kuro+kawa, …), romanized,
          "Island" appended (e.g. "Asagawa Island"). Deterministic from the run's sorted biome-id set (no
          server seed threaded to the client, same reasoning as `scatterFor`) — stable for the whole run.
          Shown in `RouteChoiceMap`'s intro line and `RunMapPanel`'s pinned topbar.

       All five in `townMapLayout.ts` (now `dilateLand` + `fillInteriorPockets` + `islandName`, 33 Vitest cases
       total) except #1, which is CSS/component-only. Full suite re-verified green after every fix (232/232
       Vitest, `tsc` clean); #1/#4 re-verified against the exact seed that exposed them, not just re-tested in
       general.
````

### 8. Generation Profile — the BAG readability regression (done 2026-08-23)

````markdown
  - [x] **⚠️ BAG readability regression** ✅ DONE (2026-08-23) — `.bag-item`/`.bag-pp-prompt`/`.bag-gold*`
    (`BattleScreen.css`) only ever inherited the global dark-theme `--clr-text` (near-white) on a transparent
    background, unreadable against the light Kanto Sage `--ks-fog` panel ground they now sit on. Same failure
    mode as the Town Map caption bug fixed 2026-08-18 (parchment-surface tokens vs. an unskinned dark ground,
    just inverted). Fixed with `[data-generation="gen1"]` override rules for `.bag-item` (+ hover/focus-visible
    invert), `.bag-item-qty`/`.bag-item-desc`/`.bag-group-label`, `.bag-empty`, `.bag-pp-prompt`, and the
    `.bag-gold`/`.bag-gold-label`/`.bag-gold-coin`/`.bag-gold-amount` money box — the same ink-on-fill /
    invert-block pattern already used for `.action-btn`/`.move-btn`. `ReviveTargetPicker` reuses the same
    `.bag-item*` classes so it's covered automatically; `PpTargetPicker` already reused `.move-btn` and needed
    no change. Verified live via Puppeteer (screenshot before/after + hover state) in an actual battle's BAG
    menu — reads correctly, hover-inverts cleanly. CSS-only, no test changes. **The rest of the 4d+ BAG
    mini-plan (a full skin pass beyond this legibility fix) is still open** — see the surface catalog above.
````

### 9. Browser-Based UI Testing — the "Done and archived" index

````markdown
**Done and archived** (→ `TODO_ARCHIVE.md`): seed plumbing, the Run Economy reward-modal E2E, the spec-rot
recovery and the inter-test flakiness pass are all under *"Browser-Based UI Testing — seed plumbing, spec-rot
recovery & the flakiness pass"*; the between-encounter modal E2Es under *"Other between-encounter modal E2Es"*;
the In-Combat Switching UI contract in the *"In-Combat Switching"* 2026-07-26 addendum; the evolution
nameplate/action-prompt lag under *"Evolution nameplate doesn't follow until the next battle starts"* (2026-07-28);
and its sibling *"Party strip shows a stale name after an on-field evolution"* (2026-07-29) — see the one
known-still-open follow-up (the regression-insurance E2E coverage gap) below.
````

### 10. Frontend Unit Coverage — the 2026-07-05 "Done" paragraph

````markdown
**Done (2026-07-05):** extracted the pure `battleReducer` out of `useBattleHub` (`hooks/battleReducer.ts`,
type-only imports → zero runtime deps) and added `battleReducer.test.ts` — the edge transitions a live
playthrough can't deterministically force (name-mismatch HP/status no-ops, `XP_GAIN` clamp, the level-up→
move-replacement supersede, the `BATTLE_STARTED` enemy-nameplate reset, biome-choice which has no E2E spec).
Plus `format`/`fetchError` unit tests (the backend-unreachable path is invisible to E2E). 84 → 107 Vitest tests.
````

### 11. Tech Debt / Cleanup — the "Done & archived" index

````markdown
**Done & archived** — full write-ups in [`TODO_ARCHIVE.md`](TODO_ARCHIVE.md) → *Tech-Debt cleanups*:

- *2026-06-20 → 22 code-review + Architecture Review #7 pass:* (A) `MoveSet` cross-thread mutation →
  lock-free copy-on-write; (B) `AttackAction.ExecuteAsync` split into `ResolveDamage` +
  `ResolvePreDamageGates`; (C) repo-wide comment-density pass; (D) minor comment/dead-field batch; the
  **RNG seam** (CLOSED — do not re-file the `AlwaysHit`/`AlwaysCrit` shim idea, the
  unseeded-web-composition-root, or "Roll\* ignores the battle seed"); and Architecture Review #7
  (`SecondaryHits` seam dedup, `MoveImport.MapToAttack` split + `MoveMappingTests`).
- *2026-07-04:* `bag.ts` re-encoded the engine's effect registry → backend-projected `UsableInBattle`.
- *2026-07-16:* **event wire contract guarded by name but not by field** → the generic
  `EveryBattleEventProjectsAllOfItsFields` (nested records + union variants). Don't re-file "add a
  field-level guard per event" — presence is now automatic; a one-off test is only for *values/semantics*.
- *2026-07-16:* **TypeScript typechecked by no gate** → `tsc --noEmit` in the pre-commit hook (on staged
  `.ts`/`.tsx`) + a `TypeScript` row in `test.ps1`; `tsconfig` now covers `e2e/` as well as `src/`
  (**keep it that way**).
- *2026-07-16:* **`RunDirector`'s 25-parameter constructor** → a `RunDirectorOptions` record (commit `7875d64`).
- *2026-07-17:* **No ESLint/Prettier in `ClientApp/`** — **decided, not deferred: the frontend stays
  deliberately un-linted and un-formatted** (user ruling). The typecheck (`tsc`) is the only frontend gate.
  Don't re-file this as tech debt; the rule now lives in `DEV_STANDARDS.md` → *Coding Conventions*.
- *2026-07-17:* **`RunDirector.cs` was 1058 lines holding 9 types** → the 6 `IRunEvent` classes + 2 resolution
  helpers split one-per-file into `Combat/RunEvents/` (which keeps `namespace creaturegame.Combat`, per the
  `Combat/Ai/` precedent); the `PlayerAttackTypes`/`CreatureTypes` duplication collapsed into `Creature.Types`.
  **`RunLoop.cs`'s ~28 types are fine** — a cohesive vocabulary file; don't let a type-count metric split it.
- *2026-07-17:* **`Creature/` and `Creatures/` both declared `namespace creaturegame.Creatures`** → the 9 files
  merged into `Creatures/`; the `Creature/` directory is gone. Pure file move (`git mv`), no code changed.
- *2026-07-17:* **csproj boilerplate copy-pasted across all four projects** → a root `Directory.Build.props`
  carrying the shared `TargetFramework`/`ImplicitUsings`/`Nullable` **plus `TreatWarningsAsErrors`** (verified
  clean first, so a new warning now fails the build). Closes the *No `Directory.Build.props`* debt below.
- *2026-07-17:* **`BattleScreen.tsx` was 1317 lines with 13 hand-rolled modal overlays** → a shared `<Modal>` with
  an explicit **`dismiss`** prop (`'blocking'` vs `{ onEscape }`) + the escape rule in one `useEscapeKey` hook; the
  8 prompts + `BattleEndedOverlay` lifted into `components/modals/`. **`BattleScreen.tsx` is now 842 lines with zero
  hand-rolled overlays.** Every run prompt is `'blocking'` **by construction, not by taste** — each parks a
  server-side await, so dismissing one would strand the run; don't re-file "the modals should close on Escape".
  The pinned map is the one escapable overlay and calls `useEscapeKey` directly (it *is* the full-screen surface,
  so it can't share the wrapper's overlay+card DOM). CSS untouched.
- *2026-07-20:* **DB services (`PokemonService`/`AttackService`/`ItemService`) skip try/catch** — **decided,
  not a gap: the convention was wrong, not the code.** They're thin EF pass-throughs with no partial state to
  clean up and nothing to do differently on failure; every real caller already wraps the whole operation at
  its actual boundary (`GameController.Start`, `GameSessionManager`'s session task) and logs there. Amended
  `CLAUDE.md` → *Coding Conventions* to "wrapped at the call boundary" instead of adding matching-but-inert
  catch blocks three layers down. Don't re-file this as a DB-services gap. This was the last open item from
  the 2026-07-19 repo-wide PR-audit; the other four findings are individually archived in `TODO_ARCHIVE.md`
  ("0× type immunity does not gate secondary effects", "Leech Seed drain borrows PoisonDamageDenominator",
  "Paralysis Speed quartering is an inline gen-variable magic number", "Haze over-resets") and a fifth
  (`SignalRInput` cancel/prompt race) was deliberately never filed — waived by the user while game state
  stays transient (memory `project_waived_cancel_race`).
````

### 12. Tech Debt / Cleanup — the 2026-07-31 review-pass note (its one remaining item is carried in the new TODO)

````markdown
**Filed 2026-07-31 from a review pass over the Generation Profile Stage 1a–2b commits** (`e603478`…`fa952e4`;
the threading discipline itself is sound — every seam explicit, no `?? Gen1…` default reintroduced, each stage
carries its `TestAltProfile` leg). Two of the three closed the same day as Stage 3 riders (full write-ups in
`TODO_ARCHIVE.md` → *Tech-Debt cleanups*): the **five-site learnset-query duplication** in `EncounterFactory`
(→ one `LoadLearnsetsAsync` home) and the **per-call `GenerationProfiles.Registered` allocation** (→ materialised
once). One remains:
````

### 13. Tech Debt / Cleanup — the closed 2026-07-19 PR-audit note

````markdown
*(The 2026-07-19 repo-wide PR-audit is now fully closed — all five findings resolved: four fixed & archived in
`TODO_ARCHIVE.md`, the DB-services try/catch convention decided above, and the `SignalRInput` cancel/prompt race
deliberately waived by the user (memory `project_waived_cancel_race`). Don't re-file "Repo-wide PR-audit
findings" as an open section.)*
````

### 14. Known Gaps — the TM/HM and poison-tick items (both resolved)

````markdown
- ~~**Player-facing TM/HM items don't exist at all**~~ — **SHIPPED 2026-09-28** as **TM/HM — Move-Teach
  Rewards**: a reward-choice move-teach card (substituting an item-reward slot, not a bag item) + an
  ABLE/NOT-ABLE "teach to a Pokémon?" party-target picker (a roguelite QoL improvement over real Gen 1, which
  only tells you afterward — not a literal reproduction), reusing the existing forget-a-move flow. The
  reward-choice design that emerged with the user dropped the item/bag/`ItemCategory` scope this write-up
  originally assumed entirely — no physical TM item exists, so Tier 2 bag persistence was never a dependency.
  Full record → `TODO_ARCHIVE.md` → *TM/HM — Move-Teach Rewards*.
- ~~**Possible bug: poison-tick timing vs. a same-turn faint**~~ — **RESOLVED 2026-09-13**: poison ticking the
  turn it's applied is correct Gen-1 behaviour (not a bug); end-of-turn residual (poison/burn/Leech Seed) still
  firing for the survivor after either side had already fainted from a direct hit that same turn **was** a real
  bug, now fixed — `Battle.cs`'s end-of-turn residual block is gated on both creatures still being alive via the
  new `IBattleRules.FaintEndsTurnImmediately` seam. Review of that fix (`requirements-review`/`pr-review`,
  2026-09-13) also found and fixed a companion bug on the same rule: Hyper Beam's recharge flag was being set
  even on a KO hit, contradicting the Hyper-Beam-no-recharge-on-KO rule already documented in
  `GEN_DIFFERENCES.md`, and reachable via forced-switch (the enemy's stale recharge flag could wrongly skip its
  next turn against the newcomer). See `TODO_ARCHIVE.md` → *End-of-turn residual (poison/burn/Leech Seed) fired
  even after a same-turn faint* for the full write-up (both bugs, the seam refactor, and the counter-tick
  split). **The one narrower question from this same investigation was answered 2026-09-20 and turned into a
  larger, still-open item** — see the next entry below.
````

### 15. Known Gaps — the endless-chain double-faint and phantom stat-cap items (both resolved)

````markdown
- ~~**Endless-chain double-faint**~~ — **RESOLVED 2026-07-28**: a mutual end-of-turn DoT double-faint now counts
  as the player's win and promotes a survivor whenever the party has a live bench member; it only remains a loss
  for a **lone** creature with nobody left to promote (`RunDirectorTests.Runner_DoubleFaintFromEndOfTurnPoison_EndsTheRun_ButStillCountsTheWin`
  — note both the class and the name, neither of which matches the formerly-cited
  `BattleRunnerTests.…_CountsAsLoss_NotAWin`: that class doesn't exist in this repo, and the test was renamed when
  the win-tally decision flipped its `BattlesWon` pin 0 → 1). See
  `TODO_ARCHIVE.md` → *Mutual KO ends the run even with a live bench*.
- ~~**Phantom stat-cap message**~~ — **FIXED 2026-07-19** (see `TODO_ARCHIVE.md` → *Stat-cap message fidelity*).
````

### 16. Repo-Wide Code Review Sweep — the intro and the "Clean (checked, no findings)" record

````markdown
## Repo-Wide Code Review Sweep (2026-10-02) ⟵ OPEN, adjudicated one item at a time (fixed items → archive)

Six read-only Opus reviewers, one per slice (core engine · ASP.NET/SignalR backend · importer + data layer ·
React/Phaser frontend · tests · infra/security). **Every item still listed below is an unadjudicated finding** —
the user decides fix / waive / defer per item; nothing here is approved work until they say so (fixed items move
to `TODO_ARCHIVE.md`). Items already waived/closed elsewhere
(SignalRInput cancel race, reconnect event-replay *absence*, rules-RNG seeding, items.db pin) were excluded.
**Gen 1 claims were quoted from the reviewers' memory of pokered, not fetched — verify each against
`GEN_DIFFERENCES.md` / pokered before changing the engine or data** (see the *challenge gen fidelity* rule).
Fixing a data/engine item usually also means updating the test that currently pins the wrong value.
````

### 17. Repo-Wide Code Review Sweep — "Clean (checked, no findings)"

````markdown
**Clean (checked, no findings):** Dev Mode gating (server flag; ranges stripped at the emitter's single send
point), client-supplied index/id bounds checks, CORS, event wire projection + REST DTOs, XSS (`dangerouslySetInnerHTML`/
`innerHTML`/`eval` absent), SignalR + Phaser listener cleanup, secrets in tracked files/history, EF schema vs
snapshots vs live dbs, runtime queries (no N+1), Gen 1 type chart and XP curves, HP DV derivation, island layout
generation.
````

### 18. Database Architecture (reference) — covered by `ARCHITECTURE.md` §2.5

````markdown
## Database Architecture (reference)

**Two-database model:**
- `pokemon.db` / `PokemonDbContext` — species, base stats, types, growth/catch rates, learnsets, game
  availability, evolution chains.
- `moves.db` / `MovesDbContext` — moves, damage type, accuracy, PP, stat/status effects.
- `items.db` / `ItemsDbContext` — battle-usable items (Gen 1 roster + gameplay numbers).

**Where new tables go:** Pokémon-world data (egg groups, …) → `pokemon.db`; move-world data → `moves.db`; item
data → `items.db`; player save state (party, caught Pokémon, bag) → `save.db` / `PlayerDbContext` (deferred
until Catch).
````

---

## Repo-sweep R1 — species base stats and BaseExperience were modern, not Gen 1 ✅ DONE (2026-10-03)

Two R1 findings from the 2026-10-02 repo-wide review, fixed together (importer + data only; no engine or seam
interface change).

**The defects (as filed).**
- *Base stats modern:* `BaseSpecial` was taken from Sp. Atk (Chansey 35 vs Gen 1 Special 105, Tentacruel 80/120,
  Gyarados 60/100, Articuno 95/125, Golduck 95/80, …) and the Gen 6/7 stat buffs were never undone (Pikachu Def
  40/30, Beedrill Atk 90/80, Dugtrio Atk 100/80, Farfetch'd Atk 90/65, …). The old import was wrong for 57 species.
- *BaseExperience modern* (`PokemonImport.cs`, feeds `Gen1BattleRules` XP yield): Chansey 395/255, Mew 270/64,
  Magikarp 40/20, Pikachu 112/82. Differed from pokered for 145 of 148 name-matched species.

**The fix.**
- Base stats now resolve *as of a generation* from PokeAPI's `past_stats`: new `PastStats` DTO on
  `PokeApiPokemon`; `SpeciesStatResolver.BaseStatsAsOf(pokeData, generation)` (an entry tagged generation X lists
  stats that applied up to and including X; entries >= target are layered newest->oldest so the closest wins).
  Gen 1's single Special is the `special` stat of the generation-i entry (present for all 151).
  `PokemonImport.MapToSpecies` takes the `generation` param threaded from `FetchPokemonByGeneration`;
  `SingleSpecialAsOf` throws `NotSupportedException` for generation != 1 (the Gen 2 Special split needs two
  columns = a model change).
- BaseExperience has no PokeAPI history, so Gen 1 values are the curated table
  `PokeApiConnector/Generation_1/Gen1BaseExperience.cs` (source: the `db N ; base exp` line of every pret/pokered
  `data/pokemon/base_stats/*.asm`, fetched 2026-10-03), reached through `SpeciesBaseExperience.For(generation,
  speciesId)`, which throws `NotSupportedException` for a generation with no table rather than silently importing
  the modern value.
- CatchRate is likewise a curated table, `PokeApiConnector/Generation_1/Gen1CatchRate.cs` (pokered `db N ; catch
  rate`, fetched 2026-10-03), reached through `SpeciesCatchRate.For(generation, speciesId)` (throws
  `NotSupportedException` for an uncurated generation). It no longer comes from PokeAPI's `capture_rate`; only
  Raticate differed (127 -> 90).
- **Fail loudly, for real.** `PokemonImport.FetchPokemonByGeneration` resolves `GenerationImportScope.For(generation)`
  first (throws `NotSupportedException` for an unsupported generation before any I/O), has no blanket catch around
  the generation fetch, and returns the list of failed species urls; `FetchPokemonDataByUrl` returns bool and
  catches everything except `NotSupportedException`. `Program.cs` `ReportFailedSpecies` lists failures and exits
  non-zero (both the `species` command and the end of the full run, after the other stages ran). A missing
  hp/attack/defense/speed stat is a failure too (`Require(...)` throws `InvalidOperationException`, like the
  Special rule) instead of `GetValueOrDefault` silently yielding 0.
- **Learnset import respects the generation.** New `GenerationImportScope` record (`For(generation)` throws
  `NotSupportedException` for anything but 1) holds `LearnsetVersionGroup` ("red-blue"), `MaxMoveId` (165) and
  `MaxSpeciesId` (151). `LearnsetMapper.ExtractLearnset(pokemon, generation)` and `ImportLearnset(…, generation)`
  read it (was a hard-coded `Gen1` const / `ExtractGen1Learnset`); the dex cap reads `scope.MaxSpeciesId`.
- New importer command `dotnet run --project PokeApiConnector -- species` (species only; leaves moves, items and
  evolutions alone).
- `pokemon.db` is a genuinely fresh `-- species` import (taken rather than hand-patched), so the committed DB
  equals what the importer produces. `PokemonSpecies` changed in the five stat/exp columns + `CatchRate`
  (Raticate) + 14 `PokedexEntry` texts (PokeAPI's first English flavor text drifted upstream; this also fixes
  Charizard #6's corrupted character) — the 14 text changes are an accepted, intentional part of the commit.
  Learnset / evolution / game-availability tables are identical in content (learnset autoincrement ids reshuffled
  by the importer's delete+insert — expected).
- Design placement: `DATA_IMPORT.md` §4.2/§4.6 (past_stats resolution, curated base-exp and catch-rate,
  fail-loudly rule, generation scope, `species` command; the old "BaseSpecial <- special-attack is correct" claim
  was wrong and is corrected), `ARCHITECTURE.md` §2.6, `GENERATION_SEAMS.md` ("Adding a whole new generation" —
  data-side checklist), `GEN_DIFFERENCES.md`.

**Verification (primary source).** Fetched all 151 pret/pokered base_stats files + PokeAPI `/pokemon/1..151`.
Resolving `past_stats` for Gen 1 reproduces pokered's hp/atk/def/spd/spc exactly for all 151 (3 names differ only by
filename: nidoranf/nidoranm/mrmime). All 151 BaseExperience values now match pokered. §5.0 generation-agnostic
checklist: no seam touched, no new engine constants, no direct stat reads, no gen checks in the engine.

**Tests.** `Unit/SpeciesStatResolverTests` (incl. a falsification test: generation 1 vs 6 resolve differently, so
nothing is hard-coded to Gen 1); `Unit/SpeciesBaseExperienceTests` (incl. fails-loudly for an uncurated
generation); `Integration/Gen1SpeciesDataContractTests` pins the live `pokemon.db` against
`TestSupport/PokeredGen1Species.cs`, an independent 151-row pokered snapshot (now incl. CatchRate) — verified to
FAIL against the old DB (e.g. Venusaur exp 236 vs 208) and pass on the new one. No pre-existing test pinned the old
values. `Unit/SpeciesMappingTests` pins the DTO -> `PokemonSpecies` wiring via the public
`PokemonImport.MapToSpecies` (missing stat/Special throws, unsupported generation throws,
`FetchPokemonByGeneration(2)` throws offline, Raticate catch rate); sabotage-verified (mapper reading Sp.Atk again
fails the mapping tests). `LearnsetImportTests` call `ExtractLearnset(…, 1)` plus an unsupported-generation test.

**Not done / open (→ `TODO.md` R1c).** BST shift vs encounter tiers and seed-dependent E2E specs (E2E not run);
the remaining Gen-1-isms in the importer outside species/learnsets.

---

## Repo-sweep R1 — reconnect replay mishandled (server flee-cache + 60 s grace, client dedupe) ✅ DONE (2026-10-03)

Found by the 2026-10-02 repo-wide code review sweep. Original finding: a flee (`CreatureFled`, no `BattleEnded`)
left the cached `BattleStarted`/`TurnStarted` alive so a later reconnect revived a finished battle with a dead
move menu; replay fires on every reconnect; a replayed `BattleStarted` bumped `encounterIndexRef` (spurious "A new
challenger approaches!", enemy re-slide, HP flashes 1/1); a replayed `MAP_BIOME_ENTERED` duplicated `routePath` and
left `mapPin` wrong; and the 40 s grace was shorter than the client's 0/2/10/30 s retry schedule (last attempt
≈42 s).

1. **Server — flee clears the replay cache.** `SignalRBattleEventEmitter` clears the battle-scoped cache on
   `CreatureFled` exactly as on `BattleEnded`. **Test:** new case in `SessionResumeTests`.
2. **Server — `ReconnectGrace` 40 s → 60 s** (`GameSessionManager`), sized to outlast the 0/2/10/30 s schedule.
3. **Client — idempotent replay.** New pure helper `battle/replayDedupe.ts` (+ `replayDedupe.test.ts`), wired into
   `useBattleHub`'s `OnBattleEvent` handler: skips a `BattleStarted` whose `enemyId` is already on screen, and a
   `BiomeEntered`/`BiomeNodePlanRevealed` for a biome already accepted (checked against arrival-order refs, not
   reducer state, which lags behind the animation queue). `TurnStarted` is deliberately never skipped (re-applying
   it is the designed self-correction).

**Not done (open in `TODO.md`):** no browser/E2E verification of replay-after-blip; the hook wiring is untested
(only the pure helper is); the 60 s grace rests on SignalR's documented default schedule, not a browser measurement.
**Accepted design, not a bug:** the server still replays on *every* reconnect because it cannot tell a refresh
(needs the replay) from a blip (state intact); the client tolerates the repeat instead.

Files: `creaturegame.Web/Battle/{GameSessionManager,SignalRBattleEventEmitter}.cs`,
`ClientApp/src/{battle/replayDedupe.ts,battle/replayDedupe.test.ts,hooks/useBattleHub.ts}`,
`tests/creaturegame.Tests/Unit/SessionResumeTests.cs`. Design note → `ARCHITECTURE.md` §2.7 ("The reconnect replay
is idempotent on the client…"). Player-visible → `PRODUCT_SPEC.md` → Session resume.

---

## Repo-sweep R1/R2/R3 — five small fixes (modal z-index, slower-flincher, RunFaulted, level-up panel, e2e.ps1 crash) ✅ DONE (2026-10-03)

Found by the 2026-10-02 repo-wide code review sweep; the sweep's remaining items (and the unfixed remainders of
items 3 and 5 below) are still open in `TODO.md`.

1. **R1 — pinned map hid blocking prompts.** `.modal-overlay` z-index raised 10 → 70
   (`components/modals/Modal.css`) so every blocking prompt sits above the pinned Run Map (`.encounter-map--pinned`,
   z 60).
   **`RouteChoiceMap` focus — closed, browser-verified (2026-10-03).** The suspected "focus pulled to a covered
   town" was never a separate defect: the focus-pull landed on a town hidden under the pinned map, and raising the
   modal above it makes the focused town the visible one. Playwright, seeded run (seed=1/BULBASAUR), pinned map
   forced open via DOM click on `.map-toggle-btn` while the route-choice modal was up: overlay z 70 vs map z 60;
   the first offered town (`.town-map-town--offered`) is `document.activeElement` and a hit-test at its centre
   lands inside `.route-choice-modal`; screenshot shows the card fully above the map. The residual keyboard issue
   (Tab escaping the modal) is the open R3 "Modal accessibility" item in `TODO.md`. Also: a Playwright run on the
   non-E2E path (title → VENUSAUR → nickname) rendered fine with no page errors; an earlier blank `#root` in
   headless Puppeteer did not reproduce and is unexplained (not filed as a bug).
2. **R1 — flinch from a slower attacker carried into the next turn.** `Battle.cs` now clears `IsFlinched` on both
   creatures at end of turn (beside the `HazeSuppressedStatus` reset), so a flinch set after the target already
   acted is no longer consumed by its next turn. **Test:** `FlinchContractTests.SlowerFlincherDoesNotCostTargetItsNextTurn`.
   **Substitute blocks flinch — also done (2026-10-03).** `FlinchEffect` (`MoveEffects.cs`) is now gated on
   `!ctx.TargetShieldedBySubstitute`. Verified against the primary source (pret/pokered master, fetched
   2026-10-03, not memory): `engine/battle/effects.asm` `FlinchSideEffect:` begins `call CheckTargetSubstitute` /
   `ret nz` (tests `HAS_SUBSTITUTE_UP` on the target's `wBattleStatus2`); `engine/battle/core.asm`
   `AttackSubstitute` (~lines 4849-4900) clears `HAS_SUBSTITUTE_UP` when the decoy breaks and then
   `.nullifyEffect` zeroes the attacker's move effect, so no side effect runs on the breaking hit either — this
   matches the pre-existing `_targetShieldedAtImpact` snapshot in `AttackAction`. Not generation-variable (Gen 2+
   block it too), so no `IBattleRules` seam. **Tests:** `FlinchContractTests.SubstituteShieldsTheTargetFromFlinch`
   (Theory, 200 / 1 = decoy survives / decoy breaks), both cases verified to FAIL with the gate removed. Rationale
   lives in `GEN_DIFFERENCES.md` → Status Quirks.
3. **R1 — a faulted run task never told the client.** `GameSessionManager`'s run-task catch-all now calls the new
   `SignalRBattleEventEmitter.SendRunFaulted()`, which sends a transport-level `RunFaulted` message on
   `OnBattleEvent` (not a `BattleEvent`; never cached, so never replayed). `useBattleHub.ts` handles it like a
   failed resume: clears the persisted active game and navigates to the Title Screen with the notice "The run hit
   an unexpected server error and ended." The server does not close the socket. **No test covers this path** (the
   emitter send, the catch-all call, and the client handler are all unpinned) — a remaining gap, noted in `TODO.md`.
4. **R3 — level-up panel covered the player nameplate.** `LevelUpStatPanel` is now the first child of
   `.player-corner` (BattleScreen.tsx), so it stacks in-flow above the party strip and nameplate; the
   independent `bottom/right` anchor and z-index were removed from `.levelup-panel` (`BattleScreen.css`).
5. **R2 dev scripts — `e2e.ps1` failure path crashed.** The "No JSON report was written" line passed `-f` args
   to `Write-Host` as a second `-ForegroundColor`; the format expression is now parenthesised. The other dev-script
   bullets (`-StartStack` leaving the backend running, `stop-dev.ps1` killing :5173, `test.ps1 -E2E -StartStack`
   exiting 0 when the backend never starts) remain open in `TODO.md`.

Files: `creaturegame/Combat/Battle.cs`, `creaturegame.Web/Battle/{GameSessionManager,SignalRBattleEventEmitter}.cs`,
`ClientApp/src/{hooks/useBattleHub.ts,pages/BattleScreen.tsx,pages/BattleScreen.css,components/modals/Modal.css}`,
`e2e.ps1`, `tests/creaturegame.Tests/Integration/Gen1Attacks/FlinchContractTests.cs`. Design note → `ARCHITECTURE.md`
§2.7 ("A crashed run is reported by a transport-level `RunFaulted`…").

---

## E2E `voluntary-switch.spec.ts` failing standalone — Dev-Mode `forceDraft` ✅ DONE (2026-10-02)

**Symptom:** the last E2E (test 38 of 38) failed standalone — `walkSeedsUntil` exhausted all 8, then all 16, seeds
without ever reaching a switchable turn (a party of two).

**Root cause:** a party of two needs a themed draft, which is gated on every 3rd win × a 55% roll
(`DraftCalculator`), and a Lv30 lead often dies after 2 wins to the first gate boss's crit. Commit `0eb0d53`
("Level-gate Strong/Boss movesets") also changed encounter generation, so what each seed plays drifted — the
seed walk that used to land a draft no longer did. (Another instance of the "seed is not determinism" lesson in
`TODO.md` → *Browser-Based UI Testing*.)

**Fix:** a Dev-Mode-gated `forceDraft`. Client `?forceDraft=1` on the seeded `/select` URL
(`utils/startGameRequest.ts`) → `StartGameRequest.ForceDraft` → `GameSessionManager.RegisterSession(forceDraft)`
stores `forceDraft && devMode.Enabled` → `EncounterFactory.BuildDraftSupplier(forceOffer)` skips the cadence + roll
(the fought-pool guardrail is kept). E2E helpers `startBattle`/`walkSeedsUntil` gained a `forceDraft` option; the
spec walks seeds `[1,2,3,4]` with `forceDraft` and asserts `/api/dev/status` is enabled first; `e2e.ps1` and
`test.ps1 -StartStack` set `DevMode__Enabled=true` explicitly. Rationale → `ARCHITECTURE.md` §2.7 ("E2E reaches a
party of two by a Dev-Mode forceDraft"). Files: `GameController.cs`, `GameSessionManager.cs`, `EncounterFactory.cs`,
`StarterSelection.tsx`, `startGameRequest.ts`, `e2e/helpers.ts`, `e2e/voluntary-switch.spec.ts`, `e2e.ps1`,
`test.ps1`. Tests: `DevModeTests` (3 gate cases), `EncounterFactoryDraftTests` (2 force-offer cases),
`startGameRequest.test.ts`. Verified: spec passes standalone (2/2).

**Open follow-up (live in `TODO.md` → *Browser-Based UI Testing*):** the spec still takes ~3.0 min — it burns several
seeds before forcing lands a switchable turn.

---

## Repo-sweep R1 — lost modal answers soft-lock the run (parts a + b) ✅ DONE (2026-10-02)

Found by the 2026-10-02 repo-wide code review sweep (R1 "players get stuck or lose control"; the sweep's remaining
items are still open in `TODO.md`). One root cause, three reports: an answer to a blocking prompt could be lost in
transit. **Parts (a) and (b) are fixed; part (c) is not** (see below).

**(a) Server — shop BUY then LEAVE dropped the LEAVE.** Every `SignalRInput.Set*` completed only a
currently-pending handshake, so a shop answer landing between two prompts was discarded; a BUY followed immediately
by a LEAVE left the server looping in the shop. **Fix:** `SignalRInput.SetShopAction` / `ChooseShopActionAsync` now
keep a lock-guarded shop-action backlog — open from the first shop prompt until a LEAVE is consumed or `Cancel`,
cleared on LEAVE — so back-to-back answers are consumed in order. **Tests:** 5 new `SignalRInputTests`, each bounded
with a 5 s `WaitAsync` so a regression fails instead of hanging; sabotage-verified.

**(b) Client — modals hid before `invoke` resolved.** Every blocking-modal answer in `useBattleHub` hid its modal
immediately, so an answer rejected during the reconnect window left the player with no modal and no way to answer.
**Fix:** new `hooks/answerPrompt.ts` (`submitPromptAnswer`) plus a `RESTORE_PROMPT` reducer action / `PromptKey` type —
the modal still hides at once, but re-opens if the hub invoke is rejected (restoring only into an empty slot).
**Tests:** 6 new Vitest tests (`answerPrompt.test.ts`); sabotage-verified.

**Decision (user, 2026-10-02):** the targeted fix (backlog + re-open-on-rejection) was chosen over a prompt-id/ack
protocol or a client-only restore. Design rationale → `ARCHITECTURE.md` §2.7 ("A modal answer must not be lost in
transit…"). Files: `creaturegame.Web/Battle/SignalRInput.cs`, `ClientApp/src/hooks/{answerPrompt.ts,battleReducer.ts,
useBattleHub.ts}`, `ClientApp/src/battle/timeline.ts`.

**Part (c) — still open:** the server's reconnect replay (`SignalRBattleEventEmitter`) doesn't re-open an *open*
prompt after a refresh. This is the already-documented Known Gap in `TODO.md` → *Known Gaps* ("Session Resume doesn't
cover a reconnect during a between-node blocking prompt"); it was not duplicated as a new item.

### R1b follow-ups 1–5 from this fix's `pr-review` (verdict PR-READY) ✅ DONE (2026-10-03); item 6 ruled ✅ (2026-10-04); items 7–9 ✅ DONE (2026-10-06)

The cheap, no-behaviour-change follow-ups the review recommended (nine in all; numbers kept).

**Items 7–9 — three advisories, all S, run-layer, runtime-only, no Gen 1 surface (✅ DONE 2026-10-06).** Not
player-visible beyond a cosmetic balance fix; no `PRODUCT_SPEC.md` entry.

7. **Restored shop shows the current balance.** `battleReducer.ts` `RESTORE_PROMPT` used the balance captured at the
   LEAVE click, so a `SHOP_PURCHASED` landing between the click and the restore left `shop.balance` stale vs. `gold`.
   Now applies `state.gold` to `shop.balance` when restoring the shop. Pinned by a new `battleReducer.test.ts` case
   (`SHOW_SHOP`(100) → `HIDE_SHOP` → `SHOP_PURCHASED`(70) → `RESTORE_PROMPT` with the stale value → balance 70).
8. **The ten `answerPrompt` routes are a tested table.** Extracted into `hooks/promptAnswers.ts` (`PROMPT_ANSWERS`:
   key, hide action, hub method); `useBattleHub.ts` reads from it. `hooks/promptAnswers.test.ts` pins each entry and
   runs each hide action through the real reducer. **Fallback taken:** the agreed acceptance was "drive each callback
   with a fake hub connection, fallback = extract a pure table"; the fallback was used because the repo has no
   `@testing-library`/jsdom/`renderHook` and the hook builds its connection internally. **Known residual gap:**
   nothing asserts that each `useBattleHub` callback picks the right table entry (a swapped key in a callback would
   pass); closing it needs a hook-test harness or injectable connection.
9. **`CloseShopIfLeaving` closes on any non-BUY answer.** `SignalRInput.cs` now returns on `action is BuyShopItem`
   (previously `action is not LeaveShop` ended the shop only on LEAVE), matching `ShopRunEvent`. No new test:
   `SignalRInputTests` already pin buy-leaves-open / leave-closes.

Gates: format-gate PASS, test-runner 2066/2066 (E2E not run); `pr-review` skipped by user decision.

**Item 6 — ruled by the user, 2026-10-04: intended.** Rapid repeated shop BUY clicks are now all honoured where
some were previously dropped; the dropped click was the bug. No code change.

1. **Test the branch the fix exists for.** All five original shop tests sent the second answer *before* awaiting
   `first`, so they only hit the "pending TCS already completed" path. Added
   `SignalRInputTests.ShopActions_LeaveArrivingAfterBuyWasConsumed_IsServedByTheNextPrompt` (send BUY, await the
   first prompt so it is cleared, send LEAVE, assert the next `ChooseShopActionAsync` is already completed with
   LEAVE — the "no prompt pending, shop open" branch).
2. **Test that serving a queued LEAVE clears the backlog.** Added
   `SignalRInputTests.ShopActions_ServingAQueuedLeave_ClearsTheRestOfTheBacklog` (BUY, LEAVE, stray BUY all sent
   before awaiting; first = BUY, second = LEAVE, a third prompt is not completed).
3. **`RESTORE_PROMPT`'s `key` is now tied to its `value` by type.** The `RESTORE_PROMPT` action in `timeline.ts` is
   a mapped type over `PromptKey`; `submitPromptAnswer` / `PromptAnswer` / `answerPrompt` are generic over
   `K extends PromptKey`. One `as Action` cast remains inside the generic `submitPromptAnswer` (TypeScript can't
   narrow the mapped union through a generic `K`). Verified a mismatched key/value in a concrete literal no longer
   compiles. Types only.
4. **Documented the accepted "rejected-after-sent" trade-off** in `ARCHITECTURE.md` §2.7 ("Accepted trade-off"
   paragraph): SignalR also rejects an already-sent call when the connection closes before the reply, so the
   server may have consumed the answer while the client re-opens a modal that is no longer live. Accepted because
   it is mostly harmless (a one-shot answer is dropped; a shop BUY is dropped because the shop is closed); a
   prompt-id protocol would cover it.
5. **`Cancel_MidShop_…` now pins what it pins.** Renamed `Cancel_WithANonEmptyShopBacklog_StillMakesTheNextShopPromptThrow`
   with an explanatory comment (it passes regardless of backlog clearing, because `_cancelled` never resets and
   `ChooseShopActionAsync` throws at its cancelled check first); `SignalRInput.Cancel`'s
   `_shopOpen = false; _shopBacklog.Clear()` lines are marked as housekeeping.

Files: `tests/creaturegame.Tests/Integration/Web/SignalRInputTests.cs`, `creaturegame.Web/Battle/SignalRInput.cs`,
`ClientApp/src/{battle/timeline.ts,hooks/answerPrompt.ts,hooks/useBattleHub.ts}`, `ARCHITECTURE.md`.

---

## Repo-sweep R1 — curing a status didn't clear `CarriedStatus` ✅ DONE (2026-10-02)

Found by the 2026-10-02 repo-wide code review sweep (R1 "Engine"; the sweep's remaining items are still open in
`TODO.md`). **Bug:** `HealingItemEffect.ClearStatus` (`ItemEffects.cs`) cleared only the battle-half status
(`Battle.Status`/`SleepTurns`/`ToxicCounter`), not the permanent-half `Creature.CarriedStatus` that the engine
re-applies on the next entry. Two live scenarios: (1) an **Antidote-line / Full Heal / Full Restore item used on a
bench member** — the cure was undone the moment that member next switched in (`Battle.BringInMember` re-applies
`CarriedStatus`); (2) the **Treasure/Mystery-node quick-heal on the lead** (`RewardResolution.ApplyHeal`, which
goes through the same `ClearStatus`) — the lead re-opened the next battle afflicted again (`BattleRunEvent`
re-applies the lead's `CarriedStatus` at the opening). `ReviveItemEffect` already cleared it; `ClearStatus` did not.

**Fix:** `ClearStatus` now also nulls `Creature.CarriedStatus`, so every cure path (status-cure items, Full Restore,
the quick-heal reward) clears both halves. `STATE_MODEL.md` §2 gained a "Curing a status clears both halves"
paragraph. **Tests (sabotage-verified red without the fix):** `ItemEffectTests` ×2 (cure items clear
`CarriedStatus`), `QuickHealRewardTests` ×1 (quick-heal on the lead), `BattleVoluntarySwitchTests` ×1
(end-to-end through a real voluntary switch: cured bench member enters clean). Player-visible: a cured creature no
longer re-enters afflicted.

---

## Repo-sweep R2 — two latent 1/256-miss test flakes + a vacuous resume assertion ✅ DONE (2026-10-02)

**Vacuous assertion (also R2, fixed 2026-10-02):** `SessionResumeTests.cs` →
`ReplayLastKnownState_ResendsEveryCachedEvent_InItsNaturalOrder_ToWhicheverConnectionIsNowCurrent` compared
`(string, object)` tuples by reference against a fresh-per-send payload, so the "conn-1 got nothing new" check could
never match. Replaced with a count check: conn-1's event count captured before the replay must be unchanged after
it. Test-only, not player-visible.

**Flakes:** found by the 2026-10-02 repo-wide code review sweep (R2 "Test flakes"; the sweep's remaining items are still open
in `TODO.md`). `BattleIntegrationTests.cs` — `Battle_SlowerCreature_ActionSkipped_WhenKilledFirst` and
`Battle_EndOfTurnResidualSkipped_WhenOwnAttackFaintsTheOpponentThatTurn` — ran unseeded Gen 1 rules, so the Gen 1
1/256 always-miss (≈0.4% per test per run) could let the enemy act / let the poison tick and fail the assertion.
Fix (test-only): both now construct `Battle` with `rules: AlwaysHitRules.Instance` and
`rng: new SeededRandomSource(0)`, matching the existing deterministic tests. No product change, not player-visible.

---

## Dev Mode — server-gated debug switch + enemy overview + damage-roll ranges ✅ DONE (2026-10-02)

*(Moved here from `TODO.md` → *Dev Mode*; planned and implemented 2026-10-02. Open follow-ups — enemy stat
stages, further dev actions — stay in `TODO.md` → *Dev Mode — open follow-ups*.)*

**Why:** the user wants to play deep runs and inspect what the game is doing. First feature: an enemy-creature
overview (the CHECK POKEMON sheet, for the *foe*). The switch is **server-gated** so the deployed Fly app can
never leak enemy stats or expose debug actions, whatever a client sets in localStorage.

**Design (ratified 2026-10-02):**
- **Server flag is the authority.** `DevModeOptions` (config key `DevMode:Enabled`); default
  `builder.Environment.IsDevelopment()` — `dev.ps1` launches with `ASPNETCORE_ENVIRONMENT=Development`, Fly runs
  Production, so prod is off with no extra config. An env var (`DevMode__Enabled`) overrides either way.
- **Client toggle is a second, per-viewer layer.** `GET /api/dev/status` → `{ enabled }`; the Settings panel
  shows the "Dev mode" toggle **only when the server says enabled**, persisted as `devMode: boolean` (default
  off) in `utils/settings.ts`. A small "DEV" badge shows in the HUD while it's on.
- **Every dev endpoint re-checks the server flag** (404 when disabled) — hiding the toggle is UX, not security.
- **Dev actions hang off one gate** (`DevController`).

**Item 1 — flag + toggle (ec000a6):** `DevModeOptions` + DI registration + `DevController` `GET /api/dev/status`;
`Settings.devMode` + `useDevMode` hook; toggle in `SettingsPanel`; HUD DEV badge.

**Item 2 — enemy overview:** `GET /api/dev/{gameId}/enemy` in `DevController` (404 when the server flag is off or
the run has no enemy yet), reusing `PlayerOverviewDto` over `GameSessionManager.GetEnemyCreature(gameId)`
(`ActiveBattle.Enemy`, recorded by the `RunDirector` enemy supplier; display-only read, same no-lock reasoning as
`GetPlayerCreature`). Client: with dev mode on, clicking/tapping the enemy nameplate opens `EnemyOverviewModal`,
which wraps `CreatureOverview` in `enemy` mode (no party picker, no Exp rows).
*Deviations from the plan:* the endpoint is under `/api/dev/` (not `/api/game/`); the trigger is click/tap on the
nameplate, not hover (works on touch); stat stages are **not** shown (`PlayerOverviewDto` has none) — open
follow-up in `TODO.md`.

**Item 3 — damage-roll ranges (low–high):** show each attack's min–max damage in the combat log, the fight menu
and CHECK POKEMON (player sheet and dev enemy sheet), all dev-gated.
- **Single source of truth = the real formula.** `DamageCalculator.EstimateRange` reuses `ComputeDamage` with the
  variance pinned to the rules' bounds — no second copy of the formula. `DamageCalculator.ScreenMultiplier` is
  shared with `AttackAction` so Reflect/Light Screen agree.
- **Seam (gen-agnostic DoD):** `IBattleRules.DamageVarianceRange` and `IBattleRules.PsywaveDamageRange(source)`
  added; `Gen1BattleRules` reads both its roll (`RollDamageVariance`, `RollPsywaveDamage`) and its range from the
  same constants/helper (217–255/255; Psywave 1..floor(1.5 x level)), so range and roll cannot disagree.
- **Per category:** Standard/Drain/SelfDestruct → min–max; Fixed/LevelBased → exact; OHKO → target's current HP;
  SuperFang → half the target's current HP; Psywave → from the seam; status/other (incl. Counter/Bide) → none
  (null). Multi-hit is per hit. Immune (0x) → 0.
- **Decisions ratified 2026-10-02:** NO crit ranges anywhere — every range is non-crit, so a crit hit's actual
  damage can exceed its printed range; and ranges are always measured against the **current** foe (enemy side =
  the foe's moves vs the active player creature; benched slots measured as if sent in).
- **Combat log — computed engine-side, stripped at the web emitter.** `DamageDealt` gains nullable
  `MinDamage`/`MaxDamage` stamped by `AttackAction` (`_hitRange`). The engine is gate-ignorant;
  `SignalRBattleEventEmitter(includeDamageRange)` withholds them unless `DevModeOptions.Enabled`
  (`GameSessionManager` takes an optional `DevModeOptions`). Client: `took 37 damage (32–38)!`
  (`formatDamageRange`; an exact amount prints one number).
- **Menus / CHECK POKEMON:** `GET /api/dev/{gameId}/damage-ranges?side=player|enemy&slot=n` (404 when dev off).
  Client hook `useDamageRanges`; a DMG line on each fight-menu move button and a DMG entry on every CHECK POKEMON
  move row, including the dev enemy sheet.
- **Tests:** `DamageRangeTests` (min <= every rolled damage <= max across seeds, per category, stages/Burn/screens,
  seam), `DevModeTests` (endpoint 404/200, emitter strips fields when off), Vitest `formatDamageRange`/timeline.
  Not automated: the fight-menu / CHECK POKEMON rendering (no DOM harness).

**Tests:** C# — `DevModeTests` (flag default/override, endpoints 404 off / 200 on); Vitest — settings round-trip
(`devMode` default/validation) and `enemyOverviewUrl`. The Settings toggle's hidden-when-server-disabled
rendering and the nameplate click → modal flow have no automated test (no DOM harness; verified by reading only).

---

## Level-Gated Strong/Boss Movesets ✅ DONE (2026-10-02)

*(Moved here from `TODO.md` → *Level-Gated Strong/Boss Movesets*; the full record, including the review follow-ups
and the user-adjudicated waivers, lives here. Planned and implemented 2026-10-02.)*

**Bug:** an L10 Elite Psyduck could open with Hydro Pump. `LearnsetMoveSelector.Select` skipped the learn-level
check for `TmEnhanced` (Strong) and `Optimal` (Boss) (`LearnsetMoveSelector.cs`, the `Optimal or TmEnhanced`
branch), and `EncounterFactory.CreateEnemyAsync` fed those tiers every level-up row plus every Machine row.
Psyduck's Hydro Pump is a level-up row at 52, ignored. Base tiers already honored `LearnLevel <= level`. (Follow-on to
*Boss/Strong "Optimal" moveset could hand a species moves it could never legally learn*, 2026-09-27, which made the
pool species-legal but left it level-ungated.)

**Why not "global min level the move appears at":** `PokemonLearnset` has Gyarados learning Hydro Pump at level 1 (a
starting move), so the global minimum is 1 and gates nothing. 18 of the 55 TM-learnable moves have no level-up row on
any species, so they'd have no floor at all. `PokemonGameAvailability` carries no encounter levels either
(Wild/Static/etc. per version only).

**Legality rule (decided 2026-10-02):** a move is legal for a creature at level L if
1. the species learns it by **level-up** → only if `LearnLevel <= L` (the species' own row wins; no new data), or
2. the species learns it **only by TM/HM** → only if `L >= Attack.MinLevel`.

`Attack.MinLevel` (new nullable column, `moves.db`) is a **hand-curated floor for every TM/HM move** (all 55), keyed
by when the TM is obtainable in Red/Blue (`PokeApiConnector/PokeAPI/MoveMinLevels.cs`; source: pokemondb.net Red/Blue
TM + HM tables; a TM with several sources takes the earliest). Null for every non-machine move.
*Changed from the original plan (2026-10-02):* the plan derived a level-up minimum for TMs that other species also
level-up learn, and curated only the 18 TM-only moves. Data showed the level-up minimum is a poor proxy for a TM (Body
Slam → 25, Mega Punch → 20, ~half the TMs have none) and `MinLevel` is only ever read for Machine rows, so one curated
table over all 55 is simpler and more accurate. No power-curve fallback was needed.

**As built:**
- **Selector** — the `TmEnhanced`/`Optimal` branch of `LearnsetMoveSelector.Select` gates level-up rows on
  `LearnLevel <= level` and Machine rows on a `machineFloor` (`Func<Attack,int>?`). It is a **required** parameter on
  `SelectWithFallback` (pass `null` explicitly for "no floor", which leaves Machine rows ungated — required so a
  future Strong/Boss caller can't forget it, a `pr-review` advisory). `EncounterFactory` passes
  `MachineFloorOrThrow`, which **throws** on a TM/HM move with no `MinLevel` (a stale `moves.db`) rather than passing
  it ungated; it is a named method so the Boss-oracle test uses the factory's exact policy. Tests: `LearnsetMoveSelectorTests` (Psyduck-style level-up gate, Machine floor, rewritten
  strong-tier legality cases).
- **Empty-gate fallback — resolved, no code change.** The worry was `SelectWithFallback`'s *random* fallback bypassing
  the gate when the gated pool is empty. A fallback to the level-up pick is dead code: any level-up row legal at the
  level already passes the strong-tier gate, so it could never add a move. The gate can only empty if a species has no
  level-1 level-up row, and every species has one (data check 2026-10-02), so the random fallback stays the "importer
  not run" last resort only. Invariant pinned by `StrongTierMoveLevelGateTests.EverySpecies_HasALevelOneLevelUpMove_…`.
- **Data** — `Attack.MinLevel` + `AddMoveMinLevel` migration; the curated table (`MoveMinLevels`), set by
  `MoveImport.MapToAttack` on a full import (so `Moves.Update` can't wipe it), plus an offline
  `dotnet run --project PokeApiConnector -- move-levels` that re-applies it to an existing `moves.db` without the
  network — used to update the committed `moves.db` (55 moves). `EncounterFactory.BuildCreature` passes the floor.
  Tests: `MoveMappingTests` (mapper), `StrongTierMoveLevelGateTests` (live-DB pin: every Machine-learned move has a
  floor and no other move does; Strong/Boss enemies never hold a move before its legality level over 60 seeds each),
  and `Boss_MovesetMatchesTmEnhanced…` now recomputes with the floor.
  **Gotcha:** the dev stack/MCP keeps `moves.db` open in WAL mode, so an edit can sit in `moves.db-wal` and leave the
  committed file unchanged — run `PRAGMA wal_checkpoint(TRUNCATE)` (done here) before committing a `.db`. Floors are
  an approximation of party level at each TM's earliest source; `requirements-review` should sanity-check the table.
- **Tests** — the planned test list is covered by the three suites above (Psyduck L10-vs-L52 gate, TM floor
  below/at/above, move-less guard via the level-1 invariant pin, `MinLevel` mapper + live-DB pins, rewritten
  `LearnsetMoveSelectorTests` strong-tier cases).
- **Docs** — `ENCOUNTER_DESIGN.md` §3.5 rewritten (level-legality rule, why a curated table rather than a derived
  minimum, why no empty-gate fallback, the two-places-change-together hazard); `DATA_IMPORT.md` §4.1.1 (the table,
  `move-levels` command, pins), §3 standalone-stage list, §6 WAL gotcha; `LearnsetMoveSelector` enum docs and
  `Attack.MinLevel` comment cut to pointers.

**Review follow-ups (all gates ran 2026-10-02; `requirements-review` raised 7 items, `pr-review` requested 3 docs fixes
+ 2 recommended + 1 advisory — all applied; `pr-review` was not re-run, per the repo's no-fix-loop rule):**
- **Stone-evolved encounter floor (user's direction).** `Gen1EvolutionRules.StoneEvolutionLevel = 30` makes a stone
  edge floor encounters at 30 (via `IEvolutionRules.MinLevelFor`; it never changes when an evolution fires). Previously
  `0`, so a stone-evolved form carrying level-1 power moves (Nidoking Thrash, Arcanine Take Down…) could be fought at
  level 5. A flat tuning constant like `TradeEvolutionLevel`, not a canonical value. `ENCOUNTER_DESIGN.md` §3.8 +
  `PRODUCT_SPEC.md` §3 updated; tests in `EvolutionMinLevelTests` / `Gen1EvolutionRulesTests`.
- **`FilterByMinLevel` fallback (user's direction).** The wild/Elite/Boss `fallback: true` path now returns the themed
  species with the *lowest* floor (every tie) instead of the whole themed pool. Cannot fire against today's Kanto
  rosters. Tests in `EncounterFactoryFilterByMinLevelTests`.
- **Floor policy.** A Machine move with no `MinLevel` throws (`MachineFloorOrThrow`); `machineFloor` is required on
  `SelectWithFallback`; `MoveMappingTests.CuratedFloors_PinKnownRedBlueSources` pins seven anchor floors; the
  level-1-row invariant pin moved to `StrongTierMoveLevelGateTests`; `EncounterFactoryMachineFloorTests` covers the
  throw (including through the real selector). Floors verified: Body Slam (S.S. Anne) and Dream Eater (Viridian City,
  after Giovanni) against several sources; Psychic/Mimic stay at 40 (Saffron's Mr. Psychic/Copycat need no Silph).
- **Adjudicated by the user:** *accepted* — a species' own level-up row beats a TM (`LearnsetMapper` keeps a move that
  is both as level-up only; matches Gen 1), `MinLevel` rides the planned per-`(moveId, generation)` `Attack` split (no
  generation key now), floors as an approximate tuning table against this game's level curve, a gated pool that holds
  only weak moves; *waived* — Gyarados' level-1 Hydro Pump (genuine Gen 1: Bite/Dragon Rage/Hydro Pump/Leer at level 1);
  *confirmed* — Boss has no moveset edge over Strong (it never did after the 2026-09-27 legality fix); a Boss punches
  above through a higher level (stats/DVs/BST), or later other levers such as a party, never a wider or ungated pool.
- **Not run / open observations:** E2E was not run (opt-in) — seed-walking specs (`walkSeedsUntil`) may land on
  different species below level 30 now that stone forms are filtered; recommend `.\e2e.ps1 -Spec <spec>` if a spec
  flakes. Drafts decline more often below level 30 in biomes whose fought pool is mostly stone-evolved forms (a
  consequence of the tuning call, not a defect).

---

## Frontend tech debt — segment `BattleScreen.css` ✅ DONE (2026-10-01)

*(Moved here from `TODO.md` → Generation Profile → Stage 4d+. A pure-move refactor; no player-visible change.)*

**Problem.** `pages/BattleScreen.css` was 2,479 lines / 34 sections with ~30 recent commits touching it, held ~12
modals' CSS inside a *page* stylesheet, `Modal.tsx` imported it from `pages/` (component→page dependency inverted),
and skinning one modal took 3 edits ~1,400 lines apart.

**What shipped (CSS + import lines only; no component logic).** `BattleScreen.css` 2,479 → 1,741 lines. Modal CSS
moved **verbatim** into `creaturegame.Web/ClientApp/src/components/modals/`:
- `Modal.css` — backdrop `.modal-overlay` + its `--corner` variant + the `modal-fade` / `modal-rise` keyframes.
- `ModalFrame.css` — the shared Kanto Sage double-frame rule + the roomier-padding rule. Imported by `Modal.tsx`, so
  it loads before every modal sheet. **A new simple modal joins by adding its card class to BOTH selector lists.**
- `MoveReplacementModal.css`, `BattleEndedOverlay.css`, `RewardChoiceModal.css`, `ShopModal.css`,
  `NicknameModal.css`, `AcquisitionModal.css`.
- `RecoveryCard.css` — Evolution + Poké Center share `.recovery-modal`.
- `RosterPicker.css` — the `.lead-*` family: `LeadChoiceModal`, `SwitchInModal`, `MoveTeachTargetModal`,
  `PartyCard`, plus CHECK POKEMON (`BattleScreen.tsx`) and `CreatureOverview`, which import it explicitly.
Each modal `.tsx` imports its own sheet right after `import { Modal }`.

**Deliberately left in `BattleScreen.css`:** the level-up panel's base + title/table skin (not a modal; its frame
rule lives in `ModalFrame.css`), the route-choice modal (interleaved with the Town Map family and the shared
reduced-motion block), the `levelup-pop` keyframes (used by both `.modal-overlay` and `.levelup-panel`),
biome-title/sub, the `.bag-gold` box, drop-hover.

**Known remaining wart (as of 2026-10-01):** `Modal.tsx` still imported `../../pages/BattleScreen.css` (the modals'
buttons/tokens — `.action-btn`, `.move-btn` — lived there), so the component→page dependency was only partly
inverted.

**Wart closed ✅ DONE (2026-10-17).** New `components/buttons.css` holds the shared `.action-btn` / `.move-btn` chrome
and their `[data-generation="gen1"]` Kanto Sage rules, moved verbatim from `pages/BattleScreen.css`. `Modal.tsx`
imports `../buttons.css`; `BattleScreen.tsx` imports `../components/buttons.css` (before `./BattleScreen.css`). The
`levelup-pop` keyframes moved into `components/modals/Modal.css` (shared by the modal backdrop and the level-up
panel), superseding the "left in `BattleScreen.css`" note above. Modifier rules (`.move-btn--stab`,
`.action-btn--waiting`, the `.move-pp` hover colour) stay in `BattleScreen.css`, which loads after `buttons.css`.
Moved multi-line comments were cut to one-line pointers (`GENERATION_PROFILE.md` decision 10). Verification:
Puppeteer on the dev stack (`?seed=42`), hash of every computed style property of every element identical before and
after in four states (starter screen + nickname modal; route-choice map with waiting command buttons; battle command
menu; move menu), each read twice and stable, screenshots identical; tsc PASS, Vitest 331/331. Not compared: the
production build.

**Verification.** (1) Line-multiset proof: all 2,255 non-blank original lines present exactly once across old + new
files; the only non-verbatim edits are comment/header text (stale "up with `.levelup-panel`" pointers →
`ModalFrame.css`, file header comments, one pointer comment left in `BattleScreen.css`). (2) Computed-style A/B in a
real browser (Puppeteer against the dev server): 306 element/theme measurements across 9 modal markups ×
{gen1, no profile}, hashed per element, old monolith vs new split — 0 mismatches; baseline confirmed genuine
(monolith loaded, new sheets blank). (3) `tsc` clean, Vitest 283/283, `vite build` OK.
**Not run:** Playwright E2E (opt-in, user-run — recommend `.\e2e.ps1 -Spec level-up`); `pr-review` skipped on
purpose (CSS/imports only). The A/B used hand-built markup mirroring each component's nesting, not live gameplay, so
a modal whose real markup has a class the snippet lacked is not covered.

---

## Creature Identity — id-keyed events ✅ COMPLETE (2026-09-29, all 4 stages)

*(Moved here from `TODO.md` → *Creature Identity — id-keyed events*, Tier 1.5. Planned 2026-09-28, built in four
stages 2026-09-28/29. The write-up below is the plan-time text with per-stage outcomes; "the interim stop-gap" and
"the client still routes by name until Stage 3" describe the world **before** Stage 3. Note the stop-gap (an
`"Enemy <NAME>"` rename in `Battle.StartFightAsync`) lived only in the uncommitted working tree during development
and was removed in Stage 3 — **it never reached a commit**, so no released build ever had it. Current design →
`ARCHITECTURE.md` §2.2, "Creatures are identified by id".)*

**Caveats carried forward:** a bare `Battle` outside `RunDirector` has `0/0` ids (see Stage 3). E2E status is in
the post-review addendum below.

**Problem.** Every creature-referencing `BattleEvent` carries a display *name* (`AttackerName`, `TargetName`,
`CreatureName`, …), and the client decides which side an event lands on by comparing that name to the player's
(`timeline.ts` `side()`, `battleReducer.ts` `UPDATE_HP`/`UPDATE_STATUS`/`CLEAR_STATUS`/`LEAD_CHANGED`/
`CREATURE_RENAMED`). The engine is fine — it routes by object reference (`AttackAction.Source/Target`,
`_participants`) — so this is purely a wire/client defect. **Bug that surfaced it (2026-09-28):** a wild PIDGEY vs
the player's un-nicknamed PIDGEY sent the enemy's hit FX onto the player's sprite. **Interim stop-gap (working
tree only, never committed — removed in Stage 3):** `Battle.StartFightAsync` renamed a colliding enemy to
`"Enemy <NAME>"` for the fight. It covered enemy-vs-party only. **Not covered (likely, unverified — Stage 0 proves or disproves):** two same-named
*party* members (a drafted twin, or two nicknamed alike) — a Potion on a benched twin would move the *lead's* HP
bar (`UPDATE_HP` matches `playerName`), and `LEAD_CHANGED` / `CREATURE_RENAMED` `find` the first name match.
`Creature Naming` (archive) made collisions likelier and its plan recorded "no code looks up a creature by
`Name`" — true of the engine, false of the client.

**Decision (user, 2026-09-28): identity, not a stop-gap.** Names stay for *display text*; ids do all *routing*.

### Design
- **`Creature.Id : int`** — the individual's identity, **stable across evolution, Transform/Mimic and nickname
  changes** (it is the creature, not the species: `SpeciesId`/`Name` both legitimately change; `Id` never does).
  `0` = unassigned.
- **Minted by a per-run `CreatureIdSource`** (monotonic counter owned by the run, threaded to
  `EncounterFactory.BuildCreature` — the single builder for starter / draft / boss catch / wild enemies). **Not
  `Guid.NewGuid()`:** the run promises same-seed → same event sequence (`GAME_LOOP.md` §5); a random id would
  break it. A counter created in the deterministic order the run already builds creatures keeps it. **Not a
  process-global counter** either (concurrent games + test order would leak into wire values).
- **Events keep the name field (display) and gain an `…Id` sibling (routing)** — additive, so the log text
  path is untouched. `BattleStarted`/`TurnStarted` carry `PlayerId`/`EnemyId`; every other creature event carries
  the id of the creature it names. Party wire types (`PartyMemberDto`, `PartyUpdated`, `LeadChanged`,
  `CreatureSwitchedIn`, acquisition events) carry ids, so two same-named members are distinguishable.
- **Client:** `ExpandContext.playerName` → `playerId`; `side(id)`; reducer holds `playerId`/`enemyId` and matches
  `UPDATE_*` by id; `PartyMember.id`; `LEAD_CHANGED`/`CREATURE_RENAMED` find by id. Names only ever reach
  `LOG`/nameplate text.
- **Inbound stays slot-keyed** (`UseItem`, `RespondAcquisition`, `ForgetMove`, switch) — already unambiguous;
  do not migrate it. Revisit only if slots stop being stable (e.g. a PC box).
- **Retire the stop-gap** in the same stage that makes the client id-routed (delete the rename + its tests →
  replace with id probes), so the workaround doesn't outlive its reason.

### Staging (each stage independently shippable; stop for greenlight between them)
- [x] **Stage 0 — prove the gap** ✅ DONE (2026-09-28, tests only, no product change). **The party half is a
  real bug, not latent.** Two legs: (a) engine/wire —
  `ItemActionBattleTests.UsingPotion_OnABenchTwin_…` shows `ItemEffects` heals the right member by reference but
  emits `Healed` named identically to the lead's (a characterization test; Stage 2 replaces its assertion with
  "the two ids differ"); (b) client — two `it.fails` reducer cases in `battleReducer.test.ts` assert the correct
  behaviour and are verified to fail on their real assertions: a benched twin's heal moves the **lead's** HP bar
  (`UPDATE_HP`), and a benched twin's evolution renames the **on-field** creature (`CREATURE_RENAMED`). Stage 3
  turns red on them by design — that is the cue to drop the `.fails` and pass ids. **Not tested, by design:**
  `LEAD_CHANGED`'s first-name-match `find` — the correct answer isn't expressible without an id in the action,
  so it is covered by Stage 3's id probes instead.
- [x] **Stage 1 — engine identity** ✅ DONE (2026-09-28, no wire change). `Creature.Id` (`internal set`, 0 =
  unassigned), `CreatureIdSource` (counter from 1, `Assign` is idempotent, `HighWater` for the future save
  layer), owned by **`RunState.Ids`**. **Deviation from the plan as drafted:** minting is in the core
  `RunDirector`/`RunState`, *not* `EncounterFactory.BuildCreature` — the factory is a singleton shared across
  runs, so it cannot own per-run state, and threading a source through its four public entry points would have
  been churn for nothing. `RunState`'s constructor identifies the starting party (starter = id 1);
  `RunDirector` wraps the enemy, draft and boss-catch suppliers so every creature entering the run is
  identified at the one place all three pass through. Tests: `CreatureIdSourceTests` (unique/monotonic/
  idempotent/per-run-scoped, survives nickname + identity snapshot-restore), `EvolveToTests` (id survives
  evolution), `CreatureIdentityRunTests` (a real run with a same-named wild twin *and* a same-named drafted twin:
  all ids unique and non-zero, entry order, same seed ⇒ same ids). **Verified by sabotage:** bypassing the foe
  wrapper fails exactly the two foe probes (both foes `Id 0`); the same-seed test was strengthened to assert
  non-zero, since two runs of zeros would otherwise pass vacuously.
- [x] **Stage 2 — wire** ✅ DONE (2026-09-29; server side only — the client still routes by name until Stage 3).
  ~60 event records + `PartyMemberInfo`/`MoveTeachCandidateInfo` gained an `int …Id` sibling beside each
  creature-naming string (`TargetName`→`TargetId`, `Name`→`Id`, …), **required and un-defaulted** so the compiler
  flags every construction site (146 sites; a forgotten id can't compile, let alone default to 0 silently).
  Names stay for display text. Shapes worth knowing for Stage 3: `EvolutionOffered`/`CreatureEvolved` carry **one
  `CreatureId`** (from/to are the same creature, so no `FromId`/`ToId`); `TransformedInto` carries both
  `CreatureId` and `TargetId`; `CreatureAcquired.ReplacedId` is `int?` (null on an open-slot deposit);
  `BattleEnded.WinnerId`, `RunEnded.FinalCreatureId`, `SwitchInOffered.FaintedId`. `MapEvent` and both nested
  projections (`ProjectPartyMember`, `ProjectMoveTeachCandidate`) project them, so the party-hydrate REST snapshot
  carries ids too. Wire field names are the camelCase of the record's (`targetId`, `creatureId`, `id`).
  **Two new generic guards in `WebEventContractTests`:** `EveryCreatureNameOnTheWireHasAnIdSibling` (reflects over
  every event *and* nested payload record; any `…Name` string not in the `NonCreatureNameProperties` allowlist or
  the `NonCreaturePayloadTypes` set — `RegionMapBiome`, `BiomeOption`, `MoveInfo` — must have an int sibling, so a
  future event can't ship name-only) and `EveryCreatureIdProjectsUnderItsOwnNameWithItsOwnValue` (gives each id a
  distinct sentinel and asserts it arrives under its own name — catches a crossed wire the presence-only field
  guard can't). **Verified by sabotage:** `EnemyId = e.PlayerId` in the `BattleStarted` arm fails exactly the value
  guard (`sent 1003, arrived as 1001`); un-allowlisting `ScreenName` fails exactly the sibling guard. Engine-level:
  `SameNameBattleTests.SameNamedCombatants_EveryEventIdentifiesItsCreatureById` (real `Battle`, ids only — stays
  valid when Stage 3 removes the rename) and the Stage 0 characterization test is **replaced** by
  `UsingPotion_OnABenchTwin_…CarryingTheTwinsIdNotTheLeads`. Console emitter unchanged (text).
  *Mechanics note:* the call-site edit was a regex over `new <Event>(<expr>.Name` → `…, <expr>.Id` (98 sites) plus
  16 hand edits the compiler enumerated; every regex case's first argument was a `Creature`, checked, because an
  `Attack` also has `.Name`/`.Id` and would have compiled silently.
- [x] **Stage 3 — client routing** ✅ DONE (2026-09-29). `ExpandContext.playerName` → `playerId`; `side(id)`;
  reducer state gains `playerId`/`enemyId` (names kept for display) and `UPDATE_HP`/`UPDATE_STATUS`/
  `CLEAR_STATUS`/`LEAD_CHANGED`/`CREATURE_RENAMED`/`SWITCHED_IN`/`PARTY_SET` all key on ids; `PartyMember` and
  `MoveTeachCandidate` carry `id`; `nextPlayerName` → `nextPlayerId`. **A simplification, not just a port:**
  `CreatureEvolved` no longer touches player identity at all (the id is stable across the rename), so the old
  "guard on the from-name" special case is gone. `Battle.StartFightAsync`'s interim `"Enemy X"` rename (never
  committed) is **deleted** (names now stay identical on the wire; `SameNameBattleTests` rewritten to assert that). **The two Stage 0
  `it.fails` cases are now ordinary passing tests**, alongside new same-name cases: wild-vs-player HP/status,
  lead-vs-benched-twin heal, twin evolution (both directions), `LEAD_CHANGED` onto the promoted twin (not the
  first row with that name), `PARTY_SET` not hijacked by a same-named lead, and the whole `expandEvent` side
  family (shake, lunge, faint, Transform, status, win/loss). **`routing.test.ts`** is the "no name-routing"
  guard: it scans `timeline.ts`/`battleReducer.ts`/`playerIdentity.ts` (comments stripped) for any equality
  against a `*Name`, with a self-test that the pattern still matches the old shapes so it can't go vacuous —
  **verified by sabotage** (a reintroduced `=== state.playerName` fails exactly the reducer's assertion). Needed a
  two-line `src/raw-imports.d.ts` for Vite's `?raw` import. **Verified live:** a real run over SignalR shows
  camelCase ids on the wire (`playerId`/`enemyId`, `attackerId` → `targetId`) and the enemy's hit carrying the
  *player's* id. **Not verified in a browser** — the reported same-name fight itself wasn't reproduced end to end
  (E2E is user-opt-in): the engine (`SameNamedCombatants_…`) and client (`same-named combatants…`) halves are each
  pinned, and the live probe pins the seam between them.
  **Known limit, by design:** a bare `Battle` outside `RunDirector` (i.e. tests) has `0/0` combatants — ids are
  assigned by `RunDirector`, which is the only production entry.
- [x] **Post-review addendum (2026-09-29).** `pr-review` returned CHANGES-REQUESTED (one blocker + four small
  items), all resolved: the value guard now walks **nested** records (`PartyMemberInfo.Id`,
  `MoveTeachCandidateInfo.Id` — sabotage-verified: mapping `Id = SpeciesId` fails five nested paths); the boss-catch
  id wrapper is pinned by `BossCatch_WhenOffered_AndAccepted…` (bypassing it fails exactly that test); doc pointers
  repointed to `ARCHITECTURE.md` §2.2; `routing.test.ts` also scans `useBattleHub.ts` and catches loose `==`/`!=`
  (its header lists what it still can't: `.includes(name)`, `switch (name)`, name-keyed `Map`s); `STATE_MODEL.md`
  notes that a save layer must persist `RunState.Ids.HighWater`. **Resume follow-up (a `pr-review` advisory,
  pre-existing under name routing):** the reconnect replay re-sends the *cached* `BattleStarted` (the encounter's
  original lead) plus the latest `TurnStarted`, so a refresh after a mid-battle switch-in left the client believing
  the outgoing creature was fighting. `TurnStarted` now restates identity — `nextPlayerId` handles it and the
  `TURN_STARTED` action re-asserts `playerId`/`enemyId`/names — so the next turn prompt self-corrects (tests
  simulate the stale-replay sequence). **Possibly still open, unrelated to ids and NOT verified:** the *player sprite's
  species* after such a refresh — `TurnStarted` carries no species id, so nothing on this path re-derives it; whether
  the remounted scene shows the wrong species was not checked.

### DoR coverage
1. **Acceptance:** with a same-named player/enemy, a same-named benched twin, and a nickname equal to the enemy's
   species, every damage/HP/status/faint/switch effect lands on the correct sprite and HUD row; the reflection
   guard fails if a creature event lacks an id; no name-based routing remains client-side.
2. **Design pass:** this plan; central-method impact is limited to `BuildCreature` + `Battle`'s event emission
   (adds ids, changes no battle math). No frontend *visual* design — provisional flag not needed.
3. **Gen-variable surface:** **none — identity is gen-invariant** (litmus: Gen 2 changes no id semantics). It is
   an enabler for later-gen shapes (doubles need >1 creature per side, which name→side routing cannot express).
   No `IBattleRules` member; `TestAltProfile` needs no new slice (state this in the Stage 1 PR).
4. **Gen 1 source of truth:** N/A — infrastructure, not a mechanic. Nothing to assert against the cartridge.
5. **Data vs runtime:** runtime + wire + client only. **No importer/DB change.** (Future save layer persists
   `Id` and the source's high-water mark.)
6. **Quirk to test:** the collision cases in (1), incl. the **falsification** requirement — verify by sabotage
   (route one arm by name again → exactly its probe fails, others stay green).
7. **Dependencies:** none blocking. Should land **before** Catch (`CaptureAttempted(TargetName, …)` would
   otherwise ship name-keyed) and before `PlayerSave`/`SavedCreature`. `Fusion` (design-guide inspiration) would
   mint a *new* id for the fused creature and retire both parents' — decide when planned, not now.

### Risks / open questions
- **Test churn:** many tests assert `AttackerName == "Player"`. Names stay on events, so they keep passing;
  only routing tests change. Tests constructing `new Creature("X")` get `Id 0` — the guard must treat 0 as
  "unassigned" and tests that exercise routing assign ids explicitly.
- **Wire size:** one int per creature reference — negligible.
- **Session Resume:** ids survive a client refresh (server holds the run). A *server restart* is the save
  layer's problem (persist the counter with the creature ids).

---

## TM/HM — Move-Teach Rewards ✅ SHIPPED (2026-09-28)

*(Moved here from `TODO.md` → *TM/HM — Move-Teach Rewards*. `/plan` and full `/dev` implementation both landed
2026-09-28, same session.)*

**The goal.** A second move-acquisition channel beyond level-up + evolution: occasionally, as a battle-win drop
or a reward-node pick, the player is offered a **move a current party member could legally learn** (Gen 1's real
TM/HM learnset, already imported), shown with its stats, and picking it teaches that move on the spot.

**Decisions locked with the user (2026-09-28), as built:**
1. **Delivery is reward-choice, not an inventory item.** No Bag entry, no `ItemCategory.Tm`, no `IItemEffect`,
   no out-of-battle UI surface. A move-teach is one more `RewardOption` kind (`MoveTeachRewardOption`) in the
   existing pick-one-of-N `RewardChoice` flow (`RewardChoiceModal`, `RewardCalculator`). Picking the card teaches
   the move immediately — nothing is carried in a bag, so the Tier 2 bag-persistence question was never a
   dependency.
2. **TMs only, no HMs.** Gen 1's 5 HMs exist to gate field interactions this engine's route-graph overworld has
   no equivalent of — out of scope, unforced.
3. **Rarity — substitution chance, provisional/tunable like every other `RewardCalculator` constant:** a
   move-teach offer substitutes the **first** item-reward slot (mirrors how `TryRollHeal` already substitutes
   the second), gated first on "does any live party member have an eligible legal-and-unknown Machine move" — no
   candidate anywhere in the party always falls back to a normal item roll. **Shipped rates**
   (`RewardCalculator.MoveTeachChanceFor`): WildBattle/EliteBattle **5%**, Treasure/Mystery **20%**, BossBattle
   **35%**.
4. **Legality reuses the exact Machine-row data `TmEnhanced`/`Optimal` already query** — no new import, no new
   `items.db` table, no TM-number↔move catalog. `PokemonLearnset.Method == LearnMethod.Machine` rows are the
   sole legality gate. Cosmetic real Gen 1 TM numbering was flagged as a nice-to-have and **not built**.
5. **Target selection is a "Teach [move] to a Pokémon?" screen, not a bound card — a roguelite QoL improvement,
   not a literal Gen 1 reproduction.** The reward card offers the move alone; picking it opens a party-list
   prompt — every live member marked **ABLE**/**NOT ABLE** up front (per that member's own Machine-row legality
   + whether it already knows the move). **Corrected during `requirements-review` (2026-09-28):** real Gen 1
   doesn't pre-flag legality — it lets you pick any party member and only tells you *afterward*, via a "But,
   {POKÉMON} can't learn {move}." message, if it can't learn it. Showing ABLE/NOT ABLE before selection is a
   deliberate UX improvement over the source games, not a fidelity claim; the write-up originally overstated
   this as "a real Gen 1 screen," which was wrong and is corrected here rather than silently fixed. Only an ABLE
   row is selectable; picking one runs the existing move-replacement flow (free-slot auto-learn, or the
   `MoveReplacementRequired` forget-a-move prompt) exactly as it does for a level-up learn. **Built as reusable
   infrastructure** — the ABLE/NOT ABLE picker + its legality query are generic, not wired one-off to this reward
   path alone (`MoveTeachTargetModal`/`ChooseMoveTeachTargetAsync`/`MoveLearning.TeachMoveAsync`).

**Superseded scope.** The original 2026-09-27 Known-Gaps sizing assumed a physical bag item (`ItemImport` work, a
new `ItemCategory.Tm` + `IItemEffect`, single-use-vs-infinite scarcity gated on bag persistence). None of that
was needed under the reward-choice design — the whole item/effect/bag/scarcity layer drops out because there is
no item to hold.

**Gen 1 fidelity note.** The *moves offered* are Gen-1-authentic (real TM/HM-learnable moves per species, gated
by the same Machine data the enemy AI already trusts). The *delivery mechanism* — a roguelite reward-choice card
instead of a held, reusable bag item — is a deliberate adaptation, the same class of choice as the existing
Draft/Boss-catch/Reward-Choice systems layered on top of Gen 1 combat fidelity.

**Gen-variable surface: none new.** `PokemonLearnset.Generation` + `IContentScope` already gate Machine rows by
generation — no new `IBattleRules`/seam member was needed.

**As built:**
- **Backend:** `RunLoop.cs` — `MoveTeachRewardOption(Attack Move, bool[] AbleBySlot) : RewardOption` and
  `RewardContext.Party` (the live party snapshot a reward roll needs to see). `IBattleInput
  .ChooseMoveTeachTargetAsync` (default auto-picks the first able member; only the interactive web input blocks
  on a real choice). `BattleEvents.cs` — `MoveTeachTargetRequired` (move stats + per-member `Candidates`) and
  `MoveTeachCandidateInfo` (species/name/level/HP/status + `Able`). `MoveLearning.TeachMoveAsync` — a new
  single-move entry point extracted alongside `LearnMovesForLevelAsync`, sharing the same
  `MoveLearned`/`MoveForgotten`/`MoveLearnDeclined` events and the forget-a-move prompt. `RewardResolution.cs` —
  after `RewardGranted` fires, a `MoveTeachRewardOption` pick raises `MoveTeachTargetRequired`, awaits
  `ChooseMoveTeachTargetAsync`, and an in-range ABLE slot runs `MoveLearning.TeachMoveAsync`; an ineligible/
  stale/declined pick is a no-op (reward already granted, only the teach is skipped).
  `RewardCalculator.RollMoveTeachOption` (web layer, `internal` for direct testing) builds the candidate pool
  from the whole party's Machine-legal-and-unknown moves, weighted by `LearnsetMoveSelector.MoveScore` (made
  `public` for this) using each move's *best-fit* party member's score. `EncounterFactory
  .LoadMachineLearnsetsAsync` loads every content-scoped species' Machine learnset **once per run** (species id
  → legal move ids) — needed up front since a later draft/boss-catch pick can bring in any species, not just the
  starter — carried on the new `RunSetup.MachineMovesBySpecies` / `PendingSession.MachineMovesBySpecies` and
  threaded through `GameSessionManager`/`GameController`. `SignalRInput.SetMoveTeachTargetChoice` +
  `BattleHub`/`SignalRBattleEventEmitter` wiring complete the web round-trip.
- **Frontend:** `RewardChoiceModal.tsx` — a `moveTeach` reward card (move name, `TypeBadge`, PWR/ACC/PP line).
  New `MoveTeachTargetModal.tsx` — the ABLE/NOT-ABLE party-list "Teach {move}?" screen, reusing `PartyCard`
  (disabled + "· Unable" note on a NOT ABLE member) and a "Don't teach" decline button. `timeline.ts`/
  `battleReducer.ts`/`useBattleHub.ts` carry the new `moveTeach` option kind and the `MoveTeachTargetRequired`
  prompt; `BattleScreen.tsx` renders the new modal.
- **Tests:** `RewardCalculatorTests` — 4 new cases on `RollMoveTeachOption` (empty legality dict → null; a
  legality row for a different species never leaks in; a member who already knows the move yields no candidate
  for that member; a mixed-party roll marks only the eligible slot ABLE, pinning the two distinct NOT-ABLE
  reasons — no Machine row vs. already-known — land on the same `false` verdict without collapsing into one
  check). `WebEventContractTests` — 2 new `ProjectionExceptions` entries (`MoveTeachRewardOption.Move`/
  `.AbleBySlot`, deliberately absent under their own names) + 2 value-level projection tests
  (`RewardChoiceOffered_Projection_CarriesMoveTeachOptionFields`,
  `MoveTeachTargetRequired_Projection_CarriesMoveStatsAndCandidateAbility` — the latter pins a NOT ABLE
  candidate projects `Able: false` rather than being dropped or defaulted true). `timeline.test.ts` — 1 new case
  for the `moveTeach` timeline arm. Full suite green: 1573 .NET, 259 Vitest, `tsc` clean.

**`requirements-review` (2026-09-28): 5 findings, all resolved (3 fixed outright, 2 adjudicated by the user).**
1. **Fixed — real bug:** PokeAPI's `move_learn_method == "machine"` (→ `LearnMethod.Machine`) does **not**
   distinguish TM from HM, so a species' genuine Machine row for an HM (verified live: Squirtle→Surf,
   Charmander→Strength, both species→Cut) was leaking into the move-teach pool — directly contradicting locked
   decision #2 above. Fixed with a hand-verified exclusion list, the same domain-knowledge-in-code pattern
   `DATA_IMPORT.md` uses everywhere PokeAPI can't express a Gen 1 fact: `RewardCalculator.Gen1HmMoveIds =
   [15, 19, 57, 70, 148]` (Cut/Fly/Surf/Strength/Flash), filtered out of the candidate pool before scoring.
   Pinned by `RollMoveTeachOption_NeverOffersAnHm_EvenWhenTheSpeciesHasARealMachineRowForIt`.
2. **Fixed — real test-coverage gap:** the apply path (`RewardResolution.ApplyMoveTeachAsync` →
   `MoveLearning.TeachMoveAsync` → `IBattleInput.ChooseMoveTeachTargetAsync`) had zero coverage — only the roll
   (`RollMoveTeachOption`) and the wire projection were tested. New `MoveTeachRewardTests.cs` (core project,
   mirrors `QuickHealRewardTests.cs`'s end-to-end-through-`RewardResolution` shape): auto-learn into a free
   slot; the full-moveset forget-a-move prompt; and — the specific Gen 1 quirk flagged — a **fainted** party
   member is still a fully valid, selectable teach target (nothing in the path gates on `Creature.IsAlive`).
3. **Fixed — overstated fidelity claim:** decision #5's "a real Gen 1 ... screen" framing was wrong. Real Gen 1
   doesn't pre-flag ABLE/NOT ABLE — it lets you pick any member and only tells you *afterward* if it can't
   learn the move. Corrected in both this entry (decision #5, above) and `PRODUCT_SPEC.md` to name the
   ABLE/NOT-ABLE upfront picker as a deliberate roguelite QoL improvement, not a reproduction.
4. **Fixed — user's call: give move-teach a fixed rarity for gold scaling.** A move-teach substituting the
   first item slot meant `BuildChoice`'s `bestRarity` (which scales the accompanying gold bag) only ever saw
   surviving `ItemRewardOption`s — so whenever move-teach fired, the gold bag silently priced at the `Common`
   floor instead of whatever rarity the substituted item slot would have rolled (up to ~43% less gold, worst on
   Boss). Fixed by extracting the rarity resolution into `RewardCalculator.ResolveBestRarity` (now directly
   unit-testable without an RNG) and having it count a `MoveTeachRewardOption` as `RewardRarity.Rare` — it has
   no `Item`/`Cost` of its own to classify by `RarityOf`, and Rare reflects that it's a build-crafting pick, not
   a throwaway. Pinned by 3 new `ResolveBestRarity_*` tests (treats move-teach as Rare when no item survives;
   an Epic item still outranks it; falls back to Common when nothing rolled).
5. **Fixed — user's call: protect Boss's Revive odds.** The same substitution measurably cut the Boss-only
   Revive item's effective drop rate on the exact node (Boss, 35% substitution chance) where it's already the
   sole channel for that item — both item slots could roll Revive before, and move-teach displacing the first
   removed one of the two shots. Fixed: on Boss nodes only, move-teach now substitutes the **second** item slot
   instead of the first, so the first slot's own item roll — the one Revive can occupy — is never at risk,
   regardless of whether move-teach fires that visit. Every other tier is Revive-ineligible anyway (`RollItemOption`'s
   own Boss-only gate), so the slot ordering doesn't matter there — move-teach still substitutes the first slot
   off-Boss. Pinned by `RollRewardChoice_OnBoss_MoveTeachNeverDisplacesTheFirstItemSlot` (200 seeds, asserts the
   invariant on every seed that actually rolled a move-teach, and that at least one did — not vacuously true).

**`pr-review` (2026-09-28): CHANGES-REQUESTED → all 3 blockers fixed, most RECOMMENDED items also applied.**
1. **Fixed — a real seam-architecture leak.** `RewardCalculator.Gen1HmMoveIds` (the fix for
   `requirements-review` finding #1 above) was itself a Gen 1 content hardcode in web-layer runtime code — a
   later generation's HM roster differs (Gen 2 adds Waterfall/Whirlpool), so under a second profile it would
   have silently mis-classified those moves as TMs with every test green, exactly the "silently runs Gen 1"
   hazard `GenerationProfile.cs`'s own class doc warns about, and it directly contradicted this entry's own
   "Gen-variable surface: none new" claim. Fixed by promoting it to a real profile slice:
   `GenerationProfile.HmMoveIds` (required, so every profile must supply one), `Gen1Profile`'s real five ids,
   `TestAltProfile`'s deliberately-empty set as the falsification leg. The exclusion moved into
   `EncounterFactory.LoadMachineLearnsetsAsync` (the dictionary it returns is TM-only by construction now), and
   `RewardCalculator.RollMoveTeachOption` no longer filters by move id at all — it trusts whatever legality
   dictionary it's handed. Pinned by 2 new `EncounterFactoryGenerationProfileTests` (the HM exclusion reads
   `profile.HmMoveIds`, not a hardcoded list — verified against the real DB, Squirtle→Surf; and the read is
   content-scoped like every other catalog read in the file). `GENERATION_PROFILE.md` §2.1 gained a row for the
   new slice.
2. **Fixed — the missing falsification legs above** were this finding; folded into item 1 rather than listed
   twice (a new catalog read with no `TestAltProfile` probe is a ship-blocking gap in this codebase's own
   convention, `GENERATION_PROFILE.md` §5(b)/§8).
3. **Fixed — stale/inaccurate docs.** `ENCOUNTER_DESIGN.md` §5.1 now states the Boss second-slot rule, the
   Rare-for-gold rule, and the roll-time `AbleBySlot` constraint (with its actual dependency named — the reward
   roll must precede any evolution/draft offer within the same win, per `BattleRunEvent
   .GrantBattleRewardAsync`); the `RunLoop.cs` comment that used to be the sole record of that reasoning is now
   a pointer. "Live party member" (wrong — a fainted member is a valid target) corrected in `PRODUCT_SPEC.md`
   and the `RollMoveTeachOption` XML doc.
4. **Fixed — RECOMMENDED, the untested defensive path.** `RewardResolution.ApplyMoveTeachAsync`'s guard against
   a stale/tampered client pick (a NOT-ABLE slot, an out-of-range slot, or an explicit decline) had no coverage.
   New `ScriptedInput.TeachesSlot` + 4 `MoveTeachRewardTests` cases (decline still grants the reward but teaches
   nothing; a NOT-ABLE pick is a no-op; an out-of-range pick is a no-op; a `MoveTeachTargetRequired`'s
   `Candidates[i].Able` matches the roll's `AbleBySlot` exactly).
5. **Fixed — RECOMMENDED, two more `RewardCalculator` invariants.** New seeded-loop tests: off-Boss, move-teach
   always sits at index 0 when it fires (the Boss rule's inverse case); a party/legality pairing with no
   eligible candidate never rolls a move-teach and always leaves an item in the first slot (the "always falls
   back" claim, previously asserted only in prose).
6. **Fixed — RECOMMENDED, the leftover "real Gen 1" phrasing** (`requirements-review` finding #3 corrected the
   claim in the archive/spec but missed several code comments): swept `BattleEvents.cs`, `IBattleInput.cs`,
   `RewardResolution.cs`, `timeline.ts` (×2), and this file's own decision #5 above to point at
   `ENCOUNTER_DESIGN.md` §5.1's corrected framing instead of re-asserting "a real Gen 1 screen."
7. **Fixed — RECOMMENDED, stale `docs/TODO.md` pointers.** Every inline `<c>docs/TODO.md</c>` reference to this
   feature (`RunLoop.cs`, `RewardCalculator.cs` ×2, `EncounterFactory.cs` ×2, `GameSessionManager.cs`,
   `BattleHub.cs`, `WebEventContractTests.cs`) now points at `docs/TODO_ARCHIVE.md`, since the feature is
   archived, not active. `TODO.md`'s own *Known Gaps* pointer entry also had the "real Gen 1 ABLE/NOT-ABLE"
   phrasing, corrected there too.
8. **Fixed — RECOMMENDED, one more Vitest case.** No test parsed a `kind: 'moveTeach'` option's actual move
   fields (only the null-defaulted fields on other kinds were exercised); added one to `timeline.test.ts`.
9. **Deferred — advisory-level, not fixed:** a `TestAltProfile`-style wiring test for `RewardContext.Party`
   itself (proving `BattleRunEvent`/`RewardRunEvent` thread the run's real party, not a stale/default one) and a
   `battleReducer.test.ts` SHOW/HIDE pair test for `MOVE_TEACH_TARGET`. Both are real gaps of the same
   "nullable-default could silently disable the feature" shape this codebase watches for, but lower-urgency than
   the fixed items — left for whenever this file is next touched, not scheduled.
   Full suite green after all fixes: 1589 .NET, 261 Vitest, `tsc` clean, CSharpier clean.

---

## Boss/Strong "Optimal" moveset could hand a species moves it could never legally learn ✅ FIXED (2026-09-27)

*(Moved here from `TODO.md` → *Known Gaps*; the design was decided and written up 2026-09-27, then implemented
and tested the same day.)*

**The bug.** `MoveSelectionStrategy.Optimal` (the Boss tier) picked its top-N moves from the *entire* DB move
pool (`LearnsetMoveSelector.cs`'s `Select()`, `SelectBest(movesById.Values, ...)`), with zero learnability
filter — e.g. a wild Boss Scyther could roll Hydro Pump. This was the *documented* intent
(`ENCOUNTER_DESIGN.md` §3.5's table said "**any** move… ignoring legality"), not a regression — the design
itself let bosses "cheat" past Gen 1 legality, contradicting the "true Gen 1 clone" principle (`CLAUDE.md` →
Design Principles) and the Strong tier's own already-correct behaviour (`TmEnhanced` only draws from the
species' real learnset rows).

**Decided design (user's call).** `Optimal` is redefined to mean "the best moveset the species could
*legitimately* have," not "the best moveset in the abstract" — it draws from the same legal pool as
`TmEnhanced` (level-up + TM/HM `Machine` rows), never a move outside it. Since neither strategy is level-gated
and both are deterministic top-N by the same `MoveScore`, **Boss and Strong now compute the identical moveset
for a given species** — there's only one legitimate "best legal kit," so nothing is lost by them agreeing. Boss
stays distinctly stronger than Strong entirely through the other three `EnemyTierSpec` levers, which already
exceed Strong's: Perfect DVs (vs. High), level +6 (vs. +3), BST ×1.20 (vs. ×1.10) — see `EnemyArchetype.cs`'s
`BossArchetype`/`StrongArchetype`. Considered and declined: giving `Optimal` its own coverage-aware algorithm
(e.g. preferring a complementary coverage move over a second same-type move) instead of reusing `TmEnhanced`'s
plain top-N-by-score — rejected as unneeded complexity for what was asked.

**As built:**
- `LearnsetMoveSelector.cs` — `Select()`'s `Optimal` branch now shares `TmEnhanced`'s species-legal pool
  (`if (strategy is MoveSelectionStrategy.Optimal or MoveSelectionStrategy.TmEnhanced)` over the caller-supplied
  `learnset` rows), instead of `SelectBest(movesById.Values, ...)` over the whole DB. `MoveSelectionStrategy
  .Optimal`'s XML doc rewritten to match (no longer says "the entire move pool, ignoring legality").
- `EncounterFactory.cs` (~428-433) — `allowedMethods` now loads `LearnMethod.Machine` rows for `Optimal` too,
  not just `TmEnhanced` (previously `Optimal` didn't even fetch TM/HM data, which didn't matter while the
  selector ignored the learnset entirely for that strategy).
- `ENCOUNTER_DESIGN.md` §3.5's table + §3.6's integration-hazard note updated to match (Optimal no longer
  documented as "any move, ignoring legality").
- **Tests:** `LearnsetMoveSelectorTests` — `Learnset_Optimal_PicksHighestScoreMovesFromAllMoves_IgnoringLearnsetAndLevel`
  rewritten into `Learnset_Optimal_PicksBestSpeciesLegalMoves_IgnoringLevel_ExcludingIllegal` (asserts legality,
  mirroring the `TmEnhanced` test); added `Learnset_Optimal_AndTmEnhanced_AgreeOnTheSameSpecies` (pins the two
  tiers now compute identical results); fixed `Learnset_MaxMoves_CapsTheMovesetSize` (needed a matching
  learnset since `Optimal` no longer ignores it). `RunSeedReproducibilityTests` —
  `Boss_MovesetMatchesTmEnhancedOnTheSameLegalPool` added: builds 30 Boss enemies across seeds against the
  live DB, independently recomputes each species' expected `TmEnhanced` moveset from its real `Learnsets`
  rows (`Generation == 1`, `LevelUp`/`Machine` only), and asserts an *exact* match — catches not just an
  illegal move but a regression in which learn methods `EncounterFactory.CreateEnemyAsync` loads for
  `Optimal` (the §3.6 "two places change together" hazard), which a weaker "is it legal" check would miss.
  `LearnsetMoveSelector.cs`'s class summary + `SelectBest` comment also updated (caught by `pr-review`) —
  neither described Optimal as ranking a "wider"/"full" pool anymore. Full .NET suite green (1567 passed).

---

## Generation Profile 4d+ · Level-up stat panel — Kanto Sage skin ✅ COMPLETE (2026-09-22)

*(Moved here from `TODO.md` → Generation Profile → Stage 4d+. Two follow-ups stay live there: the Gen-1
level-up-box-contents domain question and the shared double-frame recipe — see the end of this section. Add-ons
for the nickname modal (2026-09-22) and the evolution + Poké Center modals and the move-replacement + game-over cards (both 2026-10-01) are recorded below.)*

**Scope: skin only, no behaviour change.** `LevelUpStatPanel` (`BattleScreen.tsx`, `.levelup-*` in
`BattleScreen.css`) is a non-blocking corner panel (bottom-right above the menu, persists until the next input,
also raised for bench Exp-Share level-ups with the creature named). Before this it had **no
`[data-generation="gen1"]` override** — a dark navy box, sky-blue title, `#44cc44` gains, 4px radius and soft drop
shadow sitting on the light Fog field (the level-up half of the "level-up modal and reward modal" surfaces flagged
2026-08-23, user-reported while playing).

**Design (interactive mockup reviewed with the user 2026-09-22; scratch file, not committed):** one
`[data-generation="gen1"] .levelup-*` override block. Frame = the `.battle-log` double-line recipe (2px ink border +
3px fill ring + 5px ink ring, `--ks-corners` step-notches, radius 0, no drop shadow) on `--ks-fill`; title splits to
`LEVEL UP!` (ink) over a dim `NAME · Lv N` sub-line (**the literal `LEVEL UP!` text stays** — `level-up.spec.ts`
asserts it); **gain = bold ink (user's call)** — the `#44cc44` green is outside the four-colour budget and only
~1.65:1 on `--ks-fill`; blue would read as an XP cue; total = `--ks-dim`. Unchanged: class names
(`.levelup-stat/gain/total`), column padding, the 160ms `levelup-pop`, position, z-index (7, above the party strip),
persist-until-input, and the **base dark rules** (the fallback for a profile with no override).

**As built:**
- `BattleScreen.tsx` — the title `<div className="levelup-title">` now wraps its pieces in spans
  (`levelup-name`, `levelup-sep`, `levelup-head`, `levelup-sep--tail`, `levelup-lv`); `textContent` is identical
  ("NAME · LEVEL UP! · Lv N"), so the base look and `level-up.spec.ts` are unaffected. The spans let the skin re-flow
  the line.
- `BattleScreen.css` — new `[data-generation="gen1"] .levelup-*` block after the base rules (~844): root gets its own
  `color: var(--ks-ink)` (DoR #6b — inherited-colour trap), the double frame + corner notches, a flex re-flow of
  the title (`.levelup-head` `order: -1; flex-basis: 100%` puts LEVEL UP! on its own line, `.levelup-sep--tail`
  hidden), name/sep/Lv dim and un-bolded, `.levelup-gain` ink (bold retained from the base rule), `.levelup-total`
  `--ks-dim` at full opacity. **No `td` padding shorthand** (DoR #6a — this exact panel was bitten before; the
  column-spacing geometry is untouched).
- **DoR:** #3 gen-variable = presentation only, scoped under `[data-generation]`, no seam touched; content/timing/
  persistence gen-invariant. #4 source of truth = `GENERATION_PROFILE.md` §7.3. #5 CSS + span markup only — no
  importer/engine/wire/DB. #7 no dependencies.

**Verified live (2026-09-22, Puppeteer, real battle — seed 1, CHARIZARD Lv5, `playToLevelUp`):** under
`data-generation="gen1"` — ink-on-fill, double-line frame, radius 0, no shadow, bold-ink gains, dim totals, LEVEL UP!
on its own line; the column-spacing geometry (gap 32px, padding 32px) still satisfies `level-up.spec.ts`'s "column
spacing" assertion; with `data-generation` removed, every computed style equals the original base dark rules
(fallback preserved).

**Add-on, same commit (2026-09-22) — NICKNAME modal skinned with the same recipe.** The user asked for
`.nickname-modal` (`components/modals/NicknameModal.tsx`, used by `StarterSelection` and `AcquisitionModal`) to get the
exact same modal CSS. **CSS only, no TSX change.**
- **Shared selector, not a copy:** `.nickname-modal` was added to the level-up frame rule as a selector list
  (`[data-generation="gen1"] .levelup-panel, [data-generation="gen1"] .nickname-modal`) — ONE shared double-line-frame
  rule for the two surfaces. This partly does the "share the recipe instead of copying a 4th time" follow-up for these
  two; `.battle-screen` / `.battle-log` still carry their own copies.
- A small block beside the nickname base rules: padding kept roomier (+8px to clear the ring), title in ink, sub-line
  `--ks-dim`, input on `--ks-fog` with a 2px ink border and a thickened inset-ring focus cue, dim placeholder.
  OK / CANCEL are `.action-btn` — already skinned, unchanged.
- **Verified live (Puppeteer, starter-select screen, seed 1, CHARIZARD):** computed styles match the level-up frame;
  the focus ring confirmed with real page focus; with `data-generation` removed, every value equals the original
  purple dark card (fallback preserved).
- **Not run:** E2E (opt-in; the nickname flow is exercised by `helpers.startBattle` in every spec). Fast tests were
  green before this CSS-only add-on and were not re-run (CSS cannot affect them).

**Not run (level-up panel):** the E2E `level-up.spec.ts` (opt-in, user-run — recommended `.\e2e.ps1 -Spec level-up`).
The bench-attributed variant was not separately screenshotted (same component/markup path). `pr-review` skipped
(CSS/markup-only diff).

**Add-on #2 (2026-10-01) — EVOLUTION prompt + POKÉ CENTER (recovery) modals skinned with the same recipe.** Both
render through the one `.recovery-modal` card (`EvolutionPromptModal.tsx`, `RecoveryModal.tsx`). **CSS only
(`BattleScreen.css`), no TSX change.**
- **Shared selector again:** `.recovery-modal` joined the Kanto Sage double-frame selector list (now level-up panel +
  nickname modal + recovery modal) and the nickname modal's roomier-padding override (clears the ring).
- A small `[data-generation="gen1"]` block restyles `.recovery-title` / `.recovery-sub` / `.recovery-glow` /
  `.recovery-sprite` to ink. Buttons are already-skinned `.action-btn`s, unchanged.
- **Deliberately not touched:** `.acquire-modal` (carries the party-swap picker and a violet accent — needs its own
  mini-plan), the reward modal, the shop.
- **Verified live (Puppeteer, injected markup + screenshot, 2026-10-01).** No tests run (CSS-only); E2E not run.

**Add-on #3 (2026-10-01) — "Tier 1" of the remaining-modals ordering: MOVE-REPLACEMENT prompt + GAME OVER card
skinned (`components/modals/`).** Same recipe: the card class is added to BOTH selector lists in
`ModalFrame.css` (the double-frame rule + the roomier-padding override) and a few ink-colour overrides go in the
modal's own sheet. **CSS only, no TSX change.**
- **`MoveReplacementModal` (`.move-replace-modal`):** added to both `ModalFrame.css` lists;
  `MoveReplacementModal.css` gets gen1 ink title / dim sub / ink question. Its `.move-btn`, `.btn-ghost`
  ("Don't learn") and `.action-btn` (YES/NO) were already skinned; the `--corner` overlay anchoring is unchanged
  (the roomier padding fits the bottom-right anchor). Verified live (Puppeteer screenshot of the choose step, real
  markup incl. `.move-name` and `.btn-ghost.action-back`, in the `--corner` overlay). The confirm step
  (question + YES/NO) was not separately screenshotted.
- **`BattleEndedOverlay` (`.battle-end-modal`, the GAME OVER card):** added to both `ModalFrame.css` lists;
  `BattleEndedOverlay.css` gets gen1 ink title / dim sub / ink stats + values. **Design decision (user,
  2026-10-01): INK-ONLY — no red accent.** The red border / glow / title were the dark skin's game-over signal;
  dropped under the four-colour budget, and the greyed faint sprite carries the beat. The heavier
  `.battle-end-overlay` backdrop is unchanged and independent of the card skin. With no profile applied the
  original dark card (red game-over included) is kept. Verified live (Puppeteer screenshot).
- **Pre-existing bug fixed while there (a base-rule change, not skin-only, in `BattleEndedOverlay.css`):**
  `.battle-end-stats td { padding: 2px 0 }` out-specified `.battle-end-stat`'s `padding-right`, so label and value
  touched ("FINAL LEVELLv14") in BOTH skins (computed `padding-right` was 0px on the default dark skin). Now
  vertical-padding-only — the same trap/fix as `.levelup-table td`. Verified before/after by screenshot. No test
  covers the game-over table geometry.
- **Verification:** `tsc` clean, Vitest 283/283; live Puppeteer checks above. **Not run:** Playwright E2E
  (opt-in, user-run), `pr-review` (skipped — CSS only), and no computed-style A/B (that was for the pure-move
  `BattleScreen.css` split).

**Add-on #4 (2026-10-01) — "Tier 2" of the remaining-modals ordering: ACQUISITION offer (`AcquisitionModal`,
`.acquire-modal`) skinned, incl. its party-swap picker and release-confirm step (`components/modals/`).** Same
frame + an existing recipe (the BAG `.bag-item` one), so no separate plan/mockup was needed. **CSS only, no TSX
change.**
- `.acquire-modal` added to BOTH `ModalFrame.css` lists (double-frame rule + roomier padding).
  `AcquisitionModal.css` gets gen1 ink title / dim sub / ink question.
- **Violet accent dropped to ink** under the four-colour budget (same call as the recovery card's green): the glow
  becomes the same soft ink halo and the sprite loses its coloured drop-shadow.
- **`.acquire-swap-btn`** (the "release which member" buttons) takes the `.bag-item` recipe — 3px ink border + grain,
  invert-block on hover/focus with the `.acquire-swap-lvl` line flipping with it; disabled (the lead, who can't be
  released) simply dims.
- **Deliberately untouched:** the `TypeBadge` pills (semantic, inline-coloured, already shown unskinned on the other
  Kanto Sage screens; an ELECTRIC pill checked legible on the light card); ADD / DECLINE / YES / NO are
  `.action-btn` and "← BACK" is `.btn-ghost`, both already skinned; the embedded `NicknameModal` was already done.
  With no profile applied the original violet card is kept.
- **Verified live (Puppeteer, real markup):** the offer step (with a real ELECTRIC badge) and the swap picker incl.
  hover-invert and the disabled lead. **Not checked:** the release-confirm step not separately screenshotted (same
  card + `.acquire-question` + `.action-btn` as already-verified pieces); no `tsc`/Vitest (CSS only); Playwright
  E2E not run (opt-in, user-run); `pr-review` skipped (CSS only).

**Add-on #5 (2026-10-01) — "Tier 4" of the remaining-modals ordering: REWARD pick (`RewardChoiceModal`,
`.reward-modal`, the surface the user flagged 2026-08-23 as "still the old pre-Kanto-Sage look") and SHOP
(`ShopModal`, `.shop-modal`) skinned in one pass (`components/modals/`).** **CSS only, no TSX change.** Unlike
Tiers 1-2 this needed a design decision first: both surfaces' colours were semantic (rarity-tinted card/row
borders, gold bag, Quick Heal and move-teach accents) and tuned for the dark ground.
- **Decision (user, 2026-10-01), from a three-way live mockup:** (A) *ink ladder* — rarity expressed in ink only
  (how much chrome a card has); (B) *rarity as gameplay signal* — a coloured rarity tag chip; (C) ladder plus two
  chips. The assistant recommended A; **the user chose B.** Ruling: rarity is gameplay signal (it tells the player
  what a pick is worth at the moment of choosing) and is exempt from the four-colour budget, **narrowly — ONLY the
  rarity tag chip carries colour**; cards/rows stay ink-on-fill; every other per-kind accent (gold bag, Quick Heal,
  move-teach, card/row border tints) drops to ink; the rarity word stays on every chip, so nothing is colour-only.
  The ruling itself is recorded in `GENERATION_PROFILE.md` §7.3 → *Clarified during the build* → "Item rarity".
- **Tokens** (`index.css`): `--ks-rarity-common` `#636760`, `--ks-rarity-uncommon` `#2d7a38`, `--ks-rarity-rare`
  `#2F63AF`, `--ks-rarity-epic` `#7a3fa3` — the old dark-ground hues retuned so white chip text holds on them.
- **Frame:** `.reward-modal` and `.shop-modal` added to BOTH `ModalFrame.css` lists (double-frame rule + roomier
  padding). `RewardChoiceModal.css` / `ShopModal.css` get gen1 ink title / dim sub.
- **Reward cards** take the BAG `.bag-item` recipe: 3px ink border + grain, invert-block on hover/focus, no lift,
  no glow; the rarity chips are coloured and stay coloured through the invert.
- **Shop rows:** ink-on-fill + grain, the rarity left-border tint dropped, same chips. Buy / Leave are ink-on-fill
  with invert on hover; a disabled (unaffordable) Buy dims.
- **Deliberately untouched:** `TypeBadge` on the move-teach card; the loot-drop popup (`.drop-hover` /
  `.drop-chip` — its own gold/green chips floating over the canvas on a dark pill, a separate surface). With no
  profile applied both modals keep their original dark gold-accented look with rarity-coloured borders.
- **Verified live (Puppeteer, real markup):** reward pick with all four rarities + gold + Quick Heal + move-teach
  and a hovered Rare card (invert, blue chip holds); shop with a hovered Buy and an unaffordable disabled Epic item
  (dims; first shot taken mid pop-in animation, retaken settled — not a defect); `tsc` clean; `vite build` OK.
  **Not run:** Vitest (CSS only), Playwright E2E (opt-in, user-run — recommend `.\e2e.ps1 -Spec shop` plus the spec
  that drives the reward pick), `pr-review` (skipped — CSS only).

**Add-on #6 (2026-10-01) — "Tier 3" of the remaining-modals ordering, the last open modal family: the ROSTER
PICKER (`.lead-*`, `components/modals/RosterPicker.css`) skinned in one pass.** Greenlit by the user ("yes, start on
the roster picker"). **CSS only, no TSX change.** One `.lead-card` skin covers five surfaces: the three modals
`LeadChoiceModal`, `SwitchInModal`, `MoveTeachTargetModal` (all `.lead-modal`) **and** the two non-modal surfaces
that render `PartyCard` / `.lead-card` on the light `.battle-panel` — the in-battle SWITCH menu (`SwitchMenu` in
`BattleScreen.tsx`) and CHECK POKEMON's party picker (`CreatureOverview.tsx`, which has its own grid override in
`CreatureOverview.css`).
- **Frame:** `.lead-modal` added to BOTH `ModalFrame.css` lists (double-frame rule + roomier padding). Gen1 rules in
  `RosterPicker.css`: ink title / dim sub-line; `.lead-modal` `min-width` 360px.
- **`.lead-card`** takes the BAG `.bag-item` recipe: 3px ink border + grain, invert-block on hover/focus (guarded
  with `:not(:disabled)`), the sky accent dropped to ink; the level line is dim and flips with the invert.
- **HP read** reuses the nameplate bar recipe (fog track + 1px ink border, 6px tall, low endpoint `--ks-hp`). The
  green/yellow thresholds are kept as gameplay signal, scoped to `.lead-card-hp-fill` so the separate party-strip
  chips are untouched.
- **States:** fainted keeps its base greyed look with an ink hover border; disabled-but-not-fainted-not-current
  (e.g. the TM '· Unable') dims to 0.55 with no invert.
- **Design call (assistant, inside the existing recipe, not escalated — revisitable):** the CURRENT lead is marked by
  the dialogue frame's INNER INK RING (inset 2px fill + 4px ink), NOT a permanent invert, because hover/selection
  already mean "invert block" in this skin and an inverted current card would read the same as a hovered one. The
  '· current' / '· OUT' word stays. The disabled current lead (SWITCH menu '· OUT') is deliberately not dimmed.
- **`CreatureOverview.css`:** the gen1 grid minimum widened 72px → 96px so a 10-char nickname fits the
  thicker-bordered card (measured: 88px borderline, 96px no overflow).
- **One small non-skin fix (base rule, ALL skins):** `.lead-modal .action-back { margin-top: var(--sp-md) }` — the
  move-teach modal's "Don't teach…" ghost button sat flush against the card grid (`action-back`'s `margin-top:auto`
  resolves to 0 in a content-height modal); measured gap now 15px. Pre-existing, made obvious by the 3px borders.
- **Deliberately untouched:** the `PartyStrip` chips (`.party-chip*`); `TypeBadge` pills. With no profile applied
  the original dark sky-accented cards are kept.
- **Verified live (Puppeteer, real markup):** lead-choice modal (6 cards, current ring, a 10-char name, low/mid/high
  HP, hover invert); move-teach modal (TypeBadge sub-line, '· Unable' card stays dim and does not invert on hover,
  fainted-but-able card stays normal as the component intends, the decline-button gap); the in-battle SWITCH menu
  (current lead ringed + not dimmed, hovered member inverts, fainted greyed); CHECK POKEMON picker with
  `CreatureOverview.css` loaded (all names fit at 96px, current ring, hover). `tsc` clean; Vitest 283/283.
  **Not verified:** `SwitchInModal` rendered on its own (same `.lead-modal` + the fainted card already verified in
  the SWITCH menu); the no-profile (dark) skin not re-screenshotted (gen1 rules are attribute-scoped; only the
  `action-back` gap rule touches all skins). **Not run:** Playwright E2E (opt-in, user-run — recommend the specs
  that drive in-combat switching, the forced switch-in and CHECK POKEMON); `pr-review` (skipped — CSS only).

**Add-on #7 (2026-10-01) — the ENCOUNTER OVERLAY + NODE LADDER skinned.** Raised by the user ("the encounter
overlay is still old style"). **CSS only, one file** (`pages/BattleScreen.css`): one cohesive `[data-generation="gen1"]`
block right after the ladder base rules. Surfaces: (1) the compact corner PEEK (`.encounter-map`, the ladder in a
small card, auto-shown at ladder changes); (2) the PINNED full-screen Run Map (`.encounter-map--pinned`: top bar with
RUN MAP title + island/biome names + close ×, the Town Map in the middle, the "Encounter Path" ladder panel, the
legend bar); (3) the NODE LADDER (`.ladder-*`) in both; (4) the shared `.type-chip` pills in the Town Map caption
(also shown in the `RouteChoiceMap` host).
- **Pinned = a framed full-screen window:** fill ground, 2px border + the double-line inset ring + corner notches,
  `padding: 10px` so the top-bar/legend/ladder rules sit inside the ring; the dark skin's surveyor grid becomes the
  shared `--ks-grain`, the vignette is dropped. Same frame as `.battle-screen` and the route-choice map, so one map
  reads as the same screen in both hosts.
- **Peek = plain boxed card** (fill + grain + 3px ink border, like the nameplates).
- **Chrome:** top bar / title / biome names / legend / ladder panel to ink/dim with 3px ink rules; close × =
  ink-on-fill with invert hover. The Town Map caption takes its `--ks` tokens back (the old host-scoped
  light-on-dark `.map-overworld` override is kept for the no-profile dark ground only).
- **Ladder tiles:** ink-on-fill + grain, 3px, square (the menu-cell recipe); ink connector spine; done dimmed
  (existing opacity); CURRENT = invert block + the existing ◄ marker.
- **Type chips:** fill pill + 2px ink border, ink name; the type-coloured icon frame stays (type colour is a budget
  source).
- **Decision (user, via a 3-option question):** node-kind colours are INK-ONLY — Boss red and Poké Center pink are
  DROPPED; the glyph (skull/heart/sword/star) + label + sub-label ("Boss — Trainer …") already carry the kind, and the
  current node is the invert block. Rejected: keep Boss red as a narrow threat signal; keep both accents. Assistant's
  framing of the difference from item rarity (which the user ruled a gameplay signal, Add-on #5): rarity had no glyph
  and its chip only carried the word, whereas node kinds have distinct glyphs. (Framing is the assistant's, not
  something the user said.) A chrome decision inside the existing colour budget, not a new exception.
- **Design call (assistant, not escalated — revisitable):** the composition — a framed window rather than flat
  full-screen panels.
- **Closes the earlier "deliberately unskinned" note:** the 2026-08-18 `pr-review` fix (caption near-unreadable on the
  pinned map's dark ground) scoped a light-on-dark override because the pinned panel was left dark pending its own
  catalog turn; this is that turn.
- **Verified live (Puppeteer, real run — New Game → Charmander → route pick → first battle → MAP):** the pinned map
  before/after (before: navy ground, gold titling, dark ladder tiles, near-unreadable caption); the padding fix (rules
  inside the frame); the settled peek on the real ladder markup (current node inverted + ◄); the no-profile peek
  unchanged (computed styles: dark `rgba(8,8,18,.92)`, 8px radius, gold-dim icon borders vs Gen 1's fill/3px
  ink/0 radius); `tsc` clean. **Not verified:** any ladder state other than "first node current" — done-node dimming,
  a Boss-current or Rest tile, a long Boss sub-label wrapping (only the base rules cover them); the no-profile PINNED
  map (only the peek's computed styles compared); the route-choice host of the type chips (same `TypeChip` component
  as the pinned caption). Pre-existing, untouched: the peek overlaps the player nameplate in a ~700px-tall window.
  **Not run:** Playwright E2E (opt-in, user-run — recommend `.\e2e.ps1 -Spec encounter-map`), Vitest (CSS only),
  `pr-review` (skipped — CSS only).

**Left open (live in `TODO.md` → 4d+):** (1) the Gen-1 level-up-box-contents domain claim — whether the
real box lists HP at all (recollection: four rows ATTACK/DEFENSE/SPEED/SPECIAL) and whether it shows gains first,
then totals on a keypress; today's five-row gain+total panel was left as-is (behaviour change, not a skin), for
`requirements-review`/a separate item; (2) promote the double-frame recipe to a shared token/selector — **now
mostly done:** level-up panel + nickname + recovery + move-replacement + game-over + acquisition + reward + shop +
roster picker (`.lead-modal`) card share one rule; only the `.battle-screen` / `.battle-log` copies remain.

---

## Level-25 Exeggcutor "with only Hypnosis and Bind" — ✅ CLOSED, NO DEFECT (2026-09-20)

**Decision (user, 2026-09-20):** a fluke — a misread of the move list, not a bug. No code changed. (Moved here from
`TODO.md` → *Known Gaps*.) The distinct **stone-evolution encounter-level gap** the same sighting prompted is a
separate, still-open entry in `TODO.md` → *Known Gaps* ("Wild/draft selection has no evolution-stage or
natural-minimum-level awareness").

**Original report and investigation (raised 2026-09-12).** A level-25 acquired Exeggcutor reportedly had only 2
moves — Hypnosis and "Bind". Checked against the real `pokemon.db`/`moves.db` data (not assumed): Exeggcutor's Gen 1
level-up learnset is exactly **Hypnosis (level 1), Barrage (level 1), Stomp (level 28)** — nothing else, at any
level, by level-up. So **the 2-move count itself is correct and expected**: at level 25, Stomp (needs 28) isn't
unlocked yet, so `CanonicalLatest` (level-up only, up to 4 moves) has only Hypnosis + Barrage available. **The "Bind"
half didn't check out:** Bind (move id 20) is a real, distinct move in `moves.db`, but it appears **nowhere** in
Exeggcutor's *or* pre-evolution Exeggcute's learnset (level-up or machine) — no code path attaches Bind to an
Exeggcutor. The two candidate explanations were (a) the user misread the move name (Barrage is an uncommon name) and
the game showed Barrage — no bug — or (b) the game genuinely displayed Bind — a real move-selection defect. The user
settled it as (a) on 2026-09-20.

---

## Wild encounter level far below the player's — ✅ ACCEPTED AS-IS (2026-09-20)

**Decision (user, 2026-09-20):** keep the `[50%, 80%]`-of-live-level band as tuned. The mechanism is documented in
`ENCOUNTER_DESIGN.md` §3.3; the band is accepted tuning, not an open design question. No code changed.

**Original report and investigation (moved here from `TODO.md` → *Known Gaps*, 2026-09-20).** Reported
(2026-09-12): a level-23 lead ran into a level-11 wild Fearow, contradicting a prior "not possible" call. The joint
code-analysis session happened (2026-09-13) — full formula, worked example, and the key fact it turned up are
written up in **`ENCOUNTER_DESIGN.md` §3.3**: `ScaleWildLevel` reads the lead's **live, current** level at the
moment of each encounter (never the level chosen at run start — that was the user's working hypothesis, and it's
wrong; `BattleRunEvent` re-reads `s.Player.Level` off the same mutable `Creature` instance every node), and at
shallow depth the raw band is a deliberate **[50%, 80%] of that live level** *before* any archetype offset, with
Weak subtracting 3 more. A level-23 lead landing an 11 is that formula hitting its own documented floor — **not a
bug, not a stale depth read, not a mismatch with an older formula version.** This closed questions (1)/(3)/(4) from
the original entry outright and narrowed (2) to the one thing left unanswered: *is a band this wide — down to 50%
of the lead's live level, which only gets more extreme as the lead outlevels a shallow biome — the tuning we
actually want, now that leads reach the 20s well inside a single biome?* The user's answer (2026-09-20): yes, keep it.

---

## Switched-in creature is the active creature ✅ COMPLETE (2026-09-20; core resolved 2026-07-18)

*(Moved here from `TODO.md` 2026-09-20 when its last open residual — the end-of-battle sweep — closed. Text below is
the former `TODO.md` section, kept as the closing record; only the sweep bullet and the accepted-limitation note at
the end are new.)*

**The requirement, in the user's words:** *"A switched-in Pokémon is for all intents and purposes the active
Pokémon, therefore all effects that happen at the end of battle happen to it as well. So it can evolve, it shares
XP, EVs, everything. Just like it would work in Gen 1 / generically in Pokémon."*

**There is no special case for a switched-in creature.** It is not a second-class participant, it does not "wait
until its next clean win", and it is not excluded from any end-of-battle effect. Anything the starting lead would
receive, a creature that took the field receives on the same terms. This governs the forced faint-switch and the
voluntary SWITCH action (both shipped — see **In-Combat Switching** below) alike.

### Why this shipped wrong (kept — it is the reason the gate was tightened)
Neither rule came from Gen 1 or from any design doc. Both were written *by the plan*, then implemented faithfully,
and `requirements-review` returned **MET** because the code matched the plan. The plan even pre-argued the point
(*"i.e. **not** a deviation, and the participant-split Exp remains the documented deferral"*), which suppressed the
domain check instead of inviting it. Two specific traps to recognise again:
- **An implementation convenience written up as design.** The evolution gate existed only because one `levelBefore`
  local belonged to the creature that *started* the battle, so a switched-in finisher "couldn't be compared against
  it". That was a five-line fix, not a design position.
- **A rule that was right by coincidence.** "Finisher earns the XP" happened to match Gen 1 only because the
  outgoing lead had fainted and a fainted participant earns nothing anyway — so it was never tested against the
  real rule, and it would have silently diverged the moment voluntary switching lands with both creatures alive.

→ `requirements-review` now escalates by default and treats plan-asserted domain facts as claims to verify
(`.claude/agents/requirements-review.md`, "Escalate by default" + the recurring-discrepancy log).

### How it closed (2026-07-18 — Innate Party XP Share)
- [x] **Evolution now applies to any creature that levelled this battle**, switched-in or not. `BattleRunEvent`
  takes a **per-party pre-battle level snapshot** (`preLevel`, per member) instead of the single starting-lead
  `levelBefore` local, and a new `EvolutionOrder` helper evolves every creature that levelled — active, forced
  switch-in, or bench — active-first then roster order. The `ReferenceEquals(active, player)` gate is gone.
- [x] **XP / Stat-Exp is SUPERSEDED, not literally "Gen 1 participation".** The user's ruling asked for the Gen 1
  participant split (one pool divided among the creatures sent out); the design session instead chose a
  deliberate **roguelite deviation** — the **Innate Party XP Share** (`RunRules.BenchXpShare`, live `0.5` in the
  web run): the active creature is paid in full (unchanged), then every **living** bench member additionally
  earns `floor(activeAward × BenchXpShare)` XP + full Stat-Exp, running the same level-up + move-learn loop;
  fainted members earn nothing. This is wider and more generous than the literal participant split, and is kept
  out of `IBattleRules` in `RunRules`, alongside the existing XP-curve deviation (see `GENERATION_SEAMS.md`).
  **At the time this closed (2026-07-18), no live conflict** with the requirement above: voluntary switching
  wasn't implemented yet, and a forced switch always leaves the outgoing lead fainted (excluded from any share
  anyway), so the only "switched-in" case then was simply the active creature, paid in full, same as before this
  change. **Once In-Combat Switching shipped (2026-07-25),** a creature switched out mid-battle while still alive
  earned only the flat `BenchXpShare` — an intended divergence when decided, but the case it was decided *about*
  couldn't happen yet. **The user reversed it on 2026-07-26** now that it can: a participant must not be paid
  less than the creature that happened to finish the fight. **Resolved 2026-07-27** by the Gen 1 participation
  split — the award is divided evenly among the live creatures that took the field, and `BenchXpShare` now pays
  only members that never fought. Full record → *Participation XP* (and *Innate Party XP Share* for the share
  itself), below. *(The **Exp. Share / Exp. All item** — a held item that pays a non-participant — stays deferred;
  it's a separate feature from this innate, always-on party share.)*
- [x] The invariant is written into `docs/STATE_MODEL.md` (the party-wide end-of-battle effects section) as a
  documented fact, not a plan claim — future `requirements-review` runs can cite it directly.
- [x] **Residual sweep — CLOSED 2026-09-20: no stray starting-lead references.** Read-only audit (no code changed)
  of `BattleRunEvent`'s post-battle path, `Battle.cs`'s end-of-battle and switch paths, and the web layer's
  `battle.Player` reads (`GameSessionManager` `ActiveCreature` / `PartyMemberAt`). Findings: in `BattleRunEvent`
  the local `player` (the starting lead) is used **only pre-fight** (foe level scaling, entry status); everything
  post-battle reads `s.Player` / `active`. `Battle` restores Transform/Mimic as each creature leaves
  (`RestoreOutgoing`), captures carried status on a voluntary switch-out, and pays XP to the active creature, the
  participants, and the bench separately. Move-learning rides the per-member evolution loop; carried status reads
  `s.Player` (the finisher).

### Accepted limitation (user decision 2026-09-20) — XP multiplier is the finisher's, for everyone
`Battle.cs` (~line 255) computes the level-based XP multiplier (`RunRules.XpMultiplierForLevel`) from the
**finisher's** level (`PlayerCreature.Level` at win time) and applies it to the **whole XP pool**, so other
participants and the bench are paid on the finisher's multiplier rather than their own. For the bench this is by
design (documented as `floor(activeAward × BenchXpShare)`); for a participant switched out while the finisher is
far higher level it is less clearly deliberate. **The user chose to keep it as is** — an observation, not a defect,
and not open work. The current-state note lives in `STATE_MODEL.md` (party-wide end-of-battle effects section).

---

## Species selection respects each species' evolution-chain floor ✅ DONE (2026-09-18)

**The gap.** Wild/draft encounters could spawn an already-evolved species below the level it could ever
legitimately reach that form — e.g. a level-20 Charizard, when Charmeleon only becomes Charizard at level 36.
Surfaced from a live question ("should evolved Pokémon only ever be encountered at the level they could
actually reach that form?"), not a pre-existing `TODO.md` backlog item. `EncounterFactory.PickByBst`'s BST-band
target and `ScaleWildLevel`'s level roll are resolved from completely independent inputs (BST vs. player
level/depth), so nothing previously stopped them disagreeing this way.

**Fix.** New `EvolutionMinLevel.Compute(speciesId, edges, rules)` (`creaturegame/Evolution/EvolutionMinLevel.cs`)
walks `PokemonEvolution` back to each species' root (iteratively, with a visited-set cycle guard) and takes
the highest floor any edge along the chain imposes. The per-trigger interpretation is a seam, not hardcoded
here: it asks the injected `IEvolutionRules.MinLevelFor(edge)` for each edge's own floor.
`Gen1EvolutionRules.MinLevelFor` returns a `Level`-trigger edge's own threshold; a `Trade`-trigger edge's floor
at `TradeEvolutionLevel` (this roguelite's no-trading stand-in already treats trade evolutions as a level-37
floor, so encounters now honor the same rule); `0` for a `Stone`-trigger edge (a stone can be used at any level
in real Gen 1, so it adds no floor of its own). A base form (no incoming edge) floors at 0.

`EncounterFactory.FilterByMinLevelAsync` applies this **before** `PickByBst` runs — filtering the species pool
down to what's reachable at the rolled level, rather than bumping a picked species' level up afterward (which
would let one unlucky species pick spike an encounter's level past the depth curve). Wired into both
`CreateEnemyAsync` (wild/Elite/Boss) and `TryBuildDraftAsync` (the draft reorders to resolve `level` before the
species pick, so it can gate the pool). Boss-catch needs no change — it copies the defeated boss's own species
*and* level, so a mismatch is structurally impossible.

**Two fallback bugs found by `requirements-review` and fixed the same day (still 2026-09-18):** the initial
cut used one unconditional "fall back to the unfiltered pool if nothing survives" rule for every caller, which
turned out to reintroduce the exact bug it fixed in two spots — (1) `CreateEnemyAsync` ran the level filter
*before* `PickByBst`'s biome-theme filter, so its emptiness check could pass against the whole (off-theme) dex
even when the themed-and-eligible slice was empty, racing past `PickByBst`'s own "never break theme"
invariant; fixed by filtering to the biome first. (2) `TryBuildDraftAsync`'s fought-only pool resets near-empty
at every biome entry, so a post-Elite-catch draft roll landing below the catch's floor was a routine
occurrence, not an edge case — and since a draft pick becomes a **permanent party member**, falling back to
the unfiltered pool there would silently hand back the exact under-leveled species this feature exists to
prevent; fixed by passing `fallback: false` and declining the offer instead. See `ENCOUNTER_DESIGN.md` §3.8
for the full writeup of both.

**Scope note — this does not close the broader "Exeggcutor" gap.** A Stone-evolved species (e.g. Exeggcutor,
a Leaf Stone evolution) gets no floor by design, so a stone-evolved species can still surface far below where
the original games would place it. That remains open — see `TODO.md` → *Known Gaps* → "Wild/draft selection
has no evolution-stage or natural-minimum-level awareness."

**Seam fix (same day, `pr-review`).** The first cut of `EvolutionMinLevel.Compute` referenced
`Gen1EvolutionRules.TradeEvolutionLevel` directly instead of going through the generation seam — a Gen-2 run
would have kept Gen 1 trade semantics silently. Fixed by adding `IEvolutionRules.MinLevelFor(edge)` (Gen 1's
implementation carries the Level/Trade/Stone logic above); `Compute` now takes an `IEvolutionRules` and only
walks edges, never branching on trigger itself. Also converted the walk from recursion to an iterative loop
with a visited-set cycle guard (a self-edge/cycle in imported data would otherwise `StackOverflowException`
the host process, not fail cleanly).

**Tests.** Full fast suite green after the fix and its two follow-up passes (.NET 1564/1564, Vitest 259/259).
`EvolutionMinLevelTests` (13 cases) pins the min-level math against the spot-checked Gen 1 chains
(Weedle→Kakuna→Beedrill, Charmander→Charmeleon→Charizard, the four Trade lines, Vulpix→Ninetales,
Poliwag→Poliwhirl→Poliwrath, a malformed cyclic-edge case) and proves `Compute` actually consults the injected
`IEvolutionRules` rather than a hardcoded Gen 1 reference. `EncounterFactoryFilterByMinLevelTests` (new, 3
cases) pins the pure filter's two fallback behaviors DB-free. `EncounterFactoryMinLevelTests` asserts the pool
exclusion actually happens against the live DB: no `CreateEnemyAsync` result falls below its species' floor
across many seeds, with no biome and across all 18 Kanto biomes — though this is an empirical check against
today's roster, not a structural guarantee (see the accepted residual in `ENCOUNTER_DESIGN.md` §3.8).
`EncounterFactoryDraftTests` (extended) asserts a draft whose only fought species is below its floor at the
rolled level declines instead of offering it.

Design write-up: `ENCOUNTER_DESIGN.md` §3.8.

---

## In-Battle Item Party-Targeting — items other than Revive can target any living party member ✅ DONE (2026-09-18)

**The gap.** Real Gen 1 shows a full party-selection screen ("Use item on which POKÉMON?") for items that
act on **persistent per-Pokémon data** — Potion/Full Restore, the status cures, Ether/Elixir, and
Revive/Max Revive — letting the player target **any living party member** (Revive: any **fainted** one), not
only the one currently on the field. `HealingItemEffect`, `StatusCureItemEffect`, and `PpRestoreItemEffect`
hardcoded `ItemEffectContext.User` (the active creature); only `ReviveItemEffect` already worked this way.
`/plan` done 2026-09-18 — checked against `GENERATION_SEAMS.md` §5.0 and confirmed **gen-invariant** (§5.0.2
records the judgment), so this shipped as a pure engine/web/frontend fix, no seam member, no importer/DB
change.

**Scope correction mid-implementation (2026-09-18): BattleStatBoost is explicitly EXCLUDED.** The plan
originally locked in "all four categories, including BattleStatBoost" on the premise that an X-item used on
a benched member is Gen-1-legal but merely wasted (stat stages reset to 0 on that member's next switch-in),
so the fix should let the pick happen rather than special-case it out. That premise was implemented, then
caught as wrong by `requirements-review` *before* commit: Gen 1 stores stat stages (and the Focus Energy /
Mist volatiles) only for the currently active battler — there is no per-party-member slot for a stat stage at
all — so the real games never show the party-selection screen for X-items/Guard Spec/Dire Hit; they apply
immediately to whoever's on the field. Letting the player pick a bench target for these would have shipped a
mechanic the cartridge doesn't have, not closed a fidelity gap. The fix was reverted for this one category
before the commit that follows this archive entry — see `GENERATION_SEAMS.md` §5.0.2 for the corrected,
final judgment. **Lesson for future item-effect work:** "every non-Ball item" is not a safe generalization —
check whether the underlying data the item touches is per-Pokémon-persistent (party-targetable) or
battle-session-only (active-creature-only) before assuming a category follows the group.

**Shipped 2026-09-18 (final, corrected scope):**
1. **Engine (`Combat/ItemEffects.cs`, `ItemAction.cs`).** Added `ItemEffectContext.ResolvedTarget`, a shared
   target-resolution property that resolves `Party`/`TargetPartySlot` to a party member, falling back to
   `User`. `HealingItemEffect`, `StatusCureItemEffect`, `PpRestoreItemEffect` now all read `ctx.ResolvedTarget`
   instead of hardcoding `ctx.User`, each requiring the resolved target to be **alive**.
   `PpRestoreItemEffect`'s `TargetMoveSlot` indexes into the *resolved target's* own moveset (Ether on a
   benched member reads that member's own PP, not the active creature's). `ReviveItemEffect` was refactored
   onto the same `ResolvedTarget` property (unifying its previously-separate target-resolution logic) without
   changing its behavior — it still requires the resolved target to be **fainted**. `BattleBoostItemEffect`
   deliberately keeps reading `ctx.User` directly (never `ResolvedTarget`) — the one category with no
   party-target scope to close. `ItemAction.AnnounceTargetName` was replaced by reading
   `ctx.ResolvedTarget.Name` directly (dedup).
2. **Web.** No wiring change needed — `TargetPartySlot` was already threaded generically end-to-end from
   `ItemTurnChoice` through `Battle`/`ItemAction`/`BattleHub`/`SignalRInput`, built for Revive but never gated
   to it.
3. **Frontend (`battle/bag.ts`, `pages/BattleScreen.tsx`).** `needsPartyTarget(item)` now returns true for
   every category **except BattleStatBoost**; `partyTargetMode(item)` returns `'fainted' | 'living'` (Revive
   vs. everything else) for the categories that do need a pick. `ReviveTargetPicker` was generalized into
   `PartyTargetPicker`, parameterized by mode and disabling ineligible members. `BagMenu`'s `pick()` shows the
   party picker only when `needsPartyTarget` is true — an X-item still goes straight to `onUse(item.id, null,
   null)`, unchanged from before this feature. For Ether/Elixir (`needsMoveTarget`), picking a party member
   then shows the existing `PpTargetPicker` scoped to that member's own moveset — fetching it via
   `GET /api/game/{gameId}/player/{slot}` (reusing the CHECK POKEMON per-slot endpoint, `overviewSlotUrl`
   helper, 2026-09-16) when the picked member isn't the active creature.

**Tests:** `Unit/ItemEffectTests.cs` — bench-target + fainted-target-refusal cases for Healing/StatusCure/
PpRestore, plus one regression test (`XAttack_IgnoresAnyPartyTargetSlot_AlwaysBoostsTheActiveCreature`)
pinning that `BattleBoostItemEffect` ignores any supplied `TargetPartySlot` and always resolves `ctx.User`.
One new full-`Battle` integration case in `Integration/ItemActionBattleTests.cs`
(`UsingPotion_OnABenchMember_HealsThatMemberNotTheActiveOne`). `bag.test.ts` updated for the corrected
`needsPartyTarget`/`partyTargetMode` split (plus new coverage for `moveSourceForPartyPick`, see below). Full
suite green: 1544 .NET tests, 259 Vitest tests, clean `tsc --noEmit`, clean CSharpier.

**Manually verified in-browser:** bag → Potion → party picker appears listing the party → picking the (only,
full-HP) member correctly refuses ("It won't have any effect!"), and after taking damage, using it again
correctly heals and announces "Used POTION on BULBASAUR!". The bench-target case specifically was not
live-verified (would have required grinding to a second party member in a fresh run) — covered by the
engine/integration tests above instead.

**Design-doc updates:** `GENERATION_SEAMS.md` §5.0.2 records the corrected gen-invariance judgment (split by
category, X-items excluded); `ARCHITECTURE.md` §2.11 and `PRODUCT_SPEC.md` §5 describe the final shipped
state.

**Gate adjustments (`pr-review`, 2026-09-18, CHANGES-REQUESTED → both blockers fixed):**
1. **Missing `PartyUpdated` on the three new categories.** `ReviveItemEffect` alone emitted the roster-panel
   repaint after a bench-targeting use; Healing/StatusCure/PpRestore took the bench-targeting *capability*
   without inheriting that hook, so a bench heal/cure/PP-restore would have left the party strip stale until
   an unrelated later snapshot. Fixed by moving the emit out of `ReviveItemEffect.Apply` and into
   `ItemAction.ExecuteAsync` — `if (_party is { } party && !ReferenceEquals(ctx.ResolvedTarget, Source))` —
   so every category gets it uniformly off one hook, and the active-creature case (no snapshot needed) is a
   single shared guard rather than four per-effect judgment calls. `UsingRevive_RestoresAFaintedBenchMemberAndConsumes`
   was strengthened to assert the snapshot's HP *and* cleared status; `UsingPotion_OnABenchMember_...` gained
   the same HP assertion; a new `UsingPotion_OnTheActiveCreature_EmitsNoPartySnapshot` pins the negative case.
   Two now-redundant unit-level assertions in `ItemEffectTests.cs` (which drive the effect directly, bypassing
   `ItemAction`) were removed since the effect no longer owns this emit.
2. **Stale `TargetPartySlot` contract docs.** `IBattleInput.ItemTurnChoice`, `BattleHub.UseItem`, and
   `useBattleHub.useItem`'s doc comments still described the parameter as Revive-only after this feature
   broadened it; corrected on all three wire legs, plus a stale "self-targeting items" phrase in
   `GameSessionManager.ProjectBagView`'s doc comment.

Also addressed from the same review (non-blocking): an overstated `PartyTargetPicker` comment (eligibility is
alive/fainted only, not full precondition-awareness); a 4th copy of the X-item rationale in `bag.ts` trimmed
to a `GENERATION_SEAMS.md` §5.0.2 pointer; a `GENERATION_SEAMS.md` XP-tuning pointer corrected to name
*Reward Visibility & XP Pacing* (where the multiplier anchors actually live) alongside *Participation XP*; a
stale `ReviveTargetPicker` name in a `BattleScreen.css` comment; `ClearStatus`'s parameter renamed
`user`→`target`; and the `handlePartyPick` `!gameId` guard (unreachable in practice) now surfaces
`moveFetchError` instead of silently returning. The bundled, unrelated `GENERATION_SEAMS.md` prose-condensation
pass from earlier in the same session was reviewed and kept in this commit (`pr-review` verified no content
was lost — it survives in `STATE_MODEL.md` / `TODO_ARCHIVE.md`).

---

## CHECK POKEMON party-member picker ✅ COMPLETE (2026-09-16)

**The gap, raised 2026-09-12 by the user, scoped to Tier 3:** `CreatureOverview.tsx` fetched exactly one
endpoint, `GET /api/game/{gameId}/player`, with no slot/index parameter and no UI to choose a bench member — it
rendered whatever came back. That endpoint's backing call, `GameSessionManager.GetPlayerCreature` →
`ActiveCreature(battle.Party, battle.Player)`, was hardcoded to resolve **the active/lead creature only**; there
was no per-slot read path. The party roster was already wired for other surfaces (`GET /api/game/{gameId}/party`
+ `PartyUpdated`/`PartyStrip` return a lightweight per-member summary used by the party strip and the SWITCH
menu), but that summary wasn't enough for CHECK POKEMON's INFO/STATS/MOVES tabs, which need the full
`PlayerOverviewDto` (actual stats, DVs, Stat-Exp, XP, full move data) — until this feature, only ever built from
the active creature.

**Shipped 2026-09-16, both pieces of the gap:**
1. **Backend:** `GameSessionManager.PartyMemberAt` — a pure resolution rule mirroring the existing
   `ActiveCreature` pattern — plus a `GetPlayerCreature(gameId, slot)` overload and an internal test-only seam
   `ActivePartyFor(gameId)`. New endpoint `GET api/game/{gameId}/player/{slot}` (`GameController.GetPlayerSlot`)
   reads an arbitrary party slot, fainted/benched included, 404 on unknown game or out-of-range slot. The
   existing no-slot `/player` endpoint is untouched.
2. **Frontend:** `CreatureOverview.tsx` now takes a `party: PartyMember[]` prop, tracks a selected slot
   (default: the lead), fetches from the new slotted endpoint, and renders a picker row of `PartyCard`s (reusing
   the same shared component `SwitchMenu`/`LeadChoiceModal`/`SwitchInModal` already use — no disabled states,
   since fainted/benched members are exactly what this view is for) whenever there's more than one party member.
   `BattleScreen.tsx` passes `party={state.party}` through at the call site. Minor CSS addition in
   `CreatureOverview.css` for the picker container plus a Kanto Sage gen1-skin border-color patch consistent
   with the header's existing pattern.

**Tests:** `PartySlotResolutionTests.cs` (pure `PartyMemberAt` rule: valid slot, out-of-range,
pending-session-slot-0-only, a fainted member returned, lead-tracking across a switch), `PlayerSlotEndpointTests.cs`
(end-to-end `GameController.GetPlayerSlot` coverage against a genuine multi-member party wired into an active
battle — each slot returns its own member's sheet, a fainted bench member is still returned, 404 on out-of-range
slot, 404 on unknown game id, and that its slot ordering matches `GetParty`'s projection ordinal-for-ordinal), and
`overviewPicker.test.ts` (the frontend picker rules pulled into a pure helper — `pr-review` 2026-09-18 flagged the
backend integration tests as the only coverage of a feature whose whole reason to exist is client-side picking;
`defaultOverviewSlot`/`showOverviewPicker`/`overviewSlotUrl` now pin the default-slot fallback, the show/hide
gate, and the resume-safe URL fallback directly).

**Manually verified in-browser:** single-member CHECK POKEMON regression-verified against the new endpoint (the
picker correctly stays hidden with only one party member). Multi-member picker *rendering* itself was **not**
verified live in-browser (three attempts to reach a 2-member party via real gameplay were lost to RNG crits at
the boss fight) — that gap is narrowed to rendering only now that `overviewPicker.test.ts` pins the picker's
decision logic; a live multi-member playtest remains open, unblocking follow-up work if a rendering-level defect
ever surfaces there.

---

## Session Resume — refresh/reopen-safe `gameId` persistence ✅ COMPLETE (2026-09-14)

**The gap, raised 2026-09-12, scoped to Tier 3 (lightweight only) on 2026-09-12:** `BattleScreen` only ever read
`gameId` from react-router nav state (`location.state?.gameId`, set once by `StarterSelection`'s
`nav('/battle', {state:{...}})`) — a hard refresh, closed/reopened tab, or pasted/bookmarked `/battle` URL wiped
that state even though the server's reconnect infrastructure (`ARCHITECTURE.md` §2.7: 40s `ReconnectGrace` after
a dropped connection, per-event connection re-resolution, gold/party rehydrated on `onreconnected`) might still
have the run alive. The heavier `PlayerSave`/`save.db`-backed resume (survives a server restart/redeploy, not
just a client refresh) stays deferred to Tier 5, unaffected by this.

`/plan` done 2026-09-14 — gen-variable surface: none (pure web-session plumbing, no `IBattleRules`/`ITypeChart`/
`IStatCalculator` touched, no importer/DB change, no `save.db` need, matching the Settings Menu precedent for
"when a feature doesn't need persistence infra"). Shipped and manually verified in-browser 2026-09-14. All five
planned pieces landed, plus two additional real bugs found and fixed live during manual verification — not in
the original plan.

**A second gap found during the `/plan` itself, fixed as a prerequisite:** if a client attached with an unknown
or already-expired `gameId` (the realistic case for a stale/late resume attempt), `GameSessionManager
.AttachConnection` used to no-op — no active battle, no pending session, nothing thrown. The SignalR connection
itself still succeeded, so the client's `conn.start().then(...)` resolved and the UI sat on "Connecting…"
forever with no error, no timeout, no way out but a manual reload. A resume feature that can attempt a stale
`gameId` needed this fixed first, independent of the persistence work itself — see piece 4 below.

**Shipped — the five planned pieces:**
1. **Persist on run start.** `ClientApp/src/utils/activeGame.ts` (+ `activeGame.test.ts`, mirrors the existing
   `utils/settings.ts` `localStorage` pattern): `saveActiveGame({gameId, species, level, generation})` (stamps
   `savedAt`), `loadActiveGame()`, `clearActiveGame()`. Key: `creaturegame.activeGame`.
   `StarterSelection.confirm()` calls `saveActiveGame` right before its existing
   `nav('/battle', {state:{...}})` — same shape, so the persisted entry and the nav-state shape never drift
   apart.
2. **`BattleScreen` falls back when nav state is empty.** When `location.state` itself is absent (the direct
   refresh/reopen/bookmark case), all four fields (`gameId`/`species`/`level`/`generation`) are read from the
   persisted entry instead of just `gameId` — so the pre-first-server-event render (species sprite, HP estimate,
   generation theme) works, not just the SignalR reattach.
3. **Title Screen "Continue" affordance.** `TitleScreen` reads `loadActiveGame()` on mount; if an entry exists,
   renders a `▶ CONTINUE — {species.name} (Lv {level})` button that calls `nav('/battle', {state:
   loadActiveGame()})` — the *same* nav-state shape `StarterSelection` produces, so `BattleScreen` needs no
   "was this a Continue click" branch.
4. **Fix the silent-hang bug.** `GameSessionManager.AttachConnection` now returns `bool` (attached vs.
   unknown/expired `gameId`, both existing early-return paths). `BattleHub.OnConnectedAsync` throws
   `HubException` when it returns `false` — turns the infinite "Connecting…" hang into a normal, catchable
   connection failure.
5. **Failed-resume UX.** `useBattleHub.ts`'s guarded `bounceForFailedConnection` (both its `conn.start().catch(...)`
   and, per bug 7 below, `conn.onclose(...)`) calls `clearActiveGame()` and navigates to `/` with
   `state:{notice: "Couldn't connect to the run — it may have expired."}`; `TitleScreen` renders
   `location.state?.notice` if present. `clearActiveGame()` is also called when a run ends normally
   (`state.phase === 'ended'`) and when the player hits QUIT — an explicitly-quit or -finished run doesn't offer
   to "Continue" back into it.

**Two additional real bugs found and fixed during manual in-browser verification — not in the original plan:**
6. **Full-remount reconnect deadlock.** A hard refresh restarts the client's React state at `initialState`, and
   the state-establishing events (below) each fire exactly once, so a reconnect after a refresh reattached the
   transport but left the UI stuck on "Connecting…" forever (a real deadlock, verified live). Fixed by having
   `SignalRBattleEventEmitter` (web layer) cache the last such event in each of three lifetimes as it passes
   through, and exposing `ReplayLastKnownState()`, which `GameSessionManager.ReEstablishClient` calls from the
   reconnect branch. `ActiveBattle.Emitter` was retyped from `IBattleEventEmitter?` to the concrete
   `SignalRBattleEventEmitter?` (the only construction site) so the reconnect branch can call it.
7. **`HubException` fires too late to reject `conn.start()`.** A `HubException` thrown from `OnConnectedAsync`
   closes the connection *after* the transport handshake completes, so `conn.start()` in `useBattleHub.ts`
   **resolves** rather than rejects — the existing `.catch()` never fired, so the client still hung silently on
   a truly-expired resume attempt (verified live: waited out the 40s `ReconnectGrace`, confirmed the hang, then
   fixed it). Fixed by adding a `conn.onclose(...)` handler alongside the existing `.catch()`, both funneling
   through one guarded `bounceForFailedConnection` helper — guarded by a `torndown` flag so an intentional
   teardown (QUIT, battle end, unmount, React StrictMode's dev-only double-invoke) never bounces a player who
   already left on purpose. The StrictMode false-positive was also found and fixed live during this same pass.

**`pr-review` round (CHANGES-REQUESTED, both addressed before commit):**
- **The replay cache was incomplete.** Bug 6 above shipped covering only `BattleStarted`/`TurnStarted` — but
  `RegionMapRevealed` (once per run), `BiomeEntered`, and `BiomeNodePlanRevealed` (once per biome) are *also*
  state-establishing and were never replayed, so after any successful resume the Encounter Map overlay stayed
  empty and boss-trainer framing degraded to generic for the rest of the run. Extended the same cache to all
  five events, across three lifetimes: run-scoped (`RegionMapRevealed`, set once, never cleared), biome-scoped
  (`BiomeEntered`/`BiomeNodePlanRevealed`, replaced each new biome, *not* cleared by `BattleEnded`/`RunEnded` —
  the current biome persists across and after its battles), battle-scoped (unchanged from bug 6). Replay order:
  presentation echo → map → biome → node plan → battle → turn.
- **Design-rationale placement.** The session-model change (reject-on-unknown-`gameId`, the replay cache, the
  client's persisted-resume + bounce policy) had no design-doc entry — 8 code comments pointed at this archive
  section instead, which the repo's own rule (`DEV_STANDARDS.md` → Design Rationale Placement) treats as the
  same defect as no comment at all. Added the "Session resume corollary" to `ARCHITECTURE.md` §2.7 and trimmed
  all 8 comments to point at it.
- **Recommended fixes also applied:** (1) a real thread-safety bug — `ReplayLastKnownState` runs on the SignalR
  hub thread while `Emit` runs on the run's background task thread, both reading/writing the cache fields with
  no barrier, and the replay's own re-entry into `Emit`'s cache-update logic could wipe a concurrently-live
  event — fixed by splitting `Emit` into cache-update + a private `Send` (the actual dispatch), with
  `ReplayLastKnownState` calling `Send` directly (bypassing the cache-update entirely) and the cache fields
  marked `volatile`; (2) the reconnect branch's two-call sequence (echo + replay) had no dedicated test — pulled
  into `GameSessionManager.ReEstablishClient` and pinned against a primed emitter; (3) the original
  `AttachConnection` true-return test had a real race (its `NoDbEncounterFactory`-backed run task could fault
  and remove itself from the active set before the reconnect assertion ran) — fixed by switching it to the
  deterministic gated factory, now shared as `TestSupport/BlockedEncounterFactory.cs` (promoted from a duplicate
  inline in `GenerationProfileTests.cs`, pure dedup).

**Tests:** `SessionResumeTests.cs` (11 facts — `AttachConnection` bool-return coverage, the five-event
replay/cache-lifetime coverage, and the `ReEstablishClient` order pin). `RecordingHubContext`,
`NoDbEncounterFactory`, and `BlockedEncounterFactory` were extracted from `GenerationProfileTests.cs` into
`tests/creaturegame.Tests/TestSupport/` for reuse (pure dedup, no behavior change there). `activeGame.test.ts`
(round-trip save/load/clear; `loadActiveGame()` returns `null` on an empty/corrupt store).

**Manually verified in-browser (Puppeteer):** fresh run has no Continue button; hard refresh mid-battle
reattaches with full interactivity (enemy sprite/name/level/HP, player HP, move list with STAB/effectiveness, a
real attack resolves server-side); Continue button from Title Screen works within the grace window; after the
40s reconnect grace genuinely expires, Continue now cleanly bounces to Title with the "Couldn't connect to the
run — it may have expired." notice instead of hanging.

**Known, deliberately out-of-scope gap — not a defect in what shipped:** the replay cache only covers a
reconnect *during an active run/biome/battle*. A refresh while a between-node blocking prompt is open (route
choice, shop, reward-choice, recovery, acquisition, lead-choice, switch-in) is **not** covered — those events
aren't cached/replayed, so that case is unchanged from before this feature (still hangs on "Connecting…", no
worse than pre-existing, just not newly fixed by this pass). Tracked as a named follow-up in `TODO.md` →
*Known Gaps*.

---

## Creature Naming — nickname on acquisition (session-scoped) ✅ COMPLETE (2026-09-14, Stages A + B)

**The ask, in the user's words:** *"a feature for all pokemon acquisition paths where we can give the pokemon a
name (within the session context)."* Session-scoped is explicit — this is not asking for `save.db` persistence
(there is none yet; see `TODO.md` → **Game Loop & Progression**), just the ability to set a display name for the
run's lifetime, the way Gen 1 asks "Do you want to give a nickname to X?" whenever a Pokémon joins the party.
`/plan` finished 2026-09-13; Stage A shipped 2026-09-14; Stage B shipped 2026-09-14. Every acquisition path —
starter, themed draft, boss catch — now offers the nickname step; there is no further open work under this
feature.

**Current state at plan time, checked in code:** `Creature.Name` (`creaturegame/Creatures/Creature.cs`) was a
plain settable `string`, populated from the species name (uppercase) at creation (`EncounterFactory.BuildCreature`,
the single builder shared by the starter, the themed-draft supplier, and the boss-catch supplier — `new
Creature(species.Name.ToUpper())`) — no separate `Nickname` field, and `Name` is what every surface already
displays (nameplates, battle log, party strip). Confirmed no code anywhere looks up a creature by `Name` as an
identity key (no `.Name ==` / `Find`/`FirstOrDefault` matches in the engine; *2026-09-29 note: true of the engine,
but the web client did key on names — fixed by *Creature Identity — id-keyed events*, above*) — every internal reference is by
slot/reference/`SpeciesId`, so setting `Name` to an arbitrary player-chosen string at creation time doesn't
collide with anything downstream. Confirmed the wire already carried `Name` end-to-end with **zero schema change
needed**: `BattleStarted.PlayerName` and the acquisition events (`CreatureAcquired`, `PartyUpdated`'s
`PartyProjection.Snapshot`) all echo the live `Creature.Name` field, so setting it *before* the creature is
registered/deposited is sufficient — a presentation + wiring feature, not a data-model or event-schema change.

**Scope decisions (`/plan` pass):**
- **Optional, with species-name default** — matches Gen 1's Y/N decline behaviour exactly; a blank/whitespace
  nickname is not an error, it's "declined," and the creature keeps the name `BuildCreature` already gave it.
- **Max length 10, silently truncated (not rejected).** **Gen 1 source of truth:** Red/Blue's nickname entry
  caps at 10 characters (the in-game keyboard has no more slots). *(Gen 6+ later raised the cap to 12; noted as
  a theoretical future-generation difference, not implemented — kept as a plain constant for now, the same call
  already made for party size 6 and draft cadence in Encounter Logic Phase 4: run/UI-layer tuning, not a seam.
  `GENERATION_PROFILE.md`'s surface catalog, Tier 2, is the natural home if a later generation's own limit is
  ever modeled.)* An over-length input truncates rather than errors, matching this repo's existing
  fallback-not-reject convention (`GameController.ParseDifficulty`/`ParseGeneration`).
- **Gen-variable surface: none.** Pure presentation + one shared engine-side helper; no
  `IBattleRules`/`ITypeChart`/`IStatCalculator` touched.
- **Data vs runtime boundary:** a new shared helper in the **core** `creaturegame` lib (needed by both
  `creaturegame.Web`'s `GameController` and the core lib's `AcquisitionResolution`), plus wiring at the three
  acquisition touchpoints. Zero importer/DB change; session-scoped only — no `save.db`.

**Two gaps found asking the user to confirm the plan (2026-09-14), folded in before implementation:**
1. **Species name must stay visible in CHECK POKEMON once `Name` can be a nickname.** `PlayerOverviewDto` /
   `CreatureOverview.tsx` showed only `Creature.Name` — nothing else on the creature recorded the species' own
   display name, so nicknaming would silently make the species name unrecoverable on that screen.
2. **Evolution clobbered the display name unconditionally** (`Creature.Evolve`: `Name = newForm.Name.ToUpper()`,
   no condition) — a latent bug that only mattered once `Name` could hold a player nickname: pre-feature it was
   a no-op (a pre-nickname creature's `Name` already *is* its species name), but once nicknames shipped this
   would erase a nickname on the creature's very next level-up. Gen 1 preserves nicknames through evolution —
   fixed in the same change.
3. **The nickname entry is its own cancelable step, not just an inline field** — matching Gen 1's own "Do you
   want to give a nickname to X?" prompt, which can be back-cancelled without losing the Pokémon/undoing the
   accept.

**One shared fix underlies #1 and #2 — `Creature.SpeciesName`:** a new field holding the species' own display
name, independent of `Name` (which may now be a nickname). `Creature(string name)` sets **both** `Name` and
`SpeciesName` to the same value at construction — every existing caller/test is unaffected, since nothing
diverges the two until a nickname is applied. `Evolve(newForm)` became: `if (Name == SpeciesName) Name =
newForm.Name.ToUpper();` (only the *display* name is still the default — safe to advance it) **then**
`SpeciesName = newForm.Name.ToUpper();` (always advances) — so an un-nicknamed creature evolves exactly as
before, and a nicknamed one keeps its nickname across the evolve.

**Shared building blocks:**
- **`creaturegame/Creatures/NicknameRules.cs`** (core lib) — `public const int MaxLength = 10;` and
  `public static string Normalize(string? raw, string fallback)`: trims, falls back to `fallback` (the
  creature's existing species-derived `Name`) on null/blank/whitespace-only, else truncates to `MaxLength`.
  Pure function, directly unit-testable (`NicknameRulesTests`: blank/null/whitespace → fallback; exact-length
  kept; over-length truncated; surrounding whitespace trimmed before the length check).
- **`PlayerOverviewDto` gained `SpeciesName`** (from `c.SpeciesName`); `PlayerOverview.ts` mirrors it;
  `CreatureOverview.tsx`'s header shows it next to the nickname **only when it differs from `Name`** (an
  un-nicknamed creature's header is pixel-identical to pre-feature — `data.name === data.speciesName` there).
- **`components/modals/NicknameModal.tsx`** (shared by Stages A and B) — a text input (`maxLength=10`,
  mirroring `NicknameRules.MaxLength`; placeholder = the species default name) with **OK** and **CANCEL**
  buttons, plus Escape-to-cancel (`dismiss={{ onEscape }}` — this step only ever runs *after* the
  accept/confirm decision and *before* the network call, so it draws only state the client already has and
  leaving it costs nothing, same reasoning as the existing Settings modal). Cancel/Escape and OK-with-blank-text
  both resolve to "no nickname" (the caller applies `NicknameRules.Normalize` either way); a single callback,
  `onDone: (nickname: string | null) => void`.

**Stage A — Starter selection + shared groundwork ✅ DONE (2026-09-14):** `Creature.SpeciesName` + the
`EvolveTo` nickname-preservation fix, `NicknameRules` (core lib), `PlayerOverviewDto`/`PlayerOverview.ts`/
`CreatureOverview.tsx`'s species-name display, the shared `NicknameModal` component, and the starter path
itself. `StartGameRequest` gained `string? Nickname`. `GameController.Start` calls `setup.Player.Name =
NicknameRules.Normalize(req.Nickname, setup.Player.Name);` **before** `RegisterSession`, so
`BattleStarted.PlayerName` already reflects it with no event change. Frontend: `StarterSelection.tsx`'s CONFIRM
button opens `NicknameModal` (client-side only, no request yet) instead of POSTing immediately; `onDone` fires
the existing `confirm()` POST with `nickname: nickname?.trim() || undefined` added to the body. Covered by
`NicknameRulesTests`, two new `EvolveToTests` cases (nickname preserved / default still advances), two new
`PlayerOverviewDtoTests` cases (species name mirrors an un-nicknamed `Name`; reported separately from a
nicknamed one), and `GameControllerNicknameTests` (the real `Start` wiring line against the live DB) —
`.\test.ps1 -Dotnet -Web` green, no regressions. No Vitest component coverage added: this repo's Vitest suite is
pure-logic `.ts` tests only (no React Testing Library / jsdom is installed for `.tsx` component tests) —
verified instead live in-browser (Puppeteer): nickname entered → OK → battle nameplate and CHECK POKEMON both
show it; CHECK POKEMON also shows the species name alongside it; CANCEL discards the typed nickname and the run
still starts normally with the species-default name (not aborted).

**`requirements-review` (2026-09-14) found 3 discrepancies on Stage A, user-adjudicated:** (1) **fixed** —
`NicknameRules.Normalize` now uppercases every nickname (`NicknameRulesTests` extended); Gen 1's real
nickname-entry screen offered uppercase letters only (no lowercase keyboard until Gen 2), so a mixed-case
nickname was impossible in the actual games — `NicknameModal`'s input also previews this visually
(`text-transform: uppercase`, cosmetic only; `Normalize` is the real enforcement). (2) **fixed** — the plan's
own "Out of scope" note wrongly claimed the CHECK POKEMON species-name display "matches Gen 1"; corrected to
call it what it is, a modern QoL addition (Gen 1 has no screen where a nickname and species name appear
together at all). (3) **fixed** — feasible and cheap (this repo already has a live-DB
`EncounterFactory`/`GameSessionManager` test pattern, `SpeciesControllerTests`/`EncounterFactoryDraftTests`), so
added `GameControllerNicknameTests` rather than waiving: exercises the real `GameController.Start` wiring line
against the live `pokemon.db`, asserting a supplied nickname is applied (uppercased) and a null/blank/whitespace
one falls back to the species default. Verified as sound by the same review, no change needed: the
10-character cap, the blank-input decline behaviour, and the `Name == SpeciesName` evolution check (which
mirrors the real games' own "nickname it the same to freeze the name through evolution" mechanic) are all
Gen-1-faithful as designed.

**`pr-review` (2026-09-14) then found 1 stale-gate blocker + 1 real defect on Stage A, both fixed:** (1) the
format gate's PASS was stale (`GameControllerNicknameTests.cs` landed after it ran) — re-ran
`csharpier format .`, clean. (2) **the evolution announcement repeated a nickname instead of naming the
species** — `CreatureEvolved` carried only `ToName` (the creature's live display name, which the Stage A fix
now preserves as a nickname through evolution), so a nicknamed creature's "X evolved into Y!" log line read
"SPROUT evolved into SPROUT!" — reachable immediately since the *starter* can be nicknamed and evolve mid-run,
and it directly contradicted `PRODUCT_SPEC.md`'s new "a nickname survives evolution" claim. Fixed per the
user's framing ("show the evolved name once, but otherwise the game should use the nickname"): `CreatureEvolved`
gained a `ToSpeciesName` field (the evolved species' own name, sourced from the identity already computed
pre-evolution in `BattleRunEvent.TryEvolveAsync`); the one-time announcement (`ConsoleBattleEventEmitter`,
`timeline.ts`'s log line) now reads `ToSpeciesName`, while `ToName` keeps driving
`CREATURE_RENAMED`/identity retargeting (the live nickname) everywhere else, unchanged. New/updated coverage:
two `WebEventContractTests` cases (the field projects; a nicknamed case where `ToName`/`ToSpeciesName` diverge),
a `RunDirectorEvolutionTests` nicknamed-player case, and two `timeline.test.ts` cases (the existing un-nicknamed
case plus a new nicknamed one). **3 further RECOMMENDED cleanups also taken:** `STATE_MODEL.md`'s
permanent-fields row now lists both name fields; `StarterSelection.tsx`'s POST-body construction (including the
nickname-presence and seed-parsing rules) became a pure `utils/startGameRequest.ts` module with its own Vitest
coverage, closing the promised "Vitest coverage for `StarterSelection`'s request body" without needing a
component-test harness this repo doesn't have.

**Stage B — Themed draft / boss catch accept ✅ DONE (2026-09-14).** Shared plumbing — both channels reuse
`AcquisitionResolution`, so there is no separate Stage C; `ThemedDraft`/`BossCatch` share Stage B's plumbing
entirely (`AcquisitionResolution` is channel-agnostic already). Shipped exactly per the pre-written design:
- `AcquisitionDecision` (`creaturegame/Combat/IBattleInput.cs`) gained `Nickname` (+ `Add(nickname)`/
  `Replace(slot, nickname)` overloads).
- `AcquisitionResolution.OfferAndDepositAsync` applies `NicknameRules.Normalize(decision.Nickname, offered.Name)`
  before both the open-slot and full-party-swap deposit branches, before `party.Add`/`party.Replace` and before
  emitting `CreatureAcquired`/`PartyUpdated` — so both emitted events already carry the chosen name (no event
  schema change, same reasoning as Stage A).
- `BattleHub.RespondAcquisition` gained a third `string? nickname` param, forwarded into `AcquisitionDecision`;
  `SignalRInput.SetAcquisitionDecision`/`AcquisitionContext`/`ChooseAcquisitionAsync` unchanged internally (the
  decision object already flows through).
- Frontend: `AcquisitionModal.tsx` now opens the shared `NicknameModal` (from Stage A) after the ADD button or
  the swap-confirm YES button, before calling `onRespond(true, slot, nickname)` — the offer/swap/confirm-release
  phases stay `dismiss="blocking"` exactly as before (a real server await); only the new nickname phase is
  escapable, and escaping it still completes the accept (with no nickname), never re-opens the swap picker or
  declines the offer. `useBattleHub.ts`'s `respondAcquisition` forwards the nickname arg to the SignalR hub call.
- Tests added: `RunDirectorAcquisitionTests` gained 3 new cases (open-slot nickname applied, blank nickname
  keeps species default, full-party-swap nickname applied+truncated); `BattleScenario.cs`'s
  `ScriptedInput.AcceptsAcquisition`/`AcceptsAcquisitionReplacing` gained optional nickname params.
- **Also fixed while doing this (a real gap Stage A left behind, not scope creep):** Stage A shipped without
  updating `creaturegame.Web/ClientApp/e2e/helpers.ts` — the starter's CONFIRM click now opens a nickname modal
  that nothing in the E2E suite answered, so `startBattle()` (used by nearly every E2E spec) would have stalled
  on it once E2E actually ran against post-Stage-A code. Fixed by adding `answerNicknameIfPresent(page)` to
  `helpers.ts` and wiring it into both `startBattle()` (after CONFIRM) and `playCurrentRunUntil()`'s loop (after
  an ADD click, for the new Stage B nickname step too). Also updated `e2e/acquisition.spec.ts`'s existing "ADD
  deposits" test to clear the new nickname step, and added a new test asserting a typed nickname (not the
  species name) reaches the party chip.
- `.\test.ps1 -Dotnet -Web` green (1516 .NET + 242 Vitest + typecheck clean, including the `e2e/*.ts` files,
  which share the same tsconfig). CSharpier clean. **E2E itself was not run** (opt-in, user-only per repo
  policy) — the Stage B `helpers.ts` fix has not been confirmed against a live browser run; recommend an `.\e2e.ps1
  -Spec acquisition` pass (or the full suite) before treating it as fully verified, though the fix is a
  straightforward mechanical wiring match to the existing `.acquire-modal`/DECLINE handling pattern already in
  that file.

**Quirks the tests assert, both stages:** blank/whitespace/cancelled nickname on every path ⇒ species-default
name unchanged (the Gen 1 decline case); an over-length nickname is truncated to 10 chars, never
rejected/errored; a nickname set on the *starter* has no effect on a later draft/boss-catch offer's default
(each new creature still defaults to its own species name — nicknames never leak across acquisitions); the
full-party swap path honours the nickname exactly like the open-slot path (same `Normalize` call site, both
branches); a nicknamed creature keeps its nickname across `Evolve` while an un-nicknamed one still adopts the
new species name (the `Name == SpeciesName` branch, both directions); `CreatureOverview` shows the species name
only when it differs from the nickname.

**Out of scope (both stages):** any persistence beyond the session (no `save.db`), profanity/validation
filtering (no in-game text-entry keyboard is being modeled, and this is single-player with no shared/visible
naming), showing the species name anywhere besides CHECK POKEMON (nameplate/party strip/log stay
nickname-only — a **modern QoL choice**, not a Gen-1-parity claim: Gen 1 has no screen where a nickname and
species name appear together at all; that pairing is a later-generation, Gen 3+/6+ Summary-screen convention),
and renaming an already-acquired party member after the fact (this feature is nickname-**on-acquisition** only,
per the ask).

---

## Comment Condensation Pass — deep cut + extract to docs ✅ DONE (2026-09-13, all 6 batches)

**Raised by the user (2026-09-13):** the codebase's comments were mostly deliberate design-rationale prose
(a survey found genuine restate-the-obvious filler only in `PokeApiConnector` and a few frontend leaf files),
but since every comment here was written by this session with no external-API audience, the user's call was to
**deep-cut anyway — but pull anything genuinely useful into `docs/*.md` first**, so the code shrinks to
near-minimal and the docs carry the record. Full method (the 3-outcome rule: delete / migrate-then-cut / keep
minimally, plus the extraction-target table) is in the session's plan file; the short version is: before
condensing any comment, check whether the fact is already on a seam member's own XML doc (e.g.
`IBattleRules.FaintEndsTurnImmediately` — this codebase's own established "one canonical explanation, pointers
everywhere else" convention) or in `STATE_MODEL.md`/`GENERATION_SEAMS.md`/`ENCOUNTER_DESIGN.md`/
`DATA_IMPORT.md`/`TODO_ARCHIVE.md`; migrate first if not, then cut to a short pointer. Each batch is verified
(build + CSharpier + full `.NET` suite) and independently audited by a second agent for lost seam/trap content
and doc duplication/staleness before moving on — staged deliberately, one batch reviewed and approved before
the next (not a single giant sweep).

**Progress (all 6 batches shipped and committed):**
- **Batch 1 — `PokeApiConnector/`** (~20 files) ✅ DONE (2026-09-13). Extracted into `DATA_IMPORT.md`: new
  §4.6 Learnsets, §4.7 Evolutions (previously undocumented), the full `Gen1MoveEffects` special-move-effects
  catalog folded into §4.1, a missing Psywave entry, the `-- assets` CLI stage. Also caught and fixed stale doc
  claims found along the way (a "the corrections list is exactly one: Acid" line that no longer matched the
  ~14-entry `ApplyGen1Corrections` switch; a miscounted pipeline-step list; a missing item-sprite step/table
  row). One real miss from the first pass, caught by the user and fixed: two "this DB column is already
  multi-gen-ready" signposts (`PokemonImport`/`MoveImport`) were deleted with no replacement — restored as
  short pointers to this section, and a matching one added to `EvolutionImport` for consistency.
- **Batch 2 — core engine** (`Battle.cs`, `AttackAction.cs`, `DamageCalculator.cs`, `RunDirector.cs`,
  `RunEvents/BattleRunEvent.cs` + `LeadChoiceEvent.cs`; the four smaller `RunEvents/` files were already lean,
  left as-is) ✅ DONE (2026-09-13), independently audited. Almost entirely pointer-condensation, not
  fresh extraction: `STATE_MODEL.md` §2 and `GENERATION_SEAMS.md` already fully covered the participant-XP
  split, mutual-KO/`PlayerWon` semantics, and the `RunRules`-is-not-a-seam distinction. Two genuinely new,
  previously-undocumented sections added to `STATE_MODEL.md` §2: Haze's narrow field-by-field reset (vs. a full
  `BattleState` wipe) and why Mimic/Transform identity reverts before any reset, not just at battle end.
- **Batch 3 — `creaturegame.Web/Battle/`** (`EncounterFactory.cs`, `EnemyArchetype.cs`,
  `GameSessionManager.cs`, `RewardCalculator.cs`, `Hubs/BattleHub.cs`, `SignalRBattleEventEmitter.cs`) ✅ DONE
  (2026-09-13), independently audited. Mostly pointer-condensation onto `ENCOUNTER_DESIGN.md`,
  `GENERATION_PROFILE.md`, and `GAME_LOOP.md`/`ARCHITECTURE.md` (both already covered the reconnect/session-
  lifecycle and RNG-threading material in full, so `GameSessionManager`/`SignalRBattleEventEmitter`/`BattleHub`
  condensed to pointers with almost no fresh extraction there). One genuinely new section added:
  `ENCOUNTER_DESIGN.md` §5.1 "Reward roll mechanics" — the `RewardCalculator.cs` rarity-band/gold-formula/
  category-bias/Quick-Heal design that had no doc home before. `BattleHub.cs` got a structural condensation, not
  just pointer-cutting: one canonical class-level doc replaced ~12 near-identical "mirrors X — fire-and-forget…"
  method docs. Caught and fixed one stale doc claim along the way (`EncounterFactory.CreateEnemyAsync`'s XML doc
  said `depth` was the run's `battlesWon`; Phase 3c-2 replaced that proxy with biome-position `RunState.RunDepth`
  months ago and the doc never caught up). The independent audit caught two real misses from the first pass,
  both fixed: §5.1's gold-bag formula was transcribed missing a `/10` divisor (a 10× error — `base × level ×
  skew × 0.2 × rarityFactor`, not `× 2`); and `BattleHub.cs`'s new class-doc promised "exact fallback noted per
  method where it isn't the obvious first option" but `BuyShopItem`/`RespondAcquisition`/`ChooseLead`/
  `ChooseSwitch` had lost exactly those non-first-option fallback notes — restored.
- **Batch 4 — frontend** (`BattleScreen.tsx`, `useBattleHub.ts`, `battleReducer.ts`, `timeline.ts`,
  `BattleScene.ts`, the 9 modal components) ✅ DONE (2026-09-13), independently audited. **Not a uniform
  deep-cut like Batches 1-3** — `battleReducer.ts` and all 9 modals were reviewed and left unchanged, judged
  already appropriately minimal (short, non-duplicated, code-adjacent). Large stretches of `timeline.ts` and
  `BattleScreen.tsx` were deliberately left mostly intact too: this is where the frontend's real sequencing/UI
  trap-knowledge concentrates (blocking-modal semantics per event, queued-vs-immediate ordering, true-species
  tracking) with no pre-existing doc home, unlike the backend batches where `ENCOUNTER_DESIGN.md`/
  `GENERATION_PROFILE.md`/`GAME_LOOP.md` already covered most of it — cutting it for its own sake would have
  been a real loss, not a cleanup. What *did* condense: `ARCHITECTURE.md` §2.8-duplicate rationale (the
  queued-events pattern, stated once there already); the repeated "backend blocks server-side, timeline idles
  here" note restated near-verbatim across ~8 `expandEvent` switch-cases, now stated once canonically with
  per-case deviations (Shop's iterative non-hide) called out explicitly; and the same repeated-boilerplate
  pattern in `useBattleHub.ts`'s ~10 modal-answer callbacks (`dispatch(HIDE_X)` + hub invoke), condensed the
  same way `BattleHub.cs` was in Batch 3. New doc content: `SPRITE_PRESENTATION.md` §1.3 gained a "True-species
  tracking" subsection (the three tracked ids — `playerSpeciesId`/`playerTrueSpeciesId`/`initialPlayerSpeciesId`
  — and why Transform updates only the first while evolution/switch update both) and §1.6 gained a
  "Volume-routing gotcha" note (Phaser's `SoundManager` bypasses the master-volume slider unless scaled
  explicitly) — both previously undocumented. Caught one real bug along the way (not a doc-staleness fix this
  time): `BattleScreen.tsx`'s `NodeLadder` had the same explanatory comment written twice back-to-back, a
  leftover from a prior edit — deleted the duplicate. The independent audit caught two real misses, both fixed:
  `BattleScene.ts`'s listener-teardown comment lost the specific consequence it was warning about (a bridge
  listener firing on a destroyed scene throws and *freezes the battle queue* — distinct from, and cut alongside,
  the HMR-leak rationale that correctly survived) — restored as its own line; and `timeline.ts`'s
  `MoveReplacementRequired` case still carried the old verbatim "backend blocks / timeline idles here"
  restatement the rest of the file's cases had already been trimmed of once the canonical note went in —
  trimmed to match.
- **Batch 5 — mop-up** (`Evolution/`, `Items/`, `DB/` services, `Controllers/`, and the frontend leaves
  `moveMenu.ts`/`playerIdentity.ts`/`presentation.ts`/`movePower.ts`/`regionMap.ts`/`bag.ts`/`bossTrainer.ts`/
  `townMapLayout.ts`) ✅ DONE (2026-09-13). Lightest-touch batch yet — most of this code turned out to already
  be either a seam's own canonical doc (`Evolution/`'s XML docs *are* the source `GENERATION_SEAMS.md`'s
  one-line table row points at, not a duplicate of it — left untouched) or small pure-helper modules whose
  density is earned (`townMapLayout.ts`'s tuning constants carry dated user-feedback rationale
  `GENERATION_PROFILE.md` §7.4 explicitly leaves to this file, not to itself). Three genuine issues found and
  fixed: (1) **two stale doc claims** — `Item.cs` and `ItemService.cs` both still said "the bag / use-in-battle
  layer is not built yet," long since untrue (`Bag`, `ItemAction`, the `IItemEffect` registry all shipped);
  updated to point at the real registry. (2) **restate-the-obvious filler** — every method on `AttackService.cs`
  had a doc comment that added nothing beyond the method name (`UpsertAttackAsync`: "Adds a new attack to the
  database or updates it if it already exists by ID."); deleted. (3) **dead code, flagged not removed** —
  while touching `AttackService.cs`, found `GetRandomAttackAsync`/`GiveDefaultMoveAsync`/`GiveRandomMoveAsync`
  have zero callers anywhere in the repo, including tests (pre-date `LearnsetMoveSelector`-based move
  assignment) — left a one-line flag in the file rather than deleting, since this is a comment-only pass; a
  follow-up tech-debt item to actually remove them belongs in a real cleanup pass, not buried in this one.
  `presentation.ts` had two passages duplicating `GENERATION_PROFILE.md` §7.2/§5(a) near-verbatim (the
  two-path generation-reveal explanation, the type-asset-inventory rationale) — condensed to pointers.
  `GameController.Start`'s seed/profile comments condensed onto `ARCHITECTURE.md` §2.10. Full .NET suite +
  Vitest + tsc green throughout.
- **Batch 6 — tests** ✅ DONE (2026-09-13). Confirmed light as predicted: sampled the highest comment-
  density files in both suites (`WebEventContractTests.cs`, `GenerationProfileTests.cs`, and the outlier
  `TestAltProfile.cs` at ~52% comment lines) plus comment-density ratios across the whole tree (~11% both
  suites, unremarkable). Verdict: test comments are almost entirely per-test/per-probe rationale ("why this
  specific assertion, why this specific fake value") that is inherently test-local, not duplicated design prose
  — the same shape as a good test name, just longer. One real exception found and fixed: `TestAltProfile.cs`'s
  class-level `<remarks>` (the "why a falsification harness has to exist" narrative) substantially restated
  `GENERATION_PROFILE.md` §3, which documents the same methodology more completely (incl. the full
  slice-by-slice table) — condensed to a pointer; the per-member remarks (why *this* fake value, specifically)
  stayed, since those aren't in the doc. No other file warranted a change. **This closed the multi-batch
  Comment Condensation Pass across all 6 batches.**

Each batch stopped for review before the next; "continue" was given per-batch, not as blanket approval for the
whole list.

**Follow-on (2026-09-13, same day):** the pass surfaced a recurring question — where does *why*-rationale
belong when it's player-visible design intent, not an internal comment? That was formalized separately as a new
`docs/PRODUCT_SPEC.md` (current-state feature spec) plus a `DEV_STANDARDS.md`/`DEFINITION_OF_DONE.md` rule
(§G, "Design Rationale Placement"), with matching updates to the `pr-review` and `docs-cleanup` subagent
definitions, `AI_CONTEXT.md`, `CLAUDE.md`, and `ARCHITECTURE.md`. That follow-on is process/governance work,
not a player-visible feature — no `PRODUCT_SPEC.md` entry of its own.

**Commits:** Batches 1-2 in `30a1b77`; Batches 3-6 in `b615640`; the PRODUCT_SPEC.md/DoD follow-on in `7105b54`.

---

## End-of-turn residual (poison/burn/Leech Seed) fired even after a same-turn faint ✅ DONE (2026-09-13)

**Raised 2026-09-12** from this battle log (a Tier 1 item, one of two joint code-analysis questions flagged that
day):
```
VENOMOTH used POISON POWDER!
RATICATE was poisoned!
RATICATE is hurt by Poison!
RATICATE used QUICK ATTACK!
VENOMOTH took 17 damage!
RATICATE is hurt by Poison!
VENOMOTH fainted!
```
Two distinct questions were logged, unanswered at the time:
1. **Does poison tick on the turn it's applied?** — confirmed **correct as-is, not a bug**. Gen 1's own rule is
   that a status applied this turn already ticks at this turn's end-of-turn phase; no code change needed for
   this half.
2. **Does end-of-turn residual still fire for the survivor on the turn the opponent faints from a direct hit?**
   *(Framing note, 2026-09-20: "end-of-turn phase" here is the engine's model, not Gen 1's — Gen 1 ticks each
   creature right after its own action; see the closing note at the bottom of this section.)*
   — confirmed a **real bug**. `Battle.cs`'s turn loop ran `StatusResolver.ApplyEndOfTurnDamage` for both
   creatures, plus `ApplyLeechSeedDrain` both directions, **unconditionally** right after the action-execution
   loop, regardless of whether either side had already fainted that same turn from a direct hit. Per Smogon's
   RBY Mechanics Guide: *"If a Pokémon faints, the turn ends there and then. Therefore, any end-of-turn
   effects... are skipped."* Once either side faints during the turn's actions, the **entire** end-of-turn
   phase is skipped, not just the fainted creature's own residual — so in the reported log, Raticate's second
   poison tick should never have fired once Quick Attack had already dropped Venomoth to 0 HP that same turn.

**Fix.** Wrapped the end-of-turn residual block in `Battle.cs`'s turn loop (`ApplyEndOfTurnDamage` for both
sides + `ApplyLeechSeedDrain` both directions) in `if (PlayerCreature.IsAlive() && EnemyCreature.IsAlive())`.

**Test fallout.** `tests/creaturegame.Tests/Unit/PartyExpShareTests.cs`'s
`MutualKo_FaintedFinisherEarnsNothingAndIsExcludedFromTheDivisor` had built its "finisher faints on the winning
turn" scenario using end-of-turn Burn — no longer reachable after the fix (correctly, since Gen 1 doesn't allow
it). Switched the scenario to Recoil (a same-action effect, like Take Down/Double-Edge, that resolves inside the
move's own execution, before the end-of-turn phase), which still exercises the same code path.

**New regression test.** `Battle_EndOfTurnResidualSkipped_WhenOwnAttackFaintsTheOpponentThatTurn`
(`tests/creaturegame.Tests/Integration/BattleIntegrationTests.cs`). Verified by sabotage: temporarily reverted
the `IsAlive()` guard, confirmed the test failed, restored the fix, confirmed it passed. Full .NET suite green.

**The fix grew after `requirements-review` and `pr-review` (2026-09-13) — three follow-on changes, same root
rule:**

1. **A second real bug, found while reviewing the first fix: Hyper Beam's recharge flag ignored a KO.**
   `AttackAction.cs` set `Source.Battle.IsRecharging = true` whenever the move dealt any damage — including a
   hit that KO'd the target — contradicting the rule `docs/GEN_DIFFERENCES.md` already documented ("Hyper Beam
   does NOT require a recharge turn if it KOs the target") and the exact same "a faint ends things there and
   then" principle as the residual fix above. Reachable specifically through the forced-switch path:
   `EnemyCreature` is never reset mid-battle (only the player's active creature is, on a switch-in), so a stale
   `IsRecharging` flag set by a KO hit would carry over and wrongly skip the enemy's very next turn — against
   the newcomer, who took no part in the hit that supposedly earned the recharge. Fixed by additionally gating
   the flag-set on the target still being alive. **New regression test:**
   `BattleForcedSwitchTests.EnemyRechargeMoveThatFaintsTheLead_DoesNotAlsoSkipItsNextTurnAgainstTheSwitchIn`.
2. **Architecture fix (`pr-review` blocker): the rule is now a named seam member, not a bare conditional.**
   Both the residual guard in `Battle.cs` and the Hyper Beam recharge check in `AttackAction.cs` independently
   encoded "a faint ends the turn" as an inline check — duplicated generation-variable logic with no single
   source of truth. Extracted to `IBattleRules.FaintEndsTurnImmediately` (`Gen1BattleRules.Instance`: `true`;
   Gen 2 removed this rule, per `docs/GEN_DIFFERENCES.md`); both call sites now read the same member, and
   `DelegatingBattleRules` (test double) delegates it.
3. **Architecture fix (`pr-review` blocker): the guard had over-reached into the Disable-lock and
   binding-trap countdowns.** Those counters are *not* part of the faint-ends-turn rule — Gen 1 ticks them down
   every turn regardless of a mid-turn faint, unlike the residual-damage half, which the rule does skip. Split
   `StatusResolver.ApplyEndOfTurnDamage` into two methods: the new `StatusResolver.TickTurnCounters` (Disable +
   binding countdown only), called unconditionally every turn for both creatures, and the original
   `ApplyEndOfTurnDamage` (status damage only), which stays behind the `FaintEndsTurnImmediately` guard.
4. **Two more regression tests (`pr-review`'s recommended coverage).**
   `BattleForcedSwitchTests.ActiveFaints_SameTurnItPoisonsTheEnemy_SkipsTheEnemysOwnResidualThatTurn` covers the
   battle-**CONTINUES** branch (a forced switch-in) — the surviving enemy's own just-inflicted poison must also
   be skipped that turn, and the same assertion pins the Leech Seed sibling of the same guarded block. This
   closes the gap `pr-review` flagged where only the battle-**ENDS** branch (this entry's original regression
   test, above) had coverage.

**Docs.** `docs/GEN_DIFFERENCES.md` → "Status Quirks" now states the general faint-ends-turn rule, cross-
references the Hyper Beam corollary, and notes the Disable/binding-counter exception. `Battle.cs`'s `PlayerWon`
XML doc comment was also corrected (an advisory `pr-review` finding, not a code bug) — it used to describe a
direct-hit KO as finishable by the winner's own end-of-turn residual that same turn, which is no longer true
after this fix.

**One question deliberately left open, not fixed here** — "does Gen 1's faint-ends-the-turn rule also cover a faint
caused BY the residual phase itself, not just a direct hit?" (raised 2026-09-13 by `requirements-review`; the
second `ApplyEndOfTurnDamage` call still ran after the first faint). **ANSWERED 2026-09-20 — and the answer is
larger than the question.** Reading pret/pokered `engine/battle/core.asm` (`MainInBattleLoop`, lines 413-468)
shows Gen 1 has **no end-of-turn residual phase at all**: `HandlePoisonBurnLeechSeed` keys off `hWhoseTurn`, so
each creature takes its **own** poison/burn/Leech Seed tick **immediately after its own action** (A acts → A's own
tick → if A fainted, jump to A's faint handler and B never acts; else B acts → B's own tick → B's faint handler).
So a residual-caused double-faint is impossible in Gen 1, the faster creature's tick lands *before* the slower one
acts, and the slower creature doesn't act if the faster one dies to its own tick. The engine's two-actions-then-
both-ticks turn shape differs on all three counts; the 2026-09-13 fix above only covers a faint from a direct hit
(and is consistent with the real order — a direct-hit KO precedes the not-yet-run ticks). Now tracked as an open,
unplanned item in `TODO.md` → *Known Gaps* ("Gen 1 has no end-of-turn residual phase"); the rationale is in
`GEN_DIFFERENCES.md` → Status Quirks.

**Verified.** Full .NET suite green, including the three new regression tests added in the follow-on work.

---

## Town Map scatter tiles and town markers carried an opaque white background instead of the ground's grain/fill ✅ DONE (2026-09-12)

**Raised 2026-09-12 by the user, in two passes same day.** On the Town Map grid, the `.town-map-scatter` tiles
(trees, mushroom-like rock cluster, boulder, signpost — the vendored Kenney "Monochrome RPG" sprites,
`--ks-tm-tree-a/b/c`/`--ks-tm-rock`/`--ks-tm-boulder`/`--ks-tm-signpost` in `index.css`) sat on plain white,
while the surrounding `.town-map-cell` ground used the darker, spotted `--ks-fill` + `--ks-grain` texture — so
every scatter tile read as a white square with an icon on it, not blended into the island. The first pass fixed
the six scatter sprites and flagged the town-marker sprites (`--ks-tm-town-open/shut` — the town/door icons the
player clicks to enter a node) as an unchecked "presumably need checking too" follow-up; the user asked for that
follow-up same day, and it turned out to have the identical root cause and fix.

**Root cause, verified not assumed, and pinned down further than the initial report.** Decoding the
`--ks-tm-tree-a` base64 PNG showed it fully opaque (alpha 255 everywhere) with `(255,255,255)` white corner
pixels. Re-downloading the real Kenney "Monochrome RPG" source zip fresh from kenney.nl (per the
`feedback_verify_sprites_before_use` memory — not from memory/assumption) and diffing byte-for-byte confirmed
the six embedded scatter sprites (`--ks-tm-tree-a/b/c`, `--ks-tm-rock`, `--ks-tm-boulder`, `--ks-tm-signpost`)
are exact recolors of the documented tile picks (#14/#15/#16/#30/#105/#67 — see `GENERATION_PROFILE.md`
decision 12) — every non-white pixel matches exactly, so this was **not** a mis-picked tile. The actual cause:
`--ks-fill` used to be literal `#FFFFFF` and the sprites were recolor-exported against that (byte-exact at the
time). `--ks-fill` was later darkened to `#E8E4D6` (commit "Darken Kanto Sage box fill to fix HP-bar clash") but
the sprite PNGs were never re-baked, so they still carried the stale literal-white opaque pixels. The coastline
(`--ks-tm-coast-*`) sprites were already confirmed fine in earlier work (proper alpha transparency). The
follow-up pass re-ran the same byte-for-byte check against the town-marker sprites and confirmed
`--ks-tm-town-open` and `--ks-tm-town-shut` are exact recolors of tiles #110 (open door) and #109 (shuttered) —
matching `GENERATION_PROFILE.md`'s documented pick exactly — so this was the same issue, not a new root cause.

**Fix.** For each of the eight sprites (six scatter + two town markers), every pixel that was exactly
`(255,255,255,255)` was set to alpha 0 (transparent); every other pixel (the already-correctly-recolored ink/dim/
fog linework) was left byte-for-byte unchanged — letting the sprite's `background-image` show the cell's own
`--ks-fill`/`--ks-grain` through it, matching the coastline-trim approach (`background-size: contain` already in
place). Only file touched across both passes: `creaturegame.Web/ClientApp/src/index.css` (eight base64 data-URI
values swapped total — six then two — nothing else).

**Verified.** Both passes re-decoded the edited `index.css` and diffed every pixel of the fixed sprites against
the pre-fix versions — non-white pixels unchanged, white pixels now transparent, for all 16×16 pixels × 8
sprites total. The six-sprite pass was also verified live in-browser (Puppeteer, `.\dev.ps1` stack): started a
run, reached the route-choice Town Map, and confirmed every scatter prop (trees, rock clusters, boulder,
signposts) now blends into the grainy land texture with no white squares. The two-sprite town-marker follow-up
was **not** confirmed live in-browser — the Puppeteer MCP server had disconnected mid-session — so it was
verified instead via a composited before/after render (sprite drawn over the `--ks-fill` background color),
which showed the same white-square-to-blended-background pattern as the first pass; this is a real
methodological difference from the first half's live confirmation, not an equivalent check, and is recorded
here rather than glossed over. Full fast suite green after both passes (.NET 1494/1494, TypeScript clean,
Vitest 232/232).

---

## Route-choice bottom legend duplicates the map hover, with no click affordance ✅ DONE (2026-09-12)

**Raised and fixed same day (2026-09-12).** In `RouteChoiceMap` (`BattleScreen.tsx`), the map's per-town
hover/focus already drove a caption band (`.town-map-caption` inside `TownMapGrid`) showing the hovered biome's
name + status + type chips. Below the map, a separate static `.route-choice-legend` row listed the same info
(name + type chips) for all three offered biomes, but it was inert — not clickable, not focusable, just a
redundant echo.

**Fix.** Deleted the `.route-choice-legend` div block from `RouteChoiceMap` in
`creaturegame.Web/ClientApp/src/pages/BattleScreen.tsx` — the map hover caption is now the sole source of choice
info. Removed the now-dead CSS from `BattleScreen.css`: the `.route-choice-legend` /
`.route-choice-legend-item` / `.route-choice-legend-name` rule blocks, and trimmed the Kanto Sage
`[data-generation="gen1"]` ink-color override selector list down to just `.route-choice-modal .biome-title,
.route-choice-modal .biome-sub` (dropping the two legend selectors). Pure UI deletion — no wire/state/engine
change, no generation seam.

**Verified.** `tsc --noEmit` clean; full fast suite green (.NET 1494/1494, TypeScript clean, Vitest 232/232).

---

## Party strip shows a stale name after an on-field evolution ✅ DONE (2026-07-29)

**The defect (found 2026-07-28).** The party panel is fed **only** by `PartyUpdated` snapshots (plus the
connect-time `/party` hydrate). `TryEvolveAsync` in `BattleRunEvent.cs` renamed the creature and emitted
`CreatureEvolved`, but pushed no `PartyUpdated` afterward — so the roster row kept the pre-evolution species name
until some later event happened to resync it (a reward/acquisition/lead-change snapshot). The nameplate/HUD were
already correct (see *Evolution nameplate doesn't follow until the next battle starts* below, 2026-07-28) —
driven directly by `CreatureEvolved` client-side — so the inconsistency was strip-vs-nameplate, visible side by
side: same family as *Party strip shows a stale level for the on-field creature* (2026-07-27) but a different
trigger (evolution, not level-up) and a different field (name, not level).

**Fix.** `BattleRunEvent.cs`: `TryEvolveAsync` now returns `Task<bool>` (true only on an actual morph; false on
no-resolver / no-evolution / player cancel). The evolution loop accumulates `anyEvolved` across the party and
pushes **one** `PartyUpdated` snapshot after the loop, coalescing a multi-creature evolution batch into a single
repaint rather than one push per creature.

**Key detail worth recording.** The win's own level-up snapshot (emitted inside `Battle`) could **not** cover
this, because it fires **before** the evolution runs and therefore carries the pre-evolution name. Verified by
temporarily disabling the new emit: the last snapshot read "CHARMANDER" while the nameplate read "CHARMELEON" —
the exact reported defect.

**Test.** `RunDirectorEvolutionTests.Runner_OnFieldEvolution_PushesAPartySnapshotCarryingTheNewName` — asserts the
last `PartyUpdated` carries the new name/speciesId and is ordered after `CreatureEvolved`. Confirmed to fail
without the fix.

---

## Evolution nameplate doesn't follow until the next battle starts ✅ FIXED (2026-07-28)

**The defect (found 2026-07-26, while writing `evolution.spec.ts`).** `useBattleHub`'s side-split ref and the
reducer's `state.playerName` — the value `BattleScreen` renders in the nameplate and the `"What will X do?"`
action prompt — were retargeted on `BattleStarted`, `CreatureSwitchedIn`, and `LeadChanged`, but not on
`CreatureEvolved`. Between encounters the log read `CHARMANDER evolved into CHARMELEON!` while the nameplate
and prompt still said "What will CHARMANDER do?" under the new CHARMELEON sprite. Self-corrected at the next
`BattleStarted`, so cosmetic and transient, but a real, visible inconsistency — and the last unfixed leg of the
recurring **web event field-projection gap**: `BattleStarted`/`CreatureSwitchedIn` were already handled,
`LeadChanged` was fixed the same day in commit `b53f0ff`, and `CreatureEvolved` was the straggler.

**Fix landed in two passes (both needed — the first alone did not close the visible symptom):**
1. `battle/playerIdentity.ts` (new) — extracted the four-rule "which creature is the player" decision
   (`BattleStarted`/`CreatureSwitchedIn`/`LeadChanged`/`CreatureEvolved`) out of `useBattleHub.ts` into a pure
   `nextPlayerName` helper, and added the `CreatureEvolved` case for the **event side-split ref**
   (`playerNameRef`, used by `expandEvent` to attribute later moves/damage to the player vs. the enemy side).
   Guarded on the OLD name matching the current player — evolution is party-wide (`BattleRunEvent`'s
   `EvolutionOrder` offers it to every member that levelled) — so an unguarded retarget would have handed player
   identity, and therefore future move/damage attribution, to a bench creature. Covered by `playerIdentity.test.ts`
   (6 cases, including the bench-evolution guard). This closed a real, separate hazard, but left the visible HUD
   text (a different piece of state) still stale.
2. `timeline.ts` / `battleReducer.ts` — the visible symptom needed a second, separate fix: a new
   `CREATURE_RENAMED` action (carries both `fromName` and `toName`), dispatched in the `CreatureEvolved` timeline
   case **after** `anim()` so the nameplate flips together with the sprite morph rather than before it; the
   reducer's `CREATURE_RENAMED` case renames `state.playerName` only when `action.fromName === state.playerName`
   (same bench-evolution guard, keyed on the *old* name since that's what the HUD still holds at that point).
   Mirrors the existing `LEAD_CHANGED`/`SWITCHED_IN` reducer pattern — which is why `LeadChanged`/
   `CreatureSwitchedIn` never had this gap in the first place. Covered by two new `battleReducer.test.ts` cases
   (on-field rename / bench-evolution no-op) and an extended `timeline.test.ts` `CreatureEvolved` case asserting
   the dispatch carries both names and lands after the morph index.

**Verification:** full suite green — .NET 1430/1430, TypeScript clean, Vitest 187/187.

**Known still-open, deliberately not touched by this fix (see `TODO.md`):**
- `evolution.spec.ts` still reads the nameplate only after the run is playable again (i.e. after the *next*
  `BattleStarted`), so it would not catch a regression of this exact fix. Not extended here — E2E is user-only
  per the repo's agent rules, and an unverified assertion isn't worth adding blind.

**Closed the same family, one day later:** the **party strip** had the same staleness on a different,
engine-side leg — `TryEvolveAsync` in `BattleRunEvent.cs` emitted no `PartyUpdated` after an evolution, so the
roster row kept the pre-evolution name until some later snapshot happened to resync it. Same family as commit
`2880158` ("Party strip follows the on-field creature's level-up") but a separate leg that no client-only fix
could close. Fixed 2026-07-29 — see *Party strip shows a stale name after an on-field evolution* above.

---

## Mutual KO ends the run even with a live bench ✅ DONE (2026-07-28)

**The defect (found 2026-07-27 by `pr-review`).** When the active creature and the enemy fainted on the same
turn — Self-Destruct/Explosion, Struggle recoil, or end-of-turn Burn/Poison/Leech — the battle was a **win** (the
enemy-faint check runs first in `Battle.cs`), but `BattleRunEvent` read the post-battle `s.Player`, found it dead,
and **ended the run as a loss**. That contradicted the rule Encounter Logic Phase 4 Stage 3 established: *the run
ends only when the **whole party** is down*. A player with five healthy creatures on the bench lost the run
because their lead traded itself for the kill.

**Resolution (2026-07-28) — the fork settled.** The `/plan` fork was: (a) a mutual KO is the player's **win**,
banking the reward/XP and continuing with a surviving lead; (b) a draw/loss for the encounter but not the run
(no reward, run continues); (c) keep today's behaviour and make it intentional. **The user picked (a).**

**What shipped:**
- `creaturegame/Combat/Battle.cs` — a new `public bool PlayerWon` property, set in the enemy-faint branch, so a
  win is recorded independently of whether the finisher survived it. The end-of-battle `BattleEnded` winner name
  is now keyed on `PlayerWon` instead of `PlayerCreature.IsAlive()` (the old expression named the also-fainted
  enemy as the winner, telling the client the player LOST). The enemy-faint branch now also emits
  `CreatureFainted` for the player when it went down too — otherwise the client never played the player-side
  faint animation and its creature sat at an empty HP bar through the victory.
- `creaturegame/Combat/RunEvents/BattleRunEvent.cs` — the `if (!active.IsAlive()) return new BattleOutcome(false);`
  guard became `if (!active.IsAlive() && !(battle.PlayerWon && await PromoteSurvivorAsync(s, ctx, active)))`. The
  new `PromoteSurvivorAsync` **prompts** the player for the next lead, reusing the forced-switch prompt
  (`SwitchInOffered` + `IBattleInput.ChooseSwitchInAsync`) — "your active creature fainted, someone must take
  over" is exactly that prompt's situation, and its modal already disables fainted members. The result is a
  **lead reassignment, not a send-in**: it emits `LeadChanged` + `PartyUpdated` (no `CreatureSwitchedIn` — nobody
  takes the field). A stale/out-of-range/fainted pick is corrected to the first standing member. Runs *before*
  the reward/draft rolls, so those read a live lead. Returns `false` when the whole party is down, which still
  ends the run as a loss. Also: the post-battle `active.CarriedStatus = CaptureCarriedStatus(active)` is now
  skipped when the finisher fainted (previously inert only because every revive path happens to clear
  `CarriedStatus` — a "right by coincidence" dependency the mutual-KO path would otherwise have exposed).
- `creaturegame/Creatures/Party.cs` — `FirstLiveIndex()` and `CorrectSwitchInPick(int)`. Both prompts that pick a
  creature by index now share them (`Battle`'s mid-battle forced faint-switch and the run loop's promotion), so
  "never put a corpse on the field, and never strand the run on a bad pick" has one home instead of two verbatim
  copies that could drift. `Battle.FirstLiveMemberIndex` is now a one-liner over it (it only adds the null-party
  case, i.e. the legacy single-creature battle).
- **Client (`useBattleHub.ts` / `battleReducer.ts` / `timeline.ts`)** — a lead swap is the one way "who the player
  is" changes *without* anyone taking the field, so no `CreatureSwitchedIn` announces it, and `LeadChanged` only
  swapped the sprite and logged a line. Left as-is the promoted survivor rendered under the corpse's name at an
  empty HP bar for the whole post-battle stretch (reward modal, draft modal, and — for a Boss-node mutual KO — the
  Poké Center → biome-choice run), name-keyed `UPDATE_HP`/`CLEAR_STATUS` for the new lead were **dropped** (so a
  heal would log while the bar stayed at zero), and `Lv` never self-corrected, since no later event carries a
  level. Fixed by a new `LEAD_CHANGED` action that retargets the player HUD (filling level/HP/status from the
  roster it holds), a `PARTY_SET` re-sync from the lead row **guarded on the name already matching** so it can
  refresh but never *retarget*, and `playerNameRef` updating on `LeadChanged` so the side split follows. No new
  wire field: `PartyUpdated` already carries all five. **This also closes the same latent gap on the between-biome
  `LeadChoiceEvent` path**, where it was masked (a Poké Center heal precedes it and a `BattleStarted` follows).
  Found by `pr-review`, which correctly rejected the claim that no client change was needed.
- Tests: `RunDirectorForcedSwitchTests.MutualKo_WithALiveBenchMember_CountsTheWin_AndPromptsForTheNextLeadInsteadOfEndingTheRun`
  (which also pins the full win sequence and, via a capturing `RewardSupplier`, that the reward roll sees the
  **promoted survivor** — the promotion-before-reward ordering is load-bearing, because a 0-HP `PlayerCondition`
  maximises both the heal chance and its size in `RewardCalculator.TryRollHeal`),
  `…MutualKo_WithNoStandingBenchMember_EndsTheRun_AndNeverRaisesThePrompt` (the whole-party-down case: no prompt is
  raised, since a modal with nothing to pick would park an unanswerable blocking await),
  `…MutualKo_APickNamingTheFaintedFinisher_IsCorrectedToTheFirstStandingMember`; three `battleReducer.test.ts`
  cases for the HUD retarget / re-sync / never-retarget rules and a `timeline.test.ts` assertion for the new
  dispatch;
  `BattleForcedSwitchTests.DoubleFaint_WithALiveBenchMember_OffersNoSwitch_ButStillCountsAsTheWin` (renamed from
  `…AndKeepsTheLossSemantics`, winner pin flipped "Foe"→"Lead", plus an ordered `["Foe","Lead"]` `CreatureFainted`
  assertion); and `RunDirectorTests.Runner_DoubleFaintFromEndOfTurnPoison_EndsTheRun_ButStillCountsTheWin`
  (renamed from `…CountsAsLoss_NotAWin`) — a **lone** creature still ends the run, since there is nobody to
  promote, but its `BattlesWon` pin moved 0 → 1 with the win-tally decision below.

**Settled alongside it (user, 2026-07-28) — record as decided, not open:**
- A fainted finisher earns **zero** XP for the kill (excluded from the participation divisor) — confirmed as
  matching the Gen 1 quirk. Pre-existing behaviour from commit `d4acd05` (Participation XP), unchanged here.
- A mutual KO fires the **full** win sequence — the gold/item reward roll **and** the themed-draft/boss-catch
  acquisition offer — not XP alone.
- The next lead is a **player pick**, not a silent auto-promotion. The first implementation auto-promoted the first
  standing member in roster order (justified by Gen 1's overworld default-to-slot-order); `requirements-review`
  challenged it as a third, novel promotion mechanism that borrowed the vocabulary of an existing player-choice
  feature while removing the choice, and the user chose the prompt.
- A mutual KO that takes the **last** creature still **counts in the win tally** (`if (battle.PlayerWon)
  s.BattlesWon++`, above the run-over guard — deliberately not the old unconditional `++`, which would have
  credited ordinary losses). The run ends, but the win that ended it is not unmade. Raised during the gates and
  settled with the user; `pr-review` agreed it was worth changing.

**Superseded framing.** This closes the "masked in the shipped web run" caveat left in `TODO_ARCHIVE.md` →
*Participation XP*: that entry's `IsAlive()` guards were live for direct `Battle` callers and the endless chain
from 2026-07-27, but a mutual KO still discarded the correctly-computed XP by ending the run — now it doesn't,
whenever a bench member survives. Docs updated: `GAME_LOOP.md` (the forced-switch-on-faint row), `STATE_MODEL.md`
(the party-wide end-of-battle effects section).

---

## Party strip shows a stale level for the on-field creature ✅ DONE (2026-07-27)

**The defect (found by `pr-review` 2026-07-27, same day as Participation XP).** The party panel is fed **only**
by `PartyUpdated` snapshots (plus the connect-time `/party` hydrate), and `Battle` emitted that snapshot after a
win only when an **off-field** creature levelled. So when the *active* creature levels up and nobody else does,
its row in the party strip kept the old level until some later party-carrying event happened to refresh it. The
nameplate/HUD were correct — they're driven by `LeveledUp` directly — so the inconsistency was strip-vs-nameplate,
visible side by side. Pre-existing (it predates the participation split, which only hoisted the emit), cosmetic,
and self-corrected at the next snapshot.

**Fix.** At the post-win award site in `Battle.cs`, the `offFieldLevelled` flag was renamed `anyLevelled` and now
also folds in the **active** creature's own `RunLevelUpLoopAsync` result (previously only
`PayOtherParticipantsAsync` + `ShareExperienceWithBenchAsync` fed it). So a win where only the on-field creature
levels now also pushes a `PartyUpdated` snapshot, and the party strip no longer disagrees with the nameplate. The
comment at the emit site explains why the on-field creature needs the snapshot too (its nameplate/HUD follow
`LeveledUp` directly, its strip row does not).

Pinned by `PartyExpShareTests.ActiveCreatureLevellingAlone_StillPushesAPartySnapshot` (lead at level 5 that levels
off the win, high-level bench with `BenchXpShare = 0` so nothing off-field levels; asserts the only `LeveledUp`
events are the active's, and that the last `PartyUpdated` snapshot carries the lead's new level).

---

## Participation XP — a creature that fought earns a full share ✅ DONE (2026-07-27)

**Shipped as the Gen 1 participation split.** `Battle` now tracks a per-battle participant set (`_participants`,
written by the opening lead in `StartFightAsync` and by `BringInMember` — the shared tail of *both* the forced
faint-switch and the voluntary SWITCH, so one write covers both). On a win the award is divided evenly among the
**live** participants; a fainted participant earns nothing and is excluded from the divisor. New helpers
`LiveParticipants()` / `PayOtherParticipantsAsync()` sit beside the reworked `ShareExperienceWithBenchAsync()`,
which now skips participants and pays only never-deployed living members.

**The division itself is on the generation seam** — `IBattleRules.SplitXpAmongParticipants(award, liveCount)`,
implemented by `Gen1BattleRules` as `floor(award / liveCount)`. `Battle` only decides *who* participated (which is
gen-invariant); *whether and how* the award divides is generation-variable, so it belongs behind the seam. Added
after `requirements-review` raised the placement (user's call, 2026-07-27), rather than left as inline arithmetic.
Pinned by `ExperienceAndLevelingTests.Gen1XpFormula_DividesTheAwardAmongLiveParticipants`.

**The four forks, as settled in `/plan` (2026-07-27):**
1. **Even split among live participants** (Gen 1-faithful) — *not* a full award each. `fullAward / N`.
2. **The run XP curve is keyed once on the finisher's level**; the scaled award is then split, so every
   participant earns the identical number.
3. **The bench share formula is untouched** — still `floor(fullAward × BenchXpShare)`, off the full award.
4. **Surfacing:** `ExperienceGained` gained an `OnBench` flag. A switched-out participant's award is logged but
   does **not** move the on-field XP bar (`timeline.ts` gates `XP_GAIN` on it — the manual TS leg of the
   web-event field-projection gap). A never-deployed member's share was originally left silent until it leveled;
   fixed 2026-08-23 to also emit an attributed `OnBench: true` award — see `Innate Party XP Share`, below.

> **Superseded 2026-10-31** by *XP formula: generic integer pipeline* (top of this file): yields are now split before
> the formula, `SplitXpAmongParticipants` is gone, and the bench limitation below is retired. Record kept as written.
>
> ⚠️ **Known limitation, deliberately shipped as-is (user-decided 2026-07-27; retired 2026-10-31).** Decisions 1 + 3 take their
> figures from different bases, so a creature that **never took the field** can out-earn one that fought:
>
> | Difficulty | Participant (of a 100 award, 2 live participants) | Bench (never fought) |
> |:--|--:|--:|
> | Easy (0.75) | 50 | **75** ← bench earns more |
> | Normal (0.5) | 50 | **50** ← identical |
> | Hard (0.25) | 50 | 25 |
>
> Re-basing the bench share off the split share was proposed and **declined** — the bench formula stays as it is.
> Pinned by `PartyExpShareTests.BenchShareIsTakenOffTheFullAward_SoANonParticipantCanOutEarnAParticipant` so the
> inversion is a decision on the record, not a regression someone "fixes" by accident. **Do not re-file this as a
> bug.** If it is ever revisited, the fix is one line at the share site.

**Edge closed at the `pr-review` gate — the mutual KO.** The enemy-faint check runs *before* the player-faint
branch, so a finisher that dies on the same turn it wins (Self-Destruct/Explosion, Struggle recoil, or end-of-turn
Burn/Poison/Leech — all resolved earlier in the turn) reaches the award site **already fainted**. The first cut
re-admitted it via `LiveParticipants()`'s fallback insert and paid it at the award site unconditionally, so a
fainted creature was counted in the divisor and paid a share — contradicting this feature's own rule — and its
`ExperienceGained` went out with `OnBench: false`, filling the XP bar of a creature that had just fainted. Both
sites are now gated on `IsAlive()`: the fainted finisher earns nothing, the award goes undivided to whoever fought
and survived, and `liveParticipants` may legitimately be `0` (documented on the seam). **At the time this shipped
(2026-07-27), this was masked in the web run** — `BattleRunEvent` ended the run as a loss whenever the finisher
was dead, discarding the correctly-computed XP — live only for direct `Battle` callers and the endless chain.
**Un-masked 2026-07-28**: a mutual KO now counts as the player's win and promotes a surviving bench member instead
of ending the run, so this divisor logic is live in the shipped web run too — see `TODO_ARCHIVE.md` → *Mutual KO
ends the run even with a live bench*. Pinned by
`PartyExpShareTests.MutualKo_FaintedFinisherEarnsNothingAndIsExcludedFromTheDivisor`.

**Why participation is tracked on `Battle`, not `Creature.BattleState`** (the sketch below proposed the latter):
`ResetBattleState()` only ever reaches the *active* creature and the enemy (`StartFightAsync`) or an incoming
member (`BringInMember`) — a creature sitting on the bench is **never** reset, so a per-creature flag set in
battle 1 would still read true in battle 2 and silently pay a participant's share to a creature that never took
the field. A `Battle`-owned set is battle-scoped by construction (`BattleRunEvent` builds a fresh `Battle` per
encounter). Guarded by `PartyExpShareTests.ParticipationDoesNotLeakIntoTheNextBattle`.

**A wrong Gen-history comment was corrected on the way through.** `IBattleRules.CalculateXpAwarded`'s XML doc read
*"Gen 5+: additionally divides the gain by the number of participants"* — backwards. The participant divisor `s`
("the number of Pokémon that participated in the battle and have not fainted", Bulbapedia → *Experience*) is
present **from Gen 1**, holds through Gen 5, and was **removed in Gen 6**. That stale comment caused
`requirements-review` to report the whole feature as built on an inverted premise — i.e. it argued the even split
was a Gen 5+ mechanic and that "full award each" was the Gen-1-faithful reading. Verified against Bulbapedia and
corrected in `IBattleRules`, `GENERATION_SEAMS.md` (the gen-differences table) and here. **Don't restore the old
wording** — it will re-trigger the same false finding.

Docs updated: `STATE_MODEL.md` (the party-wide end-of-battle invariants — now a citable fact, not a plan claim),
`GENERATION_SEAMS.md` (the new seam row + the innate-share paragraph), and the `RunRules.BenchXpShare` doc comment.

<details><summary>Original write-up (raised 2026-07-26)</summary>

**The requirement, in the user's words:** *"a pokemon that was actively involved in a battle should receive equal
xp to any other active pokemon."*

This is the same principle as *Switched-in creature is the active creature* (above in this file), applied to the creature
that switched *out*: taking the field is what makes you a participant, and participants are not ranked by who
happened to be standing there when the enemy fainted.

**Today's behaviour (the defect).** `Battle.ShareExperienceWithBenchAsync(activeAward)` pays whoever is
`PlayerCreature` at battle end the **full** award (at the award site), and every *other* living member — including
one that fought most of the battle and was switched out — the flat `floor(activeAward × RunRules.BenchXpShare)`.
Participation is never recorded, so the engine currently cannot tell a creature that fought from one that sat on
the bench all battle. At the shipped web difficulties (`BenchXpShare` 0.75 / 0.5 / 0.25) a switched-out
participant loses 25–75% of its award purely for having been switched.

**Target behaviour.** Every creature that took the field during the battle earns a full participant share; a
creature that never entered keeps the innate bench share. Fainted members still earn nothing (Gen 1).

**⚠️ Open design question — needs `/plan` before implementation.** "Equal to any other active creature" has two
readings, and they move the numbers in opposite directions:
- **(a) Each participant gets the full award** (roguelite-generous, matches the wording most directly). Nobody is
  worse off than today; a 2-participant battle pays out more in total than a 1-participant one.
- **(b) The award is split evenly among participants** (Gen 1-faithful — the cartridge divides XP between every
  Pokémon that was sent out). Equal, but it *reduces* what the finisher earns today, so it's a nerf to the
  current single-creature run and interacts with the level-aware XP curve + trainer bonus.

Given the repo's "Gen 1 accuracy before extending" principle vs. the fact that the innate party share is already
a deliberate roguelite divergence (wider and more generous than the literal participant split), this is a genuine
fork the user should settle in `/plan`. **Do not pick one while implementing.**

**Implementation sketch (once the fork is settled).**
- **Participation flag.** A transient per-battle `bool` on `Creature.BattleState` (see `STATE_MODEL.md` — it is
  battle-scoped state, cleared with the rest), set wherever a creature takes the field: the battle-start lead and
  `Battle.BringInMember` (the shared tail of *both* switch paths, so forced and voluntary are covered by one
  write). Must survive being switched out — it records "fought", not "is out".
- **Award site.** `ShareExperienceWithBenchAsync` splits its loop three ways instead of two: participants (full
  or split share per the fork), living non-participants (`BenchXpShare`), fainted (nothing). The active creature
  is still paid at the award site — keep the "paid once" invariant explicit, it is the easy double-pay bug here.
- **Stat-Exp.** Already granted in full to every living member and deliberately not fractionalised — leave it be;
  this change is about the XP award only.
- **Seam check.** Lives in `RunRules`, not `IBattleRules` — participation-vs-bench payout is roguelite tuning, not
  a generation-variable rule. Run the `GENERATION_SEAMS.md` §5.0 checklist as part of the work.
- **Tests.** A switched-out participant earns the same as the finisher; a never-deployed bench member still earns
  only the bench share; a fainted participant earns nothing; the finisher isn't paid twice. `RunRules` with
  `BenchXpShare = 0` still pays participants (the flag, not the share, gates it).

</details>

---

## Other between-encounter modal E2Es ✅ DONE (2026-07-26)

Closed the last E2E gap in *Browser-Based UI Testing* (`TODO.md`): the between-encounter blocking modals other
than the reward-choice (already covered by `reward-drop.spec.ts`) had no Playwright coverage. Four new specs,
each asserting **both** answers and that the run flows on either way (every one of these parks a server-side
await, so a stuck prompt strands the run):

- `poke-center.spec.ts` (Heal / Skip) — the most expensive reach in the suite (a whole biome, 4–6 nodes ending
  in the Boss, has to be won). Lead is **MEWTWO @ L50**, not for flavour: enemy strength is self-referential
  (`EncounterFactory.ScaleTargetBst = playerBst + depth×10`), so raising the starting *level* buys nothing — the
  foe re-scales to match. Raising the starting *BST* does, because the scaling saturates: at 680 the target runs
  off the top of the Gen 1 roster and `PickByBst` can only return the closest (weaker) species it has. A
  CHARIZARD @ L40 died on node 4 of 6 to a GYARADOS in a water-themed biome — needing ~5 wins in a row turns a
  per-battle coin flip into a ~3% reach.
- `move-replacement.spec.ts` (forget / decline, incl. the two-step confirm) — `learnset.spec.ts` had recorded
  this modal as "not reliably reachable without the seed"; the seed plumbing closes it. Lead is **VICTREEBEL
  @ L12**: one of only four Gen 1 species whose *fifth* level-up move lands below level 16 (four moves at level
  1, a fifth at 13), so starting at 12 puts the prompt one level-up away, and its 490 BST means wins pay well.
- `evolution.spec.ts` (Allow / Cancel — Gen 1 B-cancel) — lead is **CHARMANDER @ L15** (evolves at 16). Two
  rejected leads made the selection rule explicit, and both plausible heuristics are wrong on their own:
  **CATERPIE @ L5** (evolves at 7 — with WEEDLE the earliest in Gen 1) has 21 max HP and died on the biome's
  Elite before the seventh level every run, so *"fewest levels to climb"* fails; **DRAGONAIR @ L54** (BST 350,
  the sturdiest level-up evolver in the game) then won four battles and **gained no level at all** —
  `Run over — 4 wins, reached level 54` — so *"highest BST"*, the lever `poke-center.spec.ts` correctly uses
  for a whole-biome reach, fails too. XP required per level grows cubically with level while XP earned grows
  only linearly with the (level-matched) enemy, so a high-level lead effectively never levels, and no level-up
  means no evolution check. **A level-up-gated reach must be low-level to cross at all** — the same reason
  `move-replacement.spec.ts` sits at L12.
  The two answers run as two tests with **disjoint seed lists** (1–10 / 11–20). Merging them into one run was
  tried first, because Gen 1's B-cancel re-offers at the next level-up and that would have made the re-offer
  itself assertable; it is not reachable in practice, needing two level-ups in one run with the second taken
  while carrying the form you just declined to upgrade. Across 24 seeded runs (12 CHARMANDER, 12 DRAGONAIR) not
  one got there — the cancelled run kept dying to the biome Boss that came next, which is the cost of
  cancelling working as designed, not a defect. Re-offer stays covered at the .NET layer.
- `acquisition.spec.ts` (ADD / DECLINE on the themed draft) — the offer both switch specs were already clicking
  through blind to grow the party past one, now asserted directly: ADD deposits into the party (the party strip
  appears, which only renders above one member); DECLINE is a sequencing no-op that leaves the party alone and
  the run flowing.

**Shared driver:** the new `walkSeedsUntil` helper (`e2e/helpers.ts`) — walks a list of seeds (default
`[1..8]`), replaying `startBattle` + clearing every between-node modal (draft/lead-choice/shop/reward) until a
caller-supplied `reached(page)` predicate holds, an accompanying `isShowing(locator)` probe, and a
`chooseBestMove` helper (picks the highest `power × type-effectiveness × STAB` move off the menu's own cues,
`.move-pow`/`.move-eff`/`.move-stab`) — needed because these reaches are several battles deep and a
first-available-move autoplayer (fine for a single-turn spec) reliably loses the run before the state under
test exists. Extracted from the two copy-pasted seed-walk loops already in `forced-switch.spec.ts` /
`voluntary-switch.spec.ts`, both reworked onto the shared driver in the same change. The loop body is also
exported on its own as **`playCurrentRunUntil`** (same driver, no restart) so a spec can carry on with the run
it already reached instead of paying for a second walk, and the draft answer is a policy —
**`drafts: 'accept' | 'decline' | 'leave'`** — because the three cases are genuinely different: `accept` is the
only way a party grows past one, `leave` is for the spec whose target *is* that modal, and `decline` keeps the
run flowing while holding the party at one, which matters because *every* creature that levels is eligible for
the level-up prompts — a drafted second creature can raise the very modal a spec is waiting on and fail its
identity assertions.

**A prompt raised by a level-up is answered on a *win*, so what follows it is the intermission — not another
turn.** `move-replacement.spec.ts` first asserted that FIGHT re-enables straight after the answer and failed
against a completely healthy run: the reward-choice modal was up and FIGHT was correctly `action-btn--waiting`.
The right claim is that the between-encounter flow clears and the next battle becomes playable. (The same shape
is why that spec now reads the moveset back through CHECK POKEMON a whole encounter later — it asserts the
moveset *persisted*, not merely that the modal rendered.) One more DOM fact the first cut got wrong: a party
chip carries its species name only in the sprite's `alt` and its own `title` — visibly it is a sprite, a level
and a LEAD tag, so asserting on its rendered text reads back `"Lv31LEADLv21"`. See below (**In-Combat
Switching** → 2026-07-26 addendum) for what `voluntary-switch.spec.ts` itself absorbed.

**Note on `level` defaults:** `walkSeedsUntil` defaults to **level 30**, not the starter minimum — a level-5
lone starter frequently wipes before the draft cadence comes round (an Elite's VAPOREON ended every one of
eight seeded runs standalone at level 5), burning the whole seed list on runs that never reach the state under
test. Specs that need the lead to *faint* (`forced-switch.spec.ts`) pass `level: 5` explicitly.

---

## In-Combat Switching — voluntary in-battle party switching ✅ COMPLETE (2026-07-25)

Confirmed a core feature by the user (2026-07-13) — a first-class "SWITCH" turn action so the player can swap the
active creature **mid-battle**, like the mainline games. Distinct from — and much larger than — Phase 4's lead
management: Stage 1d only picks the lead **between biomes** (no engine change); Stage 3 only handles a **forced**
switch when the lead faints. This feature is the **voluntary, any-turn** switch: choose SWITCH instead of
FIGHT/BAG, pick a benched creature, and it comes in at the cost of your turn. `/plan` done 2026-07-24.

**The actual hard part, found during `/plan` (not in the original scope note).** `AttackAction.Target` is a
`Creature` reference captured **at construction time**, and `Battle.StartFightAsync` builds the enemy's
`AttackAction` (`Target = PlayerCreature`) immediately after building the player's action — **before** the turn
queue is sorted or executed. If the player's action this turn is a switch and it (correctly) resolves at higher
priority than the enemy's move, `Battle.PlayerCreature` gets reassigned to the incoming creature, but the
already-built `enemyAction.Target` still points at the **old, benched** creature object — the enemy would hit the
Pokémon that just left the field, not the one that just came in. Nothing in the pre-existing test suite caught
this because forced-switch (Stage 3) only reassigns `PlayerCreature` *after* both of a turn's actions have already
executed, never mid-turn. **Fix:** the enemy-side target now resolves live off `Battle`'s current `PlayerCreature`
rather than a value snapshotted at construction, via an `internal Retarget(Creature)` `Battle` calls on any
still-queued action right after a switch executes. This was the one piece that was genuinely a central
`Battle`/`AttackAction` turn-resolution change; everything else was wiring a fourth `TurnChoice` through a pattern
already shipped three times (Acquisition, LeadChoice, forced SwitchIn).

**Design (as built):**
- **Engine.** `SwitchTurnChoice(int PartyIndex) : TurnChoice` (sibling of `MoveTurnChoice`/`ItemTurnChoice`).
  `SwitchAction : IBattleAction` at `SwitchPriority = 7`, above `ItemAction.ItemPriority` (6) — Gen 1 switching
  resolves before even an item use, so it always beats the enemy's move regardless of speed. Execution: restore
  any Mimic/Transform on the outgoing creature, `party.SetLead(index)`, reassign `Battle.PlayerCreature`,
  `ResetBattleState()`, re-apply the incoming creature's own `CarriedStatus` — this is `TrySwitchInAsync`'s
  existing body, extracted so the forced and voluntary paths share one implementation (`RestoreOutgoing` +
  `BringInMember`). Plus the retarget fix above. `BuildPlayerActionAsync` gained a third branch for
  `SwitchTurnChoice` alongside FIGHT/ITEM.
- **Trap gate.** A creature with `Battle.BindingTurnsRemaining > 0` cannot execute a `SwitchAction` (`Battle.CanSwitchTo`) —
  that's the entire point of Wrap/Bind/Clamp/Fire Spin. This is **not** the same gate as `StatusResolver.CanAct`:
  sleep, paralysis, confusion, and flinch do **not** block switching in Gen 1, only trapping does.
  **Corrected pin during `/plan`:** an earlier draft said this belonged on `IBattleRules` — wrong; "trapped ⇒
  can't switch" is invariant across every generation, and `BindingTurnsRemaining` is an ordinary counter check,
  same class as `ItemAction.ItemPriority` being judged gen-invariant in `GENERATION_SEAMS.md §5.0.2`. No new seam
  member.
- **Struggle vs. true lock-in — two different rules, don't conflate them (a correction made during `/plan`):**
  - **Struggle (all moves out of PP)** does **not** block BAG or SWITCH in Gen 1 — the full menu still shows;
    only *choosing* FIGHT with nothing selectable resolves to Struggle. This uncovered a **pre-existing bug**:
    `BuildPlayerActionAsync` used to return Struggle unconditionally without ever consulting
    `ChooseTurnActionAsync` when `!CanSelectAnyMove`, so BAG was already silently unreachable out-of-PP. Fixed as
    part of this work: the turn choice is still offered; only FIGHT with no valid move auto-resolves to Struggle.
  - **True lock-in** (Rampage/Thrash/Petal Dance, Bide, a two-turn charge, and the Gen-1-specific quirk where the
    Wrap/Bind/Clamp/Fire Spin *user* is also forced to keep repeating it) blocks everything, no menu at all — this
    was already correct as shipped (`LockInMechanics.ForcedMove` bypasses `ChooseTurnActionAsync` entirely) and
    needed no change; SWITCH is bypassed for free by the same early return.
- **Gen 1 fidelity (DoR #4):** switching resets stat stages and volatile conditions (confusion, Leech Seed,
  Disable, substitute, two-turn/charge lock, …) but **keeps major status** on the creature (reuses Stage 3's
  `ResetBattleState()`/`CarriedStatus` machinery, zero new surface). No hazards, no abilities, no Pursuit, no
  Baton Pass — all post-Gen-1, out of scope by construction.
- **Events + wire.** No new `IBattleInput` method needed (unlike forced SwitchIn) — this rides the *existing*
  `ChooseTurnActionAsync`/`TurnRequest` seam already carrying `MoveRequest`/`ItemRequest`: a `SwitchRequest(int
  Index)` case, a `ChooseSwitch(int)` hub method completing the same `_turnTcs`, mapped to `SwitchTurnChoice`.
  `CreatureSwitchedIn`/`PartyUpdated` (already existing from Stage 3) are reused as-is; no new `CreatureSwitchedOut`
  event was needed.
- **Frontend.** A fourth `ActionMenu` button (SWITCH) opening a **dismissable** party picker (reusing
  `PartyCard`/`SwitchInModal`'s grid, unlike the forced modal's `dismiss="blocking"`) — Back returns to the menu
  with no turn spent; the *active* member is greyed out in addition to fainted ones. A single `CanSwitch` boolean
  is projected onto `TurnStarted` (same precedent as `DisabledMove` on `MoveInfo`) so the client can grey out
  SWITCH proactively, backed by a server-side no-op as defense in depth. **One field, not two** — the trapped
  case folds into `CanSwitch` via `CanSwitchTo`'s `BindingTurnsRemaining` check, so no separate `IsTrapped` signal
  shipped. The cost is that the client can't tell *why* SWITCH is greyed (no bench / trapped / locked-in all
  collapse to one disabled button); split the field if that distinction is ever wanted in the UI copy.
- **Malformed/stale switch pick.** Unlike the forced switch (which must send someone in), a voluntary switch has
  a safe fallback: an invalid index (fainted / out-of-range / the already-active slot) is treated as if FIGHT had
  been chosen with the default move, rather than stranding the turn.
- **Enemy AI switching** stays a later refinement — shipped player-only, per the original scope note.

**Gen-variable surface (DoR #3): none.** Switch-first turn order is gen-invariant (inline constant, same precedent
as `ItemAction.ItemPriority`); the reset-volatiles-keep-status rule reuses Stage 3's existing mechanism;
trapping-blocks-switch is ordinary engine logic. Zero new `IBattleRules`/`ITypeChart`/`IStatCalculator` members;
zero importer/DB change.

**Staged build (each increment shipped and greenlit separately, decided 2026-07-24):**

1. **Stage A — the engine core, DONE (2026-07-24, Opus).** Shipped: the **retarget fix** (`AttackAction.Target` is
   reassignable via an `internal Retarget`; after a voluntary switch resolves, `Battle` repoints the enemy's
   still-queued action onto the creature that came in — proven by a slower-enemy and a +1-priority-enemy test);
   `SwitchAction : IBattleAction` at `SwitchPriority = 7`; the trap gate (`Battle.CanSwitchTo`); and the
   Struggle-menu fix (`BuildPlayerActionAsync` now consults the whole-turn menu even out of PP, so BAG/SWITCH stay
   reachable and only *choosing FIGHT* with nothing selectable resolves to Struggle). New `SwitchTurnChoice` +
   `StruggleTurnChoice` turn choices; the default `IBattleInput.ChooseTurnActionAsync` returns `StruggleTurnChoice`
   out of PP instead of throwing. The forced (Stage 3) and voluntary switch-out paths share one send-in
   implementation (`RestoreOutgoing` + `BringInMember`); the voluntary path additionally **captures the outgoing
   creature's major status** onto its `CarriedStatus` (`CaptureOutgoingStatus`) so status persists on switch-out
   (re-enters ailed; benches ailed) while volatiles reset — Gen 1 fidelity. Covered by **`BattleVoluntarySwitchTests`**
   (retarget slower + priority, trap-refused, status-persists-volatiles-reset, out-of-PP-reaches-SWITCH,
   illegal-pick→FIGHT incl. active-slot/out-of-range/fainted, true-lock-in-bypasses-menu,
   incoming-faints→forced-path-takes-over). **Web-leg interim (since removed):** `SignalRInput.ChooseTurnActionAsync`
   returned `StruggleTurnChoice` immediately when out of PP — preserving the pre-existing auto-Struggle web
   behaviour exactly (no live regression). **Stage C deleted this guard**; see the out-of-PP menu-affordance
   paragraph below for the shipped behaviour.
2. **Stage B — wire, DONE (2026-07-25).** The voluntary SWITCH command rides the existing one-per-turn
   `ChooseTurnActionAsync`/`TurnRequest` handshake (no new `IBattleInput` method): `SignalRInput` gained a
   `SwitchRequest(int Index)` mapped to `SwitchTurnChoice`, plus `SetSwitchChoice(int)`;
   `GameSessionManager.SetSwitchChoice` routes it; `BattleHub.ChooseSwitch(int)` is the hub entry point. Covered by
   `SignalRInputTests.SetSwitchChoice_YieldsASwitchChoiceForThatPartyIndex`. No new server→client event (Stage 3's
   `CreatureSwitchedIn`/`PartyUpdated` are reused), so no new `WebEventContractTests` guard was needed.
3. **Stage C — frontend, DONE (2026-07-25).** A 4th `ActionMenu` SWITCH button (2×2 grid) gated on a new
   `TurnStarted.CanSwitch` signal — server-computed in `Battle.CanSwitchThisTurn` (party wired, not locked-in per
   `ILockInMechanic.IsLockedIn`, and a live benched target via `CanSwitchTo`; **deliberately independent of PP**,
   since Gen 1 lets you switch with no usable move) and projected through `SignalRBattleEventEmitter` (the
   reflection contract test auto-guards the field's presence; `TurnStarted_Projection_CarriesCanSwitch` pins its
   value both ways). Opens a
   **dismissable** `SwitchMenu` control-view (like FIGHT/BAG, not a blocking modal) reusing `PartyCard`: the active
   lead (`· OUT`) and fainted members greyed, a live benched member selectable → `chooseSwitch` → `ChooseSwitch` hub
   call → the switch resolves, reusing Stage 3's `CreatureSwitchedIn` send-in ("Go! X!" + nameplate retarget).
   `timeline.ts`/`battleReducer.ts` carry `canSwitch`; `useBattleHub.chooseSwitch`. Covered by Vitest (reducer +
   timeline `canSwitch`), the C# contract test, and **E2E `voluntary-switch.spec.ts`** (seeded run → draft accepted
   → SWITCH enabled → pick benched → "Go! X!" + nameplate retargets + fight continues).
4. `requirements-review` **adjudicated for Stage A (2026-07-24)** — confirmed the Struggle-vs-full-menu and
   trapped-victim (only `BindingTurnsRemaining` blocks switching, not sleep/paralysis/confusion) claims as
   faithful Gen 1, and surfaced three further edges the user then ruled on: **(a) Toxic/Bad Poison downgrades to
   regular Poison on a mid-battle switch-out** (code was right; the wrong `GEN_DIFFERENCES.md` line was corrected)
   — Gen-1 accurate; **(b) Rage blocks switching** like every other lock-in (kept as-is, user's call); **(c)
   switching out during a Hyper Beam recharge turn is allowed** (`CanSwitchTo` intentionally doesn't gate on
   `IsRecharging`; documented in `GEN_DIFFERENCES.md`). All three are covered by named `BattleVoluntarySwitchTests`
   cases, plus an affirmative sleep/paralysis/freeze-still-switches test.

**The quirk tested (DoR #6), above all:** a switch this turn followed by a slower enemy move lands on the incoming
creature, not the one that just left (the retarget bug made into an assertion). Plus: trapped ⇒ can't switch;
volatiles reset / major status persists on switch-out; switch always precedes the enemy's move regardless of
speed/priority; the incoming creature can faint to the same turn's enemy hit with no recursive switch prompt
(that's the *forced* path's job next turn); out-of-PP still reaches BAG/SWITCH (the Struggle-menu fix); true
lock-in still blocks everything (regression, already covered).

**Dependencies:** Stage 3 (forced-switch-on-faint, DONE 2026-07-15) — `Battle` already held the party, the send-in
path (`TrySwitchInAsync`) existed to extract from, and the client had the party-picker modal to fork from.
Independent of `save.db`.

**Out-of-PP menu affordance (shipped 2026-07-25, folding in the interim web-leg guard):** Stage A had left
`SignalRInput` auto-Struggling out of PP (a placeholder so the web turn couldn't strand), with `CanSwitchThisTurn`
gated on `CanSelectAnyMove` to match. Closed as a proper Gen-1 fidelity fix: the interim guard is gone, an
out-of-PP `MoveRequest`→`StruggleTurnChoice` (so **Struggle is a consequence of *choosing FIGHT* with nothing
usable**, driven by the click — never auto-resolved), the client's FIGHT button **spends the turn as Struggle on
the spot** when every move is 0-PP/Disabled instead of opening the move list, and the `CanSelectAnyMove` gate is
dropped so **BAG and SWITCH are reachable at 0 PP** (Gen 1 keeps the whole menu open). Covered by
`SignalRInputTests` (out-of-PP FIGHT→Struggle; SWITCH still honoured out of PP), `BattleVoluntarySwitchTests`
(`TurnStarted.CanSwitch` true out of PP, false for a lone starter / while trapped), and Vitest `moveMenu.test.ts`
(the client `hasUsableMove` predicate that mirrors `CanSelectAnyMove`). The engine already modelled this from
Stage A; the fix was entirely the web leg + the interim gate.

*(`requirements-review` initially shipped this as an explicit **STRUGGLE button** inside the FIGHT submenu — a
second click to confirm. Flagged as a Gen-1 divergence (the cartridge prints "no moves left" and Struggles
immediately on FIGHT, never showing a move list) and **fixed on the user's ruling, 2026-07-25**: FIGHT now
auto-submits, and the submenu's Struggle branch + its `.move-btn--struggle` CSS are gone.)*

**Addendum (2026-07-26) — the rest of the UI contract.** Stage C's E2E left only the happy path
(`voluntary-switch.spec.ts`: seeded run → draft accepted → SWITCH enabled → pick benched → "Go! X!" + nameplate
retargets). Three more behaviours that distinguish the *voluntary* picker from Stage 3's forced modal are now
pinned in the same spec: **SWITCH visible-but-disabled while the starter is alone** (`TurnStarted.CanSwitch`
reaching the DOM, asserted on the very first turn — no seed walk needed, a party of one is the default state),
**the creature already out rendering as a disabled `· OUT` card** (the forced modal has no such card, since the
outgoing creature there has fainted — this is the render that tells the two pickers apart), and **BACK
dismissing the picker with no turn spent** (a dismissable control-view, unlike the forced modal's
`dismiss="blocking"`; no server prompt is parked on it). Folded into the one existing switch-through test rather
than a second test: the suite runs `workers: 1`, so as two tests the seed walks were sequential and identical on
paper, and the second exhausted all eight seeds where the first had already found one (the seed-≠-determinism
drift this suite already documents, hit again — the fix was to stop needing a second walk, not to harden it).
**Deliberate E2E gap, decided the same day:** the out-of-PP menu affordance above has no spec and isn't getting
one — draining a full moveset takes tens of turns, PP refills at every Poké Center, and no low-level moveset is
small enough to burn out reliably; it stays pinned by `SignalRInputTests`, `BattleVoluntarySwitchTests`, and
Vitest `moveMenu.test.ts` alone. Recorded in `e2e/README.md` too. Revisit only if a backend test hook makes the
state forceable.

Touched (engine): `creaturegame/Combat/Battle.cs`, `AttackAction.cs`, `SwitchAction.cs` (new),
`IBattleInput.cs` (`SwitchTurnChoice`/`StruggleTurnChoice` + the guarded default `ChooseTurnActionAsync`),
`CarriedStatus.cs` (shared `Capture` factory) + `RunEvents/BattleRunEvent.cs`, `BattleEvents.cs`
(`TurnStarted.CanSwitch`); (web) `creaturegame.Web/Battle/SignalRInput.cs`, `Battle/GameSessionManager.cs`,
`Battle/SignalRBattleEventEmitter.cs`, `Hubs/BattleHub.cs`; (frontend) `ClientApp/src/battle/timeline.ts`,
`hooks/battleReducer.ts`, `hooks/useBattleHub.ts`, `battle/moveMenu.ts` (new — the `hasUsableMove` mirror of
`Creature.CanSelectAnyMove`), `pages/BattleScreen.tsx` (the SWITCH button, the `SwitchMenu`, and the out-of-PP
`handleFight`); (docs) `GEN_DIFFERENCES.md` (Toxic-downgrade + recharge-switch fixes), `FRONTEND_PLAN.md`,
`GAME_LOOP.md`, `ARCHITECTURE.md`. Tests: `BattleVoluntarySwitchTests`, `SignalRInputTests`, Vitest
reducer/timeline/`moveMenu` cases, `WebEventContractTests` (reflection guard + a `CanSwitch` value pin), E2E
`voluntary-switch.spec.ts`.

---

## `reward-drop.spec.ts` red — misdiagnosed as seed-31 RNG drift ✅ DONE (2026-07-23)

Filed 2026-07-19 as "seed-31 drift": the spec pinned seed 31 expecting CHARIZARD @ L50 to open the biome on a
**Treasure** node (no battle needed before the reward modal). The original filing blamed an unspecified earlier
commit for adding/moving an RNG draw ahead of node planning.

**Actual root cause (not RNG drift):** `creaturegame/Combat/RunDirector.cs`'s `DefaultNodePlan` hardcodes
`plan[0] = RunNodeKind.WildBattle` — a deliberate "soft opening" design rule ("the opening node of a biome is
always a plain wild battle — never an Elite or an interaction node — so a biome can't greet the player with a
difficulty spike or a non-combat slot on entry"). **No seed can ever land a Treasure first** under this rule.
Confirmed live against the dev server: seeds 1–40 all open on a battle, never a Treasure. Exactly when this rule
landed is unknown, but it predates the fix and made the seed-31 premise permanently false, not drifted.

**Fix:** since a battle win funnels through the same `RewardGranted` → reward-choice modal as a Treasure/Mystery
node (one drop-choice UI for every source, per `battleReducer.ts`), the spec now wins the first deterministic
battle instead of relying on a Treasure node. New `WIN_FIRST_BATTLE_SEED = 1` (CHARIZARD @ L50 vs STARMIE, wins
in ~4 turns via the default first-available-move auto-play). Seed 31 was tried first and rejected: under the new
"first node is always a battle" rule it pits CHARIZARD against GENGAR, and CHARIZARD's default first move
(SCRATCH, Normal) is a Gen 1 immunity match (0×) against Ghost, so the naive auto-play loop can't win it — hence
seed 1, not seed 31 patched in place. Also updated the log-line assertion: a battle-win reward logs
`"Found {N}G!"` (`rewardGrantedMsg` in `timeline.ts`), not the old Treasure-sourced `"The {source} held {N}G!"`
text. Renamed the `describe` block: `'Run Economy reward choice (Treasure node)'` →
`'Run Economy reward choice (battle-win drop)'`.

Touched: `creaturegame.Web/ClientApp/e2e/reward-drop.spec.ts` only (test-only diff).

---

## Settings Menu — sound volume + difficulty (XP bonus) controls ✅ DONE (2026-07-21 → 2026-07-22)

*(Moved here from `TODO.md` 2026-09-27 during a full-file TODO audit — both slices had shipped and the full
design/build record was sitting in the active list past completion.)*

**`/plan` done (2026-07-21).** Two independent slices, neither touches a generation seam.

- **Sound volume.** `AudioEngine.ts` had no volume control at all — every sound hardcoded a literal gain
  straight to `a.destination`. Added one persistent `masterGain` node every sound now routes through, plus
  `setMasterVolume`/`getMasterVolume` (clamped 0–1). New `utils/settings.ts` persists to `localStorage`
  (`creaturegame.settings`, `{ masterVolume }`, default `1.0` = unchanged historical behaviour); applied once
  at boot in `main.tsx` before any sound plays — `setMasterVolume` only records a pending value until the
  AudioContext actually exists (first sound played), so applying a persisted setting at load never trips the
  browser's autoplay-policy warning pre-gesture. The actual controls live in a shared `SettingsPanel`
  component with two chrome wrappers: a full-page `/settings` route (`SettingsScreen.tsx`) reached via a
  `.settings-gear-btn` corner icon on `TitleScreen`, and a `SettingsModal` (in `components/modals/`, the
  Modal component's first real use of its escapable `{ onEscape }` dismiss — nothing here parks a
  server-side await, so closing costs nothing) reached via the same icon in-battle.
  > **Real trap hit and fixed during build:** the in-battle icon originally did a page `nav('/settings')`
  > like the Title Screen one. That unmounts `BattleScreen`, tearing down its live SignalR connection —
  > `GameSessionManager.AttachConnection`'s reconnect path resumes the *transport* but never replays the
  > accumulated battle state into a fresh component, so returning left the screen stuck on "Connecting…"
  > (and intermittently crashed on a stale-state read). Fixed by keeping `BattleScreen` mounted and opening
  > `SettingsModal` as local state instead — verified in-browser: settings opened and closed mid-battle,
  > the same `RAZOR LEAF` attack still resolved correctly afterwards. The Title Screen's plain page nav is
  > fine as-is (no live session to protect there).
- **Difficulty → XP bonus.** `RunRules` (`creaturegame/Combat/RunRules.cs`) is already the sanctioned knob for
  this — its own doc comment says it exists to be "trivially exposable as sliders," deliberately outside
  `IBattleRules`/`ITypeChart`/`IStatCalculator`. Today it's one hardcoded `RunTuning` static in
  `GameSessionManager.cs` (`XpMultiplierEarly=1.5, XpMultiplierLate=4.5, BenchXpShare=0.5`). Plan: three named
  presets (Easy/Normal/Hard) — Normal = today's live numbers unchanged (a true no-op regression-wise) —
  threaded exactly like `Level`/`Seed`: `StartGameRequest.Difficulty` → `GameController.Start` →
  `RegisterSession` → `PendingSession` → `AttachConnection` picks the matching preset instead of the static.
  Frontend: a 3-position segmented control (not a raw range input — 3 named tiers, not a continuum) next to
  the existing Level slider on `StarterSelection.tsx`, default Normal, sent in the `/api/game/start` body.
  **Per-run, not a global default** — matches how Level/Seed already work; no new persistence needed.
- **DoR:** gen-variable surface is **none** for both (volume is pure presentation; difficulty only touches
  `RunRules`, already documented as living outside every seam) — no importer/DB change, no `save.db` need
  (volume is `localStorage`; difficulty is a per-run request param like Level/Seed). Independent of every
  other in-flight feature.

- [x] **Sound volume** ✅ DONE (2026-07-21) — `AudioEngine.ts` master-gain plumbing (+ `AudioEngine.test.ts`),
  `utils/settings.ts` (+ `settings.test.ts`), the shared `SettingsPanel`, `SettingsScreen.tsx` + `/settings`
  route, `SettingsModal.tsx`, gear-icon entry points on `TitleScreen` (nav) + `BattleScreen` (modal — see the
  trap above). Verified live in-browser (persistence across reload, in-battle modal, post-modal attack).
  A follow-up gap surfaced independently the same day: Phaser's own `SoundManager` plays OGG cry files
  through a pipeline separate from `AudioEngine`'s Web Audio graph, so the master-gain node never reached
  it — fixed by scaling the cry's playback volume by `Audio.getMasterVolume()` in `BattleScene.ts`.
- [x] **Difficulty → XP bonus** ✅ DONE (2026-07-22) — `Difficulty` enum (Easy/Normal/Hard) +
  `RunTuningByDifficulty` presets in `GameSessionManager.cs` (Normal reproduces the old hardcoded `RunTuning`
  exactly — verified byte-for-byte in `DifficultyTests.cs`, a true no-op), threaded via `StartGameRequest` →
  `GameController.ParseDifficulty` (case-insensitive, falls back to Normal) → `RegisterSession` →
  `PendingSession` → `AttachConnection`, plus the `StarterSelection.tsx` segmented control. Both `ParseDifficulty`
  and the preset lookup (`GameSessionManager.RunRulesFor`) are `internal` specifically so `DifficultyTests.cs`
  exercises the real code path, not a duplicate — a gap `requirements-review` caught (no test had touched
  either). Verified end-to-end in-browser: HARD selected → POST body carries `"difficulty":"Hard"` → run
  starts normally. 1388/1388 .NET (was 1377), 168/168 Vitest, TypeScript clean.
  > **Known limitation, deliberately shipped as-is (user-waived 2026-07-22):** `requirements-review` found
  > that wild-encounter strength is *self-referential* — `EncounterFactory.ScaleTargetBst` is
  > `playerBst + depth×10` and `ScaleWildLevel` is a window on the player's *own current level*, both
  > re-derived from the player's live progression every encounter. So a faster XP pace doesn't make any
  > single fight easier in relative terms — the enemy always re-scales to match whatever level/BST the
  > player currently sits at (and faster evolution can pull in higher-BST species sooner). The dial
  > genuinely only changes *leveling pace*, not combat challenge, despite being labeled "Difficulty." This
  > is exactly what was asked for (an XP-rate dial), so the mechanic ships under that label unchanged.
  > **Flagged to flesh out later, still unscheduled:** either rename to something honest ("Leveling Pace") or
  > add a real difficulty-shaping axis independent of the self-referential scaling (e.g. a flat enemy
  > level/BST offset that doesn't re-normalize to the player) — not scheduled, no target date. Not tracked in
  > `TODO.md` → *Known Gaps*; raise it there if it's ever picked up.

---

## Haze over-resets: it cures the user's own major status ✅ DONE (2026-07-20)

Filed from the 2026-07-19 repo-wide audit: `HazeEffect` (`MoveEffects.cs:76`) called a full
`Creature.ResetBattleState()` on **both** sides. Gen 1 Haze resets both sides' stat stages + volatiles but cures
only the **opponent's** non-volatile status (per pokered's `engine/battle/move_effects/haze.asm`) — the
wholesale reset let a paralyzed (or otherwise statused) user Haze itself healthy, which is not Gen 1 behavior.
The original filing also flagged the reset's Transform/Mimic-reverting scope as unverified.

**Fix, broader than the original one-liner once the pokered citation was run down:**
- New `Creature.ResetForHaze(bool preserveMajorStatus)` — a narrow, field-by-field reset (**not** a wholesale
  `Battle = new BattleState()`) that clears only what Gen 1 Haze actually clears: stat stages, Confused, Disable,
  Mist, Focus Energy, Leech Seed, Reflect/Light Screen, and a Toxic→Poison downgrade. Substitute, Bide, Rampage,
  Rage, Binding, Recharge, Charging, Flinch, `LastMoveUsed`, Counter-memory, and any active Transform/Mimic
  identity are left completely untouched — resolving the original filing's "is Transform/Mimic reverted?"
  question as **no**.
- `HazeEffect.Apply` now calls `ResetForHaze(preserveMajorStatus: true)` on the user and `false` on the target —
  only the target's major status is cured, never the user's own.
- **Second-order fix caught along the way:** curing a target's Sleep/Freeze mid-turn must still forfeit that
  target's already-chosen action for the same turn (a verified Gen 1 quirk). Implemented via a new
  `BattleState.HazeSuppressedStatus` field, consumed once in `StatusResolver.CanAct`. `Battle.cs`'s turn loop
  clears any unconsumed flag at end-of-turn — `requirements-review` caught that without this, the flag could leak
  into the *next* turn and cause a bogus second forfeit when the target is faster than the Haze user; fixed and
  regression-tested.
- `docs/GEN_DIFFERENCES.md` → *Status Quirks* documents Haze's resolved Gen 1 scope.
- Stale doc comments that had incorrectly described Haze as reverting Transform/Mimic were corrected in
  `TransformContractTests.cs`, `MimicContractTests.cs`, `Creature.cs`, and `BattleState.cs`.

Touched: `creaturegame/Creatures/Creature.cs`, `creaturegame/Creatures/BattleState.cs`,
`creaturegame/Combat/StatusResolver.cs`, `creaturegame/Combat/MoveEffects.cs`, `creaturegame/Combat/Battle.cs`,
`docs/GEN_DIFFERENCES.md`; tests in `StatStageTests.cs`, `StatusConditionTests.cs`,
`UniqueMoveEffectContractTests.cs`, `TransformContractTests.cs`, `MimicContractTests.cs`.

**Verification:** two rounds of `requirements-review` (citing pret/pokered's
`engine/battle/move_effects/haze.asm`), both **MET** after the second-order end-of-turn-leak fix; full
pre-finish gate sequence green — 1377/1377 .NET tests, Vitest, TypeScript, CSharpier.

---

## BUG — sprites and cries missing on live (Fly) deploy ✅ DONE (2026-07-20)

Filed 2026-07-20 as the highest-priority active bug — visible breakage on the deployed game (no sprites
rendered; a synthesized placeholder played instead of the real cry).

**Root cause:** `creaturegame.Web/wwwroot/sprites/` and `wwwroot/audio/` are gitignored ("runtime-generated by
`PokeApiConnector`; not source files") — populated only when a dev runs `dotnet run --project PokeApiConnector`
locally. `Dockerfile`'s comment assumed wwwroot "already holds audio/ + sprites/", but the GitHub Actions deploy
job does a clean `actions/checkout` with none of that gitignored content, so every image shipped to Fly had
**zero** sprite PNGs and **zero** cry OGGs baked in — sprites didn't render, and `BattleScene.ts`'s documented
missing-audio fallback (`cache.audio.exists()` stays false → `Audio.playCry` synth) played instead of the real
cry. Local dev never showed this because the dev machine already had the assets on disk from a prior import run.

**Fix (commit `4e3fdef`):** a new `assets` build stage in `Dockerfile` runs a new `PokeApiConnector … -- assets`
mode (`Program.cs`) that calls the existing, idempotent `SpriteDownloader`/`ItemSpriteDownloader`/`CryDownloader`
(sprites/cries need no local DB — species-ID-keyed static URLs; item sprites read the already-committed
`items.db`) during every image build, so the shipped image is self-contained regardless of what the CI checkout
has on disk. The `backend` stage now copies the `assets` stage's `wwwroot/sprites/` + `wwwroot/audio/` output in
before publish. The three downloaders now return their failed-file count instead of `void`, and the `assets`
mode sums them and calls `Environment.Exit(1)` on any failure — a partial download now fails the Docker build
loudly instead of silently shipping another broken image (caught by `pr-review`, verified by a force-fail test
then reverted).

**Verification:**
- `pr-review`: **PR-READY** (0 changes-requested; the 1 recommended finding — silent partial-failure risk — is
  the fail-loud hardening above). `format-gate`: PASS. `test-runner`: PASS (1527/1527 both before and after the
  fail-loud follow-up; E2E skipped — stack down).
- Ran `flyctl deploy --build-only` (builds via Fly's actual Depot remote builder, pushes the image, does **not**
  deploy/touch the live app) from a genuine clean `git worktree` checkout — tracked files only, no gitignored
  `wwwroot` content, i.e. exactly what the GitHub Actions `actions/checkout` step produces. Result: the `assets`
  stage genuinely fetched all 151 sprite pairs + 29 item sprites + 151 cries from scratch, 0 failures.
- **Shipped and confirmed live (2026-07-20):** tagged `v0.1.0-rc.1` on `4e3fdef` → the `Fly Deploy` GitHub Action
  fired, built, and deployed release v3 (`GH_SHA` label on the running machines matches `4e3fdef` exactly). Live
  HTTP checks against `creaturegame.fly.dev` for both early- and late-range species
  (`/sprites/front/1.png`, `/sprites/back/1.png`, `/audio/cries/1.ogg`, `/sprites/front/151.png`,
  `/audio/cries/151.ogg`) all returned `200` with byte counts matching the local build exactly (e.g. 543 / 423 /
  5813 bytes for species 1) — the fix is confirmed working in production, not just in a build test.

---

## Paralysis Speed quartering is an inline gen-variable magic number ✅ DONE (2026-07-20)

Filed from the 2026-07-19 repo-wide audit (ranked first by severity of the two open findings): the Paralysis
Speed handicap in `StatusResolver.EffectiveSpeed` hardcoded `speed /= 4`. The divisor is gen-variable (Gen 1–6:
quarter; Gen 7+: half) and `StatusResolver` is explicitly on `GENERATION_SEAMS.md` §5.0's no-magic-number list,
so it belonged on `IBattleRules`, not inline.

Fixed 2026-07-20: new seam member `IBattleRules.ParalysisSpeedDivisor` with the per-gen XML doc (Gen 1–6: 4;
Gen 7+: 2), implemented as `Gen1BattleRules.ParalysisSpeedDivisor => 4`, pass-through added to the
`DelegatingBattleRules` test double, and `StatusResolver.EffectiveSpeed` now reads the new member instead of the
literal 4. Pinned by `TurnOrderTests.Paralysis_EffectiveSpeedReadsItsOwnSeamMemberNotAHardcodedFour` — a rules
double overrides only the paralysis member to 2 (the Gen 7+ value) and asserts `EffectiveSpeed` follows it,
proving the resolver no longer hardcodes 4. The two pre-existing quartering tests
(`Paralysis_EffectiveSpeedIsQuartered`, `SpeedStage_StacksWithParalysisQuartering`) are untouched and still pass,
confirming the extraction didn't change Gen 1 behavior. Mirrors the shipped `LeechSeedDrainDenominator` precedent
(same commit shape, same audit). `requirements-review`: **MET** (confirmed Gen 1 quarters Speed under Paralysis
and the Gen 7+ half claim against known mechanics; arithmetic unchanged). Full .NET suite green: 1367/1367.

---

## Leech Seed drain borrows PoisonDamageDenominator ✅ DONE (2026-07-20)

Filed from the 2026-07-19 repo-wide audit (promoted from a minor note to a real bug by the user): the end-of-turn
Leech Seed drain in `Battle.ApplyLeechSeedDrain` read `_rules.PoisonDamageDenominator` — the same 1/16 value in
Gen 1, but a *distinct game rule* on the wrong seam member. The two change on different generation boundaries
(Gen 2 raises the drain to 1/8 while Gen 1–5 Poison stays at 1/16), so a later gen changing one and not the other
would have forced a split, and the member name misdocumented what the drain reads.

Fixed 2026-07-20: new seam member `IBattleRules.LeechSeedDrainDenominator` with the per-generation XML doc
(Gen 1: 16; Gen 2+: 8), implemented as `Gen1BattleRules.LeechSeedDrainDenominator => 16`, pass-through added to
the `DelegatingBattleRules` test double, and the drain site now reads the new member. Pinned by
`LeechSeedContractTests.DrainReadsItsOwnSeamMemberNotThePoisonDenominator` — a rules double overrides only the
leech member to 8 (poison untouched at 16) and asserts the drain follows it, proving the drain no longer borrows
the poison member. Full .NET suite green: 1366/1366.

---

## 0× type immunity does not gate secondary effects ✅ DONE (2026-07-19)

Filed from the 2026-07-19 repo-wide audit: the pre-damage immunity halt in `AttackAction` deliberately excluded
`Standard`/`Drain` movers ("folds 0× into 0 damage"), so `TryApplyStatus` / `TryApplyStatEffect` /
`TryApplyMoveEffect` still ran after an immune hit — concretely, **Body Slam vs a Ghost or Thunder vs a
Ground-type dealt 0 damage yet could still paralyze** (30%/10%), Constrict could drop a Ghost's Speed, and
`FlinchEffect` wasn't damage-gated either. The client also got a `DamageDealt(0)` event instead of a no-effect
line for these hits.

Fixed in `creaturegame/Combat/AttackAction.cs` `ResolvePreDamageGates`: the type-immunity halt now also covers
damaging Standard/Drain movers (incl. Struggle), via a new `isDamagingMove` condition that excludes Crash-effect
moves (Jump Kick's dedicated crash-on-immunity branch below still handles those) and leaves Self-Destruct's
detonation path untouched. An immune hit now emits `MoveHadNoEffect` and halts — no `DamageDealt(0)`, no
secondary status/stat-drop/flinch/recoil/trap. The halt is gen-invariant (Struggle going typeless in Gen 4 —
it stays Normal through Gens 1–3 — rides the type chart, not this gate).

New `tests/creaturegame.Tests/Integration/Gen1Attacks/TypeImmunityContractTests.cs` (8 tests), written per
`GENERATION_SEAMS.md §5.0.1` against the quirk itself, not just the outcome: body-slam/thunder/lick
no-paralysis, constrict no-stat-drop, bite no-flinch, take-down no-recoil, no-effect-instead-of-zero-damage,
Struggle-vs-Ghost no-recoil. Stale comment updated on
`StabAndTypeEffectivenessContractTests.GhostMovesDealNoDamageToImmuneTypesInGen1`. Full .NET suite green:
1364/1364.

**Same-day follow-up (pr-review catch):** the new halt initially skipped the lock-in `OnTurnEnd` tick, so a
Thrash locked onto a Ghost never resolved its rampage lock or fired the end-of-lock self-confusion (the miss
branch ticks it; the immunity halt didn't). Fixed by mirroring the miss branch's tick inside the halt; pinned by
`TypeImmunityContractTests.RampageLockedOntoImmuneTargetStillResolvesAndSelfConfuses`.

---

## Leech Seed drain borrows `PoisonDamageDenominator` ✅ DONE (2026-07-19)

Filed from the same 2026-07-19 repo-wide audit: `Battle.ApplyLeechSeedDrain` (`Battle.cs:576`) read
`_rules.PoisonDamageDenominator` for its 1/16 drain. Numerically identical to Poison in Gen 1, but Leech Seed
drain and Poison damage are distinct game rules that don't necessarily move together across generations — reading
one off the other's seam member misdocuments what the drain actually is and would silently desync the moment a
later gen changes one without the other. *(Promoted from a minor audit note to a real bug by the user,
2026-07-19.)*

Fixed: new `IBattleRules.LeechSeedDrainDenominator` member with its own per-generation XML doc (Gen 1 = 16;
Gen 2+ = 8 — noting the two denominators change on different generation boundaries, which is exactly why the
member must not be shared with Poison's). `Gen1BattleRules.LeechSeedDrainDenominator => 16` with the Gen-1
comment; `DelegatingBattleRules` (the test double) got the pass-through. `Battle.ApplyLeechSeedDrain` now reads
the new member instead of `PoisonDamageDenominator`.

Pinned by new `LeechSeedContractTests.DrainReadsItsOwnSeamMemberNotThePoisonDenominator`: a rules double overrides
only the leech member (8) while leaving Poison untouched (16), asserting the drain follows the leech value — this
would fail against the old shared-member code and proves the fix reads the correct seam. Full .NET suite green:
1366/1366.

---

## Stat-cap message fidelity ✅ DONE (2026-07-19)

A stat move used at the ±6 stage cap used to emit a phantom `StatStageChanged` — the log narrated "X's ATTACK
rose!" / "fell!" even though the stage was clamped and didn't move (the clamp itself was always correct; only the
text was wrong). Fixed in `AttackAction.TryApplyStatEffect`: capture the pre-stage, and if `ApplyStageChange`
leaves it unchanged, split by move kind exactly as Gen 1 does (verified against **pokered**
`StatModifierUp/DownEffect` and [Bulbapedia — Stat modifier](https://bulbapedia.bulbagarden.net/wiki/Stat_modifier)):

- **Primary stat move** (a pure status move, `BaseDamage == 0` — Growl / Swords Dance / …) → announce; the
  message is **gen-variable, so it rides the seam**: new `IBattleRules.StatStageCapAnnouncement` (enum
  `StatCapAnnouncement`), Gen 1 → `NothingHappened` → `ButNothingHappened` ("Nothing happened!"), Gen 3+ →
  `WontChangeFurther` (the later-gen "won't rise/drop anymore!" line, not modelled yet). This is the sibling of
  `RedundantConfusionAnnouncement`, and the call site mirrors its dedicated-move-gate + `switch`-on-enum pattern.
- **Side-effect stat drop** on a damaging move (`BaseDamage > 0` — Acid / Aurora Beam / Psychic 2° …) → **silent**
  (the damage line already showed; pokered's early `ret nc`) — the gen-invariant part, kept inline like the
  secondary-confusion-is-silent case.
- A change that *does* move the stage (e.g. a +2 move at +5 → +6) still announces, with the move's own amount.

The Gen-3+/Gen-5+ "won't rise/go any higher" texts are **deliberately not** emitted — wrong generation; they're
reserved as the `WontChangeFurther` seam value for when that gen exists. Covered by four `StatStageMoveContractTests`
cap cases (primary raise/drop, secondary-silent, near-cap-still-announces). A manual GENERATION_SEAMS §5.0 check
caught the message as an inline gen-variable leak and moved it to the seam. This replaces the *Phantom stat-cap
message* Known Gap filed the same day.

---

## Revive Items — in-battle party revive ✅ DONE (2026-07-19)

Engine + web + frontend all shipped in one session; full suite green. Went through the full pre-finish gate
sequence — the four **gate adjustments** (floor rounding, status-clear, Max Revive held out, Boss weight)
are folded into the sections below and summarised at the end.

**Intent.** Make **Revive** a real, extremely-rare Gen-1 item: on the player's turn, open BAG → REVIVE → pick a
**fainted bench member**, and it returns to the bench at **½** max HP. The first item that targets a *benched*
creature rather than the active one. Complements (does not replace) the post-boss Poké Center whole-party heal.
(**Max Revive** — a Gen-2 item — is fully scaffolded but held out of obtainable loot; see the gate note.)

**Scope decisions locked with the user (2026-07-19):**
1. **In-battle, proactive.** Usable on the player's turn (active creature alive), targeting a fainted bench
   member; the revived member returns at ½/full HP but **stays benched** (LeadIndex/active unchanged — Gen 1
   Revive does not switch it in). **No last-stand rescue:** an all-fainted-at-once loss still fires (Gen 1
   white-out) — the player must revive *before* the final KO.
2. **Acquisition = Boss reward + rare shop stock.** Revives enter the loot pool but only Boss nodes can roll
   them (the previously-dormant Boss category-weight lever from the *Reward Choice — pick-1-of-3 rarity rewards*
   work below now makes them a prime Boss reward); other reward tiers (wild/elite/treasure/mystery) never
   surface a revive. The shop may also stock them at their premium (Rare/Epic) price band.
3. **Items.** Revive (→ 50% HP, Rare band) is live loot. Max Revive (→ 100% HP, Epic band) is a **Gen-2** item
   (Red/Blue/Yellow shipped only Revive) — kept fully scaffolded (import + effect support) but **held out of every
   obtainable channel** (reward + shop) until the multi-generation milestone, so the run stays Gen-1-authentic
   (gate decision, 2026-07-19).

**Acceptance condition.** Holding a Revive, with a fainted party member: on the player's turn BAG → REVIVE →
pick that member brings it from 0 → ⌊MaxHP·pct⌋ HP (floored, ≥1), un-faints it, **and clears its status**;
exactly one revive is consumed; the active creature and LeadIndex are unchanged. A revive with **no** fainted
member (or a stale / out-of-range target) is refused via `ItemUseFailed` — nothing announced, nothing consumed
(the Gen-1 "won't have any effect" menu rule). Revive is obtainable **only** from Boss rewards and (rarely) the shop.

**Gen 1 source of truth.** Revive → ½ max HP (Gen 1 **truncates** the fraction, like Recover/Soft-Boiled), and a
revived creature comes back **statusless**; only acts on a *fainted* party member; using it in battle takes the
whole turn (already true of every `ItemAction`). HP only for the *restore*, but the status clear matters here
because this engine's fainted members retain a stale `Battle.Status`/`CarriedStatus` (see the gate note).
**Already imported:** `Item.RevivePercent` = 50 / 100 (`ItemMapper.cs`).

**DoR — gen-variable surface & data boundary.** **No generation seam** — the ½/full amount is Gen-invariant
item *data* (`RevivePercent`), and would be a data pin (not an `IBattleRules`/`ITypeChart` rule) if a future
gen ever changed it. **No importer change, no migration** — the data row already exists; this was a pure
engine + web + frontend change. Reward/shop eligibility is run-layer tuning (`RewardCalculator` /
`ShopCalculator`), not data.

**The one architectural wrinkle.** Every existing in-battle item self-targets the *active* creature
(`ItemEffectContext.User`). Revive is the first to target a **benched** member, so the effect context and the
item-use handshake gained a party-target index (distinct from the existing `TargetMoveSlot` for Ether).

**Implementation:**
- **Engine** — `Party? Party` + `int? TargetPartySlot` added to `ItemEffectContext`; `int? TargetPartySlot`
  added to `ItemTurnChoice`; new `ReviveItemEffect : IItemEffect` (Category `Revive`) registered in
  `ItemEffects.All` — `CanApply`: party wired, slot in range, that member is **fainted**, `RevivePercent > 0`;
  `Apply`: sets HP to `Math.Max(1, MaxHP·pct/100)` (integer division = **floor**, matching Gen-1/`HealEffect`),
  **clears the member's status** (`Battle.Status`/`SleepTurns`/`ToxicCounter`/`CarriedStatus`, mirroring
  `Creature.FullHeal`), emits a new **`Revived`** event **and** a `PartyUpdated` snapshot (so the bench HP + clean
  status show, mirroring `RecoveryRunEvent`). Party + slot threaded through `ItemAction` and
  `Battle.BuildPlayerActionAsync` (`_playerParty` was already in scope).
- **Web** — `BattleHub.UseItem` / `GameSessionManager.SetItemChoice` / `SignalRInput` gained `int? targetPartySlot`;
  `ProjectBagView` takes the party so **Revive's `UsableInBattle` is gated on a fainted member existing**
  (not the static category check the other items use); `RewardCalculator.EligibleCategories` adds `Revive`,
  `RollItemOption` **excludes Revive unless tier == BossBattle** (shop keeps the full usable pool, so revives stay
  Boss-reward-only + shop-only), `UsableItems` **holds out Max Revive** (name-matched) from every obtainable
  channel, and `CategoryWeight(Revive, Boss)` is a deliberately-modest **1.0** (not up-weighted) so a Boss revive
  is occasional, not near-guaranteed. This is also the item that finally makes the *Item System* archive entry's
  "Ball & Revive hidden" note stale — only Ball stays unconditionally hidden now.
- **Frontend** — `bag.ts`: `Revive` group in `CATEGORY_LABELS` + a `needsPartyTarget` helper; the bag menu shows a
  **fainted-member picker** before firing `onUse`; `useBattleHub.useItem` + `BattleScreen` thread `targetPartySlot`;
  the **`Revived`** event was added to the TS event types + log/render (the manual TS leg of the wire-field gap).

**Coverage:** Revive on a fainted member → HP = ⌊MaxHP/2⌋ (floor, discriminated by an odd-HP case: 41 → 20) and
`IsAlive()`; Max Revive → full HP; never below 1 on a tiny pool; a member revived while badly-poisoned comes back
`Status.None` with `CarriedStatus` cleared and the snapshot showing it clean (`ItemEffectTests`). `CanApply`
**false** on a non-fainted member, out-of-range slot, or null party — no announce/consume (`ItemEffectTests` +
`ItemActionBattleTests` `ItemUseFailed`). Revived member **stays benched** — active creature & `LeadIndex`
unchanged; one revive consumed; `Revived` + `PartyUpdated` emitted (`ItemActionBattleTests`). `ProjectBagView`:
Revive `usableInBattle` true **only** when a bench member is fainted (`BagViewProjectionTests`). Boss nodes can
roll a revive; non-boss reward nodes never do; shop can stock one; **Max Revive is held out** of the usable pool
(`RewardCalculatorTests` / `ShopCalculatorTests`). `bag.ts`: the REVIVE group surfaces; `needsPartyTarget` true
for Revive (`bag.test.ts`). `Revived` narrates in `timeline.test.ts`.

**Gate adjustments (pre-finish review, 2026-07-19).** Four findings from `requirements-review` + `pr-review`, all
adjudicated by the user: **(1)** HP restore floors the fraction (Gen-1 truncation), not ceil — matched to
`HealEffect`; **(2)** a revived member is cleared of status/carried-status (this engine keeps a stale status on a
fainted member, so a revive-while-poisoned would otherwise come back afflicted — the `pr-review` blocker); **(3)**
Max Revive is a Gen-2 item, so it's scaffolded but held out of obtainable loot until multi-gen; **(4)** the Boss
category-weight for Revive was dropped 4.0 → 1.0 to honour "extremely rare." (Two E2E specs — `reward-drop`,
`shop` — were red at review time but verified **pre-existing on `master`**, unrelated to this feature.)

**Dependencies (all already in place):** `Party`, `Bag`, and the forced-switch send-in path, all from
*Encounter Logic — Phase 4* (its Stages 1a–3 are archived further below under this same name; not to be confused
with *Encounter Logic (roguelite run layer)*, which is Phases 1–3).

---

## Encounter Logic — Phase 4 — Acquisition & the Roster ✅ COMPLETE (2026-07-12 → 2026-07-15; residual/XP-share defect resolved 2026-07-18)

*(Moved here from `TODO.md` 2026-09-27 during a full-file TODO audit — all five stages had shipped and were sitting
in the active list past completion, the only place this full design + build record existed. Phases 1–3 are a
separate, earlier archive entry, *Encounter Logic (roguelite run layer)*, below.)*

Phases 1–3 (biome model + type-filtered pool, `IEnemyArchetype` tiers + depth bands, `RunDirector` event model
+ live biome-graph map + tuned Boss-capped node curve) are done and archived separately, along with the four
follow-on refinements — per-run biome-map randomisation, randomised 4–6 route length, Roar/Whirlwind→`ForceFlee`,
and the opening-route favourable-matchup guarantee. Full per-phase record (design, pins, seam reviews) in this
file → *Encounter Logic (roguelite run layer)*.

**Phase 4 — Acquisition & the Roster** (the `ENCOUNTER_DESIGN.md §4` piece, and the bridge into
`TODO.md`'s *Item Acquisition · Bag Persistence · Catch* cluster). **`/plan` done** (2026-07-12) — the full design
below (session plan mirrored here for durability; the ephemeral copy was `kind-cooking-moler.md`).

**Scope decisions locked with the user (2026-07-12):**
1. **Proper roster** — a real party (up to 6, the Gen 1 ceiling), lead management, party UI. Not a minimal
   collectible, not a single-slot swap.
2. **Draft first, then catch** — ship the cheaper themed-draft channel first, the boss catch second.
3. **Boss catch = a small post-win chance, NOT an in-battle ball throw.** "Beat the boss → small chance at a
   catch event." The boss is defeated first (you keep the win XP/reward), then a small-% offer to add it. This
   makes **both** channels post-battle acquisition offers reusing the reward-modal pattern — the in-battle Poké
   Ball mechanic (`BallItemEffect`, catch-rate-vs-HP formula) is **out of scope** and stays deferred in the Catch
   cluster below.

**Architecture (what we reuse).** Two new run-layer primitives + one reusable offer:
- **A `Party` container** threaded like `Bag`/`Wallet` (single instance: `EncounterFactory` → `RunSetup` →
  `PendingSession` → `ActiveBattle.Party` → `RunState.Party`; GC'd on run end). `RunState.Player` stays "the
  current **lead**" so `Battle` (which only knows one creature) is untouched.
- **Fought-species tracking** — `RunState.FoughtSpeciesInBiome` (HashSet), populated per encounter in
  `BattleRunEvent`, reset per biome in `RunDirector.Apply`.
- **One reusable "acquisition offer"** — a new blocking prompt mirroring the **Reward Choice** wire end-to-end
  (the ~13-leg path: `RunLoop` option records → `BattleEvents` `AcquisitionOffered`/`CreatureAcquired` →
  `IBattleInput.ChooseAcquisitionAsync` → `SignalRInput` TCS + `Cancel()` → `RunDirector` emit/await/deposit →
  `SignalRBattleEventEmitter` projection + `ProjectCreatureOption` → `BattleHub` → `GameSessionManager` route →
  field-level `WebEventContractTests` guard → `timeline.ts`/`battleReducer.ts`/`useBattleHub.ts`/`BattleScreen`
  modal). Both channels emit the *same* offer; only the *source* + how the offered creature is chosen differ.
- **Gen-variable surface (DoR #3): none.** Party size 6, draft cadence, and the *n%* rates are run-layer tuning
  (web-layer policy like `RewardCalculator`), NOT battle seams. Zero importer/DB change; transient (no `save.db`).

**Staged build (each increment independently shippable + greenlit separately):**
- [x] **Stage 1a/1b — roster foundation** ✅ DONE (2026-07-12, commit `4c2b9b2`): the `Party` container
  (`creaturegame/Creatures/Party.cs` — `MaxSize` 6, `Lead`/`Add`/`IsFull`/`Replace`/`SetLead`), `RunState.Party`
  (`Player` = the lead) + per-biome `FoughtSpeciesInBiome` tracking, and whole-party Poké Center recovery.
  `RunDirector` owns the party internally for now (session threading lands with 1c's UI). Backend-only, no
  wire/UI; covered by `PartyTests` + a `RunDirector` fought-accumulate/reset test. **Known deferral to 1c:**
  whole-party heal is state-correct but only the lead's `PlayerRecovered` is emitted — the bench heal surfaces on
  the wire with the `PartyUpdated` snapshot the panel needs (user-approved deferral).
- [x] **Stage 1c — themed draft, end-to-end** ✅ DONE (2026-07-13): a post-win offer in `BattleRunEvent`
  (`OfferDraftAsync`, after `GrantBattleRewardAsync`/evolution/status-capture), gated by cadence (every 3rd win)
  × a 55% web-policy roll × non-empty fought pool (`DraftCalculator.ShouldOffer` — no RNG drawn on a non-cadence
  win). The offered creature is built web-side by the injected `draftSupplier` (`EncounterFactory.BuildDraftSupplier`
  → `BuildCreature` + `PickByBst` over the pool **intersected to `FoughtSpeciesInBiome`** — the fought-only
  guardrail), scaled to lead/depth. Full acquisition-offer wire (`AcquisitionOffered`/`CreatureAcquired`/
  `AcquisitionDeclined`/`PartyUpdated` + `IBattleInput.ChooseAcquisitionAsync` + `SignalRInput` TCS +
  `AcquisitionResolution.OfferAndDepositAsync` + emitter projections & field-level `WebEventContractTests` guards +
  `BattleHub.RespondAcquisition` + `GameController` `GET /party` hydrate + `timeline`/`battleReducer`/`useBattleHub`
  + `BattleScreen` `PartyStrip` + `AcquisitionModal`). Deposit into `Party` (party-full ⇒ swap-out picker; a
  server-side guard refuses swapping the **lead** — that's Stage 1d). The session owns the single `Party`
  (`GameSessionManager` → `ActiveBattle.Party` → `RunState.Party`). **Stage 1a/1b deferral closed:** the
  whole-party Poké Center heal now emits a `PartyUpdated` snapshot so benched members' restored HP reaches the
  panel. Covered by `RunDirectorAcquisitionTests` (accept/decline-no-op/full-swap/lead-guard), `DraftCalculatorTests`
  (cadence/empty-pool/roll boundary), `EncounterFactoryDraftTests` (fought-only build over the live DB),
  `WebEventContractTests` field guards, and Vitest (reducer + timeline).
- [x] **Stage 1d — lead-swap between biomes** ✅ DONE (2026-07-13) *(between-biome only — NOT in-combat)*: a
  `ChooseLeadAsync` prompt at the biome boundary (after the Poké Center, before the next `BiomeChoiceEvent`), gated
  on `Party.Count > 1` via a one-shot `RunState.LeadChoicePending` flag (set on the Poké Center outcome, cleared by
  the `LeadChoiceEvent`) — reassigns `Party.Lead` (⇒ `RunState.Player`) for the next biome. Lead swaps need no
  status reconciliation because this same stage **implemented the multi-creature carry model**: major out-of-battle
  status now lives per-creature on `Creature.CarriedStatus` (replacing the old single-slot `RunState.CarriedStatus`),
  so each benched member keeps its own ailment and the previous lead's status can never leak onto the switch-in
  (`STATE_MODEL.md §2`; captured by `RunDirector`, cleared by `Creature.FullHeal` = the Poké Center). New `LeadChoiceOffered`/`LeadChanged` events + the full
  wire (`IBattleInput.ChooseLeadAsync` + `SignalRInput` TCS + `GameSessionManager.SetLeadChoice` +
  `BattleHub.ChooseLead` + emitter projections & field guards + `timeline`/`battleReducer`/`useBattleHub` +
  `BattleScreen` `LeadChoiceModal`). Touches **nothing** in the battle engine (`Battle` still sees one creature per
  side). Covered by `RunDirectorLeadChoiceTests` (reassigns-active-creature / boundary order / keep-current no-op /
  out-of-range no-op / status-no-leak both surgically and end-to-end through a declined Poké Center / lone-starter
  never-fires), `PartyTests` (`FullHeal` clears the carried ailment), `WebEventContractTests` field guards, and
  Vitest (reducer + timeline). *(Interim faint
  handling through Stages 1–2 stands: the lead fainting still ends the run.)* Switching mid-fight was a
  **separate, larger** feature — **In-Combat Switching**, shipped 2026-07-25 (full record in this file).
- [x] **Stage 2 — boss catch (post-win chance)** ✅ DONE (2026-07-14): after a **Boss** win, a small *n%* roll
  (`BossCatchCalculator.ShouldOffer`, 20%) → the **same** `AcquisitionOffered` with `source: "BossCatch"` and a
  single option = a fresh full-HP copy of the defeated boss's species at the boss's level (built by
  `EncounterFactory.BuildBossCatchSupplier`, with a learnset so it can level up if it later leads) → into the
  `Party`. Backend-only — reuses all of 1c's offer + roster wire end-to-end (`AcquisitionResolution.OfferAndDepositAsync`,
  the `AcquisitionOffered`/`CreatureAcquired`/`AcquisitionDeclined`/`PartyUpdated` events, the SignalR projection +
  field guards, and the `AcquisitionModal`, which already renders the `BossCatch` source as "Catch!"). Threaded like
  the draft supplier (`RunDirector` → `BattleRunEvent` → `GameSessionManager`). **One acquisition offer per win,
  routed by tier:** a Boss win boss-catches, every other win themed-drafts (never both). The win reward/XP is
  already applied, so the catch is pure upside. Covered by `RunDirectorAcquisitionTests` (accept/decline-no-op/
  no-supplier/channel-distinctness), `BossCatchCalculatorTests` (roll boundary), and `EncounterFactoryBossCatchTests`
  (full-HP boss-species copy over the live DB / roll-miss offers nothing).
- [x] **Stage 3 — forced-switch-on-faint** ✅ DONE (2026-07-15) — the battle-seam party upgrade; `Battle` now holds
  the party and, on the active creature's faint with a live bench member, blocks on a forced (non-dismissable)
  switch-in modal → sends the chosen survivor in against the **same** enemy → continues; the run ends only when the
  **whole party** is down. New `SwitchInOffered`/`CreatureSwitchedIn` events + `ChooseSwitchInAsync` input seam
  (default = first live member) + `SignalRInput` TCS + `BattleHub.RespondSwitchIn` + emitter projections & field
  guards + `timeline`/`battleReducer`/`useBattleHub` (`playerNameRef` retarget on switch-in) + `BattleScreen`
  `SwitchInModal` + a `swapPlayerCreature` Phaser command (slide the incoming back-sprite in; new *true* species so
  a later win's `resetPlayerSprite` keeps it). `BattleRunEvent` re-reads `s.Player` post-battle so win/loss and carried
  status act on the **finisher**. No generation seam (gen-invariant); zero importer/DB change.
  **Known defect, resolved 2026-07-18** — evolution used to be gated to the no-switch case (a switched-in
  finisher that levelled up did not evolve), and XP/Stat-Exp went to the finisher alone. Both came from wrong pins
  in this plan, not from the domain. Evolution is fixed (per-member pre-battle-level snapshot); XP/Stat-Exp
  participation is superseded by the **Innate Party XP Share**, a deliberate roguelite deviation from the Gen-1
  participant split. See this file → *Switched-in creature is the active creature* for the closing
  record.

  **Two edges closed during the pre-finish gates (2026-07-15):** (1) **flee + faint on the same turn** — a
  switch-in `continue`s past the end-of-turn flee gate, so a foe already scared off by Roar/Whirlwind would have
  got a free turn against the incoming creature. The flee is now snapshotted *before* the faint branches and the
  switch is gated on it (`!fledThisTurn && await TrySwitchInAsync()`): a fled foe means there's nobody to send
  anyone in against, so the documented "a faint takes precedence (a KO is a real result)" ordering stands and the
  battle ends as a loss (user-decided 2026-07-15). (2) **the CHECK POKEMON panel read the wrong creature** —
  `ActiveBattle.Player` is captured at session claim and never reassigned, so `GET /api/game/{id}/player` showed
  the *fainted* starter's sheet after a switch. Now resolved live through the new pure
  `GameSessionManager.ActiveCreature(party, starter)` (= `party?.Lead ?? starter`, the `GetParty` precedent).
  *(This debt predated Stage 3 — Stage 1d's between-biome swap already staled the read — but Stage 3 opened the
  common mid-battle path into it; one fix closes both.)* The duplicated entry-status rule was also folded into a
  single `Battle.ApplyEntryStatus` used by both the opening lead and the send-in.

  Covered by `BattleForcedSwitchTests`
  (switch/enemy-state-preserved / no-live-bench = loss / legacy single-creature / carried-status-no-leak /
  stale-pick fallback incl. negative + out-of-range / party-wired **double-faint offers no switch** / incoming
  **neither acts nor takes end-of-turn DoT** on its entry turn / **flee + faint** ends without a switch or a free
  turn), `BattleForcedSwitchIdentityTests` (a **Transform**ed creature that faints into a switch is restored *as it
  leaves* — the end-of-battle restore can't reach a benched creature; driven through the real moves DB),
  `RunDirectorForcedSwitchTests` (run continues past a lead faint + `RunState.Player` tracks
  the finisher / whole-party wipe ends the run), `ActiveCreatureResolutionTests` (the panel follows the lead across
  a switch), `WebEventContractTests` field guards, Vitest (reducer +
  timeline), and **E2E `forced-switch.spec.ts`** (seeded run → draft accepted → lead faints → forced modal with the
  fainted member disabled → pick → "Go! X!", nameplate retargets, battle continues — the DoR's opportunistic E2E,
  now actually covered). **The five Stage 1d / acquisition lead-identity tests that encoded the interim "lead faint ends the
  run" model were updated to Stage-3 reality** — four in `RunDirectorLeadChoiceTests` (assert the lead-choice
  effect via the battler record, not the post-wipe final lead) and `RunDirectorAcquisitionTests`'
  `ThemedDraft_PartyFull_AcceptTargetingTheLead_IsRefusedAsADecline` (asserts the refused swap on the lead's
  **slot**, `Members[0]`, instead of `Party.Lead` — `SetLead` moves `LeadIndex` only and never reorders, so the
  slot assertion is exact where `Party.Lead` is now churned by the post-decline wipe's forced switches).
  *(`CreatureSwitchedIn` also carries a `Level` beyond the signature sketched below — `TurnStarted` carries no
  level and the nameplate needs it.)* This is the Battle-holds-party groundwork the voluntary **In-Combat
  Switching** feature (shipped 2026-07-25, archived in this file) built its SWITCH turn-action on.

  **`/plan` (2026-07-14) — the design as built:** When the **active** creature faints and a bench member is
  still alive, the run **does not end**: the player **picks** the replacement from a forced (non-dismissable)
  party-select modal — "player chooses", the faithful Gen-1 forced-switch, decided with the user 2026-07-14 —
  and it comes in against the **same (damaged) enemy**; the run ends only when the **whole party** is down.
  **This is where `Battle` first learns about the party** — it must hold the benched creatures so it can bring in
  the next one against the live enemy — and it is deliberately the *choose*-a-replacement path (not auto-send-next)
  so it front-loads the in-battle party-select modal + `ChooseSwitchInAsync` prompt that **In-Combat Switching**
  reused (forced + voluntary **share the send-in path**, exactly as designed — that later feature shrank to "add
  the voluntary SWITCH turn-action trigger", with enemy-AI switching still a later refinement). `save.db` stays
  beyond Phase 4.

  **Design (the finalized `/plan`):**
  - **Engine — `Battle` holds the party (the central change).** Add an optional `Party? playerParty = null`
    constructor param (threaded from `BattleRunEvent` as `s.Party`); null keeps the legacy **single-creature**
    behaviour (break-on-faint) so every direct `Battle` caller (tests, the endless chain) is untouched. Make the
    today-readonly `PlayerCreature` a **reassignable** field (the active creature). The faint check already sits at
    the clean **end-of-turn** boundary (after both actions + end-of-turn DoT/Leech), and the **enemy-faint (win)
    check runs first** — so the forced switch only fires on the *isolated* new path **enemy alive + active creature
    fainted**, leaving the existing **double-faint** semantics (`BattleRunnerTests.Runner_DoubleFaint…`) intact. On
    that path: emit `CreatureFainted` (already fires) → if `playerParty` has a live bench member, restore the
    outgoing creature's Mimic/Transform identity *before it leaves* (so a transformed-then-fainted mon can't leak
    its copied moveset/stats), block on `ChooseSwitchInAsync`, then bring the chosen member in and **`continue`** the
    turn loop against the same enemy; if **no** bench member is alive, `break` as today (loss). Bringing a member in
    = `party.SetLead(index)` (⇒ `RunState.Player` and the director's `while (Player.IsAlive())` guard "just work") +
    reassign `PlayerCreature` + `ResetBattleState()` + re-apply **that creature's own** `CarriedStatus` (same as the
    battle-start entry-status path) + emit `CreatureSwitchedIn` + `PartyUpdated`. The replacement **does not act**
    the turn it enters (the turn already resolved) and takes **no** end-of-turn DoT that turn (freshly reset) —
    canonical Gen 1; it acts normally next turn, and the enemy gets **no** free hit.
  - **Input seam.** `IBattleInput.ChooseSwitchInAsync(SwitchInContext) -> int` (index of the chosen live member),
    with a **default** that returns the first live bench member — so `AutoSelectInput` / the AI / headless tests
    never stall and never send in a fainted mon. `SignalRInput` adds the TCS handshake (mirrors the mid-battle
    `ChooseMoveToForgetAsync` and the `ChooseAcquisitionAsync`/`ChooseLeadAsync` prompts); `Cancel()` faults it on
    disconnect. Called from **inside `Battle`** via `_playerInput` (like the move/forget prompts), not from a
    `RunEvent`. A stale / out-of-range / **dead** pick falls back to the first live member (never strands, never
    sends in a fainted creature).
  - **Events + wire (mind the recurring web-event field-projection gap — memory `web_event_field_projection_gap`):**
    two new `BattleEvent`s, each needing its `SignalRBattleEventEmitter` projection **and** a field-level
    `WebEventContractTests` guard — `SwitchInOffered(PartyMemberView[] party, string faintedName)` (client raises the
    forced modal; reuses `PartyProjection.Snapshot`) and `CreatureSwitchedIn(name, speciesId, hp, maxHp, status)`
    (client swaps the canvas sprite + nameplate and logs "… was sent out!"), plus the existing `PartyUpdated`
    snapshot. Named `CreatureSwitchedIn` to align with In-Combat Switching's planned `CreatureSwitchedOut/In` (the
    "switched out" here **is** the `CreatureFainted` already emitted). `BattleHub.RespondSwitchIn(int)` completes the
    TCS; `GameSessionManager` routes it.
  - **Frontend — provisional-pending-refinement (flag per `feedback_plan_durability_and_iteration`).** Shape:
    `timeline.ts` arms `SwitchInOffered` (raise modal / pause) + `CreatureSwitchedIn` (sprite-swap + nameplate + log)
    + `PartyUpdated`; `battleReducer.ts` sets a forced-switch-pending flag (gates the modal) and updates the active
    nameplate/sprite/HP on switch-in; `useBattleHub.ts` adds `respondSwitchIn(index)`; a new **forced (non-closable)**
    `SwitchInModal` reuses `PartyStrip`/`AcquisitionModal` styling — live members selectable, fainted greyed &
    disabled; a Phaser `BridgeCommand` swaps the player sprite to the new species. Finalize the exact component split
    at implementation time.
  - **DoR #3 — gen-variable surface: none.** Forced faint-switch (a fainted mon is replaced; no free hit; no
    turn-order or partial-trap question — those are *voluntary*-switch concerns owned by In-Combat Switching) is
    generation-invariant. No `IBattleRules`/`ITypeChart`/`IStatCalculator` touched; satisfies `GENERATION_SEAMS.md`
    §5.0 trivially. Zero importer/DB change; transient (no `save.db`).
  - **DoR #4 — Gen-1 truth:** incoming resets **volatiles** (stat stages, confusion, Leech Seed, binding, …) but
    **keeps its own major status** (the carry model — status can't leak from the outgoing mon); replacement doesn't
    act the entry turn; enemy keeps its HP/status/stages. Post-win, `BattleRunEvent` captures `CarriedStatus` on
    `s.Player` = the (possibly switched-in) finisher; the fainted member stays at 0 HP on the bench until the next
    Poké Center `FullHeal` — and the Poké Center caps each biome **before** the between-biome lead choice, so a
    fainted member is always healed before it can be re-picked as lead.
    > ⚠️ **This bullet previously pinned two rules that were WRONG** — "XP/Stat-Exp to the finisher only … the DoR's
    > *only the lead earns XP (no Exp Share)* … **not** a deviation" and an evolution gate. Both were invented by
    > this plan, not by the domain, and `requirements-review` returned MET because the code faithfully matched the
    > plan. Corrected by the user 2026-07-15, **resolved 2026-07-18** → see this file →
    > *Switched-in creature is the active creature*. Kept visible rather than silently deleted: the wrong pin is why the defect shipped.
  - **DoR #6 — tests must assert:** (Battle) active faints + live bench ⇒ chosen member sent in, **enemy state
    preserved**, loop continues; active faints + no live bench ⇒ loss; incoming `BattleState` reset + its own
    `CarriedStatus` applied (**status-no-leak** from the outgoing); incoming **doesn't act** its entry turn;
    stale/out-of-range/**dead** pick ⇒ fallback to first live member; **double-faint semantics unchanged**. (Director)
    run continues past a lead faint with a live bench and **ends when the whole party is down**; `RunState.Player`
    tracks the switched-in creature; post-win capture on the finisher. (Wire) `SwitchInOffered` + `CreatureSwitchedIn`
    **field-level** projection guards. (Vitest) reducer switch-in transition + timeline arms. (E2E, opportunistic) a
    seeded run: lead faints → forced modal → pick a replacement → battle continues.
  - **DoR #7 — dependencies:** builds directly on Stages 1a–2 (the `Party`, carry model, and acquisition/lead wire
    precedents). Independent of `save.db`. It is the prerequisite for **In-Combat Switching** (Battle-holds-party).

**DoR #6 — quirks the tests must assert:** fought-only guardrail (never offer an un-fought species; set resets on
biome change ✅ done); cadence + **never a dead offer** when the fought pool is empty; roster cap 6 + party-full
swap; **decline is a sequencing no-op** (`RunDirector` order test); each new offer event **field-level** projects
over SignalR (field guard, not just the type-map test); lead-swap reassigns the active creature deterministically;
whole-party heal ✅ done; (Stage 2) boss-catch chance + boss into party while win XP/reward still applied;
(Stage 3) forced-switch when the bench has a live creature vs. run-loss when it doesn't. **DoR #4 (Gen-1 truth):**
party size 6; **every creature that levelled shares in evolution, and the whole living party shares in XP/Stat-Exp**
(see this file → *Switched-in creature is the active creature*, resolved 2026-07-18 — the earlier "only the lead earns XP (no
Exp Share)" pin was wrong; the eventual fix was the **Innate Party XP Share**, a deliberate deviation from the
literal Gen-1 participant split, not a re-implementation of it); major status persists on benched creatures per
the carry model.

**Out of scope this phase:** the in-battle Poké Ball throw + `BallItemEffect` + catch-rate-vs-HP formula (stays
in `TODO.md`'s Catch cluster); `save.db`/`PlayerDbContext` persistence + cross-run meta-progression; the **Exp.
Share / Exp. All item** (a held item that pays a *non-participant* — distinct from the innate party-wide XP share
that shipped 2026-07-18, see this file → *Switched-in creature is the active creature*). *(Revive, which needed a
fainted-but-revivable party member, shipped 2026-07-19 on top of this stage's `Party` — see this file →
Revive Items. Voluntary in-battle switching — its own planned core feature at the time — shipped 2026-07-25 as
**In-Combat Switching**; see this file.)*

---

## Move-menu strength cue + attack-grid polish (QoL) ✅ DONE (2026-07-18)

`/plan`ned and built the same session. The FIGHT menu already surfaced name, PP, type badge, the STAB tag and
the ×N effectiveness pill, but nothing conveyed a move's raw power — a neutral Tackle (35) and a neutral Hyper
Beam (150) read alike. Added a base-power strength cue for damaging moves.

**Design decisions locked with the user:**
- **"Strength" = the move's raw Gen-1 base power** (static per move), *not* an effective/combined value — the
  player keeps reading it against the separate STAB / ×N pills. This keeps every gen-variable rule (the STAB
  ×1.5, the type chart) engine-side; the client receives only a plain data number.
- **Rendered as a numeric pill, colour-graded on a cool→hot ramp** (steel `#45525f` → blue `#3f6fa3` → indigo
  `#7159c9` → magenta-ember `#b5468a`) so relative strength reads at a glance. The ramp is deliberately
  **distinct from the effectiveness pill's green/amber/red** (which means *matchup*, not power) so the two are
  never confused. Placed beside the type badge (lower-left), leaving the ×N pill's bottom-right corner clear.
  Tier thresholds (`<50` weak / `50–79` mid / `80–109` strong / `≥110` max) are a pure display bucketing.

**Gen-variability:** base power is **move data**, already imported Gen-1-pinned via the importer's `past_values`
(the same `Base.BaseDamage` the STAB condition reads). No runtime gen-constant, no importer change — pure
projection. Fixed-damage / status moves (`BaseDamage 0`) carry no power → no pill (the "no cue" rule STAB/Eff
already follow).

**Data vs runtime:** runtime only. One new `Power` field on `MoveInfo` (`Combat/BattleEvents.cs`), populated in
`Combat/Battle.cs`'s projection from `m.Base.BaseDamage`; **added to the hand-written SignalR projection**
(`SignalRBattleEventEmitter.cs` — this was the one real trap: the projection silently dropped the new field, so
a dev screenshot showed no pill until it was added, and a `WebEventContractTests` field guard now pins it);
mirrored as `power?: number` on the TS `MoveInfo`; the tier→class helper lives in a pure module
`src/battle/movePower.ts` (imported by `BattleScreen.tsx`'s `MoveMenu`).

**Coverage:** `MoveInfoPowerTests` (engine projects base power; fixed-damage move → 0), the
`TurnStarted_MoveProjection_CarriesPower` wire guard, `movePower.test.ts` (tier bucketing + no-pill boundaries),
and a `battle-ui-cues.spec.ts` E2E asserting the pill + tier colour reach the DOM in a real battle (mirroring the
STAB render-layer spec — this cue hit the same projection failure mode). Grid-polish beyond the pill was deferred
as non-blocking visual iteration.

## Innate Party XP Share (roguelite Exp-All) ✅ DONE (2026-07-18)

`/plan`ned and built the same session. Closes the XP/Stat-Exp half of the **Switched-in creature is the active
creature** open defect (then in TODO.md, user ruling 2026-07-15) — not by implementing Gen 1's participant split, but by
**superseding** it with a deliberate roguelite deviation the user chose instead. The defect's *evolution* half was
fixed in the same change. See *Switched-in creature is the active creature* (top of this file) for the closing
record of that defect (evolution fixed, XP/Stat-Exp superseded, residual sweep closed 2026-09-20).

**Design decisions locked with the user this session:**
- **Split model = active full + bench a share**, not Gen 1's participant split and not a flat full-to-all. New
  `RunRules.BenchXpShare` dial (`Combat/RunRules.cs`, default `0.0` = off/no-op — every existing direct-`Battle`
  caller and test is unaffected), set to `0.5` in the live web run (`creaturegame.Web/Battle/GameSessionManager.cs`
  `RunTuning`). A roguelite game-balance knob, deliberately kept **outside** the Gen-1 `IBattleRules` seam — same
  separation as the existing XP-curve deviation (`RunRules.XpMultiplierForLevel`, see `GENERATION_SEAMS.md`).
- **Fainted bench members are excluded** — a fainted participant earns nothing, per Gen 1. "Fainted" here is
  the *current HP state* (`Creature.IsAlive()`, HP > 0, checked at award time), so it also excludes a member left
  KO'd from an earlier unhealed encounter — a deliberate roguelite reading, slightly broader than the literal
  Gen-1 "fainted during this battle" rule (an unhealed KO'd creature shouldn't passively train).
- **Shares both XP and Stat-Exp.** Stat-Exp is granted **in full** to each living member (it's a coarse, capped
  accumulator already — not fractionalised like XP).
- **Bench level-ups are surfaced and overtly attributed**, not silent — each carries the levelling creature's name
  so the player can tell which party member just grew, distinct from the active creature's own level-up panel.

**Implementation:**
- `Combat/Battle.cs` — after the active creature is paid in full (unchanged Gen-1 award), a new private
  `ShareExperienceWithBenchAsync(int activeAward)` pays every **living** bench member
  `floor(activeAward × RunRules.BenchXpShare)` XP + full Stat-Exp, then runs the same level-up + move-learn loop
  used for the active creature. No-op without a party or with a zero share (a direct single-creature `Battle` is
  provably unaffected).

> **Bugfix, 2026-08-23.** Bench XP was silent (no per-member `ExperienceGained`) until it produced a level-up, so
> the battle text log never named a bench member that gained XP without also levelling. `Battle.cs` now emits an
> attributed `ExperienceGained(member.Name, share, OnBench: true)` per living bench member — same convention as a
> switched-out participant's award (`Participation XP`, above) — so the log names every party member that gained
> XP this battle, not just whoever was on the field. `LeveledUp` attribution is unchanged. See
> `tests/creaturegame.Tests/Unit/PartyExpShareTests.cs` and `docs/STATE_MODEL.md`.
- `Combat/BattleEvents.cs` — `LeveledUp` gained a trailing `bool OnBench = false` so the client can tell a
  bench level-up from the active creature's and render an attributed panel without moving the active nameplate.
- `Combat/RunEvents/BattleRunEvent.cs` — replaced the single starting-lead `levelBefore` local +
  `ReferenceEquals(active, player)` evolution gate with a **per-party pre-battle level snapshot** (`preLevel`, one
  entry per party member) and a new `EvolutionOrder` helper; **every** creature that levelled this battle now
  evolves — active, forced switch-in, or bench — active-first then roster order. This is the fix for the
  defect's evolution half; the old `ReferenceEquals` gate and its "KNOWN DEFECT" comment are gone from this file.
- Web: `SignalRBattleEventEmitter` projects `OnBench`; `timeline.ts` branches on it (bench = attributed panel +
  fanfare, no `LEVELED_UP`/`XP_SET` on the active nameplate); `battleReducer`'s `LevelUpPanel` + `SHOW_LEVEL_UP`
  now carry `creatureName`; `BattleScreen.tsx` renders the name in the panel; `MoveReplacementModal`'s confirm
  step is named too.
- Tests: new `tests/creaturegame.Tests/Unit/PartyExpShareTests.cs` (3 cases — bench share applied/withheld from
  the fainted/zero-share no-op), a new bench-path case in `timeline.test.ts`, an updated `battleReducer.test.ts`
  fixture, and `BattleScenario` gained `.Party()`/`.RunRules()` builders for this and future party-aware tests.
  Full suite green.

**Why this is not "the Gen 1 participant split" (do not re-file as such):** Gen 1 divides one Exp/Stat-Exp pool
among only the creatures that were **sent out** and did not faint. The Innate Party XP Share instead pays the
active creature in full and *additionally* shares a fraction with the **whole living bench**, whether or not it
was ever sent out — a wider, more generous, always-on Exp-All-style grant. **At the time this shipped (2026-07-18)**
there was no observable conflict with the "switched-in creature is the active creature" requirement: voluntary
switching wasn't implemented yet, and a forced switch always leaves the outgoing lead fainted (excluded from any
share anyway), so the only "switched-in" case that existed — the finisher — was simply the active creature, paid
in full, exactly as before this change. **The divergence became real once voluntary switching shipped, by
design:** since **In-Combat Switching** (`TODO_ARCHIVE.md`, above), a creature that fought part of a battle and
was then swapped out *while still alive* earns only the flat `BenchXpShare` — the same as a bench member that
never entered — rather than a participation-weighted share. **In-Combat Switching** treated that as a decision
already made here, not a bug to re-open.

> **Superseded 2026-07-26, resolved 2026-07-27.** With voluntary switching actually shipped, the user reversed it:
> *"a pokemon that was actively involved in a battle should receive equal xp to any other active pokemon."* The
> behaviour above was a known defect, not an intended divergence, until the Gen 1 participation split fixed it —
> the award now divides evenly among live participants, and `BenchXpShare` pays only never-deployed members. See
> **Participation XP — a creature that fought earns a full share**, above.

**Docs:** the deviation is written into `docs/GENERATION_SEAMS.md` (alongside the XP-curve deviation) and the
party-wide XP/evolution invariant into `docs/STATE_MODEL.md` (the party-wide end-of-battle effects section) as a
documented fact for future `requirements-review` runs to cite, per the *plan-asserted domain facts are claims* lesson.

---

## Difficulty easing — weak wild encounters + Quick Heal reward ✅ DONE (2026-07-12)

Playtest feedback: the run was overall too hard, and the player wanted an on-the-spot heal among the reward
options. Two run-layer tuning changes (no battle-seam touch; no importer/DB change):

- **Weak wild encounters.** A plain `Normal`-tier wild encounter now rolls the existing **Weak** archetype vs
  **Medium** ~50/50 on the run RNG (`EnemyArchetypes.For(tier, rng)`, wired at `GameSessionManager`). The two
  are **undifferentiated to the player** — the node kind / tier / encounter-map reveal / banner are unchanged;
  only the built enemy's levers differ. *Acceptance:* wild fights vary in strength while presenting identically.
- **Quick Heal reward (smart-random).** A new `HealRewardOption` appears among the pick-one-of-N reward options,
  offered only when the creature has something to restore (hurt / statused / low PP) — **never a dead option** —
  at a base chance lifted by how badly it's needed. When picked it restores only the
  applicable components — a random slice of missing HP (≤ missing), cure status, top non-full PP (Elixir-style)
  — reusing the gen-invariant heal primitives + events (`Healed` / `StatusCleared` / `PpRestored`). Policy in
  the web `RewardCalculator.TryRollHeal`; application in core `RewardResolution.ApplyHeal`. **Boss nodes are
  exempt** (their reward stays elevated, and the post-Boss Poké Center heals anyway). *Acceptance:* a Quick Heal
  option shows up in reward choices when useful (never on Boss nodes) and, when picked, heals the applicable
  HP/status/PP.

**Deferred (considered, not done this pass):** lowering Elite frequency and the foe level-scaling ceiling —
revisit after re-playtest if the weak-encounter mix alone doesn't ease it enough.

---

## Encounter Map — Slay-the-Spire-style route overlay ✅ FEATURE COMPLETE (2026-07-11)

The run made **visible**: a full-screen dark-fantasy overworld overlay showing the region as a node map — biomes
as waypoints wired by their `Neighbours`, the charted route traced through them, and the current biome's node
ladder revealed inline (wild / elite / treasure / shop / mystery … → **Boss** apex, capped by a synthesized Poké
Center rest). Overwhelmingly a **presentation** feature over existing run state plus a few additive events; no
importer change, no DB migration, no battle seam. `/plan` design pass 2026-07-10; sub-decisions ratified with the
user the same day. **All five build phases shipped:**

1. ✅ **Reveal plumbing (backend), 2026-07-10** — `RegionMapRevealed` (playable subset + neighbour edges,
   filtered to the sent subset), `BiomeNodePlanRevealed` (the seeded `BiomeNodePlan`, emitted in `RunDirector.Apply`
   on the biome-choice outcome), and `RunNodeEntered` for **every** node incl. wild (one uniform pin-advance
   signal), each with its `SignalRBattleEventEmitter` projection + field-level `WebEventContractTests` guard. A
   `RunDirector` test proved the reveal is a **sequencing no-op** (the emitted event order is unchanged).
2. ✅ **Current-biome ladder overlay (frontend), 2026-07-10** — the reveal events accumulate into reducer state
   (region graph → route trace → node ladder → pin index); an `EncounterLadder` draws the vertical ladder (icons
   per kind, done/current/upcoming state, "you are here" pin), synthesizing the terminal Poké Center rest
   client-side (it's implied by the model, not a plan node). Live-verified end-to-end.
3. ✅ **Region graph + map-based route choice, 2026-07-10** — authored 2-D coords on the 18 Kanto biomes; the
   between-biome route pick now happens **on the map** (click a highlighted neighbour waypoint → existing
   `chooseBiome`), folding in and replacing the old `BiomeChoiceModal`.
4. ✅ **Polish, 2026-07-10** — a11y (the route choice focuses the first offered waypoint on open; ARIA labels),
   auto-peek + fade at each transition, the Map toggle to reopen, theme-aware type-coloured waypoints.
5. ✅ **Visual overhaul (full-screen dark-fantasy overworld), 2026-07-11** — the corner map was too small; the
   pinned view became a full-screen overworld with a painterly territory layer (type-colour glow + motif),
   neighbour edges as gradient-blended drawn paths, and the ladder as a side panel.

**Feature complete** — ships all four phases + the visual overhaul. Any future work is net-new (e.g. the map as
the persistent run screen). **Follow-up (deferred, user-approved 2026-07-11 — "procedural now, real art later"):**
replace the procedural type-colour+motif territories with **real painted per-biome scenery** (forest/cave/shore
illustrations); needs an image-asset pipeline (store under `ClientApp/public`), with the current `.region-territory`
layer as the drop-in seam. Low priority — the procedural look reads clearly on its own.

---

## Browser-Based UI Testing — seed plumbing, spec-rot recovery & the flakiness pass ✅ DONE (2026-07-05 → 2026-07-08)

The four completed items from *Browser-Based UI Testing (Playwright)* in `TODO.md`, moved here 2026-07-26 so
that section holds active work only. The **seed-≠-determinism** lesson these taught is standing guidance, not a
finished task, so it stays in `TODO.md` (and in `e2e/README.md`) rather than being archived with them.

**Seed plumbing (2026-07-05).** `StarterSelection` forwards an optional `?seed=<int>` URL param into the
`/start` request (the backend already accepted `Seed`), so an E2E can pin a repeatable run. `?e2e=1` still sets
test mode. react-router drops the query on nav from the title, so seeded specs land directly on
`/select?seed=…`. This is the plumbing every later deep-state spec is built on.

**Run Economy reward-modal E2E (2026-07-05).** Closed the known live-verification gap — the reward modal and
the gold credit observed in a browser, not just at the unit/integration layer. Since superseded by the
pick-1-of-3 `RewardChoiceModal` rework; the current spec is `reward-drop.spec.ts` and the accurate record lives
in this file under **"Reward Choice — pick-1-of-3 rarity rewards"** (E2E note).

**E2E harness recovered from spec-rot (2026-07-05).** The suite was fully red for two unrelated reasons:
**biome mode (Phase 3b-2)** added an opening route-choice modal that blocked before every battle (the
`startBattle` helper didn't answer it), and the **Run Economy** starting bag stopped seeding `BattleStatBoost`
items. Fixed `startBattle` to pick the opening biome (`chooseBiomeIfPresent`); fixed `battle.spec` (the first
log line is now the biome banner, not the VS line); removed the two `item-use` specs, since X ATTACK /
GUARD SPEC are no longer battle-1 obtainable — the item-effect logic stays covered by `ItemEffectTests` and bag
grouping by `bag.test.ts`.

**Stabilise inter-test E2E flakiness — a seed-determinism pass (2026-07-08).** `startBattle` gained an optional
`seed` param: when given it lands directly on `/select?e2e=1&seed=…` (the `reward-drop.spec` pattern; the level
slider lives on that screen, so a custom `level` still works), pinning the whole run — enemy, DVs, moves, biome
offer, every battle roll, AI choice. Converted the flaky coin-flip specs to seed 1: `battle-ui-cues` +
`stat-stage` (seeded `startBattle`), `status` (same treatment), and `level-up` (both tests: the `reachLog`
restart loop replaced with seeded `startBattle` + a new `playToLevelUp` helper that stops at the level-up line
*without* dismissing the reward modal the test asserts). `reachLog` stayed for `battle`/`endless-chain`/
`learnset` — not flaky, and their retry keeps them reliable. **Verified:** full `npm run test:e2e` green across
3 consecutive runs, `retries: 0`, with the converted specs running in seconds instead of coin-flip minutes.

---

## Reward Choice — pick-1-of-3 rarity rewards ✅ DONE (2026-07-07)

Commit `1a9f6eb`. Turns every rolled reward from a silent random grant into a **player choice of three** — two
rarity-rolled items **or** a fatter ₽ bag — replacing the old inverse-cost auto-drop (which over-favoured the
flat 200g status cures: ~56% of item drops were single-status cures). Rarer = more expensive, plus agency and
an escape hatch (take gold when neither item fits). All gates green; verified live in a browser.

**Two decisions locked with the user (2026-07-06):** (1) **every** rolled reward presents the modal — wild wins
too, still gated by the ~85% `BattleDropChance` so a no-roll win stays instant; (2) **4-tier rarity**
(`Common / Uncommon / Rare / Epic`), roll table biased upward by node `EncounterTier` (Elite/Boss) and run depth,
so deep Boss nodes can offer two Rares.

**Rarity model (web-layer `RewardCalculator`, provisional).** Roll a rarity per option, then pick an item
uniformly within that rarity's cost band over the real catalog: Common ≤400 · Uncommon 401–1200 · Rare
1201–2500 · Epic >2500. Placeholder weights (sum 100), lifted by tier + per-depth nudge: Wild `C60/U30/R9/E1` →
Elite `C45/U35/R17/E3` → Boss `C30/U35/R25/E10`. The three options: Item A (rarity-rolled), Item B (distinct
from A, cross-band fallback if the pool can't yield a second), ₽ Bag (`×2 × rarityFactor`, scaled to the better
item so passing up a Rare pays more). **Boss nodes** are the premium node — skewed hardest to Rare/Epic, a
second category-bias lever up-weighting `Healing`/`PpRestore` (and `Revive` once functional) over
`BattleStatBoost`, a guaranteed drop (ignore the whiff), and a fatter bag.

**Architecture (mirrors the biome route-choice pattern end-to-end).** Core (`creaturegame.Combat`): gen-agnostic
`RewardChoice`/`RewardOption`/`RewardRarity` vocabulary + `RewardChoiceOffered` event (the pick is announced by
reusing `RewardGranted`, like `BiomeEntered`); `IBattleInput.ChooseRewardAsync(RewardChoiceContext)` → picked
index (default 0, so headless/AI/test runs auto-pilot); the shared `RewardResolution` offer→pick→apply→
`RewardGranted` helper; supplier return type `RunReward` → `RewardChoice`; `GrantBattleReward` becomes a
**blocking** choice event. Wire: `SignalRInput.ChooseRewardAsync` TCS handshake + `BattleHub.ChooseReward` +
`RewardChoiceOffered` emitter projection + field-level guard (the recurring *web event field-projection gap*).
Frontend: 3-card rarity-coloured `RewardChoiceModal` (reuses the biome-modal shell), `SHOW/HIDE_REWARD_CHOICE`
reducer actions + `rewardChoice` state, `timeline.ts` arm, `chooseReward(index)` in `useBattleHub` (removed the
dead auto-ack). E2E: reworked `reward-drop.spec.ts` to drive the choice modal; a shared
`dismissRewardChoiceIfPresent` helper wired into the play loop + `startBattle` (also fixed 3 specs the new
blocking modal had broken).

**⚠ Provisional tuning knobs (retune by playtest, none blocks the feature):** `BattleDropChance` (0.85 — may
want lowering now a wild win can pop a modal); the rarity weight tables + depth-lift; the Boss category-bias
weights; the gold-bag `×2 × rarityFactor` formula; whether Treasure keeps a multi-item feel. **Revive** stays
out of the live pool (dead loot: `ItemEffects.For(Revive)` → null) but its Boss category-bias arm is written and
dormant — auto-joins the moment the Catch/party layer makes Revive usable.

---

## Reward Visibility & XP Pacing ✅ DONE (2026-07-05)

Commit `5e1f770`. Compelling-rewards pass — boost reward *amount* and *visibility*.

- **XP boost (soft level-aware curve).** New **`RunRules`** — a roguelite "game-balance dials" bag kept
  **separate from the Gen-1 `IBattleRules` seam** (which stays untouched) — carries a level-aware XP curve,
  threaded `GameSessionManager → RunDirector → BattleRunEvent → Battle` and applied to the pure Gen-1 award
  (`floor(baseExp × level / 7)`) at faint time. `RunRules.Default` is a 1.0 no-op (all existing callers/tests =
  pure Gen 1); the web run passes a linear ramp `XpMultiplierEarly = 1.5` (L1) → `XpMultiplierLate = 4.5`
  (L100), ~3× around the default L50. Design target: a biome (~4–6 encounters) ≈ **0.8–1.5 levels** across the
  5–100 range — a playtest goal, not a tested invariant (`RunRulesTests` pins curve *shape*, not pacing). The two
  anchors are the tuning dials (slider-ready), provisional. Elite/Boss get the **Gen-1 trainer ×1.5** XP bonus
  (applied in the seam via `CalculateXpAwarded(…, trainerOwned)`, wired by tier in `BattleRunEvent`), stacking on
  the curve so a typical biome trends to the upper end of the band — intended.
- **Drop hover.** Battle-win drops now raise a transient floating loot toast (gold + items) over the field for
  ~2.8 s (`DROP_TOAST_MS`) — inline, non-blocking, `pointer-events: none`, auto-dismissed — in addition to the
  gold-HUD bump + battle-chat line. Reuses existing `RewardGranted` fields (no new wire projection).
  Treasure/Mystery keep their blocking modal.

---

## Run Economy — gold, item rewards, transient bag & Treasure/Mystery nodes ✅ DONE (2026-07-02)

The economy slice of the deferred *Item Acquisition* cluster, `/plan`ned with the user (approved 2026-07-01) and
built in three phases. **Beating a Pokémon can drop gold and/or items; Treasure/Mystery nodes give real rewards;
the run bag is now earned** (a curated modest start that grows through play). Commits `ea41531` (A/B) + `7d9afc5`
(C). **Follow-up — the Shop node (spend-gold purchase modal) — shipped 2026-07-09; see the end of this section.** 1267 tests green.

**Locked design.** Rewards are *generous but skewed* (a low amount almost always, a high amount rare); gold sized
like Gen 1 trainer prize money (`base × foe level × tier`). Gold + bag are **per-run transient** (lost on death,
no `save.db`) — gold modeled like the transient `Bag`, external to `RunState` so `chooseNextEvent` never reads it.
**Guardrail:** reward *policy* (drop rates / gold curve / item eligibility) is run-layer roguelite tuning (same
class as `EncounterFactory.ScaleWildLevel`, **not** a battle seam). The core stays generation/data-agnostic — it
defines reward *types + state + event + where they apply* and consumes an **injected reward supplier** (same
pattern as `enemySupplier`/`checkEvolution`); the concrete policy + item-catalog lookup live in the web layer.

**Phase A — Core (`creaturegame`), generation-agnostic.** `Items/Wallet.cs` (transient per-run gold, mirrors
`Bag`). `Combat/RunLoop.cs` reward vocabulary — `RewardedItem`, `RunReward` (+ `Empty`), `RewardContext(RunNodeKind
Source, EnemyLevel, Depth)`. `Combat/BattleEvents.cs` `RewardGranted(Source, Gold, GoldTotal, ItemNames)`.
`Combat/IBattleInput.cs` default-non-blocking `AcknowledgeRewardAsync` + `RewardAckContext`. `Combat/RunDirector.cs`
ctor gains `Wallet?` + `rewardSupplier` (default = a **no-RNG-draw** `RunReward.Empty` lambda, so seeded runs
without a supplier are byte-identical); `BattleRunEvent.GrantBattleReward` (inline/non-blocking after
`BattlesWon++`, only on a genuine win); new `RewardRunEvent` replaces the stub for Treasure/Mystery (roll → apply
to wallet+bag → emit → **await ack**). Shop keeps its `InteractionStubEvent`.

**Phase B — Web (`creaturegame.Web`), the policy layer.** `Battle/RewardCalculator.cs` (`internal static`, unit-
tested like `ScaleWildLevel`): gold `base × level × skew` (min-of-two-uniforms, low-biased); items weighted by
inverse `Item.Cost`; eligibility = `Healing`/`StatusCure`/`PpRestore`/`BattleStatBoost` (mirrors `ItemEffects`,
excludes Ball/Revive dead-loot); `RollTreasureReward` (guaranteed gold + ≥1 item) / `RollMysteryReward`
(wildcard). `EncounterFactory.BuildStartingBag` (curated cheapest-of-category loadout) replaces the old
`TestBagQuantityEach = 20` seed; `BuildRewardSupplier` closes over the usable subset. `Wallet` threaded through
`RunSetup`/`GameSessionManager`/`SignalRInput`/`BattleHub`; `RewardGranted` wire projection; `GET {gameId}/gold`.

**Phase C — Frontend (`ClientApp/src`).** `timeline.ts` `SET_GOLD`/`SHOW_REWARD`/`HIDE_REWARD`; `RewardGranted`
bumps the gold HUD + logs always, raises the modal only for Treasure/Mystery. `useBattleHub.ts` gold + reward
state, `acknowledgeReward()` (mirrors `respondRecovery`), `/gold` hydrate on load + reconnect. `BattleScreen.tsx`
inline `RewardModal` + run-scoped gold HUD. **The A/B web-path gate** (`GateBlockingRewardNodes`, which remapped
the blocking Treasure/Mystery nodes to wild battles while the client couldn't answer the ack) was **removed** here
now that `acknowledgeReward()` is wired — those nodes run at the full core distribution.

**Audit (A/B).** `/audit` → seam-reviewer **PASS-WITH-ADVISORIES**: no seam breaks; reward policy confirmed
web-side; default no-draw supplier preserves seeded-run RNG. The two advisories (the live Treasure/Mystery
deadlock → fixed by the Phase-C ack + interim gate; `RollGold` tuning constants documented as provisional) are
both resolved. Phase C touched no battle seam, so no separate audit.

**Recurring lesson (memory `feedback_hang_is_a_real_signal`):** a "hanging" test suite here means an infinite-run
test, not a broken harness — every `RunDirector.RunAsync()` test needs a guaranteed faint (a dead-end biome +
constant-pushover supplier loops forever; only a *battle* node can end a run).

**Follow-up — the Shop node ✅ DONE (2026-07-09).** A between-encounter shop that **spends** the transient
`Wallet`. `ShopRunEvent` **replaced** the Phase-A `InteractionStubEvent` (the "Shop keeps its `InteractionStubEvent`"
note above was the 2026-07-02 state) and rolls a per-visit, run-scaled stock via the web-layer `ShopCalculator`
(rarity-derived prices — *not* the unaffordable Gen 1 `Item.Cost`), emits a blocking `ShopOffered`, then runs an
iterative buy loop (`ChooseShopActionAsync` → buy/leave) charging the `Wallet` and filling the `Bag`. Full stack:
core event + `IBattleInput`/`SignalRInput` handshake + `BattleHub.BuyShopItem`/`LeaveShop` +
`SignalRBattleEventEmitter` projection + a React shop modal (`BattleScreen`). Buy-only MVP — selling / restock /
persistence remain out of scope (persistence rides the deferred `save.db` layer). Two refinements from review: the
shop is **affordability-gated** (a biome keeps a Shop node only when the wallet clears `ShopCalculator.MinItemPrice`
at biome entry — no dead 0₽ shop, so the opening node is never a shop), and purchases respect the Gen 1
**99-per-slot** `Bag` ceiling (a buy that would overfill is refused before charging). Covered by `RunDirectorNodeTests`
(buy/leave/no-op/headless/gate/99-cap), `ShopCalculatorTests` (pricing shape + seed), `BagTests` (99-cap),
`WebEventContractTests` (wire projection), Vitest (`timeline` + `battleReducer`), and a Playwright `shop.spec`
(earn gold → buy at a shop).

---

## Encounter Logic (roguelite run layer) ✅ DONE (2026-06-27 → 2026-06-28)

The roguelite **encounter layer** — *what the player faces, how the run is shaped, and the eligibility
guardrail acquisition will ride* — designed with the user (`/plan`, 2026-06-27, `ENCOUNTER_DESIGN.md`) and built
in reviewable phases. The run is now a **route through a graph of themed biomes**, each biome a sequence of
varied nodes capped by a Boss, playable end-to-end through the browser. **Phase 4 (acquisition channels — boss
catch + themed draft)** stays live in `TODO.md` as the bridge into the *Item Acquisition · Bag Persistence ·
Catch* cluster; everything below is the implemented §1–§3 of `ENCOUNTER_DESIGN.md`.

**Locked design (`/plan`, §1–§7).** A run is a **graph of type-themed biomes** under a regional origin (Kanto
first). The biome **type theme** is the cascade root: it drives the type-filtered encounter pool, which *is* the
**fought-only** acquisition guardrail. Enemy strength is an **`IEnemyArchetype`** seam (Weak/Medium/Strong/Boss)
composing existing levers (moveset quality, DV quality, BST band, level); biome **depth** sets the baseline band
and tier modulates it. Two **gated** acquisition channels (deferred to Phase 4): boss catch + themed draft. All
node kinds are `IRunEvent`s sequenced by the single `chooseNextEvent` (`BattleRunner` → `RunDirector`, per
`GAME_LOOP.md §3`).

**Phase 1 — Biome model + type-filtered pool (2026-06-27).** `creaturegame/Creatures/Biome.cs`: `Region` enum
(the multi-gen axis) + `BiomeDefinition` (Types + Neighbours, `Contains` = either-type match) + static `Biomes`
registry (verified 18-biome Kanto roster, all 15 Gen 1 types homed in 2–3 biomes each; `For`/`Playable` — empty
biomes never generate). `EncounterSelector.PickByBst` gained an optional biome filter with **in-theme
nearest-BST widening** (theme never broken). `CreateEnemyAsync` restricts to **wild-available** species (`"Wild"`
`GameAvailability`, full-dex fallback) + an optional biome param. Pins: `BiomeTests` (coverage/spread/graph
symmetry+connectivity/membership/`Playable`), `EncounterSelectorTests` biome cases, wild-only pin. Seam review
PASS; 1094/1094. (`ENCOUNTER_DESIGN.md §2`.)

**Phase 2 — `IEnemyArchetype` tiers + depth-scaled bands (2026-06-28).** Built 2a–2d:
- **2a — real TM/HM learnability:** `LearnMethod{LevelUp,Machine}` + `Method` on `PokemonLearnset`; migration
  `AddLearnsetMethod`; `LearnsetMapper` keeps machine rows; full re-import → `pokemon.db` carries 2,860 Machine
  rows across 145 species + 989 level-up rows. All level-up paths filter `Method == LevelUp`.
- **2b — `DvQuality{Poor,Average,High,Perfect}` seam** on `IStatCalculator.RandomiseDvs` (no-arg overload
  dropped, always explicit); `Gen1StatCalculator` maps the intents (Perfect=15 fixed, High 8–15, Poor 0–7,
  Average 0–15). Both callers pass `Average` (behaviour-preserving).
- **2c — depth-scaled bands:** `ScaleTargetBst(playerBst, depth)=playerBst+depth×10` + `ScaleWildLevel` depth
  lift ([50,80]%→~[90,120]%); `CreateEnemyAsync(depth)`; supplier `Func<Creature,int,Task<Creature>>` threaded
  `battlesWon`. Behaviour-preserving at depth 0.
- **2d — `IEnemyArchetype`/`EnemyTierSpec`** + Weak/Medium/Strong/Boss singletons (Default=Medium), each
  shifting the depth baseline; `LearnsetMoveSelector` gained `TmEnhanced` (best species-legal incl. TM/HM) +
  `Optimal` (best of any move) — deterministic top-N by a shared `MoveScore`, no level gate — and a `maxMoves`
  cap. All-tiers seed reproducibility pinned. Seam reviews PASS; 1111/1111. (`ENCOUNTER_DESIGN.md §3`.)
- **Deferred (§3.6):** Stat-Exp lever; the Boss out-class-the-player ceiling.

**Phase 3 — Biome graph + `RunDirector` + node bones (2026-06-28).** Built 3a–3c:
- **3a — event model / `RunDirector` graduation:** `RunLoop.cs` (`RunState`/`RunContext`/`Outcome`/`IRunEvent`) +
  `RunDirector` (renamed from `BattleRunner`) holding the single `chooseNextEvent`, with battle + Poké Center
  recovery as first-class events. Behaviour-preserving (endless chain identical). Seam review CLEAN.
- **3b — biome graph + map screen:** 3b-1 backend — `BiomeChoiceEvent` + `IBattleInput.ChooseBiomeAsync` seam;
  the run charts a route (region → choose biome → themed events capped by a Poké Center → choose a neighbour →
  repeat), threading the current biome into `CreateEnemyAsync`; `BiomeChoiceOffered`/`BiomeEntered` wire events.
  3b-2 activated it live — `CreatePlayerSetupAsync` computes `Biomes.Playable(Kanto, wildPool)` →
  `RunSetup.PlayableBiomes` → session → director; `SignalRInput.ChooseBiomeAsync` + `BattleHub.ChooseBiome` +
  the React `BiomeChoiceModal` (biome cards with type badges). Verified live.
- **3c — node-kind bones + tuned curve:** 3c-1 — a biome's route is a seeded `RunState.BiomeNodePlan` dispatched
  by `RunDirector.EventForNode`; six `RunNodeKind`s (wild/elite/boss battles + shop/treasure/mystery bones),
  each biome Boss-capped (§4). **Layering:** `IEnemyArchetype` is web-layer, so the core passes a
  generation-agnostic `EncounterTier {Normal,Elite,Boss}` through the supplier seam and the web maps it
  (`EnemyArchetypes.For` → Medium/Strong/Boss) — the same intent/mapping split as `DvQuality`.
  `InteractionStubEvent` bones emit a `RunNodeEntered` banner + advance the biome (`NodeVisitedOutcome`),
  behaviour later. `EventForNode`'s default arm throws (no silent mis-route). 3c-2 — tuned interior weights
  (Wild 70 / Elite 18 / Treasure 6 / Shop 4 / Mystery 2, independent per slot) + **biome-position depth**
  (`RunState.RunDepth` = nodes traversed, replacing `battlesWon` as the scaling axis; legacy chain unchanged).
  Pins: `RunDirectorBiomeTests`, `RunDirectorNodeTests`, `RunSetupBiomeTests`, `EnemyArchetypes.For`, Vitest
  banner/map arms. Seam reviews PASS. Verified live (map → themed encounter; shop + boss banners; boss is a
  tough optimal-moveset foe). 1132/1132 + Vitest 80/80. (`ENCOUNTER_DESIGN.md §5`/§3.2.)

**Run model (confirmed with the user):** region (Kanto) → player chooses a biome → ~3 themed nodes capped by a
Poké Center → choose the next biome (its neighbours; dead-end → any playable) → repeat until death.

---

## Item System ✅ DONE (2026-06-19 → 2026-06-20)

The full Gen 1 **Item System** — data import + use-in-battle — designed with the user (`/plan`, 2026-06-19)
and built in reviewable stages. Item use is playable end-to-end through the browser. **Still deferred** (moved to the *Item Acquisition ·
Bag Persistence · Catch* cluster in `TODO.md`): the Poké Ball / catch effect, real item acquisition, bag
persistence, and Revive/Max Revive (blocked on a party system).

**Locked design (`/plan`):** `items.db` + `ItemsDbContext` parallel to `moves.db`/`pokemon.db`; scope =
"anything usable *in battle*"; Gen 1 roster is a **hand-curated allowlist** (`ItemMapper.Gen1BattleItemNames`)
because PokeAPI has no Gen 1 item signal (no `/generation/1`, `game_indices` only reach Gen 3). `ItemAction`
priority **above any move** (Gen 1 items resolve first); `IItemEffect`/`ItemEffects` registry keyed by
`ItemCategory` (the item analogue of `IMoveEffect`); transient player-only `Bag`; additive
`IBattleInput.ChooseTurnActionAsync` seam (default delegates to `ChooseMoveAsync`, so AI/auto inputs untouched).

**Data import.** `Item` model + `ItemCategory` enum (Gen 1 gameplay numbers — heal amount, cured status,
revive %, PP restore, X-item boost — as **data on the row**, not a seam; ball catch-rate deliberately NOT
modelled, capture is a battle formula). `ItemsDbContext` + migration `DB/Migrations/Items`; `PokeApiItem` DTO
+ `ItemImport` + `ItemMapper` (pure mapping + roster, mirroring the `EvolutionImport`/`EvolutionMapper` split);
idempotent upsert; `Program.cs` step + `-- items` stage. `ItemService` read API. **Live import: 29 items**,
categories + numbers verified. `ItemSpriteDownloader` → `wwwroot/sprites/items/{id}.png` (idempotent, gitignored
like creature sprites); bag menu shows each sprite. Tests: `ItemImportTests` + `ItemsDbServiceTests`.

**Phase 1 — core engine.** `Bag` (`Items/Bag.cs`, ConcurrentDictionary id→qty), `ItemAction`
(`Combat/ItemAction.cs`), `IItemEffect`/`ItemEffects` + Heal/StatusCure/PpRestore/X-item
(`Combat/ItemEffects.cs`). Turn-loop integration in `Battle` (player builds move-or-item; `CanAct`/dead-target
guards scoped to `AttackAction` only — item use is legal while asleep); `ChooseTurnActionAsync` + `TurnChoice`
seam; `StatStages.Raise/Of` helper. Events `ItemUsed`/`PpRestored`/`ItemUseFailed` + SignalR projection +
timeline arms (`WebEventContractTests` forced the wire pre-UI). `Item.RestoresPpAllMoves` added (Ether=one
move, Elixir=all). Tests: `ItemEffectTests` + `ItemActionBattleTests`.

**Phase 2 — web wire.** `BattleHub.UseItem` → `GameSessionManager.SetItemChoice` → `SignalRInput` (refactored
to a single per-turn handshake — one TCS resolves to a move **or** an item; `ChooseMoveAsync` is a thin
move-only wrapper). Bag threaded end-to-end: `EncounterFactory` seeds a per-run `Bag` from `items.db` (generous
test loadout, every item ×20) + item catalog → `GameController` → `GameSessionManager` → `BattleRunner` → every
`Battle`. `GET /{gameId}/bag` endpoint (`BagItemView`). Tests: `SignalRInputTests` + a bag-seed assertion.

**Phase 3 — frontend.** BAG button + grouped item list (`BattleScreen` `'bag'` view → `BagMenu`); fetches the
bag fresh on open, filters to battle-usable pockets (Ball & Revive hidden so a guaranteed no-op can't waste a
turn), groups by pocket. PP-restore move-slot pick: single-move restores open a `PpTargetPicker` (reuses the
move-grid), whole-moveset restores use directly — distinguished via the `BagItemView.RestoresPpAllMoves` field
(no client name-sniffing). Pure `bag.ts` helpers unit-tested (`bag.test.ts`, 10 cases) + `item-use.spec.ts`.

**Phase 4 — Dire Hit + Guard Spec.** The last two in-scope effects, both `BattleStatBoost` boosters reusing the
matching Gen 1 move mechanics: **Dire Hit** → `BattleState.HasFocusEnergy` + `FocusEnergyApplied` (incl. Gen 1's
bugged ÷4 crit in `Gen1BattleRules.GetCritChance`); **Guard Spec.** → `HasMist` + `MistApplied`. Zero web work
(those events already had projections + arms). `Item.BoostsCrit`/`SetsMist` fields + migration
`AddItemCritAndMistBoosts`; `XItemEffect` → `BattleBoostItemEffect` (one category-keyed effect dispatching
X-item / Dire Hit / Guard Spec by item data). Tests across `ItemEffectTests`, `ItemImportTests`,
`ItemsDbServiceTests`, `ItemActionBattleTests` + a Guard Spec Playwright case.

**`dev.ps1`:** added `-NoBrowser` flag (skip auto-open) and fixed the backend opening a stray `:5100` tab.

---

## Evolution System ✅ DONE (2026-06-18 → 2026-06-19)

Full **level-up evolution end-to-end** — data + seam, core + run-loop, Phaser sprite-morph, plus a Gen 1
B-cancel prompt. Designed with the user (`/plan`); built and committed in reviewable stages, each through the
`/audit` gate.

**Design calls (with the user):** trade evolutions have no trading in a single-player roguelite, so the 4 Gen 1
trade lines (Kadabra→Alakazam, Machoke→Machamp, Graveler→Golem, Haunter→Gengar) evolve at **level 37** (flat);
**stone** evolutions are **deferred with the Catch/bag work** (the `Stone` trigger + `IEvolutionRules.StoneUsed`
are built but dormant — no caller emits a stone-use until a bag exists). The data stays **faithful** (a trade
evo is a `Trade` row); the level-37 conversion lives on the seam, not in the data.

**Stage 1 — data + seam (commit `2259a33`).** `PokemonEvolution` table in `pokemon.db` (`FromSpeciesId`,
`ToSpeciesId`, `Trigger`, `LevelThreshold?`, `StoneItemId?`, `Generation`) + migration `AddPokemonEvolution`.
Importer: `EvolutionMapper` (pure chain→Gen-1-edge filter — rejects happiness/time/held-item level-ups,
held-item trade, and >151 species) + `EvolutionImport` (idempotent, dedup-by-chain) + DTOs + an `-- evolutions`
re-run arg. **Live import: 72 Gen 1 edges (52 Level / 16 Stone / 4 Trade)** — matches canon. New generation
seam **`IEvolutionRules`** + `Gen1EvolutionRules.Instance` (`creaturegame/Evolution/`); `EvolutionContext` is a
closed record hierarchy (`LeveledTo` / `StoneUsed` / `Traded`). Tests (20): `EvolutionImportTests`,
`Gen1EvolutionRulesTests` (asserts the level-37 quirk + stone dormant-on-levelup/ready-on-stoneuse),
`PokemonEvolutionDataContractTests` (live-db pin: 72/52/16/4, trade lines, Eevee's 3 branches, dex-bounds).

**Stage 2 — core + run-loop + event (commit `7eea368`).** `Creature.EvolveTo(PokemonSpecies)` adopts the new
species and recomputes via the existing `IStatCalculator` path (no new stat math); the individual half
(DVs/Stat Exp/Level/XP/PP/moveset) carries over and current HP rises by exactly the max-HP delta — authentic
Gen 1. `MoveLearning.LearnMovesForLevelAsync` extracted from `Battle` (behaviour-preserving) and reused for the
evolved form's moves. `BattleRunner` takes an injected `checkEvolution` resolver (mirrors `enemySupplier` —
core stays data/gen-agnostic; null = plain chain); the web resolver is
`EncounterFactory.ResolvePlayerEvolutionAsync` (edges → `Gen1EvolutionRules` → evolved species + learnset).
`CreatureEvolved` event + SignalR projection + field-level contract guard (the recurring web event
field-projection gap) + console line. Tests (+9): `EvolveToTests`, `BattleRunnerEvolutionTests`,
`EncounterEvolutionTests`.

**Stage 3 — Phaser morph (commit `4f78d1d`).** `playEvolutionAnimation` bridge command + `BattleScene`
handler: the classic Gen 1 **white-silhouette flicker** (`setTintFill(0xffffff)` alternating old/new shapes,
settling on the evolved back sprite), loaded on demand, emitting `animationComplete` so the `timeline.ts`
`awaitAnim` contract holds. Correctness fix: evolution updates `playerTrueSpeciesId` (+ `initialPlayerSpeciesId`)
so the post-win `resetPlayerSprite` reverts to the *evolved* form. Vitest pins the arm order.

**Cry-mismatch fix (commit `d863ca9`).** Surfaced while building the morph: the OGG cry keys were bound once in
`preload()` to the *initial* species, so with cries present (production) every chained enemy played the first
enemy's cry and an evolved/transformed player cried as its pre-form. Re-keyed cries by species id (`cry-{id}`),
loaded on demand wherever the sprite changes.

**Cancel/abort evolution + level-up gate (2026-06-19).** Gen 1 B-cancel: evolution is offered via a blocking
`EvolutionOffered` event + an Allow/Cancel modal (mirrors the Poké Center recovery prompt end-to-end —
`IBattleInput.ConfirmEvolutionAsync` default-allow, `SignalRInput` TCS handshake, hub `RespondEvolution`, React
`EvolutionPromptModal`); on cancel → `EvolutionCancelled`, creature untouched. Made the check **Gen 1-canonical**:
evolution is attempted only on an actual **level-up** that battle, so a declined evo re-offers at the *next*
level-up (not every win). Tests (+5): runner allow/cancel/no-level-up, `EvolutionOffered` field guard, timeline
offer/cancel arms.

**Accepted limitation:** a multi-threshold level jump in a single battle evolves only one stage that win (the
next stage fires on the next win). **Deferred:** an in-run Playwright E2E (a real evolution is hard to force
deterministically without a test-only "evolve now" hook; the bridge ordering contract is covered at the
timeline layer). **Still open:** stone evolutions (need the bag — Catch Mechanic).

---

## Web UI Polish — Run-Over Screen, Overview, Sprite-Shake ✅ DONE (2026-06-18)

Three more battle-UI polish items, all frontend — the engine already emitted the driving events
(`RunEnded`, `DamageDealt`) and exposed the live creature; the work was rendering/animation + one new REST
snapshot.

**Run-scoped game-over screen (`BattleEndedOverlay`).** Built into the Endless Battle Chain's terminal
`RunEnded` event (→ `phase: 'ended'`), **not** a per-`BattleEnded` overlay — a win is just a mid-chain
intermission, so a game-over screen only fits at the run's true end. Full-field `alertdialog` over a
hard-dimmed field: "GAME OVER", a greyed faint sprite, a run summary (BATTLES WON / FINAL LEVEL), and
**PLAY AGAIN** (→ `/select`, fresh starter pick) / **QUIT** (→ title). Replaced the old one-line "Game over"
action-prompt; the in-battle FIGHT/CHECK menu is hidden when ended. Tests: `endless-chain.spec.ts` "a run
ends…" asserts the overlay + PLAY AGAIN → `/select` (the timeline's `RUN_ENDED` dispatch was already
unit-covered), live-verified.

**Pokémon overview screen (CHECK POKEMON).** Tabbed INFO / STATS / MOVES overview replacing the old
base-stats `CheckPanel`, opened by the in-battle CHECK POKEMON action. Shows actual stats + per-stat DV
(0–15) + Stat-Exp, types/status/HP/XP/BST + front sprite (INFO), and per-move type/category/power/accuracy/
PP/description (MOVES). Data via a new on-demand REST snapshot `GET /api/game/{gameId}/player`
(`PlayerOverviewDto.From(Creature)` reading the live in-session creature from `GameSessionManager`) — kept
off the per-turn event stream. Gen-1 model (single Special; physical/special by move type). Tests:
`PlayerOverviewDtoTests` (stat + category mapping), `e2e/overview.spec.ts` (tab structure), live-verified.
*(Between-battles/party entry stays with the deferred Game-Loop layer.)*

**Sprite shake tween on damage received.** A quick directional horizontal jolt on the struck sprite, emitted
from the `DamageDealt` timeline step (`playDamageShake` bridge command → `BattleScene.shakeSprite`).
Fire-and-forget (overlaps the hit sound + HP drain, not awaited), touches only x so it coexists with the idle
y-bob, jolts away from the attacker, and snaps back to rest x. No shake on an immune no-hit (the `eff=0`
early-return path emits nothing). Tests: `timeline.test.ts` (emit present + correct side; absent on immunity),
battle E2E lunge→hit ordering still green, live-verified.

---

## Web UI Polish + Per-Run Web Seed ✅ DONE (2026-06-17)

A polish pass over the battle UI plus the final RNG-seam closure. Three of the move-menu/log cues share one
pattern — the engine computes the fact and ships it on `TurnStarted`/`DamageDealt`; the client only renders —
and one recurring trap surfaced (SignalR projection silently dropping new fields).

**Per-run web seed (Architecture Review #3 / Tech Debt #3).** The core was already seedable (`IRandomSource`
threaded through engine + rules; `BattleScenario.Seed`); the leak was the web composition root building runs
unseeded. `GameController.Start` now picks one seed per run (client may supply `StartGameRequest.Seed`, else a
random int — logged + returned as `{ gameId, seed }`) and threads a single `SeededRandomSource` through the
whole run: player + every enemy's construction (`EncounterFactory` seeds `Gen1StatCalculator` for DVs and
passes the source to `LearnsetMoveSelector`/`PickByBst`/`ScaleWildLevel`), the battle (`BattleRunner`), and the
AI (`Gen1TrainerAi`). One shared instance is safe — the run is single-threaded. Proven by
`RunSeedReproducibilityTests` (same seed → identical player + enemy: species, level, DVs, moveset). Unblocks
the deferred recovery/replace-move modal E2Es (pass a fixed seed). Docs: `ARCHITECTURE.md §2.10`,
`GAME_LOOP.md §4`. (Earlier rules-RNG seeding, 2026-06-12, already closed the `Roll*` flakiness.)

**Move-menu STAB indicator.** `MoveInfo.Stab` on `TurnStarted` = damaging move whose type matches the user's
*current* type (computed engine-side, so it's correct under Conversion/Transform; mirrors the
`DamageCalculator` STAB condition). Renders as a gold left-edge accent + a `STAB` corner pill. Tests:
`MoveInfoStabTests` (single + dual type; status/off-type excluded), `e2e/battle-ui-cues.spec.ts` (deterministic
on Charizard's L50 set).

**Move-menu effectiveness pill.** `MoveInfo.Effectiveness` = the move's type multiplier vs the *current* enemy
(product over the enemy's types via the active `ITypeChart`; damaging moves only — fixed-damage/status report
neutral 1.0). Renders bottom-right (opposite STAB) as a colour-graded ×N pill: ×4/×2 green, ×0.5/×0.25
amber/orange, ×0 red; neutral 1× hidden. Decimal labels (×0.5) chosen over vulgar-fraction glyphs (½) — the
pixel font renders the fractions too small. Tests: `MoveInfoEffectivenessTests` (incl. dual-type ×4/×0.25 and
0× immunity).

**Colour-coded battle log.** `DamageDealt` tags its log line with a `LogTone` (`super`/`weak`/`immune`),
carried via the `LOG` action → `LogEntry` → a `log-line--{tone}` class (green / muted / red); neutral hits keep
the default colour. Test: `timeline.test.ts` tone arm.

**Recurring trap — SignalR projection drops new fields.** `SignalRBattleEventEmitter.MapEvent` hand-maps each
event (and nested `MoveInfo`) into an anonymous object; the STAB flag passed its engine test but never rendered
because the projection didn't forward it. Fix: forward the field + a field-level guard
(`WebEventContractTests.TurnStarted_MoveProjection_Carries{Stab,Effectiveness}`) — the reflection contract test
can't catch this (it builds events with empty move lists). Captured in the `web-event-field-projection-gap`
memory.

**Friendlier connection error.** `StarterSelection.tsx` maps a failed fetch (the `TypeError: NetworkError…`
case) to "Couldn't reach the game server. Make sure the backend is running, then reload." (HTTP-status errors
get their own message), and the start-game fetch gained the `try/catch` it was missing.

**Earlier move-menu polish (2026-06-10):** level-up stat-gain panel on `LeveledUp` (per-stat `StatGains`,
fanfare, stays until next input).

---

## EV Gain (Stat Experience) ✅ DONE (2026-06-17)

Gen 1 "EVs" = **Stat Experience**: a win adds the defeated foe's base stats to the player's `Exp*` (the
fields existed but were never written). Realized into actual stats **only on the next level-up** (Gen 1 never
applies Stat Exp mid-level), so it pays off through the chain's regular level-ups.

- `IStatCalculator.AwardStatExp(victor, defeated)` seam — gain rule + per-stat 65535 cap live on
  `Gen1StatCalculator` (both are gen-variable: Gen 3 uses EV yields + 252/510 caps), **not** inline in
  `Battle`. Thin `Creature.GainStatExp(defeated)` delegates to its `StatCalculator`.
- Hooked in `Battle`'s win branch after `AddExperience`, **before** the level-up loop, so a level gained
  that battle already reflects the new training. No immediate `CalculateStats` (the level-up's recompute is
  the realization point — authentic).
- No new battle event (Gen 1 is silent about Stat Exp).
- **DV→IV doc hooks** (requested groundwork): `IStatCalculator` XML documents the per-generation evolution
  (DV 0–15 / 4-stored+derived-HP → IV 0–31 / 6-independent; Special DV stays shared in Gen 1–2, splits to
  Sp.Atk/Sp.Def IVs in Gen 3; Stat Exp → EV yields/caps). `Creature`'s `Dv*`/`Exp*` regions documented as the
  IV/EV precursors. A `Gen3StatCalculator` is a drop-in implementation of that seam.
- Tests: `Unit/StatExpGainTests` (per-stat gain, accumulation, 65535 cap, realize-only-on-level-up +
  no-mid-level-change, end-to-end win awards the foe's base stats).
- Audit: `/audit` PASS-WITH-ADVISORIES (0 blockers); fixed the Special-row doc (Gen 2 splits the *stat*, the
  DV→IV change is Gen 3) + noted the single-participant scope at the call site. Deferred: the `65535` test
  literal (promoting the private `StatExpMax` just for tests would over-expose it).
- **Single-participant scope:** one player creature, no switching, so the finisher is the only participant.
  Gen 1 splits Stat Exp among all participants — revisit `AwardStatExp`'s call site when a party/switching exists.

---

## AI Move Selection ✅ DONE (2026-06-17)

**Prerequisite:** Learnset System (so AI evaluates moves the Pokémon can actually learn) — done.

Shipped an intelligent-but-fallible Gen 1 enemy brain behind a new generation/game-specific seam, **live**
on the chained enemy (`GameSessionManager` now uses `new AiBattleInput(new Gen1TrainerAi())` instead of the
old uniform-random `RandomMoveInput`). Per the brief: smarter than random, but keeps Gen 1 quirks /
bad decision-making rather than being a perfect optimiser.

**Architecture (two seams + an adapter):**
- **`IBattleAi`** (new) — the gen/game-specific *brain*: `ChooseMove(candidates, TurnContext)`. Split from
  `IBattleInput` (the I/O plumbing) so brains (wild/trainer/gym/future-gen) and plumbing vary independently.
- **`AiBattleInput : IBattleInput`** — thin adapter hosting any brain; owns the candidate filter (PP>0, not
  Disabled). `RandomMoveInput` stays available as the trivial wild-tier brain.
- **`IMoveEvaluator`** building blocks (gen-agnostic, score one dimension each), combined by
  `CompositeEvaluator` (weighted sum = "personality"): `DamageEvaluator` (expected-damage fraction of target
  HP, KO scores >1, accuracy-discounted, handles every `DamageCategory`, uses the new deterministic
  `DamageCalculator.EstimateDamage`); `TypeEffectivenessEvaluator` (log-scale SE bonus / NVE penalty / hard 0×
  penalty — the authentic Gen 1 lean); `StatStageMoveEvaluator` (self-buff/foe-debuff by headroom, penalise a
  maxed stat); `StatusMoveEvaluator` (value fresh status by severity; redundant if already statused or
  type-immune — immunity routed through the authoritative `IBattleRules.CanReceiveStatus`, not an inline
  guess). Default mix: damage 1.0, type 0.6, stat-stage 0.5, status 0.6.
- **`Gen1TrainerAi : IBattleAi`** — scores candidates then picks *probabilistically* via a softmax (not
  argmax). An `intelligence` knob (0 = near-random, 1 = near-greedy, default 0.7) maps to the softmax
  temperature, so trainer tiers are one number. The fallible pick **is** the "keep some Gen 1 bad
  decision-making"; the quirks live in the evaluators. Replaces the planned separate `GreedyAIInput`/
  `WeightedAIInput` — both are just temperature settings on one brain.

**Engine support:** `DamageCalculator` refactored to extract a private no-RNG `ComputeDamage` core shared by
the live `CalculateDamage` (rolls crit+variance) and the new `EstimateDamage` (deterministic, AI-only) — a
behavior-preserving extraction, pinned by `Estimate_MatchesLiveCalcWithNoCritAndNoVariance`.

**Tests:** `Unit/MoveEvaluatorTests` + `Unit/BattleAiTests`.

**Audit:** seam-reviewer BLOCK (wrong inline Gen-1 Ice→Freeze status immunity) fixed by routing through
`IBattleRules.CanReceiveStatus` + a guarding `Status_FreezeIsValuedAgainstAnIceFoe` test. Deferred advisory:
`DamageEvaluator` normalises accuracy as `Accuracy/100.0` rather than the engine's 0–255 `GetHitThreshold`
model — a pure ranking heuristic (stages cancel in relative ranking), not a seam break. **New failure mode
(seam-reviewer log):** even a read-only AI *heuristic* that re-derives a gen-variable rule inline is a §5.0.1
leak — consult the rules seam, never reimplement the fact.

**Future tiers (not needed yet):** distinct trainer-class weight vectors / `intelligence` values
(wild < trainer < gym); revert the *wild* enemy to `RandomMoveInput` once explicit trainer battles exist.

---

## Roguelite Run Layer — Recovery & Encounter Scaling ✅ DONE (2026-06-11)

Two run-layer features on top of the Endless Battle Chain. Both are **run/game-loop concerns, not battle
mechanics**, so they stay in the run orchestrator (`BattleRunner`) / web encounter builder (`EncounterFactory`)
and are *not* behind an `IBattleRules` seam — `/audit` §5.0 clears them (no new engine magic numbers, no gen
checks, full heal + level band are generation-invariant choices).

- **Poké Center recovery every 3rd win — an interactive game-loop step.** After every 3rd chained win the
  player is *offered* a full restore before the next encounter; it's its own blocking node in the loop, not a
  silent auto-heal. `Creature.FullHeal()` does the restore (HP→max, all PP→max, major status cleared, Toxic
  counter reset) — matches the Gen 1 Poké Center exactly (HP + PP + status, unconditional/free), identical in
  every generation, so it's ordinary engine logic, not a seam. Interval is `BattleRunner.healEveryNBattles`
  (default 3, 0 disables).
  - **Blocking choice** reuses the move-replacement plumbing: `IBattleInput.ConfirmRecoveryAsync` (default
    accepts, so AI/headless never block) ↔ hub `RespondRecovery` ↔ `SignalRInput` TCS. `BattleRunner` emits
    `RecoveryOffered(name, speciesId, battlesWon)` then awaits the choice; on accept → `FullHeal` +
    `PlayerRecovered`, on skip → `RecoveryDeclined` (status still carries). All three events mapped in both
    emitters + `timeline.ts`.
  - **UI:** in-page `RecoveryModal` (BattleScreen) shows the player's creature sprite with a CSS heal-glow and a
    single **HEAL / SKIP** press that both decides and advances the chain. Verified live (Puppeteer): offer →
    modal blocks → HEAL → "was fully healed!" → next battle; and the SKIP path → "decided to keep going!".
  - Tests: `BattleRunnerTests` (heals once after win 3 restoring HP/PP/status; **declining** leaves the player
    wounded/poisoned), `CoreMechanicsTests.FullHeal_*`, auto-covering `WebEventContractTests`, `timeline.test.ts`
    (offer/heal/decline). **Deferred:** a recovery-modal **E2E** spec (needs the seeded-battle entry point to
    reach 3 wins deterministically — same reason the replace-move modal E2E is deferred).
- **Wild level band 50–80% of player level.** `EncounterFactory.ScaleWildLevel` replaces the old
  `playerLevel ± 3` with a uniform pick in `[floor(0.5·L), floor(0.8·L)]`, floored at 2 — wild foes sit a step
  below the player so the chain stays winnable while still scaling. Tests: `EncounterLevelBandTests` (band
  bounds across levels, both ends reachable, never < 2).

---

## Learnset System — Level-up move learning ✅ DONE (2026-06-11)

Closes the learnset loop: on a win, when the player levels into a move on its species learnset, Battle now
teaches it. Only the player ever learns (enemies are settled at build time). Built as a **full vertical
slice** (engine + SignalR + React modal + tests), audit-gated.

**Engine (`creaturegame`):**
- `LearnsetMove(int Level, Attack Move)` record; `Creature.Learnset` (permanent half, untouched by
  `ResetBattleState`, so learns persist across the chain) + `MovesLearnedAtLevel(level)` (filters
  already-known) + `ReplaceMove(slot, move)`.
- Events: `MoveLearned`, `MoveReplacementRequired` (blocking), `MoveForgotten`, `MoveLearnDeclined` — so
  **all four log lines are engine-driven**, not frontend-local (consistent with the event→timeline pattern;
  covered by the web event-contract test).
- `IBattleInput.ChooseMoveToForgetAsync(MoveReplacementContext)` — **default interface method ⇒ decline**, so
  AI / auto / scripted inputs never block; only `SignalRInput` overrides it.
- `Battle` faint loop: after each `LeveledUp`, `LearnMovesForLevelAsync` auto-adds (free slot → `MoveLearned`)
  or emits `MoveReplacementRequired` and **awaits `_playerInput`** — a slot → `MoveForgotten` + `MoveLearned`,
  null → `MoveLearnDeclined`. Drives moves/levels one at a time (canonical order).
- **Transform/Mimic interaction (seam-reviewer catch):** the win branch now reverts the player's copied
  identity (`RestoreMimickedMove` / `RestoreOriginalIdentity`) **before** the learn loop, so a move learned
  while Transformed lands on (and persists to) the real moveset instead of being discarded by the
  end-of-battle restore. Guarded by `Learnset_LevelUp_AfterTransform_PersistsLearnedMoveOntoOriginalMoveset`.

**Web (`creaturegame.Web`):** `SignalRInput` second TCS + `SetForgetChoice`; `BattleHub.ForgetMove(int?)`
(null = SkipNewMove); `GameSessionManager.SetForgetChoice`; `SignalRBattleEventEmitter` + `ConsoleBattleEventEmitter`
cases for the four events; `EncounterFactory.CreatePlayerSetupAsync` resolves + attaches `player.Learnset`
(enemies get none). The XP bar already filled live (`TurnStarted` carries `XpThisLevel`/`XpToNextLevel` from
the XP & Level-Up work) — verified, no change needed.

**Frontend:** `timeline.ts` cases for the four events; `useBattleHub` `moveReplacement` state + `forgetMove`;
**two-step replace-move modal** in `BattleScreen.tsx` — choose a slot (or "Don't learn"), then a **Yes/No
confirm** so no move is deleted on a single misclick. The modal supersedes the level-up stat panel (Gen 1
order). Canonical text: "is trying to learn X!" / "forgot Y!" / "learned X!" / "did not learn X."

**Gen-seam call (ran §5.0):** the mechanic is **gen-invariant** — no new `IBattleRules` member. The only
gen-variable input is the learnset *data* (`PokemonLearnset.Generation`, filtered by `ActiveGeneration`); the
4-slot cap reuses `AddAttack`/`MaxMoves`.

**Tests:** `LearnsetLevelUpTests` (free-slot auto-learn; full-slots prompt + decline; forget-a-slot replace;
Transform-persistence) + `ScriptedInput.ForgetsSlot` / `BattleScenario.PlayerForgetsSlot` harness; Vitest
timeline cases; **Playwright `learnset.spec.ts`** — a low-level **Mew** (BST 500 ⇒ BST-matched-strong foes ⇒
fast XP) started at L9 auto-learns Transform on reaching L10, via the `reachLog` restart-on-loss pattern
(`startBattle` now matches the card by EXACT name so `MEW` doesn't also grab `MEWTWO`). **Deferred:** the replace-MODAL E2E (needs four full slots AT a learn-level —
not reliably reachable without the seeded-battle entry point, Tech Debt #3; covered at the .NET/Vitest layer);
a console `IBattleInput` that can answer the prompt (none exists yet — the default-decline is the placeholder).

---

## Completed ✅

<details>
<summary>Type Chart, PP, Status, Crits, Move Effects, Damage Categories, Bad Poison, XP/Levelling, Enemy Encounters</summary>

**Type Chart** — `ITypeChart` + `Gen1TypeChart` (15-type Gen 1 matrix, Ghost/Psychic bug, Poison→Bug quirk). Wired into `DamageCalculator` and `AttackAction`.

**PP Tracking** — `PokemonAttack` wrapper; decrements on use; Struggle when all PP = 0.

**Move Priority** — `AttackAction` reads `move.Priority` (was hardcoded 0).

**Status Conditions** — Applied after damage; `EffectChance` roll; sleep turn counter; status blocked if target already statused.

**Status Effects in Battle Loop** — Sleep/Freeze/Paralysis pre-turn; Burn/Poison end-of-turn 1/16; Confusion; Paralysis quarters Speed in sort order.

**Critical Hits & Stat Stages** — Gen 1 Speed-based crit formula; high-crit moves; stat stage multipliers on `IBattleRules`; crits ignore stages and Burn.

**Move Effects** — `MoveEffect` enum; stat-stage moves (Swords Dance, Growl); Haze; Flinch; Recharge; LeechSeed; Binding; TwoTurn.

**Damage Categories** — Fixed (Dragon Rage), LevelBased (Seismic Toss), OHKO, SelfDestruct (halves target Defense), SuperFang, Drain.

**Bad Poison (Toxic)** — `StatusCondition.BadPoison`; `ToxicCounter` escalates damage each turn; `IBattleRules.BadPoisonDamageFraction`.

**Experience, Levelling & Level Picker** — Gen 1 wild XP formula; `LeveledUp` event; level slider in UI (5–100); `GainExperience → LevelUp` path. *(Core mechanic only — XP is awarded and the player levels up at the moment of victory, recalculating stats. The on-screen XP bar is still cosmetic and there's no level-up move learning; see "XP & Level-Up — finish the in-battle loop" in `TODO.md`.)*

**Enemy Encounter System** — BST-matched random selection (±15%, widens to ±50%/all); enemy level = player level ±3; player's own species excluded. `EncounterSelector` in core library.

</details>

---

## Post-coverage sequencing — DONE (2026-06-06 → 09)

The ordered pass that followed the move-coverage completion. All six items done; only the deferred
`GameController` run-seed (Tech Debt #3, needs the Game Loop) remained open in `TODO.md`.

1. **Type/identity-mutation batch** (Transform + Conversion) — completed the 165-move coverage.
2. **jump-kick / hi-jump-kick Ghost-immunity crash edge** — Gen 1 also crashes the user on Fighting→Ghost 0×.
3. **Counter for fixed / level-based damage** — Sonic Boom / Seismic Toss / Super Fang are now counterable;
   only Bide's unleash opts out. The Normal/Fighting last-damage-type gate lives on `IBattleRules`.
4. **`AttackAction` lock-in abstraction (`ILockInMechanic`, Architecture Review #6a).** The four lock-in
   mechanics (two-turn / rampage / rage / bide) live behind `ILockInMechanic`
   (`creaturegame/Combat/LockInMechanics.cs`): a registry Battle iterates for the forced move, and three
   per-turn hooks (`OnCommit` charge/store, `OnRelease` unleash/counter-setup, `OnTurnEnd` rampage
   self-confuse) that `AttackAction.ExecuteAsync` drives. Behaviour-preserving (821/821 unchanged;
   seam-reviewer verified emission order, PP-once, RNG order, OnTurnEnd parity 1:1). Gen-variable numbers
   still come from `IBattleRules` via the context; the mechanics encode only Gen-1 lock-in *structure*.
5. **The full integration-test pass.** `BattleScenario` full-battle harness; interaction probes for
   Substitute, lock-in/forced-selection, status-stacking, crit, Counter, Rage, Hyper Beam recharge, Bide,
   paralysis turn-order flip, Wrap trap-lock, and poison+Leech-Seed end-of-turn stacking; the engine→web
   `MapEvent` contract test (`Integration/Web/`); and end-to-end flow tests (well-formed lifecycle event
   stream + win→XP→`LeveledUp` chain) over real DB moves (`Integration/Flow/`). No engine bugs surfaced —
   the probes pin Gen 1 quirks against regression.
6. **`BattleState` facade migration (Architecture Review #2).** Deleted the ~33 delegating properties on
   `Creature` and migrated ~222 call sites across the engine + test suite to `creature.Battle.X` in a
   single compiler-driven pass (full suite green before and after: 840 passed / 0 failed). New per-battle
   fields can now *only* be added to `BattleState` — a forgotten reset is structurally impossible.
   `STATE_MODEL.md` updated to match (facade documented as removed).

## Tech-Debt cleanups — DONE

- **`EncounterFactory`'s learnset query was copy-pasted five times → one `LoadLearnsetsAsync` home
  (2026-07-31).** Filed the same day from a review pass over the Generation Profile Stage 1a–2b commits: five
  sites (player setup, draft, boss catch, enemy, evolved form) each opened with
  `int gen = (int)profile.Generation;` and ran the same generation-filtered learnset query, differing only in
  the species id and (on the enemy path) a learn-methods array. Pre-existing duplication — it looked the same
  under the deleted `ActiveGeneration` const — that Stage 1b had grown by the per-site `gen` local. Collapsed
  into a private `LoadLearnsetsAsync(PokemonDbContext, GenerationProfile, int speciesId, params LearnMethod[])`
  helper (the single-method sites pass `LearnMethod.LevelUp`; the enemy path passes its array — EF translates
  `methods.Contains(l.Method)` to SQL `IN`, the shape the enemy query already used). The only remaining `gen`
  local sits in `ResolvePlayerEvolutionAsync`, which still needs it for the *evolutions-edge* query — a
  different table, not a learnset read. Shipped as a rider on Generation Profile Stage 3, per the item's own
  "when Stage 3 touches the file anyway" scheduling; behaviour-preserving, suite green before and after.

- **`GenerationProfiles.Registered` allocated a fresh array per call (2026-07-31).** Same review pass, filed as
  *(micro)*: the property did `ByGeneration.Keys.ToArray()` on every read, and it sits on the request path —
  `ParseGeneration` calls `.Contains` on it for every `/start`, and (since Stage 3) for every starter-picker dex
  read too. Materialised once into a `static readonly` field, declared **below** `ByGeneration` because static
  field initializers run in textual order — the same order trap `Gen1Profile.Gen1Types` documents. Shipped as a
  Stage 3 rider.

- **csproj boilerplate → `Directory.Build.props` (2026-07-17).** All four projects copy-pasted the same three
  properties — `<TargetFramework>net9.0`, `<ImplicitUsings>enable`, `<Nullable>enable` — and there was no
  solution-wide place for build policy, so keeping them in sync was manual and nothing enforced the repo's
  0-warning state. Added a root `Directory.Build.props` (MSBuild auto-imports it into every project) carrying
  those three plus **`<TreatWarningsAsErrors>true`**, and deleted the now-redundant `<PropertyGroup>` lines from
  each csproj (leaving only each project's genuinely local settings — `OutputType`, `IsPackable`, the
  `InternalsVisibleTo`/package/project item groups). `TreatWarningsAsErrors` was safe to switch on precisely
  because the build was verified clean first: a full `--no-incremental` rebuild stayed at **0 warnings / 0 errors**
  after the change, and a new warning now fails the build instead of accumulating silently. The clean rebuild is
  also the proof the import works — all four csprojs now build with no `TargetFramework` of their own.
  **Strictly a build-config change** — no product code touched; the full .NET suite stayed at 1317 green.
  *Deliberately not included:* raising `AnalysisMode`/`AnalysisLevel` beyond the SDK default (that surfaces a
  large batch of new style/design warnings — a real cleanup, not the "cheap insurance to keep the build clean"
  this item was), and a `Directory.Packages.props` central-package-versions pass (only EF Core `9.0.6` is shared
  across projects today — not yet worth the indirection).

- **`BattleScreen.tsx` was 1317 lines with 13 hand-rolled modal overlays → a shared `<Modal>` + `components/modals/`
  (2026-07-17).** The page held ~25 components, among them 8 blocking run prompts (`Recovery`, `EvolutionPrompt`,
  `RewardChoice`, `Shop`, `Acquisition`, `LeadChoice`, `SwitchIn`, `MoveReplacement`), each hand-rolling its own
  `<div className="modal-overlay">` + card + ARIA. Escape-to-close was the visible symptom: the map overlay had it,
  the prompts didn't, and nothing recorded whether that was a decision or an oversight.
  **It was a decision, and the refactor made it sayable.** Every prompt parks a server-side await (the run loop sits
  on a TCS until the player answers), so a prompt has no "close" to perform — dismissing one would strand the run
  with nothing to send back. Their negative buttons (DECLINE / CANCEL / SKIP / Leave) are *answers*, not dismissals.
  So the new `Modal` takes an explicit **`dismiss`** prop — `'blocking'` (no Escape, no backdrop close) vs
  `{ onEscape }` — and all 9 lifted overlays declare `'blocking'`. The escape rule itself lives in one place, the
  `useEscapeKey` hook, which `Modal` consumes and the map calls directly: the pinned map **is** the full-screen
  surface (a flex column whose children are its flex items), not an overlay-plus-card, so it can't share the
  wrapper's DOM without breaking `.encounter-map--pinned`'s layout — but it shares the rule.
  Lifted the 8 prompts + `BattleEndedOverlay` into `components/modals/`, `PartyStrip` into `components/`, and the
  duplicated HP-bar maths into `utils/hp.ts` (`hpState`/`hpPercent`). `LeadChoiceModal` and `SwitchInModal` rendered
  near-identical roster markup → one shared `PartyCard`. `RouteChoiceMap` also moved onto the wrapper (it needed
  `cardRef`, to keep its focus-the-first-offered-waypoint query scoped to its own card). **`BattleScreen.tsx` is now
  842 lines with zero hand-rolled overlays**; the map layer and control menus deliberately stay (the modals were the
  filed debt — the rest is a further split nobody has asked for).
  **Strictly behaviour-preserving, with one deliberate exception:** `aria-modal="true"` is now uniform across all
  modals, where before it was on 4 of them and absent from the rest — the same "accident of each component" the item
  was filed about, so it was normalised rather than faithfully copied. The CSS was left entirely alone (per the
  user's call), so every class/DOM shape the stylesheet and E2E selectors depend on is unchanged. Verified by
  typecheck + 1489 tests + a live drive of the app (route-choice renders and ignores Escape; the map closes on it).
  *Not done, and deliberately:* Escape→fires-the-decline (a Gen-1 B-cancel for the four prompts that have a negative
  action) is a genuine behaviour change and was ruled out of a refactor commit — **still open as an idea**, see
  `TODO.md`.

- **`Creature/` and `Creatures/` merged into one directory (2026-07-17).** Two sibling directories both declared
  `namespace creaturegame.Creatures` — `Creature/` held Creature, Attributes, BattleState, Party, StatStages and
  the stat calc; `Creatures/` held Biome, EncounterSelector, LearnsetMove(Selector). The split carried no meaning
  (nothing distinguished the two sets — they were not a singular/plural or entity/service boundary, just an
  accident of when each file was added) and it quietly violated the folder=namespace convention the test project
  follows perfectly. Fixed by `git mv`-ing all 9 files into `Creatures/` and deleting `Creature/`.
  **Zero code churn** — because both directories already shared the namespace, not one `using`, namespace
  declaration, or type reference changed anywhere in the solution; the csprojs are SDK-style and glob their
  sources, so no project file referenced the path either. Build stayed at 0 warnings and the suite at 1317 green,
  which is the whole proof: a move that changed nothing but where the files sit. Five stale doc anchors were
  retargeted (`ARCHITECTURE.md` ×2, `GAME_LOOP.md`, `STATE_MODEL.md`, `TODO.md`, plus the `pr-review` agent's
  engine-file glob). Historical anchors inside this archive were deliberately left as-written — the archive
  records what was true at the time.

- **`RunDirector.cs` was 1058 lines holding 9 types → one type per file (2026-07-17).** The file carried the
  director itself plus 6 `IRunEvent` classes (`BattleRunEvent`, `RecoveryRunEvent`, `LeadChoiceEvent`,
  `BiomeChoiceEvent`, `ShopRunEvent`, `RewardRunEvent`) and 2 static resolution helpers (`RewardResolution`,
  `AcquisitionResolution`) — every node kind the run can sequence, in the same file as the sequencer. Split the
  8 non-director types out one-per-file under `creaturegame/Combat/RunEvents/`, following the **`Combat/Ai/`
  precedent**: the subfolder keeps `namespace creaturegame.Combat`, so this is a pure file move with zero
  namespace or `using` churn at any call site. `RunDirector.cs` is now 332 lines and holds only the director
  (`ChooseNextEvent` / `Apply` / the node-plan roll) — the sequencing brain, which is what the file's name and
  its `GAME_LOOP.md §3` docs always claimed it was.
  The item's live duplication went with it: `BiomeChoiceEvent.PlayerAttackTypes` and
  `AcquisitionResolution.CreatureTypes` both walked `Type1`/`Type2` in different shapes (one an
  `IEnumerable<DamageType>` for a type-chart sweep, one an `IReadOnlyList<DamageType>` for the wire) — collapsed
  into a single `Creature.Types` property (slot order, nulls dropped) that both now read. The remaining
  `Type1`/`Type2` sites repo-wide are *per-slot tests* (`Type1 == moveType`) or live on `PokemonSpecies`, not
  the iterate-the-typing shape, so they were deliberately left alone.
  **Strictly behaviour-preserving** — no logic touched, only file boundaries; 1461 tests green, 0 build warnings.
  *Note for a future reviewer:* `RunLoop.cs` also holds ~28 types and is **fine** — a cohesive vocabulary file
  of small records. Don't let a type-count metric drive a split there.

- **Frontend linting: decided against (2026-07-17).** Filed as debt on the grounds that `ClientApp/` has no
  ESLint and no Prettier while the C# side has CSharpier pinned + hook-enforced. **The user ruled the frontend
  stays deliberately un-linted and un-formatted** — the asymmetry is intentional, so this is *closed by
  decision*, not deferred, and **must not be re-filed** because a future review notices the inconsistency.
  The frontend's one gate remains the typecheck (`tsc --noEmit` in the pre-commit hook + the `TypeScript` row
  in `test.ps1`). Codified in `DEV_STANDARDS.md` → *Coding Conventions* so it reads as a rule rather than an
  omission.

- **`RunDirector`'s 25-parameter constructor → a parameter object (2026-07-16).** The signature had grown to
  6 required args + 19 optional ones (mostly `Func<>` policy suppliers: `rewardSupplier`, `shopSupplier`,
  `draftSupplier`, `bossCatchSupplier`, `nodePlanFactory`, `checkEvolution`), and the web call site in
  `GameSessionManager` ran 45+ lines. The **injection pattern itself was never the problem** — web-layer policy
  into a policy-free core is what `GAME_LOOP.md` / `ENCOUNTER_DESIGN.md` argue for — only the delivery
  mechanism had hit its limit. Fixed by a new `creaturegame/Combat/RunDirectorOptions.cs` record carrying the
  whole optional/supplier surface (each property documenting what its absence implies); the constructor now
  takes the 6 genuinely required args positionally (player, enemySupplier, typeChart, both inputs, movePool)
  plus an optional `RunDirectorOptions?`, so omitting it *is* the legacy endless chain. A new node kind or
  acquisition channel now adds a property instead of a positional parameter + another default.
  **Strictly behaviour-preserving** — every option maps 1:1 to the parameter it replaced with identical
  defaults (verified parameter-by-parameter, and across all 36 call sites, by `pr-review`). The web
  composition root + 35 test call sites were updated (the tests scripted, then swept by hand for
  comment-attribution damage). Verified by the full suite (1314 .NET / 147 Vitest / tsc clean) **plus a live
  Playwright run — 26/26** against the real composition root, which is what a mis-mapped option (a wrong
  wiring still compiles) would actually have caught.

- **Flaky full-`Battle` tests (2026-06-07).** Swept and deterministically fixed the three intermittent
  flakes (all unseeded `Battle` RNG + un-pinned rolls): `RestContractTests` (random crit one-shot the
  player before the forced-sleep turn → `NoVarianceNoCritHitRules` + seed), `TransformRevertsWhenTheBattleEnds`
  (un-pinned Defense let the +1-priority enemy randomly OHKO before Transform; plus a false premise — Normal
  move vs Ghost was 0× → switched enemy to Water + pinned Defense + seed), and
  `BattleIntegrationTests.PicksSpecificMoveByIndex` (seeded + `AlwaysHitRules`). Verified by a 60× full-suite
  confidence sweep: **0 failures / ~49k test executions.**

- **`AttackAction` god-object → `IMoveEffect` registry (Architecture Review #7, highest-leverage item;
  2026-06-13).** The ~320-line `switch (attack.Effect)` in `AttackAction.TryApplyMoveEffect` was extracted
  into `creaturegame/Combat/MoveEffects.cs`: an `IMoveEffect` interface + `MoveEffectContext` + one sealed
  class per post-damage effect (the 20 cases — Haze, Flinch, LeechSeed, Binding, PayDay, Recoil, Disable,
  Counter, Mist, Reflect, LightScreen, FocusEnergy, Heal, Mimic, Transform, Conversion, Rest, Substitute,
  Splash, Confuse), routed by `MoveEffects.For(effect)` **derived from the `All` list** — exactly mirroring
  the proven `ILockInMechanic` / `LockInMechanics.For(effect)` pattern (Review #6a). `TryApplyMoveEffect` is
  now a 3-line lookup. Counter (the only damage-dealing effect) reaches the centralized `DealDamageToTarget`
  through a `MoveEffectContext.DealDamage` delegate, so the Substitute-soak / Bide-accumulation /
  Counter-recording stay in one place. Also renamed the file `IBattleAction.cs` → `AttackAction.cs` (its
  primary type) and split the small `IBattleAction` interface into its own `IBattleAction.cs` (part of the
  Review #7 "filename ≠ type" item; `GameDbContext.cs` → `MovesDbContext.cs` + `PokemonDbContext.cs` followed
  on 2026-06-14). Pure structural refactor, no
  behaviour change — seam-reviewer **CLEAN** (0 blockers / 0 advisories; diffed all 20 arms 1:1), csharpier
  clean, **867/867 .NET tests green**. `ARCHITECTURE.md §2.4/§2.11/§3` updated to match.

- **`bag.ts` re-encoded the engine's effect registry (2026-07-04).** The frontend `USABLE_CATEGORIES` set
  (which hardcoded which `ItemCategory`s are usable in battle) is gone; the backend now projects a
  server-computed `UsableInBattle` boolean onto `BagItemView` (from `ItemEffects.For(category)`), and the
  client filters the bag menu on that flag. Single source of truth — when Ball/Revive get effects, only the
  registry changes and the menu follows. Mirrors the `RestoresPpAllMoves` field-projection precedent.

- **Event wire contract was guarded by name but not by field (2026-07-16).** Every `BattleEvent` crosses three
  layers by hand (record in `BattleEvents.cs` → hand-listed anonymous object in
  `SignalRBattleEventEmitter.MapEvent` → `case` arm in `timeline.ts`). The *name* leg was already generically
  guarded (`EveryBattleEventMapsToItsOwnNamedClientEvent` + `EveryBattleEventHasATimelineArm`), but the *field*
  leg was ~21 bespoke `*_Projection_Carries*` tests — so **adding a field to an existing event record passed
  every gate while the field silently never reached the client** (the recurring `MoveInfo` trap; see the
  `web_event_field_projection_gap` history). Closed by
  `WebEventContractTests.EveryBattleEventProjectsAllOfItsFields`: reflects over every concrete event, asserts
  each record property appears on the projected payload, and **recurses into nested payload records** (all six
  reachable from an event: `MoveInfo`, `PartyMemberInfo`, `BiomeOption`, `RegionMapBiome`, `ShopOfferItem`,
  `StatBlock`) **and into every variant of a union family** (`RewardOption` → Item/Gold/Heal — each variant is
  hand-mapped in its own `ProjectRewardOption` arm, so each is its own place for a field to go missing). The
  probe instantiator fills collections from `ProbeElementTypes` — *the single source the checker also reads*,
  so the two can't disagree about what's in the list — which is what makes those inline
  `Select(… => new { … })` arms actually get exercised rather than skipped over an empty list. A projection
  that filters or reorders a probed list is rejected outright (the probe fills all-or-nothing, so a non-empty
  short array is *provably* a filter, never a depth-cap artifact). Deliberate renames/omissions register in
  `ProjectionExceptions` with a reason (only one: `TurnStarted.PlayerMoves` → `Moves`); a registered omission
  is asserted *absent*, so the list can't rot into a blanket mute. Verified by mutation at each level — an
  unprojected field on `BattleEnded`, on nested `MoveInfo`, and on the union's `ItemRewardOption` each fail
  with the exact path (e.g. `RewardChoiceOffered.Options[ItemRewardOption].UnionProbeField`). Found no live
  drops: the projection was already complete. The per-event one-off tests were **kept** — they pin
  *values / semantics* (string-cast enums, the PascalCase rarity the TS union needs, HP-0-means-fainted),
  which the generic test does not check; their doc comments were corrected, since several justified themselves
  on the empty-list gap this closed. **Process note:** the first `pr-review` caught the abstract/union family
  going unprobed — the claim had outrun the coverage — which is why the guard now probes union variants at all.
  *Still manual:* the TS leg (client type + `timeline.ts` mapping) is not machine-checked; only its *presence*
  is (`EveryBattleEventHasATimelineArm`).

- **TypeScript was never typechecked by any gate (2026-07-16).** `tsc` ran only in `npm run build`, which no
  gate invokes; Vitest transpiles via esbuild, which **strips types without checking them**; and the
  pre-commit hook gated C# only. So `tsconfig`'s `strict` + `noUnusedLocals`/`noUnusedParameters` were
  configured but unenforced, and a TS type error passed every gate and landed. Closed by the **TS mirror of
  the `.cs` → tests rule**: `.githooks/pre-commit` runs `npm run typecheck` (`tsc --noEmit`, ~6s) when
  `.ts`/`.tsx` is staged and **blocks on failure** (with an explicit block + `npm install` hint when
  `node_modules` is missing, so the gate can never silently no-op); `test.ps1` reports it as its own
  `TypeScript` row ahead of Vitest, so a type break reads as itself rather than as a confusing test failure.
  Verified by mutation at both levels: a real type error fails `npm run typecheck` (exit 2) and the hook
  blocks (exit 1). **Scope widened during the work (user-approved):** `tsconfig` covered only `src`, leaving
  `e2e/` — including the 240-line `helpers.ts` — completely unchecked, with **3 latent errors** found the
  moment it was included: an unused local (`cadence.spec.ts`), a type re-exported without `export type`
  (illegal under `isolatedModules`, `helpers.ts:240`), and `.at()` used against an ES2020 `lib`
  (`helpers.ts:125`). All three fixed; `include` is now `["src", "e2e"]` and `lib` raised to `ES2022`
  (additive — it can only add known-good types, never invalidate existing `src` code). **Keep `e2e` in
  `include`** — dropping it silently un-guards the test infrastructure. Full suite green at close: .NET 1314,
  Vitest 147, Playwright 26, `npm run build` clean.

---

## XP, Level-Up & the Endless Battle Chain — DONE (2026-06-09 → 10)

The "XP & progression" milestone: a live, honest in-battle XP loop, a Gen 1 stat-gain panel on
level-up, and a minimal endless run loop (one persistent creature, endless wild encounters). All
E2E specs landed in the 2026-06-10 pass.

### XP & Level-Up — finish the in-battle loop ✅
Engine emits `ExperienceGained(CreatureName, Amount)` before any `LeveledUp`; `LeveledUp` carries the
level-relative XP pair (`XpThisLevel`/`XpToNextLevel`) + post-level `StatBlock`; `TurnStarted` carries
`PlayerXpThisLevel`/`PlayerXpToNextLevel` (the hardcoded `100` is gone). `Battle` drives level-ups one
at a time (`AddExperience` + `while (TryLevelUp())`) — the seam the deferred move-learning reuses.
`Creature` exposes `XpThisLevel`/`XpToNextLevel` (full-bar at cap) + `StatSnapshot()`.
- **Frontend:** honest fill — `XP_GAIN` fills toward the level boundary (capped at the max); each
  `LeveledUp` resets + refills the leftover via `XP_SET`; the slam-to-full removed. `useBattleHub.ts`
  dispatches the new XP fields into `playerXp`/`playerXpToNext`.
- **Level-up stat panel (Web-UI Polish item, done here):** Gen 1 stat-gain box (HP/ATTACK/DEFENSE/
  SPECIAL/SPEED with +gains and new totals) on `LeveledUp`; engine sends per-stat `StatGains`
  (before/after `TryLevelUp` delta). Plays the level-up fanfare (`playLevelUpSound` → `Audio.playLevelUp`);
  the panel sits bottom-right above the battle menu and stays until the player's next input
  (`useBattleHub.dismissLevelUp`) — no auto-hide.
- **Tests:** backend — `TurnStarted` carries correct level-relative XP; a multi-level award emits
  `ExperienceGained` then the right `LeveledUp` sequence (intermediates overshoot, client caps, final is
  partial); the `LeveledUp` stat block matches `CalculateStats` at the new level. E2E — `level-up.spec.ts`:
  a low-level win fills XP, shows "grew to level N!" + the stat panel + the fanfare, panel persists until input.
- Scope decided 2026-06-09: live XP display + honest multi-level animation + stat-growth surfacing.
  Out of scope (own sections): EV gain, level-up move learning. Enemies wild ⇒ XP `a`-multiplier = 1.
  `/audit` PASS-WITH-ADVISORIES (all resolved). No new data/schema; did not need the Game Loop.

### Endless Battle Chain (minimal run loop) ✅
One persistent player runs battle after battle (fresh wild enemy each time) until it faints; HP/PP/XP/Level
carry, transient resets, `RunEnded` drives a game-over summary. A deliberate **minimal slice** of the
deferred *Game Loop & Progression* — no catch/party/save/evolution/version-filtering.
- **Persistence (free — the permanent/transient split):** reusing one player `Creature` across consecutive
  `Battle` instances carries HP, PP (`PowerPointsCurrent`), Experience, Level; status / stat-stages /
  confusion reset per `Battle.StartFightAsync`. No between-battle heal. Locked by
  `ConsecutiveBattles_OnOnePlayer_PersistHpPpXpLevel_AndResetTransientState`. See `STATE_MODEL.md §2`.
- **Cross-encounter status carry (2026-06-10):** major status now carries across encounters — `BattleRunner`
  snapshots the player's status after each win and re-applies it into the next `Battle` (`playerEntryStatus`),
  with `IBattleRules.CarryStatusOutOfBattle` deciding the out-of-battle transform (Gen 1: Toxic→Poison).
  Volatiles still reset per battle. Sleep carries its counter; Freeze persists.
- **Encounter factory (web):** `EncounterFactory` (`CreatePlayerSetupAsync` + `CreateEnemyAsync`) —
  `BuildCreature` moved out of `GameController`; builds every enemy. Enemy level = player's **current**
  level ± 3, BST-matched; `CreateEnemyAsync` takes an optional seedable `IRandomSource` (defaults to system RNG).
- **Run loop:** `BattleRunner` (core) drives the chain; `GameSessionManager` runs it instead of one `Battle`.
  New terminal `RunEnded(BattlesWon, FinalLevel, FinalCreatureName)` event (mapped in both emitters). Abandon
  path (client disconnect) throws out of the loop **before** `RunEnded` — pinned by a test.
- **Frontend:** `BattleEnded` (win) → non-terminal intermission ("A new challenger approaches!"), bars persist,
  next `BattleStarted` resumes; `BattleEnded` (loss) → no-op (`RunEnded` owns the end). `RunEnded` → game-over
  screen with run summary (wins, final level); `state.winner` → `state.battlesWon`.
- **Tests:** `BattleRunnerTests` (chain → `RunEnded`; abandon emits none); `RunEnded` auto-covered by
  `WebEventContractTests`; E2E `endless-chain.spec.ts` (win → "A new challenger approaches!" + fresh enemy +
  carried XP; QUIT → title; play-to-faint → "Run over"/game-over). Matched coin-flip battles handled by the
  `reachLog` restart-on-loss helper, not a seed. `battle.spec.ts`/`helpers.ts` updated off the removed `"wins!"` line.
- `/audit` PASS-WITH-ADVISORIES (resolved).
- **Two items intentionally left open (tracked in `TODO.md`, not done here):** (1) full per-run seed through
  `GameSessionManager` → `BattleRunner`/`EncounterFactory` — Tech Debt #3 (needs a run-seed concept); the
  factory already accepts a seedable source, so it's just wiring. (2) a deterministic test that a double-faint
  (mutual end-of-turn DoT) counts as a loss (`break` before the win-count) — behavior is correct, no
  deterministic test yet (Known Gaps).
  **Update (2026-06-12):** (2) is DONE — `BattleRunnerTests.Runner_DoubleFaintFromEndOfTurnPoison_CountsAsLoss_NotAWin`.
  The rules-RNG half of (1) is also closed — `BattleScenario.Seed(...)` is now fully deterministic
  (`SeededRulesTests`); only the *production* web run-seed wiring remains open (`TODO.md` Tech Debt #3).

---

## Generation Abstraction — Stat Selection ✅ DONE

- [x] `IBattleRules.GetOffensiveStat(Creature, AttackType)` and `GetDefensiveStat(Creature, AttackType)` added
- [x] `Gen1BattleRules`: Physical → Attack/Defense; Special → Special (combined Gen 1 stat)
- [x] `DamageCalculator`: duplicated crit/non-crit stat selection block collapsed; stat reads delegated to rules
- [x] `AlwaysHitRules` and `AlwaysCritRules` test helpers updated to implement new methods
- [x] 2 new tests — `DamageCalculator_UsesOffensiveStatFromRules`, `DamageCalculator_UsesDefensiveStatFromRules` (124 total passing)

---

## Learnset System — Initial moveset from learnsets ✅ DONE (2026-06-02)

Generation separation: learnsets are **data**, not a battle rule, so no new seam. The Gen 1
decision (filter to `red-blue` level-up moves) is isolated in the importer & commented (like
`Gen1TypeSlots`); rows are tagged with a `Generation` column; runtime filters by a single
`GameController.ActiveGeneration` constant — no generation branching in logic.

- [x] `PokemonLearnset` model (`Id`, `SpeciesId` FK→`PokemonSpecies`, `MoveId` logical
  cross-DB ref to `moves.db`, `LearnLevel`, `Generation`) + index `(SpeciesId, Generation,
  LearnLevel)`; `AddPokemonLearnset` migration on `PokemonDbContext`. Lives in `pokemon.db`.
- [x] Import: `LearnsetMapper.ExtractGen1Learnset` (pure, testable) filters the already-fetched
  `/pokemon/{id}` moves array to `red-blue` + `level-up`, parses MoveId from the URL, keeps
  `MoveId <= 165`, lowest level on repeats; `PokemonImport.ImportLearnset` persists idempotently
  (clear-then-insert). Re-imported → **989 rows across all 151 species** (verified via MCP).
- [x] `LearnsetMoveSelector.Select(strategy, …)` (core, gen-agnostic, `IRandomSource`-seamed):
  - **`CanonicalLatest`** (player) — deterministic, the 4 highest-level moves ≤ level.
  - **`WeightedSmart`** (enemy) — semi-random, semi-intelligent: weight = power (or flat 60 for
    Fixed/OHKO/etc., 35 for status) × 1.5 STAB × recency nudge; **always force-picks the top
    damaging move** (never all-status), fills the rest by weighted draw without replacement so
    same-species/level enemies vary. Deliberate precursor to the planned `IMoveEvaluator`.
- [x] Wired into `GameController.BuildCreature` (player = Canonical, enemy = WeightedSmart),
  replacing the random-4 block; graceful fallback to random if a species has no learnset rows.
- [x] Tests (18 new, 156 total): `LearnsetImportTests` (filter/range/dedup/order, ×5),
  `LearnsetMoveSelectorTests` (canonical, level-gating, ≤4 returns-all, always-damaging, seeded
  determinism, statistical STAB/power bias, ×7), `MigrationTests` learnset schema + round-trip (×2),
  `LearnsetIntegrationTests` (DB round-trip → EF query → selection: canonical legality, low-level
  gating, **generation filter isolates gens**, WeightedSmart legal + always-attack, ×4).
- [x] E2E: committed Playwright spec `e2e/learnset.spec.ts` — Bulbasaur@50 move menu equals the
  canonical 4 (RAZOR LEAF/GROWTH/SLEEP POWDER/SOLAR BEAM); also verified live via Puppeteer
  (enemy Paras used SCRATCH — legal, attacking — battle resolves).

---

## Gen 1 Attack Behavior Coverage — Batches 1–17 ✅ COMPLETE (2026-06-07)

Proved **every Gen 1 attack does what it sets out to do** when given to a Pokémon and used in
battle, in **batches of 10 moves**, via parametrized "effect contract" tests (`[Theory]` +
`[InlineData]`). Real move rows come from the live `moves.db` (`MovesFixture`); the
`MoveScenario` harness gives the move to a creature and runs one `AttackAction`. Moves 1–165 are
all covered (including the deferred Transform/Conversion mutation batch). Final suite: **813 .NET
+ 37 Vitest**.

### Test layout: capability classes, not batch files
Tests are organised by **what the move does**, not the batch it arrived in:
`tests/.../Integration/Gen1Attacks/` — `DamageContractTests`, `StabAndTypeEffectivenessContractTests`,
`CriticalHitContractTests`, `MultiHitContractTests`, `SecondaryStatusContractTests`,
`PhysicalSpecialSplitContractTests`, `OneHitKoContractTests`, `TwoTurnMoveContractTests`,
`StatStageMoveContractTests`, `BindingContractTests`, `UniqueMoveEffectContractTests`, over a shared
`Gen1MoveContract` base. **Covering a new batch means adding `InlineData` rows to the matching
class** and creating a new class only when a move introduces a genuinely new mechanic.

### Batch 1 (moves 1–10) ✅ DONE (2026-06-03)
pound, karate-chop, double-slap, comet-punch, mega-punch, pay-day, fire-punch, ice-punch,
thunder-punch, scratch. **+49 test cases (228 total).**
- Harness built once for all batches: `TestSupport/MovesFixture` (live DB loader),
  `MoveScenario`/`TestCreatures`, shared `RecordingEmitter` (deduped the 3 copies), and the
  deterministic rules doubles (`NeverHitRules`, `ForceSecondaryRules`, `NoVarianceNoCritHitRules`,
  `FixedMultiHitRules`) on `DelegatingBattleRules`.
- Contracts: damage, PP decrement, accuracy/miss, secondary status (burn/freeze/paralysis incl.
  miss + already-statused), Gen-1 special-by-type (the punches are Special), high-crit rate,
  STAB ~1.5×, type-effectiveness scaling, multi-hit count, Pay Day coins.
- **Two engine features implemented** (both behind the gen seam per `GENERATION_SEAMS.md §5.0`):
  - **Multi-hit (2–5)** — `MoveEffect.MultiHit`, `IBattleRules.RollMultiHitCount` (Gen 1 weighted
    2/3 = 3/8, 4/5 = 1/8), per-hit crit/variance, stop-on-faint, `MultiHitCompleted` event +
    "Hit N times!" line. Maps double-slap/comet-punch/fury-attack/pin-missile/barrage/
    fury-swipes/spike-cannon. Verified live (Clefairy Double Slap → "Hit 2 times!").
  - **Pay Day** — `MoveEffect.PayDay`, `IBattleRules.PayDayCoinMultiplier` (Gen 1 = 2× level),
    `CoinsScattered` event ("Coins scattered everywhere!"). No economy yet — the mechanic is the event.

### Batch 2 (moves 11–20) ✅ DONE (2026-06-03)
vice-grip, guillotine, razor-wind, swords-dance, cut, gust, wing-attack, whirlwind, fly, bind.
**248 total.** All mechanics below were already implemented in the engine — this batch is
**coverage only, no new engine code** — and each test drives the real `AttackAction` path (the only
substitutions are RNG-gated rolls through the `IBattleRules` seam doubles).
- Reused contracts (rows added to existing classes): damage, PP decrement, accuracy/miss, STAB
  (added a Flying mover), type-effectiveness scaling (Flying super-effective vs Grass/Fighting),
  physical/special-by-type (generalised to a category theory over Normal/Fighting/Flying/Fire/Ice/Electric).
- New capability classes for first-seen mechanics:
  - **One-hit KO** (guillotine) — deals full-HP damage & fells; **fails** (not misses) when user
    level < target level (Gen 1 rule); misses on accuracy fail.
  - **Two-turn charge** (razor-wind, fly) — turn 1 emits `ChargingUp` with no damage / no
    `MoveUsed`; turn 2 lands & deals damage; PP spent once; misses on the release turn. Razor Wind's
    high-crit verified on the release turn vs Fly. **Plus a full-`Battle` test** proving the release
    turn is auto-driven from `ChargingMove` without re-asking input (`CountingInput.CallCount == 1`).
  - **Self-targeting stat-stage** (swords-dance) — +2 user Attack, no damage, `StatStageChanged`
    targets the user.
  - **Binding** (bind) — damages + traps 2–5 turns (`BindingStarted`).
  - **No-op status move** (whirlwind) — announced but no combat effect yet (switch/flee has no
    home until the Game Loop); Gen 1 −6 priority pinned, so the gap is documented not silent.
- Harness: added `MoveScenario.UseRepeated(move, turns)` — runs consecutive real `AttackAction`s on
  one reused `PokemonAttack` wrapper (exactly what `Battle` feeds on a two-turn release), so PP +
  two-turn state carry across turns like a real battle.

### Batch 3 (moves 21–30) ✅ DONE (2026-06-03)
slam, vine-whip, stomp, double-kick, mega-kick, jump-kick, rolling-kick, sand-attack, headbutt,
horn-attack. Two genuine engine features this batch (both behind the gen
seam per `GENERATION_SEAMS.md §5.0`); everything else coverage-only over real `AttackAction` paths.
- Reused contracts (rows added): damage/PP/miss; STAB (first **Special-type** mover, vine-whip;
  + Fighting jump-kick); type-effectiveness (Grass→Water, Fighting→Normal); physical/special split
  (vine-whip→Special, the Fighting kicks + Normal movers→Physical, sand-attack→Undefined).
- New capability classes (engine already supported these — coverage only):
  - **Flinch** (`FlinchContractTests`: stomp, rolling-kick, headbutt) — sets the flag on hit, never
    on miss, **plus a full-`Battle` test** where a faster flincher locks the target out
    (`FlinchBlocked`, target never emits `MoveUsed`).
  - **Foe stat-drop** (sand-attack) — −1 foe Accuracy, folded into `StatStageMoveContractTests`
    alongside swords-dance's self-buff.
- **Two new engine features:**
  - **Fixed-count multi-hit** — `int? Attack.MultiHitCount` column (+`AddMoveMultiHitCount`
    migration); `AttackAction` uses `MultiHitCount ?? RollMultiHitCount()`. The fixed count is move
    data; the variable 2–5 distribution stays the gen rule. double-kick mapped (Effect=MultiHit,
    count 2). Twineedle/bonemerang reuse the mechanism in their batches.
  - **Jump Kick crash damage** — `MoveEffect.Crash` + `IBattleRules.CalculateCrashDamage`
    (Gen 1 = flat 1 HP) + `CrashDamage` event (console + SignalR emitters + `timeline.ts`
    "kept going and crashed!"). Applied on the accuracy-miss branch. jump-kick mapped. *Deferred
    edge:* Gen 1 also crashes on a Ghost immunity (Fighting→Ghost 0×) — documented, not handled.
- Data: full `PokeApiConnector` re-run (authoritative path) applied the migration + new mappings;
  verified double-kick MultiHitCount=2 / jump-kick Effect=Crash via MCP.

### Batch 4 (moves 31–40) ✅ DONE (2026-06-03)
fury-attack, horn-drill, tackle, body-slam, wrap, take-down, thrash, double-edge, tail-whip,
poison-sting. Two genuine engine features (both behind the gen seam);
everything else coverage-only over real `AttackAction` paths.
- Reused contracts (rows added): damage/PP/miss; OHKO parametrized (guillotine **+ horn-drill**);
  binding parametrized (bind **+ wrap**); secondary status (body-slam Paralysis, poison-sting Poison);
  variable multi-hit (fury-attack); foe stat-drop (tail-whip −1 Defense, with sand-attack);
  physical/special split (Normal movers + poison-sting→Poison Physical, tail-whip→Undefined);
  STAB/effectiveness (first **Poison** mover poison-sting; Poison→Grass 2×).
- **Two new engine features:**
  - **Recoil** (take-down, double-edge) — `MoveEffect.Recoil` + `IBattleRules.CalculateRecoilDamage`
    (Gen 1 = ¼ damage dealt, min 1); `AttackAction` reuses the existing `RecoilDamage` event (already
    wired through console/SignalR/`timeline.ts`). Recoil applies even on a KO. → `RecoilContractTests`.
  - **Rampage** (thrash) — multi-turn lock + self-confusion, mirroring the two-turn pattern:
    `BattleState.RampageTurnsRemaining`/`RampageMove` (+`Creature` props), `MoveEffect.Rampage`,
    `IBattleRules.RollRampageTurns` (Gen 1 = 2–3). `Battle` force-selects the locked move (no input
    consulted); when the lock expires the user confuses itself (reuses `ConfusedTurns` +
    `ConfusionStarted`). Lock decrements even on a miss. → `RampageContractTests` incl. a full-`Battle`
    test (turn 2 not consulted; player ends up confused). petal-dance reuses this in its batch.
- Data: full `PokeApiConnector` re-run; verified take-down/double-edge→Recoil, thrash→Rampage,
  wrap→Binding, horn-drill→OHKO, body-slam→Paralysis, poison-sting→Poison via MCP. No schema change.

### Batch 5 (moves 41–50) ✅ DONE (2026-06-04)
twineedle, pin-missile, leer, bite, growl, roar, sing, supersonic, sonic-boom, disable.
 One major new engine feature (Disable) and a cross-cutting Gen 1
**move-type correction pass**; everything else coverage-only over real `AttackAction`/`Battle` paths.
- Reused contracts (rows added): damage/PP/miss (pin-missile, bite, twineedle); variable multi-hit
  (pin-missile) + fixed-2 multi-hit (twineedle); foe stat-drop (leer −1 Defense, growl −1 Attack);
  flinch (bite); secondary status (twineedle 20% Poison); no-op switch move (roar, folded with
  whirlwind, −6 priority pinned); physical/special split (bite now Normal/Physical, +comment fixes).
- New capability classes: **`StatusMoveContractTests`** (sing → Sleep, supersonic → Confuse; pure
  status moves that afflict without damage, nothing on a miss) and **`FixedDamageContractTests`**
  (sonic-boom deals exactly 20 regardless of stats/type, incl. immunities; can miss).
- **Two genuine engine features this batch:**
  - **Disable** (`MoveEffect.Disable`) — full mechanic: `BattleState.DisabledMove` +
    `DisableTurnsRemaining` (+ `Creature` delegating props + `CanSelectAnyMove`),
    `IBattleRules.RollDisableTurns` (Gen 1 = 1–7), `AttackAction` picks a random PP-bearing foe
    move and locks it (fails if one's already disabled). Enforced at **move-selection time**:
    `TurnContext.DisabledMove`, `RandomMoveInput`/`AutoSelectInput`/`SignalRInput` skip it, and
    `Battle` Struggles when it's the only move; the counter ticks down in `StatusResolver` and
    re-enables. New `MoveDisabled`/`MoveReEnabled` events wired through console + SignalR +
    `timeline.ts` (+ Vitest). UI greys the locked move. Covered by `DisableContractTests` incl. a
    **full-`Battle`** lock→Struggle→re-enable test.
  - **Twineedle** — mapped to the existing fixed-2 multi-hit mechanism + its 20% poison secondary.
- **Gen 1 move-type correction pass** — PokeAPI returns each move's *modern* type, but four Gen 1
  moves were retyped later: **karate-chop** (→Fighting), **gust** (→Flying), **sand-attack**
  (→Ground), **bite** (→Dark). The importer now restores their RBY type (all Normal) right after the
  type parse. *(Superseded in batch 6 by the `past_values` resolver — the hardcodes were removed.)*

### Batch 6 (moves 51–60) ✅ DONE (2026-06-04)
acid, ember, flamethrower, mist, water-gun, hydro-pump, surf, ice-beam, blizzard, psybeam.
 First special-attack-heavy batch; introduced a **data-driven Gen 1
move-data resolver**, the **Mist** mechanic, and a gen-seam cleanup.
- New capability classes: **`SecondaryEffectContractTests`** (damaging moves whose secondary is a
  stat drop (acid → −1 foe Defense) or confusion (psybeam)) and **`MistContractTests`**.
- **`past_values` resolver (the big one)** — PokeAPI returns each move's *modern* stats; Gen 1 often
  differed. The importer now reads PokeAPI's `past_values` array and applies the **earliest**
  recorded power/accuracy/pp/effect_chance/**type** as the Gen 1 value — one data-driven source, no
  per-move hardcoding. **Supersedes batch 5's hardcoded type switch** and fixed special-move powers
  (Flamethrower/Surf/Ice Beam 95, Hydro Pump/Blizzard 120), Blizzard acc 90, double-edge → 100. One
  documented exception: **acid** (Gen 1 lowers Defense at 33%) is a manual override (empty `past_values`).
- **Mist** (`MoveEffect.Mist`) — `BattleState.HasMist`; `AttackAction` sets it + emits `MistApplied`;
  `TryApplyStatEffect` blocks foe-induced stat drops on the holder (emits `StatDropBlocked`).
- **Gen-seam cleanup (§5.0):** acid's chance-based stat drop on a damaging move now routes through
  `IBattleRules.GetSecondaryEffectChance` (new `SecondaryEffectKind.StatStage`).

### Batch 7 (moves 61–70) ✅ DONE (2026-06-04)
bubble-beam, aurora-beam, hyper-beam, peck, drill-peck, submission, low-kick, counter, seismic-toss,
strength. One new mechanic (Counter), two new coverage contracts (Recharge,
LevelBased), a **full Gen 1 secondary-chance override sweep**, and submission→Recoil.
- New capability classes: **`RechargeContractTests`** (hyper-beam), **`LevelBasedDamageContractTests`**
  (seismic-toss = user level), **`CounterContractTests`** (2× last Normal/Fighting damage; full-`Battle`).
- **Counter** (`MoveEffect.Counter`) — `BattleState.LastDamageTaken` + `LastDamageType`; `AttackAction`
  returns 2× when the last hit was Normal/Fighting; −5 priority resolves it after the opponent's hit.
  Fixed/level-based/self damage isn't recorded ⇒ not counterable (documented simplification).
- **Full Gen 1 secondary-chance override sweep** (layer 2, per `DATA_IMPORT.md` §5.5) — verified Gen 1
  values set in one commented importer block: **acid** 33% Def, **aurora-beam** 33% Atk, **bubble-beam**
  33% Spe, **bite** 10% flinch, **low-kick** 30% flinch, **poison-sting** 20% poison. Rest audited unchanged.

### Batch 8 (moves 71–80) ✅ DONE (2026-06-04)
absorb, mega-drain, leech-seed, growth, razor-leaf, solar-beam, poison-powder, stun-spore,
sleep-powder, petal-dance. Almost entirely a coverage batch, plus the
**Gen 1 type-immunity seam** and one new event.
- New capability classes: **`DrainContractTests`**, **`LeechSeedContractTests`**, **`ImmunityContractTests`**.
- **Type-immunity seam** — new `IBattleRules.CanReceiveStatus` (Poison-type can't be poisoned, Fire-type
  can't be burned, Normal-move can't paralyze a Normal-type = the Body Slam quirk) and `CanBeLeechSeeded`
  (Grass immune). Moves that bypass the damage calc (fixed/level-based/OHKO/Super Fang) and Counter now
  respect 0× type immunity via `ITypeChart`. New `MoveHadNoEffect` event. Closes the deferred body-slam +
  Ghost edges.
- **Data fix:** Gen 1 **growth** raises Special (not Attack) — importer layer-2 override.
- Latent fidelity bug fixed: `SonicBoomIgnoresTheTypeMatchup(Ghost)` corrected to "ignores effectiveness
  *scaling*" + a Ghost-immunity test.

### Batch 9 (moves 81–90) ✅ DONE (2026-06-04)
string-shot, dragon-rage, fire-spin, thunder-shock, thunderbolt, thunder-wave, thunder, rock-throw,
earthquake, fissure. Pure coverage batch + one small engine extension and
two data fixes — no new mechanics.
- **Engine extension:** the batch-8 type-immunity guard now also covers **pure-status moves** — a status
  move whose type is 0× against the target has no effect (Thunder Wave is Electric ⇒ Ground immune).
- **Data fixes (layer-2):** string-shot Speed −2 → −1; thunder paralysis 30% → 10%.
- **Self-audit fixes:** removed a dead Counter Ghost-immunity branch; added `SecondaryChanceDataContractTests`
  to pin the importer's layer-2 secondary-chance overrides (previously a re-import could silently regress).

### Batch 10 (moves 91–100) ✅ DONE (2026-06-05)
dig, toxic, confusion, psychic, hypnosis, meditate, agility, quick-attack, rage, teleport.
 One genuine new mechanic (Rage) + one Gen 1 data fix (Toxic → BadPoison).
- New capability classes: **`RageContractTests`** and **`PriorityMoveContractTests`** (quick-attack).
- **Rage (new mechanic, behind the gen seam):** `MoveEffect.Rage`; lock-in mirrors rampage/two-turn. On
  hit, a raging creature gains Attack by `IBattleRules.RageAttackStagesPerHit` (Gen 1 = 1) once per
  connecting attack. Full-`Battle` test asserts the **quirk** (Attack rises once per *hit received*).
- **Data fix:** Gen 1 **toxic** → importer layer-2 `BadPoison` override; pinned. Verified via MCP.
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers); all 3 advisories fixed before commit.

### Infra cleanup (2026-06-05, between batches 10 and 11)
Extracted `Battle.SelectMoveAsync` from the duplicated 4-level player/enemy move-selection ternary
(two-turn → rampage → rage → struggle/input) so lock-precedence lives in one place; removed the
unreachable `"bad-poison"` importer arm. Behavior-preserving.

### Batch 11 (moves 101–110) ✅ DONE (2026-06-05)
night-shade, mimic, screech, double-team, recover, harden, minimize, smokescreen, confuse-ray,
withdraw. Two new mechanics (Recover, Mimic) + a correctness fix to the
type-immunity guard. Two new events (`Healed`, `MimicLearned`).
- New capability classes: **`HealContractTests`** (Recover ½ max HP) and **`MimicContractTests`**.
- **Recover (`MoveEffect.Heal`):** heals `MaxHP × IBattleRules.RecoverHealFraction` (Gen 1 = ½); emits
  `Healed` with the *actual* amount.
- **Mimic (`MoveEffect.Mimic`):** copies a random foe move by swapping `PokemonAttack.Base`; revert lives
  in **`Creature.ResetBattleState`** (so Haze's mid-battle reset can't orphan it) — the transient swap
  never leaks into the permanent `MoveSet`.
- **Correctness fix (the immunity seam):** the batch-9 pure-status type-immunity guard now only fires for
  **foe-directed** moves, so a Normal-type self-buff/Recover is no longer wrongly blocked against a Ghost.
  Counter (BaseDamage 0 but foe-directed) stays inside the guard — a failing test caught that.
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers, 4 advisories); all fixed, incl. a **real bug**
  (Haze+Mimic permanent-MoveSet leak).

### Batch 12 (moves 111–120) ✅ DONE (2026-06-05)
defense-curl, barrier, light-screen, haze, reflect, focus-energy, bide, metronome, mirror-move,
self-destruct. Mechanic-heavy: **five** new mechanics (Reflect, Light Screen,
Focus Energy, Bide, Mirror Move). Three new events (`ScreenApplied`, `FocusEnergyApplied`, `BideStoring`).
- New capability classes: **`ScreenContractTests`**, **`FocusEnergyContractTests`**, **`BideContractTests`**,
  **`MirrorMoveContractTests`**.
- **Reflect / Light Screen:** double the holder's Defense / Special vs the matching damage via a new
  `DamageCalculator` `screenDefenseMultiplier` param (crits bypass screens, Gen 1). Factor on
  `IBattleRules.ScreenDefenseMultiplier` (Gen 1 = 2).
- **Focus Energy:** the Gen 1 *bug* (quarters crit instead of ×4) lives in `Gen1BattleRules.GetCritChance`;
  test pins the ÷4 quirk.
- **Bide:** lock-in; release deals `accumulated × IBattleRules.BideDamageMultiplier` (Gen 1 = 2),
  typeless/never-miss. **Accumulation runs in every damage-category branch** (a seam-review BLOCK caught
  the original Standard-only gap).
- **Mirror Move:** re-executes the foe's last move via an inner action; fails if the foe hasn't moved.
- Seam-review gate: BLOCK → 2 doc blockers (per-gen XML docs for Bide seam members) + 4 advisories, all
  fixed; the Bide all-category accumulation gap was the substantive one.

### Batch 13 (moves 121–130) ✅ DONE (2026-06-05)
egg-bomb, lick, smog, sludge, bone-club, fire-blast, waterfall, clamp, swift, skull-bash.
 Pure **coverage + data-fidelity** batch — no new engine code, events,
schema, or seam. Only production change: three Gen 1 importer data fixes.
- New capability class: **`NeverMissContractTests`** (swift).
- **lick is Ghost-type** — 0× vs Normal *and* (the Gen 1 bug) 0× vs Psychic; folds the immunity into the
  calc (emits `DamageDealt` at 0, not `MoveHadNoEffect`).
- **Three importer data fixes (layer-2 + name-match), pinned:** **skull-bash → TwoTurn** (Gen 1 plain
  charge); **fire-blast** burn 30%; **waterfall** no secondary (the 20% flinch was Gen 4).
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers). Surfaced the pre-existing flaky OHKO test (fixed batch 16).

### Batch 14 (moves 131–140) ✅ DONE (2026-06-05)
spike-cannon, constrict, amnesia, kinesis, soft-boiled, high-jump-kick, glare, dream-eater, poison-gas,
barrage. One new mechanic (Dream Eater) + two importer mappings. No layer-2
override needed.
- New capability class: **`DreamEaterContractTests`**.
- **Dream Eater (`MoveEffect.DreamEater`):** fails on a non-sleeping target (reuses `MoveMissed`, the
  state-precondition path). The sleep requirement is **gen-invariant**, so inline, not on the seam. The
  50% drain heal rides on `DamageCategory.Drain`.
- **Two importer mappings:** high-jump-kick → Crash; dream-eater → DreamEater.
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers).

### Batch 15 (moves 141–150) ✅ DONE (2026-06-06)
leech-life, lovely-kiss, sky-attack, bubble, dizzy-punch, spore, flash, psywave, splash (**9 of 10** —
Transform deferred). Two new engine bits, rest coverage-only.
- **Psywave (`DamageCategory.Psywave`):** variable damage = random 1..floor(1.5 × user level), ignoring
  Attack/Defense, type, STAB, crits. Magnitude on the seam (`IBattleRules.RollPsywaveDamage`).
  **`PsywaveContractTests`** exercises the *quirk*, not just the import mapping.
- **Splash (`MoveEffect.Splash`):** Gen 1 no-op — new `ButNothingHappened` event. Inline (gen-invariant).
- **Layer-2 importer data overrides, pinned:** **bubble & constrict → 33% Speed drop** (also corrects
  batch-14 constrict); **dizzy-punch → no secondary**; **sky-attack → flinch chance cleared**.
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers).

### Batch 16 (moves 151–160) ✅ DONE (2026-06-06)
acid-armor, crabhammer, explosion, fury-swipes, bonemerang, rest, rock-slide, hyper-fang, sharpen
(**9 of 10** — Conversion deferred). **779 .NET.** One new mechanic (Rest) + bonemerang mapping; rest
coverage + one data fix.
- **Rest (`MoveEffect.Rest`):** self-targeting heal+sleep. Fully restores HP, overwrites status with
  `Sleep`, forces sleep for a fixed `IBattleRules.RestSleepTurns` (Gen 1 = 2; on the seam). Fails at full
  HP via `MoveMissed`. **`RestContractTests`** + a full-`Battle` forced-skip test (asserts the foe is never slept).
- **Bonemerang:** importer → `MoveEffect.MultiHit` + `MultiHitCount=2` (reuses double-kick/twineedle).
- **Layer-2 data fix, pinned:** **rock-slide → flinch cleared** (Gen 1 had no flinch; Gen 2 added 30%).
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers). Reviewer flagged a potential self-vs-foe status
  leak on Rest; verified the row's `StatusEffect` is None, then guarded + pinned it.

### Batch 17 (moves 161–165) ✅ DONE (2026-06-07) — FINAL COVERAGE BATCH
tri-attack, super-fang, slash, substitute, struggle. One big mechanic
(Substitute) + a data fix; rest reuse.
- **Substitute (`MoveEffect.Substitute`):** costs floor(maxHP/4) HP, raises a decoy with floor(maxHP/4)+1
  HP; fails if one's up or HP ≤ cost. **Cross-cutting:** added one shared `DealDamageToTarget` helper that
  absorbs into the decoy and routed **every** damage path through it (Standard/Drain, Fixed, LevelBased,
  OHKO, SelfDestruct, SuperFang, Psywave, Counter, **and Bide unleash**) — closing the "hook on only the
  Standard path" leak class. While up, the decoy shields status/stat-drop/confusion — snapshotted at impact
  so the shield still blocks on the **breaking** hit. 3 new events. `SubstituteContractTests` covers
  create/cost, absorb, break+overflow, fail cases, shields, breaking-hit shield, full-`Battle` persistence.
- Reused/coverage: super-fang (`SuperFangContractTests` + data pin); slash (single-turn high-crit); struggle.
- **Layer-2 data fix, pinned:** tri-attack → no secondary in Gen 1.
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers). Advisory fixed: secondary-shield snapshotted at impact.

### Type/identity-mutation batch — Transform (144) + Conversion (160) ✅ DONE (2026-06-07)
 The two deferred identity/type-mutation moves — covered together so the
snapshot/restore machinery (wider than Mimic's) is built once. No schema change, no new seam, no
layer-2 override (only the `Effect` name-mapping was added).
- **Shared identity-snapshot machinery:** new `BattleState.OriginalIdentity` (an `IdentitySnapshot` of
  pre-mutation types, the four non-HP battle stats, SpeciesId, original moveset wrappers) +
  `Creature.SnapshotIdentityForMutation()` (captures **once**) and `RestoreOriginalIdentity()`.
  `ResetBattleState()` restores before the `Battle = new()` swap, and `Battle`'s end cleanup calls it
  alongside `RestoreMimickedMove()` — same leak-proofing as Mimic. Added `StatStages.Copy()`.
- **Transform (`MoveEffect.Transform`):** copies the target's types, Atk/Def/Spec/Speed, stat stages,
  SpeciesId, full moveset (each move at `min(5, max)` PP); HP/MaxHP/level stay the user's. Self-affecting.
  New `TransformedInto` event.
- **Conversion (`MoveEffect.Conversion`):** copies the foe's Type1/Type2 onto the user (the Gen 1 mechanic
  — Gen 2+ matches one of the user's own moves instead, kept inline + documented). New `ConvertedType` event.
- Tests: `TransformContractTests` + `ConversionContractTests` (incl. the shared-machinery proof:
  Conversion-after-Transform still restores the true pre-Transform original). Both pinned.
- Seam-review gate: PASS-WITH-ADVISORIES (0 blockers, 2 advisories fixed): pinned `StatusEffect == None`
  on both moves + asserted the foe's status stays None; named both in the `targetsFoe` immunity-guard comment.

### Resolved coverage-era tech debt ✅
- **Flaky OHKO tests** (fixed batch 16): both `OHKOMove_*` tests relied on level implying speed, but
  randomised DVs flipped order. Rewrote to set Speed explicitly + renamed to the speed framing
  (`OHKOMove_FailsIfTargetFasterThanSource` / `OHKOMove_FaintsTargetIfSourceAtLeastAsFast`) — Gen 1 OHKO
  is a Speed compare (`IBattleRules.OneHitKoSucceeds`), not the level check Gen 2 added.
- **Fixed-2 multi-hit mover**: bonemerang — done in batch 16.
- **Rampage reuse**: petal-dance — done in batch 8.
- **Gen 1 type immunities** (batch 8): Poison→poison, Fire→burn, Body Slam→Normal-paralysis, Grass→Leech
  Seed, Ghost (0×) for fixed/level-based/OHKO/Super Fang/Counter — all on the seam. Remaining edge: Counter
  still only answers standard-path damage (documented simplification — see `TODO.md`).
- **Seam audit (2026-06-04):** fixed two move-specific damage quirks that leaked out of the seams: (1)
  **OHKO success** was using the Gen 2+ level rule → now `IBattleRules.OneHitKoSucceeds` (Gen 1 Speed
  compare); (2) **Self-Destruct/Explosion Defense-halving** was an inline `/2` mutating `Target.Attributes`
  → now `IBattleRules.SelfDestructDefenseDivisor` passed into `DamageCalculator`.
- **Gen 1 move-data fidelity** is data-driven via the `past_values` resolver; **secondary chances/targets**
  that `past_values` can't express are a short, verified override block in the importer (see batch 7).

---

## Web UI — Phaser Canvas & Animations ✅ DONE

### Phaser Canvas ✅ DONE
- [x] `phaser` + `mitt` npm dependencies added to `ClientApp`
- [x] `BattleCanvas.tsx` — mounts Phaser `Game` lazily (dynamic import, separate chunk); destroys on unmount
- [x] `BattleScene.ts` — loads front/back sprites, diagonal layout, entry slide-in animation with Web Audio cries
- [x] `PhaserBridge.ts` — typed mitt emitter; React dispatches `playMoveAnimation` / `playFaintAnimation`; Phaser emits `animationComplete` back
- [x] `AudioEngine.ts` — Web Audio API synth: `playCry`, `playFaintCry`, `playHit`, `playTick`
- [x] CSS sprite `<img>` placeholders replaced by the Phaser canvas; React retains HP/status/nameplate overlay layer

### Animations ✅ DONE
- [x] Entry: sprites slide in from edges with species cries; idle bob tween starts after entry
- [x] `MoveUsed` → attacker lunges; target white-flash + `playHit()`
- [x] `DamageDealt` → `UPDATE_HP` fires immediately (CSS transition); log message after 650ms
- [x] `CreatureFainted` → sprite slides down + fades with `playFaintCry()`; log after
- [x] `LeveledUp` → XP bar fills to 100% then resets; log after
- [x] All events enqueued — log text always appears **after** the relevant animation (Gen 1 feel)
- [x] Move menu re-enabled only after animation queue drains (`animationComplete` bridge event)
- [x] `useBattleHub` state gains `animating: boolean`; FIGHT + move buttons check `phase === 'choosing' && !animating`
- [x] **Transform (Ditto/Mew) morphs the sprite (2026-06-12).** `TransformedInto` now carries `IntoSpeciesId`;
  a `transformSprite` bridge command morphs the transforming side's sprite in place (player → back sprite,
  enemy → front sprite) with a scale-pulse cue, and `resetPlayerSprite` reverts the player on a win (Transform
  is undone at battle end; the enemy self-corrects via the next `spawnEnemy`). The Transform *mechanic* was
  already fully Gen-1-faithful (verified vs Bulbapedia: copies species/types/stats/stages/moveset@5PP, keeps
  own HP/level/status, reverts at battle end) — this was the only missing visual.

---

## Tech Debt / Cleanup — Done ✅

- Remove dead scaffolding (`Body`, `Brain`, `BodyPart`, `CreatureType`, etc.)
- `.gitignore`, `.gitattributes`, `.editorconfig`, `global.json` (SDK pin)
- EF Core migrations; `EnsureDatabaseCreated()` calls `Database.Migrate()`
- `StatStages` struct→class (silent mutation fix)
- `AsNoTracking()` on all read-only DB service methods
- Pending-session TTL in `GameSessionManager` (2-min eviction)
- `AlwaysHitRules` test helper (eliminates 1/256-miss flakiness)

### Architecture Review (2026-06-01) — resolved items

#### 1. Web battle lifecycle — disconnect leak + broken reconnect + swallowed errors ✅ DONE
`SignalRInput.ChooseMoveAsync` awaited a TCS with no cancellation path and `BattleHub` had no
`OnDisconnectedAsync`, so every abandoned battle leaked the input + both `Creature`s + the loop task.
- [x] `SignalRInput`: `_cancelled` flag + `Cancel()` that calls `_tcs?.TrySetCanceled()`; `ChooseMoveAsync`
  throws `OperationCanceledException` on entry if cancelled.
- [x] `BattleHub.OnDisconnectedAsync` → `manager.AbandonBattle(connectionId)` → `Cancel()`.
- [x] `GameSessionManager`: wrap the `Task.Run` body in try/catch — swallow/log `OperationCanceledException`
  at debug, other exceptions at error.
- [x] **Reconnect** — active battles keyed by `gameId`; `SignalRBattleEventEmitter` resolves the current
  connection per-emit; `OnConnectedAsync` with the same `gameId` rebinds (`AttachConnection`). Disconnect
  arms a 40 s grace timer (`DetachConnection`) that abandons only if no reconnect arrives. Verified e2e.

#### 2. Pull `BattleState` extraction forward ✅ DONE
`Creature` conflated persistent identity, transient battle state, and behaviour; `ResetBattleState()` was a
hand-maintained reset list (the `StatStages` struct→class bug was exactly this fault).
- [x] Extracted transient fields into `BattleState` (`Creature/BattleState.cs`), held as `Creature.Battle`.
- [x] `ResetBattleState()` is now `=> Battle = new BattleState()` — whole-object swap. Locked in by
  `ResetBattleState_ReplacesWholeBattleState_ClearingEveryTransientField`.
- [x] **Delegating properties** on `Creature` so the ~120 call sites stay unchanged. Save split is ready:
  persist Creature minus `Battle`. *(Optional future cleanup — migrate call sites to `creature.Battle.X`
  and drop the facade — deferred; see `TODO.md` tech debt.)*

#### 4. Speed tie-break uses RNG as a sort key ✅ DONE
`Battle.cs` called `.ThenBy(_ => Random.Shared.Next())` inside the `OrderBy` comparator (ill-defined key).
- [x] Now draws the tie-break once (`int tieBreak = _rng.Next(2)`) via the injected `IRandomSource`.

#### 5. DbContext via `new()` instead of DI ✅ DONE
`GameController` / `SpeciesController` did `new PokemonDbContext()` / `new MovesDbContext()` (lost pooling).
- [x] Registered `AddDbContextFactory<…>()` in `Program.cs`; both controllers inject `IDbContextFactory<T>`
  and use `CreateDbContextAsync()`. Verified at runtime.

#### 6. Frontend battle-log queue was structurally racy ✅ DONE
The imperative enqueue/waitForBridge/delay choreography in `useBattleHub` (two bugs: permanent freeze +
listener leak).
- [x] Split into a **pure** `expandEvent(...) → { now, steps }` (`battle/timeline.ts`) + a small **driver**
  (`useBattleTimeline`) that plays steps one at a time; `useBattleHub` slimmed to connection + reducer.
- [x] Sequencing/timing/text unit-tested without a browser (`timeline.test.ts`, 15 Vitest cases).
- [x] Playwright E2E landed (9 specs via the `?e2e=1` seam).
- [x] Full-flow parity verified live (Puppeteer + Playwright faint→winner play-through).

#### 6a. Code-review cleanups (batches 11–13, 2026-06-05) ✅ (one item deferred — see `TODO.md`)
- [x] **Importer name-dispatch consolidated** — the ~20-arm `else if (Name == …)` chain replaced by a
  `static readonly Dictionary<string, MoveEffect> Gen1MoveEffects`.
- [x] **`AttackAction.ExecuteInner(Attack)` helper** — Metronome and Mirror Move share one helper.
- [x] **Bide "typeless" contradiction resolved** — release no longer records `LastDamageTaken`, so Bide is
  non-counterable like the other non-standard categories. Pinned by `BideDamageIsTypelessAndNotCounterable`.
- [x] **Mirror Move filter/comment made consistent** — dropped the dead `last.Effect != MirrorMove` check.
- [x] **`Creature.cs` delegating-prop alignment** normalised.
- [x] **PP-skip predicate named** — `isLockedInContinuation` local.

---

## Known Gaps — resolved ✅
- ~~`GameController.BuildCreature` uses random moves~~ — **fixed** by the Learnset System (initial moveset
  now learnset-driven).

---

## Fixed ✅ (battle/UI bugs)
- **Gen 1 binding (Wrap/Bind/Clamp/Fire Spin) was a Gen 1 / Gen 2 hybrid (2026-06-12).** The trapped foe lost
  its turn (Gen 1) but the attacker was free to use other moves and the victim took a separate 1/16-HP
  end-of-turn "hurt by the bind" residual (both Gen 2). Fixed to true Gen 1 (Bulbapedia-confirmed): the BINDER
  is now locked into re-using the move every turn — new `BindingMechanic : ILockInMechanic` whose `ForcedMove`
  re-forces the move while the victim's counter is alive (`BattleState.BindingMove`/`BindingTarget`); the victim
  still can't act; the 1/16 residual is gone (the re-hit IS the damage). Removed the now-dead `BindingDamage`
  event and `IBattleRules.BindingDamageDenominator` (they return with the Gen 2 residual). Proven by
  `BindingInteractionTests` (binder locked into Wrap, ignores its scripted Tackle; foe never gets a move off).
  `/audit` PASS-WITH-ADVISORIES (0 blockers; the per-re-hit-vs-locked-first-hit-damage nuance is deferred +
  documented inline). Level-up stat-panel column-spacing CSS bug + its E2E guard landed the same day.
- Post-feature gen-seam + smell cleanup (2026-06-02): closed three seam leaks surfaced by the
  Learnset/confusion work — confusion self-hit chance (`ConfusionSelfHitPercent`), STAB (`StabMultiplier`),
  and the EffectChance read (`GetSecondaryEffectChance` + `SecondaryEffectKind`) are now all on
  `IBattleRules`; `CalculateConfusionDamage` reads stats via `GetOffensiveStat`/`GetDefensiveStat`. Killed
  the 5× duplicated `IBattleRules` test doubles with a `TestSupport/DelegatingBattleRules` base. Centralised
  move-selection policy in `LearnsetMoveSelector.SelectWithFallback`. Added the generation-agnostic checklist
  + definition-of-done in `GENERATION_SEAMS.md §5.0`. 179 tests green.
- Enemy "only ever uses one status move": the enemy ran on `AutoSelectInput`, which always returns slot 0;
  `WeightedSmart`/`CanonicalLatest` order ascending by learn level, so a level-1 status move landed in slot 0.
  Fixed by adding `RandomMoveInput` (uniform pick among PP-available moves, `IRandomSource`-seamed) and
  wiring it as the enemy input. Covered by `ConfusionAndInputTests` + verified live.
- Confusion-inflicting moves did nothing: confusion is a per-battle counter (`ConfusedTurns`), not a
  `StatusCondition`, and nothing set it. Fixed end-to-end: `MoveEffect.Confuse` + `IBattleRules.RollConfusionTurns`
  (Gen 1: 2–5 counter), an `AttackAction` `Confuse` case, a `ConfusionStarted` event, and the importer maps
  ailment `"confusion"` → `Confuse`. Covered by `ConfusionAndInputTests` + verified live.
- Attack cadence (Gen 1 feel): the lunge + flash played **before** the "X used MOVE!" line, and the HP bar
  snapped to its end-of-turn value when a move was chosen. Fixed by announcing the move first then animating,
  and routing `TurnStarted` **through the timeline**. Locked by Vitest + `cadence.spec.ts`.
- Gen 1 physical/special split miscategorised 18 of 110 damaging moves: the importer copied PokeAPI's
  `damage_class` (the Gen 4+ split), but Gen 1 decides physical/special by the move's **type**. Fixed in
  `MoveImport.MapToAttack` (derives `AttackType` from `DamageType` via `Gen1DamageCategory`); existing rows
  corrected in place (0 mismatches). See `DATA_IMPORT.md` §4.1/§6.
- Battle log froze on faint: `BattleScene.destroy()` was dead code, so `bridge.on` listeners leaked across
  canvas remounts and a stale scene's `playFaintAnimation` threw — now removed via `SHUTDOWN`/`DESTROY` scene
  events. Hardened the queue (`drainQueue` try/catch-continues; `waitForBridge` 3 s timeout).
- Battle-log text polish: move names display formatted (`fury-attack` → `FURY ATTACK`); Gen 1 per-move
  two-turn charge lines replace the generic "is charging up X!"; immunity reads "It doesn't affect X...".
- Metronome (`MoveEffect.Metronome`): picks a random eligible Gen 1 move and executes it in full; pool
  threaded from `GameController` → `GameSessionManager` → `Battle` → `AttackAction`.
</content>
</invoke>
