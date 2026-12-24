import type { StoneTargetPrompt } from '../../hooks/useBattleHub';
import { formatItemName } from '../../battle/bag';
import { AbleTargetModal } from './AbleTargetModal';

export function StoneTargetModal({ prompt, onChoose }: {
  prompt: StoneTargetPrompt;
  onChoose: (index: number | null) => void;
}) {
  const stone = formatItemName(prompt.stoneName);
  return (
    <AbleTargetModal
      label="Use a stone"
      confirmLabel="Confirm skipping the stone"
      title={`Use the ${stone}?`}
      sub="It evolves at once."
      decline={`Don't use the ${stone}`}
      unable="can't use this stone"
      faintedHint="evolving revives it"
      candidates={prompt.candidates}
      onChoose={onChoose}
    />
  );
}
