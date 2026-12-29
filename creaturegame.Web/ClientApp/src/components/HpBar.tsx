import { hpPercent, hpState } from '../utils/hp';

export function HpBar({ hp, maxHp, showNumbers = false }: {
  hp: number; maxHp: number; showNumbers?: boolean;
}) {
  return (
    <div className="hp-row">
      <span className="bar-label">HP</span>
      <div className="bar-track">
        <div className={`bar-fill bar-fill--${hpState(hp, maxHp)}`} style={{ width: `${hpPercent(hp, maxHp)}%` }} />
      </div>
      {showNumbers && (
        <span className="hp-numbers">{hp}<span className="hp-sep">/</span>{maxHp}</span>
      )}
    </div>
  );
}

export function FoeHpBar({ hp, maxHp, devMode }: { hp: number; maxHp: number; devMode: boolean }) {
  const known = maxHp > 1; // the reducer holds 1 until the first turn reports the real HP
  return <HpBar hp={known ? hp : 1} maxHp={known ? maxHp : 1} showNumbers={devMode && known} />;
}
