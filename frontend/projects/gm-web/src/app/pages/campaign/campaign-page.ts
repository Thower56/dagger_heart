import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Campaign } from '@shared/models/campaign';
import { CampaignMap, MAP_RULES } from '@shared/models/campaign-map';
import { CampaignApi } from '@shared/services/campaign-api.service';
import { MapApi } from '@shared/services/map-api.service';
import { finalize, forkJoin, Subscription } from 'rxjs';
import { InviteCode } from '../../components/invite-code/invite-code';
import { MapViewer } from '../../components/map-viewer/map-viewer';

@Component({
  selector: 'app-campaign-page',
  imports: [FormsModule, InviteCode, MapViewer, RouterLink],
  templateUrl: './campaign-page.html',
  styles: `
    .map-frame { display: block; height: min(75vh, 900px); min-height: 420px; overflow: hidden; }
    .description { white-space: pre-wrap; overflow-wrap: anywhere; }
  `,
})
export class CampaignPage implements OnInit, OnDestroy {
  private readonly campaignApi = inject(CampaignApi);
  private readonly mapApi = inject(MapApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly campaignId = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
  private imageRequest?: Subscription;

  protected readonly rules = MAP_RULES;
  protected readonly campaign = signal<Campaign | null>(null);
  protected readonly maps = signal<CampaignMap[]>([]);
  protected readonly selectedMapId = signal<string | null>(null);
  protected readonly imageUrl = signal<string | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly imageError = signal('');
  protected readonly uploading = signal(false);
  protected readonly uploadError = signal('');
  protected mapName = '';
  protected file: File | null = null;

  ngOnInit(): void {
    forkJoin({
      campaign: this.campaignApi.get(this.campaignId),
      maps: this.mapApi.list(this.campaignId),
    }).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false)),
    ).subscribe({
      next: ({ campaign, maps }) => {
        this.campaign.set(campaign);
        this.maps.set(maps);
        if (maps.length) this.selectMap(maps[0]);
      },
      error: (error: unknown) => this.loadError.set(
        error instanceof HttpErrorResponse && (error.status === 404 || error.status === 403)
          ? 'This campaign does not exist, or you are not its GM.'
          : 'The campaign could not be loaded. Check that the backend is running, then refresh.'),
    });
  }

  ngOnDestroy(): void {
    this.setImageUrl(null);
  }

  protected campaignChanged(campaign: Campaign): void {
    this.campaign.set(campaign);
  }

  protected selectMap(map: CampaignMap): void {
    if (this.selectedMapId() === map.id && this.imageUrl()) return;
    this.selectedMapId.set(map.id);
    this.imageError.set('');
    this.setImageUrl(null);
    this.imageRequest?.unsubscribe();
    this.imageRequest = this.mapApi.image(this.campaignId, map.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (blob) => this.setImageUrl(URL.createObjectURL(blob)),
      error: () => this.imageError.set(`"${map.name}" could not be loaded.`),
    });
  }

  protected onFileChosen(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.file = input.files?.[0] ?? null;
    this.uploadError.set('');
    if (this.file && !(this.rules.contentTypes as readonly string[]).includes(this.file.type)) {
      this.uploadError.set('Choose a PNG, JPEG, or WebP image.');
    } else if (this.file && this.file.size > this.rules.maxFileBytes) {
      this.uploadError.set('Map images must be 20 MB or smaller.');
    }
  }

  protected upload(form: { resetForm(): void }): void {
    if (!this.file || this.uploading() || this.uploadError()) return;

    this.uploading.set(true);
    this.mapApi.upload(this.campaignId, this.file, this.mapName.trim()).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.uploading.set(false)),
    ).subscribe({
      next: (map) => {
        this.maps.update((maps) => [...maps, map]);
        this.file = null;
        this.mapName = '';
        form.resetForm();
        this.selectMap(map);
      },
      error: (error: unknown) => this.uploadError.set(uploadErrorMessage(error)),
    });
  }

  private setImageUrl(url: string | null): void {
    const previous = this.imageUrl();
    if (previous) URL.revokeObjectURL(previous);
    this.imageUrl.set(url);
  }
}

function uploadErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const errors = (error.error as { errors?: Record<string, string[]> } | null)?.errors;
    const message = errors ? Object.values(errors).flat()[0] : undefined;
    if (error.status === 400 && message) return message;
    if (error.status === 413) return 'Map images must be 20 MB or smaller.';
    if (error.status === 0) return 'Cannot reach the campaign API. Check that the backend is running.';
  }
  return 'The map could not be uploaded. Please try again.';
}
