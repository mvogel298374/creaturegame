import type { PartyMember } from '../battle/timeline';
import { statusTag } from './format';

export function partyChipTag(member: Pick<PartyMember, 'hp' | 'status' | 'isLead'>): string | null {
  if (member.isLead) return 'LEAD';
  if (member.hp <= 0) return 'FNT';
  return statusTag(member.status);
}
