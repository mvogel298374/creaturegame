import { describe, it, expect } from 'vitest';
import { EMPTY_MOVE_NAME, hasUsableMove, moveButtonClickable } from './moveMenu';
import type { MoveInfo } from '../types/BattleEvents';

const move = (over: Partial<MoveInfo> = {}): MoveInfo => ({
  name: 'tackle', type: 'Normal', ppCurrent: 10, ppMax: 35, selectable: true, ...over,
});

describe('hasUsableMove — the server decides selectability', () => {
  it('is true while any move is selectable', () => {
    expect(hasUsableMove([move({ selectable: false }), move()])).toBe(true);
  });

  it('is false once no move is selectable — FIGHT then Struggles instead of opening the list', () => {
    expect(hasUsableMove([move({ selectable: false }), move({ selectable: false })])).toBe(false);
  });

  it('follows the flag, not PP or Disable', () => {
    expect(hasUsableMove([move({ ppCurrent: 10, selectable: false })])).toBe(false);
    expect(hasUsableMove([move({ ppCurrent: 0, selectable: true })])).toBe(true);
  });

  it('treats an empty move list as usable, so a pre-TurnStarted render never auto-Struggles', () => {
    expect(hasUsableMove([])).toBe(true);
  });
});

describe('moveButtonClickable', () => {
  it('is clickable for a selectable move while the player can choose', () => {
    expect(moveButtonClickable(move(), true)).toBe(true);
  });

  it('is not clickable for an unselectable move, even with PP left', () => {
    expect(moveButtonClickable(move({ ppCurrent: 10, selectable: false }), true)).toBe(false);
  });

  it('is not clickable while the player cannot choose, or on an empty slot', () => {
    expect(moveButtonClickable(move(), false)).toBe(false);
    expect(moveButtonClickable(move({ name: EMPTY_MOVE_NAME, selectable: true }), true)).toBe(false);
  });
});
