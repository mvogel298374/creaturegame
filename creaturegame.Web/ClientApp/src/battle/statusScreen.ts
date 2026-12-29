import type { PlayerOverview } from '../types/PlayerOverview';

// At the level cap the server's bar is full, so nothing is left and the level stays: Gen 1 prints "0 to L100".
export function levelUpGoal(d: Pick<PlayerOverview, 'level' | 'xpThisLevel' | 'xpToNextLevel'>): { left: number; level: number } {
  const left = Math.max(0, d.xpToNextLevel - d.xpThisLevel);
  return { left, level: left === 0 ? d.level : d.level + 1 };
}

export type BarComparison = 'all' | 'species';

export function rankBar(rank: number): { left: number; width: number; below: boolean } {
  return { left: Math.min(rank, 50), width: Math.abs(rank - 50), below: rank < 50 };
}
