import type { MoveInfo } from '../types/BattleEvents';

// Whether FIGHT opens the move list rather than Struggling; see FRONTEND_PLAN.md (Out-of-PP FIGHT → Struggle).
export function hasUsableMove(moves: MoveInfo[]): boolean {
  if (moves.length === 0) return true;
  return moves.some(m => m.selectable);
}

export const EMPTY_MOVE_NAME = '---';

export function moveButtonClickable(move: MoveInfo, canChoose: boolean): boolean {
  return canChoose && move.name !== EMPTY_MOVE_NAME && move.selectable;
}
