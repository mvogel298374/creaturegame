import { describe, it, expect } from 'vitest';
import { GAME_MODES, savedGameMode, startPathFor } from './gameMode';

describe('game modes', () => {
  it('offers Story first', () => {
    expect(GAME_MODES.map(m => m.id)).toEqual(['Story', 'Sandbox']);
  });

  it('starts each mode on its own page', () => {
    expect(startPathFor('Story')).toBe('/story');
    expect(startPathFor('Sandbox')).toBe('/select');
  });

  it.each([undefined, null, '', 'story', 'Bogus', 0])('reads a saved mode of %j as Sandbox', value => {
    expect(savedGameMode(value)).toBe('Sandbox');
  });

  it('keeps a saved Story run a Story run', () => {
    expect(savedGameMode('Story')).toBe('Story');
  });
});
