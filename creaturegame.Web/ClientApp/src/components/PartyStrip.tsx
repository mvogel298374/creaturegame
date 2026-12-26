import type { PartyMember } from '../hooks/useBattleHub';
import { hpPercent, hpState } from '../utils/hp';
import { partyChipTag } from '../utils/partyChip';

// Read-only party row over the field; look and labels: docs/GENERATION_PROFILE.md §7.5.
export function PartyStrip({ members }: { members: PartyMember[] }) {
  return (
    <div className="party-strip" role="group" aria-label="Party roster">
      {members.map((m, i) => {
        const tag = partyChipTag(m);
        return (
          <div
            key={i}
            className={`party-chip${m.isLead ? ' party-chip--lead' : ''}${tag === 'FNT' ? ' party-chip--fainted' : ''}`}
            title={`${m.name} · Lv${m.level} · ${m.hp}/${m.maxHp} HP`}
          >
            <img
              className="party-chip-sprite"
              src={`/sprites/front/${m.speciesId}.png`}
              alt={m.name}
              draggable={false}
              onError={e => { (e.currentTarget as HTMLImageElement).style.visibility = 'hidden'; }}
            />
            <span className="party-chip-lvl">Lv{m.level}</span>
            <div className="party-chip-hp">
              <div
                className={`party-chip-hp-fill party-chip-hp-fill--${hpState(m.hp, m.maxHp)}`}
                style={{ width: `${hpPercent(m.hp, m.maxHp)}%` }}
              />
            </div>
            {tag && <span className="party-chip-tag">{tag}</span>}
          </div>
        );
      })}
    </div>
  );
}
