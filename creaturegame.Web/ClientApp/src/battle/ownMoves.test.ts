import { describe, it, expect, vi } from 'vitest';
import { loadOwnMoves } from './ownMoves';
import type { PartyMember } from './timeline';

const member = (name: string, isLead: boolean): PartyMember =>
  ({ id: 1, name, speciesId: 132, level: 50, hp: 100, maxHp: 100, status: 'None', isLead });
const party = [member('BENCH', false), member('DITTO', true)];
const transform = { name: 'transform', type: 'Normal', ppCurrent: 9, ppMax: 10 };

async function load(slot: number, response: Response, cancelled = false) {
  const fetchFn = vi.fn(async (_url: string) => response);
  const onLoaded = vi.fn();
  const onError = vi.fn();
  await loadOwnMoves('g1', party, slot, { onLoaded, onError, cancelled: () => cancelled, fetchFn });
  return { fetchFn, onLoaded, onError };
}

const sheet = () => new Response(JSON.stringify({ moves: [transform] }), { status: 200 });

describe('loading the moves an Ether can refill', () => {
  it.each([
    ['the active member', 1],
    ['a benched member', 0],
  ])('reads them from the sheet of %s', async (_who, slot) => {
    const { fetchFn, onLoaded, onError } = await load(slot, sheet());

    expect(fetchFn).toHaveBeenCalledExactlyOnceWith(`/api/game/g1/player/${slot}`);
    expect(onLoaded).toHaveBeenCalledExactlyOnceWith([transform]);
    expect(onError).not.toHaveBeenCalled();
  });

  it.each([
    ['answer', sheet],
    ['failure', () => new Response(null, { status: 500 })],
  ])('delivers nothing for a late %s once cancelled', async (_what, response) => {
    const { onLoaded, onError } = await load(1, response(), true);

    expect(onLoaded).not.toHaveBeenCalled();
    expect(onError).not.toHaveBeenCalled();
  });

  it('reports a server error', async () => {
    const { onLoaded, onError } = await load(1, new Response(null, { status: 500 }));

    expect(onLoaded).not.toHaveBeenCalled();
    expect(onError).toHaveBeenCalledExactlyOnceWith(expect.stringContaining('HTTP 500'));
  });
});
