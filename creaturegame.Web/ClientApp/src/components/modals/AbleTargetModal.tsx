import { useState, type ReactNode } from 'react';
import type { MoveTeachCandidate } from '../../battle/timeline';
import { Modal } from './Modal';
import { PartyCard } from './PartyCard';
import './RosterPicker.css';

// The ABLE / NOT ABLE party picker behind the move-teach and stone rewards (FRONTEND_PLAN.md → Dismiss).
export function AbleTargetModal({ label, confirmLabel, title, sub, decline, unable, faintedHint, candidates, onChoose }: {
  label: string;
  confirmLabel: string;
  title: string;
  sub: ReactNode;
  decline: string;
  unable: string;
  faintedHint: string;
  candidates: MoveTeachCandidate[];
  onChoose: (index: number | null) => void;
}) {
  const [confirming, setConfirming] = useState(false);
  const onB = () => setConfirming(!confirming);

  if (confirming) {
    return (
      <Modal label={confirmLabel} dismiss={{ onBKey: onB }} card="lead-modal">
        <p className="lead-title">{decline}?</p>
        <div className="lead-confirm">
          <button className="action-btn action-btn--fight" onClick={() => onChoose(null)}>YES</button>
          <button className="action-btn" onClick={() => setConfirming(false)}>NO</button>
        </div>
      </Modal>
    );
  }

  return (
    <Modal label={label} dismiss={{ onBKey: onB }} card="lead-modal">
      <p className="lead-title">{title}</p>
      <p className="lead-sub">{sub}</p>
      <div className="lead-grid">
        {candidates.map((c, i) => {
          // Unlike SwitchInModal, a fainted member stays selectable: Gen 1 lets a TM or a stone work on it.
          const fainted = c.hp <= 0;
          return (
            <PartyCard
              key={c.id}
              member={{ ...c, isLead: false }}
              onClick={() => onChoose(i)}
              disabled={!c.able}
              note={!c.able ? ' · NOT ABLE' : fainted ? ' · FNT' : undefined}
              title={!c.able ? `${c.name} ${unable}` : fainted ? `${c.name} has fainted — ${faintedHint}` : undefined}
            />
          );
        })}
      </div>
      <button className="btn-ghost action-back" onClick={() => setConfirming(true)}>{decline}</button>
    </Modal>
  );
}
