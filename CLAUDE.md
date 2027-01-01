# CLAUDE.md

A Gen 1 Pokémon battle clone with a roguelite run layer: .NET 9 engine, ASP.NET + SignalR host, React/Phaser
frontend, SQLite data imported from PokeAPI. "I" and "Mo" in the directives mean the user.

## The four doc layers

This file is where everything starts. The docs are layered, and a higher layer wins over a lower one.

| Layer | Where | What it holds | Who changes it |
|:--|:--|:--|:--|
| 1. Base | `CLAUDE.md` (this file) | The layer map, the docs tree, commands, the model spread | Claude keeps it current (via `docs-cleanup`); Mo approves |
| 2. Mo directives | `directives/MoDirectives/` + `directives/Guardrails/` | Mo's rules, and the guardrails that enforce them | **Immutable to Claude.** Only Mo changes them, or dictates the change |
| 3. Claude directives | `directives/ClaudeDirectives/` | Practice Claude derived from its own work and failures | **Debatable.** Claude proposes and argues changes; Mo has the final say |
| 4. Knowledge | `ARCHITECTURE.md`, `docs/`, `.claude/` | Game and project knowledge: design, mechanics, state, process reference | Updated in the same commit as the work it describes |

**New lessons go to layer 3, not memory.** When Claude learns something from its own work or a correction, it
proposes the addition to `directives/ClaudeDirectives/` and writes it once Mo agrees. Claude's auto-memory holds
only project state and reference material; it never restates a directive.

Layer 2 is always loaded:

@directives/MoDirectives/authority.md
@directives/MoDirectives/planning.md
@directives/MoDirectives/product.md
@directives/MoDirectives/generation-seams.md
@directives/MoDirectives/code-style.md
@directives/MoDirectives/data.md
@directives/MoDirectives/testing.md
@directives/MoDirectives/user-communication.md
@directives/MoDirectives/settled.md
@directives/Guardrails/GUARDRAILS.md

Layer 3 loads `environment.md` and `communication.md` always, and the rest by trigger (tree below):

@directives/ClaudeDirectives/environment.md
@directives/ClaudeDirectives/communication.md

## Docs tree

Read a file **when the task matches its trigger**, not up front.

```
CLAUDE.md                          layer 1, always loaded
directives/
  MoDirectives/  *.md              layer 2, always loaded (imported above)
  Guardrails/GUARDRAILS.md         layer 2, always loaded
  ClaudeDirectives/
    environment.md                 layer 3, always loaded
    communication.md               layer 3, always loaded
    testing.md                     writing, running or debugging tests
    engine.md                      battle, stat, move or event work
    data.md                        importer, database or asset work
    ui.md                          frontend layout work
    rider.md                       using a Rider MCP tool
ARCHITECTURE.md                    the why behind a design; system map; engine at a glance (§1.1); decision log
README.md                          getting started, for humans
docs/
  TODO.md                          starting or finishing any task; the authoritative active list
  TODO_ARCHIVE.md                  only to recover the history of a finished item
  PRODUCT_SPEC.md                  what the game does today (present tense, no history)
  DEFINITION_OF_READY.md           before any implementation (G1) and in /plan work
  DEFINITION_OF_DONE.md            finishing a feature; the rubric pr-review checks
  DEV_STANDARDS.md                 /dev work: .NET/EF conventions, error handling, comment rule in full
  DESIGN_GUIDES.md                 /plan work: Gen 1 mechanics, type balancing, move-import mapping
  GEN_DIFFERENCES.md               a generation fact or quirk (secondary source; pokered outranks it)
  GAME_AVAILABILITY.md             game-version availability lookups
  GENERATION_SEAMS.md              adding a gen-variable rule or a generation; §5.0 checklist
  GENERATION_PROFILE.md            the generation switch: seams + content + region + theme
  STATE_MODEL.md                   touching battle state (Creature permanent/transient split)
  GAME_LOOP.md                     the run/roguelite loop and its event model
  ENCOUNTER_DESIGN.md              encounters, enemy tiers, acquisition channels, the run simulator
  DATA_IMPORT.md                   changing imported data; PokeAPI → model mapping
  RECONNECT_RESILIENCE.md          reconnect/refresh behaviour, replay, abandon timer
  SPRITE_PRESENTATION.md           sprite/cry rendering, the level-up jingle, the stat-change arrow, badges or a Phaser visual-FX pass
  FRONTEND_PLAN.md                 React + SignalR + Phaser structure and intent
.claude/
  AI_CONTEXT.md                    the /plan /dev /sync /test profiles; tooling reference
  agents/*.md                      the gate and helper subagents (models below)
  skills/lint-diff/                the G3 lint step (Rider analysis over the diff)
  skills/trace-turn/               diagnosing battle behaviour: pause one test in Rider's debugger
creaturegame.Web/ClientApp/e2e/README.md   working on the Playwright suite
```

`docs/` mixes game knowledge (design, mechanics, state) with process reference (TODO, DoR, DoD, standards). Both
are layer 4. A new doc goes in this tree and in `ARCHITECTURE.md` §5 in the same commit.

## Projects

- **creaturegame**: the core battle engine, a class library with no entry point.
- **creaturegame.Web**: the ASP.NET Core host (REST, SignalR hub, static files) with the Vite + React + TypeScript
  frontend under `ClientApp/`.
- **PokeApiConnector**: the one-shot importer from PokeAPI into `pokemon.db`, `moves.db`, `items.db`.
- **tools/RunSimulator**: a developer tool that plays many automatic runs and reports levels and losses
  (`docs/ENCOUNTER_DESIGN.md` §9). Not shipped.
- **tests/creaturegame.Tests**: xUnit, under `Unit/` and `Integration/`; namespaces match folders.

Single branch `master`, remote `origin` (GitHub). Fly.io deploys only on tags matching `v*-rc*`
(`.github/workflows/fly-deploy.yml`); pushing to `master` never deploys. Each push to `master` runs the E2E smoke set
(`.github/workflows/e2e-smoke.yml`, `e2e/README.md` → CI smoke set), and a deploy needs that set's green run on the
tagged commit.

## Models

| Who | Model | Job |
|:--|:--|:--|
| Main session | Opus | Default for all work |
| `opus-engineer` | Opus | Contained implementation jobs, by exception (`authority.md` rule 8) |
| `pr-review` | Opus | Technical review (G3) |
| `requirements-review` | Sonnet | Gen 1 / roguelite fidelity review (G3) |
| `docs-cleanup` | Sonnet | Docs gate (G2) |

Also available, currently unused: Fable. Each agent's model is pinned in its frontmatter.

## Profiles

`/plan` (design), `/dev` (implementation), `/sync` (data schema review), `/test` (verification) set the working
profile; definitions are in `.claude/AI_CONTEXT.md`. With no prefix, blend them; if the request could be either
design or implementation, ask which.

## Commands

`dotnet` means the SDK 9.0.200 pinned in `global.json`. On this machine the system `dotnet` is runtime-only, so
use `& "J:\dotnet\dotnet.exe" …`. The repo scripts and the commit hook find it themselves (`DOTNET_EXE` overrides it).

```powershell
dotnet build                          # build all projects
dotnet run --project PokeApiConnector # import data from PokeAPI
dotnet run --project tools/RunSimulator -c Release  # simulate Story runs; --rules, --runs, --places, --stops, --xp, --seed, --leader-items
.\dev.ps1 -NoBrowser                  # start backend :5100 + Vite :5173; exits 0 when both answer, 1 on failure
.\stop-dev.ps1                        # stop the dev stack
```

`.\dev.ps1` runs directly through the PowerShell tool with a ≥90 s timeout (or in the background); never wrap it in
another `pwsh` or `Start-Process`. On failure it names the side that didn't answer, or the foreign process on a dev
port (it never kills those); logs are in `.dev/backend.log` and `.dev/frontend.log`.

**Tests**: all runs go through `test.ps1`.
```powershell
.\test.ps1 -Dotnet -Web       # the fast suites: .NET xUnit + tsc typecheck + Vitest (the gate scope)
.\test.ps1 -Dotnet            # .NET only
.\test.ps1 -Filter <Name>     # .NET subset; a bare word is FullyQualifiedName~, a full --filter passes as-is
.\test.ps1 -Filter <Name> -WaitForDebugger   # the test host prints its PID and waits (trace-turn skill)
.\test.ps1 -Dotnet -HangTimeout 20           # a test running past 20 s is killed and named, not waited on
```
E2E (Playwright, ~4 min, serial, needs the stack, the only suite with real flakes) runs on Mo's request, or as the finish step for the specs an item's "E2E:" line names (G6):
`.\e2e.ps1 -Spec <file>` for the narrowest run, `-Grep`, `-LastFailed`, `-Headed`, `-StartStack`, `-Bail`. Bare
`.\test.ps1` includes E2E whenever the stack is up, so it is off-limits without a request.

**Formatting and hooks** (once per clone: `dotnet tool restore`, `git config core.hooksPath .githooks`):
```powershell
dotnet csharpier format .     # format C#; never hand-align
dotnet csharpier check .      # what the hook runs
```

**EF Core migrations** need `DOTNET_ROOT` pointed at the SDK:
```powershell
$env:DOTNET_ROOT = "J:\dotnet"; $env:PATH = "J:\dotnet;J:\dotnet\tools;$env:PATH"
dotnet ef migrations add <Name> --project creaturegame --context <ContextName> --output-dir DB/Migrations/<Moves|Pokemon|Items>
dotnet ef migrations remove --project creaturegame --context <ContextName>
```
