import { useState } from 'react';
import type { PartyMember, StoragePrompt } from '../../hooks/useBattleHub';
import { Modal } from './Modal';
import { PartyCard } from './PartyCard';
import { pcChoice, type PcMove } from './pcMove';
import './RosterPicker.css';
import './StorageModal.css';

// The PC at a Poké Center (ENCOUNTER_DESIGN.md §4): it stays open across moves, like the shop.
export function StorageModal({ prompt, name, onMove, onDone }: {
  prompt: StoragePrompt;
  name: string;
  onMove: (move: PcMove) => void;
  onDone: () => void;
}) {
  const [partyId, setPartyId] = useState<number | null>(null);
  const [storedId, setStoredId] = useState<number | null>(null);
  const { label, hint, move } = pcChoice(prompt, partyId, storedId);

  const cards = (members: PartyMember[], picked: number | null, pick: (id: number | null) => void) =>
    members.map(m => {
      const fainted = m.hp <= 0;
      return (
        <PartyCard
          key={m.id}
          member={m}
          onClick={() => pick(picked === m.id ? null : m.id)}
          modifier={picked === m.id ? 'lead-card--picked' : undefined}
          note={fainted ? ' · FNT' : m.isLead ? ' · LEAD' : undefined}
          picked={picked === m.id}
        />
      );
    });

  return (
    <Modal label={name} dismiss={{ onBKey: onDone }} card="lead-modal storage-modal">
      <p className="lead-title">{name}</p>
      <p className="lead-sub">{hint}</p>
      <div className="storage-lists">
        <section aria-label="Party">
          <p className="storage-heading">PARTY {prompt.party.length}/{prompt.partyCapacity}</p>
          <div className="lead-grid">{cards(prompt.party, partyId, setPartyId)}</div>
        </section>
        <section aria-label="Stored">
          <p className="storage-heading">STORED {prompt.stored.length}/{prompt.pcCapacity}</p>
          <div className="lead-grid">{cards(prompt.stored, storedId, setStoredId)}</div>
        </section>
      </div>
      <div className="storage-buttons">
        <button
          className="action-btn action-btn--fight"
          disabled={!move}
          onClick={() => {
            if (!move) return;
            setPartyId(null);
            setStoredId(null);
            onMove(move);
          }}
        >{label}</button>
        <button className="action-btn" onClick={onDone}>DONE</button>
      </div>
    </Modal>
  );
}
