import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { API_BASE_URL } from '../config/api-base-url';
import { ChatMessage, LoreEntry, Quest, SaveLoreEntry, SaveQuest } from '../models/story';

/** Quests, lore, and chat: the campaign's shared story. */
@Injectable({ providedIn: 'root' })
export class StoryApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');

  private url(campaignId: string, path: string) {
    return `${this.baseUrl}/campaigns/${campaignId}/${path}`;
  }

  /** GMs get every quest; players only visible ones. */
  quests(campaignId: string) {
    return this.http.get<Quest[]>(this.url(campaignId, 'quests'));
  }

  createQuest(campaignId: string, quest: SaveQuest) {
    return this.http.post<Quest>(this.url(campaignId, 'quests'), quest);
  }

  updateQuest(campaignId: string, questId: string, quest: SaveQuest) {
    return this.http.put<Quest>(this.url(campaignId, `quests/${questId}`), quest);
  }

  deleteQuest(campaignId: string, questId: string) {
    return this.http.delete<void>(this.url(campaignId, `quests/${questId}`));
  }

  /** GMs get every entry; players only what is unlocked for them. */
  lore(campaignId: string) {
    return this.http.get<LoreEntry[]>(this.url(campaignId, 'lore'));
  }

  createLore(campaignId: string, entry: SaveLoreEntry) {
    return this.http.post<LoreEntry>(this.url(campaignId, 'lore'), entry);
  }

  updateLore(campaignId: string, loreId: string, entry: SaveLoreEntry) {
    return this.http.put<LoreEntry>(this.url(campaignId, `lore/${loreId}`), entry);
  }

  deleteLore(campaignId: string, loreId: string) {
    return this.http.delete<void>(this.url(campaignId, `lore/${loreId}`));
  }

  /** The latest messages, or with `after` only the ones that followed that message id. */
  messages(campaignId: string, after?: number) {
    const params = after === undefined ? undefined : new HttpParams().set('after', after);
    return this.http.get<ChatMessage[]>(this.url(campaignId, 'messages'), { params });
  }

  sendMessage(campaignId: string, body: string) {
    return this.http.post<ChatMessage>(this.url(campaignId, 'messages'), { body });
  }
}
