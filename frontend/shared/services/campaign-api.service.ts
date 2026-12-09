import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE_URL } from '../config/api-base-url';
import { Campaign, CreateCampaign } from '../models/campaign';

@Injectable({ providedIn: 'root' })
export class CampaignApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');

  list() {
    return this.http.get<Campaign[]>(`${this.baseUrl}/campaigns`);
  }

  get(campaignId: string) {
    return this.http.get<Campaign>(`${this.baseUrl}/campaigns/${campaignId}`);
  }

  create(request: CreateCampaign) {
    return this.http.post<Campaign>(`${this.baseUrl}/campaigns`, request);
  }

  /** Joins a campaign as a player. The API accepts codes in any case, with spaces or dashes. */
  join(inviteCode: string) {
    return this.http.post<Campaign>(`${this.baseUrl}/campaigns/join`, { inviteCode });
  }

  /** GM only: soft-deletes the campaign for every member. */
  delete(campaignId: string) {
    return this.http.delete<void>(`${this.baseUrl}/campaigns/${campaignId}`);
  }

  /** GM only: replaces the invite code, so the old one stops working. */
  regenerateInviteCode(campaignId: string) {
    return this.http.post<Campaign>(`${this.baseUrl}/campaigns/${campaignId}/invite-code`, null);
  }
}
