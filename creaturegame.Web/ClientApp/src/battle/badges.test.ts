import { describe, it, expect } from 'vitest';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { BadgeIcon } from '../components/BadgeIcon';
import { presentationFor } from '../generations/presentation';
import { battleReducer, initialState } from '../hooks/battleReducer';
import { badgeAt, badgeViews, placeTitle, type BadgeView } from './badges';
import { FRESH_INTAKE, intakeEvent } from './eventIntake';
import { jingleMs } from './jingle';
import type { Payload, Step } from './timeline';

const { badges: GEN1, levelUpJingle, trainers } = presentationFor('One');

const play = (events: [string, Payload][]) => {
  let intake = FRESH_INTAKE;
  const steps: Step[] = [];
  for (const [type, payload] of events) {
    const taken = intakeEvent(intake, type, payload, { enemyId: 0 })!;
    intake = taken.intake;
    steps.push(...(taken.expansion.steps ?? []));
  }
  const actions = steps.flatMap(s => (s.kind === 'dispatch' ? [s.action] : []));
  return {
    steps,
    lines: actions.flatMap(a => (a.type === 'LOG' ? [a.message] : [])),
    state: actions.reduce(battleReducer, initialState),
  };
};

const ECHO: [string, Payload] = ['RunPresentationRevealed', { generation: 'One', typeRoster: [], trainerName: 'ASH' }];

describe('the badge case', () => {
  it("has Gen 1's eight badges in gym order, each with a Leader the cast knows", () => {
    expect(GEN1.slots.map(s => s.name)).toEqual([
      'BOULDERBADGE', 'CASCADEBADGE', 'THUNDERBADGE', 'RAINBOWBADGE', 'SOULBADGE', 'MARSHBADGE', 'VOLCANOBADGE', 'EARTHBADGE',
    ]);
    expect(GEN1.slots.map(s => s.leader)).toEqual(Object.keys(trainers.leaders));
  });

  it("shows a Leader's face and name until their badge is won", () => {
    const views = badgeViews(GEN1, ['cascade-badge']);

    expect(views.map(v => v.number)).toEqual([1, 2, 3, 4, 5, 6, 7, 8]);
    expect(views.filter(v => v.won).map(v => v.id)).toEqual(['cascade-badge']);
    expect(views.slice(0, 3).map(v => v.label)).toEqual(['Brock', 'CASCADEBADGE', 'Lt. Surge']);
    expect(views.slice(0, 3).map(v => v.picture.y)).toEqual([0, 3, 4]);
  });

  it("shows Giovanni from his own picture, as the sheet hides him, and his badge from the sheet", () => {
    const giovanni = badgeViews(GEN1, [])[7];
    const beaten = badgeViews(GEN1, ['earth-badge'])[7];

    expect([giovanni.label, giovanni.picture.src]).toEqual(['Giovanni', trainers.leaders.Giovanni.picture.src]);
    expect([beaten.label, beaten.picture.src, beaten.picture.y]).toEqual(['EARTHBADGE', GEN1.sheet, 15]);
  });

  it('moves a picture to the part it shows', () => {
    const html = (badge: BadgeView) => renderToStaticMarkup(createElement(BadgeIcon, { badge }));
    const views = badgeViews(GEN1, ['cascade-badge']);

    expect(html(views[1])).toMatch(/width:100%;transform:translate\(-?0%, -18\.75%\)/);
    expect(html(views[7])).toMatch(/width:280%;transform:translate\(-32\.14\d*%, -?0%\)/);
  });
});

describe('a gym on the map', () => {
  const gym = { name: 'Pewter Gym', leaderName: 'Brock' };
  const route = { name: 'Route 1' };

  it("is marked with its Leader's face, then with the badge once won", () => {
    expect(badgeAt(gym, badgeViews(GEN1, []))).toMatchObject({ id: 'boulder-badge', won: false });
    expect(badgeAt(gym, badgeViews(GEN1, ['boulder-badge']))).toMatchObject({ id: 'boulder-badge', won: true });
    expect(badgeAt(route, badgeViews(GEN1, []))).toBeUndefined();
  });

  it('names its Leader in the caption, and another place only itself', () => {
    expect(placeTitle(gym)).toBe('Pewter Gym, Leader Brock');
    expect(placeTitle(route)).toBe('Route 1');
  });
});

describe('winning a badge', () => {
  it("names the player and the badge, and waits out one level-up jingle", () => {
    const { steps, lines, state } = play([ECHO, ['BadgeWon', { badgeId: 'boulder-badge' }]]);

    expect(lines).toEqual(['ASH received the BOULDERBADGE!']);
    expect(state.badges).toEqual(['boulder-badge']);
    const sound = steps.findIndex(s => s.kind === 'emit' && s.command.type === 'playLevelUpSound');
    const after = steps.slice(sound + 1).reduce((ms, s) => ms + (s.kind === 'wait' ? s.ms : 0), 0);
    expect(sound).toBeGreaterThan(-1);
    expect(after).toBeGreaterThanOrEqual(jingleMs(levelUpJingle));
  });

  it("keeps a name with a dollar sign as typed", () => {
    const { lines } = play([
      ['RunPresentationRevealed', { generation: 'One', typeRoster: [], trainerName: "A$&$'" }],
      ['BadgeWon', { badgeId: 'boulder-badge' }],
    ]);
    expect(lines).toEqual(["A$&$' received the BOULDERBADGE!"]);
  });

  it('a reconnect restores the badges without the line or the jingle, and a new map keeps them', () => {
    const { steps, lines, state } = play([
      ECHO,
      ['RunBadgesSnapshot', { badges: ['boulder-badge'] }],
      ['RegionMapRevealed', { width: 1, height: 1, biomes: [], routes: [], landName: 'Pewter City to Cerulean City' }],
    ]);

    expect(state.badges).toEqual(['boulder-badge']);
    expect(lines).toEqual([]);
    expect(steps.some(s => s.kind === 'emit')).toBe(false);
  });

  it('a snapshot that overtakes the win leaves the badge there once', () => {
    const { state } = play([ECHO, ['RunBadgesSnapshot', { badges: ['boulder-badge'] }], ['BadgeWon', { badgeId: 'boulder-badge' }]]);
    expect(state.badges).toEqual(['boulder-badge']);
  });
});
