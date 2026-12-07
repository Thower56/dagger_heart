export interface Campaign {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly createdAt: string;
}

export interface CreateCampaign {
  readonly name: string;
  readonly description: string;
}
