import { useNavigate } from 'react-router-dom';
import { dropHeldPress } from '../hooks/heldKey';
import { GAME_MODES } from '../utils/gameMode';
import './NewGame.css';

export function ModeSelect() {
  const nav = useNavigate();
  return (
    <div className="new-game-screen ui-panel" onKeyDown={dropHeldPress}>
      <header className="new-game-header">
        <button className="btn-ghost" onClick={() => nav('/')}>← BACK</button>
        <h1 className="screen-title">NEW GAME</h1>
      </header>
      <main className="mode-list">
        {GAME_MODES.map((mode, i) => (
          <button key={mode.id} className="ui-btn mode-btn" autoFocus={i === 0} onClick={() => nav(mode.startPath)}>
            <span className="mode-btn-label">{mode.label}</span>
            <span className="mode-btn-blurb">{mode.blurb}</span>
          </button>
        ))}
      </main>
    </div>
  );
}
