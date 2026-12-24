import type { MoveTeachTargetPrompt } from '../../hooks/useBattleHub';
import { formatMoveName } from '../../utils/format';
import { TypeBadge } from '../TypeBadge';
import { AbleTargetModal } from './AbleTargetModal';

export function MoveTeachTargetModal({ prompt, onChoose }: {
  prompt: MoveTeachTargetPrompt;
  onChoose: (index: number | null) => void;
}) {
  const move = formatMoveName(prompt.moveName);
  return (
    <AbleTargetModal
      label="Teach a move"
      confirmLabel="Confirm skipping the teach"
      title={`Teach ${move}?`}
      sub={
        <>
          <TypeBadge type={prompt.damageType} />
          {' '}
          {prompt.power > 0 ? `PWR ${prompt.power} · ` : ''}ACC {prompt.accuracy} · PP {prompt.pp}
        </>
      }
      decline={`Don't teach ${move}`}
      unable="can't learn this move"
      faintedHint="it can still learn a move"
      candidates={prompt.candidates}
      onChoose={onChoose}
    />
  );
}
