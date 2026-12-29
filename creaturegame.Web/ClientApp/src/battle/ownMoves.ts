import type { PlayerOverview } from '../types/PlayerOverview';
import { friendlyFetchError } from '../utils/fetchError';
import { overviewSlotUrl } from './overviewPicker';
import type { PartyMember } from './timeline';

export interface OwnMovesRequest {
  onLoaded: (moves: PlayerOverview['moves']) => void;
  onError: (message: string) => void;
  cancelled: () => boolean;
  fetchFn?: (url: string) => Promise<Response>;
}

// An Ether refills these, never the copied moves in the fight menu; docs/GENERATION_SEAMS.md §2.
export async function loadOwnMoves(
  gameId: string,
  party: PartyMember[],
  slot: number,
  { onLoaded, onError, cancelled, fetchFn = (url: string) => fetch(url) }: OwnMovesRequest
): Promise<void> {
  try {
    const response = await fetchFn(overviewSlotUrl(gameId, party, slot));
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    const { moves } = (await response.json()) as PlayerOverview;
    if (!cancelled()) onLoaded(moves);
  } catch (e) {
    if (!cancelled()) onError(friendlyFetchError(e));
  }
}
