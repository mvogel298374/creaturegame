import type { Action, PartyMember } from '../battle/timeline';

// The run can answer 404 for a moment while it registers; RECONNECT_RESILIENCE.md → Hydrate retry.
export const HYDRATE_RETRY_DELAYS_MS: readonly number[] = [100, 250, 500, 1000, 2000];

export interface HydrateOptions {
  fetchFn?: (url: string) => Promise<Response>;
  delaysMs?: readonly number[];
  sleep?: (ms: number) => Promise<void>;
  cancelled?: () => boolean;
}

export async function fetchJsonWithRetry(url: string, opts: HydrateOptions = {}): Promise<unknown> {
  const {
    fetchFn = (u: string) => fetch(u),
    delaysMs = HYDRATE_RETRY_DELAYS_MS,
    sleep = (ms: number) => new Promise<void>(resolve => setTimeout(resolve, ms)),
    cancelled = () => false,
  } = opts;
  for (let attempt = 0; ; attempt++) {
    if (cancelled()) return null;
    try {
      const response = await fetchFn(url);
      if (response.ok) return await response.json();
    } catch {
      // A network error is retried like a non-OK answer.
    }
    if (attempt >= delaysMs.length || cancelled()) return null;
    await sleep(delaysMs[attempt]);
  }
}

export async function hydrateParty(gameId: string, dispatch: (a: Action) => void, opts: HydrateOptions = {}) {
  const members = await fetchJsonWithRetry(`/api/game/${gameId}/party`, opts);
  if (Array.isArray(members) && !opts.cancelled?.()) dispatch({ type: 'PARTY_SET', members: members as PartyMember[] });
}

export async function hydrateGold(gameId: string, dispatch: (a: Action) => void, opts: HydrateOptions = {}) {
  const body = await fetchJsonWithRetry(`/api/game/${gameId}/gold`, opts);
  const gold = (body as { gold?: unknown } | null)?.gold;
  if (typeof gold === 'number' && !opts.cancelled?.()) dispatch({ type: 'SET_GOLD', gold });
}
