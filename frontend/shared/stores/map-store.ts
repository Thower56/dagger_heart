import { computed, inject, Injectable, signal } from '@angular/core';
import { CampaignMap, UpdateCampaignMap } from '../models/campaign-map';
import { MapApi } from '../services/map-api.service';
import { CampaignFeatureStore } from './store-state';

/** The campaign's maps. Players only ever receive maps the GM has revealed. */
@Injectable({ providedIn: 'root' })
export class MapStore extends CampaignFeatureStore {
  private readonly api = inject(MapApi);

  readonly maps = signal<CampaignMap[]>([]);
  readonly selectedId = signal<string | null>(null);
  readonly selected = computed(() => this.maps().find((m) => m.id === this.selectedId()) ?? this.maps()[0] ?? null);

  load(): void {
    if (this.loaded() || this.loading()) return;
    this.refresh();
  }

  refresh(): void {
    this.fetch(this.api.list(this.campaignId), (maps) => this.maps.set(maps));
  }

  select(mapId: string): void {
    this.selectedId.set(mapId);
  }

  /** The private image, fetched with the sign-in token. Turn it into an object URL to display it. */
  image(mapId: string) {
    return this.api.image(this.campaignId, mapId);
  }

  upload(file: File, name: string) {
    return this.write(this.api.upload(this.campaignId, file, name), (map) => {
      this.maps.update((maps) => [...maps, map]);
      this.selectedId.set(map.id);
    });
  }

  update(mapId: string, changes: UpdateCampaignMap) {
    return this.write(this.api.update(this.campaignId, mapId, changes),
      (map) => this.maps.update((maps) => maps.map((m) => (m.id === map.id ? map : m))));
  }

  remove(mapId: string) {
    return this.write(this.api.delete(this.campaignId, mapId), () => {
      this.maps.update((maps) => maps.filter((m) => m.id !== mapId));
      if (this.selectedId() === mapId) this.selectedId.set(null);
    });
  }

  protected override reset(): void {
    this.maps.set([]);
    this.selectedId.set(null);
    super.reset();
  }
}
