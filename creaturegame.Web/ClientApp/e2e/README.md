# End-to-end tests (Playwright)

Browser-driven tests that exercise the real app: title → mode choice → starter → battle → attack cadence →
status/XP/level-up → the endless chain (win = "a new challenger approaches", faint = run-over/game-over).
They run against the Vite dev server (`:5173`), which proxies `/api`, `/hubs` (SignalR), `/sprites`,
`/audio` to the .NET backend (`:5100`).

## Determinism (client-only)

The test client controls only **starter species, starting level** (`startBattle(page, species, level?)`),
**and its own move each turn** — the enemy (species, level, moves) is server-side random. So the specs lean
on a few patterns instead of a seed:

- **Force a level-up** → start at level 5 (`startBattle(page, 'CHARIZARD', 5)`) and `attackUntilLog(page,
  /grew to level/)`.
- **Force a status/stat effect** → use a *player* move that applies it (e.g. Bulbasaur's Sleep Powder /
  Growth) with a **retry-until-lands** loop (Gen 1 accuracy can whiff; the L50 starter survives the misses).
- **Drive the chain** → `playToNextEncounter` (one win → intermission) / `playToRunEnd` (play to player
  faint → game-over). Both clear every between-node prompt via `answerRunPromptIfPresent`, declining drafts.
- **Reach a deep run state** → `walkSeedsUntil(page, reached, opts)`. Anything gated on a *party larger than
  one* (both switch specs, the acquisition offer) or on *clearing a whole biome* (the Poké Center) is several
  battles deep behind the draft cadence × roll, and **a seed alone is not determinism**: the seed fixes the
  server's RNG stream, but the client's move sequence is what draws from it, so under load a polling loop's
  clicks land on different turns and play out a different run. So the helper walks a list of seeds and keeps
  the first run that gets there, clearing every between-node modal on the way. `playCurrentRunUntil` is the
  same loop without the restart — use it to carry on with the run you already reached instead of paying for a
  second walk. **Two tests that each need the same expensive reach should share one where they can**: the
  second walk is not a fresh coin-flip of the first's odds, it demonstrably fails where the first succeeded.
  Where they *can't* share (answering a prompt consumes it), give them disjoint seed lists instead.
- **Pick the lead by what the state actually needs, and measure it.** Two plausible heuristics are each wrong
  on their own. *Fewest levels to climb* gives a creature too frail to get there (CATERPIE, 21 max HP, died
  every run). *Highest BST* — correct for surviving a whole biome, which is why `poke-center` uses MEWTWO — is
  wrong for anything gated on a **level-up**: XP required per level grows cubically with level while XP earned
  grows only linearly with the level-matched enemy, so DRAGONAIR @ L54 won four battles and gained *no level at
  all*. A level-up reach must be low-level to cross at all (`evolution` CHARMANDER @ L15, `move-replacement`
  VICTREEBEL @ L12).
- **Choose the Poké Center policy** → `pokeCenter: 'heal' | 'leave'` on either loop (default `heal`, via
  `answerPokeCenterIfPresent`). `leave` is for the spec whose target *is* the recovery modal (`poke-center`).
- **Choose the send-in policy** → `switchIn: 'answer' | 'leave'` on either loop (default `answer`: send in the
  first live creature, so a walk whose lead faints moves on instead of hanging). `leave` is for the spec whose
  target *is* the forced send-in (`forced-switch`).
- **Choose the reward policy** → `rewards: 'take' | 'leave'` on either loop (default `take`: the gold). `leave` is for
  the spec whose target *is* a reward card (the benched `evolution` case, which takes the gold itself once it has seen
  the open prompt holds no stone).
- **Choose the draft policy** → `drafts: 'accept' | 'decline' | 'leave'` on either loop. `accept` is the only
  way a party grows past one; `decline` keeps the run flowing while staying a party of one (which matters more
  than it looks — *every* creature that levels is eligible for the level-up prompts, so a drafted creature can
  raise the very modal a spec is waiting on and break its identity assertions); `leave` is for the spec whose
  target *is* that modal. Pass it rather than trusting the `reached` probe to win the race: the probe and the
  loop's answer run a few ms apart, so the loop can answer a modal that renders between them before the spec
  sees it (the acquisition spec once failed exactly so, "VAPOREON joined the party!" logged and no modal left).
- **Assert via DOM + the mitt bridge** (`bridgeEvents(page)` reads `window.__cgEvents`), never canvas pixels
  or wall-clock durations.

Enemy-inflicted status and type-immunity specifics (Confuse Ray / Glare / Thunder Wave) are covered at the
unit/integration layer — forcing them in E2E needs the backend seed hook (Tech Debt #3), not built yet.

**Deliberate gap — the out-of-PP menu (In-Combat Switching, Stage C).** At 0 PP, FIGHT spends the turn as
Struggle on the spot while BAG and SWITCH stay reachable (Gen 1 keeps the whole menu open). There is **no E2E
for it and that is on purpose**: draining a full moveset to 0 PP takes tens of turns across battles, PP is
restored at every Poké Center, and no starter's low-level moveset is small enough to burn out reliably — so
any spec would be long and flaky for a behaviour that is already pinned deterministically at the layers below
(`SignalRInputTests` out-of-PP FIGHT→Struggle + SWITCH-still-honoured, `BattleVoluntarySwitchTests`
`TurnStarted.CanSwitch` true at 0 PP, and Vitest `moveMenu.test.ts` for the client `hasUsableMove` predicate).
Revisit only if a backend test hook makes the state forceable.

## Specs

- `smoke` / `starter-select` — title + Sandbox's 151-species select screen, level slider, confirm → battle.
- `story-start` — the mode choice, Oak's intro, the player's name, a held Enter, the arrow keys between the balls, one ball open among
  three, switching the pick, Escape and NO closing the ball, a level 5 Story start, the badge case and its faces, the pictures on Oak's stage, a run with the
  pictures blocked, and PLAY AGAIN back to the mode choice.
  Every other spec is a Sandbox spec: `startBattle` opens `/select` directly.
- `battle` — entry, the move-menu grid, a chosen move resolves (lunge-before-hit ordering), and a won battle
  is an **intermission** (faint → "a new challenger approaches"), not a terminal "wins!".
- `cadence` — HP doesn't snap to its end-of-turn value at choose-time.
- `endless-chain` — win → intermission + a fresh enemy + carried XP; QUIT → title; play-to-faint → run-over
  summary + game-over screen.
- `level-up` — a low-level win fills XP, levels up with the jingle (`playLevelUpSound`) + stat panel, and the
  panel stays up until the next click on the battle screen.
- `status` — Sleep Powder sleeps the enemy (badge on its nameplate + log line).
- `stat-stage` — Growth raises Bulbasaur's Special. `learnset` — the starter's moves come from its learnset.
- `forced-switch` — a lead faint with a live bench raises the **blocking** send-in modal; the battle continues.
- `modal-accessibility` — Tab stays inside an open modal and wraps instead of reaching QUIT, focus returns on close,
  and Settings stays on top of a run prompt or the game-over overlay that arrives after it; the pinned Run Map traps Tab, and
  Escape under a prompt leaves the map open.
- `reconnect` — a refresh with the reward choice open replays the modal, and once it is picked a refresh does
  not bring it back (R1d-a); a refresh mid-biome keeps the ladder pin on the node in progress (R1d-d), and in
  Story also the map and the place name. All in
  `docs/RECONNECT_RESILIENCE.md`.
- `voluntary-switch` — the SWITCH turn-action: greyed while the starter is alone, a **dismissable** picker
  (BACK spends no turn, the creature already out is a disabled `· OUT` card), and a swap mid-battle.
- **Between-encounter prompts** — every one is a blocking modal parked on a server-side await, so each spec
  asserts *both* answers and that the run flows on either way: `evolution` (Allow / Cancel, a stone that has neither, forced by `?forceStone=1`, and the evolution screen, for the Pokémon on the field and for a benched member), `poke-center`
  (Heal / Skip), `move-replacement` (forget / decline, two-step confirm), `acquisition` (ADD / DECLINE on the
  themed draft, and ADD on a foe caught with a Master Ball, which `?masterBall=1` puts in the bag).
  > The benched `evolution` case leads with KADABRA @ L31: it can't use a stone, so every stone card is for the bench;
  > foes scale to the lead's BST, and its 330 sits among the stone users; it learns and evolves nothing before L37.
  >
  > Where two answers each need their own reach and can't share one, give the two tests **disjoint seed
  > lists** — the second walk is otherwise re-running the first's runs against a backend that has since
  > accumulated abandoned ones, which is when it exhausts every seed the first just succeeded on.
  > Note what "the run flows on" means for a prompt raised by a **level-up**: level-ups are paid out on a
  > *win*, so what follows is the between-encounter flow (reward choice → next node), **not** another turn.
  > Asserting FIGHT re-enables straight after the answer is wrong and fails against a perfectly healthy run.

## Prerequisites

**The full stack must be running** — the backend serves species/move data and drives
battles over SignalR. From the repo root:

```powershell
./dev.ps1          # starts backend (:5100) + Vite (:5173)
```

(Playwright's `webServer` will reuse the running Vite, or start one if needed, but it
does **not** start the .NET backend — so `dev.ps1` or `dotnet run --project creaturegame.Web`
must be up.)

## Running

**Preferred — `./e2e.ps1` from the repo root.** The suite is slow on purpose (serial, and the
`walkSeedsUntil` specs play whole runs), so the script exists to let you run *less of it* and to show
where the time went. It streams Playwright's live output as-is, then prints a summary parsed from the
JSON report: per-file timings (slowest file first), the slowest individual tests, and each failure with
its message and trace/video/screenshot paths.

```powershell
./e2e.ps1                            # whole suite + timing breakdown
./e2e.ps1 -Spec battle.spec           # one file — tab-completes from e2e/*.spec.ts
./e2e.ps1 -Spec battle                # ...bare name is a regex: also matches battle-ui-cues
./e2e.ps1 -Grep "cadence"             # by test title
./e2e.ps1 -Bail                       # stop at the first failure
./e2e.ps1 -LastFailed                 # re-run only what failed last time
./e2e.ps1 -Spec shop -Headed          # visible browser
./e2e.ps1 -Ui                         # Playwright UI mode (watch/pick/inspect)
./e2e.ps1 -Inspect -Spec shop         # Playwright Inspector, step through
./e2e.ps1 -ListOnly                   # what matches, without running (needs no stack)
./e2e.ps1 -Html                       # also write + open the HTML report
./e2e.ps1 -StartStack                 # start/stop the .NET backend for the run
./e2e.ps1 -Ci                         # the CI smoke set (below); starts its own backend + Vite
```

The Playwright config launches Chromium with `--mute-audio`, so a run makes no sound.

Without `-StartStack` the script refuses to run (exit 2) rather than letting 22 specs fail one by one
against a dead backend. `-Workers N` overrides the single worker, but the suite is serial *because
battles are stateful* — treat it as an experiment, not a supported mode.

Raw equivalents, if you'd rather not go through the script:

```powershell
cd creaturegame.Web/ClientApp
npm run test:e2e          # headless, all specs
npm run test:e2e:ui       # Playwright UI mode (watch/inspect)
npx playwright test battle.spec.ts            # one file
npx playwright test -g "cadence"              # by title
npx playwright show-report                    # last HTML report (only if it was run with an html reporter)
```

### In the IDE

- **JetBrains Rider / WebStorm (2023.3+)** auto-recognize Playwright tests — open any
  spec and use the green gutter arrows to run/debug a single test, a file, or the whole
  suite; results appear in the test runner tree. A shared **`E2E (Playwright)`** run
  configuration is checked in at `.run/E2E_Playwright.run.xml` (runs `npm run test:e2e`),
  so it shows in the Run/Debug dropdown out of the box. Specs import directly from
  `@playwright/test` so the gutter detection works reliably.
- **VS Code** — install the *Playwright Test for VSCode* extension; it picks up
  `playwright.config.ts` automatically.

## CI smoke set

`.github/workflows/e2e-smoke.yml` runs a small, fast subset after every push to `master` (and to `ci/**`
branches) on a GitHub-hosted Ubuntu runner. It never deploys, but a deploy needs its green run (below).

- **Its own definition.** `playwright.ci.config.ts` extends the local config, so the local suite is unchanged:
  `smoke`, `starter-select`, `cadence`, `battle-ui-cues`, and `battle`'s *entry* and *a chosen move resolves*
  tests (the move-menu and won-battle tests are dropped by title). It retries a failing test once and starts
  the backend (Dev Mode on) and Vite itself; locally it reuses a running stack.
- **Choosing specs.** Only specs with no seed walk and no raised timeout belong here; the set ran in about 40 s on
  the runner. A slow or walk-based spec stays local.
- **The runner's setup.** The SDK comes from `global.json` and Node 22 matches the Dockerfile. Sprites and cries
  are git-ignored, so the workflow fetches them with the importer's `assets` command, as the Dockerfile does,
  and caches them with the Playwright browser.
- **On a failure** the run is red and its `e2e-smoke-report` artifact holds the HTML report and a trace, video
  and screenshot for each attempt.
- **The deploy gate.** `fly-deploy.yml`'s `check` job looks up the newest smoke run for the tagged commit
  (Actions API, by `head_sha`). Green: the deploy goes ahead. Red: the check fails and names the run. Still
  running: it waits up to 10 minutes. None, as for a tag on a commit that never reached `master`: the check fails
  and says to run "E2E smoke" on the tag from the Actions tab, then re-run the failed deploy. A manual run of
  `fly-deploy.yml` runs only the check, never the deploy. Rejected: re-running the set at deploy time (2–3 minutes
  a deploy, repeating the push run) and starting a run automatically when none exists.

## How it works

- Loading the app with **`?e2e=1`** (what `startBattle` does) puts it in test mode —
  `src/testEnv.ts` reads the param at load. In test mode the app:
  - exposes the Phaser bridge and **records every bridge event** on `window.__cgEvents`
    (so specs assert animation ordering, e.g. lunge-before-hit),
  - exposes **`window.__cgHub`**: `drop()` asks the server to abort the hub connection (a
    deterministic blip; honoured only under Dev Mode), plus `reconnects` and every received
    event type, so `reconnect.spec.ts` can wait for the replay to land (R1d-f). The abort
    resets the socket Vite proxies, so `vite.config.ts` gives Vite a `customLogger` that
    drops that one `ws proxy error … ECONNRESET` line; any other proxy error still prints.
    It has to be the logger: Vite adds its own proxy error handler after any `configure`
    hook, so a hook can't replace that handler. The cost is that a genuine mid-socket reset
    is silent there too, but `.dev/backend.log` still records its cause; and
  - **collapses animation delays** (and shortens the animation-complete wait) so battles
    play through fast while step ordering is preserved.
  Specs therefore import straight from `@playwright/test` (no custom fixture), which keeps
  IDE gutter-detection reliable.
- `helpers.ts` is a small page-object layer (`startBattle`, `chooseMove`, `logLines`,
  `hpWidth`, `bridgeEvents`, `playToEnd`, `walkSeedsUntil`, `playCurrentRunUntil`, `chooseBestMove`,
  `answerPokeCenterIfPresent`, `isShowing`) so specs read as intent.
- Selectors lean on stable semantic classes already in the app (`.btn-new-game`,
  `.species-card`, `.move-btn`, `.log-line`, `.bar-fill`, `.nameplate--*`).

## Division of labour with unit tests

`expandEvent` (the pure event→steps mapping) is covered exhaustively by **Vitest**
(`src/battle/timeline.test.ts`) — text, sequencing, the immunity line, etc. These E2E
specs verify the **wiring** end-to-end (DOM, SignalR, the bridge), not every string.
