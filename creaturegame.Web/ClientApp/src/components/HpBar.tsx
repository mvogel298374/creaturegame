import { hpPercent, hpState } from '../utils/hp';

export function HpBar({ hp, maxHp, showNumbers = false }: {
  hp: number; maxHp: number; showNumbers?: boolean;
}) {
  const known = maxHp > 1; // the reducer holds 1 until the real HP is known
  return (
    <div className="hp-row">
      <span className="bar-label">HP</span>
      <div className="bar-track">
        <div className={`bar-fill bar-fill--${hpState(known ? hp : 1, maxHp)}`} style={{ width: `${known ? hpPercent(hp, maxHp) : 100}%` }} />
      </div>
      {showNumbers && known && (
        <span className="hp-numbers">{hp}<span className="hp-sep">/</span>{maxHp}</span>
      )}
    </div>
  );
}
