/** The generation's naming rules, from the server's profile. */
export interface PlayerNaming {
  defaultName: string;
  maxLength: number;
}

export async function fetchPlayerNaming(generation: string): Promise<PlayerNaming> {
  const res = await fetch(`/api/game/player-naming?generation=${generation}`);
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

/** The name the server will give the run, for the lines shown before it starts. */
export function shownPlayerName(typed: string, naming: PlayerNaming): string {
  return typed.trim().slice(0, naming.maxLength) || naming.defaultName;
}
