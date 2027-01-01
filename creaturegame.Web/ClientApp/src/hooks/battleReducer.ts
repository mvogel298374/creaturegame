// The battle view-state reducer — a PURE (state, action) => state function, extracted from useBattleHub so
// it's unit-testable without React, SignalR, or a DOM (this module has only type imports, no runtime deps).
// The hook owns the effects (the SignalR connection, the timeline driver); this owns the state transitions.
import type { MoveInfo } from '../types/BattleEvents';
import type { Boss } from '../battle/bossTrainer';
import type { Action, StatBlock, LogEntry, BiomeOption, RegionBiome, RegionRoute, RewardOption, ShopOfferItem, PartyMember, AcquisitionOffer, MoveTeachCandidate } from '../battle/timeline';

// The blocking prompts: each parks a server-side await until the player answers, so each can be restored if its
// answer is lost in transit (RESTORE_PROMPT).
export type PromptKey =
  | 'moveReplacement'
  | 'recovery'
  | 'evolution'
  | 'biomeChoice'
  | 'rewardChoice'
  | 'moveTeachTarget'
  | 'stoneTarget'
  | 'shop'
  | 'acquisition'
  | 'storage'
  | 'leadChoice'
  | 'switchIn'
  | 'mimicChoice';

export interface LevelUpPanel {
  creatureName: string;
  level: number;
  gains: StatBlock;
  totals: StatBlock;
}

export interface MoveReplacementPrompt {
  creatureName: string;
  newMoveName: string;
  currentMoves: string[];
}

export interface RecoveryPrompt {
  creatureName: string;
  speciesId: number;
  battlesWon: number;
}

export interface EvolutionPrompt {
  fromName: string;
  toName: string;
  fromSpeciesId: number;
  toSpeciesId: number;
}

export interface EvolutionScreenView {
  fromName: string;
  toSpeciesName: string;
  fromSpeciesId: number;
  toSpeciesId: number;
}

export interface BiomeChoicePrompt {
  options: BiomeOption[];
}

// A reward pick-one-of-N: the earning source (for the modal title) and the options on offer (two rarity-rolled
// items and a gold bag by default). A blocking modal — the run waits server-side until the player picks one.
export interface RewardChoicePrompt {
  source: string;
  options: RewardOption[];
}

// An open Shop node's stock + the player's live balance (updated on each purchase so Buy buttons re-gate on
// affordability). A blocking modal — the run waits server-side until the player leaves. Unlike the reward
// pick-one-of-N, the shop is iterative: it stays open across purchases.
export interface ShopPrompt {
  items: ShopOfferItem[];
  balance: number;
}

// The move-teach target picker (TM/HM — Move-Teach Rewards): the move on offer (display stats) + every current
// party member flagged ABLE/NOT ABLE. A blocking modal — the run waits server-side until the player picks an
// able member or declines (RespondMoveTeachTarget).
export interface MoveTeachTargetPrompt {
  moveName: string;
  power: number;
  accuracy: number;
  damageType: string;
  attackType: string;
  pp: number;
  candidates: MoveTeachCandidate[];
}

// The stone target picker: every party member, flagged ABLE/NOT ABLE for this stone.
export interface StoneTargetPrompt {
  stoneName: string;
  candidates: MoveTeachCandidate[];
}

// An acquisition offer (themed draft / boss catch): the offered creature + the current party (for the swap-out
// picker when full). A blocking modal — the run waits server-side until the player accepts (optionally naming a
// member to swap out) or declines. Aliased to the timeline's wire shape.
export type AcquisitionPrompt = AcquisitionOffer;

// The open PC. A blocking modal that stays open across moves.
export interface StoragePrompt {
  party: PartyMember[];
  stored: PartyMember[];
  partyCapacity: number;
  pcCapacity: number;
}

// A forced faint-switch (Stage 3): the roster to send a replacement in from (fainted members disabled) + the name
// that just fainted (for the title). A blocking, non-dismissable modal — the battle waits server-side until the
// player picks a live member (RespondSwitchIn).
export interface SwitchInPrompt {
  party: PartyMember[];
  faintedName: string;
}

// The player's Mimic (Gen 1): the foe's moves in slot order to copy one from — blocking, with no cancel.
export interface MimicChoicePrompt {
  creatureName: string;
  moves: string[];
}

// A transient loot hover (gold + items) floated over the field, then auto-dismissed by the view. Shows the
// *granted* reward (the option the player picked) after the blocking pick-one-of-N choice resolves — every
// source (a battle-win drop and a Treasure/Mystery node) funnels its RewardGranted through this same hover.
export interface DropToast {
  gold: number;        // gold dropped by this reward (0 if none)
  itemNames: string[]; // display names of any items dropped
}

export interface BattleState {
  phase: 'connecting' | 'waiting' | 'choosing' | 'battling' | 'ended';
  animating: boolean;
  playerName: string;
  // The on-field creatures' identities. HP/status routing keys on these, never on the names above (two creatures
  // can share a display name — ARCHITECTURE.md §2.2). 0 = nobody yet.
  playerId: number;
  // The on-field lead's species (0 until a battle or the party snapshot names the lead) — the canvas mount and the game-over card read it.
  playerSpeciesId: number;
  playerHp: number;
  playerMaxHp: number;
  playerStatus: string;
  playerLevel: number;
  playerXp: number;
  playerXpToNext: number;
  playerXpOwner: number; // whose XP the bar shows; trails playerId from a switch to the next turn
  playerXpResets: number;
  enemyName: string;
  enemyId: number;
  enemyHp: number;
  enemyMaxHp: number;
  enemyStatus: string;
  enemySpeciesId: number;
  enemyLevel: number;
  trainerOnField: boolean;
  trainerLine: string | null;
  moves: MoveInfo[];
  // A failed item use re-prompts the same turn; the bag reopens (Gen 1 BagWasSelected) until a choice or turn end.
  reopenBag: boolean;
  // A Bide or binding lock keeps the menu but not the move list: FIGHT sends at once (server-computed).
  fightContinuesLock: boolean;
  // Whether a voluntary SWITCH is offered this turn (from TurnStarted; server-computed). Drives the SWITCH
  // action button's enabled state. False between turns / when no party.
  canSwitch: boolean;
  beatenBoss: string | null; // the final boss of a won run
  battlesWon: number;
  levelUps: LevelUpPanel[];
  moveReplacement: MoveReplacementPrompt | null;
  recovery: RecoveryPrompt | null;
  evolution: EvolutionPrompt | null;
  evolutionScreen: EvolutionScreenView | null;
  biomeChoice: BiomeChoicePrompt | null;
  rewardChoice: RewardChoicePrompt | null;
  moveTeachTarget: MoveTeachTargetPrompt | null;
  stoneTarget: StoneTargetPrompt | null;
  shop: ShopPrompt | null;
  acquisition: AcquisitionPrompt | null;
  // Between-biome lead choice (Stage 1d): the roster to pick the next biome's lead from (the active one flagged),
  // or null when no choice is open. A blocking modal — the run waits server-side until the player picks.
  leadChoice: PartyMember[] | null;
  storage: StoragePrompt | null;
  // Forced faint-switch (Stage 3): the send-in prompt when the lead faints with a live bench member, or null.
  switchIn: SwitchInPrompt | null;
  mimicChoice: MimicChoicePrompt | null;
  party: PartyMember[];
  dropToast: DropToast | null;
  gold: number;
  log: LogEntry[];
  turnNumber: number;
  // Encounter-map ladder (current biome): its revealed node plan (RunNodeKind names, Boss last) and the pin —
  // the index of the node currently in progress, −1 before the biome's first node starts. An empty plan means
  // the legacy chain / pre-first-biome, and the ladder stays hidden.
  mapBiomeName: string;
  mapNodePlan: string[];
  /** Who waits at the end of the plan. */
  mapBoss: Boss | null;
  mapPin: number;
  // Town Map, one per run or Story leg: the walked path keeps repeats, so consecutive pairs are the hops taken.
  regionWidth: number;
  regionHeight: number;
  regionBiomes: RegionBiome[];
  regionRoutes: RegionRoute[];
  regionLandName: string | null; // null = an island
  routePath: string[];
  currentBiomeId: string;
  badges: string[]; // won this run, oldest first
  // The run's presentation identity (Generation Profile Stage 4a), from the server's RunPresentationRevealed
  // echo on every hub attach: the generation id ('' until the echo arrives — the view falls back to route
  // state, then the default) and the generation's type roster (the authority the per-type asset tables are
  // measured against; [] until known).
  generation: string;
  typeRoster: string[];
  // Another window took this run over; the view blocks everything (RECONNECT_RESILIENCE.md R1d-c).
  sessionTakenOver: boolean;
}

export const initialState: BattleState = {
  phase: 'connecting',
  animating: false,
  playerName: '',
  playerId: 0,
  playerSpeciesId: 0,
  playerHp: 0,
  playerMaxHp: 1,
  playerStatus: 'None',
  playerLevel: 50,
  playerXp: 0,
  playerXpToNext: 100,
  playerXpOwner: 0,
  playerXpResets: 0,
  enemyName: '',
  enemyId: 0,
  enemyHp: 0,
  enemyMaxHp: 1,
  enemyStatus: 'None',
  enemySpeciesId: 0,
  enemyLevel: 0,
  trainerOnField: false,
  trainerLine: null,
  moves: [],
  reopenBag: false,
  fightContinuesLock: false,
  canSwitch: false,
  beatenBoss: null,
  badges: [],
  battlesWon: 0,
  levelUps: [],
  moveReplacement: null,
  recovery: null,
  evolution: null,
  evolutionScreen: null,
  biomeChoice: null,
  rewardChoice: null,
  moveTeachTarget: null,
  stoneTarget: null,
  shop: null,
  acquisition: null,
  leadChoice: null,
  storage: null,
  switchIn: null,
  mimicChoice: null,
  party: [],
  dropToast: null,
  gold: 0,
  log: [],
  turnNumber: 0,
  mapBiomeName: '',
  mapNodePlan: [],
  mapBoss: null,
  mapPin: -1,
  regionWidth: 0,
  regionHeight: 0,
  regionBiomes: [],
  regionRoutes: [],
  regionLandName: null,
  routePath: [],
  currentBiomeId: '',
  generation: '',
  typeRoster: [],
  sessionTakenOver: false,
};

// The battle log keeps only the newest lines; the oldest go first. Ids stay stable, so React keys don't shift.
export const LOG_CAP = 1000;

function appendLog(log: LogEntry[], entry: Omit<LogEntry, 'id'>): LogEntry[] {
  const next = [...log, { id: (log[log.length - 1]?.id ?? 0) + 1, ...entry }];
  return next.length > LOG_CAP ? next.slice(-LOG_CAP) : next;
}

export function battleReducer(state: BattleState, action: Action): BattleState {
  switch (action.type) {
    case 'BATTLE_STARTED':
      // enemyMaxHp 1 = not known yet: HpBar draws a full bar until TurnStarted brings the real HP.
      return {
        ...state,
        phase: 'waiting',
        playerName: action.playerName,
        playerId: action.playerId,
        playerSpeciesId: action.playerSpeciesId,
        enemyName: action.enemyName,
        enemyId: action.enemyId,
        enemySpeciesId: action.enemySpeciesId,
        enemyLevel: action.enemyLevel,
        enemyHp: 1,
        enemyMaxHp: 1,
        enemyStatus: 'None',
        turnNumber: 0, // so turn 1 gets its divider even after a one-turn battle
        trainerOnField: false,
        trainerLine: null,
      };
    case 'TRAINER_ENTERED':
      return { ...state, trainerOnField: true, trainerLine: action.line };
    case 'TRAINER_LEFT':
      return { ...state, trainerOnField: false, trainerLine: action.line };
    case 'TRAINER_LINE_CLOSED':
      return { ...state, trainerLine: null };
    case 'TURN_STARTED':
      return {
        ...state,
        phase: 'choosing',
        animating: false,
        turnNumber: action.turnNumber,
        // A failed item re-prompts the same turn number, which gets no second divider.
        log: action.turnNumber !== state.turnNumber
          ? appendLog(state.log, { message: `Turn ${action.turnNumber}`, divider: true })
          : state.log,
        // Identity is re-asserted every turn from the server's own view of the field, so a client that missed (or
        // replayed a stale) BattleStarted / CreatureSwitchedIn is corrected by the very next turn prompt.
        playerName: action.playerName,
        playerId: action.playerId,
        enemyName: action.enemyName,
        enemyId: action.enemyId,
        playerHp: action.playerHp,
        playerMaxHp: action.playerMaxHp,
        playerStatus: action.playerStatus,
        playerXp: action.playerXpThisLevel,
        playerXpToNext: action.playerXpToNextLevel,
        playerXpOwner: action.playerId,
        enemyHp: action.enemyHp,
        enemyMaxHp: action.enemyMaxHp,
        enemyStatus: action.enemyStatus,
        moves: action.moves,
        canSwitch: action.canSwitch,
        fightContinuesLock: action.fightContinuesLock,
        // Keep the lead's roster card in step with the live HP/status. The party snapshot only refreshes on
        // PartyUpdated (acquisition / send-in / item / recovery), so without this the SWITCH picker shows the
        // active creature at its pre-battle HP — the one number you actually weigh when deciding to pull it out.
        party: state.party.map(m =>
          m.isLead
            ? { ...m, hp: action.playerHp, maxHp: action.playerMaxHp, status: action.playerStatus }
            : m
        ),
      };
    case 'PLAYER_CHOSE':
      return { ...state, phase: 'battling', animating: true, reopenBag: false };
    case 'ITEM_USE_FAILED':
      return { ...state, reopenBag: true };
    case 'TURN_ENDED':
      return { ...state, phase: 'battling', reopenBag: false };
    case 'RUN_ENDED':
      return {
        ...state,
        phase: 'ended',
        battlesWon: action.battlesWon,
        playerLevel: action.finalLevel,
        beatenBoss: action.beatenBoss ?? null,
      };
    case 'LOG':
      return { ...state, log: appendLog(state.log, { message: action.message, tone: action.tone }) };
    case 'UPDATE_HP':
      if (action.id === state.playerId) return { ...state, playerHp: action.hp };
      if (action.id === state.enemyId)  return { ...state, enemyHp: action.hp };
      return state;
    case 'UPDATE_STATUS':
      if (action.id === state.playerId) return { ...state, playerStatus: action.status };
      if (action.id === state.enemyId)  return { ...state, enemyStatus: action.status };
      return state;
    case 'CLEAR_STATUS':
      if (action.id === state.playerId) return { ...state, playerStatus: 'None' };
      if (action.id === state.enemyId)  return { ...state, enemyStatus: 'None' };
      return state;
    case 'LEVELED_UP':
      // Tick the level and reset the bar onto the new level's scale (refilled by a following XP_SET).
      return {
        ...state,
        playerLevel: action.newLevel,
        playerXpToNext: action.xpToNextLevel,
        playerXp: 0,
        playerXpResets: state.playerXpResets + 1,
      };
    case 'SHOW_LEVEL_UP':
      return {
        ...state,
        levelUps: [
          ...state.levelUps,
          { creatureName: action.creatureName, level: action.level, gains: action.gains, totals: action.totals },
        ],
      };
    case 'HIDE_LEVEL_UP':
      return { ...state, levelUps: [] };
    case 'SHOW_MOVE_REPLACEMENT':
      return {
        ...state,
        moveReplacement: { creatureName: action.creatureName, newMoveName: action.newMoveName, currentMoves: action.currentMoves },
      };
    case 'HIDE_MOVE_REPLACEMENT':
      return { ...state, moveReplacement: null };
    case 'SHOW_RECOVERY':
      return {
        ...state,
        recovery: { creatureName: action.creatureName, speciesId: action.speciesId, battlesWon: action.battlesWon },
      };
    case 'HIDE_RECOVERY':
      return { ...state, recovery: null };
    case 'SHOW_EVOLUTION_PROMPT':
      return {
        ...state,
        evolution: {
          fromName: action.fromName,
          toName: action.toName,
          fromSpeciesId: action.fromSpeciesId,
          toSpeciesId: action.toSpeciesId,
        },
      };
    case 'HIDE_EVOLUTION_PROMPT':
      return { ...state, evolution: null };
    case 'SHOW_EVOLUTION_SCREEN':
      return {
        ...state,
        evolutionScreen: {
          fromName: action.fromName,
          toSpeciesName: action.toSpeciesName,
          fromSpeciesId: action.fromSpeciesId,
          toSpeciesId: action.toSpeciesId,
        },
      };
    case 'HIDE_EVOLUTION_SCREEN':
      return { ...state, evolutionScreen: null };
    case 'SHOW_BIOME_CHOICE':
      return { ...state, biomeChoice: { options: action.options } };
    case 'HIDE_BIOME_CHOICE':
      return { ...state, biomeChoice: null };
    case 'SHOW_REWARD_CHOICE':
      return { ...state, rewardChoice: { source: action.source, options: action.options } };
    case 'HIDE_REWARD_CHOICE':
      return { ...state, rewardChoice: null };
    case 'SHOW_MOVE_TEACH_TARGET':
      return {
        ...state,
        moveTeachTarget: {
          moveName: action.moveName,
          power: action.power,
          accuracy: action.accuracy,
          damageType: action.damageType,
          attackType: action.attackType,
          pp: action.pp,
          candidates: action.candidates,
        },
      };
    case 'HIDE_MOVE_TEACH_TARGET':
      return { ...state, moveTeachTarget: null };
    case 'SHOW_STONE_TARGET':
      return { ...state, stoneTarget: { stoneName: action.stoneName, candidates: action.candidates } };
    case 'HIDE_STONE_TARGET':
      return { ...state, stoneTarget: null };
    case 'SHOW_SHOP':
      return { ...state, shop: { items: action.items, balance: action.balance }, gold: action.balance };
    case 'SHOP_PURCHASED':
      // Update the modal's live balance (so Buy buttons re-gate) and the gold HUD in lockstep; the modal stays
      // open for more buys. Guard the modal update in case it already closed (a late echo after Leave).
      return {
        ...state,
        shop: state.shop ? { ...state.shop, balance: action.balance } : null,
        gold: action.balance,
      };
    case 'HIDE_SHOP':
      return { ...state, shop: null };
    case 'SHOW_ACQUISITION':
      return { ...state, acquisition: action.offer };
    case 'HIDE_ACQUISITION':
      return { ...state, acquisition: null };
    case 'PARTY_SET': {
      // Keep the player HUD in step with the lead's row. A lead swap emits LeadChanged followed by this snapshot,
      // and the snapshot is the authority on the new lead's level/HP/status — LEAD_CHANGED below can only read the
      // roster it already had. Guarded on the lead's id matching the current playerId (the same id-keying
      // UPDATE_HP/CLEAR_STATUS use), so this only ever refreshes the creature the HUD is already describing and
      // can never retarget onto a different one — including a same-named twin.
      const lead = action.members.find(m => m.isLead);
      const unknown = state.playerId === 0; // a refresh between fights: no battle has named the player yet
      if (!lead || (!unknown && lead.id !== state.playerId)) return { ...state, party: action.members };
      return {
        ...state,
        party: action.members,
        ...(unknown && { playerId: lead.id, playerName: lead.name, playerSpeciesId: lead.speciesId }),
        playerLevel: lead.level,
        playerHp: lead.hp,
        playerMaxHp: lead.maxHp,
        playerStatus: lead.status,
      };
    }
    case 'LEAD_CHANGED': {
      // The lead was reassigned out of battle, so no CreatureSwitchedIn will announce the new player identity.
      // Retarget the nameplate immediately, filling level/HP/status from the roster we already hold; the
      // PartyUpdated snapshot that follows re-syncs those from the authority. Without this the HUD keeps
      // describing the outgoing creature — after a mutual KO, a corpse at 0 HP — HP/status events for the new
      // lead are dropped, and `Lv` never self-corrects because no later event carries a level.
      const member = state.party.find(m => m.id === action.id);
      return {
        ...state,
        playerId: action.id,
        playerName: action.name,
        playerSpeciesId: action.speciesId,
        playerLevel: member?.level ?? state.playerLevel,
        playerHp: member?.hp ?? state.playerHp,
        playerMaxHp: member?.maxHp ?? state.playerMaxHp,
        playerStatus: member?.status ?? state.playerStatus,
      };
    }
    case 'CREATURE_RENAMED': {
      // An evolution renames the creature in place — nobody enters or leaves the field, so neither SWITCHED_IN nor
      // LEAD_CHANGED fires and the nameplate + "What will X do?" prompt would keep the pre-evolution name until the
      // next BATTLE_STARTED reset it.
      //
      // Guarded on the id, because evolution is party-wide (the engine offers it to every member that levelled):
      // a BENCH member's evolution must not rename the on-field creature — even one that shares its name. The id
      // is stable across the rename, so unlike a name it needs no "compare the from-name" care.
      if (action.id !== state.playerId) return state;
      return { ...state, playerName: action.toName, playerSpeciesId: action.toSpeciesId };
    }
    case 'SHOW_LEAD_CHOICE':
      return { ...state, leadChoice: action.party };
    case 'HIDE_LEAD_CHOICE':
      return { ...state, leadChoice: null };
    case 'SHOW_STORAGE': {
      const { party, stored, partyCapacity, pcCapacity } = action;
      return { ...state, storage: { party, stored, partyCapacity, pcCapacity } };
    }
    case 'STORAGE_CHANGED':
      return state.storage
        ? { ...state, storage: { ...state.storage, party: action.party, stored: action.stored } }
        : state;
    case 'HIDE_STORAGE':
      return { ...state, storage: null };
    case 'SHOW_SWITCH_IN':
      return { ...state, switchIn: { party: action.party, faintedName: action.faintedName } };
    case 'HIDE_SWITCH_IN':
      return { ...state, switchIn: null };
    case 'SHOW_MIMIC_CHOICE':
      return { ...state, mimicChoice: { creatureName: action.creatureName, moves: action.moves } };
    case 'HIDE_MIMIC_CHOICE':
      return { ...state, mimicChoice: null };
    case 'RESTORE_PROMPT': {
      // Only into an empty slot: if a newer prompt of the same kind arrived meanwhile, that one is the live one.
      if (state[action.key]) return state;
      const value = action.key === 'shop' ? { ...action.value, balance: state.gold } : action.value;
      return { ...state, [action.key]: value };
    }
    case 'SWITCHED_IN':
      // Retarget the player nameplate onto the incoming creature (name/level/HP/status). The XP bar + move menu
      // refresh on the next TurnStarted (which carries no level, hence Level rides on the switch-in event).
      return {
        ...state,
        playerId: action.id,
        playerName: action.name,
        playerSpeciesId: action.speciesId,
        playerLevel: action.level,
        playerHp: action.hp,
        playerMaxHp: action.maxHp,
        playerStatus: action.status,
      };
    case 'SET_GOLD':
      return { ...state, gold: action.gold };
    case 'SHOW_DROP':
      return { ...state, dropToast: { gold: action.gold, itemNames: action.itemNames } };
    case 'HIDE_DROP':
      return { ...state, dropToast: null };
    case 'SESSION_TAKEN_OVER':
      return { ...state, sessionTakenOver: true };
    case 'ANIMATING_START':
      return { ...state, animating: true };
    case 'ANIMATING_DONE':
      return { ...state, animating: false };
    case 'XP_GAIN':
      return { ...state, playerXp: Math.min(state.playerXp + action.amount, state.playerXpToNext) };
    case 'XP_SET':
      return { ...state, playerXp: action.value };
    case 'RUN_PRESENTATION':
      // The run's generation + type roster, echoed by the server on every hub attach (Stage 4a).
      return { ...state, generation: action.generation, typeRoster: action.typeRoster };
    case 'REGION_MAP_REVEALED':
      // A new map (run start or the next course): the place, ladder and walked path of the old one go with it.
      return {
        ...state,
        regionWidth: action.width,
        regionHeight: action.height,
        regionBiomes: action.biomes,
        regionRoutes: action.routes,
        regionLandName: action.landName,
        mapBiomeName: initialState.mapBiomeName,
        mapNodePlan: [],
        mapBoss: null,
        mapPin: -1,
        currentBiomeId: initialState.currentBiomeId,
        routePath: [],
      };
    case 'BADGE_WON':
      return state.badges.includes(action.badgeId) ? state : { ...state, badges: [...state.badges, action.badgeId] };
    case 'BADGES_SNAPSHOT':
      return { ...state, badges: action.badges };
    case 'MAP_BIOME_ENTERED':
      // Entered a biome — title the ladder, clear the previous plan until this biome's is revealed, mark it
      // current, and append it to the route path (with repeats, so consecutive pairs are the hops actually walked
      // — the travelled-edge highlight reads them; node-visited membership is the set of the path).
      return {
        ...state,
        mapBiomeName: action.biomeName,
        mapNodePlan: [],
        mapBoss: null,
        mapPin: -1,
        currentBiomeId: action.biomeId,
        routePath: [...state.routePath, action.biomeId],
      };
    case 'MAP_PLAN_REVEALED':
      // The biome's seeded node ladder, drawn ahead of time; pin resets to −1 (no node entered yet).
      return { ...state, mapNodePlan: action.nodeKinds, mapBoss: action.boss, mapPin: -1 };
    case 'MAP_NODE_ENTERED':
      // A node started — advance the pin one step along the ladder.
      return { ...state, mapPin: state.mapPin + 1 };
    case 'MAP_PIN_TO_REST':
      // The Poké Center cap sits one past the plan (NodeLadder appends it).
      return { ...state, mapPin: state.mapNodePlan.length };
    case 'MAP_SNAPSHOT':
      // A reconnect's absolute route state, after the replayed biome and plan (RECONNECT_RESILIENCE.md R1d-d).
      return {
        ...state,
        routePath: action.routePath,
        currentBiomeId: action.routePath.at(-1) ?? state.currentBiomeId,
        mapPin: action.restReached ? state.mapNodePlan.length : action.nodesEntered - 1,
      };
    default:
      return state;
  }
}
