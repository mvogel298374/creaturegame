import { describe, it, expect, beforeEach } from 'vitest';
import { saveActiveGame, loadActiveGame, clearActiveGame, continueLabel, updateSavedLead } from './activeGame';
import type { PartyMember } from '../battle/timeline';
import type { Species } from '../types/Species';
import { installFakeLocalStorage } from './fakeLocalStorage';

beforeEach(installFakeLocalStorage);

const species: Species = {
  id: 1, name: 'Bulbasaur', type1: 'Grass', type2: 'Poison',
  baseHp: 45, baseAttack: 49, baseDefense: 49, baseSpecial: 65, baseSpeed: 45, baseStatTotal: 253,
};

describe('activeGame', () => {
  it('returns null when nothing is stored', () => {
    expect(loadActiveGame()).toBeNull();
  });

  it('round-trips a saved game, stamping savedAt', () => {
    saveActiveGame({ gameId: 'abc123', species, level: 50, generation: 'One', mode: 'Story' });

    const loaded = loadActiveGame();
    expect(loaded).not.toBeNull();
    expect(loaded).toMatchObject({ gameId: 'abc123', species, level: 50, generation: 'One', mode: 'Story' });
    expect(typeof loaded!.savedAt).toBe('number');
  });

  it('reads a run saved before modes existed as Sandbox', () => {
    localStorage.setItem('creaturegame.activeGame', JSON.stringify({ gameId: 'abc123', species, level: 50, generation: 'One' }));
    expect(loadActiveGame()?.mode).toBe('Sandbox');
  });

  it('clears a saved game', () => {
    saveActiveGame({ gameId: 'abc123', species, level: 50, generation: 'One', mode: 'Story' });
    clearActiveGame();

    expect(loadActiveGame()).toBeNull();
  });

  it('falls back to null on corrupt JSON', () => {
    localStorage.setItem('creaturegame.activeGame', 'not json');
    expect(loadActiveGame()).toBeNull();
  });

  it('falls back to null on a stored value missing a required field', () => {
    localStorage.setItem('creaturegame.activeGame', JSON.stringify({ gameId: 'abc123', level: 50 }));
    expect(loadActiveGame()).toBeNull();
  });
});

describe('the Continue label', () => {
  const KEY = 'creaturegame.activeGame';
  const member = (name: string, level: number, isLead: boolean): PartyMember =>
    ({ speciesId: 1, id: level, name, level, hp: 10, maxHp: 10, status: 'None', isLead });
  const label = () => continueLabel(loadActiveGame()!);

  beforeEach(() => saveActiveGame({ gameId: 'abc123', species, level: 50, generation: 'One', mode: 'Story' }));

  it('shows the starter until a party snapshot arrives', () => {
    updateSavedLead('abc123', []);
    expect(label()).toBe('▶ CONTINUE STORY — BULBASAUR (Lv 50)');
  });

  it('names Sandbox for a Sandbox run, with and without a saved lead', () => {
    saveActiveGame({ gameId: 'abc123', species, level: 50, generation: 'One', mode: 'Sandbox' });
    expect(label()).toBe('▶ CONTINUE SANDBOX — BULBASAUR (Lv 50)');
    updateSavedLead('abc123', [member('Sparky', 33, true)]);
    expect(label()).toBe('▶ CONTINUE SANDBOX — Sparky (Lv 33)');
  });

  it('names Sandbox for a run saved before modes existed', () => {
    localStorage.setItem(KEY, JSON.stringify({ gameId: 'abc123', species, level: 50, generation: 'One' }));
    expect(label()).toBe('▶ CONTINUE SANDBOX — BULBASAUR (Lv 50)');
  });

  it("shows the lead's nickname and level, not party slot 1's", () => {
    updateSavedLead('abc123', [member('IVYSAUR', 51, false), member('Sparky', 33, true)]);
    expect(label()).toBe('▶ CONTINUE STORY — Sparky (Lv 33)');
  });

  it('follows a level-up that keeps the name and an evolution that keeps the level', () => {
    updateSavedLead('abc123', [member('BULBASAUR', 50, true)]);
    updateSavedLead('abc123', [member('BULBASAUR', 51, true)]);
    expect(label()).toBe('▶ CONTINUE STORY — BULBASAUR (Lv 51)');
    updateSavedLead('abc123', [member('IVYSAUR', 51, true)]);
    expect(label()).toBe('▶ CONTINUE STORY — IVYSAUR (Lv 51)');
  });

  it('keeps the fields a refresh falls back to', () => {
    updateSavedLead('abc123', [member('Sparky', 33, true)]);
    expect(loadActiveGame()).toMatchObject({ gameId: 'abc123', species, level: 50, generation: 'One', mode: 'Story' });
  });

  it("leaves another run's entry alone", () => {
    const before = localStorage.getItem(KEY);
    updateSavedLead('other', [member('Sparky', 33, true)]);
    expect(localStorage.getItem(KEY)).toBe(before);
  });

  it('does not bring back a cleared run', () => {
    clearActiveGame();
    updateSavedLead('abc123', [member('Sparky', 33, true)]);
    expect(localStorage.getItem(KEY)).toBeNull();
  });

  it('writes nothing when the lead is unchanged', () => {
    updateSavedLead('abc123', [member('Sparky', 33, true)]);
    let writes = 0;
    localStorage.setItem = () => { writes++; };
    updateSavedLead('abc123', [member('Sparky', 33, true)]);
    expect(writes).toBe(0);
  });

  it.each([null, 'Sparky', {}, { name: 'Sparky' }, { name: '', level: 33 }, { name: 'Sparky', level: '33' }])(
    'falls back to the starter on a malformed saved lead: %j',
    lead => {
      localStorage.setItem(KEY, JSON.stringify({ gameId: 'abc123', species, level: 50, generation: 'One', lead }));
      expect(label()).toBe('▶ CONTINUE SANDBOX — BULBASAUR (Lv 50)');
    },
  );
});
