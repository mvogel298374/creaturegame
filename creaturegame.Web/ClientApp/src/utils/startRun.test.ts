import { afterEach, beforeEach, describe, it, expect, vi } from 'vitest';
import type { Species } from '../types/Species';
import { loadActiveGame } from './activeGame';
import { installFakeLocalStorage } from './fakeLocalStorage';
import { startRun, type RunChoice } from './startRun';

const species: Species = {
  id: 4, name: 'Charmander', type1: 'Fire', type2: null,
  baseHp: 39, baseAttack: 52, baseDefense: 43, baseSpecial: 50, baseSpeed: 65, baseStatTotal: 249,
};
const choice: RunChoice = { mode: 'Story', species, level: 5, difficulty: 'Normal', generation: 'One', nickname: null, playerName: 'Ash' };

const serverAnswers = (response: Response) => {
  const server = vi.fn(async (_url: string, _init: RequestInit) => response);
  vi.stubGlobal('fetch', server);
  return server;
};

beforeEach(installFakeLocalStorage);
afterEach(() => vi.unstubAllGlobals());

describe('startRun', () => {
  it('sends the mode and the seed, then saves and returns the run with its mode', async () => {
    const server = serverAnswers(Response.json({ gameId: 'abc123' }));

    const run = await startRun(choice, '?e2e=1&seed=7');

    expect(JSON.parse(server.mock.calls[0][1].body as string)).toEqual({
      mode: 'Story', speciesId: 4, level: 5, difficulty: 'Normal', generation: 'One', playerName: 'Ash', seed: 7,
    });
    expect(run).toEqual({ gameId: 'abc123', species, level: 5, generation: 'One', mode: 'Story' });
    expect(loadActiveGame()).toMatchObject(run);
    expect(loadActiveGame()).not.toHaveProperty('playerName');
  });

  it('saves nothing when the server refuses the start', async () => {
    serverAnswers(new Response(null, { status: 400 }));

    await expect(startRun(choice, '')).rejects.toThrow('HTTP 400');
    expect(loadActiveGame()).toBeNull();
  });
});
