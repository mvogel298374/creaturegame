import { useEffect, useRef, useReducer, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import * as signalR from '@microsoft/signalr';
import { type Payload, useBattleTimeline } from '../battle/timeline';
import { battleReducer, initialState } from './battleReducer';
import { FRESH_INTAKE, intakeEvent } from '../battle/eventIntake';
import { clearActiveGame } from '../utils/activeGame';
import { submitTrackedPromptAnswer } from './answerPrompt';
import { PROMPT_ANSWERS, type PromptRoute } from './promptAnswers';
import type { PromptKey } from './battleReducer';
import type { PcMove } from '../components/modals/pcMove';
import { E2E } from '../testEnv';
import { hydrateGold, hydrateParty } from './hydrate';

// The view-state shape + modal-prompt types live with the reducer now; re-export them so existing
// consumers (BattleScreen) keep importing them from the hook.
export type {
  BattleState,
  LevelUpPanel,
  MoveReplacementPrompt,
  RecoveryPrompt,
  EvolutionPrompt,
  EvolutionScreenView,
  BiomeChoicePrompt,
  RewardChoicePrompt,
  MoveTeachTargetPrompt,
  StoneTargetPrompt,
  ShopPrompt,
  AcquisitionPrompt,
  StoragePrompt,
  SwitchInPrompt,
  MimicChoicePrompt,
  DropToast,
} from './battleReducer';
export type { PartyMember } from '../battle/timeline';

export function useBattleHub(gameId: string | null, initialLevel = 50) {
  const [state, dispatch] = useReducer(battleReducer, { ...initialState, playerLevel: initialLevel });
  const connRef = useRef<signalR.HubConnection | null>(null);
  const nav = useNavigate();

  // Fresh mirror of the reducer state for the event handler (registered once).
  const stateRef = useRef(state);
  stateRef.current = state;
  // The per-event bookkeeping in arrival order (state lags arrival behind the animation queue) — eventIntake.ts.
  const intakeRef = useRef(FRESH_INTAKE);

  // The animation timeline: backend events expand into steps it plays in order.
  const enqueueSteps = useBattleTimeline(dispatch);

  useEffect(() => {
    if (!gameId) return;
    // A new gameId is a new run: its replay trackers, stop, generation and boss inputs start over.
    intakeRef.current = {
      ...intakeRef.current,
      tracker: FRESH_INTAKE.tracker,
      bossArrival: FRESH_INTAKE.bossArrival,
      stop: FRESH_INTAKE.stop,
      generation: FRESH_INTAKE.generation,
    };
    // Guards the connect-failure handler below against React.StrictMode's dev-only double-invoke: it mounts
    // this effect, tears it down, then mounts it again, all before the throwaway first connection's start()
    // has resolved — so that connection's stop()-induced rejection must not fire the resume-failed bounce (it
    // raced the real, second connection that goes on to succeed). Nothing to guard before this diff, since the
    // old handler only logged; only the new nav()-on-failure side effect below needs it.
    let torndown = false;

    const conn = new signalR.HubConnectionBuilder()
      .withUrl(`/hubs/battle?gameId=${gameId}`)
      .withAutomaticReconnect()
      .build();

    // E2E seam: a server-side abort the reconnect answers, finished reconnects, and every event received (R1d-f).
    const seam = E2E
      ? { reconnects: 0, events: [] as string[], drop: () => { conn.invoke('DropConnection').catch(() => {}); } }
      : null;

    conn.on('OnBattleEvent', (eventType: string, payload: Payload) => {
      seam?.events.push(eventType);
      // Server-side run crash (GameSessionManager's catch-all): the session is gone, so leave like a failed resume.
      if (eventType === 'RunFaulted') {
        clearActiveGame();
        nav('/', { state: { notice: 'The run hit an unexpected server error and ended.' } });
        return;
      }
      // Another window took the run: stop quietly, keeping the shared saved game (RECONNECT_RESILIENCE.md R1d-c).
      if (eventType === 'SessionTakenOver') {
        if (torndown) return; // a StrictMode remount's first connection, displaced by its own second
        torndown = true;
        conn.stop();
        dispatch({ type: 'SESSION_TAKEN_OVER' });
        return;
      }
      // A replay of state the client already holds is skipped (a blip, not a refresh) — see replayDedupe.ts.
      const taken = intakeEvent(intakeRef.current, eventType, payload, {
        enemyId: stateRef.current.enemyId,
      });
      if (!taken) return;
      intakeRef.current = taken.intake;
      const { now, steps } = taken.expansion;
      now?.forEach(action => dispatch(action));   // control plane — immediate
      if (steps) enqueueSteps(steps);              // animated — sequenced
      // Every rolled reward now blocks server-side on a pick-one-of-N (RewardChoiceOffered → the choice modal
      // → ChooseReward). There is no auto-ack: the player's pick is what releases the run loop.
    });

    // Gold and party hydrate on connect and reconnect, retrying a failure: RECONNECT_RESILIENCE.md → Hydrate retry.
    const hydrateOpts = { cancelled: () => torndown };
    const rehydrate = () => {
      void hydrateGold(gameId, dispatch, hydrateOpts);
      void hydrateParty(gameId, dispatch, hydrateOpts);
    };

    // Shared by both failure paths below — see each call site for which case it covers. Guarded by `torndown`
    // (see that flag's own comment) so an intentional teardown (QUIT, battle end, unmount, React StrictMode's
    // dev-only double-invoke) never bounces the player who's already left on purpose.
    const bounceForFailedConnection = (err: unknown) => {
      console.error('[SignalR] Connection failed:', err);
      if (torndown) return;
      // BattleHub now rejects the connection outright when the server no longer knows this gameId (expired
      // resume attempt, or any other connect failure) instead of leaving it silently attached to nothing —
      // see GameSessionManager.AttachConnection / ARCHITECTURE.md §2.7. Bounce to Title with a notice rather
      // than leaving the UI stuck on "Connecting…" forever.
      clearActiveGame();
      nav('/', { state: { notice: "Couldn't connect to the run — it may have expired." } });
    };

    conn.onreconnected(rehydrate);
    // A HubException thrown from BattleHub.OnConnectedAsync (the unknown/expired-gameId rejection) closes the
    // connection AFTER the transport handshake completes — so conn.start() below RESOLVES, not rejects, and
    // only onclose ever sees the failure. The .catch() still matters for a failure before any transport
    // connects at all (e.g. the server unreachable); onclose also catches automatic-reconnect finally giving
    // up on a connection that HAD been live. Both funnel through the same guarded bounce — real-world gap
    // found and fixed during this feature's manual verification — ARCHITECTURE.md §2.7.
    conn.onclose(err => bounceForFailedConnection(err));
    conn.start()
      .then(rehydrate)
      .catch(bounceForFailedConnection);
    connRef.current = conn;

    if (seam) {
      conn.onreconnected(() => { seam.reconnects++; });
      (window as unknown as { __cgHub?: typeof seam }).__cgHub = seam;
    }

    return () => {
      torndown = true;
      const w = window as unknown as { __cgHub?: typeof seam };
      if (seam && w.__cgHub === seam) delete w.__cgHub;
      conn.stop();
      connRef.current = null;
    };
  }, [gameId, enqueueSteps]);

  const chooseMove = useCallback((index: number) => {
    dispatch({ type: 'PLAYER_CHOSE' });
    connRef.current?.invoke('ChooseMove', index).catch(err =>
      console.error('[SignalR] ChooseMove failed:', err));
  }, []);

  // Below: the whole-turn choices (switching/items are turn actions too, like chooseMove) dispatch PLAYER_CHOSE
  // immediately (the turn is locked), then invoke the hub method; a lost turn answer needs no restore because the
  // reconnect replay re-sends the cached TurnStarted. Every blocking-modal answer instead goes through
  // `answerPrompt` below (hide at once, restore on a rejected send). The resulting server events drive the log
  // + sprite + panel refresh. Deviations (shop's iterative non-hide, purely-local dismissals) are called out
  // per callback below.

  const chooseSwitch = useCallback((index: number) => {
    dispatch({ type: 'PLAYER_CHOSE' });
    connRef.current?.invoke('ChooseSwitch', index).catch(err =>
      console.error('[SignalR] ChooseSwitch failed:', err));
  }, []);

  // targetMoveSlot: the move slot (0–3) a single-move PP restore refills. targetPartySlot: null for the active creature.
  const useItem = useCallback(
    (itemId: number, targetMoveSlot: number | null, targetPartySlot: number | null = null) => {
      dispatch({ type: 'PLAYER_CHOSE' });
      connRef.current?.invoke('UseItem', itemId, targetMoveSlot, targetPartySlot).catch(err =>
        console.error('[SignalR] UseItem failed:', err));
    },
    [],
  );

  const dismissLevelUp = useCallback(() => dispatch({ type: 'HIDE_LEVEL_UP' }), []);

  // Every blocking-prompt answer below goes through this: hide the modal at once, send, and RESTORE the modal if
  // the send is rejected (the reconnect window) — see answerPrompt.ts. The route (slot, hide, method) is in promptAnswers.ts.
  const answerPrompt = useCallback(
    <K extends PromptKey>({ key, hide, method }: PromptRoute<K>, ...args: unknown[]) =>
      submitTrackedPromptAnswer(intakeRef, {
        key,
        prompt: stateRef.current[key],
        hide,
        method,
        dispatch,
        invoke: () => connRef.current?.invoke(method, ...args),
      }),
    [],
  );

  const forgetMove = useCallback((slot: number | null) => {
    answerPrompt(PROMPT_ANSWERS.forgetMove, slot);
  }, [answerPrompt]);

  const respondEvolution = useCallback((allow: boolean) => {
    answerPrompt(PROMPT_ANSWERS.respondEvolution, allow);
  }, [answerPrompt]);

  const respondRecovery = useCallback((accept: boolean) => {
    answerPrompt(PROMPT_ANSWERS.respondRecovery, accept);
  }, [answerPrompt]);

  const chooseBiome = useCallback((biomeId: string) => {
    answerPrompt(PROMPT_ANSWERS.chooseBiome, biomeId);
  }, [answerPrompt]);

  const chooseReward = useCallback((index: number) => {
    answerPrompt(PROMPT_ANSWERS.chooseReward, index);
  }, [answerPrompt]);

  const respondMoveTeachTarget = useCallback((slot: number | null) => {
    answerPrompt(PROMPT_ANSWERS.respondMoveTeachTarget, slot);
  }, [answerPrompt]);

  const respondStoneTarget = useCallback((slot: number | null) => {
    answerPrompt(PROMPT_ANSWERS.respondStoneTarget, slot);
  }, [answerPrompt]);

  // Deviates from the shape above: the shop is iterative, so the modal stays open (do NOT hide it) across buys.
  const buyShopItem = useCallback((index: number) => {
    connRef.current?.invoke('BuyShopItem', index).catch(err =>
      console.error('[SignalR] BuyShopItem failed:', err));
  }, []);

  const leaveShop = useCallback(() => {
    answerPrompt(PROMPT_ANSWERS.leaveShop);
  }, [answerPrompt]);

  // replaceSlot: the member slot to swap out when accepting with a full party; null otherwise. nickname: the
  // raw text from the acquisition's nickname step (Creature Naming Stage B); null on a decline or a
  // skipped/cancelled step — the server normalizes it, same as the starter path.
  const respondAcquisition = useCallback((
    accept: boolean, replaceSlot: number | null, nickname: string | null = null, sendToPc = false,
  ) => {
    answerPrompt(PROMPT_ANSWERS.respondAcquisition, accept, replaceSlot, nickname, sendToPc);
  }, [answerPrompt]);

  // Like buyShopItem, the modal stays open; the server's StorageChanged updates it.
  const movePokemon = useCallback((move: PcMove) => {
    const conn = connRef.current;
    const sent = move.kind === 'store' ? conn?.invoke('StorePokemon', move.id)
      : move.kind === 'takeOut' ? conn?.invoke('TakeOutPokemon', move.id)
      : conn?.invoke('SwapPokemon', move.storeId, move.takeOutId);
    sent?.catch(err => console.error('[SignalR] PC move failed:', err));
  }, []);

  const closePc = useCallback(() => {
    answerPrompt(PROMPT_ANSWERS.closePc);
  }, [answerPrompt]);

  const chooseLead = useCallback((index: number) => {
    answerPrompt(PROMPT_ANSWERS.chooseLead, index);
  }, [answerPrompt]);

  const respondSwitchIn = useCallback((index: number) => {
    answerPrompt(PROMPT_ANSWERS.respondSwitchIn, index);
  }, [answerPrompt]);

  const respondMimicChoice = useCallback((index: number) => {
    answerPrompt(PROMPT_ANSWERS.respondMimicChoice, index);
  }, [answerPrompt]);

  // Purely local (nothing server-side blocks on it) — the view runs a timer and calls this to auto-dismiss the
  // toast after its on-screen beat.
  const dismissDrop = useCallback(() => dispatch({ type: 'HIDE_DROP' }), []);

  return { state, chooseMove, chooseSwitch, useItem, dismissLevelUp, forgetMove, respondRecovery, respondEvolution, chooseBiome, chooseReward, respondMoveTeachTarget, respondStoneTarget, buyShopItem, leaveShop, respondAcquisition, movePokemon, closePc, chooseLead, respondSwitchIn, respondMimicChoice, dismissDrop };
}
