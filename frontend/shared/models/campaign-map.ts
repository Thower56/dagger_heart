export interface CampaignMap {
  readonly id: string;
  readonly name: string;
  readonly createdAt: string;
}

/** Mirrors MapRules on the API. */
export const MAP_RULES = {
  nameMaxLength: 100,
  maxFileBytes: 20 * 1024 * 1024,
  contentTypes: ['image/png', 'image/jpeg', 'image/webp'],
} as const;
