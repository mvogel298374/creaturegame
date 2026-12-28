import { useEffect, useRef, useState, type KeyboardEvent as ReactKeyboardEvent, type MouseEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { NicknameModal } from '../components/modals/NicknameModal';
import { DEFAULT_GENERATION, presentationFor } from '../generations/presentation';
import { dropHeldPress } from '../hooks/heldKey';
import { isEscapePress } from '../hooks/useEscapeKey';
import type { Species } from '../types/Species';
import { friendlyFetchError } from '../utils/fetchError';
import { createInFlightGuard } from '../utils/inFlight';
import { fetchPlayerNaming, shownPlayerName, type PlayerNaming } from '../utils/playerName';
import { startRun } from '../utils/startRun';
import { STORY_START, advance, answer, giveName, pressB, skipTalk, spoken, type StoryStep } from './storySteps';
import './NewGame.css';

interface Starters {
  level: number;
  species: Species[];
}

export function StoryIntro() {
  const nav = useNavigate();
  const generation = DEFAULT_GENERATION;
  const script = presentationFor(generation).professor;
  const [starters, setStarters] = useState<Starters | null>(null);
  const [step, setStep] = useState<StoryStep>(STORY_START);
  const [playerNaming, setPlayerNaming] = useState<PlayerNaming | null>(null);
  const [playerName, setPlayerName] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [startGuard] = useState(createInFlightGuard);
  const screenRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    fetch(`/api/species/starters?generation=${generation}`)
      .then(r => { if (!r.ok) throw new Error(`HTTP ${r.status}`); return r.json(); })
      .then(setStarters)
      .catch(e => setError(friendlyFetchError(e)));
    fetchPlayerNaming(generation).then(setPlayerNaming).catch(e => setError(friendlyFetchError(e)));
  }, [generation]);

  useEffect(() => {
    screenRef.current?.querySelector<HTMLElement>('[data-step-focus]')?.focus();
  }, [step, starters]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (isEscapePress(e)) setStep(s => pressB(s, script)); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [script]);

  const picked = 'speciesId' in step ? starters?.species.find(s => s.id === step.speciesId) : undefined;
  const pokemon = picked?.name.toUpperCase() ?? '';
  const player = playerNaming ? shownPlayerName(playerName, playerNaming) : '';
  const { speaker, text } = spoken(step, script, player, pokemon);
  const canAdvance = step.at === 'talk' || step.at === 'given';

  const pick = (species: Species) => {
    setError(null);
    setStep({ at: 'ask', speciesId: species.id });
  };

  const begin = (nickname: string | null) => startGuard(async () => {
    if (!picked || !starters) return;
    try {
      const run = await startRun(
        {
          mode: 'Story', species: picked, level: starters.level, difficulty: 'Normal', generation, nickname, playerName,
        },
        window.location.search,
      );
      nav('/battle', { state: run });
    } catch (e) {
      setStep({ at: 'balls' });
      setError(friendlyFetchError(e));
    }
  });

  const submitName = () => { if (playerNaming) setStep(s => giveName(s, script)); };
  const submitOnEnter = (e: ReactKeyboardEvent) => {
    if (e.key !== 'Enter') return;
    e.preventDefault(); // the same press would click ▼, which has focus next
    if (!e.repeat) submitName();
  };

  const only = (act: () => void) => (e: MouseEvent) => { e.stopPropagation(); act(); };

  return (
    <div
      ref={screenRef}
      className="new-game-screen story-screen ui-panel"
      onClick={() => setStep(s => advance(s, script))}
      onKeyDown={step.at === 'name' || step.at === 'askName' ? undefined : dropHeldPress}
    >
      <header className="new-game-header">
        <button className="btn-ghost" onClick={only(() => nav('/new'))}>← BACK</button>
        <h1 className="screen-title">STORY</h1>
        {step.at === 'talk' && (
          <button className="btn-ghost story-skip" onClick={only(() => setStep(s => skipTalk(s, script)))}>SKIP →</button>
        )}
      </header>

      <main className="story-main">
        <div className="story-stage" tabIndex={-1} data-step-focus={step.at === 'balls' ? '' : undefined}>
          {step.at === 'balls' && starters?.species.map((s, i) => (
            <button
              key={s.id}
              className="ui-btn story-ball"
              aria-label={`Poké Ball ${i + 1}`}
              onClick={only(() => pick(s))}
            >
              <PokeBall />
            </button>
          ))}
          {step.at === 'balls' && !starters && !error && <p className="text-muted">Loading…</p>}
          {picked && <img className="story-sprite" src={`/sprites/front/${picked.id}.png`} alt={pokemon} />}
        </div>

        {error && <p className="story-error" role="alert">{error}</p>}

        <div className="story-box ui-boxed">
          <p className="story-speaker">{speaker}</p>
          <p className="story-text" aria-live="polite">{text}</p>
          <div className="story-controls">
            {canAdvance && <button className="story-next" data-step-focus="" aria-label="Next">▼</button>}
            {step.at === 'askName' && (
              <>
                <input
                  className="ui-input story-name"
                  data-step-focus=""
                  aria-label="Your name"
                  value={playerName}
                  onChange={e => setPlayerName(e.target.value)}
                  onKeyDown={submitOnEnter}
                  placeholder={playerNaming?.defaultName}
                  maxLength={playerNaming?.maxLength}
                />
                <button className="ui-btn" disabled={!playerNaming} onClick={only(submitName)}>OK</button>
              </>
            )}
            {step.at === 'ask' && (
              <>
                <button className="ui-btn" data-step-focus="" onClick={only(() => setStep(s => answer(s, true)))}>YES</button>
                <button className="ui-btn" onClick={only(() => setStep(s => answer(s, false)))}>NO</button>
              </>
            )}
          </div>
        </div>
      </main>

      {step.at === 'name' && <NicknameModal speciesName={pokemon} onDone={begin} />}
    </div>
  );
}

function PokeBall() {
  return (
    <svg viewBox="0 0 32 32" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2.5">
      <path d="M3 16a13 13 0 0 1 26 0z" fill="currentColor" />
      <circle cx="16" cy="16" r="13" />
      <path d="M3 16h26" />
      <circle className="story-ball-button" cx="16" cy="16" r="4.5" />
    </svg>
  );
}
