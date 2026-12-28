import { describe, expect, it } from 'vitest';
import { buildStartGameRequest } from './startGameRequest';

// docs/TODO.md — Creature Naming, DoR #6: "Vitest coverage for StarterSelection's request body" — the nickname
// threaded into the POST body (present when supplied, omitted on cancel/blank), and the pre-existing seed
// forwarding rule this extraction inherited. Flagged by `pr-review` (2026-09-14) as a cheap fix needing no new
// test infra.
describe('buildStartGameRequest', () => {
  const base = {
    mode: 'Sandbox' as const,
    speciesId: 1,
    level: 50,
    difficulty: 'Normal',
    generation: 'One',
  };
  const request = { ...base, playerName: '' };

  it('includes the nickname when one is supplied', () => {
    const body = buildStartGameRequest({ ...request, nickname: 'Sparky', seedParam: null });
    expect(body.nickname).toBe('Sparky');
  });

  it('omits the nickname key entirely when null (cancelled or left blank)', () => {
    const body = buildStartGameRequest({ ...request, nickname: null, seedParam: null });
    expect(body).not.toHaveProperty('nickname');
  });

  it('includes a typed player name, and omits a blank one', () => {
    const ask = (playerName: string) =>
      buildStartGameRequest({ ...base, nickname: null, seedParam: null, playerName });
    expect(ask('Ash').playerName).toBe('Ash');
    expect(ask('')).not.toHaveProperty('playerName');
    expect(ask('   ')).not.toHaveProperty('playerName');
  });

  it('forwards a finite integer seed from the URL param', () => {
    const body = buildStartGameRequest({ ...request, nickname: null, seedParam: '42' });
    expect(body.seed).toBe(42);
  });

  it.each([null, '', '   ', 'not-a-number', '1.5'])(
    'omits the seed key for an absent/blank/non-integer param (%j)',
    seedParam => {
      const body = buildStartGameRequest({ ...request, nickname: null, seedParam });
      expect(body).not.toHaveProperty('seed');
    },
  );

  it('asks for a forced draft only on the exact URL flag "1"', () => {
    const body = buildStartGameRequest({ ...request, nickname: null, seedParam: null, forceDraftParam: '1' });
    expect(body.forceDraft).toBe(true);
  });

  it.each([undefined, null, '', '0', 'true', '2'])(
    'omits forceDraft for an absent or non-"1" flag (%j)',
    forceDraftParam => {
      const body = buildStartGameRequest({ ...request, nickname: null, seedParam: null, forceDraftParam });
      expect(body).not.toHaveProperty('forceDraft');
    },
  );

  it('asks for a starting Master Ball only on the exact URL flag "1"', () => {
    const ask = (masterBallParam: string | null) =>
      buildStartGameRequest({ ...request, nickname: null, seedParam: null, masterBallParam });
    expect(ask('1').masterBall).toBe(true);
    expect(ask('true')).not.toHaveProperty('masterBall');
    expect(ask(null)).not.toHaveProperty('masterBall');
  });

  it('asks for forced stones only on the exact URL flag "1"', () => {
    const ask = (forceStoneParam: string | null) =>
      buildStartGameRequest({ ...request, nickname: null, seedParam: null, forceStoneParam });
    expect(ask('1').forceStone).toBe(true);
    expect(ask('true')).not.toHaveProperty('forceStone');
    expect(ask(null)).not.toHaveProperty('forceStone');
  });

  it('always carries mode/speciesId/level/difficulty/generation', () => {
    const body = buildStartGameRequest({ ...request, nickname: null, seedParam: null });
    expect(body).toMatchObject(base);
  });
});
