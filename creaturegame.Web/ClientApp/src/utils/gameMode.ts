// Design: ARCHITECTURE.md §2.14.
export type GameMode = 'Story' | 'Sandbox';

export interface GameModeEntry {
  id: GameMode;
  label: string;
  blurb: string;
  startPath: string;
}

export const GAME_MODES: readonly GameModeEntry[] = [
  { id: 'Story', label: 'STORY', blurb: 'Meet the professor and pick your first POKéMON.', startPath: '/story' },
  { id: 'Sandbox', label: 'SANDBOX', blurb: 'Any POKéMON, any level, any difficulty.', startPath: '/select' },
];

/** A run saved before modes existed is a Sandbox run. */
export function savedGameMode(value: unknown): GameMode {
  return GAME_MODES.find(m => m.id === value)?.id ?? 'Sandbox';
}

export function startPathFor(mode: GameMode): string {
  return GAME_MODES.find(m => m.id === mode)!.startPath;
}

export function labelFor(mode: GameMode): string {
  return GAME_MODES.find(m => m.id === mode)!.label;
}
