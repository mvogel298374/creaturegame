export interface Boss {
  name: string;
  trainerClass: string;
  isLeader: boolean;
}

export const bossTitle = ({ name, isLeader }: Pick<Boss, 'name' | 'isLeader'>): string =>
  `${isLeader ? 'Leader' : 'Trainer'} ${name}`;

export const parseBoss = (payload: Record<string, unknown>): Boss | null => (payload.boss as Boss | null) ?? null;

// What the boss framing derives from, in arrival order: reducer state lags the animation queue (R1d-d).
export interface BossArrival {
  biomeName: string;
  boss: Boss | null;
}

export const NO_BOSS_ARRIVAL: BossArrival = { biomeName: '', boss: null };

export function nextBossArrival(eventType: string, payload: Record<string, unknown>, view: BossArrival): BossArrival {
  switch (eventType) {
    case 'RegionMapRevealed':     return NO_BOSS_ARRIVAL;
    case 'BiomeEntered':          return { biomeName: payload.biomeName as string, boss: null };
    case 'BiomeNodePlanRevealed': return { ...view, boss: parseBoss(payload) };
    default: return view;
  }
}
