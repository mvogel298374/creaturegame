import type { BadgeSet, PictureCrop } from '../generations/presentation';
import { bossTitle } from './bossTrainer';
import type { RegionBiome } from './regionMap';

// Design: docs/SPRITE_PRESENTATION.md → "Badges".
export interface BadgeView {
  id: string;
  number: number;
  won: boolean;
  /** The badge's name once won, its Leader's until then. */
  label: string;
  leader: string;
  picture: PictureCrop;
}

export function badgeViews(set: BadgeSet, won: readonly string[]): BadgeView[] {
  return set.slots.map((slot, i) => {
    const isWon = won.includes(slot.id);
    const cell = { src: set.sheet, width: 1, height: set.slots.length * 2, x: 0, y: i * 2 + (isWon ? 1 : 0), size: 1 };
    return {
      id: slot.id,
      number: i + 1,
      won: isWon,
      label: isWon ? slot.name : slot.leader,
      leader: slot.leader,
      picture: isWon ? cell : slot.face ?? cell,
    };
  });
}

export const receivedLine = (set: BadgeSet, badgeId: string, player: string): string =>
  set.received
    .replace('{PLAYER}', () => player)
    .replace('{BADGE}', () => set.slots.find(s => s.id === badgeId)?.name ?? badgeId);

type Place = Pick<RegionBiome, 'name' | 'leaderName'>;

/** What marks a gym on the map; undefined anywhere else. */
export const badgeAt = (place: Place, badges: readonly BadgeView[]): BadgeView | undefined =>
  place.leaderName ? badges.find(b => b.leader === place.leaderName) : undefined;

export const placeTitle = ({ name, leaderName }: Place): string =>
  leaderName ? `${name}, ${bossTitle({ name: leaderName, isLeader: true })}` : name;
