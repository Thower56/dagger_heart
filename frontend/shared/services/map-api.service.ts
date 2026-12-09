import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE_URL } from '../config/api-base-url';
import { CampaignMap } from '../models/campaign-map';

@Injectable({ providedIn: 'root' })
export class MapApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');

  list(campaignId: string) {
    return this.http.get<CampaignMap[]>(`${this.baseUrl}/campaigns/${campaignId}/maps`);
  }

  upload(campaignId: string, file: File, name: string) {
    const form = new FormData();
    form.append('file', file, file.name);
    if (name) form.append('name', name);
    return this.http.post<CampaignMap>(`${this.baseUrl}/campaigns/${campaignId}/maps`, form);
  }

  /**
   * Map images are private, so they are fetched with the bearer token as a blob rather than linked
   * directly (an <img> or Leaflet tile request cannot send the Authorization header).
   */
  image(campaignId: string, mapId: string) {
    return this.http.get(`${this.baseUrl}/campaigns/${campaignId}/maps/${mapId}/image`, { responseType: 'blob' });
  }
}
