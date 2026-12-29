import { parseLandName, parseRegionBiomes } from './regionMap';

// A themed "gate boss" trainer name for a biome's Boss node, so the encounter-map ladder reads
// "Boss / Trainer <Name>" instead of the behind-the-curtain "Region gate".
//
// Pure + deterministic on purpose: the ladder re-renders often, and a live Math.random() would reshuffle
// the name every frame. Seeding off the biome id + its revealed node plan gives a name that is themed by
// the biome, varies run-to-run (the node plan is per-run randomised — see ENCOUNTER_DESIGN.md), yet stays
// fixed for the duration of a single biome visit. Themed by the biome's primary type; unknown/untyped
// biomes fall back to a generic pool.

// An ASSET INVENTORY, not a roster claim (Generation Profile Stage 4a): which types exist in a run comes
// from the server's RunPresentationRevealed roster; this table only says which of them have a themed name
// pool. A rostered type missing here degrades to the GENERIC pool, and presentation.ts's
// missingTypeAssets check reports the gap against the delivered roster.
const NAMES_BY_TYPE: Record<string, string[]> = {
  Normal: ['Tamsin', 'Barrett', 'Dax', 'Rhea', 'Cole', 'Perrin'],
  Fire: ['Scorch', 'Cinder', 'Ember', 'Ignatia', 'Pyra', 'Ashlin'],
  Water: ['Brook', 'Finn', 'Wade', 'Nerissa', 'Coral', 'Tidus'],
  Electric: ['Ampere', 'Volt', 'Elektra', 'Sparx', 'Dynamo', 'Voltaire'],
  Grass: ['Moss', 'Fern', 'Bramble', 'Thorn', 'Willow', 'Verdi'],
  Ice: ['Rime', 'Frost', 'Sleet', 'Icarus', 'Neve', 'Boreal'],
  Fighting: ['Bram', 'Knox', 'Tora', 'Kaito', 'Brawn', 'Ryker'],
  Poison: ['Nox', 'Vesna', 'Venn', 'Toxa', 'Morrow', 'Bane'],
  Ground: ['Sandor', 'Marl', 'Dune', 'Terra', 'Loam', 'Quarrick'],
  Flying: ['Swift', 'Wren', 'Gale', 'Aero', 'Zephyra', 'Cirrus'],
  Psychic: ['Mirren', 'Enigma', 'Mesmer', 'Kismet', 'Oracle', 'Solace'],
  Bug: ['Cricket', 'Aria', 'Weevil', 'Mantid', 'Chryssa', 'Hollis'],
  Rock: ['Slate', 'Garnet', 'Cragg', 'Boulder', 'Sienna', 'Basalt'],
  Ghost: ['Grimm', 'Hesper', 'Fenwick', 'Wraith', 'Lumen', 'Shade'],
  Dragon: ['Drago', 'Tiamat', 'Draken', 'Wyverna', 'Ryu', 'Vesper'],
};

const GENERIC = ['Marsh', 'Quill', 'Sable', 'Vale', 'Rex', 'Nova'];

// Whether a type has a themed boss-name pool — the inventory-membership question presentation.ts's
// roster-coverage check asks. Separate from bossTrainerName so the check doesn't have to infer coverage
// from the generic fallback behaviour.
export function hasBossNamePool(type: string): boolean {
  return type in NAMES_BY_TYPE;
}

// djb2 — a small, stable string hash. Deterministic across runs/machines (no locale/order surprises).
function hashString(s: string): number {
  let h = 5381;
  for (let i = 0; i < s.length; i++) h = ((h << 5) + h + s.charCodeAt(i)) >>> 0;
  return h >>> 0;
}

// The picked first name for a biome's boss. Callers usually render `Trainer ${bossTrainerName(...)}`.
export function bossTrainerName(
  biomeId: string,
  primaryType: string | undefined,
  nodePlan: readonly string[],
): string {
  const pool = (primaryType && NAMES_BY_TYPE[primaryType]) || GENERIC;
  const seed = `${biomeId}|${nodePlan.join(',')}`;
  return pool[hashString(seed) % pool.length];
}

// Whether the next BattleStarted gets the boss framing (RECONNECT_RESILIENCE.md R1d-d for the snapshot case).
export function nextBossNodeActive(eventType: string, payload: Record<string, unknown>, current: boolean): boolean {
  if (eventType === 'RunNodeEntered') return payload.kind === 'BossBattle';
  if (eventType === 'RunMapSnapshot') return payload.currentNodeKind === 'BossBattle';
  return current;
}

export interface BossMap {
  landName: string | null;
  biomes: readonly { id: string; types: string[]; x: number; y: number; leaderName?: string }[];
}

export interface Boss { name: string; isLeader: boolean }

export const bossTitle = ({ name, isLeader }: Boss): string => `${isLeader ? 'Leader' : 'Trainer'} ${name}`;

// No two places of a leg share a name (ENCOUNTER_DESIGN.md §10).
function legBossName({ biomes }: BossMap, biomeId: string): string | undefined {
  const run = biomes.map(b => `${b.id}${b.x},${b.y}`).join('|');
  const taken = new Set<string>();
  for (const { id, types } of biomes) {
    const pool = NAMES_BY_TYPE[types[0]] ?? GENERIC;
    const start = hashString(`${id}|${run}`) % pool.length;
    const name = [...pool.slice(start), ...pool.slice(0, start), ...GENERIC].find(n => !taken.has(n));
    if (id === biomeId) return name;
    if (name) taken.add(name);
  }
  return undefined;
}

export function bossAt(map: BossMap, biomeId: string, nodePlan: readonly string[]): Boss {
  const biome = map.biomes.find(b => b.id === biomeId);
  if (biome?.leaderName) return { name: biome.leaderName, isLeader: true };
  const legName = map.landName ? legBossName(map, biomeId) : undefined;
  return { name: legName ?? bossTrainerName(biomeId, biome?.types[0], nodePlan), isLeader: false };
}

// What the boss framing derives from, in arrival order: reducer state lags the animation queue (R1d-d).
export interface BossArrival {
  map: BossMap;
  biomeId: string;
  biomeName: string;
  nodePlan: string[];
}

export const NO_BOSS_ARRIVAL: BossArrival = { map: { landName: null, biomes: [] }, biomeId: '', biomeName: '', nodePlan: [] };

export function nextBossArrival(eventType: string, payload: Record<string, unknown>, view: BossArrival): BossArrival {
  switch (eventType) {
    case 'RegionMapRevealed':
      return { ...view, map: { landName: parseLandName(payload), biomes: parseRegionBiomes(payload) } };
    case 'BiomeEntered':
      return { ...view, biomeId: payload.biomeId as string, biomeName: payload.biomeName as string, nodePlan: [] };
    case 'BiomeNodePlanRevealed':
      return { ...view, nodePlan: (payload.nodeKinds as string[]) ?? [] };
    default:
      return view;
  }
}

export const arrivalBoss = (view: BossArrival): Boss => bossAt(view.map, view.biomeId, view.nodePlan);
