export interface CampaignMap {
  readonly id: string;
  readonly name: string;
  /** Players only ever receive revealed maps. */
  readonly isRevealed: boolean;
  readonly createdAt: string;
}

export interface UpdateCampaignMap {
  readonly name?: string;
  readonly isRevealed?: boolean;
}

/** Mirrors MapRules on the API. */
export const MAP_RULES = {
  nameMaxLength: 100,
  maxFileBytes: 20 * 1024 * 1024,
  contentTypes: ['image/png', 'image/jpeg', 'image/webp'],
} as const;
