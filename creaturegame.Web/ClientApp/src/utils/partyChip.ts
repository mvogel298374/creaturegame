import type { PartyMember } from '../battle/timeline';

const STATUS_TAGS: Record<string, string> = {
  Sleep: 'SLP',
  Poison: 'PSN',
  BadPoison: 'PSN',
  Burn: 'BRN',
  Freeze: 'FRZ',
  Paralysis: 'PAR',
};

export function partyChipTag(member: Pick<PartyMember, 'hp' | 'status' | 'isLead'>): string | null {
  if (member.isLead) return 'LEAD';
  if (member.hp <= 0) return 'FNT';
  return STATUS_TAGS[member.status] ?? null;
}
