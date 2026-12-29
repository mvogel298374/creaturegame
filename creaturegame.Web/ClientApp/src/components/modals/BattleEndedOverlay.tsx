import { Modal } from './Modal';
import './BattleEndedOverlay.css';

// The run's end screen: lost, or won when a final boss was beaten.
export function BattleEndedOverlay({ creatureName, speciesId, battlesWon, finalLevel, beatenBoss, onPlayAgain, onQuit }: {
  creatureName: string;
  speciesId: number;
  battlesWon: number;
  finalLevel: number;
  beatenBoss: string | null;
  onPlayAgain: () => void;
  onQuit: () => void;
}) {
  return (
    <Modal label={beatenBoss ? 'Run won' : 'Game over'} dismiss="blocking" card="battle-end-modal" overlay="battle-end-overlay">
      <p className="battle-end-title">{beatenBoss ? `YOU BEAT ${beatenBoss.toUpperCase()}!` : 'GAME OVER'}</p>
      <div className="battle-end-sprite-wrap">
        <img
          className={`battle-end-sprite${beatenBoss ? ' battle-end-sprite--won' : ''}`}
          src={`/sprites/front/${speciesId}.png`}
          alt={creatureName}
          draggable={false}
        />
      </div>
      <p className="battle-end-sub">{creatureName} {beatenBoss ? 'won the final battle!' : 'fainted.'}</p>
      <table className="battle-end-stats">
        <tbody>
          <tr>
            <td className="battle-end-stat">BATTLES WON</td>
            <td className="battle-end-value">{battlesWon}</td>
          </tr>
          <tr>
            <td className="battle-end-stat">FINAL LEVEL</td>
            <td className="battle-end-value">Lv{finalLevel}</td>
          </tr>
        </tbody>
      </table>
      <div className="battle-end-buttons">
        <button className="action-btn action-btn--fight" onClick={onPlayAgain}>PLAY AGAIN</button>
        <button className="action-btn" onClick={onQuit}>QUIT</button>
      </div>
    </Modal>
  );
}
