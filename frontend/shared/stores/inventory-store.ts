import { computed, inject, Injectable, signal } from '@angular/core';
import { InventoryItem, SaveInventoryItem } from '../models/character';
import { CharacterApi } from '../services/character-api.service';
import { CampaignFeatureStore } from './store-state';

/** One character's inventory. Only the character's owner and the GM can load it. */
@Injectable({ providedIn: 'root' })
export class InventoryStore extends CampaignFeatureStore {
  private readonly api = inject(CharacterApi);

  readonly characterId = signal<string | null>(null);
  readonly items = signal<InventoryItem[]>([]);
  readonly equipped = computed(() => this.items().filter((i) => i.isEquipped));

  /** Loads a character's items; switching characters clears the previous list first. */
  load(characterId: string): void {
    if (this.characterId() === characterId && (this.loaded() || this.loading())) return;
    this.characterId.set(characterId);
    this.items.set([]);
    this.loaded.set(false);
    this.refresh();
  }

  refresh(): void {
    const characterId = this.requireCharacter();
    this.fetch(this.api.items(this.campaignId, characterId), (items) => this.items.set(items));
  }

  add(item: SaveInventoryItem) {
    return this.write(this.api.addItem(this.campaignId, this.requireCharacter(), item),
      (added) => this.items.update((items) => [...items, added].sort(byName)));
  }

  update(itemId: string, item: SaveInventoryItem) {
    return this.write(this.api.updateItem(this.campaignId, this.requireCharacter(), itemId, item),
      (updated) => this.items.update((items) => items.map((i) => (i.id === updated.id ? updated : i)).sort(byName)));
  }

  remove(itemId: string) {
    return this.write(this.api.deleteItem(this.campaignId, this.requireCharacter(), itemId),
      () => this.items.update((items) => items.filter((i) => i.id !== itemId)));
  }

  private requireCharacter(): string {
    const id = this.characterId();
    if (!id) throw new Error('InventoryStore.load(characterId) must run first.');
    return id;
  }

  protected override reset(): void {
    this.characterId.set(null);
    this.items.set([]);
    super.reset();
  }
}

function byName(a: InventoryItem, b: InventoryItem): number {
  return a.name.localeCompare(b.name);
}
