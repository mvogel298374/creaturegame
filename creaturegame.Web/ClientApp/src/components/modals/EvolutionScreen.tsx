import { useEffect, useState } from 'react';
import type { EvolutionScreenView } from '../../hooks/useBattleHub';
import { playCryFile } from '../../battle/AudioEngine';
import { bridge } from '../../battle/PhaserBridge';
import { evolutionFrames, playEvolutionScreen, type EvolutionFrame } from '../../battle/evolutionScreen';
import { delay } from '../../battle/timeline';
import { Modal } from './Modal';
import './EvolutionScreen.css';

const spriteUrl = (speciesId: number) => `/sprites/front/${speciesId}.png`;

function loadSprite(speciesId: number): Promise<void> {
  const img = new Image();
  img.src = spriteUrl(speciesId);
  return img.decode();
}

// Design: docs/SPRITE_PRESENTATION.md → "The evolution screen".
export function EvolutionScreen({ view }: { view: EvolutionScreenView }) {
  const [frame, setFrame] = useState<EvolutionFrame>({ form: 'from', silhouette: false, ms: 0 });
  const { fromName, toSpeciesName, fromSpeciesId, toSpeciesId } = view;

  useEffect(() => {
    let cancelled = false;
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    void playEvolutionScreen(evolutionFrames(reducedMotion), {
      load: () => Promise.all([loadSprite(fromSpeciesId), loadSprite(toSpeciesId)]),
      show: setFrame,
      cry: () => playCryFile(toSpeciesId),
      done: () => bridge.emit('evolutionScreenComplete', undefined),
      delay,
      cancelled: () => cancelled,
    });
    return () => { cancelled = true; };
  }, [fromSpeciesId, toSpeciesId]);

  const settled = frame.form === 'to' && !frame.silhouette;
  const spriteClass = (form: EvolutionFrame['form']) =>
    `evolution-sprite${frame.form === form ? ' evolution-sprite--shown' : ''}${frame.silhouette ? ' evolution-sprite--silhouette' : ''}`;

  return (
    <Modal label="Evolution screen" dismiss="blocking" role="dialog" card="evolution-screen" overlay="modal-overlay--evolution">
      <div className="evolution-stage">
        <img className={spriteClass('from')} src={spriteUrl(fromSpeciesId)} alt="" draggable={false} />
        <img className={spriteClass('to')} src={spriteUrl(toSpeciesId)} alt="" draggable={false} />
      </div>
      <p className="evolution-text" role="status">
        {settled ? `${fromName} evolved into ${toSpeciesName}!` : `What? ${fromName} is evolving!`}
      </p>
    </Modal>
  );
}
