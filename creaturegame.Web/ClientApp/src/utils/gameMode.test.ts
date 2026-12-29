import { describe, it, expect } from 'vitest';
import { GAME_MODES, savedGameMode } from './gameMode';

describe('game modes', () => {
  it('offers Story first', () => {
    expect(GAME_MODES.map(m => m.id)).toEqual(['Story', 'Sandbox']);
  });

  it('starts each mode on its own page', () => {
    expect(GAME_MODES.map(m => m.startPath)).toEqual(['/story', '/select']);
  });

  it.each([undefined, null, '', 'story', 'Bogus', 0])('reads a saved mode of %j as Sandbox', value => {
    expect(savedGameMode(value)).toBe('Sandbox');
  });

  it('keeps a saved Story run a Story run', () => {
    expect(savedGameMode('Story')).toBe('Story');
  });
});
