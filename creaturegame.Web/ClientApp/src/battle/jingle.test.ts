import { describe, expect, it } from 'vitest';
import { presentationFor } from '../generations/presentation';
import { FRESH_INTAKE, intakeEvent } from './eventIntake';
import { jingleMs } from './jingle';

const GEN1 = presentationFor('One').levelUpJingle;
const GAME_BOY_FRAME_MS = 1000 / 59.7275;

describe('jingleMs', () => {
  it('is the longest voice, rests included', () => {
    expect(jingleMs([
      { wave: 'square', notes: [{ ms: 100, hz: 440 }] },
      { wave: 'square', notes: [{ ms: 100, hz: 440 }, { ms: 50 }] },
    ])).toBe(150);
    expect(jingleMs([])).toBe(0);
  });
});

describe("Gen 1's level-up jingle", () => {
  // pokered audio/sfx/level_up.asm: 24 + 24 + 36 + 48 frames on each channel.
  it('runs 132 Game Boy frames on all three voices', () => {
    expect(GEN1).toHaveLength(3);
    for (const voice of GEN1) expect(jingleMs([voice]) / GAME_BOY_FRAME_MS).toBeCloseTo(132, 1);
  });

  it('starts and ends on F and A, with the third voice level with the second', () => {
    const ends = GEN1.map(v => [v.notes[0].hz!, v.notes[v.notes.length - 1].hz!].map(Math.round));
    expect(ends).toEqual([[701, 701], [880, 880], [874, 874]]);
  });

  it('reaches a level-up and a learned move through the run\'s presentation', () => {
    const levelUp = {
      creatureName: 'MEWTWO', newLevel: 12, xpThisLevel: 0, xpToNextLevel: 1, stats: {}, statGains: {}, onBench: false,
    };
    const played = (event: string, payload: Record<string, unknown>) =>
      (intakeEvent(FRESH_INTAKE, event, payload, { enemyId: 0 })?.expansion.steps ?? [])
        .flatMap(s => s.kind === 'emit' ? [s.command] : []);

    expect(played('LeveledUp', levelUp)).toEqual([{ type: 'playLevelUpSound', jingle: GEN1 }]);
    expect(played('MoveLearned', { creatureName: 'MEWTWO', moveName: 'swift' }))
      .toEqual([{ type: 'playMoveLearnedSound', jingle: GEN1 }]);
  });
});
