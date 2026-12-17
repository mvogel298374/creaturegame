# Definition of Done (DoD) — technical

The **technical** done-criteria for a feature, checked by the `pr-review` subagent (Opus) as the capstone of
the pre-finish gate sequence. Scope is **technical / PR quality**, including **generation-seam architecture**
(the project's first invariant).

One lane is deliberately **not** here, because another reviewer owns it:
- **Domain / Gen-1 requirements fidelity** — is the mechanic faithful, is the *value* the right Gen-1 number,
  does it match the finalized plan and the docs → owned by the `requirements-review` subagent.

`pr-review` treats requirements fidelity as a **precondition** — it does not re-derive it. (Requirements is a
hard gate to the pipeline but soft to the user: only the user waives a requirements discrepancy.)

## Preconditions (green before `pr-review` runs)
- Format step — CSharpier `PASS` or `REFORMATTED`.
- Lint step — `LINT: PASS` or `N/A`, or every finding fixed or decided by the user.
- Test step — the fast suites green.
- E2E finish step — the specs on the item's "E2E:" line passed, or the line says "none" (`GUARDRAILS.md` → G6).
- `requirements-review` — `REQUIREMENTS: MET`, or every discrepancy user-adjudicated (fixed or explicitly
  waived by the user).

## Technical DoD

**A. Generation-seam architecture** (the first invariant)
- No generation check in battle logic (`if (generation == …)`, `"gen1"` strings, `Generation` enum
  inspection). The `Generation` *data column* on learnsets is fine.
- No game-rule magic number inline — multipliers, divisors, thresholds, durations, chances, stage values live
  on `IBattleRules` / `ITypeChart` / `IStatCalculator`, not in the branch. A battle rule, number, formula or message goes behind a seam even when every generation checked so far agrees (`generation-seams.md` rule 4). Only out-of-battle or ancillary code may stay inline, with Mo's waiver (`TODO.md` §9).
- Damage/effect math reads stats via `StoredStats.Of` at `rules.OffensiveStage` / `DefensiveStage`, or `rules.CritStat`, never
  `creature.Attributes.Attack/Special/Defense` directly; no `Attributes` mutation to fake a modifier.
- Every new seam member carries a one-line XML doc naming what it returns (Gen 1 value at most; no later-gen claims, `GENERATION_SEAMS.md` §4.5).
- Litmus: "Is it battle logic: a rule, number, formula or message?" → if yes, it goes behind a seam, even when every generation checked so far agrees (`GENERATION_SEAMS.md` §5.0).

**B. Architecture & design**
- New code is reachable and integrates cleanly — no dead/unreachable branches, no broad rule that shadows an
  existing narrow handler of the same concern.
- No overengineering or scope creep: only what the task requires. No speculative abstractions, no error
  handling for states that can't occur, no half-finished implementations.
- Central-method changes (`AttackAction`, `Battle`, `DamageCalculator`) preserve existing control-flow
  contracts — a "whenever the target takes damage" hook fires in **every** damage-category branch (or via one
  shared helper), not just the Standard path. Transient effects that mutate permanent state are undone inside
  `ResetBattleState`, not only at battle end. A condition that gates an effect is snapshotted at impact,
  before the same action mutates what it reads.

**C. Code quality & conventions** (`DEV_STANDARDS.md`)
- C# 13 / .NET 9 conventions: primary constructors for DTOs, nullable handled on API/DB response types, async
  DB reads with `AsNoTracking()`, API/DB calls wrapped in try/catch with logging.
- Naming reads with the surrounding code; no needless duplication or recompute; test names state what they
  test (no `Test` prefix/suffix). Whitespace is CSharpier's — no hand alignment.

**D. Integration completeness**
- **Any new field on a client-facing wire DTO** — a SignalR `BattleEvent` / `MoveInfo`, *or* a REST payload
  (`BagItemView`, `BagItem`, and the like) — carries both its server-side projection **and** a field-level
  guard test that pins that projection. Engine/unit tests pass while a wire projection is silently missing or
  mis-wired (negated), so this is verified directly, per field. This is a **required** lane, not an advisory:
  a new wire field without a projection guard is `CHANGES-REQUESTED`. "The projection is buried in a
  live-session read, so it's hard to test" is not a waiver — extract a pure helper to make it testable
  (precedent: `GameSessionManager.ProjectBagView`, `EncounterFactory.BuildStartingBag`) and pin it.

**E. Test quality (technical)**
- Coverage matches the change surface: edge and error paths exercised, not just the happy path. A data value
  Gen 1 differs from modern on has a pinning contract test (`SecondaryChanceDataContractTests` or equivalent)
  so a re-import can't silently revert it. (Whether the value is the *correct* Gen-1 number is the requirements
  reviewer's concern; that a pin *exists* is technical.)

**F. Docs & process**
- Any documented model the change alters is updated (`STATE_MODEL`, `GAME_LOOP`, `ENCOUNTER_DESIGN`,
  `GENERATION_SEAMS`, `DATA_IMPORT`, …).
- `TODO.md` updated (task → done / archive) and `PRODUCT_SPEC.md` gains/updates its entry for a finished,
  player-visible feature — both produced by the mandatory `docs-cleanup` gate, which runs **last** (after
  `pr-review`) against the final state. Nothing is done, and no commit is proposed, until it has reported and its
  edits are staged; the pre-commit hook enforces this with a stamp. `pr-review` does not review those docs —
  `docs-cleanup` owns them.
- Commit message proposed; commit only on explicit user approval.

**G. Comment budget and design-rationale placement** (`DEV_STANDARDS.md` → *Design Rationale Placement*)
- **Comment budget:** the diff adds no multi-line comment block and no multi-paragraph XML doc; no comment narrates
  what the code does, records history, cites a TODO/ticket, states what a later generation does, or explains a Gen 1
  fact's reasoning. Naming the Gen 1 value the line itself implements, in one line, is allowed
  (`GENERATION_SEAMS.md` §4.5).
  Anything beyond a one-line pointer or a one-line local gotcha is `CHANGES-REQUESTED`. Matching a neighbouring
  file's comment density is not a defence.
- No comment in the diff is the *only* place a design decision, tuning rationale, or "why this and not that"
  lives. A comment stating *why* (not just what) — a formula's rationale, a policy/algorithm design, a
  historical "used to do X, changed because Y" — has a home in a design doc, with the comment cut to a
  pointer. A comment that's genuinely local (a one-line gotcha tied to that exact line, a seam member's one-line
  contract summary) is fine as-is.
- Litmus: "if this comment were deleted, could someone reconstruct the reasoning from the docs?" If no, it's a
  `CHANGES-REQUESTED`, not an advisory — same enforcement weight as the other DoD lanes.

## Verdict
`pr-review` returns **PR-READY** or **CHANGES-REQUESTED**, with each requested change tied to a DoD lane and
an exact `file:line`. `CHANGES-REQUESTED` is a hard technical gate — resolve before commit.
