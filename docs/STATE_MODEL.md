# The Creature State Model — Developer Guide

> **Audience:** new team members / junior engineers picking up the battle engine.
> **Scope:** how a `Creature`'s state is structured, *why* it's split the way it is
> (both the engineering reasoning and the Pokémon Gen 1 domain logic), and the rules
> you must follow when extending it.
>
> **See also:** `DESIGN_GUIDES.md` (Gen 1 mechanics), `DEV_STANDARDS.md` (coding
> conventions), `ARCHITECTURE.md` §1.1 (engine overview).

---

## 1. TL;DR

A `Creature` holds two kinds of state:

| Kind | Examples | Lives where | Survives a battle? |
|:-----|:---------|:------------|:-------------------|
| **Permanent** | `Id` (the individual's per-run identity — stable across evolution, Transform and nicknaming; `0` = unassigned), name (may be a player nickname), species name, level, base stats, DVs, Stat Exp, XP, current HP | directly on `Creature` | yes — this is what a save file will persist |
| **Transient** | status condition, stat stages, sleep/confusion counters, charging flags | `Creature.Battle` (a `BattleState`) | no — wiped at the start of every fight |

The transient half is a separate object, `BattleState`, held as `Creature.Battle`.
**Resetting between battles is a single line — `Battle = new BattleState()` — not a
field-by-field wipe.** That one design choice is the whole point of this model, and
section 4 explains why. One field outlives a switch: `SubstituteRemnant` belongs to the side, not the creature, so
`Battle.BringInMember` carries it to the incoming creature (`GEN_DIFFERENCES.md`, Substitute). Under a
`GuardDuration` of `TurnsOnSide`, the side's guard flags and their `GuardTurnsLeft` counts cross too
(`Guards.CarryAcrossSwitch`; Gen 1 carries none). Only the player side switches today; when enemy parties land, the
enemy's switch must carry both. `Battle` also keeps each side's
`MoveRecord` (the last selected and loaded move, read by Counter and, the selected one, by the turn order, and whether the loaded one is a released Bide) across a
switch, and a send-out clears the foe's `LastMoveUsed` as well as the incoming creature's
(`SendOutClearsBothLastMoves`); an enemy send-out must read the same member (`GENERATION_SEAMS.md` §2, Counter and Mirror Move).
Two more things belong to the battle, not to a creature, and last through switches until it ends: the `ScatteredCoins` total and whether an own
Pokémon has fainted (`GENERATION_SEAMS.md` §2, Pay Day).

---

## 2. The domain: what "transient battle state" actually means

In Pokémon, most of what happens to a creature *during* a fight is meaningless once
the fight is over. If a Pokémon is asleep, confused, has its Attack boosted by Swords
Dance, or is mid-charge on Dig, none of that should carry into the *next* battle as if
nothing happened. That volatile, in-combat data is exactly what `BattleState` holds.

Here is every field, what it represents in Gen 1 terms, and why it's transient.

| Field | Type | Gen 1 meaning | Why transient |
|:------|:-----|:--------------|:--------------|
| `Status` | `StatusCondition` | The **major status**: `Sleep`, `Freeze`, `Paralysis`, `Burn`, `Poison`, `BadPoison`. A creature has at most one at a time. | Reset each fight in this sim — see the **important nuance** below. |
| `SleepTurns` | `int` | Turns remaining asleep. Gen 1 sleep lasts **1–7 turns** (`IBattleRules.RollSleepTurns`); decremented at the start of the sleeper's turn until it wakes. | Tied to the current `Sleep` status. |
| `ConfusedTurns` | `int` | Turns remaining **confused**. Confusion is a *volatile* status (separate from the major status); each turn there's a 50% chance the creature hits itself instead of acting. | Volatile by definition — clears on switch/battle end in canonical Gen 1. |
| `ToxicCounter` | `int` (starts at **1**) | **Bad Poison (Toxic)** escalation. Each tick deals `max(1, MaxHP/16) × counter` and then advances the counter, so Toxic ramps up; under Leech Seed the drain is a tick too, so the counter rises twice a turn (`GENERATION_SEAMS.md` §2, Residual). | Resets to 1 so a fresh battle starts the ramp over. |
| `ToxicOutlivedStatus` | `bool` | A **Toxic whose status was replaced but whose escalation goes on** (pokered's `BADLY_POISONED` bit without the poison). `ReplaceStatus` sets it when Rest or a Full Restore below full HP overwrites a running Toxic and the seam keeps it, so a second Rest keeps it too; waking and thawing don't touch it. `IsBadlyPoisoned` (the `BadPoison` status or this flag) is what the ticks read. Rules: `GENERATION_SEAMS.md` §2, Toxic after a cure. | Volatile: the other cures, Haze on both sides, the per-battle reset and a send-in clear it. |
| `Stages` | `StatStages` | The **stat-stage modifiers**, up to `IBattleRules.MaxStatStage` (6) either way, for Attack, Defense, Special, Speed, Accuracy, Evasion — set by moves like Swords Dance (+2 Atk) or Growl (−1 Atk). | Gen 1 stat stages exist **only within a battle**. |
| `Stats` | `InBattleStats?` | The **stored in-battle** Attack, Defense, Special and Speed (pokered `wBattleMonStats`), which carry the stages and the burn and paralysis penalties. Null until an event writes it; see *Stored stats* below. | Rebuilt from the unmodified stats on every send-in. |
| `IsRecharging` | `bool` | The **Hyper Beam** recharge: after a damaging Hyper Beam, the user spends the next turn doing nothing (spent in `StatusResolver.CanAct`; sleep, freeze, flinch or a trap clears it). | Only meaningful between two consecutive turns of one battle. |
| `IsFlinched` | `bool` | Set when a flinching move lands (e.g. Bite, Stomp); the victim's next `CanAct` spends it and the victim loses that turn. | An unspent flinch (set by the slower attacker) is cleared at turn end unless `IBattleRules.FlinchesSurviveTurnEnd` is true (`GENERATION_SEAMS.md` §2, Rage). |
| `HasLeechSeed` | `bool` | Whether **Leech Seed** is attached — each turn the seeded creature loses HP and the seeder gains it. | Volatile; clears on switch/battle end. |
| `BindingTurnsRemaining` | `int` | On the **trapped victim**: the **Wrap / Bind / Clamp / Fire Spin** trap counter (Gen 1: **2–5 turns**). While > 0 the victim can't act. Gen 1 deals **no residual chip** — damage is the binder re-hitting each turn. | Trap only exists during the fight. |
| `BindingMove` / `BindingTarget` | `PokemonAttack?` / `Creature?` | On the **binder**: the move it is locked into and the victim it is trapping. `BindingMechanic.ForcedMove` re-forces the move while the victim's counter is alive, when `IBattleRules.BindingLocksUser` is true (Gen 1). | Lock only exists during the fight. |
| `BindingDamage` | `int` | On the **binder**: the first strike's damage, which every later binding turn replays (`IBattleRules.BindingContinuationReplaysDamage`); 0 when a type miss started the lock. Cleared with the trap (`StatusResolver.ReleaseTrap`). | Lock only exists during the fight. |
| `IsTwoTurnCharging` | `bool` | Whether the creature is **mid two-turn move** (Dig, Fly, Solar Beam, Razor Wind, Skull Bash, Sky Attack). Set on the charge turn, cleared on the release turn. | Spans exactly two turns of one battle. |
| `ChargingMove` | `PokemonAttack?` | *Which* move is being charged, so the release turn knows what to fire without re-asking the player. | Pairs with `IsTwoTurnCharging`. |
| `ChargePpSlot` | `PokemonAttack?` | The slot a two-turn release pays its PP from: the move's own, or the calling Metronome or Mirror Move slot. Set on the charge turn when `IBattleRules.TwoTurnMovePaysPpOn` is `ReleaseTurn` and the user pays PP (`OpponentPaysPp`); spent and cleared on the release. Rules: `GENERATION_SEAMS.md` §2, Two-turn PP. | Pairs with `ChargingMove`: cleared with it when the charge is lost (`StatusResolver.CancelLockIn`, the "is disabled!" stop) and by a send-in's fresh `BattleState`. |
| `SemiInvulnerability` | `SemiInvulnerability` (`None`, `Flying`, `Underground`) | Whether the creature is **out of reach** after a Fly or Dig charge turn (pokered's `INVULNERABLE` bit; Gen 2 splits it, hence three values). Set by `TwoTurnMechanic` from `IBattleRules.ChargeGrantsSemiInvulnerability`; read by `AttackAction.Connects` through `HitOnSemiInvulnerable`. Cleared by any charge move's release and by the lost turns `LostTurnEndsSemiInvulnerability` names (Gen 1: a confusion self-hit). **Not** cleared with `IsTwoTurnCharging` by full paralysis or "is disabled!", the Gen 1 glitch, and not by Haze. Rules: `GENERATION_SEAMS.md` §2, Fly and Dig out of reach. | Volatile: the per-battle reset and a send-in (`Battle.BringInMember` resets the incoming creature) clear it, so a creature that leaves the field and comes back is within reach. |
| `IsRaging` / `RageMove` | `bool` / `PokemonAttack?` | Set on the **Rage** user once Rage connects: it gains Attack when hit, and `RageMove` is the slot `RageMechanic.ForcedMove` repeats when `IBattleRules.RageLock` is `UntilUserLeaves` (Gen 1). Under `WhileChosen`, `Battle.EndRageUnlessChosen` clears both as another action is chosen. Rules: `GENERATION_SEAMS.md` §2, Rage. | Only meaningful while the user stays in; a switch or a new battle starts clear. |
| `DisabledMove` / `DisabledMoveId` / `DisableTurnsRemaining` | `PokemonAttack?` / `int` / `int` | **Disable**: the locked slot, the move number it held when locked (set with the slot, as pokered's `wPlayerDisabledMove` slot nibble and `wPlayerDisabledMoveNumber`), and the attempts left. Selection (the menu, `Creature.CanSelect`, the AI) skips the slot; the pre-move "is disabled!" check matches the number under `IBattleRules.DisabledMoveCheckMatchesMoveId`, so a Mimic duplicate or a called move with that number is stopped too. Rules: `GENERATION_SEAMS.md` §2, Pre-move checks. | Volatile: Haze, the per-battle reset and a send-in clear it. |
| `MimicSwaps` | `IReadOnlyList<MimicSwap>`, replaced rather than changed in place because a sheet request reads it from another thread (slot, original move, original PP when `MimicCopyPp` replaced it) | **Mimic**: each move slot whose `Base` now holds a copied move, with the move it held first. Mimic writes into the slot `IBattleRules.MimicWritesInto` names: in Gen 1 the slot the user picked this turn, which is the Metronome or Mirror Move slot when one of those called it (`MoveEffectContext.MoveSlot`, as pokered writes at `wPlayerMoveListIndex`). The copy changes the permanent `MoveSet` slot in place, so `Creature.RestoreMimickedMoves` puts every original back, and the slot's own PP too when the copy's PP replaced it (Gen 1 keeps the slot's PP, so it never does). Rules: `GEN_DIFFERENCES.md`, Mimic. | Reverted before any reset (the switch, the per-battle reset, the level-up at battle end); Haze leaves it. |

### ⚠️ Important nuance: status persistence

In **canonical Gen 1**, the major status conditions (`Sleep`/`Freeze`/`Paralysis`/
`Burn`/`Poison`) *persist out of battle* until cured, while the volatile ones
(confusion, Leech Seed, stat stages, binding, flinch, recharge, two-turn) clear when
the Pokémon switches out or the battle ends.

`BattleState.Status` itself is still **transient** — `ResetBattleState()` clears it, so every *battle* begins
from a clean slate. Cross-encounter persistence is layered *on top* by the run loop, not by `BattleState`:

**The multi-creature carry model (`Creature.CarriedStatus`).** Each creature carries its **own** out-of-battle
major status on a permanent-half `Creature.CarriedStatus` field. After a win the `RunDirector` captures the
**finisher's** status via `IBattleRules.CarryStatusOutOfBattle` (Gen 1 reverts Toxic → regular Poison out of
battle) onto that creature, and the next `Battle` sources its `playerEntryStatus` from the incoming lead's own
field. The finisher is the creature *active at the KO* — normally the lead that started the encounter, but since
the forced faint-switch (Phase 4 Stage 3) a mid-battle switch-in can finish instead, so `BattleRunEvent` re-reads
`s.Player` post-battle and captures onto whoever actually ended the fight. So a
poisoned creature **does** stay poisoned between encounters — *and* a benched party member keeps its ailment while
it sits out (each member has its own slot). A Poké Center heal (`Creature.FullHeal`) clears it per member, and so does
a faint where `IBattleRules.FaintClearsStatus` says so (Gen 1: yes), which clears the battle status with it.
Volatiles (confusion, Leech Seed, stat stages, Mist, Focus Energy, X Accuracy, binding, flinch, recharge, two-turn)
are never captured — they die with the per-battle reset, exactly as Gen 1 requires, so a creature that switches out
and back in has lost them.

Because status lives per-creature, a **between-biome lead swap** (Encounter Logic Phase 4 Stage 1d) needs no
status reconciliation: the outgoing lead keeps its own status on the bench, the switch-in enters on its own, and
the previous lead's status can never leak onto the switch-in. (This replaced an earlier single-slot
`RunState.CarriedStatus` that only tracked the active lead and would have dropped a benched creature's status on a
swap.) When the **save system** lands (§7), `CarriedStatus` serialises with the rest of `Creature`'s permanent
half, so a run's whole party persists its ailments.

Both **current HP and carried status now live directly on `Creature`** (its permanent half) — neither is in the
transient `BattleState`. The difference is only in *who touches them*: HP is never captured or re-applied by the
run loop — it's simply always current on the object across battles — whereas major status **is** explicitly
captured after each win and re-applied as the next fight's entry status by the `RunDirector` (so the generation
can transform it out of battle, e.g. Gen 1 Toxic → Poison).

**Curing a status clears both halves.** A switched-out or between-battle creature holds its ailment in *both*
`Battle.Status` and `CarriedStatus`, and the next send-in / opening lead re-applies `CarriedStatus` — so every
cure path (`StatusCures.Clear` for Antidote-line / Full Heal / Full Restore items and the quick-heal
reward, `Creature.FullHeal`, Revive) must null it too, or the "cured" creature re-enters afflicted. The shared
`Creature.ClearMajorStatus` does this in one place, with the sleep and Toxic counters; a new cure path should route
through it rather than touching `Battle.Status` alone. The cure guards (`CanApply`, the reward's `CureStatus` check) test `Battle.Status` only,
so they rely on the invariant that a creature's ailment is never in `CarriedStatus` alone — every capture and
cure above maintains it, and a new path that breaks it would leave that creature uncurable.

**Haze is a narrower reset than a battle-end wipe (`Creature.ResetForHaze`).** The rules pick the fields and the
cure (`GENERATION_SEAMS.md` §2, Haze). Gen 1's `HazeEffect_`
(pokered `engine/battle/move_effects/haze.asm`) only ever touches a specific field list — stat stages and the stored stats (both
sides, back to the unmodified stats); the CONFUSED bit; Disable; Mist; Focus Energy; X Accuracy; Leech Seed; Reflect/Light Screen; and the
"badly poisoned" bit (downgrades to regular Poison, both sides — only the escalation stops, the Poison itself
is never cured on the user's own side; a Toxic that outlived its status stops too). Everything else on `BattleState` — Substitute, Bide, Rampage/Thrash,
Rage, binding, Recharge, two-turn charging, Fly and Dig's `SemiInvulnerability`, Flinch, `LastMoveUsed`, and any
Transform/Mimic identity swap — is left alone; a wholesale `Battle = new BattleState()` here would silently
wipe all of that (the "full nuke, then allow-list a few fields back" mistake this narrow method exists to
avoid). `HazeEffect` passes the user `HazeStatusCure.None` and the target the rules' cure — Gen 1's Haze cures only
the target's status, never the user's own. Curing the target's Sleep/Freeze also sets `BattleState.HazeSuppressedStatus`, so a faster Haze user still can't let
the freshly-woken target act that same turn (pokered marks the woken target's already-selected move invalid
rather than letting it through) — see `StatusResolver.CanAct`.

**Stored stats (`BattleState.Stats`, `StoredStats`).** pokered keeps one stored value per stat and edits it at set
moments rather than recomputing it (the events and their Gen 1 quirks: `GENERATION_SEAMS.md` → Stored stats). Ours
stays **null** while nothing has diverged it, and `StoredStats.Of` derives it: the unmodified stat at its stage, then
the creature's own burn or paralysis penalty. That is exactly what pokered holds after a send-in, so the per-battle
reset and a send-in need no write, and code that builds a creature outside a battle reads the right value. Every
event that pokered handles differently writes it: a stat change (`AfterStageChange`), a status infliction while it is
set (`AfterStatusInflicted`), Haze, Rest and the cure items (`BeforeStatusCure`, called **before** the status
clears, so a kept value still carries the penalty; a cure item only for the creature in battle), and Transform. Null is also how a "recompute" is written: Gen 2's
column is null at each of those events. **The invariant:** while `Stats` is null, the derived value must equal what
pokered stores. So a new path that changes a creature's stages, its unmodified stats or a burn or paralysis
mid-battle must go through `StoredStats`, or the stored value goes stale (once set) or the derived one drifts from
pokered's (while null).

**Mimic/Transform identity reverts before any reset, not just at battle end (`RestoreMimickedMoves` /
`RestoreOriginalIdentity`).** Both mutate the *permanent* half of `Creature` (`MoveSet`, types, stats,
`SpeciesId`) rather than `BattleState`, so a battle-start `ResetBattleState()` calls them first — otherwise a
copied moveset or borrowed identity from a previous fight would leak into the next one. Haze deliberately does
**not** trigger either: Gen 1's Haze never touches an active Mimic swap or a Transformed creature's copied
identity, so `ResetForHaze` leaves both alone.

**Transform copies** the target's types, `SpeciesId`, base Speed (Gen 1 crits read the current species' base
Speed — pokered `core.asm:4483-4491`), the four non-HP battle stats, the stored in-battle stats (penalties included), current stat stages and full moveset (each
copied move at `TransformedMovePp`, 5 in Gen 1); `TransformCopies` names which of these it copies, all in Gen 1. HP/MaxHP
and level stay the user's, and it fails on a fainted target (`GENERATION_SEAMS.md` §2, Transform).
It also records the target's base Attack, Defense and Special and its DVs in `BattleState.TransformedFrom` (the
target's own record if it is itself Transformed), which a Gen 1 enemy's crit recomputes from; the user's own base
stats and DVs stay put, so its Stat Exp yield reads the originals, and `RestoreOriginalIdentity` clears the record.
**Invariant:** an untransformed enemy's crit reads its `Attributes` in place of pokered's recompute, the same value
because enemies never gain Stat Exp and only `CalculateStats` writes their stats (`GENERATION_SEAMS.md` → Crit stats).
Revisit it (recompute every enemy crit) if enemies gain Stat Exp, level up mid-battle, or a second human side is
added (ruling 2026-11-29).
`IdentitySnapshot` holds exactly the fields Transform or Conversion can change (types, `SpeciesId`, base Speed,
the four non-HP stats, the original moveset wrappers). It is taken once, before the first mutation, so a later
Conversion can't overwrite the true original.

**Status sheets** (`CreatureSheet`) are read-only views of what these moves can change. `Party` gives the creature's own types,
species, stats and moves from `OriginalIdentity` and `MimicSwaps`, or the live ones when neither is set, as Gen 1's status
screen loads the party data (pokered `core.asm`, `PLAYER_PARTY_DATA`). A slot holding a Mimic copy shows its original
move with the slot's own PP. CHECK POKEMON uses it; HP and status stay live. `Live` gives the battle copy, for the Dev
Mode foe sheet. Nothing is restored early, so the battle never notices.
A PP item is the one thing that writes under a copy: `Creature.SetOwnPp` changes the own move's PP in the `OriginalIdentity`
moveset, or `MimicSwap.OriginalPp` when the copy has its own PP (`GENERATION_SEAMS.md` §2, PP items on copied moves).

**End-of-battle effects are party-wide, not lead-only (invariant, 2026-07-18).** A switched-in creature *is* the
active creature — there is no second-class participant (user ruling 2026-07-15). Two end-of-battle effects act on
the whole party rather than only the creature that started the fight:
- **Evolution** applies to **any** creature that gained a level this battle — the active lead, a forced switch-in
  that finished, or a bench member levelled by the XP share. `BattleRunEvent` snapshots each member's pre-battle
  level (`preLevel`) and evolves every one that levelled (active-first, then roster order); there is no
  starting-lead-only `levelBefore` gate.
- **XP** follows the **Gen 1 participation split** (2026-07-27; split order corrected 2026-10-31): every creature
  that **took the field** this battle and is still alive earns the same share — the foe's yields are divided by
  the live participant count *before* the formula, as pokered does (`GENERATION_SEAMS.md` → XP participant
  divisor), so a share can be one less than `fullAward / liveParticipantCount`. A creature that fought
  and was switched back out earns exactly what the finisher earns; taking the field is what makes you a
  participant, and participants are not ranked by who landed the last hit. A **fainted** participant earns nothing
  **and is excluded from the divisor**, so a forced faint-switch leaves the survivor taking the whole award.
  Participation is tracked per battle by `Battle` itself (a `_participants` set, written by the opening lead and by
  `BringInMember` — the shared tail of both switch paths), deliberately **not** as a flag on `BattleState`:
  `ResetBattleState()` never reaches a benched creature, so a per-creature flag would leak into the next battle.
- **The innate party XP share** (`RunRules.BenchXpShare`) is a **bonus every living member earns** (user ruling
  2026-10-31): `floor(fullAward × BenchXpShare)` XP plus the foe's full Stat-Exp yield, where `fullAward` is the
  undivided, run-scaled award. A participant gets it **on top of** its split, paid as one combined award (one
  `ExperienceGained`), so a creature that fought always out-earns one that sat out. **Stat-Exp** of the split
  itself follows the Gen 1 rule (user ruling 2026-10-31; it was previously paid in full to every participant): each
  living participant gets each base stat floored by the participant count, with no game multiplier. A zero share
  switches the bonus off for everyone (non-participants then get neither XP nor Stat-Exp). Fainted members
  earn nothing. This share is a roguelite deviation (see
  `GENERATION_SEAMS.md`). A level-up earned off the field carries its own creature's name (`LeveledUp.OnBench`) so
  it surfaces attributed, without disturbing the on-field creature's nameplate — as does every off-field award,
  whether a switched-out participant's split share or a bench member's innate share (`ExperienceGained.OnBench`,
  which the client logs by name without moving the on-field XP bar) — so the text log names every party member
  that gained XP this battle, not just whoever was on the field (2026-08-23; previously the bench share was
  awarded silently, with no per-member log line until it produced a level-up).
  > **Retired (2026-10-31):** the 2026-07-27 limitation where a creature that never fought could earn the same as,
  > or more than, a participant (`docs/TODO_ARCHIVE.md` → *Participation XP*) is gone: the bonus now rides on the
  > split for participants too.
  >
  > ⚠️ **Known, user-accepted limitation (2026-09-20; reconfirmed 2026-10-31):** the level-based XP multiplier
  > (`RunRules.XpMultiplierForLevel`) is computed once from the **finisher's** level at win time
  > (`Battle.cs`, `PlayerCreature.Level`) and applied to the whole XP pool, so every other participant and the
  > bench share are paid on the finisher's multiplier, not their own. By design for the bench (`floor(activeAward ×
  > BenchXpShare)`); for a switched-out participant it is a side effect of the single pool, kept as is. See
  > `docs/TODO_ARCHIVE.md` → *Switched-in creature is the active creature*.
- **A mutual KO is the player's win, not a loss (2026-07-28).** When the active creature and the enemy faint on
  the same turn, the enemy-faint check runs first, so `Battle.PlayerWon` records the win independently of whether
  the finisher itself survived it. There is no foe left to send anyone in against, so no mid-battle switch-in
  fires — but post-battle `BattleRunEvent` still promotes a live bench member to lead (`PromoteSurvivorAsync`, a
  forced pick reusing the switch-in prompt) before the reward/XP/draft rolls, so the whole win sequence — reward,
  the Gen 1 participation split above, and the acquisition offer — applies exactly as it would for a survived win.
  The fainted finisher itself earns nothing and is excluded from the participation divisor, so the survivor takes
  the whole award. Only when the **whole party** is down (nobody to promote) does the run end, as a loss. See
  `docs/TODO_ARCHIVE.md` → *Mutual KO ends the run even with a live bench*.

These are documented invariants (not plan claims) that `requirements-review` can cite. The general rule — *no
end-of-battle effect may silently assume the starting lead* — was audited across the post-battle path on
2026-09-20 with no stray `player`/`levelBefore` reads found: in `BattleRunEvent` the starting-lead `player` is used
only pre-fight (foe scaling, entry status) and everything post-battle reads `s.Player`/`active`; `Battle` restores
Transform/Mimic as each creature leaves and captures carried status on a voluntary switch-out (see
`docs/TODO_ARCHIVE.md` → *Switched-in creature is the active creature*).

---

## 3. The code shape

### `BattleState` — the transient bag (`creaturegame/Creatures/BattleState.cs`)

```csharp
public sealed class BattleState
{
    public StatusCondition Status { get; set; } = StatusCondition.None;
    public int SleepTurns { get; set; }
    public int ConfusedTurns { get; set; }
    public int ToxicCounter { get; set; } = 1;   // Gen 1 Toxic starts at 1
    public bool ToxicOutlivedStatus { get; set; }
    public StatStages Stages { get; set; } = new StatStages();
    public bool IsRecharging { get; set; }
    public bool IsFlinched { get; set; }
    public bool HasLeechSeed { get; set; }
    public int BindingTurnsRemaining { get; set; }
    public PokemonAttack? BindingMove { get; set; }
    public Creature? BindingTarget { get; set; }
    public int BindingDamage { get; set; }
    public bool IsTwoTurnCharging { get; set; }
    public PokemonAttack? ChargingMove { get; set; }
    public PokemonAttack? ChargePpSlot { get; set; }
    public SemiInvulnerability SemiInvulnerability { get; set; }
}
```

The defaults baked into this class **are** the reset values. There is no separate list
of "what to reset to" — the field initializers are the single source of truth.

### `Creature` — owns a `BattleState`

```csharp
public BattleState Battle { get; set; } = new();

public void ResetBattleState() => Battle = new BattleState();
```

There is **no delegating facade** on `Creature` — every transient field is read and
written directly through `Battle`, e.g. `creature.Battle.Status`, `creature.Battle.Stages`.
That is deliberate: it makes a new per-battle field impossible to add accidentally onto
`Creature` (the only place it can live is `BattleState`). See section 4.3 for the history.

### How a battle uses it

`Battle.StartFightAsync()` resets both sides up front, then the same `Creature`
instances are driven through the turn loop:

```csharp
PlayerCreature.ResetBattleState();   // fresh BattleState
EnemyCreature.ResetBattleState();
// … turn loop reads/writes creature.Battle.Status, creature.Battle.Stages, etc. …
```

---

## 4. Patterns & practices — and *why* we chose them

This is the part to internalize; the field list above you can always look up.

### 4.1 Extract Class
The transient fields were a *cluster of related data* tangled into `Creature`
alongside unrelated permanent identity. Pulling them into their own type
(`BattleState`) is the classic **Extract Class** refactoring. The win: `Creature` now
has a named seam between "who this creature *is*" and "what's happening to it *right
now*," which makes the next point possible.

### 4.2 Reset by replacement, not by mutation  ← the key idea
The old code reset state field by field:

```csharp
// OLD — a hand-maintained list. Add a field above and forget a line here → bug.
public void ResetBattleState()
{
    Status = StatusCondition.None;
    SleepTurns = 0;
    ToxicCounter = 1;
    Stages.Clear();
    // … 7 more lines you must remember to keep in sync …
}
```

This is a **latent bug generator**. Every new transient field is a new line you have
to remember to add here; miss one and stale state silently leaks into the next battle.
That's not hypothetical — the earlier `StatStages` struct→class bug was this exact
shape.

The new version:

```csharp
public void ResetBattleState() => Battle = new BattleState();
```

Throwing away the whole object and making a fresh one means **a forgotten field is
structurally impossible**. The reset can never drift out of sync with the field list,
because it doesn't enumerate the fields at all. *Prefer replacing an object over
mutating it back to defaults whenever "defaults" is the entire goal.*

### 4.3 Delegating-property facade (a deliberate interim step, now removed)
When `BattleState` was first extracted, `Creature` kept thin `get/set` properties that
forwarded to `Battle` (e.g. `public StatusCondition Status { get => Battle.Status; set => Battle.Status = value; }`).
That facade was a deliberate interim step: extracting the class and migrating every call
site at once would have been one large diff, so the facade let the *storage* move while the
*access* (`creature.Status`) stayed unchanged — a small, provably behavior-preserving first
refactor.

It has since been **removed**. The ~220 call sites across the engine and the test suite were
migrated to `creature.Battle.X` in a single compiler-driven pass with the full test suite as
the safety net (identical pass count before and after). The motivation was the one cost the
facade carried: it didn't *force* future fields into `BattleState` — a careless dev could
still add a transient field directly on `Creature`. With the facade gone, that is now
structurally impossible: a per-battle field can only be added to `BattleState`.

This is the textbook arc for a compatibility facade: it buys you a safe, test-verified
refactor up front, and you retire it once the call-site migration is done.

### 4.4 Permanent / transient split for persistence
Separating the two halves isn't just tidy — it's **forward design for the save
system**. When `save.db` arrives, serialization becomes "persist the `Creature`, skip
`Battle`." The boundary you see here *is* the serialization boundary. (And per the
nuance in section 2, that boundary is the natural place to later promote major
`Status` to persistent.)

**`Creature.Id` needs its counter saved with it.** Ids are minted per run by
`RunState.Ids` (`CreatureIdSource`, a monotonic counter — see `ARCHITECTURE.md` §2.2). A
save layer must persist each creature's `Id` **and** `RunState.Ids.HighWater`; otherwise
a resumed run restarts the counter at 1 and mints ids that collide with creatures already
in the party — reintroducing the same-identity ambiguity the ids exist to remove. Restore
by seeding the source to the saved high-water mark before any new creature enters the run.

### 4.5 Behavior-preserving refactor discipline
A refactor must not change behavior. The safety net is the test suite: we ran the full
suite before and after and required identical results, and added a **contract test**
(`ResetBattleState_ReplacesWholeBattleState_ClearingEveryTransientField`) that pins
down the new guarantee. Rule of thumb: *a refactor with no new test proving the
intended property isn't finished.*

### 4.6 Consistency with the project's "seam" philosophy
This mirrors how the rest of the engine is built. Generation-variable rules live behind
`IBattleRules`; the type chart behind `ITypeChart`; randomness behind `IRandomSource`;
now transient combat state behind `BattleState`. The recurring principle: **give each
concern a clear, named boundary so it can change in one place.** When in doubt, follow
the existing seams rather than inventing a new pattern.

---

## 5. Rules for contributors

**Adding a new per-battle effect** (a new volatile flag/counter — say a "must
recharge for 2 turns" or a "is protected this turn"):

1. Add the field to **`BattleState`**, with the correct default as its initializer.
   *Never* add a transient field directly to `Creature`.
2. Read and write it as `creature.Battle.MyFlag` everywhere. There is no delegating
   facade on `Creature` — that is the whole point, so don't add one back.
3. **Do not touch `ResetBattleState()`** — the fresh-object reset covers your field for
   free. (If you find yourself editing it, you're doing something unusual; stop and
   ask.)
4. Extend the contract test to assert your field resets.

**Adding permanent data** (a new base stat, an ability, a persisted counter): that goes
on `Creature` (or the relevant DB model), *not* in `BattleState`.

**Deciding which half a field belongs in** — ask: *"If the creature walked into the
next battle, should this value still be there?"* Yes → permanent (`Creature`). No →
transient (`BattleState`). (Remember the section-2 nuance: canonical Gen 1 keeps major
`Status` on the "yes" side — the *transient* `Battle.Status` is wiped every fight, but
the persistent `Creature.CarriedStatus` carries the ailment across encounters and is
re-applied as the next battle's entry status.)

---

## 6. Lifecycle of a single turn (worked example)

Player's creature uses **Body Slam** (10% chance to paralyze) into an enemy already at
+2 Attack from Swords Dance:

1. `Battle.StartFightAsync` already called `ResetBattleState()` on both — both
   `Battle` objects are fresh (`Stages` at 0, `Status` None, etc.).
2. Earlier, the enemy used Swords Dance → `enemy.Battle.Stages.Raise(StageStat.Attack, 2, limit)`.
3. This turn, `AttackAction` computes damage; `DamageCalculator` reads the attacker's
   stored Attack through `StoredStats.Of`, which carries the stage and any Burn penalty —
   off `BattleState`.
4. Body Slam's 10% effect rolls (through `IRandomSource`); on success it sets
   `enemy.Battle.Status = Paralysis`.
5. `StatusResolver` will, on the enemy's future turns, read that `Status` to maybe skip
   the turn (25% full-paralysis chance); its stored Speed, read for turn order, is quartered.
6. When this battle ends and a new one starts, `ResetBattleState()` discards both
   `Battle` objects — the paralysis and the +2 Attack vanish; the next fight is clean.

---

## 7. Future direction

- **Save system / Game Loop:** persist `Creature` minus `Battle`. Major out-of-battle
  `Status` already lives on the persistent half (`Creature.CarriedStatus`, §2), so it
  serialises with the creature; the transient `Battle` is the part skipped.
- **Player inventory (`Bag`):** the item-use battle layer adds a `Bag` (item-id → qty,
  `creaturegame/Items/Bag.cs`) — this is **run/player-level state, not creature state**, so it lives
  *outside* this model (it's passed into `Battle` for the player side, not held on `Creature`). It is
  **transient and per-run** (`ARCHITECTURE.md` §2.12: built at run start, gone at run end, no `save.db` during
  development). It sits on the *run* side of any eventual save boundary, alongside `Creature` — if a mid-run
  snapshot is ever built, it persists the party **and** the bag; a cross-run meta layer would be a separate tier.
- **Facade removal — done.** The delegating properties have been deleted and all call
  sites migrated to `creature.Battle.X`, so new transient fields can *only* be added to
  `BattleState`. No behavior change (see section 4.3).
- **Multi-generation:** if a later generation needs different transient state (e.g.
  abilities that persist differently), `BattleState` is the place that varies — keep it
  behind the same seam discipline as `IBattleRules`.
