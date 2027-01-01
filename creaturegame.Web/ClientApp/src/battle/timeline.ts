import { useCallback, useEffect, useRef } from 'react';
import type { MoveInfo } from '../types/BattleEvents';
import { bridge } from './PhaserBridge';
import { formatMoveName, formatDamageRange } from '../utils/format';
import { formatItemName } from './bag';
import { jingleMs, type Jingle } from './jingle';
import type { Trainer } from './trainer';
import { bossTitle, parseBoss, type Boss } from './bossTrainer';
import type { BadgeSet, PcScript, TrainerPicture } from '../generations/presentation';
import { receivedLine } from './badges';
import { parseLandName, parseRegionBiomes, type RegionBiome } from './regionMap';
import { E2E } from '../testEnv';
import type { BattleState, PromptKey } from '../hooks/battleReducer';

// Pure expand (`expandEvent`, below) + driver (`useBattleTimeline`) — design rationale in ARCHITECTURE.md §2.8.
// Recurring pattern below: a "*Offered" event that raises a blocking modal means the backend is now blocked
// server-side awaiting the player's answer, so the timeline just idles once the modal-open step plays — no
// polling, no timeout. Called out per-case only where a case deviates from this (e.g. an iterative modal that
// stays open across multiple answers, like Shop).

export type Payload = Record<string, unknown>;
type Side = 'player' | 'enemy';

// Colour cue for a battle-log line. Drives a CSS class on the rendered line: super-effective (green),
// not-very-effective (muted/grey), no-effect/immune (red), loot/reward (yellow), and special-event banners —
// a nonstandard encounter (Elite/Boss) or a non-battle node (Shop/Treasure/Mystery) — in their own accent.
// Undefined tone = the default neutral line.
export type LogTone = 'super' | 'weak' | 'immune' | 'loot' | 'event';
export interface LogEntry { id: number; message: string; tone?: LogTone; divider?: true }

// The stat totals carried by a level-up (matches the engine's StatBlock).
export interface StatBlock { maxHp: number; attack: number; defense: number; special: number; speed: number }

// One biome offered on the map screen: stable id, display name, and 1–3 theme types (for the card's badges).
export interface BiomeOption { id: string; name: string; types: string[] }

export type { RegionBiome } from './regionMap';

// One grid cell along a route's collision-free orthogonal path (IslandLayoutGenerator's output, ridden verbatim
// onto the wire — GridPoint).
export interface RegionRouteCell { x: number; y: number }

// One edge's realized path on the grid: the two biome ids it connects and the full cell-by-cell corridor
// between them (including both endpoints), straight orthogonal segments only (decision 11 — never a curve).
export interface RegionRoute { fromBiomeId: string; toBiomeId: string; cells: RegionRouteCell[] }

// A rolled item's value tier (rarer = more expensive); drives the reward-card accent colour.
export type RewardRarity = 'Common' | 'Uncommon' | 'Rare' | 'Epic';

// One option in a reward choice, flat to match the wire projection (SignalRBattleEventEmitter.ProjectRewardOption):
// an item (kind 'item', with id/name/rarity), a gold bag (kind 'gold', with an amount), or a smart quick heal
// (kind 'heal', carrying what it will restore). The other fields are zero/null for the branch that doesn't use them.
export interface RewardOption {
  kind: 'item' | 'gold' | 'heal' | 'moveTeach' | 'stone' | 'creature';
  itemId: number;
  itemName: string | null;
  rarity: RewardRarity | null;
  gold: number;
  hpRestore: number;
  cureStatus: boolean;
  restoreLowPp: boolean;
  label: string | null;
  // 'moveTeach' only — the move on offer (TM/HM — Move-Teach Rewards). Null/0 on every other kind.
  moveName: string | null;
  power: number;
  accuracy: number;
  damageType: string | null;
  attackType: string | null;
  pp: number;
  // 'creature' only: the Pokémon on offer, named by `label`. 0 on every other kind.
  speciesId: number;
  level: number;
}

// One party member's row in the move-teach target picker (Gen 1's real "teach to a Pokémon?" screen) — the
// same fields as PartyMember plus whether this member can learn the offered move, or use the offered stone.
export interface MoveTeachCandidate {
  speciesId: number;
  id: number;
  name: string;
  level: number;
  hp: number;
  maxHp: number;
  status: string;
  able: boolean;
}

// A terse tag describing what a Quick Heal option will restore (only the components it actually carries), e.g.
// "+24 HP · CURE · PP". Mirrors the smart-random policy: HP is present when there's damage, CURE when statused,
// PP when a move is low. Falls back to a generic label if (defensively) nothing is set.
export function healSummary(
  option: Pick<RewardOption, 'hpRestore' | 'cureStatus' | 'restoreLowPp'>,
): string {
  const parts: string[] = [];
  if (option.hpRestore > 0) parts.push(`+${option.hpRestore} HP`);
  if (option.cureStatus) parts.push('CURE');
  if (option.restoreLowPp) parts.push('PP');
  return parts.length > 0 ? parts.join(' · ') : 'RESTORE';
}

// One party member (roster panel + acquisition swap picker), matching the wire projection
// (SignalRBattleEventEmitter.ProjectPartyMember) — species id for the sprite, name/level/HP, status, and whether
// it is the active lead (excluded as a swap target). Same shape from the pushed PartyUpdated event and the pulled
// /party hydrate endpoint.
export interface PartyMember {
  speciesId: number;
  // The creature's identity (stable across evolution/nickname) — what routing and the roster key on. `name` is
  // display text only; two members can share it.
  id: number;
  name: string;
  level: number;
  hp: number;
  maxHp: number;
  status: string;
  isLead: boolean;
}

// An acquisition offer (themed draft / boss catch): the offered creature's card fields + whether the party is
// full (→ show the swap-out picker over the current members). Mirrors AcquisitionOffered's wire projection.
export interface AcquisitionOffer {
  source: string;
  speciesId: number;
  name: string;
  level: number;
  types: string[];
  maxHp: number;
  partyFull: boolean;
  pcFull: boolean;
  party: PartyMember[];
}

// One item on a Shop node's shelf, flat to match the wire projection (SignalRBattleEventEmitter.ProjectShopItem):
// the resolved item id + name, its run-scaled price in ₽, and the rarity that drives the card accent colour.
export interface ShopOfferItem {
  itemId: number;
  itemName: string;
  price: number;
  rarity: RewardRarity;
}

// View-state actions — consumed by the reducer in useBattleHub.
export type Action =
  | { type: 'BATTLE_STARTED'; playerName: string; playerId: number; playerSpeciesId: number; enemyName: string; enemyId: number; enemySpeciesId: number; enemyLevel: number }
  | { type: 'TURN_STARTED'; turnNumber: number; playerName: string; playerId: number; enemyName: string; enemyId: number; playerHp: number; playerMaxHp: number; playerStatus: string; playerXpThisLevel: number; playerXpToNextLevel: number; enemyHp: number; enemyMaxHp: number; enemyStatus: string; moves: MoveInfo[]; canSwitch: boolean; fightContinuesLock: boolean }
  // A trainer stands in the foe's spot, so the foe's nameplate stays hidden; `line` is what the box beside them says.
  | { type: 'TRAINER_ENTERED'; line: string }
  | { type: 'TRAINER_LEFT'; line: string }
  | { type: 'TRAINER_LINE_CLOSED' }
  | { type: 'TURN_ENDED' }
  | { type: 'PLAYER_CHOSE' }
  | { type: 'ITEM_USE_FAILED' }
  | { type: 'RUN_ENDED'; battlesWon: number; finalLevel: number; beatenBoss?: string }
  | { type: 'LOG'; message: string; tone?: LogTone }
  | { type: 'UPDATE_HP'; id: number; hp: number }
  | { type: 'UPDATE_STATUS'; id: number; status: string }
  | { type: 'CLEAR_STATUS'; id: number }
  | { type: 'LEVELED_UP'; newLevel: number; xpToNextLevel: number }
  // The Gen 1 level-up stat panel: per-stat gains + the new totals. Shown by the timeline, closed by the player's next click.
  | { type: 'SHOW_LEVEL_UP'; creatureName: string; level: number; gains: StatBlock; totals: StatBlock }
  | { type: 'HIDE_LEVEL_UP' }
  | { type: 'ANIMATING_START' }
  | { type: 'ANIMATING_DONE' }
  // Bar fills by an awarded amount, capped at the current level's max (a level-up follows if it caps out).
  | { type: 'XP_GAIN'; amount: number }
  // Bar set to an absolute level-relative value (used to refill to the leftover after a level-up reset).
  | { type: 'XP_SET'; value: number }
  // Level-up move learning: prompt to replace a move (4 slots full), shown then hidden by the player's answer.
  | { type: 'SHOW_MOVE_REPLACEMENT'; creatureName: string; newMoveName: string; currentMoves: string[] }
  | { type: 'HIDE_MOVE_REPLACEMENT' }
  // Roguelite Poké Center: heal offer between encounters — shown then hidden by the player's Heal/Skip press.
  | { type: 'SHOW_RECOVERY'; creatureName: string; speciesId: number; battlesWon: number }
  | { type: 'HIDE_RECOVERY' }
  // Evolution offer between encounters — shown then hidden by the player's Allow/Cancel press.
  | { type: 'SHOW_EVOLUTION_PROMPT'; fromName: string; toName: string; fromSpeciesId: number; toSpeciesId: number }
  | { type: 'HIDE_EVOLUTION_PROMPT' }
  // Biome map / route choice — shown then hidden by the player's pick (charts the next leg of the run).
  | { type: 'SHOW_BIOME_CHOICE'; options: BiomeOption[] }
  | { type: 'HIDE_BIOME_CHOICE' }
  // Reward choice — a pick-one-of-N (two rarity-rolled items or a gold bag) shown after a rolled reward, then
  // hidden by the player's pick. Blocks the run server-side until ChooseReward(index) answers.
  | { type: 'SHOW_REWARD_CHOICE'; source: string; options: RewardOption[] }
  | { type: 'HIDE_REWARD_CHOICE' }
  // Move-teach target picker (TM/HM — Move-Teach Rewards): a "teach to a Pokémon?" screen shown after a picked
  // moveTeach reward — every party member, ABLE/NOT ABLE per member up front (a roguelite QoL improvement over
  // real Gen 1, which only tells you afterward — see docs/ENCOUNTER_DESIGN.md §5.1). Hidden by the player's
  // pick (or decline). Blocks the run server-side until RespondMoveTeachTarget(slot | null) answers.
  | {
      type: 'SHOW_MOVE_TEACH_TARGET';
      moveName: string;
      power: number;
      accuracy: number;
      damageType: string;
      attackType: string;
      pp: number;
      candidates: MoveTeachCandidate[];
    }
  | { type: 'HIDE_MOVE_TEACH_TARGET' }
  // Stone target picker: blocks the run server-side until RespondStoneTarget(slot | null) answers.
  | { type: 'SHOW_STONE_TARGET'; stoneName: string; candidates: MoveTeachCandidate[] }
  | { type: 'HIDE_STONE_TARGET' }
  // Shop node — a spend-gold buy modal that stays open across purchases, then hidden by the player's Leave.
  // Blocks the run server-side until LeaveShop; each buy sends BuyShopItem(index) and echoes SHOP_PURCHASED.
  | { type: 'SHOW_SHOP'; items: ShopOfferItem[]; balance: number }
  | { type: 'SHOP_PURCHASED'; itemName: string; price: number; balance: number }
  | { type: 'HIDE_SHOP' }
  // Acquisition (themed draft / boss catch): a blocking offer to add a creature to the party — shown, then
  // hidden by the player's Accept/Decline (and, when the party is full, which member to swap out). The run waits
  // server-side until RespondAcquisition answers.
  | { type: 'SHOW_ACQUISITION'; offer: AcquisitionOffer }
  | { type: 'HIDE_ACQUISITION' }
  // Party roster snapshot — set from a PartyUpdated event (deposit / whole-party heal) or the /party hydrate
  // endpoint on load / reconnect. Drives the roster panel.
  | { type: 'PARTY_SET'; members: PartyMember[] }
  // Between-biome lead choice (Stage 1d): a blocking pick of which party member leads the next biome — shown,
  // then hidden by the player's pick. The run waits server-side until ChooseLead answers.
  | { type: 'SHOW_LEAD_CHOICE'; party: PartyMember[] }
  | { type: 'HIDE_LEAD_CHOICE' }
  // The PC stays open across moves; STORAGE_CHANGED carries both lists whole.
  | { type: 'SHOW_STORAGE'; party: PartyMember[]; stored: PartyMember[]; partyCapacity: number; pcCapacity: number }
  | { type: 'STORAGE_CHANGED'; party: PartyMember[]; stored: PartyMember[] }
  | { type: 'HIDE_STORAGE' }
  // Forced faint-switch (Stage 3): the active creature fainted but the bench has a live member, so the player
  // MUST send in a replacement — a blocking, non-dismissable modal over the roster (fainted members disabled).
  // The battle waits server-side until RespondSwitchIn answers.
  | { type: 'SHOW_SWITCH_IN'; party: PartyMember[]; faintedName: string }
  | { type: 'HIDE_SWITCH_IN' }
  // The player's Mimic: a blocking pick of the foe's move to copy, with no cancel (RespondMimicChoice).
  | { type: 'SHOW_MIMIC_CHOICE'; creatureName: string; moves: string[] }
  | { type: 'HIDE_MIMIC_CHOICE' }
  // Re-opens a blocking prompt whose answer never reached the server (the hub call was rejected while the
  // connection was down) — see hooks/answerPrompt.ts. Only fills an EMPTY slot, so a newer prompt wins.
  // key and value are tied per prompt, so a shop prompt can't be restored into the rewardChoice slot.
  | { [K in PromptKey]: { type: 'RESTORE_PROMPT'; key: K; value: NonNullable<BattleState[K]> } }[PromptKey]
  // A replacement was sent in — retarget the player nameplate (name/level/HP/status) onto the incoming creature.
  | { type: 'SWITCHED_IN'; id: number; name: string; speciesId: number; level: number; hp: number; maxHp: number; status: string }
  // The lead was reassigned OUT of battle (the between-biome swap, or the post-mutual-KO promotion): retarget the
  // player nameplate onto it. Carries only the name — the new lead's level/HP/status are read from the roster
  // snapshot, since a lead swap moves no one onto the field and so has no entry-state of its own to report.
  | { type: 'LEAD_CHANGED'; id: number; name: string; speciesId: number }
  // A creature was renamed in place by an evolution. Keyed by the creature's id (stable across the rename), so
  // the reducer renames the on-field creature only when it IS the one that evolved — evolution is party-wide, so
  // this also arrives for bench members, including a bench member that shares the lead's name.
  | { type: 'CREATURE_RENAMED'; id: number; toName: string; toSpeciesId: number }
  // A benched member's evolution plays on its own screen.
  | { type: 'SHOW_EVOLUTION_SCREEN'; fromName: string; toSpeciesName: string; fromSpeciesId: number; toSpeciesId: number }
  | { type: 'HIDE_EVOLUTION_SCREEN' }
  // Run economy: set the gold total (RewardGranted carries the post-credit total) shown in the BAG money box.
  | { type: 'SET_GOLD'; gold: number }
  // Loot drop hover: a transient floating "you found …" toast (gold + items) shown over the field for a
  // moment, then auto-dismissed by the view (non-blocking — the run keeps flowing). The SAME hover for every
  // reward source now: a battle-win drop and a Treasure/Mystery node both use it (node acks are automatic).
  | { type: 'SHOW_DROP'; gold: number; itemNames: string[] }
  | { type: 'HIDE_DROP' }
  // Another window opened this run; this one stops for good (RECONNECT_RESILIENCE.md R1d-c).
  | { type: 'SESSION_TAKEN_OVER' }
  // The run's presentation identity (generation id + type roster), echoed by the server on every hub
  // attach — first connect and reconnect alike (docs/GENERATION_PROFILE.md §7.2).
  | { type: 'RUN_PRESENTATION'; generation: string; typeRoster: string[] }
  // Town Map: one per run in Sandbox, one per leg in Story.
  | { type: 'REGION_MAP_REVEALED'; width: number; height: number; biomes: RegionBiome[]; routes: RegionRoute[]; landName: string | null }
  // Encounter-map ladder (current biome): title the biome (+ trace the route by id), reveal its seeded node
  // plan, and advance the pin one node at a time. A presentation view over the run — the sequence stays
  // logic-driven (one MAP_NODE_ENTERED per RunNodeEntered, incl. the wild nodes that carry no banner).
  | { type: 'MAP_BIOME_ENTERED'; biomeId: string; biomeName: string }
  | { type: 'MAP_PLAN_REVEALED'; nodeKinds: string[]; boss: Boss | null }
  | { type: 'MAP_NODE_ENTERED' }
  // Absolute, so a replay can't move the pin twice (RECONNECT_RESILIENCE.md R1d-d).
  | { type: 'MAP_PIN_TO_REST' }
  | { type: 'MAP_SNAPSHOT'; routePath: string[]; nodesEntered: number; restReached: boolean }
  | { type: 'BADGE_WON'; badgeId: string }
  | { type: 'BADGES_SNAPSHOT'; badges: string[] };

// Phaser commands sent over the mitt bridge.
export type BridgeCommand =
  | { type: 'playMoveAnimation'; attackerSide: Side; targetSide: Side }
  | { type: 'playFaintAnimation'; side: Side }
  | { type: 'playDamageShake'; side: Side }
  | { type: 'leaveField'; side: Side; to: 'Flying' | 'Underground' }
  | { type: 'returnToField'; side: Side }
  | { type: 'playHitSound'; isCrit: boolean }
  | { type: 'playStatusSound' }
  | { type: 'playStatArrow'; side: Side; direction: 'up' | 'down'; count: 1 | 2 }
  | { type: 'playLevelUpSound'; jingle: Jingle }
  | { type: 'playMoveLearnedSound'; jingle: Jingle }
  | { type: 'spawnEnemy'; enemySpeciesId: number }
  | { type: 'showTrainer'; picture: TrainerPicture | null }
  | { type: 'dismissTrainer' }
  | { type: 'transformSprite'; side: Side; speciesId: number }
  | { type: 'resetPlayerSprite' }
  // Forced faint-switch (Stage 3): swap the player sprite to the incoming creature's species and make it the new
  // "true" species (so a later win's resetPlayerSprite reverts to it, not the fainted one).
  | { type: 'swapPlayerCreature'; speciesId: number }
  | { type: 'evolvePlayerSprite'; toSpeciesId: number };

// One primitive instruction in a timeline.
export type Step =
  | { kind: 'dispatch'; action: Action }
  | { kind: 'emit'; command: BridgeCommand }
  | { kind: 'wait'; ms: number }
  // Cut short by a key press or a click.
  | { kind: 'waitOrSkip'; ms: number }
  | { kind: 'awaitAnim' }
  | { kind: 'awaitEntry' }
  | { kind: 'awaitEvolutionScreen' };

export interface Expansion {
  now?: Action[];
  steps?: Step[];
}

export interface ExpandContext {
  // The id of the creature on the player's side right now. Every side decision below keys on this, never on a
  // display name — two creatures can share a name (ARCHITECTURE.md §2.2).
  playerId: number;
  /** The foe on the field and how lines name it; `{POKEMON}` is filled in. */
  foe?: { id: number; label: string };
  pc?: PcScript;
  levelUpJingle?: Jingle;
  badges?: BadgeSet;
  /** The player's own name. */
  trainerName?: string;
  // 1 for the first battle of the run, 2+ for each chained encounter. Drives whether BattleStarted is the
  // scene's initial entry (handled by create()) or a mid-run enemy swap (slide in a new sprite). Optional
  // for tests; treated as the first encounter when absent.
  encounterIndex?: number;
  // Who waits at the current place's last stop; null or absent → the generic boss wording.
  boss?: Boss | null;
  // Who the player fights at this stop; null or absent for a wild fight.
  trainer?: Trainer | null;
  // How a line words a trainer's item; `{TRAINER}`, `{ITEM}` and `{POKEMON}` are filled in.
  trainerUsedItem?: string;
  /** How a prize reads; `{PLAYER}` and `{MONEY}` are filled in. */
  prizeMoney?: string;
  /** How Pay Day's coins read, filled in like `prizeMoney`. */
  coinsPickedUp?: string;
  // The current biome's display name (the one the player picked on the map) — used to title the boss banner
  // ("<Biome> boss Trainer <Name> looms ahead!"). Set by useBattleHub.
  biomeName?: string;
}

const parseCandidates = (payload: Payload): MoveTeachCandidate[] =>
  ((payload.candidates as Array<Record<string, unknown>>) ?? []).map(c => ({
    speciesId: (c.speciesId as number) ?? 0,
    id: (c.id as number) ?? 0,
    name: (c.name as string) ?? '',
    level: (c.level as number) ?? 0,
    hp: (c.hp as number) ?? 0,
    maxHp: (c.maxHp as number) ?? 0,
    status: (c.status as string) ?? 'None',
    able: (c.able as boolean) ?? false,
  }));

// ── Step builders (keep expandEvent readable) ───────────────────────────────
const d    = (action: Action): Step => ({ kind: 'dispatch', action });
const emit = (command: BridgeCommand): Step => ({ kind: 'emit', command });
const w    = (ms: number): Step => ({ kind: 'wait', ms });
const anim = (): Step => ({ kind: 'awaitAnim' });
const playJingle = (type: 'playLevelUpSound' | 'playMoveLearnedSound', jingle?: Jingle): Step[] =>
  jingle ? [emit({ type, jingle })] : [];
/** Waits out the rest of a jingle that began `elapsed` ms ago, and never less than `least`. */
const jingleEnd = (jingle: Jingle | undefined, elapsed: number, least: number): Step =>
  w(Math.max(least, jingle ? Math.ceil(jingleMs(jingle)) - elapsed : 0));
// Longer than the evolution screen can run, sprite load cap included.
export const EVOLUTION_SCREEN_WAIT_MS = 8000;
const TRAINER_INTRO_MS = 2500;
const SENT_OUT_LINE_MS = 700;
export const TRAINER_SLIDE_MS = 250;
export const STAT_ARROW_MS = 400;
const log  = (message: string, tone?: LogTone): Action => ({ type: 'LOG', message, tone });

// ── Text helpers (pure) ──────────────────────────────────────────────────────
function statusAppliedMsg(name: string, status: string): string {
  switch (status) {
    case 'Sleep':     return `${name} fell asleep!`;
    case 'Freeze':    return `${name} was frozen solid!`;
    case 'Paralysis': return `${name} was paralyzed!`;
    case 'Burn':      return `${name} was burned!`;
    case 'Poison':    return `${name} was poisoned!`;
    case 'BadPoison': return `${name} was badly poisoned!`;
    default:          return `${name} was affected by ${status}!`;
  }
}

function critLine(wording: string): string {
  return wording === 'Short' ? 'Critical hit!' : 'A critical hit!';
}

function oneHitKoLine(wording: string): string {
  return wording === 'Short' ? 'One-hit KO!' : "It's a one-hit KO!";
}

function effectivenessLine(eff: number, wording: string): string | null {
  if (eff > 1) return wording === 'Short' ? "It's super effective!" : "It's super-effective!";
  if (eff > 0 && eff < 1) return wording === 'Short' ? "It's not very effective..." : "It's not very effective…";
  return null;
}

function statusClearedMsg(name: string, wasStatus: string): string {
  switch (wasStatus) {
    case 'Sleep':     return `${name} woke up!`;
    case 'Freeze':    return `${name} thawed out!`;
    case 'Paralysis': return `${name} was cured of paralysis!`;
    case 'Burn':      return `${name} healed its burn!`;
    case 'Poison':
    case 'BadPoison': return `${name} was cured of poison!`;
    default:          return `${name} recovered from ${wasStatus}!`;
  }
}

// Banner line for a route node (RunNodeEntered). Kinds are the RunNodeKind names the backend emits.
function runNodeBannerMsg(kind: string, boss?: Boss | null, biomeName?: string): string {
  if (kind === 'BossBattle' && boss?.isLeader) return `${bossTitle(boss)} awaits you in ${biomeName || 'the gym'}!`;
  switch (kind) {
    case 'EliteBattle': return 'An Elite trainer blocks the path!';
    case 'BossBattle':  return boss ? `${biomeName || 'The biome'} boss ${bossTitle(boss)} looms ahead!` : 'The biome boss looms ahead!';
    case 'Shop':        return 'You happened upon a shop.';
    case 'Treasure':    return 'You found a treasure cache!';
    case 'Mystery':     return 'Something mysterious stirs…';
    default:            return `Reached a ${kind} node.`;
  }
}

// Log line for a reward payout (battle drop or Treasure/Mystery node).
function rewardGrantedMsg(source: string, gold: number, itemNames: string[]): string {
  const parts = [gold > 0 ? `${gold}₽` : null, ...itemNames.map(formatItemName)].filter((p): p is string => p !== null);
  const reward = parts.length > 0 ? parts.join(', ') : 'nothing this time';
  return source === 'Battle' ? `Found ${reward}!` : `The ${source.toLowerCase()} held ${reward}!`;
}

function moneyGained(wording: string | undefined, payload: Payload, trainerName?: string): Step[] {
  const line = (wording ?? '')
    .replace('{PLAYER}', () => trainerName || 'You')
    .replace('{MONEY}', String(payload.amount));
  return [
    d({ type: 'SET_GOLD', gold: payload.goldTotal as number }),
    ...(line ? [d(log(line, 'loot'))] : []),
    w(500),
  ];
}

const pcLine = (line: string | undefined, name: string | null): Step[] =>
  line && name ? [d(log(line.replaceAll('{POKEMON}', () => name), 'loot'))] : [];

// Parse a wire party/roster array (AcquisitionOffered.party, PartyUpdated.members, LeadChoiceOffered.party) into
// PartyMember[] — one shape, one parser (mirrors SignalRBattleEventEmitter.ProjectPartyMember on the server).
function parsePartyMembers(raw: unknown): PartyMember[] {
  return ((raw as Array<Record<string, unknown>>) ?? []).map(m => ({
    speciesId: m.speciesId as number,
    id: m.id as number,
    name: m.name as string,
    level: m.level as number,
    hp: m.hp as number,
    maxHp: m.maxHp as number,
    status: (m.status as string) ?? 'None',
    isLead: (m.isLead as boolean) ?? false,
  }));
}

function actionBlockedMsg(name: string, reason: string): string {
  switch (reason) {
    case 'Sleep':     return `${name} is fast asleep!`;
    case 'Freeze':    return `${name} is frozen solid!`;
    case 'Paralysis': return `${name} is fully paralyzed!`;
    default:          return `${name} can't move! (${reason})`;
  }
}

// Gen 1 two-turn moves each have their own charge-up line.
function chargingMsg(name: string, slug: string): string {
  switch (slug) {
    case 'fly':        return `${name} flew up high!`;
    case 'dig':        return `${name} dug a hole!`;
    case 'solar-beam': return `${name} took in sunlight!`;
    case 'razor-wind': return `${name} made a whirlwind!`;
    case 'skull-bash': return `${name} lowered its head!`;
    case 'sky-attack': return `${name} is glowing!`;
    default:           return `${name} began charging up!`;
  }
}

// pokered SwitchAndTeleportEffect picks the flee line by move.
function fledMsg(name: string, slug: string): string {
  switch (slug) {
    case 'teleport':  return `${name} ran from battle!`;
    case 'roar':      return `${name} ran away scared!`;
    case 'whirlwind': return `${name} was blown away!`;
    default:          return `${name} fled!`;
  }
}

/**
 * Pure mapping from a backend battle event to its immediate actions + timeline steps.
 * No timers, no bridge, no dispatch — entirely testable in isolation.
 */
export function expandEvent(eventType: string, payload: Payload, ctx: ExpandContext): Expansion {
  const side = (id: number): Side => (id === ctx.playerId ? 'player' : 'enemy');
  // Matches the foe's own id: side() also calls a benched party member 'enemy'.
  const battleName = (name: string, id: number): string =>
    ctx.foe && id === ctx.foe.id ? ctx.foe.label.replace('{POKEMON}', () => name) : name;
  const named = (role: 'attacker' | 'target' | 'creature' | 'source' | 'drained'): string =>
    battleName(payload[`${role}Name`] as string, payload[`${role}Id`] as number);

  // Gen 1 order: the line first, then the lunge; the hit and HP drain follow in DamageDealt.
  const announceThenLunge = (line: string, attackerId: number): Expansion => {
    const attackerSide = side(attackerId);
    const targetSide: Side = attackerSide === 'player' ? 'enemy' : 'player';
    return { steps: [
      d(log(line)),
      w(400),
      emit({ type: 'returnToField', side: attackerSide }),
      emit({ type: 'playMoveAnimation', attackerSide, targetSide }),
      anim(),
    ] };
  };

  switch (eventType) {
    // ── Control plane ──────────────────────────────────────────────────────────
    case 'BattleStarted': {
      const pName = payload.playerName as string;
      const eName = payload.enemyName as string;
      const enemySpeciesId = payload.enemySpeciesId as number;
      // Queued, not immediate — the classic "KINGLER VS ARBOK lands mid-attack" bug otherwise (ARCHITECTURE.md
      // §2.8: events that would race the animation are queued). At run start the queue is empty, so this still
      // applies at once.
      const started: Action = {
        type: 'BATTLE_STARTED',
        playerName: pName,
        playerId: payload.playerId as number,
        playerSpeciesId: payload.playerSpeciesId as number,
        enemyName: eName,
        enemyId: payload.enemyId as number,
        enemySpeciesId,
        enemyLevel: payload.enemyLevel as number,
      };
      const { trainer } = ctx;
      const vsLine = trainer ? `${pName} VS ${trainer.title}'s ${eName}` : `${pName} VS ${eName}`;
      // First encounter: the scene's create() plays the entry animation. Subsequent encounters: tell the
      // scene to load + slide in the new enemy sprite (the canvas is never remounted).
      if ((ctx.encounterIndex ?? 1) <= 1) {
        return { steps: [d(started), d(log(vsLine)), { kind: 'awaitEntry' }] };
      }
      // A chained encounter: announce the new challenger HERE, at the start of the next battle — not on the
      // previous BattleEnded. The run loop emits this only after any interleaved instance (e.g. a Poké Center
      // recovery) is fully resolved, so "a new challenger approaches" can never jump ahead of an unfinished
      // between-battle step.
      const sendOut = [
        d(log(vsLine)),
        emit({ type: 'spawnEnemy', enemySpeciesId }),
        w(450), // let the new enemy slide in before the first turn's prompt
      ];
      if (!trainer) return { steps: [d(started), d(log('A new challenger approaches!')), ...sendOut] };
      const sentOut = trainer.sentOut.replace('{POKEMON}', eName);
      return { steps: [
        d(started), // before the intro, so a replay that lands during it is recognised (replayDedupe.ts)
        d({ type: 'TRAINER_ENTERED', line: trainer.wantsToFight }),
        d(log(trainer.wantsToFight, 'event')),
        emit({ type: 'showTrainer', picture: trainer.picture ?? null }),
        { kind: 'waitOrSkip', ms: TRAINER_INTRO_MS },
        emit({ type: 'dismissTrainer' }),
        w(TRAINER_SLIDE_MS),
        d({ type: 'TRAINER_LEFT', line: sentOut }),
        d(log(sentOut)),
        ...sendOut,
        { kind: 'waitOrSkip', ms: SENT_OUT_LINE_MS },
        d({ type: 'TRAINER_LINE_CLOSED' }),
      ] };
    }

    case 'TurnStarted':
      // Queued (ARCHITECTURE.md §2.8) — otherwise HP snaps to end-of-turn before the damage animates.
      return {
        steps: [d({
          type: 'TURN_STARTED',
          turnNumber: payload.turnNumber as number,
          // Who is on the field RIGHT NOW, from the authority — re-syncs identity after a reconnect replay, whose
          // cached BattleStarted still names the ORIGINAL lead even if a switch-in has happened since.
          playerName: payload.playerName as string,
          playerId: payload.playerId as number,
          enemyName: payload.enemyName as string,
          enemyId: payload.enemyId as number,
          playerHp: payload.playerHp as number,
          playerMaxHp: payload.playerMaxHp as number,
          playerStatus: payload.playerStatus as string,
          playerXpThisLevel: payload.playerXpThisLevel as number,
          playerXpToNextLevel: payload.playerXpToNextLevel as number,
          enemyHp: payload.enemyHp as number,
          enemyMaxHp: payload.enemyMaxHp as number,
          enemyStatus: payload.enemyStatus as string,
          moves: payload.moves as MoveInfo[],
          // Whether SWITCH is offered this turn (server-computed); defaults false so a non-party battle hides it.
          canSwitch: (payload.canSwitch as boolean | undefined) ?? false,
          fightContinuesLock: (payload.fightContinuesLock as boolean | undefined) ?? false,
        })],
      };

    case 'TurnEnded':
      return { now: [{ type: 'TURN_ENDED' }] };

    case 'BattleEnded': {
      // Per-encounter, NOT terminal in an endless chain. A player win is just a short intermission beat — the
      // "new challenger" announcement now belongs to the NEXT encounter's BattleStarted (so it never precedes
      // an interleaved Poké Center recovery the run loop hasn't resolved yet). A loss is followed by RunEnded,
      // which drives the game-over screen, so there's nothing to do here.
      if (side(payload.winnerId as number) === 'player') {
        // Revert the player sprite in case it Transformed this battle (Transform is undone at battle end;
        // the enemy sprite self-corrects via the next encounter's spawnEnemy, the player's does not).
        return { steps: [emit({ type: 'resetPlayerSprite' }), w(300)] };
      }
      return {};
    }

    case 'RunEnded': {
      // Terminal: flip to the end screen once the queued animations have drained.
      const battlesWon = payload.battlesWon as number;
      const finalLevel = payload.finalLevel as number;
      const name = payload.finalCreatureName as string;
      const wins = `${battlesWon} win${battlesWon === 1 ? '' : 's'}`;
      const beatenBoss = (payload.beatenBoss as string | null) ?? undefined;
      const ending = beatenBoss ? `You beat ${beatenBoss}!` : `${name} fainted!`;
      return { steps: [
        w(400),
        d(log(`${ending} Run over — ${wins}, reached level ${finalLevel}.`)),
        d({ type: 'RUN_ENDED', battlesWon, finalLevel, beatenBoss }),
      ] };
    }

    case 'RecoveryOffered': {
      // Roguelite Poké Center step in the game loop: announce it and raise the heal modal.
      const cName      = payload.creatureName as string;
      const speciesId  = payload.speciesId as number;
      const battlesWon = payload.battlesWon as number;
      return { steps: [
        d({ type: 'MAP_PIN_TO_REST' }), // the synthesized Poké Center cap; absolute (RECONNECT_RESILIENCE.md R1d-d)
        w(300),
        d(log(`${cName} reached a Poké Center!`)),
        w(300),
        d({ type: 'SHOW_RECOVERY', creatureName: cName, speciesId, battlesWon }),
      ] };
    }

    case 'PlayerRecovered': {
      // The player accepted the heal: fully restored (HP/PP/status). Fill the bar back to full and clear any
      // lingering status badge, with the Gen 1 heal line. (The modal already closed on the player's press.)
      const cName   = payload.creatureName as string;
      const cId     = payload.creatureId as number;
      const hpAfter = payload.hpAfter as number;
      return { steps: [
        w(300),
        d(log(`${cName} was fully healed!`)),
        d({ type: 'UPDATE_HP', id: cId, hp: hpAfter }),
        d({ type: 'CLEAR_STATUS', id: cId }),
        w(500),
      ] };
    }

    case 'RecoveryDeclined': {
      // The player skipped the heal — keep going as they were.
      const cName = payload.creatureName as string;
      return { steps: [w(150), d(log(`${cName} decided to keep going!`)), w(400)] };
    }

    // ── Biome / route map (between biomes) ─────────────────────────────────────
    // Queued (not immediate) so it follows any in-flight recovery animation cleanly.
    case 'BiomeChoiceOffered': {
      const options: BiomeOption[] = ((payload.options as Array<Record<string, unknown>>) ?? []).map(o => ({
        id: o.id as string,
        name: o.name as string,
        types: (o.types as string[]) ?? [],
      }));
      return { steps: [w(200), d({ type: 'SHOW_BIOME_CHOICE', options })] };
    }

    case 'BiomeEntered': {
      // The player entered a biome (or the run auto-picked one) — title the next leg of the route, trace it on the
      // region map (by id), and title the encounter-map ladder (its node plan follows in BiomeNodePlanRevealed).
      const biomeId = payload.biomeId as string;
      const biomeName = payload.biomeName as string;
      return { steps: [d({ type: 'MAP_BIOME_ENTERED', biomeId, biomeName }), w(200), d(log(`Entered ${biomeName}!`)), w(300)] };
    }

    case 'RunPresentationRevealed':
      // The run's generation + type roster, echoed on every hub attach. Control-plane (`now`, not a step):
      // theming must apply immediately, never queue behind whatever animation is mid-flight on a reconnect.
      return {
        now: [{
          type: 'RUN_PRESENTATION',
          generation: payload.generation as string,
          typeRoster: (payload.typeRoster as string[]) ?? [],
        }],
      };

    case 'RegionMapRevealed': {
      // The Town Map grid, sent at run start and for each new course — feed it to the map overlay (no battle-log line).
      const biomes = parseRegionBiomes(payload);
      const routes: RegionRoute[] = ((payload.routes as Array<Record<string, unknown>>) ?? []).map(r => ({
        fromBiomeId: r.fromBiomeId as string,
        toBiomeId: r.toBiomeId as string,
        cells: ((r.cells as Array<Record<string, unknown>>) ?? []).map(c => ({
          x: c.x as number,
          y: c.y as number,
        })),
      }));
      return {
        steps: [
          d({
            type: 'REGION_MAP_REVEALED',
            width: (payload.width as number) ?? 0,
            height: (payload.height as number) ?? 0,
            biomes,
            routes,
            landName: parseLandName(payload),
          }),
        ],
      };
    }

    case 'BiomeNodePlanRevealed':
      // The current biome's seeded node ladder — feed it to the encounter-map overlay. No battle-log line.
      return { steps: [d({ type: 'MAP_PLAN_REVEALED', nodeKinds: (payload.nodeKinds as string[]) ?? [], boss: parseBoss(payload) })] };

    case 'RunMapSnapshot':
      // A reconnect's absolute route state — a queued step, so it lands after the replayed biome and plan (R1d-d).
      return { steps: [d({
        type: 'MAP_SNAPSHOT',
        routePath: (payload.routePath as string[]) ?? [],
        nodesEntered: (payload.nodesEntered as number) ?? 0,
        restReached: (payload.restReached as boolean) ?? false,
      })] };

    case 'PrizeMoneyWon': {
      const defeated = ctx.trainer?.defeated.replace('{PLAYER}', () => ctx.trainerName || 'You');
      return { steps: [
        w(300),
        ...(defeated ? [d(log(defeated, 'event')), w(500)] : []),
        ...moneyGained(ctx.prizeMoney, payload, ctx.trainerName),
      ] };
    }

    case 'CoinsPickedUp':
      return { steps: [w(300), ...moneyGained(ctx.coinsPickedUp, payload, ctx.trainerName)] };

    case 'BadgeWon': {
      const badgeId = payload.badgeId as string;
      return { steps: [
        w(300),
        d({ type: 'BADGE_WON', badgeId }),
        ...(ctx.badges ? [d(log(receivedLine(ctx.badges, badgeId, ctx.trainerName || 'You')))] : []),
        ...playJingle('playLevelUpSound', ctx.levelUpJingle),
        jingleEnd(ctx.levelUpJingle, 0, 700),
      ] };
    }

    case 'RunBadgesSnapshot':
      return { steps: [d({ type: 'BADGES_SNAPSHOT', badges: (payload.badges as string[]) ?? [] })] };

    case 'RewardChoiceOffered': {
      // A pick-one-of-N (two rarity-rolled items or a gold bag). This arm only shows the picker — the chosen
      // option is applied + announced by a following RewardGranted (the drop hover).
      const rcSource = payload.source as string;
      const options: RewardOption[] = ((payload.options as Array<Record<string, unknown>>) ?? []).map(o => ({
        kind: o.kind as RewardOption['kind'],
        itemId: (o.itemId as number) ?? 0,
        itemName: (o.itemName as string | null) ?? null,
        rarity: (o.rarity as RewardRarity | null) ?? null,
        gold: (o.gold as number) ?? 0,
        hpRestore: (o.hpRestore as number) ?? 0,
        cureStatus: (o.cureStatus as boolean) ?? false,
        restoreLowPp: (o.restoreLowPp as boolean) ?? false,
        label: (o.label as string | null) ?? null,
        moveName: (o.moveName as string | null) ?? null,
        power: (o.power as number) ?? 0,
        accuracy: (o.accuracy as number) ?? 0,
        damageType: (o.damageType as string | null) ?? null,
        attackType: (o.attackType as string | null) ?? null,
        pp: (o.pp as number) ?? 0,
        speciesId: (o.speciesId as number) ?? 0,
        level: (o.level as number) ?? 0,
      }));
      return { steps: [w(200), d({ type: 'SHOW_REWARD_CHOICE', source: rcSource, options })] };
    }

    case 'RewardGranted': {
      const rSource = payload.source as string;
      const gold = payload.gold as number;
      const goldTotal = payload.goldTotal as number;
      const itemNames = (payload.itemNames as string[]) ?? [];
      // A granted reward: bump the gold total, log a loot line, and raise the transient drop hover (the view
      // auto-dismisses it, so there is no HIDE step).
      const steps: Step[] = [
        w(200),
        d({ type: 'SET_GOLD', gold: goldTotal }),
        d(log(rewardGrantedMsg(rSource, gold, itemNames), 'loot')),
        w(300),
      ];
      if (gold > 0 || itemNames.length > 0)
        steps.push(d({ type: 'SHOW_DROP', gold, itemNames }));
      return { steps };
    }

    case 'ShopOffered': {
      // Deviates from the blocking-modal norm above: it's iterative — the modal stays open across purchases
      // (each BuyShopItem echoes a ShopItemPurchased), so no HIDE step here; the player's Leave closes it
      // (optimistically in useBattleHub).
      const shopItems: ShopOfferItem[] = ((payload.items as Array<Record<string, unknown>>) ?? []).map(o => ({
        itemId: (o.itemId as number) ?? 0,
        itemName: (o.itemName as string) ?? '',
        price: (o.price as number) ?? 0,
        rarity: o.rarity as RewardRarity,
      }));
      return { steps: [w(200), d({ type: 'SHOW_SHOP', items: shopItems, balance: payload.balance as number })] };
    }

    case 'ShopItemPurchased': {
      // A shop purchase resolved: update the wallet (HUD + the modal's live balance so Buy buttons re-gate) and
      // log a loot line. The modal stays open for more buys.
      const boughtName = payload.itemName as string;
      const price = payload.price as number;
      const balance = payload.balance as number;
      return { steps: [
        w(150),
        d({ type: 'SHOP_PURCHASED', itemName: boughtName, price, balance }),
        d(log(`Bought ${boughtName} for ${price}₽!`, 'loot')),
        w(200),
      ] };
    }

    case 'AcquisitionOffered': {
      // A themed draft, boss catch or Master Ball offers a creature to add to the party. Queued (not immediate) so it
      // follows any in-flight win animation.
      const party = parsePartyMembers(payload.party);
      const offer: AcquisitionOffer = {
        source: payload.source as string,
        speciesId: payload.speciesId as number,
        name: payload.name as string,
        level: payload.level as number,
        types: (payload.types as string[]) ?? [],
        maxHp: payload.maxHp as number,
        partyFull: (payload.partyFull as boolean) ?? false,
        pcFull: (payload.pcFull as boolean) ?? false,
        party,
      };
      return { steps: [w(200), d({ type: 'SHOW_ACQUISITION', offer })] };
    }

    case 'CreatureAcquired': {
      // The offer was accepted — the creature joined the roster. (The modal already closed on the player's press;
      // the PartyUpdated snapshot that follows refreshes the panel.) Log a loot-toned line.
      const name = payload.name as string;
      const replaced = payload.replaced as boolean;
      const replacedName = payload.replacedName as string | null;
      const msg = replaced && replacedName
        ? `${name} joined the party! (${replacedName} was released.)`
        : `${name} joined the party!`;
      return { steps: [w(150), d(log(msg, 'loot')), w(400)] };
    }

    case 'SentToPc':
      return { steps: [w(150), ...pcLine(ctx.pc?.transferred, payload.name as string), w(400)] };

    case 'StorageOffered':
      return { steps: [d({ type: 'MAP_PIN_TO_REST' }), w(200), d({
        type: 'SHOW_STORAGE',
        party: parsePartyMembers(payload.party),
        stored: parsePartyMembers(payload.stored),
        partyCapacity: payload.partyCapacity as number,
        pcCapacity: payload.pcCapacity as number,
      })] };

    case 'StorageChanged':
      return { steps: [
        d({ type: 'STORAGE_CHANGED', party: parsePartyMembers(payload.party), stored: parsePartyMembers(payload.stored) }),
        ...pcLine(ctx.pc?.stored, payload.storedName as string | null),
        ...pcLine(ctx.pc?.takenOut, payload.takenOutName as string | null),
      ] };

    case 'AcquisitionDeclined': {
      // The offer was declined — a pure no-op; narrate it so the beat isn't silent.
      const name = payload.name as string;
      return { steps: [w(120), d(log(`Left ${name} in the wild.`)), w(300)] };
    }

    case 'PartyUpdated':
      // The roster changed (a deposit / lead swap) or was re-snapshotted (whole-party heal) — refresh the party
      // panel. No battle-log line (the CreatureAcquired / LeadChanged / heal lines carry the narration).
      return { steps: [d({ type: 'PARTY_SET', members: parsePartyMembers(payload.members) })] };

    case 'LeadChoiceOffered':
      // A between-biome lead choice (Stage 1d): raise the lead-select modal over the current roster.
      return { steps: [w(200), d({ type: 'SHOW_LEAD_CHOICE', party: parsePartyMembers(payload.party) })] };

    case 'LeadChanged': {
      // A lead swap is the one way "who the player is" changes WITHOUT anyone taking the field — no
      // CreatureSwitchedIn announces it — so LEAD_CHANGED must itself retarget the player HUD onto the new
      // lead: without it the nameplate/HP bar keep describing the outgoing creature and `Lv` never self-
      // corrects. Swaps the sprite too (a permanent change, like CreatureSwitchedIn). Visible after a mutual-KO
      // promotion, where the outgoing lead is a corpse at 0 HP.
      const name = payload.name as string;
      const id = payload.id as number;
      const speciesId = payload.speciesId as number;
      return { steps: [
        w(150),
        emit({ type: 'swapPlayerCreature', speciesId }),
        d({ type: 'LEAD_CHANGED', id, name, speciesId }),
        d(log(`${name} is now your lead!`, 'event')),
        w(400),
      ] };
    }

    case 'SwitchInOffered': {
      // The active creature fainted but the bench has a live member — a forced (non-dismissable) switch-in
      // modal. Queued so it follows the faint animation cleanly.
      const party = parsePartyMembers(payload.party);
      const faintedName = payload.faintedName as string;
      return { steps: [w(200), d({ type: 'SHOW_SWITCH_IN', party, faintedName })] };
    }

    case 'CreatureSwitchedIn': {
      // A replacement was sent in (the modal already closed on the player's press). Swap the player sprite to the
      // incoming species, retarget the nameplate onto it, and narrate the send-in. It battles the same enemy from
      // the next turn (which refreshes the XP bar + moves). The PartyUpdated snapshot that follows re-flags the lead.
      const name = payload.name as string;
      const id = payload.id as number;
      const speciesId = payload.speciesId as number;
      const level = payload.level as number;
      const hp = payload.hp as number;
      const maxHp = payload.maxHp as number;
      const status = payload.status as string;
      return { steps: [
        w(200),
        emit({ type: 'swapPlayerCreature', speciesId }),
        d({ type: 'SWITCHED_IN', id, name, speciesId, level, hp, maxHp, status }),
        d(log(`Go! ${name}!`, 'event')),
        w(400),
      ] };
    }

    case 'RunNodeEntered': {
      // Every node advances the encounter-map pin one step (incl. WildBattle, which drives the pin but shows no
      // banner — a plain wild encounter reads as before). Elite/Boss and the interaction nodes also title a
      // standout 'event' banner in the log.
      const kind = payload.kind as string;
      const advance = d({ type: 'MAP_NODE_ENTERED' });
      if (kind === 'WildBattle') return { steps: [advance] };
      const banner = runNodeBannerMsg(kind, ctx.boss, ctx.biomeName);
      return { steps: [advance, w(200), d(log(banner, 'event')), w(300)] };
    }

    // ── Turn events: sequenced through the animation timeline ──────────────────
    case 'MoveUsed': {
      const attacker = named('attacker');
      const moveName = payload.moveName as string;
      return announceThenLunge(`${attacker} used ${formatMoveName(moveName)}!`, payload.attackerId as number);
    }

    case 'RampageContinues': {
      const cName = named('creature');
      return announceThenLunge(`${cName} is thrashing about!`, payload.creatureId as number);
    }

    case 'BindingContinues': {
      const cName = named('creature');
      return announceThenLunge(`${cName}'s attack continues!`, payload.creatureId as number);
    }

    case 'MoveMissed': {
      const aName = named('attacker');
      const mName = payload.moveName as string;
      const line =
        payload.line === 'AttackMissed' ? `${aName}'s attack missed!` : `${aName}'s ${formatMoveName(mName)} missed!`;
      return { steps: [w(200), d(log(line))] };
    }

    case 'MoveHadNoEffect': {
      // Type immunity (e.g. Ghost vs a Normal/Fighting move).
      const targetName = named('target');
      return { steps: [w(650), d(log(`It doesn't affect ${targetName}!`)), w(800)] };
    }

    case 'MoveUnaffected': {
      // Gen 1 prints two different texts: _UnaffectedText (OHKO) and _IsUnaffectedText (Roar vs a trainer).
      const targetName = named('target');
      const line = payload.cause === 'OneHitKo' ? `${targetName}'s unaffected!` : `${targetName} is unaffected!`;
      return { steps: [w(650), d(log(line)), w(800)] };
    }

    case 'MoveDidntAffect': {
      // Gen 1's _DidntAffectText, distinct from the type-immunity "doesn't affect".
      const targetName = named('target');
      return { steps: [w(650), d(log(`It didn't affect ${targetName}!`)), w(800)] };
    }

    case 'MoveEvaded': {
      // _EvadedAttackText.
      const targetName = named('target');
      return { steps: [w(650), d(log(`${targetName} evaded attack!`)), w(800)] };
    }

    case 'AlreadyAsleep': {
      // A sleep move on an already-asleep target (Gen 1's distinct line).
      const targetName = named('target');
      return { steps: [w(120), d(log(`${targetName} is already asleep!`))] };
    }

    case 'ButNothingHappened': {
      // A stat already at its cap: pokered's "Nothing happened!".
      return { steps: [w(650), d(log('Nothing happened!')), w(800)] };
    }

    case 'SplashResolved': {
      const text = payload.line === 'NoEffect' ? 'No effect!' : 'But nothing happened.';
      return { steps: [w(650), d(log(text)), w(800)] };
    }

    case 'NoMovesLeft': {
      const cName = named('creature');
      return { steps: [d(log(`${cName} has no moves left!`)), w(1000)] };
    }

    case 'Rested': {
      const cName = named('creature');
      const text = payload.curedStatus
        ? `${cName} fell asleep and became healthy!`
        : payload.line === 'StartedSleeping' ? `${cName} started sleeping!` : `${cName} went to sleep!`;
      return { steps: [
        d({ type: 'UPDATE_STATUS', id: payload.creatureId as number, status: 'Sleep' }),
        emit({ type: 'playStatusSound' }),
        w(300),
        d(log(text)),
      ] };
    }

    case 'SubstituteCreated': {
      return { steps: [w(300), d(log('It created a SUBSTITUTE!')), w(600)] };
    }

    case 'SubstituteMade': {
      const name = named('creature');
      return { steps: [w(300), d(log(`${name} made a SUBSTITUTE!`)), w(600)] };
    }

    case 'SubstituteAlreadyUp': {
      const name = named('creature');
      return { steps: [w(300), d(log(`${name} has a SUBSTITUTE!`)), w(600)] };
    }

    case 'SubstituteTooWeak': {
      return { steps: [w(300), d(log('Too weak to make a SUBSTITUTE!')), w(600)] };
    }

    case 'SubstituteAbsorbedHit': {
      const name = named('creature');
      return { steps: [w(300), d(log(`The SUBSTITUTE took damage for ${name}!`)), w(600)] };
    }

    case 'SubstituteBroke': {
      const name = named('creature');
      return { steps: [w(300), d(log(`${name}'s SUBSTITUTE broke!`)), w(600)] };
    }

    case 'SubstituteFaded': {
      const name = named('creature');
      return { steps: [w(300), d(log(`${name}'s SUBSTITUTE faded!`)), w(600)] };
    }

    case 'DamageDealt': {
      const targetName = named('target');
      const targetId   = payload.targetId as number;
      const hpAfter    = payload.hpAfter as number;
      const isCrit     = payload.isCrit as boolean;
      const eff        = payload.typeEffectiveness as number;
      const damage     = payload.damage as number;

      // Immunity: no hit, no damage number — just the Gen 1 line (red).
      if (eff === 0) {
        return { steps: [w(650), d(log(`It doesn't affect ${targetName}!`, 'immune')), w(800)] };
      }

      // Dev Mode: the engine's non-crit low–high for this hit rides on the event (withheld by the server unless
      // dev is on), printed right behind the actual damage — "took 37 damage (32–38)!".
      const range = formatDamageRange(payload.minDamage as number | null | undefined, payload.maxDamage as number | null | undefined);
      let msg = `${targetName} took ${damage} damage${range ? ` (${range})` : ''}!`;
      const wording = payload.wording as string;
      if (payload.printsCritLine) msg += ` ${critLine(wording)}`;
      if (payload.printsOneHitKoLine) msg += ` ${oneHitKoLine(wording)}`;
      // Tint the line by type effectiveness: super-effective green, not-very-effective grey.
      const tone: LogTone | undefined = eff > 1 ? 'super' : eff < 1 ? 'weak' : undefined;
      const effLine = payload.printsEffectivenessLine ? effectivenessLine(eff, wording) : null;
      if (effLine) msg += ` ${effLine}`;

      return { steps: [
        emit({ type: 'playHitSound', isCrit }),
        emit({ type: 'playDamageShake', side: side(targetId) }), // hit reaction: jolt the struck sprite
        d({ type: 'UPDATE_HP', id: targetId, hp: hpAfter }),
        w(650),
        d(log(msg, tone)),
        w(800),   // breathing room between the two attackers' sequences
      ] };
    }

    case 'SoakedHitReport': {
      const eff = payload.typeEffectiveness as number;
      const wording = payload.wording as string;
      const effLine = payload.printsEffectivenessLine ? effectivenessLine(eff, wording) : null;
      const steps: Step[] = [];
      if (payload.printsCritLine) steps.push(w(300), d(log(critLine(wording))), w(600));
      if (payload.printsOneHitKoLine) steps.push(w(300), d(log(oneHitKoLine(wording))), w(600));
      if (effLine) steps.push(w(300), d(log(effLine, eff > 1 ? 'super' : 'weak')), w(600));
      return { steps };
    }

    case 'RecoilDamage': {
      const srcName = named('source');
      const hpAfter = payload.hpAfter as number;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.sourceId as number, hp: hpAfter }), w(400), d(log(`${srcName} is hit by recoil!`))] };
    }

    case 'CrashDamage': {
      const srcName = named('source');
      const hpAfter = payload.hpAfter as number;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.sourceId as number, hp: hpAfter }), w(400), d(log(`${srcName} kept going and crashed!`))] };
    }

    case 'MultiHitCompleted': {
      const hits = payload.hits as number;
      const hit = payload.line === 'HitTheEnemy' ? 'Hit the enemy' : 'Hit';
      return { steps: [w(120), d(log(`${hit} ${hits} times!`))] };
    }

    case 'CoinsScattered':
      return { steps: [w(120), d(log('Coins scattered everywhere!'))] };

    case 'CreatureFainted': {
      const faintedName = battleName(payload.name as string, payload.id as number);
      return { steps: [
        emit({ type: 'playFaintAnimation', side: side(payload.id as number) }),
        anim(),
        w(200),
        d({ type: 'CLEAR_STATUS', id: payload.id as number }),
        d(log(`${faintedName} fainted!`)),
      ] };
    }

    case 'CreatureCaught': {
      const name = payload.name as string;
      return { steps: [
        emit({ type: 'leaveField', side: 'enemy', to: 'Flying' }),
        anim(),
        d({ type: 'CLEAR_STATUS', id: payload.id as number }),
        d(log(`${name} was caught!`, 'loot')),
        w(500),
      ] };
    }

    case 'CreatureFled': {
      // Reset the player sprite in case it Transformed: a flee skips BattleEnded, where that revert fires.
      const name = battleName(payload.name as string, payload.id as number);
      const msg = fledMsg(name, payload.moveName as string);
      return { steps: [emit({ type: 'resetPlayerSprite' }), w(150), d(log(msg)), w(500)] };
    }

    case 'ExperienceGained': {
      const cName   = payload.creatureName as string;
      const amount  = payload.amount as number;
      // True for any off-field award: a participant that fought and was switched back out (earning the same
      // share as the finisher), or a never-deployed member paid the innate bench Exp-Share — neither is the
      // creature on the field, so log the gain and leave the on-field XP bar alone. Only the active creature
      // drives that bar (mirrors LeveledUp.onBench).
      const onBench = payload.onBench as boolean;
      // Fill the bar by the award, capped at the current level's max. If it tops out, the level-up
      // event that follows handles the reset + refill into the new level.
      return { steps: [
        d(log(`${cName} gained ${amount} EXP. Points!`)),
        ...(onBench ? [] : [d({ type: 'XP_GAIN' as const, amount })]),
        w(800),
      ] };
    }

    case 'LeveledUp': {
      const cName         = payload.creatureName as string;
      const newLevel      = payload.newLevel as number;
      const xpThisLevel   = payload.xpThisLevel as number;
      const xpToNextLevel = payload.xpToNextLevel as number;
      const stats         = payload.stats as StatBlock;
      const gains         = payload.statGains as StatBlock;
      const onBench        = payload.onBench as boolean;
      // A benched party member levelled up from the innate Exp-Share. Surface it the same way — announce it,
      // play the jingle, and show the attributed stat panel (named, so the player sees WHICH creature) — but
      // do NOT touch the on-field creature's nameplate level or XP bar (no LEVELED_UP / XP_SET): only the
      // active lead drives those. The party strip reflects the bench member's new level via PartyUpdated.
      if (onBench) {
        return { steps: [
          w(150),
          d(log(`${cName} grew to level ${newLevel}!`)),
          ...playJingle('playLevelUpSound', ctx.levelUpJingle),
          d({ type: 'SHOW_LEVEL_UP', creatureName: cName, level: newLevel, gains, totals: stats }),
          jingleEnd(ctx.levelUpJingle, 0, 700),
        ] };
      }
      // The active creature. The bar is full from the preceding gain. Reset it onto the new
      // level's scale and tick the level, announce the level, play the level-up jingle, then show the Gen 1
      // stat-gain panel (gains + new totals) and refill the bar to the leftover XP. The panel is NOT
      // auto-hidden here: it stays up until the player's next click (BattleScreen dispatches HIDE_LEVEL_UP).
      return { steps: [
        w(300),
        d({ type: 'LEVELED_UP', newLevel, xpToNextLevel }),
        w(150),
        d(log(`${cName} grew to level ${newLevel}!`)),
        ...playJingle('playLevelUpSound', ctx.levelUpJingle),
        d({ type: 'SHOW_LEVEL_UP', creatureName: cName, level: newLevel, gains, totals: stats }),
        w(300),
        d({ type: 'XP_SET', value: xpThisLevel }),
        jingleEnd(ctx.levelUpJingle, 300, 500),
      ] };
    }

    // ── Level-up move learning ─────────────────────────────────────────────────
    case 'MoveLearned': {
      const cName = payload.creatureName as string;
      const mName = payload.moveName as string;
      return { steps: [
        w(150),
        d(log(`${cName} learned ${formatMoveName(mName)}!`)),
        ...playJingle('playMoveLearnedSound', ctx.levelUpJingle),
        jingleEnd(ctx.levelUpJingle, 0, 600),
      ] };
    }

    case 'MoveReplacementRequired': {
      // Four slots full — announce, then raise the replace-move modal.
      const cName        = payload.creatureName as string;
      const newMoveName  = payload.newMoveName as string;
      const currentMoves = payload.currentMoves as string[];
      return { steps: [
        w(300),
        d(log(`${cName} is trying to learn ${formatMoveName(newMoveName)}!`)),
        w(500),
        d(log(`But ${cName} already knows 4 moves.`)),
        w(300),
        d({ type: 'SHOW_MOVE_REPLACEMENT', creatureName: cName, newMoveName, currentMoves }),
      ] };
    }

    case 'MoveForgotten': {
      const cName = payload.creatureName as string;
      const mName = payload.moveName as string;
      return { steps: [w(150), d(log(`${cName} forgot ${formatMoveName(mName)}!`)), w(400)] };
    }

    case 'MoveTeachTargetRequired': {
      // A picked moveTeach reward is ready — raise the "teach to a Pokémon?" screen.
      const candidates = parseCandidates(payload);
      return { steps: [
        w(200),
        d({
          type: 'SHOW_MOVE_TEACH_TARGET',
          moveName: payload.moveName as string,
          power: payload.power as number,
          accuracy: payload.accuracy as number,
          damageType: payload.damageType as string,
          attackType: payload.attackType as string,
          pp: payload.pp as number,
          candidates,
        }),
      ] };
    }

    case 'StoneTargetRequired':
      return { steps: [
        w(200),
        d({ type: 'SHOW_STONE_TARGET', stoneName: payload.stoneName as string, candidates: parseCandidates(payload) }),
      ] };

    case 'MoveLearnDeclined': {
      const cName = payload.creatureName as string;
      const mName = payload.moveName as string;
      return { steps: [w(150), d(log(`${cName} did not learn ${formatMoveName(mName)}.`)), w(500)] };
    }

    // ── Evolution (between encounters) ─────────────────────────────────────────
    // Allow → CreatureEvolved (morph); Cancel → EvolutionCancelled (log).
    case 'EvolutionOffered': {
      const fromName      = payload.fromName as string;
      const toName        = payload.toName as string;
      const fromSpeciesId = payload.fromSpeciesId as number;
      const toSpeciesId   = payload.toSpeciesId as number;
      return { steps: [
        w(300),
        d(log(`What? ${fromName} is evolving!`)),
        w(300),
        d({ type: 'SHOW_EVOLUTION_PROMPT', fromName, toName, fromSpeciesId, toSpeciesId }),
      ] };
    }

    // A stone's evolution can't be cancelled: the same line, no prompt.
    case 'EvolutionStarted':
      return { steps: [w(300), d(log(`What? ${payload.creatureName as string} is evolving!`)), w(300)] };

    case 'EvolutionCancelled': {
      const cName = payload.creatureName as string;
      return { steps: [w(150), d(log(`${cName} stopped evolving.`)), w(500)] };
    }

    // Design: SPRITE_PRESENTATION.md → "The evolution screen".
    case 'CreatureEvolved': {
      // The "is evolving!" line already played on EvolutionOffered or EvolutionStarted.
      const fromName      = payload.fromName as string;
      const toName        = payload.toName as string; // the live display name post-evolution — a nickname
                                                        // survives evolution, so this is NOT necessarily the
                                                        // evolved species' own name (docs/TODO.md — Creature
                                                        // Naming). Used for identity retargeting only.
      const toSpeciesId   = payload.toSpeciesId as number;
      const toSpeciesName = payload.toSpeciesName as string; // the evolved species' own name, regardless of
                                                              // nickname — the one-time announcement uses this.
      return { steps: [
        w(200),
        d({ type: 'SHOW_EVOLUTION_SCREEN', fromName, toSpeciesName, fromSpeciesId: payload.fromSpeciesId as number, toSpeciesId }),
        // Past the overlay's fade-in, so the swap is never seen.
        ...((payload.creatureId as number) === ctx.playerId ? [w(200), emit({ type: 'evolvePlayerSprite', toSpeciesId })] : []),
        { kind: 'awaitEvolutionScreen' },
        d({ type: 'CREATURE_RENAMED', id: payload.creatureId as number, toName, toSpeciesId }),
        d({ type: 'HIDE_EVOLUTION_SCREEN' }),
        d(log(`${fromName} evolved into ${toSpeciesName}!`)),
        w(600),
      ] };
    }

    case 'StatusApplied': {
      const tName  = named('target');
      const status = payload.status as string;
      return { steps: [
        d({ type: 'UPDATE_STATUS', id: payload.targetId as number, status }),
        emit({ type: 'playStatusSound' }),
        w(300),
        d(log(statusAppliedMsg(tName, status))),
      ] };
    }

    case 'StatusDamage': {
      const tName  = named('target');
      const hpAftr = payload.hpAfter as number;
      const src    = payload.source === 'BadPoison' ? 'toxic poison' : payload.source as string;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.targetId as number, hp: hpAftr }), w(400), d(log(`${tName} is hurt by ${src}!`))] };
    }

    case 'StatusCleared': {
      const cName     = named('creature');
      const wasStatus = payload.wasStatus as string;
      return { steps: [d({ type: 'CLEAR_STATUS', id: payload.creatureId as number }), w(120), d(log(statusClearedMsg(cName, wasStatus)))] };
    }

    case 'ActionBlocked': {
      const cName  = named('creature');
      const reason = payload.reason as string;
      const steps = [w(300), d(log(actionBlockedMsg(cName, reason)))];
      // SPRITE_PRESENTATION.md §1.3: full paralysis brings a Fly or Dig user back into view.
      if (reason === 'Paralysis') steps.push(emit({ type: 'returnToField', side: side(payload.creatureId as number) }));
      return { steps: [...steps, w(800)] };
    }

    case 'ConfusionStarted': {
      const tName = named('target');
      return { steps: [emit({ type: 'playStatusSound' }), w(300), d(log(`${tName} became confused!`))] };
    }

    case 'ConfusionAlready': {
      const tName = named('target');
      return { steps: [w(120), d(log(`${tName} is already confused!`))] };
    }

    case 'MoveFailed': {
      return { steps: [w(120), d(log('But it failed!'))] };
    }

    case 'MirrorMoveFailed': {
      return { steps: [w(120), d(log('The MIRROR MOVE failed!'))] };
    }

    case 'ConfusionMessage': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} is confused!`))] };
    }

    case 'ConfusionDamage': {
      const cName  = named('creature');
      const hpAftr = payload.hpAfter as number;
      const id = payload.creatureId as number;
      return { steps: [
        d({ type: 'UPDATE_HP', id, hp: hpAftr }),
        w(400),
        d(log(`${cName} hurt itself in confusion!`)),
        emit({ type: 'returnToField', side: side(id) }),
      ] };
    }

    case 'ConfusionCleared': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName}'s confused no more!`))] };
    }

    case 'StatStageChanged': {
      const cName = named('creature');
      const delta = payload.delta as number;
      const stat  = payload.stat as string;
      const dir   = delta > 0 ? 'rose' : 'fell';
      const sharp = Math.abs(delta) >= 2 ? ' sharply' : '';
      return { steps: [
        w(120),
        emit({
          type: 'playStatArrow',
          side: side(payload.creatureId as number),
          direction: delta > 0 ? 'up' : 'down',
          count: sharp ? 2 : 1,
        }),
        w(STAT_ARROW_MS),
        d(log(`${cName}'s ${stat}${sharp} ${dir}!`)),
      ] };
    }

    case 'HazeClearedStages': {
      const text = payload.line === 'StatusChangesEliminated' ? 'All STATUS changes are eliminated!' : 'All stat changes were eliminated!';
      return { steps: [w(120), d(log(text))] };
    }

    case 'DrainHealed': {
      const srcName    = named('source');
      const hpAftr     = payload.hpAfter as number;
      const healAmount = payload.healAmount as number;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.sourceId as number, hp: hpAftr }), w(300), d(log(`${srcName} restored ${healAmount} HP!`))] };
    }

    case 'Healed': {
      const cName  = named('creature');
      const hpAftr = payload.hpAfter as number;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.creatureId as number, hp: hpAftr }), w(300), d(log(`${cName} regained health!`))] };
    }

    // --- Items (using a bag item in battle). The HP/status/PP result rides on the effect events that
    // follow (Healed / StatusCleared / StatStageChanged / PpRestored); these arms just narrate. ---
    case 'ItemUsed': {
      const itemName = (payload.itemName as string).replace(/-/g, ' ').toUpperCase();
      const trainer  = payload.trainerName as string | null | undefined;
      const line = trainer && ctx.trainerUsedItem
        ? ctx.trainerUsedItem
          .replace('{TRAINER}', () => trainer.toUpperCase())
          .replace('{ITEM}', () => itemName)
          .replace('{POKEMON}', () => payload.targetName as string)
        : `Used ${itemName} on ${named('target')}!`;
      return { steps: [d(log(line)), w(400)] };
    }

    case 'PpRestored': {
      const cName = named('creature');
      const mName = payload.moveName as string;
      return { steps: [w(120), d(log(`${cName}'s ${formatMoveName(mName)} PP was restored!`))] };
    }

    case 'ItemUseFailed':
      return { steps: [
        w(120),
        ...(payload.cause === 'BlockedByTrainer'
          ? [d(log('The trainer blocked the BALL!')), w(650), d(log(`Don't be a thief!`))]
          : [d(log(`It won't have any effect!`))]),
        d({ type: 'ITEM_USE_FAILED' }),
      ] };

    case 'Revived': {
      // A Revive/Max Revive brought a fainted BENCH member back — narrate it. The member isn't a nameplate, so
      // its HP bar repaints off the PartyUpdated snapshot that follows (like the whole-party heal), not here.
      const cName = payload.creatureName as string;
      return { steps: [w(150), d(log(`${cName} was revived!`)), w(300)] };
    }

    case 'MimicLearned': {
      const cName = named('creature');
      const mName = payload.moveName as string;
      return { steps: [w(120), d(log(`${cName} learned ${formatMoveName(mName)}!`))] };
    }

    case 'MimicChoiceOffered': {
      // Queued after the "used MIMIC!" line; the move waits server-side until RespondMimicChoice answers.
      const creatureName = payload.creatureName as string;
      const moves = payload.moves as string[];
      return { steps: [w(200), d({ type: 'SHOW_MIMIC_CHOICE', creatureName, moves })] };
    }

    case 'TransformedInto': {
      const cName = named('creature');
      const tName = payload.targetName as string;
      const intoSpeciesId = payload.intoSpeciesId as number;
      // Morph the transforming side's sprite to the copied species, then announce it (player → back sprite,
      // enemy → front sprite; the scene resolves the directory from the side).
      return { steps: [
        w(300),
        emit({ type: 'transformSprite', side: side(payload.creatureId as number), speciesId: intoSpeciesId }),
        d(log(`${cName} transformed into ${tName}!`)),
        w(500),
      ] };
    }

    case 'ConvertedType': {
      const cName = named('creature');
      const tName = named('target');
      const nType = payload.newType as string;
      const text = payload.line === 'ConvertedToTargetsType'
        ? `Converted type to ${tName}'s!`
        : `${cName} transformed into the ${nType.toUpperCase()}-type!`;
      return { steps: [w(300), d(log(text))] };
    }

    case 'ScreenApplied': {
      const cName = named('creature');
      const sName = payload.screenName as string;
      return { steps: [emit({ type: 'playStatusSound' }), w(300), d(log(`${cName} was protected by ${sName}!`))] };
    }

    case 'GuardFaded': {
      const owner = payload.side === 'Player' ? 'Your' : 'Enemy';
      const fade: Record<string, string> = {
        Reflect: 'REFLECT faded!',
        LightScreen: 'LIGHT SCREEN fell!',
        Mist: 'MIST faded!',
        FocusEnergy: 'FOCUS ENERGY faded!',
      };
      const line = fade[payload.effect as string];
      if (line === undefined) return {};
      return { steps: [w(120), d(log(`${owner} POKéMON's ${line}`))] };
    }

    case 'FocusEnergyApplied': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} is getting pumped!`))] };
    }

    case 'BideStoring': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} is storing energy!`))] };
    }

    case 'BideUnleashed': {
      const cName = named('creature');
      return announceThenLunge(`${cName} unleashed energy!`, payload.creatureId as number);
    }

    case 'RageBuilding': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName}'s RAGE is building!`))] };
    }

    case 'LeechSeedApplied': {
      const tName = named('target');
      return { steps: [w(120), d(log(`${tName} was seeded!`))] };
    }

    case 'LeechSeedDamage': {
      const dName  = named('drained');
      const hpAftr = payload.hpAfter as number;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.drainedId as number, hp: hpAftr }), w(400), d(log(`${dName}'s health was sapped by Leech Seed!`))] };
    }

    case 'LeechSeedHealed': {
      const hpAftr = payload.hpAfter as number;
      return { steps: [d({ type: 'UPDATE_HP', id: payload.healedId as number, hp: hpAftr })] };
    }

    case 'Recharging': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} must recharge!`))] };
    }

    case 'BindingStarted': {
      if (payload.line !== 'Squeezed') return {};
      const tName = named('target');
      const mName = payload.moveName as string;
      return { steps: [w(120), d(log(`${tName} was squeezed by ${formatMoveName(mName)}!`))] };
    }

    case 'BindingBlocked': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} is bound and can't move!`))] };
    }

    case 'FlinchBlocked': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} flinched and couldn't move!`))] };
    }

    case 'ChargingUp': {
      const cName = named('creature');
      const mName = payload.moveName as string;
      const to = payload.outOfReach as 'None' | 'Flying' | 'Underground';
      const line = d(log(chargingMsg(cName, mName)));
      if (to === 'None') return { steps: [w(120), line] };
      return { steps: [w(120), emit({ type: 'leaveField', side: side(payload.creatureId as number), to }), anim(), line] };
    }

    case 'MoveDisabled': {
      const tName = named('target');
      const mName = payload.moveName as string;
      return { steps: [w(120), d(log(`${tName}'s ${formatMoveName(mName)} was disabled!`))] };
    }

    case 'MoveIsDisabled': {
      const cName = named('creature');
      const mName = payload.moveName as string;
      return { steps: [w(120), d(log(`${cName}'s ${formatMoveName(mName)} is disabled!`))] };
    }

    case 'MoveReEnabled': {
      const cName = named('creature');
      const mName = payload.moveName as string;
      return { steps: [w(120), d(log(`${cName}'s ${formatMoveName(mName)} is no longer disabled!`))] };
    }

    case 'MistApplied': {
      const cName = named('creature');
      return { steps: [emit({ type: 'playStatusSound' }), w(300), d(log(`${cName} became shrouded in mist!`))] };
    }

    case 'StatDropBlocked': {
      const cName = named('creature');
      return { steps: [w(120), d(log(`${cName} is protected by the mist!`))] };
    }

    default:
      return {};
  }
}

// ── Driver (the only place with timers / bridge access) ─────────────────────

// Under E2E, collapse the cadence delays so specs run fast while preserving step
// ordering (a tiny non-zero value keeps the microtask/timer sequence intact).
export const delay = (ms: number) => new Promise<void>(resolve => setTimeout(resolve, E2E ? Math.min(ms, 12) : ms));

// Resolve when Phaser signals the animation is done — but never hang the battle
// log if that signal is lost (e.g. a stale scene listener after an HMR remount).
// E2E uses a short fallback: headless WebGL often never fires animationComplete,
// so this also bounds per-move time (keeps a small gap for ordering assertions).
function waitForBridge(
  event: 'animationComplete' | 'entryComplete' | 'evolutionScreenComplete' = 'animationComplete',
  timeoutMs = E2E ? 100 : 3000,
): Promise<void> {
  return new Promise<void>(resolve => {
    let settled = false;
    let timer: ReturnType<typeof setTimeout>;
    const finish = () => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      bridge.off(event, handler);
      resolve();
    };
    const handler = () => finish();
    timer = setTimeout(finish, timeoutMs);
    bridge.on(event, handler);
  });
}

function waitOrSkip(ms: number): Promise<void> {
  return new Promise<void>(resolve => {
    const finish = () => {
      clearTimeout(timer);
      window.removeEventListener('keydown', onKey, true);
      window.removeEventListener('pointerdown', finish, true);
      resolve();
    };
    const onKey = (e: KeyboardEvent) => { if (!e.repeat) finish(); };
    const timer = setTimeout(finish, E2E ? Math.min(ms, 12) : ms);
    window.addEventListener('keydown', onKey, true);
    window.addEventListener('pointerdown', finish, true);
  });
}

function emitCommand(c: BridgeCommand): void {
  switch (c.type) {
    case 'playMoveAnimation':  bridge.emit('playMoveAnimation', { attackerSide: c.attackerSide, targetSide: c.targetSide }); break;
    case 'playFaintAnimation': bridge.emit('playFaintAnimation', { side: c.side }); break;
    case 'playDamageShake':    bridge.emit('playDamageShake', { side: c.side }); break;
    case 'leaveField':         bridge.emit('leaveField', { side: c.side, to: c.to }); break;
    case 'returnToField':      bridge.emit('returnToField', { side: c.side }); break;
    case 'playHitSound':       bridge.emit('playHitSound', { isCrit: c.isCrit }); break;
    case 'playStatusSound':    bridge.emit('playStatusSound', undefined); break;
    case 'playStatArrow':      bridge.emit('playStatArrow', { side: c.side, direction: c.direction, count: c.count }); break;
    case 'playLevelUpSound':   bridge.emit('playLevelUpSound', c.jingle); break;
    case 'playMoveLearnedSound': bridge.emit('playMoveLearnedSound', c.jingle); break;
    case 'spawnEnemy':         bridge.emit('spawnEnemy', { enemySpeciesId: c.enemySpeciesId }); break;
    case 'showTrainer':        bridge.emit('showTrainer', { picture: c.picture }); break;
    case 'dismissTrainer':     bridge.emit('dismissTrainer', undefined); break;
    case 'transformSprite':    bridge.emit('transformSprite', { side: c.side, speciesId: c.speciesId }); break;
    case 'resetPlayerSprite':  bridge.emit('resetPlayerSprite', undefined); break;
    case 'swapPlayerCreature': bridge.emit('swapPlayerCreature', { speciesId: c.speciesId }); break;
    case 'evolvePlayerSprite': bridge.emit('evolvePlayerSprite', { toSpeciesId: c.toSpeciesId }); break;
  }
}

type Dispatch = (action: Action) => void;

async function execStep(step: Step, dispatch: Dispatch): Promise<void> {
  switch (step.kind) {
    case 'dispatch':  dispatch(step.action); return;
    case 'emit':      emitCommand(step.command); return;
    case 'wait':      await delay(step.ms); return;
    case 'waitOrSkip': await waitOrSkip(step.ms); return;
    case 'awaitAnim': await waitForBridge(); return;
    // Covers the lazy Phaser load plus the 2.6 s send-out before the first turn's menu unlocks.
    case 'awaitEntry': await waitForBridge('entryComplete', E2E ? 1500 : 6000); return;
    case 'awaitEvolutionScreen': await waitForBridge('evolutionScreenComplete', EVOLUTION_SCREEN_WAIT_MS); return;
  }
}

export interface TimelineRunner {
  enqueue: (steps: Step[]) => void;
  stop: () => void;
}

// Plays steps in order, skipping a failing one; stop() ends it (ARCHITECTURE.md §2.8).
export function createTimelineRunner(
  dispatch: Dispatch,
  exec: (step: Step) => Promise<void> = step => execStep(step, dispatch),
): TimelineRunner {
  const queue: Step[] = [];
  let running = false;
  let stopped = false;

  const drain = async () => {
    running = true;
    dispatch({ type: 'ANIMATING_START' });
    try {
      while (!stopped && queue.length > 0) {
        const step = queue.shift()!;
        try {
          await exec(step);
        } catch (err) {
          console.error('[battle timeline] step failed, continuing:', err);
        }
      }
    } finally {
      running = false;
      if (!stopped) dispatch({ type: 'ANIMATING_DONE' });
    }
  };

  return {
    enqueue: steps => {
      if (stopped || steps.length === 0) return;
      queue.push(...steps);
      if (!running) void drain();
    },
    stop: () => {
      stopped = true;
      queue.length = 0;
    },
  };
}

/** One runner per mount; returns a stable `enqueue`. */
export function useBattleTimeline(dispatch: Dispatch) {
  const runnerRef = useRef<TimelineRunner | null>(null);

  useEffect(() => {
    const runner = createTimelineRunner(dispatch);
    runnerRef.current = runner;
    return () => runner.stop();
  }, [dispatch]);

  return useCallback((steps: Step[]) => runnerRef.current?.enqueue(steps), []);
}
