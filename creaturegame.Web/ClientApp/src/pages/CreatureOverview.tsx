import { useEffect, useState } from 'react';
import { Modal } from '../components/modals/Modal';
import { StatusPageView } from '../components/StatusBlocks';
import { useDamageRanges } from '../hooks/useDamageRanges';
import { friendlyFetchError } from '../utils/fetchError';
import { playCryFile } from '../battle/AudioEngine';
import { defaultOverviewSlot, showOverviewPicker, overviewSlotUrl, enemyOverviewUrl } from '../battle/overviewPicker';
import type { BarComparison } from '../battle/statusScreen';
import type { StatusScreen } from '../generations/presentation';
import type { PlayerOverview } from '../types/PlayerOverview';
import type { PartyMember } from '../hooks/useBattleHub';
import './CreatureOverview.css';

/** CHECK POKEMON, drawn from the generation's page list; docs/GENERATION_PROFILE.md §7.5, item 4. */
export function CreatureOverview({ gameId, party, screen, onBack, enemy = false }: {
  gameId: string | null;
  party: PartyMember[];
  screen: StatusScreen;
  onBack: () => void;
  /** Dev Mode: the current foe instead of a party member. */
  enemy?: boolean;
}) {
  const [slot, setSlot]   = useState(() => defaultOverviewSlot(party));
  const [data, setData]   = useState<PlayerOverview | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [page, setPage]   = useState(0);
  const [versus, setVersus] = useState<BarComparison>('all');
  // Dev Mode; an empty party falls back to the active lead, same as the overview endpoint itself.
  const ranges = useDamageRanges(gameId, enemy ? 'enemy' : 'player', enemy || party.length === 0 ? undefined : slot);

  useEffect(() => {
    if (!gameId) { setError('No active game.'); return; }
    let live = true;
    setData(null);
    setError(null);
    fetch(enemy ? enemyOverviewUrl(gameId) : overviewSlotUrl(gameId, party, slot))
      .then(r => { if (!r.ok) throw new Error(`HTTP ${r.status}`); return r.json(); })
      .then((d: PlayerOverview) => {
        if (!live) return;
        setData(d);
        playCryFile(d.speciesId);
      })
      .catch(e => { if (live) setError(friendlyFetchError(e)); });
    return () => { live = false; };
    // party is left out on purpose: it only shapes the URL when empty, and it changes on every HP tick.
  }, [gameId, slot]);

  return (
    <Modal
      label={enemy ? 'Enemy overview' : 'Check Pokemon'}
      dismiss={{ onEscape: onBack }}
      role="dialog"
      card="overview-panel ui-panel"
      overlay="modal-overlay--overview"
    >
      <div className="overview-nav">
        <button className="ui-btn" onClick={onBack}>← BACK</button>
        {!enemy && showOverviewPicker(party) && (
          <div className="overview-picker">
            {party.map((m, i) => (
              <button
                key={i}
                className={`ui-btn overview-pick ${m.hp <= 0 ? 'overview-pick--fainted' : ''}`}
                aria-pressed={i === slot}
                aria-label={m.name}
                title={m.name}
                onClick={() => setSlot(i)}
              >
                <img src={`/sprites/front/${m.speciesId}.png`} alt="" draggable={false} />
              </button>
            ))}
          </div>
        )}
        <div className="overview-tabs">
          {screen.pages.map((p, i) => (
            <button key={p.label} className="ui-btn overview-tab" aria-pressed={i === page} onClick={() => setPage(i)}>
              {i + 1} {p.label}
            </button>
          ))}
        </div>
      </div>

      {error && <p className="overview-error">{error}</p>}
      {!error && !data && <p className="overview-loading">Loading…</p>}
      {data && (
        <StatusPageView
          page={screen.pages[page]} screen={screen} d={data} ranges={ranges} enemy={enemy}
          versus={versus} onVersus={setVersus}
        />
      )}
    </Modal>
  );
}
