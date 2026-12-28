import { describe, it, expect, vi } from 'vitest';
import { dropHeldPress } from './heldKey';

const dropped = (key: string, repeat: boolean) => {
  const preventDefault = vi.fn();
  dropHeldPress({ key, repeat, preventDefault });
  return preventDefault.mock.calls.length > 0;
};

describe('dropHeldPress', () => {
  it.each(['Enter', ' '])('drops the repeats of a held %j, not its first press', key => {
    expect(dropped(key, true)).toBe(true);
    expect(dropped(key, false)).toBe(false);
  });

  it('leaves other held keys alone', () => {
    expect(dropped('Tab', true)).toBe(false);
  });
});
