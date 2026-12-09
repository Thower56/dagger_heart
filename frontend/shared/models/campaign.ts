export type CampaignRole = 'gm' | 'player';

export interface Campaign {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly createdAt: string;
  readonly archivedAt: string | null;
  /** The caller's role in this campaign. */
  readonly role: CampaignRole;
  /** Only sent to the GM. */
  readonly inviteCode: string | null;
}

export interface CreateCampaign {
  readonly name: string;
  readonly description: string;
}
