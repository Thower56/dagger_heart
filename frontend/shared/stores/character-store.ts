import { computed, inject, Injectable, signal } from '@angular/core';
import { Character, CharacterSheet, CharacterSummary } from '../models/character';
import { AuthService } from '../services/auth.service';
import { CharacterApi } from '../services/character-api.service';
import { CampaignFeatureStore } from './store-state';

/**
 * The party's characters. Everyone gets summaries; full sheets load only for the signed-in player's own
 * character, or for any character when the GM opens it.
 */
@Injectable({ providedIn: 'root' })
export class CharacterStore extends CampaignFeatureStore {
  private readonly api = inject(CharacterApi);
  private readonly auth = inject(AuthService);

  readonly characters = signal<CharacterSummary[]>([]);
  /** Full sheets loaded so far, by character id. */
  readonly sheets = signal<ReadonlyMap<string, Character>>(new Map());

  /** The signed-in player's character in this campaign, if they have made one. */
  readonly mine = computed(() => this.characters().find((c) => c.ownerPlayerId === this.auth.player()?.id) ?? null);
  readonly mySheet = computed(() => {
    const mine = this.mine();
    return mine ? this.sheets().get(mine.id) ?? null : null;
  });

  load(): void {
    if (this.loaded() || this.loading()) return;
    this.refresh();
  }

  refresh(): void {
    this.fetch(this.api.list(this.campaignId), (characters) => this.characters.set(characters));
  }

  loadSheet(characterId: string): void {
    this.fetch(this.api.get(this.campaignId, characterId), (sheet) => this.storeSheet(sheet));
  }

  create(sheet: CharacterSheet) {
    return this.write(this.api.create(this.campaignId, sheet), (character) => {
      this.storeSheet(character);
      this.characters.update((list) => [...list, toSummary(character)]);
    });
  }

  save(characterId: string, sheet: CharacterSheet) {
    return this.write(this.api.update(this.campaignId, characterId, sheet), (character) => {
      this.storeSheet(character);
      this.characters.update((list) => list.map((c) => (c.id === character.id ? toSummary(character) : c)));
    });
  }

  remove(characterId: string) {
    return this.write(this.api.delete(this.campaignId, characterId), () => {
      this.characters.update((list) => list.filter((c) => c.id !== characterId));
      this.sheets.update((sheets) => {
        const next = new Map(sheets);
        next.delete(characterId);
        return next;
      });
    });
  }

  private storeSheet(sheet: Character): void {
    this.sheets.update((sheets) => new Map(sheets).set(sheet.id, sheet));
  }

  protected override reset(): void {
    this.characters.set([]);
    this.sheets.set(new Map());
    super.reset();
  }
}

function toSummary(c: Character): CharacterSummary {
  return {
    id: c.id, ownerPlayerId: c.ownerPlayerId, ownerName: c.ownerName, name: c.name, pronouns: c.pronouns,
    ancestry: c.ancestry, community: c.community, class: c.class, subclass: c.subclass, level: c.level,
  };
}
