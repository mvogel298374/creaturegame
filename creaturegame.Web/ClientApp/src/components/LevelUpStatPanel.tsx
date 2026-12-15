import type { LevelUpRow } from '../generations/presentation';
import type { LevelUpPanel } from '../hooks/useBattleHub';

export function LevelUpStatPanel({ panel, rows }: { panel: LevelUpPanel; rows: readonly LevelUpRow[] }) {
  return (
    <div className="levelup-panel" role="status" aria-label={`${panel.creatureName} reached level ${panel.level}`}>
      {/* One line in the base look; the spans let a generation skin re-flow it without changing the text. */}
      <div className="levelup-title">
        <span className="levelup-name">{panel.creatureName}</span>
        <span className="levelup-sep"> · </span>
        <span className="levelup-head">LEVEL UP!</span>
        <span className="levelup-sep levelup-sep--tail"> · </span>
        <span className="levelup-lv">Lv {panel.level}</span>
      </div>
      <table className="levelup-table">
        <tbody>
          {rows.map(({ stat, label }) => (
            <tr key={stat}>
              <td className="levelup-stat">{label}</td>
              <td className="levelup-gain">+{panel.gains[stat]}</td>
              <td className="levelup-total">{panel.totals[stat]}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
