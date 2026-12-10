import { inject, Injectable, signal } from '@angular/core';
import { LoreEntry, SaveLoreEntry } from '../models/story';
import { StoryApi } from '../services/story-api.service';
import { CampaignFeatureStore } from './store-state';

/** Lore. Players receive only entries unlocked for them; writing and unlocking are GM-only. */
@Injectable({ providedIn: 'root' })
export class LoreStore extends CampaignFeatureStore {
  private readonly api = inject(StoryApi);

  readonly entries = signal<LoreEntry[]>([]);

  load(): void {
    if (this.loaded() || this.loading()) return;
    this.refresh();
  }

  refresh(): void {
    this.fetch(this.api.lore(this.campaignId), (entries) => this.entries.set(entries));
  }

  /** Entries players could first read after the given time, for "new lore" highlights. */
  unlockedSince(time: string | Date): LoreEntry[] {
    const since = new Date(time).getTime();
    return this.entries().filter((e) => e.unlockedAt !== null && new Date(e.unlockedAt).getTime() > since);
  }

  create(entry: SaveLoreEntry) {
    return this.write(this.api.createLore(this.campaignId, entry),
      (created) => this.entries.update((e) => [...e, created].sort(byTitle)));
  }

  update(loreId: string, entry: SaveLoreEntry) {
    return this.write(this.api.updateLore(this.campaignId, loreId, entry),
      (updated) => this.entries.update((e) => e.map((x) => (x.id === updated.id ? updated : x)).sort(byTitle)));
  }

  remove(loreId: string) {
    return this.write(this.api.deleteLore(this.campaignId, loreId),
      () => this.entries.update((e) => e.filter((x) => x.id !== loreId)));
  }

  protected override reset(): void {
    this.entries.set([]);
    super.reset();
  }
}

function byTitle(a: LoreEntry, b: LoreEntry): number {
  return a.title.localeCompare(b.title);
}
