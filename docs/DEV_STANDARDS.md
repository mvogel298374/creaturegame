# Dev Standards: .NET Core Development

Guidelines for all `/dev` actions in this project.

## Technical Stack
*   **Runtime**: .NET 9.0 (C# 13.0)
*   **Backend**: ASP.NET Core (`creaturegame.Web`) — REST API, SignalR hub, static file server
*   **Frontend**: Vite + React 18 + TypeScript under `creaturegame.Web/ClientApp/`; SignalR JS client
*   **Database**: SQLite (`pokemon.db`, `moves.db`, `items.db`)
*   **ORM**: Entity Framework Core (three contexts: `PokemonDbContext`, `MovesDbContext`, `ItemsDbContext`)
*   **Namespaces**: `creaturegame.*` for core logic, `creaturegame.Web.*` for the web host, `PokeApiConnector.*` for the data importer.

## Architecture
*   **Entity Framework Core**:
    *   Use `PokemonDbContext` for species data, `MovesDbContext` for move data, `ItemsDbContext` for item data. There is no single `GameDbContext`.
    *   Models are located in `creaturegame/Attacks`, `creaturegame/Creatures`, `creaturegame/Items`, `creaturegame/DB`, etc.
    *   Always use `AsNoTracking()` for read-only lookups before upserts.
    *   All DB operations should handle asynchronous execution.
*   **Generation seams** — any mechanic that varies between generations goes behind an interface, never
    hardcoded: `ITypeChart` (type matrix), `IBattleRules` (crit/accuracy/stat-stage/duration/denominator
    rules — add methods here, implement in `Gen1BattleRules`, never query a generation enum in battle
    logic), `IStatCalculator` (stat formulas, DV/IV, Stat-Exp/EV). The leaks that actually cost us aren't
    `if (gen == 1)` — they're inline gen-variable magic numbers (`* 1.5`, `< 50`), direct
    `Attributes.Attack/Special/Defense` reads in damage math (breaks on the Gen 2 Special split), and
    gen-shaped DB-column reads at battle call sites. **Clear the gen-agnostic checklist + definition-of-done
    in `GENERATION_SEAMS.md §5.0` as part of the feature, before it lands** — deferring it is the trap (the
    debt compounds invisibly until a generation switch forces it all at once). That file is the source of
    truth; this is the summary.

## Design Rationale Placement (comments vs. docs)

**The comment budget.** The codebase is comment-heavy and that is a defect being reduced — do **not** copy the
density of the file you are in. **Default: no comment.** At most **one short line** tied to that exact line (a unit,
a trap, a protocol quirk) or a one-line pointer to the owning doc. **Never** a multi-line block, a multi-paragraph
XML doc, a narration of what the code does, a history note ("used to…"), a TODO/ticket reference, or a restatement
of a Gen 1 fact or generation difference (`GEN_DIFFERENCES.md` owns those; an inline copy goes stale and has been
wrong). Public-API XML docs are one summary line. Anything that is logic documentation — an algorithm, a formula,
a tuning rationale, a state machine, a lifecycle or protocol, a decision or a rejected alternative — goes in a
markdown design doc in the same commit, with at most a pointer in the code. When you edit a file, delete the
comments your change makes stale and add none "to match".

**A code comment may never be the first or only place a design decision is explained.** If a comment states
*why* something is built a certain way — not just what the adjacent code does — that reasoning belongs in a
design doc (`ARCHITECTURE.md` or the relevant per-domain doc: `ENCOUNTER_DESIGN.md`, `GAME_LOOP.md`,
`GENERATION_SEAMS.md`, `GENERATION_PROFILE.md`, `STATE_MODEL.md`, `SPRITE_PRESENTATION.md`, …), written or
updated **in the same commit**, with the comment cut to a short pointer. This is the same discipline
`TODO.md` already gets (doc update rides in the finishing commit, never a follow-up), extended from task
tracking to design rationale generally.

This exists because a repo-wide audit (`TODO_ARCHIVE.md` → *Comment Condensation Pass*) found the failure mode this
prevents, repeatedly: a real design decision — a tuning formula, a "why this and not that," a trap worth
remembering — got made and explained inline while implementing, because that's the path of least resistance
mid-`/dev`, and then existed **only** in that comment. Once that's the pattern the comment has to keep
growing, because it's carrying weight a doc should be carrying.

**What a comment MAY still say**, with no doc detour needed — each **one line**:
- A non-obvious fact about that exact line (a parameter's unit, a control-flow trap), or a pointer to the
  seam/doc that owns the "why".
- A genuinely local gotcha with no broader design content (e.g. "Next's upper bound is exclusive → +1 makes max
  inclusive").
- A seam member's one-line XML doc (what it returns, at most the Gen 1 value); how generations differ lives in
  `GENERATION_SEAMS.md` / `GEN_DIFFERENCES.md`, never in a code comment.

**What must go to a doc first:** a tuning constant with a rationale, a policy/algorithm design (a formula, a
weighting scheme, a state machine), a historical "used to do X, changed because Y," or anything a *different*
file would also need to know to stay consistent. If you're not sure which bucket a comment falls in, ask: "if
this were deleted, could someone reconstruct the reasoning from the docs?" If no, it doesn't belong only in
the comment.

**Checked at `pr-review`** (`DEFINITION_OF_DONE.md` §G) for any diff that reaches that gate; for everything
else, this is a live authoring discipline — extend the plan/doc as the decision happens, don't defer it as
cleanup for later.

## Coding Conventions
*   **Primary Constructors**: Use them for DTOs and simple data structures when possible (though keep models EF-compatible).
*   **Nullability**: Ensure `Nullable` is enabled and handled for API responses (`int?`, `string?`).
*   **Error Handling**: Wrap API and DB calls in `try-catch` with console logging **at the call boundary** (the controller action, hub method or background session task that owns the operation), not inside every internal DB-service accessor. A thin EF pass-through (`PokemonService`/`AttackService`/`ItemService`) can't do anything differently on failure than the boundary already does (log + a controlled error response). History: `TODO_ARCHIVE.md` → "DB services skip try/catch, boundary wrapping is the real convention".
*   **Formatting**: [CSharpier](https://csharpier.com) is the source of truth for C# layout — do **not**
    hand-align code into columns; let the formatter own whitespace. Commands + tool details: `CLAUDE.md`
    (commands) and `AI_CONTEXT.md` → **Tooling & Automation**.
*   **The frontend is deliberately un-linted and un-formatted** (decided 2026-07-17). `ClientApp/` has **no
    ESLint and no Prettier**, and that is a settled choice, not a gap someone forgot to fill: the asymmetry
    with CSharpier is intentional. **Do not add a linter or formatter, and do not re-file its absence as tech
    debt** — if it ever gets revisited, it will be because the user asks, not because a review noticed the
    inconsistency. What *does* police the frontend is the **typecheck**: `tsc --noEmit` runs in the pre-commit
    hook (with Vitest, through `test.ps1 -Web`) on staged frontend-affecting paths (`.ts`/`.tsx`, `package*.json`, `tsconfig*.json`) and as a `TypeScript` row in `test.ps1`, with `tsconfig` covering `e2e/` as
    well as `src/` (**keep it that way** — Vitest strips types without checking them, so nothing else catches
    a type error). Match the surrounding file's existing style by hand.

## Database Management
*   **Property Tracking**: When adding new properties to models (`PokemonSpecies`, `Attack`, etc.), always add an EF Core migration — see `CLAUDE.md` for the migration command. Never use raw `ALTER TABLE`.
*   **Data Sourcing**: Document where each property is drawn from (e.g., PokeAPI `pokemon-species` endpoint vs. `pokemon` endpoint) in `DATA_IMPORT.md` §4, or through DTO naming, not in comments.
*   **Migrations**: All schema changes go through `dotnet ef migrations add <Name>`. `EnsureDatabaseCreated()` calls `Database.Migrate()` which applies all pending migrations automatically.
*   **File Path**: Resolve every SQLite path through `DbPathHelper.GetDatabasePath`; never hardcode one.

## Version Control
*   **File Tracking**: All new or modified files must be tracked by version control. Ensure all relevant files are staged and committed as part of the task.
*   **Cleanup**: When removing files from the project, ensure they are also removed from version control.

## Pre-finish Gates
When a feature is close to done, run the pre-finish gate sequence before proposing a commit — the format
step (CSharpier), the lint step (Rider, the `lint-diff` skill) and the test step (fast suites), all run inline, then the E2E finish step (the specs on the entry's "E2E:" line, when it names any), then `requirements-review` (Gen-1 / roguelite domain fidelity — a hard
gate to the pipeline, soft to the user) and `pr-review` (Opus technical DoD, incl. generation-seam
architecture). The **`.githooks/pre-commit`** hook is the deterministic backstop (CSharpier + tests) at
commit time. All are documented in `AI_CONTEXT.md` → **Tooling & Automation**.

## Testing Standards
*   **Test Naming**: Test methods should clearly and succinctly state what they test without using the word "Test" or "test" as a prefix or suffix.
*   **Folder Structure**: Separate tests from common/setup classes by using a structured directory (e.g., `tests/creaturegame.Tests/Unit`, `tests/creaturegame.Tests/Integration`).
*   **Namespaces**: Test namespaces should match their folder structure (e.g., `creaturegame.Tests.Unit`).

---

## See Also

| File | Role |
|:-----|:-----|
| `CLAUDE.md` | Base layer: doc layers, docs tree with read triggers, commands, model spread — loaded automatically each session |
| `TODO.md` | Authoritative task list; update it when any task completes |
| `PRODUCT_SPEC.md` | Current-state feature spec ("what does the game do today") — grows one entry per finished feature, same discipline as `TODO.md` |
| `AI_CONTEXT.md` | Agent profiles and slash-command definitions |
| `DESIGN_GUIDES.md` | Gen 1 mechanics and design constraints (design counterpart to this file) |
| `STATE_MODEL.md` | Deep-dive: `Creature` permanent/transient state split (`BattleState`) — patterns + Gen 1 domain logic |
| `GENERATION_SEAMS.md` | Deep-dive: generation seams (`ITypeChart`/`IBattleRules`/`IStatCalculator`) — patterns + per-gen domain logic |
| `DATA_IMPORT.md` | Deep-dive: the `PokeApiConnector` import pipeline — import-vs-runtime boundary, PokeAPI→model mapping, Gen 1 decisions |
