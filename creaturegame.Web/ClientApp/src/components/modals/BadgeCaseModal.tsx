import type { BadgeView } from '../../battle/badges';
import { BadgeIcon } from '../BadgeIcon';
import { Modal } from './Modal';

export function BadgeCaseModal({ badges, onClose }: { badges: readonly BadgeView[]; onClose: () => void }) {
  return (
    <Modal label="Badges" role="dialog" dismiss={{ onEscape: onClose }} card="badge-case">
      <p className="badge-case-title">BADGES</p>
      <ol className="badge-case-slots">
        {badges.map(b => (
          <li
            key={b.id}
            className={`badge-slot${b.won ? ' badge-slot--won' : ''}`}
            aria-label={`${b.number}: ${b.won ? b.label : `Leader ${b.label}, badge not won`}`}
          >
            <span className="badge-slot-number" aria-hidden="true">{b.number}</span>
            <BadgeIcon badge={b} />
            <span className="badge-slot-name" aria-hidden="true">{b.label}</span>
          </li>
        ))}
      </ol>
      <button className="btn badge-case-close" onClick={onClose}>CLOSE</button>
    </Modal>
  );
}
