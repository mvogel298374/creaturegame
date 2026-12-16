import { Fragment } from 'react';
import type { LevelUpRow } from '../generations/presentation';
import type { LevelUpPanel } from '../hooks/useBattleHub';
import { LevelUpStatPanel } from './LevelUpStatPanel';

const MAX_SEPARATE_BOXES = 3;

export function LevelUpPanels({ panels, rows }: { panels: readonly LevelUpPanel[]; rows: readonly LevelUpRow[] }) {
  if (panels.length === 0) return null;
  if (panels.length > MAX_SEPARATE_BOXES) return <SharedLevelUpPanel panels={panels} rows={rows} />;
  return (
    <div className="levelup-boxes">
      {panels.map((panel, i) => <LevelUpStatPanel key={i} panel={panel} rows={rows} />)}
    </div>
  );
}

function SharedLevelUpPanel({ panels, rows }: { panels: readonly LevelUpPanel[]; rows: readonly LevelUpRow[] }) {
  const summary = panels.map(p => `${p.creatureName} reached level ${p.level}`).join(', ');
  return (
    <div className="levelup-panel" role="status" aria-label={summary}>
      <div className="levelup-title">
        <span className="levelup-head">LEVEL UP!</span>
      </div>
      <table className="levelup-table levelup-table--shared">
        <thead>
          <tr>
            <th colSpan={2} />
            {rows.map(({ stat, label }) => <th key={stat} scope="col" colSpan={2}>{label}</th>)}
          </tr>
        </thead>
        <tbody>
          {panels.map((panel, i) => (
            <tr key={i}>
              <td>{panel.creatureName}</td>
              <td className="levelup-lv">Lv{panel.level}</td>
              {rows.map(({ stat }) => (
                <Fragment key={stat}>
                  <td className="levelup-gain">+{panel.gains[stat]}</td>
                  <td className="levelup-total">{panel.totals[stat]}</td>
                </Fragment>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
