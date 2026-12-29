// The browser-saved run behind a refresh and the Title screen's Continue button: ARCHITECTURE.md §2.7.

import type { PartyMember } from '../battle/timeline';
import type { Species } from '../types/Species';
import { labelFor, savedGameMode, type GameMode } from './gameMode';

export type SavedLead = Pick<PartyMember, 'name' | 'level'>;

export interface ActiveGame {
  gameId: string;
  species: Species;
  level: number;
  generation: string;
  mode: GameMode;
  lead?: SavedLead; // absent until the first party snapshot, and in older entries
  savedAt: number; // epoch ms — informational only; the connection attempt itself is the staleness check
}

const STORAGE_KEY = 'creaturegame.activeGame';

export function saveActiveGame(game: Omit<ActiveGame, 'savedAt'>): void {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ ...game, savedAt: Date.now() }));
  } catch {
    // Storage unavailable (private browsing / quota) — resume just won't survive a reload this session.
  }
}

export function loadActiveGame(): ActiveGame | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    if (
      typeof parsed !== 'object' || parsed === null
      || typeof parsed.gameId !== 'string' || !parsed.gameId
      || typeof parsed.species !== 'object' || parsed.species === null
      || typeof parsed.level !== 'number'
      || typeof parsed.generation !== 'string'
    ) return null;
    return {
      ...parsed,
      mode: savedGameMode(parsed.mode),
      lead: isSavedLead(parsed.lead) ? parsed.lead : undefined,
    } as ActiveGame;
  } catch {
    return null;
  }
}

function isSavedLead(value: unknown): value is SavedLead {
  const lead = value as Partial<SavedLead> | null | undefined;
  return typeof lead?.name === 'string' && lead.name !== '' && typeof lead.level === 'number';
}

export function updateSavedLead(gameId: string, party: readonly PartyMember[]): void {
  const lead = party.find(m => m.isLead);
  const game = loadActiveGame();
  if (!lead || game?.gameId !== gameId) return;
  if (game.lead?.name === lead.name && game.lead.level === lead.level) return;
  saveActiveGame({ ...game, lead: { name: lead.name, level: lead.level } });
}

export function continueLabel({ mode, lead, species, level }: ActiveGame): string {
  const shown = lead ?? { name: species.name.toUpperCase(), level };
  return `▶ CONTINUE ${labelFor(mode)} — ${shown.name} (Lv ${shown.level})`;
}

export function clearActiveGame(): void {
  try {
    localStorage.removeItem(STORAGE_KEY);
  } catch {
    // Nothing to do — worst case a stale entry lingers until the next failed resume clears it.
  }
}
