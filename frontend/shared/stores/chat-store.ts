import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { Subscription, timer } from 'rxjs';
import { ChatMessage } from '../models/story';
import { StoryApi } from '../services/story-api.service';
import { CampaignFeatureStore } from './store-state';

/**
 * The campaign's group chat. Until SignalR is added, the chat page calls startPolling() while it is
 * open; each poll asks only for messages after the newest one already shown.
 */
@Injectable({ providedIn: 'root' })
export class ChatStore extends CampaignFeatureStore {
  private readonly api = inject(StoryApi);
  private polling?: Subscription;

  readonly messages = signal<ChatMessage[]>([]);

  constructor() {
    super();
    inject(DestroyRef).onDestroy(() => this.stopPolling());
  }

  load(): void {
    if (this.loaded() || this.loading()) return;
    this.fetch(this.api.messages(this.campaignId), (messages) => this.messages.set(messages));
  }

  /** Fetches messages newer than the last one held (or the latest page when none are held yet). */
  fetchNew(): void {
    const campaignId = this.campaignId;
    const last = this.messages().at(-1)?.id;
    this.api.messages(campaignId, last).subscribe({
      next: (messages) => {
        if (this.campaignStore.campaignId() === campaignId) this.merge(messages);
      },
      // A failed poll is retried on the next tick; the messages already shown stay.
      error: () => undefined,
    });
  }

  send(body: string) {
    return this.write(this.api.sendMessage(this.campaignId, body), (message) => this.merge([message]));
  }

  startPolling(intervalMs = 5000): void {
    this.stopPolling();
    this.polling = timer(intervalMs, intervalMs).subscribe(() => this.fetchNew());
  }

  stopPolling(): void {
    this.polling?.unsubscribe();
    this.polling = undefined;
  }

  /** Adds messages in id order, ignoring ones already held (a poll can overlap a send). */
  private merge(incoming: ChatMessage[]): void {
    if (incoming.length === 0) return;
    this.messages.update((current) => {
      const known = new Set(current.map((m) => m.id));
      return [...current, ...incoming.filter((m) => !known.has(m.id))].sort((a, b) => a.id - b.id);
    });
  }

  protected override reset(): void {
    this.stopPolling();
    this.messages.set([]);
    super.reset();
  }
}
