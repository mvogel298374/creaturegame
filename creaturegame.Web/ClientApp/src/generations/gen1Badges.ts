import type { BadgeSet } from './presentation';

// pokered gfx/trainer_card/badges.png, constants/ram_constants.asm and text/PewterGym_2.asm.
export const GEN1_BADGES: BadgeSet = {
  sheet: '/sprites/story/badges.png',
  slots: [
    { id: 'boulder-badge', name: 'BOULDERBADGE', leader: 'Brock' },
    { id: 'cascade-badge', name: 'CASCADEBADGE', leader: 'Misty' },
    { id: 'thunder-badge', name: 'THUNDERBADGE', leader: 'Lt. Surge' },
    { id: 'rainbow-badge', name: 'RAINBOWBADGE', leader: 'Erika' },
    { id: 'soul-badge', name: 'SOULBADGE', leader: 'Koga' },
    { id: 'marsh-badge', name: 'MARSHBADGE', leader: 'Sabrina' },
    { id: 'volcano-badge', name: 'VOLCANOBADGE', leader: 'Blaine' },
    {
      id: 'earth-badge', name: 'EARTHBADGE', leader: 'Giovanni',
      // The sheet has a "?" here.
      face: { src: '/sprites/story/trainers/giovanni.png', width: 56, height: 56, x: 18, y: 0, size: 20 },
    },
  ],
  received: '{PLAYER} received the {BADGE}!',
};
