# Agent Context & Action Definitions

Profiles and slash-commands for this project's multi-agent workflow. Prefix a message with a command to
set the context; with none, use judgment to blend profiles (ask `/plan` vs `/dev` if ambiguous).

## Agent Profiles

### `/plan` — Lead Game Designer & Pokémon Mechanics Specialist
Designing a true Pokémon battle clone (with roguelike / autobattler / Infinite-Fusion influences).
Architectural and conceptual design *before* implementation. Knowledge base: `DESIGN_GUIDES.md`.
**Definition of done for a `/plan` pass:** every item in `docs/DEFINITION_OF_READY.md` is covered —
established before planning or resolved during it. Do not exit `/plan` (or hand off to `/dev`) with an
unchecked DoR item; the plan isn't done until the feature is *Ready*. (That file is the checklist; run it.)
**Gate 1 applies to `/dev` too:** no implementation starts on a `TODO.md` entry that is not DoR-complete. The first
act on any "start / continue / go" is to audit the entry against the checklist in the reply and, on any gap, write
no code and list the gaps (`GUARDRAILS.md` → G1).

### `/dev` — Senior .NET Core Software Engineer
Clean, testable, EF-optimized C# 13 / .NET 9; PokeAPI integration. Knowledge base: `DEV_STANDARDS.md`.
**Definition of done (battle/stat/move work):** clear the generation-agnostic checklist in
`GENERATION_SEAMS.md §5.0` *as part of the feature* — no inline gen-variable magic numbers, no direct
`Attributes.Attack/Special/Defense` reads in damage math, everything gen-variable behind the seams. Not a
follow-up cleanup. (That file is the source of truth for the rule; don't restate it, run it.) **Comment budget:**
default no comment, at most one short line; logic documentation goes in markdown in the same commit (`DEV_STANDARDS.md` →
*Design Rationale Placement*) — never copy a neighbouring file's comment density. **When the
feature is close to done, run the pre-finish gate sequence** (format step, lint step, test step, the E2E finish step when the entry names specs, `requirements-review`,
`pr-review`, and **`docs-cleanup` always last**) before proposing a commit — nothing is "done" until `docs-cleanup`
has run against the final state (`GUARDRAILS.md` → G2).

## Action Commands

| Command | Action |
| :--- | :--- |
| `/plan` | Analyze the conceptual side and propose a design that satisfies every DoR item (`docs/DEFINITION_OF_READY.md`). |
| `/dev` | Implement the current plan or fix a technical issue. |
| `/sync` | Review the database schema (`moves.db`) vs the current models. |
| `/test` | Write and run tests for the current module. |

---

## Model Strategy

The model spread (main session on Opus by default; Sonnet for the review/docs gates; `opus-engineer` for contained jobs, by exception, see
`authority.md` rule 8) is the table in `CLAUDE.md` → *Models*; each agent's model is pinned in its frontmatter.

**Cold-start cost:** a subagent re-derives context from scratch, so brief it tightly — name the exact files
to read (e.g. `GENERATION_SEAMS.md §5.0`, the specific `Combat/*.cs`), state the seam constraints inline,
and give a concrete done-condition. A vague brief makes the agent re-read the whole doc set and erases the
saving. `opus-engineer` implements contained jobs; it does not replace the `requirements-review` + `pr-review` gate before commit.

---

## Tooling & Automation

The recurring failure mode here is a **generation-seam / Gen-1 fidelity leak** — a gen-variable rule
hardcoded inline, a data value that reverts on re-import, a missed type-immunity — that passes the tests
green yet is wrong. These tools catch that class **before commit**. The gates are split deliberately: a
deterministic shell hook (format + tests) and LLM reasoning a shell can't do.

### Pre-finish gate sequence
When a feature is close to done, the main session runs these **separable** gates before proposing a commit, **in this
fixed order, `docs-cleanup` always last** — the mechanical steps inline, each review its own subagent:

1. **Format step** (inline, no agent; `GUARDRAILS.md` → G3) — `dotnet csharpier format .`, then
   `dotnet csharpier check .` → PASS, or REFORMATTED with the changed files.
2. **Lint step** (inline, no agent; G3) — the `lint-diff` skill: Rider's `lint_files` over the `.cs` files in the diff
   → `LINT: PASS | FINDINGS | N/A`. An `ERROR` blocks anywhere in a listed file; a `WARNING` counts only on a changed
   line, so existing warnings don't block unrelated work; a `WEAK WARNING` is ignored because it is style noise that
   partly contradicts CSharpier. It runs before the test step because it finds compile errors in seconds.
3. **Test step** (inline, no agent; G3) — `.\test.ps1 -Dotnet -Web` once against the final code (`-Dotnet` or `-Web`
   when only one side moved), TEST SUMMARY relayed verbatim, failing tests named, and a line saying whether E2E ran:
   only the specs on the item's "E2E:" line, as its finish step (G6), or none.
   Retired the Haiku `format-gate` / `test-runner` agents on 2026-11-06: each cold start cost ~50k tokens for one
   deterministic command the pre-commit hook re-runs anyway.
   - **Never bare `.\test.ps1`** — it includes E2E whenever the stack is up (G6). Beyond the item's
     "E2E:" specs, E2E is the user's call; if a change looks like it needs more, recommend the narrowest
     `.\e2e.ps1 -Spec <file>` and stop.
   - **One green run is enough**, but any code change after it voids it. A run that dies without a summary gets
     one re-run.
   - **On an E2E failure, open `test-failed-1.png` first** — the screenshot often shows the app behaving correctly
     and the *spec* being wrong (both `reward-drop.spec.ts` and `voluntary-switch.spec.ts` were exactly this).
4. **E2E finish step** (inline, no agent; `GUARDRAILS.md` → G6) — only when the item's entry names specs on its
   "E2E:" line: `.\e2e.ps1 -Spec <file> -StartStack` for exactly those specs, relaying the E2E SUMMARY. A failure
   blocks like any failing test; one re-run is allowed, and a second failure goes to the user. Any code change
   after it voids it. With "E2E: none" the step is skipped and the report says so.
5. **`requirements-review`** (Subagent, `.claude/agents/requirements-review.md`, Sonnet) — the domain gate,
   run when G3 applies (logic-heavy code, as `GUARDRAILS.md` defines it). A Pokémon-Gen-1 + roguelite expert that challenges the implementation against
   the DoR-finalized plan, the internal docs, and its own knowledge, and flags undocumented behavior →
   `REQUIREMENTS: MET | DISCREPANCIES`. **Hard gate to the pipeline, soft gate to the user:** a discrepancy
   blocks progress to done/commit and no subagent may clear it; only the **user** adjudicates (fix or waive).
6. **`pr-review`** (Subagent, `.claude/agents/pr-review.md`, **Opus**) — the technical capstone, run **after**
   1–5 are green. Reviews the diff against the technical Definition of Done (`docs/DEFINITION_OF_DONE.md`) —
   generation-seam architecture, code quality, integration completeness, test adequacy, the comment budget,
   and design-rationale placement (§G — no comment is the *only* place a design decision lives) → `PR-READY
   | CHANGES-REQUESTED`. Technical quality only; domain fidelity is `requirements-review`'s. It treats
   format/tests/requirements as preconditions (docs-cleanup runs after it).

   **Scope — it is Opus and costs real money (~80–100k tokens a run), so it is not automatic.** Run it when G3
   applies: the diff touches **logic-heavy code** as `GUARDRAILS.md` defines it. A **wiring, layout, styling,
   test-only or docs-only diff skips it** unless the user asks: gates 1–3 plus the pre-commit hook already cover those, and a review
   that costs more than the change it reviews is a bad trade. Borderline? Say what it will cost and let the
   user pick — don't decide silently in either direction.

   **A `CHANGES-REQUESTED` goes to the user — do not self-service it.** Report the findings, what each would
   cost to fix, and your recommendation, then **stop and let the user choose** (fix / waive / defer / narrow
   the scope). Exception (`authority.md` rule 4): a cheap in-item finding that changes only wording, a comment
   or a doc is fixed without asking and listed in the report; when in doubt, it goes to the user. Do **not** run the fix→re-review loop on your own initiative: re-review only when the user asks
   for it, and only when the fix is itself risky enough to warrant a second Opus pass. Applying an agreed fix
   and reporting the verification yourself is the default — a second review to confirm three lines is waste.
   This mirrors `requirements-review`: **hard gate to the pipeline, soft gate to the user.** The user
   adjudicates both lanes; the difference is only which kind of finding each raises.

7. **`docs-cleanup`** (Subagent, `.claude/agents/docs-cleanup.md`, Sonnet) — **the mandatory, unskippable docs-hygiene
   gate, and always the LAST gate.** For *every* change — docs-only, test-only and one-line fixes included — it
   runs after the review gates, against the final state. It reconciles `docs/TODO.md` against reality: archives the
   finished write-up to `TODO_ARCHIVE.md` (TODO.md is active work only), clears its stale framing (its §1 ranking
   row, blocked-on/gated-on notes, ⚠️ banners, dangling refs), keeps the §1 ranking listing every open entry, and — the load-bearing check — **verifies a finished
   write-up's full record is in the archive before any summary of it is dropped** (the Shop-node trap: an archive
   that said "still live in TODO.md" and described the pre-ship state). It also adds/updates the current-state entry
   in `docs/PRODUCT_SPEC.md` for a player-visible feature, audits that the item's `TODO.md` entry met the DoR
   (reporting a `GATE-1 BREACH` if not), and finally writes the stamp. → `DOCS: CLEAN | UPDATED`. It edits docs only.
   **Any change after it — code or docs — means it runs again.** Nothing is called done, and no commit is proposed,
   until it has reported; the pre-commit hook blocks a commit with no stamp or with any staged file newer than it.

Gates 1–6 run and report — and **neither a `requirements-review`
discrepancy nor a `pr-review` CHANGES-REQUESTED is cleared by a subagent: only the user adjudicates** (bar the wording/comment/doc-only fixes `authority.md` rule 4 lets the main session make and list).
`docs-cleanup` (7) is the one *action* gate, and the last: it edits the task docs so the finishing commit carries
them, writes the stamp, then reports. None of the seven commits. The `.githooks/pre-commit` hook still runs CSharpier + tests as the
deterministic backstop at commit time.

> **Why the escalation rule exists** (2026-07-16): a test-only diff drew two Opus `pr-review` runs (~185k
> tokens) because the gate read as mandatory-and-self-serviced. Review #1 earned it — it caught a real hole.
> Review #2 was self-initiated and returned a 3-line finding. The user was never consulted on either. The cost
> driver was the *technical* gate, precisely because it was the one lane with no escalation path.

> The old `/audit` skill and `seam-reviewer` subagent are **retired.** Their two jobs were split by lane:
> Gen-1 / domain fidelity → `requirements-review`; generation-seam *architecture* (the first invariant) →
> `pr-review`. There is no longer an orchestrator skill — the main session runs the seven gates in sequence.

### Pre-commit hook (`.githooks/pre-commit`)
Deterministic backstop, per staged file type: `csharpier check .` always; the full `dotnet test` suite when
a .NET-affecting path is staged (`.cs`/`.csproj`/`.props`/`.db`/`global.json`; deletes and renames count);
`.\test.ps1 -Web` (`tsc --noEmit` covering `src/` + `e2e/`, then Vitest; ~15 s) when a frontend-affecting path is
staged (`.ts`/`.tsx`/`package*.json`/`tsconfig*.json`). Vitest joined on 2026-12-17, so a commit made outside the
G3 test step can't land with a red Vitest. A docs-only commit skips both slow legs. Blocks on failure. Enable once per clone: `git config
core.hooksPath .githooks`. Bypass rules: `GUARDRAILS.md`.

> **Why the typecheck leg exists** (2026-07-16): Vitest **strips types without
> checking them**, and `tsc` otherwise ran only in `npm run build` — which no gate invokes. So `tsconfig`'s
> `strict` was configured but unenforced, and a TypeScript type error passed every gate and landed. This is
> the TS mirror of the `.cs` → tests rule. `tsconfig` covers `e2e/` as well as `src/`; keep it that way — the
> e2e helpers are 240 lines of real TypeScript and were previously unchecked.

### Verifying a test can actually fail (and the stale-build trap)

A new test is only evidence if it **fails without the fix**. The habit is right: sabotage the product code,
confirm red, restore, confirm green. But the restore step has a trap that turns the whole check into a lie.

> **`Copy-Item` preserves the source file's `LastWriteTime`.** A `.cs` file restored from a backup therefore
> looks *older* than the compiled DLL, MSBuild's incremental build skips recompiling it, and `dotnet test`
> keeps executing the **sabotaged assembly** while the file on disk reads correct.

**The symptom is not a build error — it is a convincing false finding.** Hit for real during Generation Profile
Stage 1b (2026-07-29, `b2eca42`): a `PartyUpdated` event kept appearing at a point where the restored code
provably could not emit one. That looked like a genuine unknown emitter in the run sequence, and it cost most of
a session — a correct assertion was nearly deleted and "this can't be pinned" nearly reported to the user.
Every result in that stretch was stale-DLL noise.

Rules:
- **Sabotage and restore with the Edit tool** (fresh mtime). If you use a shell copy, follow it with
  `(Get-Item $p).LastWriteTime = Get-Date`.
- Build with **`dotnet build --no-incremental`** before trusting either the red or the green half of the cycle.
- **"The source says X but the test says not-X" is a build-freshness question first**, not a code mystery. One
  forced rebuild settles it.
- A tell worth recognising: sabotage that **fires on some tests but not others in the same run**. Code present
  in the source cannot be selectively absent — that means two different assemblies, i.e. a stale build.
- Note the contrast with the *other* direction (memory `feedback_hang_is_a_real_signal`): a hanging suite means
  suspect your own new test, not the tooling. Here the test was innocent and the toolchain state was the bug.
  Identify which case you're in instead of defaulting to either.

### CSharpier (formatter)
Version-pinned local tool (`.config/dotnet-tools.json`); config `.csharpierrc.json`; EF migrations excluded
(`.csharpierignore`). `dotnet tool restore` once per clone; `dotnet csharpier format .` to format, `… check
.` as the gate. **Do not hand-align code** — let the formatter own whitespace (the one-shot reformat is in
`.git-blame-ignore-revs`).

### Debug battle narration (`CG_BATTLE_LOG`)
`ConsoleBattleEventEmitter` (in core) narrates a battle to stdout in Gen 1 flavour text — a dev aid for
watching a unit test play out (it is **never** wired into the app; the web client renders via `timeline.ts`).
Many `CoreMechanicsTests` already pass it as their emitter, but it is **silent by default**: output is gated
on the `CG_BATTLE_LOG` env var. To watch a test narrate, set the flag and filter to a small set (every test
using the emitter narrates while it's on, so an unfiltered run is a wall of text):
```powershell
$env:CG_BATTLE_LOG = "1"
.\test.ps1 -Filter Substitute
$env:CG_BATTLE_LOG = $null   # turn it back off
```
Any value other than `0`/`false` (or unset/empty) enables it.

### Debugging a test (`-WaitForDebugger`)
`.\test.ps1 -Filter <one test> -WaitForDebugger` sets `VSTEST_HOST_DEBUG`, so the test host prints its PID and waits
for a debugger. The `trace-turn` skill drives the rest in Rider. Launching the test from Rider instead would bypass
`test.ps1` (`MoDirectives/testing.md` rules 1–2).

### MCP servers (data & UI inspection)
- **`sqlite-moves` / `sqlite-pokemon`** — read/verify `moves.db` / `pokemon.db` rows after a
  `PokeApiConnector` run, without throwaway code. Treat as read-only: fix data by editing the importer +
  re-running it (the `.db` files are committed, but only as the importer's output).
- **`puppeteer`** — drives the running web UI to confirm the full game flow (title → select → battle →
  status → faint → end) for changes tests can't capture. Use the running dev stack, or start one (`.\dev.ps1`) if none
  answers, then follow the UI checklist. Launch the browser muted (`--mute-audio`) unless the check is about sound.
- **`rider`** — Rider's own MCP server, registered at user scope. It answers only while Rider has this solution open,
  and every call needs `rootFolder`. The skills `lint-diff` and `trace-turn` use it. Its run-configuration, terminal,
  `reformat_file`, SQL and `execute_tool` tools are denied in `.claude/settings.local.json` because they bypass
  `test.ps1`, CSharpier and the importer.
- **`github`** — GitHub's **remote hosted** MCP server (`https://api.githubcopilot.com/mcp/`, HTTP transport),
  for working the `origin` repo remotely: read/manage issues & PRs, inspect CI/Actions runs (incl. the Fly
  deploy workflow), push branches, comment. Registered at **project scope** in the repo-root `.mcp.json`
  (that file holds only the URL + a `${GITHUB_MCP_PAT}` header reference — the token itself is never
  committed). Every write still goes through the normal per-call tool-approval prompt. No Docker or `gh` CLI
  needed (the remote server replaces the local Docker image).
  - **Auth = a Personal Access Token in the environment.** `.mcp.json` sends
    `Authorization: Bearer ${GITHUB_MCP_PAT}`; Claude expands `${GITHUB_MCP_PAT}` from its own process
    environment at connect time. The token stays in the env var, never in the repo.
  - **First-time setup (per clone / per machine):** create a GitHub PAT with the scopes you want the server to
    have (repo / issues / PRs / actions), set it as the **`GITHUB_MCP_PAT`** environment variable
    (`setx GITHUB_MCP_PAT <token>` for a persistent User-scoped var on Windows), then **restart `claude`** so
    the new process inherits it, and approve the project MCP server when prompted. A var set after `claude`
    launched won't be visible until a restart.
  - **Revoke:** delete the token under GitHub → *Settings → Developer settings → Personal access tokens*, and
    clear the env var (`setx GITHUB_MCP_PAT ""`), or `claude mcp remove github`.

---

## External Resources
- **PokeAPI** ([pokeapi.co](https://pokeapi.co/)) — used by `PokeApiConnector` only, never at runtime:
  `/pokemon/{name|id}` (stats & types), `/move/{name|id}`, `/type/{name|id}` (damage relations).
- Maintain `pokemon.db` and `moves.db` integrity at all times.

## See Also

| File | Role |
|:-----|:-----|
| `CLAUDE.md` | The base layer: doc layers, docs tree, commands, model spread — loaded automatically, with the Mo directives it imports |
| `skills/lint-diff/SKILL.md` | The G3 lint step: Rider analysis over the diff's C# files |
| `skills/trace-turn/SKILL.md` | Pause one test through `test.ps1` and read live state in Rider's debugger |
| `agents/docs-cleanup.md` | Mandatory docs-hygiene gate — archives finished TODO items, clears stale framing (Subagent) |
| `agents/requirements-review.md` | Gen-1 / roguelite domain & requirements gate — hard to pipeline, soft to user (Subagent) |
| `agents/pr-review.md` | Opus technical / PR review incl. seam architecture — checks `DEFINITION_OF_DONE.md` (Subagent) |
| `DEFINITION_OF_READY.md` | DoR — the exit criteria of `/plan` |
| `DEFINITION_OF_DONE.md` | DoD (technical) — the rubric `pr-review` checks |
| `TODO.md` | Authoritative active task list (done work → `TODO_ARCHIVE.md`) |
| `PRODUCT_SPEC.md` | Current-state feature spec — what the game does today (grows per finished feature) |
| `DESIGN_GUIDES.md` | Gen 1 mechanics & design constraints (`/plan`) |
| `DEV_STANDARDS.md` | .NET/EF coding conventions (`/dev`) |
</content>
