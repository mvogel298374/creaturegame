import { describe, it, expect } from 'vitest';
import { isAnswerPress } from './useEscapeKey';

describe('isAnswerPress', () => {
  it.each(['Enter', 'Escape'])('%s answers a prompt once: a held key does not answer again', key => {
    expect(isAnswerPress({ key, repeat: false })).toBe(true);
    expect(isAnswerPress({ key, repeat: true })).toBe(false);
  });

  it.each(['a', ' ', 'Tab', 'ArrowDown'])('%j is not an answer', key => {
    expect(isAnswerPress({ key, repeat: false })).toBe(false);
  });
});
