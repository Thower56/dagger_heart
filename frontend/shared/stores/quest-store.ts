import { computed, inject, Injectable, signal } from '@angular/core';
import { Quest, SaveQuest } from '../models/story';
import { StoryApi } from '../services/story-api.service';
import { CampaignFeatureStore } from './store-state';

/** Quests. Players receive only the ones the GM made visible; writing is GM-only. */
@Injectable({ providedIn: 'root' })
export class QuestStore extends CampaignFeatureStore {
  private readonly api = inject(StoryApi);

  readonly quests = signal<Quest[]>([]);
  readonly active = computed(() => this.quests().filter((q) => q.status === 'active'));
  readonly finished = computed(() => this.quests().filter((q) => q.status !== 'active'));

  load(): void {
    if (this.loaded() || this.loading()) return;
    this.refresh();
  }

  refresh(): void {
    this.fetch(this.api.quests(this.campaignId), (quests) => this.quests.set(quests));
  }

  create(quest: SaveQuest) {
    return this.write(this.api.createQuest(this.campaignId, quest), (created) => this.quests.update((q) => [created, ...q]));
  }

  update(questId: string, quest: SaveQuest) {
    return this.write(this.api.updateQuest(this.campaignId, questId, quest),
      (updated) => this.quests.update((q) => q.map((x) => (x.id === updated.id ? updated : x))));
  }

  remove(questId: string) {
    return this.write(this.api.deleteQuest(this.campaignId, questId),
      () => this.quests.update((q) => q.filter((x) => x.id !== questId)));
  }

  protected override reset(): void {
    this.quests.set([]);
    super.reset();
  }
}
