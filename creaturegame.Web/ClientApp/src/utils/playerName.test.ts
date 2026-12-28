import { afterEach, describe, expect, it, vi } from 'vitest';
import { fetchPlayerNaming, shownPlayerName } from './playerName';

const gen1 = { defaultName: 'RED', maxLength: 7 };

describe('shownPlayerName', () => {
  it.each([
    ['ABCDEFG', 'ABCDEFG'],
    ['ABCDEFGH', 'ABCDEFG'],
    ['  Ash ', 'Ash'],
    ['', 'RED'],
    ['   ', 'RED'],
  ])('shows %j as %s in Gen 1', (typed, shown) => {
    expect(shownPlayerName(typed, gen1)).toBe(shown);
  });

  it('takes the length and the default from the generation', () => {
    const alt = { defaultName: 'GOLD', maxLength: 4 };
    expect(shownPlayerName('abcdefgh', alt)).toBe('abcd');
    expect(shownPlayerName('', alt)).toBe('GOLD');
  });
});

describe('fetchPlayerNaming', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('asks the server for the generation, and rejects a refusal', async () => {
    const server = vi.fn(async (_url: string) => Response.json(gen1));
    vi.stubGlobal('fetch', server);
    expect(await fetchPlayerNaming('One')).toEqual(gen1);
    expect(server).toHaveBeenCalledWith('/api/game/player-naming?generation=One');

    vi.stubGlobal('fetch', async () => new Response(null, { status: 500 }));
    await expect(fetchPlayerNaming('One')).rejects.toThrow('HTTP 500');
  });
});
