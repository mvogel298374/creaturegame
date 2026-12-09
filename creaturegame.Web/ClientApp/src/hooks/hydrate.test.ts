import { describe, it, expect, vi } from 'vitest';
import { fetchJsonWithRetry, hydrateGold, hydrateParty, HYDRATE_RETRY_DELAYS_MS } from './hydrate';
import type { Action } from '../battle/timeline';

const notFound = () => new Response(null, { status: 404 });
const json = (body: unknown) => new Response(JSON.stringify(body), { status: 200 });

// Answers each call with the next scripted response; the last one repeats.
function scriptedFetch(...answers: Array<() => Response>) {
  let i = 0;
  return vi.fn(async (_url: string) => answers[Math.min(i++, answers.length - 1)]());
}

const instant = (_ms: number) => Promise.resolve();
const pikachu = { id: 1, name: 'PIKACHU', speciesId: 25, level: 50, hp: 100, maxHp: 100, status: null, isLead: true };

describe('connect-time hydrate retry', () => {
  it('a 404 then a 200 fills the party', async () => {
    const dispatch = vi.fn<(a: Action) => void>();
    const fetchFn = scriptedFetch(notFound, () => json([pikachu]));

    await hydrateParty('g1', dispatch, { fetchFn, sleep: instant });

    expect(fetchFn).toHaveBeenCalledTimes(2);
    expect(fetchFn).toHaveBeenCalledWith('/api/game/g1/party');
    expect(dispatch).toHaveBeenCalledWith({ type: 'PARTY_SET', members: [pikachu] });
  });

  it('a 404 then a 200 fills the gold', async () => {
    const dispatch = vi.fn<(a: Action) => void>();
    const fetchFn = scriptedFetch(notFound, () => json({ gold: 750 }));

    await hydrateGold('g1', dispatch, { fetchFn, sleep: instant });

    expect(fetchFn).toHaveBeenCalledWith('/api/game/g1/gold');
    expect(dispatch).toHaveBeenCalledWith({ type: 'SET_GOLD', gold: 750 });
  });

  it('a network error is retried like a 404', async () => {
    const dispatch = vi.fn<(a: Action) => void>();
    const fetchFn = scriptedFetch(() => { throw new TypeError('offline'); }, () => json([pikachu]));

    await hydrateParty('g1', dispatch, { fetchFn, sleep: instant });

    expect(dispatch).toHaveBeenCalledWith({ type: 'PARTY_SET', members: [pikachu] });
  });

  it('gives up after the last attempt, waiting each delay once, and dispatches nothing', async () => {
    const dispatch = vi.fn<(a: Action) => void>();
    const fetchFn = scriptedFetch(notFound);
    const sleep = vi.fn(instant);

    await hydrateParty('g1', dispatch, { fetchFn, sleep });

    expect(fetchFn).toHaveBeenCalledTimes(HYDRATE_RETRY_DELAYS_MS.length + 1);
    expect(sleep.mock.calls.map(c => c[0])).toEqual([...HYDRATE_RETRY_DELAYS_MS]);
    expect(dispatch).not.toHaveBeenCalled();
  });

  it('stops retrying and dispatches nothing once cancelled', async () => {
    const dispatch = vi.fn<(a: Action) => void>();
    let torndown = false;
    const fetchFn = scriptedFetch(() => { torndown = true; return notFound(); }, () => json([pikachu]));

    await hydrateParty('g1', dispatch, { fetchFn, sleep: instant, cancelled: () => torndown });

    expect(fetchFn).toHaveBeenCalledTimes(1);
    expect(dispatch).not.toHaveBeenCalled();
  });

  it('returns the first OK body without waiting', async () => {
    const sleep = vi.fn(instant);

    const body = await fetchJsonWithRetry('/x', { fetchFn: scriptedFetch(() => json({ ok: 1 })), sleep });

    expect(body).toEqual({ ok: 1 });
    expect(sleep).not.toHaveBeenCalled();
  });
});
