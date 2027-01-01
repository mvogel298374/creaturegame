import { describe, it, expect } from 'vitest';
import { battleReducer, initialState, LOG_CAP, type BattleState } from './battleReducer';
import type { Action } from '../battle/timeline';

// A mid-battle state with both sides identified, so the id-routed actions (UPDATE_HP/STATUS/CLEAR_STATUS)
// have a player (id 1) and an enemy (id 2) to resolve against. Names are display text only.
const ready = (over: Partial<BattleState> = {}): BattleState => ({
  ...initialState,
  playerName: 'PIKACHU',
  playerId: 1,
  enemyName: 'RATTATA',
  enemyId: 2,
  playerHp: 100,
  playerMaxHp: 100,
  enemyHp: 80,
  enemyMaxHp: 80,
  ...over,
});

describe('battleReducer — the trainer intro', () => {
  const started: Action = {
    type: 'BATTLE_STARTED', playerName: 'PIKACHU', playerId: 1, playerSpeciesId: 25,
    enemyName: 'ONIX', enemyId: 3, enemySpeciesId: 95, enemyLevel: 14,
  };

  it('hides the foe\'s nameplate only while the trainer is on the field', () => {
    const entered = battleReducer(battleReducer(ready(), started), { type: 'TRAINER_ENTERED', line: 'wants' });
    expect(entered.trainerOnField).toBe(true);
    expect(battleReducer(entered, { type: 'TRAINER_LEFT', line: 'sent out' }).trainerOnField).toBe(false);
    expect(battleReducer(entered, started).trainerOnField).toBe(false);
  });

  it('shows the box from the trainer\'s first line until it is closed or the next fight starts', () => {
    const entered = battleReducer(battleReducer(ready(), started), { type: 'TRAINER_ENTERED', line: 'wants' });
    const left = battleReducer(entered, { type: 'TRAINER_LEFT', line: 'sent out' });
    expect([entered.trainerLine, left.trainerLine]).toEqual(['wants', 'sent out']);
    expect(battleReducer(left, { type: 'TRAINER_LINE_CLOSED' }).trainerLine).toBeNull();
    expect(battleReducer(left, started).trainerLine).toBeNull();
  });
});

describe('battleReducer — id-routed updates', () => {
  it('routes UPDATE_HP to the matching side by creature id', () => {
    const s = ready();
    expect(battleReducer(s, { type: 'UPDATE_HP', id: 1, hp: 42 }).playerHp).toBe(42);
    expect(battleReducer(s, { type: 'UPDATE_HP', id: 2, hp: 7 }).enemyHp).toBe(7);
  });

  it('is a no-op (same reference) when the HP target matches neither side', () => {
    // The endless chain reuses one reducer across encounters; a late event from a *previous* foe (an id
    // that's now neither side) must not bleed onto the current enemy's bar. E2E can't force this race.
    const s = ready();
    const next = battleReducer(s, { type: 'UPDATE_HP', id: 99, hp: 0 });
    expect(next).toBe(s);
  });

  it('routes and clears status by id, and no-ops on an unknown id', () => {
    const s = ready({ playerStatus: 'None', enemyStatus: 'Sleep' });
    expect(battleReducer(s, { type: 'UPDATE_STATUS', id: 1, status: 'Burn' }).playerStatus).toBe('Burn');
    expect(battleReducer(s, { type: 'CLEAR_STATUS', id: 2 }).enemyStatus).toBe('None');
    expect(battleReducer(s, { type: 'UPDATE_STATUS', id: 99, status: 'Burn' })).toBe(s);
  });
});

// Creature Identity (ARCHITECTURE.md §2.2). Two creatures can share a display name — a wild PIDGEY
// against your PIDGEY, or the lead and a benched twin (a drafted duplicate, or two nicknamed alike). The reducer
// used to route by name, so each of these landed on the wrong creature; Stage 0 pinned the twin cases as
// `it.fails`, and Stage 3 (id routing) turned them into ordinary passing tests. Names below are deliberately
// identical everywhere — only the ids differ.
describe('battleReducer — same-named creatures', () => {
  const member = (over: Partial<BattleState['party'][number]>): BattleState['party'][number] => ({
    speciesId: 16,
    id: 4,
    name: 'PIDGEY',
    level: 5,
    hp: 30,
    maxHp: 30,
    status: 'None',
    isLead: false,
    ...over,
  });
  // The lead (id 4) and a benched twin (id 8), both "PIDGEY".
  const twins = (): BattleState =>
    ready({
      playerName: 'PIDGEY',
      playerId: 4,
      playerHp: 10,
      playerMaxHp: 30,
      party: [member({ isLead: true, hp: 10 }), member({ id: 8, hp: 5 })],
    });

  it('a heal on a benched twin does not move the lead\'s HP bar', () => {
    // ItemEffects emits Healed for a bench target (pinned engine-side by
    // ItemActionBattleTests.UsingPotion_OnABenchTwin_…); it carries the twin's id, which is neither side's.
    const s = twins();
    const next = battleReducer(s, { type: 'UPDATE_HP', id: 8, hp: 25 });
    expect(next).toBe(s);
    expect(next.playerHp).toBe(10);
  });

  it('a heal on the lead itself still moves the lead\'s HP bar (the twin fix did not break the real case)', () => {
    expect(battleReducer(twins(), { type: 'UPDATE_HP', id: 4, hp: 25 }).playerHp).toBe(25);
  });

  it('a benched twin evolving does not rename the on-field creature', () => {
    // BattleRunEvent offers evolution to every member that levelled; CREATURE_RENAMED used to be guarded only on
    // the OLD name matching the lead's, which a same-named bench member also satisfied.
    const next = battleReducer(twins(), { type: 'CREATURE_RENAMED', id: 8, toName: 'PIDGEOTTO', toSpeciesId: 17 });
    expect(next.playerName).toBe('PIDGEY');
  });

  it('the on-field creature evolving does rename it, even with a same-named twin on the bench', () => {
    expect(battleReducer(twins(), { type: 'CREATURE_RENAMED', id: 4, toName: 'PIDGEOTTO', toSpeciesId: 17 }).playerName).toBe('PIDGEOTTO');
  });

  it('a wild creature sharing the player\'s name gets its own HP and status, not the player\'s', () => {
    // The original bug: your PIDGEY vs a wild PIDGEY — the enemy's damage and status landed on the player's bar.
    const s = ready({ playerName: 'PIDGEY', playerId: 1, enemyName: 'PIDGEY', enemyId: 2 });
    const hit = battleReducer(s, { type: 'UPDATE_HP', id: 2, hp: 3 });
    expect(hit.enemyHp).toBe(3);
    expect(hit.playerHp).toBe(100);
    const burned = battleReducer(s, { type: 'UPDATE_STATUS', id: 2, status: 'Burn' });
    expect(burned.enemyStatus).toBe('Burn');
    expect(burned.playerStatus).toBe('None');
  });

  it('LEAD_CHANGED retargets onto the twin that was promoted, not the first roster row with that name', () => {
    // Old lead (id 4, HP 10) is row 0; the promoted twin (id 8, HP 5) is row 1. A name lookup finds row 0 and
    // silently keeps the HUD on the outgoing creature.
    const next = battleReducer(twins(), { type: 'LEAD_CHANGED', id: 8, name: 'PIDGEY', speciesId: 16 });
    expect(next.playerId).toBe(8);
    expect(next.playerHp).toBe(5);
  });

  it('PARTY_SET only re-syncs the HUD from the lead row when that row IS the current player (by id)', () => {
    const s = twins();
    // The snapshot's lead is the twin (id 8): same name as the HUD's creature, but not the same creature.
    const members = [member({ hp: 10 }), member({ id: 8, isLead: true, hp: 99 })];
    const next = battleReducer(s, { type: 'PARTY_SET', members });
    expect(next.party).toEqual(members);
    expect(next.playerHp).toBe(10); // not hijacked onto the twin's 99
  });
});
describe('battleReducer — XP bar math', () => {
  it('XP_GAIN adds onto the current fill', () => {
    const s = ready({ playerXp: 10, playerXpToNext: 100 });
    expect(battleReducer(s, { type: 'XP_GAIN', amount: 30 }).playerXp).toBe(40);
  });

  it('XP_GAIN clamps at the current level max (a level-up handles the overflow)', () => {
    const s = ready({ playerXp: 90, playerXpToNext: 100 });
    expect(battleReducer(s, { type: 'XP_GAIN', amount: 50 }).playerXp).toBe(100);
  });

  it('XP_SET sets the absolute fill (used to refill leftover after a level reset)', () => {
    const s = ready({ playerXp: 100, playerXpToNext: 250 });
    expect(battleReducer(s, { type: 'XP_SET', value: 30 }).playerXp).toBe(30);
  });

  it('LEVELED_UP ticks the level, rescales the bar, and zeroes the fill', () => {
    const s = ready({ playerLevel: 12, playerXp: 100, playerXpToNext: 100 });
    const next = battleReducer(s, { type: 'LEVELED_UP', newLevel: 13, xpToNextLevel: 250 });
    expect(next.playerLevel).toBe(13);
    expect(next.playerXpToNext).toBe(250);
    expect(next.playerXp).toBe(0);
  });
});

describe('battleReducer — level-up boxes', () => {
  const pikachu = {
    creatureName: 'PIKACHU',
    level: 13,
    gains: { maxHp: 3, attack: 2, defense: 1, special: 2, speed: 4 },
    totals: { maxHp: 38, attack: 22, defense: 17, special: 21, speed: 32 },
  };
  const mew = {
    creatureName: 'MEW',
    level: 9,
    gains: { maxHp: 4, attack: 3, defense: 3, special: 3, speed: 3 },
    totals: { maxHp: 40, attack: 28, defense: 29, special: 30, speed: 31 },
  };
  const bothUp = () => battleReducer(
    battleReducer(ready(), { type: 'SHOW_LEVEL_UP', ...pikachu }),
    { type: 'SHOW_LEVEL_UP', ...mew },
  );

  it('a second level-up joins the first instead of replacing it', () => {
    expect(bothUp().levelUps).toEqual([pikachu, mew]);
  });

  it('one HIDE_LEVEL_UP clears them all', () => {
    expect(battleReducer(bothUp(), { type: 'HIDE_LEVEL_UP' }).levelUps).toEqual([]);
  });

  it('raising the move-replacement prompt keeps the boxes', () => {
    const prompted = battleReducer(battleReducer(ready(), { type: 'SHOW_LEVEL_UP', ...pikachu }), {
      type: 'SHOW_MOVE_REPLACEMENT',
      creatureName: 'PIKACHU',
      newMoveName: 'thunderbolt',
      currentMoves: ['a', 'b', 'c', 'd'],
    });
    expect(prompted.levelUps).toEqual([pikachu]);
    expect(prompted.moveReplacement?.newMoveName).toBe('thunderbolt');
  });
});

describe('battleReducer — modal gating', () => {
  it('each show/hide pair sets then clears exactly its own slice', () => {
    // The generic loot hover — the single reward popup for every source (battle drop + Treasure/Mystery).
    const drop = battleReducer(ready(), { type: 'SHOW_DROP', gold: 8, itemNames: ['Potion'] });
    expect(drop.dropToast).toEqual({ gold: 8, itemNames: ['Potion'] });
    expect(battleReducer(drop, { type: 'HIDE_DROP' }).dropToast).toBeNull();

    // Biome choice has no E2E coverage (no map spec), so its transitions are only pinned here.
    const opts = [{ id: 'marsh', name: 'Marsh', types: ['Ghost'] }];
    const biome = battleReducer(ready(), { type: 'SHOW_BIOME_CHOICE', options: opts });
    expect(biome.biomeChoice?.options).toEqual(opts);
    expect(battleReducer(biome, { type: 'HIDE_BIOME_CHOICE' }).biomeChoice).toBeNull();

    // Reward choice: the pick-one-of-N modal — set by SHOW_REWARD_CHOICE, cleared when the player picks.
    const rewardOpts = [
      { kind: 'item' as const, itemId: 25, itemName: 'hyper-potion', rarity: 'Rare' as const, gold: 0, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
      { kind: 'gold' as const, itemId: 0, itemName: null, rarity: null, gold: 60, hpRestore: 0, cureStatus: false, restoreLowPp: false, label: null, moveName: null, power: 0, accuracy: 0, damageType: null, attackType: null, pp: 0, speciesId: 0, level: 0 },
    ];
    const reward = battleReducer(ready(), { type: 'SHOW_REWARD_CHOICE', source: 'Battle', options: rewardOpts });
    expect(reward.rewardChoice).toEqual({ source: 'Battle', options: rewardOpts });
    expect(battleReducer(reward, { type: 'HIDE_REWARD_CHOICE' }).rewardChoice).toBeNull();
  });
});

describe('battleReducer — shop', () => {
  const stock = [
    { itemId: 17, itemName: 'potion', price: 8, rarity: 'Common' as const },
    { itemId: 20, itemName: 'elixir', price: 90, rarity: 'Epic' as const },
  ];

  it('SHOW_SHOP opens the modal with stock and seeds the gold HUD from the balance', () => {
    const shop = battleReducer(ready(), { type: 'SHOW_SHOP', items: stock, balance: 142 });
    expect(shop.shop).toEqual({ items: stock, balance: 142 });
    expect(shop.gold).toBe(142); // the HUD tracks the shop balance
  });

  it('SHOP_PURCHASED lowers the modal balance and the gold HUD in lockstep, modal stays open', () => {
    const shop = battleReducer(ready(), { type: 'SHOW_SHOP', items: stock, balance: 142 });
    const bought = battleReducer(shop, { type: 'SHOP_PURCHASED', itemName: 'potion', price: 8, balance: 134 });
    expect(bought.shop).toEqual({ items: stock, balance: 134 }); // still open, balance updated
    expect(bought.gold).toBe(134);
  });

  it('SHOP_PURCHASED after the modal already closed still updates gold but leaves shop null (late echo)', () => {
    const closed = battleReducer(ready({ gold: 100 }), { type: 'HIDE_SHOP' });
    const late = battleReducer(closed, { type: 'SHOP_PURCHASED', itemName: 'potion', price: 8, balance: 92 });
    expect(late.shop).toBeNull();
    expect(late.gold).toBe(92);
  });

  it('HIDE_SHOP clears the modal', () => {
    const shop = battleReducer(ready(), { type: 'SHOW_SHOP', items: stock, balance: 50 });
    expect(battleReducer(shop, { type: 'HIDE_SHOP' }).shop).toBeNull();
  });

  it('RESTORE_PROMPT for the shop uses the live gold, not the balance from the LEAVE click', () => {
    const open = battleReducer(ready(), { type: 'SHOW_SHOP', items: stock, balance: 100 });
    const staleShop = open.shop!;
    const left = battleReducer(open, { type: 'HIDE_SHOP' });
    const lateBuy = battleReducer(left, { type: 'SHOP_PURCHASED', itemName: 'potion', price: 30, balance: 70 });
    const restored = battleReducer(lateBuy, { type: 'RESTORE_PROMPT', key: 'shop', value: staleShop });
    expect(restored.shop).toEqual({ items: stock, balance: 70 });
  });
});

describe('battleReducer — phase transitions', () => {
  it('BATTLE_STARTED resets the enemy nameplate for the incoming foe', () => {
    // The previous foe fainted at 0 HP; the new one must show a full bar during slide-in
    // (enemyHp/enemyMaxHp = 1), not the old empty bar, until the next TURN_STARTED fills real values.
    const s = ready({ enemyHp: 0, enemyStatus: 'Poison' });
    const next = battleReducer(s, {
      type: 'BATTLE_STARTED', playerName: 'PIKACHU', playerId: 5, playerSpeciesId: 25, enemyName: 'PIDGEY', enemyId: 6, enemySpeciesId: 16, enemyLevel: 8,
    });
    expect(next.phase).toBe('waiting');
    expect(next.enemyName).toBe('PIDGEY');
    expect(next.playerId).toBe(5);
    expect(next.playerSpeciesId).toBe(25);
    expect(next.enemyId).toBe(6); // the new foe's identity replaces the previous one's
    expect(next.enemyHp).toBe(1);
    expect(next.enemyMaxHp).toBe(1);
    expect(next.enemyStatus).toBe('None');
  });

  const turnStarted = (turnNumber: number): Action => ({
    type: 'TURN_STARTED', turnNumber,
    playerName: 'PIKACHU', playerId: 1, enemyName: 'RATTATA', enemyId: 2,
    playerHp: 100, playerMaxHp: 100, playerStatus: 'None', playerXpThisLevel: 0, playerXpToNextLevel: 100,
    enemyHp: 80, enemyMaxHp: 80, enemyStatus: 'None', moves: [], canSwitch: true, fightContinuesLock: false,
  });

  describe('the turn divider in the log', () => {
    const battle = (...turns: number[]): Action[] => [{
      type: 'BATTLE_STARTED', playerName: 'PIKACHU', playerId: 1, playerSpeciesId: 25,
      enemyName: 'RATTATA', enemyId: 2, enemySpeciesId: 19, enemyLevel: 8,
    }, ...turns.map(turnStarted)];
    const dividers = (...actions: Action[]) =>
      actions.reduce(battleReducer, initialState).log.filter(l => l.divider).map(l => l.message);

    it('opens every turn, the first included', () => {
      expect(dividers(...battle(1, 2, 3))).toEqual(['Turn 1', 'Turn 2', 'Turn 3']);
    });

    it.each([1, 2])('shows once when a failed item re-prompts turn %i', turn => {
      expect(dividers(...battle(turn, turn))).toEqual([`Turn ${turn}`]);
    });

    it('starts over with the next battle, even after a one-turn win', () => {
      expect(dividers(...battle(1), ...battle(1, 2))).toEqual(['Turn 1', 'Turn 1', 'Turn 2']);
    });

    it('marks the current turn once after a refresh', () => {
      expect(dividers(...battle(5))).toEqual(['Turn 5']);
    });

    it('comes before the messages of its turn', () => {
      const log = [turnStarted(2), { type: 'LOG', message: 'RATTATA used TACKLE!' } as Action]
        .reduce(battleReducer, ready({ turnNumber: 1 })).log;
      expect(log.map(l => l.message)).toEqual(['Turn 2', 'RATTATA used TACKLE!']);
    });
  });

  describe('reopening the bag after a failed item use', () => {
    const failedThenReprompted = () =>
      [{ type: 'PLAYER_CHOSE' } as Action, { type: 'ITEM_USE_FAILED' } as Action, turnStarted(1)]
        .reduce(battleReducer, ready({ phase: 'choosing', turnNumber: 1 }));

    it('the same-turn re-prompt keeps the flag, so the bag is open in the choosing phase', () => {
      const s = failedThenReprompted();
      expect(s.phase).toBe('choosing');
      expect(s.reopenBag).toBe(true);
    });

    it('the next choice clears it', () => {
      expect(battleReducer(failedThenReprompted(), { type: 'PLAYER_CHOSE' }).reopenBag).toBe(false);
    });

    it('a turn that ends first clears it, so rules where a failed use spends the turn reopen the menu', () => {
      const s = [{ type: 'PLAYER_CHOSE' } as Action, { type: 'ITEM_USE_FAILED' } as Action, { type: 'TURN_ENDED' } as Action, turnStarted(2)]
        .reduce(battleReducer, ready({ phase: 'choosing', turnNumber: 1 }));
      expect(s.reopenBag).toBe(false);
    });
  });

  it('TURN_STARTED moves to the choosing phase, stops animating, and carries canSwitch', () => {
    const s = ready({ phase: 'battling', animating: true, canSwitch: false });
    const next = battleReducer(s, {
      type: 'TURN_STARTED', turnNumber: 3,
      playerName: 'PIKACHU', playerId: 1, enemyName: 'RATTATA', enemyId: 2,
      playerHp: 55, playerMaxHp: 100, playerStatus: 'None', playerXpThisLevel: 20, playerXpToNextLevel: 100,
      enemyHp: 33, enemyMaxHp: 80, enemyStatus: 'Paralysis', moves: [], canSwitch: true, fightContinuesLock: false,
    });
    expect(next.phase).toBe('choosing');
    expect(next.animating).toBe(false);
    expect(next.turnNumber).toBe(3);
    expect(next.enemyStatus).toBe('Paralysis');
    expect(next.canSwitch).toBe(true); // the SWITCH button's enabled state rides this
  });

  // The reconnect replay re-sends only the CACHED BattleStarted (which names the run's original lead for this
  // encounter) plus the latest TurnStarted. After a mid-battle switch-in and a page refresh the client therefore
  // first believes the ORIGINAL lead is fighting; the turn prompt that follows must put identity back on the
  // creature that actually is, or its HP/status updates are dropped and its nameplate names the wrong creature.
  it('TURN_STARTED re-asserts who is on the field, correcting a stale BattleStarted replay', () => {
    const afterStaleReplay = battleReducer(ready({ phase: 'connecting' }), {
      type: 'BATTLE_STARTED', playerName: 'CHARMANDER', playerId: 4, playerSpeciesId: 4, enemyName: 'PIDGEY', enemyId: 6,
      enemySpeciesId: 16, enemyLevel: 8,
    });
    expect(afterStaleReplay.playerId).toBe(4); // the replayed BattleStarted names the original lead

    const next = battleReducer(afterStaleReplay, {
      type: 'TURN_STARTED', turnNumber: 5,
      playerName: 'SQUIRTLE', playerId: 9, enemyName: 'PIDGEY', enemyId: 6, // …but SQUIRTLE was switched in
      playerHp: 30, playerMaxHp: 44, playerStatus: 'None', playerXpThisLevel: 0, playerXpToNextLevel: 100,
      enemyHp: 20, enemyMaxHp: 24, enemyStatus: 'None', moves: [], canSwitch: true, fightContinuesLock: false,
    });

    expect(next.playerId).toBe(9);
    expect(next.playerName).toBe('SQUIRTLE');
    // …and from here on the switched-in creature's own updates route to the player's side again.
    expect(battleReducer(next, { type: 'UPDATE_HP', id: 9, hp: 12 }).playerHp).toBe(12);
  });

  it('TURN_STARTED syncs the live HP onto the lead\'s party card, leaving the bench alone', () => {
    // The party snapshot only refreshes on PartyUpdated, so without this the SWITCH picker would show the
    // active creature at its pre-battle HP — the number you weigh when deciding whether to pull it out.
    const s = ready({
      phase: 'battling',
      party: [
        { speciesId: 6, id: 6, name: 'CHARIZARD', level: 30, hp: 90, maxHp: 90, status: 'None', isLead: true },
        { speciesId: 121, id: 121, name: 'STARMIE', level: 6, hp: 23, maxHp: 23, status: 'None', isLead: false },
      ],
    });
    const next = battleReducer(s, {
      type: 'TURN_STARTED', turnNumber: 4,
      playerName: 'CHARIZARD', playerId: 6, enemyName: 'RATTATA', enemyId: 2,
      playerHp: 41, playerMaxHp: 90, playerStatus: 'Poison', playerXpThisLevel: 0, playerXpToNextLevel: 100,
      enemyHp: 50, enemyMaxHp: 50, enemyStatus: 'None', moves: [], canSwitch: true, fightContinuesLock: false,
    });

    expect(next.party[0]).toMatchObject({ name: 'CHARIZARD', hp: 41, status: 'Poison' });
    expect(next.party[1]).toMatchObject({ name: 'STARMIE', hp: 23, status: 'None' }); // bench untouched
  });

  it('PLAYER_CHOSE locks into the battling/animating phase', () => {
    const next = battleReducer(ready({ phase: 'choosing' }), { type: 'PLAYER_CHOSE' });
    expect(next.phase).toBe('battling');
    expect(next.animating).toBe(true);
  });

  it('RUN_ENDED is terminal and carries the run summary', () => {
    const next = battleReducer(ready({ phase: 'battling' }), { type: 'RUN_ENDED', battlesWon: 5, finalLevel: 23 });
    expect(next.phase).toBe('ended');
    expect(next.battlesWon).toBe(5);
    expect(next.playerLevel).toBe(23);
    expect(next.beatenBoss).toBeNull();
  });

  it('RUN_ENDED keeps the boss a won run beat', () => {
    const next = battleReducer(
      ready({ phase: 'battling' }), { type: 'RUN_ENDED', battlesWon: 9, finalLevel: 15, beatenBoss: 'Brock' });
    expect(next.beatenBoss).toBe('Brock');
  });
});

describe('battleReducer — misc', () => {
  it('LOG appends to the log preserving order and tone, with the next id', () => {
    const s = ready({ log: [{ id: 1, message: 'first' }] });
    const next = battleReducer(s, { type: 'LOG', message: 'super!', tone: 'super' });
    expect(next.log).toEqual([{ id: 1, message: 'first' }, { id: 2, message: 'super!', tone: 'super' }]);
  });

  it('LOG keeps only the newest LOG_CAP lines, dropping the oldest first', () => {
    const full = Array.from({ length: LOG_CAP }, (_, i) => ({ id: i + 1, message: `line ${i + 1}` }));
    const next = battleReducer(ready({ log: full }), { type: 'LOG', message: 'newest' });
    expect(next.log).toHaveLength(LOG_CAP);
    expect(next.log[0]).toEqual({ id: 2, message: 'line 2' });
    expect(next.log[LOG_CAP - 1]).toEqual({ id: LOG_CAP + 1, message: 'newest' });
  });

  it('SET_GOLD sets the HUD total', () => {
    expect(battleReducer(ready(), { type: 'SET_GOLD', gold: 250 }).gold).toBe(250);
  });

  it('SESSION_TAKEN_OVER sets the takeover flag and leaves the run state alone', () => {
    const s = ready({ phase: 'choosing' });
    const next = battleReducer(s, { type: 'SESSION_TAKEN_OVER' });
    expect(next.sessionTakenOver).toBe(true);
    expect(next.phase).toBe('choosing');
    expect(initialState.sessionTakenOver).toBe(false);
  });

  it('returns the same state reference for an unknown action', () => {
    const s = ready();
    expect(battleReducer(s, { type: 'NOT_A_REAL_ACTION' } as unknown as Action)).toBe(s);
  });

  it('does not mutate the input state', () => {
    const s = ready({ playerHp: 100 });
    const snapshot = JSON.stringify(s);
    battleReducer(s, { type: 'UPDATE_HP', id: 1, hp: 1 });
    expect(JSON.stringify(s)).toBe(snapshot);
  });
});

describe('battleReducer — encounter-map ladder', () => {
  it('MAP_BIOME_ENTERED titles the ladder, clears the previous plan + pin, and traces the route (in hop order)', () => {
    const s = ready({ mapBiomeName: 'Old', mapNodePlan: ['WildBattle', 'BossBattle'], mapPin: 1, currentBiomeId: 'meadow-trail', routePath: ['meadow-trail'] });
    const next = battleReducer(s, { type: 'MAP_BIOME_ENTERED', biomeId: 'whispering-woods', biomeName: 'Whispering Woods' });
    expect(next.mapBiomeName).toBe('Whispering Woods');
    expect(next.mapNodePlan).toEqual([]);
    expect(next.mapPin).toBe(-1);
    expect(next.currentBiomeId).toBe('whispering-woods');
    expect(next.routePath).toEqual(['meadow-trail', 'whispering-woods']); // hop appended, in order
  });

  it('MAP_BIOME_ENTERED records a re-visit as a real hop (with repeat) so the return edge can light', () => {
    // Going back to a prior biome IS a hop the player walked — the path keeps the repeat so the travelled-edge
    // logic sees the b→a return (node-visited membership de-dups via a Set of the path; the edges need the order).
    const s = ready({ routePath: ['meadow-trail', 'whispering-woods'], currentBiomeId: 'whispering-woods' });
    const next = battleReducer(s, { type: 'MAP_BIOME_ENTERED', biomeId: 'meadow-trail', biomeName: 'Meadow Trail' });
    expect(next.routePath).toEqual(['meadow-trail', 'whispering-woods', 'meadow-trail']);
    expect(next.currentBiomeId).toBe('meadow-trail');
  });

  it('RUN_PRESENTATION stores the echoed generation id and type roster', () => {
    const next = battleReducer(ready(), {
      type: 'RUN_PRESENTATION', generation: 'One', typeRoster: ['Normal', 'Fire', 'Water'],
    });
    expect(next.generation).toBe('One');
    expect(next.typeRoster).toEqual(['Normal', 'Fire', 'Water']);
  });

  it('REGION_MAP_REVEALED stores the grid canvas, biome graph, and route paths for the overlay', () => {
    const biomes = [
      { id: 'a', name: 'Alpha', types: ['Fire'], neighbours: ['b'], x: 1, y: 2 },
      { id: 'b', name: 'Beta', types: ['Water'], neighbours: ['a'], x: 3, y: 4 },
    ];
    const routes = [
      { fromBiomeId: 'a', toBiomeId: 'b', cells: [{ x: 1, y: 2 }, { x: 3, y: 4 }] },
    ];
    const next = battleReducer(
      ready(),
      { type: 'REGION_MAP_REVEALED', width: 8, height: 6, biomes, routes, landName: null },
    );
    expect(next.regionWidth).toBe(8);
    expect(next.regionHeight).toBe(6);
    expect(next.regionBiomes).toEqual(biomes);
    expect(next.regionRoutes).toEqual(routes);
  });

  it('MAP_PLAN_REVEALED sets the node plan and resets the pin to −1 (no node entered yet)', () => {
    const next = battleReducer(ready(), {
      type: 'MAP_PLAN_REVEALED',
      nodeKinds: ['WildBattle', 'Shop', 'BossBattle'], boss: null,
    });
    expect(next.mapNodePlan).toEqual(['WildBattle', 'Shop', 'BossBattle']);
    expect(next.mapPin).toBe(-1);
  });

  it('MAP_NODE_ENTERED advances the pin one step per node (walks the ladder)', () => {
    let s = battleReducer(ready(), { type: 'MAP_PLAN_REVEALED', nodeKinds: ['WildBattle', 'BossBattle'], boss: null });
    s = battleReducer(s, { type: 'MAP_NODE_ENTERED' }); // enter node 0
    expect(s.mapPin).toBe(0);
    s = battleReducer(s, { type: 'MAP_NODE_ENTERED' }); // enter node 1 (Boss)
    expect(s.mapPin).toBe(1);
    s = battleReducer(s, { type: 'MAP_NODE_ENTERED' }); // Poké Center cap (the synthesized Rest, index = length)
    expect(s.mapPin).toBe(2);
  });

  it('MAP_PIN_TO_REST puts the pin on the Rest cap however often it is applied', () => {
    let s = battleReducer(ready(), { type: 'MAP_PLAN_REVEALED', nodeKinds: ['WildBattle', 'BossBattle'], boss: null });
    s = battleReducer(s, { type: 'MAP_PIN_TO_REST' });
    s = battleReducer(s, { type: 'MAP_PIN_TO_REST' }); // a reconnect replays the open recovery prompt
    expect(s.mapPin).toBe(2);
  });

  // A reconnect replays the current biome and plan (which append the biome and reset the pin), then the snapshot.
  it('MAP_SNAPSHOT replaces the replayed route and pin with the absolute ones, idempotently', () => {
    let s = ready({ routePath: ['woods', 'marsh'], currentBiomeId: 'marsh' });
    s = battleReducer(s, { type: 'MAP_BIOME_ENTERED', biomeId: 'marsh', biomeName: 'Marsh' });
    s = battleReducer(s, { type: 'MAP_PLAN_REVEALED', nodeKinds: ['WildBattle', 'WildBattle', 'BossBattle'], boss: null });
    const snapshot = { type: 'MAP_SNAPSHOT' as const, routePath: ['woods', 'marsh'], nodesEntered: 2, restReached: false };

    const once = battleReducer(s, snapshot);
    const twice = battleReducer(once, snapshot);

    expect(once.routePath).toEqual(['woods', 'marsh']);
    expect(once.mapPin).toBe(1);
    expect(once.currentBiomeId).toBe('marsh');
    expect(twice).toEqual(once);
  });

  it('MAP_SNAPSHOT puts the pin on the Rest cap once the biome reached its Poké Center', () => {
    const s = battleReducer(ready(), { type: 'MAP_PLAN_REVEALED', nodeKinds: ['WildBattle', 'BossBattle'], boss: null });
    const next = battleReducer(s, { type: 'MAP_SNAPSHOT', routePath: ['woods'], nodesEntered: 2, restReached: true });
    expect(next.mapPin).toBe(2);
  });
});

describe('battleReducer — party & acquisition (Phase 4 Stage 1c)', () => {
  const member = (over: Partial<import('../battle/timeline').PartyMember> = {}) => ({
    speciesId: 25, id: 1, name: 'PIKACHU', level: 12, hp: 30, maxHp: 34, status: 'None', isLead: true, ...over,
  });

  it('PARTY_SET replaces the roster snapshot', () => {
    const members = [member(), member({ speciesId: 4, id: 4, name: 'CHARMANDER', isLead: false })];
    const next = battleReducer(ready(), { type: 'PARTY_SET', members });
    expect(next.party).toEqual(members);
  });

  // A lead swap is the ONE way "who the player is" changes without anyone taking the field, so no SWITCHED_IN
  // announces it. Without LEAD_CHANGED retargeting the HUD, the nameplate keeps describing the outgoing creature
  // (after a mutual KO, a corpse at 0 HP), name-keyed HP/status events for the new lead are dropped, and the level
  // NEVER self-corrects — no later event carries one.
  it('LEAD_CHANGED retargets the player HUD onto the new lead from the roster it holds', () => {
    const corpse = member({ speciesId: 4, id: 4, name: 'CHARMANDER', level: 9, hp: 0, maxHp: 40 });
    const survivor = member({ speciesId: 25, id: 1, name: 'PIKACHU', level: 12, hp: 30, maxHp: 34, isLead: false });
    const s = ready({
      playerName: 'CHARMANDER', playerId: 4, playerLevel: 9, playerHp: 0, playerMaxHp: 40,
      party: [corpse, survivor],
    });

    const next = battleReducer(s, { type: 'LEAD_CHANGED', id: 1, name: 'PIKACHU', speciesId: 25 });

    expect(next.playerName).toBe('PIKACHU');
    expect(next.playerId).toBe(1);
    expect(next.playerSpeciesId).toBe(25);
    expect(next.playerLevel).toBe(12);
    expect(next.playerHp).toBe(30);
    expect(next.playerMaxHp).toBe(34);
  });

  // The snapshot that follows LeadChanged is the authority — LEAD_CHANGED can only read the roster it already had.
  it('PARTY_SET re-syncs the HUD from the lead row once it names the current player', () => {
    const s = ready({ playerName: 'PIKACHU', playerLevel: 12, playerHp: 30, playerMaxHp: 34 });
    const members = [member({ name: 'PIKACHU', level: 13, hp: 34, maxHp: 40, isLead: true })];

    const next = battleReducer(s, { type: 'PARTY_SET', members });

    expect(next.playerLevel).toBe(13);
    expect(next.playerHp).toBe(34);
    expect(next.playerMaxHp).toBe(40);
  });

  it('PARTY_SET fills the HUD from the lead after a refresh, before any battle has named the player', () => {
    const members = [member({ id: 7, name: 'ROCKY', speciesId: 95, level: 14, hp: 9, maxHp: 40, isLead: true })];

    const next = battleReducer(initialState, { type: 'PARTY_SET', members });

    expect(next).toMatchObject({
      playerId: 7, playerName: 'ROCKY', playerSpeciesId: 95, playerLevel: 14, playerHp: 9, playerMaxHp: 40,
    });
  });

  // …but it must never RETARGET. A snapshot whose lead is someone else (a stale echo, or one arriving before the
  // LeadChanged that promotes them) refreshes the roster only — hijacking the HUD here would show the wrong creature.
  it('PARTY_SET leaves the HUD alone when the lead row is a different creature', () => {
    const s = ready({ playerName: 'PIKACHU', playerLevel: 12, playerHp: 30, playerMaxHp: 34 });
    const members = [member({ id: 4, name: 'CHARMANDER', level: 9, hp: 0, maxHp: 40, isLead: true })];

    const next = battleReducer(s, { type: 'PARTY_SET', members });

    expect(next.party).toEqual(members);
    expect(next.playerName).toBe('PIKACHU');
    expect(next.playerLevel).toBe(12);
    expect(next.playerHp).toBe(30);
  });

  // An evolution renames in place — nobody enters or leaves the field, so neither SWITCHED_IN nor LEAD_CHANGED
  // fires. Without this the nameplate and the "What will X do?" prompt read the pre-evolution name until the next
  // BATTLE_STARTED, i.e. "What will CHARMANDER do?" under a CHARMELEON sprite.
  it('CREATURE_RENAMED renames the player when it is the on-field creature that evolved', () => {
    const s = ready({ playerName: 'CHARMANDER', playerId: 4 });

    const next = battleReducer(s, { type: 'CREATURE_RENAMED', id: 4, toName: 'CHARMELEON', toSpeciesId: 5 });

    expect(next.playerName).toBe('CHARMELEON');
    expect(next.playerSpeciesId).toBe(5);
  });

  // Evolution is party-wide, so this action also arrives for bench members. Renaming the HUD on one of those
  // would put a benched creature's name on the on-field nameplate.
  it('CREATURE_RENAMED leaves the player alone when a bench member evolved', () => {
    const s = ready({ playerName: 'CHARMANDER', playerId: 4, playerSpeciesId: 4 });

    const next = battleReducer(s, { type: 'CREATURE_RENAMED', id: 9, toName: 'GLOOM', toSpeciesId: 44 });

    expect(next.playerName).toBe('CHARMANDER');
    expect(next.playerSpeciesId).toBe(4);
  });

  it('SHOW_ACQUISITION opens the offer; HIDE_ACQUISITION clears it', () => {
    const offer = {
      source: 'ThemedDraft', speciesId: 25, name: 'PIKACHU', level: 12, types: ['Electric'],
      maxHp: 34, partyFull: false, pcFull: false, party: [member()],
    };
    const shown = battleReducer(ready(), { type: 'SHOW_ACQUISITION', offer });
    expect(shown.acquisition).toEqual(offer);
    expect(battleReducer(shown, { type: 'HIDE_ACQUISITION' }).acquisition).toBeNull();
  });
});

describe('battleReducer — between-biome lead choice (Stage 1d)', () => {
  const member = (over: Partial<import('../battle/timeline').PartyMember> = {}) => ({
    speciesId: 6, id: 6, name: 'CHARIZARD', level: 36, hp: 100, maxHp: 120, status: 'None', isLead: true, ...over,
  });

  it('SHOW_LEAD_CHOICE opens the picker with the roster; HIDE_LEAD_CHOICE clears it', () => {
    const party = [member(), member({ speciesId: 9, id: 9, name: 'BLASTOISE', isLead: false })];
    const shown = battleReducer(ready(), { type: 'SHOW_LEAD_CHOICE', party });
    expect(shown.leadChoice).toEqual(party);
    expect(battleReducer(shown, { type: 'HIDE_LEAD_CHOICE' }).leadChoice).toBeNull();
  });
});

describe('battleReducer — forced faint-switch (Stage 3)', () => {
  const member = (over: Partial<import('../battle/timeline').PartyMember> = {}) => ({
    speciesId: 6, id: 6, name: 'CHARIZARD', level: 36, hp: 100, maxHp: 120, status: 'None', isLead: true, ...over,
  });

  it('SHOW_SWITCH_IN opens the picker with the roster + fainted name; HIDE_SWITCH_IN clears it', () => {
    const party = [
      member({ hp: 0 }), // the fainted lead — the modal disables it
      member({ speciesId: 9, id: 9, name: 'BLASTOISE', isLead: false }),
    ];
    const shown = battleReducer(ready(), { type: 'SHOW_SWITCH_IN', party, faintedName: 'CHARIZARD' });
    expect(shown.switchIn).toEqual({ party, faintedName: 'CHARIZARD' });
    expect(battleReducer(shown, { type: 'HIDE_SWITCH_IN' }).switchIn).toBeNull();
  });

  it('SHOW_EVOLUTION_SCREEN opens the screen and touches nothing else; HIDE_EVOLUTION_SCREEN clears it', () => {
    const before = ready();
    const view = { fromName: 'VULPIX', toSpeciesName: 'NINETALES', fromSpeciesId: 37, toSpeciesId: 38 };
    const shown = battleReducer(before, { type: 'SHOW_EVOLUTION_SCREEN', ...view });
    expect(shown).toEqual({ ...before, evolutionScreen: view });
    expect(battleReducer(shown, { type: 'HIDE_EVOLUTION_SCREEN' })).toEqual(before);
  });

  it('SHOW_MIMIC_CHOICE opens the picker with the foe\'s moves; HIDE_MIMIC_CHOICE clears it', () => {
    const shown = battleReducer(ready(), { type: 'SHOW_MIMIC_CHOICE', creatureName: 'DITTO', moves: ['tackle', 'growl'] });
    expect(shown.mimicChoice).toEqual({ creatureName: 'DITTO', moves: ['tackle', 'growl'] });
    expect(battleReducer(shown, { type: 'HIDE_MIMIC_CHOICE' }).mimicChoice).toBeNull();
  });

  it('SWITCHED_IN retargets the player nameplate (name/level/HP/status) onto the incoming creature', () => {
    // The nameplate tracked the fainted lead; the send-in must move it onto the new creature — including its
    // level, which no TurnStarted carries (so a dropped level would freeze the nameplate on the old creature).
    const s = ready({ playerName: 'CHARIZARD', playerId: 6, playerLevel: 36, playerHp: 0, playerMaxHp: 120, playerStatus: 'None' });
    const next = battleReducer(s, { type: 'SWITCHED_IN', id: 9, name: 'BLASTOISE', speciesId: 9, level: 34, hp: 90, maxHp: 110, status: 'Poison' });
    expect(next.playerName).toBe('BLASTOISE');
    expect(next.playerId).toBe(9);
    expect(next.playerSpeciesId).toBe(9);
    expect(next.playerLevel).toBe(34);
    expect(next.playerHp).toBe(90);
    expect(next.playerMaxHp).toBe(110);
    expect(next.playerStatus).toBe('Poison');
  });
});
