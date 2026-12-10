import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE_URL } from '../config/api-base-url';
import { Character, CharacterSheet, CharacterSummary, InventoryItem, SaveInventoryItem } from '../models/character';

@Injectable({ providedIn: 'root' })
export class CharacterApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');

  private url(campaignId: string, characterId?: string) {
    const base = `${this.baseUrl}/campaigns/${campaignId}/characters`;
    return characterId ? `${base}/${characterId}` : base;
  }

  list(campaignId: string) {
    return this.http.get<CharacterSummary[]>(this.url(campaignId));
  }

  /** Full sheet: the API answers 403 unless the caller owns the character or is the GM. */
  get(campaignId: string, characterId: string) {
    return this.http.get<Character>(this.url(campaignId, characterId));
  }

  /** Creates the caller's own character (one per campaign). */
  create(campaignId: string, sheet: CharacterSheet) {
    return this.http.post<Character>(this.url(campaignId), sheet);
  }

  update(campaignId: string, characterId: string, sheet: CharacterSheet) {
    return this.http.put<Character>(this.url(campaignId, characterId), sheet);
  }

  delete(campaignId: string, characterId: string) {
    return this.http.delete<void>(this.url(campaignId, characterId));
  }

  items(campaignId: string, characterId: string) {
    return this.http.get<InventoryItem[]>(`${this.url(campaignId, characterId)}/items`);
  }

  addItem(campaignId: string, characterId: string, item: SaveInventoryItem) {
    return this.http.post<InventoryItem>(`${this.url(campaignId, characterId)}/items`, item);
  }

  updateItem(campaignId: string, characterId: string, itemId: string, item: SaveInventoryItem) {
    return this.http.put<InventoryItem>(`${this.url(campaignId, characterId)}/items/${itemId}`, item);
  }

  deleteItem(campaignId: string, characterId: string, itemId: string) {
    return this.http.delete<void>(`${this.url(campaignId, characterId)}/items/${itemId}`);
  }
}
