export type QuestStatus = 'active' | 'completed' | 'failed';

export interface Quest {
  readonly id: string;
  readonly title: string;
  readonly description: string;
  readonly status: QuestStatus;
  readonly isVisibleToPlayers: boolean;
  readonly updatedAt: string;
}

export type SaveQuest = Omit<Quest, 'id' | 'updatedAt'>;

/** gm = secret; all = whole party; selected = only the listed players. */
export type LoreVisibility = 'gm' | 'all' | 'selected';

export interface LoreEntry {
  readonly id: string;
  readonly title: string;
  readonly body: string;
  /** When players could first read it; null while it is GM-only. */
  readonly unlockedAt: string | null;
  readonly updatedAt: string;
  /** GM only; null for players. */
  readonly visibility: LoreVisibility | null;
  /** GM only; null for players. */
  readonly playerIds: readonly string[] | null;
}

export interface SaveLoreEntry {
  readonly title: string;
  readonly body: string;
  readonly visibility: LoreVisibility;
  readonly playerIds?: readonly string[];
}

export interface ChatMessage {
  readonly id: number;
  readonly senderPlayerId: string;
  readonly senderName: string;
  readonly body: string;
  readonly sentAt: string;
}
