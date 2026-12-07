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

  create(request: CreateCampaign) {
    return this.http.post<Campaign>(`${this.baseUrl}/campaigns`, request);
  }
}
